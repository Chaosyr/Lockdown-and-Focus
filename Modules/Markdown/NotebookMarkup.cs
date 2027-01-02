using System.Globalization;
using System.Text.RegularExpressions;

namespace Lockdown_and_Focus.Markdown;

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

    /// <summary>A localized source edit with a selection relative to the replacement.</summary>
    internal readonly record struct FormattingEdit(int Start, int Length, string Text, int SelectionOffset, int SelectionLength);

    /// <summary>Formats the source selection; block prefixes operate on entire logical lines.</summary>
    internal static FormattingEdit Edit(string source, int start, int length, string operation)
    {
        start = Math.Clamp(start, 0, source.Length);
        length = Math.Clamp(length, 0, source.Length - start);
        string selected = source.Substring(start, length);
        string newline = source.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        bool heading = operation == "heading" || (operation.Length == 2 && operation[0] == 'h' && operation[1] is >= '1' and <= '6');
        if (heading || operation is "list" or "numbered" or "task" or "checked" or "quote" or "subtext" or "indent" or "outdent")
        {
            int first = start, last = start + length;
            while (first > 0 && source[first - 1] is not ('\r' or '\n')) first--;
            if (length > 0 && last > first && (source[last - 1] is '\r' or '\n'))
            {
                if (source[last - 1] == '\n') last--;
                if (last > first && source[last - 1] == '\r') last--;
            }
            else
                while (last < source.Length && source[last] is not ('\r' or '\n')) last++;
            string original = source[first..last];
            string body = original.Length == 0 && operation is not ("indent" or "outdent") ? "Text" : original;
            string[] parts = Regex.Split(body, "(\r\n|\r|\n)");
            int number = 0;
            for (int i = 0; i < parts.Length; i += 2)
            {
                string line = parts[i];
                if (operation == "indent") { parts[i] = "    " + line; continue; }
                if (operation == "outdent")
                {
                    parts[i] = line.StartsWith('\t') ? line[1..] : line[Math.Min(4, line.TakeWhile(c => c == ' ').Count())..];
                    continue;
                }
                if (line.Length == 0 && operation != "quote") continue;
                int spaces = line.TakeWhile(c => c is ' ' or '\t').Count();
                string indent = line[..spaces], content = line[spaces..];
                if (heading)
                    parts[i] = indent + new string('#', operation == "heading" ? 1 : operation[1] - '0') + " " + Regex.Replace(content, @"^#{1,6}[ \t]+", "");
                else
                    parts[i] = indent + (operation switch
                    {
                        "list" => "- ", "numbered" => $"{++number}. ", "task" => "- [ ] ",
                        "checked" => "- [x] ", "quote" => "> ", "subtext" => "-# ", _ => ""
                    }) + content;
            }
            string result = string.Concat(parts);
            return new FormattingEdit(first, last - first, result, 0, result.Length);
        }
        string text = selected.Length == 0 ? "Text" : selected;
        if (operation is "codeblock" or "rule" or "table" or "alert-note" or "alert-tip" or "alert-important" or "alert-warning" or "alert-caution")
        {
            string block;
            if (operation == "codeblock")
            {
                string fence = new string((char)96, Math.Max(3, LongestBacktickRun(text) + 1));
                block = fence + newline + text + newline + fence;
            }
            else if (operation == "rule") block = "---" + (selected.Length == 0 ? "" : newline + newline + selected);
            else if (operation == "table") block = Format(operation, selected).TrimEnd('\r', '\n').Replace("\n", newline);
            else
                block = "> [!" + operation[6..].ToUpperInvariant() + "]" + newline +
                    string.Join(newline, Regex.Split(text, "\r\n|\r|\n").Select(line => "> " + line));
            string before = start == 0 ? "" : newline + newline;
            string after = start + length == source.Length ? newline : newline + newline;
            return new FormattingEdit(start, length, before + block + after, before.Length, block.Length);
        }
        string resultInline = operation switch
        {
            "code" => InlineCode(text),
            "image" => "![" + EscapeLabel(selected.Length == 0 ? "Image description" : selected) + "](https://example.com/image.png)",
            "link" => "[" + EscapeLabel(text) + "](https://example.com)",
            _ => Format(operation, selected)
        };
        return new FormattingEdit(start, length, resultInline, 0, resultInline.Length);
    }

    /// <summary>Escapes Markdown label delimiters.</summary>
    private static string EscapeLabel(string text) => text.Replace("\\", "\\\\").Replace("[", "\\[").Replace("]", "\\]");

    /// <summary>Finds the longest contiguous backtick sequence.</summary>
    private static int LongestBacktickRun(string text)
    {
        int longest = 0, current = 0;
        foreach (char character in text)
        {
            current = character == (char)96 ? current + 1 : 0;
            longest = Math.Max(longest, current);
        }
        return longest;
    }

    /// <summary>Constructs an inline code delimiter that cannot collide with selected backticks.</summary>
    private static string InlineCode(string text)
    {
        string fence = new string((char)96, LongestBacktickRun(text) + 1);
        bool pad = text.StartsWith((char)96) || text.EndsWith((char)96) ||
            (text.StartsWith(' ') && text.EndsWith(' ') && text.Any(character => character != ' '));
        return fence + (pad ? " " : "") + text + (pad ? " " : "") + fence;
    }

    /// <summary>Formats a captured distraction as a notebook checklist item; preserves text without navigating.</summary>
    internal static string Distraction(string thought) =>
        "- [ ] Later: " + string.Join(" ", thought.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim()));

    /// <summary>Appends a nonblank draft without trimming meaningful Markdown whitespace.</summary>
    internal static string AppendDraft(string existing, string draft) =>
        string.IsNullOrWhiteSpace(draft) ? existing : existing.Length == 0 ? draft : existing + Environment.NewLine + Environment.NewLine + draft;

    /// <summary>Captures Markdown as a Later item, preserving multiline content as a nested block.</summary>
    internal static string DistractionMarkdown(string draft)
    {
        if (string.IsNullOrWhiteSpace(draft)) return "";
        if (!draft.Contains('\r') && !draft.Contains('\n')) return "- [ ] Later: " + draft;
        return "- [ ] Later:" + Environment.NewLine + Environment.NewLine +
            string.Join(Environment.NewLine, Regex.Split(draft, "\r\n|\r|\n").Select(line => "  " + line));
    }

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
