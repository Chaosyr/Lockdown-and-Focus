using Lockdown_and_Focus.Markdown;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Markdig.Extensions.Footnotes;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Md = Markdig.Syntax;
using Mt = Markdig.Extensions.Tables;

namespace Lockdown_and_Focus.Notebook;

/// <summary>Parsed structural element types used by the document structure inspector and folding view.</summary>
internal enum NotebookStructureKind
{
    Heading,
    List,
    Table,
    Footnote,
    FencedBlock
}

/// <summary>One parser-derived element with an exact source span and optional nested children.</summary>
/// <param name="Kind">Structural element type.</param>
/// <param name="Label">Readable label with original one-based line range.</param>
/// <param name="Start">UTF-16 start offset at the first source line.</param>
/// <param name="Length">Exact UTF-16 length including original line endings.</param>
/// <param name="StartLine">Zero-based first source line.</param>
/// <param name="EndLine">Zero-based last source line.</param>
/// <param name="Level">Heading level, or zero for other elements.</param>
/// <param name="Depth">Nesting depth for lists and headings.</param>
/// <param name="Key">Stable snapshot key derived from the parser span.</param>
/// <param name="Children">Nested parser-derived children.</param>
internal sealed record NotebookStructureNode(
    NotebookStructureKind Kind,
    string Label,
    int Start,
    int Length,
    int StartLine,
    int EndLine,
    int Level,
    int Depth,
    string Key,
    NotebookStructureNode[] Children);

/// <summary>Read-only parser-derived structure tree; inspection never rewrites the source.</summary>
internal static class NotebookStructure
{
    /// <summary>Parses the original source without expanding Discord quotes so spans match the editor.</summary>
    /// <param name="source">Exact stored Markdown source.</param>
    /// <returns>Top-level heading and block nodes with exact source spans.</returns>
    internal static NotebookStructureNode[] Parse(string source)
    {
        var roots = new List<Builder>();
        var headings = new Stack<(int Level, Builder Node)>();
        var document = NotebookMarkdownParser.ParseExact(source).Document;
        AddBlocks(source, document, roots, headings, headingsAllowed: true, depth: 0);
        return roots.Select(node => node.Build()).ToArray();
    }

    /// <summary>Flattens a parsed tree in source order for locating and counting structure elements.</summary>
    /// <param name="roots">Trees returned by <see cref="Parse"/>.</param>
    /// <returns>Every node in source order.</returns>
    internal static NotebookStructureNode[] Flatten(IEnumerable<NotebookStructureNode> roots)
    {
        var result = new List<NotebookStructureNode>();
        void Visit(NotebookStructureNode node)
        {
            result.Add(node);
            foreach (var child in node.Children) Visit(child);
        }
        foreach (var root in roots) Visit(root);
        return result.ToArray();
    }

    /// <summary>Creates a folding region for heading bodies and fenced code blocks.</summary>
    /// <param name="Key">Snapshot key used to remember a fold for the current page.</param>
    /// <param name="Kind">Heading section or fenced block.</param>
    /// <param name="Label">Readable summary label for the hidden placeholder.</param>
    /// <param name="Start">UTF-16 start of hidden source.</param>
    /// <param name="Length">UTF-16 length of hidden source.</param>
    /// <param name="HiddenLines">Number of source lines hidden when folded.</param>
    internal sealed record FoldRegion(string Key, NotebookStructureKind Kind, string Label, int Start, int Length, int HiddenLines);

