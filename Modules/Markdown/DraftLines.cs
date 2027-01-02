using System.Text;
using System.Text.RegularExpressions;

namespace Lockdown_and_Focus.Markdown;

/// <summary>Selection-local transformations for plain Markdown source. No implicit whole-document edits.</summary>
internal static class DraftLines
{
    /// <summary>Menus for selection-only operations, grouped by the intended outcome.</summary>
    internal static readonly (string Group, string[] Actions)[] Groups =
    [
        ("Lists", ["Renumber list", "Toggle checklist", "Make checklist", "Number paragraphs", "Strip list markers", "Keep pending tasks", "Clear completed checks"]),
        ("Structure", ["Quote selection", "Remove quote layer", "Demote headings", "Keep headings", "Remove common indent"]),
        ("Cleanup", ["Trim line endings", "Collapse blank runs", "Remove duplicate lines", "Sort lines A–Z", "Unwrap paragraphs", "Remove empty lines", "Expand leading tabs", "Reverse order", "Keep repeated lines"]),
        ("Extract", ["Keep completed tasks", "Keep quotes", "Keep links", "Keep questions", "Keep unique lines"]),
        ("Outline", ["Make bullets", "Mark tasks complete", "Indent one level", "Promote headings", "Remove heading markers"]),
        ("Text", ["Separate paragraphs", "Trim outer blank lines", "Convert tabs to columns", "Uppercase selection", "Lowercase selection"]),
    ];

    private const string ListPrefix = @"^([ \t]*)(?:[-+*]|\d+[.)])[ \t]+(?:\[[ xX]\](?:[ \t]+|$))?";
    private const string Heading = @"^ {0,3}#{1,6}(?=[ \t]|$)";

    /// <summary>Prevents filters without matches from replacing the selected source with an empty string.</summary>
    /// <param name="action">Requested edit from the selection menu.</param>
    /// <param name="proposed">Exact output of the preview.</param>
    /// <returns>True only for an empty extraction, not an intentional whitespace removal.</returns>
    internal static bool MissingMatches(string action, string proposed) =>
        proposed.Length == 0 && action.StartsWith("Keep ", StringComparison.Ordinal);

