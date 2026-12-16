namespace Lockdown_and_Focus;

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
    /// <summary>Legacy tasks require no migration.</summary>
    internal static StudyPlan Empty => new(null, null, Array.Empty<StudyObjective>());

    /// <summary>Rejects inconsistent dates, malformed counters and ambiguous identifiers.</summary>
    internal bool Valid => (Time is null || Due.HasValue) && Objectives is not null &&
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