    /// <summary>Lists presentation-only foldable regions derived from the current parser structure.</summary>
    /// <param name="source">Exact stored Markdown source.</param>
    /// <returns>Foldable regions ordered by source position.</returns>
    internal static FoldRegion[] FoldRegions(string source)
    {
        var nodes = Flatten(Parse(source));
        var headings = nodes.Where(node => node.Kind == NotebookStructureKind.Heading).ToArray();
        var regions = new List<FoldRegion>();
        foreach (var heading in headings)
        {
            var next = headings.FirstOrDefault(node => node.Start > heading.Start && node.Level <= heading.Level);
            int bodyStart = heading.Start + heading.Length;
            int bodyEnd = next is null ? source.Length : next.Start;
            if (bodyEnd <= bodyStart) continue;
            int hiddenLines = CountLines(source, bodyStart, bodyEnd - bodyStart);
            string label = "H" + heading.Level + " " + HeadingLabel(heading.Label);
            regions.Add(new FoldRegion("heading:" + heading.Start + ":" + (bodyEnd - bodyStart), NotebookStructureKind.Heading,
                label, bodyStart, bodyEnd - bodyStart, hiddenLines));
        }
        foreach (var node in nodes.Where(node => node.Kind == NotebookStructureKind.FencedBlock))
        {
            int lines = CountLines(source, node.Start, node.Length);
            regions.Add(new FoldRegion("fence:" + node.Start + ":" + node.Length, NotebookStructureKind.FencedBlock,
                StripLineRange(node.Label), node.Start, node.Length, lines));
        }
        return regions.OrderBy(region => region.Start).ToArray();
    }

    /// <summary>Builds the fold preview text while revealing any folded region that contains a search match.</summary>
    /// <param name="source">Exact stored Markdown source.</param>
    /// <param name="foldedKeys">Fold keys remembered for the active page.</param>
    /// <param name="search">Current literal notebook search query, or empty.</param>
    /// <returns>Presentation text with placeholder lines and hidden-line counts.</returns>
    internal static string FoldPreview(string source, IEnumerable<string> foldedKeys, string search)
    {
        var regions = FoldRegions(source);
        var folded = new HashSet<string>(foldedKeys ?? Array.Empty<string>(), StringComparer.Ordinal);
        var builder = new StringBuilder();
        int cursor = 0;
        string newline = source.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        foreach (var region in regions)
        {
            if (!folded.Contains(region.Key) || region.Start < cursor || region.Start + region.Length > source.Length)
                continue;
            string hidden = source.Substring(region.Start, region.Length);
            if (!string.IsNullOrEmpty(search) && hidden.Contains(search, StringComparison.OrdinalIgnoreCase))
                continue;
            builder.Append(source, cursor, region.Start - cursor);
            builder.Append("▸ ").Append(region.Label).Append(" · ")
                .Append(region.HiddenLines.ToString("N0", CultureInfo.InvariantCulture)).Append(" lines hidden").Append(newline);
            cursor = region.Start + region.Length;
        }
        builder.Append(source, cursor, source.Length - cursor);
        return builder.ToString();
    }

    /// <summary>Finds the fold region associated with a structure node.</summary>
    /// <param name="source">Exact stored Markdown source.</param>
    /// <param name="node">Selected parser-derived node.</param>
    /// <returns>Matching fold region, or null for a non-foldable element.</returns>
    internal static FoldRegion? RegionFor(string source, NotebookStructureNode node)
    {
        if (node.Kind is not (NotebookStructureKind.Heading or NotebookStructureKind.FencedBlock))
            return null;
        return FoldRegions(source).FirstOrDefault(region =>
            node.Kind == NotebookStructureKind.Heading
                ? region.Kind == NotebookStructureKind.Heading && region.Start == node.Start + node.Length
                : region.Kind == NotebookStructureKind.FencedBlock && region.Start == node.Start);
    }

    /// <summary>Locates a structural node in the current source snapshot, declining stale trees.</summary>
    /// <param name="source">Current exact source.</param>
    /// <param name="snapshot">Source captured when the tree was built.</param>
    /// <param name="node">Selected node.</param>
    /// <param name="start">Resolved start offset in the current source.</param>
    /// <param name="length">Resolved span length in the current source.</param>
    /// <returns>True when the snapshot is current and the span is valid.</returns>
    internal static bool TryLocate(string source, string snapshot, NotebookStructureNode node, out int start, out int length)
    {
        start = 0;
        length = 0;
        if (!string.Equals(source, snapshot, StringComparison.Ordinal) || node.Start < 0 || node.Length < 0 ||
            node.Start + node.Length > source.Length)
            return false;
        start = node.Start;
        length = node.Length;
        return true;
    }

