using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Node list row carrying the draft node and its honest linked-page label.</summary>
    /// <param name="Node">Draft node represented by this row.</param>
    /// <param name="Label">Readable title and page-link status.</param>
    private sealed record ConceptBoardNodeRow(ConceptBoardNode Node, string Label)
    {
        /// <summary>Display text used by the accessible node list.</summary>
        public string Display => Label;
    }

    /// <summary>Edge list row carrying the draft edge and its endpoint labels.</summary>
    /// <param name="Edge">Draft labeled edge represented by this row.</param>
    /// <param name="Label">Readable source, target and relationship label.</param>
    private sealed record ConceptBoardEdgeRow(ConceptBoardEdge Edge, string Label)
    {
        /// <summary>Display text used by the accessible edge list.</summary>
        public string Display => Label;
    }

    /// <summary>Page picker choice that can represent no link, a current page or a preserved missing link.</summary>
    /// <param name="PageId">Stable page identity, <see cref="Guid.Empty"/> for the original Notes page, or null for no link.</param>
    /// <param name="Label">Readable choice label.</param>
    private sealed record ConceptBoardPageChoice(Guid? PageId, string Label)
    {
        /// <summary>Display text used by the page picker.</summary>
        public string Display => Label;
    }

    /// <summary>Opens the task-local concept relationship board with visual overview, accessible lists and explicit draft saving.</summary>
    private void ShowConceptBoard()
    {
        if (closing || activeTask is null || activeTask.TaskName.Length == 0)
        {
            Status.Text = "Choose a task before opening the concept board.";
            return;
        }
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        NotebookPage[] pages = NotebookWorkspace.Pages(companion);
        ConceptBoardData original;
        try
        {
            original = focusStore.LoadConceptBoard(taskName);
        }
        catch (Exception exception)
        {
            WorkspaceDialog.ShowReport(this, "Could not load concept board", exception.Message);
            return;
        }

        var dialog = WriterDialog("Concept relationship board",
            "Create lightweight user-authored nodes and labeled edges linked to this task's notebook pages. The lists and text alternative mirror every node, page-link state and labeled edge. Nothing is inferred, analyzed, created in the notebook, launched or saved until you choose Save changes.",
            out var panel, 960);
        dialog.MinWidth = 360;
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(summary, "Concept board summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);

        var guidance = new Expander
        {
            Header = "Keyboard and data boundaries",
            IsExpanded = false,
            Margin = new Thickness(0, 0, 0, 6)
        };
        var guidanceText = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4, 4, 4, 4),
            Text = "Focus the board overview and use arrow keys to move the selected node; Ctrl+arrow moves it while a node list is focused. Alt+Left/Right/Up/Down pans the view. Ctrl+Plus and Ctrl+Minus zoom. Tab reaches the node list, edge list, text alternative and actions; Escape cancels without saving. " +
                "Node links store only a stable notebook page identity. Missing links stay missing until you edit them; no page is created, edited or opened automatically. Edges use only labels you enter, and deletion always requires confirmation."
        };
        AutomationProperties.SetName(guidance, "Concept board keyboard and data boundaries");
        AutomationProperties.SetHelpText(guidance, "Expand for keyboard movement, zoom, pan and explicit persistence rules. Expanding changes nothing.");
        guidance.Content = guidanceText;
        panel.Children.Add(guidance);

        panel.Children.Add(new TextBlock { Text = "Board overview", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var viewRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 2) };
        var zoomOut = WorkspacePicker.ActionButton(viewRow, "Zoom out", "Minus");
        var zoomIn = WorkspacePicker.ActionButton(viewRow, "Zoom in", "Add");
        var zoomReset = WorkspacePicker.ActionButton(viewRow, "Reset view", "Refresh");
        var panLeft = WorkspacePicker.ActionButton(viewRow, "Pan left", "Back");
        var panRight = WorkspacePicker.ActionButton(viewRow, "Pan right", "Forward");
        var panUp = WorkspacePicker.ActionButton(viewRow, "Pan up", "Previous");
        var panDown = WorkspacePicker.ActionButton(viewRow, "Pan down", "Next");
        var zoomInfo = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 4, 0, 4) };
        AutomationProperties.SetName(zoomInfo, "Concept board zoom and pan");
        AutomationProperties.SetLiveSetting(zoomInfo, AutomationLiveSetting.Polite);
        panel.Children.Add(viewRow);
        panel.Children.Add(zoomInfo);

        var moveRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        var moveLeft = WorkspacePicker.ActionButton(moveRow, "Move node left", "Back");
        var moveRight = WorkspacePicker.ActionButton(moveRow, "Move node right", "Forward");
        var moveUp = WorkspacePicker.ActionButton(moveRow, "Move node up", "Previous");
        var moveDown = WorkspacePicker.ActionButton(moveRow, "Move node down", "Next");
        AutomationProperties.SetHelpText(moveLeft, "Move the selected node left by one bounded step within the current draft. Saving still requires Save changes.");
        AutomationProperties.SetHelpText(moveRight, "Move the selected node right by one bounded step within the current draft. Saving still requires Save changes.");
        AutomationProperties.SetHelpText(moveUp, "Move the selected node up by one bounded step within the current draft. Saving still requires Save changes.");
        AutomationProperties.SetHelpText(moveDown, "Move the selected node down by one bounded step within the current draft. Saving still requires Save changes.");
        panel.Children.Add(moveRow);

        var boardCanvas = new Canvas
        {
            Width = 700, Height = 340, ClipToBounds = true, Focusable = true,
            Margin = new Thickness(0)
        };
        boardCanvas.SetResourceReference(Panel.BackgroundProperty, "WorkspaceHeaderBrush");
        AutomationProperties.SetName(boardCanvas, "Concept board visual overview");
        AutomationProperties.SetHelpText(boardCanvas, "Select a node to inspect it. Arrow keys move the selected node when the overview is focused; Alt+arrow pans and Ctrl+Plus or Ctrl+Minus zooms. The node and edge lists contain the complete text alternative.");
        var boardBorder = WorkspaceDialog.Surface(boardCanvas, 0);
        boardBorder.BorderThickness = new Thickness(1);
        boardBorder.ClipToBounds = true;
        boardBorder.Margin = new Thickness(0, 0, 0, 6);
        panel.Children.Add(boardBorder);

        var listsGrid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        listsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        listsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        listsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var nodePane = new StackPanel();
        nodePane.Children.Add(new TextBlock { Text = "Nodes", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var nodeList = new ListBox
        {
            DisplayMemberPath = nameof(ConceptBoardNodeRow.Display),
            MinHeight = 112, MaxHeight = 170
        };
        AutomationProperties.SetName(nodeList, "Concept board nodes");
        AutomationProperties.SetHelpText(nodeList, "Select a node to inspect, edit, move, open its linked notebook page or delete it. Plain arrows move list selection; Ctrl+arrow moves the selected node. Shift+F10 opens node actions.");
        var nodeSurface = WorkspaceDialog.Surface(nodeList, 0);
        nodeSurface.Margin = new Thickness(0, 0, 0, 4);
        nodePane.Children.Add(nodeSurface);
        var nodeActions = new WrapPanel();
        var addNodeButton = WorkspacePicker.ActionButton(nodeActions, "Add node…", "Add");
        var editNodeButton = WorkspacePicker.ActionButton(nodeActions, "Edit node…", "Edit");
        var deleteNodeButton = WorkspacePicker.ActionButton(nodeActions, "Delete node…", "Delete");
        var openPageButton = WorkspacePicker.ActionButton(nodeActions, "Open linked page", "External");
        AutomationProperties.SetHelpText(addNodeButton, "Add a user-authored node to the draft with an optional stable notebook page link. Nothing is saved until Save changes.");
        AutomationProperties.SetHelpText(editNodeButton, "Edit the selected node title, description or stable page link in the draft. Notebook pages are unchanged.");
        AutomationProperties.SetHelpText(deleteNodeButton, "Delete the selected node and its incident labeled edges from the draft after explicit confirmation. Notebook pages are unchanged.");
        AutomationProperties.SetHelpText(openPageButton, "Open the selected node's verified linked notebook page in this task without switching tasks. Missing links are reported and never recreated.");
        nodePane.Children.Add(nodeActions);
        Grid.SetColumn(nodePane, 0);
        listsGrid.Children.Add(nodePane);

        var edgePane = new StackPanel();
        edgePane.Children.Add(new TextBlock { Text = "Labeled edges", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var edgeList = new ListBox
        {
            DisplayMemberPath = nameof(ConceptBoardEdgeRow.Display),
            MinHeight = 112, MaxHeight = 170
        };
        AutomationProperties.SetName(edgeList, "Concept board labeled edges");
        AutomationProperties.SetHelpText(edgeList, "Select a labeled edge to inspect or delete it. Edges contain only labels you entered; Shift+F10 opens edge actions.");
        var edgeSurface = WorkspaceDialog.Surface(edgeList, 0);
        edgeSurface.Margin = new Thickness(0, 0, 0, 4);
        edgePane.Children.Add(edgeSurface);
        var edgeActions = new WrapPanel();
        var addEdgeButton = WorkspacePicker.ActionButton(edgeActions, "Add edge…", "Add");
        var deleteEdgeButton = WorkspacePicker.ActionButton(edgeActions, "Delete edge…", "Delete");
        AutomationProperties.SetHelpText(addEdgeButton, "Connect two existing draft nodes with your own relationship label. Only one labeled edge is allowed per node pair; no relationship is inferred.");
        AutomationProperties.SetHelpText(deleteEdgeButton, "Delete the selected labeled edge from the draft after explicit confirmation. Nodes and notebook pages are unchanged.");
        edgePane.Children.Add(edgeActions);
        Grid.SetColumn(edgePane, 2);
        listsGrid.Children.Add(edgePane);
        panel.Children.Add(listsGrid);

        var selectionInfo = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(selectionInfo, "Concept board selection details");
        AutomationProperties.SetLiveSetting(selectionInfo, AutomationLiveSetting.Polite);
        panel.Children.Add(selectionInfo);

        var alternativeBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            Height = 124, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(alternativeBox, "Concept board text alternative");
        AutomationProperties.SetHelpText(alternativeBox, "Read-only plain-text alternative listing every node with its page-link state, every labeled edge and the no-inference boundary.");
        panel.Children.Add(new Label { Content = "Accessible text alternative (read-only preview of every node, link and edge)", Target = alternativeBox, Padding = new Thickness(0, 0, 0, 3) });
        panel.Children.Add(alternativeBox);
        var copyRow = new WrapPanel();
        var copyAlternativeButton = WorkspacePicker.ActionButton(copyRow, "Copy text alternative", "Copy");
        var copySummaryButton = WorkspacePicker.ActionButton(copyRow, "Copy summary", "Copy");
        AutomationProperties.SetHelpText(copyAlternativeButton, "Copy the complete read-only text alternative for review. Copying changes no draft or stored data.");
        AutomationProperties.SetHelpText(copySummaryButton, "Copy node, edge and page-link counts with the no-inference boundary. Copying changes no draft or stored data.");
        panel.Children.Add(copyRow);

        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        AutomationProperties.SetName(feedback, "Concept board action feedback");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);

        var actions = WriterActions(dialog);
        var saveButton = WorkspacePicker.Action(actions, "Save changes", "Save", () => { });
        var cancelButton = WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false);
        cancelButton.IsCancel = true;
        AutomationProperties.SetHelpText(saveButton, "Save the reviewed concept board draft for this task with a backup and stale-change check. Notebook pages and other tasks are unchanged.");
        AutomationProperties.SetHelpText(cancelButton, "Close without saving draft edits. Escape has the same effect. Stored board, notebook pages and viewport restart state remain unchanged.");

        ConceptBoardData draft = original;
        var viewport = new ConceptBoardViewport();
        ConceptBoardNodeRow[] nodeRows = Array.Empty<ConceptBoardNodeRow>();
        ConceptBoardEdgeRow[] edgeRows = Array.Empty<ConceptBoardEdgeRow>();
        Guid? selectedNodeId = draft.Nodes.Length > 0 ? draft.Nodes[0].Id : null;
        Guid? selectedEdgeId = null;
        bool syncingSelection = false;
        bool rendering = false;

        bool TaskStillMatches() => !closing && activeTask is not null && activeTask.TaskName == taskName && focusSessionId == session;

        void UpdateActionStates()
        {
            bool taskOk = TaskStillMatches();
            ConceptBoardNodeRow? nodeRow = selectedNodeId is Guid nodeId ? nodeRows.FirstOrDefault(row => row.Node.Id == nodeId) : null;
            ConceptBoardEdgeRow? edgeRow = selectedEdgeId is Guid edgeId ? edgeRows.FirstOrDefault(row => row.Edge.Id == edgeId) : null;
            bool hasNode = nodeRow is not null;
            bool hasEdge = edgeRow is not null;
            string taskReason = "The task or session changed. Reopen the concept board before making changes.";
            string? linkedReason = null;
            if (!hasNode) linkedReason = "Choose a node first.";
            else if (nodeRow!.Node.PageId is null) linkedReason = "This node has no linked notebook page.";
            else if (ConceptBoard.FindLinkedPage(nodeRow.Node, pages) is null)
                linkedReason = "The linked notebook page no longer exists in this task. The stable link is preserved as missing and no page is created.";
            if (!taskOk) linkedReason = taskReason;
            WorkspacePicker.SetActionState(addNodeButton, taskOk, "Add a user-authored node to this draft. Nothing is saved until Save changes.", taskReason);
            WorkspacePicker.SetActionState(editNodeButton, taskOk && hasNode, "Edit the selected node in this draft. Notebook pages are unchanged.", !hasNode ? "Choose a node first." : taskReason);
            WorkspacePicker.SetActionState(deleteNodeButton, taskOk && hasNode, "Delete the selected node and its incident edges from the draft after confirmation. Notebook pages are unchanged.", !hasNode ? "Choose a node first." : taskReason);
            WorkspacePicker.SetActionState(openPageButton, taskOk && hasNode && linkedReason is null, "Open the verified linked notebook page in this task without switching tasks.", linkedReason);
            WorkspacePicker.SetActionState(addEdgeButton, taskOk && draft.Nodes.Length >= 2, "Add a user-authored labeled edge between two existing nodes in this draft.", !taskOk ? taskReason : "Add at least two nodes before connecting them.");
            WorkspacePicker.SetActionState(deleteEdgeButton, taskOk && hasEdge, "Delete the selected labeled edge from the draft after confirmation. Nodes and notebook pages are unchanged.", !hasEdge ? "Choose a label edge first." : taskReason);
            WorkspacePicker.SetActionState(moveLeft, taskOk && hasNode, "Move the selected node left by one bounded step.", !hasNode ? "Choose a node first." : taskReason);
            WorkspacePicker.SetActionState(moveRight, taskOk && hasNode, "Move the selected node right by one bounded step.", !hasNode ? "Choose a node first." : taskReason);
            WorkspacePicker.SetActionState(moveUp, taskOk && hasNode, "Move the selected node up by one bounded step.", !hasNode ? "Choose a node first." : taskReason);
            WorkspacePicker.SetActionState(moveDown, taskOk && hasNode, "Move the selected node down by one bounded step.", !hasNode ? "Choose a node first." : taskReason);
            bool changed = !ConceptBoard.SameBoard(draft, original);
            string saveReason = !taskOk ? taskReason : ConceptBoard.SameBoard(draft, original) ? "No draft changes to save." : "The concept board draft is not valid.";
            WorkspacePicker.SetActionState(saveButton, taskOk && changed && ConceptBoard.ValidBoard(draft), "Save the reviewed board for this task with a backup and stale-change check. Notebook pages are unchanged.", saveReason);
            zoomInfo.Text = string.Format(CultureInfo.InvariantCulture, "Zoom {0:0.##}x · Pan ({1:0}, {2:0}) · view only", viewport.Zoom, viewport.PanX, viewport.PanY);
            AutomationProperties.SetItemStatus(zoomInfo, zoomInfo.Text);
        }

        void UpdateSelectionDetails()
        {
            ConceptBoardNodeRow? nodeRow = selectedNodeId is Guid nodeId ? nodeRows.FirstOrDefault(row => row.Node.Id == nodeId) : null;
            ConceptBoardEdgeRow? edgeRow = selectedEdgeId is Guid edgeId ? edgeRows.FirstOrDefault(row => row.Edge.Id == edgeId) : null;
            if (nodeRow is not null)
            {
                ConceptBoardNode node = nodeRow.Node;
                string pageState = ConceptBoard.PageState(node, pages) switch
                {
                    ConceptPageState.Linked => "linked notebook page '" + (ConceptBoard.FindLinkedPage(node, pages)?.Title ?? "") + "'",
                    ConceptPageState.Missing => "missing linked page " + (node.PageId?.ToString("D") ?? "") + " (stable link retained; no page created)",
                    _ => "no linked notebook page"
                };
                string description = string.IsNullOrWhiteSpace(node.Description) ? "" : " · description: " + node.Description;
                selectionInfo.Text = "Selected node: " + node.Title + " · position (" +
                    node.X.ToString("0.##", CultureInfo.InvariantCulture) + ", " + node.Y.ToString("0.##", CultureInfo.InvariantCulture) +
                    ") · " + pageState + description + " · id " + node.Id.ToString("D");
            }
            else if (edgeRow is not null)
            {
                selectionInfo.Text = "Selected labeled edge: " + ConceptBoard.EdgeLabel(edgeRow.Edge, draft) +
                    " · id " + edgeRow.Edge.Id.ToString("D") + " · relationship label is user-authored only.";
            }
            else
            {
                selectionInfo.Text = "No node or labeled edge selected. Use the lists or select a node in the board overview. Every entry stays draft-only until Save changes.";
            }
            AutomationProperties.SetItemStatus(selectionInfo, selectionInfo.Text);
        }

        void RenderBoard()
        {
            if (rendering) return;
            rendering = true;
            try
            {
                double width = boardBorder.ActualWidth > 8 ? Math.Max(300, boardBorder.ActualWidth - 4) : 700;
                boardCanvas.Width = width;
                boardCanvas.Height = 340;
                boardCanvas.Children.Clear();
                foreach (ConceptBoardEdge edge in draft.Edges)
                {
                    ConceptBoardNode? from = draft.Nodes.FirstOrDefault(node => node.Id == edge.FromNodeId);
                    ConceptBoardNode? to = draft.Nodes.FirstOrDefault(node => node.Id == edge.ToNodeId);
                    if (from is null || to is null) continue;
                    var fromPoint = ConceptBoard.Project(from, viewport);
                    var toPoint = ConceptBoard.Project(to, viewport);
                    double x1 = fromPoint.X + ConceptBoard.NodeWidth / 2;
                    double y1 = fromPoint.Y + ConceptBoard.NodeHeight / 2;
                    double x2 = toPoint.X + ConceptBoard.NodeWidth / 2;
                    double y2 = toPoint.Y + ConceptBoard.NodeHeight / 2;
                    bool edgeSelected = selectedEdgeId == edge.Id;
                    var line = new Line
                    {
                        X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                        StrokeThickness = edgeSelected ? 2.5 : 1.5,
                        IsHitTestVisible = false
                    };
                    line.SetResourceReference(Shape.StrokeProperty, edgeSelected ? "WorkspaceConfigurationBrush" : "WorkspaceSeparatorBrush");
                    boardCanvas.Children.Add(line);
                    var labelText = MarkdownField.Label(edge.Label);
                    labelText.FontSize = 11;
                    labelText.SetResourceReference(TextBlock.ForegroundProperty, "WorkspaceTextBrush");
                    var labelBorder = new Border
                    {
                        Child = labelText, Padding = new Thickness(4, 1, 4, 1),
                        CornerRadius = new CornerRadius(3),
                        BorderThickness = new Thickness(edgeSelected ? 1.5 : 1),
                        IsHitTestVisible = false
                    };
                    labelBorder.SetResourceReference(Border.BackgroundProperty, "WorkspaceToolbarBrush");
                    labelBorder.SetResourceReference(Border.BorderBrushProperty, edgeSelected ? "WorkspaceConfigurationBrush" : "WorkspaceSeparatorBrush");
                    AutomationProperties.SetName(labelBorder, "Concept edge label " + edge.Label);
                    Canvas.SetLeft(labelBorder, Math.Max(0, (x1 + x2) / 2 + 4));
                    Canvas.SetTop(labelBorder, Math.Max(0, (y1 + y2) / 2 + 2));
                    boardCanvas.Children.Add(labelBorder);
                }
                foreach (ConceptBoardNode node in draft.Nodes)
                {
                    var point = ConceptBoard.Project(node, viewport);
                    bool nodeSelected = selectedNodeId == node.Id;
                    var card = new Border
                    {
                        Width = ConceptBoard.NodeWidth, MinHeight = 44, Padding = new Thickness(6, 4, 6, 4),
                        CornerRadius = new CornerRadius(4),
                        BorderThickness = new Thickness(nodeSelected ? 2 : 1),
                        ToolTip = ConceptBoard.NodeLabel(node, pages)
                    };
                    card.SetResourceReference(Border.BackgroundProperty, "WorkspaceToolbarBrush");
                    card.SetResourceReference(Border.BorderBrushProperty, nodeSelected ? "WorkspaceConfigurationBrush" : "WorkspaceSeparatorBrush");
                    var content = new StackPanel();
                    var title = new TextBlock
                    {
                        FontWeight = FontWeights.SemiBold,
                        TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap
                    };
                    MarkdownField.SetSource(title, node.Title);
                    title.SetResourceReference(TextBlock.ForegroundProperty, "WorkspaceTextBrush");
                    content.Children.Add(title);
                    string pageLine = ConceptBoard.PageState(node, pages) switch
                    {
                        ConceptPageState.Linked => "Linked: " + (ConceptBoard.FindLinkedPage(node, pages)?.Title ?? ""),
                        ConceptPageState.Missing => "Missing linked page",
                        _ => "No linked page"
                    };
                    var pageText = new TextBlock { Text = pageLine, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
                    pageText.SetResourceReference(TextBlock.ForegroundProperty, "WorkspaceTextBrush");
                    content.Children.Add(pageText);
                    if (!string.IsNullOrWhiteSpace(node.Description))
                    {
                        var description = new TextBlock
                        {
                            Text = node.Description, FontSize = 11, TextWrapping = TextWrapping.Wrap,
                            MaxHeight = 32, TextTrimming = TextTrimming.CharacterEllipsis
                        };
                        description.SetResourceReference(TextBlock.ForegroundProperty, "WorkspaceTextBrush");
                        content.Children.Add(description);
                    }
                    card.Child = content;
                    AutomationProperties.SetName(card, "Concept node " + node.Title + " · " + pageLine);
                    AutomationProperties.SetHelpText(card, "Select this node to inspect, edit, move, link or delete it. Arrow keys move the selected node when the board overview has focus.");
                    Guid capturedId = node.Id;
                    card.MouseLeftButtonDown += (_, args) =>
                    {
                        SelectNode(capturedId, true);
                        args.Handled = true;
                    };
                    Canvas.SetLeft(card, point.X);
                    Canvas.SetTop(card, point.Y);
                    boardCanvas.Children.Add(card);
                }
            }
            finally { rendering = false; }
        }

        void UpdatePresentation()
        {
            UpdateSelectionDetails();
            UpdateActionStates();
            RenderBoard();
        }

        void RefreshAll(Guid? keepNode, Guid? keepEdge)
        {
            selectedNodeId = keepNode;
            selectedEdgeId = keepEdge;
            if (selectedNodeId is Guid nodeId && !draft.Nodes.Any(node => node.Id == nodeId)) selectedNodeId = null;
            if (selectedEdgeId is Guid edgeId && !draft.Edges.Any(edge => edge.Id == edgeId)) selectedEdgeId = null;
            if (selectedNodeId is not null) selectedEdgeId = null;
            if (selectedEdgeId is not null) selectedNodeId = null;
            nodeRows = draft.Nodes.Select(node => new ConceptBoardNodeRow(node, ConceptBoard.NodeLabel(node, pages))).ToArray();
            edgeRows = draft.Edges.Select(edge => new ConceptBoardEdgeRow(edge, ConceptBoard.EdgeLabel(edge, draft))).ToArray();
            syncingSelection = true;
            try
            {
                nodeList.ItemsSource = nodeRows;
                edgeList.ItemsSource = edgeRows;
                nodeList.SelectedItem = selectedNodeId is Guid nodeSelection
                    ? nodeRows.FirstOrDefault(row => row.Node.Id == nodeSelection)
                    : null;
                edgeList.SelectedItem = selectedEdgeId is Guid edgeSelection
                    ? edgeRows.FirstOrDefault(row => row.Edge.Id == edgeSelection)
                    : null;
            }
            finally { syncingSelection = false; }
            alternativeBox.Text = ConceptBoard.TextAlternative(draft, pages);
            summary.Text = ConceptBoard.Summary(draft, pages) +
                " · Draft only; choose Save changes to keep edits. Viewport zoom/pan is not stored.";
            AutomationProperties.SetItemStatus(summary, summary.Text);
            UpdatePresentation();
        }

        void SelectNode(Guid id, bool focusBoard)
        {
            ConceptBoardNodeRow? row = nodeRows.FirstOrDefault(item => item.Node.Id == id);
            syncingSelection = true;
            try
            {
                nodeList.SelectedItem = row;
                if (row is not null) edgeList.SelectedItem = null;
            }
            finally { syncingSelection = false; }
            selectedNodeId = row?.Node.Id;
            if (row is not null) selectedEdgeId = null;
            UpdatePresentation();
            if (focusBoard) boardCanvas.Focus();
        }

        void AdjustZoom(double delta)
        {
            viewport = ConceptBoard.ZoomBy(viewport, delta);
            UpdatePresentation();
            feedback.Text = "Zoom " + viewport.Zoom.ToString("0.##", CultureInfo.InvariantCulture) + "x. View change only; draft and saved data are unchanged.";
        }

        void PanDirection(Key key)
        {
            double dx = key == Key.Left ? ConceptBoard.PanStep : key == Key.Right ? -ConceptBoard.PanStep : 0;
            double dy = key == Key.Up ? ConceptBoard.PanStep : key == Key.Down ? -ConceptBoard.PanStep : 0;
            viewport = ConceptBoard.PanBy(viewport, dx, dy);
            UpdatePresentation();
            feedback.Text = "View panned. View change only; draft and saved data are unchanged.";
        }

        void ResetView()
        {
            viewport = new ConceptBoardViewport();
            UpdatePresentation();
            feedback.Text = "View reset to the default zoom and pan. Draft and saved data are unchanged.";
        }

        void NudgeSelected(double dx, double dy)
        {
            if (selectedNodeId is not Guid nodeId)
            {
                feedback.Text = "Select a node first, then move it.";
                return;
            }
            if (!TaskStillMatches())
            {
                feedback.Text = "The task or session changed. Reopen the concept board before moving nodes.";
                return;
            }
            ConceptBoardData? updated = ConceptBoard.NudgeNode(draft, nodeId, dx, dy, out string error);
            if (updated is null)
            {
                feedback.Text = error;
                return;
            }
            draft = updated;
            RefreshAll(nodeId, null);
            feedback.Text = "Moved node within the bounded board space in this draft. Choose Save changes to keep the new position.";
        }

        void NudgeFromKey(Key key)
        {
            if (key == Key.Left) NudgeSelected(-ConceptBoard.MoveStep, 0);
            else if (key == Key.Right) NudgeSelected(ConceptBoard.MoveStep, 0);
            else if (key == Key.Up) NudgeSelected(0, -ConceptBoard.MoveStep);
            else if (key == Key.Down) NudgeSelected(0, ConceptBoard.MoveStep);
        }

        void AddNode() => EditNodeCore(null);

        void EditNode()
        {
            if (nodeList.SelectedItem is ConceptBoardNodeRow row) EditNodeCore(row.Node);
            else feedback.Text = "Select a node to edit.";
        }

        void EditNodeCore(ConceptBoardNode? editing)
        {
            if (!TaskStillMatches())
            {
                feedback.Text = "The task or session changed. Reopen the concept board before editing.";
                return;
            }
            var edit = WriterDialog(editing is null ? "Add concept node" : "Edit concept node",
                "Enter a user-authored node title, optional plain-text description and optional link to one current notebook page. Linking stores only the stable page identity; no page is created, edited or opened automatically.",
                out var editPanel, 560);
            var titleBox = new TextBox { Text = editing?.Title ?? "", Margin = new Thickness(0, 0, 0, 4), ToolTip = "Required single-line node title." };
            var descriptionBox = new TextBox
            {
                Text = editing?.Description ?? "", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                Height = 96, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4),
                ToolTip = "Optional plain-text notes for this node. Text is never analyzed or interpreted."
            };
            var choices = new List<ConceptBoardPageChoice> { new(null, "No linked notebook page") };
            foreach (NotebookPage page in pages) choices.Add(new ConceptBoardPageChoice(page.Id, page.Title));
            if (editing?.PageId is Guid existingPageId && !pages.Any(page => page.Id == existingPageId))
                choices.Add(new ConceptBoardPageChoice(existingPageId, "Missing linked page (" + existingPageId.ToString("D") + ")"));
            var pageBox = new ComboBox
            {
                ItemsSource = choices, DisplayMemberPath = nameof(ConceptBoardPageChoice.Display),
                MinWidth = 260, Margin = new Thickness(0, 0, 0, 4),
                ToolTip = "Optionally link one stable notebook page identity. Missing links are kept honestly and are never recreated."
            };
            pageBox.SelectedItem = editing is null || editing.PageId is null
                ? choices[0]
                : choices.FirstOrDefault(choice => choice.PageId == editing.PageId) ?? choices[0];
            AutomationProperties.SetName(titleBox, "Concept node title");
            AutomationProperties.SetName(descriptionBox, "Concept node description");
            AutomationProperties.SetName(pageBox, "Concept node linked notebook page");
            editPanel.Children.Add(new Label { Content = "Node title", Target = titleBox });
            editPanel.Children.Add(titleBox);
            editPanel.Children.Add(new Label { Content = "Description (optional)", Target = descriptionBox });
            editPanel.Children.Add(descriptionBox);
            editPanel.Children.Add(new Label { Content = "Linked notebook page (optional)", Target = pageBox });
            editPanel.Children.Add(pageBox);
            var editInfo = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            editPanel.Children.Add(editInfo);
            var editFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            AutomationProperties.SetName(editFeedback, "Concept node validation feedback");
            AutomationProperties.SetLiveSetting(editFeedback, AutomationLiveSetting.Polite);
            editPanel.Children.Add(editFeedback);
            var editActions = WriterActions(edit);
            var confirm = WorkspacePicker.Action(editActions, editing is null ? "Add node" : "Update node", editing is null ? "Add" : "Save", () => { });
            WorkspacePicker.Action(editActions, "Cancel", "Close", () => edit.DialogResult = false).IsCancel = true;

            var suggested = editing is null ? ConceptBoard.SuggestedPosition(draft.Nodes.Length) : (X: editing.X, Y: editing.Y);
            Guid? resultNodeId = null;
            void RefreshEditState()
            {
                bool validTitle = ConceptBoard.ValidNodeText(titleBox.Text.Trim());
                WorkspacePicker.SetActionState(confirm, validTitle,
                    editing is null ? "Add this node to the board draft. Save changes is still required to keep it." : "Update this node in the board draft. Save changes is still required to keep it.",
                    "Enter a non-empty single-line node title first.");
                editInfo.Text = editing is null
                    ? "New node starts at (" + suggested.X.ToString("0.##", CultureInfo.InvariantCulture) + ", " + suggested.Y.ToString("0.##", CultureInfo.InvariantCulture) + ") in the bounded board space. The page list shows only current task-local notebook pages."
                    : "Node position stays (" + suggested.X.ToString("0.##", CultureInfo.InvariantCulture) + ", " + suggested.Y.ToString("0.##", CultureInfo.InvariantCulture) + "). Editing title, notes or the stable page link never edits a notebook page.";
            }
            titleBox.TextChanged += (_, _) => RefreshEditState();
            confirm.Click += (_, _) =>
            {
                if (!TaskStillMatches())
                {
                    editFeedback.Text = "The task or session changed. Reopen the concept board before editing.";
                    return;
                }
                ConceptBoardPageChoice? chosenPage = pageBox.SelectedItem as ConceptBoardPageChoice;
                string error;
                ConceptBoardNode? candidate = editing is null
                    ? ConceptBoard.CreateNode(Guid.NewGuid(), titleBox.Text, descriptionBox.Text, chosenPage?.PageId, suggested.X, suggested.Y, out error)
                    : ConceptBoard.EditNode(editing, titleBox.Text, descriptionBox.Text, chosenPage?.PageId, out error);
                if (candidate is null)
                {
                    editFeedback.Text = error;
                    return;
                }
                ConceptBoardData? updated = editing is null
                    ? ConceptBoard.AddNode(draft, candidate, out error)
                    : ConceptBoard.UpdateNode(draft, candidate, out error);
                if (updated is null)
                {
                    editFeedback.Text = error;
                    return;
                }
                draft = updated;
                resultNodeId = candidate.Id;
                edit.DialogResult = true;
            };
            edit.Loaded += (_, _) => { titleBox.Focus(); titleBox.SelectAll(); };
            RefreshEditState();
            if (WorkspaceDialog.Show(edit, dialog) != true || resultNodeId is not Guid nodeId || !TaskStillMatches())
                return;
            RefreshAll(nodeId, null);
            feedback.Text = editing is null
                ? "Node added to draft. Choose Save changes to keep it; no notebook page was edited or created."
                : "Node updated in draft. Choose Save changes to keep it; notebook pages were unchanged.";
        }

        void AddEdge()
        {
            if (!TaskStillMatches())
            {
                feedback.Text = "The task or session changed. Reopen the concept board before adding an edge.";
                return;
            }
            if (draft.Nodes.Length < 2)
            {
                feedback.Text = "Add at least two nodes before adding a labeled edge.";
                return;
            }
            var edit = WriterDialog("Add labeled edge",
                "Choose two existing nodes and enter your own relationship label. Only one labeled edge is allowed between the same node pair. No relationship is inferred from text, links or page content.",
                out var editPanel, 560);
            var fromBox = new ComboBox
            {
                ItemsSource = draft.Nodes, DisplayMemberPath = nameof(ConceptBoardNode.Display),
                MinWidth = 260, Margin = new Thickness(0, 0, 0, 4), SelectedIndex = 0
            };
            var toBox = new ComboBox
            {
                ItemsSource = draft.Nodes, DisplayMemberPath = nameof(ConceptBoardNode.Display),
                MinWidth = 260, Margin = new Thickness(0, 0, 0, 4), SelectedIndex = 1
            };
            var labelBox = new TextBox { Margin = new Thickness(0, 0, 0, 4), ToolTip = "Required single-line relationship label that you author." };
            AutomationProperties.SetName(fromBox, "Concept edge source node");
            AutomationProperties.SetName(toBox, "Concept edge target node");
            AutomationProperties.SetName(labelBox, "Concept edge relationship label");
            editPanel.Children.Add(new Label { Content = "From node", Target = fromBox });
            editPanel.Children.Add(fromBox);
            editPanel.Children.Add(new Label { Content = "To node", Target = toBox });
            editPanel.Children.Add(toBox);
            editPanel.Children.Add(new Label { Content = "Relationship label", Target = labelBox });
            editPanel.Children.Add(labelBox);
            var editInfo = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4), Text = "Relationships are explicit user labels only. Saving changes still happens on the concept board after this dialog closes." };
            editPanel.Children.Add(editInfo);
            var editFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            AutomationProperties.SetName(editFeedback, "Concept edge validation feedback");
            AutomationProperties.SetLiveSetting(editFeedback, AutomationLiveSetting.Polite);
            editPanel.Children.Add(editFeedback);
            var editActions = WriterActions(edit);
            var confirm = WorkspacePicker.Action(editActions, "Add edge", "Add", () => { });
            WorkspacePicker.Action(editActions, "Cancel", "Close", () => edit.DialogResult = false).IsCancel = true;
            Guid? resultEdgeId = null;
            void RefreshEdgeState()
            {
                var from = fromBox.SelectedItem as ConceptBoardNode;
                var to = toBox.SelectedItem as ConceptBoardNode;
                bool valid = from is not null && to is not null && from.Id != to.Id && ConceptBoard.ValidLabel(labelBox.Text.Trim());
                string reason = from is null || to is null ? "Choose both a source and a target node." :
                    from.Id == to.Id ? "Choose two different nodes." : "Enter a non-empty single-line relationship label.";
                WorkspacePicker.SetActionState(confirm, valid, "Add this explicit labeled edge to the draft. Save changes is still required to keep it.", reason);
            }
            fromBox.SelectionChanged += (_, _) => RefreshEdgeState();
            toBox.SelectionChanged += (_, _) => RefreshEdgeState();
            labelBox.TextChanged += (_, _) => RefreshEdgeState();
            confirm.Click += (_, _) =>
            {
                if (!TaskStillMatches())
                {
                    editFeedback.Text = "The task or session changed. Reopen the concept board before adding an edge.";
                    return;
                }
                if (fromBox.SelectedItem is not ConceptBoardNode from || toBox.SelectedItem is not ConceptBoardNode to)
                {
                    editFeedback.Text = "Choose both a source and a target node.";
                    return;
                }
                ConceptBoardEdge? edge = ConceptBoard.CreateEdge(Guid.NewGuid(), from.Id, to.Id, labelBox.Text, out string error);
                if (edge is null)
                {
                    editFeedback.Text = error;
                    return;
                }
                ConceptBoardData? updated = ConceptBoard.AddEdge(draft, edge, out error);
                if (updated is null)
                {
                    editFeedback.Text = error;
                    return;
                }
                draft = updated;
                resultEdgeId = edge.Id;
                edit.DialogResult = true;
            };
            edit.Loaded += (_, _) => labelBox.Focus();
            RefreshEdgeState();
            if (WorkspaceDialog.Show(edit, dialog) != true || resultEdgeId is not Guid edgeId || !TaskStillMatches())
                return;
            RefreshAll(null, edgeId);
            feedback.Text = "Labeled edge added to draft. Choose Save changes to keep it; nodes and notebook pages were unchanged.";
        }

        void DeleteNode()
        {
            if (nodeList.SelectedItem is not ConceptBoardNodeRow row)
            {
                feedback.Text = "Select a node to delete.";
                return;
            }
            if (!TaskStillMatches())
            {
                feedback.Text = "The task or session changed. Reopen the concept board before deleting.";
                return;
            }
            Guid nodeId = row.Node.Id;
            int incident = draft.Edges.Count(edge => edge.FromNodeId == nodeId || edge.ToNodeId == nodeId);
            string message = "Delete concept node '" + row.Node.Title + "' from this draft?" +
                (incident > 0 ? " This also removes " + incident.ToString(CultureInfo.InvariantCulture) + " incident labeled edge(s)." : "") +
                " Linked notebook pages are not edited or deleted.";
            if (!FocusDialog.Confirm(dialog, message, "Delete concept node"))
                return;
            ConceptBoardData? updated = ConceptBoard.DeleteNode(draft, nodeId, true, out string error, out int removedEdges);
            if (updated is null)
            {
                feedback.Text = error;
                return;
            }
            draft = updated;
            RefreshAll(null, null);
            feedback.Text = "Node deleted from draft" +
                (removedEdges > 0 ? " with " + removedEdges.ToString(CultureInfo.InvariantCulture) + " incident labeled edge(s)" : "") +
                ". Notebook pages are unchanged. Choose Save changes to keep this deletion.";
        }

        void DeleteEdge()
        {
            if (edgeList.SelectedItem is not ConceptBoardEdgeRow row)
            {
                feedback.Text = "Select a labeled edge to delete.";
                return;
            }
            if (!TaskStillMatches())
            {
                feedback.Text = "The task or session changed. Reopen the concept board before deleting.";
                return;
            }
            string description = ConceptBoard.EdgeLabel(row.Edge, draft);
            if (!FocusDialog.Confirm(dialog, "Delete the labeled edge '" + description + "' from this draft? Nodes, their positions and notebook pages are unchanged.", "Delete concept edge"))
                return;
            ConceptBoardData? updated = ConceptBoard.DeleteEdge(draft, row.Edge.Id, true, out string error);
            if (updated is null)
            {
                feedback.Text = error;
                return;
            }
            draft = updated;
            RefreshAll(null, null);
            feedback.Text = "Labeled edge deleted from draft. Nodes and notebook pages are unchanged. Choose Save changes to keep this deletion.";
        }

        void OpenSelectedPage()
        {
            if (nodeList.SelectedItem is not ConceptBoardNodeRow row)
            {
                feedback.Text = "Select a node with a linked notebook page first.";
                return;
            }
            Guid? linked = row.Node.PageId;
            if (linked is null)
            {
                feedback.Text = "This node has no linked notebook page. Use Edit node to choose a current page.";
                return;
            }
            if (!TaskStillMatches() || activeTask is null)
            {
                feedback.Text = "The task or session changed. Reopen the concept board before opening a linked page.";
                return;
            }
            Guid pageId = linked.Value;
            NotebookPage? page = NotebookWorkspace.Pages(companion).FirstOrDefault(item => item.Id == pageId);
            if (page is null)
            {
                feedback.Text = "The linked notebook page no longer exists in this task. The stable link is preserved as missing and no page was created.";
                UpdatePresentation();
                return;
            }
            OpenNotebookLinkTarget(pageId, null);
            feedback.Text = "Opened linked notebook page '" + page.Title + "' in this workspace task behind this dialog. No task switch occurred and board edits remain unsaved until Save changes.";
        }

        void CopyAlternative()
        {
            string value = ConceptBoard.TextAlternative(draft, pages);
            WorkspacePicker.CopyText(value, message => feedback.Text = "Concept board text alternative: " + message, "concept board text alternative");
        }

        void CopySummary()
        {
            string value = ConceptBoard.Summary(draft, pages);
            WorkspacePicker.CopyText(value, message => feedback.Text = "Concept board summary: " + message, "concept board summary");
        }

        void SaveBoard()
        {
            if (!TaskStillMatches() || activeTask is null)
            {
                feedback.Text = "The task or session changed. Reopen the concept board before saving.";
                return;
            }
            if (!ConceptBoard.ValidBoard(draft))
            {
                feedback.Text = "The concept board draft is not valid. Reopen the concept board before saving.";
                return;
            }
            if (ConceptBoard.SameBoard(draft, original))
            {
                feedback.Text = "No draft changes to save.";
                return;
            }
            try
            {
                focusStore.SaveConceptBoard(taskName, original, draft);
                dialog.DialogResult = true;
            }
            catch (Exception exception)
            {
                feedback.Text = "Could not save concept board: " + exception.Message;
            }
        }

        zoomIn.Click += (_, _) => AdjustZoom(ConceptBoard.ZoomStep);
        zoomOut.Click += (_, _) => AdjustZoom(-ConceptBoard.ZoomStep);
        zoomReset.Click += (_, _) => ResetView();
        panLeft.Click += (_, _) => PanDirection(Key.Left);
        panRight.Click += (_, _) => PanDirection(Key.Right);
        panUp.Click += (_, _) => PanDirection(Key.Up);
        panDown.Click += (_, _) => PanDirection(Key.Down);
        moveLeft.Click += (_, _) => NudgeSelected(-ConceptBoard.MoveStep, 0);
        moveRight.Click += (_, _) => NudgeSelected(ConceptBoard.MoveStep, 0);
        moveUp.Click += (_, _) => NudgeSelected(0, -ConceptBoard.MoveStep);
        moveDown.Click += (_, _) => NudgeSelected(0, ConceptBoard.MoveStep);
        addNodeButton.Click += (_, _) => AddNode();
        editNodeButton.Click += (_, _) => EditNode();
        deleteNodeButton.Click += (_, _) => DeleteNode();
        openPageButton.Click += (_, _) => OpenSelectedPage();
        addEdgeButton.Click += (_, _) => AddEdge();
        deleteEdgeButton.Click += (_, _) => DeleteEdge();
        copyAlternativeButton.Click += (_, _) => CopyAlternative();
        copySummaryButton.Click += (_, _) => CopySummary();
        saveButton.Click += (_, _) => SaveBoard();

        nodeList.SelectionChanged += (_, _) =>
        {
            if (syncingSelection) return;
            if (nodeList.SelectedItem is ConceptBoardNodeRow row)
            {
                selectedNodeId = row.Node.Id;
                selectedEdgeId = null;
                syncingSelection = true;
                try { edgeList.SelectedItem = null; }
                finally { syncingSelection = false; }
            }
            else selectedNodeId = null;
            UpdatePresentation();
        };
        edgeList.SelectionChanged += (_, _) =>
        {
            if (syncingSelection) return;
            if (edgeList.SelectedItem is ConceptBoardEdgeRow row)
            {
                selectedEdgeId = row.Edge.Id;
                selectedNodeId = null;
                syncingSelection = true;
                try { nodeList.SelectedItem = null; }
                finally { syncingSelection = false; }
            }
            else selectedEdgeId = null;
            UpdatePresentation();
        };
        nodeList.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.Control &&
                (args.Key == Key.Left || args.Key == Key.Right || args.Key == Key.Up || args.Key == Key.Down))
            {
                NudgeFromKey(args.Key);
                args.Handled = true;
            }
        };
        boardCanvas.MouseDown += (_, _) => boardCanvas.Focus();
        boardCanvas.KeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.None &&
                (args.Key == Key.Left || args.Key == Key.Right || args.Key == Key.Up || args.Key == Key.Down))
            {
                NudgeFromKey(args.Key);
                args.Handled = true;
            }
        };
        dialog.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && (args.Key == Key.Add || args.Key == Key.OemPlus))
            {
                AdjustZoom(ConceptBoard.ZoomStep);
                args.Handled = true;
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control && (args.Key == Key.Subtract || args.Key == Key.OemMinus))
            {
                AdjustZoom(-ConceptBoard.ZoomStep);
                args.Handled = true;
            }
            else if (Keyboard.Modifiers == ModifierKeys.Alt &&
                (args.Key == Key.Left || args.Key == Key.Right || args.Key == Key.Up || args.Key == Key.Down))
            {
                PanDirection(args.Key);
                args.Handled = true;
            }
        };
        boardBorder.SizeChanged += (_, args) =>
        {
            boardCanvas.Width = Math.Max(300, args.NewSize.Width - 4);
            RenderBoard();
        };
        WorkspacePicker.RowMenu(nodeList, menu =>
        {
            WorkspacePicker.MenuAction(menu, "Add node…", AddNode, addNodeButton.IsEnabled, "Add");
            WorkspacePicker.MenuAction(menu, "Edit node…", EditNode, editNodeButton.IsEnabled, "Edit");
            WorkspacePicker.MenuAction(menu, "Delete node…", DeleteNode, deleteNodeButton.IsEnabled, "Delete");
            WorkspacePicker.MenuAction(menu, "Open linked page", OpenSelectedPage, openPageButton.IsEnabled, "External");
        });
        WorkspacePicker.RowMenu(edgeList, menu =>
        {
            WorkspacePicker.MenuAction(menu, "Add edge…", AddEdge, addEdgeButton.IsEnabled, "Add");
            WorkspacePicker.MenuAction(menu, "Delete edge…", DeleteEdge, deleteEdgeButton.IsEnabled, "Delete");
        });
        dialog.Loaded += (_, _) =>
        {
            boardCanvas.Width = Math.Max(300, boardBorder.ActualWidth - 4);
            RefreshAll(selectedNodeId, selectedEdgeId);
            boardCanvas.Focus();
        };
        RefreshAll(selectedNodeId, null);
        bool saved = WorkspaceDialog.Show(dialog, this) == true;
        if (saved)
        {
            if (activeTask is not null && activeTask.TaskName == taskName && focusSessionId == session)
                Status.Text = "Concept board saved for this task with a backup. Notebook pages and other tasks are unchanged.";
            else
                Status.Text = "Concept board was saved for the task that opened it.";
        }
    }
}
