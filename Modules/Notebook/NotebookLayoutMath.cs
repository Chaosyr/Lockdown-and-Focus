using Lockdown_and_Focus.Markdown;

namespace Lockdown_and_Focus.Notebook;

/// <summary>Pure notebook layout and visual-line boundary calculations.</summary>
internal static class NotebookLayoutMath
{
    /// <summary>Converts a valid viewport offset to a bounded relative position.</summary>
    /// <param name="offset">Current viewport offset in device-independent pixels.</param>
    /// <param name="extent">Current maximum scroll offset in device-independent pixels.</param>
    /// <returns>Clamped fraction from zero to one; zero for unavailable or nonfinite geometry.</returns>
    internal static double ScrollFraction(double offset, double extent) =>
        double.IsFinite(offset) && double.IsFinite(extent) && extent > 0 ? Math.Clamp(offset / extent, 0, 1) : 0;

    /// <summary>Maps a relative viewport position into a new scrollable extent.</summary>
    /// <param name="fraction">Relative scroll position, clamped to zero through one.</param>
    /// <param name="extent">New maximum scroll offset in device-independent pixels.</param>
    /// <returns>Restored pixel offset, or zero for invalid geometry.</returns>
    internal static double ScrollOffset(double fraction, double extent) =>
        double.IsFinite(fraction) && double.IsFinite(extent) && extent > 0 ? Math.Clamp(fraction, 0, 1) * extent : 0;

    /// <summary>Preserves a visible caret; otherwise scrolls by only the distance required to reveal it.</summary>
    /// <param name="offset">Current scroll offset.</param>
    /// <param name="extent">Maximum legal scroll offset.</param>
    /// <param name="top">Caret or target top in viewport coordinates.</param>
    /// <param name="bottom">Caret or target bottom in viewport coordinates.</param>
    /// <param name="viewportTop">Visible viewport top in the same coordinate space.</param>
    /// <param name="viewportBottom">Visible viewport bottom in the same coordinate space.</param>
    /// <returns>Nearest bounded offset that reveals the target; invalid target geometry preserves the bounded current offset.</returns>
    internal static double RevealOffset(double offset, double extent, double top, double bottom, double viewportTop, double viewportBottom)
    {
        if (!double.IsFinite(offset) || !double.IsFinite(extent) || extent <= 0) return 0;
        if (!double.IsFinite(top) || !double.IsFinite(bottom) || !double.IsFinite(viewportTop) ||
            !double.IsFinite(viewportBottom) || viewportBottom <= viewportTop)
            return Math.Clamp(offset, 0, extent);
        double delta = top < viewportTop ? top - viewportTop : bottom > viewportBottom ? bottom - viewportBottom : 0;
        return Math.Clamp(offset + delta, 0, extent);
    }

    /// <summary>Checks that a nonempty correction lies wholly in one verified literal run.</summary>
    /// <param name="runStart">Verified literal run start in UTF-16 code units.</param>
    /// <param name="runLength">Verified literal run length.</param>
    /// <param name="start">Requested replacement start.</param>
    /// <param name="length">Requested nonzero replacement length.</param>
    /// <returns>True only when the entire replacement lies within the verified run without integer-overflow ambiguity.</returns>
    internal static bool ContainsLiteralRange(int runStart, int runLength, int start, int length) =>
        runStart >= 0 && runLength >= 0 && start >= runStart && length > 0 &&
        (long)start + length <= (long)runStart + runLength;

    /// <summary>Returns the document edge for a vertical move beyond its first or last visual line.</summary>
    /// <param name="line">Zero-based caret visual-line index, supplied by the editor.</param>
    /// <param name="lineCount">Number of visual lines in the current layout.</param>
    /// <param name="length">Exact source length in UTF-16 code units.</param>
    /// <param name="down">True for Down; false for Up.</param>
    /// <returns>The target caret offset, or null for ordinary vertical movement or unavailable layout.</returns>
    internal static int? VerticalBoundaryTarget(int line, int lineCount, int length, bool down)
    {
        if (lineCount <= 0 || line < 0 || line >= lineCount || length < 0)
            return null;
        if (down) return line == lineCount - 1 ? length : null;
        return line == 0 ? 0 : null;
    }

