using Lockdown_and_Focus.Markdown;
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
    private enum NotebookLinkAction
    {
        None,
        LocateSource,
        OpenTarget,
        InsertLink
    }

    private enum NotebookFootnoteIntent
    {
        None,
        Definition,
        FirstUse,
        Insert,
        Rename
    }

    /// <summary>One link review row with its source page and backlink state.</summary>
    private sealed record NotebookLinkRow(NotebookLinkResolution Resolution, Guid SourcePageId, string SourceTitle, bool Backlink)
    {
        /// <summary>Readable list row with a broken-target badge.</summary>
        public string Display => (Backlink ? "BACKLINK · from " + SourceTitle + " · " : "LINK · ") + Resolution.Display;
    }

    /// <summary>Refreshes toolbar broken-link and footnote issue badges without changing source.</summary>
    private void RefreshNotebookReferenceBadges()
    {
        if (NotebookLinksButton is null || NotebookFootnotesButton is null || NotebookTableButton is null)
            return;
        if (closing || activeTask is null || NotebookPanel.Visibility != Visibility.Visible)
        {
            ResetNotebookReferenceState();
            return;
        }
        try
        {
            var pages = NotebookWorkspace.Pages(companion);
            var page = ActiveNotebookPage();
            int broken = NotebookInternalLinks.BrokenCount(page.Text, pages);
            NotebookLinksButton.Content = broken > 0
                ? "Links (" + broken.ToString(CultureInfo.InvariantCulture) + " broken)…" : "Links…";
            NotebookLinksButton.ToolTip = broken > 0
                ? "Review " + broken.ToString(CultureInfo.InvariantCulture) + " broken internal link target(s), backlinks and page/heading link insertion."
                : "Insert stable page/heading links and review backlinks and broken targets.";
            var report = NotebookFootnotes.Scan(page.Text);
            int issues = report.MissingCount + report.DuplicateCount;
            NotebookFootnotesButton.Content = issues > 0
                ? "Footnotes (" + issues.ToString(CultureInfo.InvariantCulture) + ")…" : "Footnotes…";
            NotebookFootnotesButton.ToolTip = issues > 0
                ? "Review " + issues.ToString(CultureInfo.InvariantCulture) + " missing or duplicate footnote label(s); insert or rename with preview."
                : "List footnote definitions, uses, missing references and duplicates; insert or rename labels.";
            NotebookTableButton.ToolTip = "Edit a simple Markdown pipe table with row, column and alignment controls and an exact source preview.";
        }
        catch (Exception exception)
        {
            NotebookLinksButton.Content = "Links…";
            NotebookFootnotesButton.Content = "Footnotes…";
            NotebookLinksButton.ToolTip = "Links unavailable: " + exception.Message;
        }
    }

    /// <summary>Clears session badge text when no notebook workspace is active.</summary>
    private void ResetNotebookReferenceState()
    {
        if (NotebookLinksButton is not null) NotebookLinksButton.Content = "Links…";
        if (NotebookFootnotesButton is not null) NotebookFootnotesButton.Content = "Footnotes…";
        if (NotebookTableButton is not null) NotebookTableButton.Content = "Table…";
    }

    private void NotebookLinks_Click(object sender, RoutedEventArgs e) => ShowNotebookLinks();

    private void NotebookFootnotes_Click(object sender, RoutedEventArgs e) => ShowNotebookFootnotes();

    private void NotebookTable_Click(object sender, RoutedEventArgs e) => ShowNotebookTableEditor();

    /// <summary>Lists internal links, backlinks and broken targets for the active page.</summary>
    private void ShowNotebookLinks()
    {
        if (closing || activeTask is null) return;
        var pages = NotebookWorkspace.Pages(companion);
        var current = pages.FirstOrDefault(page => page.Id == ActiveNotebookPageId) ?? pages[0];
        Guid capturedSession = focusSessionId, capturedPage = current.Id;
        string capturedSource = current.Text;
        var rows = new List<NotebookLinkRow>();
        int broken = 0;
        foreach (var link in NotebookInternalLinks.FindLinks(current.Text))
        {
            var resolution = NotebookInternalLinks.Resolve(link, pages);
            if (!resolution.IsInternal) continue;
            if (resolution.Broken) broken++;
            rows.Add(new NotebookLinkRow(resolution, current.Id, current.Title, false));
        }
        var backlinks = NotebookInternalLinks.Backlinks(pages, current.Id);
        foreach (var backlink in backlinks)
            rows.Add(new NotebookLinkRow(backlink.Resolution, backlink.SourcePage.Id, backlink.SourcePage.Title, true));
        var dialog = WriterDialog("Links and backlinks",
            "Internal links use stable page identifiers, so renames do not need bulk source rewrites. Broken badges name missing pages or headings. Source spans are selected without changing Markdown.",
            out var panel, 760);
        var summary = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Text = (rows.Count - backlinks.Length).ToString(CultureInfo.InvariantCulture) + " internal link(s) · " +
                broken.ToString(CultureInfo.InvariantCulture) + " broken · " +
                backlinks.Length.ToString(CultureInfo.InvariantCulture) + " backlink(s) to " + current.Title + "."
        };
        var list = new ListBox
        {
            ItemsSource = rows,
            DisplayMemberPath = nameof(NotebookLinkRow.Display),
            MinHeight = 180,
            MaxHeight = 260
        };
        AutomationProperties.SetName(list, "Internal links and backlinks");
        var detail = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Text = rows.Count == 0 ? "No internal notebook links or backlinks on this page. Use Insert link… to add one." :
                "Select a row to inspect its target badge. Locate source selects the exact raw link; Open target follows a non-broken page or heading."
        };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        panel.Children.Add(new Label { Content = "Links in this page and backlinks to this page", Target = list });
        panel.Children.Add(list);
        panel.Children.Add(detail);
        var actions = WriterActions(dialog);
        var intent = NotebookLinkAction.None;
        Guid? actionPage = null;
        string actionSource = "";
        int actionStart = 0, actionLength = 0;
        NotebookLinkResolution? actionResolution = null;
        var locate = WriterAction(actions, "Locate source", () =>
        {
            if (list.SelectedItem is not NotebookLinkRow row) return;
            intent = NotebookLinkAction.LocateSource;
            actionPage = row.SourcePageId;
            actionSource = pages.FirstOrDefault(page => page.Id == row.SourcePageId)?.Text ?? "";
            actionStart = row.Resolution.Link.Start;
            actionLength = row.Resolution.Link.Length;
            dialog.DialogResult = true;
        });
        locate.IsEnabled = false;
        var open = WriterAction(actions, "Open target", () =>
        {
            if (list.SelectedItem is not NotebookLinkRow row) return;
            intent = NotebookLinkAction.OpenTarget;
            actionResolution = row.Resolution;
            dialog.DialogResult = true;
        });
        open.IsEnabled = false;
        WorkspacePicker.Action(actions, "Insert link…", "Add", () =>
        {
            intent = NotebookLinkAction.InsertLink;
            dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        list.SelectionChanged += (_, _) =>
        {
            bool selected = list.SelectedItem is NotebookLinkRow row;
            locate.IsEnabled = selected;
            open.IsEnabled = selected && list.SelectedItem is NotebookLinkRow { Resolution: { IsInternal: true, Broken: false, PageId: not null } };
            if (list.SelectedItem is NotebookLinkRow item)
                detail.Text = item.Resolution.Display + (item.Backlink ? " · backlink from " + item.SourceTitle : "");
        };
        list.MouseDoubleClick += (_, _) =>
        {
            if (locate.IsEnabled) locate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        if (rows.Count > 0) list.SelectedIndex = 0;
        dialog.Loaded += (_, _) => { if (rows.Count > 0) list.Focus(); else detail.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || focusSessionId != capturedSession)
            return;
        if (intent == NotebookLinkAction.InsertLink)
        {
            if (ActiveNotebookPageId != capturedPage || ActiveNotebookSource.Text != capturedSource)
            {
                Status.Text = "Notebook page or source changed. No link was inserted.";
                return;
            }
            ShowNotebookInsertLink();
            return;
        }
        if (intent == NotebookLinkAction.LocateSource && actionPage is Guid locatePage)
        {
            LocateNotebookReferenceSource(locatePage, actionSource, actionStart, actionLength);
            return;
        }
        if (intent == NotebookLinkAction.OpenTarget && actionResolution is { IsInternal: true, Broken: false, PageId: Guid targetId })
            OpenNotebookLinkTarget(targetId, actionResolution.Anchor);
    }

    /// <summary>Selects an exact link source span only when the captured page snapshot still matches.</summary>
    private void LocateNotebookReferenceSource(Guid pageId, string capturedSource, int start, int length)
    {
        if (closing || activeTask is null) return;
        var page = NotebookWorkspace.Pages(companion).FirstOrDefault(item => item.Id == pageId);
        if (page is null)
        {
            Status.Text = "The source page no longer exists. Reopen links for the current pages.";
            return;
        }
        if (!string.Equals(page.Text, capturedSource, StringComparison.Ordinal))
        {
            Status.Text = "The source page changed since the link list opened. Reopen links to locate current text.";
            return;
        }
        if (start < 0 || length <= 0 || start + length > page.Text.Length)
        {
            Status.Text = "The link span is outside the current source. Reopen links.";
            return;
        }
        if (page.Id != ActiveNotebookPageId)
            ActivateNotebookReferencePage(page);
        var editor = ActiveNotebookSource;
        if (ActiveNotebookPageId != page.Id || editor.Text != capturedSource)
        {
            Status.Text = "The source page changed before navigation. No stale span was selected.";
            return;
        }
        editor.Select(start, length);
        editor.ScrollToLine(editor.GetLineIndexFromCharacterIndex(start));
        RestoreNotebookSelection();
        Status.Text = "Selected link source in " + page.Title + " · line " +
            (editor.GetLineIndexFromCharacterIndex(start) + 1).ToString(CultureInfo.InvariantCulture) + " · source unchanged.";
    }

    /// <summary>Opens a resolved internal target page and optionally selects its heading line.</summary>
    private void OpenNotebookLinkTarget(Guid targetPageId, string? anchor)
    {
        if (closing || activeTask is null) return;
        var pages = NotebookWorkspace.Pages(companion);
        var page = pages.FirstOrDefault(item => item.Id == targetPageId);
        if (page is null)
        {
            Status.Text = "The linked page no longer exists. Broken target reported.";
            RefreshNotebookReferenceBadges();
            return;
        }
        int offset = 0, line = 0;
        if (!string.IsNullOrEmpty(anchor))
        {
            var heading = NotebookMarkdownParser.Outline(page.Text)
                .FirstOrDefault(item => string.Equals(NotebookOutlineMove.Slug(item.Text), anchor, StringComparison.OrdinalIgnoreCase));
            if (heading is null)
            {
                Status.Text = "The linked heading no longer exists in " + page.Title + ". Broken target reported.";
                RefreshNotebookReferenceBadges();
                return;
            }
            line = heading.Line;
            offset = NotebookMarkdownParser.OutlineLineOffset(page.Text, line);
        }
        if (page.Id != ActiveNotebookPageId)
            ActivateNotebookReferencePage(page);
        var editor = ActiveNotebookSource;
        if (ActiveNotebookPageId != page.Id)
        {
            Status.Text = "Could not activate the linked page. Target was not changed.";
            return;
        }
        if (offset < 0 || offset > editor.Text.Length) offset = 0;
        editor.Select(offset, 0);
        editor.ScrollToLine(Math.Max(0, Math.Min(line, Math.Max(0, editor.LineCount - 1))));
        RestoreNotebookSelection();
        SaveTaskCheckpoint();
        Status.Text = "Opened " + page.Title + (string.IsNullOrEmpty(anchor) ? " · page top." : " · heading anchor.");
    }

    /// <summary>Switches to an existing page in the active pane without changing stored content.</summary>
    private void ActivateNotebookReferencePage(NotebookPage page)
    {
        RememberWritingPlace();
        if (splitNotebook && page.Id == secondNotebookPageId)
            SetNotebookTarget(true, false);
        else
        {
            SetNotebookTarget(false, false);
            notebookPageId = page.Id;
        }
        SynchronizeNotebook();
        RefreshNotebookReferenceBadges();
    }

    /// <summary>Searches page titles and headings to insert a stable internal link at the selection.</summary>
    private void ShowNotebookInsertLink()
    {
        if (closing || activeTask is null) return;
        if (!PrepareActiveSourceSelection()) return;
        var editor = ActiveNotebookSource;
        Guid capturedSession = focusSessionId, page = ActiveNotebookPageId;
        string original = editor.Text;
        int start = editor.SelectionStart, length = editor.SelectionLength;
        var options = NotebookInternalLinks.LinkOptions(NotebookWorkspace.Pages(companion));
        if (options.Length == 0)
        {
            Status.Text = "No notebook pages found for link insertion.";
            return;
        }
        var dialog = WriterDialog("Insert notebook link",
            "Search page titles and headings. Inserted Markdown targets the stable page identifier " +
            "not the current title, so later renames stay resolved.",
            out var panel, 660);
        var search = new TextBox { Margin = new Thickness(0, 0, 0, 6), ToolTip = "Filter by page title or heading text." };
        AutomationProperties.SetName(search, "Search pages and headings");
        AutomationProperties.SetHelpText(search, "Type to filter page titles and headings. Down or Enter moves focus to results.");
        var list = new ListBox
        {
            DisplayMemberPath = nameof(NotebookLinkOption.Display),
            MinHeight = 160,
            MaxHeight = 250
        };
        AutomationProperties.SetName(list, "Link destination");
        var preview = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 84,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 4, 0, 0)
        };
        AutomationProperties.SetName(preview, "Link Markdown preview");
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        panel.Children.Add(new Label { Content = "Search pages and headings", Target = search });
        panel.Children.Add(search);
        panel.Children.Add(new Label { Content = "Destination", Target = list });
        panel.Children.Add(list);
        panel.Children.Add(new Label { Content = "Markdown to insert", Target = preview });
        panel.Children.Add(preview);
        panel.Children.Add(detail);
        var actions = WriterActions(dialog);
        NotebookLinkOption? chosen = null;
        var insert = WriterAction(actions, "Insert link", () =>
        {
            if (list.SelectedItem is NotebookLinkOption option) { chosen = option; dialog.DialogResult = true; }
        });
        insert.IsEnabled = false;
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void RefreshList()
        {
            var matches = NotebookInternalLinks.FilterOptions(options, search.Text);
            list.ItemsSource = matches;
            if (matches.Length > 0) list.SelectedIndex = 0;
            else { preview.Clear(); detail.Text = "No pages or headings match the search."; insert.IsEnabled = false; }
        }
        search.TextChanged += (_, _) => RefreshList();
        search.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                if (search.Text.Length > 0) search.Clear();
                else if (list.Items.Count > 0) list.Focus();
                args.Handled = true;
            }
            else if ((args.Key == Key.Down || args.Key == Key.Enter) && list.Items.Count > 0)
            {
                list.Focus();
                args.Handled = true;
            }
        };
        list.SelectionChanged += (_, _) =>
        {
            bool selected = list.SelectedItem is NotebookLinkOption;
            insert.IsEnabled = selected;
            if (list.SelectedItem is NotebookLinkOption option)
            {
                preview.Text = option.Markdown;
                detail.Text = "Inserts at " + start.ToString(CultureInfo.InvariantCulture) + " with selection length " +
                    length.ToString(CultureInfo.InvariantCulture) + ". Existing text is preserved outside that range.";
            }
        };
        list.MouseDoubleClick += (_, _) => { if (insert.IsEnabled) insert.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); };
        dialog.Loaded += (_, _) => search.Focus();
        RefreshList();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || focusSessionId != capturedSession ||
            ActiveNotebookPageId != page || !ReferenceEquals(ActiveNotebookSource, editor) || editor.Text != original || chosen is null)
        {
            if (activeTask is not null && chosen is not null) Status.Text = "Link insertion cancelled or source changed. No edit was made.";
            return;
        }
        string? updated = NotebookInternalLinks.Insert(original, start, length, chosen.Markdown);
        if (updated is null)
        {
            Status.Text = "Link insertion declined because the source range is invalid.";
            return;
        }
        editor.SelectAll();
        editor.SelectedText = updated;
        editor.Select(start + chosen.Markdown.Length, 0);
        RestoreNotebookSelection();
        Status.Text = "Inserted internal link to " + chosen.PageTitle + (chosen.Anchor.Length > 0 ? " heading" : "") +
            ". One undoable edit; page renames keep this target resolved.";
        RefreshNotebookReferenceBadges();
    }

    /// <summary>Edits a simple Markdown pipe table with row/column controls and exact source preview.</summary>
    private void ShowNotebookTableEditor()
    {
        if (closing || activeTask is null) return;
        if (!PrepareActiveSourceSelection()) return;
        var editor = ActiveNotebookSource;
        Guid capturedSession = focusSessionId, page = ActiveNotebookPageId;
        string original = editor.Text;
        int caret = editor.SelectionStart;
        var tables = NotebookTableAssistant.FindTables(original);
        if (tables.Length == 0)
        {
            string reason = NotebookTableAssistant.UnsupportedReason(original, caret);
            Status.Text = reason.Length > 0 ? "Table editor declined unsupported syntax: " + reason :
                "No simple GFM pipe table found. Put the caret inside a simple table, or add a header and delimiter row first.";
            return;
        }
        int initialIndex = NotebookTableAssistant.TableAt(tables, caret)?.Index ?? 0;
        var dialog = WriterDialog("Table editor",
            "Edit a simple Markdown pipe table in a grid. Escaped pipes stay as literal cell text. Unsupported syntax or inconsistent columns are declined, and Apply replaces only the exact table span as one undoable edit.",
            out var panel, 800);
        var tableChoice = new ComboBox
        {
            ItemsSource = tables,
            DisplayMemberPath = nameof(NotebookTable.Label),
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(tableChoice, "Table to edit");
        if (tables.Length > 1) panel.Children.Add(new Label { Content = "Table", Target = tableChoice });
        if (tables.Length > 1) panel.Children.Add(tableChoice);
        var grid = new Grid { Margin = new Thickness(0, 2, 0, 4) };
        var gridScroll = new ScrollViewer
        {
            Content = grid,
            MaxHeight = 240,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Focusable = false
        };
        var operations = new WrapPanel { Margin = new Thickness(0, 4, 0, 6) };
        panel.Children.Add(new Label { Content = "Editable cells, then per-column alignment", Target = gridScroll });
        panel.Children.Add(gridScroll);
        panel.Children.Add(operations);
        var preview = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 170,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 4, 0, 0)
        };
        AutomationProperties.SetName(preview, "Exact proposed table source");
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        panel.Children.Add(new Label { Content = "Exact proposed Markdown", Target = preview });
        panel.Children.Add(preview);
        panel.Children.Add(detail);
        NotebookTable? currentTable = null;
        NotebookTableModel? model = null;
        int selectedRow = 0, selectedColumn = 0;
        var addRow = WriterAction(operations, "Add row", () => { });
        var removeRow = WriterAction(operations, "Remove row", () => { });
        var rowUp = WriterAction(operations, "Move row up", () => { });
        var rowDown = WriterAction(operations, "Move row down", () => { });
        var addColumn = WriterAction(operations, "Add column", () => { });
        var removeColumn = WriterAction(operations, "Remove column", () => { });
        var colLeft = WriterAction(operations, "Move column left", () => { });
        var colRight = WriterAction(operations, "Move column right", () => { });
        void UpdatePreview()
        {
            preview.Text = model?.Format() ?? "";
            removeRow.IsEnabled = model is not null && selectedRow >= 1 && selectedRow <= model.Rows.Count;
            rowUp.IsEnabled = model is not null && selectedRow >= 2 && selectedRow <= model.Rows.Count;
            rowDown.IsEnabled = model is not null && selectedRow >= 1 && selectedRow < model.Rows.Count;
            removeColumn.IsEnabled = model is not null && model.Header.Count > 1 && selectedColumn < model.Header.Count;
            colLeft.IsEnabled = model is not null && selectedColumn > 0 && selectedColumn < model.Header.Count;
            colRight.IsEnabled = model is not null && selectedColumn >= 0 && selectedColumn < model.Header.Count - 1;
        }
        void RebuildGrid()
        {
            grid.Children.Clear();
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
            if (model is null) return;
            int columns = model.Header.Count;
            for (int column = 0; column < columns; column++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            for (int row = 0; row < model.Rows.Count + 2; row++)
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int columnIndex = 0; columnIndex < columns; columnIndex++)
            {
                int column = columnIndex;
                var header = new TextBox
                {
                    Text = model.Header[column],
                    MinWidth = 110,
                    MaxWidth = 260,
                    Margin = new Thickness(1, 1, 3, 2)
                };
                AutomationProperties.SetName(header, "Column " + (column + 1).ToString(CultureInfo.InvariantCulture) + " header");
                header.GotFocus += (_, _) => { selectedRow = 0; selectedColumn = column; UpdatePreview(); };
                header.TextChanged += (_, _) => { if (model is not null && model.SetCell(0, column, header.Text)) UpdatePreview(); };
                Grid.SetRow(header, 0);
                Grid.SetColumn(header, column);
                grid.Children.Add(header);
                var alignment = new ComboBox
                {
                    ItemsSource = new[] { "Default", "Left", "Center", "Right" },
                    SelectedIndex = Math.Clamp((int)model.Alignments[column], 0, 3),
                    MinWidth = 96,
                    Margin = new Thickness(1, 0, 3, 4)
                };
                AutomationProperties.SetName(alignment, "Column " + (column + 1).ToString(CultureInfo.InvariantCulture) + " alignment");
                alignment.SelectionChanged += (_, _) =>
                {
                    if (model is null || alignment.SelectedIndex < 0) return;
                    model.SetAlignment(column, (NotebookTableAlignment)alignment.SelectedIndex);
                    UpdatePreview();
                };
                Grid.SetRow(alignment, 1);
                Grid.SetColumn(alignment, column);
                grid.Children.Add(alignment);
                for (int rowIndex = 0; rowIndex < model.Rows.Count; rowIndex++)
                {
                    int dataRow = rowIndex;
                    var cell = new TextBox
                    {
                        Text = model.Rows[dataRow][column],
                        MinWidth = 110,
                        MaxWidth = 260,
                        Margin = new Thickness(1, 1, 3, 1)
                    };
                    AutomationProperties.SetName(cell, "Row " + (dataRow + 2).ToString(CultureInfo.InvariantCulture) +
                        " column " + (column + 1).ToString(CultureInfo.InvariantCulture));
                    cell.GotFocus += (_, _) => { selectedRow = dataRow + 1; selectedColumn = column; UpdatePreview(); };
                    cell.TextChanged += (_, _) => { if (model is not null && model.SetCell(dataRow + 1, column, cell.Text)) UpdatePreview(); };
                    Grid.SetRow(cell, dataRow + 2);
                    Grid.SetColumn(cell, column);
                    grid.Children.Add(cell);
                }
            }
        }
        void LoadTable(int index)
        {
            if (index < 0 || index >= tables.Length) return;
            currentTable = tables[index];
            model = currentTable.Model.Clone();
            selectedRow = 0;
            selectedColumn = 0;
            RebuildGrid();
            UpdatePreview();
            detail.Text = currentTable.Label + ". Edit cells directly; operations update the exact preview before Apply. Ctrl+Z restores the previous table after applying.";
        }
        tableChoice.SelectionChanged += (_, _) => LoadTable(tableChoice.SelectedIndex);
        addRow.Click += (_, _) =>
        {
            if (model is null) return;
            int at = selectedRow >= 1 ? Math.Min(model.Rows.Count, selectedRow) : model.Rows.Count;
            if (!model.InsertRow(at)) return;
            selectedRow = at + 1;
            RebuildGrid();
            UpdatePreview();
            detail.Text = "Inserted a row with " + model.Header.Count.ToString(CultureInfo.InvariantCulture) + " empty cell(s).";
        };
        removeRow.Click += (_, _) =>
        {
            if (model is null || selectedRow < 1 || selectedRow > model.Rows.Count) return;
            int index = selectedRow - 1;
            if (!model.RemoveRow(index)) return;
            selectedRow = model.Rows.Count == 0 ? 0 : Math.Min(selectedRow, model.Rows.Count);
            if (selectedRow == 0 && model.Rows.Count > 0) selectedRow = 1;
            RebuildGrid();
            UpdatePreview();
            detail.Text = "Removed one body row. The header row remains.";
        };
        rowUp.Click += (_, _) =>
        {
            if (model is null || selectedRow < 2 || selectedRow > model.Rows.Count) return;
            if (!model.MoveRow(selectedRow - 1, -1)) return;
            selectedRow--;
            RebuildGrid();
            UpdatePreview();
            detail.Text = "Moved the selected row up.";
        };
        rowDown.Click += (_, _) =>
        {
            if (model is null || selectedRow < 1 || selectedRow >= model.Rows.Count) return;
            if (!model.MoveRow(selectedRow - 1, 1)) return;
            selectedRow++;
            RebuildGrid();
            UpdatePreview();
            detail.Text = "Moved the selected row down.";
        };
        addColumn.Click += (_, _) =>
        {
            if (model is null) return;
            int at = Math.Min(selectedColumn + 1, model.Header.Count);
            if (!model.InsertColumn(at)) return;
            selectedColumn = at;
            RebuildGrid();
            UpdatePreview();
            detail.Text = "Inserted an empty column after the selected column.";
        };
        removeColumn.Click += (_, _) =>
        {
            if (model is null || model.Header.Count <= 1 || selectedColumn < 0 || selectedColumn >= model.Header.Count) return;
            if (!model.RemoveColumn(selectedColumn)) return;
            selectedColumn = Math.Min(selectedColumn, model.Header.Count - 1);
            RebuildGrid();
            UpdatePreview();
            detail.Text = "Removed the selected column. At least one column remains.";
        };
        colLeft.Click += (_, _) =>
        {
            if (model is null || selectedColumn <= 0 || selectedColumn >= model.Header.Count) return;
            if (!model.MoveColumn(selectedColumn, -1)) return;
            selectedColumn--;
            RebuildGrid();
            UpdatePreview();
            detail.Text = "Moved the selected column left.";
        };
        colRight.Click += (_, _) =>
        {
            if (model is null || selectedColumn < 0 || selectedColumn >= model.Header.Count - 1) return;
            if (!model.MoveColumn(selectedColumn, 1)) return;
            selectedColumn++;
            RebuildGrid();
            UpdatePreview();
            detail.Text = "Moved the selected column right.";
        };
        var actions = WriterActions(dialog);
        bool applyRequested = false;
        var apply = WriterAction(actions, "Apply table", () =>
        {
            if (model is null || currentTable is null) return;
            applyRequested = true;
            dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Loaded += (_, _) =>
        {
            var first = grid.Children.OfType<TextBox>().FirstOrDefault();
            first?.Focus();
        };
        if (tables.Length > 1) tableChoice.SelectedIndex = initialIndex;
        else LoadTable(initialIndex);
        if (WorkspaceDialog.Show(dialog, this) != true || !applyRequested || closing || activeTask is null ||
            focusSessionId != capturedSession || ActiveNotebookPageId != page ||
            !ReferenceEquals(ActiveNotebookSource, editor) || editor.Text != original || model is null || currentTable is null)
        {
            if (activeTask is not null && applyRequested) Status.Text = "Table or page changed. No table edit was applied.";
            return;
        }
        var freshTables = NotebookTableAssistant.FindTables(original);
        var freshTable = freshTables.FirstOrDefault(table => table.Start == currentTable.Start && table.Raw == currentTable.Raw);
        if (freshTable is null)
        {
            Status.Text = "The original table is no longer at that exact source span. Reopen the table editor.";
            return;
        }
        string? updated = NotebookTableAssistant.ApplyModel(original, freshTable, model);
        if (updated is null)
        {
            Status.Text = "Table update was declined because the source span changed.";
            return;
        }
        editor.SelectAll();
        editor.SelectedText = updated;
        editor.Select(Math.Min(freshTable.Start, editor.Text.Length), 0);
        RestoreNotebookSelection();
        Status.Text = "Table updated (" + model.Header.Count.ToString(CultureInfo.InvariantCulture) + " column(s), " +
            model.Rows.Count.ToString(CultureInfo.InvariantCulture) + " row(s)). One undoable edit; Ctrl+Z restores the exact original table.";
        RefreshNotebookReferenceBadges();
    }

    /// <summary>Lists footnote definitions, uses, missing references and duplicates with navigation and edit entry points.</summary>
    private void ShowNotebookFootnotes()
    {
        if (closing || activeTask is null) return;
        var editor = ActiveNotebookSource;
        Guid capturedSession = focusSessionId, page = ActiveNotebookPageId;
        string original = editor.Text;
        var report = NotebookFootnotes.Scan(original);
        var dialog = WriterDialog("Footnotes and references",
            "Parsed footnote identities from the exact source. Missing uses and duplicate definitions get explicit badges. Rename previews exact token replacements and applies as one undoable edit; unrelated Markdown is never normalized.",
            out var panel, 720);
        var summary = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Text = report.Definitions.Length.ToString(CultureInfo.InvariantCulture) + " definition(s) · " +
                report.Uses.Length.ToString(CultureInfo.InvariantCulture) + " use(s) · " +
                report.MissingCount.ToString(CultureInfo.InvariantCulture) + " missing · " +
                report.DuplicateCount.ToString(CultureInfo.InvariantCulture) + " duplicate · " +
                report.UnusedCount.ToString(CultureInfo.InvariantCulture) + " unused."
        };
        var list = new ListBox
        {
            ItemsSource = report.Items,
            DisplayMemberPath = nameof(NotebookFootnoteItem.Display),
            MinHeight = 160,
            MaxHeight = 240
        };
        AutomationProperties.SetName(list, "Footnote labels and definitions");
        var detail = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
            Text = report.Items.Length == 0
                ? "No footnote definitions or uses on this page. Insert footnote… adds a unique label and definition at the selection."
                : "Select a label to navigate to its definition or first use, insert a new footnote, or preview an explicit rename."
        };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        panel.Children.Add(new Label { Content = "Footnote labels", Target = list });
        panel.Children.Add(list);
        panel.Children.Add(detail);
        var actions = WriterActions(dialog);
        var intent = NotebookFootnoteIntent.None;
        string? chosenLabel = null;
        int chosenOffset = 0, chosenLength = 0;
        var goDefinition = WriterAction(actions, "Go to definition", () =>
        {
            if (list.SelectedItem is NotebookFootnoteItem { FirstDefinitionOffset: int offset, FirstDefinitionLength: int length } item)
            {
                chosenLabel = item.Label;
                chosenOffset = offset;
                chosenLength = length;
                intent = NotebookFootnoteIntent.Definition;
                dialog.DialogResult = true;
            }
        });
        goDefinition.IsEnabled = false;
        var goUse = WriterAction(actions, "Go to first use", () =>
        {
            if (list.SelectedItem is NotebookFootnoteItem { FirstUseOffset: int offset, FirstUseLength: int length } item)
            {
                chosenLabel = item.Label;
                chosenOffset = offset;
                chosenLength = length;
                intent = NotebookFootnoteIntent.FirstUse;
                dialog.DialogResult = true;
            }
        });
        goUse.IsEnabled = false;
        var rename = WriterAction(actions, "Rename label…", () =>
        {
            if (list.SelectedItem is not NotebookFootnoteItem item) return;
            chosenLabel = item.Label;
            intent = NotebookFootnoteIntent.Rename;
            dialog.DialogResult = true;
        });
        rename.IsEnabled = false;
        WorkspacePicker.Action(actions, "Insert footnote…", "Add", () =>
        {
            intent = NotebookFootnoteIntent.Insert;
            dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        list.SelectionChanged += (_, _) =>
        {
            var item = list.SelectedItem as NotebookFootnoteItem;
            goDefinition.IsEnabled = item?.FirstDefinitionOffset is not null;
            goUse.IsEnabled = item?.FirstUseOffset is not null;
            rename.IsEnabled = item is not null;
            if (item is not null) detail.Text = item.Display + " · first definition " +
                (item.FirstDefinitionOffset is int definitionOffset ? definitionOffset.ToString(CultureInfo.InvariantCulture) : "none") +
                " · first use " + (item.FirstUseOffset is int useOffset ? useOffset.ToString(CultureInfo.InvariantCulture) : "none");
        };
        list.MouseDoubleClick += (_, _) =>
        {
            if (goDefinition.IsEnabled) goDefinition.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            else if (goUse.IsEnabled) goUse.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        if (report.Items.Length > 0) list.SelectedIndex = 0;
        dialog.Loaded += (_, _) => list.Focus();
        if (WorkspaceDialog.Show(dialog, this) != true || intent == NotebookFootnoteIntent.None || closing || activeTask is null ||
            focusSessionId != capturedSession || ActiveNotebookPageId != page ||
            !ReferenceEquals(ActiveNotebookSource, editor) || editor.Text != original)
        {
            if (intent != NotebookFootnoteIntent.None && activeTask is not null)
                Status.Text = "Footnote action cancelled or source changed. No edit was made.";
            return;
        }
        if (intent is NotebookFootnoteIntent.Definition or NotebookFootnoteIntent.FirstUse)
        {
            if (chosenOffset < 0 || chosenLength <= 0 || chosenOffset + chosenLength > editor.Text.Length)
            {
                Status.Text = "The footnote label span is outside the current source. Reopen footnotes.";
                return;
            }
            editor.Select(chosenOffset, chosenLength);
            editor.ScrollToLine(editor.GetLineIndexFromCharacterIndex(chosenOffset));
            RestoreNotebookSelection();
            Status.Text = (intent == NotebookFootnoteIntent.Definition ? "Selected definition marker " : "Selected first use ") +
                (chosenLabel is null ? "" : "[^" + chosenLabel + "]") + ". Source unchanged.";
            return;
        }
        if (intent == NotebookFootnoteIntent.Insert) ShowNotebookFootnoteInsert();
        else if (intent == NotebookFootnoteIntent.Rename && chosenLabel is not null) ShowNotebookFootnoteRename(chosenLabel);
    }

    /// <summary>Previews and inserts a generated unique footnote reference plus appended definition.</summary>
    private void ShowNotebookFootnoteInsert()
    {
        if (closing || activeTask is null) return;
        if (!PrepareActiveSourceSelection()) return;
        var editor = ActiveNotebookSource;
        Guid capturedSession = focusSessionId, page = ActiveNotebookPageId;
        string original = editor.Text;
        int start = editor.SelectionStart, length = editor.SelectionLength;
        string selected = editor.SelectedText.Trim();
        var dialog = WriterDialog("Insert footnote",
            "Adds a reference at the verified selection and appends one definition without normalizing existing Markdown. A blank or duplicate label is replaced with a generated unique label.",
            out var panel, 640);
        var label = new TextBox { Text = "", Margin = new Thickness(0, 0, 0, 6), ToolTip = "Optional label. Letters, numbers, hyphens and underscores; blank generates a unique label." };
        AutomationProperties.SetName(label, "New footnote label");
        var body = new TextBox
        {
            Text = selected,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 96,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        AutomationProperties.SetName(body, "Footnote definition text");
        var preview = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 150,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 4, 0, 0)
        };
        AutomationProperties.SetName(preview, "Proposed source with inserted footnote");
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        panel.Children.Add(new Label { Content = "Footnote label (optional)", Target = label });
        panel.Children.Add(label);
        panel.Children.Add(new Label { Content = "Footnote text", Target = body });
        panel.Children.Add(body);
        panel.Children.Add(new Label { Content = "Proposed source preview", Target = preview });
        panel.Children.Add(preview);
        panel.Children.Add(detail);
        var actions = WriterActions(dialog);
        NotebookFootnoteInsertResult? current = null;
        var apply = WriterAction(actions, "Insert footnote", () =>
        {
            if (current is { Success: true }) dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void RefreshPreview()
        {
            var plan = NotebookFootnotes.PlanInsert(original, start, length, body.Text, label.Text);
            current = plan;
            preview.Text = plan.Success ? plan.Updated : "";
            detail.Text = plan.Message + (plan.Success ? " Generated label: [^" + plan.Label + "]." : "");
            apply.IsEnabled = plan.Success;
        }
        label.TextChanged += (_, _) => RefreshPreview();
        body.TextChanged += (_, _) => RefreshPreview();
        dialog.Loaded += (_, _) => body.Focus();
        RefreshPreview();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || focusSessionId != capturedSession ||
            ActiveNotebookPageId != page || !ReferenceEquals(ActiveNotebookSource, editor) || editor.Text != original)
        {
            if (activeTask is not null) Status.Text = "Footnote insertion cancelled or source changed. No edit was made.";
            return;
        }
        var fresh = NotebookFootnotes.PlanInsert(original, start, length, body.Text, label.Text);
        if (!fresh.Success)
        {
            Status.Text = fresh.Message + " No change applied.";
            return;
        }
        editor.SelectAll();
        editor.SelectedText = fresh.Updated;
        editor.Select(Math.Min(fresh.ReferenceOffset + fresh.ReferenceLength, editor.Text.Length), 0);
        RestoreNotebookSelection();
        Status.Text = fresh.Message + " One undoable edit; Ctrl+Z restores the previous source.";
        RefreshNotebookReferenceBadges();
    }

    /// <summary>Previews and applies an explicit token rename for one parsed footnote label.</summary>
    private void ShowNotebookFootnoteRename(string oldLabel)
    {
        if (closing || activeTask is null) return;
        var editor = ActiveNotebookSource;
        Guid capturedSession = focusSessionId, page = ActiveNotebookPageId;
        string original = editor.Text;
        var dialog = WriterDialog("Rename footnote",
            "Renames only exact parsed definition and use tokens for the chosen label. Preview shows the complete source; another existing label and invalid characters are declined, and unrelated Markdown is untouched.",
            out var panel, 660);
        var currentLabel = new TextBlock { Text = "Current label: [^" + oldLabel + "]", Margin = new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap };
        var newLabel = new TextBox { Text = oldLabel, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(newLabel, "New footnote label");
        var preview = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 180,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 4, 0, 0)
        };
        AutomationProperties.SetName(preview, "Exact source rename preview");
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        panel.Children.Add(currentLabel);
        panel.Children.Add(new Label { Content = "New label (letters, numbers, hyphens or underscores)", Target = newLabel });
        panel.Children.Add(newLabel);
        panel.Children.Add(new Label { Content = "Exact source preview", Target = preview });
        panel.Children.Add(preview);
        panel.Children.Add(detail);
        var actions = WriterActions(dialog);
        NotebookFootnoteRenameResult? current = null;
        var apply = WriterAction(actions, "Apply rename", () =>
        {
            if (current is { Success: true }) dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void RefreshPreview()
        {
            var plan = NotebookFootnotes.PlanRename(original, oldLabel, newLabel.Text);
            current = plan;
            preview.Text = plan.Success ? plan.Updated : "";
            detail.Text = plan.Message + (plan.Success ? " Changed tokens: " +
                string.Join(", ", plan.Replacements.Select(change => "line " + change.Line.ToString(CultureInfo.InvariantCulture))) + "." : "");
            apply.IsEnabled = plan.Success;
        }
        newLabel.TextChanged += (_, _) => RefreshPreview();
        dialog.Loaded += (_, _) => { newLabel.Focus(); newLabel.SelectAll(); };
        RefreshPreview();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || focusSessionId != capturedSession ||
            ActiveNotebookPageId != page || !ReferenceEquals(ActiveNotebookSource, editor) || editor.Text != original)
        {
            if (activeTask is not null) Status.Text = "Footnote rename cancelled or source changed. No edit was made.";
            return;
        }
        var fresh = NotebookFootnotes.PlanRename(original, oldLabel, newLabel.Text);
        if (!fresh.Success)
        {
            Status.Text = fresh.Message + " No change applied.";
            return;
        }
        editor.SelectAll();
        editor.SelectedText = fresh.Updated;
        string newToken = "[^" + newLabel.Text.Trim() + "]";
        int selected = fresh.Updated.IndexOf(newToken, StringComparison.Ordinal);
        editor.Select(selected < 0 ? 0 : selected, selected < 0 ? 0 : newToken.Length);
        RestoreNotebookSelection();
        Status.Text = fresh.Message + " One undoable edit; Ctrl+Z restores every previous label token.";
        RefreshNotebookReferenceBadges();
    }
}
