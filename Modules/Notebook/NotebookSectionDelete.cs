namespace Lockdown_and_Focus.Notebook;

/// <summary>Result of deleting one exact heading section and all its nested content from a notebook page.</summary>
/// <param name="Page">The page with the selected heading section removed and all other characters preserved.</param>
/// <param name="Section">The exact heading section that was removed.</param>
/// <param name="RemovedHeadings">Number of heading lines removed, including the selected heading.</param>
internal sealed record NotebookSectionDeleteResult(NotebookPage Page, NotebookSection Section, int RemovedHeadings);

/// <summary>Pure validation, updated text and summary for deleting one exact heading section from a notebook page.</summary>
internal static class NotebookSectionDelete
{
    /// <summary>Deletes one exact heading section and all nested headings and body text without changing any other character.</summary>
    /// <param name="page">Current notebook page containing the selected heading section.</param>
    /// <param name="section">Exact heading section of the page whose Markdown is removed.</param>
    /// <returns>The updated page identity and title; the original page object stays unchanged.</returns>
    internal static NotebookSectionDeleteResult Delete(NotebookPage page, NotebookSection? section)
    {
        ValidatePageSection(page, section);
        string text = page.Text ?? "";
        var sections = NotebookSectionExtract.Sections(page);
        int removedHeadings = sections.Count(candidate => candidate.StartLine >= section!.StartLine && candidate.StartLine < section.EndLine);
        string updated = ResultText(page, section);
        return new NotebookSectionDeleteResult(page with { Text = updated }, section!, removedHeadings);
    }

    /// <summary>Builds the exact page source with the selected heading section removed.</summary>
    /// <param name="page">Current notebook page whose other characters stay in their original order.</param>
    /// <param name="section">Exact heading section of the page to delete.</param>
    /// <returns>Page text with the selected section and its nested content removed exactly.</returns>
    internal static string ResultText(NotebookPage page, NotebookSection? section)
    {
        ValidatePageSection(page, section);
        string text = page.Text ?? "";
        int start = BoundaryOffset(text, section!.StartLine);
        int end = BoundaryOffset(text, section.EndLine);
        if (start < 0 || end < start || end > text.Length || end - start != section.Markdown.Length ||
            !string.Equals(text.Substring(start, end - start), section.Markdown, StringComparison.Ordinal))
            throw new ArgumentException("The selected heading section no longer matches the page.", nameof(section));
        string updated = text[..start] + text[end..];
        var originalSections = NotebookSectionExtract.Sections(page);
        var removedSections = originalSections.Where(candidate => candidate.StartLine >= section.StartLine && candidate.StartLine < section.EndLine).ToArray();
        var remainingSections = NotebookSectionExtract.Sections(updated);
        if (removedSections.Length == 0 || remainingSections.Length != originalSections.Length - removedSections.Length ||
            removedSections.Any(removed => remainingSections.Any(candidate =>
                candidate.StartLine == removed.StartLine && candidate.Level == removed.Level && candidate.Heading == removed.Heading)))
            throw new ArgumentException("The selected heading section cannot be deleted without changing other text.", nameof(section));
        return updated;
    }

    /// <summary>Describes the expected page change for the delete preview and action label.</summary>
    /// <param name="page">Page being changed, or null before a choice exists.</param>
    /// <param name="section">Selected heading section, or null.</param>
    /// <returns>Plain summary of the heading, removed lines and size, preserved other text and revision behavior.</returns>
    internal static string Summary(NotebookPage? page, NotebookSection? section)
    {
        if (page is null || section is null)
            return "Select one heading section on the active page to delete it with all nested headings and body text.";
        NotebookSectionDeleteResult result;
        try
        {
            result = Delete(page, section);
        }
        catch (ArgumentException exception)
        {
            return exception.Message;
        }
        long before = (page.Text ?? "").Length;
        return $"Delete heading '{section.Heading}' and {result.RemovedHeadings - 1} nested heading(s) on '{page.Title}' · " +
            $"lines {section.StartLine + 1}-{section.EndLine} removed · {before:N0} → {result.Page.Text.Length:N0} source characters · " +
            "all other text stays exact · previous revision stays in history · one checkpoint revision";
    }

    private static void ValidatePageSection(NotebookPage page, NotebookSection? section)
    {
        if (page is null || !page.IsValid)
            throw new ArgumentException("A valid notebook page is required.", nameof(page));
        if (!NotebookSectionExtract.BelongsTo(page, section))
            throw new ArgumentException("The selected heading section no longer matches the page.", nameof(section));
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
