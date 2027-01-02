namespace Lockdown_and_Focus.Notebook;

/// <summary>Result of shifting the heading levels of one exact heading section and all nested headings of a notebook page.</summary>
/// <param name="Page">The page with only the heading markers in the selected section subtree updated.</param>
/// <param name="Section">The exact heading section whose subtree levels were shifted.</param>
/// <param name="Delta">Applied level change: -1 promotes and +1 demotes.</param>
/// <param name="HeadingCount">Number of heading lines shifted, including the selected heading.</param>
internal sealed record NotebookSectionShiftResult(NotebookPage Page, NotebookSection Section, int Delta, int HeadingCount);

/// <summary>Pure validation, updated text and summary for shifting one exact heading section and its nested headings by one level.</summary>
internal static class NotebookSectionShift
{
    /// <summary>Promotes or demotes one exact heading section and every nested heading together without editing any other character.</summary>
    /// <param name="page">Current notebook page containing the selected heading section.</param>
    /// <param name="section">Exact heading section whose subtree heading markers change.</param>
    /// <param name="delta">-1 to promote one level or +1 to demote one level.</param>
    /// <returns>The updated page identity and title with only subtree heading markers changed; the original page stays unchanged.</returns>
    internal static NotebookSectionShiftResult Shift(NotebookPage page, NotebookSection? section, int delta)
    {
        ValidateRequest(page, section, delta);
        var subtree = SubtreeSections(page, section!);
        ValidateRange(subtree, delta);
        string text = ResultText(page, section, delta);
        return new NotebookSectionShiftResult(page with { Text = text }, section!, delta, subtree.Length);
    }

    /// <summary>Builds the exact page source after shifting the selected section subtree heading markers.</summary>
    /// <param name="page">Current notebook page whose body, indentation, spacing, closing hashes and other text stay in order.</param>
    /// <param name="section">Exact heading section of the page to shift.</param>
    /// <param name="delta">-1 to promote one level or +1 to demote one level.</param>
    /// <returns>Page text with only the heading markers in the selected subtree changed.</returns>
    internal static string ResultText(NotebookPage page, NotebookSection? section, int delta)
    {
        ValidateRequest(page, section, delta);
        string text = page.Text ?? "";
        var subtree = SubtreeSections(page, section!);
        ValidateRange(subtree, delta);
        var lines = LineBounds(text);
        foreach (var heading in subtree.OrderByDescending(candidate => candidate.StartLine))
        {
            var (start, contentEnd) = lines[heading.StartLine];
            string line = text[start..contentEnd];
            int indent = 0;
            while (indent < line.Length && indent < 3 && line[indent] == ' ')
                indent++;
            if (indent + heading.Level > line.Length || line.Substring(indent, heading.Level) != new string('#', heading.Level))
                throw new ArgumentException("The selected heading section cannot be shifted without changing other text.", nameof(section));
            string updatedLine = line[..indent] + new string('#', heading.Level + delta) + line[(indent + heading.Level)..];
            text = text[..start] + updatedLine + text[contentEnd..];
        }
        var shifted = NotebookSectionExtract.Sections(text);
        bool headingsPreserved = shifted.Length == NotebookSectionExtract.Sections(page.Text).Length &&
            subtree.All(original => shifted.Any(candidate =>
                candidate.StartLine == original.StartLine && candidate.Heading == original.Heading &&
                candidate.Level == original.Level + delta));
        if (!headingsPreserved)
            throw new ArgumentException("The selected heading section cannot be shifted without changing other text.", nameof(section));
        return text;
    }

    /// <summary>Describes the expected page change for the heading shift preview and action label.</summary>
    /// <param name="page">Page being changed, or null before a choice exists.</param>
    /// <param name="section">Selected heading section, or null.</param>
    /// <param name="delta">-1 to promote one level or +1 to demote one level.</param>
    /// <returns>Plain summary of the direction, shifted heading count, preserved text and revision behavior.</returns>
    internal static string Summary(NotebookPage? page, NotebookSection? section, int delta)
    {
        if (page is null || section is null)
            return "Select one heading section on the active page and promote or demote it with all nested headings.";
        if (delta is not (-1 or 1))
            return "Choose Promote one level or Demote one level. A zero or multi-level shift is not allowed.";
        NotebookSectionShiftResult result;
        try
        {
            result = Shift(page, section, delta);
        }
        catch (ArgumentException exception)
        {
            return exception.Message;
        }
        long before = (page.Text ?? "").Length;
        string direction = delta < 0 ? "Promote" : "Demote";
        return $"{direction} heading '{section.Heading}' and {result.HeadingCount - 1} nested heading(s) by one level on '{page.Title}' · " +
            $"{before:N0} → {result.Page.Text.Length:N0} source characters · body, indentation, spacing, closing hashes and all other text stay exact · one checkpoint revision";
    }

    private static void ValidateRequest(NotebookPage page, NotebookSection? section, int delta)
    {
        if (page is null || !page.IsValid)
            throw new ArgumentException("A valid notebook page is required.", nameof(page));
        if (!NotebookSectionExtract.BelongsTo(page, section))
            throw new ArgumentException("The selected heading section no longer matches the page.", nameof(section));
        if (delta is not (-1 or 1))
            throw new ArgumentException("Choose Promote one level or Demote one level. A zero or multi-level shift is not allowed.", nameof(delta));
    }

    private static NotebookSection[] SubtreeSections(NotebookPage page, NotebookSection section)
    {
        var subtree = NotebookSectionExtract.Sections(page)
            .Where(candidate => candidate.StartLine >= section.StartLine && candidate.StartLine < section.EndLine)
            .ToArray();
        if (subtree.Length == 0 || subtree[0].StartLine != section.StartLine || subtree[0].Level != section.Level)
            throw new ArgumentException("The selected heading section no longer matches the page.", nameof(section));
        return subtree;
    }

    private static void ValidateRange(NotebookSection[] subtree, int delta)
    {
        if (delta < 0 && subtree.Any(section => section.Level <= 1))
            throw new ArgumentException("A level 1 heading cannot be promoted. Choose Demote one level instead.", nameof(delta));
        if (delta > 0 && subtree.Any(section => section.Level >= 6))
            throw new ArgumentException("The section contains a level 6 heading and cannot be demoted. Choose Promote one level instead.", nameof(delta));
    }

    private static (int Start, int ContentEnd)[] LineBounds(string source)
    {
        var lines = new List<(int Start, int ContentEnd)>();
        int position = 0;
        while (position < source.Length)
        {
            int start = position;
            while (position < source.Length && source[position] is not ('\r' or '\n'))
                position++;
            int contentEnd = position;
            if (position < source.Length)
            {
                if (source[position] == '\r' && position + 1 < source.Length && source[position + 1] == '\n')
                    position += 2;
                else
                    position++;
            }
            lines.Add((start, contentEnd));
        }
        return lines.ToArray();
    }
}
