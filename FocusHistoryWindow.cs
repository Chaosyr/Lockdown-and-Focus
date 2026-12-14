using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>Reviews and deletes explicitly saved local session summaries.</summary>
internal sealed class FocusHistoryWindow : Window
{
    /// <summary>Creates a history viewer without creating new records.</summary>
    /// <param name="store">Local history store.</param>
    /// <param name="current">Current opted-in session, even if a write failed.</param>
    /// <param name="error">Most recent recording diagnostic.</param>
    /// <param name="stopRecording">Revokes current session recording before deletion.</param>
    internal FocusHistoryWindow(FocusLocalStore store, Func<FocusSessionRecord?> current, Func<string?> error, Action stopRecording)
    {
        Title = "Local focus history";
        Width = 840;
        Height = 540;
        MinWidth = 360;
        MinHeight = 280;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = new StackPanel();
        header.Children.Add(new TextBlock { Text = "Session history", FontSize = 24, FontWeight = FontWeights.SemiBold });
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12) };
        header.Children.Add(status);
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);
        var footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        var clear = new Button { Content = "Delete history…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        var close = new Button { Content = "Close", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 0, 4) };
        var refresh = new Button { Content = "Refresh", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        footer.Children.Add(refresh);
        footer.Children.Add(clear);
        footer.Children.Add(close);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        var list = new ListBox { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        root.Children.Add(list);

        void Refresh()
        {
            try
            {
                var (records, skipped) = store.Read();
                var live = current();
                var visible = records.Where(record => record.Id != live?.Id).ToList();
                if (live is not null) visible.Insert(0, live);
                list.ItemsSource = visible.Select(record =>
                    $"{record.Task} · {record.Ended.ToLocalTime():g}\n" +
                    $"Elapsed {TimeSpan.FromSeconds(record.ElapsedSeconds):g} · Breaks {record.BreakCount} ({TimeSpan.FromSeconds(record.BreakSeconds):g})\n" +
                     $"Progress {record.Completed}/{record.Target} {record.Unit} · Checklist {record.CompletedSteps}/{record.Steps} · {record.DisplayOutcome(record.Id == live?.Id ? true : record.Outcome == FocusSessionRecord.InProgress ? record.OwnerAlive() : null)}").ToArray();
                status.Text = $"{records.Length} saved summaries (up to 200 shown). {skipped} unreadable files skipped. History stays on this device." +
                    (live is null ? "" : "\nCurrent session displayed live; saved checkpoints are updated every 30 seconds.") +
                    (error() is { } problem ? "\n" + problem : "") +
                    (visible.Count == 0 ? "\nNo recorded sessions yet. Enable recording under Focus tools > Breaks & history." : "");
            }
            catch (Exception exception)
            {
                status.Text = "Could not read history: " + exception.Message;
            }
        }
        clear.Click += (_, _) =>
        {
            if (!FocusDialog.Confirm(this, "Delete all stored session summaries and stop recording the current session? Reusable checklists will remain. Future-session recording preference is unchanged.", "Delete local history"))
                return;
            try { stopRecording(); store.ClearHistory(); Refresh(); }
            catch (Exception exception) { status.Text = "Could not delete history: " + exception.Message; }
        };
        refresh.Click += (_, _) => Refresh();
        var refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        refreshTimer.Tick += (_, _) => Refresh();
        Closed += (_, _) => refreshTimer.Stop();
        close.Click += (_, _) => Close();
        Content = root;
        Refresh();
        refreshTimer.Start();
    }
}
