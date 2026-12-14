using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Lockdown_and_Focus;

/// <summary>Displays local, searchable palette samples without changing accepted settings or reconstructing editor controls.</summary>
internal sealed class WorkspacePalettePicker : StackPanel
{
    /// <summary>Raised only when the operator explicitly chooses a palette.</summary>
    internal event Action<WorkspacePreferences>? PaletteChosen;

    /// <summary>Only the currently displayed page of cards is realized as WPF controls.</summary>
    private readonly List<(string Name, string Category, Button Button, TextBlock Marker)> cards = new();
    private readonly WrapPanel gallery = new();
    private readonly Button previousPage = new() { Content = "Previous page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button nextPage = new() { Content = "Next page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
    private readonly TextBlock pageLabel = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 4) };
    private (string Name, string Category, WorkspacePreferences Colors)[] filtered = Array.Empty<(string, string, WorkspacePreferences)>();
    private int page;

    /// <summary>Local name or category search field.</summary>
    private readonly TextBox search = new();

    /// <summary>Category filter, with the first entry representing all categories.</summary>
    private readonly ComboBox categories = new();
    /// <summary>Independent appearance filter, derived from actual palette colors.</summary>
    private readonly ComboBox appearance = new();

    /// <summary>Visible results and an explicit empty-result message.</summary>
    private readonly TextBlock results = new() { TextWrapping = TextWrapping.Wrap };

    /// <summary>Current draft palette, including custom colors.</summary>
    private readonly TextBlock current = new() { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
    /// <summary>Locates the recognized current draft without applying or saving a different palette.</summary>
    private readonly Button locate = new() { Content = "Find current theme", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8), IsEnabled = false };
    /// <summary>Name of the recognized draft palette, or null for custom colors.</summary>
    private string? currentName;
    private WorkspacePreferences? currentDraft;
    private readonly FocusLocalStore favoritesStore = new();
    private readonly HashSet<string> favorites = new(StringComparer.Ordinal);
    private readonly CheckBox favoritesOnly = new() { Content = "Favorites only", Margin = new Thickness(0, 0, 8, 8) };
    private readonly Button favorite = new() { Content = "Favorite current theme", IsEnabled = false, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };

    /// <summary>Creates the gallery from the shared, validated palette catalogue.</summary>
    internal WorkspacePalettePicker()
    {
        Children.Add(WorkspaceDialog.Heading("Choose a theme", "Appearance", "Select a theme to preview its colors and typography. Save applies the changes to your workspace."));
        current.Margin = new Thickness(0, 12, 0, 8);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(current, System.Windows.Automation.AutomationLiveSetting.Polite);
        Children.Add(current);
        try { favorites.UnionWith(favoritesStore.LoadThemeFavorites()); }
        catch (Exception exception) { current.ToolTip = "Could not load favorites: " + exception.Message; }
        var filters = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        categories.ItemsSource = new[] { "All categories" }.Concat(WorkspacePreferences.Palettes.Select(palette => palette.Category).Distinct()).ToArray();
        categories.SelectedIndex = 0;
        categories.MinWidth = 116;
        categories.Margin = new Thickness(8, 0, 0, 0);
        categories.ToolTip = "Filter palettes by color family or collection.";
        System.Windows.Automation.AutomationProperties.SetName(categories, "Theme category");
        DockPanel.SetDock(categories, Dock.Right);
        filters.Children.Add(categories);
        search.ToolTip = "Search local theme names or categories.";
        System.Windows.Automation.AutomationProperties.SetName(search, "Search themes");
        filters.Children.Add(search);
        Children.Add(new TextBlock { Text = "Search themes / category", Margin = new Thickness(0, 0, 0, 4) });
        Children.Add(filters);
        appearance.ItemsSource = new[] { "All appearances", "Light themes", "Dark themes" };
        appearance.SelectedIndex = 0;
        appearance.Margin = new Thickness(0, 0, 0, 8);
        appearance.ToolTip = "Filter by light or dark native control appearance.";
        Children.Add(new Label { Content = "Appearance", Target = appearance, Padding = new Thickness(0, 0, 0, 4) });
        Children.Add(appearance);
        var clear = new Button { Content = "Clear filters", Padding = WorkspaceDialog.ButtonPadding, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) };
        WorkspaceIcons.SetGlyph(clear, "Refresh");
        clear.Click += (sender, args) => { search.Clear(); categories.SelectedIndex = 0; appearance.SelectedIndex = 0; favoritesOnly.IsChecked = false; };
        var filterActions = new WrapPanel();
        filterActions.Children.Add(clear);
        WorkspaceIcons.SetGlyph(locate, "Search");
        locate.Click += (_, _) => LocateCurrent();
        filterActions.Children.Add(locate);
        favorite.Click += (_, _) => ToggleFavorite();
        filterActions.Children.Add(favorite);
        favoritesOnly.Checked += (_, _) => Filter();
        favoritesOnly.Unchecked += (_, _) => Filter();
        filterActions.Children.Add(favoritesOnly);
        Children.Add(filterActions);
        results.Margin = new Thickness(0, 0, 0, 8);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(results, System.Windows.Automation.AutomationLiveSetting.Polite);
        Children.Add(results);
        var paging = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        WorkspaceIcons.SetGlyph(previousPage, "Back");
        WorkspaceIcons.SetGlyph(nextPage, "Forward");
        paging.Children.Add(previousPage);
        paging.Children.Add(pageLabel);
        paging.Children.Add(nextPage);
        previousPage.Click += (_, _) => { page--; RenderPage(); };
        nextPage.Click += (_, _) => { page++; RenderPage(); };
        Children.Add(paging);
        Children.Add(gallery);
        search.TextChanged += (sender, args) => Filter();
        categories.SelectionChanged += (sender, args) => Filter();
        appearance.SelectionChanged += (sender, args) => Filter();
        Filter();
    }

    /// <summary>Updates selection from the actual draft colors, without firing a palette-choice event.</summary>
    /// <param name="value">Current draft preferences.</param>
    internal void Synchronize(WorkspacePreferences value)
    {
        currentDraft = value;
        string? name = value.PaletteName();
        currentName = name;
        locate.IsEnabled = name is not null;
        favorite.IsEnabled = name is not null;
        favorite.Content = name is not null && favorites.Contains(name) ? "Unfavorite current theme" : "Favorite current theme";
        locate.ToolTip = name is null ? "Custom colors do not match a named theme." : "Locate the current draft in the gallery without changing its colors.";
        bool customFonts = value.FontOverrides != WorkspaceFontOverrides.Empty || (name is not null &&
            value.Typography != WorkspacePreferences.Palettes.Single(palette => palette.Name == name).Colors.Typography);
        current.Text = "Current draft: " + (name ?? "Custom colors") + (value.UsesLightControls ? " · Light controls" : " · Dark controls") +
            (!value.UseThemeTypography ? " · Theme fonts off" : customFonts ? " · Custom typography" : "");
        UpdateMarkers();
    }

    /// <summary>Refreshes only realized cards without changing the draft or page.</summary>
    private void UpdateMarkers()
    {
        foreach (var card in cards)
        {
            bool selected = string.Equals(currentName, card.Name, StringComparison.Ordinal);
            card.Marker.Text = (selected ? "Selected" : card.Category) + (favorites.Contains(card.Name) ? " · Favorite" : "");
            card.Marker.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
            System.Windows.Automation.AutomationProperties.SetHelpText(card.Button, selected ? "Selected draft palette" : card.Category + " palette");
        }
    }

    /// <summary>Reveals the recognized draft card and moves keyboard focus to it without selecting a palette.</summary>
    private void LocateCurrent()
    {
        if (currentName is null)
            return;
        search.Clear();
        categories.SelectedIndex = 0;
        appearance.SelectedIndex = 0;
        favoritesOnly.IsChecked = false;
        Filter();
        int index = Array.FindIndex(filtered, item => item.Name == currentName);
        if (index < 0) return;
        page = WorkspacePreferences.ThemePageFor(index);
        RenderPage();
        var card = cards.FirstOrDefault(item => item.Name == currentName);
        if (card.Button is null) return;
        Dispatcher.BeginInvoke(new Action(() => { card.Button.BringIntoView(); card.Button.Focus(); }),
            System.Windows.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>Changes only the independent local favorites list.</summary>
    private void ToggleFavorite()
    {
        if (currentName is not { } name)
            return;
        var draft = favorites.ToHashSet(StringComparer.Ordinal);
        if (!draft.Add(name))
            draft.Remove(name);
        try
        {
            favoritesStore.SaveThemeFavorites(draft);
            favorites.Clear();
            favorites.UnionWith(draft);
            if (currentDraft is { } value)
                Synchronize(value);
            Filter();
        }
        catch (Exception exception) { current.ToolTip = "Could not save favorites: " + exception.Message; }
    }

    /// <summary>Filters catalogue data, not hundreds of live controls. The accepted draft is unchanged.</summary>
    private void Filter()
    {
        string? category = categories.SelectedIndex > 0 ? categories.SelectedItem as string : null;
        filtered = WorkspacePreferences.Palettes.Where(palette =>
            WorkspacePreferences.PaletteVisible(palette.Name, palette.Category, category, search.Text) &&
            (appearance.SelectedIndex == 0 || (appearance.SelectedIndex == 1 && palette.Colors.UsesLightControls) ||
                (appearance.SelectedIndex == 2 && !palette.Colors.UsesLightControls)) &&
            (favoritesOnly.IsChecked != true || favorites.Contains(palette.Name))).ToArray();
        page = 0;
        RenderPage();
    }

    /// <summary>Realizes one bounded page, preserving selection by palette identity rather than control identity.</summary>
    private void RenderPage()
    {
        int lastPage = WorkspacePreferences.ThemePageFor(filtered.Length - 1);
        page = Math.Clamp(page, 0, lastPage);
        gallery.Children.Clear();
        cards.Clear();
        foreach (var palette in filtered.Skip(page * WorkspacePreferences.ThemePageSize).Take(WorkspacePreferences.ThemePageSize))
        {
            var card = CreateCard(palette.Name, palette.Category, palette.Colors, out TextBlock marker);
            card.Click += (_, _) => PaletteChosen?.Invoke(palette.Colors);
            cards.Add((palette.Name, palette.Category, card, marker));
            gallery.Children.Add(card);
        }
        previousPage.IsEnabled = page > 0;
        nextPage.IsEnabled = page < lastPage;
        pageLabel.Text = filtered.Length == 0 ? "No pages" : $"Page {page + 1} of {lastPage + 1}";
        results.Text = filtered.Length == 0 ? "No matching themes. Change the search or category." :
            $"{filtered.Length} of {WorkspacePreferences.Palettes.Count} themes · Showing {page * WorkspacePreferences.ThemePageSize + 1}–{Math.Min(filtered.Length, (page + 1) * WorkspacePreferences.ThemePageSize)}";
        UpdateMarkers();
    }

    /// <summary>Creates a native keyboard-operable button with six literal color swatches and a sample toolbar.</summary>
    /// <param name="name">Preset name.</param>
    /// <param name="category">Color family.</param>
    /// <param name="palette">Validated preset colors.</param>
    /// <param name="marker">Current selection or category label.</param>
    /// <returns>Selectable palette card.</returns>
    private static Button CreateCard(string name, string category, WorkspacePreferences palette, out TextBlock marker)
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = name, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        marker = new TextBlock { Text = category, FontSize = 12, Margin = new Thickness(0, 2, 0, 6), TextWrapping = TextWrapping.Wrap };
        body.Children.Add(marker);
        var sample = new StackPanel { Background = Brush(palette.Background) };
        var toolbar = new Border { Background = Brush(palette.Toolbar), Padding = new Thickness(4), Child = new TextBlock
        {
            Text = "Task home", FontFamily = WorkspaceFonts.Resolve(palette.Typography.Interface), FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = Brush(palette.Accent), Background = Brush(palette.Selection), Padding = new Thickness(3, 1, 3, 1)
        } };
        sample.Children.Add(toolbar);
        sample.Children.Add(new TextBlock { Text = "Focus session", FontFamily = WorkspaceFonts.Resolve(palette.Typography.Heading), FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Foreground = Brush(palette.TextColor), Margin = new Thickness(5, 4, 5, 0) });
        sample.Children.Add(new TextBlock { Text = "A page of notes", FontFamily = WorkspaceFonts.Resolve(palette.Typography.Prose), FontSize = 14, TextWrapping = TextWrapping.Wrap, Foreground = Brush(palette.TextColor), Margin = new Thickness(5, 0, 5, 0) });
        sample.Children.Add(new TextBlock { Text = "var note = 1;", FontFamily = WorkspaceFonts.Resolve(palette.Typography.Code, "Consolas"), FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = Brush(palette.Accent), Margin = new Thickness(5, 0, 5, 4) });
        body.Children.Add(new TextBlock { Text = palette.Typography.Heading + " / " + palette.Typography.Prose,
            FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        string[] missing = new[] { palette.Typography.Interface, palette.Typography.Heading, palette.Typography.Source,
            palette.Typography.Prose, palette.Typography.Code }.Distinct().Where(family => !WorkspaceFonts.IsInstalled(family)).ToArray();
        if (missing.Length > 0)
            body.Children.Add(new TextBlock { Text = "Local font fallback", FontSize = 12, TextWrapping = TextWrapping.Wrap,
                ToolTip = "Not installed: " + string.Join(", ", missing) });
        body.Children.Add(new Border { Child = sample, BorderBrush = Brush(palette.Separator), BorderThickness = new Thickness(1) });
        var swatches = new UniformGrid { Rows = 1, Columns = 6, Height = 15, Margin = new Thickness(0, 5, 0, 0) };
        foreach (var (role, color) in new[] { ("Background", palette.Background), ("Toolbar", palette.Toolbar), ("Selection", palette.Selection),
            ("Text", palette.TextColor), ("Accent", palette.Accent), ("Separator", palette.Separator) })
        {
            swatches.Children.Add(new Border { Background = Brush(color), ToolTip = role + ": " + color });
        }
        body.Children.Add(swatches);
        var button = new Button { Content = body, Width = 190, Padding = new Thickness(8), Margin = new Thickness(0, 0, 6, 6),
            HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top };
        System.Windows.Automation.AutomationProperties.SetName(button, name);
        return button;
    }

    /// <summary>Creates a brush from a validated preset color.</summary>
    /// <param name="color">Opaque RGB hex value.</param>
    /// <returns>Literal sample brush.</returns>
    private static SolidColorBrush Brush(string color) => new((Color)ColorConverter.ConvertFromString(color));
}
