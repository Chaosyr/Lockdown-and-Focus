using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Estimates a workload on chosen weekdays without accessing the task or changing any deadline.</summary>
    /// <param name="owner">Open calendar window.</param>
    /// <param name="calendar">Receives only a date explicitly requested with Show end date.</param>
    private static void PlanRange(Window owner, System.Windows.Controls.Calendar calendar)
    {
        var dialog = WriterDialog("Plan a date range", "Inclusive local dates. This scratch calculation creates no reminders and changes no tasks. Enter holidays yourself.", out var body, 610);
        var start = new DatePicker { SelectedDate = calendar.SelectedDate ?? DateTime.Today };
        var end = new DatePicker { SelectedDate = start.SelectedDate };
        var units = new TextBox { Text = "1" };
        var capacity = new TextBox { Text = "1" };
        var skip = new TextBox();
        var shift = new TextBox { Text = "7" };
        void Field(string label, Control control)
        {
            body.Children.Add(new Label { Content = label, Target = control });
            body.Children.Add(control);
        }
        Field("Start", start);
        Field("End", end);
        var shortcuts = new WrapPanel();
        body.Children.Add(shortcuts);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        var days = new WrapPanel();
        var enabled = Enumerable.Range(0, 7).Select(i => new CheckBox
        {
            Content = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)i),
            IsChecked = i is > 0 and < 6, Margin = new Thickness(4)
        }).ToArray();
        foreach (var day in enabled) days.Children.Add(day);
        body.Children.Add(new TextBlock { Text = "Available weekdays", Margin = new Thickness(0, 8, 0, 4) });
        body.Children.Add(days);
        Field("Exclude dates · yyyy-MM-dd separated by commas", skip);
        Field("Work remaining · whole units", units);
        Field("Maximum units per available day", capacity);
        Field("Days from start · signed calendar offset", shift);
        var offsets = new WrapPanel();
        body.Children.Add(offsets);
        var additionalTools = new WrapPanel();
        body.Children.Add(new Expander { Header = "Calendar shortcuts & draft options", Content = additionalTools });
        var detailed = new CheckBox { Content = "Include weekday breakdown", Margin = new Thickness(4) };
        body.Children.Add(detailed);
        var report = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MinLines = 3, MaxLines = 9,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Field("Estimate", report);
        body.Children.Add(feedback);
        var actions = WriterActions(dialog);
        var copy = WorkspacePicker.Action(actions, "Copy estimate", "Copy", () =>
            WorkspacePicker.CopyText(report.Text, message => feedback.Text = message));
        var show = WorkspacePicker.Action(actions, "Show end date", "Calendar", () =>
        {
            if (end.SelectedDate is not DateTime date) return;
            calendar.DisplayDate = date;
            calendar.SelectedDate = date;
            dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void Update()
        {
            report.Clear();
            copy.IsEnabled = show.IsEnabled = false;
            if (start.SelectedDate is not DateTime first || end.SelectedDate is not DateTime last || first > last)
            { feedback.Text = "Choose both dates in order or swap endpoints."; return; }
            show.IsEnabled = true;
            if (!int.TryParse(units.Text, out int work) || work < 0 || !int.TryParse(capacity.Text, out int rate) || rate < 1)
            { feedback.Text = "Use nonnegative work and a positive daily limit."; return; }
            var excluded = new HashSet<DateTime>();
            foreach (string token in skip.Text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (!DateTime.TryParseExact(token, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                { feedback.Text = "Check excluded date " + token; return; }
                excluded.Add(date);
            }
            var (length, slots, removed) = ReadingCalendarMath.Count(first, last,
                enabled.Select(day => day.IsChecked == true).ToArray(), excluded);
            long spare = (long)slots * rate - work;
            string pace = slots == 0 ? "No available days" :
                $"{work / slots} per day, plus one on {work % slots} days";
            string outcome = spare < 0 ? $"{-spare} units over capacity" : $"{spare} spare units";
            static string Week(DateTime date) => $"{ISOWeek.GetYear(date)}-W{ISOWeek.GetWeekOfYear(date):00}";
            report.Text = FormattableString.Invariant($"{first:yyyy-MM-dd} ({Week(first)}) → {last:yyyy-MM-dd} ({Week(last)})") +
                $"\n{length} calendar days · {slots} available · {removed} extra exclusions" +
                $"\n{work} units · {pace}\nLimit {rate} per day · {outcome}" +
                $"\nMinimum days at that limit · {((long)work + rate - 1) / rate}" +
                (slots > 0 ? $"\nMinimum daily capacity · {((long)work + slots - 1) / slots}" : "");
            int outside = excluded.Count(date => date < first.Date || date > last.Date);
            if (outside > 0) report.Text += $"\n{outside} exclusion(s) outside the selected range.";
            if (slots > 0)
            {
                DateTime availableStart = first.Date, availableEnd = last.Date;
                bool Available(DateTime date) => enabled[(int)date.DayOfWeek].IsChecked == true && !excluded.Contains(date);
                while (!Available(availableStart) && availableStart < last.Date) availableStart = availableStart.AddDays(1);
                while (!Available(availableEnd) && availableEnd > first.Date) availableEnd = availableEnd.AddDays(-1);
                report.Text += FormattableString.Invariant($"\nFirst available · {availableStart:yyyy-MM-dd}\nLast available · {availableEnd:yyyy-MM-dd}");
            }
            if (detailed.IsChecked == true)
            {
                for (int i = 0; i < enabled.Length; i++)
                {
                    if (enabled[i].IsChecked != true) continue;
                    var oneDay = new bool[7];
                    oneDay[i] = true;
                    int count = ReadingCalendarMath.Count(first, last, oneDay, excluded).Slots;
                    report.Text += $"\n{enabled[i].Content} · {count} available";
                }
            }
            feedback.Text = "";
            copy.IsEnabled = true;
        }
        WorkspacePicker.Action(shortcuts, "Swap endpoints", "Refresh", () =>
        {
            var original = start.SelectedDate;
            start.SelectedDate = end.SelectedDate;
            end.SelectedDate = original;
        });
        WorkspacePicker.Action(shortcuts, "Through month end", "Calendar", () =>
        {
            if (start.SelectedDate is DateTime date) end.SelectedDate = new DateTime(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month));
        });
        WorkspacePicker.Action(shortcuts, "Through quarter end", "Calendar", () =>
        {
            if (start.SelectedDate is not DateTime date) return;
            int month = (date.Month + 2) / 3 * 3;
            end.SelectedDate = new DateTime(date.Year, month, DateTime.DaysInMonth(date.Year, month));
        });
        WorkspacePicker.Action(offsets, "Set end by offset", "Forward", () =>
        {
            if (start.SelectedDate is DateTime date && int.TryParse(shift.Text, out int delta) &&
                delta >= -(date - DateTime.MinValue).Days && delta <= (DateTime.MaxValue - date).Days)
                end.SelectedDate = date.AddDays(delta);
            else feedback.Text = "Choose a start and an offset inside the supported calendar.";
        });
        WorkspacePicker.Action(additionalTools, "Start today", "Calendar", () =>
        {
            start.SelectedDate = DateTime.Today;
            if (end.SelectedDate is not DateTime last || last < DateTime.Today) end.SelectedDate = DateTime.Today;
        });
        WorkspacePicker.Action(additionalTools, "Through year end", "Calendar", () =>
        {
            if (start.SelectedDate is DateTime date) end.SelectedDate = new DateTime(date.Year, 12, 31);
        });
        void SetWeekdays(Func<int, bool> predicate)
        {
            for (int i = 0; i < enabled.Length; i++) enabled[i].IsChecked = predicate(i);
            Update();
        }
        WorkspacePicker.Action(additionalTools, "Weekdays", "Calendar", () => SetWeekdays(i => i is > 0 and < 6));
        WorkspacePicker.Action(additionalTools, "Weekends", "Calendar", () => SetWeekdays(i => i is 0 or 6));
        WorkspacePicker.Action(additionalTools, "Every day", "Calendar", () => SetWeekdays(_ => true));
        WorkspacePicker.Action(additionalTools, "Exclude selected calendar date", "Calendar", () =>
        {
            if (calendar.SelectedDate is not DateTime date) { feedback.Text = "Select a date in the parent calendar first."; return; }
            string token = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (skip.Text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Contains(token))
            { feedback.Text = "That date is already excluded."; return; }
            skip.Text = string.IsNullOrWhiteSpace(skip.Text) ? token : skip.Text.TrimEnd() + ", " + token;
        });
        WorkspacePicker.Action(additionalTools, "Clear exclusions", "Close", () => skip.Clear());
        detailed.Click += (_, _) => Update();
        WorkspacePicker.Action(offsets, "Through next available day", "Next", () =>
        {
            if (start.SelectedDate is not DateTime date || !enabled.Any(day => day.IsChecked == true))
            { feedback.Text = "Select a start and at least one weekday."; return; }
            var exceptions = new HashSet<DateTime>();
            foreach (string token in skip.Text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (!DateTime.TryParseExact(token, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var exception))
                { feedback.Text = "Check excluded date " + token; return; }
                exceptions.Add(exception);
            }
            while (date < DateTime.MaxValue.Date)
            {
                date = date.AddDays(1);
                if (enabled[(int)date.DayOfWeek].IsChecked != true || exceptions.Contains(date)) continue;
                end.SelectedDate = date;
                Update();
                return;
            }
            feedback.Text = "No later available date.";
        });
        foreach (var field in new[] { units, capacity, skip }) field.TextChanged += (_, _) => Update();
        foreach (var day in enabled) day.Click += (_, _) => Update();
        foreach (var picker in new[] { start, end })
        {
            picker.SelectedDateChanged += (_, _) => Update();
            picker.DateValidationError += (_, _) => feedback.Text = "Invalid date. Check the date picker before using the estimate.";
        }
        Update();
        WorkspaceDialog.Show(dialog, owner);
    }
}
