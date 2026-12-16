using System.Security.Cryptography;
using System.Text;

namespace Lockdown_and_Focus;

/// <summary>Optional user-authored fields for one existing resource in a task.</summary>
/// <param name="Category">Free-form classification.</param>
/// <param name="Status">Manual reading state.</param>
/// <param name="Annotation">Private notes excluded from export.</param>
/// <param name="Citation">User-entered bibliography text.</param>
/// <param name="Reviewed">Explicit confirmation for the current citation.</param>
/// <param name="Page">Optional notebook page identity.</param>
internal sealed record ResearchNote(string Category, string Status, string Annotation, string Citation, bool Reviewed, Guid? Page)
{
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
    internal bool Valid => ReadingOrder >= 0 && Locator is not null && Category is not null && States.Contains(Status) && Annotation is not null &&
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
    internal static string Bibliography(IEnumerable<KeyValuePair<string, ResearchNote>> notes) =>
        string.Join(Environment.NewLine + Environment.NewLine, notes.DistinctBy(pair => pair.Key)
            .Where(pair => pair.Value is { Valid: true, Reviewed: true }).Select(pair => pair.Value.Citation.Trim() + (string.IsNullOrWhiteSpace(pair.Value.Locator) ? "" : " · Entered locator · " + pair.Value.Locator.Trim()))
            .OrderBy(text => text, StringComparer.CurrentCultureIgnoreCase));
}
