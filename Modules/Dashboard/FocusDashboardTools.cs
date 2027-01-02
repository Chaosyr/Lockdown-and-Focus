using Lockdown_and_Focus.History;
using Lockdown_and_Focus.Session;

namespace Lockdown_and_Focus.Dashboard;

/// <summary>Pure dashboard helpers for local resource filtering and voluntary work planning.</summary>
internal static class FocusDashboardTools
{
    /// <summary>Uses two panes only when the unscaled content viewport can accommodate both.</summary>
    internal static bool SideBySide(double width) => double.IsFinite(width) && width >= 920;

    /// <summary>Matches independent resource state, toolbar visibility and resource-kind choices.</summary>
    /// <param name="state">All, loaded, retained, not open, pinned, hidden or current.</param>
    /// <param name="visibility">All, shown or hidden.</param>
    /// <param name="kind">All, web or desktop.</param>
    /// <param name="open">Whether the resource has a loaded or retained view.</param>
    /// <param name="retained">Whether the resource is retained but not loaded.</param>
    /// <param name="pinned">Whether the resource has a pin assignment.</param>
    /// <param name="hidden">Whether its toolbar button is hidden.</param>
    /// <param name="current">Whether its view is currently displayed.</param>
    /// <param name="resourceKind">Existing tab-manager kind.</param>
    /// <returns>Whether all selected filters match.</returns>
    internal static bool Matches(int state, int visibility, int kind, bool open, bool retained, bool pinned, bool hidden, bool current, string resourceKind)
    {
        bool stateMatches = state switch
        {
            1 => open && !retained,
            2 => retained,
            3 => !open,
            4 => pinned,
            5 => hidden,
            6 => current,
            _ => true
        };
        bool visibilityMatches = visibility switch { 1 => !hidden, 2 => hidden, _ => true };
        bool kindMatches = kind switch
        {
            1 => resourceKind is "Website" or "Web popup",
            2 => resourceKind is "Application" or "Document window",
            _ => true
        };
        return stateMatches && visibilityMatches && kindMatches;
    }

    /// <summary>Ranks a matching command by exact name, prefix, name words, then supporting details.</summary>
    internal static int CommandRank(string name, string detail, string query)
    {
        string term = query.Trim();
        if (term.Length == 0) return 0;
        if (string.Equals(name, term, StringComparison.OrdinalIgnoreCase)) return 0;
        if (name.StartsWith(term, StringComparison.OrdinalIgnoreCase)) return 1;
        if (FocusCompanion.ResourceSearchMatches(name, term)) return 2;
        return FocusCompanion.ResourceSearchMatches(name + " " + detail, term) ? 3 : int.MaxValue;
    }

    /// <summary>Counts nonoverlapping literal occurrences without storing match arrays.</summary>
    internal static int PageMatchCount(string text, string query, bool matchCase)
    {
        if (query.Length == 0) return 0;
        int count = 0, start = 0;
        var comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        while (start <= text.Length - query.Length)
        {
            int found = text.IndexOf(query, start, comparison);
            if (found < 0) break;
            count++;
            start = found + query.Length;
        }
        return count;
    }

    /// <summary>Finds the first literal occurrence in a page, without editing or normalizing its source.</summary>
    internal static int PageMatch(string text, string query, bool matchCase) =>
        query.Length == 0 ? -1 : text.IndexOf(query, matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);

    /// <summary>Returns a bounded display-only excerpt around a verified source match.</summary>
    internal static string MatchExcerpt(string text, int offset, int length)
    {
        if (offset < 0 || offset >= text.Length || length <= 0) return "";
        int first = Math.Max(0, offset - 45);
        int end = (int)Math.Min(text.Length, Math.Min((long)offset + length + 45, (long)first + 180));
        return (first > 0 ? "…" : "") + text[first..end].Replace('\r', ' ').Replace('\n', ' ') + (end < text.Length ? "…" : "");
    }

