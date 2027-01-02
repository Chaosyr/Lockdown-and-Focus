namespace Lockdown_and_Focus.Notebook;

/// <summary>One heading-delimited Markdown section with original line positions and exact source.</summary>
/// <param name="Heading">Visible heading text without leading or optional closing hash marks.</param>
/// <param name="Level">Heading level from one through six.</param>
/// <param name="StartLine">Zero-based inclusive first line index.</param>
/// <param name="EndLine">Zero-based exclusive line index; the section ends before the next same-or-higher heading.</param>
/// <param name="Markdown">Exact original source text covering the heading and all nested content.</param>
internal sealed record NotebookSection(string Heading, int Level, int StartLine, int EndLine, string Markdown)
{
    /// <summary>Readable picker label without changing the exact source.</summary>
    public string Label => $"{new string(' ', Math.Max(0, Level - 1) * 2)}{Heading} · lines {StartLine + 1}-{EndLine} · {Markdown.Length:N0} source characters";

    /// <summary>Checks structural validity without imposing an arbitrary document length ceiling.</summary>
    internal bool IsValid => Level is >= 1 and <= 6 && !string.IsNullOrWhiteSpace(Heading) &&
        StartLine >= 0 && EndLine > StartLine && !string.IsNullOrEmpty(Markdown);
}

/// <summary>Pure heading section extraction and non-destructive page creation for the notebook.</summary>
internal static class NotebookSectionExtract
{
    /// <summary>Extracts heading sections from a page while ignoring headings inside fenced code blocks.</summary>
    /// <param name="page">Page whose exact source is read without editing it.</param>
    /// <returns>Sections in source order, each preserving exact line endings and nested content.</returns>
    internal static NotebookSection[] Sections(NotebookPage page) => Sections(page?.Text);

