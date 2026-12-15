using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>Initial section of the shared focus tools editor.</summary>
internal enum FocusToolsPage
{
    Progress,
    Checklist,
    ParkingLot,
    BreaksAndHistory,
    ResumeNote,
    Intention
}

/// <summary>
/// Edits a private draft of the retained task checkpoint without changing task configuration or exit rules.
/// </summary>
internal sealed class FocusProgressWindow : Window
{
    /// <summary>Last accepted checkpoint, or the original when cancelled.</summary>
    internal FocusProgress Result { get; private set; }
    /// <summary>Accepted session companion settings.</summary>
    internal FocusCompanion CompanionResult { get; private set; }

    /// <summary>Creates the optional progress and next-action editor.</summary>
    /// <param name="task">Visible task name.</param>
    /// <param name="current">Existing session checkpoint.</param>
    /// <param name="companion">Current checklist, notes and break preferences.</param>
    /// <param name="store">Local reusable checklist store.</param>
    /// <param name="page">Initially selected section.</param>
    internal FocusProgressWindow(string task, FocusProgress current, FocusCompanion companion, FocusLocalStore store, FocusToolsPage page = FocusToolsPage.Progress)
    {
        Result = current;
        CompanionResult = companion;
        Title = "Focus tools";
        Width = 920;
        Height = 660;
        MinWidth = 360;
        MinHeight = 340;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var tabs = new TabControl();
        System.Windows.Automation.AutomationProperties.SetName(tabs, "Focus tools sections");
        var panel = new StackPanel();
        root.Children.Add(WorkspaceDialog.Band(WorkspaceDialog.Heading("Focus tools", "Focus", task), Dock.Top));
        panel.Children.Add(WorkspaceDialog.Heading("Recorded goal & next action", "Tasks"));
        panel.Children.Add(new TextBlock { Text = "Optional checkpoint. Saved progress and checklist ticks carry over to your next session of this task. You can take breaks or leave regardless of progress.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 12) });
        TextBox Field(string label, string value)
        {
            var input = new TextBox { Text = value, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap), Padding = new Thickness(8, 6, 8, 6) };
            panel.Children.Add(new Label { Content = label, Target = input, Padding = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap) });
            panel.Children.Add(input);
            return input;
        }

        var unit = Field("Units (e.g. pages, lessons)", current.Unit);
        var target = Field("Target (0 = no numerical goal)", current.Target.ToString());
        var completed = Field("Completed", current.Completed.ToString());
        var countActions = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        var decrement = new Button { Content = "−1 completed", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        WorkspaceIcons.SetGlyph(decrement, "Minus");
        var increment = new Button { Content = "+1 completed", Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(increment, "Add");
        void Adjust(int change)
        {
            if (int.TryParse(completed.Text, out int value) && value is >= 0 and <= 1000000)
                completed.Text = FocusProgress.AdjustCount(value, change).ToString();
        }
        decrement.Click += (_, _) => Adjust(-1);
        increment.Click += (_, _) => Adjust(1);
        countActions.Children.Add(decrement);
        countActions.Children.Add(increment);
        var resetCount = new Button { Content = "Reset count", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(8, 0, 0, 0) };
        WorkspaceIcons.SetGlyph(resetCount, "Undo");
        resetCount.Click += (_, _) => completed.Text = "0";
        countActions.Children.Add(resetCount);
        panel.Children.Add(countActions);
        var bar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 8, Margin = new Thickness(0, 4, 0, 4) };
        WorkspaceDashboard.Accent(bar);
        var barLabel = new TextBlock { Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
        void UpdateGoalDisplay()
        {
            bool valid = int.TryParse(completed.Text, out int count) && count is >= 0 and <= 1000000;
            decrement.IsEnabled = valid && count > 0;
            increment.IsEnabled = valid && count < 1000000;
            bool validTarget = int.TryParse(target.Text, out int goal) && goal is >= 0 and <= 1000000;
            resetCount.IsEnabled = !valid || count > 0;
            if (!valid || !validTarget)
            {
                bar.Value = 0;
                barLabel.Text = "Target and completed must be whole numbers from 0 to 1,000,000.";
            }
            else if (goal > 0)
            {
                bar.Value = Math.Clamp(100.0 * count / goal, 0, 100);
                barLabel.Text = $"{count}/{goal} {unit.Text.Trim()} · {bar.Value:0}% · " +
                    (count >= goal ? "Goal reached" : $"{goal - count} remaining");
            }
            else
            {
                bar.Value = 0;
                barLabel.Text = "No measurable goal set.";
            }
        }
        target.TextChanged += (_, _) => UpdateGoalDisplay();
        completed.TextChanged += (_, _) => UpdateGoalDisplay();
        unit.TextChanged += (_, _) => UpdateGoalDisplay();
        panel.Children.Add(bar);
        panel.Children.Add(barLabel);
        UpdateGoalDisplay();
        var next = Field("Next action / if distracted, I will…", current.NextAction);
        var intervals = new[] { 0, 15, 25, 45, 60 };
        var reminders = new ComboBox { ItemsSource = intervals.Select(value => value == 0 ? "Off" : value + " minutes").ToArray(), SelectedIndex = Array.IndexOf(intervals, current.CheckInMinutes), Margin = new Thickness(0, 0, 0, 8) };
        panel.Children.Add(new Label { Content = "Gentle check-in reminder", Target = reminders });
        panel.Children.Add(reminders);
        tabs.Items.Add(WorkspaceDialog.Page("Progress", "Tasks", panel));
        var checklist = new StackPanel();
        checklist.Children.Add(WorkspaceDialog.Heading("Checklist steps", "Check"));
        checklist.Children.Add(new TextBlock { Text = "Steps, order and ticks are retained for this task when you save the checkpoint. Drag a grip above or below another step, or use the arrows.", TextWrapping = TextWrapping.Wrap });
        var steps = new StackPanel { Margin = new Thickness(0, 8, 0, 8) };
        checklist.Children.Add(steps);
        var orderingButtons = new Dictionary<DockPanel, (Button Up, Button Down)>();
        void UpdateOrdering()
        {
            for (int index = 0; index < steps.Children.Count; index++)
            {
                if (steps.Children[index] is not DockPanel row || !orderingButtons.TryGetValue(row, out var buttons))
                    continue;
                buttons.Up.IsEnabled = FocusCompanion.TryStepDestination(index, -1, steps.Children.Count, out _);
                buttons.Down.IsEnabled = FocusCompanion.TryStepDestination(index, 1, steps.Children.Count, out _);
            }
        }
        void AddStep(FocusStep step)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            var up = new Button { Content = "↑", Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(8, 0, 0, 0), ToolTip = "Move step up" };
            var down = new Button { Content = "↓", Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(4, 0, 0, 0), ToolTip = "Move step down" };
            var remove = new Button { Content = "Remove", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(8, 0, 0, 0) };
            WorkspaceIcons.SetGlyph(remove, "Close");
            var check = new CheckBox { Content = new TextBlock { Text = step.Text, TextWrapping = TextWrapping.Wrap }, IsChecked = step.Completed, VerticalAlignment = VerticalAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(up, "Move up: " + step.Text);
            System.Windows.Automation.AutomationProperties.SetName(down, "Move down: " + step.Text);
            System.Windows.Automation.AutomationProperties.SetName(remove, "Remove: " + step.Text);
            void Move(int direction)
            {
                int index = steps.Children.IndexOf(row);
                if (!FocusCompanion.TryStepDestination(index, direction, steps.Children.Count, out int destination))
                    return;
                // Move the existing row so its checked state is retained, even for identical step labels.
                steps.Children.RemoveAt(index);
                steps.Children.Insert(destination, row);
                UpdateOrdering();
                Button moved = direction < 0 ? up : down;
                if (moved.IsEnabled)
                    moved.Focus();
                else
                    check.Focus();
            }
            up.Click += (_, _) => Move(-1);
            down.Click += (_, _) => Move(1);
            remove.Click += (_, _) =>
            {
                steps.Children.Remove(row);
                orderingButtons.Remove(row);
                UpdateOrdering();
            };
            actions.Children.Add(up);
            actions.Children.Add(down);
            actions.Children.Add(remove);
            DockPanel.SetDock(actions, Dock.Right);
            row.Children.Add(actions);
            row.Children.Add(check);
            orderingButtons.Add(row, (up, down));
            steps.Children.Add(row);
            EditorRowDrag.Attach(steps, row, "Drag to reorder: " + step.Text, UpdateOrdering);
            UpdateOrdering();
        }
        FocusStep[] ReadSteps() => steps.Children.OfType<DockPanel>().Select(row => row.Children.OfType<CheckBox>().Single())
            .Select(check => new FocusStep(((TextBlock)check.Content).Text, check.IsChecked == true)).ToArray();
        foreach (var step in companion.Steps)
            AddStep(step);
        var entry = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 56, MaxLength = 12000 };
        var entryStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(entryStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        checklist.Children.Add(new Label { Content = "Add steps (one per line)", Target = entry });
        checklist.Children.Add(entry);
        var add = new Button { Content = "Add steps", Margin = new Thickness(0, 4, 0, 8) };
        WorkspaceIcons.SetGlyph(add, "Add");
        add.Click += (_, _) =>
        {
            string[] lines = entry.Text.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();
            if (lines.Length == 0) { entryStatus.Text = "Enter at least one nonempty step."; entry.Focus(); return; }
            int remaining = Math.Max(0, 200 - steps.Children.Count);
            if (lines.Length > remaining)
            {
                entryStatus.Text = $"Only {remaining} more steps fit in this checklist. No text was discarded; shorten the draft or remove existing steps.";
                entry.Focus();
                return;
            }
            foreach (var step in FocusCompanion.ParseSteps(entry.Text)) AddStep(step);
            entry.Clear();
            entryStatus.Text = $"Added {lines.Length} step(s) to the draft.";
        };
        checklist.Children.Add(add);
        checklist.Children.Add(entryStatus);
        var reset = new Button { Content = "Reset all ticks", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 0, 4) };
        WorkspaceIcons.SetGlyph(reset, "Undo");
        reset.Click += (_, _) =>
        {
            foreach (var row in steps.Children.OfType<DockPanel>())
                row.Children.OfType<CheckBox>().Single().IsChecked = false;
        };
        checklist.Children.Add(reset);
        checklist.Children.Add(new TextBlock { Text = "Reset clears the draft's ticks, not its steps. Save checkpoint to retain the reset; Cancel discards it.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        checklist.Children.Add(WorkspaceDialog.Heading("Reusable checklist template", "List"));
        checklist.Children.Add(new TextBlock { Text = "Templates store step descriptions only. Load one to replace the draft with an unchecked copy, then save the checkpoint.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) });
        var templateStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var loadTemplate = new Button { Content = "Load reusable template…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 0, 4) };
        WorkspaceIcons.SetGlyph(loadTemplate, "Refresh");
        loadTemplate.Click += (_, _) =>
        {
            try
            {
                var saved = store.LoadTemplate(task);
                if (saved.Length == 0)
                {
                    templateStatus.Text = "No nonempty reusable template is saved for this task.";
                    return;
                }
                if (!FocusDialog.Confirm(this, "Replace the draft checklist with the saved template, with every step unchecked? Save checkpoint to retain this replacement.", "Load checklist template"))
                    return;
                steps.Children.Clear();
                orderingButtons.Clear();
                foreach (var step in saved)
                    AddStep(step);
                templateStatus.Text = "Template loaded into the draft. Save checkpoint to retain it.";
            }
            catch (Exception exception) { templateStatus.Text = "Could not load template: " + exception.Message; }
        };
        checklist.Children.Add(loadTemplate);
        var template = new Button { Content = "Save reusable checklist for this task", Margin = new Thickness(0, 4, 0, 8) };
        WorkspaceIcons.SetGlyph(template, "Save");
        template.Click += (_, _) =>
        {
            if (!FocusDialog.Confirm(this, "Replace the reusable template with these step descriptions? This does not change the retained checklist. An empty list clears the template.", "Save checklist template"))
                return;
            try { store.SaveTemplate(task, ReadSteps()); templateStatus.Text = "Template saved; completion marks are not stored."; }
            catch (Exception exception) { templateStatus.Text = "Could not save template: " + exception.Message; }
        };
        checklist.Children.Add(template);
        checklist.Children.Add(templateStatus);
        tabs.Items.Add(WorkspaceDialog.Page("Checklist", "Check", checklist));

        var parking = new StackPanel();
        parking.Children.Add(WorkspaceDialog.Heading("Parked thoughts", "Note"));
        parking.Children.Add(new TextBlock { Text = "Park unrelated ideas and distractions here instead of switching tasks. This is separate from your work notebook. Clearing, copying or exporting this parking lot does not affect notebook content. Saved thoughts stay local to this task.", TextWrapping = TextWrapping.Wrap });
        var notes = new TextBox { Text = companion.Parked, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 160, MaxHeight = 300, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 8, 0, 8) };
        parking.Children.Add(notes);
        var clearNotes = new Button { Content = "Clear parking lot…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
        WorkspaceIcons.SetGlyph(clearNotes, "Close");
        clearNotes.Click += (_, _) =>
        {
            if (FocusDialog.Confirm(this, "Clear the parking lot draft? Save checkpoint to retain the empty parking lot, or Cancel to keep the existing notes.", "Clear parking lot"))
                notes.Clear();
        };
        parking.Children.Add(clearNotes);
        var noteStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var copy = new Button { Content = "Copy parked thoughts", Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
        WorkspaceIcons.SetGlyph(copy, "Copy");
        copy.Click += (_, _) =>
        {
            try { if (notes.Text.Length > 0) { Clipboard.SetText(notes.Text); noteStatus.Text = "Copied."; } }
            catch (Exception exception) { noteStatus.Text = exception.Message; }
        };
        parking.Children.Add(copy);
        var export = new Button { Content = "Export thoughts to text file…", Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
        WorkspaceIcons.SetGlyph(export, "External");
        export.Click += (_, _) =>
        {
            var file = new Microsoft.Win32.SaveFileDialog { Filter = "Text files (*.txt)|*.txt", FileName = "Parked thoughts.txt", OverwritePrompt = true };
            if (file.ShowDialog(this) != true)
                return;
            try { System.IO.File.WriteAllText(file.FileName, notes.Text); noteStatus.Text = "Thoughts exported."; }
            catch (Exception exception) { noteStatus.Text = exception.Message; }
        };
        parking.Children.Add(export);
        parking.Children.Add(noteStatus);
        tabs.Items.Add(WorkspaceDialog.Page("Parking lot", "Note", parking));

        var options = new StackPanel();
        options.Children.Add(WorkspaceDialog.Heading("Break preferences", "Break"));
        options.Children.Add(new TextBlock { Text = "Breaks are suggestions. Start or resume one from the footer whenever you want, with no mandatory wait.", TextWrapping = TextWrapping.Wrap });
        int[] workIntervals = { 0, 25, 45, 60 };
        int[] breakIntervals = { 5, 10, 15 };
        var work = new ComboBox { ItemsSource = workIntervals.Select(value => value == 0 ? "Off" : value + " minutes").ToArray(), SelectedIndex = Array.IndexOf(workIntervals, companion.WorkMinutes) };
        var length = new ComboBox { ItemsSource = breakIntervals.Select(value => value + " minutes").ToArray(), SelectedIndex = Array.IndexOf(breakIntervals, companion.BreakMinutes) };
        options.Children.Add(new Label { Content = "Suggest a break after", Target = work });
        options.Children.Add(work);
        options.Children.Add(new Label { Content = "Suggested break duration", Target = length });
        options.Children.Add(length);
        options.Children.Add(WorkspaceDialog.Heading("Local history & reusable defaults", "History"));
        var history = new CheckBox { Content = new TextBlock { Text = "Record this session locally (autosave)", TextWrapping = TextWrapping.Wrap }, IsChecked = companion.RecordHistory, Margin = new Thickness(0, 16, 0, 8) };
        options.Children.Add(history);
        options.Children.Add(new TextBlock { Text = "Save checkpoint applies this choice immediately. Records are updated every 30 seconds and when progress changes. Disabling recording removes the current checkpoint. No display names, notes, URLs or keyboard activity are stored in session history. Task checkpoints are stored separately. Use History in the footer to review your records.", TextWrapping = TextWrapping.Wrap });
        var presetStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        var savePreset = new Button { Content = "Save goal and reminder defaults for this task", Margin = new Thickness(0, 12, 0, 4) };
        WorkspaceIcons.SetGlyph(savePreset, "Save");
        savePreset.Click += (_, _) =>
        {
            if (!int.TryParse(target.Text, out int goal))
            {
                presetStatus.Text = "Enter a valid target in Progress.";
                return;
            }
            var preset = new FocusPreset(unit.Text.Trim(), goal,
                reminders.SelectedIndex >= 0 ? intervals[reminders.SelectedIndex] : 0,
                work.SelectedIndex >= 0 ? workIntervals[work.SelectedIndex] : 0,
                length.SelectedIndex >= 0 ? breakIntervals[length.SelectedIndex] : 5);
            try { store.SavePreset(task, preset); presetStatus.Text = "Defaults saved. Progress counts and history consent are not reused."; }
            catch (Exception exception) { presetStatus.Text = "Could not save defaults: " + exception.Message; }
        };
        options.Children.Add(savePreset);
        var clearPreset = new Button { Content = "Remove saved task defaults", Margin = new Thickness(0, 0, 0, 4) };
        WorkspaceIcons.SetGlyph(clearPreset, "Close");
        clearPreset.Click += (_, _) =>
        {
            try { store.DeletePreset(task); presetStatus.Text = "Defaults removed."; }
            catch (Exception exception) { presetStatus.Text = exception.Message; }
        };
        options.Children.Add(clearPreset);
        options.Children.Add(presetStatus);
        tabs.Items.Add(WorkspaceDialog.Page("Breaks & history", "Break", options));

        var handoffPanel = new StackPanel();
        handoffPanel.Children.Add(WorkspaceDialog.Heading("Resume note", "Note"));
        handoffPanel.Children.Add(new TextBlock { Text = "Save an explicit note for the next time you start this task. This is separate from private parked thoughts.", TextWrapping = TextWrapping.Wrap });
        var handoffText = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MaxLength = 4000, MinHeight = 90, Margin = new Thickness(0, 8, 0, 8) };
        var handoffStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        try { handoffText.Text = store.LoadHandoff(task)?.Text ?? ""; }
        catch (Exception exception) { handoffStatus.Text = exception.Message; }
        handoffPanel.Children.Add(handoffText);
        var useNext = new Button { Content = "Use current next action", Margin = new Thickness(0, 0, 0, 4) };
        WorkspaceIcons.SetGlyph(useNext, "Copy");
        useNext.Click += (_, _) => handoffText.Text = next.Text;
        handoffPanel.Children.Add(useNext);
        var saveHandoff = new Button { Content = "Save resume note locally", Margin = new Thickness(0, 0, 0, 4) };
        WorkspaceIcons.SetGlyph(saveHandoff, "Save");
        saveHandoff.Click += (_, _) =>
        {
            try { store.SaveHandoff(task, handoffText.Text); handoffStatus.Text = "Saved for the next session."; }
            catch (Exception exception) { handoffStatus.Text = exception.Message; }
        };
        handoffPanel.Children.Add(saveHandoff);
        var deleteHandoff = new Button { Content = "Delete saved resume note" };
        WorkspaceIcons.SetGlyph(deleteHandoff, "Close");
        deleteHandoff.Click += (_, _) =>
        {
            try { store.DeleteHandoff(task); handoffText.Clear(); handoffStatus.Text = "Resume note deleted."; }
            catch (Exception exception) { handoffStatus.Text = exception.Message; }
        };
        handoffPanel.Children.Add(deleteHandoff);
        handoffPanel.Children.Add(handoffStatus);
        tabs.Items.Add(WorkspaceDialog.Page("Resume note", "Note", handoffPanel));

        var intentionPanel = new StackPanel();
        intentionPanel.Children.Add(WorkspaceDialog.Heading("Intention & stopping point", "Focus"));
        intentionPanel.Children.Add(new TextBlock { Text = "Both are optional. Your intention belongs to this session; your definition of done is retained with the task. Neither is required to leave.", TextWrapping = TextWrapping.Wrap });
        var intention = new TextBox { Text = companion.Intention, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MaxLength = 4000, MinHeight = 72, MaxHeight = 160, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 4, 0, 12) };
        intentionPanel.Children.Add(new Label { Content = "Why am I choosing this task now?", Target = intention });
        intentionPanel.Children.Add(intention);
        var definition = new TextBox { Text = companion.DefinitionOfDone, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MaxLength = 4000, MinHeight = 100, MaxHeight = 200, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 4, 0, 12) };
        intentionPanel.Children.Add(new Label { Content = "What would be a satisfactory stopping point?", Target = definition });
        intentionPanel.Children.Add(definition);
        intentionPanel.Children.Add(new TextBlock { Text = "Example: Finish the current draft and mark sources for review. Clear either field and save to remove it.", TextWrapping = TextWrapping.Wrap });
        tabs.Items.Add(WorkspaceDialog.Page("Intention & done", "Focus", intentionPanel));
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var save = new Button { Content = "Save checkpoint", IsDefault = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        WorkspaceIcons.SetGlyph(save, "Save");
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        save.Click += (_, _) =>
        {
            int interval = reminders.SelectedIndex >= 0 ? intervals[reminders.SelectedIndex] : 0;
            if (!FocusProgress.TryCreate(unit.Text, target.Text, completed.Text, next.Text, interval, out FocusProgress result))
            {
                tabs.SelectedIndex = 0;
                status.Text = "Enter whole numbers between 0 and 1,000,000 for target and completed.";
                if (!int.TryParse(target.Text, out int goal) || goal is < 0 or > 1000000) { target.Focus(); target.SelectAll(); }
                else { completed.Focus(); completed.SelectAll(); }
                return;
            }
            if (!string.IsNullOrWhiteSpace(entry.Text))
            {
                tabs.SelectedIndex = 1;
                status.Text = "The checklist contains unadded text. Add the steps or clear the entry before saving the checkpoint.";
                entry.Focus();
                return;
            }
            Result = result;
            CompanionResult = new FocusCompanion(ReadSteps(), notes.Text,
                work.SelectedIndex >= 0 ? workIntervals[work.SelectedIndex] : 0,
                length.SelectedIndex >= 0 ? breakIntervals[length.SelectedIndex] : 5, history.IsChecked == true)
            {
                Intention = intention.Text.Trim(),
                DefinitionOfDone = definition.Text.Trim(),
                Notebook = companion.Notebook,
                NotebookPages = companion.NotebookPages
            };
            DialogResult = true;
        };
        actions.Children.Add(save);
        actions.Children.Add(cancel);
        var footer = new StackPanel();
        footer.Children.Add(status);
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(tabs);
        Content = root;
        tabs.SelectedIndex = (int)page;
    }

}
