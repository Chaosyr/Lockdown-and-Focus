namespace Lockdown_and_Focus;

/// <summary>Session-local baseline for self-reported progress comparisons, not measured activity.</summary>
internal sealed class FocusMilestones
{
    private FocusProgress baseline = FocusProgress.Empty;
    private FocusStep[] steps = Array.Empty<FocusStep>();

    /// <summary>Starts at the accepted checkpoint rather than assuming zero progress.</summary>
    internal void Reset(FocusProgress progress, FocusCompanion companion)
    {
        baseline = progress;
        steps = companion.Steps.ToArray();
    }

    /// <summary>Resets incompatible comparison baselines when a goal or checklist structure changes.</summary>
    internal void Reconcile(FocusProgress progress, FocusCompanion companion)
    {
        if (progress.Target != baseline.Target || progress.Unit != baseline.Unit)
            baseline = progress;
        if (!steps.Select(step => step.Text).SequenceEqual(companion.Steps.Select(step => step.Text)))
            steps = companion.Steps.ToArray();
    }

    /// <summary>Describes net recorded gains and current newly crossed milestones; corrections can remove a milestone.</summary>
    internal string Summary(FocusProgress progress, FocusCompanion companion)
    {
        var result = new List<string>();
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
    internal static int HighestNewQuarter(int before, int after, int total)
    {
        if (total <= 0 || after <= before)
            return 0;
        int oldQuarter = (int)(Math.Clamp((long)before, 0, total) * 4 / total);
        int newQuarter = (int)(Math.Clamp((long)after, 0, total) * 4 / total);
        return newQuarter > oldQuarter ? newQuarter * 25 : 0;
    }
}
