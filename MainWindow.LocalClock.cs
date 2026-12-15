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
            "\nClick for details; right-click for options.";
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
    private void LocalClock_Click(object sender, RoutedEventArgs e) => ShowLocalClockDetails();
}
