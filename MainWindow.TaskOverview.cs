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
        /// <summary>Numeric completion ratio for sorting, with unavailable or open-ended goals last when ascending.</summary>
        public double GoalOrder => Goal is { Target: > 0 } ? (double)Goal.Completed / Goal.Target : double.PositiveInfinity;
        /// <summary>Numeric checklist ratio for sorting, with absent or unreadable checklists last when ascending.</summary>
        public double ChecklistOrder => Steps is { Length: > 0 } ? (double)Steps.Count(step => step.Completed) / Steps.Length : double.PositiveInfinity;
        /// <summary>Number of unchecked recorded steps, or null for unreadable data.</summary>
        public int? Unchecked => Steps?.Count(step => !step.Completed);
        /// <summary>Checklist completion marks, independently of numerical goals.</summary>
        public string Checklist => Steps is null ? "Unavailable" : Steps.Length == 0 ? "No checklist" : $"{Steps.Count(step => step.Completed)}/{Steps.Length}";
        /// <summary>Explicit local deadline or a visible unavailable marker.</summary>
        public string Deadline => Plan is null ? "Unavailable" : Plan.Deadline + (Plan.Overdue(DateTime.Now) ? " · past due" : "");
        /// <summary>Sorts deadlines chronologically, with undated tasks last.</summary>
        public DateTime DeadlineOrder => Plan?.Due is DateOnly day ? day.ToDateTime(Plan?.Time ?? TimeOnly.MaxValue) : DateTime.MaxValue;
        /// <summary>Explicit next action, falling back to the first unchecked step.</summary>
        public string Next => Goal is { } recordedGoal && !string.IsNullOrWhiteSpace(recordedGoal.NextAction) ? recordedGoal.NextAction :
            Steps?.FirstOrDefault(step => !step.Completed)?.Text ?? (Goal is null || Steps is null ? "Unavailable" : "Not set");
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
        var filter = new ComboBox { ItemsSource = new[] { "All tasks", "Past due", "Next seven days", "No deadline", "Active task", "Needs review", "Due today", "No read problems", "Due tomorrow", "Due this month", "Not the active task" }, SelectedIndex = 0 };
        heading.Children.Add(new Label { Content = "Show", Target = filter });
        heading.Children.Add(filter);
        var filterBody = new StackPanel();
        var goalFilter = new ComboBox { ItemsSource = new[] { "Any recorded goal", "Goal still open", "Goal reached", "No numerical target", "Goal unavailable" }, SelectedIndex = 0 };
        var stepFilter = new ComboBox { ItemsSource = new[] { "Any checklist", "Unchecked steps", "All steps checked", "No checklist", "Checklist unavailable" }, SelectedIndex = 0 };
        var nextFilter = new ComboBox { ItemsSource = new[] { "Any next action", "Next action available", "No next action set", "Next action unavailable" }, SelectedIndex = 0 };
        var sort = new ComboBox { ItemsSource = new[] { "Deadline (earliest first)", "Task name A–Z", "Task name Z–A", "Primary goal ratio (lowest first)", "Unchecked steps (most first)", "Read problems first" }, SelectedIndex = 0 };
        foreach (var field in new[] { ("Primary goal", goalFilter), ("Checklist", stepFilter), ("Next action", nextFilter), ("Order", sort) })
        {
            filterBody.Children.Add(new Label { Content = field.Item1, Target = field.Item2 });
            filterBody.Children.Add(field.Item2);
        }
        var additional = new CheckBox { Content = "Has additional objectives", Margin = new Thickness(0, 8, 0, 0) };
        filterBody.Children.Add(additional);
        var searchAll = new CheckBox { Content = "Search deadline, state and additional objective labels too", Margin = new Thickness(0, 4, 0, 0) };
        filterBody.Children.Add(searchAll);
        var options = new Expander { Header = "More task filters & sorting", Content = new ScrollViewer { Content = filterBody, MaxHeight = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, Margin = new Thickness(0, 4, 0, 4) };
        heading.Children.Add(options);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        heading.Children.Add(feedback);
        var grid = new DataGrid { IsReadOnly = true, AutoGenerateColumns = false, CanUserAddRows = false, CanUserDeleteRows = false,
            SelectionMode = DataGridSelectionMode.Single, SelectionUnit = DataGridSelectionUnit.FullRow, HeadersVisibility = DataGridHeadersVisibility.Column,
            EnableRowVirtualization = true, EnableColumnVirtualization = true, MinColumnWidth = 95 };
        System.Windows.Automation.AutomationProperties.SetName(grid, "Configured tasks and recorded progress");
        foreach (var column in new[] { ("Task", nameof(TaskOverviewRow.Name)), ("Progress", nameof(TaskOverviewRow.Progress)),
            ("Checklist", nameof(TaskOverviewRow.Checklist)), ("Deadline", nameof(TaskOverviewRow.Deadline)), ("Next action", nameof(TaskOverviewRow.Next)), ("State", nameof(TaskOverviewRow.State)) })
            grid.Columns.Add(new DataGridTextColumn { Header = column.Item1, Binding = new Binding(column.Item2), SortMemberPath = column.Item2 switch
                {
                    nameof(TaskOverviewRow.Deadline) => nameof(TaskOverviewRow.DeadlineOrder),
                    nameof(TaskOverviewRow.Progress) => nameof(TaskOverviewRow.GoalOrder),
                    nameof(TaskOverviewRow.Checklist) => nameof(TaskOverviewRow.ChecklistOrder),
                    _ => column.Item2
                },
                Width = new DataGridLength(column.Item2 is nameof(TaskOverviewRow.Name) or nameof(TaskOverviewRow.Next) ? 2 : 1, DataGridLengthUnitType.Star) });
        var footer = new StackPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        var details = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4) };
        var detailScroll = new ScrollViewer { Content = details, MaxHeight = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var detailsExpander = new Expander { Header = "Selected task details", Content = detailScroll, IsExpanded = true };
        footer.Children.Add(detailsExpander);
        var actions = new WrapPanel();
        footer.Children.Add(actions);
        root.Children.Add(grid);
        TaskOverviewRow[] rows = Array.Empty<TaskOverviewRow>();
        TaskOverviewRow[] visibleRows = Array.Empty<TaskOverviewRow>();
        var secondaryActions = new WrapPanel();
        var more = new Expander { Header = "Review & copy actions", Content = secondaryActions };
        footer.Children.Add(more);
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
        var copySelected = WorkspacePicker.Action(secondaryActions, "Copy selected summary", "Copy", () =>
        {
            if (!loading && grid.SelectedItem is TaskOverviewRow row)
                WorkspacePicker.CopyText(row.Name + Environment.NewLine + "Next action: " + row.Next + Environment.NewLine + row.Progress + Environment.NewLine +
                    "Checklist: " + row.Checklist + Environment.NewLine + "Deadline: " + row.Deadline, message => feedback.Text = message);
        });
        var copyVisible = WorkspacePicker.Action(secondaryActions, "Copy visible task names", "Copy", () =>
        {
            if (!loading && visibleRows.Length > 0)
                WorkspacePicker.CopyText(string.Join(Environment.NewLine, grid.Items.OfType<TaskOverviewRow>().Select(row => row.Name)), message => feedback.Text = message);
        });
        var copyDue = WorkspacePicker.Action(secondaryActions, "Copy visible deadlines", "Copy", () =>
        {
            if (!loading && visibleRows.Any(row => row.Plan?.Due is not null))
                WorkspacePicker.CopyText(string.Join(Environment.NewLine, grid.Items.OfType<TaskOverviewRow>().Where(row => row.Plan?.Due is not null)
                    .Select(row => row.Name + " · " + row.Deadline)), message => feedback.Text = message);
        });
        WorkspacePicker.Action(secondaryActions, "Clear selection", "Close", () => { grid.SelectedIndex = -1; search.Focus(); });
        WorkspacePicker.Action(secondaryActions, "Reset search & filters", "Refresh", () =>
        {
            search.Clear(); filter.SelectedIndex = goalFilter.SelectedIndex = stepFilter.SelectedIndex = nextFilter.SelectedIndex = sort.SelectedIndex = 0;
            additional.IsChecked = searchAll.IsChecked = false;
            grid.Items.SortDescriptions.Clear();
            foreach (var column in grid.Columns) column.SortDirection = null;
            search.Focus();
        });
        WorkspacePicker.Action(secondaryActions, "Locate active task", "Search", () =>
        {
            var activeRow = visibleRows.FirstOrDefault(row => row.Active);
            if (activeRow is null) { feedback.Text = "No active task matches the current filters."; return; }
            grid.SelectedItem = activeRow; grid.ScrollIntoView(activeRow); grid.Focus();
        });
        bool disposed = false;
        void Select()
        {
            var row = grid.SelectedItem as TaskOverviewRow;
            review.IsEnabled = !loading && row is not null && tasks.Contains(row.Task);
            copySelected.IsEnabled = !loading && row is not null;
            copyVisible.IsEnabled = !loading && visibleRows.Length > 0;
            copyDue.IsEnabled = !loading && visibleRows.Any(item => item.Plan?.Due is not null);
            detailsExpander.Header = row is null ? "Selected task details" : "Details · " + row.Name;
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
            var matches = rows.Where(row => (filter.SelectedIndex switch
            {
                1 => row.Plan?.Overdue(now) == true,
                2 => row.Plan?.Due is DateOnly due && due >= today && due < today.AddDays(7),
                3 => row.Plan is { Due: null },
                4 => row.Active,
                5 => row.Issue.Length > 0,
                6 => row.Plan?.Due == today,
                7 => row.Issue.Length == 0,
                8 => row.Plan?.Due is DateOnly tomorrow && tomorrow.DayNumber == today.DayNumber + 1,
                9 => row.Plan?.Due is DateOnly month && month.Year == today.Year && month.Month == today.Month,
                10 => !row.Active,
                _ => true
            }) && (goalFilter.SelectedIndex switch
            {
                1 => row.Goal is { Target: > 0, IsComplete: false },
                2 => row.Goal?.IsComplete == true,
                3 => row.Goal is { Target: 0 },
                4 => row.Goal is null,
                _ => true
            }) && (stepFilter.SelectedIndex switch
            {
                1 => row.Unchecked > 0,
                2 => row.Steps is { Length: > 0 } && row.Unchecked == 0,
                3 => row.Steps is { Length: 0 },
                4 => row.Steps is null,
                _ => true
            }) && (nextFilter.SelectedIndex switch
            {
                1 => !string.IsNullOrWhiteSpace(row.Goal?.NextAction) || row.Unchecked > 0,
                2 => row.Goal is not null && row.Steps is not null && string.IsNullOrWhiteSpace(row.Goal.NextAction) && row.Unchecked == 0,
                3 => (row.Goal is null || row.Steps is null) && string.IsNullOrWhiteSpace(row.Goal?.NextAction) && !(row.Unchecked > 0),
                _ => true
            }) && (additional.IsChecked != true || row.Plan is { Objectives.Length: > 0 }) &&
                FocusCompanion.ResourceSearchMatches(row.Name + " " + row.Next + (searchAll.IsChecked == true ?
                    " " + row.Deadline + " " + row.State + " " + string.Join(" ", row.Plan?.Objectives.Select(item => item.Unit) ?? Enumerable.Empty<string>()) : ""), search.Text));
            visibleRows = (sort.SelectedIndex switch
            {
                1 => matches.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
                2 => matches.OrderByDescending(row => row.Name, StringComparer.OrdinalIgnoreCase),
                3 => matches.OrderBy(row => row.GoalOrder).ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
                4 => matches.OrderByDescending(row => row.Unchecked ?? -1).ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
                5 => matches.OrderByDescending(row => row.Issue.Length > 0).ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
                _ => matches.OrderBy(row => row.DeadlineOrder).ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            }).ToArray();
            grid.ItemsSource = visibleRows;
            grid.SelectedItem = visibleRows.FirstOrDefault(row => ReferenceEquals(row.Task, previous));
            int filterCount = new[] { goalFilter, stepFilter, nextFilter, sort }.Count(item => item.SelectedIndex > 0) +
                (additional.IsChecked == true ? 1 : 0) + (searchAll.IsChecked == true ? 1 : 0);
            options.Header = filterCount == 0 ? "More task filters & sorting" : $"More task filters & sorting ({filterCount} active)";
            feedback.Text = loading ? "Reading saved task summaries…" : rows.Length == 0 ? "No configured tasks are available." : $"{visibleRows.Length} of {rows.Length} tasks · {visibleRows.Count(row => row.Issue.Length > 0)} visible need review" +
                (visibleRows.Length == 0 && rows.Length > 0 ? " · No matches; reset filters to see all tasks." : "");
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
        foreach (var control in new[] { goalFilter, stepFilter, nextFilter, sort }) control.SelectionChanged += (_, _) => Render();
        additional.Checked += (_, _) => Render();
        additional.Unchecked += (_, _) => Render();
        searchAll.Checked += (_, _) => Render();
        searchAll.Unchecked += (_, _) => Render();
        dialog.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            { search.Focus(); search.SelectAll(); args.Handled = true; }
            else if (args.Key == Key.F5 && Keyboard.Modifiers == ModifierKeys.None)
            { _ = Reload(); args.Handled = true; }
        };
        grid.SelectionChanged += (_, _) => Select();
        grid.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && review.IsEnabled)
            {
                review.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, review));
                args.Handled = true;
            }
        };
        var taskMenu = new ContextMenu();
        taskMenu.Items.Add(new MenuItem { Header = "Task actions", IsEnabled = false });
        grid.ContextMenu = taskMenu;
        grid.ContextMenuOpening += (_, args) =>
        {
            bool keyboard = args.CursorLeft < 0 && args.CursorTop < 0;
            DependencyObject? hit = keyboard ? Keyboard.FocusedElement as DependencyObject :
                grid.InputHitTest(Mouse.GetPosition(grid)) as DependencyObject;
            var hitRow = hit is null ? null : ItemsControl.ContainerFromElement(grid, hit) as DataGridRow;
            if (!keyboard && hitRow is null) { args.Handled = true; return; }
            if (hitRow is not null) grid.SelectedItem = hitRow.Item;
            var menu = taskMenu;
            menu.Items.Clear();
            if (loading || grid.SelectedItem is not TaskOverviewRow row) { args.Handled = true; return; }
            WorkspacePicker.MenuButton(menu, review);
            WorkspacePicker.MenuAction(menu, "Copy next action", () =>
                WorkspacePicker.CopyText(row.Next, message => feedback.Text = message),
                row.Next != "Not set" && row.Next != "Unavailable", "Copy");
            WorkspacePicker.MenuAction(menu, "Copy unchecked steps", () =>
                WorkspacePicker.CopyText(string.Join(Environment.NewLine, row.Steps?.Where(step => !step.Completed).Select(step => step.Text) ?? Enumerable.Empty<string>()),
                    message => feedback.Text = message), row.Unchecked > 0, "Copy");
            WorkspacePicker.MenuAction(menu, "Review read problems…", () =>
                WorkspaceDialog.ShowReport(dialog, "Read problems · " + row.Name, row.Issue), row.Issue.Length > 0, "Search");
            WorkspacePicker.MenuAction(menu, "Copy full task details", () =>
                WorkspacePicker.CopyText(details.Text, message => feedback.Text = message), glyph: "Copy");
        };
        System.Windows.Automation.AutomationProperties.SetHelpText(grid, "Press Enter to review a selected task, or Shift+F10 for task actions.");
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
