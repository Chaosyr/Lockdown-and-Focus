using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Session;
using System.Windows;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Session identity whose reminder deadlines are currently displayed.</summary>
    private Guid reminderSession;
    /// <summary>Optional elapsed-time deferral for the break cue only.</summary>
    private TimeSpan? breakReminderDeferredUntil;
    /// <summary>Last observed break deadline, used to invalidate deferrals.</summary>
    private TimeSpan? breakReminderDeadline;
    /// <summary>Previously displayed flags, used to announce transitions only.</summary>
    private FocusReminderKind shownReminders;
    /// <summary>Next intention reminder in working (non-break) elapsed time.</summary>
    private TimeSpan? intentionReminderAt;
    /// <summary>Last configured interval; negative denotes an uninitialized session.</summary>
    private int intentionReminderInterval = -1;
    /// <summary>Whether the current intention deadline already produced an announcement.</summary>
    private bool announcedIntentionReminder;

    /// <summary>Displays all currently due voluntary timers without moving focus or covering an embedded tool.</summary>
    /// <param name="elapsed">Total elapsed session time.</param>
    /// <param name="breakTime">Elapsed voluntary break time, including an active break.</param>
    /// <param name="checkInDue">Whether the existing progress check-in is due.</param>
    private void RefreshFocusReminders(TimeSpan elapsed, TimeSpan breakTime, bool checkInDue)
    {
        if (reminderSession != focusSessionId)
        {
            reminderSession = focusSessionId;
            breakReminderDeferredUntil = breakReminderDeadline = null;
            shownReminders = FocusReminderKind.None;
            intentionReminderAt = null;
            intentionReminderInterval = -1;
            announcedIntentionReminder = false;
        }
        bool onBreak = breaks.Started is not null;
        TimeSpan working = elapsed - breakTime;
        int interval = workspacePreferences.IntentionReminderMinutes;
        if (intentionReminderInterval != interval)
        {
            intentionReminderInterval = interval;
            intentionReminderAt = interval > 0 ? working + TimeSpan.FromMinutes(interval) : null;
            announcedIntentionReminder = false;
        }
        bool intentionDue = intentionReminderAt is TimeSpan intentionDeadline && working >= intentionDeadline &&
            !string.IsNullOrWhiteSpace(companion.Intention);
        TimeSpan? deadline = onBreak ? breaks.Ends : breaks.Due;
        if (deadline != breakReminderDeadline)
        {
            breakReminderDeadline = deadline;
            breakReminderDeferredUntil = null;
            breakSuggestionDismissed = false;
        }
        var due = FocusReminderState.Evaluate(!closing && activeTask is not null, checkInDue, onBreak,
            deadline is TimeSpan end && elapsed >= end, sprint.IsElapsed(elapsed - breakTime),
            breakReminderDeferredUntil is TimeSpan deferred && elapsed < deferred, intentionDue);
        bool checkIn = due.HasFlag(FocusReminderKind.CheckIn);
        bool breakDue = due.HasFlag(FocusReminderKind.BreakSuggested) || due.HasFlag(FocusReminderKind.BreakElapsed);
        bool sprintDone = due.HasFlag(FocusReminderKind.SprintElapsed);
        CheckInReminderRow.Visibility = checkIn ? Visibility.Visible : Visibility.Collapsed;
        BreakReminderRow.Visibility = breakDue ? Visibility.Visible : Visibility.Collapsed;
        SprintReminderRow.Visibility = sprintDone ? Visibility.Visible : Visibility.Collapsed;
        bool resume = due.HasFlag(FocusReminderKind.BreakElapsed);
        BreakReminderText.Text = resume ? "Your suggested break has elapsed. Ready to resume?" : "Time for an optional break.";
        BreakReminderAction.Content = resume ? "Resume work" : "Take a break";
        RefreshBreakSuggestion(breakDue, resume);
        IntentionReminderRow.Visibility = due.HasFlag(FocusReminderKind.Intention) ? Visibility.Visible : Visibility.Collapsed;
        if (due.HasFlag(FocusReminderKind.Intention))
        {
            string intention = "Intention: " + companion.Intention;
            if (IntentionReminderText.Text != intention)
                MarkdownField.SetSource(IntentionReminderText, intention);
            IntentionReminderText.ToolTip = IntentionSummary();
        }
        FocusReminderStrip.Visibility = due == FocusReminderKind.None ? Visibility.Collapsed : Visibility.Visible;
        // Announce a new reminder once, without stealing keyboard focus, flashing or repeatedly sounding.
        var newlyDue = due & ~shownReminders;
        shownReminders = due;
        if (announcedIntentionReminder)
            newlyDue &= ~FocusReminderKind.Intention;
        if (!resume && (newlyDue.HasFlag(FocusReminderKind.BreakSuggested) || newlyDue.HasFlag(FocusReminderKind.BreakElapsed)))
        {
            breakSuggestionIndex++;
            breakSuggestionDismissed = false;
            RefreshBreakSuggestion(breakDue, resume);
        }
        if (newlyDue.HasFlag(FocusReminderKind.Intention))
            announcedIntentionReminder = true;
        RecordReminderNotifications(newlyDue);
        SpeakFocusReminders(newlyDue);
        if (newlyDue != FocusReminderKind.None)
        {
            bool intention = newlyDue.HasFlag(FocusReminderKind.Intention);
            bool breakCue = newlyDue.HasFlag(FocusReminderKind.BreakSuggested) || newlyDue.HasFlag(FocusReminderKind.BreakElapsed);
            bool checkInCue = newlyDue.HasFlag(FocusReminderKind.CheckIn);
            bool sprintCue = newlyDue.HasFlag(FocusReminderKind.SprintElapsed);
            string announcement = intention && breakCue ? "Intention and break reminders are ready." :
                intention ? "Intention reminder is ready." :
                breakCue ? (newlyDue.HasFlag(FocusReminderKind.BreakElapsed) ? "Suggested break has elapsed. Resume when ready." : "Optional break reminder is ready.") :
                sprintCue ? "Optional sprint has ended." :
                checkInCue ? "Check-in reminder is ready." : "Focus reminder is ready.";
            AnnounceStatus(StatusAnnouncementKind.Reminder, announcement);
        }
    }

    /// <summary>Acknowledges a voluntary cue and schedules the next working-time interval.</summary>
    private void IntentionReminderContinue_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null || intentionReminderInterval <= 0)
            return;
        TimeSpan elapsed = session.Elapsed;
        intentionReminderAt = elapsed - breaks.TotalAt(elapsed) + TimeSpan.FromMinutes(intentionReminderInterval);
        announcedIntentionReminder = false;
        RefreshSessionIndicators();
    }

    /// <summary>Opens the existing intention editor only after an explicit request.</summary>
    private void IntentionReminderReview_Click(object sender, RoutedEventArgs e)
    {
        if (!closing && activeTask is not null)
            OpenFocusTools(FocusToolsPage.Intention);
    }

    /// <summary>Defers only the visual break reminder; the existing timer and recorded break remain unchanged.</summary>
    private void BreakReminderLater_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null) return;
        breakReminderDeferredUntil = session.Elapsed + TimeSpan.FromMinutes(5);
        RefreshSessionIndicators();
    }
}
