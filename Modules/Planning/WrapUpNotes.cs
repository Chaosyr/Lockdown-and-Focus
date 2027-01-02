using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Session;
using System.Globalization;

namespace Lockdown_and_Focus.Planning;

/// <summary>One parked thought with an optional explicit triage category.</summary>
/// <param name="Id">Session-local identity used by a dialog row.</param>
/// <param name="Text">Original parked Markdown without the hidden category marker.</param>
/// <param name="Category">Chosen group, or empty when unsorted.</param>
internal sealed record ParkingItem(string Id, string Text, string Category)
{
    /// <summary>Whether an explicit group was chosen.</summary>
    internal bool IsCategorized => Category.Length > 0;
}

/// <summary>Pure parking lot parsing, grouping, search and copy text. No files or tasks are changed here.</summary>
internal static class ParkingTriage
{
    /// <summary>Four explicit triage groups in display order.</summary>
    internal static readonly string[] Categories = { "Idea", "Follow-up", "Distraction", "Future task" };

    /// <summary>Filter choices; Unsorted selects untagged items only.</summary>
    internal static readonly string[] FilterChoices = { "All items", "Idea", "Follow-up", "Distraction", "Future task", "Unsorted" };

    private const string MarkerPrefix = "<!-- triage:";
    private const string MarkerSuffix = " -->";

