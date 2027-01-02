using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a voluntary starting point without automatically opening any configured resource.</summary>
    private void ShowSessionLanding() => ShowTaskHomePage(0);

    /// <summary>Opens a task-home page without replacing the live session or rebuilding its controls.</summary>
    /// <param name="page">Index of the overview, planning, resources, notes or session page.</param>
    private void ShowTaskHomePage(int page)
    {
        if (activeTask is null)
            return;
        if (sessionLanding is not null)
        {
            ShowView(sessionLanding);
            if (ReferenceEquals(MainContentFrame.Content, sessionLanding))
                sessionLanding.SelectedIndex = Math.Clamp(page, 0, sessionLanding.Items.Count - 1);
            return;
        }
        var primary = new StackPanel();
        var secondary = new StackPanel();
        var planningPage = new StackPanel();
        var resourcesPage = new StackPanel();
        var notesPage = new StackPanel();
        var sessionPage = new StackPanel();
        var panel = WorkspaceDashboard.Section(primary, "Next action");
        var instructions = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        var instructionDetails = new Expander { Header = "Task instructions", Content = instructions };
        panel.Children.Add(instructionDetails);
        var actions = new WrapPanel();
        var resume = new Button { Content = "Resume last tool", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(resume, "Play");
        resume.Click += (_, _) => ResumeDashboardTool();
        WorkspaceDesign.SetPrimary(resume, true);
        actions.Children.Add(resume);
        var objective = new Button { Content = "Set next action…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(objective, "Edit");
        objective.Click += EditNextAction_Click;
        actions.Children.Add(objective);
        var plan = new Button { Content = "Focus tools…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(plan, "Tasks");
        plan.Click += (_, _) => OpenFocusTools(FocusToolsPage.Progress);
        var planningActions = new WrapPanel();
        planningActions.Children.Add(plan);
        var quickNotebook = new Button { Content = "Notebook…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(quickNotebook, "Note");
        quickNotebook.Click += ParkThought_Click;
        actions.Children.Add(quickNotebook);
        var taskThemeButton = new Button { Content = "Task theme…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(taskThemeButton, "Appearance");
        taskThemeButton.Click += (_, _) => ShowTaskPalette();
        var sessionActions = new WrapPanel();
        sessionActions.Children.Add(taskThemeButton);
        var timelineButton = new Button { Content = "Session timeline…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(timelineButton, "History");
        timelineButton.Click += (_, _) => ShowSessionTimeline();
        sessionActions.Children.Add(timelineButton);
        var desk = new Button { Content = "Open focus desk", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(desk, "Desk");
        desk.Click += FocusDesk_Click;
        actions.Children.Add(desk);
        panel.Children.Insert(1, actions);

        var nextLabel = new TextBlock { FontSize = 26, FontWeight = FontWeights.Normal, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 12) };
        nextLabel.SetResourceReference(TextBlock.ForegroundProperty, "WorkspaceTextBrush");
        panel.Children.Insert(1, nextLabel);
        var intentionCard = WorkspaceDashboard.Section(secondary, "Intention & stopping point");
        var intentionText = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        intentionCard.Children.Add(intentionText);
        var intentionEdit = new Button { Content = "Edit intention & done…", Padding = WorkspaceDialog.ButtonPadding, HorizontalAlignment = HorizontalAlignment.Left };
        WorkspaceIcons.SetGlyph(intentionEdit, "Edit");
        intentionEdit.Click += (_, _) => OpenFocusTools(FocusToolsPage.Intention);
        intentionCard.Children.Add(intentionEdit);
        var checkpoint = WorkspaceDashboard.Section(primary, "Recorded goal");
        var goalLabel = new TextBlock { FontSize = 22, TextWrapping = TextWrapping.Wrap };
        var goalBar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 10, Margin = new Thickness(0, 12, 0, 12) };
        WorkspaceDashboard.Accent(goalBar);
        System.Windows.Automation.AutomationProperties.SetName(goalBar, "Recorded numerical goal");
        checkpoint.Children.Add(goalLabel);
        checkpoint.Children.Add(goalBar);
        var milestoneLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        checkpoint.Children.Add(milestoneLabel);
        var counts = new WrapPanel();
        var minus = new Button { Content = "−1", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        var plus = new Button { Content = "+1", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        var five = new Button { Content = "+5", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        System.Windows.Automation.AutomationProperties.SetName(minus, "Subtract one recorded unit");
        System.Windows.Automation.AutomationProperties.SetName(plus, "Add one recorded unit");
        System.Windows.Automation.AutomationProperties.SetName(five, "Add five recorded units");
        minus.Click += (_, _) => AdjustQuickProgress(-1);
        plus.Click += (_, _) => AdjustQuickProgress(1);
        five.Click += (_, _) => AdjustQuickProgress(5);
        counts.Children.Add(minus);
        counts.Children.Add(plus);
        planningActions.Children.Add(five);
        var editGoal = new Button { Content = "Edit goal…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(editGoal, "Edit");
        editGoal.Click += (_, _) => OpenFocusTools(FocusToolsPage.Progress);
        planningActions.Children.Add(editGoal);
        var planSummary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        checkpoint.Children.Add(planSummary);
        var sessionPlanLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        checkpoint.Children.Add(sessionPlanLabel);
        var sessionPlanButton = new Button { Content = "Session plan…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(sessionPlanButton, "Note");
        sessionPlanButton.Click += (_, _) => ShowSessionPlanDetails();
        planningActions.Children.Add(sessionPlanButton);
        WorkspacePicker.Action(planningActions, "Deadline & objectives…", "Tasks", () => ShowStudyPlan(this));
        WorkspacePicker.Action(planningActions, "Agenda…", "Calendar", ShowLocalCalendar);
        checkpoint.Children.Add(counts);

        var checklistCard = WorkspaceDashboard.Section(primary, "Checklist");
        var checklistLabel = new TextBlock { FontSize = 18, TextWrapping = TextWrapping.Wrap };
        var checklistBar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 10, Margin = new Thickness(0, 12, 0, 12) };
        WorkspaceDashboard.Accent(checklistBar);
        System.Windows.Automation.AutomationProperties.SetName(checklistBar, "Recorded checklist progress");
        checklistCard.Children.Add(checklistLabel);
        checklistCard.Children.Add(checklistBar);
        var checklistActions = new WrapPanel();
        var complete = new Button { Content = "Complete next step", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(complete, "Check");
        complete.Click += QuickStep_Click;
        var undo = new Button { Content = "Undo", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(undo, "Undo");
        undo.Click += UndoStep_Click;
        var editChecklist = new Button { Content = "Edit checklist…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(editChecklist, "Edit");
        editChecklist.Click += (_, _) => OpenFocusTools(FocusToolsPage.Checklist);
        checklistActions.Children.Add(complete);
        checklistActions.Children.Add(undo);
        planningActions.Children.Add(editChecklist);
        checklistCard.Children.Add(checklistActions);

        var breakCard = WorkspaceDashboard.Section(secondary, "Breaks & check-ins");
        var breakLabel = new TextBlock { FontSize = 20, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        breakCard.Children.Add(breakLabel);
        var checkInLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        breakCard.Children.Add(checkInLabel);
        var support = new WrapPanel();
        var breakAction = new Button { Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(breakAction, "Break");
        breakAction.Click += Break_Click;
        var breakSettings = new Button { Content = "Break settings…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(breakSettings, "Settings");
        breakSettings.Click += (_, _) => OpenFocusTools(FocusToolsPage.BreaksAndHistory);
        var parking = new Button { Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(parking, "Note");
        parking.Click += (_, _) => OpenFocusTools(FocusToolsPage.ParkingLot);
        support.Children.Add(breakAction);
        sessionActions.Children.Add(breakSettings);
        breakCard.Children.Add(support);
        var notesCard = WorkspaceDashboard.Section(notesPage, "Notebook & notes", "Work notes and parked distractions remain independent.");
        var notesActions = new WrapPanel();
        notesCard.Children.Add(notesActions);
        var notebookTools = WorkspaceDashboard.More(notesCard, "Templates, snippets & export");
        var researchNotes = WorkspaceDashboard.More(notesCard, "Research & saved notes");
        var capture = new Button { Content = "Notebook…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(capture, "Note");
        capture.Click += ParkThought_Click;
        notesActions.Children.Add(capture);
        WorkspacePicker.Action(notesActions, "Find notebook pages…", "Search", ShowNotebookPageFinder);
        WorkspacePicker.Action(notebookTools, "New page from template…", "Add", ShowNotebookTemplates);
        WorkspacePicker.Action(notebookTools, "Text snippets…", "Note", () => ShowNotebookSnippets(secondNotebookTarget, formattedNotebookTarget));
        WorkspacePicker.Action(notebookTools, "Export formatted document…", "Save", ShowDocumentExport);
        WorkspacePicker.Action(researchNotes, "Research capture inbox…", "Note", ShowResearchInbox);
        WorkspacePicker.Action(researchNotes, "Concept relationship board…", "List", ShowConceptBoard);
        WorkspacePicker.Action(researchNotes, "Search all retained notes…", "Search", ShowRetainedNoteSearch);
        WorkspacePicker.Action(notesActions, "Add notebook note…", "Note", () => CaptureThought(false));
        WorkspacePicker.Action(notesActions, "Session scratchpad…", "Note", ShowScratchpad);
        var distraction = new Button { Content = "Park distraction…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(distraction, "Note");
        distraction.Click += ParkDistraction_Click;
        notesActions.Children.Add(distraction);
        notesActions.Children.Add(parking);
        var resumeNote = new Button { Content = "Resume note…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 8) };
        WorkspaceIcons.SetGlyph(resumeNote, "Note");
        resumeNote.Click += (_, _) => OpenFocusTools(FocusToolsPage.ResumeNote);
        notesActions.Children.Add(resumeNote);

        WorkspaceDashboard.Section(planningPage, "Plan and review progress").Children.Add(planningActions);
        var checkpointOptions = WorkspacePicker.ActionButton(planningActions, "Checkpoint options", "List");
        checkpointOptions.Click += (_, _) => OpenCheckpointOptions(checkpointOptions, instructions);
        WorkspaceDashboard.Section(sessionPage, "Session settings and history").Children.Add(sessionActions);
        WorkspacePicker.Action(sessionActions, "Workspace layouts…", "Appearance", ShowLayoutProfiles);
        WorkspacePicker.Action(sessionActions, "Sound & reminders…", "Volume", ShowReminderSpeech);
        WorkspacePicker.Action(sessionActions, "Local history…", "History", () => History_Click(this, new RoutedEventArgs()));
        var refreshSessionDetails = BuildDashboardSessionDetails(sessionPage, true);
        var refreshPlanning = BuildDashboardPlanning(planningPage);
        var taskActions = WorkspaceDashboard.More(secondary, "Other tasks & agenda");
        WorkspacePicker.Action(taskActions, "All tasks…", "Tasks", ShowAllTasksOverview);
        WorkspacePicker.Action(taskActions, "Agenda…", "Calendar", ShowLocalCalendar);
        refreshLanding = () =>
        {
            refreshSessionDetails();
            refreshPlanning();
            int index = companion.NextStepIndex;
            string step = index >= 0 ? companion.Steps[index].Text : "";
            string next = string.IsNullOrWhiteSpace(progress.NextAction) ? step : progress.NextAction;
            MarkdownField.SetSource(nextLabel, string.IsNullOrWhiteSpace(next) ? "What’s the next step?" : next);
            nextLabel.Visibility = objective.Visibility = workspacePreferences.ShowNextAction ? Visibility.Visible : Visibility.Collapsed;
            objective.Content = string.IsNullOrWhiteSpace(progress.NextAction) ? "Set next action…" : "Edit next action…";
            quickNotebook.Visibility = Visibility.Collapsed;
            UpdateDashboardResume(resume);
            MarkdownField.SetSource(intentionText, IntentionSummary());
            MarkdownField.SetSource(milestoneLabel, milestones.Summary(progress, companion));
            milestoneLabel.Visibility = milestoneLabel.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            distraction.Visibility = workspacePreferences.ShowQuickCapture ? Visibility.Visible : Visibility.Collapsed;
            bool hasGoal = progress.Target > 0;
            string minimumNote = progress.MinimumTarget is int minimum
                ? " · minimum stopping point " + minimum + (progress.IsMinimumReached ? " reached" : $" ({progress.MinimumRemaining} to go)")
                : "";
            MarkdownField.SetSource(goalLabel, hasGoal ? $"Goal: {progress.Completed}/{progress.Target} {progress.Unit} · " +
                (progress.IsComplete ? "Goal reached" : $"{progress.Remaining} remaining") + minimumNote : "Set a goal in Planning.");
            MarkdownField.SetSource(planSummary, PlanLabel);
            MarkdownField.SetSource(sessionPlanLabel, SessionPlanLine);
            sessionPlanLabel.Visibility = sessionPlan.HasContent ? Visibility.Visible : Visibility.Collapsed;
            goalBar.Visibility = hasGoal ? Visibility.Visible : Visibility.Collapsed;
            goalBar.Value = hasGoal ? Math.Clamp(100.0 * progress.Completed / progress.Target, 0, 100) : 0;
            minus.Visibility = plus.Visibility = five.Visibility = hasGoal ? Visibility.Visible : Visibility.Collapsed;
            minus.IsEnabled = progress.Completed > 0;
            plus.IsEnabled = five.IsEnabled = progress.Completed < int.MaxValue;
            bool hasSteps = companion.Steps.Length > 0;
            MarkdownField.SetSource(checklistLabel, !hasSteps ? "Add steps in Planning." : $"Checklist: {companion.CompletedSteps}/{companion.Steps.Length}" +
                (index < 0 ? " · All steps checked" : "\nNext unchecked: " + step));
            checklistBar.Visibility = hasSteps ? Visibility.Visible : Visibility.Collapsed;
            checklistBar.Value = hasSteps ? 100.0 * companion.CompletedSteps / companion.Steps.Length : 0;
            complete.Visibility = index >= 0 ? Visibility.Visible : Visibility.Collapsed;
            undo.Visibility = undoStepIndex >= 0 ? Visibility.Visible : Visibility.Collapsed;
            breakAction.Content = breaks.Started is not null ? "Resume work" : "Take a break";
            TimeSpan elapsed = session.Elapsed;
            breakLabel.Text = breaks.Started is TimeSpan start
                ? $"On break · {ClockText(elapsed - start)} elapsed" + (breaks.Ends is TimeSpan end && end > elapsed ? $" · {Math.Ceiling((end - elapsed).TotalMinutes)} min suggested remaining" : " · Resume whenever ready")
                : breaks.Due is TimeSpan due ? (due <= elapsed ? "Break suggested · take one whenever useful" : $"Next suggested break in {Math.Ceiling((due - elapsed).TotalMinutes)} min")
                : "";
            breakLabel.Visibility = breakLabel.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            parking.Content = string.IsNullOrWhiteSpace(companion.Parked) ? "Parking lot…" : "Review parked thoughts…";
            capture.Visibility = Visibility.Collapsed;
            checkInLabel.Text = nextCheckIn is TimeSpan deadline ? (breaks.Started is not null ? "Check-in paused during break" : deadline <= elapsed ? "Check-in due" : $"Next check-in in {Math.Ceiling((deadline - elapsed).TotalMinutes)} min") : "";
            checkInLabel.Visibility = nextCheckIn is null ? Visibility.Collapsed : Visibility.Visible;
            MarkdownField.SetSource(instructions, Personalize(activeTask?.Instructions ?? ""));
            instructionDetails.Visibility = string.IsNullOrWhiteSpace(instructions.Text) ? Visibility.Collapsed : Visibility.Visible;
        };
        refreshLanding();
        var resourceCard = WorkspaceDashboard.Section(resourcesPage, "Task resources", "Search your groups and retained resources. Opening a result uses its original tab.");
        var resourceSearch = new TextBox { Margin = new Thickness(0, 0, 0, 8), Padding = new Thickness(8, 6, 8, 6) };
        System.Windows.Automation.AutomationProperties.SetName(resourceSearch, "Search task resources");
        resourceCard.Children.Add(resourceSearch);
        var resourceFilter = new ComboBox { ItemsSource = new[] { "All resources", "Loaded", "Retained", "Not open", "Pinned", "Hidden", "Last used" },
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(resourceFilter, "Filter task resources by state");
        resourceCard.Children.Add(resourceFilter);
        var visibilityFilter = new ComboBox { ItemsSource = new[] { "All visibility", "Shown in toolbar", "Hidden from toolbar" },
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 8) };
        var kindFilter = new ComboBox { ItemsSource = new[] { "All resource types", "Websites and popups", "Desktop and documents" },
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(visibilityFilter, "Filter resources by toolbar visibility");
        System.Windows.Automation.AutomationProperties.SetName(kindFilter, "Filter resources by type");
        var extraFilters = new StackPanel();
        extraFilters.Children.Add(visibilityFilter);
        extraFilters.Children.Add(kindFilter);
        var groupFilter = new ComboBox { Margin = new Thickness(0, 0, 0, 8), DisplayMemberPath = nameof(DashboardGroupChoice.Label) };
        System.Windows.Automation.AutomationProperties.SetName(groupFilter, "Resource group");
        extraFilters.Children.Add(groupFilter);
        var resourceSort = new ComboBox { ItemsSource = new[] { "Toolbar order", "Name A–Z", "Pinned first" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(resourceSort, "Resource display order");
        extraFilters.Children.Add(resourceSort);
        var filterExpander = new Expander { Header = "Filters, sorting & groups", Content = extraFilters, Margin = new Thickness(0, 0, 0, 8) };
        resourceCard.Children.Add(filterExpander);
        var resourceActions = new WrapPanel();
        var resourceCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        var resourceList = new StackPanel();
        var resourceRows = new List<(WorkspaceTabManager.Entry Entry, Button Shortcut)>();
        var resourceGroups = new List<(string Key, StackPanel Section, Button Header, StackPanel Items)>();
        var collapsedGroups = new HashSet<string>(StringComparer.Ordinal);
        var filteredCollapsedGroups = new HashSet<string>(StringComparer.Ordinal);
        (string Query, int State, int Visibility, int Kind, string? Group) previousFilter = ("", 0, 0, 0, null);
        bool filtered = false;
        Button? expandGroups = null, collapseGroups = null;
        HashSet<string> ActiveCollapsedGroups() => filtered ? filteredCollapsedGroups : collapsedGroups;

        // Use display order rather than the underlying toolbar order for keyboard movement.
        Button[] VisibleResourceControls() => resourceGroups.Where(section => section.Section.Visibility == Visibility.Visible)
            .SelectMany(section => (section.Header.Visibility == Visibility.Visible ? new[] { section.Header } : Array.Empty<Button>())
                .Concat(section.Items.Visibility == Visibility.Visible
                    ? section.Items.Children.OfType<Button>().Where(button => button.Visibility == Visibility.Visible)
                    : Enumerable.Empty<Button>())).ToArray();

        void FilterResources()
        {
            int shown = 0;
            var lastUsed = DashboardResumeTarget();
            string? group = (groupFilter.SelectedItem as DashboardGroupChoice)?.Value;
            var currentFilter = (resourceSearch.Text.Trim(), resourceFilter.SelectedIndex, visibilityFilter.SelectedIndex, kindFilter.SelectedIndex, group);
            if (currentFilter != previousFilter)
            {
                filteredCollapsedGroups.Clear();
                previousFilter = currentFilter;
            }
            filtered = currentFilter.Item1.Length > 0 || currentFilter.Item2 > 0 || currentFilter.Item3 > 0 ||
                currentFilter.Item4 > 0 || group is not null;
            var collapsed = ActiveCollapsedGroups();
            foreach (var row in resourceRows)
            {
                var entry = row.Entry;
                bool visible = FocusDashboardTools.Matches(resourceFilter.SelectedIndex, visibilityFilter.SelectedIndex,
                    kindFilter.SelectedIndex, entry.IsOpen, entry.IsRetained, entry.IsPinned, entry.IsHidden, ReferenceEquals(entry.Button, lastUsed), entry.Kind) &&
                    FocusDashboardTools.GroupMatches(group, entry.Group) &&
                    FocusCompanion.ResourceSearchMatches(entry.Label, resourceSearch.Text);
                row.Shortcut.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                if (visible) shown++;
            }
            bool hasNamedGroups = resourceGroups.Any(section => section.Key.Length > 0);
            foreach (var section in resourceGroups)
            {
                var buttons = section.Items.Children.OfType<Button>().ToArray();
                int matches = buttons.Count(button => button.Visibility == Visibility.Visible);
                bool expanded = !hasNamedGroups || !collapsed.Contains(section.Key);
                string label = section.Key.Length == 0 ? "Ungrouped" : section.Key;
                string count = matches == buttons.Length ? $"{matches}" : $"{matches} of {buttons.Length}";
                section.Section.Visibility = matches > 0 ? Visibility.Visible : Visibility.Collapsed;
                section.Header.Visibility = hasNamedGroups ? Visibility.Visible : Visibility.Collapsed;
                section.Items.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
                section.Header.Content = new TextBlock { Text = (expanded ? "▾  " : "▸  ") + label + $" ({count})", TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
                System.Windows.Automation.AutomationProperties.SetName(section.Header, $"{label}, {count} resources, {(expanded ? "expanded" : "collapsed")}");
            }
            if (expandGroups is not null)
                expandGroups.IsEnabled = hasNamedGroups && resourceGroups.Any(section => section.Section.Visibility == Visibility.Visible && collapsed.Contains(section.Key));
            if (collapseGroups is not null)
                collapseGroups.IsEnabled = hasNamedGroups && resourceGroups.Any(section => section.Section.Visibility == Visibility.Visible && !collapsed.Contains(section.Key));
            int additionalFilters = (visibilityFilter.SelectedIndex > 0 ? 1 : 0) + (kindFilter.SelectedIndex > 0 ? 1 : 0) + (resourceSort.SelectedIndex > 0 ? 1 : 0) + (group is not null ? 1 : 0);
            filterExpander.Header = additionalFilters > 0 ? $"Filters, sorting & groups ({additionalFilters} active)" : "Filters, sorting & groups";
            resourceCount.Text = resourceRows.Count == 0 ? "No configured resources. You can work directly on this task." :
                shown == 0 ? "No matching resources. Clear filters or change the search." :
                $"{shown} of {resourceRows.Count} resources · {resourceRows.Count(row => row.Entry.IsHidden)} hidden";
        }
        WorkspacePicker.Action(resourceActions, "Clear filters", "Refresh", () =>
        {
            resourceSearch.Clear();
            resourceFilter.SelectedIndex = 0;
            visibilityFilter.SelectedIndex = 0;
            kindFilter.SelectedIndex = 0;
            resourceSort.SelectedIndex = 0;
            groupFilter.SelectedIndex = 0;
            resourceSearch.Focus();
        });
        var manage = WorkspacePicker.Action(resourceActions, "Manage tabs…", "List", () => TabManager_Click(this, new RoutedEventArgs()));
        WorkspacePicker.Action(resourceActions, "Open URL…", "Web", () => PromptWorkspaceUrl());
        WorkspacePicker.Action(resourceActions, "Groups & research…", "List", ShowResourceGroups);
        var groupActions = new WrapPanel();
        extraFilters.Children.Add(groupActions);
        expandGroups = WorkspacePicker.Action(groupActions, "Expand groups", "Add", () =>
        {
            ActiveCollapsedGroups().Clear();
            FilterResources();
        });
        collapseGroups = WorkspacePicker.Action(groupActions, "Collapse groups", "Minus", () =>
        {
            foreach (var section in resourceGroups.Where(section => section.Section.Visibility == Visibility.Visible))
                ActiveCollapsedGroups().Add(section.Key);
            FilterResources();
        });
        resourceCard.Children.Add(resourceActions);
        resourceCard.Children.Add(resourceCount);
        resourceCard.Children.Add(resourceList);
        resourceSearch.TextChanged += (_, _) => FilterResources();
        resourceFilter.SelectionChanged += (_, _) => FilterResources();
        visibilityFilter.SelectionChanged += (_, _) => FilterResources();
        kindFilter.SelectionChanged += (_, _) => FilterResources();
        resourceSort.SelectionChanged += (_, _) => refreshLandingResources?.Invoke();
        groupFilter.SelectionChanged += (_, _) => FilterResources();
        resourceSearch.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape && resourceSearch.Text.Length > 0)
            {
                resourceSearch.Clear();
                args.Handled = true;
                return;
            }
            if (args.Key != Key.Down && args.Key != Key.Enter) return;
            var first = VisibleResourceControls().FirstOrDefault();
            first?.Focus();
            first?.BringIntoView();
            args.Handled = true;
        };
        resourceList.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.None) return;
            if (args.Key is Key.Left or Key.Right)
            {
                var section = resourceGroups.FirstOrDefault(group => group.Header.IsKeyboardFocusWithin);
                if (section.Header is null) return;
                if (args.Key == Key.Left) ActiveCollapsedGroups().Add(section.Key);
                else ActiveCollapsedGroups().Remove(section.Key);
                FilterResources();
                args.Handled = true;
                return;
            }
            if (args.Key is not (Key.Up or Key.Down or Key.Home or Key.End))
                return;
            var visible = VisibleResourceControls();
            int current = Array.FindIndex(visible, button => button.IsKeyboardFocusWithin);
            if (current < 0)
                return;
            if (args.Key == Key.Up && current == 0)
                resourceSearch.Focus();
            else
            {
                int destination = args.Key switch
                {
                    Key.Home => 0,
                    Key.End => visible.Length - 1,
                    Key.Up => current - 1,
                    _ => Math.Min(current + 1, visible.Length - 1)
                };
                visible[destination].Focus();
                visible[destination].BringIntoView();
            }
            args.Handled = true;
        };
        refreshLandingResources = () =>
        {
            var focused = resourceRows.FirstOrDefault(row => row.Shortcut.IsKeyboardFocusWithin).Entry?.Button;
            string? focusedGroup = resourceGroups.FirstOrDefault(section => section.Header.IsKeyboardFocusWithin).Key;
            var entries = TabEntries();
            var selectedGroup = (groupFilter.SelectedItem as DashboardGroupChoice)?.Value;
            var groups = new[] { new DashboardGroupChoice("All groups", null), new DashboardGroupChoice("Ungrouped", "") }
                .Concat(entries.Select(entry => entry.Group).Where(group => !string.IsNullOrWhiteSpace(group))
                    .Distinct(StringComparer.Ordinal).OrderBy(group => group, StringComparer.OrdinalIgnoreCase)
                    .Select(group => new DashboardGroupChoice(group, group))).ToArray();
            if (selectedGroup is not null && !groups.Any(group => group.Value == selectedGroup))
                groups = groups.Append(new DashboardGroupChoice(selectedGroup + " (no resources)", selectedGroup)).ToArray();
            groupFilter.ItemsSource = groups;
            groupFilter.SelectedItem = groups.First(group => group.Value == selectedGroup);
            resourceList.Children.Clear();
            resourceRows.Clear();
            resourceGroups.Clear();
            IEnumerable<WorkspaceTabManager.Entry> ordered = resourceSort.SelectedIndex switch
            {
                1 => entries.OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase),
                2 => entries.OrderByDescending(entry => entry.IsPinned),
                _ => entries
            };
            foreach (var section in FocusDashboardTools.GroupResources(ordered, entry => entry.Group))
            {
                var sectionPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                var header = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 0, 4) };
                header.SetResourceReference(Control.BackgroundProperty, "WorkspaceSelectionBrush");
                var items = new StackPanel();
                string key = section.Key;
                header.Click += (_, _) =>
                {
                    var collapsed = ActiveCollapsedGroups();
                    if (!collapsed.Remove(key)) collapsed.Add(key);
                    FilterResources();
                };
                header.ToolTip = "Enter/Space toggles this section; Left collapses, Right expands.";
                sectionPanel.Children.Add(header);
                sectionPanel.Children.Add(items);
                resourceGroups.Add((key, sectionPanel, header, items));
                resourceList.Children.Add(sectionPanel);
                foreach (var entry in section)
                {
                    var tool = entry.Button;
                    var shortcut = new Button { ToolTip = ToolPurposes.Tooltip(toolPurposes, retainedTabs.TryGetValue(tool, out var shortcutDescriptor) ? shortcutDescriptor.Target : entry.Detail, entry.Detail), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                        Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 0, 0, 6) };
                    var resource = new DockPanel();
                    var iconSource = (tool.Content as Grid)?.Children.OfType<Image>().FirstOrDefault()?.Source;
                    var icon = WorkspaceIcons.Resource(iconSource, entry.Kind is "Website" or "Web popup");
                    DockPanel.SetDock(icon, Dock.Left);
                    resource.Children.Add(icon);
                    var description = new StackPanel();
                    description.Children.Add(new TextBlock { Text = entry.Name, FontSize = 16, FontWeight = FontWeights.SemiBold,
                        TextWrapping = TextWrapping.Wrap });
                    string summary = entry.Summary + (ReferenceEquals(entry.Button, DashboardResumeTarget()) ? " · Last used" : "");
                    string purposeTarget = retainedTabs.TryGetValue(tool, out var purposeDescriptor) ? purposeDescriptor.Target : entry.Detail;
                    string purposeLine = ToolPurposes.PreviewLine(toolPurposes, purposeTarget);
                    description.Children.Add(new TextBlock { Text = summary, FontSize = 13, TextWrapping = TextWrapping.Wrap });
                    if (purposeLine.Length > 0)
                        description.Children.Add(new TextBlock { Text = purposeLine, FontSize = 12, FontStyle = FontStyles.Italic, TextWrapping = TextWrapping.Wrap });
                    resource.Children.Add(description);
                    shortcut.Content = resource;
                    System.Windows.Automation.AutomationProperties.SetName(shortcut, entry.Name + " · " + summary + (purposeLine.Length == 0 ? "" : " · " + purposeLine));
                    shortcut.Click += (_, _) =>
                    {
                        if (!closing && activeTask is not null && WhitelistIcons.Children.Contains(tool))
                            tool.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, tool));
                    };
                    AttachResourceMenu(tool, shortcut);
                    resourceRows.Add((entry, shortcut));
                    items.Children.Add(shortcut);
                }
            }
            manage.IsEnabled = resourceRows.Count > 0;
            FilterResources();
            if (IsActive && ReferenceEquals(MainContentFrame.Content, sessionLanding) && resourceSearch.IsVisible)
            {
                var visible = VisibleResourceControls();
                var restore = focused is not null ? resourceRows.FirstOrDefault(row => ReferenceEquals(row.Entry.Button, focused)).Shortcut :
                    focusedGroup is not null ? resourceGroups.FirstOrDefault(section => section.Key == focusedGroup).Header : null;
                if (restore is not null && visible.Contains(restore)) restore.Focus();
                else if (focused is not null || focusedGroup is not null) resourceSearch.Focus();
            }
        };
        refreshLandingResources();
        var pages = WorkspaceDesign.Navigation();
        System.Windows.Automation.AutomationProperties.SetName(pages, "Task home pages");
        void Page(string label, string glyph, FrameworkElement content)
        {
            var header = new StackPanel { Orientation = Orientation.Horizontal };
            header.Children.Add(WorkspaceIcons.Create(glyph));
            header.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            var tab = new TabItem { Header = header, Content = content };
            System.Windows.Automation.AutomationProperties.SetName(tab, label);
            pages.Items.Add(tab);
            WorkspacePicker.EnableActionArrows(content);
        }
        Page("Overview", "Home", WorkspaceDashboard.Create(primary, secondary));
        Page("Planning", "Calendar", WorkspaceDashboard.ScrollPage(planningPage));
        Page("Research & resources", "Search", WorkspaceDashboard.ScrollPage(resourcesPage));
        Page("Notebook & notes", "Note", WorkspaceDashboard.ScrollPage(notesPage));
        Page("Session & settings", "Settings", WorkspaceDashboard.ScrollPage(sessionPage));
        pages.SelectedIndex = Math.Clamp(page, 0, pages.Items.Count - 1);
        sessionLanding = pages;
        pages.SelectionChanged += (_, args) =>
        {
            if (ReferenceEquals(args.Source, pages) && ReferenceEquals(MainContentFrame.Content, pages))
                RefreshSessionIndicators();
        };
        ShowView(sessionLanding);
    }
}
