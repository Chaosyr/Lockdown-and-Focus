using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>
    /// Opens the active task's research capture inbox for explicit staging, review, merge and dismissal.
    /// </summary>
    /// <remarks>
    /// Clipboard text is read only after the user activates the explicit paste button inside a capture draft;
    /// there is no clipboard monitor, timer or background poll. Links stay inert text and are never opened or fetched.
    /// Queue edits are committed only by Save changes with backup and stale-write checks. Merging requires a preview
    /// and confirmation, appends to a chosen existing notebook page without replacing its text, and leaves the original
    /// browser or notebook source unchanged. Cancel discards queue edits and leaves the saved inbox untouched.
    /// </remarks>
    private void ShowResearchInbox()
    {
        if (closing)
            return;
        string taskName = activeTask?.TaskName ?? "";
        Guid session = focusSessionId;
        bool available = activeTask is not null && taskName.Length > 0;
        ResearchInboxItem[] original;
        if (available)
        {
            try
            {
                original = focusStore.LoadResearchInbox(taskName);
            }
            catch (Exception exception)
            {
                WorkspaceDialog.ShowReport(this, "Could not load research inbox", exception.Message);
                return;
            }
        }
        else
        {
            original = Array.Empty<ResearchInboxItem>();
        }
        var draft = original.ToList();
        NotebookPage[] pagesAtOpen = available ? NotebookWorkspace.Pages(companion) : Array.Empty<NotebookPage>();

        var dialog = WriterDialog("Research capture inbox",
            "Stage links or excerpts explicitly for this task, review the exact text that will be kept, then merge a chosen capture into an existing notebook page or dismiss it. The inbox is task-local. Nothing is captured from the clipboard automatically, no link is opened or fetched, and the original source stays unchanged. Save changes commits the queue with a backup and stale-change check; Cancel discards queue edits.",
            out var panel, 760);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(summary, "Research inbox summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);

        var filters = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        var search = new TextBox
        {
            Width = 250, Margin = new Thickness(0, 0, 8, 4),
            ToolTip = "Filter staged captures by literal words in title, source, kind or body. Filtering changes nothing."
        };
        AutomationProperties.SetName(search, "Search staged research captures");
        AutomationProperties.SetHelpText(search, "Type literal words to filter the review list. Filtering never edits captures, notebook pages or saved data.");
        var kindFilter = new ComboBox
        {
            ItemsSource = ResearchInbox.KindFilters, SelectedIndex = 0,
            MinWidth = 120, Margin = new Thickness(0, 0, 8, 4)
        };
        AutomationProperties.SetName(kindFilter, "Capture kind filter");
        AutomationProperties.SetHelpText(kindFilter, "Choose All kinds, Link or Excerpt to narrow the review list. Filtering changes nothing.");
        filters.Children.Add(new Label { Content = "Search", Target = search, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(search);
        filters.Children.Add(new Label { Content = "Kind", Target = kindFilter, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(kindFilter);
        panel.Children.Add(filters);

        panel.Children.Add(new TextBlock { Text = "Explicit capture", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var captureRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        var captureSelection = WorkspacePicker.Action(captureRow, "Capture notebook selection", "Add", () => { });
        var captureLink = WorkspacePicker.Action(captureRow, "Capture link…", "Note", () => { });
        var captureExcerpt = WorkspacePicker.Action(captureRow, "Capture excerpt…", "Note", () => { });
        AutomationProperties.SetName(captureSelection, "Capture selected notebook text into research inbox draft");
        AutomationProperties.SetHelpText(captureSelection, "Read the current notebook selection once and add its exact text to the draft queue. Notebook text is never changed and nothing is saved until Save changes.");
        AutomationProperties.SetName(captureLink, "Capture a link into research inbox draft");
        AutomationProperties.SetHelpText(captureLink, "Open a draft form for a link title, inert target and optional note. No link is opened or fetched.");
        AutomationProperties.SetName(captureExcerpt, "Capture an excerpt into research inbox draft");
        AutomationProperties.SetHelpText(captureExcerpt, "Open a draft form for an excerpt title, optional source label and exact text. No page or file is read automatically.");
        panel.Children.Add(captureRow);

        panel.Children.Add(new TextBlock { Text = "Staged captures", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 3) });
        var list = new ListBox
        {
            DisplayMemberPath = nameof(ResearchInboxItem.Label),
            MinHeight = 128, MaxHeight = 190,
            Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(list, "Staged research captures");
        AutomationProperties.SetHelpText(list, "Use Up and Down to review staged captures. Shift+F10 opens row actions. Nothing is merged, opened or dismissed without an explicit action.");
        panel.Children.Add(list);
        var empty = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4), Visibility = Visibility.Collapsed };
        AutomationProperties.SetLiveSetting(empty, AutomationLiveSetting.Polite);
        panel.Children.Add(empty);

        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            Height = 148, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Exact staged capture text preview");
        AutomationProperties.SetHelpText(preview, "Read-only preview of the exact text kept for the selected capture. Reviewing never saves, opens or changes anything.");
        panel.Children.Add(new Label { Content = "Exact text kept for the selected capture", Target = preview });
        panel.Children.Add(preview);
        var details = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(details, "Selected capture source details");
        AutomationProperties.SetLiveSetting(details, AutomationLiveSetting.Polite);
        panel.Children.Add(details);

        var reviewRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        var editButton = WorkspacePicker.Action(reviewRow, "Edit capture…", "Edit", () => { });
        var copyButton = WorkspacePicker.Action(reviewRow, "Copy capture", "Copy", () => { });
        var dismissButton = WorkspacePicker.Action(reviewRow, "Dismiss from queue…", "Delete", () => { });
        AutomationProperties.SetName(editButton, "Edit selected staged capture");
        AutomationProperties.SetHelpText(editButton, "Edit the selected draft capture's title, source or body. The change stays in this draft until Save changes.");
        AutomationProperties.SetName(copyButton, "Copy selected staged capture text");
        AutomationProperties.SetHelpText(copyButton, "Copy the exact kept text of the selected capture. This changes neither the queue nor notebook pages.");
        AutomationProperties.SetName(dismissButton, "Dismiss selected staged capture from draft queue");
        AutomationProperties.SetHelpText(dismissButton, "Remove only this queue entry from the draft after confirmation. Original notebook or browser text is unchanged; Save changes commits the removal.");
        panel.Children.Add(reviewRow);

        panel.Children.Add(new TextBlock { Text = "Accept into notebook", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 3) });
        var mergeRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        var pageCombo = new ComboBox
        {
            DisplayMemberPath = nameof(NotebookPage.Title),
            MinWidth = 230, Margin = new Thickness(0, 0, 8, 4)
        };
        AutomationProperties.SetName(pageCombo, "Merge target notebook page");
        AutomationProperties.SetHelpText(pageCombo, "Choose an existing notebook page in the active task. Merging appends the previewed text without replacing existing content.");
        pageCombo.ItemsSource = pagesAtOpen;
        if (available)
            pageCombo.SelectedItem = pagesAtOpen.FirstOrDefault(page => page.Id == ActiveNotebookPageId) ?? pagesAtOpen.FirstOrDefault();
        var mergeButton = WorkspacePicker.Action(mergeRow, "Merge into notebook…", "Save", () => { });
        AutomationProperties.SetName(mergeButton, "Merge selected staged capture into chosen notebook page");
        AutomationProperties.SetHelpText(mergeButton, "Show the exact text and target page for confirmation, then append it to that notebook page. Original source text is retained and the queue entry is removed from this draft.");
        mergeRow.Children.Add(new Label { Content = "Target page", Target = pageCombo, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        mergeRow.Children.Add(pageCombo);
        mergeRow.Children.Add(mergeButton);
        panel.Children.Add(mergeRow);

        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(feedback, "Research inbox feedback");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);

        var actions = WriterActions(dialog);
        var saveButton = WorkspacePicker.Action(actions, "Save changes", "Save", () => { });
        AutomationProperties.SetName(saveButton, "Save research inbox queue changes");
        AutomationProperties.SetHelpText(saveButton, "Store the reviewed task-local queue with a backup and stale-change check. Notebook pages already merged remain changed.");
        var cancelButton = WorkspacePicker.Action(actions, available ? "Cancel" : "Close", "Close", () => dialog.DialogResult = false);
        cancelButton.IsCancel = true;
        AutomationProperties.SetName(cancelButton, available ? "Cancel research inbox edits" : "Close research inbox");

        bool refreshing = false;

        NotebookPage[] CurrentPages() => available ? NotebookWorkspace.Pages(companion) : Array.Empty<NotebookPage>();

        Dictionary<Guid, string> PageTitles() => CurrentPages()
            .GroupBy(page => page.Id)
            .ToDictionary(group => group.Key, group => group.First().Title);

        bool NotebookSelectionReady() => available && !closing && activeTask is not null &&
            NotebookAvailable(MainContentFrame.Content) && NotebookPanel.Visibility == Visibility.Visible;

        void UpdateSelection()
        {
            var selected = list.SelectedItem as ResearchInboxItem;
            preview.Text = selected?.FormattedText ?? "";
            details.Text = selected is null
                ? (available ? "Select a staged capture to preview the exact kept text." : "No active task. The task-local inbox is unavailable until a task session is active.")
                : ResearchInbox.SourceDetails(selected, PageTitles());
            bool canUse = available && selected is not null;
            WorkspacePicker.SetActionState(editButton, canUse,
                "Edit the selected staged capture in this draft. Saved queue data is unchanged until Save changes.",
                !available ? "Open a task session first." : "Choose a staged capture first.");
            WorkspacePicker.SetActionState(dismissButton, canUse,
                "Dismiss only the selected queue entry from this draft after confirmation. Original source text is unchanged.",
                !available ? "Open a task session first." : "Choose a staged capture first.");
            WorkspacePicker.SetActionState(mergeButton, canUse && pageCombo.SelectedItem is NotebookPage,
                "Preview the exact kept text and target page, then confirm before appending to the notebook page.",
                !available ? "Open a task session first." :
                selected is null ? "Choose a staged capture first." :
                pageCombo.SelectedItem is not NotebookPage ? "Choose a target notebook page first." :
                "Choose a staged capture and target notebook page first.");
            copyButton.IsEnabled = selected is not null;
            WorkspacePicker.SetActionState(captureSelection, NotebookSelectionReady(),
                "Read the current notebook selection once and add its exact text to the draft queue. Notebook text is not changed.",
                !available ? "Open a task session first." : "Open the notebook and select text first; nothing is captured automatically.");
            WorkspacePicker.SetActionState(captureLink, available,
                "Open a draft form for a link title, inert target and optional note. No link is opened or fetched.",
                "Open a task session first.");
            WorkspacePicker.SetActionState(captureExcerpt, available,
                "Open a draft form for an excerpt title, optional source label and exact text. No file is read automatically.",
                "Open a task session first.");
            pageCombo.IsEnabled = available && pageCombo.Items.Count > 0;
        }

        void Refresh(string? keepId = null)
        {
            if (refreshing) return;
            refreshing = true;
            try
            {
                Guid? previous = keepId is not null && Guid.TryParse(keepId, out Guid parsed)
                    ? parsed
                    : (list.SelectedItem as ResearchInboxItem)?.Id;
                ResearchInboxItem[] matching = available
                    ? ResearchInbox.Filter(draft, search.Text, kindFilter.SelectedItem as string)
                    : Array.Empty<ResearchInboxItem>();
                list.ItemsSource = matching;
                list.SelectedItem = matching.FirstOrDefault(item => item.Id == previous) ?? matching.FirstOrDefault();
                UpdateSelection();
                empty.Visibility = matching.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                empty.Text = !available
                    ? "No active task. Open a task session to review its task-local research inbox. Nothing is monitored, captured or opened automatically."
                    : matching.Length == 0
                        ? (draft.Count == 0
                            ? "The staging queue is empty. Capture a notebook selection, link or excerpt explicitly. Original source text stays unchanged."
                            : "No staged captures match the current search and kind filter. Clear the search or choose All kinds.")
                        : "";
                string counts = available
                    ? ResearchInbox.Summary(draft.ToArray()) + (matching.Length == draft.Count ? "" : string.Format(CultureInfo.InvariantCulture, " · {0:N0} matching filter", matching.Length))
                    : "No active task · Research capture inbox is disabled until a task session is active.";
                summary.Text = counts;
                AutomationProperties.SetItemStatus(summary, counts);
                bool dirty = available && !ResearchInbox.SameCatalogue(draft.ToArray(), original);
                WorkspacePicker.SetActionState(saveButton, dirty,
                    "Store the reviewed queue with a backup and stale-change check. Notebook pages already merged remain changed.",
                    !available ? "Open a task session first." : "No queue changes to save.");
            }
            finally { refreshing = false; }
        }

        void AddDraft(ResearchInboxItem item, string message)
        {
            if (!ResearchInbox.ValidCatalogue(draft.ToArray()) || draft.Any(existing => existing.Id == item.Id))
            {
                feedback.Text = "The draft queue could not accept this capture because its identity conflicted. Nothing was changed.";
                Refresh();
                return;
            }
            draft.Add(item);
            Refresh(item.Id.ToString());
            feedback.Text = message;
        }

        ResearchInboxItem? ShowCaptureDraft(string kind, ResearchInboxItem? editing, string initialTitle, string initialSource, string initialBody)
        {
            if (closing || !available || activeTask is null)
                return null;
            string taskAtDraft = taskName;
            Guid sessionAtDraft = session;
            bool link = kind == ResearchInbox.LinkKind;
            string actionLabel = editing is null ? "Add to queue" : "Update staged capture";
            var edit = WriterDialog(editing is null
                    ? (link ? "Capture link" : "Capture excerpt")
                    : "Edit staged capture",
                (link
                    ? "Enter a short title, inert link target and optional note. The link stays plain text and is never opened, fetched or validated against a server."
                    : "Enter a short title, optional source label and the exact excerpt text. The excerpt is kept without an authored length ceiling.") +
                " Nothing reaches the task-local queue or notebook until you explicitly add or update this draft, then save the queue.",
                out var editPanel, 640);
            var titleBox = new TextBox { Text = initialTitle, Margin = new Thickness(0, 0, 0, 4) };
            var sourceBox = new TextBox { Text = initialSource, Margin = new Thickness(0, 0, 0, 4) };
            var bodyBox = new TextBox
            {
                Text = initialBody, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                Height = 130, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4)
            };
            AutomationProperties.SetName(titleBox, "Capture title");
            AutomationProperties.SetHelpText(titleBox, "Short title shown in the review queue. Control characters and line breaks are not allowed.");
            AutomationProperties.SetName(sourceBox, link ? "Inert link target" : "Optional source label");
            AutomationProperties.SetHelpText(sourceBox, link
                ? "Enter the link address or reference as inert text. It is never opened or fetched automatically and cannot contain line breaks or control characters."
                : "Optional label naming where the excerpt came from. It is kept as text and cannot contain line breaks or control characters.");
            AutomationProperties.SetName(bodyBox, link ? "Optional link note" : "Exact excerpt text");
            AutomationProperties.SetHelpText(bodyBox, link
                ? "Optional note merged below the link reference. Text is preserved exactly without a length ceiling."
                : "Exact excerpt text preserved without an authored length ceiling. Nothing is captured from the clipboard automatically.");
            editPanel.Children.Add(new Label { Content = "Title", Target = titleBox });
            editPanel.Children.Add(titleBox);
            editPanel.Children.Add(new Label { Content = link ? "Link target (inert text)" : "Source label (optional)", Target = sourceBox });
            editPanel.Children.Add(sourceBox);
            editPanel.Children.Add(new Label { Content = link ? "Optional note" : "Excerpt text (kept exactly)", Target = bodyBox });
            editPanel.Children.Add(bodyBox);

            var pasteRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            var pasteButton = WorkspacePicker.Action(pasteRow, link ? "Paste clipboard into link target" : "Paste clipboard into excerpt", "Paste", () => { });
            AutomationProperties.SetName(pasteButton, link ? "Paste clipboard text into inert link target" : "Paste clipboard text into exact excerpt");
            AutomationProperties.SetHelpText(pasteButton, "Read clipboard text once when you activate this button. The app never monitors or polls the clipboard.");
            editPanel.Children.Add(pasteRow);

            var editPreview = new TextBox
            {
                IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                Height = 148, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4)
            };
            AutomationProperties.SetName(editPreview, "Exact capture merge text preview");
            AutomationProperties.SetHelpText(editPreview, "Read-only preview of the exact text kept if this draft is added to the queue and later merged.");
            editPanel.Children.Add(new Label { Content = "Exact text that will be kept", Target = editPreview });
            editPanel.Children.Add(editPreview);
            var editFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            AutomationProperties.SetLiveSetting(editFeedback, AutomationLiveSetting.Polite);
            editPanel.Children.Add(editFeedback);

            var editActions = WriterActions(edit);
            var confirm = WorkspacePicker.Action(editActions, actionLabel, "Add", () => { });
            WorkspacePicker.Action(editActions, "Cancel", "Close", () => edit.DialogResult = false).IsCancel = true;
            ResearchInboxItem? result = null;
            ResearchInboxItem? BuildCandidate(out string error)
            {
                error = "";
                if (editing is null)
                    return ResearchInbox.Create(Guid.NewGuid(), kind, titleBox.Text, sourceBox.Text, bodyBox.Text, DateTimeOffset.Now, null, out error);
                return ResearchInbox.Edit(editing, titleBox.Text, sourceBox.Text, bodyBox.Text, out error);
            }
            void RefreshDraftPreview()
            {
                ResearchInboxItem? candidate = BuildCandidate(out string error);
                editPreview.Text = ResearchInbox.FormatText(kind, titleBox.Text, sourceBox.Text, bodyBox.Text);
                WorkspacePicker.SetActionState(confirm, candidate is not null,
                    editing is null
                        ? "Add this reviewed capture to the task-local inbox draft. Save changes stores the queue."
                        : "Update the selected capture in this task-local inbox draft. Save changes stores the queue.",
                    candidate is null ? error : "Fix the capture fields before continuing.");
                editFeedback.Text = candidate is null
                    ? error
                    : "Preview only. Nothing is added, saved or opened until you choose " + actionLabel + ".";
            }
            titleBox.TextChanged += (_, _) => RefreshDraftPreview();
            sourceBox.TextChanged += (_, _) => RefreshDraftPreview();
            bodyBox.TextChanged += (_, _) => RefreshDraftPreview();
            pasteButton.Click += (_, _) =>
            {
                try
                {
                    if (!Clipboard.ContainsText())
                    {
                        editFeedback.Text = "Clipboard contains no text. Nothing was pasted.";
                        return;
                    }
                    string pasted = Clipboard.GetText();
                    if (link)
                        sourceBox.Text = pasted.Trim();
                    else
                        bodyBox.Text = pasted;
                    RefreshDraftPreview();
                    editFeedback.Text = link
                        ? "Pasted clipboard text into the inert link target once. It is not opened or fetched; nothing is stored until " + actionLabel + "."
                        : "Pasted clipboard text into the excerpt field once, exactly as copied. Nothing is stored until " + actionLabel + ".";
                }
                catch (Exception exception)
                {
                    editFeedback.Text = "Could not read clipboard text: " + exception.Message;
                }
            };
            confirm.Click += (_, _) =>
            {
                if (closing || activeTask is null || activeTask.TaskName != taskAtDraft || focusSessionId != sessionAtDraft)
                {
                    editFeedback.Text = "The task or session changed. Close this draft and reopen the research inbox.";
                    return;
                }
                ResearchInboxItem? candidate = BuildCandidate(out string error);
                if (candidate is null)
                {
                    editFeedback.Text = error;
                    return;
                }
                result = candidate;
                edit.DialogResult = true;
            };
            edit.Loaded += (_, _) => { titleBox.Focus(); titleBox.SelectAll(); };
            RefreshDraftPreview();
            return WorkspaceDialog.Show(edit, dialog) == true && result is not null ? result : null;
        }

        void CaptureSelectedNotebook()
        {
            if (closing || !available || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                feedback.Text = "The task or session changed. Reopen the research inbox before capturing.";
                return;
            }
            if (!NotebookSelectionReady())
            {
                feedback.Text = "Open the notebook and select text first. Nothing was captured automatically.";
                return;
            }
            if (!PrepareActiveSourceSelection())
            {
                feedback.Text = "The active formatted selection cannot map to exact source text. Switch off Edit formatted or select prose; nothing was captured.";
                return;
            }
            var editor = ActiveNotebookSource;
            string excerpt = editor.SelectedText;
            if (string.IsNullOrWhiteSpace(excerpt))
            {
                feedback.Text = "Select notebook text first. Nothing was captured automatically.";
                return;
            }
            var page = ActiveNotebookPage();
            var item = ResearchInbox.Create(Guid.NewGuid(), ResearchInbox.ExcerptKind,
                "Excerpt from " + page.Title, "Notebook · " + page.Title, excerpt, DateTimeOffset.Now, page.Id, out string error);
            if (item is null)
            {
                feedback.Text = error;
                return;
            }
            AddDraft(item, "Captured the selected notebook text into this draft queue. The notebook page is unchanged. Save changes keeps the queue entry; nothing is accepted until you merge it explicitly.");
        }

        void CaptureNew(string kind)
        {
            if (closing || !available || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                feedback.Text = "The task or session changed. Reopen the research inbox before capturing.";
                return;
            }
            ResearchInboxItem? item = ShowCaptureDraft(kind, null, "", "", "");
            if (item is null)
            {
                feedback.Text = "Capture cancelled. Nothing was added to the queue.";
                return;
            }
            if (closing || !available || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                feedback.Text = "The task or session changed before the capture could be staged. Nothing was added.";
                return;
            }
            AddDraft(item, "Staged the capture in this draft queue. Original source text is unchanged. Save changes keeps the queue entry; merging into the notebook still requires review and confirmation.");
        }

        void EditSelected()
        {
            if (list.SelectedItem is not ResearchInboxItem selected)
            {
                feedback.Text = "Choose a staged capture to edit first.";
                return;
            }
            if (closing || !available || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                feedback.Text = "The task or session changed. Reopen the research inbox before editing.";
                return;
            }
            ResearchInboxItem? edited = ShowCaptureDraft(selected.Kind, selected, selected.Title, selected.Source, selected.Body);
            if (edited is null)
            {
                feedback.Text = "Edit cancelled. The staged capture is unchanged.";
                return;
            }
            if (closing || !available || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                feedback.Text = "The task or session changed before the edit could be staged. Nothing was changed.";
                return;
            }
            int index = draft.FindIndex(item => item.Id == selected.Id);
            if (index < 0)
            {
                feedback.Text = "The staged capture changed before the edit could be applied. Review the queue again.";
                Refresh();
                return;
            }
            draft[index] = edited;
            Refresh(edited.Id.ToString());
            feedback.Text = "Updated the staged capture in this draft queue. Original source text is unchanged. Save changes keeps the update.";
        }

        void DismissSelected()
        {
            if (list.SelectedItem is not ResearchInboxItem selected)
            {
                feedback.Text = "Choose a staged capture to dismiss first.";
                return;
            }
            if (!FocusDialog.Confirm(dialog,
                "Dismiss the staged capture '" + selected.Title + "' from this draft queue? This removes only the pending queue entry. Original notebook, browser and local text is unchanged. Save changes commits the queue removal; Cancel leaves the saved inbox intact.",
                "Dismiss staged capture"))
                return;
            int index = draft.FindIndex(item => item.Id == selected.Id);
            if (index < 0)
            {
                feedback.Text = "The staged capture was already removed.";
                Refresh();
                return;
            }
            string? nextId = draft.Count > 1 ? draft[index == draft.Count - 1 ? index - 1 : index + 1].Id.ToString() : null;
            draft.RemoveAt(index);
            Refresh(nextId);
            feedback.Text = "Dismissed the staged capture from this draft queue. Original source text is unchanged. Save changes commits the queue; Cancel restores the saved inbox.";
        }

        void MergeSelected()
        {
            if (list.SelectedItem is not ResearchInboxItem selected)
            {
                feedback.Text = "Choose a staged capture to merge first.";
                return;
            }
            if (pageCombo.SelectedItem is not NotebookPage selectedPage)
            {
                feedback.Text = "Choose a target notebook page before merging.";
                return;
            }
            if (closing || !available || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                feedback.Text = "The task or session changed. Reopen the research inbox before merging.";
                return;
            }
            NotebookPage? currentPage = CurrentPages().FirstOrDefault(page => page.Id == selectedPage.Id);
            if (currentPage is null)
            {
                feedback.Text = "The chosen notebook page no longer exists. Choose another target page; nothing was merged.";
                Refresh();
                return;
            }
            string exactText = selected.FormattedText;
            if (!FocusDialog.Confirm(dialog,
                "Merge the staged capture '" + selected.Title + "' into notebook page '" + currentPage.Title + "'? The exact text shown below is appended after existing content; nothing in the page is replaced or removed. Original browser or notebook source text is unchanged. The queue entry is removed from this draft, and Save changes commits the queue removal.\n\n---\n\n" + exactText,
                "Merge staged capture into notebook"))
                return;
            if (closing || !available || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                feedback.Text = "The task or session changed before the merge could run. Nothing was merged.";
                return;
            }
            NotebookPage? target = CurrentPages().FirstOrDefault(page => page.Id == selectedPage.Id);
            if (target is null)
            {
                feedback.Text = "The chosen notebook page no longer exists. Nothing was merged.";
                Refresh();
                return;
            }
            string merged = NotebookMarkup.AppendDraft(target.Text, exactText);
            try
            {
                companion = NotebookWorkspace.SetText(companion, target.Id, merged);
                SaveTaskCheckpoint();
                SynchronizeNotebook();
            }
            catch (Exception exception)
            {
                feedback.Text = "Could not merge into notebook page '" + target.Title + "': " + exception.Message + " Original source text and the draft queue remain unchanged.";
                return;
            }
            int index = draft.FindIndex(item => item.Id == selected.Id);
            if (index >= 0)
                draft.RemoveAt(index);
            Refresh();
            feedback.Text = "Merged '" + selected.Title + "' into notebook page '" + target.Title + "'. Existing page content was preserved and original source text is unchanged. The queue entry is removed from this draft; Save changes commits the queue." +
                (taskCheckpointError is null ? "" : " Local notebook save reported: " + taskCheckpointError);
        }

        captureSelection.Click += (_, _) => CaptureSelectedNotebook();
        captureLink.Click += (_, _) => CaptureNew(ResearchInbox.LinkKind);
        captureExcerpt.Click += (_, _) => CaptureNew(ResearchInbox.ExcerptKind);
        editButton.Click += (_, _) => EditSelected();
        copyButton.Click += (_, _) =>
        {
            if (list.SelectedItem is ResearchInboxItem selected)
                WorkspacePicker.CopyText(selected.FormattedText, message => feedback.Text = "Capture: " + message, "captured text");
        };
        dismissButton.Click += (_, _) => DismissSelected();
        mergeButton.Click += (_, _) => MergeSelected();
        saveButton.Click += (_, _) =>
        {
            if (!available || closing || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                feedback.Text = "The task or session changed. Close the research inbox without saving it.";
                return;
            }
            if (!ResearchInbox.ValidCatalogue(draft.ToArray()))
            {
                feedback.Text = "The draft queue is invalid. Review captures and reopen the inbox instead of saving.";
                return;
            }
            if (ResearchInbox.SameCatalogue(draft.ToArray(), original))
            {
                feedback.Text = "No queue changes to save.";
                return;
            }
            dialog.DialogResult = true;
        };
        search.TextChanged += (_, _) => Refresh();
        kindFilter.SelectionChanged += (_, _) => Refresh();
        pageCombo.SelectionChanged += (_, _) => { if (!refreshing) UpdateSelection(); };
        list.SelectionChanged += (_, _) => { if (!refreshing) UpdateSelection(); };
        WorkspacePicker.RowMenu(list, menu =>
        {
            bool selected = list.SelectedItem is ResearchInboxItem;
            WorkspacePicker.MenuAction(menu, "Copy capture", () =>
            {
                if (list.SelectedItem is ResearchInboxItem selectedItem)
                    WorkspacePicker.CopyText(selectedItem.FormattedText, message => feedback.Text = "Capture: " + message, "captured text");
            }, selected, "Copy");
            WorkspacePicker.MenuAction(menu, "Edit capture…", EditSelected, selected && available, "Edit");
            WorkspacePicker.MenuAction(menu, "Dismiss from queue…", DismissSelected, selected && available, "Delete");
            WorkspacePicker.MenuAction(menu, "Merge into notebook…", MergeSelected, selected && available && pageCombo.SelectedItem is NotebookPage, "Save");
        });
        dialog.PreviewKeyDown += (_, args) =>
        {
            if (args.Handled) return;
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
                args.Handled = true;
            }
            else if (args.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control && saveButton.IsEnabled)
            {
                saveButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                args.Handled = true;
            }
        };
        dialog.Loaded += (_, _) =>
        {
            if (available)
            {
                if (list.Items.Count > 0) list.Focus();
                else if (captureSelection.IsEnabled) captureSelection.Focus();
                else captureLink.Focus();
            }
            else
            {
                cancelButton.Focus();
            }
        };
        Refresh();

        if (WorkspaceDialog.Show(dialog, this) != true || closing || !available || activeTask is null ||
            activeTask.TaskName != taskName || focusSessionId != session)
        {
            if (available && activeTask is not null)
                feedback.Text = "Research inbox closed without saving queue changes. Existing saved queue data and original source text are unchanged.";
            return;
        }
        ResearchInboxItem[] reviewed = draft.ToArray();
        if (!ResearchInbox.ValidCatalogue(reviewed))
        {
            Status.Text = "Research inbox draft was invalid. No queue changes were saved.";
            return;
        }
        if (ResearchInbox.SameCatalogue(reviewed, original))
        {
            Status.Text = "Research inbox closed. No queue changes were saved.";
            return;
        }
        try
        {
            focusStore.SaveResearchInbox(taskName, original, reviewed);
            Status.Text = "Saved research inbox queue changes for this task with backup and stale-change checks. Original source text is unchanged.";
        }
        catch (Exception exception)
        {
            WorkspaceDialog.ShowReport(this, "Could not save research inbox", exception.Message + "\n\nNo queue changes were written. Notebook pages already merged remain changed.");
        }
    }
}
