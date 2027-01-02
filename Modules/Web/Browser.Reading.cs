using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Storage;
using Lockdown_and_Focus.Web;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

public partial class Browser
{
    private static readonly FocusLocalStore profileStore = new();
    private static BrowserSiteProfile[]? savedProfiles;
    private static string? profilesLoadError;
    private BrowserReadingSettings tabReading = new();
    private readonly Dictionary<string, BrowserReadingSettings> siteReading = new(StringComparer.OrdinalIgnoreCase);
    private DispatcherTimer? appearanceTimer;
    private (BrowserAppearance Appearance, BrowserReadingSettings Reading, bool Dark, bool Light)? appliedAppearance;

    /// <summary>Loads an explicit preference catalogue once, leaving corrupt files untouched.</summary>
    private static void LoadWebsiteProfiles()
    {
        if (savedProfiles is not null) return;
        try { savedProfiles = profileStore.LoadBrowserSiteProfiles(); }
        catch (Exception exception) { savedProfiles = Array.Empty<BrowserSiteProfile>(); profilesLoadError = exception.Message; }
    }

    private static BrowserSiteProfile? FindSavedProfile(string site) =>
        savedProfiles?.FirstOrDefault(item => string.Equals(item.Origin, site, StringComparison.OrdinalIgnoreCase));

    private BrowserReadingSettings EffectiveReading => BrowserAppearance.SiteKey(Address.Text) is { } site ?
        siteReading.TryGetValue(site, out var value) ? value : FindSavedProfile(site)?.Reading ?? tabReading : tabReading;

    /// <summary>Checks local schedule and explicitly changed saved profiles without reloading or recording page visits.</summary>
    private void StartAppearanceTimer()
    {
        appearanceTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        appearanceTimer.Tick += async (_, _) =>
        {
            if (disposed || changingDark || visibleNavigationId is not null || appearanceGate.CurrentCount == 0) return;
            var a = EffectiveAppearance.Normalize();
            var r = EffectiveReading.Normalize();
            bool dark = a.IsDarkAt(DateTime.Now.Hour) && !SystemParameters.HighContrast;
            bool light = !dark && a.LightAdjustments && !SystemParameters.HighContrast;
            if (appliedAppearance == (a, r, dark, light)) return;
            RefreshAppearanceControls();
            await ApplyDarkMode();
        };
        appearanceTimer.Start();
    }

    /// <summary>Opens reading preferences for the standard Document tab without changing the page until Apply.</summary>
    private async void ReadingOptions_Click(object sender, RoutedEventArgs e) => await ShowReadingOptionsAsync(0);

