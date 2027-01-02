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
        System.Windows.Automation.AutomationProperties.SetName(root, "Local focus history window");
        System.Windows.Automation.AutomationProperties.SetHelpText(root, "Reviews locally saved session summaries. Filters, sorting, paging, selection and copy are view-only; only confirmed Delete history changes saved records and stops current recording.");
        var header = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(header, "History summary and filter region");
        System.Windows.Automation.AutomationProperties.SetHelpText(header, "Contains history totals, search, filters, sorting and guidance. Changing any control here affects only this history view; saved records stay unchanged.");
        header.ToolTip = "History summary, search and filter controls for this view only.";
        header.Children.Add(WorkspaceDialog.Heading("Session history", "History", "Locally recorded sessions only."));
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12) };
        var totals = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(totals, "History totals summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(totals,
            "Shows matching and all-recorded elapsed, non-break and break time plus session counts. Recorded time is not a measurement of activity and totals exclude unrecorded time.");
        totals.ToolTip = "Recorded elapsed, non-break and break totals for matching and all sessions; recorded time is not activity measurement.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetName(status, "History status and record count");
        System.Windows.Automation.AutomationProperties.SetHelpText(status,
            "Reports the active view, saved and matching session counts, skipped unreadable files, the current session and the last refresh. This is a view summary only.");
        status.ToolTip = "View summary of saved and matching session counts, skipped files and last refresh; nothing is modified.";
        header.Children.Add(totals);
        header.Children.Add(status);
        var list = new ListBox();
        System.Windows.Automation.AutomationProperties.SetName(list, "Recorded session results");
        System.Windows.Automation.AutomationProperties.SetHelpText(list, "Lists locally recorded session summaries. Selection and navigation are view-only and never change saved records or the active task.");
        var emptyState = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10), IsHitTestVisible = false };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(emptyState, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetName(emptyState, "History empty state");
        System.Windows.Automation.AutomationProperties.SetHelpText(emptyState,
            "Explains why no session rows are visible and how to adjust filters, reset the view or enable recording.");
        var emptyReset = new Button { Content = "Show all sessions", Padding = WorkspaceDialog.ButtonPadding,
            HorizontalAlignment = HorizontalAlignment.Center, Visibility = Visibility.Collapsed };
        WorkspaceIcons.SetGlyph(emptyReset, "Refresh");
        System.Windows.Automation.AutomationProperties.SetName(emptyReset, "Reset history filters to show all sessions");
        emptyReset.ToolTip = "Clear all filters and show every recorded session.";
        System.Windows.Automation.AutomationProperties.SetHelpText(emptyReset, "Resets the filters from the empty result list.");
        var emptyPanel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(24), Visibility = Visibility.Collapsed };
        emptyPanel.Children.Add(emptyState);
        emptyPanel.Children.Add(emptyReset);
        System.Windows.Automation.AutomationProperties.SetName(emptyPanel, "History empty results panel");
        System.Windows.Automation.AutomationProperties.SetHelpText(emptyPanel, "Groups the empty-result explanation and optional Show all sessions reset shown only when no matching rows are visible. Nothing here changes saved history.");
        emptyPanel.ToolTip = "Empty-result explanation and optional reset; view-only.";
        var listArea = new Grid();
        listArea.Children.Add(list);
        listArea.Children.Add(emptyPanel);
        System.Windows.Automation.AutomationProperties.SetName(listArea, "History results and empty state area");
        System.Windows.Automation.AutomationProperties.SetHelpText(listArea, "Holds the recorded session results list and its overlay empty-state panel. Selection, scrolling and paging are view-only and never change saved records.");
        listArea.ToolTip = "Recorded session results and empty-state area; view-only.";
        WorkspacePicker.Describe(list, nameof(HistoryRow.Title), nameof(HistoryRow.Detail));
        var search = WorkspacePicker.Search(header, "Filter by task or outcome", list);
        var state = new ComboBox { ItemsSource = new[] { "All records", "In-progress checkpoints", "Finalized records" }, SelectedIndex = 0 };
        System.Windows.Automation.AutomationProperties.SetName(state, "History state");
        System.Windows.Automation.AutomationProperties.SetHelpText(state, "Filter recorded sessions by record state. Applies only to this history view and never changes saved records.");
        state.ToolTip = "Show all records, in-progress checkpoints or finalized records. View filter only.";
        var filters = new WrapPanel();
        var statePanel = new StackPanel { Margin = new Thickness(0, 0, 8, 0), MinWidth = 170 };
        System.Windows.Automation.AutomationProperties.SetName(statePanel, "Record state filter group");
        System.Windows.Automation.AutomationProperties.SetHelpText(statePanel, "Groups the Record state label and filter. Changing it affects only this history view; saved records stay unchanged.");
        statePanel.ToolTip = "Record state filter group; view-only.";
        var stateLabel = new Label { Content = "Record state", Target = state };
        System.Windows.Automation.AutomationProperties.SetLabeledBy(state, stateLabel);
        statePanel.Children.Add(stateLabel);
        statePanel.Children.Add(state);
        filters.Children.Add(statePanel);
        var sort = new ComboBox { ItemsSource = new[] { "Newest first", "Oldest first", "Longest elapsed", "Task name", "Longest non-break time", "Longest break time", "Most breaks", "Shortest elapsed", "Fewest breaks", "Most checked steps", "Latest checkpoint first", "Most unchecked steps", "Task name Z–A", "Shortest non-break time", "Earliest checkpoint first" }, SelectedIndex = 0 };
        System.Windows.Automation.AutomationProperties.SetName(sort, "Sort recorded sessions");
        System.Windows.Automation.AutomationProperties.SetHelpText(sort, "Choose how matching sessions are ordered in this history view. Sorting and reverse order never modify saved records.");
        sort.ToolTip = "Choose how matching sessions are ordered; reverse order flips the result without changing this field.";
        var sortPanel = new StackPanel { MinWidth = 150 };
        System.Windows.Automation.AutomationProperties.SetName(sortPanel, "Sort records filter group");
        System.Windows.Automation.AutomationProperties.SetHelpText(sortPanel, "Groups the Sort records label and filter. Sorting changes only the display order in this history view; saved records stay unchanged.");
        sortPanel.ToolTip = "Sort records filter group; changes the view order only.";
        var sortLabel = new Label { Content = "Sort records", Target = sort };
        System.Windows.Automation.AutomationProperties.SetLabeledBy(sort, sortLabel);
        sortPanel.Children.Add(sortLabel);
        sortPanel.Children.Add(sort);
        filters.Children.Add(sortPanel);
        header.Children.Add(filters);
        var advanced = new Expander { Header = "Dates, duration, progress and page options", Margin = new Thickness(0, 6, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(advanced, "Advanced history filters");
        advanced.ToolTip = "Optional date, duration, progress, search-scope and page-size filters. Press Alt+A to expand or collapse.";
        System.Windows.Automation.AutomationProperties.SetHelpText(advanced, "Holds optional history filters that apply only to this view. Press Alt+A from outside a text box or combo box to expand or collapse.");
        var advancedBody = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(advancedBody, "Advanced history filter controls");
        System.Windows.Automation.AutomationProperties.SetHelpText(advancedBody, "Holds optional filters and quick date ranges that affect only this history view. Alt+A toggles the section; saved records stay unchanged.");

        header.Children.Add(advanced);
        var fromDate = new DatePicker();
        var throughDate = new DatePicker();
        var minimumDuration = new ComboBox { ItemsSource = new[] { "Any duration", "At least 5 min", "At least 15 min", "At least 30 min", "At least 1 hour", "At least 2 hours" }, SelectedIndex = 0 };
        System.Windows.Automation.AutomationProperties.SetName(fromDate, "History started on or after");
        System.Windows.Automation.AutomationProperties.SetHelpText(fromDate, "Inclusive local start date. If the start date is later than the through date, matching stops and a validation message explains the reversed range until corrected.");
        fromDate.ToolTip = "Inclusive local start date. A start date later than the through date stops matching until corrected.";
        System.Windows.Automation.AutomationProperties.SetName(throughDate, "History started on or before");
        System.Windows.Automation.AutomationProperties.SetHelpText(throughDate, "Inclusive local end date. If the through date is earlier than the start date, matching stops and a validation message explains the reversed range until corrected.");
        throughDate.ToolTip = "Inclusive local end date. A through date earlier than the start date stops matching until corrected.";
        System.Windows.Automation.AutomationProperties.SetName(minimumDuration, "Minimum recorded elapsed time");
        System.Windows.Automation.AutomationProperties.SetHelpText(minimumDuration, "Show sessions with at least this recorded elapsed time. Recorded time is not a measurement of activity.");
        minimumDuration.ToolTip = "Filter by recorded elapsed time; saved records stay unchanged.";
        var breaksOnly = new CheckBox { Content = "Has recorded breaks", Margin = new Thickness(0, 8, 12, 4) };
        var excludeLive = new CheckBox { Content = "Hide current session", Margin = breaksOnly.Margin,
            ToolTip = "Exclude the current live recording or last checkpoint from results while keeping it saved." };
        System.Windows.Automation.AutomationProperties.SetName(excludeLive, "Hide current session checkbox");
        System.Windows.Automation.AutomationProperties.SetHelpText(excludeLive, "Shows only records other than the current live session or last checkpoint. Hiding it is a view filter only; the live record is still saved.");
        var pageSizeChoice = new ComboBox { ItemsSource = new[] { "25", "50", "100", "200" }, SelectedIndex = 1 };
        System.Windows.Automation.AutomationProperties.SetName(pageSizeChoice, "Records per page");
        pageSizeChoice.ToolTip = "Choose how many matching history records to show on each page.";
        System.Windows.Automation.AutomationProperties.SetHelpText(pageSizeChoice, "Changes only this history window page size; saved records are unchanged.");
        void AddFilter(string label, Control control)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 8, 4), MinWidth = 125 };
            System.Windows.Automation.AutomationProperties.SetName(panel, label + " filter group");
            System.Windows.Automation.AutomationProperties.SetHelpText(panel, "Groups the " + label + " label and control. Changes affect only this history view; saved records stay unchanged.");
            panel.ToolTip = label + " filter group; view-only.";
            var caption = new Label { Content = label, Target = control };
            System.Windows.Automation.AutomationProperties.SetLabeledBy(control, caption);
            panel.Children.Add(caption);
            panel.Children.Add(control);
            advancedBody.Children.Add(panel);
        }
        AddFilter("Started on or after", fromDate);
        AddFilter("Started on or before", throughDate);
        AddFilter("Minimum elapsed time", minimumDuration);
        AddFilter("Records per page", pageSizeChoice);
        advancedBody.Children.Add(breaksOnly);
        advancedBody.Children.Add(excludeLive);
        var goal = new ComboBox { ItemsSource = new[] { "Any target", "Target reached", "Below target", "No target" }, SelectedIndex = 0,
            ToolTip = "Filter recorded sessions by numeric progress. Empty targets stay separate from reached or below-target states; saved records stay unchanged." };
        System.Windows.Automation.AutomationProperties.SetName(goal, "Numeric progress filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(goal, "Choose any target, target reached, below target or no target. A zero target does not count as reached or complete. View-only filter; saved records stay unchanged.");
        var checklist = new ComboBox { ItemsSource = new[] { "Any checklist", "All checked", "Open steps", "No steps" }, SelectedIndex = 0,
            ToolTip = "Filter recorded sessions by checklist status. An empty checklist stays separate from all checked; saved records stay unchanged." };
        System.Windows.Automation.AutomationProperties.SetName(checklist, "Checklist status filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(checklist, "Choose any checklist, all checked, open steps or no steps. Empty checklists never count as all checked. View-only filter; saved records stay unchanged.");
        var maxTime = new ComboBox { ItemsSource = new[] { "No maximum", "Up to 15 min", "Up to 30 min", "Up to 1 hour" }, SelectedIndex = 0 };
        System.Windows.Automation.AutomationProperties.SetName(maxTime, "Maximum recorded elapsed time filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(maxTime, "Show sessions whose recorded elapsed time is at most the selected interval, or any elapsed time. Recorded time is not a measurement of activity; saved records stay unchanged.");
        maxTime.ToolTip = "Limit recorded elapsed time. Conflicting minimum filters pause matching and explain the conflict; saved records stay unchanged.";
        var minimumWork = new ComboBox { ItemsSource = new[] { "Any interval", "At least 10 min", "At least 25 min", "At least 50 min" }, SelectedIndex = 0,
            ToolTip = "Require at least this much recorded non-break time. Recorded time is not an activity measurement and saved records stay unchanged." };
        System.Windows.Automation.AutomationProperties.SetName(minimumWork, "Minimum recorded non-break time filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(minimumWork, "Show sessions whose recorded non-break time is at least the selected interval. A conflicting maximum non-break limit pauses matching and explains the conflict; saved records stay unchanged.");
        AddFilter("Minimum non-break time", minimumWork);
        AddFilter("Numeric progress", goal);
        AddFilter("Checklist status", checklist);
        AddFilter("Maximum elapsed", maxTime);
        var searchScope = new ComboBox { ItemsSource = new[] { "Task and outcome", "Task only", "Outcome only", "Progress and unit" }, SelectedIndex = 0,
            ToolTip = "Choose which saved session fields the search box checks. Applies only to this history view." };
        System.Windows.Automation.AutomationProperties.SetName(searchScope, "Search fields");
        System.Windows.Automation.AutomationProperties.SetHelpText(searchScope,
            "Chooses whether task search checks task and outcome, task only, outcome only or progress and unit. Saved records stay unchanged.");
        var taskSelect = new ComboBox { ItemsSource = new[] { "Any task" }, SelectedIndex = 0,
            ToolTip = "Filter results to one exact task from saved history. Clearing keeps other filters." };
        System.Windows.Automation.AutomationProperties.SetName(taskSelect, "Exact task");
        System.Windows.Automation.AutomationProperties.SetHelpText(taskSelect,
            "Filters the view to one exact saved task. Choosing Any task clears only this task filter; no record is changed.");
        var timeOfDay = new ComboBox { ItemsSource = new[] { "Any time of day", "Morning (05:00–11:59)", "Afternoon (12:00–16:59)", "Evening (17:00–21:59)", "Night (22:00–04:59)" }, SelectedIndex = 0,
            ToolTip = "Filter by the local start time of recorded sessions. Night crosses midnight; saved records stay unchanged." };
        System.Windows.Automation.AutomationProperties.SetName(timeOfDay, "Start time of day filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(timeOfDay, "Choose any time of day, morning, afternoon, evening or night based on each session's local start time. Night covers 22:00 through 04:59. View-only filter; saved records stay unchanged.");
        var dayOfWeek = new ComboBox { ItemsSource = new[] { "Any day", "Weekdays (Mon–Fri)", "Weekends (Sat–Sun)", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" }, SelectedIndex = 0,
            ToolTip = "Filter by the local start day of recorded sessions. Weekday and weekend choices cover the whole week; saved records stay unchanged." };
        System.Windows.Automation.AutomationProperties.SetName(dayOfWeek, "Start day of week filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(dayOfWeek, "Choose any day, weekdays Monday through Friday, weekends Saturday and Sunday or one named day based on the local start date. View-only filter; saved records stay unchanged.");
        var unitFilter = new ComboBox { ItemsSource = new[] { "Any unit" }, SelectedIndex = 0,
            ToolTip = "Filter saved sessions by one exact progress unit label. View-only; saved records stay unchanged." };
        System.Windows.Automation.AutomationProperties.SetName(unitFilter, "Progress unit filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(unitFilter, "Choose Any unit or one exact unit from saved history. Options update when history changes; no record is modified.");
        var minimumBreaks = new ComboBox { ItemsSource = new[] { "Any break count", "At least 1 break", "At least 2 breaks", "At least 3 breaks", "At least 5 breaks" }, SelectedIndex = 0,
            ToolTip = "Require at least this many recorded breaks. View-only; saved records stay unchanged." };
        System.Windows.Automation.AutomationProperties.SetName(minimumBreaks, "Minimum recorded break count filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(minimumBreaks, "Show sessions with at least the selected recorded break count, or any break count. Saved records stay unchanged.");
        var maximumWork = new ComboBox { ItemsSource = new[] { "No non-break maximum", "Up to 10 min non-break", "Up to 25 min non-break", "Up to 50 min non-break", "Up to 2 hours non-break" }, SelectedIndex = 0,
            ToolTip = "Limit recorded non-break time. If a larger minimum non-break filter conflicts, matching pauses and explains the conflict; saved records stay unchanged." };
        System.Windows.Automation.AutomationProperties.SetName(maximumWork, "Maximum recorded non-break time filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(maximumWork, "Show sessions whose recorded non-break time is at most the selected interval. Recorded time is not a measurement of activity and saved records stay unchanged.");
        AddFilter("Search fields", searchScope);
        AddFilter("Exact task", taskSelect);
        AddFilter("Start time of day", timeOfDay);
        AddFilter("Start day of week", dayOfWeek);
        AddFilter("Unit label", unitFilter);
        AddFilter("Minimum breaks", minimumBreaks);
        AddFilter("Maximum non-break time", maximumWork);
        var caseSensitive = new CheckBox { Content = "Match case in search", Margin = new Thickness(0, 8, 12, 4) };
        var wholeWord = new CheckBox { Content = "Match whole words in search", Margin = new Thickness(0, 8, 12, 4) };
        advancedBody.Children.Add(caseSensitive);
        advancedBody.Children.Add(wholeWord);
        var uninterrupted = new CheckBox { Content = "No recorded breaks", Margin = breaksOnly.Margin };
        System.Windows.Automation.AutomationProperties.SetName(breaksOnly, "Has recorded breaks");
        System.Windows.Automation.AutomationProperties.SetHelpText(breaksOnly, "Show only sessions with at least one recorded break. Checking it clears No recorded breaks; saved records stay unchanged.");
        breaksOnly.ToolTip = "Show only sessions with at least one recorded break; clears No recorded breaks.";
        System.Windows.Automation.AutomationProperties.SetName(uninterrupted, "No recorded breaks");
        System.Windows.Automation.AutomationProperties.SetHelpText(uninterrupted, "Show only sessions with no recorded breaks. Checking it clears Has recorded breaks; saved records stay unchanged.");
        uninterrupted.ToolTip = "Show only sessions with no recorded breaks; clears Has recorded breaks.";
        System.Windows.Automation.AutomationProperties.SetName(caseSensitive, "Match case in search");
        System.Windows.Automation.AutomationProperties.SetHelpText(caseSensitive, "Match letter case in search text. Applies only while search text is present; saved records stay unchanged.");
        caseSensitive.ToolTip = "Match letter case in the current search text; applies only when search text is present.";
        System.Windows.Automation.AutomationProperties.SetName(wholeWord, "Match whole words in search");
        System.Windows.Automation.AutomationProperties.SetHelpText(wholeWord, "Match whole words in search text. Applies only while search text is present; saved records stay unchanged.");
        wholeWord.ToolTip = "Match whole words in the current search text; applies only when search text is present.";
        advancedBody.Children.Add(uninterrupted);
        advanced.Content = advancedBody;
        DayOfWeek[] dayFilterValues = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };

        var dateFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(dateFeedback, "History filter validation");
        System.Windows.Automation.AutomationProperties.SetHelpText(dateFeedback,
            "Explains reversed start or through dates and conflicting minimum or maximum duration filters. Matching pauses until corrected; saved records never change.");
        dateFeedback.ToolTip = "Filter validation messages explain reversed dates or conflicting durations; saved records stay unchanged.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(dateFeedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(dateFeedback);
        var shortcutsHelp = new Expander { Header = "History shortcuts and data rules", Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Read-only list of history shortcuts and local-data boundaries. Opening it changes nothing." };
        System.Windows.Automation.AutomationProperties.SetName(shortcutsHelp, "History shortcuts and data rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutsHelp,
            "Explains F5 refresh, Ctrl+F search, Alt+R reset, Alt+A advanced filters, Alt+Up or Alt+Down record selection, Ctrl+PageUp or PageDown paging, Ctrl+Home or End first and last page, Ctrl+C copy selected session and row menu actions. Delete history removes saved summaries after confirmation.");
        var shortcutsHelpText = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0),
            Text = "Shortcuts: F5 refreshes local history. Ctrl+F focuses search; Escape clears search outside text boxes and search fields. Alt+R resets every view filter. Alt+A expands or collapses advanced filters. Alt+Up or Alt+Down selects the previous or next visible record. Ctrl+PageUp or PageDown changes pages; Ctrl+Home or End jumps to the first or last page. Ctrl+C copies the selected session while the results list has focus. The row menu adds filters, copy options and locate-current actions.\n\nData rules: history stores explicit local session summaries only. Filters, sorting, paging, copy and selection are view-only. Recorded time is not a measurement of activity and excludes unrecorded time. Delete history asks for confirmation, removes all saved summaries and stops current recording; reusable checklists and the future-session recording preference remain."
        };
        System.Windows.Automation.AutomationProperties.SetName(shortcutsHelpText, "History shortcuts and data rules content");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutsHelpText, "Read-only reference for history shortcuts and local-data boundaries. Reading it changes no saved record, filter or task.");
        shortcutsHelpText.ToolTip = "Read-only history shortcut and data-rule reference.";
        shortcutsHelp.Content = shortcutsHelpText;
        header.Children.Add(shortcutsHelp);
        var autoRefresh = new CheckBox { Content = "Automatically refresh every 5 seconds", IsChecked = true, Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Re-read local history every 5 seconds without changing saved records or the current selection." };
        System.Windows.Automation.AutomationProperties.SetName(autoRefresh, "Automatically refresh history every 5 seconds (on)");
        System.Windows.Automation.AutomationProperties.SetHelpText(autoRefresh, "Automatic refresh only updates this view; manual Refresh remains available with F5.");
        header.Children.Add(autoRefresh);
        var reverseOrder = new CheckBox { Content = "Reverse sort order", Margin = new Thickness(0, 4, 12, 4),
            ToolTip = "Reverse the current sort result without changing the selected sort field." };
        System.Windows.Automation.AutomationProperties.SetName(reverseOrder, "Reverse sort order");
        System.Windows.Automation.AutomationProperties.SetHelpText(reverseOrder, "Reverses the sorted result order only; the selected sort field is unchanged.");
        header.Children.Add(reverseOrder);
        var pageLabel = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 8, 4) };
        System.Windows.Automation.AutomationProperties.SetName(pageLabel, "History page position");
        System.Windows.Automation.AutomationProperties.SetHelpText(pageLabel, "Shows the current result page and total page count. Page changes update this view only and never change saved records.");
        pageLabel.ToolTip = "Current page and total pages in this history view; paging never changes saved records.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(pageLabel, System.Windows.Automation.AutomationLiveSetting.Polite);
        var pageJump = new ComboBox { MinWidth = 86, Margin = new Thickness(0, 4, 8, 4), ToolTip = "Jump directly to a history page." };
        System.Windows.Automation.AutomationProperties.SetName(pageJump, "Jump to history page");
        System.Windows.Automation.AutomationProperties.SetHelpText(pageJump, "Select a page number to show that page of results.");
        bool updatingPageJump = false;
        var firstPage = new Button { Content = "First page", Padding = WorkspaceDialog.ButtonPadding };
        var lastPage = new Button { Content = "Last page", Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(firstPage, "Back");
        WorkspaceIcons.SetGlyph(lastPage, "Forward");
        var headerScroll = new ScrollViewer { Content = header, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        System.Windows.Automation.AutomationProperties.SetName(headerScroll, "History summary and filter region");
        System.Windows.Automation.AutomationProperties.SetHelpText(headerScroll, "Scrollable region containing history totals, filters, search and guidance. It keeps the results list and footer reachable at narrow sizes.");
        headerScroll.ToolTip = "Scroll history totals, filters and guidance at narrow heights; results and footer actions stay reachable.";
        SizeChanged += (_, _) => headerScroll.MaxHeight = Math.Max(120, ActualHeight * .52);
        root.Children.Add(WorkspaceDialog.Band(headerScroll, Dock.Top));
        var footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(footer, "History paging and record action buttons");
        System.Windows.Automation.AutomationProperties.SetHelpText(footer, "Groups paging buttons and history actions including copy, refresh, delete and close. Actions change only the view or local clipboard unless deletion is confirmed separately.");
        footer.ToolTip = "History paging and action buttons; deletion requires separate confirmation.";
        var clear = new Button { Content = "Delete history…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4),
            ToolTip = "Delete all stored local session summaries after confirmation." };
        WorkspaceIcons.SetGlyph(clear, "Delete");
        System.Windows.Automation.AutomationProperties.SetHelpText(clear, "Deletes all stored history after confirmation; current recording stops and reusable checklists remain.");
        var close = new Button { Content = "Close", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Close history (Escape). Saved records, filters and current task state stay unchanged; automatic view refresh stops." };
        WorkspaceIcons.SetGlyph(close, "Close");
        System.Windows.Automation.AutomationProperties.SetName(close, "Close local history");
        System.Windows.Automation.AutomationProperties.SetHelpText(close, "Closes this history window (Escape). It stops automatic view refresh and changes no saved record, session or task.");
        var refresh = new Button { Content = "Refresh", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4),
            ToolTip = "Read saved local history again (F5) without changing the automatic refresh setting or saved records." };
        WorkspaceIcons.SetGlyph(refresh, "Refresh");
        System.Windows.Automation.AutomationProperties.SetName(refresh, "Refresh saved local history");
        System.Windows.Automation.AutomationProperties.SetHelpText(refresh, "Re-reads saved local history and announces how many saved sessions were read. Automatic refresh options stay unchanged.");
        System.Windows.Automation.AutomationProperties.SetName(clear, "Delete all stored local history");
        System.Windows.Automation.AutomationProperties.SetHelpText(clear, "Asks for confirmation, then deletes all stored history and stops current recording; reusable checklists remain and future-session recording preference is unchanged.");
        int page = 0;
        int pageSize = 50;
        var previous = new Button { Content = "Previous page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        var next = new Button { Content = "Next page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
        WorkspaceIcons.SetGlyph(previous, "Back");
        WorkspaceIcons.SetGlyph(next, "Forward");
        firstPage.ToolTip = "First page (Ctrl+Home)";
        previous.ToolTip = "Previous page (Ctrl+PageUp)";
        next.ToolTip = "Next page (Ctrl+PageDown)";
        lastPage.ToolTip = "Last page (Ctrl+End)";
        System.Windows.Automation.AutomationProperties.SetName(firstPage, "First page");
        System.Windows.Automation.AutomationProperties.SetName(previous, "Previous page");
        System.Windows.Automation.AutomationProperties.SetName(next, "Next page");
        System.Windows.Automation.AutomationProperties.SetName(lastPage, "Last page");
        System.Windows.Automation.AutomationProperties.SetHelpText(firstPage, "Show the first history page (Ctrl+Home). Changes the view only; saved records stay unchanged.");
        System.Windows.Automation.AutomationProperties.SetHelpText(previous, "Show the previous history page (Ctrl+PageUp). Changes the view only; saved records stay unchanged.");
        System.Windows.Automation.AutomationProperties.SetHelpText(next, "Show the next history page (Ctrl+PageDown). Changes the view only; saved records stay unchanged.");
        System.Windows.Automation.AutomationProperties.SetHelpText(lastPage, "Show the last history page (Ctrl+End). Changes the view only; saved records stay unchanged.");
        footer.Children.Add(firstPage);
        footer.Children.Add(previous);
        footer.Children.Add(pageLabel);
        footer.Children.Add(pageJump);
        footer.Children.Add(next);
        footer.Children.Add(lastPage);
        firstPage.ToolTip = "First page (Ctrl+Home)";
        previous.ToolTip = "Previous page (Ctrl+PageUp)";
        next.ToolTip = "Next page (Ctrl+PageDown)";
        lastPage.ToolTip = "Last page (Ctrl+End)";
        System.Windows.Automation.AutomationProperties.SetHelpText(list, "Ctrl+PageUp or PageDown changes pages. Ctrl+Home or End jumps to the first or last page. Alt+Up or Alt+Down selects the previous or next visible record.");
        footer.Children.Add(refresh);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(feedback, "History action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(feedback,
            "Announces copy, refresh, reset and deletion outcomes. Messages are informational and do not change stored records by themselves.");
        feedback.ToolTip = "Latest copy, refresh or reset feedback for this history view; informational only.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        const string copyEnabledTip = "Copy selected session details (Ctrl+C while the list is focused).";
        var copy = WorkspacePicker.Action(footer, "Copy selected", "Copy", () =>
        {
            if (list.SelectedItem is HistoryRow selectedRow)
                WorkspacePicker.CopyText(selectedRow.Title + Environment.NewLine + selectedRow.Detail, message => feedback.Text = message, "selected session details");
        });
        System.Windows.Automation.AutomationProperties.SetName(copy, "Copy selected session details");
        System.Windows.Automation.AutomationProperties.SetHelpText(copy, "Copies only the selected session row's title and detail to the local clipboard. Selection and saved records stay unchanged.");
        WorkspacePicker.SetActionState(copy, false, copyEnabledTip, "Select a session row to copy.");
        list.SelectionChanged += (_, _) =>
            WorkspacePicker.SetActionState(copy, list.SelectedItem is HistoryRow, copyEnabledTip, "Select a session row to copy.");
        footer.Children.Add(clear);
        footer.Children.Add(close);
        var selectedSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4),
            Text = "Select a session to inspect exact timing, progress and outcome." };
        System.Windows.Automation.AutomationProperties.SetName(selectedSummary, "Selected session details");
        System.Windows.Automation.AutomationProperties.SetHelpText(selectedSummary,
            "Live summary of the selected session's start, end, elapsed, non-break time, breaks, progress and checklist. Selection only; no saved record is changed.");
        selectedSummary.ToolTip = "Details for the selected recorded session only; changing selection never alters saved history.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(selectedSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        var footerPanel = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(footerPanel, "Selected history session details and actions region");
        System.Windows.Automation.AutomationProperties.SetHelpText(footerPanel, "Groups the selected session summary, action feedback and paging/action buttons. Selection and copy are view-only; only confirmed deletion changes stored history.");
        footerPanel.ToolTip = "Selected session details, feedback and history actions; view-only except confirmed deletion.";
        footerPanel.Children.Add(selectedSummary);
        footerPanel.Children.Add(feedback);
        footerPanel.Children.Add(footer);
        root.Children.Add(WorkspaceDialog.Band(footerPanel, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(listArea, 4));

        FocusSessionRecord[] merged = Array.Empty<FocusSessionRecord>();
        FocusSessionRecord[] matchingRecords = Array.Empty<FocusSessionRecord>();
        Guid? liveId = null;
        bool resetting = false;
        string? exactTask = null;
        string? selectedUnit = null;
        void Range(DateTime? start, DateTime? end)
        {
            resetting = true;
            try
            {
                fromDate.SelectedDate = start;
                throughDate.SelectedDate = end;
            }
            finally { resetting = false; }
            FilterChanged();
        }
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
                breaksOnly.IsChecked = uninterrupted.IsChecked = excludeLive.IsChecked = false;
                exactTask = null;
                selectedUnit = null;
                goal.SelectedIndex = checklist.SelectedIndex = maxTime.SelectedIndex = minimumWork.SelectedIndex = 0;
                maximumWork.SelectedIndex = minimumBreaks.SelectedIndex = timeOfDay.SelectedIndex = dayOfWeek.SelectedIndex = unitFilter.SelectedIndex = taskSelect.SelectedIndex = searchScope.SelectedIndex = 0;
                caseSensitive.IsChecked = wholeWord.IsChecked = false;
                reverseOrder.IsChecked = false;
            }
            finally
            {
                resetting = false;
            }
            page = 0;
            Render();
            search.Focus();
        }
        bool AdvancedFiltersActive() =>
            searchScope.SelectedIndex > 0 || caseSensitive.IsChecked == true || wholeWord.IsChecked == true ||
            fromDate.SelectedDate.HasValue || throughDate.SelectedDate.HasValue ||
            minimumDuration.SelectedIndex > 0 || breaksOnly.IsChecked == true || uninterrupted.IsChecked == true || excludeLive.IsChecked == true ||
            goal.SelectedIndex > 0 || checklist.SelectedIndex > 0 || maxTime.SelectedIndex > 0 || minimumWork.SelectedIndex > 0 ||
            maximumWork.SelectedIndex > 0 || minimumBreaks.SelectedIndex > 0 || timeOfDay.SelectedIndex > 0 ||
            dayOfWeek.SelectedIndex > 0 || exactTask is not null || unitFilter.SelectedIndex > 0;
        int AdvancedFilterCount()
        {
            int count = 0;
            if (searchScope.SelectedIndex > 0) count++;
            if (caseSensitive.IsChecked == true) count++;
            if (wholeWord.IsChecked == true) count++;
            if (fromDate.SelectedDate.HasValue) count++;
            if (throughDate.SelectedDate.HasValue) count++;
            if (minimumDuration.SelectedIndex > 0) count++;
            if (breaksOnly.IsChecked == true) count++;
            if (uninterrupted.IsChecked == true) count++;
            if (excludeLive.IsChecked == true) count++;
            if (goal.SelectedIndex > 0) count++;
            if (checklist.SelectedIndex > 0) count++;
            if (maxTime.SelectedIndex > 0) count++;
            if (minimumWork.SelectedIndex > 0) count++;
            if (maximumWork.SelectedIndex > 0) count++;
            if (minimumBreaks.SelectedIndex > 0) count++;
            if (timeOfDay.SelectedIndex > 0) count++;
            if (dayOfWeek.SelectedIndex > 0) count++;
            if (exactTask is not null) count++;
            if (unitFilter.SelectedIndex > 0) count++;
            return count;
        }
        void SetExactTask(string? value)
        {
            bool previousResetting = resetting;
            resetting = true;
            try
            {
                exactTask = string.IsNullOrWhiteSpace(value) ? null : value;
                int index = 0;
                if (exactTask is not null)
                {
                    for (int candidate = 1; candidate < taskSelect.Items.Count; candidate++)
                    {
                        if (taskSelect.Items[candidate] is string item && string.Equals(item, exactTask, StringComparison.OrdinalIgnoreCase))
                        {
                            index = candidate;
                            break;
                        }
                    }
                }
                if (taskSelect.SelectedIndex != index)
                    taskSelect.SelectedIndex = index;
            }
            finally { resetting = previousResetting; }
            FilterChanged();
        }
        void SetExactUnit(string? value)
        {
            bool previousResetting = resetting;
            resetting = true;
            try
            {
                selectedUnit = string.IsNullOrWhiteSpace(value) ? null : value;
                int index = 0;
                if (selectedUnit is not null)
                {
                    for (int candidate = 1; candidate < unitFilter.Items.Count; candidate++)
                    {
                        if (unitFilter.Items[candidate] is string item && string.Equals(item, selectedUnit, StringComparison.OrdinalIgnoreCase))
                        {
                            index = candidate;
                            break;
                        }
                    }
                }
                if (unitFilter.SelectedIndex != index)
                    unitFilter.SelectedIndex = index;
            }
            finally { resetting = previousResetting; }
            FilterChanged();
        }
        void ResetAdvancedFilters()
        {
            bool previousResetting = resetting;
            resetting = true;
            try
            {
                searchScope.SelectedIndex = taskSelect.SelectedIndex = timeOfDay.SelectedIndex = dayOfWeek.SelectedIndex = 0;
                unitFilter.SelectedIndex = minimumBreaks.SelectedIndex = maximumWork.SelectedIndex = 0;
                fromDate.SelectedDate = null;
                throughDate.SelectedDate = null;
                minimumDuration.SelectedIndex = goal.SelectedIndex = checklist.SelectedIndex = maxTime.SelectedIndex = minimumWork.SelectedIndex = 0;
                breaksOnly.IsChecked = uninterrupted.IsChecked = excludeLive.IsChecked = caseSensitive.IsChecked = wholeWord.IsChecked = false;
                exactTask = null;
                selectedUnit = null;
            }
            finally { resetting = previousResetting; }
            page = 0;
            Render();
        }
        bool MatchesState(FocusSessionRecord record, int selectedState) => selectedState switch
        {
            1 => record.Outcome == FocusSessionRecord.InProgress,
            2 => record.Outcome != FocusSessionRecord.InProgress,
            _ => true
        };
        bool ContainsWholeWord(string text, string word, bool ignoreCase)
        {
            StringComparison comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            int start = 0;
            while ((start = text.IndexOf(word, start, comparison)) >= 0)
            {
                int after = start + word.Length;
                bool leftBoundary = !char.IsLetterOrDigit(word[0]) || start == 0 || !char.IsLetterOrDigit(text[start - 1]);
                bool rightBoundary = !char.IsLetterOrDigit(word[^1]) || after == text.Length || !char.IsLetterOrDigit(text[after]);
                if (leftBoundary && rightBoundary)
                    return true;
                start = after;
            }
            return false;
        }
        bool MatchesSearch(FocusSessionRecord record, int scope, bool matchCase, bool matchWholeWords)
        {
            if (string.IsNullOrWhiteSpace(search.Text))
                return true;
            string fields = scope switch
            {
                1 => record.Task,
                2 => record.Outcome,
                3 => $"{record.Unit} {record.Completed} {record.Target} {record.CompletedSteps} {record.Steps}",
                _ => record.Task + " " + record.Outcome
            };
            StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            return search.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .All(word => matchWholeWords ? ContainsWholeWord(fields, word, !matchCase) : fields.Contains(word, comparison));
        }
        bool MatchesTimeOfDay(DateTime localStart) => timeOfDay.SelectedIndex switch
        {
            1 => localStart.Hour is >= 5 and < 12,
            2 => localStart.Hour is >= 12 and < 17,
            3 => localStart.Hour is >= 17 and < 22,
            4 => localStart.Hour >= 22 || localStart.Hour < 5,
            _ => true
        };
        bool MatchesDayOfWeek(DateTime localStart) => dayOfWeek.SelectedIndex switch
        {
            1 => localStart.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday),
            2 => localStart.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
            >= 3 and <= 9 => localStart.DayOfWeek == dayFilterValues[dayOfWeek.SelectedIndex - 3],
            _ => true
        };
        var reset = WorkspacePicker.Action(footer, "Reset filters", "Refresh", () => { });
        reset.ToolTip = "Clear search, filters and sorting, then focus the search box (Alt+R).";
        var clearSearch = WorkspacePicker.Action(footer, "Clear search", "Close", () => { search.Clear(); search.Focus(); });
        clearSearch.ToolTip = "Clear the search text only.";
        System.Windows.Automation.AutomationProperties.SetName(reset, "Reset all history filters and sorting");
        System.Windows.Automation.AutomationProperties.SetHelpText(reset, "Clears all active filters and sorting, then returns focus to search (Alt+R).");
        System.Windows.Automation.AutomationProperties.SetName(clearSearch, "Clear history search text");
        System.Windows.Automation.AutomationProperties.SetHelpText(clearSearch, "Clears only the search text and returns focus to the search box.");
        string viewSummary = "No history view is available yet.";
        var copyView = WorkspacePicker.Action(footer, "Copy view summary", "Copy", () =>
            WorkspacePicker.CopyText(viewSummary, message => feedback.Text = message, "current history view summary"));
        copyView.ToolTip = "Copy active filters, counts, totals, page position and selected session details without changing saved history.";
        System.Windows.Automation.AutomationProperties.SetName(copyView, "Copy current history view summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyView, "Copies the current history view summary, including active filters, saved and matching counts, totals, page position and selected session details. Clipboard content stays local and no record changes.");
        var copyMatching = WorkspacePicker.Action(footer, "Copy matching summaries", "Copy", () =>
            WorkspacePicker.CopyText(string.Join(Environment.NewLine + Environment.NewLine, matchingRecords.Select(record =>
                $"{record.Task} · {record.Started.ToLocalTime():g} · {record.DisplayOutcome(record.Id == liveId ? true : record.Outcome == FocusSessionRecord.InProgress ? record.OwnerAlive() : null)} · Elapsed {FocusHistoryTotals.FormatDuration(record.ElapsedSeconds)} · Breaks {FocusHistoryTotals.FormatDuration(record.BreakSeconds)}")),
                message => feedback.Text = message, "matching session summaries"));
        System.Windows.Automation.AutomationProperties.SetName(copyMatching, "Copy all matching session summaries");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyMatching, "Copies one summary line per matching history record, including task, local start, outcome, elapsed time and breaks. Clipboard content stays local; nothing is saved or changed.");
        copyMatching.ToolTip = "Copy one summary line for each matching session to the local clipboard; filters and saved records stay unchanged.";
        footer.Children.Remove(copyView);
        footer.Children.Remove(copyMatching);
        var more = WorkspacePicker.Action(footer, "More history actions…", "Menu", () => { });
        more.ToolTip = "Open additional view and session actions for the selected record.";
        System.Windows.Automation.AutomationProperties.SetName(more, "More history actions menu");
        System.Windows.Automation.AutomationProperties.SetHelpText(more, "Opens a local menu with view, copy, locate-current and selection actions. Opening the menu changes no saved record.");
        var moreMenu = new ContextMenu();
        System.Windows.Automation.AutomationProperties.SetName(moreMenu, "History row and view actions menu");
        System.Windows.Automation.AutomationProperties.SetHelpText(moreMenu, "Local menu with copy, filter, locate-current and selected-record actions. Every action changes only the view or clipboard unless deletion is confirmed separately.");
        moreMenu.ToolTip = "Copy, filter and locate-current actions for recorded sessions; nothing changes saved records.";
        more.ContextMenu = moreMenu;
        footer.Children.Remove(clear);
        footer.Children.Remove(close);
        footer.Children.Add(clear);
        footer.Children.Add(close);
        int skipped = 0, savedCount = 0;
        string? readError = null;
        DateTime? lastRefresh = null;
        var swap = WorkspacePicker.Action(advancedBody, "Swap dates", "Refresh", () => { });
        System.Windows.Automation.AutomationProperties.SetName(swap, "Swap reversed start and through dates");
        swap.ToolTip = "Reverse the start and through dates after a reversed date range is entered.";
        System.Windows.Automation.AutomationProperties.SetHelpText(swap, "Available only when the start date is later than the through date. Swaps the two date bounds without changing search, other filters or saved records.");
        var resetAdvanced = WorkspacePicker.Action(advancedBody, "Reset advanced filters", "Refresh", () => { });
        resetAdvanced.ToolTip = "Reset only the advanced filters.";
        System.Windows.Automation.AutomationProperties.SetHelpText(resetAdvanced, "Resets only the expanded advanced filters while keeping basic search, state and sorting.");
        System.Windows.Automation.AutomationProperties.SetName(resetAdvanced, "Reset expanded advanced history filters");
        void ApplyQuickRange(string name)
        {
            var range = FocusDashboardTools.QuickRange(name, DateTime.Today);
            Range(range.From, range.To);
            if (range.From is DateTime first && range.To is DateTime last)
                feedback.Text = $"Date range applied: {first:d} through {last:d}.";
        }
        Button AddRangeButton(string label, string description)
        {
            var button = WorkspacePicker.Action(advancedBody, label, "Calendar", () => ApplyQuickRange(label));
            button.ToolTip = description;
            System.Windows.Automation.AutomationProperties.SetHelpText(button, description);
            System.Windows.Automation.AutomationProperties.SetName(button, label + " date range");
            return button;
        }
        AddRangeButton("Today", "Set inclusive start and through dates to today.");
        AddRangeButton("Yesterday", "Set inclusive start and through dates to yesterday.");
        AddRangeButton("Last 7 days", "Set an inclusive range from six days ago through today.");
        AddRangeButton("This month", "Set an inclusive range from the first of this month through today.");
        var clearDates = WorkspacePicker.Action(advancedBody, "Clear dates", "Close", () => Range(null, null));
        clearDates.ToolTip = "Clear both start and through dates without changing other filters.";
        System.Windows.Automation.AutomationProperties.SetHelpText(clearDates, clearDates.ToolTip.ToString());
        System.Windows.Automation.AutomationProperties.SetName(clearDates, "Clear history start and through dates");
        swap.Click += (_, _) => Range(throughDate.SelectedDate, fromDate.SelectedDate);
        reset.Click += (_, _) => ResetFilters();
        more.Click += (_, _) =>
        {
            moreMenu.Items.Clear();
            PopulateHistoryMenu(moreMenu);
            moreMenu.PlacementTarget = more;
            moreMenu.IsOpen = true;
        };
        void UpdateSelectedSummary()
        {
            var record = list.SelectedItem is HistoryRow row ? merged.FirstOrDefault(item => item.Id == row.Id) : null;
            string position = record is not null && list.Items.Count > 0
                ? $"Row {list.SelectedIndex + 1:N0} of {list.Items.Count:N0} on this page · " : "";
            selectedSummary.Text = record is null
                ? (list.Items.Count == 0 ? "No session rows are visible. Adjust filters or refresh." : "Select a session to inspect exact timing, progress and outcome.")
                : position + $"{record.Task} · Start {record.Started.ToLocalTime():g} · End {record.Ended.ToLocalTime():g} · Elapsed {FocusHistoryTotals.FormatDuration(record.ElapsedSeconds)} · Non-break {FocusHistoryTotals.FormatDuration(Math.Max(0, record.ElapsedSeconds - record.BreakSeconds))} · Breaks {record.BreakCount} ({FocusHistoryTotals.FormatDuration(record.BreakSeconds)}) · Progress {record.Completed}/{record.Target} {record.Unit} · Checklist {record.CompletedSteps}/{record.Steps} · {record.DisplayOutcome(record.Id == liveId ? true : record.Outcome == FocusSessionRecord.InProgress ? record.OwnerAlive() : null)}";
            System.Windows.Automation.AutomationProperties.SetItemStatus(copy, record is null
                ? (list.Items.Count == 0 ? "No session rows are visible to copy. Adjust filters or refresh history first." : "Copy unavailable: select a session row first. Selection and copying never change saved records.")
                : $"Copy ready for selected session {record.Task}. Copies title and details to the local clipboard only; saved records stay unchanged.");
        }
        void Render()
        {
            var selected = (list.SelectedItem as HistoryRow)?.Id;
            int[] minimumMinutes = { 0, 5, 15, 30, 60, 120 };
            int minimum = minimumMinutes[Math.Clamp(minimumDuration.SelectedIndex, 0, minimumMinutes.Length - 1)];
            DateTime? from = fromDate.SelectedDate?.Date;
            DateTime? through = throughDate.SelectedDate?.Date;
            bool invalidDates = from.HasValue && through.HasValue && from.Value > through.Value;
            dateFeedback.Text = invalidDates ? "The start-date range is reversed. Adjust either date to see results." : "";
            swap.IsEnabled = invalidDates;
            string fromStatus = from.HasValue ? $"Start date filter: {from.Value:d} inclusive." : "Start date filter: any date.";
            if (invalidDates) fromStatus += " Reversed range: no sessions match until corrected.";
            fromStatus += " View-only filter; saved records stay unchanged.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(fromDate, fromStatus);
            string throughStatus = through.HasValue ? $"Through date filter: {through.Value:d} inclusive." : "Through date filter: any date.";
            if (invalidDates) throughStatus += " Reversed range: no sessions match until corrected.";
            throughStatus += " View-only filter; saved records stay unchanged.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(throughDate, throughStatus);
            int maximum = maxTime.SelectedIndex switch { 1 => 15, 2 => 30, 3 => 60, _ => int.MaxValue };
            int workMinutes = minimumWork.SelectedIndex switch { 1 => 10, 2 => 25, 3 => 50, _ => 0 };
            int maximumWorkMinutes = maximumWork.SelectedIndex switch { 1 => 10, 2 => 25, 3 => 50, 4 => 120, _ => int.MaxValue };
            int minimumBreakCount = minimumBreaks.SelectedIndex switch { 1 => 1, 2 => 2, 3 => 3, 4 => 5, _ => 0 };
            if (Math.Max(minimum, workMinutes) > maximum)
                dateFeedback.Text += (dateFeedback.Text.Length > 0 ? " " : "") + "Minimum elapsed time exceeds the maximum.";
            if (workMinutes > 0 && maximumWorkMinutes != int.MaxValue && workMinutes > maximumWorkMinutes)
                dateFeedback.Text += (dateFeedback.Text.Length > 0 ? " " : "") + "Minimum non-break time exceeds the maximum non-break time.";
            var matching = merged.Where(record =>
            {
                if (invalidDates)
                    return false;
                DateTime localStart = record.Started.LocalDateTime;
                long nonBreakSeconds = Math.Max(0, record.ElapsedSeconds - record.BreakSeconds);
                return MatchesState(record, state.SelectedIndex) && MatchesSearch(record, searchScope.SelectedIndex, caseSensitive.IsChecked == true, wholeWord.IsChecked == true) &&
                    (!from.HasValue || localStart.Date >= from.Value) &&
                    (!through.HasValue || localStart.Date <= through.Value) &&
                    MatchesTimeOfDay(localStart) && MatchesDayOfWeek(localStart) &&
                    (exactTask is null || string.Equals(record.Task, exactTask, StringComparison.OrdinalIgnoreCase)) &&
                    (selectedUnit is null || string.Equals(record.Unit, selectedUnit, StringComparison.OrdinalIgnoreCase)) &&
                    (uninterrupted.IsChecked != true || record.BreakCount == 0) &&
                    (excludeLive.IsChecked != true || record.Id != liveId) &&
                    nonBreakSeconds >= workMinutes * 60L && (maximumWorkMinutes == int.MaxValue || nonBreakSeconds <= maximumWorkMinutes * 60L) &&
                    (maximum == int.MaxValue || record.ElapsedSeconds <= maximum * 60L) &&
                    FocusDashboardTools.MatchesProgress(record, goal.SelectedIndex, checklist.SelectedIndex) &&
                    record.ElapsedSeconds >= minimum * 60 && (breaksOnly.IsChecked != true || record.BreakCount > 0) &&
                    record.BreakCount >= minimumBreakCount;
            });
            var filtered = (sort.SelectedIndex switch
            {
                1 => matching.OrderBy(record => record.Started),
                2 => matching.OrderByDescending(record => record.ElapsedSeconds).ThenByDescending(record => record.Started),
                3 => matching.OrderBy(record => record.Task, StringComparer.OrdinalIgnoreCase).ThenByDescending(record => record.Started),
                4 => matching.OrderByDescending(record => Math.Max(0, record.ElapsedSeconds - record.BreakSeconds)).ThenByDescending(record => record.Started),
                5 => matching.OrderByDescending(record => record.BreakSeconds).ThenByDescending(record => record.Started),
                6 => matching.OrderByDescending(record => record.BreakCount).ThenByDescending(record => record.Started),
                7 => matching.OrderBy(record => record.ElapsedSeconds).ThenByDescending(record => record.Started),
                8 => matching.OrderBy(record => record.BreakCount).ThenByDescending(record => record.Started),
                9 => matching.OrderByDescending(record => record.CompletedSteps).ThenByDescending(record => record.Started),
                10 => matching.OrderByDescending(record => record.Ended).ThenByDescending(record => record.Started),
                11 => matching.OrderByDescending(record => Math.Max(0, record.Steps - record.CompletedSteps)).ThenByDescending(record => record.Started),
                12 => matching.OrderByDescending(record => record.Task, StringComparer.OrdinalIgnoreCase).ThenByDescending(record => record.Started),
                13 => matching.OrderBy(record => Math.Max(0, record.ElapsedSeconds - record.BreakSeconds)).ThenByDescending(record => record.Started),
                14 => matching.OrderBy(record => record.Ended).ThenByDescending(record => record.Started),
                _ => matching.OrderByDescending(record => record.Started)
            }).ToArray();
            if (reverseOrder.IsChecked == true)
                Array.Reverse(filtered);
            matchingRecords = filtered;
            WorkspacePicker.SetActionState(copyMatching, filtered.Length > 0,
                $"Copy all {filtered.Length:N0} matching session summaries as plain text.", "No matching sessions to copy.");
            WorkspacePicker.SetActionState(clearSearch, search.Text.Length > 0, "Clear the search text only.", "Search text is empty.");
            bool hasReset = AdvancedFiltersActive() || search.Text.Length > 0 || state.SelectedIndex != 0 || sort.SelectedIndex != 0 || reverseOrder.IsChecked == true;
            WorkspacePicker.SetActionState(reset, hasReset, "Clear search, filters and sorting, then focus the search box (Alt+R).", "No search, filters or sorting to reset.");
            WorkspacePicker.SetActionState(resetAdvanced, AdvancedFiltersActive(), "Reset only the advanced filters.", "No advanced filters are active.");
            WorkspacePicker.SetActionState(swap, invalidDates, "Swap start and through dates.", "Available when the start date is later than the through date.");
            WorkspacePicker.SetActionState(clear, merged.Length > 0, "Delete all stored local session summaries after confirmation.", "No saved history to delete.");
            int advancedCount = AdvancedFilterCount();
            advanced.Header = advancedCount == 0 ? "Dates, duration, progress and page options" : $"Dates, duration, progress and page options ({advancedCount} active)";
            advanced.ToolTip = advancedCount == 0
                ? "Optional date, duration, progress, search-scope and page-size filters. Press Alt+A to expand or collapse."
                : $"Optional advanced filters ({advancedCount} active). Press Alt+A to expand or collapse; use Reset advanced filters inside to clear them.";
            System.Windows.Automation.AutomationProperties.SetHelpText(advanced, advancedCount == 0
                ? "Holds optional history filters that apply only to this view. Press Alt+A from outside a text box or combo box to expand or collapse."
                : $"{advancedCount} advanced history filter(s) active in this view. Expand to review them or use Reset advanced filters. Press Alt+A from outside a text box or combo box to expand or collapse.");
            string advancedExpansion = advanced.IsExpanded ? "expanded" : "collapsed";
            System.Windows.Automation.AutomationProperties.SetItemStatus(advanced,
                $"Advanced history filters are {advancedExpansion} with {advancedCount:N0} active advanced option(s). Press Alt+A to toggle; changing filters affects only this view and saved records stay unchanged.");
            page = FocusDashboardTools.ClampPage(page, filtered.Length, pageSize);
            var visible = filtered.Skip(page * pageSize).Take(pageSize).ToArray();
            var total = FocusHistoryTotals.Calculate(filtered);
            var all = FocusHistoryTotals.Calculate(merged);
            long breakCount = filtered.Aggregate(0L, (count, record) => count + record.BreakCount);
            decimal averageElapsed = filtered.Length == 0 ? 0 : filtered.Sum(record => (decimal)record.ElapsedSeconds) / filtered.Length;
            totals.Text = $"Matching elapsed: {FocusHistoryTotals.FormatDuration(total.ElapsedSeconds)} · Non-break: {FocusHistoryTotals.FormatDuration(total.NonBreakSeconds)} · Breaks: {FocusHistoryTotals.FormatDuration(total.BreakSeconds)}" +
                $"\nMatching sessions: {filtered.Length:N0} · Recorded breaks: {breakCount:N0} · Average recorded elapsed per session: {FocusHistoryTotals.FormatDuration(averageElapsed)}" +
                $"\nAll recorded elapsed: {FocusHistoryTotals.FormatDuration(all.ElapsedSeconds)}";
            System.Windows.Automation.AutomationProperties.SetItemStatus(totals,
                totals.Text + " Recorded time is not activity measurement; totals are view-only and exclude unrecorded time.");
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
            bool hasPreviousPage = page > 0;
            bool hasNextPage = (long)(page + 1) * pageSize < filtered.Length;
            WorkspacePicker.SetActionState(firstPage, hasPreviousPage, "First page (Ctrl+Home)", "Already on the first page.");
            WorkspacePicker.SetActionState(previous, hasPreviousPage, "Previous page (Ctrl+PageUp)", "Already on the first page.");
            WorkspacePicker.SetActionState(next, hasNextPage, "Next page (Ctrl+PageDown)", filtered.Length == 0 ? "No matching sessions to page through." : "Already on the last page.");
            WorkspacePicker.SetActionState(lastPage, hasNextPage, "Last page (Ctrl+End)", filtered.Length == 0 ? "No matching sessions to page through." : "Already on the last page.");
            int pageCount = filtered.Length == 0 ? 0 : (filtered.Length - 1) / pageSize + 1;
            string firstPageStatus = hasPreviousPage
                ? $"First page ready: jumps from page {page + 1:N0} of {pageCount:N0} to page 1. View-only paging; saved records stay unchanged."
                : (pageCount == 0 ? "First page unavailable: no matching sessions to page through." : "First page unavailable: already on page 1 of " + pageCount.ToString("N0") + ".");
            string previousPageStatus = hasPreviousPage
                ? $"Previous page ready: moves from page {page + 1:N0} to page {page:N0} of {pageCount:N0}. View-only paging; saved records stay unchanged."
                : (pageCount == 0 ? "Previous page unavailable: no matching sessions to page through." : "Previous page unavailable: already on page 1 of " + pageCount.ToString("N0") + ".");
            string nextPageStatus = hasNextPage
                ? $"Next page ready: moves from page {page + 1:N0} to page {page + 2:N0} of {pageCount:N0}. View-only paging; saved records stay unchanged."
                : (filtered.Length == 0 ? "Next page unavailable: no matching sessions to page through." : "Next page unavailable: already on the last page, " + pageCount.ToString("N0") + ".");
            string lastPageStatus = hasNextPage
                ? $"Last page ready: jumps from page {page + 1:N0} to page {pageCount:N0}. View-only paging; saved records stay unchanged."
                : (filtered.Length == 0 ? "Last page unavailable: no matching sessions to page through." : "Last page unavailable: already on the last page, " + pageCount.ToString("N0") + ".");
            System.Windows.Automation.AutomationProperties.SetItemStatus(firstPage, firstPageStatus);
            System.Windows.Automation.AutomationProperties.SetItemStatus(previous, previousPageStatus);
            System.Windows.Automation.AutomationProperties.SetItemStatus(next, nextPageStatus);
            System.Windows.Automation.AutomationProperties.SetItemStatus(lastPage, lastPageStatus);
            pageLabel.Text = filtered.Length == 0 ? "No pages" : $"Page {page + 1} of {pageCount}";
            pageJump.ToolTip = pageCount <= 1 ? (pageCount == 0 ? "No results to page through." : "All matching sessions fit on one page.") : $"Jump directly to a history page · page {page + 1:N0} of {pageCount:N0}.";
            System.Windows.Automation.AutomationProperties.SetHelpText(pageJump, pageJump.ToolTip + (pageCount == 0 ? "" : $" Current page {page + 1:N0} of {pageCount:N0}."));
            updatingPageJump = true;
            try
            {
                string[] pageItems = Enumerable.Range(1, pageCount).Select(number => number.ToString()).ToArray();
                if (pageJump.ItemsSource is not string[] existingPages || !existingPages.SequenceEqual(pageItems))
                    pageJump.ItemsSource = pageItems;
                pageJump.SelectedIndex = pageCount == 0 ? -1 : Math.Min(page, pageCount - 1);
                pageJump.IsEnabled = pageCount > 1;
            }
            finally { updatingPageJump = false; }
            int activeViewCount = AdvancedFilterCount() + (string.IsNullOrWhiteSpace(search.Text) ? 0 : 1) +
                (state.SelectedIndex > 0 ? 1 : 0) + (sort.SelectedIndex > 0 ? 1 : 0) + (reverseOrder.IsChecked == true ? 1 : 0);
            emptyPanel.Visibility = filtered.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            emptyReset.Visibility = merged.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            emptyReset.IsEnabled = reset.IsEnabled;
            emptyReset.Content = activeViewCount > 0 ? "Show all sessions (Alt+R)" : "Show all sessions";
            System.Windows.Automation.AutomationProperties.SetName(emptyReset, emptyReset.Content?.ToString() ?? "Show all sessions");
            WorkspacePicker.SetActionState(emptyReset, reset.IsEnabled,
                activeViewCount > 0 ? $"Clear {activeViewCount} active view option(s) and show every saved session." : "Show every saved session; no view filters are active.",
                "No saved sessions are available to reset.");
            emptyState.Text = merged.Length == 0
                ? "No recorded sessions yet. Enable recording in Focus tools."
                : activeViewCount == 0
                    ? "No sessions are visible in this view. Refresh history to try again."
                    : $"No matching sessions across {activeViewCount} active view option(s). Adjust the filters or choose Show all sessions (Alt+R).";
            System.Windows.Automation.AutomationProperties.SetItemStatus(emptyState,
                emptyState.Text + " Empty-state guidance only; adjusting filters or resetting changes this view, not saved records.");
            string emptyResetState = emptyPanel.Visibility != Visibility.Visible
                ? "Show all sessions appears only when no matching rows are visible."
                : (reset.IsEnabled
                    ? $"Show all sessions ready: clears {activeViewCount:N0} active view option(s) and shows every saved session. View-only reset; saved records stay unchanged."
                    : "Show all sessions is visible but no saved sessions are available to show.");
            System.Windows.Automation.AutomationProperties.SetItemStatus(emptyReset, emptyResetState);
            string shortcutState = shortcutsHelp.IsExpanded ? "expanded" : "collapsed";
            System.Windows.Automation.AutomationProperties.SetItemStatus(shortcutsHelp,
                $"History shortcuts and data rules are {shortcutState}. Read-only reference; opening or closing changes no filter, selection, saved record or task.");
            int first = filtered.Length == 0 ? 0 : page * pageSize + 1;
            string pagePosition = filtered.Length == 0 ? "No matching session rows on this page." :
                $"{visible.Length:N0} row(s) on page {page + 1:N0} of {pageCount:N0}; showing {first:N0}–{first + visible.Length - 1:N0} of {filtered.Length:N0} matching sessions.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(list, pagePosition);
            string listGuidance = filtered.Length == 0
                ? "No matching session rows are visible. Adjust filters, reset the view or refresh history."
                : $"{pagePosition} Use Up or Down to move; Alt+Up or Alt+Down selects the previous or next record; Ctrl+PageUp or PageDown changes page; Ctrl+C copies the selected session; the row menu offers more actions.";
            list.ToolTip = listGuidance;
            System.Windows.Automation.AutomationProperties.SetHelpText(list, listGuidance + " Selection and navigation never change saved records.");
            System.Windows.Automation.AutomationProperties.SetItemStatus(pageLabel, pageLabel.Text);
            System.Windows.Automation.AutomationProperties.SetItemStatus(pageJump, pageCount == 0 ? "No pages available." : $"Current page {page + 1:N0} of {pageCount:N0}.");
            var activeParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(search.Text)) activeParts.Add($"search \"{search.Text}\"");
            if (exactTask is not null) activeParts.Add("task " + exactTask);
            if (state.SelectedIndex > 0) activeParts.Add(state.SelectedItem?.ToString() ?? "state filter");
            if (advancedCount > 0) activeParts.Add($"{advancedCount} advanced filter(s)");
            if (sort.SelectedIndex > 0) activeParts.Add("sort " + (sort.SelectedItem?.ToString() ?? "custom"));
            if (reverseOrder.IsChecked == true) activeParts.Add("reversed order");
            if (excludeLive.IsChecked == true) activeParts.Add("current session hidden");
            string activeSummary = activeParts.Count == 0 ? "" : "Active view: " + string.Join(" · ", activeParts) + " · ";
            status.Text = activeSummary + $"{savedCount} saved sessions · {first}–{page * pageSize + visible.Length} of {filtered.Length} matching ({merged.Length} total) · {skipped} unreadable files skipped." +
                "\nTotals exclude unrecorded time. Delete history applies to all records." +
                (liveId is null ? "" : "\nCurrent opted-in session included once.") +
                (readError is null ? "" : "\n" + readError) +
                (error() is { } problem ? "\n" + problem : "") +
                (lastRefresh is null ? "" : $"\nLast refreshed {lastRefresh.Value:t}.") +
                (merged.Length > 0 && filtered.Length == 0 ? "\nNo matches. Choose Show all sessions or press Alt+R to see every recorded session." : "") +
                (merged.Length == 0 ? "\nNo recorded sessions yet. Enable recording in Focus tools." : "");
            search.ToolTip = $"Type to filter. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Escape clears; Ctrl+Backspace clears; Alt+Down moves to results.";
            System.Windows.Automation.AutomationProperties.SetHelpText(search, search.ToolTip.ToString());
            string searchState = string.IsNullOrWhiteSpace(search.Text)
                ? "Search is empty."
                : $"Search text is active ({search.Text.Length:N0} character(s)).";
            string searchScopeState = searchScope.SelectedItem?.ToString() ?? "Task and outcome";
            string matchCaseState = caseSensitive.IsChecked == true ? "Match case is on." : "Match case is off.";
            string wholeWordState = wholeWord.IsChecked == true ? "Whole words only." : "Partial words allowed.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(search,
                $"{searchState} Scope: {searchScopeState}. {matchCaseState} {wholeWordState} {filtered.Length:N0} matching session(s) of {merged.Length:N0}. View-only filter.");
            string stateStatus = state.SelectedIndex switch
            {
                1 => "in-progress checkpoints",
                2 => "finalized records",
                _ => "all records"
            };
            System.Windows.Automation.AutomationProperties.SetItemStatus(state,
                $"State filter: {stateStatus}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. View-only filter; saved records stay unchanged.");
            string sortStatus = sort.SelectedItem?.ToString() ?? "Newest first";
            string reverseStatus = reverseOrder.IsChecked == true ? "Reversed." : "Not reversed.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(sort,
                $"Sort order: {sortStatus}. {reverseStatus} {filtered.Length:N0} matching session(s). View-only ordering; saved records stay unchanged.");
            System.Windows.Automation.AutomationProperties.SetItemStatus(reverseOrder,
                reverseOrder.IsChecked == true
                    ? "Reverse sort is on: displayed order is reversed; the selected sort field is unchanged."
                    : "Reverse sort is off: displayed order follows the selected sort field only.");
            bool elapsedConflict = Math.Max(minimum, workMinutes) > maximum;
            bool workConflict = workMinutes > 0 && maximumWorkMinutes != int.MaxValue && workMinutes > maximumWorkMinutes;
            string minimumDurationState = minimumDuration.SelectedItem?.ToString() ?? "Any duration";
            System.Windows.Automation.AutomationProperties.SetItemStatus(minimumDuration,
                $"Minimum recorded elapsed filter: {minimumDurationState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}." +
                (elapsedConflict ? " Conflicts with the maximum elapsed filter; matching pauses until corrected." : " No elapsed-range conflict.") +
                " Recorded time is not activity measurement; view-only filter.");
            string maxTimeState = maxTime.SelectedItem?.ToString() ?? "No maximum";
            System.Windows.Automation.AutomationProperties.SetItemStatus(maxTime,
                $"Maximum recorded elapsed filter: {maxTimeState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}." +
                (elapsedConflict ? " Conflicts with the minimum elapsed filter; matching pauses until corrected." : " No elapsed-range conflict.") +
                " View-only filter; saved records stay unchanged.");
            string minimumWorkState = minimumWork.SelectedItem?.ToString() ?? "Any interval";
            System.Windows.Automation.AutomationProperties.SetItemStatus(minimumWork,
                $"Minimum recorded non-break filter: {minimumWorkState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}." +
                (workConflict ? " Conflicts with the maximum non-break filter; matching pauses until corrected." : " No non-break-range conflict.") +
                " Recorded time is not activity measurement; view-only filter.");
            string maximumWorkState = maximumWork.SelectedItem?.ToString() ?? "No non-break maximum";
            System.Windows.Automation.AutomationProperties.SetItemStatus(maximumWork,
                $"Maximum recorded non-break filter: {maximumWorkState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}." +
                (workConflict ? " Conflicts with the minimum non-break filter; matching pauses until corrected." : " No non-break-range conflict.") +
                " View-only filter; saved records stay unchanged.");
            string goalState = goal.SelectedItem?.ToString() ?? "Any target";
            System.Windows.Automation.AutomationProperties.SetItemStatus(goal,
                $"Numeric progress filter: {goalState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Empty targets stay separate from reached or below-target states; view-only filter.");
            string checklistState = checklist.SelectedItem?.ToString() ?? "Any checklist";
            System.Windows.Automation.AutomationProperties.SetItemStatus(checklist,
                $"Checklist filter: {checklistState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Empty checklists never count as all checked; view-only filter.");
            string searchFieldsState = searchScope.SelectedItem?.ToString() ?? "Task and outcome";
            System.Windows.Automation.AutomationProperties.SetItemStatus(searchScope,
                $"Search field filter: {searchFieldsState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Applies only while search text is present; view-only filter.");
            string exactTaskState = exactTask is null ? "Any task" : $"only task {exactTask}";
            System.Windows.Automation.AutomationProperties.SetItemStatus(taskSelect,
                $"Exact task filter: {exactTaskState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Choosing Any task clears only this filter; saved records stay unchanged.");
            string unitState = selectedUnit is null ? "Any unit" : $"only unit {selectedUnit}";
            System.Windows.Automation.AutomationProperties.SetItemStatus(unitFilter,
                $"Progress unit filter: {unitState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. View-only filter; saved records stay unchanged.");
            string pageSizeState = pageSizeChoice.SelectedItem?.ToString() ?? pageSize.ToString();
            System.Windows.Automation.AutomationProperties.SetItemStatus(pageSizeChoice,
                $"Records per page: {pageSizeState}. {visible.Length:N0} row(s) visible on page {page + 1:N0} of {pageCount:N0} from {filtered.Length:N0} matching session(s). View-only page size; saved records stay unchanged.");
            string breaksState = breaksOnly.IsChecked == true ? "only sessions with recorded breaks" : "any session";
            string uninterruptedState = uninterrupted.IsChecked == true ? "exclusive: only sessions with no recorded breaks" : "not exclusive";
            System.Windows.Automation.AutomationProperties.SetItemStatus(breaksOnly,
                $"Has recorded breaks filter: {breaksState}. {uninterruptedState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. View-only filter; saved records stay unchanged.");
            System.Windows.Automation.AutomationProperties.SetItemStatus(uninterrupted,
                $"No recorded breaks filter: {(uninterrupted.IsChecked == true ? "only sessions with zero recorded breaks" : "any break count")}. Has recorded breaks: {(breaksOnly.IsChecked == true ? "on" : "off")}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. View-only filter; saved records stay unchanged.");
            string liveState = liveId is null ? "no live session is currently recorded" : excludeLive.IsChecked == true ? "current live session is hidden from rows only" : "current live session is included once";
            System.Windows.Automation.AutomationProperties.SetItemStatus(excludeLive,
                $"Hide current session filter: {liveState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. The live record stays saved; view-only filter.");
            string searchActive = string.IsNullOrWhiteSpace(search.Text) ? "Search text is empty" : $"Search text has {search.Text.Length:N0} character(s)";
            System.Windows.Automation.AutomationProperties.SetItemStatus(caseSensitive,
                $"Match case filter: {(caseSensitive.IsChecked == true ? "on" : "off")}. {searchActive}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Applies only while search text is present; view-only.");
            System.Windows.Automation.AutomationProperties.SetItemStatus(wholeWord,
                $"Match whole words filter: {(wholeWord.IsChecked == true ? "on" : "off")}. {searchActive}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Applies only while search text is present; view-only.");
            string minimumBreaksState = minimumBreaks.SelectedItem?.ToString() ?? "Any break count";
            System.Windows.Automation.AutomationProperties.SetItemStatus(minimumBreaks,
                $"Minimum recorded break count filter: {minimumBreaksState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. View-only filter; saved records stay unchanged.");
            string timeOfDayState = timeOfDay.SelectedItem?.ToString() ?? "Any time of day";
            System.Windows.Automation.AutomationProperties.SetItemStatus(timeOfDay,
                $"Start time of day filter: {timeOfDayState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Uses each session's local start time; view-only filter.");
            string dayOfWeekState = dayOfWeek.SelectedItem?.ToString() ?? "Any day";
            System.Windows.Automation.AutomationProperties.SetItemStatus(dayOfWeek,
                $"Start day of week filter: {dayOfWeekState}. {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Uses each session's local start date; view-only filter.");
            string feedbackStatus = string.IsNullOrWhiteSpace(dateFeedback.Text) ? "No date or duration conflict is active." : "Filter validation: " + dateFeedback.Text;
            System.Windows.Automation.AutomationProperties.SetItemStatus(dateFeedback,
                $"{feedbackStatus} {filtered.Length:N0} matching session(s) of {merged.Length:N0}. Saved records stay unchanged.");
            string refreshState = autoRefresh.IsChecked == true ? "Automatic refresh is on; local history is re-read every 5 seconds." : "Automatic refresh is off; use Refresh or F5.";
            string refreshTime = lastRefresh is null ? "No refresh time recorded yet." : $"Last refreshed {lastRefresh.Value:t}.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(autoRefresh,
                $"{refreshState} {refreshTime} {filtered.Length:N0} matching session(s) of {merged.Length:N0}. View-only refresh; saved records stay unchanged.");
            UpdateSelectedSummary();
            viewSummary = status.Text + Environment.NewLine + totals.Text + Environment.NewLine + selectedSummary.Text;
            WorkspacePicker.SetActionState(copyView, true, "Copy the current history view summary, filters and selected session details without changing saved history.", "Render the history view first.");
        }
        void RefreshFromUser()
        {
            Refresh();
            feedback.Text = lastRefresh is null
                ? "Could not refresh history." + (readError is null ? "" : " " + readError)
                : $"Refreshed {lastRefresh.Value:t} · {merged.Length:N0} saved session(s)." + (readError is null ? "" : " " + readError);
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
                lastRefresh = DateTime.Now;
            }
            catch (Exception exception)
            {
                readError = "Could not refresh history; showing last readable snapshot: " + exception.Message;
            }
            bool previousResetting = resetting;
            resetting = true;
            try
            {
                string[] taskNames = merged.Select(record => record.Task).Where(name => !string.IsNullOrWhiteSpace(name))
                    .Concat(exactTask is null ? Array.Empty<string>() : new[] { exactTask })
                    .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();
                string[] taskItems = new[] { "Any task" }.Concat(taskNames).ToArray();
                if (taskSelect.ItemsSource is not string[] currentTasks || !currentTasks.SequenceEqual(taskItems))
                    taskSelect.ItemsSource = taskItems;
                int taskIndex = 0;
                if (exactTask is not null)
                    for (int index = 1; index < taskItems.Length; index++)
                        if (string.Equals(taskItems[index], exactTask, StringComparison.OrdinalIgnoreCase))
                        {
                            taskIndex = index;
                            break;
                        }
                taskSelect.SelectedIndex = taskIndex;
                string[] units = merged.Select(record => record.Unit).Where(unit => !string.IsNullOrWhiteSpace(unit))
                    .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(unit => unit, StringComparer.OrdinalIgnoreCase).ToArray();
                string[] unitItems = new[] { "Any unit" }.Concat(units).ToArray();
                if (unitFilter.ItemsSource is not string[] currentUnits || !currentUnits.SequenceEqual(unitItems))
                    unitFilter.ItemsSource = unitItems;
                int unitIndex = 0;
                if (selectedUnit is not null)
                {
                    for (int index = 1; index < unitItems.Length; index++)
                        if (string.Equals(unitItems[index], selectedUnit, StringComparison.OrdinalIgnoreCase))
                        {
                            unitIndex = index;
                            break;
                        }
                    if (unitIndex == 0)
                        selectedUnit = null;
                }
                unitFilter.SelectedIndex = unitIndex;
            }
            finally { resetting = previousResetting; }
            Render();
        }
        FocusSessionRecord? SelectedRecord() => list.SelectedItem is HistoryRow row ? merged.FirstOrDefault(record => record.Id == row.Id) : null;
        void CopyHistory(string value, string subject = "history text") => WorkspacePicker.CopyText(value, message => feedback.Text = message, subject);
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
            var historyFilters = WorkspacePicker.MenuGroup(menu, "Filter by session", "Search");
            var sessionCopy = WorkspacePicker.MenuGroup(menu, "Copy session details", "Copy");
            var summaries = WorkspacePicker.MenuGroup(menu, "Review matching sessions", "History");
            string[] views = { "Daily totals", "Weekday patterns", "Task activity spans", "Latest progress by task", "Break frequency" };
            foreach (var (title, index) in views.Select((value, i) => (value, i)))
                WorkspacePicker.MenuAction(summaries, title + "…",
                    () => WorkspaceDialog.ShowReport(this, title, SessionReview.Describe(matchingRecords, index)),
                    matchingRecords.Length > 0, "History", "No matching sessions.");
            var resultCopy = WorkspacePicker.MenuGroup(menu, "Copy results", "Copy");
            WorkspacePicker.MenuButton(resultCopy, copyView);
            WorkspacePicker.MenuButton(resultCopy, copyMatching);
            WorkspacePicker.MenuAction(historyFilters, "Only this task", () => SetExactTask(selected?.Task), selected is not null, "Search");
            WorkspacePicker.MenuAction(historyFilters, "All tasks (keep other filters)", () => SetExactTask(null), exactTask is not null, "Refresh");
            WorkspacePicker.MenuAction(historyFilters, "Same local start day", () =>
            {
                if (selected is not null)
                    Range(selected.Started.ToLocalTime().Date, selected.Started.ToLocalTime().Date);
            }, selected is not null, "Calendar");
            WorkspacePicker.MenuAction(historyFilters, "Only this unit", () => SetExactUnit(selected?.Unit), selected is not null && !string.IsNullOrWhiteSpace(selected.Unit), "Search");
            WorkspacePicker.MenuAction(historyFilters, "All units (keep other filters)", () => SetExactUnit(null), selectedUnit is not null, "Refresh");
            WorkspacePicker.MenuAction(resultCopy, "Copy matching task totals", () => CopyHistory(string.Join(Environment.NewLine,
                matchingRecords.GroupBy(record => record.Task, StringComparer.OrdinalIgnoreCase).OrderBy(group => group.Key)
                .Select(group => $"{group.Key} · {group.Count()} sessions · non-break {FocusHistoryTotals.FormatDuration(FocusHistoryTotals.Calculate(group.ToArray()).NonBreakSeconds)}"))),
                matchingRecords.Length > 0, "Copy");
            WorkspacePicker.MenuAction(sessionCopy, "Copy timestamps with UTC offsets", () =>
            {
                if (selected is not null)
                    CopyHistory($"Start {selected.Started:O}{Environment.NewLine}End or checkpoint {selected.Ended:O}");
            }, selected is not null, "Copy");
            WorkspacePicker.MenuAction(sessionCopy, "Copy selected progress", () =>
            {
                if (selected is not null)
                    CopyHistory($"{selected.Task} · {selected.Completed} {selected.Unit} · target {(selected.Target == 0 ? "unset" : selected.Target.ToString())} · {selected.CompletedSteps}/{selected.Steps} checked");
            }, selected is not null, "Copy");
            WorkspacePicker.MenuAction(resultCopy, "Copy current page", () => CopyHistory(string.Join(Environment.NewLine + Environment.NewLine, rows.Select(row => row.Title + Environment.NewLine + row.Detail))), rows.Length > 0, "Copy");
            WorkspacePicker.MenuAction(resultCopy, "Copy matching time totals", () => CopyHistory(totals.Text, "matching time totals"), matchingRecords.Length > 0, "Copy", "No matching sessions to summarize.");
            WorkspacePicker.MenuAction(resultCopy, "Copy matching sessions as CSV", () => CopyHistory(Csv(matchingRecords, liveId), "matching sessions as CSV"), matchingRecords.Length > 0, "Copy", "No matching sessions to export.");
            WorkspacePicker.MenuAction(sessionCopy, "Copy selected task name", () => { if (selected is not null) CopyHistory(selected.Task); }, selected is not null, "Copy");
            WorkspacePicker.MenuAction(sessionCopy, "Copy selected time breakdown", () =>
            {
                if (selected is not null)
                    CopyHistory($"Elapsed: {FocusHistoryTotals.FormatDuration(selected.ElapsedSeconds)}{Environment.NewLine}Non-break: {FocusHistoryTotals.FormatDuration(Math.Max(0, selected.ElapsedSeconds - selected.BreakSeconds))}{Environment.NewLine}Breaks: {FocusHistoryTotals.FormatDuration(selected.BreakSeconds)}");
            }, selected is not null, "Copy");
            WorkspacePicker.MenuAction(sessionCopy, "Copy selected as tab-separated row", () =>
            {
                if (selected is null)
                    return;
                string outcome = selected.DisplayOutcome(selected.Id == liveId ? true : selected.Outcome == FocusSessionRecord.InProgress ? selected.OwnerAlive() : null);
                string[] headers = { "Task", "Started", "Ended", "Outcome", "ElapsedSeconds", "BreakSeconds", "Breaks", "Unit", "Target", "Completed", "Steps", "CompletedSteps" };
                string[] values =
                {
                    selected.Task, selected.Started.ToString("O"), selected.Ended.ToString("O"), outcome,
                    selected.ElapsedSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    selected.BreakSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    selected.BreakCount.ToString(System.Globalization.CultureInfo.InvariantCulture), selected.Unit,
                    selected.Target.ToString(System.Globalization.CultureInfo.InvariantCulture), selected.Completed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    selected.Steps.ToString(System.Globalization.CultureInfo.InvariantCulture), selected.CompletedSteps.ToString(System.Globalization.CultureInfo.InvariantCulture)
                };
                string[] clean = values.Select(value => value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')).ToArray();
                CopyHistory(string.Join("\t", headers) + Environment.NewLine + string.Join("\t", clean));
            }, selected is not null, "Copy");
            menu.Items.Add(new Separator());
            WorkspacePicker.MenuAction(menu, "Locate current session (reset filters)", LocateCurrent, liveId.HasValue, "Search", "No current recorded session to locate.");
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
        foreach (var option in new[] { goal, checklist, maxTime, minimumWork })
            option.SelectionChanged += (_, _) => FilterChanged();
        uninterrupted.Checked += (_, _) => { breaksOnly.IsChecked = false; FilterChanged(); };
        uninterrupted.Unchecked += (_, _) => FilterChanged();
        breaksOnly.Checked += (_, _) => { uninterrupted.IsChecked = false; FilterChanged(); };
        breaksOnly.Unchecked += (_, _) => FilterChanged();
        pageSizeChoice.SelectionChanged += (_, _) =>
        {
            int[] sizes = { 25, 50, 100, 200 };
            int firstVisibleIndex = page * pageSize;
            pageSize = sizes[Math.Clamp(pageSizeChoice.SelectedIndex, 0, sizes.Length - 1)];
            page = firstVisibleIndex / pageSize;
            Render();
            feedback.Text = $"Showing up to {pageSize} history record(s) per page.";
        };
        searchScope.SelectionChanged += (_, _) => FilterChanged();
        reverseOrder.Checked += (_, _) =>
        {
            System.Windows.Automation.AutomationProperties.SetHelpText(reverseOrder, "Reverse sort is on: matching records are shown in reverse order; the selected sort field is unchanged.");
            FilterChanged();
        };
        reverseOrder.Unchecked += (_, _) =>
        {
            System.Windows.Automation.AutomationProperties.SetHelpText(reverseOrder, "Reverse sort is off: matching records follow the selected sort field only.");
            FilterChanged();
        };
        pageJump.SelectionChanged += (_, _) =>
        {
            if (updatingPageJump || pageJump.SelectedIndex < 0)
                return;
            page = pageJump.SelectedIndex;
            Render();
        };
        timeOfDay.SelectionChanged += (_, _) => FilterChanged();
        dayOfWeek.SelectionChanged += (_, _) => FilterChanged();
        minimumBreaks.SelectionChanged += (_, _) => FilterChanged();
        maximumWork.SelectionChanged += (_, _) => FilterChanged();
        caseSensitive.Click += (_, _) => FilterChanged();
        wholeWord.Click += (_, _) => FilterChanged();
        taskSelect.SelectionChanged += (_, _) =>
        {
            if (resetting)
                return;
            exactTask = taskSelect.SelectedIndex > 0 ? taskSelect.SelectedItem as string : null;
            FilterChanged();
        };
        unitFilter.SelectionChanged += (_, _) =>
        {
            if (resetting)
                return;
            selectedUnit = unitFilter.SelectedIndex > 0 ? unitFilter.SelectedItem as string : null;
            FilterChanged();
        };
        resetAdvanced.Click += (_, _) => ResetAdvancedFilters();
        emptyReset.Click += (_, _) => ResetFilters();
        excludeLive.Checked += (_, _) => FilterChanged();
        excludeLive.Unchecked += (_, _) => FilterChanged();
        list.SelectionChanged += (_, _) => UpdateSelectedSummary();
        WorkspacePicker.RowMenu(list, menu => { WorkspacePicker.MenuButton(menu, copy); menu.Items.Add(new Separator()); PopulateHistoryMenu(menu); },
            () => feedback.Text = "No visible session rows to act on.");
        PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.Escape && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None &&
                search.Text.Length > 0 && System.Windows.Input.Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase &&
                System.Windows.Input.Keyboard.FocusedElement is not ComboBox)
            {
                search.Clear();
                search.Focus();
                feedback.Text = "Search cleared; other history filters remain.";
                args.Handled = true;
            }
            else if (args.Key == System.Windows.Input.Key.F5 && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None)
            {
                RefreshFromUser();
                args.Handled = true;
            }
            else if (args.Key == System.Windows.Input.Key.F && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
                args.Handled = true;
            }
            else if (args.Key == System.Windows.Input.Key.R && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Alt && reset.IsEnabled)
            {
                reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, reset));
                args.Handled = true;
            }
            else if (args.Key == System.Windows.Input.Key.A && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Alt &&
                System.Windows.Input.Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase &&
                System.Windows.Input.Keyboard.FocusedElement is not ComboBox)
            {
                advanced.IsExpanded = !advanced.IsExpanded;
                feedback.Text = advanced.IsExpanded ? "Advanced history filters expanded." : "Advanced history filters collapsed.";
                args.Handled = true;
            }
            else if (args.Key == System.Windows.Input.Key.C && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control &&
                System.Windows.Input.Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase && copy.IsEnabled && list.IsKeyboardFocusWithin)
            {
                copy.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, copy));
                args.Handled = true;
            }
            else if ((args.Key is System.Windows.Input.Key.Up or System.Windows.Input.Key.Down) &&
                System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Alt &&
                System.Windows.Input.Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase &&
                System.Windows.Input.Keyboard.FocusedElement is not ComboBox && list.Items.Count > 0)
            {
                int index = list.SelectedIndex;
                int nextRecord = index < 0 ? 0 : Math.Clamp(index + (args.Key == System.Windows.Input.Key.Up ? -1 : 1), 0, list.Items.Count - 1);
                if (nextRecord != index)
                {
                    list.SelectedIndex = nextRecord;
                    WorkspacePicker.FocusResults(list);
                    UpdateSelectedSummary();
                }
                args.Handled = true;
            }
            else if (System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control &&
                System.Windows.Input.Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase &&
                args.Key is System.Windows.Input.Key.PageUp or System.Windows.Input.Key.PageDown or System.Windows.Input.Key.Home or System.Windows.Input.Key.End)
            {
                Button target = args.Key switch
                {
                    System.Windows.Input.Key.PageUp => previous,
                    System.Windows.Input.Key.PageDown => next,
                    System.Windows.Input.Key.Home => firstPage,
                    _ => lastPage
                };
                if (target.IsEnabled)
                {
                    target.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, target));
                    args.Handled = true;
                }
            }
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.Escape && search.Text.Length > 0)
            {
                search.Clear();
                search.Focus();
                feedback.Text = "Search cleared; other history filters remain.";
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
        refresh.Click += (_, _) => RefreshFromUser();
        autoRefresh.Checked += (_, _) =>
        {
            feedback.Text = "Automatic refresh is on. The view re-reads local history every 5 seconds without changing saved records.";
            autoRefresh.ToolTip = "Automatic refresh is on; the view re-reads local history every 5 seconds without changing saved records or the current selection. Press F5 to refresh now.";
            System.Windows.Automation.AutomationProperties.SetName(autoRefresh, "Automatically refresh history every 5 seconds (on)");
            System.Windows.Automation.AutomationProperties.SetHelpText(autoRefresh, autoRefresh.ToolTip.ToString());
        };
        autoRefresh.Unchecked += (_, _) =>
        {
            feedback.Text = "Automatic refresh is off. Use Refresh (F5) to read local history again.";
            autoRefresh.ToolTip = "Automatic refresh is off; local history is only re-read when you choose Refresh (F5).";
            System.Windows.Automation.AutomationProperties.SetName(autoRefresh, "Automatically refresh history every 5 seconds (off)");
            System.Windows.Automation.AutomationProperties.SetHelpText(autoRefresh, autoRefresh.ToolTip.ToString());
        };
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

    /// <summary>Formats matching records as RFC 4180 CSV for spreadsheets without changing stored history.</summary>
    /// <param name="records">Matching records in current display order.</param>
    /// <param name="liveId">Current live session identity, if one is recorded.</param>
    /// <returns>Header row followed by one quoted row per record.</returns>
    internal static string Csv(FocusSessionRecord[] records, Guid? liveId)
    {
        static string Escape(string value) => value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
        var lines = new List<string>
        {
            "Task,Started,Ended,Outcome,ElapsedSeconds,BreakSeconds,Breaks,Unit,Target,Completed,Steps,CompletedSteps"
        };
        foreach (var record in records)
        {
            string outcome = record.DisplayOutcome(record.Id == liveId ? true : record.Outcome == FocusSessionRecord.InProgress ? record.OwnerAlive() : null);
            string[] values =
            {
                record.Task, record.Started.ToString("O"), record.Ended.ToString("O"), outcome,
                record.ElapsedSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.BreakSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.BreakCount.ToString(System.Globalization.CultureInfo.InvariantCulture), record.Unit,
                record.Target.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.Completed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.Steps.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.CompletedSteps.ToString(System.Globalization.CultureInfo.InvariantCulture)
            };
            lines.Add(string.Join(",", values.Select(Escape)));
        }
        return string.Join(Environment.NewLine, lines);
    }
}
