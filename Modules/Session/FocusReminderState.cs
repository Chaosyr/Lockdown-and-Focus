namespace Lockdown_and_Focus.Session;

/// <summary>Independent voluntary reminder types; multiple reminders may be visible simultaneously.</summary>
[Flags]
internal enum FocusReminderKind
{
    /// <summary>No due reminder.</summary>
    None = 0,
    /// <summary>Self-reported progress check-in is due.</summary>
    CheckIn = 1,
    /// <summary>Optional work break is suggested.</summary>
    BreakSuggested = 2,
    /// <summary>Suggested break duration elapsed.</summary>
    BreakElapsed = 4,
    /// <summary>Optional work sprint elapsed.</summary>
    SprintElapsed = 8,
    /// <summary>Working-time intention reminder is due.</summary>
    Intention = 16
}

/// <summary>Presentation-only reminder decisions, independent of session restrictions.</summary>
internal static class FocusReminderState
{
    /// <summary>Calculates due reminder flags without changing clocks, restrictions, or navigation.</summary>
    /// <param name="active">Whether an active session can show reminders.</param>
    /// <param name="checkInDue">Progress check-in deadline passed.</param>
    /// <param name="onBreak">Voluntary break currently active.</param>
    /// <param name="breakDue">Current work or break deadline passed.</param>
    /// <param name="sprintElapsed">Working-time sprint deadline passed.</param>
    /// <param name="breakDeferred">Optional break cue is currently deferred.</param>
    /// <param name="intentionDue">Working-time intention deadline passed.</param>
    /// <returns>All reminder types eligible for presentation.</returns>
    internal static FocusReminderKind Evaluate(bool active, bool checkInDue, bool onBreak, bool breakDue, bool sprintElapsed, bool breakDeferred, bool intentionDue = false)
    {
        if (!active) return FocusReminderKind.None;
        var result = FocusReminderKind.None;
        if (checkInDue && !onBreak) result |= FocusReminderKind.CheckIn;
        if (breakDue && !breakDeferred) result |= onBreak ? FocusReminderKind.BreakElapsed : FocusReminderKind.BreakSuggested;
        if (sprintElapsed) result |= FocusReminderKind.SprintElapsed;
        if (intentionDue && !onBreak) result |= FocusReminderKind.Intention;
        return result;
    }
}
