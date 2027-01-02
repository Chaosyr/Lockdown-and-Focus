using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Settings;
using Lockdown_and_Focus.Storage;
using Lockdown_and_Focus.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus.Planning;

/// <summary>Initial section of the shared focus tools editor.</summary>
internal enum FocusToolsPage
{
    Progress,
    Checklist,
    ParkingLot,
    BreaksAndHistory,
    ResumeNote,
    Intention
}

/// <summary>
/// Edits a private draft of the retained task checkpoint without changing task configuration or exit rules.
/// </summary>
internal sealed class FocusProgressWindow : Window
{
    /// <summary>Last accepted checkpoint, or the original when cancelled.</summary>
    internal FocusProgress Result { get; private set; }
    /// <summary>Accepted session companion settings.</summary>
    internal FocusCompanion CompanionResult { get; private set; }

    /// <summary>Previews and edits incoming steps without changing the parent draft until explicit acceptance.</summary>
    /// <param name="task">Current configured task name.</param>
    /// <param name="saved">Existing task-local template, if any.</param>
    /// <param name="draft">Current draft including completed steps.</param>
    /// <returns>New draft after the selected operation, or null for cancellation.</returns>
    private FocusStep[]? PreviewChecklistTemplate(string task, FocusStep[] saved, FocusStep[] draft)
    {
        List<(string Name, string Text)> templates = new();
        if (saved.Length > 0)
            templates.Add(("Saved for " + task, string.Join(Environment.NewLine, saved.Select(step => step.Text))));
        templates.Add(("Reading", "Identify the chapter or section\nRead the selected material\nRecord a summary in my own words\nNote open questions\nChoose a next reading action"));
        templates.Add(("Writing", "Review the intended audience and goal\nOutline the next section\nWrite a first draft\nReview clarity and evidence\nRecord the next revision action"));
        templates.Add(("Research", "Define the research question\nIdentify candidate sources\nReview the source and locator\nSeparate quotations from interpretation\nRecord remaining uncertainties"));
        templates.Add(("Meeting", "Review agenda\nRecord decisions\nIdentify action items\nConfirm follow-up"));

        Window dialog = new() { Title = "Checklist templates", Width = 620, MinWidth = 350 };
        StackPanel body = new();
        ComboBox picker = new() { ItemsSource = templates.Select(item => item.Name).ToArray(), SelectedIndex = 0 };
        TextBox incoming = new()
        {
            Text = templates[0].Text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            Height = 170, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, UndoLimit = -1
        };
        ComboBox mode = new() { ItemsSource = new[] { "Merge new labels (keep existing ticks)", "Append all incoming steps", "Replace entire draft (unchecked)" }, SelectedIndex = 0 };
        System.Windows.Automation.AutomationProperties.SetName(picker, "Checklist template");
        System.Windows.Automation.AutomationProperties.SetHelpText(picker, "Choose a saved task checklist or a built-in template. The choice changes only the editable preview copy.");
        picker.ToolTip = "Choose a saved task checklist or a built-in template. Existing draft steps stay unchanged until Apply.";
        System.Windows.Automation.AutomationProperties.SetName(incoming, "Incoming checklist steps");
        System.Windows.Automation.AutomationProperties.SetHelpText(incoming, "Edit one step per line. Press Ctrl+Enter to apply when at least one nonempty step is present. Existing draft steps stay unchanged until Apply.");
        incoming.ToolTip = "Edit one step per line. Ctrl+Enter applies to the checklist draft; Cancel keeps the original draft.";
        System.Windows.Automation.AutomationProperties.SetName(mode, "Checklist template application mode");
        System.Windows.Automation.AutomationProperties.SetHelpText(mode, "Merge keeps existing ticks, Append adds the incoming steps and Replace discards all current draft steps after confirmation.");
        mode.ToolTip = "Merge keeps existing draft ticks; Append adds incoming steps; Replace discards current draft steps after confirmation.";
        string templateBase = templates[0].Text;
        TextBlock summary = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) };
        ListBox duplicates = new() { MaxHeight = 115, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        System.Windows.Automation.AutomationProperties.SetName(duplicates, "Incoming labels repeated within the template or already present in the draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(duplicates, "Lists incoming labels repeated in the template or already present in the draft. Repeated labels are never silently removed.");
        duplicates.ToolTip = "Review repeated incoming labels before applying the template; duplicate labels are never removed silently.";
        System.Windows.Automation.AutomationProperties.SetName(summary, "Checklist template preview summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(summary, "Reports incoming step, line and duplicate counts for the preview. Nothing changes in the checklist draft until Apply to draft is chosen.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(summary, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(new Label { Content = "Template", Target = picker });
        body.Children.Add(picker);
        body.Children.Add(new Label { Content = "Incoming steps (one per line; editable copy)", Target = incoming });
        body.Children.Add(incoming);
        body.Children.Add(new Label { Content = "Apply to existing draft", Target = mode });
        body.Children.Add(mode);
        body.Children.Add(summary);
        body.Children.Add(new Label { Content = "Duplicate review", Target = duplicates });
        body.Children.Add(duplicates);
        var actions = WorkspaceDialog.Actions();
        FocusStep[]? accepted = null;
        Button apply = WorkspacePicker.Action(actions, "Apply to draft", "Check", Apply);
        System.Windows.Automation.AutomationProperties.SetName(apply, "Apply previewed checklist steps to draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(apply, "Applies the previewed incoming steps to the parent checklist draft using the chosen mode. Save checkpoint is still required to retain them; Cancel keeps the original draft.");
        apply.ToolTip = "Apply the previewed steps to the checklist draft only (Save checkpoint is still required).";
        Button restoreTemplate = WorkspacePicker.Action(actions, "Restore template text", "Undo", () => { incoming.Text = templateBase; incoming.Focus(); });
        System.Windows.Automation.AutomationProperties.SetName(restoreTemplate, "Restore selected checklist template text");
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreTemplate, "Restores the selected built-in or saved template text without changing the checklist draft.");
        restoreTemplate.ToolTip = "Restore the selected template's original text in the preview and incoming field.";
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void Refresh()
        {
            FocusStep[] steps = FocusCompanion.ParseSteps(incoming.Text);
            ChecklistTemplateMode selected = (ChecklistTemplateMode)Math.Clamp(mode.SelectedIndex, 0, 2);
            HashSet<string> labels = new(draft.Select(step => step.Text.Trim()), StringComparer.OrdinalIgnoreCase);
            List<string> repeated = new();
            foreach (FocusStep step in steps)
                if (!labels.Add(step.Text.Trim()))
                    repeated.Add(step.Text);
            duplicates.ItemsSource = repeated.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            FocusStep[] result = FocusCompanion.ApplyChecklistTemplate(draft, steps, selected);
            string warning = selected == ChecklistTemplateMode.Replace && draft.Length > 0
                ? $" Replace mode will discard all {draft.Length:N0} current draft step(s) after confirmation."
                : "";
            summary.Text = $"{steps.Length:N0} incoming · {repeated.Count:N0} repeated label(s) · resulting draft: {result.Length:N0} steps, {result.Count(step => step.Completed):N0} checked." + warning;
            WorkspacePicker.SetActionState(apply, steps.Length > 0, "Apply the incoming steps to the checklist draft (Ctrl+Enter).", "Enter at least one nonempty step before applying.");
            WorkspacePicker.SetActionState(restoreTemplate, !string.Equals(incoming.Text, templateBase, StringComparison.Ordinal),
                "Restore the selected template text without changing the checklist draft.", "Incoming steps already match the selected template.");
        }
        void Apply()
        {
            FocusStep[] steps = FocusCompanion.ParseSteps(incoming.Text);
            if (steps.Length == 0)
                return;
            ChecklistTemplateMode selected = (ChecklistTemplateMode)Math.Clamp(mode.SelectedIndex, 0, 2);
            if (selected == ChecklistTemplateMode.Replace && draft.Length > 0 &&
                !FocusDialog.Confirm(dialog, "Replace the entire draft, including its existing completion marks? Cancel keeps your draft.", "Replace checklist draft"))
                return;
            accepted = FocusCompanion.ApplyChecklistTemplate(draft, steps, selected);
            dialog.DialogResult = true;
        }
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedIndex >= 0)
            {
                templateBase = templates[picker.SelectedIndex].Text;
                incoming.Text = templateBase;
            }
        };
        incoming.TextChanged += (_, _) => Refresh();
        mode.SelectionChanged += (_, _) => Refresh();
        incoming.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control && apply.IsEnabled)
            {
                apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, apply));
                args.Handled = true;
            }
        };
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "List",
            "Preview and edit a copy. Existing duplicate steps are never silently removed. Save the parent checkpoint to retain changes."), body, actions);
        dialog.Loaded += (_, _) => picker.Focus();
        Refresh();
        return WorkspaceDialog.Show(dialog, this) == true ? accepted : null;
    }

    /// <summary>Creates the optional progress and next-action editor.</summary>
    /// <param name="task">Visible task name.</param>
    /// <param name="current">Existing session checkpoint.</param>
    /// <param name="companion">Current checklist, notes and break preferences.</param>
    /// <param name="store">Local reusable checklist store.</param>
    /// <param name="page">Initially selected section.</param>
    /// <param name="createEditor">Optional factory receiving parked Markdown and its accessible label; null uses the default editor.</param>
    internal FocusProgressWindow(string task, FocusProgress current, FocusCompanion companion, FocusLocalStore store, FocusToolsPage page = FocusToolsPage.Progress, Func<string, string, WorkspaceMarkdownEditor>? createEditor = null)
    {
        Result = current;
        CompanionResult = companion;
        BreakSuggestionPreferences suggestionOriginal = BreakSuggestionPreferences.Default;
        string? suggestionLoadError = null;
        try { suggestionOriginal = store.LoadBreakSuggestions(task); }
        catch (Exception exception) { suggestionLoadError = exception.Message; }
        Title = "Focus tools";
        Width = 920;
        Height = 660;
        MinWidth = 360;
        MinHeight = 340;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var tabs = WorkspaceDesign.Navigation();
        System.Windows.Automation.AutomationProperties.SetName(tabs, "Focus tools sections");
        System.Windows.Automation.AutomationProperties.SetHelpText(tabs, "Switch between Progress, Checklist, Intention & done and Options with Ctrl+Tab or the arrow keys. No draft change applies until Save checkpoint; Cancel discards it.");
        var panel = new StackPanel();
        var header = WorkspaceDialog.Heading("Focus tools", "Focus", task);
        var sectionGuide = new Expander { Header = "Section shortcuts and save rules", IsExpanded = false, Margin = new Thickness(0, 0, 0, 0) };
        var sectionGuideText = new TextBlock
        {
            Text = "Ctrl+1–6 switch sections with the tabs: 1 Progress, 2 Checklist, 3 Parking lot, 4 Breaks & history, 5 Resume note, 6 Intention & done. Ctrl+Tab and arrow keys also change sections. Enter saves checkpoint when focus is in the footer; Escape cancels and discards the draft. Breaks and leaving never require saving.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
        };
        System.Windows.Automation.AutomationProperties.SetName(sectionGuide, "Focus tools shortcuts and save rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(sectionGuide, "Expands a read-only reference for section shortcuts and Save checkpoint or Cancel rules. Viewing it changes no draft or saved value.");
        System.Windows.Automation.AutomationProperties.SetName(sectionGuideText, "Focus tools section shortcut reference");
        System.Windows.Automation.AutomationProperties.SetHelpText(sectionGuideText, "Lists Ctrl+1 through Ctrl+6 section shortcuts, Ctrl+Tab and arrow navigation, Enter save and Escape cancel behavior. Breaks and leaving remain independent of saving.");
        sectionGuide.Content = sectionGuideText;
        header.Children.Add(sectionGuide);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        panel.Children.Add(WorkspaceDialog.Heading("Recorded goal & next action", "Tasks"));
        var progressIntro = new TextBlock { Text = "Optional checkpoint. Saved progress and checklist ticks carry over to your next session of this task. You can take breaks or leave regardless of progress.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 12) };
        System.Windows.Automation.AutomationProperties.SetName(progressIntro, "Checkpoint scope and self-reported progress");
        System.Windows.Automation.AutomationProperties.SetHelpText(progressIntro, "Explains that saved goal and checklist drafts carry to the next session of this task and that breaks, leaving and recovery never depend on progress.");
        panel.Children.Add(progressIntro);
        TextBox Field(string label, string value)
        {
            var input = new TextBox { Text = value, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap), Padding = new Thickness(8, 6, 8, 6) };
            System.Windows.Automation.AutomationProperties.SetName(input, label);
            System.Windows.Automation.AutomationProperties.SetHelpText(input, "Draft-only " + label.ToLowerInvariant() + ". Changes stay in this dialog until Save checkpoint; Cancel discards them. Recorded progress never gates leaving, breaks or recovery.");
            panel.Children.Add(new Label { Content = label, Target = input, Padding = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap) });
            panel.Children.Add(input);
            return input;
        }

        var unit = Field("Units (e.g. pages, lessons)", current.Unit);
        var target = Field("Target (0 = no numerical goal)", current.Target.ToString());
        var completed = Field("Completed", current.Completed.ToString());
        var minimum = Field("Minimum viable progress (optional, smaller stopping point)", current.MinimumTarget?.ToString() ?? "");
        minimum.ToolTip = "Optional personally selected smaller stopping point. Leave blank or enter 0 for none. Never required to leave.";
        unit.ToolTip = "Optional unit label shown with recorded progress and goal summaries. Draft-only until Save checkpoint.";
        target.ToolTip = "Whole-number target for this task; 0 means no numerical goal. Draft-only until Save checkpoint and never gates leaving.";
        completed.ToolTip = "Self-reported whole-number completed count. Draft-only until Save checkpoint; it never measures activity or gates breaks.";
        var countActions = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(countActions, "Completed count adjustment actions");
        System.Windows.Automation.AutomationProperties.SetHelpText(countActions, "Contains decrement, increment, reset and copy-goal controls for the self-reported draft completed count. Actions change only this draft until Save checkpoint.");
        var countActionStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(countActionStatus, "Completed count action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(countActionStatus, "Reports draft completed-count adjustments. Save checkpoint is still required to keep a change.");
        countActionStatus.ToolTip = "Feedback for draft count adjustments only; saved checkpoint values stay unchanged until Save checkpoint.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(countActionStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var decrement = new Button { Content = "−1 completed", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        WorkspaceIcons.SetGlyph(decrement, "Minus");
        var increment = new Button { Content = "+1 completed", Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(increment, "Add");
        void Adjust(int change)
        {
            if (int.TryParse(completed.Text, out int value) && value is >= 0 and <= int.MaxValue)
            {
                completed.Text = FocusProgress.AdjustCount(value, change).ToString();
                countActionStatus.Text = $"Completed count set to {completed.Text} in the draft. Save checkpoint to keep this change.";
            }
            else countActionStatus.Text = "Enter a whole number from 0 to 2,147,483,647 before adjusting the completed count.";
        }
        decrement.Click += (_, _) => Adjust(-1);
        increment.Click += (_, _) => Adjust(1);
        countActions.Children.Add(decrement);
        countActions.Children.Add(increment);
        var resetCount = new Button { Content = "Reset count", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(8, 0, 0, 0) };
        WorkspaceIcons.SetGlyph(resetCount, "Undo");
        resetCount.Click += (_, _) =>
        {
            completed.Text = "0";
            countActionStatus.Text = "Completed count reset to 0 in the draft. Other draft values are unchanged; Save checkpoint to keep it.";
        };
        countActions.Children.Add(resetCount);
        panel.Children.Add(countActions);
        panel.Children.Add(countActionStatus);
        var resetGoal = WorkspacePicker.Action(countActions, "Restore saved goal", "Undo", () =>
        {
            unit.Text = current.Unit; target.Text = current.Target.ToString(); completed.Text = current.Completed.ToString(); minimum.Text = current.MinimumTarget?.ToString() ?? "";
            countActionStatus.Text = "Draft goal values restored from the saved goal. Save checkpoint to keep them, or Cancel to discard.";
        });
        System.Windows.Automation.AutomationProperties.SetName(decrement, "Decrease completed count by one");
        System.Windows.Automation.AutomationProperties.SetHelpText(decrement, "Lowers the draft completed count by one when it is a valid whole number. Recorded work stays self-reported and never gates leaving or breaks.");
        decrement.ToolTip = "Lower the draft completed count by one.";
        System.Windows.Automation.AutomationProperties.SetName(increment, "Increase completed count by one");
        System.Windows.Automation.AutomationProperties.SetHelpText(increment, "Raises the draft completed count by one when it is a valid whole number. No automatic activity tracking is implied.");
        increment.ToolTip = "Raise the draft completed count by one.";
        System.Windows.Automation.AutomationProperties.SetName(resetCount, "Reset completed count to zero");
        System.Windows.Automation.AutomationProperties.SetHelpText(resetCount, "Sets only the draft completed count to zero. Other draft goal values stay unchanged until Save checkpoint.");
        resetCount.ToolTip = "Set the draft completed count to zero.";
        System.Windows.Automation.AutomationProperties.SetName(resetGoal, "Restore saved goal values in draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(resetGoal, "Restores unit, target, completed count and minimum viable progress to saved values in the draft only. Save checkpoint applies or Cancel discards.");
        var bar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 8, Margin = new Thickness(0, 4, 0, 4) };
        WorkspaceDashboard.Accent(bar);
        System.Windows.Automation.AutomationProperties.SetName(bar, "Draft recorded progress");
        System.Windows.Automation.AutomationProperties.SetHelpText(bar, "Self-reported draft progress toward the optional target. It does not measure activity and never blocks breaks, leaving or recovery.");
        var barLabel = new TextBlock { Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(barLabel, "Draft progress summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(barLabel, "Read-only summary of the current draft target, completed count and optional minimum viable progress.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(barLabel, System.Windows.Automation.AutomationLiveSetting.Polite);
        barLabel.ToolTip = "Read-only progress summary for the current draft goal and optional smaller stopping point.";
        var workloadPanel = new StackPanel { Margin = new Thickness(0, 4, 0, 12) };
        var workloadHeading = new TextBlock { Text = "Adjust workload (optional)", FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(workloadHeading, "Optional workload adjustment heading");
        System.Windows.Automation.AutomationProperties.SetHelpText(workloadHeading, "Introduces optional draft-only workload correction controls. Recorded work stays unchanged and leaving is never blocked.");
        workloadHeading.ToolTip = "Optional correction section for lowering a full target; saved values change only after Save checkpoint.";
        workloadPanel.Children.Add(workloadHeading);
        var workloadGuidance = new TextBlock { Text = "Lower the full target if it no longer fits. Recorded work stays unchanged. This is a correction, not achievement, and leaving is never blocked.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(workloadGuidance, "Workload adjustment rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(workloadGuidance, "Lowering a target is a draft correction only; recorded progress, breaks, leaving and recovery stay independent from the target.");
        workloadPanel.Children.Add(workloadGuidance);
        var revisedTarget = new TextBox { Margin = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap), Padding = new Thickness(8, 6, 8, 6) };
        workloadPanel.Children.Add(new Label { Content = "Revised full target (smaller than saved target)", Target = revisedTarget });
        workloadPanel.Children.Add(revisedTarget);
        var workloadPreview = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(workloadPreview, System.Windows.Automation.AutomationLiveSetting.Polite);
        workloadPanel.Children.Add(workloadPreview);
        var applyWorkload = new Button { Content = "Apply revised target to draft", Padding = WorkspaceDialog.ButtonPadding, HorizontalAlignment = HorizontalAlignment.Left };
        var copyWorkload = new Button { Content = "Copy workload preview", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(8, 0, 0, 0) };
        WorkspaceIcons.SetGlyph(copyWorkload, "Copy");
        var workloadCopyStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(workloadCopyStatus, "Workload preview copy feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(workloadCopyStatus, "Confirms whether the workload preview was copied and that clipboard copying changes no draft or saved target.");
        workloadCopyStatus.ToolTip = "Copy feedback for the workload preview only; no draft or saved target changes.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(workloadCopyStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetName(revisedTarget, "Revised full target for workload adjustment");
        System.Windows.Automation.AutomationProperties.SetHelpText(revisedTarget, "Enter a smaller whole-number full target to preview the draft correction. Recorded work stays unchanged, and leaving or breaks are never blocked.");
        revisedTarget.ToolTip = "Enter a smaller target to preview; nothing changes until you choose Apply revised target to draft and Save checkpoint.";
        System.Windows.Automation.AutomationProperties.SetName(workloadPreview, "Workload adjustment preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(workloadPreview, "Explains how the entered revised target would change the draft goal without changing recorded work or achievement.");
        workloadPreview.ToolTip = "Preview of the revised target correction; recorded work stays unchanged and leaving is never blocked.";
        System.Windows.Automation.AutomationProperties.SetName(applyWorkload, "Apply revised target to draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(applyWorkload, "Applies the previewed smaller target to the draft goal only. Save checkpoint retains it; Cancel discards it.");
        System.Windows.Automation.AutomationProperties.SetName(copyWorkload, "Copy workload adjustment preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyWorkload, "Copies the current workload preview text and draft target values for review. It changes no draft or saved value.");
        copyWorkload.ToolTip = "Copy the current workload preview for notes or review.";
        var workloadButtons = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(workloadButtons, "Workload adjustment actions");
        System.Windows.Automation.AutomationProperties.SetHelpText(workloadButtons, "Contains Apply revised target to draft and Copy workload preview. Both affect the draft preview only and Save checkpoint is still required.");
        workloadButtons.Children.Add(applyWorkload);
        workloadButtons.Children.Add(copyWorkload);
        workloadPanel.Children.Add(workloadButtons);
        workloadPanel.Children.Add(workloadCopyStatus);
        void UpdateWorkloadPreview()
        {
            string text = revisedTarget.Text.Trim();
            WorkspacePicker.SetActionState(copyWorkload, text.Length > 0,
                "Copy the current workload adjustment preview and draft target values without changing the draft.",
                "Enter a smaller target to preview before copying.");
            if (text.Length == 0)
            {
                workloadPreview.Text = "Enter a smaller target to preview the change. Recorded work stays unchanged.";
                WorkspacePicker.SetActionState(applyWorkload, false, "Put the revised target into this draft for review.", "Enter a smaller whole-number target first.");
                return;
            }
            if (!int.TryParse(text, out int candidate))
            {
                workloadPreview.Text = "Enter a whole number from 0 to 2,147,483,647 for the revised target.";
                WorkspacePicker.SetActionState(applyWorkload, false, "Put the revised target into this draft for review.", "Enter a whole number from 0 to 2,147,483,647 first.");
                return;
            }
            if (SessionPlanning.TryAdjustWorkload(current, candidate, out _, out WorkloadAdjustment change, out string workloadError))
            {
                workloadPreview.Text = change.Summary(unit.Text);
                WorkspacePicker.SetActionState(applyWorkload, true, "Put the revised target into this draft for review. Save checkpoint to keep it.", "");
            }
            else
            {
                workloadPreview.Text = workloadError;
                WorkspacePicker.SetActionState(applyWorkload, false, "Put the revised target into this draft for review.", workloadError);
            }
        }
        applyWorkload.Click += (_, _) =>
        {
            if (!int.TryParse(revisedTarget.Text.Trim(), out int candidate) ||
                !SessionPlanning.TryAdjustWorkload(current, candidate, out _, out WorkloadAdjustment change, out _))
                return;
            target.Text = candidate.ToString();
            revisedTarget.Text = "";
            UpdateGoalDisplay();
            workloadPreview.Text = change.Summary(unit.Text) + " Draft target updated; Save checkpoint to keep the revision.";
        };
        copyWorkload.Click += (_, _) =>
        {
            string label = string.IsNullOrWhiteSpace(unit.Text) ? "Recorded progress" : unit.Text.Trim();
            string summary = "Workload adjustment preview: " + workloadPreview.Text + Environment.NewLine +
                $"Draft target: {target.Text.Trim()} {label} · recorded work stays unchanged and leaving is never blocked.";
            WorkspacePicker.CopyText(summary, message => workloadCopyStatus.Text = message, "workload preview");
        };
        string MinimumDraftLine()
        {
            if (string.IsNullOrWhiteSpace(minimum.Text))
                return "Minimum viable progress: not set (optional).";
            if (!int.TryParse(target.Text, out int goalText) || goalText is < 0 or > int.MaxValue)
                return "Minimum viable progress: enter a valid full target first.";
            return SessionPlanning.TryReadMinimumTarget(minimum.Text, goalText, out int? stop, out string minimumError)
                ? stop is int value ? $"Minimum viable progress: {value} {SessionPlanning.UnitLabel(unit.Text)} (smaller stopping point; never required to leave)." : "Minimum viable progress: not set (optional)."
                : "Minimum viable progress: " + minimumError;
        }
        void UpdateGoalDisplay()
        {
            bool valid = int.TryParse(completed.Text, out int count) && count is >= 0 and <= int.MaxValue;
            bool validTarget = int.TryParse(target.Text, out int goal) && goal is >= 0 and <= int.MaxValue;
            WorkspacePicker.SetActionState(decrement, valid && count > 0, "Decrease completed count by one.",
                !valid ? "Enter a whole number from 0 to 2,147,483,647 first." : "Completed count is already zero.");
            WorkspacePicker.SetActionState(increment, valid && count < int.MaxValue, "Increase completed count by one.",
                !valid ? "Enter a whole number from 0 to 2,147,483,647 first." : "Maximum whole number reached.");
            WorkspacePicker.SetActionState(resetCount, !valid || count > 0, "Reset completed count to zero in this draft.",
                !valid ? "Enter a whole number from 0 to 2,147,483,647 first." : "Completed count is already zero.");
            bool goalChanged = unit.Text != current.Unit || target.Text != current.Target.ToString() || completed.Text != current.Completed.ToString() ||
                minimum.Text != (current.MinimumTarget?.ToString() ?? "");
            WorkspacePicker.SetActionState(resetGoal, goalChanged, "Restore saved unit, target, completed and minimum values.",
                "Draft already matches the saved goal values.");
            if (!valid || !validTarget)
            {
                bar.Value = 0;
                barLabel.Text = "Target and completed must be whole numbers from 0 to 2,147,483,647.";
            }
            else if (goal > 0)
            {
                bar.Value = Math.Clamp(100.0 * count / goal, 0, 100);
                barLabel.Text = $"{count}/{goal} {unit.Text.Trim()} · {bar.Value:0}% · " +
                    (count >= goal ? "Goal reached" : $"{goal - count} remaining");
                string minimumLine = MinimumDraftLine();
                if (!minimumLine.StartsWith("Minimum viable progress: not set", StringComparison.Ordinal))
                    barLabel.Text += " · " + minimumLine;
            }
            else
            {
                bar.Value = 0;
                barLabel.Text = "No measurable goal set. " + MinimumDraftLine();
            }
            UpdateWorkloadPreview();
        }
        target.TextChanged += (_, _) => UpdateGoalDisplay();
        completed.TextChanged += (_, _) => UpdateGoalDisplay();
        unit.TextChanged += (_, _) => UpdateGoalDisplay();
        minimum.TextChanged += (_, _) => UpdateGoalDisplay();
        revisedTarget.TextChanged += (_, _) => UpdateWorkloadPreview();
        panel.Children.Add(bar);
        panel.Children.Add(barLabel);
        panel.Children.Add(new Expander { Header = "Adjust workload", Content = workloadPanel });
        UpdateGoalDisplay();
        var next = Field("Next action / if distracted, I will…", current.NextAction);
        next.AcceptsReturn = true;
        next.TextWrapping = TextWrapping.Wrap;
        next.MinHeight = 64;
        next.MaxHeight = 200;
        next.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        next.UndoLimit = -1;
        panel.Children.Add(MarkdownField.DraftPreview(next));
        next.ToolTip = "Draft next action or distraction plan. Saved with this task checkpoint; leaving and breaks never depend on it.";
        var goalCopyStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(goalCopyStatus, "Goal summary copy feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(goalCopyStatus, "Reports whether the draft goal summary was copied or why copying was unavailable. Copying changes no draft or saved value.");
        goalCopyStatus.ToolTip = "Copy feedback for the draft goal summary; nothing is saved or changed.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(goalCopyStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var copyGoal = new Button { Content = "Copy goal summary", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(8, 0, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(copyGoal, "Copy draft goal summary");
        WorkspaceIcons.SetGlyph(copyGoal, "Copy");
        countActions.Children.Add(copyGoal);
        void UpdateCopyGoalState()
        {
            bool completedValid = int.TryParse(completed.Text, out int completedNow) && completedNow is >= 0 and <= int.MaxValue;
            bool targetValid = int.TryParse(target.Text, out int targetNow) && targetNow is >= 0 and <= int.MaxValue;
            bool validNumbers = completedValid && targetValid;
            bool validMinimum = validNumbers && SessionPlanning.TryReadMinimumTarget(minimum.Text, targetNow, out int? minimumNow, out _);
            WorkspacePicker.SetActionState(copyGoal, validNumbers && validMinimum, "Copy the current draft unit, progress, target, minimum and next action.",
                !validNumbers ? "Enter whole numbers from 0 to 2,147,483,647 before copying the goal summary." :
                "Fix the minimum viable progress entry before copying the goal summary.");
        }
        copyGoal.Click += (_, _) =>
        {
            if (!int.TryParse(completed.Text, out int completedNow) || completedNow is < 0 or > int.MaxValue)
            {
                goalCopyStatus.Text = "Enter whole numbers from 0 to 2,147,483,647 before copying the goal summary.";
                return;
            }
            if (!int.TryParse(target.Text, out int targetNow) || targetNow is < 0 or > int.MaxValue)
            {
                goalCopyStatus.Text = "Enter whole numbers from 0 to 2,147,483,647 before copying the goal summary.";
                return;
            }
            if (!SessionPlanning.TryReadMinimumTarget(minimum.Text, targetNow, out int? minimumNow, out string minimumError))
            {
                goalCopyStatus.Text = !string.IsNullOrWhiteSpace(minimumError) ? minimumError :
                    "Fix the minimum viable progress entry before copying the goal summary.";
                return;
            }
            string label = string.IsNullOrWhiteSpace(unit.Text) ? "Recorded progress" : unit.Text.Trim();
            string summary = targetNow > 0
                ? $"{label}: {completedNow:N0}/{targetNow:N0} ({Math.Clamp(100.0 * completedNow / targetNow, 0, 100):0}%) · {Math.Max(0, targetNow - completedNow):N0} remaining"
                : $"{label}: {completedNow:N0} recorded · no numerical target";
            if (minimumNow is int stop)
                summary += $" · minimum stopping point {stop:N0} ({SessionPlanning.UnitLabel(label)}; smaller stopping point, not required)";
            if (!string.IsNullOrWhiteSpace(next.Text))
                summary += Environment.NewLine + "Next action: " + next.Text.Trim();
            WorkspacePicker.CopyText(summary, message => goalCopyStatus.Text = message, "goal summary");
        };
        minimum.TextChanged += (_, _) => UpdateCopyGoalState();
        target.TextChanged += (_, _) => UpdateCopyGoalState();
        completed.TextChanged += (_, _) => UpdateCopyGoalState();
        UpdateCopyGoalState();
        panel.Children.Add(goalCopyStatus);
        var intervals = new[] { 0, 15, 25, 45, 60 };
        var reminders = new ComboBox { ItemsSource = intervals.Select(value => value == 0 ? "Off" : value + " minutes").ToArray(), SelectedIndex = Array.IndexOf(intervals, current.CheckInMinutes), Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(reminders, "Gentle check-in reminder interval");
        System.Windows.Automation.AutomationProperties.SetHelpText(reminders, "Choose Off or a working-time interval for a voluntary nonmodal check-in reminder. Reminders never force attention, change tools or block breaks and leaving.");
        reminders.ToolTip = "Choose a gentle reminder interval. Off disables it; Save checkpoint applies the draft choice.";
        panel.Children.Add(new Label { Content = "Gentle check-in reminder", Target = reminders });
        panel.Children.Add(reminders);
        tabs.Items.Add(WorkspaceDialog.Page("Progress", "Tasks", panel));
        var checklist = new StackPanel();
        checklist.Children.Add(WorkspaceDialog.Heading("Checklist steps", "Check"));
        var checklistGuide = new TextBlock { Text = "Steps, order and ticks are retained for this task when you save the checkpoint. Drag a grip above or below another step, or use the arrows.", TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(checklistGuide, "Checklist draft editing guidance");
        System.Windows.Automation.AutomationProperties.SetHelpText(checklistGuide, "Explains that draft steps, order and ticks change only after Save checkpoint and can be reordered by drag grip or arrow buttons.");
        checklist.Children.Add(checklistGuide);
        var draftSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(draftSummary, "Draft checklist summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(draftSummary, "Reports draft step totals and checked and unchecked counts. The checklist stays self-reported and never gates leaving or breaks.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(draftSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        draftSummary.ToolTip = "Draft checklist totals and checked counts. Changes remain draft-only until Save checkpoint.";
        checklist.Children.Add(draftSummary);
        var steps = new StackPanel { Margin = new Thickness(0, 8, 0, 8) };
        var orderingButtons = new Dictionary<DockPanel, (Button Up, Button Down)>();
        Button? removeChecked = null;
        Button? resetTicks = null;
        Button? copyChecklist = null;
        void UpdateOrdering()
        {
            int count = steps.Children.Count;
            for (int index = 0; index < count; index++)
            {
                if (steps.Children[index] is not DockPanel row || !orderingButtons.TryGetValue(row, out var buttons))
                    continue;
                string label = row.Children.OfType<CheckBox>().SingleOrDefault()?.Content is TextBlock text ? MarkdownField.GetSource(text) : "step";
                WorkspacePicker.SetActionState(buttons.Up, index > 0,
                    $"Move '{label}' up in the draft (position {index + 1} of {count}).",
                    index == 0 ? "Already the first draft step." : "");
                WorkspacePicker.SetActionState(buttons.Down, index < count - 1,
                    $"Move '{label}' down in the draft (position {index + 1} of {count}).",
                    index == count - 1 ? "Already the last draft step." : "");
            }
        }
        void AddStep(FocusStep step)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            var up = new Button { Content = "↑", Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(8, 0, 0, 0), ToolTip = "Move step up" };
            var down = new Button { Content = "↓", Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(4, 0, 0, 0), ToolTip = "Move step down" };
            var remove = new Button { Content = "Remove", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(8, 0, 0, 0) };
            WorkspaceIcons.SetGlyph(remove, "Close");
            var check = new CheckBox { Content = MarkdownField.Label(step.Text), IsChecked = step.Completed, VerticalAlignment = VerticalAlignment.Center };
            check.Checked += (_, _) => UpdateDraftSummary();
            check.Unchecked += (_, _) => UpdateDraftSummary();
            System.Windows.Automation.AutomationProperties.SetName(up, "Move up: " + step.Text);
            System.Windows.Automation.AutomationProperties.SetHelpText(up, "Moves this draft step up one position without changing its checked state. Disabled when it is already first.");
            System.Windows.Automation.AutomationProperties.SetName(down, "Move down: " + step.Text);
            System.Windows.Automation.AutomationProperties.SetHelpText(down, "Moves this draft step down one position without changing its checked state. Disabled when it is already last.");
            System.Windows.Automation.AutomationProperties.SetName(remove, "Remove: " + step.Text);
            System.Windows.Automation.AutomationProperties.SetName(check, "Check draft step: " + step.Text);
            System.Windows.Automation.AutomationProperties.SetHelpText(check, "Self-reported completion tick for this draft step. Ticks never gate leaving, breaks or recovery.");
            check.ToolTip = "Self-reported draft tick; changes stay local to the checklist draft until Save checkpoint.";
            System.Windows.Automation.AutomationProperties.SetHelpText(remove, "Remove this step from the checklist draft. Other steps keep their order and ticks.");
            remove.ToolTip = "Remove this row from the checklist draft; Cancel or closing the dialog keeps the saved checklist unchanged.";
            void Move(int direction)
            {
                int index = steps.Children.IndexOf(row);
                if (!FocusCompanion.TryStepDestination(index, direction, steps.Children.Count, out int destination))
                    return;
                // Move the existing row so its checked state is retained, even for identical step labels.
                steps.Children.RemoveAt(index);
                steps.Children.Insert(destination, row);
                UpdateOrdering();
                UpdateDraftSummary($"Moved '{step.Text}' {(direction < 0 ? "up" : "down")} to position {destination + 1} of {steps.Children.Count}.");
                Button moved = direction < 0 ? up : down;
                if (moved.IsEnabled)
                    moved.Focus();
                else
                    check.Focus();
            }
            up.Click += (_, _) => Move(-1);
            down.Click += (_, _) => Move(1);
            remove.Click += (_, _) =>
            {
                steps.Children.Remove(row);
                orderingButtons.Remove(row);
                UpdateOrdering();
                UpdateDraftSummary();
            };
            actions.Children.Add(up);
            actions.Children.Add(down);
            actions.Children.Add(remove);
            DockPanel.SetDock(actions, Dock.Right);
            row.Children.Add(actions);
            row.Children.Add(check);
            orderingButtons.Add(row, (up, down));
            steps.Children.Add(row);
            EditorRowDrag.Attach(steps, row, "Drag to reorder: " + step.Text, UpdateOrdering);
        }
        FocusStep[] ReadSteps() => steps.Children.OfType<DockPanel>().Select(row => row.Children.OfType<CheckBox>().Single())
            .Select(check => new FocusStep(MarkdownField.GetSource((TextBlock)check.Content), check.IsChecked == true)).ToArray();
        void UpdateDraftSummary(string? action = null)
        {
            FocusStep[] draft = ReadSteps();
            int checkedCount = draft.Count(step => step.Completed);
            draftSummary.Text = (draft.Length == 0
                ? "Draft checklist is empty. Add steps or apply a template preview."
                : $"{draft.Length:N0} step(s) in draft · {checkedCount:N0} checked · {draft.Length - checkedCount:N0} unchecked. Save checkpoint to retain changes.") +
                (string.IsNullOrEmpty(action) ? "" : " " + action);
            if (removeChecked is not null) removeChecked.IsEnabled = checkedCount > 0;
            if (resetTicks is not null)
                WorkspacePicker.SetActionState(resetTicks, checkedCount > 0, "Clear every completion mark in this draft while keeping all step rows.",
                    "No draft steps are checked.");
            if (copyChecklist is not null)
                WorkspacePicker.SetActionState(copyChecklist, draft.Length > 0, "Copy the draft checklist steps, completion marks and counts for review.",
                    "No checklist steps to copy.");
        }
        foreach (var step in companion.Steps)
            AddStep(step);
        UpdateOrdering();
        UpdateDraftSummary();
        var entry = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 56, MaxHeight = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, UndoLimit = -1,
            ToolTip = "Enter one step per line. Ctrl+Enter adds all steps; Enter starts a new line." };
        System.Windows.Automation.AutomationProperties.SetName(entry, "New checklist steps");
        System.Windows.Automation.AutomationProperties.SetHelpText(entry, "Type one or more steps, one per line. Press Ctrl+Enter to add them to the draft. Save checkpoint stores the draft; Cancel discards it.");
        var entryStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(entryStatus, "Checklist step entry feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(entryStatus, "Reports how many draft checklist steps were added or why the entry was rejected without saving.");
        entryStatus.ToolTip = "Checklist entry feedback only; added steps stay in this draft until Save checkpoint.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(entryStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        checklist.Children.Add(new Label { Content = "Add steps (one per line)", Target = entry });
        checklist.Children.Add(entry);
        var add = new Button { Content = "Add steps", Margin = new Thickness(0, 4, 0, 8) };
        WorkspaceIcons.SetGlyph(add, "Add");
        System.Windows.Automation.AutomationProperties.SetName(add, "Add checklist steps to draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(add, "Adds each nonempty line as an unchecked step in the draft checklist. Existing steps and ticks stay unchanged until Save checkpoint.");
        add.ToolTip = "Add one step per line to the draft checklist (Ctrl+Enter).";
        add.Click += (_, _) =>
        {
            FocusStep[] added = FocusCompanion.ParseSteps(entry.Text);
            if (added.Length == 0) { entryStatus.Text = "Enter at least one nonempty step."; entry.Focus(); return; }
            foreach (var step in added)
                AddStep(step);
            UpdateOrdering();
            entry.Clear();
            UpdateDraftSummary();
            entryStatus.Text = $"Added {added.Length:N0} step(s) · {steps.Children.Count:N0} in draft.";
            entry.Focus();
        };
        entry.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
            {
                add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                args.Handled = true;
            }
        };
        checklist.Children.Add(add);
        checklist.Children.Add(entryStatus);
        checklist.Children.Add(WorkspaceDialog.Heading("Draft steps", "Check"));
        checklist.Children.Add(steps);
        var reset = new Button { Content = "Reset all ticks", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 0, 4) };
        WorkspaceIcons.SetGlyph(reset, "Undo");
        System.Windows.Automation.AutomationProperties.SetName(reset, "Reset all draft checklist ticks");
        System.Windows.Automation.AutomationProperties.SetHelpText(reset, "Clears ticks on every draft checklist step without deleting any step. Save checkpoint retains the draft; Cancel discards it.");
        reset.ToolTip = "Clear all draft ticks; steps stay in place.";
        resetTicks = reset;
        reset.Click += (_, _) =>
        {
            foreach (var row in steps.Children.OfType<DockPanel>())
                row.Children.OfType<CheckBox>().Single().IsChecked = false;
            UpdateDraftSummary();
        };
        checklist.Children.Add(reset);
        removeChecked = new Button { Content = "Remove checked steps", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 0, 4) };
        WorkspaceIcons.SetGlyph(removeChecked, "Delete");
        System.Windows.Automation.AutomationProperties.SetName(removeChecked, "Remove checked checklist steps from draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(removeChecked, "Removes only the checked step rows from this draft after confirmation. Unchecked rows stay in order.");
        removeChecked.ToolTip = "Remove checked draft rows after confirmation; unchecked rows stay in order.";
        removeChecked.Click += (_, _) =>
        {
            var checkedRows = steps.Children.OfType<DockPanel>().Where(row => row.Children.OfType<CheckBox>().Single().IsChecked == true).ToArray();
            if (checkedRows.Length == 0)
            {
                draftSummary.Text = "No checked steps to remove.";
                return;
            }
            if (!FocusDialog.Confirm(this, $"Remove {checkedRows.Length} checked step(s) from this draft? Unchecked steps remain in order, and Cancel keeps the draft unchanged.", "Remove checked steps"))
                return;
            foreach (var checkedRow in checkedRows)
            {
                steps.Children.Remove(checkedRow);
                orderingButtons.Remove(checkedRow);
            }
            UpdateOrdering();
            UpdateDraftSummary();
        };
        checklist.Children.Add(removeChecked);
        var checklistCopyStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(checklistCopyStatus, "Checklist copy feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(checklistCopyStatus, "Reports whether the draft checklist summary was copied to the clipboard without changing the checklist.");
        checklistCopyStatus.ToolTip = "Checklist copy feedback; copying never saves or changes draft steps or ticks.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(checklistCopyStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        copyChecklist = WorkspacePicker.Action(checklist, "Copy checklist summary", "Copy", () =>
        {
            FocusStep[] draft = ReadSteps();
            if (draft.Length == 0) { checklistCopyStatus.Text = "No checklist steps to copy."; return; }
            int checkedNow = draft.Count(step => step.Completed);
            string summary = $"Checklist draft: {draft.Length:N0} step(s), {checkedNow:N0} checked, {draft.Length - checkedNow:N0} unchecked. Save checkpoint to keep changes." +
                Environment.NewLine + string.Join(Environment.NewLine, draft.Select(step => (step.Completed ? "[x] " : "[ ] ") + step.Text));
            WorkspacePicker.CopyText(summary, message => checklistCopyStatus.Text = message + " The checklist draft is unchanged.", "draft checklist summary");
        });
        System.Windows.Automation.AutomationProperties.SetName(copyChecklist, "Copy draft checklist summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyChecklist, "Copies the draft checklist step text, completion marks and counts. It does not save or change the checklist or invoke a template.");
        copyChecklist.ToolTip = "Copy the current draft checklist steps, marks and counts.";
        checklist.Children.Add(checklistCopyStatus);
        UpdateDraftSummary();
        var checklistRules = new TextBlock { Text = "Reset clears the draft's ticks, not its steps. Remove checked steps deletes only checked rows from the draft. Save checkpoint to retain either change; Cancel discards it.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        System.Windows.Automation.AutomationProperties.SetName(checklistRules, "Draft checklist reset and removal rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(checklistRules, "Explains that reset clears ticks only, removal deletes checked draft rows only and Save checkpoint or Cancel controls whether these draft edits apply.");
        checklist.Children.Add(checklistRules);
        checklist.Children.Add(WorkspaceDialog.Heading("Reusable checklist template", "List"));
        var templateGuide = new TextBlock { Text = "Templates store step descriptions only. Preview a saved or built-in template, edit the incoming steps, then merge, append or explicitly replace the draft. Save checkpoint to accept the result.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(templateGuide, "Reusable checklist template rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(templateGuide, "Templates save step descriptions without completion marks. Preview, edit and explicitly merge, append or replace the draft; Save checkpoint accepts the draft.");
        checklist.Children.Add(templateGuide);
        var templateStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(templateStatus, "Checklist template action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(templateStatus, "Reports template preview application or reusable template save results. Applying a template changes only this draft until Save checkpoint.");
        templateStatus.ToolTip = "Template feedback; applying a template changes only this draft and saved templates are independent of task checklist ticks.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(templateStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var loadTemplate = new Button { Content = "Browse checklist templates…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 0, 4) };
        WorkspaceIcons.SetGlyph(loadTemplate, "Refresh");
        System.Windows.Automation.AutomationProperties.SetName(loadTemplate, "Browse and preview checklist templates");
        System.Windows.Automation.AutomationProperties.SetHelpText(loadTemplate, "Opens a read-only template preview where incoming steps can be edited before merging, appending or replacing this draft. The saved template is unchanged.");
        loadTemplate.ToolTip = "Browse saved or built-in templates and preview them before applying to the draft.";
        loadTemplate.Click += (_, _) =>
        {
            try
            {
                FocusStep[] currentDraft = ReadSteps();
                FocusStep[]? accepted = PreviewChecklistTemplate(task, store.LoadTemplate(task), currentDraft);
                if (accepted is null)
                    return;
                steps.Children.Clear();
                orderingButtons.Clear();
                foreach (FocusStep step in accepted)
                    AddStep(step);
                UpdateOrdering();
                UpdateDraftSummary();
                templateStatus.Text = $"Template applied to draft ({accepted.Length:N0} steps). Save checkpoint to retain it.";
            }
            catch (Exception exception) { templateStatus.Text = "Could not load template: " + exception.Message; }
        };
        checklist.Children.Add(loadTemplate);
        var template = new Button { Content = "Save reusable checklist for this task", Margin = new Thickness(0, 4, 0, 8) };
        WorkspaceIcons.SetGlyph(template, "Save");
        System.Windows.Automation.AutomationProperties.SetName(template, "Save reusable checklist template for this task");
        System.Windows.Automation.AutomationProperties.SetHelpText(template, "Asks for confirmation, then replaces the reusable template with current draft step descriptions only. Completion marks are not stored and the retained checklist is unchanged.");
        template.ToolTip = "Save the current draft steps as a reusable template after confirmation.";
        template.Click += (_, _) =>
        {
            if (!FocusDialog.Confirm(this, "Replace the reusable template with these step descriptions? This does not change the retained checklist. An empty list clears the template.", "Save checklist template"))
                return;
            try { store.SaveTemplate(task, ReadSteps()); templateStatus.Text = "Template saved; completion marks are not stored."; }
            catch (Exception exception) { templateStatus.Text = "Could not save template: " + exception.Message; }
        };
        checklist.Children.Add(template);
        checklist.Children.Add(templateStatus);
        tabs.Items.Add(WorkspaceDialog.Page("Checklist", "Check", checklist));

        var parking = new DockPanel();
        var parkingHeading = WorkspaceDialog.Heading("Parked thoughts", "Note", "Task-local Markdown, separate from your work notebook. Save checkpoint to accept changes.");
        DockPanel.SetDock(parkingHeading, Dock.Top);
        parking.Children.Add(parkingHeading);
        var editor = createEditor?.Invoke(companion.Parked, "Parked thoughts Markdown") ??
            new WorkspaceMarkdownEditor(companion.Parked, "Parked thoughts Markdown", WorkspacePreferences.Default, WorkspaceTypography.Default);
        var notes = editor.Source;
        var parkingFooter = new StackPanel();
        var parkingSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(parkingSummary, "Parking lot draft size summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(parkingSummary, "Reports words, lines and characters in the parking lot draft. It is informational only; parking has no automatic text limit and Save checkpoint keeps changes.");
        parkingSummary.ToolTip = "Draft parking lot size only; parking stays separate from the notebook and has no automatic limit.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(parkingSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        var noteStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(noteStatus, "Parking lot action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(noteStatus, "Reports parking lot draft clear or Markdown export results. Export writes only when a file is chosen; Save checkpoint keeps draft edits.");
        noteStatus.ToolTip = "Parking lot action feedback; exporting or clearing never changes progress, notebook or checkpoint until Save checkpoint.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(noteStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        parkingFooter.Children.Add(parkingSummary);
        parkingFooter.Children.Add(noteStatus);
        var parkingActions = WorkspaceDialog.Actions();
        parkingFooter.Children.Add(parkingActions);
        var clearNotes = WorkspacePicker.Action(parkingActions, "Clear draft…", "Delete", () =>
        {
            if (FocusDialog.Confirm(this, "Clear the parking lot draft? Save checkpoint to accept, or Cancel to retain existing notes.", "Clear parking lot"))
                notes.Clear();
        });
        System.Windows.Automation.AutomationProperties.SetHelpText(clearNotes, "Clears only the parking lot draft after confirmation. Save checkpoint retains the cleared draft; Cancel leaves saved notes intact.");
        clearNotes.ToolTip = "Clear only the parking lot draft after confirmation; saved notes remain until Save checkpoint.";
        var export = WorkspacePicker.Action(parkingActions, "Export Markdown…", "External", () =>
        {
            var file = new Microsoft.Win32.SaveFileDialog { Filter = "Markdown (*.md)|*.md|Text (*.txt)|*.txt", FileName = "Parked thoughts.md", OverwritePrompt = true };
            if (file.ShowDialog(this) != true) return;
            try { System.IO.File.WriteAllText(file.FileName, notes.Text); noteStatus.Text = "Draft exported."; }
            catch (Exception exception) { noteStatus.Text = exception.Message; }
        });
        System.Windows.Automation.AutomationProperties.SetHelpText(export, "Exports the current parking lot draft to an explicitly chosen Markdown or plain-text file. It changes no task progress, checkpoint or session state.");
        export.ToolTip = "Export the parking lot draft to an explicitly chosen file; no task progress or session state changes.";
        void UpdateParkingActions()
        {
            bool hasNotes = notes.Text.Length > 0;
            WorkspacePicker.SetActionState(clearNotes, hasNotes, "Clear the parking lot draft after confirmation.",
                "Parking lot is empty; nothing to clear.");
            WorkspacePicker.SetActionState(export, hasNotes, "Export the parking lot draft as Markdown or plain text.",
                "Parking lot is empty; nothing to export.");
            if (!hasNotes)
                parkingSummary.Text = "Parking lot draft is empty · no automatic text limit.";
            else
            {
                string normalized = notes.Text.Replace("\r\n", "\n").Replace('\r', '\n');
                int lines = normalized.Split('\n').Length;
                int words = notes.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
                parkingSummary.Text = $"{words:N0} word(s) · {lines:N0} line(s) · {notes.Text.Length:N0} character(s) in this draft. No automatic text limit; Save checkpoint to keep changes.";
            }
        }
        notes.TextChanged += (_, _) => UpdateParkingActions();
        UpdateParkingActions();
        DockPanel.SetDock(parkingFooter, Dock.Bottom);
        parking.Children.Add(parkingFooter);
        parking.Children.Add(editor);
        tabs.Items.Add(WorkspaceDialog.Page("Parking lot", "Note", parking, scrollBody: false));

        var options = new StackPanel();
        options.Children.Add(WorkspaceDialog.Heading("Break preferences", "Break"));
        options.Children.Add(new TextBlock { Text = "Breaks are suggestions. Start or resume one from the footer whenever you want, with no mandatory wait.", TextWrapping = TextWrapping.Wrap });
        int[] workIntervals = { 0, 25, 45, 60 };
        int[] breakIntervals = { 5, 10, 15 };
        var work = new ComboBox { ItemsSource = workIntervals.Select(value => value == 0 ? "Off" : value + " minutes").ToArray(), SelectedIndex = Array.IndexOf(workIntervals, companion.WorkMinutes) };
        var length = new ComboBox { ItemsSource = breakIntervals.Select(value => value + " minutes").ToArray(), SelectedIndex = Array.IndexOf(breakIntervals, companion.BreakMinutes) };
        System.Windows.Automation.AutomationProperties.SetName(work, "Break suggestion interval");
        System.Windows.Automation.AutomationProperties.SetHelpText(work, "Choose when a gentle break suggestion appears. Off disables suggestions; breaks remain voluntary and never gate leaving or recovery.");
        work.ToolTip = "Suggestions only. Breaks never gate leaving, recovery or breaks requested manually.";
        System.Windows.Automation.AutomationProperties.SetName(length, "Suggested break duration");
        System.Windows.Automation.AutomationProperties.SetHelpText(length, "Choose the duration shown with a break suggestion. Changing it does not start a break.");
        length.ToolTip = "Duration shown when a break suggestion appears; suggestions are voluntary.";
        options.Children.Add(new Label { Content = "Suggest a break after", Target = work });
        options.Children.Add(work);
        options.Children.Add(new Label { Content = "Suggested break duration", Target = length });
        options.Children.Add(length);
        var breakSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(breakSummary, "Break suggestion draft summary");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(breakSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetHelpText(breakSummary, "Describes the draft break suggestion interval and break duration. It does not start a break or gate leaving; Save checkpoint applies changes.");
        breakSummary.ToolTip = "Draft break suggestion schedule only; suggestions never start a break or block leaving.";
        var suggestionEnabled = new CheckBox
        {
            Content = new TextBlock { Text = "Show optional break activity suggestions with due break reminders", TextWrapping = TextWrapping.Wrap },
            IsChecked = suggestionOriginal.Enabled, Margin = new Thickness(0, 8, 0, 4)
        };
        System.Windows.Automation.AutomationProperties.SetName(suggestionEnabled, "Show optional break activity suggestions");
        System.Windows.Automation.AutomationProperties.SetHelpText(suggestionEnabled, "Adds optional water, movement, eye rest, breath or stretch ideas to due break reminders. It never starts a break, gates leaving or measures health.");
        suggestionEnabled.ToolTip = "Optional activity ideas only; Save checkpoint remembers this choice and suggestions never start breaks automatically.";
        var hiddenBoxes = new Dictionary<string, CheckBox>(StringComparer.Ordinal);
        var hiddenPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        foreach (var suggestion in BreakSuggestions.All)
        {
            var box = new CheckBox
            {
                Content = "Hide " + suggestion.Title, IsChecked = suggestionOriginal.HiddenIds.Contains(suggestion.Id),
                Margin = new Thickness(0, 0, 12, 4)
            };
            System.Windows.Automation.AutomationProperties.SetName(box, "Hide " + suggestion.Title + " break suggestion");
            System.Windows.Automation.AutomationProperties.SetHelpText(box, "Hide the optional '" + suggestion.Title + "' break idea in due reminders. " + suggestion.Detail + " This never starts a break or measures health.");
            box.ToolTip = suggestion.Detail;
            hiddenBoxes[suggestion.Id] = box;
            hiddenPanel.Children.Add(box);
        }
        var customSuggestion = new TextBox { Text = suggestionOriginal.CustomText, Margin = new Thickness(0, 0, 0, 4), ToolTip = "Optional custom activity idea shown on one line with due break reminders." };
        System.Windows.Automation.AutomationProperties.SetName(customSuggestion, "Custom break activity suggestion");
        System.Windows.Automation.AutomationProperties.SetHelpText(customSuggestion, "Optional text shown in addition to enabled built-in suggestions. Leave blank for none. Not medical advice.");
        var suggestionSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(suggestionSummary, "Break activity suggestion summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(suggestionSummary, "Summarizes optional break activity ideas enabled in this draft. Nothing starts a break automatically and ideas are not medical advice.");
        suggestionSummary.ToolTip = "Draft summary of optional break activity ideas; Save checkpoint retains changes.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(suggestionSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        BreakSuggestionPreferences DraftSuggestions() => new(
            suggestionEnabled.IsChecked == true,
            hiddenBoxes.Where(pair => pair.Value.IsChecked == true).Select(pair => pair.Key).OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            customSuggestion.Text);
        Button? restoreBreakButton = null;
        void UpdateBreakDraft()
        {
            breakSummary.Text = work.SelectedIndex <= 0 ? "No automatic break suggestion in this draft." : $"Draft: suggest a break after {workIntervals[work.SelectedIndex]} minutes of work, for {(length.SelectedIndex >= 0 ? breakIntervals[length.SelectedIndex] : 5)} minutes.";
            suggestionSummary.Text = BreakSuggestions.Summary(DraftSuggestions()) + (suggestionLoadError is null ? "" : " Saved file could not load: " + suggestionLoadError);
            if (restoreBreakButton is not null)
            {
                bool changed = work.SelectedIndex != Array.IndexOf(workIntervals, companion.WorkMinutes) ||
                    length.SelectedIndex != Array.IndexOf(breakIntervals, companion.BreakMinutes) ||
                    !FocusLocalStore.SameBreakSuggestions(DraftSuggestions(), suggestionOriginal);
                WorkspacePicker.SetActionState(restoreBreakButton, changed, "Restore the saved break suggestion preferences.",
                    "Break preferences already match the saved values.");
            }
        }
        work.SelectionChanged += (_, _) => UpdateBreakDraft();
        length.SelectionChanged += (_, _) => UpdateBreakDraft();
        suggestionEnabled.Checked += (_, _) => UpdateBreakDraft();
        suggestionEnabled.Unchecked += (_, _) => UpdateBreakDraft();
        foreach (var box in hiddenBoxes.Values) { box.Checked += (_, _) => UpdateBreakDraft(); box.Unchecked += (_, _) => UpdateBreakDraft(); }
        customSuggestion.TextChanged += (_, _) => UpdateBreakDraft();
        options.Children.Add(breakSummary);
        var restoreBreak = new WrapPanel();
        restoreBreakButton = WorkspacePicker.Action(restoreBreak, "Restore saved break preferences", "Undo", () =>
        {
            work.SelectedIndex = Array.IndexOf(workIntervals, companion.WorkMinutes);
            length.SelectedIndex = Array.IndexOf(breakIntervals, companion.BreakMinutes);
            suggestionEnabled.IsChecked = suggestionOriginal.Enabled;
            foreach (var pair in hiddenBoxes) pair.Value.IsChecked = suggestionOriginal.HiddenIds.Contains(pair.Key);
            customSuggestion.Text = suggestionOriginal.CustomText;
        });
        options.Children.Add(restoreBreak);
        options.Children.Add(suggestionEnabled);
        options.Children.Add(hiddenPanel);
        options.Children.Add(new Label { Content = "Custom suggestion (optional)", Target = customSuggestion });
        options.Children.Add(customSuggestion);
        options.Children.Add(suggestionSummary);
        UpdateBreakDraft();
        options.Children.Add(WorkspaceDialog.Heading("Local history & reusable defaults", "History"));
        var history = new CheckBox { Content = new TextBlock { Text = "Record this session locally (autosave)", TextWrapping = TextWrapping.Wrap }, IsChecked = companion.RecordHistory, Margin = new Thickness(0, 16, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(history, "Record this session locally");
        System.Windows.Automation.AutomationProperties.SetHelpText(history, "Save checkpoint applies this choice immediately. Local history stores timing and self-reported progress, not notes, URLs or keyboard activity. Task checkpoints remain separate.");
        history.ToolTip = "Save checkpoint applies this choice. Records update every 30 seconds and on progress changes; task checkpoints remain separate.";
        options.Children.Add(history);
        options.Children.Add(new TextBlock { Text = "Save checkpoint applies this choice immediately. Records are updated every 30 seconds and when progress changes. Disabling recording removes the current checkpoint. No display names, notes, URLs or keyboard activity are stored in session history. Task checkpoints are stored separately. Use History in the footer to review your records.", TextWrapping = TextWrapping.Wrap });
        var presetStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(presetStatus, "Saved defaults status");
        System.Windows.Automation.AutomationProperties.SetHelpText(presetStatus, "Reports whether reusable goal and reminder defaults were saved or removed for this task. These defaults exclude progress counts and history consent.");
        presetStatus.ToolTip = "Reusable defaults feedback only; saving or removing defaults never changes the current checklist or session progress.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(presetStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var defaultsPreview = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(defaultsPreview, "Reusable defaults preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(defaultsPreview, "Previews the draft unit, target, check-in interval and break defaults that the explicit save-defaults action would store for this task.");
        defaultsPreview.ToolTip = "Preview of reusable defaults only; saved progress counts and history consent are never included.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(defaultsPreview, System.Windows.Automation.AutomationLiveSetting.Polite);
        Button? savePresetButton = null;
        void UpdateDefaultsPreview()
        {
            string unitNow = string.IsNullOrWhiteSpace(unit.Text) ? "(no unit)" : unit.Text.Trim();
            bool validGoal = int.TryParse(target.Text, out int goalNow) && goalNow is >= 0 and <= int.MaxValue;
            string targetNow = validGoal ? goalNow == 0 ? "none" : goalNow.ToString("N0") + " " + unitNow : "invalid";
            string reminderNow = reminders.SelectedIndex > 0 && reminders.SelectedIndex < intervals.Length ? intervals[reminders.SelectedIndex] + " min" : "off";
            string workNow = work.SelectedIndex > 0 && work.SelectedIndex < workIntervals.Length ? workIntervals[work.SelectedIndex] + " min" : "off";
            string breakNow = length.SelectedIndex >= 0 && length.SelectedIndex < breakIntervals.Length ? breakIntervals[length.SelectedIndex] + " min" : "5 min";
            defaultsPreview.Text = $"Defaults to save: {unitNow} · target {targetNow} · check-in {reminderNow} · break after {workNow} for {breakNow}. Progress counts and history consent are not stored in task defaults.";
            if (savePresetButton is not null)
                WorkspacePicker.SetActionState(savePresetButton, validGoal,
                    "Save the draft unit, target, check-in and break defaults for this task. Progress counts and history consent are not stored.",
                    "Enter a valid target in Progress before saving defaults.");
        }
        unit.TextChanged += (_, _) => UpdateDefaultsPreview();
        target.TextChanged += (_, _) => UpdateDefaultsPreview();
        reminders.SelectionChanged += (_, _) => UpdateDefaultsPreview();
        work.SelectionChanged += (_, _) => UpdateDefaultsPreview();
        length.SelectionChanged += (_, _) => UpdateDefaultsPreview();
        history.Checked += (_, _) => UpdateDefaultsPreview();
        history.Unchecked += (_, _) => UpdateDefaultsPreview();
        UpdateDefaultsPreview();
        options.Children.Add(defaultsPreview);
        var savePreset = new Button { Content = "Save goal and reminder defaults for this task", Margin = new Thickness(0, 12, 0, 4) };
        WorkspaceIcons.SetGlyph(savePreset, "Save");
        System.Windows.Automation.AutomationProperties.SetName(savePreset, "Save goal and reminder defaults for this task");
        System.Windows.Automation.AutomationProperties.SetHelpText(savePreset, "Stores the draft unit, target, check-in and break defaults for this task. Progress counts and history consent are not stored and saving does not end the session.");
        savePreset.ToolTip = "Save reusable goal and reminder defaults for this task; progress counts and history consent stay excluded.";
        savePresetButton = savePreset;
        UpdateDefaultsPreview();
        savePreset.Click += (_, _) =>
        {
            if (!int.TryParse(target.Text, out int goal) || goal < 0)
            {
                presetStatus.Text = "Enter a valid target in Progress.";
                return;
            }
            var preset = new FocusPreset(unit.Text.Trim(), goal,
                reminders.SelectedIndex >= 0 ? intervals[reminders.SelectedIndex] : 0,
                work.SelectedIndex >= 0 ? workIntervals[work.SelectedIndex] : 0,
                length.SelectedIndex >= 0 ? breakIntervals[length.SelectedIndex] : 5);
            try { store.SavePreset(task, preset); presetStatus.Text = "Defaults saved. Progress counts and history consent are not reused."; }
            catch (Exception exception) { presetStatus.Text = "Could not save defaults: " + exception.Message; }
        };
        options.Children.Add(savePreset);
        var clearPreset = new Button { Content = "Remove saved task defaults", Margin = new Thickness(0, 0, 0, 4) };
        WorkspaceIcons.SetGlyph(clearPreset, "Close");
        System.Windows.Automation.AutomationProperties.SetName(clearPreset, "Remove saved reusable task defaults");
        System.Windows.Automation.AutomationProperties.SetHelpText(clearPreset, "Asks for confirmation before removing saved reusable defaults for this task. The current checkpoint and session are not changed.");
        clearPreset.ToolTip = "Remove saved reusable defaults for this task after confirmation without changing the current checkpoint.";
        clearPreset.Click += (_, _) =>
        {
            if (!FocusDialog.Confirm(this, "Remove saved reusable defaults for this task? Your current checkpoint will not change.", "Remove saved defaults")) return;
            try { store.DeletePreset(task); presetStatus.Text = "Defaults removed."; }
            catch (Exception exception) { presetStatus.Text = exception.Message; }
        };
        options.Children.Add(clearPreset);
        options.Children.Add(presetStatus);
        tabs.Items.Add(WorkspaceDialog.Page("Breaks & history", "Break", options));

        var handoffPanel = new StackPanel();
        handoffPanel.Children.Add(WorkspaceDialog.Heading("Resume note", "Note"));
        var handoffGuide = new TextBlock { Text = "Save an explicit note for the next time you start this task. This is separate from private parked thoughts.", TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(handoffGuide, "Resume note scope");
        System.Windows.Automation.AutomationProperties.SetHelpText(handoffGuide, "Explains that a resume note is saved explicitly for the next session of this task and stays separate from parked thoughts, the notebook and session history.");
        handoffPanel.Children.Add(handoffGuide);
        var handoffText = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 150, MaxHeight = 360, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, UndoLimit = -1, Margin = new Thickness(0, 8, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(handoffText, "Resume note draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(handoffText, "Edits a draft resume note for the next session of this task. Choose Save resume note locally to store it; leaving and breaks never depend on saving it.");
        var handoffStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(handoffStatus, "Resume note action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(handoffStatus, "Reports resume note copy, save or delete outcomes. Deleting a note never affects progress, checklist, notebook or exit.");
        handoffStatus.ToolTip = "Resume note action feedback; note operations stay separate from checkpoint progress and never gate leaving.";
        var handoffDraftState = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(handoffDraftState, "Resume note draft state");
        System.Windows.Automation.AutomationProperties.SetHelpText(handoffDraftState, "Reports whether the resume note draft differs from the loaded saved note. Draft changes are not stored automatically.");
        handoffDraftState.ToolTip = "Shows whether the resume note draft has unsaved changes; saving remains explicit and optional.";
        var handoffSavedSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(handoffSavedSummary, "Saved resume note summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(handoffSavedSummary, "Reports whether this task has a saved resume note and its size. The saved note is separate from the draft, parked thoughts and notebook, and never gates leaving.");
        handoffSavedSummary.ToolTip = "Read-only saved resume note summary; the saved note is task-local and separate from parked thoughts and notebook pages.";
        System.Windows.Automation.AutomationProperties.SetLiveSetting(handoffSavedSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(handoffDraftState, System.Windows.Automation.AutomationLiveSetting.Polite);
        try { handoffText.Text = store.LoadHandoff(task)?.Text ?? ""; }
        catch (Exception exception) { handoffStatus.Text = exception.Message; }
        handoffPanel.Children.Add(new Label { Content = "Resume note for next session", Target = handoffText });
        handoffPanel.Children.Add(handoffText);
        string originalHandoff = handoffText.Text;
        var handoffActions = new WrapPanel();
        Button restoreHandoff = WorkspacePicker.Action(handoffActions, "Restore loaded note", "Undo", () => { handoffText.Text = originalHandoff; handoffText.Focus(); });
        System.Windows.Automation.AutomationProperties.SetName(restoreHandoff, "Restore loaded resume note draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreHandoff, "Replaces only the resume note draft with the loaded saved note. The saved note stays unchanged until Save resume note locally is chosen.");
        restoreHandoff.ToolTip = "Restore the loaded resume note text in the draft only.";
        var copyHandoff = WorkspacePicker.Action(handoffActions, "Copy note draft", "Copy", () => WorkspacePicker.CopyText(handoffText.Text, message => handoffStatus.Text = message));
        System.Windows.Automation.AutomationProperties.SetName(copyHandoff, "Copy resume note draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyHandoff, "Copies the current resume note draft to the clipboard without saving it or changing the saved note.");
        copyHandoff.ToolTip = "Copy the resume note draft only; saving still requires the explicit local save action.";
        handoffPanel.Children.Add(handoffActions);
        var useNext = new Button { Content = "Use current next action", Margin = new Thickness(0, 0, 0, 4) };
        WorkspaceIcons.SetGlyph(useNext, "Copy");
        System.Windows.Automation.AutomationProperties.SetName(useNext, "Copy current next action into resume note draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(useNext, "Copies the current next action text into this draft resume note only. The saved note changes only when Save resume note locally is chosen.");
        useNext.ToolTip = "Copy the current next action into the resume note draft only.";
        useNext.Click += (_, _) => handoffText.Text = next.Text;
        handoffPanel.Children.Add(useNext);
        var saveHandoff = new Button { Content = "Save resume note locally", Margin = new Thickness(0, 0, 0, 4) };
        WorkspaceIcons.SetGlyph(saveHandoff, "Save");
        System.Windows.Automation.AutomationProperties.SetName(saveHandoff, "Save resume note locally for next session");
        System.Windows.Automation.AutomationProperties.SetHelpText(saveHandoff, "Stores the current resume note draft for this task only. Saving this note is optional and never gates leaving or breaks.");
        saveHandoff.ToolTip = "Save the resume note draft locally for this task's next session; optional and never required to leave.";
        var deleteHandoff = new Button { Content = "Delete saved resume note" };
        WorkspaceIcons.SetGlyph(deleteHandoff, "Close");
        System.Windows.Automation.AutomationProperties.SetName(deleteHandoff, "Delete saved resume note");
        System.Windows.Automation.AutomationProperties.SetHelpText(deleteHandoff, "Asks for confirmation before deleting the saved resume note and clearing this note draft. Other task data and progress stay unchanged.");
        deleteHandoff.ToolTip = "Delete the saved resume note and clear this draft after confirmation; other task data is unchanged.";
        saveHandoff.Click += (_, _) =>
        {
            try
            {
                store.SaveHandoff(task, handoffText.Text);
                originalHandoff = handoffText.Text;
                handoffStatus.Text = "Saved for the next session.";
                UpdateHandoffState();
            }
            catch (Exception exception) { handoffStatus.Text = exception.Message; }
        };
        handoffPanel.Children.Add(saveHandoff);
        deleteHandoff.Click += (_, _) =>
        {
            if (!FocusDialog.Confirm(this, "Delete the saved resume note? This also clears the current note draft.", "Delete resume note")) return;
            try { store.DeleteHandoff(task); originalHandoff = ""; handoffText.Clear(); handoffStatus.Text = "Resume note deleted."; UpdateHandoffState(); }
            catch (Exception exception) { handoffStatus.Text = exception.Message; }
        };
        handoffPanel.Children.Add(deleteHandoff);
        void UpdateHandoffState()
        {
            bool changed = !string.Equals(handoffText.Text, originalHandoff, StringComparison.Ordinal);
            handoffDraftState.Text = changed ? "Unsaved draft changes in the resume note. Save resume note locally to keep them for the next session." :
                "Resume note draft matches the loaded note.";
            if (originalHandoff.Length == 0)
                handoffSavedSummary.Text = "Saved resume note: none. Nothing is stored for the next session until Save resume note locally is chosen.";
            else
            {
                string normalized = originalHandoff.Replace("\r\n", "\n").Replace('\r', '\n');
                int savedLines = normalized.Split('\n').Length;
                handoffSavedSummary.Text = $"Saved resume note: {originalHandoff.Length:N0} character(s), {savedLines:N0} line(s). It is local to this task and never gates leaving.";
            }
            restoreHandoff.IsEnabled = changed;
            saveHandoff.IsEnabled = changed;
            deleteHandoff.IsEnabled = originalHandoff.Length > 0 || handoffText.Text.Length > 0;
        }
        handoffText.TextChanged += (_, _) => UpdateHandoffState();
        UpdateHandoffState();
        System.Windows.Automation.AutomationProperties.SetLiveSetting(handoffStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        handoffPanel.Children.Add(handoffSavedSummary);
        handoffPanel.Children.Add(handoffDraftState);
        handoffPanel.Children.Add(handoffStatus);
        tabs.Items.Add(WorkspaceDialog.Page("Resume note", "Note", handoffPanel));

        var intentionPanel = new StackPanel();
        intentionPanel.Children.Add(WorkspaceDialog.Heading("Intention & stopping point", "Focus"));
        var planGuide = new TextBlock { Text = "Both are optional. Your intention belongs to this session; your definition of done is retained with the task. Neither is required to leave.", TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(planGuide, "Intention and stopping point scope");
        System.Windows.Automation.AutomationProperties.SetHelpText(planGuide, "Explains that intention and definition of done are optional, have different retention scope and never block leaving, breaks or recovery.");
        intentionPanel.Children.Add(planGuide);
        var intention = new TextBox { Text = companion.Intention, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 100, MaxHeight = 240, UndoLimit = -1, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 4, 0, 12) };
        System.Windows.Automation.AutomationProperties.SetName(intention, "Intention for this session");
        System.Windows.Automation.AutomationProperties.SetHelpText(intention, "Optional reason for choosing this task now. The draft applies only after Save checkpoint and is never required to leave.");
        intention.ToolTip = "Optional session intention draft; applies only after Save checkpoint and never blocks leaving.";
        intentionPanel.Children.Add(new Label { Content = "Why am I choosing this task now?", Target = intention });
        intentionPanel.Children.Add(intention);
        intentionPanel.Children.Add(MarkdownField.DraftPreview(intention));
        var definition = new TextBox { Text = companion.DefinitionOfDone, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 120, MaxHeight = 280, UndoLimit = -1, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 4, 0, 12) };
        System.Windows.Automation.AutomationProperties.SetName(definition, "Satisfactory stopping point definition");
        System.Windows.Automation.AutomationProperties.SetHelpText(definition, "Optional personally defined stopping point retained with this task after Save checkpoint. It never determines whether the task is finished or gates leaving.");
        definition.ToolTip = "Optional task-retained stopping point draft; clearing and saving removes it and it never gates leaving.";
        intentionPanel.Children.Add(new Label { Content = "What would be a satisfactory stopping point?", Target = definition });
        intentionPanel.Children.Add(definition);
        intentionPanel.Children.Add(MarkdownField.DraftPreview(definition));
        var planExample = new TextBlock { Text = "Example: Finish the current draft and mark sources for review. Clear either field and save to remove it.", TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(planExample, "Intention and stopping point example");
        System.Windows.Automation.AutomationProperties.SetHelpText(planExample, "Offers a neutral example and explains that clearing either optional field and saving removes the saved value.");
        intentionPanel.Children.Add(planExample);
        var minimumSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(minimumSummary, "Minimum viable progress context");
        System.Windows.Automation.AutomationProperties.SetHelpText(minimumSummary, "Shows how the optional smaller stopping point relates to the full target for orientation only; it never gates leaving or breaks.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(minimumSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        intentionPanel.Children.Add(minimumSummary);
        var planCopyStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(planCopyStatus, "Intention and stopping point copy feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(planCopyStatus, "Confirms whether the intention and stopping point draft was copied. Copying changes no draft or saved value.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(planCopyStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var planActions = new WrapPanel();
        var restorePlan = WorkspacePicker.Action(planActions, "Restore saved intention and stopping point", "Undo", () => { intention.Text = companion.Intention; definition.Text = companion.DefinitionOfDone; });
        var copyPlan = WorkspacePicker.Action(planActions, "Copy plan draft", "Copy", () =>
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(intention.Text)) parts.Add("Intention: " + intention.Text.Trim());
            if (!string.IsNullOrWhiteSpace(definition.Text)) parts.Add("Stopping point: " + definition.Text.Trim());
            WorkspacePicker.CopyText(string.Join(Environment.NewLine + Environment.NewLine, parts), message => planCopyStatus.Text = message,
                "intention and stopping point draft");
        });
        void UpdatePlanActions()
        {
            bool changed = intention.Text != companion.Intention || definition.Text != companion.DefinitionOfDone;
            WorkspacePicker.SetActionState(restorePlan, changed, "Restore the saved intention and stopping point.",
                "Draft already matches the saved intention and stopping point.");
            bool hasPlan = !string.IsNullOrWhiteSpace(intention.Text) || !string.IsNullOrWhiteSpace(definition.Text);
            WorkspacePicker.SetActionState(copyPlan, hasPlan, "Copy the current intention and stopping point draft.",
                "Enter an intention or stopping point before copying.");
            minimumSummary.Text = MinimumDraftLine();
        }
        intention.TextChanged += (_, _) => UpdatePlanActions();
        definition.TextChanged += (_, _) => UpdatePlanActions();
        UpdatePlanActions();
        intentionPanel.Children.Add(planActions);
        intentionPanel.Children.Add(planCopyStatus);
        tabs.Items.Add(WorkspaceDialog.Page("Intention & done", "Focus", intentionPanel));
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(status, "Focus tools validation and save feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(status, "Reports validation or save errors and success without closing the dialog. Saved values stay intact on failure; Escape cancels the draft.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var save = new Button { Content = "Save checkpoint", IsDefault = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        WorkspaceIcons.SetGlyph(save, "Save");
        System.Windows.Automation.AutomationProperties.SetName(save, "Save focus tools and checkpoint draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(save, "Validates and saves the draft goal, checklist, intention, definition of done, reminders and options. Leaving, breaks and recovery never depend on saving.");
        save.ToolTip = "Validate and save the draft (Enter).";
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        System.Windows.Automation.AutomationProperties.SetName(cancel, "Cancel and discard focus tools draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(cancel, "Closes without saving any draft goal, checklist, intention, definition of done, reminder or options change. Saved values stay intact; Escape has the same effect.");
        cancel.ToolTip = "Discard the draft and close (Escape).";
        save.Click += (_, _) =>
        {
            int interval = reminders.SelectedIndex >= 0 ? intervals[reminders.SelectedIndex] : 0;
            if (!int.TryParse(target.Text, out int targetNow) || targetNow is < 0 or > int.MaxValue)
            {
                tabs.SelectedIndex = 0;
                status.Text = "Enter whole numbers between 0 and 2,147,483,647 for target and completed.";
                target.Focus();
                target.SelectAll();
                return;
            }
            if (!SessionPlanning.TryReadMinimumTarget(minimum.Text, targetNow, out int? minimumTarget, out string minimumError))
            {
                tabs.SelectedIndex = 0;
                status.Text = minimumError;
                minimum.Focus();
                minimum.SelectAll();
                return;
            }
            if (!FocusProgress.TryCreate(unit.Text, target.Text, completed.Text, next.Text, interval, minimumTarget, out FocusProgress result))
            {
                tabs.SelectedIndex = 0;
                status.Text = "Enter whole numbers between 0 and 2,147,483,647 for target and completed, and keep minimum viable progress smaller than the target.";
                if (!int.TryParse(target.Text, out int goal) || goal is < 0 or > int.MaxValue) { target.Focus(); target.SelectAll(); }
                else { completed.Focus(); completed.SelectAll(); }
                return;
            }
            if (!string.IsNullOrWhiteSpace(entry.Text))
            {
                tabs.SelectedIndex = 1;
                status.Text = "The checklist contains unadded text. Add the steps or clear the entry before saving the checkpoint.";
                entry.Focus();
                return;
            }
            var suggestionDraft = DraftSuggestions();
            if (!FocusLocalStore.SameBreakSuggestions(suggestionDraft, suggestionOriginal))
            {
                try { store.SaveBreakSuggestions(task, suggestionOriginal, suggestionDraft); }
                catch (Exception exception)
                {
                    tabs.SelectedIndex = 3;
                    status.Text = "Could not save break activity suggestions: " + exception.Message;
                    customSuggestion.Focus();
                    return;
                }
            }
            Result = result;
            CompanionResult = new FocusCompanion(ReadSteps(), notes.Text,
                work.SelectedIndex >= 0 ? workIntervals[work.SelectedIndex] : 0,
                length.SelectedIndex >= 0 ? breakIntervals[length.SelectedIndex] : 5, history.IsChecked == true)
            {
                Intention = intention.Text.Trim(),
                DefinitionOfDone = definition.Text.Trim(),
                Notebook = companion.Notebook,
                NotebookPages = companion.NotebookPages
            };
            DialogResult = true;
        };
        actions.Children.Add(save);
        actions.Children.Add(cancel);
        var footer = new StackPanel();
        footer.Children.Add(status);
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(tabs);
        System.Windows.Automation.AutomationProperties.SetHelpText(tabs, "Use Ctrl+1 through Ctrl+6 to switch sections. Tab headers also support arrow-key navigation.");
        tabs.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.Control)
                return;
            int index = args.Key switch
            {
                Key.D1 or Key.NumPad1 => 0,
                Key.D2 or Key.NumPad2 => 1,
                Key.D3 or Key.NumPad3 => 2,
                Key.D4 or Key.NumPad4 => 3,
                Key.D5 or Key.NumPad5 => 4,
                Key.D6 or Key.NumPad6 => 5,
                _ => -1
            };
            if (index < 0 || index >= tabs.Items.Count)
                return;
            tabs.SelectedIndex = index;
            tabs.Focus();
            args.Handled = true;
        };
        WorkspacePicker.EnableActionArrows(root);
        Content = root;
        tabs.SelectedIndex = (int)page;
        if (page == FocusToolsPage.ParkingLot) Loaded += (_, _) => notes.Focus();
    }

}