    /// <summary>Counts logical source lines in an exact substring.</summary>
    /// <param name="source">Exact source text.</param>
    /// <param name="start">Substring start.</param>
    /// <param name="length">Substring length.</param>
    /// <returns>Number of lines touched by the substring.</returns>
    internal static int CountLines(string source, int start, int length)
    {
        if (length <= 0) return 0;
        int end = Math.Min(source.Length, start + length), count = 1;
        for (int index = start; index < end; index++)
        {
            if (source[index] == '\r')
            {
                count++;
                if (index + 1 < end && source[index + 1] == '\n') index++;
            }
            else if (source[index] == '\n') count++;
        }
        // A trailing terminator ends the last covered line, not another hidden row.
        return end > start && (source[end - 1] is '\r' or '\n') ? count - 1 : count;
    }

    /// <summary>Returns the zero-based logical line containing a valid source offset.</summary>
    /// <param name="source">Exact source text.</param>
    /// <param name="offset">UTF-16 source offset.</param>
    /// <returns>Zero-based logical line index.</returns>
    internal static int LineAt(string source, int offset) => LineAtCore(source, offset);

    /// <summary>Removes the trailing line-range suffix from a structure label.</summary>
    private static string StripLineRange(string label)
    {
        int separator = label.LastIndexOf(" · line", StringComparison.Ordinal);
        return separator < 0 ? label : label[..separator];
    }

    /// <summary>Removes a heading line-range prefix for a compact fold placeholder.</summary>
    private static string HeadingLabel(string label)
    {
        int separator = label.LastIndexOf(" · line", StringComparison.Ordinal);
        string value = separator < 0 ? label : label[..separator];
        int prefix = value.IndexOf("  ", StringComparison.Ordinal);
        return prefix <= 0 ? value : value[(prefix + 2)..];
    }

    /// <summary>Adds parser blocks recursively without inventing nodes or spans.</summary>
    private static void AddBlocks(string source, ContainerBlock container, List<Builder> roots,
        Stack<(int Level, Builder Node)> headings, bool headingsAllowed, int depth)
    {
        foreach (Md.Block block in container)
        {
            switch (block)
            {
                case HeadingBlock heading when headingsAllowed:
                    var headingNode = Create(source, block, NotebookStructureKind.Heading,
                        "H" + heading.Level + "  " + NotebookMarkdownParser.HeadingLabel(heading, source), heading.Level, depth);
                    while (headings.Count > 0 && headings.Peek().Level >= heading.Level)
                        headings.Pop();
                    (headings.Count > 0 ? headings.Peek().Node.Children : roots).Add(headingNode);
                    headings.Push((heading.Level, headingNode));
                    break;
                case Mt.Table table:
                    int columns = table.ColumnDefinitions.Count;
                    int rows = table.OfType<TableRow>().Count();
                    AddLeaf(source, block, NotebookStructureKind.Table,
                        $"Table · {columns} column(s) · {rows} row(s)", 0, depth + 1, roots, headings);
                    break;
                case Md.ListBlock list:
                    int items = list.OfType<ListItemBlock>().Count();
                    var listNode = Create(source, block, NotebookStructureKind.List,
                        (list.IsOrdered ? "Ordered list" : "Bullet list") + $" · {items} item(s)", 0, depth + 1);
                    (headings.Count > 0 ? headings.Peek().Node.Children : roots).Add(listNode);
                    foreach (var child in list.OfType<ListItemBlock>())
                        foreach (var nested in child.OfType<ListBlock>())
                            AddNestedList(source, nested, listNode.Children, depth + 2);
                    break;
                case Md.FencedCodeBlock fence:
                    string info = string.IsNullOrWhiteSpace(fence.Info) ? "plain" : fence.Info.Trim();
                    AddLeaf(source, block, NotebookStructureKind.FencedBlock, "Fenced code · " + info, 0, depth + 1, roots, headings);
                    break;
                case Footnote note:
                    AddLeaf(source, block, NotebookStructureKind.Footnote, "Footnote " + note.Order.ToString(CultureInfo.InvariantCulture),
                        0, depth + 1, roots, headings);
                    break;
                case LinkReferenceDefinition:
                    break;
                case ContainerBlock nestedContainer:
                    AddBlocks(source, nestedContainer, roots, headings, headingsAllowed: false, depth + 1);
                    break;
            }
        }
    }

