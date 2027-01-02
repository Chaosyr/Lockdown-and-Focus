using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Tasks;
using Lockdown_and_Focus.Web;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

namespace Lockdown_and_Focus;

/// <summary>
/// Owns an embedded browser view with visible navigation state and recoverable initialization failures.
/// </summary>
public partial class Browser : UserControl, IDisposable
{
    /// <summary>Shared environment for tabs within this process.</summary>
    private static Task<CoreWebView2Environment>? environment;
    /// <summary>Owning workspace.</summary>
    private readonly MainWindow owner;
    /// <summary>Original website, when this is a configured tab.</summary>
    private readonly string? initialUrl;
    /// <summary>Optional last retained address, independent of the configured Resource home.</summary>
    private readonly string? resumeUrl;
    /// <summary>Current address for a local task workspace checkpoint.</summary>
    internal string RetainedAddress => Address.Text;
    /// <summary>Whether this view has been disposed.</summary>
    private bool disposed;
    /// <summary>Most recent accepted navigation for the visible loading indicator.</summary>
    private ulong? visibleNavigationId;
    /// <summary>Generation guarding asynchronous favicon reads against later navigation.</summary>
    private int faviconRevision;
    /// <summary>Origin of the currently displayed icon.</summary>
    private string? faviconOrigin;
    /// <summary>Whether the current engine has accepted Chromium auto-dark emulation.</summary>
    private bool? nativeDarkSupported;
    /// <summary>Whether forced dark rendering is enabled for this tab.</summary>
    private bool forceDark => EffectiveAppearance.IsDarkAt(DateTime.Now.Hour) && !SystemParameters.HighContrast;
    /// <summary>Whether a theme change is currently being applied.</summary>
    private bool changingDark;
    /// <summary>Initialization task used by WebView2 popup deferrals.</summary>
    internal Task Ready { get; }
    /// <summary>Whether this is a temporary tab rather than a configured resource.</summary>
    internal bool IsPopup { get; }

