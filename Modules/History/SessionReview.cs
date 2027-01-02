namespace Lockdown_and_Focus.History;

/// <summary>Builds read-only summaries of the filtered session snapshot. A session belongs to its local start date.</summary>
internal static class SessionReview
{
    /// <summary>Summarizes repeated visits without adding cumulative progress across sessions.</summary>
    /// <param name="rows">Sessions already filtered by the history window.</param>
    /// <param name="view">Local day, weekday, task span, latest checkpoint or break distribution.</param>
    /// <returns>Readable text without IDs, private notes or raw tool addresses.</returns>
    internal static string Describe(FocusSessionRecord[] rows, int view)
    {
        string Duration(decimal seconds) => FocusHistoryTotals.FormatDuration(seconds);
        string Totals(IEnumerable<FocusSessionRecord> group)
        {
            var items = group.ToArray();
            var total = FocusHistoryTotals.Calculate(items);
            return $"{items.Length} sessions · {Duration(total.NonBreakSeconds)} outside breaks · {Duration(total.BreakSeconds)} on breaks";
        }
        var tasks = rows.GroupBy(row => row.Task, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase);
        IEnumerable<string> result = view switch
        {
            0 => rows.GroupBy(row => row.Started.ToLocalTime().Date).OrderByDescending(group => group.Key)
                .Select(group => $"{group.Key:d} · {Totals(group)}"),
            1 => rows.GroupBy(row => row.Started.ToLocalTime().DayOfWeek).OrderBy(group => ((int)group.Key + 6) % 7)
                .Select(group => $"{group.Key} · {group.Select(row => row.Started.ToLocalTime().Date).Distinct().Count()} dates · {Totals(group)}"),
            2 => tasks.Select(group =>
            {
                var days = group.Select(row => row.Started.ToLocalTime().Date).Distinct().Order().ToArray();
                return $"{group.Key} · {days.Length} dates · {days.First():d} – {days.Last():d} · {Totals(group)}";
            }),
            3 => tasks.Select(group =>
            {
                var last = group.MaxBy(row => row.Ended)!;
                string goal = last.Target > 0 ? $"{last.Completed}/{last.Target} {last.Unit}" : "No goal";
                string steps = last.Steps > 0 ? $"{last.CompletedSteps}/{last.Steps} steps" : "No checklist";
                return $"{group.Key} · {last.Ended.ToLocalTime():g} · {goal} · {steps}";
            }),
            _ => rows.GroupBy(row => Math.Min(2, row.BreakCount)).OrderBy(group => group.Key)
                .Select(group => $"{(group.Key == 2 ? "2+" : group.Key.ToString())} breaks per session · {Totals(group)}")
        };
        return "Matching sessions only. Time outside breaks is not a measure of attention." + Environment.NewLine +
            string.Join(Environment.NewLine, result.DefaultIfEmpty("No matching sessions."));
    }
}
