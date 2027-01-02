namespace Lockdown_and_Focus.Notebook;

/// <summary>One uninterrupted replacement between matching lines, in original source order.</summary>
/// <param name="BeforeLine">One-based original insertion point.</param>
/// <param name="AfterLine">One-based target insertion point.</param>
/// <param name="Removed">Original lines including terminators.</param>
/// <param name="Added">Target lines including terminators.</param>
internal sealed record NotebookDifference(int BeforeLine, int AfterLine, string[] Removed, string[] Added)
{
    /// <summary>Marks the actual terminators without modifying either snapshot.</summary>
    /// <param name="line">One complete source line.</param>
    /// <returns>Visible end-of-line notation for the comparison only.</returns>
    private static string Display(string line) => line.TrimEnd('\r', '\n') +
        (line.EndsWith("\r\n", StringComparison.Ordinal) ? " ⟨CRLF⟩" :
            line.EndsWith('\n') ? " ⟨LF⟩" : line.EndsWith('\r') ? " ⟨CR⟩" : " ⟨EOF⟩");

    /// <summary>Readable deletion and insertion groups with independent source coordinates.</summary>
    internal string Preview => $"From line {BeforeLine}  →  To line {AfterLine}\r\n" +
        string.Join("\r\n", Removed.Select(line => "− " + Display(line)).Concat(Added.Select(line => "+ " + Display(line))));

    /// <summary>Splits without normalizing mixed newlines or synthesizing a trailing blank row.</summary>
    /// <param name="text">Exact page source.</param>
    /// <returns>Ordered slices whose concatenation equals the input.</returns>
    private static string[] Lines(string text)
    {
        var rows = new List<string>();
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] is not ('\r' or '\n')) continue;
            if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
            rows.Add(text[start..(i + 1)]);
            start = i + 1;
        }
        if (start < text.Length) rows.Add(text[start..]);
        return rows.ToArray();
    }

    /// <summary>Greedily aligns forward exact lines using queues instead of a quadratic manuscript matrix.</summary>
    /// <param name="before">Baseline source.</param>
    /// <param name="after">Proposed source.</param>
    /// <returns>Ordered edits. Repeated lines can admit other equally valid alignments.</returns>
    internal static NotebookDifference[] Compare(string before, string after)
    {
        if (before == after) return Array.Empty<NotebookDifference>();
        var a = Lines(before);
        var b = Lines(after);
        var positions = new Dictionary<string, Queue<int>>(StringComparer.Ordinal);
        for (int i = 0; i < b.Length; i++)
        {
            if (!positions.TryGetValue(b[i], out var queue))
                positions[b[i]] = queue = new Queue<int>();
            queue.Enqueue(i);
        }
        var edits = new List<NotebookDifference>();
        int left = 0, right = 0;
        for (int i = 0; i < a.Length; i++)
        {
            if (!positions.TryGetValue(a[i], out var queue)) continue;
            while (queue.Count > 0 && queue.Peek() < right) queue.Dequeue();
            if (!queue.TryDequeue(out int j)) continue;
            if (i > left || j > right)
                edits.Add(new(left + 1, right + 1, a[left..i], b[right..j]));
            left = i + 1;
            right = j + 1;
        }
        if (left < a.Length || right < b.Length)
            edits.Add(new(left + 1, right + 1, a[left..], b[right..]));
        return edits.ToArray();
    }
}
