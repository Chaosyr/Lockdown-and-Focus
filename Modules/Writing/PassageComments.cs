using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Research;
using System.Text;

namespace Lockdown_and_Focus.Writing;

/// <summary>Private reader note attached to a stable notebook passage without changing page source.</summary>
/// <param name="Id">Stable comment identity within the task.</param>
/// <param name="PageId">Notebook page identity, including Guid.Empty for the original Notes page.</param>
/// <param name="Anchor">Optional normalized heading slug used as a fallback locator.</param>
/// <param name="Excerpt">Exact saved excerpt used as the primary locator; may be blank when only an anchor is kept.</param>
/// <param name="Note">User-authored private comment text.</param>
/// <param name="Resolved">Whether the reader marked this comment resolved; reopening is always allowed.</param>
/// <param name="CreatedAt">Local capture time shown for review only.</param>
internal sealed record PassageComment(
    Guid Id,
    Guid PageId,
    string Anchor,
    string Excerpt,
    string Note,
    bool Resolved,
    DateTimeOffset CreatedAt)
{
    /// <summary>Whether the comment has a fresh identity, valid locator, trimmed note and non-empty excerpt semantics.</summary>
    internal bool IsValid => Id != Guid.Empty && Anchor is not null && Anchor == Anchor.Trim() &&
        Excerpt is not null && (Excerpt.Length == 0 || !string.IsNullOrWhiteSpace(Excerpt)) &&
        Note is not null && Note.Length > 0 && Note == Note.Trim() &&
        (Anchor.Length > 0 || Excerpt.Length > 0);

    /// <summary>Short list label showing state and the beginning of the private note.</summary>
    public string ListLabel => (Resolved ? "Resolved · " : "Open · ") + (Note.Length <= 60 ? Note : Note[..60] + "…");

    /// <summary>Shared passage reference used for verified notebook navigation.</summary>
    internal ResearchPassageLink Passage => new(PageId, Anchor, Excerpt);
}

/// <summary>Read-only geometry for one margin marker on the active notebook page.</summary>
/// <param name="Id">Comment identity used by the marker action.</param>
/// <param name="Line">Zero-based source line from the current verified locator, or zero when stale.</param>
/// <param name="Resolved">Whether the comment is marked resolved.</param>
/// <param name="Stale">Whether a saved page, heading or excerpt locator is missing from the current page.</param>
/// <param name="Label">Accessible marker description.</param>
internal sealed record PassageCommentMarker(Guid Id, int Line, bool Resolved, bool Stale, string Label)
{
    /// <summary>Single-character marker glyph; resolved comments use a check.</summary>
    public string Glyph => Resolved ? "✓" : "●";
}

/// <summary>Pure creation, editing, filtering, locator evaluation and export helpers for passage comments.</summary>
internal static class PassageComments
{
    /// <summary>Filter value that keeps open and resolved comments.</summary>
    internal const string All = "All";

    /// <summary>Filter value that keeps unresolved comments.</summary>
    internal const string Open = "Open";

    /// <summary>Filter value that keeps resolved comments.</summary>
    internal const string Resolved = "Resolved";

    /// <summary>Ordered filter choices for the review pane.</summary>
    internal static readonly string[] Filters = { All, Open, Resolved };

    /// <summary>Creates a validated private passage comment with a normalized optional heading anchor.</summary>
    /// <param name="id">Fresh stable comment identity.</param>
    /// <param name="pageId">Notebook page identity.</param>
    /// <param name="anchor">Optional heading text or slug; blank is allowed when an excerpt exists.</param>
    /// <param name="excerpt">Exact selected notebook text; may be blank only when a heading anchor exists.</param>
    /// <param name="note">Private note text; outer whitespace is trimmed.</param>
    /// <param name="createdAt">Local capture time.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Validated comment, or null with an explanation.</returns>
    internal static PassageComment? Create(Guid id, Guid pageId, string? anchor, string? excerpt, string? note,
        DateTimeOffset createdAt, out string error)
    {
        error = "";
        var link = ResearchPassages.CreateLink(pageId, anchor, excerpt, out string linkError);
        if (link is null)
        {
            error = linkError;
            return null;
        }
        string noteText = (note ?? "").Trim();
        if (noteText.Length == 0)
        {
            error = "Enter a private note for this passage.";
            return null;
        }
        var comment = new PassageComment(id, pageId, link.Anchor, link.Excerpt, noteText, false, createdAt);
        if (!comment.IsValid)
        {
            error = "Check the notebook page, passage locator and comment text.";
            return null;
        }
        return comment;
    }

