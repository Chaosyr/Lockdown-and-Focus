namespace Lockdown_and_Focus.History;

/// <summary>Formats the current history selection independently of the dialog.</summary>
internal static class SessionExport
{
    /// <summary>Formats matching records as RFC 4180 CSV for spreadsheets without changing stored history.</summary>
    /// <param name="records">Matching records in current display order.</param>
    /// <param name="liveId">Current live session identity, if one is recorded.</param>
    /// <returns>Header row followed by one quoted row per record.</returns>
    internal static string Csv(FocusSessionRecord[] records, Guid? liveId)
    {
        static string Escape(string value) => value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
        var lines = new List<string>
        {
            "Task,Started,Ended,Outcome,ElapsedSeconds,BreakSeconds,Breaks,Unit,Target,Completed,Steps,CompletedSteps"
        };
        foreach (var record in records)
        {
            string outcome = record.DisplayOutcome(record.Id == liveId ? true : record.Outcome == FocusSessionRecord.InProgress ? record.OwnerAlive() : null);
            string[] values =
            {
                record.Task, record.Started.ToString("O"), record.Ended.ToString("O"), outcome,
                record.ElapsedSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.BreakSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.BreakCount.ToString(System.Globalization.CultureInfo.InvariantCulture), record.Unit,
                record.Target.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.Completed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.Steps.ToString(System.Globalization.CultureInfo.InvariantCulture),
                record.CompletedSteps.ToString(System.Globalization.CultureInfo.InvariantCulture)
            };
            lines.Add(string.Join(",", values.Select(Escape)));
        }
        return string.Join(Environment.NewLine, lines);
    }
}
