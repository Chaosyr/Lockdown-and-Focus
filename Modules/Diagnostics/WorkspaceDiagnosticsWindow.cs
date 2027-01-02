using Lockdown_and_Focus.Presentation;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus.Diagnostics;

/// <summary>Read-only local diagnostic centre with selective copy/export, offline readiness and on-demand performance samples.</summary>
internal sealed class WorkspaceDiagnosticsWindow : Window
{
    /// <summary>Creates the diagnostic centre without changing workspace state, fetching content or starting background measurements.</summary>
    /// <param name="snapshotProvider">Supplies local observations for the five diagnostic sections.</param>
    /// <param name="readinessProvider">Rechecks only explicitly selected local readiness items.</param>
    /// <param name="measureProvider">Runs one deliberate on-demand performance sample when activated.</param>
    internal WorkspaceDiagnosticsWindow(Func<WorkspaceDiagnosticSnapshot> snapshotProvider,
        Func<WorkspaceOfflineReadinessReport> readinessProvider,
        Func<WorkspacePerformanceSample[]> measureProvider)
    {
        if (snapshotProvider is null) throw new ArgumentNullException(nameof(snapshotProvider));
        if (readinessProvider is null) throw new ArgumentNullException(nameof(readinessProvider));
        if (measureProvider is null) throw new ArgumentNullException(nameof(measureProvider));
        Title = "Workspace diagnostic centre";
        Width = 920;
        Height = 660;
        MinWidth = 420;
        MinHeight = 360;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        System.Windows.Automation.AutomationProperties.SetName(root, "Workspace diagnostic centre layout");
        System.Windows.Automation.AutomationProperties.SetHelpText(root, "Read-only window with Reports, Offline readiness and Performance health sections. Closing changes nothing and no resource, setting or measurement starts automatically.");
        var heading = WorkspaceDialog.Heading("Workspace diagnostic centre", "Info",
            "Read-only local reports for WebView2, embedding, storage, speech, spelling, offline readiness and on-demand performance. Nothing here launches a resource, fetches a website, changes settings or tracks activity.");
        System.Windows.Automation.AutomationProperties.SetName(heading, "Workspace diagnostic centre heading and scope");
        System.Windows.Automation.AutomationProperties.SetHelpText(heading, "States that this window is a read-only local diagnostic centre. Nothing here launches resources, fetches websites, changes settings or tracks activity.");
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));

        var footer = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(footer, "Diagnostic centre feedback and close actions");
        System.Windows.Automation.AutomationProperties.SetHelpText(footer, "Shows operation feedback and the Close button. Closing is the only action in this band and changes no saved state.");
        var operationFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(operationFeedback, "Diagnostic centre feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(operationFeedback, "Reports copy, export, refresh and on-demand measurement feedback. These actions never change saved task data.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(operationFeedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(operationFeedback);
        var footerActions = WorkspaceDialog.Actions();
        var close = WorkspacePicker.Action(footerActions, "Close", "Close", () => DialogResult = true);
        close.IsCancel = true;
        close.ToolTip = "Close the diagnostic centre without changing any workspace state (Escape).";
        System.Windows.Automation.AutomationProperties.SetHelpText(close, "Closes this read-only window. Escape has the same effect. No saved record, setting, resource or session changes.");
        footer.Children.Add(footerActions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));

        var tabs = WorkspaceDesign.Navigation();
        System.Windows.Automation.AutomationProperties.SetName(tabs, "Diagnostic centre sections");
        System.Windows.Automation.AutomationProperties.SetHelpText(tabs, "Reports, Offline readiness and Performance health. Use arrow keys or Alt+1, Alt+2 and Alt+3 between tabs; changing tabs never changes state or starts a measurement.");

        // Reports tab: selective copy/export of read-only local diagnostic sections.
        var reportPanel = new StackPanel();
        var reportIntro = new TextBlock
        {
            Text = "Choose which local report sections to copy or export. Paths are redacted and note text, task names, dictionary words and file contents are never included. Previewing changes nothing; export writes only after an explicit destination choice.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        System.Windows.Automation.AutomationProperties.SetName(reportIntro, "Diagnostic report selection introduction");
        System.Windows.Automation.AutomationProperties.SetHelpText(reportIntro, "Explains selective local report copy and export, redacted paths and that previewing changes nothing. No settings or data change here.");
        reportPanel.Children.Add(reportIntro);
        var reportGuidance = new Expander { Header = "Report privacy, export and keyboard rules", IsExpanded = false, Margin = new Thickness(0, 0, 0, 8) };
        var reportGuidanceText = new TextBlock
        {
            Text = "Reports contain read-only local observations. Paths are redacted; note text, task names, dictionary words and file contents are never included. Previewing changes nothing; copying uses the selected sections, and export writes only after an explicit destination choice. Alt+1 shows Reports, Alt+2 shows Offline readiness and Alt+3 shows Performance health. Toggling sections or expanding guidance never changes settings, saved data, resources or measurements.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
        };
        System.Windows.Automation.AutomationProperties.SetName(reportGuidance, "Diagnostic report privacy, export and keyboard rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(reportGuidance, "Expands read-only privacy, copy, export and keyboard navigation guidance. Expanding changes nothing.");
        System.Windows.Automation.AutomationProperties.SetName(reportGuidanceText, "Diagnostic report privacy and shortcut reference");
        System.Windows.Automation.AutomationProperties.SetHelpText(reportGuidanceText, "Explains redacted report content, explicit copy and export, and Alt+1 to Alt+3 tab shortcuts without changing workspace data.");
        reportGuidance.Content = reportGuidanceText;
        reportPanel.Children.Add(reportGuidance);
        WorkspaceDiagnosticReport[] reports;
        string? initialReportError = null;
        try
        {
            reports = WorkspaceDiagnosticCenter.Build(snapshotProvider());
        }
        catch (Exception exception)
        {
            reports = WorkspaceDiagnosticCenter.Build(new WorkspaceDiagnosticSnapshot());
            initialReportError = "Some local observations were unavailable: " + exception.GetType().Name;
        }
        var reportChecks = new Dictionary<string, CheckBox>(StringComparer.OrdinalIgnoreCase);
        bool settingReportChecks = false;
        foreach (WorkspaceDiagnosticReport report in reports)
        {
            var check = new CheckBox { Content = report.Title, Margin = new Thickness(0, 2, 0, 2), ToolTip = "Include " + report.Title + " in copied or exported diagnostic text. Selection changes nothing else." };
            System.Windows.Automation.AutomationProperties.SetName(check, "Include " + report.Title + " diagnostic report");
            System.Windows.Automation.AutomationProperties.SetHelpText(check, "Includes the " + report.Title + " section in the preview, copied text and exported report. No observation is changed by toggling this option.");
            reportChecks[report.Id] = check;
            reportPanel.Children.Add(check);
        }
        var reportCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(reportCount, "Selected diagnostic report count");
        System.Windows.Automation.AutomationProperties.SetHelpText(reportCount, "Shows how many report sections are selected for preview, copy and export. Updating it changes nothing.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(reportCount, System.Windows.Automation.AutomationLiveSetting.Polite);
        reportPanel.Children.Add(reportCount);
        var reportActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(reportActions, "Diagnostic report actions");
        System.Windows.Automation.AutomationProperties.SetHelpText(reportActions, "Copy, export, copy section index, select all, clear selection and refresh actions for the selected read-only report sections. None changes observations or saved data.");
        reportPanel.Children.Add(reportActions);
        var copyReports = WorkspacePicker.ActionButton(reportActions, "Copy selected", "Copy");
        var exportReports = WorkspacePicker.ActionButton(reportActions, "Export selected…", "Save");
        var copyIndex = WorkspacePicker.ActionButton(reportActions, "Copy section index", "Copy");
        var selectAllReports = WorkspacePicker.ActionButton(reportActions, "Select all reports", "Check");
        var clearReports = WorkspacePicker.ActionButton(reportActions, "Clear report selection", "Close");
        var refreshReports = WorkspacePicker.ActionButton(reportActions, "Refresh reports", "Refresh");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyIndex, "Copies all report section titles with Included or Excluded state and the sharing boundary, without report contents, paths or names. It changes no selection or report.");
        System.Windows.Automation.AutomationProperties.SetHelpText(selectAllReports, "Selects every available diagnostic report section for preview, copy and export. No observation or setting changes.");
        System.Windows.Automation.AutomationProperties.SetHelpText(clearReports, "Clears every report section selection so nothing is copied or exported until a section is selected again.");
        System.Windows.Automation.AutomationProperties.SetHelpText(refreshReports, "Reads current local observations again for the selected report preview. Refreshing starts no measurement, fetches nothing and changes no saved state.");
        var reportStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(reportStatus, "Diagnostic report action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(reportStatus, "Feedback for report selection, copy, export and refresh actions. Feedback is read-only and does not change settings or data.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(reportStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        reportPanel.Children.Add(reportStatus);
        var reportPreview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 230,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8)
        };
        System.Windows.Automation.AutomationProperties.SetName(reportPreview, "Selected local diagnostic report preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(reportPreview, "Read-only preview of selected redacted local diagnostic sections. Copy or export uses exactly this selected text. Review it before sharing.");
        reportPanel.Children.Add(reportPreview);

        WorkspaceDiagnosticReport[] SelectedReports() => WorkspaceDiagnosticCenter.Select(reports,
            reportChecks.Where(pair => pair.Value.IsChecked == true).Select(pair => pair.Key));

        void UpdateReportPreview()
        {
            WorkspaceDiagnosticReport[] selected = SelectedReports();
            reportPreview.Text = WorkspaceDiagnosticCenter.Compose(selected);
            reportCount.Text = $"{selected.Length:N0} of {reports.Length:N0} report section(s) selected. Preview and export include only selected sections; no private paths or note content are added.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(reportCount, reportCount.Text);
            System.Windows.Automation.AutomationProperties.SetItemStatus(reportPreview, $"Read-only preview · {selected.Length:N0} selected section(s).");
            foreach (var pair in reportChecks)
                System.Windows.Automation.AutomationProperties.SetItemStatus(pair.Value,
                    pair.Value.IsChecked == true ? "Included in preview, copy and export." : "Excluded from preview, copy and export.");
            WorkspacePicker.SetActionState(copyReports, selected.Length > 0,
                "Copy the selected diagnostic report sections to the local clipboard. Review the text before sharing.", "Select at least one report section first.");
            WorkspacePicker.SetActionState(exportReports, selected.Length > 0,
                "Write the selected diagnostic report sections to an explicit local text file.", "Select at least one report section first.");
            WorkspacePicker.SetActionState(copyIndex, reports.Length > 0,
                "Copy every report section title with its Included or Excluded state and the sharing boundary.", "No report sections are available to index.");
            WorkspacePicker.SetActionState(selectAllReports, reportChecks.Values.Any(check => check.IsChecked != true),
                "Select every diagnostic report section for preview, copy and export.", "All report sections are already selected.");
            WorkspacePicker.SetActionState(clearReports, reportChecks.Values.Any(check => check.IsChecked == true),
                "Clear every report section selection without changing observations.", "No report sections are currently selected.");
        }

        foreach (var check in reportChecks.Values)
        {
            check.Checked += (_, _) => { if (!settingReportChecks) UpdateReportPreview(); };
            check.Unchecked += (_, _) => { if (!settingReportChecks) UpdateReportPreview(); };
        }
        selectAllReports.Click += (_, _) =>
        {
            settingReportChecks = true;
            try { foreach (var check in reportChecks.Values) check.IsChecked = true; }
            finally { settingReportChecks = false; }
            UpdateReportPreview();
            reportStatus.Text = $"All {reports.Length:N0} report section(s) selected.";
        };
        clearReports.Click += (_, _) =>
        {
            settingReportChecks = true;
            try { foreach (var check in reportChecks.Values) check.IsChecked = false; }
            finally { settingReportChecks = false; }
            UpdateReportPreview();
            reportStatus.Text = "Report section selection cleared. Choose at least one section to copy or export.";
        };
        copyIndex.Click += (_, _) =>
        {
            string index = $"Diagnostic report sections ({reports.Length:N0}):" + Environment.NewLine +
                string.Join(Environment.NewLine, reports.Select(report =>
                    (reportChecks[report.Id].IsChecked == true ? "[Included] " : "[Excluded] ") + report.Title)) +
                Environment.NewLine + "Only included sections are copied or exported. No paths, task names, note text or dictionary words are included.";
            WorkspacePicker.CopyText(index, message => { reportStatus.Text = message; operationFeedback.Text = message; }, "diagnostic section index");
        };

        copyReports.Click += (_, _) => WorkspacePicker.CopyText(WorkspaceDiagnosticCenter.Compose(SelectedReports()),
            message => { reportStatus.Text = message; operationFeedback.Text = message; });
        exportReports.Click += (_, _) =>
        {
            WorkspaceDiagnosticReport[] selected = SelectedReports();
            if (selected.Length == 0)
            {
                reportStatus.Text = "Select at least one report section first.";
                return;
            }
            var file = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Diagnostic text report (*.txt)|*.txt", DefaultExt = ".txt",
                FileName = "WorkspaceDiagnostics.txt", OverwritePrompt = true
            };
            if (file.ShowDialog(this) != true) return;
            try
            {
                File.WriteAllText(file.FileName, WorkspaceDiagnosticCenter.Compose(selected));
                reportStatus.Text = "Selected diagnostic sections exported to the chosen local text file.";
                operationFeedback.Text = "Diagnostic report exported. Only selected sections were written.";
            }
            catch (Exception exception)
            {
                reportStatus.Text = "Could not export diagnostic report: " + exception.Message;
            }
        };
        refreshReports.Click += (_, _) =>
        {
            try
            {
                reports = WorkspaceDiagnosticCenter.Build(snapshotProvider());
                reportStatus.Text = "Local reports refreshed read-only. No setting, task, resource or measurement changed.";
            }
            catch (Exception exception)
            {
                reportStatus.Text = "Could not refresh local reports: " + exception.GetType().Name;
            }
            UpdateReportPreview();
        };
        if (initialReportError is not null) reportStatus.Text = initialReportError;
        UpdateReportPreview();
        tabs.Items.Add(WorkspaceDialog.Page("Reports", "Info", reportPanel));

        // Offline readiness tab: only explicit local selections, with intentional local recheck.
        var offlinePanel = new StackPanel();
        var offlineIntro = new TextBlock
        {
            Text = "Checks only explicitly selected local resources, cached icons and selected soundscapes. Check local readiness again rechecks local files and caches only. It never probes or prefetches websites, bypasses restrictions or delays puzzle skipping and recovery.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        System.Windows.Automation.AutomationProperties.SetName(offlineIntro, "Offline readiness scope introduction");
        System.Windows.Automation.AutomationProperties.SetHelpText(offlineIntro, "Explains that readiness checks use only explicit local resources, cached icons and selected soundscapes without network access, launch or recovery gating.");
        offlinePanel.Children.Add(offlineIntro);
        var offlineSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(offlineSummary, "Offline readiness summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(offlineSummary, "Summarizes local offline readiness for explicitly selected resources and caches. No website is probed and no data changes.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(offlineSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        offlinePanel.Children.Add(offlineSummary);
        var offlineActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(offlineActions, "Offline readiness actions");
        System.Windows.Automation.AutomationProperties.SetHelpText(offlineActions, "Recheck local readiness and copy the readiness report or summary. These actions use local data only and launch nothing.");
        offlinePanel.Children.Add(offlineActions);
        var recheckOffline = WorkspacePicker.ActionButton(offlineActions, "Check local readiness again", "Refresh");
        var copyOffline = WorkspacePicker.ActionButton(offlineActions, "Copy readiness report", "Copy");
        var copyOfflineSummary = WorkspacePicker.ActionButton(offlineActions, "Copy offline summary", "Copy");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyOfflineSummary, "Copies only the offline readiness summary and the local-only scope boundary, without the per-item report. It performs no network request and changes no data.");
        System.Windows.Automation.AutomationProperties.SetHelpText(recheckOffline, "Rechecks only the explicit local resources, cached icons and selected soundscapes. Performs no network request and does not launch anything.");
        var offlineFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(offlineFeedback, "Offline readiness feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(offlineFeedback, "Feedback for local readiness rechecks and copy actions. No website was requested, no resource was launched and no saved data changed.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(offlineFeedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        offlinePanel.Children.Add(offlineFeedback);
        var offlinePreview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 260,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8)
        };
        System.Windows.Automation.AutomationProperties.SetName(offlinePreview, "Offline readiness report preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(offlinePreview, "Read-only local offline readiness report. Available and unavailable items reflect local files only; no website was probed.");
        offlinePanel.Children.Add(offlinePreview);
        string offlineText = "";
        string offlineSummaryText = "";
        void UpdateOffline(WorkspaceOfflineReadinessReport report)
        {
            offlineText = report.Text;
            offlinePreview.Text = offlineText;
            offlineSummary.Text = report.Summary;
            offlineSummaryText = report.Summary + Environment.NewLine +
                "Scope: explicit local resources, cached icons and selected soundscapes only. No website was probed, nothing was launched and no data changed.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(offlineSummary, report.Summary);
            System.Windows.Automation.AutomationProperties.SetItemStatus(offlinePreview, "Read-only offline readiness report. " + report.Summary);
            WorkspacePicker.SetActionState(copyOffline, true,
                "Copy the local offline readiness report with redacted paths to the local clipboard.", "");
            WorkspacePicker.SetActionState(copyOfflineSummary, !string.IsNullOrWhiteSpace(report.Summary),
                "Copy only the offline readiness summary and local-only scope boundary without the full item list.",
                "No offline readiness summary is available yet.");
        }
        copyOfflineSummary.Click += (_, _) => WorkspacePicker.CopyText(offlineSummaryText, message =>
        {
            offlineFeedback.Text = message;
            operationFeedback.Text = message;
        }, "offline readiness summary");
        recheckOffline.Click += (_, _) =>
        {
            try
            {
                WorkspaceOfflineReadinessReport report = readinessProvider();
                UpdateOffline(report);
                offlineFeedback.Text = "Local readiness rechecked. No website was requested and no resource was launched.";
            }
            catch (Exception exception)
            {
                offlineFeedback.Text = "Could not check local readiness: " + exception.GetType().Name;
            }
        };
        copyOffline.Click += (_, _) => WorkspacePicker.CopyText(offlineText, message =>
        {
            offlineFeedback.Text = message;
            operationFeedback.Text = message;
        });
        try
        {
            UpdateOffline(readinessProvider());
        }
        catch (Exception exception)
        {
            UpdateOffline(WorkspaceOfflineReadiness.Evaluate(Array.Empty<WorkspaceOfflineItem>()));
            offlineFeedback.Text = "Local readiness was unavailable: " + exception.GetType().Name;
        }
        tabs.Items.Add(WorkspaceDialog.Page("Offline readiness", "Refresh", offlinePanel));

        // Performance health tab: one explicit on-demand sample; no timer or background activity.
        var performancePanel = new StackPanel();
        var performanceIntro = new TextBlock
        {
            Text = "Performance health runs only when Measure now is chosen. It records one local sample of notebook save preparation, preview parsing and preview rendering on the current notebook snapshot, with the content conditions. The last sample stays in this window only and is not saved or compared over time.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        System.Windows.Automation.AutomationProperties.SetName(performanceIntro, "Performance health scope introduction");
        System.Windows.Automation.AutomationProperties.SetHelpText(performanceIntro, "Explains that performance health measures only on request, keeps one in-memory sample in this window and never starts a background timer or saves results.");
        performancePanel.Children.Add(performanceIntro);
        var performanceSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(performanceSummary, "Performance health sample summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(performanceSummary, "Summarizes the last on-demand local performance sample and its conditions. No sample is saved or compared over time.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(performanceSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        performancePanel.Children.Add(performanceSummary);
        var performanceActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(performanceActions, "Performance health actions");
        System.Windows.Automation.AutomationProperties.SetHelpText(performanceActions, "Measure one on-demand local sample, clear the last sample or copy the sample. No action runs in the background or writes a measurement file.");
        performancePanel.Children.Add(performanceActions);
        var measureNow = WorkspacePicker.ActionButton(performanceActions, "Measure now", "Play");
        var clearSample = WorkspacePicker.ActionButton(performanceActions, "Clear last sample", "Delete");
        var copyPerformance = WorkspacePicker.ActionButton(performanceActions, "Copy sample", "Copy");
        System.Windows.Automation.AutomationProperties.SetHelpText(measureNow, "Runs one on-demand local in-memory sample on the current notebook snapshot. No background timing starts and no file is written by the measurement.");
        System.Windows.Automation.AutomationProperties.SetHelpText(clearSample, "Clears the last on-demand sample from this window only. Saved notes, settings and revisions stay unchanged.");
        var performanceFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(performanceFeedback, "Performance health feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(performanceFeedback, "Feedback for on-demand measurement, clearing and copy actions. The sample stays in this window only and no saved data changes.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(performanceFeedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        performancePanel.Children.Add(performanceFeedback);
        var performancePreview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 260,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8)
        };
        System.Windows.Automation.AutomationProperties.SetName(performancePreview, "Performance health last sample");
        System.Windows.Automation.AutomationProperties.SetHelpText(performancePreview, "Read-only last on-demand local performance sample with conditions and explicit limits. The sample stays in this window only.");
        performancePanel.Children.Add(performancePreview);
        WorkspacePerformanceSample[] lastSamples = Array.Empty<WorkspacePerformanceSample>();
        void UpdatePerformance()
        {
            performancePreview.Text = WorkspacePerformanceHealth.Compose(lastSamples);
            performanceSummary.Text = WorkspacePerformanceHealth.Summary(lastSamples);
            bool hasSample = lastSamples.Any(sample => sample is { IsValid: true });
            WorkspacePicker.SetActionState(clearSample, hasSample,
                "Clear the last on-demand sample from this window only.", "No on-demand sample has been measured in this window yet.");
            WorkspacePicker.SetActionState(copyPerformance, hasSample,
                "Copy the last on-demand sample, conditions and limits to the local clipboard.", "No on-demand sample has been measured in this window yet.");
        }
        measureNow.Click += (_, _) =>
        {
            try
            {
                lastSamples = measureProvider() ?? Array.Empty<WorkspacePerformanceSample>();
                bool hasSample = lastSamples.Any(sample => sample is { IsValid: true });
                performanceFeedback.Text = hasSample
                    ? "On-demand sample recorded in this window only. No background timer is running."
                    : "No valid on-demand sample was returned by the workspace.";
            }
            catch (Exception exception)
            {
                lastSamples = Array.Empty<WorkspacePerformanceSample>();
                performanceFeedback.Text = "Could not measure the local notebook sample: " + exception.GetType().Name;
            }
            UpdatePerformance();
        };
        clearSample.Click += (_, _) =>
        {
            lastSamples = Array.Empty<WorkspacePerformanceSample>();
            UpdatePerformance();
            performanceFeedback.Text = "Last on-demand sample cleared from this window only. No saved data changed.";
        };
        copyPerformance.Click += (_, _) => WorkspacePicker.CopyText(performancePreview.Text, message =>
        {
            performanceFeedback.Text = message;
            operationFeedback.Text = message;
        });
        UpdatePerformance();
        tabs.Items.Add(WorkspaceDialog.Page("Performance health", "Clock", performancePanel));

        root.Children.Add(tabs);
        Content = root;
        PreviewKeyDown += (_, args) =>
        {
            Key key = args.Key == Key.System ? args.SystemKey : args.Key;
            if (Keyboard.Modifiers == ModifierKeys.Alt && (key is Key.D1 or Key.D2 or Key.D3))
            {
                tabs.SelectedIndex = key switch { Key.D1 => 0, Key.D2 => 1, _ => 2 };
                args.Handled = true;
            }
        };
        Loaded += (_, _) => tabs.Focus();
    }
}
