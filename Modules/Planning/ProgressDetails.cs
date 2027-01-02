using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Session;

namespace Lockdown_and_Focus.Planning;

/// <summary>Optional nested checklist step stored separately from the original task checklist.</summary>
/// <param name="Id">Stable identity across edits and recursive nesting.</param>
/// <param name="ChecklistIndex">Zero-based original checklist position used as a hint when the step was created.</param>
/// <param name="ChecklistText">Exact original checklist text snapshot for re-anchoring and stale-anchor reporting.</param>
/// <param name="Text">User-authored subtask description; never edited by completion or dependency changes.</param>
/// <param name="Completed">Self-reported completion tick; prerequisites never block or change it.</param>
/// <param name="ParentId">Optional parent subtask identity used for nesting.</param>
/// <param name="PrerequisiteIds">Optional prerequisite subtask identities; labels only, never a gate.</param>
internal sealed record ChecklistSubtask(Guid Id, int ChecklistIndex, string ChecklistText, string Text, bool Completed,
    Guid? ParentId, Guid[] PrerequisiteIds)
{
    /// <summary>Checks structural validity independent of the other records in the snapshot.</summary>
    internal bool IsValid => Id != Guid.Empty && ChecklistIndex >= 0 && ChecklistText is not null &&
        !string.IsNullOrWhiteSpace(Text) && PrerequisiteIds is not null &&
        PrerequisiteIds.All(item => item != Guid.Empty) &&
        PrerequisiteIds.Distinct().Count() == PrerequisiteIds.Length &&
        (ParentId is null || ParentId != Id);

    /// <summary>Compares every field including prerequisite identities, without relying on array reference equality.</summary>
    /// <param name="other">Subtask to compare.</param>
    /// <returns>True when all values match in order.</returns>
    internal bool SameAs(ChecklistSubtask? other) => other is not null && Id == other.Id &&
        ChecklistIndex == other.ChecklistIndex && string.Equals(ChecklistText, other.ChecklistText, StringComparison.Ordinal) &&
        string.Equals(Text, other.Text, StringComparison.Ordinal) && Completed == other.Completed &&
        ParentId == other.ParentId && PrerequisiteIds is not null && other.PrerequisiteIds is not null &&
        PrerequisiteIds.SequenceEqual(other.PrerequisiteIds);
}

/// <summary>One row of the expandable or compact-flat checklist detail projection.</summary>
/// <param name="Item">Underlying subtask.</param>
/// <param name="Depth">Zero for a direct child of a checklist step, increasing for nested steps.</param>
/// <param name="ChecklistLabel">Resolved original checklist label, or an explicit stale-anchor label.</param>
/// <param name="AnchorAvailable">Whether the current original checklist still contains the saved anchor at that position.</param>
/// <param name="ParentLabel">Checklist or parent subtask label for display.</param>
/// <param name="PrerequisiteLabels">Prerequisite labels in saved order; never used to block completion.</param>
internal sealed record ChecklistSubtaskView(ChecklistSubtask Item, int Depth, string ChecklistLabel,
    bool AnchorAvailable, string ParentLabel, string[] PrerequisiteLabels)
{
    /// <summary>One-line prerequisite description for accessible row labels.</summary>
    internal string PrerequisiteLine => PrerequisiteLabels.Length == 0 ? "No prerequisites" :
        "Prerequisites: " + string.Join(", ", PrerequisiteLabels);

    /// <summary>Indented text representation used by the compact flat view and copied summaries.</summary>
    internal string Summary => $"{new string(' ', Depth * 2)}{(Item.Completed ? "[x]" : "[ ]")} {Item.Text}" +
        $" · checklist: {ChecklistLabel}" + (AnchorAvailable ? "" : " (step changed or unavailable)") +
        " · " + PrerequisiteLine;
}

