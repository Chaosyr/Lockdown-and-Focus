using System.Globalization;
using System.Text.RegularExpressions;

namespace Lockdown_and_Focus;

/// <summary>Pure formatting and pipe-table helpers shared by the notebook editor and renderer.</summary>
internal static class NotebookMarkup
{
    /// <summary>Word tokens with optional internal apostrophes and hyphens; standalone formatting punctuation is ignored.</summary>
    private static readonly Regex WordPattern = new(@"[\p{L}\p{N}][\p{L}\p{M}\p{N}]*(?:['’\-][\p{L}\p{N}][\p{L}\p{M}\p{N}]*)*", RegexOptions.NonBacktracking);

    /// <summary>Local source statistics, with a Markdown-aware paragraph count.</summary>
    internal readonly record struct TextCounts(int Words, int Characters, int NonWhitespaceCharacters, int Paragraphs);

    /// <summary>Counts word tokens, Unicode text elements and parsed prose paragraphs in the source or selection.</summary>
    /// <param name="source">Complete notebook source or selected text.</param>
    /// <returns>Source counts (including formatting in character counts), with headings, code and table cells excluded from paragraph counts.</returns>
    internal static TextCounts CountText(string source)
    {
        int characters = 0, nonWhitespace = 0;
        for (int offset = 0; offset < source.Length;)
        {
            characters++;
            if (!char.IsWhiteSpace(source, offset))
                nonWhitespace++;
            offset += StringInfo.GetNextTextElementLength(source.AsSpan(offset));
        }
        return new TextCounts(WordPattern.Count(source), characters, nonWhitespace, NotebookMarkdownParser.ParagraphCount(source));
    }

    /// <summary>Formats a selection or inserts a starter example when no text is selected.</summary>
    internal static string Format(string operation, string selection)
    {
        string text = selection.Length == 0 ? "Text" : selection;
        return operation switch
        {
            "bold" => "**" + text + "**",
            "italic" => "*" + text + "*",
            "underline" => "__" + text + "__",
            "strike" => "~~" + text + "~~",
            "spoiler" => "||" + text + "||",
            "heading" => "# " + text,
            "list" => "- " + text,
            "task" => "- [ ] " + text,
            "code" => "\x60" + text + "\x60",
            "link" => "[" + text + "](https://example.com)",
            "table" => "| Column 1 | Column 2 | Column 3 |\n| --- | --- | --- |\n| " + (selection.Length == 0 ? "Value" : selection.Replace("\r", "").Replace("\n", " ").Replace("|", "\\|")) + " | Value | Value |\n",
            "align" => selection.Trim() switch { "---" => ":---", ":---" => ":---:", ":---:" => "---:", "---:" => "---", _ => selection },
            _ => selection
        };
    }

    /// <summary>Formats a captured distraction as a notebook checklist item; preserves text without navigating.</summary>
    internal static string Distraction(string thought) =>
        "- [ ] Later: " + string.Join(" ", thought.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim()));

    /// <summary>Finds a literal occurrence before or after the selection, wrapping once.</summary>
    internal static int Find(string source, string query, int selectionStart, int selectionLength, bool previous)
    {
        if (string.IsNullOrEmpty(query) || query.Length > source.Length)
            return -1;
        int start = Math.Clamp(selectionStart, 0, source.Length);
        int end = start + Math.Clamp(selectionLength, 0, source.Length - start);
        if (!previous)
        {
            int match = source.IndexOf(query, end, StringComparison.OrdinalIgnoreCase);
            return match >= 0 ? match : source.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        }
        int prior = start >= query.Length
            ? source.LastIndexOf(query, start - 1, StringComparison.OrdinalIgnoreCase) : -1;
        return prior >= 0 ? prior : source.LastIndexOf(query, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Splits a pipe row, keeping escaped pipes as literal cell content.</summary>
    internal static string[] Cells(string line)
    {
        string value = line.Trim();
        if (value.StartsWith('|'))
            value = value[1..];
        if (value.EndsWith('|') && !value.EndsWith("\\|", StringComparison.Ordinal))
            value = value[..^1];
        var cells = new List<string>();
        var cell = new System.Text.StringBuilder();
        for (int index = 0; index < value.Length; index++)
        {
            char character = value[index];
            if (character == '\\' && index + 1 < value.Length && value[index + 1] == '|')
                cell.Append(value[++index]);
            else if (character == '|')
            {
                cells.Add(cell.ToString().Trim());
                cell.Clear();
            }
            else
                cell.Append(character);
        }
        cells.Add(cell.ToString().Trim());
        return cells.ToArray();
    }

    /// <summary>Horizontal alignment used by notebook table cells.</summary>
    internal enum ColumnAlignment
    {
        Left,
        Center,
        Right
    }

    /// <summary>Resolves notebook table alignment, centering unmarked headers and left-aligning their body cells.</summary>
    /// <param name="marker">Validated Markdown column separator.</param>
    /// <param name="header">Whether this cell belongs to the header row.</param>
    /// <returns>Explicit alignment when present; otherwise the notebook's header or body default.</returns>
    internal static ColumnAlignment ResolveAlignment(string marker, bool header)
    {
        bool left = marker.StartsWith(':');
        bool right = marker.EndsWith(':');
        if (left && right)
            return ColumnAlignment.Center;
        if (right)
            return ColumnAlignment.Right;
        if (left)
            return ColumnAlignment.Left;
        return header ? ColumnAlignment.Center : ColumnAlignment.Left;
    }

    /// <summary>Recognizes a Markdown alignment marker: default, left, center or right.</summary>
    internal static bool IsAlignment(string marker)
    {
        string dashes = marker.Trim(':');
        return dashes.Length >= 3 && dashes.All(character => character == '-') &&
            marker.Length - dashes.Length <= 2 && !marker.StartsWith("::") && !marker.EndsWith("::");
    }
}
