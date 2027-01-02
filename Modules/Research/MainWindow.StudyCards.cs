using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Creates or edits one flashcard draft, optionally with an explicit notebook selection reference.</summary>
    /// <param name="owner">Owning deck dialog.</param>
    /// <param name="existing">Existing card to edit, or null to create.</param>
    /// <param name="capture">Whether the new card uses an explicit notebook selection.</param>
    /// <param name="excerpt">Exact selected notebook text for a capture.</param>
    /// <param name="pageId">Selected notebook page identity for a capture.</param>
    /// <param name="pageTitle">Selected notebook page title for a capture.</param>
    /// <param name="today">Local date for a new card's initial review.</param>
    /// <returns>Valid edited or new card, or null when cancelled.</returns>
    private Flashcard? ShowFlashcardEditor(Window owner, Flashcard? existing, bool capture, string? excerpt, Guid pageId, string pageTitle, DateOnly today)
    {
        string title = existing is not null ? "Edit flashcard" : capture ? "Capture notebook selection" : "Add flashcard";
        string description = existing is not null
            ? "Edit the deck, question, answer or tags. The source reference and review schedule stay unchanged."
            : capture
                ? "Capture the explicitly selected notebook passage. The exact selected text stays as the source reference; edit only the question, answer, deck or tags."
                : "Add a manual card to this task's draft deck. Nothing is filled from notebook text.";
        var editor = WriterDialog(title, description, out var panel, 620);
        TextBox Field(string label, string value, bool multiline, string help)
        {
            var box = new TextBox
            {
                Text = value, Margin = new Thickness(0, 0, 0, 8),
                AcceptsReturn = multiline, TextWrapping = TextWrapping.Wrap,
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
        var deckBox = Field("Deck", existing?.Deck ?? "General", false, "Cards with the same deck name stay together in filters and review mode.");
        var frontBox = Field("Question or front", existing?.Front ?? (capture ? (excerpt ?? "").Trim() : ""), true, "Question, term or prompt shown during review. Punctuation and line breaks are kept.");
        var backBox = Field("Answer or back", existing?.Back ?? "", true, "Answer or explanation revealed on request during review.");
        var tagsBox = Field("Tags · comma or semicolon separated", existing is not null ? StudyCards.FormatTags(existing.Tags) : "", false, "Optional tags for filtering. Duplicate tags are removed without changing the first spelling.");
        string? sourceTitle = existing is not null && existing.HasSource ? existing.SourceTitle : capture ? pageTitle : null;
        string? sourceExcerpt = existing is not null && existing.HasSource ? existing.SourceExcerpt : capture ? excerpt : null;
        if (sourceTitle is not null && sourceExcerpt is not null)
        {
            panel.Children.Add(new TextBlock { Text = "Source reference · read-only", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
            var sourceView = new TextBox
            {
                Text = "Page: " + sourceTitle + Environment.NewLine + sourceExcerpt,
                IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                MinHeight = 56, MaxHeight = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 0, 0, 8)
            };
            AutomationProperties.SetName(sourceView, "Captured notebook source reference");
            AutomationProperties.SetHelpText(sourceView, "Read-only page title and exact selected text retained with this card.");
            panel.Children.Add(sourceView);
        }
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        Flashcard? edited = null;
        var actions = WriterActions(editor);
        var apply = WorkspacePicker.Action(actions, existing is null ? "Add to draft" : "Update draft card", "Check", () =>
        {
            Flashcard? result;
            string error;
            if (existing is not null)
                result = StudyCards.Edit(existing, deckBox.Text, frontBox.Text, backBox.Text, tagsBox.Text, out error);
            else if (capture)
                result = StudyCards.Capture(Guid.NewGuid(), deckBox.Text, frontBox.Text, backBox.Text, tagsBox.Text,
                    pageId, pageTitle, excerpt, today, out error);
            else
                result = StudyCards.Create(Guid.NewGuid(), deckBox.Text, frontBox.Text, backBox.Text, tagsBox.Text,
                    "", "", "", today, out error);
            if (result is null)
            {
                issue.Text = error;
                return;
            }
            edited = result;
            editor.DialogResult = true;
        });
        apply.ToolTip = existing is null ? "Add this validated card to the draft deck." : "Apply these changes to the draft card.";
        AutomationProperties.SetHelpText(apply, "Nothing is saved until Save deck in the flashcard dialog.");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => editor.DialogResult = false).IsCancel = true;
        editor.Loaded += (_, _) =>
        {
            if (existing is null && capture)
            {
                backBox.Focus();
            }
            else
            {
                deckBox.Focus();
                deckBox.SelectAll();
            }
        };
        return WorkspaceDialog.Show(editor, owner) == true ? edited : null;
    }

    /// <summary>Opens the task-local flashcard deck manager with explicit schedule, import and export controls.</summary>
    private void ShowFlashcardDecks()
    {
        if (activeTask is null || closing)
            return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        DateOnly today = DateOnly.FromDateTime(DateTime.Now);
        Flashcard[] original;
        try
        {
            original = focusStore.LoadStudyCards(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load flashcards", error.Message);
            return;
        }
        var cards = original.ToList();
        Guid? selectedId = null;
        Flashcard[] visible = Array.Empty<Flashcard>();
        string selectedDeck = "";
        string selectedTag = "";
        bool syncingFilters = false;
        var dialog = WriterDialog("Flashcard decks",
            "Create manual cards or explicitly capture selected notebook text. Cards stay task-local; Save writes only this task's deck. Source references are preserved, and the optional spaced schedule uses your chosen recall difficulty with no streaks, penalties or exit effects. Nothing is extracted automatically.",
            out var panel, 780);
        panel.Children.Add(new TextBlock { Text = "Deck and review queue", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(summary, "Flashcard deck summary");
        AutomationProperties.SetHelpText(summary, "Shows card count, number due on or before today and the earliest or next review date.");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        var filters = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(filters);
        var deckFilter = new ComboBox { ItemsSource = new[] { "All decks" }, SelectedIndex = 0, MinWidth = 180, Margin = new Thickness(0, 0, 8, 6) };
        AutomationProperties.SetName(deckFilter, "Filter flashcards by deck");
        AutomationProperties.SetHelpText(deckFilter, "Show every deck or one exact deck. Filtering never edits cards or changes schedules.");
        deckFilter.ToolTip = "View-only deck filter. Choose All decks to restore every card.";
        filters.Children.Add(deckFilter);
        var tagFilter = new ComboBox { ItemsSource = new[] { "All tags" }, SelectedIndex = 0, MinWidth = 160, Margin = new Thickness(0, 0, 8, 6) };
        AutomationProperties.SetName(tagFilter, "Filter flashcards by tag");
        AutomationProperties.SetHelpText(tagFilter, "Show every tag or cards with one exact tag. Filtering is view-only.");
        tagFilter.ToolTip = "View-only tag filter. Choose All tags to restore every card.";
        filters.Children.Add(tagFilter);
        var searchBox = new TextBox { MinWidth = 180, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(searchBox, "Search flashcards");
        AutomationProperties.SetHelpText(searchBox, "Search literal words across deck, question, answer, tags and captured source text.");
        searchBox.ToolTip = "Filter visible cards by literal words. Search does not edit cards.";
        panel.Children.Add(searchBox);
        var dueOnly = new CheckBox
        {
            Content = $"Due queue only (on or before {today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)})",
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(dueOnly, "Show due queue only");
        AutomationProperties.SetHelpText(dueOnly, "When checked, list only cards whose next review date is today or earlier, ordered by review date. This changes only the view.");
        dueOnly.ToolTip = "View-only due queue. Next review dates never change automatically.";
        panel.Children.Add(dueOnly);
        var list = new ListBox
        {
            DisplayMemberPath = nameof(Flashcard.ListLabel),
            MinHeight = 86, MaxHeight = 220, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(list, "Flashcard deck cards");
        AutomationProperties.SetHelpText(list, "Select one card to view details and enable edit, rating, postpone and reset controls.");
        panel.Children.Add(list);
        var detailView = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 108, MaxHeight = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(detailView, "Selected flashcard details");
        AutomationProperties.SetHelpText(detailView, "Read-only question, answer, deck, tags, source reference and review schedule for the selected card.");
        panel.Children.Add(detailView);
        panel.Children.Add(new TextBlock { Text = "Card editing", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var cardActions = new WrapPanel();
        panel.Children.Add(cardActions);
        var addButton = WorkspacePicker.ActionButton(cardActions, "Add manual card…", "Add");
        var captureButton = WorkspacePicker.ActionButton(cardActions, "Capture selected text…", "Note");
        var editButton = WorkspacePicker.ActionButton(cardActions, "Edit selected…", "Edit");
        var deleteButton = WorkspacePicker.ActionButton(cardActions, "Delete selected…", "Close");
        panel.Children.Add(new TextBlock { Text = "Recall and schedule · updates stay in the draft until Save deck", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) });
        var scheduleActions = new WrapPanel();
        panel.Children.Add(scheduleActions);
        var againButton = WorkspacePicker.ActionButton(scheduleActions, "Again", "History");
        var hardButton = WorkspacePicker.ActionButton(scheduleActions, "Hard", "Edit");
        var goodButton = WorkspacePicker.ActionButton(scheduleActions, "Good", "Check");
        var easyButton = WorkspacePicker.ActionButton(scheduleActions, "Easy", "Play");
        var postpone1Button = WorkspacePicker.ActionButton(scheduleActions, "Postpone 1 day", "Calendar");
        var postpone3Button = WorkspacePicker.ActionButton(scheduleActions, "Postpone 3 days", "Calendar");
        var postpone7Button = WorkspacePicker.ActionButton(scheduleActions, "Postpone 7 days", "Calendar");
        var resetButton = WorkspacePicker.ActionButton(scheduleActions, "Reset schedule", "Refresh");
        AutomationProperties.SetHelpText(againButton, "Rate Again: reset to stage 0 and schedule the next review in 1 day.");
        AutomationProperties.SetHelpText(hardButton, "Rate Hard: lower the stage by one (minimum 0) and schedule the matching interval.");
        AutomationProperties.SetHelpText(goodButton, "Rate Good: raise the stage by one (maximum 5) and schedule the matching interval.");
        AutomationProperties.SetHelpText(easyButton, "Rate Easy: raise the stage by two (maximum 5) and schedule the matching interval.");
        AutomationProperties.SetHelpText(postpone1Button, "Move next review to today plus one day without changing the review stage.");
        AutomationProperties.SetHelpText(postpone3Button, "Move next review to today plus three days without changing the review stage.");
        AutomationProperties.SetHelpText(postpone7Button, "Move next review to today plus seven days without changing the review stage.");
        AutomationProperties.SetHelpText(resetButton, "Clear the last rating and set stage 0 due today. Card text, tags and source stay unchanged.");
        panel.Children.Add(new TextBlock
        {
            Text = "Scheduling rule: stages 0–5 review after 1, 3, 7, 14, 30 and 60 days. Again resets to stage 0; Hard lowers by one (minimum 0); Good raises by one; Easy raises by two (both maximum 5). Postpone sets the next review to today plus 1, 3 or 7 days without changing stage. No streaks, penalties, automatic reviews or exit conditions apply.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8)
        });
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        var saveButton = WorkspacePicker.ActionButton(actions, "Save deck", "Save");
        WorkspacePicker.SetActionState(saveButton, true, "Save this task's flashcard deck, schedule and source references.", "");
        var importButton = WorkspacePicker.ActionButton(actions, "Import deck…", "Open");
        AutomationProperties.SetHelpText(importButton, "Import a validated local JSON flashcard deck into the draft; existing cards stay unchanged.");
        var exportButton = WorkspacePicker.ActionButton(actions, "Export visible cards…", "Save");
        var reviewButton = WorkspacePicker.ActionButton(actions, "Start review mode…", "Play");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;

        Flashcard? SelectedCard() => selectedId is Guid id ? cards.FirstOrDefault(card => card.Id == id) : null;
        void UpdateActions()
        {
            var selected = SelectedCard();
            bool hasSelection = selected is not null;
            bool anyCards = cards.Count > 0;
            WorkspacePicker.SetActionState(addButton, true, "Add a manual flashcard to the draft deck.", "");
            WorkspacePicker.SetActionState(captureButton, true, "Capture the explicitly selected notebook text as a card with a source reference.", "");
            WorkspacePicker.SetActionState(editButton, hasSelection, "Edit the selected card's deck, question, answer or tags.", "Select a card first.");
            WorkspacePicker.SetActionState(deleteButton, hasSelection, "Remove the selected card from the draft; saved cards stay until Save deck.", "Select a card first.");
            string selectFirst = "Select a card first.";
            WorkspacePicker.SetActionState(againButton, hasSelection, "Rate Again: reset to stage 0 and next review in 1 day.", selectFirst);
            WorkspacePicker.SetActionState(hardButton, hasSelection, "Rate Hard: lower stage by one (minimum 0) and use that interval.", selectFirst);
            WorkspacePicker.SetActionState(goodButton, hasSelection, "Rate Good: raise stage by one (maximum 5) and use that interval.", selectFirst);
            WorkspacePicker.SetActionState(easyButton, hasSelection, "Rate Easy: raise stage by two (maximum 5) and use that interval.", selectFirst);
            WorkspacePicker.SetActionState(postpone1Button, hasSelection, "Move next review to today plus 1 day without changing stage.", selectFirst);
            WorkspacePicker.SetActionState(postpone3Button, hasSelection, "Move next review to today plus 3 days without changing stage.", selectFirst);
            WorkspacePicker.SetActionState(postpone7Button, hasSelection, "Move next review to today plus 7 days without changing stage.", selectFirst);
            WorkspacePicker.SetActionState(resetButton, hasSelection, "Clear the last rating and set stage 0 due today; preserve card content and source.", selectFirst);
            WorkspacePicker.SetActionState(importButton, true, "Import a validated local JSON deck into the draft.", "");
            WorkspacePicker.SetActionState(exportButton, visible.Length > 0, "Export currently visible cards to a local JSON file.",
                !anyCards ? "No cards to export." : "No visible cards match the current filters.");
            WorkspacePicker.SetActionState(reviewButton, anyCards, "Open temporary review mode with cards, notebook notes or questions.", "Add or import a card first.");
        }
        void RefreshDetail()
        {
            string newLine = Environment.NewLine;
            var card = SelectedCard();
            if (card is null)
            {
                detailView.Text = cards.Count == 0
                    ? "No cards saved for this task. Add a manual card or capture selected notebook text."
                    : "Select a card to view its full question, answer, source reference and schedule.";
                return;
            }
            string source = card.HasSource
                ? "Source page: " + card.SourceTitle + newLine + card.SourceExcerpt
                : "Source: manual card (no notebook reference)";
            detailView.Text = string.Join(newLine,
                "Deck: " + card.Deck,
                "Question: " + card.Front,
                "Answer: " + card.Back,
                "Tags: " + (card.TagsLabel.Length > 0 ? card.TagsLabel : "None"),
                source,
                "Schedule stage: " + card.Stage.ToString(CultureInfo.InvariantCulture) + " of " + StudyCards.MaximumStage.ToString(CultureInfo.InvariantCulture),
                card.ScheduleLabel);
        }
        void RefreshFilters()
        {
            string[] decks = new[] { "All decks" }.Concat(StudyCards.Decks(cards.ToArray())).ToArray();
            string[] tags = new[] { "All tags" }.Concat(StudyCards.Tags(cards.ToArray())).ToArray();
            syncingFilters = true;
            deckFilter.ItemsSource = decks;
            int deckIndex = Array.FindIndex(decks, choice => string.Equals(choice, selectedDeck, StringComparison.OrdinalIgnoreCase));
            deckFilter.SelectedIndex = deckIndex >= 0 ? deckIndex : 0;
            selectedDeck = deckFilter.SelectedIndex > 0 ? decks[deckFilter.SelectedIndex] : "";
            tagFilter.ItemsSource = tags;
            int tagIndex = Array.FindIndex(tags, choice => string.Equals(choice, selectedTag, StringComparison.OrdinalIgnoreCase));
            tagFilter.SelectedIndex = tagIndex >= 0 ? tagIndex : 0;
            selectedTag = tagFilter.SelectedIndex > 0 ? tags[tagFilter.SelectedIndex] : "";
            syncingFilters = false;
        }
        void RebuildList()
        {
            RefreshFilters();
            visible = StudyCards.Filter(cards.ToArray(), selectedDeck, selectedTag, searchBox.Text);
            if (dueOnly.IsChecked == true)
                visible = StudyCards.DueQueue(visible, today);
            list.ItemsSource = visible;
            if (selectedId is Guid keep)
            {
                var selected = visible.FirstOrDefault(card => card.Id == keep);
                list.SelectedItem = selected;
                if (selected is null)
                    selectedId = null;
            }
            summary.Text = StudyCards.Summary(cards.ToArray(), today) +
                (cards.Count == 0 ? "" : " · " + visible.Length.ToString("N0", CultureInfo.InvariantCulture) + " shown" +
                    (dueOnly.IsChecked == true ? " · due queue order" : ""));
            RefreshDetail();
            UpdateActions();
        }
        void ReplaceCard(Flashcard updated)
        {
            int index = cards.FindIndex(card => card.Id == updated.Id);
            if (index < 0)
                return;
            cards[index] = updated;
            selectedId = updated.Id;
            RebuildList();
        }
        void ApplyRating(RecallDifficulty difficulty)
        {
            var selected = SelectedCard();
            if (selected is null)
            {
                status.Text = "Select a card first.";
                return;
            }
            var rated = StudyCards.Rate(selected, difficulty, today, out string error);
            if (rated is null)
            {
                status.Text = error;
                return;
            }
            ReplaceCard(rated);
            status.Text = $"Rated {difficulty}. Next review: {rated.NextReviewLabel} (stage {rated.Stage} of {StudyCards.MaximumStage}). Save deck to keep this schedule.";
        }
        void ApplyPostpone(int days)
        {
            var selected = SelectedCard();
            if (selected is null)
            {
                status.Text = "Select a card first.";
                return;
            }
            var postponed = StudyCards.Postpone(selected, days, today, out string error);
            if (postponed is null)
            {
                status.Text = error;
                return;
            }
            ReplaceCard(postponed);
            status.Text = $"Postponed {days} day(s). Next review: {postponed.NextReviewLabel}. Review stage stays {postponed.Stage}. Save deck to keep this change.";
        }
        void ApplyReset()
        {
            var selected = SelectedCard();
            if (selected is null)
            {
                status.Text = "Select a card first.";
                return;
            }
            var reset = StudyCards.ResetSchedule(selected, today, out string error);
            if (reset is null)
            {
                status.Text = error;
                return;
            }
            ReplaceCard(reset);
            status.Text = $"Schedule reset. Stage 0, due today ({reset.NextReviewLabel}). Card text, tags and source remain unchanged. Save deck to keep this change.";
        }
        againButton.Click += (_, _) => ApplyRating(RecallDifficulty.Again);
        hardButton.Click += (_, _) => ApplyRating(RecallDifficulty.Hard);
        goodButton.Click += (_, _) => ApplyRating(RecallDifficulty.Good);
        easyButton.Click += (_, _) => ApplyRating(RecallDifficulty.Easy);
        postpone1Button.Click += (_, _) => ApplyPostpone(1);
        postpone3Button.Click += (_, _) => ApplyPostpone(3);
        postpone7Button.Click += (_, _) => ApplyPostpone(7);
        resetButton.Click += (_, _) => ApplyReset();
        addButton.Click += (_, _) =>
        {
            var created = ShowFlashcardEditor(dialog, null, false, null, Guid.Empty, "", today);
            if (created is null)
                return;
            cards.Add(created);
            selectedId = created.Id;
            RebuildList();
            status.Text = "Card added to the draft. Save deck to keep it.";
        };
        captureButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || !string.Equals(activeTask.TaskName, taskName, StringComparison.Ordinal))
            {
                status.Text = "The task changed. Reopen flashcards.";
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
                status.Text = "Select text in the active notebook editor first. Nothing is captured automatically.";
                return;
            }
            Guid pageId = ActiveNotebookPageId;
            string pageTitle = ActiveNotebookPage().Title;
            var captured = ShowFlashcardEditor(dialog, null, true, excerpt, pageId, pageTitle, today);
            if (captured is null)
                return;
            cards.Add(captured);
            selectedId = captured.Id;
            RebuildList();
            status.Text = $"Captured selected text from '{captured.SourceTitle}' in the draft. Exact source text stays attached. Save deck to keep it.";
        };
        editButton.Click += (_, _) =>
        {
            var selected = SelectedCard();
            if (selected is null)
                return;
            var updated = ShowFlashcardEditor(dialog, selected, false, null, Guid.Empty, "", today);
            if (updated is null)
                return;
            ReplaceCard(updated);
            status.Text = "Card updated in the draft. Save deck to keep it.";
        };
        deleteButton.Click += (_, _) =>
        {
            var selected = SelectedCard();
            if (selected is null)
                return;
            if (!FocusDialog.Confirm(dialog, $"Remove card '{selected.Front}' from the draft? Cancel in the deck dialog still leaves saved cards unchanged.", "Delete flashcard"))
                return;
            cards.RemoveAll(card => card.Id == selected.Id);
            selectedId = null;
            RebuildList();
            status.Text = "Card removed from the draft. Save deck to keep this change.";
        };
        importButton.Click += (_, _) =>
        {
            var file = new OpenFileDialog { Filter = "Flashcard deck (*.json)|*.json|All files (*.*)|*.*" };
            if (file.ShowDialog(dialog) != true)
                return;
            string json;
            try
            {
                json = File.ReadAllText(file.FileName);
            }
            catch (Exception error)
            {
                status.Text = "Could not read flashcard file: " + error.Message;
                return;
            }
            var imported = FlashcardExport.Parse(json, out string parseError);
            if (imported is null)
            {
                status.Text = parseError;
                return;
            }
            if (!FocusDialog.Confirm(dialog, $"Import {imported.Length:N0} card(s) into the draft? Existing cards stay unchanged. Colliding card IDs receive fresh identities; text, source references and review schedules are preserved.",
                "Import flashcard deck"))
                return;
            var merged = FlashcardExport.Merge(cards.ToArray(), imported, out int added, out string mergeError);
            if (merged is null)
            {
                status.Text = mergeError;
                return;
            }
            cards.Clear();
            cards.AddRange(merged);
            selectedId = null;
            RebuildList();
            status.Text = $"Imported {added:N0} card(s) into the draft. Save deck to keep them.";
        };
        exportButton.Click += (_, _) =>
        {
            if (visible.Length == 0)
            {
                status.Text = "No visible cards match the current filters.";
                return;
            }
            if (!FlashcardExport.TrySerialize(visible, out string json, out string exportError))
            {
                status.Text = exportError;
                return;
            }
            var file = new SaveFileDialog
            {
                Filter = "Flashcard deck (*.json)|*.json|All files (*.*)|*.*",
                FileName = "flashcards.json", OverwritePrompt = true
            };
            if (file.ShowDialog(dialog) != true)
                return;
            try
            {
                File.WriteAllText(file.FileName, json);
                status.Text = $"Exported {visible.Length:N0} visible card(s) to {file.FileName}. This export includes current draft edits.";
            }
            catch (Exception error)
            {
                status.Text = "Could not export cards: " + error.Message;
            }
        };
        reviewButton.Click += (_, _) => ShowStudyReview(dialog, cards.ToArray());
        saveButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || focusSessionId != session || !string.Equals(activeTask.TaskName, taskName, StringComparison.Ordinal))
            {
                status.Text = "The task changed. Reopen flashcards.";
                return;
            }
            try
            {
                Flashcard[] updated = cards.ToArray();
                focusStore.SaveStudyCards(taskName, original, updated);
                original = updated;
                status.Text = "Flashcard deck saved for this task.";
                dialog.DialogResult = true;
            }
            catch (Exception error)
            {
                status.Text = "Could not save flashcards: " + error.Message;
            }
        };
        deckFilter.SelectionChanged += (_, _) =>
        {
            if (syncingFilters)
                return;
            selectedDeck = deckFilter.SelectedIndex > 0 ? deckFilter.SelectedItem as string ?? "" : "";
            RebuildList();
        };
        tagFilter.SelectionChanged += (_, _) =>
        {
            if (syncingFilters)
                return;
            selectedTag = tagFilter.SelectedIndex > 0 ? tagFilter.SelectedItem as string ?? "" : "";
            RebuildList();
        };
        searchBox.TextChanged += (_, _) => RebuildList();
        dueOnly.Checked += (_, _) => RebuildList();
        dueOnly.Unchecked += (_, _) => RebuildList();
        list.SelectionChanged += (_, _) =>
        {
            selectedId = (list.SelectedItem as Flashcard)?.Id;
            RefreshDetail();
            UpdateActions();
        };
        dialog.Loaded += (_, _) =>
        {
            RebuildList();
            list.Focus();
        };
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Opens setup and a temporary read-only review view for explicitly selected cards, notes and questions.</summary>
    /// <param name="owner">Optional owning dialog, such as the flashcard deck manager.</param>
    /// <param name="draftCards">Optional draft deck to review without saving; null loads the saved task deck.</param>
    private void ShowStudyReview(Window? owner = null, Flashcard[]? draftCards = null)
    {
        if (activeTask is null || closing)
            return;
        Window parent = owner ?? this;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        DateOnly today = DateOnly.FromDateTime(DateTime.Now);
        Flashcard[] cards;
        if (draftCards is not null)
        {
            if (!StudyCards.ValidDeck(draftCards))
            {
                WorkspaceDialog.ShowReport(parent, "Could not start study review", "The draft deck contains invalid or duplicate cards.");
                return;
            }
            cards = draftCards;
        }
        else
        {
            try
            {
                cards = focusStore.LoadStudyCards(taskName);
            }
            catch (Exception error)
            {
                WorkspaceDialog.ShowReport(parent, "Could not load flashcards", error.Message);
                return;
            }
        }
        var pages = NotebookWorkspace.Pages(companion).ToArray();
        var setup = WriterDialog("Study review mode",
            "Choose the cards, notebook notes and questions for a temporary read-only review. The current task, progress and focus restrictions stay unchanged. There is no timer, scoring, streak penalty or compulsory interaction; pause or exit at any time.",
            out var setupPanel, 720);
        setupPanel.Children.Add(new TextBlock
        {
            Text = $"Review date: {today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} · Task: {taskName} · Focus restrictions and progress stay as they are.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var scope = new ComboBox { ItemsSource = new[] { "Due cards only", "All cards" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(scope, "Review card scope");
        AutomationProperties.SetHelpText(scope, "Due cards only uses the local review date shown above; All cards ignores next review dates for this temporary view.");
        scope.ToolTip = "Due cards only or every card in the chosen deck. This view never changes review schedules.";
        setupPanel.Children.Add(new Label { Content = "Card scope", Target = scope });
        setupPanel.Children.Add(scope);
        var deck = new ComboBox
        {
            ItemsSource = new[] { "All decks" }.Concat(StudyCards.Decks(cards)).ToArray(),
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(deck, "Review deck filter");
        AutomationProperties.SetHelpText(deck, "Include cards from every deck or only one exact deck.");
        setupPanel.Children.Add(new Label { Content = "Deck", Target = deck });
        setupPanel.Children.Add(deck);
        setupPanel.Children.Add(new TextBlock { Text = "Notebook notes · explicit selection; none are included by default", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var notesHost = new StackPanel();
        var noteChecks = new List<(Guid Id, CheckBox Box)>();
        foreach (var page in pages.Where(page => !string.IsNullOrWhiteSpace(page.Text)))
        {
            var box = new CheckBox
            {
                Content = $"{page.Title} · {page.Text.Length.ToString("N0", CultureInfo.InvariantCulture)} source units",
                IsChecked = false, Margin = new Thickness(0, 2, 0, 2)
            };
            AutomationProperties.SetName(box, "Include notebook note " + page.Title + " in review");
            AutomationProperties.SetHelpText(box, "Checked pages appear read-only in this temporary review. Notebook content is not changed or saved by review mode.");
            box.ToolTip = "Include this read-only notebook page as a note item in the review queue.";
            notesHost.Children.Add(box);
            noteChecks.Add((page.Id, box));
        }
        if (noteChecks.Count == 0)
            notesHost.Children.Add(new TextBlock { Text = "No nonblank notebook pages are available for explicit inclusion.", TextWrapping = TextWrapping.Wrap });
        setupPanel.Children.Add(new ScrollViewer
        {
            Content = notesHost, MaxHeight = 130, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 8)
        });
        setupPanel.Children.Add(new TextBlock { Text = "Optional review questions · one per line; not saved", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var questions = new TextBox
        {
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 48, MaxHeight = 100,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(questions, "Optional temporary review questions");
        AutomationProperties.SetHelpText(questions, "Enter one question per line to include in this review only. Questions are never saved.");
        setupPanel.Children.Add(questions);
        var queueSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(queueSummary, "Review queue summary");
        AutomationProperties.SetLiveSetting(queueSummary, AutomationLiveSetting.Polite);
        setupPanel.Children.Add(queueSummary);
        StudyReviewItem[] BuildItems() => StudyReviewQueue.Build(cards, scope.SelectedIndex == 0,
            deck.SelectedIndex > 0 ? deck.SelectedItem as string : "", today, pages,
            noteChecks.Where(pair => pair.Box.IsChecked == true).Select(pair => pair.Id).ToArray(),
            questions.Text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None));
        StudyReviewItem[] selectedItems = Array.Empty<StudyReviewItem>();
        Action updateStart = () => { };
        var setupActions = WriterActions(setup);
        var startButton = WorkspacePicker.ActionButton(setupActions, "Start review", "Play");
        updateStart = () =>
        {
            var items = BuildItems();
            int cardCount = items.Count(item => item.Kind == StudyReviewItemKind.Card);
            int noteCount = items.Count(item => item.Kind == StudyReviewItemKind.Note);
            int questionCount = items.Count(item => item.Kind == StudyReviewItemKind.Question);
            queueSummary.Text = items.Length == 0
                ? "No review items selected. Choose cards, check notebook notes or enter a question."
                : $"{cardCount} card(s), {noteCount} note(s), {questionCount} question(s) selected.";
            WorkspacePicker.SetActionState(startButton, items.Length > 0,
                "Open the temporary read-only review view with these selected items.",
                "Select at least one card, notebook note or review question.");
        };
        startButton.Click += (_, _) =>
        {
            var items = BuildItems();
            if (items.Length == 0)
            {
                queueSummary.Text = "No review items selected. Choose cards, check notebook notes or enter a question.";
                return;
            }
            selectedItems = items;
            setup.DialogResult = true;
        };
        WorkspacePicker.Action(setupActions, "Cancel", "Close", () => setup.DialogResult = false).IsCancel = true;
        scope.SelectionChanged += (_, _) => updateStart();
        deck.SelectionChanged += (_, _) => updateStart();
        questions.TextChanged += (_, _) => updateStart();
        foreach (var pair in noteChecks)
        {
            pair.Box.Checked += (_, _) => updateStart();
            pair.Box.Unchecked += (_, _) => updateStart();
        }
        setup.Loaded += (_, _) => { updateStart(); scope.Focus(); };
        if (WorkspaceDialog.Show(setup, parent) == true && selectedItems.Length > 0 &&
            !closing && activeTask is not null && focusSessionId == session &&
            string.Equals(activeTask.TaskName, taskName, StringComparison.Ordinal))
            ShowStudyReviewWindow(parent, taskName, selectedItems);
    }

    /// <summary>Shows the dedicated temporary review view with keyboard navigation, pause and exit controls.</summary>
    /// <param name="owner">Owning dialog or workspace.</param>
    /// <param name="taskName">Active task identity shown for context only.</param>
    /// <param name="items">Explicit review queue.</param>
    private void ShowStudyReviewWindow(Window owner, string taskName, StudyReviewItem[] items)
    {
        var view = WriterDialog("Study review mode",
            $"Temporary read-only review for {taskName}. The current task, progress and focus restrictions stay unchanged. Left and Right move between items, Space reveals a card answer, P pauses or resumes, and Escape exits. No interaction is required.",
            out var panel, 740);
        var session = StudyReviewSession.Create(items);
        var progress = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(progress, "Review progress");
        AutomationProperties.SetLiveSetting(progress, AutomationLiveSetting.Polite);
        panel.Children.Add(progress);
        var promptHeading = new TextBlock { Text = "Prompt", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(promptHeading);
        var promptBox = new FlowDocumentScrollViewer
        {
            IsToolBarVisible = false,
            MinHeight = 120, MaxHeight = 240, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(promptBox, "Review prompt or note text");
        AutomationProperties.SetHelpText(promptBox, "Read-only prompt, question or selected notebook note for the current review item.");
        panel.Children.Add(promptBox);
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        panel.Children.Add(detail);
        var answerHeading = new TextBlock { Text = "Answer", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(answerHeading);
        var answerBox = new FlowDocumentScrollViewer
        {
            IsToolBarVisible = false,
            MinHeight = 72, MaxHeight = 170, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(answerBox, "Review card answer");
        AutomationProperties.SetHelpText(answerBox, "Read-only answer shown only when you choose Reveal answer or press Space for a card.");
        panel.Children.Add(answerBox);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(view);
        var previousButton = WorkspacePicker.ActionButton(actions, "Previous", "Back");
        var revealButton = WorkspacePicker.ActionButton(actions, "Reveal answer", "View");
        var nextButton = WorkspacePicker.ActionButton(actions, "Next", "Forward");
        var pauseButton = WorkspacePicker.ActionButton(actions, "Pause review", "Pause");
        var exitButton = WorkspacePicker.Action(actions, "Exit review", "Close", () => view.DialogResult = false);
        exitButton.IsCancel = true;
        void Refresh()
        {
            var current = session.Current;
            progress.Text = session.PositionLabel + (current is null ? "" : " · " + KindLabel(current.Kind));
            if (current is null)
            {
                promptHeading.Text = "Review";
                promptBox.Document = NotebookMarkdown.Render("No review items.");
                promptBox.Visibility = Visibility.Visible;
                detail.Visibility = Visibility.Collapsed;
                answerHeading.Visibility = Visibility.Collapsed;
                answerBox.Visibility = Visibility.Collapsed;
            }
            else if (session.Paused)
            {
                promptHeading.Text = "Paused";
                promptBox.Document = NotebookMarkdown.Render("Review is paused. Nothing is running. Resume when ready.");
                promptBox.Visibility = Visibility.Visible;
                detail.Visibility = Visibility.Collapsed;
                answerHeading.Visibility = Visibility.Collapsed;
                answerBox.Visibility = Visibility.Collapsed;
            }
            else
            {
                promptHeading.Text = current.Kind switch
                {
                    StudyReviewItemKind.Card => "Question",
                    StudyReviewItemKind.Note => "Note",
                    _ => "Review question"
                };
                promptBox.Document = NotebookMarkdown.Render(current.Prompt);
                promptBox.Visibility = Visibility.Visible;
                detail.Text = current.Kind == StudyReviewItemKind.Card
                    ? "Deck: " + current.Title + " · " + current.Detail
                    : current.Kind == StudyReviewItemKind.Note ? "Page: " + current.Title + " · " + current.Detail : current.Detail;
                detail.Visibility = Visibility.Visible;
                bool showAnswer = current.Kind == StudyReviewItemKind.Card && session.AnswerShown;
                answerHeading.Visibility = showAnswer ? Visibility.Visible : Visibility.Collapsed;
                answerBox.Visibility = showAnswer ? Visibility.Visible : Visibility.Collapsed;
                answerBox.Document = NotebookMarkdown.Render(showAnswer ? current.Answer : "");
            }
            WorkspacePicker.SetActionState(previousButton, current is not null && !session.Paused && session.Index > 0,
                "Show the previous item (Left arrow).",
                session.Paused ? "Resume review first." : current is null ? "No review items." : "This is the first item.");
            WorkspacePicker.SetActionState(nextButton, current is not null && !session.Paused && session.Index < session.Items.Length - 1,
                "Show the next item (Right arrow).",
                session.Paused ? "Resume review first." : current is null ? "No review items." : "This is the last item.");
            WorkspacePicker.SetActionState(revealButton, session.CanReveal,
                "Reveal the card answer (Space).",
                session.Paused ? "Resume review first." : current is null ? "No review items." :
                current.Kind != StudyReviewItemKind.Card ? "Only cards have answers to reveal." : "The answer is already shown.");
            pauseButton.Content = session.Paused ? "Resume review" : "Pause review";
            WorkspaceIcons.SetGlyph(pauseButton, session.Paused ? "Play" : "Pause");
            WorkspacePicker.SetActionState(pauseButton, current is not null,
                session.Paused ? "Resume the same item (P)." : "Hide content and pause navigation (P).",
                "No review items.");
        }
        void MovePrevious()
        {
            var updated = session.Previous();
            if (!ReferenceEquals(updated, session))
            {
                session = updated;
                Refresh();
                status.Text = $"Showing item {session.Index + 1} of {session.Items.Length}.";
            }
        }
        void MoveNext()
        {
            var updated = session.Next();
            if (!ReferenceEquals(updated, session))
            {
                session = updated;
                Refresh();
                status.Text = $"Showing item {session.Index + 1} of {session.Items.Length}.";
            }
        }
        void RevealAnswer()
        {
            var updated = session.Reveal();
            if (!ReferenceEquals(updated, session))
            {
                session = updated;
                Refresh();
                status.Text = "Answer shown.";
            }
        }
        void TogglePause()
        {
            var updated = session.TogglePause();
            if (ReferenceEquals(updated, session))
                return;
            session = updated;
            Refresh();
            status.Text = session.Paused ? "Review paused. Nothing is running." : "Review resumed at the same item.";
        }
        previousButton.Click += (_, _) => MovePrevious();
        nextButton.Click += (_, _) => MoveNext();
        revealButton.Click += (_, _) => RevealAnswer();
        pauseButton.Click += (_, _) => TogglePause();
        view.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                view.DialogResult = false;
                args.Handled = true;
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.None)
                return;
            if (args.Key == Key.Left)
            {
                MovePrevious();
                args.Handled = true;
            }
            else if (args.Key == Key.Right)
            {
                MoveNext();
                args.Handled = true;
            }
            else if (args.Key == Key.P)
            {
                TogglePause();
                args.Handled = true;
            }
            else if (args.Key == Key.Space && session.CanReveal)
            {
                RevealAnswer();
                args.Handled = true;
            }
        };
        view.Loaded += (_, _) =>
        {
            Refresh();
            promptBox.Focus();
            status.Text = "Study review opened. Use Left and Right to navigate, Space to reveal, P to pause and Escape to exit.";
        };
        WorkspaceDialog.Show(view, owner);
    }

    /// <summary>Compact accessible item-kind label for review progress.</summary>
    /// <param name="kind">Review item kind.</param>
    /// <returns>Short label.</returns>
    private static string KindLabel(StudyReviewItemKind kind) => kind switch
    {
        StudyReviewItemKind.Card => "Card",
        StudyReviewItemKind.Note => "Note",
        _ => "Question"
    };

    /// <summary>Entry point for command search and dashboards that opens the saved task deck review.</summary>
    private void ShowStudyReviewMode() => ShowStudyReview();
}
