namespace Lockdown_and_Focus.History;

/// <summary>Opted-in session summary, without display names, notes, browsing or keyboard activity.</summary>
internal sealed record FocusSessionRecord(Guid Id, string Task, DateTimeOffset Started, DateTimeOffset Ended,
    long ElapsedSeconds, long BreakSeconds, int BreakCount, string Unit, int Target, int Completed,
    int Steps, int CompletedSteps, string Outcome)
{
    /// <summary>Outcome marker for an unfinished checkpoint.</summary>
    internal const string InProgress = "In progress";

    /// <summary>Originating process identifier for live checkpoint detection.</summary>
    public int OwnerProcessId { get; init; }

    /// <summary>Originating process creation time in UTC ticks.</summary>
    public long OwnerStartedTicks { get; init; }

    /// <summary>Distinguishes ongoing and interrupted checkpoints without asserting completion.</summary>
    /// <param name="ownerAlive">Verified process status, or null when unknown.</param>
    /// <returns>Display outcome.</returns>
    internal string DisplayOutcome(bool? ownerAlive) => Outcome != InProgress ? Outcome :
        ownerAlive == true ? "Ongoing" : ownerAlive == false ? "Interrupted (last checkpoint)" : "Unfinalized (owner unknown)";

    /// <summary>Determines whether the original process still exists, accounting for PID reuse.</summary>
    /// <returns>Verified owner status, or null if unavailable.</returns>
    internal bool? OwnerAlive()
    {
        if (OwnerProcessId <= 0 || OwnerStartedTicks <= 0)
            return null;
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(OwnerProcessId);
            return !process.HasExited && process.StartTime.ToUniversalTime().Ticks == OwnerStartedTicks;
        }
        catch (ArgumentException) { return false; }
        catch (InvalidOperationException) { return false; }
        catch (System.ComponentModel.Win32Exception) { return null; }
        catch (NotSupportedException) { return null; }
    }
}

/// <summary>Cumulative recorded session durations, independent of unrecorded time between sessions.</summary>
/// <param name="ElapsedSeconds">Total recorded elapsed time, including breaks.</param>
/// <param name="BreakSeconds">Total recorded break time.</param>
internal sealed record FocusHistoryTotals(decimal ElapsedSeconds, decimal BreakSeconds)
{
    /// <summary>Recorded elapsed time minus recorded breaks; not a measurement of active work.</summary>
    internal decimal NonBreakSeconds => ElapsedSeconds - BreakSeconds;

    /// <summary>Combines saved summaries with a live checkpoint without counting a session twice.</summary>
    /// <param name="saved">All readable saved session summaries.</param>
    /// <param name="live">Optional current opted-in session snapshot.</param>
    /// <returns>Unique session summaries in newest checkpoint order.</returns>
    internal static FocusSessionRecord[] Merge(IEnumerable<FocusSessionRecord> saved, FocusSessionRecord? live)
    {
        var records = saved.Where(record => record.Id != live?.Id)
            .GroupBy(record => record.Id)
            .Select(group => group.OrderByDescending(record => record.Ended).First())
            .OrderByDescending(record => record.Ended).ToList();
        if (live is not null)
            records.Insert(0, live);
        return records.ToArray();
    }

    /// <summary>Totals unique recorded durations without filling gaps between sessions.</summary>
    /// <param name="records">Merged session summaries.</param>
    /// <returns>Cumulative elapsed and break durations.</returns>
    internal static FocusHistoryTotals Calculate(IEnumerable<FocusSessionRecord> records) =>
        new(records.Sum(record => (decimal)record.ElapsedSeconds), records.Sum(record => (decimal)record.BreakSeconds));

    /// <summary>Formats whole elapsed seconds with cumulative hours rather than wrapping at 24 hours.</summary>
    /// <param name="seconds">Nonnegative recorded seconds.</param>
    /// <returns>Hours, minutes and seconds.</returns>
    internal static string FormatDuration(decimal seconds)
    {
        seconds = Math.Floor(Math.Max(0, seconds));
        return $"{Math.Floor(seconds / 3600):0}:{Math.Floor(seconds % 3600 / 60):00}:{seconds % 60:00}";
    }

    /// <summary>Formats a live elapsed duration at whole-second precision without wrapping hours at 24.</summary>
    /// <param name="duration">Elapsed duration, clamped to zero if negative.</param>
    /// <returns>Hours, minutes and seconds, without fractional seconds.</returns>
    internal static string FormatDuration(TimeSpan duration) => FormatDuration(Math.Max(0, duration.Ticks) / TimeSpan.TicksPerSecond);
}
