namespace Lockdown_and_Focus.Notebook;

/// <summary>Result of renaming one exact heading section of a notebook page.</summary>
/// <param name="Page">The page with only the selected heading line's visible text updated.</param>
/// <param name="Section">The exact heading section whose visible text changed.</param>
/// <param name="Heading">The new visible heading text.</param>
internal sealed record NotebookSectionRenameResult(NotebookPage Page, NotebookSection Section, string Heading);

/// <summary>Pure validation, updated text and summary for renaming one exact heading section on a notebook page.</summary>
internal static class NotebookSectionRename
{
    /// <summary>Renames the visible heading text of one exact heading section without changing its level or body.</summary>
    /// <param name="page">Current notebook page containing the selected heading section.</param>
    /// <param name="section">Exact heading section of the page whose visible heading text changes.</param>
    /// <param name="heading">New single-line visible heading text; surrounding whitespace is trimmed.</param>
    /// <returns>The updated page identity and title; the original page object stays unchanged.</returns>
    internal static NotebookSectionRenameResult Rename(NotebookPage page, NotebookSection? section, string? heading)
    {
        ValidatePageSection(page, section);
        string normalized = NormalizeHeading(heading);
        if (string.Equals(section!.Heading, normalized, StringComparison.Ordinal))
            throw new ArgumentException("The selected heading already uses that text. Enter a different heading.", nameof(heading));
        string text = ResultText(page, section, normalized);
        return new NotebookSectionRenameResult(page with { Text = text }, section, normalized);
    }

    /// <summary>Builds the exact page source after changing only the selected heading line's visible text.</summary>
    /// <param name="page">Current notebook page whose level markers, indentation, body and other characters stay unchanged.</param>
    /// <param name="section">Exact heading section of the page to update.</param>
    /// <param name="heading">New single-line visible heading text; surrounding whitespace is trimmed.</param>
    /// <returns>Page text with only the heading text changed, or the original text when the heading is unchanged.</returns>
    internal static string ResultText(NotebookPage page, NotebookSection? section, string? heading)
    {
        ValidatePageSection(page, section);
        string normalized = NormalizeHeading(heading);
        string text = page.Text ?? "";
        if (string.Equals(section!.Heading, normalized, StringComparison.Ordinal))
            return text;
        int lineStart = BoundaryOffset(text, section.StartLine);
        int lineEnd = lineStart;
        while (lineEnd < text.Length && text[lineEnd] is not ('\r' or '\n'))
            lineEnd++;
        string line = text[lineStart..lineEnd];
        int indent = 0;
        while (indent < line.Length && indent < 3 && line[indent] == ' ')
            indent++;
        int markerEnd = indent + section.Level;
        int contentStart = markerEnd;
        while (contentStart < line.Length && line[contentStart] is ' ' or '\t')
            contentStart++;
        int trimmedEnd = line.Length;
        while (trimmedEnd > contentStart && line[trimmedEnd - 1] is ' ' or '\t')
            trimmedEnd--;
        int closingStart = trimmedEnd;
        while (closingStart > contentStart && line[closingStart - 1] == '#')
            closingStart--;
        bool hasClosing = closingStart < trimmedEnd && closingStart > contentStart && char.IsWhiteSpace(line[closingStart - 1]);
        int visibleEnd = hasClosing ? closingStart : trimmedEnd;
        while (visibleEnd > contentStart && char.IsWhiteSpace(line[visibleEnd - 1]))
            visibleEnd--;
        string prefix = line[..contentStart];
        string suffix = line[visibleEnd..];
        string updated = text[..lineStart] + prefix + normalized + suffix + text[lineEnd..];
        NotebookSection? parsed = NotebookSectionExtract.Sections(updated)
            .FirstOrDefault(candidate => candidate.StartLine == section.StartLine);
        if (parsed is null || parsed.Level != section.Level || parsed.Heading != normalized)
            throw new ArgumentException("Enter visible heading text that stays on one line and does not end with closing hash marks.", nameof(heading));
        return updated;
    }

    /// <summary>Describes the expected page change for the rename preview and action label.</summary>
    /// <param name="page">Page being changed, or null before a choice exists.</param>
    /// <param name="section">Selected heading section, or null.</param>
    /// <param name="heading">New single-line visible heading text, or null.</param>
    /// <returns>Plain summary of the heading, old and new text, size change and preserved text.</returns>
    internal static string Summary(NotebookPage? page, NotebookSection? section, string? heading)
    {
        if (page is null || section is null)
            return "Select one heading section on the active page and enter new heading text.";
        NotebookSectionRenameResult result;
        try
        {
            result = Rename(page, section, heading);
        }
        catch (ArgumentException exception)
        {
            return exception.Message;
        }
        long before = (page.Text ?? "").Length;
        return $"Rename heading '{section.Heading}' to '{result.Heading}' on '{page.Title}' · " +
            $"{before:N0} → {result.Page.Text.Length:N0} source characters · level {section.Level}, indentation, closing hashes and other text preserved · one checkpoint revision";
    }

    private static void ValidatePageSection(NotebookPage page, NotebookSection? section)
    {
        if (page is null || !page.IsValid)
            throw new ArgumentException("A valid notebook page is required.", nameof(page));
        if (!NotebookSectionExtract.BelongsTo(page, section))
            throw new ArgumentException("The selected heading section no longer matches the page.", nameof(section));
    }

    private static string NormalizeHeading(string? heading)
    {
        if (heading is null)
            throw new ArgumentException("Enter visible heading text.", nameof(heading));
        if (heading.Contains('\r') || heading.Contains('\n'))
            throw new ArgumentException("Heading text must stay on one line.", nameof(heading));
        string normalized = heading.Trim();
        if (normalized.Length == 0)
            throw new ArgumentException("Enter visible heading text.", nameof(heading));
        return normalized;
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