/// <summary>Optional local record of a deliberate target or count correction with a required reason.</summary>
/// <param name="Id">Stable ledger entry identity.</param>
/// <param name="RecordedAt">Local time when the operator recorded the correction.</param>
/// <param name="PreviousTarget">Accepted target before the correction.</param>
/// <param name="NewTarget">Accepted target after the correction.</param>
/// <param name="PreviousCompleted">Accepted completed count before the correction.</param>
/// <param name="NewCompleted">Accepted completed count after the correction.</param>
/// <param name="PreviousUnit">Unit label before the correction.</param>
/// <param name="NewUnit">Unit label after the correction.</param>
/// <param name="Reason">Operator-authored reason; never inferred.</param>
internal sealed record ProgressCorrection(Guid Id, DateTimeOffset RecordedAt, int PreviousTarget, int NewTarget,
    int PreviousCompleted, int NewCompleted, string PreviousUnit, string NewUnit, string Reason)
{
    /// <summary>Checks identity, ranges, changed values and the required reason.</summary>
    internal bool IsValid => Id != Guid.Empty && PreviousTarget >= 0 && NewTarget >= 0 &&
        PreviousCompleted >= 0 && NewCompleted >= 0 &&
        PreviousUnit is not null && NewUnit is not null && Reason is not null && !string.IsNullOrWhiteSpace(Reason) &&
        (PreviousTarget != NewTarget || PreviousCompleted != NewCompleted);

    /// <summary>Describes only values that changed; separate from milestone wording.</summary>
    internal string ChangeLine
    {
        get
        {
            var parts = new List<string>();
            if (PreviousTarget != NewTarget)
                parts.Add($"target {PreviousTarget} → {NewTarget}");
            if (PreviousCompleted != NewCompleted)
                parts.Add($"completed {PreviousCompleted} → {NewCompleted}");
            if (!string.Equals(PreviousUnit, NewUnit, StringComparison.Ordinal))
                parts.Add($"unit \"{PreviousUnit}\" → \"{NewUnit}\"");
            return string.Join("; ", parts);
        }
    }

    /// <summary>Readable ledger row with local time, deliberate change and reason.</summary>
    internal string Summary => $"{RecordedAt.ToLocalTime():yyyy-MM-dd HH:mm} · {ChangeLine} · {Reason}";

    /// <summary>Creates one validated correction from accepted-before and candidate-after values.</summary>
    /// <param name="id">New unique entry identity.</param>
    /// <param name="recordedAt">Explicit record time.</param>
    /// <param name="before">Accepted progress before the correction.</param>
    /// <param name="after">Explicitly entered progress after the correction.</param>
    /// <param name="reason">Required operator-authored reason.</param>
    /// <param name="correction">Validated correction when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when a target or count changed and a reason was supplied.</returns>
    internal static bool TryCreate(Guid id, DateTimeOffset recordedAt, FocusProgress before, FocusProgress after,
        string reason, out ProgressCorrection correction, out string error)
    {
        correction = new ProgressCorrection(Guid.Empty, recordedAt, 0, 0, 0, 0, "", "", "");
        error = "";
        if (before is null || after is null)
        {
            error = "The previous and new progress values are required.";
            return false;
        }
        if (before.Target < 0 || before.Completed < 0 || after.Target < 0 || after.Completed < 0 ||
            before.Unit is null || after.Unit is null)
        {
            error = "Target and completed must be whole numbers from 0 to 2,147,483,647.";
            return false;
        }
        if (after.MinimumTarget is int stop && stop > 0 && (after.Target <= 0 || stop >= after.Target))
        {
            error = "Keep the target above the current minimum stopping point, or clear the minimum in Focus tools first.";
            return false;
        }
        string trimmedReason = (reason ?? "").Trim();
        if (trimmedReason.Length == 0)
        {
            error = "Enter a reason for this correction.";
            return false;
        }
        if (before.Target == after.Target && before.Completed == after.Completed)
        {
            error = "Enter a changed target or completed count to record a correction.";
            return false;
        }
        correction = new ProgressCorrection(id, recordedAt, before.Target, after.Target, before.Completed,
            after.Completed, before.Unit, after.Unit, trimmedReason);
        if (!correction.IsValid)
        {
            error = "The correction identity and values are invalid.";
            return false;
        }
        return true;
    }

    /// <summary>Reverses the correction only when the current accepted values still match its outcome and bounds.</summary>
    /// <param name="current">Current accepted progress.</param>
    /// <param name="restored">Progress restored to the previous values when safe.</param>
    /// <param name="error">Why undo is unavailable, or empty on success.</param>
    /// <returns>True when the inverse can be applied safely.</returns>
    internal bool TryUndo(FocusProgress current, out FocusProgress restored, out string error)
    {
        restored = current;
        error = "";
        if (current is null)
        {
            error = "Current progress is unavailable.";
            return false;
        }
        if (current.Target != NewTarget || current.Completed != NewCompleted ||
            !string.Equals(current.Unit, NewUnit, StringComparison.Ordinal))
        {
            error = "Undo is not safe because the current goal no longer matches this correction.";
            return false;
        }
        if (PreviousTarget > 0 && current.MinimumTarget is int minimum && minimum > 0 && minimum >= PreviousTarget)
        {
            error = "Undo is not safe because the previous target conflicts with the current minimum stopping point.";
            return false;
        }
        if (PreviousTarget <= 0 && current.MinimumTarget is > 0)
        {
            error = "Undo is not safe because the current minimum stopping point needs a numerical target.";
            return false;
        }
        restored = current with { Unit = PreviousUnit, Target = PreviousTarget, Completed = PreviousCompleted };
        return true;
    }
}

