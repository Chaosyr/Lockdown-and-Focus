using Lockdown_and_Focus.Notebook;
using System.IO;
using System.Text;

namespace Lockdown_and_Focus.Research;

/// <summary>One exact textual difference block between two original sources.</summary>
/// <param name="LeftLine">One-based first affected line on the left, or insertion point.</param>
/// <param name="RightLine">One-based first affected line on the right, or insertion point.</param>
/// <param name="LeftLines">Exact left lines including their terminators.</param>
/// <param name="RightLines">Exact right lines including their terminators.</param>
internal sealed record SourceComparisonChange(int LeftLine, int RightLine, string[] LeftLines, string[] RightLines)
{
    /// <summary>Whether the right source contains only inserted lines at this position.</summary>
    public bool IsInsertion => LeftLines.Length == 0 && RightLines.Length > 0;

    /// <summary>Whether the left source contains only removed lines at this position.</summary>
    public bool IsDeletion => RightLines.Length == 0 && LeftLines.Length > 0;

    /// <summary>Whether lines were replaced by different text.</summary>
    public bool IsReplacement => LeftLines.Length > 0 && RightLines.Length > 0;

    /// <summary>Plain change kind label for the review surface.</summary>
    public string Kind => IsInsertion ? "Insertion" : IsDeletion ? "Deletion" : "Replacement";

    /// <summary>Readable block showing exact before/after lines with visible line endings.</summary>
    public string Preview => $"Left line {LeftLine}  →  Right line {RightLine} · {Kind}" + Environment.NewLine +
        string.Join(Environment.NewLine, LeftLines.Select(Show).Concat(RightLines.Select(Show)));

    /// <summary>Returns a single line's content with an explicit line-ending marker for inspection only.</summary>
    /// <param name="line">Original source line including its terminator, or the final unterminated line.</param>
    /// <returns>Visible line content and ending marker.</returns>
    private static string Show(string line)
    {
        if (line.Length == 0) return "  (empty)";
        string body = line.TrimEnd('\r', '\n');
        return body +
            (line.EndsWith("\r\n", StringComparison.Ordinal) ? " ⟨CRLF⟩" :
                line.EndsWith('\n') ? " ⟨LF⟩" : line.EndsWith('\r') ? " ⟨CR⟩" : " ⟨EOF⟩");
    }
}

/// <summary>Read-only result of comparing two original sources as exact text.</summary>
/// <param name="LeftLabel">User-visible left source label.</param>
/// <param name="LeftSource">Exact unmodified left source.</param>
/// <param name="RightLabel">User-visible right source label.</param>
/// <param name="RightSource">Exact unmodified right source.</param>
/// <param name="Changes">Ordered textual difference blocks.</param>
internal sealed record SourceComparisonResult(
    string LeftLabel,
    string LeftSource,
    string RightLabel,
    string RightSource,
    SourceComparisonChange[] Changes)
{
    /// <summary>Whether the comparison result retains valid labels, sources and change records.</summary>
    internal bool IsValid => LeftLabel is not null && LeftLabel.Length > 0 && LeftLabel == LeftLabel.Trim() &&
        RightLabel is not null && RightLabel.Length > 0 && RightLabel == RightLabel.Trim() &&
        LeftSource is not null && RightSource is not null && Changes is not null &&
        Changes.All(change => change.LeftLines is not null && change.RightLines is not null);

    /// <summary>Whether both sources are textually identical.</summary>
    public bool Identical => Changes.Length == 0;

    /// <summary>Explicit reminder that differences are textual, not a factual judgment.</summary>
    public string Disclaimer => "Textual difference only. This does not establish factual contradiction or accuracy.";

    /// <summary>Concise comparison summary with line counts and difference-block count.</summary>
    public string Summary => Identical
        ? $"No textual differences · {SourceComparison.LineCount(LeftSource)} left lines · {SourceComparison.LineCount(RightSource)} right lines · {Disclaimer}"
        : $"{Changes.Length} textual difference block{(Changes.Length == 1 ? "" : "s")} · {SourceComparison.LineCount(LeftSource)} left lines · {SourceComparison.LineCount(RightSource)} right lines · {Disclaimer}";

    /// <summary>Complete plain-text difference report containing every change block.</summary>
    internal string DifferencePreview => Disclaimer + Environment.NewLine + Environment.NewLine + (Identical
        ? "No textual differences found in the compared text."
        : string.Join(Environment.NewLine + Environment.NewLine, Changes.Select(change => change.Preview)));
}

