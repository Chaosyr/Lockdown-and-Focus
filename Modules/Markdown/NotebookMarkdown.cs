using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Settings;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig.Extensions.Alerts;
using Markdig.Extensions.Footnotes;
using Markdig.Extensions.TaskLists;
using Md = Markdig.Syntax;
using Mi = Markdig.Syntax.Inlines;
using Mt = Markdig.Extensions.Tables;

namespace Lockdown_and_Focus.Markdown;

/// <summary>Projects parsed Markdown into inert local WPF elements with no external loading.</summary>
internal static class NotebookMarkdown
{
    /// <summary>Creates a local formatted document without modifying the stored Markdown.</summary>
    /// <param name="source">Accepted notebook text.</param>
    /// <param name="typography">Optional workspace font roles; null uses the default typography.</param>
    /// <returns>Formatted document.</returns>
    internal static FlowDocument Render(string source, WorkspaceTypography? typography = null)
    {
        var fonts = typography ?? WorkspaceTypography.Default;
        var parsed = NotebookMarkdownParser.Parse(source);
        var document = new FlowDocument
        {
            PagePadding = new Thickness(8),
            FontSize = 14,
            FontWeight = FontWeights.Normal,
            FontFamily = WorkspaceFonts.Resolve(fonts.Prose),
            TextAlignment = TextAlignment.Left
        };
        document.SetResourceReference(TextElement.ForegroundProperty, "WorkspaceTextBrush");
        document.SetResourceReference(FlowDocument.BackgroundProperty, "WorkspaceHeaderBrush");
        foreach (Md.Block block in parsed.Document)
            AddBlock(document.Blocks, block, parsed.Source, fonts);
        if (document.Blocks.Count == 0)
            document.Blocks.Add(new Paragraph(new Run("") { Tag = new NotebookRenderedSpan(0, 0) }));
        return document;
    }

    /// <summary>Projects field content into wrapping labels using the notebook inline renderer.
    /// Compact labels keep the surrounding type scale and use text separators for block structure.</summary>
    /// <param name="target">Unbound reading label. Never an editable source.</param>
    /// <param name="source">Unmodified field value.</param>
    internal static void RenderLabel(TextBlock target, string source)
    {
        target.Inlines.Clear();
        if (source.Length == 0) return;
        var parsed = NotebookMarkdownParser.Parse(source);
        var fonts = WorkspaceTypography.Default;
        void Append(Md.Block block, string prefix = "")
        {
            if (block is Md.ListBlock list)
            {
                if (!int.TryParse(list.OrderedStart, out int number)) number = 1;
                foreach (var item in list)
                    Append(item, list.IsOrdered ? $"{number++}. " : "• ");
                return;
            }
            if (block is Md.ContainerBlock container)
            {
                foreach (var child in container)
                {
                    Append(child, block is Md.QuoteBlock ? "│ " : prefix);
                    prefix = "";
                }
                return;
            }
            if (block is Md.LinkReferenceDefinition) return;
            if (target.Inlines.Count > 0) target.Inlines.Add(new LineBreak());
            if (prefix.Length != 0) target.Inlines.Add(new Run(prefix));
            switch (block)
            {
                case Md.HeadingBlock title:
                    var heading = new Bold();
                    AddChildren(heading.Inlines, title.Inline, parsed.Source, fonts);
                    target.Inlines.Add(heading);
                    break;
                case Md.ParagraphBlock paragraph:
                    AddChildren(target.Inlines, paragraph.Inline, parsed.Source, fonts, allowSubtext: true);
                    break;
                case Md.CodeBlock code:
                    target.Inlines.Add(new Run(code.Lines.ToString()) { FontFamily = WorkspaceFonts.Resolve(fonts.Code, "Consolas") });
                    break;
                default:
                    target.Inlines.Add(new Run(SourceText(parsed.Source, block.Span.Start, block.Span.End)));
                    break;
            }
        }
        foreach (var block in parsed.Document) Append(block);
        if (target.Inlines.Count == 0) target.Text = source;
    }