    /// <summary>Edits independent reading preferences without touching the page until Apply is chosen.</summary>
    /// <param name="initialTab">Zero-based reading section to select; 3 opens Accessibility for the reading ruler.</param>
    private async Task ShowReadingOptionsAsync(int initialTab)
    {
        if (disposed || Browse.CoreWebView2 is null) return;
        string? site = BrowserAppearance.SiteKey(Address.Text);
        var current = EffectiveReading.Normalize();
        var dialog = new Window { Title = "Website accessibility", Width = 660, Height = 570, MinWidth = 360, MinHeight = 310 };
        var tabs = WorkspaceDesign.Navigation();
        System.Windows.Automation.AutomationProperties.SetName(tabs, "Website accessibility sections");
        var documentPanel = new StackPanel();
        var codePanel = new StackPanel();
        var headingPanel = new StackPanel();
        var visibilityPanel = new StackPanel();
        var body = documentPanel;
        tabs.Items.Add(WorkspaceDialog.Page("Document", "Note", documentPanel));
        tabs.Items.Add(WorkspaceDialog.Page("Code", "Code", codePanel));
        tabs.Items.Add(WorkspaceDialog.Page("Headings", "Heading", headingPanel));
        tabs.Items.Add(WorkspaceDialog.Page("Accessibility", "Appearance", visibilityPanel));
        void Heading(string label) => body.Children.Add(new TextBlock { Text = label, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 4) });
        var families = new[] { "Website default" }.Concat(Fonts.SystemFontFamilies.Select(font => font.Source)
            .Where(name => BrowserReadingSettings.SafeFont(name).Length > 0).Distinct().OrderBy(name => name)).ToList();
        foreach (string font in new[] { current.DocumentFont, current.CodeFont })
            if (font.Length > 0 && !families.Contains(font)) families.Add(font);
        ComboBox FontChoice(string label, string value)
        {
            var box = new ComboBox { ItemsSource = families, SelectedItem = value.Length == 0 ? families[0] : value, IsTextSearchEnabled = true };
            body.Children.Add(new Label { Content = label, Target = box }); body.Children.Add(box);
            return box;
        }
        int Value(Slider slider) => (int)slider.Value;
        string Font(ComboBox box) => box.SelectedIndex <= 0 ? "" : box.SelectedItem?.ToString() ?? "";
        Slider Range(string title, int value, int min, int max, int step, Func<int, string> format)
        {
            var label = new TextBlock { Text = title + ": " + format(value), Margin = new Thickness(0, 6, 0, 2) };
            body.Children.Add(label);
            var slider = new Slider { Minimum = min, Maximum = max, Value = value, TickFrequency = step, SmallChange = step, LargeChange = step * 2, IsSnapToTickEnabled = true };
            System.Windows.Automation.AutomationProperties.SetName(slider, title);
            slider.ValueChanged += (_, _) => label.Text = title + ": " + format(Value(slider));
            body.Children.Add(slider); return slider;
        }
        string Size(int value) => value + "%";
        string Height(int value) => value == 0 ? "Website default" : (Math.Max(10, value) / 10d).ToString("0.0");
        string Spacing(int value) => value == 0 ? "Website default" : (value / 10d).ToString("0.0") + " px";
        CheckBox Check(string label, bool value)
        {
            var box = new CheckBox { Content = label, IsChecked = value, Margin = new Thickness(0, 4, 0, 4) };
            body.Children.Add(box); return box;
        }
        Heading("Fonts and reading layout");
        var document = FontChoice("Document font", current.DocumentFont);
        var size = Range("Document root text scale", current.TextSize, 100, 200, 5, Size);
        var height = Range("Paragraph line height", current.LineHeight, 0, 25, 1, Height);
        var letter = Range("Paragraph letter spacing", current.LetterSpacing, 0, 30, 1, Spacing);
        var word = Range("Paragraph word spacing", current.WordSpacing, 0, 50, 1, Spacing);
        body = codePanel;
        Heading("Code layout");
        var code = FontChoice("Code font", current.CodeFont);
        var codeSize = Range("Code text scale", current.CodeSize, 100, 200, 5, Size);
        var codeHeight = Range("Code line height", current.CodeLineHeight, 0, 25, 1, Height);
        var codeLetter = Range("Code letter spacing", current.CodeLetterSpacing, 0, 30, 1, Spacing);
        var codeWord = Range("Code word spacing", current.CodeWordSpacing, 0, 50, 1, Spacing);
        body = headingPanel;
        Heading("Heading layout");
        var headingHeight = Range("Heading line height", current.HeadingLineHeight, 0, 25, 1, Height);
        var headingLetter = Range("Heading letter spacing", current.HeadingLetterSpacing, 0, 30, 1, Spacing);
        var headingWord = Range("Heading word spacing", current.HeadingWordSpacing, 0, 50, 1, Spacing);
        body = visibilityPanel;
        Heading("Visibility and motion");
        var links = Check("Underline and emphasize links", current.HighlightLinks);
        var focus = Check("Emphasize keyboard focus", current.StrongFocus);
        var motion = Check("Reduce CSS animations and transitions", current.ReduceMotion);
        var images = Check("Visually hide images (retain layout)", current.HideImages);
        var align = Check("Align paragraph text to the reading direction", current.LeftAlign);
        var rulerHeading = new TextBlock { Text = "Reading ruler (top-level page only)", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 4) };
        visibilityPanel.Children.Add(rulerHeading);
        var rulerMode = new ComboBox
        {
            ItemsSource = BrowserReadingSettings.RulerModeNames,
            SelectedIndex = Math.Clamp(current.ReadingRulerMode, 0, BrowserReadingSettings.RulerModeNames.Length - 1),
            HorizontalAlignment = HorizontalAlignment.Left,
            MinWidth = 190
        };
        System.Windows.Automation.AutomationProperties.SetName(rulerMode, "Reading ruler mode");
        System.Windows.Automation.AutomationProperties.SetHelpText(rulerMode, "Off leaves the page unchanged. Line guide draws a movable CSS-only reading line over this top-level webpage. Paragraph emphasis dims paragraphs except the one under the pointer or keyboard focus. Both are reversible and independent per exact site.");
        visibilityPanel.Children.Add(new Label { Content = "Reading ruler", Target = rulerMode });
        visibilityPanel.Children.Add(rulerMode);
        var rulerPositionLabel = new TextBlock { Text = "Line guide position: " + current.ReadingRulerPosition + "%", Margin = new Thickness(0, 6, 0, 2) };
        visibilityPanel.Children.Add(rulerPositionLabel);
        var rulerPosition = new Slider
        {
            Minimum = 10, Maximum = 90, Value = current.ReadingRulerPosition, TickFrequency = 5, SmallChange = 5, LargeChange = 10,
            IsSnapToTickEnabled = true, HorizontalAlignment = HorizontalAlignment.Stretch
        };
        System.Windows.Automation.AutomationProperties.SetName(rulerPosition, "Reading ruler line guide vertical position");
        System.Windows.Automation.AutomationProperties.SetHelpText(rulerPosition, "Moves the line guide between 10 and 90 percent of the top-level viewport when Line guide is selected. Moving the guide changes nothing until Apply.");
        rulerPosition.ValueChanged += (_, _) => rulerPositionLabel.Text = "Line guide position: " + (int)Math.Round(rulerPosition.Value) + "%";
        void SyncRulerPosition()
        {
            rulerPosition.IsEnabled = rulerMode.SelectedIndex == 1;
            rulerPositionLabel.Text = rulerPosition.IsEnabled
                ? "Line guide position: " + (int)Math.Round(rulerPosition.Value) + "%"
                : rulerMode.SelectedIndex == 2 ? "Paragraph emphasis follows the pointer or keyboard focus; no line guide is drawn." : "Reading ruler is off.";
        }
        rulerMode.SelectionChanged += (_, _) => SyncRulerPosition();
        SyncRulerPosition();
        visibilityPanel.Children.Add(rulerPosition);
        visibilityPanel.Children.Add(new TextBlock
        {
            Text = "The ruler is CSS-only presentation on the top-level page. It adds no page data, never changes links or controls, does not run in embedded frames or foreign windows and is removed when set to Off. High contrast and page styles may limit visibility.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
        });
        var common = new StackPanel();
        body = common;
        var siteOnly = Check("Only for this exact site in this tab", site is not null && (siteReading.ContainsKey(site) || FindSavedProfile(site) is not null));
        siteOnly.IsEnabled = site is not null;
        if (site is not null && FindSavedProfile(site) is not null)
        {
            siteOnly.IsChecked = true;
            siteOnly.IsEnabled = false;
            siteOnly.Content = "Temporary override of saved website";
            siteOnly.ToolTip = "Forget the saved profile to use tab defaults on this site.";
            ToolTipService.SetShowOnDisabled(siteOnly, true);
        }
        visibilityPanel.Children.Add(new TextBlock { Text = "These overrides apply to the top-level webpage. Fixed-size text may need browser zoom. Motion reduction cannot stop all scripted motion or video. Save explicitly in Website profiles to retain settings.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        var presets = new WrapPanel();
        body.Children.Insert(0, presets);
        void Reset()
        {
            document.SelectedIndex = code.SelectedIndex = 0;
            size.Value = codeSize.Value = 100;
            foreach (var slider in new[] { height, letter, word, codeHeight, codeLetter, codeWord, headingHeight, headingLetter, headingWord }) slider.Value = 0;
            links.IsChecked = focus.IsChecked = motion.IsChecked = images.IsChecked = align.IsChecked = false;
            rulerMode.SelectedIndex = 0;
            rulerPosition.Value = 35;
        }
        WorkspacePicker.Action(presets, "Comfortable reading", "Appearance", () => { size.Value = 115; height.Value = 16; letter.Value = 3; word.Value = 6; links.IsChecked = focus.IsChecked = true; });
        WorkspacePicker.Action(presets, "Reduced motion", "Clock", () => motion.IsChecked = true);
        WorkspacePicker.Action(presets, "Reset all reading settings (draft)", "Refresh", Reset);
        var actions = WorkspaceDialog.Actions();
        bool inherit = false;
        var useDefault = WorkspacePicker.Action(actions, "Use saved/default", "Undo", () => { inherit = true; dialog.DialogResult = true; });
        useDefault.IsEnabled = site is not null && siteReading.ContainsKey(site);
        WorkspacePicker.Action(actions, "Apply", "Check", () => dialog.DialogResult = true).IsDefault = true;
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading(dialog.Title, "Appearance", "All four tabs share one Apply/Cancel action.");
        header.Children.Add(new TextBlock { Text = site ?? "Tab defaults", TextWrapping = TextWrapping.Wrap });
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        common.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(common, Dock.Bottom));
        root.Children.Add(tabs);
        dialog.Content = root;
        tabs.SelectedIndex = Math.Clamp(initialTab, 0, tabs.Items.Count - 1);
        if (WorkspaceDialog.Show(dialog, owner) != true || disposed || site != BrowserAppearance.SiteKey(Address.Text)) return;
        if (inherit && site is not null) siteReading.Remove(site);
        else
        {
            var value = new BrowserReadingSettings(Font(document), Font(code), Value(size), Value(codeSize), Value(height), Value(letter), Value(word),
                Value(codeHeight), Value(codeLetter), Value(codeWord), Value(headingHeight), Value(headingLetter), Value(headingWord),
                links.IsChecked == true, motion.IsChecked == true, images.IsChecked == true, focus.IsChecked == true, align.IsChecked == true,
                ReadingRulerMode: Math.Max(0, rulerMode.SelectedIndex), ReadingRulerPosition: (int)Math.Round(rulerPosition.Value)).Normalize();
            if (siteOnly.IsChecked == true && site is not null) siteReading[site] = value;
            else { if (site is not null) siteReading.Remove(site); tabReading = value; }
        }
        await ApplyDarkMode();
    }

    /// <summary>Manages only saved origins, with explicit save and deletion. Browsing never writes this catalogue.</summary>
    private async void Profiles_Click(object sender, RoutedEventArgs e)
    {
        if (disposed) return;
        LoadWebsiteProfiles();
        string? site = BrowserAppearance.SiteKey(Address.Text);
        var dialog = new Window { Title = "Website profiles", Width = 650, Height = 490, MinWidth = 340, MinHeight = 280 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading(dialog.Title, "Settings", "Only explicitly saved origins are retained. No visited pages, queries or page contents are recorded.");
        header.Children.Add(new TextBlock { Text = "Current site: " + (site ?? "No HTTP(S) site"), TextWrapping = TextWrapping.Wrap });
        var list = new ListBox { DisplayMemberPath = nameof(BrowserSiteProfile.Origin) };
        System.Windows.Automation.AutomationProperties.SetName(list, "Saved website profiles");
        var search = WorkspacePicker.Search(header, "Search saved sites", list);
        var count = new TextBlock { TextWrapping = TextWrapping.Wrap };
        header.Children.Add(count);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var footer = new StackPanel();
        var selection = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(selection);
        footer.Children.Add(feedback);
        void Refresh()
        {
            var previous = (list.SelectedItem as BrowserSiteProfile)?.Origin;
            var matches = (savedProfiles ?? Array.Empty<BrowserSiteProfile>()).Where(item => item.Origin.Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderBy(item => item.Origin).ToArray();
            list.ItemsSource = matches;
            list.SelectedItem = matches.FirstOrDefault(item => item.Origin == previous);
            count.Text = matches.Length == 0 ? "No matching saved profiles." : $"{matches.Length} of {savedProfiles?.Length ?? 0} saved profiles";
        }
        bool Save(BrowserSiteProfile[] items)
        {
            if (profilesLoadError is not null) { feedback.Text = "Saved profile file could not be read; it was not overwritten. " + profilesLoadError; return false; }
            try { profileStore.SaveBrowserSiteProfiles(items); savedProfiles = items; Refresh(); return true; }
            catch (Exception exception) { feedback.Text = "Could not save profiles: " + exception.Message; return false; }
        }
        search.TextChanged += (_, _) => Refresh();
        var actions = WorkspaceDialog.Actions();
        var save = WorkspacePicker.Action(actions, "Save current site", "Save", () =>
        {
            if (site is null || site != BrowserAppearance.SiteKey(Address.Text)) return;
            if (FindSavedProfile(site) is not null && !FocusDialog.Confirm(dialog, "Replace saved settings for " + site + "?", "Save website settings")) return;
            if (TrySaveCurrentWebsite(site, out string message)) Refresh();
            feedback.Text = message;
        });
        save.IsEnabled = CanSaveCurrentWebsite();
        var forget = WorkspacePicker.Action(actions, "Forget selected", "Delete", () =>
        {
            if (list.SelectedItem is not BrowserSiteProfile selected) return;
            if (!FocusDialog.Confirm(dialog, "Forget saved settings for " + selected.Origin + "?", "Forget profile")) return;
            if (Save((savedProfiles ?? Array.Empty<BrowserSiteProfile>()).Where(item => item.Origin != selected.Origin).ToArray()))
            { siteAppearances.Remove(selected.Origin); siteReading.Remove(selected.Origin); feedback.Text = "Saved profile removed."; }
        });
        forget.IsEnabled = false;
        list.SelectionChanged += (_, _) =>
        {
            forget.IsEnabled = list.SelectedItem is BrowserSiteProfile && profilesLoadError is null;
            if (list.SelectedItem is BrowserSiteProfile selected)
                selection.Text = selected.Origin + Environment.NewLine + $"Dark schedule: {(selected.Appearance.UseSchedule ? "On" : "Off")} · Reading scale: {selected.Reading.TextSize}% · Font: {(selected.Reading.DocumentFont.Length == 0 ? "Website default" : selected.Reading.DocumentFont)}";
            else selection.Text = "Select a saved profile to view its settings.";
        };
        var restore = WorkspacePicker.Action(actions, "Discard temporary changes here", "Undo", () =>
        {
            if (disposed || site is null || site != BrowserAppearance.SiteKey(Address.Text) || visibleNavigationId is not null) return;
            if (!FocusDialog.Confirm(dialog, "Discard temporary changes for " + site + "? Saved settings are kept.", "Restore website settings")) return;
            if (disposed || site != BrowserAppearance.SiteKey(Address.Text) || visibleNavigationId is not null) return;
            siteAppearances.Remove(site); siteReading.Remove(site);
            feedback.Text = "Temporary site overrides removed.";
        });
        void RefreshActions()
        {
            save.IsEnabled = CanSaveCurrentWebsite() && site == BrowserAppearance.SiteKey(Address.Text);
            restore.IsEnabled = !disposed && site is not null && site == BrowserAppearance.SiteKey(Address.Text) && visibleNavigationId is null &&
                (siteAppearances.ContainsKey(site) || siteReading.ContainsKey(site));
        }
        var actionTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        actionTimer.Tick += (_, _) => RefreshActions();
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = true).IsCancel = true;
        WorkspacePicker.RowMenu(list, menu =>
        {
            WorkspacePicker.MenuButton(menu, forget);
            if (list.SelectedItem is BrowserSiteProfile selected) WorkspacePicker.MenuAction(menu, "Copy origin", () => WorkspacePicker.CopyText(selected.Origin, message => feedback.Text = message), glyph: "Copy");
        });
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        dialog.Content = root;
        dialog.Loaded += (_, _) => search.Focus();
        selection.Text = "Select a saved profile to view its settings.";
        Refresh();
        RefreshActions();
        if (profilesLoadError is not null) feedback.Text = "Saved profiles unavailable: " + profilesLoadError;
        actionTimer.Start();
        try { WorkspaceDialog.Show(dialog, owner); }
        finally { actionTimer.Stop(); }
        if (!disposed) { RefreshAppearanceControls(); await ApplyDarkMode(); }
    }
}
