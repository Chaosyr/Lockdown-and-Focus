using System.Globalization;

namespace Lockdown_and_Focus.Planning;

/// <summary>One saved or primary objective offered as an optional session-plan selection.</summary>
/// <param name="Id">Stable identity used only to avoid duplicate selections.</param>
/// <param name="Label">Readable label shown in the start dialog and session summary.</param>
internal sealed record SessionPlanObjective(string Id, string Label)
{
    /// <summary>Readable label for checkboxes and summaries.</summary>
    public override string ToString() => Label;
}

/// <summary>Short optional session-local selection of objectives, resources and an estimate.</summary>
/// <param name="Objectives">Selected objective labels in display order.</param>
/// <param name="Resources">Selected configured task resource names; selecting never opens or launches them.</param>
/// <param name="EstimateMinutes">Optional whole-minute estimate for this session only; null when unset.</param>
internal sealed record SessionPlan(string[] Objectives, string[] Resources, int? EstimateMinutes)
{
    /// <summary>No optional plan details were selected.</summary>
    internal static SessionPlan Empty { get; } = new(Array.Empty<string>(), Array.Empty<string>(), null);

    /// <summary>Whether at least one optional objective, resource or estimate was selected.</summary>
    internal bool HasContent => Objectives.Length > 0 || Resources.Length > 0 || EstimateMinutes is not null;

    /// <summary>Concise summary for dashboard and focus-desk lines.</summary>
    internal string Summary
    {
        get
        {
            if (!HasContent)
                return "No optional session plan selected.";
            var parts = new List<string>();
            if (Objectives.Length > 0)
                parts.Add($"{Objectives.Length} objective" + (Objectives.Length == 1 ? "" : "s"));
            if (Resources.Length > 0)
                parts.Add($"{Resources.Length} resource" + (Resources.Length == 1 ? "" : "s"));
            if (EstimateMinutes is int minutes)
                parts.Add($"estimate {SessionPlanning.FormatMinutes(minutes)}");
            return "Session plan: " + string.Join(" · ", parts) + ".";
        }
    }

    /// <summary>Detailed read-only text with the selected labels for the session-plan view.</summary>
    internal string Details
    {
        get
        {
            if (!HasContent)
                return "No optional session plan selected for this session.";
            var lines = new List<string>();
            lines.Add(Objectives.Length == 0 ? "Objectives: none selected" :
                "Objectives:" + Environment.NewLine + string.Join(Environment.NewLine, Objectives.Select(item => "• " + item)));
            lines.Add(Resources.Length == 0 ? "Resources: none selected" :
                "Resources:" + Environment.NewLine + string.Join(Environment.NewLine, Resources.Select(item => "• " + item)));
            lines.Add(EstimateMinutes is int minutes ? "Session estimate: " + SessionPlanning.FormatMinutes(minutes) +
                " (session only; does not change the task plan)" : "Session estimate: not set");
            return string.Join(Environment.NewLine + Environment.NewLine, lines);
        }
    }
}

/// <summary>Non-judgmental record of a smaller full-target revision that keeps recorded work unchanged.</summary>
/// <param name="PreviousTarget">Full target before the revision.</param>
/// <param name="RevisedTarget">New smaller target; zero means the numerical target was removed.</param>
/// <param name="Recorded">Completed count, which the revision never changes.</param>
/// <param name="MinimumTarget">Optional minimum viable progress before the revision.</param>
internal sealed record WorkloadAdjustment(int PreviousTarget, int RevisedTarget, int Recorded, int? MinimumTarget)
{
    /// <summary>Plain description that distinguishes a target correction from new achievement.</summary>
    internal string Summary(string unit)
    {
        string label = SessionPlanning.UnitLabel(unit);
        if (RevisedTarget == 0)
            return $"Full target removed. Recorded {Recorded.ToString(CultureInfo.InvariantCulture)} {label} unchanged.";
        string text = $"Target revised from {PreviousTarget.ToString(CultureInfo.InvariantCulture)} to {RevisedTarget.ToString(CultureInfo.InvariantCulture)} {label}. " +
            $"Recorded {Recorded.ToString(CultureInfo.InvariantCulture)} {label} unchanged.";
        if (Recorded > RevisedTarget)
            text += $" Recorded work includes {(Recorded - RevisedTarget).ToString(CultureInfo.InvariantCulture)} {label} beyond the revised target.";
        return text;
    }

    /// <summary>Session timeline text that labels the edit as a workload correction, not achievement.</summary>
    internal string TimelineText(string unit) => "Workload adjusted · " + Summary(unit);
}

/// <summary>Pure rules for optional session planning, workload revision and minimum viable progress.</summary>
internal static class SessionPlanning
{
    /// <summary>Normalizes a unit label for readable messages.</summary>
    internal static string UnitLabel(string? unit) => string.IsNullOrWhiteSpace(unit) ? "units" : unit.Trim();

    /// <summary>Formats whole minutes as a short readable duration.</summary>
    internal static string FormatMinutes(int minutes) => minutes >= 60
        ? $"{minutes / 60} h" + (minutes % 60 > 0 ? $" {minutes % 60} min" : "")
        : $"{minutes} min";

