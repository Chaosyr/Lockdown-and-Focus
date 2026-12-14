using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Lockdown_and_Focus;

/// <summary>Renders common Markdown as inert, local WPF text and tables.</summary>
/// <remarks>Raw HTML, image destinations and links cannot execute or load resources.</remarks>
internal static class NotebookMarkdown
{
    /// <summary>Common non-nested inline tokens, parsed in linear time.</summary>
    private static readonly Regex InlinePattern = new(@"\x60[^\x60\r\n]+\x60|\*\*[^*\r\n]+\*\*|__[^_\r\n]+__|~~[^~\r\n]+~~|\*[^*\r\n]+\*|_[^_\r\n]+_|\[[^\]\r\n]+\]\([^)\r\n]+\)", RegexOptions.NonBacktracking);

    /// <summary>Creates a local formatted document without changing the Markdown source.</summary>
    /// <param name="source">Accepted notebook text.</param>
    /// <returns>Formatted document.</returns>
    internal static FlowDocument Render(string source)
    {
        var document = new FlowDocument { PagePadding = new Thickness(8), FontSize = 14 };
        document.SetResourceReference(TextElement.ForegroundProperty, "WorkspaceTextBrush");
        string[] lines = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        bool code = false;
        string fence = "";
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            string trimmed = line.TrimStart();
            if (trimmed.StartsWith("\x60\x60\x60", StringComparison.Ordinal) || trimmed.StartsWith("~~~", StringComparison.Ordinal))
            {
                string marker = trimmed[0].ToString();
                if (!code)
                {
                    code = true;
                    fence = marker;
                    continue;
                }
                if (marker == fence && trimmed.TrimEnd().All(character => character == marker[0]))
                {
                    code = false;
                    continue;
                }
            }
            if (!code && index + 1 < lines.Length && line.Contains('|'))
            {
                string[] header = NotebookMarkup.Cells(line);
                string[] alignment = NotebookMarkup.Cells(lines[index + 1]);
                if (header.Length == alignment.Length && header.Length <= 32 && alignment.All(NotebookMarkup.IsAlignment))
                {
                    var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 8) };
                    foreach (string _ in header)
                        table.Columns.Add(new TableColumn());
                    var rows = new TableRowGroup();
                    table.RowGroups.Add(rows);
                    AddRow(rows, header, alignment, true);
                    index++;
                    while (index + 1 < lines.Length && lines[index + 1].Contains('|'))
                    {
                        string[] cells = NotebookMarkup.Cells(lines[index + 1]);
                        if (cells.Length != header.Length)
                            break;
                        AddRow(rows, cells, alignment, false);
                        index++;
                    }
                    document.Blocks.Add(table);
                    continue;
                }
            }
            var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, 4) };
            if (code)
            {
                paragraph.FontFamily = new FontFamily("Consolas");
                paragraph.Inlines.Add(new Run(line.Length == 0 ? " " : line));
            }
            else
            {
                int heading = trimmed.TakeWhile(character => character == '#').Count();
                if (heading is >= 1 and <= 6 && trimmed.Length > heading && trimmed[heading] == ' ')
                {
                    paragraph.FontSize = Math.Max(15, 26 - heading * 2);
                    paragraph.FontWeight = FontWeights.SemiBold;
                    AddInline(paragraph, trimmed[(heading + 1)..]);
                }
                else if (trimmed is "---" or "***" or "___")
                    paragraph.Inlines.Add(new Run("────────────"));
                else if (trimmed.StartsWith("> ", StringComparison.Ordinal))
                {
                    paragraph.Margin = new Thickness(12, 0, 0, 4);
                    paragraph.FontStyle = FontStyles.Italic;
                    AddInline(paragraph, trimmed[2..]);
                }
                else if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal) || trimmed.StartsWith("+ ", StringComparison.Ordinal))
                {
                    string item = trimmed[2..];
                    string prefix = "• ";
                    if (item.StartsWith("[ ] ", StringComparison.Ordinal))
                    {
                        prefix = "☐ ";
                        item = item[4..];
                    }
                    else if (item.StartsWith("[x] ", StringComparison.OrdinalIgnoreCase))
                    {
                        prefix = "☑ ";
                        item = item[4..];
                    }
                    paragraph.Margin = new Thickness(Math.Min(48, (line.Length - trimmed.Length) * 4 + 8), 0, 0, 4);
                    paragraph.Inlines.Add(new Run(prefix));
                    AddInline(paragraph, item);
                }
                else
                    AddInline(paragraph, line);
            }
            document.Blocks.Add(paragraph);
        }
        return document;
    }

    /// <summary>Creates a table row with each column's declared alignment and palette-aware borders.</summary>
    private static void AddRow(TableRowGroup group, string[] values, string[] alignment, bool header)
    {
        var row = new TableRow();
        for (int index = 0; index < values.Length; index++)
        {
            string marker = alignment[index];
            var paragraph = new Paragraph
            {
                Margin = new Thickness(0),
                TextAlignment = NotebookMarkup.ResolveAlignment(marker, header) switch
                {
                    NotebookMarkup.ColumnAlignment.Center => TextAlignment.Center,
                    NotebookMarkup.ColumnAlignment.Right => TextAlignment.Right,
                    _ => TextAlignment.Left
                }
            };
            if (header)
                paragraph.FontWeight = FontWeights.SemiBold;
            AddInline(paragraph, values[index]);
            var cell = new TableCell(paragraph) { Padding = new Thickness(5), BorderThickness = new Thickness(0.5) };
            cell.SetResourceReference(TableCell.BorderBrushProperty, "WorkspaceSeparatorBrush");
            row.Cells.Add(cell);
        }
        group.Rows.Add(row);
    }

    /// <summary>Appends common inline formatting with literal fallback for unsupported syntax.</summary>
    private static void AddInline(Paragraph paragraph, string source)
    {
        int offset = 0;
        foreach (Match match in InlinePattern.Matches(source))
        {
            if (match.Index > offset)
                paragraph.Inlines.Add(new Run(source[offset..match.Index]));
            string value = match.Value;
            if (value.StartsWith("\x60", StringComparison.Ordinal))
                paragraph.Inlines.Add(new Run(value[1..^1]) { FontFamily = new FontFamily("Consolas") });
            else if (value.StartsWith("**", StringComparison.Ordinal) || value.StartsWith("__", StringComparison.Ordinal))
                paragraph.Inlines.Add(new Bold(new Run(value[2..^2])));
            else if (value.StartsWith("~~", StringComparison.Ordinal))
                paragraph.Inlines.Add(new Run(value[2..^2]) { TextDecorations = TextDecorations.Strikethrough });
            else if (value.StartsWith("[", StringComparison.Ordinal))
            {
                int split = value.IndexOf("](", StringComparison.Ordinal);
                paragraph.Inlines.Add(new Run(value[1..split]) { TextDecorations = TextDecorations.Underline });
                paragraph.Inlines.Add(new Run(" (" + value[(split + 2)..^1] + ")"));
            }
            else
                paragraph.Inlines.Add(new Italic(new Run(value[1..^1])));
            offset = match.Index + match.Length;
        }
        if (offset < source.Length)
            paragraph.Inlines.Add(new Run(source[offset..]));
    }
}
