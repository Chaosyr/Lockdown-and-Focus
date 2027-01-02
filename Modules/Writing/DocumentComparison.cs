using Lockdown_and_Focus.Notebook;
using System.Text;

namespace Lockdown_and_Focus.Writing;

/// <summary>Granularity used for a read-only side-by-side comparison.</summary>
internal enum DocumentComparisonMode
{
    Line,
    Word
}

/// <summary>Immutable snapshot of one source supplied explicitly to a comparison.</summary>
/// <param name="Label">Visible read-only source label including page or file identity.</param>
/// <param name="Text">Exact text captured for comparison; never written back by the comparison.</param>
/// <param name="IsNotebookPage">Whether the source came from a task notebook page.</param>
/// <param name="PageId">Notebook page identity when applicable.</param>
internal sealed record DocumentComparisonSide(string Label, string Text, bool IsNotebookPage, Guid? PageId);

/// <summary>One aligned side-by-side row; null line numbers mark a missing side.</summary>
/// <param name="LeftLine">One-based left line number, or null for an added row.</param>
/// <param name="RightLine">One-based right line number, or null for a removed row.</param>
/// <param name="Marker">Compact change marker: =, ~, − or +.</param>
/// <param name="Left">Left display text, or empty when absent.</param>
/// <param name="Right">Right display text, or empty when absent.</param>
/// <param name="Changed">True when the row differs between sides.</param>
internal sealed record DocumentComparisonRow(int? LeftLine, int? RightLine, string Marker, string Left, string Right, bool Changed);

/// <summary>Complete immutable comparison result with counts and copyable side-by-side text.</summary>
/// <param name="Mode">Selected line or word mode.</param>
/// <param name="Rows">Aligned display rows.</param>
/// <param name="AddedLines">Right-only row count.</param>
/// <param name="RemovedLines">Left-only row count.</param>
/// <param name="ChangedRows">Paired differing row count.</param>
/// <param name="ChangedWords">Removed and added word tokens in changed rows.</param>
/// <param name="LeftLabel">Left source label.</param>
/// <param name="RightLabel">Right source label.</param>
internal sealed record DocumentComparisonResult(DocumentComparisonMode Mode, DocumentComparisonRow[] Rows,
    int AddedLines, int RemovedLines, int ChangedRows, int ChangedWords, string LeftLabel, string RightLabel)
{
    /// <summary>Readable count summary with the explicit no-edit boundary.</summary>
    internal string Summary => Rows.Select(row => row.Marker).All(marker => marker == "=")
        ? "Documents are identical at " + (Mode == DocumentComparisonMode.Line ? "line" : "word") + " granularity. Read-only: no edits are applied."
        : "Mode: " + (Mode == DocumentComparisonMode.Line ? "Line diff" : "Word diff") +
            " · " + ChangedRows + " changed row(s), " + RemovedLines + " removed line(s), " + AddedLines + " added line(s)" +
            (Mode == DocumentComparisonMode.Word ? ", " + ChangedWords + " changed word token(s)" : "") +
            ". Read-only: no edits are applied to either source.";

    /// <summary>Plain Text version of the visible side-by-side table for explicit clipboard copy.</summary>
    internal string CopyText()
    {
        var text = new StringBuilder();
        text.AppendLine("Left: " + LeftLabel);
        text.AppendLine("Right: " + RightLabel);
        text.AppendLine("Mode: " + (Mode == DocumentComparisonMode.Line ? "Line diff" : "Word diff"));
        foreach (var row in Rows)
            text.AppendLine(row.Marker + " L" + (row.LeftLine?.ToString() ?? "-") + " | " + row.Left +
                " || R" + (row.RightLine?.ToString() ?? "-") + " | " + row.Right);
        return text.ToString();
    }
}

