using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>
/// Launches an explicitly selected application without altering its native window or process ownership.
/// </summary>
public partial class Apps : UserControl
{
    /// <summary>Exact configured executable path.</summary>
    private readonly string path;

    /// <summary>Creates a desktop application launcher.</summary>
    /// <param name="path">Configured executable path.</param>
    /// <param name="title">Visible tool name.</param>
    public Apps(string path, string title)
    {
        InitializeComponent();
        this.path = path;
        Title.Text = title;
        Target.Text = path;
        LaunchButton.IsEnabled = File.Exists(path);
        if (!LaunchButton.IsEnabled)
            Status.Text = "Executable not found. Edit the task configuration to update its path.";
    }

    /// <summary>Starts the configured program only in response to an explicit user action.</summary>
    private void Launch_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!Path.IsPathFullyQualified(path) || !File.Exists(path) ||
                !Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose an existing absolute executable path.");
            if (MessageBox.Show(Window.GetWindow(this), "Launch this local executable?\n\n" + path,
                "Launch application", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            using Process? process = Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(path)!
            });
            Status.Text = "Launch requested. The application can be closed normally.";
        }
        catch (Exception exception)
        {
            Status.Text = "Unable to launch: " + exception.Message;
        }
    }
}
