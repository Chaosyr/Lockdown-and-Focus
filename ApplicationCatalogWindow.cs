using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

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
        var list = new ListBox();
        System.Windows.Automation.AutomationProperties.SetName(list, "Application catalogue results");
        WorkspacePicker.Describe(list, "Name", "Description", "Executable");
        var header = WorkspaceDialog.Heading(Title, "App", "Choose a work application to locate its exact executable. Catalogue entries do not launch applications or certify native hosting.");
        var search = WorkspacePicker.Search(header, "Search applications, categories or filenames", list);
        var category = new ComboBox { ItemsSource = new[] { "All categories" }.Concat(ApplicationCatalog.All.Select(item => item.Category).Distinct()).ToArray(),
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        header.Children.Add(new Label { Content = "Category", Target = category, Padding = new Thickness(0, 0, 0, 4) });
        header.Children.Add(category);
        var sort = new ComboBox { ItemsSource = new[] { "Best match", "Name A–Z", "Executable A–Z", "Catalogue order" },
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        header.Children.Add(new Label { Content = "Sort results", Target = sort, Padding = new Thickness(0, 0, 0, 4) });
        header.Children.Add(sort);
        bool updating = false;
        var resetFilters = new Button { Content = "Reset filters", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4), HorizontalAlignment = HorizontalAlignment.Left };
        WorkspaceIcons.SetGlyph(resetFilters, "Refresh");
        header.Children.Add(resetFilters);
        var count = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(count, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(count);
        var browseActions = new WrapPanel();
        header.Children.Add(browseActions);
        var clearQuery = WorkspacePicker.Action(browseActions, "Clear search", "Close", () => { search.Clear(); search.Focus(); });
        var first = WorkspacePicker.Action(browseActions, "First result", "Search", () => { if (list.Items.Count > 0) { list.SelectedIndex = 0; list.ScrollIntoView(list.SelectedItem); list.Focus(); } });
        var last = WorkspacePicker.Action(browseActions, "Last result", "Search", () => { if (list.Items.Count > 0) { list.SelectedIndex = list.Items.Count - 1; list.ScrollIntoView(list.SelectedItem); list.Focus(); } });
        var categoryCount = new TextBlock { TextWrapping = TextWrapping.Wrap };
        header.Children.Add(categoryCount);
        var footer = new StackPanel();
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap };
        footer.Children.Add(detail);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(feedback);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        var accept = WorkspacePicker.Action(actions, "Find selected executable…", "Search", () =>
        {
            if (list.SelectedItem is ApplicationPreset preset) { Result = preset; DialogResult = true; }
        });
        var copyFilename = WorkspacePicker.Action(actions, "Copy filename", "Copy", () =>
        {
            if (list.SelectedItem is not ApplicationPreset preset) return;
            WorkspacePicker.CopyText(preset.Executable, message => feedback.Text = message);
        });
        var copyDetails = WorkspacePicker.Action(actions, "Copy application details", "Copy", () =>
        {
            if (list.SelectedItem is ApplicationPreset preset)
                WorkspacePicker.CopyText(preset.Name + Environment.NewLine + preset.Category + Environment.NewLine + preset.Executable, message => feedback.Text = message);
        });
        var copyName = WorkspacePicker.Action(actions, "Copy application name", "Copy", () => { if (list.SelectedItem is ApplicationPreset preset) WorkspacePicker.CopyText(preset.Name, message => feedback.Text = message); });
        var copyDescription = WorkspacePicker.Action(actions, "Copy description", "Copy", () => { if (list.SelectedItem is ApplicationPreset preset) WorkspacePicker.CopyText(preset.Description, message => feedback.Text = message); });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => DialogResult = false).IsCancel = true;
        void Selection()
        {
            accept.IsEnabled = copyFilename.IsEnabled = copyDetails.IsEnabled = copyName.IsEnabled = copyDescription.IsEnabled = list.SelectedItem is ApplicationPreset;
            detail.Text = list.SelectedItem is ApplicationPreset preset ? "Selected: " + preset.Name + " · " + preset.Executable :
                "Select an application to search for its installation.";
        }
        ApplicationPreset[] displayed = Array.Empty<ApplicationPreset>();
        void Refresh()
        {
            if (updating) return;
            var previous = list.SelectedItem as ApplicationPreset;
            var candidates = ApplicationCatalog.Search(search.Text, category.SelectedIndex <= 0 ? null : category.SelectedItem as string);
            var matches = (sort.SelectedIndex switch
            {
                1 => candidates.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
                2 => candidates.OrderBy(item => item.Executable, StringComparer.OrdinalIgnoreCase),
                3 => candidates,
                _ => candidates.OrderBy(item => FocusDashboardTools.CommandRank(item.Name, item.Description, search.Text))
            }).ToArray();
            if (!displayed.SequenceEqual(matches))
            {
                displayed = matches;
                list.ItemsSource = matches;
                list.SelectedItem = previous is not null && matches.Contains(previous) ? previous : null;
            }
            resetFilters.IsEnabled = search.Text.Length > 0 || category.SelectedIndex != 0 || sort.SelectedIndex != 0;
            count.Text = matches.Length == 0 ? "No matches. Change the category or clear the search." : $"{matches.Length} of {ApplicationCatalog.All.Count} catalogue entries";
            clearQuery.IsEnabled = search.Text.Length > 0;
            first.IsEnabled = last.IsEnabled = matches.Length > 0;
            categoryCount.Text = category.SelectedIndex <= 0 ? $"{matches.Select(item => item.Category).Distinct().Count()} categories represented" : $"{ApplicationCatalog.All.Count(item => item.Category == category.SelectedItem as string)} entries in selected category before search";
            Selection();
        }
        resetFilters.Click += (_, _) =>
        {
            updating = true;
            try { category.SelectedIndex = 0; sort.SelectedIndex = 0; search.Clear(); }
            finally { updating = false; }
            Refresh();
            search.Focus();
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.Escape && search.Text.Length > 0) { search.Clear(); search.Focus(); args.Handled = true; return; }
            if (args.Key != System.Windows.Input.Key.Enter || !accept.IsEnabled) return;
            accept.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, accept));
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
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        WorkspacePicker.EnableActionArrows(root);
        Content = root;
        Refresh();
        Loaded += (_, _) => search.Focus();
    }
}
