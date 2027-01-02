namespace Lockdown_and_Focus.Session;

/// <summary>Tracks optional breaks using elapsed session time, independent of the wall clock.</summary>
internal sealed class FocusBreakClock
{
    /// <summary>Elapsed session time at the beginning of the current working interval.</summary>
    internal TimeSpan IntervalStarted { get; private set; }

    /// <summary>Measures the current non-break interval, freezing it during a voluntary break.</summary>
    /// <param name="elapsed">Current elapsed session time.</param>
    /// <returns>Nonnegative interval duration; not a measurement of actual activity.</returns>
    internal TimeSpan IntervalAt(TimeSpan elapsed)
    {
        TimeSpan end = Started ?? elapsed;
        return end > IntervalStarted ? end - IntervalStarted : TimeSpan.Zero;
    }

    /// <summary>Next suggestion, or null when disabled.</summary>
    internal TimeSpan? Due { get; private set; }
    /// <summary>Start of the current voluntary break.</summary>
    internal TimeSpan? Started { get; private set; }
    /// <summary>Suggested end of the current break.</summary>
    internal TimeSpan? Ends { get; private set; }
    /// <summary>Duration of finished breaks.</summary>
    internal TimeSpan Total { get; private set; }
    /// <summary>Number of breaks started.</summary>
    internal int Count { get; private set; }

    /// <summary>Schedules a suggestion from the supplied elapsed time.</summary>
    /// <param name="elapsed">Current session elapsed time.</param>
    /// <param name="minutes">Interval, or zero to disable suggestions.</param>
    internal void Schedule(TimeSpan elapsed, int minutes) => Due = minutes > 0 ? elapsed + TimeSpan.FromMinutes(minutes) : null;

    /// <summary>Starts an optional break without changing restrictions or blocking any action.</summary>
    /// <param name="elapsed">Current elapsed time.</param>
    /// <param name="minutes">Suggested duration.</param>
    internal void Start(TimeSpan elapsed, int minutes)
    {
        if (Started is not null)
            return;
        Started = elapsed;
        Ends = elapsed + TimeSpan.FromMinutes(minutes);
        Due = null;
        Count++;
    }

    /// <summary>Ends a break whenever requested and schedules the next suggestion.</summary>
    /// <param name="elapsed">Current elapsed time.</param>
    /// <param name="interval">Next suggestion interval.</param>
    internal void Resume(TimeSpan elapsed, int interval)
    {
        Total = TotalAt(elapsed);
        Started = null;
        Ends = null;
        IntervalStarted = elapsed;
        Schedule(elapsed, interval);
    }

    /// <summary>Includes time spent in a currently active break.</summary>
    /// <param name="elapsed">Current elapsed time.</param>
    /// <returns>Total voluntarily recorded break time.</returns>
    internal TimeSpan TotalAt(TimeSpan elapsed) => Total + (Started is TimeSpan start && elapsed >= start ? elapsed - start : TimeSpan.Zero);
}

/// <summary>A voluntary short focus timer, measured only in session time outside recorded breaks.</summary>
/// <remarks>Does not alter session duration, progress, history, restrictions or exit rules.</remarks>
internal sealed class FocusSprint
{
    /// <summary>Selected interval length.</summary>
    internal TimeSpan Duration { get; private set; }
    /// <summary>Deadline on the non-break elapsed clock, or null when cleared.</summary>
    internal TimeSpan? Deadline { get; private set; }

    /// <summary>Starts an interval without replacing a running timer.</summary>
    /// <param name="elapsed">Elapsed session time excluding recorded breaks.</param>
    /// <param name="minutes">Selected supported duration.</param>
    /// <returns>True if started.</returns>
    internal bool TryStart(TimeSpan elapsed, int minutes)
    {
        if (minutes is < 1 or > 1440 || IsRunning(elapsed))
            return false;
        Duration = TimeSpan.FromMinutes(minutes);
        Deadline = elapsed + Duration;
        return true;
    }

    /// <summary>Returns the remaining duration, bounded by zero and the selected interval.</summary>
    /// <param name="elapsed">Elapsed session time excluding recorded breaks.</param>
    /// <returns>Remaining time.</returns>
    internal TimeSpan Remaining(TimeSpan elapsed) => Deadline is TimeSpan deadline
        ? TimeSpan.FromTicks(Math.Clamp((deadline - elapsed).Ticks, 0, Duration.Ticks)) : TimeSpan.Zero;

    /// <summary>Whether the selected interval is still running.</summary>
    /// <param name="elapsed">Elapsed non-break time.</param>
    internal bool IsRunning(TimeSpan elapsed) => Deadline is not null && Remaining(elapsed) > TimeSpan.Zero;

    /// <summary>Whether the selected interval has elapsed.</summary>
    /// <param name="elapsed">Elapsed non-break time.</param>
    internal bool IsElapsed(TimeSpan elapsed) => Deadline is not null && Remaining(elapsed) == TimeSpan.Zero;

    /// <summary>Clears the timer independently of the session.</summary>
    internal void Clear()
    {
        Duration = TimeSpan.Zero;
        Deadline = null;
    }
}