    /// <summary>Returns the canonical category name or empty for an unknown/blank value.</summary>
    /// <param name="category">Requested category text.</param>
    /// <returns>Canonical category or empty.</returns>
    internal static string NormalizeCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return "";
        string trimmed = category.Trim();
        foreach (string known in Categories)
            if (string.Equals(known, trimmed, StringComparison.OrdinalIgnoreCase))
                return known;
        return "";
    }

    /// <summary>Parses saved parking Markdown into individually addressable items.</summary>
    /// <remarks>Top-level nonblank lines start items; indented continuation lines stay with the previous item. Blank lines separate items. A trailing hidden HTML comment stores one category without replacing the original text.</remarks>
    /// <param name="text">Saved parking lot text.</param>
    /// <returns>Parsed items in source order; empty when the text has no nonblank content.</returns>
    internal static ParkingItem[] Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<ParkingItem>();
        string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        string[] sourceLines = normalized.Split('\n');
        var blocks = new List<List<string>>();
        List<string>? current = null;
        for (int index = 0; index < sourceLines.Length; index++)
        {
            string line = sourceLines[index];
            if (line.Length == 0)
            {
                int next = index + 1;
                while (next < sourceLines.Length && sourceLines[next].Length == 0)
                    next++;
                if (current is not null && next < sourceLines.Length &&
                    (sourceLines[next][0] == ' ' || sourceLines[next][0] == '\t'))
                {
                    current.Add(line);
                    continue;
                }
                current = null;
                continue;
            }
            if (current is not null && (line[0] == ' ' || line[0] == '\t'))
            {
                current.Add(line);
                continue;
            }
            current = new List<string> { line };
            blocks.Add(current);
        }
        var items = new List<ParkingItem>(blocks.Count);
        foreach (var block in blocks)
        {
            string first = block[0];
            string category = "";
            if (TrySplitMarker(first, out string withoutMarker, out string parsedCategory))
            {
                first = withoutMarker;
                category = parsedCategory;
            }
            string[] lines = new string[block.Count];
            lines[0] = first;
            for (int index = 1; index < block.Count; index++)
                lines[index] = block[index];
            string itemText = string.Join(Environment.NewLine, lines);
            if (string.IsNullOrWhiteSpace(itemText) && category.Length == 0)
                continue;
            items.Add(new ParkingItem("parked-" + (items.Count + 1).ToString(CultureInfo.InvariantCulture), itemText, category));
        }
        return items.ToArray();
    }

    /// <summary>Writes items back to Markdown while keeping original item text and hidden markers.</summary>
    /// <param name="items">Items to write.</param>
    /// <returns>Markdown with one blank line between items; empty when there are no items.</returns>
    internal static string Serialize(IEnumerable<ParkingItem> items)
    {
        var rendered = items.Select(Render).Where(block => block.Length > 0).ToArray();
        return string.Join(Environment.NewLine + Environment.NewLine, rendered);
    }

    /// <summary>Returns a copy with one explicit category, or untagged when the value is blank/unknown.</summary>
    /// <param name="item">Item to relabel.</param>
    /// <param name="category">Canonical or requested category.</param>
    /// <returns>New immutable item; the original is unchanged.</returns>
    internal static ParkingItem SetCategory(ParkingItem item, string? category) =>
        item with { Category = NormalizeCategory(category) };

    /// <summary>Filters by literal text words and one group without changing source order.</summary>
    /// <param name="items">Items to inspect.</param>
    /// <param name="query">Literal case-insensitive search words.</param>
    /// <param name="filter">One of FilterChoices, or blank for all items.</param>
    /// <returns>Matching items, or none for an unknown filter.</returns>
    internal static ParkingItem[] Filter(IEnumerable<ParkingItem> items, string? query, string? filter)
    {
        string term = query?.Trim() ?? "";
        string choice = filter?.Trim() ?? "";
        string group;
        if (choice.Length == 0 || string.Equals(choice, "All items", StringComparison.OrdinalIgnoreCase))
            group = "";
        else if (string.Equals(choice, "Unsorted", StringComparison.OrdinalIgnoreCase))
            group = "Unsorted";
        else
        {
            group = NormalizeCategory(choice);
            if (group.Length == 0)
                return Array.Empty<ParkingItem>();
        }
        return items.Where(item =>
            (group.Length == 0 || (group == "Unsorted" ? item.Category.Length == 0 : item.Category == group)) &&
            (term.Length == 0 || term.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .All(word => item.Text.Contains(word, StringComparison.OrdinalIgnoreCase) ||
                    item.Category.Contains(word, StringComparison.OrdinalIgnoreCase))))
            .ToArray();
    }

    /// <summary>Groups items by the four categories, followed by untagged items.</summary>
    /// <param name="items">Items to group.</param>
    /// <returns>Nonempty groups in display order. Original order is kept inside each group.</returns>
    internal static (string Category, ParkingItem[] Items)[] Group(IEnumerable<ParkingItem> items)
    {
        var source = items.ToArray();
        var groups = new List<(string Category, ParkingItem[] Items)>();
        foreach (string category in Categories)
        {
            var members = source.Where(item => item.Category == category).ToArray();
            if (members.Length > 0)
                groups.Add((category, members));
        }
        var unsorted = source.Where(item => item.Category.Length == 0).ToArray();
        if (unsorted.Length > 0)
            groups.Add(("Unsorted", unsorted));
        return groups.ToArray();
    }

    /// <summary>Builds one destination parking block that keeps the original text and a clear source link.</summary>
    /// <param name="sourceTask">Task that owns the original parked item.</param>
    /// <param name="item">Item to copy.</param>
    /// <returns>Markdown block marked Future task; the source item is not changed.</returns>
    internal static string PromotionBlock(string sourceTask, ParkingItem item)
    {
        string source = string.IsNullOrWhiteSpace(sourceTask) ? "unknown task" : sourceTask.Trim();
        string normalized = item.Text.Replace("\r\n", "\n").Replace('\r', '\n');
        int breakIndex = normalized.IndexOf('\n');
        string first = breakIndex < 0 ? normalized : normalized[..breakIndex];
        string rest = breakIndex < 0 ? "" : normalized[(breakIndex + 1)..];
        string block = first + " (promoted from task \"" + source + "\") " +
            MarkerPrefix + "Future task" + MarkerSuffix;
        if (rest.Length > 0)
            block += Environment.NewLine + rest.Replace("\n", Environment.NewLine);
        return block;
    }

    /// <summary>Appends one promoted block to a destination parking lot without losing existing text.</summary>
    /// <param name="existingParked">Destination parking text; may be empty.</param>
    /// <param name="sourceTask">Source task name for the visible link.</param>
    /// <param name="item">Selected parked item.</param>
    /// <param name="added">True when a new block was appended; false for an exact existing block.</param>
    /// <returns>Unchanged text or existing text plus the new block.</returns>
    internal static string AppendPromotion(string? existingParked, string sourceTask, ParkingItem item, out bool added)
    {
        string existing = existingParked ?? "";
        string block = PromotionBlock(sourceTask, item);
        string normalizedExisting = existing.Replace("\r\n", "\n").Replace('\r', '\n');
        string normalizedBlock = block.Replace("\r\n", "\n").Replace('\r', '\n');
        if (normalizedExisting.Contains(normalizedBlock, StringComparison.Ordinal))
        {
            added = false;
            return existing;
        }
        added = true;
        return existing.Length == 0 ? block : existing + Environment.NewLine + Environment.NewLine + block;
    }

    /// <summary>Appends all selected items once each; duplicates are skipped.</summary>
    /// <param name="existingParked">Destination parking text; may be empty.</param>
    /// <param name="sourceTask">Source task name for source links.</param>
    /// <param name="selected">Explicitly selected parked items.</param>
    /// <param name="added">Count of newly appended blocks.</param>
    /// <returns>Destination parking text with only new blocks appended.</returns>
    internal static string AppendPromotions(string? existingParked, string sourceTask, IEnumerable<ParkingItem>? selected,
        out int added)
    {
        string updated = existingParked ?? "";
        added = 0;
        foreach (var item in selected ?? Array.Empty<ParkingItem>())
        {
            updated = AppendPromotion(updated, sourceTask, item, out bool appended);
            if (appended)
                added++;
        }
        return updated;
    }

    private static string Render(ParkingItem item)
    {
        string text = item.Text.Replace("\r\n", "\n").Replace('\r', '\n');
        if (text.Length == 0)
            return "";
        string category = NormalizeCategory(item.Category);
        if (category.Length == 0)
            return text.Replace("\n", Environment.NewLine);
        int breakIndex = text.IndexOf('\n');
        string first = breakIndex < 0 ? text : text[..breakIndex];
        string rest = breakIndex < 0 ? "" : text[(breakIndex + 1)..];
        string rendered = first + " " + MarkerPrefix + category + MarkerSuffix;
        if (rest.Length > 0)
            rendered += Environment.NewLine + rest.Replace("\n", Environment.NewLine);
        return rendered;
    }

    private static bool TrySplitMarker(string firstLine, out string text, out string category)
    {
        text = firstLine;
        category = "";
        int start = firstLine.LastIndexOf(MarkerPrefix, StringComparison.Ordinal);
        if (start < 0 || !firstLine.EndsWith(MarkerSuffix, StringComparison.Ordinal))
            return false;
        int end = firstLine.Length - MarkerSuffix.Length;
        if (end < start + MarkerPrefix.Length)
            return false;
        string candidate = firstLine.Substring(start + MarkerPrefix.Length, end - (start + MarkerPrefix.Length));
        string normalized = NormalizeCategory(candidate);
        if (normalized.Length == 0)
            return false;
        text = firstLine.Substring(0, start);
        if (text.EndsWith(" ", StringComparison.Ordinal))
            text = text[..^1];
        category = normalized;
        return true;
    }
}

