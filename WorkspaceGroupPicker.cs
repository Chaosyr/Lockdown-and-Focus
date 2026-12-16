using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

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
        var detail = new Expander { Header = $"Selected resources ({selected.Length})", Margin = new Thickness(0, 6, 0, 4) };
        var names = new StackPanel();
        foreach (var item in selected)
            names.Children.Add(new TextBlock { Text = item.Name + " · " + (string.IsNullOrWhiteSpace(item.Group) ? "Ungrouped" : item.Group), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) });
        detail.Content = new ScrollViewer { Content = names, MaxHeight = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        heading.Children.Add(detail);
        var list = new ListBox();
        WorkspacePicker.Describe(list, nameof(Choice.Name), nameof(Choice.Detail));
        System.Windows.Automation.AutomationProperties.SetName(list, "Existing resource groups");
        var search = WorkspacePicker.Search(heading, "Find existing groups", list);
        var count = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(count, System.Windows.Automation.AutomationLiveSetting.Polite);
        heading.Children.Add(count);
        var sort = new ComboBox { ItemsSource = new[] { "Name A–Z", "Most resources", "Most selected resources" }, SelectedIndex = 0, Margin = new Thickness(0, 4, 0, 4) };
        heading.Children.Add(new Label { Content = "Sort groups", Target = sort });
        heading.Children.Add(sort);
        var browseActions = new WrapPanel();
        heading.Children.Add(browseActions);
        var resetFilters = WorkspacePicker.Action(browseActions, "Reset filters", "Refresh", () => { search.Clear(); sort.SelectedIndex = 0; search.Focus(); });
        var clearQuery = WorkspacePicker.Action(browseActions, "Clear search", "Close", () => { search.Clear(); search.Focus(); });
        var locateCurrent = WorkspacePicker.Action(browseActions, "Locate current group", "Search", () => { if (identities.Length == 1) { search.Clear(); list.SelectedItem = list.Items.Cast<Choice>().FirstOrDefault(choice => choice.Name == identities[0]); if (list.SelectedItem is not null) { list.ScrollIntoView(list.SelectedItem); list.Focus(); } } });
        locateCurrent.IsEnabled = identities.Length == 1 && !string.IsNullOrWhiteSpace(identities[0]);
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));
        var footer = new StackPanel();
        var assign = new Button { Content = "Assign to selected group", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 6, 4), HorizontalAlignment = HorizontalAlignment.Left };
        WorkspaceIcons.SetGlyph(assign, "Check");
        footer.Children.Add(assign);
        var impact = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(impact, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(impact);
        var newName = new TextBox { Margin = new Thickness(0, 0, 0, 4) };
        footer.Children.Add(new Label { Content = "Or create a new group", Target = newName, Padding = new Thickness(0, 4, 0, 4) });
        System.Windows.Automation.AutomationProperties.SetName(newName, "New group name");
        footer.Children.Add(newName);
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(hint, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(hint);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(feedback);
        var groupActions = new WrapPanel();
        footer.Children.Add(groupActions);
        var copyGroup = WorkspacePicker.Action(groupActions, "Copy selected group", "Copy", () => { if (list.SelectedItem is Choice choice) WorkspacePicker.CopyText(choice.Name, message => feedback.Text = message); });
        WorkspacePicker.Action(groupActions, "Copy selected resources", "Copy", () => WorkspacePicker.CopyText(string.Join(Environment.NewLine, selected.Select(item => item.Name)), message => feedback.Text = message));
        var useGroupName = WorkspacePicker.Action(groupActions, "Use group name as draft", "Edit", () => { if (list.SelectedItem is Choice choice) { newName.Text = choice.Name; newName.Focus(); newName.SelectAll(); } });
        var clearDraft = WorkspacePicker.Action(groupActions, "Clear draft", "Close", () => { newName.Clear(); newName.Focus(); });
        var actions = WorkspaceDialog.Actions();
        var create = new Button { Content = "Create & assign", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 6, 4) };
        WorkspaceIcons.SetGlyph(create, "Add");
        actions.Children.Add(create);
        var remove = new Button { Content = "Remove grouping", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 6, 4),
            IsEnabled = selected.Any(item => !string.IsNullOrWhiteSpace(item.Group)) };
        WorkspaceIcons.SetGlyph(remove, "Minus");
        actions.Children.Add(remove);
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        actions.Children.Add(cancel);
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        Content = root;
        WorkspacePicker.EnableActionArrows(root);

        var choices = FocusDashboardTools.ResourceGroups(all.Select(item => item.Group))
            .Select(group => new Choice(group.Name, group.Count, selected.Count(item => item.Group == group.Name))).ToArray();
        void Accept(string group)
        {
            Result = group;
            DialogResult = true;
        }
        void UpdateChoice()
        {
            assign.IsEnabled = list.SelectedItem is Choice choice && choice.SelectedCount < selected.Length;
            copyGroup.IsEnabled = useGroupName.IsEnabled = list.SelectedItem is Choice;
            impact.Text = list.SelectedItem is Choice target ? $"{selected.Length - target.SelectedCount:N0} resources will change group · {target.Count + selected.Length - target.SelectedCount:N0} in this group afterward." : "Select an existing group to preview the change.";
        }
        Choice[] displayed = Array.Empty<Choice>();
        void Filter(bool first = false)
        {
            string? previous = (list.SelectedItem as Choice)?.Name;
            if (first && identities.Length == 1) previous = identities[0];
            var matches = choices.Where(item => FocusCompanion.ResourceSearchMatches(item.Name, search.Text));
            var visible = (sort.SelectedIndex switch { 1 => matches.OrderByDescending(item => item.Count), 2 => matches.OrderByDescending(item => item.SelectedCount), _ => matches }).ToArray();
            if (first || !displayed.SequenceEqual(visible))
            {
                displayed = visible;
                list.ItemsSource = visible;
                list.SelectedItem = visible.FirstOrDefault(item => item.Name == previous);
            }
            clearQuery.IsEnabled = search.Text.Length > 0;
            resetFilters.IsEnabled = search.Text.Length > 0 || sort.SelectedIndex != 0;
            count.Text = choices.Length == 0 ? "No groups yet. Create one below." :
                visible.Length == 0 ? "No matching groups." : $"{visible.Length} of {choices.Length} groups · Down/Enter to select, Enter to assign";
            UpdateChoice();
        }
        void ValidateName()
        {
            string name = newName.Text.Trim();
            string? similar = FocusDashboardTools.SimilarGroup(choices.Select(item => item.Name), name);
            bool exact = choices.Any(item => item.Name == name);
            create.IsEnabled = name.Length > 0 && !exact;
            clearDraft.IsEnabled = newName.Text.Length > 0;
            hint.Text = name.Length == 0 ? "Blank text never removes grouping." : exact ? "This group already exists; select it above." :
                similar is not null ? $"Similar group: {similar}. A new group will remain distinct." : $"Create “{name}” for {selected.Length} resource(s).";
        }
        assign.Click += (_, _) => { if (assign.IsEnabled && list.SelectedItem is Choice choice) Accept(choice.Name); };
        create.Click += (_, _) => { if (create.IsEnabled) Accept(newName.Text.Trim()); };
        remove.Click += (_, _) => Accept("");
        cancel.Click += (_, _) => DialogResult = false;
        search.TextChanged += (_, _) => Filter();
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