/// <summary>One reached milestone that the operator may optionally acknowledge with a note.</summary>
/// <param name="Key">Stable milestone identity such as goal:50 or checklist:75.</param>
/// <param name="Label">Visible milestone wording using the existing milestone labels.</param>
internal sealed record MilestoneOffer(string Key, string Label);

/// <summary>Optional annotation and notebook page link attached to one acknowledged milestone.</summary>
/// <param name="Id">Stable acknowledgement identity.</param>
/// <param name="MilestoneKey">Stable milestone identity; at most one acknowledgement per key.</param>
/// <param name="Label">Milestone label snapshot for historical display.</param>
/// <param name="Note">Optional short annotation; an empty value is valid.</param>
/// <param name="NotebookPageId">Optional stable notebook page identity.</param>
/// <param name="NotebookPageTitle">Notebook page title snapshot for missing-page display.</param>
/// <param name="AcknowledgedAt">Explicit acknowledgement time.</param>
internal sealed record MilestoneNote(Guid Id, string MilestoneKey, string Label, string Note, Guid? NotebookPageId,
    string NotebookPageTitle, DateTimeOffset AcknowledgedAt)
{
    /// <summary>Checks identity, optional annotation/link shape and required milestone wording.</summary>
    internal bool IsValid => Id != Guid.Empty && !string.IsNullOrWhiteSpace(MilestoneKey) &&
        !string.IsNullOrWhiteSpace(Label) && Note is not null && NotebookPageTitle is not null &&
        (NotebookPageId is null ? NotebookPageTitle.Length == 0 : !string.IsNullOrWhiteSpace(NotebookPageTitle));

    /// <summary>Compares all fields without optional null reference ambiguity.</summary>
    /// <param name="other">Milestone note to compare.</param>
    /// <returns>True when every stored field matches.</returns>
    internal bool SameAs(MilestoneNote? other) => other is not null && Id == other.Id &&
        string.Equals(MilestoneKey, other.MilestoneKey, StringComparison.Ordinal) &&
        string.Equals(Label, other.Label, StringComparison.Ordinal) &&
        string.Equals(Note, other.Note, StringComparison.Ordinal) &&
        NotebookPageId == other.NotebookPageId &&
        string.Equals(NotebookPageTitle, other.NotebookPageTitle, StringComparison.Ordinal) &&
        AcknowledgedAt == other.AcknowledgedAt;

    /// <summary>Displays a linked notebook page or reports that the saved link no longer matches a page.</summary>
    /// <param name="pages">Current task notebook pages.</param>
    /// <returns>Empty without a link, current title when resolved, or an explicit unavailable message.</returns>
    internal string NotebookLinkLabel(IReadOnlyList<NotebookPage> pages)
    {
        if (NotebookPageId is not Guid id)
            return "";
        NotebookPage? page = pages.FirstOrDefault(item => item.Id == id);
        return page is null ? $"Notebook link unavailable: {NotebookPageTitle}" : "Notebook: " + page.Title;
    }

    /// <summary>Readable acknowledgement row with optional note and notebook link status.</summary>
    /// <param name="pages">Current task notebook pages.</param>
    /// <returns>Compact summary for lists and copied text.</returns>
    internal string Summary(IReadOnlyList<NotebookPage> pages)
    {
        string link = NotebookLinkLabel(pages);
        return $"{AcknowledgedAt.ToLocalTime():yyyy-MM-dd HH:mm} · {Label}" +
            (Note.Length == 0 ? " · no note" : " · " + Note) + (link.Length == 0 ? "" : " · " + link);
    }
}

/// <summary>Task-local optional progress details: nested subtasks, explicit correction ledger and milestone notes.</summary>
/// <param name="Subtasks">Supplemental nested checklist steps; the original checklist remains unchanged.</param>
/// <param name="Corrections">Deliberate target/count corrections, present only with explicit retention preference.</param>
/// <param name="MilestoneNotes">Optional milestone acknowledgements with optional notes and notebook links.</param>
internal sealed record ProgressDetails(ChecklistSubtask[] Subtasks, ProgressCorrection[] Corrections, MilestoneNote[] MilestoneNotes)
{
    /// <summary>Explicit opt-in required before any correction ledger entry may be stored.</summary>
    public bool RetainCorrectionLedger { get; init; }

