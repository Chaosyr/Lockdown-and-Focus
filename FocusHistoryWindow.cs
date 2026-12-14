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
        header.Children.Add(WorkspaceDialog.Heading("Session history", "History", "Locally recorded sessions only."));
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12) };
        var totals = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0) };
        header.Children.Add(totals);
        header.Children.Add(status);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        var clear = new Button { Content = "Delete history…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        WorkspaceIcons.SetGlyph(clear, "Close");
        var close = new Button { Content = "Close", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 0, 4) };
        WorkspaceIcons.SetGlyph(close, "Close");
        var refresh = new Button { Content = "Refresh", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        WorkspaceIcons.SetGlyph(refresh, "Refresh");
        footer.Children.Add(refresh);
        footer.Children.Add(clear);
        footer.Children.Add(close);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        var list = new ListBox { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        WorkspaceDialog.WrapList(list);
        root.Children.Add(WorkspaceDialog.Surface(list, 4));

        void Refresh()
        {
            try
            {
                var (records, skipped) = store.ReadAll();
                var live = current();
                var merged = FocusHistoryTotals.Merge(records, live);
                var visible = merged.Take(200).ToArray();
                var total = FocusHistoryTotals.Calculate(merged);
                totals.Text = $"Recorded elapsed: {FocusHistoryTotals.FormatDuration(total.ElapsedSeconds)} · Non-break: {FocusHistoryTotals.FormatDuration(total.NonBreakSeconds)} · Breaks: {FocusHistoryTotals.FormatDuration(total.BreakSeconds)}";
                list.ItemsSource = visible.Select(record =>
                    $"{record.Task} · Started {record.Started.ToLocalTime():g}\n" +
                    $"{(record.Id == live?.Id ? "Current" : record.Outcome == FocusSessionRecord.InProgress ? "Last checkpoint" : "Ended")} {record.Ended.ToLocalTime():g}\n" +
                    $"Elapsed {FocusHistoryTotals.FormatDuration(record.ElapsedSeconds)} · Breaks {record.BreakCount} ({FocusHistoryTotals.FormatDuration(record.BreakSeconds)})\n" +
                    $"Progress {record.Completed}/{record.Target} {record.Unit} · Checklist {record.CompletedSteps}/{record.Steps} · {record.DisplayOutcome(record.Id == live?.Id ? true : record.Outcome == FocusSessionRecord.InProgress ? record.OwnerAlive() : null)}").ToArray();
                int savedCount = records.Select(record => record.Id).Distinct().Count();
                status.Text = $"{savedCount} saved sessions; {visible.Length} of {merged.Length} recorded sessions shown. {skipped} unreadable files skipped. History stays on this device." +
                    "\nTotals include all readable recorded sessions, not time between sessions or unrecorded activity." +
                    (live is null ? "" : "\nCurrent session included once; saved checkpoints are updated every 30 seconds.") +
                    (error() is { } problem ? "\n" + problem : "") +
                    (visible.Length == 0 ? "\nNo recorded sessions yet. Enable recording under Focus tools > Breaks & history." : "");
            }
            catch (Exception exception)
            {
                totals.Text = "Recorded totals unavailable.";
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
