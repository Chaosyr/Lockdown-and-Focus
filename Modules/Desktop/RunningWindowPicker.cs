using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lockdown_and_Focus.Desktop;

/// <summary>Reviews verified running-window candidates without launching or attaching them.</summary>
internal sealed class RunningWindowPicker : Window
{
    private sealed record Choice(RunningApplications.Entry Entry)
    {
        public string Title => Entry.Label;
        /// <summary>Window caption without the process suffix added during discovery.</summary>
        public string Caption
        {
            get
            {
                string suffix = $" (PID {Entry.Id})";
                return Title.EndsWith(suffix, StringComparison.Ordinal) ? Title[..^suffix.Length] : Title;
            }
        }
        public string Detail => "Process " + Entry.Id + " · Started " + Entry.StartTime.ToString("g");
    }

    /// <summary>Only the visible, explicitly selected results are returned after confirmation.</summary>
    internal RunningApplications.Entry[] Result { get; private set; } = Array.Empty<RunningApplications.Entry>();

    /// <summary>Uses the caller's existing candidate discovery and exclusion rules, including on refresh.</summary>
    internal RunningWindowPicker(string path, IReadOnlyList<RunningApplications.Entry> initial, Func<List<RunningApplications.Entry>> discover,
        bool additional, bool multiple)
    {
        Title = multiple ? "Add open windows" : "Select running application";
        Width = 860; Height = 650; MinWidth = 340; MinHeight = 380;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var list = new ListBox { SelectionMode = multiple ? SelectionMode.Extended : SelectionMode.Single };
        WorkspacePicker.Describe(list, "Title", "Detail");
        System.Windows.Automation.AutomationProperties.SetName(list, "Matching application windows");
        System.Windows.Automation.AutomationProperties.SetHelpText(list, "Choose one or more windows from the current discovery results. Use arrow keys, and Ctrl or Shift for multi-selection when enabled." + (multiple ? " Press Ctrl+A in the list to select every visible window." : "") + " Selection changes nothing until an explicit action confirms it.");
        list.ToolTip = "Select matching windows. Right-click a row for copy and confirmation actions. Selection never changes process ownership or the native window.";
        var header = WorkspaceDialog.Heading(Title, "App", multiple
            ? "Select documents to add as inactive tabs. Hidden filtered rows are not included."
            : additional ? "Select another document to open in a new tab."
            : "Select a window to present in this tab. The current presentation is released only after confirmation.");
        var identity = new DockPanel { Margin = new Thickness(0, 8, 0, 4) };
        var image = ToolIcons.Read(path);
        if (image is not null)
        {
            var icon = new Image { Source = image, Width = 28, Height = 28, Margin = new Thickness(0, 0, 8, 0) };
            DockPanel.SetDock(icon, Dock.Left); identity.Children.Add(icon);
        }
        var executable = new TextBlock { Text = Path.GetFileName(path) + Environment.NewLine + path, TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(executable, "Read-only executable identity and full path");
        System.Windows.Automation.AutomationProperties.SetHelpText(executable, "Read-only executable filename and full path used to discover these windows. Reading it launches or attaches nothing.");
        identity.Children.Add(executable);
        var identityDetails = new Expander { Header = Path.GetFileName(path) + " · executable details", Content = identity,
            Margin = new Thickness(0, 4, 0, 4), ToolTip = "Show the verified executable filename and path for this picker. Expanding does not launch or attach a process." };
        System.Windows.Automation.AutomationProperties.SetName(identityDetails, "Executable identity details");
        System.Windows.Automation.AutomationProperties.SetHelpText(identityDetails, "Expands read-only filename and full path details. Discovery remains limited to this executable; nothing is launched or attached by opening this section.");
        header.Children.Add(identityDetails);
        var search = WorkspacePicker.Search(header, "Filter window titles or process IDs", list);
        var sort = new ComboBox { ItemsSource = new[] { "Discovery order", "Title A–Z", "Newest process first", "Process ID", "Title Z–A", "Oldest process first", "Most discovered windows per process" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6),
            ToolTip = "Sort visible windows without changing process ownership or selection unless selected rows are filtered out." };
        System.Windows.Automation.AutomationProperties.SetName(sort, "Sort matching windows");
        System.Windows.Automation.AutomationProperties.SetHelpText(sort, "Chooses the visible window order. Sorting changes only this picker view and never launches, attaches or activates a window.");
        var advanced = new StackPanel();
        advanced.Children.Add(new Label { Content = "Sort windows", Target = sort, Padding = new Thickness(0, 0, 0, 4) });
        advanced.Children.Add(sort);
        var options = new WrapPanel();
        advanced.Children.Add(options);
        var filterDetails = new Expander { Header = "Filters and sorting", Content = advanced, Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Optional title, match and process filters. Press Alt+F to expand or collapse." };
        System.Windows.Automation.AutomationProperties.SetName(filterDetails, "Window filters and sorting");
        System.Windows.Automation.AutomationProperties.SetHelpText(filterDetails, "Holds optional filters that affect only this picker view. Press Alt+F to expand or collapse. Clear or reset filters to restore all discovered windows.");
        header.Children.Add(filterDetails);
        var mode = new ComboBox { ItemsSource = new[] { "Title and process", "Title contains", "Title starts with", "Exact title", "Exact process ID" }, SelectedIndex = 0,
            ToolTip = "Choose how the search text matches window titles or process IDs." };
        System.Windows.Automation.AutomationProperties.SetName(mode, "Window title match mode");
        System.Windows.Automation.AutomationProperties.SetHelpText(mode, "Chooses matching by words in title and process text, title prefix, exact title or exact process ID. Match case is unavailable for exact process ID.");
        options.Children.Add(new Label { Content = "Match", Target = mode });
        options.Children.Add(mode);
        var sensitive = new CheckBox { Content = "Match case", Margin = new Thickness(8, 5, 0, 4),
            ToolTip = "Match title and process text with exact letter case." };
        var repeated = new CheckBox { Content = "Repeated titles only", Margin = sensitive.Margin,
            ToolTip = "Show only windows whose caption appears on more than one candidate." };
        var siblings = new CheckBox { Content = "Multi-window processes only", Margin = sensitive.Margin,
            ToolTip = "Show only windows from processes that expose more than one discovered window." };
        System.Windows.Automation.AutomationProperties.SetHelpText(sensitive, "When enabled, title and process text comparisons respect letter case. Not applicable to Exact process ID mode.");
        System.Windows.Automation.AutomationProperties.SetHelpText(repeated, "Filters to duplicate captions discovered in this picker; it does not merge or close windows.");
        System.Windows.Automation.AutomationProperties.SetHelpText(siblings, "Filters to processes with multiple discovered windows; selection and ownership remain unchanged.");
        options.Children.Add(sensitive);
        options.Children.Add(repeated);
        options.Children.Add(siblings);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(status, "Window discovery status");
        System.Windows.Automation.AutomationProperties.SetHelpText(status, "Reports matching and visible window counts, selected count and process count, or a discovery error. Updates after filtering or explicit refresh only.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        status.ToolTip = "Read-only window discovery and filter status.";
        header.Children.Add(status);
        var tools = new WrapPanel();
        var advancedTools = new WrapPanel();
        var toolDetails = new Expander { Header = "Selection and clipboard tools", Content = advancedTools, Margin = new Thickness(0, 4, 0, 0),
            ToolTip = "Expand selection helpers and clipboard copy actions for visible or selected windows. No action changes process state." };
        System.Windows.Automation.AutomationProperties.SetName(toolDetails, "Selection and clipboard tools");
        System.Windows.Automation.AutomationProperties.SetHelpText(toolDetails, "Expands selection helpers and copy actions. Copying or selecting here changes no process or native window; confirmation is still required.");
        header.Children.Add(tools);
        advanced.Children.Add(toolDetails);
        var footer = new StackPanel();
        var details = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(details, "Selected window details");
        System.Windows.Automation.AutomationProperties.SetHelpText(details, "Read-only caption, process ID, start time and discovered window count for each selected window.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(details, System.Windows.Automation.AutomationLiveSetting.Polite);
        var selectedDetails = new StackPanel();
        selectedDetails.Children.Add(new ScrollViewer { Content = details, MaxHeight = 92, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var detailDisclosure = new Expander { Header = "Selected window details", Content = selectedDetails,
            ToolTip = "Inspect selected window captions, process IDs, start times and per-process window counts." };
        System.Windows.Automation.AutomationProperties.SetName(detailDisclosure, "Selected window details disclosure");
        System.Windows.Automation.AutomationProperties.SetHelpText(detailDisclosure, "Expands read-only details for the currently selected windows. Expanding changes no selection, process state or native window.");
        footer.Children.Add(detailDisclosure);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(feedback, "Window picker action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(feedback, "Announces copy, filter, search, selection and refresh feedback. Messages do not activate, attach or change windows.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        feedback.ToolTip = "Feedback for copy, filter and refresh actions in this picker.";
        footer.Children.Add(feedback);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var copyActions = new WrapPanel();
        selectedDetails.Children.Add(copyActions);
        var candidates = initial.Select(entry => new Choice(entry)).ToArray();
        bool updating = false;
        string? discoveryError = null;
        Choice[] displayed = Array.Empty<Choice>();
        Button? copyVisibleCaptions = null, resetFiltersButton = null, clearQueryButton = null;
        Button? includeSame = null, onePerProcess = null, selectVisible = null, clearSelection = null, invertVisible = null;
        Button? copyVisibleDetails = null, copyFilterSummary = null;
        var copy = WorkspacePicker.Action(copyActions, "Copy selected window details", "Copy", () =>
            WorkspacePicker.CopyText(string.Join(Environment.NewLine + Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Title + Environment.NewLine + choice.Detail)), message => feedback.Text = message, "selected window details"));
        var copyPath = WorkspacePicker.Action(copyActions, "Copy executable path", "Copy", () => WorkspacePicker.CopyText(path, message => feedback.Text = message, "executable path"));
        var copyTitles = WorkspacePicker.Action(copyActions, "Copy window titles", "Copy", () => WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Title)), message => feedback.Text = message, "selected window titles"));
        var copyIds = WorkspacePicker.Action(copyActions, "Copy process IDs", "Copy", () => WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Entry.Id).Distinct()), message => feedback.Text = message, "selected process IDs"));
        void Confirm()
        {
            var selected = list.SelectedItems.Cast<Choice>().Select(choice => choice.Entry).ToArray();
            if (selected.Length == 0) return;
            Result = selected;
            DialogResult = true;
        }
        var accept = WorkspacePicker.Action(actions, multiple ? "Add selected" : additional ? "Open in new tab" : "Use selected window", "Check", Confirm);
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => DialogResult = false);
        cancel.IsCancel = true;
        cancel.ToolTip = "Close this picker without selecting a window.";
        System.Windows.Automation.AutomationProperties.SetHelpText(cancel, "Closes this picker without changing selection, attachment or process state. Press Escape to cancel.");
        var captions = new HashSet<string>();
        var counts = new Dictionary<int, int>();
        void IndexCandidates()
        {
            captions = candidates.GroupBy(row => row.Caption, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            counts = candidates.GroupBy(row => row.Entry.Id).ToDictionary(group => group.Key, group => group.Count());
        }
        IndexCandidates();
        var lastRefresh = new TextBlock { TextWrapping = TextWrapping.Wrap,
            Text = "F5 refreshes window discovery. Refresh never launches, attaches or activates a window." };
        System.Windows.Automation.AutomationProperties.SetName(lastRefresh, "Last window discovery refresh");
        System.Windows.Automation.AutomationProperties.SetHelpText(lastRefresh, "Reports the time of the last explicit refresh and how many windows appeared or disappeared. Discovery remains read-only.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(lastRefresh, System.Windows.Automation.AutomationLiveSetting.Polite);
        lastRefresh.ToolTip = "Shows when window discovery was last explicitly refreshed and how many windows appeared or disappeared. Discovery is never automatic.";
        advanced.Children.Add(lastRefresh);
        void Update()
        {
            int selectedCount = list.SelectedItems.Count;
            bool hasSelection = selectedCount > 0;
            WorkspacePicker.SetActionState(accept, hasSelection,
                multiple ? "Add the selected windows as inactive tabs." : additional ? "Open the selected window in a new tab." : "Use the selected window for this tab after confirmation.",
                "Select at least one window first.");
            WorkspacePicker.SetActionState(copy, hasSelection, "Copy selected window titles and process details.", "Select one or more windows first.");
            WorkspacePicker.SetActionState(copyTitles, hasSelection, "Copy selected window titles.", "Select one or more windows first.");
            WorkspacePicker.SetActionState(copyIds, hasSelection, "Copy distinct process IDs for selected windows.", "Select one or more windows first.");
            status.Text = discoveryError ?? $"{list.Items.Count} of {candidates.Length} matching windows";
            if (list.Items.Count == 0 && discoveryError is null)
                status.Text += candidates.Length == 0 ? ". No matching windows are known; refresh after restoring or opening one." : ". No window matches the active search or filters; reset filters or change the search.";
            if (discoveryError is null)
            {
                status.Text += $" · {selectedCount} selected";
                status.Text += $" · {displayed.Select(row => row.Entry.Id).Distinct().Count()} processes";
            }
            System.Windows.Automation.AutomationProperties.SetItemStatus(list, status.Text);

            detailDisclosure.Header = selectedCount == 0 ? "Selected window details" : $"Selected window details ({selectedCount} of {list.Items.Count})";
            int filters = (sort.SelectedIndex != 0 ? 1 : 0) + (mode.SelectedIndex != 0 ? 1 : 0) +
                (sensitive.IsChecked == true && mode.SelectedIndex != 4 ? 1 : 0) + (repeated.IsChecked == true ? 1 : 0) + (siblings.IsChecked == true ? 1 : 0);
            filterDetails.Header = filters == 0 ? "Filters and sorting" : $"Filters and sorting ({filters} active)";
            string filterHelp = filters == 0 ? "Optional title, match and process filters. Press Alt+F to expand or collapse." : $"Optional window filters · {filters} active. Press Alt+F to expand or collapse.";
            filterDetails.ToolTip = filterHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(filterDetails, filterHelp);
            if (resetFiltersButton is not null)
                WorkspacePicker.SetActionState(resetFiltersButton, filters > 0,
                    "Reset search, match mode, sort and view options without changing selection or processes.",
                    "All window filters already match the default view.");
            if (clearQueryButton is not null)
                WorkspacePicker.SetActionState(clearQueryButton, search.Text.Length > 0,
                    "Clear search text (Escape) only; keep match mode, sort and view options.",
                    "No window search text is entered.");
            if (copyVisibleCaptions is not null)
                WorkspacePicker.SetActionState(copyVisibleCaptions, displayed.Length > 0,
                    "Copy captions of all visible windows.", "No visible captions to copy.");
            if (copyVisibleDetails is not null)
                WorkspacePicker.SetActionState(copyVisibleDetails, displayed.Length > 0,
                    "Copy captions and process details of all visible windows.", "No visible windows to copy details for.");
            if (copyFilterSummary is not null)
                WorkspacePicker.SetActionState(copyFilterSummary, filters > 0 || search.Text.Length > 0,
                    "Copy a summary of the active window search, match mode, sort and view options.", "No active search or filters to summarize.");
            var selectedIds = list.SelectedItems.Cast<Choice>().Select(choice => choice.Entry.Id).ToHashSet();
            int selectedRows = list.SelectedItems.Count;
            if (includeSame is not null)
                WorkspacePicker.SetActionState(includeSame, selectedRows > 0,
                    "Include every visible window from each selected process.", "Select at least one window first.");
            if (onePerProcess is not null)
                WorkspacePicker.SetActionState(onePerProcess, selectedRows > 0 && selectedIds.Count < selectedRows,
                    "Keep only the first selected row per process.",
                    selectedRows == 0 ? "Select at least one window first." : "Selected windows already use one row per process.");
            if (selectVisible is not null)
                WorkspacePicker.SetActionState(selectVisible, displayed.Length > 0,
                    "Select every visible window.", "No visible windows to select.");
            if (clearSelection is not null)
                WorkspacePicker.SetActionState(clearSelection, selectedRows > 0,
                    "Clear the current selection without changing filters or processes.", "No windows are selected.");
            if (invertVisible is not null)
                WorkspacePicker.SetActionState(invertVisible, displayed.Length > 0,
                    "Select visible windows that are not currently selected.", "No visible windows to invert selection on.");
            details.Text = selectedRows == 0 ? "No window selected. Select a window to inspect its caption, process ID, start time and window count." :
                string.Join(Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Title + " · " + choice.Detail + $" · {counts.GetValueOrDefault(choice.Entry.Id)} window(s) in process"));
        }
        void Filter(bool first = false)
        {
            var selected = list.SelectedItems.Cast<Choice>().Select(choice => (choice.Entry.Id, choice.Entry.StartTime, choice.Entry.Handle)).ToHashSet();
            string query = search.Text.Trim();
            var comparison = sensitive.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            bool caseApplies = mode.SelectedIndex != 4;
            sensitive.IsEnabled = caseApplies;
            sensitive.ToolTip = caseApplies ? "Match title and process text with exact letter case." : "Case matching does not apply to Exact process ID search.";
            System.Windows.Automation.AutomationProperties.SetHelpText(sensitive,
                caseApplies ? "When enabled, title and process text comparisons respect letter case. Not applicable to Exact process ID mode." :
                "Unavailable while Exact process ID mode is selected; process IDs are numeric and have no case.");
            var matches = candidates.Where(choice =>
                (repeated.IsChecked != true || captions.Contains(choice.Caption)) &&
                (siblings.IsChecked != true || counts.GetValueOrDefault(choice.Entry.Id) > 1) &&
                (query.Length == 0 || (mode.SelectedIndex switch
                {
                    1 => choice.Caption.Contains(query, comparison),
                    2 => choice.Caption.StartsWith(query, comparison),
                    3 => choice.Caption.Equals(query, comparison),
                    4 => choice.Entry.Id.ToString() == query,
                    _ => sensitive.IsChecked == true
                        ? query.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(part => (choice.Title + " " + choice.Detail).Contains(part, comparison))
                        : FocusCompanion.ResourceSearchMatches(choice.Title + " " + choice.Detail, query)
                })));
            var visible = (sort.SelectedIndex switch
            {
                1 => matches.OrderBy(choice => choice.Title, StringComparer.OrdinalIgnoreCase),
                2 => matches.OrderByDescending(choice => choice.Entry.StartTime),
                3 => matches.OrderBy(choice => choice.Entry.Id),
                4 => matches.OrderByDescending(choice => choice.Caption, StringComparer.OrdinalIgnoreCase),
                5 => matches.OrderBy(choice => choice.Entry.StartTime),
                6 => matches.OrderByDescending(choice => counts[choice.Entry.Id]).ThenBy(choice => choice.Entry.Id),
                _ => matches
            }).ToArray();
            if (!first && displayed.SequenceEqual(visible)) { Update(); return; }
            feedback.Text = "";
            updating = true;
            try
            {
                displayed = visible;
                list.ItemsSource = visible;
                foreach (var choice in visible)
                    if (selected.Contains((choice.Entry.Id, choice.Entry.StartTime, choice.Entry.Handle)) || (first && multiple))
                    {
                        if (multiple) list.SelectedItems.Add(choice);
                        else list.SelectedItem = choice;
                    }
                if (first && !multiple && visible.Length > 0) list.SelectedIndex = 0;
            }
            finally { updating = false; }
            Update();
        }
        var refreshWindows = WorkspacePicker.Action(tools, "Refresh windows", "Refresh", () =>
        {
            try
            {
                var previous = candidates.Select(row => (row.Entry.Id, row.Entry.StartTime, row.Entry.Handle)).ToHashSet();
                candidates = discover().Select(entry => new Choice(entry)).ToArray();
                IndexCandidates();
                var current = candidates.Select(row => (row.Entry.Id, row.Entry.StartTime, row.Entry.Handle)).ToHashSet();
                lastRefresh.Text = $"Last refreshed {DateTime.Now:T} · {current.Except(previous).Count()} added · {previous.Except(current).Count()} gone · {candidates.Length} discovered window(s)";
                discoveryError = null;
                Filter();
            }
            catch (Exception exception)
            {
                discoveryError = "Refresh failed: " + exception.Message;
                lastRefresh.Text = "Last refresh failed: " + exception.Message;
                Update();
            }
        });
        refreshWindows.ToolTip = "Refresh discovered windows for this executable (F5). No window is launched or attached.";
        System.Windows.Automation.AutomationProperties.SetHelpText(refreshWindows, "Discovers current matching windows again without launching, attaching or activating any process. Press F5 from anywhere in this dialog.");
        resetFiltersButton = WorkspacePicker.Action(tools, "Reset filters", "Refresh", () =>
        {
            updating = true;
            try { search.Clear(); sort.SelectedIndex = mode.SelectedIndex = 0; sensitive.IsChecked = siblings.IsChecked = repeated.IsChecked = false; }
            finally { updating = false; }
            Filter();
            feedback.Text = $"Filters reset · showing {displayed.Length} of {candidates.Length} matching windows.";
            search.Focus();
        });
        clearQueryButton = WorkspacePicker.Action(tools, "Clear search", "Close", () =>
        {
            search.Clear();
            feedback.Text = "Search cleared; other window filters remain.";
            search.Focus();
        });
        copyVisibleCaptions = WorkspacePicker.Action(advancedTools, "Copy visible captions", "Copy", () =>
        {
            if (displayed.Length > 0) WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed.Select(row => row.Caption)), message => feedback.Text = message, "visible window captions");
            else feedback.Text = "No visible captions to copy.";
        });
        copyVisibleDetails = WorkspacePicker.Action(advancedTools, "Copy visible window details", "Copy", () =>
        {
            if (displayed.Length == 0) { feedback.Text = "No visible windows to copy details for."; return; }
            WorkspacePicker.CopyText(string.Join(Environment.NewLine + Environment.NewLine,
                displayed.Select(row => row.Title + Environment.NewLine + row.Detail + $" · {counts.GetValueOrDefault(row.Entry.Id)} window(s) in process")),
                message => feedback.Text = message, "visible window details");
        });
        copyFilterSummary = WorkspacePicker.Action(advancedTools, "Copy filter summary", "Note", () =>
        {
            bool caseAppliesNow = mode.SelectedIndex != 4;
            string summary = "Search filter: " + (string.IsNullOrWhiteSpace(search.Text) ? "none" : $"present ({search.Text.Trim().Length} character(s))") + Environment.NewLine +
                "Match mode: " + (mode.SelectedItem?.ToString() ?? "Title and process") + Environment.NewLine +
                "Sort: " + (sort.SelectedItem?.ToString() ?? "Discovery order") + Environment.NewLine +
                "Match case: " + (!caseAppliesNow ? "Not applicable" : sensitive.IsChecked == true ? "On" : "Off") + Environment.NewLine +
                "Repeated titles only: " + (repeated.IsChecked == true ? "On" : "Off") + Environment.NewLine +
                "Multi-window processes only: " + (siblings.IsChecked == true ? "On" : "Off") + Environment.NewLine +
                $"Showing {displayed.Length} of {candidates.Length} matching window(s), {list.SelectedItems.Count} selected. No titles, paths or process IDs are included in this summary.";
            WorkspacePicker.CopyText(summary, message => feedback.Text = message, "window filter summary");
        });
        var shortcutSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0),
            Text = "Keyboard: F5 refreshes discovery · Ctrl+F focuses search · Alt+F expands or collapses filters · Enter confirms the selected window · Escape clears search text, then cancels." + (multiple ? " Ctrl+A selects every visible window while the list has focus." : "") };
        System.Windows.Automation.AutomationProperties.SetName(shortcutSummary, "Window picker keyboard shortcuts");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutSummary, "Lists keyboard shortcuts available in this picker. Shortcuts affect only this dialog and never launch, attach or activate a window.");
        advancedTools.Children.Add(shortcutSummary);
        void Locate(bool backwards)
        {
            var selected = list.SelectedItems.Cast<Choice>().ToHashSet();
            var rows = displayed.Where(selected.Contains).ToArray();
            if (rows.Length == 0) { feedback.Text = "Select a window first."; return; }
            var row = backwards ? rows[^1] : rows[0];
            list.ScrollIntoView(row);
            list.Focus();
        }
        WorkspacePicker.Action(advancedTools, "Find selection", "Search", () => Locate(false));
        if (multiple)
        {
            WorkspacePicker.Action(advancedTools, "Last selected row", "Forward", () => Locate(true));
            void ChangeSelection(Action change)
            {
                updating = true;
                try { change(); }
                finally { updating = false; }
                Update();
            }
            includeSame = WorkspacePicker.Action(advancedTools, "Include same processes", "Add", () => ChangeSelection(() =>
            {
                var ids = list.SelectedItems.Cast<Choice>().Select(row => row.Entry.Id).ToHashSet();
                foreach (var row in displayed.Where(row => ids.Contains(row.Entry.Id)))
                    if (!list.SelectedItems.Contains(row)) list.SelectedItems.Add(row);
            }));
            onePerProcess = WorkspacePicker.Action(advancedTools, "One per process", "List", () => ChangeSelection(() =>
            {
                var retained = displayed.Where(row => list.SelectedItems.Contains(row)).DistinctBy(row => row.Entry.Id).ToArray();
                list.UnselectAll();
                foreach (var row in retained) list.SelectedItems.Add(row);
            }));
            selectVisible = WorkspacePicker.Action(advancedTools, "Select visible", "Check", () => ChangeSelection(list.SelectAll));
            clearSelection = WorkspacePicker.Action(advancedTools, "Clear selection", "Close", () => ChangeSelection(list.UnselectAll));
            invertVisible = WorkspacePicker.Action(advancedTools, "Invert visible selection", "Refresh", () => ChangeSelection(() => { var previous = list.SelectedItems.Cast<Choice>().ToHashSet(); list.UnselectAll(); foreach (Choice choice in list.Items) if (!previous.Contains(choice)) list.SelectedItems.Add(choice); }));
        }
        list.SelectionChanged += (_, _) => { if (!updating) { feedback.Text = ""; Update(); } };
        search.TextChanged += (_, _) => { if (!updating) Filter(); };
        sort.SelectionChanged += (_, _) => { if (!updating) Filter(); };
        mode.SelectionChanged += (_, _) => { if (!updating) Filter(); };
        foreach (var option in new[] { sensitive, repeated, siblings })
        {
            option.Checked += (_, _) => { if (!updating) Filter(); };
            option.Unchecked += (_, _) => { if (!updating) Filter(); };
        }
        PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.F && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            { search.Focus(); search.SelectAll(); args.Handled = true; }
            if (args.Key == System.Windows.Input.Key.F && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Alt)
            {
                filterDetails.IsExpanded = !filterDetails.IsExpanded;
                feedback.Text = filterDetails.IsExpanded ? "Window filters and sorting expanded." : "Window filters and sorting collapsed.";
                args.Handled = true;
            }
            if (args.Key == System.Windows.Input.Key.F5 && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None)
            { refreshWindows.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, refreshWindows)); args.Handled = true; }
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (multiple && args.Key == System.Windows.Input.Key.A && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            {
                updating = true;
                try { list.SelectAll(); }
                finally { updating = false; }
                Update();
                feedback.Text = $"Selected {list.SelectedItems.Count} visible window(s).";
                args.Handled = true;
                return;
            }
            if (args.Key == System.Windows.Input.Key.Escape && search.Text.Length > 0) { search.Clear(); search.Focus(); args.Handled = true; return; }
            if (args.Key == System.Windows.Input.Key.Enter && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None && accept.IsEnabled)
            { args.Handled = true; Confirm(); }
        };
        WorkspacePicker.RowMenu(list, menu => { WorkspacePicker.MenuButton(menu, accept); WorkspacePicker.MenuButton(menu, copy); WorkspacePicker.MenuButton(menu, copyTitles); WorkspacePicker.MenuButton(menu, copyIds); WorkspacePicker.MenuButton(menu, copyPath); });
        var top = new ScrollViewer { Content = header, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var bottom = new ScrollViewer { Content = footer, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        void Reflow()
        {
            // Keep confirmation outside the scrollable details and preserve a usable result viewport.
            top.MaxHeight = Math.Max(110, root.ActualHeight * .42);
            bottom.MaxHeight = Math.Max(34, root.ActualHeight * .18);
        }
        root.SizeChanged += (_, _) => Reflow();
        root.Children.Add(WorkspaceDialog.Band(top, Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Band(bottom, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        WorkspacePicker.EnableActionArrows(root);
        Content = root;
        Filter(first: true);
        Loaded += (_, _) => { Reflow(); search.Focus(); };
    }
}
