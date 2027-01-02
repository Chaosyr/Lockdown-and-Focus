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
    /// <summary>Resolves the same next action for the live header and the break snapshot.</summary>
    /// <param name="action">Explicit next action, if one is set.</param>
    /// <returns>The explicit action, first unchecked step, or an empty string.</returns>
    internal string ResolveNextAction(string action) => string.IsNullOrWhiteSpace(action)
        ? Steps.FirstOrDefault(step => !step.Completed)?.Text ?? ""
        : action;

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
internal sealed partial record WorkspacePreferences(int HeadingSize, int ContentMargin, bool ShowNextAction, bool ShowHelper, bool ShowClock)
{
    /// <summary>Offers an optional reminder after explicitly returning from a voluntary break.</summary>
    public bool ShowBreakReturn { get; init; }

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
    private static IReadOnlyList<(string Name, string Category, WorkspacePreferences Colors)> AuthoredPalettes { get; } = CreateAuthoredPalettes();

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
    private static readonly Dictionary<string, WorkspacePreferences> ReviewedThemeCompanions = CreateReviewedThemeCompanions();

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
            new[] { .14, .095, .065, .94, .86, .37 },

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

    /// <summary>Comfortable, Standard or Compact spacing preset independent of font size and workspace zoom.</summary>
    public string DensityPreset { get; init; } = WorkspaceDensity.DefaultName;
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
    /// <summary>Concise UI Automation status announcement verbosity: Off, Important, Standard or All.</summary>
    public string StatusAnnouncementLevel { get; init; } = "Standard";
    /// <summary>Supported persisted announcement verbosity labels.</summary>
    internal static readonly string[] StatusAnnouncementOptions = { "Off", "Important", "Standard", "All" };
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
    internal bool IsValid => HeadingSize is >= 18 and <= 48 && ContentMargin is >= 0 and <= 32 && WorkspaceDensity.IsValid(DensityPreset) &&
        (InstructionSize is null or (>= 16 and <= 48)) && MinimumInstructionSize is >= 16 and <= 48 && ToolbarTextSize is >= 10 and <= 24 &&
        IconSize is >= 16 and <= 48 && TabSpacing is >= 2 and <= 24 && TabVerticalSpacing is >= 2 and <= 12 &&
        DetailSize is >= 10 and <= 24 && FooterSize is >= 10 and <= 24 &&
        NotebookFontSize is >= MinimumNotebookFontSize and <= MaximumNotebookFontSize &&
        WorkspaceZoom is >= MinimumWorkspaceZoom and <= MaximumWorkspaceZoom &&
        NotebookPreviewZoom is >= MinimumNotebookPreviewZoom and <= MaximumNotebookPreviewZoom &&
        IntentionReminderMinutes is >= 0 and <= 120 &&
        StatusAnnouncementLevel is ("Off" or "Important" or "Standard" or "All") &&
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

/// <summary>Read-only projection of the saved task counters; does not load manuscript revisions.</summary>
/// <param name="Progress">Accepted numerical goal and next action.</param>
/// <param name="Steps">Accepted ordered checklist marks.</param>
internal sealed record TaskOverviewCheckpoint(FocusProgress Progress, FocusStep[] Steps)
{
    /// <summary>Validates the fields exposed by this projection, independently of the manuscript.</summary>
    internal bool IsValid => Progress is not null && Progress.Unit is not null && Progress.NextAction is not null &&
        Progress.Target >= 0 && Progress.Completed >= 0 &&
        (Progress.MinimumTarget is null || (Progress.MinimumTarget > 0 && Progress.MinimumTarget < Progress.Target)) &&
        Progress.CheckInMinutes is 0 or 15 or 25 or 45 or 60 &&
        Steps is not null && Steps.All(step => step is not null && !string.IsNullOrWhiteSpace(step.Text));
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
        (Progress.MinimumTarget is null || (Progress.MinimumTarget > 0 && Progress.MinimumTarget < Progress.Target)) &&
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
internal sealed partial class FocusLocalStore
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

