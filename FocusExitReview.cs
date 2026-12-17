using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>Displays a task checkpoint before ordinary typed exit verification.</summary>
/// <remarks>The review does not require completion, a reason, a saved note or a minimum waiting time.</remarks>
internal sealed class FocusExitReview : UserControl
{
    /// <summary>Creates an exit review with optional handoff saving.</summary>
    /// <param name="task">Current task name.</param>
    /// <param name="progress">Self-reported goal and next action.</param>
    /// <param name="companion">Current checklist and parking lot.</param>
    /// <param name="studyPlan">Entered deadline and independent recorded objectives.</param>
    /// <param name="elapsed">Elapsed session time.</param>
    /// <param name="breakTime">Voluntarily recorded break time.</param>
    /// <param name="store">Local resume-note store.</param>
    /// <param name="continueExit">Opens the skippable cabinet before the certainty checks.</param>
    /// <param name="returnToTask">Cancels exit.</param>
    /// <param name="emergency">Opens the independent emergency prompt.</param>
    /// <param name="onBreak">Whether a voluntary break is active.</param>
    /// <param name="trySprint">Optional two-minute sprint alternative.</param>
    /// <param name="takeBreak">Start or retain a break and cancel exit.</param>
    /// <param name="resumePausedSprint">Explicitly resume an existing paused timer when available.</param>
    internal FocusExitReview(string task, FocusProgress progress, FocusCompanion companion, StudyPlan studyPlan, TimeSpan elapsed,
        TimeSpan breakTime, FocusLocalStore store, Action continueExit, Action returnToTask, Action emergency,
        bool onBreak, Action? trySprint, Action? takeBreak, Action? resumePausedSprint)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = task, FontSize = 18, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12) });

        string summary = $"Elapsed: {FocusHistoryTotals.FormatDuration(elapsed)} · Breaks: {FocusHistoryTotals.FormatDuration(breakTime)}";
        if (progress.Target > 0)
            summary += $"\nRecorded progress: {progress.Completed}/{progress.Target} {progress.Unit}";
        if (companion.Steps.Length > 0)
            summary += $"\nChecklist: {companion.CompletedSteps}/{companion.Steps.Length} completed";
        if (studyPlan.Due is not null)
            summary += "\nEntered deadline: " + studyPlan.Deadline + (studyPlan.Overdue(DateTime.Now) ? " · past due" : "");
        if (studyPlan.Objectives.Length > 0)
            summary += "\nAdditional objectives: " + studyPlan.Summary;
        panel.Children.Add(new TextBlock { Text = summary, TextWrapping = TextWrapping.Wrap });
        if (studyPlan.Objectives.Length > 0)
            panel.Children.Add(new Expander { Header = "Review additional objectives", Content = new TextBlock
                { Text = string.Join(Environment.NewLine, studyPlan.Objectives.Select(item => item.Summary)), TextWrapping = TextWrapping.Wrap } });
        var summaryStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(summaryStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var summaryActions = new WrapPanel();
        WorkspacePicker.Action(summaryActions, "Copy checkpoint summary", "Copy", () => WorkspacePicker.CopyText(task + Environment.NewLine + summary, message => summaryStatus.Text = message));
        WorkspacePicker.Action(summaryActions, "Copy summary as Markdown", "Copy", () =>
            WorkspacePicker.CopyText(FocusDashboardTools.CheckpointMarkdown(task, summary,
                string.IsNullOrWhiteSpace(progress.NextAction) ? null : progress.NextAction), message => summaryStatus.Text = message));
        panel.Children.Add(summaryActions);
        panel.Children.Add(summaryStatus);

        var remaining = companion.Steps.Where(step => !step.Completed).Select(step => step.Text).Take(4).ToArray();
        if (remaining.Length > 0)
        {
            panel.Children.Add(new TextBlock { Text = "Remaining steps", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 4) });
            foreach (string step in remaining)
                panel.Children.Add(new TextBlock { Text = "• " + step, TextWrapping = TextWrapping.Wrap });
            int more = companion.Steps.Length - companion.CompletedSteps - remaining.Length;
            if (more > 0)
                panel.Children.Add(new Expander { Header = $"Show {more:N0} more remaining steps",
                    Content = new TextBlock { Text = string.Join(Environment.NewLine, companion.Steps.Where(step => !step.Completed).Skip(remaining.Length).Select(step => "• " + step.Text)), TextWrapping = TextWrapping.Wrap } });
        }

        var plan = new List<string>();
        if (!string.IsNullOrWhiteSpace(companion.Intention))
            plan.Add("Your intention: " + companion.Intention);
        if (!string.IsNullOrWhiteSpace(companion.DefinitionOfDone))
            plan.Add("Your definition of done: " + companion.DefinitionOfDone);
        if (plan.Count > 0)
            panel.Children.Add(new Expander { Header = "Your intention & stopping point (optional)", IsExpanded = true,
                Content = new TextBlock { Text = string.Join("\n\n", plan), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) },
                Margin = new Thickness(0, 8, 0, 4) });
        string objective = string.IsNullOrWhiteSpace(progress.NextAction) ? remaining.FirstOrDefault() ?? "" : progress.NextAction;
        if (!string.IsNullOrWhiteSpace(objective))
        {
            panel.Children.Add(new TextBlock { Text = "Next action", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 4) });
            panel.Children.Add(new TextBlock { Text = objective, TextWrapping = TextWrapping.Wrap });
        }
        panel.Children.Add(new TextBlock
        {
            Text = FocusExitPrompts.Reflection(progress, companion, onBreak),
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 8)
        });
        var alternatives = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        if (trySprint is not null)
        {
            var micro = new Button { Content = onBreak ? "Resume for 2 minutes" : "Try 2 more minutes", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
            WorkspaceIcons.SetGlyph(micro, "Play");
            micro.Click += (_, _) => trySprint();
            alternatives.Children.Add(micro);
        }
        if (resumePausedSprint is not null)
            WorkspacePicker.Action(alternatives, "Resume paused sprint", "Play", resumePausedSprint);
        if (takeBreak is not null)
        {
            var rest = new Button { Content = onBreak ? "Keep taking your break" : "Take a break instead", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
            WorkspaceIcons.SetGlyph(rest, "Break");
            rest.Click += (_, _) => takeBreak();
            alternatives.Children.Add(rest);
        }
        panel.Children.Add(alternatives);
        panel.Children.Add(new TextBlock { Text = "No progress, timer or saved note is required. You can skip the next puzzle. The typed statement comes last.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        var noteBody = new StackPanel();
        var note = new TextBox
        {
            Text = string.IsNullOrWhiteSpace(progress.NextAction) ? remaining.FirstOrDefault() ?? "" : progress.NextAction,
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 100, MaxHeight = 260, UndoLimit = -1, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap)
        };
        note.SetValue(System.Windows.Automation.AutomationProperties.HelpTextProperty, "Optional note shown in this exit review. Ctrl+Enter saves a nonempty note locally; clearing the draft never deletes a saved note.");
        noteBody.Children.Add(new Label { Content = "Optional next step for a future session", Target = note });
        noteBody.Children.Add(note);
        string suggestedNote = note.Text;
        var noteCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        var noteState = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(noteState, System.Windows.Automation.AutomationLiveSetting.Polite);
        noteBody.Children.Add(noteCount);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        var save = new Button { Content = "Save resume note", HorizontalAlignment = HorizontalAlignment.Left, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(save, "Save");
        string savedBaseline = "";
        try { savedBaseline = store.LoadHandoff(task)?.Text ?? ""; }
        catch { savedBaseline = ""; }
        var noteActions = new WrapPanel();
        Button? clearDraft = null;
        void UpdateNoteState()
        {
            var counts = FocusDashboardTools.DraftCounts(note.Text);
            noteCount.Text = $"{counts.Words:N0} word(s) · {counts.Characters:N0} character(s) · {counts.Lines:N0} line(s)";
            bool changed = !string.Equals(note.Text.Trim(), savedBaseline.Trim(), StringComparison.Ordinal);
            noteState.Text = note.Text.Length == 0 ? "Resume note draft is empty." : changed
                ? "Unsaved resume note draft. Save resume note locally to keep it for the next session."
                : "Resume note draft matches the saved local note.";
            save.IsEnabled = !string.IsNullOrWhiteSpace(note.Text) && changed;
            if (clearDraft is not null) clearDraft.IsEnabled = note.Text.Length > 0;
        }
        void SaveNote()
        {
            if (string.IsNullOrWhiteSpace(note.Text)) { status.Text = "Enter a nonempty resume note before saving."; return; }
            try
            {
                store.SaveHandoff(task, note.Text);
                savedBaseline = note.Text.Trim();
                status.Text = "Resume note saved locally.";
                UpdateNoteState();
            }
            catch (Exception exception) { status.Text = "Could not save note: " + exception.Message; }
        }
        save.Click += (_, _) => SaveNote();
        noteActions.Children.Add(save);
        WorkspacePicker.Action(noteActions, "Restore suggested note", "Undo", () => { note.Text = suggestedNote; note.Focus(); });
        clearDraft = WorkspacePicker.Action(noteActions, "Clear draft note", "Delete", () => { note.Clear(); note.Focus(); });
        WorkspacePicker.Action(noteActions, "Copy draft note", "Copy", () => WorkspacePicker.CopyText(note.Text, message => status.Text = message));
        noteBody.Children.Add(noteActions);
        noteBody.Children.Add(noteState);
        note.TextChanged += (_, _) => UpdateNoteState();
        note.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.Enter && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            {
                args.Handled = true;
                SaveNote();
            }
        };
        UpdateNoteState();
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        if (!string.IsNullOrWhiteSpace(companion.Parked))
        {
            var copy = new Button { Content = "Copy parked thoughts", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
            WorkspaceIcons.SetGlyph(copy, "Copy");
            copy.Click += (_, _) => WorkspacePicker.CopyText(companion.Parked, message => status.Text = message);
            noteBody.Children.Add(copy);
            noteBody.Children.Add(new TextBlock { Text = "Parked thoughts are retained locally for this task when saved. Clear them in Focus Tools if you no longer need them.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        }
        noteBody.Children.Add(status);

        panel.Children.Add(new Expander { Header = "Optional resume note & parked thoughts", Content = noteBody,
            Margin = new Thickness(0, 8, 0, 4) });

        var actions = WorkspaceDialog.Actions();
        var back = new Button { Content = onBreak ? "Return to break" : "Return to task", IsCancel = true, IsDefault = true, Margin = new Thickness(0, 0, 8, 4), Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(back, "Back");
        var next = new Button { Content = "Continue to optional puzzle", Margin = new Thickness(0, 0, 8, 4), Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(next, "Check");
        var urgent = new Button { Content = "Emergency exit…", Margin = new Thickness(0, 0, 0, 4), Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(urgent, "Exit");
        back.Click += (_, _) => returnToTask();
        next.Click += (_, _) => continueExit();
        urgent.Click += (_, _) => emergency();
        actions.Children.Add(back);
        actions.Children.Add(next);
        actions.Children.Add(urgent);
        Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("1 of 5 · Before you go", "Exit", "Reflect on unfinished responsibilities, or choose a stopping point."), panel, actions);
        WorkspacePicker.EnableActionArrows(this);
        Loaded += (_, _) => back.Focus();
    }
}
