using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus.Desktop;

/// <summary>Browses discovery shortcuts; a catalogue entry is not proof that an executable is installed or compatible.</summary>
internal sealed class ApplicationCatalogWindow : Window
{
    /// <summary>Explicitly accepted application discovery shortcut.</summary>
    internal ApplicationPreset? Result { get; private set; }

    /// <summary>Builds a searchable catalogue without launching an application.</summary>
    internal ApplicationCatalogWindow()
    {
        Title = "Application catalogue"; Width = 760; Height = 600; MinWidth = 340; MinHeight = 320;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        AutomationProperties.SetName(root, "Application catalogue dialog layout");
        AutomationProperties.SetHelpText(root, "Searchable catalogue of application discovery shortcuts. Choosing a catalogue entry only returns it for explicit executable discovery; this dialog never launches an application or changes saved tasks.");
        var list = new ListBox();
        System.Windows.Automation.AutomationProperties.SetName(list, "Application catalogue results");
        System.Windows.Automation.AutomationProperties.SetHelpText(list, "Matching catalogue entries. Use arrow keys to select, Ctrl+Home or Ctrl+End to jump, Enter or double-click to open Find selected executable, and Shift+F10 or the Menu key for row actions. Selecting or copying never launches an application.");
        list.ToolTip = "Select a catalogue entry to view its exact executable filename; Enter searches for it and never launches automatically.";
        WorkspacePicker.Describe(list, "Name", "Description", "Executable");
        var header = WorkspaceDialog.Heading(Title, "App", "Choose a work application to locate its exact executable. Catalogue entries do not launch applications or certify native hosting.");
        AutomationProperties.SetName(header, "Application catalogue search, filters and guidance");
        AutomationProperties.SetHelpText(header, "Contains search, category, sort, match mode, shortlist and reset controls for this catalogue dialog only. Viewing or changing them never launches applications or changes saved tasks.");
        var search = WorkspacePicker.Search(header, "Search applications, categories or filenames", list);
        System.Windows.Automation.AutomationProperties.SetHelpText(search, "Search application names, categories, descriptions or filenames. Escape clears search only. Ctrl+F returns to search; Ctrl+L moves to results.");
        search.ToolTip = "Search the catalogue. Escape clears only search; Ctrl+F focuses search and Ctrl+L moves to results.";
        var matchMode = new ComboBox { ItemsSource = new[] { "All search terms", "Exact application name", "Exact executable filename", "Executable filename prefix" }, SelectedIndex = 0,
            ToolTip = "Choose how search text must match application names or executable filenames." };
        System.Windows.Automation.AutomationProperties.SetName(matchMode, "Application search match mode");
        System.Windows.Automation.AutomationProperties.SetHelpText(matchMode, "All search terms matches words in name, category and description. Exact and prefix modes compare application names or executable filenames.");
        var matchModeLabel = new Label { Content = "Match mode", Target = matchMode, Padding = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(matchModeLabel, "Application search match mode label");
        AutomationProperties.SetHelpText(matchModeLabel, "Labels the match mode choice. Changing the choice changes only how this dialog searches and never launches an application.");
        AutomationProperties.SetLabeledBy(matchMode, matchModeLabel);
        header.Children.Add(matchModeLabel);
        header.Children.Add(matchMode);
        string[] categories = ApplicationCatalog.All.Select(item => item.Category).Distinct().ToArray();
        var category = new ComboBox { ItemsSource = new[] { $"All categories ({ApplicationCatalog.All.Count})" }.Concat(categories.Select(value => $"{value} ({ApplicationCatalog.All.Count(item => item.Category == value)})")).ToArray(),
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6), ToolTip = "Limit catalogue results to one category without changing search terms." };
        System.Windows.Automation.AutomationProperties.SetName(category, "Application catalogue category filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(category, "Filters results to one category. Category counts show the full catalogue size; the result count below reflects search and shortlist filters.");
        var categoryLabel = new Label { Content = "Category", Target = category, Padding = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(categoryLabel, "Application catalogue category filter label");
        AutomationProperties.SetHelpText(categoryLabel, "Labels the category filter. Changing it narrows or widens only the visible catalogue matches in this dialog.");
        AutomationProperties.SetLabeledBy(category, categoryLabel);
        var filterOptions = new StackPanel();
        var catalogFilters = new Expander { Header = "Category, sort & shortlist", Content = filterOptions };
        header.Children.Add(catalogFilters);
        filterOptions.Children.Add(categoryLabel);
        filterOptions.Children.Add(category);
        var sort = new ComboBox { ItemsSource = new[] { "Best match", "Name A–Z", "Executable A–Z", "Catalogue order", "Name Z–A", "Executable Z–A", "Category then name" },
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6), ToolTip = "Change result order only; discovery and executable selection remain unchanged." };
        System.Windows.Automation.AutomationProperties.SetName(sort, "Application catalogue result order");
        System.Windows.Automation.AutomationProperties.SetHelpText(sort, "Chooses the visible order of catalogue matches. Sorting never launches applications or changes saved tasks.");
        var sortLabel = new Label { Content = "Sort results", Target = sort, Padding = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(sortLabel, "Application catalogue sort results label");
        AutomationProperties.SetHelpText(sortLabel, "Labels the result ordering choice. Sorting changes only the visible order and leaves saved tasks, discovery and executable selection unchanged.");
        AutomationProperties.SetLabeledBy(sort, sortLabel);
        filterOptions.Children.Add(sortLabel);
        filterOptions.Children.Add(sort);
        bool updating = false;
        var shortlist = new HashSet<ApplicationPreset>();
        bool shortlistOnly = false;
        var shortlistFilter = new CheckBox { Content = "Shortlist only", Margin = new Thickness(0, 4, 0, 4), IsChecked = false,
            ToolTip = "Show only entries added to this dialog's temporary shortlist." };
        System.Windows.Automation.AutomationProperties.SetName(shortlistFilter, "Show shortlisted catalogue entries only");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortlistFilter, "Filters to entries in the private temporary shortlist. Shortlist entries are not saved. Use Catalogue tools to add or clear entries.");
        filterOptions.Children.Add(shortlistFilter);
        ApplicationPreset? rememberedSelection = null;
        var resetFilters = new Button { Content = "Reset filters", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4), HorizontalAlignment = HorizontalAlignment.Left,
            ToolTip = "Reset search, category, sort, match mode and shortlist filter without launching or saving anything." };
        WorkspaceIcons.SetGlyph(resetFilters, "Refresh");
        System.Windows.Automation.AutomationProperties.SetName(resetFilters, "Reset application catalogue filters");
        System.Windows.Automation.AutomationProperties.SetHelpText(resetFilters, "Clears search, category, sort, match mode and shortlist filtering, then returns focus to search. Saved tasks and discovery entries stay unchanged.");
        header.Children.Add(resetFilters);
        var count = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(count, "Application catalogue result count");
        System.Windows.Automation.AutomationProperties.SetHelpText(count, "Shows how many catalogue entries match the current search, category, sort mode, match mode and shortlist filter.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(count, System.Windows.Automation.AutomationLiveSetting.Polite);
        count.ToolTip = "Visible result count for the current catalogue filters; updating filters changes only this dialog view.";
        header.Children.Add(count);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(feedback, "Application catalogue action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(feedback, "Announces copy, filter and reset results for this catalogue dialog. Feedback never launches an application or changes saved tasks.");
        feedback.ToolTip = "Status messages for catalogue copies and filter resets; no application launches or task changes.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        var browseActions = new WrapPanel();
        AutomationProperties.SetName(browseActions, "Application catalogue search navigation actions");
        AutomationProperties.SetHelpText(browseActions, "Contains Clear search, First result and Last result controls. These actions move focus or clear search only and never launch an application or change saved tasks.");
        header.Children.Add(browseActions);
        var clearQuery = WorkspacePicker.Action(browseActions, "Clear search", "Close", () => { search.Clear(); feedback.Text = "Search cleared; other filters remain."; search.Focus(); });
        var first = WorkspacePicker.Action(browseActions, "First result", "Search", () => { if (list.Items.Count > 0) { list.SelectedIndex = 0; list.ScrollIntoView(list.SelectedItem); list.Focus(); } });
        var last = WorkspacePicker.Action(browseActions, "Last result", "Search", () => { if (list.Items.Count > 0) { list.SelectedIndex = list.Items.Count - 1; list.ScrollIntoView(list.SelectedItem); list.Focus(); } });
        var categoryCount = new TextBlock { TextWrapping = TextWrapping.Wrap,
            ToolTip = "Shows how many categories current matches cover, or the full entry count of the selected category before search." };
        System.Windows.Automation.AutomationProperties.SetName(categoryCount, "Application catalogue category coverage");
        System.Windows.Automation.AutomationProperties.SetHelpText(categoryCount, "Reports how many categories are represented by current matches or how many entries the selected category contains before search. Filtering changes only this dialog view.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(categoryCount, System.Windows.Automation.AutomationLiveSetting.Polite);
        filterOptions.Children.Add(categoryCount);
        var tools = new Menu { Margin = new Thickness(0, 4, 0, 0),
            ToolTip = "Catalogue tools: temporary shortlist, filter and copy commands. None launches an application or changes saved tasks." };
        System.Windows.Automation.AutomationProperties.SetName(tools, "Application catalogue tools menu");
        System.Windows.Automation.AutomationProperties.SetHelpText(tools, "Provides temporary shortlist, selection, filter and copy commands for this dialog only. The shortlist is private and is never saved.");
        var toolMenu = new MenuItem { Header = "Catalogue tools" };
        System.Windows.Automation.AutomationProperties.SetName(toolMenu, "Catalogue tools");
        System.Windows.Automation.AutomationProperties.SetHelpText(toolMenu, "Open for shortlist, filter, selection and copy commands. Actions change only this dialog and never launch or certify an application.");
        toolMenu.ToolTip = "Open catalogue tools for temporary shortlist, filter, selection and copy actions; nothing here launches an application or changes saved tasks.";
        tools.Items.Add(toolMenu);
        header.Children.Add(tools);
        var shortlistStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(shortlistStatus, "Application catalogue shortlist status");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortlistStatus, "Reports the number of shortlisted entries, whether only shortlist matches are shown, and that the shortlist is private to this dialog.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(shortlistStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        shortlistStatus.ToolTip = "Temporary private shortlist count and filter state for this dialog; entries are never saved.";
        header.Children.Add(shortlistStatus);
        var footer = new StackPanel();
        AutomationProperties.SetName(footer, "Application catalogue selection details and actions");
        AutomationProperties.SetHelpText(footer, "Shows read-only selected entry details, feedback and action buttons. Choosing an action never launches an application automatically or changes saved tasks.");
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap,
            ToolTip = "Read-only details for the selected catalogue entry. Use Find selected executable to search for its exact executable; nothing launches automatically." };
        System.Windows.Automation.AutomationProperties.SetName(detail, "Selected application details");
        System.Windows.Automation.AutomationProperties.SetHelpText(detail, "Read-only information for the selected catalogue entry. Confirm with Find selected executable to search for its exact executable; nothing launches automatically.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(detail, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(detail);
        footer.Children.Add(feedback);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        AutomationProperties.SetName(actions, "Application catalogue actions");
        AutomationProperties.SetHelpText(actions, "Find selected executable, copy details or cancel. Actions either return the selected entry for explicit search or copy text; they never launch an application automatically.");
        footer.Children.Add(actions);
        var accept = WorkspacePicker.Action(actions, "Find selected executable…", "Search", () =>
        {
            if (list.SelectedItem is ApplicationPreset preset) { Result = preset; DialogResult = true; }
        });
        var copyFilename = WorkspacePicker.Action(actions, "Copy filename", "Copy", () =>
        {
            if (list.SelectedItem is not ApplicationPreset preset) return;
            WorkspacePicker.CopyText(preset.Executable, message => feedback.Text = message, "executable filename");
        });
        var copyDetails = WorkspacePicker.Action(actions, "Copy application details", "Copy", () =>
        {
            if (list.SelectedItem is ApplicationPreset preset)
                WorkspacePicker.CopyText(preset.Name + Environment.NewLine + preset.Category + Environment.NewLine + preset.Executable, message => feedback.Text = message, "application details");
        });
        var copyName = WorkspacePicker.Action(actions, "Copy application name", "Copy", () => { if (list.SelectedItem is ApplicationPreset preset) WorkspacePicker.CopyText(preset.Name, message => feedback.Text = message, "application name"); });
        var copyDescription = WorkspacePicker.Action(actions, "Copy description", "Copy", () => { if (list.SelectedItem is ApplicationPreset preset) WorkspacePicker.CopyText(preset.Description, message => feedback.Text = message, "application description"); });
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => DialogResult = false);
        cancel.IsCancel = true;
        System.Windows.Automation.AutomationProperties.SetName(cancel, "Cancel application catalogue without launching");
        System.Windows.Automation.AutomationProperties.SetHelpText(cancel, "Closes the catalogue without selecting an application, launching anything or changing saved tasks. Escape has the same effect.");
        cancel.ToolTip = "Close the catalogue without choosing or launching an application (Escape).";
        void Selection()
        {
            if (list.SelectedItem is ApplicationPreset selected) rememberedSelection = selected;
            bool hasSelection = list.SelectedItem is ApplicationPreset;
            WorkspacePicker.SetActionState(accept, hasSelection,
                "Open executable discovery for the selected catalogue entry; nothing launches automatically.",
                "Select an application entry to search for its exact executable.");
            WorkspacePicker.SetActionState(copyFilename, hasSelection,
                "Copy the selected entry's executable filename without launching it.", "Select an application entry to copy its filename.");
            WorkspacePicker.SetActionState(copyDetails, hasSelection,
                "Copy the selected entry's name, category and executable filename without launching it.", "Select an application entry to copy its details.");
            WorkspacePicker.SetActionState(copyName, hasSelection,
                "Copy the selected entry's application name without launching it.", "Select an application entry to copy its name.");
            WorkspacePicker.SetActionState(copyDescription, hasSelection,
                "Copy the selected entry's description without launching it.", "Select an application entry to copy its description.");
            detail.Text = list.SelectedItem is ApplicationPreset preset ? $"Selected {list.SelectedIndex + 1} of {list.Items.Count}: {preset.Name} · {preset.Category} · {preset.Executable}" + (shortlist.Contains(preset) ? " · Shortlisted" : "") :
                "Select an application to search for its installation.";
            ApplicationPreset? listed = list.SelectedItem as ApplicationPreset;
            AutomationProperties.SetItemStatus(list, listed is null
                ? $"No result selected. {list.Items.Count} matching catalogue entries."
                : $"Selected result {list.SelectedIndex + 1} of {list.Items.Count}: {listed.Name}, {listed.Category}.");
            AutomationProperties.SetItemStatus(detail, detail.Text);
        }
        ApplicationPreset[] displayed = Array.Empty<ApplicationPreset>();
        void Refresh()
        {
            if (updating) return;
            var previous = list.SelectedItem as ApplicationPreset ?? rememberedSelection;
            string? activeCategory = category.SelectedIndex > 0 ? categories[category.SelectedIndex - 1] : null;
            IEnumerable<ApplicationPreset> candidates = ApplicationCatalog.SearchByMode(search.Text, activeCategory, matchMode.SelectedIndex);
            if (shortlistOnly) candidates = candidates.Where(shortlist.Contains);
            var matches = (sort.SelectedIndex switch
            {
                1 => candidates.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
                2 => candidates.OrderBy(item => item.Executable, StringComparer.OrdinalIgnoreCase),
                3 => candidates,
                4 => candidates.OrderByDescending(item => item.Name, StringComparer.OrdinalIgnoreCase),
                5 => candidates.OrderByDescending(item => item.Executable, StringComparer.OrdinalIgnoreCase),
                6 => candidates.OrderBy(item => item.Category, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
                _ => candidates.OrderBy(item => FocusDashboardTools.CommandRank(item.Name, item.Description, search.Text))
            }).ToArray();
            if (!displayed.SequenceEqual(matches))
            {
                displayed = matches;
                list.ItemsSource = matches;
                list.SelectedItem = previous is not null && matches.Contains(previous) ? previous : null;
            }
            bool filtersActive = search.Text.Length > 0 || category.SelectedIndex != 0 || sort.SelectedIndex != 0 || matchMode.SelectedIndex != 0 || shortlistOnly;
            WorkspacePicker.SetActionState(resetFilters, filtersActive, "Reset search, category, sort, match mode and shortlist filter.", "All filters and sorting already use their defaults.");
            AutomationProperties.SetItemStatus(resetFilters, filtersActive
                ? "Filters or sorting differ from their defaults and can be reset."
                : "All filters and sorting already use their defaults.");
            catalogFilters.Header = category.SelectedIndex > 0 || sort.SelectedIndex > 0 || shortlistOnly
                ? "Category, sort & shortlist (active)" : "Category, sort & shortlist";
            count.Text = matches.Length == 0 ? "No matches. Change the search mode, category or shortlist filter." : $"{matches.Length} of {ApplicationCatalog.All.Count} catalogue entries";
            WorkspacePicker.SetActionState(clearQuery, search.Text.Length > 0, "Clear search text and keep other filters.", "Search is already empty.");
            WorkspacePicker.SetActionState(first, matches.Length > 0, "Select the first result. Shortcut: Ctrl+Home in results.", "No matching results are available.");
            WorkspacePicker.SetActionState(last, matches.Length > 0, "Select the last result. Shortcut: Ctrl+End in results.", "No matching results are available.");
            shortlistFilter.IsChecked = shortlistOnly;
            shortlistFilter.IsEnabled = shortlist.Count > 0 || shortlistOnly;
            string shortlistHelp = shortlistOnly ? "Showing shortlist matches only. Uncheck to return to all matching entries." :
                shortlist.Count > 0 ? $"Show only the {shortlist.Count} temporary shortlist entries." : "Add entries through Catalogue tools to use the shortlist filter.";
            shortlistFilter.ToolTip = shortlistHelp;
            AutomationProperties.SetHelpText(shortlistFilter, shortlistFilter.IsEnabled ? shortlistHelp : "The temporary shortlist is empty. Use Catalogue tools to add entries before filtering.");
            string shortlistState = shortlistOnly
                ? "Showing shortlist matches only."
                : shortlist.Count > 0 ? $"{shortlist.Count} shortlisted entries available; the shortlist filter is off."
                : "The temporary shortlist is empty.";
            AutomationProperties.SetItemStatus(shortlistFilter, shortlistState);
            categoryCount.Text = activeCategory is null ? $"{matches.Select(item => item.Category).Distinct().Count()} categories represented" : $"{ApplicationCatalog.All.Count(item => item.Category == activeCategory)} entries in selected category before search";
            AutomationProperties.SetItemStatus(categoryCount, categoryCount.Text);
            shortlistStatus.Text = $"{shortlist.Count} shortlisted · {(shortlistOnly ? "showing shortlist matches only" : "showing all matching entries")} · shortlist is private to this dialog";
            AutomationProperties.SetItemStatus(search, search.Text.Length == 0
                ? "Search is empty; all catalogue entries are eligible for the current category, match mode and shortlist filters."
                : $"Search contains {search.Text.Length:N0} characters; matching entries are filtered by the current category, match mode and shortlist.");
            AutomationProperties.SetItemStatus(matchMode, matchMode.SelectedItem is string selectedMode
                ? $"Match mode: {selectedMode}. Changes only how this dialog matches search text."
                : "Match mode is unavailable.");
            AutomationProperties.SetItemStatus(category, activeCategory is null
                ? "All categories selected."
                : $"Category filter: {activeCategory}.");
            AutomationProperties.SetItemStatus(sort, sort.SelectedItem is string selectedOrder
                ? $"Result order: {selectedOrder}. Sorting changes only the visible order in this dialog."
                : "Result order is unavailable.");
            AutomationProperties.SetItemStatus(count, count.Text);
            AutomationProperties.SetItemStatus(shortlistStatus, shortlistStatus.Text);
            AutomationProperties.SetItemStatus(clearQuery, search.Text.Length > 0
                ? $"Search has {search.Text.Length:N0} characters and can be cleared without changing other filters."
                : "Search is already empty.");
            AutomationProperties.SetItemStatus(first, matches.Length > 0
                ? $"First result is available among {matches.Length:N0} matching entries."
                : "No matching results are available.");
            AutomationProperties.SetItemStatus(last, matches.Length > 0
                ? $"Last result is available among {matches.Length:N0} matching entries."
                : "No matching results are available.");
            AutomationProperties.SetItemStatus(toolMenu, $"Catalogue tools menu. {shortlist.Count} shortlisted entries; {matches.Length:N0} visible results; actions never save the shortlist or launch applications.");
            Selection();
        }
        resetFilters.Click += (_, _) =>
        {
            updating = true;
            try { category.SelectedIndex = 0; sort.SelectedIndex = 0; matchMode.SelectedIndex = 0; shortlistOnly = false; shortlistFilter.IsChecked = false; search.Clear(); }
            finally { updating = false; }
            Refresh();
            feedback.Text = $"Filters reset · showing all {ApplicationCatalog.All.Count} catalogue entries.";
            search.Focus();
        };
        shortlistFilter.Checked += (_, _) => { if (!shortlistOnly) { shortlistOnly = true; Refresh(); } };
        shortlistFilter.Unchecked += (_, _) => { if (shortlistOnly) { shortlistOnly = false; Refresh(); } };
        // Populate commands on opening so filters and selection cannot leave stale enabled states.
        toolMenu.SubmenuOpened += (_, args) =>
        {
            if (!ReferenceEquals(args.Source, toolMenu)) return;
            toolMenu.Items.Clear();
            ApplicationPreset? selected = list.SelectedItem as ApplicationPreset;
            var filterMenu = WorkspacePicker.MenuGroup(toolMenu, "Filters and selection", "Search");
            AutomationProperties.SetHelpText(filterMenu, "Commands that change or inspect catalogue filters and selection only. They never launch an application or change saved tasks.");
            AutomationProperties.SetName(filterMenu, "Catalogue filters and selection commands");
            filterMenu.ToolTip = "Filter and selection commands for this catalogue view only.";
            WorkspacePicker.MenuAction(filterMenu, "Show selected category", () =>
            {
                if (list.SelectedItem is ApplicationPreset item) category.SelectedIndex = Array.IndexOf(categories, item.Category) + 1;
            }, selected is not null, "Search");
            WorkspacePicker.MenuAction(filterMenu, "Clear category only", () => category.SelectedIndex = 0, category.SelectedIndex > 0, "Refresh");
            WorkspacePicker.MenuAction(filterMenu, "Use selected filename as exact query", () =>
            {
                if (list.SelectedItem is not ApplicationPreset item) return;
                updating = true;
                try { search.Text = item.Executable; matchMode.SelectedIndex = 2; }
                finally { updating = false; }
                Refresh(); search.Focus();
            }, selected is not null, "Search");
            WorkspacePicker.MenuAction(filterMenu, "Previous result", () =>
            {
                if (list.SelectedIndex > 0) { list.SelectedIndex--; WorkspacePicker.FocusResults(list); }
            }, list.SelectedIndex > 0, "Search");
            WorkspacePicker.MenuAction(filterMenu, "Next result", () =>
            {
                if (list.SelectedIndex + 1 < list.Items.Count) { list.SelectedIndex++; WorkspacePicker.FocusResults(list); }
            }, list.SelectedIndex + 1 < list.Items.Count, "Search");
            var shortlistMenu = WorkspacePicker.MenuGroup(toolMenu, "Temporary shortlist", "Note");
            AutomationProperties.SetHelpText(shortlistMenu, "Commands for the temporary private shortlist. The shortlist is never saved and its actions never launch applications.");
            AutomationProperties.SetName(shortlistMenu, "Temporary shortlist commands");
            shortlistMenu.ToolTip = "Add, remove, filter or copy temporary shortlist entries; nothing is saved.";
            WorkspacePicker.MenuAction(shortlistMenu, selected is not null && shortlist.Contains(selected) ? "Remove selected from shortlist" : "Add selected to shortlist", () =>
            {
                if (list.SelectedItem is not ApplicationPreset item) return;
                if (!shortlist.Add(item)) shortlist.Remove(item);
                Refresh();
            }, selected is not null, "Check");
            WorkspacePicker.MenuAction(shortlistMenu, shortlistOnly ? "Show all matching entries" : "Show shortlisted entries only", () =>
            {
                shortlistOnly = !shortlistOnly; Refresh();
            }, shortlistOnly || shortlist.Count > 0, "Search");
            WorkspacePicker.MenuAction(shortlistMenu, "Copy complete shortlist", () =>
                WorkspacePicker.CopyText(ApplicationCatalog.CopyTable(ApplicationCatalog.All.Where(shortlist.Contains)), message => feedback.Text = message, "complete shortlist"), shortlist.Count > 0, "Copy");
            WorkspacePicker.MenuAction(shortlistMenu, "Clear shortlist", () =>
            {
                shortlist.Clear(); shortlistOnly = false; Refresh();
            }, shortlist.Count > 0, "Delete");
            var copyMenu = WorkspacePicker.MenuGroup(toolMenu, "Copy results", "Copy");
            AutomationProperties.SetHelpText(copyMenu, "Commands that copy visible filenames, the visible table or the selected category. Copying changes no filters, selection or saved tasks.");
            AutomationProperties.SetName(copyMenu, "Copy catalogue results commands");
            copyMenu.ToolTip = "Copy visible filenames, table rows or selected category to the clipboard.";
            WorkspacePicker.MenuAction(copyMenu, "Copy visible filenames", () =>
                WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed.Select(item => item.Executable).Distinct(StringComparer.OrdinalIgnoreCase)), message => feedback.Text = message, "visible executable filenames"), displayed.Length > 0, "Copy");
            WorkspacePicker.MenuAction(copyMenu, "Copy visible table", () =>
                WorkspacePicker.CopyText(ApplicationCatalog.CopyTable(displayed), message => feedback.Text = message, "visible catalogue table"), displayed.Length > 0, "Copy");
            WorkspacePicker.MenuAction(copyMenu, "Copy selected category", () =>
            {
                if (list.SelectedItem is ApplicationPreset item) WorkspacePicker.CopyText(item.Category, message => feedback.Text = message, "selected category");
            }, selected is not null, "Copy");
        };
        // A native submenu needs an initial item to expose its opening affordance.
        toolMenu.Items.Add(new MenuItem { Header = "Catalogue tools", IsEnabled = false });
        PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (args.Key == Key.F) { search.Focus(); search.SelectAll(); args.Handled = true; }
            else if (args.Key == Key.L && WorkspacePicker.FocusResults(list)) args.Handled = true;
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape && search.Text.Length > 0) { search.Clear(); feedback.Text = "Search cleared; other filters remain."; search.Focus(); args.Handled = true; return; }
            if (Keyboard.Modifiers == ModifierKeys.Control && args.Key is (Key.Home or Key.End) && list.Items.Count > 0)
            {
                list.SelectedIndex = args.Key == Key.Home ? 0 : list.Items.Count - 1;
                list.ScrollIntoView(list.SelectedItem);
                list.Focus();
                args.Handled = true;
                return;
            }
            if (args.Key != Key.Enter || !accept.IsEnabled) return;
            accept.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, accept));
            args.Handled = true;
        };
        search.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Escape || search.Text.Length == 0) return;
            search.Clear();
            feedback.Text = "Search cleared; other filters remain.";
            search.Focus();
            args.Handled = true;
        };
        list.MouseDoubleClick += (_, args) =>
        {
            if (accept.IsEnabled && args.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(list, source) is ListBoxItem)
                accept.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, accept));
        };
        WorkspacePicker.RowMenu(list, menu => { WorkspacePicker.MenuButton(menu, accept); WorkspacePicker.MenuButton(menu, copyFilename); WorkspacePicker.MenuButton(menu, copyDetails); WorkspacePicker.MenuButton(menu, copyName); WorkspacePicker.MenuButton(menu, copyDescription); });
        list.SelectionChanged += (_, _) => { feedback.Text = ""; Selection(); };
        search.TextChanged += (_, _) => Refresh();
        category.SelectionChanged += (_, _) => Refresh();
        sort.SelectionChanged += (_, _) => Refresh();
        matchMode.SelectionChanged += (_, _) => Refresh();
        var headerScroll = new ScrollViewer { Content = header, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxHeight = 350 };
        AutomationProperties.SetName(headerScroll, "Scrollable application catalogue filters and guidance");
        AutomationProperties.SetHelpText(headerScroll, "Scrollable region containing catalogue search, category, sort, match mode, shortlist and reset controls. Scrolling changes no results until a control is used.");
        SizeChanged += (_, _) => headerScroll.MaxHeight = Math.Max(100, ActualHeight * .43);
        root.Children.Add(WorkspaceDialog.Band(headerScroll, Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        WorkspacePicker.EnableActionArrows(root);
        Content = root;
        Refresh();
        Loaded += (_, _) => search.Focus();
    }
}