/// <summary>Optional local retrospective built only from accepted task data and explicit user entries.</summary>
/// <param name="TaskName">Task being reviewed.</param>
/// <param name="Progress">Accepted self-reported progress.</param>
/// <param name="Companion">Accepted checklist, plan and notes.</param>
/// <param name="Obstacles">User-entered friction or barriers.</param>
/// <param name="Reflection">User-entered reflection.</param>
internal sealed record SessionRetrospective(string TaskName, FocusProgress Progress, FocusCompanion Companion,
    string Obstacles, string Reflection)
{
    /// <summary>Plain-text summary and reflection ready for an explicit copy action.</summary>
    internal string Compose()
    {
        var parts = new List<string> { SessionRetrospectives.BuildSummary(TaskName, Progress, Companion) };
        if (!string.IsNullOrWhiteSpace(Obstacles))
            parts.Add("Obstacles or friction:" + Environment.NewLine + Obstacles.Trim());
        if (!string.IsNullOrWhiteSpace(Reflection))
            parts.Add("Reflection:" + Environment.NewLine + Reflection.Trim());
        return string.Join(Environment.NewLine + Environment.NewLine, parts);
    }
}

/// <summary>Pure summary builders shared by handoff and retrospective dialogs.</summary>
internal static class SessionRetrospectives
{
    /// <summary>Creates an immutable retrospective from accepted data and trimmed explicit text.</summary>
    internal static SessionRetrospective Create(string? taskName, FocusProgress progress, FocusCompanion companion,
        string? obstacles, string? reflection) =>
        new(taskName?.Trim() ?? "", progress, companion, obstacles?.Trim() ?? "", reflection?.Trim() ?? "");