    /// <summary>Adds a nested list as a tree child while retaining its parser span.</summary>
    private static void AddNestedList(string source, ListBlock list, List<Builder> children, int depth)
    {
        int items = list.OfType<ListItemBlock>().Count();
        var node = Create(source, list, NotebookStructureKind.List,
            (list.IsOrdered ? "Ordered list" : "Bullet list") + $" · {items} item(s)", 0, depth);
        children.Add(node);
        foreach (var child in list.OfType<ListItemBlock>())
            foreach (var nested in child.OfType<ListBlock>())
                AddNestedList(source, nested, node.Children, depth + 1);
    }

    /// <summary>Adds a non-heading leaf node beneath the active heading or at the root.</summary>
    private static void AddLeaf(string source, Md.Block block, NotebookStructureKind kind, string text, int level, int depth,
        List<Builder> roots, Stack<(int Level, Builder Node)> headings)
    {
        var node = Create(source, block, kind, text, level, depth);
        (headings.Count > 0 ? headings.Peek().Node.Children : roots).Add(node);
    }

    /// <summary>Creates a node builder from exact Markdown parser block bounds expanded to complete source lines.</summary>
    private static Builder Create(string source, Md.Block block, NotebookStructureKind kind, string label, int level, int depth)
    {
        int rawStart = Math.Clamp(block.Span.Start, 0, source.Length);
        int rawEnd = Math.Clamp(block.Span.End, rawStart, Math.Max(0, source.Length - 1));
        int start = LineStart(source, rawStart);
        int end = LineEnd(source, rawEnd + 1);
        if (end < start) end = start;
        int startLine = LineAt(source, start);
        int endLine = end > start ? LineAt(source, Math.Max(start, end - 1)) : startLine;
        string key = kind + ":" + start + ":" + (end - start);
        string range = startLine == endLine ? "line " + (startLine + 1).ToString(CultureInfo.InvariantCulture)
            : "lines " + (startLine + 1).ToString(CultureInfo.InvariantCulture) + "–" + (endLine + 1).ToString(CultureInfo.InvariantCulture);
        return new Builder(kind, label + " · " + range, start, end - start, startLine, endLine, level, depth, key);
    }

    /// <summary>Finds the start offset of the line containing an offset.</summary>
    private static int LineStart(string source, int offset)
    {
        while (offset > 0 && source[offset - 1] is not ('\r' or '\n')) offset--;
        return offset;
    }

    /// <summary>Advances to the first offset after the current line and its line ending.</summary>
    private static int LineEnd(string source, int offset)
    {
        while (offset < source.Length && source[offset] is not ('\r' or '\n')) offset++;
        if (offset < source.Length && source[offset] == '\r') offset++;
        if (offset < source.Length && source[offset] == '\n') offset++;
        return offset;
    }

    /// <summary>Returns the zero-based logical line containing an offset.</summary>
    private static int LineAtCore(string source, int offset)
    {
        int line = 0;
        for (int index = 0; index < Math.Min(offset, source.Length); index++)
        {
            if (source[index] == '\r')
            {
                line++;
                if (index + 1 < offset && source[index + 1] == '\n') index++;
            }
            else if (source[index] == '\n') line++;
        }
        return line;
    }

