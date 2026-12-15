using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>Browses discovery shortcuts; a catalogue entry is not proof that an executable is installed or compatible.</summary>
internal sealed class ApplicationCatalogWindow : Window
{
    internal ApplicationPreset? Result { get; private set; }

    internal ApplicationCatalogWindow()
    {
        Title = "Application catalogue"; Width = 760; Height = 600; MinWidth = 340; MinHeight = 320;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var list = new ListBox();
        System.Windows.Automation.AutomationProperties.SetName(list, "Application catalogue results");
        WorkspacePicker.Describe(list, "Name", "Description");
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
        header.Children.Add(count);
        var footer = new StackPanel();
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap };
        footer.Children.Add(detail);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        var accept = WorkspacePicker.Action(actions, "Find selected executable…", "Search", () =>
        {
            if (list.SelectedItem is ApplicationPreset preset) { Result = preset; DialogResult = true; }
        });
        var copyFilename = WorkspacePicker.Action(actions, "Copy filename", "Copy", () =>
        {
            if (list.SelectedItem is not ApplicationPreset preset) return;
            try { Clipboard.SetText(preset.Executable); detail.Text = "Copied filename: " + preset.Executable; }
            catch (Exception exception) { detail.Text = "Could not copy filename: " + exception.Message; }
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => DialogResult = false).IsCancel = true;
        void Selection()
        {
            accept.IsEnabled = copyFilename.IsEnabled = list.SelectedItem is ApplicationPreset;
            detail.Text = list.SelectedItem is ApplicationPreset preset ? "Selected: " + preset.Name + " · " + preset.Executable :
                "Select an application to search for its installation.";
        }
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
            list.ItemsSource = matches;
            list.SelectedItem = previous is not null && matches.Contains(previous) ? previous : null;
            count.Text = matches.Length == 0 ? "No matches. Change the category or clear the search." : $"{matches.Length} of {ApplicationCatalog.All.Count} catalogue entries";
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
            if (args.Key != System.Windows.Input.Key.Enter || !accept.IsEnabled) return;
            accept.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, accept));
            args.Handled = true;
        };
        list.SelectionChanged += (_, _) => Selection();
        search.TextChanged += (_, _) => Refresh();
        category.SelectionChanged += (_, _) => Refresh();
        sort.SelectionChanged += (_, _) => Refresh();
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        Content = root;
        Refresh();
        Loaded += (_, _) => search.Focus();
    }
}
