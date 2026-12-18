using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Exact resource group identity; null selects all groups and empty selects ungrouped.</summary>
    private sealed record DashboardGroupChoice(string Label, string? Value);
    /// <summary>Builds optional, non-persistent dashboard controls using the existing session clocks and navigation.</summary>
    /// <param name="column">Dashboard column receiving the controls.</param>
    /// <param name="home">Whether to expose the home dashboard's quick sprint controls.</param>
    /// <returns>Refresh callback for the active dashboard only.</returns>
    private Action BuildDashboardSessionDetails(Panel column, bool home)
    {
        var section = WorkspaceDashboard.Section(column, "Session at a glance", "Elapsed time is not a measurement of activity.");
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        section.Children.Add(summary);
        var wallClock = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8), FontWeight = FontWeights.SemiBold };
        section.Children.Add(wallClock);
        var sprintStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };
        section.Children.Add(sprintStatus);
        var sprintBar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 8, Margin = new Thickness(0, 0, 0, 8) };
        WorkspaceDashboard.Accent(sprintBar);
        System.Windows.Automation.AutomationProperties.SetName(sprintBar, "Optional sprint progress");
        section.Children.Add(sprintBar);
        var presets = new WrapPanel();
        section.Children.Add(presets);
        foreach (int minutes in new[] { 5, 10, 25, 45, 60 })
        {
            if (!home)
                break;
            WorkspacePicker.Action(presets, $"{minutes} min", "Play", () =>
            {
                if (!closing && activeTask is not null && breaks.Started is null &&
                    sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), minutes))
                    RefreshSessionIndicators();
            });
        }
        if (home)
            WorkspacePicker.Action(presets, "Custom…", "Edit", ShowCustomSprint);
        var controls = new WrapPanel();
        section.Children.Add(controls);
        var clear = WorkspacePicker.Action(controls, "Cancel sprint", "Close", () =>
        {
            if (closing || activeTask is null)
                return;
            sprint.Clear();
            RefreshSessionIndicators();
        });
        if (home)
        {
            WorkspacePicker.Action(controls, "Soundscape mixer…", "Volume", ShowAmbientMixer);
            WorkspacePicker.Action(controls, "Media controls", "Play", ToggleMediaStrip);
        }
        return () =>
        {
            TimeSpan elapsed = session.Elapsed;
            TimeSpan breakTime = breaks.TotalAt(elapsed);
            TimeSpan nonBreak = elapsed - breakTime;
            bool onBreak = breaks.Started is not null;
            bool hasSprint = sprint.Deadline is not null;
            bool running = sprint.IsRunning(nonBreak);
            wallClock.Visibility = workspacePreferences.ShowLocalClock ? Visibility.Visible : Visibility.Collapsed;
            if (workspacePreferences.ShowLocalClock)
            {
                var now = DateTimeOffset.Now;
                string local = $"Local: {FormatLocalTime(now)} · {now:ddd, d MMM}";
                if (wallClock.Text != local) wallClock.Text = local;
            }
            summary.Visibility = workspacePreferences.ShowClock ? Visibility.Visible : Visibility.Collapsed;
            if (workspacePreferences.ShowClock)
                summary.Text = $"Session elapsed: {ClockText(elapsed)}\nNon-break elapsed: {ClockText(nonBreak)}\nRecorded breaks: {ClockText(breakTime)} ({breaks.Count})\nCurrent working interval: {ClockText(breaks.IntervalAt(elapsed))}";
            sprintStatus.Visibility = sprintBar.Visibility = home && hasSprint ? Visibility.Visible : Visibility.Collapsed;
            if (home && hasSprint)
            {
                sprintStatus.Text = running ? $"Sprint remaining: {ClockText(sprint.Remaining(nonBreak))}" + (onBreak ? " (paused)" : "") :
                    "Sprint elapsed. Continue or stop whenever ready.";
                sprintBar.Value = 100 * (1 - sprint.Remaining(nonBreak).TotalSeconds / sprint.Duration.TotalSeconds);
            }
            presets.Visibility = home ? Visibility.Visible : Visibility.Collapsed;
            presets.IsEnabled = !running && !onBreak;
            clear.Visibility = home && hasSprint ? Visibility.Visible : Visibility.Collapsed;
            clear.Content = running ? "Cancel sprint" : "Dismiss timer";
            section.Visibility = home || workspacePreferences.ShowClock || workspacePreferences.ShowLocalClock ? Visibility.Visible : Visibility.Collapsed;
        };
    }

    /// <summary>Adds the same voluntary planning shortcuts to both dashboards.</summary>
    private Action BuildDashboardPlanning(Panel column)
    {
        var section = WorkspaceDashboard.Section(column, "Focus planning", "Plan a few small actions, estimate your pace or leave yourself a checkpoint.");
        var actions = new WrapPanel();
        section.Children.Add(actions);
        var overview = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        section.Children.Insert(section.Children.Count - 1, overview);
        WorkspacePicker.Action(actions, "Focus block queue…", "Tasks", ShowFocusBlocks);
        WorkspacePicker.Action(actions, "Weekly planning board…", "Calendar", ShowWeeklyPlanningBoard);
        WorkspacePicker.Action(actions, "Estimate vs elapsed…", "Info", ShowEstimateReview);
        WorkspacePicker.Action(actions, "End-of-day review…", "Copy", ShowEndOfDayReview);
        WorkspacePicker.Action(actions, "Subtasks & dependencies…", "Check", () => ShowProgressDetails(ProgressDetailsSection.Subtasks));
        WorkspacePicker.Action(actions, "Correction ledger…", "History", () => ShowProgressDetails(ProgressDetailsSection.Corrections));
        WorkspacePicker.Action(actions, "Milestone notes…", "Note", () => ShowProgressDetails(ProgressDetailsSection.Milestones));
        var next = WorkspacePicker.Action(actions, "Use next planned action", "Play", UseNextPlannedAction);
        WorkspacePicker.Action(actions, "Find actions…", "Search", ShowCommandCenter);
        WorkspacePicker.Action(actions, "Find notebook pages…", "Search", ShowNotebookPageFinder);
        WorkspacePicker.Action(actions, "Pace calculator…", "Info", ShowFocusPace);
        WorkspacePicker.Action(actions, "Reset & checkpoint…", "Refresh", ShowFocusCheckpoint);
        WorkspacePicker.Action(actions, "Flashcard decks…", "Note", ShowFlashcardDecks);
        WorkspacePicker.Action(actions, "Study review…", "Play", ShowStudyReviewMode);
        WorkspacePicker.Action(actions, "Cloze exercises…", "Note", ShowClozeExercises);
        WorkspacePicker.Action(actions, "Vocabulary notebook…", "Note", ShowVocabularyNotebook);
        WorkspacePicker.Action(actions, "Practice test builder…", "Play", ShowPracticeTests);
        WorkspacePicker.Action(actions, "Evidence cards…", "Note", ShowEvidenceCards);
        WorkspacePicker.Action(actions, "Research questions…", "Note", ShowResearchQuestions);
        WorkspacePicker.Action(actions, "Citation passages…", "Forward", ShowCitationNavigator);
        WorkspacePicker.Action(actions, "Passage comments…", "Note", ShowPassageComments);
        WorkspacePicker.Action(actions, "Source comparison…", "List", ShowSourceComparison);
        WorkspacePicker.Action(actions, "Reading desk…", "Note", ShowReadingDesk);
        WorkspacePicker.Action(actions, "Research export bundle…", "Save", ShowResearchExportBundle);
        WorkspacePicker.Action(actions, "Research capture inbox…", "Note", ShowResearchInbox);
        WorkspacePicker.Action(actions, "Concept relationship board…", "List", ShowConceptBoard);
        WorkspacePicker.Action(actions, "Search all retained notes…", "Search", ShowRetainedNoteSearch);
        WorkspacePicker.Action(actions, "Task handoff…", "Copy", ShowTaskHandoff);
        WorkspacePicker.Action(actions, "Parking triage…", "Tasks", ShowParkingTriage);
        WorkspacePicker.Action(actions, "Session retrospective…", "Note", ShowSessionRetrospective);
        WorkspacePicker.Action(actions, "Session scratchpad…", "Note", ShowScratchpad);
        WorkspacePicker.Action(actions, "Workspace layouts…", "Appearance", ShowLayoutProfiles);
        return () =>
        {
            var pending = focusBlocks.FirstOrDefault(block => !block.Completed);
            string text = focusBlocks.Length == 0 ? "No planned blocks." :
                $"{focusBlocks.Count(block => block.Completed)}/{focusBlocks.Length} blocks marked complete · {focusBlocks.Where(block => !block.Completed).Sum(block => (long)block.Minutes)} min planned remaining" +
                (pending is null ? "" : "\nNext planned: " + pending.Title);
            if (overview.Text != text) overview.Text = text;
            next.IsEnabled = pending is not null;
        };
    }
}
