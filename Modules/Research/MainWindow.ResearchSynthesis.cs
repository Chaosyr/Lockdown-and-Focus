using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Session;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private sealed record ResearchResourceChoice(Button Button, RetainedWorkspaceTab Tab, string Key, string Label);

    private sealed record CitationSource(ResearchResourceChoice Resource, string Key, string Name, ResearchNote Note);

    private sealed record CitationRow(CitationSource Source, CitationPassageLink? Link, CitationPassageStatus Status)
    {
        public string Label => Status.Label;
    }

    /// <summary>Collects stable retained-resource keys without opening or reordering resources.</summary>
    private ResearchResourceChoice[] ResearchResourceChoices()
    {
        var choices = new List<ResearchResourceChoice>();
        foreach (var button in WhitelistIcons.Children.OfType<Button>())
        {
            if (!retainedTabs.TryGetValue(button, out var tab)) continue;
            if (ResearchNote.Key(tab) is not string key) continue;
            string group = string.IsNullOrWhiteSpace(tab.Group) ? "" : " · " + tab.Group;
            choices.Add(new ResearchResourceChoice(button, tab, key, tab.VisibleName + group));
        }
        return choices.ToArray();
    }

    private static string ShortResearchKey(string key) => key.Length <= 10 ? key : key[..10] + "…";

    private static TextBox AddResearchInput(StackPanel panel, string label, string value, bool multiline, string help,
        bool readOnly = false)
    {
        var box = new TextBox
        {
            Text = value,
            AcceptsReturn = multiline,
            IsReadOnly = readOnly,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8),
            VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled
        };
        if (multiline)
        {
            box.MinHeight = 58;
            box.MaxHeight = 130;
        }
        AutomationProperties.SetName(box, label);
        AutomationProperties.SetHelpText(box, help);
        panel.Children.Add(new Label { Content = label, Target = box });
        panel.Children.Add(box);
        return box;
    }

    /// <summary>Captures the active notebook selection as an exact passage reference without changing page text.</summary>
    private ResearchPassageLink? CaptureResearchPassage(out string message)
    {
        message = "";
        if (!PrepareActiveSourceSelection())
        {
            message = "The active formatted selection cannot map to exact source text. Switch to source editing or select prose.";
            return null;
        }
        var editor = ActiveNotebookSource;
        string selected = editor.SelectedText;
        if (string.IsNullOrWhiteSpace(selected))
        {
            message = "Select notebook text first. No text is captured automatically.";
            return null;
        }
        var page = ActiveNotebookPage();
        string anchor = ResearchPassages.InferAnchor(editor.Text, editor.SelectionStart);
        var link = ResearchPassages.CreateLink(page.Id, anchor, selected, out string error);
        if (link is null)
        {
            message = error;
            return null;
        }
        message = "Captured exact excerpt from " + page.Title +
            (anchor.Length == 0 ? " with no preceding heading." : " under heading anchor '" + anchor + "'.");
        return link;
    }

    /// <summary>Opens one verified notebook passage and reports missing or changed associations honestly.</summary>
    private bool JumpToResearchPassage(ResearchPassageLink link, string context)
    {
        if (closing || activeTask is null) return false;
        var pages = NotebookWorkspace.Pages(companion);
        var location = ResearchPassages.Locate(link, pages);
        if (!location.PageFound || !location.Verified)
        {
            Status.Text = context + " · " + location.Message + " No page or stale selection was opened.";
            return false;
        }
        var page = pages.FirstOrDefault(item => item.Id == link.PageId);
        if (page is null)
        {
            Status.Text = context + " · " + location.Message + " No stale selection was opened.";
            return false;
        }
        if (page.Id != ActiveNotebookPageId)
            ActivateNotebookReferencePage(page);
        var editor = ActiveNotebookSource;
        if (ActiveNotebookPageId != page.Id)
        {
            Status.Text = "Could not activate " + page.Title + ". The passage was not selected.";
            return false;
        }
        if (location.Offset < 0 || location.Length < 0 || location.Offset + location.Length > editor.Text.Length)
        {
            Status.Text = context + " · The notebook page changed before navigation. Re-link the passage.";
            return false;
        }
        editor.Select(location.Offset, location.Length);
        editor.ScrollToLine(Math.Max(0, Math.Min(location.Line, Math.Max(0, editor.LineCount - 1))));
        RestoreNotebookSelection();
        SaveTaskCheckpoint();
        Status.Text = context + " · " + location.Message;
        return true;
    }

    /// <summary>Opens task-local evidence cards with explicit source claims, counterevidence and personal analysis.</summary>
    private void ShowEvidenceCards()
    {
        if (closing || activeTask is null || activeTask.TaskName.Length == 0) return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        EvidenceCard[] original;
        ResearchQuestion[] questions;
        try
        {
            original = focusStore.LoadEvidenceCards(taskName);
            questions = focusStore.LoadResearchQuestions(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load evidence cards", error.Message);
            return;
        }
        var dialog = WriterDialog("Evidence cards",
            "Expandable claim cards keep the source assertion separate from personal analysis. Record supporting evidence, counterevidence and uncertainty without automatic truth scores or forced labels.",
            out var body, 800);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(summary, "Evidence card summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        body.Children.Add(summary);
        var search = new TextBox { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(search, "Search evidence cards");
        AutomationProperties.SetHelpText(search, "Filter cards by literal words in claims, evidence, uncertainty, source label or analysis. Filtering changes nothing.");
        body.Children.Add(new Label { Content = "Search evidence cards", Target = search });
        body.Children.Add(search);
        var list = new ListBox { DisplayMemberPath = nameof(EvidenceCard.ListLabel), MinHeight = 110, MaxHeight = 180, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(list, "Saved evidence cards");
        AutomationProperties.SetHelpText(list, "Select a card to expand its claim, source claim, evidence, counterevidence, uncertainty and personal analysis.");
        body.Children.Add(list);
        var row = new WrapPanel();
        body.Children.Add(row);
        var add = WorkspacePicker.ActionButton(row, "Add claim card…", "Add");
        var edit = WorkspacePicker.ActionButton(row, "Edit selected…", "Edit");
        var delete = WorkspacePicker.ActionButton(row, "Delete selected…", "Close");
        var detailBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 150, MaxHeight = 260,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 4, 0, 4)
        };
        AutomationProperties.SetName(detailBox, "Expanded claim card details");
        body.Children.Add(new Expander { Header = "Expanded claim card", IsExpanded = true, Content = detailBox, Margin = new Thickness(0, 4, 0, 6) });
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        body.Children.Add(feedback);
        var actions = WriterActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Save cards", "Save");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        var draft = original.ToList();
        Guid? selectedId = null;
        void RefreshDetail()
        {
            var selected = draft.FirstOrDefault(card => card.Id == selectedId);
            bool has = selected is not null;
            WorkspacePicker.SetActionState(edit, has, "Edit the selected claim card.", "Select a claim card first.");
            WorkspacePicker.SetActionState(delete, has, "Delete the selected card from this draft.", "Select a claim card first.");
            string questionLabel = "No linked research question";
            if (selected?.QuestionId is Guid questionId)
            {
                var linked = questions.FirstOrDefault(item => item.Id == questionId);
                questionLabel = linked is null
                    ? "Missing linked question · " + questionId.ToString("D")
                    : linked.ListLabel;
            }
            detailBox.Text = selected is null
                ? "Select a card to expand its fields."
                : "Claim asked · " + selected.Claim + Environment.NewLine + Environment.NewLine +
                  "Source claim · " + (selected.SourceClaim.Length == 0 ? "(not entered)" : selected.SourceClaim) + Environment.NewLine + Environment.NewLine +
                  "Supporting evidence · " + (selected.SupportingEvidence.Length == 0 ? "(not entered)" : selected.SupportingEvidence) + Environment.NewLine + Environment.NewLine +
                  "Counterevidence · " + (selected.Counterevidence.Length == 0 ? "(not entered)" : selected.Counterevidence) + Environment.NewLine + Environment.NewLine +
                  "Uncertainty · " + (selected.Uncertainty.Length == 0 ? "(not entered)" : selected.Uncertainty) + Environment.NewLine + Environment.NewLine +
                  "Personal analysis (your interpretation) · " + (selected.PersonalAnalysis.Length == 0 ? "(not entered)" : selected.PersonalAnalysis) + Environment.NewLine + Environment.NewLine +
                  "Source label · " + (selected.SourceLabel.Length == 0 ? "(not entered)" : selected.SourceLabel) + Environment.NewLine +
                  "Linked research question · " + questionLabel;
        }
        void RefreshList()
        {
            var visible = EvidenceCards.Filter(draft.ToArray(), search.Text);
            list.ItemsSource = visible;
            if (selectedId is Guid id) list.SelectedItem = visible.FirstOrDefault(card => card.Id == id);
            if (list.SelectedItem is not EvidenceCard) selectedId = null;
            summary.Text = EvidenceCards.Summary(draft.ToArray()) + (draft.Count == 0 ? "" : " · " + visible.Length.ToString(CultureInfo.InvariantCulture) + " shown");
            RefreshDetail();
        }
        search.TextChanged += (_, _) => RefreshList();
        list.SelectionChanged += (_, _) =>
        {
            selectedId = (list.SelectedItem as EvidenceCard)?.Id;
            RefreshDetail();
        };
        add.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || activeTask.TaskName != taskName) return;
            var created = ShowEvidenceCardEditor(dialog, null, questions);
            if (created is null) return;
            draft.Add(created);
            selectedId = created.Id;
            RefreshList();
            feedback.Text = "Claim card added to the draft. Save cards to keep it.";
        };
        edit.Click += (_, _) =>
        {
            var selected = draft.FirstOrDefault(card => card.Id == selectedId);
            if (selected is null) return;
            var updated = ShowEvidenceCardEditor(dialog, selected, questions);
            if (updated is null) return;
            int index = draft.FindIndex(card => card.Id == selected.Id);
            if (index >= 0) draft[index] = updated;
            selectedId = updated.Id;
            RefreshList();
            feedback.Text = "Claim card updated in the draft. Save cards to keep it.";
        };
        delete.Click += (_, _) =>
        {
            var selected = draft.FirstOrDefault(card => card.Id == selectedId);
            if (selected is null) return;
            if (!FocusDialog.Confirm(dialog, "Delete the claim card '" + selected.ListLabel + "' from the draft? Cancel in the card manager leaves saved cards unchanged.", "Delete claim card")) return;
            draft.Remove(selected);
            selectedId = null;
            RefreshList();
            feedback.Text = "Claim card removed from the draft. Save cards to keep this change.";
        };
        save.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || activeTask.TaskName != taskName)
            {
                feedback.Text = "The task changed. Reopen evidence cards.";
                return;
            }
            try
            {
                focusStore.SaveEvidenceCards(taskName, original, draft.ToArray());
                dialog.DialogResult = true;
            }
            catch (Exception error) { feedback.Text = "Could not save evidence cards. " + error.Message; }
        };
        RefreshList();
        if (draft.Count > 0) list.SelectedIndex = 0;
        dialog.Loaded += (_, _) => search.Focus();
        WorkspaceDialog.Show(dialog, this);
    }

    private EvidenceCard? ShowEvidenceCardEditor(Window owner, EvidenceCard? existing, ResearchQuestion[] questions)
    {
        var editor = WriterDialog(existing is null ? "Add claim card" : "Edit claim card",
            "Source claims stay separate from your interpretation. Leave fields blank when not yet known; no automated truth rating or forced classification is added.",
            out var panel, 720);
        var claim = AddResearchInput(panel, "Claim to examine", existing?.Claim ?? "", true, "The claim or question you are examining. Required.");
        var sourceClaim = AddResearchInput(panel, "Source claim · quoted or closely paraphrased", existing?.SourceClaim ?? "", true, "What the source itself asserts. Keep this distinct from your personal analysis.");
        var supporting = AddResearchInput(panel, "Supporting evidence", existing?.SupportingEvidence ?? "", true, "User-selected evidence that supports the claim. Entered text only; nothing is extracted automatically.");
        var counter = AddResearchInput(panel, "Counterevidence", existing?.Counterevidence ?? "", true, "User-selected evidence against the claim or limiting conditions.");
        var uncertainty = AddResearchInput(panel, "Uncertainty", existing?.Uncertainty ?? "", true, "Known uncertainty, missing data or open questions. No confidence score is inferred.");
        var analysis = AddResearchInput(panel, "Personal analysis · your interpretation", existing?.PersonalAnalysis ?? "", true, "Your own analysis and reasoning, kept explicitly separate from source claims.");
        var sourceLabel = AddResearchInput(panel, "Source label · optional citation or reference", existing?.SourceLabel ?? "", false, "Optional short citation or source label; does not fetch or verify external sources.");
        var questionChoices = new List<string> { "No linked research question" };
        var questionIds = new List<Guid?> { null };
        foreach (var question in questions.OrderBy(item => item.Status, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Text, StringComparer.OrdinalIgnoreCase))
        {
            questionChoices.Add(question.ListLabel);
            questionIds.Add(question.Id);
        }
        int selectedQuestion = existing?.QuestionId is Guid linkedId ? questionIds.IndexOf(linkedId) : 0;
        if (selectedQuestion < 0)
        {
            questionChoices.Add("Missing linked question · " + existing!.QuestionId!.Value.ToString("D"));
            questionIds.Add(existing.QuestionId);
            selectedQuestion = questionIds.Count - 1;
        }
        var questionChoice = new ComboBox { ItemsSource = questionChoices, SelectedIndex = selectedQuestion, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(questionChoice, "Linked research question");
        AutomationProperties.SetHelpText(questionChoice, "Optional association to a saved research question. Linking does not change question status.");
        panel.Children.Add(new Label { Content = "Linked research question · optional", Target = questionChoice });
        panel.Children.Add(questionChoice);
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        var actions = WriterActions(editor);
        EvidenceCard? result = null;
        WorkspacePicker.Action(actions, existing is null ? "Add to draft" : "Update card", "Check", () =>
        {
            Guid? linked = questionChoice.SelectedIndex >= 0 && questionChoice.SelectedIndex < questionIds.Count
                ? questionIds[questionChoice.SelectedIndex] : null;
            var built = EvidenceCards.Create(existing?.Id ?? Guid.NewGuid(), claim.Text, sourceClaim.Text, supporting.Text,
                counter.Text, uncertainty.Text, analysis.Text, sourceLabel.Text, linked, out string error);
            if (built is null)
            {
                issue.Text = error;
                return;
            }
            result = built;
            editor.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => editor.DialogResult = false).IsCancel = true;
        editor.Loaded += (_, _) => claim.Focus();
        return WorkspaceDialog.Show(editor, owner) == true ? result : null;
    }

    /// <summary>Opens task-local research questions with reversible statuses and verified context links.</summary>
    private void ShowResearchQuestions()
    {
        if (closing || activeTask is null || activeTask.TaskName.Length == 0) return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        ResearchQuestion[] original;
        try { original = focusStore.LoadResearchQuestions(taskName); }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load research questions", error.Message);
            return;
        }
        var resources = ResearchResourceChoices();
        var dialog = WriterDialog("Research questions",
            "Track open, partial and resolved questions with optional group resources and verified notebook passages. Status changes are user-controlled and reopening remains available.",
            out var body, 820);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(summary, "Research question summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        body.Children.Add(summary);
        var filters = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        body.Children.Add(filters);
        var search = new TextBox { Width = 260, Margin = new Thickness(0, 0, 8, 4) };
        AutomationProperties.SetName(search, "Search research questions");
        AutomationProperties.SetHelpText(search, "Filter questions by literal words in question text, resolution, notes, resource keys or passages.");
        filters.Children.Add(new Label { Content = "Search", Target = search, Padding = new Thickness(0, 4, 6, 0) });
        filters.Children.Add(search);
        var statusFilter = new ComboBox
        {
            ItemsSource = new[] { ResearchQuestionStatuses.All, ResearchQuestionStatuses.Open, ResearchQuestionStatuses.Partial, ResearchQuestionStatuses.Resolved },
            SelectedIndex = 0, Width = 110, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(statusFilter, "Filter questions by status");
        AutomationProperties.SetHelpText(statusFilter, "Show every status or only Open, Partial or Resolved questions. Filtering never changes readiness or status.");
        filters.Children.Add(new Label { Content = "Status", Target = statusFilter, Padding = new Thickness(0, 4, 6, 0) });
        filters.Children.Add(statusFilter);
        var list = new ListBox { DisplayMemberPath = nameof(ResearchQuestion.ListLabel), MinHeight = 100, MaxHeight = 155, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(list, "Research questions");
        body.Children.Add(list);
        var editRow = new WrapPanel();
        body.Children.Add(editRow);
        var add = WorkspacePicker.ActionButton(editRow, "Add question…", "Add");
        var edit = WorkspacePicker.ActionButton(editRow, "Edit selected…", "Edit");
        var delete = WorkspacePicker.ActionButton(editRow, "Delete selected…", "Close");
        var markOpen = WorkspacePicker.ActionButton(editRow, "Mark open", "Note");
        var markPartial = WorkspacePicker.ActionButton(editRow, "Mark partial", "Edit");
        var markResolved = WorkspacePicker.ActionButton(editRow, "Mark resolved", "Check");
        var detail = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 120, MaxHeight = 190,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 6, 0, 6)
        };
        AutomationProperties.SetName(detail, "Selected research question details and association health");
        body.Children.Add(new Label { Content = "Selected question and context links", Target = detail });
        body.Children.Add(detail);
        var linkColumns = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        linkColumns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        linkColumns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var resourcePanel = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
        var passagePanel = new StackPanel { Margin = new Thickness(6, 0, 0, 0) };
        Grid.SetColumn(resourcePanel, 0); Grid.SetColumn(passagePanel, 1);
        linkColumns.Children.Add(resourcePanel); linkColumns.Children.Add(passagePanel);
        body.Children.Add(linkColumns);
        var resourceList = new ListBox { MinHeight = 70, MaxHeight = 110, Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetName(resourceList, "Associated group resources for selected question");
        resourcePanel.Children.Add(new Label { Content = "Associated group resources", Target = resourceList });
        resourcePanel.Children.Add(resourceList);
        var resourceButtons = new WrapPanel();
        resourcePanel.Children.Add(resourceButtons);
        var openResource = WorkspacePicker.ActionButton(resourceButtons, "Open linked resource", "Open");
        var linkSelection = WorkspacePicker.ActionButton(resourceButtons, "Link notebook selection…", "Note");
        var passageList = new ListBox { DisplayMemberPath = nameof(ResearchPassageLink.Label), MinHeight = 70, MaxHeight = 110, Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetName(passageList, "Linked notebook passages for selected question");
        passagePanel.Children.Add(new Label { Content = "Linked notebook passages", Target = passageList });
        passagePanel.Children.Add(passageList);
        var passageButtons = new WrapPanel();
        passagePanel.Children.Add(passageButtons);
        var jump = WorkspacePicker.ActionButton(passageButtons, "Jump to passage", "Forward");
        var removePassage = WorkspacePicker.ActionButton(passageButtons, "Remove passage", "Delete");
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        body.Children.Add(feedback);
        var actions = WriterActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Save questions", "Save");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        var draft = original.ToList();
        Guid? selectedId = null;
        Button? openButton = null;
        ResearchPassageLink? jumpLink = null;
        string jumpContext = "Research question passage";
        NotebookPage[] Pages() => NotebookWorkspace.Pages(companion);
        ResearchQuestion? Selected() => draft.FirstOrDefault(item => item.Id == selectedId);
        void Replace(ResearchQuestion updated)
        {
            int index = draft.FindIndex(item => item.Id == updated.Id);
            if (index >= 0) draft[index] = updated;
            selectedId = updated.Id;
            Refresh();
        }
        void UpdateLinkActions()
        {
            var selected = Selected();
            bool hasQuestion = selected is not null;
            bool hasResource = hasQuestion && resourceList.SelectedIndex >= 0;
            bool hasPassage = hasQuestion && passageList.SelectedIndex >= 0;
            WorkspacePicker.SetActionState(openResource, hasResource, "Close this manager and open the selected existing group resource.", hasQuestion ? "Select a linked group resource first." : "Select a question first.");
            WorkspacePicker.SetActionState(linkSelection, hasQuestion, "Link the current notebook selection to this question as a draft passage.", "Select a question first.");
            WorkspacePicker.SetActionState(jump, hasPassage, "Close this manager and jump to the verified notebook passage.", hasQuestion ? "Select a linked passage first." : "Select a question first.");
            WorkspacePicker.SetActionState(removePassage, hasPassage, "Remove the selected passage from this draft question.", hasQuestion ? "Select a linked passage first." : "Select a question first.");
        }
        void RefreshSelectionLists()
        {
            var selected = Selected();
            var pages = Pages();
            var resourceLabels = new List<string>();
            var resourceKeys = new List<string>();
            var passageLinks = new List<ResearchPassageLink>();
            var passageLabels = new List<string>();
            if (selected is not null)
            {
                foreach (string key in selected.ResourceKeys)
                {
                    var match = resources.FirstOrDefault(item => item.Key == key);
                    resourceLabels.Add(match?.Label ?? "Missing resource · " + ShortResearchKey(key));
                    resourceKeys.Add(key);
                }
                foreach (var passage in selected.Passages)
                {
                    passageLinks.Add(passage);
                    var location = ResearchPassages.Locate(passage, pages);
                    passageLabels.Add(passage.Label + (location.Verified ? " · verified" : " · missing association"));
                }
            }
            resourceList.ItemsSource = resourceLabels;
            resourceList.Tag = resourceKeys;
            passageList.ItemsSource = passageLabels;
            passageList.Tag = passageLinks;
            bool hasQuestion = selected is not null;
            WorkspacePicker.SetActionState(edit, hasQuestion, "Edit text, status, resolution, notes or resource associations.", "Select a question first.");
            WorkspacePicker.SetActionState(delete, hasQuestion, "Delete the selected question from this draft.", "Select a question first.");
            WorkspacePicker.SetActionState(markOpen, hasQuestion, "Set status to Open in the draft; reopening preserves resolution text and links.", "Select a question first.");
            WorkspacePicker.SetActionState(markPartial, hasQuestion, "Set status to Partial in the draft; resolution text and links stay intact.", "Select a question first.");
            WorkspacePicker.SetActionState(markResolved, hasQuestion, "Mark resolved in the draft. Reopening remains available; no automatic completion is inferred.", "Select a question first.");
            WorkspacePicker.SetActionState(save, true, "Save this task's research questions and links. Cancel leaves saved data unchanged.", "");
            UpdateLinkActions();
        }
        void RefreshDetail()
        {
            var selected = Selected();
            if (selected is null)
            {
                detail.Text = "Select a question to inspect its status, working answer and linked context.";
                RefreshSelectionLists();
                return;
            }
            var pages = Pages();
            var lines = new List<string>
            {
                "Status · " + selected.Status,
                "Question · " + selected.Text,
                "Resolution / working answer · " + (selected.Resolution.Length == 0 ? "(not entered)" : selected.Resolution),
                "Notes · " + (selected.Notes.Length == 0 ? "(not entered)" : selected.Notes),
                "Associated group resources · " + (selected.ResourceKeys.Length == 0 ? "None" : string.Join(", ", selected.ResourceKeys.Select(key =>
                    resources.FirstOrDefault(item => item.Key == key)?.Label ?? "Missing resource · " + ShortResearchKey(key)))),
                "Missing resource associations · " + (ResearchQuestions.MissingResources(selected, resources.Select(item => item.Key).ToHashSet(StringComparer.Ordinal)).Length == 0
                    ? "None" : string.Join(", ", ResearchQuestions.MissingResources(selected, resources.Select(item => item.Key).ToHashSet(StringComparer.Ordinal)).Select(ShortResearchKey))),
                "Notebook passages · " + (selected.Passages.Length == 0 ? "None" : selected.Passages.Length.ToString(CultureInfo.InvariantCulture)),
                "Missing passage associations · " + ResearchQuestions.MissingPassageCount(selected, pages).ToString(CultureInfo.InvariantCulture)
            };
            foreach (var passage in selected.Passages)
                lines.Add("  · " + ResearchPassages.Locate(passage, pages).Message);
            detail.Text = string.Join(Environment.NewLine, lines);
            RefreshSelectionLists();
        }
        void Refresh()
        {
            var visible = ResearchQuestions.Filter(draft.ToArray(), search.Text, statusFilter.SelectedItem?.ToString() ?? ResearchQuestionStatuses.All);
            list.ItemsSource = visible;
            if (selectedId is Guid id) list.SelectedItem = visible.FirstOrDefault(item => item.Id == id);
            if (list.SelectedItem is not ResearchQuestion) selectedId = null;
            summary.Text = ResearchQuestions.Summary(draft.ToArray()) + (draft.Count == 0 ? "" : " · " + visible.Length.ToString(CultureInfo.InvariantCulture) + " shown");
            RefreshDetail();
        }
        search.TextChanged += (_, _) => Refresh();
        statusFilter.SelectionChanged += (_, _) => Refresh();
        list.SelectionChanged += (_, _) =>
        {
            selectedId = (list.SelectedItem as ResearchQuestion)?.Id;
            RefreshDetail();
        };
        resourceList.SelectionChanged += (_, _) => { if (Selected() is not null) { feedback.Text = "Selected linked group resource."; UpdateLinkActions(); } };
        passageList.SelectionChanged += (_, _) => { if (Selected() is not null) { feedback.Text = "Selected linked notebook passage."; UpdateLinkActions(); } };
        add.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || activeTask.TaskName != taskName) return;
            var created = ShowResearchQuestionEditor(dialog, null, resources);
            if (created is null) return;
            draft.Add(created);
            selectedId = created.Id;
            Refresh();
            feedback.Text = "Question added to the draft. Save questions to keep it.";
        };
        edit.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null) return;
            var updated = ShowResearchQuestionEditor(dialog, selected, resources);
            if (updated is null) return;
            Replace(updated);
            feedback.Text = "Question updated in the draft. Save questions to keep it.";
        };
        delete.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null) return;
            if (!FocusDialog.Confirm(dialog, "Delete the question '" + selected.ListLabel + "' from the draft? Cancel in the tracker leaves saved questions unchanged.", "Delete research question")) return;
            draft.Remove(selected);
            selectedId = null;
            Refresh();
            feedback.Text = "Question removed from the draft. Save questions to keep this change.";
        };
        void ChangeStatus(string status)
        {
            var selected = Selected();
            if (selected is null) return;
            var updated = ResearchQuestions.SetStatus(selected, status, out string error);
            if (updated is null) { feedback.Text = error; return; }
            Replace(updated);
            feedback.Text = "Status set to " + updated.Status + " in the draft. Save questions to keep it; status can always be changed again.";
        }
        markOpen.Click += (_, _) => ChangeStatus(ResearchQuestionStatuses.Open);
        markPartial.Click += (_, _) => ChangeStatus(ResearchQuestionStatuses.Partial);
        markResolved.Click += (_, _) => ChangeStatus(ResearchQuestionStatuses.Resolved);
        openResource.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null || resourceList.SelectedIndex < 0) return;
            string key = selected.ResourceKeys[resourceList.SelectedIndex];
            var match = resources.FirstOrDefault(item => item.Key == key);
            if (match is null)
            {
                feedback.Text = "This linked group resource is missing from the current task tabs. No resource was opened.";
                return;
            }
            if (!retainedTabs.ContainsKey(match.Button))
            {
                feedback.Text = "The linked resource is no longer available. No resource was opened.";
                return;
            }
            openButton = match.Button;
            dialog.DialogResult = true;
        };
        linkSelection.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null) return;
            if (closing || activeTask is null || focusSessionId != session || activeTask.TaskName != taskName)
            {
                feedback.Text = "The task changed. Reopen research questions.";
                return;
            }
            var passage = CaptureResearchPassage(out string message);
            if (passage is null) { feedback.Text = message; return; }
            var updated = ResearchQuestions.AddPassage(selected, passage, out string error);
            if (updated is null) { feedback.Text = error; return; }
            Replace(updated);
            feedback.Text = message + " Linked in draft. Save questions to keep it.";
        };
        jump.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null || passageList.SelectedIndex < 0) return;
            var passage = selected.Passages[passageList.SelectedIndex];
            var location = ResearchPassages.Locate(passage, Pages());
            if (!location.PageFound || !location.Verified)
            {
                feedback.Text = location.Message + " Re-link the passage instead of opening a stale selection.";
                RefreshDetail();
                return;
            }
            jumpLink = passage;
            dialog.DialogResult = true;
        };
        removePassage.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null || passageList.SelectedIndex < 0) return;
            var updated = ResearchQuestions.RemovePassage(selected, passageList.SelectedIndex, out string error);
            if (updated is null) { feedback.Text = error; return; }
            Replace(updated);
            feedback.Text = "Passage removed from this draft question. Save questions to keep it.";
        };
        save.Click += (_, _) => dialog.DialogResult = true;
        Refresh();
        if (draft.Count > 0) list.SelectedIndex = 0;
        dialog.Loaded += (_, _) => search.Focus();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null ||
            focusSessionId != session || activeTask.TaskName != taskName)
            return;
        var updatedQuestions = draft.ToArray();
        if (!ResearchQuestions.SameDeck(original, updatedQuestions))
        {
            try { focusStore.SaveResearchQuestions(taskName, original, updatedQuestions); }
            catch (Exception error)
            {
                WorkspaceDialog.ShowReport(this, "Could not save research questions", error.Message);
                return;
            }
        }
        if (openButton is not null && retainedTabs.ContainsKey(openButton))
            openButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, openButton));
        else if (jumpLink is not null)
            JumpToResearchPassage(jumpLink, jumpContext);
    }

    private ResearchQuestion? ShowResearchQuestionEditor(Window owner, ResearchQuestion? existing, ResearchResourceChoice[] resources)
    {
        var editor = WriterDialog(existing is null ? "Add research question" : "Edit research question",
            "Status and resolution are user-controlled. Linked group resources use stable keys and notebook passages use verified page identity, heading anchor or exact excerpt.",
            out var panel, 720);
        var text = AddResearchInput(panel, "Research question", existing?.Text ?? "", true, "Question text. Required.");
        var statusChoices = new[] { ResearchQuestionStatuses.Open, ResearchQuestionStatuses.Partial, ResearchQuestionStatuses.Resolved };
        var status = new ComboBox
        {
            ItemsSource = statusChoices,
            SelectedIndex = Math.Max(0, Array.IndexOf(statusChoices, existing?.Status ?? ResearchQuestionStatuses.Open)),
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(status, "Question status");
        AutomationProperties.SetHelpText(status, "Choose Open, Partial or Resolved. Status can always be changed again and never gates other work.");
        panel.Children.Add(new Label { Content = "Status", Target = status });
        panel.Children.Add(status);
        var resolution = AddResearchInput(panel, "Resolution or working answer · optional", existing?.Resolution ?? "", true, "Your answer or progress on the question. It is preserved when a resolved question is reopened.");
        var notes = AddResearchInput(panel, "Notes · optional", existing?.Notes ?? "", true, "Optional private notes for this question.");
        panel.Children.Add(new TextBlock { Text = "Associated group resources · optional; changes affect this question only", FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 2) });
        var choicesPanel = new StackPanel();
        var resourceChecks = new List<(string Key, CheckBox Box)>();
        var existingKeys = existing?.ResourceKeys ?? Array.Empty<string>();
        foreach (var resource in resources)
        {
            var check = new CheckBox { Content = resource.Label, IsChecked = existingKeys.Contains(resource.Key, StringComparer.Ordinal), Margin = new Thickness(0, 0, 0, 2) };
            AutomationProperties.SetName(check, "Associate resource " + resource.Label);
            AutomationProperties.SetHelpText(check, "Include this stable group resource key in the question's associations. Checking does not open or launch anything.");
            resourceChecks.Add((resource.Key, check));
            choicesPanel.Children.Add(check);
        }
        foreach (string missing in existingKeys.Where(key => resources.All(item => item.Key != key)))
        {
            var check = new CheckBox { Content = "Missing resource · " + ShortResearchKey(missing), IsChecked = true, Margin = new Thickness(0, 0, 0, 2) };
            AutomationProperties.SetName(check, "Missing associated resource " + ShortResearchKey(missing));
            AutomationProperties.SetHelpText(check, "This saved association no longer matches a retained resource. Uncheck to remove it or leave checked to keep the missing-association marker.");
            resourceChecks.Add((missing, check));
            choicesPanel.Children.Add(check);
        }
        if (resourceChecks.Count == 0)
            choicesPanel.Children.Add(new TextBlock { Text = "No saved group resources are available. Add a saved website or configured resource to associate one.", TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new ScrollViewer { Content = choicesPanel, MaxHeight = 130, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        var actions = WriterActions(editor);
        ResearchQuestion? result = null;
        WorkspacePicker.Action(actions, existing is null ? "Add to draft" : "Update question", "Check", () =>
        {
            var keys = resourceChecks.Where(item => item.Box.IsChecked == true).Select(item => item.Key).ToArray();
            var built = ResearchQuestions.Create(existing?.Id ?? Guid.NewGuid(), text.Text,
                status.SelectedItem?.ToString(), resolution.Text, keys,
                existing?.Passages ?? Array.Empty<ResearchPassageLink>(), notes.Text, out string error);
            if (built is null) { issue.Text = error; return; }
            result = built;
            editor.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => editor.DialogResult = false).IsCancel = true;
        editor.Loaded += (_, _) => text.Focus();
        var shown = WorkspaceDialog.Show(editor, owner) == true ? result : null;
        return shown;
    }

    /// <summary>Opens citation-to-passage navigation with saved metadata and explicit notebook jumps.</summary>
    private void ShowCitationNavigator()
    {
        if (closing || activeTask is null || activeTask.TaskName.Length == 0) return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        CitationPassageLink[] original;
        Dictionary<string, ResearchNote> notes;
        try
        {
            original = focusStore.LoadCitationPassages(taskName);
            notes = focusStore.LoadResearch(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load citation passages", error.Message);
            return;
        }
        var resources = ResearchResourceChoices();
        var sources = resources.Select(resource => new CitationSource(resource, resource.Key, resource.Tab.VisibleName,
            notes.GetValueOrDefault(resource.Key, ResearchNote.Empty))).ToArray();
        var dialog = WriterDialog("Citation passages",
            "Jump from a citation use to saved source metadata and its verified notebook excerpt. Missing citations, metadata and passage associations stay visible. Nothing opens externally without your explicit action.",
            out var body, 840);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(summary, "Citation association summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        body.Children.Add(summary);
        var filters = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        body.Children.Add(filters);
        var search = new TextBox { Width = 280, Margin = new Thickness(0, 0, 8, 4) };
        AutomationProperties.SetName(search, "Search citation associations");
        AutomationProperties.SetHelpText(search, "Filter resources and passage links by resource name, citation, excerpt or missing association text.");
        filters.Children.Add(new Label { Content = "Search", Target = search, Padding = new Thickness(0, 4, 6, 0) });
        filters.Children.Add(search);
        var issuesOnly = new CheckBox { Content = "Only missing associations or review notices", Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetHelpText(issuesOnly, "Show only citation rows with missing citation, incomplete metadata, missing notebook links, missing pages, missing headings or changed excerpts.");
        filters.Children.Add(issuesOnly);
        var list = new ListBox { DisplayMemberPath = nameof(CitationRow.Label), MinHeight = 115, MaxHeight = 190, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(list, "Citation uses and linked notebook passages");
        AutomationProperties.SetHelpText(list, "Select a citation row to inspect its source metadata and notebook passage association.");
        body.Children.Add(list);
        var detail = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 130, MaxHeight = 220,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(detail, "Selected citation metadata, excerpt and missing associations");
        body.Children.Add(new Label { Content = "Selected citation association details", Target = detail });
        body.Children.Add(detail);
        var row = new WrapPanel();
        body.Children.Add(row);
        var metadata = WorkspacePicker.ActionButton(row, "Metadata…", "Info");
        var link = WorkspacePicker.ActionButton(row, "Link notebook selection…", "Note");
        var remove = WorkspacePicker.ActionButton(row, "Remove selected link", "Delete");
        var jump = WorkspacePicker.ActionButton(row, "Jump to excerpt", "Forward");
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        body.Children.Add(feedback);
        var actions = WriterActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Save links", "Save");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        var draft = original.ToList();
        CitationRow[] rows = Array.Empty<CitationRow>();
        CitationRow? selectedRow = null;
        ResearchPassageLink? jumpLink = null;
        NotebookPage[] Pages() => NotebookWorkspace.Pages(companion);
        void RefreshDetail()
        {
            bool has = selectedRow is not null;
            WorkspacePicker.SetActionState(metadata, has, "Open read-only saved source metadata for this citation; nothing is launched or fetched.", "Select a citation row first.");
            WorkspacePicker.SetActionState(link, has, "Capture the current notebook selection as a new linked passage for this citation in the draft.", "Select a citation row first.");
            WorkspacePicker.SetActionState(remove, has && selectedRow!.Link is not null, "Remove the selected passage link from this draft.", has ? "This citation row has no linked notebook passage." : "Select a citation row first.");
            WorkspacePicker.SetActionState(jump, has && selectedRow!.Link is not null, "Jump to the verified notebook page, heading or exact excerpt.", has ? "Link a notebook passage first." : "Select a citation row first.");
            WorkspacePicker.SetActionState(save, true, "Save this task's citation passage links. Cancel leaves saved links unchanged.", "");
            if (selectedRow is null)
            {
                detail.Text = "Select a citation row to inspect saved source metadata, the linked excerpt and missing associations.";
                return;
            }
            var pages = Pages();
            var location = selectedRow.Link is null ? null : ResearchPassages.Locate(selectedRow.Link.Passage, pages);
            detail.Text = CitationPassages.MetadataText(selectedRow.Source.Name, selectedRow.Source.Resource.Tab.Target,
                selectedRow.Source.Note, selectedRow.Status, location);
        }
        void RefreshList()
        {
            var pages = Pages();
            var all = new List<CitationRow>();
            foreach (var source in sources)
            {
                var statuses = CitationPassages.Evaluate(source.Key, source.Name, source.Note, draft.ToArray(), pages);
                foreach (var status in statuses)
                    all.Add(new CitationRow(source, status.Link, status));
            }
            string[] terms = search.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            rows = all.Where(item => issuesOnly.IsChecked != true || item.Status.HasIssues)
                .Where(item => terms.All(term => item.Status.Label.Contains(term, StringComparison.OrdinalIgnoreCase))).ToArray();
            list.ItemsSource = rows;
            if (selectedRow is not null)
            {
                var match = rows.FirstOrDefault(item => item.Source.Key == selectedRow.Source.Key &&
                    ((item.Link is null && selectedRow.Link is null) ||
                     (item.Link is not null && selectedRow.Link is not null && item.Link.Id == selectedRow.Link.Id)));
                list.SelectedItem = match;
            }
            if (list.SelectedItem is not CitationRow) selectedRow = null;
            summary.Text = CitationPassages.Summary(all.Select(item => item.Status)) + (all.Count == 0 ? "" : " · " + rows.Length.ToString(CultureInfo.InvariantCulture) + " shown");
            RefreshDetail();
        }
        search.TextChanged += (_, _) => RefreshList();
        issuesOnly.Click += (_, _) => RefreshList();
        list.SelectionChanged += (_, _) =>
        {
            selectedRow = list.SelectedItem as CitationRow;
            RefreshDetail();
        };
        metadata.Click += (_, _) =>
        {
            if (selectedRow is null) return;
            ShowCitationMetadata(dialog, selectedRow);
        };
        link.Click += (_, _) =>
        {
            if (selectedRow is null) return;
            if (closing || activeTask is null || focusSessionId != session || activeTask.TaskName != taskName)
            {
                feedback.Text = "The task changed. Reopen citation passages.";
                return;
            }
            var passage = CaptureResearchPassage(out string message);
            if (passage is null) { feedback.Text = message; return; }
            var created = ShowCitationLinkEditor(dialog, selectedRow.Source, passage);
            if (created is null) return;
            draft.Add(created);
            selectedRow = new CitationRow(selectedRow.Source, created,
                CitationPassages.Evaluate(selectedRow.Source.Key, selectedRow.Source.Name, selectedRow.Source.Note,
                    new[] { created }, Pages()).FirstOrDefault() ??
                new CitationPassageStatus(selectedRow.Source.Key, selectedRow.Source.Name, selectedRow.Source.Note.Citation,
                    selectedRow.Source.Note.Completeness, false, created, new[] { "Notebook passage linked" }));
            RefreshList();
            feedback.Text = "Notebook passage linked to this citation use in the draft. Save links to keep it.";
        };
        remove.Click += (_, _) =>
        {
            if (selectedRow?.Link is null) return;
            draft.RemoveAll(item => item.Id == selectedRow.Link.Id);
            selectedRow = new CitationRow(selectedRow.Source, null,
                CitationPassages.Evaluate(selectedRow.Source.Key, selectedRow.Source.Name, selectedRow.Source.Note,
                    draft.ToArray(), Pages()).FirstOrDefault() ??
                new CitationPassageStatus(selectedRow.Source.Key, selectedRow.Source.Name, selectedRow.Source.Note.Citation,
                    selectedRow.Source.Note.Completeness, false, null, new[] { "Notebook passage not linked" }));
            RefreshList();
            feedback.Text = "Passage link removed from the draft. Save links to keep this change.";
        };
        jump.Click += (_, _) =>
        {
            if (selectedRow?.Link is null) { feedback.Text = "No notebook passage is linked to this citation."; return; }
            var location = ResearchPassages.Locate(selectedRow.Link.Passage, Pages());
            if (!location.PageFound || !location.Verified)
            {
                feedback.Text = location.Message + " Re-link the passage rather than opening a stale selection.";
                RefreshDetail();
                return;
            }
            jumpLink = selectedRow.Link.Passage;
            dialog.DialogResult = true;
        };
        save.Click += (_, _) => dialog.DialogResult = true;
        RefreshList();
        if (rows.Length > 0) list.SelectedIndex = 0;
        dialog.Loaded += (_, _) => search.Focus();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null ||
            focusSessionId != session || activeTask.TaskName != taskName)
            return;
        var updatedLinks = draft.ToArray();
        if (!CitationPassages.SameDeck(original, updatedLinks))
        {
            try { focusStore.SaveCitationPassages(taskName, original, updatedLinks); }
            catch (Exception error)
            {
                WorkspaceDialog.ShowReport(this, "Could not save citation passages", error.Message);
                return;
            }
        }
        if (jumpLink is not null)
            JumpToResearchPassage(jumpLink, "Citation passage");
    }

    private CitationPassageLink? ShowCitationLinkEditor(Window owner, CitationSource source, ResearchPassageLink passage)
    {
        string pageTitle = NotebookWorkspace.Pages(companion).FirstOrDefault(page => page.Id == passage.PageId)?.Title ?? "Notebook page";
        string suggestedUse = string.IsNullOrWhiteSpace(source.Note.Source.Author)
            ? source.Name
            : "(" + source.Note.Source.Author.Trim() + ")";
        var editor = WriterDialog("Link citation to notebook passage",
            "Keep an explicit citation use and exact selected notebook excerpt. The source metadata stays in research details; no external resource is opened or fetched.",
            out var panel, 700);
        var use = AddResearchInput(panel, "Citation use or short marker", suggestedUse, false,
            "Short in-text citation marker or label that identifies this use, for example (Smith 12) or a source name. Required.");
        AddResearchInput(panel, "Source resource", source.Name, false, "Stable retained resource holding saved citation metadata.", true);
        AddResearchInput(panel, "Notebook page", pageTitle + " · " + passage.PageId.ToString("D"), false, "Verified stable notebook page identity.", true);
        AddResearchInput(panel, "Heading anchor", passage.Anchor.Length == 0 ? "(no preceding heading)" : passage.Anchor, false,
            "Heading slug inferred from the closest heading at or before the selection. It is used as a fallback locator only.", true);
        AddResearchInput(panel, "Exact notebook excerpt", passage.Excerpt, true, "Exact selected source text kept as the primary verified locator.", true);
        var notes = AddResearchInput(panel, "Passage notes · optional", "", true, "Optional private notes about why this excerpt supports the citation use.");
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        var actions = WriterActions(editor);
        CitationPassageLink? result = null;
        WorkspacePicker.Action(actions, "Add passage link", "Check", () =>
        {
            var built = CitationPassages.Create(Guid.NewGuid(), source.Key, use.Text, passage.PageId,
                passage.Anchor, passage.Excerpt, notes.Text, out string error);
            if (built is null) { issue.Text = error; return; }
            result = built;
            editor.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => editor.DialogResult = false).IsCancel = true;
        editor.Loaded += (_, _) => use.Focus();
        return WorkspaceDialog.Show(editor, owner) == true ? result : null;
    }

    private void ShowCitationMetadata(Window owner, CitationRow row)
    {
        var pages = NotebookWorkspace.Pages(companion);
        var location = row.Link is null ? null : ResearchPassages.Locate(row.Link.Passage, pages);
        string metadata = CitationPassages.MetadataText(row.Source.Name, row.Source.Resource.Tab.Target,
            row.Source.Note, row.Status, location);
        var dialog = WriterDialog("Citation source metadata",
            row.Source.Name + " · Read-only saved metadata and linked excerpt. Nothing is opened, fetched or changed.", out var body, 700);
        var text = new TextBox
        {
            Text = metadata, IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 220, MaxHeight = 360, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        AutomationProperties.SetName(text, "Read-only citation source metadata and linked excerpt");
        body.Children.Add(text);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        body.Children.Add(feedback);
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Copy summary", "Copy", () => WorkspacePicker.CopyText(metadata, message => feedback.Text = message));
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        WorkspaceDialog.Show(dialog, owner);
    }
}
