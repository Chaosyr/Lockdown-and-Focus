namespace Lockdown_and_Focus.Presentation;

/// <summary>Describes the active tool filters and their effect on results.</summary>
internal static class ToolFilters
{
    /// <summary>Builds a readable summary of the active result filters and their result count.</summary>
    /// <param name="query">Entered search text.</param>
    /// <param name="state">Selected view-state filter label.</param>
    /// <param name="visibility">Selected toolbar-visibility filter label.</param>
    /// <param name="group">Selected group value, empty for ungrouped only, or null for all groups.</param>
    /// <param name="kind">Selected resource type, or null for all types.</param>
    /// <param name="sort">Selected list sort label.</param>
    /// <param name="visible">Number of matching visible results.</param>
    /// <param name="total">Total number of session tools.</param>
    /// <returns>Accessible count summary naming every active filter.</returns>
    internal static string FilterSummary(string query, string state, string visibility, string? group, string? kind,
        string sort, int visible, int total)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(query)) parts.Add("search \"" + query.Trim() + "\"");
        if (state != "All tools") parts.Add("state " + state);
        if (visibility != "All visibility") parts.Add("visibility " + visibility);
        if (group is not null) parts.Add(string.IsNullOrEmpty(group) ? "ungrouped only" : "group " + group);
        if (kind is not null) parts.Add("type " + kind);
        if (sort != "Toolbar order") parts.Add("sort " + sort);
        if (visible == 0)
            return parts.Count == 0 ? "No matching tools." : $"No matching tools. Clear {parts.Count} active filter(s): {string.Join(" · ", parts)}.";
        return parts.Count == 0 ? $"{visible} of {total} tools · no filters applied" :
            $"{visible} of {total} tools · {parts.Count} active filter(s): {string.Join(" · ", parts)}";
    }
}
