using Markdig;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Extensions.Tables;
using Markdig.Parsers.Inlines;
using Markdig.Syntax;

namespace Lockdown_and_Focus.Markdown;

/// <summary>Parses the notebook's combined GitHub and Discord Markdown dialect.</summary>
/// <remarks>Parsing does not execute HTML or load external resources; the stored source remains authoritative.</remarks>
internal static class NotebookMarkdownParser
{
    /// <summary>Reusable pipeline for CommonMark, GFM and Discord spoilers.</summary>
    private static readonly MarkdownPipeline Pipeline = CreatePipeline();

    /// <summary>Configures the supported Markdown extensions without enabling HTML.</summary>
    private static MarkdownPipeline CreatePipeline()
    {
        var builder = new MarkdownPipelineBuilder()
            .UsePreciseSourceLocation()
            .UsePipeTables(new PipeTableOptions { UseGfmRules = true })
            .UseTaskLists()
            .UseEmphasisExtras(EmphasisExtraOptions.Strikethrough)
            .UseAutoLinks()
            .UseAlertBlocks()
            .UseFootnotes()
            .UseEmojiAndSmiley(enableSmileys: false)
            .DisableHtml();
        if (builder.InlineParsers.FindExact<EmphasisInlineParser>() is { } emphasis)
            emphasis.EmphasisDescriptors.Add(new EmphasisDescriptor('|', 2, 2, true));
        return builder.Build();
    }

    /// <summary>Parses source and retains the presentation text for literal fallbacks.</summary>
    /// <param name="source">Original editable Markdown.</param>
    /// <returns>Parsed document and presentation-only source.</returns>
    internal static (MarkdownDocument Document, string Source) Parse(string source)
    {
        string presentation = ExpandDiscordQuote(source);
        return (Markdig.Markdown.Parse(presentation, Pipeline), presentation);
    }

    /// <summary>Parses original source without presentation expansion so structural spans match the editor exactly.</summary>
    /// <param name="source">Original editable Markdown.</param>
    /// <returns>Parsed document and unchanged original source.</returns>
    internal static (MarkdownDocument Document, string Source) ParseExact(string source) =>
        (Markdig.Markdown.Parse(source, Pipeline), source);

