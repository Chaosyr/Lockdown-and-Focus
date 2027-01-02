namespace Lockdown_and_Focus.Notebook;

/// <summary>Result of moving one exact heading section of a notebook page before or after another heading of the same page.</summary>
/// <param name="Page">The active page with its selected heading section moved to the chosen anchor position.</param>
/// <param name="Section">The exact heading section that was moved.</param>
/// <param name="Anchor">The anchor heading section that stayed in place.</param>
/// <param name="After">True when the section was placed after the anchor section; false when placed before it.</param>
internal sealed record NotebookSectionReorderResult(NotebookPage Page, NotebookSection Section, NotebookSection Anchor, bool After);

/// <summary>Pure validation, reordered text and summary for moving a heading section within the same notebook page.</summary>
internal static class NotebookSectionReorder
{
    /// <summary>Moves one exact heading section before or after another heading of the same page.</summary>
    /// <param name="page">Current notebook page containing both sections.</param>
    /// <param name="section">Exact heading section to move.</param>
    /// <param name="anchor">Different exact heading section of the same page that marks the destination boundary.</param>
    /// <param name="after">True to place the moved section immediately after the anchor section; false to place it before.</param>
    /// <returns>The updated page identity and title with reordered text; the original page object stays unchanged.</returns>
    internal static NotebookSectionReorderResult Reorder(NotebookPage page, NotebookSection? section, NotebookSection? anchor, bool after)
    {
        if (page is null || !page.IsValid)
            throw new ArgumentException("A valid notebook page is required.", nameof(page));
        if (!NotebookSectionExtract.BelongsTo(page, section))
            throw new ArgumentException("The selected heading section no longer matches the page.", nameof(section));
        if (!NotebookSectionExtract.BelongsTo(page, anchor))
            throw new ArgumentException("The selected anchor heading section no longer matches the page.", nameof(anchor));
        if (section!.StartLine == anchor!.StartLine)
            throw new ArgumentException("Choose an anchor section different from the section you are moving.", nameof(anchor));
        if (section.EndLine > anchor.StartLine && anchor.EndLine > section.StartLine)
            throw new ArgumentException("Choose an anchor section that is not nested inside the section you are moving.", nameof(anchor));
        string text = ResultText(page, section, anchor, after);
        if (text == (page.Text ?? ""))
            throw new ArgumentException("The selected section is already in that position. Choose another anchor or before/after position.", nameof(anchor));
        return new NotebookSectionReorderResult(page with { Text = text }, section, anchor, after);
    }

    /// <summary>Builds the exact reordered page source with only the selected section moved.</summary>
    /// <param name="page">Page whose other characters stay in their original order.</param>
    /// <param name="section">Exact heading section of the page to move.</param>
    /// <param name="anchor">Different exact heading section of the page marking the destination boundary.</param>
    /// <param name="after">True to place the moved section after the anchor section; false to place it before.</param>
    /// <returns>The reordered page text, or the original text when the chosen position is unchanged.</returns>
    internal static string ResultText(NotebookPage page, NotebookSection? section, NotebookSection? anchor, bool after)
    {
        if (page is null || !page.IsValid)
            throw new ArgumentException("A valid notebook page is required.", nameof(page));
        if (!NotebookSectionExtract.BelongsTo(page, section))
            throw new ArgumentException("The selected heading section no longer matches the page.", nameof(section));
        if (!NotebookSectionExtract.BelongsTo(page, anchor))
            throw new ArgumentException("The selected anchor heading section no longer matches the page.", nameof(anchor));
        if (section!.StartLine == anchor!.StartLine)
            throw new ArgumentException("Choose an anchor section different from the section you are moving.", nameof(anchor));
        if (section.EndLine > anchor.StartLine && anchor.EndLine > section.StartLine)
            throw new ArgumentException("Choose an anchor section that is not nested inside the section you are moving.", nameof(anchor));
        string text = page.Text ?? "";
        int sectionStart = BoundaryOffset(text, section.StartLine);
        int sectionEnd = BoundaryOffset(text, section.EndLine);
        int anchorStart = BoundaryOffset(text, anchor.StartLine);
        int anchorEnd = BoundaryOffset(text, anchor.EndLine);
        int removedLength = sectionEnd - sectionStart;
        string remainder = text[..sectionStart] + text[sectionEnd..];
        int adjustedAnchorStart = anchorStart > sectionStart ? anchorStart - removedLength : anchorStart;
        int adjustedAnchorEnd = anchorEnd > sectionStart ? anchorEnd - removedLength : anchorEnd;
        int offset = after ? adjustedAnchorEnd : adjustedAnchorStart;
        string prefix = remainder[..offset];
        string suffix = remainder[offset..];
        string block = section.Markdown;
        if (suffix.Length > 0 && !block.EndsWith('\n') && !suffix.StartsWith('\n') && !suffix.StartsWith('\r'))
            block += "\n\n";
        return prefix + block + suffix;
    }

    /// <summary>Describes the expected page change for the reorder preview and action label.</summary>
    /// <param name="page">Page being reordered, or null before a choice exists.</param>
    /// <param name="section">Selected heading section to move, or null.</param>
    /// <param name="anchor">Selected anchor heading section, or null.</param>
    /// <param name="after">True to place the moved section after the anchor section; false to place it before.</param>
    /// <returns>Plain summary of the moved heading, anchor, position, size change and preserved text.</returns>
    internal static string Summary(NotebookPage? page, NotebookSection? section, NotebookSection? anchor, bool after)
    {
        if (page is null || section is null || anchor is null)
            return "Select one heading section to move and one different anchor heading on the active page.";
        long before = (page.Text ?? "").Length;
        NotebookSectionReorderResult result;
        try
        {
            result = Reorder(page, section, anchor, after);
        }
        catch (ArgumentException exception)
        {
            return exception.Message;
        }
        return $"Move '{section.Heading}' {(after ? "after" : "before")} '{anchor.Heading}' on '{page.Title}' · " +
            $"{before:N0} → {result.Page.Text.Length:N0} source characters · all other text stays in order · one checkpoint revision";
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
