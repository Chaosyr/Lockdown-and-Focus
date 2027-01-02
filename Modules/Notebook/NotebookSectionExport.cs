namespace Lockdown_and_Focus.Notebook;

/// <summary>Pure validation, filename suggestion and exact output for heading section export.</summary>
internal static class NotebookSectionExport
{
    /// <summary>Returns the exact section Markdown only while it still belongs to the supplied page.</summary>
    /// <param name="source">Current source page containing the selected section.</param>
    /// <param name="section">Selected heading section.</param>
    /// <returns>Exact section source, unchanged and without adding a trailing newline.</returns>
    internal static string OutputText(NotebookPage source, NotebookSection? section)
    {
        if (source is null || !source.IsValid)
            throw new ArgumentException("A valid source notebook page is required.", nameof(source));
        if (!NotebookSectionExtract.BelongsTo(source, section))
            throw new ArgumentException("The selected heading section no longer matches the source page.", nameof(section));
        return section!.Markdown;
    }

    /// <summary>Suggests a safe Markdown filename for a page section without changing page or section text.</summary>
    /// <param name="source">Source page whose title starts the suggestion.</param>
    /// <param name="section">Selected section whose heading completes the suggestion.</param>
    /// <returns>A trimmed filename ending in .md with invalid filesystem characters replaced by spaces.</returns>
    internal static string SuggestedFileName(NotebookPage source, NotebookSection? section)
    {
        string pageTitle = CleanPart(source?.Title);
        string heading = CleanPart(section?.Heading ?? section?.Markdown);
        string combined = (pageTitle + " - " + heading).Trim(' ', '-');
        if (combined.Length == 0)
            combined = "notebook-section";
        if (combined.Length > 140)
            combined = combined[..140].TrimEnd(' ', '-', '.');
        if (combined.Length == 0)
            combined = "notebook-section";
        return combined + ".md";
    }

    /// <summary>Determines whether a proposed filename is a usable local Markdown filename.</summary>
    /// <param name="fileName">Candidate filename from a save picker or test.</param>
    /// <returns>True for a non-empty .md filename with no directory separators or invalid characters.</returns>
    internal static bool ValidFileName(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) && fileName == fileName.Trim() &&
        fileName.EndsWith(".md", StringComparison.OrdinalIgnoreCase) &&
        !fileName.Any(character => char.IsControl(character) || "\\/:*?\"<>|".Contains(character)) &&
        fileName is not "." and not "..";

    /// <summary>Describes the source page and exact selected section for the export preview header.</summary>
    /// <param name="source">Source page title context.</param>
    /// <param name="section">Selected heading section, or null.</param>
    /// <returns>Plain summary with source title, heading level, line range and character count.</returns>
    internal static string Summary(NotebookPage? source, NotebookSection? section) =>
        section is null
            ? "Select a heading section to preview the exact Markdown to export."
            : $"From '{source?.Title ?? "Notebook"}' · level {section.Level} heading '{section.Heading}' · lines {section.StartLine + 1}-{section.EndLine} · {section.Markdown.Length:N0} source characters";

    private static string CleanPart(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";
        var builder = new System.Text.StringBuilder(value.Length);
        bool pendingSpace = false;
        foreach (char character in value.Trim())
        {
            if (char.IsControl(character) || char.IsWhiteSpace(character) || "\\/:*?\"<>|".Contains(character))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }
            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }
            builder.Append(character);
        }
        return builder.ToString().Trim(' ', '.');
    }
}
