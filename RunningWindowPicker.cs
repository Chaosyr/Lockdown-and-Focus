using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lockdown_and_Focus;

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
        identity.Children.Add(executable);
        var identityDetails = new Expander { Header = Path.GetFileName(path) + " · executable details", Content = identity,
            Margin = new Thickness(0, 4, 0, 4) };
        header.Children.Add(identityDetails);
        var search = WorkspacePicker.Search(header, "Filter window titles or process IDs", list);
        var sort = new ComboBox { ItemsSource = new[] { "Discovery order", "Title A–Z", "Newest process first", "Process ID", "Title Z–A", "Oldest process first", "Most discovered windows per process" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        var advanced = new StackPanel();
        advanced.Children.Add(new Label { Content = "Sort windows", Target = sort, Padding = new Thickness(0, 0, 0, 4) });
        advanced.Children.Add(sort);
        var options = new WrapPanel();
        advanced.Children.Add(options);
        var filterDetails = new Expander { Header = "Filters and sorting", Content = advanced, Margin = new Thickness(0, 4, 0, 4) };
        header.Children.Add(filterDetails);
        var mode = new ComboBox { ItemsSource = new[] { "Title and process", "Title contains", "Title starts with", "Exact title", "Exact process ID" }, SelectedIndex = 0 };
        options.Children.Add(new Label { Content = "Match", Target = mode });
        options.Children.Add(mode);
        var sensitive = new CheckBox { Content = "Match case", Margin = new Thickness(8, 5, 0, 4) };
        var repeated = new CheckBox { Content = "Repeated titles only", Margin = sensitive.Margin };
        var siblings = new CheckBox { Content = "Multi-window processes only", Margin = sensitive.Margin };
        options.Children.Add(sensitive);
        options.Children.Add(repeated);
        options.Children.Add(siblings);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(status);
        var tools = new WrapPanel();
        var advancedTools = new WrapPanel();
        var toolDetails = new Expander { Header = "Selection and clipboard tools", Content = advancedTools, Margin = new Thickness(0, 4, 0, 0) };
        header.Children.Add(tools);
        advanced.Children.Add(toolDetails);
        var footer = new StackPanel();
        var details = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        var selectedDetails = new StackPanel();
        selectedDetails.Children.Add(new ScrollViewer { Content = details, MaxHeight = 92, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var detailDisclosure = new Expander { Header = "Selected window details", Content = selectedDetails };
        footer.Children.Add(detailDisclosure);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(feedback);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var copyActions = new WrapPanel();
        selectedDetails.Children.Add(copyActions);
        var candidates = initial.Select(entry => new Choice(entry)).ToArray();
        bool updating = false;
        string? discoveryError = null;
        Choice[] displayed = Array.Empty<Choice>();
        var copy = WorkspacePicker.Action(copyActions, "Copy selected window details", "Copy", () =>
            WorkspacePicker.CopyText(string.Join(Environment.NewLine + Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Title + Environment.NewLine + choice.Detail)), message => feedback.Text = message));
        var copyPath = WorkspacePicker.Action(copyActions, "Copy executable path", "Copy", () => WorkspacePicker.CopyText(path, message => feedback.Text = message));
        var copyTitles = WorkspacePicker.Action(copyActions, "Copy window titles", "Copy", () => WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Title)), message => feedback.Text = message));
        var copyIds = WorkspacePicker.Action(copyActions, "Copy process IDs", "Copy", () => WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Entry.Id).Distinct()), message => feedback.Text = message));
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
        var captions = new HashSet<string>();
        var counts = new Dictionary<int, int>();
        void IndexCandidates()
        {
            captions = candidates.GroupBy(row => row.Caption, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            counts = candidates.GroupBy(row => row.Entry.Id).ToDictionary(group => group.Key, group => group.Count());
        }
        IndexCandidates();
        var lastRefresh = new TextBlock { TextWrapping = TextWrapping.Wrap };
        advanced.Children.Add(lastRefresh);
        void Update()
        {
            accept.IsEnabled = copy.IsEnabled = copyTitles.IsEnabled = copyIds.IsEnabled = list.SelectedItems.Count > 0;
            status.Text = discoveryError ?? $"{list.Items.Count} of {candidates.Length} matching windows";
            if (list.Items.Count == 0 && discoveryError is null)
                status.Text += candidates.Length == 0 ? ". Refresh after restoring or opening an application window." : ". Clear or change the search.";
            else if (multiple && discoveryError is null)
                status.Text += $" · {list.SelectedItems.Count} selected";
            if (discoveryError is null)
                status.Text += $" · {displayed.Select(row => row.Entry.Id).Distinct().Count()} processes";

            int selectedCount = list.SelectedItems.Count;
            detailDisclosure.Header = selectedCount == 0 ? "Selected window details" : $"Selected window details ({selectedCount})";
            int filters = (sort.SelectedIndex != 0 ? 1 : 0) + (mode.SelectedIndex != 0 ? 1 : 0) +
                (sensitive.IsChecked == true ? 1 : 0) + (repeated.IsChecked == true ? 1 : 0) + (siblings.IsChecked == true ? 1 : 0);
            filterDetails.Header = filters == 0 ? "Filters and sorting" : $"Filters and sorting ({filters} active)";
            details.Text = list.SelectedItems.Count == 0 ? "No window selected." :
                string.Join(Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Title + " · " + choice.Detail + $" · {counts.GetValueOrDefault(choice.Entry.Id)} window(s) in process"));
        }
        void Filter(bool first = false)
        {
            var selected = list.SelectedItems.Cast<Choice>().Select(choice => (choice.Entry.Id, choice.Entry.StartTime, choice.Entry.Handle)).ToHashSet();
            string query = search.Text.Trim();
            var comparison = sensitive.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            sensitive.IsEnabled = mode.SelectedIndex != 4;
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
                lastRefresh.Text = $"Refreshed {DateTime.Now:T} · {current.Except(previous).Count()} added · {previous.Except(current).Count()} gone";
                discoveryError = null;
                Filter();
            }
            catch (Exception exception) { discoveryError = "Refresh failed: " + exception.Message; Update(); }
        });
        WorkspacePicker.Action(tools, "Reset filters", "Refresh", () =>
        {
            updating = true;
            try { search.Clear(); sort.SelectedIndex = mode.SelectedIndex = 0; sensitive.IsChecked = siblings.IsChecked = repeated.IsChecked = false; }
            finally { updating = false; }
            Filter(); search.Focus();
        });
        var clearQuery = WorkspacePicker.Action(tools, "Clear search", "Close", () => { search.Clear(); search.Focus(); });
        WorkspacePicker.Action(advancedTools, "Copy visible captions", "Copy", () =>
        {
            if (displayed.Length > 0) WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed.Select(row => row.Caption)), message => feedback.Text = message);
            else feedback.Text = "No visible captions to copy.";
        });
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
            WorkspacePicker.Action(advancedTools, "Include same processes", "Add", () => ChangeSelection(() =>
            {
                var ids = list.SelectedItems.Cast<Choice>().Select(row => row.Entry.Id).ToHashSet();
                foreach (var row in displayed.Where(row => ids.Contains(row.Entry.Id)))
                    if (!list.SelectedItems.Contains(row)) list.SelectedItems.Add(row);
            }));
            WorkspacePicker.Action(advancedTools, "One per process", "List", () => ChangeSelection(() =>
            {
                var retained = displayed.Where(row => list.SelectedItems.Contains(row)).DistinctBy(row => row.Entry.Id).ToArray();
                list.UnselectAll();
                foreach (var row in retained) list.SelectedItems.Add(row);
            })).ToolTip = "Keep only the first selected row per process in the visible order.";
            WorkspacePicker.Action(advancedTools, "Select visible", "Check", () => ChangeSelection(list.SelectAll));
            WorkspacePicker.Action(advancedTools, "Clear selection", "Close", () => ChangeSelection(list.UnselectAll));
            WorkspacePicker.Action(advancedTools, "Invert visible selection", "Refresh", () => ChangeSelection(() => { var previous = list.SelectedItems.Cast<Choice>().ToHashSet(); list.UnselectAll(); foreach (Choice choice in list.Items) if (!previous.Contains(choice)) list.SelectedItems.Add(choice); }));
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
            if (args.Key == System.Windows.Input.Key.F5 && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None)
            { refreshWindows.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, refreshWindows)); args.Handled = true; }
        };
        list.PreviewKeyDown += (_, args) =>
        {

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