    /// <summary>Extracts heading sections from Markdown source without normalizing any characters.</summary>
    /// <param name="source">Exact Markdown source.</param>
    /// <returns>Sections in source order; returns an empty array for null or heading-free source.</returns>
    internal static NotebookSection[] Sections(string? source)
    {
        if (string.IsNullOrEmpty(source))
            return Array.Empty<NotebookSection>();
        var lines = new List<(int Start, int End, string Content)>();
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
            lines.Add((start, position, source[start..contentEnd]));
        }
        var headings = new List<(int Index, int Level, string Heading)>();
        char fenceCharacter = '\0';
        int fenceLength = 0;
        for (int index = 0; index < lines.Count; index++)
        {
            string content = lines[index].Content;
            int indent = 0;
            while (indent < content.Length && indent < 4 && content[indent] == ' ')
                indent++;
            if (indent <= 3 && indent < content.Length && content[indent] is '`' or '~')
            {
                char marker = content[indent];
                int run = 0;
                while (indent + run < content.Length && content[indent + run] == marker)
                    run++;
                if (run >= 3)
                {
                    if (fenceCharacter == '\0')
                    {
                        fenceCharacter = marker;
                        fenceLength = run;
                        continue;
                    }
                    if (marker == fenceCharacter && run >= fenceLength && string.IsNullOrWhiteSpace(content[(indent + run)..]))
                    {
                        fenceCharacter = '\0';
                        fenceLength = 0;
                        continue;
                    }
                }
            }
            if (fenceCharacter != '\0' || indent > 3 || indent >= content.Length || content[indent] != '#')
                continue;
            int level = 0;
            while (indent + level < content.Length && content[indent + level] == '#')
                level++;
            if (level is < 1 or > 6)
                continue;
            int textStart = indent + level;
            if (textStart < content.Length && content[textStart] is not (' ' or '\t'))
                continue;
            string heading = content[textStart..].Trim();
            int trailing = heading.Length;
            while (trailing > 0 && heading[trailing - 1] == '#')
                trailing--;
            if (trailing == 0)
                continue;
            if (trailing < heading.Length && char.IsWhiteSpace(heading[trailing - 1]))
                heading = heading[..trailing].TrimEnd();
            if (heading.Length == 0)
                continue;
            headings.Add((index, level, heading));
        }
        var sections = new List<NotebookSection>(headings.Count);
        for (int index = 0; index < headings.Count; index++)
        {
            int endLine = lines.Count;
            for (int next = index + 1; next < headings.Count; next++)
            {
                if (headings[next].Level <= headings[index].Level)
                {
                    endLine = headings[next].Index;
                    break;
                }
            }
            int startCharacter = lines[headings[index].Index].Start;
            int endCharacter = endLine < lines.Count ? lines[endLine].Start : source.Length;
            sections.Add(new NotebookSection(headings[index].Heading, headings[index].Level,
                headings[index].Index, endLine, source[startCharacter..endCharacter]));
        }
        return sections.ToArray();
    }

    /// <summary>Checks that a section is still an exact heading section of the given page.</summary>
    /// <param name="source">Page that must still contain the exact section.</param>
    /// <param name="section">Section previously selected by the user.</param>
    /// <returns>True when heading, range, level and exact Markdown all still match.</returns>
    internal static bool BelongsTo(NotebookPage source, NotebookSection? section) =>
        source is { IsValid: true } && section is { IsValid: true } &&
        Sections(source.Text).Any(candidate => candidate.StartLine == section.StartLine &&
            candidate.EndLine == section.EndLine && candidate.Level == section.Level &&
            candidate.Heading == section.Heading && candidate.Markdown == section.Markdown);

    /// <summary>Creates a fresh independent page containing only the selected section's exact source.</summary>
    /// <param name="source">Current source page containing the section.</param>
    /// <param name="section">Exact heading section selected from that page.</param>
    /// <param name="title">Title chosen for the new page.</param>
    /// <param name="existing">Current task pages used to allocate a non-colliding identity.</param>
    /// <returns>A new notebook page; the source page and its revisions stay unchanged.</returns>
    internal static NotebookPage CreatePage(NotebookPage source, NotebookSection? section, string title, IReadOnlyList<NotebookPage>? existing)
    {
        if (source is null || !source.IsValid)
            throw new ArgumentException("A valid source notebook page is required.", nameof(source));
        if (!BelongsTo(source, section))
            throw new ArgumentException("The selected heading section no longer matches the source page.", nameof(section));
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("A title is required for the extracted page.", nameof(title));
        Guid id;
        do { id = Guid.NewGuid(); }
        while (id == Guid.Empty || source.Id == id || (existing is not null && existing.Any(page => page.Id == id)));
        return new NotebookPage(id, title.Trim(), section!.Markdown);
    }

    /// <summary>Returns the default title for a selected section without line breaks.</summary>
    /// <param name="section">Selected section, or null before a choice exists.</param>
    /// <returns>Visible heading text, or an empty string when no section is selected.</returns>
    internal static string DefaultTitle(NotebookSection? section) => section?.Heading.Trim() ?? "";

    /// <summary>Reports whether another page already uses a title ignoring surrounding whitespace and case.</summary>
    /// <param name="title">Candidate title.</param>
    /// <param name="existing">Current task pages to inspect.</param>
    /// <returns>True when a page already uses the same title; duplicates are allowed but warned about.</returns>
    internal static bool TitleExists(string title, IReadOnlyList<NotebookPage>? existing) =>
        existing is not null && existing.Any(page =>
            string.Equals((page.Title ?? "").Trim(), (title ?? "").Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Summarizes the section count and source size for the picker header.</summary>
    /// <param name="source">Exact Markdown source being inspected.</param>
    /// <param name="sections">Extracted heading sections.</param>
    /// <returns>Plain count summary; zero sections explains that a Markdown heading is required.</returns>
    internal static string Summary(string? source, IReadOnlyList<NotebookSection> sections)
    {
        if (sections.Count == 0)
            return "No Markdown headings found. Add a line such as '## Section' to the active page first.";
        long characters = sections.Sum(section => (long)section.Markdown.Length);
        return $"{sections.Count:N0} heading section(s) · {characters:N0} source character(s) · original page and revisions stay unchanged";
    }

    /// <summary>Describes the selected section for the preview header.</summary>
    /// <param name="section">Selected heading section, or null.</param>
    /// <returns>Plain section summary; a null section reports that a choice is required.</returns>
    internal static string SelectedLabel(NotebookSection? section) =>
        section is null
            ? "Select a heading section to preview its exact Markdown."
            : $"Level {section.Level} heading · lines {section.StartLine + 1}-{section.EndLine} · {section.Markdown.Length:N0} source characters";
}
