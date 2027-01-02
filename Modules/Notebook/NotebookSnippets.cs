using System.Text.RegularExpressions;

namespace Lockdown_and_Focus.Notebook;

/// <summary>Locally defined plain-text snippet inserted at an explicitly verified notebook selection.</summary>
/// <param name="Id">Stable identifier within the built-in or task-local catalogue.</param>
/// <param name="Name">Display name used for search and selection.</param>
/// <param name="Category">User-entered or built-in classification such as Citation, Code or Note structure.</param>
/// <param name="Body">Plain-text template. Double-braced placeholders are edited before insertion; body text is never executable.</param>
internal sealed record NotebookSnippet(Guid Id, string Name, string Category, string Body)
{
    /// <summary>Checks required labels, fresh identity and non-empty plain text without imposing length ceilings.</summary>
    internal bool IsValid => Id != Guid.Empty && !string.IsNullOrWhiteSpace(Name) && Name == Name.Trim() &&
        !string.IsNullOrWhiteSpace(Category) && Category == Category.Trim() &&
        Body is not null && !string.IsNullOrWhiteSpace(Body);

    /// <summary>Readable list label showing name and category.</summary>
    public string Display => Name + " · " + Category;

    /// <summary>Returns the editable placeholder names in first-appearance order.</summary>
    /// <returns>Distinct placeholder names without double braces.</returns>
    internal string[] Placeholders() => NotebookSnippets.Placeholders(Body);

