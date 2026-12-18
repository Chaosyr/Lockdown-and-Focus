using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

/// <summary>Searches and manages the current session's tools without loading unopened views.</summary>
internal sealed class WorkspaceTabManager : Window
{
    /// <summary>Local snapshot of an existing toolbar button and its current view state.</summary>
    internal sealed record Entry(Button Button, string Name, string Kind, string Detail, bool IsOpen, bool IsCurrent, bool IsRetained = false, bool IsPinned = false, string Group = "", bool IsHidden = false)
    {
        /// <summary>Readable name, kind and status for the list's wrapping template.</summary>
        public string State => IsCurrent ? "Current" : IsRetained ? "Retained" : IsOpen ? "Loaded" : "Not open";
        /// <summary>Visibility and organization are independent of the view lifecycle.</summary>
        public string Summary => $"{Kind} · {State} · {(IsHidden ? "Hidden" : "Shown")}" +
            (IsPinned ? " · Pinned" : "") + (string.IsNullOrWhiteSpace(Group) ? "" : " · Group: " + Group);
        /// <summary>Search text includes the identity, state and exact target.</summary>
        public string Label => Name + " · " + Summary + "\n" + Detail;
    }

    /// <summary>Separates displayed group labels from actual group identity.</summary>
    private sealed record GroupChoice(string Label, string? Value);