    /// <summary>Empty snapshot used for tasks without saved details.</summary>
    internal static ProgressDetails Empty => new(Array.Empty<ChecklistSubtask>(), Array.Empty<ProgressCorrection>(),
        Array.Empty<MilestoneNote>());

    /// <summary>Validates the whole snapshot, references, cycles and the explicit ledger preference.</summary>
    internal bool IsValid => Subtasks is not null && Corrections is not null && MilestoneNotes is not null &&
        (RetainCorrectionLedger || Corrections.Length == 0) &&
        Subtasks.All(item => item is not null && item.IsValid) &&
        Subtasks.Select(item => item.Id).Distinct().Count() == Subtasks.Length &&
        Corrections.All(item => item is not null && item.IsValid) &&
        Corrections.Select(item => item.Id).Distinct().Count() == Corrections.Length &&
        MilestoneNotes.All(item => item is not null && item.IsValid) &&
        MilestoneNotes.Select(item => item.Id).Distinct().Count() == MilestoneNotes.Length &&
        MilestoneNotes.Select(item => item.MilestoneKey).Distinct(StringComparer.Ordinal).Count() == MilestoneNotes.Length &&
        Subtasks.All(item => item.ParentId is not Guid parentId || Subtasks.Any(candidate => candidate.Id == parentId &&
            candidate.ChecklistIndex == item.ChecklistIndex &&
            string.Equals(candidate.ChecklistText, item.ChecklistText, StringComparison.Ordinal))) &&
        Subtasks.All(item => item.PrerequisiteIds.All(id => Subtasks.Any(candidate => candidate.Id == id))) &&
        !HasDependencyCycle(Subtasks);

    /// <summary>Field comparison used for stale-write checks and round-trip tests.</summary>
    /// <param name="other">Snapshot to compare.</param>
    /// <returns>True when all scalar and collection values match.</returns>
    internal bool SameAs(ProgressDetails? other) => other is not null &&
        RetainCorrectionLedger == other.RetainCorrectionLedger &&
        Subtasks is not null && other.Subtasks is not null && Subtasks.Length == other.Subtasks.Length &&
        Subtasks.Zip(other.Subtasks).All(pair => pair.First.SameAs(pair.Second)) &&
        Corrections is not null && other.Corrections is not null && Corrections.SequenceEqual(other.Corrections) &&
        MilestoneNotes is not null && other.MilestoneNotes is not null &&
        MilestoneNotes.Length == other.MilestoneNotes.Length &&
        MilestoneNotes.Zip(other.MilestoneNotes).All(pair => pair.First.SameAs(pair.Second));

    /// <summary>Determines whether combined parent and prerequisite edges contain a cycle.</summary>
    /// <param name="subtasks">Subtask array whose identities are nodes.</param>
    /// <returns>True when a parent or prerequisite cycle exists.</returns>
    internal static bool HasDependencyCycle(IReadOnlyList<ChecklistSubtask> subtasks)
    {
        var known = subtasks.Select(item => item.Id).ToHashSet();
        var edges = new Dictionary<Guid, List<Guid>>();
        foreach (ChecklistSubtask item in subtasks)
        {
            if (!edges.TryGetValue(item.Id, out List<Guid>? outgoing))
            {
                outgoing = new List<Guid>();
                edges[item.Id] = outgoing;
            }
            if (item.ParentId is Guid parent && known.Contains(parent))
                outgoing.Add(parent);
            foreach (Guid prerequisite in item.PrerequisiteIds)
                if (known.Contains(prerequisite))
                    outgoing.Add(prerequisite);
        }
        var indegree = edges.Keys.ToDictionary(id => id, _ => 0);
        foreach (Guid from in edges.Keys)
            foreach (Guid to in edges[from])
                indegree[to]++;
        var queue = new Queue<Guid>(indegree.Where(pair => pair.Value == 0).Select(pair => pair.Key));
        int visited = 0;
        while (queue.Count > 0)
        {
            Guid current = queue.Dequeue();
            visited++;
            foreach (Guid next in edges[current])
                if (--indegree[next] == 0)
                    queue.Enqueue(next);
        }
        return visited != edges.Count;
    }

