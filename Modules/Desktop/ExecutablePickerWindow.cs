using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace Lockdown_and_Focus.Desktop;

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
        System.Windows.Automation.AutomationProperties.SetName(root, "Executable picker content region");
        System.Windows.Automation.AutomationProperties.SetHelpText(root, "Contains local executable filename search, result filters, discovered path results and explicit confirmation actions. Nothing installs, launches or changes files.");
        root.ToolTip = "Local executable picker; search, filtering and selection change no files.";
        var header = WorkspaceDialog.Heading("Find an executable", "Search");
        System.Windows.Automation.AutomationProperties.SetName(header, "Executable search header and guidance region");
        System.Windows.Automation.AutomationProperties.SetHelpText(header, "Contains the filename field, local search buttons, status, progress and read-only search reference. Searching is local and changes no files.");
        header.ToolTip = "Executable search header; local discovery only.";
        var name = new TextBox { Text = initialName, IsReadOnly = ExecutableFileSearch.IsName(initialName), Margin = new Thickness(0, 4, 0, 8),
            ToolTip = ExecutableFileSearch.IsName(initialName) ? "This exact filename was supplied by the previous form and is read-only here." : "Enter one exact .exe filename without a directory or wildcard. Press Enter to check registered applications." };
        System.Windows.Automation.AutomationProperties.SetName(name, "Exact executable filename");
        System.Windows.Automation.AutomationProperties.SetHelpText(name,
            ExecutableFileSearch.IsName(initialName) ? "The supplied executable filename is fixed for this picker. Search registered applications, choose a folder or browse directly." :
            "Enter a single exact .exe filename without folders or wildcards. Press Enter to check registered applications, or use a search button or Browse executable.");
        var nameLabel = new Label { Content = "Exact executable filename (e.g. rider64.exe)", Target = name, Padding = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(nameLabel, "Exact executable filename label");
        System.Windows.Automation.AutomationProperties.SetHelpText(nameLabel, "Labels the filename field. Enter one exact .exe filename or browse directly; the supplied filename may be fixed.");
        nameLabel.ToolTip = "Exact executable filename field; results stay explicit.";
        header.Children.Add(nameLabel);
        header.Children.Add(name);
        var status = new TextBlock { Text = "Search registered and running applications, choose a directory, or browse directly. Enter checks registered applications.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(status, "Executable search status");
        System.Windows.Automation.AutomationProperties.SetHelpText(status, "Reports discovery progress, cancellation, errors and result totals. Search is local and never installs or launches software.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        status.ToolTip = "Local executable discovery status; updates are announced and nothing installs or launches.";
        header.Children.Add(status);
        var progress = new ProgressBar { IsIndeterminate = true, Height = 5, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(progress, "Executable search progress");
        System.Windows.Automation.AutomationProperties.SetHelpText(progress, "Indeterminate progress while local metadata or directory discovery runs. Search remains cancellable with Stop search.");
        progress.ToolTip = "Local search progress. Stop search cancels without discarding previous results.";
        WorkspaceDashboard.Accent(progress);
        header.Children.Add(progress);
        var searchActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(searchActions, "Executable search action buttons");
        System.Windows.Automation.AutomationProperties.SetHelpText(searchActions, "Groups Find registered, Search folder, Search local drives, Stop search and Browse executable actions. Every search is local and cancellable.");
        searchActions.ToolTip = "Local executable search actions; none installs or launches software.";
        header.Children.Add(searchActions);
        var searchHelp = new Expander { Header = "Search rules and shortcuts", Margin = new Thickness(0, 4, 0, 0),
            ToolTip = "Read-only list of executable search shortcuts, local discovery scope and explicit selection rules." };
        System.Windows.Automation.AutomationProperties.SetName(searchHelp, "Search rules and shortcuts");
        System.Windows.Automation.AutomationProperties.SetHelpText(searchHelp, "Explains Enter metadata search, Alt+N filename focus, Ctrl+F result filter focus, Escape clearing, Alt+R filter reset, Ctrl+Shift+C path copy, Stop search cancellation, local-only discovery, Browse executable and explicit Use selected confirmation.");
        var searchHelpContent = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0),
            Text = "Shortcuts: press Enter in the filename box to check Windows metadata for that exact .exe. Alt+N returns focus to the filename box, including when it is read-only. Ctrl+F focuses result filtering and selects its text; Escape clears filter text. Alt+R resets result filters and returns focus to filtering. Ctrl+Shift+C copies the selected path when focus is not in a text box. Enter on the results list or double-click confirms the selected path when enabled.\n\nRules: discovery is local. Registered metadata, one chosen folder, accessible fixed-drive folders or a direct Browse dialog supply candidates; nothing is installed, downloaded, launched or changed. Stop search cancels an active local search and keeps previous results. Filtering, sorting and copying affect the result list and clipboard only. Use selected verifies that the exact path still exists and matches the requested filename; embedding compatibility is not verified."
        };
        System.Windows.Automation.AutomationProperties.SetName(searchHelpContent, "Search rules and shortcuts reference text");
        System.Windows.Automation.AutomationProperties.SetHelpText(searchHelpContent, "Read-only explanation of executable search shortcuts, local discovery and explicit selection rules. Reading changes nothing.");
        searchHelpContent.ToolTip = "Read-only executable search shortcut and rule reference.";
        searchHelp.Content = searchHelpContent;
        header.Children.Add(searchHelp);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var footer = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(footer, "Executable selection and confirmation footer");
        System.Windows.Automation.AutomationProperties.SetHelpText(footer, "Groups selected path details, action feedback and Use selected or Cancel actions. Confirm only after reviewing the exact path.");
        footer.ToolTip = "Selected path details, feedback and confirmation actions; no file changes.";
        var selection = new TextBlock { Text = "No executable selected.", TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(selection, "Selected executable details");
        System.Windows.Automation.AutomationProperties.SetHelpText(selection, "Read-only selected executable path and discovery sources. Confirm selection only after reviewing the exact path.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(selection, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(selection);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(feedback, "Executable picker action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(feedback, "Announces clipboard, filter, selection, verification and cancellation results. Messages never change files.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        feedback.ToolTip = "Executable picker action feedback; no file changes.";
        footer.Children.Add(feedback);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        System.Windows.Automation.AutomationProperties.SetName(actions, "Executable picker confirmation actions");
        System.Windows.Automation.AutomationProperties.SetHelpText(actions, "Groups Use selected and Cancel. Use selected still verifies the exact file; Cancel closes without changes.");
        actions.ToolTip = "Executable picker confirmation actions; nothing launches automatically.";
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        var choices = new ListBox();
        WorkspaceDialog.WrapList(choices);
        VirtualizingPanel.SetIsVirtualizing(choices, true);
        VirtualizingPanel.SetVirtualizationMode(choices, VirtualizationMode.Recycling);
        ScrollViewer.SetCanContentScroll(choices, true);
        System.Windows.Automation.AutomationProperties.SetName(choices, "Matching executable paths");
        System.Windows.Automation.AutomationProperties.SetHelpText(choices,
            "Select an executable path with arrow keys. Press Enter or double-click to use the selection when available. No files are changed by selecting.");
        var results = new DockPanel();
        System.Windows.Automation.AutomationProperties.SetName(results, "Executable results surface");
        System.Windows.Automation.AutomationProperties.SetHelpText(results, "Groups result filtering, sorting, action expanders, result count and the discovered path list. View actions never change files.");
        results.ToolTip = "Executable result filters, counts and discovered paths; view-only.";
        var resultsHeader = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(resultsHeader, "Executable results header and filters");
        System.Windows.Automation.AutomationProperties.SetHelpText(resultsHeader, "Contains the result search, optional filter and sorting expander, result actions and count. Changes affect only visible results.");
        resultsHeader.ToolTip = "Result search, filters and counts; view-only.";
        var resultFilter = WorkspacePicker.Search(resultsHeader, "Filter discovered paths", choices);
        var pathSort = new ComboBox { ItemsSource = new[] { "Path A–Z", "Filename A–Z", "Shortest path first", "Path Z–A", "Containing folder A–Z", "Longest path first" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6),
            ToolTip = "Sort matching discovered paths without changing files or search scope." };
        System.Windows.Automation.AutomationProperties.SetName(pathSort, "Sort discovered executable paths");
        System.Windows.Automation.AutomationProperties.SetHelpText(pathSort, "Chooses the visible order of matching paths. Sorting never changes files or discovery sources.");
        var advanced = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(advanced, "Executable result filter fields");
        System.Windows.Automation.AutomationProperties.SetHelpText(advanced, "Groups result sort, search scope, match case and discovery source controls. Changing them never changes discovered files or sources.");
        advanced.ToolTip = "Result sort, scope, case and source fields; display-only.";
        advanced.Children.Add(pathSort);
        var sortLabel = new Label { Content = "Sort discovered paths", Target = pathSort };
        System.Windows.Automation.AutomationProperties.SetName(sortLabel, "Sort discovered paths label");
        System.Windows.Automation.AutomationProperties.SetHelpText(sortLabel, "Labels the result sort choice. Sorting changes display order only.");
        sortLabel.ToolTip = "Result sort field; view-only.";
        advanced.Children.Insert(0, sortLabel);
        var filterScope = new ComboBox { ItemsSource = new[] { "Entire path", "Containing folder only", "Filename only" }, SelectedIndex = 0,
            ToolTip = "Choose whether the result search matches the full path, its folder or its filename." };
        System.Windows.Automation.AutomationProperties.SetName(filterScope, "Executable path search scope");
        System.Windows.Automation.AutomationProperties.SetHelpText(filterScope, "Restricts result filtering to the full path, containing folder or filename only. It does not change discovery.");
        var scopeLabel = new Label { Content = "Search within", Target = filterScope };
        System.Windows.Automation.AutomationProperties.SetName(scopeLabel, "Search within label");
        System.Windows.Automation.AutomationProperties.SetHelpText(scopeLabel, "Labels the filter search-scope choice. It limits result filtering only.");
        scopeLabel.ToolTip = "Result filter scope field; display-only.";
        advanced.Children.Add(scopeLabel);
        advanced.Children.Add(filterScope);
        var matchCase = new CheckBox { Content = "Match case", Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Require exact letter case when filtering discovered paths." };
        System.Windows.Automation.AutomationProperties.SetName(matchCase, "Match case in result filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(matchCase, "When checked, path filtering respects letter case. It affects only visible results, not files or discovery.");
        advanced.Children.Add(matchCase);
        var origin = new ComboBox { ItemsSource = new[] { "Any discovery source", "Windows metadata", "Directory search" }, SelectedIndex = 0,
            ToolTip = "Limit results to paths found by Windows metadata or by directory search." };
        System.Windows.Automation.AutomationProperties.SetName(origin, "Executable discovery source filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(origin, "Filters visible results by how the path was discovered. Existing results remain available.");
        var originLabel = new Label { Content = "Discovery source", Target = origin };
        System.Windows.Automation.AutomationProperties.SetName(originLabel, "Discovery source label");
        System.Windows.Automation.AutomationProperties.SetHelpText(originLabel, "Labels the filter source choice for Windows metadata or directory search results.");
        originLabel.ToolTip = "Result discovery source field; display-only.";
        advanced.Children.Add(originLabel);
        advanced.Children.Add(origin);
        var filterExpander = new Expander { Header = "Result filters and sorting", Content = advanced,
            ToolTip = "Optional result search scope, source and sorting controls. Press Alt+R to reset all result filters." };
        System.Windows.Automation.AutomationProperties.SetName(filterExpander, "Executable result filters and sorting");
        System.Windows.Automation.AutomationProperties.SetHelpText(filterExpander, "Holds optional filters that affect only the discovered-path list in this picker. Press Alt+R to reset result filters and return focus to the result search box.");
        resultsHeader.Children.Add(filterExpander);
        var resultCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap) };
        System.Windows.Automation.AutomationProperties.SetName(resultCount, "Executable result count");
        System.Windows.Automation.AutomationProperties.SetHelpText(resultCount, "Reports how many discovered paths match the current filter. No files are changed by filtering.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(resultCount, System.Windows.Automation.AutomationLiveSetting.Polite);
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
        string activeFilterSummary = "No executable result view is available yet.";
        string filterSummaryBase = "No executable result view is available yet.";
        bool resettingFilters = false;
        bool resettingOrigin = false;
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
        System.Windows.Automation.AutomationProperties.SetName(registered, "Find registered applications");
        System.Windows.Automation.AutomationProperties.SetHelpText(registered, "Checks Windows application metadata and running processes for the exact entered filename. Selection stays explicit and nothing launches or changes.");
        registered.ToolTip = "Check registered applications for this exact .exe filename. Local metadata only.";
        System.Windows.Automation.AutomationProperties.SetName(folder, "Search one chosen folder");
        System.Windows.Automation.AutomationProperties.SetHelpText(folder, "Opens the native folder picker and searches only the folder you choose for this exact filename. Cancellation leaves results unchanged.");
        folder.ToolTip = "Choose one folder and search it for this exact .exe filename.";
        System.Windows.Automation.AutomationProperties.SetName(drives, "Search local fixed drives");
        System.Windows.Automation.AutomationProperties.SetHelpText(drives, "Asks for confirmation, then searches accessible fixed-drive folders for this exact filename. Network and removable drives are excluded; Stop search cancels.");
        drives.ToolTip = "Search fixed local drives for this exact filename. Can be slow and cancellable.";
        System.Windows.Automation.AutomationProperties.SetName(browse, "Browse for executable");
        System.Windows.Automation.AutomationProperties.SetHelpText(browse, "Opens the native executable picker to choose one exact existing .exe after filename validation. Nothing launches automatically.");
        browse.ToolTip = "Browse directly for an executable file on this computer.";
        System.Windows.Automation.AutomationProperties.SetName(accept, "Use selected executable");
        System.Windows.Automation.AutomationProperties.SetHelpText(accept, "Confirms the selected discovered path only when it still exists and matches the requested filename. Returns the path to the previous form; nothing launches automatically.");
        accept.ToolTip = "Use the selected executable path after checking the exact file.";
        System.Windows.Automation.AutomationProperties.SetName(stop, "Stop executable search");
        stop.ToolTip = "Cancel the active local search. Previous results remain available.";
        System.Windows.Automation.AutomationProperties.SetName(cancel, "Cancel executable picker");
        var resultActions = new WrapPanel();
        var resultActionsExpander = new Expander { Header = "Result actions", Content = resultActions, Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Copy paths, verify the selected file, clear results or change the result list without changing files." };
        System.Windows.Automation.AutomationProperties.SetName(resultActionsExpander, "Result actions");
        System.Windows.Automation.AutomationProperties.SetHelpText(resultActionsExpander,
            "Holds secondary actions for discovered paths, selection and filters. Actions stay disabled with a reason until needed.");
        resultsHeader.Children.Add(resultActionsExpander);
        var copyPath = WorkspacePicker.Action(resultActions, "Copy selected path", "Copy", () =>
        {
            if (choices.SelectedItem is not string path) return;
            WorkspacePicker.CopyText(path, message => feedback.Text = message, "selected executable path");
        });
        var copyFolder = WorkspacePicker.Action(resultActions, "Copy containing folder", "Copy", () =>
        {
            if (choices.SelectedItem is string path && Path.GetDirectoryName(path) is string directory)
                WorkspacePicker.CopyText(directory, message => feedback.Text = message, "containing folder");
        });
        var copyFilename = WorkspacePicker.Action(resultActions, "Copy filename", "Copy", () =>
        {
            if (choices.SelectedItem is string path) WorkspacePicker.CopyText(Path.GetFileName(path), message => feedback.Text = message, "executable filename");
        });
        var copySelectedSummary = WorkspacePicker.Action(resultActions, "Copy selected summary", "Copy", () =>
        {
            if (choices.SelectedItem is not string path) return;
            string directory = Path.GetDirectoryName(path) ?? "";
            string sources = string.Join(" + ", new[] { metadataPaths.Contains(path) ? "Windows metadata" : "", directoryPaths.Contains(path) ? "directory search" : "" }.Where(value => value.Length > 0));
            string summary = "Selected executable:" + Environment.NewLine +
                "Filename: " + Path.GetFileName(path) + Environment.NewLine +
                "Containing folder: " + directory + Environment.NewLine +
                "Discovery source: " + (sources.Length == 0 ? "unknown" : sources) + Environment.NewLine +
                "Exact path: " + path + Environment.NewLine +
                "Verification: selection only; file existence and embedding compatibility are not verified until Use selected or Check selected file.";
            WorkspacePicker.CopyText(summary, message => feedback.Text = message, "selected executable summary");
        });
        System.Windows.Automation.AutomationProperties.SetHelpText(copySelectedSummary, "Copies the selected executable filename, containing folder, discovery source and exact path with an explicit verification boundary. It changes no files or selection.");
        copySelectedSummary.ToolTip = "Copy the selected executable identity, source and verification boundary.";
        Button? copyVisible = null, copyVisibleFolders = null, copyVisibleNames = null, repeatFolder = null, forget = null, forgetHidden = null, verify = null, deselect = null, containing = null;
        Button? clearResults = null;
        Button? resetFilters = null;
        Button copyFilterSummary = null!;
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
            feedback.Text = paths.Count == 0 ? "Result filters reset; no discovered paths yet. No files changed." :
                $"Result filters reset; showing all {paths.Count:N0} discovered path(s). No files changed.";
        });
        copyVisible = WorkspacePicker.Action(resultActions, "Copy visible paths", "Copy", () =>
        {
            if (displayed.Length > 0) WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed), message => feedback.Text = message, "visible executable paths");
        });
        copyFilterSummary = WorkspacePicker.Action(resultActions, "Copy filter summary", "Copy", () =>
            WorkspacePicker.CopyText(activeFilterSummary, message => feedback.Text = message, "result filter summary"));
        copyFilterSummary.ToolTip = "Copy active result filters, sorting, discovery counts and selection state without changing files or results.";
        System.Windows.Automation.AutomationProperties.SetName(copyFilterSummary, "Copy executable result filter summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyFilterSummary, "Copies the current result search, scope, sort, discovery source, case setting, counts and selected path summary. Clipboard content is local and changes nothing.");
        WorkspacePicker.SetActionState(copyFilterSummary, false, "Copy active result filters, counts and selection summary.", "No result view is available yet.");
        copyVisibleFolders = WorkspacePicker.Action(resultActions, "Copy visible folders", "Copy", () =>
        {
            if (displayed.Length > 0) WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed.Select(path => Path.GetDirectoryName(path))
                .OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)), message => feedback.Text = message, "visible containing folders");
        });
        copyVisibleNames = WorkspacePicker.Action(resultActions, "Copy visible filenames", "Copy", () =>
        {
            if (displayed.Length > 0) WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed.Select(path => Path.GetFileName(path))),
                message => feedback.Text = message, "visible executable filenames");
        });
        System.Windows.Automation.AutomationProperties.SetHelpText(copyVisibleNames, "Copies only the visible executable filenames without folders or full paths. It changes no results, filters or files.");
        copyVisibleNames.ToolTip = "Copy visible executable filenames without folders or paths.";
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
        WorkspacePicker.SetActionState(stop, false, "Stop the current search; previous results remain available.", "No search is running.");
        System.Windows.Automation.AutomationProperties.SetHelpText(stop, "Cancels the active local discovery operation without closing the picker or discarding previous results.");
        cancel.IsCancel = true;
        cancel.ToolTip = "Close the executable picker without choosing a path. No files are changed.";
        System.Windows.Automation.AutomationProperties.SetHelpText(cancel,
            "Cancels this picker and closes it without changing files or applications. Escape also closes.");
        void UpdateNameGuidance()
        {
            bool fixedName = ExecutableFileSearch.IsName(initialName);
            bool validName = ExecutableFileSearch.IsName(name.Text.Trim());
            string guidance = fixedName
                ? "Exact filename supplied by the previous form; it is fixed here. Search registered applications, choose a folder or browse directly."
                : validName
                    ? $"Exact filename ready: {name.Text.Trim()}. Press Enter or Find registered for Windows metadata, Search folder for one folder, Search local drives for local fixed drives, or Browse executable. Alt+N returns here from results."
                    : string.IsNullOrWhiteSpace(name.Text)
                        ? "Enter one exact .exe filename without folders or wildcards, or browse directly. Alt+N returns here from results."
                        : "Enter a single exact .exe filename without folders or wildcards. Wildcards and folder paths are rejected.";
            name.ToolTip = guidance;
            System.Windows.Automation.AutomationProperties.SetHelpText(name, guidance);
            System.Windows.Automation.AutomationProperties.SetItemStatus(name, validName ? "Filename valid." : "Exact .exe filename needed.");
        }

        void UpdateSelection()
        {
            bool busy = pending is not null;
            const string busyReason = "Wait for the current search to finish or stop it first.";
            const string selectionReason = "Select a discovered executable first.";
            string? selectedPath = choices.SelectedItem as string;
            string? selectedDirectory = selectedPath is null ? null : Path.GetDirectoryName(selectedPath);
            bool hasSelection = selectedPath is not null;
            resultActionsExpander.Header = hasSelection ? "Result actions (selection available)" : "Result actions";
            string resultActionsHelp = hasSelection
                ? "Selected path actions are available. Copy, verify, remove or clear results without changing any files."
                : "Select a discovered path to enable path-specific actions. Filter, reset and clear actions remain available when their conditions apply.";
            resultActionsExpander.ToolTip = resultActionsHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(resultActionsExpander, resultActionsHelp);
            bool validName = ExecutableFileSearch.IsName(name.Text.Trim());
            WorkspacePicker.SetActionState(accept, hasSelection && !busy, "Use the selected verified executable path.", busy ? busyReason : selectionReason);
            WorkspacePicker.SetActionState(copyPath, hasSelection, "Copy the selected executable path.", selectionReason);
            WorkspacePicker.SetActionState(copyFolder, hasSelection, "Copy the selected executable's containing folder.", selectionReason);
            WorkspacePicker.SetActionState(copyFilename, hasSelection, "Copy the selected executable filename.", selectionReason);
            if (clearResults is not null)
                WorkspacePicker.SetActionState(clearResults, !busy && paths.Count > 0, "Clear discovered paths from this picker only; no files change.",
                    busy ? busyReason : "No discovered paths to clear.");
            bool filtersActive = resultFilter.Text.Length > 0 || pathSort.SelectedIndex != 0 || filterScope.SelectedIndex != 0 || origin.SelectedIndex != 0 || matchCase.IsChecked == true;
            if (resetFilters is not null)
                WorkspacePicker.SetActionState(resetFilters, filtersActive, "Reset result filters and return focus to path search (Alt+R).", "Result filters already use their defaults.");
            if (copyVisible is not null)
                WorkspacePicker.SetActionState(copyVisible, displayed.Length > 0, "Copy all visible executable paths.", "No visible paths to copy.");
            if (copyVisibleFolders is not null)
                WorkspacePicker.SetActionState(copyVisibleFolders, displayed.Length > 0, "Copy distinct containing folders for visible paths.", "No visible folders to copy.");
            if (copyVisibleNames is not null)
                WorkspacePicker.SetActionState(copyVisibleNames, displayed.Length > 0, "Copy visible executable filenames without folders or paths.", "No visible filenames to copy.");
            WorkspacePicker.SetActionState(copySelectedSummary, hasSelection, "Copy the selected executable filename, containing folder, discovery source and exact path with verification boundary.", selectionReason);
            if (forget is not null)
                WorkspacePicker.SetActionState(forget, !busy && hasSelection, "Remove the selected result from this picker only; no file changes.", busy ? busyReason : selectionReason);
            if (forgetHidden is not null)
                WorkspacePicker.SetActionState(forgetHidden, !busy && displayed.Length < paths.Count, "Confirm, then remove filtered-out results from this picker only; no files change.",
                    busy ? busyReason : "No filtered-out results are hidden.");
            if (verify is not null)
                WorkspacePicker.SetActionState(verify, hasSelection, "Check whether the selected file exists now; compatibility is not verified.", selectionReason);
            if (deselect is not null)
                WorkspacePicker.SetActionState(deselect, hasSelection, "Clear the result selection without changing filters or files.", selectionReason);
            if (containing is not null)
                WorkspacePicker.SetActionState(containing, !busy && selectedDirectory is not null, "Search the selected executable's containing folder for this filename.",
                    busy ? busyReason : selectedPath is null ? selectionReason : "The selected path has no containing folder to search.");
            if (repeatFolder is not null)
                WorkspacePicker.SetActionState(repeatFolder, !busy && lastFolder is not null && validName, "Repeat the last chosen folder search for this exact filename.",
                    busy ? busyReason : lastFolder is null ? "Choose Search folder first to remember a folder." : "Enter a single exact .exe filename first.");
            WorkspacePicker.SetActionState(browse, !busy, "Browse directly for an executable file on this computer.", busy ? busyReason : null);
            WorkspacePicker.SetActionState(registered, validName && !busy, "Search Windows metadata and running processes for this filename.",
                busy ? busyReason : "Enter a single exact .exe filename first.");
            WorkspacePicker.SetActionState(folder, validName && !busy, "Choose one folder and search it for this exact filename.",
                busy ? busyReason : "Enter a single exact .exe filename first.");
            WorkspacePicker.SetActionState(drives, validName && !busy, "Search accessible folders on local fixed drives for this exact filename.",
                busy ? busyReason : "Enter a single exact .exe filename first.");
            selection.Text = selectedPath is not null ? $"Selected executable ({choices.SelectedIndex + 1}/{displayed.Length}):\n{selectedPath}\nDiscovered by: " +
                string.Join(" + ", new[] { metadataPaths.Contains(selectedPath) ? "Windows metadata" : "", directoryPaths.Contains(selectedPath) ? "directory search" : "" }.Where(value => value.Length > 0)) : "No executable selected.";
            selection.ToolTip = selection.Text;
            System.Windows.Automation.AutomationProperties.SetItemStatus(selection, selectedPath is not null ? "Selected executable: " + Path.GetFileName(selectedPath) : "No executable selected.");
            string selectedSources = selectedPath is null ? "" :
                string.Join(" + ", new[] { metadataPaths.Contains(selectedPath) ? "Windows metadata" : "", directoryPaths.Contains(selectedPath) ? "directory search" : "" }.Where(value => value.Length > 0));
            string selectedSummary = selectedPath is not null && choices.SelectedIndex >= 0
                ? $"row {choices.SelectedIndex + 1:N0}: {Path.GetFileName(selectedPath)} · {(selectedSources.Length > 0 ? selectedSources : "unknown")}"
                : "none";
            activeFilterSummary = filterSummaryBase + Environment.NewLine + "Selection: " + selectedSummary + Environment.NewLine +
                "Selection and filtering are view-only; no files were changed.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(choices,
                selectedPath is not null ? $"Selected row {choices.SelectedIndex + 1:N0} of {displayed.Length:N0}. {Path.GetFileName(selectedPath)}" :
                displayed.Length == 0 ? "No executable paths visible." : $"No selection among {displayed.Length:N0} visible path(s).");
            System.Windows.Automation.AutomationProperties.SetItemStatus(resultActionsExpander,
                hasSelection ? "Result actions available for the selected path." : "Result actions available; no path selected.");
        }
        void RefreshResults()
        {
            if (resettingFilters) return;
            int originIndex = Math.Max(0, Math.Min(2, origin.SelectedIndex));
            string[] originLabels =
            {
                $"Any discovery source ({paths.Count:N0})",
                $"Windows metadata ({metadataPaths.Count:N0})",
                $"Directory search ({directoryPaths.Count:N0})"
            };
            if (!origin.Items.Cast<string>().SequenceEqual(originLabels))
            {
                resettingOrigin = true;
                try
                {
                    origin.ItemsSource = originLabels;
                    origin.SelectedIndex = originIndex;
                }
                finally { resettingOrigin = false; }
            }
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
            int activeFilters = (resultFilter.Text.Length > 0 ? 1 : 0) + (pathSort.SelectedIndex != 0 ? 1 : 0) +
                (filterScope.SelectedIndex != 0 ? 1 : 0) + (origin.SelectedIndex != 0 ? 1 : 0) + (matchCase.IsChecked == true ? 1 : 0);
            filterExpander.Header = activeFilters == 0 ? "Result filters and sorting" : $"Result filters and sorting ({activeFilters} active)";
            string filterHelp = activeFilters == 0 ? "Optional result search scope, source and sorting controls. Press Alt+R to reset all result filters." :
                $"Optional executable result filters · {activeFilters} active. Press Alt+R to reset result filters.";
            filterExpander.ToolTip = filterHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(filterExpander, filterHelp);
            resultCount.Text = paths.Count == 0 ? "No paths discovered yet. Enter an exact filename and search, or browse directly." :
                visible.Length == 0 ? $"No paths match the active filters ({activeFilters} active). Press Alt+R or Reset result filters to see all {paths.Count} discovered paths." :
                activeFilters == 0 ? $"{visible.Length} discovered path(s)." : $"{visible.Length} of {paths.Count} discovered paths · {activeFilters} active filter(s).";
            resultCount.ToolTip = resultCount.Text;
            System.Windows.Automation.AutomationProperties.SetItemStatus(resultCount, resultCount.Text);
            filterSummaryBase = $"Visible results: {visible.Length:N0} of {paths.Count:N0} discovered path(s).\n" +
                $"Filter: {(string.IsNullOrWhiteSpace(resultFilter.Text) ? "(none)" : resultFilter.Text.Trim())} · Scope: {filterScope.SelectedItem} · Sort: {pathSort.SelectedItem} · Source: {origin.SelectedItem} · Match case: {(matchCase.IsChecked == true ? "on" : "off")} · Active filters: {activeFilters}.\n" +
                $"Discovery sources: Windows metadata {metadataPaths.Count:N0} · directory search {directoryPaths.Count:N0}.";
            WorkspacePicker.SetActionState(copyFilterSummary, paths.Count > 0 || activeFilters > 0,
                "Copy active result filters, counts and selection summary.", "No discovered paths or active filters to summarize.");
            string resultFilterHelp = paths.Count == 0
                ? "Filter discovered paths. Search or browse first to add results."
                : visible.Length == 0
                    ? $"No visible paths match ({activeFilters} active filter(s)). Escape clears this box; Alt+R resets all result filters."
                    : $"Filter {visible.Length:N0} visible of {paths.Count:N0} discovered paths. Escape clears this box; Alt+R resets all result filters.";
            resultFilter.ToolTip = resultFilterHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(resultFilter, resultFilterHelp);
            string choicesHelp = visible.Length == 0
                ? "No matching executable paths are visible. Adjust result filters, search again or browse."
                : "Select an executable path with arrow keys. Press Enter or double-click to use the selection when available. The row menu offers copy, verify and removal actions.";
            System.Windows.Automation.AutomationProperties.SetHelpText(choices, choicesHelp + " No files are changed by selection.");
            choices.ToolTip = choicesHelp;
            UpdateSelection();
        }
        resultFilter.TextChanged += (_, _) => RefreshResults();
        pathSort.SelectionChanged += (_, _) => RefreshResults();
        filterScope.SelectionChanged += (_, _) => RefreshResults();
        origin.SelectionChanged += (_, _) => { if (!resettingOrigin) RefreshResults(); };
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
        PreviewKeyDown += (_, args) =>
        {
            Key pressedKey = args.Key == Key.System ? args.SystemKey : args.Key;
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                resultFilter.Focus();
                resultFilter.SelectAll();
                args.Handled = true;
                return;
            }
            if (pressedKey == Key.R && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                args.Handled = true;
                if (resetFilters is not null && resetFilters.IsEnabled)
                    resetFilters.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, resetFilters));
                else
                    feedback.Text = "Result filters already use their defaults.";
                return;
            }
            if (pressedKey == Key.N && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                args.Handled = true;
                if (name.IsEnabled) { name.Focus(); name.SelectAll(); }
                else feedback.Text = "Filename is fixed while a search is running. Stop search or wait before editing it.";
                return;
            }
            if (pressedKey == Key.C && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) &&
                Keyboard.FocusedElement is not TextBox)
            {
                args.Handled = true;
                if (choices.SelectedItem is string selectedShortcutPath)
                    WorkspacePicker.CopyText(selectedShortcutPath, message => feedback.Text = message, "selected executable path");
                else feedback.Text = "Select a discovered executable first.";
            }
        };
        WorkspacePicker.RowMenu(choices, menu =>
        {
            WorkspacePicker.MenuButton(menu, accept);
            WorkspacePicker.MenuButton(menu, copyPath);
            WorkspacePicker.MenuButton(menu, copyFolder);
            WorkspacePicker.MenuButton(menu, copyFilename);
            WorkspacePicker.MenuButton(menu, copySelectedSummary);
            if (containing is not null) WorkspacePicker.MenuButton(menu, containing);
            if (repeatFolder is not null) WorkspacePicker.MenuButton(menu, repeatFolder);
            if (verify is not null) WorkspacePicker.MenuButton(menu, verify);
            if (forget is not null) WorkspacePicker.MenuButton(menu, forget);
            if (deselect is not null) WorkspacePicker.MenuButton(menu, deselect);
        });
        choices.SelectionChanged += (_, _) => UpdateSelection();
        UpdateNameGuidance();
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
            name.IsEnabled = false;
            WorkspacePicker.SetActionState(stop, true, "Stop the current search; previous results remain available.");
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
                    name.IsEnabled = true;
                    WorkspacePicker.SetActionState(stop, false, "Stop the current search; previous results remain available.", "No search is running.");
                    progress.Visibility = Visibility.Collapsed;
                    UpdateSelection();
                }
            }
        }
        name.TextChanged += (_, _) =>
        {
            UpdateNameGuidance();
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
            WorkspacePicker.SetActionState(stop, false, "Stop the current search; previous results remain available.", "Cancellation is in progress; previous results remain available.");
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
