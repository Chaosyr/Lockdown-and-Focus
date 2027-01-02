namespace Lockdown_and_Focus.Notebook;

/// <summary>Result of moving one exact heading section from a source page to a different target page.</summary>
/// <param name="Source">Source page with only the exact moved section removed.</param>
/// <param name="Target">Target page with its original text followed by the exact moved section.</param>
/// <param name="Section">The exact heading section that was moved.</param>
internal sealed record NotebookSectionMoveResult(NotebookPage Source, NotebookPage Target, NotebookSection Section);

/// <summary>Pure validation, moved text and summary for moving a heading section between two notebook pages.</summary>
internal static class NotebookSectionMove
{
    /// <summary>Moves one exact heading section from a source page to the end of a different target page.</summary>
    /// <param name="source">Current source page containing the selected heading section.</param>
    /// <param name="section">Exact heading section selected from the source page.</param>
    /// <param name="target">Different target page whose existing source is preserved exactly.</param>
    /// <param name="includeRule">Whether a horizontal Markdown rule separates existing target text from the moved section.</param>
    /// <returns>Both updated pages; the original page objects stay unchanged.</returns>
    internal static NotebookSectionMoveResult Move(NotebookPage source, NotebookSection? section, NotebookPage target, bool includeRule)
    {
        if (source is null || !source.IsValid)
            throw new ArgumentException("A valid source notebook page is required.", nameof(source));
        if (target is null || !target.IsValid)
            throw new ArgumentException("A valid target notebook page is required.", nameof(target));
        if (source.Id == target.Id)
            throw new ArgumentException("The target page must be different from the source page.", nameof(target));
        if (!NotebookSectionExtract.BelongsTo(source, section))
            throw new ArgumentException("The selected heading section no longer matches the source page.", nameof(section));
        return new NotebookSectionMoveResult(
            source with { Text = SourceText(source, section) },
            target with { Text = TargetText(target, section, includeRule) },
            section!);
    }

    /// <summary>Builds the source page text with only the exact selected heading section removed.</summary>
    /// <param name="source">Source page whose remaining characters stay in their original order.</param>
    /// <param name="section">Exact heading section of the source page to remove.</param>
    /// <returns>Exact source text before and after the removed section, with no other edits.</returns>
    internal static string SourceText(NotebookPage source, NotebookSection? section)
    {
        if (source is null || !source.IsValid)
            throw new ArgumentException("A valid source notebook page is required.", nameof(source));
        if (section is null || !section.IsValid || !NotebookSectionExtract.BelongsTo(source, section))
            throw new ArgumentException("The selected heading section no longer matches the source page.", nameof(section));
        string text = source.Text ?? "";
        int start = BoundaryOffset(text, section.StartLine);
        int end = BoundaryOffset(text, section.EndLine);
        return text[..start] + text[end..];
    }

    /// <summary>Builds the target page text with all existing target characters preserved before the moved section.</summary>
    /// <param name="target">Target page whose original text is preserved exactly.</param>
    /// <param name="section">Exact heading section to append to the target page.</param>
    /// <param name="includeRule">Whether a horizontal Markdown rule separates existing target text from the moved section.</param>
    /// <returns>Existing target text followed by the chosen separator and exact section Markdown, or only the section for an empty target.</returns>
    internal static string TargetText(NotebookPage target, NotebookSection? section, bool includeRule)
    {
        if (target is null || !target.IsValid)
            throw new ArgumentException("A valid target notebook page is required.", nameof(target));
        return NotebookSectionAppend.ResultText(target, section, includeRule);
    }

    /// <summary>Describes both expected page changes for the move preview and action label.</summary>
    /// <param name="source">Source page, or null before a choice exists.</param>
    /// <param name="section">Selected source heading section, or null.</param>
    /// <param name="target">Target page, or null.</param>
    /// <param name="includeRule">Whether the selected separator is a horizontal rule.</param>
    /// <returns>Plain summary of both page sizes, the moved heading and preserved remaining text.</returns>
    internal static string Summary(NotebookPage? source, NotebookSection? section, NotebookPage? target, bool includeRule)
    {
        if (source is null || section is null || target is null)
            return "Select one source heading section and one different target page to preview the move.";
        NotebookSectionMoveResult result;
        try
        {
            result = Move(source, section, target, includeRule);
        }
        catch (ArgumentException)
        {
            return "The selected source heading section or target page is not valid for moving. Choose a different target page and reopen the dialog if needed.";
        }
        long sourceBefore = (source.Text ?? "").Length;
        long targetBefore = (target.Text ?? "").Length;
        return $"Move '{section.Heading}' from '{source.Title}' ({sourceBefore:N0} → {result.Source.Text.Length:N0} source characters) " +
            $"to '{target.Title}' ({targetBefore:N0} → {result.Target.Text.Length:N0} source characters) · " +
            $"{(includeRule ? "horizontal rule" : "blank line")} separator · remaining source text and existing target text preserved exactly";
    }

    private static int BoundaryOffset(string source, int lineIndex)
    {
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
