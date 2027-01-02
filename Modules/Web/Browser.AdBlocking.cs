using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Storage;
using Lockdown_and_Focus.Web;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

namespace Lockdown_and_Focus;

public partial class Browser
{
    private static readonly FocusLocalStore AdStore = new();
    private static BrowserAdRules? sharedAdRules;
    private static string? adLoadError;
    private static event Action? AdPreferencesChanged;
    private bool adRegistered;
    private bool adAvailable;
    private string? adPageHost;
    private ulong? adNavigationId;
    private long adBlocked;

    /// <summary>Attaches local request filtering before the first navigation; failure leaves navigation available.</summary>
    private void InitializeAdBlocking(CoreWebView2 core)
    {
        if (sharedAdRules is null)
        {
            try { sharedAdRules = new BrowserAdRules(AdStore.LoadBrowserAdPreferences()); }
            catch (Exception exception)
            {
                adLoadError = exception.Message;
                sharedAdRules = new BrowserAdRules(BrowserAdPreferences.Default with { Enabled = false });
            }
        }
        try
        {
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.Document);
            core.WebResourceRequested += AdResourceRequested;
            adAvailable = true;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine("Ad interception unavailable: " + exception.Message);
        }
        AdPreferencesChanged += OnAdPreferencesChanged;
        adRegistered = true;
        AdMenu.IsEnabled = true;
        UpdateAdMenu();
    }

    /// <summary>Retains only the current host and count, never a request log.</summary>
    private void StartAdNavigation(string address, ulong navigationId)
    {
        if (adNavigationId != navigationId)
        {
            adNavigationId = navigationId;
            adBlocked = 0;
        }
        adPageHost = BrowserAdRules.Host(address);
        UpdateAdMenu();
    }

    private void RefreshAdAddress(string address)
    {
        adPageHost = BrowserAdRules.Host(address);
        UpdateAdMenu();
    }

    /// <summary>Supplies an empty local response for matched subresources.</summary>
    private void AdResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs args)
    {
        if (disposed || sharedAdRules is not { } rules || Browse.CoreWebView2 is not { } core ||
            !rules.ShouldBlock(adPageHost, args.Request.Uri, args.ResourceContext == CoreWebView2WebResourceContext.Document))
            return;
        try
        {
            args.Response = core.Environment.CreateWebResourceResponse(null, 204, "No Content", "Cache-Control: no-store\r\n");
            adBlocked++;
        }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine("Ad interception: " + exception.Message); }
    }

    /// <summary>Reversible CSS hides specifically recognized advertising slots, not general overlays or arbitrary page text.</summary>
    private async Task ApplyAdCosmeticsAsync()
    {
        if (disposed || Browse.CoreWebView2 is not { } core || sharedAdRules is not { } rules) return;
        bool active = adAvailable && rules.Active(BrowserAdRules.Host(core.Source)) && rules.Preferences.Cosmetic;
        const string clear = "document.getElementById('laf-ad-slots-v1')?.remove();";
        const string apply = """
            (() => {
                if (!document.documentElement || document.getElementById('laf-ad-slots-v1')) return;
                const style = document.createElement('style');
                style.id = 'laf-ad-slots-v1';
                style.textContent = 'ins.adsbygoogle, [data-google-query-id], [id^="google_ads_iframe_"], [id^="div-gpt-ad-"], iframe[src*="doubleclick.net/"], iframe[src*="googlesyndication.com/"] { display: none !important; }';
                (document.head || document.documentElement).appendChild(style);
            })();
            """;
        try { await core.ExecuteScriptAsync(active ? apply : clear); }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine("Ad slot styling: " + exception.Message); }
    }

    private void UpdateAdMenu()
    {
        if (disposed || sharedAdRules is not { } rules) return;
        AdMenu.Header = !adAvailable ? "Ads: unavailable" : !rules.Preferences.Enabled ? "Ads: off" :
            rules.IsExcepted(adPageHost) ? "Ads: allowed" : "Ads: on";
        AdMenu.ToolTip = adLoadError ?? "Built-in filtering status. uBlock extensions have separate profile-wide controls.";
        AdQuickToggle.IsChecked = rules.Preferences.Enabled;
        AdQuickToggle.IsEnabled = adAvailable && adLoadError is null;
        AdQuickToggle.ToolTip = rules.IsExcepted(adPageHost) ? "Built-in blocker is configured to allow this site. Use Ad settings to resume here. Checkbox changes the global built-in preference." : "Enable or disable built-in blocking across all tabs. Extensions are independent.";
        AdEnabled.IsChecked = rules.Preferences.Enabled;
        AdCosmetic.IsChecked = rules.Preferences.Cosmetic;
        AdEnabled.IsEnabled = AdCosmetic.IsEnabled = adAvailable && adLoadError is null;
        AdException.IsEnabled = adAvailable && adLoadError is null && adPageHost is not null;
        AdException.Header = rules.IsExcepted(adPageHost) ? "Resume built-in blocking on this site" : "Pause built-in blocking on this site";
        AdCount.Header = $"{adBlocked:N0} built-in requests blocked on this page";
    }

    private void AdMenu_Opened(object sender, RoutedEventArgs e) => UpdateAdMenu();

    private bool SaveAdPreferences(BrowserAdPreferences value)
    {
        if (adLoadError is not null)
        {
            Status.Text = "Ad preferences could not be loaded; existing settings were not overwritten: " + adLoadError;
            UpdateAdMenu();
            return false;
        }
        try
        {
            AdStore.SaveBrowserAdPreferences(value);
            sharedAdRules = new BrowserAdRules(value);
            AdPreferencesChanged?.Invoke();
            Status.Text = "Ad preferences saved. Reload manually to restore or remove previously loaded ads.";
            return true;
        }
        catch (Exception exception)
        {
            Status.Text = "Could not save ad preferences: " + exception.Message;
            UpdateAdMenu();
            return false;
        }
    }

    private void OnAdPreferencesChanged()
    {
        UpdateAdMenu();
        _ = ApplyAdCosmeticsAsync();
    }

    /// <summary>Changes the global built-in blocking preference using the same persistence and broadcast as the advanced menu.</summary>
    private void AdQuickToggle_Click(object sender, RoutedEventArgs e)
    {
        if (sharedAdRules is { } rules && adAvailable && adLoadError is null)
            SaveAdPreferences(rules.Preferences with { Enabled = AdQuickToggle.IsChecked == true });
        UpdateAdMenu();
    }

    private void AdEnabled_Click(object sender, RoutedEventArgs e)
    {
        if (sharedAdRules is { } rules) SaveAdPreferences(rules.Preferences with { Enabled = AdEnabled.IsChecked });
    }

    private void AdCosmetic_Click(object sender, RoutedEventArgs e)
    {
        if (sharedAdRules is { } rules) SaveAdPreferences(rules.Preferences with { Cosmetic = AdCosmetic.IsChecked });
    }

    private void AdException_Click(object sender, RoutedEventArgs e)
    {
        if (sharedAdRules is not { } rules || adPageHost is not { } host) return;
        var exceptions = rules.Preferences.Exceptions.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (rules.IsExcepted(host))
            exceptions.RemoveWhere(domain => host == domain || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));
        else exceptions.Add(host);
        SaveAdPreferences(rules.Preferences with { Exceptions = exceptions.Order(StringComparer.Ordinal).ToArray() });
    }

    /// <summary>Edits explicit domain rules and imports supported local filter lines without running scriptlets.</summary>
    private void AdManage_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || sharedAdRules is not { } rules) return;
        var dialog = new Window { Title = "Built-in ad filters", Width = 640, Height = 620, MinWidth = 350, MinHeight = 330 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var heading = WorkspaceDialog.Heading("Built-in ad filters", "List",
            $"{rules.DomainCount:N0} advertising domains. Import domains, hosts files or simple uBO ||domain^ and @@||domain^ rules. Other syntax is skipped. Changes apply only on Save.");
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));
        var tabs = WorkspaceDesign.Navigation();
        System.Windows.Automation.AutomationProperties.SetName(tabs, "Built-in ad filter sections");
        var panel = new StackPanel();
        TextBox Field(string title, IEnumerable<string> values)
        {
            var box = new TextBox { Text = string.Join(Environment.NewLine, values), AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.NoWrap, Height = 220, Margin = new Thickness(0, 4, 0, 8) };
            panel.Children.Add(new Label { Content = title, Target = box });
            panel.Children.Add(box);
            return box;
        }
        var blocked = Field("Custom advertising domains", rules.Preferences.CustomDomains);
        tabs.Items.Add(WorkspaceDialog.Page("Blocked domains", "List", panel));
        panel = new StackPanel();
        var allowed = Field("Always allowed resource domains", rules.Preferences.AllowedDomains);
        tabs.Items.Add(WorkspaceDialog.Page("Allowed domains", "Check", panel));
        panel = new StackPanel();
        var exceptions = Field("Sites where built-in filtering is paused", rules.Preferences.Exceptions);
        tabs.Items.Add(WorkspaceDialog.Page("Site exceptions", "Web", panel));
        var footer = new StackPanel();
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = adLoadError is null ? "Edit any section, then save all three together." : "Existing filters could not be read; saving is unavailable. " + adLoadError };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(status);
        var actions = WorkspaceDialog.Actions();
        footer.Children.Add(actions);
        string[] Lines(TextBox box) => box.Text.Split('\n');
        WorkspacePicker.Action(actions, "Import local filter list…", "Add", () =>
        {
            var file = new Microsoft.Win32.OpenFileDialog { Filter = "Filter lists (*.txt;*.list;*.hosts)|*.txt;*.list;*.hosts|All files|*.*" };
            if (file.ShowDialog(dialog) != true) return;
            try
            {
                var b = BrowserAdRules.Parse(Lines(blocked));
                var a = BrowserAdRules.Parse(Lines(allowed));
                if (b.Rejected != 0 || a.Rejected != 0) { status.Text = "Correct invalid draft entries first."; return; }
                var imported = BrowserAdRules.Parse(File.ReadLines(file.FileName));
                blocked.Text = string.Join(Environment.NewLine, b.Blocked.Concat(imported.Blocked).Distinct().Order(StringComparer.Ordinal));
                allowed.Text = string.Join(Environment.NewLine, a.Blocked.Concat(a.Allowed).Concat(b.Allowed).Concat(imported.Allowed).Distinct().Order(StringComparer.Ordinal));
                status.Text = $"Imported {imported.Blocked.Length:N0} blocking and {imported.Allowed.Length:N0} allow domains; skipped {imported.Rejected:N0} unsupported rules. Save to apply.";
            }
            catch (Exception exception) { status.Text = exception.Message; }
        });
        WorkspacePicker.Action(actions, "Save all filters", "Save", () =>
        {
            var b = BrowserAdRules.Parse(Lines(blocked));
            var a = BrowserAdRules.Parse(Lines(allowed));
            var x = BrowserAdRules.Parse(Lines(exceptions));
            if (b.Rejected + a.Rejected + x.Rejected != 0 || x.Allowed.Length != 0)
            {
                tabs.SelectedIndex = b.Rejected != 0 ? 0 : a.Rejected != 0 ? 1 : 2;
                status.Text = $"Invalid or unsupported entries: blocked {b.Rejected}, allowed {a.Rejected}, exceptions {x.Rejected + x.Allowed.Length}. Use bare domains for site exceptions.";
                return;
            }
            if (disposed || sharedAdRules is not { } activeRules || adLoadError is not null) return;
            var latest = activeRules.Preferences;
            if (SaveAdPreferences(latest with { CustomDomains = b.Blocked, AllowedDomains = a.Blocked.Concat(a.Allowed).Concat(b.Allowed).Distinct().ToArray(), Exceptions = x.Blocked }))
                dialog.DialogResult = true;
            else status.Text = Status.Text;
        }).IsEnabled = adLoadError is null;
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(tabs);
        dialog.Content = root;
        WorkspaceDialog.Show(dialog, owner);
    }

    /// <summary>Detaches subscriptions before disposal; static preferences never retain a closed tab.</summary>
    private void ReleaseAdBlocking()
    {
        if (!adRegistered) return;
        AdPreferencesChanged -= OnAdPreferencesChanged;
        if (Browse.CoreWebView2 is { } core && adAvailable)
        {
            core.WebResourceRequested -= AdResourceRequested;
            try { core.RemoveWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.Document); }
            catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); }
        }
        adRegistered = false;
    }
}
