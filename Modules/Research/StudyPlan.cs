using Lockdown_and_Focus.Planning;

namespace Lockdown_and_Focus.Research;

/// <summary>One optional task counter, independent of the primary checkpoint.</summary>
/// <param name="Id">Stable identity across edits.</param>
/// <param name="Unit">User-facing measure.</param>
/// <param name="Completed">Actual count, including work beyond the target.</param>
/// <param name="Target">Zero for open-ended tracking.</param>
internal sealed record StudyObjective(Guid Id, string Unit, int Completed, int Target)
{
    /// <summary>Compact accessible description in the user's own units.</summary>
    public string Summary => Target == 0 ? $"{Completed} {Unit} · open" :
        $"{Completed}/{Target} {Unit}" + (Completed >= Target ? " · reached" : "");

    /// <summary>Applies a correction without wrapping a counter or clipping it to its goal.</summary>
    /// <param name="delta">Signed correction.</param>
    /// <returns>Corrected counter.</returns>
    internal StudyObjective Adjust(int delta) => this with { Completed = (int)Math.Clamp((long)Completed + delta, 0, int.MaxValue) };
}

/// <summary>Task-local deadline in local wall time and additional numerical goals.</summary>
/// <param name="Due">Optional calendar date.</param>
/// <param name="Time">Optional local time on the due date.</param>
/// <param name="Objectives">Independent counters in creation order.</param>
internal sealed record StudyPlan(DateOnly? Due, TimeOnly? Time, StudyObjective[] Objectives)
{
    /// <summary>Optional user-entered remaining-time estimate in whole minutes; null when unset and never measured elapsed time.</summary>
    public int? EstimatedRemainingMinutes { get; init; }

    /// <summary>Human-readable entered estimate, explicitly distinct from measured session elapsed time.</summary>
    internal string EstimateSummary => EstimatedRemainingMinutes is int minutes
        ? (minutes >= 60 ? $"{minutes / 60} h" + (minutes % 60 > 0 ? $" {minutes % 60} min" : "") : $"{minutes} min")
        : "No estimate";

    /// <summary>Whether the user entered a remaining-time estimate.</summary>
    internal bool HasEstimate => EstimatedRemainingMinutes is not null;

    /// <summary>Whether any primary or additional target still has self-reported units remaining.</summary>
    public bool HasRemainingTarget => Objectives.Any(item => item.Target > 0 && item.Completed < item.Target);

    /// <summary>Page to objective identities. An empty objective ID means the task's primary progress slot.</summary>
    public Dictionary<Guid, Guid> ReadingLinks { get; init; } = new();

    /// <summary>Changes one association without touching counters, other pages, deadlines or source text.</summary>
    /// <param name="page">Page identity. Empty identifies the original Notes page.</param>
    /// <param name="target">Existing extra objective, empty for primary or null to unlink.</param>
    /// <returns>An independent snapshot with the updated association.</returns>
    internal StudyPlan WithReadingGoal(Guid page, Guid? target)
    {
        var links = new Dictionary<Guid, Guid>(ReadingLinks);
        if (target is Guid id)
        {
            if (id != Guid.Empty && !Objectives.Any(item => item.Id == id))
                throw new InvalidOperationException("That objective is no longer available.");
            links[page] = id;
        }
        else links.Remove(page);
        return this with { ReadingLinks = links };
    }

    /// <summary>Resolves a counter without matching a removed objective by label or list position.</summary>
    /// <param name="id">Linked objective identity or primary slot.</param>
    /// <param name="primary">Current checkpoint progress.</param>
    /// <returns>Current readout or an explicit missing-target message.</returns>
    internal string DescribeReadingGoal(Guid id, FocusProgress primary)
    {
        if (id != Guid.Empty)
            return Objectives.FirstOrDefault(item => item.Id == id)?.Summary ?? "Objective removed · relink or unlink";
        string unit = string.IsNullOrWhiteSpace(primary.Unit) ? "units" : primary.Unit;
        return "Primary · " + new StudyObjective(Guid.Empty, unit, primary.Completed, primary.Target).Summary;
    }

    /// <summary>Legacy tasks require no migration.</summary>
    internal static StudyPlan Empty => new(null, null, Array.Empty<StudyObjective>());

    /// <summary>Rejects inconsistent dates, malformed counters and ambiguous identifiers.</summary>
    internal bool Valid => (Time is null || Due.HasValue) && ReadingLinks is not null && Objectives is not null &&
        (EstimatedRemainingMinutes is null || EstimatedRemainingMinutes >= 0) &&
        Objectives.All(item => item is { Completed: >= 0, Target: >= 0 } && item.Id != Guid.Empty && !string.IsNullOrWhiteSpace(item.Unit)) &&
        Objectives.Select(item => item.Id).Distinct().Count() == Objectives.Length;

    /// <summary>Checks local calendar boundaries without manufacturing a midnight deadline.</summary>
    /// <param name="now">Current local date and time.</param>
    /// <returns>True after the date or selected time has passed.</returns>
    internal bool Overdue(DateTime now) => Due is DateOnly day && (day < DateOnly.FromDateTime(now) ||
        (day == DateOnly.FromDateTime(now) && Time is TimeOnly time && time < TimeOnly.FromDateTime(now)));

    /// <summary>Local display including the optional time only when explicitly set.</summary>
    internal string Deadline => Due is DateOnly day ? $"{day:d}" + (Time is TimeOnly t ? $" {t:t}" : "") : "No deadline";

    /// <summary>Returns an aggregate without summing incompatible units.</summary>
    internal string Summary => Objectives.All(item => item.Target == 0) ? $"{Objectives.Length} open-ended" :
        $"{Objectives.Count(item => item.Target > 0 && item.Completed >= item.Target)}/{Objectives.Count(item => item.Target > 0)} targets reached · {Objectives.Count(item => item.Target == 0)} open-ended";
}

/// <summary>Inclusive local calendar arithmetic independent of elapsed time and daylight saving transitions.</summary>
internal static class ReadingCalendarMath
{
    /// <summary>Counts complete weeks in one step and ignores duplicate or out-of-range exceptions.</summary>
    /// <param name="first">First local date.</param>
    /// <param name="last">Last local date, inclusive.</param>
    /// <param name="weekdays">Sunday through Saturday availability.</param>
    /// <param name="exclusions">Manually supplied dates off.</param>
    /// <returns>Calendar length, available workdays and additional excluded days.</returns>
    internal static (int Length, int Slots, int Removed) Count(DateTime first, DateTime last,
        IReadOnlyList<bool> weekdays, IEnumerable<DateTime> exclusions)
    {
        first = first.Date;
        last = last.Date;
        if (first > last || weekdays.Count != 7) throw new ArgumentException("Check dates and weekdays.");
        int length = (last - first).Days + 1;
        int slots = length / 7 * weekdays.Count(value => value) +
            Enumerable.Range(0, length % 7).Count(i => weekdays[(int)first.AddDays(i).DayOfWeek]);
        int removed = exclusions.Select(day => day.Date).Distinct()
            .Count(day => day >= first && day <= last && weekdays[(int)day.DayOfWeek]);
        return (length, slots - removed, removed);
    }
}
