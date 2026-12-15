using System.Globalization;
using System.Text.RegularExpressions;

namespace Lockdown_and_Focus;

/// <summary>Explicitly reviewed metadata for an ordinary website page, without inferred authors or dates.</summary>
internal sealed record WebsiteCitation(string Author, string Title, string Website, string Publisher, string Published, string Address, string Accessed)
{
    /// <summary>Requires a page title and an absolute HTTP(S) URL.</summary>
    internal bool IsValid => !string.IsNullOrWhiteSpace(Title) && TryAddress(Address, out _);

    /// <summary>Accepts only HTTP(S) addresses without embedded credentials.</summary>
    internal static bool TryAddress(string address, out Uri? uri)
    {
        if (Uri.TryCreate(address.Trim(), UriKind.Absolute, out uri) && uri.Scheme is "http" or "https" &&
            !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrEmpty(uri.UserInfo))
            return true;
        uri = null;
        return false;
    }

    /// <summary>Formats a date using MLA month abbreviations.</summary>
    internal static string Date(DateTime date)
    {
        string[] months = { "Jan.", "Feb.", "Mar.", "Apr.", "May", "June", "July", "Aug.", "Sept.", "Oct.", "Nov.", "Dec." };
        return date.Day.ToString(CultureInfo.InvariantCulture) + " " + months[date.Month - 1] + " " + date.Year.ToString(CultureInfo.InvariantCulture);
    }

    private static string Clean(string value) => Regex.Replace(value.Trim(), @"\s+", " ");
    private static string Sentence(string value) => value.EndsWith('.') || value.EndsWith('?') || value.EndsWith('!') ? value : value + ".";
    private static string Escape(string value) => Regex.Replace(value, @"[\\*_{}\[\]<>]", match => "\\" + match.Value);

    /// <summary>Produces an MLA 9 draft, omitting missing optional elements and marking container italics in Markdown.</summary>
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
    internal string DirectLink() => IsValid && TryAddress(Address, out Uri? uri) && uri is not null
        ? "[" + Escape(Clean(Title)) + "](<" + uri.AbsoluteUri.Replace("<", "%3C").Replace(">", "%3E") + ">)" : "";
}