    /// <summary>Reads only the checkpoint's progress and checklist, without populating or clearing the manuscript cache.</summary>
    /// <param name="task">Exact configured task name.</param>
    /// <returns>Saved summary, or empty counters when no checkpoint exists.</returns>
    internal TaskOverviewCheckpoint LoadTaskOverview(string task)
    {
        lock (checkpointGate)
        {
            string path = TaskPath(task, "task-checkpoint");
            try
            {
                using var stream = File.OpenRead(path);
                var summary = JsonSerializer.Deserialize<TaskOverviewCheckpoint>(stream);
                return summary is { IsValid: true } ? summary : throw new FormatException("Invalid saved task summary.");
            }
            catch (FileNotFoundException) { return new(FocusProgress.Empty, Array.Empty<FocusStep>()); }
            catch (DirectoryNotFoundException) { return new(FocusProgress.Empty, Array.Empty<FocusStep>()); }
        }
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

    /// <summary>Inspects the committed file and every linked batch under the writer lock, without touching the live cache.</summary>
    /// <param name="task">Exact task whose checkpoint should be inspected.</param>
    /// <returns>A point-in-time report, omitting page bodies and never promising a successful restore.</returns>
    internal string InspectCheckpoint(string task)
    {
        lock (checkpointGate)
        {
            string path = TaskPath(task, "task-checkpoint");
            try
            {
                using var source = File.OpenRead(path);
                using var document = JsonDocument.Parse(source);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                    return "Invalid checkpoint object. Recovery unverified.";
                if (document.RootElement.EnumerateObject().Any(field =>
                    field.Name.Equals("SchemaVersion", StringComparison.OrdinalIgnoreCase) ||
                    field.Name.Equals("Version", StringComparison.OrdinalIgnoreCase)))
                    return "Unrecognized version field. Recovery unverified. Preserve the original file.";
                var saved = new FocusLocalStore(DirectoryPath).LoadTaskCheckpoint(task)
                    ?? throw new FormatException("Checkpoint disappeared.");
                string format = saved.NotebookRevisionHead is not null ? "linked batches" :
                    saved.Notebook is null ? "combined legacy notes" : "inline history";
                return $"Schema version: unversioned ({format})\n" +
                    $"Checkpoint modified: {File.GetLastWriteTime(path):yyyy-MM-dd HH:mm:ss} local\n" +
                    $"Current pages: {1 + saved.NotebookPages.Length:N0}\n" +
                    $"Readable recovery versions: {saved.NotebookRevisions.Length:N0}\n" +
                    $"Latest retained revision: {saved.NotebookRevisions.FirstOrDefault()?.Label ?? "none"}\n" +
                    "No structural errors found in referenced records. Restore has not been tested.";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or FormatException)
            {
                return "Checkpoint or recovery data missing or unreadable. Recovery unverified.\n" + error.Message;
            }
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
    /// <param name="clearNotebookRevisions">Explicitly permits removal of retained revisions when the checkpoint has empty revision history.</param>
    /// <returns>A cleanup warning if old recovery files could not be deleted after saving; otherwise null.</returns>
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

    /// <summary>Task-local file categories that follow a renamed task identity.</summary>
    private static readonly string[] TaskDataKinds =
    {
        "task-checkpoint", "task-workspace", "task-palette", "notebook-templates-v1",
        "notebook-writing-targets-v1", "preset", "handoff", "checklist", "group-research-v1", "study-plan-v1"
    };

    /// <summary>Checks that a task rename can move all task-local data without overwriting existing files.</summary>
    /// <param name="oldTask">Original configured task name.</param>
    /// <param name="newTask">New configured task name.</param>
    /// <exception cref="ArgumentException">Either name is empty.</exception>
    /// <exception cref="IOException">Data for the new task name already exists in the local store.</exception>
    internal void ValidateTaskDataRename(string oldTask, string newTask)
    {
        string oldName = oldTask.Trim(), newName = newTask.Trim();
        if (oldName.Length == 0 || newName.Length == 0)
            throw new ArgumentException("Both task names are required.");
        if (string.Equals(oldName, newName, StringComparison.Ordinal) ||
            string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase))
            return;
        lock (checkpointGate)
            _ = TaskDataMoves(oldName, newName);
    }

    /// <summary>Moves every task-local record and recovery backup to the renamed task identity and updates the remembered task when it matches.</summary>
    /// <param name="oldTask">Original configured task name.</param>
    /// <param name="newTask">New configured task name.</param>
    /// <remarks>Case-only renames keep the same hash paths and update only the remembered name. Opt-in session history keeps the task name recorded at the time. No destination existing data is overwritten; partial move failures are rolled back.</remarks>
    /// <exception cref="ArgumentException">Either name is empty.</exception>
    /// <exception cref="IOException">Destination data exists, or a move failed after rollback.</exception>
    /// <exception cref="UnauthorizedAccessException">Access to a task-local path was denied.</exception>
    internal void MigrateTaskData(string oldTask, string newTask)
    {
        string oldName = oldTask.Trim(), newName = newTask.Trim();
        if (oldName.Length == 0 || newName.Length == 0)
            throw new ArgumentException("Both task names are required.");
        if (string.Equals(oldName, newName, StringComparison.Ordinal))
            return;
        lock (checkpointGate)
        {
            if (string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase))
            {
                UpdateRememberedTask(oldName, newName);
                return;
            }
            var moves = TaskDataMoves(oldName, newName);
            var completed = new List<(string Source, string Destination, bool IsDirectory)>();
            checkpointCache.Clear();
            try
            {
                foreach (var move in moves)
                {
                    if (move.IsDirectory)
                        Directory.Move(move.Source, move.Destination);
                    else
                        File.Move(move.Source, move.Destination);
                    completed.Add(move);
                }
                UpdateRememberedTask(oldName, newName);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                var rollbackErrors = new List<string>();
                for (int index = completed.Count - 1; index >= 0; index--)
                {
                    var move = completed[index];
                    try
                    {
                        if (move.IsDirectory)
                            Directory.Move(move.Destination, move.Source);
                        else
                            File.Move(move.Destination, move.Source);
                    }
                    catch (Exception rollback) when (rollback is IOException or UnauthorizedAccessException)
                    {
                        rollbackErrors.Add(rollback.Message);
                    }
                }
                if (rollbackErrors.Count > 0)
                    throw new IOException($"Task data migration failed and rollback was incomplete: {exception.Message} Rollback: {string.Join("; ", rollbackErrors)}", exception);
                throw new IOException($"Task data migration failed and was rolled back: {exception.Message}", exception);
            }
            finally { checkpointCache.Clear(); }
        }
    }

    /// <summary>Builds the task-local file and revision-directory moves for one rename after checking destinations.</summary>
    /// <param name="oldName">Original trimmed task name.</param>
    /// <param name="newName">New trimmed task name with a different invariant hash.</param>
    /// <returns>Existing sources paired with their renamed destinations.</returns>
    /// <exception cref="IOException">A destination file, backup or revision directory already exists.</exception>
    private List<(string Source, string Destination, bool IsDirectory)> TaskDataMoves(string oldName, string newName)
    {
        var moves = new List<(string Source, string Destination, bool IsDirectory)>();
        foreach (string kind in TaskDataKinds)
        {
            string oldPath = TaskPath(oldName, kind), newPath = TaskPath(newName, kind);
            EnsureTaskDataDestinationAvailable(newPath);
            EnsureTaskDataDestinationAvailable(newPath + ".bak");
            if (File.Exists(oldPath)) moves.Add((oldPath, newPath, false));
            if (File.Exists(oldPath + ".bak")) moves.Add((oldPath + ".bak", newPath + ".bak", false));
        }
        string oldRevisions = RevisionDirectory(oldName), newRevisions = RevisionDirectory(newName);
        if (Directory.Exists(newRevisions))
            throw new IOException($"Task data for \"{newName}\" already exists. No task data was moved.");
        if (Directory.Exists(oldRevisions)) moves.Add((oldRevisions, newRevisions, true));
        return moves;
    }

    /// <summary>Rejects a rename that would overwrite existing task-local data for the new identity.</summary>
    /// <param name="path">Candidate destination path.</param>
    /// <exception cref="IOException">The destination already exists.</exception>
    private static void EnsureTaskDataDestinationAvailable(string path)
    {
        if (File.Exists(path) || Directory.Exists(path))
            throw new IOException($"Task data for the new name already exists ({Path.GetFileName(path)}). No task data was moved.");
    }

    /// <summary>Updates the remembered task preference when it refers to the renamed task.</summary>
    /// <param name="oldName">Original trimmed task name.</param>
    /// <param name="newName">New trimmed task name.</param>
    private void UpdateRememberedTask(string oldName, string newName)
    {
        string path = Path.Combine(DirectoryPath, "last-task.json");
        if (!File.Exists(path)) return;
        string? stored = JsonSerializer.Deserialize<string>(File.ReadAllText(path));
        if (stored is not null && string.Equals(stored.Trim(), oldName, StringComparison.OrdinalIgnoreCase))
            Write(path, newName);
    }

    /// <summary>Derives an isolated filename without embedding the task name.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="kind">Internal record category.</param>
    /// <returns>Local record path.</returns>
    private string TaskPath(string task, string kind) => Path.Combine(DirectoryPath, kind + "-" +
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(task.Trim().ToUpperInvariant()))) + ".json");

