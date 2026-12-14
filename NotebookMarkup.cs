namespace Lockdown_and_Focus;

/// <summary>Pure formatting and pipe-table helpers shared by the notebook editor and renderer.</summary>
internal static class NotebookMarkup
{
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
