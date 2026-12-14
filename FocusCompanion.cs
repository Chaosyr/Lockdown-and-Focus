using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace Lockdown_and_Focus;

/// <summary>A self-reported task checklist step.</summary>
/// <param name="Text">Description of the step.</param>
/// <param name="Completed">Whether the operator marked it complete.</param>
internal sealed record FocusStep(string Text, bool Completed);

/// <summary>Optional focus tools for the current session, including retained task content.</summary>
/// <param name="Steps">Current task checklist.</param>
/// <param name="Parked">Locally retained thoughts for the configured task.</param>
/// <param name="WorkMinutes">Break reminder interval; zero disables reminders.</param>
/// <param name="BreakMinutes">Suggested break duration.</param>
/// <param name="RecordHistory">Whether the operator wants a local session summary.</param>
internal sealed record FocusCompanion(FocusStep[] Steps, string Parked, int WorkMinutes, int BreakMinutes, bool RecordHistory)
{
    /// <summary>Defaults to no reminders or history recording.</summary>
    internal static FocusCompanion Empty => new(Array.Empty<FocusStep>(), "", 0, 5, false);

    /// <summary>Optional task-specific definition of a satisfactory stopping point.</summary>
    public string DefinitionOfDone { get; init; } = "";
    /// <summary>Optional personal intention for this session only.</summary>
    public string Intention { get; init; } = "";
    /// <summary>Work notes, separate from parked distractions and the resume note.</summary>
    public string Notebook { get; init; } = "";
    /// <summary>Additional independent work-note pages, ordered explicitly.</summary>
    public NotebookPage[] NotebookPages { get; init; } = Array.Empty<NotebookPage>();

    /// <summary>Appends a work note without modifying the parking lot.</summary>
    internal FocusCompanion AppendNotebook(string note)
    {
        if (string.IsNullOrWhiteSpace(note))
            return this;
        string combined = Notebook.Length == 0 ? note.Trim() : Notebook + Environment.NewLine + Environment.NewLine + note.Trim();
        return this with { Notebook = combined };
    }

    /// <summary>Number of completed checklist steps.</summary>
    internal int CompletedSteps => Steps.Count(step => step.Completed);

    /// <summary>Index of the next incomplete step, or -1.</summary>
    internal int NextStepIndex => Array.FindIndex(Steps, step => !step.Completed);

    /// <summary>Determines whether a checklist step can move one place in the requested direction.</summary>
    /// <param name="index">Current step index.</param>
    /// <param name="direction">Minus one for up, plus one for down.</param>
    /// <param name="count">Current checklist length.</param>
    /// <param name="destination">New index if valid.</param>
    /// <returns>True when the move remains inside the checklist.</returns>
    internal static bool TryStepDestination(int index, int direction, int count, out int destination)
    {
        destination = index;
        if (index < 0 || index >= count || direction is not (-1 or 1))
            return false;
        int next = index + direction;
        if (next < 0 || next >= count)
            return false;
        destination = next;
        return true;
    }

    /// <summary>Converts a drop before or after an existing row to its final index after removing the source.</summary>
    /// <param name="source">Original row index.</param>
    /// <param name="target">Row under the pointer.</param>
    /// <param name="after">Whether the pointer is in the lower half of the target row.</param>
    /// <param name="count">Number of rows before moving.</param>
    /// <param name="destination">Final index, if the move changes the order.</param>
    /// <returns>True for a valid, nontrivial move.</returns>
    internal static bool TryDropDestination(int source, int target, bool after, int count, out int destination)
    {
        destination = source;
        if (source < 0 || target < 0 || source >= count || target >= count || source == target)
            return false;
        int insertion = target + (after ? 1 : 0);
        if (source < insertion)
            insertion--;
        destination = insertion;
        return destination != source && destination >= 0 && destination < count;
    }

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

    /// <summary>Five font-family roles included with theme colors; sizing and behavior remain independent.</summary>
    public WorkspaceTypography Typography { get; init; } = WorkspaceTypography.Default;