    /// <summary>Builds a deterministic summary without elapsed-time or attention claims.</summary>
    /// <param name="taskName">Task being reviewed.</param>
    /// <param name="progress">Accepted self-reported progress.</param>
    /// <param name="companion">Accepted checklist, plan and notes.</param>
    /// <returns>Plain text with progress, checklist, next action and saved-note counts.</returns>
    internal static string BuildSummary(string? taskName, FocusProgress progress, FocusCompanion companion)
    {
        string name = string.IsNullOrWhiteSpace(taskName) ? "Current task" : taskName.Trim();
        var lines = new List<string> { "Session retrospective · " + name };
        lines.AddRange(CoreLines(progress, companion));
        lines.Add("Uses only accepted task data and your entries; no activity or attention tracking was performed.");
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Builds the transition summary shown before choosing a handoff action.</summary>
    /// <param name="taskName">Source task name.</param>
    /// <param name="progress">Accepted self-reported progress.</param>
    /// <param name="companion">Accepted checklist, plan and notes.</param>
    /// <returns>Plain text with no time or tracking claims.</returns>
    internal static string BuildHandoffSummary(string? taskName, FocusProgress progress, FocusCompanion companion)
    {
        string name = string.IsNullOrWhiteSpace(taskName) ? "Current task" : taskName.Trim();
        var lines = new List<string> { "Task handoff · " + name };
        lines.AddRange(CoreLines(progress, companion));
        lines.Add("Explicit choices only: save a resume note or copy selected parked ideas. Nothing starts automatically.");
        return string.Join(Environment.NewLine, lines);
    }

    private static List<string> CoreLines(FocusProgress progress, FocusCompanion companion)
    {
        var lines = new List<string>();
        string unit = SessionPlanning.UnitLabel(progress.Unit);
        if (progress.Target > 0)
            lines.Add($"Recorded progress: {progress.Completed}/{progress.Target} {unit} · " +
                (progress.IsComplete ? "goal reached" : $"{progress.Remaining} remaining"));
        else
            lines.Add($"Recorded progress: {progress.Completed} {unit} · no numerical target");
        if (progress.MinimumTarget is int minimum)
            lines.Add($"Minimum viable progress: {minimum} {unit} · " +
                (progress.IsMinimumReached ? "reached" : $"{progress.MinimumRemaining} remaining"));
        if (companion.Steps.Length > 0)
            lines.Add($"Checklist: {companion.CompletedSteps}/{companion.Steps.Length} completed");
        if (!string.IsNullOrWhiteSpace(progress.NextAction))
            lines.Add("Next action: " + progress.NextAction.Trim());
        if (!string.IsNullOrWhiteSpace(companion.Intention))
            lines.Add("Intention: " + companion.Intention.Trim());
        if (!string.IsNullOrWhiteSpace(companion.DefinitionOfDone))
            lines.Add("Stopping point: " + companion.DefinitionOfDone.Trim());
        int parked = ParkingTriage.Parse(companion.Parked).Length;
        int pages = NotebookWorkspace.Pages(companion).Count(page => !string.IsNullOrWhiteSpace(page.Text));
        lines.Add($"Notes saved: {pages} notebook page(s), {parked} parked item(s)");
        return lines;
    }
}

/// <summary>Pure destination validation and copy text for explicit task handoff.</summary>
internal static class TaskHandoff
{
    /// <summary>Builds the transition summary shown by the handoff dialog.</summary>
    internal static string BuildTransitionSummary(string? taskName, FocusProgress progress, FocusCompanion companion) =>
        SessionRetrospectives.BuildHandoffSummary(taskName, progress, companion);