/// <summary>Pure source comparison and local text loading helpers with no source mutation.</summary>
internal static class SourceComparison
{
    /// <summary>Compares two original sources using the shared exact-line difference algorithm.</summary>
    /// <param name="leftLabel">Label for the left source; blank values use a neutral label.</param>
    /// <param name="leftSource">Exact left source text.</param>
    /// <param name="rightLabel">Label for the right source; blank values use a neutral label.</param>
    /// <param name="rightSource">Exact right source text.</param>
    /// <returns>Independent comparison result retaining both original sources.</returns>
    internal static SourceComparisonResult Compare(string? leftLabel, string? leftSource,
        string? rightLabel, string? rightSource)
    {
        string leftText = leftSource ?? "";
        string rightText = rightSource ?? "";
        string leftName = string.IsNullOrWhiteSpace(leftLabel) ? "Left source" : leftLabel.Trim();
        string rightName = string.IsNullOrWhiteSpace(rightLabel) ? "Right source" : rightLabel.Trim();
        var changes = NotebookDifference.Compare(leftText, rightText)
            .Select(change => new SourceComparisonChange(change.BeforeLine, change.AfterLine, change.Removed, change.Added))
            .ToArray();
        return new SourceComparisonResult(leftName, leftText, rightName, rightText, changes);
    }

    /// <summary>Reads an explicitly chosen local text document without fetching remote content or changing the file.</summary>
    /// <param name="path">Local file path chosen by the user.</param>
    /// <param name="text">Exact file text when readable.</param>
    /// <param name="error">Visible reason when the file cannot be compared.</param>
    /// <returns>True when a text document was read successfully.</returns>
    internal static bool TryReadLocalText(string? path, out string text, out string error)
    {
        text = "";
        error = "";
        if (string.IsNullOrWhiteSpace(path))
        {
            error = "Choose a local document to compare.";
            return false;
        }
        try
        {
            if (!File.Exists(path))
            {
                error = "The selected local document no longer exists.";
                return false;
            }
            string candidate = File.ReadAllText(path);
            if (candidate.Contains('\0'))
            {
                error = "The selected file looks binary or unsupported for text comparison. Choose a text document.";
                return false;
            }
            text = candidate;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException)
        {
            error = "Could not read the local document: " + exception.Message;
            return false;
        }
    }

    /// <summary>Counts logical lines using CRLF, LF and lone CR boundaries.</summary>
    /// <param name="source">Original source text.</param>
    /// <returns>Number of logical lines; empty text returns zero.</returns>
    internal static int LineCount(string? source) => SplitLines(source ?? "").Length;

    /// <summary>Builds a presentation-only numbered view marking lines with textual differences.</summary>
    /// <param name="source">Original source text retained unchanged.</param>
    /// <param name="leftSide">True to annotate the left source; false for the right source.</param>
    /// <param name="result">Comparison result providing changed line positions.</param>
    /// <returns>Numbered text with a ≠ marker before changed lines; empty source returns empty text.</returns>
    internal static string Decorate(string? source, bool leftSide, SourceComparisonResult result)
    {
        string[] lines = SplitLines(source ?? "");
        if (lines.Length == 0) return "";
        var changed = ChangedLines(result, leftSide);
        var builder = new StringBuilder();
        for (int index = 0; index < lines.Length; index++)
        {
            if (index > 0) builder.AppendLine();
            builder.Append(changed.Contains(index + 1) ? "≠ " : "  ");
            builder.Append((index + 1).ToString().PadLeft(4)).Append(" | ").Append(lines[index]);
        }
        return builder.ToString();
    }

    /// <summary>Returns the set of one-based lines that contain a textual difference on one side.</summary>
    /// <param name="result">Comparison result.</param>
    /// <param name="leftSide">True for left line numbers; false for right line numbers.</param>
    /// <returns>One-based changed line numbers, including the insertion position as a marker.</returns>
    internal static HashSet<int> ChangedLines(SourceComparisonResult result, bool leftSide)
    {
        var lines = new HashSet<int>();
        foreach (var change in result.Changes)
        {
            int start = leftSide ? change.LeftLine : change.RightLine;
            int count = leftSide ? change.LeftLines.Length : change.RightLines.Length;
            if (count == 0) lines.Add(Math.Max(1, start));
            else
            {
                for (int offset = 0; offset < count; offset++)
                    lines.Add(Math.Max(1, start + offset));
            }
        }
        return lines;
    }

    /// <summary>Splits source into logical lines without synthesizing a trailing empty row.</summary>
    /// <param name="source">Original text.</param>
    /// <returns>Line contents without line terminators.</returns>
    private static string[] SplitLines(string source)
    {
        if (source.Length == 0) return Array.Empty<string>();
        var lines = new List<string>();
        int start = 0;
        for (int index = 0; index < source.Length; index++)
        {
            if (source[index] is not ('\r' or '\n')) continue;
            lines.Add(source[start..index]);
            if (source[index] == '\r' && index + 1 < source.Length && source[index + 1] == '\n') index++;
            start = index + 1;
        }
        if (start < source.Length) lines.Add(source[start..]);
        return lines.ToArray();
    }
}
