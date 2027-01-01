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

/// <summary>
/// Hosts a fullscreen focus workspace with reusable browser and native application tabs.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Configuration beside the executable, preserving the original file location.</summary>
    private readonly string configPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Contexts.csv");
    /// <summary>Active task tabs and their retained views.</summary>
    private readonly Dictionary<string, (UserControl View, Button Button)> tabs = new(StringComparer.Ordinal);
    /// <summary>Session-local order of configured and temporary tool buttons.</summary>
    private readonly ToolbarTabOrder toolbarOrder;
    /// <summary>Local horizontal wheel and touchpad support for the resource strip.</summary>
    private readonly ToolbarHorizontalScroll toolbarScroll;
    /// <summary>Authoritative retained descriptors, keyed by the existing toolbar button.</summary>
    private readonly Dictionary<Button, RetainedWorkspaceTab> retainedTabs = new();
    /// <summary>Last selected resource, including a lazily restored entry.</summary>
    private Button? retainedResumeButton;
    /// <summary>Last successfully persisted serialized descriptor set.</summary>
    private string? savedWorkspaceSignature;
    /// <summary>Most recent local workspace retention error.</summary>
    private string? workspaceRetentionError;
    /// <summary>Suppresses saves during initial population and cleanup.</summary>
    private bool changingRetainedTabs;
    /// <summary>Monotonic time of the next periodic workspace checkpoint.</summary>
    private long nextWorkspaceSave;
    /// <summary>Refreshes only the overview's resource shortcuts when the toolbar changes.</summary>
    private Action? refreshLandingResources;
    /// <summary>Valid tasks from the last configuration load.</summary>
    private List<FocusTask> tasks = new();
    /// <summary>Elapsed time for the current voluntary focus session.</summary>
    private readonly Stopwatch session = new();
    /// <summary>Optional self-reported progress for the current session, never an exit condition.</summary>
    private FocusProgress progress = FocusProgress.Empty;
    /// <summary>Optional checklist, parking lot and break preferences.</summary>
    private FocusCompanion companion = FocusCompanion.Empty;
    /// <summary>Debounces local notebook writes; accepted text is immediately reflected in the task checkpoint in memory.</summary>
    private readonly DispatcherTimer notebookSaveTimer = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(500) };
    /// <summary>Guards synchronization of retained notes into the editor.</summary>
    private bool synchronizingNotebook;
    /// <summary>Source and total statistics cached until the notebook text changes.</summary>
    private string? notebookCountSource;
    private NotebookMarkup.TextCounts notebookTotalCounts;
    /// <summary>Preferred sidebar width for this workspace instance, in device-independent pixels.</summary>
    private double notebookWidth = 340;
    private bool restoreNotebookOnTool;
    /// <summary>Pointer coordinate in the stationary workspace grid at the beginning of a divider drag.</summary>
    private double notebookDragOrigin;
    /// <summary>Actual sidebar width before the current divider drag.</summary>
    private double notebookDragWidth;
    /// <summary>Requested sidebar width during a drag; no native presentation geometry changes until release.</summary>
    private double? notebookDragTarget;
    /// <summary>Most recent quick completion, or -1.</summary>
    private int undoStepIndex = -1;
    /// <summary>Last cached tool selected during this session.</summary>
    private UserControl? lastTool;
    /// <summary>Most recently viewed cached tools, kept only for navigation within this session.</summary>
    private readonly List<UserControl> toolRecency = new();
    /// <summary>Current task overview, separate from the configuration selector and cached tools.</summary>
    private TabControl? sessionLanding;
    /// <summary>Refreshes the live task overview without rebuilding its controls or disturbing keyboard focus.</summary>
    private Action? refreshLanding;
    /// <summary>Quiet work surface retained within the current task.</summary>
    private ScrollViewer? focusDesk;
    /// <summary>Refreshes the existing quiet surface without recreating its controls.</summary>
    private Action? refreshDesk;
    /// <summary>Optional short interval independent of session duration.</summary>
    private readonly FocusSprint sprint = new();
    /// <summary>Session-local comparison with the accepted starting checkpoint.</summary>
    private readonly FocusMilestones milestones = new();
    /// <summary>Fixed shortcut buttons mirror existing resource identities without moving them.</summary>
    private readonly Dictionary<Button, Button> pinnedShortcuts = new();
    /// <summary>Current workspace-wide presentation mode, initialized from the saved default at startup and each new session.</summary>
    private bool compactView;
    /// <summary>Monotonic break scheduler.</summary>
    private FocusBreakClock breaks = new();
    /// <summary>Local opt-in history and reusable checklist storage.</summary>
    private readonly FocusLocalStore focusStore = new();
    /// <summary>Current local appearance preferences.</summary>
    private WorkspacePreferences workspacePreferences = WorkspacePreferences.Default;
    /// <summary>Identity of the current focus session.</summary>
    private Guid focusSessionId;
    /// <summary>Elapsed time of the next periodic history write.</summary>
    private TimeSpan historyDue;
    /// <summary>Time of the most recent successful checkpoint.</summary>
    private DateTimeOffset? historySaved;
    /// <summary>Most recent history storage failure.</summary>
    private string? historyError;
    /// <summary>Most recent retained task storage diagnostic, independent of optional history.</summary>
    private string? taskCheckpointError;
    /// <summary>Whether accepted task content still needs to be written.</summary>
    private bool taskCheckpointPending;
    private long notebookEditGeneration;
    private string? previewSource;
    private WorkspaceTypography? previewTypography;
    /// <summary>Process creation identity used for interrupted-session detection.</summary>
    private readonly long historyOwnerStarted = CurrentProcessStarted();
    /// <summary>Wall-clock start for history summaries.</summary>
    private DateTimeOffset focusSessionStarted;
    /// <summary>Reason for closing an active session.</summary>
    private string focusExitOutcome = "Exited";
    /// <summary>Elapsed session time at which the next optional check-in becomes due.</summary>
    private TimeSpan? nextCheckIn;
    /// <summary>Updates the visible session clock.</summary>
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    /// <summary>Current task, if a session is active.</summary>
    private FocusTask? activeTask;
    /// <summary>Last entered display name.</summary>
    private string activeName = FocusTasks.DefaultDisplayName;
    /// <summary>Whether shutdown has started.</summary>
    private bool closing;
    /// <summary>Whether normal exit has been confirmed or emergency recovery requested.</summary>
    private bool allowClose;
    /// <summary>Prevents duplicate exit prompts during a close request.</summary>
    private bool exitPending;
    /// <summary>Rotates ordinary reflective exit statements between attempts.</summary>
    private readonly FocusExitPrompts exitPrompts = new();
    /// <summary>Foreground-scoped native shortcut filter.</summary>
    private readonly FocusKeyboardHook keyboardHook = new();
    /// <summary>Whether optional browser and keyboard restrictions remain active in this focus session.</summary>
    internal bool FocusRestrictionsEnabled { get; private set; } = true;
    /// <summary>Original-inspired browser preference captured at the start of the current session.</summary>
    internal bool LegacyLocalKeys { get; private set; }

    /// <summary>Initializes the workspace; filtering begins only with an explicitly selected task.</summary>
    public MainWindow()
    {
        InitializeComponent();
        InitializeLocalClock();
        InitializeSystemStatus();
        InitializeNotifications();
        InitializeCommunication();
        toolbarOrder = new ToolbarTabOrder(WhitelistIcons, TaskToolbarScroll, () => { RefreshPinnedResources(); refreshLandingResources?.Invoke(); SaveRetainedTabs(); });
        SizeChanged += (_, e) => { if (e.WidthChanged) { ApplyPinnedLayout(); ApplyResponsiveFooter(); } };
        toolbarScroll = new ToolbarHorizontalScroll(this, TaskToolbarScroll);
        InitializeNotebookWorkspace();
        WorkspacePicker.EnableActionArrows(NotebookPanel);
        WorkspacePicker.EnableActionArrows(WorkspaceFooter);
        TaskToolbarScroll.PreviewKeyDown += (_, args) =>
        {
            if (args.Handled || Keyboard.Modifiers != ModifierKeys.None ||
                args.Key is not (Key.Left or Key.Right or Key.Home or Key.End)) return;
            var shown = WhitelistIcons.Children.OfType<Button>().Where(button => button.IsVisible && button.IsEnabled).ToArray();
            int current = Array.FindIndex(shown, button => button.IsKeyboardFocusWithin);
            if (current < 0) return;
            int next = args.Key switch
            {
                Key.Home => 0, Key.End => shown.Length - 1,
                Key.Left => Math.Max(0, current - 1), _ => Math.Min(shown.Length - 1, current + 1)
            };
            shown[next].Focus();
            shown[next].BringIntoView();
            args.Handled = true;
        };
        notebookSaveTimer.Tick += (_, _) =>
        {
            notebookSaveTimer.Stop();
            if (!closing && activeTask is not null && taskCheckpointPending)
                BeginNotebookAutosave();
        };
        SessionHomeTab.Content = BuiltInTab("Home", "Task home");
        FocusDeskTab.Content = BuiltInTab("Desk", "Focus desk");
        InstructionsTextBlock.SizeChanged += (_, e) =>
        {
            if (e.WidthChanged)
                ApplyCompactLayout();
        };
        StateChanged += (_, _) => UpdateFullscreenAction();
        Loaded += (_, _) =>
        {
            ApplyCompactLayout();
            UpdateFullscreenAction();
            CheckInterruptedRecovery();
        };
        RefreshWorkspacePalette();
        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
        Closing += OnClosing;
        Application.Current.SessionEnding += OnSessionEnding;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.F12 && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                e.Handled = true;
                EmergencyExit();
            }
            else if (!closing && activeTask is not null && !e.Handled)
                HandleWorkspaceKeybinding(e);
        };
        timer.Tick += (_, _) =>
        {
            if (!closing && activeTask is not null && companion.RecordHistory && session.Elapsed >= historyDue)
                SaveHistoryCheckpoint();
            if (!closing && activeTask is not null && Environment.TickCount64 >= nextWorkspaceSave)
                SaveRetainedTabs();
            RefreshSessionIndicators();
        };
        timer.Start();
        Closed += (_, _) =>
        {
            closing = true;
            timer.Stop();
            notebookSaveTimer.Stop();
            automaticSpelling.Dispose();
            toolbarScroll.Dispose();
            SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
            keyboardHook.Dispose();
            Application.Current.SessionEnding -= OnSessionEnding;
            ClearTabs();
        };
        ReloadTasks();
        ShowSelector();
        RefreshStartupButton();
        try { workspacePreferences = focusStore.LoadWorkspacePreferences(); }
        catch (Exception exception) { Status.Text = "Could not load workspace settings: " + exception.Message; }
        compactView = workspacePreferences.StartCompact;
        ApplyWorkspacePreferences();
        LoadSecondaryCommandToolbar();
    }

    /// <summary>Updates the elapsed clock and optional progress reminder without interrupting work.</summary>
    private void RefreshSessionIndicators()
    {
        RefreshLocalClock();
        RefreshSystemStatus();
        TimeSpan elapsed = session.Elapsed;
        TimeSpan breakTime = breaks.TotalAt(elapsed);
        bool onBreak = breaks.Started is not null;
        SessionTime.Text = !session.IsRunning ? "No active session" : onBreak
            ? $"Break {ClockText(elapsed - breaks.Started.GetValueOrDefault())}"
            : $"Interval {ClockText(breaks.IntervalAt(elapsed))}";
        SessionTime.ToolTip = session.IsRunning
            ? $"Session elapsed: {ClockText(elapsed)}\nNon-break elapsed: {ClockText(elapsed - breakTime)}\nRecorded breaks: {ClockText(breakTime)}\nCurrent working interval: {ClockText(breaks.IntervalAt(elapsed))}\nThese are elapsed durations, not verified activity." : null;
        SessionState.Visibility = activeTask is null ? Visibility.Collapsed : Visibility.Visible;
        string state = onBreak ? "On break" : "Session active";
        if (!FocusRestrictionsEnabled)
            state += " · Restrictions released";
        if (SessionState.Text != state)
            SessionState.Text = state;
        SessionState.ToolTip = onBreak ? "Your working interval is paused. Resume whenever you are ready." :
            "Your task is active. Optional restrictions, if not released, apply according to the existing session settings.";
        EditNextActionButton.Visibility = workspacePreferences.ShowNextAction && activeTask is not null ? Visibility.Visible : Visibility.Collapsed;
        EditNextActionButton.Content = string.IsNullOrWhiteSpace(progress.NextAction) ? "Set next action…" : "Edit next action…";
        RefocusButton.Visibility = activeTask is null ? Visibility.Collapsed : Visibility.Visible;
        AudioConsoleButton.Visibility = activeTask is null ? Visibility.Collapsed : Visibility.Visible;
        string next = companion.ResolveNextAction(progress.NextAction);
        NextActionText.Text = "Next: " + next;
        NextActionText.ToolTip = string.IsNullOrWhiteSpace(next) ? null : next;
        NextActionText.Visibility = workspacePreferences.ShowNextAction && activeTask is not null && !string.IsNullOrWhiteSpace(next) ? Visibility.Visible : Visibility.Collapsed;
        int nextStep = companion.NextStepIndex;
        QuickStepButton.Visibility = workspacePreferences.ShowNextAction && activeTask is not null && nextStep >= 0 ? Visibility.Visible : Visibility.Collapsed;
        QuickStepButton.ToolTip = nextStep >= 0 ? companion.Steps[nextStep].Text : null;
        UndoStepButton.Visibility = workspacePreferences.ShowNextAction && activeTask is not null && undoStepIndex >= 0 ? Visibility.Visible : Visibility.Collapsed;
        RefreshReadingLink();
        RefreshBreakReturn();
        ParkThoughtButton.Visibility = workspacePreferences.ShowQuickCapture && NotebookAvailable(MainContentFrame.Content) ? Visibility.Visible : Visibility.Collapsed;
        ParkDistractionButton.Visibility = workspacePreferences.ShowQuickCapture && activeTask is not null ? Visibility.Visible : Visibility.Collapsed;
        ParkThoughtButton.Content = NotebookPanel.Visibility == Visibility.Visible ? "Hide notebook" : "Notebook…";
        ParkThoughtButton.ToolTip = "Open or hide the task work notebook beside your current tool. Distractions are stored separately.";
        UpdateNotebookStatus();
        QuickProgressButton.Visibility = activeTask is not null && progress.Target > 0 ? Visibility.Visible : Visibility.Collapsed;
        QuickProgressButton.IsEnabled = progress.Completed < int.MaxValue;
        QuickProgressButton.ToolTip = string.IsNullOrWhiteSpace(progress.Unit) ? "Record one completed unit." : "Record one completed unit of: " + progress.Unit;
        QuickDecrementButton.Visibility = QuickProgressButton.Visibility;
        QuickDecrementButton.IsEnabled = progress.Completed > 0;
        RefreshProgressStrip();
        BreakButton.Visibility = Visibility.Visible;
        RefreshDashboardChrome();
        RefreshDeskIndicator(elapsed - breakTime);
        if (focusDesk is not null && ReferenceEquals(MainContentFrame.Content, focusDesk))
            refreshDesk?.Invoke();
        if (sessionLanding is not null && ReferenceEquals(MainContentFrame.Content, sessionLanding))
            refreshLanding?.Invoke();
        RefreshHistoryIndicator();
        RefreshHistoryVisibility();
        UpdateUndoNoticeBar();
        PlanButton.Visibility = activeTask is null ? Visibility.Collapsed : Visibility.Visible;
        PlanButton.Content = studyPlan.Objectives.Length == 0 ? "Plan…" :
            $"Goals · {studyPlan.Objectives.Count(item => item.Target > 0 && item.Completed >= item.Target)} reached · {studyPlan.Objectives.Length} total";
        PlanButton.ToolTip = PlanLabel.Length == 0 ? "Set a deadline or additional objectives." : PlanLabel;
        ProgressButton.IsEnabled = activeTask is not null;
        BreakButton.IsEnabled = activeTask is not null;
        BreakButton.Content = breaks.Ends is TimeSpan end ? (end > session.Elapsed ? $"Resume ({(int)Math.Ceiling((end - session.Elapsed).TotalMinutes)} min)" : "Resume (break elapsed)") :
            breaks.Due is TimeSpan breakDue && session.Elapsed >= breakDue ? "Break suggested…" : "Take a break";
        bool due = breaks.Started is null && nextCheckIn is TimeSpan deadline && session.Elapsed >= deadline && !progress.IsComplete;
        // The dedicated reminder strip owns these actions, so they do not get lost in the footer.
        QuickCheckInButton.Visibility = SnoozeCheckInButton.Visibility = Visibility.Collapsed;
        RefreshFocusReminders(elapsed, breakTime, due);
        ProgressButton.Content = activeTask is null ? "Focus tools…" : due ? "Check-in due…" :
            progress.Target > 0 ? $"Progress {progress.Completed}/{progress.Target}" :
            companion.Steps.Length > 0 ? $"Checklist {companion.CompletedSteps}/{companion.Steps.Length}" : "Focus tools…";
        ProgressButton.ToolTip = activeTask is null ? "Start a task to record optional progress." :
            (string.IsNullOrWhiteSpace(progress.NextAction) ? "Progress, checklist, parking lot and break preferences." : "Next: " + progress.NextAction) +
            (companion.Steps.Length > 0 ? $"\nChecklist: {companion.CompletedSteps}/{companion.Steps.Length}" : "") +
            (progress.Target > 0 ? $"\nProgress: {progress.Completed}/{progress.Target} {progress.Unit}" : "") +
            (taskCheckpointError is null ? "" : "\n" + taskCheckpointError);
        ApplyResponsiveFooter();
        RefreshSecondaryCommandToolbarState();
    }

    /// <summary>Removes duplicate dashboard controls while keeping the regular tool and configuration chrome.</summary>
    private void RefreshDashboardChrome()
    {
        object? view = MainContentFrame.Content;
        bool dashboard = activeTask is not null && view is not null &&
            (ReferenceEquals(view, sessionLanding) || ReferenceEquals(view, focusDesk));
        InstructionsTextBlock.Visibility = dashboard ? Visibility.Collapsed : Visibility.Visible;
        if (!dashboard)
            return;
        // The objective and its actions remain available on the dashboard itself.
        EditNextActionButton.Visibility = QuickStepButton.Visibility = UndoStepButton.Visibility = Visibility.Collapsed;
        ParkDistractionButton.Visibility = ParkThoughtButton.Visibility = QuickProgressButton.Visibility = QuickDecrementButton.Visibility = Visibility.Collapsed;
        if (ReferenceEquals(view, focusDesk) || sessionLanding?.SelectedIndex == 0)
        {
            BreakButton.Visibility = Visibility.Collapsed;
            NextActionText.Visibility = ProgressStrip.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>Formats elapsed time without wrapping hours after a day.</summary>
    /// <param name="duration">Nonnegative elapsed duration.</param>
    /// <returns>Hours, minutes and seconds.</returns>
    private static string ClockText(TimeSpan duration) =>
        FocusHistoryTotals.FormatDuration(duration);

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
        var panel = WorkspaceDashboard.Section(primary, "Ready to focus");
        var instructions = new TextBlock { Text = Personalize(activeTask.Instructions), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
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

        var nextLabel = new TextBlock { FontSize = 30, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 12) };
        nextLabel.SetResourceReference(TextBlock.ForegroundProperty, "WorkspaceConfigurationBrush");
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
            nextLabel.Text = string.IsNullOrWhiteSpace(next) ? "What’s the next step?" : "Next action: " + next;
            nextLabel.Visibility = objective.Visibility = workspacePreferences.ShowNextAction ? Visibility.Visible : Visibility.Collapsed;
            objective.Content = string.IsNullOrWhiteSpace(progress.NextAction) ? "Set next action…" : "Edit next action…";
            quickNotebook.Visibility = Visibility.Collapsed;
            UpdateDashboardResume(resume);
            intentionText.Text = IntentionSummary();
            milestoneLabel.Text = milestones.Summary(progress, companion);
            milestoneLabel.Visibility = milestoneLabel.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            distraction.Visibility = workspacePreferences.ShowQuickCapture ? Visibility.Visible : Visibility.Collapsed;
            bool hasGoal = progress.Target > 0;
            string minimumNote = progress.MinimumTarget is int minimum
                ? " · minimum stopping point " + minimum + (progress.IsMinimumReached ? " reached" : $" ({progress.MinimumRemaining} to go)")
                : "";
            goalLabel.Text = hasGoal ? $"Goal: {progress.Completed}/{progress.Target} {progress.Unit} · " +
                (progress.IsComplete ? "Goal reached" : $"{progress.Remaining} remaining") + minimumNote : "Set a goal in Planning.";
            planSummary.Text = PlanLabel;
            sessionPlanLabel.Text = SessionPlanLine;
            sessionPlanLabel.Visibility = sessionPlan.HasContent ? Visibility.Visible : Visibility.Collapsed;
            goalBar.Visibility = hasGoal ? Visibility.Visible : Visibility.Collapsed;
            goalBar.Value = hasGoal ? Math.Clamp(100.0 * progress.Completed / progress.Target, 0, 100) : 0;
            minus.Visibility = plus.Visibility = five.Visibility = hasGoal ? Visibility.Visible : Visibility.Collapsed;
            minus.IsEnabled = progress.Completed > 0;
            plus.IsEnabled = five.IsEnabled = progress.Completed < int.MaxValue;
            bool hasSteps = companion.Steps.Length > 0;
            checklistLabel.Text = !hasSteps ? "Add steps in Planning." : $"Checklist: {companion.CompletedSteps}/{companion.Steps.Length}" +
                (index < 0 ? " · All steps checked" : "\nNext unchecked: " + step);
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
            instructions.Text = Personalize(activeTask?.Instructions ?? "");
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
        var pages = new TabControl();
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

    /// <summary>Shows the optional quiet work surface through normal release-aware navigation.</summary>
    private void FocusDesk_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null)
            return;
        if (focusDesk is null)
            CreateFocusDesk();
        ShowView(focusDesk);
        RefreshSessionIndicators();
    }

    /// <summary>Creates a quiet work surface with a voluntary interval timer and the existing focus actions.</summary>
    private void CreateFocusDesk()
    {
        var primary = new StackPanel();
        var secondary = new StackPanel();
        var panel = WorkspaceDashboard.Section(primary, "Focus desk", "One task at a time. Work at your own pace.");
        TextBlock Line(double size, FontWeight weight)
        {
            var text = new TextBlock { FontSize = size, FontWeight = weight, TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 4, 0, 4) };
            panel.Children.Add(text);
            return text;
        }
        WrapPanel Actions()
        {
            var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 8) };
            panel.Children.Add(actions);
            return actions;
        }
        Button Add(WrapPanel parent, string label, Action action)
        {
            var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(4) };
            string? symbol = label switch
            {
                "Edit next action…" => "Edit", "Cancel sprint" => "Close", "Complete next step" => "Check",
                "Undo step" => "Undo", "Take a break" => "Break", "Notebook…" or "Resume note…" => "Note",
                "Checked in" => "Check", "Remind in 5 min" => "Break", "Resume last tool" => "Play", "Task home" => "Home", _ => null
            };
            if (symbol is not null)
                WorkspaceIcons.SetGlyph(button, symbol);
            button.Click += (_, _) => action();
            parent.Children.Add(button);
            return button;
        }
        var objective = Line(36, FontWeights.SemiBold);
        var objectiveActions = Actions();
        Add(objectiveActions, "Edit next action…", () => EditNextAction_Click(this, new RoutedEventArgs()));
        var intention = Line(14, FontWeights.Normal);
        var intentionActions = Actions();
        Add(intentionActions, "Edit intention & done…", () => OpenFocusTools(FocusToolsPage.Intention));
        var timerHeading = Line(18, FontWeights.SemiBold);
        timerHeading.Margin = new Thickness(0, 20, 0, 0);
        var time = Line(72, FontWeights.Light);
        time.Margin = new Thickness(0, 0, 0, 4);
        var timerState = Line(16, FontWeights.Normal);
        var estimatedEnd = Line(14, FontWeights.Normal);
        var bar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 10, Margin = new Thickness(0, 12, 0, 12) };
        WorkspaceDashboard.Accent(bar);
        System.Windows.Automation.AutomationProperties.SetName(bar, "Optional sprint elapsed percentage");
        panel.Children.Add(bar);
        var durations = Actions();
        foreach (int minutes in new[] { 2, 5, 10, 15, 25, 45, 60 })
        {
            int duration = minutes;
            Add(durations, duration + " min", () =>
            {
                if (activeTask is not null && breaks.Started is null &&
                    sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), duration))
                    RefreshSessionIndicators();
            });
        }
        var timerActions = Actions();
        var customInterval = Add(timerActions, "Custom interval…", ShowCustomSprint);
        var clear = Add(timerActions, "Cancel sprint", () => { sprint.Clear(); RefreshSessionIndicators(); });
        Line(14, FontWeights.Normal).Text = "Optional intervals pause during recorded breaks. Continue, stop or leave whenever you choose.";
        var deskInstructions = WorkspaceDashboard.Section(primary, "Task instructions");
        var instructionText = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 16, LineHeight = 24 };
        deskInstructions.Children.Add(instructionText);
        var instructionActions = new WrapPanel();
        deskInstructions.Children.Add(instructionActions);
        WorkspacePicker.Action(instructionActions, "Copy instructions", "Copy", () => WorkspacePicker.CopyText(instructionText.Text, message => Status.Text = message));
        panel = WorkspaceDashboard.Section(secondary, "Recorded progress");
        var goal = Line(20, FontWeights.SemiBold);
        var deskGoalBar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 10, Margin = new Thickness(0, 8, 0, 12) };
        WorkspaceDashboard.Accent(deskGoalBar);
        System.Windows.Automation.AutomationProperties.SetName(deskGoalBar, "Recorded goal progress");
        panel.Children.Add(deskGoalBar);
        var milestone = Line(14, FontWeights.Normal);
        var checklist = Line(18, FontWeights.Normal);
        var deskChecklistBar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 10, Margin = new Thickness(0, 8, 0, 12) };
        WorkspaceDashboard.Accent(deskChecklistBar);
        System.Windows.Automation.AutomationProperties.SetName(deskChecklistBar, "Recorded checklist progress");
        panel.Children.Add(deskChecklistBar);
        var deskPlan = Line(14, FontWeights.Normal);
        var deskSessionPlan = Line(14, FontWeights.Normal);
        var progressActions = Actions();
        var plus = Add(progressActions, "+1 unit", () => AdjustQuickProgress(1));
        var minus = Add(progressActions, "−1", () => AdjustQuickProgress(-1));
        var goalTools = WorkspaceDashboard.More(panel, "Goal & checklist options");
        var five = Add(goalTools, "+5", () => AdjustQuickProgress(5));
        five.ToolTip = "Record five completed units.";
        var editGoal = Add(goalTools, "Edit goal…", () => OpenFocusTools(FocusToolsPage.Progress));
        WorkspacePicker.Action(goalTools, "Plan…", "Tasks", () => ShowStudyPlan(this));
        var editChecklist = Add(goalTools, "Checklist…", () => OpenFocusTools(FocusToolsPage.Checklist));
        var step = Add(progressActions, "Complete next step", () => QuickStep_Click(this, new RoutedEventArgs()));
        var undo = Add(progressActions, "Undo step", () => UndoStep_Click(this, new RoutedEventArgs()));
        panel = WorkspaceDashboard.Section(secondary, "Breaks & notes");
        var support = Actions();
        var pause = Add(support, "Take a break", () => Break_Click(this, new RoutedEventArgs()));
        var park = Add(support, "Notebook…", () => ParkThought_Click(this, new RoutedEventArgs()));
        var parkDistraction = Add(support, "Park distraction…", () => ParkDistraction_Click(this, new RoutedEventArgs()));
        Add(support, "Parking lot…", () => OpenFocusTools(FocusToolsPage.ParkingLot));
        Add(support, "Resume note…", () => OpenFocusTools(FocusToolsPage.ResumeNote));
        var reminder = Line(14, FontWeights.Normal);
        var checkActions = Actions();
        var acknowledge = Add(checkActions, "Checked in", () => AcknowledgeDeskCheckIn(false));
        var snooze = Add(checkActions, "Remind in 5 min", () => AcknowledgeDeskCheckIn(true));
        panel = WorkspaceDashboard.Section(secondary, "Navigation");
        var navigation = Actions();
        var resume = Add(navigation, "Resume last tool", ResumeDashboardTool);
        WorkspaceDesign.SetPrimary(resume, true);
        Add(navigation, "Manage tabs…", () => TabManager_Click(this, new RoutedEventArgs()));
        Add(navigation, "Open URL…", () => PromptWorkspaceUrl());
        Add(navigation, "Task home", ShowSessionLanding);
        var deskOptions = WorkspaceDashboard.More(panel, "Theme, timeline & audio");
        Add(deskOptions, "Task theme…", ShowTaskPalette);
        Add(deskOptions, "Session timeline…", ShowSessionTimeline);
        Add(deskOptions, "Soundscape mixer…", ShowAmbientMixer);
        Add(deskOptions, "Media controls", ToggleMediaStrip);
        var refreshPlanning = BuildDashboardPlanning(primary);
        var refreshSessionDetails = BuildDashboardSessionDetails(secondary, false);
        refreshDesk = () =>
        {
            refreshSessionDetails();
            refreshPlanning();
            TimeSpan elapsed = session.Elapsed;
            TimeSpan nonBreak = elapsed - breaks.TotalAt(elapsed);
            bool onBreak = breaks.Started is not null;
            bool running = sprint.IsRunning(nonBreak);
            bool finished = sprint.IsElapsed(nonBreak);
            bool hasSprint = sprint.Deadline is not null;
            int index = companion.NextStepIndex;
            string next = string.IsNullOrWhiteSpace(progress.NextAction) && index >= 0 ? companion.Steps[index].Text : progress.NextAction;
            objective.Text = string.IsNullOrWhiteSpace(next) ? "Choose one useful next step" : next;
            intention.Text = IntentionSummary();
            deskPlan.Text = PlanLabel;
            milestone.Text = milestones.Summary(progress, companion);
            milestone.Visibility = milestone.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            parkDistraction.Visibility = workspacePreferences.ShowQuickCapture ? Visibility.Visible : Visibility.Collapsed;
            objective.Visibility = objectiveActions.Visibility = workspacePreferences.ShowNextAction ? Visibility.Visible : Visibility.Collapsed;
            timerHeading.Visibility = time.Visibility = hasSprint || workspacePreferences.ShowClock ? Visibility.Visible : Visibility.Collapsed;
            timerHeading.Text = hasSprint ? "Focus sprint remaining" : onBreak ? "Break elapsed" : "Working interval elapsed";
            time.Text = ClockText(hasSprint ? sprint.Remaining(nonBreak) : onBreak ? elapsed - breaks.Started.GetValueOrDefault() : breaks.IntervalAt(elapsed));
            timerState.Text = running ? (onBreak ? "Sprint paused during your break" : "Focus sprint in progress") :
                finished ? "Sprint elapsed. Continue or take a break whenever ready." : onBreak ? "Your working interval is paused." : "Choose a short interval, or work without one.";
            estimatedEnd.Visibility = workspacePreferences.ShowLocalClock && running ? Visibility.Visible : Visibility.Collapsed;
            if (estimatedEnd.Visibility == Visibility.Visible)
                estimatedEnd.Text = onBreak ? "Finish time depends on when you resume." :
                    "Estimated finish (local): " + FormatLocalTime(DateTimeOffset.Now.Add(sprint.Remaining(nonBreak)).ToLocalTime());
            bar.Visibility = hasSprint ? Visibility.Visible : Visibility.Collapsed;
            bar.Value = hasSprint ? 100 * (1 - sprint.Remaining(nonBreak).TotalSeconds / sprint.Duration.TotalSeconds) : 0;
            durations.IsEnabled = !running && !onBreak;
            customInterval.IsEnabled = !running && !onBreak;
            clear.Visibility = hasSprint ? Visibility.Visible : Visibility.Collapsed;
            clear.Content = finished ? "Dismiss timer" : "Cancel sprint";
            bool hasGoal = progress.Target > 0;
            goal.Visibility = workspacePreferences.ShowProgressStrip && hasGoal ? Visibility.Visible : Visibility.Collapsed;
            instructionText.Text = Personalize(activeTask?.Instructions ?? "");
            deskGoalBar.Visibility = goal.Visibility;
            deskGoalBar.Value = hasGoal ? Math.Clamp(100.0 * progress.Completed / progress.Target, 0, 100) : 0;
            goal.Text = $"Recorded goal: {progress.Completed}/{progress.Target} {progress.Unit} · " +
                (progress.IsComplete ? "Goal reached" : $"{progress.Remaining} remaining") +
                (progress.MinimumTarget is int minimum ? progress.IsMinimumReached ? $" · minimum stopping point {minimum} reached" : $" · minimum stopping point {minimum} ({progress.MinimumRemaining} to go)" : "");
            deskSessionPlan.Text = SessionPlanLine;
            deskSessionPlan.Visibility = sessionPlan.HasContent ? Visibility.Visible : Visibility.Collapsed;
            checklist.Visibility = workspacePreferences.ShowProgressStrip && companion.Steps.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            deskChecklistBar.Visibility = checklist.Visibility;
            deskChecklistBar.Value = companion.Steps.Length > 0 ? 100.0 * companion.CompletedSteps / companion.Steps.Length : 0;
            checklist.Text = $"Checklist: {companion.CompletedSteps}/{companion.Steps.Length}";
            plus.Visibility = minus.Visibility = five.Visibility = hasGoal ? Visibility.Visible : Visibility.Collapsed;
            five.IsEnabled = progress.Completed < int.MaxValue;
            editGoal.Content = hasGoal ? "Edit goal…" : "Set goal…";
            editChecklist.Content = companion.Steps.Length > 0 ? "Checklist…" : "Create checklist…";
            plus.Content = string.IsNullOrWhiteSpace(progress.Unit) ? "+1 unit" : "+1";
            plus.ToolTip = "Record one completed unit: " + progress.Unit;
            plus.IsEnabled = progress.Completed < int.MaxValue;
            minus.IsEnabled = progress.Completed > 0;
            step.Visibility = workspacePreferences.ShowNextAction && index >= 0 ? Visibility.Visible : Visibility.Collapsed;
            step.ToolTip = index >= 0 ? companion.Steps[index].Text : null;
            undo.Visibility = workspacePreferences.ShowNextAction && undoStepIndex >= 0 ? Visibility.Visible : Visibility.Collapsed;
            pause.Content = onBreak ? "Resume work" : "Take a break";
            park.Visibility = Visibility.Collapsed;
            bool due = !onBreak && nextCheckIn is TimeSpan deadline && elapsed >= deadline && !progress.IsComplete;
            reminder.Text = due ? "Gentle check-in: is your next action still useful?" :
                onBreak && nextCheckIn is not null ? "Check-in reminder paused during break." :
                nextCheckIn is TimeSpan nextDeadline ? $"Next check-in in {Math.Max(0, Math.Ceiling((nextDeadline - elapsed).TotalMinutes))} min" : "";
            reminder.Visibility = string.IsNullOrEmpty(reminder.Text) ? Visibility.Collapsed : Visibility.Visible;
            reminder.FontWeight = due ? FontWeights.SemiBold : FontWeights.Normal;
            checkActions.Visibility = due ? Visibility.Visible : Visibility.Collapsed;
            UpdateDashboardResume(resume);
        };
        focusDesk = WorkspaceDashboard.Create(primary, secondary);
        WorkspacePicker.EnableActionArrows(focusDesk);
        refreshDesk();
    }

    /// <summary>Summarizes optional user-authored plans without evaluating them.</summary>
    private string IntentionSummary() =>
        $"Intention: {(string.IsNullOrWhiteSpace(companion.Intention) ? "Not set (optional)" : companion.Intention)}\n" +
        $"Definition of done: {(string.IsNullOrWhiteSpace(companion.DefinitionOfDone) ? "Not set (optional)" : companion.DefinitionOfDone)}" +
        (progress.MinimumTarget is int minimum ? Environment.NewLine + progress.MinimumSummary : "");

    /// <summary>Indicates an optional sprint on its existing toolbar entry without interrupting other tools.</summary>
    /// <param name="elapsed">Non-break elapsed session time.</param>
    private void RefreshDeskIndicator(TimeSpan elapsed)
    {
        bool running = sprint.IsRunning(elapsed);
        bool finished = sprint.IsElapsed(elapsed);
        string label = running ? "Focus desk · Sprint" : finished ? "Focus desk · Ready" : "Focus desk";
        if (FocusDeskTab.Content is StackPanel tab && tab.Children.OfType<TextBlock>().LastOrDefault() is { } text && text.Text != label)
            text.Text = label;
        QuickSprintButton.Visibility = activeTask is null ? Visibility.Collapsed : Visibility.Visible;
        QuickSprintButton.IsEnabled = activeTask is not null && (sprint.Deadline is not null || breaks.Started is null);
        QuickSprintButton.Content = running ? (breaks.Started is null ? $"Stop sprint ({ClockText(sprint.Remaining(elapsed))})" :
            $"Paused sprint ({ClockText(sprint.Remaining(elapsed))})") :
            finished ? "Dismiss sprint" : "2 min sprint";
        QuickSprintButton.ToolTip = running ? (breaks.Started is null ? "Stop the voluntary sprint without changing the task or break." :
            "Sprint time is paused during your break. Click to cancel the sprint, or end the break to resume.") :
            finished ? "Dismiss the elapsed sprint." : "Start a voluntary two-minute sprint in the current tool.";
        FocusDeskTab.ToolTip = running ? "Sprint remaining: " + ClockText(sprint.Remaining(elapsed)) +
            (breaks.Started is null ? "" : " (paused on break)") : finished ? "Optional sprint elapsed." : "Quiet work surface and optional short focus intervals.";
    }

    /// <summary>Starts, stops or dismisses a voluntary sprint from the current workspace view.</summary>
    private void QuickSprint_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null)
            return;
        if (sprint.Deadline is not null)
            sprint.Clear();
        else if (breaks.Started is null)
            sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), 2);
        RefreshSessionIndicators();
    }

    /// <summary>Accepts a due check-in without opening a dialog.</summary>
    private void QuickCheckIn_Click(object sender, RoutedEventArgs e) => AcknowledgeDeskCheckIn(false);

    /// <summary>Defers a due check-in without opening a dialog.</summary>
    private void SnoozeCheckIn_Click(object sender, RoutedEventArgs e) => AcknowledgeDeskCheckIn(true);

    /// <summary>Acknowledges or defers a due check-in without changing progress or other session settings.</summary>
    /// <param name="defer">Whether to defer for five minutes instead of the configured interval.</param>
    private void AcknowledgeDeskCheckIn(bool defer)
    {
        if (activeTask is null || progress.CheckInMinutes <= 0 || progress.IsComplete || breaks.Started is not null)
            return;
        TimeSpan elapsed = session.Elapsed;
        if (nextCheckIn is not TimeSpan deadline || elapsed < deadline)
            return;
        nextCheckIn = elapsed + TimeSpan.FromMinutes(defer ? 5 : progress.CheckInMinutes);
        RefreshSessionIndicators();
    }

    /// <summary>Returns to the current task overview without changing the session.</summary>
    private void SessionHome_Click(object sender, RoutedEventArgs e) => ShowSessionLanding();

    /// <summary>Finds the exact surviving loaded or retained resource that the dashboard can resume.</summary>
    private Button? DashboardResumeTarget()
    {
        if (closing || activeTask is null) return null;
        var loaded = tabs.Values.FirstOrDefault(entry => ReferenceEquals(entry.View, lastTool)).Button;
        if (loaded is not null && WhitelistIcons.Children.Contains(loaded)) return loaded;
        return retainedResumeButton is { } saved && WhitelistIcons.Children.Contains(saved) &&
            retainedTabs.TryGetValue(saved, out var descriptor) && descriptor.Open ? saved : null;
    }

    /// <summary>Displays the current exact resume identity, without opening or loading a resource.</summary>
    private void UpdateDashboardResume(Button button)
    {
        var target = DashboardResumeTarget();
        button.Visibility = target is null ? Visibility.Collapsed : Visibility.Visible;
        if (target is null) return;
        string name = System.Windows.Automation.AutomationProperties.GetName(target);
        button.Content = "Resume: " + name;
        button.ToolTip = name + " · " + target.ToolTip;
    }

    /// <summary>Resumes only the surviving selected resource through its ordinary click lifecycle.</summary>
    private void ResumeDashboardTool()
    {
        if (DashboardResumeTarget() is { } target)
            target.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, target));
    }

    /// <summary>Finds the most recently viewed tool other than the current view.</summary>
    /// <returns>A still-cached tool, or null if no alternative remains.</returns>
    private UserControl? PreviousTool() => toolRecency.FirstOrDefault(tool =>
        !ReferenceEquals(tool, MainContentFrame.Content) && tabs.Values.Any(entry => ReferenceEquals(entry.View, tool)));

    /// <summary>Switches to the previous cached tool through the ordinary release-aware navigation path.</summary>
    private void PreviousTool_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is not null && PreviousTool() is { } previous)
            ShowView(previous);
    }

    /// <summary>Removes a closed tool from session-local navigation and retains a valid resume target.</summary>
    /// <param name="view">Closed cached view.</param>
    private void ForgetTool(UserControl view)
    {
        toolRecency.Remove(view);
        if (ReferenceEquals(lastTool, view))
            lastTool = toolRecency.FirstOrDefault(tool => tabs.Values.Any(entry => ReferenceEquals(entry.View, tool)));
    }

    /// <summary>Returns to a surviving cached tool or the task overview after closing the active tab.</summary>
    private void ReturnAfterClose()
    {
        if (lastTool is not null && tabs.Values.Any(entry => ReferenceEquals(entry.View, lastTool)))
            ShowView(lastTool);
        else if (activeTask is not null)
            ShowSessionLanding();
        else
            ShowSelector();
    }

    /// <summary>Edits only the immediate objective, preserving goals, reminders and checklist state.</summary>
    private void EditNextAction_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null)
            return;
        var dialog = new Window { Title = "Next action", Width = 480, MinWidth = 320,
            SizeToContent = SizeToContent.Height, MaxHeight = SystemParameters.WorkArea.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false };
        var heading = WorkspaceDialog.Heading("Next action", "Edit");
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "What is the next concrete thing you want to do? Leave blank to use the next unchecked checklist step.", TextWrapping = TextWrapping.Wrap });
        var input = new TextBox { Text = progress.NextAction, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true,
            MinHeight = 64, MaxHeight = 160, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 8, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(input, "Immediate objective");
        panel.Children.Add(input);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var save = new Button { Content = "Apply", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        WorkspaceIcons.SetGlyph(save, "Check");
        save.Click += (_, _) => dialog.DialogResult = true;
        actions.Children.Add(save);
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        actions.Children.Add(cancel);
        dialog.Content = WorkspaceDialog.Form(heading, panel, actions);
        dialog.Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
        if (WorkspaceDialog.Show(dialog, this) != true)
            return;
        progress = progress with { NextAction = input.Text.Trim() };
        SaveTaskCheckpoint();
        SaveHistoryCheckpoint();
        RefreshSessionIndicators();
    }

    /// <summary>Offers a brief reorientation without restarting the task, changing restrictions or forcing a break to end.</summary>
    private void Refocus_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null)
            return;
        string next = string.IsNullOrWhiteSpace(progress.NextAction)
            ? companion.Steps.FirstOrDefault(step => !step.Completed)?.Text ?? "Choose one small action."
            : progress.NextAction;
        string message = Personalize(activeTask.TaskName) + "\n\nNext: " + next +
            (breaks.Started is not null ? "\n\nYour voluntary break remains active until you resume." : "");
        // If already working in a tool, the visible next-action strip is sufficient; avoid a modal that releases virtual alignment.
        if (lastTool is not null && ReferenceEquals(MainContentFrame.Content, lastTool))
        {
            Status.Text = "Return to your task. Your current objective is available in the next-action strip or Focus Tools.";
            return;
        }
        if (!FocusDialog.Confirm(this, message, "Return to your task"))
            return;
        if (lastTool is not null && tabs.Values.Any(entry => ReferenceEquals(entry.View, lastTool)))
            ShowView(lastTool);
        else
            ShowSessionLanding();
    }

    /// <summary>Displays recorded goal and checklist progress independently of actual activity.</summary>
    private void RefreshProgressStrip()
    {
        int steps = companion.Steps.Length;
        bool hasGoal = progress.Target > 0;
        ProgressStrip.Visibility = workspacePreferences.ShowProgressStrip && activeTask is not null &&
            (hasGoal || steps > 0) ? Visibility.Visible : Visibility.Collapsed;
        var labels = new List<string>();
        if (hasGoal)
            labels.Add($"Goal: {progress.Completed}/{progress.Target} {progress.Unit}".TrimEnd());
        if (steps > 0)
            labels.Add($"Checklist: {companion.CompletedSteps}/{steps}");
        ProgressStripLabel.Text = string.Join("  ·  ", labels);
        ProgressStripBar.Value = hasGoal ? Math.Clamp(100.0 * progress.Completed / progress.Target, 0, 100) :
            steps > 0 ? 100.0 * companion.CompletedSteps / steps : 0;
        ProgressStripBar.ToolTip = hasGoal ? "Recorded numerical goal" : "Recorded checklist progress";
    }

    /// <summary>Changes presentation only, retaining task instructions, toolbar and recovery.</summary>
    private void ApplyCompactLayout()
    {
        bool compact = compactView;
        CompactButton.Content = compact ? "Full view" : "Compact view";
        InstructionsTitle.FontSize = compact ? Math.Min(22, workspacePreferences.HeadingSize) : workspacePreferences.HeadingSize;
        FitInstructionText(compact);
        ToolbarHelper.Visibility = !compact && workspacePreferences.ShowHelper ? Visibility.Visible : Visibility.Collapsed;
        ApplyDensityLayout(compact);
        RefreshHistoryVisibility();
        NextActionText.TextWrapping = compact ? TextWrapping.NoWrap : TextWrapping.Wrap;
        NextActionText.TextTrimming = compact ? TextTrimming.CharacterEllipsis : TextTrimming.None;
        Status.TextWrapping = compact ? TextWrapping.NoWrap : TextWrapping.Wrap;
        Status.TextTrimming = compact ? TextTrimming.CharacterEllipsis : TextTrimming.None;
    }

    /// <summary>Suppresses the redundant footer history shortcut consistently in compact mode, retaining errors and access through Configuration.</summary>
    private void RefreshHistoryVisibility() => HistoryButton.Visibility = compactView && historyError is null ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>Fits the personalized instructions to the actual layout width using WPF text metrics.</summary>
    /// <param name="compact">Whether the compact presentation is active.</param>
    private void FitInstructionText(bool compact)
    {
        double width = InstructionsTextBlock.ActualWidth;
        var typeface = new Typeface(InstructionsTextBlock.FontFamily, InstructionsTextBlock.FontStyle,
            InstructionsTextBlock.FontWeight, InstructionsTextBlock.FontStretch);
        double dpi = VisualTreeHelper.GetDpi(InstructionsTextBlock).PixelsPerDip;
        bool Fits(int size)
        {
            if (width <= 0 || string.IsNullOrEmpty(InstructionsTextBlock.Text))
                return true;
            var measured = new FormattedText(InstructionsTextBlock.Text,
                InstructionsTextBlock.Language.GetEquivalentCulture(), InstructionsTextBlock.FlowDirection,
                typeface, size, Brushes.Black, dpi);
            return measured.WidthIncludingTrailingWhitespace <= Math.Max(0, width - 2);
        }

        int fitted = workspacePreferences.FitInstructionSize(compact, Fits);
        if (InstructionsTextBlock.FontSize != fitted)
            InstructionsTextBlock.FontSize = fitted;
    }

    /// <summary>Offers a manual return to the intended workspace size without overriding ordinary Windows window-state changes.</summary>
    private void UpdateFullscreenAction()
    {
        RestoreFullscreenButton.Visibility = WindowState == WindowState.Normal ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Returns to fullscreen only on explicit request; preserves the current task and tools.</summary>
    private void RestoreFullscreen_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Maximized;
    }

    /// <summary>Toggles a reversible compact layout without unloading the active view.</summary>
    private void Compact_Click(object sender, RoutedEventArgs e)
    {
        compactView = !compactView;
        ApplyCompactLayout();
    }

    /// <summary>Applies presentation choices without recreating any task views.</summary>
    private void ApplyWorkspacePreferences()
    {
        ApplyWorkspaceZoom();
        InstructionsTitle.FontSize = workspacePreferences.HeadingSize;
        ToolbarHelper.FontSize = workspacePreferences.DetailSize;
        NextActionText.FontSize = workspacePreferences.DetailSize;
        ProgressStripLabel.FontSize = workspacePreferences.DetailSize;
        Resources["WorkspaceTabFontSize"] = (double)workspacePreferences.ToolbarTextSize;
        Resources["WorkspaceTabPadding"] = new Thickness(workspacePreferences.TabSpacing, workspacePreferences.TabVerticalSpacing, workspacePreferences.TabSpacing, workspacePreferences.TabVerticalSpacing);
        Resources["WorkspaceTabHeight"] = (double)Math.Max(30, workspacePreferences.IconSize + 2 * workspacePreferences.TabVerticalSpacing + 2);
        Resources["WorkspaceIconSize"] = (double)workspacePreferences.IconSize;
        Resources["WorkspaceIconVisibility"] = workspacePreferences.ShowIcons ? Visibility.Visible : Visibility.Collapsed;
        FocusReminderStrip.SetValue(System.Windows.Documents.TextElement.FontSizeProperty, (double)Math.Max(14, workspacePreferences.FooterSize));
        FooterEmergency.FontSize = workspacePreferences.FooterSize;
        Status.FontSize = workspacePreferences.FooterSize;
        foreach (var child in FooterActions.Children)
        {
            if (child is Control control) control.FontSize = workspacePreferences.FooterSize;
            else if (child is TextBlock text) text.FontSize = workspacePreferences.FooterSize;
        }
        RefreshWorkspacePalette();
        ApplyNotebookFontSize();
        ApplyNotebookSpellCheck();
        MainContentFrame.Margin = new Thickness(workspacePreferences.ContentMargin);
        ToolbarHelper.Visibility = workspacePreferences.ShowHelper ? Visibility.Visible : Visibility.Collapsed;
        SessionTime.Visibility = workspacePreferences.ShowClock ? Visibility.Visible : Visibility.Collapsed;
        ApplyCompactLayout();
        ApplyCommunicationPreferences();
        RefreshSessionIndicators();
    }

    /// <summary>Scales application-owned layout rather than changing Windows DPI or foreign window content.</summary>
    private void ApplyWorkspaceZoom()
    {
        int zoom = workspacePreferences.WorkspaceZoom;
        double factor = workspacePreferences.WorkspaceZoomFactor;
        Resources["WorkspaceZoomFactor"] = factor;
        if (WorkspaceRoot.LayoutTransform is not ScaleTransform existing || existing.ScaleX != factor || existing.ScaleY != factor)
            WorkspaceRoot.LayoutTransform = new ScaleTransform(factor, factor);
        WorkspaceZoomResetButton.Content = $"UI {zoom}%";
        WorkspaceZoomOutButton.IsEnabled = zoom > WorkspacePreferences.MinimumWorkspaceZoom;
        WorkspaceZoomInButton.IsEnabled = zoom < WorkspacePreferences.MaximumWorkspaceZoom;
        WorkspaceZoomResetButton.IsEnabled = zoom != 100;
        ApplyPinnedLayout();
        ApplyResponsiveFooter();
    }

    /// <summary>Persists global workspace zoom without changing the active task, tool or restrictions.</summary>
    private void WorkspaceZoom_Click(object sender, RoutedEventArgs e)
    {
        if (closing || sender is not Button { Tag: string action }) return;
        int zoom = WorkspacePreferences.ZoomStep(workspacePreferences.WorkspaceZoom, action,
            WorkspacePreferences.MinimumWorkspaceZoom, WorkspacePreferences.MaximumWorkspaceZoom, 5);
        if (zoom == workspacePreferences.WorkspaceZoom) return;
        var updated = workspacePreferences with { WorkspaceZoom = zoom };
        try
        {
            focusStore.SaveWorkspacePreferences(updated);
            workspacePreferences = updated;
            ApplyWorkspaceZoom();
            AnnounceStatus(StatusAnnouncementKind.SavedState, "Workspace zoom saved.");
        }
        catch (Exception exception)
        {
            Status.Text = "Could not save workspace zoom: " + exception.Message;
            AnnounceStatus(StatusAnnouncementKind.Error, "Workspace zoom could not be saved.");
        }
    }

    /// <summary>Edits and saves local presentation preferences.</summary>
    private void WorkspaceSettings_Click(object sender, RoutedEventArgs e) => OpenWorkspaceSettings(WorkspaceSettingsPage.Theme);

    /// <summary>Opens visual comfort directly, without changing the session or tool state.</summary>
    private void WorkspaceComfort_Click(object sender, RoutedEventArgs e) => OpenWorkspaceSettings(WorkspaceSettingsPage.Comfort);

    /// <summary>Opens a small menu with an explicit off action and direct access to visual comfort settings.</summary>
    private void Comfort_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = ComfortButton };
        foreach (string mode in new[] { "Off", "Reading tint", "Blue light reduction" })
        {
            var item = new MenuItem { Header = mode, IsChecked = workspacePreferences.ComfortMode == mode, IsCheckable = true };
            item.Click += (_, _) =>
            {
                var updated = workspacePreferences with { ComfortMode = mode };
                // Off must work even when storage is unavailable; report the persistence failure separately.
                workspacePreferences = updated;
                RefreshWorkspacePalette();
                try { focusStore.SaveWorkspacePreferences(updated); }
                catch (Exception exception) { Status.Text = "Visual comfort changed for this run; could not save: " + exception.Message; }
            };
            menu.Items.Add(item);
        }
        menu.Items.Add(new Separator());
        var settings = new MenuItem { Header = "Adjust strength and color…" };
        WorkspaceIcons.SetGlyph(settings, "Settings");
        settings.Click += (_, _) => OpenWorkspaceSettings(WorkspaceSettingsPage.Comfort);
        menu.Items.Add(settings);
        menu.IsOpen = true;
    }

    /// <summary>Opens the sizing section of workspace settings.</summary>
    private void WorkspaceSizing_Click(object sender, RoutedEventArgs e) => OpenWorkspaceSettings(WorkspaceSettingsPage.Sizing);

    /// <summary>Opens the independent typography section of workspace settings.</summary>
    private void WorkspaceTypography_Click(object sender, RoutedEventArgs e) => OpenWorkspaceSettings(WorkspaceSettingsPage.Typography);

    /// <summary>Opens the independent notebook section of workspace settings.</summary>
    private void WorkspaceNotebook_Click(object sender, RoutedEventArgs e) => OpenWorkspaceSettings(WorkspaceSettingsPage.Notebook);

    /// <summary>Opens the visibility section of workspace settings.</summary>
    private void WorkspaceVisibility_Click(object sender, RoutedEventArgs e) => OpenWorkspaceSettings(WorkspaceSettingsPage.Visibility);

    /// <summary>Opens the session behavior section of workspace settings.</summary>
    private void WorkspaceBehavior_Click(object sender, RoutedEventArgs e) => OpenWorkspaceSettings(WorkspaceSettingsPage.Behavior);

    /// <summary>Opens a requested settings section while retaining a single validated preferences model.</summary>
    /// <param name="page">Initially selected settings section.</param>
    private void OpenWorkspaceSettings(WorkspaceSettingsPage page)
    {
        var dialog = new WorkspacePreferencesWindow(workspacePreferences, page, compactView) { Owner = this };
        if (WorkspaceDialog.Show(dialog, this) != true) return;
        try
        {
            focusStore.SaveWorkspacePreferences(dialog.Result);
            workspacePreferences = dialog.Result;
            compactView = dialog.CompactViewResult;
            ApplyWorkspacePreferences();
            AnnounceStatus(StatusAnnouncementKind.SavedState, "Workspace settings saved.");
        }
        catch (Exception exception)
        {
            Status.Text = "Could not save workspace settings: " + exception.Message;
            AnnounceStatus(StatusAnnouncementKind.Error, "Workspace settings could not be saved.");
        }
    }

    /// <summary>Records a self-reported unit without opening the focus editor.</summary>
    private void QuickProgress_Click(object sender, RoutedEventArgs e) => AdjustQuickProgress(1);

    /// <summary>Corrects recorded progress by one unit without opening Focus Tools.</summary>
    private void QuickDecrement_Click(object sender, RoutedEventArgs e) => AdjustQuickProgress(-1);

    /// <summary>Updates the current count, reminders and opted-in history together.</summary>
    /// <param name="change">Signed change in completed units.</param>
    private void AdjustQuickProgress(int change)
    {
        if (activeTask is null || progress.Target <= 0)
            return;
        int count = FocusProgress.AdjustCount(progress.Completed, change);
        if (count == progress.Completed)
            return;
        Guid capturedSession = focusSessionId;
        var previous = progress;
        progress = progress with { Completed = count };
        var changed = progress;
        RecordTimeline($"Recorded goal: {count}/{progress.Target} {progress.Unit}");
        SaveTaskCheckpoint();
        nextCheckIn = progress.CheckInAfterEdit(previous, nextCheckIn, breaks.Started ?? session.Elapsed);
        SaveHistoryCheckpoint();
        RefreshSessionIndicators();
        OfferUndo("quick progress change", $"Progress changed to {count}/{changed.Target} {changed.Unit}.", "Undo progress change", () =>
        {
            if (activeTask is null || focusSessionId != capturedSession || progress != changed) return;
            progress = previous;
            RecordTimeline($"Restored goal: {previous.Completed}/{previous.Target} {previous.Unit}");
            nextCheckIn = progress.CheckInAfterEdit(changed, nextCheckIn, breaks.Started ?? session.Elapsed);
            SaveTaskCheckpoint();
            SaveHistoryCheckpoint();
            RefreshSessionIndicators();
        }, () => activeTask is not null && focusSessionId == capturedSession && progress == changed);
    }

    /// <summary>Completes the first unchecked checklist item.</summary>
    private void QuickStep_Click(object sender, RoutedEventArgs e)
    {
        int index = companion.NextStepIndex;
        if (activeTask is null || index < 0)
            return;
        Guid capturedSession = focusSessionId;
        companion = companion.SetStep(index, true);
        RecordTimeline($"Checklist: {companion.CompletedSteps}/{companion.Steps.Length} checked");
        undoStepIndex = index;
        SaveTaskCheckpoint();
        SaveHistoryCheckpoint();
        RefreshSessionIndicators();
        int stepIndex = index;
        OfferUndo("checklist step completion", "Checklist step completed.", "Undo checklist step",
            () => UndoStep_Click(this, new RoutedEventArgs()),
            () => activeTask is not null && focusSessionId == capturedSession && undoStepIndex == stepIndex &&
                stepIndex < companion.Steps.Length && companion.Steps[stepIndex].Completed);
    }

    /// <summary>Reverses the latest quick checklist completion.</summary>
    private void UndoStep_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null || undoStepIndex < 0 || undoStepIndex >= companion.Steps.Length)
            return;
        companion = companion.SetStep(undoStepIndex, false);
        RecordTimeline($"Checklist corrected: {companion.CompletedSteps}/{companion.Steps.Length} checked");
        undoStepIndex = -1;
        SaveTaskCheckpoint();
        SaveHistoryCheckpoint();
        RefreshSessionIndicators();
    }

    /// <summary>Whether the current view is a resource tool that can host the work notebook.</summary>
    private bool NotebookAvailable(object? view) => activeTask is not null && !closing && view is not null &&
        tabs.Values.Any(entry => ReferenceEquals(entry.View, view));

    /// <summary>Captures a thought without changing the active tool.</summary>
    private void ParkThought_Click(object sender, RoutedEventArgs e)
    {
        if (!NotebookAvailable(MainContentFrame.Content))
            return;
        if (NotebookPanel.Visibility == Visibility.Visible)
        {
            if (taskCheckpointPending)
                SaveTaskCheckpoint();
            restoreNotebookOnTool = false;
            HideNotebook();
        }
        else
        {
            OpenNotebook();
            RestoreNotebookSelection();
        }
        RefreshSessionIndicators();
    }

    /// <summary>Opens the retained notebook without moving focus away from a resource during a view switch.</summary>
    private void OpenNotebook()
    {
        SynchronizeNotebook();
        NotebookPanel.Visibility = Visibility.Visible;
        NotebookSplitter.Visibility = writingMode ? Visibility.Collapsed : Visibility.Visible;
        ResizeNotebook(notebookWidth);
        ApplyNotebookPaneLayout();
        RefreshPassageCommentMargin();
        ScheduleNotebookMinimapRefresh();
    }

    /// <summary>Resizes the sidebar within a bounded share of the available content width.</summary>
    /// <param name="width">Requested sidebar width in device-independent pixels.</param>
    private void ResizeNotebook(double width)
    {
        if (writingMode)
        {
            NotebookColumn.MinWidth = 0;
            NotebookColumn.MaxWidth = double.PositiveInfinity;
            NotebookColumn.Width = new GridLength(5, GridUnitType.Star);
            return;
        }
        var bounds = NotebookLayoutMath.Bounds(WorkspaceContent.ActualWidth);
        NotebookColumn.MinWidth = 0;
        NotebookColumn.MaxWidth = bounds.Maximum;
        NotebookColumn.MinWidth = bounds.Minimum;
        NotebookColumn.Width = new GridLength(NotebookLayoutMath.Clamp(width, WorkspaceContent.ActualWidth));
    }

    /// <summary>Retains the notebook's preferred width while keeping space for the current tool.</summary>
    private void NotebookLayout_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged && NotebookPanel is not null && NotebookPanel.Visibility == Visibility.Visible)
            ResizeNotebook(notebookWidth);
    }

    /// <summary>Records the starting pointer and width without moving the current application.</summary>
    private void NotebookSplitter_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
    {
        notebookDragTarget = null;
        if (closing || NotebookPanel.Visibility != Visibility.Visible)
            return;
        notebookDragOrigin = Mouse.GetPosition(WorkspaceContent).X;
        notebookDragWidth = NotebookColumn.ActualWidth;
        notebookDragTarget = notebookDragWidth;
        NotebookResizeHint.Text = $"Width: {notebookDragWidth:0} DIP · release to apply";
        NotebookResizeHint.Visibility = Visibility.Visible;
    }

    /// <summary>Updates the requested width in stationary workspace coordinates, without a native overlay or relayout.</summary>
    private void NotebookSplitter_DragDelta(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
    {
        if (notebookDragTarget is null || closing || NotebookPanel.Visibility != Visibility.Visible)
            return;
        notebookDragTarget = NotebookLayoutMath.DragWidth(notebookDragWidth, notebookDragOrigin,
            Mouse.GetPosition(WorkspaceContent).X, WorkspaceContent.ActualWidth, notebookLayout.DockLeft);
        NotebookResizeHint.Text = $"Width: {notebookDragTarget.Value:0} DIP · release to apply";
    }

    /// <summary>Commits the requested pixel width once on release instead of reading stale WPF layout geometry.</summary>
    private void NotebookSplitter_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        double? requested = notebookDragTarget;
        notebookDragTarget = null;
        NotebookResizeHint.Visibility = Visibility.Collapsed;
        if (e.Canceled || closing || requested is null || NotebookPanel.Visibility != Visibility.Visible ||
            Math.Abs(requested.Value - notebookDragWidth) < 0.5)
            return;
        notebookWidth = NotebookLayoutMath.Clamp(requested.Value, WorkspaceContent.ActualWidth);
        ResizeNotebook(notebookWidth);
        PersistNotebookLayout(notebookLayout with { Width = Math.Clamp(notebookWidth, 220, 4096) });
    }

    /// <summary>Offers a keyboard alternative to dragging the notebook divider.</summary>
    private void NotebookSplitter_KeyDown(object sender, KeyEventArgs e)
    {
        if (closing || NotebookPanel.Visibility != Visibility.Visible || Keyboard.Modifiers != ModifierKeys.None ||
            e.Key is not (Key.Left or Key.Right))
            return;
        double current = NotebookColumn.Width.Value;
        notebookWidth = NotebookLayoutMath.Clamp(current + ((e.Key == Key.Left) != notebookLayout.DockLeft ? 24 : -24), WorkspaceContent.ActualWidth);
        ResizeNotebook(notebookWidth);
        PersistNotebookLayout(notebookLayout with { Width = Math.Clamp(notebookWidth, 220, 4096) });
        e.Handled = true;
    }

    /// <summary>Hides the notebook without modifying the accepted task text or the selected tool.</summary>
    private void HideNotebook()
    {
        if (writingMode) SetWritingMode(false);
        notebookDragTarget = null;
        NotebookResizeHint.Visibility = Visibility.Collapsed;
        CollapseNotebookStructurePanel();
        NotebookOutlinePanel.Visibility = Visibility.Collapsed;
        NotebookOutlineList.ItemsSource = null;
        NotebookPanel.Visibility = Visibility.Collapsed;
        ApplyNotebookFoldPresentation();
        NotebookSplitter.Visibility = Visibility.Collapsed;
        NotebookColumn.MinWidth = 0;
        NotebookColumn.Width = new GridLength(0);
    }

    /// <summary>Updates the editor from the authoritative task checkpoint without generating a new write.</summary>
    private void SynchronizeNotebook()
    {
        synchronizingNotebook = true;
        try
        {
            NotebookTask.Text = activeTask?.TaskName ?? "";
            RefreshNotebookPageList();
            string value = activeTask is null ? "" : CurrentNotebookPage().Text;
            if (NotebookText.Text != value)
                NotebookText.Text = value;
        }
        finally { synchronizingNotebook = false; }
        RefreshSecondaryNotebook();
        notebookAnalysisTimer.Stop();
        RefreshNotebookCounts();
        RefreshNotebookPreview();
        RefreshFormattedEditors();
        RefreshNotebookSpelling();
        RefreshNotebookMinimap(true);
        RefreshPassageCommentMargin();
        if (notebookFoldViewVisible) RefreshNotebookFoldView();
        else ApplyNotebookFoldPresentation();
        UpdateNotebookStatus();
    }

    /// <summary>Accepts notebook edits immediately in memory and schedules a bounded local save after typing stops.</summary>
    private void NotebookText_Changed(object sender, TextChangedEventArgs e)
    {
        if (synchronizingNotebook || closing || activeTask is null || NotebookPanel.Visibility != Visibility.Visible ||
            NotebookText.Text == CurrentNotebookPage().Text)
            return;
        CollapseNotebookStructurePanel();
        NotebookOutlinePanel.Visibility = Visibility.Collapsed;
        NotebookOutlineList.ItemsSource = null;
        companion = NotebookWorkspace.SetText(companion, notebookPageId, NotebookText.Text);
        MarkNotebookEdited();
        QueueNotebookAnalysis();
        UpdateNotebookStatus();
        if (notebookFoldViewVisible) RefreshNotebookFoldView();
    }

    /// <summary>Updates selected-text statistics without saving notes or recreating the preview.</summary>
    private void NotebookSelection_Changed(object sender, RoutedEventArgs e)
    {
        if (!synchronizingNotebook && !synchronizingSecondNotebook && !closing && activeTask is not null && sender == ActiveNotebookSource)
        {
            if (ActiveNotebookSource.Text.Length < 50000 && ActiveNotebookSource.SelectionLength < 50000 && !notebookAnalysisTimer.IsEnabled)
                RefreshNotebookCounts();
            else
                QueueNotebookAnalysis();
        }
    }

    /// <summary>Displays live total or selected/total counts, independently of checkpoint storage.</summary>
    private void RefreshNotebookCounts()
    {
        if (NotebookCounts is null || NotebookText is null || NotebookSecondText is null)
            return;
        try
        {
            NotebookActivePaneLabel.Text = splitNotebook ? "Tools: " + ActiveNotebookPage().Title + NotebookPaneLabel() : "";
            string source = ActiveNotebookSource.Text;
            if (!string.Equals(notebookCountSource, source, StringComparison.Ordinal))
            {
                notebookTotalCounts = NotebookMarkup.CountText(source);
                notebookCountSource = source;
            }
            var total = notebookTotalCounts;
            RefreshReadingLink();
            RefreshNotebookWritingTarget(source, total);
            string tooltip = $"Whole note: {total.Words:N0} words · {total.Characters:N0} characters ({total.NonWhitespaceCharacters:N0} excluding whitespace) · {total.Paragraphs:N0} paragraphs.";
            if (ActiveNotebookSource.SelectionLength > 0)
            {
                var selected = NotebookMarkup.CountText(ActiveNotebookSource.SelectedText);
                NotebookCounts.Text = $"{selected.Words:N0}/{total.Words:N0} words · {selected.Characters:N0}/{total.Characters:N0} chars · {selected.Paragraphs:N0}/{total.Paragraphs:N0} paragraphs";
                tooltip += $"\nSelection: {selected.Words:N0} words · {selected.Characters:N0} characters ({selected.NonWhitespaceCharacters:N0} excluding whitespace) · {selected.Paragraphs:N0} paragraphs.";
            }
            else
                NotebookCounts.Text = $"{total.Words:N0} words · {total.Characters:N0} chars · {total.Paragraphs:N0} paragraphs";
            var sourceEditor = ActiveNotebookSource;
            int line = sourceEditor.GetLineIndexFromCharacterIndex(sourceEditor.CaretIndex);
            if (line >= 0 && sourceEditor.GetCharacterIndexFromLineIndex(line) is int first && first >= 0)
                tooltip += $"\nSource caret: visual line {line + 1:N0}, column {sourceEditor.CaretIndex - first + 1:N0}.";
            NotebookCounts.ToolTip = tooltip + "\nCounts use raw Markdown source. Characters include formatting and whitespace, with combined Unicode characters counted as one. Paragraphs are parsed prose blocks (including lists and quotes, excluding headings, code and tables). Selection is parsed independently.";
        }
        catch (Exception exception)
        {
            NotebookCounts.Text = "Text counts unavailable.";
            if (NotebookWritingTargetStatus is not null)
                NotebookWritingTargetStatus.Visibility = Visibility.Collapsed;
            NotebookCounts.ToolTip = exception.Message;
        }
        RefreshNotebookReferenceBadges();
    }

    /// <summary>Shows or hides notebook search without changing the selected resource.</summary>
    private void NotebookFind_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null || closing)
            return;
        if (NotebookSearchPanel.Visibility == Visibility.Visible)
        {
            NotebookSearchPanel.Visibility = Visibility.Collapsed;
            if (notebookFoldViewVisible) RefreshNotebookFoldView();
            RestoreNotebookSelection();
            return;
        }
        CollapseNotebookStructurePanel();
        NotebookOutlinePanel.Visibility = Visibility.Collapsed;
        NotebookSearchPanel.Visibility = Visibility.Visible;
        if (PrepareActiveSourceSelection() && ActiveNotebookSource.SelectedText.Length > 0 && !ActiveNotebookSource.SelectedText.Contains('\n'))
            NotebookSearchInput.Text = ActiveNotebookSource.SelectedText;
        if (notebookFoldViewVisible) RefreshNotebookFoldView();
        NotebookSearchStatus.Text = "";
        NotebookSearchInput.Focus();
        NotebookSearchInput.SelectAll();
    }

    private NotebookMarkdownParser.OutlineHeading[] outlineHeadings = Array.Empty<NotebookMarkdownParser.OutlineHeading>();
    private string outlineSource = "";
    private Guid outlinePage, outlineSession;

    /// <summary>Opens a searchable, bounded heading navigator for the current notebook pane.</summary>
    private void NotebookOutline_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null) return;
        if (NotebookOutlinePanel.Visibility == Visibility.Visible)
        {
            NotebookOutlinePanel.Visibility = Visibility.Collapsed;
            if (formattedNotebookTarget && ActiveNotebookRich.IsVisible) ActiveNotebookRich.Focus();
            else ActiveNotebookSource.Focus();
            return;
        }
        NotebookSearchPanel.Visibility = Visibility.Collapsed;
        NotebookOutlinePanel.Visibility = Visibility.Visible;
        try
        {
            outlineSource = ActiveNotebookSource.Text;
            outlinePage = ActiveNotebookPageId;
            outlineSession = focusSessionId;
            outlineHeadings = NotebookMarkdownParser.Outline(outlineSource);
            NotebookOutlineSearch.Clear();
            FilterNotebookOutline();
            int caret = ActiveNotebookSource.SelectionStart;
            var current = outlineHeadings.LastOrDefault(heading => NotebookMarkdownParser.OutlineLineOffset(outlineSource, heading.Line) <= caret);
            if (current is not null) { NotebookOutlineList.SelectedItem = current; NotebookOutlineList.ScrollIntoView(current); }
            NotebookOutlineSearch.Focus();
        }
        catch (Exception exception)
        {
            outlineHeadings = Array.Empty<NotebookMarkdownParser.OutlineHeading>();
            NotebookOutlineList.ItemsSource = null;
            NotebookOutlineStatus.Text = "Outline unavailable: " + exception.Message;
        }
    }

    /// <summary>Filters the existing heading snapshot while retaining the selected heading when possible.</summary>
    private void FilterNotebookOutline()
    {
        var previous = NotebookOutlineList.SelectedItem;
        var matches = NotebookMarkdownParser.FilterOutline(outlineHeadings, NotebookOutlineSearch.Text);
        NotebookOutlineList.ItemsSource = matches;
        NotebookOutlineList.SelectedItem = previous is NotebookMarkdownParser.OutlineHeading item && matches.Contains(item) ? item : matches.FirstOrDefault();
        NotebookOutlineStatus.Text = outlineHeadings.Length == 0 ? "No headings yet. Add a Markdown heading such as # Chapter." :
            $"{matches.Length} of {outlineHeadings.Length} headings · Enter or double-click to jump";
    }

    private void NotebookOutlineSearch_Changed(object sender, TextChangedEventArgs e)
    {
        if (NotebookOutlineList is not null && NotebookOutlinePanel.Visibility == Visibility.Visible) FilterNotebookOutline();
    }

    private void NotebookOutline_KeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.None) return;
        if (e.Key == Key.Escape) { NotebookOutline_Click(sender, e); e.Handled = true; }
        else if (e.Key == Key.Down && sender == NotebookOutlineSearch && NotebookOutlineList.Items.Count > 0)
        {
            NotebookOutlineList.Focus();
            if (NotebookOutlineList.SelectedIndex < 0) NotebookOutlineList.SelectedIndex = 0;
            NotebookOutlineList.ScrollIntoView(NotebookOutlineList.SelectedItem);
            if (NotebookOutlineList.ItemContainerGenerator.ContainerFromItem(NotebookOutlineList.SelectedItem) is ListBoxItem row) row.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter) { NotebookOutlineJump_Click(sender, e); e.Handled = true; }
    }

    private void NotebookOutline_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject hit && ItemsControl.ContainerFromElement(NotebookOutlineList, hit) is ListBoxItem)
            NotebookOutlineJump_Click(sender, e);
    }

    /// <summary>Jumps without changing editing mode or accepting a stale page snapshot.</summary>
    private void NotebookOutlineJump_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null || NotebookOutlineList.SelectedItem is not NotebookMarkdownParser.OutlineHeading heading)
            return;
        if (outlineSession != focusSessionId || outlinePage != ActiveNotebookPageId || outlineSource != ActiveNotebookSource.Text)
        { NotebookOutlinePanel.Visibility = Visibility.Collapsed; Status.Text = "Outline changed. Reopen it for the current page."; return; }
        int offset = NotebookMarkdownParser.OutlineLineOffset(outlineSource, heading.Line);
        NotebookOutlinePanel.Visibility = Visibility.Collapsed;
        if (formattedNotebookTarget && ActiveNotebookRich.IsVisible)
        {
            RefreshFormattedEditors();
            var rich = ActiveNotebookRich;
            var paragraph = rich.Document.Blocks.OfType<System.Windows.Documents.Paragraph>()
                .FirstOrDefault(block => block.Tag is NotebookHeadingAnchor anchor && anchor.Line == heading.Line);
            if (paragraph is not null)
            {
                RememberWritingPlace();
                var pointer = paragraph.ContentStart.GetInsertionPosition(System.Windows.Documents.LogicalDirection.Forward);
                rich.Selection.Select(pointer, pointer);
                rich.Focus();
                paragraph.BringIntoView();
                if (TryFormattedRange(rich, out int mapped, out _)) ActiveNotebookSource.Select(mapped, 0);
                return;
            }
            Status.Text = "Rendered heading unavailable; the outline did not change your editing mode.";
            return;
        }
        RememberWritingPlace();
        ActiveNotebookSource.Select(offset, 0);
        RestoreNotebookSelection();
        if (NotebookPreview.IsVisible)
        {
            RefreshNotebookPreview();
            NotebookPreview.Document?.Blocks.OfType<System.Windows.Documents.Paragraph>()
                .FirstOrDefault(block => block.Tag is NotebookHeadingAnchor anchor && anchor.Line == heading.Line)?.BringIntoView();
        }
    }

    /// <summary>Handles search-local Enter, Shift+Enter and Escape.</summary>
    private void NotebookSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            FindNotebookText(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            NotebookFind_Click(sender, e);
            e.Handled = true;
        }
    }

    /// <summary>Finds the preceding occurrence in the source.</summary>
    private void NotebookFindPrevious_Click(object sender, RoutedEventArgs e) => FindNotebookText(true);

    /// <summary>Finds the following occurrence in the source.</summary>
    private void NotebookFindNext_Click(object sender, RoutedEventArgs e) => FindNotebookText(false);

    /// <summary>Selects a case-insensitive literal match, wrapping once at the end of the note.</summary>
    private void FindNotebookText(bool previous)
    {
        if (closing || activeTask is null)
            return;
        string query = NotebookSearchInput.Text;
        if (string.IsNullOrEmpty(query))
        {
            NotebookSearchStatus.Text = "Enter text to find.";
            return;
        }
        int match = NotebookMarkup.Find(ActiveNotebookSource.Text, query, ActiveNotebookSource.SelectionStart, ActiveNotebookSource.SelectionLength, previous);
        if (match < 0)
        {
            NotebookSearchStatus.Text = "No matching text.";
            return;
        }
        RememberWritingPlace();
        ActiveNotebookSource.Select(match, query.Length);
        NotebookSearchStatus.Text = $"Match at line {ActiveNotebookSource.GetLineIndexFromCharacterIndex(match) + 1}.";
        RestoreNotebookSelection();
    }

    /// <summary>Applies native WPF spelling assistance to the source editor only.</summary>
    private void ApplyNotebookSpellCheck()
    {
        NotebookSpellCheckToggle.IsChecked = workspacePreferences.NotebookSpellCheck;
        try
        {
            NotebookText.SpellCheck.IsEnabled = false;
            NotebookSecondText.SpellCheck.IsEnabled = false;
            RefreshNotebookSpelling();
        }
        catch (Exception exception)
        {
            NotebookSpellCheckToggle.IsChecked = false;
            Status.Text = "Notebook spell checking unavailable: " + exception.Message;
        }
    }

    /// <summary>Persists a deliberate spelling-assistance change without editing notebook contents.</summary>
    private void NotebookSpellCheck_Click(object sender, RoutedEventArgs e)
    {
        if (closing)
            return;
        var updated = workspacePreferences with { NotebookSpellCheck = NotebookSpellCheckToggle.IsChecked == true };
        try
        {
            focusStore.SaveWorkspacePreferences(updated);
            workspacePreferences = updated;
        }
        catch (Exception exception)
        {
            Status.Text = "Could not save notebook spelling preference: " + exception.Message;
        }
        ApplyNotebookSpellCheck();
    }

    /// <summary>Applies independent notebook typography without recreating the source editor or preview document.</summary>
    private void ApplyNotebookFontSize()
    {
        int size = workspacePreferences.NotebookFontSize;
        System.Windows.Documents.TextElement.SetFontSize(NotebookPanel, workspacePreferences.NotebookChromeSize);
        NotebookText.FontSize = NotebookSecondText.FontSize = size;
        NotebookHeading.FontSize = Math.Max(18, workspacePreferences.NotebookChromeSize + 6);
        ApplyNotebookPreviewZoom();
        NotebookPlainPreview.IsChecked = workspacePreferences.PlainNotebookPreview;
        RefreshNotebookPreview();
        RefreshFormattedEditors();
        NotebookFontResetButton.Content = $"{size} DIP";
        NotebookSmallerButton.IsEnabled = size > WorkspacePreferences.MinimumNotebookFontSize;
        NotebookLargerButton.IsEnabled = size < WorkspacePreferences.MaximumNotebookFontSize;
        NotebookFontResetButton.IsEnabled = size != WorkspacePreferences.Default.NotebookFontSize;
    }

    /// <summary>Updates preview and formatted-editor scale without altering source text or the source font.</summary>
    private void ApplyNotebookPreviewZoom()
    {
        int zoom = workspacePreferences.NotebookPreviewZoom;
        NotebookPreview.Zoom = zoom;
        NotebookZoomResetButton.Content = $"{zoom}%";
        NotebookZoomOutButton.IsEnabled = zoom > WorkspacePreferences.MinimumNotebookPreviewZoom;
        NotebookZoomInButton.IsEnabled = zoom < WorkspacePreferences.MaximumNotebookPreviewZoom;
        NotebookZoomResetButton.IsEnabled = zoom != 100;
    }

    /// <summary>Persists independent rendered text zoom; no Markdown writes are performed.</summary>
    private void NotebookZoom_Click(object sender, RoutedEventArgs e)
    {
        if (closing || sender is not Button { Tag: string action }) return;
        int zoom = WorkspacePreferences.ZoomStep(workspacePreferences.NotebookPreviewZoom, action,
            WorkspacePreferences.MinimumNotebookPreviewZoom, WorkspacePreferences.MaximumNotebookPreviewZoom, 5);
        if (zoom == workspacePreferences.NotebookPreviewZoom) return;
        var updated = workspacePreferences with { NotebookPreviewZoom = zoom };
        try
        {
            focusStore.SaveWorkspacePreferences(updated);
            workspacePreferences = updated;
            ApplyNotebookPreviewZoom();
            RefreshFormattedEditors();
        }
        catch (Exception exception) { Status.Text = "Could not save rendered notebook zoom: " + exception.Message; }
    }

    /// <summary>Persists a notebook-only font adjustment without changing note text or other appearance settings.</summary>
    private void NotebookFont_Click(object sender, RoutedEventArgs e)
    {
        if (closing || sender is not Button { Tag: string action })
            return;
        int size = action switch
        {
            "smaller" => workspacePreferences.NotebookFontSize - 1,
            "larger" => workspacePreferences.NotebookFontSize + 1,
            "reset" => WorkspacePreferences.Default.NotebookFontSize,
            _ => workspacePreferences.NotebookFontSize
        };
        size = Math.Clamp(size, WorkspacePreferences.MinimumNotebookFontSize, WorkspacePreferences.MaximumNotebookFontSize);
        if (size == workspacePreferences.NotebookFontSize)
            return;
        var updated = workspacePreferences with { NotebookFontSize = size };
        try
        {
            focusStore.SaveWorkspacePreferences(updated);
            workspacePreferences = updated;
            ApplyNotebookFontSize();
        }
        catch (Exception exception) { Status.Text = "Could not save notebook font size: " + exception.Message; }
    }

    /// <summary>Persists a notebook-only reading-font preference without replacing notes or theme fonts.</summary>
    private void NotebookPlainPreview_Click(object sender, RoutedEventArgs e)
    {
        if (closing) return;
        var updated = workspacePreferences with { PlainNotebookPreview = NotebookPlainPreview.IsChecked == true };
        try
        {
            focusStore.SaveWorkspacePreferences(updated);
            workspacePreferences = updated;
            ApplyNotebookFontSize();
        }
        catch (Exception exception)
        {
            NotebookPlainPreview.IsChecked = workspacePreferences.PlainNotebookPreview;
            Status.Text = "Could not save preview preference: " + exception.Message;
        }
    }

    /// <summary>Shows the editable Markdown and its local formatted preview together.</summary>
    private void NotebookMode_Click(object sender, RoutedEventArgs e)
    {
        if (NotebookPreviewMode.IsChecked == true)
        {
            splitNotebook = false;
            SetNotebookTarget(false, false);
        }
        ApplyNotebookPaneLayout();
    }

    /// <summary>Formats the current selection without converting or replacing unrelated Markdown.</summary>
    private void NotebookFormat_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null || closing || sender is not Button { Tag: string operation })
            return;
        ApplyNotebookFormat(operation);
    }

    /// <summary>Applies shared Markdown formatting to the active verified source selection.</summary>
    private void ApplyNotebookFormat(string operation)
    {
        if (closing || activeTask is null || !PrepareActiveSourceSelection()) return;
        WorkspaceTextEditors.Format(ActiveNotebookSource, operation);
        RestoreNotebookSelection();
    }

    /// <summary>Renders accepted notes without executing markup or loading resources.</summary>
    private void RefreshNotebookPreview()
    {
        if (NotebookPreviewMode.IsChecked != true || NotebookRichMode.IsChecked == true)
            return;
        try
        {
            string source = NotebookText.Text;
            var typography = workspacePreferences.NotebookRenderTypography(EffectiveTypography);
            if (previewSource == source && previewTypography == typography)
                return;
            double offset = NotebookScrollSurface(NotebookPreview)?.VerticalOffset ?? 0;
            bool samePage = previewSource is not null;
            SuppressNotebookScrollSync();
            NotebookPreview.Document = NotebookMarkdown.Render(source, typography);
            previewSource = source;
            previewTypography = typography;
            NotebookPreview.UpdateLayout();
            if (NotebookScrollSurface(NotebookPreview) is { } scroll)
            {
                var sourceScroll = NotebookScrollSurface(NotebookText);
                double next = notebookLayout.SyncScroll && sourceScroll is not null
                    ? NotebookLayoutMath.ScrollOffset(NotebookLayoutMath.ScrollFraction(sourceScroll.VerticalOffset, sourceScroll.ScrollableHeight), scroll.ScrollableHeight)
                    : Math.Clamp(samePage ? offset : 0, 0, Math.Max(0, scroll.ScrollableHeight));
                scroll.ScrollToVerticalOffset(next);
            }
        }
        catch (Exception exception)
        {
            previewSource = null;
            NotebookPreview.Document = new System.Windows.Documents.FlowDocument(
                new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("Preview unavailable: " + exception.Message)));
        }
    }

    /// <summary>Displays pending or failed local writes without implying that task completion is required.</summary>
    private void UpdateNotebookStatus()
    {
        if (NotebookStatus is null)
            return;
        string status = pendingCheckpointWrite is not null ? "Saving locally…" :
            taskCheckpointError is not null ? taskCheckpointError + " Retry with Save now or copy the active text." :
            taskCheckpointPending ? "Changes pending…" :
            notebookAcknowledgment is { } saved && saved.Session == focusSessionId && saved.Generation == notebookEditGeneration
                ? $"Saved locally · {saved.At:yyyy-MM-dd HH:mm:ss}" : "No save confirmed this session.";
        if (NotebookStatus.Text != status)
            NotebookStatus.Text = status;
        NotebookStatus.ToolTip = taskCheckpointError ?? "Accepted text is saved after a short typing pause. Recovery versions are stored incrementally.";
    }

    /// <summary>Retries or completes an accepted notebook checkpoint immediately.</summary>
    private void NotebookSave_Click(object sender, RoutedEventArgs e) => BeginNotebookAutosave(force: true);

    /// <summary>Copies notebook text only on explicit request.</summary>
    private void NotebookCopy_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(ActiveNotebookSource.Text); Status.Text = "Active text copied."; }
        catch (Exception exception) { Status.Text = "Could not copy notebook: " + exception.Message; }
    }

    /// <summary>Appends a work note to the notebook, not the parking lot.</summary>
    private void QuickCapture_Click(object sender, RoutedEventArgs e) => CaptureThought(false);

    /// <summary>Opens the separate parking lot editor without switching the selected resource.</summary>
    private void OpenParkingLot_Click(object sender, RoutedEventArgs e) => OpenFocusTools(FocusToolsPage.ParkingLot);

    /// <summary>Captures an explicitly supplied distraction as a later item.</summary>
    private void ParkDistraction_Click(object sender, RoutedEventArgs e) => CaptureThought(true);

    /// <summary>Captures a thought without changing task navigation.</summary>
    private void CaptureThought(bool distraction)
    {
        if (activeTask is null || closing)
            return;
        Guid capturedSession = focusSessionId;
        string title = distraction ? "Park distraction" : "Add notebook note";
        var dialog = new Window { Owner = this, Title = title, Width = 760, Height = 480, MinWidth = 320, MinHeight = 280,
            MaxHeight = SystemParameters.WorkArea.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false };
        var heading = WorkspaceDialog.Heading(title, "Note", distraction ?
            "Capture a Later item in your separate parking lot. No activity is tracked." :
            "Append Markdown to the active work notebook page.");
        var editor = CreateDraftEditor("", distraction ? "Distraction to park" : "Work note to add");
        var note = editor.Source;
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var save = new Button { Content = distraction ? "Park and return" : "Add note and return", Margin = new Thickness(0, 8, 8, 0), Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(save, "Note");
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(note.Text))
            {
                status.Text = "Enter a thought first.";
                return;
            }
            try
            {
                if (closing || activeTask is null || focusSessionId != capturedSession)
                {
                    dialog.DialogResult = false;
                    return;
                }
                if (distraction)
                    companion = companion with { Parked = NotebookMarkup.AppendDraft(companion.Parked, NotebookMarkup.DistractionMarkdown(note.Text)) };
                else
                {
                    string existing = ActiveNotebookPage().Text;
                    companion = NotebookWorkspace.SetText(companion, ActiveNotebookPageId, NotebookMarkup.AppendDraft(existing, note.Text));
                }
                SaveTaskCheckpoint();
                SynchronizeNotebook();
                dialog.DialogResult = true;
            }
            catch (ArgumentException exception) { status.Text = exception.Message; }
        };
        actions.Children.Add(save);
        var cancel = new Button { Content = "Cancel", IsCancel = true, Margin = new Thickness(0, 8, 0, 0) };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        actions.Children.Add(cancel);
        var footer = new StackPanel();
        footer.Children.Add(status);
        footer.Children.Add(actions);
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(editor, 6));
        dialog.Content = root;
        dialog.Loaded += (_, _) => note.Focus();
        WorkspaceDialog.Show(dialog, this);
        RefreshSessionIndicators();
    }

    /// <summary>Edits the current session's optional goal and check-in preference.</summary>
    private void Progress_Click(object sender, RoutedEventArgs e) => OpenFocusTools(FocusToolsPage.Progress, acknowledgeDue: true);

    /// <summary>Opens a specific focus-tools section without resetting unrelated reminder deadlines.</summary>
    /// <param name="page">Section to open.</param>
    /// <param name="acknowledgeDue">Whether this entry point can acknowledge a currently due check-in on Save.</param>
    private void OpenFocusTools(FocusToolsPage page, bool acknowledgeDue = false)
    {
        if (activeTask is null)
            return;
        bool due = acknowledgeDue && breaks.Started is null && nextCheckIn is TimeSpan deadline && session.Elapsed >= deadline;
        if (taskCheckpointPending)
            SaveTaskCheckpoint();
        var previous = progress;
        Guid capturedSession = focusSessionId;
        var dialog = new FocusProgressWindow(activeTask.TaskName, progress, companion, focusStore, page, CreateDraftEditor) { Owner = this };
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || capturedSession != focusSessionId)
            return;
        progress = dialog.Result;
        bool wasRecording = companion.RecordHistory;
        bool intervalChanged = companion.WorkMinutes != dialog.CompanionResult.WorkMinutes;
        bool contentChanged = previous != progress || !companion.Steps.SequenceEqual(dialog.CompanionResult.Steps) ||
            companion.Parked != dialog.CompanionResult.Parked || companion.Notebook != dialog.CompanionResult.Notebook ||
            companion.DefinitionOfDone != dialog.CompanionResult.DefinitionOfDone;
        companion = dialog.CompanionResult;
        milestones.Reconcile(progress, companion);
        if (previous.Target != progress.Target)
            RecordTimeline(SessionPlanning.WorkloadTimeline(previous, progress));
        if (previous != progress || contentChanged)
            RecordTimeline($"Checkpoint updated · {progress.Completed}/{progress.Target} {progress.Unit} · {companion.CompletedSteps}/{companion.Steps.Length} checked");
        SynchronizeNotebook();
        undoStepIndex = -1;
        if (contentChanged || taskCheckpointPending)
            SaveTaskCheckpoint();
        if (intervalChanged && breaks.Started is null)
            breaks.Schedule(session.Elapsed, companion.WorkMinutes);
        nextCheckIn = progress.CheckInAfterEdit(previous, nextCheckIn, breaks.Started ?? session.Elapsed, due);
        if (companion.RecordHistory)
            SaveHistoryCheckpoint();
        else if (wasRecording)
            StopHistoryRecording();
        ReloadBreakSuggestions();
        RefreshSessionIndicators();
    }

    /// <summary>Session-only page identity and next action captured when starting a break.</summary>
    private (Guid Page, string Action)? breakContext;

    /// <summary>Temporary opt-out, cleared when the session ends.</summary>
    private bool dismissReturns;

    /// <summary>Hides the reminder without changing the current view or future break settings.</summary>
    private void ContinueReturn_Click(object sender, RoutedEventArgs e)
    {
        breakContext = null;
        BreakReturnCard.Visibility = Visibility.Collapsed;
    }

    /// <summary>Suppresses future cards for this session only.</summary>
    private void DismissReturn_Click(object sender, RoutedEventArgs e)
    {
        dismissReturns = true;
        ContinueReturn_Click(sender, e);
    }

    /// <summary>Opens only the remembered page, respecting split-pane ownership and deletion.</summary>
    private void ReturnPage_Click(object sender, RoutedEventArgs e)
    {
        if (breakContext is not { } saved || !NotebookAvailable(MainContentFrame.Content) ||
            !NotebookWorkspace.Pages(companion).Any(page => page.Id == saved.Page))
            return;
        bool secondary = splitNotebook && secondNotebookPageId == saved.Page;
        if (!secondary)
            notebookPageId = saved.Page;
        SetNotebookTarget(secondary, false);
        OpenNotebook();
        RestoreNotebookSelection();
        ContinueReturn_Click(sender, e);
        SaveTaskCheckpoint();
        RefreshSessionIndicators();
    }

    /// <summary>Updates the nonmodal reminder without opening tools or moving focus.</summary>
    private void RefreshBreakReturn()
    {
        if (!workspacePreferences.ShowBreakReturn || activeTask is null || closing)
            breakContext = null;
        if (breakContext is not { } saved || breaks.Started is not null)
        {
            BreakReturnCard.Visibility = Visibility.Collapsed;
            return;
        }
        BreakReturnCard.Visibility = Visibility.Visible;
        string? title = saved.Page == Guid.Empty ? "Notes" :
            companion.NotebookPages.FirstOrDefault(page => page.Id == saved.Page)?.Title;
        string action = string.IsNullOrWhiteSpace(saved.Action) ? "Welcome back" : "Before your break · " + saved.Action;
        ReturnAction.Text = action + " · " + (title ?? "Page unavailable");
        ReturnAction.ToolTip = ReturnAction.Text;
        ReturnPage.IsEnabled = title is not null && NotebookAvailable(MainContentFrame.Content);
        ReturnPage.ToolTip = title is null ? "The original page is no longer available." :
            ReturnPage.IsEnabled ? title : "Choose a task tool first to open " + title;
    }

    /// <summary>Starts or ends a voluntary break without altering the active view or exit rules.</summary>
    private void Break_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null)
            return;
        if (breaks.Started is not null)
        {
            TimeSpan pause = session.Elapsed - breaks.Started.Value;
            if (nextCheckIn is TimeSpan deadline)
                nextCheckIn = deadline + pause;
            breaks.Resume(session.Elapsed, companion.WorkMinutes);
            RecordTimeline("Break ended");
        }
        else
        {
            breakContext = workspacePreferences.ShowBreakReturn && !dismissReturns
                ? (ActiveNotebookPageId, companion.ResolveNextAction(progress.NextAction)) : null;
            breaks.Start(session.Elapsed, companion.BreakMinutes);
            RecordTimeline("Voluntary break started");
        }
        SaveHistoryCheckpoint();
        RefreshSessionIndicators();
    }

    /// <summary>Reviews history without unloading the current tool.</summary>
    private void History_Click(object sender, RoutedEventArgs e)
    {
        SaveHistoryCheckpoint();
        var dialog = new FocusHistoryWindow(focusStore, () => Snapshot(FocusSessionRecord.InProgress), () => historyError,
            StopHistoryRecording);
        WorkspaceDialog.Show(dialog, this);
        RefreshSessionIndicators();
    }

    /// <summary>Obtains the current process creation identity.</summary>
    /// <returns>UTC ticks, or zero if unavailable.</returns>
    private static long CurrentProcessStarted()
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            return process.StartTime.ToUniversalTime().Ticks;
        }
        catch (Exception exception)
        {
            Debug.WriteLine("History process identity: " + exception.Message);
            return 0;
        }
    }

    /// <summary>Creates a session summary only when recording is enabled.</summary>
    /// <param name="outcome">Checkpoint or final exit reason.</param>
    /// <returns>Opted-in summary or null.</returns>
    private FocusSessionRecord? Snapshot(string outcome)
    {
        if (activeTask is null || !companion.RecordHistory || focusSessionId == Guid.Empty)
            return null;
        TimeSpan elapsed = session.Elapsed;
        return new FocusSessionRecord(focusSessionId, activeTask.TaskName, focusSessionStarted,
            DateTimeOffset.Now, (long)elapsed.TotalSeconds, (long)breaks.TotalAt(elapsed).TotalSeconds,
            breaks.Count, progress.Unit, progress.Target, progress.Completed, companion.Steps.Length, companion.CompletedSteps, outcome)
        {
            OwnerProcessId = Environment.ProcessId,
            OwnerStartedTicks = historyOwnerStarted
        };
    }

    /// <summary>Updates the current checkpoint and schedules the next periodic attempt.</summary>
    private void SaveHistoryCheckpoint()
    {
        if (activeTask is null || !companion.RecordHistory || closing)
            return;
        historyDue = session.Elapsed + TimeSpan.FromSeconds(30);
        historyError = RecordFocusSession(FocusSessionRecord.InProgress);
        RefreshHistoryIndicator();
    }

    /// <summary>Revokes current-session consent and removes its saved checkpoint.</summary>
    private void StopHistoryRecording()
    {
        companion = companion with { RecordHistory = false };
        historySaved = null;
        try
        {
            if (focusSessionId != Guid.Empty)
                focusStore.DeleteSession(focusSessionId);
            historyError = null;
        }
        catch (Exception exception)
        {
            historyError = "Recording stopped, but checkpoint deletion failed: " + exception.Message;
        }
        RefreshHistoryIndicator();
    }

    /// <summary>Shows history state and last successful write independently of the active view.</summary>
    private void RefreshHistoryIndicator()
    {
        HistoryButton.Content = historyError is not null ? "History: error" :
            activeTask is null ? "History…" : !companion.RecordHistory ? "History: off" :
            historySaved is null ? "History: pending" : "History: saved " + historySaved.Value.ToLocalTime().ToString("HH:mm:ss");
        HistoryButton.ToolTip = historyError ?? (companion.RecordHistory ?
            "Local history enabled. Autosaves every 30 seconds and on progress changes. Click to view." :
            "Recording is off for this session. Enable it under Focus tools > Breaks & history.");
    }

    /// <summary>Writes an opted-in summary without making storage success an exit condition.</summary>
    /// <param name="outcome">Checkpoint or final exit reason.</param>
    /// <returns>Storage error, or null.</returns>
    private string? RecordFocusSession(string outcome)
    {
        try
        {
            if (Snapshot(outcome) is { } record)
            {
                focusStore.Save(record);
                historySaved = record.Ended;
            }
            return null;
        }
        catch (Exception exception)
        {
            Debug.WriteLine("Focus history save: " + exception.Message);
            return "Could not save session history: " + exception.Message;
        }
    }

    /// <summary>Updates the workspace header colors when Windows high contrast changes.</summary>
    /// <param name="sender">System property notification source.</param>
    /// <param name="e">Changed property.</param>
    private void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SystemParameters.HighContrast))
            return;
        if (Dispatcher.CheckAccess())
            RefreshWorkspacePalette();
        else
            Dispatcher.BeginInvoke(new Action(RefreshWorkspacePalette));
    }

    /// <summary>Applies the accepted palette and its native Fluent control appearance, respecting high contrast.</summary>
    private void RefreshWorkspacePalette()
    {
        bool highContrast = SystemParameters.HighContrast;
        var palette = taskPalette?.Apply(workspacePreferences) ?? workspacePreferences;
        ApplyNativeAppearance(palette, highContrast);
        WorkspaceDesign.Apply(this);
        int strength = 0;
        if (!highContrast)
            palette = palette.ComfortPalette(out strength);
        ComfortButton.Content = workspacePreferences.ComfortMode == "Off" ? "Visual comfort…" :
            highContrast ? "Comfort (paused)…" : $"Comfort ({strength}%)…";
        ComfortButton.ToolTip = "Adjust or turn off the workspace-only reading tint / blue light reduction. Native applications and websites are not filtered.";
        SolidColorBrush Brush(string color) => new(Color.FromRgb(Convert.ToByte(color.Substring(1, 2), 16),
            Convert.ToByte(color.Substring(3, 2), 16), Convert.ToByte(color.Substring(5, 2), 16)));
        Resources["WorkspaceHeaderBrush"] = highContrast ? SystemColors.WindowBrush : Brush(palette.Background);
        Resources["WorkspaceToolbarBrush"] = highContrast ? SystemColors.WindowBrush : Brush(palette.Toolbar);
        Resources["WorkspaceTextBrush"] = highContrast ? SystemColors.WindowTextBrush : Brush(palette.TextColor);
        Resources["WorkspaceConfigurationBrush"] = highContrast ? SystemColors.WindowTextBrush : Brush(palette.Accent);
        Resources["WorkspaceSeparatorBrush"] = highContrast ? SystemColors.WindowTextBrush : Brush(palette.Separator);
        Resources["WorkspaceSelectionBrush"] = highContrast ? SystemColors.WindowBrush : Brush(palette.Selection);
        Resources["WorkspaceUnderlineBrush"] = highContrast ? SystemColors.WindowTextBrush : Brush(palette.Accent);
        // Keep notebook foreground and background paired with the same contrast-qualified surfaces.
        var paper = (Brush)Resources["WorkspaceHeaderBrush"];
        var ink = (Brush)Resources["WorkspaceTextBrush"];
        foreach (Control editor in new Control[] { NotebookText, NotebookSecondText, NotebookRichPrimary, NotebookRichSecond, NotebookPreview })
        {
            editor.Background = paper;
            editor.Foreground = ink;
        }
        // Source selection uses the same contrast-qualified accent/paper pair; formatted
        // selection is an overlay, so keep it translucent rather than obscuring its runs.
        foreach (TextBox editor in new[] { NotebookText, NotebookSecondText })
        {
            editor.SelectionBrush = highContrast ? SystemColors.HighlightBrush : Brush(palette.Accent);
            editor.SelectionTextBrush = highContrast ? SystemColors.HighlightTextBrush : paper;
        }
        foreach (RichTextBox editor in new[] { NotebookRichPrimary, NotebookRichSecond })
        {
            editor.SelectionBrush = highContrast ? SystemColors.HighlightBrush : Brush(palette.Accent);
            editor.SelectionOpacity = highContrast ? 0.4 : 0.25;
        }
        ApplyWorkspaceTypography(palette.EffectiveTypography);
    }

    /// <summary>Switches application-owned WPF controls together with the accepted palette.
    /// The documented .NET 10 Fluent theme API remains experimental; this opt-in is scoped to that API.
    /// Browser color preferences and foreign windows are deliberately independent.</summary>
    /// <param name="palette">Effective global or task colors.</param>
    /// <param name="highContrast">Whether Windows accessibility colors are active.</param>
    private static void ApplyNativeAppearance(WorkspacePreferences palette, bool highContrast)
    {
#pragma warning disable WPF0001 // Explicit opt-in to the .NET 10 Fluent theme API, already used by App.xaml.
        var mode = highContrast ? System.Windows.ThemeMode.System :
            palette.UsesLightControls ? System.Windows.ThemeMode.Light : System.Windows.ThemeMode.Dark;
        if (System.Windows.Application.Current is { } application && !application.ThemeMode.Equals(mode))
            application.ThemeMode = mode;
#pragma warning restore WPF0001
    }

    /// <summary>Effective fonts combine the task theme with global preferences, without changing font sizes.</summary>
    private WorkspaceTypography EffectiveTypography => (taskPalette?.Apply(workspacePreferences) ?? workspacePreferences).EffectiveTypography;

    /// <summary>Applies only presentation fonts, leaving hosted application and browser content untouched.</summary>
    private void ApplyWorkspaceTypography(WorkspaceTypography typography)
    {
        FontFamily = WorkspaceFonts.Resolve(typography.Interface);
        var heading = WorkspaceFonts.Resolve(typography.Heading);
        Resources["WorkspaceHeadingFont"] = heading;
        InstructionsTitle.FontFamily = heading;
        NotebookHeading.FontFamily = heading;
        var source = WorkspaceFonts.Resolve(typography.Source);
        NotebookText.FontFamily = NotebookSecondText.FontFamily = source;
        RefreshNotebookPreview();
        RefreshFormattedEditors();
        if (IsLoaded)
            FitInstructionText(compactView);
    }

    /// <summary>Loads configuration, retaining valid rows and showing errors.</summary>
    private void ReloadTasks()
    {
        try
        {
            if (!File.Exists(configPath))
            {
                tasks = FocusTasks.Parse(FocusTasks.Example).Tasks;
                Status.Text = "No Contexts.csv yet. Sample tasks are available; use Edit tasks to save your own.";
                return;
            }
            var result = FocusTasks.Parse(File.ReadAllText(configPath));
            tasks = result.Tasks;
            Status.Text = result.Problems.Count == 0 ? $"{tasks.Count} tasks available." : string.Join(" | ", result.Problems);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Status.Text = "Could not load tasks: " + exception.Message;
        }
    }

    /// <summary>Displays the task selector without disposing the current session's tabs.</summary>
    /// <param name="suggested">Optional agenda suggestion to preview before explicit task confirmation.</param>
    private void ShowSelector(FocusTask? suggested = null)
    {
        FocusTask? preferred = suggested ?? activeTask;
        if (preferred is null)
        {
            try { preferred = FocusTasks.PreferredTask(tasks, focusStore.LoadLastTask()); }
            catch (Exception exception) { Debug.WriteLine("Last task preference: " + exception.Message); }
        }
        var selector = new Choose_A_Task(tasks, preferred, activeName, activeTask?.TaskName);
        selector.OnTaskConfirmed += StartSession;
        selector.OnEditTasksRequested += () => EditTasks_Click(this, new RoutedEventArgs());
        selector.OnOverviewRequested += ShowAllTasksOverview;
        selector.OnTaskLibraryRequested += ShowTaskLibrary;
        ShowView(selector);
    }

    /// <summary>Collects a session intention and optional session plan before changing the active task.</summary>
    private bool TryPlanSession(FocusTask task, FocusTaskCheckpoint? retained, out string intention, out string stoppingPoint,
        out SessionPlan plannedPlan)
    {
        intention = stoppingPoint = "";
        plannedPlan = SessionPlan.Empty;
        string retainedDone = retained?.DefinitionOfDone ?? "";
        bool first = FocusCompanion.NeedsSeriesPlan(retainedDone);
        StudyPlan savedPlan = StudyPlan.Empty;
        string planLoadNote = "";
        try { savedPlan = focusStore.LoadStudyPlan(task.TaskName); }
        catch (Exception exception) { planLoadNote = " Saved objectives could not be loaded: " + exception.Message; }

        var availableObjectives = new List<SessionPlanObjective>();
        if (retained?.Progress is { } savedProgress &&
            (savedProgress.Target > 0 || savedProgress.Completed > 0 || !string.IsNullOrWhiteSpace(savedProgress.Unit)))
        {
            string unit = SessionPlanning.UnitLabel(savedProgress.Unit);
            string label = savedProgress.Target > 0
                ? $"Primary goal: {savedProgress.Completed}/{savedProgress.Target} {unit}"
                : $"Primary goal: {savedProgress.Completed} {unit}";
            availableObjectives.Add(new SessionPlanObjective("primary", label));
        }
        foreach (StudyObjective objective in savedPlan.Objectives)
            availableObjectives.Add(new SessionPlanObjective("objective:" + objective.Id.ToString("D"), "Additional objective: " + objective.Summary));
        string[] availableResources = task.Tools.Select(tool => tool.Name?.Trim() ?? "")
            .Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        var dialog = new Window { Title = "Plan focus session", Width = 620, MinWidth = 320, MaxHeight = SystemParameters.WorkArea.Height };
        var heading = WorkspaceDialog.Heading("Plan your focus session", "Note", task.TaskName);
        var body = new StackPanel();
        var intent = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 96, MaxHeight = 240,
            UndoLimit = -1, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        body.Children.Add(new Label { Content = "Intention for this session", Target = intent });
        body.Children.Add(intent);
        var newSeries = new CheckBox { Content = "Start a new series (keep notes and progress)", IsChecked = first,
            Visibility = first ? Visibility.Collapsed : Visibility.Visible, Margin = new Thickness(0, 8, 0, 4) };
        body.Children.Add(newSeries);
        var done = new TextBox { Text = retainedDone, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64,
            MaxHeight = 240, UndoLimit = -1, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        body.Children.Add(new Label { Content = "Series stopping point", Target = done });
        body.Children.Add(done);

        var optionalPlan = new Expander { Header = "Optional session plan · objectives, resources and estimate", IsExpanded = false,
            Margin = new Thickness(0, 10, 0, 6) };
        var planBody = new StackPanel { Margin = new Thickness(8, 4, 0, 4) };
        planBody.Children.Add(new TextBlock
        {
            Text = "Optional. Choose only what helps you start. Selecting a resource does not open or launch it, and nothing here is required to start or leave." + planLoadNote,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
        });
        var objectiveStack = new StackPanel();
        var objectiveBoxes = new List<(CheckBox Box, SessionPlanObjective Objective)>();
        if (availableObjectives.Count == 0)
        {
            objectiveStack.Children.Add(new TextBlock
            {
                Text = "No saved objectives for this task yet. You can still select resources or add an estimate.",
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4)
            });
        }
        else
        {
            planBody.Children.Add(new Label { Content = "Objectives to keep in view (optional)" });
            foreach (SessionPlanObjective objective in availableObjectives)
            {
                var box = new CheckBox { Content = new TextBlock { Text = objective.Label, TextWrapping = TextWrapping.Wrap },
                    Margin = new Thickness(0, 2, 0, 2) };
                System.Windows.Automation.AutomationProperties.SetName(box, objective.Label);
                objectiveBoxes.Add((box, objective));
                objectiveStack.Children.Add(box);
            }
            var objectiveScroll = new ScrollViewer { MaxHeight = 138, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = objectiveStack };
            planBody.Children.Add(objectiveScroll);
        }
        var resourceBoxes = new List<(CheckBox Box, string Name)>();
        if (availableResources.Length > 0)
        {
            planBody.Children.Add(new Label { Content = "Task resources to keep in view (optional)", Margin = new Thickness(0, 8, 0, 0) });
            var resourceStack = new StackPanel();
            foreach (string resource in availableResources)
            {
                var box = new CheckBox { Content = new TextBlock { Text = resource, TextWrapping = TextWrapping.Wrap }, Margin = new Thickness(0, 2, 0, 2) };
                System.Windows.Automation.AutomationProperties.SetName(box, "Keep resource in view: " + resource);
                resourceBoxes.Add((box, resource));
                resourceStack.Children.Add(box);
            }
            planBody.Children.Add(new ScrollViewer { MaxHeight = 108, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = resourceStack });
        }
        else planBody.Children.Add(new TextBlock { Text = "No configured task resources to select.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        planBody.Children.Add(new Label { Content = "Session estimate in whole minutes (optional; session only)", Margin = new Thickness(0, 8, 0, 0) });
        var estimate = new TextBox { Margin = new Thickness(0, 0, 0, 4), Padding = new Thickness(8, 6, 8, 6) };
        System.Windows.Automation.AutomationProperties.SetName(estimate, "Optional session estimate in whole minutes");
        planBody.Children.Add(estimate);
        planBody.Children.Add(new TextBlock
        {
            Text = savedPlan.HasEstimate
                ? $"Saved task estimate: {savedPlan.EstimateSummary}. This session estimate does not change the task plan."
                : "Leave blank for no estimate. This session estimate does not change the task plan.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4)
        });
        optionalPlan.Content = planBody;
        body.Children.Add(optionalPlan);

        var explanation = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(explanation);
        var footer = new StackPanel();
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(status);
        var actions = WorkspaceDialog.Actions();
        List<SessionPlanObjective> SelectedObjectives() => objectiveBoxes.Where(item => item.Box.IsChecked == true)
            .Select(item => item.Objective).ToList();
        List<string> SelectedResources() => resourceBoxes.Where(item => item.Box.IsChecked == true)
            .Select(item => item.Name).ToList();
        SessionPlan? chosenPlan = null;
        var start = WorkspacePicker.Action(actions, "Start focus session", "Play", () =>
        {
            if (FocusCompanion.ValidSessionPlan(intent.Text, done.Text) &&
                SessionPlanning.TryCreatePlan(SelectedObjectives(), SelectedResources(), estimate.Text, out SessionPlan acceptedPlan, out _))
            {
                chosenPlan = acceptedPlan;
                dialog.DialogResult = true;
            }
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        footer.Children.Add(actions);
        void Update()
        {
            done.IsReadOnly = !first && newSeries.IsChecked != true;
            explanation.Text = done.IsReadOnly ? "Existing stopping point retained. Choose a new series to replace it." :
                "Define what counts as done. This does not reset your task or force a timer.";
            bool planValid = SessionPlanning.TryCreatePlan(SelectedObjectives(), SelectedResources(), estimate.Text, out _, out string planError);
            start.IsEnabled = FocusCompanion.ValidSessionPlan(intent.Text, done.Text) && planValid;
            status.Text = !planValid ? "Session plan: " + planError :
                start.IsEnabled ? "Ready to start." : "Enter an intention and a stopping point.";
        }
        string draft = "";
        newSeries.Checked += (_, _) => { done.Text = draft; Update(); };
        newSeries.Unchecked += (_, _) => { draft = done.Text; done.Text = retainedDone; Update(); };
        intent.TextChanged += (_, _) => Update();
        done.TextChanged += (_, _) => Update();
        estimate.TextChanged += (_, _) => Update();
        foreach (var item in objectiveBoxes) { item.Box.Checked += (_, _) => Update(); item.Box.Unchecked += (_, _) => Update(); }
        foreach (var item in resourceBoxes) { item.Box.Checked += (_, _) => Update(); item.Box.Unchecked += (_, _) => Update(); }
        dialog.Content = WorkspaceDialog.Form(heading, body, footer);
        dialog.Loaded += (_, _) => intent.Focus();
        Update();
        if (WorkspaceDialog.Show(dialog, this) != true) return false;
        if (chosenPlan is not null) plannedPlan = chosenPlan;
        intention = intent.Text.Trim();
        stoppingPoint = done.Text.Trim();
        return FocusCompanion.ValidSessionPlan(intention, stoppingPoint);
    }

    /// <summary>Starts a selected task only after explicit confirmation.</summary>
    /// <param name="task">Selected task.</param>
    /// <param name="name">Operator display name.</param>
    private void StartSession(FocusTask task, string name)
    {
        // Reloading configuration or changing the name must not restart the same logical session.
        // Updated tools and instructions for this task are applied on the next new session.
        if (activeTask is not null && string.Equals(activeTask.TaskName, task.TaskName, StringComparison.OrdinalIgnoreCase))
            task = activeTask;
        if (activeTask is not null && activeTask != task &&
            !FocusDialog.Confirm(this, "Switch tasks and close the current workspace tabs? Hosted desktop applications will be restored to their own windows.",
                "Switch focus task"))
            return;
        string? keyboardProblem = null;
        string? historyProblem = null;
        if (activeTask != task)
        {
            FocusTaskCheckpoint? retained;
            try { retained = focusStore.LoadTaskCheckpoint(task.TaskName); }
            catch (Exception exception)
            {
                Status.Text = "Could not load task checkpoint; session not started: " + exception.Message;
                MessageBox.Show(this, Status.Text, "Session planning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!TryPlanSession(task, retained, out string intention, out string stoppingPoint, out SessionPlan plannedPlan))
                return;
            if (taskCheckpointPending)
                SaveTaskCheckpoint();
            SaveRetainedTabs();
            string? previousTaskProblem = taskCheckpointError ?? workspaceRetentionError;
            historyProblem = RecordFocusSession("Switched task");
            if (previousTaskProblem is not null)
                historyProblem = (historyProblem is null ? "" : historyProblem + " ") + previousTaskProblem;
            keyboardHook.Stop();
            ClearTabs();
            activeTask = task;
            historyProblem = LoadOptionalGuidance(task.TaskName, historyProblem);
            compactView = workspacePreferences.StartCompact;
            StartupButton.IsEnabled = false;
            session.Restart();
            progress = FocusProgress.Empty;
            companion = FocusCompanion.Empty with { RecordHistory = workspacePreferences.RecordHistoryByDefault };
            historySaved = null;
            historyError = null;
            historyDue = TimeSpan.Zero;
            undoStepIndex = -1;
            breaks = new FocusBreakClock();
            dismissReturns = false;
            breakContext = null;
            focusSessionId = Guid.NewGuid();
            recentWorkspaceCommands.Clear();
            exitPuzzle = FocusExitPuzzleSpec.Generate(Random.Shared);
            exitCabinet = null;
            focusSessionStarted = DateTimeOffset.Now;
            SaveInterruptedRecoveryMarker();
            focusExitOutcome = "Exited";
            taskCheckpointError = null;
            taskCheckpointPending = false;
            if (retained is null)
            {
                try { companion = companion with { Steps = focusStore.LoadTemplate(task.TaskName) }; }
                catch (Exception exception) { taskCheckpointError = (taskCheckpointError is null ? "" : taskCheckpointError + " ") + "Could not load checklist template: " + exception.Message; }
            }
            else
            {
                progress = retained.Progress;
                companion = retained.RestoreContent(companion);
                notebookPageId = retained.ActiveNotebookPage;
                notebookRevisions = retained.NotebookRevisions;
                notebookBookmarks = retained.NotebookBookmarks;
                // Upgrade legacy combined notes only on the next accepted checkpoint write.
                taskCheckpointPending = retained.Notebook is null;
            }
            companion = companion.WithSessionPlan(intention, stoppingPoint);
            sessionPlan = plannedPlan;
            spokenReminders = workspacePreferences.SpokenRemindersByDefault;
            nextCheckIn = null;
            try
            {
                if (focusStore.LoadPreset(task.TaskName) is { } preset)
                {
                    if (retained is null)
                        progress = preset.CreateProgress();
                    companion = companion with { WorkMinutes = preset.WorkMinutes, BreakMinutes = preset.BreakMinutes };
                    breaks.Schedule(session.Elapsed, preset.WorkMinutes);
                }
                if (focusStore.LoadHandoff(task.TaskName) is { } handoff)
                    progress = progress with { NextAction = handoff.Text };
            }
            catch (Exception exception)
            {
                historyProblem = (historyProblem is null ? "" : historyProblem + " ") + "Could not load task preferences: " + exception.Message;
            }
            lastSavedNotebookPages = NotebookWorkspace.Pages(companion);
            try { studyPlan = focusStore.LoadStudyPlan(task.TaskName); }
            catch (Exception error)
            {
                studyPlan = StudyPlan.Empty;
                historyProblem = (historyProblem ?? "") + " Could not load study plan. " + error.Message;
            }
            string? writingTargetError = InitializeNotebookWritingTargets(task.TaskName, lastSavedNotebookPages);
            if (writingTargetError is not null)
                historyProblem = (historyProblem is null ? "" : historyProblem + " ") + writingTargetError;
            if (retained?.DefinitionOfDone != stoppingPoint)
                SaveTaskCheckpoint();
            try { taskPalette = focusStore.LoadTaskPalette(task.TaskName); }
            catch (Exception exception) { historyProblem = (historyProblem is null ? "" : historyProblem + " ") + "Could not load task palette: " + exception.Message; }
            RefreshWorkspacePalette();
            RecordTimeline("Session started");
            milestones.Reset(progress, companion);
            nextCheckIn = progress.CheckInAfterEdit(FocusProgress.Empty, null, session.Elapsed);
            SaveHistoryCheckpoint();
            RefreshSessionIndicators();
            FocusRestrictionsEnabled = true;
            LegacyLocalKeys = workspacePreferences.LegacyLocalKeys;
            ReleaseRestrictionsButton.IsEnabled = true;
            ReleaseRestrictionsButton.Header = "Disable focus restrictions…";
            try
            {
                keyboardHook.Start(new WindowInteropHelper(this).Handle, workspacePreferences.ExtendedShortcuts, workspacePreferences.MaskWindowsKey);
            }
            catch (Exception exception)
            {
                keyboardProblem = exception.Message;
            }
            RestoreRetainedTabs(task);
        }
        // Remember only an accepted session, never a dropdown highlight or cancelled switch.
        string? selectionProblem = null;
        try { focusStore.SaveLastTask(task.TaskName); }
        catch (Exception exception) { selectionProblem = "Could not remember the selected task: " + exception.Message; }
        activeName = FocusTasks.ResolveDisplayName(name);
        InstructionsTitle.Text = "Your Task: " + Personalize(task.TaskName);
        InstructionsTextBlock.Text = Personalize(task.Instructions);
        ApplyCompactLayout();
        if (lastTool is not null && tabs.Values.Any(entry => ReferenceEquals(entry.View, lastTool)))
            ShowView(lastTool);
        else
            ShowSessionLanding();
        RefreshSessionIndicators();
        Status.Text = keyboardProblem is null ? (FocusRestrictionsEnabled ? "Focus session active. Both typed exit prompts and Windows recovery remain available." : "Focus session active. Optional restrictions remain released.") :
            "Focus session active, but keyboard filtering failed: " + keyboardProblem;
        if (historyProblem is not null)
            Status.Text += " " + historyProblem;
        if (selectionProblem is not null)
            Status.Text += " " + selectionProblem;
        if (taskCheckpointError is not null)
            Status.Text += " " + taskCheckpointError;
        if (workspaceRetentionError is not null)
            Status.Text += " " + workspaceRetentionError;
        if (localDataSafetyError is not null)
            Status.Text += " " + localDataSafetyError;
    }

    /// <summary>Expands the original display-name placeholder.</summary>
    /// <param name="text">Task text.</param>
    /// <returns>Personalized instructions.</returns>
    private string Personalize(string text) => FocusTasks.Personalize(text, activeName);

    /// <summary>Creates a labelled toolbar button with an optional associated file icon.</summary>
    /// <param name="name">Visible tool title.</param>
    /// <param name="iconPath">Optional executable or icon file.</param>
    /// <param name="target">Tool destination shown as a tooltip.</param>
    /// <returns>Keyboard-accessible toolbar button.</returns>
    private Button CreateToolButton(string name, string? iconPath, string target)
    {
        bool website = FocusTasks.TryWebUri(target, out _) || target == "about:blank";
        var panel = new Grid();
        panel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        panel.Children.Add(WorkspaceIcons.Resource(website ? WebsiteIconCache.Read(target) ?? ToolIcons.Read(iconPath) : ToolIcons.Read(iconPath), website));
        var label = new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var captions = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        captions.Children.Add(label);
        var group = new TextBlock { Visibility = Visibility.Collapsed, TextTrimming = TextTrimming.CharacterEllipsis,
            FontSize = 11, FontWeight = FontWeights.SemiBold };
        captions.Children.Add(group);
        Grid.SetColumn(captions, 1);
        panel.Children.Add(captions);
        var button = new Button { Content = panel, Style = (Style)FindResource("WorkspaceTabButton"), ToolTip = target,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, MaxWidth = RetainedWorkspaceTab.AutomaticMaximumWidth };
        System.Windows.Automation.AutomationProperties.SetName(button, name);
        return button;
    }

    /// <summary>Gets the title without disturbing the resource icon or group caption.</summary>
    private static TextBlock? ToolTitle(Button button) =>
        (button.Content as Grid)?.Children.OfType<StackPanel>().LastOrDefault()?.Children.OfType<TextBlock>().FirstOrDefault();

    /// <summary>Updates an automatic title while preserving any custom display name.</summary>
    private void UpdateToolName(Button button, string automaticName)
    {
        string visible = automaticName;
        if (retainedTabs.TryGetValue(button, out var descriptor))
        {
            if (!descriptor.Configured && !string.IsNullOrWhiteSpace(automaticName))
                retainedTabs[button] = descriptor = descriptor with { Name = automaticName };
            visible = descriptor.VisibleName;
        }
        if (ToolTitle(button) is { } label) label.Text = visible;
        System.Windows.Automation.AutomationProperties.SetName(button, visible);
        refreshLandingResources?.Invoke();
    }

    /// <summary>Changes only the presentation alias for a retained resource.</summary>
    private void RenameTool(Button button)
    {
        if (!retainedTabs.TryGetValue(button, out var item)) return;
        Guid captured = focusSessionId;
        var dialog = new Window { Title = "Tool display name", Width = 520, MinWidth = 300, SizeToContent = SizeToContent.Height };
        var body = new StackPanel();
        var input = new TextBox { Text = item.DisplayName, TextWrapping = TextWrapping.Wrap, MaxHeight = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 6, 0, 8) };
        body.Children.Add(new TextBlock { Text = "Original: " + item.Name, TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new Label { Content = "Custom display name (blank restores original)", Target = input });
        body.Children.Add(input);
        var actions = WorkspaceDialog.Actions();
        WorkspacePicker.Action(actions, "Save name", "Check", () => dialog.DialogResult = true).IsDefault = true;
        WorkspacePicker.Action(actions, "Reset name", "Refresh", () => input.Clear());
        WorkspacePicker.Action(actions, "Cancel", "Back", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Tool display name", "Note", "Changes the label, not the underlying resource."), body, actions);
        dialog.Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
        if (WorkspaceDialog.Show(dialog, this) != true || closing || captured != focusSessionId || !retainedTabs.TryGetValue(button, out var current)) return;
        retainedTabs[button] = current with { DisplayName = input.Text.Trim() };
        UpdateToolName(button, current.Name);
        SaveRetainedTabs();
    }

    /// <summary>Updates the secondary group caption independently of the title.</summary>
    private void RefreshToolGroup(Button button)
    {
        if (button.Content is not Grid panel || panel.Children.OfType<StackPanel>().LastOrDefault() is not { } captions ||
            captions.Children.OfType<TextBlock>().LastOrDefault() is not { } label ||
            !retainedTabs.TryGetValue(button, out var item)) return;
        label.Text = item.Group;
        label.Visibility = string.IsNullOrWhiteSpace(item.Group) ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Updates the existing browser button with the page favicon or configured fallback.</summary>
    internal void UpdateWebsiteIcon(Browser browser, ImageSource? image)
    {
        if (closing || activeTask is null)
            return;
        var entry = tabs.Values.FirstOrDefault(item => ReferenceEquals(item.View, browser));
        if (entry.Button?.Content is not Grid panel || panel.Children.Count != 2)
            return;
        panel.Children.RemoveAt(0);
        panel.Children.Insert(0, WorkspaceIcons.Resource(image ?? ToolIcons.Read(activeTask.BrowserIcon), true));
        refreshLandingResources?.Invoke();
    }

    /// <summary>Applies an explicit bounded width or restores automatic title sizing.</summary>
    private static void ApplyTabWidth(Button button, double? width)
    {
        button.MaxWidth = width.HasValue ? RetainedWorkspaceTab.MaximumWidth : RetainedWorkspaceTab.AutomaticMaximumWidth;
        button.Width = width.HasValue
            ? Math.Clamp(width.Value, RetainedWorkspaceTab.MinimumWidth, RetainedWorkspaceTab.MaximumWidth)
            : double.NaN;
    }

    /// <summary>Creates a labeled built-in tool using the same icon preferences as configured tools.</summary>
    private static StackPanel BuiltInTab(string icon, string label)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(WorkspaceIcons.Create(icon, true));
        panel.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        return panel;
    }

    /// <summary>Adds a tool and its original-style vertical separator to the custom toolbar.</summary>
    /// <param name="button">Tool or temporary browser tab.</param>
    private void AddToolTab(Button button)
    {
        var separator = new Border { Width = 11, VerticalAlignment = VerticalAlignment.Stretch };
        var grip = new System.Windows.Controls.Primitives.Thumb
        {
            Cursor = Cursors.SizeWE, Focusable = false,
            ToolTip = "Drag to resize the tab on the left. Double-click to fit its title."
        };
        var surface = new FrameworkElementFactory(typeof(Grid));
        surface.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        var line = new FrameworkElementFactory(typeof(Border));
        line.SetValue(FrameworkElement.WidthProperty, 1.0);
        line.SetValue(FrameworkElement.HeightProperty, 16.0);
        line.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        line.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        line.SetResourceReference(Border.BackgroundProperty, "WorkspaceSeparatorBrush");
        surface.AppendChild(line);
        grip.Template = new ControlTemplate(typeof(System.Windows.Controls.Primitives.Thumb)) { VisualTree = surface };
        separator.Child = grip;
        double? previousWidth = null;
        grip.DragStarted += (_, _) =>
        {
            previousWidth = double.IsNaN(button.Width) ? null : button.Width;
            ApplyTabWidth(button, button.ActualWidth);
        };
        grip.DragDelta += (_, args) =>
        {
            if (WhitelistIcons.Children.Contains(button))
                ApplyTabWidth(button, button.Width + args.HorizontalChange);
        };
        grip.DragCompleted += (_, args) =>
        {
            if (args.Canceled)
                ApplyTabWidth(button, previousWidth);
            SaveRetainedTabs();
        };
        grip.PreviewMouseLeftButtonDown += (_, args) =>
        {
            if (args.ClickCount != 2)
                return;
            args.Handled = true;
            ApplyTabWidth(button, null);
            SaveRetainedTabs();
        };
        if (retainedTabs.TryGetValue(button, out var descriptor))
            ApplyTabWidth(button, descriptor.Width);
        RefreshToolGroup(button);
        WhitelistIcons.Children.Add(button);
        WhitelistIcons.Children.Add(separator);
        ApplyToolVisibility(button);
        toolbarOrder.Attach(button);
        AttachResourceMenu(button);
        RefreshTabManagerButton();
        SaveRetainedTabs();
        refreshLandingResources?.Invoke();
    }

    /// <summary>Provides presentation shortcuts for the exact resource without activating its view.</summary>
    /// <param name="button">Existing resource button.</param>
    /// <param name="surface">Optional alternate button on which to attach the context menu; null attaches it to the resource button.</param>
    private void AttachResourceMenu(Button button, Button? surface = null)
    {
        var menu = new ContextMenu();
        // Keep a placeholder so the standard WPF context-menu opening path is available.
        menu.Items.Add(new MenuItem { Header = "Tab actions", IsEnabled = false });
        Button target = surface ?? button;
        target.ContextMenu = menu;
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            if (closing || activeTask is null || !WhitelistIcons.Children.Contains(button) ||
                !retainedTabs.TryGetValue(button, out var descriptor))
            {
                menu.IsOpen = false;
                return;
            }
            Guid captured = focusSessionId;
            bool Current() => !closing && activeTask is not null && captured == focusSessionId &&
                WhitelistIcons.Children.Contains(button) && retainedTabs.ContainsKey(button);
            ItemsControl section = menu;
            void Group(string title, string glyph) => section = WorkspacePicker.MenuGroup(menu, title, glyph);
            void Add(string label, Action action, bool enabled = true)
            {
                WorkspacePicker.MenuAction(section, label, () => { if (Current()) action(); }, enabled);
            }
            menu.Items.Add(new MenuItem { Header = System.Windows.Automation.AutomationProperties.GetName(button), IsEnabled = false });
            menu.Items.Add(new Separator());
            var entry = TabEntries().FirstOrDefault(item => ReferenceEquals(item.Button, button));
            Add("Open / switch to resource", () => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, button)));
            Add("Close tab…", () =>
            {
                if (!Current()) return;
                var live = TabEntries().FirstOrDefault(item => ReferenceEquals(item.Button, button));
                if (live?.IsOpen != true) return;
                string detail = descriptor.Configured ? "The configured resource remains available to reopen." : "This temporary tab will be removed.";
                if (FocusDialog.Confirm(this, $"Close {live.Name}? {detail} Embedded applications are released, not closed. Browser page state may be lost.", "Close tab") && Current())
                    CloseToolView(button);
            }, entry?.IsOpen == true);
            if (menu.Items[menu.Items.Count - 1] is MenuItem closeItem)
            {
                WorkspaceIcons.SetGlyph(closeItem, "Close");
                closeItem.ToolTip = entry?.IsOpen == true ? "Close this specific tab without opening it first." : "This resource has no open view.";
                ToolTipService.SetShowOnDisabled(closeItem, true);
            }
            menu.Items.Add(new Separator());
            Add(descriptor.Pinned ? "Unpin tab" : "Pin tab", () => ToggleResourcePin(button),
                descriptor.Pinned || retainedTabs.Values.Count(item => item.Pinned) < RetainedWorkspaceTab.MaximumPins);
            Add(descriptor.Hidden ? "Show in toolbar" : "Hide from toolbar", () => SetResourceVisibility(new[] { button }, !descriptor.Hidden));
            menu.Items.Add(new Separator());
            Group("Copy resource information", "Copy");
            Add("Copy resource name", () => WorkspacePicker.CopyText(entry?.Name ?? descriptor.VisibleName, message => Status.Text = message));
            Add("Copy resource target", () => WorkspacePicker.CopyText(entry?.Detail ?? descriptor.Target, message => Status.Text = message));
            var browser = tabs.Values.FirstOrDefault(item => ReferenceEquals(item.Button, button)).View as Browser;
            if (browser is not null)
            {
                Add("Copy current page URL", () => WorkspacePicker.CopyText(browser.RetainedAddress, message => Status.Text = message),
                    WebsiteCitation.TryAddress(browser.RetainedAddress, out _));
            }
            Group("Organize and rename", "Edit");
            Add(string.IsNullOrWhiteSpace(descriptor.Group) ? "Add to group…" : "Change group…", () =>
            {
                var all = TabEntries();
                var selected = all.Where(entry => ReferenceEquals(entry.Button, button)).ToArray();
                if (selected.Length == 0) return;
                var picker = new WorkspaceGroupPicker(all, selected);
                if (WorkspaceDialog.Show(picker, this) == true && Current())
                    AssignResourceGroup(new[] { button }, picker.Result);
            });
            Add("Remove from group", () => AssignResourceGroup(new[] { button }, ""), !string.IsNullOrWhiteSpace(descriptor.Group));
            Add("Edit display name…", () => RenameTool(button));
            Add(string.IsNullOrWhiteSpace(ToolPurposes.LabelFor(toolPurposes, descriptor.Target)) ? "Set purpose label…" : "Change purpose label…",
                () => EditToolPurpose(descriptor.Target, descriptor.VisibleName));
            Add("Clear purpose label", () => ClearToolPurpose(descriptor.Target), !string.IsNullOrWhiteSpace(ToolPurposes.LabelFor(toolPurposes, descriptor.Target)));
            Add("Reset display name", () =>
            {
                if (!retainedTabs.TryGetValue(button, out var current)) return;
                retainedTabs[button] = current with { DisplayName = "" };
                UpdateToolName(button, current.Name);
                SaveRetainedTabs();
            }, !string.IsNullOrWhiteSpace(descriptor.DisplayName));
            Add("Reset tab width", () => { ApplyTabWidth(button, null); SaveRetainedTabs(); }, !double.IsNaN(button.Width));
            section.Items.Add(new Separator());
            var shown = WhitelistIcons.Children.OfType<Button>().Where(item => item.Visibility == Visibility.Visible).ToArray();
            int index = Array.IndexOf(shown, button);
            void MoveVisible(int direction)
            {
                var currentOrder = WhitelistIcons.Children.OfType<Button>().ToArray();
                var visible = currentOrder.Where(item => item.Visibility == Visibility.Visible).ToArray();
                if (FocusCompanion.TryStepDestination(Array.IndexOf(visible, button), direction, visible.Length, out int destination))
                    toolbarOrder.Move(button, Array.IndexOf(currentOrder, visible[destination]));
            }
            Add("Move left", () => MoveVisible(-1), index > 0);
            Add("Move right", () => MoveVisible(1), index >= 0 && index < shown.Length - 1);
            section = menu;
            menu.Items.Add(new Separator());
            Add("Manage this tab…", () => ShowTabManager(button));
        };
        System.Windows.Automation.AutomationProperties.SetHelpText(target,
            "Right-click or press Shift+F10 for tab actions. Drag or use Ctrl+Shift+Left/Right to reorder visible tabs.");
    }

    /// <summary>Removes a temporary tab and only its associated separator.</summary>
    /// <param name="button">Tab being closed.</param>
    private void RemoveToolTab(Button button)
    {
        int index = WhitelistIcons.Children.IndexOf(button);
        if (index < 0)
            return;
        if (index + 1 < WhitelistIcons.Children.Count && WhitelistIcons.Children[index + 1] is Border)
            WhitelistIcons.Children.RemoveAt(index + 1);
        WhitelistIcons.Children.RemoveAt(index);
        retainedTabs.Remove(button);
        if (ReferenceEquals(retainedResumeButton, button)) retainedResumeButton = null;
        RefreshTabManagerButton();
        SaveRetainedTabs();
        refreshLandingResources?.Invoke();
    }

    /// <summary>Updates the fixed tab manager shortcut without changing toolbar selection or scroll offset.</summary>
    private void RefreshTabManagerButton()
    {
        var buttons = WhitelistIcons.Children.OfType<Button>().ToArray();
        int count = buttons.Length;
        int hidden = buttons.Count(button => retainedTabs.TryGetValue(button, out var item) && item.Hidden);
        var current = tabs.Values.FirstOrDefault(entry => ReferenceEquals(entry.View, MainContentFrame.Content)).Button;
        bool activeHidden = current is not null && retainedTabs.TryGetValue(current, out var active) && active.Hidden;
        WhitelistIcons.Visibility = count > hidden ? Visibility.Visible : Visibility.Collapsed;
        TabManagerButton.Content = hidden == 0 ? $"Tabs ({count})" : $"Tabs ({count - hidden}/{count})";
        string description = $"Manage tabs: {count - hidden} shown, {hidden} hidden. Restore hidden tabs here.";
        if (activeHidden)
            description += " Current tool is hidden from the toolbar: " + System.Windows.Automation.AutomationProperties.GetName(current!) + ".";
        TabManagerButton.ToolTip = description;
        System.Windows.Automation.AutomationProperties.SetName(TabManagerButton, description);
        TabManagerButton.Visibility = activeTask is not null && count > 0 ? Visibility.Visible : Visibility.Collapsed;
        OpenUrlButton.Visibility = activeTask is not null ? Visibility.Visible : Visibility.Collapsed;
        RefreshPinnedResources();
    }

    /// <summary>Collapses the resource button and its own resize separator without removing either control.</summary>
    private void ApplyToolVisibility(Button button)
    {
        int index = WhitelistIcons.Children.IndexOf(button);
        if (index < 0)
            return;
        bool hidden = retainedTabs.TryGetValue(button, out var item) && item.Hidden;
        var visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
        button.Visibility = visibility;
        if (index + 1 < WhitelistIcons.Children.Count && WhitelistIcons.Children[index + 1] is Border separator)
            separator.Visibility = visibility;
    }

    /// <summary>Changes toolbar visibility only; never opens, closes, moves or releases a tool.</summary>
    /// <param name="buttons">Exact resource identities explicitly selected in the manager.</param>
    /// <param name="hidden">True to hide; false to show.</param>
    private void SetResourceVisibility(Button[] buttons, bool hidden)
    {
        if (closing || activeTask is null)
            return;
        bool changed = false;
        foreach (Button button in buttons)
        {
            if (!WhitelistIcons.Children.Contains(button) || !retainedTabs.TryGetValue(button, out var item) || item.Hidden == hidden)
                continue;
            retainedTabs[button] = item with { Hidden = hidden };
            ApplyToolVisibility(button);
            changed = true;
        }
        if (!changed)
            return;
        RefreshTabManagerButton();
        refreshLandingResources?.Invoke();
        SaveRetainedTabs();
    }

    /// <summary>Toggles a retained resource shortcut without moving or opening its original tab.</summary>
    private bool ToggleResourcePin(Button button)
    {
        if (closing || activeTask is null || !retainedTabs.TryGetValue(button, out var descriptor))
            return false;
        if (!descriptor.Pinned && retainedTabs.Values.Count(item => item.Pinned) >= RetainedWorkspaceTab.MaximumPins)
            return false;
        retainedTabs[button] = descriptor with { Pinned = !descriptor.Pinned };
        RefreshPinnedResources();
        refreshLandingResources?.Invoke();
        SaveRetainedTabs();
        return true;
    }

    /// <summary>Synchronizes compact shortcuts with retained pin membership and visual order.</summary>
    private void RefreshPinnedResources()
    {
        if (PinnedResourceStrip is null || PinnedResourceMenu is null)
            return;
        var pinned = WhitelistIcons.Children.OfType<Button>()
            .Where(button => retainedTabs.TryGetValue(button, out var item) && item.Pinned && !item.Hidden).ToArray();
        if (!pinned.SequenceEqual(pinnedShortcuts.Keys))
        {
            PinnedResourceStrip.Children.Clear();
            pinnedShortcuts.Clear();
            foreach (Button original in pinned)
            {
                var label = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 100 };
                label.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding
                {
                    Source = original, Path = new PropertyPath("(0)", System.Windows.Automation.AutomationProperties.NameProperty)
                });
                var shortcut = new Button { Content = label, Style = (Style)FindResource("WorkspaceTabButton"), MaxWidth = 130 };
                shortcut.SetBinding(ToolTipProperty, new System.Windows.Data.Binding { Source = original, Path = new PropertyPath("(0)", System.Windows.Automation.AutomationProperties.NameProperty) });
                shortcut.SetBinding(System.Windows.Automation.AutomationProperties.NameProperty, new System.Windows.Data.Binding { Source = original, Path = new PropertyPath("(0)", System.Windows.Automation.AutomationProperties.NameProperty) });
                shortcut.Click += (_, _) => ActivatePinnedResource(original);
                PinnedResourceStrip.Children.Add(shortcut);
                pinnedShortcuts.Add(original, shortcut);
            }
        }
        foreach (var pair in pinnedShortcuts)
            pair.Value.Tag = pair.Key.Tag;
        ApplyPinnedLayout();
    }

    /// <summary>Uses fixed shortcuts on wide layouts and a compact menu when the toolbar is narrow.</summary>
    private void ApplyPinnedLayout()
    {
        if (PinnedResourceStrip is null || PinnedResourceMenu is null)
            return;
        bool hasPins = activeTask is not null && pinnedShortcuts.Count > 0;
        bool wide = ActualWidth / workspacePreferences.WorkspaceZoomFactor >= 1450;
        PinnedResourceStrip.Visibility = hasPins && wide ? Visibility.Visible : Visibility.Collapsed;
        PinnedResourceMenu.Visibility = hasPins && !wide ? Visibility.Visible : Visibility.Collapsed;
        PinnedResourceMenu.Content = $"Pinned ({pinnedShortcuts.Count})";
    }

    /// <summary>Opens the compact pinned menu without changing the selected resource until explicitly chosen.</summary>
    private void PinnedResourceMenu_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = PinnedResourceMenu };
        foreach (Button original in pinnedShortcuts.Keys)
        {
            var item = new MenuItem { Header = System.Windows.Automation.AutomationProperties.GetName(original) };
            item.Click += (_, _) => ActivatePinnedResource(original);
            menu.Items.Add(item);
        }
        menu.IsOpen = menu.Items.Count > 0;
    }

    /// <summary>Routes a pinned shortcut through the existing release-aware navigation path.</summary>
    private void ActivatePinnedResource(Button original)
    {
        if (!closing && activeTask is not null && retainedTabs.TryGetValue(original, out var item) && item.Pinned && !item.Hidden &&
            WhitelistIcons.Children.Contains(original))
            original.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, original));
    }

    /// <summary>Snapshots the current toolbar order and cached view state, without opening any tool.</summary>
    private WorkspaceTabManager.Entry[] TabEntries()
    {
        return WhitelistIcons.Children.OfType<Button>().Select(button =>
        {
            var view = tabs.Values.FirstOrDefault(entry => ReferenceEquals(entry.Button, button)).View;
            string name = System.Windows.Automation.AutomationProperties.GetName(button);
            string detail = button.ToolTip as string ?? "";
            string kind = view switch
            {
                Browser { IsPopup: true } => "Web popup",
                Browser => "Website",
                Apps { IsAdditionalWindow: true } => "Document window",
                Apps => "Application",
                _ => FocusTasks.TryWebUri(detail, out _) ? "Website" : "Application"
            };
            retainedTabs.TryGetValue(button, out var descriptor);
            if (view is null && descriptor is not null)
                kind = descriptor.Kind == "web" ? "Web popup" : descriptor.Kind == "document" ? "Document window" : kind;
            if (view is null && descriptor?.Address is { } address)
                detail = address;
            return new WorkspaceTabManager.Entry(button, name, kind, detail, view is not null || descriptor?.Open == true,
                view is not null && ReferenceEquals(view, MainContentFrame.Content), view is null && descriptor?.Open == true, descriptor?.Pinned == true, descriptor?.Group ?? "", descriptor?.Hidden == true);
        }).ToArray();
    }

    /// <summary>Opens a local searchable tab overview; presentation changes happen only after the modal closes.</summary>
    private void TabManager_Click(object sender, RoutedEventArgs e) => ShowTabManager();

    /// <summary>Opens the existing manager with an optional exact resource preselection.</summary>
    /// <param name="preferred">Original resource requested through its context menu.</param>
    private void ShowTabManager(Button? preferred = null)
    {
        if (closing || activeTask is null)
            return;
        Guid sessionId = focusSessionId;
        var manager = new WorkspaceTabManager(TabEntries, toolbarOrder.Move, ToggleResourcePin, AssignResourceGroup, SetResourceVisibility, preferred);
        if (WorkspaceDialog.Show(manager, this) != true || closing || activeTask is null || focusSessionId != sessionId)
            return;
        if (manager.OpenButton is { } open && WhitelistIcons.Children.Contains(open))
        {
            open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, open));
            return;
        }
        bool activeClosed = false;
        int failed = 0;
        foreach (Button button in manager.CloseButtons)
        {
            bool current = tabs.Values.Any(entry => ReferenceEquals(entry.Button, button) && ReferenceEquals(entry.View, MainContentFrame.Content));
            if (CloseToolView(button, navigate: false))
                activeClosed |= current;
            else
                failed++;
        }
        if (activeClosed)
            ReturnAfterClose();
        else
            UpdateToolbarSelection(MainContentFrame.Content);
        if (failed > 0)
            Status.Text = $"{failed} tool view(s) could not be closed. Retry Release to desktop for affected applications.";
    }

    /// <summary>Updates the toolbar selection and configuration-only actions for the visible view.</summary>
    /// <param name="view">Current workspace content.</param>
    private void UpdateToolbarSelection(object? view)
    {
        bool configuring = view is Choose_A_Task;
        ConfigurationTab.Tag = configuring ? "Selected" : null;
        SessionHomeTab.Visibility = activeTask is null ? Visibility.Collapsed : Visibility.Visible;
        SessionHomeTab.Tag = view is not null && ReferenceEquals(view, sessionLanding) ? "Selected" : null;
        FocusDeskTab.Visibility = activeTask is null ? Visibility.Collapsed : Visibility.Visible;
        FocusDeskTab.Tag = view is not null && ReferenceEquals(view, focusDesk) ? "Selected" : null;
        PreviousToolButton.Visibility = activeTask is not null && PreviousTool() is not null ? Visibility.Visible : Visibility.Collapsed;
        RefreshTabManagerButton();
        ConfigurationActions.Visibility = configuring ? Visibility.Visible : Visibility.Collapsed;
        EndSessionMenu.IsEnabled = activeTask is not null;
        ResumeToolButton.Visibility = configuring && activeTask is not null && lastTool is not null &&
            tabs.Values.Any(entry => ReferenceEquals(entry.View, lastTool)) ? Visibility.Visible : Visibility.Collapsed;
        CloseTabButton.IsEnabled = false;
        CloseTabButton.Visibility = Visibility.Collapsed;
        foreach (Button button in WhitelistIcons.Children.OfType<Button>())
            button.Tag = null;
        foreach (var entry in tabs.Values)
        {
            if (!ReferenceEquals(entry.View, view))
                continue;
            entry.Button.Tag = "Selected";
            CloseTabButton.IsEnabled = true;
            CloseTabButton.Visibility = Visibility.Visible;
            if (entry.Button.Visibility == Visibility.Visible)
                entry.Button.BringIntoView();
            break;
        }
        RefreshPinnedResources();
    }

    /// <summary>Opens read-only keyboard status without changing the session or restarting the filter.</summary>
    private void KeyboardFilterStatus_Click(object sender, RoutedEventArgs e) => ShowKeyboardFilterStatus();

    /// <summary>Explains actual registration, current-session restrictions and next-session preferences.</summary>
    private void ShowKeyboardFilterStatus()
    {
        var dialog = new Window { Title = "Keyboard filter status", Width = 620, MinWidth = 320 };
        var body = new StackPanel();
        body.Children.Add(new TextBlock
        {
            Text = (activeTask is null ? "No active task session." : FocusRestrictionsEnabled ? "Session restrictions enabled." : "Session restrictions released.") +
                "\n\n" + keyboardHook.Describe() +
                $"\n\nNext session: extended shortcuts {(workspacePreferences.ExtendedShortcuts ? "on" : "off")}; Start masking {(workspacePreferences.MaskWindowsKey ? "on" : "off")}.",
            TextWrapping = TextWrapping.Wrap
        });
        body.Children.Add(new TextBlock
        {
            Text = "The filter only applies when the workspace owns the foreground. External desktop windows, owned dialogs and Windows recovery are not filtered. Standalone Start masking is best effort, not a complete Windows-key disable. Close this dialog and test in the workspace itself.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0)
        });
        var actions = WorkspaceDialog.Actions();
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = true).IsCancel = true;
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Keyboard filter status", "Info"), body, actions);
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Releases optional browser restrictions for the remainder of the current session.</summary>
    private void ReleaseRestrictions_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null || !FocusRestrictionsEnabled)
            return;
        if (!FocusDialog.Confirm(this, "Disable optional keyboard and browser restrictions for the rest of this session? They cannot be re-enabled until a new session begins.",
            "Disable focus restrictions"))
            return;
        FocusRestrictionsEnabled = false;
        keyboardHook.Stop();
        ReleaseRestrictionsButton.IsEnabled = false;
        ReleaseRestrictionsButton.Header = "Focus restrictions disabled";
        foreach (var entry in tabs.Values)
            if (entry.View is Browser browser)
                browser.ApplyFocusRestrictions();
        Status.Text = "Optional keyboard and browser restrictions disabled for this session. Both typed exit prompts and Windows recovery remain available.";
        RefreshSessionIndicators();
    }

    /// <summary>Opens a configured tool, retaining an existing browser view when possible.</summary>
    /// <param name="key">Unique tab identity.</param>
    /// <param name="tool">Configured target.</param>
    /// <param name="button">Owning toolbar button.</param>
    private void OpenTool(string key, FocusTool tool, Button button)
    {
        if (!tabs.TryGetValue(key, out var entry))
        {
            if (!retainedTabs.TryGetValue(button, out var descriptor))
                descriptor = new RetainedWorkspaceTab("configured", tool.Name, tool.Target, false);
            if (!descriptor.Open && retainedTabs.Values.Count(item => item.Open) >= 32)
            {
                Status.Text = "The open tab limit was reached. Close a retained or open view first.";
                return;
            }
            bool web = tool.IsWebsite;
            UserControl view = web
                ? new Browser(this, tool.Target, tool.Name, descriptor.Kind == "web", descriptor.Address)
                : new Apps(tool.Target, tool.Name);
            if (view is Apps app && descriptor.Kind == "document")
            {
                string originalTitle = activeTask?.Tools.FirstOrDefault(item => !item.IsWebsite &&
                    string.Equals(item.Target, tool.Target, StringComparison.OrdinalIgnoreCase))?.Name ?? Path.GetFileNameWithoutExtension(tool.Target);
                app.InitializeRetainedDocument(originalTitle);
            }
            entry = (view, button);
            tabs.Add(key, entry);
            retainedTabs[button] = descriptor with { Open = true };
            if (view is Browser { IsPopup: true } popup)
                _ = ObserveApplicationLinkAsync(key, popup, button);
        }
        ShowView(entry.View);
        SaveRetainedTabs();
    }

    /// <summary>Captures the current task's tab order, titles and last addresses without querying foreign document contents.</summary>
    private void SaveRetainedTabs()
    {
        nextWorkspaceSave = Environment.TickCount64 + 5000;
        if (activeTask is null || changingRetainedTabs)
            return;
        try
        {
            var buttons = WhitelistIcons.Children.OfType<Button>().Where(retainedTabs.ContainsKey).ToArray();
            foreach (Button button in buttons)
            {
                var descriptor = retainedTabs[button];
                var view = tabs.Values.FirstOrDefault(entry => ReferenceEquals(entry.Button, button)).View;
                if (view is Browser browser && RetainedWorkspaceTab.RestorableAddress(browser.RetainedAddress))
                    descriptor = descriptor with { Address = browser.RetainedAddress };
                if (!descriptor.Configured && string.IsNullOrWhiteSpace(descriptor.DisplayName))
                {
                    string name = System.Windows.Automation.AutomationProperties.GetName(button);
                    if (!string.IsNullOrWhiteSpace(name))
                        descriptor = descriptor with { Name = name };
                }
                retainedTabs[button] = descriptor with { Width = double.IsNaN(button.Width) ? null : button.Width };
            }
            int last = Array.IndexOf(buttons, retainedResumeButton);
            if (last >= 0 && !retainedTabs[buttons[last]].Open)
                last = -1;
            var value = new RetainedWorkspace(buttons.Select(button => retainedTabs[button]).ToArray(), last);
            string signature = System.Text.Json.JsonSerializer.Serialize(value);
            if (signature == savedWorkspaceSignature)
                return;
            focusStore.SaveRetainedWorkspace(activeTask.TaskName, value);
            savedWorkspaceSignature = signature;
            workspaceRetentionError = null;
        }
        catch (Exception exception)
        {
            workspaceRetentionError = "Could not retain workspace tabs: " + exception.Message;
            Status.Text = workspaceRetentionError;
        }
    }

    /// <summary>Creates one lazy toolbar entry; no browser or application is initialized until explicitly opened.</summary>
    private Button AddRetainedTool(FocusTool tool, RetainedWorkspaceTab descriptor)
    {
        var button = CreateToolButton(descriptor.VisibleName, tool.IsWebsite ? activeTask?.BrowserIcon : tool.Target, tool.Target);
        if (tool.IsWebsite && descriptor.Address is { } address && button.Content is Grid iconPanel && WebsiteIconCache.Read(address) is { } cached)
        {
            iconPanel.Children.RemoveAt(0);
            iconPanel.Children.Insert(0, WorkspaceIcons.Resource(cached, true));
        }
        string key = Guid.NewGuid().ToString("N");
        retainedTabs.Add(button, descriptor);
        ApplyToolPurpose(button, tool.Target, tool.Target);
        button.Click += (_, _) => OpenTool(key, tool, button);
        AddToolTab(button);
        return button;
    }

    /// <summary>Reconciles saved order with the current CSV and restores only supported temporary entries.</summary>
    private void RestoreRetainedTabs(FocusTask task)
    {
        changingRetainedTabs = true;
        try
        {
            RetainedWorkspace? saved = null;
            try { saved = focusStore.LoadRetainedWorkspace(task.TaskName); }
            catch (Exception exception) { workspaceRetentionError = "Could not load retained workspace: " + exception.Message; }
            var remaining = task.Tools.ToList();
            if (saved is not null)
            {
                for (int index = 0; index < saved.Tabs.Length; index++)
                {
                    var descriptor = saved.Tabs[index];
                    Button? button = null;
                    if (descriptor.Configured)
                    {
                        int match = remaining.FindIndex(tool => tool.Name == descriptor.Name && tool.Target == descriptor.Target);
                        if (match >= 0)
                        {
                            var tool = remaining[match];
                            remaining.RemoveAt(match);
                            button = AddRetainedTool(tool, descriptor);
                        }
                    }
                    else if (descriptor.Kind == "web" || task.Tools.Any(tool => !tool.IsWebsite &&
                        string.Equals(tool.Target, descriptor.Target, StringComparison.OrdinalIgnoreCase)))
                        button = AddRetainedTool(new FocusTool(descriptor.Name, descriptor.Target, descriptor.Kind == "web"), descriptor);
                    if (index == saved.LastIndex && button is not null)
                        retainedResumeButton = button;
                }
            }
            foreach (var tool in remaining)
                AddRetainedTool(tool, new RetainedWorkspaceTab("configured", tool.Name, tool.Target, false));
            // Leave a malformed file untouched until a deliberate tab operation or later checkpoint.
            savedWorkspaceSignature = System.Text.Json.JsonSerializer.Serialize(
                new RetainedWorkspace(WhitelistIcons.Children.OfType<Button>().Select(button => retainedTabs[button]).ToArray(),
                    Array.IndexOf(WhitelistIcons.Children.OfType<Button>().ToArray(), retainedResumeButton)));
        }
        finally { changingRetainedTabs = false; }
    }

    /// <summary>Checks whether an exact document identity is already represented by a session tab.</summary>
    internal bool HasTrackedApplication(RunningApplications.Entry entry, Apps? except = null) =>
        tabs.Values.Select(tab => tab.View).OfType<Apps>().Any(app => !ReferenceEquals(app, except) && app.TracksWindow(entry));

    /// <summary>Refreshes a native document tooltip and its temporary tab label after a caption change.</summary>
    internal void UpdateApplicationCaption(Apps application, string name, bool additional)
    {
        var entry = tabs.Values.FirstOrDefault(tab => ReferenceEquals(tab.View, application));
        if (entry.Button is null)
            return;
        entry.Button.ToolTip = name;
        if (additional && ToolTitle(entry.Button) is { } label)
        {
            UpdateToolName(entry.Button, name);
        }
    }

    /// <summary>Returns to an existing tab for the same verified document instead of acquiring it twice.</summary>
    internal bool ShowTrackedApplication(RunningApplications.Entry entry, Apps? except = null)
    {
        var existing = tabs.Values.Select(tab => tab.View).OfType<Apps>().FirstOrDefault(app => !ReferenceEquals(app, except) && app.TracksWindow(entry));
        if (existing is null)
            return false;
        ShowView(existing);
        return true;
    }

    /// <summary>Creates a session-local tool for an explicitly selected or verified direct-launch document.</summary>
    /// <param name="source">Selected application tab.</param>
    /// <param name="path">Exact configured executable path.</param>
    /// <param name="title">Original resource label.</param>
    /// <param name="entry">Verified document identity.</param>
    /// <param name="activate">Whether to switch to the tab immediately; startup siblings remain inactive.</param>
    internal void OpenAdditionalApplication(Apps source, string path, string title, RunningApplications.Entry entry, bool activate = true)
    {
        if (closing || activeTask is null || !ReferenceEquals(MainContentFrame.Content, source))
            throw new InvalidOperationException("The source application tab is no longer selected.");
        if (activate ? ShowTrackedApplication(entry) : HasTrackedApplication(entry))
            return;
        if (retainedTabs.Values.Count(item => item.Open) >= 32)
            throw new InvalidOperationException("The session tab limit was reached. Close an unused tab first.");
        string name = title + " · " + entry.Label;
        var application = new Apps(path, name);
        string key = Guid.NewGuid().ToString("N");
        Button? button = null;
        try
        {
            application.InitializeAdditionalWindow(entry, title);
            button = CreateToolButton(name, path, path);

            button.ToolTip = name;
            button.Click += (_, _) => ShowView(application);
            tabs.Add(key, (application, button));
            retainedTabs[button] = new RetainedWorkspaceTab("document", name, path, true);
            AddToolTab(button);
            if (activate)
            {
                ShowView(application);
                if (!ReferenceEquals(MainContentFrame.Content, application))
                    throw new InvalidOperationException("Could not release the original presentation before switching.");
            }
            else
                UpdateToolbarSelection(MainContentFrame.Content);
        }
        catch
        {
            tabs.Remove(key);
            if (button is not null)
                RemoveToolTab(button);
            ForgetTool(application);
            application.Dispose();
            UpdateToolbarSelection(MainContentFrame.Content);
            throw;
        }
    }

    /// <summary>Switches the visible view, restoring a hosted application before removing its native host.</summary>
    /// <param name="view">Next workspace view, or null.</param>
    private void ShowView(object? view)
    {
        if (ReferenceEquals(MainContentFrame.Content, view))
            return;
        if (MainContentFrame.Content is Apps application && !application.Deactivate() && view is not null)
        {
            Status.Text = "Could not release the embedded application. Use Release to desktop to retry before switching tabs.";
            return;
        }
        if (!NotebookAvailable(view) && NotebookPanel.Visibility == Visibility.Visible)
        {
            restoreNotebookOnTool = true;
            HideNotebook();
        }
        MainContentFrame.Content = view;
        if (NotebookAvailable(view) && restoreNotebookOnTool)
        {
            restoreNotebookOnTool = false;
            OpenNotebook();
        }
        if (view is UserControl tool && tabs.Values.Any(entry => ReferenceEquals(entry.View, tool)))
        {
            retainedResumeButton = tabs.Values.First(entry => ReferenceEquals(entry.View, tool)).Button;
            lastTool = tool;
            toolRecency.Remove(tool);
            toolRecency.Insert(0, tool);
        }
        if (view is Apps nextApplication)
            nextApplication.ActivateView();
        UpdateToolbarSelection(view);
        if (sessionLanding is not null && ReferenceEquals(view, sessionLanding))
            refreshLandingResources?.Invoke();
        ApplyCompactLayout();
        RefreshSessionIndicators();
        // The host handles initial desktop stacking. Do not queue foreground activation:
        // the user may already have selected the released window in the Windows shell.
        if (view is Choose_A_Task && IsActive)
            ConfigurationTab.Focus();
    }

    /// <summary>Opens a new website directly from the fixed workspace toolbar.</summary>
    private void OpenUrl_Click(object sender, RoutedEventArgs e) => PromptWorkspaceUrl();

    /// <summary>Accepts an explicitly entered URL from any active workspace view.</summary>
    /// <param name="source">Optional originating application, which must still be selected.</param>
    internal void PromptWorkspaceUrl(Apps? source = null)
    {
        if (closing || activeTask is null || (source is not null && !ReferenceEquals(MainContentFrame.Content, source)))
            return;
        if (retainedTabs.Values.Count(item => item.Open) >= 32)
        {
            Status.Text = "The session tab limit was reached. Close an open or retained view first.";
            return;
        }
        Guid sessionId = focusSessionId;
        object? previous = MainContentFrame.Content;
        var dialog = new Window { Title = "Open URL", Width = 560, MinWidth = 320, SizeToContent = SizeToContent.Height };
        var heading = WorkspaceDialog.Heading("Open URL", "Web", "Enter or paste a website address to open in a new workspace tab. HTTPS is used when the scheme is omitted.");
        var panel = new StackPanel();
        var input = new TextBox { Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(input, "Website address");
        panel.Children.Add(new Label { Content = "Website address", Target = input, Padding = new Thickness(0, 0, 0, 4) });
        panel.Children.Add(input);
        // Feedback lives in the pinned action band, never inside the scrolling form body.
        const string guidance = "Enter google.com or a full HTTP(S) address. Missing schemes default to HTTPS.";
        var message = new TextBlock { Text = guidance, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(message, System.Windows.Automation.AutomationLiveSetting.Polite);
        void Feedback(string text, bool error = false, string? detail = null)
        {
            message.Text = error ? "Error: " + text : text;
            message.FontWeight = error ? FontWeights.SemiBold : FontWeights.Normal;
            message.ToolTip = detail;
        }
        input.TextChanged += (_, _) => Feedback(guidance);
        var actions = WorkspaceDialog.Actions();
        var paste = new Button { Content = "Paste", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        WorkspaceIcons.SetGlyph(paste, "Copy");
        paste.Click += (_, _) =>
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    input.Text = Clipboard.GetText();
                    input.CaretIndex = input.Text.Length;
                    input.Focus();
                }
                else
                    Feedback("The clipboard does not contain text.", true);
            }
            catch (Exception exception) { Feedback("Could not read the clipboard. Try pasting again.", true, exception.Message); }
        };
        var open = new Button { Content = "Open in workspace", IsDefault = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        WorkspaceIcons.SetGlyph(open, "Web");
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        actions.Children.Add(paste);
        actions.Children.Add(open);
        actions.Children.Add(cancel);
        Uri? address = null;
        open.Click += (_, _) =>
        {
            if (!FocusTasks.TryEnteredWorkspaceWebUri(input.Text, out address))
            {
                Feedback("Enter a valid website address, such as google.com or https://google.com, without embedded credentials.", true);
                input.Focus();
                return;
            }
            dialog.DialogResult = true;
        };
        var footer = new StackPanel();
        footer.Children.Add(message);
        footer.Children.Add(actions);
        var root = WorkspaceDialog.Form(heading, panel, footer);
        WorkspacePicker.EnableActionArrows(root);
        dialog.Content = root;
        dialog.Loaded += (_, _) => input.Focus();
        if (WorkspaceDialog.Show(dialog, this) != true || address is null || closing ||
            activeTask is null || focusSessionId != sessionId || !ReferenceEquals(MainContentFrame.Content, previous))
            return;
        try { OpenWorkspaceLink(address); }
        catch (Exception exception) { Status.Text = "Could not open web link: " + exception.Message; }
    }

    /// <summary>Duplicates a selected browser's current address in an independent tab.</summary>
    /// <param name="source">Browser initiating the explicit action.</param>
    internal void DuplicateWorkspacePage(Browser source)
    {
        if (closing || activeTask is null || !ReferenceEquals(MainContentFrame.Content, source))
            return;
        if (!FocusTasks.TryWorkspaceWebUri(source.RetainedAddress, out Uri? address) || address is null)
        {
            Status.Text = "No valid HTTP or HTTPS address is available to duplicate.";
            return;
        }
        try { OpenWorkspaceLink(address); }
        catch (Exception exception) { Status.Text = "Could not duplicate page: " + exception.Message; }
    }

    /// <summary>Creates a retained temporary browser tab using the ordinary workspace lifecycle.</summary>
    /// <param name="address">Explicitly supplied HTTP(S) address.</param>
    private void OpenWorkspaceLink(Uri address)
    {
        if (closing || activeTask is null)
            throw new InvalidOperationException("There is no active task.");
        if (retainedTabs.Values.Count(item => item.Open) >= 32)
            throw new InvalidOperationException("The session tab limit was reached.");
        if (!FocusTasks.TryWorkspaceWebUri(address.AbsoluteUri, out _))
            throw new InvalidOperationException("Only HTTP and HTTPS links without embedded credentials are supported.");
        var popup = new Browser(this, address.AbsoluteUri, address.Host, temporary: true);
        string key = Guid.NewGuid().ToString("N");
        var button = CreateToolButton(address.Host, activeTask.BrowserIcon, address.AbsoluteUri);

        button.Click += (_, _) => ShowView(popup);
        tabs.Add(key, (popup, button));
        retainedTabs[button] = new RetainedWorkspaceTab("web", address.Host, address.AbsoluteUri, true, address.AbsoluteUri);
        AddToolTab(button);
        ShowView(popup);
        if (!ReferenceEquals(MainContentFrame.Content, popup))
        {
            ClosePopup(key);
            throw new InvalidOperationException("Could not release the original presentation before switching.");
        }
        _ = ObserveApplicationLinkAsync(key, popup, button);
    }

    /// <summary>Updates the temporary hyperlink tab after initialization, leaving visible initialization failures recoverable.</summary>
    private async Task ObserveApplicationLinkAsync(string key, Browser popup, Button button)
    {
        try
        {
            await popup.Ready;
            if (closing || !tabs.TryGetValue(key, out var entry) || !ReferenceEquals(entry.View, popup))
                return;
            var core = popup.Browse.CoreWebView2;
            core.WindowCloseRequested += (_, _) => Dispatcher.BeginInvoke(new Action(() => ClosePopup(key)));
            void UpdateTitle()
            {
                string title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? "Web link" : core.DocumentTitle;
                UpdateToolName(button, title);
            }
            core.DocumentTitleChanged += (_, _) => UpdateTitle();
            UpdateTitle();
        }
        catch (Exception exception)
        {
            if (!closing && tabs.ContainsKey(key))
                Status.Text = "Embedded link unavailable: " + exception.Message;
        }
    }

    /// <summary>Creates a new embedded view for a browser-requested window without losing its opener context.</summary>
    /// <param name="opener">Browser that requested the new window.</param>
    /// <param name="request">WebView2 popup request.</param>
    internal async Task OpenPopup(Browser opener, CoreWebView2NewWindowRequestedEventArgs request)
    {
        if (closing || activeTask is null || !tabs.Values.Any(tab => ReferenceEquals(tab.View, opener)))
        {
            request.Handled = true;
            return;
        }
        if (retainedTabs.Values.Count(item => item.Open) >= 32 || (request.Uri != "about:blank" && !FocusTasks.TryWebUri(request.Uri, out _)))
        {
            request.Handled = true;
            Status.Text = "An unsupported or excessive popup was declined. Open the page externally if needed.";
            return;
        }
        var popup = new Browser(this, null, "New tab");
        string key = Guid.NewGuid().ToString("N");
        var button = CreateToolButton("New tab", activeTask.BrowserIcon, request.Uri);
        button.Click += (_, _) => ShowView(popup);
        tabs.Add(key, (popup, button));
        retainedTabs[button] = new RetainedWorkspaceTab("web", "New tab", RetainedWorkspaceTab.RestorableAddress(request.Uri) ? request.Uri : "about:blank", true);
        AddToolTab(button);
        // Script-created/background popups retain opener context but do not interrupt another tool.
        if (request.IsUserInitiated && ReferenceEquals(MainContentFrame.Content, opener))
            ShowView(popup);
        else
            UpdateToolbarSelection(MainContentFrame.Content);
        try
        {
            await popup.Ready.WaitAsync(TimeSpan.FromSeconds(30));
            if (closing || !tabs.ContainsKey(key))
                return;
            if (!tabs.Values.Any(tab => ReferenceEquals(tab.View, opener)))
            {
                ClosePopup(key);
                return;
            }
            request.NewWindow = popup.Browse.CoreWebView2;
            popup.Browse.CoreWebView2.WindowCloseRequested += (_, _) => Dispatcher.BeginInvoke(new Action(() => ClosePopup(key)));
            popup.Browse.CoreWebView2.DocumentTitleChanged += (_, _) =>
            {
                string title = popup.Browse.CoreWebView2.DocumentTitle;
                if (string.IsNullOrWhiteSpace(title))
                    title = "New tab";
                UpdateToolName(button, title);

            };
        }
        catch (Exception exception)
        {
            if (tabs.Remove(key))
            {
                bool wasCurrent = ReferenceEquals(MainContentFrame.Content, popup);
                if (wasCurrent)
                    ShowView(null);
                ForgetTool(popup);
                RemoveToolTab(button);
                popup.Dispose();
                if (wasCurrent)
                    ReturnAfterClose();
                else
                    UpdateToolbarSelection(MainContentFrame.Content);
            }
            Status.Text = "Could not open the embedded tab: " + exception.Message;
        }
        finally
        {
            request.Handled = true;
        }
    }

    /// <summary>Removes a browser popup when its own page requests closure.</summary>
    /// <param name="key">Popup tab identity.</param>
    private void ClosePopup(string key)
    {
        if (!tabs.TryGetValue(key, out var entry) || entry.View is not Browser { IsPopup: true } popup)
            return;
        tabs.Remove(key);
        ForgetTool(entry.View);
        RemoveToolTab(entry.Button);
        if (ReferenceEquals(MainContentFrame.Content, popup))
            ReturnAfterClose();
        else
            UpdateToolbarSelection(MainContentFrame.Content);
        try { popup.Dispose(); }
        catch (Exception exception) { Debug.WriteLine("Popup cleanup: " + exception.Message); }
    }

    /// <summary>Closes cached views, including WebView2 resources, without terminating other programs.</summary>
    private void ClearTabs()
    {
        StopReminderSpeech();
        changingRetainedTabs = true;
        ClearNotebookWorkspace();
        retainedTabs.Clear();
        retainedResumeButton = null;
        savedWorkspaceSignature = null;
        workspaceRetentionError = null;
        notebookSaveTimer.Stop();
        restoreNotebookOnTool = false;
        HideNotebook();
        synchronizingNotebook = true;
        try
        {
            NotebookText.Clear();
            ResetNotebookStructureState();
            NotebookOutlinePanel.Visibility = Visibility.Collapsed;
            NotebookOutlineList.ItemsSource = null;
            NotebookSearchInput.Clear();
            NotebookSearchStatus.Text = "";
            NotebookSearchPanel.Visibility = Visibility.Collapsed;
            NotebookTask.Text = "";
            NotebookPreview.Document = new System.Windows.Documents.FlowDocument();
        }
        finally { synchronizingNotebook = false; }
        notebookCountSource = null;
        RefreshNotebookCounts();
        // Restore every external window while its WPF host still exists, before unloading any view.
        foreach (var application in tabs.Values.Select(entry => entry.View).OfType<Apps>().Distinct())
        {
            try
            {
                if (!application.PrepareForRelease())
                    Debug.WriteLine("External window restoration needs another attempt during disposal.");
            }
            catch (Exception exception)
            {
                Debug.WriteLine("External window release: " + exception.Message);
            }
        }
        ShowView(null);
        foreach (var entry in tabs.Values)
        {
            if (entry.View is not IDisposable disposable)
                continue;
            try
            {
                disposable.Dispose();
            }
            catch (Exception exception)
            {
                // Cleanup failures must not veto emergency recovery or prevent other tabs from being released.
                Debug.WriteLine("Workspace tab cleanup: " + exception.Message);
            }
        }
        tabs.Clear();
        toolRecency.Clear();
        lastTool = null;
        sessionLanding = null;
        refreshLanding = null;
        refreshLandingResources = null;
        focusDesk = null;
        refreshDesk = null;
        focusBlocks = Array.Empty<FocusBlock>();
        sprint.Clear();
        ResumeToolButton.Visibility = Visibility.Collapsed;
        WhitelistIcons.Children.Clear();
        RefreshTabManagerButton();
        changingRetainedTabs = false;
    }

    /// <summary>Manages the explicitly requested current-user Start menu shortcut independently of launch at sign-in.</summary>
    private void WindowsSearch_Click(object sender, RoutedEventArgs e)
    {
        if (closing) return;
        var dialog = new Window { Title = "Windows Search and Start menu", Width = 540, MinWidth = 320 };
        var body = new StackPanel();
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(status);
        var actions = WorkspaceDialog.Actions();
        Button? remove = null;
        void Refresh()
        {
            bool exists = WindowsSearchShortcut.Exists();
            status.Text = (exists ? "Start menu shortcut exists." : "No application shortcut registered.") + Environment.NewLine + WindowsSearchShortcut.Location;
            if (remove is not null) remove.IsEnabled = exists;
        }
        WorkspacePicker.Action(actions, "Add / update shortcut", "Add", () =>
        {
            try { WindowsSearchShortcut.Register(); Refresh(); status.Text += Environment.NewLine + "Windows Search indexing may take a little time."; }
            catch (Exception exception) { status.Text = "Could not register shortcut: " + exception.Message; }
        });
        remove = WorkspacePicker.Action(actions, "Remove shortcut", "Delete", () =>
        {
            if (!FocusDialog.Confirm(dialog, "Remove the Lockdown and Focus Start menu shortcut? The application and startup preference remain unchanged.", "Remove shortcut")) return;
            try { WindowsSearchShortcut.Remove(); Refresh(); }
            catch (Exception exception) { status.Text = "Could not remove shortcut: " + exception.Message; }
        });
        WorkspacePicker.Action(actions, "Done", "Check", () => dialog.DialogResult = false).IsCancel = true;
        try { Refresh(); } catch (Exception exception) { status.Text = exception.Message; }
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Search", "Register the running executable for the current Windows user. This does not launch at sign-in or start a task automatically."), body, actions);
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Refreshes the startup preference and its session-dependent availability.</summary>
    private void RefreshStartupButton()
    {
        StartupButton.IsEnabled = activeTask is null;
        try
        {
            StartupButton.Header = StartupPreference.IsRegistered() ? "Startup registered…" : "Startup not registered…";
        }
        catch (Exception exception)
        {
            StartupButton.Header = "Startup preference…";
            Status.Text = "Could not read startup preference: " + exception.Message;
        }
    }

    /// <summary>Changes the optional startup registration only outside an active task and after confirmation.</summary>
    private void Startup_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is not null)
            return;

        try
        {
            bool registered = StartupPreference.IsRegistered();
            string question = registered ?
                "Remove the Lockdown and Focus startup entry?" :
                "Open Lockdown and Focus automatically at Windows sign-in? It will open task selection. This preference is locked inside the app during a focus session. You can still disable it in Windows startup settings.";
            if (!FocusDialog.Confirm(this, question, "Launch at sign-in"))
                return;

            StartupPreference.Set(!registered);
            RefreshStartupButton();
            Status.Text = registered ? "Startup entry removed." : "Startup entry registered. Windows startup settings may independently disable it.";
        }
        catch (Exception exception)
        {
            Status.Text = "Could not change startup preference: " + exception.Message;
        }
    }

    /// <summary>Reopens the last cached tool without changing the task.</summary>
    private void ResumeTool_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is not null && lastTool is not null && tabs.Values.Any(entry => ReferenceEquals(entry.View, lastTool)))
            ShowView(lastTool);
    }

    /// <summary>Returns to task selection.</summary>
    private void SwitchUser_Click(object sender, RoutedEventArgs e) => ShowSelector();

    /// <summary>Reloads the local file without modifying an active session.</summary>
    private void ReloadTasks_Click(object sender, RoutedEventArgs e)
    {
        ReloadTasks();
        ShowSelector();
    }

    /// <summary>Opens the in-app task file editor with validation before saving.</summary>
    private void EditTasks_Click(object sender, RoutedEventArgs e) => OpenTaskEditor(false);

    /// <summary>Opens the advanced raw CSV editor explicitly.</summary>
    private void EditRawTasks_Click(object sender, RoutedEventArgs e) => OpenTaskEditor(true);

    /// <summary>Opens only one editor, using raw repair mode when the input is malformed.</summary>
    /// <param name="raw">Whether raw editing was explicitly requested.</param>
    private void OpenTaskEditor(bool raw)
    {
        try
        {
            string? original = File.Exists(configPath) ? File.ReadAllText(configPath) : null;
            string text = original ?? FocusTasks.Example;
            Window editor = raw || FocusTasks.Parse(text).Problems.Count > 0
                ? new TaskConfigurationWindow(configPath, original, text)
                : new InteractiveTaskWindow(configPath, original, text, focusStore, activeTask?.TaskName);
            if (WorkspaceDialog.Show(editor, this) == true)
            {
                ReloadTasks();
                ShowSelector();
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Status.Text = "Could not open configuration: " + exception.Message;
        }
    }

    /// <summary>Closes the selected view, allowing configured tools to be opened again.</summary>
    private void CloseTab_Click(object sender, RoutedEventArgs e)
    {
        var match = tabs.Values.FirstOrDefault(entry => ReferenceEquals(entry.View, MainContentFrame.Content));
        if (match.Button is not null)
            CloseToolView(match.Button);
    }

    /// <summary>Closes one cached view, retaining configured tool buttons and preserving unrelated active tools.</summary>
    /// <param name="button">Exact resource button identifying the cached view.</param>
    /// <param name="navigate">Whether to immediately return to a surviving tool if the active view closes.</param>
    /// <returns>True if the view is gone; false if restoration failed.</returns>
    private bool CloseToolView(Button button, bool navigate = true)
    {
        var match = tabs.FirstOrDefault(pair => ReferenceEquals(pair.Value.Button, button));
        if (match.Key is null)
        {
            if (retainedTabs.TryGetValue(button, out var saved))
            {
                if (saved.Kind == "web")
                    RememberClosedWebsite(saved.Address ?? saved.Target, saved.Name);
                if (saved.Configured)
                    retainedTabs[button] = saved with { Open = false, Address = null };
                else
                    RemoveToolTab(button);
                if (ReferenceEquals(retainedResumeButton, button)) retainedResumeButton = null;
                refreshLandingResources?.Invoke();
                SaveRetainedTabs();
            }
            return true;
        }
        bool current = ReferenceEquals(match.Value.View, MainContentFrame.Content);
        if (match.Value.View is Apps app && !app.Deactivate())
        {
            Status.Text = "Could not release the application. Retry Release to desktop before closing its tab.";
            return false;
        }
        if (match.Value.View is Browser { IsPopup: true } popup)
            RememberClosedWebsite(popup.RetainedAddress, System.Windows.Automation.AutomationProperties.GetName(button));
        if (current)
            ShowView(null);
        tabs.Remove(match.Key);
        ForgetTool(match.Value.View);
        if (retainedTabs.TryGetValue(button, out var descriptor) && descriptor.Configured)
            retainedTabs[button] = descriptor with { Open = false, Address = null };
        if (ReferenceEquals(retainedResumeButton, button)) retainedResumeButton = null;
        if (match.Value.View is Browser { IsPopup: true } or Apps { IsAdditionalWindow: true })
            RemoveToolTab(button);
        try
        {
            if (match.Value.View is IDisposable disposable)
                disposable.Dispose();
        }
        catch (Exception exception) { Status.Text = "Tab cleanup: " + exception.Message; }
        if (current && navigate)
            ReturnAfterClose();
        else
            UpdateToolbarSelection(MainContentFrame.Content);
        refreshLandingResources?.Invoke();
        SaveRetainedTabs();
        return true;
    }

    /// <summary>Ends the current task through the same typed verification workflow.</summary>
    private void EndSession_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null || !ConfirmExitPrompt(false))
            return;
        if (taskCheckpointPending)
            SaveTaskCheckpoint();
        SaveRetainedTabs();
        string? taskProblem = taskCheckpointError ?? workspaceRetentionError;
        string? historyProblem = RecordFocusSession("Ended session");
        ClearInterruptedRecoveryMarker();
        keyboardHook.Stop();
        StopReminderSpeech();
        session.Reset();
        studyPlan = StudyPlan.Empty;
        activeTask = null;
        taskPalette = null;
        RefreshWorkspacePalette();
        sprint.Clear();
        progress = FocusProgress.Empty;
        companion = FocusCompanion.Empty;
        taskCheckpointError = null;
        taskCheckpointPending = false;
        undoStepIndex = -1;
        breaks = new FocusBreakClock();
        breakContext = null;
        BreakReturnCard.Visibility = Visibility.Collapsed;
        focusSessionId = Guid.Empty;
        recentWorkspaceCommands.Clear();
        exitPuzzle = null;
        exitCabinet = null;
        historySaved = null;
        historyError = historyProblem;
        nextCheckIn = null;
        RefreshSessionIndicators();
        RefreshStartupButton();
        ReleaseRestrictionsButton.IsEnabled = false;
        ClearTabs();
        InstructionsTitle.Text = "Choose a task";
        InstructionsTextBlock.Text = "Select a task to begin.";
        ApplyCompactLayout();
        Status.Text = "Session ended. Hosted applications were released." + (historyProblem is null ? "" : " " + historyProblem) +
            (taskProblem is null ? "" : " " + taskProblem) + (localDataSafetyError is null ? "" : " " + localDataSafetyError);
        ShowSelector();
    }

    /// <summary>Routes ordinary close requests through the typed verification screen.</summary>
    /// <param name="sender">Window being closed.</param>
    /// <param name="e">Cancelable close request.</param>
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (allowClose)
        {
            closing = true;
            keyboardHook.Stop();
            SaveRetainedTabs();
            if (taskCheckpointPending)
                SaveTaskCheckpoint();
            RecordFocusSession(focusExitOutcome);
            ClearInterruptedRecoveryMarker();
            ClearTabs();
            return;
        }
        e.Cancel = true;
        if (exitPending)
            return;
        exitPending = true;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            exitPending = false;
            RequestExit();
        }), DispatcherPriority.Normal);
    }

    /// <summary>Never prevents Windows logoff or shutdown.</summary>
    /// <param name="sender">Current application.</param>
    /// <param name="e">Operating system session-ending event.</param>
    private void OnSessionEnding(object sender, SessionEndingCancelEventArgs e)
    {
        ClearInterruptedRecoveryMarker();
        keyboardHook.Stop();
        focusExitOutcome = "Windows session ending";
        allowClose = true;
    }

    /// <summary>Retains the optional exit-review puzzle for the current session.</summary>
    private FocusExitPuzzleSpec? exitPuzzle;

    /// <summary>Initial cabinet board retained for repeat attempts within the same session.</summary>
    private InscryptionSliderBoard? exitCabinet;

    /// <summary>Displays the typed normal exit or session-end confirmation.</summary>
    /// <param name="exit">True to request closing the workspace; false to request ending the current session.</param>
    /// <returns>True only after the final typed declaration. Cancellation and emergency routing return false.</returns>
    private bool ConfirmExitPrompt(bool exit)
    {
        string name = FocusTasks.ResolveDisplayName(activeName);
        string task = activeTask?.TaskName ?? "General Session";
        string action = exit ? "exit" : "end this session";
        string prompt = exitPrompts.Next(name, task, action);
        var dialog = new Window
        {
            Owner = this,
            Title = exit ? "Exit verification" : "End session verification",
            Width = 780,
            MinWidth = 360,
            SizeToContent = SizeToContent.Height,
            MaxHeight = SystemParameters.WorkArea.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };
        // The shared dialog host scales this container once. Stage changes retain the transform.
        var stage = new ContentControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Focusable = false
        };
        dialog.Content = stage;
        bool emergency = false;
        void RequestEmergency()
        {
            emergency = true;
            dialog.DialogResult = false;
        }
        int resumeSprintMinutes = 0;
        bool resumeWithBreak = false;
        bool resumeExistingSprint = false;
        Guid reviewSession = focusSessionId;
        if (activeTask is not null)
        {
            bool onBreak = breaks.Started is not null;
            TimeSpan nonBreak = session.Elapsed - breaks.TotalAt(session.Elapsed);
            void Return() => dialog.DialogResult = false;
            Action<int>? startSprint = !sprint.IsRunning(nonBreak) ? minutes =>
            {
                resumeSprintMinutes = minutes;
                Return();
            } : null;
            Action? resumePausedSprint = onBreak && sprint.IsRunning(nonBreak) ? () =>
            {
                resumeExistingSprint = true;
                Return();
            } : null;
            void Rest()
            {
                resumeWithBreak = true;
                Return();
            }
            string firstInvitation = FocusExitPrompts.Certainty(progress, companion, onBreak, false, Random.Shared);
            string finalInvitation = FocusExitPrompts.Certainty(progress, companion, onBreak, true, Random.Shared);
            void ShowFinal() => stage.Content = new FocusExitChallenge(true, onBreak, finalInvitation,
                startSprint, Rest, ShowDeclaration, Return, RequestEmergency, resumePausedSprint);
            void ShowCertainty() => stage.Content = new FocusExitChallenge(false, onBreak, firstInvitation,
                startSprint, Rest, ShowFinal, Return, RequestEmergency, resumePausedSprint);
            void ShowCabinet()
            {
                exitCabinet ??= InscryptionSliderBoard.Practice(Random.Shared);
                var cabinet = new InscryptionSliderView(exitCabinet, ShowCertainty, Return, RequestEmergency,
                    heading: "2 of 5 · Inscryption cabinet", continuationLabel: "Continue to certainty check", announce: AllowLocalAnnouncement);
                cabinet.AddAlternativePuzzle(() =>
                {
                    exitPuzzle ??= FocusExitPuzzleSpec.Generate(Random.Shared);
                    stage.Content = new FocusExitPuzzle(exitPuzzle, ShowCertainty, Return, RequestEmergency,
                        "Continue to certainty check", () => stage.Content = cabinet, AllowLocalAnnouncement);
                });
                stage.Content = cabinet;
            }
            void ShowDeclaration() => stage.Content = new ConfirmExit(prompt, () => dialog.DialogResult = true, Return, RequestEmergency,
                "5 of 5 · Type the statement to confirm", exit ? "Exit workspace" : "End session");
            Action? micro = startSprint is { } start ? () => start(2) : null;
            stage.Content = new FocusExitReview(task, progress, companion, studyPlan, session.Elapsed, breaks.TotalAt(session.Elapsed),
                focusStore, ShowCabinet, Return, RequestEmergency, onBreak, micro, Rest, resumePausedSprint);
        }
        else
            stage.Content = new ConfirmExit(prompt, () => dialog.DialogResult = true, () => dialog.DialogResult = false, RequestEmergency);
        bool confirmed = WorkspaceDialog.Show(dialog, this) == true;
        if (!confirmed && !emergency && !closing && activeTask is not null && focusSessionId == reviewSession)
        {
            if (resumeSprintMinutes > 0)
            {
                if (breaks.Started is not null)
                    Break_Click(this, new RoutedEventArgs());
                sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), resumeSprintMinutes);
                RefreshSessionIndicators();
            }
            else if (resumeExistingSprint && breaks.Started is not null)
                Break_Click(this, new RoutedEventArgs());
            else if (resumeWithBreak && breaks.Started is null)
                Break_Click(this, new RoutedEventArgs());
        }
        if (emergency)
        {
            EmergencyExit();
            return false;
        }
        return confirmed;
    }

    /// <summary>Executes a normal exit only after the typed confirmation.</summary>
    private void RequestExit()
    {
        if (closing || exitPending)
            return;
        exitPending = true;
        try
        {
            if (ConfirmExitPrompt(true))
            {
                allowClose = true;
                Close();
            }
        }
        finally
        {
            exitPending = false;
        }
    }

    /// <summary>Opens a task-independent typed emergency exit confirmation.</summary>
    /// <remarks>Windows Task Manager and operating-system session termination remain independent recovery paths.</remarks>
    private void EmergencyExit()
    {
        if (closing)
            return;
        bool previousPending = exitPending;
        exitPending = true;
        try
        {
            var dialog = new Window
            {
                Owner = this,
                Title = "Emergency exit verification",
                Width = 600,
                MinWidth = 360,
                SizeToContent = SizeToContent.Height,
                MaxHeight = SystemParameters.WorkArea.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false
            };
            dialog.Content = new ConfirmExit("I acknowledge that my task may be unfinished, and I choose to exit Lockdown and Focus now.",
                () => dialog.DialogResult = true, () => dialog.DialogResult = false, null);
            if (WorkspaceDialog.Show(dialog, this) != true)
                return;
            focusExitOutcome = "Emergency exit";
            allowClose = true;
            Close();
        }
        finally
        {
            exitPending = previousPending;
        }
    }

    /// <summary>Opens the ordinary exit verification.</summary>
    private void Exit_Click(object sender, RoutedEventArgs e) => RequestExit();

    /// <summary>Opens the separate typed emergency exit prompt.</summary>
    private void EmergencyExit_Click(object sender, RoutedEventArgs e) => EmergencyExit();
}
