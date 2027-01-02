namespace Lockdown_and_Focus.Notebook;

/// <summary>Result of duplicating one exact heading section of a notebook page.</summary>
/// <param name="Page">The page with an exact copy of the selected section inserted immediately after it.</param>
/// <param name="Section">The original heading section that was duplicated.</param>
/// <param name="AddedLineBreak">Whether a line break was inserted before the copy because the source had no trailing line ending.</param>
internal sealed record NotebookSectionDuplicateResult(NotebookPage Page, NotebookSection Section, bool AddedLineBreak);

/// <summary>Pure validation, updated text and summary for duplicating one exact heading section on a notebook page.</summary>
internal static class NotebookSectionDuplicate
{
    /// <summary>Duplicates one exact heading section immediately after itself without changing any other character.</summary>
    /// <param name="page">Current notebook page containing the selected heading section.</param>
    /// <param name="section">Exact heading section of the page whose Markdown is copied in place.</param>
    /// <returns>The updated page identity and title; the original page object stays unchanged.</returns>
    internal static NotebookSectionDuplicateResult Duplicate(NotebookPage page, NotebookSection? section)
    {
        ValidatePageSection(page, section);
        string text = page.Text ?? "";
        string separator = SeparatorFor(text, section!);
        string updated = ResultText(page, section);
        return new NotebookSectionDuplicateResult(page with { Text = updated }, section!, separator.Length > 0);
    }

    /// <summary>Builds the exact page source with the selected section copied immediately after its original source.</summary>
    /// <param name="page">Current notebook page whose original characters stay in their exact order.</param>
    /// <param name="section">Exact heading section of the page to duplicate.</param>
    /// <returns>Page text containing the original section unchanged followed immediately by an exact copy.</returns>
    internal static string ResultText(NotebookPage page, NotebookSection? section)
    {
        ValidatePageSection(page, section);
        string text = page.Text ?? "";
        NotebookSection selected = section!;
        int end = SectionEndOffset(text, selected);
        string separator = SeparatorFor(text, selected);
        string updated = text[..end] + separator + selected.Markdown + text[end..];
        NotebookSection[] sections = NotebookSectionExtract.Sections(updated);
        int originalCount = NotebookSectionExtract.Sections(text).Count(candidate =>
            candidate.Level == selected.Level && candidate.Heading == selected.Heading);
        int copiedCount = sections.Count(candidate =>
            candidate.Level == selected.Level && candidate.Heading == selected.Heading);
        bool originalKept = sections.Any(candidate => candidate.StartLine == selected.StartLine &&
            candidate.Level == selected.Level && candidate.Heading == selected.Heading &&
            candidate.Markdown.StartsWith(selected.Markdown, StringComparison.Ordinal));
        bool copyInserted = sections.Any(candidate => candidate.StartLine == selected.EndLine &&
            candidate.Level == selected.Level && candidate.Heading == selected.Heading &&
            candidate.Markdown == selected.Markdown);
        if (selected.Level is < 1 or > 6 || copiedCount != originalCount + 1 || !originalKept || !copyInserted)
            throw new ArgumentException("The selected heading section cannot be duplicated without changing other text.", nameof(section));
        return updated;
    }

    /// <summary>Describes the expected page change for the duplicate preview and action label.</summary>
    /// <param name="page">Page being changed, or null before a choice exists.</param>
    /// <param name="section">Selected heading section, or null.</param>
    /// <returns>Plain summary of the heading, inserted copy size, preserved original and revision behavior.</returns>
    internal static string Summary(NotebookPage? page, NotebookSection? section)
    {
        if (page is null || section is null)
            return "Select one heading section on the active page to duplicate its exact Markdown immediately after itself.";
        NotebookSectionDuplicateResult result;
        try
        {
            result = Duplicate(page, section);
        }
        catch (ArgumentException exception)
        {
            return exception.Message;
        }
        return $"Duplicate heading '{section.Heading}' on '{page.Title}' · lines {section.StartLine + 1}-{section.EndLine} repeated in place · " +
            $"{section.Markdown.Length:N0} source characters copied · original section and all other text stay exact" +
            (result.AddedLineBreak ? " · matching line ending added before the copy" : "") +
            " · one checkpoint revision";
    }

    private static void ValidatePageSection(NotebookPage page, NotebookSection? section)
    {
        if (page is null || !page.IsValid)
            throw new ArgumentException("A valid notebook page is required.", nameof(page));
        if (!NotebookSectionExtract.BelongsTo(page, section))
            throw new ArgumentException("The selected heading section no longer matches the page.", nameof(section));
    }

    private static string SeparatorFor(string text, NotebookSection section)
    {
        bool endsWithLineBreak = section.Markdown.EndsWith("\r\n", StringComparison.Ordinal) ||
            section.Markdown.EndsWith('\n') || section.Markdown.EndsWith('\r');
        if (endsWithLineBreak)
            return "";
        return text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
    }

    private static int SectionEndOffset(string source, NotebookSection section)
    {
        int line = 0;
        int position = 0;
        while (line < section.EndLine && position < source.Length)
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
