using Markdig;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Extensions.Tables;
using Markdig.Parsers.Inlines;
using Markdig.Syntax;

namespace Lockdown_and_Focus;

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
        return (Markdown.Parse(presentation, Pipeline), presentation);
    }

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
        public string Label => new string(' ', (Level - 1) * 2) + Text;
    }

    /// <summary>Builds a source-line outline using the actual Markdown parser, excluding fenced code and quoted headings.</summary>
    internal static OutlineHeading[] Outline(string source) =>
        Parse(source).Document.OfType<HeadingBlock>()
            .Take(200)
            .Select(heading => new OutlineHeading(heading.Line, heading.Level, heading.Inline?.ToString() ?? heading.Lines.ToString()))
            .ToArray();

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
