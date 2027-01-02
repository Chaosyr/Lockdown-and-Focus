namespace Lockdown_and_Focus.Notebook;

/// <summary>Result of changing the Markdown heading level of one exact heading section of a notebook page.</summary>
/// <param name="Page">The page with only the selected heading marker line updated.</param>
/// <param name="Section">The exact heading section whose marker was changed.</param>
/// <param name="Level">The new one-through-six heading level.</param>
internal sealed record NotebookSectionLevelResult(NotebookPage Page, NotebookSection Section, int Level);

/// <summary>Pure validation, updated text and summary for changing one exact heading section level.</summary>
internal static class NotebookSectionLevel
{
    /// <summary>Changes the heading level marker of one exact heading section without editing any other character.</summary>
    /// <param name="page">Current notebook page containing the selected heading section.</param>
    /// <param name="section">Exact heading section of the page whose heading marker changes.</param>
    /// <param name="level">New heading level from one through six.</param>
    /// <returns>The updated page identity and title with only the heading marker changed; the original page stays unchanged.</returns>
    internal static NotebookSectionLevelResult Change(NotebookPage page, NotebookSection? section, int level)
    {
        ValidateRequest(page, section, level);
        if (section!.Level == level)
            throw new ArgumentException("The selected heading already uses that level. Choose a different heading level.", nameof(level));
        string text = ResultText(page, section, level);
        return new NotebookSectionLevelResult(page with { Text = text }, section, level);
    }

    /// <summary>Builds the exact page source after changing only the selected heading marker.</summary>
    /// <param name="page">Current notebook page whose other characters stay in their original order.</param>
    /// <param name="section">Exact heading section of the page to update.</param>
    /// <param name="level">New heading level from one through six; the current level returns the original text.</param>
    /// <returns>Page text with only the heading marker changed, or the original text when the level is unchanged.</returns>
    internal static string ResultText(NotebookPage page, NotebookSection? section, int level)
    {
        ValidateRequest(page, section, level);
        string text = page.Text ?? "";
        if (section!.Level == level)
            return text;
        int lineStart = BoundaryOffset(text, section.StartLine);
        int lineEnd = lineStart;
        while (lineEnd < text.Length && text[lineEnd] is not ('\r' or '\n'))
            lineEnd++;
        string line = text[lineStart..lineEnd];
        int indent = 0;
        while (indent < line.Length && indent < 3 && line[indent] == ' ')
            indent++;
        string updatedLine = line[..indent] + new string('#', level) + line[(indent + section.Level)..];
        return text[..lineStart] + updatedLine + text[lineEnd..];
    }

    /// <summary>Describes the expected page change for the heading level preview and action label.</summary>
    /// <param name="page">Page being changed, or null before a choice exists.</param>
    /// <param name="section">Selected heading section, or null.</param>
    /// <param name="level">New heading level from one through six.</param>
    /// <returns>Plain summary of the heading, old and new levels, size change and preserved text.</returns>
    internal static string Summary(NotebookPage? page, NotebookSection? section, int level)
    {
        if (page is null || section is null)
            return "Select one heading section on the active page and a different heading level.";
        if (level is < 1 or > 6)
            return "Choose a heading level from one through six.";
        NotebookSectionLevelResult result;
        try
        {
            result = Change(page, section, level);
        }
        catch (ArgumentException exception)
        {
            return exception.Message;
        }
        long before = (page.Text ?? "").Length;
        return $"Change heading '{section.Heading}' from level {section.Level} to level {level} on '{page.Title}' · " +
            $"{before:N0} → {result.Page.Text.Length:N0} source characters · only the selected heading marker changes · one checkpoint revision";
    }

    private static void ValidateRequest(NotebookPage page, NotebookSection? section, int level)
    {
        if (page is null || !page.IsValid)
            throw new ArgumentException("A valid notebook page is required.", nameof(page));
        if (!NotebookSectionExtract.BelongsTo(page, section))
            throw new ArgumentException("The selected heading section no longer matches the page.", nameof(section));
        if (level is < 1 or > 6)
            throw new ArgumentException("Choose a heading level from one through six.", nameof(level));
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
