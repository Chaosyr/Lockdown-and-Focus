using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>Reviews and deletes explicitly saved local session summaries.</summary>
internal sealed class FocusHistoryWindow : Window
{
    /// <summary>Stable history identity and displayed text for selection-preserving refreshes.</summary>
    private sealed record HistoryRow(Guid Id, string Title, string Detail);
    /// <summary>Creates a history viewer without creating new records.</summary>
    /// <param name="store">Local history store.</param>
    /// <param name="current">Current opted-in session, even if a write failed.</param>
    /// <param name="error">Most recent recording diagnostic.</param>
    /// <param name="stopRecording">Revokes current session recording before deletion.</param>
    internal FocusHistoryWindow(FocusLocalStore store, Func<FocusSessionRecord?> current, Func<string?> error, Action stopRecording)
    {
        Title = "Local focus history";
        Width = 840;
        Height = 660;
        MinWidth = 360;
        MinHeight = 420;
        MaxHeight = SystemParameters.WorkArea.Height;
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
        var list = new ListBox();
        System.Windows.Automation.AutomationProperties.SetName(list, "Recorded session results");
        WorkspacePicker.Describe(list, nameof(HistoryRow.Title), nameof(HistoryRow.Detail));
        var search = WorkspacePicker.Search(header, "Filter by task or outcome", list);
        var state = new ComboBox { ItemsSource = new[] { "All records", "In-progress checkpoints", "Finalized records" }, SelectedIndex = 0 };
        System.Windows.Automation.AutomationProperties.SetName(state, "History state");
        var filters = new WrapPanel();
        var statePanel = new StackPanel { Margin = new Thickness(0, 0, 8, 0), MinWidth = 170 };
        statePanel.Children.Add(new Label { Content = "Record state", Target = state });
        statePanel.Children.Add(state);
        filters.Children.Add(statePanel);
        var sort = new ComboBox { ItemsSource = new[] { "Newest first", "Oldest first", "Longest elapsed", "Task name" }, SelectedIndex = 0 };
        var sortPanel = new StackPanel { MinWidth = 150 };
        sortPanel.Children.Add(new Label { Content = "Sort records", Target = sort });
        sortPanel.Children.Add(sort);
        filters.Children.Add(sortPanel);
        header.Children.Add(filters);
        var autoRefresh = new CheckBox { Content = "Automatically refresh every 5 seconds", IsChecked = true, Margin = new Thickness(0, 4, 0, 4) };
        header.Children.Add(autoRefresh);
        var pageLabel = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 8, 4) };
        var firstPage = new Button { Content = "First page", Padding = WorkspaceDialog.ButtonPadding };
        var lastPage = new Button { Content = "Last page", Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(firstPage, "Back");
        WorkspaceIcons.SetGlyph(lastPage, "Forward");
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        var clear = new Button { Content = "Delete history…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        WorkspaceIcons.SetGlyph(clear, "Delete");
        var close = new Button { Content = "Close", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 0, 4) };
        WorkspaceIcons.SetGlyph(close, "Close");
        var refresh = new Button { Content = "Refresh", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        WorkspaceIcons.SetGlyph(refresh, "Refresh");
        int page = 0;
        const int pageSize = 50;
        var previous = new Button { Content = "Previous page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        var next = new Button { Content = "Next page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        WorkspaceIcons.SetGlyph(previous, "Back");
        WorkspaceIcons.SetGlyph(next, "Forward");
        footer.Children.Add(firstPage);
        footer.Children.Add(previous);
        footer.Children.Add(pageLabel);
        footer.Children.Add(next);
        footer.Children.Add(lastPage);
        footer.Children.Add(refresh);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        var copy = WorkspacePicker.Action(footer, "Copy selected", "Copy", () =>
        {
            if (list.SelectedItem is HistoryRow selectedRow)
                WorkspacePicker.CopyText(selectedRow.Title + Environment.NewLine + selectedRow.Detail, message => feedback.Text = message);
        });
        copy.IsEnabled = false;
        list.SelectionChanged += (_, _) => copy.IsEnabled = list.SelectedItem is HistoryRow;
        footer.Children.Add(clear);
        footer.Children.Add(close);
        var footerPanel = new StackPanel();
        footerPanel.Children.Add(feedback);
        footerPanel.Children.Add(footer);
        root.Children.Add(WorkspaceDialog.Band(footerPanel, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));

        FocusSessionRecord[] merged = Array.Empty<FocusSessionRecord>();
        FocusSessionRecord[] matchingRecords = Array.Empty<FocusSessionRecord>();
        Guid? liveId = null;
        bool resetting = false;
        var reset = WorkspacePicker.Action(footer, "Reset filters", "Refresh", () =>
        {
            resetting = true;
            try { search.Clear(); state.SelectedIndex = 0; sort.SelectedIndex = 0; }
            finally { resetting = false; }
            page = 0; Render(); search.Focus();
        });
        var copyMatching = WorkspacePicker.Action(footer, "Copy matching summaries", "Copy", () =>
            WorkspacePicker.CopyText(string.Join(Environment.NewLine + Environment.NewLine, matchingRecords.Select(record =>
                $"{record.Task} · {record.Started.ToLocalTime():g} · {record.DisplayOutcome(record.Id == liveId ? true : record.Outcome == FocusSessionRecord.InProgress ? record.OwnerAlive() : null)} · Elapsed {FocusHistoryTotals.FormatDuration(record.ElapsedSeconds)} · Breaks {FocusHistoryTotals.FormatDuration(record.BreakSeconds)}")),
                message => feedback.Text = message));
        footer.Children.Remove(clear);
        footer.Children.Remove(close);
        footer.Children.Add(clear);
        footer.Children.Add(close);
        int skipped = 0, savedCount = 0;
        string? readError = null;
        void Render()
        {
            var selected = (list.SelectedItem as HistoryRow)?.Id;
            var matching = merged.Where(record => FocusDashboardTools.HistoryMatches(record, search.Text, state.SelectedIndex));
            var filtered = (sort.SelectedIndex switch
            {
                1 => matching.OrderBy(record => record.Started),
                2 => matching.OrderByDescending(record => record.ElapsedSeconds).ThenByDescending(record => record.Started),
                3 => matching.OrderBy(record => record.Task, StringComparer.OrdinalIgnoreCase).ThenByDescending(record => record.Started),
                _ => matching.OrderByDescending(record => record.Started)
            }).ToArray();
            matchingRecords = filtered;
            copyMatching.IsEnabled = filtered.Length > 0;
            reset.IsEnabled = search.Text.Length > 0 || state.SelectedIndex != 0 || sort.SelectedIndex != 0;
            page = FocusDashboardTools.ClampPage(page, filtered.Length, pageSize);
            var visible = filtered.Skip(page * pageSize).Take(pageSize).ToArray();
            var total = FocusHistoryTotals.Calculate(filtered);
            var all = FocusHistoryTotals.Calculate(merged);
            totals.Text = $"Matching elapsed: {FocusHistoryTotals.FormatDuration(total.ElapsedSeconds)} · Non-break: {FocusHistoryTotals.FormatDuration(total.NonBreakSeconds)} · Breaks: {FocusHistoryTotals.FormatDuration(total.BreakSeconds)}" +
                $"\nAll recorded elapsed: {FocusHistoryTotals.FormatDuration(all.ElapsedSeconds)}";
            var rows = visible.Select(record => new HistoryRow(record.Id,
                $"{record.Task} · Started {record.Started.ToLocalTime():g}",
                $"{(record.Id == liveId ? "Current" : record.Outcome == FocusSessionRecord.InProgress ? "Last checkpoint" : "Ended")} {record.Ended.ToLocalTime():g}\n" +
                $"Elapsed {FocusHistoryTotals.FormatDuration(record.ElapsedSeconds)} · Breaks {record.BreakCount} ({FocusHistoryTotals.FormatDuration(record.BreakSeconds)})\n" +
                $"Progress {record.Completed}/{record.Target} {record.Unit} · Checklist {record.CompletedSteps}/{record.Steps} · {record.DisplayOutcome(record.Id == liveId ? true : record.Outcome == FocusSessionRecord.InProgress ? record.OwnerAlive() : null)}")).ToArray();
            if (list.ItemsSource is not HistoryRow[] existing || !existing.SequenceEqual(rows))
            {
                list.ItemsSource = rows;
                list.SelectedItem = rows.FirstOrDefault(row => row.Id == selected);
            }
            firstPage.IsEnabled = previous.IsEnabled = page > 0;
            lastPage.IsEnabled = next.IsEnabled = (long)(page + 1) * pageSize < filtered.Length;
            pageLabel.Text = filtered.Length == 0 ? "No pages" : $"Page {page + 1} of {(filtered.Length - 1) / pageSize + 1}";
            int first = filtered.Length == 0 ? 0 : page * pageSize + 1;
            status.Text = $"{savedCount} saved sessions · {first}–{page * pageSize + visible.Length} of {filtered.Length} matching ({merged.Length} total) · {skipped} unreadable files skipped." +
                "\nTotals exclude unrecorded time. Delete history applies to all records." +
                (liveId is null ? "" : "\nCurrent opted-in session included once.") +
                (readError is null ? "" : "\n" + readError) +
                (error() is { } problem ? "\n" + problem : "") +
                (merged.Length == 0 ? "\nNo recorded sessions yet. Enable recording in Focus tools." : "");
        }
        void Refresh()
        {
            try
            {
                var (records, unreadable) = store.ReadAll();
                var live = current();
                liveId = live?.Id;
                merged = FocusHistoryTotals.Merge(records, live);
                skipped = unreadable;
                savedCount = records.Select(record => record.Id).Distinct().Count();
                readError = null;
            }
            catch (Exception exception)
            {
                readError = "Could not refresh history; showing last readable snapshot: " + exception.Message;
            }
            Render();
        }
        previous.Click += (_, _) => { page--; Render(); };
        next.Click += (_, _) => { page++; Render(); };
        firstPage.Click += (_, _) => { page = 0; Render(); };
        lastPage.Click += (_, _) => { page = Math.Max(0, matchingRecords.Length - 1) / pageSize; Render(); };
        search.TextChanged += (_, _) => { if (!resetting) { page = 0; Render(); } };
        state.SelectionChanged += (_, _) => { if (!resetting) { page = 0; Render(); } };
        sort.SelectionChanged += (_, _) => { if (!resetting) { page = 0; Render(); } };
        WorkspacePicker.RowMenu(list, menu => WorkspacePicker.MenuButton(menu, copy));
        clear.Click += (_, _) =>
        {
            if (!FocusDialog.Confirm(this, "Delete all stored session summaries and stop recording the current session? Reusable checklists will remain. Future-session recording preference is unchanged.", "Delete local history"))
                return;
            try { stopRecording(); store.ClearHistory(); page = 0; Refresh(); feedback.Text = "Local session history deleted; current recording stopped."; }
            catch (Exception exception) { feedback.Text = "Could not delete history: " + exception.Message; }
        };
        refresh.Click += (_, _) => Refresh();
        var refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        refreshTimer.Tick += (_, _) => { if (autoRefresh.IsChecked == true) Refresh(); };
        Closed += (_, _) => refreshTimer.Stop();
        close.Click += (_, _) => Close();
        WorkspacePicker.EnableActionArrows(root);
        Content = root;
        Loaded += (_, _) => search.Focus();
        Refresh();
        refreshTimer.Start();
    }
}
