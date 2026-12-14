using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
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
    /// <summary>Cancellation for pending window discovery.</summary>
    private CancellationTokenSource? discovery;
    /// <summary>Whether the view has been released.</summary>
    private bool disposed;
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
        Status.Text = LaunchButton.IsEnabled ? "Launch the configured application to embed its compatible main window." :
            "Executable not found. Edit the task configuration to update its path.";
        Loaded += (_, _) =>
        {
            if (selected && !disposed && process is not null && discovery is null)
                Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
        };
        Unloaded += (_, _) => Deactivate();
    }

    /// <summary>Marks the view selected before WPF creates its native host.</summary>
    internal void ActivateView()
    {
        selected = true;
        manuallyReleased = false;
        if (IsLoaded && !disposed && process is not null && discovery is null)
            Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
    }

    /// <summary>Starts or reattaches the selected directly launched program.</summary>
    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || discovery is not null)
            return;
        manuallyReleased = false;
        try
        {
            if (process is not null && !process.HasExited)
            {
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
            process = Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(path)!
            });
            if (process is null)
                throw new InvalidOperationException("The application did not return a process.");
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
        if (disposed || discovery is not null || host.IsAttached)
            return;
        manuallyReleased = false;
        try
        {
            var candidates = RunningApplications.Find(path);
            if (candidates.Count == 0)
            {
                Status.Text = "No accessible matching executable with a main window was found.";
                return;
            }
            var list = new ListBox { ItemsSource = candidates, DisplayMemberPath = "Label", Margin = new Thickness(8), SelectedIndex = 0 };
            var dialog = new Window { Owner = Window.GetWindow(this), Title = "Select running application", Width = 560, Height = 360, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var layout = new DockPanel { Margin = new Thickness(12) };
            var accept = new Button { Content = "Embed selected window", Padding = new Thickness(12), Margin = new Thickness(8), IsDefault = true };
            DockPanel.SetDock(accept, Dock.Bottom);
            layout.Children.Add(accept);
            layout.Children.Add(list);
            accept.Click += (_, _) =>
            {
                if (list.SelectedItem is RunningApplications.Entry)
                    dialog.DialogResult = true;
            };
            dialog.Content = layout;
            if (dialog.ShowDialog() != true || list.SelectedItem is not RunningApplications.Entry chosen)
                return;
            Process selected = Process.GetProcessById(chosen.Id);
            if (!RunningApplications.Matches(selected, path, chosen.StartTime))
            {
                selected.Dispose();
                throw new InvalidOperationException("The selected process changed or is no longer accessible.");
            }
            try { host.Detach(); }
            catch { selected.Dispose(); throw; }
            process?.Dispose();
            process = selected;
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
        if (disposed || !selected || manuallyReleased || !IsLoaded || discovery is not null || process is null || host.IsAttached)
            return;
        using var source = new CancellationTokenSource();
        discovery = source;
        LaunchButton.IsEnabled = false;
        AttachButton.IsEnabled = false;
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
                launched.Refresh();
                IntPtr handle = launched.MainWindowHandle;
                if (handle != IntPtr.Zero && host.IsReady)
                {
                    host.Attach(handle, launched.Id);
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
                AttachButton.IsEnabled = LaunchButton.IsEnabled && !host.IsAttached;
                DetachButton.IsEnabled = host.IsAttached;
                if (source.IsCancellationRequested && selected && !manuallyReleased && IsLoaded && process is not null && !host.IsAttached)
                    Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
            }
        }
    }

    /// <summary>Releases the native application before switching away from this tab.</summary>
    /// <returns>True when the native window has been released or no window was attached.</returns>
    internal bool Deactivate()
    {
        selected = false;
        discovery?.Cancel();
        try
        {
            host.Detach();
            DetachButton.IsEnabled = false;
            AttachButton.IsEnabled = !disposed && File.Exists(path);
            if (!disposed && process is not null)
                Status.Text = "Released to the desktop. Select this tab again to re-embed the same process.";
            return true;
        }
        catch (Exception exception)
        {
            Status.Text = "Window restoration needs attention: " + exception.Message;
            return false;
        }
    }

    /// <summary>Explicitly restores the application to its original desktop window.</summary>
    private void Detach_Click(object sender, RoutedEventArgs e)
    {
        Deactivate();
        // The tab is still selected; an explicit Launch action may embed it again.
        manuallyReleased = true;
        selected = true;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        Deactivate();
        HostSlot.Content = null;
        host.Dispose();
        process?.Dispose();
    }
}
