using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Storage;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Lockdown_and_Focus.Settings;

/// <summary>Displays local, searchable palette samples without changing accepted settings or reconstructing editor controls.</summary>
internal sealed class WorkspacePalettePicker : StackPanel
{
    /// <summary>Raised only when the operator explicitly chooses a palette.</summary>
    internal event Action<WorkspacePreferences>? PaletteChosen;

    /// <summary>Only the currently displayed page of cards is realized as WPF controls.</summary>
    private readonly List<(string Name, string Category, Button Button, TextBlock Marker)> cards = new();
    private readonly WrapPanel gallery = new();
    private readonly ThemeVariantSelector quick;
    private readonly Expander filtersPanel = new() { Header = "Filter and sort gallery" };
    private readonly CheckBox detailedCards = new() { Content = "Detailed workspace cards", IsChecked = false, Margin = new Thickness(0, 0, 0, 8) };
    private readonly Button previousPage = new() { Content = "Previous page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button nextPage = new() { Content = "Next page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button bottomPrevious = new() { Content = "Previous page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button bottomNext = new() { Content = "Next page", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
    private readonly TextBlock bottomPageLabel = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 4) };
    private readonly TextBlock pageLabel = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 4) };
    private (string Name, string Category, WorkspacePreferences Colors)[] filtered = Array.Empty<(string, string, WorkspacePreferences)>();
    private int page;

    /// <summary>Local name or category search field.</summary>
    private readonly TextBox search = new();

    /// <summary>Category filter, with the first entry representing all categories.</summary>
    private readonly ComboBox categories = new();
    /// <summary>Independent appearance filter, derived from actual palette colors.</summary>
    private readonly ComboBox appearance = new();
    private string? familyFilter;
    private readonly TextBlock familySummary = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
    private readonly Button showFamily = new() { Content = "All phases of current theme", IsEnabled = false, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
    private readonly Button clearFamily = new() { Content = "Clear theme family", IsEnabled = false, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
    private static readonly Dictionary<string, string> FamilyByName = WorkspacePreferences.Palettes.ToDictionary(item => item.Name, item => WorkspacePreferences.ThemeFamilyName(item.Name, item.Category), StringComparer.Ordinal);
    private static readonly int NamedFamilyCount = FamilyByName.Values.Distinct(StringComparer.Ordinal).Count();
    private static readonly Dictionary<string, string> SearchTextByName = WorkspacePreferences.Palettes.ToDictionary(item => item.Name, item => SearchableTheme(item.Name, item.Category, item.Colors), StringComparer.Ordinal);
    private readonly ComboBox order = new();
    private readonly ComboBox contrastFilter = new() { ItemsSource = new[] { "All qualified contrast", "5:1 or higher", "7:1 or higher", "10:1 or higher" }, SelectedIndex = 0 };
    private readonly CheckBox designDebtOnly = new() { Content = "Historical automatic companions only (design backlog)", Margin = new Thickness(0, 0, 0, 8) };
    private readonly CheckBox installedOnly = new() { Content = "Only themes with all fonts installed", Margin = new Thickness(0, 0, 0, 8) };
    private readonly TextBlock filterSummary = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock activeFilterSummary = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
    private readonly Button copyFilters = new() { Content = "Copy filters", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
    private readonly Button copyCurrent = new() { Content = "Copy current summary", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8), IsEnabled = false };
    private readonly Button copyPage = new() { Content = "Copy page summary", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8), IsEnabled = false };
    private readonly TextBlock feedback = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button firstPage = new() { Content = "First", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
    private readonly Button finalPage = new() { Content = "Last", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
    private readonly Dictionary<string, bool> fontAvailability = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, double> contrastByName = WorkspacePreferences.Palettes.ToDictionary(item => item.Name, item => item.Colors.MinimumTextContrast, StringComparer.Ordinal);
    private readonly ComboBox jump = new() { MinWidth = 100, Margin = new Thickness(0, 0, 8, 4) };
    private bool updatingFilters, updatingPages;
    private readonly System.Windows.Threading.DispatcherTimer searchDelay = new() { Interval = TimeSpan.FromMilliseconds(160) };

    /// <summary>Visible results and an explicit empty-result message.</summary>
    private readonly TextBlock results = new() { TextWrapping = TextWrapping.Wrap };

    /// <summary>Current draft palette, including custom colors.</summary>
    private readonly TextBlock current = new() { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
    /// <summary>Locates the recognized current draft without applying or saving a different palette.</summary>
    private readonly Button surprise = new() { Content = "Preview random match", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
    private readonly Button locate = new() { Content = "Find current theme", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8), IsEnabled = false };
    /// <summary>Name of the recognized draft palette, or null for custom colors.</summary>
    private string? currentName;
    private WorkspacePreferences? currentDraft;
    private readonly FocusLocalStore favoritesStore = new();
    private readonly HashSet<string> favorites = new(StringComparer.Ordinal);
    private readonly CheckBox favoritesOnly = new() { Content = "Favorites only", Margin = new Thickness(0, 0, 8, 8) };
    private readonly Button favorite = new() { Content = "Favorite current theme", IsEnabled = false, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
    private readonly Button previousPreview = new() { Content = "Previous preview", IsEnabled = false, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
    private readonly CheckBox fallbackFontsOnly = new() { Content = "Fallback fonts only", Margin = new Thickness(0, 0, 0, 4) };
    private readonly List<(string Name, WorkspacePreferences Colors)> previewBack = new();
    private bool restoringPreview;
    private int compareRoleIndex, compareSizeIndex = 1;
    private bool compareDifferencesOnly;
    private string? compareSample;
    private Button? clearAllFilters;

    /// <summary>Creates the gallery from the shared, validated palette catalogue.</summary>
    internal WorkspacePalettePicker()
    {
        Children.Add(WorkspaceDialog.Heading("Choose a theme", "Appearance", "Change the draft here. Save to apply it."));
        var shortcutGuide = new Expander { Header = "Keyboard shortcuts and preview rules", IsExpanded = false, Margin = new Thickness(0, 8, 0, 8) };
        var shortcutGuideText = new TextBlock
        {
            Text = "Alt+V opens the draft appearance list · Ctrl+F focuses search · Escape clears search or returns to the first card · Enter or Down moves from search to the first card · arrow keys move between cards · Home or End selects the first or last card on the page · Ctrl+PageUp or Ctrl+PageDown changes pages · Ctrl+Home or Ctrl+End jumps to the first or last page · Alt+D toggles detailed cards. Previewing changes only the draft; Save in workspace settings applies it and Cancel keeps the accepted theme. Comparison and favorites are local only.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
        };
        System.Windows.Automation.AutomationProperties.SetName(shortcutGuide, "Theme picker keyboard shortcuts and preview rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutGuide, "Expands a read-only reference for theme keyboard navigation, preview and Save/Cancel boundaries. Viewing it changes no draft or saved setting.");
        System.Windows.Automation.AutomationProperties.SetName(shortcutGuideText, "Theme picker shortcut reference");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutGuideText, "Lists search, card, page and detail shortcuts and explains that previews, comparisons and favorites never apply or save a theme by themselves.");
        shortcutGuide.Content = shortcutGuideText;
        var boundaryGuide = new Expander { Header = "Favorites, comparison and preview boundaries", IsExpanded = false, Margin = new Thickness(0, 0, 0, 8) };
        var boundaryGuideText = new TextBlock
        {
            Text = "Favorites are stored locally on this device when you toggle them and never change the current draft by themselves. A comparison reference lasts only while this picker is open; Swap sides and Reset sample affect only the comparison sample. Copy filters and Copy page summary contain no colors, saved preferences or task data. Clear search only removes search text; Clear filters resets every gallery filter and ordering. Previewing changes only the workspace settings draft; Save applies it and Cancel keeps accepted settings. No theme data is downloaded or fetched.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
        };
        System.Windows.Automation.AutomationProperties.SetName(boundaryGuide, "Theme picker favorites, comparison and preview boundaries");
        System.Windows.Automation.AutomationProperties.SetHelpText(boundaryGuide, "Expands read-only rules for local favorites, comparison references, copy summaries, filter resets and explicit Save or Cancel. Expanding changes nothing.");
        System.Windows.Automation.AutomationProperties.SetName(boundaryGuideText, "Theme picker boundary reference");
        System.Windows.Automation.AutomationProperties.SetHelpText(boundaryGuideText, "Explains local favorite persistence, scoped comparison state, redacted copied summaries, reset scopes and preview-only behavior.");
        boundaryGuide.Content = boundaryGuideText;
        current.Margin = new Thickness(0, 12, 0, 8);
        System.Windows.Automation.AutomationProperties.SetName(current, "Current draft theme summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(current, "Reports the current draft palette name or custom colors, appearance subdivision, control polarity, minimum contrast and typography mode. Preview only; Save in workspace settings applies it and Cancel leaves accepted settings unchanged.");
        current.ToolTip = "Current draft theme preview. Save in workspace settings applies it; Cancel keeps the accepted theme.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(current, System.Windows.Automation.AutomationLiveSetting.Polite);
        quick = new ThemeVariantSelector(colors => PaletteChosen?.Invoke(colors));
        Children.Add(quick);
        var draftActions = new WrapPanel();
        Children.Add(draftActions);
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.System || e.SystemKey != Key.V || Keyboard.Modifiers != ModifierKeys.Alt) return;
            e.Handled = true;
            quick.Open();
        };
        try { favorites.UnionWith(favoritesStore.LoadThemeFavorites()); }
        catch (Exception exception) { current.ToolTip = "Could not load favorites: " + exception.Message; }
        UpdateFavoritesLabel();
        var refinements = new StackPanel();
        categories.ItemsSource = new[] { "All categories" }.Concat(WorkspacePreferences.Palettes.Select(palette => palette.Category).Distinct().OrderBy(category => category, StringComparer.OrdinalIgnoreCase)).ToArray();
        categories.SelectedIndex = 0;
        search.ToolTip = "Search theme names, collections, font families, appearance phases or hex colors. Press Ctrl+F to focus; Escape clears; Enter or Down moves to the first result.";
        System.Windows.Automation.AutomationProperties.SetName(search, "Search themes");
        System.Windows.Automation.AutomationProperties.SetHelpText(search, "Search names, collections, font families, appearance phases or hex colors. Ctrl+F focuses; Escape clears; Enter or Down moves to results. Filters change only the gallery view.");
        Children.Add(new Label { Content = "Find themes by name, font or color", Target = search });
        Children.Add(search);
        categories.ToolTip = "Filter gallery by collection without changing the draft.";
        refinements.Children.Add(new Label { Content = "Collection", Target = categories });
        refinements.Children.Add(categories);
        System.Windows.Automation.AutomationProperties.SetName(categories, "Filter gallery by collection");
        appearance.ItemsSource = new[] { "All appearances" }.Concat(WorkspacePreferences.Palettes.Select(item => item.Colors.PaletteAppearance).Distinct().OrderBy(value => value, StringComparer.Ordinal)).Concat(WorkspacePreferences.Palettes.Select(item => item.Colors.PalettePhase).Distinct().OrderBy(value => value, StringComparer.Ordinal)).Concat(WorkspacePreferences.Palettes.Select(item => item.Colors.PaletteSubphase).Distinct().OrderBy(value => value, StringComparer.Ordinal)).Distinct().ToArray();
        appearance.SelectedIndex = 0;
        appearance.Margin = new Thickness(0, 0, 0, 8);
        appearance.ToolTip = "Filter by palette brightness. Twilight includes both native control polarities.";
        System.Windows.Automation.AutomationProperties.SetName(appearance, "Filter gallery by appearance");
        System.Windows.Automation.AutomationProperties.SetHelpText(appearance, "Filter by appearance phase, lightness or native control polarity. Twilight includes both polarities; this changes only the gallery view.");
        refinements.Children.Add(new Label { Content = "Filter gallery by appearance", Target = appearance, Padding = new Thickness(0, 0, 0, 4) });
        refinements.Children.Add(appearance);
        var counts = WorkspacePreferences.Palettes.GroupBy(item => item.Colors.PalettePhase).ToDictionary(group => group.Key, group => group.Count());
        filtersPanel.Content = refinements;
        Children.Add(filtersPanel);
        refinements.Children.Add(new TextBlock { Text = string.Join(" · ", counts.OrderBy(item => item.Key, StringComparer.Ordinal).Select(item => $"{item.Key}: {item.Value}")), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        order.ItemsSource = new[] { "Catalogue order", "Name A–Z", "Darkest first", "Lightest first", "Highest contrast first", "Newest first", "Favorites first", "Heading font A–Z", "Brightness closest to draft" };
        order.SelectedIndex = 0;
        order.Margin = new Thickness(0, 0, 0, 8);
        order.ToolTip = "Choose how theme cards are ordered.";
        System.Windows.Automation.AutomationProperties.SetName(order, "Sort themes");
        System.Windows.Automation.AutomationProperties.SetHelpText(order, "Choose the gallery order. Ordering changes only how matching themes are shown and never applies or saves a palette.");
        refinements.Children.Add(new Label { Content = "Sort themes", Target = order, Padding = new Thickness(0, 0, 0, 4) });
        refinements.Children.Add(order);
        contrastFilter.ToolTip = "Show only themes whose minimum text contrast meets the selected threshold (all listed values are 4.5:1 or higher).";
        System.Windows.Automation.AutomationProperties.SetName(contrastFilter, "Minimum text contrast");
        System.Windows.Automation.AutomationProperties.SetHelpText(contrastFilter, "Filter themes by their minimum text contrast against background, toolbar and selection. This changes only the gallery view.");
        installedOnly.ToolTip = "Show only themes whose interface, heading, source, prose and code fonts are installed locally.";
        System.Windows.Automation.AutomationProperties.SetName(installedOnly, "Only themes with all fonts installed");
        System.Windows.Automation.AutomationProperties.SetHelpText(installedOnly, "When checked, shows themes whose five font roles are all installed locally. This is a local availability filter, not a compatibility claim.");
        installedOnly.Margin = new Thickness(0, 0, 0, 4);
        fallbackFontsOnly.ToolTip = "Show only themes that use at least one font not installed locally and therefore fall back.";
        System.Windows.Automation.AutomationProperties.SetName(fallbackFontsOnly, "Fallback fonts only");
        fallbackFontsOnly.Margin = new Thickness(0, 0, 0, 8);
        System.Windows.Automation.AutomationProperties.SetHelpText(fallbackFontsOnly, "When checked, shows themes that need at least one local font fallback.");
        designDebtOnly.ToolTip = "Show only historical automatic companions that still need individual design.";
        System.Windows.Automation.AutomationProperties.SetName(designDebtOnly, "Historical automatic companions only");
        System.Windows.Automation.AutomationProperties.SetHelpText(designDebtOnly, "When checked, shows only generated historical companions that still need individual design. It does not apply or save a theme.");
        designDebtOnly.Margin = new Thickness(0, 0, 0, 4);
        favoritesOnly.ToolTip = "Show only themes you marked as favorites on this device.";
        System.Windows.Automation.AutomationProperties.SetHelpText(favoritesOnly, "Show only themes marked as favorites on this device. Favorites are local and never change the current draft by themselves.");
        refinements.Children.Add(new Label { Content = "Minimum text contrast", Target = contrastFilter, Padding = new Thickness(0, 0, 0, 4) });
        refinements.Children.Add(contrastFilter);
        refinements.Children.Add(installedOnly);
        refinements.Children.Add(fallbackFontsOnly);
        refinements.Children.Add(designDebtOnly);
        designDebtOnly.Checked += (_, _) => Filter();
        designDebtOnly.Unchecked += (_, _) => Filter();
        var clearSearch = new Button { Content = "Clear search only", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(clearSearch, "Close");
        System.Windows.Automation.AutomationProperties.SetName(clearSearch, "Clear search only");
        void UpdateClearSearchState()
        {
            clearSearch.Visibility = search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            WorkspacePicker.SetActionState(clearSearch, search.Text.Length > 0,
            "Clear the search text only (Escape).", "Search text is empty.");
        }
        clearSearch.Click += (_, _) => { search.Clear(); UpdateClearSearchState(); Filter(); search.Focus(); };
        search.TextChanged += (_, _) => UpdateClearSearchState();
        UpdateClearSearchState();
        var clear = new Button { Content = "Clear filters", Padding = WorkspaceDialog.ButtonPadding, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) };
        WorkspaceIcons.SetGlyph(clear, "Refresh");
        clearAllFilters = clear;
        clear.Click += (_, _) => ResetFilters();
        var filterActions = new WrapPanel();
        filterActions.Children.Add(clear);
        filterActions.Children.Add(clearSearch);
        WorkspaceIcons.SetGlyph(copyFilters, "Copy");
        System.Windows.Automation.AutomationProperties.SetName(copyFilters, "Copy active theme filters summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyFilters, "Copies the active search, category, appearance, contrast, font availability, favorites, design backlog, sort and match-count summary without colors or saved preferences. It changes no filter or draft.");
        copyFilters.ToolTip = "Copy active theme filter settings and match counts.";
        var paletteTools = new WrapPanel();
        paletteTools.Children.Add(copyFilters);
        WorkspaceIcons.SetGlyph(previousPreview, "Back");
        previousPreview.ToolTip = "No earlier theme preview in this picker yet.";
        System.Windows.Automation.AutomationProperties.SetName(previousPreview, "Previous preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(previousPreview, "Returns to the theme previewed before the current draft without saving.");
        previousPreview.Click += (_, _) => PreviewPrevious();
        draftActions.Children.Add(previousPreview);
        WorkspaceIcons.SetGlyph(locate, "Search");
        System.Windows.Automation.AutomationProperties.SetName(locate, "Find current theme");
        WorkspacePicker.SetActionState(locate, false, "Locate the current draft in the gallery without changing its colors.", "Custom colors do not match a named theme.");
        locate.Click += (_, _) => LocateCurrent();
        draftActions.Children.Add(locate);
        WorkspaceIcons.SetGlyph(showFamily, "Search");
        System.Windows.Automation.AutomationProperties.SetName(showFamily, "Show all phases of current theme");
        showFamily.ToolTip = "Custom colors do not match a named theme.";
        System.Windows.Automation.AutomationProperties.SetHelpText(showFamily, "Shows all eight appearances of the current draft's named theme family. Unavailable while the draft uses custom colors; viewing never applies or saves a palette.");
        showFamily.Click += (_, _) => { if (currentName is { } name) BrowseFamily(FamilyByName[name]); };
        paletteTools.Children.Add(showFamily);
        WorkspaceIcons.SetGlyph(clearFamily, "Close");
        System.Windows.Automation.AutomationProperties.SetName(clearFamily, "Clear theme family filter");
        clearFamily.ToolTip = "No theme family filter is active.";
        System.Windows.Automation.AutomationProperties.SetHelpText(clearFamily, "Clears only the current theme family filter and returns to the full gallery. View-only reset; the draft and saved settings stay unchanged.");
        clearFamily.Click += (_, _) => { familyFilter = null; Filter(); };
        filterActions.Children.Add(clearFamily);
        WorkspaceIcons.SetGlyph(surprise, "Appearance");
        System.Windows.Automation.AutomationProperties.SetName(surprise, "Preview random matching theme");
        surprise.Click += (_, _) => PreviewRandomMatch();
        paletteTools.Children.Add(surprise);
        WorkspaceIcons.SetGlyph(favorite, "Pin");
        favorite.Click += (_, _) => ToggleFavorite();
        draftActions.Children.Add(favorite);
        WorkspaceIcons.SetGlyph(copyCurrent, "Copy");
        System.Windows.Automation.AutomationProperties.SetName(copyCurrent, "Copy current draft theme summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyCurrent, "Copies the current draft theme summary, six color roles and five typography role names without applying or saving a theme. It contains no saved preferences from other tasks.");
        copyCurrent.ToolTip = "Copy current draft theme summary and role values.";
        copyCurrent.Click += (_, _) =>
        {
            if (currentDraft is not { } draft) { SetFeedback("No current draft theme is available to copy."); return; }
            string summary = current.Text + Environment.NewLine +
                $"Interface font: {draft.Typography.Interface}{Environment.NewLine}Heading font: {draft.Typography.Heading}{Environment.NewLine}Source font: {draft.Typography.Source}{Environment.NewLine}Prose font: {draft.Typography.Prose}{Environment.NewLine}Code font: {draft.Typography.Code}{Environment.NewLine}" +
                $"Background: {draft.Background} · Toolbar: {draft.Toolbar} · Selection: {draft.Selection} · Text: {draft.TextColor} · Accent: {draft.Accent} · Separator: {draft.Separator}";
            WorkspacePicker.CopyText(summary, message => SetFeedback(message), "current draft theme summary");
        };
        paletteTools.Children.Add(copyCurrent);
        WorkspaceIcons.SetGlyph(copyPage, "Copy");
        System.Windows.Automation.AutomationProperties.SetName(copyPage, "Copy visible theme page summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyPage, "Copies the current page range, matching count and visible theme names without colors or saved preferences. It changes no filter, draft or selection.");
        copyPage.ToolTip = "Copy visible page range and theme names without colors or saved preferences.";
        copyPage.Click += (_, _) =>
        {
            int first = page * WorkspacePreferences.ThemePageSize;
            int last = Math.Min(filtered.Length, first + WorkspacePreferences.ThemePageSize);
            string names = string.Join(Environment.NewLine, cards.Select(card => card.Name));
            string summary = $"Theme gallery page {page + 1} of {WorkspacePreferences.ThemePageFor(filtered.Length - 1) + 1} · Showing {Math.Max(0, last - first):N0} theme(s) on this page · {filtered.Length:N0} matching theme(s) overall." + Environment.NewLine +
                (names.Length == 0 ? "No visible themes on this page." : names) + Environment.NewLine +
                "This summary contains theme names only, no colors or saved preferences. Previewing still requires Save in workspace settings.";
            WorkspacePicker.CopyText(summary, message => SetFeedback(message), "visible theme page summary");
        };
        paletteTools.Children.Add(copyPage);
        favoritesOnly.Checked += (_, _) => Filter();
        favoritesOnly.Unchecked += (_, _) => Filter();
        filterActions.Children.Add(favoritesOnly);
        Children.Add(filterActions);
        var extra = new StackPanel();
        extra.Children.Add(paletteTools);
        extra.Children.Add(current);
        extra.Children.Add(filterSummary);
        extra.Children.Add(familySummary);
        Children.Add(WorkspaceDialog.Details("Theme tools and details", extra));
        var guides = new StackPanel();
        guides.Children.Add(shortcutGuide);
        guides.Children.Add(boundaryGuide);
        extra.Children.Add(guides);
        System.Windows.Automation.AutomationProperties.SetName(familySummary, "Theme family summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(familySummary, "Reports the total named families, eight appearances per family and remaining historical automatic companions, or the currently chosen theme family. View-only description; it never applies or saves a palette.");
        familySummary.ToolTip = "Theme family coverage and historical design debt for the current gallery view.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(familySummary, System.Windows.Automation.AutomationLiveSetting.Polite);

        detailedCards.ToolTip = "Show extra workspace tabs, progress, checklist and Markdown samples on each card (Alt+D).";
        System.Windows.Automation.AutomationProperties.SetName(detailedCards, "Detailed workspace cards");
        System.Windows.Automation.AutomationProperties.SetHelpText(detailedCards, "Toggles detailed and compact theme cards without changing the draft. Press Alt+D from the gallery.");
        refinements.Children.Add(detailedCards);
        detailedCards.Checked += (_, _) => RenderPage();
        detailedCards.Unchecked += (_, _) => RenderPage();
        results.Margin = new Thickness(0, 0, 0, 8);
        System.Windows.Automation.AutomationProperties.SetName(results, "Theme gallery results");
        System.Windows.Automation.AutomationProperties.SetHelpText(results,
            "Shows the matching theme count, visible range or an empty-result explanation. This text never applies or saves a palette.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(results, System.Windows.Automation.AutomationLiveSetting.Polite);
        Children.Add(results);
        System.Windows.Automation.AutomationProperties.SetName(filterSummary, "Theme subdivision counts");
        System.Windows.Automation.AutomationProperties.SetHelpText(filterSummary,
            "Lists how many matching themes belong to each brightness subdivision. It describes the filtered gallery only and never changes the draft.");

        System.Windows.Automation.AutomationProperties.SetName(activeFilterSummary, "Active theme gallery filters summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(activeFilterSummary,
            "Reports the matching theme count and lists every active search, category, appearance, contrast, font, favorite, backlog, family and sort filter. It changes no draft and never applies a theme.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(activeFilterSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        refinements.Children.Add(activeFilterSummary);
        System.Windows.Automation.AutomationProperties.SetName(feedback, "Theme picker feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(feedback,
            "Announces preview, favorite, comparison, copy and filter feedback. Previewing still requires explicit Save in workspace settings.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        Children.Add(feedback);
        SetFeedback("Choose a theme card to preview its colors and typography. Previewing changes only the workspace settings draft; Save applies it and Cancel keeps the accepted theme.");
        var paging = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        WorkspaceIcons.SetGlyph(previousPage, "Back");
        WorkspaceIcons.SetGlyph(nextPage, "Forward");
        WorkspaceIcons.SetGlyph(firstPage, "Back");
        WorkspaceIcons.SetGlyph(finalPage, "Forward");
        firstPage.Click += (_, _) => { page = 0; RenderPage(); FocusFirstCard(); };
        finalPage.Click += (_, _) => { page = WorkspacePreferences.ThemePageFor(filtered.Length - 1); RenderPage(); FocusFirstCard(); };
        firstPage.ToolTip = "First page (Ctrl+Home)";
        finalPage.ToolTip = "Last page (Ctrl+End)";
        previousPage.ToolTip = "Previous page (Ctrl+PageUp)";
        nextPage.ToolTip = "Next page (Ctrl+PageDown)";
        bottomPrevious.ToolTip = previousPage.ToolTip;
        bottomNext.ToolTip = nextPage.ToolTip;
        jump.ToolTip = "Jump directly to a theme page.";
        foreach (var (control, name) in new (Button, string)[] { (firstPage, "First page"), (finalPage, "Last page"),
            (previousPage, "Previous page"), (nextPage, "Next page"), (bottomPrevious, "Previous page"), (bottomNext, "Next page") })
        {
            System.Windows.Automation.AutomationProperties.SetName(control, name);
            System.Windows.Automation.AutomationProperties.SetHelpText(control, name + " changes only the gallery page. It never previews, applies or saves a theme; previewing still requires Save in workspace settings.");
        }
        System.Windows.Automation.AutomationProperties.SetLiveSetting(pageLabel, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(bottomPageLabel, System.Windows.Automation.AutomationLiveSetting.Polite);
        paging.Children.Add(firstPage);
        paging.Children.Add(previousPage);
        paging.Children.Add(pageLabel);
        paging.Children.Add(jump);
        System.Windows.Automation.AutomationProperties.SetName(jump, "Jump to theme gallery page");
        jump.SelectionChanged += (_, _) =>
        {
            if (updatingPages || jump.SelectedIndex < 0) return;
            page = jump.SelectedIndex;
            RenderPage();
        };
        paging.Children.Add(nextPage);
        paging.Children.Add(finalPage);
        System.Windows.Automation.AutomationProperties.SetName(pageLabel, "Theme gallery page position");
        System.Windows.Automation.AutomationProperties.SetHelpText(pageLabel,
            "Reports the current gallery page and total page count. Page changes never apply a palette.");
        System.Windows.Automation.AutomationProperties.SetName(bottomPageLabel, "Theme gallery page position at bottom");
        System.Windows.Automation.AutomationProperties.SetHelpText(bottomPageLabel,
            "Repeats the current gallery page and total page count beside the bottom paging buttons.");
        previousPage.Click += (_, _) => { page--; RenderPage(); };
        nextPage.Click += (_, _) => { page++; RenderPage(); };
        Children.Add(paging);
        System.Windows.Automation.AutomationProperties.SetName(gallery, "Theme gallery");
        System.Windows.Automation.AutomationProperties.SetHelpText(gallery, "Use arrow keys to move between theme cards. Home or End moves to the first or last card on this page. Ctrl+PageUp or Ctrl+PageDown changes pages.");
        Children.Add(gallery);
        var bottomPaging = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        WorkspaceIcons.SetGlyph(bottomPrevious, "Back");
        WorkspaceIcons.SetGlyph(bottomNext, "Forward");
        bottomPrevious.Click += (_, _) => { page--; RenderPage(); FocusFirstCard(); };
        bottomNext.Click += (_, _) => { page++; RenderPage(); FocusFirstCard(); };
        bottomPaging.Children.Add(bottomPrevious);
        bottomPaging.Children.Add(bottomPageLabel);
        bottomPaging.Children.Add(bottomNext);
        Children.Add(bottomPaging);
        gallery.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.None && (args.Key is Key.Home or Key.End) && cards.Count > 0)
            {
                var edge = args.Key == Key.Home ? cards[0].Button : cards[^1].Button;
                edge.BringIntoView();
                edge.Focus();
                args.Handled = true;
                return;
            }
            if (Keyboard.Modifiers == ModifierKeys.None && (args.Key is Key.Left or Key.Right or Key.Up or Key.Down))
            {
                args.Handled = MoveCardFocus(args.Key);
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (args.Key == Key.PageDown && nextPage.IsEnabled) page++;
            else if (args.Key == Key.PageUp && previousPage.IsEnabled) page--;
            else return;
            args.Handled = true;
            RenderPage();
            FocusFirstCard();
        };
        searchDelay.Tick += (_, _) => { searchDelay.Stop(); Filter(); };
        search.TextChanged += (_, _) =>
        {
            if (updatingFilters) return;
            searchDelay.Stop();
            searchDelay.Start();
        };
        search.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.Escape)
            {
                if (search.Text.Length > 0)
                {
                    search.Clear();
                    Filter();
                }
                else if (cards.Count > 0)
                {
                    FocusFirstCard();
                }
                args.Handled = true;
                return;
            }
            if (args.Key != System.Windows.Input.Key.Enter && args.Key != System.Windows.Input.Key.Down) return;
            if (searchDelay.IsEnabled) Filter();
            if (cards.Count > 0) cards[0].Button.Focus();
            args.Handled = true;
        };
        PreviewKeyDown += (_, args) =>
        {
            if (args.Handled) return;
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
                args.Handled = true;
            }
            else if (args.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Alt &&
                Keyboard.FocusedElement is not TextBoxBase && Keyboard.FocusedElement is not ComboBox)
            {
                detailedCards.IsChecked = detailedCards.IsChecked != true;
                SetFeedback(detailedCards.IsChecked == true ? "Detailed theme cards shown." : "Compact theme cards shown.");
                args.Handled = true;
            }
            else if (args.Key == Key.Home && Keyboard.Modifiers == ModifierKeys.Control && firstPage.IsEnabled &&
                Keyboard.FocusedElement is not TextBoxBase && Keyboard.FocusedElement is not ComboBox)
            {
                page = 0;
                RenderPage();
                FocusFirstCard();
                args.Handled = true;
            }
            else if (args.Key == Key.End && Keyboard.Modifiers == ModifierKeys.Control && finalPage.IsEnabled &&
                Keyboard.FocusedElement is not TextBoxBase && Keyboard.FocusedElement is not ComboBox)
            {
                page = WorkspacePreferences.ThemePageFor(filtered.Length - 1);
                RenderPage();
                FocusFirstCard();
                args.Handled = true;
            }
        };
        Unloaded += (_, _) => searchDelay.Stop();
        Loaded += (_, _) => Filter(preservePage: true);
        categories.SelectionChanged += (_, _) => Filter();
        appearance.SelectionChanged += (_, _) => Filter();
        order.SelectionChanged += (_, _) => Filter();
        contrastFilter.SelectionChanged += (_, _) => Filter();
        installedOnly.Checked += (_, _) => Filter();
        installedOnly.Unchecked += (_, _) => Filter();
        fallbackFontsOnly.Checked += (_, _) => Filter();
        fallbackFontsOnly.Unchecked += (_, _) => Filter();
        UpdatePreviewBackState();
        UpdateCopyCurrentState();
        Filter();
        copyFilters.Click += (_, _) =>
        {
            if (searchDelay.IsEnabled) Filter();
            string summary = ActiveFilterText(filtered.Length) + Environment.NewLine +
                "This summary contains no theme colors or saved preferences. Copying or previewing does not apply or save a theme.";
            WorkspacePicker.CopyText(summary, message => SetFeedback(message), "theme gallery filters summary");
        };
    }

    /// <summary>Moves to the first rendered card without choosing or applying its palette.</summary>
    private void FocusFirstCard()
    {
        if (cards.Count == 0) return;
        var first = cards[0].Button;
        first.BringIntoView();
        first.Focus();
    }

    /// <summary>Updates selection from the actual draft colors, without firing a palette-choice event.</summary>
    /// <param name="value">Current draft preferences.</param>
    internal void Synchronize(WorkspacePreferences value)
    {
        if (!restoringPreview && currentDraft is { } previous && previous != value)
        {
            previewBack.Add((currentName ?? "Custom colors", previous));
            if (previewBack.Count > 12) previewBack.RemoveAt(0);
        }
        currentDraft = value;
        string? name = value.PaletteName();
        currentName = name;
        quick.Refresh(name is null ? null : FamilyByName[name], value);
        UpdatePreviewBackState();
        WorkspacePicker.SetActionState(locate, name is not null,
            name is null ? "Locate the current draft in the gallery without changing its colors." : $"Find {name} in the gallery without changing the current draft.",
            "Custom colors do not match a named theme.");
        showFamily.IsEnabled = name is not null;
        WorkspacePicker.SetActionState(showFamily, name is not null,
            name is null ? "Show all eight appearances of the current theme family." : $"Show all eight appearances of {FamilyByName[name]} without changing the current draft.",
            "Custom colors do not match a named theme.");
        favorite.IsEnabled = name is not null;
        favorite.Content = name is not null && favorites.Contains(name) ? "Unfavorite current theme" : "Favorite current theme";
        bool isFavorite = name is not null && favorites.Contains(name);
        WorkspacePicker.SetActionState(favorite, name is not null,
            isFavorite ? $"Remove {name} from local favorites." : $"Add {name} to local favorites.",
            "Custom colors cannot be favorited until they match a named theme.");
        System.Windows.Automation.AutomationProperties.SetName(favorite, favorite.Content?.ToString() ?? "Favorite current theme");
        string favoriteStatus = name is null ? "Custom colors cannot be favorited until they match a named theme." :
            (isFavorite ? $"{name} is a local favorite; activate to remove it." : $"{name} is not a favorite; activate to add it locally.");
        System.Windows.Automation.AutomationProperties.SetItemStatus(favorite, favoriteStatus);
        System.Windows.Automation.AutomationProperties.SetHelpText(favorite, favoriteStatus + " Favorites are stored locally and never change the draft by themselves.");
        UpdateCopyCurrentState();
        bool customFonts = value.FontOverrides != WorkspaceFontOverrides.Empty || (name is not null &&
            value.Typography != WorkspacePreferences.Palettes.Single(palette => palette.Name == name).Colors.Typography);
        current.Text = "Current draft: " + (name ?? "Custom colors") + " · " + value.PaletteSubphase +
            (value.UsesLightControls ? " · Light controls" : " · Dark controls") +
            $" · {value.MinimumTextContrast:0.00}:1 min contrast" +
            (!value.UseThemeTypography ? " · Theme fonts off" : customFonts ? " · Custom typography" : "");
        System.Windows.Automation.AutomationProperties.SetItemStatus(current, current.Text + " Preview only; Save in workspace settings applies it and Cancel keeps accepted settings.");
        UpdateMarkers();
        UpdateSurpriseState();
    }

    /// <summary>Updates the random-preview button with enabled and disabled explanations from the current filtered set.</summary>
    private void UpdateSurpriseState()
    {
        bool hasAlternate = filtered.Any(item => item.Name != currentName);
        WorkspacePicker.SetActionState(surprise, hasAlternate,
            "Preview another matching theme; Save is still required to apply it.",
            filtered.Length == 0 ? "No matching themes are available to preview." : "No other matching theme differs from the current draft.");
    }

    /// <summary>Updates the previous-preview control from this picker's session-only preview history.</summary>
    private void UpdatePreviewBackState()
    {
        WorkspacePicker.SetActionState(previousPreview, previewBack.Count > 0,
            previewBack.Count == 0 ? "" : "Preview " + previewBack[^1].Name + " again without saving.",
            "No earlier theme preview in this picker yet.");
    }

    /// <summary>Restores the draft previewed before the current theme without saving or changing filters.</summary>
    private void PreviewPrevious()
    {
        if (previewBack.Count == 0)
            return;
        var target = previewBack[^1];
        previewBack.RemoveAt(previewBack.Count - 1);
        restoringPreview = true;
        try
        {
            PaletteChosen?.Invoke(target.Colors);
            SetFeedback("Returned to previous preview: " + target.Name);
        }
        finally { restoringPreview = false; }
        if (!Equals(currentDraft, target.Colors))
        {
            restoringPreview = true;
            try { Synchronize(target.Colors); }
            finally { restoringPreview = false; }
        }
        UpdatePreviewBackState();
    }

    /// <summary>Moves focus to the adjacent realized theme card using wrapped grid navigation.</summary>
    /// <param name="key">Arrow key direction.</param>
    /// <returns>True when focus moved to a card.</returns>
    private bool MoveCardFocus(Key key)
    {
        if (cards.Count == 0)
            return false;
        int current = cards.FindIndex(item => item.Button.IsKeyboardFocusWithin);
        if (current < 0)
            return false;
        double pitch = cards[0].Button.ActualWidth + cards[0].Button.Margin.Left + cards[0].Button.Margin.Right;
        int columns = pitch > 0 ? Math.Max(1, (int)Math.Floor(gallery.ActualWidth / pitch)) : 1;
        int step = key switch
        {
            Key.Left => -1,
            Key.Right => 1,
            Key.Up => -columns,
            Key.Down => columns,
            _ => 0
        };
        if (step == 0)
            return false;
        int target = Math.Clamp(current + step, 0, cards.Count - 1);
        if (target == current)
            return true;
        cards[target].Button.BringIntoView();
        cards[target].Button.Focus();
        return true;
    }

    /// <summary>Refreshes only realized cards without changing the draft or page.</summary>
    private void UpdateMarkers()
    {
        foreach (var card in cards)
        {
            bool selected = string.Equals(currentName, card.Name, StringComparison.Ordinal);
            bool favorite = favorites.Contains(card.Name);
            card.Marker.Text = (selected ? "Selected · " + card.Category : card.Category) + (favorite ? " · Favorite" : "");
            card.Marker.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
            System.Windows.Automation.AutomationProperties.SetName(card.Button, "Theme " + card.Name + (selected ? ", selected draft" : ""));
            System.Windows.Automation.AutomationProperties.SetHelpText(card.Button,
                (selected ? "Selected draft palette" : "Theme palette") + ": " + card.Name + " · " + card.Category + (favorite ? " · Favorite" : "") +
                ". Press Enter or Space to preview; open the context menu for compare, favorite, family and copy actions. Preview only; Save in workspace settings applies it and Cancel keeps the accepted theme.");
            System.Windows.Automation.AutomationProperties.SetItemStatus(card.Button,
                (selected ? "Selected draft" : "Not selected") + (favorite ? " · Favorite" : " · Not favorite") + " · " + card.Category);
        }
    }

    /// <summary>Updates shared picker feedback text, tooltip and accessible item status without changing the draft.</summary>
    /// <param name="message">Readable feedback for a local preview, copy, favorite or filter action.</param>
    private void SetFeedback(string message)
    {
        feedback.Text = message;
        feedback.ToolTip = message;
        System.Windows.Automation.AutomationProperties.SetItemStatus(feedback, message);
    }

    /// <summary>Updates the copy-current-summary control from the validated draft state.</summary>
    private void UpdateCopyCurrentState() =>
        WorkspacePicker.SetActionState(copyCurrent, currentDraft is { IsValid: true },
            "Copy the current draft theme summary, color roles and typography roles without applying or saving a theme.",
            "No current draft theme is available to copy.");

    /// <summary>Builds a redacted textual summary of active gallery filters and the match count.</summary>
    /// <param name="matchCount">Number of matching themes currently reported.</param>
    /// <returns>Readable filter summary with no theme colors, names or saved preferences.</returns>
    private string ActiveFilterText(int matchCount)
    {
        var parts = new List<string>();
        string query = search.Text.Trim();
        if (query.Length > 0) parts.Add("search \"" + query + "\"");
        if (categories.SelectedIndex > 0 && categories.SelectedItem is string category) parts.Add("category " + category);
        if (appearance.SelectedIndex > 0 && appearance.SelectedItem is string appearanceName) parts.Add("appearance " + appearanceName);
        if (favoritesOnly.IsChecked == true) parts.Add("favorites only");
        if (order.SelectedIndex > 0) parts.Add("sort " + (order.SelectedItem as string ?? "custom"));
        if (contrastFilter.SelectedIndex > 0) parts.Add("contrast " + (contrastFilter.SelectedItem as string ?? "filtered"));
        if (installedOnly.IsChecked == true) parts.Add("all fonts installed");
        if (fallbackFontsOnly.IsChecked == true) parts.Add("fallback fonts only");
        if (designDebtOnly.IsChecked == true) parts.Add("design backlog only");
        if (familyFilter is not null) parts.Add("family " + familyFilter);
        return parts.Count == 0
            ? $"Showing all {matchCount:N0} theme(s) · no filters applied."
            : $"Showing {matchCount:N0} theme(s) · {parts.Count} active: " + string.Join(" · ", parts) + ".";
    }

    /// <summary>Reveals the recognized draft card and moves keyboard focus to it without selecting a palette.</summary>
    private void LocateCurrent()
    {
        if (currentName is null)
            return;
        ResetFilters();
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
        if (currentName is { } name) ToggleFavorite(name);
    }

    /// <summary>Changes the exact named palette's favorite state without changing the current draft.</summary>
    private void ToggleFavorite(string name)
    {
        var draft = favorites.ToHashSet(StringComparer.Ordinal);
        if (!draft.Add(name))
            draft.Remove(name);
        try
        {
            bool added = draft.Contains(name);
            favoritesStore.SaveThemeFavorites(draft);
            favorites.Clear();
            favorites.UnionWith(draft);
            UpdateFavoritesLabel();
            if (currentDraft is { } value)
                Synchronize(value);
            if (favoritesOnly.IsChecked == true || order.SelectedIndex == 6) Filter(preservePage: true);
            else UpdateMarkers();
            SetFeedback((added ? "Added to favorites: " : "Removed from favorites: ") + name + " · " + draft.Count + " favorite(s). Favorites are local and do not change the draft by themselves.");
        }
        catch (Exception exception) { SetFeedback("Could not save favorites: " + exception.Message); }
    }

    /// <summary>Updates the favorites toggle with the current locally stored favorite count.</summary>
    private void UpdateFavoritesLabel()
    {
        favoritesOnly.Content = favorites.Count == 0 ? "Favorites only" : $"Favorites only ({favorites.Count})";
        System.Windows.Automation.AutomationProperties.SetName(favoritesOnly, favoritesOnly.Content?.ToString() ?? "Favorites only");
        string favoriteHelp = favorites.Count == 0
            ? "No local favorite themes yet. Checking this changes only the gallery view; favorites never change the draft by themselves."
            : $"Show only the {favorites.Count:N0} local favorite theme(s). Checking this changes only the gallery view; favorites never change the draft by themselves.";
        System.Windows.Automation.AutomationProperties.SetHelpText(favoritesOnly, favoriteHelp);
        System.Windows.Automation.AutomationProperties.SetItemStatus(favoritesOnly, favoriteHelp);
        favoritesOnly.ToolTip = favoriteHelp;
    }

    /// <summary>Reports whether any gallery filter or ordering differs from catalogue defaults.</summary>
    private bool HasActiveFilters() =>
        !string.IsNullOrWhiteSpace(search.Text) || categories.SelectedIndex > 0 || appearance.SelectedIndex > 0 ||
        favoritesOnly.IsChecked == true || order.SelectedIndex > 0 || contrastFilter.SelectedIndex > 0 ||
        installedOnly.IsChecked == true || fallbackFontsOnly.IsChecked == true || designDebtOnly.IsChecked == true || familyFilter is not null;

    /// <summary>Clears all filters as one operation instead of rebuilding several pages in sequence.</summary>
    private void ResetFilters()
    {
        searchDelay.Stop();
        familyFilter = null;
        updatingFilters = true;
        try
        {
            search.Clear();
            categories.SelectedIndex = 0;
            appearance.SelectedIndex = 0;
            favoritesOnly.IsChecked = false;
            order.SelectedIndex = 0;
            contrastFilter.SelectedIndex = 0;
            installedOnly.IsChecked = false;
            fallbackFontsOnly.IsChecked = false;
            designDebtOnly.IsChecked = false;
        }
        finally { updatingFilters = false; }
        Filter();
    }

    /// <summary>Shows the eight exact companions without choosing a different draft or retaining incompatible filters.</summary>
    private void BrowseFamily(string family)
    {
        searchDelay.Stop();
        updatingFilters = true;
        try
        {
            familyFilter = family;
            search.Clear();
            categories.SelectedIndex = 0;
            appearance.SelectedIndex = 0;
            favoritesOnly.IsChecked = false;
            order.SelectedIndex = 1;
            contrastFilter.SelectedIndex = 0;
            installedOnly.IsChecked = false;
            fallbackFontsOnly.IsChecked = false;
            designDebtOnly.IsChecked = false;
        }
        finally { updatingFilters = false; }
        Filter();
        FocusFirstCard();
    }

    /// <summary>Filters catalogue data, not hundreds of live controls. The accepted draft is unchanged.</summary>
    private void Filter(bool preservePage = false)
    {
        if (updatingFilters) return;
        searchDelay.Stop();
        string? category = categories.SelectedIndex > 0 ? categories.SelectedItem as string : null;
        string? appearanceFilter = appearance.SelectedIndex > 0 ? appearance.SelectedItem as string : null;
        double minimum = contrastFilter.SelectedIndex switch { 1 => 5, 2 => 7, 3 => 10, _ => 4.5 };
        string query = search.Text;
        clearFamily.IsEnabled = familyFilter is not null;
        WorkspacePicker.SetActionState(clearFamily, familyFilter is not null,
            familyFilter is null ? "Clear the theme family filter and return to the full catalogue." : $"Clear the {familyFilter} family filter and return to the full catalogue.",
            "No theme family filter is active.");
        familySummary.Text = familyFilter is null ? $"{NamedFamilyCount} named families · eight appearances each · {WorkspacePreferences.LegacyThemeCompanionCount} historical companions awaiting individual design" : "Theme family: " + familyFilter + " · all eight appearances available";
        var matches = WorkspacePreferences.Palettes.Where(palette =>
            (familyFilter is null || FamilyByName[palette.Name] == familyFilter) &&
            (category is null || string.Equals(category, palette.Category, StringComparison.OrdinalIgnoreCase)) &&
            palette.Colors.MatchesAppearance(appearanceFilter) && contrastByName[palette.Name] >= minimum &&
            (favoritesOnly.IsChecked != true || favorites.Contains(palette.Name)) &&
            (installedOnly.IsChecked != true || AllFontsInstalled(palette.Colors.Typography)) &&
            (fallbackFontsOnly.IsChecked != true || !AllFontsInstalled(palette.Colors.Typography)) &&
            (designDebtOnly.IsChecked != true || WorkspacePreferences.IsLegacyThemeCompanion(palette.Name)) &&
            (string.IsNullOrWhiteSpace(query) || FocusCompanion.ResourceSearchMatches(SearchTextByName[palette.Name], query)));
        var next = (order.SelectedIndex switch
        {
            1 => matches.OrderBy(palette => palette.Name, StringComparer.OrdinalIgnoreCase),
            2 => matches.OrderBy(palette => palette.Colors.PaletteBrightness).ThenBy(palette => palette.Name, StringComparer.OrdinalIgnoreCase),
            3 => matches.OrderByDescending(palette => palette.Colors.PaletteBrightness).ThenBy(palette => palette.Name, StringComparer.OrdinalIgnoreCase),
            4 => matches.OrderByDescending(palette => contrastByName[palette.Name]).ThenBy(palette => palette.Name, StringComparer.OrdinalIgnoreCase),
            5 => matches.Reverse(),
            6 => matches.OrderByDescending(palette => favorites.Contains(palette.Name)).ThenBy(palette => palette.Name, StringComparer.OrdinalIgnoreCase),
            7 => matches.OrderBy(palette => palette.Colors.Typography.Heading, StringComparer.OrdinalIgnoreCase).ThenBy(palette => palette.Name, StringComparer.OrdinalIgnoreCase),
            8 => matches.OrderBy(palette => Math.Abs(palette.Colors.PaletteBrightness - (currentDraft?.PaletteBrightness ?? 0.5))).ThenBy(palette => palette.Name, StringComparer.OrdinalIgnoreCase),
            _ => matches
        }).ToArray();
        filterSummary.Text = next.Length == 0 ? "No matching phases." : string.Join(" · ", next.GroupBy(item => item.Colors.PaletteSubphase).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => $"{group.Key}: {group.Count()}"));
        System.Windows.Automation.AutomationProperties.SetItemStatus(filterSummary, filterSummary.Text);
        bool activeFilters = HasActiveFilters();
        filtersPanel.Header = activeFilters ? "Filter and sort gallery · Active" : "Filter and sort gallery";
        clearFamily.Visibility = familyFilter is null ? Visibility.Collapsed : Visibility.Visible;
        activeFilterSummary.Text = ActiveFilterText(next.Length);
        System.Windows.Automation.AutomationProperties.SetItemStatus(activeFilterSummary, activeFilterSummary.Text);
        System.Windows.Automation.AutomationProperties.SetHelpText(familySummary, familySummary.Text + " View-only description; it never applies or saves a palette.");
        System.Windows.Automation.AutomationProperties.SetItemStatus(familySummary, familySummary.Text);
        WorkspacePicker.SetActionState(copyFilters, activeFilters,
            "Copy the active search, filter and sort settings and match count without colors or saved preferences.",
            "No filters or search text are active to copy.");
        copyFilters.ToolTip = activeFilters ? "Copy active theme filter settings and match counts." : "No filters or search text are active to copy.";
        if (clearAllFilters is not null)
        {
            clearAllFilters.IsEnabled = activeFilters;
            string clearHelp = activeFilters ? "Clear the search, filters and ordering and return to the full catalogue." : "No filters are active; the full catalogue is showing.";
            clearAllFilters.ToolTip = clearHelp;
            System.Windows.Automation.AutomationProperties.SetName(clearAllFilters, "Clear filters");
            System.Windows.Automation.AutomationProperties.SetHelpText(clearAllFilters,
                clearHelp + " This changes the gallery view only; the draft and saved settings stay unchanged.");
        }
        if (filtered.SequenceEqual(next) && (cards.Count > 0 || results.Text.Length > 0)) { UpdateMarkers(); return; }
        filtered = next;
        if (!preservePage) page = 0;
        RenderPage();
    }

    /// <summary>Searches all theme identity, typography and color roles.</summary>
    private static string SearchableTheme(string name, string category, WorkspacePreferences colors) =>
        string.Join(" ", name, category, colors.PalettePhase, colors.PaletteSubphase, colors.PaletteAppearance, colors.Typography.Interface,
            colors.Typography.Heading, colors.Typography.Source, colors.Typography.Prose, colors.Typography.Code,
            colors.Background, colors.Toolbar, colors.Selection, colors.TextColor, colors.Accent, colors.Separator);

    /// <summary>Resolves installed font status once per distinct family during the gallery lifetime.</summary>
    private bool AllFontsInstalled(WorkspaceTypography typography)
    {
        foreach (string family in new[] { typography.Interface, typography.Heading, typography.Source, typography.Prose, typography.Code })
        {
            if (!fontAvailability.TryGetValue(family, out bool installed))
                fontAvailability[family] = installed = WorkspaceFonts.IsInstalled(family);
            if (!installed) return false;
        }
        return true;
    }

    /// <summary>Previews a filtered palette without saving preferences or changing filters.</summary>
    private void PreviewRandomMatch()
    {
        if (searchDelay.IsEnabled) Filter();
        var candidates = filtered.Where(item => item.Name != currentName).ToArray();
        if (candidates.Length == 0) return;
        var chosen = candidates[Random.Shared.Next(candidates.Length)];
        page = WorkspacePreferences.ThemePageFor(Array.FindIndex(filtered, item => item.Name == chosen.Name));
        RenderPage();
        PaletteChosen?.Invoke(chosen.Colors);
        var card = cards.FirstOrDefault(item => item.Name == chosen.Name).Button;
        card?.BringIntoView();
        card?.Focus();
    }

    /// <summary>Comparison reference scoped to this open picker.</summary>
    private (string Name, WorkspacePreferences Colors)? comparison;

    /// <summary>Compares requested theme roles without modifying the settings draft until explicit preview.</summary>
    /// <param name="name">Candidate palette name.</param>
    /// <param name="candidate">Selected gallery entry.</param>
    private void CompareTheme(string name, WorkspacePreferences candidate)
    {
        var reference = comparison ?? (Name: currentName ?? "Custom draft", Colors: currentDraft ?? candidate);
        var other = (Name: name, Colors: candidate);
        var dialog = new Window { Title = "Compare themes", Width = 820, Height = 640, MinWidth = 320 };
        var body = new StackPanel();
        var options = new WrapPanel();
        var role = new ComboBox { ItemsSource = new[] { "Prose", "Interface", "Heading", "Source", "Code" }, SelectedIndex = Math.Clamp(compareRoleIndex, 0, 4) };
        var size = new ComboBox { ItemsSource = new[] { 14, 16, 20, 24, 32 }, SelectedIndex = Math.Clamp(compareSizeIndex, 0, 4) };
        var differences = new CheckBox { Content = "Changed roles only", IsChecked = compareDifferencesOnly, Margin = new Thickness(8, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(role, "Comparison font role");
        System.Windows.Automation.AutomationProperties.SetHelpText(role, "Choose the typography role shown in both comparison samples. View-only.");
        role.ToolTip = "Choose the typography role shown in both samples; does not change the draft.";
        System.Windows.Automation.AutomationProperties.SetName(size, "Comparison sample size");
        System.Windows.Automation.AutomationProperties.SetHelpText(size, "Choose the sample text size only. It does not change saved workspace typography.");
        size.ToolTip = "Sample text size only; saved typography stays unchanged.";
        System.Windows.Automation.AutomationProperties.SetName(differences, "Changed roles only");
        System.Windows.Automation.AutomationProperties.SetHelpText(differences, "When checked, the report lists only color and font roles that differ between the two themes.");
        differences.ToolTip = "Show only color and typography roles that differ.";
        options.Children.Add(new Label { Content = "Font role", Target = role });
        options.Children.Add(role);
        options.Children.Add(new Label { Content = "Sample size", Target = size });
        options.Children.Add(size);
        options.Children.Add(differences);
        body.Children.Add(options);
        const string example = "Chapter 3 · Il1 O0  —  “Where next?”";
        var sample = new TextBox { Text = compareSample ?? example, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true,
            MaxLines = 4, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        System.Windows.Automation.AutomationProperties.SetName(sample, "Local comparison sample text");
        System.Windows.Automation.AutomationProperties.SetHelpText(sample, "Local sample text for previewing font roles. It is never saved, sent or applied to the workspace.");
        sample.ToolTip = "Local sample text only; never saved or sent anywhere.";
        body.Children.Add(new Label { Content = "Local sample text", Target = sample });
        body.Children.Add(sample);
        var cardsPanel = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(cardsPanel, "Theme comparison samples");
        System.Windows.Automation.AutomationProperties.SetHelpText(cardsPanel, "Shows two read-only sample cards rendered with each theme's literal colors and requested fonts. High contrast keeps system colors. Nothing is saved, applied or fetched; choose Preview first or Preview second to preview a draft.");
        cardsPanel.ToolTip = "Read-only comparison samples. Preview choices require Save in workspace settings.";
        var report = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(report, "Theme comparison report");
        System.Windows.Automation.AutomationProperties.SetHelpText(report, "Lists role values and minimum contrast difference between the reference and candidate theme. Updated as options change; never saves a theme.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(report, System.Windows.Automation.AutomationLiveSetting.Polite);
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(message, "Theme comparison status");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(message, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(cardsPanel);
        body.Children.Add(report);
        body.Children.Add(message);
        string[] Fonts(WorkspacePreferences p) => new[] { p.Typography.Prose, p.Typography.Interface, p.Typography.Heading,
            p.Typography.Source, p.Typography.Code };
        string[] Roles(WorkspacePreferences p) => new[] { p.Background, p.Toolbar, p.Selection, p.TextColor, p.Accent, p.Separator }
            .Concat(Fonts(p)).ToArray();
        void Render()
        {
            if (role.SelectedIndex < 0 || size.SelectedItem is not int points) return;
            cardsPanel.Children.Clear();
            foreach (var entry in new[] { reference, other })
            {
                var p = entry.Colors;
                var card = new StackPanel { Width = Math.Min(342, Math.Max(160, body.ActualWidth - 16)), Margin = new Thickness(4) };
                cardsPanel.Children.Add(card);
                string font = Fonts(p)[role.SelectedIndex];
                card.Children.Add(new TextBlock { Text = $"{entry.Name}\n{p.PaletteSubphase} · {p.MinimumTextContrast:F2}:1 minimum\n{font}" +
                    (WorkspaceFonts.IsInstalled(font) ? "" : " · fallback in use"), TextWrapping = TextWrapping.Wrap });
                foreach (var pair in new[] { ("Page", p.Background), ("Toolbar", p.Toolbar), ("Selection", p.Selection) })
                {
                    var line = new TextBlock { TextWrapping = TextWrapping.Wrap, Padding = new Thickness(6), FontSize = points,
                        FontFamily = WorkspaceFonts.Resolve(font) };
                    var label = new System.Windows.Documents.Run(pair.Item1 + " · ");
                    if (!SystemParameters.HighContrast)
                    {
                        line.Background = Brush(pair.Item2);
                        line.Foreground = Brush(p.TextColor);
                        label.Foreground = Brush(p.Accent);
                    }
                    line.Inlines.Add(label);
                    line.Inlines.Add(new System.Windows.Documents.Run(sample.Text));
                    card.Children.Add(line);
                }
            }
            string[] labels = { "Background", "Toolbar", "Selection", "Text", "Accent", "Separator", "Prose", "Interface", "Heading", "Source", "Code" };
            var left = Roles(reference.Colors);
            var right = Roles(other.Colors);
            double delta = other.Colors.MinimumTextContrast - reference.Colors.MinimumTextContrast;
            report.Text = $"{reference.Name} → {other.Name} · Minimum contrast change {delta:+0.00;-0.00;0.00}\n" +
                string.Join(Environment.NewLine, Enumerable.Range(0, labels.Length)
                    .Where(i => differences.IsChecked != true || left[i] != right[i])
                    .Select(i => $"{labels[i]} · {left[i]} → {right[i]}").DefaultIfEmpty("All roles match."));
            System.Windows.Automation.AutomationProperties.SetItemStatus(report, $"Read-only comparison of {reference.Name} and {other.Name}. Preview choices change only the draft; Close keeps the current draft.");
        }
        void SetComparisonMessage(string value)
        {
            message.Text = value;
            message.ToolTip = value + " Preview choices affect only the draft; Close keeps the current draft.";
            System.Windows.Automation.AutomationProperties.SetHelpText(message, message.ToolTip.ToString());
            System.Windows.Automation.AutomationProperties.SetItemStatus(message, value);
        }
        string comparisonBoundary = "Read-only comparison. Preview choices affect only the draft; Close keeps the current draft. Copy and reset actions never save settings.";
        System.Windows.Automation.AutomationProperties.SetHelpText(message, comparisonBoundary);
        System.Windows.Automation.AutomationProperties.SetItemStatus(message, "Comparison ready.");
        System.Windows.Automation.AutomationProperties.SetItemStatus(role, "Font role affects only the sample display.");
        System.Windows.Automation.AutomationProperties.SetItemStatus(size, "Sample size affects only the sample display.");
        System.Windows.Automation.AutomationProperties.SetItemStatus(differences, "When checked, only differing color and font roles are listed.");
        System.Windows.Automation.AutomationProperties.SetItemStatus(sample, "Local sample text; never saved, sent or applied to the workspace.");
        var tools = new WrapPanel();
        body.Children.Add(tools);
        var swapSides = WorkspacePicker.Action(tools, "Swap sides", "Refresh", () => { (reference, other) = (other, reference); Render(); SetComparisonMessage("Swapped comparison sides. Nothing was saved or applied."); });
        System.Windows.Automation.AutomationProperties.SetName(swapSides, "Swap comparison reference and candidate");
        System.Windows.Automation.AutomationProperties.SetHelpText(swapSides, "Swaps the two read-only comparison samples without saving or applying a theme.");
        swapSides.ToolTip = "Swap the comparison sides without saving.";
        var copyComparison = WorkspacePicker.Action(tools, "Copy comparison", "Copy", () => WorkspacePicker.CopyText(report.Text, value => SetComparisonMessage(value)));
        System.Windows.Automation.AutomationProperties.SetName(copyComparison, "Copy theme comparison report");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyComparison, "Copies the read-only role and contrast comparison report without saving or applying a theme.");
        copyComparison.ToolTip = "Copy the read-only comparison report.";
        var resetSample = WorkspacePicker.Action(tools, "Reset sample", "Refresh", () =>
        {
            compareRoleIndex = 0;
            compareSizeIndex = 1;
            compareDifferencesOnly = false;
            compareSample = example;
            role.SelectedIndex = 0;
            size.SelectedIndex = 1;
            differences.IsChecked = false;
            sample.Text = example;
            Render();
            SetComparisonMessage("Sample text, role, size and filters reset for this comparison. Nothing was saved or applied.");
        });
        System.Windows.Automation.AutomationProperties.SetName(resetSample, "Reset comparison sample options");
        System.Windows.Automation.AutomationProperties.SetHelpText(resetSample, "Restores only the local comparison sample text, role, size and changed-roles filter; nothing is saved or applied.");
        resetSample.ToolTip = "Reset only the comparison sample; nothing is saved or applied.";
        var actions = WorkspaceDialog.Actions();
        WorkspacePreferences? chosen = null;
        var previewFirst = WorkspacePicker.Action(actions, "Preview first", "Appearance", () => { chosen = reference.Colors; dialog.DialogResult = true; });
        System.Windows.Automation.AutomationProperties.SetName(previewFirst, "Preview first comparison theme in draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewFirst, "Previews the first comparison theme in the draft only; Save in workspace settings is still required to apply it.");
        previewFirst.ToolTip = "Preview the first comparison theme in the draft only.";
        var previewSecond = WorkspacePicker.Action(actions, "Preview second", "Appearance", () => { chosen = other.Colors; dialog.DialogResult = true; });
        System.Windows.Automation.AutomationProperties.SetName(previewSecond, "Preview second comparison theme in draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewSecond, "Previews the second comparison theme in the draft only; Save in workspace settings is still required to apply it.");
        previewSecond.ToolTip = "Preview the second comparison theme in the draft only.";
        var closeComparison = WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false);
        closeComparison.IsCancel = true;
        System.Windows.Automation.AutomationProperties.SetName(closeComparison, "Close comparison without previewing");
        System.Windows.Automation.AutomationProperties.SetHelpText(closeComparison, "Closes the comparison dialog without changing the current draft. Escape has the same effect.");
        closeComparison.ToolTip = "Close the comparison without changing the draft (Escape).";
        sample.TextChanged += (_, _) => { compareSample = sample.Text; Render(); };
        role.SelectionChanged += (_, _) => { compareRoleIndex = Math.Max(0, role.SelectedIndex); Render(); };
        size.SelectionChanged += (_, _) => { compareSizeIndex = Math.Max(0, size.SelectedIndex); Render(); };
        differences.Click += (_, _) => { compareDifferencesOnly = differences.IsChecked == true; Render(); };
        body.SizeChanged += (_, args) => { if (args.WidthChanged) Render(); };
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Compare themes", "Appearance",
            "Samples use requested theme fonts. High contrast keeps system colors. Preview changes only the draft."), body, actions);
        Render();
        if (WorkspaceDialog.Show(dialog, Window.GetWindow(this)) == true && chosen is not null) PaletteChosen?.Invoke(chosen);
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
            var card = CreateCard(palette.Name, palette.Category, palette.Colors, detailedCards.IsChecked == true, out TextBlock marker);
            card.ToolTip = palette.Name + " · Alt+V changes the current draft appearance. Right-click for other variants.";
            card.Click += (_, _) => PaletteChosen?.Invoke(palette.Colors);
            var menu = new ContextMenu();
            menu.Items.Add(new MenuItem { Header = "Theme actions", IsEnabled = false });
            card.ContextMenu = menu;
            menu.Opened += (_, _) =>
            {
                menu.Items.Clear();
                WorkspacePicker.MenuAction(menu, "Preview this theme", () => PaletteChosen?.Invoke(palette.Colors), glyph: "Appearance");
                WorkspacePicker.MenuAction(menu, favorites.Contains(palette.Name) ? "Remove from favorites" : "Add to favorites", () => ToggleFavorite(palette.Name), glyph: "Check");
                var variants = WorkspacePicker.MenuGroup(menu, "Preview another appearance", "Appearance");
                foreach (string label in ThemeVariants.Appearances)
                    if (ThemeVariants.Find(FamilyByName[palette.Name], label) is { } sibling)
                        WorkspacePicker.MenuAction(variants, label, () => PaletteChosen?.Invoke(sibling));
                WorkspacePicker.MenuAction(menu, "Use as comparison reference", () =>
                {
                    comparison = (palette.Name, palette.Colors);
                    SetFeedback("Comparing against " + palette.Name + " until the picker closes or you clear it.");
                }, glyph: "Check");
                WorkspacePicker.MenuAction(menu, "Compare with " + (comparison?.Name ?? "current draft") + "…",
                    () => CompareTheme(palette.Name, palette.Colors), comparison is not null || currentDraft is { IsValid: true }, "Appearance");
                WorkspacePicker.MenuAction(menu, "Clear comparison reference", () =>
                {
                    comparison = null;
                    SetFeedback("Comparison uses the current draft.");
                }, comparison is not null, "Close");
                menu.Items.Add(new Separator());
                WorkspacePicker.MenuAction(menu, "Copy typography roles", () => WorkspacePicker.CopyText($"Interface: {palette.Colors.Typography.Interface}\nHeading: {palette.Colors.Typography.Heading}\nSource: {palette.Colors.Typography.Source}\nProse: {palette.Colors.Typography.Prose}\nCode: {palette.Colors.Typography.Code}", message => SetFeedback(message)), glyph: "Copy");
                WorkspacePicker.MenuAction(menu, "All phases of this theme", () => BrowseFamily(FamilyByName[palette.Name]), glyph: "Search");
                WorkspacePicker.MenuAction(menu, "Browse this collection", () => { familyFilter = null; categories.SelectedItem = palette.Category; Filter(); }, glyph: "Search");
                WorkspacePicker.MenuAction(menu, "Copy theme name", () => WorkspacePicker.CopyText(palette.Name, message => SetFeedback(message)), glyph: "Copy");
                WorkspacePicker.MenuAction(menu, "Copy palette colors", () =>
                    WorkspacePicker.CopyText($"Background: {palette.Colors.Background}\\nToolbar: {palette.Colors.Toolbar}\\nSelection: {palette.Colors.Selection}\\nText: {palette.Colors.TextColor}\\nAccent: {palette.Colors.Accent}\\nSeparator: {palette.Colors.Separator}".Replace("\\n", Environment.NewLine), message => SetFeedback(message)), glyph: "Copy");
            };
            cards.Add((palette.Name, detailedCards.IsChecked != true ? ThemeVariants.Label(palette.Colors) :
                palette.Category + " · " + palette.Colors.PaletteSubphase +
                (palette.Colors.UsesLightControls ? " · Light controls" : " · Dark controls"), card, marker));
            gallery.Children.Add(card);
        }
        bool hasPreviousPage = page > 0;
        bool hasNextPage = page < lastPage;
        string noPagesReason = filtered.Length == 0 ? "No matching themes to page through." : "";
        string firstReason = noPagesReason.Length > 0 ? noPagesReason : "Already on the first page.";
        string lastReason = noPagesReason.Length > 0 ? noPagesReason : "Already on the last page.";
        WorkspacePicker.SetActionState(firstPage, hasPreviousPage, "First page (Ctrl+Home)", hasPreviousPage ? "" : firstReason);
        WorkspacePicker.SetActionState(previousPage, hasPreviousPage, "Previous page (Ctrl+PageUp)", hasPreviousPage ? "" : firstReason);
        WorkspacePicker.SetActionState(nextPage, hasNextPage, "Next page (Ctrl+PageDown)", hasNextPage ? "" : lastReason);
        WorkspacePicker.SetActionState(finalPage, hasNextPage, "Last page (Ctrl+End)", hasNextPage ? "" : lastReason);
        WorkspacePicker.SetActionState(bottomPrevious, hasPreviousPage, "Previous page (Ctrl+PageUp)", hasPreviousPage ? "" : firstReason);
        WorkspacePicker.SetActionState(bottomNext, hasNextPage, "Next page (Ctrl+PageDown)", hasNextPage ? "" : lastReason);
        bottomPageLabel.Text = pageLabel.Text = filtered.Length == 0 ? "No pages" : $"Page {page + 1} of {lastPage + 1}";
        updatingPages = true;
        try
        {
            jump.ItemsSource = filtered.Length == 0 ? Array.Empty<string>() :
                Enumerable.Range(1, lastPage + 1).Select(number => $"Page {number}").ToArray();
            jump.SelectedIndex = filtered.Length == 0 ? -1 : page;
            jump.IsEnabled = lastPage > 0;
            jump.ToolTip = filtered.Length == 0 ? "No matching themes to page through." : lastPage == 0 ? "All matching themes fit on one page." : "Jump directly to a theme page.";
            System.Windows.Automation.AutomationProperties.SetHelpText(jump, jump.ToolTip.ToString());
        }
        finally { updatingPages = false; }
        string emptyMessage = filtered.Length == 0 ?
            (favoritesOnly.IsChecked == true && favorites.Count == 0
                ? "No favorite themes yet. Add one from a theme menu or with Favorite current theme."
                : familyFilter is not null
                    ? $"No themes in {familyFilter} match the current filters."
                    : "No matching themes. Change the search or category, or use Clear filters.") :
            $"{filtered.Length} of {WorkspacePreferences.Palettes.Count} presets · Showing {page * WorkspacePreferences.ThemePageSize + 1}–{Math.Min(filtered.Length, (page + 1) * WorkspacePreferences.ThemePageSize)}";
        results.Text = emptyMessage;
        System.Windows.Automation.AutomationProperties.SetItemStatus(results, emptyMessage);
        pageLabel.ToolTip = pageLabel.Text; bottomPageLabel.ToolTip = bottomPageLabel.Text;
        System.Windows.Automation.AutomationProperties.SetItemStatus(pageLabel, pageLabel.Text + " Page changes never preview, apply or save a theme.");
        System.Windows.Automation.AutomationProperties.SetItemStatus(bottomPageLabel, bottomPageLabel.Text + " Page changes never preview, apply or save a theme.");
        bool canCopyPage = filtered.Length > 0 && cards.Count > 0;
        WorkspacePicker.SetActionState(copyPage, canCopyPage,
            "Copy the current page range and visible theme names without colors or saved preferences.",
            filtered.Length == 0 ? "No matching themes are available to summarize." : "No visible themes are present on this page to summarize.");
        System.Windows.Automation.AutomationProperties.SetItemStatus(copyPage, canCopyPage ? $"Copy visible page summary · {cards.Count:N0} visible theme(s)." : "No visible page themes to copy.");
        search.ToolTip = $"Search theme names, collections, font families, appearance phases or hex colors. {filtered.Length:N0} of {WorkspacePreferences.Palettes.Count:N0} presets match. Ctrl+F focuses; Escape clears; Enter or Down moves to results.";
        System.Windows.Automation.AutomationProperties.SetHelpText(search, search.ToolTip.ToString());
        System.Windows.Automation.AutomationProperties.SetItemStatus(gallery,
            filtered.Length == 0 ? "No matching theme cards." : $"Page {page + 1} of {lastPage + 1} · {cards.Count} visible card(s) · {filtered.Length} matching theme(s).");
        UpdateMarkers();
        UpdateSurpriseState();
        string galleryHelp = cards.Count == 0
            ? "No theme cards are visible. Adjust filters or search, or use Clear filters."
            : $"Page {page + 1} of {lastPage + 1} with {cards.Count} visible theme card(s). Use arrow keys to move between cards, Home or End for page edges, Ctrl+PageUp or Ctrl+PageDown for pages, and Enter to preview the focused card.";
        System.Windows.Automation.AutomationProperties.SetHelpText(gallery, galleryHelp);
    }

    /// <summary>Creates a native keyboard-operable button with six literal color swatches and a sample toolbar.</summary>
    /// <param name="name">Preset name.</param>
    /// <param name="category">Color family.</param>
    /// <param name="palette">Validated preset colors.</param>
    /// <param name="detailed">True to include additional tab, progress, checklist and Markdown source samples.</param>
    /// <param name="marker">Current selection or category label.</param>
    /// <returns>Selectable palette card.</returns>
    private static Button CreateCard(string name, string category, WorkspacePreferences palette, bool detailed, out TextBlock marker)
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = detailed ? name : FamilyByName[name], FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        marker = new TextBlock { Text = category + " · " + (palette.UsesLightControls ? "Light controls" : "Dark controls"), FontSize = 12, Margin = new Thickness(0, 2, 0, 6), TextWrapping = TextWrapping.Wrap };
        body.Children.Add(marker);
        if (detailed && WorkspacePreferences.IsLegacyThemeCompanion(name))
            body.Children.Add(new TextBlock { Text = "Historical companion", TextWrapping = TextWrapping.Wrap, FontSize = 11 });
        var sample = new StackPanel { Background = Brush(palette.Background) };
        var toolbar = new Border { Background = Brush(palette.Toolbar), Padding = new Thickness(4), Child = new TextBlock
        {
            Text = "Task home", FontFamily = WorkspaceFonts.Resolve(palette.Typography.Interface), FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = Brush(palette.Accent), Background = Brush(palette.Selection), Padding = new Thickness(3, 1, 3, 1)
        } };
        sample.Children.Add(toolbar);
        if (detailed)
        {
            var tabs = new WrapPanel { Background = Brush(palette.Toolbar), Margin = new Thickness(0, 0, 0, 3) };
            foreach (string label in new[] { "Overview", "Notebook", "Sources" })
                tabs.Children.Add(new Border { Background = Brush(label == "Notebook" ? palette.Selection : palette.Toolbar),
                    BorderBrush = Brush(label == "Notebook" ? palette.Accent : palette.Separator), BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(4, 2, 4, 2), Child = new TextBlock { Text = label, FontSize = 11,
                        FontFamily = WorkspaceFonts.Resolve(palette.Typography.Interface), Foreground = Brush(palette.TextColor) } });
            sample.Children.Add(tabs);
        }
        sample.Children.Add(new TextBlock { Text = "Focus session", FontFamily = WorkspaceFonts.Resolve(palette.Typography.Heading), FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Foreground = Brush(palette.TextColor), Margin = new Thickness(5, 4, 5, 0) });
        if (detailed)
        {
            var progress = new Grid { Height = 5, Background = Brush(palette.Selection), Margin = new Thickness(5, 3, 5, 5) };
            progress.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            progress.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
            progress.Children.Add(new Border { Background = Brush(palette.Accent) });
            sample.Children.Add(progress);
            sample.Children.Add(new Border { Background = Brush(palette.Selection), Margin = new Thickness(5, 0, 5, 4), Padding = new Thickness(5, 3, 5, 3),
                Child = new TextBlock { Text = "✓ Read sources   ·   Next: Draft", TextWrapping = TextWrapping.Wrap, FontSize = 11,
                    FontFamily = WorkspaceFonts.Resolve(palette.Typography.Interface), Foreground = Brush(palette.TextColor) } });
            sample.Children.Add(new TextBlock { Text = "**Markdown source**", FontSize = 12, TextWrapping = TextWrapping.Wrap,
                FontFamily = WorkspaceFonts.Resolve(palette.Typography.Source, "Consolas"), Foreground = Brush(palette.TextColor), Margin = new Thickness(5, 0, 5, 3) });
        }
        sample.Children.Add(new TextBlock { Text = "A page of notes", FontFamily = WorkspaceFonts.Resolve(palette.Typography.Prose), FontSize = 14, TextWrapping = TextWrapping.Wrap, Foreground = Brush(palette.TextColor), Margin = new Thickness(5, 0, 5, 0) });
        if (detailed)
            sample.Children.Add(new TextBlock { Text = "var note = 1;", FontFamily = WorkspaceFonts.Resolve(palette.Typography.Code, "Consolas"), FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = Brush(palette.Accent), Margin = new Thickness(5, 0, 5, 4) });
        if (detailed)
            body.Children.Add(new TextBlock { Text = palette.Typography.Heading + " / " + palette.Typography.Prose,
            FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        string[] missing = new[] { palette.Typography.Interface, palette.Typography.Heading, palette.Typography.Source,
            palette.Typography.Prose, palette.Typography.Code }.Distinct().Where(family => !WorkspaceFonts.IsInstalled(family)).ToArray();
        if (missing.Length > 0)
            body.Children.Add(new TextBlock { Text = "Local font fallback", FontSize = 12, TextWrapping = TextWrapping.Wrap,
                ToolTip = "Not installed: " + string.Join(", ", missing) });
        body.Children.Add(new Border { Child = sample, BorderBrush = Brush(palette.Separator), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3) });
        if (detailed)
            body.Children.Add(new TextBlock { Text = $"UI: {palette.Typography.Interface} · Source: {palette.Typography.Source}\nCode: {palette.Typography.Code}",
                FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        var swatches = new UniformGrid { Rows = 1, Columns = 6, Height = 15, Margin = new Thickness(0, 5, 0, 0) };
        foreach (var (role, color) in new[] { ("Background", palette.Background), ("Toolbar", palette.Toolbar), ("Selection", palette.Selection),
            ("Text", palette.TextColor), ("Accent", palette.Accent), ("Separator", palette.Separator) })
        {
            swatches.Children.Add(new Border { Background = Brush(color), ToolTip = role + ": " + color });
        }
        body.Children.Add(swatches);
        body.Children.Add(new TextBlock { Text = $"{palette.MinimumTextContrast:0.00}:1 min. text contrast", FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
        var button = new Button { Content = body, Width = detailed ? 238 : 190, Padding = new Thickness(8), Margin = new Thickness(0, 0, 6, 6),
            HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top };
        System.Windows.Automation.AutomationProperties.SetName(button, name);
        System.Windows.Automation.AutomationProperties.SetHelpText(button, "Preview " + name + " (" + category + ", " + palette.PaletteSubphase + "). Press Enter or Space to preview the draft, or open the context menu for compare, favorite, family and copy actions. Preview only; Save in workspace settings applies it and Cancel keeps the accepted theme.");
        button.ToolTip = "Preview " + name + " · Save in workspace settings to apply.";
        return button;
    }

    /// <summary>Creates a brush from a validated preset color.</summary>
    /// <param name="color">Opaque RGB hex value.</param>
    /// <returns>Literal sample brush.</returns>
    private static SolidColorBrush Brush(string color) => new((Color)ColorConverter.ConvertFromString(color));
}