    /// <summary>Renders parsed block structure, preserving nested lists, quotes and inline formatting.</summary>
    private static void AddBlock(BlockCollection target, Md.Block block, string source, WorkspaceTypography fonts)
    {
        switch (block)
        {
            case Md.HeadingBlock heading:
                var title = NewParagraph();
                title.Tag = new NotebookHeadingAnchor(heading.Line);
                title.FontSize = Math.Max(15, 26 - heading.Level * 2);
                title.FontWeight = FontWeights.SemiBold;
                title.FontFamily = WorkspaceFonts.Resolve(fonts.Heading);
                AddChildren(title.Inlines, heading.Inline, source, fonts);
                target.Add(title);
                break;
            case Md.ParagraphBlock text:
                var paragraph = NewParagraph();
                AddChildren(paragraph.Inlines, text.Inline, source, fonts, allowSubtext: true);
                target.Add(paragraph);
                break;
            case Md.CodeBlock code:
                var codeParagraph = NewParagraph();
                codeParagraph.FontFamily = WorkspaceFonts.Resolve(fonts.Code, "Consolas");
                codeParagraph.Inlines.Add(new Run(code.Lines.ToString()));
                target.Add(codeParagraph);
                break;
            case Md.ThematicBreakBlock:
                var rule = new Border { Height = 1, Margin = new Thickness(0, 6, 0, 6) };
                rule.SetResourceReference(Border.BackgroundProperty, "WorkspaceSeparatorBrush");
                target.Add(new BlockUIContainer(rule));
                break;
            case Mt.Table table:
                AddTable(target, table, source, fonts);
                break;
            case Md.ListBlock list:
                var items = new System.Windows.Documents.List
                {
                    MarkerStyle = list.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
                    Margin = new Thickness(14, 0, 0, 6),
                    Padding = new Thickness(12, 0, 0, 0)
                };
                if (list.IsOrdered && int.TryParse(list.OrderedStart, out int start) && start > 0)
                    items.StartIndex = start;
                foreach (Md.Block item in list)
                {
                    if (item is not Md.ListItemBlock child)
                        continue;
                    var entry = new ListItem();
                    foreach (Md.Block nested in child)
                        AddBlock(entry.Blocks, nested, source, fonts);
                    if (entry.Blocks.Count == 0)
                        entry.Blocks.Add(NewParagraph());
                    items.ListItems.Add(entry);
                }
                target.Add(items);
                break;
            case AlertBlock alert:
                var alertSection = QuoteSection();
                var label = NewParagraph();
                label.FontWeight = FontWeights.SemiBold;
                label.SetResourceReference(TextElement.ForegroundProperty, "WorkspaceConfigurationBrush");
                label.Inlines.Add(new Run(alert.Kind.ToString().ToUpperInvariant()));
                alertSection.Blocks.Add(label);
                foreach (Md.Block nested in alert)
                    AddBlock(alertSection.Blocks, nested, source, fonts);
                target.Add(alertSection);
                break;
            case Md.QuoteBlock quote:
                var section = QuoteSection();
                foreach (Md.Block nested in quote)
                    AddBlock(section.Blocks, nested, source, fonts);
                target.Add(section);
                break;
            case Footnote note:
                var number = NewParagraph();
                number.FontWeight = FontWeights.SemiBold;
                number.Inlines.Add(new Run($"[{note.Order}]"));
                target.Add(number);
                foreach (Md.Block nested in note)
                    AddBlock(target, nested, source, fonts);
                break;
            case Md.LinkReferenceDefinition:
                break;
            case Md.ContainerBlock container:
                foreach (Md.Block nested in container)
                    AddBlock(target, nested, source, fonts);
                break;
            default:
                string literal = SourceText(source, block.Span.Start, block.Span.End);
                if (literal.Length > 0)
                    target.Add(new Paragraph(new Run(literal)));
                break;
        }
    }

