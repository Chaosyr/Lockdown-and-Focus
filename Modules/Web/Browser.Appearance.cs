using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Web;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

namespace Lockdown_and_Focus;

public partial class Browser
{
    private BrowserAppearance tabAppearance = new();
    private readonly Dictionary<string, BrowserAppearance> siteAppearances = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim appearanceGate = new(1, 1);

    /// <summary>Returns the current exact-origin override, if present, or this tab's baseline.</summary>
    private BrowserAppearance EffectiveAppearance =>
        BrowserAppearance.SiteKey(Address.Text) is { } site ?
            siteAppearances.TryGetValue(site, out var value) ? value : FindSavedProfile(site)?.Appearance ?? tabAppearance : tabAppearance;

    private void SetEffectiveAppearance(BrowserAppearance value)
    {
        if (BrowserAppearance.SiteKey(Address.Text) is { } site && (siteAppearances.ContainsKey(site) || FindSavedProfile(site) is not null))
            siteAppearances[site] = value.Normalize();
        else tabAppearance = value.Normalize();
    }

    /// <summary>Synchronizes the visible toggle without triggering its Click handler.</summary>
    private void RefreshAppearanceControls()
    {
        if (disposed) return;
        ForceDarkToggle.IsChecked = forceDark;
        ForceDarkToggle.ToolTip = SystemParameters.HighContrast ? "Website appearance is suspended in Windows high contrast." :
            BrowserAppearance.SiteKey(Address.Text) is { } site && siteAppearances.ContainsKey(site)
                ? "Dark appearance for this exact site in this tab." : "Dark appearance for this tab.";
    }

    private async Task RefreshAppearanceAsync()
    {
        changingDark = true;
        ForceDarkToggle.IsEnabled = DarkOptionsButton.IsEnabled = false;
        try { RefreshAppearanceControls(); await ApplyDarkMode(); }
        finally
        {
            changingDark = false;
            if (!disposed)
            {
                RefreshAppearanceControls();
                ForceDarkToggle.IsEnabled = DarkOptionsButton.IsEnabled = !SystemParameters.HighContrast;
            }
        }
    }

    /// <summary>Replaces only our own stylesheet. The optional inversion leaves already-dark backgrounds alone and counter-inverts images and video.</summary>
    private static Task<string> ApplyAppearanceStyles(CoreWebView2 core, bool enabled, bool invert, string filter, bool light, string readingCss, string? origin)
    {
        string options = JsonSerializer.Serialize(new { enabled, invert, filter, light, readingCss, origin });
        const string script = """
            (options => {
                if (options.origin && location.origin !== options.origin) return;
                document.getElementById('laf-reading-v1')?.remove();
                if (options.readingCss && document.documentElement) {
                    const reading = document.createElement('style');
                    reading.id = 'laf-reading-v1';
                    reading.textContent = options.readingCss;
                    (document.head || document.documentElement).appendChild(reading);
                }
                document.getElementById('laf-forced-dark-v1')?.remove();
                document.getElementById('laf-appearance-v2')?.remove();
                if ((!options.enabled && !options.light) || !document.documentElement) return;
                const background = element => {
                    if (!element) return null;
                    const channels = getComputedStyle(element).backgroundColor.match(/[0-9.]+/g)?.map(Number);
                    return channels && channels.length >= 3 && (channels.length < 4 || channels[3] >= 0.5)
                        ? channels.slice(0, 3) : null;
                };
                const rgb = background(document.body) || background(document.documentElement);
                const invert = options.invert && (!rgb || (0.2126 * rgb[0] + 0.7152 * rgb[1] + 0.0722 * rgb[2]) >= 100);
                const filters = [invert ? 'invert(1) hue-rotate(180deg)' : '', options.filter].filter(Boolean).join(' ');
                if (!filters && !options.light) return;
                const style = document.createElement('style');
                style.id = 'laf-appearance-v2';
                style.textContent = (invert ? 'html { background-color: #fff !important; min-height: 100%; }' : '') +
                    (filters ? 'html { filter: ' + filters + ' !important; }' : '') +
                    (options.light ? 'html { color-scheme: light !important; }' : '') +
                    (invert ? 'img, video, canvas { filter: invert(1) hue-rotate(180deg) !important; }' : '');
                (document.head || document.documentElement).appendChild(style);
            })
            """;
        return core.ExecuteScriptAsync(script + "(" + options + ");");
    }

