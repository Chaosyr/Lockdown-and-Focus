using Lockdown_and_Focus.Session;
using System.Security.Cryptography;
using System.Text;

namespace Lockdown_and_Focus.Research;

/// <summary>Optional user-authored fields for one existing resource in a task.</summary>
/// <param name="Category">Free-form classification.</param>
/// <param name="Status">Manual reading state.</param>
/// <param name="Annotation">Private notes excluded from export.</param>
/// <param name="Citation">User-entered bibliography text.</param>
/// <param name="Reviewed">Explicit confirmation for the current citation.</param>
/// <param name="Page">Optional notebook page identity.</param>
internal sealed record ResearchNote(string Category, string Status, string Annotation, string Citation, bool Reviewed, Guid? Page)
{
    /// <summary>Optional reviewed source metadata. Legacy notes use an empty record.</summary>
    public SourceFields Source { get; init; } = new();

    /// <summary>Manual ordering within a reading stage. Zero keeps legacy resources in tab order.</summary>
    public int ReadingOrder { get; init; }

    /// <summary>Maps stored reading states without confusing them with bibliography approval.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string QueueStage => Status switch
    {
        "To read" => "Next",
        "Reading" => "Reading",
        "Read" => "Reviewed",
        _ => ""
    };

    /// <summary>Optional source position typed by the reader. Older records have none.</summary>
    public string Locator { get; init; } = "";

    /// <summary>Separates quoted lines from personal writing and escapes Markdown punctuation.</summary>
    /// <param name="text">Reader-selected passage.</param>
    /// <param name="title">Document title, which may be blank.</param>
    /// <param name="address">Verified source URL.</param>
    /// <param name="date">Local capture date.</param>
    /// <param name="locator">Manually supplied position.</param>
    /// <returns>Notebook Markdown with explicit provenance.</returns>
    internal static string Quotation(string text, string title, string address, DateTime date, string locator)
    {
        static string Literal(string value) => System.Text.RegularExpressions.Regex.Replace(value, @"[!-/:-@\[-`{-~]", m => "\\" + m.Value);
        string lines = string.Join(Environment.NewLine, text.ReplaceLineEndings("\n").Split('\n').Select(line => "> " + Literal(line)));
        string heading = string.IsNullOrWhiteSpace(title) ? "Untitled page" : title.ReplaceLineEndings(" ");
        return "Web quotation" + Environment.NewLine + Environment.NewLine + lines + Environment.NewLine + Environment.NewLine +
            "Source · " + Literal(heading) + " · <" + address.Replace(">", "%3E").Replace("<", "%3C") + "> · Captured " +
            date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) +
            (string.IsNullOrWhiteSpace(locator) ? "" : " · Entered locator · " + Literal(locator.Trim().ReplaceLineEndings(" ")));
    }

    /// <summary>Default view for an unannotated resource.</summary>
    internal static readonly ResearchNote Empty = new("", "", "", "", false, null);

    /// <summary>Allowed manual states including an unspecified state.</summary>
    internal static readonly string[] States = { "", "To read", "Reading", "Read", "Revisit" };

    /// <summary>Whether all stored fields are consistent.</summary>
    internal bool Valid => Source is { Valid: true } && ReadingOrder >= 0 && Locator is not null && Category is not null && States.Contains(Status) && Annotation is not null &&
        Citation is not null && (!Reviewed || !string.IsNullOrWhiteSpace(Citation)) && Page != Guid.Empty;

    /// <summary>Gets an explicit citation review indicator.</summary>
    internal string Completeness => string.IsNullOrWhiteSpace(Citation) ? "Missing" : Reviewed ? "Reviewed" : "Draft";

    /// <summary>Excludes transient windows, blank pages, live navigation and presentation choices.</summary>
    /// <param name="tab">Existing retained entry.</param>
    /// <returns>Opaque task-local lookup key, or null when identity is ambiguous.</returns>
    internal static string? Key(RetainedWorkspaceTab tab)
    {
        if (tab.Kind is not ("configured" or "web") || tab.Target == "about:blank" || !tab.IsValid) return null;
        string name = tab.Configured ? tab.Name : "";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{tab.Kind}:{name.Length}:{name}{tab.Target}")));
    }

    /// <summary>Exports only reviewed citations, once per resource in the selected group.</summary>
    /// <param name="notes">Notes keyed by stable resource identity.</param>
    /// <returns>Plain text with blank lines between entries.</returns>
    internal static string Bibliography(IEnumerable<KeyValuePair<string, ResearchNote>> notes)
    {
        var selected = notes.DistinctBy(pair => pair.Key).Select(pair => pair.Value)
            .Where(note => note is { Valid: true, Reviewed: true }).ToArray();
        string Entry(ResearchNote note) => note.Citation.Trim() +
            (string.IsNullOrWhiteSpace(note.Locator) ? "" : " · Entered locator · " + note.Locator.Trim());
        bool numbered = selected.All(note => note.Source.Style == "IEEE" &&
            int.TryParse(note.Source.Number, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int number) && number > 0 && note.Citation.TrimStart().StartsWith($"[{number}]", StringComparison.Ordinal));
        var ordered = numbered ? selected.OrderBy(note => int.Parse(note.Source.Number, System.Globalization.CultureInfo.InvariantCulture))
            : selected.OrderBy(Entry, StringComparer.CurrentCultureIgnoreCase);
        return string.Join(Environment.NewLine + Environment.NewLine, ordered.Select(Entry));
    }
}

