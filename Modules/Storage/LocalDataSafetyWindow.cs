using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Tasks;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus.Storage;

/// <summary>Explicit local data safety window for interruption recovery, selective backup/restore and storage review.</summary>
internal sealed class LocalDataSafetyWindow : Window
{
    private readonly string configPath;
    private readonly FocusLocalStore store;
    private readonly Func<IReadOnlyList<FocusTask>> tasksProvider;
    private readonly Action reloadAfterRestore;
    private readonly Action<Window>? openHistory;

    /// <summary>Creates the modal local data window without scanning, deleting, restoring or starting anything.</summary>
    /// <param name="configPath">Legacy task configuration path for selected task definitions.</param>
    /// <param name="store">Task-local and workspace local store.</param>
    /// <param name="tasksProvider">Provider for currently configured task definitions.</param>
    /// <param name="reloadAfterRestore">Callback invoked after an explicitly confirmed restore to refresh task views when safe.</param>
    /// <param name="openHistory">Optional callback that opens the existing task history window with this dialog as owner.</param>
    /// <param name="openRecoveryTab">True to focus the recovery tab after startup interruption notice.</param>
    internal LocalDataSafetyWindow(string configPath, FocusLocalStore store, Func<IReadOnlyList<FocusTask>> tasksProvider,
        Action reloadAfterRestore, Action<Window>? openHistory, bool openRecoveryTab)
    {
        this.configPath = configPath;
        this.store = store;
        this.tasksProvider = tasksProvider;
        this.reloadAfterRestore = reloadAfterRestore;
        this.openHistory = openHistory;
        Title = "Local data safety";
        Width = 1080;
        Height = 740;
        MinWidth = 620;
        MinHeight = 440;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        AutomationProperties.SetName(root, "Local data safety dialog layout");
        AutomationProperties.SetHelpText(root, "Explicit local data safety window for recovery notices, selective backup and restore, and storage review. Opening this window changes nothing and no section starts a session, launches an application, restores automatically or deletes files.");
        var heading = WorkspaceDialog.Heading("Local data safety", "History",
            "Review interruption recovery, export or restore explicit local data selections, and inspect per-task storage without automatic deletion, background scanning, session restart or application launch.");
        AutomationProperties.SetName(heading, "Local data safety heading and scope");
        AutomationProperties.SetHelpText(heading, "Introduces the three local data safety sections and states that recovery, backup, restore and deletion remain explicit and confirmed. Viewing this heading changes nothing.");
        var headingSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0),
            Text = "Recovery notices, backups and storage details remain explicit. No file is restored or deleted without confirmation." };
        AutomationProperties.SetName(headingSummary, "Local data safety summary");
        AutomationProperties.SetLiveSetting(headingSummary, AutomationLiveSetting.Polite);
        heading.Children.Add(headingSummary);
        var shortcutsHelp = new Expander
        {
            Header = "Local data safety shortcuts and file rules",
            Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Read-only reference for keyboard shortcuts and local-file boundaries. Opening it changes nothing."
        };
        AutomationProperties.SetName(shortcutsHelp, "Local data safety shortcuts and file rules");
        AutomationProperties.SetHelpText(shortcutsHelp,
            "Explains Alt+1, Alt+2 and Alt+3 section shortcuts, F5 current-section refresh, Escape close, and the explicit restore, backup and deletion boundaries. Opening or closing this reference never changes local data.");
        shortcutsHelp.Content = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
            Text = "Shortcuts: Alt+1 opens Recovery; Alt+2 opens Backup and restore; Alt+3 opens Storage and revisions; F5 refreshes the current section from local metadata; arrow keys move between tabs; Tab moves through section controls; Escape closes this window. Copy actions only write the selected read-only summary to the clipboard.\n\nFile rules: opening this window changes nothing. Backup export writes only the chosen archive path. Restore requires a validated preview, explicit confirmation and overwrite approval for different entries, keeps .bak copies and never deletes unlisted files. Revision deletion requires an impact confirmation and preserves current accepted pages, checkpoints, checklists and notes. No section starts a session, launches an application, restores automatically or deletes files in the background."
        };
        heading.Children.Add(shortcutsHelp);
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));

        var footer = new StackPanel();
        AutomationProperties.SetName(footer, "Local data safety feedback and close actions");
        AutomationProperties.SetHelpText(footer, "Shows local data safety feedback and the Close button. Closing keeps completed restores and confirmed revision deletions on disk and never starts a session or deletes additional files.");
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4), Text = "Choose a section. Opening this window changes nothing." };
        AutomationProperties.SetName(feedback, "Local data safety feedback");
        AutomationProperties.SetHelpText(feedback, "Read-only feedback for the last explicit local data safety action. Reading it changes nothing. Closing this window keeps completed restores and confirmed revision deletions on disk and never starts a session or deletes additional files.");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        footer.Children.Add(feedback);
        var footerActions = WorkspaceDialog.Actions();
        AutomationProperties.SetName(footerActions, "Local data safety footer actions");
        AutomationProperties.SetHelpText(footerActions, "Contains only the Close button for this window. Closing never starts a session, launches an application, restores files or deletes additional data.");
        var close = WorkspacePicker.Action(footerActions, "Close", "Close", () => DialogResult = false);
        close.IsCancel = true;
        AutomationProperties.SetHelpText(close, "Close local data safety without further changes. Completed restores or confirmed revision deletion stay on disk.");
        footer.Children.Add(footerActions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));

        InterruptedSessionMarker? marker = null;
        LocalDataRestorePreview? restorePreview = null;
        string? selectedArchive = null;
        string? tasksLoadError = null;
        LocalStorageInventory? inventory = null;

        // Recovery tab.
        var recoveryPanel = new StackPanel();
        AutomationProperties.SetName(recoveryPanel, "Recovery notice and checkpoint actions");
        AutomationProperties.SetHelpText(recoveryPanel, "Read-only interruption recovery report plus actions to refresh, inspect the checkpoint, open task history, clear only the notice marker or copy the report. No task or session restarts automatically.");
        recoveryPanel.Children.Add(new TextBlock
        {
            Text = "A marker records an active session and clears on explicit end, normal close, emergency exit or Windows session ending. After an unexpected closure this tab shows the last successful checkpoint timestamp and retained revision availability. Nothing restarts automatically and unflushed edits cannot be recovered.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var recoveryText = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 190, MaxHeight = 280,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 8),
            Text = "Loading recovery notice…"
        };
        AutomationProperties.SetName(recoveryText, "Interrupted session recovery report");
        AutomationProperties.SetHelpText(recoveryText, "Read-only report of the last successful checkpoint, timestamp, retained revisions and pending-save limits. No edits are recovered automatically.");
        recoveryPanel.Children.Add(recoveryText);
        var recoveryButtons = new WrapPanel();
        AutomationProperties.SetName(recoveryButtons, "Recovery report actions");
        AutomationProperties.SetHelpText(recoveryButtons, "Refresh, inspect checkpoint, open task history, clear notice and copy report actions. Clearing removes only the marker after confirmation; inspections and copies change no files.");
        recoveryPanel.Children.Add(recoveryButtons);
        var refreshRecovery = WorkspacePicker.ActionButton(recoveryButtons, "Refresh recovery notice", "Refresh");
        var inspectCheckpoint = WorkspacePicker.ActionButton(recoveryButtons, "Inspect checkpoint…", "History");
        var historyButton = WorkspacePicker.ActionButton(recoveryButtons, "Open task history…", "Tasks");
        var clearMarker = WorkspacePicker.ActionButton(recoveryButtons, "Clear recovery notice…", "Delete");
        var copyRecoveryReport = WorkspacePicker.ActionButton(recoveryButtons, "Copy recovery report", "Copy");
        AutomationProperties.SetHelpText(refreshRecovery, "Re-read the interruption marker and checkpoint metadata without changing files or starting a session.");
        AutomationProperties.SetHelpText(inspectCheckpoint, "Read the checkpoint and linked revision chain independently and show the existing read-only integrity report.");
        AutomationProperties.SetHelpText(historyButton, "Open the existing task history window to inspect, compare and explicitly restore retained revisions. No task session starts.");
        AutomationProperties.SetHelpText(clearMarker, "Remove only the interrupted-session marker after confirmation. Checkpoints, revisions, notebooks and history are not deleted.");
        AutomationProperties.SetHelpText(copyRecoveryReport, "Copy the read-only recovery report to the clipboard without changing files or starting a session.");
        AutomationProperties.SetItemStatus(recoveryText, "Recovery report is loading from local metadata. Nothing is restored or changed automatically.");
        AutomationProperties.SetItemStatus(recoveryButtons, "Recovery actions are loading. Inspect, clear, refresh and copy availability will be announced after local metadata loads; no action runs automatically.");
        copyRecoveryReport.ToolTip = "Copy the read-only recovery report.";
        WorkspacePicker.SetActionState(copyRecoveryReport, false, "Copy the read-only recovery report to the clipboard.", "Wait for the recovery report to load.");

        // Backup and restore tab.
        var backupPanel = new StackPanel();
        AutomationProperties.SetName(backupPanel, "Backup selection and restore preview");
        AutomationProperties.SetHelpText(backupPanel, "Choose explicit backup categories and configured tasks, export an allowlisted backup zip, or preview and confirm a reviewed restore. No files are exported, restored or deleted without an explicit action and confirmation.");
        backupPanel.Children.Add(new TextBlock
        {
            Text = "Choose explicit categories and configured tasks. Only allowlisted local files are exported into one zip archive with a versioned manifest and SHA-256 hashes; browser caches, session history, temporary files, backups and unknown files are excluded. Restore previews every entry, keeps .bak copies for replaced files and never deletes unlisted files.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var categoryRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(categoryRow, "Backup category selection");
        AutomationProperties.SetHelpText(categoryRow, "Choose which allowlisted local categories to include: task definitions, notebook and task data, workspace settings and palettes. Checking a category changes only the backup selection summary.");
        backupPanel.Children.Add(categoryRow);
        CheckBox MakeCategory(string label, string help)
        {
            var box = new CheckBox { Content = label, Margin = new Thickness(0, 0, 14, 4) };
            AutomationProperties.SetName(box, label);
            AutomationProperties.SetHelpText(box, help);
            categoryRow.Children.Add(box);
            return box;
        }
        var taskDefinitionsCheck = MakeCategory("Task definitions", "Include selected task definitions from the legacy Contexts.csv format. Restore merges selected definitions and preserves all unrelated tasks.");
        var notebookCheck = MakeCategory("Notebook and task data", "Include known task-local checkpoints, notebooks, revisions, templates, plans, study and research records for selected tasks.");
        var settingsCheck = MakeCategory("Workspace settings", "Include allowlisted workspace preference and layout JSON files. Does not include browser caches, credentials, session history or arbitrary files.");
        var paletteCheck = MakeCategory("Palettes", "Include theme favorites and selected task palette files. Workspace palette selection is part of workspace settings.");
        var backupTasksHeading = new TextBlock { Text = "Configured tasks for task definitions, notebook/task data and task palettes", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) };
        backupPanel.Children.Add(backupTasksHeading);
        var backupTasks = new ListBox { Height = 108, SelectionMode = SelectionMode.Extended, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(backupTasks, "Configured tasks selected for local backup");
        AutomationProperties.SetLabeledBy(backupTasks, backupTasksHeading);
        AutomationProperties.SetHelpText(backupTasks, "Choose one or more configured tasks. Ctrl and Shift select multiple rows. Task definitions, task-local data and task palettes use this selection.");
        backupPanel.Children.Add(WorkspaceDialog.Surface(backupTasks, 0));
        var backupTasksEmpty = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4), Visibility = Visibility.Collapsed };
        AutomationProperties.SetName(backupTasksEmpty, "Configured task selection guidance");
        AutomationProperties.SetHelpText(backupTasksEmpty, "Explains when no configured tasks are available for backup selection and which workspace-only categories remain exportable.");
        AutomationProperties.SetLiveSetting(backupTasksEmpty, AutomationLiveSetting.Polite);
        backupPanel.Children.Add(backupTasksEmpty);
        var taskButtons = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(taskButtons, "Backup task selection actions");
        AutomationProperties.SetHelpText(taskButtons, "Select all configured tasks or clear the task selection. Changing the selection only updates the backup summary and never exports or modifies task data.");
        backupPanel.Children.Add(taskButtons);
        var selectAllTasks = WorkspacePicker.ActionButton(taskButtons, "Select all tasks", "Check");
        var clearTaskSelection = WorkspacePicker.ActionButton(taskButtons, "Clear task selection", "Close");
        AutomationProperties.SetHelpText(selectAllTasks, "Select every currently configured task for task definitions, notebook/task data and task palettes.");
        AutomationProperties.SetHelpText(clearTaskSelection, "Clear the configured task selection. Workspace settings and theme favorites can still be exported without tasks.");
        var backupSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(backupSummary, "Backup selection summary");
        AutomationProperties.SetHelpText(backupSummary, "Read-only summary of selected allowlisted backup categories and configured tasks. Changing check boxes or task rows only updates this summary and never exports, restores or modifies local files.");
        AutomationProperties.SetLiveSetting(backupSummary, AutomationLiveSetting.Polite);
        backupPanel.Children.Add(backupSummary);
        var backupButtons = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(backupButtons, "Backup export and restore preview actions");
        AutomationProperties.SetHelpText(backupButtons, "Export the selected allowlisted backup, preview a backup restore with conflict review, or copy the current selection summary. Previewing never restores files; restoring requires a valid preview and confirmation.");
        backupPanel.Children.Add(backupButtons);
        var exportBackupButton = WorkspacePicker.ActionButton(backupButtons, "Export backup…", "Save");
        var previewRestoreButton = WorkspacePicker.ActionButton(backupButtons, "Preview restore from backup…", "Undo");
        var copyBackupSelection = WorkspacePicker.ActionButton(backupButtons, "Copy backup selection", "Copy");
        AutomationProperties.SetHelpText(exportBackupButton, "Export the selected allowlisted categories and tasks to a zip backup file chosen by you.");
        AutomationProperties.SetHelpText(previewRestoreButton, "Choose a local backup zip, validate its manifest and hashes, and show a conflict preview before any restore action.");
        AutomationProperties.SetHelpText(copyBackupSelection, "Copy the current backup summary and selected configured task names without exporting or changing files.");
        copyBackupSelection.ToolTip = "Copy the current backup selection summary.";
        WorkspacePicker.SetActionState(copyBackupSelection, false, "Copy the current backup summary and selected configured task names.", "Choose at least one backup category before copying the selection summary.");
        var restorePreviewText = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 120, MaxHeight = 230,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 4),
            Text = "No backup preview is open. Choose Preview restore from backup to review entries before restoring."
        };
        AutomationProperties.SetName(restorePreviewText, "Restore preview and conflict report");
        AutomationProperties.SetHelpText(restorePreviewText, "Read-only list of reviewed backup entries with New, Same or Different states and explicit replacement requirements.");
        backupPanel.Children.Add(restorePreviewText);
        var overwriteCheck = new CheckBox { Content = "Allow replacing different existing entries with reviewed backup copies (keeps .bak copies)", IsEnabled = false, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(overwriteCheck, "Allow replacing different local entries");
        AutomationProperties.SetHelpText(overwriteCheck, "Required only when the preview lists Different entries. Replaced files keep a .bak copy; unlisted local files are never deleted.");
        backupPanel.Children.Add(overwriteCheck);
        var restoreButton = WorkspacePicker.ActionButton(backupPanel, "Restore reviewed backup…", "Check");
        AutomationProperties.SetHelpText(restoreButton, "Apply only the reviewed entries after confirmation. Existing replaced entries keep backup copies and no other files are deleted.");

        // Storage tab.
        var storagePanel = new StackPanel();
        AutomationProperties.SetName(storagePanel, "Storage review and retained revision deletion");
        AutomationProperties.SetHelpText(storagePanel, "Review per-task storage metadata, copy details or explicitly delete retained notebook revisions after an impact confirmation. Current accepted notebook pages, checkpoint progress, checklists and notes are preserved; nothing is scanned or deleted automatically.");
        storagePanel.Children.Add(new TextBlock
        {
            Text = "Known task-local files and retained notebook revision batches are counted per configured task. No automatic eviction or size ceiling is applied. Deleting retained revisions requires confirmation with this impact preview and preserves current accepted notebook pages, checkpoint progress, checklists and notes.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var storageSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4), Text = "Choose Refresh storage to scan known local metadata." };
        AutomationProperties.SetName(storageSummary, "Storage usage summary");
        AutomationProperties.SetLiveSetting(storageSummary, AutomationLiveSetting.Polite);
        storagePanel.Children.Add(storageSummary);
        var storageList = new ListBox { Height = 140, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(storageList, "Per-task storage usage");
        AutomationProperties.SetHelpText(storageList, "Select one configured task to review file counts, disk usage, retained revisions and checkpoint timestamp.");
        storagePanel.Children.Add(WorkspaceDialog.Surface(storageList, 0));
        var storageDetails = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 110, MaxHeight = 170,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 4),
            Text = "Select a task row to see detailed storage metadata and the explicit deletion impact preview."
        };
        AutomationProperties.SetName(storageDetails, "Selected task storage details and impact preview");
        AutomationProperties.SetHelpText(storageDetails, "Read-only storage metadata and deletion impact preview for the selected task. Viewing or copying these details changes nothing; deleting retained revisions requires explicit confirmation and preserves current accepted pages and checkpoint content.");
        storagePanel.Children.Add(storageDetails);
        var storageButtons = new WrapPanel();
        AutomationProperties.SetName(storageButtons, "Storage review and revision actions");
        AutomationProperties.SetHelpText(storageButtons, "Refresh storage, export selected task data, explicitly delete retained revisions with impact confirmation, or copy storage details. Refresh scans known local metadata only; nothing is scanned, exported or deleted automatically.");
        storagePanel.Children.Add(storageButtons);
        var refreshStorageButton = WorkspacePicker.ActionButton(storageButtons, "Refresh storage", "Refresh");
        var exportTaskButton = WorkspacePicker.ActionButton(storageButtons, "Export selected task data…", "Save");
        var deleteRevisionsButton = WorkspacePicker.ActionButton(storageButtons, "Delete retained revisions…", "Delete");
        var copyStorageDetails = WorkspacePicker.ActionButton(storageButtons, "Copy storage details", "Copy");
        AutomationProperties.SetHelpText(refreshStorageButton, "Re-scan known local file metadata and revision batches for configured tasks. Nothing is changed or deleted.");
        AutomationProperties.SetHelpText(exportTaskButton, "Export the selected task's known notebook and task data to a zip backup after choosing a path.");
        AutomationProperties.SetHelpText(deleteRevisionsButton, "Explicitly delete only the selected task's retained notebook revisions after an impact confirmation. Current accepted pages and checkpoint content stay intact.");
        AutomationProperties.SetHelpText(copyStorageDetails, "Copy the storage summary and selected task metadata or impact preview to the clipboard without changing files.");
        copyStorageDetails.ToolTip = "Copy the selected task storage details.";
        WorkspacePicker.SetActionState(copyStorageDetails, false, "Copy the selected task storage details.", "Storage metadata has not loaded yet.");

        void UpdateRestoreButton()
        {
            bool hasPreview = restorePreview is { IsValid: true } && restorePreview.HasChanges;
            bool canReplace = restorePreview is null || restorePreview.ConflictCount == 0 || overwriteCheck.IsChecked == true;
            WorkspacePicker.SetActionState(restoreButton, hasPreview && canReplace,
                "Apply only the reviewed entries after confirmation. Existing replaced entries keep backup copies and no other files are deleted.",
                restorePreview is null || !restorePreview.IsValid ? "Open and validate a backup preview first." :
                !restorePreview.HasChanges ? "Every reviewed entry is already identical to local data." :
                restorePreview.ConflictCount > 0 && overwriteCheck.IsChecked != true ? "Confirm replacement of different entries before restoring." : "");
            overwriteCheck.IsEnabled = restorePreview is { IsValid: true, ConflictCount: > 0 };
            string previewStatus = restorePreview is null ? "No restore preview is open." :
                !restorePreview.IsValid ? "Restore preview rejected: " + restorePreview.Error :
                $"Valid restore preview: {restorePreview.Items.Length:N0} reviewed entries · {restorePreview.ConflictCount:N0} different · " +
                (restorePreview.HasChanges ? "changes ready for explicit confirmation." : "every entry already matches local data.");
            AutomationProperties.SetItemStatus(restorePreviewText, previewStatus);
            AutomationProperties.SetItemStatus(overwriteCheck, !overwriteCheck.IsEnabled ? "Overwrite approval is not needed for the current preview." :
                overwriteCheck.IsChecked == true ? "Overwrite approval is checked for different entries." : "Overwrite approval is required before replacing different entries.");
            AutomationProperties.SetItemStatus(restoreButton, !hasPreview ? "Restore is unavailable until a valid backup preview has changes." :
                !canReplace ? "Restore is unavailable until overwrite approval is checked." : "Restore is ready after explicit confirmation.");
        }

        void RefreshBackupSummary()
        {
            int count = backupTasks.SelectedItems.Count;
            var categories = new List<string>();
            if (taskDefinitionsCheck.IsChecked == true) categories.Add("task definitions");
            if (notebookCheck.IsChecked == true) categories.Add("notebook and task data");
            if (settingsCheck.IsChecked == true) categories.Add("workspace settings");
            if (paletteCheck.IsChecked == true) categories.Add("palettes");
            if (backupTasks.Items.Count == 0)
            {
                backupTasksEmpty.Text = tasksLoadError is null
                    ? "No configured tasks are available. Task definitions, task data and task palettes are skipped; workspace settings and palettes can still be exported."
                    : "Configured tasks could not be listed: " + tasksLoadError + " Task definitions, task data and task palettes remain available only after the task list reloads; workspace settings and palettes can still be exported.";
                backupTasksEmpty.Visibility = Visibility.Visible;
            }
            else backupTasksEmpty.Visibility = Visibility.Collapsed;
            AutomationProperties.SetItemStatus(backupTasks, backupTasks.Items.Count == 0
                ? "No configured tasks are listed."
                : $"{count:N0} of {backupTasks.Items.Count:N0} configured tasks selected for backup.");
            AutomationProperties.SetItemStatus(categoryRow, categories.Count == 0
                ? "No backup categories selected. Changing categories only updates the backup selection summary."
                : $"{categories.Count:N0} of 4 backup categories selected: {string.Join(", ", categories)}. Changing categories only updates the backup selection summary and exports nothing.");
            backupSummary.Text = $"{count:N0} configured task(s) selected · categories: {(categories.Count == 0 ? "none" : string.Join(", ", categories))}. " +
                "Only allowlisted local files are included; no files are exported until you choose Export backup.";
            WorkspacePicker.SetActionState(copyBackupSelection, categories.Count > 0,
                "Copy the current backup category and configured-task selection summary without exporting files.",
                "Choose at least one backup category before copying the selection summary.");
            UpdateRestoreButton();
        }

        void LoadRecovery()
        {
            AutomationProperties.SetItemStatus(recoveryText, "Loading interruption recovery notice from local metadata. Nothing is restored or changed automatically.");
            AutomationProperties.SetItemStatus(recoveryButtons, "Recovery actions are loading. Inspect, clear, refresh and copy availability will be announced after local metadata loads; no action runs automatically.");
            try
            {
                marker = store.LoadInterruptedSession();
                if (marker is null)
                {
                    recoveryText.Text = "No interrupted-session recovery notice is pending. The previous session closed explicitly, or no session marker exists. Task checkpoints and retained revisions remain available through the task history window.";
                    AutomationProperties.SetItemStatus(recoveryText, "No interrupted-session recovery notice is pending. This is a read-only report; nothing was restored or started.");
                    AutomationProperties.SetItemStatus(recoveryButtons, "Recovery actions: refresh, open task history and copy report are available; inspect checkpoint and clear notice are unavailable because no notice is pending.");
                    WorkspacePicker.SetActionState(inspectCheckpoint, false, "Inspect the checkpoint associated with an interrupted session.", "No interrupted-session notice is pending.");
                    WorkspacePicker.SetActionState(clearMarker, false, "Clear only the interrupted-session notice.", "No interrupted-session notice is pending.");
                    WorkspacePicker.SetActionState(copyRecoveryReport, true, "Copy the read-only recovery report to the clipboard.", "");
                    return;
                }
                var details = store.InspectRecovery(marker.TaskName);
                recoveryText.Text = LocalDataSafety.FormatRecoveryReport(marker, details);
                AutomationProperties.SetItemStatus(recoveryText, $"Read-only recovery report for interrupted task {marker.TaskName}. No session or application was restarted.");
                AutomationProperties.SetItemStatus(recoveryButtons, details.HasCheckpoint
                    ? "Recovery actions: refresh, inspect checkpoint, open task history and copy report are available; clearing the notice requires confirmation and removes only the marker."
                    : "Recovery actions: refresh, open task history and copy report are available; inspect checkpoint is unavailable because no checkpoint file was found, and clearing the notice requires confirmation.");
                WorkspacePicker.SetActionState(inspectCheckpoint, details.HasCheckpoint, "Inspect the checkpoint and linked revision chain for the interrupted task.", "No checkpoint file was found for this task.");
                WorkspacePicker.SetActionState(clearMarker, true, "Clear only the interrupted-session notice after confirmation.", "");
                WorkspacePicker.SetActionState(copyRecoveryReport, true, "Copy the read-only recovery report to the clipboard.", "");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException)
            {
                marker = null;
                recoveryText.Text = "The interruption notice could not be read: " + exception.Message + "\nNo session was started and no files were changed.";
                AutomationProperties.SetItemStatus(recoveryText, "Recovery report could not be read. No session was started and no files were changed.");
                AutomationProperties.SetItemStatus(recoveryButtons, "Recovery actions: refresh and copy report are available; inspect checkpoint and clear notice are unavailable because the interruption notice is unreadable.");
                WorkspacePicker.SetActionState(inspectCheckpoint, false, "Inspect the checkpoint associated with an interrupted session.", "The interruption notice is unreadable.");
                WorkspacePicker.SetActionState(clearMarker, false, "Clear only the interrupted-session notice.", "The interruption notice is unreadable.");
                WorkspacePicker.SetActionState(copyRecoveryReport, true, "Copy the read-only recovery report to the clipboard.", "");
            }
        }

        void LoadStorage(string? keepTask = null)
        {
            try
            {
                string? selectedTask = keepTask ?? SelectedStorageTask()?.TaskName;
                inventory = store.ScanTaskStorage(tasksProvider().Select(task => task.TaskName));
                storageList.ItemsSource = inventory.Tasks.Select(task => task.ListLabel).ToArray();
                storageSummary.Text = inventory.Summary;
                if (selectedTask is not null)
                {
                    int index = Array.FindIndex(inventory.Tasks, task => string.Equals(task.TaskName, selectedTask, StringComparison.OrdinalIgnoreCase));
                    if (index >= 0) storageList.SelectedIndex = index;
                }
                if (storageList.SelectedIndex < 0 && inventory.Tasks.Length > 0) storageList.SelectedIndex = 0;
                UpdateStorageSelection();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException)
            {
                inventory = null;
                storageList.ItemsSource = Array.Empty<string>();
                storageSummary.Text = "Storage scan could not complete: " + exception.Message;
                storageDetails.Text = "No storage details are available.";
                WorkspacePicker.SetActionState(exportTaskButton, false, "Export the selected task's known local data.", "Storage information is unavailable.");
                WorkspacePicker.SetActionState(deleteRevisionsButton, false, "Delete selected retained revisions after confirmation.", "Storage information is unavailable.");
                WorkspacePicker.SetActionState(copyStorageDetails, false, "Copy the selected task storage details.", "Storage information is unavailable.");
                AutomationProperties.SetItemStatus(storageList, "Storage scan did not complete.");
            }
        }

        TaskStorageSummary? SelectedStorageTask() =>
            inventory is not null && storageList.SelectedIndex >= 0 && storageList.SelectedIndex < inventory.Tasks.Length ? inventory.Tasks[storageList.SelectedIndex] : null;

        void UpdateStorageSelection()
        {
            var selected = SelectedStorageTask();
            if (selected is null)
            {
                storageDetails.Text = inventory is { Tasks.Length: 0 }
                    ? "No configured tasks are available. Refresh storage after adding tasks; no files were changed."
                    : "Select a task row to see detailed storage metadata and the explicit deletion impact preview.";
                WorkspacePicker.SetActionState(exportTaskButton, false, "Export the selected task's known local data.", "Select a task row first.");
                WorkspacePicker.SetActionState(deleteRevisionsButton, false, "Delete selected retained revisions after confirmation.", "Select a task row first.");
                WorkspacePicker.SetActionState(copyStorageDetails, false, "Copy the selected task storage details.", "Select a task row first.");
                AutomationProperties.SetItemStatus(storageList, inventory is { Tasks.Length: 0 } ? "No configured tasks are listed." : "No task is selected.");
                return;
            }
            storageDetails.Text = selected.Details +
                $"\n\nDeletion impact preview: deleting retained revisions would remove {selected.RevisionCount:N0} readable revision(s) across {selected.RevisionFiles:N0} batch file(s) ({LocalDataSafety.FormatBytes(selected.RevisionBytes)}). Current accepted notebook pages, checkpoint progress, checklist and notes are preserved; released revisions cannot be restored afterward. No automatic deletion occurs.";
            WorkspacePicker.SetActionState(exportTaskButton, true, "Export the selected task's known notebook and task data to a zip backup.", "");
            WorkspacePicker.SetActionState(deleteRevisionsButton, selected.RevisionFiles > 0 || selected.RevisionCount > 0,
                "Delete only the selected task's retained revisions after an impact confirmation.",
                "This task has no retained revision files to delete.");
            WorkspacePicker.SetActionState(copyStorageDetails, true, "Copy the storage summary and selected task metadata or impact preview.", "");
            AutomationProperties.SetItemStatus(storageList,
                $"Selected task {selected.TaskName}: {selected.FileCount:N0} known file(s), {selected.RevisionCount:N0} retained revision(s) across {selected.RevisionFiles:N0} revision batch file(s).");
        }

        var tabs = WorkspaceDesign.Navigation();
        AutomationProperties.SetName(tabs, "Local data safety sections");
        AutomationProperties.SetHelpText(tabs, "Recovery, Backup and restore, and Storage and revisions. Use arrow keys between tabs; switching tabs changes nothing.");
        tabs.Items.Add(WorkspaceDialog.Page("Recovery", "Undo", recoveryPanel));
        tabs.Items.Add(WorkspaceDialog.Page("Backup and restore", "Save", backupPanel));
        tabs.Items.Add(WorkspaceDialog.Page("Storage and revisions", "Tasks", storagePanel));
        root.Children.Add(tabs);
        Content = root;

        refreshRecovery.Click += (_, _) => { LoadRecovery(); feedback.Text = marker is null ? "No recovery notice is pending." : "Recovery notice refreshed. No session or application was restarted."; };
        inspectCheckpoint.Click += (_, _) =>
        {
            if (marker is null) return;
            try
            {
                WorkspaceDialog.ShowReport(this, "Checkpoint integrity · " + marker.TaskName, store.InspectCheckpoint(marker.TaskName) +
                    "\n\nRead-only inspection. Nothing was restored, repaired or started.");
                feedback.Text = "Checkpoint inspection finished. No changes were made.";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException)
            {
                feedback.Text = "Could not inspect the checkpoint: " + exception.Message;
            }
        };
        historyButton.Click += (_, _) =>
        {
            if (openHistory is null)
            {
                feedback.Text = "Task history is available from Focus tools or the footer while a task is open.";
                return;
            }
            feedback.Text = "Opened task history for explicit review. Preview and restore any retained revision there.";
            openHistory(this);
        };
        clearMarker.Click += (_, _) =>
        {
            if (marker is null) return;
            if (!FocusDialog.Confirm(this, "Clear the interrupted-session notice for \"" + marker.TaskName + "\"?\n\nOnly the notice marker is removed. No checkpoint, notebook, revision, history, configuration or session data is deleted or changed.", "Clear recovery notice"))
                return;
            try
            {
                store.ClearInterruptedSession();
                LoadRecovery();
                feedback.Text = "Cleared only the interrupted-session notice. Task checkpoints and revisions remain available in task history.";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                feedback.Text = "Could not clear the recovery notice: " + exception.Message;
            }
        };

        taskDefinitionsCheck.Checked += (_, _) => RefreshBackupSummary();
        taskDefinitionsCheck.Unchecked += (_, _) => RefreshBackupSummary();
        notebookCheck.Checked += (_, _) => RefreshBackupSummary();
        notebookCheck.Unchecked += (_, _) => RefreshBackupSummary();
        settingsCheck.Checked += (_, _) => RefreshBackupSummary();
        settingsCheck.Unchecked += (_, _) => RefreshBackupSummary();
        paletteCheck.Checked += (_, _) => RefreshBackupSummary();
        paletteCheck.Unchecked += (_, _) => RefreshBackupSummary();

        try
        {
            string[] taskNames = tasksProvider().Select(task => task.TaskName).ToArray();
            backupTasks.ItemsSource = taskNames;
            if (taskNames.Length > 0) backupTasks.SelectAll();
        }
        catch (Exception exception)
        {
            tasksLoadError = exception.Message;
            feedback.Text = "Could not list configured tasks: " + exception.Message;
        }
        taskDefinitionsCheck.IsChecked = true;
        notebookCheck.IsChecked = true;
        settingsCheck.IsChecked = true;
        paletteCheck.IsChecked = true;
        selectAllTasks.Click += (_, _) => { backupTasks.SelectAll(); RefreshBackupSummary(); };
        clearTaskSelection.Click += (_, _) => { backupTasks.UnselectAll(); RefreshBackupSummary(); };
        backupTasks.SelectionChanged += (_, _) => RefreshBackupSummary();
        overwriteCheck.Checked += (_, _) => UpdateRestoreButton();
        overwriteCheck.Unchecked += (_, _) => UpdateRestoreButton();
        copyRecoveryReport.Click += (_, _) => WorkspacePicker.CopyText(recoveryText.Text, message => feedback.Text = message, "recovery report");
        copyBackupSelection.Click += (_, _) =>
        {
            var selectedNames = backupTasks.SelectedItems.Cast<string>().ToArray();
            string tasksLine = selectedNames.Length == 0 ? "Tasks: none selected." : "Tasks: " + string.Join(", ", selectedNames);
            WorkspacePicker.CopyText(backupSummary.Text + Environment.NewLine + tasksLine, message => feedback.Text = message, "backup selection summary");
        };
        copyStorageDetails.Click += (_, _) =>
        {
            if (SelectedStorageTask() is null)
            {
                feedback.Text = "Select a task row before copying storage details.";
                return;
            }
            WorkspacePicker.CopyText(storageSummary.Text + Environment.NewLine + Environment.NewLine + storageDetails.Text,
                message => feedback.Text = message, "selected task storage details");
        };

        LocalDataBackupSelection CurrentBackupSelection()
        {
            var selectedTasks = backupTasks.SelectedItems.Cast<string>().ToArray();
            return new LocalDataBackupSelection(taskDefinitionsCheck.IsChecked == true, notebookCheck.IsChecked == true,
                settingsCheck.IsChecked == true, paletteCheck.IsChecked == true, selectedTasks);
        }

        exportBackupButton.Click += (_, _) =>
        {
            var selection = CurrentBackupSelection();
            string? selectionProblem = LocalDataSafety.SelectionProblem(selection);
            if (selectionProblem is not null)
            {
                feedback.Text = selectionProblem;
                return;
            }
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Focus local backup (*.zip)|*.zip",
                DefaultExt = ".zip",
                AddExtension = true,
                FileName = "Focus-local-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".zip",
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                var manifest = store.ExportLocalBackup(dialog.FileName, configPath, selection, tasksProvider());
                long bytes = manifest.Entries.Sum(entry => entry.Bytes);
                feedback.Text = $"Exported {manifest.Entries.Length:N0} allowlisted entr{(manifest.Entries.Length == 1 ? "y" : "ies")} ({LocalDataSafety.FormatBytes(bytes)}) to the chosen backup. No local data or settings changed.";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or FormatException)
            {
                feedback.Text = "Could not export the local backup: " + exception.Message;
            }
        };

        previewRestoreButton.Click += (_, _) =>
        {
            var picker = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Focus local backup (*.zip)|*.zip",
                CheckFileExists = true,
                Multiselect = false
            };
            if (picker.ShowDialog(this) != true) return;
            selectedArchive = picker.FileName;
            restorePreview = store.PreviewLocalRestore(selectedArchive, configPath);
            overwriteCheck.IsChecked = false;
            restorePreviewText.Text = LocalDataSafety.FormatRestorePreview(restorePreview);
            restorePreviewText.ScrollToHome();
            UpdateRestoreButton();
            feedback.Text = restorePreview.IsValid
                ? (restorePreview.HasChanges ? "Backup validated. Review every New, Same and Different entry before restoring." : "Backup validated; every reviewed entry is already identical to local data.")
                : "The backup was not accepted for restore: " + restorePreview.Error;
        };

        restoreButton.Click += (_, _) =>
        {
            if (selectedArchive is null || restorePreview is not { IsValid: true } || !restorePreview.HasChanges) return;
            bool overwrite = overwriteCheck.IsChecked == true;
            if (restorePreview.ConflictCount > 0 && !overwrite) return;
            if (!FocusDialog.Confirm(this, LocalDataSafety.FormatRestorePreview(restorePreview) +
                "\n\nRestore these reviewed entries now?\n• Existing replaced files keep .bak copies.\n• Unlisted local files are never deleted.\n• Task definitions merge only selected tasks and preserve unrelated tasks; malformed configuration is never discarded.\n• Restored workspace settings and palettes may need a restart to appear in already open controls.", "Restore reviewed local backup"))
                return;
            try
            {
                var result = store.ApplyLocalRestore(selectedArchive, configPath, overwrite);
                feedback.Text = result.Summary;
                restorePreview = null;
                selectedArchive = null;
                overwriteCheck.IsChecked = false;
                restorePreviewText.Text = "Restore finished. Choose Preview restore from backup to review another backup file.";
                UpdateRestoreButton();
                reloadAfterRestore();
                LoadStorage();
                LoadRecovery();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or FormatException)
            {
                feedback.Text = "Restore did not finish: " + exception.Message + " Review the preview again before retrying.";
                restorePreview = store.PreviewLocalRestore(selectedArchive!, configPath);
                restorePreviewText.Text = LocalDataSafety.FormatRestorePreview(restorePreview);
                UpdateRestoreButton();
            }
        };

        refreshStorageButton.Click += (_, _) => { LoadStorage(); feedback.Text = "Storage metadata refreshed. Nothing was deleted or changed."; };
        storageList.SelectionChanged += (_, _) => UpdateStorageSelection();
        exportTaskButton.Click += (_, _) =>
        {
            var selected = SelectedStorageTask();
            if (selected is null) return;
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Focus local backup (*.zip)|*.zip",
                DefaultExt = ".zip",
                AddExtension = true,
                FileName = "Focus-" + selected.TaskName.Replace(' ', '-') + "-data.zip",
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                var selection = new LocalDataBackupSelection(false, true, false, false, new[] { selected.TaskName });
                var manifest = store.ExportLocalBackup(dialog.FileName, configPath, selection, tasksProvider());
                feedback.Text = $"Exported {manifest.Entries.Length:N0} known notebook/task data entr{(manifest.Entries.Length == 1 ? "y" : "ies")} for \"{selected.TaskName}\". Current task data was not changed.";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or FormatException)
            {
                feedback.Text = "Could not export selected task data: " + exception.Message;
            }
        };
        deleteRevisionsButton.Click += (_, _) =>
        {
            var selected = SelectedStorageTask();
            if (selected is null) return;
            string impact = $"Delete retained notebook revisions for task \"{selected.TaskName}\"?\n\nImpact preview:\n• {selected.RevisionCount:N0} readable retained revision(s) in {selected.RevisionFiles:N0} batch file(s), {LocalDataSafety.FormatBytes(selected.RevisionBytes)}.\n• Current accepted notebook pages, checkpoint progress, checklist, parked notes and active notes stay intact.\n• Deleted revisions cannot be restored afterward unless you exported a backup earlier.\n• No automatic eviction, ceiling or other task is affected.";
            if (!FocusDialog.Confirm(this, impact, "Delete retained notebook revisions")) return;
            try
            {
                string? warning = store.ClearTaskRevisions(selected.TaskName);
                LoadStorage(selected.TaskName);
                feedback.Text = warning ?? $"Deleted retained notebook revisions for \"{selected.TaskName}\". Current accepted notebook pages and checkpoint content were preserved.";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
            {
                feedback.Text = "Could not delete retained revisions: " + exception.Message;
            }
        };

        PreviewKeyDown += (_, args) =>
        {
            Key pressed = args.Key == Key.System ? args.SystemKey : args.Key;
            if (Keyboard.Modifiers == ModifierKeys.Alt && pressed is Key.D1 or Key.D2 or Key.D3)
            {
                tabs.SelectedIndex = pressed == Key.D1 ? 0 : pressed == Key.D2 ? 1 : 2;
                args.Handled = true;
                return;
            }
            if (args.Key != Key.F5) return;
            args.Handled = true;
            if (tabs.SelectedIndex == 0)
            {
                LoadRecovery();
                feedback.Text = "Recovery notice refreshed from local metadata. No session or application was started.";
            }
            else if (tabs.SelectedIndex == 1)
            {
                RefreshBackupSummary();
                feedback.Text = "Backup selection summary refreshed. Selected categories, tasks and files are unchanged.";
            }
            else
            {
                LoadStorage(SelectedStorageTask()?.TaskName);
                feedback.Text = "Storage metadata refreshed. Nothing was deleted or changed.";
            }
        };
        Loaded += (_, _) =>
        {
            LoadRecovery();
            RefreshBackupSummary();
            LoadStorage();
            tabs.SelectedIndex = openRecoveryTab ? 0 : 1;
            if (openRecoveryTab) refreshRecovery.Focus();
            else exportBackupButton.Focus();
        };
    }
}
