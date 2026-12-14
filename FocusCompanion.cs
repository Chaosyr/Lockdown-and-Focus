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

    /// <summary>Index of the next incomplete step, or -1.</summary>
    internal int NextStepIndex => Array.FindIndex(Steps, step => !step.Completed);

    /// <summary>Returns a checkpoint with one changed completion mark.</summary>
    /// <param name="index">Existing step index.</param>
    /// <param name="completed">New completion state.</param>
    /// <returns>Independent checkpoint.</returns>
    internal FocusCompanion SetStep(int index, bool completed)
    {
        var updated = (FocusStep[])Steps.Clone();
        updated[index] = updated[index] with { Completed = completed };
        return this with { Steps = updated };
    }

    /// <summary>Appends a thought without losing existing session notes.</summary>
    /// <param name="thought">Thought to capture.</param>
    /// <returns>Updated checkpoint.</returns>
    internal FocusCompanion Park(string thought)
    {
        if (string.IsNullOrWhiteSpace(thought))
            return this;
        string combined = string.IsNullOrWhiteSpace(Parked) ? thought.Trim() : Parked + Environment.NewLine + thought.Trim();
        if (combined.Length > 100000)
            throw new ArgumentException("Parking lot is full. Edit or export existing notes first.", nameof(thought));
        return this with { Parked = combined };
    }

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

/// <summary>Explicitly saved task defaults, excluding completed work and history consent.</summary>
/// <param name="Unit">Default goal unit.</param>
/// <param name="Target">Default numerical goal.</param>
/// <param name="CheckInMinutes">Optional check-in interval.</param>
/// <param name="WorkMinutes">Optional break suggestion interval.</param>
/// <param name="BreakMinutes">Suggested break duration.</param>
internal sealed record FocusPreset(string Unit, int Target, int CheckInMinutes, int WorkMinutes, int BreakMinutes)
{
    /// <summary>Whether the persisted values are supported.</summary>
    internal bool IsValid => Unit is not null && Unit.Length <= 256 && Target is >= 0 and <= 1000000 &&
        CheckInMinutes is (0 or 15 or 25 or 45 or 60) && WorkMinutes is (0 or 25 or 45 or 60) && BreakMinutes is (5 or 10 or 15);

    /// <summary>Creates fresh progress without inheriting completion counts.</summary>
    internal FocusProgress CreateProgress() => new(Unit, Target, 0, "", CheckInMinutes);
}

/// <summary>A deliberately saved next-action note for a future session.</summary>
/// <param name="Text">User-authored resume note.</param>
/// <param name="Saved">Time the note was saved.</param>
internal sealed record FocusHandoff(string Text, DateTimeOffset Saved);

/// <summary>Locally saved presentation settings, independent of session restrictions.</summary>
/// <param name="HeadingSize">Task title and instruction size in DIPs.</param>
/// <param name="ContentMargin">Inset around embedded content in DIPs.</param>
/// <param name="ShowNextAction">Whether to display the next action in the header.</param>
/// <param name="ShowHelper">Whether to display the toolbar helper line.</param>
/// <param name="ShowClock">Whether to display elapsed session time.</param>
internal sealed record WorkspacePreferences(int HeadingSize, int ContentMargin, bool ShowNextAction, bool ShowHelper, bool ShowClock)
{
    /// <summary>Existing workspace appearance.</summary>
    internal static WorkspacePreferences Default { get; } = new(32, 16, true, true, true);

    /// <summary>Checks persisted presentation ranges.</summary>
    internal bool IsValid => HeadingSize is >= 18 and <= 48 && ContentMargin is >= 0 and <= 32;
}

/// <summary>Stores explicitly saved task defaults, checklists, handoffs, appearance and opted-in session summaries locally.</summary>
internal sealed class FocusLocalStore
{
    /// <summary>Directory dedicated to focus tools.</summary>
    internal string DirectoryPath { get; }

    /// <summary>Creates a store without writing to disk.</summary>
    /// <param name="directory">Optional isolated storage directory.</param>
    internal FocusLocalStore(string? directory = null) => DirectoryPath = directory ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LockdownAndFocus", "Focus");

    /// <summary>Loads local appearance settings or the original defaults.</summary>
    /// <returns>Validated appearance settings.</returns>
    internal WorkspacePreferences LoadWorkspacePreferences()
    {
        string path = Path.Combine(DirectoryPath, "workspace.json");
        if (!File.Exists(path)) return WorkspacePreferences.Default;
        var value = JsonSerializer.Deserialize<WorkspacePreferences>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid workspace settings.");
    }

    /// <summary>Saves validated local appearance settings.</summary>
    /// <param name="value">Chosen presentation settings.</param>
    internal void SaveWorkspacePreferences(WorkspacePreferences value)
    {
        if (!value.IsValid) throw new ArgumentException("Invalid workspace settings.", nameof(value));
        Write(Path.Combine(DirectoryPath, "workspace.json"), value);
    }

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

    /// <summary>Loads validated task defaults, or null when absent.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Saved defaults.</returns>
    internal FocusPreset? LoadPreset(string task)
    {
        string path = TaskPath(task, "preset");
        if (!File.Exists(path))
            return null;
        var value = JsonSerializer.Deserialize<FocusPreset>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid task preset.");
    }

    /// <summary>Explicitly saves reusable defaults without progress or history consent.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="preset">Validated defaults.</param>
    internal void SavePreset(string task, FocusPreset preset)
    {
        if (!preset.IsValid)
            throw new ArgumentException("Invalid task preset.", nameof(preset));
        Write(TaskPath(task, "preset"), preset);
    }

    /// <summary>Removes the saved defaults for a task.</summary>
    /// <param name="task">Task name.</param>
    internal void DeletePreset(string task) => File.Delete(TaskPath(task, "preset"));

    /// <summary>Reads a deliberately saved resume note.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Saved note or null.</returns>
    internal FocusHandoff? LoadHandoff(string task)
    {
        string path = TaskPath(task, "handoff");
        if (!File.Exists(path))
            return null;
        var value = JsonSerializer.Deserialize<FocusHandoff>(File.ReadAllText(path));
        return value is not null && !string.IsNullOrWhiteSpace(value.Text) && value.Text.Length <= 4000 ?
            value : throw new FormatException("Invalid resume note.");
    }

    /// <summary>Stores a deliberately authored resume note, never the parking lot.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="text">Resume note.</param>
    internal void SaveHandoff(string task, string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 4000)
            throw new ArgumentException("Enter a resume note of 1 to 4000 characters.", nameof(text));
        Write(TaskPath(task, "handoff"), new FocusHandoff(text.Trim(), DateTimeOffset.Now));
    }

    /// <summary>Deletes the saved resume note.</summary>
    /// <param name="task">Task name.</param>
    internal void DeleteHandoff(string task) => File.Delete(TaskPath(task, "handoff"));

    /// <summary>Computes a safe, stable filename from the task name.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Checklist path.</returns>
    private string TemplatePath(string task) => TaskPath(task, "checklist");

    /// <summary>Derives an isolated filename without embedding the task name.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="kind">Internal record category.</param>
    /// <returns>Local record path.</returns>
    private string TaskPath(string task, string kind) => Path.Combine(DirectoryPath, kind + "-" +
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