    /// <summary>Matches every whitespace-separated literal term against the name, category and body.</summary>
    /// <param name="query">Search text.</param>
    /// <returns>True when every term appears, ignoring letter case.</returns>
    internal bool Matches(string? query)
    {
        string[] terms = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0) return true;
        string haystack = (Name ?? "") + "\n" + (Category ?? "") + "\n" + (Body ?? "");
        return terms.All(term => haystack.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Pure snippet catalogue, placeholder editing and search helpers with no executable behavior.</summary>
internal static class NotebookSnippets
{
    private static readonly Regex PlaceholderPattern = new(@"\{\{\s*([A-Za-z0-9][A-Za-z0-9 _-]{0,31})\s*\}\}", RegexOptions.CultureInvariant);

    /// <summary>Factory plain-text snippets covering citations, fenced code and note structures.</summary>
    internal static IReadOnlyList<NotebookSnippet> BuiltIn { get; } = Array.AsReadOnly(new[]
    {
        new NotebookSnippet(Guid.Parse("6f0c1a71-5a94-4d01-8f2b-5b1e00000001"), "Quotation citation shell", "Citation",
            "> {{quote}}\n>\n> — {{author}}, {{title}} ({{year}}), {{locator}}"),
        new NotebookSnippet(Guid.Parse("6f0c1a71-5a94-4d01-8f2b-5b1e00000002"), "In-text citation", "Citation",
            "({{author}}, {{year}}, p. {{page}})"),
        new NotebookSnippet(Guid.Parse("6f0c1a71-5a94-4d01-8f2b-5b1e00000003"), "Fenced code block", "Code",
            "```{{language}}\n{{code}}\n```\n"),
        new NotebookSnippet(Guid.Parse("6f0c1a71-5a94-4d01-8f2b-5b1e00000004"), "Research note structure", "Note structure",
            "## {{topic}}\n\n### Question\n\n### Source and locator\n\n### Notes\n\n### Follow-up\n"),
        new NotebookSnippet(Guid.Parse("6f0c1a71-5a94-4d01-8f2b-5b1e00000005"), "Study note structure", "Note structure",
            "## {{topic}}\n\n### Key idea\n\n### Details\n\n### Questions\n\n### Summary\n")
    });

    /// <summary>Extracts unique editable placeholder names in first-appearance order.</summary>
    /// <param name="body">Plain-text template body.</param>
    /// <returns>Placeholder names without braces; empty when none are present.</returns>
    internal static string[] Placeholders(string? body)
    {
        if (string.IsNullOrEmpty(body)) return Array.Empty<string>();
        var found = new List<string>();
        foreach (Match match in PlaceholderPattern.Matches(body))
        {
            string name = match.Groups[1].Value.Trim();
            if (name.Length > 0 && !found.Contains(name, StringComparer.OrdinalIgnoreCase))
                found.Add(name);
        }
        return found.ToArray();
    }

    /// <summary>Replaces supplied placeholders while leaving unknown tokens untouched for explicit review.</summary>
    /// <param name="body">Plain-text template body.</param>
    /// <param name="values">Editable values keyed by placeholder name.</param>
    /// <returns>Rendered plain text with no interpretation or command execution.</returns>
    internal static string Render(string? body, IReadOnlyDictionary<string, string>? values)
    {
        string source = body ?? "";
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (values is not null)
            foreach (var pair in values)
                map[pair.Key.Trim()] = pair.Value ?? "";
        return PlaceholderPattern.Replace(source, match =>
        {
            string name = match.Groups[1].Value.Trim();
            return map.TryGetValue(name, out string? value) ? value : match.Value;
        });
    }

    /// <summary>Lists placeholders that still need a non-whitespace value before insertion.</summary>
    /// <param name="body">Plain-text template body.</param>
    /// <param name="values">Current editable values.</param>
    /// <returns>Missing placeholder names in display order; empty when insertion is ready.</returns>
    internal static string[] MissingPlaceholders(string? body, IReadOnlyDictionary<string, string>? values)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (values is not null)
            foreach (var pair in values)
                map[pair.Key.Trim()] = pair.Value ?? "";
        return Placeholders(body).Where(name => !map.TryGetValue(name, out string? value) || string.IsNullOrWhiteSpace(value)).ToArray();
    }

    /// <summary>Returns distinct categories from the supplied snippets in stable case-insensitive order.</summary>
    /// <param name="snippets">Catalogue to inspect.</param>
    /// <returns>Distinct trimmed category names.</returns>
    internal static string[] Categories(IEnumerable<NotebookSnippet>? snippets) =>
        (snippets ?? Array.Empty<NotebookSnippet>())
            .Where(item => item is { IsValid: true })
            .Select(item => item.Category.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    /// <summary>Filters snippets by literal search and optional category without changing stored entries.</summary>
    /// <param name="snippets">All available snippets.</param>
    /// <param name="query">Search terms matched against name, category and body.</param>
    /// <param name="category">Optional exact category filter.</param>
    /// <returns>Matching snippets ordered by category, then name.</returns>
    internal static NotebookSnippet[] Filter(IEnumerable<NotebookSnippet>? snippets, string? query, string? category = null) =>
        (snippets ?? Array.Empty<NotebookSnippet>())
            .Where(item => item is { IsValid: true })
            .Where(item => string.IsNullOrWhiteSpace(category) ||
                string.Equals(item.Category.Trim(), category.Trim(), StringComparison.OrdinalIgnoreCase))
            .Where(item => item.Matches(query))
            .OrderBy(item => item.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Id)
            .ToArray();

    /// <summary>Validates a candidate task-local catalogue before it is saved.</summary>
    /// <param name="snippets">Candidate saved snippets.</param>
    /// <returns>True for valid records with unique IDs and case-insensitive names per category.</returns>
    internal static bool ValidCatalogue(NotebookSnippet[]? snippets) =>
        snippets is not null && snippets.All(item => item is { IsValid: true }) &&
        snippets.All(item => BuiltIn.All(factory => factory.Id != item.Id)) &&
        snippets.Select(item => item.Id).Distinct().Count() == snippets.Length &&
        snippets.GroupBy(item => item.Category.Trim(), StringComparer.OrdinalIgnoreCase).All(group =>
            group.Select(item => item.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == group.Count());

    /// <summary>Compares two valid catalogues in stored order for stale-snapshot checks.</summary>
    /// <param name="first">Original catalogue.</param>
    /// <param name="second">Current catalogue.</param>
    /// <returns>True when identities, labels and bodies match exactly.</returns>
    internal static bool SameCatalogue(NotebookSnippet[]? first, NotebookSnippet[]? second) =>
        first is not null && second is not null && first.SequenceEqual(second);

    /// <summary>Creates a validated saved snippet while preserving the body text exactly.</summary>
    /// <param name="id">Fresh stable identifier.</param>
    /// <param name="name">Display name; outer whitespace is trimmed.</param>
    /// <param name="category">Category; outer whitespace is trimmed.</param>
    /// <param name="body">Plain-text template; whitespace and placeholders are retained.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Validated snippet, or null with an explanation.</returns>
    internal static NotebookSnippet? Create(Guid id, string? name, string? category, string? body, out string error)
    {
        error = "";
        string cleanName = (name ?? "").Trim();
        string cleanCategory = (category ?? "").Trim();
        if (id == Guid.Empty)
        {
            error = "A fresh snippet identity is required.";
            return null;
        }
        if (cleanName.Length == 0)
        {
            error = "Enter a snippet name.";
            return null;
        }
        if (cleanCategory.Length == 0)
        {
            error = "Enter a snippet category.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(body))
        {
            error = "Enter plain-text snippet content.";
            return null;
        }
        if (HasMalformedPlaceholder(body!))
        {
            error = "Placeholders must use {{name}} with letters, digits, spaces, underscores or hyphens.";
            return null;
        }
        return new NotebookSnippet(id, cleanName, cleanCategory, body);
    }

    /// <summary>Edits a saved snippet while keeping its identity and exact plain-text body.</summary>
    /// <param name="original">Existing valid saved snippet.</param>
    /// <param name="name">Replacement name.</param>
    /// <param name="category">Replacement category.</param>
    /// <param name="body">Replacement plain-text body.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated snippet, or null with an explanation.</returns>
    internal static NotebookSnippet? Edit(NotebookSnippet? original, string? name, string? category, string? body, out string error)
    {
        error = "";
        if (original is not { IsValid: true } || BuiltIn.Any(item => item.Id == original.Id))
        {
            error = "Only saved task-local snippets can be edited.";
            return null;
        }
        var edited = Create(original.Id, name, category, body, out error);
        return edited;
    }

    /// <summary>Reports concise measurements, placeholders and plain-text boundaries for the selected snippet.</summary>
    /// <param name="snippet">Selected snippet.</param>
    /// <param name="isBuiltIn">Whether the snippet is factory-provided and read-only.</param>
    /// <returns>Readable summary shown in the picker and copied on request.</returns>
    internal static string Summary(NotebookSnippet? snippet, bool isBuiltIn)
    {
        if (snippet is not { IsValid: true }) return "No snippet selected.";
        string[] placeholders = Placeholders(snippet.Body);
        string placeholderText = placeholders.Length == 0 ? "no placeholders" :
            "placeholders: " + string.Join(", ", placeholders);
        return $"{snippet.Name} · {snippet.Category} · {(isBuiltIn ? "Built-in" : "Saved for this task")} · " +
            $"{snippet.Body.Length:N0} source units · {placeholderText} · Plain text only; insertion requires a verified active notebook selection and never executes commands.";
    }

    private static bool HasMalformedPlaceholder(string body)
    {
        // Any remaining double-brace token that is not a valid placeholder is reported instead of silently ignored.
        foreach (Match match in Regex.Matches(body, @"\{\{[^{}]*\}\}", RegexOptions.CultureInvariant))
        {
            if (!PlaceholderPattern.IsMatch(match.Value))
                return true;
        }
        return false;
    }
}
