using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Opens the local dated planning board with explicit draft Save and Cancel.</summary>
    private void ShowWeeklyPlanningBoard()
    {
        if (closing)
            return;
        WeeklyAssignment[] original;
        try
        {
            original = focusStore.LoadWeeklyPlanning();
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load weekly planning board", error.Message);
            return;
        }
        var draft = original.ToList();
        string[] taskNames = tasks.Select(task => task.TaskName).Distinct(StringComparer.Ordinal).ToArray();
        var dialog = WriterDialog("Weekly planning board",
            "Plan dated assignments with priorities and an explicit order. The board is local and shared across tasks. Save writes only this board; Cancel discards draft changes. Nothing is launched, timed, switched or assigned automatically.",
            out var panel, 760);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(summary, "Weekly planning board summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        var list = new ListBox
        {
            MinHeight = 130, MaxHeight = 240, DisplayMemberPath = nameof(WeeklyAssignment.Label),
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(list, "Planned assignments");
        AutomationProperties.SetHelpText(list, "Select an assignment to edit or reorder it. Alt+Up and Alt+Down move the selected assignment in the draft without saving.");
        panel.Children.Add(list);

        var titleBox = new TextBox { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(titleBox, "Assignment title");
        AutomationProperties.SetHelpText(titleBox, "Required title for the assignment. Editing never changes any task or session.");
        panel.Children.Add(new Label { Content = "Assignment title", Target = titleBox });
        panel.Children.Add(titleBox);
        var taskBox = new ComboBox
        {
            ItemsSource = taskNames, IsEditable = true, Text = "", Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(taskBox, "Optional linked task");
        AutomationProperties.SetHelpText(taskBox, "Optional exact configured task name. Leaving this blank creates a general assignment. Selecting a task here never switches or launches it.");
        panel.Children.Add(new Label { Content = "Linked task · optional exact configured name", Target = taskBox });
        panel.Children.Add(taskBox);
        bool invalidDate = false;
        var dateBox = new DatePicker { SelectedDate = DateTime.Today, Margin = new Thickness(0, 0, 0, 4) };
        dateBox.DateValidationError += (_, args) => { args.ThrowException = false; invalidDate = true; };
        dateBox.SelectedDateChanged += (_, _) => { invalidDate = false; };
        AutomationProperties.SetName(dateBox, "Assignment date");
        AutomationProperties.SetHelpText(dateBox, "Required calendar date chosen by you. No time allocation occurs.");
        panel.Children.Add(new Label { Content = "Assignment date", Target = dateBox });
        panel.Children.Add(dateBox);
        var dateActions = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        panel.Children.Add(dateActions);
        WorkspacePicker.Action(dateActions, "Today", "Calendar", () => dateBox.SelectedDate = DateTime.Today);
        WorkspacePicker.Action(dateActions, "Tomorrow", "Calendar", () => dateBox.SelectedDate = DateTime.Today.AddDays(1));
        var priority = new ComboBox
        {
            ItemsSource = WeeklyPlanning.Priorities, SelectedIndex = 1, Margin = new Thickness(0, 0, 0, 8),
            HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 130
        };
        AutomationProperties.SetName(priority, "Assignment priority");
        AutomationProperties.SetHelpText(priority, "Choose Low, Normal or High priority. Priority is a user-entered label only.");
        panel.Children.Add(new Label { Content = "Priority", Target = priority });
        panel.Children.Add(priority);
        var edits = new WrapPanel();
        panel.Children.Add(edits);
        var add = WorkspacePicker.ActionButton(edits, "Add assignment", "Add");
        var update = WorkspacePicker.ActionButton(edits, "Update selected", "Edit");
        var up = WorkspacePicker.ActionButton(edits, "Move up", "Back");
        var down = WorkspacePicker.ActionButton(edits, "Move down", "Forward");
        var remove = WorkspacePicker.ActionButton(edits, "Remove selected", "Close");
        AutomationProperties.SetHelpText(add, "Add a new assignment to the draft only. Choose Save board to keep it.");
        AutomationProperties.SetHelpText(update, "Apply edited fields to the selected assignment in the draft only.");
        AutomationProperties.SetHelpText(up, "Move the selected assignment one place earlier in the draft order. Alt+Up also works from the list.");
        AutomationProperties.SetHelpText(down, "Move the selected assignment one place later in the draft order. Alt+Down also works from the list.");
        AutomationProperties.SetHelpText(remove, "Remove the selected assignment from the draft only. Cancel restores the saved board.");
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) };
        AutomationProperties.SetName(status, "Weekly planning board feedback");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Save board", "Save");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        Action updateActions = () => { };
        void Refresh(int selectIndex)
        {
            list.ItemsSource = draft.ToArray();
            list.SelectedIndex = selectIndex >= 0 && selectIndex < draft.Count ? selectIndex : -1;
            summary.Text = WeeklyPlanning.Summary(draft);
            updateActions();
        }
        void AddOrUpdate(bool create)
        {
            int index = list.SelectedIndex;
            if (!create && index < 0)
            {
                status.Text = "Select an assignment to update first.";
                return;
            }
            DateOnly? chosenDate = !invalidDate && dateBox.SelectedDate is DateTime selectedDate
                ? DateOnly.FromDateTime(selectedDate) : null;
            string priorityText = priority.SelectedItem as string ?? "";
            string error = "";
            WeeklyAssignment? candidate = create
                ? WeeklyPlanning.Create(Guid.NewGuid(), titleBox.Text, taskBox.Text, chosenDate, priorityText, out error)
                : WeeklyPlanning.Edit(draft[index], titleBox.Text, taskBox.Text, chosenDate, priorityText, out error);
            if (candidate is null)
            {
                status.Text = error;
                return;
            }
            if (create)
            {
                draft.Add(candidate);
                Refresh(draft.Count - 1);
                status.Text = "Added an assignment to the draft. Choose Save board to keep it.";
            }
            else
            {
                draft[index] = candidate;
                Refresh(index);
                status.Text = "Updated the assignment in the draft. Choose Save board to keep it.";
            }
        }
        void Move(int direction)
        {
            if (list.SelectedItem is not WeeklyAssignment selected)
            {
                status.Text = "Select an assignment to reorder first.";
                return;
            }
            int index = draft.FindIndex(item => item.Id == selected.Id);
            if (!WeeklyPlanning.Move(draft.ToArray(), index, direction, out var moved))
            {
                status.Text = direction < 0 ? "The selected assignment is already first." : "The selected assignment is already last.";
                return;
            }
            draft = moved.ToList();
            int destination = draft.FindIndex(item => item.Id == selected.Id);
            Refresh(destination);
            status.Text = "Moved the assignment in the draft. Choose Save board to keep the order.";
        }
        updateActions = () =>
        {
            int index = list.SelectedIndex;
            bool hasSelection = list.SelectedItem is WeeklyAssignment;
            WorkspacePicker.SetActionState(add, true, "Add a new assignment to the draft only. Choose Save board to keep it.", "");
            WorkspacePicker.SetActionState(update, hasSelection, "Apply edited fields to the selected assignment in the draft only.", "Select an assignment first.");
            WorkspacePicker.SetActionState(up, hasSelection && index > 0, "Move the selected assignment one place earlier in the draft order.", hasSelection ? "The selected assignment is already first." : "Select an assignment first.");
            WorkspacePicker.SetActionState(down, hasSelection && index >= 0 && index < draft.Count - 1, "Move the selected assignment one place later in the draft order.", hasSelection ? "The selected assignment is already last." : "Select an assignment first.");
            WorkspacePicker.SetActionState(remove, hasSelection, "Remove the selected assignment from the draft only.", "Select an assignment first.");
            bool changed = !WeeklyPlanning.SameBoard(original, draft.ToArray());
            WorkspacePicker.SetActionState(save, changed, "Save the planning board with validation, backup and stale-change checks.", "No unsaved planning changes.");
        };
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is WeeklyAssignment selected)
            {
                titleBox.Text = selected.Title;
                taskBox.Text = selected.TaskName;
                dateBox.SelectedDate = selected.Date.ToDateTime(TimeOnly.MinValue);
                invalidDate = false;
                priority.SelectedItem = selected.Priority;
            }
            updateActions();
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.Alt && args.Key is Key.Up or Key.Down)
            {
                Move(args.Key == Key.Up ? -1 : 1);
                args.Handled = true;
            }
        };
        add.Click += (_, _) => AddOrUpdate(true);
        update.Click += (_, _) => AddOrUpdate(false);
        up.Click += (_, _) => Move(-1);
        down.Click += (_, _) => Move(1);
        remove.Click += (_, _) =>
        {
            if (list.SelectedItem is not WeeklyAssignment selected)
            {
                status.Text = "Select an assignment to remove first.";
                return;
            }
            int index = draft.FindIndex(item => item.Id == selected.Id);
            if (index < 0)
                return;
            draft.RemoveAt(index);
            Refresh(Math.Min(index, draft.Count - 1));
            status.Text = "Removed the assignment from the draft. Cancel restores the saved board.";
        };
        save.Click += (_, _) =>
        {
            try
            {
                var updated = draft.ToArray();
                if (!WeeklyPlanning.ValidBoard(updated))
                {
                    status.Text = "One or more assignments are invalid. Correct them before saving.";
                    return;
                }
                focusStore.SaveWeeklyPlanning(original, updated);
                dialog.DialogResult = true;
            }
            catch (Exception error)
            {
                status.Text = "Could not save the weekly planning board: " + error.Message;
            }
        };
        Refresh(-1);
        dialog.Loaded += (_, _) => titleBox.Focus();
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Shows a read-only comparison of an entered task estimate and existing opted-in session elapsed time.</summary>
    private void ShowEstimateReview()
    {
        if (closing || activeTask is null)
            return;
        string taskName = activeTask.TaskName;
        EstimateReviewResult review;
        try
        {
            var history = focusStore.ReadAll();
            review = EstimateReview.Summarize(taskName, studyPlan.EstimatedRemainingMinutes, history.Records, history.Skipped);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not read local session history", error.Message);
            return;
        }
        var dialog = WriterDialog("Estimate versus elapsed review",
            "Compare the task's entered remaining-time estimate with recorded non-break elapsed time from local session history you already chose to record. Elapsed time is not a measurement of work or attention. This view starts no tracking, writes no file, changes no task or session and applies no score.",
            out var panel, 680);
        var headline = new TextBlock { Text = review.Summary, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(headline, "Estimate review summary");
        AutomationProperties.SetLiveSetting(headline, AutomationLiveSetting.Polite);
        panel.Children.Add(headline);
        var details = new TextBox
        {
            Text = review.Details, IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 190, MaxHeight = 320, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(6),
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(details, "Estimate versus recorded elapsed details");
        AutomationProperties.SetHelpText(details, "Read-only comparison of your entered remaining-time estimate and recorded non-break elapsed time from opted-in local sessions. No score or work measurement is calculated.");
        panel.Children.Add(details);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(status, "Estimate review feedback");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Copy review", "Copy", () =>
            WorkspacePicker.CopyText(details.Text, message => status.Text = message, "estimate review"));
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Loaded += (_, _) => details.Focus();
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Builds a copyable Markdown end-of-day review from explicitly selected local tasks.</summary>
    private void ShowEndOfDayReview()
    {
        if (closing)
            return;
        string[] configured = tasks.Select(task => task.TaskName).Distinct(StringComparer.Ordinal).ToArray();
        if (configured.Length == 0)
        {
            WorkspaceDialog.ShowReport(this, "End-of-day review", "No configured tasks are available to review.");
            return;
        }
        FocusTask? capturedActive = activeTask;
        FocusProgress capturedProgress = progress;
        FocusStep[] capturedSteps = companion.Steps;
        StudyPlan capturedPlan = studyPlan;
        var loaded = new Dictionary<string, EndOfDayEntry>(StringComparer.Ordinal);
        EndOfDayEntry LoadEntry(string entryName)
        {
            if (loaded.TryGetValue(entryName, out var cached))
                return cached;
            bool active = capturedActive is not null && string.Equals(capturedActive.TaskName, entryName, StringComparison.Ordinal);
            EndOfDayEntry entry;
            try
            {
                if (active)
                    entry = new EndOfDayEntry(entryName, capturedProgress, capturedSteps, capturedPlan, true, "");
                else
                {
                    var overview = focusStore.LoadTaskOverview(entryName);
                    var plan = focusStore.LoadStudyPlan(entryName);
                    entry = new EndOfDayEntry(entryName, overview.Progress, overview.Steps, plan, false, "");
                }
            }
            catch (Exception error)
            {
                entry = new EndOfDayEntry(entryName, null, null, null, active, "Could not read saved local data: " + error.Message);
            }
            loaded[entryName] = entry;
            return entry;
        }
        var dialog = WriterDialog("End-of-day review",
            "Choose local configured tasks for a copyable Markdown review of accepted progress, additional objectives, deadlines, next actions and checklists. It uses only saved task checkpoints, plans and the active session's accepted values. It applies no grade, tracking or timer and writes no file. Copy Markdown uses only the clipboard.",
            out var panel, 760);
        panel.Children.Add(new TextBlock { Text = "Select tasks to include", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var checkPanel = new StackPanel();
        var checks = new List<(string Name, CheckBox Box)>();
        foreach (string name in configured)
        {
            bool isActive = capturedActive is not null && string.Equals(capturedActive.TaskName, name, StringComparison.Ordinal);
            var box = new CheckBox
            {
                Content = name + (isActive ? " · active session" : ""),
                IsChecked = isActive || (capturedActive is null && checks.Count == 0),
                Margin = new Thickness(0, 0, 0, 4)
            };
            AutomationProperties.SetName(box, "Include task in end-of-day review: " + name);
            AutomationProperties.SetHelpText(box, "Include this task's local checkpoint and saved plan in the preview. Selecting a task never switches or starts it.");
            checkPanel.Children.Add(box);
            checks.Add((name, box));
        }
        panel.Children.Add(new ScrollViewer
        {
            Content = checkPanel, MaxHeight = 160, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 4)
        });
        var selectionActions = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        panel.Children.Add(selectionActions);
        bool updatingSelection = false;
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(summary, "End-of-day review selection summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        panel.Children.Add(new TextBlock { Text = "Markdown preview", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var previewBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 180, MaxHeight = 320, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(6),
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(previewBox, "End-of-day review Markdown preview");
        AutomationProperties.SetHelpText(previewBox, "Copyable Markdown using only selected local task progress, deadlines, next actions and checklists. Nothing is saved or graded.");
        panel.Children.Add(previewBox);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(status, "End-of-day review feedback");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        var copy = WorkspacePicker.ActionButton(actions, "Copy Markdown", "Copy");
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void RefreshPreview()
        {
            var selectedNames = checks.Where(checkItem => checkItem.Box.IsChecked == true).Select(checkItem => checkItem.Name).ToArray();
            if (selectedNames.Length == 0)
            {
                previewBox.Text = "Select at least one task to build the end-of-day review.";
                summary.Text = "No tasks selected. Select one or more local tasks to preview the review.";
                WorkspacePicker.SetActionState(copy, false, "Copy the current Markdown review to the clipboard.", "Select at least one task first.");
                return;
            }
            string markdown = EndOfDayReview.Build(DateOnly.FromDateTime(DateTime.Now), selectedNames.Select(LoadEntry).ToArray());
            previewBox.Text = markdown;
            summary.Text = $"{selectedNames.Length} task{(selectedNames.Length == 1 ? "" : "s")} selected · local checkpoints and saved plans only · {markdown.Length:N0} characters";
            WorkspacePicker.SetActionState(copy, true, "Copy the current Markdown review to the clipboard. Nothing else is saved.", "");
        }
        void SetAll(bool selected)
        {
            updatingSelection = true;
            try
            {
                foreach (var entryCheck in checks)
                    entryCheck.Box.IsChecked = selected;
            }
            finally { updatingSelection = false; }
            RefreshPreview();
        }
        WorkspacePicker.Action(selectionActions, "Select all", "Check", () => SetAll(true));
        WorkspacePicker.Action(selectionActions, "Clear selection", "Close", () => SetAll(false));
        foreach (var item in checks)
        {
            item.Box.Checked += (_, _) => { if (!updatingSelection) RefreshPreview(); };
            item.Box.Unchecked += (_, _) => { if (!updatingSelection) RefreshPreview(); };
        }
        copy.Click += (_, _) => WorkspacePicker.CopyText(previewBox.Text, message => status.Text = message, "end-of-day review");
        RefreshPreview();
        dialog.Loaded += (_, _) => checks[0].Box.Focus();
        WorkspaceDialog.Show(dialog, this);
    }
}
