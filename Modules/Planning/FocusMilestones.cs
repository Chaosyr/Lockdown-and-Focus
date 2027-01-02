using Lockdown_and_Focus.Session;

namespace Lockdown_and_Focus.Planning;

/// <summary>Session-local baseline for self-reported progress comparisons, not measured activity.</summary>
internal sealed class FocusMilestones
{
    /// <summary>Accepted progress checkpoint against which the current goal is compared.</summary>
    private FocusProgress baseline = FocusProgress.Empty;
    /// <summary>Copied checklist structure and completion baseline for the current comparison.</summary>
    private FocusStep[] steps = Array.Empty<FocusStep>();

    /// <summary>Starts at the accepted checkpoint rather than assuming zero progress.</summary>
    /// <param name="progress">Accepted self-reported goal state.</param>
    /// <param name="companion">Session companion containing the accepted checklist.</param>
    internal void Reset(FocusProgress progress, FocusCompanion companion)
    {
        baseline = progress;
        steps = companion.Steps.ToArray();
    }

    /// <summary>Resets incompatible comparison baselines when a goal or checklist structure changes.</summary>
    /// <param name="progress">Current goal identity and progress.</param>
    /// <param name="companion">Current checklist structure; changing its text invalidates the former comparison.</param>
    internal void Reconcile(FocusProgress progress, FocusCompanion companion)
    {
        if (progress.Target != baseline.Target || progress.Unit != baseline.Unit)
            baseline = progress;
        if (!steps.Select(step => step.Text).SequenceEqual(companion.Steps.Select(step => step.Text)))
            steps = companion.Steps.ToArray();
    }

    /// <summary>Describes net recorded gains and current newly crossed milestones; corrections can remove a milestone.</summary>
    /// <param name="progress">Current self-reported progress, which may include corrections.</param>
    /// <param name="companion">Current session checklist.</param>
    /// <returns>Human-readable positive gains and newly crossed milestones, or an empty string.</returns>
    internal string Summary(FocusProgress progress, FocusCompanion companion)
    {
        List<string> result = new();
        if (progress.Target > 0 && progress.Target == baseline.Target && progress.Unit == baseline.Unit)
        {
            int gain = progress.Completed - baseline.Completed;
            int quarter = HighestNewQuarter(baseline.Completed, progress.Completed, progress.Target);
            if (gain > 0)
                result.Add($"+{gain} recorded {(string.IsNullOrWhiteSpace(progress.Unit) ? "units" : progress.Unit)}");
            if (quarter > 0)
                result.Add($"Goal milestone: {quarter}%");
        }
        if (steps.Length > 0 && steps.Select(step => step.Text).SequenceEqual(companion.Steps.Select(step => step.Text)))
        {
            int before = steps.Count(step => step.Completed);
            int after = companion.CompletedSteps;
            if (after > before)
                result.Add($"+{after - before} checked steps");
            int quarter = HighestNewQuarter(before, after, steps.Length);
            if (quarter > 0)
                result.Add($"Checklist milestone: {quarter}%");
        }
        return result.Count == 0 ? "" : string.Join(" · ", result);
    }

    /// <summary>Returns the highest newly crossed quarter of the recorded goal, or zero.</summary>
    /// <param name="before">Baseline completed count.</param>
    /// <param name="after">Current completed count.</param>
    /// <param name="total">Positive target count; nonpositive targets have no milestones.</param>
    /// <returns>Highest newly crossed percentage among 25, 50, 75 and 100, or zero.</returns>
    internal static int HighestNewQuarter(int before, int after, int total)
    {
        if (total <= 0 || after <= before)
            return 0;
        int oldQuarter = (int)(Math.Clamp((long)before, 0, total) * 4 / total);
        int newQuarter = (int)(Math.Clamp((long)after, 0, total) * 4 / total);
        return newQuarter > oldQuarter ? newQuarter * 25 : 0;
    }
}
