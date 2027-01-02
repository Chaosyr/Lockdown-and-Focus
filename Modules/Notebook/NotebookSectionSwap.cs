namespace Lockdown_and_Focus.Notebook;

/// <summary>Result of swapping one exact heading section from each of two different notebook pages.</summary>
/// <param name="Source">Source page with its selected section replaced by the target section Markdown.</param>
/// <param name="Target">Target page with its selected section replaced by the source section Markdown.</param>
/// <param name="SourceSection">Exact selected heading section from the source page.</param>
/// <param name="TargetSection">Exact selected heading section from the target page.</param>
internal sealed record NotebookSectionSwapResult(NotebookPage Source, NotebookPage Target,
    NotebookSection SourceSection, NotebookSection TargetSection);

/// <summary>Pure validation, swapped text and summary for exchanging one heading section between two notebook pages.</summary>
internal static class NotebookSectionSwap
{
    /// <summary>Swaps one exact heading section from the source page with one exact heading section from a different target page.</summary>
    /// <param name="source">Current source page containing the selected source heading section.</param>
    /// <param name="sourceSection">Exact heading section selected from the source page.</param>
    /// <param name="target">Different target page containing the selected target heading section.</param>
    /// <param name="targetSection">Exact heading section selected from the target page.</param>
    /// <returns>Both updated pages; the original page objects stay unchanged.</returns>
    internal static NotebookSectionSwapResult Swap(NotebookPage source, NotebookSection? sourceSection,
        NotebookPage target, NotebookSection? targetSection)
    {
        if (source is null || !source.IsValid)
            throw new ArgumentException("A valid source notebook page is required.", nameof(source));
        if (target is null || !target.IsValid)
            throw new ArgumentException("A valid target notebook page is required.", nameof(target));
        if (source.Id == target.Id)
            throw new ArgumentException("The target page must be different from the source page.", nameof(target));
        if (!NotebookSectionExtract.BelongsTo(source, sourceSection))
            throw new ArgumentException("The selected source heading section no longer matches the source page.", nameof(sourceSection));
        if (!NotebookSectionExtract.BelongsTo(target, targetSection))
            throw new ArgumentException("The selected target heading section no longer matches the target page.", nameof(targetSection));
        return new NotebookSectionSwapResult(
            source with { Text = SourceText(source, sourceSection, targetSection) },
            target with { Text = TargetText(target, targetSection, sourceSection) },
            sourceSection!, targetSection!);
    }

    /// <summary>Builds source page text with only the selected source section replaced by the exact target section Markdown.</summary>
    /// <param name="source">Source page whose other characters stay in their original order.</param>
    /// <param name="sourceSection">Exact heading section of the source page to replace.</param>
    /// <param name="replacement">Exact heading section from the target page to place at that range.</param>
    /// <returns>Source page text with the one selected section exchanged.</returns>
    internal static string SourceText(NotebookPage source, NotebookSection? sourceSection, NotebookSection? replacement)
    {
        if (source is null || !source.IsValid)
            throw new ArgumentException("A valid source notebook page is required.", nameof(source));
        if (!NotebookSectionExtract.BelongsTo(source, sourceSection))
            throw new ArgumentException("The selected source heading section no longer matches the source page.", nameof(sourceSection));
        return ReplaceSection(source.Text ?? "", sourceSection!, replacement, "source");
    }

    /// <summary>Builds target page text with only the selected target section replaced by the exact source section Markdown.</summary>
    /// <param name="target">Target page whose other characters stay in their original order.</param>
    /// <param name="targetSection">Exact heading section of the target page to replace.</param>
    /// <param name="replacement">Exact heading section from the source page to place at that range.</param>
    /// <returns>Target page text with the one selected section exchanged.</returns>
    internal static string TargetText(NotebookPage target, NotebookSection? targetSection, NotebookSection? replacement)
    {
        if (target is null || !target.IsValid)
            throw new ArgumentException("A valid target notebook page is required.", nameof(target));
        if (!NotebookSectionExtract.BelongsTo(target, targetSection))
            throw new ArgumentException("The selected target heading section no longer matches the target page.", nameof(targetSection));
        return ReplaceSection(target.Text ?? "", targetSection!, replacement, "target");
    }

    /// <summary>Describes both expected page changes for the swap preview and action label.</summary>
    /// <param name="source">Source page, or null before a choice exists.</param>
    /// <param name="sourceSection">Selected source heading section, or null.</param>
    /// <param name="target">Target page, or null.</param>
    /// <param name="targetSection">Selected target heading section, or null.</param>
    /// <returns>Plain summary of both page sizes, swapped headings and preserved remaining text.</returns>
    internal static string Summary(NotebookPage? source, NotebookSection? sourceSection,
        NotebookPage? target, NotebookSection? targetSection)
    {
        if (source is null || sourceSection is null || target is null || targetSection is null)
            return "Select one source heading section, one different target page and one target heading section to preview the swap.";
        NotebookSectionSwapResult result;
        try
        {
            result = Swap(source, sourceSection, target, targetSection);
        }
        catch (ArgumentException)
        {
            return "The selected source section or target section is not valid for swapping. Choose another target section and reopen the dialog if needed.";
        }
        long sourceBefore = (source.Text ?? "").Length;
        long targetBefore = (target.Text ?? "").Length;
        return $"Swap '{sourceSection.Heading}' on '{source.Title}' ({sourceBefore:N0} → {result.Source.Text.Length:N0} source characters) " +
            $"with '{targetSection.Heading}' on '{target.Title}' ({targetBefore:N0} → {result.Target.Text.Length:N0} source characters) · " +
            "remaining source and target characters stay in order · both changed pages save a revision";
    }

    private static string ReplaceSection(string text, NotebookSection section, NotebookSection? replacement, string role)
    {
        if (section is null || !section.IsValid)
            throw new ArgumentException($"Select a valid {role} heading section to swap.", nameof(section));
        if (replacement is null || !replacement.IsValid)
            throw new ArgumentException("Select a valid heading section from the other page to swap in.", nameof(replacement));
        int start = BoundaryOffset(text, section.StartLine);
        int end = BoundaryOffset(text, section.EndLine);
        string prefix = text[..start];
        string suffix = text[end..];
        string block = replacement.Markdown;
        if (suffix.Length > 0 && !block.EndsWith('\n') && !suffix.StartsWith('\n') && !suffix.StartsWith('\r'))
            block += "\n\n";
        return prefix + block + suffix;
    }

    private static int BoundaryOffset(string source, int lineIndex)
    {
        if (lineIndex <= 0)
            return 0;
        int line = 0;
        int position = 0;
        while (line < lineIndex && position < source.Length)
        {
            while (position < source.Length && source[position] is not ('\r' or '\n'))
                position++;
            if (position < source.Length)
            {
                if (source[position] == '\r' && position + 1 < source.Length && source[position + 1] == '\n')
                    position += 2;
                else
                    position++;
            }
            line++;
        }
        return position;
    }
}
