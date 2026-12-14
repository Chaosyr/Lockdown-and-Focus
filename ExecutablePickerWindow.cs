using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Lockdown_and_Focus;

/// <summary>Locates a specified executable using metadata or an explicit cancellable filesystem search.</summary>
internal sealed class ExecutablePickerWindow : Window
{
    /// <summary>Exact executable path explicitly selected by the operator.</summary>
    internal string? Result { get; private set; }

    /// <summary>Creates a picker with an optional prefilled executable name.</summary>
    /// <param name="initialName">Exact filename, or empty for a generic search.</param>
    internal ExecutablePickerWindow(string initialName)
    {
        Title = "Find executable";
        Width = 800;
        Height = 560;
        MinWidth = 420;
        MinHeight = 300;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading("Find an executable", "Search");
        header.Children.Add(new TextBlock { Text = "Executable filename (for example, rider64.exe)", TextWrapping = TextWrapping.Wrap });
        var name = new TextBox { Text = initialName, IsReadOnly = ExecutableFileSearch.IsName(initialName), Margin = new Thickness(0, 4, 0, 8) };
        header.Children.Add(name);
        var status = new TextBlock { Text = "Search registered and running applications, or choose a directory.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        header.Children.Add(status);
        var progress = new ProgressBar { IsIndeterminate = true, Height = 5, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 8) };
        WorkspaceDashboard.Accent(progress);
        header.Children.Add(progress);
        var searchActions = new WrapPanel();
        header.Children.Add(searchActions);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var footer = new StackPanel();
        var selection = new TextBlock { Text = "No executable selected.", TextWrapping = TextWrapping.Wrap };
        footer.Children.Add(selection);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        var choices = new ListBox();
        WorkspaceDialog.WrapList(choices);
        root.Children.Add(WorkspaceDialog.Surface(choices, 4));
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CancellationTokenSource? pending = null;
        bool closed = false;
        Button ButtonFor(string label, Panel? destination = null)
        {
            var button = new Button { Content = label, Margin = new Thickness(0, 4, 8, 4), Padding = WorkspaceDialog.ButtonPadding };
            WorkspaceIcons.SetGlyph(button, label is "Cancel" or "Stop search" ? "Close" : label == "Use selected" ? "Check" : "Search");
            (destination ?? actions).Children.Add(button);
            return button;
        }
        var registered = ButtonFor("Find registered", searchActions);
        var folder = ButtonFor("Search folder…", searchActions);
        var drives = ButtonFor("Search local drives…", searchActions);
        var stop = ButtonFor("Stop search", searchActions);
        var browse = ButtonFor("Browse executable…", searchActions);
        var accept = ButtonFor("Use selected");
        var cancel = ButtonFor("Cancel");
        stop.IsEnabled = false;
        cancel.IsCancel = true;
        void UpdateSelection()
        {
            accept.IsEnabled = choices.SelectedItem is string && pending is null;
            selection.Text = choices.SelectedItem is string path ? "Selected executable:" + Environment.NewLine + path : "No executable selected.";
        }
        choices.SelectionChanged += (_, _) => UpdateSelection();
        UpdateSelection();
        async Task Search(string[]? roots)
        {
            if (pending is not null)
                return;
            string requested = name.Text.Trim();
            if (!ExecutableFileSearch.IsName(requested))
            {
                status.Text = "Enter a single exact .exe filename, without a directory or wildcard.";
                return;
            }
            using var source = new CancellationTokenSource();
            pending = source;
            registered.IsEnabled = folder.IsEnabled = drives.IsEnabled = browse.IsEnabled = name.IsEnabled = false;
            stop.IsEnabled = true;
            progress.Visibility = Visibility.Visible;
            UpdateSelection();
            status.Text = roots is null ? "Checking Windows application metadata…" : "Searching selected directories. You can stop the search.";
            try
            {
                string[] found;
                string detail;
                if (roots is null)
                {
                    found = await Task.Run(() => ExecutableDiscovery.Find(requested, source.Token), source.Token);
                    detail = "Metadata search finished.";
                }
                else
                {
                    var result = await Task.Run(() => ExecutableFileSearch.Find(requested, roots, 250000, source.Token), source.Token);
                    found = result.Paths;
                    detail = $"Visited {result.Visited:N0} directories; skipped {result.Skipped:N0} inaccessible or linked directories." +
                        (result.Limited ? " Search limit reached; choose a smaller folder for additional coverage." : "");
                }
                if (closed)
                    return;
                foreach (string path in found)
                    paths.Add(path);
                string? previous = choices.SelectedItem as string;
                choices.ItemsSource = paths.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
                choices.SelectedItem = previous is not null && paths.Contains(previous) ? previous : null;
                status.Text = $"{paths.Count} matching executable(s). {detail}";
            }
            catch (OperationCanceledException) { if (!closed) status.Text = "Search cancelled. Previous results remain available."; }
            catch (Exception exception) { if (!closed) status.Text = "Search failed: " + exception.Message; }
            finally
            {
                pending = null;
                if (!closed)
                {
                    registered.IsEnabled = folder.IsEnabled = drives.IsEnabled = browse.IsEnabled = name.IsEnabled = true;
                    stop.IsEnabled = false;
                    progress.Visibility = Visibility.Collapsed;
                    UpdateSelection();
                }
            }
        }
        name.TextChanged += (_, _) => { paths.Clear(); choices.ItemsSource = null; UpdateSelection(); };
        registered.Click += async (_, _) => await Search(null);
        folder.Click += async (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Choose directory to search" };
            if (dialog.ShowDialog(this) == true)
                await Search(new[] { dialog.FolderName });
        };
        drives.Click += async (_, _) =>
        {
            if (FocusDialog.Confirm(this, "Search accessible folders on all local fixed drives for this exact filename? This can be slow. Network and removable drives are excluded.", "Search local drives"))
                await Search(ExecutableDiscovery.FixedRoots());
        };
        stop.Click += (_, _) => pending?.Cancel();
        browse.Click += (_, _) =>
        {
            var dialog = new OpenFileDialog { Filter = "Windows executables|*.exe", CheckFileExists = true };
            if (dialog.ShowDialog(this) != true)
                return;
            if (!ExecutableFileSearch.IsName(Path.GetFileName(dialog.FileName)) ||
                (ExecutableFileSearch.IsName(name.Text.Trim()) && !string.Equals(Path.GetFileName(dialog.FileName), name.Text.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                status.Text = "Select the requested executable filename, or clear the name for a generic selection.";
                return;
            }
            Result = dialog.FileName;
            DialogResult = true;
        };
        accept.Click += (_, _) =>
        {
            if (choices.SelectedItem is not string path || !File.Exists(path) ||
                !string.Equals(Path.GetFileName(path), name.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                status.Text = "The selected executable is no longer available or does not match the requested filename. Search again.";
                return;
            }
            Result = path;
            DialogResult = true;
        };
        cancel.Click += (_, _) => DialogResult = false;
        Closed += (_, _) => { closed = true; pending?.Cancel(); };
        Content = root;
        Loaded += async (_, _) =>
        {
            if (ExecutableFileSearch.IsName(initialName))
                await Search(null);
        };
    }
}