    /// <summary>Validates a destination against the configured task list without starting or moving anything.</summary>
    /// <param name="sourceTask">Current task name.</param>
    /// <param name="requestedDestination">Chosen destination name.</param>
    /// <param name="configuredTasks">Configured task names.</param>
    /// <param name="destination">Canonical configured destination.</param>
    /// <param name="error">Why the choice failed; empty on success.</param>
    /// <returns>True when the destination is another configured task.</returns>
    internal static bool TryResolveDestination(string? sourceTask, string? requestedDestination,
        IEnumerable<string>? configuredTasks, out string destination, out string error)
    {
        destination = "";
        error = "";
        string source = sourceTask?.Trim() ?? "";
        string requested = requestedDestination?.Trim() ?? "";
        if (source.Length == 0)
        {
            error = "Source task is required.";
            return false;
        }
        if (requested.Length == 0)
        {
            error = "Choose a destination task.";
            return false;
        }
        if (string.Equals(source, requested, StringComparison.OrdinalIgnoreCase))
        {
            error = "Choose a different task; the source task cannot be its own destination.";
            return false;
        }
        foreach (string candidate in configuredTasks ?? Array.Empty<string>())
        {
            if (string.Equals(candidate, requested, StringComparison.Ordinal))
            {
                destination = candidate;
                return true;
            }
        }
        error = "The destination task is not in the configured task list.";
        return false;
    }

    /// <summary>Validates copied-before-return destination content; source data is never modified.</summary>
    /// <param name="destinationParked">Existing destination parking text.</param>
    /// <param name="sourceTask">Source task name for visible source links.</param>
    /// <param name="selected">Explicitly selected source parked items.</param>
    /// <param name="updatedParked">New destination parking text when successful.</param>
    /// <param name="copied">Number of newly appended items.</param>
    /// <param name="error">Why nothing new was copied; empty on success.</param>
    /// <returns>True when at least one new promoted item was appended.</returns>
    internal static bool TryCopyParkedItems(string? destinationParked, string? sourceTask,
        IEnumerable<ParkingItem>? selected, out string updatedParked, out int copied, out string error)
    {
        updatedParked = destinationParked ?? "";
        copied = 0;
        error = "";
        string source = sourceTask?.Trim() ?? "";
        if (source.Length == 0)
        {
            error = "Source task is required.";
            return false;
        }
        var items = (selected ?? Array.Empty<ParkingItem>()).ToArray();
        if (items.Length == 0)
        {
            error = "Select at least one parked idea to copy.";
            return false;
        }
        string candidate = ParkingTriage.AppendPromotions(destinationParked, source, items, out copied);
        if (copied == 0)
        {
            error = "The selected parked ideas are already present in the destination task.";
            return false;
        }
        updatedParked = candidate;
        return true;
    }
}