    /// <summary>Edits only the private note while preserving the passage locator, identity and resolved state.</summary>
    /// <param name="original">Existing valid comment.</param>
    /// <param name="note">Replacement private note text; outer whitespace is trimmed.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated comment, or null with an explanation.</returns>
    internal static PassageComment? Edit(PassageComment? original, string? note, out string error)
    {
        error = "";
        if (original is null || !original.IsValid)
        {
            error = "The passage comment is invalid. Reopen the review pane.";
            return null;
        }
        string noteText = (note ?? "").Trim();
        if (noteText.Length == 0)
        {
            error = "Enter a private note for this passage.";
            return null;
        }
        return original with { Note = noteText };
    }

    /// <summary>Marks a comment resolved or reopens it without discarding its note or locator.</summary>
    /// <param name="comment">Valid comment to change.</param>
    /// <param name="resolved">Requested resolved state.</param>
    /// <returns>Independent comment with the requested state; invalid input is returned unchanged.</returns>
    internal static PassageComment SetResolved(PassageComment comment, bool resolved) =>
        comment.IsValid ? comment with { Resolved = resolved } : comment;

    /// <summary>Filters comments by literal search terms and resolved state without altering stored records.</summary>
    /// <param name="comments">Saved comments.</param>
    /// <param name="search">Whitespace-separated literal terms matched case-insensitively.</param>
    /// <param name="status">All, Open or Resolved; unknown values behave as All.</param>
    /// <returns>Matching comments in their original order.</returns>
    internal static PassageComment[] Filter(PassageComment[]? comments, string? search, string? status)
    {
        string[] terms = (search ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        bool useStatus = status is Resolved or Open;
        bool wantResolved = status == Resolved;
        return (comments ?? Array.Empty<PassageComment>()).Where(comment =>
        {
            if (!comment.IsValid) return false;
            if (useStatus && comment.Resolved != wantResolved) return false;
            if (terms.Length == 0) return true;
            string haystack = comment.Note + "\n" + comment.Excerpt + "\n" + comment.Anchor;
            return terms.All(term => haystack.Contains(term, StringComparison.OrdinalIgnoreCase));
        }).ToArray();
    }

    /// <summary>Counts comments, unresolved comments and resolved comments without evaluating stale locators.</summary>
    /// <param name="comments">Saved comments.</param>
    /// <returns>Readable summary counts for the review pane and margin.</returns>
    internal static string Summary(PassageComment[]? comments)
    {
        var valid = (comments ?? Array.Empty<PassageComment>()).Where(comment => comment.IsValid).ToArray();
        int resolved = valid.Count(comment => comment.Resolved);
        return $"{valid.Length} comment{(valid.Length == 1 ? "" : "s")} · {valid.Length - resolved} open · {resolved} resolved";
    }

    /// <summary>Resolves the saved locator against the current notebook pages using shared passage rules.</summary>
    /// <param name="comment">Comment whose passage should be resolved.</param>
    /// <param name="pages">Current notebook pages.</param>
    /// <returns>Resolution details including any missing page, heading or excerpt.</returns>
    internal static ResearchPassageLocation Locate(PassageComment comment, IEnumerable<NotebookPage>? pages) =>
        ResearchPassages.Locate(comment.Passage, pages);

    /// <summary>Detects a stale saved page, heading anchor or exact excerpt locator.</summary>
    /// <param name="comment">Saved comment.</param>
    /// <param name="location">Current locator resolution result.</param>
    /// <returns>True when a saved locator is missing; a verified fallback may still allow navigation.</returns>
    internal static bool IsStale(PassageComment comment, ResearchPassageLocation location)
    {
        if (!location.PageFound) return true;
        if (comment.Anchor.Length > 0 && !location.AnchorFound) return true;
        if (comment.Excerpt.Length > 0 && !location.ExcerptFound) return true;
        return false;
    }

    /// <summary>Builds ordered margin markers for one notebook page without opening or changing any page.</summary>
    /// <param name="comments">Saved comments across the task.</param>
    /// <param name="pages">Current notebook pages.</param>
    /// <param name="pageId">Notebook page shown in the primary editor.</param>
    /// <returns>Markers sorted by resolved source line and identity.</returns>
    internal static PassageCommentMarker[] Markers(PassageComment[]? comments, IEnumerable<NotebookPage>? pages, Guid pageId)
    {
        var pageArray = pages?.ToArray() ?? Array.Empty<NotebookPage>();
        var markers = new List<PassageCommentMarker>();
        foreach (var comment in (comments ?? Array.Empty<PassageComment>()).Where(item => item.IsValid && item.PageId == pageId))
        {
            var location = Locate(comment, pageArray);
            bool stale = IsStale(comment, location);
            string state = comment.Resolved ? "Resolved" : "Open";
            string detail = stale ? " · stale anchor" : "";
            string label = $"{state} passage comment{detail} · {comment.ListLabel}";
            markers.Add(new(comment.Id, location.Verified ? location.Line : 0, comment.Resolved, stale, label));
        }
        return markers.OrderBy(marker => marker.Line).ThenBy(marker => marker.Id).ToArray();
    }

    /// <summary>Formats private comments for an explicitly requested export without modifying page Markdown.</summary>
    /// <param name="comments">Saved comments.</param>
    /// <param name="pages">Current notebook pages for titles and stale detection.</param>
    /// <param name="pageId">Page whose comments should be included.</param>
    /// <param name="includeResolved">Whether resolved comments are included.</param>
    /// <returns>Markdown comment appendix, or empty when no matching comments exist.</returns>
    internal static string ExportMarkdown(PassageComment[]? comments, IEnumerable<NotebookPage>? pages,
        Guid pageId, bool includeResolved)
    {
        var pageArray = pages?.ToArray() ?? Array.Empty<NotebookPage>();
        var page = pageArray.FirstOrDefault(item => item.Id == pageId);
        string title = page?.Title ?? "Missing page";
        var selected = (comments ?? Array.Empty<PassageComment>())
            .Where(comment => comment.IsValid && comment.PageId == pageId && (includeResolved || !comment.Resolved))
            .Select(comment => (Comment: comment, Location: Locate(comment, pageArray)))
            .OrderBy(item => item.Location.Verified ? item.Location.Line : int.MaxValue)
            .ThenBy(item => item.Comment.CreatedAt)
            .ToArray();
        if (selected.Length == 0) return "";
        var builder = new StringBuilder();
        builder.Append("### ").Append(title).AppendLine();
        foreach (var (comment, location) in selected)
        {
            bool stale = IsStale(comment, location);
            builder.Append("- ").Append(comment.Resolved ? "[Resolved]" : "[Open]");
            if (stale) builder.Append(" [Stale anchor: ").Append(location.Message).Append(']');
            builder.Append(" Note: ").AppendLine(comment.Note.ReplaceLineEndings(" "));
            if (comment.Excerpt.Length > 0)
            {
                foreach (string line in comment.Excerpt.ReplaceLineEndings("\n").Split('\n'))
                    builder.Append("  > ").AppendLine(line);
            }
            if (comment.Anchor.Length > 0)
                builder.Append("  Heading anchor: ").AppendLine(comment.Anchor);
        }
        builder.AppendLine();
        return builder.ToString();
    }

    /// <summary>Compares every persisted comment field for stale-write detection.</summary>
    /// <param name="left">Stored comment.</param>
    /// <param name="right">Candidate comment.</param>
    /// <returns>True when all fields are equal.</returns>
    internal static bool SameComment(PassageComment left, PassageComment right) =>
        left.Id == right.Id && left.PageId == right.PageId && left.Anchor == right.Anchor &&
        left.Excerpt == right.Excerpt && left.Note == right.Note && left.Resolved == right.Resolved &&
        left.CreatedAt == right.CreatedAt;

    /// <summary>Compares two comment collections in stored order.</summary>
    /// <param name="left">Stored collection.</param>
    /// <param name="right">Candidate collection.</param>
    /// <returns>True when every record and its position match.</returns>
    internal static bool SameDeck(PassageComment[]? left, PassageComment[]? right) =>
        left is not null && right is not null && left.Length == right.Length &&
        left.Select((comment, index) => SameComment(comment, right[index])).All(value => value);

    /// <summary>Validates every comment and requires unique stable identities.</summary>
    /// <param name="comments">Candidate persisted collection.</param>
    /// <returns>True for a complete, valid collection with distinct identities.</returns>
    internal static bool ValidDeck(PassageComment[]? comments) =>
        comments is not null && comments.All(comment => comment is { IsValid: true }) &&
        comments.Select(comment => comment.Id).Distinct().Count() == comments.Length;
}
