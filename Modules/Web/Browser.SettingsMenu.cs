using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Web;
using System.Windows;

namespace Lockdown_and_Focus;

public partial class Browser
{
    /// <summary>Opens the appropriate existing editor for the active browser.</summary>
    internal void ShowAppearanceOptions()
    {
        if (!disposed && DarkOptionsButton.IsEnabled) DarkOptions_Click(this, new RoutedEventArgs());
    }
    /// <summary>Opens reading settings for the active browser.</summary>
    internal void ShowReadingOptions()
    {
        if (!disposed && ReadingOptionsButton.IsEnabled) ReadingOptions_Click(this, new RoutedEventArgs());
    }
    /// <summary>Opens the explicitly saved profile catalogue.</summary>
    internal void ShowWebsiteProfiles()
    {
        if (!disposed && ProfilesButton.IsEnabled) Profiles_Click(this, new RoutedEventArgs());
    }
    private bool CanSaveCurrentWebsite() => !disposed && ProfilesButton.IsEnabled && profilesLoadError is null &&
        visibleNavigationId is null && BrowserAppearance.SiteKey(Address.Text) is not null;

    /// <summary>Reports the current settings scope without changing or saving anything.</summary>
    private void WebsiteSettings_Opened(object sender, RoutedEventArgs e)
    {
        string? site = BrowserAppearance.SiteKey(Address.Text);
        bool temporary = site is not null && (siteAppearances.ContainsKey(site) || siteReading.ContainsKey(site));
        WebsiteSettingsSummary.Header = (temporary ? "Temporary site changes" : site is not null && FindSavedProfile(site) is not null ? "Saved website profile" : "Tab defaults") +
            (EffectiveAppearance.UseSchedule ? " · Automatic appearance" : "");
        SaveWebsiteProfileItem.IsEnabled = CanSaveCurrentWebsite();
        RestoreWebsiteSettingsItem.IsEnabled = temporary && !disposed && visibleNavigationId is null;
    }

    /// <summary>Saves both effective settings families without recording page paths or navigating.</summary>
    private bool TrySaveCurrentWebsite(string site, out string message)
    {
        if (!CanSaveCurrentWebsite() || site != BrowserAppearance.SiteKey(Address.Text))
        {
            message = "Settings cannot be saved now. Check the current page and profile catalogue.";
            return false;
        }
        var entry = new BrowserSiteProfile(site, EffectiveAppearance.Normalize(), EffectiveReading.Normalize());
        var items = (savedProfiles ?? Array.Empty<BrowserSiteProfile>())
            .Where(item => !string.Equals(item.Origin, site, StringComparison.OrdinalIgnoreCase)).Append(entry).ToArray();
        try { profileStore.SaveBrowserSiteProfiles(items); }
        catch (Exception exception) { message = "Could not save profiles: " + exception.Message; return false; }
        savedProfiles = items;
        siteAppearances.Remove(site);
        siteReading.Remove(site);
        message = "Saved settings for " + site + ".";
        return true;
    }

    /// <summary>Persists the current site only after an explicit action and overwrite confirmation.</summary>
    private void SaveWebsiteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (!CanSaveCurrentWebsite() || BrowserAppearance.SiteKey(Address.Text) is not { } site) return;
        if (FindSavedProfile(site) is not null && !FocusDialog.Confirm(owner, "Replace saved settings for " + site + "?", "Save website settings")) return;
        if (disposed) return;
        TrySaveCurrentWebsite(site, out string message);
        BrowserFeedback.Text = message;
        RefreshAppearanceControls();
    }

    /// <summary>Discards current-origin temporary changes without deleting saved preferences.</summary>
    private async void RestoreWebsiteSettings_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || visibleNavigationId is not null || BrowserAppearance.SiteKey(Address.Text) is not { } site) return;
        if (!FocusDialog.Confirm(owner, "Discard temporary changes for " + site + "? Saved settings are kept.", "Restore website settings")) return;
        if (disposed || site != BrowserAppearance.SiteKey(Address.Text) || visibleNavigationId is not null) return;
        siteAppearances.Remove(site);
        siteReading.Remove(site);
        await RefreshAppearanceAsync();
        if (!disposed) BrowserFeedback.Text = "Temporary site overrides discarded.";
    }
}
