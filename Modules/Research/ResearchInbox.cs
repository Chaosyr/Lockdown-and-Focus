using System.Globalization;
using System.Text;

namespace Lockdown_and_Focus.Research;

/// <summary>Pure rules for the task-local research capture inbox and its inert source text.</summary>
/// <remarks>
/// The inbox stages links and excerpts only after an explicit user action. It never monitors or polls the clipboard,
/// never fetches a link, never inspects files and never edits notebook pages. Captured source text stays in the queue
/// until the user merges it into a chosen notebook page or explicitly dismisses the queue entry.
/// </remarks>
internal static class ResearchInbox
{
    /// <summary>Kind label for an explicitly captured link reference.</summary>
    internal const string LinkKind = "Link";
    /// <summary>Kind label for an explicitly captured excerpt or note passage.</summary>
    internal const string ExcerptKind = "Excerpt";
    /// <summary>Filter label that keeps every capture kind visible.</summary>
    internal const string AllKinds = "All kinds";

    /// <summary>Ordered capture-kind filter choices shown in the inbox dialog.</summary>
    internal static readonly string[] KindFilters = { AllKinds, LinkKind, ExcerptKind };

    /// <summary>Ordered canonical capture kinds accepted by creation and editing.</summary>
    internal static readonly string[] Kinds = { LinkKind, ExcerptKind };

    /// <summary>Normalizes a capture-kind label or common alias to a canonical kind.</summary>
    /// <param name="value">Entered or stored capture-kind text.</param>
    /// <returns>Canonical kind label, or an empty string when the value is not supported.</returns>
    internal static string NormalizeKind(string? value) => (value ?? "").Trim().ToLowerInvariant() switch
    {
        "link" or "url" or "link reference" => LinkKind,
        "excerpt" or "quote" or "passage" or "note" => ExcerptKind,
        _ => ""
    };

    /// <summary>Checks whether a stored capture kind is one of the exact canonical values.</summary>
    /// <param name="value">Stored kind text.</param>
    /// <returns>True only for the exact Link or Excerpt labels.</returns>
    internal static bool ValidKind(string? value) => value is LinkKind or ExcerptKind;

    /// <summary>Creates and validates a new staged capture with a caller-supplied stable identity and timestamp.</summary>
    /// <param name="id">Non-empty stable queue item identity.</param>
    /// <param name="kind">Link or Excerpt kind label or alias.</param>
    /// <param name="title">Required display title; surrounding whitespace is trimmed.</param>
    /// <param name="source">Link target or optional source label; surrounding whitespace is trimmed and control characters are rejected.</param>
    /// <param name="body">Optional link note or required excerpt text; preserved exactly without an authored length ceiling.</param>
    /// <param name="capturedAt">Capture timestamp recorded in local time or with an explicit offset.</param>
    /// <param name="sourcePageId">Optional stable notebook page identity when captured from the active notebook.</param>
    /// <param name="error">Empty on success, or an actionable validation message.</param>
    /// <returns>The validated capture item, or null when validation fails.</returns>
    internal static ResearchInboxItem? Create(Guid id, string? kind, string? title, string? source, string? body,
        DateTimeOffset capturedAt, Guid? sourcePageId, out string error)
    {
        string canonical = NormalizeKind(kind);
        string normalizedTitle = (title ?? "").Trim();
        string normalizedSource = (source ?? "").Trim();
        string preservedBody = body ?? "";
        if (!ValidateFields(id, canonical, normalizedTitle, normalizedSource, preservedBody, out error))
            return null;
        return new ResearchInboxItem(id, canonical, normalizedTitle, normalizedSource, preservedBody, capturedAt, sourcePageId);
    }

    /// <summary>Edits the user-editable text of a staged capture while preserving its identity, kind, timestamp and source page link.</summary>
    /// <param name="original">Existing staged capture being edited.</param>
    /// <param name="title">Replacement title; surrounding whitespace is trimmed.</param>
    /// <param name="source">Replacement link target or source label; surrounding whitespace is trimmed.</param>
    /// <param name="body">Replacement note or excerpt; preserved exactly without an authored length ceiling.</param>
    /// <param name="error">Empty on success, or an actionable validation message.</param>
    /// <returns>The edited validated item, or null when the original or replacement is invalid.</returns>
    internal static ResearchInboxItem? Edit(ResearchInboxItem? original, string? title, string? source, string? body, out string error)
    {
        if (original is null || !original.IsValid)
        {
            error = "Choose a valid staged capture before editing.";
            return null;
        }
        string normalizedTitle = (title ?? "").Trim();
        string normalizedSource = (source ?? "").Trim();
        string preservedBody = body ?? "";
        if (!ValidateFields(original.Id, original.Kind, normalizedTitle, normalizedSource, preservedBody, out error))
            return null;
        return original with { Title = normalizedTitle, Source = normalizedSource, Body = preservedBody };
    }

