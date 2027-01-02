using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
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
        var objective = Line(30, FontWeights.Normal);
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
        WorkspacePicker.Action(instructionActions, "Copy instructions", "Copy", () => WorkspacePicker.CopyText(MarkdownField.GetSource(instructionText), message => Status.Text = message));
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
            MarkdownField.SetSource(objective, string.IsNullOrWhiteSpace(next) ? "Choose one useful next step" : next);
            MarkdownField.SetSource(intention, IntentionSummary());
            MarkdownField.SetSource(deskPlan, PlanLabel);
            MarkdownField.SetSource(milestone, milestones.Summary(progress, companion));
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
            MarkdownField.SetSource(instructionText, Personalize(activeTask?.Instructions ?? ""));
            deskGoalBar.Visibility = goal.Visibility;
            deskGoalBar.Value = hasGoal ? Math.Clamp(100.0 * progress.Completed / progress.Target, 0, 100) : 0;
            MarkdownField.SetSource(goal, $"Recorded goal: {progress.Completed}/{progress.Target} {progress.Unit} · " +
                (progress.IsComplete ? "Goal reached" : $"{progress.Remaining} remaining") +
                (progress.MinimumTarget is int minimum ? progress.IsMinimumReached ? $" · minimum stopping point {minimum} reached" : $" · minimum stopping point {minimum} ({progress.MinimumRemaining} to go)" : ""));
            MarkdownField.SetSource(deskSessionPlan, SessionPlanLine);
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
}
