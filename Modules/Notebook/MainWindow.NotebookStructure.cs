using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private readonly Dictionary<Guid, HashSet<string>> notebookFolds = new();
    private bool notebookFoldViewVisible;
    private string notebookStructureSource = "";
    private Guid notebookStructurePage, notebookStructureSession;

    /// <summary>Opens the parser-derived structure inspector from menus without closing it when already visible.</summary>
    private void ShowNotebookStructure()
    {
        if (closing || activeTask is null || NotebookStructurePanel.Visibility == Visibility.Visible) return;
        NotebookStructure_Click(this, new RoutedEventArgs());
    }

    /// <summary>Opens or closes the parser-derived structure inspector without rewriting the page.</summary>
    private void NotebookStructure_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null) return;
        if (NotebookStructurePanel.Visibility == Visibility.Visible)
        {
            CollapseNotebookStructurePanel();
            if (formattedNotebookTarget && NotebookRichMode.IsChecked == true && ActiveNotebookRich.IsVisible)
                ActiveNotebookRich.Focus();
            else if (NotebookFoldView.Visibility != Visibility.Visible && NotebookSecondFoldView.Visibility != Visibility.Visible)
                ActiveNotebookSource.Focus();
            return;
        }
        NotebookOutlinePanel.Visibility = Visibility.Collapsed;
        NotebookOutlineList.ItemsSource = null;
        NotebookSearchPanel.Visibility = Visibility.Collapsed;
        notebookStructureSource = ActiveNotebookSource.Text;
        notebookStructurePage = ActiveNotebookPageId;
        notebookStructureSession = focusSessionId;
        NotebookStructurePanel.Visibility = Visibility.Visible;
        try
        {
            var roots = NotebookStructure.Parse(notebookStructureSource);
            NotebookStructureTree.Items.Clear();
            foreach (var root in roots) AddStructureTreeItem(NotebookStructureTree, root);
            NotebookStructureTree.Visibility = Visibility.Visible;
            int count = NotebookStructure.Flatten(roots).Length;
            NotebookStructureStatus.Text = count == 0
                ? "No headings, lists, tables, footnotes or fenced blocks in this page."
                : $"{count:N0} parser-derived structure item(s). Select an item to locate its exact source span. Inspection never rewrites the page.";
            if (roots.Length > 0) NotebookStructureTree.Focus();
        }
        catch (Exception exception)
        {
            notebookStructureSource = "";
            NotebookStructureTree.Items.Clear();
            NotebookStructureStatus.Text = "Structure unavailable: " + exception.Message;
        }
    }

    /// <summary>Builds one accessible tree row and its parser-derived children.</summary>
    private static void AddStructureTreeItem(ItemsControl parent, NotebookStructureNode node)
    {
        var item = new TreeViewItem
        {
            Header = node.Label,
            Tag = node,
            IsExpanded = node.Depth < 1
        };
        AutomationProperties.SetName(item, node.Label);
        foreach (var child in node.Children) AddStructureTreeItem(item, child);
        parent.Items.Add(item);
    }

    /// <summary>Selects the exact source span when a tree row is chosen, declining stale snapshots.</summary>
    private void NotebookStructureTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (closing || activeTask is null || e.NewValue is not TreeViewItem { Tag: NotebookStructureNode node } || !PrepareActiveSourceSelection())
            return;
        if (notebookStructureSession != focusSessionId || notebookStructurePage != ActiveNotebookPageId)
        {
            NotebookStructureStatus.Text = "Structure belongs to another page or session. Reopen structure for the current page.";
            return;
        }
        if (!NotebookStructure.TryLocate(ActiveNotebookSource.Text, notebookStructureSource, node, out int start, out int length))
        {
            NotebookStructureStatus.Text = "Source changed or structure is stale. Reopen structure to locate current source.";
            return;
        }
        ActiveNotebookSource.Select(start, length);
        ActiveNotebookSource.ScrollToLine(node.StartLine);
        NotebookStructureStatus.Text = node.Label + " · source " + start.ToString(CultureInfo.InvariantCulture) + "–" +
            (start + length).ToString(CultureInfo.InvariantCulture) + " (" + length.ToString(CultureInfo.InvariantCulture) +
            " characters) · snapshot unchanged.";
    }

    /// <summary>Re-locates the selected structure row without changing the active editing mode.</summary>
    private void NotebookStructureLocate_Click(object sender, RoutedEventArgs e)
    {
        if (NotebookStructureTree.SelectedItem is TreeViewItem item)
            NotebookStructureTree_SelectedItemChanged(this, new RoutedPropertyChangedEventArgs<object>(NotebookStructureTree.SelectedItem ?? item, item));
        else
            NotebookStructureStatus.Text = "Select a structure item to locate its source span.";
    }

    /// <summary>Toggles a fold for the selected heading body or fenced code block on the active page.</summary>
    private void NotebookFoldSelected_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null || NotebookStructureTree.SelectedItem is not TreeViewItem { Tag: NotebookStructureNode node })
        {
            NotebookStructureStatus.Text = "Select a heading or fenced code block to fold.";
            return;
        }
        if (notebookStructureSession != focusSessionId || notebookStructurePage != ActiveNotebookPageId ||
            !string.Equals(ActiveNotebookSource.Text, notebookStructureSource, StringComparison.Ordinal))
        {
            NotebookStructureStatus.Text = "Source changed. Reopen structure before folding.";
            return;
        }
        var region = NotebookStructure.RegionFor(notebookStructureSource, node);
        if (region is null)
        {
            NotebookStructureStatus.Text = "Only heading sections with body lines and fenced code blocks can be folded.";
            return;
        }
        var page = ActiveNotebookPageId;
        if (!notebookFolds.TryGetValue(page, out var folds))
            notebookFolds[page] = folds = new HashSet<string>(StringComparer.Ordinal);
        bool folded;
        if (folds.Contains(region.Key))
        {
            folds.Remove(region.Key);
            folded = false;
        }
        else
        {
            folds.Add(region.Key);
            folded = true;
        }
        notebookFoldViewVisible = true;
        NotebookFoldViewToggle.IsChecked = true;
        RefreshNotebookFoldView();
        NotebookStructureStatus.Text = (folded ? "Folded " : "Unfolded ") + region.Label + " · " +
            region.HiddenLines.ToString("N0", CultureInfo.InvariantCulture) + " hidden line(s). Fold view is presentation-only." +
            (NotebookRichMode.IsChecked == true ? " Switch off Edit formatted to see the folded source view." : "");
    }

    /// <summary>Shows or hides the read-only folded source presentation for the current pages.</summary>
    private void NotebookFoldView_Click(object sender, RoutedEventArgs e)
    {
        notebookFoldViewVisible = NotebookFoldViewToggle.IsChecked == true;
        RefreshNotebookFoldView();
        if (NotebookStructurePanel.Visibility == Visibility.Visible)
            NotebookStructureStatus.Text = notebookFoldViewVisible
                ? "Fold view shows source with hidden-line placeholders. Search matches in hidden sections reveal automatically. The stored Markdown is unchanged."
                : "Fold view hidden. Fold choices remain for each page in this session.";
    }

    /// <summary>Clears fold choices for the active page without touching its source text.</summary>
    private void NotebookFoldClear_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null) return;
        if (notebookFolds.TryGetValue(ActiveNotebookPageId, out var folds)) folds.Clear();
        RefreshNotebookFoldView();
        if (NotebookStructurePanel.Visibility == Visibility.Visible)
            NotebookStructureStatus.Text = "All folds cleared for this page. Source text, caret, selection and undo history are unchanged.";
    }

    /// <summary>Closes the fold overlay with Escape while keeping saved fold choices per page.</summary>
    private void NotebookFoldView_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        notebookFoldViewVisible = false;
        NotebookFoldViewToggle.IsChecked = false;
        RefreshNotebookFoldView();
        if (NotebookStructurePanel.Visibility == Visibility.Visible)
            NotebookStructureStatus.Text = "Fold view hidden. The source remains unchanged.";
        ActiveNotebookSource.Focus();
        e.Handled = true;
    }

    /// <summary>Rebuilds read-only folded previews from each page's remembered folds and reveals search hits.</summary>
    private void RefreshNotebookFoldView()
    {
        if (NotebookFoldView is null || NotebookSecondFoldView is null || closing || activeTask is null) return;
        string query = NotebookSearchPanel.Visibility == Visibility.Visible ? NotebookSearchInput.Text : "";
        void Apply(TextBox view, Guid pageId, string source)
        {
            if (!notebookFolds.TryGetValue(pageId, out var folds))
                notebookFolds[pageId] = folds = new HashSet<string>(StringComparer.Ordinal);
            var regions = NotebookStructure.FoldRegions(source);
            folds.RemoveWhere(key => regions.All(region => region.Key != key));
            view.Text = NotebookStructure.FoldPreview(source, folds, query);
        }
        Apply(NotebookFoldView, notebookPageId, NotebookText.Text);
        if (splitNotebook) Apply(NotebookSecondFoldView, secondNotebookPageId, NotebookSecondText.Text);
        else NotebookSecondFoldView.Text = "";
        ApplyNotebookFoldPresentation();
    }

    /// <summary>Applies fold presentation visibility without changing the editor mode or source.</summary>
    private void ApplyNotebookFoldPresentation()
    {
        if (NotebookFoldView is null || NotebookSecondFoldView is null) return;
        bool visible = notebookFoldViewVisible && !closing && activeTask is not null &&
            NotebookPanel.Visibility == Visibility.Visible && NotebookRichMode.IsChecked != true;
        NotebookFoldView.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        NotebookSecondFoldView.Visibility = visible && splitNotebook ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Clears the structure panel tree and its snapshot identity.</summary>
    private void CollapseNotebookStructurePanel()
    {
        if (NotebookStructurePanel is null) return;
        NotebookStructurePanel.Visibility = Visibility.Collapsed;
        NotebookStructureTree.Items.Clear();
        notebookStructureSource = "";
    }

    /// <summary>Clears session-only folding and structure snapshots when the task workspace resets.</summary>
    private void ResetNotebookStructureState()
    {
        notebookFolds.Clear();
        notebookFoldViewVisible = false;
        if (NotebookFoldViewToggle is not null) NotebookFoldViewToggle.IsChecked = false;
        CollapseNotebookStructurePanel();
        if (NotebookFoldView is not null) NotebookFoldView.Text = "";
        if (NotebookSecondFoldView is not null) NotebookSecondFoldView.Text = "";
        ApplyNotebookFoldPresentation();
    }

    /// <summary>Previews and applies one sibling-heading swap as a single undoable source replacement.</summary>
    private void ShowNotebookOutlineMove()
    {
        if (closing || activeTask is null) return;
        if (!PrepareActiveSourceSelection()) return;
        var editor = ActiveNotebookSource;
        Guid captured = focusSessionId, page = ActiveNotebookPageId;
        string original = editor.Text;
        var sections = NotebookOutlineMove.Sections(original);
        if (sections.Length == 0)
        {
            Status.Text = "No heading sections found. Add a Markdown heading before opening the outline editor.";
            return;
        }
        var dialog = WriterDialog("Outline editor",
            "Move complete heading sections up or down. Preview resulting Markdown and affected links before applying. Ambiguous nesting or stale structure is declined, and the move is one undoable edit.",
            out var panel, 720);
        var list = new ListBox
        {
            ItemsSource = sections,
            DisplayMemberPath = nameof(NotebookOutlineSection.Label),
            MaxHeight = 150
        };
        AutomationProperties.SetName(list, "Heading sections");
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 210
        };
        AutomationProperties.SetName(preview, "Resulting Markdown preview");
        var links = new ListBox
        {
            MaxHeight = 88,
            DisplayMemberPath = nameof(NotebookAffectedLink.Display)
        };
        AutomationProperties.SetName(links, "Affected links");
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(new Label { Content = "Heading section", Target = list });
        panel.Children.Add(list);
        var moveButtons = new WrapPanel { Margin = new Thickness(0, 4, 0, 8) };
        var up = WriterAction(moveButtons, "Move up", () => { });
        var down = WriterAction(moveButtons, "Move down", () => { });
        up.Padding = down.Padding = new Thickness(12, 6, 12, 6);
        up.Margin = down.Margin = new Thickness(0, 0, 8, 0);
        panel.Children.Add(moveButtons);
        panel.Children.Add(new Label { Content = "Resulting Markdown", Target = preview });
        panel.Children.Add(preview);
        panel.Children.Add(new Label { Content = "Affected links", Target = links });
        panel.Children.Add(links);
        panel.Children.Add(status);
        string selectedKey = "";
        string direction = "";
        NotebookOutlineMoveResult? plan = null;
        var actions = WriterActions(dialog);
        var apply = WriterAction(actions, "Apply move", () => { if (plan is { Success: true }) dialog.DialogResult = true; });
        apply.IsEnabled = false;
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        int caret = editor.SelectionStart;
        var initial = sections.LastOrDefault(section => section.Start <= caret) ?? sections[0];
        list.SelectedItem = initial;
        void PreviewMove(string nextDirection)
        {
            if (list.SelectedItem is not NotebookOutlineSection section)
            {
                plan = null; preview.Clear(); links.ItemsSource = null;
                status.Text = "Select a heading section first.";
                apply.IsEnabled = false;
                return;
            }
            selectedKey = section.Key;
            direction = nextDirection;
            var result = NotebookOutlineMove.Plan(original, selectedKey, direction);
            plan = result.Success ? result : null;
            preview.Text = result.Success ? result.Updated : "";
            links.ItemsSource = result.Links;
            status.Text = result.Message;
            apply.IsEnabled = result.Success;
        }
        up.Click += (_, _) => PreviewMove("Up");
        down.Click += (_, _) => PreviewMove("Down");
        list.SelectionChanged += (_, _) =>
        {
            plan = null; preview.Clear(); links.ItemsSource = null;
            status.Text = "Choose Move up or Move down to preview the result. Alt+Up and Alt+Down also preview moves.";
            apply.IsEnabled = false;
        };
        dialog.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.Alt || args.Key is not (Key.Up or Key.Down)) return;
            PreviewMove(args.Key == Key.Up ? "Up" : "Down");
            args.Handled = true;
        };
        status.Text = "Choose Move up or Move down to preview the result. Alt+Up and Alt+Down also preview moves.";
        dialog.Loaded += (_, _) => list.Focus();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || focusSessionId != captured ||
            ActiveNotebookPageId != page || !ReferenceEquals(ActiveNotebookSource, editor) || editor.Text != original)
        {
            if (activeTask is not null) Status.Text = "Outline or page changed. No section move was applied.";
            return;
        }
        var fresh = NotebookOutlineMove.Plan(original, selectedKey, direction);
        if (!fresh.Success || fresh.Updated.Length == 0)
        {
            Status.Text = fresh.Message + " No change applied.";
            return;
        }
        editor.SelectAll();
        editor.SelectedText = fresh.Updated;
        editor.Select(fresh.MovedStart, 0);
        RestoreNotebookSelection();
        Status.Text = fresh.Message + " One undoable edit applied; Ctrl+Z restores the previous order.";
    }

    /// <summary>Shows the outline editor from the structure panel without conflicting with fold controls.</summary>
    private void NotebookStructureOutline_Click(object sender, RoutedEventArgs e) => ShowNotebookOutlineMove();
}
