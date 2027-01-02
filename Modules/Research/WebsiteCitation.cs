using System.Globalization;
using System.Text.RegularExpressions;

namespace Lockdown_and_Focus.Research;

/// <summary>Explicitly reviewed metadata for an ordinary website page, without inferred authors or dates.</summary>
/// <param name="Author">Explicitly reviewed author text, or empty if unknown.</param>
/// <param name="Title">Required page title.</param>
/// <param name="Website">Optional containing website name.</param>
/// <param name="Publisher">Optional publisher name; duplicate container names are omitted.</param>
/// <param name="Published">Explicitly reviewed publication date text, or empty.</param>
/// <param name="Address">Absolute HTTP or HTTPS page address without credentials.</param>
/// <param name="Accessed">Optional access-date text.</param>
internal sealed record WebsiteCitation(string Author, string Title, string Website, string Publisher, string Published, string Address, string Accessed)
{
    /// <summary>Requires a page title and an absolute HTTP(S) URL.</summary>
    internal bool IsValid => !string.IsNullOrWhiteSpace(Title) && TryAddress(Address, out _);

    /// <summary>Accepts only HTTP(S) addresses without embedded credentials.</summary>
    /// <param name="address">Candidate page address, with surrounding whitespace allowed.</param>
    /// <param name="uri">Parsed absolute address on success, otherwise null.</param>
    /// <returns>True only for HTTP or HTTPS with a host and no embedded credentials.</returns>
    internal static bool TryAddress(string address, out Uri? uri)
    {
        if (Uri.TryCreate(address.Trim(), UriKind.Absolute, out uri) && uri.Scheme is "http" or "https" &&
            !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrEmpty(uri.UserInfo))
            return true;
        uri = null;
        return false;
    }

    /// <summary>Formats a date using MLA month abbreviations.</summary>
    /// <param name="date">Explicitly selected calendar date.</param>
    /// <returns>MLA-style day, abbreviated month and year.</returns>
    internal static string Date(DateTime date)
    {
        string[] months = { "Jan.", "Feb.", "Mar.", "Apr.", "May", "June", "July", "Aug.", "Sept.", "Oct.", "Nov.", "Dec." };
        return date.Day.ToString(CultureInfo.InvariantCulture) + " " + months[date.Month - 1] + " " + date.Year.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Trims metadata and collapses whitespace for a single citation element.</summary>
    /// <param name="value">Reviewed metadata text.</param>
    /// <returns>Normalized single-line metadata.</returns>
    private static string Clean(string value) => Regex.Replace(value.Trim(), @"\s+", " ");
    /// <summary>Adds terminal punctuation only when the supplied element has none.</summary>
    /// <param name="value">Formatted citation element.</param>
    /// <returns>Element ending in a period, question mark or exclamation mark.</returns>
    private static string Sentence(string value) => value.EndsWith('.') || value.EndsWith('?') || value.EndsWith('!') ? value : value + ".";
    /// <summary>Escapes Markdown metacharacters in user-reviewed metadata.</summary>
    /// <param name="value">Normalized metadata text.</param>
    /// <returns>Escaped text suitable for the citation or link label.</returns>
    private static string Escape(string value) => Regex.Replace(value, @"[\\*_{}\[\]<>]", match => "\\" + match.Value);

    /// <summary>Produces an MLA 9 draft, omitting missing optional elements and marking container italics in Markdown.</summary>
    /// <param name="markdown">Whether to escape metadata and mark the containing site in italics.</param>
    /// <returns>Formatted MLA draft, or an empty string when the required title or address is invalid.</returns>
    internal string WorksCited(bool markdown = false)
    {
        if (!IsValid || !TryAddress(Address, out Uri? uri) || uri is null) return "";
        string Format(string value) => markdown ? Escape(Clean(value)) : Clean(value);
        var parts = new List<string>();
        string author = Format(Author), title = Format(Title), site = Format(Website), publisher = Format(Publisher);
        if (author.Length > 0) parts.Add(Sentence(author));
        parts.Add("“" + Sentence(title) + "”");
        var container = new List<string>();
        if (site.Length > 0) container.Add(markdown ? "*" + site + "*" : site);
        if (publisher.Length > 0 && !string.Equals(Clean(Publisher), Clean(Website), StringComparison.OrdinalIgnoreCase))
            container.Add(publisher);
        if (Clean(Published).Length > 0) container.Add(Format(Published));
        container.Add(uri.AbsoluteUri);
        parts.Add(Sentence(string.Join(", ", container)));
        if (Clean(Accessed).Length > 0) parts.Add(Sentence("Accessed " + Format(Accessed)));
        return string.Join(" ", parts);
    }

    /// <summary>Produces a direct Markdown source link instead of a formal citation.</summary>
    /// <returns>Markdown link with escaped title and an absolute URL, or empty for invalid metadata.</returns>
    internal string DirectLink() => IsValid && TryAddress(Address, out Uri? uri) && uri is not null
        ? "[" + Escape(Clean(Title)) + "](<" + uri.AbsoluteUri.Replace("<", "%3C").Replace(">", "%3E") + ">)" : "";
}