    /// <summary>Creates a notebook paragraph with consistent spacing.</summary>
    private static Paragraph NewParagraph() => new() { Margin = new Thickness(0, 0, 0, 5) };

    /// <summary>Creates a palette-aware inset for quotes and GitHub alerts.</summary>
    private static Section QuoteSection()
    {
        var section = new Section { Margin = new Thickness(4, 2, 0, 6), Padding = new Thickness(8, 2, 0, 2), BorderThickness = new Thickness(2, 0, 0, 0) };
        section.SetResourceReference(Block.BorderBrushProperty, "WorkspaceSeparatorBrush");
        return section;
    }

    /// <summary>Renders a pipe table with notebook default and explicit alignment.</summary>
    private static void AddTable(BlockCollection target, Mt.Table parsed, string source, WorkspaceTypography fonts)
    {
        int count = parsed.ColumnDefinitions.Count;
        if (count == 0)
        {
            target.Add(new Paragraph(new Run(SourceText(source, parsed.Span.Start, parsed.Span.End))));
            return;
        }
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 8) };
        for (int column = 0; column < count; column++)
            table.Columns.Add(new TableColumn());
        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        foreach (Mt.TableRow parsedRow in parsed.OfType<Mt.TableRow>())
        {
            var row = new TableRow();
            int column = 0;
            foreach (Mt.TableCell parsedCell in parsedRow.OfType<Mt.TableCell>().Take(count))
            {
                var cell = new TableCell { Padding = new Thickness(5), BorderThickness = new Thickness(0.5) };
                cell.SetResourceReference(TableCell.BorderBrushProperty, "WorkspaceSeparatorBrush");
                foreach (Md.Block nested in parsedCell)
                    AddBlock(cell.Blocks, nested, source, fonts);
                if (cell.Blocks.Count == 0)
                    cell.Blocks.Add(NewParagraph());
                foreach (Paragraph paragraph in cell.Blocks.OfType<Paragraph>())
                {
                    paragraph.Margin = new Thickness(0);
                    string marker = parsed.ColumnDefinitions[column].Alignment switch
                    {
                        Mt.TableColumnAlign.Left => ":---",
                        Mt.TableColumnAlign.Center => ":---:",
                        Mt.TableColumnAlign.Right => "---:",
                        _ => "---"
                    };
                    paragraph.TextAlignment = NotebookMarkup.ResolveAlignment(marker, parsedRow.IsHeader) switch
                    {
                        NotebookMarkup.ColumnAlignment.Center => TextAlignment.Center,
                        NotebookMarkup.ColumnAlignment.Right => TextAlignment.Right,
                        _ => TextAlignment.Left
                    };
                    if (parsedRow.IsHeader)
                        paragraph.FontWeight = FontWeights.SemiBold;
                }
                row.Cells.Add(cell);
                column++;
            }
            group.Rows.Add(row);
        }
        target.Add(table);
    }

    /// <summary>Renders inline sequences, including Discord subtext at the start of a line.</summary>
    private static void AddChildren(InlineCollection target, Mi.ContainerInline? container, string source, WorkspaceTypography fonts, bool allowSubtext = false)
    {
        if (container is null)
            return;
        bool startOfLine = true;
        Span? small = null;
        for (Mi.Inline? inline = container.FirstChild; inline is not null; inline = inline.NextSibling)
        {
            if (inline is Mi.LineBreakInline)
            {
                target.Add(new LineBreak());
                small = null;
                startOfLine = true;
                continue;
            }
            if (allowSubtext && startOfLine && inline is Mi.LiteralInline literal &&
                literal.Content.ToString().StartsWith("-# ", StringComparison.Ordinal))
            {
                small = new Span { FontSize = 12 };
                small.Inlines.Add(new Run(literal.Content.ToString()[3..]) { Tag = new NotebookRenderedSpan(literal.Span.Start + 3, literal.Span.End + 1) });
                target.Add(small);
            }
            else
                AddInline(small?.Inlines ?? target, inline, source, fonts);
            startOfLine = false;
        }
    }

    /// <summary>Maps parsed inline nodes to nested text formatting and local spoiler reveal controls.</summary>
    private static void AddInline(InlineCollection target, Mi.Inline inline, string source, WorkspaceTypography fonts)
    {
        switch (inline)
        {
            case Mi.LiteralInline literal:
                target.Add(new Run(literal.Content.ToString()) { Tag = new NotebookRenderedSpan(literal.Span.Start, literal.Span.End + 1) });
                break;
            case Mi.HtmlEntityInline entity:
                target.Add(new Run(entity.Transcoded.ToString()));
                break;
            case Mi.CodeInline code:
                target.Add(new Run(code.Content) { FontFamily = WorkspaceFonts.Resolve(fonts.Code, "Consolas") });
                break;
            case Mi.LineBreakInline:
                target.Add(new LineBreak());
                break;
            case Mi.EmphasisInline emphasis:
                string style = NotebookMarkdownParser.Emphasis(emphasis.DelimiterChar, emphasis.DelimiterCount);
                if (style == "spoiler")
                {
                    var reveal = new Button { Content = "Reveal spoiler", Padding = new Thickness(4, 0, 4, 0), MaxWidth = 260 };
                    System.Windows.Automation.AutomationProperties.SetName(reveal, "Reveal or hide spoiler");
                    var text = new TextBlock { TextWrapping = TextWrapping.Wrap };
                    AddChildren(text.Inlines, emphasis, source, fonts);
                    bool visible = false;
                    reveal.Click += (_, _) =>
                    {
                        visible = !visible;
                        reveal.Content = visible ? text : "Reveal spoiler";
                    };
                    target.Add(new InlineUIContainer(reveal) { BaselineAlignment = BaselineAlignment.Center });
                    break;
                }
                var span = new Span();
                switch (style)
                {
                    case "strike": span.TextDecorations = TextDecorations.Strikethrough; break;
                    case "underline": span.TextDecorations = TextDecorations.Underline; break;
                    case "bold": span.FontWeight = FontWeights.Bold; break;
                    default: span.FontStyle = FontStyles.Italic; break;
                }
                AddChildren(span.Inlines, emphasis, source, fonts);
                target.Add(span);
                break;
            case Mi.LinkInline link:
                if (link.IsImage)
                    target.Add(new Run("[Image: "));
                // A Markdown destination is metadata, not part of the displayed label.
                // Keep the existing inert Span rather than creating a navigating Hyperlink.
                var label = new Span { TextDecorations = TextDecorations.Underline };
                if (!string.IsNullOrEmpty(link.Url))
                    label.ToolTip = new TextBlock { Text = link.Url, TextWrapping = TextWrapping.Wrap, MaxWidth = 480 };
                AddChildren(label.Inlines, link, source, fonts);
                target.Add(label);
                if (link.IsImage)
                    target.Add(new Run("]"));
                break;
            case Mi.AutolinkInline auto:
                target.Add(new Run(auto.Url) { TextDecorations = TextDecorations.Underline });
                break;
            case TaskList task:
                target.Add(new Run(task.Checked ? "☑ " : "☐ "));
                break;
            case FootnoteLink footnote:
                if (!footnote.IsBackLink)
                    target.Add(new Run($"[{footnote.Index}]") { BaselineAlignment = BaselineAlignment.Superscript });
                break;
            case Mi.ContainerInline children:
                AddChildren(target, children, source, fonts);
                break;
            default:
                target.Add(new Run(SourceText(source, inline.Span.Start, inline.Span.End)));
                break;
        }
    }

    /// <summary>Returns bounded literal source for nodes without a dedicated representation.</summary>
    private static string SourceText(string source, int start, int end)
    {
        if (start < 0 || end < start || start >= source.Length)
            return "";
        return source[start..Math.Min(source.Length, end + 1)];
    }
}

/// <summary>Read-only navigation identity for a rendered Markdown heading.</summary>
internal sealed record NotebookHeadingAnchor(int Line);
