using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>
/// Hosts a compatible directly launched desktop window in a dedicated native WPF child host.
/// </summary>
/// <remarks>Existing processes require explicit selection and exact executable-path verification. Incompatible programs remain normal desktop applications.</remarks>
public partial class Apps : UserControl, IDisposable
{
    /// <summary>Exact configured executable path.</summary>
    private readonly string path;
    /// <summary>Dedicated native surface for the current tab.</summary>
    private readonly EmbeddedWindowHost host = new();
    /// <summary>Process directly launched or explicitly selected for this tab.</summary>
    private Process? process;
    /// <summary>Creation time of the chosen process.</summary>
    private DateTime processStarted;
    /// <summary>Specific selected window, retained across tab changes.</summary>
    private IntPtr preferredWindow;
    /// <summary>Periodic health check while the tab is visible.</summary>
    private readonly DispatcherTimer healthTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    /// <summary>Whether a user-requested graceful restart is pending.</summary>
    private bool restarting;
    /// <summary>Cancellation for pending window discovery.</summary>
    private CancellationTokenSource? discovery;
    /// <summary>Whether the view has been released.</summary>
    private bool disposed;
    /// <summary>Prevents queued attachment or relaunch during permanent tab cleanup.</summary>
    private bool releasingPermanently;
    /// <summary>Whether this tab is the selected workspace view.</summary>
    private bool selected;
    /// <summary>Whether the operator explicitly released the window while keeping this tab selected.</summary>
    private bool manuallyReleased;

    /// <summary>Creates an embedded desktop application view.</summary>
    /// <param name="path">Configured executable path.</param>
    /// <param name="title">Visible tool name.</param>
    public Apps(string path, string title)
    {
        InitializeComponent();
        this.path = path;
        Title.Text = title;
        Target.Text = path;
        HostSlot.Content = host;
        LaunchButton.IsEnabled = File.Exists(path);
        AttachButton.IsEnabled = LaunchButton.IsEnabled;
        Status.Text = LaunchButton.IsEnabled ? (JetBrainsInstallations.IsLauncher(path) ?
            "Launch the IDE, open a project, then select its project window using Select application window." :
            "Launch the configured application to embed its compatible main window.") :
            "Executable not found. Edit the task configuration to update its path.";
        Loaded += (_, _) =>
        {
            if (selected && !disposed && process is not null && discovery is null)
                Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
        };
        healthTimer.Tick += (_, _) => CheckHost();
        Unloaded += (_, _) => Deactivate();
    }

    /// <summary>Marks the view selected before WPF creates its native host.</summary>
    internal void ActivateView()
    {
        if (disposed || releasingPermanently)
            return;
        selected = true;
        manuallyReleased = false;
        healthTimer.Start();
        if (IsLoaded && !disposed && process is not null && discovery is null)
            Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
    }