    /// <summary>Returns a proposed selection replacement, retaining the first line ending style and final terminator.</summary>
    /// <param name="text">Selected text.</param>
    /// <param name="action">Explicit user choice.</param>
    /// <returns>New source to review before applying.</returns>
    internal static string Prepare(string text, string action)
    {
        if (text.Length == 0) return text;
        string newline = Regex.Match(text, @"\r\n|\r|\n").Value;
        string normalized = text.ReplaceLineEndings("\n");
        bool terminated = normalized.EndsWith('\n');
        var lines = (terminated ? normalized[..^1] : normalized).Split('\n');
        if (action == "Trim outer blank lines")
        {
            int first = Array.FindIndex(lines, line => !string.IsNullOrWhiteSpace(line));
            if (first < 0) return "";
            int last = Array.FindLastIndex(lines, line => !string.IsNullOrWhiteSpace(line));
            lines = lines[first..(last + 1)];
        }
        if (action is "Keep repeated lines" or "Keep unique lines")
            lines = lines.Where(line => !string.IsNullOrWhiteSpace(line)).GroupBy(line => line, StringComparer.Ordinal)
                .Where(group => action == "Keep unique lines" ? group.Count() == 1 : group.Count() > 1).Select(group => group.Key).ToArray();
        if (action == "Reverse order") Array.Reverse(lines);
        if (action == "Unwrap paragraphs")
        {
            var paragraph = new StringBuilder();
            bool continuation = false;
            bool first = true;
            foreach (string line in lines)
            {
                bool empty = string.IsNullOrWhiteSpace(line);
                if (continuation && !empty)
                    paragraph.Append(' ').Append(line.TrimStart());
                else
                {
                    if (!first) paragraph.Append(newline);
                    paragraph.Append(line);
                }
                first = false;
                continuation = !empty;
            }
            if (terminated) paragraph.Append(newline);
            return paragraph.ToString();
        }
        int indent = action == "Remove common indent" ? SharedIndent(lines) : 0;
        int n = 0;
        bool blank = false;
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in lines)
        {
            bool empty = string.IsNullOrWhiteSpace(source);
            if (action == "Collapse blank runs" && empty && blank) continue;
            if (action == "Remove duplicate lines" && !empty && !seen.Add(source)) continue;
            if (action == "Remove empty lines" && empty) continue;
            if (action == "Keep pending tasks" && !Regex.IsMatch(source, @"^[ \t]*([-+*]|\d+[.)])[ \t]+\[ \](?=[ \t]|$)")) continue;
            if (action == "Keep headings" && !Regex.IsMatch(source, Heading)) continue;
            if (action == "Keep completed tasks" && !Regex.IsMatch(source, @"^[ \t]*(?:[-+*]|\d+[.)])[ \t]+\[[xX]\](?=[ \t]|$)")) continue;
            if (action == "Keep quotes" && !Regex.IsMatch(source, @"^ {0,3}>")) continue;
            if (action == "Keep links" && !Regex.IsMatch(source, @"https?://|\[[^\]]*\]\([^)]+\)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) continue;
            if (action == "Keep questions" && !source.TrimEnd().EndsWith('?')) continue;
            if (action == "Separate paragraphs" && !empty && !blank && result.Count > 0) result.Add("");
            blank = empty;
            string value = action switch
            {
                "Make bullets" when !empty => Regex.Replace(source, @"^([ \t]*)(?:(?:[-+*]|\d+[.)])[ \t]+)?", "$1- "),
                "Mark tasks complete" => Regex.Replace(source, @"^([ \t]*(?:[-+*]|\d+[.)])[ \t]+)\[ \](?=[ \t]|$)", "$1[x]"),
                "Indent one level" when !empty => "    " + source,
                "Promote headings" => Regex.Replace(source, @"^( {0,3})#(?=#{1,5}(?:[ \t]|$))", "$1"),
                "Remove heading markers" => Regex.Replace(source, @"^( {0,3})#{1,6}(?:[ \t]+|$)", "$1"),
                "Convert tabs to columns" => source.Replace("\t", " | "),
                "Uppercase selection" => source.ToUpperInvariant(),
                "Lowercase selection" => source.ToLowerInvariant(),
                "Make checklist" when !empty && !Regex.IsMatch(source, @"^[ \t]*([-+*]|\d+[.)])[ \t]+\[[ xX]\](?=[ \t]|$)") =>
                    Regex.Replace(Regex.Replace(source, ListPrefix, "$1"), @"^([ \t]*)", "$1- [ ] "),
                "Number paragraphs" when !empty => Regex.Replace(Regex.Replace(source, ListPrefix, "$1"), @"^([ \t]*)",
                    match => match.Value + (++n).ToString() + ". "),
                "Strip list markers" => Regex.Replace(source, ListPrefix, "$1"),
                "Clear completed checks" => Regex.Replace(source, @"^([ \t]*(?:[-+*]|\d+[.)])[ \t]+)\[[xX]\](?=[ \t]|$)", "$1[ ]"),
                "Quote selection" => empty ? ">" : "> " + source,
                "Remove quote layer" => Regex.Replace(source, @"^( {0,3})>[ \t]?", "$1"),
                "Demote headings" => Regex.Replace(source, @"^( {0,3})(#{1,5})(?=[ \t]|$)", "$1#$2"),
                "Remove common indent" when !empty => source[indent..],
                "Expand leading tabs" => Regex.Replace(source, @"^[ \t]+", match => match.Value.Replace("\t", "    ")),
                "Trim line endings" => source.TrimEnd(' ', '\t'),
                "Renumber list" => Regex.Replace(source, @"^([ \t]*)\d+([.)][ \t]+)", match =>
                    match.Groups[1].Value + (++n).ToString() + match.Groups[2].Value),
                "Toggle checklist" => Regex.Replace(source, @"^([ \t]*[-+*][ \t]+)\[([ xX])\](?=\s|$)", match =>
                    match.Groups[1].Value + (match.Groups[2].Value == " " ? "[x]" : "[ ]")),
                _ => source
            };
            result.Add(value);
        }
        if (action == "Sort lines A–Z")
            result = result.OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToList();
        if (result.Count == 0) return "";
        return string.Join(newline, result) + (terminated ? newline : "");
    }

    /// <summary>Finds the exact leading whitespace common to all nonblank selected lines.</summary>
    /// <param name="lines">Original selection split at line breaks.</param>
    /// <returns>Length of the removable prefix, in source characters.</returns>
    private static int SharedIndent(string[] lines)
    {
        string? first = null;
        int length = 0;
        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (first is null)
            {
                first = line;
                length = line.Length - line.TrimStart(' ', '\t').Length;
            }
            int i = 0;
            while (i < length && i < line.Length && first[i] == line[i]) i++;
            length = i;
            if (length == 0) break;
        }
        return length;
    }
}
