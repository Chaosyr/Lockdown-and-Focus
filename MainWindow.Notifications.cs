using System.Windows;
using System.Windows.Controls;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private readonly WorkspaceNotificationInbox notificationInbox = new();
    private bool readingWindowsNotifications;

    /// <summary>Creates explicitly invoked controls; neither receiving nor reading a notification activates a window.</summary>
    private void InitializeNotifications()
    {
        WorkspacePicker.Action(NotificationActions, "Read Windows notifications…", "Refresh", async () => await ReadWindowsNotifications());
        WorkspacePicker.Action(NotificationActions, "Mark read", "Check", () => { notificationInbox.MarkRead(); RefreshNotificationDrawer(); });
        WorkspacePicker.Action(NotificationActions, "Clear inbox", "Delete", () =>
        {
            notificationInbox.Clear();
            NotificationFeedback.Text = "Local inbox cleared. Windows notifications were not deleted.";
            RefreshNotificationDrawer();
        });
        WorkspacePicker.Action(NotificationActions, "Copy selected", "Copy", CopyNotification);
        WorkspacePicker.Action(NotificationActions, "Quiet Windows banners…", "Bell", () =>
            WorkspaceDialog.ShowReport(this, "Quiet Windows banners",
                "In Windows Settings → System → Notifications, enable Do not disturb. Most banners will be retained in Windows Notification Center instead of appearing on screen. Priority notifications and alarms may still appear. Windows notification permissions can be revoked in Settings.\n\nThis workspace does not change Windows settings automatically. Use the Windows settings before starting your focus session."));
        WorkspacePicker.RowMenu(NotificationList, menu => WorkspacePicker.MenuAction(menu, "Copy selected", CopyNotification, glyph: "Copy"));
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
        NotificationDrawer.Width = ActualWidth > 0 ? Math.Min(340, ActualWidth * 0.30) : 340;
        NotificationDrawer.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (open) notificationInbox.MarkRead();
        else notificationInbox.SetWindows(Array.Empty<WorkspaceNotification>());
        RefreshNotificationDrawer();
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
        if (due != FocusReminderKind.None) RefreshNotificationDrawer();
    }

    private void RefreshNotificationDrawer()
    {
        NotificationButton.Content = notificationInbox.Unread > 0 ? $"Notifications ({notificationInbox.Unread})" : "Notifications";
        var entries = notificationInbox.Snapshot();
        NotificationSummary.Text = entries.Length == 0 ? "No notifications in this inbox." : $"{entries.Length} retained · {notificationInbox.Unread} new workspace reminders";
        var selected = NotificationList.SelectedItem as WorkspaceNotification;
        NotificationList.ItemsSource = entries;
        if (selected is not null && entries.Contains(selected)) NotificationList.SelectedItem = selected;
    }

    private void CopyNotification()
    {
        if (NotificationList.SelectedItem is WorkspaceNotification selected)
            WorkspacePicker.CopyText(selected.Heading + Environment.NewLine + selected.Detail + Environment.NewLine + selected.TimeLabel,
                message => NotificationFeedback.Text = message);
    }

    /// <summary>Reads current Windows notifications only after a user request and system consent; never dismisses them or records their contents on disk.</summary>
    private async Task ReadWindowsNotifications()
    {
        if (readingWindowsNotifications || closing) return;
        readingWindowsNotifications = true;
        notificationInbox.SetWindows(Array.Empty<WorkspaceNotification>());
        RefreshNotificationDrawer();
        NotificationFeedback.Text = "Checking Windows notification permission…";
        try
        {
            var listener = UserNotificationListener.Current;
            var access = listener.GetAccessStatus();
            if (access != UserNotificationListenerAccessStatus.Allowed)
                access = await listener.RequestAccessAsync();
            if (closing || NotificationDrawer.Visibility != Visibility.Visible) return;
            if (access != UserNotificationListenerAccessStatus.Allowed)
            {
                NotificationFeedback.Text = "Windows notification access was not granted. This build may require a package declaring the userNotificationListener capability.";
                return;
            }
            var notifications = await listener.GetNotificationsAsync(NotificationKinds.Toast);
            if (closing || NotificationDrawer.Visibility != Visibility.Visible) return;
            if (listener.GetAccessStatus() != UserNotificationListenerAccessStatus.Allowed)
            {
                NotificationFeedback.Text = "Windows notification access was revoked.";
                return;
            }
            var items = new List<WorkspaceNotification>();
            foreach (var notification in notifications.OrderByDescending(item => item.CreationTime).Take(100))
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
            if (!closing && NotificationDrawer.Visibility == Visibility.Visible)
                NotificationFeedback.Text = "Windows notification access unavailable. A supported package and permission may be required. " + exception.Message;
        }
        finally { readingWindowsNotifications = false; }
    }
}
