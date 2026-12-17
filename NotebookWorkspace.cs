namespace Lockdown_and_Focus;

/// <summary>One independent retained Markdown page. The original notebook uses the empty identifier.</summary>
internal sealed record NotebookPage(Guid Id, string Title, string Text)
{
    internal bool IsValid => !string.IsNullOrWhiteSpace(Title) &&
        Text is not null;
}

/// <summary>A previous accepted page version retained locally for recovery, not session activity history.</summary>
internal sealed record NotebookRevision(NotebookPage Page, DateTimeOffset SavedAt)
{
    internal bool IsValid => Page is { IsValid: true };
    public string Label => $"{SavedAt.ToLocalTime():g} · {Page.Title} · {Page.Text.Length:N0} source units";
}

/// <summary>Reusable explicit Markdown snapshot; creating a page never edits the template or its source.</summary>
/// <param name="Id">Stable identifier independent of notebook page identities.</param>
/// <param name="Name">Display name used to find the template.</param>
/// <param name="Category">User-entered or built-in classification.</param>
/// <param name="Markdown">Exact source content, including whitespace and line endings.</param>
internal sealed record NotebookTemplate(Guid Id, string Name, string Category, string Markdown)
{
    /// <summary>Checks identity and required labels without restricting document length or normalizing Markdown.</summary>
    internal bool IsValid => Id != Guid.Empty && !string.IsNullOrWhiteSpace(Name) &&
        !string.IsNullOrWhiteSpace(Category) && Markdown is not null;

