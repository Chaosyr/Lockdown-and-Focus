using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace Lockdown_and_Focus;

/// <summary>A self-reported task checklist step.</summary>
/// <param name="Text">Description of the step.</param>
/// <param name="Completed">Whether the operator marked it complete.</param>
internal sealed record FocusStep(string Text, bool Completed);

/// <summary>Explicit template application modes. Merge never removes existing duplicates or completion marks.</summary>
internal enum ChecklistTemplateMode
{
    Merge,
    Append,
    Replace
}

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

    /// <summary>Checks whether a task has an established series stopping point.</summary>
    internal static bool NeedsSeriesPlan(string? stoppingPoint) => string.IsNullOrWhiteSpace(stoppingPoint);

    /// <summary>Validates an intention and stopping point.</summary>
    internal static bool ValidSessionPlan(string intention, string stoppingPoint) =>
        !string.IsNullOrWhiteSpace(intention) && !string.IsNullOrWhiteSpace(stoppingPoint);

    /// <summary>Applies a plan without resetting retained task content.</summary>
    internal FocusCompanion WithSessionPlan(string intention, string stoppingPoint) =>
        this with { Intention = intention.Trim(), DefinitionOfDone = stoppingPoint.Trim() };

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

    /// <summary>Matches resource search words independently across the visible name, state and target.
    /// </summary>
    /// <param name="label">Resource identity, state and target text.</param>
    /// <param name="query">Local search query; every whitespace-delimited word must match.</param>
    /// <returns>True for an empty query or when all search words occur.</returns>
    internal static bool ResourceSearchMatches(string label, string query) =>
        query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).All(word => label.Contains(word, StringComparison.OrdinalIgnoreCase));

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

    /// <summary>Combines explicitly selected unchecked template steps with the current draft.</summary>
    /// <param name="existing">Current accepted draft steps and completion marks.</param>
    /// <param name="incoming">Previewed template steps; any completion marks are ignored.</param>
    /// <param name="mode">Replace, append including duplicates, or merge distinct new labels.</param>
    /// <returns>New checklist array. Merge and append preserve every existing step and its tick.</returns>
    internal static FocusStep[] ApplyChecklistTemplate(FocusStep[] existing, FocusStep[] incoming, ChecklistTemplateMode mode)
    {
        FocusStep[] fresh = incoming.Select(step => step with { Completed = false }).ToArray();
        switch (mode)
        {
            case ChecklistTemplateMode.Replace:
                return fresh;
            case ChecklistTemplateMode.Append:
                return existing.Concat(fresh).ToArray();
            case ChecklistTemplateMode.Merge:
                HashSet<string> labels = new(existing.Select(step => step.Text.Trim()), StringComparer.OrdinalIgnoreCase);
                return existing.Concat(fresh.Where(step => labels.Add(step.Text.Trim()))).ToArray();
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }

    /// <summary>Parses one unchecked step per nonempty line without imposing a count ceiling.</summary>
    /// <param name="text">Multiline checklist description.</param>
    /// <returns>New unchecked steps.</returns>
    internal static FocusStep[] ParseSteps(string text) => text.Split('\n')
        .Select(line => line.Trim()).Where(line => line.Length > 0)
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
    internal bool IsValid => Unit is not null && Target is >= 0 and <= int.MaxValue &&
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

    /// <summary>Optional local shortcut overrides; absent entries use defaults and empty values disable commands.</summary>
    public Dictionary<string, string> Keybindings { get; init; } = new(StringComparer.Ordinal);

    /// <summary>Five font-family roles included with theme colors; sizing and behavior remain independent.</summary>
    public WorkspaceTypography Typography { get; init; } = WorkspaceTypography.Default;

    /// <summary>Whether the selected global or task theme supplies the base font families.</summary>
    public bool UseThemeTypography { get; init; } = true;

    /// <summary>Optional personal role overrides, independent of theme selection and task palette.</summary>
    public WorkspaceFontOverrides FontOverrides { get; init; } = WorkspaceFontOverrides.Empty;

    /// <summary>Personal roles take precedence over the enabled theme or original application defaults.</summary>
    internal WorkspaceTypography EffectiveTypography => FontOverrides.Apply(UseThemeTypography ? Typography : WorkspaceTypography.Default);

    /// <summary>Named theme presets with color and font roles; all other settings retain their defaults.</summary>
    private static IReadOnlyList<(string Name, string Category, WorkspacePreferences Colors)> AuthoredPalettes { get; } =
        Array.AsReadOnly(new (string Name, string Category, WorkspacePreferences Colors)[]
        {
            ("Neutral charcoal", "Neutral", Default with { Background = "#202020", Toolbar = "#2A2A2A", Selection = "#3A3A3A", TextColor = "#FFFFFF", Accent = "#ADD8E6", Separator = "#626262" }),
            ("Midnight blue", "Cool", Default with { Background = "#151D2B", Toolbar = "#202C40", Selection = "#344760", TextColor = "#FFFFFF", Accent = "#A8D5FF", Separator = "#626262", Typography = new WorkspaceTypography("Aptos", "Aptos Display", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Forest", "Nature", Default with { Background = "#17241E", Toolbar = "#25352C", Selection = "#374B3D", TextColor = "#FFFFFF", Accent = "#BDEAC9", Separator = "#626262", Typography = new WorkspaceTypography("Trebuchet MS", "Constantia", "Source Sans 3", "Book Antiqua", "Fira Code") }),
            ("Plum", "Violet & rose", Default with { Background = "#241A2B", Toolbar = "#33263D", Selection = "#483553", TextColor = "#FFFFFF", Accent = "#EACBFF", Separator = "#626262", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Aptos", "Garamond", "JetBrains Mono") }),
            ("Warm charcoal", "Warm", Default with { Background = "#403838", Toolbar = "#353030", Selection = "#514747", TextColor = "#FFFFFF", Accent = "#ADD8E6", Separator = "#626262", Typography = new WorkspaceTypography("Calibri", "Franklin Gothic Medium", "Calibri", "Cambria", "Lucida Console") }),
            ("Obsidian", "Neutral", Default with { Background = "#111214", Toolbar = "#1B1D20", Selection = "#30343A", TextColor = "#F0F1F3", Accent = "#BFC8D8", Separator = "#545961", Typography = new WorkspaceTypography("Inter", "Bahnschrift", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Slate", "Neutral", Default with { Background = "#202830", Toolbar = "#2A343E", Selection = "#3D4B58", TextColor = "#F1F5F9", Accent = "#C0D7EF", Separator = "#687A89", Typography = new WorkspaceTypography("Tahoma", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") }),
            ("Deep ocean", "Cool", Default with { Background = "#10232B", Toolbar = "#19323B", Selection = "#274550", TextColor = "#EDF8FA", Accent = "#A7E3EA", Separator = "#537A86", Typography = new WorkspaceTypography("Lato", "Montserrat", "Source Code Pro", "Lato", "Source Code Pro") }),
            ("Teal dusk", "Nature", Default with { Background = "#142522", Toolbar = "#203630", Selection = "#324D43", TextColor = "#EDF7F1", Accent = "#A7E6CF", Separator = "#55786A", Typography = new WorkspaceTypography("Candara", "Raleway", "Cascadia Mono", "Candara", "Cascadia Code") }),
            ("Moss", "Nature", Default with { Background = "#25291D", Toolbar = "#333A28", Selection = "#454F35", TextColor = "#F5F7E8", Accent = "#DBE6A7", Separator = "#687652", Typography = new WorkspaceTypography("Verdana", "Bitter", "Verdana", "Bitter", "IBM Plex Mono") }),
            ("Sepia", "Warm", Default with { Background = "#29221B", Toolbar = "#382E24", Selection = "#4B3D2D", TextColor = "#F7EFDF", Accent = "#EBCB96", Separator = "#826D53", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Georgia", "Baskerville", "Courier New") }),
            ("Ember", "Warm", Default with { Background = "#2B1D1B", Toolbar = "#392724", Selection = "#503530", TextColor = "#FFF0E9", Accent = "#FFC4A5", Separator = "#956D60", Typography = new WorkspaceTypography("Trebuchet MS", "Oswald", "Fira Mono", "Trebuchet MS", "Fira Code") }),
            ("Burgundy", "Violet & rose", Default with { Background = "#2B1B25", Toolbar = "#392633", Selection = "#503747", TextColor = "#FCECF4", Accent = "#F4BDD4", Separator = "#865C75", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Aptos", "Garamond", "Inconsolata") }),
            ("Lavender dusk", "Violet & rose", Default with { Background = "#232238", Toolbar = "#302F47", Selection = "#45425E", TextColor = "#F4F0FF", Accent = "#D6CBFF", Separator = "#787397", Typography = new WorkspaceTypography("Nunito Sans", "Quicksand", "Fira Mono", "Nunito Sans", "Fira Code") }),
            ("Graphite gold", "Warm", Default with { Background = "#232220", Toolbar = "#302E2A", Selection = "#45423B", TextColor = "#F5F2E9", Accent = "#F0D58A", Separator = "#7D7359", Typography = new WorkspaceTypography("Arial", "Copperplate Gothic Light", "Consolas", "Century Schoolbook", "Consolas") }),
            ("Ink", "Neutral", Default with { Background = "#101014", Toolbar = "#19191F", Selection = "#2B2A35", TextColor = "#F1EFF6", Accent = "#D8D0F0", Separator = "#565265", Typography = new WorkspaceTypography("Inter", "IBM Plex Sans", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Pewter", "Neutral", Default with { Background = "#25272A", Toolbar = "#303337", Selection = "#41464C", TextColor = "#F5F6F7", Accent = "#CFDBE2", Separator = "#777D83", Typography = new WorkspaceTypography("Tahoma", "Aptos Display", "Cascadia Mono", "Tahoma", "Cascadia Code") }),
            ("Carbon mint", "Neutral", Default with { Background = "#161C1C", Toolbar = "#202929", Selection = "#334040", TextColor = "#F1FAF8", Accent = "#B2F0D8", Separator = "#586F69", Typography = new WorkspaceTypography("DM Sans", "Space Grotesk", "Space Mono", "DM Sans", "Space Mono") }),
            ("Glacier", "Cool", Default with { Background = "#162532", Toolbar = "#233746", Selection = "#354E61", TextColor = "#F1FAFF", Accent = "#BCE6FF", Separator = "#66869B", Typography = new WorkspaceTypography("Calibri", "Exo 2", "Ubuntu Mono", "Calibri", "Ubuntu Mono") }),
            ("Cobalt", "Cool", Default with { Background = "#161C35", Toolbar = "#222D49", Selection = "#334366", TextColor = "#EFF3FF", Accent = "#C2D2FF", Separator = "#62749C", Typography = new WorkspaceTypography("Roboto", "Rajdhani", "Roboto Mono", "Roboto", "Roboto Mono") }),
            ("Storm", "Cool", Default with { Background = "#222A38", Toolbar = "#2E394A", Selection = "#414F64", TextColor = "#F0F4FC", Accent = "#C3D8F5", Separator = "#75869F", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") }),
            ("Aurora", "Cool", Default with { Background = "#152730", Toolbar = "#203944", Selection = "#2F4C57", TextColor = "#EFFAF9", Accent = "#A9E9DA", Separator = "#608D91", Typography = new WorkspaceTypography("Nunito", "Manrope", "Cascadia Mono", "Nunito", "Cascadia Code") }),
            ("Pine", "Nature", Default with { Background = "#13211A", Toolbar = "#1E3025", Selection = "#30463A", TextColor = "#F0F8F0", Accent = "#B9E4BE", Separator = "#567A5F", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya", "Aptos", "Alegreya", "Fira Code") }),
            ("Fern", "Nature", Default with { Background = "#1D2923", Toolbar = "#29392E", Selection = "#394D3E", TextColor = "#F4F8ED", Accent = "#D2E7B2", Separator = "#6B866C", Typography = new WorkspaceTypography("Candara", "Fraunces", "Candara", "Literata", "Inconsolata") }),
            ("Sage", "Nature", Default with { Background = "#232C28", Toolbar = "#303C36", Selection = "#43554B", TextColor = "#F0F5EF", Accent = "#D5E8D1", Separator = "#788E80", Typography = new WorkspaceTypography("Lato", "Libre Baskerville", "Source Sans 3", "Libre Baskerville", "Source Code Pro") }),
            ("Cedar", "Warm", Default with { Background = "#30231E", Toolbar = "#3F3028", Selection = "#564035", TextColor = "#FFF3E9", Accent = "#F2C6AA", Separator = "#977862", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Calibri", "Bookman Old Style", "Courier Prime") }),
            ("Amber", "Warm", Default with { Background = "#2C2417", Toolbar = "#3D321F", Selection = "#52442B", TextColor = "#FFF5DF", Accent = "#FFDA94", Separator = "#8C7852", Typography = new WorkspaceTypography("Franklin Gothic Book", "Rockwell", "Consolas", "Charter", "Courier Prime") }),
            ("Terracotta", "Warm", Default with { Background = "#30201E", Toolbar = "#412C29", Selection = "#573D37", TextColor = "#FFF0E9", Accent = "#FFC5B0", Separator = "#9A776D", Typography = new WorkspaceTypography("Ubuntu", "Lora", "Ubuntu Mono", "Lora", "Ubuntu Mono") }),
            ("Mulberry", "Violet & rose", Default with { Background = "#2A1D31", Toolbar = "#392943", Selection = "#4F3A59", TextColor = "#FAEFFB", Accent = "#EDC7F0", Separator = "#8E7099", Typography = new WorkspaceTypography("Aptos", "Playfair Display", "Aptos", "Crimson Pro", "JetBrains Mono") }),
            ("Amethyst", "Violet & rose", Default with { Background = "#211E36", Toolbar = "#302A48", Selection = "#443B60", TextColor = "#F5F0FF", Accent = "#DCC5FF", Separator = "#81719D", Typography = new WorkspaceTypography("Poppins", "Cinzel", "Cascadia Mono", "Spectral", "Cascadia Code") }),
            ("Rosewood", "Violet & rose", Default with { Background = "#302129", Toolbar = "#402E38", Selection = "#563E4C", TextColor = "#FFF1F5", Accent = "#F7C7D6", Separator = "#977587", Typography = new WorkspaceTypography("Candara", "Libre Caslon Display", "Calibri", "Libre Caslon Text", "Inconsolata") }),
            ("Library lamplight", "Study", Default with { Background = "#201A16", Toolbar = "#2B231D", Selection = "#423329", TextColor = "#FFF4DF", Accent = "#FFD8A0", Separator = "#79634C", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Aptos", "Garamond", "Courier Prime") }),
            ("Chalkboard", "Study", Default with { Background = "#14201D", Toolbar = "#1C2C26", Selection = "#2C4037", TextColor = "#F3FAED", Accent = "#D0F0B7", Separator = "#5D7A6B", Typography = new WorkspaceTypography("Trebuchet MS", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Cascadia Code") }),
            ("Drafting blueprint", "Study", Default with { Background = "#12243B", Toolbar = "#1C304B", Selection = "#2A425E", TextColor = "#F0F6FF", Accent = "#A7DEFF", Separator = "#5B7895", Typography = new WorkspaceTypography("Bahnschrift", "DIN Alternate", "Cascadia Mono", "Segoe UI", "Cascadia Code") }),
            ("Ink & parchment", "Study", Default with { Background = "#25232A", Toolbar = "#302D35", Selection = "#443E46", TextColor = "#FFF2D8", Accent = "#F3CDA0", Separator = "#81736F", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Aptos", "Palatino Linotype", "Courier Prime") }),
            ("OLED neutral", "Near black", Default with { Background = "#08090A", Toolbar = "#111315", Selection = "#23272A", TextColor = "#F1F3F4", Accent = "#CCD8E0", Separator = "#505961", Typography = new WorkspaceTypography("Inter", "Inter", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("OLED cyan", "Near black", Default with { Background = "#070D10", Toolbar = "#0D171B", Selection = "#1B2B31", TextColor = "#EAFBFF", Accent = "#82E7F2", Separator = "#42646E", Typography = new WorkspaceTypography("Bahnschrift", "Orbitron", "Cascadia Mono", "IBM Plex Sans", "Cascadia Code") }),
            ("OLED amber", "Near black", Default with { Background = "#100C07", Toolbar = "#1A140B", Selection = "#2C2214", TextColor = "#FFF3DC", Accent = "#FFD080", Separator = "#735B37", Typography = new WorkspaceTypography("IBM Plex Sans", "Chakra Petch", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("OLED orchid", "Near black", Default with { Background = "#0D0912", Toolbar = "#181020", Selection = "#2C2037", TextColor = "#FAF0FF", Accent = "#E9B6FF", Separator = "#6E547F", Typography = new WorkspaceTypography("DM Sans", "Sora", "Fira Mono", "DM Sans", "Fira Code") }),
            ("Candlelit vellum", "Study", Default with { Background = "#231B16", Toolbar = "#30251C", Selection = "#443225", TextColor = "#FFF2DB", Accent = "#FFD6A0", Separator = "#826950", Typography = new WorkspaceTypography("Corbel", "EB Garamond", "Aptos", "EB Garamond", "Courier Prime") }),
            ("Rainy windows", "Study", Default with { Background = "#19262D", Toolbar = "#23353F", Selection = "#354B56", TextColor = "#EFF8FF", Accent = "#B8E8ED", Separator = "#67838E", Typography = new WorkspaceTypography("Lato", "Merriweather", "Source Sans 3", "Merriweather", "Source Code Pro") }),
            ("OLED rose", "Near black", Default with { Background = "#11090D", Toolbar = "#1B1117", Selection = "#30212A", TextColor = "#FFF1F6", Accent = "#FFC0DB", Separator = "#745564", Typography = new WorkspaceTypography("Nunito Sans", "Outfit", "JetBrains Mono", "Nunito Sans", "JetBrains Mono") }),
            ("OLED moss", "Near black", Default with { Background = "#090E09", Toolbar = "#121B12", Selection = "#233322", TextColor = "#F3FAEE", Accent = "#C9F0AB", Separator = "#576E4D", Typography = new WorkspaceTypography("Ubuntu", "Bitter", "Ubuntu Mono", "Ubuntu", "Ubuntu Mono") }),
            ("Fountain pen", "Study", Default with { Background = "#1C202A", Toolbar = "#272D39", Selection = "#374454", TextColor = "#F6F2E8", Accent = "#D0E6FF", Separator = "#6D7C91", Typography = new WorkspaceTypography("Calibri", "Constantia", "Calibri", "Constantia", "Courier Prime") }),
            ("Winter library", "Study", Default with { Background = "#252C31", Toolbar = "#303B42", Selection = "#42525B", TextColor = "#F6F5ED", Accent = "#C1E4F2", Separator = "#738891", Typography = new WorkspaceTypography("Aptos", "Cormorant", "Aptos", "Literata", "Inconsolata") }),
            ("OLED cobalt", "Near black", Default with { Background = "#080B15", Toolbar = "#11192B", Selection = "#202C47", TextColor = "#F2F5FF", Accent = "#AFC8FF", Separator = "#4D6087", Typography = new WorkspaceTypography("Roboto", "Bahnschrift", "Cascadia Mono", "Roboto", "Cascadia Code") }),
            ("OLED copper", "Near black", Default with { Background = "#100B09", Toolbar = "#1C1410", Selection = "#30221B", TextColor = "#FFF2E8", Accent = "#FFC69C", Separator = "#795944", Typography = new WorkspaceTypography("IBM Plex Sans", "Oswald", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Midnight quill", "Study", Default with { Background = "#20212C", Toolbar = "#2B2D3A", Selection = "#3B4052", TextColor = "#F6F1E9", Accent = "#C9D6FF", Separator = "#707890", Typography = new WorkspaceTypography("Corbel", "Vollkorn", "Source Sans 3", "Vollkorn", "Fira Code") }),
            ("Sepia manuscript", "Study", Default with { Background = "#2A211A", Toolbar = "#352B22", Selection = "#49392D", TextColor = "#FFF2D9", Accent = "#F4D3A0", Separator = "#886D53", Typography = new WorkspaceTypography("Gill Sans MT", "Crimson Text", "Aptos", "Crimson Text", "Courier Prime") }),
            ("OLED jade", "Near black", Default with { Background = "#07100D", Toolbar = "#101B16", Selection = "#20352C", TextColor = "#EFFFF6", Accent = "#9BE9CA", Separator = "#507B69", Typography = new WorkspaceTypography("Manrope", "Manrope", "JetBrains Mono", "Manrope", "JetBrains Mono") }),
            ("OLED amethyst", "Near black", Default with { Background = "#100B18", Toolbar = "#1B1327", Selection = "#30223F", TextColor = "#F8F0FF", Accent = "#E3C0FF", Separator = "#765A90", Typography = new WorkspaceTypography("Poppins", "Space Grotesk", "Fira Mono", "Poppins", "Fira Code") }),
            ("Scriptorium", "Study", Default with { Background = "#261D19", Toolbar = "#352A23", Selection = "#493A30", TextColor = "#FFF4DF", Accent = "#F4D4AB", Separator = "#89725D", Typography = new WorkspaceTypography("Aptos", "IM FELL English", "Aptos", "EB Garamond", "Courier Prime") }),
            ("Editorial slate", "Study", Default with { Background = "#1B2630", Toolbar = "#273746", Selection = "#3B4D5D", TextColor = "#F0F5FC", Accent = "#C3E0FF", Separator = "#6B8294", Typography = new WorkspaceTypography("Source Sans 3", "Newsreader", "Source Sans 3", "Newsreader", "Source Code Pro") }),
            ("OLED terminal", "Near black", Default with { Background = "#080D0B", Toolbar = "#131D17", Selection = "#25352C", TextColor = "#F0F9F2", Accent = "#B7F1C8", Separator = "#527360", Typography = new WorkspaceTypography("IBM Plex Sans", "Bahnschrift", "Consolas", "IBM Plex Sans", "Cascadia Code") }),
            ("OLED indigo ink", "Near black", Default with { Background = "#0B0B18", Toolbar = "#17172A", Selection = "#2A2A43", TextColor = "#F5F1FF", Accent = "#C5C5FF", Separator = "#66658B", Typography = new WorkspaceTypography("Inter", "Constantia", "JetBrains Mono", "Constantia", "JetBrains Mono") }),
            ("Quill and vellum", "Study", Default with { Background = "#241E18", Toolbar = "#342A22", Selection = "#493C30", TextColor = "#FFF4DF", Accent = "#F4D2A0", Separator = "#89725D", Typography = new WorkspaceTypography("Candara", "Alegreya SC", "Candara", "Alegreya", "Courier Prime") }),
            ("OLED heather", "Near black", Default with { Background = "#100D16", Toolbar = "#1D1726", Selection = "#32283F", TextColor = "#F8F0FF", Accent = "#DCC4FF", Separator = "#79658B", Typography = new WorkspaceTypography("Lato", "Josefin Sans", "Inconsolata", "Lato", "Inconsolata") }),
            ("Quiet graphite", "Study", Default with { Background = "#1D2225", Toolbar = "#293034", Selection = "#3B464C", TextColor = "#F5F3EE", Accent = "#D3E7E0", Separator = "#6B7E85", Typography = new WorkspaceTypography("Roboto", "Noto Serif", "Source Sans 3", "Noto Serif", "Source Code Pro") }),
            ("OLED mulberry", "Near black", Default with { Background = "#130B13", Toolbar = "#211523", Selection = "#38243A", TextColor = "#FFF1FA", Accent = "#F7C3E4", Separator = "#805D7C", Typography = new WorkspaceTypography("DM Sans", "Bodoni Moda", "Fira Mono", "Bodoni Moda", "Fira Code") }),
            ("Moonlit observatory", "Cool", Default with { Background = "#151E30", Toolbar = "#202C40", Selection = "#33455F", TextColor = "#F2F6FF", Accent = "#BED8FF", Separator = "#647E9D", Typography = new WorkspaceTypography("Exo 2", "Rajdhani", "Victor Mono", "Exo 2", "Victor Mono") }),
            ("Arctic laboratory", "Cool", Default with { Background = "#13252D", Toolbar = "#1C3540", Selection = "#2B4857", TextColor = "#EAFBFF", Accent = "#9DE3F4", Separator = "#588194", Typography = new WorkspaceTypography("Public Sans", "DIN Alternate", "Iosevka", "Public Sans", "Iosevka") }),
            ("Twilight fjord", "Cool", Default with { Background = "#1B2939", Toolbar = "#27394A", Selection = "#3A4C62", TextColor = "#EFF5FD", Accent = "#B4D9F5", Separator = "#68839D", Typography = new WorkspaceTypography("Assistant", "Barlow Semi Condensed", "Fira Mono", "Assistant", "Fira Code") }),
            ("Herbarium", "Nature", Default with { Background = "#20281C", Toolbar = "#2C3928", Selection = "#3D4C34", TextColor = "#F3F5E7", Accent = "#D7E8B2", Separator = "#71865B", Typography = new WorkspaceTypography("Alegreya Sans", "Alegreya SC", "Aptos", "Alegreya", "Courier Prime") }),
            ("Silver birch", "Nature", Default with { Background = "#252D2A", Toolbar = "#343D37", Selection = "#45524A", TextColor = "#F3F7EF", Accent = "#D1E8D9", Separator = "#788B81", Typography = new WorkspaceTypography("Noto Sans", "Lora", "Noto Sans", "Lora", "Hack") }),
            ("Tidal marsh", "Nature", Default with { Background = "#162923", Toolbar = "#243A32", Selection = "#355044", TextColor = "#EBF7F0", Accent = "#B3EBD2", Separator = "#5D8B78", Typography = new WorkspaceTypography("Cabin", "Merriweather Sans", "Monaspace Neon", "Cabin", "Monaspace Neon") }),
            ("Copper atelier", "Warm", Default with { Background = "#302219", Toolbar = "#3C2C22", Selection = "#523D2D", TextColor = "#FFF3E4", Accent = "#FFD2A6", Separator = "#947054", Typography = new WorkspaceTypography("Work Sans", "Recoleta", "Work Sans", "Source Serif 4", "Courier Prime") }),
            ("Saffron hearth", "Warm", Default with { Background = "#2C2515", Toolbar = "#3A301C", Selection = "#50422A", TextColor = "#FFF6DC", Accent = "#FFE098", Separator = "#927B4E", Typography = new WorkspaceTypography("Hind", "Marcellus", "Aptos", "Marcellus", "Fira Mono") }),
            ("Orchid archive", "Violet & rose", Default with { Background = "#261C34", Toolbar = "#342641", Selection = "#493759", TextColor = "#FCF2FF", Accent = "#E8C9FF", Separator = "#826B9D", Typography = new WorkspaceTypography("Overpass", "Cormorant Infant", "Overpass", "Cormorant Garamond", "JetBrains Mono") }),
            ("Dusty peony", "Violet & rose", Default with { Background = "#322229", Toolbar = "#412F3A", Selection = "#55404B", TextColor = "#FFF3F5", Accent = "#F6C8D3", Separator = "#977987", Typography = new WorkspaceTypography("Karla", "DM Serif Display", "Karla", "DM Serif Text", "Inconsolata") }),
            ("Humanist folio", "Study", Default with { Background = "#27251E", Toolbar = "#353127", Selection = "#484235", TextColor = "#FFF6E2", Accent = "#EBD8A7", Separator = "#83795E", Typography = new WorkspaceTypography("Optima", "Baskerville", "Optima", "Baskerville", "Courier Prime") }),
            ("Gothic marginalia", "Study", Default with { Background = "#24212A", Toolbar = "#312C38", Selection = "#453D4C", TextColor = "#FBF1E8", Accent = "#E9CCB1", Separator = "#807184", Typography = new WorkspaceTypography("Source Sans 3", "Uncial Antiqua", "Source Sans 3", "IM FELL English", "Courier Prime") }),
            ("Roman lecture", "Study", Default with { Background = "#2B2822", Toolbar = "#393429", Selection = "#4B4536", TextColor = "#FDF5E1", Accent = "#EAD3A2", Separator = "#82745B", Typography = new WorkspaceTypography("Gill Sans MT", "Cinzel", "Aptos", "Cardo", "Lucida Console") }),
            ("Modernist journal", "Study", Default with { Background = "#1E252B", Toolbar = "#2A333D", Selection = "#3B4856", TextColor = "#F0F4FA", Accent = "#BFE1EF", Separator = "#708496", Typography = new WorkspaceTypography("Avenir Next", "Futura", "IBM Plex Mono", "Avenir Next", "IBM Plex Mono") }),
            ("Typewriter archive", "Study", Default with { Background = "#272420", Toolbar = "#36302A", Selection = "#494035", TextColor = "#FFF4DF", Accent = "#F1D0A3", Separator = "#82725D", Typography = new WorkspaceTypography("Aptos", "Special Elite", "Courier Prime", "Courier Prime", "Courier Prime") }),
            ("OLED icefield", "Near black", Default with { Background = "#080D14", Toolbar = "#111C28", Selection = "#213449", TextColor = "#ECF8FF", Accent = "#A0DEFF", Separator = "#486F8C", Typography = new WorkspaceTypography("Atkinson Hyperlegible", "Saira", "Cascadia Mono", "Atkinson Hyperlegible", "Cascadia Code") }),
            ("OLED emerald", "Near black", Default with { Background = "#070F0B", Toolbar = "#102019", Selection = "#20392B", TextColor = "#EEFFF5", Accent = "#93F0B9", Separator = "#4C8066", Typography = new WorkspaceTypography("Figtree", "Urbanist", "Monaspace Argon", "Figtree", "Monaspace Argon") }),
            ("OLED persimmon", "Near black", Default with { Background = "#120B08", Toolbar = "#201510", Selection = "#39261D", TextColor = "#FFF3E9", Accent = "#FFC39B", Separator = "#855F4B", Typography = new WorkspaceTypography("Rubik", "Barlow Condensed", "Iosevka", "Rubik", "Iosevka") }),
            ("OLED lunar violet", "Near black", Default with { Background = "#0E0A17", Toolbar = "#1B1429", Selection = "#2F2443", TextColor = "#F6EFFF", Accent = "#DAC1FF", Separator = "#70608C", Typography = new WorkspaceTypography("Plus Jakarta Sans", "Syne", "Victor Mono", "Plus Jakarta Sans", "Victor Mono") }),
            ("OLED silver", "Near black", Default with { Background = "#090B0E", Toolbar = "#15191F", Selection = "#282F38", TextColor = "#F3F6FA", Accent = "#D2DEEC", Separator = "#5C6878", Typography = new WorkspaceTypography("Geist", "Geist", "Geist Mono", "Geist", "Geist Mono") }),
            ("Sandalwood folio", "Study", Default with { Background = "#261F19", Toolbar = "#342A22", Selection = "#493B30", TextColor = "#FFF4E5", Accent = "#F3D5AC", Separator = "#87705D", Typography = new WorkspaceTypography("Alegreya Sans", "Cormorant Garamond", "Aptos", "Source Serif 4", "Courier Prime") }),
            ("OLED arctic plum", "Near black", Default with { Background = "#0C0B16", Toolbar = "#181727", Selection = "#2B2940", TextColor = "#F3F3FF", Accent = "#C5CCFF", Separator = "#65658A", Typography = new WorkspaceTypography("Figtree", "Space Grotesk", "Iosevka", "Figtree", "Iosevka") }),
            ("Rainwashed study", "Study", Default with { Background = "#20292C", Toolbar = "#2D383B", Selection = "#405053", TextColor = "#F4F8F7", Accent = "#C5E7DE", Separator = "#708682", Typography = new WorkspaceTypography("Cabin", "Newsreader", "Source Sans 3", "Newsreader", "Fira Code") }),
            ("OLED dusk tide", "Near black", Default with { Background = "#090F19", Toolbar = "#141F2E", Selection = "#26374D", TextColor = "#F0F6FF", Accent = "#B9D9FF", Separator = "#5D7798", Typography = new WorkspaceTypography("Figtree", "Saira", "Victor Mono", "Figtree", "Victor Mono") }),
            ("Rain on copper", "Study", Default with { Background = "#28231E", Toolbar = "#382E26", Selection = "#4C3F33", TextColor = "#FFF4E8", Accent = "#F1D2AA", Separator = "#88725D", Typography = new WorkspaceTypography("Aptos", "Marcellus", "Source Sans 3", "Source Serif 4", "Courier Prime") }),
            ("OLED forest dusk", "Near black", Default with { Background = "#090F0D", Toolbar = "#15221C", Selection = "#293B32", TextColor = "#F0FCF5", Accent = "#B9E8CE", Separator = "#5F806E", Typography = new WorkspaceTypography("Figtree", "Manrope", "JetBrains Mono", "Figtree", "JetBrains Mono") }),
            ("Linen observatory", "Study", Default with { Background = "#202625", Toolbar = "#2D3633", Selection = "#414E48", TextColor = "#F4F4E8", Accent = "#D5E6C8", Separator = "#788B7F", Typography = new WorkspaceTypography("Atkinson Hyperlegible", "Newsreader", "Aptos", "Literata", "Courier Prime") }),
            ("OLED violet glass", "Near black", Default with { Background = "#0C0A14", Toolbar = "#191526", Selection = "#30283E", TextColor = "#F6F0FF", Accent = "#D8C3FF", Separator = "#76618B", Typography = new WorkspaceTypography("DM Sans", "Syne", "Iosevka", "DM Sans", "Iosevka") }),
            // Researcher season palette source: background, panel, card, foreground, accent and emphasis.
            ("Researcher S01", "Researcher", Default with { Background = "#102933", Toolbar = "#0A1E27", Selection = "#183B44", TextColor = "#F5F1DF", Accent = "#79D6CD", Separator = "#28555E", Typography = new WorkspaceTypography("Segoe UI", "Aptos Display", "Consolas", "Aptos", "Consolas") }),
            ("Researcher S02", "Researcher", Default with { Background = "#212D27", Toolbar = "#16211B", Selection = "#303D30", TextColor = "#FAF3DE", Accent = "#D4DD97", Separator = "#43533B", Typography = new WorkspaceTypography("Source Sans 3", "Alegreya Sans", "Source Code Pro", "Source Sans 3", "Source Code Pro") }),
            ("Researcher S03", "Researcher", Default with { Background = "#182439", Toolbar = "#101A2A", Selection = "#24374F", TextColor = "#F4F6FF", Accent = "#8CD7FF", Separator = "#344A63", Typography = new WorkspaceTypography("IBM Plex Sans", "IBM Plex Sans Condensed", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Researcher S04", "Researcher", Default with { Background = "#26243C", Toolbar = "#19192B", Selection = "#38324C", TextColor = "#F9F1FF", Accent = "#CFB5FF", Separator = "#4B3E64", Typography = new WorkspaceTypography("Inter", "Manrope", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Researcher S05", "Researcher", Default with { Background = "#34251C", Toolbar = "#211A15", Selection = "#493729", TextColor = "#FFF3DB", Accent = "#F4C785", Separator = "#624A35", Typography = new WorkspaceTypography("Gill Sans MT", "Cambria", "Cascadia Mono", "Cambria", "Cascadia Code") }),
            ("Researcher S06", "Researcher", Default with { Background = "#192E30", Toolbar = "#102124", Selection = "#294344", TextColor = "#F3F8EF", Accent = "#99E7C1", Separator = "#34584E", Typography = new WorkspaceTypography("Lato", "Raleway", "Fira Mono", "Lato", "Fira Code") }),
            ("Researcher S07", "Researcher", Default with { Background = "#252A31", Toolbar = "#171B20", Selection = "#363B43", TextColor = "#FFF5E3", Accent = "#F2CB85", Separator = "#4B5053", Typography = new WorkspaceTypography("Aptos", "Franklin Gothic Medium", "Consolas", "Aptos", "Consolas") }),
            ("Researcher S08", "Researcher", Default with { Background = "#2F2736", Toolbar = "#201B26", Selection = "#46364B", TextColor = "#FFF2F7", Accent = "#F1B2D2", Separator = "#5B4157", Typography = new WorkspaceTypography("Candara", "Fraunces", "Source Code Pro", "Literata", "Source Code Pro") }),
            ("Harbor parchment", "Cool", Default with { Background = "#1D2C35", Toolbar = "#2C414C", Selection = "#405664", TextColor = "#F2F5EC", Accent = "#FFD4A6", Separator = "#70848D", Typography = new WorkspaceTypography("Aptos", "Libre Baskerville", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Heather coal", "Violet & rose", Default with { Background = "#211E2C", Toolbar = "#302A3D", Selection = "#443A54", TextColor = "#F7F1FF", Accent = "#DDBFF5", Separator = "#827391", Typography = new WorkspaceTypography("Segoe UI", "Alegreya Sans", "JetBrains Mono", "Alegreya", "JetBrains Mono") }),
            ("Glacier vellum", "Cool", Default with { Background = "#172630", Toolbar = "#213947", Selection = "#344C5C", TextColor = "#EFF9FF", Accent = "#AEDCEC", Separator = "#64818D", Typography = new WorkspaceTypography("Aptos", "Optima", "Victor Mono", "Optima", "Victor Mono") }),
            ("Mulberry brass", "Violet & rose", Default with { Background = "#261A27", Toolbar = "#39283B", Selection = "#4A364A", TextColor = "#FFF3FA", Accent = "#FFD59D", Separator = "#8A6D82", Typography = new WorkspaceTypography("Tahoma", "Cormorant", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Blue hour ink", "Cool", Default with { Background = "#111C29", Toolbar = "#1C2B3C", Selection = "#31465D", TextColor = "#EDF5FF", Accent = "#A9D9FF", Separator = "#5D7892", Typography = new WorkspaceTypography("Atkinson Hyperlegible", "Exo 2", "Cascadia Mono", "Atkinson Hyperlegible", "Cascadia Code") }),
            ("Copper grove", "Nature", Default with { Background = "#20271F", Toolbar = "#303B2A", Selection = "#45513A", TextColor = "#F4F6E7", Accent = "#F1C58A", Separator = "#77856A", Typography = new WorkspaceTypography("Alegreya Sans", "Alegreya", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Researcher S09", "Researcher", Default with { Background = "#202B3B", Toolbar = "#121D2B", Selection = "#313D50", TextColor = "#FAF3EC", Accent = "#FFB19F", Separator = "#50444C", Typography = new WorkspaceTypography("Roboto", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") }),
            ("Researcher S10", "Researcher", Default with { Background = "#132A24", Toolbar = "#0B1B18", Selection = "#234139", TextColor = "#EFF8E5", Accent = "#A5E3A0", Separator = "#32584A", Typography = new WorkspaceTypography("Ubuntu", "Ubuntu", "Ubuntu Mono", "Ubuntu", "Ubuntu Mono") }),
            ("Researcher S11", "Researcher", Default with { Background = "#302638", Toolbar = "#201B29", Selection = "#42334E", TextColor = "#FCF3FF", Accent = "#E4C0FF", Separator = "#563F60", Typography = new WorkspaceTypography("DM Sans", "Sora", "Cascadia Mono", "DM Sans", "Cascadia Code") }),
            ("Researcher S12", "Researcher", Default with { Background = "#302720", Toolbar = "#1E1A16", Selection = "#45372B", TextColor = "#FFF4D9", Accent = "#F2CC86", Separator = "#5F4C37", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Courier Prime", "Charter", "Courier Prime") }),
            ("Researcher S13", "Researcher", Default with { Background = "#142D36", Toolbar = "#0C2029", Selection = "#25434E", TextColor = "#F4FAF7", Accent = "#90E4E6", Separator = "#365766", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") }),
            ("Researcher S14", "Researcher", Default with { Background = "#24293D", Toolbar = "#151B2B", Selection = "#363D51", TextColor = "#FFF4E7", Accent = "#F2BD8B", Separator = "#4D4D63", Typography = new WorkspaceTypography("Aptos", "Bitter", "JetBrains Mono", "Bitter", "JetBrains Mono") }),
            ("Researcher S15", "Researcher", Default with { Background = "#132B3E", Toolbar = "#0D1D2C", Selection = "#23445A", TextColor = "#F2F8FF", Accent = "#91DEFF", Separator = "#34556B", Typography = new WorkspaceTypography("Bahnschrift", "Exo 2", "Cascadia Mono", "Segoe UI", "Cascadia Code") }),
            ("Researcher S16", "Researcher", Default with { Background = "#302C26", Toolbar = "#201F1A", Selection = "#464037", TextColor = "#FAF5E5", Accent = "#F0D995", Separator = "#58503E", Typography = new WorkspaceTypography("Calibri", "Libre Baskerville", "Inconsolata", "Libre Baskerville", "Inconsolata") }),
            ("Researcher S17", "Researcher", Default with { Background = "#2D2930", Toolbar = "#1D1A21", Selection = "#443940", TextColor = "#FFF5EC", Accent = "#FFC39E", Separator = "#59464A", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Fira Mono", "Garamond", "Fira Code") }),
            ("Researcher S18", "Researcher", Default with { Background = "#25302A", Toolbar = "#151F1A", Selection = "#37463B", TextColor = "#F6F8ED", Accent = "#B9E6AA", Separator = "#45583E", Typography = new WorkspaceTypography("Trebuchet MS", "Merriweather", "Source Code Pro", "Merriweather", "Source Code Pro") }),
            ("Researcher S19", "Researcher", Default with { Background = "#243140", Toolbar = "#15212C", Selection = "#384A5C", TextColor = "#F9F5EA", Accent = "#E8CB91", Separator = "#46576A", Typography = new WorkspaceTypography("Inter", "Montserrat", "IBM Plex Mono", "Inter", "IBM Plex Mono") }),
            ("Researcher Mega Project", "Researcher", Default with { Background = "#302829", Toolbar = "#211A1C", Selection = "#45383B", TextColor = "#FFF5E2", Accent = "#F7D299", Separator = "#59453B", Typography = new WorkspaceTypography("IBM Plex Sans", "Space Grotesk", "Cascadia Mono", "IBM Plex Sans", "Cascadia Code") }),
            ("Researcher Appendices", "Researcher", Default with { Background = "#292A34", Toolbar = "#1C1C24", Selection = "#3B3D4B", TextColor = "#F8F4EA", Accent = "#C7D4F7", Separator = "#4C5063", Typography = new WorkspaceTypography("Arial", "Noto Serif", "Consolas", "Noto Serif", "Consolas") }),
            ("Porcelain", "Light neutral", Default with { Background = "#FAFAF9", Toolbar = "#F0F0EF", Selection = "#DADDDD", TextColor = "#202426", Accent = "#244C68", Separator = "#7A8288", Typography = new WorkspaceTypography("Segoe UI", "Segoe UI Semibold", "Consolas", "Segoe UI", "Consolas") }),
            ("Silver studio", "Light neutral", Default with { Background = "#F1F4F6", Toolbar = "#E5EAEE", Selection = "#CED9E1", TextColor = "#1F2A33", Accent = "#234D70", Separator = "#748796", Typography = new WorkspaceTypography("Aptos", "Bahnschrift", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Linen graphite", "Light neutral", Default with { Background = "#F8F5EE", Toolbar = "#EEEAE1", Selection = "#DFD9CD", TextColor = "#302E2A", Accent = "#55452B", Separator = "#8B8071", Typography = new WorkspaceTypography("Calibri", "Constantia", "Courier Prime", "Charter", "Courier Prime") }),
            ("Alabaster", "Light neutral", Default with { Background = "#FFFDF7", Toolbar = "#F4F0E5", Selection = "#E7DECB", TextColor = "#292820", Accent = "#64501E", Separator = "#8B8168", Typography = new WorkspaceTypography("Optima", "Baskerville", "IBM Plex Mono", "Baskerville", "IBM Plex Mono") }),
            ("Frosted glass", "Light neutral", Default with { Background = "#F5F9FA", Toolbar = "#E8F0F2", Selection = "#D3E1E4", TextColor = "#233238", Accent = "#205265", Separator = "#748D96", Typography = new WorkspaceTypography("Inter", "Manrope", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Newsprint", "Light neutral", Default with { Background = "#F4F2EC", Toolbar = "#EAE7DE", Selection = "#D8D4C9", TextColor = "#282721", Accent = "#574A36", Separator = "#827D70", Typography = new WorkspaceTypography("Arial", "Franklin Gothic Medium", "Lucida Console", "Georgia", "Consolas") }),
            ("Quartz", "Light neutral", Default with { Background = "#F4F2F7", Toolbar = "#EBE6EF", Selection = "#DAD2E4", TextColor = "#30283A", Accent = "#51376A", Separator = "#867A93", Typography = new WorkspaceTypography("Tahoma", "Aptos Display", "Cascadia Mono", "Cambria", "Cascadia Code") }),
            ("Chalkboard daylight", "Light neutral", Default with { Background = "#F9FAF4", Toolbar = "#EDF0E5", Selection = "#DCE2D1", TextColor = "#262E23", Accent = "#3C562E", Separator = "#7D8973", Typography = new WorkspaceTypography("Verdana", "Atkinson Hyperlegible", "Source Code Pro", "Atkinson Hyperlegible", "Source Code Pro") }),
            ("Cotton canvas", "Light neutral", Default with { Background = "#FCFBF8", Toolbar = "#F2EFE9", Selection = "#E3DDD3", TextColor = "#292A28", Accent = "#51452F", Separator = "#827C72", Typography = new WorkspaceTypography("Aptos", "Figtree", "Monaspace Argon", "Figtree", "Monaspace Argon") }),
            ("Titanium daylight", "Light neutral", Default with { Background = "#F3F5F7", Toolbar = "#E3E7EC", Selection = "#CCD3DB", TextColor = "#222C39", Accent = "#344C65", Separator = "#75808E", Typography = new WorkspaceTypography("Bahnschrift", "DIN Alternate", "Cascadia Mono", "Segoe UI", "Cascadia Code") }),
            ("Pumice", "Light neutral", Default with { Background = "#F4F2EF", Toolbar = "#E7E3DE", Selection = "#D8D1C9", TextColor = "#302C29", Accent = "#594633", Separator = "#83786E", Typography = new WorkspaceTypography("Cabin", "Lora", "Commit Mono", "Lora", "Commit Mono") }),
            ("Milk glass", "Light neutral", Default with { Background = "#FFFDFC", Toolbar = "#F5F0F1", Selection = "#E5D9DF", TextColor = "#332B32", Accent = "#65334E", Separator = "#8D7A85", Typography = new WorkspaceTypography("Sarabun", "Bricolage Grotesque", "Fira Mono", "Sarabun", "Fira Code") }),
            ("Fogbound", "Light neutral", Default with { Background = "#EEF2F1", Toolbar = "#E0E7E5", Selection = "#CBD8D5", TextColor = "#243330", Accent = "#2C5149", Separator = "#72877F", Typography = new WorkspaceTypography("Public Sans", "Urbanist", "Geist Mono", "Public Sans", "Geist Mono") }),
            ("Pencil sketch", "Light neutral", Default with { Background = "#F8F8F6", Toolbar = "#EBEBE8", Selection = "#D6D6D1", TextColor = "#242623", Accent = "#3D4943", Separator = "#787C76", Typography = new WorkspaceTypography("Arial", "Archivo", "Consolas", "Arial", "Consolas") }),
            ("Moonstone daylight", "Light neutral", Default with { Background = "#F4F4FB", Toolbar = "#E7E8F1", Selection = "#D5D7E4", TextColor = "#292D40", Accent = "#414977", Separator = "#7E839D", Typography = new WorkspaceTypography("IBM Plex Sans", "Space Grotesk", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Oat silk", "Light neutral", Default with { Background = "#FAF7F1", Toolbar = "#EDE8DC", Selection = "#DED5C1", TextColor = "#332D25", Accent = "#5E4926", Separator = "#8A7E66", Typography = new WorkspaceTypography("Jost", "Marcellus", "Iosevka", "Marcellus", "Iosevka") }),
            ("Rice paper", "Light neutral", Default with { Background = "#FCFAF2", Toolbar = "#F2EDE0", Selection = "#E1D8C4", TextColor = "#2E2D25", Accent = "#4D4428", Separator = "#887F69", Typography = new WorkspaceTypography("Aptos", "Marcellus", "Commit Mono", "Lora", "Commit Mono") }),
            ("Porcelain desk", "Light neutral", Default with { Background = "#FCFAF8", Toolbar = "#EFEAE4", Selection = "#E1D8CE", TextColor = "#2B2B29", Accent = "#514333", Separator = "#827970", Typography = new WorkspaceTypography("Aptos", "Figtree", "Cascadia Mono", "Lora", "Cascadia Code") }),
            ("Chalk and linen", "Light neutral", Default with { Background = "#FBF9F4", Toolbar = "#F0EBE2", Selection = "#E3DACE", TextColor = "#2D2C29", Accent = "#50432F", Separator = "#82786A", Typography = new WorkspaceTypography("Aptos", "Lora", "Cascadia Mono", "Lora", "Cascadia Code") }),
            ("Cerulean coast", "Light cool", Default with { Background = "#F0F8FF", Toolbar = "#E1EEF8", Selection = "#C5DDF0", TextColor = "#20354A", Accent = "#174C80", Separator = "#6888A1", Typography = new WorkspaceTypography("Lato", "Montserrat", "Roboto Mono", "Lato", "Roboto Mono") }),
            ("Arctic morning", "Light cool", Default with { Background = "#F4FCFF", Toolbar = "#E2F4F8", Selection = "#C7E8ED", TextColor = "#18383F", Accent = "#145566", Separator = "#6B9098", Typography = new WorkspaceTypography("Calibri", "Exo 2", "Ubuntu Mono", "Calibri", "Ubuntu Mono") }),
            ("Rainwashed slate", "Light cool", Default with { Background = "#EDF3F8", Toolbar = "#DFE8F1", Selection = "#C5D3E1", TextColor = "#25354A", Accent = "#304F78", Separator = "#708399", Typography = new WorkspaceTypography("Roboto", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") }),
            ("Bluebell paper", "Light cool", Default with { Background = "#F4F5FF", Toolbar = "#E8EAFB", Selection = "#D5DAF3", TextColor = "#2B3054", Accent = "#3C4689", Separator = "#7D85AA", Typography = new WorkspaceTypography("DM Sans", "Sora", "Fira Mono", "DM Sans", "Fira Code") }),
            ("Tidal pool", "Light cool", Default with { Background = "#EFFAF9", Toolbar = "#DDF1EF", Selection = "#BFE3DF", TextColor = "#1C3C3B", Accent = "#155D57", Separator = "#648F88", Typography = new WorkspaceTypography("Candara", "Raleway", "Space Mono", "Candara", "Space Mono") }),
            ("Aquamarine atlas", "Light cool", Default with { Background = "#F0FBF7", Toolbar = "#DFF3EB", Selection = "#C9E5DB", TextColor = "#203C35", Accent = "#205A48", Separator = "#6C9082", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") }),
            ("Cornflower cloud", "Light cool", Default with { Background = "#F5F8FF", Toolbar = "#E7EFFD", Selection = "#CBDCF5", TextColor = "#243550", Accent = "#294B84", Separator = "#748AAE", Typography = new WorkspaceTypography("Noto Sans", "Nunito Sans", "Cascadia Mono", "Noto Sans", "Cascadia Code") }),
            ("Icelandic mist", "Light cool", Default with { Background = "#F1F6F8", Toolbar = "#E2ECF1", Selection = "#CDDFE6", TextColor = "#263840", Accent = "#31566A", Separator = "#79939D", Typography = new WorkspaceTypography("Aptos", "Bitter", "Victor Mono", "Bitter", "Victor Mono") }),
            ("Glacial sapphire", "Light cool", Default with { Background = "#F0F5FF", Toolbar = "#DDE9F9", Selection = "#C1D4F0", TextColor = "#182C49", Accent = "#254B86", Separator = "#6881A5", Typography = new WorkspaceTypography("Manrope", "Barlow Condensed", "Monaspace Neon", "Manrope", "Monaspace Neon") }),
            ("Pacific foam", "Light cool", Default with { Background = "#F1FCFC", Toolbar = "#DDF1F4", Selection = "#B9E0E6", TextColor = "#17363C", Accent = "#13535E", Separator = "#698F98", Typography = new WorkspaceTypography("Karla", "Sora", "Fira Code", "Karla", "Fira Code") }),
            ("Hydrangea sky", "Light cool", Default with { Background = "#F3F7FD", Toolbar = "#E4ECFA", Selection = "#D0D8F0", TextColor = "#28314C", Accent = "#414A85", Separator = "#7A85A6", Typography = new WorkspaceTypography("Plus Jakarta Sans", "Outfit", "JetBrains Mono", "Plus Jakarta Sans", "JetBrains Mono") }),
            ("Steel blue print", "Light cool", Default with { Background = "#ECF2F6", Toolbar = "#DDE6EF", Selection = "#BFCFDB", TextColor = "#233544", Accent = "#294B66", Separator = "#6A8395", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Polar lagoon", "Light cool", Default with { Background = "#EFF9FA", Toolbar = "#D9ECEE", Selection = "#BBDCE1", TextColor = "#1C353D", Accent = "#164E61", Separator = "#6E8D97", Typography = new WorkspaceTypography("Rubik", "Exo 2", "Victor Mono", "Rubik", "Victor Mono") }),
            ("Iris morning", "Light cool", Default with { Background = "#F2F2FF", Toolbar = "#E5E5FA", Selection = "#CED0EE", TextColor = "#2A2D4D", Accent = "#433C84", Separator = "#7E7BA4", Typography = new WorkspaceTypography("Lexend", "Space Grotesk", "Recursive Mono", "Lexend", "Recursive Mono") }),
            ("Sea salt", "Light cool", Default with { Background = "#F6F9FC", Toolbar = "#E5EEF2", Selection = "#D2E1E7", TextColor = "#293B45", Accent = "#30546A", Separator = "#748C9B", Typography = new WorkspaceTypography("Noto Sans", "Saira", "Ubuntu Mono", "Noto Sans", "Ubuntu Mono") }),
            ("Electric denim", "Light cool", Default with { Background = "#F2F6FF", Toolbar = "#E0EAFF", Selection = "#C5D6F5", TextColor = "#20304B", Accent = "#1D4092", Separator = "#6E85B3", Typography = new WorkspaceTypography("Montserrat", "Rajdhani", "Source Code Pro", "Montserrat", "Source Code Pro") }),
            ("Harbor daylight", "Light cool", Default with { Background = "#F3F9FC", Toolbar = "#E3EDF4", Selection = "#C8DCE8", TextColor = "#223744", Accent = "#204C66", Separator = "#778F9B", Typography = new WorkspaceTypography("Inter", "Saira", "Geist Mono", "Inter", "Geist Mono") }),
            ("Winter estuary", "Light cool", Default with { Background = "#F1F9FD", Toolbar = "#E0ECF5", Selection = "#C8DDEB", TextColor = "#253342", Accent = "#274E70", Separator = "#71889A", Typography = new WorkspaceTypography("Inter", "Manrope", "Geist Mono", "Inter", "Geist Mono") }),
            ("Glacial stationery", "Light cool", Default with { Background = "#F2F8FC", Toolbar = "#E1ECF4", Selection = "#CBDDEB", TextColor = "#243543", Accent = "#254D6A", Separator = "#748A99", Typography = new WorkspaceTypography("Inter", "Source Sans 3", "Geist Mono", "Inter", "Geist Mono") }),
            ("Sage conservatory", "Light nature", Default with { Background = "#F3F7EB", Toolbar = "#E5EDDA", Selection = "#D1E0C3", TextColor = "#273624", Accent = "#365B2A", Separator = "#788C68", Typography = new WorkspaceTypography("Trebuchet MS", "Merriweather", "IBM Plex Mono", "Merriweather", "IBM Plex Mono") }),
            ("Fern folio", "Light nature", Default with { Background = "#F1FAF1", Toolbar = "#E0F0DF", Selection = "#C7E3CA", TextColor = "#203A28", Accent = "#285E35", Separator = "#6B9270", Typography = new WorkspaceTypography("Alegreya Sans", "Alegreya", "Fira Mono", "Alegreya", "Fira Code") }),
            ("Olive grove", "Light nature", Default with { Background = "#F7F7E8", Toolbar = "#EBEBCF", Selection = "#DDDFB5", TextColor = "#303821", Accent = "#4C571D", Separator = "#858C57", Typography = new WorkspaceTypography("Gill Sans MT", "Cardo", "Consolas", "Book Antiqua", "Consolas") }),
            ("Pear orchard", "Light nature", Default with { Background = "#F8FBEA", Toolbar = "#EDF4D5", Selection = "#DCE8B7", TextColor = "#2E3A1F", Accent = "#496019", Separator = "#8B9861", Typography = new WorkspaceTypography("Nunito Sans", "Quicksand", "JetBrains Mono", "Nunito Sans", "JetBrains Mono") }),
            ("Eucalyptus", "Light nature", Default with { Background = "#EFF7F3", Toolbar = "#DFEDE5", Selection = "#C5DDD2", TextColor = "#253831", Accent = "#345D4E", Separator = "#759488", Typography = new WorkspaceTypography("Corbel", "Aptos Display", "Cascadia Mono", "Corbel", "Cascadia Code") }),
            ("Meadow dew", "Light nature", Default with { Background = "#F6FBF2", Toolbar = "#E8F3DF", Selection = "#D4E7C6", TextColor = "#2A3823", Accent = "#3B5D2D", Separator = "#80936F", Typography = new WorkspaceTypography("Open Sans", "Fraunces", "Source Code Pro", "Literata", "Source Code Pro") }),
            ("Bamboo leaf", "Light nature", Default with { Background = "#FAF8E8", Toolbar = "#EFEED6", Selection = "#DFE3BA", TextColor = "#30391F", Accent = "#4A5924", Separator = "#858C64", Typography = new WorkspaceTypography("Tahoma", "Palatino Linotype", "Ubuntu Mono", "Palatino Linotype", "Ubuntu Mono") }),
            ("Jade porcelain", "Light nature", Default with { Background = "#F0FAF5", Toolbar = "#DFF0E7", Selection = "#C3E0D3", TextColor = "#1E3B31", Accent = "#155C46", Separator = "#6D9584", Typography = new WorkspaceTypography("IBM Plex Sans", "IBM Plex Sans", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Mint courtyard", "Light nature", Default with { Background = "#F0FCF5", Toolbar = "#DDF4E7", Selection = "#BFE6D1", TextColor = "#1F382D", Accent = "#215238", Separator = "#6E917D", Typography = new WorkspaceTypography("Nunito", "Fraunces", "Fira Mono", "Nunito", "Fira Code") }),
            ("Moss stone", "Light nature", Default with { Background = "#F0F3E8", Toolbar = "#E0E6D4", Selection = "#CCD6BD", TextColor = "#283225", Accent = "#3E542C", Separator = "#758366", Typography = new WorkspaceTypography("Alegreya Sans", "Bree Serif", "Monaspace Radon", "Alegreya", "Monaspace Radon") }),
            ("Pistachio linen", "Light nature", Default with { Background = "#FBFBE9", Toolbar = "#EFF2CF", Selection = "#DBE3AF", TextColor = "#30351E", Accent = "#4A541D", Separator = "#818B51", Typography = new WorkspaceTypography("Comfortaa", "Quicksand", "Iosevka", "Comfortaa", "Iosevka") }),
            ("Clover paper", "Light nature", Default with { Background = "#F4FAF1", Toolbar = "#E3EFDD", Selection = "#C8DFC0", TextColor = "#243725", Accent = "#28542B", Separator = "#72926B", Typography = new WorkspaceTypography("Asap", "Bitter", "Cascadia Mono", "Asap", "Cascadia Code") }),
            ("Tea garden", "Light nature", Default with { Background = "#F8F4E5", Toolbar = "#E9EBD6", Selection = "#D5DFC0", TextColor = "#323A28", Accent = "#41552D", Separator = "#7C896B", Typography = new WorkspaceTypography("Lora", "Cormorant", "Courier Prime", "Lora", "Courier Prime") }),
            ("Cypress daylight", "Light nature", Default with { Background = "#ECF6F1", Toolbar = "#DAE9E1", Selection = "#BDD7CB", TextColor = "#20352C", Accent = "#245243", Separator = "#6E8D7F", Typography = new WorkspaceTypography("Inter", "Spectral", "IBM Plex Mono", "Spectral", "IBM Plex Mono") }),
            ("Citrus leaf", "Light nature", Default with { Background = "#FCFAE8", Toolbar = "#F1EEC9", Selection = "#E0E2A9", TextColor = "#30381C", Accent = "#4E5619", Separator = "#868C51", Typography = new WorkspaceTypography("Work Sans", "Kanit", "Space Mono", "Work Sans", "Space Mono") }),
            ("Birch morning", "Light nature", Default with { Background = "#F3F7F0", Toolbar = "#E5ECE2", Selection = "#D0DDD0", TextColor = "#2A352E", Accent = "#395647", Separator = "#7D9185", Typography = new WorkspaceTypography("Figtree", "Literata", "JetBrains Mono", "Literata", "JetBrains Mono") }),
            ("Watercress", "Light nature", Default with { Background = "#F2F8EF", Toolbar = "#E2EDDB", Selection = "#CCDFC5", TextColor = "#26372B", Accent = "#285333", Separator = "#728D72", Typography = new WorkspaceTypography("Karla", "Bree Serif", "Fira Code", "Karla", "Fira Code") }),
            ("Orchard vellum", "Light nature", Default with { Background = "#F8FAEF", Toolbar = "#E9EED7", Selection = "#D5E0BF", TextColor = "#303824", Accent = "#3A522C", Separator = "#7A8769", Typography = new WorkspaceTypography("Karla", "Fraunces", "IBM Plex Mono", "Literata", "IBM Plex Mono") }),
            ("Willow paper", "Light nature", Default with { Background = "#F6F9EF", Toolbar = "#E6EDDA", Selection = "#D4DFC5", TextColor = "#303925", Accent = "#39532E", Separator = "#78866A", Typography = new WorkspaceTypography("Karla", "Bree Serif", "IBM Plex Mono", "Literata", "IBM Plex Mono") }),
            ("Honey parchment", "Light warm", Default with { Background = "#FFF9E9", Toolbar = "#F8EDCB", Selection = "#EEDDB0", TextColor = "#3C301A", Accent = "#744A13", Separator = "#9D865A", Typography = new WorkspaceTypography("Georgia", "Libre Baskerville", "Courier New", "Georgia", "Courier Prime") }),
            ("Apricot cream", "Light warm", Default with { Background = "#FFF5EC", Toolbar = "#FBE6D6", Selection = "#F1D1BA", TextColor = "#402B22", Accent = "#7C3D23", Separator = "#A4816F", Typography = new WorkspaceTypography("Aptos", "Fraunces", "Fira Mono", "Literata", "Fira Code") }),
            ("Terracotta plaster", "Light warm", Default with { Background = "#FAF0EA", Toolbar = "#F2E0D7", Selection = "#E6CABB", TextColor = "#412D27", Accent = "#78402E", Separator = "#9D7A6C", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Consolas", "Charter", "Consolas") }),
            ("Vanilla custard", "Light warm", Default with { Background = "#FFFBE7", Toolbar = "#F7F0C8", Selection = "#EDE3A5", TextColor = "#3B341A", Accent = "#6C5315", Separator = "#988C52", Typography = new WorkspaceTypography("Candara", "Constantia", "Cascadia Mono", "Constantia", "Cascadia Code") }),
            ("Caramel paper", "Light warm", Default with { Background = "#FCF3E5", Toolbar = "#F0E1C9", Selection = "#E2CCAA", TextColor = "#3C3022", Accent = "#74451C", Separator = "#957D5D", Typography = new WorkspaceTypography("Calibri", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Peach sorbet", "Light warm", Default with { Background = "#FFF3EF", Toolbar = "#FCE3D9", Selection = "#F4CBBE", TextColor = "#412C2B", Accent = "#8A3C34", Separator = "#A47B75", Typography = new WorkspaceTypography("Nunito Sans", "Outfit", "Victor Mono", "Nunito Sans", "Victor Mono") }),
            ("Sandstone", "Light warm", Default with { Background = "#F8F3E7", Toolbar = "#EDE5D4", Selection = "#DED1B9", TextColor = "#3A342B", Accent = "#654E2D", Separator = "#8F806A", Typography = new WorkspaceTypography("Optima", "Cinzel", "IBM Plex Mono", "Noto Serif", "IBM Plex Mono") }),
            ("Marigold morning", "Light warm", Default with { Background = "#FFF9E0", Toolbar = "#FBEDB8", Selection = "#F4DB8E", TextColor = "#3A311B", Accent = "#74500B", Separator = "#A38A43", Typography = new WorkspaceTypography("Verdana", "Oswald", "Fira Mono", "Bitter", "Fira Code") }),
            ("Cinnamon milk", "Light warm", Default with { Background = "#FDF3EB", Toolbar = "#F2E2D5", Selection = "#E4CCB7", TextColor = "#3A2921", Accent = "#713D20", Separator = "#9A7E6B", Typography = new WorkspaceTypography("Cabin", "Lora", "Courier Prime", "Lora", "Courier Prime") }),
            ("Lemon chiffon", "Light warm", Default with { Background = "#FFFDEB", Toolbar = "#F8F0C2", Selection = "#EDE29E", TextColor = "#332D17", Accent = "#675014", Separator = "#94874B", Typography = new WorkspaceTypography("Josefin Sans", "Marcellus", "Fira Mono", "Marcellus", "Fira Code") }),
            ("Copper enamel", "Light warm", Default with { Background = "#FFF4E9", Toolbar = "#F7E1CA", Selection = "#EAC4A8", TextColor = "#3A2921", Accent = "#73371E", Separator = "#A07A63", Typography = new WorkspaceTypography("Sarabun", "Bitter", "Monaspace Xenon", "Sarabun", "Monaspace Xenon") }),
            ("Toasted almond", "Light warm", Default with { Background = "#F7EFE1", Toolbar = "#EDE0CA", Selection = "#DCC9AD", TextColor = "#352B22", Accent = "#60401F", Separator = "#917F62", Typography = new WorkspaceTypography("Karla", "Crimson Pro", "Courier New", "Crimson Pro", "Courier New") }),
            ("Papaya frost", "Light warm", Default with { Background = "#FFF4E3", Toolbar = "#FBE4C1", Selection = "#F3CCA0", TextColor = "#3E2B20", Accent = "#713D16", Separator = "#A17B51", Typography = new WorkspaceTypography("Outfit", "Fraunces", "Victor Mono", "Outfit", "Victor Mono") }),
            ("Coral clay", "Light warm", Default with { Background = "#FFF4F0", Toolbar = "#F7DFD7", Selection = "#EBC2B8", TextColor = "#3F2A29", Accent = "#782E29", Separator = "#9D7771", Typography = new WorkspaceTypography("Manrope", "Bricolage Grotesque", "Geist Mono", "Manrope", "Geist Mono") }),
            ("Golden vellum", "Light warm", Default with { Background = "#FFF9E8", Toolbar = "#F4E8C8", Selection = "#E4D1A1", TextColor = "#362D1A", Accent = "#624416", Separator = "#948152", Typography = new WorkspaceTypography("Palatino Linotype", "Cinzel", "Courier Prime", "Palatino Linotype", "Courier Prime") }),
            ("Pumpkin latte", "Light warm", Default with { Background = "#FAF1E8", Toolbar = "#F1DDC9", Selection = "#E5C4A4", TextColor = "#36291F", Accent = "#753B18", Separator = "#9C7859", Typography = new WorkspaceTypography("DM Sans", "Archivo", "JetBrains Mono", "DM Sans", "JetBrains Mono") }),
            ("Amber ceramics", "Light warm", Default with { Background = "#FFF8ED", Toolbar = "#F4E5CC", Selection = "#E6D0A9", TextColor = "#392F22", Accent = "#634617", Separator = "#927D59", Typography = new WorkspaceTypography("Cabin", "Fraunces", "Monaspace Argon", "Literata", "Monaspace Argon") }),
            ("Biscuit parchment", "Light warm", Default with { Background = "#FFF8EB", Toolbar = "#F4E6CB", Selection = "#E7D2AD", TextColor = "#392D21", Accent = "#654319", Separator = "#927B59", Typography = new WorkspaceTypography("Cabin", "Marcellus", "Courier Prime", "Lora", "Courier Prime") }),
            ("Honeyed folio", "Light warm", Default with { Background = "#FFF8EA", Toolbar = "#F4E6CE", Selection = "#E7D3B0", TextColor = "#392F23", Accent = "#624319", Separator = "#927B58", Typography = new WorkspaceTypography("Cabin", "Fraunces", "Courier Prime", "Lora", "Courier Prime") }),
            ("Lavender letter", "Light violet & rose", Default with { Background = "#F8F4FF", Toolbar = "#EFE6FB", Selection = "#DED0F1", TextColor = "#352B47", Accent = "#654187", Separator = "#8E7CA7", Typography = new WorkspaceTypography("Nunito Sans", "Cormorant Garamond", "Fira Mono", "Garamond", "Fira Code") }),
            ("Rosewater", "Light violet & rose", Default with { Background = "#FFF3F7", Toolbar = "#FAE1EB", Selection = "#EFC9DA", TextColor = "#442A37", Accent = "#862F59", Separator = "#A0798D", Typography = new WorkspaceTypography("Corbel", "Playfair Display", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Lilac porcelain", "Light violet & rose", Default with { Background = "#F7F4FC", Toolbar = "#EDE6F7", Selection = "#DDD0EC", TextColor = "#302842", Accent = "#5D407E", Separator = "#897DA1", Typography = new WorkspaceTypography("Aptos", "Cardo", "JetBrains Mono", "Cardo", "JetBrains Mono") }),
            ("Blush linen", "Light violet & rose", Default with { Background = "#FBF2F0", Toolbar = "#F3E3E0", Selection = "#E7CDCA", TextColor = "#402F30", Accent = "#793F4C", Separator = "#9C8184", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Inconsolata", "Garamond", "Inconsolata") }),
            ("Orchid daylight", "Light violet & rose", Default with { Background = "#FFF3FF", Toolbar = "#F5E3F8", Selection = "#E9CCEE", TextColor = "#412B46", Accent = "#763983", Separator = "#9D7EA7", Typography = new WorkspaceTypography("DM Sans", "Sora", "Space Mono", "DM Sans", "Space Mono") }),
            ("Dusty mauve", "Light violet & rose", Default with { Background = "#F5EEF4", Toolbar = "#EAE1EA", Selection = "#D8C9DA", TextColor = "#392E3E", Accent = "#66456D", Separator = "#89798F", Typography = new WorkspaceTypography("Tahoma", "Alegreya Sans", "Roboto Mono", "Alegreya", "Roboto Mono") }),
            ("Periwinkle silk", "Light violet & rose", Default with { Background = "#F3F4FE", Toolbar = "#E5E8FA", Selection = "#D1D8F2", TextColor = "#303352", Accent = "#434F89", Separator = "#7B84AC", Typography = new WorkspaceTypography("Lato", "Quicksand", "Ubuntu Mono", "Lato", "Ubuntu Mono") }),
            ("Cherry blossom", "Light violet & rose", Default with { Background = "#FFF5F4", Toolbar = "#FBE4E5", Selection = "#F4CCCF", TextColor = "#432B30", Accent = "#8B334A", Separator = "#A77D85", Typography = new WorkspaceTypography("Trebuchet MS", "Noto Serif", "Source Code Pro", "Noto Serif", "Source Code Pro") }),
            ("Wisteria silk", "Light violet & rose", Default with { Background = "#F9F5FF", Toolbar = "#EDE4F8", Selection = "#DBCDED", TextColor = "#33263F", Accent = "#5D387A", Separator = "#8D7CA3", Typography = new WorkspaceTypography("Alegreya Sans", "Caveat", "Fira Mono", "Alegreya", "Fira Code") }),
            ("Raspberry meringue", "Light violet & rose", Default with { Background = "#FFF5FA", Toolbar = "#FBE2EE", Selection = "#F1C9E0", TextColor = "#412637", Accent = "#77254D", Separator = "#A0768C", Typography = new WorkspaceTypography("Nunito", "Playfair Display", "Commit Mono", "Nunito", "Commit Mono") }),
            ("Amethyst dust", "Light violet & rose", Default with { Background = "#F4EFF8", Toolbar = "#E8DFF0", Selection = "#D6C6E4", TextColor = "#342B40", Accent = "#5D3B75", Separator = "#8B7B9A", Typography = new WorkspaceTypography("Public Sans", "Spectral", "Monaspace Argon", "Spectral", "Monaspace Argon") }),
            ("Peony petal", "Light violet & rose", Default with { Background = "#FFF7F6", Toolbar = "#FAE7E8", Selection = "#F0CFD5", TextColor = "#402C32", Accent = "#793B50", Separator = "#A57D8A", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Inconsolata", "Garamond", "Inconsolata") }),
            ("Violet porcelain", "Light violet & rose", Default with { Background = "#F6F3FF", Toolbar = "#E9E3FA", Selection = "#D6CCF0", TextColor = "#302642", Accent = "#50347C", Separator = "#8877A6", Typography = new WorkspaceTypography("Rubik", "Sora", "Recursive Mono", "Rubik", "Recursive Mono") }),
            ("Mulberry cream", "Light violet & rose", Default with { Background = "#F7EFF4", Toolbar = "#EDDFE8", Selection = "#DECAD8", TextColor = "#3B2C38", Accent = "#663451", Separator = "#94798A", Typography = new WorkspaceTypography("Corbel", "Bodoni MT", "Cascadia Mono", "Bodoni MT", "Cascadia Code") }),
            ("Pink quartzite", "Light violet & rose", Default with { Background = "#FCF4F5", Toolbar = "#F2E4E6", Selection = "#E5CDD2", TextColor = "#3A2B30", Accent = "#693B48", Separator = "#927B83", Typography = new WorkspaceTypography("Plus Jakarta Sans", "Lora", "Source Code Pro", "Lora", "Source Code Pro") }),
            ("Hyacinth daylight", "Light violet & rose", Default with { Background = "#F2F4FC", Toolbar = "#E4E7F5", Selection = "#CFD4EC", TextColor = "#303449", Accent = "#47447C", Separator = "#7C81A3", Typography = new WorkspaceTypography("Lexend", "Aptos Display", "Space Mono", "Lexend", "Space Mono") }),
            ("Heather glass", "Light violet & rose", Default with { Background = "#F8F3FC", Toolbar = "#ECE2F4", Selection = "#DCCCE9", TextColor = "#35293E", Accent = "#583878", Separator = "#8B7A9C", Typography = new WorkspaceTypography("Nunito", "Spectral", "Iosevka", "Spectral", "Iosevka") }),
            ("Lilac ink", "Light violet & rose", Default with { Background = "#F9F5FC", Toolbar = "#ECE5F5", Selection = "#DBD0E9", TextColor = "#332940", Accent = "#563776", Separator = "#8A7C9E", Typography = new WorkspaceTypography("Nunito", "Spectral", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Rosewater ink", "Light violet & rose", Default with { Background = "#FCF4F8", Toolbar = "#F0E1EA", Selection = "#E1CDD9", TextColor = "#392B35", Accent = "#69364F", Separator = "#947C8C", Typography = new WorkspaceTypography("Nunito", "Spectral", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Ivory manuscript", "Light study", Default with { Background = "#FFFCEF", Toolbar = "#F5EED8", Selection = "#E6DBC0", TextColor = "#342E23", Accent = "#684A22", Separator = "#8C8063", Typography = new WorkspaceTypography("Aptos", "Garamond", "Courier Prime", "Garamond", "Courier Prime") }),
            ("Oxford reading room", "Light study", Default with { Background = "#F5F3EA", Toolbar = "#E8E5D8", Selection = "#D6D3C4", TextColor = "#2D302C", Accent = "#304F58", Separator = "#7B8583", Typography = new WorkspaceTypography("Gill Sans MT", "Caslon", "Consolas", "Georgia", "Consolas") }),
            ("Botanical journal", "Light study", Default with { Background = "#F9F7ED", Toolbar = "#ECEFDC", Selection = "#D8E3C7", TextColor = "#30392C", Accent = "#3F5D37", Separator = "#7D8D72", Typography = new WorkspaceTypography("Source Sans 3", "Fraunces", "Source Code Pro", "Literata", "Source Code Pro") }),
            ("Blue ink notebook", "Light study", Default with { Background = "#F8F8F2", Toolbar = "#E9EDF1", Selection = "#D2DDE8", TextColor = "#283449", Accent = "#214D80", Separator = "#73879E", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Cambria", "Cascadia Code") }),
            ("Sepia archive", "Light study", Default with { Background = "#FAF4E8", Toolbar = "#EFE3CB", Selection = "#DECBB0", TextColor = "#3A2F24", Accent = "#70512C", Separator = "#927E61", Typography = new WorkspaceTypography("Calibri", "Book Antiqua", "Courier New", "Book Antiqua", "Courier New") }),
            ("Dawn library", "Light study", Default with { Background = "#FDF5F3", Toolbar = "#F1E4E8", Selection = "#E1D1DC", TextColor = "#392E3B", Accent = "#68415C", Separator = "#937C91", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Mathematics paper", "Light study", Default with { Background = "#F7FAFC", Toolbar = "#E8EFF3", Selection = "#D2E1E8", TextColor = "#24323C", Accent = "#26556F", Separator = "#788E9A", Typography = new WorkspaceTypography("Atkinson Hyperlegible", "IBM Plex Sans", "IBM Plex Mono", "Atkinson Hyperlegible", "IBM Plex Mono") }),
            ("Field notes", "Light study", Default with { Background = "#F7F6EA", Toolbar = "#EBEAD8", Selection = "#DADAC3", TextColor = "#30352A", Accent = "#505A36", Separator = "#82896E", Typography = new WorkspaceTypography("Trebuchet MS", "Merriweather", "JetBrains Mono", "Merriweather", "JetBrains Mono") }),
            ("Letterpress", "Light study", Default with { Background = "#F9F5EA", Toolbar = "#EDE5D3", Selection = "#DCD0B6", TextColor = "#312C24", Accent = "#514124", Separator = "#887D66", Typography = new WorkspaceTypography("Aptos", "Libre Caslon Text", "Courier Prime", "Libre Caslon Text", "Courier Prime") }),
            ("Architect's tracing paper", "Light study", Default with { Background = "#F8FAF9", Toolbar = "#E8EFED", Selection = "#D3E0DE", TextColor = "#23342F", Accent = "#2B4C46", Separator = "#748B83", Typography = new WorkspaceTypography("Bahnschrift", "Saira", "Monaspace Neon", "Segoe UI", "Monaspace Neon") }),
            ("Marginalia", "Light study", Default with { Background = "#FFF9EF", Toolbar = "#F3E7D4", Selection = "#E4D1B8", TextColor = "#382C23", Accent = "#673B2A", Separator = "#977F70", Typography = new WorkspaceTypography("Georgia", "EB Garamond", "Courier Prime", "EB Garamond", "Courier Prime") }),
            ("Surveyor's atlas", "Light study", Default with { Background = "#F6F7ED", Toolbar = "#E7EADB", Selection = "#D1DBC4", TextColor = "#2E372A", Accent = "#3B542E", Separator = "#788B6C", Typography = new WorkspaceTypography("Source Sans 3", "Alegreya", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Library index", "Light study", Default with { Background = "#F8F4E8", Toolbar = "#ECE5D5", Selection = "#D8CFBB", TextColor = "#2D2C26", Accent = "#4E5140", Separator = "#848275", Typography = new WorkspaceTypography("Gill Sans MT", "Libre Baskerville", "Consolas", "Libre Baskerville", "Consolas") }),
            ("Proofreader's desk", "Light study", Default with { Background = "#FCF8F7", Toolbar = "#F0E6E7", Selection = "#E2D3D8", TextColor = "#342B31", Accent = "#643B51", Separator = "#907D87", Typography = new WorkspaceTypography("Atkinson Hyperlegible", "Crimson Pro", "Victor Mono", "Crimson Pro", "Victor Mono") }),
            ("Graph paper", "Light study", Default with { Background = "#F5FAFF", Toolbar = "#E5EEF8", Selection = "#CCDEEE", TextColor = "#24354A", Accent = "#214C76", Separator = "#728CA6", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Naturalist's folio", "Light study", Default with { Background = "#FAF7E9", Toolbar = "#EFEAD2", Selection = "#DBDDC0", TextColor = "#343829", Accent = "#46512D", Separator = "#81896B", Typography = new WorkspaceTypography("Merriweather Sans", "Cochin", "Source Code Pro", "Merriweather", "Source Code Pro") }),
            ("Field journal cream", "Light study", Default with { Background = "#FAF8EE", Toolbar = "#ECE9D9", Selection = "#DAD7C3", TextColor = "#303428", Accent = "#46512D", Separator = "#81836B", Typography = new WorkspaceTypography("Source Sans 3", "EB Garamond", "Courier Prime", "EB Garamond", "Courier Prime") }),
            ("Typesetter's cream", "Light study", Default with { Background = "#FAF7EE", Toolbar = "#EDE8D9", Selection = "#DCD4BD", TextColor = "#332E26", Accent = "#51462B", Separator = "#847A64", Typography = new WorkspaceTypography("Source Sans 3", "EB Garamond", "Commit Mono", "EB Garamond", "Commit Mono") }),
            ("Library card cream", "Light study", Default with { Background = "#F9F7EF", Toolbar = "#EDE8DA", Selection = "#DCD5C1", TextColor = "#322E26", Accent = "#51462C", Separator = "#847B65", Typography = new WorkspaceTypography("Source Sans 3", "EB Garamond", "Commit Mono", "EB Garamond", "Commit Mono") }),
            ("Graphite mist", "Twilight neutral", Default with { Background = "#55595E", Toolbar = "#4A4D52", Selection = "#414447", TextColor = "#FFFFFF", Accent = "#D8E6F4", Separator = "#85878B", Typography = new WorkspaceTypography("Aptos", "Manrope", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Pewter dusk", "Twilight neutral", Default with { Background = "#67625D", Toolbar = "#5A5551", Selection = "#4E4A47", TextColor = "#FFFFFF", Accent = "#FFE3C6", Separator = "#928E8A", Typography = new WorkspaceTypography("Corbel", "Lora", "Consolas", "Lora", "Consolas") }),
            ("Smoky quartz", "Twilight neutral", Default with { Background = "#5B5365", Toolbar = "#4F4858", Selection = "#453F4D", TextColor = "#FFFFFF", Accent = "#F2D9FF", Separator = "#898390", Typography = new WorkspaceTypography("Inter", "Spectral", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Silver linen", "Twilight neutral", Default with { Background = "#A8ADB1", Toolbar = "#B3B8BB", Selection = "#BDC1C4", TextColor = "#191E24", Accent = "#203E57", Separator = "#797D7F", Typography = new WorkspaceTypography("Bahnschrift", "Figtree", "Geist Mono", "Figtree", "Geist Mono") }),
            ("Clay vellum", "Twilight neutral", Default with { Background = "#B6AA9B", Toolbar = "#BFB5A8", Selection = "#C8BEB3", TextColor = "#292016", Accent = "#563816", Separator = "#837A70", Typography = new WorkspaceTypography("Cabin", "Marcellus", "Courier Prime", "Lora", "Courier Prime") }),
            ("Faded newsprint", "Twilight neutral", Default with { Background = "#C6C4B9", Toolbar = "#CDCCC2", Selection = "#D4D2CA", TextColor = "#26261E", Accent = "#404627", Separator = "#8F8D85", Typography = new WorkspaceTypography("Arial", "Libre Baskerville", "IBM Plex Mono", "Libre Baskerville", "IBM Plex Mono") }),
            ("Slate ash", "Twilight neutral", Default with { Background = "#4F555A", Toolbar = "#454A4E", Selection = "#3C4144", TextColor = "#FFFFFF", Accent = "#D8E9F5", Separator = "#808588", Typography = new WorkspaceTypography("Aptos", "Manrope", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Dove plaster", "Twilight neutral", Default with { Background = "#B8B3AD", Toolbar = "#C1BDB8", Selection = "#C9C5C1", TextColor = "#252321", Accent = "#504231", Separator = "#84817D", Typography = new WorkspaceTypography("Corbel", "Lora", "Commit Mono", "Lora", "Commit Mono") }),
            ("Ashen marble", "Twilight neutral", Default with { Background = "#585B60", Toolbar = "#4D4F54", Selection = "#434549", TextColor = "#FFFFFF", Accent = "#DFE9F4", Separator = "#87898D", Typography = new WorkspaceTypography("Aptos", "Figtree", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Weathered limestone", "Twilight neutral", Default with { Background = "#C4BCAF", Toolbar = "#CCC5B9", Selection = "#D2CCC2", TextColor = "#28251F", Accent = "#51432E", Separator = "#8D877E", Typography = new WorkspaceTypography("Corbel", "Lora", "Commit Mono", "Lora", "Commit Mono") }),
            ("Flint haze", "Twilight neutral", Default with { Background = "#575B62", Toolbar = "#4C4F55", Selection = "#42454A", TextColor = "#FFFFFF", Accent = "#DFE9F4", Separator = "#86898E", Typography = new WorkspaceTypography("Aptos", "Figtree", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Worn chalk", "Twilight neutral", Default with { Background = "#C4C0B6", Toolbar = "#CCC8BF", Selection = "#D2CFC8", TextColor = "#28251F", Accent = "#51432E", Separator = "#8D8A83", Typography = new WorkspaceTypography("Corbel", "Lora", "Commit Mono", "Lora", "Commit Mono") }),
            ("Harbor fog", "Twilight cool", Default with { Background = "#475F70", Toolbar = "#3E5361", Selection = "#364855", TextColor = "#FFFFFF", Accent = "#CBF1FF", Separator = "#7B8C98", Typography = new WorkspaceTypography("Manrope", "Barlow", "Cascadia Mono", "Manrope", "Cascadia Code") }),
            ("Stormglass", "Twilight cool", Default with { Background = "#525B79", Toolbar = "#474F69", Selection = "#3E455C", TextColor = "#FFFFFF", Accent = "#DDE5FF", Separator = "#82899F", Typography = new WorkspaceTypography("DM Sans", "Sora", "JetBrains Mono", "DM Sans", "JetBrains Mono") }),
            ("Deep periwinkle haze", "Twilight cool", Default with { Background = "#615879", Toolbar = "#544D69", Selection = "#4A435C", TextColor = "#FFFFFF", Accent = "#EFDFFF", Separator = "#8D879F", Typography = new WorkspaceTypography("Lato", "Quicksand", "Fira Mono", "Lato", "Fira Code") }),
            ("Rainwashed blue", "Twilight cool", Default with { Background = "#9FBDD0", Toolbar = "#ABC6D6", Selection = "#B6CDDB", TextColor = "#182C40", Accent = "#1C4268", Separator = "#728896", Typography = new WorkspaceTypography("Inter", "Source Sans 3", "Geist Mono", "Inter", "Geist Mono") }),
            ("Glacier smoke", "Twilight cool", Default with { Background = "#A9C9D0", Toolbar = "#B4D0D6", Selection = "#BED6DB", TextColor = "#193336", Accent = "#18505B", Separator = "#7A9196", Typography = new WorkspaceTypography("Karla", "Exo 2", "Ubuntu Mono", "Karla", "Ubuntu Mono") }),
            ("Muted cornflower", "Twilight cool", Default with { Background = "#B3BAD8", Toolbar = "#BDC3DD", Selection = "#C5CBE1", TextColor = "#232744", Accent = "#333D79", Separator = "#81869C", Typography = new WorkspaceTypography("Lexend", "Outfit", "Recursive Mono", "Lexend", "Recursive Mono") }),
            ("Atlantic dusk", "Twilight cool", Default with { Background = "#465B73", Toolbar = "#3D4F64", Selection = "#354557", TextColor = "#FFFFFF", Accent = "#D4EDFF", Separator = "#7A899A", Typography = new WorkspaceTypography("Inter", "Barlow", "Geist Mono", "Inter", "Geist Mono") }),
            ("Clouded topaz", "Twilight cool", Default with { Background = "#AAC4D5", Toolbar = "#B5CCDA", Selection = "#BED2DF", TextColor = "#203144", Accent = "#214A73", Separator = "#7A8D99", Typography = new WorkspaceTypography("Karla", "Sora", "Fira Code", "Karla", "Fira Code") }),
            ("Fjord shadow", "Twilight cool", Default with { Background = "#405B68", Toolbar = "#384F5A", Selection = "#31454F", TextColor = "#FFFFFF", Accent = "#D5F4FF", Separator = "#758992", Typography = new WorkspaceTypography("Inter", "Barlow", "Geist Mono", "Inter", "Geist Mono") }),
            ("Frosted denim", "Twilight cool", Default with { Background = "#AEC0D5", Toolbar = "#B9C8DA", Selection = "#C1CFDF", TextColor = "#203044", Accent = "#28496E", Separator = "#7D8A99", Typography = new WorkspaceTypography("Karla", "Sora", "Fira Code", "Karla", "Fira Code") }),
            ("Blue hour granite", "Twilight cool", Default with { Background = "#445B70", Toolbar = "#3B4F61", Selection = "#344555", TextColor = "#FFFFFF", Accent = "#D5F4FF", Separator = "#788998", Typography = new WorkspaceTypography("Inter", "Barlow", "Geist Mono", "Inter", "Geist Mono") }),
            ("Glacier linen", "Twilight cool", Default with { Background = "#ACC3D5", Toolbar = "#B7CBDA", Selection = "#C0D1DF", TextColor = "#203044", Accent = "#28496E", Separator = "#7C8C99", Typography = new WorkspaceTypography("Karla", "Sora", "Fira Code", "Karla", "Fira Code") }),
            ("Moss at dusk", "Twilight nature", Default with { Background = "#53654C", Toolbar = "#485842", Selection = "#3F4D3A", TextColor = "#FFFFFF", Accent = "#E5F8C8", Separator = "#83907E", Typography = new WorkspaceTypography("Alegreya Sans", "Bree Serif", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Eucalyptus shadow", "Twilight nature", Default with { Background = "#42645D", Toolbar = "#395751", Selection = "#324C47", TextColor = "#FFFFFF", Accent = "#C8F8E9", Separator = "#778F8A", Typography = new WorkspaceTypography("Corbel", "Spectral", "Fira Code", "Spectral", "Fira Code") }),
            ("Olive twilight", "Twilight nature", Default with { Background = "#636849", Toolbar = "#565A40", Selection = "#4B4F37", TextColor = "#FFFFFF", Accent = "#F5F3BE", Separator = "#8F927C", Typography = new WorkspaceTypography("Gill Sans MT", "Cardo", "Consolas", "Cardo", "Consolas") }),
            ("Sage stone", "Twilight nature", Default with { Background = "#A8B69A", Toolbar = "#B3BFA7", Selection = "#BDC8B2", TextColor = "#243220", Accent = "#2F4920", Separator = "#79836F", Typography = new WorkspaceTypography("Karla", "Merriweather", "JetBrains Mono", "Literata", "JetBrains Mono") }),
            ("Seafoam slate", "Twilight nature", Default with { Background = "#A1BDB0", Toolbar = "#ADC6BA", Selection = "#B8CDC3", TextColor = "#20372D", Accent = "#1F4F38", Separator = "#74887F", Typography = new WorkspaceTypography("Nunito", "Quicksand", "Geist Mono", "Nunito", "Geist Mono") }),
            ("Lichen vellum", "Twilight nature", Default with { Background = "#C1C3A3", Toolbar = "#C9CBAF", Selection = "#D0D1B9", TextColor = "#303421", Accent = "#4A501E", Separator = "#8B8C75", Typography = new WorkspaceTypography("Source Sans 3", "Fraunces", "Source Code Pro", "Literata", "Source Code Pro") }),
            ("Juniper fog", "Twilight nature", Default with { Background = "#46614D", Toolbar = "#3D5443", Selection = "#354A3B", TextColor = "#FFFFFF", Accent = "#DAF2CB", Separator = "#7A8D7F", Typography = new WorkspaceTypography("Alegreya Sans", "Bree Serif", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Pale olive stone", "Twilight nature", Default with { Background = "#B9C19F", Toolbar = "#C2C9AB", Selection = "#CAD0B6", TextColor = "#2C3523", Accent = "#40501F", Separator = "#858B72", Typography = new WorkspaceTypography("Source Sans 3", "Fraunces", "Source Code Pro", "Literata", "Source Code Pro") }),
            ("Ivy ash", "Twilight nature", Default with { Background = "#4C6048", Toolbar = "#42543F", Selection = "#3A4937", TextColor = "#FFFFFF", Accent = "#E2F8D3", Separator = "#7E8D7B", Typography = new WorkspaceTypography("Alegreya Sans", "Bree Serif", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Misted willow", "Twilight nature", Default with { Background = "#B1C4A8", Toolbar = "#BBCCB3", Selection = "#C4D2BD", TextColor = "#273525", Accent = "#3D512D", Separator = "#7F8D79", Typography = new WorkspaceTypography("Source Sans 3", "Fraunces", "Source Code Pro", "Literata", "Source Code Pro") }),
            ("Fernstone dusk", "Twilight nature", Default with { Background = "#4D6149", Toolbar = "#435440", Selection = "#3B4A37", TextColor = "#FFFFFF", Accent = "#E2F8D3", Separator = "#7F8D7C", Typography = new WorkspaceTypography("Alegreya Sans", "Bree Serif", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Soft moss linen", "Twilight nature", Default with { Background = "#B8C3AA", Toolbar = "#C1CBB5", Selection = "#C9D1BE", TextColor = "#273525", Accent = "#3D512D", Separator = "#848C7A", Typography = new WorkspaceTypography("Source Sans 3", "Fraunces", "Source Code Pro", "Literata", "Source Code Pro") }),
            ("Copper dusk", "Twilight warm", Default with { Background = "#70584A", Toolbar = "#614D40", Selection = "#554338", TextColor = "#FFFFFF", Accent = "#FFE0BE", Separator = "#98877D", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Monaspace Argon", "Lora", "Monaspace Argon") }),
            ("Ember ash", "Twilight warm", Default with { Background = "#70504C", Toolbar = "#614642", Selection = "#553D3A", TextColor = "#FFFFFF", Accent = "#FFDBD1", Separator = "#98817E", Typography = new WorkspaceTypography("Aptos", "Fraunces", "Victor Mono", "Literata", "Victor Mono") }),
            ("Spiced cocoa", "Twilight warm", Default with { Background = "#695A43", Toolbar = "#5B4E3A", Selection = "#504433", TextColor = "#FFFFFF", Accent = "#FFE9BC", Separator = "#938878", Typography = new WorkspaceTypography("Calibri", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Caramel stone", "Twilight warm", Default with { Background = "#C7AF8C", Toolbar = "#CEB99B", Selection = "#D4C2A8", TextColor = "#382719", Accent = "#5D3C18", Separator = "#8F7E65", Typography = new WorkspaceTypography("Karla", "Crimson Pro", "Courier New", "Crimson Pro", "Courier New") }),
            ("Dusty peach", "Twilight warm", Default with { Background = "#D0B1A2", Toolbar = "#D6BBAE", Selection = "#DBC4B8", TextColor = "#392723", Accent = "#6D382A", Separator = "#967F75", Typography = new WorkspaceTypography("Manrope", "Bricolage Grotesque", "Geist Mono", "Manrope", "Geist Mono") }),
            ("Muted goldenrod", "Twilight warm", Default with { Background = "#C8BC88", Toolbar = "#CFC597", Selection = "#D5CCA5", TextColor = "#342E18", Accent = "#584816", Separator = "#908762", Typography = new WorkspaceTypography("Candara", "Constantia", "Cascadia Mono", "Constantia", "Cascadia Code") }),
            ("Russet smoke", "Twilight warm", Default with { Background = "#6B4F3D", Toolbar = "#5D4535", Selection = "#513C2E", TextColor = "#FFFFFF", Accent = "#FFE0B9", Separator = "#948073", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Monaspace Xenon", "Lora", "Monaspace Xenon") }),
            ("Amber sandstone", "Twilight warm", Default with { Background = "#D1B995", Toolbar = "#D7C2A3", Selection = "#DCCAAE", TextColor = "#392919", Accent = "#674219", Separator = "#96856B", Typography = new WorkspaceTypography("Candara", "Marcellus", "Courier Prime", "Marcellus", "Courier Prime") }),
            ("Chestnut haze", "Twilight warm", Default with { Background = "#69534A", Toolbar = "#5B4840", Selection = "#503F38", TextColor = "#FFFFFF", Accent = "#FFE4CB", Separator = "#93837D", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Monaspace Xenon", "Lora", "Monaspace Xenon") }),
            ("Faded ochre", "Twilight warm", Default with { Background = "#CCB98D", Toolbar = "#D3C29C", Selection = "#D8CAA8", TextColor = "#342B19", Accent = "#604318", Separator = "#938566", Typography = new WorkspaceTypography("Candara", "Marcellus", "Courier Prime", "Marcellus", "Courier Prime") }),
            ("Cedar smoke", "Twilight warm", Default with { Background = "#6A5349", Toolbar = "#5C4840", Selection = "#513F37", TextColor = "#FFFFFF", Accent = "#FFE4CB", Separator = "#94837C", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Monaspace Xenon", "Lora", "Monaspace Xenon") }),
            ("Muted honey", "Twilight warm", Default with { Background = "#CFBD93", Toolbar = "#D5C6A1", Selection = "#DBCDAD", TextColor = "#342B19", Accent = "#644619", Separator = "#95886A", Typography = new WorkspaceTypography("Candara", "Marcellus", "Courier Prime", "Marcellus", "Courier Prime") }),
            ("Mulberry mist", "Twilight violet & rose", Default with { Background = "#6D5266", Toolbar = "#5F4759", Selection = "#533E4E", TextColor = "#FFFFFF", Accent = "#FFD9F0", Separator = "#968291", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Lavender dusk haze", "Twilight violet & rose", Default with { Background = "#61566F", Toolbar = "#544B61", Selection = "#4A4154", TextColor = "#FFFFFF", Accent = "#F0DCFF", Separator = "#8D8597", Typography = new WorkspaceTypography("Nunito", "Alegreya", "Fira Mono", "Alegreya", "Fira Code") }),
            ("Rosewood fog", "Twilight violet & rose", Default with { Background = "#72545A", Toolbar = "#63494E", Selection = "#574044", TextColor = "#FFFFFF", Accent = "#FFE0E7", Separator = "#998488", Typography = new WorkspaceTypography("DM Sans", "Playfair Display", "Commit Mono", "DM Sans", "Commit Mono") }),
            ("Dusty lavender", "Twilight violet & rose", Default with { Background = "#B9AFC9", Toolbar = "#C2B9D0", Selection = "#CAC2D6", TextColor = "#30253F", Accent = "#553574", Separator = "#857E91", Typography = new WorkspaceTypography("Aptos", "Spectral", "Iosevka", "Spectral", "Iosevka") }),
            ("Rose quartz smoke", "Twilight violet & rose", Default with { Background = "#CBAEB9", Toolbar = "#D2B9C2", Selection = "#D7C1CA", TextColor = "#392432", Accent = "#6D304F", Separator = "#927D85", Typography = new WorkspaceTypography("Jost", "Lora", "Source Code Pro", "Lora", "Source Code Pro") }),
            ("Heather silk", "Twilight violet & rose", Default with { Background = "#B7AAC0", Toolbar = "#C0B5C8", Selection = "#C8BECF", TextColor = "#30263A", Accent = "#533560", Separator = "#847A8A", Typography = new WorkspaceTypography("Public Sans", "Cardo", "Monaspace Neon", "Cardo", "Monaspace Neon") }),
            ("Plum ash", "Twilight violet & rose", Default with { Background = "#654B64", Toolbar = "#584157", Selection = "#4D394C", TextColor = "#FFFFFF", Accent = "#FCE1FF", Separator = "#907D8F", Typography = new WorkspaceTypography("Nunito", "Cormorant Garamond", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Muted orchid stone", "Twilight violet & rose", Default with { Background = "#C2ADC9", Toolbar = "#CAB8D0", Selection = "#D1C1D6", TextColor = "#33263C", Accent = "#583467", Separator = "#8C7D91", Typography = new WorkspaceTypography("Public Sans", "Spectral", "Iosevka", "Spectral", "Iosevka") }),
            ("Evening lilac", "Twilight violet & rose", Default with { Background = "#61536D", Toolbar = "#54485F", Selection = "#4A3F53", TextColor = "#FFFFFF", Accent = "#F4DEFF", Separator = "#8D8396", Typography = new WorkspaceTypography("Nunito", "Cormorant Garamond", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Orchid vellum", "Twilight violet & rose", Default with { Background = "#C9B7CF", Toolbar = "#D0C0D5", Selection = "#D6C8DB", TextColor = "#33263C", Accent = "#60396D", Separator = "#918495", Typography = new WorkspaceTypography("Public Sans", "Spectral", "Iosevka", "Spectral", "Iosevka") }),
            ("Thistle fog", "Twilight violet & rose", Default with { Background = "#64566F", Toolbar = "#574B61", Selection = "#4C4154", TextColor = "#FFFFFF", Accent = "#F4DEFF", Separator = "#8F8597", Typography = new WorkspaceTypography("Nunito", "Cormorant Garamond", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Rose ash linen", "Twilight violet & rose", Default with { Background = "#C9B5C5", Toolbar = "#D0BFCD", Selection = "#D6C7D3", TextColor = "#33263C", Accent = "#60396D", Separator = "#91828E", Typography = new WorkspaceTypography("Public Sans", "Spectral", "Iosevka", "Spectral", "Iosevka") }),
            ("Midtone manuscript", "Twilight study", Default with { Background = "#665E50", Toolbar = "#595246", Selection = "#4E473D", TextColor = "#FFFFFF", Accent = "#FFEDC6", Separator = "#918B81", Typography = new WorkspaceTypography("Georgia", "EB Garamond", "Courier Prime", "EB Garamond", "Courier Prime") }),
            ("Evening index", "Twilight study", Default with { Background = "#4B6065", Toolbar = "#415458", Selection = "#39494D", TextColor = "#FFFFFF", Accent = "#D0F1F5", Separator = "#7D8D90", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Inkwell fog", "Twilight study", Default with { Background = "#565B69", Toolbar = "#4B4F5B", Selection = "#414550", TextColor = "#FFFFFF", Accent = "#D8E7FF", Separator = "#858993", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Cambria", "Cascadia Code") }),
            ("Aged atlas", "Twilight study", Default with { Background = "#BDB59D", Toolbar = "#C6BFAA", Selection = "#CDC7B5", TextColor = "#302C21", Accent = "#544320", Separator = "#888271", Typography = new WorkspaceTypography("Source Sans 3", "Libre Caslon Text", "Courier Prime", "Libre Caslon Text", "Courier Prime") }),
            ("Blueprint vellum", "Twilight study", Default with { Background = "#ABBCCD", Toolbar = "#B6C5D4", Selection = "#BFCCD9", TextColor = "#223043", Accent = "#264A71", Separator = "#7B8794", Typography = new WorkspaceTypography("Bahnschrift", "Saira", "Monaspace Argon", "Segoe UI", "Monaspace Argon") }),
            ("Archivist's parchment", "Twilight study", Default with { Background = "#C7BAA7", Toolbar = "#CEC3B2", Selection = "#D4CBBC", TextColor = "#30271E", Accent = "#604323", Separator = "#8F8678", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Evening typesetter", "Twilight study", Default with { Background = "#5B574C", Toolbar = "#4F4C42", Selection = "#45423A", TextColor = "#FFFFFF", Accent = "#FFEDC9", Separator = "#89867E", Typography = new WorkspaceTypography("Georgia", "EB Garamond", "Courier Prime", "EB Garamond", "Courier Prime") }),
            ("Aged ledger", "Twilight study", Default with { Background = "#C4BBA5", Toolbar = "#CCC4B1", Selection = "#D2CBBB", TextColor = "#302B20", Accent = "#554421", Separator = "#8D8777", Typography = new WorkspaceTypography("Aptos", "Libre Caslon Text", "Commit Mono", "Libre Caslon Text", "Commit Mono") }),
            ("Scribe's dusk", "Twilight study", Default with { Background = "#5E5849", Toolbar = "#524D40", Selection = "#474337", TextColor = "#FFFFFF", Accent = "#FFEDC9", Separator = "#8B877C", Typography = new WorkspaceTypography("Georgia", "EB Garamond", "Courier Prime", "EB Garamond", "Courier Prime") }),
            ("Parchment dust", "Twilight study", Default with { Background = "#CEC3AD", Toolbar = "#D4CBB8", Selection = "#DAD1C1", TextColor = "#302B20", Accent = "#584720", Separator = "#948C7D", Typography = new WorkspaceTypography("Aptos", "Libre Caslon Text", "Commit Mono", "Libre Caslon Text", "Commit Mono") }),
            ("Ink-stained vellum", "Twilight study", Default with { Background = "#60594B", Toolbar = "#544D41", Selection = "#494439", TextColor = "#FFFFFF", Accent = "#FFEDC9", Separator = "#8D877D", Typography = new WorkspaceTypography("Georgia", "EB Garamond", "Courier Prime", "EB Garamond", "Courier Prime") }),
            ("Archive linen", "Twilight study", Default with { Background = "#CDC3B1", Toolbar = "#D4CBBB", Selection = "#D9D1C4", TextColor = "#302B20", Accent = "#584720", Separator = "#948C7F", Typography = new WorkspaceTypography("Aptos", "Libre Caslon Text", "Commit Mono", "Libre Caslon Text", "Commit Mono") }),
            ("Vanilla parchment", "Light warm", Default with { Background = "#FFF5E7", Toolbar = "#F4E7D2", Selection = "#E7D5B9", TextColor = "#34291F", Accent = "#70461F", Separator = "#927B60", Typography = new WorkspaceTypography("Trebuchet MS", "Bree Serif", "Cascadia Mono", "Lora", "Cascadia Code") }),
            ("Indigo workstation", "Twilight cool", Default with { Background = "#46536A", Toolbar = "#3C485C", Selection = "#333D4F", TextColor = "#FFFFFF", Accent = "#DCEBFF", Separator = "#7D899B", Typography = new WorkspaceTypography("Bahnschrift", "Space Grotesk", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Milk tea vellum", "Twilight warm", Default with { Background = "#CDB9A7", Toolbar = "#D6C5B5", Selection = "#DED0C3", TextColor = "#30251D", Accent = "#58391F", Separator = "#8C7E72", Typography = new WorkspaceTypography("Nunito", "Marcellus", "Courier Prime", "Literata", "Courier Prime") }),
            ("Juniper trail", "Nature", Default with { Background = "#182C25", Toolbar = "#253B32", Selection = "#344D41", TextColor = "#F1FFF5", Accent = "#BCEFCB", Separator = "#6B8776", Typography = new WorkspaceTypography("Karla", "Bitter", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Orbit midnight", "Cool", Default with { Background = "#151928", Toolbar = "#22283C", Selection = "#343C53", TextColor = "#F3F6FF", Accent = "#B9D8FF", Separator = "#707B92", Typography = new WorkspaceTypography("Atkinson Hyperlegible", "Orbitron", "Geist Mono", "Atkinson Hyperlegible", "Geist Mono") }),
            ("Maple morning", "Light study", Default with { Background = "#FFF4E8", Toolbar = "#F3E3D5", Selection = "#E8D0BA", TextColor = "#392C22", Accent = "#713E27", Separator = "#997C6D", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Monaspace Argon", "Lora", "Monaspace Argon") }),
            ("Pebble mist", "Twilight neutral", Default with { Background = "#B9B6B0", Toolbar = "#C4C1BB", Selection = "#CECBC6", TextColor = "#252729", Accent = "#344B58", Separator = "#85837F", Typography = new WorkspaceTypography("Figtree", "Manrope", "Commit Mono", "Figtree", "Commit Mono") }),
            ("Rose stationery", "Light violet & rose", Default with { Background = "#FDF1F5", Toolbar = "#F3E2EA", Selection = "#E8CEDB", TextColor = "#382833", Accent = "#713451", Separator = "#967C8A", Typography = new WorkspaceTypography("Corbel", "Fraunces", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Winter archive", "Light study", Default with { Background = "#F1F6FA", Toolbar = "#E2EBF1", Selection = "#CFDEE8", TextColor = "#273745", Accent = "#244C68", Separator = "#71899A", Typography = new WorkspaceTypography("Aptos", "Cambria", "Cascadia Mono", "Cambria", "Cascadia Code") }),
            ("Citrus paper", "Light warm", Default with { Background = "#FFF8DD", Toolbar = "#F2E9BD", Selection = "#E5D7A2", TextColor = "#342C18", Accent = "#644712", Separator = "#96885F", Typography = new WorkspaceTypography("Trebuchet MS", "Fraunces", "Courier Prime", "Lora", "Courier Prime") }),
            ("Sea salt studio", "Light cool", Default with { Background = "#F1FAFA", Toolbar = "#E0F0EF", Selection = "#CBE1E0", TextColor = "#213739", Accent = "#23595C", Separator = "#789393", Typography = new WorkspaceTypography("Karla", "Sora", "Monaspace Neon", "Karla", "Monaspace Neon") }),
            ("Orchard paper", "Light nature", Default with { Background = "#F4FAEC", Toolbar = "#E6F0D9", Selection = "#D4E2BE", TextColor = "#28351D", Accent = "#3C5721", Separator = "#81916E", Typography = new WorkspaceTypography("Candara", "Bree Serif", "IBM Plex Mono", "Literata", "IBM Plex Mono") }),
            ("Amethyst stationery", "Light violet & rose", Default with { Background = "#FAF5FF", Toolbar = "#EFE5F8", Selection = "#DECFEB", TextColor = "#382842", Accent = "#5B347A", Separator = "#927EA4", Typography = new WorkspaceTypography("Outfit", "Crimson Pro", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Cotton drafting board", "Light neutral", Default with { Background = "#FAFAF8", Toolbar = "#EEEEEB", Selection = "#DCDCD8", TextColor = "#292C30", Accent = "#394C5F", Separator = "#858989", Typography = new WorkspaceTypography("Atkinson Hyperlegible", "Figtree", "Commit Mono", "Atkinson Hyperlegible", "Commit Mono") }),
            ("Black tea terminal", "Near black", Default with { Background = "#100E0C", Toolbar = "#1C1814", Selection = "#302820", TextColor = "#FAF2E4", Accent = "#F2D2A7", Separator = "#746353", Typography = new WorkspaceTypography("Bahnschrift", "Rockwell", "Consolas", "Georgia", "Consolas") }),
            ("Boreal ink", "Nature", Default with { Background = "#132824", Toolbar = "#203A33", Selection = "#304D44", TextColor = "#EDF9F1", Accent = "#C3EFD2", Separator = "#648477", Typography = new WorkspaceTypography("Source Sans 3", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Ultraviolet laboratory", "Violet & rose", Default with { Background = "#201731", Toolbar = "#2C2144", Selection = "#403159", TextColor = "#F8F0FF", Accent = "#E0C4FF", Separator = "#78648D", Typography = new WorkspaceTypography("Inter", "Space Grotesk", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Cobalt console", "Cool", Default with { Background = "#142238", Toolbar = "#20334D", Selection = "#304664", TextColor = "#F0F7FF", Accent = "#BEDCFF", Separator = "#647D9C", Typography = new WorkspaceTypography("IBM Plex Sans", "Rajdhani", "Geist Mono", "IBM Plex Sans", "Geist Mono") }),
            ("Cinnamon embers", "Warm", Default with { Background = "#2C1D18", Toolbar = "#392820", Selection = "#51382D", TextColor = "#FFF4E8", Accent = "#FFD8B7", Separator = "#94745F", Typography = new WorkspaceTypography("Cabin", "Bitter", "Monaspace Argon", "Lora", "Monaspace Argon") }),
            ("Soft lead dusk", "Twilight neutral", Default with { Background = "#565B61", Toolbar = "#4B5056", Selection = "#41464B", TextColor = "#FFFFFF", Accent = "#E1EEFA", Separator = "#858A90", Typography = new WorkspaceTypography("Manrope", "Sora", "Cascadia Mono", "Manrope", "Cascadia Code") }),
            ("Aegean haze", "Twilight cool", Default with { Background = "#45626D", Toolbar = "#3B535D", Selection = "#344952", TextColor = "#FFFFFF", Accent = "#D4F8FF", Separator = "#78919B", Typography = new WorkspaceTypography("Lato", "Barlow", "Ubuntu Mono", "Lato", "Ubuntu Mono") }),
            ("Fern ceramic", "Twilight nature", Default with { Background = "#B5C5AB", Toolbar = "#BECDB6", Selection = "#C8D4C1", TextColor = "#253522", Accent = "#344D28", Separator = "#7E8C77", Typography = new WorkspaceTypography("Nunito", "Merriweather", "Source Code Pro", "Merriweather", "Source Code Pro") }),
            ("Copper vellum", "Twilight warm", Default with { Background = "#C7B198", Toolbar = "#D0BDA7", Selection = "#D9C9B7", TextColor = "#33261B", Accent = "#5C3D21", Separator = "#8F7D6B", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Marcellus", "Courier New") }),
            ("Wisteria slate", "Twilight violet & rose", Default with { Background = "#63536E", Toolbar = "#564860", Selection = "#4B3F54", TextColor = "#FFFFFF", Accent = "#F0D8FF", Separator = "#8E8296", Typography = new WorkspaceTypography("Lexend", "Cormorant Garamond", "Iosevka", "Spectral", "Iosevka") }),
            ("Alpine manuscript", "Light cool", Default with { Background = "#F5FAFF", Toolbar = "#E6F0F8", Selection = "#D2E2F0", TextColor = "#233549", Accent = "#224D73", Separator = "#788FA4", Typography = new WorkspaceTypography("Figtree", "Roboto Slab", "Cascadia Mono", "Literata", "Cascadia Code") }),
            ("Pear blossom", "Light nature", Default with { Background = "#F8FBEF", Toolbar = "#EEF2DF", Selection = "#DCE7C9", TextColor = "#303924", Accent = "#405D27", Separator = "#8A9679", Typography = new WorkspaceTypography("Karla", "Fraunces", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Porcelain rose", "Light violet & rose", Default with { Background = "#FFF5F6", Toolbar = "#F4E4E9", Selection = "#E6D2DD", TextColor = "#3A2935", Accent = "#733A59", Separator = "#977E8F", Typography = new WorkspaceTypography("Public Sans", "Cormorant Garamond", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Obsidian atlas", "Near black", Default with { Background = "#121719", Toolbar = "#1B2328", Selection = "#2D3941", TextColor = "#EFF7FA", Accent = "#BDE7F1", Separator = "#627983", Typography = new WorkspaceTypography("Bahnschrift", "Barlow", "Geist Mono", "Aptos", "Geist Mono") }),
            ("Pine needle", "Nature", Default with { Background = "#172A1C", Toolbar = "#233A29", Selection = "#344D39", TextColor = "#F0F8E9", Accent = "#D3F3B9", Separator = "#6A866E", Typography = new WorkspaceTypography("Candara", "Bitter", "Fira Mono", "Merriweather", "Fira Code") }),
            ("Blackberry ink", "Violet & rose", Default with { Background = "#251A29", Toolbar = "#35243A", Selection = "#49334F", TextColor = "#FFF1FF", Accent = "#F0C8F7", Separator = "#86698F", Typography = new WorkspaceTypography("Inter", "Crimson Pro", "Iosevka", "Crimson Pro", "Iosevka") }),
            ("Morning tide", "Twilight cool", Default with { Background = "#ADC6CF", Toolbar = "#B9CED5", Selection = "#C4D6DC", TextColor = "#20353C", Accent = "#23515C", Separator = "#7B939A", Typography = new WorkspaceTypography("DM Sans", "Sora", "Monaspace Neon", "DM Sans", "Monaspace Neon") }),
            ("Apricot vellum", "Twilight warm", Default with { Background = "#CDB6A0", Toolbar = "#D5C2B0", Selection = "#DCCBBE", TextColor = "#39291E", Accent = "#653E22", Separator = "#958170", Typography = new WorkspaceTypography("Cabin", "Lora", "Courier Prime", "Lora", "Courier Prime") }),
            ("Lavender chalk", "Twilight violet & rose", Default with { Background = "#C3B9D1", Toolbar = "#CDC4D9", Selection = "#D6CFE0", TextColor = "#32283F", Accent = "#53396F", Separator = "#8B829A", Typography = new WorkspaceTypography("Lexend", "Bodoni MT", "Commit Mono", "Spectral", "Commit Mono") }),
            ("Iron blue dusk", "Twilight cool", Default with { Background = "#485B70", Toolbar = "#3E4F61", Selection = "#354352", TextColor = "#FFFFFF", Accent = "#D6EBFF", Separator = "#7E8C9A", Typography = new WorkspaceTypography("Manrope", "Rajdhani", "JetBrains Mono", "Manrope", "JetBrains Mono") }),
            ("Cypress shadow", "Twilight nature", Default with { Background = "#4A6150", Toolbar = "#405445", Selection = "#37493C", TextColor = "#FFFFFF", Accent = "#DDF5D5", Separator = "#7D9080", Typography = new WorkspaceTypography("Alegreya Sans", "Bree Serif", "Source Code Pro", "Literata", "Source Code Pro") }),
            ("Smoked amber", "Twilight warm", Default with { Background = "#6A5644", Toolbar = "#5C4B3B", Selection = "#504133", TextColor = "#FFFFFF", Accent = "#FFE7BD", Separator = "#938476", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Monaspace Argon", "Georgia", "Monaspace Argon") }),
            ("Ivory astrolabe", "Light neutral", Default with { Background = "#FBFAF4", Toolbar = "#F0EEE4", Selection = "#E2DFD1", TextColor = "#292C32", Accent = "#3C5367", Separator = "#8A8B83", Typography = new WorkspaceTypography("Aptos", "Cambria", "Cascadia Mono", "Literata", "Cascadia Code") }),
            ("Frosted fjord porcelain", "Light cool", Default with { Background = "#F3FAFD", Toolbar = "#E4EFF5", Selection = "#D3E3EC", TextColor = "#263846", Accent = "#254D68", Separator = "#8497A1", Typography = new WorkspaceTypography("Public Sans", "Sora", "Geist Mono", "Public Sans", "Geist Mono") }),
            ("Marigold bookplate", "Light warm", Default with { Background = "#FFF8E6", Toolbar = "#F5EACD", Selection = "#E6D6AD", TextColor = "#382D20", Accent = "#714B20", Separator = "#98886B", Typography = new WorkspaceTypography("Trebuchet MS", "Fraunces", "Courier Prime", "Lora", "Courier Prime") }),
            ("Basalt ledger", "Near black", Default with { Background = "#141619", Toolbar = "#20242A", Selection = "#30363D", TextColor = "#F3F6FA", Accent = "#CEDDF0", Separator = "#6C7785", Typography = new WorkspaceTypography("Bahnschrift", "Barlow", "IBM Plex Mono", "Aptos", "IBM Plex Mono") }),
            ("Verdigris after hours", "Nature", Default with { Background = "#142824", Toolbar = "#203831", Selection = "#314840", TextColor = "#F0FCF8", Accent = "#C4F2DF", Separator = "#66867D", Typography = new WorkspaceTypography("Karla", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Mulberry archive vault", "Violet & rose", Default with { Background = "#271B2C", Toolbar = "#35253C", Selection = "#47324E", TextColor = "#FDF1FF", Accent = "#F0CCFA", Separator = "#826B8A", Typography = new WorkspaceTypography("Lexend", "Crimson Pro", "Iosevka", "Spectral", "Iosevka") }),
            ("Saffron midnight ledger", "Warm", Default with { Background = "#2B2115", Toolbar = "#3A2D1E", Selection = "#4C3B2A", TextColor = "#FFF7E8", Accent = "#F5D7A5", Separator = "#8A7559", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Monaspace Argon", "Georgia", "Monaspace Argon") }),
            ("Abyssal blueprint studio", "Cool", Default with { Background = "#132437", Toolbar = "#1F3449", Selection = "#30445B", TextColor = "#F3FAFF", Accent = "#BFE6FF", Separator = "#657B90", Typography = new WorkspaceTypography("Inter", "Rajdhani", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Pistachio vellum dawn", "Twilight nature", Default with { Background = "#B9C7AC", Toolbar = "#C4D0BA", Selection = "#CED8C5", TextColor = "#26351E", Accent = "#3C5527", Separator = "#859279", Typography = new WorkspaceTypography("Nunito", "Bree Serif", "Source Code Pro", "Merriweather", "Source Code Pro") }),
            ("Dusty petal dawn", "Twilight violet & rose", Default with { Background = "#D0B5C4", Toolbar = "#D9C3CE", Selection = "#E2D0D9", TextColor = "#392A36", Accent = "#663854", Separator = "#978392", Typography = new WorkspaceTypography("Figtree", "Cormorant Garamond", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Blue fog notebook dawn", "Twilight cool", Default with { Background = "#B0C1D3", Toolbar = "#BCCBDB", Selection = "#C8D5E2", TextColor = "#263447", Accent = "#354F6B", Separator = "#8595A7", Typography = new WorkspaceTypography("DM Sans", "Space Grotesk", "Monaspace Neon", "DM Sans", "Monaspace Neon") }),
            ("Rainy graphite dusk", "Twilight neutral", Default with { Background = "#565E66", Toolbar = "#495159", Selection = "#40474F", TextColor = "#FFFFFF", Accent = "#D8EBFF", Separator = "#858D95", Typography = new WorkspaceTypography("Atkinson Hyperlegible", "Manrope", "Commit Mono", "Atkinson Hyperlegible", "Commit Mono") }),
            ("Burnished walnut dusk", "Twilight warm", Default with { Background = "#695745", Toolbar = "#5C4A3A", Selection = "#504133", TextColor = "#FFFFFF", Accent = "#FFE2BB", Separator = "#92816E", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Marcellus", "Courier New") }),
            ("Heather evening desk", "Twilight violet & rose", Default with { Background = "#625470", Toolbar = "#554961", Selection = "#493F54", TextColor = "#FFFFFF", Accent = "#F1DDFF", Separator = "#91839D", Typography = new WorkspaceTypography("Outfit", "Alegreya", "Ubuntu Mono", "Alegreya", "Ubuntu Mono") }),
            ("Opaline sketchbook", "Light neutral", Default with { Background = "#F9F8F1", Toolbar = "#EEECE2", Selection = "#E2DFD1", TextColor = "#292D33", Accent = "#36536A", Separator = "#858782", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Cascadia Mono", "Bitter", "Consolas") }),
            ("Mint theorem paper", "Light nature", Default with { Background = "#F4FCF5", Toolbar = "#E4F1E6", Selection = "#D1E6D4", TextColor = "#25382C", Accent = "#315B42", Separator = "#849B8B", Typography = new WorkspaceTypography("Karla", "Alegreya", "Fira Mono", "Alegreya", "Fira Code") }),
            ("Peach lithograph", "Light warm", Default with { Background = "#FFF6EE", Toolbar = "#F5E5D8", Selection = "#EAD3C0", TextColor = "#382C28", Accent = "#75452A", Separator = "#998271", Typography = new WorkspaceTypography("Cabin", "Fraunces", "Courier Prime", "Lora", "Courier Prime") }),
            ("Carbon sextant", "Near black", Default with { Background = "#10161B", Toolbar = "#1B252D", Selection = "#2E3B46", TextColor = "#F0F7FF", Accent = "#B5DFFC", Separator = "#627684", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "JetBrains Mono", "Aptos", "JetBrains Mono") }),
            ("Deep moss codex", "Nature", Default with { Background = "#142720", Toolbar = "#213A30", Selection = "#304A3E", TextColor = "#F4FFF7", Accent = "#C6F0D0", Separator = "#6B8576", Typography = new WorkspaceTypography("Lato", "Bitter", "IBM Plex Mono", "Literata", "IBM Plex Mono") }),
            ("Claret observatory", "Violet & rose", Default with { Background = "#2A1924", Toolbar = "#392331", Selection = "#4D3445", TextColor = "#FFF1F6", Accent = "#F8C9DF", Separator = "#896A7B", Typography = new WorkspaceTypography("Inter", "Playfair Display", "Iosevka", "Spectral", "Iosevka") }),
            ("Celadon mist dawn", "Twilight nature", Default with { Background = "#B6C8BD", Toolbar = "#C2D1C8", Selection = "#CDDAD1", TextColor = "#26382F", Accent = "#355747", Separator = "#83958A", Typography = new WorkspaceTypography("Nunito", "Bree Serif", "Source Code Pro", "Merriweather", "Source Code Pro") }),
            ("Oatmilk atelier dawn", "Twilight warm", Default with { Background = "#D1C1A9", Toolbar = "#DBD0BE", Selection = "#E4D9C9", TextColor = "#382D20", Accent = "#62401D", Separator = "#978C7B", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Georgia", "Courier New") }),
            ("Glacier lilac dawn", "Twilight violet & rose", Default with { Background = "#C4C2D6", Toolbar = "#D0CDDF", Selection = "#DBDAE7", TextColor = "#343044", Accent = "#4D3C6D", Separator = "#8A879D", Typography = new WorkspaceTypography("Figtree", "Cormorant Garamond", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Stormglass dusk", "Twilight cool", Default with { Background = "#4C5B70", Toolbar = "#414F62", Selection = "#374354", TextColor = "#FFFFFF", Accent = "#D7ECFF", Separator = "#8494A5", Typography = new WorkspaceTypography("Manrope", "Space Grotesk", "Geist Mono", "Manrope", "Geist Mono") }),
            ("Olive press dusk", "Twilight nature", Default with { Background = "#566048", Toolbar = "#4A533D", Selection = "#3F4735", TextColor = "#FFFFFF", Accent = "#E7F5CB", Separator = "#869079", Typography = new WorkspaceTypography("Alegreya Sans", "Rockwell", "Monaspace Neon", "Literata", "Monaspace Neon") }),
            ("Rosewood ink dusk", "Twilight violet & rose", Default with { Background = "#68525D", Toolbar = "#59454F", Selection = "#4D3A44", TextColor = "#FFFFFF", Accent = "#FFE0F0", Separator = "#947F89", Typography = new WorkspaceTypography("Outfit", "Crimson Pro", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Pearlescent bookbinder", "Light neutral", Default with { Background = "#FAF9F5", Toolbar = "#EFEDE5", Selection = "#E0DDD2", TextColor = "#292B30", Accent = "#40556B", Separator = "#86877F", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Cascadia Mono", "Literata", "Cascadia Code") }),
            ("Lemon verbena paper", "Light nature", Default with { Background = "#F8FBEA", Toolbar = "#ECF1D7", Selection = "#DBE5C1", TextColor = "#2B3520", Accent = "#405B22", Separator = "#899678", Typography = new WorkspaceTypography("Karla", "Bree Serif", "IBM Plex Mono", "Merriweather", "IBM Plex Mono") }),
            ("Icy periwinkle folio", "Light cool", Default with { Background = "#F5F8FF", Toolbar = "#E7EDF9", Selection = "#D6E1F3", TextColor = "#2A3448", Accent = "#355381", Separator = "#8291A9", Typography = new WorkspaceTypography("Figtree", "Roboto Slab", "Geist Mono", "Aptos", "Geist Mono") }),
            ("Inkwell meteorite", "Near black", Default with { Background = "#12151B", Toolbar = "#1C222C", Selection = "#303846", TextColor = "#F3F6FF", Accent = "#C2D9FF", Separator = "#69788D", Typography = new WorkspaceTypography("Bahnschrift", "Space Grotesk", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Cedar nocturne", "Warm", Default with { Background = "#281E18", Toolbar = "#38291F", Selection = "#4C392C", TextColor = "#FFF6EC", Accent = "#F7D6B5", Separator = "#8F755F", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Courier Prime", "Georgia", "Courier Prime") }),
            ("Aubergine chronicle", "Violet & rose", Default with { Background = "#25192D", Toolbar = "#352340", Selection = "#463255", TextColor = "#FBF1FF", Accent = "#EBD0FF", Separator = "#806A90", Typography = new WorkspaceTypography("Lexend", "Crimson Pro", "Iosevka", "Spectral", "Iosevka") }),
            ("Seaglass correspondence dawn", "Twilight cool", Default with { Background = "#B8C9CD", Toolbar = "#C5D2D5", Selection = "#D0DCDE", TextColor = "#26373B", Accent = "#30555D", Separator = "#85999C", Typography = new WorkspaceTypography("DM Sans", "Sora", "Monaspace Neon", "DM Sans", "Monaspace Neon") }),
            ("Honeyed linen dawn", "Twilight warm", Default with { Background = "#D0BEA0", Toolbar = "#DACBB5", Selection = "#E5D8C6", TextColor = "#372B1C", Accent = "#61401D", Separator = "#978A75", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Lora", "Courier New") }),
            ("Mauve blueprint dawn", "Twilight violet & rose", Default with { Background = "#C6BDCE", Toolbar = "#D0C8D9", Selection = "#DAD3E2", TextColor = "#342A40", Accent = "#503A68", Separator = "#8E849B", Typography = new WorkspaceTypography("Nunito", "Cormorant Garamond", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Slate monsoon dusk", "Twilight cool", Default with { Background = "#4B5C66", Toolbar = "#40505A", Selection = "#36444E", TextColor = "#FFFFFF", Accent = "#D8F0FF", Separator = "#81929C", Typography = new WorkspaceTypography("Manrope", "Barlow", "Commit Mono", "Manrope", "Commit Mono") }),
            ("Moss lantern dusk", "Twilight nature", Default with { Background = "#52624B", Toolbar = "#46543F", Selection = "#3B4835", TextColor = "#FFFFFF", Accent = "#E7F7D3", Separator = "#819079", Typography = new WorkspaceTypography("Alegreya Sans", "Bitter", "Source Code Pro", "Alegreya", "Source Code Pro") }),
            ("Plum smoke dusk", "Twilight violet & rose", Default with { Background = "#665569", Toolbar = "#59495D", Selection = "#4C3E50", TextColor = "#FFFFFF", Accent = "#F5DFFF", Separator = "#94839A", Typography = new WorkspaceTypography("Outfit", "Fraunces", "Monaspace Argon", "Literata", "Monaspace Argon") }),
            ("Shell ivory atlas", "Light neutral", Default with { Background = "#FAF8F2", Toolbar = "#EEEBE1", Selection = "#E0DCCF", TextColor = "#2C3035", Accent = "#3D5267", Separator = "#89877D", Typography = new WorkspaceTypography("Aptos", "Cambria", "Cascadia Mono", "Literata", "Cascadia Code") }),
            ("Spring quince folio", "Light nature", Default with { Background = "#F7FBEF", Toolbar = "#E9F0DC", Selection = "#D7E5C5", TextColor = "#293524", Accent = "#3D5929", Separator = "#879478", Typography = new WorkspaceTypography("Karla", "Bree Serif", "IBM Plex Mono", "Merriweather", "IBM Plex Mono") }),
            ("Porcelain coral letter", "Light violet & rose", Default with { Background = "#FFF5F3", Toolbar = "#F5E5E4", Selection = "#E9D3D7", TextColor = "#382A30", Accent = "#713D56", Separator = "#9A8088", Typography = new WorkspaceTypography("Cabin", "Fraunces", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Midnight ferrotype", "Near black", Default with { Background = "#11161C", Toolbar = "#1B242E", Selection = "#2E3846", TextColor = "#F2F7FF", Accent = "#C3DBFF", Separator = "#6C798C", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Juniper ink cellar", "Nature", Default with { Background = "#172921", Toolbar = "#223B32", Selection = "#324B3F", TextColor = "#F0FBF4", Accent = "#C8F3D6", Separator = "#688679", Typography = new WorkspaceTypography("Lato", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Cocoa eclipse ledger", "Warm", Default with { Background = "#2A1D17", Toolbar = "#39291F", Selection = "#4C392D", TextColor = "#FFF6ED", Accent = "#F8D9BA", Separator = "#8D745F", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Courier Prime", "Georgia", "Courier Prime") }),
            ("Celestial linen dawn", "Twilight cool", Default with { Background = "#B8C7D9", Toolbar = "#C5D1E1", Selection = "#D1DCE8", TextColor = "#263548", Accent = "#36516E", Separator = "#8796A9", Typography = new WorkspaceTypography("DM Sans", "Sora", "Geist Mono", "DM Sans", "Geist Mono") }),
            ("Rose quartz paper dawn", "Twilight violet & rose", Default with { Background = "#D2BDCA", Toolbar = "#DBC9D4", Selection = "#E4D6DE", TextColor = "#392B38", Accent = "#663E59", Separator = "#988794", Typography = new WorkspaceTypography("Figtree", "Cormorant Garamond", "Iosevka", "Spectral", "Iosevka") }),
            ("Meadow stone dawn", "Twilight nature", Default with { Background = "#BECAB5", Toolbar = "#C9D3C0", Selection = "#D4DECA", TextColor = "#283622", Accent = "#40582D", Separator = "#8A987E", Typography = new WorkspaceTypography("Nunito", "Marcellus", "Source Code Pro", "Literata", "Source Code Pro") }),
            ("Harbor glass dusk", "Twilight cool", Default with { Background = "#4D5C69", Toolbar = "#40505D", Selection = "#35434F", TextColor = "#FFFFFF", Accent = "#D9EFFF", Separator = "#83939F", Typography = new WorkspaceTypography("Manrope", "Space Grotesk", "Monaspace Neon", "Manrope", "Monaspace Neon") }),
            ("Tea olive dusk", "Twilight nature", Default with { Background = "#576149", Toolbar = "#4A543D", Selection = "#3E4734", TextColor = "#FFFFFF", Accent = "#E9F5CE", Separator = "#89947A", Typography = new WorkspaceTypography("Alegreya Sans", "Bitter", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Violet ash dusk", "Twilight violet & rose", Default with { Background = "#66566E", Toolbar = "#584961", Selection = "#4B3E54", TextColor = "#FFFFFF", Accent = "#F1DEFF", Separator = "#95879C", Typography = new WorkspaceTypography("Outfit", "Crimson Pro", "Monaspace Argon", "Literata", "Monaspace Argon") }),
            ("Chalk opal archive", "Light neutral", Default with { Background = "#FAF9F3", Toolbar = "#EFEEE5", Selection = "#E1DED2", TextColor = "#2C3034", Accent = "#3D5369", Separator = "#878981", Typography = new WorkspaceTypography("Aptos", "Cambria", "Cascadia Mono", "Literata", "Cascadia Code") }),
            ("Lemon thyme folio", "Light nature", Default with { Background = "#F7FBEA", Toolbar = "#EAF0D6", Selection = "#D9E5BD", TextColor = "#2C3621", Accent = "#405A25", Separator = "#899577", Typography = new WorkspaceTypography("Karla", "Bree Serif", "IBM Plex Mono", "Merriweather", "IBM Plex Mono") }),
            ("Bluebell porcelain letter", "Light cool", Default with { Background = "#F5F8FE", Toolbar = "#E7EEF8", Selection = "#D5E1F0", TextColor = "#273649", Accent = "#345476", Separator = "#8495A6", Typography = new WorkspaceTypography("Figtree", "Roboto Slab", "Geist Mono", "Aptos", "Geist Mono") }),
            ("Nightfall compass", "Near black", Default with { Background = "#11171C", Toolbar = "#1D252E", Selection = "#2F3944", TextColor = "#F1F7FF", Accent = "#C1DFFF", Separator = "#687B8A", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Forest peat ledger", "Nature", Default with { Background = "#192A22", Toolbar = "#233B30", Selection = "#344B3D", TextColor = "#F1FAEF", Accent = "#D0F0C8", Separator = "#70866F", Typography = new WorkspaceTypography("Lato", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Damson velvet archive", "Violet & rose", Default with { Background = "#281B2D", Toolbar = "#38263E", Selection = "#4A3451", TextColor = "#FEF1FF", Accent = "#F2D0F9", Separator = "#876C8D", Typography = new WorkspaceTypography("Lexend", "Crimson Pro", "Iosevka", "Spectral", "Iosevka") }),
            ("Silver reed dawn", "Twilight cool", Default with { Background = "#B8C8CE", Toolbar = "#C4D2D6", Selection = "#D0DCDF", TextColor = "#26373D", Accent = "#30545D", Separator = "#85989F", Typography = new WorkspaceTypography("DM Sans", "Sora", "Monaspace Neon", "DM Sans", "Monaspace Neon") }),
            ("Buttercream clay dawn", "Twilight warm", Default with { Background = "#CFBFA7", Toolbar = "#D9CBB7", Selection = "#E4D9C8", TextColor = "#392D20", Accent = "#63421F", Separator = "#978A78", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Georgia", "Courier New") }),
            ("Iris paperstone dawn", "Twilight violet & rose", Default with { Background = "#C7BED2", Toolbar = "#D1C9DC", Selection = "#DBD4E4", TextColor = "#342B42", Accent = "#523C6C", Separator = "#91869F", Typography = new WorkspaceTypography("Nunito", "Cormorant Garamond", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Rainfall harbor dusk", "Twilight cool", Default with { Background = "#4A5D6A", Toolbar = "#40515D", Selection = "#354550", TextColor = "#FFFFFF", Accent = "#D8F1FF", Separator = "#8195A1", Typography = new WorkspaceTypography("Manrope", "Space Grotesk", "Geist Mono", "Manrope", "Geist Mono") }),
            ("Green tea slate dusk", "Twilight nature", Default with { Background = "#52614D", Toolbar = "#46543F", Selection = "#3B4736", TextColor = "#FFFFFF", Accent = "#E8F6D4", Separator = "#82927A", Typography = new WorkspaceTypography("Alegreya Sans", "Bitter", "Source Code Pro", "Alegreya", "Source Code Pro") }),
            ("Mulled plum dusk", "Twilight violet & rose", Default with { Background = "#665469", Toolbar = "#59485C", Selection = "#4D3E50", TextColor = "#FFFFFF", Accent = "#F4DFFF", Separator = "#948399", Typography = new WorkspaceTypography("Outfit", "Fraunces", "Monaspace Argon", "Literata", "Monaspace Argon") }),
            ("Milkglass compass", "Light neutral", Default with { Background = "#FAF9F2", Toolbar = "#EFEDE2", Selection = "#E0DDD0", TextColor = "#2B3037", Accent = "#3C526B", Separator = "#87887E", Typography = new WorkspaceTypography("Aptos", "Cambria", "Cascadia Mono", "Literata", "Cascadia Code") }),
            ("Citrus fern paper", "Light nature", Default with { Background = "#F7FBE9", Toolbar = "#EAF1D5", Selection = "#D9E6BE", TextColor = "#2C3622", Accent = "#405A26", Separator = "#899578", Typography = new WorkspaceTypography("Karla", "Bree Serif", "IBM Plex Mono", "Merriweather", "IBM Plex Mono") }),
            ("Petal ivory stationery", "Light violet & rose", Default with { Background = "#FFF5F8", Toolbar = "#F4E5ED", Selection = "#E7D2E0", TextColor = "#392B36", Accent = "#713C5D", Separator = "#977F8F", Typography = new WorkspaceTypography("Cabin", "Fraunces", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Nocturnal cartography", "Near black", Default with { Background = "#12171D", Toolbar = "#1E262F", Selection = "#303B47", TextColor = "#F1F7FF", Accent = "#C2DEFF", Separator = "#6A7C8C", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Spruce ink archive", "Nature", Default with { Background = "#182A23", Toolbar = "#243B31", Selection = "#354C3F", TextColor = "#F2FBF0", Accent = "#CEF1CB", Separator = "#718770", Typography = new WorkspaceTypography("Lato", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Garnet ink library", "Violet & rose", Default with { Background = "#291C2D", Toolbar = "#39263F", Selection = "#4B3452", TextColor = "#FFF2FF", Accent = "#F2D0FA", Separator = "#876D8E", Typography = new WorkspaceTypography("Lexend", "Crimson Pro", "Iosevka", "Spectral", "Iosevka") }),
            ("Cobalt mist folio dawn", "Twilight cool", Default with { Background = "#BAC9DA", Toolbar = "#C7D3E2", Selection = "#D2DDE9", TextColor = "#253548", Accent = "#36516F", Separator = "#8997AA", Typography = new WorkspaceTypography("DM Sans", "Sora", "Geist Mono", "DM Sans", "Geist Mono") }),
            ("Vanilla clay dawn", "Twilight warm", Default with { Background = "#D0C0A8", Toolbar = "#DACCB8", Selection = "#E5DAC9", TextColor = "#382D21", Accent = "#62421F", Separator = "#988B79", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Georgia", "Courier New") }),
            ("Orchid mineral dawn", "Twilight violet & rose", Default with { Background = "#C8BFD3", Toolbar = "#D2CADC", Selection = "#DCD5E5", TextColor = "#342B43", Accent = "#523C6D", Separator = "#9287A0", Typography = new WorkspaceTypography("Nunito", "Cormorant Garamond", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Fjord slate dusk", "Twilight cool", Default with { Background = "#4B5E6B", Toolbar = "#41525E", Selection = "#364651", TextColor = "#FFFFFF", Accent = "#D8F1FF", Separator = "#8296A2", Typography = new WorkspaceTypography("Manrope", "Space Grotesk", "Monaspace Neon", "Manrope", "Monaspace Neon") }),
            ("Bramble leaf dusk", "Twilight nature", Default with { Background = "#53624E", Toolbar = "#475540", Selection = "#3C4837", TextColor = "#FFFFFF", Accent = "#E8F6D4", Separator = "#83937B", Typography = new WorkspaceTypography("Alegreya Sans", "Bitter", "Source Code Pro", "Alegreya", "Source Code Pro") }),
            ("Mulberry fog dusk", "Twilight violet & rose", Default with { Background = "#67556A", Toolbar = "#5A495D", Selection = "#4E3F51", TextColor = "#FFFFFF", Accent = "#F4DFFF", Separator = "#95849A", Typography = new WorkspaceTypography("Outfit", "Fraunces", "Monaspace Argon", "Literata", "Monaspace Argon") }),
            ("Pearl circuit paper", "Light cool", Default with { Background = "#F3FAFF", Toolbar = "#E1EEF6", Selection = "#D0E1ED", TextColor = "#24364B", Accent = "#254C70", Separator = "#8093A2", Typography = new WorkspaceTypography("Aptos", "Roboto Slab", "Cascadia Mono", "Literata", "Cascadia Code") }),
            ("Lemon custard manuscript", "Light warm", Default with { Background = "#FFF9E6", Toolbar = "#F4EACB", Selection = "#E6D6AB", TextColor = "#352B1B", Accent = "#664419", Separator = "#95856B", Typography = new WorkspaceTypography("Trebuchet MS", "Fraunces", "Courier Prime", "Lora", "Courier Prime") }),
            ("Snowdrop herbarium", "Light nature", Default with { Background = "#F5FBF2", Toolbar = "#E7F0E0", Selection = "#D6E4CB", TextColor = "#29372A", Accent = "#385A31", Separator = "#859581", Typography = new WorkspaceTypography("Karla", "Bree Serif", "IBM Plex Mono", "Merriweather", "IBM Plex Mono") }),
            ("Abyssal viridian", "Near black", Default with { Background = "#101B1B", Toolbar = "#1B2B2A", Selection = "#2A3C39", TextColor = "#EFFBF5", Accent = "#BAF1D9", Separator = "#68837B", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Crimson charcoal press", "Warm", Default with { Background = "#2D1A1B", Toolbar = "#3C2527", Selection = "#503337", TextColor = "#FFF2ED", Accent = "#FFCBC0", Separator = "#906F70", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Ultramarine eclipse", "Cool", Default with { Background = "#191E3B", Toolbar = "#252B49", Selection = "#343C5D", TextColor = "#F4F6FF", Accent = "#C9D9FF", Separator = "#717D9A", Typography = new WorkspaceTypography("Inter", "Space Grotesk", "Geist Mono", "Inter", "Geist Mono") }),
            ("Glazed terracotta dawn", "Twilight warm", Default with { Background = "#C6AC9E", Toolbar = "#D2BBAD", Selection = "#DDCABD", TextColor = "#38271F", Accent = "#5E3825", Separator = "#987E70", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Monaspace Argon", "Lora", "Monaspace Argon") }),
            ("Eucalyptus clay dawn", "Twilight nature", Default with { Background = "#B4C4BE", Toolbar = "#C1D0C8", Selection = "#CCD9D1", TextColor = "#24362E", Accent = "#345447", Separator = "#81968A", Typography = new WorkspaceTypography("Nunito", "Alegreya", "Source Code Pro", "Alegreya", "Source Code Pro") }),
            ("Amethyst frost dawn", "Twilight violet & rose", Default with { Background = "#BFC4D5", Toolbar = "#CBD0E0", Selection = "#D7DBE9", TextColor = "#303344", Accent = "#453D68", Separator = "#898DA1", Typography = new WorkspaceTypography("Figtree", "Cormorant Garamond", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Copper rain dusk", "Twilight warm", Default with { Background = "#69534B", Toolbar = "#5A4640", Selection = "#4D3B35", TextColor = "#FFFFFF", Accent = "#FFE1CB", Separator = "#927E77", Typography = new WorkspaceTypography("Manrope", "Bitter", "Commit Mono", "Manrope", "Commit Mono") }),
            ("Storm lavender dusk", "Twilight violet & rose", Default with { Background = "#59566D", Toolbar = "#4D495F", Selection = "#413D53", TextColor = "#FFFFFF", Accent = "#E5E1FF", Separator = "#89859D", Typography = new WorkspaceTypography("Outfit", "Crimson Pro", "Iosevka", "Literata", "Iosevka") }),
            ("Deep tidal dusk", "Twilight cool", Default with { Background = "#425D62", Toolbar = "#384F54", Selection = "#304449", TextColor = "#FFFFFF", Accent = "#D1FAF9", Separator = "#789396", Typography = new WorkspaceTypography("DM Sans", "Sora", "Monaspace Neon", "DM Sans", "Monaspace Neon") }),
            ("Lemon ice stationery", "Light warm", Default with { Background = "#FFFAE8", Toolbar = "#F4EED2", Selection = "#E7DDB8", TextColor = "#332C1D", Accent = "#674913", Separator = "#938764", Typography = new WorkspaceTypography("Candara", "Georgia", "Cascadia Mono", "Lora", "Cascadia Code") }),
            ("Arctic lilac paper", "Light violet & rose", Default with { Background = "#F9F8FF", Toolbar = "#ECE9F8", Selection = "#DED9ED", TextColor = "#302940", Accent = "#554171", Separator = "#9289A1", Typography = new WorkspaceTypography("Public Sans", "Marcellus", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Eucalyptus white porcelain", "Light nature", Default with { Background = "#F2FBF6", Toolbar = "#E1F1E8", Selection = "#CFE5D9", TextColor = "#26372F", Accent = "#285C47", Separator = "#809A8C", Typography = new WorkspaceTypography("Karla", "Bree Serif", "IBM Plex Mono", "Merriweather", "IBM Plex Mono") }),
            ("Graphite aurora", "Near black", Default with { Background = "#111418", Toolbar = "#1F252D", Selection = "#303A45", TextColor = "#F2F7FF", Accent = "#A9E3FF", Separator = "#6F8294", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Burnt cherry velvet", "Warm", Default with { Background = "#2D161D", Toolbar = "#3E222B", Selection = "#512F3B", TextColor = "#FFF1F5", Accent = "#FFC3CF", Separator = "#906A78", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Deep jade observatory", "Nature", Default with { Background = "#12291E", Toolbar = "#1C392B", Selection = "#2A4B39", TextColor = "#F0FFF5", Accent = "#BDF3D5", Separator = "#688575", Typography = new WorkspaceTypography("Lato", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Wheatfield parchment dawn", "Twilight warm", Default with { Background = "#D7C6A2", Toolbar = "#E0D1B6", Selection = "#E8DCC8", TextColor = "#352B1C", Accent = "#654319", Separator = "#998C75", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Monaspace Argon", "Literata", "Monaspace Argon") }),
            ("Beryl fog dawn", "Twilight cool", Default with { Background = "#B2C9C7", Toolbar = "#C1D4D1", Selection = "#CDDDD9", TextColor = "#263B39", Accent = "#28544F", Separator = "#819B96", Typography = new WorkspaceTypography("DM Sans", "Sora", "Geist Mono", "DM Sans", "Geist Mono") }),
            ("Rosewater quartz dawn", "Twilight violet & rose", Default with { Background = "#D4BEC9", Toolbar = "#DDCAD5", Selection = "#E6D7DF", TextColor = "#392A38", Accent = "#653D59", Separator = "#9B8594", Typography = new WorkspaceTypography("Figtree", "Cormorant Garamond", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Petrol rain dusk", "Twilight cool", Default with { Background = "#3F5C67", Toolbar = "#354D58", Selection = "#2C414B", TextColor = "#FFFFFF", Accent = "#D0F4FF", Separator = "#79939E", Typography = new WorkspaceTypography("Manrope", "Space Grotesk", "Monaspace Neon", "Manrope", "Monaspace Neon") }),
            ("Chestnut paper dusk", "Twilight warm", Default with { Background = "#695646", Toolbar = "#5B4939", Selection = "#4E3D30", TextColor = "#FFFFFF", Accent = "#FFE4C2", Separator = "#938170", Typography = new WorkspaceTypography("Alegreya Sans", "Bitter", "Source Code Pro", "Alegreya", "Source Code Pro") }),
            ("Indigo heather dusk", "Twilight violet & rose", Default with { Background = "#555570", Toolbar = "#494961", Selection = "#3F3F54", TextColor = "#FFFFFF", Accent = "#E5DCFF", Separator = "#85859E", Typography = new WorkspaceTypography("Outfit", "Fraunces", "Commit Mono", "Literata", "Commit Mono") }),
            ("Porcelain sundial", "Light neutral", Default with { Background = "#FCFAF5", Toolbar = "#F0EDE3", Selection = "#E1DCD0", TextColor = "#293039", Accent = "#3B5068", Separator = "#88877D", Typography = new WorkspaceTypography("Aptos", "Cambria", "Cascadia Mono", "Literata", "Cascadia Code") }),
            ("Iced apricot folio", "Light warm", Default with { Background = "#FFF7EC", Toolbar = "#F5E8D7", Selection = "#E8D6BC", TextColor = "#372B21", Accent = "#70451F", Separator = "#97856F", Typography = new WorkspaceTypography("Cabin", "Fraunces", "Courier Prime", "Lora", "Courier Prime") }),
            ("Frosted mint bookplate", "Light nature", Default with { Background = "#F2FBF4", Toolbar = "#E3F1E5", Selection = "#D1E6D4", TextColor = "#26382D", Accent = "#30583F", Separator = "#829888", Typography = new WorkspaceTypography("Karla", "Bree Serif", "IBM Plex Mono", "Merriweather", "IBM Plex Mono") }),
            ("Obsidian star chart", "Near black", Default with { Background = "#10141B", Toolbar = "#1C242F", Selection = "#303947", TextColor = "#F3F6FF", Accent = "#BDDFFF", Separator = "#68798D", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Cranberry furnace", "Warm", Default with { Background = "#2C181C", Toolbar = "#3D242A", Selection = "#513139", TextColor = "#FFF2F4", Accent = "#FFCED8", Separator = "#906E78", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Cypress moon archive", "Nature", Default with { Background = "#15291F", Toolbar = "#213B2D", Selection = "#314C3A", TextColor = "#F1FFF5", Accent = "#C8F3D3", Separator = "#698575", Typography = new WorkspaceTypography("Lato", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Pewter blue vellum dawn", "Twilight cool", Default with { Background = "#BBC9D9", Toolbar = "#C7D3E2", Selection = "#D3DDE9", TextColor = "#263547", Accent = "#36516D", Separator = "#8997A8", Typography = new WorkspaceTypography("DM Sans", "Sora", "Geist Mono", "DM Sans", "Geist Mono") }),
            ("Golden oat manuscript dawn", "Twilight warm", Default with { Background = "#D5C4A6", Toolbar = "#DED1B8", Selection = "#E7DCC9", TextColor = "#372C1D", Accent = "#63421E", Separator = "#988A74", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Monaspace Argon", "Literata", "Monaspace Argon") }),
            ("Lilac shell dawn", "Twilight violet & rose", Default with { Background = "#CBC0D6", Toolbar = "#D4CCE0", Selection = "#DED6E8", TextColor = "#352C42", Accent = "#533C6C", Separator = "#9487A1", Typography = new WorkspaceTypography("Figtree", "Cormorant Garamond", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Atlantic iron dusk", "Twilight cool", Default with { Background = "#465C6D", Toolbar = "#3B4E5D", Selection = "#324452", TextColor = "#FFFFFF", Accent = "#D5EDFF", Separator = "#7F92A1", Typography = new WorkspaceTypography("Manrope", "Space Grotesk", "Monaspace Neon", "Manrope", "Monaspace Neon") }),
            ("Cedar moss dusk", "Twilight nature", Default with { Background = "#53634C", Toolbar = "#47553F", Selection = "#3B4834", TextColor = "#FFFFFF", Accent = "#E6F7D1", Separator = "#83937A", Typography = new WorkspaceTypography("Alegreya Sans", "Bitter", "Source Code Pro", "Alegreya", "Source Code Pro") }),
            ("Damson twilight glass", "Twilight violet & rose", Default with { Background = "#65546B", Toolbar = "#58475D", Selection = "#4B3D52", TextColor = "#FFFFFF", Accent = "#F2DEFF", Separator = "#93839B", Typography = new WorkspaceTypography("Outfit", "Crimson Pro", "Commit Mono", "Literata", "Commit Mono") }),
            ("Cloud porcelain index", "Light cool", Default with { Background = "#F5FAFE", Toolbar = "#E6EFF7", Selection = "#D4E2EF", TextColor = "#28374B", Accent = "#2B5075", Separator = "#8396A7", Typography = new WorkspaceTypography("Aptos", "Roboto Slab", "Cascadia Mono", "Literata", "Cascadia Code") }),
            ("Honeydew paper garden", "Light nature", Default with { Background = "#F6FBEF", Toolbar = "#E8F1DF", Selection = "#D7E6CB", TextColor = "#29382A", Accent = "#395C32", Separator = "#859581", Typography = new WorkspaceTypography("Karla", "Bree Serif", "IBM Plex Mono", "Merriweather", "IBM Plex Mono") }),
            ("Rose alabaster folio", "Light violet & rose", Default with { Background = "#FFF6F9", Toolbar = "#F5E8EF", Selection = "#E7D6E1", TextColor = "#392B37", Accent = "#713D60", Separator = "#99818F", Typography = new WorkspaceTypography("Figtree", "Fraunces", "Victor Mono", "Spectral", "Victor Mono") }),
            ("Midnight cobalt atlas", "Cool", Default with { Background = "#141D32", Toolbar = "#202A41", Selection = "#303D56", TextColor = "#F1F6FF", Accent = "#C6DEFF", Separator = "#70829E", Typography = new WorkspaceTypography("Inter", "Rajdhani", "JetBrains Mono", "Inter", "JetBrains Mono") }),
            ("Blackened amber library", "Warm", Default with { Background = "#291D13", Toolbar = "#382A1D", Selection = "#4B392B", TextColor = "#FFF8EC", Accent = "#F6D7AE", Separator = "#8D775F", Typography = new WorkspaceTypography("Cabin", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Viridian night vault", "Nature", Default with { Background = "#12271F", Toolbar = "#1E382D", Selection = "#2D493B", TextColor = "#F0FFF6", Accent = "#C5F2D7", Separator = "#6A8577", Typography = new WorkspaceTypography("Lato", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Glacial parchment dawn", "Twilight cool", Default with { Background = "#B9CADB", Toolbar = "#C6D3E2", Selection = "#D2DDE9", TextColor = "#26364A", Accent = "#36516D", Separator = "#8998AA", Typography = new WorkspaceTypography("DM Sans", "Sora", "Geist Mono", "DM Sans", "Geist Mono") }),
            ("Apricot stone dawn", "Twilight warm", Default with { Background = "#D2BEAA", Toolbar = "#DCCBB9", Selection = "#E6DACB", TextColor = "#382C23", Accent = "#634222", Separator = "#988B7A", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Monaspace Argon", "Literata", "Monaspace Argon") }),
            ("Wisteria clay dawn", "Twilight violet & rose", Default with { Background = "#C9C0D5", Toolbar = "#D3CBDF", Selection = "#DDD6E6", TextColor = "#352C43", Accent = "#533D6D", Separator = "#9387A0", Typography = new WorkspaceTypography("Nunito", "Cormorant Garamond", "Iosevka", "Spectral", "Iosevka") }),
            ("Deep ocean slate dusk", "Twilight cool", Default with { Background = "#465D69", Toolbar = "#3B505B", Selection = "#33454F", TextColor = "#FFFFFF", Accent = "#D5F1FF", Separator = "#8096A0", Typography = new WorkspaceTypography("Manrope", "Space Grotesk", "Monaspace Neon", "Manrope", "Monaspace Neon") }),
            ("Olive charcoal dusk", "Twilight nature", Default with { Background = "#535F49", Toolbar = "#47533D", Selection = "#3C4634", TextColor = "#FFFFFF", Accent = "#E9F7D3", Separator = "#839079", Typography = new WorkspaceTypography("Alegreya Sans", "Bitter", "Source Code Pro", "Alegreya", "Source Code Pro") }),
            ("Heather smoke glass dusk", "Twilight violet & rose", Default with { Background = "#64546C", Toolbar = "#57475E", Selection = "#4B3D53", TextColor = "#FFFFFF", Accent = "#F2DFFF", Separator = "#94839D", Typography = new WorkspaceTypography("Outfit", "Crimson Pro", "Commit Mono", "Literata", "Commit Mono") }),
            ("Electric blueprint paper", "Light cool", Default with { Background = "#EFFAFF", Toolbar = "#D8F0FC", Selection = "#C0E4F7", TextColor = "#142C48", Accent = "#004C86", Separator = "#7698B0", Typography = new WorkspaceTypography("Segoe UI Variable", "Bahnschrift", "Cascadia Code", "Aptos", "Cascadia Mono") }),
            ("Saffron botanical plate", "Light warm", Default with { Background = "#FFF9D9", Toolbar = "#F7EBC0", Selection = "#EBD99A", TextColor = "#342913", Accent = "#684214", Separator = "#A08A54", Typography = new WorkspaceTypography("Garamond", "Bodoni MT", "Courier New", "Garamond", "Courier New") }),
            ("Bubblegum carbon copy", "Light violet & rose", Default with { Background = "#FFF2FA", Toolbar = "#F9DFF1", Selection = "#F0CBE4", TextColor = "#392237", Accent = "#70245E", Separator = "#A67D99", Typography = new WorkspaceTypography("Century Gothic", "Cooper Black", "Consolas", "Century Gothic", "Consolas") }),
            ("Phosphor submarine", "Near black", Default with { Background = "#091413", Toolbar = "#112522", Selection = "#1B3933", TextColor = "#E1FFEB", Accent = "#76FFBD", Separator = "#417E6B", Typography = new WorkspaceTypography("Bahnschrift", "Agency FB", "Cascadia Mono", "Segoe UI", "Cascadia Mono") }),
            ("Ember forge", "Warm", Default with { Background = "#281309", Toolbar = "#3C2014", Selection = "#4C2C1D", TextColor = "#FFF3DE", Accent = "#FFBF75", Separator = "#9D6546", Typography = new WorkspaceTypography("Franklin Gothic Medium", "Rockwell", "Ubuntu Mono", "Georgia", "Ubuntu Mono") }),
            ("Royal ultraviolet", "Violet & rose", Default with { Background = "#1A123A", Toolbar = "#281A50", Selection = "#38266A", TextColor = "#F6F1FF", Accent = "#E2C4FF", Separator = "#7861AD", Typography = new WorkspaceTypography("Trebuchet MS", "Palatino Linotype", "JetBrains Mono", "Palatino Linotype", "JetBrains Mono") }),
            ("Lagoon ceramic dawn", "Twilight cool", Default with { Background = "#A7C8C4", Toolbar = "#B5D4CE", Selection = "#C5E0D9", TextColor = "#193732", Accent = "#164D40", Separator = "#73998D", Typography = new WorkspaceTypography("Candara", "Georgia", "Fira Code", "Candara", "Fira Code") }),
            ("Paprika suede dawn", "Twilight warm", Default with { Background = "#D6AC8E", Toolbar = "#E1BDA3", Selection = "#EAD0BA", TextColor = "#42251A", Accent = "#652C14", Separator = "#A27B65", Typography = new WorkspaceTypography("Corbel", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Periwinkle drafting dawn", "Twilight violet & rose", Default with { Background = "#B2B9D9", Toolbar = "#C1C8E4", Selection = "#D1D5ED", TextColor = "#252A48", Accent = "#343978", Separator = "#7F87B0", Typography = new WorkspaceTypography("Lexend", "Century Schoolbook", "Victor Mono", "Lexend", "Victor Mono") }),
            ("Storm signal dusk", "Twilight cool", Default with { Background = "#3C5C78", Toolbar = "#334E66", Selection = "#2B4256", TextColor = "#FFFFFF", Accent = "#CCEEFF", Separator = "#7B98B3", Typography = new WorkspaceTypography("Roboto Condensed", "DIN Alternate", "Source Code Pro", "Roboto", "Source Code Pro") }),
            ("Olive military canvas dusk", "Twilight nature", Default with { Background = "#575D39", Toolbar = "#4B5131", Selection = "#3D4428", TextColor = "#FFFFFF", Accent = "#F5F3B3", Separator = "#8F9470", Typography = new WorkspaceTypography("Arial Narrow", "Cambria", "IBM Plex Mono", "Cambria", "IBM Plex Mono") }),
            ("Mulberry opera dusk", "Twilight violet & rose", Default with { Background = "#6B455F", Toolbar = "#59384F", Selection = "#4B2E42", TextColor = "#FFFFFF", Accent = "#FFE0F2", Separator = "#A17E96", Typography = new WorkspaceTypography("Optima", "Playfair Display", "Iosevka", "Garamond", "Iosevka") }),
            ("Aquamarine laboratory", "Light cool", Default with { Background = "#E9FFF9", Toolbar = "#D5F5ED", Selection = "#B9E9DC", TextColor = "#14352E", Accent = "#005A47", Separator = "#70A697", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Fira Mono", "Verdana", "Fira Mono") }),
            ("Peach sherbet ledger", "Light warm", Default with { Background = "#FFF1E7", Toolbar = "#FCE4D1", Selection = "#F4CDAF", TextColor = "#42291D", Accent = "#803900", Separator = "#B68D70", Typography = new WorkspaceTypography("Aptos", "Bree Serif", "Comic Mono", "Lora", "Consolas") }),
            ("Polar monochrome", "Light neutral", Default with { Background = "#FAFAFA", Toolbar = "#E9E9E9", Selection = "#D8D8D8", TextColor = "#171717", Accent = "#393939", Separator = "#929292", Typography = new WorkspaceTypography("Arial", "Times New Roman", "Courier New", "Arial", "Courier New") }),
            ("Neon amethyst cave", "Violet & rose", Default with { Background = "#1D0E2E", Toolbar = "#29153F", Selection = "#3F2457", TextColor = "#FFF2FF", Accent = "#F5AFFF", Separator = "#875D9D", Typography = new WorkspaceTypography("Exo 2", "Space Grotesk", "Monaspace Neon", "Exo 2", "Monaspace Neon") }),
            ("Oxide red terminal", "Warm", Default with { Background = "#280F15", Toolbar = "#3B1B21", Selection = "#50272D", TextColor = "#FFF4EB", Accent = "#FFBAA5", Separator = "#9C6670", Typography = new WorkspaceTypography("IBM Plex Sans Condensed", "Rockwell", "Cascadia Code", "IBM Plex Sans", "Cascadia Code") }),
            ("Deep sea sonar", "Cool", Default with { Background = "#081726", Toolbar = "#112738", Selection = "#1D3B4C", TextColor = "#E7F9FF", Accent = "#86EFFF", Separator = "#4D8294", Typography = new WorkspaceTypography("Rajdhani", "Bahnschrift", "JetBrains Mono", "Segoe UI", "JetBrains Mono") }),
            ("Pistachio milk dawn", "Twilight nature", Default with { Background = "#B8C78F", Toolbar = "#C8D4A7", Selection = "#D9E1BE", TextColor = "#263314", Accent = "#3A4C13", Separator = "#87935E", Typography = new WorkspaceTypography("Trebuchet MS", "Georgia", "Source Code Pro", "Georgia", "Source Code Pro") }),
            ("Dusty rose suede dawn", "Twilight violet & rose", Default with { Background = "#CBA6B7", Toolbar = "#D9B8C7", Selection = "#E5CCD7", TextColor = "#3D2334", Accent = "#69264E", Separator = "#987487", Typography = new WorkspaceTypography("Quicksand", "Bodoni MT", "Victor Mono", "Quicksand", "Victor Mono") }),
            ("Concrete newsprint dawn", "Twilight neutral", Default with { Background = "#BDBDBD", Toolbar = "#CACACA", Selection = "#D8D8D8", TextColor = "#202020", Accent = "#414141", Separator = "#858585", Typography = new WorkspaceTypography("Tahoma", "Franklin Gothic Medium", "Courier Prime", "Tahoma", "Courier Prime") }),
            ("Vintage navy dusk", "Twilight cool", Default with { Background = "#40536D", Toolbar = "#35455B", Selection = "#2D3B4D", TextColor = "#FFFFFF", Accent = "#E1E7FF", Separator = "#7D90AA", Typography = new WorkspaceTypography("Gill Sans MT", "Cambria", "Geist Mono", "Gill Sans MT", "Geist Mono") }),
            ("Tobacco library dusk", "Twilight warm", Default with { Background = "#69513B", Toolbar = "#5A4532", Selection = "#4B392A", TextColor = "#FFFFFF", Accent = "#FFE7B4", Separator = "#99836B", Typography = new WorkspaceTypography("Garamond", "Cinzel", "IBM Plex Mono", "Garamond", "IBM Plex Mono") }),
            ("Juniper storm dusk", "Twilight nature", Default with { Background = "#3E5E52", Toolbar = "#354F45", Selection = "#2C433A", TextColor = "#FFFFFF", Accent = "#CCFFE3", Separator = "#769589", Typography = new WorkspaceTypography("Nunito Sans", "Merriweather", "Commit Mono", "Nunito Sans", "Commit Mono") }),
            ("Highland cream print", "Light warm", Default with { Background = "#FFFAF0", Toolbar = "#F0E8D8", Selection = "#E1D5BF", TextColor = "#30281B", Accent = "#66441F", Separator = "#9B8D76", Typography = new WorkspaceTypography("Georgia", "Book Antiqua", "Courier New", "Georgia", "Courier New") }),
            ("Ice mint terminal", "Light cool", Default with { Background = "#EDFFFC", Toolbar = "#D2F5EF", Selection = "#BBE9DF", TextColor = "#12372F", Accent = "#00544D", Separator = "#72A89B", Typography = new WorkspaceTypography("Consolas", "Bahnschrift", "Cascadia Code", "Segoe UI", "Cascadia Code") }),
            ("Lilac candy wrapper", "Light violet & rose", Default with { Background = "#FAF0FF", Toolbar = "#EEDCF9", Selection = "#DDC5ED", TextColor = "#321F46", Accent = "#61267D", Separator = "#A18AB0", Typography = new WorkspaceTypography("Quicksand", "Cooper Black", "Victor Mono", "Quicksand", "Victor Mono") }),
            ("Black gold instrument", "Near black", Default with { Background = "#11100D", Toolbar = "#211E17", Selection = "#363023", TextColor = "#FFF8E1", Accent = "#FFE18A", Separator = "#827651", Typography = new WorkspaceTypography("DIN Alternate", "Cinzel", "IBM Plex Mono", "Aptos", "IBM Plex Mono") }),
            ("Midnight raspberry neon", "Violet & rose", Default with { Background = "#240B20", Toolbar = "#38152E", Selection = "#51233F", TextColor = "#FFF1F8", Accent = "#FFADD9", Separator = "#995F82", Typography = new WorkspaceTypography("Exo 2", "Space Grotesk", "Monaspace Neon", "Inter", "Monaspace Neon") }),
            ("Glacier navy terminal", "Cool", Default with { Background = "#0D142B", Toolbar = "#172541", Selection = "#233758", TextColor = "#EAF5FF", Accent = "#B5DFFF", Separator = "#607B9E", Typography = new WorkspaceTypography("Rajdhani", "Agency FB", "JetBrains Mono", "Verdana", "JetBrains Mono") }),
            ("Wasabi ceramic dawn", "Twilight nature", Default with { Background = "#B8C68C", Toolbar = "#C9D4A4", Selection = "#D9E0B8", TextColor = "#263219", Accent = "#394B16", Separator = "#88945F", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Source Code Pro", "Georgia", "Source Code Pro") }),
            ("Terracotta mural dawn", "Twilight warm", Default with { Background = "#D4AD9D", Toolbar = "#E0C0B3", Selection = "#EBD1C7", TextColor = "#43271F", Accent = "#6B311E", Separator = "#A17E72", Typography = new WorkspaceTypography("Gill Sans MT", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Powder blue lithograph dawn", "Twilight cool", Default with { Background = "#AFC3DF", Toolbar = "#BFD0E8", Selection = "#D0DDEF", TextColor = "#21334B", Accent = "#294D77", Separator = "#8095B1", Typography = new WorkspaceTypography("Tahoma", "Century Schoolbook", "Geist Mono", "Tahoma", "Geist Mono") }),
            ("Cobalt evening signal", "Twilight cool", Default with { Background = "#405278", Toolbar = "#344563", Selection = "#2C3B54", TextColor = "#FFFFFF", Accent = "#D6E6FF", Separator = "#7B8BAC", Typography = new WorkspaceTypography("Roboto Condensed", "Oswald", "Cascadia Mono", "Roboto", "Cascadia Mono") }),
            ("Burgundy velvet dusk", "Twilight violet & rose", Default with { Background = "#6F4353", Toolbar = "#5D3846", Selection = "#4E2F3B", TextColor = "#FFFFFF", Accent = "#FFDCE6", Separator = "#A17D8A", Typography = new WorkspaceTypography("Optima", "Playfair Display", "Iosevka", "Garamond", "Iosevka") }),
            ("Lichen bronze dusk", "Twilight nature", Default with { Background = "#5C5D3C", Toolbar = "#4E4F33", Selection = "#42442C", TextColor = "#FFFFFF", Accent = "#F0F5BB", Separator = "#91916F", Typography = new WorkspaceTypography("Arial Narrow", "Cambria", "Commit Mono", "Cambria", "Commit Mono") }),
            ("Celadon enamel desk", "Light nature", Default with { Background = "#F0FFF5", Toolbar = "#DCF4E5", Selection = "#C4E9D4", TextColor = "#183629", Accent = "#20553E", Separator = "#80A794", Typography = new WorkspaceTypography("Verdana", "Book Antiqua", "Fira Mono", "Georgia", "Fira Mono") }),
            ("Solar lemon drafting", "Light warm", Default with { Background = "#FFFDEB", Toolbar = "#F7F0C3", Selection = "#EBE19B", TextColor = "#31290E", Accent = "#614610", Separator = "#A2965C", Typography = new WorkspaceTypography("Arial Narrow", "Bahnschrift", "Cascadia Code", "Arial", "Cascadia Code") }),
            ("French violet stationery", "Light violet & rose", Default with { Background = "#F8F0FF", Toolbar = "#ECE0FA", Selection = "#DBC8EF", TextColor = "#312043", Accent = "#5D297A", Separator = "#A18AB1", Typography = new WorkspaceTypography("Quicksand", "Bodoni MT", "Victor Mono", "Quicksand", "Victor Mono") }),
            ("Crimson laser chamber", "Warm", Default with { Background = "#200B12", Toolbar = "#34131D", Selection = "#4C1E2C", TextColor = "#FFF0F5", Accent = "#FFB0CA", Separator = "#995B76", Typography = new WorkspaceTypography("Exo 2", "Agency FB", "Monaspace Neon", "Inter", "Monaspace Neon") }),
            ("Deep emerald phonograph", "Nature", Default with { Background = "#081B12", Toolbar = "#102D20", Selection = "#1C4030", TextColor = "#ECFFF0", Accent = "#99F5BB", Separator = "#538A69", Typography = new WorkspaceTypography("Gill Sans MT", "Rockwell", "IBM Plex Mono", "Garamond", "IBM Plex Mono") }),
            ("Midnight cobalt console", "Cool", Default with { Background = "#09152C", Toolbar = "#142440", Selection = "#203756", TextColor = "#EBF3FF", Accent = "#A9D3FF", Separator = "#607D9E", Typography = new WorkspaceTypography("Rajdhani", "Bahnschrift", "JetBrains Mono", "Verdana", "JetBrains Mono") }),
            ("Coral sandstone dawn", "Twilight warm", Default with { Background = "#D3AB99", Toolbar = "#E0BDAE", Selection = "#E9CFC1", TextColor = "#3D241B", Accent = "#642D1B", Separator = "#9D7C70", Typography = new WorkspaceTypography("Corbel", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Aquatic jade dawn", "Twilight cool", Default with { Background = "#AACAC3", Toolbar = "#B9D5CF", Selection = "#C9E0DB", TextColor = "#183832", Accent = "#184E42", Separator = "#759A92", Typography = new WorkspaceTypography("Candara", "Cambria", "Geist Mono", "Candara", "Geist Mono") }),
            ("Graphite tracing dawn", "Twilight neutral", Default with { Background = "#B6B6BA", Toolbar = "#C5C5CA", Selection = "#D6D6DB", TextColor = "#202027", Accent = "#363640", Separator = "#81818A", Typography = new WorkspaceTypography("Tahoma", "Franklin Gothic Medium", "Courier New", "Tahoma", "Courier New") }),
            ("Royal indigo ink dusk", "Twilight violet & rose", Default with { Background = "#4B4D78", Toolbar = "#3E4065", Selection = "#343655", TextColor = "#FFFFFF", Accent = "#E1DEFF", Separator = "#8587AC", Typography = new WorkspaceTypography("Optima", "Cinzel", "Iosevka", "Garamond", "Iosevka") }),
            ("Burnt sienna pottery dusk", "Twilight warm", Default with { Background = "#6C4E3A", Toolbar = "#5C4231", Selection = "#4C3628", TextColor = "#FFFFFF", Accent = "#FFE7C2", Separator = "#9E836F", Typography = new WorkspaceTypography("Georgia", "Playfair Display", "Source Code Pro", "Georgia", "Source Code Pro") }),
            ("Marsh green canvas dusk", "Twilight nature", Default with { Background = "#4E5F3E", Toolbar = "#425136", Selection = "#37452D", TextColor = "#FFFFFF", Accent = "#E8F9C1", Separator = "#849575", Typography = new WorkspaceTypography("Trebuchet MS", "Century Schoolbook", "Commit Mono", "Cambria", "Commit Mono") }),
            ("Lapis drafting paper", "Light cool", Default with { Background = "#EDF3FD", Toolbar = "#D9E6F7", Selection = "#C5D5ED", TextColor = "#181E25", Accent = "#09264E", Separator = "#6C85A7", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Consolas", "Georgia", "Consolas") }),
            ("Marzipan coral", "Light warm", Default with { Background = "#FDF4F2", Toolbar = "#F7E3DE", Selection = "#EDD1CA", TextColor = "#251B18", Accent = "#4C180B", Separator = "#A7786C", Typography = new WorkspaceTypography("Candara", "Bodoni MT", "Cascadia Mono", "Candara", "Cascadia Mono") }),
            ("Acid pear print", "Light nature", Default with { Background = "#FCFEF6", Toolbar = "#F2FAE1", Selection = "#E5F0CB", TextColor = "#212518", Accent = "#3A5007", Separator = "#95A76C", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "IBM Plex Mono", "Tahoma", "IBM Plex Mono") }),
            ("Violet arcade glass", "Violet & rose", Default with { Background = "#150420", Toolbar = "#230B33", Selection = "#311442", TextColor = "#F8F6F9", Accent = "#F3E3FC", Separator = "#9A79AF", Typography = new WorkspaceTypography("Bahnschrift", "Agency FB", "JetBrains Mono", "Segoe UI", "JetBrains Mono") }),
            ("Copper foundry night", "Warm", Default with { Background = "#241105", Toolbar = "#361C0D", Selection = "#452917", TextColor = "#F9F7F6", Accent = "#FBEDE4", Separator = "#AF8E79", Typography = new WorkspaceTypography("Trebuchet MS", "Cambria", "Courier Prime", "Cambria", "Courier Prime") }),
            ("Emerald radar", "Nature", Default with { Background = "#052918", Toolbar = "#0C3B24", Selection = "#174A31", TextColor = "#F6F9F7", Accent = "#E3FCF0", Separator = "#79AF95", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Victor Mono", "Garamond", "Victor Mono") }),
            ("Dusty lemon wash", "Twilight warm", Default with { Background = "#DED382", Toolbar = "#DCD59D", Selection = "#DED9B5", TextColor = "#252318", Accent = "#443F12", Separator = "#A7A06C", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Fira Code", "Aptos", "Fira Code") }),
            ("Adriatic tile dawn", "Twilight cool", Default with { Background = "#90DBDF", Toolbar = "#AADCDF", Selection = "#C0E0E2", TextColor = "#182425", Accent = "#144143", Separator = "#6CA4A7", Typography = new WorkspaceTypography("Arial Narrow", "Cinzel", "Source Code Pro", "Georgia", "Source Code Pro") }),
            ("Orchid ash dawn", "Twilight violet & rose", Default with { Background = "#D9A6D0", Toolbar = "#DDBBD7", Selection = "#E3CFDF", TextColor = "#251823", Accent = "#3D1A37", Separator = "#A76C9D", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Quicksand", "Victor Mono") }),
            ("Rust velvet dusk", "Twilight warm", Default with { Background = "#79362A", Toolbar = "#60322A", Selection = "#4A2C26", TextColor = "#F9F6F6", Accent = "#F7EBE8", Separator = "#AF8179", Typography = new WorkspaceTypography("Rajdhani", "Oswald", "Geist Mono", "Inter", "Geist Mono") }),
            ("Aegean ink dusk", "Twilight cool", Default with { Background = "#2A5079", Toolbar = "#2A4460", Selection = "#26384A", TextColor = "#F6F7F9", Accent = "#E8EFF7", Separator = "#7993AF", Typography = new WorkspaceTypography("Corbel", "Bitter", "Commit Mono", "Corbel", "Commit Mono") }),
            ("Sage olive dusk", "Twilight nature", Default with { Background = "#55713D", Toolbar = "#495C38", Selection = "#3C4931", TextColor = "#F7F9F6", Accent = "#EFF6EA", Separator = "#92AF79", Typography = new WorkspaceTypography("Century Gothic", "Playfair Display", "Monaspace Neon", "Century Gothic", "Monaspace Neon") }),
            ("Chilled rose soda", "Light violet & rose", Default with { Background = "#FDEDF3", Toolbar = "#F7D9E6", Selection = "#EDC5D5", TextColor = "#25181E", Accent = "#4E0926", Separator = "#A76C85", Typography = new WorkspaceTypography("Candara", "Bodoni MT", "Cascadia Mono", "Candara", "Cascadia Mono") }),
            ("Citrine glass sheet", "Light warm", Default with { Background = "#FEFBF0", Toolbar = "#FAF2DC", Selection = "#F1E6C6", TextColor = "#252218", Accent = "#523F04", Separator = "#A7986C", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "IBM Plex Mono", "Tahoma", "IBM Plex Mono") }),
            ("Sprout green paper", "Light nature", Default with { Background = "#F7FDF7", Toolbar = "#E6F5E6", Selection = "#D3E9D2", TextColor = "#192518", Accent = "#164215", Separator = "#6EA76C", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Victor Mono", "Garamond", "Victor Mono") }),
            ("Black orchid radio", "Violet & rose", Default with { Background = "#1B071D", Toolbar = "#2C0F2E", Selection = "#3A193D", TextColor = "#F9F6F9", Accent = "#F8E6F9", Separator = "#AA79AF", Typography = new WorkspaceTypography("Bahnschrift", "Agency FB", "JetBrains Mono", "Segoe UI", "JetBrains Mono") }),
            ("Marine trench", "Cool", Default with { Background = "#051C24", Toolbar = "#0C2B36", Selection = "#173945", TextColor = "#F6F8F9", Accent = "#E4F6FB", Separator = "#79A1AF", Typography = new WorkspaceTypography("Rajdhani", "Oswald", "Geist Mono", "Inter", "Geist Mono") }),
            ("Sangria cinema", "Violet & rose", Default with { Background = "#29050B", Toolbar = "#3A0D15", Selection = "#491820", TextColor = "#F9F6F6", Accent = "#FBE4E8", Separator = "#AF7982", Typography = new WorkspaceTypography("Corbel", "Bitter", "Commit Mono", "Corbel", "Commit Mono") }),
            ("Peach plaster dawn", "Twilight warm", Default with { Background = "#DFA781", Toolbar = "#DDB69D", Selection = "#DEC5B5", TextColor = "#251D18", Accent = "#452612", Separator = "#A7846C", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Fira Code", "Aptos", "Fira Code") }),
            ("Pale denim dawn", "Twilight cool", Default with { Background = "#9FACD1", Toolbar = "#B4BCD5", Selection = "#C6CCDC", TextColor = "#181C25", Accent = "#1A233D", Separator = "#6C7CA7", Typography = new WorkspaceTypography("Arial Narrow", "Cinzel", "Source Code Pro", "Georgia", "Source Code Pro") }),
            ("Jade porcelain dawn", "Twilight nature", Default with { Background = "#A5D9C5", Toolbar = "#BBDDD0", Selection = "#CEE3DB", TextColor = "#182520", Accent = "#1A3D2F", Separator = "#6CA791", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Quicksand", "Victor Mono") }),
            ("Blackberry wine dusk", "Twilight violet & rose", Default with { Background = "#7B2D66", Toolbar = "#622C54", Selection = "#4C2943", TextColor = "#F9F6F8", Accent = "#F7E9F3", Separator = "#AF79A0", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Consolas", "Georgia", "Consolas") }),
            ("Sepia brass dusk", "Twilight warm", Default with { Background = "#725831", Toolbar = "#5B492E", Selection = "#473B29", TextColor = "#F9F8F6", Accent = "#F6F1EA", Separator = "#AF9979", Typography = new WorkspaceTypography("Trebuchet MS", "Cambria", "Courier Prime", "Cambria", "Courier Prime") }),
            ("Spruce tide dusk", "Twilight nature", Default with { Background = "#2F7562", Toolbar = "#2D5D50", Selection = "#284840", TextColor = "#F6F9F8", Accent = "#E9F6F3", Separator = "#79AFA0", Typography = new WorkspaceTypography("Century Gothic", "Playfair Display", "Monaspace Neon", "Century Gothic", "Monaspace Neon") }),
            ("Icy peach glass", "Light warm", Default with { Background = "#FDF2EC", Toolbar = "#F8E2D8", Selection = "#EED1C3", TextColor = "#251C18", Accent = "#501E07", Separator = "#A77F6C", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Cascadia Mono", "Verdana", "Consolas") }),
            ("Lime sorbet sheet", "Light nature", Default with { Background = "#F8FEF0", Toolbar = "#ECFADC", Selection = "#DDF1C6", TextColor = "#1F2518", Accent = "#2F5204", Separator = "#8DA76C", Typography = new WorkspaceTypography("Candara", "Cambria", "Consolas", "Candara", "Consolas") }),
            ("Ultramarine milk", "Light cool", Default with { Background = "#F7F8FD", Toolbar = "#E4E6F7", Selection = "#D0D4EC", TextColor = "#181A25", Accent = "#0F1848", Separator = "#6C75A7", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Cascadia Mono", "Tahoma", "Consolas") }),
            ("Deep aubergine radio", "Violet & rose", Default with { Background = "#19051F", Toolbar = "#280D30", Selection = "#361740", TextColor = "#F8F6F9", Accent = "#F5E5FB", Separator = "#A279AF", Typography = new WorkspaceTypography("Bahnschrift", "Cambria", "Consolas", "Bahnschrift", "Consolas") }),
            ("Amber CRT", "Warm", Default with { Background = "#251C04", Toolbar = "#372B0B", Selection = "#463916", TextColor = "#F9F8F6", Accent = "#FCF5E3", Separator = "#AFA079", Typography = new WorkspaceTypography("Trebuchet MS", "Bahnschrift", "Cascadia Mono", "Trebuchet MS", "Consolas") }),
            ("Dark ocean teal", "Cool", Default with { Background = "#062628", Toolbar = "#0E3739", Selection = "#194648", TextColor = "#F6F9F9", Accent = "#E4FAFB", Separator = "#79ACAF", Typography = new WorkspaceTypography("Gill Sans MT", "Cambria", "Consolas", "Gill Sans MT", "Consolas") }),
            ("Dusty salmon dawn", "Twilight warm", Default with { Background = "#D79088", Toolbar = "#D8A7A2", Selection = "#DBBBB8", TextColor = "#251A18", Accent = "#411A16", Separator = "#A7726C", Typography = new WorkspaceTypography("Aptos", "Bahnschrift", "Cascadia Mono", "Aptos", "Consolas") }),
            ("Lavender zinc dawn", "Twilight cool", Default with { Background = "#AB9AD6", Toolbar = "#BCB0D9", Selection = "#CCC4DE", TextColor = "#1C1825", Accent = "#23193E", Separator = "#7D6CA7", Typography = new WorkspaceTypography("Arial Narrow", "Cambria", "Consolas", "Arial Narrow", "Consolas") }),
            ("Mint stone dawn", "Twilight nature", Default with { Background = "#A9D6BB", Toolbar = "#BDDBC9", Selection = "#D0E2D7", TextColor = "#18251D", Accent = "#1A3D28", Separator = "#6CA784", Typography = new WorkspaceTypography("Quicksand", "Bahnschrift", "Cascadia Mono", "Quicksand", "Consolas") }),
            ("Grape velvet dusk", "Twilight violet & rose", Default with { Background = "#673489", Toolbar = "#583370", Selection = "#493059", TextColor = "#F8F6F9", Accent = "#F1E9F7", Separator = "#9979AF", Typography = new WorkspaceTypography("Rajdhani", "Cambria", "Consolas", "Rajdhani", "Consolas") }),
            ("Rust brick dusk", "Twilight warm", Default with { Background = "#76402D", Toolbar = "#5E392B", Selection = "#493027", TextColor = "#F9F7F6", Accent = "#F7ECE9", Separator = "#AF8779", Typography = new WorkspaceTypography("Corbel", "Bahnschrift", "Cascadia Mono", "Corbel", "Consolas") }),
            ("Pine lake dusk", "Twilight nature", Default with { Background = "#327666", Toolbar = "#305F54", Selection = "#2B4A43", TextColor = "#F6F9F8", Accent = "#EAF6F3", Separator = "#79AFA2", Typography = new WorkspaceTypography("Century Gothic", "Cambria", "Consolas", "Century Gothic", "Consolas") }),
            ("Pink salt paper", "Light violet & rose", Default with { Background = "#FAEFF0", Toolbar = "#F2DEE0", Selection = "#E7CBCE", TextColor = "#25181A", Accent = "#431419", Separator = "#A76C73", Typography = new WorkspaceTypography("Garamond", "Bahnschrift", "Cascadia Mono", "Garamond", "Consolas") }),
            ("Lemon ice enamel", "Light warm", Default with { Background = "#FEFDF1", Toolbar = "#F9F6DC", Selection = "#F0ECC7", TextColor = "#252318", Accent = "#514A05", Separator = "#A7A16C", Typography = new WorkspaceTypography("Candara", "Georgia", "Consolas", "Candara", "Consolas") }),
            ("Blue chalk copy", "Light cool", Default with { Background = "#F8FAFC", Toolbar = "#E7EFF3", Selection = "#D4E0E7", TextColor = "#182025", Accent = "#19303E", Separator = "#6C92A7", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Cascadia Mono", "Tahoma", "Consolas") }),
            ("Plum noir screen", "Violet & rose", Default with { Background = "#1C071B", Toolbar = "#2D102B", Selection = "#3C1A39", TextColor = "#F9F6F9", Accent = "#F9E7F7", Separator = "#AF79AA", Typography = new WorkspaceTypography("Bahnschrift", "Georgia", "Consolas", "Bahnschrift", "Consolas") }),
            ("Indigo blacklight", "Cool", Default with { Background = "#070524", Toolbar = "#0F0D36", Selection = "#1A1745", TextColor = "#F6F6F9", Accent = "#E6E4FB", Separator = "#7D79AF", Typography = new WorkspaceTypography("Rajdhani", "Bahnschrift", "Cascadia Mono", "Rajdhani", "Consolas") }),
            ("Green phosphor shell", "Nature", Default with { Background = "#05290D", Toolbar = "#0D3B17", Selection = "#174A23", TextColor = "#F6F9F7", Accent = "#E4FCE9", Separator = "#79AF86", Typography = new WorkspaceTypography("Consolas", "Georgia", "Consolas", "Consolas", "Consolas") }),
            ("Peach fog dawn", "Twilight warm", Default with { Background = "#D3AF8D", Toolbar = "#D5BCA5", Selection = "#D9C9BA", TextColor = "#251E18", Accent = "#3E2B18", Separator = "#A7896C", Typography = new WorkspaceTypography("Corbel", "Bahnschrift", "Cascadia Mono", "Corbel", "Consolas") }),
            ("Tarnished turquoise dawn", "Twilight cool", Default with { Background = "#9ED0D1", Toolbar = "#B3D5D6", Selection = "#C6DCDC", TextColor = "#182525", Accent = "#1A3C3D", Separator = "#6CA6A7", Typography = new WorkspaceTypography("Trebuchet MS", "Georgia", "Consolas", "Trebuchet MS", "Consolas") }),
            ("Bluebell ash dawn", "Twilight cool", Default with { Background = "#A8ABD6", Toolbar = "#BDBFDB", Selection = "#D0D1E2", TextColor = "#181925", Accent = "#1A1C3D", Separator = "#6C70A7", Typography = new WorkspaceTypography("Century Gothic", "Bahnschrift", "Cascadia Mono", "Century Gothic", "Consolas") }),
            ("Raisin ink dusk", "Twilight violet & rose", Default with { Background = "#6C3672", Toolbar = "#58325C", Selection = "#462D49", TextColor = "#F9F6F9", Accent = "#F5EAF6", Separator = "#A979AF", Typography = new WorkspaceTypography("Optima", "Georgia", "Consolas", "Optima", "Consolas") }),
            ("Cinnamon clay dusk", "Twilight warm", Default with { Background = "#704F33", Toolbar = "#5A4330", Selection = "#46372A", TextColor = "#F9F7F6", Accent = "#F6EFEA", Separator = "#AF9179", Typography = new WorkspaceTypography("Georgia", "Bahnschrift", "Cascadia Mono", "Georgia", "Consolas") }),
            ("Fern forest dusk", "Twilight nature", Default with { Background = "#367853", Toolbar = "#336148", Selection = "#2E4D3C", TextColor = "#F6F9F7", Accent = "#EAF6EF", Separator = "#79AF91", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Aptos", "Consolas") }),
            ("Chilled lavender milk", "Light violet & rose", Default with { Background = "#F4EFFB", Toolbar = "#E7DDF3", Selection = "#D7CAE8", TextColor = "#1E1825", Accent = "#291145", Separator = "#876CA7", Typography = new WorkspaceTypography("Century Gothic", "Bahnschrift", "Cascadia Mono", "Century Gothic", "Consolas") }),
            ("Tangerine cream print", "Light warm", Default with { Background = "#FEF8F1", Toolbar = "#F9EBDD", Selection = "#EFDCC8", TextColor = "#251F18", Accent = "#502D07", Separator = "#A78B6C", Typography = new WorkspaceTypography("Gill Sans MT", "Baskerville", "Consolas", "Gill Sans MT", "Consolas") }),
            ("Spring jade paper", "Light nature", Default with { Background = "#F7FDFA", Toolbar = "#E4F6EF", Selection = "#D1EBE0", TextColor = "#182520", Accent = "#114630", Separator = "#6CA78F", Typography = new WorkspaceTypography("Candara", "Bahnschrift", "Cascadia Mono", "Candara", "Consolas") }),
            ("Black cherry laser", "Violet & rose", Default with { Background = "#1F040C", Toolbar = "#320C17", Selection = "#411623", TextColor = "#F9F6F7", Accent = "#FBE4EB", Separator = "#AF7989", Typography = new WorkspaceTypography("Rajdhani", "Baskerville", "Consolas", "Rajdhani", "Consolas") }),
            ("Midnight gold console", "Warm", Default with { Background = "#242104", Toolbar = "#36310C", Selection = "#464016", TextColor = "#F9F9F6", Accent = "#FCF9E4", Separator = "#AFA879", Typography = new WorkspaceTypography("Bahnschrift", "Bahnschrift", "Cascadia Mono", "Bahnschrift", "Consolas") }),
            ("Pacific midnight glass", "Cool", Default with { Background = "#071627", Toolbar = "#102238", Selection = "#1B2F46", TextColor = "#F6F7F9", Accent = "#E5EFFA", Separator = "#7992AF", Typography = new WorkspaceTypography("Tahoma", "Baskerville", "Consolas", "Tahoma", "Consolas") }),
            ("Mauve clay dawn", "Twilight violet & rose", Default with { Background = "#CD93BF", Toolbar = "#D1A9C7", Selection = "#D7BCD0", TextColor = "#251822", Accent = "#3D1A34", Separator = "#A76C98", Typography = new WorkspaceTypography("Garamond", "Bahnschrift", "Cascadia Mono", "Garamond", "Consolas") }),
            ("Golden linen dawn", "Twilight warm", Default with { Background = "#DACB95", Toolbar = "#DBD1AD", Selection = "#E0D9C3", TextColor = "#252218", Accent = "#403717", Separator = "#A79A6C", Typography = new WorkspaceTypography("Georgia", "Baskerville", "Consolas", "Georgia", "Consolas") }),
            ("Frosted aquamarine dawn", "Twilight cool", Default with { Background = "#A4DAD4", Toolbar = "#BADED9", Selection = "#CEE3E1", TextColor = "#182523", Accent = "#193E39", Separator = "#6CA7A0", Typography = new WorkspaceTypography("Aptos", "Bahnschrift", "Cascadia Mono", "Aptos", "Consolas") }),
            ("Blueberry velvet dusk", "Twilight cool", Default with { Background = "#4C3B91", Toolbar = "#473B78", Selection = "#403762", TextColor = "#F6F6F9", Accent = "#ECE9F6", Separator = "#8479AF", Typography = new WorkspaceTypography("Optima", "Baskerville", "Consolas", "Optima", "Consolas") }),
            ("Brick copper dusk", "Twilight warm", Default with { Background = "#723E31", Toolbar = "#5B372E", Selection = "#472F29", TextColor = "#F9F6F6", Accent = "#F6ECEA", Separator = "#AF8479", Typography = new WorkspaceTypography("Corbel", "Bahnschrift", "Cascadia Mono", "Corbel", "Consolas") }),
            ("Cypress shadow dusk", "Twilight nature", Default with { Background = "#3D7144", Toolbar = "#385C3D", Selection = "#314935", TextColor = "#F6F9F6", Accent = "#EAF6EB", Separator = "#79AF81", Typography = new WorkspaceTypography("Verdana", "Baskerville", "Consolas", "Verdana", "Consolas") }),
            ("Apricot soda paper", "Light warm", Default with { Background = "#FDF4ED", Toolbar = "#F7E6D9", Selection = "#EDD6C5", TextColor = "#251E18", Accent = "#4E2709", Separator = "#A7866C", Typography = new WorkspaceTypography("Candara", "Bahnschrift", "Cascadia Mono", "Candara", "Consolas") }),
            ("Spearmint enamel", "Light nature", Default with { Background = "#F2FDF9", Toolbar = "#DFF6EE", Selection = "#CBEBE0", TextColor = "#182520", Accent = "#0E4933", Separator = "#6CA792", Typography = new WorkspaceTypography("Bahnschrift", "Cambria", "Consolas", "Bahnschrift", "Consolas") }),
            ("Ultraviolet milkglass", "Light violet & rose", Default with { Background = "#FAF6FD", Toolbar = "#EFE3F7", Selection = "#E0CFED", TextColor = "#1F1825", Accent = "#2F0D4A", Separator = "#8E6CA7", Typography = new WorkspaceTypography("Century Gothic", "Bahnschrift", "Cascadia Mono", "Century Gothic", "Consolas") }),
            ("Red laser console", "Violet & rose", Default with { Background = "#210305", Toolbar = "#330A0D", Selection = "#431417", TextColor = "#F9F6F6", Accent = "#FCE3E5", Separator = "#AF797D", Typography = new WorkspaceTypography("Consolas", "Cambria", "Consolas", "Consolas", "Consolas") }),
            ("Sapphire instrument night", "Cool", Default with { Background = "#050F24", Toolbar = "#0D1A36", Selection = "#172645", TextColor = "#F6F7F9", Accent = "#E4EBFB", Separator = "#798AAF", Typography = new WorkspaceTypography("Rajdhani", "Bahnschrift", "Cascadia Mono", "Rajdhani", "Consolas") }),
            ("Black forest phosphor", "Nature", Default with { Background = "#052912", Toolbar = "#0D3B1D", Selection = "#174A29", TextColor = "#F6F9F7", Accent = "#E4FCEC", Separator = "#79AF8C", Typography = new WorkspaceTypography("Verdana", "Cambria", "Consolas", "Verdana", "Consolas") }),
            ("Cantaloupe clay dawn", "Twilight warm", Default with { Background = "#DAA586", Toolbar = "#DAB5A0", Selection = "#DCC4B7", TextColor = "#251D18", Accent = "#422514", Separator = "#A7826C", Typography = new WorkspaceTypography("Garamond", "Bahnschrift", "Cascadia Mono", "Garamond", "Consolas") }),
            ("Glacier jade dawn", "Twilight nature", Default with { Background = "#9AD5C1", Toolbar = "#B1D8CB", Selection = "#C5DED5", TextColor = "#182521", Accent = "#1A3D31", Separator = "#6CA793", Typography = new WorkspaceTypography("Corbel", "Cambria", "Consolas", "Corbel", "Consolas") }),
            ("Periwinkle slate dawn", "Twilight cool", Default with { Background = "#A6B0D9", Toolbar = "#BBC2DD", Selection = "#CFD3E3", TextColor = "#181B25", Accent = "#1A213D", Separator = "#6C78A7", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Cascadia Mono", "Tahoma", "Consolas") }),
            ("Raspberry ink dusk", "Twilight violet & rose", Default with { Background = "#7B2D58", Toolbar = "#622C4A", Selection = "#4C293C", TextColor = "#F9F6F8", Accent = "#F7E9F0", Separator = "#AF7997", Typography = new WorkspaceTypography("Optima", "Cambria", "Consolas", "Optima", "Consolas") }),
            ("Ochre library dusk", "Twilight warm", Default with { Background = "#715E32", Toolbar = "#5B4E2F", Selection = "#473E2A", TextColor = "#F9F8F6", Accent = "#F6F2EA", Separator = "#AF9F79", Typography = new WorkspaceTypography("Georgia", "Bahnschrift", "Cascadia Mono", "Georgia", "Consolas") }),
            ("Petrol sonar dusk", "Twilight cool", Default with { Background = "#31677D", Toolbar = "#2F5665", Selection = "#2B454F", TextColor = "#F6F8F9", Accent = "#E9F3F6", Separator = "#79A0AF", Typography = new WorkspaceTypography("Aptos", "Cambria", "Consolas", "Aptos", "Consolas") }),
            ("Obsidian circuit", "Near black", Default with { Background = "#141820", Toolbar = "#101319", Selection = "#242B36", TextColor = "#E8F2FF", Accent = "#9FE8FF", Separator = "#4C6175", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Mulberry phonograph", "Violet & rose", Default with { Background = "#23151E", Toolbar = "#1B1118", Selection = "#352435", TextColor = "#FBE9F1", Accent = "#FFBFE1", Separator = "#775068", Typography = new WorkspaceTypography("Georgia", "Bodoni MT", "Courier Prime", "Georgia", "Courier Prime") }),
            ("Blackwater kelp", "Nature", Default with { Background = "#10241F", Toolbar = "#0D1B18", Selection = "#1B3530", TextColor = "#E8F6E7", Accent = "#B7F1C1", Separator = "#477C69", Typography = new WorkspaceTypography("Candara", "Alegreya", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Alabaster blueprint", "Light cool", Default with { Background = "#EFF7FC", Toolbar = "#E6F1FA", Selection = "#D9E9F7", TextColor = "#162C47", Accent = "#174E80", Separator = "#7998B7", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Consolas", "Tahoma", "Consolas") }),
            ("Custard recipe card", "Light warm", Default with { Background = "#FFF6DB", Toolbar = "#F8ECCC", Selection = "#F3E2B7", TextColor = "#332819", Accent = "#62420A", Separator = "#A99A6D", Typography = new WorkspaceTypography("Candara", "Cooper Black", "Courier New", "Georgia", "Courier New") }),
            ("Cherry blossom paper", "Light violet & rose", Default with { Background = "#FFF1F4", Toolbar = "#F9E7EE", Selection = "#F0DDE8", TextColor = "#3C1C2E", Accent = "#762047", Separator = "#B28A9D", Typography = new WorkspaceTypography("Century Gothic", "Garamond", "Iosevka", "Garamond", "Iosevka") }),
            ("Pistachio chalkboard", "Twilight nature", Default with { Background = "#AFC9A0", Toolbar = "#BBD3AD", Selection = "#C7DDB9", TextColor = "#20341A", Accent = "#2B4B22", Separator = "#778F6A", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Rainy aquarium glass", "Twilight cool", Default with { Background = "#99C1C7", Toolbar = "#ABD0D4", Selection = "#BCE0E1", TextColor = "#142E35", Accent = "#124D58", Separator = "#669299", Typography = new WorkspaceTypography("Trebuchet MS", "Exo 2", "Fira Code", "Trebuchet MS", "Fira Code") }),
            ("Apricot terracotta wash", "Twilight warm", Default with { Background = "#D6A995", Toolbar = "#DFBBA9", Selection = "#E8CBBF", TextColor = "#3C2117", Accent = "#632D18", Separator = "#A77864", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Midnight tram upholstery", "Twilight cool", Default with { Background = "#43566D", Toolbar = "#394A60", Selection = "#303F52", TextColor = "#F5F7FF", Accent = "#D0E9FF", Separator = "#798DA6", Typography = new WorkspaceTypography("DIN Alternate", "Barlow", "JetBrains Mono", "Aptos", "JetBrains Mono") }),
            ("Fig orchard evening", "Twilight violet & rose", Default with { Background = "#68516A", Toolbar = "#59465C", Selection = "#4A3A4D", TextColor = "#FFF5FF", Accent = "#FAD9FF", Separator = "#967C99", Typography = new WorkspaceTypography("Alegreya Sans", "Fraunces", "Victor Mono", "Literata", "Victor Mono") }),
            ("Burnished olive brass", "Twilight warm", Default with { Background = "#635F39", Toolbar = "#555132", Selection = "#454229", TextColor = "#FFF9E4", Accent = "#F9F3BB", Separator = "#938C5B", Typography = new WorkspaceTypography("Verdana", "Constantia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Cobalt ink terminal", "Near black", Default with { Background = "#12172B", Toolbar = "#0D1121", Selection = "#202843", TextColor = "#ECF0FF", Accent = "#B9CDFF", Separator = "#515E98", Typography = new WorkspaceTypography("Segoe UI", "Orbitron", "Cascadia Mono", "Segoe UI", "Cascadia Code") }),
            ("Saffron cellar", "Warm", Default with { Background = "#2D1C11", Toolbar = "#23150C", Selection = "#3D2C1B", TextColor = "#FFF4DE", Accent = "#FFD49B", Separator = "#806046", Typography = new WorkspaceTypography("Cabin", "Baskerville", "Monaspace Argon", "Baskerville", "Monaspace Argon") }),
            ("Violet spectrometer", "Violet & rose", Default with { Background = "#1C1630", Toolbar = "#151025", Selection = "#2D2443", TextColor = "#F5EAFF", Accent = "#DCC8FF", Separator = "#66548C", Typography = new WorkspaceTypography("Quicksand", "Cinzel", "Geist Mono", "Quicksand", "Geist Mono") }),
            ("Pear sorbet ledger", "Light nature", Default with { Background = "#F1FAE9", Toolbar = "#E8F4E1", Selection = "#DDEBD4", TextColor = "#22331E", Accent = "#345E2B", Separator = "#8AA77F", Typography = new WorkspaceTypography("Aptos", "Literata", "Fira Mono", "Literata", "Fira Code") }),
            ("Snowfield porcelain", "Light neutral", Default with { Background = "#F8F9F8", Toolbar = "#EEF1EF", Selection = "#E4EAE7", TextColor = "#24332F", Accent = "#27574D", Separator = "#90A6A0", Typography = new WorkspaceTypography("Arial", "Cambria", "Consolas", "Cambria", "Consolas") }),
            ("Lilac sugar glass", "Light violet & rose", Default with { Background = "#F8F1FF", Toolbar = "#EFE6F8", Selection = "#E6DDF2", TextColor = "#312341", Accent = "#5B3280", Separator = "#A58DBF", Typography = new WorkspaceTypography("Jost", "Playfair Display", "IBM Plex Mono", "Lora", "IBM Plex Mono") }),
            ("Faded cinema ticket", "Twilight warm", Default with { Background = "#C4B08B", Toolbar = "#D0BF9D", Selection = "#DBCDAB", TextColor = "#302515", Accent = "#4D3109", Separator = "#8F7D5D", Typography = new WorkspaceTypography("Franklin Gothic Medium", "Century Schoolbook", "Courier New", "Georgia", "Courier New") }),
            ("Hydrangea drafting paper", "Twilight cool", Default with { Background = "#AEB5D6", Toolbar = "#BDC4DF", Selection = "#CBD0E7", TextColor = "#232943", Accent = "#333F74", Separator = "#818BAF", Typography = new WorkspaceTypography("Lexend", "Sora", "Recursive Mono", "Lexend", "Recursive Mono") }),
            ("Mauve typewriter ribbon", "Twilight violet & rose", Default with { Background = "#C2A8BF", Toolbar = "#D0B8CD", Selection = "#DDC9DB", TextColor = "#32223B", Accent = "#4B2852", Separator = "#967E97", Typography = new WorkspaceTypography("Optima", "Marcellus", "Iosevka", "Book Antiqua", "Iosevka") }),
            ("Verdigris workshop", "Twilight nature", Default with { Background = "#3E655D", Toolbar = "#35574F", Selection = "#2B4843", TextColor = "#F1FFF9", Accent = "#C4F8E5", Separator = "#729B90", Typography = new WorkspaceTypography("Public Sans", "Bitter", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Cranberry wool dusk", "Twilight violet & rose", Default with { Background = "#704650", Toolbar = "#603C45", Selection = "#50323A", TextColor = "#FFF4F6", Accent = "#FFDCE7", Separator = "#A47884", Typography = new WorkspaceTypography("Nunito", "Cormorant Garamond", "Commit Mono", "Georgia", "Commit Mono") }),
            ("Stormy slate archive", "Twilight neutral", Default with { Background = "#565B64", Toolbar = "#4A4E56", Selection = "#3F434B", TextColor = "#F7F9FC", Accent = "#DFE8FA", Separator = "#858D9B", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            // Owner-authorized four-way equalization: 83 dawn and 83 dusk.
            ("Sundial vellum dawn", "Twilight warm", Default with { Background = "#C5B19B", Toolbar = "#CBBCAC", Selection = "#D2C8BC", TextColor = "#241F19", Accent = "#4B3E1B", Separator = "#9C8163", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Terracotta vellum dawn", "Twilight warm", Default with { Background = "#C59C9B", Toolbar = "#CBADAC", Selection = "#D2BCBC", TextColor = "#241919", Accent = "#4B261B", Separator = "#9C6563", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Rose petal vellum dawn", "Twilight violet & rose", Default with { Background = "#C59BAB", Toolbar = "#CBACB8", Selection = "#D2BCC4", TextColor = "#24191D", Accent = "#4B1B23", Separator = "#9C6379", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Orchid glass vellum dawn", "Twilight violet & rose", Default with { Background = "#BA9BC5", Toolbar = "#C3ACCB", Selection = "#CCBCD2", TextColor = "#211924", Accent = "#481B4B", Separator = "#8D639C", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Bluebell vellum dawn", "Twilight cool", Default with { Background = "#9B9DC5", Toolbar = "#ACAECB", Selection = "#BCBDD2", TextColor = "#191A24", Accent = "#211B4B", Separator = "#63679C", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Rainwater vellum dawn", "Twilight cool", Default with { Background = "#9BB8C5", Toolbar = "#ACC1CB", Selection = "#BCCBD2", TextColor = "#192124", Accent = "#1B324B", Separator = "#638A9C", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Aquamarine vellum dawn", "Twilight cool", Default with { Background = "#9BC5BB", Toolbar = "#ACCBC4", Selection = "#BCD2CD", TextColor = "#192422", Accent = "#1B4B4A", Separator = "#639C8E", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Fern frond vellum dawn", "Twilight nature", Default with { Background = "#9BC5A5", Toolbar = "#ACCBB3", Selection = "#BCD2C1", TextColor = "#19241C", Accent = "#1B4B31", Separator = "#639C71", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Pistachio vellum dawn atelier", "Twilight nature", Default with { Background = "#B8C59B", Toolbar = "#C2CBAC", Selection = "#CBD2BC", TextColor = "#212419", Accent = "#334B1B", Separator = "#8B9C63", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Lemon rind vellum dawn", "Twilight warm", Default with { Background = "#C5BC9B", Toolbar = "#CBC4AC", Selection = "#D2CDBC", TextColor = "#242219", Accent = "#4B4B1B", Separator = "#9C8F63", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Sandstone vellum dawn", "Twilight neutral", Default with { Background = "#B7ADA9", Toolbar = "#BFBAB8", Selection = "#C9C6C4", TextColor = "#241D19", Accent = "#4B341B", Separator = "#8C7B73", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Index card vellum dawn", "Twilight study", Default with { Background = "#A9AFB7", Toolbar = "#B8BBBF", Selection = "#C4C7C9", TextColor = "#191E24", Accent = "#1B264B", Separator = "#737E8C", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Tea chest porcelain dawn", "Twilight warm", Default with { Background = "#DAD2AA", Toolbar = "#DFD9BC", Selection = "#E5E1CD", TextColor = "#242219", Accent = "#4A4B1B", Separator = "#A9A179", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Apricot kiln porcelain dawn", "Twilight warm", Default with { Background = "#DABAAA", Toolbar = "#DFC7BC", Selection = "#E5D5CD", TextColor = "#241D19", Accent = "#4B351B", Separator = "#A98979", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Raspberry cordial porcelain dawn", "Twilight violet & rose", Default with { Background = "#DAAAAE", Toolbar = "#DFBCBF", Selection = "#E5CDCF", TextColor = "#24191A", Accent = "#4B201B", Separator = "#A9797D", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Wisteria porcelain dawn", "Twilight violet & rose", Default with { Background = "#DAAAD8", Toolbar = "#DFBCDE", Selection = "#E5CDE4", TextColor = "#241924", Accent = "#4B1B40", Separator = "#A979A8", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Indigo glaze porcelain dawn", "Twilight cool", Default with { Background = "#B5AADA", Toolbar = "#C4BCDF", Selection = "#D2CDE5", TextColor = "#1C1924", Accent = "#301B4B", Separator = "#8479A9", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Blue porcelain porcelain dawn", "Twilight cool", Default with { Background = "#AABCDA", Toolbar = "#BCC9DF", Selection = "#CDD6E5", TextColor = "#191D24", Accent = "#1B234B", Separator = "#798CA9", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Verdigris porcelain dawn", "Twilight cool", Default with { Background = "#AAD6DA", Toolbar = "#BCDDDF", Selection = "#CDE3E5", TextColor = "#192324", Accent = "#1B3E4B", Separator = "#79A6A9", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Juniper porcelain dawn", "Twilight nature", Default with { Background = "#AADAC4", Toolbar = "#BCDFCF", Selection = "#CDE5DA", TextColor = "#19241F", Accent = "#1B4B3F", Separator = "#79A994", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Lichen porcelain dawn", "Twilight nature", Default with { Background = "#BDDAAA", Toolbar = "#CADFBC", Selection = "#D6E5CD", TextColor = "#1D2419", Accent = "#244B1B", Separator = "#8DA979", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Goldenrod porcelain dawn", "Twilight warm", Default with { Background = "#D3D7A4", Toolbar = "#D9DCB6", Selection = "#E0E2C7", TextColor = "#232419", Accent = "#3E4B1B", Separator = "#A2A674", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Travertine porcelain dawn", "Twilight neutral", Default with { Background = "#CFC5B5", Toolbar = "#D6CFC5", Selection = "#DEDAD3", TextColor = "#242019", Accent = "#4B431B", Separator = "#9C9486", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Bookcloth porcelain dawn", "Twilight study", Default with { Background = "#B5B8CF", Toolbar = "#C5C7D6", Selection = "#D3D5DE", TextColor = "#191B24", Accent = "#1E1B4B", Separator = "#86899C", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Marigold linen dawn", "Twilight warm", Default with { Background = "#D3B378", Toolbar = "#D6BC8C", Selection = "#DAC5A0", TextColor = "#242019", Accent = "#4B441B", Separator = "#8F7D5B", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Peach orchard linen dawn", "Twilight warm", Default with { Background = "#D38678", Toolbar = "#D6978C", Selection = "#DAA8A0", TextColor = "#241B19", Accent = "#472919", Separator = "#8F635B", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Crimson silk linen dawn", "Twilight violet & rose", Default with { Background = "#D47A92", Toolbar = "#D78EA1", Selection = "#DAA1B0", TextColor = "#24191C", Accent = "#4B1B1E", Separator = "#905C6A", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Amethyst linen dawn", "Twilight violet & rose", Default with { Background = "#C678D3", Toolbar = "#CB8CD6", Selection = "#D1A0DA", TextColor = "#221924", Accent = "#471945", Separator = "#875B8F", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Periwinkle linen dawn", "Twilight cool", Default with { Background = "#908CDA", Toolbar = "#A3A0DD", Selection = "#B5B3E1", TextColor = "#1A1924", Accent = "#271B4B", Separator = "#6A679E", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Glacier linen dawn", "Twilight cool", Default with { Background = "#78ACD3", Toolbar = "#8CB6D6", Selection = "#A0C1DA", TextColor = "#191F24", Accent = "#1B2C4B", Separator = "#5B798F", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Sea glass linen dawn", "Twilight cool", Default with { Background = "#78D3C9", Toolbar = "#8CD6CE", Selection = "#A0DAD3", TextColor = "#192423", Accent = "#1B474B", Separator = "#5B8F89", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Eucalyptus linen dawn", "Twilight nature", Default with { Background = "#78D39A", Toolbar = "#8CD6A7", Selection = "#A0DAB5", TextColor = "#19241D", Accent = "#1B4B36", Separator = "#5B8F6E", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Olive grove linen dawn", "Twilight nature", Default with { Background = "#ADD378", Toolbar = "#B7D68C", Selection = "#C2DAA0", TextColor = "#202419", Accent = "#2D4B1B", Separator = "#7A8F5B", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Citron linen dawn", "Twilight warm", Default with { Background = "#D3CA78", Toolbar = "#D6CF8C", Selection = "#DAD4A0", TextColor = "#242319", Accent = "#474B1B", Separator = "#8F8A5B", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Limestone linen dawn", "Twilight neutral", Default with { Background = "#C3A288", Toolbar = "#C8AE9A", Selection = "#CEBAAB", TextColor = "#241E19", Accent = "#4B3A1B", Separator = "#81746A", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Graphite linen dawn", "Twilight study", Default with { Background = "#889BC3", Toolbar = "#9AA9C8", Selection = "#ABB6CE", TextColor = "#191D24", Accent = "#1B204B", Separator = "#6A7181", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Honeycomb plaster dawn", "Twilight warm", Default with { Background = "#CFCCA0", Toolbar = "#D5D2B1", Selection = "#DBD9C2", TextColor = "#242319", Accent = "#454B1B", Separator = "#A29E6D", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Copper leaf plaster dawn", "Twilight warm", Default with { Background = "#CFB4A0", Toolbar = "#D5C1B1", Selection = "#DBCDC2", TextColor = "#241E19", Accent = "#4B3A1B", Separator = "#A2846D", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Hibiscus plaster dawn", "Twilight violet & rose", Default with { Background = "#CFA1A0", Toolbar = "#D5B2B1", Selection = "#DBC2C2", TextColor = "#241919", Accent = "#4B251B", Separator = "#A26E6D", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Mauve ribbon plaster dawn", "Twilight violet & rose", Default with { Background = "#CFA0C9", Toolbar = "#D5B1D0", Selection = "#DBC2D8", TextColor = "#241923", Accent = "#4B1B3B", Separator = "#A26D9A", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Cobalt ceramic plaster dawn", "Twilight cool", Default with { Background = "#B0A0CF", Toolbar = "#BDB1D5", Selection = "#CAC2DB", TextColor = "#1D1924", Accent = "#351B4B", Separator = "#7E6DA2", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Horizon plaster dawn", "Twilight cool", Default with { Background = "#A0ADCF", Toolbar = "#B1BBD5", Selection = "#C2C9DB", TextColor = "#191C24", Accent = "#1B1F4B", Separator = "#6D7CA2", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Lagoon plaster dawn", "Twilight cool", Default with { Background = "#A0C7CF", Toolbar = "#B1CFD5", Selection = "#C2D7DB", TextColor = "#192224", Accent = "#1B3A4B", Separator = "#6D99A2", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Mint sprig plaster dawn", "Twilight nature", Default with { Background = "#A0CFBF", Toolbar = "#B1D5C8", Selection = "#C2DBD2", TextColor = "#192420", Accent = "#1B4B44", Separator = "#6DA28F", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Moss plaster dawn", "Twilight nature", Default with { Background = "#AECFA0", Toolbar = "#BCD5B1", Selection = "#CADBC2", TextColor = "#1C2419", Accent = "#1F4B1B", Separator = "#7DA26D", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Saffron plaster dawn", "Twilight warm", Default with { Background = "#C7CFA0", Toolbar = "#CED5B1", Selection = "#D7DBC2", TextColor = "#222419", Accent = "#394B1B", Separator = "#98A26D", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Clay tablet plaster dawn", "Twilight neutral", Default with { Background = "#C2BCAD", Toolbar = "#CAC6BC", Selection = "#D2D0CB", TextColor = "#242119", Accent = "#4B471B", Separator = "#938C7B", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Tracing vellum plaster dawn", "Twilight study", Default with { Background = "#ADAEC2", Toolbar = "#BCBDCA", Selection = "#CBCBD2", TextColor = "#191924", Accent = "#231B4B", Separator = "#7B7C93", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Brasswork paper dawn", "Twilight warm", Default with { Background = "#E0D3B0", Toolbar = "#E5DBC2", Selection = "#EBE4D4", TextColor = "#242119", Accent = "#4B471B", Separator = "#AFA281", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Salmon stone paper dawn", "Twilight warm", Default with { Background = "#E1BCB2", Toolbar = "#E6CBC4", Selection = "#ECDAD5", TextColor = "#241B19", Accent = "#4B2F1B", Separator = "#AF8C83", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Rosewood paper dawn", "Twilight violet & rose", Default with { Background = "#E1B2BB", Toolbar = "#E6C4CB", Selection = "#ECD5DA", TextColor = "#24191B", Accent = "#4B1B1B", Separator = "#AF838C", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Iris petal paper dawn", "Twilight violet & rose", Default with { Background = "#DDB2E1", Toolbar = "#E3C4E6", Selection = "#EAD5EC", TextColor = "#231924", Accent = "#4B1B46", Separator = "#AC83AF", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Ultramarine paper dawn", "Twilight cool", Default with { Background = "#B7B2E1", Toolbar = "#C8C4E6", Selection = "#D8D5EC", TextColor = "#1A1924", Accent = "#2A1B4B", Separator = "#8883AF", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Kingfisher paper dawn", "Twilight cool", Default with { Background = "#B2C9E1", Toolbar = "#C4D5E6", Selection = "#D5E0EC", TextColor = "#191F24", Accent = "#1B294B", Separator = "#8399AF", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Jade glaze paper dawn", "Twilight cool", Default with { Background = "#A8DDDA", Toolbar = "#BAE2E0", Selection = "#CBE7E6", TextColor = "#192424", Accent = "#1B444B", Separator = "#7AAAA7", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Malachite paper dawn", "Twilight nature", Default with { Background = "#ADDFC3", Toolbar = "#C0E4CF", Selection = "#D1EADC", TextColor = "#19241E", Accent = "#1B4B3A", Separator = "#7FAD93", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Sage leaf paper dawn", "Twilight nature", Default with { Background = "#C2DCA6", Toolbar = "#CDE1B8", Selection = "#D9E7CA", TextColor = "#1F2419", Accent = "#2A4B1B", Separator = "#92A979", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Canary paper dawn", "Twilight warm", Default with { Background = "#D8D69C", Toolbar = "#DDDBAE", Selection = "#E2E1C0", TextColor = "#242419", Accent = "#434B1B", Separator = "#A4A270", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Pumice paper dawn", "Twilight neutral", Default with { Background = "#D7C9BC", Toolbar = "#DED5CB", Selection = "#E6E0DB", TextColor = "#241F19", Accent = "#4B3D1B", Separator = "#A3998F", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Archive paper dawn", "Twilight study", Default with { Background = "#BCC2D7", Toolbar = "#CBD0DE", Selection = "#DBDDE6", TextColor = "#191C24", Accent = "#1B1D4B", Separator = "#8F94A3", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Ambergris enamel dawn", "Twilight warm", Default with { Background = "#D6D979", Toolbar = "#D9DC8D", Selection = "#DDDFA1", TextColor = "#242419", Accent = "#404B1B", Separator = "#91935E", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Paprika enamel dawn", "Twilight warm", Default with { Background = "#DAAE7C", Toolbar = "#DCB990", Selection = "#E0C4A4", TextColor = "#241F19", Accent = "#4B3E1B", Separator = "#957C5F", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Carmine enamel dawn", "Twilight violet & rose", Default with { Background = "#DA877C", Toolbar = "#DC9990", Selection = "#E0ABA4", TextColor = "#241A19", Accent = "#4B2A1B", Separator = "#95665F", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Heather enamel dawn", "Twilight violet & rose", Default with { Background = "#DA7CC4", Toolbar = "#DC90CB", Selection = "#E0A4D2", TextColor = "#241922", Accent = "#4B1B36", Separator = "#955F89", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Sapphire enamel dawn", "Twilight cool", Default with { Background = "#A982DC", Toolbar = "#B696DE", Selection = "#C2AAE2", TextColor = "#1E1924", Accent = "#3A1B4B", Separator = "#7B639A", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Denim enamel dawn", "Twilight cool", Default with { Background = "#7F90DB", Toolbar = "#93A1DD", Selection = "#A7B1E1", TextColor = "#191B24", Accent = "#1B1B4B", Separator = "#616B98", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Turquoise enamel dawn", "Twilight cool", Default with { Background = "#7CC1DA", Toolbar = "#90C8DC", Selection = "#A4D0E0", TextColor = "#192124", Accent = "#1B354B", Separator = "#5F8795", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Cedar leaf enamel dawn", "Twilight nature", Default with { Background = "#7CDAC2", Toolbar = "#90DCC9", Selection = "#A4E0D1", TextColor = "#192421", Accent = "#1B4B49", Separator = "#5F9588", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Chartreuse enamel dawn", "Twilight nature", Default with { Background = "#8FDA7C", Toolbar = "#9FDC90", Selection = "#B0E0A4", TextColor = "#1B2419", Accent = "#1B4B1B", Separator = "#6A955F", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Ochre enamel dawn", "Twilight warm", Default with { Background = "#BFDA7C", Toolbar = "#C7DC90", Selection = "#CFE0A4", TextColor = "#212419", Accent = "#344B1B", Separator = "#86955F", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Flint enamel dawn", "Twilight neutral", Default with { Background = "#CBBF8B", Toolbar = "#CFC69D", Selection = "#D5CEAF", TextColor = "#242219", Accent = "#4B4B1B", Separator = "#87826E", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Blueprint enamel dawn", "Twilight study", Default with { Background = "#928ECC", Toolbar = "#A3A0D1", Selection = "#B4B2D6", TextColor = "#1A1924", Accent = "#281B4B", Separator = "#727089", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Wheatfield frost dawn", "Twilight warm", Default with { Background = "#D5BAA5", Toolbar = "#DAC6B6", Selection = "#E0D2C7", TextColor = "#241E19", Accent = "#4B3A1B", Separator = "#A58973", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Sunbaked tile frost dawn", "Twilight warm", Default with { Background = "#D5A5A8", Toolbar = "#DAB6B9", Selection = "#E0C7C9", TextColor = "#24191A", Accent = "#4B211B", Separator = "#A57376", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Mulberry frost dawn", "Twilight violet & rose", Default with { Background = "#D5A5BC", Toolbar = "#DAB6C8", Selection = "#E0C7D3", TextColor = "#24191E", Accent = "#4B1B28", Separator = "#A5738B", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Lilac smoke frost dawn", "Twilight violet & rose", Default with { Background = "#C3A5D5", Toolbar = "#CDB6DA", Selection = "#D7C7E0", TextColor = "#201924", Accent = "#431B4B", Separator = "#9373A5", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Aster frost dawn", "Twilight cool", Default with { Background = "#A5ADD5", Toolbar = "#B6BCDA", Selection = "#C7CBE0", TextColor = "#191B24", Accent = "#1C1B4B", Separator = "#737BA5", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Tidal chart frost dawn", "Twilight cool", Default with { Background = "#A5CAD5", Toolbar = "#B6D2DA", Selection = "#C7DBE0", TextColor = "#192224", Accent = "#1B374B", Separator = "#739BA5", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Petrol glass frost dawn", "Twilight cool", Default with { Background = "#A5D5C5", Toolbar = "#B6DACE", Selection = "#C7E0D8", TextColor = "#192420", Accent = "#1B4B45", Separator = "#73A595", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Spruce frost dawn", "Twilight nature", Default with { Background = "#A5D5AC", Toolbar = "#B6DABC", Selection = "#C7E0CB", TextColor = "#19241B", Accent = "#1B4B2C", Separator = "#73A57B", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Meadow frost dawn", "Twilight nature", Default with { Background = "#CBD5A5", Toolbar = "#D3DAB6", Selection = "#DBE0C7", TextColor = "#222419", Accent = "#384B1B", Separator = "#9BA573", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Pollen frost dawn", "Twilight warm", Default with { Background = "#D5C5A5", Toolbar = "#DACFB6", Selection = "#E0D8C7", TextColor = "#242119", Accent = "#4B461B", Separator = "#A59673", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Pebble frost dawn", "Twilight neutral", Default with { Background = "#C9B6B1", Toolbar = "#D0C4C0", Selection = "#D8D1CF", TextColor = "#241B19", Accent = "#4B2F1B", Separator = "#988681", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Sundial bookcloth dusk", "Twilight warm", Default with { Background = "#715B41", Toolbar = "#604F3B", Selection = "#514436", TextColor = "#F7F5F3", Accent = "#EEE5CE", Separator = "#A48B70", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Terracotta bookcloth dusk", "Twilight warm", Default with { Background = "#714341", Toolbar = "#603D3B", Selection = "#513736", TextColor = "#F7F3F3", Accent = "#EED5CE", Separator = "#A47270", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Rose petal bookcloth dusk", "Twilight violet & rose", Default with { Background = "#714154", Toolbar = "#603B4A", Selection = "#513640", TextColor = "#F7F3F4", Accent = "#EECED4", Separator = "#A47084", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Orchid glass bookcloth dusk", "Twilight violet & rose", Default with { Background = "#644171", Toolbar = "#563B60", Selection = "#4A3651", TextColor = "#F6F3F7", Accent = "#ECCEEE", Separator = "#9670A4", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Bluebell bookcloth dusk", "Twilight cool", Default with { Background = "#434775", Toolbar = "#3E4064", Selection = "#393A55", TextColor = "#F3F3F7", Accent = "#D2CEEE", Separator = "#7477A6", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Rainwater bookcloth dusk", "Twilight cool", Default with { Background = "#416271", Toolbar = "#3B5460", Selection = "#364951", TextColor = "#F3F5F7", Accent = "#CEDDEE", Separator = "#7093A4", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Aquamarine bookcloth dusk", "Twilight cool", Default with { Background = "#417166", Toolbar = "#3B6058", Selection = "#36514B", TextColor = "#F3F7F6", Accent = "#D7F1F0", Separator = "#70A497", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Fern frond bookcloth dusk", "Twilight nature", Default with { Background = "#41714D", Toolbar = "#3B6045", Selection = "#36513D", TextColor = "#F3F7F4", Accent = "#D2EFDF", Separator = "#70A47D", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Pistachio bookcloth dusk", "Twilight nature", Default with { Background = "#637141", Toolbar = "#55603B", Selection = "#495136", TextColor = "#F6F7F3", Accent = "#EAF4E0", Separator = "#94A470", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Lemon rind bookcloth dusk", "Twilight warm", Default with { Background = "#716741", Toolbar = "#60583B", Selection = "#514B36", TextColor = "#F7F6F3", Accent = "#EEEDCE", Separator = "#A49870", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Sandstone bookcloth dusk", "Twilight neutral", Default with { Background = "#615651", Toolbar = "#524C49", Selection = "#474241", TextColor = "#F7F4F3", Accent = "#EEDECE", Separator = "#95857E", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Index card bookcloth dusk", "Twilight study", Default with { Background = "#515861", Toolbar = "#494D52", Selection = "#414347", TextColor = "#F3F5F7", Accent = "#CED5EE", Separator = "#7E8895", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Tea chest velvet dusk", "Twilight warm", Default with { Background = "#776C34", Toolbar = "#655C30", Selection = "#544E2C", TextColor = "#F7F6F3", Accent = "#F2F3DC", Separator = "#A1986C", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Apricot kiln velvet dusk", "Twilight warm", Default with { Background = "#955D41", Toolbar = "#82543E", Selection = "#714C3A", TextColor = "#F7F4F3", Accent = "#F6EEE5", Separator = "#B19486", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Raspberry cordial velvet dusk", "Twilight violet & rose", Default with { Background = "#954148", Toolbar = "#823E43", Selection = "#713A3F", TextColor = "#F7F3F3", Accent = "#EED2CE", Separator = "#B18689", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Wisteria velvet dusk", "Twilight violet & rose", Default with { Background = "#954192", Toolbar = "#823E7F", Selection = "#713A6F", TextColor = "#F7F3F7", Accent = "#F3DCED", Separator = "#B186B0", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Indigo glaze velvet dusk", "Twilight cool", Default with { Background = "#554195", Toolbar = "#4E3E82", Selection = "#473A71", TextColor = "#F4F3F7", Accent = "#DCCEEE", Separator = "#9086B1", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Blue porcelain velvet dusk", "Twilight cool", Default with { Background = "#416195", Toolbar = "#3E5882", Selection = "#3A4F71", TextColor = "#F3F4F7", Accent = "#DCE0F3", Separator = "#8696B1", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Verdigris velvet dusk", "Twilight cool", Default with { Background = "#36757A", Toolbar = "#316467", Selection = "#2D5457", TextColor = "#F3F6F7", Accent = "#E9F4F7", Separator = "#6E9FA2", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Juniper velvet dusk", "Twilight nature", Default with { Background = "#347759", Toolbar = "#30654D", Selection = "#2C5442", TextColor = "#F3F7F5", Accent = "#DCF3ED", Separator = "#6CA189", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Lichen velvet dusk", "Twilight nature", Default with { Background = "#4E7634", Toolbar = "#44632F", Selection = "#3B532B", TextColor = "#F4F7F3", Accent = "#E4F4E0", Separator = "#80A06A", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Goldenrod velvet dusk", "Twilight warm", Default with { Background = "#6B7031", Toolbar = "#5A5E2D", Selection = "#4B4E28", TextColor = "#F6F7F3", Accent = "#ECF3DC", Separator = "#989D65", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Travertine velvet dusk", "Twilight neutral", Default with { Background = "#7A6A50", Toolbar = "#695D4A", Selection = "#5A5244", TextColor = "#F7F5F3", Accent = "#F6F3E5", Separator = "#A0988B", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Bookcloth velvet dusk", "Twilight study", Default with { Background = "#555B82", Toolbar = "#4F5370", Selection = "#494D61", TextColor = "#F3F3F7", Accent = "#D9D7F1", Separator = "#9294A5", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Marigold slate dusk", "Twilight warm", Default with { Background = "#87672C", Toolbar = "#735929", Selection = "#614C26", TextColor = "#F7F5F3", Accent = "#F4F1E0", Separator = "#A49170", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Peach orchard slate dusk", "Twilight warm", Default with { Background = "#964031", Toolbar = "#823B2E", Selection = "#70362C", TextColor = "#F7F4F3", Accent = "#EED9CE", Separator = "#AB837C", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Crimson silk slate dusk", "Twilight violet & rose", Default with { Background = "#96314C", Toolbar = "#822E44", Selection = "#702C3E", TextColor = "#F7F3F4", Accent = "#EECED0", Separator = "#AB7C89", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Amethyst slate dusk", "Twilight violet & rose", Default with { Background = "#873196", Toolbar = "#752E82", Selection = "#662C70", TextColor = "#F6F3F7", Accent = "#EECEEC", Separator = "#A47CAB", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Periwinkle slate dusk", "Twilight cool", Default with { Background = "#3F39AF", Toolbar = "#3C379A", Selection = "#393587", TextColor = "#F3F3F7", Accent = "#D6CEEE", Separator = "#9290B8", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Glacier slate dusk", "Twilight cool", Default with { Background = "#316A96", Toolbar = "#2E5E82", Selection = "#2C5270", TextColor = "#F3F5F7", Accent = "#E0E7F4", Separator = "#7C97AB", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Sea glass slate dusk", "Twilight cool", Default with { Background = "#27776E", Toolbar = "#23645C", Selection = "#20534D", TextColor = "#F3F7F6", Accent = "#E0F2F4", Separator = "#639C95", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Eucalyptus slate dusk", "Twilight nature", Default with { Background = "#287A46", Toolbar = "#25673D", Selection = "#215634", TextColor = "#F3F7F4", Accent = "#E0F4EB", Separator = "#669D7A", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Olive grove slate dusk", "Twilight nature", Default with { Background = "#557626", Toolbar = "#486223", Selection = "#3C5120", TextColor = "#F5F7F3", Accent = "#E8F4E0", Separator = "#839A63", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Citron slate dusk", "Twilight warm", Default with { Background = "#746C26", Toolbar = "#615A22", Selection = "#504B1F", TextColor = "#F7F6F3", Accent = "#EEF1D7", Separator = "#999462", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Limestone slate dusk", "Twilight neutral", Default with { Background = "#845F43", Toolbar = "#72553E", Selection = "#624B3A", TextColor = "#F7F5F3", Accent = "#F1E7D7", Separator = "#9F9289", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Graphite slate dusk", "Twilight study", Default with { Background = "#435784", Toolbar = "#3E4E72", Selection = "#3A4662", TextColor = "#F3F4F7", Accent = "#CED2EE", Separator = "#89909F", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Honeycomb lacquer dusk", "Twilight warm", Default with { Background = "#706C38", Toolbar = "#5E5B33", Selection = "#4F4D2E", TextColor = "#F7F6F3", Accent = "#EDF1D7", Separator = "#A09C6A", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Copper leaf lacquer dusk", "Twilight warm", Default with { Background = "#705038", Toolbar = "#5E4633", Selection = "#4F3C2E", TextColor = "#F7F5F3", Accent = "#EEE2CE", Separator = "#A0816A", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Hibiscus lacquer dusk", "Twilight violet & rose", Default with { Background = "#733B3A", Toolbar = "#613535", Selection = "#513030", TextColor = "#F7F3F3", Accent = "#EED5CE", Separator = "#A16D6C", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Mauve ribbon lacquer dusk", "Twilight violet & rose", Default with { Background = "#703869", Toolbar = "#5E3358", Selection = "#4F2E4A", TextColor = "#F7F3F6", Accent = "#EECEE3", Separator = "#A06A98", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Cobalt ceramic lacquer dusk", "Twilight cool", Default with { Background = "#543F7D", Toolbar = "#4B3A6B", Selection = "#42365C", TextColor = "#F4F3F7", Accent = "#DFCEEE", Separator = "#8776A7", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Horizon lacquer dusk", "Twilight cool", Default with { Background = "#3A4A73", Toolbar = "#354161", Selection = "#303951", TextColor = "#F3F4F7", Accent = "#CED1EE", Separator = "#6C7BA1", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Lagoon lacquer dusk", "Twilight cool", Default with { Background = "#386770", Toolbar = "#33575E", Selection = "#2E494F", TextColor = "#F3F6F7", Accent = "#CEE2EE", Separator = "#6A97A0", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Mint sprig lacquer dusk", "Twilight nature", Default with { Background = "#38705C", Toolbar = "#335E4F", Selection = "#2E4F43", TextColor = "#F3F7F5", Accent = "#CEEEE9", Separator = "#6AA08D", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Moss lacquer dusk", "Twilight nature", Default with { Background = "#497038", Toolbar = "#405E33", Selection = "#384F2E", TextColor = "#F4F7F3", Accent = "#D1EECE", Separator = "#7AA06A", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Saffron lacquer dusk", "Twilight warm", Default with { Background = "#667038", Toolbar = "#565E33", Selection = "#494F2E", TextColor = "#F6F7F3", Accent = "#EAF3DC", Separator = "#96A06A", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Clay tablet lacquer dusk", "Twilight neutral", Default with { Background = "#615A48", Toolbar = "#514C40", Selection = "#434139", TextColor = "#F7F6F3", Accent = "#EEEBCE", Separator = "#918A78", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Tracing vellum lacquer dusk", "Twilight study", Default with { Background = "#484962", Toolbar = "#414252", Selection = "#3A3B45", TextColor = "#F3F3F7", Accent = "#D3CEEE", Separator = "#797A92", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Brasswork wool dusk", "Twilight warm", Default with { Background = "#7F6931", Toolbar = "#6C5A2E", Selection = "#5B4D2A", TextColor = "#F7F6F3", Accent = "#F3F1DC", Separator = "#A3946F", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Salmon stone wool dusk", "Twilight warm", Default with { Background = "#A55640", Toolbar = "#91503D", Selection = "#804A3B", TextColor = "#F7F4F3", Accent = "#F7EFE9", Separator = "#B7988F", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Rosewood wool dusk", "Twilight violet & rose", Default with { Background = "#A54054", Toolbar = "#913D4E", Selection = "#803B48", TextColor = "#F7F3F4", Accent = "#F3DCDC", Separator = "#B78F97", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Iris petal wool dusk", "Twilight violet & rose", Default with { Background = "#9D40A5", Toolbar = "#8A3D91", Selection = "#7A3B80", TextColor = "#F6F3F7", Accent = "#F6E5F4", Separator = "#B48FB7", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Ultramarine wool dusk", "Twilight cool", Default with { Background = "#4C40A5", Toolbar = "#473D91", Selection = "#433B80", TextColor = "#F3F3F7", Accent = "#D8CEEE", Separator = "#948FB7", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Kingfisher wool dusk", "Twilight cool", Default with { Background = "#3E6F9F", Toolbar = "#3B638B", Selection = "#38597A", TextColor = "#F3F5F7", Accent = "#EEF1F9", Separator = "#8A9FB4", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Jade glaze wool dusk", "Twilight cool", Default with { Background = "#2E7673", Toolbar = "#2A6360", Selection = "#265351", TextColor = "#F3F7F6", Accent = "#E5F3F6", Separator = "#679E9B", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Malachite wool dusk", "Twilight nature", Default with { Background = "#2F794F", Toolbar = "#2B6645", Selection = "#27563B", TextColor = "#F3F7F5", Accent = "#E0F4ED", Separator = "#6AA081", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Sage leaf wool dusk", "Twilight nature", Default with { Background = "#53762E", Toolbar = "#48632A", Selection = "#3D5326", TextColor = "#F5F7F3", Accent = "#EAF6E5", Separator = "#839E67", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Canary wool dusk", "Twilight warm", Default with { Background = "#706E2C", Toolbar = "#5E5C28", Selection = "#4D4C24", TextColor = "#F7F7F3", Accent = "#EFF3DC", Separator = "#9A9863", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Pumice wool dusk", "Twilight neutral", Default with { Background = "#81674C", Toolbar = "#705B47", Selection = "#605141", TextColor = "#F7F5F3", Accent = "#F6F1E5", Separator = "#A1978D", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Archive wool dusk", "Twilight study", Default with { Background = "#556491", Toolbar = "#505C7F", Selection = "#4B546F", TextColor = "#F3F4F7", Accent = "#E5E5F6", Separator = "#9A9FAC", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Ambergris inkwash dusk", "Twilight warm", Default with { Background = "#6D7020", Toolbar = "#5A5C1D", Selection = "#494B1A", TextColor = "#F7F7F3", Accent = "#EDF3DC", Separator = "#91935E", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Paprika inkwash dusk", "Twilight warm", Default with { Background = "#926129", Toolbar = "#7D5527", Selection = "#6B4A25", TextColor = "#F7F5F3", Accent = "#F4EFE0", Separator = "#A78F75", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Carmine inkwash dusk", "Twilight violet & rose", Default with { Background = "#93362A", Toolbar = "#7E3227", Selection = "#6C2D25", TextColor = "#F7F3F3", Accent = "#EED8CE", Separator = "#A77C76", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Heather inkwash dusk", "Twilight violet & rose", Default with { Background = "#932A7B", Toolbar = "#7E276A", Selection = "#6C255C", TextColor = "#F7F3F6", Accent = "#EECEE0", Separator = "#A7769C", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Sapphire inkwash dusk", "Twilight cool", Default with { Background = "#602EA2", Toolbar = "#562C8C", Selection = "#4D2A7A", TextColor = "#F5F3F7", Accent = "#E2CEEE", Separator = "#9581AF", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Denim inkwash dusk", "Twilight cool", Default with { Background = "#2D42A0", Toolbar = "#2B3D8B", Selection = "#293878", TextColor = "#F3F4F7", Accent = "#CECEEE", Separator = "#8088AE", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Turquoise inkwash dusk", "Twilight cool", Default with { Background = "#297490", Toolbar = "#26657B", Selection = "#245769", TextColor = "#F3F6F7", Accent = "#E9F1F7", Separator = "#7498A6", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Cedar leaf inkwash dusk", "Twilight nature", Default with { Background = "#227863", Toolbar = "#1F6453", Selection = "#1C5245", TextColor = "#F3F7F6", Accent = "#DCF3F1", Separator = "#62998B", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Chartreuse inkwash dusk", "Twilight nature", Default with { Background = "#347B23", Toolbar = "#2E6720", Selection = "#29551D", TextColor = "#F4F7F3", Accent = "#E5F6E5", Separator = "#6F9C63", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Ochre inkwash dusk", "Twilight warm", Default with { Background = "#5C7321", Toolbar = "#4D5F1E", Selection = "#3F4E1B", TextColor = "#F6F7F3", Accent = "#E7F3DC", Separator = "#86955F", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Flint inkwash dusk", "Twilight neutral", Default with { Background = "#786C36", Toolbar = "#665C32", Selection = "#564E2D", TextColor = "#F7F6F3", Accent = "#F2F3DC", Separator = "#948F7C", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Blueprint inkwash dusk", "Twilight study", Default with { Background = "#45408F", Toolbar = "#413C7C", Selection = "#3C386B", TextColor = "#F3F3F7", Accent = "#D6CEEE", Separator = "#8F8EA2", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Wheatfield canvas dusk", "Twilight warm", Default with { Background = "#8B6141", Toolbar = "#78573D", Selection = "#684D39", TextColor = "#F7F5F3", Accent = "#F4EDE0", Separator = "#AD937F", Typography = new WorkspaceTypography("Century Gothic", "Constantia", "Consolas", "Georgia", "Consolas") }),
            ("Sunbaked tile canvas dusk", "Twilight warm", Default with { Background = "#8B4146", Toolbar = "#783D41", Selection = "#68393C", TextColor = "#F7F3F3", Accent = "#EED2CE", Separator = "#AD7F83", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Cambria", "Courier New") }),
            ("Mulberry canvas dusk", "Twilight violet & rose", Default with { Background = "#8B4165", Toolbar = "#783D5A", Selection = "#683950", TextColor = "#F7F3F5", Accent = "#EECED7", Separator = "#AD7F96", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Lilac smoke canvas dusk", "Twilight violet & rose", Default with { Background = "#70418B", Toolbar = "#623D78", Selection = "#573968", TextColor = "#F5F3F7", Accent = "#E8CEEE", Separator = "#9D7FAD", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Aster canvas dusk", "Twilight cool", Default with { Background = "#414E8B", Toolbar = "#3D4778", Selection = "#394168", TextColor = "#F3F4F7", Accent = "#CFCEEE", Separator = "#7F87AD", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Source Code Pro", "Cambria", "Source Code Pro") }),
            ("Tidal chart canvas dusk", "Twilight cool", Default with { Background = "#3D7382", Toolbar = "#396470", Selection = "#355660", TextColor = "#F3F6F7", Accent = "#E9F1F7", Separator = "#789EA9", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Petrol glass canvas dusk", "Twilight cool", Default with { Background = "#387762", Toolbar = "#336555", Selection = "#2F5548", TextColor = "#F3F7F5", Accent = "#E0F4F1", Separator = "#6EA291", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Spruce canvas dusk", "Twilight nature", Default with { Background = "#397942", Toolbar = "#34663C", Selection = "#305735", TextColor = "#F3F7F4", Accent = "#E5F6EB", Separator = "#6FA377", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Meadow canvas dusk", "Twilight nature", Default with { Background = "#647035", Toolbar = "#555E30", Selection = "#484F2B", TextColor = "#F6F7F3", Accent = "#E9F3DC", Separator = "#939E68", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Pollen canvas dusk", "Twilight warm", Default with { Background = "#7E693B", Toolbar = "#6C5B37", Selection = "#5C4F33", TextColor = "#F7F5F3", Accent = "#F3F0DC", Separator = "#A69674", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Public Sans", "IBM Plex Mono") }),
            ("Pebble canvas dusk", "Twilight neutral", Default with { Background = "#785C54", Toolbar = "#68534D", Selection = "#594B47", TextColor = "#F7F4F3", Accent = "#EFDFD2", Separator = "#A1918C", Typography = new WorkspaceTypography("Candara", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            // Regular balanced twelve-theme tax.
            ("Frosted lemon meringue", "Light warm", Default with { Background = "#F9F8F1", Toolbar = "#F2EFE3", Selection = "#EAE7D7", TextColor = "#312D1C", Accent = "#5C521F", Separator = "#AAA174", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Ice opal manuscript", "Light cool", Default with { Background = "#F1F5F9", Toolbar = "#E3EBF2", Selection = "#D7E0EA", TextColor = "#1C2631", Accent = "#1F3D5C", Separator = "#748FAA", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Moonflower stationery", "Light violet & rose", Default with { Background = "#F9F1F7", Toolbar = "#F2E3EE", Selection = "#EAD7E5", TextColor = "#311C2C", Accent = "#5C1F4D", Separator = "#AA749C", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Black cherry terminal", "Near black", Default with { Background = "#210D15", Toolbar = "#160B10", Selection = "#321A24", TextColor = "#F6EFF2", Accent = "#ECC6D6", Separator = "#7B4C5F", Typography = new WorkspaceTypography("Bahnschrift", "Sora", "Cascadia Mono", "Aptos", "Cascadia Code") }),
            ("Deep fjord observatory", "Cool", Default with { Background = "#0D1821", Toolbar = "#0B1116", Selection = "#1A2732", TextColor = "#EFF3F6", Accent = "#C6DBEC", Separator = "#4C667B", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Espresso marginalia", "Study", Default with { Background = "#21170D", Toolbar = "#16110B", Selection = "#32271A", TextColor = "#F6F2EF", Accent = "#ECD9C6", Separator = "#7B644C", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Newsprint frost dawn", "Twilight study", Default with { Background = "#B1BDC9", Toolbar = "#C0C9D0", Selection = "#CFD4D8", TextColor = "#191F24", Accent = "#1B2B4B", Separator = "#818D98", Typography = new WorkspaceTypography("Trebuchet MS", "Barlow", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Sundial glass dawn", "Twilight warm", Default with { Background = "#D8CA92", Toolbar = "#DCD1A5", Selection = "#E0D8B8", TextColor = "#242219", Accent = "#4B4B1B", Separator = "#A0956A", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Terracotta glass dawn", "Twilight warm", Default with { Background = "#D8A792", Toolbar = "#DCB6A5", Selection = "#E0C4B8", TextColor = "#241C19", Accent = "#4B331B", Separator = "#A07A6A", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Courier Prime", "Baskerville", "Courier Prime") }),
            ("Newsprint canvas dusk", "Twilight study", Default with { Background = "#546778", Toolbar = "#4D5B68", Selection = "#475159", TextColor = "#F3F5F7", Accent = "#E0E7F4", Separator = "#8C97A1", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Sundial satin dusk", "Twilight warm", Default with { Background = "#7B6B2C", Toolbar = "#685B29", Selection = "#574D25", TextColor = "#F7F6F3", Accent = "#F3F3DC", Separator = "#9F9469", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Terracotta satin dusk", "Twilight warm", Default with { Background = "#8E4F33", Toolbar = "#7B4730", Selection = "#693F2D", TextColor = "#F7F4F3", Accent = "#EEDECE", Separator = "#A98879", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Iosevka", "Garamond", "Iosevka") }),
            ("Midnight copperplate", "Near black", Default with { Background = "#19120F", Toolbar = "#120E0C", Selection = "#32241E", TextColor = "#FFF0DE", Accent = "#FFCE9C", Separator = "#7C5F4B", Typography = new WorkspaceTypography("Cambria", "Bodoni MT", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Deep plum neon", "Violet & rose", Default with { Background = "#171329", Toolbar = "#110E20", Selection = "#30233D", TextColor = "#F8EFFF", Accent = "#F5B9FF", Separator = "#77558D", Typography = new WorkspaceTypography("Century Gothic", "Cinzel", "Iosevka", "Garamond", "Iosevka") }),
            ("Carbon seaweed", "Nature", Default with { Background = "#101D19", Toolbar = "#0B1713", Selection = "#25382B", TextColor = "#F0F9E9", Accent = "#C4F3A5", Separator = "#547864", Typography = new WorkspaceTypography("Candara", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Vanilla glacier ceramic", "Light cool", Default with { Background = "#F4F9FF", Toolbar = "#E8F2F9", Selection = "#DCE8F3", TextColor = "#1B3045", Accent = "#205174", Separator = "#7896AF", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Consolas", "Tahoma", "Consolas") }),
            ("Pearl daffodil stationery", "Light warm", Default with { Background = "#FFFCE8", Toolbar = "#F8F3D9", Selection = "#F2EBC8", TextColor = "#362E16", Accent = "#645014", Separator = "#AA9C66", Typography = new WorkspaceTypography("Gill Sans MT", "Cooper Black", "Courier Prime", "Georgia", "Courier Prime") }),
            ("Powdered rose cameo", "Light violet & rose", Default with { Background = "#FFF4F6", Toolbar = "#F7E9EE", Selection = "#EEDDE7", TextColor = "#402435", Accent = "#762D52", Separator = "#B28A9D", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Lagoon glazed tile dawn", "Twilight cool", Default with { Background = "#93C5CC", Toolbar = "#A9D3D8", Selection = "#BBDDE0", TextColor = "#163339", Accent = "#12434B", Separator = "#65969D", Typography = new WorkspaceTypography("Trebuchet MS", "Exo 2", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Olive linen swatch dawn", "Twilight nature", Default with { Background = "#C1C5A0", Toolbar = "#CCD0B1", Selection = "#D7DABF", TextColor = "#2C331A", Accent = "#414B19", Separator = "#8B9271", Typography = new WorkspaceTypography("Public Sans", "Bree Serif", "IBM Plex Mono", "Book Antiqua", "IBM Plex Mono") }),
            ("Rose clay fresco dawn", "Twilight violet & rose", Default with { Background = "#D2A7B5", Toolbar = "#DCBAC5", Selection = "#E5CAD3", TextColor = "#3E2330", Accent = "#57203C", Separator = "#A37788", Typography = new WorkspaceTypography("Optima", "Fraunces", "Source Code Pro", "Garamond", "Source Code Pro") }),
            ("Darkroom ruby dusk", "Twilight violet & rose", Default with { Background = "#6B404D", Toolbar = "#5A3640", Selection = "#4B2B35", TextColor = "#FFF4F6", Accent = "#FFD6DF", Separator = "#9F7481", Typography = new WorkspaceTypography("Quicksand", "Playfair Display", "Commit Mono", "Georgia", "Commit Mono") }),
            ("Graphite sonar dusk", "Twilight neutral", Default with { Background = "#505D64", Toolbar = "#434F56", Selection = "#39444A", TextColor = "#F7FBFF", Accent = "#D3ECF6", Separator = "#82949C", Typography = new WorkspaceTypography("Bahnschrift", "Barlow", "JetBrains Mono", "Aptos", "JetBrains Mono") }),
            ("Bronze herbarium dusk", "Twilight warm", Default with { Background = "#605E3D", Toolbar = "#515035", Selection = "#45442D", TextColor = "#FFFBE8", Accent = "#F4F0C1", Separator = "#96936B", Typography = new WorkspaceTypography("Verdana", "Constantia", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Basalt fountain pen", "Near black", Default with { Background = "#141A1E", Toolbar = "#101417", Selection = "#252F35", TextColor = "#EEF9FF", Accent = "#B4E7F5", Separator = "#567580", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Black fig jam", "Violet & rose", Default with { Background = "#201422", Toolbar = "#180F1A", Selection = "#352537", TextColor = "#FFEFFA", Accent = "#F8BEEB", Separator = "#805E80", Typography = new WorkspaceTypography("Candara", "Fraunces", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Evergreen type case", "Nature", Default with { Background = "#132119", Toolbar = "#0E1912", Selection = "#26382A", TextColor = "#F0FAE9", Accent = "#C8F5B6", Separator = "#50745A", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Fira Code", "Book Antiqua", "Fira Code") }),
            ("Frosted peppermint porcelain", "Light nature", Default with { Background = "#F2FCF7", Toolbar = "#E5F4EB", Selection = "#DAECE3", TextColor = "#203B2D", Accent = "#265F44", Separator = "#83AA95", Typography = new WorkspaceTypography("Trebuchet MS", "Bitter", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Champagne index card", "Light warm", Default with { Background = "#FFF8EC", Toolbar = "#F8EEDC", Selection = "#F0E4CD", TextColor = "#3B2D1D", Accent = "#654317", Separator = "#AD9979", Typography = new WorkspaceTypography("Gill Sans MT", "Constantia", "Courier Prime", "Constantia", "Courier Prime") }),
            ("Arctic lavender chalk", "Light violet & rose", Default with { Background = "#F5F3FF", Toolbar = "#ECE9FA", Selection = "#E3DFF3", TextColor = "#302744", Accent = "#514079", Separator = "#9B90B5", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Iosevka", "Literata", "Iosevka") }),
            ("Celadon mosaic dawn", "Twilight nature", Default with { Background = "#A8C5B0", Toolbar = "#B9D2C0", Selection = "#CADFD0", TextColor = "#21372A", Accent = "#28533A", Separator = "#789782", Typography = new WorkspaceTypography("Public Sans", "Alegreya", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Pressed violet paper dawn", "Twilight violet & rose", Default with { Background = "#B8ADD0", Toolbar = "#C9BFDB", Selection = "#D8CFE7", TextColor = "#302541", Accent = "#4A2D65", Separator = "#8D7EA7", Typography = new WorkspaceTypography("Century Gothic", "Marcellus", "Source Code Pro", "Garamond", "Source Code Pro") }),
            ("Antique apricot tile dawn", "Twilight warm", Default with { Background = "#D0AE91", Toolbar = "#DCBFA5", Selection = "#E7CEB9", TextColor = "#382719", Accent = "#5A341B", Separator = "#A08063", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Georgia", "Courier New") }),
            ("Juniper railway dusk", "Twilight nature", Default with { Background = "#3F6251", Toolbar = "#365546", Selection = "#2C473A", TextColor = "#F5FFF6", Accent = "#C7F2CF", Separator = "#709783", Typography = new WorkspaceTypography("Bahnschrift", "Barlow", "JetBrains Mono", "Aptos", "JetBrains Mono") }),
            ("Damson velvet theatre dusk", "Twilight violet & rose", Default with { Background = "#67445E", Toolbar = "#593951", Selection = "#4B3044", TextColor = "#FFF4FD", Accent = "#FBD5F4", Separator = "#99778F", Typography = new WorkspaceTypography("Jost", "Playfair Display", "Geist Mono", "Lora", "Geist Mono") }),
            ("Slate observatory dusk", "Twilight cool", Default with { Background = "#465B70", Toolbar = "#3C4E60", Selection = "#324251", TextColor = "#F5F9FF", Accent = "#D1E8FF", Separator = "#8197AF", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Obsidian library stamp", "Near black", Default with { Background = "#171B24", Toolbar = "#10141D", Selection = "#2A3240", TextColor = "#EFF5FF", Accent = "#B9DFFF", Separator = "#52687E", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Midnight mulled wine", "Violet & rose", Default with { Background = "#25131E", Toolbar = "#1B0D16", Selection = "#3B2532", TextColor = "#FFF0F8", Accent = "#FFC5D9", Separator = "#795164", Typography = new WorkspaceTypography("Candara", "Fraunces", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Forest enamel terminal", "Nature", Default with { Background = "#10231E", Toolbar = "#0C1A17", Selection = "#253B31", TextColor = "#EDF9F3", Accent = "#B5EFCF", Separator = "#537D69", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Fira Code", "Book Antiqua", "Fira Code") }),
            ("Clouded sapphire porcelain", "Light cool", Default with { Background = "#F3F8FE", Toolbar = "#E8EFF9", Selection = "#DCE6F4", TextColor = "#23344C", Accent = "#274F7A", Separator = "#839DBB", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Consolas", "Tahoma", "Consolas") }),
            ("Buttercream folio", "Light warm", Default with { Background = "#FFF8E4", Toolbar = "#F8F0D8", Selection = "#F1E6C5", TextColor = "#372C15", Accent = "#63460E", Separator = "#A79562", Typography = new WorkspaceTypography("Gill Sans MT", "Constantia", "Courier Prime", "Constantia", "Courier Prime") }),
            ("Peony silk paper", "Light violet & rose", Default with { Background = "#FFF4F7", Toolbar = "#F8E9EF", Selection = "#EFDFE8", TextColor = "#3B2333", Accent = "#71264B", Separator = "#B48C9E", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Iosevka", "Literata", "Iosevka") }),
            ("Blue hydrangea wash dawn", "Twilight cool", Default with { Background = "#A4B7D1", Toolbar = "#B6C6DC", Selection = "#C8D4E6", TextColor = "#24334C", Accent = "#2C416B", Separator = "#788DA9", Typography = new WorkspaceTypography("Public Sans", "Alegreya", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Pear orchard linen dawn", "Twilight nature", Default with { Background = "#B9CBA4", Toolbar = "#C7D7B6", Selection = "#D4E0C7", TextColor = "#29371C", Accent = "#3C5121", Separator = "#84976B", Typography = new WorkspaceTypography("Century Gothic", "Marcellus", "Source Code Pro", "Garamond", "Source Code Pro") }),
            ("Rose quartz plaster dawn", "Twilight violet & rose", Default with { Background = "#D1A8BD", Toolbar = "#DCB9CB", Selection = "#E8CCDA", TextColor = "#3C2235", Accent = "#61274C", Separator = "#A47B91", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Georgia", "Courier New") }),
            ("Rainy harbour dusk", "Twilight cool", Default with { Background = "#405A69", Toolbar = "#354C59", Selection = "#2C3E49", TextColor = "#F5FBFF", Accent = "#C9EBFF", Separator = "#7893A2", Typography = new WorkspaceTypography("Bahnschrift", "Barlow", "JetBrains Mono", "Aptos", "JetBrains Mono") }),
            ("Mulberry velvet atlas dusk", "Twilight violet & rose", Default with { Background = "#65445E", Toolbar = "#553B50", Selection = "#483145", TextColor = "#FFF5FC", Accent = "#FBD5F3", Separator = "#98748E", Typography = new WorkspaceTypography("Jost", "Playfair Display", "Geist Mono", "Lora", "Geist Mono") }),
            ("Olive bronze chronicle dusk", "Twilight warm", Default with { Background = "#625B3D", Toolbar = "#524C34", Selection = "#45412C", TextColor = "#FFF9E6", Accent = "#F8EDB7", Separator = "#93896B", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Nightshade printing press", "Near black", Default with { Background = "#191321", Toolbar = "#120E19", Selection = "#2D2338", TextColor = "#F9F0FF", Accent = "#E0C1FF", Separator = "#746085", Typography = new WorkspaceTypography("Aptos", "Cinzel", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Midnight ocean brass", "Cool", Default with { Background = "#111F28", Toolbar = "#0C171E", Selection = "#263944", TextColor = "#EDF8FF", Accent = "#BDE4FC", Separator = "#537889", Typography = new WorkspaceTypography("Bahnschrift", "Barlow", "JetBrains Mono", "Aptos", "JetBrains Mono") }),
            ("Smoked cinnamon ink", "Warm", Default with { Background = "#241810", Toolbar = "#1A100C", Selection = "#392B20", TextColor = "#FFF3E5", Accent = "#FFD2A3", Separator = "#80634E", Typography = new WorkspaceTypography("Candara", "Rockwell", "Courier Prime", "Georgia", "Courier Prime") }),
            ("White jade sketchbook", "Light nature", Default with { Background = "#F4FBF4", Toolbar = "#E8F3E9", Selection = "#DCEBDD", TextColor = "#263C2B", Accent = "#355D3D", Separator = "#89A68B", Typography = new WorkspaceTypography("Corbel", "Alegreya", "Fira Code", "Alegreya", "Fira Code") }),
            ("Almond lace stationery", "Light warm", Default with { Background = "#FFFAEE", Toolbar = "#F7EFDD", Selection = "#EFE4CD", TextColor = "#3D3020", Accent = "#684720", Separator = "#AD9979", Typography = new WorkspaceTypography("Gill Sans MT", "Constantia", "Courier New", "Constantia", "Courier New") }),
            ("Frosted lilac meringue", "Light violet & rose", Default with { Background = "#F9F4FF", Toolbar = "#EFE8F9", Selection = "#E6DEF2", TextColor = "#332640", Accent = "#5A3D7D", Separator = "#A38CB9", Typography = new WorkspaceTypography("Jost", "Playfair Display", "Iosevka", "Lora", "Iosevka") }),
            ("Morning mist porcelain dawn", "Twilight cool", Default with { Background = "#A7C0D4", Toolbar = "#B9CFDF", Selection = "#CADCE9", TextColor = "#25374B", Accent = "#24476B", Separator = "#7C93AA", Typography = new WorkspaceTypography("Tahoma", "Sora", "Cascadia Mono", "Tahoma", "Cascadia Mono") }),
            ("Marzipan olive dawn", "Twilight nature", Default with { Background = "#BEC6A1", Toolbar = "#CCD2B3", Selection = "#D8DDC2", TextColor = "#30381F", Accent = "#43521C", Separator = "#8C9773", Typography = new WorkspaceTypography("Century Gothic", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Raspberry plaster dawn", "Twilight violet & rose", Default with { Background = "#D0A9C1", Toolbar = "#DDBBD0", Selection = "#E7CEDF", TextColor = "#3A2336", Accent = "#582B53", Separator = "#A27B99", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Victor Mono", "Literata", "Victor Mono") }),
            ("Deep teal railway dusk", "Twilight cool", Default with { Background = "#3C6065", Toolbar = "#345257", Selection = "#2A4247", TextColor = "#F2FCFF", Accent = "#C6F2F4", Separator = "#71989D", Typography = new WorkspaceTypography("Trebuchet MS", "Exo 2", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Plum leather folio dusk", "Twilight violet & rose", Default with { Background = "#67495D", Toolbar = "#583E4F", Selection = "#493343", TextColor = "#FFF6FC", Accent = "#FAD7F0", Separator = "#997B90", Typography = new WorkspaceTypography("Public Sans", "Cormorant Garamond", "IBM Plex Mono", "Garamond", "IBM Plex Mono") }),
            ("Burnished ochre wool dusk", "Twilight warm", Default with { Background = "#66583D", Toolbar = "#564B34", Selection = "#483F2C", TextColor = "#FFF9E8", Accent = "#F9EAC1", Separator = "#98896B", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Source Code Pro", "Georgia", "Source Code Pro") }),
            ("Blackened titanium desk", "Near black", Default with { Background = "#11171B", Toolbar = "#0C1216", Selection = "#242F35", TextColor = "#E9F6FF", Accent = "#A9E5F8", Separator = "#4C6874", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Mulled blackberry ink", "Violet & rose", Default with { Background = "#211225", Toolbar = "#180D1C", Selection = "#35223A", TextColor = "#FFF1FE", Accent = "#F4C5FA", Separator = "#775782", Typography = new WorkspaceTypography("Candara", "Fraunces", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Deep cypress library", "Nature", Default with { Background = "#10231A", Toolbar = "#0C1912", Selection = "#243A2B", TextColor = "#EFFBE8", Accent = "#C0EFAE", Separator = "#51765B", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Fira Code", "Book Antiqua", "Fira Code") }),
            ("Glacier pearl desktop", "Light cool", Default with { Background = "#F4FAFF", Toolbar = "#E7F1F9", Selection = "#DCEAF6", TextColor = "#20354D", Accent = "#23547E", Separator = "#819CB4", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Consolas", "Tahoma", "Consolas") }),
            ("Warm vanilla typescript", "Light warm", Default with { Background = "#FFFAEA", Toolbar = "#F8F0D8", Selection = "#F0E6CB", TextColor = "#392E19", Accent = "#654710", Separator = "#AA9974", Typography = new WorkspaceTypography("Gill Sans MT", "Constantia", "Courier Prime", "Constantia", "Courier Prime") }),
            ("Orchid icing paper", "Light violet & rose", Default with { Background = "#F9F4FF", Toolbar = "#F0E8F9", Selection = "#E7DFF3", TextColor = "#342741", Accent = "#5B3B7B", Separator = "#A38DBA", Typography = new WorkspaceTypography("Jost", "Playfair Display", "Iosevka", "Lora", "Iosevka") }),
            ("Morning fjord enamel dawn", "Twilight cool", Default with { Background = "#A2C0CE", Toolbar = "#B4CFDA", Selection = "#C7DDE4", TextColor = "#1F3541", Accent = "#204957", Separator = "#7896A4", Typography = new WorkspaceTypography("Trebuchet MS", "Exo 2", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Tea leaf parchment dawn", "Twilight nature", Default with { Background = "#BBC7A3", Toolbar = "#C9D3B4", Selection = "#D7DFC4", TextColor = "#2C371D", Accent = "#405322", Separator = "#899771", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Rosewater ceramic dawn", "Twilight violet & rose", Default with { Background = "#D1ABBB", Toolbar = "#DDBDCA", Selection = "#E8D0D9", TextColor = "#3E2632", Accent = "#612A48", Separator = "#A47C90", Typography = new WorkspaceTypography("Century Gothic", "Marcellus", "Source Code Pro", "Garamond", "Source Code Pro") }),
            ("Harbour basalt dusk", "Twilight cool", Default with { Background = "#425D69", Toolbar = "#384F59", Selection = "#2E4149", TextColor = "#F4FCFF", Accent = "#C8EBF8", Separator = "#7995A0", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Damson brocade dusk", "Twilight violet & rose", Default with { Background = "#67445E", Toolbar = "#593B51", Selection = "#493245", TextColor = "#FFF5FE", Accent = "#F8D5F4", Separator = "#99758F", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Commit Mono", "Literata", "Commit Mono") }),
            ("Antique olive vellum dusk", "Twilight warm", Default with { Background = "#635C3D", Toolbar = "#554E34", Selection = "#46422C", TextColor = "#FFF9E6", Accent = "#F7EDBA", Separator = "#958B6C", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Georgia", "Courier New") }),
            ("Black walnut inkstone", "Near black", Default with { Background = "#181B20", Toolbar = "#101318", Selection = "#292F38", TextColor = "#EEF4FF", Accent = "#C2E3FF", Separator = "#546B81", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Night orchid lacquer", "Violet & rose", Default with { Background = "#21152A", Toolbar = "#190F20", Selection = "#34243F", TextColor = "#FCF1FF", Accent = "#EBC7FF", Separator = "#745784", Typography = new WorkspaceTypography("Candara", "Fraunces", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Deep spruce enamel", "Nature", Default with { Background = "#11231B", Toolbar = "#0C1914", Selection = "#25392C", TextColor = "#F0FBEA", Accent = "#C2EDAF", Separator = "#507660", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Fira Code", "Book Antiqua", "Fira Code") }),
            ("Silver rain stationery", "Light cool", Default with { Background = "#F3F9FC", Toolbar = "#E7F1F7", Selection = "#DCE9F2", TextColor = "#20364A", Accent = "#27537A", Separator = "#819BAD", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Consolas", "Tahoma", "Consolas") }),
            ("Eggnog manuscript", "Light warm", Default with { Background = "#FFF9E9", Toolbar = "#F8EFDA", Selection = "#F0E6CA", TextColor = "#382C18", Accent = "#62440D", Separator = "#A9966D", Typography = new WorkspaceTypography("Gill Sans MT", "Constantia", "Courier Prime", "Constantia", "Courier Prime") }),
            ("Pink opal ledger", "Light violet & rose", Default with { Background = "#FFF4F8", Toolbar = "#F8E9F1", Selection = "#EFDFE8", TextColor = "#3C2434", Accent = "#72274E", Separator = "#B48D9F", Typography = new WorkspaceTypography("Jost", "Playfair Display", "Iosevka", "Lora", "Iosevka") }),
            ("Seafoam lithograph dawn", "Twilight cool", Default with { Background = "#A1C4CA", Toolbar = "#B5D2D6", Selection = "#C8DFE2", TextColor = "#21363B", Accent = "#244A51", Separator = "#77979B", Typography = new WorkspaceTypography("Trebuchet MS", "Exo 2", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Golden sage linen dawn", "Twilight nature", Default with { Background = "#C2C8A2", Toolbar = "#CDD4B4", Selection = "#D9DFC5", TextColor = "#30381F", Accent = "#42521C", Separator = "#899775", Typography = new WorkspaceTypography("Public Sans", "Bitter", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Peach cameo plaster dawn", "Twilight warm", Default with { Background = "#D4AF9F", Toolbar = "#DFC0B2", Selection = "#E9D1C5", TextColor = "#40291F", Accent = "#633B28", Separator = "#A98170", Typography = new WorkspaceTypography("Century Gothic", "Marcellus", "Source Code Pro", "Garamond", "Source Code Pro") }),
            ("Atlantic storm cloth dusk", "Twilight cool", Default with { Background = "#425D71", Toolbar = "#384F60", Selection = "#2E414F", TextColor = "#F4FAFF", Accent = "#CBE8FF", Separator = "#7894AA", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Blackcurrant tapestry dusk", "Twilight violet & rose", Default with { Background = "#694760", Toolbar = "#593B51", Selection = "#4A3244", TextColor = "#FFF4FE", Accent = "#FAD5F2", Separator = "#99788E", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Commit Mono", "Literata", "Commit Mono") }),
            ("Old brass parchment dusk", "Twilight warm", Default with { Background = "#655B3D", Toolbar = "#554D34", Selection = "#46402C", TextColor = "#FFF9E5", Accent = "#F8EDB7", Separator = "#96896C", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "Courier New", "Georgia", "Courier New") }),
            ("Coal blue fountain pen", "Near black", Default with { Background = "#121B25", Toolbar = "#0D141D", Selection = "#243244", TextColor = "#F0F7FF", Accent = "#B9DEFF", Separator = "#56748F", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Dark cherrywood ledger", "Warm", Default with { Background = "#28171B", Toolbar = "#1D1013", Selection = "#3B262C", TextColor = "#FFF1EF", Accent = "#FFC6BD", Separator = "#80575C", Typography = new WorkspaceTypography("Cambria", "Baskerville", "Courier Prime", "Georgia", "Courier Prime") }),
            ("Pine tar sketchbook", "Nature", Default with { Background = "#14231E", Toolbar = "#0E1915", Selection = "#27382F", TextColor = "#EDF8EE", Accent = "#BBE8C6", Separator = "#577761", Typography = new WorkspaceTypography("Candara", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Ice mint notepaper", "Light nature", Default with { Background = "#F2FCF8", Toolbar = "#E6F4ED", Selection = "#D9EBE2", TextColor = "#233B31", Accent = "#255841", Separator = "#83A899", Typography = new WorkspaceTypography("Trebuchet MS", "Sora", "Consolas", "Aptos", "Consolas") }),
            ("Vanilla sand ceramic", "Light warm", Default with { Background = "#FFF9ED", Toolbar = "#F8EFD9", Selection = "#F0E5CA", TextColor = "#382B19", Accent = "#68491C", Separator = "#A99776", Typography = new WorkspaceTypography("Gill Sans MT", "Constantia", "Courier New", "Constantia", "Courier New") }),
            ("Violet pearl folio", "Light violet & rose", Default with { Background = "#F9F4FF", Toolbar = "#EFE7FA", Selection = "#E5DDF3", TextColor = "#342641", Accent = "#59387B", Separator = "#A28EB8", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Iosevka", "Literata", "Iosevka") }),
            ("Foggy denim paper dawn", "Twilight cool", Default with { Background = "#A4BAD1", Toolbar = "#B6C9DD", Selection = "#C7D6E7", TextColor = "#25364D", Accent = "#28466B", Separator = "#7B90AC", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Geist Mono", "Public Sans", "Geist Mono") }),
            ("Celery ceramic dawn", "Twilight nature", Default with { Background = "#BDC8A5", Toolbar = "#CBD4B6", Selection = "#D8E0C6", TextColor = "#2E381D", Accent = "#40521F", Separator = "#899772", Typography = new WorkspaceTypography("Century Gothic", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Blush limestone dawn", "Twilight violet & rose", Default with { Background = "#D3ABBA", Toolbar = "#DFBCC9", Selection = "#E9CED9", TextColor = "#3C2433", Accent = "#642A49", Separator = "#A57B90", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Victor Mono", "Garamond", "Victor Mono") }),
            ("Petrol bookbinding dusk", "Twilight cool", Default with { Background = "#415D68", Toolbar = "#374F59", Selection = "#2C4149", TextColor = "#F2FBFF", Accent = "#C5EBF9", Separator = "#77939F", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Crushed plum velvet dusk", "Twilight violet & rose", Default with { Background = "#68445F", Toolbar = "#583950", Selection = "#492F43", TextColor = "#FFF5FE", Accent = "#FBD8F4", Separator = "#99748E", Typography = new WorkspaceTypography("Optima", "Marcellus", "Source Code Pro", "Lora", "Source Code Pro") }),
            ("Amber olive atlas dusk", "Twilight warm", Default with { Background = "#645B3E", Toolbar = "#544C35", Selection = "#45402D", TextColor = "#FFF9E6", Accent = "#F8EDB9", Separator = "#95886B", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "JetBrains Mono", "Georgia", "JetBrains Mono") }),
            ("Coal blue observatory", "Near black", Default with { Background = "#111923", Toolbar = "#0D131B", Selection = "#243140", TextColor = "#F0F7FF", Accent = "#BFE1FF", Separator = "#56718A", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black rose inkstone", "Violet & rose", Default with { Background = "#24141F", Toolbar = "#1B0E18", Selection = "#382634", TextColor = "#FFF1FA", Accent = "#F8C5E2", Separator = "#805A73", Typography = new WorkspaceTypography("Cambria", "Baskerville", "Courier Prime", "Georgia", "Courier Prime") }),
            ("Cedar shadow vellum", "Nature", Default with { Background = "#13231D", Toolbar = "#0E1914", Selection = "#273A2F", TextColor = "#EFF9EF", Accent = "#BFEEC7", Separator = "#557962", Typography = new WorkspaceTypography("Candara", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Glacial mint porcelain", "Light nature", Default with { Background = "#F3FCF8", Toolbar = "#E7F4EE", Selection = "#DAEBE3", TextColor = "#233A30", Accent = "#285841", Separator = "#83A899", Typography = new WorkspaceTypography("Trebuchet MS", "Sora", "Consolas", "Aptos", "Consolas") }),
            ("Butter pastry ledger", "Light warm", Default with { Background = "#FFF9EB", Toolbar = "#F9EFD9", Selection = "#F1E6CB", TextColor = "#392C19", Accent = "#65481B", Separator = "#A99776", Typography = new WorkspaceTypography("Gill Sans MT", "Constantia", "Courier New", "Constantia", "Courier New") }),
            ("Lavender pearl notebook", "Light violet & rose", Default with { Background = "#FAF4FF", Toolbar = "#F1E8FA", Selection = "#E6DDF3", TextColor = "#352640", Accent = "#5A387B", Separator = "#A48EB8", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Iosevka", "Literata", "Iosevka") }),
            ("Morning denim frost dawn", "Twilight cool", Default with { Background = "#A5BAD1", Toolbar = "#B7C9DD", Selection = "#C8D6E7", TextColor = "#25364D", Accent = "#29466B", Separator = "#7C90AC", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Geist Mono", "Public Sans", "Geist Mono") }),
            ("Celadon garden paper dawn", "Twilight nature", Default with { Background = "#BEC8A5", Toolbar = "#CCD4B6", Selection = "#D9E0C6", TextColor = "#2E381D", Accent = "#41521F", Separator = "#899772", Typography = new WorkspaceTypography("Century Gothic", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Raspberry milk glass dawn", "Twilight violet & rose", Default with { Background = "#D4ABBA", Toolbar = "#E0BCC9", Selection = "#EACED9", TextColor = "#3C2433", Accent = "#642A49", Separator = "#A57B90", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Victor Mono", "Garamond", "Victor Mono") }),
            ("Ocean slate atlas dusk", "Twilight cool", Default with { Background = "#425D68", Toolbar = "#384F59", Selection = "#2D4149", TextColor = "#F2FBFF", Accent = "#C6EBF9", Separator = "#77939F", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Damson ribbon press dusk", "Twilight violet & rose", Default with { Background = "#69445F", Toolbar = "#593950", Selection = "#4A2F43", TextColor = "#FFF5FE", Accent = "#FBD9F4", Separator = "#99748E", Typography = new WorkspaceTypography("Optima", "Marcellus", "Source Code Pro", "Lora", "Source Code Pro") }),
            ("Bronze olive folio dusk", "Twilight warm", Default with { Background = "#655B3E", Toolbar = "#554C35", Selection = "#46402D", TextColor = "#FFF9E6", Accent = "#F8EEB9", Separator = "#95886B", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "JetBrains Mono", "Georgia", "JetBrains Mono") }),
            ("Night tram console", "Near black", Default with { Background = "#111B24", Toolbar = "#0C141C", Selection = "#243340", TextColor = "#EEF7FF", Accent = "#A9DDF8", Separator = "#54748A", Typography = new WorkspaceTypography("Bahnschrift", "Rajdhani", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black raspberry typeset", "Violet & rose", Default with { Background = "#231424", Toolbar = "#180F1B", Selection = "#382638", TextColor = "#FFF0FA", Accent = "#F9C5EE", Separator = "#805A78", Typography = new WorkspaceTypography("Candara", "Fraunces", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Green obsidian folio", "Nature", Default with { Background = "#10231B", Toolbar = "#0D1913", Selection = "#273B2E", TextColor = "#F1FBEA", Accent = "#C4F1AC", Separator = "#567962", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Fira Code", "Book Antiqua", "Fira Code") }),
            ("Frosted opal journal", "Light cool", Default with { Background = "#F3FAFE", Toolbar = "#E8F1F9", Selection = "#DCEAF4", TextColor = "#20344A", Accent = "#24517B", Separator = "#819DB4", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Consolas", "Tahoma", "Consolas") }),
            ("Vanilla amber manuscript", "Light warm", Default with { Background = "#FFFAED", Toolbar = "#F8F0DD", Selection = "#F0E5CB", TextColor = "#382B19", Accent = "#64471A", Separator = "#A99776", Typography = new WorkspaceTypography("Gill Sans MT", "Constantia", "Courier Prime", "Constantia", "Courier Prime") }),
            ("Rose quartz stationery", "Light violet & rose", Default with { Background = "#FFF4F9", Toolbar = "#F8E9F1", Selection = "#EFDFE9", TextColor = "#3B2434", Accent = "#71274F", Separator = "#B48D9F", Typography = new WorkspaceTypography("Jost", "Cormorant Garamond", "Iosevka", "Literata", "Iosevka") }),
            ("Blue iris porcelain dawn", "Twilight cool", Default with { Background = "#A8BCD4", Toolbar = "#B9CADE", Selection = "#CBD8E8", TextColor = "#26364D", Accent = "#29476B", Separator = "#7D91AC", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Geist Mono", "Public Sans", "Geist Mono") }),
            ("Green tea manuscript dawn", "Twilight nature", Default with { Background = "#BFC9A5", Toolbar = "#CDD5B7", Selection = "#D9E1C7", TextColor = "#2F381D", Accent = "#41521F", Separator = "#899772", Typography = new WorkspaceTypography("Century Gothic", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Pink clay ledger dawn", "Twilight violet & rose", Default with { Background = "#D4ADBB", Toolbar = "#E0BDCA", Selection = "#E9CFDA", TextColor = "#3D2533", Accent = "#632B49", Separator = "#A57B90", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Victor Mono", "Garamond", "Victor Mono") }),
            ("Deep harbour chart dusk", "Twilight cool", Default with { Background = "#435E69", Toolbar = "#394F59", Selection = "#2D4149", TextColor = "#F2FCFF", Accent = "#C6ECF9", Separator = "#77939F", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Mulberry silk ribbon dusk", "Twilight violet & rose", Default with { Background = "#684660", Toolbar = "#593B51", Selection = "#4A3144", TextColor = "#FFF5FE", Accent = "#FBD9F4", Separator = "#99748E", Typography = new WorkspaceTypography("Optima", "Marcellus", "Source Code Pro", "Lora", "Source Code Pro") }),
            ("Old bronze folio dusk", "Twilight warm", Default with { Background = "#655C3E", Toolbar = "#554D35", Selection = "#46412D", TextColor = "#FFF9E6", Accent = "#F8EEB9", Separator = "#95886B", Typography = new WorkspaceTypography("Verdana", "Century Schoolbook", "JetBrains Mono", "Georgia", "JetBrains Mono") }),
            ("CRT phosphor atelier", "Near black", Default with { Background = "#102018", Toolbar = "#0B160F", Selection = "#23362B", TextColor = "#E5FFE7", Accent = "#A6F9BC", Separator = "#487B58", Typography = new WorkspaceTypography("Lucida Console", "Bahnschrift", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Nocturnal violet neon", "Violet & rose", Default with { Background = "#180F2A", Toolbar = "#10091F", Selection = "#302042", TextColor = "#F9EDFF", Accent = "#DCC0FF", Separator = "#735390", Typography = new WorkspaceTypography("Aptos", "Cinzel", "Victor Mono", "Cambria", "Victor Mono") }),
            ("Ember foundry", "Warm", Default with { Background = "#26150D", Toolbar = "#1B100A", Selection = "#392719", TextColor = "#FFF5DF", Accent = "#FFD193", Separator = "#805B38", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Courier Prime", "Georgia", "Courier Prime") }),
            ("Snowdrop laboratory", "Light neutral", Default with { Background = "#FCFCFA", Toolbar = "#F1F3EE", Selection = "#E4E9E1", TextColor = "#25352B", Accent = "#30583E", Separator = "#86988A", Typography = new WorkspaceTypography("Verdana", "Aptos", "Consolas", "Verdana", "Consolas") }),
            ("Lemon sorbet studio", "Light warm", Default with { Background = "#FFFDD9", Toolbar = "#F9F4C6", Selection = "#EFE9AC", TextColor = "#373018", Accent = "#655414", Separator = "#A99C55", Typography = new WorkspaceTypography("Gill Sans MT", "Cooper Black", "Courier New", "Constantia", "Courier New") }),
            ("Glacial orchid silk", "Light violet & rose", Default with { Background = "#F7F2FF", Toolbar = "#EDE5FB", Selection = "#E3D9F4", TextColor = "#342640", Accent = "#57337D", Separator = "#A18BB6", Typography = new WorkspaceTypography("Jost", "Fraunces", "Iosevka", "Literata", "Iosevka") }),
            ("Tropical lagoon tile dawn", "Twilight cool", Default with { Background = "#83BEC0", Toolbar = "#9FCBCD", Selection = "#B5D8D9", TextColor = "#18343A", Accent = "#19474D", Separator = "#649698", Typography = new WorkspaceTypography("Trebuchet MS", "Exo 2", "Geist Mono", "Trebuchet MS", "Geist Mono") }),
            ("Marigold plaster dawn", "Twilight warm", Default with { Background = "#D9BE83", Toolbar = "#E2CC9E", Selection = "#EAD9B7", TextColor = "#3E3017", Accent = "#624517", Separator = "#AA925B", Typography = new WorkspaceTypography("Century Gothic", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Thistle watercolor dawn", "Twilight violet & rose", Default with { Background = "#B7A8D2", Toolbar = "#C8BBDD", Selection = "#D8CCE7", TextColor = "#332641", Accent = "#4B3168", Separator = "#8C79AA", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Source Code Pro", "Garamond", "Source Code Pro") }),
            ("Storm petrol glass dusk", "Twilight cool", Default with { Background = "#365862", Toolbar = "#2D4953", Selection = "#263D45", TextColor = "#F0FCFF", Accent = "#C4F0FA", Separator = "#71909B", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Burnt sienna wool dusk", "Twilight warm", Default with { Background = "#704C39", Toolbar = "#604030", Selection = "#513628", TextColor = "#FFF5E9", Accent = "#FFD6B7", Separator = "#A27B63", Typography = new WorkspaceTypography("Optima", "Marcellus", "JetBrains Mono", "Lora", "JetBrains Mono") }),
            ("Mossstone library dusk", "Twilight nature", Default with { Background = "#52603D", Toolbar = "#465235", Selection = "#3B462D", TextColor = "#F9FFEA", Accent = "#DCEFC1", Separator = "#8B9A70", Typography = new WorkspaceTypography("Candara", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Midnight oscilloscope", "Near black", Default with { Background = "#0D171D", Toolbar = "#081116", Selection = "#20323A", TextColor = "#E2FAFF", Accent = "#94E9E3", Separator = "#4E7480", Typography = new WorkspaceTypography("Bahnschrift", "Orbitron", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Aubergine ink vault", "Violet & rose", Default with { Background = "#22132B", Toolbar = "#190E22", Selection = "#382645", TextColor = "#FFF1FF", Accent = "#F0C9FF", Separator = "#805E92", Typography = new WorkspaceTypography("Candara", "Cinzel", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Burnished iron furnace", "Warm", Default with { Background = "#2B1A10", Toolbar = "#20130C", Selection = "#412D20", TextColor = "#FFF5E8", Accent = "#FFD5A6", Separator = "#8B674D", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Courier Prime", "Georgia", "Courier Prime") }),
            ("Porcelain mint laboratory", "Light nature", Default with { Background = "#F0FCF6", Toolbar = "#E1F3E9", Selection = "#D3EBDD", TextColor = "#203A2B", Accent = "#285840", Separator = "#7DA88F", Typography = new WorkspaceTypography("Trebuchet MS", "Exo 2", "Consolas", "Aptos", "Consolas") }),
            ("Sunlit peach stationery", "Light warm", Default with { Background = "#FFF4E7", Toolbar = "#F8E6D4", Selection = "#F1D8BF", TextColor = "#402B20", Accent = "#743B20", Separator = "#B58F73", Typography = new WorkspaceTypography("Gill Sans MT", "Cooper Black", "Courier New", "Constantia", "Courier New") }),
            ("Snowberry lavender vellum", "Light violet & rose", Default with { Background = "#FBF5FE", Toolbar = "#F1E8F9", Selection = "#E7D9F1", TextColor = "#382441", Accent = "#5E337A", Separator = "#A58AB6", Typography = new WorkspaceTypography("Jost", "Fraunces", "Iosevka", "Literata", "Iosevka") }),
            ("Sea glass index dawn", "Twilight cool", Default with { Background = "#82BEC7", Toolbar = "#9DCBD2", Selection = "#B5DADE", TextColor = "#15343B", Accent = "#194651", Separator = "#65949B", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Geist Mono", "Public Sans", "Geist Mono") }),
            ("Golden apricot fresco dawn", "Twilight warm", Default with { Background = "#D7AF78", Toolbar = "#E0BF93", Selection = "#EACFAF", TextColor = "#402D15", Accent = "#583A16", Separator = "#AA8957", Typography = new WorkspaceTypography("Century Gothic", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Periwinkle fabric dawn", "Twilight violet & rose", Default with { Background = "#A9AED8", Toolbar = "#BBC0E3", Selection = "#CDD1EB", TextColor = "#292C49", Accent = "#393C72", Separator = "#8288AC", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Source Code Pro", "Garamond", "Source Code Pro") }),
            ("Steel rain terminal dusk", "Twilight cool", Default with { Background = "#3B586D", Toolbar = "#324A5B", Selection = "#283D4C", TextColor = "#F2FAFF", Accent = "#BFE6FF", Separator = "#718FA5", Typography = new WorkspaceTypography("IBM Plex Sans", "Roboto Slab", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") }),
            ("Crimson tapestry dusk", "Twilight violet & rose", Default with { Background = "#70434C", Toolbar = "#603942", Selection = "#512F37", TextColor = "#FFF4F5", Accent = "#FFD5DF", Separator = "#A1717A", Typography = new WorkspaceTypography("Optima", "Marcellus", "JetBrains Mono", "Lora", "JetBrains Mono") }),
            ("Fern bronze archive dusk", "Twilight nature", Default with { Background = "#4B6040", Toolbar = "#405237", Selection = "#35452E", TextColor = "#F4FCEB", Accent = "#D7F1B8", Separator = "#829676", Typography = new WorkspaceTypography("Verdana", "Bitter", "Fira Code", "Alegreya", "Fira Code") }),
            ("Lemon porcelain index", "Light warm", Default with { Background = "#FFFCEB", Toolbar = "#F8F1D6", Selection = "#EEE4C2", TextColor = "#332B18", Accent = "#655016", Separator = "#B0A47C", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Consolas", "Cambria", "Consolas") }),
            ("Polar cyan paper", "Light cool", Default with { Background = "#F0FCFF", Toolbar = "#E4F5FA", Selection = "#D3EDF5", TextColor = "#17323F", Accent = "#15546B", Separator = "#83A9B7", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Orchid chalk atlas", "Light violet & rose", Default with { Background = "#FFF5FC", Toolbar = "#F6E7F2", Selection = "#ECD8E8", TextColor = "#39263B", Accent = "#70345E", Separator = "#B48CA9", Typography = new WorkspaceTypography("Corbel", "Gabriola", "Courier New", "Georgia", "Courier New") }),
            ("Abyssal teal glass", "Near black", Default with { Background = "#091C1E", Toolbar = "#071315", Selection = "#163236", TextColor = "#E8FFFF", Accent = "#A3F5E4", Separator = "#52777A", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Cascadia Code", "Segoe UI", "Cascadia Code") }),
            ("Black cherry observatory", "Violet & rose", Default with { Background = "#25121B", Toolbar = "#190D13", Selection = "#3B2230", TextColor = "#FFF1F6", Accent = "#FFC5DE", Separator = "#87536B", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Victor Mono", "Georgia", "Victor Mono") }),
            ("Obsidian ochre workshop", "Warm", Default with { Background = "#201A0B", Toolbar = "#171209", Selection = "#352C17", TextColor = "#FFF8DB", Accent = "#FFE29A", Separator = "#82734D", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Glacial jade ledger dawn", "Twilight nature", Default with { Background = "#99C5B6", Toolbar = "#ACD3C5", Selection = "#C3E2D7", TextColor = "#183A30", Accent = "#214A3C", Separator = "#719B8C", Typography = new WorkspaceTypography("Aptos", "Bitter", "IBM Plex Mono", "Alegreya", "IBM Plex Mono") }),
            ("Copper linen folio dawn", "Twilight warm", Default with { Background = "#D6AB91", Toolbar = "#E2BDA8", Selection = "#EFD0BF", TextColor = "#412719", Accent = "#583019", Separator = "#AA8068", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Bluebell ceramic dawn", "Twilight cool", Default with { Background = "#A3B9D9", Toolbar = "#B6C9E4", Selection = "#CCD9EC", TextColor = "#202F48", Accent = "#29446D", Separator = "#7D94B7", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Literata", "Geist Mono") }),
            ("Deep lagoon ceramic dusk", "Twilight cool", Default with { Background = "#375E60", Toolbar = "#2D5052", Selection = "#254345", TextColor = "#F1FFFF", Accent = "#BDF9ED", Separator = "#6B9999", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Fira Code", "Public Sans", "Fira Code") }),
            ("Mulberry felt dusk", "Twilight violet & rose", Default with { Background = "#72445F", Toolbar = "#603A50", Selection = "#513144", TextColor = "#FFF3FA", Accent = "#FFD6EF", Separator = "#A87995", Typography = new WorkspaceTypography("Optima", "Fraunces", "Iosevka", "Lora", "Iosevka") }),
            ("Golden lichen dusk", "Twilight nature", Default with { Background = "#625C36", Toolbar = "#544F2E", Selection = "#474226", TextColor = "#FFFCE8", Accent = "#F3E8B2", Separator = "#9A9062", Typography = new WorkspaceTypography("Tahoma", "Marcellus", "Source Code Pro", "Georgia", "Source Code Pro") }),
            ("Pearl olive manuscript", "Light nature", Default with { Background = "#F7FBEA", Toolbar = "#EEF3DB", Selection = "#E2EAC9", TextColor = "#27321A", Accent = "#45591C", Separator = "#98A77B", Typography = new WorkspaceTypography("Aptos", "Bookman Old Style", "Consolas", "Palatino Linotype", "Consolas") }),
            ("Icy lilac blueprint", "Light violet & rose", Default with { Background = "#F7F7FF", Toolbar = "#EBECFA", Selection = "#DDE0F5", TextColor = "#242C47", Accent = "#3B4879", Separator = "#9C9FBC", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Mono", "Calibri", "Cascadia Mono") }),
            ("Shell coral notebook", "Light warm", Default with { Background = "#FFF7F1", Toolbar = "#FAEAE2", Selection = "#F1DCD1", TextColor = "#402A26", Accent = "#773D35", Separator = "#B99183", Typography = new WorkspaceTypography("Gill Sans MT", "Georgia", "Courier New", "Georgia", "Courier New") }),
            ("Glowing jade crypt", "Near black", Default with { Background = "#0A1B13", Toolbar = "#07140E", Selection = "#1C3024", TextColor = "#E8FFEF", Accent = "#9DEBC0", Separator = "#557961", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Fira Code", "Aptos", "Fira Code") }),
            ("Indigo eclipse chamber", "Cool", Default with { Background = "#161329", Toolbar = "#100D20", Selection = "#29243E", TextColor = "#F0EDFF", Accent = "#C8C3FF", Separator = "#726C9D", Typography = new WorkspaceTypography("Candara", "Marcellus", "Iosevka", "Constantia", "Iosevka") }),
            ("Ember cocoa archive", "Warm", Default with { Background = "#27150F", Toolbar = "#1D100A", Selection = "#3A261B", TextColor = "#FFF2E7", Accent = "#FFD2B3", Separator = "#906C57", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Courier Prime", "Cambria", "Courier Prime") }),
            ("Misty pear orchard dawn", "Twilight nature", Default with { Background = "#BEC790", Toolbar = "#D1D8AA", Selection = "#E0E5C2", TextColor = "#30371B", Accent = "#444E23", Separator = "#9CA66C", Typography = new WorkspaceTypography("Trebuchet MS", "Bitter", "Source Code Pro", "Alegreya", "Source Code Pro") }),
            ("Rose quartz canvas dawn", "Twilight violet & rose", Default with { Background = "#D0A7B9", Toolbar = "#E0BCCC", Selection = "#EACEDB", TextColor = "#422838", Accent = "#63334E", Separator = "#A37B8C", Typography = new WorkspaceTypography("Quicksand", "Fraunces", "Geist Mono", "Lora", "Geist Mono") }),
            ("Arctic slate porcelain dawn", "Twilight cool", Default with { Background = "#9CBAC4", Toolbar = "#B0CCD4", Selection = "#C4DDE2", TextColor = "#1F3540", Accent = "#234B5D", Separator = "#7898A5", Typography = new WorkspaceTypography("Verdana", "Roboto Slab", "IBM Plex Mono", "Verdana", "IBM Plex Mono") }),
            ("Smoky amethyst dusk", "Twilight violet & rose", Default with { Background = "#5B4B73", Toolbar = "#4D3F63", Selection = "#413451", TextColor = "#FBF6FF", Accent = "#E5D6FF", Separator = "#9281A8", Typography = new WorkspaceTypography("Optima", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Juniper rain dusk", "Twilight nature", Default with { Background = "#3F6254", Toolbar = "#355347", Selection = "#2C453C", TextColor = "#EFFEF5", Accent = "#C2F4D5", Separator = "#7D9E8D", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Cascadia Code", "Public Sans", "Cascadia Code") }),
            ("Toasted amber dusk", "Twilight warm", Default with { Background = "#6A542E", Toolbar = "#5A4727", Selection = "#4C3B21", TextColor = "#FFF8E8", Accent = "#FFE5AC", Separator = "#A58D5D", Typography = new WorkspaceTypography("Century Gothic", "Bree Serif", "Commit Mono", "Book Antiqua", "Commit Mono") }),
            ("Ivory tea garden", "Light nature", Default with { Background = "#FAFDEB", Toolbar = "#F0F5D8", Selection = "#E3EDCA", TextColor = "#26351E", Accent = "#40581E", Separator = "#9CA879", Typography = new WorkspaceTypography("Candara", "Bitter", "Consolas", "Georgia", "Consolas") }),
            ("Glacier ivory folio", "Light cool", Default with { Background = "#F2FBFF", Toolbar = "#E4F3FA", Selection = "#D6E8F3", TextColor = "#223749", Accent = "#24556C", Separator = "#92AAB8", Typography = new WorkspaceTypography("Aptos", "Cambria", "Cascadia Mono", "Aptos", "Cascadia Mono") }),
            ("Blush porcelain atelier", "Light violet & rose", Default with { Background = "#FFF5F8", Toolbar = "#F8E7EC", Selection = "#EED9E1", TextColor = "#422837", Accent = "#79374F", Separator = "#B58FA2", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Night orchid archive", "Near black", Default with { Background = "#1C1026", Toolbar = "#140A1C", Selection = "#30213D", TextColor = "#FFF2FF", Accent = "#E9C6FF", Separator = "#765887", Typography = new WorkspaceTypography("Segoe UI", "Cinzel", "Iosevka", "Georgia", "Iosevka") }),
            ("Deep petrol observatory", "Cool", Default with { Background = "#0B2025", Toolbar = "#08171D", Selection = "#193139", TextColor = "#E6FAFF", Accent = "#A5E7F4", Separator = "#527881", Typography = new WorkspaceTypography("Bahnschrift", "Roboto Slab", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Cedar charcoal study", "Warm", Default with { Background = "#211B13", Toolbar = "#18130D", Selection = "#352D20", TextColor = "#FFF5E3", Accent = "#F6DBA6", Separator = "#89765A", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Pistachio herbarium dawn", "Twilight nature", Default with { Background = "#B7C89D", Toolbar = "#CCD9B7", Selection = "#DFE8CD", TextColor = "#26391E", Accent = "#344B24", Separator = "#8FA47C", Typography = new WorkspaceTypography("Gill Sans MT", "Fraunces", "Fira Code", "Alegreya", "Fira Code") }),
            ("Dusty mauve parchment dawn", "Twilight violet & rose", Default with { Background = "#C7A6C7", Toolbar = "#D9BED9", Selection = "#E9D3E7", TextColor = "#39263F", Accent = "#532B5B", Separator = "#A17DA1", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Lora", "Victor Mono") }),
            ("Harbor mist dawn", "Twilight cool", Default with { Background = "#9FBECF", Toolbar = "#B5D0DD", Selection = "#C8DDE8", TextColor = "#1D3446", Accent = "#264960", Separator = "#7D9DAE", Typography = new WorkspaceTypography("Verdana", "Barlow", "Geist Mono", "Verdana", "Geist Mono") }),
            ("Deep spruce tapestry dusk", "Twilight nature", Default with { Background = "#41644A", Toolbar = "#375540", Selection = "#2D4634", TextColor = "#F3FFEF", Accent = "#D5F4C5", Separator = "#7D9D7E", Typography = new WorkspaceTypography("Public Sans", "Bree Serif", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Plum storm velvet dusk", "Twilight violet & rose", Default with { Background = "#644B69", Toolbar = "#553F59", Selection = "#47344B", TextColor = "#FFF4FF", Accent = "#F2D3F5", Separator = "#967A9A", Typography = new WorkspaceTypography("Optima", "Garamond", "IBM Plex Mono", "Literata", "IBM Plex Mono") }),
            ("Cinnamon brass dusk", "Twilight warm", Default with { Background = "#6B5038", Toolbar = "#5B442F", Selection = "#4D3928", TextColor = "#FFF7E9", Accent = "#FFE1B8", Separator = "#A38667", Typography = new WorkspaceTypography("Century Gothic", "Bookman Old Style", "Commit Mono", "Palatino Linotype", "Commit Mono") }),
            ("Buttercream field notes", "Light warm", Default with { Background = "#FFFBE9", Toolbar = "#F8EFD1", Selection = "#F0E2BA", TextColor = "#352A18", Accent = "#654916", Separator = "#B3A176", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Snow mint manuscript", "Light nature", Default with { Background = "#F1FFF8", Toolbar = "#E0F5E9", Selection = "#D1EADC", TextColor = "#1C392C", Accent = "#285B43", Separator = "#8AB59D", Typography = new WorkspaceTypography("Verdana", "Bitter", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Pale iris proof sheet", "Light violet & rose", Default with { Background = "#F8F4FF", Toolbar = "#EEE7F8", Selection = "#E3D8F3", TextColor = "#342745", Accent = "#533873", Separator = "#A68FB9", Typography = new WorkspaceTypography("Corbel", "Fraunces", "Courier New", "Constantia", "Courier New") }),
            ("Blackened azure ink", "Near black", Default with { Background = "#0B1524", Toolbar = "#080E19", Selection = "#1B2C40", TextColor = "#EFF8FF", Accent = "#ADDFFF", Separator = "#58738D", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Dark garnet scriptorium", "Violet & rose", Default with { Background = "#261017", Toolbar = "#1B0C12", Selection = "#3B202B", TextColor = "#FFF1F5", Accent = "#FFC5D5", Separator = "#87556A", Typography = new WorkspaceTypography("Candara", "Marcellus", "Iosevka", "Georgia", "Iosevka") }),
            ("Black olive ledger", "Warm", Default with { Background = "#191C0F", Toolbar = "#11140A", Selection = "#2B3020", TextColor = "#F7FFE7", Accent = "#DAEEA8", Separator = "#77855A", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Apricot clay tiles dawn", "Twilight warm", Default with { Background = "#D7B29B", Toolbar = "#E4C3AD", Selection = "#F0D6C6", TextColor = "#402C20", Accent = "#5D3B25", Separator = "#AE876F", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Lilac silver weave dawn", "Twilight violet & rose", Default with { Background = "#B8AED0", Toolbar = "#CAC1DE", Selection = "#DDD5EB", TextColor = "#322943", Accent = "#463662", Separator = "#9387AB", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Rainwashed celadon dawn", "Twilight nature", Default with { Background = "#9FBDB0", Toolbar = "#B3D0C2", Selection = "#C7E0D4", TextColor = "#223A30", Accent = "#284B3C", Separator = "#7B9C8D", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Copper plum shadow dusk", "Twilight violet & rose", Default with { Background = "#67444D", Toolbar = "#573A42", Selection = "#493038", TextColor = "#FFF3F5", Accent = "#FFDAE2", Separator = "#9C7581", Typography = new WorkspaceTypography("Optima", "Garamond", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Midnight fjord slate dusk", "Twilight cool", Default with { Background = "#395E70", Toolbar = "#304F5F", Selection = "#283F4D", TextColor = "#F2FAFF", Accent = "#C7ECFF", Separator = "#789CAC", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Sage hearth dusk", "Twilight nature", Default with { Background = "#5C613F", Toolbar = "#4E5336", Selection = "#42462D", TextColor = "#F8FCE9", Accent = "#E4F1BA", Separator = "#919777", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Vanilla birch proof", "Light nature", Default with { Background = "#FAFCEC", Toolbar = "#EFF4DA", Selection = "#E4ECCB", TextColor = "#29351C", Accent = "#43551F", Separator = "#A1AB7F", Typography = new WorkspaceTypography("Candara", "Bitter", "Consolas", "Georgia", "Consolas") }),
            ("Alpine cloud stationery", "Light cool", Default with { Background = "#F4FBFF", Toolbar = "#E7F2FA", Selection = "#D9E8F3", TextColor = "#223449", Accent = "#25526E", Separator = "#92A9B8", Typography = new WorkspaceTypography("Aptos", "Cambria", "Cascadia Mono", "Aptos", "Cascadia Mono") }),
            ("Peony cream folio", "Light violet & rose", Default with { Background = "#FFF6FA", Toolbar = "#F8E8EE", Selection = "#EEDBE3", TextColor = "#422837", Accent = "#74384F", Separator = "#B58FA2", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Obsidian iris vault", "Near black", Default with { Background = "#1D1127", Toolbar = "#150B1D", Selection = "#31223E", TextColor = "#FFF2FF", Accent = "#E9C6FF", Separator = "#765887", Typography = new WorkspaceTypography("Segoe UI", "Cinzel", "Iosevka", "Georgia", "Iosevka") }),
            ("Midnight kelp lantern", "Nature", Default with { Background = "#0A2019", Toolbar = "#071711", Selection = "#19312A", TextColor = "#E6FFF4", Accent = "#A5F4D6", Separator = "#52786A", Typography = new WorkspaceTypography("Bahnschrift", "Roboto Slab", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Roasted chestnut ink", "Warm", Default with { Background = "#241A12", Toolbar = "#1A120D", Selection = "#372C20", TextColor = "#FFF5E3", Accent = "#F6DBA6", Separator = "#89765A", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Meadow silk proof dawn", "Twilight nature", Default with { Background = "#B8C99E", Toolbar = "#CDDAB8", Selection = "#E0E9CE", TextColor = "#26391E", Accent = "#344B24", Separator = "#8FA47C", Typography = new WorkspaceTypography("Gill Sans MT", "Fraunces", "Fira Code", "Alegreya", "Fira Code") }),
            ("Heather paper lantern dawn", "Twilight violet & rose", Default with { Background = "#C8A8C9", Toolbar = "#DAC0DA", Selection = "#EAD5E8", TextColor = "#39263F", Accent = "#532B5B", Separator = "#A17DA1", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Lora", "Victor Mono") }),
            ("Blue limestone folio dawn", "Twilight cool", Default with { Background = "#A1BFD0", Toolbar = "#B6D1DE", Selection = "#CADFEA", TextColor = "#1D3446", Accent = "#264960", Separator = "#7D9DAE", Typography = new WorkspaceTypography("Verdana", "Barlow", "Geist Mono", "Verdana", "Geist Mono") }),
            ("Forest bookcloth dusk", "Twilight nature", Default with { Background = "#42654B", Toolbar = "#385641", Selection = "#2E4735", TextColor = "#F3FFEF", Accent = "#D5F4C5", Separator = "#7D9D7E", Typography = new WorkspaceTypography("Public Sans", "Bree Serif", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Damson velvet ledger dusk", "Twilight violet & rose", Default with { Background = "#654C6A", Toolbar = "#56405A", Selection = "#48354C", TextColor = "#FFF4FF", Accent = "#F2D3F5", Separator = "#967A9A", Typography = new WorkspaceTypography("Optima", "Garamond", "IBM Plex Mono", "Literata", "IBM Plex Mono") }),
            ("Copper cedar library dusk", "Twilight warm", Default with { Background = "#6C5139", Toolbar = "#5C4530", Selection = "#4E3A29", TextColor = "#FFF7E9", Accent = "#FFE1B8", Separator = "#A38667", Typography = new WorkspaceTypography("Century Gothic", "Bookman Old Style", "Commit Mono", "Palatino Linotype", "Commit Mono") }),
            ("Saffron milk paper", "Light warm", Default with { Background = "#FFF9D8", Toolbar = "#F7ECC0", Selection = "#EBDEA7", TextColor = "#352A10", Accent = "#5F4308", Separator = "#AC995B", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Consolas", "Cambria", "Consolas") }),
            ("Seafoam drafting sheet", "Light nature", Default with { Background = "#EFFFF5", Toolbar = "#DCF3E6", Selection = "#C6E8D7", TextColor = "#173B2B", Accent = "#22593F", Separator = "#88B39B", Typography = new WorkspaceTypography("Verdana", "Bitter", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Frosted rose glass", "Light violet & rose", Default with { Background = "#FFF3F0", Toolbar = "#FBE3E4", Selection = "#F0D2D6", TextColor = "#45272D", Accent = "#793346", Separator = "#B58590", Typography = new WorkspaceTypography("Corbel", "Georgia", "Courier New", "Constantia", "Courier New") }),
            ("Midnight cobalt furnace", "Near black", Default with { Background = "#070E21", Toolbar = "#050A18", Selection = "#172844", TextColor = "#EAF4FF", Accent = "#91CEFF", Separator = "#526D94", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black aubergine inkpot", "Violet & rose", Default with { Background = "#1E0C20", Toolbar = "#140818", Selection = "#331C37", TextColor = "#FFF0FE", Accent = "#F2B6F5", Separator = "#855689", Typography = new WorkspaceTypography("Candara", "Marcellus", "Iosevka", "Georgia", "Iosevka") }),
            ("Dark olive brasswork", "Warm", Default with { Background = "#19190A", Toolbar = "#111105", Selection = "#2D2F18", TextColor = "#FFFFE4", Accent = "#F0E59B", Separator = "#7C8150", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Golden flax cloth dawn", "Twilight warm", Default with { Background = "#D2BF83", Toolbar = "#E3D29D", Selection = "#F1E3BB", TextColor = "#3B3017", Accent = "#584313", Separator = "#A89459", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Wisteria fog dawn", "Twilight violet & rose", Default with { Background = "#B1A6D3", Toolbar = "#C4B9E0", Selection = "#D7CEEC", TextColor = "#2D2544", Accent = "#443465", Separator = "#8C7DAE", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Rainwashed eucalyptus dawn", "Twilight nature", Default with { Background = "#93B9A8", Toolbar = "#A7CDBB", Selection = "#BDE0CE", TextColor = "#1C372C", Accent = "#244A38", Separator = "#709887", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Burnt rose leather dusk", "Twilight violet & rose", Default with { Background = "#73444B", Toolbar = "#613941", Selection = "#512F36", TextColor = "#FFF2F3", Accent = "#FFD7DC", Separator = "#9F7279", Typography = new WorkspaceTypography("Optima", "Garamond", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Stormwater steel dusk", "Twilight cool", Default with { Background = "#3B596F", Toolbar = "#334B60", Selection = "#293D50", TextColor = "#F4FAFF", Accent = "#C8E9FF", Separator = "#7698B1", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Mossy bronze tiles dusk", "Twilight nature", Default with { Background = "#5A6032", Toolbar = "#4D522A", Selection = "#414523", TextColor = "#FCFFE9", Accent = "#E8F3A6", Separator = "#8E9562", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Citron silk stationery", "Light warm", Default with { Background = "#FFF9D1", Toolbar = "#F9EDB9", Selection = "#EEE1A3", TextColor = "#392F12", Accent = "#59430B", Separator = "#AD9C62", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Glacial mint ceramics", "Light nature", Default with { Background = "#EDFFF9", Toolbar = "#D9F3EB", Selection = "#C8E9DE", TextColor = "#1A382E", Accent = "#225845", Separator = "#88B4A4", Typography = new WorkspaceTypography("Verdana", "Bitter", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Pink quartz letterpress", "Light violet & rose", Default with { Background = "#FFF4F7", Toolbar = "#F8E5ED", Selection = "#F0D6E3", TextColor = "#41263A", Accent = "#78395D", Separator = "#BA8DA7", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Cobalt ink eclipse", "Near black", Default with { Background = "#091020", Toolbar = "#060B15", Selection = "#1B2A42", TextColor = "#EFF6FF", Accent = "#A5D4FF", Separator = "#59758F", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black mulberry enamel", "Violet & rose", Default with { Background = "#230E22", Toolbar = "#180919", Selection = "#381F37", TextColor = "#FFF0FC", Accent = "#F5C1EC", Separator = "#895987", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Smoked walnut kiln", "Warm", Default with { Background = "#21180E", Toolbar = "#191108", Selection = "#35291C", TextColor = "#FFF7E6", Accent = "#FFE0A4", Separator = "#897454", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Sandy marigold weave dawn", "Twilight warm", Default with { Background = "#D2BB8C", Toolbar = "#E3CEAA", Selection = "#EFE0C4", TextColor = "#3D301D", Accent = "#594221", Separator = "#AA926D", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Lavender pewter mist dawn", "Twilight violet & rose", Default with { Background = "#B7AAD0", Toolbar = "#CAC0DE", Selection = "#DDD4EB", TextColor = "#322843", Accent = "#483665", Separator = "#9383AB", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Blue sage enamel dawn", "Twilight nature", Default with { Background = "#9ABBA9", Toolbar = "#AFCEBD", Selection = "#C4DECF", TextColor = "#21372B", Accent = "#294638", Separator = "#769986", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Mulled cranberry dusk", "Twilight violet & rose", Default with { Background = "#70444C", Toolbar = "#603A41", Selection = "#503036", TextColor = "#FFF3F5", Accent = "#FFDBE2", Separator = "#A17480", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Rainy harbor steel dusk", "Twilight cool", Default with { Background = "#3B5C70", Toolbar = "#324E5F", Selection = "#29404D", TextColor = "#F3FAFF", Accent = "#C9EDFF", Separator = "#779CAD", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Olive canvas lantern dusk", "Twilight nature", Default with { Background = "#5C6038", Toolbar = "#4E522F", Selection = "#424627", TextColor = "#FCFFE9", Accent = "#E8F3AD", Separator = "#90956A", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Honeyed cotton proof", "Light warm", Default with { Background = "#FFF9DA", Toolbar = "#FAEFD0", Selection = "#F0E3B7", TextColor = "#382E17", Accent = "#594515", Separator = "#AD9D70", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Ice mint tracing paper", "Light nature", Default with { Background = "#F1FFFC", Toolbar = "#DFF6EF", Selection = "#CDECE2", TextColor = "#19392F", Accent = "#245746", Separator = "#8BB5A5", Typography = new WorkspaceTypography("Verdana", "Bitter", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Peach violet porcelain", "Light violet & rose", Default with { Background = "#FFF5F4", Toolbar = "#F9E5E9", Selection = "#EED6E1", TextColor = "#422A38", Accent = "#763758", Separator = "#B98EA5", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Blue ink furnace glass", "Near black", Default with { Background = "#0B1426", Toolbar = "#070D19", Selection = "#1C2D45", TextColor = "#F0F7FF", Accent = "#ABD8FF", Separator = "#5A7693", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black orchid bookcloth", "Violet & rose", Default with { Background = "#240D24", Toolbar = "#190A1B", Selection = "#39203B", TextColor = "#FFF1FC", Accent = "#F4C6F0", Separator = "#8A5988", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Roasted pecan kiln", "Warm", Default with { Background = "#23190F", Toolbar = "#1A1209", Selection = "#362A1D", TextColor = "#FFF7E8", Accent = "#FFE1A6", Separator = "#887456", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Golden reed vellum dawn", "Twilight warm", Default with { Background = "#D4BD90", Toolbar = "#E5D0AC", Selection = "#F1E2C6", TextColor = "#3F311F", Accent = "#5B4322", Separator = "#AC946F", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Heather silver loom dawn", "Twilight violet & rose", Default with { Background = "#B9ACD2", Toolbar = "#CCC2E0", Selection = "#DFD6ED", TextColor = "#342943", Accent = "#493766", Separator = "#9585AD", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Pale jade lagoon dawn", "Twilight nature", Default with { Background = "#9CBDAA", Toolbar = "#B1D0BF", Selection = "#C6E0D1", TextColor = "#22382C", Accent = "#2A4739", Separator = "#789B88", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Cranberry lacquer dusk", "Twilight violet & rose", Default with { Background = "#71464F", Toolbar = "#613C43", Selection = "#513238", TextColor = "#FFF4F6", Accent = "#FFDDE4", Separator = "#A37682", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Blue rain slate dusk", "Twilight cool", Default with { Background = "#3D5E72", Toolbar = "#344F61", Selection = "#2B424F", TextColor = "#F4FBFF", Accent = "#CBEEFF", Separator = "#799EAF", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Olive brass linen dusk", "Twilight nature", Default with { Background = "#5E623A", Toolbar = "#505431", Selection = "#444829", TextColor = "#FCFFE9", Accent = "#E9F4AE", Separator = "#92976C", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Apricot linen morning", "Light warm", Default with { Background = "#FFF5E5", Toolbar = "#F9E6CE", Selection = "#F1D5B2", TextColor = "#422E1F", Accent = "#75421C", Separator = "#B69476", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Arctic glass blueprint", "Light cool", Default with { Background = "#EFF8FF", Toolbar = "#DDEBF8", Selection = "#CCDFF0", TextColor = "#203447", Accent = "#244E75", Separator = "#8CA7BD", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Lilac rice paper", "Light violet & rose", Default with { Background = "#FBF4FF", Toolbar = "#F1E4F8", Selection = "#E3D5EC", TextColor = "#392849", Accent = "#64427C", Separator = "#AD97BD", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Midnight teal observatory", "Near black", Default with { Background = "#091C1D", Toolbar = "#071314", Selection = "#163536", TextColor = "#E7FFFF", Accent = "#99E8DE", Separator = "#527C7B", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Obsidian cherry lacquer", "Violet & rose", Default with { Background = "#230E16", Toolbar = "#170910", Selection = "#3C1B29", TextColor = "#FFF0F4", Accent = "#FFBBD0", Separator = "#91596D", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Soot and copper", "Warm", Default with { Background = "#24160D", Toolbar = "#190E08", Selection = "#39261A", TextColor = "#FFF5E5", Accent = "#FFD29D", Separator = "#8A7057", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Pewter rose sunrise", "Twilight violet & rose", Default with { Background = "#C8A9B2", Toolbar = "#DABFC7", Selection = "#E9D5DA", TextColor = "#382830", Accent = "#553441", Separator = "#A98794", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Faded denim daylight", "Twilight cool", Default with { Background = "#A0B8CF", Toolbar = "#B5CADF", Selection = "#C8DBEA", TextColor = "#25374B", Accent = "#2B4965", Separator = "#7F9AB2", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Golden moss paper dawn", "Twilight nature", Default with { Background = "#B4C39A", Toolbar = "#C8D4B2", Selection = "#DBE4CB", TextColor = "#2E3920", Accent = "#3A4D29", Separator = "#899B72", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Mulberry ink dusk", "Twilight violet & rose", Default with { Background = "#69445D", Toolbar = "#59394E", Selection = "#4A3041", TextColor = "#FFF4FC", Accent = "#F8D8EC", Separator = "#9D768C", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Storm fjord dusk", "Twilight cool", Default with { Background = "#385E68", Toolbar = "#304F58", Selection = "#28434A", TextColor = "#F2FCFF", Accent = "#C3F2F6", Separator = "#759EA6", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Cinnamon bronze dusk", "Twilight warm", Default with { Background = "#795237", Toolbar = "#67452F", Selection = "#573A28", TextColor = "#FFF8EB", Accent = "#FFE2BA", Separator = "#AA8968", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Vanilla copper folio", "Light warm", Default with { Background = "#FFF7E7", Toolbar = "#F9E9D0", Selection = "#F1DAB8", TextColor = "#402D1D", Accent = "#73431D", Separator = "#B59677", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Glacier opal paper", "Light cool", Default with { Background = "#F0FAFF", Toolbar = "#DDEFFA", Selection = "#CDE3F3", TextColor = "#233549", Accent = "#284F73", Separator = "#8FA9C0", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Peony lilac stationery", "Light violet & rose", Default with { Background = "#FCF3FF", Toolbar = "#F3E5F9", Selection = "#E5D5F0", TextColor = "#3B294B", Accent = "#634078", Separator = "#AF97BD", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Deep jade ink lantern", "Near black", Default with { Background = "#0A1C19", Toolbar = "#071310", Selection = "#18352D", TextColor = "#E9FFF5", Accent = "#9CEBD4", Separator = "#537D70", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black plum scriptorium", "Violet & rose", Default with { Background = "#220F22", Toolbar = "#180918", Selection = "#381F39", TextColor = "#FFF1FF", Accent = "#F6C5F3", Separator = "#8C5B8B", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Charcoal amber atlas", "Warm", Default with { Background = "#23180D", Toolbar = "#1A1008", Selection = "#39281C", TextColor = "#FFF5E5", Accent = "#FFE0AA", Separator = "#8A7358", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Apricot flax parchment dawn", "Twilight warm", Default with { Background = "#D4B697", Toolbar = "#E5CAB1", Selection = "#F1DFCB", TextColor = "#402E20", Accent = "#5C3E27", Separator = "#AD8F71", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Lilac smoke canvas dawn", "Twilight violet & rose", Default with { Background = "#C2ACD0", Toolbar = "#D5C1E0", Selection = "#E5D5ED", TextColor = "#372843", Accent = "#4C3565", Separator = "#9984AB", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Rain jade vellum dawn", "Twilight nature", Default with { Background = "#9BBDAE", Toolbar = "#AFD0C0", Selection = "#C4E0D2", TextColor = "#21382E", Accent = "#29473A", Separator = "#789C89", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Dark rosewood cloth dusk", "Twilight violet & rose", Default with { Background = "#704550", Toolbar = "#603B44", Selection = "#503139", TextColor = "#FFF4F6", Accent = "#FFDDE5", Separator = "#A27683", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Harbor storm linen dusk", "Twilight cool", Default with { Background = "#3C5D70", Toolbar = "#334E5F", Selection = "#2A414E", TextColor = "#F4FAFF", Accent = "#CAEDFF", Separator = "#789DAE", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Lichen olive tapestry dusk", "Twilight nature", Default with { Background = "#5E6139", Toolbar = "#505330", Selection = "#444628", TextColor = "#FCFFE9", Accent = "#E9F4AE", Separator = "#92966B", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Marzipan parchment morning", "Light warm", Default with { Background = "#FFF8E3", Toolbar = "#FAEAD0", Selection = "#F1DBB5", TextColor = "#402D1D", Accent = "#71411A", Separator = "#B39875", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Porcelain glacier index", "Light cool", Default with { Background = "#F2FBFF", Toolbar = "#DFEFF9", Selection = "#CFE3F4", TextColor = "#24364A", Accent = "#295073", Separator = "#8FAAC0", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Orchid shell calligraphy", "Light violet & rose", Default with { Background = "#FFF4FD", Toolbar = "#F5E5F7", Selection = "#EAD5EE", TextColor = "#3C2848", Accent = "#654079", Separator = "#B094BF", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Deep spruce glass chamber", "Near black", Default with { Background = "#091C16", Toolbar = "#06140F", Selection = "#19362A", TextColor = "#E9FFF3", Accent = "#A1EBD1", Separator = "#557D6C", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black damson velvet", "Violet & rose", Default with { Background = "#240F20", Toolbar = "#190918", Selection = "#391F36", TextColor = "#FFF1FC", Accent = "#F8C6ED", Separator = "#8D5B86", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Charred bronze bookplate", "Warm", Default with { Background = "#24190C", Toolbar = "#1A1007", Selection = "#3A291B", TextColor = "#FFF5E4", Accent = "#FFE1A5", Separator = "#8C7455", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Saffron clay folio dawn", "Twilight warm", Default with { Background = "#D4BA90", Toolbar = "#E5CEAA", Selection = "#F1E1C5", TextColor = "#402F1E", Accent = "#5D4122", Separator = "#AD916D", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Wisteria silver paper dawn", "Twilight violet & rose", Default with { Background = "#C0ADD1", Toolbar = "#D3C1E0", Selection = "#E4D5ED", TextColor = "#352843", Accent = "#4B3665", Separator = "#9786AB", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Mist green jasper dawn", "Twilight nature", Default with { Background = "#9CBDAF", Toolbar = "#B0D0C1", Selection = "#C5E0D3", TextColor = "#21382E", Accent = "#29463A", Separator = "#799C8A", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Rosewood ink tapestry dusk", "Twilight violet & rose", Default with { Background = "#6F4652", Toolbar = "#603B46", Selection = "#50313A", TextColor = "#FFF4F7", Accent = "#FFDFE8", Separator = "#A17684", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Tidal slate ledger dusk", "Twilight cool", Default with { Background = "#3C5E71", Toolbar = "#344F60", Selection = "#2B414F", TextColor = "#F4FAFF", Accent = "#CBEDFF", Separator = "#789DAE", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Olive bark textile dusk", "Twilight nature", Default with { Background = "#5F6239", Toolbar = "#505431", Selection = "#444728", TextColor = "#FCFFE9", Accent = "#EAF4AE", Separator = "#93966B", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Lemon mica paper", "Light warm", Default with { Background = "#FFF9DF", Toolbar = "#FAECCD", Selection = "#F2DCB5", TextColor = "#3A2B18", Accent = "#694517", Separator = "#B39A74", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Cloud mint vellum", "Light nature", Default with { Background = "#F1FFF8", Toolbar = "#DDF5E8", Selection = "#CBE9D8", TextColor = "#1B392D", Accent = "#275642", Separator = "#8CB49F", Typography = new WorkspaceTypography("Verdana", "Bitter", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Orchid porcelain proof", "Light violet & rose", Default with { Background = "#FFF5FE", Toolbar = "#F4E6F8", Selection = "#E9D7EF", TextColor = "#3D2946", Accent = "#654078", Separator = "#AF94BF", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Abyssal pine glass", "Near black", Default with { Background = "#0A1D17", Toolbar = "#07150F", Selection = "#19372B", TextColor = "#E8FFF2", Accent = "#A2EBD0", Separator = "#557D6D", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black violet lacquer", "Violet & rose", Default with { Background = "#260F24", Toolbar = "#1B091A", Selection = "#3B2039", TextColor = "#FFF2FD", Accent = "#F9C7EF", Separator = "#8D5B87", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Ember walnut bookplate", "Warm", Default with { Background = "#251A0D", Toolbar = "#1B1108", Selection = "#3B2A1C", TextColor = "#FFF6E5", Accent = "#FFE2A6", Separator = "#8D7556", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Apricot brass vellum dawn", "Twilight warm", Default with { Background = "#D5BB91", Toolbar = "#E6CFAB", Selection = "#F2E2C6", TextColor = "#412F1F", Accent = "#5D4123", Separator = "#AE926E", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Silver orchid linen dawn", "Twilight violet & rose", Default with { Background = "#C1AED2", Toolbar = "#D4C2E1", Selection = "#E5D6EE", TextColor = "#352844", Accent = "#4B3666", Separator = "#9887AC", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Pale cedar mist dawn", "Twilight nature", Default with { Background = "#9DBEB0", Toolbar = "#B1D1C2", Selection = "#C6E1D4", TextColor = "#21382F", Accent = "#29463B", Separator = "#7A9D8B", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Mulberry leather folio dusk", "Twilight violet & rose", Default with { Background = "#704753", Toolbar = "#613C47", Selection = "#51323B", TextColor = "#FFF5F7", Accent = "#FFE0E8", Separator = "#A27785", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Rain slate manuscript dusk", "Twilight cool", Default with { Background = "#3D5F72", Toolbar = "#355061", Selection = "#2C4250", TextColor = "#F5FAFF", Accent = "#CCEEFF", Separator = "#799EAF", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Moss brass tapestry dusk", "Twilight nature", Default with { Background = "#606339", Toolbar = "#515531", Selection = "#454829", TextColor = "#FCFFE9", Accent = "#EAF4AE", Separator = "#94976C", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Yuzu custard tile", "Light warm", Default with { Background = "#FFF6BE", Toolbar = "#FAE9A6", Selection = "#F0D98B", TextColor = "#392900", Accent = "#5F4200", Separator = "#B79B4F", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Alpine ice window", "Light cool", Default with { Background = "#EFFAFF", Toolbar = "#D8F2FC", Selection = "#C3E2F2", TextColor = "#17334A", Accent = "#174A73", Separator = "#82A9BE", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Pink salt cloud", "Light violet & rose", Default with { Background = "#FFF0F4", Toolbar = "#FCE0E7", Selection = "#F4CFDA", TextColor = "#4A2131", Accent = "#742A49", Separator = "#BE849D", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Deep ultramarine enamel", "Near black", Default with { Background = "#08142E", Toolbar = "#070D23", Selection = "#1A2850", TextColor = "#EDF2FF", Accent = "#B6CAFF", Separator = "#566EAD", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black wine cellar", "Violet & rose", Default with { Background = "#280C14", Toolbar = "#19070D", Selection = "#401928", TextColor = "#FFF0F4", Accent = "#FFC3D3", Separator = "#92566A", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Charred olive bronze", "Warm", Default with { Background = "#1E2109", Toolbar = "#151705", Selection = "#32391B", TextColor = "#FAFFE7", Accent = "#E5F2A6", Separator = "#7E8751", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Butterscotch papyrus dawn", "Twilight warm", Default with { Background = "#D9B078", Toolbar = "#E7C28F", Selection = "#F3D7AD", TextColor = "#3D2C15", Accent = "#55390E", Separator = "#AC855A", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Amethyst concrete dawn", "Twilight violet & rose", Default with { Background = "#BBA5D9", Toolbar = "#CEBAE7", Selection = "#DFD0F2", TextColor = "#2D2443", Accent = "#453061", Separator = "#9179B5", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Glacial fern cloth dawn", "Twilight nature", Default with { Background = "#8DBAA7", Toolbar = "#A5CEB9", Selection = "#C2E2D1", TextColor = "#17392A", Accent = "#214935", Separator = "#709A85", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Redwood ink dusk", "Twilight warm", Default with { Background = "#744936", Toolbar = "#633D2D", Selection = "#523223", TextColor = "#FFF5E8", Accent = "#FFE0BA", Separator = "#A67964", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Prussian rain glass dusk", "Twilight cool", Default with { Background = "#395875", Toolbar = "#304B65", Selection = "#273D53", TextColor = "#F1F8FF", Accent = "#C7E8FF", Separator = "#7598B5", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Dusty plum silk dusk", "Twilight violet & rose", Default with { Background = "#65496F", Toolbar = "#563C60", Selection = "#47314F", TextColor = "#FFF5FF", Accent = "#F3D8FF", Separator = "#987AA5", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Lemon custard vellum", "Light warm", Default with { Background = "#FFF7D0", Toolbar = "#F9ECC0", Selection = "#EEDDA5", TextColor = "#3B301A", Accent = "#65470E", Separator = "#B29B65", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Icy turquoise parchment", "Light cool", Default with { Background = "#EBFCFF", Toolbar = "#D7F1F7", Selection = "#C2E3EA", TextColor = "#1C3742", Accent = "#245365", Separator = "#89AEB6", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Rose petal ceramic", "Light violet & rose", Default with { Background = "#FFF2F6", Toolbar = "#F9E1EB", Selection = "#EFD0E0", TextColor = "#432738", Accent = "#71314E", Separator = "#B98CA1", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Abyssal indigo velvet", "Near black", Default with { Background = "#101029", Toolbar = "#0A0A20", Selection = "#252444", TextColor = "#F4F1FF", Accent = "#CFCAFF", Separator = "#69668F", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Night fern lacquer", "Nature", Default with { Background = "#0C2116", Toolbar = "#07170F", Selection = "#1C3426", TextColor = "#E8FFF0", Accent = "#B0F3C9", Separator = "#537C60", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Charred saffron wood", "Warm", Default with { Background = "#281B0B", Toolbar = "#1A1207", Selection = "#3B2B17", TextColor = "#FFF7E4", Accent = "#FFE1A4", Separator = "#8E7854", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Faded saffron parchment dawn", "Twilight warm", Default with { Background = "#D8B98A", Toolbar = "#E7CEA3", Selection = "#F3E1BE", TextColor = "#402E17", Accent = "#5A3F1A", Separator = "#AD9063", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Iris silver mist dawn", "Twilight violet & rose", Default with { Background = "#BDA9D4", Toolbar = "#D0BFE2", Selection = "#E3D3EF", TextColor = "#352743", Accent = "#4B3465", Separator = "#967FAC", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Green jasper cloth dawn", "Twilight nature", Default with { Background = "#A4C1A9", Toolbar = "#B8D2BD", Selection = "#CDE2CF", TextColor = "#24382B", Accent = "#2C4737", Separator = "#829E89", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Plum cedar leather dusk", "Twilight violet & rose", Default with { Background = "#684555", Toolbar = "#593B48", Selection = "#4A303B", TextColor = "#FFF4FA", Accent = "#FFDEE9", Separator = "#9C7586", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Deep rain fjord dusk", "Twilight cool", Default with { Background = "#365B6E", Toolbar = "#2D4D5F", Selection = "#253F4D", TextColor = "#F3FAFF", Accent = "#C8EDFF", Separator = "#759CAD", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Olive ochre bookcloth dusk", "Twilight nature", Default with { Background = "#5B6135", Toolbar = "#4D532D", Selection = "#414626", TextColor = "#FAFFE8", Accent = "#E9F5AF", Separator = "#91976A", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Lemon silk bookplate", "Light warm", Default with { Background = "#FFF8D5", Toolbar = "#F9EBC0", Selection = "#EEDCA7", TextColor = "#382E18", Accent = "#60440C", Separator = "#B29A65", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Polar teal drafting glass", "Light cool", Default with { Background = "#E9FAFF", Toolbar = "#D4EFF6", Selection = "#C0E2EB", TextColor = "#1B3541", Accent = "#245164", Separator = "#88ADB7", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Rose porcelain manuscript", "Light violet & rose", Default with { Background = "#FFF3F7", Toolbar = "#F9E2EC", Selection = "#F0D1E1", TextColor = "#432738", Accent = "#71314E", Separator = "#BA8DA2", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Abyssal sapphire bookcloth", "Near black", Default with { Background = "#10132A", Toolbar = "#0A0D20", Selection = "#252844", TextColor = "#F4F2FF", Accent = "#CFD0FF", Separator = "#696B91", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Night cedar enamel", "Nature", Default with { Background = "#0C2217", Toolbar = "#07180F", Selection = "#1C3527", TextColor = "#E8FFF0", Accent = "#B0F3C9", Separator = "#537D61", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Charred amber timber", "Warm", Default with { Background = "#291C0B", Toolbar = "#1B1207", Selection = "#3C2C17", TextColor = "#FFF7E4", Accent = "#FFE1A4", Separator = "#8F7955", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Amber paper loom dawn", "Twilight warm", Default with { Background = "#D9BA8B", Toolbar = "#E8CFA4", Selection = "#F4E2BF", TextColor = "#402E17", Accent = "#5A3F1A", Separator = "#AE9164", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Iris silver bookcloth dawn", "Twilight violet & rose", Default with { Background = "#BEAAD5", Toolbar = "#D1C0E3", Selection = "#E4D4F0", TextColor = "#352743", Accent = "#4B3465", Separator = "#9780AD", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Jasper fern canvas dawn", "Twilight nature", Default with { Background = "#A5C2AA", Toolbar = "#B9D3BE", Selection = "#CEE3D0", TextColor = "#24382B", Accent = "#2C4737", Separator = "#839F8A", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Mulberry cedar tapestry dusk", "Twilight violet & rose", Default with { Background = "#694656", Toolbar = "#5A3C49", Selection = "#4B313C", TextColor = "#FFF4FA", Accent = "#FFDEE9", Separator = "#9D7687", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Deep harbor rain dusk", "Twilight cool", Default with { Background = "#375C6F", Toolbar = "#2E4E60", Selection = "#26404E", TextColor = "#F3FAFF", Accent = "#C8EDFF", Separator = "#769DAE", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Olive ochre canvas dusk", "Twilight nature", Default with { Background = "#5C6236", Toolbar = "#4E542E", Selection = "#424727", TextColor = "#FAFFE8", Accent = "#E9F5AF", Separator = "#92986B", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Honey quartz drafting paper", "Light warm", Default with { Background = "#FFF9D8", Toolbar = "#FAEDD0", Selection = "#EFDCAC", TextColor = "#392E18", Accent = "#62440D", Separator = "#B39B66", Typography = new WorkspaceTypography("Aptos", "Georgia", "Consolas", "Cambria", "Consolas") }),
            ("Polar opaline stationery", "Light cool", Default with { Background = "#EBFBFF", Toolbar = "#D6F0F8", Selection = "#C2E3EC", TextColor = "#1C3542", Accent = "#245265", Separator = "#89AEB8", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Cascadia Mono", "Verdana", "Cascadia Mono") }),
            ("Peony chalk manuscript", "Light violet & rose", Default with { Background = "#FFF4F8", Toolbar = "#FAE3ED", Selection = "#F1D2E2", TextColor = "#432738", Accent = "#71314E", Separator = "#BB8EA3", Typography = new WorkspaceTypography("Corbel", "Marcellus", "Courier New", "Constantia", "Courier New") }),
            ("Abyssal sapphire slate", "Near black", Default with { Background = "#10142B", Toolbar = "#0A0E21", Selection = "#252945", TextColor = "#F4F2FF", Accent = "#CFD0FF", Separator = "#6A6C92", Typography = new WorkspaceTypography("Bahnschrift", "Cinzel", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Night cypress bookcloth", "Nature", Default with { Background = "#0D2318", Toolbar = "#081910", Selection = "#1D3628", TextColor = "#E8FFF0", Accent = "#B0F3C9", Separator = "#547E62", Typography = new WorkspaceTypography("Candara", "Garamond", "Iosevka", "Georgia", "Iosevka") }),
            ("Charred amber pottery", "Warm", Default with { Background = "#2A1D0C", Toolbar = "#1C1308", Selection = "#3D2D18", TextColor = "#FFF7E4", Accent = "#FFE1A4", Separator = "#907A56", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier Prime", "Book Antiqua", "Courier Prime") }),
            ("Amber willow linen dawn", "Twilight warm", Default with { Background = "#DABA8C", Toolbar = "#E9D0A5", Selection = "#F5E3C0", TextColor = "#402E17", Accent = "#5A3F1A", Separator = "#AF9265", Typography = new WorkspaceTypography("Gill Sans MT", "Bree Serif", "Fira Code", "Lora", "Fira Code") }),
            ("Iris pearl loom dawn", "Twilight violet & rose", Default with { Background = "#BFABD6", Toolbar = "#D2C1E4", Selection = "#E5D5F1", TextColor = "#352743", Accent = "#4B3465", Separator = "#9881AE", Typography = new WorkspaceTypography("Quicksand", "Cormorant Garamond", "Victor Mono", "Literata", "Victor Mono") }),
            ("Jasper meadow paper dawn", "Twilight nature", Default with { Background = "#A6C3AB", Toolbar = "#BAD4BF", Selection = "#CFE4D1", TextColor = "#24382B", Accent = "#2C4737", Separator = "#84A08B", Typography = new WorkspaceTypography("Century Gothic", "Roboto Slab", "Geist Mono", "Palatino Linotype", "Geist Mono") }),
            ("Mulberry oak vellum dusk", "Twilight violet & rose", Default with { Background = "#6A4757", Toolbar = "#5B3D4A", Selection = "#4C323D", TextColor = "#FFF4FA", Accent = "#FFDEE9", Separator = "#9E7788", Typography = new WorkspaceTypography("Optima", "Fraunces", "IBM Plex Mono", "Georgia", "IBM Plex Mono") }),
            ("Deep harbor storm dusk", "Twilight cool", Default with { Background = "#385D70", Toolbar = "#2F4F61", Selection = "#27414F", TextColor = "#F3FAFF", Accent = "#C8EDFF", Separator = "#779EAF", Typography = new WorkspaceTypography("Public Sans", "Barlow", "Source Code Pro", "Public Sans", "Source Code Pro") }),
            ("Olive ochre vellum dusk", "Twilight nature", Default with { Background = "#5D6337", Toolbar = "#4F552F", Selection = "#434828", TextColor = "#FAFFE8", Accent = "#E9F5AF", Separator = "#93996C", Typography = new WorkspaceTypography("Tahoma", "Bookman Old Style", "Commit Mono", "Alegreya", "Commit Mono") }),
            ("Porcelain lemon atelier", "Light warm", Default with { Background = "#FFFBE8", Toolbar = "#F5EBC5", Selection = "#E9D9A6", TextColor = "#302913", Accent = "#59420B", Separator = "#B9A775", Typography = new WorkspaceTypography("Tahoma", "Baskerville", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Glacier mint porcelain", "Light nature", Default with { Background = "#EEFFF6", Toolbar = "#D9F5E6", Selection = "#C0E7D4", TextColor = "#153628", Accent = "#21563D", Separator = "#85B7A0", Typography = new WorkspaceTypography("Segoe UI", "Book Antiqua", "Consolas", "Georgia", "Consolas") }),
            ("Lavender ice archive", "Light violet & rose", Default with { Background = "#F8F3FF", Toolbar = "#EDE2FA", Selection = "#DCCBED", TextColor = "#302442", Accent = "#51346E", Separator = "#AD96C7", Typography = new WorkspaceTypography("Candara", "Palatino Linotype", "Courier New", "Constantia", "Courier New") }),
            ("Obsidian teal inkwell", "Near black", Default with { Background = "#091E20", Toolbar = "#061719", Selection = "#173438", TextColor = "#ECFFFC", Accent = "#A3EBDD", Separator = "#537F7C", Typography = new WorkspaceTypography("Verdana", "Cambria", "Cascadia Code", "Calibri", "Cascadia Code") }),
            ("Midnight aubergine press", "Violet & rose", Default with { Background = "#211128", Toolbar = "#170C1D", Selection = "#38243F", TextColor = "#FFF4FF", Accent = "#F2C6FF", Separator = "#896697", Typography = new WorkspaceTypography("Trebuchet MS", "Garamond", "Consolas", "Georgia", "Consolas") }),
            ("Blackened copper archive", "Warm", Default with { Background = "#26160D", Toolbar = "#1C1009", Selection = "#3D291B", TextColor = "#FFF3E8", Accent = "#FFD4AD", Separator = "#9A7050", Typography = new WorkspaceTypography("Aptos", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Muted terracotta dawn", "Twilight warm", Default with { Background = "#C99783", Toolbar = "#DFB5A3", Selection = "#EFD0C2", TextColor = "#352019", Accent = "#502D21", Separator = "#A87764", Typography = new WorkspaceTypography("Corbel", "Georgia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Rainwashed periwinkle dawn", "Twilight cool", Default with { Background = "#A3ADCE", Toolbar = "#BCC7DF", Selection = "#D3DCEF", TextColor = "#202940", Accent = "#293D64", Separator = "#7885AB", Typography = new WorkspaceTypography("Calibri", "Palatino Linotype", "Consolas", "Cambria", "Consolas") }),
            ("Sage limestone dawn", "Twilight nature", Default with { Background = "#ADB89A", Toolbar = "#C4CDB5", Selection = "#DEE4D1", TextColor = "#27321B", Accent = "#374723", Separator = "#879675", Typography = new WorkspaceTypography("Tahoma", "Book Antiqua", "Courier New", "Georgia", "Courier New") }),
            ("Cobalt velvet dusk", "Twilight cool", Default with { Background = "#42537D", Toolbar = "#38466A", Selection = "#2C3757", TextColor = "#F4F7FF", Accent = "#D7E4FF", Separator = "#7E91B9", Typography = new WorkspaceTypography("Verdana", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Madder velvet dusk", "Twilight violet & rose", Default with { Background = "#754653", Toolbar = "#643B47", Selection = "#51303A", TextColor = "#FFF4F6", Accent = "#FFDCE5", Separator = "#A97986", Typography = new WorkspaceTypography("Candara", "Garamond", "Consolas", "Georgia", "Consolas") }),
            ("Forest bronze dusk", "Twilight nature", Default with { Background = "#4F633D", Toolbar = "#425433", Selection = "#36452A", TextColor = "#F5FFEA", Accent = "#DDF2B9", Separator = "#83966F", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Magnolia ivory engraver", "Light warm", Default with { Background = "#FFF8EE", Toolbar = "#F7EBDD", Selection = "#E9D7C3", TextColor = "#392A20", Accent = "#654225", Separator = "#BBA28B", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Aquamarine frost cartography", "Light cool", Default with { Background = "#F0FCFF", Toolbar = "#D9F2F5", Selection = "#C2E5E9", TextColor = "#18353C", Accent = "#24545E", Separator = "#89B2B9", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Pear blossom sketchbook", "Light nature", Default with { Background = "#F5FFEA", Toolbar = "#E2F4D0", Selection = "#D0E6B9", TextColor = "#293719", Accent = "#435B24", Separator = "#A0B77E", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Indigo obsidian engraver", "Near black", Default with { Background = "#131227", Toolbar = "#0D0C1D", Selection = "#282641", TextColor = "#F5F3FF", Accent = "#D9D2FF", Separator = "#757098", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Mono", "Aptos", "Cascadia Mono") }),
            ("Black plum enamel ledger", "Violet & rose", Default with { Background = "#25131E", Toolbar = "#1B0E16", Selection = "#3D2636", TextColor = "#FFF3FB", Accent = "#F9CDE7", Separator = "#946C86", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Midnight kelp ink folio", "Nature", Default with { Background = "#10231F", Toolbar = "#081A15", Selection = "#213A32", TextColor = "#EEFFF8", Accent = "#B7F3DD", Separator = "#5C8879", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Dusty apricot engraving dawn", "Twilight warm", Default with { Background = "#C9AA89", Toolbar = "#E0C3A6", Selection = "#EED5BC", TextColor = "#342719", Accent = "#50391F", Separator = "#A58B70", Typography = new WorkspaceTypography("Trebuchet MS", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Silver lilac ceramic ledger dawn", "Twilight violet & rose", Default with { Background = "#B5A9C7", Toolbar = "#CFC1DB", Selection = "#E2D5EB", TextColor = "#30273F", Accent = "#473659", Separator = "#9382A9", Typography = new WorkspaceTypography("Candara", "Garamond", "Consolas", "Georgia", "Consolas") }),
            ("Rainwashed eucalyptus folio dawn", "Twilight nature", Default with { Background = "#98B6AB", Toolbar = "#B2CDC2", Selection = "#C9E1D5", TextColor = "#19342B", Accent = "#23483B", Separator = "#77998B", Typography = new WorkspaceTypography("Calibri", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Smoked garnet engraving dusk", "Twilight violet & rose", Default with { Background = "#704353", Toolbar = "#603847", Selection = "#4D2C38", TextColor = "#FFF3F9", Accent = "#FFD9EB", Separator = "#A07387", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Ocean basalt cartography dusk", "Twilight cool", Default with { Background = "#365C73", Toolbar = "#2D4D61", Selection = "#243E4F", TextColor = "#F0FAFF", Accent = "#C5E9FF", Separator = "#7498AC", Typography = new WorkspaceTypography("Bahnschrift", "Georgia", "Consolas", "Aptos", "Consolas") }),
            ("Warm juniper manuscript dusk", "Twilight nature", Default with { Background = "#56643C", Toolbar = "#485534", Selection = "#3B462B", TextColor = "#F8FFEA", Accent = "#E3F4B8", Separator = "#8D9B70", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Moonmilk marigold typesetter", "Light warm", Default with { Background = "#FFFAEF", Toolbar = "#F7EACF", Selection = "#E8D6AD", TextColor = "#302616", Accent = "#5A421B", Separator = "#B9A27D", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Porcelain estuary manuscript", "Light cool", Default with { Background = "#EFFCFA", Toolbar = "#D8F2ED", Selection = "#C2E5DF", TextColor = "#19352E", Accent = "#245344", Separator = "#89B4AA", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Lilac sugar drafting paper", "Light violet & rose", Default with { Background = "#F9F4FF", Toolbar = "#EEE3F8", Selection = "#DFCFED", TextColor = "#36243F", Accent = "#57356D", Separator = "#AE97C3", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Abyssal peacock typecase", "Near black", Default with { Background = "#0B1B23", Toolbar = "#07131A", Selection = "#20343D", TextColor = "#F0FAFF", Accent = "#A9E7F3", Separator = "#547C8A", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black cherry typesetter", "Violet & rose", Default with { Background = "#25111B", Toolbar = "#1A0B13", Selection = "#3E2332", TextColor = "#FFF4FA", Accent = "#FFD2E7", Separator = "#956B80", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Smoked umber observatory", "Warm", Default with { Background = "#21180F", Toolbar = "#180F08", Selection = "#392B1C", TextColor = "#FFF5E8", Accent = "#F9D6AE", Separator = "#967A5D", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Ochre sandstone manuscript dawn", "Twilight warm", Default with { Background = "#CBA785", Toolbar = "#DFBFA1", Selection = "#EED3B6", TextColor = "#302319", Accent = "#4E351D", Separator = "#A98B6E", Typography = new WorkspaceTypography("Trebuchet MS", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Wisteria graphite manuscript dawn", "Twilight violet & rose", Default with { Background = "#B7AAC9", Toolbar = "#CDBFD9", Selection = "#E2D4EA", TextColor = "#30263F", Accent = "#443455", Separator = "#9281A9", Typography = new WorkspaceTypography("Candara", "Garamond", "Consolas", "Georgia", "Consolas") }),
            ("Eucalyptus opal manuscript dawn", "Twilight nature", Default with { Background = "#9FB8A8", Toolbar = "#B6CDBD", Selection = "#D0E2D2", TextColor = "#20352B", Accent = "#294637", Separator = "#819B89", Typography = new WorkspaceTypography("Calibri", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Blackberry lacquer manuscript dusk", "Twilight violet & rose", Default with { Background = "#704057", Toolbar = "#60354A", Selection = "#502C3C", TextColor = "#FFF3FA", Accent = "#FFD6EC", Separator = "#A27489", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Petrol granite manuscript dusk", "Twilight cool", Default with { Background = "#395D69", Toolbar = "#304F5A", Selection = "#28424C", TextColor = "#F0FBFF", Accent = "#C4EDF5", Separator = "#749BA7", Typography = new WorkspaceTypography("Bahnschrift", "Georgia", "Consolas", "Aptos", "Consolas") }),
            ("Olive bronze manuscript dusk", "Twilight nature", Default with { Background = "#56643D", Toolbar = "#495534", Selection = "#3C462B", TextColor = "#F8FFED", Accent = "#E3F4B9", Separator = "#8D9B71", Typography = new WorkspaceTypography("Corbel", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Vanilla vellum astronomer", "Light warm", Default with { Background = "#FFFBEF", Toolbar = "#F6EBD2", Selection = "#E9D9B3", TextColor = "#322719", Accent = "#563D17", Separator = "#B8A17C", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Frozen aquifer stationery", "Light cool", Default with { Background = "#EFFBFF", Toolbar = "#DBF0F6", Selection = "#C4E3EA", TextColor = "#19353D", Accent = "#255361", Separator = "#89B0BA", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Pistachio porcelain folio", "Light nature", Default with { Background = "#F6FFEB", Toolbar = "#E5F3D5", Selection = "#D3E6BE", TextColor = "#273518", Accent = "#405923", Separator = "#A1B781", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Nocturnal petrol typecase", "Near black", Default with { Background = "#0A1D25", Toolbar = "#07141B", Selection = "#1F3541", TextColor = "#F0FAFF", Accent = "#AFE8F9", Separator = "#557D8F", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black currant observatory", "Violet & rose", Default with { Background = "#23121D", Toolbar = "#190D16", Selection = "#3B2335", TextColor = "#FFF4FC", Accent = "#FBD1F0", Separator = "#936C86", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Blackened walnut engraver", "Warm", Default with { Background = "#22170D", Toolbar = "#180F09", Selection = "#3B291B", TextColor = "#FFF5E8", Accent = "#F9D7AF", Separator = "#98795D", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Honeyclay typesetter dawn", "Twilight warm", Default with { Background = "#CDA986", Toolbar = "#E1C1A3", Selection = "#F0D6B9", TextColor = "#322419", Accent = "#4D351D", Separator = "#AB8B6F", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Thistle graphite typesetter dawn", "Twilight violet & rose", Default with { Background = "#B9ACCC", Toolbar = "#CFC2DE", Selection = "#E3D6ED", TextColor = "#30263F", Accent = "#453556", Separator = "#9583AB", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Celadon limestone typesetter dawn", "Twilight nature", Default with { Background = "#A1BAAB", Toolbar = "#B8D0C0", Selection = "#D2E4D5", TextColor = "#20352B", Accent = "#294637", Separator = "#829D8A", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Mulled berry typesetter dusk", "Twilight violet & rose", Default with { Background = "#714158", Toolbar = "#61364B", Selection = "#512C3D", TextColor = "#FFF3FA", Accent = "#FFD6EC", Separator = "#A3758A", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Tidal basalt typesetter dusk", "Twilight cool", Default with { Background = "#3A5E6B", Toolbar = "#314F5B", Selection = "#29434D", TextColor = "#F0FBFF", Accent = "#C5EDF6", Separator = "#759CA9", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Olive resin typesetter dusk", "Twilight nature", Default with { Background = "#57653E", Toolbar = "#495635", Selection = "#3D472C", TextColor = "#F8FFED", Accent = "#E4F4BA", Separator = "#8E9C72", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Ivory apricot lithograph", "Light warm", Default with { Background = "#FFFAF0", Toolbar = "#F7ECDD", Selection = "#EAD8BF", TextColor = "#34281D", Accent = "#5C4029", Separator = "#BBA38B", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Glacial river lithograph", "Light cool", Default with { Background = "#F0FCFE", Toolbar = "#D9F2F6", Selection = "#C2E4EA", TextColor = "#19343E", Accent = "#225363", Separator = "#89B3BC", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Lilac porcelain lithograph", "Light violet & rose", Default with { Background = "#FBF5FF", Toolbar = "#F0E3F7", Selection = "#E0CDED", TextColor = "#352641", Accent = "#54366D", Separator = "#AF96C2", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Abyssal spruce lithograph", "Nature", Default with { Background = "#0B201A", Toolbar = "#07170F", Selection = "#20372B", TextColor = "#EEFFF4", Accent = "#B0F4CB", Separator = "#57846C", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Midnight damson lithograph", "Violet & rose", Default with { Background = "#221226", Toolbar = "#180D1B", Selection = "#39263E", TextColor = "#FFF4FF", Accent = "#F0C9FA", Separator = "#8C6999", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Blackened sienna lithograph", "Warm", Default with { Background = "#24170E", Toolbar = "#1A1009", Selection = "#3C291C", TextColor = "#FFF6E9", Accent = "#F9D6AC", Separator = "#99785B", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Apricot clay lithograph dawn", "Twilight warm", Default with { Background = "#CEAB89", Toolbar = "#E2C3A6", Selection = "#F0D7BB", TextColor = "#322419", Accent = "#4E361F", Separator = "#AA8B70", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Wisteria ash lithograph dawn", "Twilight violet & rose", Default with { Background = "#BAADCE", Toolbar = "#D0C3E0", Selection = "#E4D7EE", TextColor = "#30263F", Accent = "#453556", Separator = "#9683AB", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Celadon shale lithograph dawn", "Twilight nature", Default with { Background = "#A2BBAC", Toolbar = "#BAD1C2", Selection = "#D4E5D6", TextColor = "#20352B", Accent = "#294637", Separator = "#839E8B", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Mulled rose lithograph dusk", "Twilight violet & rose", Default with { Background = "#724259", Toolbar = "#62374C", Selection = "#522D3E", TextColor = "#FFF3FA", Accent = "#FFD6ED", Separator = "#A4768B", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Ocean slate lithograph dusk", "Twilight cool", Default with { Background = "#3B5F6C", Toolbar = "#32515C", Selection = "#2A444E", TextColor = "#F0FBFF", Accent = "#C6EDF6", Separator = "#769DAA", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Olive tapestry lithograph dusk", "Twilight nature", Default with { Background = "#58663F", Toolbar = "#4A5736", Selection = "#3E482D", TextColor = "#F8FFED", Accent = "#E4F4BA", Separator = "#8F9D73", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Apricot milkglass botanical", "Light warm", Default with { Background = "#FFF5E4", Toolbar = "#F7E3C2", Selection = "#EBCFA6", TextColor = "#332619", Accent = "#624016", Separator = "#B49B77", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Consolas", "Cambria", "Consolas") }),
            ("Polar blue porcelain", "Light cool", Default with { Background = "#F0F6FF", Toolbar = "#DCE8F9", Selection = "#C9D9F0", TextColor = "#1D2C45", Accent = "#2A4674", Separator = "#8CA1C0", Typography = new WorkspaceTypography("Segoe UI", "Constantia", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Pale rosewater studio", "Light violet & rose", Default with { Background = "#FFF4F6", Toolbar = "#F6DFE5", Selection = "#EBCBD6", TextColor = "#40252E", Accent = "#6D354D", Separator = "#BD91A1", Typography = new WorkspaceTypography("Candara", "Garamond", "Courier New", "Constantia", "Courier New") }),
            ("Deep forest enamel", "Nature", Default with { Background = "#102016", Toolbar = "#0B180F", Selection = "#233A29", TextColor = "#F1FFF2", Accent = "#B5F2C2", Separator = "#60886B", Typography = new WorkspaceTypography("Verdana", "Rockwell", "Consolas", "Georgia", "Consolas") }),
            ("Inkstone cobalt atelier", "Near black", Default with { Background = "#10182B", Toolbar = "#0A1020", Selection = "#26334C", TextColor = "#F1F5FF", Accent = "#BFD6FF", Separator = "#657DA6", Typography = new WorkspaceTypography("Bahnschrift", "Cambria", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Black coffee rosewood", "Warm", Default with { Background = "#241713", Toolbar = "#1B100D", Selection = "#3C2B26", TextColor = "#FFF5EF", Accent = "#FFD9C7", Separator = "#9C7568", Typography = new WorkspaceTypography("Corbel", "Palatino Linotype", "Courier New", "Georgia", "Courier New") }),
            ("Amber vellum dawn", "Twilight warm", Default with { Background = "#D1B27B", Toolbar = "#E5C895", Selection = "#F0D9AE", TextColor = "#352916", Accent = "#503A17", Separator = "#A78D60", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Cambria", "Consolas") }),
            ("Mist blue quartz dawn", "Twilight cool", Default with { Background = "#A6BACD", Toolbar = "#C0D1DF", Selection = "#D5E1EE", TextColor = "#203144", Accent = "#2D4764", Separator = "#829BB5", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Rosewood silk dawn", "Twilight violet & rose", Default with { Background = "#C6A7B4", Toolbar = "#DDBEC9", Selection = "#EBD4DE", TextColor = "#37232C", Accent = "#553342", Separator = "#A98598", Typography = new WorkspaceTypography("Candara", "Garamond", "Courier New", "Georgia", "Courier New") }),
            ("Stormy indigo silk dusk", "Twilight cool", Default with { Background = "#414E77", Toolbar = "#354162", Selection = "#293451", TextColor = "#F6F8FF", Accent = "#D9E3FF", Separator = "#7F8EB4", Typography = new WorkspaceTypography("Verdana", "Constantia", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Mulberry copper dusk", "Twilight violet & rose", Default with { Background = "#69414B", Toolbar = "#59353E", Selection = "#492B34", TextColor = "#FFF4F5", Accent = "#FFDCE4", Separator = "#9C7380", Typography = new WorkspaceTypography("Corbel", "Book Antiqua", "Consolas", "Georgia", "Consolas") }),
            ("Pine patina dusk", "Twilight nature", Default with { Background = "#425E50", Toolbar = "#354F42", Selection = "#293E34", TextColor = "#F3FFF6", Accent = "#C6F3D6", Separator = "#789989", Typography = new WorkspaceTypography("Tahoma", "Palatino Linotype", "Courier New", "Constantia", "Courier New") }),
            ("Buttermilk olive parchment", "Light nature", Default with { Background = "#F9FBE9", Toolbar = "#EEF0CF", Selection = "#DEE6B6", TextColor = "#29331D", Accent = "#435722", Separator = "#A9B28B", Typography = new WorkspaceTypography("Calibri", "Bookman Old Style", "Cascadia Code", "Georgia", "Cascadia Code") }),
            ("Pearl blue stationery", "Light cool", Default with { Background = "#F5F9FF", Toolbar = "#E5EBF7", Selection = "#CFDDF0", TextColor = "#26334B", Accent = "#334E77", Separator = "#97A9C2", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Consolas", "Constantia", "Consolas") }),
            ("Peach chalk notebook", "Light warm", Default with { Background = "#FFF8F1", Toolbar = "#F8E8DD", Selection = "#EDCEBC", TextColor = "#38251E", Accent = "#633B2B", Separator = "#B99A87", Typography = new WorkspaceTypography("Candara", "Garamond", "Courier New", "Georgia", "Courier New") }),
            ("Deep plum inkstone", "Violet & rose", Default with { Background = "#21101E", Toolbar = "#170C15", Selection = "#392235", TextColor = "#FFF3FB", Accent = "#FBC7EB", Separator = "#956E8C", Typography = new WorkspaceTypography("Corbel", "Palatino Linotype", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Abyssal steel archive", "Near black", Default with { Background = "#101B26", Toolbar = "#0B131D", Selection = "#253544", TextColor = "#EFF9FF", Accent = "#B8E4FB", Separator = "#628295", Typography = new WorkspaceTypography("Bahnschrift", "Rockwell", "Consolas", "Aptos", "Consolas") }),
            ("Dark bronze cedar", "Warm", Default with { Background = "#261D12", Toolbar = "#1A130B", Selection = "#3D3021", TextColor = "#FFF8EA", Accent = "#F6D7A8", Separator = "#94795A", Typography = new WorkspaceTypography("Tahoma", "Cambria", "Courier New", "Constantia", "Courier New") }),
            ("Moss silk dawn", "Twilight nature", Default with { Background = "#ADB99A", Toolbar = "#C6D0B6", Selection = "#DCE2CA", TextColor = "#28341E", Accent = "#364B24", Separator = "#819475", Typography = new WorkspaceTypography("Trebuchet MS", "Georgia", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Lavender slate dawn", "Twilight violet & rose", Default with { Background = "#B5AAC9", Toolbar = "#CFC1DE", Selection = "#E2D5EF", TextColor = "#30263D", Accent = "#47365D", Separator = "#9485AC", Typography = new WorkspaceTypography("Calibri", "Palatino Linotype", "Consolas", "Constantia", "Consolas") }),
            ("Honey paper dawn", "Twilight warm", Default with { Background = "#C8AD85", Toolbar = "#E0C5A0", Selection = "#EDD6B9", TextColor = "#342719", Accent = "#523A20", Separator = "#A48A6D", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Georgia", "Courier New") }),
            ("Steel sapphire dusk", "Twilight cool", Default with { Background = "#3E5876", Toolbar = "#344B65", Selection = "#293C52", TextColor = "#F4FAFF", Accent = "#D0E5FF", Separator = "#7B94B3", Typography = new WorkspaceTypography("Verdana", "Cambria", "Cascadia Mono", "Aptos", "Cascadia Mono") }),
            ("Forest velvet dusk", "Twilight nature", Default with { Background = "#405D42", Toolbar = "#354F37", Selection = "#2A402C", TextColor = "#F4FFF3", Accent = "#D3F3CC", Separator = "#789A76", Typography = new WorkspaceTypography("Corbel", "Garamond", "Consolas", "Georgia", "Consolas") }),
            ("Garnet suede dusk", "Twilight violet & rose", Default with { Background = "#69424D", Toolbar = "#583641", Selection = "#482C35", TextColor = "#FFF4F9", Accent = "#FFDBE9", Separator = "#9C7484", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Constantia", "Courier New") }),
            ("Vanilla oat ledger", "Light warm", Default with { Background = "#FFF9EB", Toolbar = "#F7EAD0", Selection = "#E9D7B4", TextColor = "#34291B", Accent = "#593F20", Separator = "#B6A07E", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Arctic lilac ledger", "Light violet & rose", Default with { Background = "#F8F5FF", Toolbar = "#EDE7F9", Selection = "#DCD1EE", TextColor = "#34283F", Accent = "#52376C", Separator = "#AA98BF", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Mint ceramic ledger", "Light nature", Default with { Background = "#F0FFF6", Toolbar = "#DDF1E5", Selection = "#C6E4D1", TextColor = "#20372A", Accent = "#31583E", Separator = "#8BAF99", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Obsidian jade ledger", "Near black", Default with { Background = "#0B1C19", Toolbar = "#071410", Selection = "#20362E", TextColor = "#F0FFF8", Accent = "#B2F1DA", Separator = "#548877", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Nocturne aubergine ledger", "Violet & rose", Default with { Background = "#231326", Toolbar = "#190D1C", Selection = "#3C263F", TextColor = "#FFF4FF", Accent = "#F4CAFA", Separator = "#916C99", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Roasted chestnut ledger", "Warm", Default with { Background = "#24190F", Toolbar = "#1B110A", Selection = "#3D2C1E", TextColor = "#FFF6E9", Accent = "#F9D6AA", Separator = "#99785A", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Golden clay ledger dawn", "Twilight warm", Default with { Background = "#CFAE8C", Toolbar = "#E3C4A6", Selection = "#EFD8BC", TextColor = "#322419", Accent = "#4D361F", Separator = "#AC8E71", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Periwinkle stone ledger dawn", "Twilight cool", Default with { Background = "#ADB5CF", Toolbar = "#C6CDE3", Selection = "#DBDFF0", TextColor = "#293147", Accent = "#30405D", Separator = "#8C99B7", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Sage linen ledger dawn", "Twilight nature", Default with { Background = "#A5BAAA", Toolbar = "#BCD0C0", Selection = "#D5E4D6", TextColor = "#21352B", Accent = "#294637", Separator = "#839D8B", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Claret silk ledger dusk", "Twilight violet & rose", Default with { Background = "#70434F", Toolbar = "#603841", Selection = "#502D38", TextColor = "#FFF3FA", Accent = "#FFD6E9", Separator = "#A37687", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Ocean ink ledger dusk", "Twilight cool", Default with { Background = "#3B596A", Toolbar = "#324C5A", Selection = "#293E49", TextColor = "#F0FBFF", Accent = "#C5ECF7", Separator = "#7598A7", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Moss bronze ledger dusk", "Twilight nature", Default with { Background = "#53643F", Toolbar = "#465536", Selection = "#39462C", TextColor = "#F8FFED", Accent = "#E3F4BC", Separator = "#8B9C74", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Cream papyrus studio", "Light warm", Default with { Background = "#FFF9E9", Toolbar = "#F5E7CC", Selection = "#E7D5B1", TextColor = "#34281C", Accent = "#593F22", Separator = "#B39F80", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Snow quartz studio", "Light cool", Default with { Background = "#F4FAFF", Toolbar = "#E0EEF7", Selection = "#CBDDEA", TextColor = "#233447", Accent = "#304D68", Separator = "#92A8BD", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Rose porcelain studio", "Light violet & rose", Default with { Background = "#FFF6F9", Toolbar = "#F6E3EB", Selection = "#EACEDC", TextColor = "#412733", Accent = "#63364E", Separator = "#BE98AB", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Deep teal graphite", "Near black", Default with { Background = "#101D20", Toolbar = "#0A1417", Selection = "#23363B", TextColor = "#F0FCFF", Accent = "#B7EAF1", Separator = "#66878C", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Plum velvet ink", "Violet & rose", Default with { Background = "#241225", Toolbar = "#190D1A", Selection = "#3A263D", TextColor = "#FFF4FF", Accent = "#F3CAFA", Separator = "#916B98", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Charred amber oak", "Warm", Default with { Background = "#251A10", Toolbar = "#1B120B", Selection = "#3C2E20", TextColor = "#FFF7E9", Accent = "#F7D8AE", Separator = "#94795D", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Fawn sandstone dawn", "Twilight warm", Default with { Background = "#CDAF8E", Toolbar = "#E3C6A9", Selection = "#F0D9BE", TextColor = "#34261A", Accent = "#4F371F", Separator = "#AA8E75", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Blue linen dawn", "Twilight cool", Default with { Background = "#ABBACD", Toolbar = "#C2D2E0", Selection = "#D6E3EE", TextColor = "#243448", Accent = "#30445D", Separator = "#859BB3", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Eucalyptus parchment dawn", "Twilight nature", Default with { Background = "#A7BBA8", Toolbar = "#BDD0BC", Selection = "#D6E5D1", TextColor = "#243629", Accent = "#304831", Separator = "#859D87", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Mulberry velvet dusk", "Twilight violet & rose", Default with { Background = "#6D424F", Toolbar = "#5D3742", Selection = "#4C2D37", TextColor = "#FFF4FA", Accent = "#FFD8E9", Separator = "#A07588", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Slate ocean dusk", "Twilight cool", Default with { Background = "#3C5A6B", Toolbar = "#324D5C", Selection = "#293F4A", TextColor = "#F0FAFF", Accent = "#C7ECF7", Separator = "#7899A8", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Juniper bronze dusk", "Twilight nature", Default with { Background = "#516442", Toolbar = "#455538", Selection = "#39462E", TextColor = "#F8FFED", Accent = "#E4F4C0", Separator = "#8D9C76", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Discovery atelier Lemon porcelain", "Light warm", Default with { Background = "#FFFCE7", Toolbar = "#F7EFC7", Selection = "#E9DBA8", TextColor = "#302915", Accent = "#594311", Separator = "#B3A179", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Discovery atelier Seafoam chalk", "Light nature", Default with { Background = "#F1FFF8", Toolbar = "#DEF2E8", Selection = "#C6E6D6", TextColor = "#17372A", Accent = "#28543D", Separator = "#89AB99", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Discovery atelier Silver periwinkle", "Light cool", Default with { Background = "#F2F5FF", Toolbar = "#E2E8F8", Selection = "#CED8EF", TextColor = "#24304B", Accent = "#344B77", Separator = "#93A2C3", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Discovery atelier Midnight ocean", "Near black", Default with { Background = "#0C1827", Toolbar = "#08111C", Selection = "#23334A", TextColor = "#F1F8FF", Accent = "#B8DFFF", Separator = "#617EAA", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Discovery atelier Black mulberry", "Violet & rose", Default with { Background = "#211018", Toolbar = "#180B12", Selection = "#3A222D", TextColor = "#FFF4F8", Accent = "#F9C7DD", Separator = "#95687E", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Discovery atelier Dark olive lacquer", "Nature", Default with { Background = "#1B2111", Toolbar = "#12180B", Selection = "#303922", TextColor = "#F8FFEC", Accent = "#E2F2B3", Separator = "#7E8C60", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Discovery atelier Warm parchment dawn", "Twilight warm", Default with { Background = "#CEB58E", Toolbar = "#E3CBA9", Selection = "#F0DEBE", TextColor = "#33291D", Accent = "#4B351F", Separator = "#AB9172", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Discovery atelier Cloud lilac dawn", "Twilight violet & rose", Default with { Background = "#B9AFCE", Toolbar = "#CFC4E1", Selection = "#E5DCEF", TextColor = "#30263F", Accent = "#453556", Separator = "#9684AA", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Discovery atelier Mint stone dawn", "Twilight nature", Default with { Background = "#A2BCB0", Toolbar = "#BAD2C5", Selection = "#D4E6D9", TextColor = "#20352B", Accent = "#294637", Separator = "#829E8D", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Discovery atelier Inkberry dusk", "Twilight violet & rose", Default with { Background = "#684052", Toolbar = "#573547", Selection = "#482B3A", TextColor = "#FFF3FA", Accent = "#FFD6EB", Separator = "#9F758A", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Discovery atelier Glacier graphite dusk", "Twilight cool", Default with { Background = "#3C596D", Toolbar = "#324C5C", Selection = "#293E4A", TextColor = "#F1FAFF", Accent = "#C7ECF9", Separator = "#7798AA", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Discovery atelier Basil velvet dusk", "Twilight nature", Default with { Background = "#496341", Toolbar = "#3D5436", Selection = "#33452D", TextColor = "#F7FFF0", Accent = "#DDF3C4", Separator = "#839A75", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Citrus enamel daylight", "Citrus enamel", Default with { Background = "#FFFBE5", Toolbar = "#F9F0C3", Selection = "#F0DEA0", TextColor = "#302711", Accent = "#523A09", Separator = "#B5A06A", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Citrus enamel midnight", "Citrus enamel", Default with { Background = "#201B0A", Toolbar = "#151106", Selection = "#393019", TextColor = "#FFF9DF", Accent = "#F8D98A", Separator = "#958150", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Citrus enamel sunrise", "Citrus enamel", Default with { Background = "#D1B779", Toolbar = "#E4CB97", Selection = "#F2DDB3", TextColor = "#332711", Accent = "#4D330D", Separator = "#AC9060", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Citrus enamel afterglow", "Citrus enamel", Default with { Background = "#69572D", Toolbar = "#594923", Selection = "#493B1B", TextColor = "#FFFBEA", Accent = "#FDE2A4", Separator = "#A18D58", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Glacier glass daylight", "Glacier glass", Default with { Background = "#F3FDFF", Toolbar = "#DCF2F9", Selection = "#C7E5EE", TextColor = "#19323F", Accent = "#214B61", Separator = "#90B1BF", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Glacier glass midnight", "Glacier glass", Default with { Background = "#0A1C2A", Toolbar = "#06131E", Selection = "#213548", TextColor = "#EFFAFF", Accent = "#ACE0F9", Separator = "#5C7F9B", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Glacier glass sunrise", "Glacier glass", Default with { Background = "#A6BFCF", Toolbar = "#BDD4E3", Selection = "#D5E5EF", TextColor = "#213448", Accent = "#29445D", Separator = "#879EAF", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Glacier glass afterglow", "Glacier glass", Default with { Background = "#395A73", Toolbar = "#304C63", Selection = "#273E51", TextColor = "#F0FAFF", Accent = "#C7E7FF", Separator = "#7799B5", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Botanical ink daylight", "Botanical ink", Default with { Background = "#F7FFEF", Toolbar = "#E5F3D7", Selection = "#D2E9BF", TextColor = "#29351F", Accent = "#3C5425", Separator = "#A0B585", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Botanical ink midnight", "Botanical ink", Default with { Background = "#101F14", Toolbar = "#0A160D", Selection = "#263A29", TextColor = "#F1FFF0", Accent = "#BAF1BD", Separator = "#648A66", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Botanical ink sunrise", "Botanical ink", Default with { Background = "#A6BA98", Toolbar = "#C0D0B4", Selection = "#DBE6CE", TextColor = "#28351E", Accent = "#384B25", Separator = "#879775", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Botanical ink afterglow", "Botanical ink", Default with { Background = "#476443", Toolbar = "#3D5438", Selection = "#32462E", TextColor = "#F7FFF1", Accent = "#D9F4C6", Separator = "#829C75", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Lapis vellum soft daylight", "Lapis vellum", Default with { Background = "#F2F7FF", Toolbar = "#DFEAF7", Selection = "#C9D9EE", TextColor = "#23324B", Accent = "#31496E", Separator = "#92A7C4", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Lapis vellum deep night", "Lapis vellum", Default with { Background = "#0B131F", Toolbar = "#070D17", Selection = "#213048", TextColor = "#F3FAFF", Accent = "#C4DFFF", Separator = "#647EA5", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Lapis vellum early dawn", "Lapis vellum", Default with { Background = "#A6B4CA", Toolbar = "#BFCDE0", Selection = "#D7E2EF", TextColor = "#202F45", Accent = "#2C405D", Separator = "#8598B2", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Lapis vellum late dusk", "Lapis vellum", Default with { Background = "#354F69", Toolbar = "#2D435B", Selection = "#24364C", TextColor = "#F1F9FF", Accent = "#CEE5FF", Separator = "#7290AC", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Rosewood porcelain soft daylight", "Rosewood porcelain", Default with { Background = "#FFF3F5", Toolbar = "#F7E0E6", Selection = "#EDCBD6", TextColor = "#42242F", Accent = "#68354A", Separator = "#BD95A4", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Rosewood porcelain deep night", "Rosewood porcelain", Default with { Background = "#1C0C17", Toolbar = "#130811", Selection = "#352033", TextColor = "#FFF3FA", Accent = "#F6C6E5", Separator = "#926784", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Rosewood porcelain early dawn", "Rosewood porcelain", Default with { Background = "#BEA6B5", Toolbar = "#D9BEC9", Selection = "#EBD3DD", TextColor = "#382530", Accent = "#523141", Separator = "#A88498", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Rosewood porcelain late dusk", "Rosewood porcelain", Default with { Background = "#704858", Toolbar = "#53323F", Selection = "#442833", TextColor = "#FFF3F8", Accent = "#FFD7E8", Separator = "#9B7186", Typography = new WorkspaceTypography("Verdana", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Pearl citrine brilliant daylight", "Pearl citrine", Default with { Background = "#FFFFF6", Toolbar = "#F8F1DA", Selection = "#E9DCB3", TextColor = "#342B17", Accent = "#574319", Separator = "#B5A177", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") }),
            ("Pearl citrine soft night", "Pearl citrine", Default with { Background = "#241A0B", Toolbar = "#1A1208", Selection = "#3C2E1A", TextColor = "#FFF7E8", Accent = "#F7D7A0", Separator = "#998058", Typography = new WorkspaceTypography("Bahnschrift", "Garamond", "Cascadia Code", "Aptos", "Cascadia Code") }),
            ("Pearl citrine late dawn", "Pearl citrine", Default with { Background = "#D7C39B", Toolbar = "#E9D5B3", Selection = "#F2E2C5", TextColor = "#322719", Accent = "#4D381E", Separator = "#AA9170", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") }),
            ("Pearl citrine early dusk", "Pearl citrine", Default with { Background = "#68603A", Toolbar = "#575031", Selection = "#484229", TextColor = "#FFFCEF", Accent = "#F4E8BA", Separator = "#9C9470", Typography = new WorkspaceTypography("Tahoma", "Rockwell", "Courier New", "Georgia", "Courier New") }),
            ("Amber observatory soft daylight", "Amber observatory", Default with { Background = "#F3E6C5", Toolbar = "#F8EFD8", Selection = "#E7D6A7", TextColor = "#28200F", Accent = "#553A0F", Separator = "#9D8253", Typography = new WorkspaceTypography("Candara", "Cambria", "Consolas", "Constantia", "Consolas") }),
            ("Amber observatory brilliant daylight", "Amber observatory", Default with { Background = "#FFFDF2", Toolbar = "#FFF4D6", Selection = "#F0E0B7", TextColor = "#28200F", Accent = "#553A0F", Separator = "#9D8253", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Amber observatory deep night", "Amber observatory", Default with { Background = "#1A1008", Toolbar = "#120B05", Selection = "#332517", TextColor = "#FFF5D8", Accent = "#FFDB8B", Separator = "#8E7047", Typography = new WorkspaceTypography("Candara", "Cambria", "Consolas", "Constantia", "Consolas") }),
            ("Amber observatory soft night", "Amber observatory", Default with { Background = "#31200E", Toolbar = "#251709", Selection = "#49351B", TextColor = "#FFF5D8", Accent = "#FFDB8B", Separator = "#9C7E52", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Amber observatory early dawn", "Amber observatory", Default with { Background = "#B5A271", Toolbar = "#D5C298", Selection = "#E5D4AC", TextColor = "#201A0B", Accent = "#3B2D0B", Separator = "#847344", Typography = new WorkspaceTypography("Candara", "Cambria", "Consolas", "Constantia", "Consolas") }),
            ("Amber observatory late dawn", "Amber observatory", Default with { Background = "#DDCCA0", Toolbar = "#F1E1BB", Selection = "#F7E9CD", TextColor = "#28200F", Accent = "#553A0F", Separator = "#9D8253", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Amber observatory late dusk", "Amber observatory", Default with { Background = "#65471D", Toolbar = "#4F3514", Selection = "#422B10", TextColor = "#FFF5D8", Accent = "#FFE4A0", Separator = "#A68952", Typography = new WorkspaceTypography("Candara", "Cambria", "Consolas", "Constantia", "Consolas") }),
            ("Amber observatory early dusk", "Amber observatory", Default with { Background = "#7D632F", Toolbar = "#5C461D", Selection = "#4A3515", TextColor = "#FFF9E8", Accent = "#FFF0B9", Separator = "#B9A06B", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Iris archive soft daylight", "Iris archive", Default with { Background = "#E9E3F7", Toolbar = "#F4ECFF", Selection = "#DCD2F1", TextColor = "#252036", Accent = "#49366A", Separator = "#A596BD", Typography = new WorkspaceTypography("Candara", "Cambria", "Consolas", "Constantia", "Consolas") }),
            ("Iris archive brilliant daylight", "Iris archive", Default with { Background = "#FEFCFF", Toolbar = "#F3EDFF", Selection = "#E6DCF9", TextColor = "#252036", Accent = "#49366A", Separator = "#A596BD", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Iris archive deep night", "Iris archive", Default with { Background = "#120C1C", Toolbar = "#0C0813", Selection = "#292035", TextColor = "#F8F1FF", Accent = "#DEC9FF", Separator = "#78668D", Typography = new WorkspaceTypography("Candara", "Cambria", "Consolas", "Constantia", "Consolas") }),
            ("Iris archive soft night", "Iris archive", Default with { Background = "#2C203D", Toolbar = "#21182D", Selection = "#433353", TextColor = "#F8F1FF", Accent = "#DEC9FF", Separator = "#8D77AA", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Iris archive early dawn", "Iris archive", Default with { Background = "#ADA0C4", Toolbar = "#CEC3E3", Selection = "#E2D7F1", TextColor = "#221A34", Accent = "#35234E", Separator = "#85729D", Typography = new WorkspaceTypography("Candara", "Cambria", "Consolas", "Constantia", "Consolas") }),
            ("Iris archive late dawn", "Iris archive", Default with { Background = "#D6C9EA", Toolbar = "#E9DFF7", Selection = "#F4ECFF", TextColor = "#252036", Accent = "#49366A", Separator = "#A596BD", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Iris archive late dusk", "Iris archive", Default with { Background = "#514566", Toolbar = "#403550", Selection = "#32283E", TextColor = "#F8F1FF", Accent = "#E9D9FF", Separator = "#A092B7", Typography = new WorkspaceTypography("Candara", "Cambria", "Consolas", "Constantia", "Consolas") }),
            ("Iris archive early dusk", "Iris archive", Default with { Background = "#6D5C85", Toolbar = "#554568", Selection = "#453754", TextColor = "#FFFAFF", Accent = "#F4E7FF", Separator = "#B0A0CB", Typography = new WorkspaceTypography("Segoe UI", "Georgia", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Verdigris atlas soft daylight", "Verdigris atlas", Default with { Background = "#E5F1E9", Toolbar = "#F0F8F0", Selection = "#CFE4D9", TextColor = "#19382F", Accent = "#175242", Separator = "#89AFA1", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Verdigris atlas brilliant daylight", "Verdigris atlas", Default with { Background = "#FAFFFC", Toolbar = "#E5F4EC", Selection = "#D2E9DD", TextColor = "#19382F", Accent = "#175242", Separator = "#89AFA1", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Verdigris atlas deep night", "Verdigris atlas", Default with { Background = "#081B17", Toolbar = "#04120E", Selection = "#20362D", TextColor = "#F0FFF5", Accent = "#B0F0CD", Separator = "#658D78", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Verdigris atlas soft night", "Verdigris atlas", Default with { Background = "#14342A", Toolbar = "#10251E", Selection = "#29483B", TextColor = "#F0FFF5", Accent = "#B0F0CD", Separator = "#658D78", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Verdigris atlas early dawn", "Verdigris atlas", Default with { Background = "#91B8A5", Toolbar = "#BDD8C7", Selection = "#D4E9D9", TextColor = "#143327", Accent = "#123D2A", Separator = "#789887", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Verdigris atlas late dawn", "Verdigris atlas", Default with { Background = "#C5DFCA", Toolbar = "#DBEFE0", Selection = "#E9F5EB", TextColor = "#19382F", Accent = "#175242", Separator = "#89AFA1", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Verdigris atlas late dusk", "Verdigris atlas", Default with { Background = "#285748", Toolbar = "#20473A", Selection = "#18382E", TextColor = "#F0FFF5", Accent = "#C8FFE0", Separator = "#739F89", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Verdigris atlas early dusk", "Verdigris atlas", Default with { Background = "#3F6957", Toolbar = "#305243", Selection = "#254337", TextColor = "#F0FFF5", Accent = "#D6FFE6", Separator = "#83AA96", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Copper tide soft daylight", "Copper tide", Default with { Background = "#F4E5DF", Toolbar = "#F9EFEA", Selection = "#ECD4CA", TextColor = "#3D241F", Accent = "#733F31", Separator = "#BB9688", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Copper tide brilliant daylight", "Copper tide", Default with { Background = "#FFFCFA", Toolbar = "#F9EEE8", Selection = "#F0DAD1", TextColor = "#3D241F", Accent = "#733F31", Separator = "#BB9688", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Copper tide deep night", "Copper tide", Default with { Background = "#1C0F0D", Toolbar = "#130807", Selection = "#35211E", TextColor = "#FFF2EC", Accent = "#FFD5C2", Separator = "#98766D", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Copper tide soft night", "Copper tide", Default with { Background = "#39231D", Toolbar = "#271713", Selection = "#4C3028", TextColor = "#FFF2EC", Accent = "#FFD5C2", Separator = "#98766D", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Copper tide early dawn", "Copper tide", Default with { Background = "#C1A295", Toolbar = "#D9BEB2", Selection = "#ECD5CA", TextColor = "#38251E", Accent = "#492B20", Separator = "#AA8A7D", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Copper tide late dawn", "Copper tide", Default with { Background = "#E6C8B7", Toolbar = "#F3DDD0", Selection = "#FAEBDF", TextColor = "#38251E", Accent = "#59382A", Separator = "#AA8A7D", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Copper tide late dusk", "Copper tide", Default with { Background = "#70463B", Toolbar = "#58362D", Selection = "#432A24", TextColor = "#FFF2EC", Accent = "#FFE1CF", Separator = "#AC8477", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Copper tide early dusk", "Copper tide", Default with { Background = "#87594E", Toolbar = "#654139", Selection = "#51332C", TextColor = "#FFFAF6", Accent = "#FFE5D6", Separator = "#BB9285", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Cranberry silks soft daylight", "Cranberry silks", Default with { Background = "#F2EAED", Toolbar = "#F8F3F5", Selection = "#EDDBE1", TextColor = "#3F3135", Accent = "#912448", Separator = "#C898A8", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Cranberry silks brilliant daylight", "Cranberry silks", Default with { Background = "#FDFBFC", Toolbar = "#F8F3F5", Selection = "#F3E7EB", TextColor = "#3F3135", Accent = "#832141", Separator = "#BF8799", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Cranberry silks deep night", "Cranberry silks", Default with { Background = "#200A11", Toolbar = "#14060B", Selection = "#59182E", TextColor = "#FCF2F5", Accent = "#ECD3DB", Separator = "#B16C83", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Cranberry silks soft night", "Cranberry silks", Default with { Background = "#571B2F", Toolbar = "#3D1220", Selection = "#882546", TextColor = "#FCF2F5", Accent = "#EFDAE1", Separator = "#B97C90", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Cranberry silks early dawn", "Cranberry silks", Default with { Background = "#BE93A1", Toolbar = "#CBA3B0", Selection = "#D9B6C1", TextColor = "#221B1D", Accent = "#54152A", Separator = "#B16D83", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Cranberry silks late dawn", "Cranberry silks", Default with { Background = "#DDC7CE", Toolbar = "#E6D2D9", Selection = "#EDDCE2", TextColor = "#34292D", Accent = "#872143", Separator = "#C48FA0", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Cranberry silks late dusk", "Cranberry silks", Default with { Background = "#822E4B", Toolbar = "#78233F", Selection = "#611A32", TextColor = "#FCF4F7", Accent = "#EED9E0", Separator = "#B87A8E", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Cranberry silks early dusk", "Cranberry silks", Default with { Background = "#975169", Toolbar = "#903956", Selection = "#832443", TextColor = "#FDF7F9", Accent = "#F6EBEF", Separator = "#C48FA1", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Clementine workshop soft daylight", "Clementine workshop", Default with { Background = "#F2EAE5", Toolbar = "#F9F4F1", Selection = "#EFDCD1", TextColor = "#3D3329", Accent = "#823911", Separator = "#C99A78", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Cambria", "Consolas") }),
            ("Clementine workshop brilliant daylight", "Clementine workshop", Default with { Background = "#FDFBFA", Toolbar = "#F9F4F1", Selection = "#F4E7E0", TextColor = "#3D3329", Accent = "#75330F", Separator = "#C08961", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Cambria", "Consolas") }),
            ("Clementine workshop deep night", "Clementine workshop", Default with { Background = "#1A0E07", Toolbar = "#100804", Selection = "#4E260E", TextColor = "#FDF3EA", Accent = "#F2D3C3", Separator = "#A8724C", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Cambria", "Consolas") }),
            ("Clementine workshop soft night", "Clementine workshop", Default with { Background = "#482813", Toolbar = "#331B0C", Selection = "#773A16", TextColor = "#FDF3EA", Accent = "#F4DACD", Separator = "#B97E54", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Cambria", "Consolas") }),
            ("Clementine workshop early dawn", "Clementine workshop", Default with { Background = "#BF967B", Toolbar = "#CEA58C", Selection = "#DEB7A0", TextColor = "#211C16", Accent = "#49200A", Separator = "#A8734D", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Cambria", "Consolas") }),
            ("Clementine workshop late dawn", "Clementine workshop", Default with { Background = "#DEC8BB", Toolbar = "#E7D3C7", Selection = "#F0DDD3", TextColor = "#332A22", Accent = "#783410", Separator = "#C5916C", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Cambria", "Consolas") }),
            ("Clementine workshop late dusk", "Clementine workshop", Default with { Background = "#7D4521", Toolbar = "#663518", Selection = "#542910", TextColor = "#FDF5EC", Accent = "#F4DCCF", Separator = "#C99876", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Cambria", "Consolas") }),
            ("Clementine workshop early dusk", "Clementine workshop", Default with { Background = "#98562C", Toolbar = "#86461F", Selection = "#733815", TextColor = "#FEF7F1", Accent = "#F9EBE4", Separator = "#C5916D", Typography = new WorkspaceTypography("Trebuchet MS", "Rockwell", "Consolas", "Cambria", "Consolas") }),
            ("Saffron sundial soft daylight", "Saffron sundial", Default with { Background = "#EFEBE1", Toolbar = "#F7F5EE", Selection = "#E9DFC4", TextColor = "#393423", Accent = "#614A0C", Separator = "#B8A058", Typography = new WorkspaceTypography("Candara", "Palatino Linotype", "Cascadia Code", "Georgia", "Cascadia Code") }),
            ("Saffron sundial brilliant daylight", "Saffron sundial", Default with { Background = "#FDFDFC", Toolbar = "#F7F5EE", Selection = "#F0E9D8", TextColor = "#393423", Accent = "#634C0C", Separator = "#BEA967", Typography = new WorkspaceTypography("Candara", "Palatino Linotype", "Cascadia Code", "Georgia", "Cascadia Code") }),
            ("Saffron sundial deep night", "Saffron sundial", Default with { Background = "#141106", Toolbar = "#0C0A03", Selection = "#3C2F0B", TextColor = "#FCF5DC", Accent = "#E9D8A8", Separator = "#8E7A3E", Typography = new WorkspaceTypography("Candara", "Palatino Linotype", "Cascadia Code", "Georgia", "Cascadia Code") }),
            ("Saffron sundial soft night", "Saffron sundial", Default with { Background = "#392E0F", Toolbar = "#282009", Selection = "#5C4811", TextColor = "#FCF5DC", Accent = "#EDDEB6", Separator = "#9E8844", Typography = new WorkspaceTypography("Candara", "Palatino Linotype", "Cascadia Code", "Georgia", "Cascadia Code") }),
            ("Saffron sundial early dawn", "Saffron sundial", Default with { Background = "#AE9D6A", Toolbar = "#BFAC77", Selection = "#D1BE87", TextColor = "#1F1D13", Accent = "#352907", Separator = "#8F7B3E", Typography = new WorkspaceTypography("Candara", "Palatino Linotype", "Cascadia Code", "Georgia", "Cascadia Code") }),
            ("Saffron sundial late dawn", "Saffron sundial", Default with { Background = "#D5CCB1", Toolbar = "#E0D7BD", Selection = "#EAE0C7", TextColor = "#302C1D", Accent = "#5A450B", Separator = "#B1984D", Typography = new WorkspaceTypography("Candara", "Palatino Linotype", "Cascadia Code", "Georgia", "Cascadia Code") }),
            ("Saffron sundial late dusk", "Saffron sundial", Default with { Background = "#64511B", Toolbar = "#514013", Selection = "#41330C", TextColor = "#FCF6E0", Accent = "#EEE0B9", Separator = "#B79F56", Typography = new WorkspaceTypography("Candara", "Palatino Linotype", "Cascadia Code", "Georgia", "Cascadia Code") }),
            ("Saffron sundial early dusk", "Saffron sundial", Default with { Background = "#7B6421", Toolbar = "#6A5418", Selection = "#594610", TextColor = "#FDF8E8", Accent = "#F5EDD8", Separator = "#B1984D", Typography = new WorkspaceTypography("Candara", "Palatino Linotype", "Cascadia Code", "Georgia", "Cascadia Code") }),
            ("Olive cartography soft daylight", "Olive cartography", Default with { Background = "#EAEDE5", Toolbar = "#F4F5F1", Selection = "#DDE2D0", TextColor = "#333629", Accent = "#455219", Separator = "#96A773", Typography = new WorkspaceTypography("Aptos", "Constantia", "Lucida Console", "Palatino Linotype", "Lucida Console") }),
            ("Olive cartography brilliant daylight", "Olive cartography", Default with { Background = "#FDFDFC", Toolbar = "#F4F5F1", Selection = "#E8EBDF", TextColor = "#333629", Accent = "#475419", Separator = "#9FAF7F", Typography = new WorkspaceTypography("Aptos", "Constantia", "Lucida Console", "Palatino Linotype", "Lucida Console") }),
            ("Olive cartography deep night", "Olive cartography", Default with { Background = "#0E1207", Toolbar = "#090B04", Selection = "#2A3411", TextColor = "#F3F6E7", Accent = "#D6DCBF", Separator = "#6F804B", Typography = new WorkspaceTypography("Aptos", "Constantia", "Lucida Console", "Palatino Linotype", "Lucida Console") }),
            ("Olive cartography soft night", "Olive cartography", Default with { Background = "#263313", Toolbar = "#1C230C", Selection = "#41501A", TextColor = "#F3F6E7", Accent = "#DCE1C9", Separator = "#7B8F53", Typography = new WorkspaceTypography("Aptos", "Constantia", "Lucida Console", "Palatino Linotype", "Lucida Console") }),
            ("Olive cartography early dawn", "Olive cartography", Default with { Background = "#94A37C", Toolbar = "#A6B28C", Selection = "#B9C39F", TextColor = "#1C1D16", Accent = "#252C0D", Separator = "#6F814B", Typography = new WorkspaceTypography("Aptos", "Constantia", "Lucida Console", "Palatino Linotype", "Lucida Console") }),
            ("Olive cartography late dawn", "Olive cartography", Default with { Background = "#C7CFBA", Toolbar = "#D3DAC7", Selection = "#DEE3D2", TextColor = "#2B2D22", Accent = "#404C17", Separator = "#8DA067", Typography = new WorkspaceTypography("Aptos", "Constantia", "Lucida Console", "Palatino Linotype", "Lucida Console") }),
            ("Olive cartography late dusk", "Olive cartography", Default with { Background = "#445921", Toolbar = "#384819", Selection = "#2E3913", TextColor = "#F4F7EA", Accent = "#DEE3CC", Separator = "#95A671", Typography = new WorkspaceTypography("Aptos", "Constantia", "Lucida Console", "Palatino Linotype", "Lucida Console") }),
            ("Olive cartography early dusk", "Olive cartography", Default with { Background = "#566E2F", Toolbar = "#495E21", Selection = "#3F4D1A", TextColor = "#F7F9EF", Accent = "#ECEFE2", Separator = "#8DA068", Typography = new WorkspaceTypography("Aptos", "Constantia", "Lucida Console", "Palatino Linotype", "Lucida Console") }),
            ("Jade conservatory soft daylight", "Jade conservatory", Default with { Background = "#E4EDEA", Toolbar = "#F0F6F4", Selection = "#CEE4DD", TextColor = "#283831", Accent = "#04573C", Separator = "#6AAC93", Typography = new WorkspaceTypography("Tahoma", "Georgia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Jade conservatory brilliant daylight", "Jade conservatory", Default with { Background = "#FCFDFD", Toolbar = "#F0F6F4", Selection = "#DEEDE8", TextColor = "#283831", Accent = "#05593E", Separator = "#77B39D", Typography = new WorkspaceTypography("Tahoma", "Georgia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Jade conservatory deep night", "Jade conservatory", Default with { Background = "#04130E", Toolbar = "#020C09", Selection = "#063827", TextColor = "#E6F9F1", Accent = "#BDE0D5", Separator = "#3F846A", Typography = new WorkspaceTypography("Tahoma", "Georgia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Jade conservatory soft night", "Jade conservatory", Default with { Background = "#0A3526", Toolbar = "#06261B", Selection = "#09563C", TextColor = "#E6F9F1", Accent = "#C8E5DB", Separator = "#469476", Typography = new WorkspaceTypography("Tahoma", "Georgia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Jade conservatory early dawn", "Jade conservatory", Default with { Background = "#76A796", Toolbar = "#88B7A7", Selection = "#9BC8B9", TextColor = "#161F1B", Accent = "#022E20", Separator = "#3F856A", Typography = new WorkspaceTypography("Tahoma", "Georgia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Jade conservatory late dawn", "Jade conservatory", Default with { Background = "#B8D1C8", Toolbar = "#C5DCD4", Selection = "#D0E5DE", TextColor = "#212F29", Accent = "#045138", Separator = "#5DA48A", Typography = new WorkspaceTypography("Tahoma", "Georgia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Jade conservatory late dusk", "Jade conservatory", Default with { Background = "#115D42", Toolbar = "#0B4C35", Selection = "#063D2A", TextColor = "#E9FAF3", Accent = "#CAE6DD", Separator = "#68AB91", Typography = new WorkspaceTypography("Tahoma", "Georgia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Jade conservatory early dusk", "Jade conservatory", Default with { Background = "#2C785C", Toolbar = "#0F6346", Selection = "#09533A", TextColor = "#EFFBF6", Accent = "#E5F3EE", Separator = "#82B9A4", Typography = new WorkspaceTypography("Tahoma", "Georgia", "Cascadia Mono", "Constantia", "Cascadia Mono") }),
            ("Lagoon instrument soft daylight", "Lagoon instrument", Default with { Background = "#E4EDEE", Toolbar = "#F0F6F6", Selection = "#CBE4E6", TextColor = "#283738", Accent = "#045459", Separator = "#66A8AE", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Aptos", "Consolas") }),
            ("Lagoon instrument brilliant daylight", "Lagoon instrument", Default with { Background = "#FCFDFD", Toolbar = "#F0F6F6", Selection = "#DCEDEE", TextColor = "#283738", Accent = "#04565B", Separator = "#73B0B5", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Aptos", "Consolas") }),
            ("Lagoon instrument deep night", "Lagoon instrument", Default with { Background = "#061617", Toolbar = "#030C0D", Selection = "#073639", TextColor = "#E6F8F9", Accent = "#BAE3E5", Separator = "#549EA5", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Aptos", "Consolas") }),
            ("Lagoon instrument soft night", "Lagoon instrument", Default with { Background = "#0F3337", Toolbar = "#082527", Selection = "#0B5358", TextColor = "#E6F8F9", Accent = "#C1E5E7", Separator = "#488E95", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Aptos", "Consolas") }),
            ("Lagoon instrument early dawn", "Lagoon instrument", Default with { Background = "#76A5AA", Toolbar = "#85B6BB", Selection = "#95C8CB", TextColor = "#161E1F", Accent = "#022C2E", Separator = "#407F85", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Aptos", "Consolas") }),
            ("Lagoon instrument late dawn", "Lagoon instrument", Default with { Background = "#B8D0D3", Toolbar = "#C4DCDE", Selection = "#CEE5E7", TextColor = "#212E2F", Accent = "#044E52", Separator = "#58A0A7", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Aptos", "Consolas") }),
            ("Lagoon instrument late dusk", "Lagoon instrument", Default with { Background = "#1A5A61", Toolbar = "#10494F", Selection = "#083B3E", TextColor = "#E9F9FA", Accent = "#C3E6E8", Separator = "#64A7AD", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Aptos", "Consolas") }),
            ("Lagoon instrument early dusk", "Lagoon instrument", Default with { Background = "#2C747D", Toolbar = "#156067", Selection = "#0B5055", TextColor = "#EFFBFB", Accent = "#E2F3F4", Separator = "#7EB6BB", Typography = new WorkspaceTypography("Segoe UI", "Bahnschrift", "Consolas", "Aptos", "Consolas") }),
            ("Cerulean vellum soft daylight", "Cerulean vellum", Default with { Background = "#E5ECF2", Toolbar = "#F1F5F9", Selection = "#D2E2ED", TextColor = "#2D363C", Accent = "#1A4F73", Separator = "#74A1C2", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Cerulean vellum brilliant daylight", "Cerulean vellum", Default with { Background = "#FCFDFD", Toolbar = "#F1F5F9", Selection = "#E1EBF3", TextColor = "#2D363C", Accent = "#1B5076", Separator = "#80A9C8", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Cerulean vellum deep night", "Cerulean vellum", Default with { Background = "#08141E", Toolbar = "#040B10", Selection = "#12334B", TextColor = "#EDF6FC", Accent = "#C6DEEF", Separator = "#6496BC", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Cerulean vellum soft night", "Cerulean vellum", Default with { Background = "#122F47", Toolbar = "#0D2333", Selection = "#1C4E74", TextColor = "#EDF6FC", Accent = "#CCE1F1", Separator = "#5587AC", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Cerulean vellum early dawn", "Cerulean vellum", Default with { Background = "#7EA1BD", Toolbar = "#8FB2CC", Selection = "#A3C3DB", TextColor = "#181D21", Accent = "#0D273A", Separator = "#4C7899", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Cerulean vellum late dawn", "Cerulean vellum", Default with { Background = "#BBCEDD", Toolbar = "#C9D9E6", Selection = "#D4E3EE", TextColor = "#252D32", Accent = "#18486A", Separator = "#6899BD", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Cerulean vellum late dusk", "Cerulean vellum", Default with { Background = "#20547E", Toolbar = "#1A4567", Selection = "#143752", TextColor = "#EFF7FD", Accent = "#CEE3F1", Separator = "#72A0C2", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Cerulean vellum early dusk", "Cerulean vellum", Default with { Background = "#386F9A", Toolbar = "#225B87", Selection = "#1B4C70", TextColor = "#F3F9FD", Accent = "#E7F1F8", Separator = "#89AFCC", Typography = new WorkspaceTypography("Calibri", "Cambria", "Cascadia Code", "Cambria", "Cascadia Code") }),
            ("Ultramarine compass soft daylight", "Ultramarine compass", Default with { Background = "#EAEAF2", Toolbar = "#F4F4F9", Selection = "#DDDEEF", TextColor = "#323440", Accent = "#363FA0", Separator = "#9496C7", Typography = new WorkspaceTypography("Verdana", "Franklin Gothic Medium", "Consolas", "Georgia", "Consolas") }),
            ("Ultramarine compass brilliant daylight", "Ultramarine compass", Default with { Background = "#FCFCFD", Toolbar = "#F4F4F9", Selection = "#E8E9F4", TextColor = "#323440", Accent = "#3741A4", Separator = "#9E9FCC", Typography = new WorkspaceTypography("Verdana", "Franklin Gothic Medium", "Consolas", "Georgia", "Consolas") }),
            ("Ultramarine compass deep night", "Ultramarine compass", Default with { Background = "#10102A", Toolbar = "#080916", Selection = "#252969", TextColor = "#F3F4FD", Accent = "#D7D9F0", Separator = "#898AC1", Typography = new WorkspaceTypography("Verdana", "Franklin Gothic Medium", "Consolas", "Georgia", "Consolas") }),
            ("Ultramarine compass soft night", "Ultramarine compass", Default with { Background = "#2C2A71", Toolbar = "#1B1B48", Selection = "#3A3F9F", TextColor = "#F3F4FD", Accent = "#DEDFF2", Separator = "#9596C7", Typography = new WorkspaceTypography("Verdana", "Franklin Gothic Medium", "Consolas", "Georgia", "Consolas") }),
            ("Ultramarine compass early dawn", "Ultramarine compass", Default with { Background = "#9A99C2", Toolbar = "#AAAAD0", Selection = "#BBBDDE", TextColor = "#1B1C23", Accent = "#1A1F4D", Separator = "#686AB0", Typography = new WorkspaceTypography("Verdana", "Franklin Gothic Medium", "Consolas", "Georgia", "Consolas") }),
            ("Ultramarine compass late dawn", "Ultramarine compass", Default with { Background = "#CAC9DF", Toolbar = "#D5D6E8", Selection = "#DFE0EF", TextColor = "#2A2B35", Accent = "#313A92", Separator = "#8C8DC2", Typography = new WorkspaceTypography("Verdana", "Franklin Gothic Medium", "Consolas", "Georgia", "Consolas") }),
            ("Ultramarine compass late dusk", "Ultramarine compass", Default with { Background = "#494891", Toolbar = "#36378F", Selection = "#292C72", TextColor = "#F4F5FD", Accent = "#DCDEF2", Separator = "#9395C6", Typography = new WorkspaceTypography("Verdana", "Franklin Gothic Medium", "Consolas", "Georgia", "Consolas") }),
            ("Ultramarine compass early dusk", "Ultramarine compass", Default with { Background = "#6564A2", Toolbar = "#4D4E9C", Selection = "#373C9C", TextColor = "#F7F8FD", Accent = "#EEEFF8", Separator = "#A5A6CF", Typography = new WorkspaceTypography("Verdana", "Franklin Gothic Medium", "Consolas", "Georgia", "Consolas") }),
            ("Orchid planetarium soft daylight", "Orchid planetarium", Default with { Background = "#EEE9F0", Toolbar = "#F7F4F8", Selection = "#E7DCED", TextColor = "#3B313F", Accent = "#692E88", Separator = "#AD8CBD", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Garamond", "Lucida Console") }),
            ("Orchid planetarium brilliant daylight", "Orchid planetarium", Default with { Background = "#FDFCFD", Toolbar = "#F7F4F8", Selection = "#EFE7F3", TextColor = "#3B313F", Accent = "#6C2F8C", Separator = "#B496C3", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Garamond", "Lucida Console") }),
            ("Orchid planetarium deep night", "Orchid planetarium", Default with { Background = "#1A0E1F", Toolbar = "#0E0712", Selection = "#442157", TextColor = "#FAF2FD", Accent = "#E6D4EF", Separator = "#A480B6", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Garamond", "Lucida Console") }),
            ("Orchid planetarium soft night", "Orchid planetarium", Default with { Background = "#462655", Toolbar = "#2E1739", Selection = "#693285", TextColor = "#FAF2FD", Accent = "#EADBF2", Separator = "#AE8DBD", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Garamond", "Lucida Console") }),
            ("Orchid planetarium early dawn", "Orchid planetarium", Default with { Background = "#AB94B7", Toolbar = "#BDA5C9", Selection = "#CEB7DA", TextColor = "#201B22", Accent = "#321640", Separator = "#875F9A", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Garamond", "Lucida Console") }),
            ("Orchid planetarium late dawn", "Orchid planetarium", Default with { Background = "#D3C7D9", Toolbar = "#DFD3E4", Selection = "#E8DDEE", TextColor = "#312935", Accent = "#602A7D", Separator = "#A683B7", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Garamond", "Lucida Console") }),
            ("Orchid planetarium late dusk", "Orchid planetarium", Default with { Background = "#683F7D", Toolbar = "#5C2F72", Selection = "#4A245E", TextColor = "#FAF4FD", Accent = "#E9DAF1", Separator = "#AC8BBC", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Garamond", "Lucida Console") }),
            ("Orchid planetarium early dusk", "Orchid planetarium", Default with { Background = "#805C91", Toolbar = "#74428C", Selection = "#653180", TextColor = "#FBF7FD", Accent = "#F4ECF8", Separator = "#BA9EC7", Typography = new WorkspaceTypography("Corbel", "Garamond", "Lucida Console", "Garamond", "Lucida Console") }),
            ("Fuchsia observatory soft daylight", "Fuchsia observatory", Default with { Background = "#F1E8EE", Toolbar = "#F9F3F7", Selection = "#EFD9E8", TextColor = "#40303B", Accent = "#831D65", Separator = "#C183AE", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Fuchsia observatory brilliant daylight", "Fuchsia observatory", Default with { Background = "#FDFCFD", Toolbar = "#F9F3F7", Selection = "#F4E6F0", TextColor = "#40303B", Accent = "#861E67", Separator = "#C78EB5", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Fuchsia observatory deep night", "Fuchsia observatory", Default with { Background = "#200B19", Toolbar = "#13060F", Selection = "#561843", TextColor = "#FDF2FA", Accent = "#F2D1E8", Separator = "#BA75A5", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Fuchsia observatory soft night", "Fuchsia observatory", Default with { Background = "#551F43", Toolbar = "#39122D", Selection = "#832466", TextColor = "#FDF2FA", Accent = "#F4D8EC", Separator = "#C284AE", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Fuchsia observatory early dawn", "Fuchsia observatory", Default with { Background = "#BD8EAE", Toolbar = "#CEA0BF", Selection = "#DEB2D1", TextColor = "#231A20", Accent = "#3C0D2E", Separator = "#995584", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Fuchsia observatory late dawn", "Fuchsia observatory", Default with { Background = "#DCC4D5", Toolbar = "#E7D1E0", Selection = "#F0DBE9", TextColor = "#352831", Accent = "#781A5C", Separator = "#BC78A7", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Fuchsia observatory late dusk", "Fuchsia observatory", Default with { Background = "#832F68", Toolbar = "#712459", Selection = "#5D1948", TextColor = "#FDF3FA", Accent = "#F4D7EB", Separator = "#C181AD", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Fuchsia observatory early dusk", "Fuchsia observatory", Default with { Background = "#985181", Toolbar = "#932F73", Selection = "#7E2362", TextColor = "#FEF6FB", Accent = "#F9EBF5", Separator = "#CB96BB", Typography = new WorkspaceTypography("Aptos", "Book Antiqua", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Rose quartz library soft daylight", "Rose quartz library", Default with { Background = "#EFE9EA", Toolbar = "#F8F4F5", Selection = "#EBDCDF", TextColor = "#3B3334", Accent = "#643D44", Separator = "#B58993", Typography = new WorkspaceTypography("Georgia", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Rose quartz library brilliant daylight", "Rose quartz library", Default with { Background = "#FDFCFC", Toolbar = "#F8F4F5", Selection = "#F2E7E9", TextColor = "#3B3334", Accent = "#673F45", Separator = "#BB939C", Typography = new WorkspaceTypography("Georgia", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Rose quartz library deep night", "Rose quartz library", Default with { Background = "#181012", Toolbar = "#0E090A", Selection = "#432A2E", TextColor = "#FCF2F5", Accent = "#EDD4D8", Separator = "#A87E88", Typography = new WorkspaceTypography("Georgia", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Rose quartz library soft night", "Rose quartz library", Default with { Background = "#432C31", Toolbar = "#2C1C20", Selection = "#674047", TextColor = "#FCF2F5", Accent = "#F0DBDF", Separator = "#B58A94", Typography = new WorkspaceTypography("Georgia", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Rose quartz library early dawn", "Rose quartz library", Default with { Background = "#B6989E", Toolbar = "#C5A6AC", Selection = "#D6B7BD", TextColor = "#201C1D", Accent = "#462A2F", Separator = "#A87F88", Typography = new WorkspaceTypography("Georgia", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Rose quartz library late dawn", "Rose quartz library", Default with { Background = "#D7C7CA", Toolbar = "#E3D4D7", Selection = "#ECDDE0", TextColor = "#312A2C", Accent = "#5C383E", Separator = "#AB818B", Typography = new WorkspaceTypography("Georgia", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Rose quartz library late dusk", "Rose quartz library", Default with { Background = "#69454D", Toolbar = "#5A3940", Selection = "#482D32", TextColor = "#FCF4F6", Accent = "#EFDADD", Separator = "#B48892", Typography = new WorkspaceTypography("Georgia", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Rose quartz library early dusk", "Rose quartz library", Default with { Background = "#8B5C66", Toolbar = "#754B54", Selection = "#633E45", TextColor = "#FDF7F8", Accent = "#F7ECEE", Separator = "#C09BA4", Typography = new WorkspaceTypography("Georgia", "Palatino Linotype", "Consolas", "Georgia", "Consolas") }),
            ("Mahogany drafting soft daylight", "Mahogany drafting", Default with { Background = "#EFE9E8", Toolbar = "#F7F4F3", Selection = "#E8DDDA", TextColor = "#3D322E", Accent = "#76341D", Separator = "#B08B7F", Typography = new WorkspaceTypography("Gill Sans MT", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Mahogany drafting brilliant daylight", "Mahogany drafting", Default with { Background = "#FDFCFC", Toolbar = "#F7F4F3", Selection = "#F0E8E6", TextColor = "#3D322E", Accent = "#79351E", Separator = "#B6958A", Typography = new WorkspaceTypography("Gill Sans MT", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Mahogany drafting deep night", "Mahogany drafting", Default with { Background = "#1C0F0B", Toolbar = "#100806", Selection = "#4E2518", TextColor = "#FBF3F0", Accent = "#E7D7D1", Separator = "#A77E70", Typography = new WorkspaceTypography("Gill Sans MT", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Mahogany drafting soft night", "Mahogany drafting", Default with { Background = "#4D281E", Toolbar = "#341A12", Selection = "#783925", TextColor = "#FBF3F0", Accent = "#EBDDD8", Separator = "#B08C7F", Typography = new WorkspaceTypography("Gill Sans MT", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Mahogany drafting early dawn", "Mahogany drafting", Default with { Background = "#B39A93", Toolbar = "#C1A8A1", Selection = "#D1BAB3", TextColor = "#211B19", Accent = "#512414", Separator = "#A77F71", Typography = new WorkspaceTypography("Gill Sans MT", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Mahogany drafting late dawn", "Mahogany drafting", Default with { Background = "#D5C8C4", Toolbar = "#E1D5D1", Selection = "#E9DFDB", TextColor = "#332A26", Accent = "#6B2F1A", Separator = "#A98174", Typography = new WorkspaceTypography("Gill Sans MT", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Mahogany drafting late dusk", "Mahogany drafting", Default with { Background = "#714236", Toolbar = "#683425", Selection = "#55281A", TextColor = "#FBF5F1", Accent = "#EADCD7", Separator = "#AF897D", Typography = new WorkspaceTypography("Gill Sans MT", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Mahogany drafting early dusk", "Mahogany drafting", Default with { Background = "#865F55", Toolbar = "#7C4A3B", Selection = "#743623", TextColor = "#FCF7F5", Accent = "#F4EDEB", Separator = "#BC9C92", Typography = new WorkspaceTypography("Gill Sans MT", "Rockwell", "Courier New", "Cambria", "Courier New") }),
            ("Brass astrolabe soft daylight", "Brass astrolabe", Default with { Background = "#EDEAE6", Toolbar = "#F6F4F2", Selection = "#E6DED4", TextColor = "#39342C", Accent = "#594321", Separator = "#A38E6E", Typography = new WorkspaceTypography("Bahnschrift", "Copperplate Gothic Light", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Brass astrolabe brilliant daylight", "Brass astrolabe", Default with { Background = "#FCFCFB", Toolbar = "#F6F4F2", Selection = "#EEE9E2", TextColor = "#39342C", Accent = "#5C4522", Separator = "#AB987B", Typography = new WorkspaceTypography("Bahnschrift", "Copperplate Gothic Light", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Brass astrolabe deep night", "Brass astrolabe", Default with { Background = "#15110B", Toolbar = "#0C0A06", Selection = "#3C2E1A", TextColor = "#F9F4EC", Accent = "#E4D8C6", Separator = "#978263", Typography = new WorkspaceTypography("Bahnschrift", "Copperplate Gothic Light", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Brass astrolabe soft night", "Brass astrolabe", Default with { Background = "#3B3020", Toolbar = "#282013", Selection = "#5C4728", TextColor = "#F9F4EC", Accent = "#E9DECF", Separator = "#A38F6F", Typography = new WorkspaceTypography("Bahnschrift", "Copperplate Gothic Light", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Brass astrolabe early dawn", "Brass astrolabe", Default with { Background = "#AA9D8A", Toolbar = "#B9AC97", Selection = "#CBBDA8", TextColor = "#1F1C18", Accent = "#3C2D16", Separator = "#978363", Typography = new WorkspaceTypography("Bahnschrift", "Copperplate Gothic Light", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Brass astrolabe late dawn", "Brass astrolabe", Default with { Background = "#D0C9BF", Toolbar = "#DDD6CC", Selection = "#E7E0D6", TextColor = "#2F2B25", Accent = "#513D1E", Separator = "#9A8565", Typography = new WorkspaceTypography("Bahnschrift", "Copperplate Gothic Light", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Brass astrolabe late dusk", "Brass astrolabe", Default with { Background = "#5C4B32", Toolbar = "#504027", Selection = "#41321C", TextColor = "#FAF5EE", Accent = "#E8DDCE", Separator = "#A28D6D", Typography = new WorkspaceTypography("Bahnschrift", "Copperplate Gothic Light", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Brass astrolabe early dusk", "Brass astrolabe", Default with { Background = "#796548", Toolbar = "#695433", Selection = "#594527", TextColor = "#FBF8F3", Accent = "#F3EEE6", Separator = "#B19F84", Typography = new WorkspaceTypography("Bahnschrift", "Copperplate Gothic Light", "Cascadia Mono", "Georgia", "Cascadia Mono") }),
            ("Pewter laboratory soft daylight", "Pewter laboratory", Default with { Background = "#E8EAEC", Toolbar = "#F4F5F6", Selection = "#DCE0E3", TextColor = "#323537", Accent = "#3F474D", Separator = "#85919C", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Lucida Console", "Segoe UI", "Lucida Console") }),
            ("Pewter laboratory brilliant daylight", "Pewter laboratory", Default with { Background = "#FBFCFC", Toolbar = "#F4F5F6", Selection = "#E8EAEC", TextColor = "#323537", Accent = "#414950", Separator = "#8F9AA5", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Lucida Console", "Segoe UI", "Lucida Console") }),
            ("Pewter laboratory deep night", "Pewter laboratory", Default with { Background = "#0F1214", Toolbar = "#090A0B", Selection = "#2B3136", TextColor = "#F2F5F8", Accent = "#D5DADF", Separator = "#79858F", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Lucida Console", "Segoe UI", "Lucida Console") }),
            ("Pewter laboratory soft night", "Pewter laboratory", Default with { Background = "#2B3238", Toolbar = "#1D2125", Selection = "#434C54", TextColor = "#F2F5F8", Accent = "#DBE0E4", Separator = "#85929D", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Lucida Console", "Segoe UI", "Lucida Console") }),
            ("Pewter laboratory early dawn", "Pewter laboratory", Default with { Background = "#98A0A7", Toolbar = "#A7AEB6", Selection = "#B9C0C6", TextColor = "#1B1D1E", Accent = "#2A2F33", Separator = "#7A8590", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Lucida Console", "Segoe UI", "Lucida Console") }),
            ("Pewter laboratory late dawn", "Pewter laboratory", Default with { Background = "#C9CDD1", Toolbar = "#D4D8DB", Selection = "#DEE1E4", TextColor = "#2A2C2E", Accent = "#424B52", Separator = "#96A1AB", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Lucida Console", "Segoe UI", "Lucida Console") }),
            ("Pewter laboratory late dusk", "Pewter laboratory", Default with { Background = "#444E59", Toolbar = "#3B434C", Selection = "#2F353B", TextColor = "#F3F6F9", Accent = "#DADFE3", Separator = "#83909B", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Lucida Console", "Segoe UI", "Lucida Console") }),
            ("Pewter laboratory early dusk", "Pewter laboratory", Default with { Background = "#5D6975", Toolbar = "#4D5863", Selection = "#404951", TextColor = "#F6F8FA", Accent = "#ECEFF1", Separator = "#97A1AB", Typography = new WorkspaceTypography("Tahoma", "Bahnschrift", "Lucida Console", "Segoe UI", "Lucida Console") }),
            ("Moonstone ceramics soft daylight", "Moonstone ceramics", Default with { Background = "#E9ECEE", Toolbar = "#F3F5F6", Selection = "#DBE0E3", TextColor = "#333536", Accent = "#495054", Separator = "#98A8B0", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Moonstone ceramics brilliant daylight", "Moonstone ceramics", Default with { Background = "#FBFCFC", Toolbar = "#F3F5F6", Selection = "#E7EAEC", TextColor = "#333536", Accent = "#42484C", Separator = "#8A9AA1", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Moonstone ceramics deep night", "Moonstone ceramics", Default with { Background = "#0F1213", Toolbar = "#090A0B", Selection = "#2C3134", TextColor = "#F0F6F8", Accent = "#D4DADE", Separator = "#76838A", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Moonstone ceramics soft night", "Moonstone ceramics", Default with { Background = "#293236", Toolbar = "#1D2224", Selection = "#434C51", TextColor = "#F0F6F8", Accent = "#DBE0E3", Separator = "#829198", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Moonstone ceramics early dawn", "Moonstone ceramics", Default with { Background = "#92A1A7", Toolbar = "#A3AFB6", Selection = "#B7C1C6", TextColor = "#1B1D1D", Accent = "#2A2E30", Separator = "#76848A", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Moonstone ceramics late dawn", "Moonstone ceramics", Default with { Background = "#C6CED1", Toolbar = "#D2D8DB", Selection = "#DDE1E4", TextColor = "#2A2C2D", Accent = "#444A4E", Separator = "#90A1A9", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Moonstone ceramics late dusk", "Moonstone ceramics", Default with { Background = "#414F55", Toolbar = "#3A4449", Selection = "#2F3639", TextColor = "#F2F7F9", Accent = "#DADFE2", Separator = "#808F95", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Moonstone ceramics early dusk", "Moonstone ceramics", Default with { Background = "#586A73", Toolbar = "#4C595F", Selection = "#414A4E", TextColor = "#F5F9FB", Accent = "#ECEFF0", Separator = "#91A1A9", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Code", "Constantia", "Cascadia Code") }),
            ("Inkberry folio soft daylight", "Inkberry folio", Default with { Background = "#ECEBEE", Toolbar = "#F5F4F6", Selection = "#E1DEE5", TextColor = "#37333D", Accent = "#58447B", Separator = "#A7A1B5", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Consolas", "Book Antiqua", "Consolas") }),
            ("Inkberry folio brilliant daylight", "Inkberry folio", Default with { Background = "#FBFBFC", Toolbar = "#F5F4F6", Selection = "#EBE9EE", TextColor = "#37333D", Accent = "#503C73", Separator = "#9992A9", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Consolas", "Book Antiqua", "Consolas") }),
            ("Inkberry folio deep night", "Inkberry folio", Default with { Background = "#121019", Toolbar = "#0B090F", Selection = "#362B4C", TextColor = "#F6F4FA", Accent = "#DCD7E3", Separator = "#837B97", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Consolas", "Book Antiqua", "Consolas") }),
            ("Inkberry folio soft night", "Inkberry folio", Default with { Background = "#322D45", Toolbar = "#231E31", Selection = "#51446D", TextColor = "#F6F4FA", Accent = "#E1DEE7", Separator = "#9089A2", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Consolas", "Book Antiqua", "Consolas") }),
            ("Inkberry folio early dawn", "Inkberry folio", Default with { Background = "#9F9CAA", Toolbar = "#AFABBA", Selection = "#C2BDCB", TextColor = "#1E1C21", Accent = "#332648", Separator = "#847B98", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Consolas", "Book Antiqua", "Consolas") }),
            ("Inkberry folio late dawn", "Inkberry folio", Default with { Background = "#CDCBD3", Toolbar = "#D8D6DD", Selection = "#E2E0E7", TextColor = "#2E2A33", Accent = "#533E77", Separator = "#A099AF", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Consolas", "Book Antiqua", "Consolas") }),
            ("Inkberry folio late dusk", "Inkberry folio", Default with { Background = "#4E4862", Toolbar = "#473D5E", Selection = "#3A2E52", TextColor = "#F7F5FB", Accent = "#E0DDE7", Separator = "#8E86A0", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Consolas", "Book Antiqua", "Consolas") }),
            ("Inkberry folio early dusk", "Inkberry folio", Default with { Background = "#69647A", Toolbar = "#5B5370", Selection = "#4F416B", TextColor = "#F9F8FC", Accent = "#EFEDF2", Separator = "#A09AAF", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Consolas", "Book Antiqua", "Consolas") }),
            ("Cabin lantern soft daylight", "Cabin lantern", Default with { Background = "#F4E6D3", Toolbar = "#FCF4E8", Selection = "#EBD5B6", TextColor = "#38271C", Accent = "#70431F", Separator = "#B69B7A", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Cabin lantern brilliant daylight", "Cabin lantern", Default with { Background = "#FFFDF7", Toolbar = "#FFF2DB", Selection = "#F6E2C4", TextColor = "#38271C", Accent = "#70431F", Separator = "#C6A77D", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Cabin lantern deep night", "Cabin lantern", Default with { Background = "#180F09", Toolbar = "#100A06", Selection = "#382518", TextColor = "#FFF0D5", Accent = "#FFD08C", Separator = "#98714B", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Cabin lantern soft night", "Cabin lantern", Default with { Background = "#3A2618", Toolbar = "#2B1A10", Selection = "#503725", TextColor = "#FFF0D5", Accent = "#FFD08C", Separator = "#A78157", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Cabin lantern early dawn", "Cabin lantern", Default with { Background = "#BCA18A", Toolbar = "#D5BDA3", Selection = "#EBD3B4", TextColor = "#2C1D13", Accent = "#503015", Separator = "#9E7B58", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Cabin lantern late dawn", "Cabin lantern", Default with { Background = "#E2C9A7", Toolbar = "#F2DEC2", Selection = "#F8ECD8", TextColor = "#38271C", Accent = "#70431F", Separator = "#B69B7A", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Cabin lantern late dusk", "Cabin lantern", Default with { Background = "#704A28", Toolbar = "#55351D", Selection = "#402719", TextColor = "#FFF1DB", Accent = "#FFE0AC", Separator = "#A77A4C", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Cabin lantern early dusk", "Cabin lantern", Default with { Background = "#826049", Toolbar = "#62432B", Selection = "#4D3321", TextColor = "#FFF9EF", Accent = "#FFF0DC", Separator = "#BC9771", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Pixel moss soft daylight", "Pixel moss", Default with { Background = "#E7F0D9", Toolbar = "#F5F9EB", Selection = "#D4E6BF", TextColor = "#28391C", Accent = "#37551C", Separator = "#8AA56C", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Pixel moss brilliant daylight", "Pixel moss", Default with { Background = "#FCFFF7", Toolbar = "#EBF5DD", Selection = "#DAEDC5", TextColor = "#28391C", Accent = "#37551C", Separator = "#9AB47D", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Pixel moss deep night", "Pixel moss", Default with { Background = "#0E180A", Toolbar = "#071005", Selection = "#223719", TextColor = "#EDFBDD", Accent = "#C4F19D", Separator = "#64874F", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Pixel moss soft night", "Pixel moss", Default with { Background = "#23391C", Toolbar = "#172910", Selection = "#354D24", TextColor = "#EDFBDD", Accent = "#D0F9AB", Separator = "#72935A", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Pixel moss early dawn", "Pixel moss", Default with { Background = "#98B184", Toolbar = "#B8CEA2", Selection = "#D1E4B9", TextColor = "#24351B", Accent = "#253B16", Separator = "#7B9765", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Pixel moss late dawn", "Pixel moss", Default with { Background = "#C8DDB0", Toolbar = "#DBEBC9", Selection = "#EAF4D9", TextColor = "#28391C", Accent = "#37551C", Separator = "#91A976", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Pixel moss late dusk", "Pixel moss", Default with { Background = "#3D572D", Toolbar = "#2E4520", Selection = "#213416", TextColor = "#F1FBE3", Accent = "#DCFBC0", Separator = "#8DA772", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Pixel moss early dusk", "Pixel moss", Default with { Background = "#526F3E", Toolbar = "#40582D", Selection = "#2D411F", TextColor = "#F5FFEA", Accent = "#E1F9CA", Separator = "#94AA7B", Typography = new WorkspaceTypography("Verdana", "Bahnschrift", "Lucida Console", "Cambria", "Lucida Console") }),
            ("Amber cabinet soft daylight", "Amber cabinet", Default with { Background = "#F3E8CF", Toolbar = "#FBF5E5", Selection = "#EBD9B4", TextColor = "#3B2C17", Accent = "#664919", Separator = "#B29A73", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Amber cabinet brilliant daylight", "Amber cabinet", Default with { Background = "#FFFDF6", Toolbar = "#F9EED4", Selection = "#F1DFB7", TextColor = "#3B2C17", Accent = "#664919", Separator = "#BCA57E", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Amber cabinet deep night", "Amber cabinet", Default with { Background = "#160F06", Toolbar = "#0D0904", Selection = "#342719", TextColor = "#FFF4DA", Accent = "#FFE0A3", Separator = "#987B51", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Amber cabinet soft night", "Amber cabinet", Default with { Background = "#342617", Toolbar = "#251A0F", Selection = "#4D3923", TextColor = "#FFF4DA", Accent = "#FFE0A3", Separator = "#A4895E", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Amber cabinet early dawn", "Amber cabinet", Default with { Background = "#BAA27B", Toolbar = "#D4BD95", Selection = "#EBD7AF", TextColor = "#302314", Accent = "#4E3517", Separator = "#9D805A", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Amber cabinet late dawn", "Amber cabinet", Default with { Background = "#DEC7A0", Toolbar = "#EEDDBE", Selection = "#F9EDD5", TextColor = "#3B2C17", Accent = "#664919", Separator = "#B29A73", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Amber cabinet late dusk", "Amber cabinet", Default with { Background = "#634C2B", Toolbar = "#4B371E", Selection = "#382918", TextColor = "#FFF7E7", Accent = "#FFE7B8", Separator = "#A28A61", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Amber cabinet early dusk", "Amber cabinet", Default with { Background = "#7E6041", Toolbar = "#59432D", Selection = "#44321F", TextColor = "#FFFBEE", Accent = "#FFF0D5", Separator = "#B29B7B", Typography = new WorkspaceTypography("Georgia", "Rockwell", "Consolas", "Constantia", "Consolas") }),
            ("Violet astrolabe soft daylight", "Violet astrolabe", Default with { Background = "#EDE7F6", Toolbar = "#F8F3FC", Selection = "#DFD5EF", TextColor = "#342748", Accent = "#503877", Separator = "#A69ABD", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Violet astrolabe brilliant daylight", "Violet astrolabe", Default with { Background = "#FDFBFF", Toolbar = "#F3EDFA", Selection = "#E6DFF4", TextColor = "#342748", Accent = "#503877", Separator = "#B6A7CB", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Violet astrolabe deep night", "Violet astrolabe", Default with { Background = "#110B1B", Toolbar = "#090612", Selection = "#2C223B", TextColor = "#F6EEFF", Accent = "#D8C8FF", Separator = "#8A78A5", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Violet astrolabe soft night", "Violet astrolabe", Default with { Background = "#2D233D", Toolbar = "#20192D", Selection = "#423353", TextColor = "#F6EEFF", Accent = "#D8C8FF", Separator = "#9280B1", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Violet astrolabe early dawn", "Violet astrolabe", Default with { Background = "#A99CBF", Toolbar = "#C7BADB", Selection = "#E3D9F1", TextColor = "#30243F", Accent = "#3B284E", Separator = "#9282A7", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Violet astrolabe late dawn", "Violet astrolabe", Default with { Background = "#D9CDEA", Toolbar = "#EAE0F7", Selection = "#F5EEFC", TextColor = "#342748", Accent = "#503877", Separator = "#A69ABD", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Violet astrolabe late dusk", "Violet astrolabe", Default with { Background = "#56416E", Toolbar = "#403254", Selection = "#30243F", TextColor = "#F8F0FF", Accent = "#E6D5FF", Separator = "#9783B4", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Violet astrolabe early dusk", "Violet astrolabe", Default with { Background = "#75628F", Toolbar = "#54436E", Selection = "#3D3154", TextColor = "#FFFAFF", Accent = "#FFFAFF", Separator = "#B1A0CE", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") }),
            ("Porcelain tide soft daylight", "Porcelain tide", Default with { Background = "#E7F1F3", Toolbar = "#F5FBFC", Selection = "#D2E5E8", TextColor = "#17373D", Accent = "#24515B", Separator = "#9FBDBF", Typography = new WorkspaceTypography("Segoe UI", "Alegreya Sans", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Porcelain tide brilliant daylight", "Porcelain tide", Default with { Background = "#FAFFFF", Toolbar = "#E8F6F5", Selection = "#DDEDEB", TextColor = "#19363A", Accent = "#26535B", Separator = "#B1C9C6", Typography = new WorkspaceTypography("Segoe UI", "Alegreya Sans", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Porcelain tide deep night", "Porcelain tide", Default with { Background = "#0C1417", Toolbar = "#050D0F", Selection = "#21353A", TextColor = "#F0FBFC", Accent = "#C3EDF0", Separator = "#66878D", Typography = new WorkspaceTypography("Segoe UI", "Alegreya Sans", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Porcelain tide soft night", "Porcelain tide", Default with { Background = "#294149", Toolbar = "#1B3137", Selection = "#385660", TextColor = "#F0FAFC", Accent = "#CCEEF2", Separator = "#749AA1", Typography = new WorkspaceTypography("Segoe UI", "Alegreya Sans", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Porcelain tide early dawn", "Porcelain tide", Default with { Background = "#98B1B6", Toolbar = "#B8CFD0", Selection = "#D8E8E8", TextColor = "#1A343A", Accent = "#183B43", Separator = "#859FA1", Typography = new WorkspaceTypography("Segoe UI", "Alegreya Sans", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Porcelain tide late dawn", "Porcelain tide", Default with { Background = "#C3DADC", Toolbar = "#DAECEB", Selection = "#F0FAF9", TextColor = "#18383D", Accent = "#24535D", Separator = "#9FBABC", Typography = new WorkspaceTypography("Segoe UI", "Alegreya Sans", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Porcelain tide late dusk", "Porcelain tide", Default with { Background = "#425A62", Toolbar = "#2F454D", Selection = "#20353B", TextColor = "#F0FBFF", Accent = "#D4F0F3", Separator = "#8AACB3", Typography = new WorkspaceTypography("Segoe UI", "Alegreya Sans", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Porcelain tide early dusk", "Porcelain tide", Default with { Background = "#56737D", Toolbar = "#3C535D", Selection = "#2B3D47", TextColor = "#FFFFFF", Accent = "#EAFBFD", Separator = "#A2BCC3", Typography = new WorkspaceTypography("Segoe UI", "Alegreya Sans", "Cascadia Mono", "Georgia", "Cascadia Code") }),
            ("Copper quill soft daylight", "Copper quill", Default with { Background = "#F2E9DD", Toolbar = "#FCF6EC", Selection = "#E7D6BD", TextColor = "#422C1C", Accent = "#763E25", Separator = "#C5A789", Typography = new WorkspaceTypography("Gill Sans MT", "Palatino Linotype", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Copper quill brilliant daylight", "Copper quill", Default with { Background = "#FFFEFA", Toolbar = "#F8EDDF", Selection = "#EFDCC7", TextColor = "#422C1D", Accent = "#774225", Separator = "#D0B397", Typography = new WorkspaceTypography("Gill Sans MT", "Palatino Linotype", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Copper quill deep night", "Copper quill", Default with { Background = "#190D07", Toolbar = "#100805", Selection = "#352315", TextColor = "#FFF6E8", Accent = "#FFD8AD", Separator = "#9D7954", Typography = new WorkspaceTypography("Gill Sans MT", "Palatino Linotype", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Copper quill soft night", "Copper quill", Default with { Background = "#3B291D", Toolbar = "#2C1D13", Selection = "#503624", TextColor = "#FFF1DE", Accent = "#FFD5A9", Separator = "#A98362", Typography = new WorkspaceTypography("Gill Sans MT", "Palatino Linotype", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Copper quill early dawn", "Copper quill", Default with { Background = "#BCA28A", Toolbar = "#D4BBA0", Selection = "#EBD7BF", TextColor = "#3A291B", Accent = "#4B2916", Separator = "#AB8D70", Typography = new WorkspaceTypography("Gill Sans MT", "Palatino Linotype", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Copper quill late dawn", "Copper quill", Default with { Background = "#E2CBB4", Toolbar = "#F3E1CC", Selection = "#FCEFE0", TextColor = "#422D1D", Accent = "#784425", Separator = "#C2A68C", Typography = new WorkspaceTypography("Gill Sans MT", "Palatino Linotype", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Copper quill late dusk", "Copper quill", Default with { Background = "#644E3C", Toolbar = "#493625", Selection = "#35271B", TextColor = "#FFF5E8", Accent = "#FFE3C3", Separator = "#B19477", Typography = new WorkspaceTypography("Gill Sans MT", "Palatino Linotype", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Copper quill early dusk", "Copper quill", Default with { Background = "#80644F", Toolbar = "#5C4533", Selection = "#433226", TextColor = "#FFFFF5", Accent = "#FFF0D9", Separator = "#C6AB93", Typography = new WorkspaceTypography("Gill Sans MT", "Palatino Linotype", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Juniper brass soft daylight", "Juniper brass", Default with { Background = "#E8ECD9", Toolbar = "#F8F7E9", Selection = "#D9E2C1", TextColor = "#2D391E", Accent = "#4B5723", Separator = "#A6AF7E", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya Sans", "Cascadia Mono", "Book Antiqua", "Cascadia Code") }),
            ("Juniper brass brilliant daylight", "Juniper brass", Default with { Background = "#FCFFF7", Toolbar = "#F1F5DF", Selection = "#E5EBCA", TextColor = "#26361B", Accent = "#495421", Separator = "#B7C192", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya Sans", "Cascadia Mono", "Book Antiqua", "Cascadia Code") }),
            ("Juniper brass deep night", "Juniper brass", Default with { Background = "#0E1509", Toolbar = "#070B04", Selection = "#28351D", TextColor = "#F5F9DC", Accent = "#E9EC9E", Separator = "#738452", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya Sans", "Cascadia Mono", "Book Antiqua", "Cascadia Code") }),
            ("Juniper brass soft night", "Juniper brass", Default with { Background = "#293924", Toolbar = "#192B16", Selection = "#3E4F2A", TextColor = "#F6FBE6", Accent = "#E4F2AD", Separator = "#84976A", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya Sans", "Cascadia Mono", "Book Antiqua", "Cascadia Code") }),
            ("Juniper brass early dawn", "Juniper brass", Default with { Background = "#A5AF8C", Toolbar = "#C3CCAA", Selection = "#E1E7C9", TextColor = "#27341A", Accent = "#364018", Separator = "#8B9C70", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya Sans", "Cascadia Mono", "Book Antiqua", "Cascadia Code") }),
            ("Juniper brass late dawn", "Juniper brass", Default with { Background = "#D0D9B4", Toolbar = "#E5EBCF", Selection = "#F3F5E6", TextColor = "#2A391D", Accent = "#4D5C27", Separator = "#A4AF81", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya Sans", "Cascadia Mono", "Book Antiqua", "Cascadia Code") }),
            ("Juniper brass late dusk", "Juniper brass", Default with { Background = "#4B5534", Toolbar = "#363F23", Selection = "#263219", TextColor = "#F9FCE9", Accent = "#EDF5C3", Separator = "#94A26D", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya Sans", "Cascadia Mono", "Book Antiqua", "Cascadia Code") }),
            ("Juniper brass early dusk", "Juniper brass", Default with { Background = "#67734B", Toolbar = "#495637", Selection = "#344023", TextColor = "#FFFFF1", Accent = "#F7FFD8", Separator = "#A9B88A", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya Sans", "Cascadia Mono", "Book Antiqua", "Cascadia Code") }),
            ("Pearlescent plum soft daylight", "Pearlescent plum", Default with { Background = "#F2E8F0", Toolbar = "#FCF4FA", Selection = "#E8D5E6", TextColor = "#41273D", Accent = "#713B68", Separator = "#C1A2BC", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Pearlescent plum brilliant daylight", "Pearlescent plum", Default with { Background = "#FFFCFE", Toolbar = "#F9EEF6", Selection = "#F2E0EE", TextColor = "#40243B", Accent = "#723B69", Separator = "#D1B1CA", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Pearlescent plum deep night", "Pearlescent plum", Default with { Background = "#180C18", Toolbar = "#0F0610", Selection = "#332034", TextColor = "#FFF3FC", Accent = "#F6CDEB", Separator = "#9E759D", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Pearlescent plum soft night", "Pearlescent plum", Default with { Background = "#39263A", Toolbar = "#28192A", Selection = "#523752", TextColor = "#FDF0FF", Accent = "#F3CDED", Separator = "#A584AA", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Pearlescent plum early dawn", "Pearlescent plum", Default with { Background = "#B9A2B6", Toolbar = "#D3BAD1", Selection = "#ECD7E8", TextColor = "#362339", Accent = "#4F294A", Separator = "#A38A9F", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Pearlescent plum late dawn", "Pearlescent plum", Default with { Background = "#DFC8DE", Toolbar = "#F1DFF0", Selection = "#FCF0FA", TextColor = "#40263C", Accent = "#73436C", Separator = "#BFA2BA", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Pearlescent plum late dusk", "Pearlescent plum", Default with { Background = "#62485F", Toolbar = "#49354A", Selection = "#342334", TextColor = "#FFF5FD", Accent = "#FFE1F4", Separator = "#A985A8", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Pearlescent plum early dusk", "Pearlescent plum", Default with { Background = "#805F7C", Toolbar = "#5D425D", Selection = "#423047", TextColor = "#FFFBFF", Accent = "#FFEFFF", Separator = "#C8A6C3", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "IBM Plex Mono", "Constantia", "IBM Plex Mono") }),
            ("Saffron porcelain soft daylight", "Saffron porcelain", Default with { Background = "#F5ECD6", Toolbar = "#FFF7E5", Selection = "#EDE0B9", TextColor = "#3B2D15", Accent = "#755416", Separator = "#C5AF76", Typography = new WorkspaceTypography("Candara", "Bitter", "Cascadia Mono", "Palatino Linotype", "Cascadia Code") }),
            ("Saffron porcelain brilliant daylight", "Saffron porcelain", Default with { Background = "#FFFDF4", Toolbar = "#FAF2D9", Selection = "#F3E8C5", TextColor = "#372914", Accent = "#714F13", Separator = "#D1BC86", Typography = new WorkspaceTypography("Candara", "Bitter", "Cascadia Mono", "Palatino Linotype", "Cascadia Code") }),
            ("Saffron porcelain deep night", "Saffron porcelain", Default with { Background = "#170F04", Toolbar = "#0D0802", Selection = "#352614", TextColor = "#FFF5D9", Accent = "#FFE19C", Separator = "#A18449", Typography = new WorkspaceTypography("Candara", "Bitter", "Cascadia Mono", "Palatino Linotype", "Cascadia Code") }),
            ("Saffron porcelain soft night", "Saffron porcelain", Default with { Background = "#392B14", Toolbar = "#291E0F", Selection = "#50401F", TextColor = "#FFF7E2", Accent = "#FFE2A2", Separator = "#A68D57", Typography = new WorkspaceTypography("Candara", "Bitter", "Cascadia Mono", "Palatino Linotype", "Cascadia Code") }),
            ("Saffron porcelain early dawn", "Saffron porcelain", Default with { Background = "#B7A475", Toolbar = "#D5C39A", Selection = "#EBE1BF", TextColor = "#322710", Accent = "#45330E", Separator = "#A69260", Typography = new WorkspaceTypography("Candara", "Bitter", "Cascadia Mono", "Palatino Linotype", "Cascadia Code") }),
            ("Saffron porcelain late dawn", "Saffron porcelain", Default with { Background = "#DFCEA6", Toolbar = "#F0E3C3", Selection = "#FBF3DC", TextColor = "#3C2F15", Accent = "#6A5019", Separator = "#BAA675", Typography = new WorkspaceTypography("Candara", "Bitter", "Cascadia Mono", "Palatino Linotype", "Cascadia Code") }),
            ("Saffron porcelain late dusk", "Saffron porcelain", Default with { Background = "#5B4D32", Toolbar = "#423720", Selection = "#302613", TextColor = "#FFF9E5", Accent = "#FFE7AE", Separator = "#AA9364", Typography = new WorkspaceTypography("Candara", "Bitter", "Cascadia Mono", "Palatino Linotype", "Cascadia Code") }),
            ("Saffron porcelain early dusk", "Saffron porcelain", Default with { Background = "#7B6847", Toolbar = "#56472E", Selection = "#40321D", TextColor = "#FFFFF2", Accent = "#FFF4D3", Separator = "#C4AE82", Typography = new WorkspaceTypography("Candara", "Bitter", "Cascadia Mono", "Palatino Linotype", "Cascadia Code") }),
            ("Sea glass violet soft daylight", "Sea glass violet", Default with { Background = "#EAE9F4", Toolbar = "#F7F7FD", Selection = "#DDDCEF", TextColor = "#302B43", Accent = "#524C79", Separator = "#A5A2C5", Typography = new WorkspaceTypography("Segoe UI", "Quicksand", "Fira Mono", "Constantia", "Fira Code") }),
            ("Sea glass violet brilliant daylight", "Sea glass violet", Default with { Background = "#FDFCFF", Toolbar = "#F2F0FA", Selection = "#E7E4F4", TextColor = "#2C2840", Accent = "#504879", Separator = "#B7B1D4", Typography = new WorkspaceTypography("Segoe UI", "Quicksand", "Fira Mono", "Constantia", "Fira Code") }),
            ("Sea glass violet deep night", "Sea glass violet", Default with { Background = "#100D1D", Toolbar = "#080714", Selection = "#29253F", TextColor = "#F6F4FF", Accent = "#DDD9FF", Separator = "#7D7AA5", Typography = new WorkspaceTypography("Segoe UI", "Quicksand", "Fira Mono", "Constantia", "Fira Code") }),
            ("Sea glass violet soft night", "Sea glass violet", Default with { Background = "#29283D", Toolbar = "#1C1C31", Selection = "#3E3C56", TextColor = "#F8F6FF", Accent = "#E1DEFF", Separator = "#8C8CB2", Typography = new WorkspaceTypography("Segoe UI", "Quicksand", "Fira Mono", "Constantia", "Fira Code") }),
            ("Sea glass violet early dawn", "Sea glass violet", Default with { Background = "#A7A6C2", Toolbar = "#C5C2D9", Selection = "#E1E0F0", TextColor = "#2B2744", Accent = "#373452", Separator = "#8E8CAD", Typography = new WorkspaceTypography("Segoe UI", "Quicksand", "Fira Mono", "Constantia", "Fira Code") }),
            ("Sea glass violet late dawn", "Sea glass violet", Default with { Background = "#D0CDE5", Toolbar = "#E5E2F3", Selection = "#F5F3FC", TextColor = "#332E48", Accent = "#554D7E", Separator = "#A8A4C7", Typography = new WorkspaceTypography("Segoe UI", "Quicksand", "Fira Mono", "Constantia", "Fira Code") }),
            ("Sea glass violet late dusk", "Sea glass violet", Default with { Background = "#53516F", Toolbar = "#3D3A54", Selection = "#2D2940", TextColor = "#F9F6FF", Accent = "#EDEAFF", Separator = "#9995B9", Typography = new WorkspaceTypography("Segoe UI", "Quicksand", "Fira Mono", "Constantia", "Fira Code") }),
            ("Sea glass violet early dusk", "Sea glass violet", Default with { Background = "#706D8C", Toolbar = "#504C69", Selection = "#3C3850", TextColor = "#FFFFFF", Accent = "#F8F5FF", Separator = "#B8B3D1", Typography = new WorkspaceTypography("Segoe UI", "Quicksand", "Fira Mono", "Constantia", "Fira Code") }),
            ("Rosewater graphite soft daylight", "Rosewater graphite", Default with { Background = "#F1E7EA", Toolbar = "#FCF2F5", Selection = "#E8D7DE", TextColor = "#3E3038", Accent = "#75475A", Separator = "#BFA5AE", Typography = new WorkspaceTypography("Aptos", "Libre Baskerville", "Cascadia Mono", "Literata", "Fira Code") }),
            ("Rosewater graphite brilliant daylight", "Rosewater graphite", Default with { Background = "#FFFCFE", Toolbar = "#F9EFF3", Selection = "#F1E3E9", TextColor = "#392B34", Accent = "#704355", Separator = "#D1B6C1", Typography = new WorkspaceTypography("Aptos", "Libre Baskerville", "Cascadia Mono", "Literata", "Fira Code") }),
            ("Rosewater graphite deep night", "Rosewater graphite", Default with { Background = "#130C11", Toolbar = "#090609", Selection = "#34242D", TextColor = "#FFF3F7", Accent = "#F4C8DB", Separator = "#9C7489", Typography = new WorkspaceTypography("Aptos", "Libre Baskerville", "Cascadia Mono", "Literata", "Fira Code") }),
            ("Rosewater graphite soft night", "Rosewater graphite", Default with { Background = "#3C2C34", Toolbar = "#2B1F28", Selection = "#503D48", TextColor = "#FCF2F6", Accent = "#F9D6E4", Separator = "#A17F91", Typography = new WorkspaceTypography("Aptos", "Libre Baskerville", "Cascadia Mono", "Literata", "Fira Code") }),
            ("Rosewater graphite early dawn", "Rosewater graphite", Default with { Background = "#B9A4AE", Toolbar = "#D4BFC9", Selection = "#EADCE3", TextColor = "#32252F", Accent = "#4D3240", Separator = "#A78E9F", Typography = new WorkspaceTypography("Aptos", "Libre Baskerville", "Cascadia Mono", "Literata", "Fira Code") }),
            ("Rosewater graphite late dawn", "Rosewater graphite", Default with { Background = "#E0CBD5", Toolbar = "#F2E2EB", Selection = "#FCF3F8", TextColor = "#3D3039", Accent = "#70485D", Separator = "#C0A6B3", Typography = new WorkspaceTypography("Aptos", "Libre Baskerville", "Cascadia Mono", "Literata", "Fira Code") }),
            ("Rosewater graphite late dusk", "Rosewater graphite", Default with { Background = "#614E59", Toolbar = "#493A45", Selection = "#332730", TextColor = "#FFF6FA", Accent = "#FFE1EE", Separator = "#B198A7", Typography = new WorkspaceTypography("Aptos", "Libre Baskerville", "Cascadia Mono", "Literata", "Fira Code") }),
            ("Rosewater graphite early dusk", "Rosewater graphite", Default with { Background = "#7B6572", Toolbar = "#594552", Selection = "#41323C", TextColor = "#FFFFFB", Accent = "#FFEFF7", Separator = "#C7ACBB", Typography = new WorkspaceTypography("Aptos", "Libre Baskerville", "Cascadia Mono", "Literata", "Fira Code") }),
            ("Glacial copper soft daylight", "Glacial copper", Default with { Background = "#E4F0F1", Toolbar = "#F5FBFA", Selection = "#D0E5E6", TextColor = "#22393D", Accent = "#6E412E", Separator = "#99B6B5", Typography = new WorkspaceTypography("Candara", "Exo 2", "IBM Plex Mono", "Source Sans 3", "IBM Plex Mono") }),
            ("Glacial copper brilliant daylight", "Glacial copper", Default with { Background = "#FAFFFE", Toolbar = "#E9F7F6", Selection = "#DCF0EF", TextColor = "#20373B", Accent = "#70442F", Separator = "#AFCBC7", Typography = new WorkspaceTypography("Candara", "Exo 2", "IBM Plex Mono", "Source Sans 3", "IBM Plex Mono") }),
            ("Glacial copper deep night", "Glacial copper", Default with { Background = "#081316", Toolbar = "#04090C", Selection = "#21373A", TextColor = "#EBF9FA", Accent = "#FFD1B0", Separator = "#6F9696", Typography = new WorkspaceTypography("Candara", "Exo 2", "IBM Plex Mono", "Source Sans 3", "IBM Plex Mono") }),
            ("Glacial copper soft night", "Glacial copper", Default with { Background = "#20383D", Toolbar = "#12262C", Selection = "#324B4E", TextColor = "#F0FCFD", Accent = "#FFDDC4", Separator = "#759A99", Typography = new WorkspaceTypography("Candara", "Exo 2", "IBM Plex Mono", "Source Sans 3", "IBM Plex Mono") }),
            ("Glacial copper early dawn", "Glacial copper", Default with { Background = "#94B1B2", Toolbar = "#B9D0D0", Selection = "#D9E8E7", TextColor = "#172F32", Accent = "#4C2B1F", Separator = "#83A2A1", Typography = new WorkspaceTypography("Candara", "Exo 2", "IBM Plex Mono", "Source Sans 3", "IBM Plex Mono") }),
            ("Glacial copper late dawn", "Glacial copper", Default with { Background = "#C4DADC", Toolbar = "#DFEEED", Selection = "#F1F9F8", TextColor = "#253C40", Accent = "#69412F", Separator = "#A2C0BF", Typography = new WorkspaceTypography("Candara", "Exo 2", "IBM Plex Mono", "Source Sans 3", "IBM Plex Mono") }),
            ("Glacial copper late dusk", "Glacial copper", Default with { Background = "#3E565B", Toolbar = "#2C4045", Selection = "#203137", TextColor = "#F5FFFF", Accent = "#FFE5CF", Separator = "#85AAA8", Typography = new WorkspaceTypography("Candara", "Exo 2", "IBM Plex Mono", "Source Sans 3", "IBM Plex Mono") }),
            ("Glacial copper early dusk", "Glacial copper", Default with { Background = "#587579", Toolbar = "#3D5358", Selection = "#2A4044", TextColor = "#FFFFFB", Accent = "#FFFDF5", Separator = "#A7C5C1", Typography = new WorkspaceTypography("Candara", "Exo 2", "IBM Plex Mono", "Source Sans 3", "IBM Plex Mono") }),
        });


    /// <summary>Explicitly authored presets precede all deterministic phase companions.</summary>
    internal static int AuthoredPaletteCount => AuthoredPalettes.Count;

    /// <summary>Only historical families may use the legacy compatibility generator.</summary>
    internal const int LegacyThemeCompletionBoundary = 1280;

    /// <summary>Identifies historical automatically filled companions, not individually designed themes.</summary>
    internal static bool IsLegacyThemeCompanion(string name) => LegacyCompanionNames.Contains(name);

    internal static int LegacyThemeCompanionCount => LegacyCompanionNames.Count;

    /// <summary>Stable names for the eight actual luminance subdivisions.</summary>
    private static readonly string[] ThemeVariantSuffixes =
        { "soft daylight", "brilliant daylight", "deep night", "soft night", "early dawn", "late dawn", "late dusk", "early dusk" };

    private static readonly string[] ThemeVariantPhases =
        { "Light · Soft daylight", "Light · Brilliant daylight", "Dark · Deep night", "Dark · Soft night",
          "Twilight dawn · Early dawn", "Twilight dawn · Late dawn", "Twilight dusk · Late dusk", "Twilight dusk · Early dusk" };

    /// <summary>Resolves one exact theme identity. Historical category-qualified phase names remain aliases of their original family.</summary>
    internal static string ThemeFamilyName(string name, string category)
    {
        foreach (string suffix in ThemeVariantSuffixes)
        {
            if (name.EndsWith(" · " + suffix, StringComparison.Ordinal))
                return name[..^(suffix.Length + 3)];
            if (name == category + " " + suffix) return category;
        }
        if (name == category + " daylight" || name == category + " midnight" ||
            name == category + " sunrise" || name == category + " afterglow") return category;
        return name;
    }

    /// <summary>Individually designed replacements for historical generated companions. Separate from new-theme tax.</summary>
    private static readonly Dictionary<string, WorkspacePreferences> ReviewedThemeCompanions = new(StringComparer.Ordinal)
    {
            ["Lapis vellum · brilliant daylight"] = Default with { Background = "#FCFEFF", Toolbar = "#EAF2FD", Selection = "#D6E5F8", TextColor = "#23324B", Accent = "#304D78", Separator = "#9EB4D0", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") },
            ["Lapis vellum · soft night"] = Default with { Background = "#20344E", Toolbar = "#15243B", Selection = "#314A67", TextColor = "#F2F8FF", Accent = "#C4DFFF", Separator = "#7893B5", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") },
            ["Lapis vellum · late dawn"] = Default with { Background = "#C5D7EC", Toolbar = "#DCE9F9", Selection = "#EBF3FC", TextColor = "#23324B", Accent = "#304D78", Separator = "#95AAC5", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") },
            ["Lapis vellum · early dusk"] = Default with { Background = "#506D8C", Toolbar = "#3A526E", Selection = "#29435D", TextColor = "#FAFCFF", Accent = "#E4F1FF", Separator = "#9AB6D3", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") },
            ["Pearl citrine · soft daylight"] = Default with { Background = "#F1E9D5", Toolbar = "#FAF4E5", Selection = "#E8D9B2", TextColor = "#342B17", Accent = "#574319", Separator = "#B5A177", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") },
            ["Pearl citrine · deep night"] = Default with { Background = "#170F05", Toolbar = "#0E0903", Selection = "#352815", TextColor = "#FFF7E8", Accent = "#F7D7A0", Separator = "#998058", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") },
            ["Pearl citrine · early dawn"] = Default with { Background = "#B8A47A", Toolbar = "#D4C19A", Selection = "#E9D8B3", TextColor = "#302719", Accent = "#493719", Separator = "#9D8965", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") },
            ["Pearl citrine · late dusk"] = Default with { Background = "#594A2A", Toolbar = "#44381F", Selection = "#342A18", TextColor = "#FFFCEF", Accent = "#F4E8BA", Separator = "#9C9470", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") },
            ["Neutral charcoal · soft daylight"] = Default with { Background = "#E8E8E8", Toolbar = "#F5F5F5", Selection = "#D6D6D6", TextColor = "#242424", Accent = "#344C56", Separator = "#999999", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") },
            ["Neutral charcoal · brilliant daylight"] = Default with { Background = "#FDFDFD", Toolbar = "#F0F0F0", Selection = "#E0E0E0", TextColor = "#202020", Accent = "#304D5D", Separator = "#AAAAAA", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") },
            ["Neutral charcoal · deep night"] = Default with { Background = "#111111", Toolbar = "#080808", Selection = "#292929", TextColor = "#F5F5F5", Accent = "#BDE8F3", Separator = "#686868", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") },
            ["Neutral charcoal · early dawn"] = Default with { Background = "#A7A7A7", Toolbar = "#C4C4C4", Selection = "#DADADA", TextColor = "#202020", Accent = "#203B48", Separator = "#808080", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") },
            ["Neutral charcoal · late dawn"] = Default with { Background = "#D0D0D0", Toolbar = "#E2E2E2", Selection = "#EDEDED", TextColor = "#242424", Accent = "#344C56", Separator = "#969696", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") },
            ["Neutral charcoal · late dusk"] = Default with { Background = "#505050", Toolbar = "#3D3D3D", Selection = "#2B2B2B", TextColor = "#FFFFFF", Accent = "#D4F2FA", Separator = "#999999", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") },
            ["Neutral charcoal · early dusk"] = Default with { Background = "#686868", Toolbar = "#4B4B4B", Selection = "#353535", TextColor = "#FFFFFF", Accent = "#E6F7FF", Separator = "#AAAAAA", Typography = new WorkspaceTypography("Corbel", "Garamond", "Cascadia Mono", "Cambria", "Cascadia Mono") },
            ["Midnight blue · soft daylight"] = Default with { Background = "#E6EDF6", Toolbar = "#F4F8FD", Selection = "#D4E0F0", TextColor = "#192D49", Accent = "#284C72", Separator = "#8CA5C3", Typography = new WorkspaceTypography("Aptos", "Aptos Display", "Cascadia Mono", "Aptos", "Cascadia Code") },
            ["Midnight blue · brilliant daylight"] = Default with { Background = "#FDFEFF", Toolbar = "#E9F1FC", Selection = "#DDE8F7", TextColor = "#182B45", Accent = "#284C72", Separator = "#A6B9D1", Typography = new WorkspaceTypography("Aptos", "Aptos Display", "Cascadia Mono", "Aptos", "Cascadia Code") },
            ["Midnight blue · deep night"] = Default with { Background = "#0A1120", Toolbar = "#050B15", Selection = "#24334A", TextColor = "#EDF6FF", Accent = "#B5DCFF", Separator = "#607A9C", Typography = new WorkspaceTypography("Aptos", "Aptos Display", "Cascadia Mono", "Aptos", "Cascadia Code") },
            ["Midnight blue · early dawn"] = Default with { Background = "#99ADC6", Toolbar = "#B9C9E0", Selection = "#D6E1F1", TextColor = "#172940", Accent = "#233C60", Separator = "#7D93AF", Typography = new WorkspaceTypography("Aptos", "Aptos Display", "Cascadia Mono", "Aptos", "Cascadia Code") },
            ["Midnight blue · late dawn"] = Default with { Background = "#C5D5EA", Toolbar = "#DCE8F7", Selection = "#EDF4FC", TextColor = "#1A2C46", Accent = "#284C72", Separator = "#9AAFC9", Typography = new WorkspaceTypography("Aptos", "Aptos Display", "Cascadia Mono", "Aptos", "Cascadia Code") },
            ["Midnight blue · late dusk"] = Default with { Background = "#3D506D", Toolbar = "#2C3C56", Selection = "#202D43", TextColor = "#F1F7FF", Accent = "#D5E8FF", Separator = "#7891AF", Typography = new WorkspaceTypography("Aptos", "Aptos Display", "Cascadia Mono", "Aptos", "Cascadia Code") },
            ["Midnight blue · early dusk"] = Default with { Background = "#4F688A", Toolbar = "#364A66", Selection = "#293A53", TextColor = "#FFFFFF", Accent = "#E4F0FF", Separator = "#97AFCF", Typography = new WorkspaceTypography("Aptos", "Aptos Display", "Cascadia Mono", "Aptos", "Cascadia Code") },
            ["Plum · soft daylight"] = Default with { Background = "#F0E6F4", Toolbar = "#F9F1FA", Selection = "#E6D5EC", TextColor = "#392544", Accent = "#653D75", Separator = "#B298BE", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Aptos", "Garamond", "JetBrains Mono") },
            ["Plum · brilliant daylight"] = Default with { Background = "#FFFCFF", Toolbar = "#F6EAF8", Selection = "#EEE0F3", TextColor = "#392544", Accent = "#653D75", Separator = "#BFA6C8", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Aptos", "Garamond", "JetBrains Mono") },
            ["Plum · deep night"] = Default with { Background = "#170A1D", Toolbar = "#100615", Selection = "#302039", TextColor = "#FFF0FF", Accent = "#EACBFF", Separator = "#966FA5", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Aptos", "Garamond", "JetBrains Mono") },
            ["Plum · early dawn"] = Default with { Background = "#B29BBE", Toolbar = "#D0B9DB", Selection = "#E5D3ED", TextColor = "#2E1D3B", Accent = "#482859", Separator = "#957CA4", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Aptos", "Garamond", "JetBrains Mono") },
            ["Plum · late dawn"] = Default with { Background = "#DCC9E5", Toolbar = "#EEDFF3", Selection = "#F8EDF9", TextColor = "#392544", Accent = "#653D75", Separator = "#B49BC3", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Aptos", "Garamond", "JetBrains Mono") },
            ["Plum · late dusk"] = Default with { Background = "#61436D", Toolbar = "#4A3155", Selection = "#36243F", TextColor = "#FFF2FF", Accent = "#F1D4FF", Separator = "#9D7DAA", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Aptos", "Garamond", "JetBrains Mono") },
            ["Plum · early dusk"] = Default with { Background = "#805E88", Toolbar = "#5D4169", Selection = "#45304F", TextColor = "#FFFAFF", Accent = "#FFEAFF", Separator = "#B997C1", Typography = new WorkspaceTypography("Corbel", "Cormorant Garamond", "Aptos", "Garamond", "JetBrains Mono") },
            ["Warm charcoal · soft daylight"] = Default with { Background = "#EFE7E2", Toolbar = "#F9F3EF", Selection = "#E2D4CD", TextColor = "#362C29", Accent = "#594339", Separator = "#B1A097", Typography = new WorkspaceTypography("Calibri", "Franklin Gothic Medium", "Calibri", "Cambria", "Lucida Console") },
            ["Warm charcoal · brilliant daylight"] = Default with { Background = "#FFFCFA", Toolbar = "#F9EDE5", Selection = "#EADBD3", TextColor = "#362C29", Accent = "#594339", Separator = "#C0A99B", Typography = new WorkspaceTypography("Calibri", "Franklin Gothic Medium", "Calibri", "Cambria", "Lucida Console") },
            ["Warm charcoal · deep night"] = Default with { Background = "#160E0B", Toolbar = "#0D0806", Selection = "#352823", TextColor = "#FFF4EE", Accent = "#F6D7C7", Separator = "#967D6E", Typography = new WorkspaceTypography("Calibri", "Franklin Gothic Medium", "Calibri", "Cambria", "Lucida Console") },
            ["Warm charcoal · early dawn"] = Default with { Background = "#B49F96", Toolbar = "#CDBAB0", Selection = "#E5D6CD", TextColor = "#2B211D", Accent = "#49342C", Separator = "#9B8375", Typography = new WorkspaceTypography("Calibri", "Franklin Gothic Medium", "Calibri", "Cambria", "Lucida Console") },
            ["Warm charcoal · late dawn"] = Default with { Background = "#DCCDC2", Toolbar = "#EEE0D6", Selection = "#F8EBE3", TextColor = "#362C29", Accent = "#594339", Separator = "#B8A192", Typography = new WorkspaceTypography("Calibri", "Franklin Gothic Medium", "Calibri", "Cambria", "Lucida Console") },
            ["Warm charcoal · late dusk"] = Default with { Background = "#644C43", Toolbar = "#493630", Selection = "#362824", TextColor = "#FFF6F0", Accent = "#FFE0CF", Separator = "#A58A7B", Typography = new WorkspaceTypography("Calibri", "Franklin Gothic Medium", "Calibri", "Cambria", "Lucida Console") },
            ["Warm charcoal · early dusk"] = Default with { Background = "#7D6256", Toolbar = "#58443B", Selection = "#42332D", TextColor = "#FFFFF9", Accent = "#FFF0E4", Separator = "#B69A8B", Typography = new WorkspaceTypography("Calibri", "Franklin Gothic Medium", "Calibri", "Cambria", "Lucida Console") },
            ["Obsidian · soft daylight"] = Default with { Background = "#E7E9ED", Toolbar = "#F5F6F9", Selection = "#D6DCE3", TextColor = "#232830", Accent = "#3D4A5E", Separator = "#9BA6B4", Typography = new WorkspaceTypography("Inter", "Bahnschrift", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["Obsidian · brilliant daylight"] = Default with { Background = "#FCFDFF", Toolbar = "#EDF0F5", Selection = "#E0E5ED", TextColor = "#232830", Accent = "#3D4A5E", Separator = "#A7B2C0", Typography = new WorkspaceTypography("Inter", "Bahnschrift", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["Obsidian · soft night"] = Default with { Background = "#252A31", Toolbar = "#181D23", Selection = "#3B434E", TextColor = "#F1F5FA", Accent = "#C8DBED", Separator = "#758495", Typography = new WorkspaceTypography("Inter", "Bahnschrift", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["Obsidian · early dawn"] = Default with { Background = "#A3AAB6", Toolbar = "#BFC7D2", Selection = "#D9E0EA", TextColor = "#202630", Accent = "#2E4056", Separator = "#8593A5", Typography = new WorkspaceTypography("Inter", "Bahnschrift", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["Obsidian · late dawn"] = Default with { Background = "#CBD2DC", Toolbar = "#E1E6EF", Selection = "#F0F3F8", TextColor = "#232830", Accent = "#3D4A5E", Separator = "#9AA6B6", Typography = new WorkspaceTypography("Inter", "Bahnschrift", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["Obsidian · late dusk"] = Default with { Background = "#495563", Toolbar = "#35414E", Selection = "#26313D", TextColor = "#F7FAFF", Accent = "#D7E5FA", Separator = "#8798AE", Typography = new WorkspaceTypography("Inter", "Bahnschrift", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["Obsidian · early dusk"] = Default with { Background = "#606D7E", Toolbar = "#45525F", Selection = "#33404D", TextColor = "#FFFFFF", Accent = "#E9F3FF", Separator = "#A6B4C7", Typography = new WorkspaceTypography("Inter", "Bahnschrift", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["Slate · soft daylight"] = Default with { Background = "#E4EBEF", Toolbar = "#F3F7F9", Selection = "#D3E0E7", TextColor = "#243741", Accent = "#2D5065", Separator = "#91A9B6", Typography = new WorkspaceTypography("Tahoma", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Slate · brilliant daylight"] = Default with { Background = "#FAFEFF", Toolbar = "#E9F3F8", Selection = "#DCE9F0", TextColor = "#243741", Accent = "#2D5065", Separator = "#A2BAC7", Typography = new WorkspaceTypography("Tahoma", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Slate · deep night"] = Default with { Background = "#0B151C", Toolbar = "#050E14", Selection = "#223543", TextColor = "#F3F9FF", Accent = "#C4DDF2", Separator = "#6F899B", Typography = new WorkspaceTypography("Tahoma", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Slate · early dawn"] = Default with { Background = "#9FAFBB", Toolbar = "#BBCBD5", Selection = "#D8E4EA", TextColor = "#20313D", Accent = "#213B4E", Separator = "#8399A8", Typography = new WorkspaceTypography("Tahoma", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Slate · late dawn"] = Default with { Background = "#C6D6E0", Toolbar = "#DCE9F0", Selection = "#EDF5F9", TextColor = "#243741", Accent = "#2D5065", Separator = "#99AEBB", Typography = new WorkspaceTypography("Tahoma", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Slate · late dusk"] = Default with { Background = "#435765", Toolbar = "#31414D", Selection = "#23313C", TextColor = "#F6FAFF", Accent = "#CBE6F7", Separator = "#829BAA", Typography = new WorkspaceTypography("Tahoma", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Slate · early dusk"] = Default with { Background = "#586E7F", Toolbar = "#3E5362", Selection = "#2B3D4B", TextColor = "#FFFFFF", Accent = "#E7F5FF", Separator = "#A1B6C7", Typography = new WorkspaceTypography("Tahoma", "Roboto Slab", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Deep ocean · soft daylight"] = Default with { Background = "#E2F1F2", Toolbar = "#F2FAF9", Selection = "#CCE6E9", TextColor = "#18393E", Accent = "#1B5360", Separator = "#86AFB3", Typography = new WorkspaceTypography("Lato", "Montserrat", "Source Code Pro", "Lato", "Source Code Pro") },
            ["Deep ocean · brilliant daylight"] = Default with { Background = "#F8FFFF", Toolbar = "#E3F5F5", Selection = "#D0EBED", TextColor = "#18393E", Accent = "#1B5360", Separator = "#9ABFC4", Typography = new WorkspaceTypography("Lato", "Montserrat", "Source Code Pro", "Lato", "Source Code Pro") },
            ["Deep ocean · deep night"] = Default with { Background = "#07171D", Toolbar = "#030D13", Selection = "#193440", TextColor = "#ECFBFC", Accent = "#A7E3EA", Separator = "#5E8993", Typography = new WorkspaceTypography("Lato", "Montserrat", "Source Code Pro", "Lato", "Source Code Pro") },
            ["Deep ocean · early dawn"] = Default with { Background = "#8FB4B9", Toolbar = "#B0CCD0", Selection = "#D1E6E7", TextColor = "#173238", Accent = "#193A43", Separator = "#769DA2", Typography = new WorkspaceTypography("Lato", "Montserrat", "Source Code Pro", "Lato", "Source Code Pro") },
            ["Deep ocean · late dawn"] = Default with { Background = "#BFDCDC", Toolbar = "#D5EDEC", Selection = "#E9F7F6", TextColor = "#18393E", Accent = "#1B5360", Separator = "#8EB4B7", Typography = new WorkspaceTypography("Lato", "Montserrat", "Source Code Pro", "Lato", "Source Code Pro") },
            ["Deep ocean · late dusk"] = Default with { Background = "#31555E", Toolbar = "#254049", Selection = "#18303A", TextColor = "#ECFBFC", Accent = "#C0F2F4", Separator = "#729DA4", Typography = new WorkspaceTypography("Lato", "Montserrat", "Source Code Pro", "Lato", "Source Code Pro") },
            ["Deep ocean · early dusk"] = Default with { Background = "#476C76", Toolbar = "#31515A", Selection = "#243C45", TextColor = "#F7FFFF", Accent = "#D7FCFF", Separator = "#92B6BD", Typography = new WorkspaceTypography("Lato", "Montserrat", "Source Code Pro", "Lato", "Source Code Pro") },
            ["Teal dusk · soft daylight"] = Default with { Background = "#E5F1EB", Toolbar = "#F3FAF5", Selection = "#CEE5D8", TextColor = "#1C392F", Accent = "#245642", Separator = "#85B09B", Typography = new WorkspaceTypography("Candara", "Raleway", "Cascadia Mono", "Candara", "Cascadia Code") },
            ["Teal dusk · brilliant daylight"] = Default with { Background = "#FAFFF9", Toolbar = "#E7F5ED", Selection = "#D5EBDF", TextColor = "#1C392F", Accent = "#245642", Separator = "#9CC3AF", Typography = new WorkspaceTypography("Candara", "Raleway", "Cascadia Mono", "Candara", "Cascadia Code") },
            ["Teal dusk · deep night"] = Default with { Background = "#091A14", Toolbar = "#05120D", Selection = "#20372B", TextColor = "#F0FFF4", Accent = "#B8F1CD", Separator = "#658F79", Typography = new WorkspaceTypography("Candara", "Raleway", "Cascadia Mono", "Candara", "Cascadia Code") },
            ["Teal dusk · early dawn"] = Default with { Background = "#91B6A4", Toolbar = "#B9D0C3", Selection = "#D5E8DC", TextColor = "#173327", Accent = "#204A36", Separator = "#779B88", Typography = new WorkspaceTypography("Candara", "Raleway", "Cascadia Mono", "Candara", "Cascadia Code") },
            ["Teal dusk · late dawn"] = Default with { Background = "#C6DFD1", Toolbar = "#DBEEE4", Selection = "#EDF8F0", TextColor = "#1C392F", Accent = "#245642", Separator = "#90B4A1", Typography = new WorkspaceTypography("Candara", "Raleway", "Cascadia Mono", "Candara", "Cascadia Code") },
            ["Teal dusk · late dusk"] = Default with { Background = "#345747", Toolbar = "#254236", Selection = "#1A3127", TextColor = "#F0FFF5", Accent = "#C8F9DA", Separator = "#759E86", Typography = new WorkspaceTypography("Candara", "Raleway", "Cascadia Mono", "Candara", "Cascadia Code") },
            ["Teal dusk · early dusk"] = Default with { Background = "#48705B", Toolbar = "#345342", Selection = "#263E31", TextColor = "#F9FFF9", Accent = "#E3FFEA", Separator = "#96B9A2", Typography = new WorkspaceTypography("Candara", "Raleway", "Cascadia Mono", "Candara", "Cascadia Code") },
            ["Citrus enamel · soft daylight"] = Default with { Background = "#F8EBC4", Toolbar = "#FFF5D9", Selection = "#EEDDA8", TextColor = "#302711", Accent = "#523A09", Separator = "#B5A06A", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") },
            ["Citrus enamel · deep night"] = Default with { Background = "#191305", Toolbar = "#0F0C03", Selection = "#352B13", TextColor = "#FFF9DF", Accent = "#F8D98A", Separator = "#958150", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") },
            ["Citrus enamel · late dawn"] = Default with { Background = "#E4D3A1", Toolbar = "#F3E4BD", Selection = "#FBF0D6", TextColor = "#302711", Accent = "#523A09", Separator = "#BFA96B", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") },
            ["Citrus enamel · early dusk"] = Default with { Background = "#74633E", Toolbar = "#554626", Selection = "#41351E", TextColor = "#FFFBEA", Accent = "#FDE2A4", Separator = "#A18D58", Typography = new WorkspaceTypography("Segoe UI", "Cambria", "Cascadia Mono", "Constantia", "Cascadia Mono") },
            ["Glacier glass · soft daylight"] = Default with { Background = "#E3F1F7", Toolbar = "#F4FAFC", Selection = "#CDE4EE", TextColor = "#19323F", Accent = "#214B61", Separator = "#90B1BF", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") },
            ["Glacier glass · soft night"] = Default with { Background = "#203648", Toolbar = "#142538", Selection = "#30475D", TextColor = "#EFFAFF", Accent = "#CDEBFF", Separator = "#7998AF", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") },
            ["Glacier glass · early dawn"] = Default with { Background = "#92AFBF", Toolbar = "#B5D0DB", Selection = "#D4E7EF", TextColor = "#1B3042", Accent = "#23415B", Separator = "#879EAF", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") },
            ["Glacier glass · early dusk"] = Default with { Background = "#4C6B81", Toolbar = "#365367", Selection = "#294052", TextColor = "#F0FAFF", Accent = "#E2F4FF", Separator = "#91AFC2", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") },
            ["Botanical ink · soft daylight"] = Default with { Background = "#E8F1D9", Toolbar = "#F5FAEC", Selection = "#D6E5BD", TextColor = "#29351F", Accent = "#3C5425", Separator = "#A0B585", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") },
            ["Botanical ink · deep night"] = Default with { Background = "#0B170D", Toolbar = "#060F08", Selection = "#213422", TextColor = "#F1FFF0", Accent = "#BAF1BD", Separator = "#648A66", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") },
            ["Botanical ink · late dawn"] = Default with { Background = "#C9DDB7", Toolbar = "#E0EED4", Selection = "#F0F8E8", TextColor = "#28351E", Accent = "#384B25", Separator = "#9EAE88", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") },
            ["Botanical ink · late dusk"] = Default with { Background = "#3F5936", Toolbar = "#2E4328", Selection = "#22351D", TextColor = "#F7FFF1", Accent = "#D9F4C6", Separator = "#829C75", Typography = new WorkspaceTypography("Candara", "Book Antiqua", "Courier New", "Cambria", "Courier New") },
            ["Rosewood porcelain · brilliant daylight"] = Default with { Background = "#FFFCFE", Toolbar = "#FAE9EF", Selection = "#F3D9E4", TextColor = "#42242F", Accent = "#68354A", Separator = "#BD95A4", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") },
            ["Rosewood porcelain · soft night"] = Default with { Background = "#35202D", Toolbar = "#291623", Selection = "#4B3040", TextColor = "#FFF3FA", Accent = "#F6C6E5", Separator = "#926784", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") },
            ["Rosewood porcelain · late dawn"] = Default with { Background = "#E2C6D0", Toolbar = "#F2DBE3", Selection = "#FAEAF0", TextColor = "#382530", Accent = "#523141", Separator = "#A88498", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") },
            ["Rosewood porcelain · early dusk"] = Default with { Background = "#835E70", Toolbar = "#5C3D50", Selection = "#442D3B", TextColor = "#FFFAFF", Accent = "#FFE4F2", Separator = "#B28A9E", Typography = new WorkspaceTypography("Corbel", "Georgia", "Consolas", "Constantia", "Consolas") },
            ["Moss · soft daylight"] = Default with { Background = "#E9EFDA", Toolbar = "#F8F9EE", Selection = "#D9E3BA", TextColor = "#263418", Accent = "#3A531C", Separator = "#9AAC76", Typography = new WorkspaceTypography("Verdana", "Bitter", "Verdana", "Bitter", "IBM Plex Mono") },
            ["Moss · brilliant daylight"] = Default with { Background = "#FCFFF5", Toolbar = "#F0F5E1", Selection = "#E2ECCB", TextColor = "#253315", Accent = "#344D1B", Separator = "#ADBD92", Typography = new WorkspaceTypography("Verdana", "Bitter", "Verdana", "Bitter", "IBM Plex Mono") },
            ["Moss · deep night"] = Default with { Background = "#111509", Toolbar = "#090E05", Selection = "#28321A", TextColor = "#F3F8DD", Accent = "#D7ED99", Separator = "#68764D", Typography = new WorkspaceTypography("Verdana", "Bitter", "Verdana", "Bitter", "IBM Plex Mono") },
            ["Moss · early dawn"] = Default with { Background = "#A4AE86", Toolbar = "#C3CEAA", Selection = "#E1E7CB", TextColor = "#222D16", Accent = "#293A12", Separator = "#879467", Typography = new WorkspaceTypography("Verdana", "Bitter", "Verdana", "Bitter", "IBM Plex Mono") },
            ["Moss · late dawn"] = Default with { Background = "#D1D9B6", Toolbar = "#E4EBCF", Selection = "#F0F3E3", TextColor = "#2A361D", Accent = "#415B24", Separator = "#A0AD82", Typography = new WorkspaceTypography("Verdana", "Bitter", "Verdana", "Bitter", "IBM Plex Mono") },
            ["Moss · late dusk"] = Default with { Background = "#4A542F", Toolbar = "#35401F", Selection = "#263015", TextColor = "#F4F9E1", Accent = "#E8F6B9", Separator = "#8E9F68", Typography = new WorkspaceTypography("Verdana", "Bitter", "Verdana", "Bitter", "IBM Plex Mono") },
            ["Moss · early dusk"] = Default with { Background = "#647247", Toolbar = "#47532D", Selection = "#343C22", TextColor = "#FFFFF0", Accent = "#F5FBD5", Separator = "#A9B587", Typography = new WorkspaceTypography("Verdana", "Bitter", "Verdana", "Bitter", "IBM Plex Mono") },
            ["Sepia · soft daylight"] = Default with { Background = "#F0E8D8", Toolbar = "#FCF5E7", Selection = "#E6D6B8", TextColor = "#372719", Accent = "#63451F", Separator = "#B39A75", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Georgia", "Baskerville", "Courier New") },
            ["Sepia · brilliant daylight"] = Default with { Background = "#FFFDF7", Toolbar = "#F4EDDB", Selection = "#EADCC2", TextColor = "#342719", Accent = "#62421D", Separator = "#C1AA88", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Georgia", "Baskerville", "Courier New") },
            ["Sepia · deep night"] = Default with { Background = "#160F09", Toolbar = "#0E0905", Selection = "#312418", TextColor = "#FFF3DA", Accent = "#FFE0A6", Separator = "#937B58", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Georgia", "Baskerville", "Courier New") },
            ["Sepia · early dawn"] = Default with { Background = "#B5A184", Toolbar = "#CFBBA0", Selection = "#E7D7BC", TextColor = "#302215", Accent = "#412C14", Separator = "#A38A6A", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Georgia", "Baskerville", "Courier New") },
            ["Sepia · late dawn"] = Default with { Background = "#DCCAB0", Toolbar = "#F1E1C7", Selection = "#F9EEDB", TextColor = "#352719", Accent = "#62451F", Separator = "#BAA181", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Georgia", "Baskerville", "Courier New") },
            ["Sepia · late dusk"] = Default with { Background = "#5D4D35", Toolbar = "#443622", Selection = "#322718", TextColor = "#FFF6E5", Accent = "#FFEBC2", Separator = "#A28C68", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Georgia", "Baskerville", "Courier New") },
            ["Sepia · early dusk"] = Default with { Background = "#7D6650", Toolbar = "#5B4937", Selection = "#443628", TextColor = "#FFFFF5", Accent = "#FFF4D5", Separator = "#BCA68A", Typography = new WorkspaceTypography("Aptos", "Baskerville", "Georgia", "Baskerville", "Courier New") },
            ["Ember · soft daylight"] = Default with { Background = "#F5E6DE", Toolbar = "#FDF3EA", Selection = "#EDCFC0", TextColor = "#43291E", Accent = "#843A20", Separator = "#C6A18B", Typography = new WorkspaceTypography("Trebuchet MS", "Oswald", "Fira Mono", "Trebuchet MS", "Fira Code") },
            ["Ember · brilliant daylight"] = Default with { Background = "#FFFDFB", Toolbar = "#FCEDE5", Selection = "#F7DCD0", TextColor = "#43271F", Accent = "#823B20", Separator = "#D5B29D", Typography = new WorkspaceTypography("Trebuchet MS", "Oswald", "Fira Mono", "Trebuchet MS", "Fira Code") },
            ["Ember · deep night"] = Default with { Background = "#1B0D08", Toolbar = "#100704", Selection = "#351A10", TextColor = "#FFF5ED", Accent = "#FFD1B5", Separator = "#A16C50", Typography = new WorkspaceTypography("Trebuchet MS", "Oswald", "Fira Mono", "Trebuchet MS", "Fira Code") },
            ["Ember · early dawn"] = Default with { Background = "#BEA193", Toolbar = "#D4B7A7", Selection = "#ECD5C7", TextColor = "#41261C", Accent = "#59230F", Separator = "#AB8775", Typography = new WorkspaceTypography("Trebuchet MS", "Oswald", "Fira Mono", "Trebuchet MS", "Fira Code") },
            ["Ember · late dawn"] = Default with { Background = "#E1C5B8", Toolbar = "#F4DDD1", Selection = "#FCEDE3", TextColor = "#442A20", Accent = "#843B22", Separator = "#C0A08C", Typography = new WorkspaceTypography("Trebuchet MS", "Oswald", "Fira Mono", "Trebuchet MS", "Fira Code") },
            ["Ember · late dusk"] = Default with { Background = "#654A40", Toolbar = "#493129", Selection = "#34251D", TextColor = "#FFF7EC", Accent = "#FFE1CB", Separator = "#B18B75", Typography = new WorkspaceTypography("Trebuchet MS", "Oswald", "Fira Mono", "Trebuchet MS", "Fira Code") },
            ["Ember · early dusk"] = Default with { Background = "#825F51", Toolbar = "#5E4134", Selection = "#452F25", TextColor = "#FFFAF2", Accent = "#FFEDE0", Separator = "#C7A78F", Typography = new WorkspaceTypography("Trebuchet MS", "Oswald", "Fira Mono", "Trebuchet MS", "Fira Code") },
            ["Burgundy · soft daylight"] = Default with { Background = "#F4E4EB", Toolbar = "#FCF1F5", Selection = "#EAD1DF", TextColor = "#412137", Accent = "#752B51", Separator = "#C1A0B3", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Aptos", "Garamond", "Inconsolata") },
            ["Burgundy · brilliant daylight"] = Default with { Background = "#FFFCFE", Toolbar = "#F9EDF3", Selection = "#F0DCE9", TextColor = "#412337", Accent = "#752B53", Separator = "#D0AFC2", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Aptos", "Garamond", "Inconsolata") },
            ["Burgundy · deep night"] = Default with { Background = "#1A0A14", Toolbar = "#0F060C", Selection = "#361B2C", TextColor = "#FFF1F8", Accent = "#F7CBE3", Separator = "#A16B89", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Aptos", "Garamond", "Inconsolata") },
            ["Burgundy · early dawn"] = Default with { Background = "#BBA0B1", Toolbar = "#D6BACB", Selection = "#EBD3DF", TextColor = "#382033", Accent = "#59203F", Separator = "#A3899D", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Aptos", "Garamond", "Inconsolata") },
            ["Burgundy · late dawn"] = Default with { Background = "#E0C9D8", Toolbar = "#F0DFE8", Selection = "#FBEFF6", TextColor = "#412137", Accent = "#752B51", Separator = "#BAA0AF", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Aptos", "Garamond", "Inconsolata") },
            ["Burgundy · late dusk"] = Default with { Background = "#62465A", Toolbar = "#493342", Selection = "#332330", TextColor = "#FFF3FA", Accent = "#FFDFF0", Separator = "#A9819D", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Aptos", "Garamond", "Inconsolata") },
            ["Burgundy · early dusk"] = Default with { Background = "#825F76", Toolbar = "#5D4254", Selection = "#42303C", TextColor = "#FFFAFF", Accent = "#FFEEF7", Separator = "#C5A0B9", Typography = new WorkspaceTypography("Gill Sans MT", "Bodoni MT", "Aptos", "Garamond", "Inconsolata") },
            ["Lavender dusk · soft daylight"] = Default with { Background = "#EAE7F7", Toolbar = "#F7F5FE", Selection = "#DDD8EF", TextColor = "#302647", Accent = "#54437A", Separator = "#ACA3C9", Typography = new WorkspaceTypography("Nunito Sans", "Quicksand", "Fira Mono", "Nunito Sans", "Fira Code") },
            ["Lavender dusk · brilliant daylight"] = Default with { Background = "#FDFBFF", Toolbar = "#F1EDFA", Selection = "#E5DFF4", TextColor = "#302647", Accent = "#54437A", Separator = "#BDB4D4", Typography = new WorkspaceTypography("Nunito Sans", "Quicksand", "Fira Mono", "Nunito Sans", "Fira Code") },
            ["Lavender dusk · deep night"] = Default with { Background = "#110D20", Toolbar = "#090716", Selection = "#292039", TextColor = "#F7F0FF", Accent = "#E2D3FF", Separator = "#80749E", Typography = new WorkspaceTypography("Nunito Sans", "Quicksand", "Fira Mono", "Nunito Sans", "Fira Code") },
            ["Lavender dusk · early dawn"] = Default with { Background = "#A9A1C1", Toolbar = "#C5BAD8", Selection = "#E1D8EF", TextColor = "#302446", Accent = "#3B255A", Separator = "#9085AF", Typography = new WorkspaceTypography("Nunito Sans", "Quicksand", "Fira Mono", "Nunito Sans", "Fira Code") },
            ["Lavender dusk · late dawn"] = Default with { Background = "#D0CBE5", Toolbar = "#E5DFF3", Selection = "#F3EFFA", TextColor = "#322748", Accent = "#53417B", Separator = "#ABA2C5", Typography = new WorkspaceTypography("Nunito Sans", "Quicksand", "Fira Mono", "Nunito Sans", "Fira Code") },
            ["Lavender dusk · late dusk"] = Default with { Background = "#574B72", Toolbar = "#413552", Selection = "#2E253C", TextColor = "#F8F2FF", Accent = "#EFE1FF", Separator = "#9F8CB7", Typography = new WorkspaceTypography("Nunito Sans", "Quicksand", "Fira Mono", "Nunito Sans", "Fira Code") },
            ["Lavender dusk · early dusk"] = Default with { Background = "#70638F", Toolbar = "#524566", Selection = "#3C304E", TextColor = "#FFFAFC", Accent = "#FFF2FF", Separator = "#B7A8D4", Typography = new WorkspaceTypography("Nunito Sans", "Quicksand", "Fira Mono", "Nunito Sans", "Fira Code") },
            ["Graphite gold · soft daylight"] = Default with { Background = "#EFECE0", Toolbar = "#F9F6E9", Selection = "#E2DCC7", TextColor = "#332B1D", Accent = "#695015", Separator = "#B8AA7B", Typography = new WorkspaceTypography("Arial", "Copperplate Gothic Light", "Consolas", "Century Schoolbook", "Consolas") },
            ["Graphite gold · brilliant daylight"] = Default with { Background = "#FFFDF5", Toolbar = "#F7F0DB", Selection = "#E9DFC0", TextColor = "#33291B", Accent = "#654C14", Separator = "#C8B784", Typography = new WorkspaceTypography("Arial", "Copperplate Gothic Light", "Consolas", "Century Schoolbook", "Consolas") },
            ["Graphite gold · deep night"] = Default with { Background = "#14110A", Toolbar = "#090804", Selection = "#2F2815", TextColor = "#FFF7DF", Accent = "#FCE49C", Separator = "#8B7950", Typography = new WorkspaceTypography("Arial", "Copperplate Gothic Light", "Consolas", "Century Schoolbook", "Consolas") },
            ["Graphite gold · early dawn"] = Default with { Background = "#ABA28B", Toolbar = "#C9BFA5", Selection = "#E5DCC2", TextColor = "#282318", Accent = "#382D12", Separator = "#938561", Typography = new WorkspaceTypography("Arial", "Copperplate Gothic Light", "Consolas", "Century Schoolbook", "Consolas") },
            ["Graphite gold · late dawn"] = Default with { Background = "#D5CAB0", Toolbar = "#E9DFC6", Selection = "#F6F0DA", TextColor = "#33291B", Accent = "#624B1C", Separator = "#B0A17A", Typography = new WorkspaceTypography("Arial", "Copperplate Gothic Light", "Consolas", "Century Schoolbook", "Consolas") },
            ["Graphite gold · late dusk"] = Default with { Background = "#58513A", Toolbar = "#403B28", Selection = "#30291C", TextColor = "#FFF8E8", Accent = "#FFE9AB", Separator = "#9F9067", Typography = new WorkspaceTypography("Arial", "Copperplate Gothic Light", "Consolas", "Century Schoolbook", "Consolas") },
            ["Graphite gold · early dusk"] = Default with { Background = "#70674C", Toolbar = "#514933", Selection = "#3B3425", TextColor = "#FFFFF1", Accent = "#FFF6CE", Separator = "#B9AC83", Typography = new WorkspaceTypography("Arial", "Copperplate Gothic Light", "Consolas", "Century Schoolbook", "Consolas") },
            ["Ink · soft daylight"] = Default with { Background = "#E7E8F0", Toolbar = "#F5F5FA", Selection = "#DADCE8", TextColor = "#292B40", Accent = "#3F416A", Separator = "#9DA2BF", Typography = new WorkspaceTypography("Inter", "IBM Plex Sans", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["Ink · brilliant daylight"] = Default with { Background = "#FCFCFF", Toolbar = "#F0F0F7", Selection = "#E4E4F0", TextColor = "#24263A", Accent = "#414268", Separator = "#B3B4CC", Typography = new WorkspaceTypography("Inter", "IBM Plex Sans", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["Ink · soft night"] = Default with { Background = "#252638", Toolbar = "#191B2A", Selection = "#383B51", TextColor = "#F3F2FF", Accent = "#DCDFFF", Separator = "#737997", Typography = new WorkspaceTypography("Inter", "IBM Plex Sans", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["Ink · early dawn"] = Default with { Background = "#A6A8BC", Toolbar = "#C3C6D8", Selection = "#DDE0EF", TextColor = "#26263D", Accent = "#37365D", Separator = "#8E94AC", Typography = new WorkspaceTypography("Inter", "IBM Plex Sans", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["Ink · late dawn"] = Default with { Background = "#CDCFDF", Toolbar = "#E2E4F0", Selection = "#F0F1F8", TextColor = "#282A40", Accent = "#41436D", Separator = "#A6A9C2", Typography = new WorkspaceTypography("Inter", "IBM Plex Sans", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["Ink · late dusk"] = Default with { Background = "#494F66", Toolbar = "#343A4E", Selection = "#242A3A", TextColor = "#F6F7FF", Accent = "#DDE4FF", Separator = "#8892B1", Typography = new WorkspaceTypography("Inter", "IBM Plex Sans", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["Ink · early dusk"] = Default with { Background = "#626C86", Toolbar = "#464F67", Selection = "#30394D", TextColor = "#FFFFFF", Accent = "#F1F4FF", Separator = "#A4ADC7", Typography = new WorkspaceTypography("Inter", "IBM Plex Sans", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["Pewter · soft daylight"] = Default with { Background = "#E9EDF0", Toolbar = "#F6F8FA", Selection = "#DDE3E9", TextColor = "#27333B", Accent = "#355062", Separator = "#A0B1BF", Typography = new WorkspaceTypography("Tahoma", "Aptos Display", "Cascadia Mono", "Tahoma", "Cascadia Code") },
            ["Pewter · brilliant daylight"] = Default with { Background = "#FCFEFF", Toolbar = "#EFF4F8", Selection = "#E3EAF1", TextColor = "#23323B", Accent = "#355062", Separator = "#B0C0CE", Typography = new WorkspaceTypography("Tahoma", "Aptos Display", "Cascadia Mono", "Tahoma", "Cascadia Code") },
            ["Pewter · deep night"] = Default with { Background = "#10151A", Toolbar = "#080B10", Selection = "#29333D", TextColor = "#F3F8FC", Accent = "#CDE5F7", Separator = "#6F879A", Typography = new WorkspaceTypography("Tahoma", "Aptos Display", "Cascadia Mono", "Tahoma", "Cascadia Code") },
            ["Pewter · early dawn"] = Default with { Background = "#A3ADB6", Toolbar = "#C1CCD3", Selection = "#DDE5EB", TextColor = "#25313C", Accent = "#233A4A", Separator = "#8A9BA7", Typography = new WorkspaceTypography("Tahoma", "Aptos Display", "Cascadia Mono", "Tahoma", "Cascadia Code") },
            ["Pewter · late dawn"] = Default with { Background = "#CDD7DF", Toolbar = "#E3EBF1", Selection = "#F1F5F8", TextColor = "#293740", Accent = "#38566C", Separator = "#A4B2BF", Typography = new WorkspaceTypography("Tahoma", "Aptos Display", "Cascadia Mono", "Tahoma", "Cascadia Code") },
            ["Pewter · late dusk"] = Default with { Background = "#4A5561", Toolbar = "#353F4A", Selection = "#252E38", TextColor = "#F7FAFF", Accent = "#D9EBF8", Separator = "#8497A8", Typography = new WorkspaceTypography("Tahoma", "Aptos Display", "Cascadia Mono", "Tahoma", "Cascadia Code") },
            ["Pewter · early dusk"] = Default with { Background = "#606E7B", Toolbar = "#465361", Selection = "#313D49", TextColor = "#FFFFFF", Accent = "#F0F8FF", Separator = "#A9B8C5", Typography = new WorkspaceTypography("Tahoma", "Aptos Display", "Cascadia Mono", "Tahoma", "Cascadia Code") },
            ["Carbon mint · soft daylight"] = Default with { Background = "#E4F0EB", Toolbar = "#F4FAF7", Selection = "#D4E7DF", TextColor = "#1F3932", Accent = "#265B49", Separator = "#91B8A9", Typography = new WorkspaceTypography("DM Sans", "Space Grotesk", "Space Mono", "DM Sans", "Space Mono") },
            ["Carbon mint · brilliant daylight"] = Default with { Background = "#F9FFFC", Toolbar = "#E9F7F0", Selection = "#D9EEE4", TextColor = "#203C34", Accent = "#245746", Separator = "#A4C8BB", Typography = new WorkspaceTypography("DM Sans", "Space Grotesk", "Space Mono", "DM Sans", "Space Mono") },
            ["Carbon mint · soft night"] = Default with { Background = "#253D37", Toolbar = "#142A26", Selection = "#354F45", TextColor = "#EFFDF5", Accent = "#BFF5DD", Separator = "#638F7E", Typography = new WorkspaceTypography("DM Sans", "Space Grotesk", "Space Mono", "DM Sans", "Space Mono") },
            ["Carbon mint · early dawn"] = Default with { Background = "#98B3A7", Toolbar = "#B8D0C3", Selection = "#D4E7DC", TextColor = "#1C342C", Accent = "#234738", Separator = "#7A9D8E", Typography = new WorkspaceTypography("DM Sans", "Space Grotesk", "Space Mono", "DM Sans", "Space Mono") },
            ["Carbon mint · late dawn"] = Default with { Background = "#C1DBCD", Toolbar = "#D9ECE2", Selection = "#F0F8F4", TextColor = "#21392F", Accent = "#285B47", Separator = "#93B6A5", Typography = new WorkspaceTypography("DM Sans", "Space Grotesk", "Space Mono", "DM Sans", "Space Mono") },
            ["Carbon mint · late dusk"] = Default with { Background = "#405B51", Toolbar = "#2D443C", Selection = "#1F332C", TextColor = "#F3FDF8", Accent = "#D7F9E9", Separator = "#80A696", Typography = new WorkspaceTypography("DM Sans", "Space Grotesk", "Space Mono", "DM Sans", "Space Mono") },
            ["Carbon mint · early dusk"] = Default with { Background = "#557369", Toolbar = "#3C534A", Selection = "#293D36", TextColor = "#FFFFFF", Accent = "#E7FFF4", Separator = "#97BBAE", Typography = new WorkspaceTypography("DM Sans", "Space Grotesk", "Space Mono", "DM Sans", "Space Mono") },
            ["Glacier · soft daylight"] = Default with { Background = "#E3F0F8", Toolbar = "#F3FAFE", Selection = "#D3E5F1", TextColor = "#20394C", Accent = "#265A7B", Separator = "#8EADC3", Typography = new WorkspaceTypography("Calibri", "Exo 2", "Ubuntu Mono", "Calibri", "Ubuntu Mono") },
            ["Glacier · brilliant daylight"] = Default with { Background = "#FCFEFF", Toolbar = "#E9F4FC", Selection = "#DCECF7", TextColor = "#21394D", Accent = "#265A7B", Separator = "#A4C3D6", Typography = new WorkspaceTypography("Calibri", "Exo 2", "Ubuntu Mono", "Calibri", "Ubuntu Mono") },
            ["Glacier · deep night"] = Default with { Background = "#08141E", Toolbar = "#040B13", Selection = "#203345", TextColor = "#F0F9FF", Accent = "#C6E7FF", Separator = "#688BA7", Typography = new WorkspaceTypography("Calibri", "Exo 2", "Ubuntu Mono", "Calibri", "Ubuntu Mono") },
            ["Glacier · early dawn"] = Default with { Background = "#96AFC3", Toolbar = "#B7CDE0", Selection = "#D4E6F3", TextColor = "#1B3042", Accent = "#19394E", Separator = "#7E9DB5", Typography = new WorkspaceTypography("Calibri", "Exo 2", "Ubuntu Mono", "Calibri", "Ubuntu Mono") },
            ["Glacier · late dawn"] = Default with { Background = "#C3D9E9", Toolbar = "#DCECF6", Selection = "#EDF7FD", TextColor = "#20374A", Accent = "#285674", Separator = "#97B3CA", Typography = new WorkspaceTypography("Calibri", "Exo 2", "Ubuntu Mono", "Calibri", "Ubuntu Mono") },
            ["Glacier · late dusk"] = Default with { Background = "#40546B", Toolbar = "#2C3C51", Selection = "#202C3C", TextColor = "#F1FAFF", Accent = "#D2EDFF", Separator = "#7C9FBB", Typography = new WorkspaceTypography("Calibri", "Exo 2", "Ubuntu Mono", "Calibri", "Ubuntu Mono") },
            ["Glacier · early dusk"] = Default with { Background = "#55728C", Toolbar = "#3B5268", Selection = "#2A3C4E", TextColor = "#FFFFFF", Accent = "#EDF8FF", Separator = "#A0BBD0", Typography = new WorkspaceTypography("Calibri", "Exo 2", "Ubuntu Mono", "Calibri", "Ubuntu Mono") },
            ["Cobalt · soft daylight"] = Default with { Background = "#E7ECFA", Toolbar = "#F5F7FF", Selection = "#D5DFF6", TextColor = "#252B4C", Accent = "#304B87", Separator = "#93A7D1", Typography = new WorkspaceTypography("Roboto", "Rajdhani", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Cobalt · brilliant daylight"] = Default with { Background = "#FCFDFF", Toolbar = "#EDF1FD", Selection = "#E2E9FA", TextColor = "#212A49", Accent = "#304A85", Separator = "#A9B7DE", Typography = new WorkspaceTypography("Roboto", "Rajdhani", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Cobalt · deep night"] = Default with { Background = "#0B1024", Toolbar = "#050817", Selection = "#1D2A4B", TextColor = "#F0F5FF", Accent = "#C7D8FF", Separator = "#6E86BA", Typography = new WorkspaceTypography("Roboto", "Rajdhani", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Cobalt · early dawn"] = Default with { Background = "#9CAACC", Toolbar = "#B9C7E4", Selection = "#D7E0F4", TextColor = "#212D4D", Accent = "#233460", Separator = "#8293BB", Typography = new WorkspaceTypography("Roboto", "Rajdhani", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Cobalt · late dawn"] = Default with { Background = "#C5D4ED", Toolbar = "#DDE7F9", Selection = "#EFF4FF", TextColor = "#24314E", Accent = "#354F85", Separator = "#97ACD5", Typography = new WorkspaceTypography("Roboto", "Rajdhani", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Cobalt · late dusk"] = Default with { Background = "#454F76", Toolbar = "#30395D", Selection = "#202841", TextColor = "#F5F7FF", Accent = "#DBE7FF", Separator = "#8599C6", Typography = new WorkspaceTypography("Roboto", "Rajdhani", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Cobalt · early dusk"] = Default with { Background = "#5D6790", Toolbar = "#414A6B", Selection = "#2E3550", TextColor = "#FFFFFF", Accent = "#F1F5FF", Separator = "#A6B4DB", Typography = new WorkspaceTypography("Roboto", "Rajdhani", "Roboto Mono", "Roboto", "Roboto Mono") },
            ["Storm · soft daylight"] = Default with { Background = "#E8EAF3", Toolbar = "#F5F7FC", Selection = "#DAE0ED", TextColor = "#26344B", Accent = "#385679", Separator = "#A0AEC6", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") },
            ["Storm · brilliant daylight"] = Default with { Background = "#FDFDFF", Toolbar = "#F0F3FA", Selection = "#E4E9F5", TextColor = "#27344A", Accent = "#385679", Separator = "#B2BED3", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") },
            ["Storm · deep night"] = Default with { Background = "#0E1420", Toolbar = "#080D16", Selection = "#26334A", TextColor = "#F1F6FF", Accent = "#C7DFF9", Separator = "#7386A6", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") },
            ["Storm · early dawn"] = Default with { Background = "#9EA8BD", Toolbar = "#BFC9DA", Selection = "#DCE3EF", TextColor = "#233047", Accent = "#26374F", Separator = "#889AB5", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") },
            ["Storm · late dawn"] = Default with { Background = "#CCD5E5", Toolbar = "#E1E8F4", Selection = "#F2F5FA", TextColor = "#29374D", Accent = "#395777", Separator = "#A4B3CC", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") },
            ["Storm · late dusk"] = Default with { Background = "#48566D", Toolbar = "#344155", Selection = "#242E40", TextColor = "#F4F8FF", Accent = "#DDEBFF", Separator = "#8D9FBA", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") },
            ["Storm · early dusk"] = Default with { Background = "#606F87", Toolbar = "#435269", Selection = "#303C50", TextColor = "#FFFFFF", Accent = "#EDF5FF", Separator = "#A9B9D1", Typography = new WorkspaceTypography("Source Sans 3", "Barlow", "Source Code Pro", "Source Sans 3", "Source Code Pro") },
            ["Aurora · soft daylight"] = Default with { Background = "#E5F1F1", Toolbar = "#F3FAFA", Selection = "#D0E6E7", TextColor = "#203B43", Accent = "#22575B", Separator = "#8DB6B7", Typography = new WorkspaceTypography("Nunito", "Manrope", "Cascadia Mono", "Nunito", "Cascadia Code") },
            ["Aurora · brilliant daylight"] = Default with { Background = "#F9FFFF", Toolbar = "#EAF7F7", Selection = "#D9EFED", TextColor = "#173B42", Accent = "#25585C", Separator = "#A4C9CA", Typography = new WorkspaceTypography("Nunito", "Manrope", "Cascadia Mono", "Nunito", "Cascadia Code") },
            ["Aurora · deep night"] = Default with { Background = "#091219", Toolbar = "#040A11", Selection = "#21343F", TextColor = "#E8FBFA", Accent = "#B0F2DC", Separator = "#68969A", Typography = new WorkspaceTypography("Nunito", "Manrope", "Cascadia Mono", "Nunito", "Cascadia Code") },
            ["Aurora · early dawn"] = Default with { Background = "#91AFB5", Toolbar = "#B8D4D6", Selection = "#D9ECEA", TextColor = "#172E37", Accent = "#20414A", Separator = "#7C9EA4", Typography = new WorkspaceTypography("Nunito", "Manrope", "Cascadia Mono", "Nunito", "Cascadia Code") },
            ["Aurora · late dawn"] = Default with { Background = "#C0DADC", Toolbar = "#D9EDEB", Selection = "#EAF8F6", TextColor = "#203C41", Accent = "#285B60", Separator = "#98BCBA", Typography = new WorkspaceTypography("Nunito", "Manrope", "Cascadia Mono", "Nunito", "Cascadia Code") },
            ["Aurora · late dusk"] = Default with { Background = "#385761", Toolbar = "#293F49", Selection = "#1C3038", TextColor = "#F1FFFF", Accent = "#C6F7E8", Separator = "#7AABB0", Typography = new WorkspaceTypography("Nunito", "Manrope", "Cascadia Mono", "Nunito", "Cascadia Code") },
            ["Aurora · early dusk"] = Default with { Background = "#4E727B", Toolbar = "#38515C", Selection = "#233D46", TextColor = "#FFFFFF", Accent = "#E0FFF0", Separator = "#A0C1C1", Typography = new WorkspaceTypography("Nunito", "Manrope", "Cascadia Mono", "Nunito", "Cascadia Code") },
            ["Pine · soft daylight"] = Default with { Background = "#E6EEDF", Toolbar = "#F5F9EF", Selection = "#D3E2C9", TextColor = "#283A27", Accent = "#36582B", Separator = "#97B18C", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya", "Aptos", "Alegreya", "Fira Code") },
            ["Pine · brilliant daylight"] = Default with { Background = "#FAFFF8", Toolbar = "#EDF6E8", Selection = "#DFEDD5", TextColor = "#223620", Accent = "#31572C", Separator = "#ABC49F", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya", "Aptos", "Alegreya", "Fira Code") },
            ["Pine · deep night"] = Default with { Background = "#0B140A", Toolbar = "#050C05", Selection = "#233628", TextColor = "#EDF9E6", Accent = "#C6EFB5", Separator = "#688761", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya", "Aptos", "Alegreya", "Fira Code") },
            ["Pine · early dawn"] = Default with { Background = "#9AAD91", Toolbar = "#BCD0AF", Selection = "#DFEAD3", TextColor = "#203220", Accent = "#293F24", Separator = "#829B77", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya", "Aptos", "Alegreya", "Fira Code") },
            ["Pine · late dawn"] = Default with { Background = "#C7D9BC", Toolbar = "#E0ECD5", Selection = "#F0F7E9", TextColor = "#243921", Accent = "#365A2A", Separator = "#99B08F", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya", "Aptos", "Alegreya", "Fira Code") },
            ["Pine · late dusk"] = Default with { Background = "#40583C", Toolbar = "#2C4028", Selection = "#22341E", TextColor = "#F4FFED", Accent = "#D7F5BE", Separator = "#829B71", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya", "Aptos", "Alegreya", "Fira Code") },
            ["Pine · early dusk"] = Default with { Background = "#57724F", Toolbar = "#3B5236", Selection = "#293F28", TextColor = "#FFFFF6", Accent = "#F0FFDF", Separator = "#A3BB96", Typography = new WorkspaceTypography("Trebuchet MS", "Alegreya", "Aptos", "Alegreya", "Fira Code") },
            ["Fern · soft daylight"] = Default with { Background = "#E9EFDF", Toolbar = "#F9F9EF", Selection = "#D8E5C7", TextColor = "#2C3921", Accent = "#3E5D28", Separator = "#A0B08B", Typography = new WorkspaceTypography("Candara", "Fraunces", "Candara", "Literata", "Inconsolata") },
            ["Fern · brilliant daylight"] = Default with { Background = "#FEFFF9", Toolbar = "#ECF5E5", Selection = "#E2EBD3", TextColor = "#25361F", Accent = "#345828", Separator = "#ADBF9D", Typography = new WorkspaceTypography("Candara", "Fraunces", "Candara", "Literata", "Inconsolata") },
            ["Fern · deep night"] = Default with { Background = "#0E130A", Toolbar = "#080D04", Selection = "#263622", TextColor = "#F0FAE4", Accent = "#D8EEB1", Separator = "#758C5E", Typography = new WorkspaceTypography("Candara", "Fraunces", "Candara", "Literata", "Inconsolata") },
            ["Fern · early dawn"] = Default with { Background = "#A2B391", Toolbar = "#C0D0AE", Selection = "#E3EACF", TextColor = "#24301B", Accent = "#2D431D", Separator = "#8EA079", Typography = new WorkspaceTypography("Candara", "Fraunces", "Candara", "Literata", "Inconsolata") },
            ["Fern · late dawn"] = Default with { Background = "#CCD8BA", Toolbar = "#E2E9D3", Selection = "#F1F5E7", TextColor = "#263721", Accent = "#425B29", Separator = "#A1B08A", Typography = new WorkspaceTypography("Candara", "Fraunces", "Candara", "Literata", "Inconsolata") },
            ["Fern · late dusk"] = Default with { Background = "#46553B", Toolbar = "#34412A", Selection = "#25321E", TextColor = "#F6FCEC", Accent = "#E3F5C8", Separator = "#889F76", Typography = new WorkspaceTypography("Candara", "Fraunces", "Candara", "Literata", "Inconsolata") },
            ["Fern · early dusk"] = Default with { Background = "#5C7350", Toolbar = "#415339", Selection = "#2C4027", TextColor = "#FFFFF8", Accent = "#F3FFE1", Separator = "#A4B995", Typography = new WorkspaceTypography("Candara", "Fraunces", "Candara", "Literata", "Inconsolata") },
            ["Sage · soft daylight"] = Default with { Background = "#E9EFE9", Toolbar = "#F6FAF5", Selection = "#D6E4D9", TextColor = "#293931", Accent = "#405C47", Separator = "#9CAEA1", Typography = new WorkspaceTypography("Lato", "Libre Baskerville", "Source Sans 3", "Libre Baskerville", "Source Code Pro") },
            ["Sage · brilliant daylight"] = Default with { Background = "#FCFFFC", Toolbar = "#EFF5EE", Selection = "#E1EBE1", TextColor = "#27382E", Accent = "#3C5842", Separator = "#B0C2AF", Typography = new WorkspaceTypography("Lato", "Libre Baskerville", "Source Sans 3", "Libre Baskerville", "Source Code Pro") },
            ["Sage · deep night"] = Default with { Background = "#10140F", Toolbar = "#080E0A", Selection = "#28342D", TextColor = "#F0F8EE", Accent = "#D2EACB", Separator = "#718A78", Typography = new WorkspaceTypography("Lato", "Libre Baskerville", "Source Sans 3", "Libre Baskerville", "Source Code Pro") },
            ["Sage · early dawn"] = Default with { Background = "#A3B1A5", Toolbar = "#C3CEC0", Selection = "#DFE9DC", TextColor = "#26362C", Accent = "#24372B", Separator = "#8B9D8F", Typography = new WorkspaceTypography("Lato", "Libre Baskerville", "Source Sans 3", "Libre Baskerville", "Source Code Pro") },
            ["Sage · late dawn"] = Default with { Background = "#CBD9CD", Toolbar = "#E2ECE0", Selection = "#F0F7EF", TextColor = "#283B30", Accent = "#3D5D46", Separator = "#A3B5A5", Typography = new WorkspaceTypography("Lato", "Libre Baskerville", "Source Sans 3", "Libre Baskerville", "Source Code Pro") },
            ["Sage · late dusk"] = Default with { Background = "#47554E", Toolbar = "#34413A", Selection = "#26332B", TextColor = "#F6FFF4", Accent = "#E4F5DD", Separator = "#859E90", Typography = new WorkspaceTypography("Lato", "Libre Baskerville", "Source Sans 3", "Libre Baskerville", "Source Code Pro") },
            ["Sage · early dusk"] = Default with { Background = "#5D7265", Toolbar = "#415448", Selection = "#2E4037", TextColor = "#FFFFFF", Accent = "#F1FFF0", Separator = "#A8BBAF", Typography = new WorkspaceTypography("Lato", "Libre Baskerville", "Source Sans 3", "Libre Baskerville", "Source Code Pro") },
            ["Cedar · soft daylight"] = Default with { Background = "#F0E5D9", Toolbar = "#FCF3E7", Selection = "#E8D4BC", TextColor = "#3D2D20", Accent = "#704527", Separator = "#BBA187", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Calibri", "Bookman Old Style", "Courier Prime") },
            ["Cedar · brilliant daylight"] = Default with { Background = "#FFFDF7", Toolbar = "#F7ECDB", Selection = "#F0DEC8", TextColor = "#3C2A1C", Accent = "#6C4328", Separator = "#CBB298", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Calibri", "Bookman Old Style", "Courier Prime") },
            ["Cedar · deep night"] = Default with { Background = "#180F08", Toolbar = "#0D0804", Selection = "#352719", TextColor = "#FFF4E4", Accent = "#FFE0BD", Separator = "#9E7959", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Calibri", "Bookman Old Style", "Courier Prime") },
            ["Cedar · early dawn"] = Default with { Background = "#B9A28A", Toolbar = "#D3BDA3", Selection = "#E8D6BF", TextColor = "#38271A", Accent = "#50321B", Separator = "#A88E72", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Calibri", "Bookman Old Style", "Courier Prime") },
            ["Cedar · late dawn"] = Default with { Background = "#DFCBB4", Toolbar = "#F1E1CC", Selection = "#FBF0DF", TextColor = "#3C2A1C", Accent = "#6B4629", Separator = "#BCA58A", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Calibri", "Bookman Old Style", "Courier Prime") },
            ["Cedar · late dusk"] = Default with { Background = "#634B39", Toolbar = "#493526", Selection = "#342719", TextColor = "#FFF7E9", Accent = "#FFE4C6", Separator = "#AF9075", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Calibri", "Bookman Old Style", "Courier Prime") },
            ["Cedar · early dusk"] = Default with { Background = "#82644E", Toolbar = "#5D4434", Selection = "#423022", TextColor = "#FFFFF4", Accent = "#FFF2DD", Separator = "#C5A98E", Typography = new WorkspaceTypography("Gill Sans MT", "Bookman Old Style", "Calibri", "Bookman Old Style", "Courier Prime") },
            ["Amber · soft daylight"] = Default with { Background = "#F3ECD9", Toolbar = "#FDF7E7", Selection = "#EADDB6", TextColor = "#3A2D15", Accent = "#745314", Separator = "#C1AD75", Typography = new WorkspaceTypography("Franklin Gothic Book", "Rockwell", "Consolas", "Charter", "Courier Prime") },
            ["Amber · brilliant daylight"] = Default with { Background = "#FFFDF5", Toolbar = "#F9F1D9", Selection = "#F0E3BD", TextColor = "#3D2D15", Accent = "#735317", Separator = "#CDBA8B", Typography = new WorkspaceTypography("Franklin Gothic Book", "Rockwell", "Consolas", "Charter", "Courier Prime") },
            ["Amber · deep night"] = Default with { Background = "#170F05", Toolbar = "#0D0802", Selection = "#322715", TextColor = "#FFF4D9", Accent = "#FFE1A2", Separator = "#9E814B", Typography = new WorkspaceTypography("Franklin Gothic Book", "Rockwell", "Consolas", "Charter", "Courier Prime") },
            ["Amber · early dawn"] = Default with { Background = "#B6A479", Toolbar = "#D4C39A", Selection = "#E8DDBD", TextColor = "#342910", Accent = "#49360F", Separator = "#A69262", Typography = new WorkspaceTypography("Franklin Gothic Book", "Rockwell", "Consolas", "Charter", "Courier Prime") },
            ["Amber · late dawn"] = Default with { Background = "#DCCDA8", Toolbar = "#EDE2C5", Selection = "#FAF3DC", TextColor = "#3D3015", Accent = "#6B5019", Separator = "#B8A675", Typography = new WorkspaceTypography("Franklin Gothic Book", "Rockwell", "Consolas", "Charter", "Courier Prime") },
            ["Amber · late dusk"] = Default with { Background = "#594D35", Toolbar = "#423721", Selection = "#302714", TextColor = "#FFF9E7", Accent = "#FFE7AF", Separator = "#AA9266", Typography = new WorkspaceTypography("Franklin Gothic Book", "Rockwell", "Consolas", "Charter", "Courier Prime") },
            ["Amber · early dusk"] = Default with { Background = "#79694A", Toolbar = "#544831", Selection = "#3F341E", TextColor = "#FFFFF2", Accent = "#FFF5D3", Separator = "#C0AE87", Typography = new WorkspaceTypography("Franklin Gothic Book", "Rockwell", "Consolas", "Charter", "Courier Prime") },
            ["Terracotta · soft daylight"] = Default with { Background = "#F3E5DF", Toolbar = "#FDF3EB", Selection = "#EBCFC4", TextColor = "#45291F", Accent = "#873F27", Separator = "#C3A08C", Typography = new WorkspaceTypography("Ubuntu", "Lora", "Ubuntu Mono", "Lora", "Ubuntu Mono") },
            ["Terracotta · brilliant daylight"] = Default with { Background = "#FFFCF9", Toolbar = "#F9EEE5", Selection = "#F5DED3", TextColor = "#43281E", Accent = "#803E28", Separator = "#D5B4A5", Typography = new WorkspaceTypography("Ubuntu", "Lora", "Ubuntu Mono", "Lora", "Ubuntu Mono") },
            ["Terracotta · deep night"] = Default with { Background = "#1B0C08", Toolbar = "#110704", Selection = "#381C13", TextColor = "#FFF2E9", Accent = "#FFD9C7", Separator = "#A37057", Typography = new WorkspaceTypography("Ubuntu", "Lora", "Ubuntu Mono", "Lora", "Ubuntu Mono") },
            ["Terracotta · early dawn"] = Default with { Background = "#C0A295", Toolbar = "#D7BAAE", Selection = "#EED9CF", TextColor = "#41261C", Accent = "#592917", Separator = "#AE8A7B", Typography = new WorkspaceTypography("Ubuntu", "Lora", "Ubuntu Mono", "Lora", "Ubuntu Mono") },
            ["Terracotta · late dawn"] = Default with { Background = "#E1C6BA", Toolbar = "#F4DDD3", Selection = "#FDF0E9", TextColor = "#452C20", Accent = "#813F29", Separator = "#C4A293", Typography = new WorkspaceTypography("Ubuntu", "Lora", "Ubuntu Mono", "Lora", "Ubuntu Mono") },
            ["Terracotta · late dusk"] = Default with { Background = "#65493E", Toolbar = "#4D3228", Selection = "#35251B", TextColor = "#FFF7EF", Accent = "#FFE4D5", Separator = "#B68D7B", Typography = new WorkspaceTypography("Ubuntu", "Lora", "Ubuntu Mono", "Lora", "Ubuntu Mono") },
            ["Terracotta · early dusk"] = Default with { Background = "#855E50", Toolbar = "#5F4236", Selection = "#443025", TextColor = "#FFFBF4", Accent = "#FFEFE3", Separator = "#C9A999", Typography = new WorkspaceTypography("Ubuntu", "Lora", "Ubuntu Mono", "Lora", "Ubuntu Mono") },
            ["Mulberry · soft daylight"] = Default with { Background = "#F0E6F2", Toolbar = "#FBF2FD", Selection = "#E6D5EB", TextColor = "#3C2645", Accent = "#70437D", Separator = "#BBA0C4", Typography = new WorkspaceTypography("Aptos", "Playfair Display", "Aptos", "Crimson Pro", "JetBrains Mono") },
            ["Mulberry · brilliant daylight"] = Default with { Background = "#FFFBFF", Toolbar = "#F7EDF9", Selection = "#EEDFF3", TextColor = "#3B2345", Accent = "#6D3F7C", Separator = "#CCADD3", Typography = new WorkspaceTypography("Aptos", "Playfair Display", "Aptos", "Crimson Pro", "JetBrains Mono") },
            ["Mulberry · deep night"] = Default with { Background = "#160B1D", Toolbar = "#0D0612", Selection = "#2F1C39", TextColor = "#FFF2FF", Accent = "#E9C7FF", Separator = "#8D70A0", Typography = new WorkspaceTypography("Aptos", "Playfair Display", "Aptos", "Crimson Pro", "JetBrains Mono") },
            ["Mulberry · early dawn"] = Default with { Background = "#B1A0BE", Toolbar = "#C9B8D5", Selection = "#E5D5EC", TextColor = "#34243F", Accent = "#482956", Separator = "#9A86AA", Typography = new WorkspaceTypography("Aptos", "Playfair Display", "Aptos", "Crimson Pro", "JetBrains Mono") },
            ["Mulberry · late dawn"] = Default with { Background = "#DCCCE5", Toolbar = "#EEE1F4", Selection = "#F9F0FC", TextColor = "#382543", Accent = "#70427F", Separator = "#B5A0C3", Typography = new WorkspaceTypography("Aptos", "Playfair Display", "Aptos", "Crimson Pro", "JetBrains Mono") },
            ["Mulberry · late dusk"] = Default with { Background = "#5C4A69", Toolbar = "#443550", Selection = "#30253C", TextColor = "#FFF4FF", Accent = "#F0DBFF", Separator = "#A58CB8", Typography = new WorkspaceTypography("Aptos", "Playfair Display", "Aptos", "Crimson Pro", "JetBrains Mono") },
            ["Mulberry · early dusk"] = Default with { Background = "#785F88", Toolbar = "#554165", Selection = "#3D2F49", TextColor = "#FFFAFF", Accent = "#FFF0FF", Separator = "#C2A9CD", Typography = new WorkspaceTypography("Aptos", "Playfair Display", "Aptos", "Crimson Pro", "JetBrains Mono") },
            ["Amethyst · soft daylight"] = Default with { Background = "#EAE7F5", Toolbar = "#F7F5FC", Selection = "#DED8ED", TextColor = "#332747", Accent = "#57447F", Separator = "#AAA0C8", Typography = new WorkspaceTypography("Poppins", "Cinzel", "Cascadia Mono", "Spectral", "Cascadia Code") },
            ["Amethyst · brilliant daylight"] = Default with { Background = "#FEFCFF", Toolbar = "#F2EEFA", Selection = "#E7E0F4", TextColor = "#302646", Accent = "#56427C", Separator = "#BEB2D6", Typography = new WorkspaceTypography("Poppins", "Cinzel", "Cascadia Mono", "Spectral", "Cascadia Code") },
            ["Amethyst · deep night"] = Default with { Background = "#100B20", Toolbar = "#090514", Selection = "#2C2342", TextColor = "#F8F2FF", Accent = "#E5D5FF", Separator = "#8273A4", Typography = new WorkspaceTypography("Poppins", "Cinzel", "Cascadia Mono", "Spectral", "Cascadia Code") },
            ["Amethyst · early dawn"] = Default with { Background = "#A7A1C2", Toolbar = "#C5BADB", Selection = "#E1D8F0", TextColor = "#2F2348", Accent = "#39275B", Separator = "#8D85AD", Typography = new WorkspaceTypography("Poppins", "Cinzel", "Cascadia Mono", "Spectral", "Cascadia Code") },
            ["Amethyst · late dawn"] = Default with { Background = "#CEC9E5", Toolbar = "#E5DFF2", Selection = "#F5F0FB", TextColor = "#34284A", Accent = "#5C4484", Separator = "#A9A0C6", Typography = new WorkspaceTypography("Poppins", "Cinzel", "Cascadia Mono", "Spectral", "Cascadia Code") },
            ["Amethyst · late dusk"] = Default with { Background = "#564C71", Toolbar = "#403554", Selection = "#2F253D", TextColor = "#F9F3FF", Accent = "#EFE3FF", Separator = "#A090BE", Typography = new WorkspaceTypography("Poppins", "Cinzel", "Cascadia Mono", "Spectral", "Cascadia Code") },
            ["Amethyst · early dusk"] = Default with { Background = "#71628D", Toolbar = "#524468", Selection = "#3D304E", TextColor = "#FFFEFF", Accent = "#F8F1FF", Separator = "#B9A9D7", Typography = new WorkspaceTypography("Poppins", "Cinzel", "Cascadia Mono", "Spectral", "Cascadia Code") },
            ["Rosewood · soft daylight"] = Default with { Background = "#F3E5E9", Toolbar = "#FDF2F4", Selection = "#EBD1DA", TextColor = "#422937", Accent = "#783B55", Separator = "#C2A1AF", Typography = new WorkspaceTypography("Candara", "Libre Caslon Display", "Calibri", "Libre Caslon Text", "Inconsolata") },
            ["Rosewood · brilliant daylight"] = Default with { Background = "#FFFCFD", Toolbar = "#F9ECF0", Selection = "#F0DCE3", TextColor = "#422736", Accent = "#743B54", Separator = "#D0B1BC", Typography = new WorkspaceTypography("Candara", "Libre Caslon Display", "Calibri", "Libre Caslon Text", "Inconsolata") },
            ["Rosewood · deep night"] = Default with { Background = "#1A0B12", Toolbar = "#10060B", Selection = "#351F2B", TextColor = "#FFF3F6", Accent = "#FFD1E2", Separator = "#A2748B", Typography = new WorkspaceTypography("Candara", "Libre Caslon Display", "Calibri", "Libre Caslon Text", "Inconsolata") },
            ["Rosewood · early dawn"] = Default with { Background = "#BDA1AB", Toolbar = "#D6B8C3", Selection = "#EAD3DC", TextColor = "#39232F", Accent = "#532B40", Separator = "#A88A98", Typography = new WorkspaceTypography("Candara", "Libre Caslon Display", "Calibri", "Libre Caslon Text", "Inconsolata") },
            ["Rosewood · late dawn"] = Default with { Background = "#E0C8D1", Toolbar = "#F1DDE5", Selection = "#FBF0F5", TextColor = "#432938", Accent = "#763D57", Separator = "#BEA2AE", Typography = new WorkspaceTypography("Candara", "Libre Caslon Display", "Calibri", "Libre Caslon Text", "Inconsolata") },
            ["Rosewood · late dusk"] = Default with { Background = "#634651", Toolbar = "#4A333D", Selection = "#35232D", TextColor = "#FFF4F8", Accent = "#FFE1EA", Separator = "#AA8799", Typography = new WorkspaceTypography("Candara", "Libre Caslon Display", "Calibri", "Libre Caslon Text", "Inconsolata") },
            ["Rosewood · early dusk"] = Default with { Background = "#835F6F", Toolbar = "#5D4251", Selection = "#44303C", TextColor = "#FFFAFF", Accent = "#FFEFF5", Separator = "#C8A7B7", Typography = new WorkspaceTypography("Candara", "Libre Caslon Display", "Calibri", "Libre Caslon Text", "Inconsolata") },
            ["Library lamplight · soft daylight"] = Default with { Background = "#F0E8D7", Toolbar = "#FCF4E3", Selection = "#E8D7BB", TextColor = "#392A1C", Accent = "#62421F", Separator = "#BCA47C", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Aptos", "Garamond", "Courier Prime") },
            ["Library lamplight · brilliant daylight"] = Default with { Background = "#FFFDF5", Toolbar = "#F8EFDB", Selection = "#EFE0C4", TextColor = "#38291A", Accent = "#68451E", Separator = "#CDB58D", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Aptos", "Garamond", "Courier Prime") },
            ["Library lamplight · soft night"] = Default with { Background = "#34291E", Toolbar = "#251D13", Selection = "#493725", TextColor = "#FFF3DB", Accent = "#FFD9A7", Separator = "#9A7B54", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Aptos", "Garamond", "Courier Prime") },
            ["Library lamplight · early dawn"] = Default with { Background = "#B5A187", Toolbar = "#CFBCA1", Selection = "#E7D6BB", TextColor = "#332518", Accent = "#4D3219", Separator = "#A18A6D", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Aptos", "Garamond", "Courier Prime") },
            ["Library lamplight · late dawn"] = Default with { Background = "#DAC7AB", Toolbar = "#EFE0C6", Selection = "#F9EEDB", TextColor = "#382819", Accent = "#67461F", Separator = "#B6A07E", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Aptos", "Garamond", "Courier Prime") },
            ["Library lamplight · late dusk"] = Default with { Background = "#5D4E38", Toolbar = "#463823", Selection = "#32291A", TextColor = "#FFF8E6", Accent = "#FFE8BE", Separator = "#AA906A", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Aptos", "Garamond", "Courier Prime") },
            ["Library lamplight · early dusk"] = Default with { Background = "#7D674C", Toolbar = "#5B4830", Selection = "#443421", TextColor = "#FFFFF0", Accent = "#FFF1CE", Separator = "#C0AA88", Typography = new WorkspaceTypography("Gill Sans MT", "Garamond", "Aptos", "Garamond", "Courier Prime") },
            ["Chalkboard · soft daylight"] = Default with { Background = "#E6EFE8", Toolbar = "#F5FAF4", Selection = "#D3E5D8", TextColor = "#23392E", Accent = "#345D45", Separator = "#93B09C", Typography = new WorkspaceTypography("Trebuchet MS", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Cascadia Code") },
            ["Chalkboard · brilliant daylight"] = Default with { Background = "#FAFFFA", Toolbar = "#EDF7ED", Selection = "#DDEEDD", TextColor = "#24382E", Accent = "#355A43", Separator = "#A7C1AC", Typography = new WorkspaceTypography("Trebuchet MS", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Cascadia Code") },
            ["Chalkboard · deep night"] = Default with { Background = "#0B130F", Toolbar = "#040C08", Selection = "#24382E", TextColor = "#F0FCED", Accent = "#CDF4C2", Separator = "#678D78", Typography = new WorkspaceTypography("Trebuchet MS", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Cascadia Code") },
            ["Chalkboard · early dawn"] = Default with { Background = "#99B09E", Toolbar = "#B9D0BC", Selection = "#D8E8D8", TextColor = "#203428", Accent = "#294536", Separator = "#829F8B", Typography = new WorkspaceTypography("Trebuchet MS", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Cascadia Code") },
            ["Chalkboard · late dawn"] = Default with { Background = "#C3D9C7", Toolbar = "#DCEEE0", Selection = "#EEF7EF", TextColor = "#243A2C", Accent = "#365D46", Separator = "#9DB9A4", Typography = new WorkspaceTypography("Trebuchet MS", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Cascadia Code") },
            ["Chalkboard · late dusk"] = Default with { Background = "#425849", Toolbar = "#304435", Selection = "#20342A", TextColor = "#F1FFF1", Accent = "#D8F9D1", Separator = "#83A48B", Typography = new WorkspaceTypography("Trebuchet MS", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Cascadia Code") },
            ["Chalkboard · early dusk"] = Default with { Background = "#587363", Toolbar = "#3C5345", Selection = "#2A3D32", TextColor = "#FFFFFF", Accent = "#EEFFF0", Separator = "#A0C1A9", Typography = new WorkspaceTypography("Trebuchet MS", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Atkinson Hyperlegible", "Cascadia Code") },
            ["Drafting blueprint · soft daylight"] = Default with { Background = "#E6EEF8", Toolbar = "#F5FAFF", Selection = "#D6E6F9", TextColor = "#192E4B", Accent = "#244F80", Separator = "#8CA8CB", Typography = new WorkspaceTypography("Bahnschrift", "DIN Alternate", "Cascadia Mono", "Segoe UI", "Cascadia Code") },
            ["Drafting blueprint · brilliant daylight"] = Default with { Background = "#FBFDFF", Toolbar = "#EDF5FE", Selection = "#E1ECFA", TextColor = "#192F4B", Accent = "#26528A", Separator = "#ADC4E0", Typography = new WorkspaceTypography("Bahnschrift", "DIN Alternate", "Cascadia Mono", "Segoe UI", "Cascadia Code") },
            ["Drafting blueprint · deep night"] = Default with { Background = "#050F20", Toolbar = "#030915", Selection = "#172C48", TextColor = "#EAF5FF", Accent = "#B6E1FF", Separator = "#5D80AE", Typography = new WorkspaceTypography("Bahnschrift", "DIN Alternate", "Cascadia Mono", "Segoe UI", "Cascadia Code") },
            ["Drafting blueprint · early dawn"] = Default with { Background = "#91A9C5", Toolbar = "#B0C7E1", Selection = "#D1E1F4", TextColor = "#14263E", Accent = "#1E3E62", Separator = "#7896B8", Typography = new WorkspaceTypography("Bahnschrift", "DIN Alternate", "Cascadia Mono", "Segoe UI", "Cascadia Code") },
            ["Drafting blueprint · late dawn"] = Default with { Background = "#C9D8EB", Toolbar = "#E0EBF8", Selection = "#F1F6FF", TextColor = "#1B304F", Accent = "#285788", Separator = "#A4B8D3", Typography = new WorkspaceTypography("Bahnschrift", "DIN Alternate", "Cascadia Mono", "Segoe UI", "Cascadia Code") },
            ["Drafting blueprint · late dusk"] = Default with { Background = "#394D68", Toolbar = "#263B55", Selection = "#1B2A41", TextColor = "#F4FAFF", Accent = "#D6EBFF", Separator = "#7895B8", Typography = new WorkspaceTypography("Bahnschrift", "DIN Alternate", "Cascadia Mono", "Segoe UI", "Cascadia Code") },
            ["Drafting blueprint · early dusk"] = Default with { Background = "#526C89", Toolbar = "#395371", Selection = "#2A405C", TextColor = "#FFFFFF", Accent = "#EBF7FF", Separator = "#9FB8D4", Typography = new WorkspaceTypography("Bahnschrift", "DIN Alternate", "Cascadia Mono", "Segoe UI", "Cascadia Code") },
            ["Ink & parchment · soft daylight"] = Default with { Background = "#F2EBDD", Toolbar = "#FCF7EB", Selection = "#E7DAC4", TextColor = "#342D38", Accent = "#593E35", Separator = "#B8A99B", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Aptos", "Palatino Linotype", "Courier Prime") },
            ["Ink & parchment · brilliant daylight"] = Default with { Background = "#FFFDF7", Toolbar = "#F8F0E0", Selection = "#F0E6D3", TextColor = "#312B34", Accent = "#5C3F32", Separator = "#C8B9A5", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Aptos", "Palatino Linotype", "Courier Prime") },
            ["Ink & parchment · deep night"] = Default with { Background = "#100B13", Toolbar = "#08070B", Selection = "#2B2332", TextColor = "#FFF4DF", Accent = "#EDD0A6", Separator = "#86748B", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Aptos", "Palatino Linotype", "Courier Prime") },
            ["Ink & parchment · early dawn"] = Default with { Background = "#B2A4A0", Toolbar = "#D1C5B8", Selection = "#E9DFCF", TextColor = "#2C2430", Accent = "#442D26", Separator = "#A09593", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Aptos", "Palatino Linotype", "Courier Prime") },
            ["Ink & parchment · late dawn"] = Default with { Background = "#E0D3BF", Toolbar = "#F0E5D1", Selection = "#FCF5E8", TextColor = "#322937", Accent = "#654632", Separator = "#B5A696", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Aptos", "Palatino Linotype", "Courier Prime") },
            ["Ink & parchment · late dusk"] = Default with { Background = "#554B59", Toolbar = "#403543", Selection = "#2D2533", TextColor = "#FFF8E8", Accent = "#FFE3BC", Separator = "#A092A6", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Aptos", "Palatino Linotype", "Courier Prime") },
            ["Ink & parchment · early dusk"] = Default with { Background = "#706475", Toolbar = "#514455", Selection = "#3B3040", TextColor = "#FFFFF7", Accent = "#FFF2DA", Separator = "#C1AFBF", Typography = new WorkspaceTypography("Aptos", "Palatino Linotype", "Aptos", "Palatino Linotype", "Courier Prime") },
            ["OLED neutral · soft daylight"] = Default with { Background = "#E9EDF0", Toolbar = "#F6F8FA", Selection = "#D8DFE5", TextColor = "#252B31", Accent = "#394B5B", Separator = "#9EAAB5", Typography = new WorkspaceTypography("Inter", "Inter", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["OLED neutral · brilliant daylight"] = Default with { Background = "#FCFEFF", Toolbar = "#F0F4F7", Selection = "#E6EDF2", TextColor = "#20272E", Accent = "#364B5D", Separator = "#B2BFC8", Typography = new WorkspaceTypography("Inter", "Inter", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["OLED neutral · soft night"] = Default with { Background = "#292D31", Toolbar = "#1E2125", Selection = "#3A4148", TextColor = "#F4F7FA", Accent = "#DCEBFA", Separator = "#77838D", Typography = new WorkspaceTypography("Inter", "Inter", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["OLED neutral · early dawn"] = Default with { Background = "#A4AEB7", Toolbar = "#C3CCD4", Selection = "#DFE5EA", TextColor = "#222830", Accent = "#263B4D", Separator = "#8B9BA8", Typography = new WorkspaceTypography("Inter", "Inter", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["OLED neutral · late dawn"] = Default with { Background = "#CED9E1", Toolbar = "#E4EAF0", Selection = "#F1F5F8", TextColor = "#28323B", Accent = "#40596D", Separator = "#A7B6C2", Typography = new WorkspaceTypography("Inter", "Inter", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["OLED neutral · late dusk"] = Default with { Background = "#484F57", Toolbar = "#353C43", Selection = "#262D34", TextColor = "#F8FAFC", Accent = "#E7F2FC", Separator = "#8F9CA7", Typography = new WorkspaceTypography("Inter", "Inter", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["OLED neutral · early dusk"] = Default with { Background = "#626D78", Toolbar = "#454E57", Selection = "#303B45", TextColor = "#FFFFFF", Accent = "#F0F8FF", Separator = "#ACB8C2", Typography = new WorkspaceTypography("Inter", "Inter", "JetBrains Mono", "Inter", "JetBrains Mono") },
            ["OLED cyan · soft daylight"] = Default with { Background = "#E3F1F3", Toolbar = "#F3FBFC", Selection = "#CDE7EB", TextColor = "#18363C", Accent = "#245963", Separator = "#8FB5BF", Typography = new WorkspaceTypography("Bahnschrift", "Orbitron", "Cascadia Mono", "IBM Plex Sans", "Cascadia Code") },
            ["OLED cyan · brilliant daylight"] = Default with { Background = "#F9FFFF", Toolbar = "#E8F8FA", Selection = "#D9F1F4", TextColor = "#15353C", Accent = "#245560", Separator = "#A6CCD3", Typography = new WorkspaceTypography("Bahnschrift", "Orbitron", "Cascadia Mono", "IBM Plex Sans", "Cascadia Code") },
            ["OLED cyan · soft night"] = Default with { Background = "#1B3239", Toolbar = "#11262D", Selection = "#29444D", TextColor = "#E8FDFF", Accent = "#A8F4FF", Separator = "#60949E", Typography = new WorkspaceTypography("Bahnschrift", "Orbitron", "Cascadia Mono", "IBM Plex Sans", "Cascadia Code") },
            ["OLED cyan · early dawn"] = Default with { Background = "#91B3B9", Toolbar = "#B9D4D8", Selection = "#D9ECEE", TextColor = "#132D35", Accent = "#1B414A", Separator = "#7FA4AB", Typography = new WorkspaceTypography("Bahnschrift", "Orbitron", "Cascadia Mono", "IBM Plex Sans", "Cascadia Code") },
            ["OLED cyan · late dawn"] = Default with { Background = "#C1D9DE", Toolbar = "#DAECEF", Selection = "#ECFAFB", TextColor = "#19373D", Accent = "#285960", Separator = "#98BDC5", Typography = new WorkspaceTypography("Bahnschrift", "Orbitron", "Cascadia Mono", "IBM Plex Sans", "Cascadia Code") },
            ["OLED cyan · late dusk"] = Default with { Background = "#38535D", Toolbar = "#283F48", Selection = "#1D303A", TextColor = "#F1FDFF", Accent = "#C7F7FE", Separator = "#72A6AF", Typography = new WorkspaceTypography("Bahnschrift", "Orbitron", "Cascadia Mono", "IBM Plex Sans", "Cascadia Code") },
            ["OLED cyan · early dusk"] = Default with { Background = "#4E7179", Toolbar = "#35515C", Selection = "#25404B", TextColor = "#FFFFFF", Accent = "#E4FCFF", Separator = "#9BC3CD", Typography = new WorkspaceTypography("Bahnschrift", "Orbitron", "Cascadia Mono", "IBM Plex Sans", "Cascadia Code") },
            ["OLED amber · soft daylight"] = Default with { Background = "#F4ECDA", Toolbar = "#FDF7E8", Selection = "#ECE0BD", TextColor = "#382B17", Accent = "#694B16", Separator = "#BFA973", Typography = new WorkspaceTypography("IBM Plex Sans", "Chakra Petch", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED amber · brilliant daylight"] = Default with { Background = "#FFFDF5", Toolbar = "#F9F2DD", Selection = "#F2E6C6", TextColor = "#352813", Accent = "#6E4E12", Separator = "#D1BB87", Typography = new WorkspaceTypography("IBM Plex Sans", "Chakra Petch", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED amber · soft night"] = Default with { Background = "#382A16", Toolbar = "#281D0E", Selection = "#4E3B21", TextColor = "#FFF5DA", Accent = "#FFDB92", Separator = "#A38A54", Typography = new WorkspaceTypography("IBM Plex Sans", "Chakra Petch", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED amber · early dawn"] = Default with { Background = "#B9A477", Toolbar = "#D4C49D", Selection = "#ECE1C2", TextColor = "#302611", Accent = "#45340E", Separator = "#A89464", Typography = new WorkspaceTypography("IBM Plex Sans", "Chakra Petch", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED amber · late dawn"] = Default with { Background = "#DECEA8", Toolbar = "#EEE2C5", Selection = "#FAF3DE", TextColor = "#3B2E14", Accent = "#674B18", Separator = "#B9A87A", Typography = new WorkspaceTypography("IBM Plex Sans", "Chakra Petch", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED amber · late dusk"] = Default with { Background = "#5D4E31", Toolbar = "#453721", Selection = "#312713", TextColor = "#FFF9E7", Accent = "#FFE7AA", Separator = "#AA9264", Typography = new WorkspaceTypography("IBM Plex Sans", "Chakra Petch", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED amber · early dusk"] = Default with { Background = "#796747", Toolbar = "#56462E", Selection = "#40331C", TextColor = "#FFFFF2", Accent = "#FFF4CB", Separator = "#C4AE84", Typography = new WorkspaceTypography("IBM Plex Sans", "Chakra Petch", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED orchid · soft daylight"] = Default with { Background = "#F0E6F5", Toolbar = "#FBF3FD", Selection = "#E7D5EF", TextColor = "#392445", Accent = "#694080", Separator = "#B8A0C7", Typography = new WorkspaceTypography("DM Sans", "Sora", "Fira Mono", "DM Sans", "Fira Code") },
            ["OLED orchid · brilliant daylight"] = Default with { Background = "#FFFBFF", Toolbar = "#F6EDF9", Selection = "#EEDFF4", TextColor = "#34213F", Accent = "#6A3E81", Separator = "#C8ACD7", Typography = new WorkspaceTypography("DM Sans", "Sora", "Fira Mono", "DM Sans", "Fira Code") },
            ["OLED orchid · soft night"] = Default with { Background = "#34233E", Toolbar = "#25172E", Selection = "#493255", TextColor = "#FFF0FF", Accent = "#EED0FF", Separator = "#967CA9", Typography = new WorkspaceTypography("DM Sans", "Sora", "Fira Mono", "DM Sans", "Fira Code") },
            ["OLED orchid · early dawn"] = Default with { Background = "#B3A2C1", Toolbar = "#CDBADA", Selection = "#E7D8EF", TextColor = "#32213E", Accent = "#442455", Separator = "#9B86AD", Typography = new WorkspaceTypography("DM Sans", "Sora", "Fira Mono", "DM Sans", "Fira Code") },
            ["OLED orchid · late dawn"] = Default with { Background = "#DCCCE8", Toolbar = "#EFE2F6", Selection = "#FBF2FD", TextColor = "#372343", Accent = "#704080", Separator = "#B6A0C7", Typography = new WorkspaceTypography("DM Sans", "Sora", "Fira Mono", "DM Sans", "Fira Code") },
            ["OLED orchid · late dusk"] = Default with { Background = "#5B4969", Toolbar = "#40334E", Selection = "#30233A", TextColor = "#FFF5FF", Accent = "#F0D9FF", Separator = "#A68CB7", Typography = new WorkspaceTypography("DM Sans", "Sora", "Fira Mono", "DM Sans", "Fira Code") },
            ["OLED orchid · early dusk"] = Default with { Background = "#775E89", Toolbar = "#534065", Selection = "#3D2D4A", TextColor = "#FFFAFF", Accent = "#FFF0FF", Separator = "#C1ACCF", Typography = new WorkspaceTypography("DM Sans", "Sora", "Fira Mono", "DM Sans", "Fira Code") },
            ["Candlelit vellum · soft daylight"] = Default with { Background = "#F5EBDA", Toolbar = "#FFF7E7", Selection = "#EAD9BA", TextColor = "#3B2B1A", Accent = "#724820", Separator = "#C0A783", Typography = new WorkspaceTypography("Corbel", "EB Garamond", "Aptos", "EB Garamond", "Courier Prime") },
            ["Candlelit vellum · brilliant daylight"] = Default with { Background = "#FFFDF6", Toolbar = "#F9EFDC", Selection = "#F0E1C7", TextColor = "#3B2916", Accent = "#6C461D", Separator = "#D0B894", Typography = new WorkspaceTypography("Corbel", "EB Garamond", "Aptos", "EB Garamond", "Courier Prime") },
            ["Candlelit vellum · deep night"] = Default with { Background = "#180E06", Toolbar = "#0C0803", Selection = "#342518", TextColor = "#FFF4DE", Accent = "#FFDBA9", Separator = "#9E7A53", Typography = new WorkspaceTypography("Corbel", "EB Garamond", "Aptos", "EB Garamond", "Courier Prime") },
            ["Candlelit vellum · early dawn"] = Default with { Background = "#B8A184", Toolbar = "#D2BBA0", Selection = "#EAD6BA", TextColor = "#342518", Accent = "#4A2E15", Separator = "#A58A6B", Typography = new WorkspaceTypography("Corbel", "EB Garamond", "Aptos", "EB Garamond", "Courier Prime") },
            ["Candlelit vellum · late dawn"] = Default with { Background = "#DDC7A6", Toolbar = "#EFE0C6", Selection = "#FCF2DE", TextColor = "#38291A", Accent = "#68441E", Separator = "#BBA283", Typography = new WorkspaceTypography("Corbel", "EB Garamond", "Aptos", "EB Garamond", "Courier Prime") },
            ["Candlelit vellum · late dusk"] = Default with { Background = "#604B34", Toolbar = "#483624", Selection = "#342616", TextColor = "#FFF8E8", Accent = "#FFE5BA", Separator = "#B0926C", Typography = new WorkspaceTypography("Corbel", "EB Garamond", "Aptos", "EB Garamond", "Courier Prime") },
            ["Candlelit vellum · early dusk"] = Default with { Background = "#80664A", Toolbar = "#5D462F", Selection = "#44321F", TextColor = "#FFFFF4", Accent = "#FFF2D6", Separator = "#C6AA86", Typography = new WorkspaceTypography("Corbel", "EB Garamond", "Aptos", "EB Garamond", "Courier Prime") },
            ["Rainy windows · soft daylight"] = Default with { Background = "#E7EFF3", Toolbar = "#F5FAFD", Selection = "#D3E3EB", TextColor = "#21343F", Accent = "#365D72", Separator = "#97B2C1", Typography = new WorkspaceTypography("Lato", "Merriweather", "Source Sans 3", "Merriweather", "Source Code Pro") },
            ["Rainy windows · brilliant daylight"] = Default with { Background = "#FBFEFF", Toolbar = "#EDF6FA", Selection = "#DCEBF3", TextColor = "#20343F", Accent = "#315D74", Separator = "#AEC8D5", Typography = new WorkspaceTypography("Lato", "Merriweather", "Source Sans 3", "Merriweather", "Source Code Pro") },
            ["Rainy windows · deep night"] = Default with { Background = "#09141B", Toolbar = "#050B12", Selection = "#253541", TextColor = "#EDF9FF", Accent = "#C9E7F6", Separator = "#6C8EA1", Typography = new WorkspaceTypography("Lato", "Merriweather", "Source Sans 3", "Merriweather", "Source Code Pro") },
            ["Rainy windows · early dawn"] = Default with { Background = "#99AFBF", Toolbar = "#B9CCD8", Selection = "#DCE8EE", TextColor = "#1E303D", Accent = "#2A4356", Separator = "#849DAF", Typography = new WorkspaceTypography("Lato", "Merriweather", "Source Sans 3", "Merriweather", "Source Code Pro") },
            ["Rainy windows · late dawn"] = Default with { Background = "#CADBE3", Toolbar = "#E2EEF3", Selection = "#F1F8FB", TextColor = "#223744", Accent = "#385D72", Separator = "#A6BEC9", Typography = new WorkspaceTypography("Lato", "Merriweather", "Source Sans 3", "Merriweather", "Source Code Pro") },
            ["Rainy windows · late dusk"] = Default with { Background = "#415561", Toolbar = "#303F49", Selection = "#24323C", TextColor = "#F4FBFF", Accent = "#DDEFFC", Separator = "#829DAC", Typography = new WorkspaceTypography("Lato", "Merriweather", "Source Sans 3", "Merriweather", "Source Code Pro") },
            ["Rainy windows · early dusk"] = Default with { Background = "#5C707E", Toolbar = "#42535F", Selection = "#2F404C", TextColor = "#FFFFFF", Accent = "#EEF9FF", Separator = "#A6BDCB", Typography = new WorkspaceTypography("Lato", "Merriweather", "Source Sans 3", "Merriweather", "Source Code Pro") },
            ["OLED rose · soft daylight"] = Default with { Background = "#F4E5EA", Toolbar = "#FDF2F5", Selection = "#ECD1DB", TextColor = "#412637", Accent = "#7D3C58", Separator = "#C3A1B1", Typography = new WorkspaceTypography("Nunito Sans", "Outfit", "JetBrains Mono", "Nunito Sans", "JetBrains Mono") },
            ["OLED rose · brilliant daylight"] = Default with { Background = "#FFFCFD", Toolbar = "#F9ECF0", Selection = "#F2DDE5", TextColor = "#412635", Accent = "#753B54", Separator = "#D0B1BE", Typography = new WorkspaceTypography("Nunito Sans", "Outfit", "JetBrains Mono", "Nunito Sans", "JetBrains Mono") },
            ["OLED rose · soft night"] = Default with { Background = "#382330", Toolbar = "#281821", Selection = "#4E3244", TextColor = "#FFF1F6", Accent = "#FFD2E4", Separator = "#A37B8E", Typography = new WorkspaceTypography("Nunito Sans", "Outfit", "JetBrains Mono", "Nunito Sans", "JetBrains Mono") },
            ["OLED rose · early dawn"] = Default with { Background = "#BEA1AC", Toolbar = "#D8B8C5", Selection = "#EDD4DF", TextColor = "#38222F", Accent = "#512B3F", Separator = "#AA8B9B", Typography = new WorkspaceTypography("Nunito Sans", "Outfit", "JetBrains Mono", "Nunito Sans", "JetBrains Mono") },
            ["OLED rose · late dawn"] = Default with { Background = "#E1C8D2", Toolbar = "#F2DDE7", Selection = "#FCF0F6", TextColor = "#422938", Accent = "#743D56", Separator = "#BFA3B0", Typography = new WorkspaceTypography("Nunito Sans", "Outfit", "JetBrains Mono", "Nunito Sans", "JetBrains Mono") },
            ["OLED rose · late dusk"] = Default with { Background = "#634652", Toolbar = "#49323F", Selection = "#35232E", TextColor = "#FFF5F9", Accent = "#FFE0ED", Separator = "#AD889A", Typography = new WorkspaceTypography("Nunito Sans", "Outfit", "JetBrains Mono", "Nunito Sans", "JetBrains Mono") },
            ["OLED rose · early dusk"] = Default with { Background = "#835E70", Toolbar = "#5D4252", Selection = "#44313D", TextColor = "#FFFAFF", Accent = "#FFEFF6", Separator = "#C8A8B8", Typography = new WorkspaceTypography("Nunito Sans", "Outfit", "JetBrains Mono", "Nunito Sans", "JetBrains Mono") },
            ["OLED moss · soft daylight"] = Default with { Background = "#E9EFDE", Toolbar = "#F7FAEF", Selection = "#D9E6C9", TextColor = "#29391F", Accent = "#425F2A", Separator = "#A2B08D", Typography = new WorkspaceTypography("Ubuntu", "Bitter", "Ubuntu Mono", "Ubuntu", "Ubuntu Mono") },
            ["OLED moss · brilliant daylight"] = Default with { Background = "#FCFFF8", Toolbar = "#F0F6E5", Selection = "#E3EDD3", TextColor = "#23351B", Accent = "#385727", Separator = "#B2C29C", Typography = new WorkspaceTypography("Ubuntu", "Bitter", "Ubuntu Mono", "Ubuntu", "Ubuntu Mono") },
            ["OLED moss · soft night"] = Default with { Background = "#283921", Toolbar = "#192B17", Selection = "#3B5030", TextColor = "#F2F9E4", Accent = "#DAF5B5", Separator = "#819B6A", Typography = new WorkspaceTypography("Ubuntu", "Bitter", "Ubuntu Mono", "Ubuntu", "Ubuntu Mono") },
            ["OLED moss · early dawn"] = Default with { Background = "#A0B18E", Toolbar = "#C1D0AD", Selection = "#E1EBCF", TextColor = "#26321D", Accent = "#2D411D", Separator = "#8B9F78", Typography = new WorkspaceTypography("Ubuntu", "Bitter", "Ubuntu Mono", "Ubuntu", "Ubuntu Mono") },
            ["OLED moss · late dawn"] = Default with { Background = "#CCDAB8", Toolbar = "#E1EBD0", Selection = "#F1F6E5", TextColor = "#29381F", Accent = "#405B2A", Separator = "#A2B38A", Typography = new WorkspaceTypography("Ubuntu", "Bitter", "Ubuntu Mono", "Ubuntu", "Ubuntu Mono") },
            ["OLED moss · late dusk"] = Default with { Background = "#465639", Toolbar = "#324128", Selection = "#25341D", TextColor = "#F5FCEB", Accent = "#E0F4C3", Separator = "#889F74", Typography = new WorkspaceTypography("Ubuntu", "Bitter", "Ubuntu Mono", "Ubuntu", "Ubuntu Mono") },
            ["OLED moss · early dusk"] = Default with { Background = "#5B734E", Toolbar = "#405438", Selection = "#2D4025", TextColor = "#FFFFF6", Accent = "#F3FFDF", Separator = "#A3BA94", Typography = new WorkspaceTypography("Ubuntu", "Bitter", "Ubuntu Mono", "Ubuntu", "Ubuntu Mono") },
            ["Fountain pen · soft daylight"] = Default with { Background = "#EDF0F5", Toolbar = "#F9FAFF", Selection = "#D9E0EC", TextColor = "#303343", Accent = "#40547C", Separator = "#A3AEC5", Typography = new WorkspaceTypography("Calibri", "Constantia", "Calibri", "Constantia", "Courier Prime") },
            ["Fountain pen · brilliant daylight"] = Default with { Background = "#FDFEFF", Toolbar = "#F1F4FA", Selection = "#E7ECF5", TextColor = "#293143", Accent = "#41547D", Separator = "#B6C0D6", Typography = new WorkspaceTypography("Calibri", "Constantia", "Calibri", "Constantia", "Courier Prime") },
            ["Fountain pen · deep night"] = Default with { Background = "#0E101A", Toolbar = "#07090F", Selection = "#283043", TextColor = "#F7F4EC", Accent = "#CDE2FF", Separator = "#7585A5", Typography = new WorkspaceTypography("Calibri", "Constantia", "Calibri", "Constantia", "Courier Prime") },
            ["Fountain pen · early dawn"] = Default with { Background = "#A0A9BF", Toolbar = "#C1CADE", Selection = "#DDE5F1", TextColor = "#222D42", Accent = "#2C3E62", Separator = "#889BB9", Typography = new WorkspaceTypography("Calibri", "Constantia", "Calibri", "Constantia", "Courier Prime") },
            ["Fountain pen · late dawn"] = Default with { Background = "#CDD8EA", Toolbar = "#E4EAF5", Selection = "#F4F8FC", TextColor = "#2E3446", Accent = "#465985", Separator = "#A4B2CD", Typography = new WorkspaceTypography("Calibri", "Constantia", "Calibri", "Constantia", "Courier Prime") },
            ["Fountain pen · late dusk"] = Default with { Background = "#464F66", Toolbar = "#343C51", Selection = "#262D3F", TextColor = "#F8F9FF", Accent = "#E0E9FF", Separator = "#8798B9", Typography = new WorkspaceTypography("Calibri", "Constantia", "Calibri", "Constantia", "Courier Prime") },
            ["Fountain pen · early dusk"] = Default with { Background = "#626E88", Toolbar = "#46536D", Selection = "#334057", TextColor = "#FFFFFF", Accent = "#F2F6FF", Separator = "#ACB9D0", Typography = new WorkspaceTypography("Calibri", "Constantia", "Calibri", "Constantia", "Courier Prime") },
            ["Winter library · soft daylight"] = Default with { Background = "#EDF0ED", Toolbar = "#F9FAF5", Selection = "#DDE5E3", TextColor = "#29383C", Accent = "#3B5A62", Separator = "#A2B5B6", Typography = new WorkspaceTypography("Aptos", "Cormorant", "Aptos", "Literata", "Inconsolata") },
            ["Winter library · brilliant daylight"] = Default with { Background = "#FCFEFC", Toolbar = "#F0F6F2", Selection = "#E5EDEA", TextColor = "#27363A", Accent = "#3D5965", Separator = "#B5C5C5", Typography = new WorkspaceTypography("Aptos", "Cormorant", "Aptos", "Literata", "Inconsolata") },
            ["Winter library · deep night"] = Default with { Background = "#0D1215", Toolbar = "#070B0D", Selection = "#293438", TextColor = "#F8F8ED", Accent = "#D1EAF0", Separator = "#788E96", Typography = new WorkspaceTypography("Aptos", "Cormorant", "Aptos", "Literata", "Inconsolata") },
            ["Winter library · early dawn"] = Default with { Background = "#A4B2B5", Toolbar = "#C5D0CF", Selection = "#E0E8E4", TextColor = "#25353B", Accent = "#2E454E", Separator = "#8D9FA3", Typography = new WorkspaceTypography("Aptos", "Cormorant", "Aptos", "Literata", "Inconsolata") },
            ["Winter library · late dawn"] = Default with { Background = "#C3D3D3", Toolbar = "#E5EEEB", Selection = "#F4F8F5", TextColor = "#2B3A3D", Accent = "#344D57", Separator = "#A5B9BA", Typography = new WorkspaceTypography("Aptos", "Cormorant", "Aptos", "Literata", "Inconsolata") },
            ["Winter library · late dusk"] = Default with { Background = "#47565C", Toolbar = "#344248", Selection = "#263337", TextColor = "#F8F9F4", Accent = "#E3F4F5", Separator = "#8C9FA4", Typography = new WorkspaceTypography("Aptos", "Cormorant", "Aptos", "Literata", "Inconsolata") },
            ["Winter library · early dusk"] = Default with { Background = "#607479", Toolbar = "#44565B", Selection = "#304146", TextColor = "#FFFFF8", Accent = "#EFFBFA", Separator = "#ADC1C2", Typography = new WorkspaceTypography("Aptos", "Cormorant", "Aptos", "Literata", "Inconsolata") },
            ["OLED cobalt · soft daylight"] = Default with { Background = "#E7ECFC", Toolbar = "#F5F7FF", Selection = "#D8E1F8", TextColor = "#222C49", Accent = "#364C91", Separator = "#A0AED3", Typography = new WorkspaceTypography("Roboto", "Bahnschrift", "Cascadia Mono", "Roboto", "Cascadia Code") },
            ["OLED cobalt · brilliant daylight"] = Default with { Background = "#FBFDFF", Toolbar = "#EDF2FF", Selection = "#E3EBFE", TextColor = "#1A2946", Accent = "#314A89", Separator = "#B2C0E4", Typography = new WorkspaceTypography("Roboto", "Bahnschrift", "Cascadia Mono", "Roboto", "Cascadia Code") },
            ["OLED cobalt · soft night"] = Default with { Background = "#232F50", Toolbar = "#161E38", Selection = "#374970", TextColor = "#F2F5FF", Accent = "#C7DAFF", Separator = "#7186B2", Typography = new WorkspaceTypography("Roboto", "Bahnschrift", "Cascadia Mono", "Roboto", "Cascadia Code") },
            ["OLED cobalt · early dawn"] = Default with { Background = "#9DAACF", Toolbar = "#BEC9E5", Selection = "#DDE4F8", TextColor = "#192541", Accent = "#263B6C", Separator = "#8194C1", Typography = new WorkspaceTypography("Roboto", "Bahnschrift", "Cascadia Mono", "Roboto", "Cascadia Code") },
            ["OLED cobalt · late dawn"] = Default with { Background = "#CAD4ED", Toolbar = "#E1E8FB", Selection = "#F3F6FF", TextColor = "#26324E", Accent = "#354C83", Separator = "#A5B4D7", Typography = new WorkspaceTypography("Roboto", "Bahnschrift", "Cascadia Mono", "Roboto", "Cascadia Code") },
            ["OLED cobalt · late dusk"] = Default with { Background = "#3C4D71", Toolbar = "#2B3A5E", Selection = "#202C49", TextColor = "#F7F9FF", Accent = "#D8E7FF", Separator = "#899BC1", Typography = new WorkspaceTypography("Roboto", "Bahnschrift", "Cascadia Mono", "Roboto", "Cascadia Code") },
            ["OLED cobalt · early dusk"] = Default with { Background = "#566B8E", Toolbar = "#3C4F73", Selection = "#2D3D5D", TextColor = "#FFFFFF", Accent = "#EAF1FF", Separator = "#A6B6DA", Typography = new WorkspaceTypography("Roboto", "Bahnschrift", "Cascadia Mono", "Roboto", "Cascadia Code") },
            ["OLED copper · soft daylight"] = Default with { Background = "#F5E9DF", Toolbar = "#FFF5EC", Selection = "#ECD7C6", TextColor = "#402C22", Accent = "#733F25", Separator = "#C6A28A", Typography = new WorkspaceTypography("IBM Plex Sans", "Oswald", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED copper · brilliant daylight"] = Default with { Background = "#FFFCF9", Toolbar = "#F9EFE5", Selection = "#F2E1D3", TextColor = "#38281F", Accent = "#6E3C23", Separator = "#D4B79E", Typography = new WorkspaceTypography("IBM Plex Sans", "Oswald", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED copper · soft night"] = Default with { Background = "#3C291E", Toolbar = "#2A1B13", Selection = "#50392B", TextColor = "#FFF2E6", Accent = "#FFCEAC", Separator = "#A77D62", Typography = new WorkspaceTypography("IBM Plex Sans", "Oswald", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED copper · early dawn"] = Default with { Background = "#BEA18C", Toolbar = "#D9BFA9", Selection = "#EDD9C8", TextColor = "#32241C", Accent = "#4B2C1D", Separator = "#AC8F78", Typography = new WorkspaceTypography("IBM Plex Sans", "Oswald", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED copper · late dawn"] = Default with { Background = "#E0CCB9", Toolbar = "#F0DFD1", Selection = "#FCF0E6", TextColor = "#3D2D25", Accent = "#6B3E24", Separator = "#C2A58F", Typography = new WorkspaceTypography("IBM Plex Sans", "Oswald", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED copper · late dusk"] = Default with { Background = "#624A3B", Toolbar = "#49372B", Selection = "#34271E", TextColor = "#FFF6EE", Accent = "#FFE0CA", Separator = "#B28F76", Typography = new WorkspaceTypography("IBM Plex Sans", "Oswald", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["OLED copper · early dusk"] = Default with { Background = "#806251", Toolbar = "#5E4535", Selection = "#443125", TextColor = "#FFFCF7", Accent = "#FFEFE4", Separator = "#CBA992", Typography = new WorkspaceTypography("IBM Plex Sans", "Oswald", "IBM Plex Mono", "IBM Plex Sans", "IBM Plex Mono") },
            ["Midnight quill · soft daylight"] = Default with { Background = "#EBEDF6", Toolbar = "#F7F7FC", Selection = "#DDE0F0", TextColor = "#302F43", Accent = "#494F7D", Separator = "#A4A9C6", Typography = new WorkspaceTypography("Corbel", "Vollkorn", "Source Sans 3", "Vollkorn", "Fira Code") },
            ["Midnight quill · brilliant daylight"] = Default with { Background = "#FCFDFF", Toolbar = "#F1F2FA", Selection = "#E7E9F5", TextColor = "#2A2C42", Accent = "#4B507C", Separator = "#B5B9D1", Typography = new WorkspaceTypography("Corbel", "Vollkorn", "Source Sans 3", "Vollkorn", "Fira Code") },
            ["Midnight quill · deep night"] = Default with { Background = "#0D0E1A", Toolbar = "#07080E", Selection = "#282A41", TextColor = "#F7F2EB", Accent = "#D1DEFF", Separator = "#7E83AA", Typography = new WorkspaceTypography("Corbel", "Vollkorn", "Source Sans 3", "Vollkorn", "Fira Code") },
            ["Midnight quill · early dawn"] = Default with { Background = "#A2A6C1", Toolbar = "#C0C4DA", Selection = "#E0E3F2", TextColor = "#27283E", Accent = "#33395D", Separator = "#8F96B9", Typography = new WorkspaceTypography("Corbel", "Vollkorn", "Source Sans 3", "Vollkorn", "Fira Code") },
            ["Midnight quill · late dawn"] = Default with { Background = "#C8CCE2", Toolbar = "#E5E7F4", Selection = "#F4F5FC", TextColor = "#323249", Accent = "#3D426F", Separator = "#A8ADCA", Typography = new WorkspaceTypography("Corbel", "Vollkorn", "Source Sans 3", "Vollkorn", "Fira Code") },
            ["Midnight quill · late dusk"] = Default with { Background = "#494E68", Toolbar = "#34394F", Selection = "#252A3E", TextColor = "#FAF7FF", Accent = "#E3E9FF", Separator = "#8F98BA", Typography = new WorkspaceTypography("Corbel", "Vollkorn", "Source Sans 3", "Vollkorn", "Fira Code") },
            ["Midnight quill · early dusk"] = Default with { Background = "#666D87", Toolbar = "#484F6B", Selection = "#343B56", TextColor = "#FFFFFF", Accent = "#F1F2FF", Separator = "#AFB8D3", Typography = new WorkspaceTypography("Corbel", "Vollkorn", "Source Sans 3", "Vollkorn", "Fira Code") },
            ["Sepia manuscript · soft daylight"] = Default with { Background = "#F3E9D9", Toolbar = "#FFF6E5", Selection = "#EBD9BD", TextColor = "#392B21", Accent = "#67482D", Separator = "#C1A689", Typography = new WorkspaceTypography("Gill Sans MT", "Crimson Text", "Aptos", "Crimson Text", "Courier Prime") },
            ["Sepia manuscript · brilliant daylight"] = Default with { Background = "#FFFDF7", Toolbar = "#F9F0DD", Selection = "#F1E2C8", TextColor = "#382A20", Accent = "#62472B", Separator = "#D3B99B", Typography = new WorkspaceTypography("Gill Sans MT", "Crimson Text", "Aptos", "Crimson Text", "Courier Prime") },
            ["Sepia manuscript · deep night"] = Default with { Background = "#150D07", Toolbar = "#0A0704", Selection = "#33261C", TextColor = "#FFF4DD", Accent = "#EED0A3", Separator = "#9B7D5F", Typography = new WorkspaceTypography("Gill Sans MT", "Crimson Text", "Aptos", "Crimson Text", "Courier Prime") },
            ["Sepia manuscript · early dawn"] = Default with { Background = "#B7A087", Toolbar = "#D2BBA0", Selection = "#EADAC1", TextColor = "#34271D", Accent = "#3D2B1B", Separator = "#A79074", Typography = new WorkspaceTypography("Gill Sans MT", "Crimson Text", "Aptos", "Crimson Text", "Courier Prime") },
            ["Sepia manuscript · late dawn"] = Default with { Background = "#DDCBB0", Toolbar = "#EFE2CA", Selection = "#FBF3E1", TextColor = "#392D23", Accent = "#5F462E", Separator = "#BDA88D", Typography = new WorkspaceTypography("Gill Sans MT", "Crimson Text", "Aptos", "Crimson Text", "Courier Prime") },
            ["Sepia manuscript · late dusk"] = Default with { Background = "#5C4B39", Toolbar = "#423629", Selection = "#30271F", TextColor = "#FFF8E8", Accent = "#FFE4B8", Separator = "#B39B80", Typography = new WorkspaceTypography("Gill Sans MT", "Crimson Text", "Aptos", "Crimson Text", "Courier Prime") },
            ["Sepia manuscript · early dusk"] = Default with { Background = "#7B6650", Toolbar = "#574632", Selection = "#433327", TextColor = "#FFFDF2", Accent = "#FFF0D5", Separator = "#C8AF93", Typography = new WorkspaceTypography("Gill Sans MT", "Crimson Text", "Aptos", "Crimson Text", "Courier Prime") },
            ["OLED jade · soft daylight"] = Default with { Background = "#E4F1EA", Toolbar = "#F3FBF5", Selection = "#D3E9DB", TextColor = "#20382D", Accent = "#306047", Separator = "#98B9A5", Typography = new WorkspaceTypography("Manrope", "Manrope", "JetBrains Mono", "Manrope", "JetBrains Mono") },
            ["OLED jade · brilliant daylight"] = Default with { Background = "#FAFFF9", Toolbar = "#EAF7EE", Selection = "#DCF0E4", TextColor = "#1B372A", Accent = "#285C44", Separator = "#A9CDB8", Typography = new WorkspaceTypography("Manrope", "Manrope", "JetBrains Mono", "Manrope", "JetBrains Mono") },
            ["OLED jade · soft night"] = Default with { Background = "#1F382D", Toolbar = "#13291F", Selection = "#304D3D", TextColor = "#EFFFF5", Accent = "#C1F5D9", Separator = "#719B84", Typography = new WorkspaceTypography("Manrope", "Manrope", "JetBrains Mono", "Manrope", "JetBrains Mono") },
            ["OLED jade · early dawn"] = Default with { Background = "#92B19F", Toolbar = "#B6D0BF", Selection = "#D8EBDD", TextColor = "#172E23", Accent = "#193B2A", Separator = "#7FA38C", Typography = new WorkspaceTypography("Manrope", "Manrope", "JetBrains Mono", "Manrope", "JetBrains Mono") },
            ["OLED jade · late dawn"] = Default with { Background = "#C4DCCA", Toolbar = "#DCEDE0", Selection = "#F0F9EE", TextColor = "#233D30", Accent = "#335F46", Separator = "#A1C0A9", Typography = new WorkspaceTypography("Manrope", "Manrope", "JetBrains Mono", "Manrope", "JetBrains Mono") },
            ["OLED jade · late dusk"] = Default with { Background = "#3C594A", Toolbar = "#2B4135", Selection = "#1D3127", TextColor = "#F4FFF8", Accent = "#D4F8E4", Separator = "#83AB96", Typography = new WorkspaceTypography("Manrope", "Manrope", "JetBrains Mono", "Manrope", "JetBrains Mono") },
            ["OLED jade · early dusk"] = Default with { Background = "#557463", Toolbar = "#3A5346", Selection = "#2A4034", TextColor = "#FFFFFB", Accent = "#EAFDF0", Separator = "#A4C2B0", Typography = new WorkspaceTypography("Manrope", "Manrope", "JetBrains Mono", "Manrope", "JetBrains Mono") },
            ["OLED amethyst · soft daylight"] = Default with { Background = "#EEE7F8", Toolbar = "#F9F4FF", Selection = "#E3D7F3", TextColor = "#372447", Accent = "#634287", Separator = "#B7A2D0", Typography = new WorkspaceTypography("Poppins", "Space Grotesk", "Fira Mono", "Poppins", "Fira Code") },
            ["OLED amethyst · brilliant daylight"] = Default with { Background = "#FFFCFF", Toolbar = "#F6EEFC", Selection = "#EEE3F9", TextColor = "#32213F", Accent = "#603F83", Separator = "#CAB6DE", Typography = new WorkspaceTypography("Poppins", "Space Grotesk", "Fira Mono", "Poppins", "Fira Code") },
            ["OLED amethyst · soft night"] = Default with { Background = "#33243F", Toolbar = "#23182F", Selection = "#4A3459", TextColor = "#F8F1FF", Accent = "#E9CFFF", Separator = "#9B83B0", Typography = new WorkspaceTypography("Poppins", "Space Grotesk", "Fira Mono", "Poppins", "Fira Code") },
            ["OLED amethyst · early dawn"] = Default with { Background = "#ADA0C4", Toolbar = "#CABBDD", Selection = "#E8DBF5", TextColor = "#322342", Accent = "#432854", Separator = "#9C8AB5", Typography = new WorkspaceTypography("Poppins", "Space Grotesk", "Fira Mono", "Poppins", "Fira Code") },
            ["OLED amethyst · late dawn"] = Default with { Background = "#D7CBEA", Toolbar = "#ECE2F7", Selection = "#F9F1FD", TextColor = "#372746", Accent = "#654589", Separator = "#B9A8D3", Typography = new WorkspaceTypography("Poppins", "Space Grotesk", "Fira Mono", "Poppins", "Fira Code") },
            ["OLED amethyst · late dusk"] = Default with { Background = "#594967", Toolbar = "#40354E", Selection = "#2E263A", TextColor = "#FDF6FF", Accent = "#EEDFFF", Separator = "#A48FB7", Typography = new WorkspaceTypography("Poppins", "Space Grotesk", "Fira Mono", "Poppins", "Fira Code") },
            ["OLED amethyst · early dusk"] = Default with { Background = "#745E85", Toolbar = "#523F65", Selection = "#3C2D4A", TextColor = "#FFFAFF", Accent = "#FFF0FF", Separator = "#C2ADCF", Typography = new WorkspaceTypography("Poppins", "Space Grotesk", "Fira Mono", "Poppins", "Fira Code") },
            ["Scriptorium · soft daylight"] = Default with { Background = "#F4EBDD", Toolbar = "#FFF7E9", Selection = "#E9DAC1", TextColor = "#3C2C20", Accent = "#69472A", Separator = "#C5AA8B", Typography = new WorkspaceTypography("Aptos", "IM FELL English", "Aptos", "EB Garamond", "Courier Prime") },
            ["Scriptorium · brilliant daylight"] = Default with { Background = "#FFFDF8", Toolbar = "#FAF0E0", Selection = "#F1E3CB", TextColor = "#392A1D", Accent = "#684427", Separator = "#D2B99B", Typography = new WorkspaceTypography("Aptos", "IM FELL English", "Aptos", "EB Garamond", "Courier Prime") },
            ["Scriptorium · deep night"] = Default with { Background = "#160E08", Toolbar = "#0B0704", Selection = "#33251C", TextColor = "#FFF5E1", Accent = "#F3D6AA", Separator = "#9D8063", Typography = new WorkspaceTypography("Aptos", "IM FELL English", "Aptos", "EB Garamond", "Courier Prime") },
            ["Scriptorium · early dawn"] = Default with { Background = "#B5A08C", Toolbar = "#D3BEA6", Selection = "#EBDDCA", TextColor = "#32261B", Accent = "#4E3421", Separator = "#A88F78", Typography = new WorkspaceTypography("Aptos", "IM FELL English", "Aptos", "EB Garamond", "Courier Prime") },
            ["Scriptorium · late dawn"] = Default with { Background = "#DBCCB6", Toolbar = "#EDE2CE", Selection = "#FCF4E5", TextColor = "#392D23", Accent = "#65472F", Separator = "#C0AC94", Typography = new WorkspaceTypography("Aptos", "IM FELL English", "Aptos", "EB Garamond", "Courier Prime") },
            ["Scriptorium · late dusk"] = Default with { Background = "#5E4C3C", Toolbar = "#44382A", Selection = "#34281E", TextColor = "#FFF7E8", Accent = "#FFE3BD", Separator = "#B19B83", Typography = new WorkspaceTypography("Aptos", "IM FELL English", "Aptos", "EB Garamond", "Courier Prime") },
            ["Scriptorium · early dusk"] = Default with { Background = "#7A654F", Toolbar = "#574532", Selection = "#403126", TextColor = "#FFFFF5", Accent = "#FFF0D6", Separator = "#C6AC91", Typography = new WorkspaceTypography("Aptos", "IM FELL English", "Aptos", "EB Garamond", "Courier Prime") },
            ["Editorial slate · soft daylight"] = Default with { Background = "#E7EEF5", Toolbar = "#F7FAFE", Selection = "#D6E3F0", TextColor = "#243443", Accent = "#385B7D", Separator = "#9AAFC5", Typography = new WorkspaceTypography("Source Sans 3", "Newsreader", "Source Sans 3", "Newsreader", "Source Code Pro") },
            ["Editorial slate · brilliant daylight"] = Default with { Background = "#FCFEFF", Toolbar = "#EDF5FC", Selection = "#E1ECF7", TextColor = "#203343", Accent = "#33597A", Separator = "#B0C4D8", Typography = new WorkspaceTypography("Source Sans 3", "Newsreader", "Source Sans 3", "Newsreader", "Source Code Pro") },
            ["Editorial slate · deep night"] = Default with { Background = "#08111B", Toolbar = "#040A10", Selection = "#233448", TextColor = "#F0F7FF", Accent = "#C7E3FF", Separator = "#6F8EAB", Typography = new WorkspaceTypography("Source Sans 3", "Newsreader", "Source Sans 3", "Newsreader", "Source Code Pro") },
            ["Editorial slate · early dawn"] = Default with { Background = "#9DAEC1", Toolbar = "#BDCCDD", Selection = "#DDE7F1", TextColor = "#203141", Accent = "#26394F", Separator = "#899EB7", Typography = new WorkspaceTypography("Source Sans 3", "Newsreader", "Source Sans 3", "Newsreader", "Source Code Pro") },
            ["Editorial slate · late dawn"] = Default with { Background = "#CCD9E7", Toolbar = "#E3ECF4", Selection = "#F3F8FD", TextColor = "#253747", Accent = "#385B7B", Separator = "#A7BAD0", Typography = new WorkspaceTypography("Source Sans 3", "Newsreader", "Source Sans 3", "Newsreader", "Source Code Pro") },
            ["Editorial slate · late dusk"] = Default with { Background = "#414F60", Toolbar = "#303E50", Selection = "#232F3E", TextColor = "#F5FAFF", Accent = "#E0EBFC", Separator = "#819AB2", Typography = new WorkspaceTypography("Source Sans 3", "Newsreader", "Source Sans 3", "Newsreader", "Source Code Pro") },
            ["Editorial slate · early dusk"] = Default with { Background = "#5A7185", Toolbar = "#40536A", Selection = "#2D3F55", TextColor = "#FFFFFF", Accent = "#EDF7FF", Separator = "#A9C0D5", Typography = new WorkspaceTypography("Source Sans 3", "Newsreader", "Source Sans 3", "Newsreader", "Source Code Pro") },
            ["OLED terminal · soft daylight"] = Default with { Background = "#E6F0E8", Toolbar = "#F5FBF5", Selection = "#D7E9DA", TextColor = "#21362A", Accent = "#395C43", Separator = "#9CB7A1", Typography = new WorkspaceTypography("IBM Plex Sans", "Bahnschrift", "Consolas", "IBM Plex Sans", "Cascadia Code") },
            ["OLED terminal · brilliant daylight"] = Default with { Background = "#FBFFFB", Toolbar = "#EDF7EF", Selection = "#E2F0E4", TextColor = "#203326", Accent = "#335B3E", Separator = "#B2C9B4", Typography = new WorkspaceTypography("IBM Plex Sans", "Bahnschrift", "Consolas", "IBM Plex Sans", "Cascadia Code") },
            ["OLED terminal · soft night"] = Default with { Background = "#253A2C", Toolbar = "#172A1F", Selection = "#3B5140", TextColor = "#F0F9F2", Accent = "#C4F3D0", Separator = "#779C81", Typography = new WorkspaceTypography("IBM Plex Sans", "Bahnschrift", "Consolas", "IBM Plex Sans", "Cascadia Code") },
            ["OLED terminal · early dawn"] = Default with { Background = "#A1B49F", Toolbar = "#C0D2C0", Selection = "#E0EDE0", TextColor = "#233225", Accent = "#283D2C", Separator = "#8CA48C", Typography = new WorkspaceTypography("IBM Plex Sans", "Bahnschrift", "Consolas", "IBM Plex Sans", "Cascadia Code") },
            ["OLED terminal · late dawn"] = Default with { Background = "#CCDCCB", Toolbar = "#E2EEE1", Selection = "#F3F9F0", TextColor = "#273B2A", Accent = "#3D5D41", Separator = "#A4BDA4", Typography = new WorkspaceTypography("IBM Plex Sans", "Bahnschrift", "Consolas", "IBM Plex Sans", "Cascadia Code") },
            ["OLED terminal · late dusk"] = Default with { Background = "#455641", Toolbar = "#314332", Selection = "#233223", TextColor = "#F6FFF3", Accent = "#DAF7D9", Separator = "#87A58A", Typography = new WorkspaceTypography("IBM Plex Sans", "Bahnschrift", "Consolas", "IBM Plex Sans", "Cascadia Code") },
            ["OLED terminal · early dusk"] = Default with { Background = "#5E7459", Toolbar = "#40563E", Selection = "#2E402D", TextColor = "#FFFFF7", Accent = "#EBFDE9", Separator = "#A5BFA6", Typography = new WorkspaceTypography("IBM Plex Sans", "Bahnschrift", "Consolas", "IBM Plex Sans", "Cascadia Code") },
            ["OLED indigo ink · soft daylight"] = Default with { Background = "#EAEAF8", Toolbar = "#F8F8FF", Selection = "#DFDFF3", TextColor = "#2C2D46", Accent = "#494882", Separator = "#A4A5CB", Typography = new WorkspaceTypography("Inter", "Constantia", "JetBrains Mono", "Constantia", "JetBrains Mono") },
            ["OLED indigo ink · brilliant daylight"] = Default with { Background = "#FDFDFF", Toolbar = "#F1F1FC", Selection = "#E8E8FA", TextColor = "#282941", Accent = "#494882", Separator = "#B7B8D9", Typography = new WorkspaceTypography("Inter", "Constantia", "JetBrains Mono", "Constantia", "JetBrains Mono") },
            ["OLED indigo ink · soft night"] = Default with { Background = "#2A2A42", Toolbar = "#1B1B30", Selection = "#3F3F5C", TextColor = "#F5F2FF", Accent = "#D7D8FF", Separator = "#8C8DB5", Typography = new WorkspaceTypography("Inter", "Constantia", "JetBrains Mono", "Constantia", "JetBrains Mono") },
            ["OLED indigo ink · early dawn"] = Default with { Background = "#A4A4C5", Toolbar = "#C1C1DD", Selection = "#E2E2F4", TextColor = "#25253E", Accent = "#34335C", Separator = "#8D8EB5", Typography = new WorkspaceTypography("Inter", "Constantia", "JetBrains Mono", "Constantia", "JetBrains Mono") },
            ["OLED indigo ink · late dawn"] = Default with { Background = "#D0D1E9", Toolbar = "#E4E4F6", Selection = "#F6F6FD", TextColor = "#303047", Accent = "#4F4D80", Separator = "#A9A9D0", Typography = new WorkspaceTypography("Inter", "Constantia", "JetBrains Mono", "Constantia", "JetBrains Mono") },
            ["OLED indigo ink · late dusk"] = Default with { Background = "#4B4C6A", Toolbar = "#35374F", Selection = "#28293E", TextColor = "#FAF7FF", Accent = "#E7E6FF", Separator = "#9597BF", Typography = new WorkspaceTypography("Inter", "Constantia", "JetBrains Mono", "Constantia", "JetBrains Mono") },
            ["OLED indigo ink · early dusk"] = Default with { Background = "#696C8B", Toolbar = "#484C6C", Selection = "#343753", TextColor = "#FFFFFF", Accent = "#F4F2FF", Separator = "#B0B2D4", Typography = new WorkspaceTypography("Inter", "Constantia", "JetBrains Mono", "Constantia", "JetBrains Mono") },
            ["Quill and vellum · soft daylight"] = Default with { Background = "#F1E9DB", Toolbar = "#FCF6E8", Selection = "#E7D9BE", TextColor = "#3B3023", Accent = "#684A2A", Separator = "#C0A888", Typography = new WorkspaceTypography("Candara", "Alegreya SC", "Candara", "Alegreya", "Courier Prime") },
            ["Quill and vellum · brilliant daylight"] = Default with { Background = "#FFFDF5", Toolbar = "#F9F0DF", Selection = "#F0E3C9", TextColor = "#382D20", Accent = "#64482C", Separator = "#D0B798", Typography = new WorkspaceTypography("Candara", "Alegreya SC", "Candara", "Alegreya", "Courier Prime") },
            ["Quill and vellum · deep night"] = Default with { Background = "#130D07", Toolbar = "#090603", Selection = "#33281E", TextColor = "#FFF4DC", Accent = "#F4D5A2", Separator = "#9D7D5C", Typography = new WorkspaceTypography("Candara", "Alegreya SC", "Candara", "Alegreya", "Courier Prime") },
            ["Quill and vellum · early dawn"] = Default with { Background = "#B3A18C", Toolbar = "#D1BDA5", Selection = "#E8DCC6", TextColor = "#30271E", Accent = "#3E2D1D", Separator = "#A59177", Typography = new WorkspaceTypography("Candara", "Alegreya SC", "Candara", "Alegreya", "Courier Prime") },
            ["Quill and vellum · late dawn"] = Default with { Background = "#DCCBB5", Toolbar = "#EEE2CE", Selection = "#FBF3E5", TextColor = "#3B3024", Accent = "#63482C", Separator = "#BFA990", Typography = new WorkspaceTypography("Candara", "Alegreya SC", "Candara", "Alegreya", "Courier Prime") },
            ["Quill and vellum · late dusk"] = Default with { Background = "#5B4C3B", Toolbar = "#43372A", Selection = "#30261D", TextColor = "#FFF7E6", Accent = "#FFE5B9", Separator = "#AC9679", Typography = new WorkspaceTypography("Candara", "Alegreya SC", "Candara", "Alegreya", "Courier Prime") },
            ["Quill and vellum · early dusk"] = Default with { Background = "#79664F", Toolbar = "#574634", Selection = "#403327", TextColor = "#FFFFF3", Accent = "#FFF0D1", Separator = "#C4AF90", Typography = new WorkspaceTypography("Candara", "Alegreya SC", "Candara", "Alegreya", "Courier Prime") },
            ["OLED heather · soft daylight"] = Default with { Background = "#F1E8F6", Toolbar = "#FCF5FD", Selection = "#E8D9F0", TextColor = "#392D47", Accent = "#67497F", Separator = "#BCA5CF", Typography = new WorkspaceTypography("Lato", "Josefin Sans", "Inconsolata", "Lato", "Inconsolata") },
            ["OLED heather · brilliant daylight"] = Default with { Background = "#FFFCFF", Toolbar = "#F7EFFA", Selection = "#EFE2F6", TextColor = "#342641", Accent = "#64447A", Separator = "#CBB6D8", Typography = new WorkspaceTypography("Lato", "Josefin Sans", "Inconsolata", "Lato", "Inconsolata") },
            ["OLED heather · soft night"] = Default with { Background = "#33283F", Toolbar = "#251B31", Selection = "#493853", TextColor = "#FFF1FF", Accent = "#E8D4F8", Separator = "#9C86AD", Typography = new WorkspaceTypography("Lato", "Josefin Sans", "Inconsolata", "Lato", "Inconsolata") },
            ["OLED heather · early dawn"] = Default with { Background = "#B0A4C1", Toolbar = "#CDBDD8", Selection = "#E8DDF0", TextColor = "#32263F", Accent = "#4B345D", Separator = "#9E8BB0", Typography = new WorkspaceTypography("Lato", "Josefin Sans", "Inconsolata", "Lato", "Inconsolata") },
            ["OLED heather · late dawn"] = Default with { Background = "#D9CFE6", Toolbar = "#EEE4F4", Selection = "#FAF3FC", TextColor = "#3A2C46", Accent = "#684D7C", Separator = "#B9A8CB", Typography = new WorkspaceTypography("Lato", "Josefin Sans", "Inconsolata", "Lato", "Inconsolata") },
            ["OLED heather · late dusk"] = Default with { Background = "#5C4D68", Toolbar = "#43354F", Selection = "#30263C", TextColor = "#FFF5FF", Accent = "#F0DDFF", Separator = "#A78FB7", Typography = new WorkspaceTypography("Lato", "Josefin Sans", "Inconsolata", "Lato", "Inconsolata") },
            ["OLED heather · early dusk"] = Default with { Background = "#786587", Toolbar = "#574768", Selection = "#40334D", TextColor = "#FFFBFF", Accent = "#FFF1FF", Separator = "#C4B2CF", Typography = new WorkspaceTypography("Lato", "Josefin Sans", "Inconsolata", "Lato", "Inconsolata") },
    };

    // Keep old saved colors resolvable even after their gallery companion receives individual design.
    private static readonly Dictionary<(string, string, string, string, string, string), string> LegacyColorAliases = new();

    internal static int ReviewedThemeCompanionCount => ReviewedThemeCompanions.Count;

    /// <summary>Completes every named family without modifying or reordering authored presets.</summary>
    internal static IReadOnlyList<(string Name, string Category, WorkspacePreferences Colors)> Palettes { get; } = CompleteThemeFamilies();

    private static readonly HashSet<string> LegacyCompanionNames = Palettes.Skip(AuthoredPaletteCount).Where(item => !ReviewedThemeCompanions.ContainsKey(item.Name)).Select(item => item.Name).ToHashSet(StringComparer.Ordinal);

    private static readonly Dictionary<(string, string, string, string, string, string), string> PaletteNamesByColor =
        Palettes.ToDictionary(palette => palette.Colors.PaletteColorKey(), palette => palette.Name);

    /// <summary>Case-insensitive, six-role identity key, independent of presentation settings.</summary>
    private (string, string, string, string, string, string) PaletteColorKey() =>
        (Background.ToUpperInvariant(), Toolbar.ToUpperInvariant(), Selection.ToUpperInvariant(),
         TextColor.ToUpperInvariant(), Accent.ToUpperInvariant(), Separator.ToUpperInvariant());

    /// <summary>Materializes missing companions once, preserving source category and typography. Seed order and color math are stable.</summary>
    private static IReadOnlyList<(string Name, string Category, WorkspacePreferences Colors)> CompleteThemeFamilies()
    {
        var result = AuthoredPalettes.ToList();
        var colors = result.Select(palette => palette.Colors.PaletteColorKey()).ToHashSet();
        var names = result.Select(palette => palette.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var group in AuthoredPalettes.Select((palette, index) => (Palette: palette, Index: index))
            .GroupBy(item => ThemeFamilyName(item.Palette.Name, item.Palette.Category), StringComparer.Ordinal))
        {
            var seed = group.First();
            var occupied = group.Select(item => item.Palette.Colors.PaletteSubphase).ToHashSet(StringComparer.Ordinal);
            for (int phase = 0; phase < ThemeVariantPhases.Length; phase++)
            {
                if (occupied.Contains(ThemeVariantPhases[phase])) continue;
                if (seed.Index >= LegacyThemeCompletionBoundary)
                    throw new InvalidOperationException("New theme family must explicitly define all eight appearances: " + group.Key);
                string name = group.Key + " · " + ThemeVariantSuffixes[phase];
                if (!names.Add(name)) throw new InvalidOperationException("Duplicate theme variant name: " + name);
                WorkspacePreferences? candidate = null;
                for (int attempt = 0; attempt < 100; attempt++)
                {
                    var proposed = CreateThemeVariant(seed.Palette.Colors, seed.Index, phase, attempt);
                    if (!proposed.IsValid || proposed.PaletteSubphase != ThemeVariantPhases[phase])
                        throw new InvalidOperationException("Invalid theme variant: " + name);
                    if (!colors.Add(proposed.PaletteColorKey())) continue;
                    candidate = proposed;
                    break;
                }
                if (candidate is null) throw new InvalidOperationException("Could not produce unique theme variant: " + name);
                if (ReviewedThemeCompanions.TryGetValue(name, out var reviewed))
                {
                    if (!reviewed.IsValid || reviewed.PaletteSubphase != ThemeVariantPhases[phase] || !colors.Add(reviewed.PaletteColorKey()))
                        throw new InvalidOperationException("Invalid or duplicate individually designed companion: " + name);
                    LegacyColorAliases.Add(candidate.PaletteColorKey(), name);
                    candidate = reviewed;
                }
                result.Add((name, seed.Palette.Category, candidate));
            }
        }
        return result.AsReadOnly();
    }

    /// <summary>Translates a seed palette to six contrast-qualified color roles at the requested luminance subdivision.</summary>
    private static WorkspacePreferences CreateThemeVariant(WorkspacePreferences seed, int index, int phase, int attempt)
    {
        double[][] targets =
        {
            new[] { .83, .91, .74, .035, .07, .33 },
            new[] { .975, .91, .82, .035, .07, .35 },
            new[] { .006, .003, .030, .91, .70, .24 },
            new[] { .03, .015, .07, .91, .74, .27 },
            new[] { .34, .42, .52, .012, .023, .20 },
            new[] { .60, .68, .75, .025, .06, .30 },
            new[] { .08, .055, .035, .92, .74, .31 },
            new[] { .14, .095, .065, .94, .86, .37 }
        };
        double[] target = targets[phase];
        double offset = ((index * 37L + phase * 19 + attempt * 13) % 101 - 50) / 50.0;
        target[0] += offset * (phase == 2 ? .0007 : phase == 3 ? .004 : .008);
        target[4] += offset * .009;
        target[5] += offset * .055;
        var accent = ThemeRgb.Parse(seed.Accent);
        return seed with
        {
            Background = ThemeRgb.Parse(seed.Background).Blend(accent, .23).AtLuminance(target[0]),
            Toolbar = ThemeRgb.Parse(seed.Toolbar).Blend(accent, .25).AtLuminance(target[1]),
            Selection = ThemeRgb.Parse(seed.Selection).Blend(accent, .34).AtLuminance(target[2]),
            TextColor = ThemeRgb.Parse(seed.TextColor).Blend(accent, .18).AtLuminance(target[3]),
            Accent = accent.AtLuminance(target[4]),
            Separator = ThemeRgb.Parse(seed.Separator).Blend(accent, .25).AtLuminance(target[5])
        };
    }

    /// <summary>Continuous sRGB interpolation followed by explicit, reproducible channel rounding.</summary>
    private readonly record struct ThemeRgb(double R, double G, double B)
    {
        internal static ThemeRgb Parse(string value) => new(Convert.ToInt32(value.Substring(1, 2), 16),
            Convert.ToInt32(value.Substring(3, 2), 16), Convert.ToInt32(value.Substring(5, 2), 16));

        internal ThemeRgb Blend(ThemeRgb other, double amount) => new(R + (other.R - R) * amount,
            G + (other.G - G) * amount, B + (other.B - B) * amount);

        private static double Linear(double value)
        {
            double normalized = value / 255;
            return normalized <= .04045 ? normalized / 12.92 : Math.Pow((normalized + .055) / 1.055, 2.4);
        }

        private double Brightness => .2126 * Linear(R) + .7152 * Linear(G) + .0722 * Linear(B);

        internal string AtLuminance(double target)
        {
            bool brighter = Brightness < target;
            var end = brighter ? new ThemeRgb(255, 255, 255) : new ThemeRgb(0, 0, 0);
            double lower = 0, upper = 1;
            for (int iteration = 0; iteration < 18; iteration++)
            {
                double middle = (lower + upper) / 2;
                if ((Blend(end, middle).Brightness < target) == brighter) lower = middle;
                else upper = middle;
            }
            var value = Blend(end, (lower + upper) / 2);
            return $"#{(int)Math.Floor(value.R + .5):X2}{(int)Math.Floor(value.G + .5):X2}{(int)Math.Floor(value.B + .5):X2}";
        }
    }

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
    internal string? PaletteName() => new[] { Background, Toolbar, Selection, TextColor, Accent, Separator }.All(IsColor) &&
        (PaletteNamesByColor.TryGetValue(PaletteColorKey(), out string? name) || LegacyColorAliases.TryGetValue(PaletteColorKey(), out name)) ? name : null;

    /// <summary>Tests a preset against the selected category and optional local search text.</summary>
    /// <param name="name">Preset name.</param>
    /// <param name="category">Preset category.</param>
    /// <param name="selectedCategory">Selected category, or null for all.</param>
    /// <param name="query">Name or category search text.</param>
    /// <returns>True when the preset should remain visible.</returns>
    internal static bool PaletteVisible(string name, string category, string? selectedCategory, string query) =>
        (selectedCategory is null || string.Equals(category, selectedCategory, StringComparison.OrdinalIgnoreCase)) &&
        FocusCompanion.ResourceSearchMatches(name + " " + category, query);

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
    /// <summary>Minimum and maximum layout zoom for application-owned workspace UI.</summary>
    internal const int MinimumWorkspaceZoom = 75, MaximumWorkspaceZoom = 125;
    /// <summary>Persisted global application UI scale in percent; independent of native application and browser page zoom.</summary>
    public int WorkspaceZoom { get; init; } = 100;
    /// <summary>Minimum and maximum zoom for the rendered notebook document.</summary>
    internal const int MinimumNotebookPreviewZoom = 75, MaximumNotebookPreviewZoom = 200;
    /// <summary>Independent rendered notebook zoom in percent.</summary>
    public int NotebookPreviewZoom { get; init; } = 100;
    /// <summary>Workspace scale for reflow and modal dialog layout.</summary>
    internal double WorkspaceZoomFactor => WorkspaceZoom / 100.0;
    /// <summary>Moves a percentage by one increment or resets it, respecting its own bounds.</summary>
    internal static int ZoomStep(int current, string action, int minimum, int maximum, int step) =>
        Math.Clamp(action switch { "out" => current - step, "in" => current + step, "reset" => 100, _ => current }, minimum, maximum);

    /// <summary>Independent base size for notebook controls and Markdown source.</summary>
    public int NotebookFontSize { get; init; } = 14;

    /// <summary>Use plain, readable fonts in rendered notes without changing theme or source fonts.</summary>
    public bool PlainNotebookPreview { get; init; }

    /// <summary>Notebook controls stay readable independently of the chosen source text size.</summary>
    internal int NotebookChromeSize => Math.Clamp(NotebookFontSize, 13, 16);

    /// <summary>Rendered prose scales from its own 14-DIP reference, independently of source text size.</summary>
    internal double NotebookRenderSize => 14.0 * NotebookPreviewZoom / 100.0;

    /// <summary>Resolves the optional notebook-only reading font roles.</summary>
    internal WorkspaceTypography NotebookRenderTypography(WorkspaceTypography effective) => PlainNotebookPreview
        ? effective with { Heading = "Segoe UI", Prose = "Segoe UI", Code = "Consolas" }
        : effective;

    /// <summary>Number of theme cards instantiated per gallery page.</summary>
    internal const int ThemePageSize = 24;

    /// <summary>Returns the zero-based gallery page for an item, with empty results on page zero.</summary>
    internal static int ThemePageFor(int index) => Math.Max(0, index) / ThemePageSize;
    /// <summary>Whether native local spelling assistance is enabled in the notebook editor.</summary>
    public bool NotebookSpellCheck { get; init; } = true;
    /// <summary>Whether to show application icons alongside their labels.</summary>
    public bool ShowIcons { get; init; } = true;
    /// <summary>Whether to show the quick thought-capture button.</summary>
    public bool ShowQuickCapture { get; init; } = true;
    /// <summary>Whether to show a self-reported progress strip.</summary>
    public bool ShowProgressStrip { get; init; } = true;
    /// <summary>Whether the header displays real-world local time independently of session durations.</summary>
    public bool ShowLocalClock { get; init; } = true;
    /// <summary>Whether to display the local clock using twenty-four-hour notation.</summary>
    public bool LocalClock24Hour { get; init; }
    /// <summary>Whether the header clock includes seconds.</summary>
    public bool LocalClockSeconds { get; init; }
    /// <summary>Uses Windows regional time formatting, including custom day-period designators.</summary>
    public bool FollowWindowsClock { get; init; } = true;
    /// <summary>Shows the short local date beneath the time.</summary>
    public bool ShowLocalDate { get; init; } = true;
    /// <summary>Shows the read-only system status area.</summary>
    public bool ShowSystemStatus { get; init; } = true;
    /// <summary>Shows the character picker independently of system status.</summary>
    public bool ShowEmojiPicker { get; init; } = true;
    /// <summary>Uses a concise system status button instead of all indicators in the header.</summary>
    public bool CompactSystemStatus { get; init; }

    /// <summary>Formats a supplied local time independently of the monotonic session clocks.</summary>
    internal string LocalClockText(DateTimeOffset local, System.Globalization.CultureInfo? culture = null)
    {
        culture ??= System.Globalization.CultureInfo.CurrentCulture;
        string format = FollowWindowsClock ? (LocalClockSeconds ? "T" : "t") :
            LocalClock24Hour ? (LocalClockSeconds ? "HH:mm:ss" : "HH:mm") : (LocalClockSeconds ? "h:mm:ss tt" : "h:mm tt");
        return local.ToString(format, culture);
    }
    /// <summary>Whether new sessions prefer a compact layout while a tool is open.</summary>
    public bool StartCompact { get; init; }
    /// <summary>Whether future sessions filter additional foreground distraction shortcuts.</summary>
    public bool ExtendedShortcuts { get; init; }
    /// <summary>Whether future sessions mask standalone Windows-key Start menu activation.</summary>
    public bool MaskWindowsKey { get; init; }
    /// <summary>Opt-in original-inspired embedded browser developer-tools preference for the next session.</summary>
    public bool LegacyLocalKeys { get; init; }
    /// <summary>Explicit opt-in to recording future sessions by default.</summary>
    public bool RecordHistoryByDefault { get; init; }
    /// <summary>Explicit local speech preference for newly started task sessions.</summary>
    public bool SpokenRemindersByDefault { get; init; }
    /// <summary>Working minutes between voluntary intention reminders; zero disables them.</summary>
    public int IntentionReminderMinutes { get; init; } = 20;
    /// <summary>Optional visual comfort mode, independent of the theme and task.</summary>
    public string ComfortMode { get; init; } = "Off";
    /// <summary>Requested visual adjustment strength, in percent.</summary>
    public int ComfortStrength { get; init; } = 30;
    /// <summary>Reading tint hue, in opaque RGB notation.</summary>
    public string ComfortTint { get; init; } = "#E6C890";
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

    /// <summary>Derives native control appearance from the actual palette polarity, not a saved theme name.
    /// Invalid in-progress colors retain the dark fallback until a valid palette is accepted.</summary>
    internal bool UsesLightControls => IsColor(Background) && IsColor(TextColor) && Luminance(Background) > Luminance(TextColor);

    /// <summary>Relative brightness of valid base colors; invalid drafts sort first without parsing exceptions.</summary>
    internal double PaletteBrightness => IsColor(Background) ? Luminance(Background) : 0;

    /// <summary>Three-way gallery classification independent of native Fluent control polarity.
    /// Intermediate backgrounds have 6.5–70% relative luminance, with either light or dark text.</summary>
    internal string PaletteAppearance => !IsColor(Background) || !IsColor(TextColor) ? "Custom" :
        PaletteBrightness is >= .065 and <= .70 ? "Twilight" : UsesLightControls ? "Light" : "Dark";

    /// <summary>Detailed brightness category independent of the named theme collection.</summary>
    internal string PalettePhase => PaletteAppearance == "Twilight" ? (UsesLightControls ? "Twilight dawn" : "Twilight dusk") : PaletteAppearance;

    /// <summary>Matches a detailed gallery filter while retaining the combined Twilight choice.</summary>
    internal bool MatchesAppearance(string? filter) => filter is null || filter == PaletteAppearance || filter == PalettePhase || filter == PaletteSubphase;

    /// <summary>Stable luminance subdivisions within the four permanent appearance phases.
    /// Thresholds are fixed at the 1,236-preset checkpoint and independent of gallery filters.</summary>
    internal string PaletteSubphase => PalettePhase switch
    {
        "Light" => PaletteBrightness < .93756 ? "Light · Soft daylight" : "Light · Brilliant daylight",
        "Dark" => PaletteBrightness < .01111 ? "Dark · Deep night" : "Dark · Soft night",
        "Twilight dawn" => PaletteBrightness < .4885 ? "Twilight dawn · Early dawn" : "Twilight dawn · Late dawn",
        "Twilight dusk" => PaletteBrightness < .10163 ? "Twilight dusk · Late dusk" : "Twilight dusk · Early dusk",
        _ => PalettePhase
    };

    /// <summary>Minimum of the six required foreground and surface contrast pairs, or zero for invalid colors.</summary>
    internal double MinimumTextContrast
    {
        get
        {
            string[] foregrounds = { TextColor, Accent };
            string[] surfaces = { Background, Toolbar, Selection };
            if (foregrounds.Concat(surfaces).Any(color => !IsColor(color))) return 0;
            return foregrounds.SelectMany(foreground => surfaces.Select(surface =>
            {
                double first = Luminance(foreground), second = Luminance(surface);
                return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
            })).Min();
        }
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

    /// <summary>Projects a temporary visual comfort palette, preserving accepted colors and contrast.
    /// This modifies only workspace brushes, never device gamma, foreign windows or browser content.</summary>
    /// <param name="appliedStrength">Actual strength after reducing the request if contrast would be lost.</param>
    /// <returns>Effective presentation colors, not a new saved theme.</returns>
    internal WorkspacePreferences ComfortPalette(out int appliedStrength)
    {
        appliedStrength = 0;
        if (!IsValid || ComfortMode == "Off" || ComfortStrength == 0)
            return this;
        static int Channel(string color, int offset) => Convert.ToInt32(color.Substring(offset, 2), 16);
        for (int strength = ComfortStrength; strength > 0; strength--)
        {
            double amount = strength / 100.0;
            string Adjust(string color)
            {
                int red = Channel(color, 1), green = Channel(color, 3), blue = Channel(color, 5);
                if (ComfortMode == "Reading tint")
                {
                    red = (int)Math.Round(red * (1 - amount) + Channel(ComfortTint, 1) * amount);
                    green = (int)Math.Round(green * (1 - amount) + Channel(ComfortTint, 3) * amount);
                    blue = (int)Math.Round(blue * (1 - amount) + Channel(ComfortTint, 5) * amount);
                }
                else
                {
                    green = (int)Math.Round(green * (1 - amount * .18));
                    blue = (int)Math.Round(blue * (1 - amount * .75));
                }
                return $"#{red:X2}{green:X2}{blue:X2}";
            }
            var candidate = this with
            {
                Background = Adjust(Background), Toolbar = Adjust(Toolbar), Selection = Adjust(Selection),
                TextColor = Adjust(TextColor), Accent = Adjust(Accent), Separator = Adjust(Separator)
            };
            if (candidate.IsValid && candidate.UsesLightControls == UsesLightControls)
            {
                appliedStrength = strength;
                return candidate;
            }
        }
        return this;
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
        WorkspaceZoom is >= MinimumWorkspaceZoom and <= MaximumWorkspaceZoom &&
        NotebookPreviewZoom is >= MinimumNotebookPreviewZoom and <= MaximumNotebookPreviewZoom &&
        IntentionReminderMinutes is >= 0 and <= 120 &&
        Typography is { IsValid: true } && FontOverrides is { IsValid: true } &&
        ComfortMode is ("Off" or "Reading tint" or "Blue light reduction") && ComfortStrength is >= 0 and <= 60 &&
        IsColor(ComfortTint) && IsColor(Separator) && new[] { Background, Toolbar, Selection }.All(surface =>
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
        Progress.Target is >= 0 and <= int.MaxValue && Progress.Completed is >= 0 and <= int.MaxValue &&
        Progress.CheckInMinutes is 0 or 15 or 25 or 45 or 60 &&
        Steps is not null && Steps.All(step => step is not null && !string.IsNullOrWhiteSpace(step.Text)) &&
        Parked is not null &&
        NotebookWorkspace.ValidPages(NotebookPages) &&
        NotebookRevisions is not null &&
        NotebookRevisions.All(revision => revision is { IsValid: true }) &&
        NotebookBookmarks is not null && NotebookBookmarks.All(mark => mark is { IsValid: true } &&
            (mark.PageId == Guid.Empty || NotebookPages.Any(page => page.Id == mark.PageId))) &&
        (ActiveNotebookPage == Guid.Empty || NotebookPages.Any(page => page.Id == ActiveNotebookPage)) &&
        DefinitionOfDone is not null;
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
    /// <summary>Presentation-only toolbar visibility; older descriptors default to visible.</summary>
    public bool Hidden { get; init; }
    /// <summary>Optional user-defined resource group; independent of tab order and pin state.</summary>
    public string Group { get; init; } = "";
    /// <summary>Optional presentation-only name, separate from the configured or live resource identity.</summary>
    public string DisplayName { get; init; } = "";
    /// <summary>Gets the visible name, falling back to the original name.</summary>
    internal string VisibleName => string.IsNullOrWhiteSpace(DisplayName) ? Name : DisplayName;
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
    /// <summary>Validates supported targets and presentation metadata without creating a view.</summary>
    internal bool IsValid => !string.IsNullOrWhiteSpace(Name) &&
        !string.IsNullOrWhiteSpace(Target) && Target.Length <= 65536 &&
        Group is not null && DisplayName is not null && (Width is null || Width.Value >= MinimumWidth && Width.Value <= MaximumWidth) &&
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

    /// <summary>Loads explicit local advertising preferences without retaining request history.</summary>
    internal BrowserAdPreferences LoadBrowserAdPreferences()
    {
        string path = Path.Combine(DirectoryPath, "browser-ad-block.json");
        if (!File.Exists(path)) return BrowserAdPreferences.Default;
        using var stream = File.OpenRead(path);
        var value = JsonSerializer.Deserialize<BrowserAdPreferences>(stream);
        return value is { IsValid: true } ? value : throw new FormatException("Invalid browser ad preferences.");
    }

    /// <summary>Atomically saves explicit advertising preferences only.</summary>
    internal void SaveBrowserAdPreferences(BrowserAdPreferences value)
    {
        if (!value.IsValid) throw new ArgumentException("Invalid browser ad preferences.", nameof(value));
        Write(Path.Combine(DirectoryPath, "browser-ad-block.json"), value);
    }

    /// <summary>Loads only explicitly saved website appearance and reading profiles.</summary>
    internal BrowserSiteProfile[] LoadBrowserSiteProfiles()
    {
        string path = Path.Combine(DirectoryPath, "browser-site-profiles.json");
        if (!File.Exists(path)) return Array.Empty<BrowserSiteProfile>();
        using var stream = File.OpenRead(path);
        var items = JsonSerializer.Deserialize<BrowserSiteProfile[]>(stream) ?? throw new FormatException("Invalid website profiles.");
        if (items.Any(item => item is null || !item.IsValid) ||
            items.Select(item => item.Origin).Distinct(StringComparer.OrdinalIgnoreCase).Count() != items.Length)
            throw new FormatException("Invalid website profiles.");
        return items.Select(item => item with { Appearance = item.Appearance.Normalize(), Reading = item.Reading.Normalize() }).ToArray();
    }

    /// <summary>Atomically saves explicit exact-origin preferences, never visited-page data.</summary>
    internal void SaveBrowserSiteProfiles(BrowserSiteProfile[] items)
    {
        if (items.Any(item => item is null || !item.IsValid) ||
            items.Select(item => item.Origin).Distinct(StringComparer.OrdinalIgnoreCase).Count() != items.Length)
            throw new ArgumentException("Invalid website profiles.", nameof(items));
        Write(Path.Combine(DirectoryPath, "browser-site-profiles.json"), items);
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

    /// <summary>Reads explicitly saved task-local notebook templates, never treating ordinary pages as templates automatically.</summary>
    /// <param name="task">Existing configured task identity.</param>
    /// <returns>Validated saved snapshots, or an empty catalogue when not yet created.</returns>
    internal NotebookTemplate[] LoadNotebookTemplates(string task)
    {
        string path = TaskPath(task, "notebook-templates-v1");
        if (!File.Exists(path))
            return Array.Empty<NotebookTemplate>();
        NotebookTemplate[]? templates = JsonSerializer.Deserialize<NotebookTemplate[]>(File.ReadAllText(path));
        if (templates is null || !NotebookTemplate.ValidCatalogue(templates) ||
            templates.Any(item => NotebookTemplates.BuiltIn.Any(factory => factory.Id == item.Id)))
            throw new FormatException("Invalid saved notebook templates.");
        return templates;
    }

    /// <summary>Atomically writes a validated task-local catalogue; ordinary notebook content and history are not modified.</summary>
    /// <param name="task">Existing configured task identity.</param>
    /// <param name="templates">Explicitly accepted template snapshots, excluding built-ins.</param>
    internal void SaveNotebookTemplates(string task, NotebookTemplate[] templates)
    {
        if (!NotebookTemplate.ValidCatalogue(templates) ||
            templates.Any(item => NotebookTemplates.BuiltIn.Any(factory => factory.Id == item.Id)))
            throw new ArgumentException("Invalid saved notebook templates.", nameof(templates));
        Write(TaskPath(task, "notebook-templates-v1"), templates);
    }

    /// <summary>Reads independent per-page writing goals for the configured task; old tasks need no migration.</summary>
    /// <param name="task">Existing configured task name.</param>
    /// <returns>Validated stored goals, or an empty collection when none have been saved.</returns>
    internal NotebookWritingTarget[] LoadNotebookWritingTargets(string task)
    {
        string path = TaskPath(task, "notebook-writing-targets-v1");
        if (!File.Exists(path))
            return Array.Empty<NotebookWritingTarget>();
        NotebookWritingTarget[]? goals = JsonSerializer.Deserialize<NotebookWritingTarget[]>(File.ReadAllText(path));
        return goals is not null && NotebookWritingTarget.ValidCatalogue(goals) ? goals :
            throw new FormatException("Invalid notebook writing targets.");
    }

    /// <summary>Atomically stores only explicitly accepted writing goals, independent of progress, source and revision history.</summary>
    /// <param name="task">Existing configured task name.</param>
    /// <param name="goals">Validated goals, including original notes and any recoverable page identities.</param>
    internal void SaveNotebookWritingTargets(string task, NotebookWritingTarget[] goals)
    {
        if (!NotebookWritingTarget.ValidCatalogue(goals))
            throw new ArgumentException("Invalid notebook writing targets.", nameof(goals));
        Write(TaskPath(task, "notebook-writing-targets-v1"), goals);
    }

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
        return value is not null && !string.IsNullOrWhiteSpace(value.Text) ?
            value : throw new FormatException("Invalid resume note.");
    }

    /// <summary>Stores a deliberately authored resume note, never the parking lot.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="text">Resume note.</param>
    internal void SaveHandoff(string task, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Enter a nonempty resume note.", nameof(text));
        Write(TaskPath(task, "handoff"), new FocusHandoff(text.Trim(), DateTimeOffset.Now));
    }

    /// <summary>Deletes the saved resume note.</summary>
    /// <param name="task">Task name.</param>
    internal void DeleteHandoff(string task) => File.Delete(TaskPath(task, "handoff"));

    /// <summary>Computes a safe, stable filename from the task name.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Checklist path.</returns>
    private string TemplatePath(string task) => TaskPath(task, "checklist");

    /// <summary>Reads explicitly saved local mixes without starting audio.</summary>
    internal AmbientMix[] LoadAmbientMixes()
    {
        string path = Path.Combine(DirectoryPath, "ambient-mixes.json");
        if (!File.Exists(path)) return Array.Empty<AmbientMix>();
        var mixes = JsonSerializer.Deserialize<AmbientMix[]>(File.ReadAllText(path));
        if (mixes is null || mixes.Any(mix => mix is not { IsValid: true }) ||
            mixes.Select(mix => mix.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != mixes.Length)
            throw new FormatException("Invalid saved soundscapes.");
        return mixes;
    }

    /// <summary>Atomically saves soundscape settings, excluding private local file paths.</summary>
    internal void SaveAmbientMixes(AmbientMix[] mixes)
    {
        if (mixes.Any(mix => mix is not { IsValid: true }) ||
            mixes.Select(mix => mix.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != mixes.Length)
            throw new ArgumentException("Invalid soundscapes.", nameof(mixes));
        Write(Path.Combine(DirectoryPath, "ambient-mixes.json"), mixes);
    }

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
