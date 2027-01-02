namespace Lockdown_and_Focus.Notebook;

/// <summary>Pure validation, appended text and summary for appending a heading section to an existing page.</summary>
internal static class NotebookSectionAppend
{
    /// <summary>Appends one exact heading section from a source page to the end of a target page.</summary>
    /// <param name="source">Current source page containing the selected heading section.</param>
    /// <param name="section">Exact heading section selected from that page.</param>
    /// <param name="target">Target page whose existing source is preserved exactly.</param>
    /// <param name="includeRule">Whether a horizontal Markdown rule separates existing target text from the section.</param>
    /// <returns>A page with the target identity and title and the appended result text.</returns>
    internal static NotebookPage Append(NotebookPage source, NotebookSection? section, NotebookPage target, bool includeRule)
    {
        if (source is null || !source.IsValid)
            throw new ArgumentException("A valid source notebook page is required.", nameof(source));
        if (target is null || !target.IsValid)
            throw new ArgumentException("A valid target notebook page is required.", nameof(target));
        if (!NotebookSectionExtract.BelongsTo(source, section))
            throw new ArgumentException("The selected heading section no longer matches the source page.", nameof(section));
        return target with { Text = ResultText(target, section, includeRule) };
    }

    /// <summary>Builds exact appended page source without changing any original target character.</summary>
    /// <param name="target">Target page whose existing text starts the result.</param>
    /// <param name="section">Valid heading section whose exact Markdown is appended.</param>
    /// <param name="includeRule">Whether a horizontal Markdown rule separates existing and appended text.</param>
    /// <returns>Existing target text followed by the chosen separator and exact section Markdown.</returns>
    internal static string ResultText(NotebookPage target, NotebookSection? section, bool includeRule)
    {
        if (target is null || !target.IsValid)
            throw new ArgumentException("A valid target notebook page is required.", nameof(target));
        if (section is null || !section.IsValid)
            throw new ArgumentException("Select a valid heading section to append.", nameof(section));
        string existing = target.Text ?? "";
        if (existing.Length == 0)
            return section.Markdown;
        string separator = includeRule ? "\n\n---\n\n" : "\n\n";
        return existing + separator + section.Markdown;
    }

    /// <summary>Describes the target page and expected source size for the append preview.</summary>
    /// <param name="target">Target page, or null before a choice exists.</param>
    /// <param name="section">Selected heading section, or null.</param>
    /// <param name="includeRule">Whether the selected separator is a horizontal rule.</param>
    /// <returns>Plain summary of target, size change, separator and preserved original text.</returns>
    internal static string Summary(NotebookPage? target, NotebookSection? section, bool includeRule)
    {
        if (target is null || section is null)
            return "Select one heading section and one target page to preview the appended result.";
        long before = (target.Text ?? "").Length;
        string result;
        try
        {
            result = ResultText(target, section, includeRule);
        }
        catch (ArgumentException)
        {
            return "The selected heading section or target page is not valid.";
        }
        return $"Target '{target.Title}' · {before:N0} → {result.Length:N0} source characters · " +
            $"{(includeRule ? "horizontal rule" : "blank line")} separator · existing target text preserved";
    }
}
