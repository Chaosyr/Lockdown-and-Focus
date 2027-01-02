using Lockdown_and_Focus.Notebook;

namespace Lockdown_and_Focus.Session;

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