    /// <summary>Validates an optional minimum viable progress entry against the full target.</summary>
    /// <param name="text">User-entered text; blank leaves minimum unset and zero clears it.</param>
    /// <param name="target">Full target in the same draft.</param>
    /// <param name="minimumTarget">Validated smaller stopping point, or null when unset.</param>
    /// <param name="error">Plain validation message when the entry is invalid.</param>
    /// <returns>True when the text is blank, zero, or a positive whole number smaller than the target.</returns>
    internal static bool TryReadMinimumTarget(string? text, int target, out int? minimumTarget, out string error)
    {
        minimumTarget = null;
        error = "";
        if (string.IsNullOrWhiteSpace(text))
            return true;
        if (!int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value < 0)
        {
            error = "Enter a positive whole number smaller than the full target, or leave blank.";
            return false;
        }
        if (value == 0)
            return true;
        if (target <= 0)
        {
            error = "Set a full numerical target before setting minimum viable progress.";
            return false;
        }
        if (value >= target)
        {
            error = "Minimum viable progress must be smaller than the full target.";
            return false;
        }
        minimumTarget = value;
        return true;
    }

    /// <summary>Builds a validated optional session plan from selected controls without persisting task data.</summary>
    /// <param name="selectedObjectives">Checked objectives, if any.</param>
    /// <param name="selectedResources">Checked configured resource names, if any.</param>
    /// <param name="estimateText">Optional whole-minute estimate text.</param>
    /// <param name="plan">Validated session plan.</param>
    /// <param name="error">Plain message for an invalid estimate or objective label.</param>
    /// <returns>True when a usable plan (including an empty plan) was created.</returns>
    internal static bool TryCreatePlan(IEnumerable<SessionPlanObjective>? selectedObjectives,
        IEnumerable<string>? selectedResources, string? estimateText, out SessionPlan plan, out string error)
    {
        plan = SessionPlan.Empty;
        error = "";
        int? minutes = null;
        string? estimate = estimateText?.Trim();
        if (!string.IsNullOrEmpty(estimate))
        {
            if (!int.TryParse(estimate, NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value < 0)
            {
                error = "Enter whole minutes from 0 to 2,147,483,647, or leave the estimate blank.";
                return false;
            }
            minutes = value;
        }

        var objectives = new List<string>();
        var objectiveIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (SessionPlanObjective? objective in selectedObjectives ?? Array.Empty<SessionPlanObjective>())
        {
            if (objective is null)
                continue;
            string label = objective.Label?.Trim() ?? "";
            if (label.Length == 0)
            {
                error = "Clear the objective with no label, or choose another objective.";
                return false;
            }
            if (objectiveIds.Add(objective.Id ?? ""))
                objectives.Add(label);
        }

        var resources = new List<string>();
        var resourceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string? resource in selectedResources ?? Array.Empty<string>())
        {
            string name = resource?.Trim() ?? "";
            if (name.Length > 0 && resourceNames.Add(name))
                resources.Add(name);
        }

        plan = new SessionPlan(objectives.ToArray(), resources.ToArray(), minutes);
        return true;
    }

    /// <summary>Builds timeline text when the saved target differs from the accepted target.</summary>
    internal static string WorkloadTimeline(FocusProgress previous, FocusProgress current) =>
        new WorkloadAdjustment(previous.Target, current.Target, previous.Completed, previous.MinimumTarget).TimelineText(previous.Unit);

    /// <summary>Creates a smaller-target revision while preserving recorded work and identity.</summary>
    /// <param name="current">Saved or draft checkpoint being revised.</param>
    /// <param name="revisedTarget">Smaller full target from 0 through the previous target minus one.</param>
    /// <param name="revised">Revised checkpoint with the same recorded count and optional minimum.</param>
    /// <param name="change">Previous and revised values for preview and timeline text.</param>
    /// <param name="error">Plain message when the revision is not allowed.</param>
    /// <returns>True when the target can be lowered without discarding recorded work or invalidating the minimum.</returns>
    internal static bool TryAdjustWorkload(FocusProgress current, int revisedTarget, out FocusProgress revised,
        out WorkloadAdjustment change, out string error)
    {
        revised = current;
        change = new WorkloadAdjustment(current.Target, current.Target, current.Completed, current.MinimumTarget);
        error = "";
        if (current.Target <= 0)
        {
            error = "There is no full target to reduce.";
            return false;
        }
        if (revisedTarget < 0 || revisedTarget >= current.Target)
        {
            error = $"Enter a smaller target from 0 to {(current.Target - 1).ToString(CultureInfo.InvariantCulture)}.";
            return false;
        }
        if (current.MinimumTarget is int minimum && revisedTarget <= minimum)
        {
            error = revisedTarget == 0
                ? "Clear the minimum viable progress before removing the full target."
                : $"Clear or lower the minimum viable progress ({minimum.ToString(CultureInfo.InvariantCulture)}) before revising below it.";
            return false;
        }
        revised = current with { Target = revisedTarget };
        change = new WorkloadAdjustment(current.Target, revisedTarget, current.Completed, current.MinimumTarget);
        return true;
    }
}
