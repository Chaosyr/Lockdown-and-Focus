namespace Lockdown_and_Focus.Notebook;

/// <summary>Pure validation, inserted text and summary for inserting a heading section at a target heading.</summary>
internal static class NotebookSectionInsert
{
    /// <summary>Inserts one exact heading section from a source page before or after a target heading section.</summary>
    /// <param name="source">Current source page containing the selected heading section.</param>
    /// <param name="section">Exact heading section selected from that page.</param>
    /// <param name="target">Target page whose existing source is preserved exactly.</param>
    /// <param name="anchor">Exact heading section of the target page that marks the insertion boundary.</param>
    /// <param name="after">True to insert after the target heading section; false to insert before it.</param>
    /// <param name="includeRule">Whether a horizontal Markdown rule separates the inserted section from existing text at its boundary.</param>
    /// <returns>A page with the target identity and title and the inserted result text.</returns>
    internal static NotebookPage Insert(NotebookPage source, NotebookSection? section, NotebookPage target,
        NotebookSection? anchor, bool after, bool includeRule)
    {
        if (source is null || !source.IsValid)
            throw new ArgumentException("A valid source notebook page is required.", nameof(source));
        if (target is null || !target.IsValid)
            throw new ArgumentException("A valid target notebook page is required.", nameof(target));
        if (!NotebookSectionExtract.BelongsTo(source, section))
            throw new ArgumentException("The selected heading section no longer matches the source page.", nameof(section));
        if (!NotebookSectionExtract.BelongsTo(target, anchor))
            throw new ArgumentException("The target heading section no longer matches the target page.", nameof(anchor));
        return target with { Text = ResultText(target, section, anchor, after, includeRule) };
    }

    /// <summary>Builds exact inserted page source without changing any original target character.</summary>
    /// <param name="target">Target page whose existing text stays in its original order.</param>
    /// <param name="section">Valid heading section whose exact Markdown is inserted.</param>
    /// <param name="anchor">Valid heading section of the target page marking the boundary.</param>
    /// <param name="after">True to insert after the target heading section; false to insert before it.</param>
    /// <param name="includeRule">Whether a horizontal Markdown rule separates the inserted section from existing text at its boundary.</param>
    /// <returns>Existing target text with the exact section Markdown inserted at the chosen heading boundary.</returns>
    internal static string ResultText(NotebookPage target, NotebookSection? section, NotebookSection? anchor,
        bool after, bool includeRule)
    {
        if (target is null || !target.IsValid)
            throw new ArgumentException("A valid target notebook page is required.", nameof(target));
        if (section is null || !section.IsValid)
            throw new ArgumentException("Select a valid heading section to insert.", nameof(section));
        if (anchor is null || !anchor.IsValid || !NotebookSectionExtract.BelongsTo(target, anchor))
            throw new ArgumentException("Select a valid target heading section for the insertion boundary.", nameof(anchor));
        string existing = target.Text ?? "";
        int offset = BoundaryOffset(existing, anchor, after);
        string block = section.Markdown;
        if (offset == 0)
            return existing.Length == 0 ? block : block + Separator(includeRule) + existing;
        string prefix = existing[..offset];
        string suffix = existing[offset..];
        if (suffix.Length > 0 && !block.EndsWith('\n'))
            block += "\n\n";
        return prefix + Separator(includeRule) + block + suffix;
    }

    /// <summary>Describes the target page, anchor section and expected source size for the insert preview.</summary>
    /// <param name="target">Target page, or null before a choice exists.</param>
    /// <param name="section">Selected source heading section, or null.</param>
    /// <param name="anchor">Selected target heading section, or null.</param>
    /// <param name="after">True to insert after the target heading section; false to insert before it.</param>
    /// <param name="includeRule">Whether the selected separator is a horizontal rule.</param>
    /// <returns>Plain summary of target, anchor position, size change, separator and preserved original text.</returns>
    internal static string Summary(NotebookPage? target, NotebookSection? section, NotebookSection? anchor,
        bool after, bool includeRule)
    {
        if (target is null || section is null || anchor is null)
            return "Select one source heading section, one target page and one target heading boundary to preview the inserted result.";
        long before = (target.Text ?? "").Length;
        string result;
        try
        {
            result = ResultText(target, section, anchor, after, includeRule);
        }
        catch (ArgumentException)
        {
            return "The selected source heading section, target page or target heading boundary is not valid.";
        }
        return $"Target '{target.Title}' · {before:N0} → {result.Length:N0} source characters · " +
            $"{(after ? "after" : "before")} heading '{anchor.Heading}' · " +
            $"{(includeRule ? "horizontal rule" : "blank line")} at the boundary · existing target text preserved";
    }

    private static string Separator(bool includeRule) => includeRule ? "\n\n---\n\n" : "\n\n";

    private static int BoundaryOffset(string source, NotebookSection anchor, bool after)
    {
        int lineIndex = after ? anchor.EndLine : anchor.StartLine;
        if (lineIndex <= 0)
            return 0;
        int line = 0;
        int position = 0;
        while (line < lineIndex && position < source.Length)
        {
            while (position < source.Length && source[position] is not ('\r' or '\n'))
                position++;
            if (position < source.Length)
            {
                if (source[position] == '\r' && position + 1 < source.Length && source[position + 1] == '\n')
                    position += 2;
                else
                    position++;
            }
            line++;
        }
        return position;
    }
}
