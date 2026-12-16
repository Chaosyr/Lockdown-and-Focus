using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>Reviews and deletes explicitly saved local session summaries.</summary>
internal sealed class FocusHistoryWindow : Window
{
    /// <summary>Stable history identity and displayed text for selection-preserving refreshes.</summary>
    /// <param name="Id">Stable stored session identifier.</param>
    /// <param name="Title">Human-readable task and start timestamp.</param>
    /// <param name="Detail">Recorded outcome and timing summary.</param>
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
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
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
        var sort = new ComboBox { ItemsSource = new[] { "Newest first", "Oldest first", "Longest elapsed", "Task name", "Longest non-break time", "Longest break time", "Most breaks" }, SelectedIndex = 0 };
        var sortPanel = new StackPanel { MinWidth = 150 };
        sortPanel.Children.Add(new Label { Content = "Sort records", Target = sort });
        sortPanel.Children.Add(sort);
        filters.Children.Add(sortPanel);
        header.Children.Add(filters);
        var advanced = new Expander { Header = "Date, duration and page options", Margin = new Thickness(0, 6, 0, 4) };
        var advancedBody = new WrapPanel();
        advanced.Content = advancedBody;
        header.Children.Add(advanced);
        var fromDate = new DatePicker();
        var throughDate = new DatePicker();
        var minimumDuration = new ComboBox { ItemsSource = new[] { "Any duration", "At least 5 min", "At least 15 min", "At least 30 min", "At least 1 hour", "At least 2 hours" }, SelectedIndex = 0 };
        var breaksOnly = new CheckBox { Content = "Has recorded breaks", Margin = new Thickness(0, 8, 12, 4) };
        var pageSizeChoice = new ComboBox { ItemsSource = new[] { "25", "50", "100", "200" }, SelectedIndex = 1 };
        void AddFilter(string label, Control control)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 8, 4), MinWidth = 125 };
            panel.Children.Add(new Label { Content = label, Target = control });
            panel.Children.Add(control);
            advancedBody.Children.Add(panel);
        }
        AddFilter("Started on or after", fromDate);
        AddFilter("Started on or before", throughDate);
        AddFilter("Minimum elapsed time", minimumDuration);
        AddFilter("Records per page", pageSizeChoice);
        advancedBody.Children.Add(breaksOnly);
        var dateFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(dateFeedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(dateFeedback);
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
        int pageSize = 50;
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
        void ResetFilters()
        {
            resetting = true;
            try
            {
                search.Clear();
                state.SelectedIndex = 0;
                sort.SelectedIndex = 0;
                fromDate.SelectedDate = null;
                throughDate.SelectedDate = null;
                minimumDuration.SelectedIndex = 0;
                breaksOnly.IsChecked = false;
            }
            finally
            {
                resetting = false;
            }
            page = 0;
            Render();
            search.Focus();
        }
        var reset = WorkspacePicker.Action(footer, "Reset filters", "Refresh", ResetFilters);
        var clearSearch = WorkspacePicker.Action(footer, "Clear search", "Close", () => { search.Clear(); search.Focus(); });
        var copyMatching = WorkspacePicker.Action(footer, "Copy matching summaries", "Copy", () =>
            WorkspacePicker.CopyText(string.Join(Environment.NewLine + Environment.NewLine, matchingRecords.Select(record =>
                $"{record.Task} · {record.Started.ToLocalTime():g} · {record.DisplayOutcome(record.Id == liveId ? true : record.Outcome == FocusSessionRecord.InProgress ? record.OwnerAlive() : null)} · Elapsed {FocusHistoryTotals.FormatDuration(record.ElapsedSeconds)} · Breaks {FocusHistoryTotals.FormatDuration(record.BreakSeconds)}")),
                message => feedback.Text = message));
        var more = WorkspacePicker.Action(footer, "More history actions…", "Menu", () => { });
        var moreMenu = new ContextMenu();
        more.ContextMenu = moreMenu;
        more.Click += (_, _) =>
        {
            moreMenu.Items.Clear();
            PopulateHistoryMenu(moreMenu);
            moreMenu.PlacementTarget = more;
            moreMenu.IsOpen = true;
        };
        footer.Children.Remove(clear);
        footer.Children.Remove(close);
        footer.Children.Add(clear);
        footer.Children.Add(close);
        int skipped = 0, savedCount = 0;
        string? readError = null;
        void Render()
        {
            var selected = (list.SelectedItem as HistoryRow)?.Id;
            int[] minimumMinutes = { 0, 5, 15, 30, 60, 120 };
            int minimum = minimumMinutes[Math.Clamp(minimumDuration.SelectedIndex, 0, minimumMinutes.Length - 1)];
            DateTime? from = fromDate.SelectedDate?.Date;
            DateTime? through = throughDate.SelectedDate?.Date;
            bool invalidDates = from.HasValue && through.HasValue && from.Value > through.Value;
            dateFeedback.Text = invalidDates ? "The start-date range is reversed. Adjust either date to see results." : "";
            var matching = merged.Where(record => !invalidDates && FocusDashboardTools.HistoryMatches(record, search.Text, state.SelectedIndex) &&
                (!from.HasValue || record.Started.ToLocalTime().Date >= from.Value) &&
                (!through.HasValue || record.Started.ToLocalTime().Date <= through.Value) &&
                record.ElapsedSeconds >= minimum * 60 && (breaksOnly.IsChecked != true || record.BreakCount > 0));
            var filtered = (sort.SelectedIndex switch
            {
                1 => matching.OrderBy(record => record.Started),
                2 => matching.OrderByDescending(record => record.ElapsedSeconds).ThenByDescending(record => record.Started),
                3 => matching.OrderBy(record => record.Task, StringComparer.OrdinalIgnoreCase).ThenByDescending(record => record.Started),
                4 => matching.OrderByDescending(record => Math.Max(0, record.ElapsedSeconds - record.BreakSeconds)).ThenByDescending(record => record.Started),
                5 => matching.OrderByDescending(record => record.BreakSeconds).ThenByDescending(record => record.Started),
                6 => matching.OrderByDescending(record => record.BreakCount).ThenByDescending(record => record.Started),
                _ => matching.OrderByDescending(record => record.Started)
            }).ToArray();
            matchingRecords = filtered;
            copyMatching.IsEnabled = filtered.Length > 0;
            clearSearch.IsEnabled = search.Text.Length > 0;
            reset.IsEnabled = search.Text.Length > 0 || state.SelectedIndex != 0 || sort.SelectedIndex != 0 ||
                from.HasValue || through.HasValue || minimumDuration.SelectedIndex != 0 || breaksOnly.IsChecked == true;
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
        FocusSessionRecord? SelectedRecord() => list.SelectedItem is HistoryRow row ? merged.FirstOrDefault(record => record.Id == row.Id) : null;
        void CopyHistory(string value) => WorkspacePicker.CopyText(value, message => feedback.Text = message);
        void LocateCurrent()
        {
            if (liveId is not Guid id)
                return;
            ResetFilters();
            int index = Array.FindIndex(matchingRecords, record => record.Id == id);
            if (index < 0)
                return;
            page = index / pageSize;
            Render();
            list.SelectedItem = list.Items.Cast<HistoryRow>().FirstOrDefault(row => row.Id == id);
            if (list.SelectedItem is not null)
            {
                list.ScrollIntoView(list.SelectedItem);
                list.Focus();
            }
        }
        void PopulateHistoryMenu(ContextMenu menu)
        {
            var selected = SelectedRecord();
            var rows = list.Items.Cast<HistoryRow>().ToArray();
            WorkspacePicker.MenuAction(menu, "Copy current page", () => CopyHistory(string.Join(Environment.NewLine + Environment.NewLine, rows.Select(row => row.Title + Environment.NewLine + row.Detail))), rows.Length > 0, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy matching time totals", () => CopyHistory(totals.Text), matchingRecords.Length > 0, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy selected task name", () => { if (selected is not null) CopyHistory(selected.Task); }, selected is not null, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy selected time breakdown", () =>
            {
                if (selected is not null)
                    CopyHistory($"Elapsed: {FocusHistoryTotals.FormatDuration(selected.ElapsedSeconds)}{Environment.NewLine}Non-break: {FocusHistoryTotals.FormatDuration(Math.Max(0, selected.ElapsedSeconds - selected.BreakSeconds))}{Environment.NewLine}Breaks: {FocusHistoryTotals.FormatDuration(selected.BreakSeconds)}");
            }, selected is not null, "Copy");
            menu.Items.Add(new Separator());
            WorkspacePicker.MenuAction(menu, "Locate current session (reset filters)", LocateCurrent, liveId.HasValue, "Search");
        }
        void FilterChanged()
        {
            if (resetting)
                return;
            page = 0;
            Render();
        }
        previous.Click += (_, _) => { page--; Render(); };
        next.Click += (_, _) => { page++; Render(); };
        firstPage.Click += (_, _) => { page = 0; Render(); };
        lastPage.Click += (_, _) => { page = Math.Max(0, matchingRecords.Length - 1) / pageSize; Render(); };
        search.TextChanged += (_, _) => { if (!resetting) { page = 0; Render(); } };
        state.SelectionChanged += (_, _) => { if (!resetting) { page = 0; Render(); } };
        sort.SelectionChanged += (_, _) => { if (!resetting) { page = 0; Render(); } };
        fromDate.SelectedDateChanged += (_, _) => FilterChanged();
        throughDate.SelectedDateChanged += (_, _) => FilterChanged();
        minimumDuration.SelectionChanged += (_, _) => FilterChanged();
        breaksOnly.Checked += (_, _) => FilterChanged();
        breaksOnly.Unchecked += (_, _) => FilterChanged();
        pageSizeChoice.SelectionChanged += (_, _) =>
        {
            int[] sizes = { 25, 50, 100, 200 };
            int firstVisibleIndex = page * pageSize;
            pageSize = sizes[Math.Clamp(pageSizeChoice.SelectedIndex, 0, sizes.Length - 1)];
            page = firstVisibleIndex / pageSize;
            Render();
        };
        WorkspacePicker.RowMenu(list, menu => { WorkspacePicker.MenuButton(menu, copy); menu.Items.Add(new Separator()); PopulateHistoryMenu(menu); });
        PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.F5 && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None)
            {
                Refresh();
                args.Handled = true;
            }
            else if (args.Key == System.Windows.Input.Key.F && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
                args.Handled = true;
            }
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.Escape && search.Text.Length > 0)
            {
                search.Clear();
                search.Focus();
                args.Handled = true;
            }
        };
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
