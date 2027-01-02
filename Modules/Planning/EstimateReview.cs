using Lockdown_and_Focus.History;

namespace Lockdown_and_Focus.Planning;

/// <summary>Read-only comparison of one entered task estimate with existing opted-in session history.</summary>
/// <param name="TaskName">Task whose local history was compared.</param>
/// <param name="EnteredEstimateMinutes">User-entered remaining-time estimate in minutes, or null when unset.</param>
/// <param name="SessionCount">Number of saved session summaries attributed to the task.</param>
/// <param name="ElapsedSeconds">Total recorded elapsed time including recorded breaks.</param>
/// <param name="BreakSeconds">Total recorded break time; never exceeds recorded elapsed time.</param>
/// <param name="UnfinalizedCount">Saved records still marked In progress when last checkpointed.</param>
/// <param name="SkippedFiles">Unreadable history files omitted from the comparison.</param>
internal sealed record EstimateReviewResult(string TaskName, int? EnteredEstimateMinutes, int SessionCount,
    decimal ElapsedSeconds, decimal BreakSeconds, int UnfinalizedCount, int SkippedFiles)
{
    /// <summary>Whether a manually entered remaining-time estimate exists for the task.</summary>
    public bool HasEnteredEstimate => EnteredEstimateMinutes is not null;

    /// <summary>Recorded elapsed time excluding recorded breaks; never a measurement of work or attention.</summary>
    public decimal NonBreakSeconds => Math.Max(0, ElapsedSeconds - Math.Max(0, BreakSeconds));

    /// <summary>Concise non-judgmental headline for dialog status lines.</summary>
    public string Summary => $"Estimate review · {TaskName} · " +
        (EnteredEstimateMinutes is int minutes ? "entered estimate " + SessionPlanning.FormatMinutes(minutes) : "no entered estimate") +
        $" · {SessionCount} recorded session{(SessionCount == 1 ? "" : "s")} · no-break elapsed {FocusHistoryTotals.FormatDuration(NonBreakSeconds)}";

    /// <summary>Complete plain-text comparison with explicit elapsed-time and data-source limits.</summary>
    public string Details
    {
        get
        {
            var lines = new List<string>
            {
                "Estimate versus recorded elapsed review · " + TaskName,
                "",
                EnteredEstimateMinutes is int minutes
                    ? "Entered remaining-time estimate: " + SessionPlanning.FormatMinutes(minutes) + " (entered by you, not measured elapsed time)"
                    : "Entered remaining-time estimate: not set",
                $"Recorded sessions matching this task: {SessionCount}" +
                    (UnfinalizedCount > 0 ? $" · includes {UnfinalizedCount} unfinished checkpoint record(s)" : ""),
                "Recorded elapsed including breaks: " + FocusHistoryTotals.FormatDuration(ElapsedSeconds),
                "Recorded breaks: " + FocusHistoryTotals.FormatDuration(BreakSeconds),
                "Recorded non-break elapsed: " + FocusHistoryTotals.FormatDuration(NonBreakSeconds),
                ComparisonLine()
            };
            if (SkippedFiles > 0)
                lines.Add($"Unreadable local history files omitted: {SkippedFiles}");
            lines.Add("");
            lines.Add("Recorded non-break elapsed excludes recorded breaks but is still elapsed time, not a measurement of work, attention or productivity. " +
                "This review reads only local session history you already chose to record. It starts no tracking, writes no file, changes no task or session and applies no score.");
            return string.Join(Environment.NewLine, lines);
        }
    }

    private string ComparisonLine()
    {
        if (EnteredEstimateMinutes is not int minutes)
            return "Comparison: enter an optional remaining-time estimate in Deadline and objectives to compare it here.";
        if (SessionCount == 0)
            return "Comparison: no opted-in sessions are recorded for this task yet.";
        decimal difference = NonBreakSeconds - minutes * 60m;
        if (difference == 0)
            return "Comparison: recorded non-break elapsed matches the entered estimate.";
        return difference > 0
            ? "Comparison: recorded non-break elapsed is " + FocusHistoryTotals.FormatDuration(difference) + " more than the entered estimate."
            : "Comparison: recorded non-break elapsed is " + FocusHistoryTotals.FormatDuration(-difference) + " less than the entered estimate.";
    }
}

/// <summary>Pure estimate-versus-elapsed comparison using accepted task estimates and existing local session records.</summary>
internal static class EstimateReview
{
    /// <summary>Summarizes recorded non-break elapsed time for one task without scoring or changing records.</summary>
    /// <param name="taskName">Task identity; matching ignores case and outer whitespace.</param>
    /// <param name="enteredEstimateMinutes">Optional manually entered remaining-time estimate; negative values are treated as unset.</param>
    /// <param name="records">Opted-in local session summaries, normally read from the existing history store.</param>
    /// <param name="skippedFiles">Number of unreadable history files reported by the reader.</param>
    /// <returns>Validated comparison summary retaining only aggregate durations.</returns>
    internal static EstimateReviewResult Summarize(string? taskName, int? enteredEstimateMinutes,
        IEnumerable<FocusSessionRecord>? records, int skippedFiles = 0)
    {
        string name = string.IsNullOrWhiteSpace(taskName) ? "Current task" : taskName.Trim();
        int? estimate = enteredEstimateMinutes is >= 0 ? enteredEstimateMinutes : null;
        var matching = (records ?? Array.Empty<FocusSessionRecord>())
            .Where(record => record is not null &&
                string.Equals((record.Task ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        decimal elapsed = matching.Sum(record => (decimal)Math.Max(0, record.ElapsedSeconds));
        decimal breaks = matching.Sum(record => (decimal)Math.Max(0, Math.Min(record.ElapsedSeconds, record.BreakSeconds)));
        int unfinalized = matching.Count(record => string.Equals(record.Outcome, FocusSessionRecord.InProgress, StringComparison.Ordinal));
        return new EstimateReviewResult(name, estimate, matching.Length, elapsed, Math.Min(elapsed, breaks), unfinalized,
            Math.Max(0, skippedFiles));
    }
}
