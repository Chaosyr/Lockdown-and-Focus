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
    /// <summary>Whether this view has been disposed.</summary>
    private bool disposed;
    /// <summary>Initialization task used by WebView2 popup deferrals.</summary>
    internal Task Ready { get; }
    /// <summary>Whether the view is a browser-created popup tab.</summary>
    internal bool IsPopup => initialUrl is null;

    /// <summary>Creates a browser view using the shared personal WebView2 profile.</summary>
    /// <param name="owner">Owning workspace.</param>
    /// <param name="url">Configured website, or null for a popup.</param>
    /// <param name="title">Initial display title.</param>
    public Browser(MainWindow owner, string? url, string title)
    {
        InitializeComponent();
        this.owner = owner;
        initialUrl = url;
        Title.Text = title;
        Address.Text = url ?? "";
        Ready = InitializeBrowser();
        // Observe failures for configured tabs as well as popup callers.
        _ = ObserveInitialization();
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
                Status.Text = "Embedded browser unavailable: " + exception.Message + " Use Open externally or install the Microsoft Edge WebView2 Runtime.";
        }
    }

    /// <summary>Initializes WebView2 and wires navigation events.</summary>
    private async Task InitializeBrowser()
    {
        Status.Text = "Starting embedded browser…";
        string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LockdownAndFocus_Cache");
        var pending = environment ??= CoreWebView2Environment.CreateAsync(null, cache);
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
        core.NavigationStarting += (_, args) =>
        {
            if (args.Uri != "about:blank" && !FocusTasks.TryWebUri(args.Uri, out _))
            {
                args.Cancel = true;
                Status.Text = "Unsupported navigation protocol. Use a normal HTTP(S) website.";
            }
        };
        core.SourceChanged += (_, _) => Address.Text = core.Source;
        core.HistoryChanged += (_, _) => UpdateNavigation();
        core.DocumentTitleChanged += (_, _) => Title.Text = core.DocumentTitle;
        core.NavigationCompleted += (_, args) =>
        {
            Status.Text = args.IsSuccess ? "" : "Navigation failed: " + args.WebErrorStatus;
            UpdateNavigation();
        };
        core.NewWindowRequested += async (_, args) =>
        {
            using var deferral = args.GetDeferral();
            try
            {
                await owner.OpenPopup(args);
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
        ReloadButton.IsEnabled = true;
        Status.Text = "";
        if (initialUrl is not null && FocusTasks.TryWebUri(initialUrl, out Uri? uri))
            Browse.Source = uri!;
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
        Browse.Dispose();
    }
}