    /// <summary>Reads optional research fields only on explicit request.</summary>
    /// <param name="task">Task identity.</param>
    /// <returns>Validated resource notes for the selected task.</returns>
    internal Dictionary<string, ResearchNote> LoadResearch(string task)
    {
        string path = TaskPath(task, "group-research-v1");
        try
        {
            var notes = JsonSerializer.Deserialize<Dictionary<string, ResearchNote>>(File.ReadAllText(path));
            if (notes is null || notes.Any(pair => pair.Key.Length != 64 || !pair.Key.All(Uri.IsHexDigit) ||
                pair.Value is not { Valid: true })) throw new FormatException("Invalid research notes. Check the backup before editing.");
            return notes;
        }
        catch (FileNotFoundException) { return new(); }
        catch (DirectoryNotFoundException) { return new(); }
    }

    /// <summary>Persists an explicit reorder in one write, preserving other groups and all note fields.</summary>
    /// <param name="task">Owning task.</param>
    /// <param name="ordered">Distinct keys and displayed snapshots in the requested order.</param>
    /// <exception cref="IOException">A resource disappeared or was edited during review.</exception>
    internal void OrderReading(string task, IReadOnlyList<KeyValuePair<string, ResearchNote>> ordered)
    {
        var notes = LoadResearch(task);
        if (ordered.Count < 2 || ordered.Select(pair => pair.Key).Distinct().Count() != ordered.Count ||
            ordered.Any(pair => pair.Value.QueueStage.Length == 0 || pair.Value.Status != ordered[0].Value.Status))
            throw new ArgumentException("Choose distinct resources in one reading stage.", nameof(ordered));
        int index = 0;
        foreach (var pair in ordered)
        {
            if (!notes.TryGetValue(pair.Key, out var saved) || saved != pair.Value)
                throw new IOException("Reading details changed. Reopen Groups.");
            notes[pair.Key] = saved with { ReadingOrder = ++index };
        }
        string path = TaskPath(task, "group-research-v1");
        File.Copy(path, path + ".bak", true);
        Write(path, notes);
    }

