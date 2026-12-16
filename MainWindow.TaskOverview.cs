using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>One configured task and its self-reported counters, without notebook or history contents.</summary>
    private sealed record TaskOverviewRow(FocusTask Task, FocusProgress? Goal, FocusStep[]? Steps, StudyPlan? Plan, bool Active, string Issue)
    {
        /// <summary>Configured task name, retaining its original identity.</summary>
        public string Name => Task.TaskName;
        /// <summary>Current or saved primary goal, never an activity estimate.</summary>
        public string Progress => Goal is null ? "Unavailable" : Goal.Target == 0 ? "No numerical goal" : $"{Goal.Completed}/{Goal.Target} {Goal.Unit}";
        /// <summary>Checklist completion marks, independently of numerical goals.</summary>
        public string Checklist => Steps is null ? "Unavailable" : Steps.Length == 0 ? "No checklist" : $"{Steps.Count(step => step.Completed)}/{Steps.Length}";
        /// <summary>Explicit local deadline or a visible unavailable marker.</summary>
        public string Deadline => Plan is null ? "Unavailable" : Plan.Deadline + (Plan.Overdue(DateTime.Now) ? " · past due" : "");
        /// <summary>Sorts deadlines chronologically, with undated tasks last.</summary>
        public DateTime DeadlineOrder => Plan?.Due is DateOnly day ? day.ToDateTime(Plan?.Time ?? TimeOnly.MaxValue) : DateTime.MaxValue;
        /// <summary>Explicit next action, falling back to the first unchecked step.</summary>
        public string Next => Goal is null || Steps is null ? "Unavailable" : string.IsNullOrWhiteSpace(Goal.NextAction) ?
            Steps.FirstOrDefault(step => !step.Completed)?.Text ?? "Not set" : Goal.NextAction;
        /// <summary>Separates live session state from saved task snapshots and read failures.</summary>
        public string State => Issue.Length > 0 ? "Read incomplete" : Active ? "Active session" : "Configured task";
    }

    /// <summary>Reviews all configured tasks without opening a tool, altering counters or starting another session.</summary>
    private void ShowAllTasksOverview()
    {
        if (closing) return;
        Guid captured = focusSessionId;
        var originalView = MainContentFrame.Content;
        var dialog = new Window { Title = "All tasks", Width = 1000, Height = 650, MinWidth = 360, MinHeight = 320 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var heading = WorkspaceDialog.Heading("All tasks", "Tasks", "Review recorded progress and deadlines. Select a task to inspect it; starting a session is a separate confirmation.");
        DockPanel.SetDock(heading, Dock.Top);
        root.Children.Add(heading);
        var search = new TextBox { Margin = new Thickness(0, 4, 0, 6) };
        heading.Children.Add(new Label { Content = "Search task names or next actions", Target = search });
        heading.Children.Add(search);
        var filter = new ComboBox { ItemsSource = new[] { "All tasks", "Past due", "Next seven days", "No deadline", "Active task", "Needs review" }, SelectedIndex = 0 };
        heading.Children.Add(new Label { Content = "Show", Target = filter });
        heading.Children.Add(filter);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        heading.Children.Add(feedback);
        var grid = new DataGrid { IsReadOnly = true, AutoGenerateColumns = false, CanUserAddRows = false, CanUserDeleteRows = false,
            SelectionMode = DataGridSelectionMode.Single, SelectionUnit = DataGridSelectionUnit.FullRow, HeadersVisibility = DataGridHeadersVisibility.Column,
            EnableRowVirtualization = true, EnableColumnVirtualization = true, MinColumnWidth = 95 };
        System.Windows.Automation.AutomationProperties.SetName(grid, "Configured tasks and recorded progress");
        foreach (var column in new[] { ("Task", nameof(TaskOverviewRow.Name)), ("Progress", nameof(TaskOverviewRow.Progress)),
            ("Checklist", nameof(TaskOverviewRow.Checklist)), ("Deadline", nameof(TaskOverviewRow.Deadline)), ("Next action", nameof(TaskOverviewRow.Next)), ("State", nameof(TaskOverviewRow.State)) })
            grid.Columns.Add(new DataGridTextColumn { Header = column.Item1, Binding = new Binding(column.Item2), SortMemberPath = column.Item2 == nameof(TaskOverviewRow.Deadline) ? nameof(TaskOverviewRow.DeadlineOrder) : column.Item2,
                Width = new DataGridLength(column.Item2 is nameof(TaskOverviewRow.Name) or nameof(TaskOverviewRow.Next) ? 2 : 1, DataGridLengthUnitType.Star) });
        var footer = new StackPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        var details = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4) };
        var detailScroll = new ScrollViewer { Content = details, MaxHeight = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        footer.Children.Add(detailScroll);
        var actions = new WrapPanel();
        footer.Children.Add(actions);
        root.Children.Add(grid);
        TaskOverviewRow[] rows = Array.Empty<TaskOverviewRow>();
        FocusTask? requested = null;
        var review = WorkspacePicker.Action(actions, "Review selected task…", "Tasks", () =>
        {
            if (grid.SelectedItem is not TaskOverviewRow row || !tasks.Contains(row.Task)) return;
            requested = row.Task;
            dialog.DialogResult = true;
        });
        bool agendaRequested = false;
        WorkspacePicker.Action(actions, "Calendar & agenda…", "Calendar", () => { agendaRequested = true; dialog.DialogResult = true; });
        bool loading = false;
        bool disposed = false;
        void Select()
        {
            var row = grid.SelectedItem as TaskOverviewRow;
            review.IsEnabled = !loading && row is not null && tasks.Contains(row.Task);
            details.Text = row is null ? "Choose a task to see its next action and additional objectives." :
                $"{row.Name} · {row.State}\nNext action: {row.Next}\n{row.Progress} · Checklist: {row.Checklist}\nDeadline: {row.Deadline}" +
                (row.Plan is { Objectives.Length: > 0 } plan ? "\nAdditional objectives:\n" + string.Join("\n", plan.Objectives.Select(item => item.Summary)) : "") +
                (row.Issue.Length > 0 ? "\n" + row.Issue : "");
        }
        void Render()
        {
            var previous = (grid.SelectedItem as TaskOverviewRow)?.Task;
            DateTime now = DateTime.Now;
            DateOnly today = DateOnly.FromDateTime(now);
            var visible = rows.Where(row => (filter.SelectedIndex switch
            {
                1 => row.Plan?.Overdue(now) == true,
                2 => row.Plan?.Due is DateOnly due && due >= today && due < today.AddDays(7),
                3 => row.Plan is { Due: null },
                4 => row.Active,
                5 => row.Issue.Length > 0,
                _ => true
            }) && FocusCompanion.ResourceSearchMatches(row.Name + " " + row.Next, search.Text))
                .OrderBy(row => row.Plan?.Due ?? DateOnly.MaxValue).ThenBy(row => row.Plan?.Time ?? TimeOnly.MaxValue)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase).ToArray();
            grid.ItemsSource = visible;
            grid.SelectedItem = visible.FirstOrDefault(row => ReferenceEquals(row.Task, previous));
            feedback.Text = loading ? "Reading saved task summaries…" : $"{visible.Length} of {rows.Length} tasks · {rows.Count(row => row.Issue.Length > 0)} need review";
            Select();
        }
        // Snapshot current live state on the dispatcher. Disk reads for other tasks do not load revision chains.
        async Task Reload()
        {
            if (loading || disposed || closing || captured != focusSessionId) return;
            loading = true;
            Render();
            var configured = tasks.ToArray();
            FocusTask? active = activeTask;
            var currentGoal = progress;
            var currentSteps = companion.Steps.ToArray();
            var currentPlan = studyPlan;
            TaskOverviewRow[] fresh;
            try
            {
                fresh = await Task.Run(() => configured.Select(task =>
                {
                    if (active is not null && string.Equals(active.TaskName, task.TaskName, StringComparison.OrdinalIgnoreCase))
                        return new TaskOverviewRow(task, currentGoal, currentSteps, currentPlan, true, "");
                    TaskOverviewCheckpoint? saved = null;
                    StudyPlan? plan = null;
                    var problems = new List<string>();
                    try { saved = focusStore.LoadTaskOverview(task.TaskName); }
                    catch (Exception error) { problems.Add("Checkpoint: " + error.Message); }
                    try { plan = focusStore.LoadStudyPlan(task.TaskName); }
                    catch (Exception error) { problems.Add("Plan: " + error.Message); }
                    return new TaskOverviewRow(task, saved?.Progress, saved?.Steps, plan, false, string.Join("\n", problems));
                }).ToArray());
            }
            catch (Exception error)
            {
                if (!disposed) { loading = false; feedback.Text = "Could not read summaries: " + error.Message; Select(); }
                return;
            }
            if (disposed || closing || captured != focusSessionId) return;
            rows = fresh;
            loading = false;
            Render();
        }
        WorkspacePicker.Action(actions, "Refresh", "Refresh", () => { _ = Reload(); });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        search.TextChanged += (_, _) => Render();
        filter.SelectionChanged += (_, _) => Render();
        grid.SelectionChanged += (_, _) => Select();
        search.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape && search.Text.Length > 0) { search.Clear(); args.Handled = true; }
            else if (args.Key == Key.Down && grid.Items.Count > 0) { grid.SelectedIndex = 0; grid.Focus(); args.Handled = true; }
        };
        dialog.Content = root;
        dialog.Loaded += (_, _) => { search.Focus(); _ = Reload(); };
        dialog.Closed += (_, _) => disposed = true;
        Select();
        WorkspaceDialog.Show(dialog, this);
        if (closing || captured != focusSessionId || !ReferenceEquals(originalView, MainContentFrame.Content)) return;
        if (agendaRequested) ShowLocalCalendar();
        else if (requested is not null && tasks.Contains(requested))
        {
            if (originalView is Choose_A_Task selector) selector.ReviewTask(requested);
            else ShowSelector(requested);
        }
    }
}
