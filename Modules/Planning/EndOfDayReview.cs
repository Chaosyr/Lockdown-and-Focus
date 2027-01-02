using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Session;
using System.Globalization;

namespace Lockdown_and_Focus.Planning;

/// <summary>Local snapshot for one selected task in an end-of-day review.</summary>
/// <param name="TaskName">Configured task identity.</param>
/// <param name="Progress">Accepted or saved primary goal, or null when unavailable.</param>
/// <param name="Steps">Accepted or saved checklist steps, or null when unavailable.</param>
/// <param name="Plan">Saved deadlines, additional objectives and entered estimate, or null when unavailable.</param>
/// <param name="Active">Whether this task owns the live workspace session.</param>
/// <param name="Issue">Read failure note when saved data could not be loaded; empty otherwise.</param>
internal sealed record EndOfDayEntry(string TaskName, FocusProgress? Progress, FocusStep[]? Steps,
    StudyPlan? Plan, bool Active, string Issue)
{
    /// <summary>Whether any local accepted data was available for this task.</summary>
    internal bool HasData => Progress is not null || Steps is { Length: > 0 } || Plan is not null;
}

/// <summary>Pure Markdown end-of-day review builder using only selected local task snapshots and entered values.</summary>
internal static class EndOfDayReview
{
    /// <summary>Builds a copyable Markdown review for the selected tasks without grading, tracking or writing files.</summary>
    /// <param name="day">Local calendar date placed in the review heading.</param>
    /// <param name="entries">Selected task snapshots in configured task order.</param>
    /// <returns>Markdown text ending with an explicit local-only and no-grading statement.</returns>
    internal static string Build(DateOnly day, IEnumerable<EndOfDayEntry>? entries)
    {
        var selected = (entries ?? Array.Empty<EndOfDayEntry>()).Where(entry => entry is not null).ToArray();
        var lines = new List<string>
        {
            "# End-of-day review · " + day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ""
        };
        if (selected.Length == 0)
            lines.Add("No tasks selected for review.");
        else
        {
            foreach (var entry in selected)
            {
                lines.AddRange(EntryMarkdown(entry, day));
                lines.Add("");
            }
        }
        lines.Add("This review uses only selected local task checkpoints, saved plans and entered values. " +
            "It adds no automatic grading, activity tracking, timers or retention. Nothing was saved; Copy Markdown copies this text only.");
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Formats one selected task section with progress, goals, deadline and next action.</summary>
    /// <param name="entry">Selected task snapshot.</param>
    /// <param name="today">Local date used to label past-due deadlines.</param>
    /// <returns>Markdown lines for one task without a trailing blank line.</returns>
    internal static string[] EntryMarkdown(EndOfDayEntry entry, DateOnly today)
    {
        string name = string.IsNullOrWhiteSpace(entry.TaskName) ? "Unnamed task" : entry.TaskName.Trim();
        var lines = new List<string> { "## " + SingleLine(name) + (entry.Active ? " · active session" : "") };
        if (!string.IsNullOrWhiteSpace(entry.Issue))
        {
            lines.Add("- Local data note: " + SingleLine(entry.Issue.Trim()));
            return lines.ToArray();
        }
        if (entry.Progress is null && entry.Plan is null && entry.Steps is not { Length: > 0 })
        {
            lines.Add("- No saved progress, deadline or next action recorded.");
            return lines.ToArray();
        }
        if (entry.Progress is FocusProgress progress)
        {
            string unit = SessionPlanning.UnitLabel(progress.Unit);
            if (progress.Target > 0)
                lines.Add($"- Progress: {progress.Completed}/{progress.Target} {unit} · " +
                    (progress.IsComplete ? "goal reached" : $"{progress.Remaining} remaining"));
            else
                lines.Add($"- Progress: {progress.Completed} {unit} · no numerical target");
            if (progress.MinimumTarget is int minimum)
                lines.Add($"- Minimum viable progress: {minimum} {unit} · " +
                    (progress.IsMinimumReached ? "reached" : $"{progress.MinimumRemaining} remaining"));
        }
        else
            lines.Add("- Progress: unavailable");
        if (entry.Plan is StudyPlan plan)
        {
            if (plan.Due is DateOnly due)
            {
                string deadline = due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) +
                    (plan.Time is TimeOnly time ? " " + time.ToString("HH:mm", CultureInfo.InvariantCulture) : "");
                lines.Add("- Deadline: " + deadline + (due < today ? " · past due" : ""));
            }
            else
                lines.Add("- Deadline: none");
            if (plan.EstimatedRemainingMinutes is int minutes)
                lines.Add("- Entered remaining-time estimate: " + SessionPlanning.FormatMinutes(minutes) + " (entered, not elapsed time)");
            foreach (var objective in plan.Objectives)
                lines.Add("- Additional objective: " + ObjectiveLine(objective));
        }
        if (entry.Steps is { Length: > 0 } steps)
            lines.Add($"- Checklist: {steps.Count(step => step is { Completed: true })}/{steps.Length} completed");
        string next = entry.Progress?.NextAction?.Trim() ?? "";
        if (next.Length == 0 && entry.Steps is not null)
        {
            FocusStep? pending = entry.Steps.FirstOrDefault(step => step is { Completed: false } && !string.IsNullOrWhiteSpace(step.Text));
            if (pending is not null)
                next = pending.Text.Trim();
        }
        lines.Add("- Next action: " + (next.Length == 0 ? "not set" : SingleLine(next)));
        return lines.ToArray();
    }

    private static string ObjectiveLine(StudyObjective objective)
    {
        string unit = string.IsNullOrWhiteSpace(objective.Unit) ? "units" : objective.Unit.Trim();
        return objective.Target == 0
            ? $"{objective.Completed} {unit} · open-ended"
            : $"{objective.Completed}/{objective.Target} {unit}" + (objective.Completed >= objective.Target ? " · reached" : "");
    }

    private static string SingleLine(string text) => text.ReplaceLineEndings(" ").Trim();
}
