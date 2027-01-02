using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Session;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Assigns resources to an existing or new group, or explicitly removes grouping.</summary>
internal sealed class WorkspaceGroupPicker : Window
{
    /// <summary>Accepted exact group identity; an empty value is an explicit ungroup operation.</summary>
    internal string Result { get; private set; } = "";

    /// <summary>Existing group identity and its membership counts.</summary>
    private sealed record Choice(string Name, int Count, int SelectedCount)
    {
        /// <summary>Human-readable membership and selection counts.</summary>
        public string Detail => $"{Count} resource(s) · {SelectedCount} already selected";
    }

    /// <summary>Creates a grouping draft without changing live resources until accepted.</summary>
    internal WorkspaceGroupPicker(WorkspaceTabManager.Entry[] all, WorkspaceTabManager.Entry[] selected)
    {
        Title = "Resource groups";
        Width = 620;
        Height = 580;
        MinWidth = 350;
        MinHeight = 320;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var heading = WorkspaceDialog.Heading("Resource groups", "List",
            $"Organize {selected.Length} selected resource(s). Grouping never opens, closes or hides a view.");
        var identities = selected.Select(item => item.Group).Distinct(StringComparer.Ordinal).ToArray();
        heading.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = identities.Length == 1 ?
            "Current group: " + (string.IsNullOrWhiteSpace(identities[0]) ? "Ungrouped" : identities[0]) :
            $"Mixed groups · {selected.Count(item => string.IsNullOrWhiteSpace(item.Group))} ungrouped" });
        var detail = new Expander { Header = $"Selected resources ({selected.Length})", Margin = new Thickness(0, 6, 0, 4),
            ToolTip = "Review the selected resources before assigning them. Expanding or filtering changes only this preview." };
        System.Windows.Automation.AutomationProperties.SetHelpText(detail, "Shows selected resource names and current groups. Expanding, collapsing or filtering does not change live resources or grouping.");
        var names = new StackPanel();
        var selectedSearch = new TextBox { Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "Filter selected resources by name or current group. Escape clears this preview filter only." };
        System.Windows.Automation.AutomationProperties.SetName(selectedSearch, "Find selected resources");
        System.Windows.Automation.AutomationProperties.SetHelpText(selectedSearch, "Type to filter the selected-resource preview by resource name or current group. Escape clears this filter without changing the destination search or group selection.");
        names.Children.Add(new Label { Content = "Find selected resources", Target = selectedSearch });
        names.Children.Add(selectedSearch);
        var selectedCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "Shows how many selected resources are visible in this preview. Filtering or clearing this preview changes no live resource or group." };
        System.Windows.Automation.AutomationProperties.SetName(selectedCount, "Selected resource preview count");
        System.Windows.Automation.AutomationProperties.SetHelpText(selectedCount, "Reports selected resource preview matches. Filtering this preview only hides rows here and never changes grouping, toolbar order or live views.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(selectedCount, System.Windows.Automation.AutomationLiveSetting.Polite);
        names.Children.Add(selectedCount);
        var previewActions = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        names.Children.Add(previewActions);
        var clearPreviewFilter = WorkspacePicker.ActionButton(previewActions, "Clear preview filter", "Close");
        var copyVisibleSelected = WorkspacePicker.ActionButton(previewActions, "Copy visible selected", "Copy");
        System.Windows.Automation.AutomationProperties.SetName(clearPreviewFilter, "Clear selected resource preview filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(clearPreviewFilter, "Clear only the selected-resource preview filter and return focus to the preview search. Selected resources, grouping and live views do not change.");
        clearPreviewFilter.ToolTip = "Clear the selected-resource preview filter only.";
        System.Windows.Automation.AutomationProperties.SetName(copyVisibleSelected, "Copy visible selected resources preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyVisibleSelected, "Copy only the selected resource names and current groups currently visible under the preview filter. No grouping or live view changes.");
        copyVisibleSelected.ToolTip = "Copy selected resources visible under the preview filter.";
        var selectedRows = new List<TextBlock>();
        foreach (var item in selected)
        {
            var row = new TextBlock { Text = item.Name + " · " + (string.IsNullOrWhiteSpace(item.Group) ? "Ungrouped" : item.Group), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) };
            selectedRows.Add(row);
            names.Children.Add(row);
        }
        void UpdateSelectedFilter()
        {
            int shown = 0;
            foreach (var line in selectedRows)
            {
                bool visible = FocusCompanion.ResourceSearchMatches(line.Text, selectedSearch.Text);
                line.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                if (visible) shown++;
            }
            detail.Header = selectedSearch.Text.Length > 0 ? $"Selected resources ({shown} of {selected.Length} shown)" : $"Selected resources ({selected.Length})";
            selectedCount.Text = selectedRows.Count == 0 ? "No selected resources to list." :
                shown == selectedRows.Count ? $"{selectedRows.Count} selected resource(s)." : $"{shown} of {selectedRows.Count} selected resource(s) shown.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(selectedSearch,
                selectedRows.Count == 0 ? "No selected resources are available." : $"{shown} of {selectedRows.Count} selected resource(s) visible in preview.");
            WorkspacePicker.SetActionState(clearPreviewFilter, selectedSearch.Text.Length > 0,
                "Clear the selected-resource preview filter only and return focus to preview search.",
                "The selected-resource preview filter is already empty.");
            WorkspacePicker.SetActionState(copyVisibleSelected, shown > 0,
                "Copy only the selected resource names and current groups visible under the preview filter.",
                selectedRows.Count == 0 ? "No selected resources are available to copy." : "No selected resources are visible under the preview filter.");
        }
        selectedSearch.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Escape || selectedSearch.Text.Length == 0) return;
            selectedSearch.Clear();
            args.Handled = true;
        };
        selectedSearch.TextChanged += (_, _) => UpdateSelectedFilter();
        UpdateSelectedFilter();
        detail.Content = new ScrollViewer { Content = names, MaxHeight = 120, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        heading.Children.Add(detail);
        var list = new ListBox();
        WorkspacePicker.Describe(list, nameof(Choice.Name), nameof(Choice.Detail));
        System.Windows.Automation.AutomationProperties.SetName(list, "Existing resource groups");
        var search = WorkspacePicker.Search(heading, "Find existing groups", list);
        var count = new TextBlock { TextWrapping = TextWrapping.Wrap,
            ToolTip = "Shows how many existing groups match the current filters. Down/Enter selects a group; grouping changes only after explicit confirmation." };
        System.Windows.Automation.AutomationProperties.SetName(count, "Existing resource groups shown count");
        System.Windows.Automation.AutomationProperties.SetHelpText(count, "Reports matching and total existing groups plus keyboard selection guidance. Filtering this list never changes membership, toolbar order or open views.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(count, System.Windows.Automation.AutomationLiveSetting.Polite);
        heading.Children.Add(count);
        var sort = new ComboBox { ItemsSource = new[] { "Name A–Z", "Most resources", "Most selected resources", "Fewest resources", "Fewest moves", "Name Z–A", "Most open resources" }, SelectedIndex = 0, Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Sort the visible group list. Membership and saved toolbar order do not change." };
        System.Windows.Automation.AutomationProperties.SetName(sort, "Sort resource groups");
        System.Windows.Automation.AutomationProperties.SetHelpText(sort, "Chooses the visible order of matching groups. Sorting changes only this picker view and never opens, closes or reorders live resources.");
        heading.Children.Add(new Label { Content = "Sort groups", Target = sort });
        heading.Children.Add(sort);
        var options = new WrapPanel();
        var scope = new ComboBox { ItemsSource = new[] { "All groups", "Contains selected", "Contains none selected", "Has open resources", "Has pinned resources", "Has hidden resources", "Single resource" }, SelectedIndex = 0,
            ToolTip = "Limit groups by membership, open state, pin state, hidden state or size." };
        System.Windows.Automation.AutomationProperties.SetName(scope, "Show resource groups");
        System.Windows.Automation.AutomationProperties.SetHelpText(scope, "Filters the group list without changing any resource. Choose All groups to clear this scope filter.");
        options.Children.Add(new Label { Content = "Show", Target = scope });
        options.Children.Add(scope);
        var members = new CheckBox { Content = "Search resource names too", Margin = new Thickness(6),
            ToolTip = "Also match resource names inside matching groups. This never searches file contents or opens resources." };
        var exactSearch = new CheckBox { Content = "Exact case and spelling", Margin = new Thickness(6),
            ToolTip = "Require the search text to match exact case and spelling for group names or included resource names." };
        System.Windows.Automation.AutomationProperties.SetHelpText(members, "When checked, group search also matches member resource names in this picker view.");
        System.Windows.Automation.AutomationProperties.SetHelpText(exactSearch, "When checked, search comparison is case-sensitive and exact; whitespace tokens are not ignored.");
        options.Children.Add(members);
        options.Children.Add(exactSearch);
        heading.Children.Add(options);
        var shortcutsHelp = new Expander
        {
            Header = "Resource grouping shortcuts and preview rules",
            Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Read-only reference for grouping shortcuts and preview boundaries. Opening it changes nothing."
        };
        System.Windows.Automation.AutomationProperties.SetName(shortcutsHelp, "Resource grouping shortcuts and preview rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutsHelp,
            "Explains Ctrl+F group search, Ctrl+N new-group name, Alt+P preview filter, Alt+R reset filters, Alt+L locate current group, and Escape, arrow and Enter behavior. Preview and copy actions never change live resources.");
        shortcutsHelp.Content = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
            Text = "Shortcuts: Ctrl+F focuses the group search; Ctrl+N focuses the new-group name; Alt+P focuses the selected-resource preview filter; Alt+R resets all view filters; Alt+L locates the shared current group; Escape clears the focused search or preview filter, or cancels when no filter is active; arrow keys move through matching groups; Enter assigns to the selected group.\n\nPreview rules: search, scope, sort, checkboxes, preview actions and copy actions only change this window. Group membership changes only after Assign to selected group, Create & assign or Remove grouping. Cancel, Close or Escape changes nothing in the workspace."
        };
        heading.Children.Add(shortcutsHelp);
        var browseActions = new WrapPanel();
        heading.Children.Add(browseActions);
        var resetFilters = WorkspacePicker.Action(browseActions, "Reset filters", "Refresh", () => { search.Clear(); sort.SelectedIndex = scope.SelectedIndex = 0; members.IsChecked = exactSearch.IsChecked = false; search.Focus(); });
        var clearQuery = WorkspacePicker.Action(browseActions, "Clear search", "Close", () => { search.Clear(); search.Focus(); });
        var copyFilterSummary = WorkspacePicker.ActionButton(browseActions, "Copy filter summary", "Copy");
        System.Windows.Automation.AutomationProperties.SetName(copyFilterSummary, "Copy resource group filter summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyFilterSummary, "Copy the active group search, scope, sort, option flags and visible counts without changing filters, membership or live views.");
        copyFilterSummary.ToolTip = "Copy the active group filter summary and visible counts.";
        var locateCurrent = WorkspacePicker.Action(browseActions, "Locate current group", "Search", () => { if (identities.Length == 1) { scope.SelectedIndex = 0; search.Clear(); list.SelectedItem = list.Items.Cast<Choice>().FirstOrDefault(choice => choice.Name == identities[0]); if (list.SelectedItem is not null) { list.ScrollIntoView(list.SelectedItem); list.Focus(); count.Text = $"Located current group “{identities[0]}” · {list.Items.Count} group(s) shown."; } else count.Text = "Current group is not visible under the active filters. Reset filters to locate it."; } });
        WorkspacePicker.SetActionState(locateCurrent, identities.Length == 1 && !string.IsNullOrWhiteSpace(identities[0]),
            "Clear group filters and locate the shared current group.",
            identities.Length == 0 ? "No selected resources are available." :
            identities.Length > 1 ? "Selected resources belong to mixed groups; locate requires one shared group." :
            "Selected resources are ungrouped; there is no named current group to locate.");
        var headerScroll = new ScrollViewer { Content = heading, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        root.Children.Add(WorkspaceDialog.Band(headerScroll, Dock.Top));
        var footer = new StackPanel();
        var assign = new Button { Content = "Assign to selected group", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 6, 4), HorizontalAlignment = HorizontalAlignment.Left };
        WorkspaceIcons.SetGlyph(assign, "Check");
        footer.Children.Add(assign);
        var impact = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "Read-only preview of how many selected resources would move to the chosen group. No resource changes group until Assign to selected group or Create & assign is activated." };
        System.Windows.Automation.AutomationProperties.SetName(impact, "Resource group move impact preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(impact, "Summarizes the selected destination group's resulting size and number of resources that would change group. This is a preview only; assignment requires explicit confirmation.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(impact, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(impact);
        var previewText = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var preview = new Expander { Header = "Preview membership and moves", Content = previewText, ToolTip = "Preview open, pinned, hidden and moving resources for the selected destination." };
        System.Windows.Automation.AutomationProperties.SetHelpText(preview, "Expands a read-only membership and move preview for the selected group. No resource moves until you confirm assignment.");
        footer.Children.Add(preview);
        var newName = new TextBox { Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "Optional new group name. Enter selects an existing exact match, creates a distinct new group when allowed, or finds a similar name. Blank text never removes grouping." };
        footer.Children.Add(new Label { Content = "Or create a new group", Target = newName, Padding = new Thickness(0, 4, 0, 4) });
        System.Windows.Automation.AutomationProperties.SetName(newName, "New group name");
        System.Windows.Automation.AutomationProperties.SetHelpText(newName, "Type a new group name. Exact existing names select that group; similar names stay distinct unless you choose one. Creating a group requires explicit Create & assign, and blank text never removes grouping.");
        footer.Children.Add(newName);
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "Explains whether the draft name is blank, matches an existing group, is similar to one, or will create a distinct group. Nothing changes until explicit confirmation." };
        System.Windows.Automation.AutomationProperties.SetName(hint, "New group name validation hint");
        System.Windows.Automation.AutomationProperties.SetHelpText(hint, "Explains draft name validation and similar-group guidance. It never assigns resources or removes grouping by itself.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(hint, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(hint);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap,
            ToolTip = "Reports copy and selection feedback. Copying names or choosing a group changes no live resource until assignment is confirmed." };
        System.Windows.Automation.AutomationProperties.SetName(feedback, "Resource grouping action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(feedback, "Announces copy, locate, draft and selection outcomes. Messages are informational; grouping changes only after Assign to selected group, Create & assign or Remove grouping is activated.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(feedback);
        var groupActions = new WrapPanel();
        footer.Children.Add(groupActions);
        var copyGroup = WorkspacePicker.Action(groupActions, "Copy selected group", "Copy", () => { if (list.SelectedItem is Choice choice) WorkspacePicker.CopyText(choice.Name, message => feedback.Text = message, "selected group name"); });
        var copySelected = WorkspacePicker.Action(groupActions, "Copy selected resources", "Copy", () => WorkspacePicker.CopyText(string.Join(Environment.NewLine, selected.Select(item => item.Name)), message => feedback.Text = message, "selected resource names"));
        var useGroupName = WorkspacePicker.Action(groupActions, "Use group name as draft", "Edit", () => { if (list.SelectedItem is Choice choice) { newName.Text = choice.Name; newName.Focus(); newName.SelectAll(); feedback.Text = "Copied selected group name into the new-group draft."; } });
        var clearDraft = WorkspacePicker.Action(groupActions, "Clear draft", "Close", () => { newName.Clear(); newName.Focus(); feedback.Text = "New-group draft cleared; selected resources are unchanged."; });
        var copyDestinationDetails = WorkspacePicker.Action(groupActions, "Copy destination details", "Copy", () =>
        {
            if (list.SelectedItem is not Choice destination) { feedback.Text = "Choose a destination group first."; return; }
            string details = $"Destination group: {destination.Name}\nExisting resources: {destination.Count:N0}\nAlready selected: {destination.SelectedCount:N0}\n{impact.Text}\n\n{previewText.Text}";
            WorkspacePicker.CopyText(details, message => feedback.Text = message, "destination group details");
        });
        System.Windows.Automation.AutomationProperties.SetName(copyDestinationDetails, "Copy destination group membership and move details");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyDestinationDetails, "Copy the selected destination group's membership counts, move impact, open, pinned and hidden counts, and already-here and moving resource lists. No grouping changes until confirmation.");
        copyDestinationDetails.ToolTip = "Copy the selected destination group's details and move preview.";
        clearPreviewFilter.Click += (_, _) => { selectedSearch.Clear(); selectedSearch.Focus(); feedback.Text = "Preview filter cleared; selected resources, grouping and live views are unchanged."; };
        copyVisibleSelected.Click += (_, _) =>
        {
            var visibleRows = selectedRows.Where(row => row.Visibility == Visibility.Visible).Select(row => row.Text).ToArray();
            if (visibleRows.Length == 0) { feedback.Text = "No selected resources are visible under the preview filter."; return; }
            WorkspacePicker.CopyText(string.Join(Environment.NewLine, visibleRows), message => feedback.Text = message, "visible selected resources");
        };
        var actions = WorkspaceDialog.Actions();
        var create = new Button { Content = "Create & assign", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 6, 4) };
        WorkspaceIcons.SetGlyph(create, "Add");
        actions.Children.Add(create);
        var remove = new Button { Content = "Remove grouping", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 6, 4) };
        WorkspaceIcons.SetGlyph(remove, "Minus");
        actions.Children.Add(remove);
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        actions.Children.Add(cancel);
        var lowerScroll = new ScrollViewer { Content = footer, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var bottom = new StackPanel();
        bottom.Children.Add(lowerScroll);
        bottom.Children.Add(actions);
        SizeChanged += (_, _) =>
        {
            headerScroll.MaxHeight = Math.Max(80, ActualHeight * .34);
            lowerScroll.MaxHeight = Math.Max(65, ActualHeight * .29);
        };
        root.Children.Add(WorkspaceDialog.Band(bottom, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        Content = root;
        WorkspacePicker.EnableActionArrows(root);

        var choices = FocusDashboardTools.ResourceGroups(all.Select(item => item.Group))
            .Select(group => new Choice(group.Name, group.Count, selected.Count(item => item.Group == group.Name))).ToArray();
        var byGroup = all.ToLookup(item => item.Group, StringComparer.Ordinal);
        var counts = choices.ToDictionary(choice => choice.Name, choice => byGroup[choice.Name].Count(item => item.IsOpen), StringComparer.Ordinal);
        copyFilterSummary.Click += (_, _) =>
        {
            string query = string.IsNullOrWhiteSpace(search.Text) ? "(empty)" : search.Text;
            string scopeLabel = scope.SelectedItem as string ?? "All groups";
            string sortLabel = sort.SelectedItem as string ?? "Name A–Z";
            string summary = $"Group search: {query}\nScope: {scopeLabel}\nSort: {sortLabel}\nSearch resource names too: {(members.IsChecked == true ? "yes" : "no")}\nExact case and spelling: {(exactSearch.IsChecked == true ? "yes" : "no")}\nGroups shown: {list.Items.Count:N0} of {choices.Length:N0}\nSelected resources: {selected.Length:N0}";
            WorkspacePicker.CopyText(summary, message => feedback.Text = message, "group filter summary");
        };
        void Accept(string group)
        {
            Result = group;
            DialogResult = true;
        }
        void UpdateChoice()
        {
            bool hasDestination = list.SelectedItem is Choice;
            WorkspacePicker.SetActionState(assign, list.SelectedItem is Choice targetChoice && targetChoice.SelectedCount < selected.Length,
                "Assign the selected resources to this existing group.",
                !hasDestination ? "Select an existing destination group first." : "All selected resources already belong to this group.");
            WorkspacePicker.SetActionState(copyGroup, hasDestination, "Copy the selected group name.", "Select an existing group first.");
            WorkspacePicker.SetActionState(useGroupName, hasDestination, "Put the selected group name into the new-group draft.", "Select an existing group first.");
            WorkspacePicker.SetActionState(copyDestinationDetails, hasDestination, "Copy the selected destination group's membership counts, move preview and resource lists.", "Select an existing group first.");
            preview.IsEnabled = hasDestination;
            string previewHelp = hasDestination ? "Preview open, pinned, hidden and moving resources for the selected destination." : "Select an existing group first to preview membership and moves.";
            preview.ToolTip = previewHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(preview, previewHelp);
            if (list.SelectedItem is Choice destination)
            {
                var existing = byGroup[destination.Name];
                var moving = selected.Where(item => item.Group != destination.Name).ToArray();
                previewText.Text = $"Open {counts[destination.Name]} · pinned {existing.Count(item => item.IsPinned)} · hidden {existing.Count(item => item.IsHidden)}" +
                    "\nAlready here\n" + string.Join("\n", existing.Select(item => item.Name + " · " + item.Kind)) +
                    "\nMoving here\n" + (moving.Length == 0 ? "None" : string.Join("\n", moving.Select(item => item.Name + " ← " +
                    (string.IsNullOrWhiteSpace(item.Group) ? "Ungrouped" : item.Group))));
            }
            else previewText.Text = "";
            impact.Text = list.SelectedItem is Choice target ? $"{selected.Length - target.SelectedCount:N0} resources will change group · {target.Count + selected.Length - target.SelectedCount:N0} in this group afterward." : "Select an existing group to preview the change.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(list, list.SelectedItem is Choice selectedChoice
                ? $"{list.Items.Count:N0} of {choices.Length:N0} groups shown; selected {selectedChoice.Name}."
                : $"{list.Items.Count:N0} of {choices.Length:N0} groups shown; no group selected.");
        }
        Choice[] displayed = Array.Empty<Choice>();
        Button? copyVisible = null;
        void Filter(bool first = false)
        {
            string? previous = (list.SelectedItem as Choice)?.Name;
            if (first && identities.Length == 1) previous = identities[0];
            bool Matches(string text) => exactSearch.IsChecked == true && search.Text.Length > 0
                ? string.Equals(text, search.Text, StringComparison.Ordinal)
                : FocusCompanion.ResourceSearchMatches(text, search.Text);
            var matches = choices.Where(item => (scope.SelectedIndex switch
            {
                1 => item.SelectedCount > 0,
                2 => item.SelectedCount == 0,
                3 => counts[item.Name] > 0,
                4 => byGroup[item.Name].Any(entry => entry.IsPinned),
                5 => byGroup[item.Name].Any(entry => entry.IsHidden),
                6 => item.Count == 1,
                _ => true
            }) && (Matches(item.Name) || members.IsChecked == true && byGroup[item.Name].Any(entry => Matches(entry.Name))));
            var visible = (sort.SelectedIndex switch
            {
                1 => matches.OrderByDescending(item => item.Count),
                2 => matches.OrderByDescending(item => item.SelectedCount),
                3 => matches.OrderBy(item => item.Count),
                4 => matches.OrderBy(item => selected.Length - item.SelectedCount).ThenBy(item => item.Count),
                5 => matches.OrderByDescending(item => item.Name, StringComparer.OrdinalIgnoreCase),
                6 => matches.OrderByDescending(item => counts[item.Name]),
                _ => matches
            }).ToArray();
            if (first || !displayed.SequenceEqual(visible))
            {
                displayed = visible;
                list.ItemsSource = visible;
                list.SelectedItem = visible.FirstOrDefault(item => item.Name == previous);
            }
            WorkspacePicker.SetActionState(clearQuery, search.Text.Length > 0,
                "Clear the group search text (Escape) and keep the current scope and sort.",
                "No group search text is entered.");
            WorkspacePicker.SetActionState(resetFilters,
                search.Text.Length > 0 || sort.SelectedIndex != 0 || scope.SelectedIndex != 0 || members.IsChecked == true || exactSearch.IsChecked == true,
                "Reset search, scope, sort and option filters without changing group membership.",
                "All groups already match the default unfiltered view.");
            WorkspacePicker.SetActionState(remove, selected.Any(item => !string.IsNullOrWhiteSpace(item.Group)),
                "Remove grouping from the selected resources; names and open views stay unchanged.",
                "Selected resources are already ungrouped.");
            WorkspacePicker.SetActionState(copySelected, selected.Length > 0, "Copy selected resource names.", "No selected resources to copy.");
            if (copyVisible is not null)
                WorkspacePicker.SetActionState(copyVisible, visible.Length > 0, "Copy visible group names and counts.", "No matching groups to copy.");
            count.Text = choices.Length == 0 ? "No groups yet. Create one below." :
                visible.Length == 0 ? "No matching groups. Reset filters to see all groups." : $"{visible.Length} of {choices.Length} groups · Down/Enter to select, Enter to assign";
            System.Windows.Automation.AutomationProperties.SetItemStatus(list, list.SelectedItem is Choice selectedChoice
                ? $"{visible.Length:N0} of {choices.Length:N0} groups shown; selected {selectedChoice.Name}."
                : $"{visible.Length:N0} of {choices.Length:N0} groups shown; no group selected.");
            UpdateChoice();
        }
        void SelectExistingGroup(string name, string feedbackPrefix)
        {
            search.Clear();
            scope.SelectedIndex = 0;
            members.IsChecked = exactSearch.IsChecked = false;
            Filter();
            Choice? match = displayed.FirstOrDefault(item => item.Name == name);
            if (match is null)
            {
                feedback.Text = $"Group “{name}” is not available in the current list.";
                return;
            }
            list.SelectedItem = match;
            list.ScrollIntoView(match);
            list.Focus();
            feedback.Text = feedbackPrefix + $"“{match.Name}”.";
        }
        var locateDraft = WorkspacePicker.Action(groupActions, "Find similar group", "Search", () =>
        {
            string name = newName.Text.Trim();
            string? match = choices.FirstOrDefault(item => item.Name == name)?.Name ??
                FocusDashboardTools.SimilarGroup(choices.Select(item => item.Name), name);
            if (name.Length == 0) { feedback.Text = "Enter a group name first."; newName.Focus(); return; }
            if (match is null)
            {
                feedback.Text = $"No existing group has a similar name to “{name}”.";
                newName.Focus();
                newName.SelectAll();
                return;
            }
            SelectExistingGroup(match, "Selected similar group ");
        });
        copyVisible = WorkspacePicker.Action(browseActions, "Copy visible groups", "Copy", () =>
        {
            if (displayed.Length > 0) WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed.Select(item => item.Name + " · " + item.Count)), message => feedback.Text = message, "visible resource groups");
            else feedback.Text = "No matching groups to copy.";
        });
        WorkspacePicker.Action(groupActions, "Copy moves", "Copy", () =>
        {
            if (list.SelectedItem is not Choice destination) { feedback.Text = "Choose a destination first."; return; }
            var moves = selected.Where(item => item.Group != destination.Name).ToArray();
            if (moves.Length == 0) { feedback.Text = "All selected resources already belong here."; return; }
            WorkspacePicker.CopyText(string.Join(Environment.NewLine, moves.Select(item => item.Name + " → " + destination.Name)), message => feedback.Text = message, "resource moves");
        });
        WorkspacePicker.Action(groupActions, "Use search as draft", "Edit", () =>
        {
            if (string.IsNullOrWhiteSpace(search.Text)) { search.Focus(); return; }
            newName.Text = search.Text.Trim();
            newName.Focus();
            newName.SelectAll();
        });
        void ValidateName()
        {
            string name = newName.Text.Trim();
            string? similar = FocusDashboardTools.SimilarGroup(choices.Select(item => item.Name), name);
            bool exact = choices.Any(item => item.Name == name);
            WorkspacePicker.SetActionState(locateDraft, similar is not null,
                "Select the existing group with the same or a similar name.",
                name.Length == 0 ? "Enter a new group name to find a similar existing group." : "No existing group has a similar name.");
            WorkspacePicker.SetActionState(create, name.Length > 0 && !exact,
                $"Create “{name}” for {selected.Length} resource(s) and assign them.",
                name.Length == 0 ? "Enter a new group name first." : "This group already exists; press Enter to select it.");
            WorkspacePicker.SetActionState(clearDraft, newName.Text.Length > 0,
                "Clear the new-group draft without changing existing groups.",
                "The new-group draft is already empty.");
            hint.Text = name.Length == 0 ? "Blank text never removes grouping." : exact ? "This group already exists; press Enter to select it or choose it above." :
                similar is not null ? $"Similar group: {similar}. A new group will remain distinct." : $"Create “{name}” for {selected.Length} resource(s).";
            System.Windows.Automation.AutomationProperties.SetItemStatus(newName,
                name.Length == 0 ? "Blank draft; enter a name to create a group." : exact ? $"Existing group name: {name}." :
                similar is not null ? $"New group name: {name}; similar existing group: {similar}." : $"New group name: {name}.");
        }
        assign.Click += (_, _) => { if (assign.IsEnabled && list.SelectedItem is Choice choice) Accept(choice.Name); };
        create.Click += (_, _) => { if (create.IsEnabled) Accept(newName.Text.Trim()); };
        remove.Click += (_, _) => Accept("");
        cancel.Click += (_, _) => DialogResult = false;
        search.TextChanged += (_, _) => Filter();
        scope.SelectionChanged += (_, _) => Filter();
        foreach (var option in new[] { members, exactSearch })
        {
            option.Checked += (_, _) => Filter();
            option.Unchecked += (_, _) => Filter();
        }
        PreviewKeyDown += (_, args) =>
        {
            Key pressed = args.Key == Key.System ? args.SystemKey : args.Key;
            if (Keyboard.Modifiers == ModifierKeys.Alt && pressed == Key.P)
            {
                selectedSearch.Focus();
                selectedSearch.SelectAll();
                args.Handled = true;
                return;
            }
            if (Keyboard.Modifiers == ModifierKeys.Alt && pressed == Key.R)
            {
                args.Handled = true;
                if (resetFilters.IsEnabled) resetFilters.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, resetFilters));
                else feedback.Text = "All view filters already use the default unfiltered view.";
                return;
            }
            if (Keyboard.Modifiers == ModifierKeys.Alt && pressed == Key.L)
            {
                args.Handled = true;
                if (locateCurrent.IsEnabled) locateCurrent.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, locateCurrent));
                else feedback.Text = identities.Length == 0 ? "No selected resources are available." :
                    identities.Length > 1 ? "Selected resources belong to mixed groups; locate requires one shared group." :
                    "Selected resources are ungrouped; there is no named current group to locate.";
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (args.Key == Key.F) { search.Focus(); search.SelectAll(); args.Handled = true; }
            if (args.Key == Key.N) { newName.Focus(); newName.SelectAll(); args.Handled = true; }
        };
        sort.SelectionChanged += (_, _) => Filter();
        newName.TextChanged += (_, _) => ValidateName();
        list.SelectionChanged += (_, _) => { feedback.Text = ""; UpdateChoice(); };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape && search.Text.Length > 0) { search.Clear(); search.Focus(); args.Handled = true; return; }
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && assign.IsEnabled && list.SelectedItem is Choice choice)
            {
                args.Handled = true;
                Accept(choice.Name);
            }
        };
        list.MouseDoubleClick += (_, args) =>
        {
            if (assign.IsEnabled && list.SelectedItem is Choice choice && args.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(list, source) is ListBoxItem)
                Accept(choice.Name);
        };
        newName.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && !create.IsEnabled)
            {
                string typed = newName.Text.Trim();
                Choice? exact = choices.FirstOrDefault(item => item.Name == typed);
                if (exact is not null)
                {
                    args.Handled = true;
                    SelectExistingGroup(exact.Name, "Selected existing group ");
                    return;
                }
            }
            if (args.Key == Key.Enter && !create.IsEnabled && locateDraft.IsEnabled)
            {
                args.Handled = true;
                locateDraft.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, locateDraft));
                return;
            }
            if (args.Key == Key.Enter && create.IsEnabled)
            {
                args.Handled = true;
                Accept(newName.Text.Trim());
            }
        };
        WorkspacePicker.RowMenu(list, menu => { WorkspacePicker.MenuButton(menu, assign); WorkspacePicker.MenuButton(menu, copyGroup); WorkspacePicker.MenuButton(menu, useGroupName); });
        Filter(first: true);
        ValidateName();
        Loaded += (_, _) => { if (choices.Length == 0) newName.Focus(); else search.Focus(); };
    }
}