    /// <summary>Mutable builder converted to an immutable node after parsing.</summary>
    private sealed class Builder
    {
        internal Builder(NotebookStructureKind kind, string label, int start, int length, int startLine, int endLine,
            int level, int depth, string key)
        {
            Kind = kind; Label = label; Start = start; Length = length; StartLine = startLine;
            EndLine = endLine; Level = level; Depth = depth; Key = key;
        }

        internal NotebookStructureKind Kind { get; }
        internal string Label { get; }
        internal int Start { get; }
        internal int Length { get; }
        internal int StartLine { get; }
        internal int EndLine { get; }
        internal int Level { get; }
        internal int Depth { get; }
        internal string Key { get; }
        internal List<Builder> Children { get; } = new();

        internal NotebookStructureNode Build() => new(Kind, Label, Start, Length, StartLine, EndLine, Level, Depth, Key,
            Children.Select(child => child.Build()).ToArray());
    }
}

/// <summary>One heading section derived from the actual Markdown parser and original source offsets.</summary>
/// <param name="Index">Position in the current heading list.</param>
/// <param name="Level">Heading level from one through six.</param>
/// <param name="Text">Readable heading text.</param>
/// <param name="Key">Stable snapshot key using original line, level and text.</param>
/// <param name="Start">UTF-16 section start at the heading line.</param>
/// <param name="End">UTF-16 exclusive section end before the next equal-or-higher heading.</param>
/// <param name="StartLine">Zero-based heading line.</param>
/// <param name="EndLine">Zero-based last section line.</param>
internal sealed record NotebookOutlineSection(int Index, int Level, string Text, string Key, int Start, int End, int StartLine, int EndLine)
{
    /// <summary>Readable outline row with indentation and original one-based line range.</summary>
    public string Label => new string(' ', Math.Max(0, Level - 1) * 2) + "H" + Level + "  " + Text +
        "  ·  " + (StartLine == EndLine ? "line " + (StartLine + 1).ToString(CultureInfo.InvariantCulture)
            : "lines " + (StartLine + 1).ToString(CultureInfo.InvariantCulture) + "–" + (EndLine + 1).ToString(CultureInfo.InvariantCulture));
}

/// <summary>A link inside a moved section or an internal anchor that targets a moved heading.</summary>
/// <param name="Label">Original Markdown link label text.</param>
/// <param name="Target">Original link destination.</param>
/// <param name="Line">One-based source line.</param>
/// <param name="Reason">Why the link is affected by the planned move.</param>
internal sealed record NotebookAffectedLink(string Label, string Target, int Line, string Reason)
{
    /// <summary>Readable line used in previews and accessible status text.</summary>
    public string Display => "Line " + Line.ToString(CultureInfo.InvariantCulture) + " · [" + Label + "](" + Target + ") · " + Reason;
}

/// <summary>Result of planning or applying one complete heading-section move.</summary>
/// <param name="Success">True when a complete unambiguous swap was planned.</param>
/// <param name="Message">Readable outcome or decline reason.</param>
/// <param name="Updated">Resulting Markdown when successful; otherwise empty.</param>
/// <param name="Section">Selected heading section.</param>
/// <param name="Other">Adjacent sibling section swapped with it.</param>
/// <param name="Links">Links inside moved sections and anchors targeting moved headings.</param>
/// <param name="MovedStart">Text offset of the moved section in the resulting Markdown.</param>
/// <param name="MovedLength">Exact moved section length in the resulting Markdown.</param>
/// <param name="Direction">Either Up or Down.</param>
internal sealed record NotebookOutlineMoveResult(bool Success, string Message, string Updated, NotebookOutlineSection? Section,
    NotebookOutlineSection? Other, NotebookAffectedLink[] Links, int MovedStart, int MovedLength, string Direction);