    /// <summary>Replaces one explicitly edited note while preserving unrelated records.</summary>
    /// <param name="task">Task identity.</param>
    /// <param name="key">Resource digest.</param>
    /// <param name="original">Fields shown at open.</param>
    /// <param name="draft">Accepted fields or empty to remove.</param>
    internal void SaveResearch(string task, string key, ResearchNote original, ResearchNote draft)
    {
        if (!draft.Valid || key.Length != 64 || !key.All(Uri.IsHexDigit)) throw new FormatException("Invalid research entry.");
        var notes = LoadResearch(task);
        if (notes.GetValueOrDefault(key, ResearchNote.Empty) != original)
            throw new IOException("This entry changed. Reopen Research before editing.");
        if (draft == ResearchNote.Empty) notes.Remove(key);
        else notes[key] = draft;
        string path = TaskPath(task, "group-research-v1");
        if (File.Exists(path)) File.Copy(path, path + ".bak", true);
        Write(path, notes);
    }


    /// <summary>Loads extra counters without touching earlier progress checkpoints.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated plan or an empty plan for a task without a file.</returns>
    internal StudyPlan LoadStudyPlan(string task)
    {
        string path = TaskPath(task, "study-plan-v1");
        try
        {
            var value = JsonSerializer.Deserialize<StudyPlan>(File.ReadAllText(path));
            return value is { Valid: true } ? value : throw new FormatException("Invalid study plan.");
        }
        catch (FileNotFoundException) { return StudyPlan.Empty; }
        catch (DirectoryNotFoundException) { return StudyPlan.Empty; }
    }

    /// <summary>Checks for intervening changes before replacing an accepted plan.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly accepted draft.</param>
    internal void SaveStudyPlan(string task, StudyPlan original, StudyPlan updated)
    {
        var current = LoadStudyPlan(task);
        if (current.Due != original.Due || current.Time != original.Time ||
            current.EstimatedRemainingMinutes != original.EstimatedRemainingMinutes || !current.Objectives.SequenceEqual(original.Objectives) ||
            current.ReadingLinks.Count != original.ReadingLinks.Count ||
            current.ReadingLinks.Any(pair => !original.ReadingLinks.TryGetValue(pair.Key, out Guid saved) || saved != pair.Value))
            throw new IOException("This plan changed. Reopen it to see the latest version.");
        if (!updated.Valid) throw new FormatException("Invalid study plan.");
        string path = TaskPath(task, "study-plan-v1");
        if (File.Exists(path)) File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }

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