    /// <summary>Creates a browser view using the shared personal WebView2 profile.</summary>
    /// <param name="owner">Owning workspace.</param>
    /// <param name="url">Configured website, or null for a popup.</param>
    /// <param name="title">Initial display title.</param>
    /// <param name="temporary">Whether an explicitly supplied URL should be a session-local popup tab.</param>
    /// <param name="resumeAddress">Optional saved address to open instead of the original resource.</param>
    public Browser(MainWindow owner, string? url, string title, bool temporary = false, string? resumeAddress = null)
    {
        InitializeComponent();
        this.owner = owner;
        initialUrl = url;
        resumeUrl = RetainedWorkspaceTab.RestorableAddress(resumeAddress) ? resumeAddress : null;
        IsPopup = temporary || url is null;
        Title.Text = title;
        ForceDarkToggle.IsChecked = forceDark;
        if (!SystemParameters.HighContrast)
            Browse.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 32, 32, 32);
        Address.Text = resumeUrl ?? url ?? "";
        LoadWebsiteProfiles();
        RefreshAppearanceControls();
        AttachAddressMenu();
        IsVisibleChanged += (_, _) => { if (!IsVisible) StopPageSpeech(); };
        Unloaded += (_, _) => StopPageSpeech();
        Ready = InitializeBrowser();
        // Observe failures for configured tabs as well as popup callers.
        _ = ObserveInitialization();
    }

    /// <summary>Offers page-level context actions on the read-only address field without altering page-content restrictions.</summary>
    private void AttachAddressMenu()
    {
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem { Header = "Address actions", IsEnabled = false });
        Address.ContextMenu = menu;
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            bool valid = !disposed && WebsiteCitation.TryAddress(Address.Text, out _);
            WorkspacePicker.MenuAction(menu, "Copy selected text", () => Address.Copy(), Address.SelectionLength > 0, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy full address", () => CopyAddress_Click(this, new RoutedEventArgs()), !string.IsNullOrEmpty(Address.Text), "Copy");
            WorkspacePicker.MenuAction(menu, "Copy title and address", () => CopyPageReference_Click(this, new RoutedEventArgs()), valid, "Copy");
            WorkspacePicker.MenuAction(menu, "Cite website page (MLA 9)…", ShowWebsiteCitation, valid, "Note");
            menu.Items.Add(new Separator());
            WorkspacePicker.MenuAction(menu, "Duplicate page in new tab", () => DuplicatePage_Click(this, new RoutedEventArgs()), valid, "Add");
            WorkspacePicker.MenuAction(menu, "Open URL…", () => OpenUrl_Click(this, new RoutedEventArgs()), !disposed, "Web");
            WorkspacePicker.MenuAction(menu, "Reading accessibility…", () => ReadingOptions_Click(this, new RoutedEventArgs()), ReadingOptionsButton.IsEnabled, "Appearance");
            WorkspacePicker.MenuAction(menu, "Reading ruler…", () => ReadingRuler_Click(this, new RoutedEventArgs()), ReadingOptionsButton.IsEnabled, "Appearance");
            WorkspacePicker.MenuAction(menu, "Save reading bookmark…", () => SaveReadingBookmark_Click(this, new RoutedEventArgs()), valid, "Save");
            WorkspacePicker.MenuAction(menu, "Reading bookmarks and local desk…", () => ReadingBookmarks_Click(this, new RoutedEventArgs()), !disposed, "Info");
            WorkspacePicker.MenuAction(menu, "Dark and light appearance…", ShowAppearanceOptions, DarkOptionsButton.IsEnabled, "Appearance");
            WorkspacePicker.MenuAction(menu, "Website profiles…", ShowWebsiteProfiles, ProfilesButton.IsEnabled, "Settings");
            WorkspacePicker.MenuAction(menu, "Save current site settings", () => SaveWebsiteProfile_Click(this, new RoutedEventArgs()), CanSaveCurrentWebsite(), "Save");
            WorkspacePicker.MenuAction(menu, "Page information…", () => PageInformation_Click(this, new RoutedEventArgs()), !disposed, "Info");
            WorkspacePicker.MenuAction(menu, "Select all", () => Address.SelectAll());
        };
    }

    /// <summary>Reports an initialization failure inside the view.</summary>
    private async Task ObserveInitialization()
    {
        try
        {
            await Ready;
        }
        catch (Exception exception)
        {
            if (!disposed)
            {
                LoadState.Text = "Unavailable";
                StopButton.IsEnabled = false;
                Status.Text = "Embedded browser unavailable: " + exception.Message + " Use Open externally or install the Microsoft Edge WebView2 Runtime.";
            }
        }
    }

    /// <summary>Initializes WebView2 and wires navigation events.</summary>
    private async Task InitializeBrowser()
    {
        Status.Text = "Starting embedded browser…";
        string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LockdownAndFocus_Cache");
        var pending = environment ??= CoreWebView2Environment.CreateAsync(null, cache, new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true });
        CoreWebView2Environment shared;
        try
        {
            shared = await pending;
        }
        catch
        {
            if (ReferenceEquals(environment, pending))
                environment = null;
            throw;
        }
        if (disposed)
            throw new ObjectDisposedException(nameof(Browser));
        await Browse.EnsureCoreWebView2Async(shared);
        if (disposed)
            throw new ObjectDisposedException(nameof(Browser));
        var core = Browse.CoreWebView2;
        core.Profile.PreferredTrackingPreventionLevel = CoreWebView2TrackingPreventionLevel.Basic;
        core.Profile.AreWebViewScriptApisEnabledForServiceWorkers = true;
        core.IsMuted = false;
        ApplyFocusRestrictions();
        InitializeAdBlocking(core);
        core.NavigationStarting += (sender, args) =>
        {
            if (args.Uri != "about:blank" && !FocusTasks.TryWebUri(args.Uri, out _))
            {
                args.Cancel = true;
                Status.Text = "Unsupported navigation protocol. Use a normal HTTP(S) website.";
            }
            else
            {
                StopPageSpeech();
                visibleNavigationId = args.NavigationId;
                LoadState.Text = "Loading…";
                StopButton.IsEnabled = true;
                BrowserFeedback.Text = "";
                StartAdNavigation(args.Uri, args.NavigationId);
            }
        };
        core.SourceChanged += (_, _) =>
        {
            StopPageSpeech();
            Address.Text = core.Source;
            RefreshAdAddress(core.Source);
            RefreshAppearanceControls();
            RefreshRetainedIcon();
        };
        core.ProcessFailed += (_, _) => StopPageSpeech();
        core.FaviconChanged += (_, _) => _ = RefreshFaviconAsync();
        core.HistoryChanged += (_, _) => UpdateNavigation();
        core.DocumentTitleChanged += (_, _) => Title.Text = core.DocumentTitle;
        core.NavigationCompleted += async (_, args) =>
        {
            if (visibleNavigationId == args.NavigationId)
            {
                visibleNavigationId = null;
                StopButton.IsEnabled = false;
                LoadState.Text = args.IsSuccess ? "Page ready" : args.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled ? "Load stopped" : "Load failed";
                Status.Text = args.IsSuccess || args.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled ? "" : "Navigation failed: " + args.WebErrorStatus;
            }
            UpdateNavigation();
            if (args.IsSuccess)
            {
                _ = RefreshFaviconAsync();
                await ApplyAdCosmeticsAsync();
                if (visibleNavigationId is null)
                    await ApplyDarkMode();
            }
        };
        core.NewWindowRequested += async (_, args) =>
        {
            var deferral = args.GetDeferral();
            try
            {
                await owner.OpenPopup(this, args);
            }
            catch (Exception exception)
            {
                args.Handled = true;
                if (!disposed)
                    Status.Text = "Unable to open new tab: " + exception.Message;
            }
            finally
            {
                deferral.Complete();
            }
        };
        if (!SystemParameters.HighContrast)
        {
            try { core.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Dark; }
            catch (Exception exception) { System.Diagnostics.Debug.WriteLine("Native dark preference unavailable: " + exception.Message); }
        }
        await ApplyDarkMode();
        if (disposed)
            throw new ObjectDisposedException(nameof(Browser));
        ReloadButton.IsEnabled = true;
        ForceDarkToggle.IsEnabled = DarkOptionsButton.IsEnabled = !SystemParameters.HighContrast;
        ReadingOptionsButton.IsEnabled = ProfilesButton.IsEnabled = true;
        StartAppearanceTimer();
        HomeButton.IsEnabled = initialUrl is not null && FocusTasks.TryWebUri(initialUrl, out _);
        MuteItem.IsEnabled = true;
        ZoomInItem.IsEnabled = true;
        ZoomOutItem.IsEnabled = true;
        ZoomResetItem.IsEnabled = true;
        QuickMuteButton.IsEnabled = true;
        Browse.ZoomFactorChanged += (_, _) => { if (!disposed) RefreshZoomControls(); };
        LoadState.Text = "Ready";
        RefreshZoomControls();
        Status.Text = "";
        string? startAddress = resumeUrl ?? initialUrl;
        if (startAddress == "about:blank")
            Browse.Source = new Uri(startAddress);
        else if (startAddress is not null && FocusTasks.TryWebUri(startAddress, out Uri? uri))
            Browse.Source = uri!;
    }

    /// <summary>Refreshes the local cached icon immediately when the page origin changes.</summary>
    private void RefreshRetainedIcon()
    {
        if (disposed)
            return;
        string? origin = WebsiteIconCache.Origin(RetainedAddress);
        if (origin == faviconOrigin)
            return;
        faviconOrigin = origin;
        faviconRevision++;
        owner.UpdateWebsiteIcon(this, WebsiteIconCache.Read(RetainedAddress));
    }

    /// <summary>Reads the favicon downloaded by WebView2 without a separate network request.</summary>
    private async Task RefreshFaviconAsync()
    {
        int revision = ++faviconRevision;
        try
        {
            if (disposed || Browse.CoreWebView2 is not { } core)
                return;
            string address = core.Source;
            string? origin = WebsiteIconCache.Origin(address);
            if (origin is null || string.IsNullOrEmpty(core.FaviconUri))
                return;
            string favicon = core.FaviconUri;
            using Stream stream = await core.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);
            if (disposed || revision != faviconRevision || core.Source != address || core.FaviconUri != favicon)
                return;
            var image = WebsiteIconCache.Store(address, stream);
            if (image is not null)
            {
                faviconOrigin = origin;
                owner.UpdateWebsiteIcon(this, image);
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine("Website icon unavailable: " + exception.Message);
        }
    }

    /// <summary>
    /// Uses Chromium's rendering engine to darken pages, including those without native dark CSS.
    /// </summary>
    /// <remarks>Older runtimes may lack the experimental CDP command; a local visual-only stylesheet is used instead.</remarks>
    private async Task ApplyDarkMode()
    {
        await appearanceGate.WaitAsync();
        try
        {
            if (disposed || Browse.CoreWebView2 is not { } core) return;
            var appearance = EffectiveAppearance.Normalize();
            var origin = BrowserAppearance.SiteKey(core.Source);
            var reading = EffectiveReading.Normalize();
            bool enabled = appearance.IsDarkAt(DateTime.Now.Hour) && !SystemParameters.HighContrast;
            bool light = !enabled && appearance.LightAdjustments && !SystemParameters.HighContrast;
            bool native = enabled && !appearance.UseCssInversion && nativeDarkSupported != false;
            if (nativeDarkSupported != false)
            {
                try
                {
                    await core.CallDevToolsProtocolMethodAsync("Emulation.setAutoDarkModeOverride",
                        native ? "{\"enabled\":true}" : "{\"enabled\":false}");
                    nativeDarkSupported = true;
                }
                catch (Exception exception)
                {
                    System.Diagnostics.Debug.WriteLine("Chromium forced dark unavailable: " + exception.Message);
                    nativeDarkSupported = false;
                    native = false;
                }
            }
            if (disposed) return;
            try
            {
                await core.CallDevToolsProtocolMethodAsync("Emulation.setEmulatedMedia",
                    light ? "{\"features\":[{\"name\":\"prefers-color-scheme\",\"value\":\"light\"}]}" : "{\"features\":[]}");
            }
            catch (Exception exception) { System.Diagnostics.Debug.WriteLine("Website color preference: " + exception.Message); }
            if (disposed || origin != BrowserAppearance.SiteKey(core.Source)) return;
            await ApplyAppearanceStyles(core, enabled, enabled && !native, appearance.Filter(), light, reading.Css(), origin);
            appliedAppearance = (appearance, reading, enabled, light);
        }
        catch (Exception exception)
        {
            if (!disposed) BrowserFeedback.Text = "Website appearance unavailable: " + exception.Message;
        }
        finally { appearanceGate.Release(); }
    }

    /// <summary>Changes the effective setting for the current tab or an existing exact-site override.</summary>
    private async void ForceDark_Click(object sender, RoutedEventArgs e)
    {
        if (changingDark || disposed || SystemParameters.HighContrast) return;
        SetEffectiveAppearance(EffectiveAppearance with { Enabled = ForceDarkToggle.IsChecked == true, UseSchedule = false });
        await RefreshAppearanceAsync();
    }

    /// <summary>Applies optional browser-only restrictions without modifying Windows recovery shortcuts.</summary>
    internal void ApplyFocusRestrictions()
    {
        if (disposed || Browse.CoreWebView2 is not { } core)
            return;
        try
        {
            core.Settings.AreDefaultContextMenusEnabled = !owner.FocusRestrictionsEnabled;
            core.Settings.AreBrowserAcceleratorKeysEnabled = !owner.FocusRestrictionsEnabled;
            core.Settings.AreDevToolsEnabled = !owner.FocusRestrictionsEnabled || !owner.LegacyLocalKeys;
        }
        catch (Exception exception)
        {
            Status.Text = "Browser preference unavailable: " + exception.Message;
        }
    }

    /// <summary>Refreshes navigation button availability.</summary>
    private void UpdateNavigation()
    {
        BackButton.IsEnabled = Browse.CoreWebView2?.CanGoBack == true;
        ForwardButton.IsEnabled = Browse.CoreWebView2?.CanGoForward == true;
    }

    /// <summary>Moves to the preceding browser history entry.</summary>
    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (Browse.CoreWebView2?.CanGoBack == true)
            Browse.CoreWebView2.GoBack();
    }

    /// <summary>Moves to the next browser history entry.</summary>
    private void Forward_Click(object sender, RoutedEventArgs e)
    {
        if (Browse.CoreWebView2?.CanGoForward == true)
            Browse.CoreWebView2.GoForward();
    }

    /// <summary>Reloads the current document.</summary>
    private void Reload_Click(object sender, RoutedEventArgs e) => Browse.CoreWebView2?.Reload();

    /// <summary>Requests cancellation of the current load without navigating or closing the browser.</summary>
    private void StopNavigation_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || visibleNavigationId is null || Browse.CoreWebView2 is not { } core) return;
        try
        {
            core.Stop();
            if (visibleNavigationId is not null) LoadState.Text = "Stopping…";
        }
        catch (Exception exception) { BrowserFeedback.Text = "Could not stop loading: " + exception.Message; }
    }

    /// <summary>Returns to the explicitly configured resource, never an inferred or arbitrary URL.</summary>
    private void Home_Click(object sender, RoutedEventArgs e)
    {
        if (!disposed && initialUrl is not null && FocusTasks.TryWebUri(initialUrl, out Uri? uri))
            Browse.Source = uri!;
    }

    /// <summary>Toggles audio for this browser tab without changing playback in other tools.</summary>
    private void Mute_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || Browse.CoreWebView2 is not { } core)
            return;
        try
        {
            core.IsMuted = !core.IsMuted;
            MuteItem.Header = core.IsMuted ? "Unmute this tab" : "Mute this tab";
            QuickMuteButton.Content = core.IsMuted ? "Unmute tab" : "Mute tab";
            WorkspaceIcons.SetGlyph(QuickMuteButton, core.IsMuted ? "Volume" : "Mute");
            WorkspaceIcons.SetGlyph(MuteItem, core.IsMuted ? "Volume" : "Mute");
        }
        catch (Exception exception) { Status.Text = "Could not change tab audio: " + exception.Message; }
    }

    /// <summary>Increases the local WebView zoom without navigating away.</summary>
    private void ZoomIn_Click(object sender, RoutedEventArgs e) => SetZoom(Browse.ZoomFactor + 0.1);

    /// <summary>Decreases the local WebView zoom without navigating away.</summary>
    private void ZoomOut_Click(object sender, RoutedEventArgs e) => SetZoom(Browse.ZoomFactor - 0.1);

    /// <summary>Restores the local WebView zoom to 100 percent.</summary>
    private void ZoomReset_Click(object sender, RoutedEventArgs e) => SetZoom(1);

    /// <summary>Applies a bounded zoom factor through WebView2's supported presentation API.</summary>
    /// <param name="factor">Requested scale, between 50 and 200 percent after clamping.</param>
    private void SetZoom(double factor)
    {
        if (disposed || Browse.CoreWebView2 is null)
            return;
        try { Browse.ZoomFactor = Math.Clamp(Math.Round(factor, 2), 0.5, 2); RefreshZoomControls(); }
        catch (Exception exception) { Status.Text = "Could not change page zoom: " + exception.Message; }
    }

    /// <summary>Updates visible zoom bounds and the exact current reset label.</summary>
    private void RefreshZoomControls()
    {
        double factor = Browse.ZoomFactor;
        ZoomValueButton.Content = $"{factor:P0}";
        ZoomLessButton.IsEnabled = ZoomOutItem.IsEnabled = factor > 0.5001;
        ZoomMoreButton.IsEnabled = ZoomInItem.IsEnabled = factor < 1.9999;
        ZoomValueButton.IsEnabled = ZoomResetItem.IsEnabled = Math.Abs(factor - 1) > .0001;
    }

    /// <summary>Opens the current address in an independent tab without cloning page state.</summary>
    private void DuplicatePage_Click(object sender, RoutedEventArgs e) => owner.DuplicateWorkspacePage(this);

    /// <summary>Opens the existing explicit new-tab URL prompt without changing the current page.</summary>
    private void OpenUrl_Click(object sender, RoutedEventArgs e) => owner.PromptWorkspaceUrl();

    /// <summary>Copies the current title and HTTP(S) address as a plain-text reference.</summary>
    private void CopyPageReference_Click(object sender, RoutedEventArgs e)
    {
        if (!FocusTasks.TryWebUri(Address.Text, out Uri? address))
        {
            BrowserFeedback.Text = "No HTTP(S) page address to copy.";
            return;
        }
        try
        {
            Clipboard.SetText((Browse.CoreWebView2?.DocumentTitle ?? Title.Text) + Environment.NewLine + address!.AbsoluteUri);
            BrowserFeedback.Text = "Page title and address copied.";
        }
        catch (Exception exception) { BrowserFeedback.Text = "Could not copy page reference: " + exception.Message; }
    }

    /// <summary>Displays a read-only snapshot of this tab without reading page contents.</summary>
    private void PageInformation_Click(object sender, RoutedEventArgs e)
    {
        if (disposed) return;
        try
        {
            var core = Browse.CoreWebView2;
            string report = $"Title: {core?.DocumentTitle ?? Title.Text}\nAddress: {Address.Text}\nResource: {initialUrl ?? "Temporary tab"}" +
                $"\nLoad: {LoadState.Text}\nZoom: {Browse.ZoomFactor:P0}\nForce dark: {forceDark}\nMuted: {core?.IsMuted.ToString() ?? "Unavailable"}" +
                $"\nBack available: {core?.CanGoBack == true}\nForward available: {core?.CanGoForward == true}\nStatus: {Status.Text}";
            WorkspaceDialog.ShowReport(owner, "Browser page information", report);
        }
        catch (Exception exception) { BrowserFeedback.Text = "Could not read page information: " + exception.Message; }
    }

    /// <summary>Copies the visible address only on explicit request; no browsing log is retained.</summary>
    private void CopyAddress_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Address.Text))
            return;
        try { Clipboard.SetText(Address.Text); BrowserFeedback.Text = "URL copied."; }
        catch (Exception exception) { BrowserFeedback.Text = "Could not copy the address: " + exception.Message; }
    }

    /// <summary>Opens the current HTTP(S) page using the default system browser.</summary>
    private void External_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (FocusTasks.TryWebUri(Address.Text, out Uri? uri) || FocusTasks.TryWebUri(initialUrl ?? "", out uri))
                using (Process? process = Process.Start(new ProcessStartInfo(uri!.AbsoluteUri) { UseShellExecute = true })) { }
            else
                Status.Text = "No HTTP(S) page is available to open externally.";
        }
        catch (Exception exception)
        {
            Status.Text = "Could not open the external browser: " + exception.Message;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        StopPageSpeech();
        appearanceTimer?.Stop();
        ReleaseAdBlocking();
        Browse.Dispose();
    }
}
