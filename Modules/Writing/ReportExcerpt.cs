namespace Lockdown_and_Focus.Writing;

/// <summary>Read-only report projection. Literal filters do not execute regular expressions.</summary>
/// <param name="First">One-based first source line.</param>
/// <param name="Last">Inclusive last source line.</param>
/// <param name="Include">Optional substring to locate.</param>
/// <param name="Exclude">Optional substring to omit even inside context.</param>
/// <param name="Context">Surrounding source lines.</param>
/// <param name="Mask">One literal per line to replace in the preview.</param>
/// <param name="Exact">Case sensitivity for inclusion and exclusion only.</param>
/// <param name="Nonblank">Omit blank lines.</param>
/// <param name="Unique">Keep the first copy of repeated visible text.</param>
/// <param name="Trim">Strip trailing whitespace.</param>
/// <param name="Number">Include original line positions.</param>
/// <param name="Reverse">Show recent log lines first.</param>
/// <param name="Format">Plain text, Markdown quotation or indented code.</param>
internal sealed record ReportExcerpt(int First, int Last, string Include, string Exclude, int Context, string Mask,
    bool Exact, bool Nonblank, bool Unique, bool Trim, bool Number, bool Reverse, int Format)
{
    /// <summary>Combines overlapping context before applying exclusions and masking.</summary>
    /// <param name="lines">Original logical lines.</param>
    /// <returns>Exact preview and retained count.</returns>
    internal (string Text, int Count) Render(string[] lines)
    {
        if (First < 1 || Last > lines.Length || First > Last || Context < 0 || Format is < 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(First));
        var comparison = Exact ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var masks = Mask.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(value => value.Length).ToArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<string>();
        int next = First - 1;
        for (int i = next; i < Last; i++)
        {
            if (!lines[i].Contains(Include, comparison)) continue;
            int end = (int)Math.Min(Last - 1, (long)i + Context);
            for (int j = Math.Max(next, i - Context); j <= end; j++)
            {
                string line = lines[j];
                if (Exclude.Length > 0 && line.Contains(Exclude, comparison) || Nonblank && string.IsNullOrWhiteSpace(line)) continue;
                foreach (string mask in masks) line = line.Replace(mask, "[…]", StringComparison.OrdinalIgnoreCase);
                if (Trim) line = line.TrimEnd();
                if (Unique && !seen.Add(line)) continue;
                string prefix = Format switch { 1 => "> ", 2 => "    ", _ => "" };
                result.Add(prefix + (Number ? $"{j + 1} | " : "") + line);
            }
            next = end + 1;
        }
        if (Reverse) result.Reverse();
        return (string.Join(Environment.NewLine, result), result.Count);
    }
}