    /// <summary>Adds one new direct or nested subtask anchored to an existing original checklist position.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="checklist">Original accepted checklist snapshot; never modified.</param>
    /// <param name="id">New unique subtask identity.</param>
    /// <param name="checklistIndex">Zero-based original checklist position.</param>
    /// <param name="parentId">Optional existing parent subtask under the same checklist position.</param>
    /// <param name="text">User-authored subtask description.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when the subtask was added without changing the original checklist.</returns>
    internal static bool TryAddSubtask(ProgressDetails details, IReadOnlyList<FocusStep> checklist, Guid id,
        int checklistIndex, Guid? parentId, string text, out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        if (!details.IsValid || checklist is null || id == Guid.Empty || checklistIndex < 0 || checklistIndex >= checklist.Count)
        {
            error = "Choose a valid checklist step and enter a new subtask.";
            return false;
        }
        if (details.Subtasks.Any(item => item.Id == id))
        {
            error = "That subtask identity already exists.";
            return false;
        }
        string trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0)
        {
            error = "Enter a subtask description.";
            return false;
        }
        string checklistText = checklist[checklistIndex].Text ?? "";
        if (parentId is Guid parent)
        {
            ChecklistSubtask? parentItem = details.Subtasks.FirstOrDefault(item => item.Id == parent);
            if (parentItem is null || parentItem.ChecklistIndex != checklistIndex ||
                !string.Equals(parentItem.ChecklistText, checklistText, StringComparison.Ordinal))
            {
                error = "Choose a parent subtask from the same checklist step.";
                return false;
            }
        }
        ChecklistSubtask created = new(id, checklistIndex, checklistText, trimmed, false, parentId, Array.Empty<Guid>());
        ProgressDetails candidate = details with { Subtasks = details.Subtasks.Append(created).ToArray() };
        if (!candidate.IsValid)
        {
            error = "That subtask change is invalid.";
            return false;
        }
        updated = candidate;
        return true;
    }

    /// <summary>Edits one subtask's text, completion, parent or prerequisite identities and rejects cycles.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="id">Existing subtask identity.</param>
    /// <param name="text">Replacement description.</param>
    /// <param name="completed">Self-reported completion tick, independent of prerequisites.</param>
    /// <param name="parentId">Optional parent subtask under the same checklist anchor.</param>
    /// <param name="prerequisiteIds">Distinct existing subtask identities shown as labels only.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when the edit is valid and acyclic.</returns>
    internal static bool TryEditSubtask(ProgressDetails details, Guid id, string text, bool completed, Guid? parentId,
        IReadOnlyList<Guid> prerequisiteIds, out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        int index = Array.FindIndex(details.Subtasks, item => item.Id == id);
        if (index < 0)
        {
            error = "Select an existing subtask to update.";
            return false;
        }
        string trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0)
        {
            error = "Enter a subtask description.";
            return false;
        }
        if (prerequisiteIds is null)
        {
            error = "Choose prerequisite subtasks or none.";
            return false;
        }
        Guid[] prerequisites = prerequisiteIds.ToArray();
        if (prerequisites.Any(item => item == Guid.Empty) || prerequisites.Distinct().Count() != prerequisites.Length)
        {
            error = "Prerequisite steps must be distinct existing subtasks.";
            return false;
        }
        if (prerequisites.Contains(id) || parentId == id)
        {
            error = "That change would create a dependency cycle.";
            return false;
        }
        ChecklistSubtask original = details.Subtasks[index];
        if (prerequisites.Any(item => !details.Subtasks.Any(candidate => candidate.Id == item)))
        {
            error = "Choose existing subtasks as prerequisites.";
            return false;
        }
        if (parentId is Guid parent)
        {
            ChecklistSubtask? parentItem = details.Subtasks.FirstOrDefault(item => item.Id == parent);
            if (parentItem is null || parentItem.ChecklistIndex != original.ChecklistIndex ||
                !string.Equals(parentItem.ChecklistText, original.ChecklistText, StringComparison.Ordinal))
            {
                error = "Choose a parent subtask from the same checklist step.";
                return false;
            }
        }
        ChecklistSubtask replacement = original with
        {
            Text = trimmed,
            Completed = completed,
            ParentId = parentId,
            PrerequisiteIds = prerequisites
        };
        var candidateItems = details.Subtasks.ToArray();
        candidateItems[index] = replacement;
        ProgressDetails candidate = details with { Subtasks = candidateItems };
        if (!candidate.IsValid)
        {
            error = HasDependencyCycle(candidateItems) ? "That change would create a dependency cycle." : "That subtask change is invalid.";
            return false;
        }
        updated = candidate;
        return true;
    }

    /// <summary>Flips one subtask's completion without checking prerequisites; work may proceed out of order.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="id">Existing subtask identity.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when the subtask was toggled.</returns>
    internal static bool ToggleSubtask(ProgressDetails details, Guid id, out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        int index = Array.FindIndex(details.Subtasks, item => item.Id == id);
        if (index < 0)
        {
            error = "Select an existing subtask.";
            return false;
        }
        var items = details.Subtasks.ToArray();
        items[index] = items[index] with { Completed = !items[index].Completed };
        ProgressDetails candidate = details with { Subtasks = items };
        if (!candidate.IsValid)
        {
            error = "That subtask change is invalid.";
            return false;
        }
        updated = candidate;
        return true;
    }

    /// <summary>Moves one subtask before or after its previous or next sibling under the same parent.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="id">Subtask to move.</param>
    /// <param name="direction">-1 for earlier, +1 for later.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when the subtask moved within its sibling order.</returns>
    internal static bool TryMoveSubtask(ProgressDetails details, Guid id, int direction, out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        if (direction is not (-1 or 1))
        {
            error = "Choose a previous or next position.";
            return false;
        }
        int index = Array.FindIndex(details.Subtasks, item => item.Id == id);
        if (index < 0)
        {
            error = "Select an existing subtask to reorder.";
            return false;
        }
        ChecklistSubtask selected = details.Subtasks[index];
        int[] siblings = Enumerable.Range(0, details.Subtasks.Length)
            .Where(position => details.Subtasks[position].ChecklistIndex == selected.ChecklistIndex &&
                string.Equals(details.Subtasks[position].ChecklistText, selected.ChecklistText, StringComparison.Ordinal) &&
                details.Subtasks[position].ParentId == selected.ParentId).ToArray();
        int position = Array.IndexOf(siblings, index);
        int destinationPosition = position + direction;
        if (destinationPosition < 0 || destinationPosition >= siblings.Length)
        {
            error = direction < 0 ? "Already the first sibling subtask." : "Already the last sibling subtask.";
            return false;
        }
        var items = details.Subtasks.ToArray();
        int destination = siblings[destinationPosition];
        (items[index], items[destination]) = (items[destination], items[index]);
        ProgressDetails candidate = details with { Subtasks = items };
        if (!candidate.IsValid)
        {
            error = "That subtask change is invalid.";
            return false;
        }
        updated = candidate;
        return true;
    }

    /// <summary>Deletes a subtask only when no nested children or prerequisite references still depend on it.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="id">Subtask identity to delete.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when the subtask was removed.</returns>
    internal static bool TryRemoveSubtask(ProgressDetails details, Guid id, out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        if (!details.Subtasks.Any(item => item.Id == id))
        {
            error = "Select an existing subtask to remove.";
            return false;
        }
        if (details.Subtasks.Any(item => item.ParentId == id))
        {
            error = "Remove or move its nested subtasks first.";
            return false;
        }
        if (details.Subtasks.Any(item => item.PrerequisiteIds.Contains(id)))
        {
            error = "Remove it as a prerequisite from other subtasks first.";
            return false;
        }
        ProgressDetails candidate = details with { Subtasks = details.Subtasks.Where(item => item.Id != id).ToArray() };
        updated = candidate;
        return true;
    }

    /// <summary>Projects subtasks into pre-order rows for expandable or compact flat presentation.</summary>
    /// <param name="details">Details to project.</param>
    /// <param name="checklist">Current original checklist used only to resolve labels and stale anchors.</param>
    /// <returns>Every subtask once, with nesting depth and prerequisite labels.</returns>
    internal static ChecklistSubtaskView[] Flatten(ProgressDetails details, IReadOnlyList<FocusStep> checklist)
    {
        var result = new List<ChecklistSubtaskView>();
        var visited = new HashSet<Guid>();
        void Append(ChecklistSubtask item, int depth)
        {
            if (!visited.Add(item.Id))
                return;
            bool anchorAvailable = item.ChecklistIndex >= 0 && item.ChecklistIndex < checklist.Count &&
                string.Equals(checklist[item.ChecklistIndex].Text ?? "", item.ChecklistText, StringComparison.Ordinal);
            string checklistLabel = anchorAvailable ? checklist[item.ChecklistIndex].Text :
                $"{item.ChecklistText} (position {item.ChecklistIndex + 1})";
            ChecklistSubtask? parent = item.ParentId is Guid parentId
                ? details.Subtasks.FirstOrDefault(candidate => candidate.Id == parentId) : null;
            string[] prerequisiteLabels = item.PrerequisiteIds.Select(id =>
                details.Subtasks.FirstOrDefault(candidate => candidate.Id == id)?.Text ?? "(missing prerequisite)").ToArray();
            result.Add(new ChecklistSubtaskView(item, depth, checklistLabel, anchorAvailable,
                parent?.Text ?? checklistLabel, prerequisiteLabels));
            foreach (ChecklistSubtask child in details.Subtasks.Where(candidate => candidate.ParentId == item.Id))
                Append(child, depth + 1);
        }
        foreach (ChecklistSubtask root in details.Subtasks.Where(item => item.ParentId is null))
            Append(root, 0);
        foreach (ChecklistSubtask remaining in details.Subtasks)
            Append(remaining, 0);
        return result.ToArray();
    }

    /// <summary>Records one deliberate correction only when the task's explicit ledger preference is enabled.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="id">New unique correction identity.</param>
    /// <param name="recordedAt">Explicit local record time.</param>
    /// <param name="before">Accepted progress before the correction.</param>
    /// <param name="after">Explicitly entered progress after the correction.</param>
    /// <param name="reason">Required operator-authored reason.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when the correction was appended and retained under opt-in preference.</returns>
    internal static bool TryAddCorrection(ProgressDetails details, Guid id, DateTimeOffset recordedAt, FocusProgress before,
        FocusProgress after, string reason, out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        if (!details.RetainCorrectionLedger)
        {
            error = "Turn on the correction ledger preference before recording a correction.";
            return false;
        }
        if (details.Corrections.Any(item => item.Id == id))
        {
            error = "That correction identity already exists.";
            return false;
        }
        if (!ProgressCorrection.TryCreate(id, recordedAt, before, after, reason, out ProgressCorrection correction, out error))
            return false;
        ProgressDetails candidate = details with { Corrections = details.Corrections.Append(correction).ToArray() };
        if (!candidate.IsValid)
        {
            error = "That correction entry is invalid.";
            return false;
        }
        updated = candidate;
        return true;
    }

    /// <summary>Deletes one correction entry explicitly without changing current progress.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="id">Correction identity to delete.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when the entry was deleted.</returns>
    internal static bool TryDeleteCorrection(ProgressDetails details, Guid id, out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        if (!details.Corrections.Any(item => item.Id == id))
        {
            error = "Select an existing correction entry.";
            return false;
        }
        updated = details with { Corrections = details.Corrections.Where(item => item.Id != id).ToArray() };
        return true;
    }

    /// <summary>Clears every correction entry after explicit confirmation; preference remains unchanged.</summary>
    /// <param name="details">Current draft details.</param>
    /// <returns>Snapshot with an empty correction ledger.</returns>
    internal static ProgressDetails ClearCorrections(ProgressDetails details) =>
        details with { Corrections = Array.Empty<ProgressCorrection>() };

    /// <summary>Changes the explicit opt-in preference; disabling requires no retained corrections.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="enabled">Whether deliberate corrections may be retained for this task.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Explain why disabling is blocked while entries exist.</param>
    /// <returns>True when the preference was changed.</returns>
    internal static bool TrySetCorrectionLedger(ProgressDetails details, bool enabled, out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        if (!enabled && details.Corrections.Length > 0)
        {
            error = "Delete existing corrections before turning off the ledger preference.";
            return false;
        }
        updated = details with { RetainCorrectionLedger = enabled };
        return true;
    }

    /// <summary>Undoes one correction safely: restores previous values and removes its ledger entry.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="id">Correction identity to undo.</param>
    /// <param name="current">Current draft progress, which must still match the correction outcome.</param>
    /// <param name="updated">New details without the corrected entry when successful.</param>
    /// <param name="restored">Progress restored to previous values when safe.</param>
    /// <param name="error">Why undo is unavailable, or empty on success.</param>
    /// <returns>True when undo was safe and applied.</returns>
    internal static bool TryUndoCorrection(ProgressDetails details, Guid id, FocusProgress current,
        out ProgressDetails updated, out FocusProgress restored, out string error)
    {
        updated = details;
        restored = current;
        error = "";
        ProgressCorrection? correction = details.Corrections.FirstOrDefault(item => item.Id == id);
        if (correction is null)
        {
            error = "Select an existing correction entry.";
            return false;
        }
        if (!correction.TryUndo(current, out restored, out error))
            return false;
        ProgressDetails candidate = details with { Corrections = details.Corrections.Where(item => item.Id != id).ToArray() };
        if (!candidate.IsValid)
        {
            error = "Undo would leave invalid progress details.";
            return false;
        }
        updated = candidate;
        return true;
    }

    /// <summary>Lists reached goal and checklist quarter milestones using existing milestone wording.</summary>
    /// <param name="progress">Current self-reported goal values.</param>
    /// <param name="steps">Current original checklist; its logic and completion marks are not modified.</param>
    /// <returns>Reached milestones in goal then checklist order, at most eight.</returns>
    internal static MilestoneOffer[] MilestoneOffers(FocusProgress progress, IReadOnlyList<FocusStep> steps)
    {
        var offers = new List<MilestoneOffer>();
        if (progress is not null && progress.Target > 0 && progress.Completed > 0)
        {
            foreach (int quarter in new[] { 25, 50, 75, 100 })
                if ((long)progress.Completed * 100 >= (long)progress.Target * quarter)
                    offers.Add(new MilestoneOffer($"goal:{quarter}", $"Goal milestone: {quarter}%"));
        }
        int completedSteps = steps is null ? 0 : steps.Count(step => step.Completed);
        if (steps is not null && steps.Count > 0 && completedSteps > 0)
        {
            foreach (int quarter in new[] { 25, 50, 75, 100 })
                if ((long)completedSteps * 100 >= (long)steps.Count * quarter)
                    offers.Add(new MilestoneOffer($"checklist:{quarter}", $"Checklist milestone: {quarter}%"));
        }
        return offers.ToArray();
    }

    /// <summary>Acknowledges a milestone with an optional annotation and optional notebook page link.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="id">Stable acknowledgement identity; preserved when editing an existing note.</param>
    /// <param name="milestoneKey">Milestone key such as goal:50.</param>
    /// <param name="label">Visible milestone wording.</param>
    /// <param name="note">Optional annotation; empty is valid and never required.</param>
    /// <param name="notebookPageId">Optional notebook page identity; null means no link.</param>
    /// <param name="notebookPageTitle">Notebook title snapshot when a link is chosen.</param>
    /// <param name="acknowledgedAt">Explicit acknowledgement time.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when the acknowledgement was added or updated without affecting milestone logic.</returns>
    internal static bool TrySaveMilestoneNote(ProgressDetails details, Guid id, string milestoneKey, string label,
        string note, Guid? notebookPageId, string notebookPageTitle, DateTimeOffset acknowledgedAt,
        out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        string key = (milestoneKey ?? "").Trim();
        string cleanLabel = (label ?? "").Trim();
        string cleanNote = (note ?? "").Trim();
        if (id == Guid.Empty || key.Length == 0 || cleanLabel.Length == 0)
        {
            error = "Choose a reached milestone to acknowledge.";
            return false;
        }
        string title = notebookPageId is null ? "" : (notebookPageTitle ?? "").Trim();
        if (notebookPageId is not null && title.Length == 0)
        {
            error = "The linked notebook page needs a title.";
            return false;
        }
        MilestoneNote? existing = details.MilestoneNotes.FirstOrDefault(item => item.MilestoneKey == key);
        if (existing is not null && existing.Id != id)
        {
            error = "This milestone is already acknowledged. Edit the existing note instead.";
            return false;
        }
        if (details.MilestoneNotes.Any(item => item.Id == id && item.MilestoneKey != key))
        {
            error = "That acknowledgement identity belongs to another milestone.";
            return false;
        }
        MilestoneNote replacement = new(id, key, cleanLabel, cleanNote, notebookPageId, title, acknowledgedAt);
        if (!replacement.IsValid)
        {
            error = "The milestone note or notebook link is invalid.";
            return false;
        }
        var notes = details.MilestoneNotes.ToArray();
        int index = Array.FindIndex(notes, item => item.Id == id);
        if (index >= 0)
            notes[index] = replacement;
        else
            notes = notes.Append(replacement).ToArray();
        ProgressDetails candidate = details with { MilestoneNotes = notes };
        if (!candidate.IsValid)
        {
            error = "That milestone note is invalid.";
            return false;
        }
        updated = candidate;
        return true;
    }

    /// <summary>Deletes one milestone acknowledgement explicitly; original milestone logic is unchanged.</summary>
    /// <param name="details">Current draft details.</param>
    /// <param name="id">Acknowledgement identity to delete.</param>
    /// <param name="updated">New snapshot when successful.</param>
    /// <param name="error">Clear validation message when unsuccessful; empty on success.</param>
    /// <returns>True when the acknowledgement was deleted.</returns>
    internal static bool TryDeleteMilestoneNote(ProgressDetails details, Guid id, out ProgressDetails updated, out string error)
    {
        updated = details;
        error = "";
        if (!details.MilestoneNotes.Any(item => item.Id == id))
        {
            error = "Select an existing milestone note.";
            return false;
        }
        updated = details with { MilestoneNotes = details.MilestoneNotes.Where(item => item.Id != id).ToArray() };
        return true;
    }
}
