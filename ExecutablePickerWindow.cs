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
        var name = new TextBox { Text = initialName, IsReadOnly = ExecutableFileSearch.IsName(initialName), Margin = new Thickness(0, 4, 0, 8) };
        header.Children.Add(new Label { Content = "Exact executable filename (e.g. rider64.exe)", Target = name, Padding = new Thickness(0, 4, 0, 0) });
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
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        footer.Children.Add(feedback);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        var choices = new ListBox();
        WorkspaceDialog.WrapList(choices);
        VirtualizingPanel.SetIsVirtualizing(choices, true);
        VirtualizingPanel.SetVirtualizationMode(choices, VirtualizationMode.Recycling);
        ScrollViewer.SetCanContentScroll(choices, true);
        System.Windows.Automation.AutomationProperties.SetName(choices, "Matching executable paths");
        var results = new DockPanel();
        var resultsHeader = new StackPanel();
        var resultFilter = WorkspacePicker.Search(resultsHeader, "Filter discovered paths", choices);
        var pathSort = new ComboBox { ItemsSource = new[] { "Path A–Z", "Filename A–Z", "Shortest path first", "Path Z–A", "Containing folder A–Z", "Longest path first" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        var advanced = new StackPanel();
        advanced.Children.Add(pathSort);
        advanced.Children.Insert(0, new Label { Content = "Sort discovered paths", Target = pathSort });
        var filterScope = new ComboBox { ItemsSource = new[] { "Entire path", "Containing folder only", "Filename only" }, SelectedIndex = 0 };
        advanced.Children.Add(new Label { Content = "Search within", Target = filterScope });
        advanced.Children.Add(filterScope);
        var matchCase = new CheckBox { Content = "Match case", Margin = new Thickness(0, 4, 0, 4) };
        advanced.Children.Add(matchCase);
        var origin = new ComboBox { ItemsSource = new[] { "Any discovery source", "Windows metadata", "Directory search" }, SelectedIndex = 0 };
        advanced.Children.Add(new Label { Content = "Discovery source", Target = origin });
        advanced.Children.Add(origin);
        resultsHeader.Children.Add(new Expander { Header = "Result filters and sorting", Content = advanced });
        var resultCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap) };
        resultsHeader.Children.Add(resultCount);
        DockPanel.SetDock(resultsHeader, Dock.Top);
        results.Children.Add(resultsHeader);
        results.Children.Add(choices);
        root.Children.Add(WorkspaceDialog.Surface(results, 8));
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var metadataPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var directoryPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? lastFolder = null;
        string[] displayed = Array.Empty<string>();
        bool resettingFilters = false;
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
        var resultActions = new WrapPanel();
        resultsHeader.Children.Add(new Expander { Header = "Result actions", Content = resultActions, Margin = new Thickness(0, 4, 0, 4) });
        var copyPath = WorkspacePicker.Action(resultActions, "Copy selected path", "Copy", () =>
        {
            if (choices.SelectedItem is not string path) return;
            WorkspacePicker.CopyText(path, message => feedback.Text = message);
        });
        var copyFolder = WorkspacePicker.Action(resultActions, "Copy containing folder", "Copy", () =>
        {
            if (choices.SelectedItem is string path && Path.GetDirectoryName(path) is string directory)
                WorkspacePicker.CopyText(directory, message => feedback.Text = message);
        });
        var copyFilename = WorkspacePicker.Action(resultActions, "Copy filename", "Copy", () =>
        {
            if (choices.SelectedItem is string path) WorkspacePicker.CopyText(Path.GetFileName(path), message => feedback.Text = message);
        });
        Button? copyVisible = null, copyVisibleFolders = null, repeatFolder = null, forget = null, forgetHidden = null, verify = null, deselect = null, containing = null;
        Button? clearResults = null;
        Button? resetFilters = null;
        clearResults = WorkspacePicker.Action(resultActions, "Clear discovered paths", "Delete", () =>
        {
            if (pending is not null) return;
            paths.Clear(); metadataPaths.Clear(); directoryPaths.Clear(); RefreshResults(); feedback.Text = "Discovered paths cleared; no files changed.";
        });
        resetFilters = WorkspacePicker.Action(resultActions, "Reset result filters", "Refresh", () =>
        {
            resettingFilters = true;
            try { resultFilter.Clear(); pathSort.SelectedIndex = filterScope.SelectedIndex = origin.SelectedIndex = 0; matchCase.IsChecked = false; }
            finally { resettingFilters = false; }
            RefreshResults(); resultFilter.Focus();
        });
        copyVisible = WorkspacePicker.Action(resultActions, "Copy visible paths", "Copy", () =>
        {
            if (displayed.Length > 0) WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed), message => feedback.Text = message);
        });
        copyVisibleFolders = WorkspacePicker.Action(resultActions, "Copy visible folders", "Copy", () =>
        {
            if (displayed.Length > 0) WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed.Select(path => Path.GetDirectoryName(path))
                .OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)), message => feedback.Text = message);
        });
        forget = WorkspacePicker.Action(resultActions, "Remove selected result", "Delete", () =>
        {
            if (pending is not null || choices.SelectedItem is not string path) return;
            paths.Remove(path); metadataPaths.Remove(path); directoryPaths.Remove(path);
            RefreshResults(); feedback.Text = "Removed from results only; no files changed.";
        });
        forgetHidden = WorkspacePicker.Action(resultActions, "Remove filtered-out results…", "Delete", () =>
        {
            if (pending is not null || displayed.Length == paths.Count || !FocusDialog.Confirm(this,
                $"Forget {paths.Count - displayed.Length} filtered-out results from this picker? No files will be changed.", "Remove hidden results")) return;
            var hidden = paths.Except(displayed, StringComparer.OrdinalIgnoreCase).ToArray();
            foreach (string path in hidden) { paths.Remove(path); metadataPaths.Remove(path); directoryPaths.Remove(path); }
            RefreshResults(); feedback.Text = "Filtered-out results removed from this picker only.";
        });
        verify = WorkspacePicker.Action(resultActions, "Check selected file", "Check", () =>
        {
            if (choices.SelectedItem is not string path) return;
            feedback.Text = File.Exists(path) ? "File exists now; embedding compatibility is not verified." : "File is missing or inaccessible; search again.";
        });
        deselect = WorkspacePicker.Action(resultActions, "Clear selection", "Close", () => { choices.SelectedIndex = -1; choices.Focus(); });
        containing = ButtonFor("Search selected folder…", resultActions);
        repeatFolder = ButtonFor("Repeat last folder search", resultActions);
        var cancel = ButtonFor("Cancel");
        stop.IsEnabled = false;
        cancel.IsCancel = true;
        void UpdateSelection()
        {
            accept.IsEnabled = choices.SelectedItem is string && pending is null;
            copyPath.IsEnabled = copyFolder.IsEnabled = copyFilename.IsEnabled = choices.SelectedItem is string;
            if (clearResults is not null)
                clearResults.IsEnabled = pending is null && paths.Count > 0;
            if (resetFilters is not null)
                resetFilters.IsEnabled = resultFilter.Text.Length > 0 || pathSort.SelectedIndex != 0 || filterScope.SelectedIndex != 0 || origin.SelectedIndex != 0 || matchCase.IsChecked == true;
            if (copyVisible is not null) copyVisible.IsEnabled = displayed.Length > 0;
            if (copyVisibleFolders is not null) copyVisibleFolders.IsEnabled = displayed.Length > 0;
            if (forget is not null) forget.IsEnabled = pending is null && choices.SelectedItem is string;
            if (forgetHidden is not null) forgetHidden.IsEnabled = pending is null && displayed.Length < paths.Count;
            if (verify is not null) verify.IsEnabled = choices.SelectedItem is string;
            if (deselect is not null) deselect.IsEnabled = choices.SelectedItem is string;
            if (containing is not null) containing.IsEnabled = pending is null && choices.SelectedItem is string;
            if (repeatFolder is not null) repeatFolder.IsEnabled = pending is null && lastFolder is not null && ExecutableFileSearch.IsName(name.Text.Trim());
            bool validName = ExecutableFileSearch.IsName(name.Text.Trim());
            registered.IsEnabled = folder.IsEnabled = drives.IsEnabled = validName && pending is null;
            selection.Text = choices.SelectedItem is string path ? $"Selected executable ({choices.SelectedIndex + 1}/{displayed.Length}):\n{path}\nDiscovered by: " +
                string.Join(" + ", new[] { metadataPaths.Contains(path) ? "Windows metadata" : "", directoryPaths.Contains(path) ? "directory search" : "" }.Where(value => value.Length > 0)) : "No executable selected.";
        }
        void RefreshResults()
        {
            if (resettingFilters) return;
            string? previous = choices.SelectedItem as string;
            string query = resultFilter.Text.Trim();
            var matches = paths.Where(path =>
            {
                if (origin.SelectedIndex == 1 && !metadataPaths.Contains(path) || origin.SelectedIndex == 2 && !directoryPaths.Contains(path)) return false;
                string candidate = filterScope.SelectedIndex switch { 1 => Path.GetDirectoryName(path) ?? "", 2 => Path.GetFileName(path), _ => path };
                return matchCase.IsChecked == true ? query.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word => candidate.Contains(word, StringComparison.Ordinal)) :
                    FocusCompanion.ResourceSearchMatches(candidate, query);
            });
            var visible = (pathSort.SelectedIndex switch
            {
                1 => matches.OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase).ThenBy(path => path, StringComparer.OrdinalIgnoreCase),
                2 => matches.OrderBy(path => path.Length).ThenBy(path => path, StringComparer.OrdinalIgnoreCase),
                3 => matches.OrderByDescending(path => path, StringComparer.OrdinalIgnoreCase),
                4 => matches.OrderBy(path => Path.GetDirectoryName(path), StringComparer.OrdinalIgnoreCase).ThenBy(path => path, StringComparer.OrdinalIgnoreCase),
                5 => matches.OrderByDescending(path => path.Length).ThenBy(path => path, StringComparer.OrdinalIgnoreCase),
                _ => matches.OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            }).ToArray();
            if (!displayed.SequenceEqual(visible, StringComparer.OrdinalIgnoreCase))
            {
                displayed = visible;
                choices.ItemsSource = visible;
                choices.SelectedItem = previous is not null && visible.Contains(previous, StringComparer.OrdinalIgnoreCase) ? previous : null;
            }
            resultCount.Text = paths.Count == 0 ? "No paths discovered yet." :
                visible.Length == 0 ? "No paths match this filter." : $"{visible.Length} of {paths.Count} discovered paths";
            UpdateSelection();
        }
        resultFilter.TextChanged += (_, _) => RefreshResults();
        pathSort.SelectionChanged += (_, _) => RefreshResults();
        filterScope.SelectionChanged += (_, _) => RefreshResults();
        origin.SelectionChanged += (_, _) => RefreshResults();
        matchCase.Checked += (_, _) => RefreshResults();
        matchCase.Unchecked += (_, _) => RefreshResults();
        choices.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != System.Windows.Input.Key.Enter || !accept.IsEnabled) return;
            accept.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, accept));
            args.Handled = true;
        };
        choices.MouseDoubleClick += (_, args) =>
        {
            if (accept.IsEnabled && args.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(choices, source) is ListBoxItem)
                accept.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, accept));
        };
        WorkspacePicker.RowMenu(choices, menu => { WorkspacePicker.MenuButton(menu, accept); WorkspacePicker.MenuButton(menu, copyPath); WorkspacePicker.MenuButton(menu, copyFolder); WorkspacePicker.MenuButton(menu, copyFilename); });
        choices.SelectionChanged += (_, _) => UpdateSelection();
        RefreshResults();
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
                source.Token.ThrowIfCancellationRequested();
                foreach (string path in found)
                {
                    paths.Add(path);
                    (roots is null ? metadataPaths : directoryPaths).Add(path);
                }
                RefreshResults();
                status.Text = $"{paths.Count} matching executable(s). {detail}";
            }
            catch (OperationCanceledException) { if (!closed) status.Text = "Search cancelled. Previous results remain available."; }
            catch (Exception exception) { if (!closed) status.Text = "Search failed: " + exception.Message; }
            finally
            {
                pending = null;
                if (!closed)
                {
                    browse.IsEnabled = name.IsEnabled = true;
                    stop.IsEnabled = false;
                    progress.Visibility = Visibility.Collapsed;
                    UpdateSelection();
                }
            }
        }
        name.TextChanged += (_, _) =>
        {
            paths.Clear(); metadataPaths.Clear(); directoryPaths.Clear();
            RefreshResults();
            status.Text = ExecutableFileSearch.IsName(name.Text.Trim()) ? "Filename ready. Search or browse to the executable." :
                string.IsNullOrWhiteSpace(name.Text) ? "Enter an exact .exe filename to search, or browse directly." :
                "Use an exact .exe filename, without a directory or wildcard.";
        };
        name.PreviewKeyDown += async (_, args) =>
        {
            if (args.Key != System.Windows.Input.Key.Enter || pending is not null) return;
            args.Handled = true;
            await Search(null);
        };
        registered.Click += async (_, _) => await Search(null);
        folder.Click += async (_, _) =>
        {
            var dialog = new OpenFolderDialog { Title = "Choose directory to search" };
            if (lastFolder is not null && Directory.Exists(lastFolder)) dialog.InitialDirectory = lastFolder;
            if (dialog.ShowDialog(this) == true)
            {
                lastFolder = dialog.FolderName;
                await Search(new[] { lastFolder });
            }
        };
        containing.Click += async (_, _) =>
        {
            if (pending is not null || choices.SelectedItem is not string path || Path.GetDirectoryName(path) is not string directory) return;
            lastFolder = directory;
            await Search(new[] { directory });
        };
        repeatFolder.Click += async (_, _) =>
        {
            if (lastFolder is string directory) await Search(new[] { directory });
        };
        drives.Click += async (_, _) =>
        {
            if (FocusDialog.Confirm(this, "Search accessible folders on all local fixed drives for this exact filename? This can be slow. Network and removable drives are excluded.", "Search local drives"))
                await Search(ExecutableDiscovery.FixedRoots());
        };
        stop.Click += (_, _) =>
        {
            if (pending is null) return;
            stop.IsEnabled = false;
            status.Text = "Cancelling search… Previous results remain available.";
            pending.Cancel();
            choices.Focus();
        };
        browse.Click += (_, _) =>
        {
            var dialog = new OpenFileDialog { Filter = "Windows executables|*.exe", CheckFileExists = true };
            if (choices.SelectedItem is string selectedPath && Path.GetDirectoryName(selectedPath) is string initialDirectory && Directory.Exists(initialDirectory))
                dialog.InitialDirectory = initialDirectory;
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
            if (pending is not null || choices.SelectedItem is not string path || !File.Exists(path) ||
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
        WorkspacePicker.EnableActionArrows(root);
        Content = root;
        Loaded += async (_, _) =>
        {
            if (ExecutableFileSearch.IsName(initialName))
                await Search(null);
            else
                name.Focus();
        };
    }
}
