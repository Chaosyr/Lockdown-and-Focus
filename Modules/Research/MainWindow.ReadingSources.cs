using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Writing;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private sealed record PassageCommentRow(PassageComment Comment, ResearchPassageLocation Location, bool Stale, string Label);

    private const double CommentMarginWidth = 26;

    private PassageComment[] passageComments = Array.Empty<PassageComment>();

    private string? passageCommentTask;

    private string? passageCommentLoadError;

    private bool syncingComparisonScroll;

    /// <summary>Clears task-local comment state and hides the margin without touching notebook content.</summary>
    private void ResetReadingSourcesState()
    {
        passageComments = Array.Empty<PassageComment>();
        passageCommentTask = null;
        passageCommentLoadError = null;
        if (NotebookCommentCanvas is not null) NotebookCommentCanvas.Children.Clear();
        if (NotebookCommentMargin is not null) NotebookCommentMargin.Visibility = Visibility.Collapsed;
        if (NotebookCommentColumn is not null) NotebookCommentColumn.Width = new GridLength(0);
    }

    /// <summary>Loads this task's comments once for margin and review display without creating files.</summary>
    private void EnsurePassageCommentsLoaded()
    {
        if (activeTask is null)
        {
            passageComments = Array.Empty<PassageComment>();
            passageCommentTask = null;
            passageCommentLoadError = null;
            return;
        }
        string task = activeTask.TaskName;
        if (passageCommentTask == task) return;
        passageCommentTask = task;
        try
        {
            passageComments = focusStore.LoadPassageComments(task);
            passageCommentLoadError = null;
        }
        catch (Exception exception)
        {
            passageComments = Array.Empty<PassageComment>();
            passageCommentLoadError = exception.Message;
        }
    }

    /// <summary>Shows compact margin markers for comments on the primary notebook page without editing source.</summary>
    private void RefreshPassageCommentMargin()
    {
        if (closing || activeTask is null || NotebookCommentMargin is null || NotebookCommentCanvas is null ||
            NotebookCommentColumn is null)
        {
            if (NotebookCommentMargin is not null) NotebookCommentMargin.Visibility = Visibility.Collapsed;
            if (NotebookCommentColumn is not null) NotebookCommentColumn.Width = new GridLength(0);
            return;
        }
        if (NotebookPanel.Visibility != Visibility.Visible)
        {
            NotebookCommentMargin.Visibility = Visibility.Collapsed;
            NotebookCommentColumn.Width = new GridLength(0);
            return;
        }
        EnsurePassageCommentsLoaded();
        var pages = NotebookWorkspace.Pages(companion);
        var page = CurrentNotebookPage();
        var markers = PassageComments.Markers(passageComments, pages, page.Id);
        NotebookCommentCanvas.Children.Clear();
        if (markers.Length == 0)
        {
            NotebookCommentMargin.Visibility = Visibility.Collapsed;
            NotebookCommentColumn.Width = new GridLength(0);
            NotebookCommentMargin.ToolTip = "No passage comments on the active page.";
            return;
        }
        NotebookCommentMargin.Visibility = Visibility.Visible;
        NotebookCommentColumn.Width = new GridLength(CommentMarginWidth);
        string header = $"{markers.Length} passage comment marker{(markers.Length == 1 ? "" : "s")} on {page.Title}." +
            (passageCommentLoadError is null ? "" : " Comment file could not be loaded: " + passageCommentLoadError);
        NotebookCommentMargin.ToolTip = header + " Select a marker to jump to its saved passage.";
        AutomationProperties.SetName(NotebookCommentCanvas, "Passage comment margin for " + page.Title);
        AutomationProperties.SetHelpText(NotebookCommentCanvas, header + " Select a marker to jump to the saved passage.");
        double height = NotebookCommentCanvas.ActualHeight > 0
            ? NotebookCommentCanvas.ActualHeight
            : Math.Max(80, markers.Length * 24);
        int lineCount = Math.Max(1, NotebookMinimap.LineCount(NotebookText.Text ?? ""));
        double previous = -22;
        foreach (var marker in markers)
        {
            var button = new Button
            {
                Content = marker.Glyph,
                Tag = marker.Id,
                Width = 20,
                Height = 20,
                Padding = new Thickness(0),
                Margin = new Thickness(0),
                FontSize = 11,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Focusable = true,
                ToolTip = marker.Label
            };
            AutomationProperties.SetName(button, marker.Label);
            AutomationProperties.SetHelpText(button, "Jump to the saved passage for this private comment without editing page text.");
            Guid id = marker.Id;
            button.Click += (_, _) => JumpToPassageCommentId(id);
            double ratio = lineCount <= 1 ? 0 : Math.Clamp(marker.Line / (double)(lineCount - 1), 0, 1);
            double target = ratio * Math.Max(0, height - 20);
            double top = Math.Max(target, previous + 22);
            previous = top;
            Canvas.SetTop(button, top);
            Canvas.SetLeft(button, (CommentMarginWidth - 22) / 2);
            NotebookCommentCanvas.Children.Add(button);
        }
    }

    /// <summary>Recomputes margin marker positions after the notebook layout changes.</summary>
    /// <param name="sender">Comment margin canvas requesting layout.</param>
    /// <param name="e">Size change details ignored except as a refresh trigger.</param>
    private void NotebookCommentMargin_SizeChanged(object sender, SizeChangedEventArgs e) => RefreshPassageCommentMargin();

    /// <summary>Finds a cached comment by identity and jumps only when its page is visible.</summary>
    /// <param name="id">Comment identity from a margin marker.</param>
    private void JumpToPassageCommentId(Guid id)
    {
        var comment = passageComments.FirstOrDefault(item => item.Id == id);
        if (comment is null)
        {
            Status.Text = "The passage comment changed. Reopen passage comments to see the latest version.";
            return;
        }
        JumpToPassageComment(comment);
    }

    /// <summary>Opens one verified notebook passage and reports stale anchors without selecting missing text.</summary>
    /// <param name="comment">Saved private passage comment.</param>
    private void JumpToPassageComment(PassageComment comment)
    {
        if (closing || activeTask is null) return;
        var pages = NotebookWorkspace.Pages(companion);
        var location = PassageComments.Locate(comment, pages);
        if (!location.PageFound || !location.Verified)
        {
            Status.Text = "Passage comment · " + location.Message + " No stale selection was opened.";
            return;
        }
        var page = pages.FirstOrDefault(item => item.Id == comment.PageId);
        if (page is null)
        {
            Status.Text = "Passage comment · " + location.Message + " No stale selection was opened.";
            return;
        }
        if (page.Id != ActiveNotebookPageId)
            ActivateNotebookReferencePage(page);
        var editor = ActiveNotebookSource;
        if (ActiveNotebookPageId != page.Id)
        {
            Status.Text = "Could not activate " + page.Title + ". The passage was not selected.";
            return;
        }
        if (location.Offset < 0 || location.Length < 0 || location.Offset + location.Length > editor.Text.Length)
        {
            Status.Text = "Passage comment · The notebook page changed before navigation. Re-link the passage.";
            return;
        }
        editor.Select(location.Offset, location.Length);
        editor.ScrollToLine(Math.Max(0, Math.Min(location.Line, Math.Max(0, editor.LineCount - 1))));
        RestoreNotebookSelection();
        SaveTaskCheckpoint();
        Status.Text = "Passage comment · " + location.Message +
            (PassageComments.IsStale(comment, location) ? " Stale anchor detected; selection uses the verified fallback." : "");
        RefreshPassageCommentMargin();
    }

    /// <summary>Opens the task-local passage comment review pane with explicit draft Save and Cancel.</summary>
    private void ShowPassageComments()
    {
        if (closing || activeTask is null || activeTask.TaskName.Length == 0) return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        PassageComment[] original;
        try
        {
            original = focusStore.LoadPassageComments(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load passage comments", error.Message);
            return;
        }
        passageComments = original;
        passageCommentTask = taskName;
        passageCommentLoadError = null;
        var draft = original.ToList();
        Guid? selectedId = null;
        var dialog = WriterDialog("Passage comments",
            "Attach private notes to selected notebook passages. Comments are stored separately, never insert text into the page, and appear as margin markers with a review pane where they can be resolved or reopened.",
            out var panel, 760);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(summary, "Passage comment summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        var search = new TextBox { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(search, "Search passage comments");
        AutomationProperties.SetHelpText(search, "Filter comments by literal words in notes, excerpts or heading anchors. Filtering changes nothing.");
        panel.Children.Add(new Label { Content = "Search comments", Target = search });
        panel.Children.Add(search);
        var statusFilter = new ComboBox
        {
            ItemsSource = PassageComments.Filters,
            SelectedIndex = 0,
            Margin = new Thickness(0, 0, 0, 6),
            HorizontalAlignment = HorizontalAlignment.Left,
            MinWidth = 130
        };
        AutomationProperties.SetName(statusFilter, "Comment state filter");
        AutomationProperties.SetHelpText(statusFilter, "Choose All, Open or Resolved comments. Filtering changes nothing.");
        panel.Children.Add(new Label { Content = "Comment state", Target = statusFilter });
        panel.Children.Add(statusFilter);
        var list = new ListBox
        {
            DisplayMemberPath = nameof(PassageCommentRow.Label),
            MinHeight = 100,
            MaxHeight = 180,
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(list, "Saved passage comments");
        AutomationProperties.SetHelpText(list, "Select a comment to inspect its page, excerpt, note and stale-anchor status.");
        panel.Children.Add(list);
        var detail = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 94,
            MaxHeight = 170,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(detail, "Selected passage comment details");
        panel.Children.Add(detail);
        var editActions = new WrapPanel();
        panel.Children.Add(editActions);
        var addButton = WorkspacePicker.ActionButton(editActions, "Add from selection…", "Add");
        var editButton = WorkspacePicker.ActionButton(editActions, "Edit note…", "Edit");
        var toggleButton = WorkspacePicker.ActionButton(editActions, "Resolve", "Check");
        var jumpButton = WorkspacePicker.ActionButton(editActions, "Jump to passage", "Forward");
        var removeButton = WorkspacePicker.ActionButton(editActions, "Remove selected", "Close");
        AutomationProperties.SetHelpText(addButton, "Create a private comment from the exact current notebook selection.");
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        var saveButton = WorkspacePicker.ActionButton(actions, "Save comments", "Save");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;

        PassageCommentRow? Selected() => list.SelectedItem as PassageCommentRow;
        void SelectRow()
        {
            var row = Selected();
            bool hasRow = row is not null;
            WorkspacePicker.SetActionState(addButton, true, "Create a private comment from the exact current notebook selection.", "");
            WorkspacePicker.SetActionState(editButton, hasRow, "Edit the private note while keeping the saved passage locator.", "Select a comment first.");
            WorkspacePicker.SetActionState(toggleButton, hasRow,
                row?.Comment.Resolved == true ? "Reopen this resolved comment without discarding its note." : "Mark this comment resolved without deleting it.",
                "Select a comment first.");
            toggleButton.Content = row?.Comment.Resolved == true ? "Reopen" : "Resolve";
            bool verified = row is not null && row.Location.PageFound && row.Location.Verified;
            WorkspacePicker.SetActionState(jumpButton, verified,
                "Open and select the verified notebook passage without changing page text.",
                row is null ? "Select a comment first." : "The saved page, heading or excerpt locator is stale or missing.");
            WorkspacePicker.SetActionState(removeButton, hasRow,
                "Remove this comment from the draft and backup before saving.",
                "Select a comment first.");
            WorkspacePicker.SetActionState(saveButton, !PassageComments.SameDeck(original, draft.ToArray()),
                "Save the reviewed passage comments for this task with backup and stale-change checks.",
                "No unsaved comment changes.");
            if (!hasRow)
            {
                detail.Text = draft.Count == 0
                    ? "No passage comments saved. Select notebook text and choose Add from selection to create one."
                    : "Select a comment to inspect its saved page, excerpt, private note and anchor status.";
                return;
            }
            var pageTitle = NotebookWorkspace.Pages(companion).FirstOrDefault(page => page.Id == row!.Comment.PageId)?.Title ?? "Missing page";
            string anchor = row!.Comment.Anchor.Length == 0 ? "(none)" : row.Comment.Anchor;
            string excerpt = row.Comment.Excerpt.Length == 0 ? "(heading-only locator)" : row.Comment.Excerpt;
            string state = row.Comment.Resolved ? "Resolved" : "Open";
            string stale = row.Stale ? "Stale locator · " + row.Location.Message : row.Location.Message;
            detail.Text = $"Status: {state}\nPage: {pageTitle}\nHeading anchor: {anchor}\n" +
                $"Exact excerpt:\n{excerpt}\nPrivate note:\n{row.Comment.Note}\n" +
                $"Captured: {row.Comment.CreatedAt.ToLocalTime():g}\nAssociation: {stale}";
        }
        void Refresh(Guid? keep)
        {
            var pages = NotebookWorkspace.Pages(companion);
            string filterStatus = statusFilter.SelectedItem as string ?? PassageComments.All;
            var filtered = PassageComments.Filter(draft.ToArray(), search.Text, filterStatus);
            var rows = filtered.Select(comment =>
            {
                var location = PassageComments.Locate(comment, pages);
                bool stale = PassageComments.IsStale(comment, location);
                string pageTitle = pages.FirstOrDefault(page => page.Id == comment.PageId)?.Title ?? "Missing page";
                string label = (comment.Resolved ? "Resolved" : "Open") + (stale ? " · stale anchor" : "") +
                    " · " + pageTitle + " · " + comment.ListLabel;
                return new PassageCommentRow(comment, location, stale, label);
            }).ToArray();
            list.ItemsSource = rows;
            var target = keep is Guid id ? rows.FirstOrDefault(row => row.Comment.Id == id) : null;
            list.SelectedItem = target ?? (rows.Length > 0 ? rows[0] : null);
            summary.Text = PassageComments.Summary(draft.ToArray()) +
                (passageCommentLoadError is null ? "" : " · Stored comment file error: " + passageCommentLoadError);
            SelectRow();
        }
        search.TextChanged += (_, _) => Refresh(Selected()?.Comment.Id);
        statusFilter.SelectionChanged += (_, _) => Refresh(Selected()?.Comment.Id);
        list.SelectionChanged += (_, _) => SelectRow();
        addButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session) return;
            var link = CaptureResearchPassage(out string message);
            if (link is null)
            {
                status.Text = message;
                return;
            }
            var created = ShowPassageCommentEditor(dialog, link, null, out string failure);
            if (created is null)
            {
                if (failure.Length > 0) status.Text = failure;
                return;
            }
            draft.Add(created);
            selectedId = created.Id;
            status.Text = "Added a private comment to the draft. Choose Save comments to keep it.";
            Refresh(selectedId);
        };
        editButton.Click += (_, _) =>
        {
            var row = Selected();
            if (row is null) return;
            var edited = ShowPassageCommentEditor(dialog, row.Comment.Passage, row.Comment, out string failure);
            if (edited is null)
            {
                if (failure.Length > 0) status.Text = failure;
                return;
            }
            int index = draft.FindIndex(item => item.Id == edited.Id);
            if (index < 0) return;
            draft[index] = edited;
            selectedId = edited.Id;
            status.Text = "Updated the note in the draft. Choose Save comments to keep it.";
            Refresh(selectedId);
        };
        toggleButton.Click += (_, _) =>
        {
            var row = Selected();
            if (row is null) return;
            var changed = PassageComments.SetResolved(row.Comment, !row.Comment.Resolved);
            int index = draft.FindIndex(item => item.Id == changed.Id);
            if (index < 0) return;
            draft[index] = changed;
            selectedId = changed.Id;
            status.Text = changed.Resolved ? "Marked resolved in the draft." : "Reopened in the draft.";
            Refresh(selectedId);
        };
        jumpButton.Click += (_, _) =>
        {
            var row = Selected();
            if (row is null) return;
            JumpToPassageComment(row.Comment);
            status.Text = Status.Text;
            Refresh(selectedId);
        };
        removeButton.Click += (_, _) =>
        {
            var row = Selected();
            if (row is null) return;
            if (!FocusDialog.Confirm(dialog, "Remove this passage comment?\n\n" + row.Comment.Note, "Remove passage comment"))
                return;
            draft.RemoveAll(item => item.Id == row.Comment.Id);
            selectedId = null;
            status.Text = "Removed the comment from the draft. Choose Save comments to keep the change.";
            Refresh(null);
        };
        saveButton.Click += (_, _) =>
        {
            try
            {
                var updated = draft.ToArray();
                if (!PassageComments.ValidDeck(updated))
                {
                    status.Text = "One or more comments are invalid. Check notes and locators before saving.";
                    return;
                }
                if (closing || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
                {
                    status.Text = "The task or session changed. Reopen passage comments before saving.";
                    return;
                }
                focusStore.SavePassageComments(taskName, original, updated);
                passageComments = updated;
                passageCommentTask = taskName;
                passageCommentLoadError = null;
                RefreshPassageCommentMargin();
                dialog.DialogResult = true;
            }
            catch (Exception exception)
            {
                status.Text = "Could not save passage comments: " + exception.Message;
            }
        };
        Refresh(null);
        dialog.Loaded += (_, _) => search.Focus();
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Creates or edits one private comment while keeping its passage locator and page text unchanged.</summary>
    /// <param name="owner">Review pane or workspace owner.</param>
    /// <param name="link">Exact captured or saved passage locator.</param>
    /// <param name="existing">Existing comment being edited, or null to create a new one.</param>
    /// <param name="failure">Visible failure reason or empty when canceled.</param>
    /// <returns>Validated comment ready for the draft, or null when canceled or invalid.</returns>
    private PassageComment? ShowPassageCommentEditor(Window owner, ResearchPassageLink link, PassageComment? existing,
        out string failure)
    {
        failure = "";
        var pages = NotebookWorkspace.Pages(companion);
        string pageTitle = pages.FirstOrDefault(page => page.Id == link.PageId)?.Title ?? "Missing page";
        var dialog = WriterDialog(existing is null ? "Add passage comment" : "Edit passage comment",
            "Write a private note for this exact notebook passage. The page source is not edited; comments are stored separately and are excluded from ordinary Markdown exports unless explicitly requested.",
            out var panel, 640);
        string locator = "Page: " + pageTitle + Environment.NewLine +
            (link.Anchor.Length == 0 ? "Heading anchor: (none)" : "Heading anchor: " + link.Anchor) + Environment.NewLine +
            "Exact excerpt:" + Environment.NewLine + (link.Excerpt.Length == 0 ? "(heading-only locator)" : link.Excerpt);
        AddResearchInput(panel, "Saved passage locator", locator, true,
            "Read-only passage locator stored separately from page text. Editing the note never changes the excerpt or heading.", true);
        var note = AddResearchInput(panel, "Private note", existing?.Note ?? "", true,
            "Private note shown in the review pane and margin marker tooltip. Required; outer whitespace is trimmed.", false);
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        var actions = WriterActions(dialog);
        PassageComment? result = null;
        var save = WorkspacePicker.ActionButton(actions, existing is null ? "Add comment" : "Save note", "Save");
        save.Click += (_, _) =>
        {
            PassageComment? built;
            if (existing is null)
            {
                built = PassageComments.Create(Guid.NewGuid(), link.PageId, link.Anchor, link.Excerpt, note.Text,
                    DateTimeOffset.Now, out string error);
                if (built is null) { issue.Text = error; return; }
            }
            else
            {
                built = PassageComments.Edit(existing, note.Text, out string error);
                if (built is null) { issue.Text = error; return; }
            }
            result = built;
            dialog.DialogResult = true;
        };
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Loaded += (_, _) => note.Focus();
        if (WorkspaceDialog.Show(dialog, owner) != true) return null;
        if (result is null) failure = "The passage comment could not be created. Check the note and locator.";
        return result;
    }

    /// <summary>Opens a two-pane exact textual comparison of selected excerpts or explicitly chosen local documents.</summary>
    private void ShowSourceComparison()
    {
        if (closing || activeTask is null) return;
        string leftSource = "", rightSource = "", leftLabel = "Left source", rightLabel = "Right source";
        var dialog = WriterDialog("Source comparison",
            "Compare selected notebook excerpts or explicitly chosen local documents in two independent panes. Optional synchronized scrolling aligns relative positions. Only exact textual line differences are shown; this does not judge factual accuracy or contradiction, and both originals stay unchanged.",
            out var panel, 940);
        var syncCheck = new CheckBox
        {
            Content = "Sync scroll alignment",
            IsChecked = false,
            Margin = new Thickness(0, 0, 0, 6),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        AutomationProperties.SetName(syncCheck, "Synchronize comparison scrolling");
        AutomationProperties.SetHelpText(syncCheck, "When checked, scrolling one pane maps the relative position to the other pane. Both panes still scroll independently when unchecked.");
        panel.Children.Add(syncCheck);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(summary, "Source comparison summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        var leftTitle = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) };
        var rightTitle = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) };
        AutomationProperties.SetName(leftTitle, "Left comparison source label");
        AutomationProperties.SetName(rightTitle, "Right comparison source label");
        var leftButtons = new WrapPanel();
        var rightButtons = new WrapPanel();
        var leftPageButton = WorkspacePicker.ActionButton(leftButtons, "Use active page", "Note");
        var leftSelectionButton = WorkspacePicker.ActionButton(leftButtons, "Use selection", "Edit");
        var leftFileButton = WorkspacePicker.ActionButton(leftButtons, "Open local file…", "Search");
        var rightPageButton = WorkspacePicker.ActionButton(rightButtons, "Use active page", "Note");
        var rightSelectionButton = WorkspacePicker.ActionButton(rightButtons, "Use selection", "Edit");
        var rightFileButton = WorkspacePicker.ActionButton(rightButtons, "Open local file…", "Search");
        AutomationProperties.SetHelpText(leftFileButton, "Choose an explicit local text document for the left pane. Remote content is never fetched.");
        AutomationProperties.SetHelpText(rightFileButton, "Choose an explicit local text document for the right pane. Remote content is never fetched.");
        var leftBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalContentAlignment = VerticalAlignment.Top, Padding = new Thickness(6)
        };
        var rightBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalContentAlignment = VerticalAlignment.Top, Padding = new Thickness(6)
        };
        AutomationProperties.SetName(leftBox, "Left source text");
        AutomationProperties.SetName(rightBox, "Right source text");
        AutomationProperties.SetHelpText(leftBox, "Exact left source lines with a ≠ marker before lines that differ textually. The original is not edited.");
        AutomationProperties.SetHelpText(rightBox, "Exact right source lines with a ≠ marker before lines that differ textually. The original is not edited.");
        var leftPane = new DockPanel { Margin = new Thickness(0, 0, 4, 0), MinHeight = 260 };
        var rightPane = new DockPanel { Margin = new Thickness(4, 0, 0, 0), MinHeight = 260 };
        DockPanel.SetDock(leftTitle, Dock.Top);
        DockPanel.SetDock(leftButtons, Dock.Top);
        leftPane.Children.Add(leftTitle);
        leftPane.Children.Add(leftButtons);
        leftPane.Children.Add(leftBox);
        DockPanel.SetDock(rightTitle, Dock.Top);
        DockPanel.SetDock(rightButtons, Dock.Top);
        rightPane.Children.Add(rightTitle);
        rightPane.Children.Add(rightButtons);
        rightPane.Children.Add(rightBox);
        var grid = new Grid { MinHeight = 300, Margin = new Thickness(0, 0, 0, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0) });
        grid.Children.Add(leftPane);
        grid.Children.Add(rightPane);
        panel.Children.Add(grid);
        void ArrangePanes(bool stacked)
        {
            if (stacked)
            {
                grid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
                grid.ColumnDefinitions[1].Width = new GridLength(0);
                grid.RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
                grid.RowDefinitions[1].Height = new GridLength(1, GridUnitType.Star);
                Grid.SetRow(leftPane, 0);
                Grid.SetColumn(leftPane, 0);
                Grid.SetRow(rightPane, 1);
                Grid.SetColumn(rightPane, 0);
                leftPane.Margin = new Thickness(0, 0, 0, 4);
                rightPane.Margin = new Thickness(0, 4, 0, 0);
                grid.MinHeight = 520;
            }
            else
            {
                grid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
                grid.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
                grid.RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
                grid.RowDefinitions[1].Height = new GridLength(0);
                Grid.SetRow(leftPane, 0);
                Grid.SetColumn(leftPane, 0);
                Grid.SetRow(rightPane, 0);
                Grid.SetColumn(rightPane, 1);
                leftPane.Margin = new Thickness(0, 0, 4, 0);
                rightPane.Margin = new Thickness(4, 0, 0, 0);
                grid.MinHeight = 300;
            }
        }
        var differenceLabel = new TextBlock { Text = "Exact textual differences", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) };
        panel.Children.Add(differenceLabel);
        var differenceBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MinHeight = 86, MaxHeight = 170,
            Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(differenceBox, "Exact textual difference list");
        panel.Children.Add(differenceBox);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        var copyButton = WorkspacePicker.ActionButton(actions, "Copy differences", "Copy");
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;

        void RefreshComparison()
        {
            var result = SourceComparison.Compare(leftLabel, leftSource, rightLabel, rightSource);
            leftTitle.Text = leftLabel + (leftSource.Length == 0
                ? " · empty" : " · " + SourceComparison.LineCount(leftSource).ToString("N0", CultureInfo.InvariantCulture) + " lines");
            rightTitle.Text = rightLabel + (rightSource.Length == 0
                ? " · empty" : " · " + SourceComparison.LineCount(rightSource).ToString("N0", CultureInfo.InvariantCulture) + " lines");
            leftBox.Text = SourceComparison.Decorate(leftSource, true, result);
            rightBox.Text = SourceComparison.Decorate(rightSource, false, result);
            differenceBox.Text = result.DifferencePreview;
            summary.Text = result.Summary;
            WorkspacePicker.SetActionState(copyButton, !result.Identical,
                "Copy the exact textual difference list to the clipboard.",
                "The compared sources have no textual differences to copy yet.");
        }
        void SetSide(bool left, string label, string source)
        {
            if (left)
            {
                leftLabel = label;
                leftSource = source;
            }
            else
            {
                rightLabel = label;
                rightSource = source;
            }
            RefreshComparison();
        }
        void UsePage(bool left)
        {
            var page = CurrentNotebookPage();
            SetSide(left, "Notebook page · " + page.Title, page.Text);
            status.Text = "Loaded the current in-memory notebook page. No source was changed.";
        }
        void UseSelection(bool left)
        {
            if (!PrepareActiveSourceSelection())
            {
                status.Text = "The active formatted selection cannot map to exact source text. Switch to source editing or select prose.";
                return;
            }
            string selected = ActiveNotebookSource.SelectedText;
            if (selected.Length == 0)
            {
                status.Text = "Select notebook text first. No text is captured automatically.";
                return;
            }
            SetSide(left, "Notebook selection · " + ActiveNotebookPage().Title, selected);
            status.Text = $"Captured {selected.Length.ToString("N0", CultureInfo.InvariantCulture)} selected characters for comparison only. The notebook was not edited.";
        }
        void OpenLocalFile(bool left)
        {
            var file = new Microsoft.Win32.OpenFileDialog
            {
                Title = left ? "Choose left local document" : "Choose right local document",
                Filter = "Text documents|*.txt;*.md;*.markdown;*.csv;*.json;*.xml;*.log;*.cs|All files|*.*",
                CheckFileExists = true,
                Multiselect = false
            };
            if (file.ShowDialog(dialog) != true) return;
            if (!SourceComparison.TryReadLocalText(file.FileName, out string loaded, out string error))
            {
                status.Text = error;
                return;
            }
            SetSide(left, "Local file · " + Path.GetFileName(file.FileName), loaded);
            status.Text = "Loaded the chosen local text for comparison only. The file was not changed and nothing was fetched.";
        }
        void SyncScroll(TextBox fromBox, TextBox toBox)
        {
            if (syncingComparisonScroll || syncCheck.IsChecked != true || closing) return;
            var from = NotebookScrollSurface(fromBox);
            var to = NotebookScrollSurface(toBox);
            if (from is null || to is null || from.ScrollableHeight <= 0) return;
            syncingComparisonScroll = true;
            try
            {
                to.ScrollToVerticalOffset(NotebookLayoutPreferences.MapScroll(from.VerticalOffset, from.ScrollableHeight, to.ScrollableHeight));
            }
            finally { syncingComparisonScroll = false; }
        }
        leftPageButton.Click += (_, _) => UsePage(true);
        rightPageButton.Click += (_, _) => UsePage(false);
        leftSelectionButton.Click += (_, _) => UseSelection(true);
        rightSelectionButton.Click += (_, _) => UseSelection(false);
        leftFileButton.Click += (_, _) => OpenLocalFile(true);
        rightFileButton.Click += (_, _) => OpenLocalFile(false);
        syncCheck.Checked += (_, _) => { status.Text = "Synchronized scrolling enabled for relative pane alignment."; };
        syncCheck.Unchecked += (_, _) => { status.Text = "Synchronized scrolling disabled. Each pane scrolls independently."; };
        leftBox.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, args) =>
        {
            if (args.VerticalChange != 0) SyncScroll(leftBox, rightBox);
        }));
        rightBox.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, args) =>
        {
            if (args.VerticalChange != 0) SyncScroll(rightBox, leftBox);
        }));
        copyButton.Click += (_, _) => WorkspacePicker.CopyText(differenceBox.Text, message => status.Text = message, "textual differences");
        dialog.SizeChanged += (_, args) => ArrangePanes(args.NewSize.Width > 0 && args.NewSize.Width < 720);
        UsePage(true);
        ArrangePanes(false);
        RefreshComparison();
        dialog.Loaded += (_, _) =>
        {
            ArrangePanes(dialog.ActualWidth > 0 && dialog.ActualWidth < 720);
            leftBox.Focus();
        };
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Builds and exports an explicitly selected local research ZIP bundle with manifest preview.</summary>
    private void ShowResearchExportBundle()
    {
        if (closing || activeTask is null || activeTask.TaskName.Length == 0) return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        NotebookPage[] allPages = NotebookWorkspace.Pages(companion);
        Dictionary<string, ResearchNote> notes;
        CitationPassageLink[] citationPassages;
        ResearchQuestion[] questions;
        PassageComment[] comments;
        try
        {
            notes = focusStore.LoadResearch(taskName);
            citationPassages = focusStore.LoadCitationPassages(taskName);
            questions = focusStore.LoadResearchQuestions(taskName);
            comments = focusStore.LoadPassageComments(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load research export data", error.Message);
            return;
        }
        var knownResources = new Dictionary<string, (string Name, string Group)>(StringComparer.Ordinal);
        foreach (var pair in retainedTabs)
        {
            if (ResearchNote.Key(pair.Value) is not string key || knownResources.ContainsKey(key)) continue;
            knownResources[key] = (pair.Value.VisibleName, pair.Value.Group ?? "");
        }
        var resources = notes.Where(pair => pair.Value != ResearchNote.Empty).Select(pair =>
        {
            string resourceName, resourceGroup;
            if (knownResources.TryGetValue(pair.Key, out var known))
            {
                resourceName = known.Name;
                resourceGroup = known.Group;
            }
            else
            {
                resourceName = "Resource " + ShortResearchKey(pair.Key);
                resourceGroup = "";
            }
            return new ResearchExportResource(pair.Key, resourceName, resourceGroup, pair.Value);
        }).OrderBy(resource => resource.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();

        var dialog = WriterDialog("Research export bundle",
            "Choose notes, resource metadata, citations and captured excerpts for a local ZIP archive. A manifest is always included and every selected file is listed before export. Cookies, browser storage, secrets, unrelated local files and private resource annotations are never included; private passage comments are excluded unless explicitly checked.",
            out var panel, 780);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(summary, "Research export bundle summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);

        panel.Children.Add(new TextBlock { Text = "1. Notebook pages", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var pageChecks = new List<(NotebookPage Page, CheckBox Box)>();
        var pagesHost = new StackPanel();
        foreach (var page in allPages)
        {
            var box = new CheckBox
            {
                Content = page.Title + " · " + page.Text.Length.ToString("N0", CultureInfo.InvariantCulture) + " source units",
                IsChecked = true,
                Margin = new Thickness(0, 0, 0, 3),
                Tag = page.Id
            };
            AutomationProperties.SetName(box, "Include notebook page " + page.Title);
            AutomationProperties.SetHelpText(box, "Include the exact current Markdown as a separate file. Notebook source is never changed.");
            pagesHost.Children.Add(box);
            pageChecks.Add((page, box));
        }
        if (allPages.Length == 0)
            pagesHost.Children.Add(new TextBlock { Text = "No notebook pages available." });
        var pagesScroll = new ScrollViewer
        {
            Content = pagesHost,
            MaxHeight = 140,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(pagesScroll, "Notebook pages available for export");
        panel.Children.Add(pagesScroll);

        panel.Children.Add(new TextBlock { Text = "2. Resources for metadata and citations", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var resourceChecks = new List<(ResearchExportResource Resource, CheckBox Box)>();
        var resourcesHost = new StackPanel();
        foreach (var resource in resources)
        {
            string detail = resource.Group.Length == 0 ? "" : " · " + resource.Group;
            string noteState = resource.Note.Completeness == "Missing" ? "" : " · citation " + resource.Note.Completeness;
            var box = new CheckBox
            {
                Content = resource.Name + detail + noteState,
                IsChecked = true,
                Margin = new Thickness(0, 0, 0, 3),
                Tag = resource.Key
            };
            AutomationProperties.SetName(box, "Include research resource " + resource.Name);
            AutomationProperties.SetHelpText(box, "Include the selected resource in group metadata and citation export. Private annotations are excluded from metadata.");
            resourcesHost.Children.Add(box);
            resourceChecks.Add((resource, box));
        }
        if (resources.Length == 0)
            resourcesHost.Children.Add(new TextBlock { Text = "No saved resource metadata or citations for this task." });
        var resourcesScroll = new ScrollViewer
        {
            Content = resourcesHost,
            MaxHeight = 140,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(resourcesScroll, "Research resources available for export");
        panel.Children.Add(resourcesScroll);

        panel.Children.Add(new TextBlock { Text = "3. Content categories", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        int excerptLinks = citationPassages.Length + questions.Sum(question => question.Passages.Length);
        var metadataCheck = new CheckBox
        {
            Content = "Group metadata (category, reading state, citation state, locator and source fields; private annotations excluded)",
            IsChecked = true, Margin = new Thickness(0, 0, 0, 3)
        };
        var citationsCheck = new CheckBox
        {
            Content = "Entered citations with review state",
            IsChecked = true, Margin = new Thickness(0, 0, 0, 3)
        };
        var excerptsCheck = new CheckBox
        {
            Content = "Captured passage excerpts (" + excerptLinks.ToString("N0", CultureInfo.InvariantCulture) + " saved citation or research-question passage links)",
            IsChecked = true, Margin = new Thickness(0, 0, 0, 3)
        };
        var commentsCheck = new CheckBox
        {
            Content = "Private passage comments (" + comments.Length.ToString("N0", CultureInfo.InvariantCulture) + " saved) · excluded by default",
            IsChecked = false, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(metadataCheck, "Include group metadata");
        AutomationProperties.SetHelpText(metadataCheck, "Include resource group metadata without private annotations.");
        AutomationProperties.SetName(citationsCheck, "Include citations");
        AutomationProperties.SetHelpText(citationsCheck, "Include user-entered citations with Reviewed or Draft state.");
        AutomationProperties.SetName(excerptsCheck, "Include captured excerpts");
        AutomationProperties.SetHelpText(excerptsCheck, "Include saved citation passages and research question passages with exact excerpts.");
        AutomationProperties.SetName(commentsCheck, "Include private passage comments");
        AutomationProperties.SetHelpText(commentsCheck, "Off by default. When checked, private passage comments for checked notebook pages are exported in a separate comments file, never inserted into page Markdown.");
        panel.Children.Add(metadataCheck);
        panel.Children.Add(citationsCheck);
        panel.Children.Add(excerptsCheck);
        panel.Children.Add(commentsCheck);

        panel.Children.Add(new TextBlock { Text = "4. Destination file", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var destinationBox = new TextBox
        {
            IsReadOnly = true, Text = "", Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "No destination chosen yet. No file is written until Export bundle is activated."
        };
        AutomationProperties.SetName(destinationBox, "Export destination");
        panel.Children.Add(new Label { Content = "ZIP destination (nothing is written until export)", Target = destinationBox });
        panel.Children.Add(destinationBox);
        var destinationActions = new WrapPanel();
        panel.Children.Add(destinationActions);
        var chooseButton = WorkspacePicker.ActionButton(destinationActions, "Choose destination…", "Save");
        AutomationProperties.SetHelpText(chooseButton, "Choose a local ZIP destination path. No file is written until Export bundle is activated.");

        panel.Children.Add(new TextBlock { Text = "5. Contents preview · manifest", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 3) });
        var previewBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MinHeight = 120, MaxHeight = 220,
            Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(previewBox, "Research export contents manifest preview");
        AutomationProperties.SetHelpText(previewBox, "Live manifest preview listing every selected archive file and its byte size and checksum. No file is written while previewing.");
        panel.Children.Add(previewBox);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        var exportButton = WorkspacePicker.ActionButton(actions, "Export bundle", "Save");
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;

        string destination = "";
        ResearchExportRequest BuildRequest() => new(
            taskName,
            allPages,
            pageChecks.Where(item => item.Box.IsChecked == true).Select(item => item.Page.Id).ToArray(),
            resources,
            resourceChecks.Where(item => item.Box.IsChecked == true).Select(item => item.Resource.Key).ToArray(),
            citationPassages,
            questions,
            comments,
            metadataCheck.IsChecked == true,
            citationsCheck.IsChecked == true,
            excerptsCheck.IsChecked == true,
            commentsCheck.IsChecked == true);
        void RefreshPreview()
        {
            var request = BuildRequest();
            var built = ResearchExportBundle.Build(request, DateTimeOffset.Now, out string error);
            if (built is null)
            {
                previewBox.Text = "Cannot export yet: " + error;
                summary.Text = "No exportable selection · " + error;
                WorkspacePicker.SetActionState(exportButton, false, "Write the selected local ZIP archive with manifest.", error);
                return;
            }
            previewBox.Text = built.Manifest;
            string dest = destination.Length == 0 ? "destination not chosen" : destination;
            summary.Text = built.Summary + " · Destination: " + dest +
                (destination.Length == 0 ? " · Choose a destination before exporting." : " · Nothing written yet.");
            WorkspacePicker.SetActionState(exportButton, destination.Length > 0,
                "Write the selected research bundle ZIP to the chosen destination.",
                "Choose a destination file before exporting.");
        }
        foreach (var item in pageChecks)
        {
            item.Box.Checked += (_, _) => RefreshPreview();
            item.Box.Unchecked += (_, _) => RefreshPreview();
        }
        foreach (var item in resourceChecks)
        {
            item.Box.Checked += (_, _) => RefreshPreview();
            item.Box.Unchecked += (_, _) => RefreshPreview();
        }
        metadataCheck.Checked += (_, _) => RefreshPreview();
        metadataCheck.Unchecked += (_, _) => RefreshPreview();
        citationsCheck.Checked += (_, _) => RefreshPreview();
        citationsCheck.Unchecked += (_, _) => RefreshPreview();
        excerptsCheck.Checked += (_, _) => RefreshPreview();
        excerptsCheck.Unchecked += (_, _) => RefreshPreview();
        commentsCheck.Checked += (_, _) => RefreshPreview();
        commentsCheck.Unchecked += (_, _) => RefreshPreview();
        chooseButton.Click += (_, _) =>
        {
            var file = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Choose research export destination",
                Filter = "ZIP archive (*.zip)|*.zip",
                DefaultExt = ".zip",
                AddExtension = true,
                FileName = "ResearchExport.zip",
                OverwritePrompt = true
            };
            if (file.ShowDialog(dialog) != true) return;
            destination = file.FileName;
            destinationBox.Text = destination;
            destinationBox.ToolTip = "Chosen destination for the local ZIP export. No file is written until Export bundle is activated.";
            status.Text = "Destination selected. Nothing has been written yet. Review the manifest preview, then choose Export bundle.";
            RefreshPreview();
        };
        exportButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                status.Text = "The task or session changed. Reopen the export dialog before exporting.";
                return;
            }
            if (destination.Length == 0)
            {
                status.Text = "Choose a destination file first.";
                return;
            }
            var built = ResearchExportBundle.Build(BuildRequest(), DateTimeOffset.Now, out string error);
            if (built is null)
            {
                status.Text = error;
                return;
            }
            try
            {
                File.WriteAllBytes(destination, built.ZipBytes);
                status.Text = $"Exported {built.Files.Length.ToString("N0", CultureInfo.InvariantCulture)} files ({built.TotalBytes.ToString("N0", CultureInfo.InvariantCulture)} uncompressed bytes) to {destination}.";
            }
            catch (Exception exception)
            {
                status.Text = "Could not write the research bundle: " + exception.Message;
            }
        };
        RefreshPreview();
        dialog.Loaded += (_, _) => chooseButton.Focus();
        WorkspaceDialog.Show(dialog, this);
    }
}
