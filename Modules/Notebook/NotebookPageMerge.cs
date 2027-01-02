namespace Lockdown_and_Focus.Notebook;

/// <summary>Explicit request to create one new notebook page from multiple existing pages.</summary>
/// <param name="Title">Title for the new page; source pages retain their own titles.</param>
/// <param name="Sources">Source pages in the requested merged order.</param>
/// <param name="IncludeHeadings">Whether each block starts with a level-two heading for its source title.</param>
/// <param name="IncludeRules">Whether merged blocks are separated by a Markdown horizontal rule.</param>
internal sealed record NotebookMergeRequest(string Title, NotebookPage[] Sources, bool IncludeHeadings, bool IncludeRules);

/// <summary>Pure validation, preview and page creation for non-destructive notebook page merging.</summary>
internal static class NotebookPageMerge
{
    /// <summary>Validates the request, source distinctness and current page list without changing any page.</summary>
    /// <param name="request">Merge request to validate.</param>
    /// <param name="existing">Current task pages used to verify identities and validity.</param>
    /// <returns>True when the request has a title, at least two valid distinct sources and valid existing pages.</returns>
    internal static bool Valid(NotebookMergeRequest? request, IReadOnlyList<NotebookPage>? existing)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Title) || request.Sources is null ||
            request.Sources.Length < 2 || existing is null)
            return false;
        if (!existing.All(page => page is not null && page.IsValid))
            return false;
        if (!request.Sources.All(page => page is not null && page.IsValid))
            return false;
        return request.Sources.Select(page => page.Id).Distinct().Count() == request.Sources.Length;
    }

    /// <summary>Builds exact merged Markdown while preserving every source page text verbatim.</summary>
    /// <param name="sources">Source pages in merge order.</param>
    /// <param name="includeHeadings">Whether each block starts with a heading for the source title.</param>
    /// <param name="includeRules">Whether a horizontal rule separates successive source blocks.</param>
    /// <returns>Merged Markdown text with no source characters removed or rewritten.</returns>
    internal static string Build(IEnumerable<NotebookPage> sources, bool includeHeadings, bool includeRules)
    {
        ArgumentNullException.ThrowIfNull(sources);
        var blocks = sources.Select(page =>
        {
            if (page is null || !page.IsValid)
                throw new ArgumentException("Every merge source must be a valid notebook page.", nameof(sources));
            string text = page.Text ?? "";
            return includeHeadings
                ? "## " + HeadingTitle(page.Title) + "\n\n" + text
                : text;
        }).ToArray();
        return string.Join(includeRules ? "\n\n---\n\n" : "\n\n", blocks);
    }

    /// <summary>Creates a new independent page with fresh identity while preserving all source pages.</summary>
    /// <param name="request">Validated merge request.</param>
    /// <param name="existing">Current task pages used to allocate a non-colliding identity.</param>
    /// <returns>A new page with the trimmed requested title and exact merged Markdown.</returns>
    internal static NotebookPage CreatePage(NotebookMergeRequest request, IReadOnlyList<NotebookPage> existing)
    {
        if (!Valid(request, existing))
            throw new ArgumentException("A valid merge request and current page list are required.", nameof(request));
        Guid id;
        do { id = Guid.NewGuid(); }
        while (id == Guid.Empty || existing.Any(page => page.Id == id) || request.Sources.Any(page => page.Id == id));
        return new NotebookPage(id, request.Title.Trim(), Build(request.Sources, request.IncludeHeadings, request.IncludeRules));
    }

    /// <summary>Reports whether another page already uses a title ignoring surrounding whitespace and case.</summary>
    /// <param name="title">Candidate title.</param>
    /// <param name="existing">Current pages to inspect.</param>
    /// <returns>True when a page already uses the same title; duplicates remain allowed but are warned about.</returns>
    internal static bool TitleExists(string title, IReadOnlyList<NotebookPage>? existing) =>
        existing is not null && existing.Any(page =>
            string.Equals((page.Title ?? "").Trim(), (title ?? "").Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Describes the selected source count and exact source size for the preview header.</summary>
    /// <param name="selected">Checked source pages in merge order.</param>
    /// <returns>Plain count summary; zero or one selected page reports the remaining requirement.</returns>
    internal static string CountLabel(IReadOnlyList<NotebookPage>? selected)
    {
        int count = selected?.Count ?? 0;
        if (count < 2)
            return count + " selected · choose at least two pages in list order";
        long characters = selected!.Sum(page => (long)(page.Text?.Length ?? 0));
        return count + " source page(s) · " + characters.ToString("N0") + " source character(s) · originals stay unchanged";
    }

    private static string HeadingTitle(string title) =>
        string.Join(" ", (title ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)).Trim();
}
