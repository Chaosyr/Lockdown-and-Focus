namespace Lockdown_and_Focus;

/// <summary>
/// Optional self-reported goal, progress and reminder for one focus session.
/// </summary>
/// <param name="Unit">What the operator counts, such as pages or lessons.</param>
/// <param name="Target">Desired number of units; zero means no numerical goal.</param>
/// <param name="Completed">Self-reported completed units.</param>
/// <param name="NextAction">Specific action to take next or a plan for refocusing.</param>
/// <param name="CheckInMinutes">Reminder interval; zero means off.</param>
internal sealed record FocusProgress(string Unit, int Target, int Completed, string NextAction, int CheckInMinutes)
{
    /// <summary>Initial session state, without any reminder or target.</summary>
    internal static FocusProgress Empty { get; } = new("", 0, 0, "", 0);

    /// <summary>Whether an explicitly defined numerical goal has been reached.</summary>
    internal bool IsComplete => Target > 0 && Completed >= Target;

    /// <summary>Adjusts a recorded count while keeping it within the supported range.</summary>
    /// <param name="completed">Current count.</param>
    /// <param name="change">Signed change in units.</param>
    /// <returns>Adjusted count between zero and one million.</returns>
    internal static int AdjustCount(int completed, int change) => (int)Math.Clamp((long)completed + change, 0, 1000000);

    /// <summary>Checks a user-entered progress update before storing it.</summary>
    /// <param name="unit">Optional unit label.</param>
    /// <param name="target">Target count as text.</param>
    /// <param name="completed">Completed count as text.</param>
    /// <param name="nextAction">Optional action plan.</param>
    /// <param name="minutes">Optional reminder interval.</param>
    /// <param name="result">Validated update when successful.</param>
    /// <returns>True when all numeric fields are within their supported ranges.</returns>
    internal static bool TryCreate(string unit, string target, string completed, string nextAction, int minutes, out FocusProgress result)
    {
        result = Empty;
        if (!int.TryParse(target, out int goal) || goal is < 0 or > 1000000 ||
            !int.TryParse(completed, out int count) || count is < 0 or > 1000000 ||
            minutes is not (0 or 15 or 25 or 45 or 60))
            return false;
        result = new FocusProgress(unit.Trim(), goal, count, nextAction.Trim(), minutes);
        return true;
    }
}