    /// <summary>Validates normalized capture fields while preserving the exact body text.</summary>
    /// <param name="id">Stable item identity.</param>
    /// <param name="kind">Canonical capture kind.</param>
    /// <param name="title">Normalized title.</param>
    /// <param name="source">Normalized source or link target.</param>
    /// <param name="body">Unmodified body text.</param>
    /// <param name="error">Validation message when invalid; empty otherwise.</param>
    /// <returns>True when every field satisfies the capture contract.</returns>
    private static bool ValidateFields(Guid id, string kind, string title, string source, string body, out string error)
    {
        if (id == Guid.Empty)
        {
            error = "A staged capture needs a non-empty stable identity.";
            return false;
        }
        if (!ValidKind(kind))
        {
            error = "Choose Link or Excerpt as the capture kind.";
            return false;
        }
        if (title.Length == 0)
        {
            error = "Enter a short title so the capture is easy to review.";
            return false;
        }
        if (title.Any(char.IsControl))
        {
            error = "The capture title cannot contain control characters or line breaks.";
            return false;
        }
        if (source.Any(char.IsControl))
        {
            error = kind == LinkKind
                ? "The link target cannot contain control characters or line breaks."
                : "The source label cannot contain control characters or line breaks.";
            return false;
        }
        if (kind == LinkKind && source.Length == 0)
        {
            error = "Enter a link target. It stays inert text and is never opened or fetched automatically.";
            return false;
        }
        if (kind == ExcerptKind && string.IsNullOrWhiteSpace(body))
        {
            error = "Enter or capture excerpt text before adding it to the queue.";
            return false;
        }
        error = "";
        return true;
    }

    /// <summary>Validates a complete stored inbox snapshot with unique stable identities.</summary>
    /// <param name="items">Candidate queue snapshot.</param>
    /// <returns>True when every item is valid and identities are unique.</returns>
    internal static bool ValidCatalogue(ResearchInboxItem[]? items) =>
        items is not null && items.All(item => item is { IsValid: true }) &&
        items.Select(item => item.Id).Distinct().Count() == items.Length;

    /// <summary>Compares two queue snapshots field by field for stale-write detection and dirty tracking.</summary>
    /// <param name="original">Snapshot loaded when review started.</param>
    /// <param name="updated">Current reviewed snapshot.</param>
    /// <returns>True when both snapshots contain the same items in the same order.</returns>
    internal static bool SameCatalogue(ResearchInboxItem[]? original, ResearchInboxItem[]? updated)
    {
        if (ReferenceEquals(original, updated))
            return true;
        if (original is null || updated is null)
            return false;
        return original.SequenceEqual(updated);
    }

    /// <summary>Returns the exact inert Markdown text that a merge appends to a notebook page.</summary>
    /// <param name="item">Validated staged capture.</param>
    /// <returns>Exact preview and merge text with its unchanged body.</returns>
    internal static string FormatForNotebook(ResearchInboxItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return FormatText(item.Kind, item.Title, item.Source, item.Body);
    }

    /// <summary>Formats draft or validated fields as inert Markdown without changing the body text.</summary>
    /// <param name="kind">Capture kind label or alias.</param>
    /// <param name="title">Display title.</param>
    /// <param name="source">Link target or optional source label.</param>
    /// <param name="body">Excerpt or optional link note; inserted verbatim.</param>
    /// <returns>Preview text showing exactly what a merge keeps.</returns>
    internal static string FormatText(string? kind, string? title, string? source, string? body)
    {
        string canonical = NormalizeKind(kind);
        string heading = canonical == ExcerptKind ? "Captured excerpt" : "Captured link";
        string displayTitle = (title ?? "").Trim();
        if (displayTitle.Length == 0)
            displayTitle = "(untitled)";
        string normalizedSource = (source ?? "").Trim();
        var output = new StringBuilder();
        output.Append("## ").Append(heading).Append(": ").Append(displayTitle);
        if (normalizedSource.Length > 0)
            output.Append(Environment.NewLine).Append(Environment.NewLine).Append("Source: ").Append(normalizedSource);
        string exactBody = body ?? "";
        if (!string.IsNullOrWhiteSpace(exactBody))
            output.Append(Environment.NewLine).Append(Environment.NewLine).Append(exactBody);
        return output.ToString();
    }

