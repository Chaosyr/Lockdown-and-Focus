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
        WorkspacePicker.Action(header, "Reset filters", "Refresh", () =>
        {
            category.SelectedIndex = 0;
            search.Clear();
            search.Focus();
        });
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
        WorkspacePicker.Action(actions, "Cancel", "Close", () => DialogResult = false).IsCancel = true;
        void Selection()
        {
            accept.IsEnabled = list.SelectedItem is ApplicationPreset;
            detail.Text = list.SelectedItem is ApplicationPreset preset ? "Selected: " + preset.Name + " · " + preset.Executable :
                "Select an application to search for its installation.";
        }
        void Refresh()
        {
            var previous = list.SelectedItem as ApplicationPreset;
            var matches = ApplicationCatalog.Search(search.Text, category.SelectedIndex <= 0 ? null : category.SelectedItem as string).ToArray();
            list.ItemsSource = matches;
            list.SelectedItem = previous is not null && matches.Contains(previous) ? previous : null;
            count.Text = matches.Length == 0 ? "No matches. Change the category or clear the search." : $"{matches.Length} of {ApplicationCatalog.All.Count} catalogue entries";
            Selection();
        }
        list.SelectionChanged += (_, _) => Selection();
        search.TextChanged += (_, _) => Refresh();
        category.SelectionChanged += (_, _) => Refresh();
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        Content = root;
        Refresh();
        Loaded += (_, _) => search.Focus();
    }
}