    /// <summary>Identifies a caret after exactly one space on an otherwise empty Markdown bullet line.</summary>
    /// <remarks>Includes a literal escaped marker and indentation; ordinary text, a bare marker and two spaces retain native caret rendering.</remarks>
    /// <param name="source">Unmodified Markdown editor text.</param>
    /// <param name="caret">Current UTF-16 caret offset.</param>
    /// <returns>True for an otherwise empty bullet line with exactly one trailing space, including escaped markers and indentation.</returns>
    internal static bool NeedsMarkerCaretCue(string source, int caret)
    {
        if (caret < 2 || caret > source.Length || source[caret - 1] != ' ' ||
            source[caret - 2] is not ('*' or '-' or '+') ||
            (caret < source.Length && source[caret] is not ('\r' or '\n')))
            return false;
        int first = caret - 2;
        if (first > 0 && source[first - 1] == '\\') first--;
        while (first > 0 && source[first - 1] is (' ' or '\t')) first--;
        return first == 0 || source[first - 1] is ('\r' or '\n');
    }

    /// <summary>Bounds the notebook to a readable minimum and a limited share of the workspace.</summary>
    /// <param name="available">Workspace width in device-independent pixels.</param>
    /// <returns>Minimum and maximum allowed sidebar widths.</returns>
    internal static (double Minimum, double Maximum) Bounds(double available)
    {
        double maximum = available > 0 && double.IsFinite(available) ? available * 0.52 : 520;
        return (Math.Min(220, maximum), maximum);
    }

    /// <summary>Clamps the requested sidebar width to the current workspace bounds.</summary>
    /// <param name="width">Requested notebook width in device-independent pixels.</param>
    /// <param name="available">Current available workspace width.</param>
    /// <returns>Width bounded by the current minimum and maximum.</returns>
    internal static double Clamp(double width, double available)
    {
        var bounds = Bounds(available);
        return Math.Clamp(width, bounds.Minimum, bounds.Maximum);
    }

    /// <summary>Computes an absolute drag target; moving the right-docked divider left widens the notebook.</summary>
    /// <param name="initialWidth">Sidebar width at drag start.</param>
    /// <param name="origin">Initial pointer coordinate in the stationary workspace.</param>
    /// <param name="current">Latest pointer coordinate in the same workspace.</param>
    /// <param name="available">Current workspace width.</param>
    /// <returns>Bounded requested sidebar width.</returns>
    internal static double DragWidth(double initialWidth, double origin, double current, double available) =>
        Clamp(initialWidth + origin - current, available);

    /// <summary>Computes a mirrored drag target for the selected sidebar dock.</summary>
    /// <param name="initialWidth">Notebook width at the start of dragging.</param>
    /// <param name="origin">Initial pointer coordinate in the stationary workspace.</param>
    /// <param name="current">Current pointer coordinate.</param>
    /// <param name="available">Current available workspace width.</param>
    /// <param name="dockLeft">Whether the notebook is docked on the left.</param>
    /// <returns>Bounded width with the drag direction mirrored for the selected dock.</returns>
    internal static double DragWidth(double initialWidth, double origin, double current, double available, bool dockLeft) =>
        DragWidth(initialWidth, dockLeft ? current : origin, dockLeft ? origin : current, available);
}

/// <summary>Visual category for one notebook minimap row.</summary>
internal enum NotebookMinimapLineKind
{
    Blank,
    Text,
    Heading,
    List,
    Quote,
    Code,
    Rule
}

/// <summary>Compact source summary for one minimap row without changing the document.</summary>
/// <param name="Line">Zero-based logical source line.</param>
/// <param name="Indent">Leading indentation in columns; tabs count as four columns.</param>
/// <param name="Length">Source length after trimming trailing whitespace.</param>
/// <param name="Kind">Presentation category derived from the Markdown source.</param>
/// <param name="HeadingLevel">Parsed heading level for heading rows, or zero.</param>
internal readonly record struct NotebookMinimapRow(int Line, int Indent, int Length, NotebookMinimapLineKind Kind, int HeadingLevel = 0);

