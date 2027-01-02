using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Last accepted additional objectives and deadline for this session.</summary>
    private StudyPlan studyPlan = StudyPlan.Empty;

    /// <summary>Short text for the dashboard and footer, independent of the primary goal.</summary>
    private string PlanLabel
    {
        get
        {
            var parts = new List<string>();
            if (studyPlan.Due.HasValue)
                parts.Add((studyPlan.Overdue(DateTime.Now) ? "Past due " : "Due ") + studyPlan.Deadline);
            if (studyPlan.Objectives.Length > 0)
                parts.Add(studyPlan.Summary);
            if (studyPlan.HasEstimate)
                parts.Add("Estimate " + studyPlan.EstimateSummary);
            return string.Join(" · ", parts);
        }
    }

    /// <summary>Opens the current task's extra objectives from the footer.</summary>
    private void StudyPlan_Click(object sender, RoutedEventArgs e) => ShowStudyPlan(this);

    /// <summary>Edits a private task draft. Only saving the outer form persists changes.</summary>
    /// <param name="owner">Workspace or calendar that requested editing.</param>
    /// <param name="selected">Optional date explicitly chosen in the calendar.</param>
    private void ShowStudyPlan(Window owner, DateTime? selected = null)
    {
        if (activeTask is null || closing) return;
        string task = activeTask.TaskName;
        Guid sessionId = focusSessionId;
        StudyPlan original;
        try { original = focusStore.LoadStudyPlan(task); }
        catch (Exception error) { WorkspaceDialog.ShowReport(owner, "Could not load plan", error.Message); return; }
        var draft = original.Objectives.ToList();
        var dialog = new Window { Title = "Deadline and objectives", Width = 620, MinWidth = 340 };
        var body = new StackPanel();
        var date = new DatePicker { SelectedDate = selected ?? original.Due?.ToDateTime(TimeOnly.MinValue) };
        bool invalidDate = false;
        date.DateValidationError += (_, args) => { args.ThrowException = false; invalidDate = true; };
        date.SelectedDateChanged += (_, _) => invalidDate = false;
        var time = new TextBox { Text = original.Time?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "" };
        body.Children.Add(new Label { Content = "Optional due date", Target = date });
        body.Children.Add(date);
        body.Children.Add(new Label { Content = "Local time (HH:mm) · leave blank for the whole day", Target = time });
        body.Children.Add(time);
        var dates = new WrapPanel();
        body.Children.Add(dates);
        WorkspacePicker.Action(dates, "Today", "Calendar", () => date.SelectedDate = DateTime.Today);
        WorkspacePicker.Action(dates, "Tomorrow", "Calendar", () => date.SelectedDate = DateTime.Today.AddDays(1));
        WorkspacePicker.Action(dates, "No deadline", "Close", () => { date.SelectedDate = null; date.Text = ""; time.Clear(); invalidDate = false; });
        var estimate = new TextBox { Text = original.EstimatedRemainingMinutes?.ToString(CultureInfo.InvariantCulture) ?? "" };
        body.Children.Add(new Label { Content = "Estimated remaining minutes (optional · entered estimate, not elapsed time)", Target = estimate });
        body.Children.Add(estimate);
        var estimateActions = new WrapPanel();
        body.Children.Add(estimateActions);
        WorkspacePicker.Action(estimateActions, "Clear estimate", "Close", () => estimate.Clear());
        var list = new ListBox { DisplayMemberPath = nameof(StudyObjective.Summary), MinHeight = 84, MaxHeight = 200 };
        body.Children.Add(new Label { Content = "Additional objectives · the primary goal stays in Focus tools", Target = list });
        body.Children.Add(list);
        var controls = new WrapPanel();
        body.Children.Add(controls);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        void Refresh(int index)
        {
            list.ItemsSource = draft.ToArray();
            list.SelectedIndex = Math.Min(index, draft.Count - 1);
            if (list.SelectedItem is not null) list.ScrollIntoView(list.SelectedItem);
            feedback.Text = draft.Count == 0 ? "Add a counter for each unit you want to track." : "Changes apply when you save the plan.";
        }
        void Edit(bool create)
        {
            int index = create ? draft.Count : list.SelectedIndex;
            if (index < 0) return;
            var item = create ? new StudyObjective(Guid.NewGuid(), "", 0, 0) : draft[index];
            var editor = new Window { Title = "Objective", Width = 420, MinWidth = 300 };
            var fields = new StackPanel();
            TextBox Field(string label, string value)
            {
                var box = new TextBox { Text = value };
                fields.Children.Add(new Label { Content = label, Target = box });
                fields.Children.Add(box);
                return box;
            }
            var unit = Field("Unit or label", item.Unit);
            var actual = Field("Completed", item.Completed.ToString());
            var target = Field("Target · blank or zero for open-ended", item.Target == 0 ? "" : item.Target.ToString());
            var issue = new TextBlock { TextWrapping = TextWrapping.Wrap };
            fields.Children.Add(issue);
            var actions = WorkspaceDialog.Actions();
            WorkspacePicker.Action(actions, "Apply to draft", "Check", () =>
            {
                if (string.IsNullOrWhiteSpace(unit.Text) || !int.TryParse(actual.Text, out int count) || count < 0 ||
                    !int.TryParse(string.IsNullOrWhiteSpace(target.Text) ? "0" : target.Text, out int goal) || goal < 0)
                {
                    issue.Text = "Enter a label and nonnegative whole numbers within the supported integer range.";
                    return;
                }
                var changed = item with { Unit = unit.Text.Trim(), Completed = count, Target = goal };
                if (create) draft.Add(changed);
                else draft[index] = changed;
                editor.DialogResult = true;
            });
            WorkspacePicker.Action(actions, "Cancel", "Close", () => editor.DialogResult = false).IsCancel = true;
            editor.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Objective", "Tasks", task), fields, actions);
            if (WorkspaceDialog.Show(editor, dialog) == true) Refresh(index);
        }
        void Adjust(int amount)
        {
            int index = list.SelectedIndex;
            if (index < 0) return;
            draft[index] = draft[index].Adjust(amount);
            Refresh(index);
        }
        WorkspacePicker.Action(controls, "Add", "Add", () => Edit(true));
        var edit = WorkspacePicker.Action(controls, "Edit", "Edit", () => Edit(false));
        var minus = WorkspacePicker.Action(controls, "−1", "Minus", () => Adjust(-1));
        var plus = WorkspacePicker.Action(controls, "+1", "Add", () => Adjust(1));
        var remove = WorkspacePicker.Action(controls, "Remove", "Delete", () =>
        {
            int index = list.SelectedIndex;
            if (index < 0 || !FocusDialog.Confirm(dialog, $"Remove {draft[index].Unit} from this draft?", "Remove objective")) return;
            draft.RemoveAt(index);
            Refresh(index);
        });
        void Selection()
        {
            edit.IsEnabled = remove.IsEnabled = list.SelectedIndex >= 0;
            minus.IsEnabled = list.SelectedItem is StudyObjective { Completed: > 0 };
            plus.IsEnabled = list.SelectedItem is StudyObjective { Completed: < int.MaxValue };
        }
        list.SelectionChanged += (_, _) => Selection();
        Refresh(0);
        Selection();
        var footer = new StackPanel();
        footer.Children.Add(feedback);
        var save = WorkspaceDialog.Actions();
        footer.Children.Add(save);
        WorkspacePicker.Action(save, "Save plan", "Check", () =>
        {
            if (closing || sessionId != focusSessionId || activeTask is null) return;
            if (invalidDate)
            {
                feedback.Text = "The date could not be read. Check the restored date before saving again.";
                invalidDate = false;
                return;
            }
            TimeOnly? clock = null;
            if (!string.IsNullOrWhiteSpace(time.Text))
            {
                if (date.SelectedDate is null || !TimeOnly.TryParseExact(time.Text.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                {
                    feedback.Text = "Choose a date and use a 24-hour time such as 16:30.";
                    return;
                }
                clock = parsed;
            }
            int? estimatedMinutes = null;
            if (!string.IsNullOrWhiteSpace(estimate.Text))
            {
                if (!int.TryParse(estimate.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int parsedEstimate) || parsedEstimate < 0)
                {
                    feedback.Text = "Enter the time estimate as nonnegative whole minutes, or leave it blank.";
                    return;
                }
                estimatedMinutes = parsedEstimate;
            }
            var updated = original with
            {
                Due = date.SelectedDate is DateTime day ? DateOnly.FromDateTime(day) : null,
                Time = clock,
                Objectives = draft.ToArray(),
                EstimatedRemainingMinutes = estimatedMinutes
            };
            try
            {
                focusStore.SaveStudyPlan(task, original, updated);
                studyPlan = updated;
                dialog.DialogResult = true;
            }
            catch (Exception error) { feedback.Text = "Could not save plan. " + error.Message; }
        });
        WorkspacePicker.Action(save, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Deadline and objectives", "Calendar", task), body, footer);
        WorkspacePicker.EnableActionArrows(dialog);
        if (WorkspaceDialog.Show(dialog, owner) == true) RefreshSessionIndicators();
    }
}