/// <summary>Pure read-only line and word comparison for notebook pages or selected local text files.</summary>
internal static class DocumentComparison
{
    /// <summary>Compares two immutable snapshots at line or word granularity without changing either input.</summary>
    /// <param name="left">Left source snapshot.</param>
    /// <param name="right">Right source snapshot.</param>
    /// <param name="mode">Line or word display mode.</param>
    /// <returns>Aligned rows and counts.</returns>
    internal static DocumentComparisonResult Compare(DocumentComparisonSide left, DocumentComparisonSide right, DocumentComparisonMode mode)
    {
        ArgumentNullException.ThrowIfNull(left); ArgumentNullException.ThrowIfNull(right);
        var before = Lines(left.Text); var after = Lines(right.Text);
        // The viewer counts logical lines. A missing terminal newline must not make
        // an otherwise unchanged final row appear in a replacement block.
        static string ComparableText(string[] lines) => lines.Length == 0 ? "" : string.Join('\n', lines) + "\n";
        var edits = NotebookDifference.Compare(ComparableText(before), ComparableText(after));
        var rows = new List<DocumentComparisonRow>();
        int li = 0, ri = 0, added = 0, removed = 0, changedRows = 0, changedWords = 0;
        void Unchanged(int untilLeft, int untilRight)
        {
            while (li < untilLeft && ri < untilRight)
            {
                bool same = string.Equals(before[li], after[ri], StringComparison.Ordinal);
                if (same)
                {
                    rows.Add(new DocumentComparisonRow(li + 1, ri + 1, "=", before[li], after[ri], false));
                    li++; ri++;
                }
                else break;
            }
        }
        foreach (var edit in edits)
        {
            Unchanged(edit.BeforeLine - 1, edit.AfterLine - 1);
            var removedLines = edit.Removed.Select(StripLineEnd).ToArray();
            var addedLines = edit.Added.Select(StripLineEnd).ToArray();
            int pairs = Math.Min(removedLines.Length, addedLines.Length);
            for (int index = 0; index < pairs; index++)
            {
                string leftText = removedLines[index], rightText = addedLines[index];
                if (mode == DocumentComparisonMode.Word)
                {
                    leftText = AnnotateWords(removedLines[index], addedLines[index], out int count);
                    rightText = AnnotateWords(addedLines[index], removedLines[index], out int rightCount);
                    changedWords += count + rightCount;
                }
                rows.Add(new DocumentComparisonRow(li + 1, ri + 1, "~", leftText, rightText, true));
                li++; ri++; changedRows++;
            }
            for (int index = pairs; index < removedLines.Length; index++)
            {
                rows.Add(new DocumentComparisonRow(li + 1, null, "−", removedLines[index], "", true));
                li++; removed++;
            }
            for (int index = pairs; index < addedLines.Length; index++)
            {
                rows.Add(new DocumentComparisonRow(null, ri + 1, "+", "", addedLines[index], true));
                ri++; added++;
            }
        }
        Unchanged(before.Length, after.Length);
        while (li < before.Length)
        {
            rows.Add(new DocumentComparisonRow(li + 1, null, "−", before[li], "", true));
            li++; removed++;
        }
        while (ri < after.Length)
        {
            rows.Add(new DocumentComparisonRow(null, ri + 1, "+", "", after[ri], true));
            ri++; added++;
        }
        return new DocumentComparisonResult(mode, rows.ToArray(), added, removed, changedRows, changedWords, left.Label, right.Label);
    }

    /// <summary>Splits logical lines without adding a synthetic trailing empty line.</summary>
    /// <param name="text">Source text.</param>
    /// <returns>Logical lines without line terminators.</returns>
    internal static string[] Lines(string text)
    {
        if (text.Length == 0) return Array.Empty<string>();
        var rows = new List<string>();
        int start = 0;
        for (int index = 0; index < text.Length; index++)
        {
            if (text[index] is not ('\r' or '\n')) continue;
            rows.Add(text[start..index]);
            if (text[index] == '\r' && index + 1 < text.Length && text[index + 1] == '\n') index++;
            start = index + 1;
        }
        if (start < text.Length) rows.Add(text[start..]);
        return rows.ToArray();
    }

    private static string StripLineEnd(string line) => line.TrimEnd('\r', '\n');

    private static string[] Tokens(string value) =>
        System.Text.RegularExpressions.Regex.Matches(value, @"[\p{L}\p{N}_']+|[^\p{L}\p{N}_']+|\s+")
            .Select(match => match.Value).ToArray();

    private static string AnnotateWords(string own, string other, out int changed)
    {
        var a = Tokens(own); var b = Tokens(other);
        int[,] table = new int[a.Length + 1, b.Length + 1];
        for (int i = a.Length - 1; i >= 0; i--)
            for (int j = b.Length - 1; j >= 0; j--)
                table[i, j] = a[i] == b[j] ? table[i + 1, j + 1] + 1 : Math.Max(table[i + 1, j], table[i, j + 1]);
        var text = new StringBuilder();
        changed = 0;
        int x = 0, y = 0;
        while (x < a.Length)
        {
            if (y < b.Length && a[x] == b[y])
            {
                text.Append(a[x]); x++; y++;
            }
            else if (y < b.Length && table[x + 1, y] >= table[x, y + 1])
            {
                AppendChanged(text, a[x], other: false); x++; changed++;
            }
            else if (y < b.Length)
            {
                y++;
            }
            else
            {
                AppendChanged(text, a[x], other: false); x++; changed++;
            }
        }
        return text.ToString();
    }

    private static void AppendChanged(StringBuilder text, string token, bool other)
    {
        if (string.IsNullOrWhiteSpace(token)) { text.Append(token); return; }
        text.Append(other ? "{+" : "[-").Append(token).Append(other ? "+}" : "-]");
    }
}