/// <summary>Bounded viewport marker geometry in minimap device-independent pixels.</summary>
internal readonly record struct NotebookMinimapViewport(double Top, double Height);

/// <summary>Pure document minimap sampling, viewport mapping and keyboard navigation.</summary>
internal static class NotebookMinimap
{
    /// <summary>Builds up to the requested number of rows while retaining headings and readable gaps.</summary>
    /// <param name="source">Authoritative Markdown source.</param>
    /// <param name="maxRows">Maximum rows returned for very long documents.</param>
    /// <returns>Rows ordered by original line number; empty source returns no rows.</returns>
    internal static NotebookMinimapRow[] Rows(string source, int maxRows = 160)
    {
        source ??= "";
        if (source.Length == 0)
            return Array.Empty<NotebookMinimapRow>();
        string[] lines = SplitLines(source);
        var headings = NotebookMarkdownParser.Outline(source).GroupBy(item => item.Line).ToDictionary(group => group.Key, group => group.First().Level);
        var rows = new NotebookMinimapRow[lines.Length];
        char fence = '\0';
        int fenceLength = 0;
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            int indent = 0;
            foreach (char character in line)
            {
                if (character == ' ') indent++;
                else if (character == '\t') indent += 4;
                else break;
            }
            int length = line.TrimEnd().Length;
            if (headings.TryGetValue(index, out int level))
            {
                rows[index] = new NotebookMinimapRow(index, indent, length, NotebookMinimapLineKind.Heading, level);
                continue;
            }
            string trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                rows[index] = new NotebookMinimapRow(index, indent, 0, NotebookMinimapLineKind.Blank);
                continue;
            }
            bool code = fence != '\0';
            if (Fence(line, out char marker, out int markerLength))
            {
                code = true;
                if (fence == '\0')
                {
                    fence = marker;
                    fenceLength = markerLength;
                }
                else if (marker == fence && markerLength >= fenceLength)
                {
                    fence = '\0';
                    fenceLength = 0;
                }
            }
            NotebookMinimapLineKind kind = code ? NotebookMinimapLineKind.Code :
                IsRule(trimmed) ? NotebookMinimapLineKind.Rule :
                IsList(trimmed) ? NotebookMinimapLineKind.List :
                trimmed.StartsWith('>') ? NotebookMinimapLineKind.Quote : NotebookMinimapLineKind.Text;
            rows[index] = new NotebookMinimapRow(index, indent, length, kind);
        }
        int cap = Math.Max(1, maxRows);
        return rows.Length <= cap ? rows : Sample(rows, cap);
    }

    /// <summary>Counts logical source lines using CRLF, LF and lone CR boundaries.</summary>
    /// <param name="source">Authoritative Markdown source.</param>
    /// <returns>Logical line count; empty source returns zero.</returns>
    internal static int LineCount(string source) => string.IsNullOrEmpty(source) ? 0 : SplitLines(source).Length;

    /// <summary>Maps actual editor scroll geometry to a bounded viewport marker.</summary>
    /// <param name="offset">Current vertical scroll offset.</param>
    /// <param name="extent">Maximum vertical scroll offset.</param>
    /// <param name="viewportHeight">Visible editor height.</param>
    /// <param name="trackHeight">Available minimap height.</param>
    /// <returns>Top and height for the viewport marker.</returns>
    internal static NotebookMinimapViewport Viewport(double offset, double extent, double viewportHeight, double trackHeight)
    {
        if (!double.IsFinite(trackHeight) || trackHeight <= 0)
            return new NotebookMinimapViewport(0, 0);
        if (!double.IsFinite(viewportHeight) || viewportHeight <= 0)
            viewportHeight = 1;
        if (!double.IsFinite(extent) || extent <= 0)
            return new NotebookMinimapViewport(0, trackHeight);
        double visible = Math.Clamp(viewportHeight / (extent + viewportHeight), 0.05, 1);
        double height = Math.Clamp(visible * trackHeight, Math.Min(12, trackHeight), trackHeight);
        double position = Math.Clamp(double.IsFinite(offset) ? offset / extent : 0, 0, 1);
        return new NotebookMinimapViewport(position * Math.Max(0, trackHeight - height), height);
    }

    /// <summary>Maps a pointer position on the minimap to a bounded editor scroll offset.</summary>
    /// <param name="y">Pointer y coordinate inside the minimap track.</param>
    /// <param name="trackHeight">Available minimap height.</param>
    /// <param name="extent">Maximum editor scroll offset.</param>
    /// <param name="viewportHeight">Visible editor height.</param>
    /// <returns>Offset that centers the viewport on the chosen document fraction.</returns>
    internal static double OffsetForPosition(double y, double trackHeight, double extent, double viewportHeight)
    {
        if (!double.IsFinite(y) || !double.IsFinite(trackHeight) || trackHeight <= 0 ||
            !double.IsFinite(extent) || extent <= 0)
            return 0;
        double view = double.IsFinite(viewportHeight) && viewportHeight > 0 ? viewportHeight : 0;
        double fraction = Math.Clamp(y / trackHeight, 0, 1);
        return Math.Clamp(fraction * (extent + view) - view / 2, 0, extent);
    }

    /// <summary>Computes a bounded line or page step for keyboard minimap navigation.</summary>
    /// <param name="offset">Current vertical scroll offset.</param>
    /// <param name="extent">Maximum vertical scroll offset.</param>
    /// <param name="viewportHeight">Visible editor height.</param>
    /// <param name="direction">Negative for up/back, positive for down/forward.</param>
    /// <param name="page">Whether to move by a page instead of a short step.</param>
    /// <returns>Clamped destination offset.</returns>
    internal static double StepOffset(double offset, double extent, double viewportHeight, int direction, bool page)
    {
        if (!double.IsFinite(extent) || extent <= 0)
            return 0;
        double start = double.IsFinite(offset) ? Math.Clamp(offset, 0, extent) : 0;
        double view = double.IsFinite(viewportHeight) && viewportHeight > 0 ? viewportHeight : extent;
        double step = page ? Math.Max(24, view * 0.8) : Math.Max(24, view * 0.15);
        return Math.Clamp(start + step * Math.Sign(direction), 0, extent);
    }

    /// <summary>Maps a UTF-16 source offset to a zero-based logical line.</summary>
    /// <param name="source">Authoritative Markdown source.</param>
    /// <param name="offset">Character offset in the source; values outside the source are clamped.</param>
    /// <returns>Logical line number for the offset.</returns>
    internal static int LineForOffset(string source, int offset)
    {
        if (string.IsNullOrEmpty(source) || offset <= 0) return 0;
        int limit = Math.Min(offset, source.Length);
        int line = 0;
        for (int index = 0; index < limit; index++)
        {
            if (source[index] == '\r')
            {
                line++;
                if (index + 1 < source.Length && source[index + 1] == '\n')
                    index++;
            }
            else if (source[index] == '\n')
                line++;
        }
        return line;
    }

    /// <summary>Converts match offsets into distinct ordered logical line numbers.</summary>
    internal static int[] LineNumbersForOffsets(string source, IEnumerable<int> offsets)
    {
        var lines = new SortedSet<int>();
        if (string.IsNullOrEmpty(source) || offsets is null) return Array.Empty<int>();
        foreach (int offset in offsets)
            if (offset >= 0 && offset <= source.Length)
                lines.Add(LineForOffset(source, offset));
        return lines.ToArray();
    }

    /// <summary>Finds all case-insensitive literal notebook search hit lines.</summary>
    internal static int[] SearchLines(string source, string query) =>
        string.IsNullOrEmpty(source) || string.IsNullOrEmpty(query)
            ? Array.Empty<int>()
            : LineNumbersForOffsets(source, NotebookReplace.Matches(source, query, false, false));

    /// <summary>Finds logical lines for valid bookmarks on one page, skipping moved passages.</summary>
    internal static int[] BookmarkLines(string source, IEnumerable<NotebookBookmark> bookmarks, Guid pageId)
    {
        var lines = new SortedSet<int>();
        if (string.IsNullOrEmpty(source) || bookmarks is null) return Array.Empty<int>();
        foreach (NotebookBookmark bookmark in bookmarks)
        {
            if (!bookmark.IsValid || bookmark.PageId != pageId) continue;
            int offset = bookmark.Locate(source);
            if (offset >= 0) lines.Add(LineForOffset(source, offset));
        }
        return lines.ToArray();
    }

    /// <summary>Maps a logical line to the nearest displayed minimap row index.</summary>
    internal static int IndexForLine(NotebookMinimapRow[] rows, int line)
    {
        if (rows is null || rows.Length == 0) return -1;
        int best = 0;
        long bestDistance = long.MaxValue;
        for (int index = 0; index < rows.Length; index++)
        {
            long distance = Math.Abs((long)rows[index].Line - line);
            if (distance < bestDistance)
            {
                best = index;
                bestDistance = distance;
            }
        }
        return best;
    }

    /// <summary>Returns the next outline heading after the current line, wrapping to the first heading.</summary>
    internal static NotebookMarkdownParser.OutlineHeading? NextHeading(NotebookMarkdownParser.OutlineHeading[] headings, int currentLine)
    {
        if (headings is null || headings.Length == 0)
            return null;
        return headings.FirstOrDefault(heading => heading.Line > currentLine) ?? headings[0];
    }

    private static string[] SplitLines(string source)
    {
        var lines = new List<string>();
        int start = 0;
        for (int index = 0; index < source.Length; index++)
        {
            if (source[index] is not ('\r' or '\n'))
                continue;
            lines.Add(source[start..index]);
            if (source[index] == '\r' && index + 1 < source.Length && source[index + 1] == '\n')
                index++;
            start = index + 1;
        }
        lines.Add(source[start..]);
        return lines.ToArray();
    }

    private static bool Fence(string line, out char marker, out int length)
    {
        marker = '\0';
        length = 0;
        string trimmed = line.TrimStart(' ');
        if (line.Length - trimmed.Length > 3 || trimmed.Length < 3 || trimmed[0] is not ('`' or '~'))
            return false;
        marker = trimmed[0];
        while (length < trimmed.Length && trimmed[length] == marker)
            length++;
        return length >= 3 && trimmed[length..].All(char.IsWhiteSpace);
    }

    private static bool IsRule(string trimmed) => trimmed.Length >= 3 && trimmed[0] is '-' or '*' or '_' &&
        trimmed.Count(character => character is not (' ' or '\t')) >= 3 &&
        trimmed.All(character => character == trimmed[0] || character is ' ' or '\t');

    private static bool IsList(string trimmed)
    {
        if (trimmed.Length >= 2 && trimmed[0] is '-' or '*' or '+' && char.IsWhiteSpace(trimmed[1]))
            return true;
        int digits = 0;
        while (digits < trimmed.Length && char.IsDigit(trimmed[digits]))
            digits++;
        return digits > 0 && digits + 1 < trimmed.Length && trimmed[digits] is '.' or ')' && char.IsWhiteSpace(trimmed[digits + 1]);
    }

    private static NotebookMinimapRow[] Sample(NotebookMinimapRow[] rows, int maxRows)
    {
        var headingLines = rows.Where(row => row.Kind == NotebookMinimapLineKind.Heading).Select(row => row.Line).ToArray();
        var selected = new SortedSet<int>();
        if (headingLines.Length <= maxRows)
        {
            foreach (int line in headingLines)
                selected.Add(line);
            int slots = maxRows - selected.Count;
            var candidates = rows.Where(row => row.Kind != NotebookMinimapLineKind.Heading).Select(row => row.Line).ToArray();
            int take = Math.Min(slots, candidates.Length);
            for (int index = 0; index < take; index++)
            {
                int position = take == 1 ? 0 : (int)Math.Round(index * (candidates.Length - 1) / (double)(take - 1));
                selected.Add(candidates[position]);
            }
        }
        else
        {
            for (int index = 0; index < maxRows; index++)
            {
                int position = maxRows == 1 ? headingLines.Length / 2 :
                    (int)Math.Round(index * (headingLines.Length - 1) / (double)(maxRows - 1));
                selected.Add(headingLines[position]);
            }
        }
        return selected.Select(line => rows[line]).ToArray();
    }
}
