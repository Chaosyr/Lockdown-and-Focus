using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>
/// Hosts a compatible directly launched desktop window in a dedicated native WPF child host.
/// </summary>
/// <remarks>Existing processes are never acquired by name. Incompatible programs remain normal desktop applications.</remarks>
public partial class Apps : UserControl, IDisposable
{
    /// <summary>Exact configured executable path.</summary>
    private readonly string path;
    /// <summary>Dedicated native surface for the current tab.</summary>
    private readonly EmbeddedWindowHost host = new();
    /// <summary>Process directly launched by this tab.</summary>
    private Process? process;
    /// <summary>Cancellation for pending window discovery.</summary>
    private CancellationTokenSource? discovery;
    /// <summary>Whether the view has been released.</summary>
    private bool disposed;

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
        Status.Text = LaunchButton.IsEnabled ? "Launch the configured application to embed its compatible main window." :
            "Executable not found. Edit the task configuration to update its path.";
        Loaded += (_, _) =>
        {
            if (!disposed && process is not null && discovery is null)
                Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
        };
        Unloaded += (_, _) => Deactivate();
    }

    /// <summary>Starts or reattaches the selected directly launched program.</summary>
    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || discovery is not null)
            return;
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
            if (MessageBox.Show(Window.GetWindow(this), "Launch and attempt to embed this application?\n\n" + path +
                "\n\nUnsupported windows remain on the desktop. Save your work before closing the host.",
                "Launch application", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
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

    /// <summary>Waits for a directly launched process window without blocking the dispatcher.</summary>
    private async Task AttachAsync()
    {
        if (disposed || !IsLoaded || discovery is not null || process is null || host.IsAttached)
            return;
        using var source = new CancellationTokenSource();
        discovery = source;
        LaunchButton.IsEnabled = false;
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
                DetachButton.IsEnabled = host.IsAttached;
            }
        }
    }

    /// <summary>Releases the native application before switching away from this tab.</summary>
    internal void Deactivate()
    {
        discovery?.Cancel();
        try
        {
            host.Detach();
            DetachButton.IsEnabled = false;
            if (!disposed && process is not null)
                Status.Text = "Released to the desktop. Select this tab again to re-embed the same process.";
        }
        catch (Exception exception)
        {
            Status.Text = "Window restoration needs attention: " + exception.Message;
        }
    }

    /// <summary>Explicitly restores the application to its original desktop window.</summary>
    private void Detach_Click(object sender, RoutedEventArgs e) => Deactivate();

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
