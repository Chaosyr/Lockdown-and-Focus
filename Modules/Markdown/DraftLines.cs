using System.Text.RegularExpressions;

namespace Lockdown_and_Focus;

/// <summary>Selection-local transformations for plain Markdown source. No implicit whole-document edits.</summary>
internal static class DraftLines
{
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
        int n = 0;
        bool blank = false;
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in lines)
        {
            bool empty = string.IsNullOrWhiteSpace(source);
            if (action == "Collapse blank runs" && empty && blank) continue;
            if (action == "Remove duplicate lines" && !empty && !seen.Add(source)) continue;
            blank = empty;
            string value = action switch
            {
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
        return string.Join(newline, result) + (terminated ? newline : "");
    }
}
