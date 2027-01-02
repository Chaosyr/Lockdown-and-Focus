using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private readonly WorkspaceNotificationInbox notificationInbox = new();
    private bool readingWindowsNotifications;
    private long notificationDrawerGeneration;
    private bool resettingNotificationFilters;
    private Button? notificationReadButton, notificationMarkReadButton, notificationCopyButton, notificationResetButton, notificationDiscardButton, notificationSelectedButton;
    private WorkspaceNotification[] displayedNotifications = Array.Empty<WorkspaceNotification>();
    private Button? notificationClearSearchButton;
    private string? notificationSenderFilter;
    private bool notificationWithBodyOnly;
    private bool notificationWithoutBodyOnly, notificationMatchCase, notificationPhrase, notificationExcludeSender;
    private NotificationSearchField notificationSearchField;
    private DateTime? notificationLocalDay;
    private TimeSpan? notificationAge;
    private string? notificationTitleFilter;

    /// <summary>Whether any transient advanced projection filter is active.</summary>
    private bool AdvancedNotificationFilters => notificationSearchField != NotificationSearchField.All || notificationMatchCase ||
        notificationPhrase || notificationWithoutBodyOnly || notificationExcludeSender || notificationLocalDay.HasValue ||
        notificationAge.HasValue || notificationTitleFilter is not null;

    /// <summary>Clears advanced filters without affecting the inbox or unread counts.</summary>
    private void ClearAdvancedNotificationFilters()
    {
        notificationSearchField = NotificationSearchField.All;
        notificationMatchCase = notificationPhrase = notificationWithoutBodyOnly = notificationExcludeSender = false;
        notificationLocalDay = null;
        notificationAge = null;
        notificationTitleFilter = null;
    }

    /// <summary>Creates explicitly invoked controls; neither receiving nor reading a notification activates a window.</summary>
    private void InitializeNotifications()
    {
        notificationReadButton = WorkspacePicker.Action(NotificationActions, "Read Windows…", "Refresh", async () => await ReadWindowsNotifications());
        notificationMarkReadButton = WorkspacePicker.Action(NotificationActions, "Mark read", "Check", () => { notificationInbox.MarkRead(); RefreshNotificationDrawer(); });
        notificationCopyButton = WorkspacePicker.Action(NotificationActions, "Copy visible", "Copy", CopyVisibleNotifications);
        notificationResetButton = WorkspacePicker.Action(NotificationActions, "Reset filters", "Refresh", ResetNotificationFilters);
        notificationSelectedButton = WorkspacePicker.Action(NotificationActions, "Copy selected", "Copy", CopyNotification);
        notificationDiscardButton = WorkspacePicker.Action(NotificationActions, "Discard Windows snapshot", "Close", () =>
        {
            notificationDrawerGeneration++;
            notificationInbox.SetWindows(Array.Empty<WorkspaceNotification>());
            NotificationFeedback.Text = "Windows snapshot discarded. Windows Notification Center is unchanged.";
            RefreshNotificationDrawer();
        });
        notificationClearSearchButton = WorkspacePicker.Action(NotificationActions, "Clear search", "Close", () =>
        {
            NotificationSearch.Clear();
            NotificationSearch.Focus();
        });
        var more = WorkspacePicker.Action(NotificationActions, "More…", "Menu", () => { });
        more.ContextMenu = new ContextMenu();
        more.ContextMenu.Items.Add(new MenuItem { Header = "Notification actions", IsEnabled = false });
        more.Click += (_, _) =>
        {
            var menu = more.ContextMenu;
            menu.Items.Clear();
            WorkspacePicker.MenuAction(menu, "Copy selected", CopyNotification, NotificationList.SelectedItem is WorkspaceNotification, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy selected message only", CopyNotificationBody, NotificationList.SelectedItem is WorkspaceNotification, "Copy");
            AddNotificationReviewActions(menu);
            WorkspacePicker.MenuAction(menu, "Reset filters", ResetNotificationFilters, glyph: "Refresh");
            menu.Items.Add(new Separator());
            WorkspacePicker.MenuAction(menu, "Quiet Windows banners…", () =>
                WorkspaceDialog.ShowReport(this, "Quiet Windows banners",
                    "In Windows Settings → System → Notifications, enable Do not disturb. Most banners will be retained in Windows Notification Center. Priority notifications and alarms may still appear. Windows notification permissions can be revoked in Settings.\n\nThe workspace does not change Windows settings automatically."), glyph: "Bell");
            WorkspacePicker.MenuAction(menu, "Clear local inbox…", () =>
            {
                if (!FocusDialog.Confirm(this, "Clear the local notification inbox? Windows notifications will not be deleted.", "Clear inbox")) return;
                notificationInbox.ClearLocal();
                NotificationFeedback.Text = "Local inbox cleared. Windows notifications were not deleted.";
                RefreshNotificationDrawer();
            }, notificationInbox.Snapshot().Any(item => !item.IsWindows), "Delete");
            menu.PlacementTarget = more;
            menu.IsOpen = true;
        };
        NotificationSearch.TextChanged += (_, _) => { if (!resettingNotificationFilters) RefreshNotificationDrawer(); };
        NotificationSource.SelectionChanged += (_, _) => { if (!resettingNotificationFilters) RefreshNotificationDrawer(); };
        NotificationSort.SelectionChanged += (_, _) => { if (!resettingNotificationFilters) RefreshNotificationDrawer(); };
        NotificationList.SelectionChanged += (_, _) =>
        {
            if (notificationSelectedButton is not null)
                notificationSelectedButton.IsEnabled = NotificationList.SelectedItem is WorkspaceNotification;
            if (!resettingNotificationFilters)
                NotificationFeedback.Text = "";
        };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(NotificationSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        NotificationDrawer.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                NotificationSearch.Focus();
                NotificationSearch.SelectAll();
                args.Handled = true;
            }
        };
        WorkspacePicker.EnableActionArrows(NotificationDrawer);
        NotificationSearch.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape && NotificationSearch.Text.Length > 0)
            {
                NotificationSearch.Clear();
                args.Handled = true;
            }
            else if (Keyboard.Modifiers == ModifierKeys.None && (args.Key == Key.Down || args.Key == Key.Enter))
            {
                WorkspacePicker.FocusResults(NotificationList);
                args.Handled = true;
            }
        };
        WorkspacePicker.RowMenu(NotificationList, menu =>
        {
            WorkspacePicker.MenuAction(menu, "Copy selected", CopyNotification, NotificationList.SelectedItem is WorkspaceNotification, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy message only", CopyNotificationBody, NotificationList.SelectedItem is WorkspaceNotification, "Copy");
            menu.Items.Add(new Separator());
            AddNotificationReviewActions(menu);
        });
        NotificationList.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && NotificationList.SelectedItem is WorkspaceNotification)
            { CopyNotification(); args.Handled = true; }
            else if (Keyboard.Modifiers == ModifierKeys.None && args.Key == Key.Up && NotificationList.SelectedIndex == 0)
            { NotificationSearch.Focus(); args.Handled = true; }
            else if (args.Key == Key.Escape && NotificationSearch.Text.Length > 0)
            { NotificationSearch.Clear(); NotificationSearch.Focus(); args.Handled = true; }
        };
        RefreshNotificationDrawer();
    }

    private void Notification_Click(object sender, RoutedEventArgs e) => ToggleNotificationDrawer();

    /// <summary>Reflows the workspace only on explicit request; does not cover or activate a foreign window.</summary>
    private void ToggleNotificationDrawer()
    {
        if (closing) return;
        bool open = NotificationDrawer.Visibility != Visibility.Visible;
        if (open && ActualWidth > 0 && ActualWidth < 740)
        {
            WorkspaceDialog.ShowReport(this, "Notification inbox",
                string.Join(Environment.NewLine + Environment.NewLine, notificationInbox.Snapshot().Select(item => item.Heading + Environment.NewLine + item.Detail + Environment.NewLine + item.TimeLabel)) +
                "\n\nWiden the workspace to use the interactive drawer.");
            notificationInbox.MarkRead();
            RefreshNotificationDrawer();
            return;
        }
        notificationDrawerGeneration++;
        NotificationDrawer.Width = ActualWidth > 0 ? Math.Min(390, ActualWidth * 0.35) : 340;
        NotificationDrawer.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (open) notificationInbox.MarkRead();
        else
        {
            notificationInbox.SetWindows(Array.Empty<WorkspaceNotification>());
            notificationSenderFilter = null;
            notificationWithBodyOnly = false;
            ClearAdvancedNotificationFilters();
            NotificationFeedback.Text = "";
        }
        RefreshNotificationDrawer();
        if (open) NotificationSearch.Focus();
        else NotificationButton.Focus();
    }

    /// <summary>Records newly due voluntary reminders without interrupting the current task.</summary>
    private void RecordReminderNotifications(FocusReminderKind due)
    {
        void Add(FocusReminderKind kind, string title, string detail)
        {
            if (due.HasFlag(kind)) notificationInbox.Add(new WorkspaceNotification("Workspace", title, detail, DateTimeOffset.Now));
        }
        Add(FocusReminderKind.CheckIn, "Check-in due", "Review your progress when ready.");
        Add(FocusReminderKind.BreakSuggested, "Optional break", "You can take a break whenever ready.");
        Add(FocusReminderKind.BreakElapsed, "Break elapsed", "Resume when you are ready.");
        Add(FocusReminderKind.SprintElapsed, "Sprint elapsed", "Continue or take a break whenever ready.");
        Add(FocusReminderKind.Intention, "Intention reminder", "Review your current intention when ready.");
        if (due != FocusReminderKind.None) RefreshNotificationDrawer();
    }

    private void RefreshNotificationDrawer()
    {
        NotificationButton.Content = notificationInbox.Unread > 0 ? $"Notifications ({notificationInbox.Unread})" : "Notifications";
        var all = notificationInbox.Snapshot();
        bool? source = NotificationSource.SelectedIndex switch { 1 => false, 2 => true, _ => null };
        DateTimeOffset now = DateTimeOffset.Now;
        var filtered = WorkspaceNotificationInbox.Filter(all, NotificationSearch.Text, source, notificationSearchField, notificationMatchCase, notificationPhrase)
            .Where(item => (notificationSenderFilter is null || (string.Equals(item.Source, notificationSenderFilter, StringComparison.OrdinalIgnoreCase) != notificationExcludeSender)) &&
                (!notificationWithBodyOnly || !string.IsNullOrWhiteSpace(item.Body)) &&
                (!notificationWithoutBodyOnly || string.IsNullOrWhiteSpace(item.Body)) &&
                (notificationTitleFilter is null || string.Equals(item.Title, notificationTitleFilter, StringComparison.OrdinalIgnoreCase)) &&
                (!notificationLocalDay.HasValue || item.Time.ToLocalTime().Date == notificationLocalDay.Value) &&
                (!notificationAge.HasValue || item.Time >= now - notificationAge.Value)).ToArray();
        var entries = WorkspaceNotificationInbox.Sort(filtered, NotificationSort.SelectedIndex);
        NotificationSummary.Text = all.Length == 0 ? "No notifications in this inbox." :
            $"{entries.Length} of {all.Length} retained · {notificationInbox.Unread} new workspace reminders" +
            (entries.Length == 0 ? " · No matching notifications" : "");
        NotificationSourcesSummary.Text = $"{all.Count(item => !item.IsWindows)} workspace · {all.Count(item => item.IsWindows)} Windows snapshot" +
            (notificationSenderFilter is null ? "" : $" · {(notificationExcludeSender ? "Exclude" : "Sender")}: {notificationSenderFilter}") +
            (notificationWithBodyOnly ? " · Messages with body only" : "") +
            (notificationWithoutBodyOnly ? " · Empty messages only" : "") +
            (notificationSearchField == NotificationSearchField.All ? "" : $" · Search {notificationSearchField}") +
            (notificationMatchCase ? " · Match case" : "") + (notificationPhrase ? " · Exact phrase" : "") +
            (notificationTitleFilter is null ? "" : $" · Title: {notificationTitleFilter}") +
            (notificationLocalDay.HasValue ? $" · {notificationLocalDay.Value:d}" : "") +
            (notificationAge.HasValue ? $" · Last {notificationAge.Value.TotalHours:g} h" : "");
        if (notificationClearSearchButton is not null)
            notificationClearSearchButton.IsEnabled = NotificationSearch.Text.Length > 0;
        if (notificationReadButton is not null) notificationReadButton.IsEnabled = !readingWindowsNotifications;
        if (notificationMarkReadButton is not null) notificationMarkReadButton.IsEnabled = notificationInbox.Unread > 0;
        if (notificationCopyButton is not null) notificationCopyButton.IsEnabled = entries.Length > 0;
        if (notificationResetButton is not null) notificationResetButton.IsEnabled = NotificationSearch.Text.Length > 0 || NotificationSource.SelectedIndex != 0 || NotificationSort.SelectedIndex != 0 ||
            notificationSenderFilter is not null || notificationWithBodyOnly || AdvancedNotificationFilters;
        if (notificationDiscardButton is not null) notificationDiscardButton.IsEnabled = readingWindowsNotifications || all.Any(item => item.IsWindows);
        if (!displayedNotifications.SequenceEqual(entries))
        {
            var selected = NotificationList.SelectedItem as WorkspaceNotification;
            displayedNotifications = entries;
            string feedback = NotificationFeedback.Text;
            NotificationList.ItemsSource = entries;
            if (selected is not null && entries.Contains(selected)) NotificationList.SelectedItem = selected;
            NotificationFeedback.Text = feedback;
        }
        if (notificationSelectedButton is not null) notificationSelectedButton.IsEnabled = NotificationList.SelectedItem is WorkspaceNotification;
    }

    /// <summary>Provides explicitly invoked notification review and copying commands; no command launches or dismisses an external notification.</summary>
    /// <param name="menu">The currently opening menu, populated from its current selection and projection.</param>
    private void AddNotificationReviewActions(ContextMenu menu)
    {
        WorkspaceNotification? selected = NotificationList.SelectedItem as WorkspaceNotification;
        WorkspaceNotification[] visible = displayedNotifications;
        void Copy(string value) => WorkspacePicker.CopyText(value, message => NotificationFeedback.Text = message);
        void SelectBoundary(bool last)
        {
            if (NotificationList.Items.Count == 0)
                return;
            NotificationList.SelectedIndex = last ? NotificationList.Items.Count - 1 : 0;
            WorkspacePicker.FocusResults(NotificationList);
        }

        WorkspacePicker.MenuAction(menu, "Jump to first result", () => SelectBoundary(false), visible.Length > 0, "Search");
        WorkspacePicker.MenuAction(menu, "Jump to last result", () => SelectBoundary(true), visible.Length > 0, "Search");
        WorkspacePicker.MenuAction(menu, "Read selected in full…", () =>
        {
            if (selected is not null)
                WorkspaceDialog.ShowReport(this, selected.Heading, selected.Detail + Environment.NewLine + Environment.NewLine + selected.TimeLabel);
        }, selected is not null, "Note");
        WorkspacePicker.MenuAction(menu, "Copy selected sender", () => { if (selected is not null) Copy(selected.Source); }, selected is not null, "Copy");
        WorkspacePicker.MenuAction(menu, "Copy selected title", () => { if (selected is not null) Copy(selected.Title); }, selected is not null, "Copy");
        WorkspacePicker.MenuAction(menu, "Copy selected timestamp (ISO)", () =>
        {
            if (selected is not null)
                Copy(selected.Time.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
        }, selected is not null, "Copy");
        WorkspacePicker.MenuAction(menu, "Copy visible titles", () => Copy(string.Join(Environment.NewLine, visible.Select(item => item.Title))),
            visible.Length > 0, "Copy");
        WorkspacePicker.MenuAction(menu, "Copy visible messages only", () => Copy(string.Join(Environment.NewLine + Environment.NewLine, visible.Select(item => item.Body))),
            visible.Any(item => !string.IsNullOrWhiteSpace(item.Body)), "Copy");
        WorkspacePicker.MenuAction(menu, "Copy visible sender names", () => Copy(string.Join(Environment.NewLine,
            visible.Select(item => item.Source).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(source => source, StringComparer.OrdinalIgnoreCase))),
            visible.Length > 0, "Copy");
        WorkspacePicker.MenuAction(menu, "Copy result summary", () => Copy(NotificationSummary.Text + Environment.NewLine + NotificationSourcesSummary.Text),
            visible.Length > 0, "Copy");
        menu.Items.Add(new Separator());
        WorkspacePicker.MenuAction(menu, "Filter by selected sender", () =>
        {
            if (selected is null)
                return;
            notificationSenderFilter = selected.Source;
            notificationExcludeSender = false;
            RefreshNotificationDrawer();
        }, selected is not null, "Search");
        WorkspacePicker.MenuAction(menu, "Clear sender filter", () =>
        {
            notificationSenderFilter = null;
            notificationExcludeSender = false;
            RefreshNotificationDrawer();
        }, notificationSenderFilter is not null, "Close");
        WorkspacePicker.MenuAction(menu, notificationWithBodyOnly ? "Include notifications without message bodies" : "Only notifications with message bodies", () =>
        {
            notificationWithBodyOnly = !notificationWithBodyOnly;
            notificationWithoutBodyOnly = false;
            RefreshNotificationDrawer();
        }, true, "Search");
        var advanced = new MenuItem { Header = "Advanced filters" };
        menu.Items.Add(advanced);
        var fields = new MenuItem { Header = "Search field" };
        advanced.Items.Add(fields);
        foreach (var field in Enum.GetValues<NotificationSearchField>())
            WorkspacePicker.MenuAction(fields, (notificationSearchField == field ? "✓ " : "") + field, () =>
            { notificationSearchField = field; RefreshNotificationDrawer(); }, glyph: "Search");
        WorkspacePicker.MenuAction(advanced, notificationMatchCase ? "Ignore capitalization" : "Match capitalization", () =>
        { notificationMatchCase = !notificationMatchCase; RefreshNotificationDrawer(); });
        WorkspacePicker.MenuAction(advanced, notificationPhrase ? "Match separate words" : "Match exact phrase", () =>
        { notificationPhrase = !notificationPhrase; RefreshNotificationDrawer(); });
        WorkspacePicker.MenuAction(advanced, notificationWithoutBodyOnly ? "Include messages with text" : "Only empty messages", () =>
        { notificationWithoutBodyOnly = !notificationWithoutBodyOnly; notificationWithBodyOnly = false; RefreshNotificationDrawer(); });
        WorkspacePicker.MenuAction(advanced, "Exclude selected sender", () =>
        { if (selected is null) return; notificationSenderFilter = selected.Source; notificationExcludeSender = true; RefreshNotificationDrawer(); }, selected is not null);
        WorkspacePicker.MenuAction(advanced, "Match selected title exactly", () =>
        { if (selected is null) return; notificationTitleFilter = selected.Title; RefreshNotificationDrawer(); }, selected is not null);
        WorkspacePicker.MenuAction(advanced, "Filter to selected source type", () =>
        { if (selected is not null) NotificationSource.SelectedIndex = selected.IsWindows ? 2 : 1; }, selected is not null);
        var dates = new MenuItem { Header = "Time range" };
        advanced.Items.Add(dates);
        void SetTime(DateTime? day, TimeSpan? age)
        { notificationLocalDay = day; notificationAge = age; RefreshNotificationDrawer(); }
        WorkspacePicker.MenuAction(dates, "Today", () => SetTime(DateTime.Today, null));
        WorkspacePicker.MenuAction(dates, "Last hour", () => SetTime(null, TimeSpan.FromHours(1)));
        WorkspacePicker.MenuAction(dates, "Last 24 hours", () => SetTime(null, TimeSpan.FromHours(24)));
        WorkspacePicker.MenuAction(dates, "Selected notification's day", () =>
        { if (selected is not null) SetTime(selected.Time.ToLocalTime().Date, null); }, selected is not null);
        WorkspacePicker.MenuAction(dates, "All dates", () => SetTime(null, null));
        WorkspacePicker.MenuAction(advanced, "Clear advanced filters", () =>
        { if (notificationExcludeSender) notificationSenderFilter = null; ClearAdvancedNotificationFilters(); RefreshNotificationDrawer(); }, AdvancedNotificationFilters);
        var review = new MenuItem { Header = "Review and export" };
        menu.Items.Add(review);
        WorkspacePicker.MenuAction(review, "Clear selection", () => NotificationList.SelectedIndex = -1, selected is not null);
        void NextFromSender(int direction)
        {
            if (selected is null) return;
            int index = Array.IndexOf(visible, selected);
            for (int i = index + direction; i >= 0 && i < visible.Length; i += direction)
                if (string.Equals(visible[i].Source, selected.Source, StringComparison.OrdinalIgnoreCase))
                { NotificationList.SelectedIndex = i; WorkspacePicker.FocusResults(NotificationList); return; }
            NotificationFeedback.Text = "No further visible notification from this sender.";
        }
        WorkspacePicker.MenuAction(review, "Previous from this sender", () => NextFromSender(-1), selected is not null);
        WorkspacePicker.MenuAction(review, "Next from this sender", () => NextFromSender(1), selected is not null);
        WorkspacePicker.MenuAction(review, "Copy visible timestamps (ISO)", () => Copy(string.Join(Environment.NewLine,
            visible.Select(item => item.Time.ToString("O", System.Globalization.CultureInfo.InvariantCulture)))), visible.Length > 0, "Copy");
        WorkspacePicker.MenuAction(review, "Copy visible sender counts", () => Copy(string.Join(Environment.NewLine,
            visible.GroupBy(item => item.Source, StringComparer.OrdinalIgnoreCase).OrderByDescending(group => group.Count())
                .Select(group => $"{group.Key}: {group.Count()}"))), visible.Length > 0, "Copy");
        WorkspacePicker.MenuAction(review, "Copy visible table (tab-separated text)", () =>
        {
            static string Cell(string value)
            {
                string cell = value.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
                string trimmed = cell.TrimStart();
                return trimmed.Length > 0 && "=+-@".Contains(trimmed[0]) ? "'" + cell : cell;
            }
            Copy("Time\tSource\tTitle\tMessage" + Environment.NewLine + string.Join(Environment.NewLine, visible.Select(item =>
                string.Join("\t", item.Time.ToString("O", System.Globalization.CultureInfo.InvariantCulture), Cell(item.Source), Cell(item.Title), Cell(item.Body)))));
        }, visible.Length > 0, "Copy");
    }

    /// <summary>Resets the local inbox projection in one operation without deleting entries.</summary>
    private void ResetNotificationFilters()
    {
        resettingNotificationFilters = true;
        try
        {
            NotificationSearch.Clear();
            NotificationSource.SelectedIndex = 0;
            NotificationSort.SelectedIndex = 0;
            notificationSenderFilter = null;
            notificationWithBodyOnly = false;
            ClearAdvancedNotificationFilters();
        }
        finally { resettingNotificationFilters = false; }
        RefreshNotificationDrawer();
        NotificationSearch.Focus();
    }

    /// <summary>Copies only the notifications in the current visible projection.</summary>
    private void CopyVisibleNotifications()
    {
        if (displayedNotifications.Length == 0) { NotificationFeedback.Text = "No matching notifications to copy."; return; }
        WorkspacePicker.CopyText(string.Join(Environment.NewLine + Environment.NewLine, displayedNotifications.Select(item =>
            item.Heading + Environment.NewLine + item.Detail + Environment.NewLine + item.TimeLabel)), message => NotificationFeedback.Text = message);
    }

    private void CopyNotification()
    {
        if (NotificationList.SelectedItem is WorkspaceNotification selected)
            WorkspacePicker.CopyText(selected.Heading + Environment.NewLine + selected.Detail + Environment.NewLine + selected.TimeLabel,
                message => NotificationFeedback.Text = message);
    }

    /// <summary>Copies only the selected message body, without sender or timestamp.</summary>
    private void CopyNotificationBody()
    {
        if (NotificationList.SelectedItem is WorkspaceNotification selected)
            WorkspacePicker.CopyText(selected.Detail, message => NotificationFeedback.Text = message);
    }

    /// <summary>Reads current Windows notifications only after a user request and system consent; never dismisses them or records their contents on disk.</summary>
    private async Task ReadWindowsNotifications()
    {
        if (readingWindowsNotifications || closing) return;
        readingWindowsNotifications = true;
        long generation = notificationDrawerGeneration;
        notificationInbox.SetWindows(Array.Empty<WorkspaceNotification>());
        RefreshNotificationDrawer();
        NotificationFeedback.Text = "Checking Windows notification permission…";
        try
        {
            var listener = UserNotificationListener.Current;
            var access = listener.GetAccessStatus();
            if (access != UserNotificationListenerAccessStatus.Allowed)
                access = await listener.RequestAccessAsync();
            if (closing || generation != notificationDrawerGeneration || NotificationDrawer.Visibility != Visibility.Visible) return;
            if (access != UserNotificationListenerAccessStatus.Allowed)
            {
                NotificationFeedback.Text = "Windows notification access was not granted. This build may require a package declaring the userNotificationListener capability.";
                return;
            }
            var notifications = await listener.GetNotificationsAsync(NotificationKinds.Toast);
            if (closing || generation != notificationDrawerGeneration || NotificationDrawer.Visibility != Visibility.Visible) return;
            if (listener.GetAccessStatus() != UserNotificationListenerAccessStatus.Allowed)
            {
                NotificationFeedback.Text = "Windows notification access was revoked.";
                return;
            }
            var items = new List<WorkspaceNotification>();
            foreach (var notification in notifications.OrderByDescending(item => item.CreationTime))
            {
                try
                {
                    var binding = notification.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
                    if (binding is null) continue;
                    var lines = binding.GetTextElements().Select(item => item.Text).Where(value => !string.IsNullOrWhiteSpace(value)).ToArray();
                    items.Add(new WorkspaceNotification(notification.AppInfo.DisplayInfo.DisplayName, lines.FirstOrDefault() ?? "Notification",
                        string.Join(Environment.NewLine, lines.Skip(1)), notification.CreationTime, true));
                }
                catch { /* One unavailable sender must not hide the remaining snapshot. */ }
            }
            notificationInbox.SetWindows(items);
            NotificationFeedback.Text = $"{items.Count} Windows notifications read. They remain in Windows Notification Center.";
            RefreshNotificationDrawer();
        }
        catch (Exception exception)
        {
            if (!closing && generation == notificationDrawerGeneration && NotificationDrawer.Visibility == Visibility.Visible)
                NotificationFeedback.Text = "Windows notification access unavailable. A supported package and permission may be required. " + exception.Message;
        }
        finally
        {
            readingWindowsNotifications = false;
            if (!closing) RefreshNotificationDrawer();
        }
    }
}
