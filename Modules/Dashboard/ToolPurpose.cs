namespace Lockdown_and_Focus.Dashboard;

/// <summary>Optional short purpose label for one configured tool, independent of its name and target.</summary>
/// <param name="Target">Exact configured target identity.</param>
/// <param name="Label">Short user-written purpose label.</param>
internal sealed record ToolPurposeEntry(string Target, string Label);

/// <summary>Validates optional per-tool purpose labels for preview and tooltip use only.</summary>
internal static class ToolPurposes
{
    /// <summary>Maximum visible label length in characters; labels are orientation, not notes.</summary>
    internal const int MaximumLabelLength = 80;

    /// <summary>Checks one label without treating a blank label as an error.</summary>
    /// <param name="label">Candidate label; null is treated as blank.</param>
    /// <returns>Trimmed label, or empty when blank.</returns>
    /// <exception cref="ArgumentException">The label contains a line break or exceeds the short-label bound.</exception>
    internal static string Normalize(string? label)
    {
        string text = (label ?? "").Trim();
        if (text.Length > MaximumLabelLength)
            throw new ArgumentException($"Purpose labels are limited to {MaximumLabelLength} characters.");
        if (text.Contains('\n') || text.Contains('\r'))
            throw new ArgumentException("Purpose labels must stay on one line.");
        return text;
    }

    /// <summary>Validates task-local purpose entries and rejects duplicate or malformed records.</summary>
    /// <param name="entries">Candidate entries.</param>
    /// <returns>True when every entry is valid and each target appears at most once.</returns>
    internal static bool Valid(IReadOnlyList<ToolPurposeEntry>? entries)
    {
        if (entries is null) return false;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.Target) || !seen.Add(entry.Target)) return false;
            try
            {
                string label = Normalize(entry.Label);
                if (label.Length == 0 || label != entry.Label) return false;
            }
            catch (ArgumentException) { return false; }
        }
        return true;
    }

    /// <summary>Finds the purpose label for an exact configured target.</summary>
    /// <param name="entries">Validated entries.</param>
    /// <param name="target">Configured target.</param>
    /// <returns>Label when present, otherwise empty.</returns>
    internal static string LabelFor(IReadOnlyList<ToolPurposeEntry>? entries, string? target)
    {
        if (entries is null || string.IsNullOrWhiteSpace(target)) return "";
        var entry = entries.FirstOrDefault(item => string.Equals(item.Target, target, StringComparison.OrdinalIgnoreCase));
        return entry?.Label ?? "";
    }

    /// <summary>Adds, changes or clears one purpose label while preserving other targets.</summary>
    /// <param name="entries">Validated entries.</param>
    /// <param name="target">Configured target.</param>
    /// <param name="label">New label; blank clears the purpose.</param>
    /// <returns>Sorted validated replacement entries.</returns>
    internal static ToolPurposeEntry[] Set(IReadOnlyList<ToolPurposeEntry> entries, string target, string? label)
    {
        if (!Valid(entries)) throw new ArgumentException("Invalid tool purpose entries.", nameof(entries));
        if (string.IsNullOrWhiteSpace(target)) throw new ArgumentException("Choose a configured tool target.", nameof(target));
        string normalized = Normalize(label);
        var result = entries.Where(entry => !string.Equals(entry.Target, target, StringComparison.OrdinalIgnoreCase)).ToList();
        if (normalized.Length > 0)
            result.Add(new ToolPurposeEntry(target, normalized));
        return result.OrderBy(entry => entry.Target, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <summary>Compares two valid snapshots for stale-write checks.</summary>
    /// <param name="left">First valid entries.</param>
    /// <param name="right">Second valid entries.</param>
    /// <returns>True when both snapshots contain the same labels.</returns>
    internal static bool Same(IReadOnlyList<ToolPurposeEntry> left, IReadOnlyList<ToolPurposeEntry> right)
    {
        if (!Valid(left) || !Valid(right) || left.Count != right.Count) return false;
        var first = left.OrderBy(item => item.Target, StringComparer.OrdinalIgnoreCase).ToArray();
        var second = right.OrderBy(item => item.Target, StringComparer.OrdinalIgnoreCase).ToArray();
        for (int index = 0; index < first.Length; index++)
            if (!string.Equals(first[index].Target, second[index].Target, StringComparison.OrdinalIgnoreCase) ||
                first[index].Label != second[index].Label) return false;
        return true;
    }

    /// <summary>Combines an optional purpose with a default tooltip without changing click behavior.</summary>
    /// <param name="entries">Validated entries.</param>
    /// <param name="target">Configured target.</param>
    /// <param name="defaultDetail">Existing tooltip detail such as target text or name.</param>
    /// <returns>Purpose plus original detail, or original detail when no purpose exists.</returns>
    internal static string Tooltip(IReadOnlyList<ToolPurposeEntry>? entries, string target, string defaultDetail)
    {
        string purpose = LabelFor(entries, target);
        return purpose.Length == 0 ? defaultDetail : purpose + " · " + defaultDetail;
    }

    /// <summary>Readable line added to the task resource preview when a purpose exists.</summary>
    /// <param name="entries">Validated entries.</param>
    /// <param name="target">Configured target.</param>
    /// <returns>Purpose line, or empty when none exists.</returns>
    internal static string PreviewLine(IReadOnlyList<ToolPurposeEntry>? entries, string target)
    {
        string purpose = LabelFor(entries, target);
        return purpose.Length == 0 ? "" : "Purpose: " + purpose;
    }
}