    /// <summary>Edits a tab baseline or exact-site override with explicit apply, reset and cancel actions.</summary>
    private async void DarkOptions_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || changingDark || SystemParameters.HighContrast) return;
        string? site = BrowserAppearance.SiteKey(Address.Text);
        var initial = EffectiveAppearance;
        var dialog = new Window { Title = "Website appearance", Width = 480, MinWidth = 320 };
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = site ?? "No HTTP(S) site", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        var enabled = new CheckBox { Content = "Enable dark appearance", IsChecked = initial.Enabled, Margin = new Thickness(0, 0, 0, 6) };
        body.Children.Add(enabled);
        var engine = new ComboBox { ItemsSource = new[] { "Automatic (Chromium + CSS fallback)", "CSS inversion" }, SelectedIndex = initial.UseCssInversion ? 1 : 0 };
        body.Children.Add(new Label { Content = "Rendering mode", Target = engine });
        body.Children.Add(engine);
        var light = new CheckBox { Content = "Allow light-mode adjustments and prefer light colors", IsChecked = initial.LightAdjustments, Margin = new Thickness(0, 8, 0, 0) };
        body.Children.Add(light);
        var scheduled = new CheckBox { Content = "Switch automatically by local time", IsChecked = initial.UseSchedule, Margin = new Thickness(0, 8, 0, 0) };
        body.Children.Add(scheduled);
        ComboBox Hour(string label, int value)
        {
            var box = new ComboBox { ItemsSource = Enumerable.Range(0, 24).Select(hour => $"{hour:00}:00").ToArray(), SelectedIndex = value };
            body.Children.Add(new Label { Content = label, Target = box });
            body.Children.Add(box);
            return box;
        }
        var darkFrom = Hour("Dark from", initial.DarkFrom);
        var lightFrom = Hour("Light from", initial.LightFrom);
        var scheduleSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) };
        body.Children.Add(scheduleSummary);
        var scheduleStrip = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
        var hourTiles = Enumerable.Range(0, 24).Select(hour => new Border { Padding = new Thickness(3), Margin = new Thickness(0, 0, 2, 2),
            Child = new TextBlock { Text = $"{hour:00}", FontSize = 11 }, BorderThickness = new Thickness(1) }).ToArray();
        foreach (var tile in hourTiles) scheduleStrip.Children.Add(tile);
        body.Children.Add(scheduleStrip);
        body.Children.Add(new TextBlock { Text = "D = dark · L = light · current hour marked with *", TextWrapping = TextWrapping.Wrap });
        var scheduleActions = new WrapPanel();
        WorkspacePicker.Action(scheduleActions, "Evening schedule", "Refresh", () => { darkFrom.SelectedIndex = 20; lightFrom.SelectedIndex = 7; scheduled.IsChecked = true; });
        WorkspacePicker.Action(scheduleActions, "Manual mode", "Undo", () => { scheduled.IsChecked = false; });
        body.Children.Add(scheduleActions);
        void RefreshScheduleControls()
        {
            bool automatic = scheduled.IsChecked == true;
            bool equal = darkFrom.SelectedIndex == lightFrom.SelectedIndex;
            enabled.IsEnabled = !automatic || equal;
            darkFrom.IsEnabled = lightFrom.IsEnabled = automatic;
            var draft = initial with { Enabled = enabled.IsChecked == true, UseSchedule = automatic,
                DarkFrom = darkFrom.SelectedIndex, LightFrom = lightFrom.SelectedIndex };
            scheduleSummary.Text = (automatic ? equal ? "Equal hours: manual preference applies." : "Automatic schedule uses local time." : "Manual appearance.") +
                " Current draft: " + (draft.IsDarkAt(DateTime.Now.Hour) ? "dark" : "light") + ".";
            int now = DateTime.Now.Hour;
            if (draft.NextSwitchHour(now) is int next)
                scheduleSummary.Text += $" Next switch: {next:00}:00 local time.";
            for (int hour = 0; hour < hourTiles.Length; hour++)
            {
                bool dark = draft.IsDarkAt(hour);
                var tile = hourTiles[hour];
                var label = (TextBlock)tile.Child;
                label.Text = $"{hour:00}{(dark ? "D" : "L")}{(hour == now ? "*" : "")}";
                tile.ToolTip = $"{hour:00}:00 · {(dark ? "Dark" : "Light")}" + (hour == now ? " · current hour" : "");
                tile.Background = dark ? System.Windows.Media.Brushes.DarkSlateGray : System.Windows.Media.Brushes.WhiteSmoke;
                label.Foreground = dark ? System.Windows.Media.Brushes.White : System.Windows.Media.Brushes.Black;
                tile.BorderBrush = hour == now ? System.Windows.Media.Brushes.DodgerBlue : System.Windows.Media.Brushes.Transparent;
            }
        }
        enabled.Checked += (_, _) => RefreshScheduleControls();
        enabled.Unchecked += (_, _) => RefreshScheduleControls();
        scheduled.Checked += (_, _) => RefreshScheduleControls();
        scheduled.Unchecked += (_, _) => RefreshScheduleControls();
        darkFrom.SelectionChanged += (_, _) => RefreshScheduleControls();
        lightFrom.SelectionChanged += (_, _) => RefreshScheduleControls();
        RefreshScheduleControls();
        Slider Adjustment(string title, int value, int min, int max)
        {
            var line = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
            var label = new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center };
            var number = new TextBlock { Text = value + "%", MinWidth = 48, TextAlignment = TextAlignment.Right };
            DockPanel.SetDock(number, Dock.Right);
            line.Children.Add(number);
            line.Children.Add(label);
            body.Children.Add(line);
            var slider = new Slider { Minimum = min, Maximum = max, Value = value, TickFrequency = 5, IsSnapToTickEnabled = true, SmallChange = 5, LargeChange = 10 };
            System.Windows.Automation.AutomationProperties.SetName(slider, title);
            slider.ValueChanged += (_, _) => number.Text = (int)slider.Value + "%";
            body.Children.Add(slider);
            return slider;
        }
        var brightness = Adjustment("Brightness", initial.Brightness, 50, 150);
        var contrast = Adjustment("Contrast", initial.Contrast, 50, 150);
        var sepia = Adjustment("Sepia", initial.Sepia, 0, 100);
        var gray = Adjustment("Grayscale", initial.Grayscale, 0, 100);
        var adjustmentSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) };
        body.Children.Add(adjustmentSummary);
        void RefreshAdjustments()
        {
            var filters = initial with { Brightness = (int)brightness.Value, Contrast = (int)contrast.Value, Sepia = (int)sepia.Value, Grayscale = (int)gray.Value };
            adjustmentSummary.Text = filters.Filter().Length == 0 ? "Neutral color adjustments." : $"Brightness {filters.Brightness}% · Contrast {filters.Contrast}% · Sepia {filters.Sepia}% · Grayscale {filters.Grayscale}%";
        }
        foreach (var slider in new[] { brightness, contrast, sepia, gray }) slider.ValueChanged += (_, _) => RefreshAdjustments();
        RefreshAdjustments();
        var onlySite = new CheckBox { Content = "Only for this site in this tab", IsEnabled = site is not null,
            IsChecked = site is not null && (siteAppearances.ContainsKey(site) || FindSavedProfile(site) is not null), Margin = new Thickness(0, 10, 0, 0) };
        if (site is not null && FindSavedProfile(site) is not null)
        {
            onlySite.IsChecked = true;
            onlySite.IsEnabled = false;
            onlySite.Content = "Temporary override of saved website";
            onlySite.ToolTip = "Forget the saved profile to use tab defaults on this site.";
            ToolTipService.SetShowOnDisabled(onlySite, true);
        }
        body.Children.Add(onlySite);
        var scopeSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        body.Children.Add(scopeSummary);
        void RefreshScope() => scopeSummary.Text = onlySite.IsChecked == true && site is not null ? "Applies only to " + site + " in this tab." : "Applies to the tab default; saved site profiles may still override it.";
        onlySite.Checked += (_, _) => RefreshScope();
        onlySite.Unchecked += (_, _) => RefreshScope();
        RefreshScope();
        body.Children.Add(new TextBlock { Text = "Apply changes the tab or its temporary site override. Save current site in Website profiles to retain settings across restarts. Light preference is best-effort; authored colors may remain dark. Equal schedule hours use the manual setting.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        var actions = WorkspaceDialog.Actions();
        WorkspacePicker.Action(actions, "Reset sliders", "Refresh", () =>
        {
            brightness.Value = contrast.Value = 100;
            sepia.Value = gray.Value = 0;
        });
        bool remove = false;
        var inherit = WorkspacePicker.Action(actions, "Use saved/default", "Undo", () => { remove = true; dialog.DialogResult = true; });
        inherit.IsEnabled = site is not null && siteAppearances.ContainsKey(site);
        WorkspacePicker.Action(actions, "Apply", "Check", () => dialog.DialogResult = true).IsDefault = true;
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        var layout = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Appearance", "Dark Reader-inspired controls for the embedded browser."), body, actions);
        WorkspacePicker.EnableActionArrows(layout);
        dialog.Content = layout;
        if (WorkspaceDialog.Show(dialog, owner) != true || disposed || site != BrowserAppearance.SiteKey(Address.Text)) return;
        if (remove && site is not null) siteAppearances.Remove(site);
        else
        {
            var draft = new BrowserAppearance(enabled.IsChecked == true, engine.SelectedIndex == 1, (int)brightness.Value,
                (int)contrast.Value, (int)sepia.Value, (int)gray.Value, light.IsChecked == true, scheduled.IsChecked == true,
                darkFrom.SelectedIndex, lightFrom.SelectedIndex).Normalize();
            if (onlySite.IsChecked == true && site is not null) siteAppearances[site] = draft;
            else
            {
                if (site is not null) siteAppearances.Remove(site);
                tabAppearance = draft;
            }
        }
        await RefreshAppearanceAsync();
    }
}