    /// <summary>Filters staged captures by literal text and canonical kind without changing the stored queue.</summary>
    /// <param name="items">Captures to inspect.</param>
    /// <param name="search">Literal words matched case-insensitively across title, source, body and kind.</param>
    /// <param name="kind">Canonical kind, All kinds, or an empty value to keep every kind.</param>
    /// <returns>Matching captures in their original queue order.</returns>
    internal static ResearchInboxItem[] Filter(IEnumerable<ResearchInboxItem> items, string? search, string? kind)
    {
        string query = (search ?? "").Trim();
        string kindFilter = NormalizeKind(kind);
        return items
            .Where(item => kindFilter.Length == 0 || item.Kind == kindFilter)
            .Where(item => query.Length == 0 || item.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.Source.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.Body.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                item.Kind.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    /// <summary>Summarizes the staged queue counts for visible status and accessible announcements.</summary>
    /// <param name="items">Current queue snapshot.</param>
    /// <returns>Counts and a boundary reminder that nothing is accepted until an explicit merge.</returns>
    internal static string Summary(ResearchInboxItem[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        int links = items.Count(item => item.IsLink);
        int excerpts = items.Length - links;
        return string.Format(CultureInfo.InvariantCulture,
            "{0:N0} staged capture(s) · {1:N0} link(s) · {2:N0} excerpt(s) · Original source text is retained until you accept or dismiss a queue entry.",
            items.Length, links, excerpts);
    }

    /// <summary>Describes where a capture came from and whether its saved source notebook page still exists.</summary>
    /// <param name="item">Staged capture.</param>
    /// <param name="pageTitles">Current notebook page identities and titles, or null when no notebook context exists.</param>
    /// <returns>Readable source and page-association details without changing notebook content.</returns>
    internal static string SourceDetails(ResearchInboxItem item, IReadOnlyDictionary<Guid, string>? pageTitles)
    {
        ArgumentNullException.ThrowIfNull(item);
        string kind = item.KindLabel;
        string source = string.IsNullOrEmpty(item.Source) ? "no source label" : item.Source;
        string page = item.SourcePageId is Guid pageId
            ? pageTitles is not null && pageTitles.TryGetValue(pageId, out string? title)
                ? "Captured from notebook page '" + title + "'."
                : "The captured notebook source page no longer exists; the exact excerpt is still preserved here."
            : "No notebook page association.";
        return kind + " · " + source + " · " + item.CapturedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) + " · " + page;
    }

    /// <summary>Returns a short display label with a bounded visible source preview while preserving the full record.</summary>
    /// <param name="item">Staged capture.</param>
    /// <param name="maximumSourceCharacters">Visible source preview limit; at least eight characters are shown.</param>
    /// <returns>Compact list label for review.</returns>
    internal static string DisplayLabel(ResearchInboxItem item, int maximumSourceCharacters = 56)
    {
        ArgumentNullException.ThrowIfNull(item);
        int limit = Math.Max(8, maximumSourceCharacters);
        string fullSource = item.Source ?? "";
        string source = fullSource.Length <= limit ? fullSource : fullSource[..limit] + "…";
        return (item.Kind ?? "") + " · " + (item.Title ?? "") + (source.Length == 0 ? "" : " · " + source);
    }
}

/// <summary>One explicitly staged link or excerpt in a task-local research inbox.</summary>
/// <param name="Id">Non-empty stable queue identity used for editing, dismissal and merge selection.</param>
/// <param name="Kind">Canonical Link or Excerpt kind.</param>
/// <param name="Title">Required display title without control characters.</param>
/// <param name="Source">Inert link target for Link captures or optional source label for excerpts.</param>
/// <param name="Body">Optional link note or required excerpt text preserved exactly without a length ceiling.</param>
/// <param name="CapturedAt">Local timestamp or offset when the user explicitly captured the item.</param>
/// <param name="SourcePageId">Optional stable notebook page identity when captured from a notebook selection.</param>
internal sealed record ResearchInboxItem(
    Guid Id,
    string Kind,
    string Title,
    string Source,
    string Body,
    DateTimeOffset CapturedAt,
    Guid? SourcePageId)
{
    /// <summary>True for a link reference whose target remains inert text.</summary>
    public bool IsLink => Kind == ResearchInbox.LinkKind;

    /// <summary>True for an excerpt or passage capture.</summary>
    public bool IsExcerpt => Kind == ResearchInbox.ExcerptKind;

    /// <summary>Human-readable kind label used in list, preview and copy feedback.</summary>
    public string KindLabel => IsLink ? "Link" : "Excerpt";

    /// <summary>Compact list label showing kind, title and a bounded source preview.</summary>
    public string Label => ResearchInbox.DisplayLabel(this);

    /// <summary>Exact Markdown text that an explicit merge appends to a notebook page.</summary>
    public string FormattedText => ResearchInbox.FormatForNotebook(this);

    /// <summary>True when the record satisfies every stored-field contract.</summary>
    internal bool IsValid => ResearchInbox.ValidKind(Kind) &&
        Id != Guid.Empty &&
        Title is not null && Title.Length > 0 && Title == Title.Trim() && !Title.Any(char.IsControl) &&
        Source is not null && Source == Source.Trim() && !Source.Any(char.IsControl) &&
        Body is not null &&
        (Kind != ResearchInbox.LinkKind || Source.Length > 0) &&
        (Kind != ResearchInbox.ExcerptKind || !string.IsNullOrWhiteSpace(Body));
}