    /// <summary>Expands top-level Discord persistent quotes outside fenced code.</summary>
    /// <param name="source">Original editable Markdown.</param>
    /// <returns>Presentation-only quote representation.</returns>
    internal static string ExpandDiscordQuote(string source)
    {
        string[] lines = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        char fence = '\0';
        int fenceLength = 0;
        bool quote = false;
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            if (quote)
            {
                lines[index] = "> " + line;
                continue;
            }
            string trimmed = line.TrimStart(' ');
            if (line.Length - trimmed.Length > 3 || trimmed.Length == 0)
                continue;
            char first = trimmed[0];
            if (first == '\x60' || first == '~')
            {
                int count = trimmed.TakeWhile(character => character == first).Count();
                if (fence == '\0' && count >= 3)
                {
                    fence = first;
                    fenceLength = count;
                    continue;
                }
                if (first == fence && count >= fenceLength && string.IsNullOrWhiteSpace(trimmed[count..]))
                {
                    fence = '\0';
                    continue;
                }
            }
            if (fence == '\0' && line.StartsWith(">>> ", StringComparison.Ordinal))
            {
                quote = true;
                lines[index] = "> " + line[4..];
            }
        }
        return string.Join("\n", lines);
    }

    /// <summary>Projects only actual Markdown prose into an equal-length spelling buffer. Syntax and non-prose remain spaces.</summary>
    internal static string SpellingText(string source)
    {
        var mask = source.Select(character => character is '\r' or '\n' ? character : ' ').ToArray();
        var document = Markdig.Markdown.Parse(source, Pipeline);
        void Inline(Markdig.Syntax.Inlines.ContainerInline? container)
        {
            if (container is null)
                return;
            foreach (var inline in container)
            {
                if (inline is Markdig.Syntax.Inlines.LinkInline link && (link.IsImage || link.IsAutoLink))
                    continue;
                if (inline is Markdig.Syntax.Inlines.LiteralInline literal)
                {
                    int start = literal.Span.Start, end = literal.Span.End;
                    if (start >= 0 && end >= start && end < source.Length)
                        for (int i = start; i <= end; i++)
                            if (char.IsLetterOrDigit(source[i]) || char.IsWhiteSpace(source[i]) ||
                                char.GetUnicodeCategory(source[i]) == System.Globalization.UnicodeCategory.NonSpacingMark ||
                                source[i] is '\'' or '’' or '-')
                                mask[i] = source[i];
                }
                else if (inline is Markdig.Syntax.Inlines.ContainerInline nested)
                    Inline(nested);
            }
        }
        void Blocks(ContainerBlock blocks)
        {
            foreach (Block block in blocks)
            {
                if (block is CodeBlock or LinkReferenceDefinition)
                    continue;
                if (block is LeafBlock leaf)
                    Inline(leaf.Inline);
                else if (block is ContainerBlock nested)
                    Blocks(nested);
            }
        }
        Blocks(document);
        // Identifiers and raw URLs may occur as ordinary literal nodes. Exclude these, not arbitrary prose.
        const string technical = @"(?i:https?://|www\.)[^\s<>]+|[\p{L}\p{N}._%+\-]+@[\p{L}\p{N}.\-]+\.[\p{L}]+|[\p{L}\p{N}]+(?:_[\p{L}\p{N}]+)+|\b[\p{L}][\p{L}\p{N}]*[a-z][A-Z][\p{L}\p{N}]*\b|\b[A-Za-z][A-Za-z0-9]*\.[A-Za-z][A-Za-z0-9]*(?:\.[A-Za-z][A-Za-z0-9]*)*\b";
        foreach (System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(source, technical))
            for (int i = match.Index; i < match.Index + match.Length; i++)
                if (mask[i] is not ('\r' or '\n'))
                    mask[i] = ' ';
        return new string(mask);
    }

    /// <summary>Counts parsed paragraphs, including prose inside lists and quotes but excluding headings, code and tables.</summary>
    /// <param name="source">Notebook Markdown or a source selection.</param>
    /// <returns>Number of nonempty Markdown paragraph blocks.</returns>
    internal static int ParagraphCount(string source) => CountParagraphBlocks(Parse(source).Document);

    /// <summary>Counts prose paragraph blocks recursively without counting table-cell content as paragraphs.</summary>
    private static int CountParagraphBlocks(ContainerBlock container)
    {
        int count = 0;
        foreach (Block block in container)
        {
            if (block is ParagraphBlock)
                count++;
            else if (block is ContainerBlock nested && block is not Table)
                count += CountParagraphBlocks(nested);
        }
        return count;
    }

    /// <summary>One top-level Markdown heading and its original zero-based source line.</summary>
    internal sealed record OutlineHeading(int Line, int Level, string Text)
    {
        public string Label => new string(' ', (Level - 1) * 2) + "H" + Level + "  " + Text + "  ·  line " + (Line + 1);
    }

    /// <summary>Builds a source-line outline using the actual Markdown parser, excluding fenced code and quoted headings.</summary>
    internal static OutlineHeading[] Outline(string source)
    {
        var parsed = Parse(source);
        // Setext blocks can report the line of the underline. Walk the normalized
        // source once to locate the first character of each top-level heading.
        var entries = new List<OutlineHeading>();
        int offset = 0;
        int line = 0;
        foreach (var heading in parsed.Document.OfType<HeadingBlock>())
        {
            while (offset < heading.Span.Start && offset < parsed.Source.Length)
            {
                if (parsed.Source[offset++] == '\n') line++;
            }
            entries.Add(new OutlineHeading(line, heading.Level, HeadingText(heading, parsed.Source)));
        }
        return entries.ToArray();
    }

    /// <summary>Extracts readable heading text for structure labels without exposing parser types.</summary>
    /// <param name="heading">Parsed heading block.</param>
    /// <param name="source">Exact source used for inline spans.</param>
    /// <returns>Readable heading text.</returns>
    internal static string HeadingLabel(HeadingBlock heading, string source) => HeadingText(heading, source);

    /// <summary>Extracts readable inline content instead of Markdig container type names.</summary>
    private static string HeadingText(HeadingBlock heading, string source)
    {
        var text = new System.Text.StringBuilder();
        void Append(Markdig.Syntax.Inlines.Inline inline)
        {
            switch (inline)
            {
                case Markdig.Syntax.Inlines.LiteralInline literal:
                    text.Append(literal.Content.ToString()); break;
                case Markdig.Syntax.Inlines.CodeInline code:
                    text.Append(code.Content); break;
                case Markdig.Syntax.Inlines.HtmlEntityInline entity:
                    text.Append(entity.Transcoded.ToString()); break;
                case Markdig.Syntax.Inlines.LineBreakInline:
                    text.Append(' '); break;
                case Markdig.Syntax.Inlines.AutolinkInline auto:
                    text.Append(auto.Url); break;
                case Markdig.Syntax.Inlines.ContainerInline container:
                    foreach (var child in container) Append(child);
                    break;
                default:
                    int start = inline.Span.Start, end = inline.Span.End;
                    if (start >= 0 && end >= start && end < source.Length)
                        text.Append(source, start, end - start + 1);
                    break;
            }
        }
        if (heading.Inline is not null) Append(heading.Inline);
        string label = System.Text.RegularExpressions.Regex.Replace(text.ToString(), @"\s+", " ").Trim();
        return label.Length == 0 ? "(Untitled heading)" : label;
    }

    /// <summary>Filters cached headings by label without re-parsing the document.</summary>
    internal static OutlineHeading[] FilterOutline(IEnumerable<OutlineHeading> headings, string query)
    {
        string[] terms = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return headings.Where(heading => terms.All(term => heading.Label.Contains(term, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    /// <summary>Maps a logical line to the original source, retaining CRLF and lone CR offsets.</summary>
    internal static int OutlineLineOffset(string source, int line)
    {
        if (line <= 0) return 0;
        int offset = 0;
        while (line > 0 && offset < source.Length)
        {
            while (offset < source.Length && source[offset] is not ('\r' or '\n')) offset++;
            if (offset < source.Length && source[offset] == '\r') offset++;
            if (offset < source.Length && source[offset] == '\n') offset++;
            line--;
        }
        return offset;
    }

    /// <summary>Resolves emphasis according to the notebook's Discord-compatible delimiter policy.</summary>
    /// <param name="delimiter">Parsed emphasis character.</param>
    /// <param name="count">Parsed delimiter count.</param>
    /// <returns>Stable formatting name for the WPF renderer.</returns>
    internal static string Emphasis(char delimiter, int count) => delimiter switch
    {
        '|' => "spoiler",
        '~' => "strike",
        '_' when count == 2 => "underline",
        '*' when count == 2 => "bold",
        _ => "italic"
    };
}
