using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private Guid reminderSession;
    private TimeSpan? breakReminderDeferredUntil;
    private TimeSpan? breakReminderDeadline;
    private FocusReminderKind shownReminders;

    /// <summary>Displays all currently due voluntary timers without moving focus or covering an embedded tool.</summary>
    private void RefreshFocusReminders(TimeSpan elapsed, TimeSpan breakTime, bool checkInDue)
    {
        if (reminderSession != focusSessionId)
        {
            reminderSession = focusSessionId;
            breakReminderDeferredUntil = breakReminderDeadline = null;
            shownReminders = FocusReminderKind.None;
        }
        bool onBreak = breaks.Started is not null;
        TimeSpan? deadline = onBreak ? breaks.Ends : breaks.Due;
        if (deadline != breakReminderDeadline)
        {
            breakReminderDeadline = deadline;
            breakReminderDeferredUntil = null;
        }
        var due = FocusReminderState.Evaluate(activeTask is not null, checkInDue, onBreak,
            deadline is TimeSpan end && elapsed >= end, sprint.IsElapsed(elapsed - breakTime),
            breakReminderDeferredUntil is TimeSpan deferred && elapsed < deferred);
        bool checkIn = due.HasFlag(FocusReminderKind.CheckIn);
        bool breakDue = due.HasFlag(FocusReminderKind.BreakSuggested) || due.HasFlag(FocusReminderKind.BreakElapsed);
        bool sprintDone = due.HasFlag(FocusReminderKind.SprintElapsed);
        CheckInReminderRow.Visibility = checkIn ? Visibility.Visible : Visibility.Collapsed;
        BreakReminderRow.Visibility = breakDue ? Visibility.Visible : Visibility.Collapsed;
        SprintReminderRow.Visibility = sprintDone ? Visibility.Visible : Visibility.Collapsed;
        bool resume = due.HasFlag(FocusReminderKind.BreakElapsed);
        BreakReminderText.Text = resume ? "Your suggested break has elapsed. Ready to resume?" : "Time for an optional break.";
        BreakReminderAction.Content = resume ? "Resume work" : "Take a break";
        FocusReminderStrip.Visibility = due == FocusReminderKind.None ? Visibility.Collapsed : Visibility.Visible;
        // Announce a new reminder once, without stealing keyboard focus, flashing or repeatedly sounding.
        var newlyDue = due & ~shownReminders;
        shownReminders = due;
        RecordReminderNotifications(newlyDue);
        SpeakFocusReminders(newlyDue);
        if (newlyDue != FocusReminderKind.None && UIElementAutomationPeer.CreatePeerForElement(FocusReminderStrip) is { } peer)
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    /// <summary>Defers only the visual break reminder; the existing timer and recorded break remain unchanged.</summary>
    private void BreakReminderLater_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null) return;
        breakReminderDeferredUntil = session.Elapsed + TimeSpan.FromMinutes(5);
        RefreshSessionIndicators();
    }
}