    /// <summary>Builds a readable summary of the active result filters and their result count.</summary>
    /// <param name="query">Entered search text.</param>
    /// <param name="state">Selected view-state filter label.</param>
    /// <param name="visibility">Selected toolbar-visibility filter label.</param>
    /// <param name="group">Selected group value, empty for ungrouped only, or null for all groups.</param>
    /// <param name="kind">Selected resource type, or null for all types.</param>
    /// <param name="sort">Selected list sort label.</param>
    /// <param name="visible">Number of matching visible results.</param>
    /// <param name="total">Total number of session tools.</param>
    /// <returns>Accessible count summary naming every active filter.</returns>
    internal static string FilterSummary(string query, string state, string visibility, string? group, string? kind,
        string sort, int visible, int total)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(query)) parts.Add("search \"" + query.Trim() + "\"");
        if (state != "All tools") parts.Add("state " + state);
        if (visibility != "All visibility") parts.Add("visibility " + visibility);
        if (group is not null) parts.Add(string.IsNullOrEmpty(group) ? "ungrouped only" : "group " + group);
        if (kind is not null) parts.Add("type " + kind);
        if (sort != "Toolbar order") parts.Add("sort " + sort);
        if (visible == 0)
            return parts.Count == 0 ? "No matching tools." : $"No matching tools. Clear {parts.Count} active filter(s): {string.Join(" · ", parts)}.";
        return parts.Count == 0 ? $"{visible} of {total} tools · no filters applied" :
            $"{visible} of {total} tools · {parts.Count} active filter(s): {string.Join(" · ", parts)}";
    }

    /// <summary>Resource to activate after the dialog closes.</summary>
    internal Button? OpenButton { get; private set; }
    /// <summary>Explicitly selected cached views to close after the dialog closes.</summary>
    internal Button[] CloseButtons { get; private set; } = Array.Empty<Button>();

    /// <summary>Creates the tab manager with live snapshot, reorder and organization callbacks.</summary>
    /// <param name="snapshot">Returns the current toolbar entries in session order.</param>
    /// <param name="move">Moves an existing button to a final index.</param>
    /// <param name="togglePin">Toggles the selected button’s pinned state and returns true on success.</param>
    /// <param name="assignGroup">Assigns selected buttons to a named group; an empty name removes the group association.</param>
    /// <param name="setVisibility">Updates the supplied buttons’ toolbar visibility; true hides them and false shows them without closing views.</param>
    /// <param name="preferred">Optional initially preferred resource; null prefers the current tab when visible.</param>
    internal WorkspaceTabManager(Func<Entry[]> snapshot, Func<Button, int, bool> move, Func<Button, bool> togglePin, Action<Button[], string> assignGroup, Action<Button[], bool> setVisibility, Button? preferred = null)
    {
        Title = "Manage tabs";
        Width = 1000;
        Height = 680;
        MinWidth = 380;
        MinHeight = 420;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading("Manage tabs", "List",
            "Organize your toolbar without closing tools. Visibility, order, groups and pins apply immediately and are retained for this task.");
        var list = new ListBox { SelectionMode = SelectionMode.Extended };
        System.Windows.Automation.AutomationProperties.SetName(list, "Session tool results");
        var search = WorkspacePicker.Search(header, "Search session tools", list);
        search.ToolTip = "Filter session tools by name, kind, view state, group or exact target. Escape clears; Down moves to results; Ctrl+F returns here.";
        System.Windows.Automation.AutomationProperties.SetHelpText(search, search.ToolTip.ToString());
        var filter = new ComboBox
        {
            ItemsSource = new[] { "All tools", "Loaded", "Retained", "Not open", "Pinned", "Unpinned", "Current tab only" },
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap)
        };
        System.Windows.Automation.AutomationProperties.SetName(filter, "Filter tabs by view state");
        System.Windows.Automation.AutomationProperties.SetHelpText(filter, "Show all tools, loaded or retained views, tools not open, pinned or unpinned tools, or only the current tab. Filtering changes no tab visibility, order or selection.");
        filter.ToolTip = "Filter the list by session view state without changing toolbar order or open views.";
        var visibilityFilter = new ComboBox
        {
            ItemsSource = new[] { "All visibility", "Shown in toolbar", "Hidden from toolbar" },
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap)
        };
        System.Windows.Automation.AutomationProperties.SetName(visibilityFilter, "Filter tabs by toolbar visibility");
        System.Windows.Automation.AutomationProperties.SetHelpText(visibilityFilter, "Show all tabs, only tabs shown in the toolbar or only hidden tabs. This is a view filter; use Hide selected or Show selected to change visibility.");
        visibilityFilter.ToolTip = "Filter the list by toolbar visibility only; does not show or hide any tab.";
        var filters = new Grid();
        filters.ColumnDefinitions.Add(new ColumnDefinition());
        filters.ColumnDefinitions.Add(new ColumnDefinition());
        var statePanel = new StackPanel { Margin = new Thickness(0, 0, WorkspaceDialog.Gap, 0) };
        statePanel.Children.Add(new Label { Content = "View state", Target = filter, Padding = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap) });
        statePanel.Children.Add(filter);
        var visibilityPanel = new StackPanel();
        visibilityPanel.Children.Add(new Label { Content = "Toolbar visibility", Target = visibilityFilter, Padding = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap) });
        visibilityPanel.Children.Add(visibilityFilter);
        Grid.SetColumn(visibilityPanel, 1);
        filters.Children.Add(statePanel);
        filters.Children.Add(visibilityPanel);
        var groupFilter = new ComboBox { Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap), DisplayMemberPath = nameof(GroupChoice.Label) };
        System.Windows.Automation.AutomationProperties.SetName(groupFilter, "Filter tabs by resource group");
        System.Windows.Automation.AutomationProperties.SetHelpText(groupFilter, "Show only session tools assigned to one group, or all groups. Filtering does not edit group assignments or toolbar order.");
        groupFilter.ToolTip = "Show tools from one resource group without changing assignments.";
        var filterPanel = new StackPanel();
        var kindFilter = new ComboBox { Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap), DisplayMemberPath = nameof(GroupChoice.Label) };
        System.Windows.Automation.AutomationProperties.SetName(kindFilter, "Filter tabs by resource type");
        System.Windows.Automation.AutomationProperties.SetHelpText(kindFilter, "Show only website, application or other session-tool types that match the selected kind. This changes the list view only and never closes a view.");
        kindFilter.ToolTip = "Show one resource kind without changing open views.";
        var sort = new ComboBox { ItemsSource = new[] { "Toolbar order", "Name A–Z", "Kind, then name", "Current and loaded first", "Name Z–A", "Group, then name", "Hidden first", "Pinned first" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
        System.Windows.Automation.AutomationProperties.SetName(sort, "Sort session tools list");
        System.Windows.Automation.AutomationProperties.SetHelpText(sort, "Choose how matching tools are ordered in this dialog. Sorting is view-only and never reorders the toolbar; use Move earlier, Move later, Move to start or Move to end to change order.");
        sort.ToolTip = "Sort this list only; does not change toolbar order.";
        filterPanel.Children.Add(filters);
        filterPanel.Children.Add(new Label { Content = "Resource group", Target = groupFilter, Padding = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap) });
        filterPanel.Children.Add(groupFilter);
        filterPanel.Children.Add(new Label { Content = "Resource type", Target = kindFilter });
        filterPanel.Children.Add(kindFilter);
        filterPanel.Children.Add(new Label { Content = "List sort (does not reorder toolbar)", Target = sort });
        filterPanel.Children.Add(sort);
        var filterExpander = new Expander { Header = "State, visibility & group filters", Content = filterPanel,
            IsExpanded = false, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
        header.Children.Add(filterExpander);
        var shortcutDetails = new Expander { Header = "Keyboard shortcuts and session boundaries", IsExpanded = false, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
        var shortcutText = new TextBlock
        {
            Text = "Ctrl+F focuses search · F5 refreshes the session snapshot · Ctrl+A selects visible results · Ctrl+Shift+C copies full details for selected results · Alt+R clears active filters · Ctrl+Shift+T locates the current tab · Ctrl+Shift+P pins or unpins one selected result · Alt+Up or Alt+Down reorders one selected result · Enter or double-click opens one selected result · Escape clears search text, then closes the dialog. Visibility, order, groups and pins apply immediately to this task. Done closes the dialog without closing views; opening or closing views always requires its own action.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
        };
        System.Windows.Automation.AutomationProperties.SetName(shortcutDetails, "Tab manager keyboard shortcuts and session boundaries");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutDetails, "Expands a read-only reference for search, refresh, selection, copy, filter reset, current-tab location, pinning, reorder, open and close keys and notes that this manager never closes views merely by opening, filtering or selecting.");
        System.Windows.Automation.AutomationProperties.SetName(shortcutText, "Tab manager shortcut reference");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutText, "Lists search, refresh, selection, copy, Alt+R filter reset, Ctrl+Shift+T current-tab location, Ctrl+Shift+P pin toggle, reorder, open and close keys and notes that this manager never closes views merely by opening, filtering or selecting.");
        shortcutDetails.Content = shortcutText;
        header.Children.Add(shortcutDetails);
        var count = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(count, "Session tool result count");
        System.Windows.Automation.AutomationProperties.SetHelpText(count, "Reports visible and total session tools plus shown, hidden, loaded, retained and pinned counts. It changes no tab or view.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(count, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(count);
        var filterSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(filterSummary, "Active tab filter summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(filterSummary, "Names active search, view state, visibility, group, resource type and sort choices with visible and total counts. It changes no tab or view.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(filterSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(filterSummary);
        var clearFilters = new Button { Content = "Clear filters", Padding = new Thickness(8, 3, 8, 3),
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 0) };
        bool refreshing = false;
        Entry[] currentEntries = Array.Empty<Entry>();
        Entry[] visibleEntries = Array.Empty<Entry>();
        WorkspaceIcons.SetGlyph(clearFilters, "Refresh");
        header.Children.Add(clearFilters);
        var copyFilterSummary = new Button { Content = "Copy filter summary", Padding = new Thickness(8, 3, 8, 3),
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 0) };
        WorkspaceIcons.SetGlyph(copyFilterSummary, "Copy");
        System.Windows.Automation.AutomationProperties.SetName(copyFilterSummary, "Copy active tab filters summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyFilterSummary, "Copies the active search, view state, visibility, group, resource type, sort and result counts without titles, targets or paths. It changes no tab or view.");
        copyFilterSummary.ToolTip = "Copy active filter settings and result counts without names or targets.";
        header.Children.Add(copyFilterSummary);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        WorkspacePicker.Describe(list, "Name", "Summary", "Detail");
        System.Windows.Automation.AutomationProperties.SetName(list, "Workspace tabs in toolbar order");
        System.Windows.Automation.AutomationProperties.SetHelpText(list, "Use Up and Down to move through results, Ctrl+A to select visible results, Ctrl+Shift+C to copy full details, Alt+Up or Alt+Down to reorder one selected tab, or Enter to open it.");
        var organization = new WrapPanel();
        var lifecycle = WorkspaceDialog.Actions();
        var visibilityActions = new WrapPanel();
        Button ActionButton(Panel destination, string label, string glyph)
        {
            var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 6, 4) };
            WorkspaceIcons.SetGlyph(button, glyph);
            destination.Children.Add(button);
            return button;
        }
        var hide = ActionButton(visibilityActions, "Hide selected", "Minus");
        var show = ActionButton(visibilityActions, "Show selected", "Check");
        var showAll = ActionButton(visibilityActions, "Show all tabs", "Refresh");
        var grouping = new WrapPanel();
        var selectAll = ActionButton(grouping, "Select results", "Check");
        var clearSelection = ActionButton(grouping, "Clear selection", "Close");
        var invert = ActionButton(grouping, "Invert selection", "Refresh");
        var selectCurrent = ActionButton(grouping, "Find current tab", "Search");
        var copyNames = ActionButton(grouping, "Copy names", "Copy");
        Button review = ActionButton(grouping, "Review actions…", "Menu");
        Button clearSearch = ActionButton(grouping, "Clear search", "Close");
        var earlier = ActionButton(organization, "Move earlier", "Back");
        var later = ActionButton(organization, "Move later", "Forward");
        var pin = ActionButton(organization, "Pin / unpin", "Pin");
        var group = ActionButton(grouping, "Assign group…", "List");
        var filterGroup = ActionButton(grouping, "Show selected group", "Search");
        var copyTarget = ActionButton(grouping, "Copy targets", "Copy");
        var copySelectionSummary = ActionButton(grouping, "Copy selection summary", "Copy");
        System.Windows.Automation.AutomationProperties.SetName(copySelectionSummary, "Copy selected tab state summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copySelectionSummary, "Copies counts of selected, open, retained, hidden, pinned, current and grouped results without names, targets or paths. It changes no selection or view.");
        var refresh = ActionButton(organization, "Refresh", "Refresh");
        var first = ActionButton(organization, "Move to start", "Back");
        var last = ActionButton(organization, "Move to end", "Forward");
        var clearGroup = ActionButton(organization, "Remove group", "Close");
        var open = ActionButton(lifecycle, "Open selected", "Play");
        var close = ActionButton(lifecycle, "Close selected views", "Close");
        var done = ActionButton(lifecycle, "Done", "Check");
        done.IsCancel = true;
        var selectionHint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
        System.Windows.Automation.AutomationProperties.SetName(selectionHint, "Selected tab details and constraints");
        System.Windows.Automation.AutomationProperties.SetHelpText(selectionHint, "Describes the selected tool, loaded state and available actions. Read-only: changing the selection never closes or switches views.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(selectionHint, System.Windows.Automation.AutomationLiveSetting.Polite);
        var footer = new StackPanel();
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(feedback, "Tab manager action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(feedback, "Announces visibility, ordering, selection, copying, current-tab location and grouping results without changing open views or closing this dialog.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(new ScrollViewer { Content = selectionHint, MaxHeight = 64, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        footer.Children.Add(feedback);
        footer.Children.Add(new TextBlock { Text = "Toolbar visibility · does not close views", FontWeight = FontWeights.SemiBold });
        footer.Children.Add(visibilityActions);
        footer.Children.Add(new TextBlock { Text = "Selection & grouping", FontWeight = FontWeights.SemiBold });
        footer.Children.Add(grouping);
        var advanced = new Expander { Header = "More organization actions", IsExpanded = false,
            Content = new ScrollViewer { Content = organization, MaxHeight = 96, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } };
        footer.Children.Add(advanced);
        footer.Children.Add(lifecycle);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        var emptyPanel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(24), Visibility = Visibility.Collapsed };
        var emptyMessage = new TextBlock { Text = "No tools match the current search and filters.", TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(emptyMessage, "Session tool results empty state");
        System.Windows.Automation.AutomationProperties.SetHelpText(emptyMessage, "Explains whether no session tools exist or the active search and filters hide them. It never opens, closes or changes a view.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(emptyMessage, System.Windows.Automation.AutomationLiveSetting.Polite);
        var emptyHelp = new TextBlock
        {
            Text = "Session tools come from configured resources and retained tabs. This dialog never opens or closes views on its own.",
            TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 8)
        };
        System.Windows.Automation.AutomationProperties.SetName(emptyHelp, "Session tools empty state guidance");
        System.Windows.Automation.AutomationProperties.SetHelpText(emptyHelp, "Explains where session tools come from and clarifies that this dialog only manages the list unless you explicitly open or close a view.");
        var emptyClear = new Button { Content = "Clear search and filters", Padding = WorkspaceDialog.ButtonPadding, HorizontalAlignment = HorizontalAlignment.Center };
        WorkspaceIcons.SetGlyph(emptyClear, "Refresh");
        System.Windows.Automation.AutomationProperties.SetName(emptyClear, "Clear tab manager search and filters from empty state");
        System.Windows.Automation.AutomationProperties.SetHelpText(emptyClear, "Clears the search, state, visibility, group, type and sort filters and returns focus to the search box.");
        emptyClear.ToolTip = "Show all session tools again and return focus to search.";
        emptyClear.Click += (_, _) => ClearFilters();
        emptyPanel.Children.Add(emptyMessage);
        emptyPanel.Children.Add(emptyHelp);
        emptyPanel.Children.Add(emptyClear);
        var listArea = new Grid();
        listArea.Children.Add(list);
        listArea.Children.Add(emptyPanel);
        root.Children.Add(WorkspaceDialog.Surface(listArea, 4));
        Content = root;
        WorkspacePicker.EnableActionArrows(root);

        int ActiveFilterCount() => new[] { search.Text.Trim().Length > 0, filter.SelectedIndex > 0, visibilityFilter.SelectedIndex > 0,
            sort.SelectedIndex > 0, (groupFilter.SelectedItem as GroupChoice)?.Value is not null, (kindFilter.SelectedItem as GroupChoice)?.Value is not null }
            .Count(active => active);

        void UpdateActions()
        {
            var selected = list.SelectedItems.Cast<Entry>().ToArray();
            var all = currentEntries;
            int index = selected.Length == 1 ? Array.FindIndex(all, item => ReferenceEquals(item.Button, selected[0].Button)) : -1;
            earlier.IsEnabled = first.IsEnabled = index > 0;
            later.IsEnabled = last.IsEnabled = index >= 0 && index < all.Length - 1;
            invert.IsEnabled = list.Items.Count > 0;
            selectCurrent.IsEnabled = all.Any(item => item.IsCurrent);
            copyNames.IsEnabled = selected.Length > 0;
            clearSearch.IsEnabled = search.Text.Length > 0;
            review.IsEnabled = visibleEntries.Length > 0;
            clearGroup.IsEnabled = selected.Any(item => !string.IsNullOrWhiteSpace(item.Group));
            open.IsEnabled = index >= 0;
            pin.IsEnabled = index >= 0 && (selected[0].IsPinned || all.Count(item => item.IsPinned) < RetainedWorkspaceTab.MaximumPins);
            pin.Content = index >= 0 && selected[0].IsPinned ? "Unpin selected" : "Pin selected";
            pin.ToolTip = index < 0 ? "Select exactly one result to pin or unpin." :
                selected[0].IsPinned || all.Count(item => item.IsPinned) < RetainedWorkspaceTab.MaximumPins
                    ? $"Up to {RetainedWorkspaceTab.MaximumPins} pinned resources per task. Hidden resources retain their pin but do not display a shortcut."
                    : $"Pin limit reached ({RetainedWorkspaceTab.MaximumPins}). Unpin another resource first.";
            earlier.ToolTip = earlier.IsEnabled ? "Move selected tab one position earlier (Alt+Up)." : "Select exactly one result with an earlier toolbar position.";
            later.ToolTip = later.IsEnabled ? "Move selected tab one position later (Alt+Down)." : "Select exactly one result with a later toolbar position.";
            first.ToolTip = first.IsEnabled ? "Move selected tab to the toolbar start." : "Select exactly one result that is not already first.";
            last.ToolTip = last.IsEnabled ? "Move selected tab to the toolbar end." : "Select exactly one result that is not already last.";
            open.ToolTip = open.IsEnabled ? "Open the selected tab (Enter or double-click)." : "Select exactly one result to open.";
            copyNames.ToolTip = copyNames.IsEnabled ? "Copy selected result names." : "Select at least one result to copy its name.";
            copyTarget.IsEnabled = selected.Length > 0;
            copyTarget.ToolTip = copyTarget.IsEnabled ? "Copy selected result targets or addresses." : "Select at least one result to copy its target.";
            selectCurrent.ToolTip = selectCurrent.IsEnabled ? "Clear filters and select the current tab." : "No current tab is present in the session results.";
            hide.IsEnabled = selected.Any(item => !item.IsHidden);
            show.IsEnabled = selected.Any(item => item.IsHidden);
            showAll.IsEnabled = all.Any(item => item.IsHidden);
            selectAll.IsEnabled = list.Items.Count > 0;
            clearSelection.IsEnabled = selected.Length > 0;
            close.IsEnabled = selected.Any(item => item.IsOpen);
            close.ToolTip = close.IsEnabled ? "Close selected loaded or retained views after confirmation." : "Select at least one loaded or retained view.";
            group.IsEnabled = selected.Length > 0;
            group.ToolTip = group.IsEnabled ? "Assign selected results to a shared resource group." : "Select at least one result to assign a group.";
            group.Content = selected.Length > 1 ? $"Assign group ({selected.Length})…" : "Assign group…";
            filterGroup.IsEnabled = selected.Length > 0 && selected.Select(item => item.Group).Distinct(StringComparer.Ordinal).Count() == 1;
            filterGroup.ToolTip = filterGroup.IsEnabled ? "Filter results to the selected tab's group." : "Select one or more results that share the same group.";
            bool hasFilters = search.Text.Length > 0 || filter.SelectedIndex > 0 || visibilityFilter.SelectedIndex > 0 || sort.SelectedIndex > 0 || (groupFilter.SelectedItem as GroupChoice)?.Value is not null || (kindFilter.SelectedItem as GroupChoice)?.Value is not null;
            clearFilters.IsEnabled = hasFilters;
            WorkspacePicker.SetActionState(clearFilters, hasFilters, "Clear the search, state, visibility, group, type and sort filters and return focus to the search box.", "No session tool filters are active.");
            WorkspacePicker.SetActionState(copyFilterSummary, hasFilters,
                "Copy the active search, filter, sort and result-count summary without names, targets or paths.",
                "No filters or search text are active to summarize.");
            copyFilterSummary.ToolTip = hasFilters ? "Copy active filter settings and result counts without names or targets." : "No filters or search text are active to summarize.";
            WorkspacePicker.SetActionState(copySelectionSummary, selected.Length > 0,
                "Copy counts of selected, open, retained, hidden, pinned and grouped results without names or targets.",
                "Select at least one result to summarize its state.");
            copySelectionSummary.ToolTip = selected.Length > 0 ? "Copy selected result state counts without names or targets." : "Select at least one result to summarize its state.";
            int activeFilterCount = ActiveFilterCount();
            string searchChoice = string.IsNullOrWhiteSpace(search.Text) ? "(none)" : search.Text.Trim();
            string stateChoice = filter.SelectedItem as string ?? "All tools";
            string visibilityChoice = visibilityFilter.SelectedItem as string ?? "All visibility";
            string groupChoice = (groupFilter.SelectedItem as GroupChoice)?.Label ?? "All groups";
            string kindChoice = (kindFilter.SelectedItem as GroupChoice)?.Label ?? "All types";
            string sortChoice = sort.SelectedItem as string ?? "Toolbar order";
            string filterContext = $"Active filters: {activeFilterCount}. Search: {searchChoice}. State: {stateChoice}. Visibility: {visibilityChoice}. Group: {groupChoice}. Type: {kindChoice}. Sort: {sortChoice}.";
            search.ToolTip = $"Filter session tools by name, kind, view state, group or exact target. {filterContext} Escape clears; Down moves to results; Ctrl+F returns here.";
            System.Windows.Automation.AutomationProperties.SetHelpText(search, search.ToolTip.ToString());
            System.Windows.Automation.AutomationProperties.SetItemStatus(search, $"{visibleEntries.Length:N0} of {currentEntries.Length:N0} tools shown. {filterContext}");
            filter.ToolTip = $"Filter the list by session view state without changing toolbar order or open views. Current: {stateChoice}. {visibleEntries.Length:N0} of {currentEntries.Length:N0} shown.";
            System.Windows.Automation.AutomationProperties.SetHelpText(filter, filter.ToolTip.ToString());
            System.Windows.Automation.AutomationProperties.SetItemStatus(filter, stateChoice);
            visibilityFilter.ToolTip = $"Filter the list by toolbar visibility only; does not show or hide any tab. Current: {visibilityChoice}. {visibleEntries.Length:N0} of {currentEntries.Length:N0} shown.";
            System.Windows.Automation.AutomationProperties.SetHelpText(visibilityFilter, visibilityFilter.ToolTip.ToString());
            System.Windows.Automation.AutomationProperties.SetItemStatus(visibilityFilter, visibilityChoice);
            groupFilter.ToolTip = $"Show tools from one resource group without changing assignments. Current: {groupChoice}.";
            System.Windows.Automation.AutomationProperties.SetHelpText(groupFilter, groupFilter.ToolTip.ToString());
            System.Windows.Automation.AutomationProperties.SetItemStatus(groupFilter, groupChoice);
            kindFilter.ToolTip = $"Show one resource kind without changing open views. Current: {kindChoice}.";
            System.Windows.Automation.AutomationProperties.SetHelpText(kindFilter, kindFilter.ToolTip.ToString());
            System.Windows.Automation.AutomationProperties.SetItemStatus(kindFilter, kindChoice);
            sort.ToolTip = $"Sort this list only; does not change toolbar order. Current: {sortChoice}.";
            System.Windows.Automation.AutomationProperties.SetHelpText(sort, sort.ToolTip.ToString());
            System.Windows.Automation.AutomationProperties.SetItemStatus(sort, sortChoice);
            string accessibleTitle = "Manage tabs" +
                (visibleEntries.Length == currentEntries.Length ? "" : $" · {visibleEntries.Length:N0} of {currentEntries.Length:N0} tools shown") +
                (selected.Length == 0 ? "" : $" · {selected.Length:N0} selected");
            System.Windows.Automation.AutomationProperties.SetName(this, accessibleTitle);
            System.Windows.Automation.AutomationProperties.SetItemStatus(count, count.Text);
            count.ToolTip = count.Text + " Loaded views are unchanged.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(filterSummary, filterSummary.Text);
            filterSummary.ToolTip = filterSummary.Text;
            filterExpander.Header = activeFilterCount == 0 ? "State, visibility & group filters" : $"State, visibility & group filters ({activeFilterCount} active)";
            filterExpander.ToolTip = activeFilterCount == 0 ? "Optional filters for view state, toolbar visibility, group, resource type and list order." : $"Optional filters for view state, toolbar visibility, group, resource type and list order · {activeFilterCount} active.";
            System.Windows.Automation.AutomationProperties.SetHelpText(filterExpander, filterExpander.ToolTip.ToString());
            selectionHint.Text = selected.Length == 0 ? "Choose a result to manage. Hidden tabs can always be restored here." :
                selected.Length == 1 ? selected[0].Name + " · " + selected[0].Summary + "\n" + selected[0].Detail :
                $"{selected.Length} selected · {selected.Count(item => item.IsHidden)} hidden · {selected.Count(item => item.IsOpen)} open or retained · " +
                (selected.Select(item => item.Group).Distinct(StringComparer.Ordinal).Count() == 1
                    ? (string.IsNullOrWhiteSpace(selected[0].Group) ? "Ungrouped" : "Group: " + selected[0].Group) : "Mixed groups");
            System.Windows.Automation.AutomationProperties.SetItemStatus(list,
                $"{visibleEntries.Length} visible result(s) · {selected.Length} selected" +
                (selected.Length == 1 ? " · " + selected[0].Name + " · " + selected[0].Summary : ""));
        }

        void Refresh(bool first = false, bool filtersOnly = false)
        {
            if (refreshing) return;
            refreshing = true;
            try
            {
                var previous = list.SelectedItems.Cast<Entry>().Select(item => item.Button).ToHashSet();
                if (!filtersOnly)
                    currentEntries = snapshot();
                var all = currentEntries;
                var chosenGroup = groupFilter.SelectedItem as GroupChoice;
                var groups = new[] { new GroupChoice($"All groups ({all.Length})", null), new GroupChoice($"Ungrouped ({all.Count(item => string.IsNullOrWhiteSpace(item.Group))})", "") }
                    .Concat(FocusDashboardTools.ResourceGroups(all.Select(item => item.Group))
                        .Select(value => new GroupChoice($"Group: {value.Name} ({value.Count})", value.Name))).ToArray();
                if (chosenGroup?.Value is string absent && !groups.Any(item => item.Value == absent))
                    groups = groups.Append(new GroupChoice("Group: " + absent + " (0)", absent)).ToArray();
                if (!groupFilter.Items.Cast<GroupChoice>().SequenceEqual(groups))
                {
                    groupFilter.ItemsSource = groups;
                    groupFilter.SelectedItem = groups.FirstOrDefault(item => item.Value == chosenGroup?.Value) ?? groups[0];
                }
                string? selectedGroup = (groupFilter.SelectedItem as GroupChoice)?.Value;
                string? chosenKind = (kindFilter.SelectedItem as GroupChoice)?.Value;
                var kinds = new[] { new GroupChoice($"All types ({all.Length})", null) }.Concat(all.GroupBy(item => item.Kind, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase).Select(g => new GroupChoice($"{g.Key} ({g.Count()})", g.Key))).ToArray();
                if (!kindFilter.Items.Cast<GroupChoice>().SequenceEqual(kinds))
                {
                    kindFilter.ItemsSource = kinds;
                    kindFilter.SelectedItem = kinds.FirstOrDefault(item => item.Value == chosenKind) ?? kinds[0];
                }
                string? selectedKind = (kindFilter.SelectedItem as GroupChoice)?.Value;
                string query = search.Text.Trim();
                bool MatchesState(Entry item) => filter.SelectedIndex switch
                {
                    1 => item.IsOpen && !item.IsRetained,
                    2 => item.IsRetained,
                    3 => !item.IsOpen && !item.IsRetained,
                    4 => item.IsPinned,
                    5 => !item.IsPinned,
                    6 => item.IsCurrent,
                    _ => true
                };
                bool MatchesVisibility(Entry item) => visibilityFilter.SelectedIndex switch
                {
                    1 => !item.IsHidden,
                    2 => item.IsHidden,
                    _ => true
                };
                var matches = all.Where(item => MatchesState(item) && MatchesVisibility(item) &&
                    (selectedKind is null || item.Kind == selectedKind) &&
                    (selectedGroup is null || string.Equals(item.Group, selectedGroup, StringComparison.Ordinal)) &&
                    FocusCompanion.ResourceSearchMatches(item.Label, query));
                var visible = (sort.SelectedIndex switch
                {
                    1 => matches.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
                    2 => matches.OrderBy(item => item.Kind, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
                    3 => matches.OrderByDescending(item => item.IsCurrent).ThenByDescending(item => item.IsOpen).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
                    4 => matches.OrderByDescending(item => item.Name, StringComparer.OrdinalIgnoreCase),
                    5 => matches.OrderBy(item => item.Group, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
                    6 => matches.OrderByDescending(item => item.IsHidden).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
                    7 => matches.OrderByDescending(item => item.IsPinned).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
                    _ => matches
                }).ToArray();
                if (!visibleEntries.SequenceEqual(visible))
                {
                    visibleEntries = visible;
                    list.ItemsSource = visible;
                    foreach (var item in visible)
                        if (previous.Contains(item.Button))
                            list.SelectedItems.Add(item);
                }
                if (first && list.SelectedItems.Count == 0)
                {
                    var initial = preferred is null ? visible.FirstOrDefault(item => item.IsCurrent) :
                        visible.FirstOrDefault(item => ReferenceEquals(item.Button, preferred));
                    if (initial is not null) list.SelectedItem = initial;
                }
                filterExpander.Header = filter.SelectedIndex > 0 || visibilityFilter.SelectedIndex > 0 || selectedGroup is not null || selectedKind is not null || sort.SelectedIndex > 0
                    ? "State, visibility & group filters (active)" : "State, visibility & group filters";
                count.Text = visible.Length == 0 ? "No matching tools. Clear the search or change the filters." :
                    $"{visible.Length} of {all.Length} tools · {all.Count(item => !item.IsHidden)} shown · {all.Count(item => item.IsHidden)} hidden · {all.Count(item => item.IsOpen && !item.IsRetained)} loaded · {all.Count(item => item.IsRetained)} retained · {all.Count(item => item.IsPinned)} pinned";
                filterSummary.Text = FilterSummary(query, filter.SelectedItem as string ?? "All tools",
                    visibilityFilter.SelectedItem as string ?? "All visibility", selectedGroup, selectedKind,
                    sort.SelectedItem as string ?? "Toolbar order", visible.Length, all.Length);
                System.Windows.Automation.AutomationProperties.SetItemStatus(count, count.Text);
                count.ToolTip = count.Text + " Loaded views are unchanged.";
                System.Windows.Automation.AutomationProperties.SetItemStatus(filterSummary, filterSummary.Text);
                filterSummary.ToolTip = filterSummary.Text;
                emptyMessage.Text = all.Length == 0 ? "No session tools are available yet." : "No tools match the current search and filters.";
                emptyHelp.Text = all.Length == 0
                    ? "Session tools come from configured resources and retained tabs. Start a configured resource or close this dialog to choose from the task workspace; this dialog never opens or closes views on its own."
                    : "Clear the search or adjust the filters to show all session tools again. Filtering, sorting and selection never open or close views.";
                emptyClear.Visibility = all.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                emptyPanel.Visibility = visible.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            finally { refreshing = false; }
            UpdateActions();
        }

        void RefreshWithFeedback()
        {
            Refresh();
            feedback.Text = $"Refreshed · {visibleEntries.Length} of {currentEntries.Length} session tool(s) shown · {list.SelectedItems.Count} selected. Loaded views are unchanged.";
        }

        void Reorder(int direction)
        {
            if (list.SelectedItems.Count != 1 || list.SelectedItem is not Entry selected)
                return;
            var all = snapshot();
            int index = Array.FindIndex(all, item => ReferenceEquals(item.Button, selected.Button));
            if (FocusCompanion.TryStepDestination(index, direction, all.Length, out int destination) && move(selected.Button, destination))
            {
                Refresh();
                if (list.SelectedItem is not null)
                {
                    list.ScrollIntoView(list.SelectedItem);
                    WorkspacePicker.FocusResults(list);
                }
                feedback.Text = direction < 0 ? "Moved selected tab one position earlier." : "Moved selected tab one position later.";
            }
        }

        void OpenSelected()
        {
            if (list.SelectedItems.Count != 1 || list.SelectedItem is not Entry item)
                return;
            OpenButton = item.Button;
            DialogResult = true;
        }

        void CopyVisibleSummary()
        {
            if (visibleEntries.Length == 0)
            {
                feedback.Text = "No visible session tools to summarize.";
                return;
            }
            string summary = $"Visible session tools ({visibleEntries.Length:N0} of {currentEntries.Length:N0}):" + Environment.NewLine +
                string.Join(Environment.NewLine, visibleEntries.Select(item => item.Name + " · " + item.Summary)) + Environment.NewLine +
                "No targets or paths are included. Viewing or copying this summary changes no tab or view.";
            WorkspacePicker.CopyText(summary, message => feedback.Text = message, "visible tab names and states");
        }

        void ChangeVisibility(bool hidden)
        {
            var chosen = list.SelectedItems.Cast<Entry>().Where(item => item.IsHidden != hidden).Select(item => item.Button).ToArray();
            if (chosen.Length == 0)
                return;
            setVisibility(chosen, hidden);
            Refresh();
            feedback.Text = $"{chosen.Length} tab(s) {(hidden ? "hidden" : "shown")}; loaded views are unchanged.";
        }
        hide.Click += (_, _) => ChangeVisibility(true);
        show.Click += (_, _) => ChangeVisibility(false);
        showAll.Click += (_, _) =>
        {
            var hidden = snapshot().Where(item => item.IsHidden).Select(item => item.Button).ToArray();
            if (hidden.Length == 0)
            {
                feedback.Text = "No hidden session tools to restore.";
                return;
            }
            setVisibility(hidden, false);
            Refresh();
            feedback.Text = $"{hidden.Length} hidden tab(s) restored to the toolbar; loaded views are unchanged.";
        };
        void ChangeSelection(Action change)
        {
            refreshing = true;
            try { change(); }
            finally { refreshing = false; }
            UpdateActions();
        }
        selectAll.Click += (_, _) => ChangeSelection(list.SelectAll);
        clearSelection.Click += (_, _) => ChangeSelection(list.UnselectAll);
        invert.Click += (_, _) => ChangeSelection(() =>
        {
            var selected = list.SelectedItems.Cast<Entry>().ToHashSet();
            list.UnselectAll();
            foreach (var item in visibleEntries.Where(item => !selected.Contains(item))) list.SelectedItems.Add(item);
        });
        copyNames.Click += (_, _) => WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.SelectedItems.Cast<Entry>().Select(item => item.Name)), message => feedback.Text = message, "selected tab names");
        void SelectCurrent()
        {
            ClearFilters();
            var current = visibleEntries.FirstOrDefault(item => item.IsCurrent);
            if (current is null) return;
            list.UnselectAll(); list.SelectedItem = current; list.ScrollIntoView(current); WorkspacePicker.FocusResults(list);
            feedback.Text = "Located current tab and cleared filters.";
        }
        selectCurrent.Click += (_, _) => SelectCurrent();
        copyTarget.Click += (_, _) => WorkspacePicker.CopyText(string.Join(Environment.NewLine,
            list.SelectedItems.Cast<Entry>().Select(item => item.Detail)), message => feedback.Text = message, "selected tab targets");
        copySelectionSummary.Click += (_, _) =>
        {
            var selected = list.SelectedItems.Cast<Entry>().ToArray();
            if (selected.Length == 0) { feedback.Text = "Select at least one result to summarize its state."; return; }
            string groupState = selected.Select(item => item.Group).Distinct(StringComparer.Ordinal).Count() == 1
                ? (string.IsNullOrWhiteSpace(selected[0].Group) ? "Ungrouped" : "Group: " + selected[0].Group) : "Mixed groups";
            string summary = $"Selection: {selected.Length} of {visibleEntries.Length} visible result(s) · {selected.Count(item => item.IsOpen)} open or retained · {selected.Count(item => item.IsHidden)} hidden · {selected.Count(item => item.IsPinned)} pinned · {selected.Count(item => item.IsCurrent)} current · {groupState}. No names, targets or paths are included.";
            WorkspacePicker.CopyText(summary, message => feedback.Text = message, "selection summary");
        };
        copyFilterSummary.Click += (_, _) =>
        {
            string summary = FilterSummary(search.Text.Trim(), filter.SelectedItem as string ?? "All tools",
                visibilityFilter.SelectedItem as string ?? "All visibility", (groupFilter.SelectedItem as GroupChoice)?.Value,
                (kindFilter.SelectedItem as GroupChoice)?.Value, sort.SelectedItem as string ?? "Toolbar order",
                visibleEntries.Length, currentEntries.Length) + Environment.NewLine +
                $"Selected: {list.SelectedItems.Count} of {visibleEntries.Length} visible result(s). No names, targets or paths are included.";
            WorkspacePicker.CopyText(summary, message => feedback.Text = message, "tab manager filter summary");
        };
        earlier.Click += (_, _) => Reorder(-1);
        later.Click += (_, _) => Reorder(1);
        void MoveToEdge(bool end)
        {
            if (list.SelectedItems.Count != 1 || list.SelectedItem is not Entry selected) return;
            var all = snapshot();
            if (all.Length > 0 && move(selected.Button, end ? all.Length - 1 : 0))
            {
                Refresh();
                if (list.SelectedItem is not null) list.ScrollIntoView(list.SelectedItem);
                feedback.Text = end ? "Moved to toolbar end." : "Moved to toolbar start.";
            }
        }
        first.Click += (_, _) => MoveToEdge(false);
        last.Click += (_, _) => MoveToEdge(true);
        clearGroup.Click += (_, _) =>
        {
            var selected = list.SelectedItems.Cast<Entry>().Where(item => !string.IsNullOrWhiteSpace(item.Group)).Select(item => item.Button).ToArray();
            if (selected.Length == 0) return;
            assignGroup(selected, ""); Refresh(); feedback.Text = $"Removed group from {selected.Length} tab(s).";
        };
        void TogglePinSelected()
        {
            if (list.SelectedItems.Count == 1 && list.SelectedItem is Entry item && togglePin(item.Button))
                Refresh();
        }
        pin.Click += (_, _) => TogglePinSelected();
        group.Click += (_, _) =>
        {
            var selected = list.SelectedItems.Cast<Entry>().ToArray();
            if (selected.Length == 0) return;
            var dialog = new WorkspaceGroupPicker(snapshot(), selected);
            if (WorkspaceDialog.Show(dialog, this) != true) return;
            var live = snapshot().Select(item => item.Button).ToHashSet();
            var chosen = selected.Select(item => item.Button).Where(live.Contains).ToArray();
            if (chosen.Length == 0) return;
            assignGroup(chosen, dialog.Result);
            Refresh();
            if (list.SelectedItem is not null) list.ScrollIntoView(list.SelectedItem);
        };
        filterGroup.Click += (_, _) =>
        {
            var selected = list.SelectedItems.Cast<Entry>().ToArray();
            if (selected.Length == 0 || selected.Select(item => item.Group).Distinct(StringComparer.Ordinal).Count() != 1) return;
            string target = selected[0].Group;
            refreshing = true;
            try
            {
                search.Clear();
                filter.SelectedIndex = visibilityFilter.SelectedIndex = kindFilter.SelectedIndex = 0;
                sort.SelectedIndex = 0;
                groupFilter.SelectedItem = groupFilter.Items.Cast<GroupChoice>().FirstOrDefault(item => item.Value == target);
                filterExpander.IsExpanded = true;
            }
            finally { refreshing = false; }
            Refresh();
        };
        refresh.Click += (_, _) => RefreshWithFeedback();
        open.Click += (_, _) => OpenSelected();
        close.Click += (_, _) =>
        {
            var selectedEntries = list.SelectedItems.Cast<Entry>().ToArray();
            var openEntries = selectedEntries.Where(item => item.IsOpen).ToArray();
            var chosen = openEntries.Select(item => item.Button).ToArray();
            if (chosen.Length == 0)
                return;
            string chosenNames = string.Join(Environment.NewLine, openEntries.Select(item => "• " + item.Name));
            if (!FocusDialog.Confirm(this,
                $"Close {chosen.Length} selected workspace view(s)?" + Environment.NewLine + chosenNames + Environment.NewLine +
                "Embedded applications will be released, not closed. Browser page state may be lost.", "Close selected views"))
                return;
            CloseButtons = chosen;
            DialogResult = true;
        };
        void ClearFilters()
        {
            refreshing = true;
            try
            {
                search.Clear();
                filter.SelectedIndex = 0;
                visibilityFilter.SelectedIndex = 0;
                groupFilter.SelectedIndex = 0;
                kindFilter.SelectedIndex = 0;
                sort.SelectedIndex = 0;
            }
            finally { refreshing = false; }
            Refresh();
            feedback.Text = $"Filters cleared · showing {visibleEntries.Length} of {currentEntries.Length} session tool(s).";
            search.Focus();
        }
        clearFilters.Click += (_, _) => ClearFilters();
        clearSearch.Click += (_, _) =>
        {
            search.Clear();
            search.Focus();
        };
        // These navigation shortcuts are local to this dialog; no global input rules are changed.
        PreviewKeyDown += (_, args) =>
        {
            bool inTextControl = Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase || Keyboard.FocusedElement is ComboBox;
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
                args.Handled = true;
            }
            else if (args.Key == Key.F5 && Keyboard.Modifiers == ModifierKeys.None)
            {
                RefreshWithFeedback();
                args.Handled = true;
            }
            else if (args.Key == Key.Up && Keyboard.Modifiers == ModifierKeys.Alt && !inTextControl && list.IsKeyboardFocusWithin)
            {
                if (list.SelectedItems.Count == 1) { Reorder(-1); args.Handled = true; }
            }
            else if (args.Key == Key.Down && Keyboard.Modifiers == ModifierKeys.Alt && !inTextControl && list.IsKeyboardFocusWithin)
            {
                if (list.SelectedItems.Count == 1) { Reorder(1); args.Handled = true; }
            }
            else if (args.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                args.Handled = true;
                if (clearFilters.IsEnabled) ClearFilters();
                else feedback.Text = "No active filters to clear.";
            }
            else if (args.Key == Key.T && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                args.Handled = true;
                if (selectCurrent.IsEnabled) SelectCurrent();
                else feedback.Text = selectCurrent.ToolTip?.ToString() ?? "No current tab is present in the session results.";
            }
            else if (args.Key == Key.P && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                args.Handled = true;
                if (pin.IsEnabled) TogglePinSelected();
                else feedback.Text = pin.ToolTip?.ToString() ?? "Select exactly one result to pin or unpin.";
            }
            else if (args.Key == Key.C && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                if (list.SelectedItems.Count > 0)
                {
                    CopyReport(list.SelectedItems.Cast<Entry>().ToArray());
                    args.Handled = true;
                }
            }
            else if (args.Key == Key.A && Keyboard.Modifiers == ModifierKeys.Control && !inTextControl)
            {
                if (visibleEntries.Length > 0)
                {
                    SelectVisible(_ => true);
                    args.Handled = true;
                }
            }
        };
        search.TextChanged += (_, _) => Refresh(filtersOnly: true);
        filter.SelectionChanged += (_, _) => Refresh(filtersOnly: true);
        visibilityFilter.SelectionChanged += (_, _) => Refresh(filtersOnly: true);
        groupFilter.SelectionChanged += (_, _) => Refresh(filtersOnly: true);
        kindFilter.SelectionChanged += (_, _) => Refresh(filtersOnly: true);
        sort.SelectionChanged += (_, _) => Refresh(filtersOnly: true);
        list.SelectionChanged += (_, _) => { if (!refreshing) UpdateActions(); };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None && search.Text.Length > 0) { search.Clear(); search.Focus(); args.Handled = true; return; }
            if (args.Key == Key.Enter && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None)
            {
                args.Handled = true;
                OpenSelected();
            }
        };
        list.MouseDoubleClick += (_, args) =>
        {
            if (list.SelectedItems.Count == 1 && args.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(list, source) is ListBoxItem)
                OpenSelected();
        };
        void SelectVisible(Func<Entry, bool> predicate)
        {
            ChangeSelection(() =>
            {
                list.UnselectAll();
                foreach (Entry item in visibleEntries.Where(predicate))
                    list.SelectedItems.Add(item);
            });
        }
        void SelectEdge(bool lastResult)
        {
            if (visibleEntries.Length == 0)
                return;
            ChangeSelection(() =>
            {
                list.UnselectAll();
                list.SelectedItem = visibleEntries[lastResult ? visibleEntries.Length - 1 : 0];
            });
            WorkspacePicker.FocusResults(list);
        }
        void CopyReport(IEnumerable<Entry> entries, string subject = "resource report")
        {
            var chosen = entries.ToArray();
            if (chosen.Length == 0) return;
            string report = string.Join(Environment.NewLine + Environment.NewLine, chosen.Select(item => item.Label));
            WorkspacePicker.CopyText(report, message => feedback.Text = message, subject);
        }
        void AddReviewActions(ItemsControl menu)
        {
            WorkspacePicker.MenuAction(menu, "Jump to first result", () => SelectEdge(false), visibleEntries.Length > 0, "Back");
            WorkspacePicker.MenuAction(menu, "Jump to last result", () => SelectEdge(true), visibleEntries.Length > 0, "Forward");
            WorkspacePicker.MenuAction(menu, "Select shown results", () => SelectVisible(item => !item.IsHidden), visibleEntries.Any(item => !item.IsHidden), "Check");
            WorkspacePicker.MenuAction(menu, "Select hidden results", () => SelectVisible(item => item.IsHidden), visibleEntries.Any(item => item.IsHidden), "Check");
            menu.Items.Add(new Separator());
            WorkspacePicker.MenuAction(menu, "Copy selected full details", () => CopyReport(list.SelectedItems.Cast<Entry>().ToArray(), "selected full tab details"), list.SelectedItems.Count > 0, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy visible names and states", CopyVisibleSummary, visibleEntries.Length > 0, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy visible resource report", () => CopyReport(visibleEntries, "visible resource report"), visibleEntries.Length > 0, "Copy");
        }
        review.Click += (_, _) =>
        {
            ContextMenu menu = new() { PlacementTarget = review };
            AddReviewActions(menu);
            review.ContextMenu = menu;
            menu.IsOpen = true;
        };
        WorkspacePicker.RowMenu(list, menu =>
        {
            UpdateActions();
            WorkspacePicker.MenuButton(menu, open);
            WorkspacePicker.MenuButton(menu, close, list.SelectedItems.Count == 1 ? "Close tab…" : "Close selected tabs…");
            menu.Items.Add(new Separator());
            var visibility = WorkspacePicker.MenuGroup(menu, "Toolbar visibility", "Info");
            WorkspacePicker.MenuButton(visibility, hide);
            WorkspacePicker.MenuButton(visibility, show);
            WorkspacePicker.MenuButton(visibility, showAll);
            var organize = WorkspacePicker.MenuGroup(menu, "Organize", "Edit");
            WorkspacePicker.MenuButton(organize, pin);
            WorkspacePicker.MenuButton(organize, group);
            WorkspacePicker.MenuButton(organize, filterGroup);
            organize.Items.Add(new Separator());
            WorkspacePicker.MenuButton(organize, earlier);
            WorkspacePicker.MenuButton(organize, later);
            WorkspacePicker.MenuButton(organize, first);
            WorkspacePicker.MenuButton(organize, last);
            WorkspacePicker.MenuButton(organize, clearGroup);
            var copy = WorkspacePicker.MenuGroup(menu, "Copy information", "Copy");
            WorkspacePicker.MenuAction(copy, "Copy selected names", () =>
                WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.SelectedItems.Cast<Entry>().Select(item => item.Name)), message => feedback.Text = message, "selected tab names"),
                list.SelectedItems.Count > 0, "Copy");
            WorkspacePicker.MenuAction(copy, "Copy selected targets", () =>
                WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.SelectedItems.Cast<Entry>().Select(item => item.Detail)), message => feedback.Text = message, "selected tab targets"),
                list.SelectedItems.Count > 0, "Copy");
            WorkspacePicker.MenuAction(copy, "Copy visible names and states", CopyVisibleSummary, visibleEntries.Length > 0, "Copy");
            var selection = WorkspacePicker.MenuGroup(menu, "Selection", "Check");
            WorkspacePicker.MenuButton(selection, selectAll);
            WorkspacePicker.MenuButton(selection, clearSelection);
            WorkspacePicker.MenuButton(selection, invert);
            WorkspacePicker.MenuButton(selection, selectCurrent);
            var reviewMenu = WorkspacePicker.MenuGroup(menu, "Review results", "Search");
            AddReviewActions(reviewMenu);
        }, () => feedback.Text = "No visible session tools to manage.");
        Refresh(first: true);
        Loaded += (_, _) =>
        {
            if (preferred is not null && list.SelectedItem is not null)
            {
                list.ScrollIntoView(list.SelectedItem);
                WorkspacePicker.FocusResults(list);
            }
            else search.Focus();
        };
    }
}