    /// <summary>Creates an independent page using the exact template source.</summary>
    /// <param name="id">New page identifier, never a template identifier or an existing page.</param>
    /// <param name="title">Explicitly chosen page title.</param>
    /// <returns>A fresh notebook page, retaining every source character.</returns>
    internal NotebookPage CreatePage(Guid id, string title)
    {
        if (!IsValid || id == Guid.Empty || id == Id || string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("A valid template, fresh page identity and title are required.");
        return new NotebookPage(id, title.Trim(), Markdown);
    }

    /// <summary>Matches all search terms against the default template fields without case sensitivity.</summary>
    /// <param name="query">Whitespace-separated search terms.</param>
    /// <returns>True when every term is found in the name, category or Markdown.</returns>
    internal bool Matches(string query) => Matches(query, NotebookTemplateSearchField.All, false, false);

    /// <summary>Matches every search term in the selected template field with optional case and whole-word rules.</summary>
    /// <param name="query">Whitespace-separated search terms.</param>
    /// <param name="field">Template field to search.</param>
    /// <param name="matchCase">Whether letter case must match exactly.</param>
    /// <param name="wholeWord">Whether each term must be a complete word.</param>
    /// <returns>True when every term is found in the selected field.</returns>
    internal bool Matches(string query, NotebookTemplateSearchField field, bool matchCase, bool wholeWord)
    {
        string[] terms = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0)
            return true;
        string haystack = field switch
        {
            NotebookTemplateSearchField.Name => Name ?? "",
            NotebookTemplateSearchField.Category => Category ?? "",
            NotebookTemplateSearchField.Markdown => Markdown ?? "",
            _ => (Name ?? "") + "\n" + (Category ?? "") + "\n" + (Markdown ?? "")
        };
        return terms.All(term => wholeWord
            ? NotebookReplace.Matches(haystack, term, matchCase, true).Length > 0
            : haystack.Contains(term, matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Validates an entire stored catalogue before it is accepted or replaced.</summary>
    /// <param name="templates">Candidate catalogue.</param>
    /// <returns>True for valid records with unique IDs and case-insensitive names within each category.</returns>
    internal static bool ValidCatalogue(NotebookTemplate[]? templates) =>
        templates is not null && templates.All(item => item is { IsValid: true }) &&
        templates.Select(item => item.Id).Distinct().Count() == templates.Length &&
        templates.GroupBy(item => item.Category.Trim(), StringComparer.OrdinalIgnoreCase).All(group =>
            group.Select(item => item.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == group.Count());
}

/// <summary>Template fields available to the picker search.</summary>
internal enum NotebookTemplateSearchField
{
    All,
    Name,
    Category,
    Markdown
}

/// <summary>Template origin filter for the picker.</summary>
internal enum NotebookTemplateSourceFilter
{
    All,
    BuiltIn,
    Saved
}

/// <summary>Deterministic ordering choices for the template picker.</summary>
internal enum NotebookTemplateSort
{
    CategoryThenName,
    NameAscending,
    NameDescending,
    ShortestFirst,
    LongestFirst
}

/// <summary>Independent search, source, category and ordering state for template filtering.</summary>
internal sealed record NotebookTemplateQuery(
    string Text = "",
    NotebookTemplateSearchField Field = NotebookTemplateSearchField.All,
    bool MatchCase = false,
    bool WholeWord = false,
    NotebookTemplateSourceFilter Source = NotebookTemplateSourceFilter.All,
    string? Category = null,
    NotebookTemplateSort Sort = NotebookTemplateSort.CategoryThenName);

/// <summary>Read-only measurements shown for the selected template without changing its Markdown.</summary>
internal readonly record struct NotebookTemplateStats(int Lines, int Words, int Headings, int Characters);

/// <summary>Factory notebook templates, independent of the user's saved catalogue.</summary>
internal static class NotebookTemplates
{
    /// <summary>Fixed identities allow deterministic selection and prevent accidental replacement of built-ins.</summary>
    internal static IReadOnlyList<NotebookTemplate> BuiltIn { get; } = Array.AsReadOnly(new[]
    {
        new NotebookTemplate(Guid.Parse("75a4c7ad-75c0-45a3-a64e-e9b263d1e001"), "Essay plan", "Writing",
            "# Essay plan\n\n## Research question\n\n## Thesis\n\n## Argument and evidence\n\n## Counterargument\n\n## Conclusion\n"),
        new NotebookTemplate(Guid.Parse("75a4c7ad-75c0-45a3-a64e-e9b263d1e002"), "Research notes", "Research",
            "# Research notes\n\n## Question\n\n## Source and locator\n\n## Quotation\n\n## Observations\n\n## Interpretation\n\n## Follow-up\n"),
        new NotebookTemplate(Guid.Parse("75a4c7ad-75c0-45a3-a64e-e9b263d1e003"), "Reading comprehension journal", "Study",
            "# Reading journal\n\nChapter / section: \n\nPage range: \n\n## Summary in my own words\n\n## Quotation and source locator\n\n## Questions\n\n## Vocabulary\n\n## Interpretation\n\n## Next reading action\n"),
        new NotebookTemplate(Guid.Parse("75a4c7ad-75c0-45a3-a64e-e9b263d1e004"), "Session journal", "Reflection",
            "# Session journal\n\n## Intention\n\n## Observations\n\n## Open questions\n\n## Next action\n"),
        new NotebookTemplate(Guid.Parse("75a4c7ad-75c0-45a3-a64e-e9b263d1e005"), "Meeting notes", "Planning",
            "# Meeting notes\n\n## Agenda\n\n## Discussion\n\n## Decisions\n\n## Action items\n\n## Follow-up\n")
    });

    /// <summary>Returns distinct categories in a stable case-insensitive order for the category filter.</summary>
    internal static string[] Categories(IEnumerable<NotebookTemplate> templates) =>
        templates.Select(item => item.Category.Trim()).Where(category => category.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(category => category, StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Counts active search and filter choices without treating the default sort as a filter.</summary>
    internal static int ActiveFilterCount(NotebookTemplateQuery query)
    {
        int count = 0;
        if (!string.IsNullOrWhiteSpace(query.Text)) count++;
        if (query.Field != NotebookTemplateSearchField.All) count++;
        if (query.MatchCase) count++;
        if (query.WholeWord) count++;
        if (query.Source != NotebookTemplateSourceFilter.All) count++;
        if (!string.IsNullOrWhiteSpace(query.Category)) count++;
        if (query.Sort != NotebookTemplateSort.CategoryThenName) count++;
        return count;
    }

    /// <summary>Filters and orders templates without changing their identities or Markdown.</summary>
    internal static NotebookTemplate[] Filter(IEnumerable<NotebookTemplate> templates, NotebookTemplateQuery query, IReadOnlyCollection<Guid>? savedIds = null)
    {
        var saved = savedIds ?? Array.Empty<Guid>();
        IEnumerable<NotebookTemplate> filtered = (templates ?? Array.Empty<NotebookTemplate>())
            .Where(item => query.Source switch
            {
                NotebookTemplateSourceFilter.BuiltIn => !saved.Contains(item.Id),
                NotebookTemplateSourceFilter.Saved => saved.Contains(item.Id),
                _ => true
            })
            .Where(item => string.IsNullOrWhiteSpace(query.Category) ||
                string.Equals(item.Category.Trim(), query.Category.Trim(), StringComparison.OrdinalIgnoreCase))
            .Where(item => item.Matches(query.Text, query.Field, query.MatchCase, query.WholeWord));
        return query.Sort switch
        {
            NotebookTemplateSort.NameAscending => filtered.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Category, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Id).ToArray(),
            NotebookTemplateSort.NameDescending => filtered.OrderByDescending(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Category, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Id).ToArray(),
            NotebookTemplateSort.ShortestFirst => filtered.OrderBy(item => (item.Markdown ?? "").Length)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Id).ToArray(),
            NotebookTemplateSort.LongestFirst => filtered.OrderByDescending(item => (item.Markdown ?? "").Length)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Id).ToArray(),
            _ => filtered.OrderBy(item => item.Category, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Id).ToArray()
        };
    }

    /// <summary>Measures lines, words, headings and characters for the selected template preview.</summary>
    internal static NotebookTemplateStats Stats(NotebookTemplate template)
    {
        string source = template.Markdown ?? "";
        int lines = 0;
        if (source.Length > 0)
        {
            lines = 1;
            for (int index = 0; index < source.Length; index++)
                if (source[index] == '\n' || (source[index] == '\r' && (index + 1 >= source.Length || source[index + 1] != '\n')))
                    lines++;
        }
        var counts = NotebookMarkup.CountText(source);
        return new NotebookTemplateStats(lines, counts.Words, NotebookMarkdownParser.Outline(source).Length, counts.Characters);
    }

    /// <summary>Builds a compact plain-text summary suitable for copying or metadata display.</summary>
    internal static string Summary(NotebookTemplate template, bool saved)
    {
        var stats = Stats(template);
        return $"{template.Name} · {template.Category} · {(saved ? "Saved for this task" : "Built-in")} · " +
            $"{stats.Lines:N0} lines · {stats.Words:N0} words · {stats.Headings:N0} headings · {stats.Characters:N0} characters";
    }

    /// <summary>Describes the current result count and active filter count for the picker status line.</summary>
    internal static string FilterStatus(NotebookTemplateQuery query, int total, int shown)
    {
        int active = ActiveFilterCount(query);
        if (active == 0)
            return $"Showing all {total:N0} templates.";
        return shown == 0
            ? $"No templates match · {active:N0} active filters. Clear filters or change the search."
            : $"Showing {shown:N0} of {total:N0} templates · {active:N0} active filters.";
    }
}

/// <summary>Independent whole-page writing goal units using the notebook's existing counting semantics.</summary>
internal enum NotebookWritingUnit
{
    Words,
    Paragraphs,
    Sections
}

/// <summary>Optional persistent page goal; the empty page identifier denotes the original notes.</summary>
/// <param name="PageId">Stable notebook page identity.</param>
/// <param name="Unit">Which whole-source count is compared.</param>
/// <param name="Target">Positive target; a missing record represents no goal.</param>
internal sealed record NotebookWritingTarget(Guid PageId, NotebookWritingUnit Unit, int Target)
{
    /// <summary>Checks the supported count unit and positive target, without imposing an arbitrary ceiling.</summary>
    internal bool IsValid => Enum.IsDefined(Unit) && Target > 0;

    /// <summary>Measures complete authoritative Markdown with the same counting rules as notebook statistics.</summary>
    /// <param name="source">Exact whole-page source.</param>
    /// <param name="unit">Selected goal unit.</param>
    /// <param name="counts">Optional existing whole-page statistics for this same source.</param>
    /// <returns>The current count; section count is the number of parsed outline headings.</returns>
    internal static int Measure(string source, NotebookWritingUnit unit, NotebookMarkup.TextCounts? counts = null)
    {
        return unit switch
        {
            NotebookWritingUnit.Words => (counts ?? NotebookMarkup.CountText(source)).Words,
            NotebookWritingUnit.Paragraphs => (counts ?? NotebookMarkup.CountText(source)).Paragraphs,
            NotebookWritingUnit.Sections => NotebookMarkdownParser.Outline(source).Length,
            _ => throw new ArgumentOutOfRangeException(nameof(unit))
        };
    }

    /// <summary>Checks every goal and disallows multiple stored goals for the same page.</summary>
    /// <param name="goals">Candidate persisted goals.</param>
    /// <returns>True for a complete, valid collection with distinct page identities.</returns>
    internal static bool ValidCatalogue(NotebookWritingTarget[]? goals) =>
        goals is not null && goals.All(goal => goal is { IsValid: true }) &&
        goals.Select(goal => goal.PageId).Distinct().Count() == goals.Length;

    /// <summary>Returns a new collection with only the selected page's goal changed or removed.</summary>
    /// <param name="goals">Current accepted collection.</param>
    /// <param name="page">Selected page identity.</param>
    /// <param name="replacement">New validated goal for that page, or null to remove it.</param>
    /// <returns>Independent collection retaining all other page goals.</returns>
    internal static NotebookWritingTarget[] Set(NotebookWritingTarget[] goals, Guid page, NotebookWritingTarget? replacement)
    {
        if (!ValidCatalogue(goals) || (replacement is not null && (!replacement.IsValid || replacement.PageId != page)))
            throw new ArgumentException("Invalid writing target.");
        IEnumerable<NotebookWritingTarget> others = goals.Where(goal => goal.PageId != page);
        return (replacement is null ? others : others.Append(replacement)).ToArray();
    }
}

/// <summary>Immutable notebook page and revision operations; no automatic history eviction.</summary>
internal static class NotebookWorkspace
{

    /// <summary>Lists the original notes and additional pages without changing their identity or text.</summary>
    internal static NotebookPage[] Pages(FocusCompanion companion) =>
        new[] { new NotebookPage(Guid.Empty, "Notes", companion.Notebook) }.Concat(companion.NotebookPages).ToArray();

    /// <summary>Returns a companion with one page edited, preserving every other field.</summary>
    internal static FocusCompanion SetText(FocusCompanion companion, Guid id, string text)
    {
        if (id == Guid.Empty)
            return companion with { Notebook = text };
        if (!companion.NotebookPages.Any(page => page.Id == id))
            throw new ArgumentException("Notebook page no longer exists.", nameof(id));
        return companion with { NotebookPages = companion.NotebookPages.Select(page => page.Id == id ? page with { Text = text } : page).ToArray() };
    }

    /// <summary>Validates unique additional page identities and non-null content.</summary>
    internal static bool ValidPages(NotebookPage[]? pages) => pages is not null &&
        pages.All(page => page is { IsValid: true } && page.Id != Guid.Empty) &&
        pages.Select(page => page.Id).Distinct().Count() == pages.Length;

    /// <summary>Returns the new prefix length or -1 if existing history would be lost or reordered.</summary>
    internal static int AddedRevisionCount(NotebookRevision[] previous, NotebookRevision[] current)
    {
        if (ReferenceEquals(previous, current))
            return 0;
        int added = current.Length - previous.Length;
        if (added < 0)
            return -1;
        for (int i = 0; i < previous.Length; i++)
            if (previous[i] != current[added + i])
                return -1;
        return added;
    }

    /// <summary>Identifies unchanged checkpoints, avoiding a disk write on repeated save actions.</summary>
    internal static bool SameCheckpoint(FocusTaskCheckpoint first, FocusTaskCheckpoint second) =>
        first.Progress == second.Progress && first.Parked == second.Parked &&
        first.DefinitionOfDone == second.DefinitionOfDone && first.Notebook == second.Notebook &&
        first.ActiveNotebookPage == second.ActiveNotebookPage &&
        first.NotebookRevisionHead == second.NotebookRevisionHead &&
        first.Steps.SequenceEqual(second.Steps) && first.NotebookPages.SequenceEqual(second.NotebookPages) &&
        first.NotebookBookmarks.SequenceEqual(second.NotebookBookmarks) &&
        (ReferenceEquals(first.NotebookRevisions, second.NotebookRevisions) ||
            first.NotebookRevisions.SequenceEqual(second.NotebookRevisions));

    /// <summary>Records previous saved content for changed or removed pages, newest first.</summary>
    internal static NotebookRevision[] Capture(NotebookPage[] previous, NotebookPage[] current, NotebookRevision[] existing, DateTimeOffset at)
    {
        var changed = new List<NotebookRevision>();
        var currentById = current.ToDictionary(page => page.Id);
        foreach (NotebookPage page in previous)
        {
            if (currentById.TryGetValue(page.Id, out var candidate) && candidate == page)
                continue;
            if (existing.FirstOrDefault(item => item.Page.Id == page.Id)?.Page == page)
                continue;
            changed.Add(new NotebookRevision(page, at));
        }
        if (changed.Count == 0)
            return existing;
        changed.Reverse();
        return changed.Concat(existing).ToArray();
    }
}

/// <summary>Immutable revision segment, ordered newest first and linked to the previous committed segment.</summary>
internal sealed record NotebookRevisionBatch(Guid? Previous, NotebookRevision[] Revisions)
{
    internal bool IsValid => Previous != Guid.Empty && Revisions is { Length: > 0 } &&
        Revisions.All(revision => revision is { IsValid: true });
}

/// <summary>Independent local notebook presentation settings; no task content or history.</summary>
internal sealed record NotebookLayoutPreferences(double Width = 340, double PreviewRatio = 0.5, bool SyncScroll = false)
{
    public bool SideBySide { get; init; }
    public bool DockLeft { get; init; }
    public double HorizontalRatio { get; init; } = 0.5;

    internal bool IsValid => double.IsFinite(HorizontalRatio) && HorizontalRatio is >= 0.15 and <= 0.85 && double.IsFinite(Width) && Width is >= 220 and <= 4096 &&
        double.IsFinite(PreviewRatio) && PreviewRatio is >= 0.15 and <= 0.85;

    /// <summary>Maps a scroll position proportionally between two differently sized views.</summary>
    internal static double MapScroll(double offset, double fromExtent, double toExtent) =>
        fromExtent > 0 && toExtent > 0 ? Math.Clamp(offset / fromExtent, 0, 1) * toExtent : 0;
}

/// <summary>Local font-family names for distinct interface, heading, source, prose and code roles.</summary>
internal sealed record WorkspaceTypography(string Interface, string Heading, string Source, string Prose, string Code)
{
    /// <summary>Original notebook and workspace fonts.</summary>
    internal static WorkspaceTypography Default { get; } = new("Segoe UI", "Segoe UI", "Segoe UI", "Segoe UI", "Consolas");

    /// <summary>Accepts plain family names only, never external paths, URIs or WPF font-file references.</summary>
    internal bool IsValid => new[] { Interface, Heading, Source, Prose, Code }.All(IsFamilyName);

    internal static bool IsFamilyName(string? value) => !string.IsNullOrWhiteSpace(value) &&
        value == value.Trim() && !value.Any(character => char.IsControl(character) || "\\/:#<>,|?*".Contains(character));
}

/// <summary>Optional local font roles. A null family inherits the corresponding underlying role.</summary>
internal sealed record WorkspaceFontOverrides(string? Interface = null, string? Heading = null, string? Source = null, string? Prose = null, string? Code = null)
{
    /// <summary>No personal or task-level overrides.</summary>
    internal static WorkspaceFontOverrides Empty { get; } = new();

    /// <summary>Rejects paths, remote references and malformed family names while allowing inheritance.</summary>
    internal bool IsValid => new[] { Interface, Heading, Source, Prose, Code }
        .All(family => family is null || WorkspaceTypography.IsFamilyName(family));

    /// <summary>Returns all five explicitly specified font families.</summary>
    internal static WorkspaceFontOverrides From(WorkspaceTypography value) =>
        new(value.Interface, value.Heading, value.Source, value.Prose, value.Code);

    /// <summary>Applies only named roles, preserving the inherited fonts for the rest.</summary>
    internal WorkspaceTypography Apply(WorkspaceTypography inherited) =>
        new(Interface ?? inherited.Interface, Heading ?? inherited.Heading, Source ?? inherited.Source,
            Prose ?? inherited.Prose, Code ?? inherited.Code);

    /// <summary>Retains the selected roles for a portable theme or task override.</summary>
    internal WorkspaceFontOverrides Select(bool ui, bool heading, bool source, bool prose, bool code) =>
        new(ui ? Interface : null, heading ? Heading : null, source ? Source : null,
            prose ? Prose : null, code ? Code : null);
}

/// <summary>Portable colors and optional typography; no task data, behavior preferences or executable content.</summary>
internal sealed record WorkspacePalette(string Background, string Toolbar, string Selection, string TextColor, string Accent, string Separator)
{
    /// <summary>Null represents an older color-only palette and inherits the recipient's fonts.</summary>
    public WorkspaceFontOverrides? Typography { get; init; }

    internal static WorkspacePalette From(WorkspacePreferences value) =>
        new(value.Background, value.Toolbar, value.Selection, value.TextColor, value.Accent, value.Separator)
        { Typography = WorkspaceFontOverrides.From(value.Typography) };

    /// <summary>Applies theme colors and supplied typography, preserving sizing and other preferences.</summary>
    internal WorkspacePreferences Apply(WorkspacePreferences value) => value with
    {
        Background = Background, Toolbar = Toolbar, Selection = Selection, TextColor = TextColor, Accent = Accent, Separator = Separator,
        Typography = Typography?.Apply(value.Typography) ?? value.Typography
    };

    internal bool IsValid => (Typography is null || Typography.IsValid) && Apply(WorkspacePreferences.Default).IsValid;
}


/// <summary>Explicit textual navigation anchor, with an offset hint for repeated passages.</summary>
internal sealed record NotebookBookmark(Guid PageId, string Name, string Anchor, int Offset)
{
    internal bool IsValid => !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrEmpty(Anchor) && Offset >= 0;
    public string Label => Name;

    /// <summary>Locates the closest exact anchor occurrence; returns -1 if the passage changed.</summary>
    internal int Locate(string source)
    {
        int closest = -1;
        for (int start = 0; start <= source.Length - Anchor.Length;)
        {
            int index = source.IndexOf(Anchor, start, StringComparison.Ordinal);
            if (index < 0)
                break;
            if (closest < 0 || Math.Abs((long)index - Offset) < Math.Abs((long)closest - Offset))
                closest = index;
            start = index + 1;
        }
        return closest;
    }
}

/// <summary>Portable Markdown pages, not executable content or session data.</summary>
internal sealed record NotebookBackup(int Version, NotebookPage[] Pages)
{
    internal bool IsValid => Version == 1 && Pages is not null && Pages.Length > 0 &&
        Pages.All(page => page is { IsValid: true }) && Pages.Select(page => page.Id).Distinct().Count() == Pages.Length;

    /// <summary>Imports copies under new identities so current pages cannot be overwritten.</summary>
    internal NotebookPage[] Copies() => Pages.Select(page => page with { Id = Guid.NewGuid() }).ToArray();
}

/// <summary>Literal source find/replace with optional case sensitivity and Unicode word boundaries.</summary>
internal static class NotebookReplace
{
    internal static int[] Matches(string source, string query, bool matchCase, bool wholeWord)
    {
        if (string.IsNullOrEmpty(query))
            return Array.Empty<int>();
        var comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var matches = new List<int>();
        bool Word(char value) => char.IsLetterOrDigit(value) || value == '_';
        for (int start = 0; start <= source.Length - query.Length;)
        {
            int index = source.IndexOf(query, start, comparison);
            if (index < 0)
                break;
            int end = index + query.Length;
            if (!wholeWord || ((index == 0 || !Word(source[index - 1])) && (end == source.Length || !Word(source[end]))))
            {
                matches.Add(index);
                start = end;
            }
            else
                start = index + 1;
        }
        return matches.ToArray();
    }

    internal static string ReplaceAll(string source, string query, string replacement, bool matchCase, bool wholeWord)
    {
        var result = new System.Text.StringBuilder();
        int offset = 0;
        foreach (int index in Matches(source, query, matchCase, wholeWord))
        {
            result.Append(source, offset, index - offset).Append(replacement);
            offset = index + query.Length;
        }
        result.Append(source, offset, source.Length - offset);
        return result.ToString();
    }
}


/// <summary>A half-open span in the Markdown presentation string.</summary>
internal readonly record struct NotebookRenderedSpan(int Start, int End);

/// <summary>Maps verified literal rendered text to original source offsets without round-tripping document syntax.</summary>
internal sealed class NotebookSourceMap
{
    private readonly string source;
    private readonly string presentation;
    private readonly int[] offsets;

    /// <summary>Maps corresponding logical lines, accounting for CRLF and presentation-only Discord quotation prefixes.</summary>
    internal NotebookSourceMap(string source, string presentation)
    {
        this.source = source;
        this.presentation = presentation;
        offsets = Enumerable.Repeat(-1, presentation.Length + 1).ToArray();
        int raw = 0, shown = 0;
        while (raw <= source.Length && shown <= presentation.Length)
        {
            int rawEnd = raw, shownEnd = shown;
            while (rawEnd < source.Length && source[rawEnd] is not ('\r' or '\n')) rawEnd++;
            while (shownEnd < presentation.Length && presentation[shownEnd] != '\n') shownEnd++;
            int a = rawEnd - 1, b = shownEnd - 1;
            offsets[shownEnd] = rawEnd;
            while (a >= raw && b >= shown && source[a] == presentation[b])
                offsets[b--] = a--;
            if (rawEnd == source.Length || shownEnd == presentation.Length)
                break;
            raw = rawEnd + 1;
            if (source[rawEnd] == '\r' && raw < source.Length && source[raw] == '\n') raw++;
            shown = shownEnd + 1;
        }
    }

    /// <summary>Accepts only an exact contiguous original literal; generated or decoded syntax is not guessed.</summary>
    internal bool TryLiteral(NotebookRenderedSpan span, string literal, out int start)
    {
        start = -1;
        if (span.Start < 0 || span.End < span.Start || span.End > presentation.Length ||
            span.End - span.Start != literal.Length ||
            !presentation.AsSpan(span.Start, literal.Length).SequenceEqual(literal.AsSpan()))
            return false;
        int first = offsets[span.Start];
        if (first < 0 || first > source.Length - literal.Length ||
            !source.AsSpan(first, literal.Length).SequenceEqual(literal.AsSpan()))
            return false;
        for (int i = 0; i < literal.Length; i++)
            if (offsets[span.Start + i] != first + i)
                return false;
        start = first;
        return true;
    }

    /// <summary>Escapes syntax-sensitive punctuation in formatted input; the raw editor remains available for Markdown syntax.</summary>
    internal static string Escape(string text)
    {
        var result = new System.Text.StringBuilder();
        foreach (char character in text)
        {
            if ("\\*_~|[]\x60<>#".Contains(character))
                result.Append('\\');
            result.Append(character);
        }
        return result.ToString();
    }
}