/// <summary>Plans exact heading-section swaps without applying or rewriting source on its own.</summary>
internal static class NotebookOutlineMove
{
    private static readonly Regex InlineLink = new(@"(?<!!)\[([^\]\r\n]+)\]\(([^)\r\n]+)\)", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Lists heading sections from the current immutable source snapshot.</summary>
    /// <param name="source">Exact stored Markdown source.</param>
    /// <returns>Heading sections in source order.</returns>
    internal static NotebookOutlineSection[] Sections(string source)
    {
        var headings = NotebookMarkdownParser.Outline(source);
        var result = new List<NotebookOutlineSection>();
        for (int index = 0; index < headings.Length; index++)
        {
            var heading = headings[index];
            int start = NotebookMarkdownParser.OutlineLineOffset(source, heading.Line);
            int end = source.Length;
            for (int next = index + 1; next < headings.Length; next++)
            {
                if (headings[next].Level > heading.Level) continue;
                end = NotebookMarkdownParser.OutlineLineOffset(source, headings[next].Line);
                break;
            }
            if (end < start) end = start;
            int endLine = end > start ? NotebookStructure.LineAt(source, end - 1) : heading.Line;
            result.Add(new NotebookOutlineSection(index, heading.Level, heading.Text,
                heading.Line + ":" + heading.Level + ":" + heading.Text, start, end, heading.Line, Math.Max(heading.Line, endLine)));
        }
        return result.ToArray();
    }

    /// <summary>Plans a sibling-heading swap and reports affected links before any edit.</summary>
    /// <param name="source">Exact source snapshot captured when the dialog opened.</param>
    /// <param name="key">Stable key of the selected heading section.</param>
    /// <param name="direction">Up or Down.</param>
    /// <returns>Plan with preview source and links, or a decline reason.</returns>
    internal static NotebookOutlineMoveResult Plan(string source, string key, string direction)
    {
        bool down = string.Equals(direction, "Down", StringComparison.OrdinalIgnoreCase);
        bool up = string.Equals(direction, "Up", StringComparison.OrdinalIgnoreCase);
        if (!down && !up)
            return Fail("Choose Up or Down for the section move.");
        var sections = Sections(source);
        var section = sections.FirstOrDefault(item => item.Key == key);
        if (section is null || section.Start < 0 || section.End > source.Length || section.End <= section.Start ||
            NotebookMarkdownParser.OutlineLineOffset(source, section.StartLine) != section.Start)
            return Fail("Heading structure changed or is ambiguous. Reopen the outline editor.");
        NotebookOutlineSection adjacent;
        if (up)
        {
            var previous = sections.Take(section.Index).Where(item => item.Level <= section.Level).LastOrDefault();
            if (previous is null || previous.Level != section.Level || previous.End != section.Start)
                return Fail("No preceding sibling heading at the same level. Moving would change nesting or structure is ambiguous.");
            adjacent = previous;
            string prefix = source[..previous.Start];
            string before = source[previous.Start..section.Start];
            string moved = source[section.Start..section.End];
            string suffix = source[section.End..];
            string updated = prefix + moved + before + suffix;
            var links = AffectedLinks(source, new[] { (previous.Start, previous.End), (section.Start, section.End) },
                new[] { section, previous });
            return Success(updated, "Moved " + section.Label + " above " + adjacent.Label + ".", section, adjacent, links,
                previous.Start, moved.Length, "Up");
        }
        else
        {
            var next = sections.FirstOrDefault(item => item.Start >= section.End);
            if (next is null || next.Level != section.Level || next.Start != section.End)
                return Fail("No following sibling heading at the same level. Moving would change nesting or structure is ambiguous.");
            adjacent = next;
            string prefix = source[..section.Start];
            string moved = source[section.Start..next.Start];
            string other = source[next.Start..next.End];
            string suffix = source[next.End..];
            string updated = prefix + other + moved + suffix;
            var links = AffectedLinks(source, new[] { (section.Start, section.End), (next.Start, next.End) },
                new[] { section, next });
            return Success(updated, "Moved " + section.Label + " below " + adjacent.Label + ".", section, adjacent, links,
                section.Start + other.Length, moved.Length, "Down");
        }
    }

    /// <summary>Collects links inside moved spans and anchor links that target moved headings.</summary>
    /// <param name="source">Original exact source.</param>
    /// <param name="moved">Original moved spans as start/end pairs.</param>
    /// <param name="headings">Heading sections that change position.</param>
    /// <returns>Source-ordered affected links.</returns>
    internal static NotebookAffectedLink[] AffectedLinks(string source, IEnumerable<(int Start, int End)> moved,
        IEnumerable<NotebookOutlineSection> headings)
    {
        var ranges = moved.ToArray();
        var slugs = new HashSet<string>(headings.Select(item => Slug(item.Text)).Where(value => value.Length > 0), StringComparer.OrdinalIgnoreCase);
        var links = new List<NotebookAffectedLink>();
        foreach (Match match in InlineLink.Matches(source))
        {
            string label = match.Groups[1].Value, target = match.Groups[2].Value.Trim();
            int line = LineNumber(source, match.Index);
            string? reason = null;
            foreach (var range in ranges)
                if (match.Index >= range.Start && match.Index < range.End) { reason = "inside moved section"; break; }
            if (reason is null)
            {
                int hash = target.IndexOf('#');
                if (hash >= 0 && hash + 1 < target.Length && slugs.Contains(Slug(target[(hash + 1)..])))
                    reason = "heading anchor target moved";
            }
            if (reason is not null)
                links.Add(new NotebookAffectedLink(label, target, line, reason));
        }
        return links.DistinctBy(link => (link.Line, link.Label, link.Target)).ToArray();
    }

    /// <summary>Normalizes heading text into a conservative GitHub-style anchor slug.</summary>
    /// <param name="text">Readable heading text or anchor fragment.</param>
    /// <returns>Lowercase slug without punctuation.</returns>
    internal static string Slug(string text)
    {
        var builder = new StringBuilder();
        bool separator = false;
        foreach (char value in text.Trim())
        {
            if (char.IsLetterOrDigit(value))
            {
                if (separator && builder.Length > 0) builder.Append('-');
                builder.Append(char.ToLowerInvariant(value));
                separator = false;
            }
            else if (value is ' ' or '-' or '_')
                separator = true;
        }
        return builder.ToString();
    }

    /// <summary>Builds a successful move result after validating exact source slices.</summary>
    private static NotebookOutlineMoveResult Success(string updated, string message, NotebookOutlineSection section,
        NotebookOutlineSection other, NotebookAffectedLink[] links, int movedStart, int movedLength, string direction)
    {
        if (updated.Length == 0 || movedStart < 0 || movedStart > updated.Length || movedLength < 0 || movedStart + movedLength > updated.Length)
            return Fail("The planned source span is invalid; the move was declined.");
        return new NotebookOutlineMoveResult(true,
            message + (links.Length == 0 ? " No affected links." : " " + links.Length.ToString(CultureInfo.InvariantCulture) + " affected link(s)."),
            updated, section, other, links, movedStart, movedLength, direction);
    }

    /// <summary>Builds a declined move result with no preview or edit.</summary>
    private static NotebookOutlineMoveResult Fail(string message) =>
        new(false, message, "", null, null, Array.Empty<NotebookAffectedLink>(), 0, 0, "");

    /// <summary>Returns one-based line number for an exact source offset.</summary>
    private static int LineNumber(string source, int offset)
    {
        int line = 1;
        for (int index = 0; index < Math.Min(offset, source.Length); index++)
        {
            if (source[index] == '\r')
            {
                line++;
                if (index + 1 < offset && source[index + 1] == '\n') index++;
            }
            else if (source[index] == '\n') line++;
        }
        return line;
    }
}