    /// <summary>Counts exact nonempty group identities without merging differently cased names.</summary>
    internal static (string Name, int Count)[] ResourceGroups(IEnumerable<string> groups) =>
        groups.Where(group => !string.IsNullOrWhiteSpace(group))
            .GroupBy(group => group, StringComparer.Ordinal)
            .Select(group => (Name: group.Key, Count: group.Count()))
            .OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Name, StringComparer.Ordinal).ToArray();

    /// <summary>Finds an existing name with the same trimmed spelling, ignoring case.</summary>
    internal static string? SimilarGroup(IEnumerable<string> groups, string name) =>
        groups.FirstOrDefault(group => string.Equals(group, name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Normalizes absent group labels without altering any nonempty exact identity.</summary>
    internal static string ResourceGroupKey(string group) => string.IsNullOrWhiteSpace(group) ? "" : group;

    /// <summary>Creates stable sections in first-occurrence order, retaining the supplied order inside each section.</summary>
    internal static IEnumerable<IGrouping<string, T>> GroupResources<T>(IEnumerable<T> resources, Func<T, string> group) =>
        resources.GroupBy(resource => ResourceGroupKey(group(resource)), StringComparer.Ordinal);

    /// <summary>Matches the exact group identity, including the ungrouped empty identity.</summary>
    internal static bool GroupMatches(string? selected, string actual) =>
        selected is null || string.Equals(selected, ResourceGroupKey(actual), StringComparison.Ordinal);

    /// <summary>Matches recorded task and outcome without inspecting notebook text or activity.</summary>
    internal static bool HistoryMatches(FocusSessionRecord record, string query, int state) =>
        (state switch { 1 => record.Outcome == FocusSessionRecord.InProgress, 2 => record.Outcome != FocusSessionRecord.InProgress, _ => true }) &&
        FocusCompanion.ResourceSearchMatches(record.Task + " " + record.Outcome, query);

    /// <summary>Matches recorded targets and checklists independently, keeping absent goals distinct from completion.</summary>
    /// <param name="record">Session summary without notebook content.</param>
    /// <param name="goal">Any, reached, below or unset target.</param>
    /// <param name="checklist">Any, finished, unfinished or absent checklist.</param>
    /// <returns>Whether both selections include this session.</returns>
    internal static bool MatchesProgress(FocusSessionRecord record, int goal, int checklist) =>
        (goal switch
        {
            1 => record.Target > 0 && record.Completed >= record.Target,
            2 => record.Target > 0 && record.Completed < record.Target,
            3 => record.Target == 0,
            _ => true
        }) &&
        (checklist switch
        {
            1 => record.Steps > 0 && record.CompletedSteps == record.Steps,
            2 => record.CompletedSteps < record.Steps,
            3 => record.Steps == 0,
            _ => true
        });

    /// <summary>Clamps a zero-based results page, including empty results.</summary>
    internal static int ClampPage(int page, int count, int size) =>
        Math.Clamp(page, 0, Math.Max(0, (Math.Max(0, count) - 1) / Math.Max(1, size)));

    /// <summary>Validates a manually planned block without creating a timer or measuring activity.</summary>
    internal static bool TryBlock(string title, string minutes, out FocusBlock block)
    {
        block = new FocusBlock("", 0);
        if (string.IsNullOrWhiteSpace(title) || !int.TryParse(minutes, out int duration) || duration is < 1 or > 1440)
            return false;
        block = new FocusBlock(title.Trim(), duration);
        return true;
    }

    /// <summary>Calculates a planning pace from explicitly entered quantities, not observed productivity.</summary>
    internal static decimal? UnitsPerHour(int units, int minutes) =>
        units > 0 && minutes is > 0 and <= 1440 ? units * 60m / minutes : null;

    /// <summary>Calculates estimated minutes per unit for a manually entered budget.</summary>
    internal static decimal? MinutesPerUnit(int units, int minutes) =>
        units > 0 && minutes is > 0 and <= 1440 ? (decimal)minutes / units : null;

    /// <summary>Joins a user-authored checkpoint with existing text without discarding either.</summary>
    internal static string AppendCheckpoint(string existing, string note) =>
        string.IsNullOrWhiteSpace(note) ? existing : existing.Length == 0 ? note.Trim() :
        existing + Environment.NewLine + Environment.NewLine + note.Trim();

    /// <summary>Summarizes a note draft by simple whitespace words, characters and display lines.</summary>
    /// <param name="text">Draft text.</param>
    /// <returns>Presentation-only counts for the draft.</returns>
    internal static (int Words, int Characters, int Lines) DraftCounts(string? text)
    {
        string value = text ?? "";
        int words = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        int lines = value.Length == 0 ? 0 : value.Count(character => character == '\n') + 1;
        return (words, value.Length, lines);
    }

    /// <summary>Resolves a named history quick-range button without mutating filters or dates.</summary>
    /// <param name="name">Quick-range label.</param>
    /// <param name="today">Local calendar date.</param>
    /// <returns>Inclusive date range, or nulls for an unknown label.</returns>
    internal static (DateTime? From, DateTime? To) QuickRange(string name, DateTime today) => name switch
    {
        "Today" => (today.Date, today.Date),
        "Yesterday" => (today.Date.AddDays(-1), today.Date.AddDays(-1)),
        "Last 7 days" => (today.Date.AddDays(-6), today.Date),
        "This month" => (new DateTime(today.Year, today.Month, 1), today.Date),
        _ => (null, null)
    };

    /// <summary>Formats the optional checkpoint review as portable Markdown bullets without changing stored data.</summary>
    /// <param name="task">Current task name.</param>
    /// <param name="summary">Checkpoint summary lines.</param>
    /// <param name="nextAction">Optional next action shown in the review.</param>
    /// <returns>Copyable Markdown text.</returns>
    internal static string CheckpointMarkdown(string task, string summary, string? nextAction)
    {
        var builder = new System.Text.StringBuilder();
        builder.Append("## ").Append(task.Trim()).AppendLine();
        foreach (string line in (summary ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            builder.Append("- ").Append(line.Trim()).AppendLine();
        if (!string.IsNullOrWhiteSpace(nextAction))
            builder.Append("- Next action: ").Append(nextAction.Trim()).AppendLine();
        return builder.ToString().TrimEnd();
    }
}

/// <summary>An explicitly planned action and optional timer duration; never a measured activity record.</summary>
/// <param name="Title">User-authored next action.</param>
/// <param name="Minutes">Planned duration in whole minutes.</param>
internal sealed record FocusBlock(string Title, int Minutes)
{
    /// <summary>Readable display label for the local queue.</summary>
    public string Label => $"{(Completed ? "Done" : "Planned")} · {Minutes} min";

    /// <summary>Explicitly marked completion, never inferred from the timer.</summary>
    public bool Completed { get; init; }
}
