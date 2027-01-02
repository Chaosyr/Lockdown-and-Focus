using Lockdown_and_Focus.Platform;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Settings;
using Lockdown_and_Focus.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Provides clock actions without affecting any focus session or Windows settings.</summary>
    private void InitializeLocalClock()
    {
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem { Header = "Local clock", IsEnabled = false });
        LocalClockButton.ContextMenu = menu;
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            WorkspacePicker.MenuAction(menu, "Calendar…", ShowLocalCalendar, glyph: "Calendar");
            WorkspacePicker.MenuAction(menu, "Date, time & time zone…", ShowLocalClockDetails, glyph: "Info");
            WorkspacePicker.MenuAction(menu, "Copy local timestamp", () =>
                WorkspacePicker.CopyText(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz", System.Globalization.CultureInfo.InvariantCulture), message => Status.Text = message), glyph: "Copy");
            menu.Items.Add(new Separator());
            WorkspacePicker.MenuAction(menu, workspacePreferences.FollowWindowsClock ? "Use explicit time format" : "Follow Windows regional format",
                () => SaveClockPreferences(workspacePreferences with { FollowWindowsClock = !workspacePreferences.FollowWindowsClock }));
            WorkspacePicker.MenuAction(menu, workspacePreferences.LocalClock24Hour ? "Use 12-hour clock" : "Use 24-hour clock",
                () => SaveClockPreferences(workspacePreferences with { FollowWindowsClock = false, LocalClock24Hour = !workspacePreferences.LocalClock24Hour }));
            WorkspacePicker.MenuAction(menu, workspacePreferences.ShowLocalDate ? "Hide date" : "Show date",
                () => SaveClockPreferences(workspacePreferences with { ShowLocalDate = !workspacePreferences.ShowLocalDate }));
            WorkspacePicker.MenuAction(menu, workspacePreferences.LocalClockSeconds ? "Hide seconds" : "Show seconds",
                () => SaveClockPreferences(workspacePreferences with { LocalClockSeconds = !workspacePreferences.LocalClockSeconds }));
            WorkspacePicker.MenuAction(menu, "Hide local clock", () => SaveClockPreferences(workspacePreferences with { ShowLocalClock = false }));
            WorkspacePicker.MenuAction(menu, "Visibility settings…", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Visibility), glyph: "Settings");
        };
    }

    /// <summary>Updates only changed clock text, using the current Windows local time and offset.</summary>
    private void RefreshLocalClock()
    {
        LocalClockButton.Visibility = workspacePreferences.ShowLocalClock ? Visibility.Visible : Visibility.Collapsed;
        if (!workspacePreferences.ShowLocalClock) return;
        var now = DateTimeOffset.Now;
        string text = FormatLocalTime(now) + (workspacePreferences.ShowLocalDate ? Environment.NewLine + WindowsStatus.ReadLocalDate(now) : "");
        if (!Equals(LocalClockButton.Content, text)) LocalClockButton.Content = text;
        string tip = WindowsStatus.ReadLocalDate(now) + " · UTC" + now.ToString("zzz") +
            "\nClick for calendar; right-click for options.";
        if (!Equals(LocalClockButton.ToolTip, tip)) LocalClockButton.ToolTip = tip;
    }

    /// <summary>Uses native Windows user formatting when requested, otherwise the explicit application format.</summary>
    private string FormatLocalTime(DateTimeOffset now) => workspacePreferences.FollowWindowsClock
        ? WindowsStatus.ReadLocalTime(now, workspacePreferences.LocalClockSeconds) ?? workspacePreferences.LocalClockText(now)
        : workspacePreferences.LocalClockText(now);

    /// <summary>Saves only clock presentation preferences and leaves the session untouched.</summary>
    private void SaveClockPreferences(WorkspacePreferences updated)
    {
        if (closing) return;
        try
        {
            focusStore.SaveWorkspacePreferences(updated);
            workspacePreferences = updated;
            RefreshSessionIndicators();
        }
        catch (Exception exception) { Status.Text = "Could not save clock preferences: " + exception.Message; }
    }

    /// <summary>Displays a copyable snapshot of the date, local time and UTC offset.</summary>
    private void ShowLocalClockDetails()
    {
        var now = DateTimeOffset.Now;
        WorkspaceDialog.ShowReport(this, "Local date and time",
            $"Date: {now:D}\nLocal time: {FormatLocalTime(now)}\nUTC offset: {now:zzz}\nTime zone: {TimeZoneInfo.Local.DisplayName}\nUTC: {now.UtcDateTime:yyyy-MM-dd HH:mm:ss} UTC\n\nThis is a snapshot of your Windows clock, not an elapsed focus duration.");
    }

    /// <summary>Opens the clock snapshot without starting, ending or pausing the session.</summary>
    private void LocalClock_Click(object sender, RoutedEventArgs e) => ShowLocalCalendar();

    /// <summary>Browses local calendar dates without changing Windows time, creating reminders or starting a session.</summary>
    private void ShowLocalCalendar()
    {
        var dialog = new Window { Title = "Calendar and local time", Width = 510, MinWidth = 320 };
        var body = new StackPanel();
        var current = new TextBlock { FontSize = 20, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
        body.Children.Add(current);
        var calendar = new Calendar { SelectedDate = DateTime.Today, DisplayDate = DateTime.Today,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 8), LayoutTransform = new System.Windows.Media.ScaleTransform(1.18, 1.18) };
        body.Children.Add(calendar);
        var selected = new TextBlock { TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(selected);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        var filter = new ComboBox { ItemsSource = new[] { "All tasks", "Selected day", "Past due", "Next seven days", "No deadline",
            "Selected week (Mon–Sun)", "Selected month", "Timed deadlines", "Date only", "Weekends", "Shared deadline dates",
            "Before selected day", "After selected day", "With objectives", "With reading links", "With entered time estimate",
            "No entered time estimate", "Has remaining recorded work", "Estimate up to 60 minutes", "Estimate over 60 minutes" }, SelectedIndex = 0 };
        body.Children.Add(new Label { Content = "Task agenda · local dates and workload", Target = filter });
        body.Children.Add(filter);
        var titleQuery = new TextBox();
        body.Children.Add(new Label { Content = "Filter task names", Target = titleQuery });
        body.Children.Add(titleQuery);
        var taskChoice = new ComboBox { ItemsSource = new[] { "Any task" }.Concat(tasks.Select(task => task.TaskName)).ToArray(), SelectedIndex = 0 };
        body.Children.Add(new Label { Content = "Specific task", Target = taskChoice });
        body.Children.Add(taskChoice);
        var agenda = new ListBox { MinHeight = 70, MaxHeight = 150, DisplayMemberPath = "Label" };
        System.Windows.Automation.AutomationProperties.SetName(agenda, "Task deadlines");
        body.Children.Add(agenda);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(summary);
        var shortcuts = new WrapPanel();
        body.Children.Add(shortcuts);
        var helpers = new WrapPanel();
        body.Children.Add(new Expander { Header = "Date navigation and agenda copies", Content = helpers });
        var reverse = new CheckBox { Content = "Latest deadlines first", Margin = new Thickness(4) };
        helpers.Children.Add(reverse);
        var plans = new List<(FocusTask Task, StudyPlan Plan, TaskOverviewCheckpoint? Summary)>();
        int unreadable = 0;
        FocusTask? suggested = null;
        DateTime lastCheck = DateTime.MinValue;
        string visibleAgenda = "";
        string visibleWorkload = "";
        Guid captured = focusSessionId;
        void RenderAgenda()
        {
            var previous = agenda.SelectedValue as FocusTask;
            lastCheck = DateTime.Now;
            var day = DateOnly.FromDateTime(calendar.SelectedDate ?? DateTime.Today);
            var today = DateOnly.FromDateTime(lastCheck);
            int monday = day.DayNumber - ((int)day.DayOfWeek + 6) % 7;
            var shared = plans.Where(row => row.Plan.Due.HasValue).GroupBy(row => row.Plan.Due)
                .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet();
            var visiblePlans = plans.Where(row => FocusCompanion.ResourceSearchMatches(row.Task.TaskName, titleQuery.Text))
                .Where(row => taskChoice.SelectedIndex <= 0 || string.Equals(row.Task.TaskName, taskChoice.SelectedItem as string, StringComparison.OrdinalIgnoreCase))
                .Where(row => filter.SelectedIndex switch
            {
                1 => row.Plan.Due == day,
                2 => row.Plan.Overdue(lastCheck),
                3 => row.Plan.Due >= today && row.Plan.Due < today.AddDays(7),
                4 => row.Plan.Due is null,
                5 => row.Plan.Due is DateOnly due && due.DayNumber >= monday && due.DayNumber < monday + 7,
                6 => row.Plan.Due?.Month == day.Month && row.Plan.Due?.Year == day.Year,
                7 => row.Plan.Time.HasValue,
                8 => row.Plan.Due.HasValue && !row.Plan.Time.HasValue,
                9 => row.Plan.Due?.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
                10 => shared.Contains(row.Plan.Due),
                11 => row.Plan.Due < day,
                12 => row.Plan.Due > day,
                13 => row.Plan.Objectives.Length > 0,
                14 => row.Plan.ReadingLinks.Count > 0,
                15 => row.Plan.HasEstimate,
                16 => !row.Plan.HasEstimate,
                17 => WorkloadHasRemaining(row.Summary?.Progress, row.Plan),
                18 => row.Plan.EstimatedRemainingMinutes is int shortEstimate && shortEstimate <= 60,
                19 => row.Plan.EstimatedRemainingMinutes is int longEstimate && longEstimate > 60,
                _ => true
            }).ToArray();
            var rows = visiblePlans.OrderBy(row => !row.Plan.Due.HasValue).ThenBy(row => row.Plan.Due).ThenBy(row => row.Plan.Time ?? TimeOnly.MaxValue)
                .ThenBy(row => row.Task.TaskName).Select(row => new
                {
                    row.Task,
                    row.Plan.Due,
                    Label = $"{row.Task.TaskName} · {row.Plan.Deadline}" + (row.Plan.Overdue(lastCheck) ? " · past due" : "") +
                        " · " + WorkloadRemaining(row.Summary?.Progress, row.Plan) +
                        (row.Plan.HasEstimate ? " · estimate " + row.Plan.EstimateSummary : " · no estimate")
                }).ToArray();
            if (reverse.IsChecked == true)
            {
                int dated = rows.Count(row => row.Due.HasValue);
                Array.Reverse(rows, 0, dated);
            }
            visibleAgenda = string.Join(Environment.NewLine, rows.Select(row => row.Label));
            int estimatedCount = visiblePlans.Count(row => row.Plan.HasEstimate);
            long estimatedTotal = visiblePlans.Where(row => row.Plan.EstimatedRemainingMinutes is not null).Sum(row => (long)row.Plan.EstimatedRemainingMinutes!.Value);
            bool activeHere = activeTask is not null && captured == focusSessionId;
            string elapsedText = activeHere ? WorkloadDuration(session.Elapsed) : "none";
            visibleWorkload = $"{visiblePlans.Length} matching tasks{Environment.NewLine}Entered time estimate total: {estimatedTotal} min across {estimatedCount} task(s) (entered, not elapsed time){Environment.NewLine}Actual active session elapsed: {elapsedText}" + (activeHere ? " (measured)" : "");
            agenda.ItemsSource = rows;
            agenda.SelectedValue = previous;
            summary.Text = $"{rows.Length} matching tasks · {estimatedCount} entered estimate(s), {estimatedTotal} min total (not elapsed)" +
                (activeHere ? $" · active session elapsed {WorkloadDuration(session.Elapsed)} (measured)" : "") +
                (unreadable == 0 ? "" : $" · {unreadable} unreadable plans omitted");
        }
        agenda.SelectedValuePath = "Task";
        void ReloadAgenda()
        {
            plans.Clear();
            unreadable = 0;
            foreach (var task in tasks)
            {
                StudyPlan plan;
                try { plan = focusStore.LoadStudyPlan(task.TaskName); }
                catch (Exception) { unreadable++; continue; }
                TaskOverviewCheckpoint? overview = null;
                try { overview = focusStore.LoadTaskOverview(task.TaskName); }
                catch (Exception) { overview = null; }
                plans.Add((task, plan, overview));
            }
            RenderAgenda();
        }
        var choose = WorkspacePicker.Action(shortcuts, "Review selected task…", "Tasks", () =>
        {
            if (agenda.SelectedValue is not FocusTask choice) return;
            suggested = choice;
            dialog.DialogResult = true;
        });
        choose.IsEnabled = false;
        agenda.SelectionChanged += (_, _) => choose.IsEnabled = agenda.SelectedValue is FocusTask;
        WorkspacePicker.Action(shortcuts, "Refresh", "Refresh", ReloadAgenda);
        if (activeTask is not null)
        {
            WorkspacePicker.Action(shortcuts, "Edit active plan…", "Edit", () => { ShowStudyPlan(dialog); ReloadAgenda(); });
            WorkspacePicker.Action(shortcuts, "Use date for active task…", "Calendar", () =>
            {
                ShowStudyPlan(dialog, calendar.SelectedDate ?? DateTime.Today);
                ReloadAgenda();
            });
            body.Children.Add(new TextBlock { Text = "Active task · " + activeTask.TaskName, TextWrapping = TextWrapping.Wrap });
        }
        titleQuery.TextChanged += (_, _) => RenderAgenda();
        taskChoice.SelectionChanged += (_, _) => RenderAgenda();
        reverse.Click += (_, _) => RenderAgenda();
        DateOnly? pinned = null;
        var entry = new TextBox { MinWidth = 110, VerticalAlignment = VerticalAlignment.Center };
        helpers.Children.Add(new Label { Content = "yyyy-MM-dd", Target = entry });
        helpers.Children.Add(entry);
        void Go(DateOnly date)
        {
            calendar.DisplayDate = date.ToDateTime(TimeOnly.MinValue);
            calendar.SelectedDate = calendar.DisplayDate;
            feedback.Text = date.ToString("D");
        }
        WorkspacePicker.Action(helpers, "Go to date", "Calendar", () =>
        {
            if (DateOnly.TryParseExact(entry.Text.Trim(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var parsed)) Go(parsed);
            else feedback.Text = "Enter a valid date such as 2027-02-28.";
        });
        DateOnly SelectedDay() => DateOnly.FromDateTime(calendar.SelectedDate ?? DateTime.Today);
        void VisitDeadline(bool later)
        {
            var dates = plans.Select(row => row.Plan.Due).OfType<DateOnly>()
                .Where(date => later ? date > SelectedDay() : date < SelectedDay()).OrderBy(date => date).ToArray();
            if (dates.Length == 0) { feedback.Text = "No further dated tasks in that direction."; return; }
            Go(later ? dates[0] : dates[^1]);
        }
        WorkspacePicker.Action(helpers, "Previous due day", "Back", () => VisitDeadline(false));
        WorkspacePicker.Action(helpers, "Next due day", "Forward", () => VisitDeadline(true));
        WorkspacePicker.Action(helpers, "Locate selected task", "Calendar", () =>
        {
            if (agenda.SelectedValue is FocusTask task && plans.FirstOrDefault(row => row.Task == task).Plan?.Due is DateOnly due)
                Go(due);
            else feedback.Text = "Select a task with a deadline.";
        });
        WorkspacePicker.Action(helpers, "Pin day", "Note", () =>
        {
            pinned = SelectedDay();
            feedback.Text = $"Pinned {pinned:d} until close.";
        });
        WorkspacePicker.Action(helpers, "Return to pin", "Back", () =>
        {
            if (pinned is DateOnly date) Go(date);
            else feedback.Text = "Pin a date first.";
        });
        WorkspacePicker.Action(helpers, "Measure from pin", "Info", () =>
        {
            feedback.Text = pinned is DateOnly date ? $"{SelectedDay().DayNumber - date.DayNumber:+0;-0;0} days from {date:d}." : "Pin a date first.";
        });
        WorkspacePicker.Action(helpers, "ISO week", "Calendar", () =>
        {
            var date = SelectedDay().ToDateTime(TimeOnly.MinValue);
            feedback.Text = $"{System.Globalization.ISOWeek.GetYear(date)}-W{System.Globalization.ISOWeek.GetWeekOfYear(date):00}";
        });
        WorkspacePicker.Action(helpers, "Copy visible agenda", "Copy", () =>
        {
            string lines = visibleAgenda;
            if (lines.Length == 0) feedback.Text = "No visible tasks to copy.";
            else WorkspacePicker.CopyText(lines, message => feedback.Text = message);
        });
        WorkspacePicker.Action(helpers, "Copy workload summary", "Copy", () =>
        {
            string lines = visibleWorkload;
            if (lines.Length == 0) feedback.Text = "No visible workload to copy.";
            else WorkspacePicker.CopyText(lines, message => feedback.Text = message);
        });
        WorkspacePicker.Action(helpers, "Reset filters", "Refresh", () =>
        {
            filter.SelectedIndex = 0;
            taskChoice.SelectedIndex = 0;
            titleQuery.Clear();
            reverse.IsChecked = false;
            RenderAgenda();
        });
        filter.SelectionChanged += (_, _) => RenderAgenda();
        calendar.SelectedDatesChanged += (_, _) => RenderAgenda();
        ReloadAgenda();
        void RefreshDate()
        {
            DateTime date = calendar.SelectedDate ?? DateTime.Today;
            int difference = (date.Date - DateTime.Today).Days;
            selected.Text = date.ToString("D") + (difference == 0 ? " · Today" :
                difference > 0 ? $" · {difference} day(s) ahead" : $" · {-difference} day(s) ago");
        }
        void RefreshTime()
        {
            var now = DateTimeOffset.Now;
            string value = FormatLocalTime(now) + Environment.NewLine + WindowsStatus.ReadLocalDate(now);
            if (current.Text != value) current.Text = value;
            if (lastCheck.Date != now.Date || lastCheck.Minute != now.Minute || lastCheck.Hour != now.Hour) RenderAgenda();
            RefreshDate();
        }
        calendar.SelectedDatesChanged += (_, _) => RefreshDate();
        var sprintPanel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
        body.Children.Add(sprintPanel);
        int duration = 30;
        int requested = 0;
        var durationText = new TextBlock { Text = "30 mins", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) };
        var decrease = WorkspacePicker.Action(sprintPanel, "−5 min", "Minus", () => { duration = Math.Max(5, duration - 5); durationText.Text = duration + " mins"; });
        sprintPanel.Children.Add(durationText);
        var increase = WorkspacePicker.Action(sprintPanel, "+5 min", "Add", () => { duration = Math.Min(120, duration + 5); durationText.Text = duration + " mins"; });
        var start = WorkspacePicker.Action(sprintPanel, "Start sprint now", "Play", () => { requested = duration; dialog.DialogResult = true; });
        body.Children.Add(new TextBlock { Text = "An optional sprint starts now, not on the selected calendar date.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        void RefreshSprint()
        {
            decrease.IsEnabled = duration > 5;
            increase.IsEnabled = duration < 120;
            start.IsEnabled = !closing && activeTask is not null && captured == focusSessionId && breaks.Started is null &&
                !sprint.IsRunning(session.Elapsed - breaks.TotalAt(session.Elapsed));
            start.ToolTip = start.IsEnabled ? "Start an optional focus sprint." : "Select an active task, resume your break or finish the current sprint first.";
            ToolTipService.SetShowOnDisabled(start, true);
        }
        decrease.Click += (_, _) => RefreshSprint();
        increase.Click += (_, _) => RefreshSprint();
        var actions = WorkspaceDialog.Actions();
        WorkspacePicker.Action(actions, "Plan a date range…", "Calendar", () => PlanRange(dialog, calendar));
        WorkspacePicker.Action(actions, "Today", "Refresh", () => { calendar.DisplayDate = DateTime.Today; calendar.SelectedDate = DateTime.Today; });
        WorkspacePicker.Action(actions, "Copy selected date", "Copy", () => WorkspacePicker.CopyText(
            (calendar.SelectedDate ?? DateTime.Today).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), message => feedback.Text = message));
        WorkspacePicker.Action(actions, "Time zone details…", "Info", () => WorkspaceDialog.ShowReport(dialog, "Time zone",
            TimeZoneInfo.Local.DisplayName + Environment.NewLine + "UTC offset: " + DateTimeOffset.Now.ToString("zzz")));
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = true).IsCancel = true;
        var footer = new StackPanel();
        footer.Children.Add(feedback);
        footer.Children.Add(actions);
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Calendar and local time", "Calendar", "Browse dates without altering the system clock."), body, footer);
        var update = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        update.Tick += (_, _) => { RefreshTime(); RefreshSprint(); };
        RefreshTime();
        RefreshSprint();
        update.Start();
        try { WorkspaceDialog.Show(dialog, this); }
        finally { update.Stop(); }
        if (suggested is not null && !closing && captured == focusSessionId)
            ShowSelector(suggested);
        if (requested > 0 && !closing && activeTask is not null && captured == focusSessionId && breaks.Started is null &&
            !sprint.IsRunning(session.Elapsed - breaks.TotalAt(session.Elapsed)) && sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), requested))
            RefreshSessionIndicators();
    }
}
