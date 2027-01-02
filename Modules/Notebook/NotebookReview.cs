using Lockdown_and_Focus.Markdown;

namespace Lockdown_and_Focus.Notebook;

/// <summary>A possible revision in an immutable Markdown snapshot.</summary>
/// <param name="Offset">UTF-16 source position.</param>
/// <param name="Length">Range to select.</param>
/// <param name="Label">One-based line and reason for inspection.</param>
internal sealed record NotebookReview(int Offset, int Length, string Label)
{
    /// <summary>Collects literal drafting markers and repeated parsed headings without editing the page.</summary>
    /// <param name="source">Exact source, retaining original line endings.</param>
    /// <param name="todos">Include standalone TODO markers.</param>
    /// <param name="references">Include common citation placeholders.</param>
    /// <param name="headings">Compare heading titles independent of case and depth.</param>
    /// <returns>Source-ordered suggestions, including possible examples inside code for literal checks.</returns>
    internal static NotebookReview[] Scan(string source, bool todos, bool references, bool headings)
    {
        var rows = new List<NotebookReview>();
        if (headings)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var heading in NotebookMarkdownParser.Outline(source))
            {
                if (seen.Add(heading.Text.Trim())) continue;
                int start = NotebookMarkdownParser.OutlineLineOffset(source, heading.Line);
                int end = start;
                while (end < source.Length && source[end] is not ('\r' or '\n')) end++;
                rows.Add(new(start, end - start, $"Line {heading.Line + 1} · Repeated heading · {heading.Text}"));
            }
        }
        if (todos || references)
        {
            int line = 1, cursor = 0;
            foreach (System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(
                source, @"\bTODO\b|\[(?:citation needed|ref|source|cite|[?]+|TK)\]|\{\{cite\}\}",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            {
                bool todo = match.Value.Equals("TODO", StringComparison.OrdinalIgnoreCase);
                if (todo ? !todos : !references) continue;
                while (cursor < match.Index)
                {
                    char c = source[cursor++];
                    if (c == '\n' || (c == '\r' && (cursor == source.Length || source[cursor] != '\n'))) line++;
                }
                rows.Add(new(match.Index, match.Length, $"Line {line} · {(todo ? "Open task" : "Possible reference")} · {match.Value}"));
            }
        }
        return rows.OrderBy(row => row.Offset).ToArray();
    }
}