    /// <summary>Starts or reattaches the selected directly launched program.</summary>
    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || releasingPermanently || discovery is not null || restarting)
            return;
        manuallyReleased = false;
        try
        {
            if (process is not null && !process.HasExited)
            {
                if (JetBrainsInstallations.IsLauncher(path) && preferredWindow == IntPtr.Zero)
                {
                    Status.Text = "Open the desired IDE project, then use Select application window to choose its window.";
                    return;
                }
                await AttachAsync();
                return;
            }
            if (!Path.IsPathFullyQualified(path) || !File.Exists(path) ||
                !Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose an existing absolute executable path.");
            if (!FocusDialog.Confirm(Window.GetWindow(this), "Launch and attempt to embed this application?\n\n" + path +
                "\n\nUnsupported windows remain on the desktop. Save your work before closing the host.",
                "Launch application"))
                return;
            host.Detach();
            process?.Dispose();
            process = null;
            preferredWindow = IntPtr.Zero;
            process = Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(path)!
            });
            if (process is null)
                throw new InvalidOperationException("The application did not return a process.");
            processStarted = process.StartTime;
            if (JetBrainsInstallations.IsLauncher(path))
            {
                Status.Text = "IDE launch requested. Wait for the project to open, then use Select application window. Splash screens and launcher handoffs are not attached automatically.";
                return;
            }
            await AttachAsync();
        }
        catch (Exception exception)
        {
            Status.Text = "Unable to launch: " + exception.Message;
        }
    }

    /// <summary>Allows explicit selection of a running instance of the exact configured executable.</summary>
    private async void Attach_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || releasingPermanently || discovery is not null || restarting)
            return;
        try
        {
            var candidates = RunningApplications.Find(path);
            if (candidates.Count == 0)
            {
                Status.Text = host.IsAttached ? "No other accessible matching window was found. The current window remains embedded." :
                    "No accessible matching executable with a main window was found.";
                return;
            }
            var list = new ListBox { ItemsSource = candidates, DisplayMemberPath = "Label", Margin = new Thickness(8), SelectedIndex = 0 };
            var dialog = new Window { Owner = Window.GetWindow(this), Title = "Select running application", Width = 560, Height = 360, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var layout = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
            var accept = new Button { Content = "Embed selected window", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 8, 8, 0), IsDefault = true };
            DockPanel.SetDock(accept, Dock.Bottom);
            layout.Children.Add(accept);
            layout.Children.Add(list);
            accept.Click += (_, _) =>
            {
                if (list.SelectedItem is RunningApplications.Entry)
                    dialog.DialogResult = true;
            };
            var hint = new TextBlock { Text = "Choose another window of this exact executable. The current window is released only after confirmation.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8) };
            DockPanel.SetDock(hint, Dock.Top);
            layout.Children.Insert(0, hint);
            dialog.Content = layout;
            if (WorkspaceDialog.Show(dialog, Window.GetWindow(this)) != true || list.SelectedItem is not RunningApplications.Entry chosen)
                return;
            Process selected = Process.GetProcessById(chosen.Id);
            if (!RunningApplications.Matches(selected, path, chosen.StartTime) || !RunningApplications.IsCandidate(chosen.Handle, chosen.Id))
            {
                selected.Dispose();
                throw new InvalidOperationException("The selected process changed or is no longer accessible.");
            }
            try { host.Detach(); }
            catch { selected.Dispose(); throw; }
            process?.Dispose();
            process = selected;
            processStarted = chosen.StartTime;
            preferredWindow = chosen.Handle;
            manuallyReleased = false;
            await AttachAsync();
        }
        catch (Exception exception)
        {
            Status.Text = "Unable to embed running application: " + exception.Message;
        }
    }

    /// <summary>Waits for a selected process window without blocking the dispatcher.</summary>
    private async Task AttachAsync()
    {
        if (disposed || releasingPermanently || !selected || manuallyReleased || !IsLoaded || discovery is not null || process is null || host.IsAttached || restarting)
            return;
        if (JetBrainsInstallations.IsLauncher(path) && preferredWindow == IntPtr.Zero)
        {
            Status.Text = "Select the exact IDE project window using Select application window.";
            return;
        }
        using var source = new CancellationTokenSource();
        discovery = source;
        LaunchButton.IsEnabled = false;
        AttachButton.IsEnabled = false;
        RefreshButton.IsEnabled = false;
        RestartButton.IsEnabled = false;
        Status.Text = "Looking for a compatible main window…";
        try
        {
            Process launched = process;
            if (launched.HasExited)
            {
                host.Detach();
                Status.Text = "The application has closed. Launch it again to embed a new instance.";
                return;
            }
            for (int attempt = 0; attempt < 100; attempt++)
            {
                source.Token.ThrowIfCancellationRequested();
                if (!selected || !IsLoaded)
                    return;
                if (launched.HasExited)
                    break;
                if (!RunningApplications.Matches(launched, path, processStarted))
                    break;
                IntPtr handle = preferredWindow;
                if (handle != IntPtr.Zero && !RunningApplications.IsCandidate(handle, launched.Id))
                {
                    Status.Text = "The selected window is no longer available. Choose another exact window using Select application window.";
                    return;
                }
                if (handle == IntPtr.Zero)
                {
                    var windows = RunningApplications.Windows(launched.Id);
                    if (windows.Count > 1)
                    {
                        Status.Text = "Multiple windows found. Choose the exact document or window using Select application window.";
                        return;
                    }
                    handle = windows.Count == 1 ? windows[0].Handle : IntPtr.Zero;
                }
                if (handle != IntPtr.Zero && host.IsReady)
                {
                    host.Attach(handle, launched.Id);
                    preferredWindow = handle;
                    DetachButton.IsEnabled = true;
                    Status.Text = "Application embedded. Switching tabs or releasing it restores its desktop window.";
                    return;
                }
                await Task.Delay(150, source.Token);
            }
            Status.Text = "No compatible main window was found in the launched process. The application may use another process or a single-instance launcher.";
        }
        catch (OperationCanceledException)
        {
            if (!disposed)
                Status.Text = "Embedding cancelled; the application was not closed.";
        }
        catch (Exception exception)
        {
            Status.Text = "Embedding unavailable: " + exception.Message + " The application remains available on the desktop.";
        }
        finally
        {
            discovery = null;
            if (!disposed)
            {
                LaunchButton.IsEnabled = File.Exists(path);
                AttachButton.IsEnabled = LaunchButton.IsEnabled;
                DetachButton.IsEnabled = host.IsAttached;
                RefreshButton.IsEnabled = true;
                RestartButton.IsEnabled = true;
                if (source.IsCancellationRequested && selected && !manuallyReleased && IsLoaded && process is not null && !host.IsAttached)
                    Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
            }
        }
    }

    /// <summary>Releases the native application before switching away from this tab.</summary>
    /// <returns>True when the native window has been released or no window was attached.</returns>
    /// <param name="keepBehind">Whether to place the restored window behind the active workspace once.</param>
    internal bool Deactivate(bool keepBehind = true)
    {
        selected = false;
        healthTimer.Stop();
        discovery?.Cancel();
        try
        {
            IntPtr behind = keepBehind && !releasingPermanently && Window.GetWindow(this) is { } workspace
                ? new WindowInteropHelper(workspace).Handle : IntPtr.Zero;
            host.Detach(behind);
            DetachButton.IsEnabled = false;
            AttachButton.IsEnabled = !disposed && File.Exists(path);
            if (!disposed && process is not null)
                Status.Text = "Released to the desktop. Select this tab again to re-embed the same process.";
            return true;
        }
        catch (Exception exception)
        {
            Status.Text = "Window restoration needs attention: " + exception.Message;
            if (!disposed && !releasingPermanently && IsLoaded)
            {
                selected = true;
                healthTimer.Start();
            }
            return false;
        }
    }

    /// <summary>Explicitly restores the application to its original desktop window.</summary>
    private void Detach_Click(object sender, RoutedEventArgs e)
    {
        if (!Deactivate())
            return;
        // The tab is still selected; an explicit Launch action may embed it again.
        manuallyReleased = true;
        selected = true;
        healthTimer.Start();
    }

    /// <summary>Copies local window diagnostics without activating or changing the selected application.</summary>
    private void CopyDiagnostics_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            int id = process is not null && RunningApplications.Matches(process, path, processStarted) ? process.Id : 0;
            IntPtr workspace = Window.GetWindow(this) is { } owner ? new WindowInteropHelper(owner).Handle : IntPtr.Zero;
            Clipboard.SetText(host.DescribeLifecycle(preferredWindow, id, workspace));
            Status.Text = "Window diagnostics copied. No window titles, paths or input contents are included.";
        }
        catch (Exception exception)
        {
            Status.Text = "Could not copy diagnostics: " + exception.Message;
        }
    }

    /// <summary>Clears a stale native handle without ending the task or acquiring another process.</summary>
    private void CheckHost()
    {
        if (disposed || !selected || restarting || discovery is not null || !host.IsAttached || host.HasLiveChild)
            return;
        try
        {
            host.Detach();
            DetachButton.IsEnabled = false;
            AttachButton.IsEnabled = File.Exists(path);
            Status.Text = "The embedded window changed or closed. Refresh embedding, select another window or relaunch.";
        }
        catch (Exception exception) { Status.Text = "Window restoration needs attention: " + exception.Message; }
    }

    /// <summary>Releases and reattaches the same selected window without closing the application or task.</summary>
    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || restarting || discovery is not null)
            return;
        if (!Deactivate())
        {
            selected = true;
            healthTimer.Start();
            return;
        }
        selected = true;
        manuallyReleased = false;
        healthTimer.Start();
        if (process is null || process.HasExited)
        {
            preferredWindow = IntPtr.Zero;
            Status.Text = "No live selected process. Launch or select a running application.";
            return;
        }
        await AttachAsync();
    }

    /// <summary>Requests ordinary application closure so document save dialogs remain available; never kills a process.</summary>
    private async void Restart_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || restarting || discovery is not null)
            return;
        if (process is null || process.HasExited)
        {
            Launch_Click(sender, e);
            return;
        }
        if (!FocusDialog.Confirm(Window.GetWindow(this), "Release this application and request normal closure? Save any unsaved work in the application's own dialogs. If it stays open, relaunch is cancelled.", "Close and relaunch"))
            return;
        if (!Deactivate(keepBehind: false))
        {
            selected = true;
            healthTimer.Start();
            return;
        }
        selected = true;
        manuallyReleased = true;
        restarting = true;
        RestartButton.IsEnabled = false;
        LaunchButton.IsEnabled = false;
        AttachButton.IsEnabled = false;
        RefreshButton.IsEnabled = false;
        try
        {
            Process target = process;
            if (!RunningApplications.Matches(target, path, processStarted) || !RunningApplications.RequestClose(preferredWindow, target.Id))
            {
                Status.Text = "Normal close was not accepted. Close the application yourself or select a window.";
                return;
            }
            Status.Text = "Waiting for normal application closure. Use the application’s own save dialogs if needed.";
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await target.WaitForExitAsync(timeout.Token);
            if (!disposed && !releasingPermanently && selected)
            {
                restarting = false;
                Launch_Click(sender, e);
            }
        }
        catch (OperationCanceledException) { if (!disposed) Status.Text = "The application remains open. No force quit was performed."; }
        catch (Exception exception) { if (!disposed) Status.Text = "Restart unavailable: " + exception.Message; }
        finally
        {
            restarting = false;
            if (!disposed)
            {
                RestartButton.IsEnabled = discovery is null;
                LaunchButton.IsEnabled = discovery is null && File.Exists(path);
                AttachButton.IsEnabled = LaunchButton.IsEnabled;
                RefreshButton.IsEnabled = discovery is null;
                if (selected) healthTimer.Start();
            }
        }
    }

    /// <summary>Cancels pending attachment and restores the external window before host disposal.</summary>
    /// <returns>True when restoration succeeded or no foreign window remains tracked.</returns>
    internal bool PrepareForRelease()
    {
        releasingPermanently = true;
        manuallyReleased = true;
        return Deactivate();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (disposed)
            return;
        PrepareForRelease();
        disposed = true;
        HostSlot.Content = null;
        host.Dispose();
        process?.Dispose();
    }
}
