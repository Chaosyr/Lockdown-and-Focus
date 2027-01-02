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
    /// <summary>Opens the task-local cloze exercise manager with exact passage capture and answer checking.</summary>
    private void ShowClozeExercises()
    {
        if (activeTask is null || closing)
            return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        ClozeExercise[] original;
        try
        {
            original = focusStore.LoadClozeExercises(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load cloze exercises", error.Message);
            return;
        }
        var exercises = original.ToList();
        Guid? selectedId = null;
        bool revealAll = false;
        var answerInputs = new List<TextBox>();
        var answerStates = new List<TextBlock>();
        var dialog = WriterDialog("Cloze exercises",
            "Hide chosen spans inside an exact notebook selection or manually typed passage. Preview, reveal and check editable answers. Exercise data stays task-local; nothing is extracted from notes automatically.",
            out var panel, 780);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(summary, "Cloze exercise summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        panel.Children.Add(new TextBlock { Text = "Saved cloze exercises", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var list = new ListBox
        {
            DisplayMemberPath = nameof(ClozeExercise.ListLabel), MinHeight = 80, MaxHeight = 170,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(list, "Saved cloze exercises");
        AutomationProperties.SetHelpText(list, "Select an exercise to preview its masked passage, reveal answers or check typed answers.");
        panel.Children.Add(list);
        var editActions = new WrapPanel();
        panel.Children.Add(editActions);
        var addButton = WorkspacePicker.ActionButton(editActions, "Add manual exercise…", "Add");
        var captureButton = WorkspacePicker.ActionButton(editActions, "Capture selected passage…", "Note");
        var editButton = WorkspacePicker.ActionButton(editActions, "Edit selected…", "Edit");
        var deleteButton = WorkspacePicker.ActionButton(editActions, "Delete selected…", "Close");
        panel.Children.Add(new TextBlock { Text = "Preview and answer check · updates stay in the draft until Save exercises", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) });
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(detail);
        var previewBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 84, MaxHeight = 150,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(previewBox, "Cloze passage preview with hidden blanks");
        AutomationProperties.SetHelpText(previewBox, "Shows the exact passage with blanks replaced by numbered labels. Reveal answers shows the exact source spans without changing the saved exercise.");
        panel.Children.Add(previewBox);
        var answerKeyBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 48, MaxHeight = 110,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 8),
            Visibility = Visibility.Collapsed
        };
        AutomationProperties.SetName(answerKeyBox, "Cloze revealed answer key");
        panel.Children.Add(answerKeyBox);
        panel.Children.Add(new TextBlock { Text = "Accessible answer input · one field per blank", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var answersHost = new StackPanel();
        panel.Children.Add(answersHost);
        var checkActions = new WrapPanel();
        panel.Children.Add(checkActions);
        var revealButton = WorkspacePicker.ActionButton(checkActions, "Reveal answers", "View");
        var checkButton = WorkspacePicker.ActionButton(checkActions, "Check answers", "Check");
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        var saveButton = WorkspacePicker.ActionButton(actions, "Save exercises", "Save");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;

        ClozeExercise? Selected() => selectedId is Guid id ? exercises.FirstOrDefault(item => item.Id == id) : null;
        void UpdateActions()
        {
            var selected = Selected();
            WorkspacePicker.SetActionState(addButton, true, "Create a cloze exercise from a manually typed passage.", "");
            WorkspacePicker.SetActionState(captureButton, true, "Capture the exact selected notebook passage for a cloze exercise.", "");
            WorkspacePicker.SetActionState(editButton, selected is not null, "Edit the title, notes, blanks or answer alternatives of the selected exercise.", "Select an exercise first.");
            WorkspacePicker.SetActionState(deleteButton, selected is not null, "Remove the selected exercise from the draft; saved exercises stay until Save exercises.", "Select an exercise first.");
            WorkspacePicker.SetActionState(revealButton, selected is not null, revealAll ? "Hide the revealed answers again." : "Reveal exact answers and accepted alternatives.", "Select an exercise first.");
            WorkspacePicker.SetActionState(checkButton, selected is not null && answerInputs.Count > 0, "Check typed answers for every blank; unanswered fields stay distinct.", selected is null ? "Select an exercise first." : "This exercise has no blanks to check.");
            WorkspacePicker.SetActionState(saveButton, true, "Save this task's cloze exercises. Cancel leaves saved data unchanged.", "");
        }
        void SyncReveal()
        {
            var selected = Selected();
            if (selected is null)
            {
                previewBox.Text = exercises.Count == 0 ? "No cloze exercises saved for this task." : "Select an exercise to preview its blanked passage.";
                answerKeyBox.Visibility = Visibility.Collapsed;
                return;
            }
            previewBox.Text = ClozeExercises.Render(selected, revealAll);
            answerKeyBox.Text = ClozeExercises.AnswerKey(selected);
            answerKeyBox.Visibility = revealAll ? Visibility.Visible : Visibility.Collapsed;
            revealButton.Content = revealAll ? "Hide answers" : "Reveal answers";
        }
        void RefreshDetail()
        {
            answersHost.Children.Clear();
            answerInputs.Clear();
            answerStates.Clear();
            var selected = Selected();
            if (selected is null)
            {
                detail.Text = exercises.Count == 0
                    ? "No cloze exercises saved. Add a manual passage or capture selected notebook text."
                    : "Select an exercise to see its source reference and answer inputs.";
                SyncReveal();
                UpdateActions();
                return;
            }
            detail.Text = "Title: " + selected.Title + Environment.NewLine +
                (selected.HasSource ? "Source page: " + selected.SourceTitle : "Source: manual passage (no notebook reference)") +
                Environment.NewLine + "Passage characters: " + selected.SourceText.Length.ToString("N0", CultureInfo.InvariantCulture) +
                " · blanks: " + selected.Blanks.Length.ToString(CultureInfo.InvariantCulture) +
                (string.IsNullOrWhiteSpace(selected.Notes) ? "" : Environment.NewLine + "Notes: " + selected.Notes);
            for (int index = 0; index < selected.Blanks.Length; index++)
            {
                var blank = selected.Blanks[index];
                var box = new TextBox { Margin = new Thickness(0, 0, 0, 2) };
                AutomationProperties.SetName(box, "Answer for blank " + (index + 1).ToString(CultureInfo.InvariantCulture));
                AutomationProperties.SetHelpText(box, "Type the exact answer for this hidden span. Punctuation and internal spacing are kept; outer whitespace and letter case are ignored.");
                var state = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
                AutomationProperties.SetName(state, "Check state for blank " + (index + 1).ToString(CultureInfo.InvariantCulture));
                AutomationProperties.SetLiveSetting(state, AutomationLiveSetting.Polite);
                var label = new Label
                {
                    Content = "Blank " + (index + 1).ToString(CultureInfo.InvariantCulture) +
                        " · source span " + blank.Length.ToString(CultureInfo.InvariantCulture) + " character(s)",
                    Target = box
                };
                answersHost.Children.Add(label);
                answersHost.Children.Add(box);
                answersHost.Children.Add(state);
                box.KeyDown += (_, args) =>
                {
                    if (args.Key != Key.Enter)
                        return;
                    args.Handled = true;
                    CheckCloze();
                };
                answerInputs.Add(box);
                answerStates.Add(state);
            }
            if (selected.Blanks.Length == 0)
            {
                answersHost.Children.Add(new TextBlock
                {
                    Text = "This saved exercise has no blanks. Edit it to add at least one selection before checking answers.",
                    TextWrapping = TextWrapping.Wrap
                });
            }
            SyncReveal();
            UpdateActions();
        }
        void RebuildList()
        {
            list.ItemsSource = null;
            list.ItemsSource = exercises;
            if (selectedId is Guid keep)
            {
                var selected = exercises.FirstOrDefault(item => item.Id == keep);
                list.SelectedItem = selected;
                if (selected is null)
                    selectedId = null;
            }
            summary.Text = exercises.Count == 0
                ? "No cloze exercises in this draft."
                : $"{exercises.Count} cloze exercise(s) · {exercises.Sum(item => item.Blanks?.Length ?? 0)} blank(s) in the draft.";
            RefreshDetail();
        }
        void CheckCloze()
        {
            var selected = Selected();
            if (selected is null)
            {
                status.Text = "Select an exercise first.";
                return;
            }
            var states = ClozeExercises.CheckAll(selected, answerInputs.Select(box => box.Text).ToArray());
            for (int index = 0; index < answerStates.Count && index < states.Length; index++)
            {
                answerStates[index].Text = ClozeExercises.StateLabel(states[index]) +
                    (states[index] == StudyAnswerState.Incorrect && revealAll
                        ? " · revealed answer: " + selected.SourceText.Substring(selected.Blanks[index].Start, selected.Blanks[index].Length)
                        : "");
            }
            status.Text = $"{states.Count(value => value == StudyAnswerState.Correct)} correct · " +
                $"{states.Count(value => value == StudyAnswerState.Incorrect)} incorrect · " +
                $"{states.Count(value => value == StudyAnswerState.Unanswered)} unanswered. " +
                "Check answers only compares typed text; it does not change the exercise or task.";
        }
        void Replace(ClozeExercise updated)
        {
            int index = exercises.FindIndex(item => item.Id == updated.Id);
            if (index < 0)
                return;
            exercises[index] = updated;
            selectedId = updated.Id;
            revealAll = false;
            RebuildList();
        }
        addButton.Click += (_, _) =>
        {
            var created = ShowClozeEditor(dialog, null, false, null, Guid.Empty, "");
            if (created is null)
                return;
            exercises.Add(created);
            selectedId = created.Id;
            revealAll = false;
            RebuildList();
            status.Text = "Exercise added to the draft. Save exercises to keep it.";
        };
        captureButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || !string.Equals(activeTask.TaskName, taskName, StringComparison.Ordinal))
            {
                status.Text = "The task changed. Reopen cloze exercises.";
                return;
            }
            if (!PrepareActiveSourceSelection())
            {
                status.Text = "The active formatted selection cannot map to exact source text. Use source editing or select prose.";
                return;
            }
            var editor = ActiveNotebookSource;
            string excerpt = editor.SelectedText;
            if (string.IsNullOrWhiteSpace(excerpt))
            {
                status.Text = "Select nonblank notebook text first. Nothing is captured automatically.";
                return;
            }
            var page = ActiveNotebookPage();
            var created = ShowClozeEditor(dialog, null, true, excerpt, page.Id, page.Title);
            if (created is null)
                return;
            exercises.Add(created);
            selectedId = created.Id;
            revealAll = false;
            RebuildList();
            status.Text = "Captured selection added to the draft with exact source text attached. Save exercises to keep it.";
        };
        editButton.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null)
                return;
            var updated = ShowClozeEditor(dialog, selected, false, null, Guid.Empty, "");
            if (updated is null)
                return;
            Replace(updated);
            status.Text = "Exercise updated in the draft. Save exercises to keep it.";
        };
        deleteButton.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null || !FocusDialog.Confirm(dialog,
                $"Remove cloze exercise '{selected.Title}' from the draft? Cancel in the manager leaves saved exercises unchanged.", "Delete cloze exercise"))
                return;
            exercises.RemoveAll(item => item.Id == selected.Id);
            selectedId = null;
            RebuildList();
            status.Text = "Exercise removed from the draft. Save exercises to keep this change.";
        };
        revealButton.Click += (_, _) =>
        {
            if (Selected() is null)
                return;
            revealAll = !revealAll;
            SyncReveal();
            UpdateActions();
            if (revealAll)
                status.Text = "Answers revealed. Typed answers stay in their fields; Hide answers returns to the blanked preview.";
        };
        checkButton.Click += (_, _) => CheckCloze();
        list.SelectionChanged += (_, _) =>
        {
            selectedId = (list.SelectedItem as ClozeExercise)?.Id;
            revealAll = false;
            RefreshDetail();
        };
        saveButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || !string.Equals(activeTask.TaskName, taskName, StringComparison.Ordinal))
            {
                status.Text = "The task changed. Reopen cloze exercises.";
                return;
            }
            try
            {
                var updated = exercises.ToArray();
                focusStore.SaveClozeExercises(taskName, original, updated);
                original = updated;
                status.Text = "Cloze exercises saved for this task.";
                dialog.DialogResult = true;
            }
            catch (Exception error)
            {
                status.Text = "Could not save cloze exercises: " + error.Message;
            }
        };
        dialog.Loaded += (_, _) =>
        {
            RebuildList();
            list.Focus();
        };
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Creates or edits one cloze exercise draft with exact passage selection blanks and editable alternatives.</summary>
    /// <param name="owner">Owning exercise dialog.</param>
    /// <param name="existing">Existing exercise to edit, or null to create.</param>
    /// <param name="capture">Whether the new exercise captures an explicit notebook selection.</param>
    /// <param name="capturedText">Exact captured passage text.</param>
    /// <param name="pageId">Captured notebook page identity.</param>
    /// <param name="pageTitle">Captured notebook page title.</param>
    /// <returns>Valid edited or new exercise, or null when cancelled.</returns>
    private ClozeExercise? ShowClozeEditor(Window owner, ClozeExercise? existing, bool capture, string? capturedText,
        Guid pageId, string pageTitle)
    {
        bool lockedPassage = existing is not null || capture;
        string initialPassage = existing?.SourceText ?? (capture ? capturedText ?? "" : "");
        string initialTitle = existing?.Title ?? (capture ? pageTitle + " cloze" : "");
        string sourceKey = existing?.SourcePageKey ?? (capture ? ClozeExercises.SourceKey(pageId) : "");
        string sourceTitle = existing?.SourceTitle ?? (capture ? pageTitle : "");
        var draft = existing ?? new ClozeExercise(Guid.NewGuid(), initialTitle.Trim(), initialPassage, sourceKey, sourceTitle,
            Array.Empty<ClozeBlank>(), "");
        var editor = WriterDialog(existing is null ? (capture ? "Capture passage cloze" : "Add cloze exercise") : "Edit cloze exercise",
            lockedPassage
                ? "The passage stays exact. Select a span in the read-only passage preview and choose Add blank from selection, then edit accepted alternatives separately."
                : "Type an exact passage, then select text in it and choose Add blank from selection. Editing the passage clears existing blanks so offsets stay exact.",
            out var panel, 680);
        TextBox Field(string label, string value, bool multiline, bool readOnly, string help)
        {
            var box = new TextBox
            {
                Text = value, IsReadOnly = readOnly, AcceptsReturn = multiline, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8),
                VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled
            };
            if (multiline)
            {
                box.MinHeight = 68;
                box.MaxHeight = 150;
            }
            AutomationProperties.SetName(box, label);
            AutomationProperties.SetHelpText(box, help);
            panel.Children.Add(new Label { Content = label, Target = box });
            panel.Children.Add(box);
            return box;
        }
        var titleBox = Field("Title", draft.Title, false, false, "Exercise title shown in this task's cloze list.");
        var passageBox = Field("Exact passage" + (lockedPassage ? " · read-only" : ""), initialPassage, true, lockedPassage,
            lockedPassage ? "Exact captured or saved passage text. Select a span here to hide it; text cannot be rewritten." : "Type or paste the exact passage. Selected spans become blanks; punctuation is preserved.");
        if (draft.HasSource)
        {
            var sourceView = new TextBox
            {
                Text = "Notebook page: " + draft.SourceTitle + Environment.NewLine + "Page identity: " + draft.SourcePageKey,
                IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
            };
            AutomationProperties.SetName(sourceView, "Cloze captured source identity");
            panel.Children.Add(new Label { Content = "Source reference · read-only", Target = sourceView });
            panel.Children.Add(sourceView);
        }
        var previewBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 68, MaxHeight = 120,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(previewBox, "Cloze draft masked preview");
        panel.Children.Add(new Label { Content = "Masked preview · updates as blanks change", Target = previewBox });
        panel.Children.Add(previewBox);
        var blanksHost = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "Blanks and editable alternatives · alternatives one per line", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        panel.Children.Add(blanksHost);
        var blankActions = new WrapPanel();
        panel.Children.Add(blankActions);
        var addBlankButton = WorkspacePicker.ActionButton(blankActions, "Add blank from selection", "Add");
        var notesBox = Field("Notes · optional", draft.Notes, true, false, "Optional private notes for this exercise. Notes are saved locally and never enter review automatically.");
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        var altBoxes = new List<TextBox>();
        bool rebuilding = false;
        void SyncAlternatives()
        {
            for (int index = 0; index < altBoxes.Count && index < draft.Blanks.Length; index++)
            {
                var updated = ClozeExercises.SetAlternatives(draft, index, altBoxes[index].Text, out _);
                if (updated is not null)
                    draft = updated;
            }
        }
        void RefreshPreview()
        {
            previewBox.Text = draft.Blanks.Length == 0
                ? (draft.SourceText.Length == 0 ? "(Type or capture a passage, then select text and add a blank.)" : draft.SourceText)
                : ClozeExercises.Render(draft);
        }
        void RebuildBlanks()
        {
            rebuilding = true;
            blanksHost.Children.Clear();
            altBoxes.Clear();
            for (int index = 0; index < draft.Blanks.Length; index++)
            {
                var blank = draft.Blanks[index];
                string exact = blank.Start >= 0 && blank.End <= draft.SourceText.Length
                    ? draft.SourceText.Substring(blank.Start, blank.Length) : "(invalid span)";
                var heading = new TextBlock
                {
                    Text = $"Blank {index + 1} · exact span {blank.Start}–{blank.End}: \"{exact}\"",
                    TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2)
                };
                blanksHost.Children.Add(heading);
                var altBox = new TextBox
                {
                    Text = string.Join(Environment.NewLine, blank.Alternatives ?? Array.Empty<string>()),
                    AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 42, MaxHeight = 90,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 2)
                };
                AutomationProperties.SetName(altBox, "Accepted answer alternatives for blank " + (index + 1).ToString(CultureInfo.InvariantCulture));
                AutomationProperties.SetHelpText(altBox, "Optional extra answers accepted for this blank, one per line. The exact source span is always accepted.");
                blanksHost.Children.Add(altBox);
                altBoxes.Add(altBox);
                int capturedIndex = index;
                var remove = WorkspacePicker.ActionButton(blanksHost, "Remove blank " + (index + 1).ToString(CultureInfo.InvariantCulture), "Close");
                WorkspacePicker.SetActionState(remove, true, "Remove this blank from the draft; passage text stays unchanged.", "");
                remove.Click += (_, _) =>
                {
                    SyncAlternatives();
                    var updated = ClozeExercises.RemoveBlank(draft, capturedIndex, out string error);
                    if (updated is null)
                    {
                        issue.Text = error;
                        return;
                    }
                    draft = updated;
                    issue.Text = "";
                    RebuildBlanks();
                    RefreshPreview();
                };
            }
            if (draft.Blanks.Length == 0)
            {
                blanksHost.Children.Add(new TextBlock
                {
                    Text = "No blanks yet. Select a nonblank span in the exact passage, then choose Add blank from selection.",
                    TextWrapping = TextWrapping.Wrap
                });
            }
            rebuilding = false;
            RefreshPreview();
            addBlankButton.IsEnabled = draft.SourceText.Length > 0;
        }
        passageBox.TextChanged += (_, _) =>
        {
            if (rebuilding || lockedPassage)
                return;
            if (draft.SourceText == passageBox.Text)
                return;
            bool hadBlanks = draft.Blanks.Length > 0;
            draft = draft with { SourceText = passageBox.Text, Blanks = Array.Empty<ClozeBlank>() };
            RebuildBlanks();
            if (hadBlanks)
                issue.Text = "Passage changed. Existing blanks were cleared so their offsets stay exact.";
        };
        addBlankButton.Click += (_, _) =>
        {
            SyncAlternatives();
            var updated = ClozeExercises.ToggleSelection(draft, passageBox.SelectionStart, passageBox.SelectionLength, out string error);
            if (updated is null)
            {
                issue.Text = error;
                return;
            }
            draft = updated;
            issue.Text = "Blank added from the exact selection. Edit accepted alternatives below if helpful.";
            RebuildBlanks();
        };
        var actions = WriterActions(editor);
        var apply = WorkspacePicker.Action(actions, existing is null ? "Add to draft" : "Update draft exercise", "Check", () =>
        {
            SyncAlternatives();
            var result = ClozeExercises.Create(draft.Id, titleBox.Text, passageBox.Text, draft.SourcePageKey,
                draft.SourceTitle, draft.Blanks, notesBox.Text, out string error);
            if (result is null)
            {
                issue.Text = error;
                return;
            }
            draft = result;
            editor.DialogResult = true;
        });
        AutomationProperties.SetHelpText(apply, "Nothing is saved until Save exercises in the cloze manager.");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => editor.DialogResult = false).IsCancel = true;
        editor.Loaded += (_, _) =>
        {
            RebuildBlanks();
            passageBox.Focus();
        };
        return WorkspaceDialog.Show(editor, owner) == true ? draft : null;
    }

    /// <summary>Opens the task-local vocabulary notebook kept separate from the spelling dictionary.</summary>
    private void ShowVocabularyNotebook()
    {
        if (activeTask is null || closing)
            return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        VocabularyEntry[] original;
        try
        {
            original = focusStore.LoadVocabulary(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load vocabulary notebook", error.Message);
            return;
        }
        var entries = original.ToList();
        Guid? selectedId = null;
        var dialog = WriterDialog("Vocabulary notebook",
            "Store words, user-confirmed meanings, exact contextual excerpts and a user-controlled review status. This notebook is separate from the personal spelling dictionary. Nothing is defined, cited or extracted automatically.",
            out var panel, 820);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(summary, "Vocabulary notebook summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        var filterPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(filterPanel);
        var searchBox = new TextBox { MinWidth = 190, Margin = new Thickness(0, 0, 8, 4) };
        AutomationProperties.SetName(searchBox, "Search vocabulary notebook");
        AutomationProperties.SetHelpText(searchBox, "Literal words across word, meaning, context, source and status. Search is view-only.");
        searchBox.ToolTip = "Filter vocabulary by literal words. Search never edits entries.";
        filterPanel.Children.Add(searchBox);
        var filterStatus = new ComboBox
        {
            ItemsSource = new[] { "All" }.Concat(VocabularyStatuses.All).ToArray(), SelectedIndex = 0,
            MinWidth = 130, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(filterStatus, "Filter vocabulary by review status");
        AutomationProperties.SetHelpText(filterStatus, "Show every entry or one exact user-controlled review status. Changing the filter does not change any entry.");
        filterPanel.Children.Add(filterStatus);
        var list = new ListBox
        {
            DisplayMemberPath = nameof(VocabularyEntry.ListLabel), MinHeight = 92, MaxHeight = 200,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(list, "Vocabulary notebook entries");
        AutomationProperties.SetHelpText(list, "Select a word to see its confirmed meaning, contextual excerpt, source reference and review status.");
        panel.Children.Add(list);
        var editRow = new WrapPanel();
        panel.Children.Add(editRow);
        var addButton = WorkspacePicker.ActionButton(editRow, "Add manual word…", "Add");
        var captureButton = WorkspacePicker.ActionButton(editRow, "Capture notebook selection…", "Note");
        var editButton = WorkspacePicker.ActionButton(editRow, "Edit selected…", "Edit");
        var deleteButton = WorkspacePicker.ActionButton(editRow, "Delete selected…", "Close");
        panel.Children.Add(new TextBlock { Text = "Selected word details", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 4) });
        var detailView = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 100, MaxHeight = 180,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(detailView, "Selected vocabulary entry details");
        AutomationProperties.SetHelpText(detailView, "Read-only word, confirmed meaning, contextual excerpt, source and review status.");
        panel.Children.Add(detailView);
        var statusRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(statusRow);
        var statusBox = new ComboBox
        {
            ItemsSource = VocabularyStatuses.All, MinWidth = 130, Margin = new Thickness(0, 0, 8, 4)
        };
        AutomationProperties.SetName(statusBox, "Selected vocabulary review status");
        AutomationProperties.SetHelpText(statusBox, "Choose a user-controlled review status, then choose Update status. Status changes stay in the draft until Save notebook.");
        statusRow.Children.Add(statusBox);
        var updateStatusButton = WorkspacePicker.ActionButton(statusRow, "Update status", "Check");
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        var saveButton = WorkspacePicker.ActionButton(actions, "Save notebook", "Save");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;

        VocabularyEntry? Selected() => selectedId is Guid id ? entries.FirstOrDefault(item => item.Id == id) : null;
        void UpdateActions()
        {
            var selected = Selected();
            WorkspacePicker.SetActionState(addButton, true, "Create a vocabulary entry from user-typed text and meaning.", "");
            WorkspacePicker.SetActionState(captureButton, true, "Capture the selected notebook word or passage with exact context.", "");
            WorkspacePicker.SetActionState(editButton, selected is not null, "Edit the word, confirmed meaning or status; captured citations stay unchanged.", "Select a word first.");
            WorkspacePicker.SetActionState(deleteButton, selected is not null, "Remove the selected word from the draft; saved entries stay until Save notebook.", "Select a word first.");
            WorkspacePicker.SetActionState(updateStatusButton, selected is not null && statusBox.SelectedItem is string value && VocabularyStatuses.Valid(value),
                "Apply the selected review status to this draft entry.", selected is null ? "Select a word first." : "Choose a review status.");
            WorkspacePicker.SetActionState(saveButton, true, "Save this task's vocabulary notebook; Cancel leaves saved entries unchanged.", "");
        }
        void RefreshDetail()
        {
            var selected = Selected();
            if (selected is null)
            {
                detailView.Text = entries.Count == 0
                    ? "No vocabulary words saved for this task. Add a manual word or capture selected notebook text."
                    : "Select a word to view its confirmed meaning, context and citation.";
                statusBox.SelectedItem = null;
                UpdateActions();
                return;
            }
            string source = selected.SourceKind switch
            {
                "Notebook" => "Source: Notebook page '" + selected.SourceTitle + "' (" + selected.SourcePageKey + ")",
                "Website" => "Source: Website '" + selected.SourceTitle + "' · " + selected.SourceLocator,
                _ => "Source: Manual entry (no notebook or website citation)"
            };
            detailView.Text = "Word: " + selected.Word + Environment.NewLine +
                "Review status: " + selected.ReviewStatus + Environment.NewLine +
                "Meaning (user-confirmed): " + selected.Meaning + Environment.NewLine +
                source + Environment.NewLine + "Context excerpt:" + Environment.NewLine + selected.ContextExcerpt;
            statusBox.SelectedItem = selected.ReviewStatus;
            UpdateActions();
        }
        void RebuildList()
        {
            var visible = VocabularyNotebook.Filter(entries.ToArray(), searchBox.Text, filterStatus.SelectedItem as string);
            list.ItemsSource = null;
            list.ItemsSource = visible;
            if (selectedId is Guid keep)
            {
                var selected = visible.FirstOrDefault(item => item.Id == keep);
                list.SelectedItem = selected;
                if (selected is null)
                    selectedId = null;
            }
            summary.Text = VocabularyNotebook.Summary(entries.ToArray()) +
                (entries.Count == 0 ? "" : " · " + visible.Length.ToString("N0", CultureInfo.InvariantCulture) + " shown");
            RefreshDetail();
        }
        void Replace(VocabularyEntry updated)
        {
            int index = entries.FindIndex(item => item.Id == updated.Id);
            if (index < 0)
                return;
            entries[index] = updated;
            selectedId = updated.Id;
            RebuildList();
        }
        addButton.Click += (_, _) =>
        {
            var created = ShowVocabularyEditor(dialog, null, null, "", Guid.Empty, "", "", null, "Add to draft");
            if (created is null)
                return;
            entries.Add(created);
            selectedId = created.Id;
            RebuildList();
            status.Text = "Word added to the draft. Save notebook to keep it.";
        };
        captureButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || !string.Equals(activeTask.TaskName, taskName, StringComparison.Ordinal))
            {
                status.Text = "The task changed. Reopen the vocabulary notebook.";
                return;
            }
            if (!PrepareActiveSourceSelection())
            {
                status.Text = "The active formatted selection cannot map to exact source text. Use source editing or select prose.";
                return;
            }
            var editor = ActiveNotebookSource;
            string selectedText = editor.SelectedText;
            if (string.IsNullOrWhiteSpace(selectedText))
            {
                status.Text = "Select a notebook word or passage first. Nothing is captured automatically.";
                return;
            }
            var page = ActiveNotebookPage();
            string excerpt = VocabularyNotebook.ContextExcerpt(editor.Text, editor.SelectionStart, editor.SelectionLength);
            if (string.IsNullOrWhiteSpace(excerpt))
                excerpt = selectedText;
            string word = VocabularyNotebook.SuggestWord(selectedText);
            var created = ShowVocabularyEditor(dialog, null, "Notebook", word, page.Id, page.Title, "", excerpt, "Add to draft");
            if (created is null)
                return;
            entries.Add(created);
            selectedId = created.Id;
            RebuildList();
            status.Text = "Captured notebook context added to the draft. Confirm meaning and citation before Save notebook.";
        };
        editButton.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null)
                return;
            var updated = ShowVocabularyEditor(dialog, selected, null, "", Guid.Empty, "", "", null, "Update entry");
            if (updated is null)
                return;
            Replace(updated);
            status.Text = "Word updated in the draft. Save notebook to keep it.";
        };
        deleteButton.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null || !FocusDialog.Confirm(dialog,
                $"Remove '{selected.Word}' from the draft vocabulary notebook? The spelling dictionary is not affected.", "Delete vocabulary word"))
                return;
            entries.RemoveAll(item => item.Id == selected.Id);
            selectedId = null;
            RebuildList();
            status.Text = "Word removed from the draft. Save notebook to keep this change.";
        };
        updateStatusButton.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null)
            {
                status.Text = "Select a word first.";
                return;
            }
            var updated = VocabularyNotebook.SetStatus(selected, statusBox.SelectedItem as string, out string error);
            if (updated is null)
            {
                status.Text = error;
                return;
            }
            Replace(updated);
            status.Text = $"Review status set to {updated.ReviewStatus}. Save notebook to keep it.";
        };
        searchBox.TextChanged += (_, _) => RebuildList();
        filterStatus.SelectionChanged += (_, _) => RebuildList();
        list.SelectionChanged += (_, _) =>
        {
            selectedId = (list.SelectedItem as VocabularyEntry)?.Id;
            RefreshDetail();
        };
        saveButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || !string.Equals(activeTask.TaskName, taskName, StringComparison.Ordinal))
            {
                status.Text = "The task changed. Reopen the vocabulary notebook.";
                return;
            }
            try
            {
                var updated = entries.ToArray();
                focusStore.SaveVocabulary(taskName, original, updated);
                original = updated;
                status.Text = "Vocabulary notebook saved for this task. The spelling dictionary is unchanged.";
                dialog.DialogResult = true;
            }
            catch (Exception error)
            {
                status.Text = "Could not save vocabulary notebook: " + error.Message;
            }
        };
        dialog.Loaded += (_, _) =>
        {
            RebuildList();
            list.Focus();
        };
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Creates or edits one vocabulary entry with explicit source confirmation and separate spelling-dictionary storage.</summary>
    /// <param name="owner">Owning dialog or workspace.</param>
    /// <param name="existing">Existing entry to edit, or null to create.</param>
    /// <param name="captureKind">Notebook or Website for a new capture, or null for a manual entry or existing edit.</param>
    /// <param name="initialWord">Prefilled word for a new entry.</param>
    /// <param name="pageId">Notebook page identity for a Notebook capture.</param>
    /// <param name="pageTitle">Notebook page title or website title.</param>
    /// <param name="sourceLocator">Website address for a Website capture.</param>
    /// <param name="excerpt">Exact captured context excerpt, or null for manual entry.</param>
    /// <param name="confirmLabel">Label for the explicit save/add action.</param>
    /// <returns>Valid edited or new entry, or null when cancelled.</returns>
    private VocabularyEntry? ShowVocabularyEditor(Window owner, VocabularyEntry? existing, string? captureKind, string? initialWord,
        Guid pageId, string pageTitle, string sourceLocator, string? excerpt, string confirmLabel)
    {
        string sourceKind = existing?.SourceKind ?? captureKind ?? "Manual";
        bool lockedExcerpt = existing is not null && existing.SourceKind != "Manual" || captureKind is not null;
        string wordValue = existing?.Word ?? initialWord ?? "";
        string meaningValue = existing?.Meaning ?? "";
        string pageTitleValue = existing?.SourceTitle ?? pageTitle;
        string locatorValue = existing?.SourceLocator ?? sourceLocator;
        string excerptValue = existing?.ContextExcerpt ?? excerpt ?? "";
        var editor = WriterDialog(existing is null ? (captureKind is null ? "Add vocabulary word" : "Capture vocabulary · " + captureKind) : "Edit vocabulary word",
            "Enter your own meaning and confirm the citation. Context excerpts and citations are never generated automatically. The vocabulary notebook is separate from the personal spelling dictionary.",
            out var panel, 660);
        TextBox Field(string label, string value, bool multiline, bool readOnly, string help)
        {
            var box = new TextBox
            {
                Text = value, IsReadOnly = readOnly, AcceptsReturn = multiline, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8),
                VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled
            };
            if (multiline)
            {
                box.MinHeight = 68;
                box.MaxHeight = 140;
            }
            AutomationProperties.SetName(box, label);
            AutomationProperties.SetHelpText(box, help);
            panel.Children.Add(new Label { Content = label, Target = box });
            panel.Children.Add(box);
            return box;
        }
        var wordBox = Field("Word or phrase", wordValue, false, false, "The word or phrase you choose to study. Suggested from a selection only when it is a single token; edit it freely.");
        var meaningBox = Field("Meaning · user-confirmed definition", meaningValue, true, false, "Enter and confirm the meaning yourself. No online or automatic definition is used.");
        if (sourceKind != "Manual")
        {
            string identity = sourceKind == "Website" ? "Website: " + pageTitleValue + Environment.NewLine + locatorValue : "Notebook page: " + pageTitleValue;
            var sourceView = new TextBox
            {
                Text = identity, IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                MinHeight = 42, MaxHeight = 80, Margin = new Thickness(0, 0, 0, 8)
            };
            AutomationProperties.SetName(sourceView, "Vocabulary citation reference");
            panel.Children.Add(new Label { Content = "Citation · read-only", Target = sourceView });
            panel.Children.Add(sourceView);
        }
        var statusBox = new ComboBox
        {
            ItemsSource = VocabularyStatuses.All, SelectedItem = existing?.ReviewStatus ?? VocabularyStatuses.New,
            MinWidth = 150, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(statusBox, "Review status");
        AutomationProperties.SetHelpText(statusBox, "User-controlled review status. Status is saved only when you confirm this dialog.");
        panel.Children.Add(new Label { Content = "Review status", Target = statusBox });
        panel.Children.Add(statusBox);
        var excerptBox = Field(lockedExcerpt ? "Contextual excerpt · read-only" : "Contextual excerpt", excerptValue, true, lockedExcerpt,
            lockedExcerpt ? "Exact captured context text kept with its source reference." : "Enter the surrounding context or sentence that helps you remember this word.");
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        VocabularyEntry? resultEntry = null;
        var actions = WriterActions(editor);
        var apply = WorkspacePicker.Action(actions, existing is null ? confirmLabel : "Update entry", "Check", () =>
        {
            VocabularyEntry? result;
            string error;
            string statusValue = statusBox.SelectedItem as string ?? "";
            if (existing is not null)
                result = VocabularyNotebook.Edit(existing, wordBox.Text, meaningBox.Text, excerptBox.Text, statusValue, out error);
            else if (sourceKind == "Notebook")
                result = VocabularyNotebook.CaptureNotebook(Guid.NewGuid(), wordBox.Text, meaningBox.Text, pageId, pageTitleValue, excerptBox.Text, statusValue, out error);
            else if (sourceKind == "Website")
                result = VocabularyNotebook.CaptureWebsite(Guid.NewGuid(), wordBox.Text, meaningBox.Text, pageTitleValue, locatorValue, excerptBox.Text, statusValue, out error);
            else
                result = VocabularyNotebook.CreateManual(Guid.NewGuid(), wordBox.Text, meaningBox.Text, excerptBox.Text, statusValue, out error);
            if (result is null)
            {
                issue.Text = error;
                return;
            }
            resultEntry = result;
            editor.DialogResult = true;
        });
        AutomationProperties.SetHelpText(apply, "Confirm your own definition, citation and status. Nothing is saved until the vocabulary notebook or direct capture save completes.");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => editor.DialogResult = false).IsCancel = true;
        editor.Loaded += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(wordBox.Text))
                wordBox.Focus();
            else
                meaningBox.Focus();
        };
        return WorkspaceDialog.Show(editor, owner) == true ? resultEntry : null;
    }

    /// <summary>Quick-captures explicit browser selection into this task's vocabulary notebook after user confirmation.</summary>
    /// <param name="text">Exact selected website text.</param>
    /// <param name="title">Current browser page title.</param>
    /// <param name="address">Verified current page address.</param>
    /// <param name="current">Original browser navigation and session guard.</param>
    internal void CaptureVocabularyFromWebsite(string text, string title, string address, Func<bool> current)
    {
        if (closing || activeTask is null || !current())
            return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        VocabularyEntry[] original;
        try
        {
            original = focusStore.LoadVocabulary(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load vocabulary notebook", error.Message);
            return;
        }
        string pageTitle = string.IsNullOrWhiteSpace(title) ? address : title;
        var created = ShowVocabularyEditor(this, null, "Website", VocabularyNotebook.SuggestWord(text), Guid.Empty,
            pageTitle, address, text, "Save word");
        if (created is null)
            return;
        if (closing || activeTask is null || focusSessionId != session || !string.Equals(activeTask.TaskName, taskName, StringComparison.Ordinal) || !current())
            return;
        try
        {
            focusStore.SaveVocabulary(taskName, original, original.Append(created).ToArray());
            WorkspaceDialog.ShowReport(this, "Vocabulary saved",
                $"Saved '{created.Word}' to this task's vocabulary notebook. Your confirmed definition, citation and exact selected excerpt are kept separate from the spelling dictionary.");
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not save vocabulary word", error.Message);
        }
    }

    /// <summary>Opens the task-local practice test builder with separate answer keys and untimed review.</summary>
    private void ShowPracticeTests()
    {
        if (activeTask is null || closing)
            return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        PracticeTest[] original;
        try
        {
            original = focusStore.LoadPracticeTests(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load practice tests", error.Message);
            return;
        }
        var tests = original.ToList();
        Guid? selectedId = null;
        var dialog = WriterDialog("Practice test builder",
            "Compose manually authored questions, answer alternatives, explanations and section labels. Answer keys stay editable and separate from questions and from user responses. Review is untimed; selecting answers never saves them.",
            out var panel, 820);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(summary, "Practice test summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        panel.Children.Add(new TextBlock { Text = "Saved practice tests", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var list = new ListBox
        {
            DisplayMemberPath = nameof(PracticeTest.ListLabel), MinHeight = 86, MaxHeight = 170,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(list, "Saved practice tests");
        AutomationProperties.SetHelpText(list, "Select a practice test to view its sections, questions, separate answer key and untimed review action.");
        panel.Children.Add(list);
        var editRow = new WrapPanel();
        panel.Children.Add(editRow);
        var addButton = WorkspacePicker.ActionButton(editRow, "Add test…", "Add");
        var editButton = WorkspacePicker.ActionButton(editRow, "Edit selected…", "Edit");
        var deleteButton = WorkspacePicker.ActionButton(editRow, "Delete selected…", "Close");
        var reviewButton = WorkspacePicker.ActionButton(editRow, "Start untimed review…", "Play");
        panel.Children.Add(new TextBlock { Text = "Selected test overview · keys are shown read-only here", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 4) });
        var detailView = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 110, MaxHeight = 210,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(detailView, "Selected practice test details");
        AutomationProperties.SetHelpText(detailView, "Read-only sections, questions, alternatives, explanations and separate answer keys. Edit the test to change them.");
        panel.Children.Add(detailView);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        var saveButton = WorkspacePicker.ActionButton(actions, "Save tests", "Save");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;

        PracticeTest? Selected() => selectedId is Guid id ? tests.FirstOrDefault(item => item.Id == id) : null;
        void UpdateActions()
        {
            var selected = Selected();
            WorkspacePicker.SetActionState(addButton, true, "Create a manually authored practice test with questions and a separate answer key.", "");
            WorkspacePicker.SetActionState(editButton, selected is not null, "Edit the title, questions, alternatives, explanations or separate answer keys.", "Select a test first.");
            WorkspacePicker.SetActionState(deleteButton, selected is not null, "Remove the selected test from the draft; saved tests stay until Save tests.", "Select a test first.");
            WorkspacePicker.SetActionState(reviewButton, selected is not null, "Open untimed review; responses are session-local and not saved.", "Select a test first.");
            WorkspacePicker.SetActionState(saveButton, true, "Save this task's practice tests and separate answer keys; Cancel leaves saved tests unchanged.", "");
        }
        void RefreshDetail()
        {
            var selected = Selected();
            if (selected is null)
            {
                detailView.Text = tests.Count == 0
                    ? "No practice tests saved for this task. Add a test with manually authored questions and separate answer keys."
                    : "Select a practice test to view its sections and separate answer key.";
                UpdateActions();
                return;
            }
            var lines = new List<string> { "Title: " + selected.Title };
            var sections = selected.Questions.Select(question => question.Section).Distinct(StringComparer.Ordinal).ToArray();
            lines.Add("Sections: " + string.Join(", ", sections));
            for (int index = 0; index < selected.Questions.Length; index++)
            {
                var question = selected.Questions[index];
                int key = PracticeTests.CorrectIndex(selected, question.Id);
                lines.Add($"Q{index + 1} [{question.Section}] {question.Prompt}");
                for (int option = 0; option < question.Options.Length; option++)
                    lines.Add("   " + StudyOptionLetter(option) + ". " + question.Options[option]);
                lines.Add("   Answer key: " + (key >= 0 && key < question.Options.Length
                    ? StudyOptionLetter(key) + ". " + question.Options[key] : "(not set)"));
                lines.Add("   Explanation: " + question.Explanation);
            }
            detailView.Text = string.Join(Environment.NewLine, lines);
            UpdateActions();
        }
        void RebuildList()
        {
            list.ItemsSource = null;
            list.ItemsSource = tests;
            if (selectedId is Guid keep)
            {
                var selected = tests.FirstOrDefault(item => item.Id == keep);
                list.SelectedItem = selected;
                if (selected is null)
                    selectedId = null;
            }
            summary.Text = tests.Count == 0
                ? "No practice tests in this draft."
                : $"{tests.Count} test(s) · {tests.Sum(item => item.Questions?.Length ?? 0)} question(s) in the draft.";
            RefreshDetail();
        }
        void Replace(PracticeTest updated)
        {
            int index = tests.FindIndex(item => item.Id == updated.Id);
            if (index < 0)
                return;
            tests[index] = updated;
            selectedId = updated.Id;
            RebuildList();
        }
        addButton.Click += (_, _) =>
        {
            var created = ShowPracticeTestEditor(dialog, null);
            if (created is null)
                return;
            tests.Add(created);
            selectedId = created.Id;
            RebuildList();
            status.Text = "Practice test added to the draft. Save tests to keep it.";
        };
        editButton.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null)
                return;
            var updated = ShowPracticeTestEditor(dialog, selected);
            if (updated is null)
                return;
            Replace(updated);
            status.Text = "Practice test updated in the draft. Save tests to keep it.";
        };
        deleteButton.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is null || !FocusDialog.Confirm(dialog,
                $"Remove practice test '{selected.Title}' from the draft? Cancel in the manager leaves saved tests unchanged.", "Delete practice test"))
                return;
            tests.RemoveAll(item => item.Id == selected.Id);
            selectedId = null;
            RebuildList();
            status.Text = "Practice test removed from the draft. Save tests to keep this change.";
        };
        reviewButton.Click += (_, _) =>
        {
            var selected = Selected();
            if (selected is not null)
                ShowPracticeReview(dialog, selected);
        };
        list.SelectionChanged += (_, _) =>
        {
            selectedId = (list.SelectedItem as PracticeTest)?.Id;
            RefreshDetail();
        };
        saveButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || !string.Equals(activeTask.TaskName, taskName, StringComparison.Ordinal))
            {
                status.Text = "The task changed. Reopen practice tests.";
                return;
            }
            try
            {
                var updated = tests.ToArray();
                focusStore.SavePracticeTests(taskName, original, updated);
                original = updated;
                status.Text = "Practice tests saved for this task.";
                dialog.DialogResult = true;
            }
            catch (Exception error)
            {
                status.Text = "Could not save practice tests: " + error.Message;
            }
        };
        dialog.Loaded += (_, _) =>
        {
            RebuildList();
            list.Focus();
        };
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Creates or edits one practice test draft with separate editable answer keys.</summary>
    /// <param name="owner">Owning test manager dialog.</param>
    /// <param name="existing">Existing test to edit, or null to create.</param>
    /// <returns>Valid edited or new test, or null when cancelled.</returns>
    private PracticeTest? ShowPracticeTestEditor(Window owner, PracticeTest? existing)
    {
        var questions = existing?.Questions.ToList() ?? new List<PracticeQuestion>();
        var keys = existing is null
            ? new List<int?>()
            : existing.Questions.Select(question =>
            {
                int index = PracticeTests.CorrectIndex(existing, question.Id);
                return index >= 0 ? (int?)index : null;
            }).ToList();
        Guid? selectedQuestionId = null;
        bool syncingKeys = false;
        var editor = WriterDialog(existing is null ? "Add practice test" : "Edit practice test",
            "Author questions, alternatives and explanations here. The correct alternative stays in a separate editable answer key below and is never mixed into question text or user responses.",
            out var panel, 780);
        TextBox Field(string label, string value, bool multiline, string help)
        {
            var box = new TextBox
            {
                Text = value, AcceptsReturn = multiline, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8),
                VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled
            };
            if (multiline)
            {
                box.MinHeight = 68;
                box.MaxHeight = 150;
            }
            AutomationProperties.SetName(box, label);
            AutomationProperties.SetHelpText(box, help);
            panel.Children.Add(new Label { Content = label, Target = box });
            panel.Children.Add(box);
            return box;
        }
        var titleBox = Field("Test title", existing?.Title ?? "", false, "Title shown in this task's practice test list.");
        panel.Children.Add(new TextBlock { Text = "Questions and explanations", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var questionList = new ListBox
        {
            DisplayMemberPath = nameof(PracticeQuestion.ListLabel), MinHeight = 88, MaxHeight = 170,
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(questionList, "Practice test questions");
        AutomationProperties.SetHelpText(questionList, "Select a question to edit or remove it. Answer keys are edited in the separate section below.");
        panel.Children.Add(questionList);
        var questionRow = new WrapPanel();
        panel.Children.Add(questionRow);
        var addQuestionButton = WorkspacePicker.ActionButton(questionRow, "Add question…", "Add");
        var editQuestionButton = WorkspacePicker.ActionButton(questionRow, "Edit selected question…", "Edit");
        var removeQuestionButton = WorkspacePicker.ActionButton(questionRow, "Remove selected question…", "Close");
        panel.Children.Add(new TextBlock
        {
            Text = "Separate editable answer key · choose one correct alternative per question; attempts never edit these keys",
            FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4)
        });
        var keyHost = new StackPanel();
        panel.Children.Add(keyHost);
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);

        PracticeQuestion? SelectedQuestion() => selectedQuestionId is Guid id ? questions.FirstOrDefault(item => item.Id == id) : null;
        void UpdateEditorActions()
        {
            var selected = SelectedQuestion();
            WorkspacePicker.SetActionState(addQuestionButton, true, "Add a manually authored question with alternatives and an explanation.", "");
            WorkspacePicker.SetActionState(editQuestionButton, selected is not null, "Edit the selected question text, alternatives or explanation.", "Select a question first.");
            WorkspacePicker.SetActionState(removeQuestionButton, selected is not null, "Remove the selected question and its separate answer key entry from the draft.", "Select a question first.");
        }
        void RefreshQuestions()
        {
            questionList.ItemsSource = null;
            questionList.ItemsSource = questions;
            if (selectedQuestionId is Guid keep)
            {
                var selected = questions.FirstOrDefault(item => item.Id == keep);
                questionList.SelectedItem = selected;
                if (selected is null)
                    selectedQuestionId = null;
            }
            UpdateEditorActions();
        }
        void RebuildKeyPanel()
        {
            syncingKeys = true;
            keyHost.Children.Clear();
            for (int index = 0; index < questions.Count; index++)
            {
                var question = questions[index];
                var row = new StackPanel { Margin = new Thickness(0, 0, 0, 4) };
                var choices = new[] { "Choose correct alternative…" }
                    .Concat(question.Options.Select((option, optionIndex) => StudyOptionLetter(optionIndex) + ". " + option)).ToArray();
                var combo = new ComboBox
                {
                    ItemsSource = choices, MinWidth = 280,
                    SelectedIndex = keys[index] is int key && key >= 0 && key < question.Options.Length ? key + 1 : 0
                };
                AutomationProperties.SetName(combo, "Answer key for question " + (index + 1).ToString(CultureInfo.InvariantCulture));
                AutomationProperties.SetHelpText(combo, "Separate editable answer key. Choose the correct alternative; changing it never edits question text or a saved attempt.");
                var label = new Label
                {
                    Content = $"Q{index + 1} · {question.Section}: {question.Prompt}",
                    Target = combo, ContentStringFormat = null
                };
                int capturedIndex = index;
                combo.SelectionChanged += (_, _) =>
                {
                    if (syncingKeys)
                        return;
                    keys[capturedIndex] = combo.SelectedIndex > 0 ? combo.SelectedIndex - 1 : null;
                };
                row.Children.Add(label);
                row.Children.Add(combo);
                keyHost.Children.Add(row);
            }
            if (questions.Count == 0)
            {
                keyHost.Children.Add(new TextBlock
                {
                    Text = "No questions yet. Add questions before choosing separate answer keys.",
                    TextWrapping = TextWrapping.Wrap
                });
            }
            syncingKeys = false;
        }
        questionList.SelectionChanged += (_, _) =>
        {
            selectedQuestionId = (questionList.SelectedItem as PracticeQuestion)?.Id;
            UpdateEditorActions();
        };
        addQuestionButton.Click += (_, _) =>
        {
            var created = ShowPracticeQuestionEditor(editor, null);
            if (created is null)
                return;
            questions.Add(created);
            keys.Add(null);
            selectedQuestionId = created.Id;
            RefreshQuestions();
            RebuildKeyPanel();
            issue.Text = "Question added. Choose its separate answer key below.";
        };
        editQuestionButton.Click += (_, _) =>
        {
            var selected = SelectedQuestion();
            if (selected is null)
                return;
            int index = questions.FindIndex(item => item.Id == selected.Id);
            if (index < 0)
                return;
            var updated = ShowPracticeQuestionEditor(editor, selected);
            if (updated is null)
                return;
            questions[index] = updated;
            if (keys[index] is int key && key >= updated.Options.Length)
                keys[index] = null;
            RefreshQuestions();
            RebuildKeyPanel();
            issue.Text = "Question updated in the draft.";
        };
        removeQuestionButton.Click += (_, _) =>
        {
            var selected = SelectedQuestion();
            if (selected is null)
                return;
            int index = questions.FindIndex(item => item.Id == selected.Id);
            if (index < 0)
                return;
            if (!FocusDialog.Confirm(editor, $"Remove question '{selected.Prompt}' and its separate answer key entry from this draft?", "Remove practice question"))
                return;
            questions.RemoveAt(index);
            keys.RemoveAt(index);
            selectedQuestionId = null;
            RefreshQuestions();
            RebuildKeyPanel();
            issue.Text = "Question and its separate key entry removed from the draft.";
        };
        PracticeTest? savedTest = null;
        var actions = WriterActions(editor);
        var apply = WorkspacePicker.Action(actions, existing is null ? "Save test to draft" : "Update draft test", "Check", () =>
        {
            var answerKeys = new List<PracticeAnswerKey>();
            for (int index = 0; index < questions.Count; index++)
            {
                if (keys[index] is not int correct)
                {
                    issue.Text = $"Choose a separate answer key for question {index + 1}.";
                    return;
                }
                answerKeys.Add(new PracticeAnswerKey(questions[index].Id, correct));
            }
            var result = PracticeTests.CreateTest(existing?.Id ?? Guid.NewGuid(), titleBox.Text, questions.ToArray(), answerKeys.ToArray(), out string error);
            if (result is null)
            {
                issue.Text = error;
                return;
            }
            savedTest = result;
            editor.DialogResult = true;
        });
        AutomationProperties.SetHelpText(apply, "Nothing is saved until Save tests in the practice test manager.");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => editor.DialogResult = false).IsCancel = true;
        editor.Loaded += (_, _) =>
        {
            RefreshQuestions();
            RebuildKeyPanel();
            titleBox.Focus();
        };
        return WorkspaceDialog.Show(editor, owner) == true ? savedTest : null;
    }

    /// <summary>Creates or edits one manually authored practice question without its answer key.</summary>
    /// <param name="owner">Owning practice test editor.</param>
    /// <param name="existing">Existing question to edit, or null to create.</param>
    /// <returns>Valid edited or new question, or null when cancelled.</returns>
    private PracticeQuestion? ShowPracticeQuestionEditor(Window owner, PracticeQuestion? existing)
    {
        var editor = WriterDialog(existing is null ? "Add practice question" : "Edit practice question",
            "Author the prompt, answer alternatives and explanation. The correct answer key is edited separately in the practice test builder.",
            out var panel, 660);
        TextBox Field(string label, string value, bool multiline, string help)
        {
            var box = new TextBox
            {
                Text = value, AcceptsReturn = multiline, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8),
                VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled
            };
            if (multiline)
            {
                box.MinHeight = 68;
                box.MaxHeight = 140;
            }
            AutomationProperties.SetName(box, label);
            AutomationProperties.SetHelpText(box, help);
            panel.Children.Add(new Label { Content = label, Target = box });
            panel.Children.Add(box);
            return box;
        }
        var sectionBox = Field("Section label", existing?.Section ?? "General", false, "Groups feedback by section. Blank defaults to General.");
        var promptBox = Field("Question prompt", existing?.Prompt ?? "", true, "The manually authored question shown during untimed review.");
        var optionsBox = Field("Answer alternatives · one per line (2–6)", existing is null ? "" : PracticeTests.FormatOptions(existing.Options), true,
            "Enter two to six distinct alternatives, one per line. This dialog never chooses a correct answer.");
        var explanationBox = Field("Explanation", existing?.Explanation ?? "", true, "Shown after Check answers in untimed review; never auto-generated.");
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        PracticeQuestion? resultQuestion = null;
        var actions = WriterActions(editor);
        var apply = WorkspacePicker.Action(actions, existing is null ? "Add question" : "Update question", "Check", () =>
        {
            var result = PracticeTests.CreateQuestion(existing?.Id ?? Guid.NewGuid(), sectionBox.Text, promptBox.Text, optionsBox.Text, explanationBox.Text, out string error);
            if (result is null)
            {
                issue.Text = error;
                return;
            }
            resultQuestion = result;
            editor.DialogResult = true;
        });
        AutomationProperties.SetHelpText(apply, "Adds or updates this question in the practice test draft, not in saved task data yet.");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => editor.DialogResult = false).IsCancel = true;
        editor.Loaded += (_, _) => promptBox.Focus();
        return WorkspaceDialog.Show(editor, owner) == true ? resultQuestion : null;
    }

    /// <summary>Shows a temporary untimed read-only review with section feedback and unanswered/incorrect distinction.</summary>
    /// <param name="owner">Owning practice test dialog.</param>
    /// <param name="test">Valid practice test with separate answer keys.</param>
    private void ShowPracticeReview(Window owner, PracticeTest test)
    {
        var dialog = WriterDialog("Practice test review",
            "Untimed review. Answer keys are read-only here; selected responses and feedback stay session-local and are not saved. Leave any question blank to see it labeled Unanswered rather than Incorrect.",
            out var body, 820);
        var responses = new int?[test.Questions.Length];
        var radiosByQuestion = new Dictionary<int, RadioButton[]>();
        bool syncing = false;
        foreach (var group in test.Questions.Select((question, index) => (question, index)).GroupBy(item => item.question.Section))
        {
            body.Children.Add(new TextBlock
            {
                Text = "Section · " + group.Key, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 4)
            });
            foreach (var item in group)
            {
                var question = item.question;
                int questionIndex = item.index;
                body.Children.Add(new TextBlock
                {
                    Text = $"Question {questionIndex + 1}: {question.Prompt}", TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 2)
                });
                var radios = new RadioButton[question.Options.Length];
                for (int optionIndex = 0; optionIndex < question.Options.Length; optionIndex++)
                {
                    int selectedIndex = optionIndex;
                    var radio = new RadioButton
                    {
                        Content = StudyOptionLetter(optionIndex) + ". " + question.Options[optionIndex],
                        GroupName = "practice-" + question.Id.ToString("N"),
                        Margin = new Thickness(14, 0, 0, 2)
                    };
                    AutomationProperties.SetName(radio, $"Question {questionIndex + 1} alternative {StudyOptionLetter(optionIndex)}: {question.Options[optionIndex]}");
                    AutomationProperties.SetHelpText(radio, "Select one answer for this question. Leaving all unselected keeps it Unanswered.");
                    radio.Checked += (_, _) =>
                    {
                        if (syncing)
                            return;
                        responses[questionIndex] = selectedIndex;
                    };
                    radios[optionIndex] = radio;
                    body.Children.Add(radio);
                }
                radiosByQuestion[questionIndex] = radios;
            }
        }
        body.Children.Add(new TextBlock
        {
            Text = "Section-based feedback · select Check answers to review", FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 4)
        });
        var feedbackView = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 110, MaxHeight = 230,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 4),
            Text = "Choose answers if you wish, then choose Check answers. Unanswered questions stay labeled Unanswered, not Incorrect."
        };
        AutomationProperties.SetName(feedbackView, "Practice test section feedback");
        AutomationProperties.SetHelpText(feedbackView, "Read-only section totals and per-question feedback with answer keys and explanations. No timer or automatic checking runs.");
        AutomationProperties.SetLiveSetting(feedbackView, AutomationLiveSetting.Polite);
        body.Children.Add(feedbackView);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        body.Children.Add(status);
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Check answers", "Check", () =>
        {
            var review = PracticeTests.Evaluate(test,
                test.Questions.Select((question, index) => new PracticeResponse(question.Id, responses[index])).ToArray(), out string error);
            if (review is null)
            {
                feedbackView.Text = error;
                return;
            }
            var lines = new List<string>();
            foreach (var section in review.Sections)
            {
                lines.Add(PracticeTests.SectionSummary(section));
                foreach (var item in section.Questions)
                {
                    string outcome = item.State switch
                    {
                        StudyAnswerState.Correct => "Correct",
                        StudyAnswerState.Incorrect => "Incorrect · your answer: " + StudyOptionLetter(item.SelectedIndex ?? 0) + ". " + item.SelectedOption,
                        _ => "Unanswered"
                    };
                    lines.Add("  Question: " + item.Prompt);
                    lines.Add("    " + outcome + " · answer key: " + StudyOptionLetter(item.CorrectIndex) + ". " + item.CorrectOption);
                    lines.Add("    Explanation: " + item.Explanation);
                }
            }
            feedbackView.Text = string.Join(Environment.NewLine, lines);
            status.Text = "Checked without a timer. Answer keys stay read-only in review; responses and feedback are not saved.";
        });
        WorkspacePicker.Action(actions, "Clear responses", "Undo", () =>
        {
            syncing = true;
            foreach (var radio in radiosByQuestion.Values.SelectMany(group => group))
                radio.IsChecked = false;
            syncing = false;
            Array.Fill(responses, null);
            feedbackView.Text = "Responses cleared. Choose answers if you wish, then choose Check answers. Unanswered questions stay labeled Unanswered, not Incorrect.";
            status.Text = "Responses cleared for this temporary review. Saved questions and keys are unchanged.";
        });
        WorkspacePicker.Action(actions, "Exit review", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Loaded += (_, _) =>
        {
            var first = radiosByQuestion.Values.SelectMany(group => group).FirstOrDefault();
            first?.Focus();
            status.Text = "Untimed review opened. Choose answers if you wish, then Check answers. Exit leaves saved tests unchanged.";
        };
        WorkspaceDialog.Show(dialog, owner);
    }

    /// <summary>Formats an option or answer-key index as a readable letter.</summary>
    /// <param name="index">Zero-based option index.</param>
    /// <returns>Option letter A through Z, or a numeric fallback.</returns>
    private static string StudyOptionLetter(int index) => index is >= 0 and < 26
        ? ((char)('A' + index)).ToString()
        : (index + 1).ToString(CultureInfo.InvariantCulture);
}