    /// <summary>Named theme presets with color and font roles; all other settings retain their defaults.</summary>
    internal static IReadOnlyList<(string Name, string Category, WorkspacePreferences Colors)> Palettes { get; } =
        Array.AsReadOnly(new (string Name, string Category, WorkspacePreferences Colors)[]
        {
            ("Neutral charcoal", "Neutral", Default with { Background = "#202020", Toolbar = "#2A2A2A", Selection = "#3A3A3A", TextColor = "#FFFFFF", Accent = "#ADD8E6", Separator = "#626262" }),
            ("Midnight blue", "Cool", Default with { Background = "#151D2B", Toolbar = "#202C40", Selection = "#344760", TextColor = "#FFFFFF", Accent = "#A8D5FF", Separator = "#626262" }),
            ("Forest", "Nature", Default with { Background = "#17241E", Toolbar = "#25352C", Selection = "#374B3D", TextColor = "#FFFFFF", Accent = "#BDEAC9", Separator = "#626262" }),
            ("Plum", "Violet & rose", Default with { Background = "#241A2B", Toolbar = "#33263D", Selection = "#483553", TextColor = "#FFFFFF", Accent = "#EACBFF", Separator = "#626262" }),
            ("Warm charcoal", "Warm", Default with { Background = "#403838", Toolbar = "#353030", Selection = "#514747", TextColor = "#FFFFFF", Accent = "#ADD8E6", Separator = "#626262" }),
            ("Obsidian", "Neutral", Default with { Background = "#111214", Toolbar = "#1B1D20", Selection = "#30343A", TextColor = "#F0F1F3", Accent = "#BFC8D8", Separator = "#545961" }),
            ("Slate", "Neutral", Default with { Background = "#202830", Toolbar = "#2A343E", Selection = "#3D4B58", TextColor = "#F1F5F9", Accent = "#C0D7EF", Separator = "#687A89" }),
            ("Deep ocean", "Cool", Default with { Background = "#10232B", Toolbar = "#19323B", Selection = "#274550", TextColor = "#EDF8FA", Accent = "#A7E3EA", Separator = "#537A86" }),
            ("Teal dusk", "Nature", Default with { Background = "#142522", Toolbar = "#203630", Selection = "#324D43", TextColor = "#EDF7F1", Accent = "#A7E6CF", Separator = "#55786A" }),
            ("Moss", "Nature", Default with { Background = "#25291D", Toolbar = "#333A28", Selection = "#454F35", TextColor = "#F5F7E8", Accent = "#DBE6A7", Separator = "#687652" }),
            ("Sepia", "Warm", Default with { Background = "#29221B", Toolbar = "#382E24", Selection = "#4B3D2D", TextColor = "#F7EFDF", Accent = "#EBCB96", Separator = "#826D53" }),
            ("Ember", "Warm", Default with { Background = "#2B1D1B", Toolbar = "#392724", Selection = "#503530", TextColor = "#FFF0E9", Accent = "#FFC4A5", Separator = "#956D60" }),
            ("Burgundy", "Violet & rose", Default with { Background = "#2B1B25", Toolbar = "#392633", Selection = "#503747", TextColor = "#FCECF4", Accent = "#F4BDD4", Separator = "#865C75" }),
            ("Lavender dusk", "Violet & rose", Default with { Background = "#232238", Toolbar = "#302F47", Selection = "#45425E", TextColor = "#F4F0FF", Accent = "#D6CBFF", Separator = "#787397" }),
            ("Graphite gold", "Warm", Default with { Background = "#232220", Toolbar = "#302E2A", Selection = "#45423B", TextColor = "#F5F2E9", Accent = "#F0D58A", Separator = "#7D7359" }),
            ("Ink", "Neutral", Default with { Background = "#101014", Toolbar = "#19191F", Selection = "#2B2A35", TextColor = "#F1EFF6", Accent = "#D8D0F0", Separator = "#565265" }),
            ("Pewter", "Neutral", Default with { Background = "#25272A", Toolbar = "#303337", Selection = "#41464C", TextColor = "#F5F6F7", Accent = "#CFDBE2", Separator = "#777D83" }),
            ("Carbon mint", "Neutral", Default with { Background = "#161C1C", Toolbar = "#202929", Selection = "#334040", TextColor = "#F1FAF8", Accent = "#B2F0D8", Separator = "#586F69" }),
            ("Glacier", "Cool", Default with { Background = "#162532", Toolbar = "#233746", Selection = "#354E61", TextColor = "#F1FAFF", Accent = "#BCE6FF", Separator = "#66869B" }),
            ("Cobalt", "Cool", Default with { Background = "#161C35", Toolbar = "#222D49", Selection = "#334366", TextColor = "#EFF3FF", Accent = "#C2D2FF", Separator = "#62749C" }),
            ("Storm", "Cool", Default with { Background = "#222A38", Toolbar = "#2E394A", Selection = "#414F64", TextColor = "#F0F4FC", Accent = "#C3D8F5", Separator = "#75869F" }),
            ("Aurora", "Cool", Default with { Background = "#152730", Toolbar = "#203944", Selection = "#2F4C57", TextColor = "#EFFAF9", Accent = "#A9E9DA", Separator = "#608D91" }),
            ("Pine", "Nature", Default with { Background = "#13211A", Toolbar = "#1E3025", Selection = "#30463A", TextColor = "#F0F8F0", Accent = "#B9E4BE", Separator = "#567A5F" }),
            ("Fern", "Nature", Default with { Background = "#1D2923", Toolbar = "#29392E", Selection = "#394D3E", TextColor = "#F4F8ED", Accent = "#D2E7B2", Separator = "#6B866C" }),
            ("Sage", "Nature", Default with { Background = "#232C28", Toolbar = "#303C36", Selection = "#43554B", TextColor = "#F0F5EF", Accent = "#D5E8D1", Separator = "#788E80" }),
            ("Cedar", "Warm", Default with { Background = "#30231E", Toolbar = "#3F3028", Selection = "#564035", TextColor = "#FFF3E9", Accent = "#F2C6AA", Separator = "#977862" }),
            ("Amber", "Warm", Default with { Background = "#2C2417", Toolbar = "#3D321F", Selection = "#52442B", TextColor = "#FFF5DF", Accent = "#FFDA94", Separator = "#8C7852" }),
            ("Terracotta", "Warm", Default with { Background = "#30201E", Toolbar = "#412C29", Selection = "#573D37", TextColor = "#FFF0E9", Accent = "#FFC5B0", Separator = "#9A776D" }),
            ("Mulberry", "Violet & rose", Default with { Background = "#2A1D31", Toolbar = "#392943", Selection = "#4F3A59", TextColor = "#FAEFFB", Accent = "#EDC7F0", Separator = "#8E7099" }),
            ("Amethyst", "Violet & rose", Default with { Background = "#211E36", Toolbar = "#302A48", Selection = "#443B60", TextColor = "#F5F0FF", Accent = "#DCC5FF", Separator = "#81719D" }),
            ("Rosewood", "Violet & rose", Default with { Background = "#302129", Toolbar = "#402E38", Selection = "#563E4C", TextColor = "#FFF1F5", Accent = "#F7C7D6", Separator = "#977587" }),
            ("Library lamplight", "Study", Default with { Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Segoe UI", "Georgia", "Consolas"), Background = "#201A16", Toolbar = "#2B231D", Selection = "#423329", TextColor = "#FFF4DF", Accent = "#FFD8A0", Separator = "#79634C" }),
            ("Chalkboard", "Study", Default with { Background = "#14201D", Toolbar = "#1C2C26", Selection = "#2C4037", TextColor = "#F3FAED", Accent = "#D0F0B7", Separator = "#5D7A6B" }),
            ("Drafting blueprint", "Study", Default with { Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Segoe UI", "Consolas"), Background = "#12243B", Toolbar = "#1C304B", Selection = "#2A425E", TextColor = "#F0F6FF", Accent = "#A7DEFF", Separator = "#5B7895" }),
            ("Ink & parchment", "Study", Default with { Typography = new WorkspaceTypography("Segoe UI", "Palatino Linotype", "Segoe UI", "Palatino Linotype", "Consolas"), Background = "#25232A", Toolbar = "#302D35", Selection = "#443E46", TextColor = "#FFF2D8", Accent = "#F3CDA0", Separator = "#81736F" }),
            ("OLED neutral", "Near black", Default with { Background = "#08090A", Toolbar = "#111315", Selection = "#23272A", TextColor = "#F1F3F4", Accent = "#CCD8E0", Separator = "#505961" }),
            ("OLED cyan", "Near black", Default with { Background = "#070D10", Toolbar = "#0D171B", Selection = "#1B2B31", TextColor = "#EAFBFF", Accent = "#82E7F2", Separator = "#42646E" }),
            ("OLED amber", "Near black", Default with { Background = "#100C07", Toolbar = "#1A140B", Selection = "#2C2214", TextColor = "#FFF3DC", Accent = "#FFD080", Separator = "#735B37" }),
            ("OLED orchid", "Near black", Default with { Background = "#0D0912", Toolbar = "#181020", Selection = "#2C2037", TextColor = "#FAF0FF", Accent = "#E9B6FF", Separator = "#6E547F" }),
            ("Candlelit vellum", "Study", Default with { Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Segoe UI", "Cambria", "Consolas"), Background = "#231B16", Toolbar = "#30251C", Selection = "#443225", TextColor = "#FFF2DB", Accent = "#FFD6A0", Separator = "#826950" }),
            ("Rainy windows", "Study", Default with { Background = "#19262D", Toolbar = "#23353F", Selection = "#354B56", TextColor = "#EFF8FF", Accent = "#B8E8ED", Separator = "#67838E" }),
            ("OLED rose", "Near black", Default with { Background = "#11090D", Toolbar = "#1B1117", Selection = "#30212A", TextColor = "#FFF1F6", Accent = "#FFC0DB", Separator = "#745564" }),
            ("OLED moss", "Near black", Default with { Background = "#090E09", Toolbar = "#121B12", Selection = "#233322", TextColor = "#F3FAEE", Accent = "#C9F0AB", Separator = "#576E4D" }),
            ("Fountain pen", "Study", Default with { Typography = new WorkspaceTypography("Segoe UI", "Constantia", "Segoe UI", "Constantia", "Consolas"), Background = "#1C202A", Toolbar = "#272D39", Selection = "#374454", TextColor = "#F6F2E8", Accent = "#D0E6FF", Separator = "#6D7C91" }),
            ("Winter library", "Study", Default with { Background = "#252C31", Toolbar = "#303B42", Selection = "#42525B", TextColor = "#F6F5ED", Accent = "#C1E4F2", Separator = "#738891" }),
            ("OLED cobalt", "Near black", Default with { Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Segoe UI", "Consolas"), Background = "#080B15", Toolbar = "#11192B", Selection = "#202C47", TextColor = "#F2F5FF", Accent = "#AFC8FF", Separator = "#4D6087" }),
            ("OLED copper", "Near black", Default with { Background = "#100B09", Toolbar = "#1C1410", Selection = "#30221B", TextColor = "#FFF2E8", Accent = "#FFC69C", Separator = "#795944" }),
            ("Midnight quill", "Study", Default with { Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Segoe UI", "Cambria", "Consolas"), Background = "#20212C", Toolbar = "#2B2D3A", Selection = "#3B4052", TextColor = "#F6F1E9", Accent = "#C9D6FF", Separator = "#707890" }),
            ("Sepia manuscript", "Study", Default with { Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Segoe UI", "Georgia", "Consolas"), Background = "#2A211A", Toolbar = "#352B22", Selection = "#49392D", TextColor = "#FFF2D9", Accent = "#F4D3A0", Separator = "#886D53" }),
            ("OLED jade", "Near black", Default with { Background = "#07100D", Toolbar = "#101B16", Selection = "#20352C", TextColor = "#EFFFF6", Accent = "#9BE9CA", Separator = "#507B69" }),
            ("OLED amethyst", "Near black", Default with { Background = "#100B18", Toolbar = "#1B1327", Selection = "#30223F", TextColor = "#F8F0FF", Accent = "#E3C0FF", Separator = "#765A90" }),
            ("Scriptorium", "Study", Default with { Background = "#261D19", Toolbar = "#352A23", Selection = "#493A30", TextColor = "#FFF4DF", Accent = "#F4D4AB", Separator = "#89725D", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Segoe UI", "Palatino Linotype", "Consolas") }),
            ("Editorial slate", "Study", Default with { Background = "#1B2630", Toolbar = "#273746", Selection = "#3B4D5D", TextColor = "#F0F5FC", Accent = "#C3E0FF", Separator = "#6B8294", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Segoe UI", "Cambria", "Consolas") }),
            ("OLED terminal", "Near black", Default with { Background = "#080D0B", Toolbar = "#131D17", Selection = "#25352C", TextColor = "#F0F9F2", Accent = "#B7F1C8", Separator = "#527360", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Segoe UI", "Consolas") }),
            ("OLED indigo ink", "Near black", Default with { Background = "#0B0B18", Toolbar = "#17172A", Selection = "#2A2A43", TextColor = "#F5F1FF", Accent = "#C5C5FF", Separator = "#66658B", Typography = new WorkspaceTypography("Segoe UI", "Constantia", "Consolas", "Constantia", "Consolas") }),
            ("Quill and vellum", "Study", Default with { Background = "#241E18", Toolbar = "#342A22", Selection = "#493C30", TextColor = "#FFF4DF", Accent = "#F4D2A0", Separator = "#89725D", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Segoe UI", "Palatino Linotype", "Consolas") }),
            ("OLED heather", "Near black", Default with { Background = "#100D16", Toolbar = "#1D1726", Selection = "#32283F", TextColor = "#F8F0FF", Accent = "#DCC4FF", Separator = "#79658B", Typography = new WorkspaceTypography("Segoe UI", "Constantia", "Segoe UI", "Constantia", "Consolas") }),
            ("Quiet graphite", "Study", Default with { Background = "#1D2225", Toolbar = "#293034", Selection = "#3B464C", TextColor = "#F5F3EE", Accent = "#D3E7E0", Separator = "#6B7E85", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Segoe UI", "Cambria", "Consolas") }),
            ("OLED mulberry", "Near black", Default with { Background = "#130B13", Toolbar = "#211523", Selection = "#38243A", TextColor = "#FFF1FA", Accent = "#F7C3E4", Separator = "#805D7C", Typography = new WorkspaceTypography("Segoe UI", "Constantia", "Segoe UI", "Constantia", "Consolas") }),
            // Researcher season palette source: background, panel, card, foreground, accent and emphasis.
            ("Researcher S01", "Researcher", Default with { Background = "#102933", Toolbar = "#0A1E27", Selection = "#183B44", TextColor = "#F5F1DF", Accent = "#79D6CD", Separator = "#28555E" }),
            ("Researcher S02", "Researcher", Default with { Background = "#212D27", Toolbar = "#16211B", Selection = "#303D30", TextColor = "#FAF3DE", Accent = "#D4DD97", Separator = "#43533B" }),
            ("Researcher S03", "Researcher", Default with { Background = "#182439", Toolbar = "#101A2A", Selection = "#24374F", TextColor = "#F4F6FF", Accent = "#8CD7FF", Separator = "#344A63" }),
            ("Researcher S04", "Researcher", Default with { Background = "#26243C", Toolbar = "#19192B", Selection = "#38324C", TextColor = "#F9F1FF", Accent = "#CFB5FF", Separator = "#4B3E64" }),
            ("Researcher S05", "Researcher", Default with { Background = "#34251C", Toolbar = "#211A15", Selection = "#493729", TextColor = "#FFF3DB", Accent = "#F4C785", Separator = "#624A35" }),
            ("Researcher S06", "Researcher", Default with { Background = "#192E30", Toolbar = "#102124", Selection = "#294344", TextColor = "#F3F8EF", Accent = "#99E7C1", Separator = "#34584E" }),
            ("Researcher S07", "Researcher", Default with { Background = "#252A31", Toolbar = "#171B20", Selection = "#363B43", TextColor = "#FFF5E3", Accent = "#F2CB85", Separator = "#4B5053" }),
            ("Researcher S08", "Researcher", Default with { Background = "#2F2736", Toolbar = "#201B26", Selection = "#46364B", TextColor = "#FFF2F7", Accent = "#F1B2D2", Separator = "#5B4157" }),
            ("Researcher S09", "Researcher", Default with { Background = "#202B3B", Toolbar = "#121D2B", Selection = "#313D50", TextColor = "#FAF3EC", Accent = "#FFB19F", Separator = "#50444C" }),
            ("Researcher S10", "Researcher", Default with { Background = "#132A24", Toolbar = "#0B1B18", Selection = "#234139", TextColor = "#EFF8E5", Accent = "#A5E3A0", Separator = "#32584A" }),
            ("Researcher S11", "Researcher", Default with { Background = "#302638", Toolbar = "#201B29", Selection = "#42334E", TextColor = "#FCF3FF", Accent = "#E4C0FF", Separator = "#563F60" }),
            ("Researcher S12", "Researcher", Default with { Background = "#302720", Toolbar = "#1E1A16", Selection = "#45372B", TextColor = "#FFF4D9", Accent = "#F2CC86", Separator = "#5F4C37" }),
            ("Researcher S13", "Researcher", Default with { Background = "#142D36", Toolbar = "#0C2029", Selection = "#25434E", TextColor = "#F4FAF7", Accent = "#90E4E6", Separator = "#365766" }),
            ("Researcher S14", "Researcher", Default with { Background = "#24293D", Toolbar = "#151B2B", Selection = "#363D51", TextColor = "#FFF4E7", Accent = "#F2BD8B", Separator = "#4D4D63" }),
            ("Researcher S15", "Researcher", Default with { Background = "#132B3E", Toolbar = "#0D1D2C", Selection = "#23445A", TextColor = "#F2F8FF", Accent = "#91DEFF", Separator = "#34556B" }),
            ("Researcher S16", "Researcher", Default with { Background = "#302C26", Toolbar = "#201F1A", Selection = "#464037", TextColor = "#FAF5E5", Accent = "#F0D995", Separator = "#58503E" }),
            ("Researcher S17", "Researcher", Default with { Background = "#2D2930", Toolbar = "#1D1A21", Selection = "#443940", TextColor = "#FFF5EC", Accent = "#FFC39E", Separator = "#59464A" }),
            ("Researcher S18", "Researcher", Default with { Background = "#25302A", Toolbar = "#151F1A", Selection = "#37463B", TextColor = "#F6F8ED", Accent = "#B9E6AA", Separator = "#45583E" }),
            ("Researcher S19", "Researcher", Default with { Background = "#243140", Toolbar = "#15212C", Selection = "#384A5C", TextColor = "#F9F5EA", Accent = "#E8CB91", Separator = "#46576A" }),
            ("Researcher Mega Project", "Researcher", Default with { Background = "#302829", Toolbar = "#211A1C", Selection = "#45383B", TextColor = "#FFF5E2", Accent = "#F7D299", Separator = "#59453B" }),
            ("Researcher Appendices", "Researcher", Default with { Background = "#292A34", Toolbar = "#1C1C24", Selection = "#3B3D4B", TextColor = "#F8F4EA", Accent = "#C7D4F7", Separator = "#4C5063" }),
        });

    /// <summary>Compares the six palette colors without considering unrelated workspace preferences or hex casing.</summary>
    /// <param name="other">Palette to compare with this workspace.</param>
    /// <returns>True when all six colors match.</returns>
    internal bool MatchesPalette(WorkspacePreferences other) =>
        string.Equals(Background, other.Background, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Toolbar, other.Toolbar, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Selection, other.Selection, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(TextColor, other.TextColor, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Accent, other.Accent, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Separator, other.Separator, StringComparison.OrdinalIgnoreCase);

    /// <summary>Identifies a named preset from its actual colors, rather than persisting a potentially stale preset name.</summary>
    /// <returns>The matching preset name, or null for custom colors.</returns>
    internal string? PaletteName() => Palettes.FirstOrDefault(palette => MatchesPalette(palette.Colors)).Name;

    /// <summary>Tests a preset against the selected category and optional local search text.</summary>
    /// <param name="name">Preset name.</param>
    /// <param name="category">Preset category.</param>
    /// <param name="selectedCategory">Selected category, or null for all.</param>
    /// <param name="query">Name or category search text.</param>
    /// <returns>True when the preset should remain visible.</returns>
    internal static bool PaletteVisible(string name, string category, string? selectedCategory, string query) =>
        (selectedCategory is null || string.Equals(category, selectedCategory, StringComparison.OrdinalIgnoreCase)) &&
        (name.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase) || category.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Separate instruction size, or null to inherit the original heading size.</summary>
    public int? InstructionSize { get; init; }
    /// <summary>Reduce long instructions to fit the available width when possible.</summary>
    public bool AutoFitInstructions { get; init; } = true;
    /// <summary>Smallest preferred fitted instruction size, capped by the current layout maximum.</summary>
    public int MinimumInstructionSize { get; init; } = 16;
    /// <summary>Toolbar label size.</summary>
    public int ToolbarTextSize { get; init; } = 14;
    /// <summary>Toolbar icon size.</summary>
    public int IconSize { get; init; } = 28;
    /// <summary>Horizontal spacing within tabs.</summary>
    public int TabSpacing { get; init; } = 8;
    /// <summary>Vertical padding within tabs.</summary>
    public int TabVerticalSpacing { get; init; } = 3;
    /// <summary>Helper and next-action text size.</summary>
    public int DetailSize { get; init; } = 14;
    /// <summary>Footer control text size.</summary>
    public int FooterSize { get; init; } = 14;
    /// <summary>Minimum notebook base text size, in device-independent pixels.</summary>
    internal const int MinimumNotebookFontSize = 10;
    /// <summary>Maximum notebook base text size, in device-independent pixels.</summary>
    internal const int MaximumNotebookFontSize = 24;
    /// <summary>Independent base size for notebook controls, Markdown source and scaled preview.</summary>
    public int NotebookFontSize { get; init; } = 14;
    /// <summary>Whether native local spelling assistance is enabled in the notebook editor.</summary>
    public bool NotebookSpellCheck { get; init; } = true;
    /// <summary>Whether to show application icons alongside their labels.</summary>
    public bool ShowIcons { get; init; } = true;
    /// <summary>Whether to show the quick thought-capture button.</summary>
    public bool ShowQuickCapture { get; init; } = true;
    /// <summary>Whether to show a self-reported progress strip.</summary>
    public bool ShowProgressStrip { get; init; } = true;
    /// <summary>Whether new sessions prefer a compact layout while a tool is open.</summary>
    public bool StartCompact { get; init; }
    /// <summary>Whether future sessions filter additional foreground distraction shortcuts.</summary>
    public bool ExtendedShortcuts { get; init; }
    /// <summary>Whether future sessions mask standalone Windows-key Start menu activation.</summary>
    public bool MaskWindowsKey { get; init; }
    /// <summary>Explicit opt-in to recording future sessions by default.</summary>
    public bool RecordHistoryByDefault { get; init; }
    /// <summary>Workspace background.</summary>
    public string Background { get; init; } = "#202020";
    /// <summary>Toolbar surface.</summary>
    public string Toolbar { get; init; } = "#2A2A2A";
    /// <summary>Selected and hovered tab surface.</summary>
    public string Selection { get; init; } = "#3A3A3A";
    /// <summary>Ordinary workspace text.</summary>
    public string TextColor { get; init; } = "#FFFFFF";
    /// <summary>Configuration, next-action and selection accent.</summary>
    public string Accent { get; init; } = "#ADD8E6";
    /// <summary>Toolbar separators.</summary>
    public string Separator { get; init; } = "#626262";

    /// <summary>Validates an opaque RGB color, without a WPF dependency.</summary>
    /// <param name="value">Hex color string.</param>
    /// <returns>True for #RRGGBB.</returns>
    internal static bool IsColor(string? value) => value is { Length: 7 } && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit);

    /// <summary>Computes WCAG relative luminance of an already validated RGB color.</summary>
    /// <param name="value">Opaque RGB color.</param>
    /// <returns>Relative luminance.</returns>
    private static double Luminance(string value)
    {
        static double Linear(int channel)
        {
            double normalized = channel / 255.0;
            return normalized <= 0.04045 ? normalized / 12.92 : Math.Pow((normalized + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linear(Convert.ToInt32(value.Substring(1, 2), 16)) +
            0.7152 * Linear(Convert.ToInt32(value.Substring(3, 2), 16)) +
            0.0722 * Linear(Convert.ToInt32(value.Substring(5, 2), 16));
    }

    /// <summary>Checks normal-sized text contrast on the workspace surfaces.</summary>
    /// <param name="foreground">Text color.</param>
    /// <param name="background">Surface color.</param>
    /// <returns>True for at least 4.5:1 contrast.</returns>
    internal static bool HasContrast(string foreground, string background)
    {
        if (!IsColor(foreground) || !IsColor(background))
            return false;
        double first = Luminance(foreground), second = Luminance(background);
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05) >= 4.5;
    }

    /// <summary>Chooses the largest allowed instruction size that fits without additional wrapping.</summary>
    /// <param name="compact">Whether the compact workspace layout is active.</param>
    /// <param name="fits">Measures whether text fits at a candidate font size.</param>
    /// <returns>Configured maximum when fitting is off, or a readable fitted size.</returns>
    internal int FitInstructionSize(bool compact, Func<int, bool> fits)
    {
        int maximum = InstructionSize ?? HeadingSize;
        if (compact)
            maximum = Math.Min(18, maximum);
        if (!AutoFitInstructions)
            return maximum;

        int minimum = Math.Min(MinimumInstructionSize, maximum);
        for (int size = maximum; size > minimum; size--)
        {
            if (fits(size))
                return size;
        }
        // Long instructions wrap at the minimum instead of being clipped or made unreadable.
        return minimum;
    }

    /// <summary>Checks all persisted sizing, color and text-contrast requirements.</summary>
    internal bool IsValid => HeadingSize is >= 18 and <= 48 && ContentMargin is >= 0 and <= 32 &&
        (InstructionSize is null or (>= 16 and <= 48)) && MinimumInstructionSize is >= 16 and <= 48 && ToolbarTextSize is >= 10 and <= 24 &&
        IconSize is >= 16 and <= 48 && TabSpacing is >= 2 and <= 24 && TabVerticalSpacing is >= 2 and <= 12 &&
        DetailSize is >= 10 and <= 24 && FooterSize is >= 10 and <= 24 &&
        NotebookFontSize is >= MinimumNotebookFontSize and <= MaximumNotebookFontSize &&
        Typography is { IsValid: true } &&
        IsColor(Separator) && new[] { Background, Toolbar, Selection }.All(surface =>
            HasContrast(TextColor, surface) && HasContrast(Accent, surface));
}

/// <summary>Presentation strategy for one explicitly configured desktop executable.</summary>
internal enum ApplicationPresentationMode
{
    /// <summary>Hosts the actual foreign HWND for ordinary native interaction.</summary>
    NativeEmbedding,
    /// <summary>Displays a read-only live capture of the selected independent window.</summary>
    GraphicsCapture,
    /// <summary>Leaves the application as an ordinary independent desktop window.</summary>
    DesktopCompatibility,
    /// <summary>Aligns an independent desktop window with a workspace opening.</summary>
    VirtualEmbedding
}

/// <summary>Current task content, independent of session history, clocks, breaks and reusable defaults.</summary>
/// <param name="Progress">Self-reported goal, count, objective and reminder preference.</param>
/// <param name="Steps">Ordered checklist including completion marks.</param>
/// <param name="Parked">Locally retained parking lot text.</param>
internal sealed record FocusTaskCheckpoint(FocusProgress Progress, FocusStep[] Steps, string Parked)
{
    /// <summary>Optional stopping point, retained with the task independently of history.</summary>
    public string DefinitionOfDone { get; init; } = "";

    /// <summary>Separate notebook content; null identifies older checkpoints with combined notes in Parked.</summary>
    public string? Notebook { get; init; }
    /// <summary>Additional work-note pages; older checkpoints default to no extra pages.</summary>
    public NotebookPage[] NotebookPages { get; init; } = Array.Empty<NotebookPage>();
    /// <summary>Previous saved page contents retained until explicitly cleared, independent of opt-in session history.</summary>
    public NotebookRevision[] NotebookRevisions { get; init; } = Array.Empty<NotebookRevision>();
    /// <summary>Head of immutable revision batches; older checkpoints contain inline revisions instead.</summary>
    public Guid? NotebookRevisionHead { get; init; }
    /// <summary>Explicit user-authored navigation anchors for notebook pages.</summary>
    public NotebookBookmark[] NotebookBookmarks { get; init; } = Array.Empty<NotebookBookmark>();
    /// <summary>Last explicitly selected notebook page.</summary>
    public Guid ActiveNotebookPage { get; init; }

    /// <summary>Restores independent note areas, preserving all legacy text verbatim as work notes.</summary>
    internal FocusCompanion RestoreContent(FocusCompanion current) => current with
    {
        Steps = Steps,
        DefinitionOfDone = DefinitionOfDone,
        Notebook = Notebook ?? Parked,
        NotebookPages = NotebookPages,
        Parked = Notebook is null ? "" : Parked
    };

    /// <summary>Validates persisted content without a WPF dependency.</summary>
    internal bool IsValid => Progress is not null && Progress.Unit is not null && Progress.NextAction is not null &&
        Progress.Target is >= 0 and <= 1000000 && Progress.Completed is >= 0 and <= 1000000 &&
        Progress.CheckInMinutes is 0 or 15 or 25 or 45 or 60 &&
        Steps is not null && Steps.Length <= 200 && Steps.All(step => step is not null && !string.IsNullOrWhiteSpace(step.Text)) &&
        Parked is not null &&
        NotebookWorkspace.ValidPages(NotebookPages) &&
        NotebookRevisions is not null &&
        NotebookRevisions.All(revision => revision is { IsValid: true }) &&
        NotebookBookmarks is not null && NotebookBookmarks.All(mark => mark is { IsValid: true } &&
            (mark.PageId == Guid.Empty || NotebookPages.Any(page => page.Id == mark.PageId))) &&
        (ActiveNotebookPage == Guid.Empty || NotebookPages.Any(page => page.Id == ActiveNotebookPage)) &&
        DefinitionOfDone is not null && DefinitionOfDone.Length <= 4000;
}

/// <summary>A locally retained toolbar entry, independent of session history and task configuration.</summary>
/// <param name="Kind">Configured resource, temporary website or additional document.</param>
/// <param name="Name">Configured resource name or last visible temporary title.</param>
/// <param name="Target">Configured target or temporary URL/executable.</param>
/// <param name="Open">Whether the entry represented an opened view.</param>
/// <param name="Address">Last restorable browser address, if present.</param>
/// <param name="Width">Optional explicit toolbar width in device-independent pixels.</param>
internal sealed record RetainedWorkspaceTab(string Kind, string Name, string Target, bool Open, string? Address = null, double? Width = null)
{
    /// <summary>Whether to show a fixed resource shortcut.</summary>
    public bool Pinned { get; init; }
    /// <summary>Optional user-defined resource group; independent of tab order and pin state.</summary>
    public string Group { get; init; } = "";
    /// <summary>Maximum fixed shortcuts, to protect workspace navigation space.</summary>
    internal const int MaximumPins = 3;

    /// <summary>Minimum explicit tab width.</summary>
    internal const double MinimumWidth = 96;
    /// <summary>Maximum explicit tab width.</summary>
    internal const double MaximumWidth = 640;
    /// <summary>Maximum automatic tab width.</summary>
    internal const double AutomaticMaximumWidth = 260;

    /// <summary>Whether the entry belongs to the current task configuration rather than a temporary tab.</summary>
    internal bool Configured => Kind == "configured";
    /// <summary>Validates supported targets and bounded local text without creating a view.</summary>
    internal bool IsValid => !string.IsNullOrWhiteSpace(Name) && Name.Length <= 8192 &&
        !string.IsNullOrWhiteSpace(Target) && Target.Length <= 65536 &&
        Group is not null && (Width is null || Width.Value >= MinimumWidth && Width.Value <= MaximumWidth) &&
        (Kind switch
        {
            "configured" => RestorableAddress(Target) || IsExecutable(Target),
            "web" => RestorableAddress(Target) && Open,
            "document" => IsExecutable(Target) && Open && Address is null,
            _ => false
        }) && (Address is null || (Open && RestorableAddress(Address) && (Kind == "web" || RestorableAddress(Target))));

    /// <summary>Accepts ordinary HTTP(S) addresses and blank tabs, excluding embedded URL credentials.</summary>
    internal static bool RestorableAddress(string? address) => address == "about:blank" ||
        (address is not null && address.Length <= 65536 && FocusTasks.TryWebUri(address, out Uri? uri) &&
            uri is not null && string.IsNullOrEmpty(uri.UserInfo));

    /// <summary>Checks an absolute executable target without launching it.</summary>
    private static bool IsExecutable(string target) => Path.IsPathFullyQualified(target) &&
        Path.GetExtension(target).Equals(".exe", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Per-task ordered workspace descriptors; never stores native handles, process identifiers or capture consent.</summary>
/// <param name="Tabs">Toolbar entries in visual order.</param>
/// <param name="LastIndex">Last used open entry index, or -1.</param>
internal sealed record RetainedWorkspace(RetainedWorkspaceTab[] Tabs, int LastIndex)
{
    /// <summary>Checks file bounds and the optional resume target.</summary>
    internal bool IsValid => Tabs is not null && Tabs.Length <= 1024 &&
        Tabs.All(tab => tab is not null && tab.IsValid) &&
        Tabs.Count(tab => tab.Open) <= 32 && Tabs.Count(tab => tab.Pinned) <= RetainedWorkspaceTab.MaximumPins &&
        (LastIndex == -1 || LastIndex >= 0 && LastIndex < Tabs.Length && Tabs[LastIndex].Open);
}

/// <summary>Stores retained task content, explicitly saved defaults, handoffs, appearance and opted-in session summaries locally.</summary>
internal sealed class FocusLocalStore
{
    /// <summary>Directory dedicated to focus tools.</summary>
    internal string DirectoryPath { get; }

    private readonly object checkpointGate = new();
    private readonly Dictionary<string, CheckpointCache> checkpointCache = new(StringComparer.OrdinalIgnoreCase);
    private sealed record CheckpointCache(FocusTaskCheckpoint? Value, long Length, DateTime Modified);

    /// <summary>Creates a store without writing to disk.</summary>
    /// <param name="directory">Optional isolated storage directory.</param>
    internal FocusLocalStore(string? directory = null) => DirectoryPath = directory ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LockdownAndFocus", "Focus");

    /// <summary>Reads the last confirmed task as a selector preference, not a session to resume.</summary>
    /// <remarks>Older installations without this preference can use their most recently started recorded session.
    /// This does not enable session history or restore progress.</remarks>
    /// <returns>Remembered task name, or null when neither a preference nor history exists.</returns>
    internal string? LoadLastTask()
    {
        string path = Path.Combine(DirectoryPath, "last-task.json");
        if (!File.Exists(path))
            return Read().Records.OrderByDescending(record => record.Started).FirstOrDefault()?.Task;
        string? name = JsonSerializer.Deserialize<string>(File.ReadAllText(path));
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }

    /// <summary>Remembers a confirmed task without storing progress, display name or session history.</summary>
    /// <param name="name">Confirmed configured task name.</param>
    internal void SaveLastTask(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A task name is required.", nameof(name));
        Write(Path.Combine(DirectoryPath, "last-task.json"), name);
    }

    /// <summary>Loads the task's retained tab descriptors without opening any resource.</summary>
    internal RetainedWorkspace? LoadRetainedWorkspace(string task)
    {
        string path = TaskPath(task, "task-workspace");
        if (!File.Exists(path))
            return null;
        var value = JsonSerializer.Deserialize<RetainedWorkspace>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid retained workspace.");
    }

    /// <summary>Writes the accepted task's tab order and restorable descriptors separately from history.</summary>
    internal void SaveRetainedWorkspace(string task, RetainedWorkspace value)
    {
        if (!value.IsValid)
            throw new ArgumentException("Invalid retained workspace.", nameof(value));
        Write(TaskPath(task, "task-workspace"), value);
    }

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

    /// <summary>Loads the global personal notebook lexicon, independently of task contents.</summary>
    internal HashSet<string> LoadNotebookDictionary()
    {
        string path = Path.Combine(DirectoryPath, "notebook-dictionary.json");
        if (!File.Exists(path)) return new(StringComparer.OrdinalIgnoreCase);
        using var stream = File.OpenRead(path);
        var words = JsonSerializer.Deserialize<string[]>(stream) ?? throw new FormatException("Invalid notebook dictionary.");
        if (words.Any(word => !NotebookDictionary.IsWord(word))) throw new FormatException("Invalid personal word.");
        return NotebookDictionary.ReadWords(words, out _);
    }

    /// <summary>Atomically persists validated personal words without altering manuscripts.</summary>
    internal void SaveNotebookDictionary(IEnumerable<string> words)
    {
        var entries = words.ToArray();
        if (entries.Any(word => !NotebookDictionary.IsWord(word))) throw new ArgumentException("Invalid personal word.", nameof(words));
        Write(Path.Combine(DirectoryPath, "notebook-dictionary.json"),
            NotebookDictionary.ReadWords(entries, out _).OrderBy(word => word, StringComparer.OrdinalIgnoreCase).ToArray());
    }

    /// <summary>Loads named theme favorites independently of accepted colors and task settings.</summary>
    internal string[] LoadThemeFavorites()
    {
        string path = Path.Combine(DirectoryPath, "theme-favorites.json");
        if (!File.Exists(path))
            return Array.Empty<string>();
        return (JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? Array.Empty<string>())
            .Where(name => WorkspacePreferences.Palettes.Any(palette => palette.Name == name)).Distinct().ToArray();
    }

    /// <summary>Stores recognized favorites without changing the accepted workspace palette.</summary>
    internal void SaveThemeFavorites(IEnumerable<string> names) =>
        Write(Path.Combine(DirectoryPath, "theme-favorites.json"), names.Where(name => WorkspacePreferences.Palettes.Any(palette => palette.Name == name)).Distinct().ToArray());

    /// <summary>Loads the independent notebook layout or its default without writing.</summary>
    internal NotebookLayoutPreferences LoadNotebookLayout()
    {
        string path = Path.Combine(DirectoryPath, "notebook-layout.json");
        if (!File.Exists(path))
            return new();
        var value = JsonSerializer.Deserialize<NotebookLayoutPreferences>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid notebook layout.");
    }

    /// <summary>Retains a validated preferred sidebar size, split and scroll preference.</summary>
    internal void SaveNotebookLayout(NotebookLayoutPreferences value)
    {
        if (!value.IsValid)
            throw new ArgumentException("Invalid notebook layout.", nameof(value));
        Write(Path.Combine(DirectoryPath, "notebook-layout.json"), value);
    }

    /// <summary>Loads an explicit task palette independently of global preferences.</summary>
    internal WorkspacePalette? LoadTaskPalette(string task)
    {
        string path = TaskPath(task, "task-palette");
        if (!File.Exists(path))
            return null;
        var value = JsonSerializer.Deserialize<WorkspacePalette>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid task palette.");
    }

    /// <summary>Stores validated theme roles for a task, or removes the override.</summary>
    internal void SaveTaskPalette(string task, WorkspacePalette? value)
    {
        string path = TaskPath(task, "task-palette");
        if (value is null)
            File.Delete(path);
        else
        {
            if (!value.IsValid)
                throw new ArgumentException("Invalid task palette.", nameof(value));
            Write(path, value);
        }
    }

    /// <summary>Loads an explicitly saved presentation preference for an exact executable path.</summary>
    /// <param name="executable">Configured executable, not its display label.</param>
    /// <returns>Saved presentation mode, or native embedding by default.</returns>
    internal ApplicationPresentationMode LoadApplicationPresentation(string executable)
    {
        string path = TaskPath(Path.GetFullPath(executable), "application-presentation");
        if (!File.Exists(path))
            return ApplicationPresentationMode.NativeEmbedding;
        var value = JsonSerializer.Deserialize<ApplicationPresentationMode>(File.ReadAllText(path));
        return Enum.IsDefined(value) ? value : throw new FormatException("Invalid application presentation preference.");
    }

    /// <summary>Explicitly saves an executable-specific presentation preference, not capture consent.</summary>
    /// <param name="executable">Exact configured executable path.</param>
    /// <param name="mode">Chosen presentation backend.</param>
    internal void SaveApplicationPresentation(string executable, ApplicationPresentationMode mode)
    {
        if (!Enum.IsDefined(mode))
            throw new ArgumentOutOfRangeException(nameof(mode));
        Write(TaskPath(Path.GetFullPath(executable), "application-presentation"), mode);
    }

    /// <summary>Atomically writes a summary, with one file per session ID.</summary>
    /// <param name="record">Opted-in session summary.</param>
    internal void Save(FocusSessionRecord record) => Write(Path.Combine(DirectoryPath, "session-" + record.Id.ToString("N") + ".json"), record);

    /// <summary>Deletes an individual session checkpoint.</summary>
    /// <param name="id">Session identifier.</param>
    internal void DeleteSession(Guid id) => File.Delete(Path.Combine(DirectoryPath, "session-" + id.ToString("N") + ".json"));

    /// <summary>Returns the 200 most recent readable summaries and a skipped-file count.</summary>
    /// <returns>History records and invalid file count.</returns>
    internal (FocusSessionRecord[] Records, int Skipped) Read()
    {
        var (records, skipped) = ReadAll();
        return (records.Take(200).ToArray(), skipped);
    }

    /// <summary>Reads all available recorded summaries, without the history viewer's display limit.</summary>
    /// <returns>Readable summaries ordered by last checkpoint and invalid file count.</returns>
    internal (FocusSessionRecord[] Records, int Skipped) ReadAll()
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
        return (records.OrderByDescending(record => record.Ended).ToArray(), skipped);
    }

    /// <summary>Deletes only session summaries; retained task checkpoints and templates are unaffected.</summary>
    internal void ClearHistory()
    {
        if (!Directory.Exists(DirectoryPath))
            return;
        foreach (string path in Directory.EnumerateFiles(DirectoryPath, "session-*.json"))
            File.Delete(path);
    }

    /// <summary>Loads accepted task content, or null when only legacy defaults and templates exist.</summary>
    /// <param name="task">Configured task name.</param>
    /// <returns>Retained task checkpoint or null.</returns>
    internal FocusTaskCheckpoint? LoadTaskCheckpoint(string task)
    {
        lock (checkpointGate)
        {
            // Keep only the active task's potentially large manuscript history in the store cache.
            checkpointCache.Clear();
            return ReadCheckpoint(task, refresh: true);
        }
    }

    /// <summary>Reads the checkpoint and its committed revision chain without writing on load.</summary>
    private FocusTaskCheckpoint? ReadCheckpoint(string task, bool refresh = false)
    {
        string path = TaskPath(task, "task-checkpoint");
        var info = new FileInfo(path);
        long length = info.Exists ? info.Length : -1;
        DateTime modified = info.Exists ? info.LastWriteTimeUtc : DateTime.MinValue;
        if (!refresh && checkpointCache.TryGetValue(path, out var cached) && cached.Length == length && cached.Modified == modified)
            return cached.Value;
        if (!info.Exists)
        {
            checkpointCache[path] = new CheckpointCache(null, length, modified);
            return null;
        }
        using var stream = File.OpenRead(path);
        var checkpoint = JsonSerializer.Deserialize<FocusTaskCheckpoint>(stream);
        if (checkpoint is not { IsValid: true })
            throw new FormatException("Invalid retained task checkpoint.");
        if (checkpoint.NotebookRevisionHead is Guid head)
        {
            if (checkpoint.NotebookRevisions.Length != 0)
                throw new FormatException("Ambiguous notebook revision storage.");
            var revisions = new List<NotebookRevision>();
            var visited = new HashSet<Guid>();
            Guid? next = head;
            while (next is Guid id)
            {
                if (id == Guid.Empty || !visited.Add(id))
                    throw new FormatException("Invalid notebook revision chain.");
                using var batchStream = File.OpenRead(RevisionBatchPath(task, id));
                var batch = JsonSerializer.Deserialize<NotebookRevisionBatch>(batchStream);
                if (batch is not { IsValid: true })
                    throw new FormatException("Invalid notebook revision batch.");
                revisions.AddRange(batch.Revisions);
                next = batch.Previous;
            }
            checkpoint = checkpoint with { NotebookRevisions = revisions.ToArray() };
        }
        checkpointCache[path] = new CheckpointCache(checkpoint, length, modified);
        return checkpoint;
    }

    /// <summary>Task-isolated revision storage, independent of session history.</summary>
    private string RevisionDirectory(string task) => Path.ChangeExtension(TaskPath(task, "task-notebook-revisions"), null);
    private string RevisionBatchPath(string task, Guid id) => Path.Combine(RevisionDirectory(task), id.ToString("N") + ".json");

    /// <summary>Atomically retains an accepted checkpoint without enabling session history.</summary>
    /// <param name="task">Configured task name.</param>
    /// <param name="checkpoint">Accepted task content.</param>
    internal string? SaveTaskCheckpoint(string task, FocusTaskCheckpoint checkpoint, bool clearNotebookRevisions = false)
    {
        if (!checkpoint.IsValid)
            throw new ArgumentException("Invalid retained task checkpoint.", nameof(checkpoint));
        lock (checkpointGate)
        {
            string path = TaskPath(task, "task-checkpoint");
            var previous = ReadCheckpoint(task);
            var oldRevisions = previous?.NotebookRevisions ?? Array.Empty<NotebookRevision>();
            var revisions = checkpoint.NotebookRevisions;
            Guid? head = previous?.NotebookRevisionHead;
            if (revisions.Length == 0)
            {
                if (oldRevisions.Length > 0 && !clearNotebookRevisions)
                    throw new InvalidOperationException("Retained notebook history can only be removed by an explicit clear operation.");
                head = null;
            }
            else
            {
                int prefix = NotebookWorkspace.AddedRevisionCount(oldRevisions, revisions);
                if (prefix < 0)
                    throw new InvalidOperationException("Notebook revision history changed unexpectedly. Reload before saving.");
                if (head is null)
                    prefix = revisions.Length;
                if (prefix > 0)
                {
                    Guid id = Guid.NewGuid();
                    Directory.CreateDirectory(RevisionDirectory(task));
                    Write(RevisionBatchPath(task, id), new NotebookRevisionBatch(head, revisions.Take(prefix).ToArray()));
                    head = id;
                }
            }
            var accepted = checkpoint with { NotebookRevisionHead = head };
            // Existing revision batches are immutable. Commit the new reference only after its batch is written.
            if (previous is null || !NotebookWorkspace.SameCheckpoint(previous, accepted))
            {
                Write(path, accepted with { NotebookRevisions = Array.Empty<NotebookRevision>() });
                var info = new FileInfo(path);
                checkpointCache.Clear();
                checkpointCache[path] = new CheckpointCache(accepted, info.Length, info.LastWriteTimeUtc);
            }
            // Explicitly cleared history is physically removed only after the checkpoint commits.
            if (clearNotebookRevisions && revisions.Length == 0 && Directory.Exists(RevisionDirectory(task)))
            {
                try { Directory.Delete(RevisionDirectory(task), true); }
                catch (Exception exception)
                {
                    // Current content and the empty history reference have committed.
                    // Remaining physical files are unreachable, but explicitly report the cleanup failure.
                    return "Notebook history cleared, but some old recovery files could not be deleted: " + exception.Message;
                }
            }
            return null;
        }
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
            using (var stream = File.Create(temporary))
                JsonSerializer.Serialize(stream, value);
            File.Move(temporary, path, true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }
}
