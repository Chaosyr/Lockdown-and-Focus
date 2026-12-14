namespace Lockdown_and_Focus;

/// <summary>Independent voluntary reminder types; multiple reminders may be visible simultaneously.</summary>
[Flags]
internal enum FocusReminderKind
{
    None = 0,
    CheckIn = 1,
    BreakSuggested = 2,
    BreakElapsed = 4,
    SprintElapsed = 8
}

/// <summary>Presentation-only reminder decisions, independent of session restrictions.</summary>
internal static class FocusReminderState
{
    internal static FocusReminderKind Evaluate(bool active, bool checkInDue, bool onBreak, bool breakDue, bool sprintElapsed, bool breakDeferred)
    {
        if (!active) return FocusReminderKind.None;
        var result = FocusReminderKind.None;
        if (checkInDue && !onBreak) result |= FocusReminderKind.CheckIn;
        if (breakDue && !breakDeferred) result |= onBreak ? FocusReminderKind.BreakElapsed : FocusReminderKind.BreakSuggested;
        if (sprintElapsed) result |= FocusReminderKind.SprintElapsed;
        return result;
    }
}