/// <summary>Explicit fields attached to a retained resource. Empty values represent unknown facts.</summary>
/// <param name="Title">Manually checked title.</param>
/// <param name="Author">Name in the desired style and order.</param>
/// <param name="Site">Website or container.</param>
/// <param name="Publisher">Publisher if known.</param>
/// <param name="Published">Publication date as entered.</param>
/// <param name="Accessed">Reader-entered access date.</param>
/// <param name="Edition">Edition label.</param>
/// <param name="Revision">Revision label.</param>
/// <param name="Digest">Optional SHA-256 for explicitly selected bytes.</param>
/// <param name="Style">Draft style, independent of export approval.</param>
/// <param name="Template">Literal format with named fields.</param>
/// <param name="Number">Entered bibliography number for IEEE drafts.</param>
internal sealed record SourceFields(string Title = "", string Author = "", string Site = "", string Publisher = "",
    string Published = "", string Accessed = "", string Edition = "", string Revision = "", string Digest = "",
    string Style = "MLA 9", string Template = "{author} · {title} · {site} · {published} · {url}", string Number = "")
{
    /// <summary>Explicit drafting choices for group resources.</summary>
    internal static readonly string[] Styles = { "MLA 9", "APA", "Chicago", "IEEE", "Custom" };

    /// <summary>Checks the schema before allowing changes to a stored record.</summary>
    internal bool Valid => Styles.Contains(Style) && new[] { Title, Author, Site, Publisher, Published, Accessed,
        Edition, Revision, Digest, Template, Number }.All(value => value is not null) &&
        (Digest.Length == 0 || Digest.Length == 64 && Digest.All(Uri.IsHexDigit));

    /// <summary>Drafts a plain text web reference without inferring missing publication facts.</summary>
    /// <param name="url">Original, unchanged web target.</param>
    /// <returns>Preview, or empty when required inputs are unusable.</returns>
    internal string Draft(string url)
    {
        if (!Valid || string.IsNullOrWhiteSpace(Title) || !WebsiteCitation.TryAddress(url, out _) ||
            url.Any(char.IsControl)) return "";
        static string Parts(params string[] parts) => string.Join(" ", parts.Where(part => part.Length != 0));
        static string End(string text) => text.Length == 0 || ".?!".Contains(text[^1]) ? text : text + ".";
        string version = Parts(Edition, Revision);
        string accessed = Accessed.Length == 0 ? "" : "Accessed " + End(Accessed);
        string quoted = "“" + End(Title) + "”";
        switch (Style)
        {
            case "MLA 9":
                return new WebsiteCitation(Author, Title, Site, Publisher, Published, url, Accessed).WorksCited();
            case "APA":
                string date = "(" + (Published.Length == 0 ? "n.d." : Published) + ").";
                return Parts(Author.Length == 0 ? Parts(End(Title), date) : Parts(End(Author), date, End(Title)),
                    End(version), Site.Equals(Author, StringComparison.OrdinalIgnoreCase) ? "" : End(Site), url);
            case "Chicago":
                return Parts(End(Author), quoted, End(Site), End(version), End(Published), accessed, End(url));
            case "IEEE":
                if (!int.TryParse(Number, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out int number) || number < 1) return "";
                return Parts($"[{number}]", Author.Length == 0 ? "" : Author + ",", quoted, End(Site), End(version),
                    End(Published), accessed, "[Online]. Available:", url);
            case "Custom":
                var values = new Dictionary<string, string>
                {
                    ["title"] = Title, ["author"] = Author, ["site"] = Site, ["publisher"] = Publisher,
                    ["published"] = Published, ["accessed"] = Accessed, ["edition"] = Edition,
                    ["revision"] = Revision, ["url"] = url
                };
                if (!Template.Contains("{url}") || !Template.Contains("{title}")) return "";
                var text = new StringBuilder();
                for (int i = 0; i < Template.Length; i++)
                {
                    if (Template[i] == '}') return "";
                    if (Template[i] != '{') { text.Append(Template[i]); continue; }
                    int end = Template.IndexOf('}', i + 1);
                    if (end < 0 || !values.TryGetValue(Template[(i + 1)..end], out string? value)) return "";
                    text.Append(value);
                    i = end;
                }
                return text.ToString();
            default: return "";
        }
    }

    /// <summary>Suggests a comparison without establishing equivalence or changing identities.</summary>
    /// <param name="left">First original target.</param>
    /// <param name="right">Second original target.</param>
    /// <param name="a">First title.</param>
    /// <param name="b">Second title.</param>
    /// <returns>Reason to compare, or empty.</returns>
    internal static string Similarity(string left, string right, string a, string b)
    {
        if (left == right && WebsiteCitation.TryAddress(left, out _)) return "Exact URL";
        static string Fold(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        string first = Fold(a), second = Fold(b);
        if (first.Length == 0 || second.Length == 0) return "";
        return first == second || Math.Min(first.Length, second.Length) >= 12 &&
            (first.StartsWith(second, StringComparison.Ordinal) || second.StartsWith(first, StringComparison.Ordinal))
            ? "Similar title" : "";
    }

    /// <summary>Previews a non-destructive merge of missing descriptive fields only.</summary>
    /// <param name="other">Candidate chosen by the reader.</param>
    /// <returns>Draft retaining every version-specific and existing value.</returns>
    internal SourceFields Fill(SourceFields other) => this with
    {
        Title = Title.Length == 0 ? other.Title : Title,
        Author = Author.Length == 0 ? other.Author : Author,
        Site = Site.Length == 0 ? other.Site : Site,
        Publisher = Publisher.Length == 0 ? other.Publisher : Publisher
    };
}
