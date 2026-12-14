using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace Lockdown_and_Focus;

/// <summary>A self-reported task checklist step.</summary>
/// <param name="Text">Description of the step.</param>
/// <param name="Completed">Whether the operator marked it complete.</param>
internal sealed record FocusStep(string Text, bool Completed);

/// <summary>Optional session-local focus tools.</summary>
/// <param name="Steps">Current task checklist.</param>
/// <param name="Parked">Thoughts retained in memory unless explicitly copied or exported.</param>
/// <param name="WorkMinutes">Break reminder interval; zero disables reminders.</param>
/// <param name="BreakMinutes">Suggested break duration.</param>
/// <param name="RecordHistory">Whether the operator wants a local session summary.</param>
internal sealed record FocusCompanion(FocusStep[] Steps, string Parked, int WorkMinutes, int BreakMinutes, bool RecordHistory)
{
    /// <summary>Defaults to no reminders or history recording.</summary>
    internal static FocusCompanion Empty => new(Array.Empty<FocusStep>(), "", 0, 5, false);

    /// <summary>Number of completed checklist steps.</summary>
    internal int CompletedSteps => Steps.Count(step => step.Completed);

    /// <summary>Parses one unchecked step per nonempty line, limited to 200 steps.</summary>
    /// <param name="text">Multiline checklist description.</param>
    /// <returns>New unchecked steps.</returns>
    internal static FocusStep[] ParseSteps(string text) => text.Split('\n')
        .Select(line => line.Trim()).Where(line => line.Length > 0).Take(200)
        .Select(line => new FocusStep(line, false)).ToArray();
}

/// <summary>Tracks optional breaks using elapsed session time, independent of the wall clock.</summary>
internal sealed class FocusBreakClock
{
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
        Schedule(elapsed, interval);
    }

    /// <summary>Includes time spent in a currently active break.</summary>
    /// <param name="elapsed">Current elapsed time.</param>
    /// <returns>Total voluntarily recorded break time.</returns>
    internal TimeSpan TotalAt(TimeSpan elapsed) => Total + (Started is TimeSpan start && elapsed >= start ? elapsed - start : TimeSpan.Zero);
}

/// <summary>Opted-in session summary, without display names, notes, browsing or keyboard activity.</summary>
internal sealed record FocusSessionRecord(Guid Id, string Task, DateTimeOffset Started, DateTimeOffset Ended,
    long ElapsedSeconds, long BreakSeconds, int BreakCount, string Unit, int Target, int Completed,
    int Steps, int CompletedSteps, string Outcome);

/// <summary>Stores explicitly saved checklist templates and opted-in session summaries locally.</summary>
internal sealed class FocusLocalStore
{
    /// <summary>Directory dedicated to focus tools.</summary>
    internal string DirectoryPath { get; }

    /// <summary>Creates a store without writing to disk.</summary>
    /// <param name="directory">Optional isolated storage directory.</param>
    internal FocusLocalStore(string? directory = null) => DirectoryPath = directory ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LockdownAndFocus", "Focus");

    /// <summary>Atomically writes a summary, with one file per session ID.</summary>
    /// <param name="record">Opted-in session summary.</param>
    internal void Save(FocusSessionRecord record) => Write(Path.Combine(DirectoryPath, "session-" + record.Id.ToString("N") + ".json"), record);

    /// <summary>Returns the 200 most recent readable summaries and a skipped-file count.</summary>
    /// <returns>History records and invalid file count.</returns>
    internal (FocusSessionRecord[] Records, int Skipped) Read()
    {
        if (!Directory.Exists(DirectoryPath))
            return (Array.Empty<FocusSessionRecord>(), 0);
        var records = new List<FocusSessionRecord>();
        int skipped = 0;
        foreach (string path in Directory.EnumerateFiles(DirectoryPath, "session-*.json"))
        {
            try
            {
                var record = JsonSerializer.Deserialize<FocusSessionRecord>(File.ReadAllText(path));
                if (record is null || record.Id == Guid.Empty || string.IsNullOrWhiteSpace(record.Task) ||
                    record.ElapsedSeconds < 0 || record.BreakSeconds < 0 || record.BreakSeconds > record.ElapsedSeconds)
                    skipped++;
                else
                    records.Add(record);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                skipped++;
            }
        }
        return (records.OrderByDescending(record => record.Ended).Take(200).ToArray(), skipped);
    }

    /// <summary>Deletes only session summaries; saved checklist templates are unaffected.</summary>
    internal void ClearHistory()
    {
        if (!Directory.Exists(DirectoryPath))
            return;
        foreach (string path in Directory.EnumerateFiles(DirectoryPath, "session-*.json"))
            File.Delete(path);
    }

    /// <summary>Loads a previously saved checklist with all steps unchecked.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Saved steps, or an empty checklist.</returns>
    internal FocusStep[] LoadTemplate(string task)
    {
        string path = TemplatePath(task);
        if (!File.Exists(path))
            return Array.Empty<FocusStep>();
        return FocusCompanion.ParseSteps(string.Join("\n", JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? Array.Empty<string>()));
    }

    /// <summary>Saves reusable step descriptions, not completion marks.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="steps">Checklist to reuse.</param>
    internal void SaveTemplate(string task, IEnumerable<FocusStep> steps) =>
        Write(TemplatePath(task), steps.Select(step => step.Text).ToArray());

    /// <summary>Computes a safe, stable filename from the task name.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Checklist path.</returns>
    private string TemplatePath(string task) => Path.Combine(DirectoryPath, "checklist-" +
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(task.Trim().ToUpperInvariant()))) + ".json");

    /// <summary>Writes JSON using a temporary file in the destination directory.</summary>
    /// <typeparam name="T">Serializable value type.</typeparam>
    /// <param name="path">Destination path.</param>
    /// <param name="value">Value to serialize.</param>
    private void Write<T>(string path, T value)
    {
        Directory.CreateDirectory(DirectoryPath);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(value));
            File.Move(temporary, path, true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }
}
