using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Settings;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Extensions.Tables;

namespace Lockdown_and_Focus.Writing;

/// <summary>Canonical document export format names, extensions and file filters.</summary>
internal static class DocumentExportFormats
{
    /// <summary>Exact Markdown source export.</summary>
    internal const string Markdown = "Markdown";
    /// <summary>Self-contained printable HTML document.</summary>
    internal const string Html = "HTML";
    /// <summary>Built-in-font PDF document.</summary>
    internal const string Pdf = "PDF";
    /// <summary>Minimal Open XML WordprocessingML document.</summary>
    internal const string Docx = "DOCX";

    /// <summary>Ordered format choices shown in the export dialog.</summary>
    internal static readonly string[] All = { Markdown, Html, Pdf, Docx };

    /// <summary>Normalizes a format name or common alias to a canonical choice.</summary>
    /// <param name="value">Entered or stored format name.</param>
    /// <returns>Canonical format name, or an empty string when unsupported.</returns>
    internal static string Canonical(string? value) => (value ?? "").Trim().ToUpperInvariant() switch
    {
        "MD" or "MARKDOWN" => Markdown,
        "HTM" or "HTML" => Html,
        "PDF" => Pdf,
        "DOCX" or "WORD" => Docx,
        _ => ""
    };

    /// <summary>Returns the conventional filename extension for a canonical format.</summary>
    /// <param name="format">Canonical format name.</param>
    /// <returns>Extension without a leading dot, or an empty string when unsupported.</returns>
    internal static string Extension(string? format) => Canonical(format) switch
    {
        Markdown => "md",
        Html => "html",
        Pdf => "pdf",
        Docx => "docx",
        _ => ""
    };

    /// <summary>Returns the save-dialog filter for a canonical format.</summary>
    /// <param name="format">Canonical format name.</param>
    /// <returns>Filter text for a native save dialog.</returns>
    internal static string Filter(string? format) => Canonical(format) switch
    {
        Markdown => "Markdown document (*.md)|*.md",
        Html => "HTML document (*.html)|*.html",
        Pdf => "PDF document (*.pdf)|*.pdf",
        Docx => "Word document (*.docx)|*.docx",
        _ => "All files (*.*)|*.*"
    };
}

/// <summary>Saved output preset for formatted notebook export and its printable settings.</summary>
/// <param name="Id">Stable profile identifier; built-in identities are fixed.</param>
/// <param name="Name">Display name.</param>
/// <param name="Format">Canonical Markdown, HTML, PDF or DOCX format.</param>
/// <param name="MarginMillimeters">Page margin in millimetres, 5–50.</param>
/// <param name="BodyFont">Local font family name for body text.</param>
/// <param name="HeadingFont">Local font family name for headings.</param>
/// <param name="CodeFont">Local font family name for code blocks.</param>
/// <param name="BodyPointSize">Body text size in points, 8–24.</param>
/// <param name="HeadingPointSize">Heading size in points, 10–36.</param>
/// <param name="LineSpacing">Line height multiplier, 1–2.5.</param>
/// <param name="IncludePageHeadings">Whether selected page titles are included in the output.</param>
/// <param name="PageBreakBetweenPages">Whether each selected page starts on a new output page where supported.</param>
/// <param name="IncludePrivateComments">Explicit opt-in for source HTML comments and private passage comments.</param>
/// <param name="IncludeTaskMetadata">Explicit opt-in for task name metadata; excluded by default.</param>
internal sealed record DocumentExportProfile(
    Guid Id,
    string Name,
    string Format,
    double MarginMillimeters,
    string BodyFont,
    string HeadingFont,
    string CodeFont,
    double BodyPointSize,
    double HeadingPointSize,
    double LineSpacing,
    bool IncludePageHeadings,
    bool PageBreakBetweenPages,
    bool IncludePrivateComments,
    bool IncludeTaskMetadata)
{
    /// <summary>Checks every bounded output setting and canonical format name.</summary>
    internal bool IsValid => Id != Guid.Empty && !string.IsNullOrWhiteSpace(Name) && Name == Name.Trim() &&
        DocumentExportFormats.Canonical(Format) == Format && Format.Length > 0 &&
        double.IsFinite(MarginMillimeters) && MarginMillimeters is >= 5 and <= 50 &&
        WorkspaceTypography.IsFamilyName(BodyFont) && WorkspaceTypography.IsFamilyName(HeadingFont) &&
        WorkspaceTypography.IsFamilyName(CodeFont) &&
        double.IsFinite(BodyPointSize) && BodyPointSize is >= 8 and <= 24 &&
        double.IsFinite(HeadingPointSize) && HeadingPointSize is >= 10 and <= 36 &&
        double.IsFinite(LineSpacing) && LineSpacing is >= 1 and <= 2.5;

    /// <summary>Readable one-line profile summary used in pickers and copied details.</summary>
    public string Summary => $"{Name} · {Format} · {MarginMillimeters.ToString("0.#", CultureInfo.InvariantCulture)} mm margins · " +
        $"{BodyPointSize.ToString("0.#", CultureInfo.InvariantCulture)} pt {BodyFont} body · " +
        $"{HeadingPointSize.ToString("0.#", CultureInfo.InvariantCulture)} pt {HeadingFont} headings · " +
        $"{LineSpacing.ToString("0.##", CultureInfo.InvariantCulture)} line spacing" +
        (IncludePageHeadings ? " · page headings" : "") + (PageBreakBetweenPages ? " · new page per page" : "") +
        (IncludePrivateComments ? " · comments included" : "") + (IncludeTaskMetadata ? " · task metadata included" : "");
}

/// <summary>Factory and saved document export profile catalogue helpers.</summary>
internal static class DocumentExportProfiles
{
    /// <summary>Factory profiles for study sheets, research reports, handouts and plain Markdown.</summary>
    internal static IReadOnlyList<DocumentExportProfile> BuiltIn { get; } = Array.AsReadOnly(new[]
    {
        new DocumentExportProfile(Guid.Parse("d0c5e17e-0080-4a11-a008-000000000001"), "Study sheet", DocumentExportFormats.Html,
            16, "Segoe UI", "Segoe UI", "Consolas", 10.5, 18, 1.35, true, true, false, false),
        new DocumentExportProfile(Guid.Parse("d0c5e17e-0080-4a11-a008-000000000002"), "Research report", DocumentExportFormats.Pdf,
            20, "Georgia", "Segoe UI", "Consolas", 10.5, 20, 1.45, true, true, false, false),
        new DocumentExportProfile(Guid.Parse("d0c5e17e-0080-4a11-a008-000000000003"), "Review handout", DocumentExportFormats.Docx,
            14, "Segoe UI", "Segoe UI", "Consolas", 10, 16, 1.25, true, true, false, false),
        new DocumentExportProfile(Guid.Parse("d0c5e17e-0080-4a11-a008-000000000004"), "Plain Markdown", DocumentExportFormats.Markdown,
            10, "Segoe UI", "Segoe UI", "Consolas", 11, 18, 1.4, false, false, false, false)
    });

    /// <summary>Validates a single profile with a visible reason.</summary>
    /// <param name="profile">Profile to validate.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>True when the profile can be used for export or saved.</returns>
    internal static bool Validate(DocumentExportProfile? profile, out string error)
    {
        error = "";
        if (profile is null)
        {
            error = "Choose an output profile.";
            return false;
        }
        if (!profile.IsValid)
        {
            error = "Check profile name, format, margins (5–50 mm), local font family names, body size (8–24 pt), heading size (10–36 pt) and line spacing (1–2.5).";
            return false;
        }
        return true;
    }

    /// <summary>Validates a saved profile catalogue, excluding fixed built-in identities.</summary>
    /// <param name="saved">Candidate saved profiles.</param>
    /// <returns>True when every saved profile is valid and identities and names are unique.</returns>
    internal static bool ValidCatalogue(DocumentExportProfile[]? saved) =>
        saved is not null && saved.All(profile => profile is { IsValid: true }) &&
        saved.All(profile => BuiltIn.All(factory => factory.Id != profile.Id)) &&
        saved.Select(profile => profile.Id).Distinct().Count() == saved.Length &&
        saved.Select(profile => profile.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == saved.Length &&
        saved.All(profile => BuiltIn.All(factory => !string.Equals(factory.Name, profile.Name, StringComparison.OrdinalIgnoreCase)));

    /// <summary>Compares two saved catalogues in stored order for stale-snapshot checks.</summary>
    /// <param name="first">Original saved catalogue.</param>
    /// <param name="second">Current saved catalogue.</param>
    /// <returns>True when every stored field matches exactly.</returns>
    internal static bool SameCatalogue(DocumentExportProfile[]? first, DocumentExportProfile[]? second) =>
        first is not null && second is not null && first.SequenceEqual(second);

    /// <summary>Returns built-in profiles followed by saved profiles.</summary>
    /// <param name="saved">Saved catalogue.</param>
    /// <returns>Selectable profile list.</returns>
    internal static DocumentExportProfile[] All(DocumentExportProfile[]? saved) =>
        BuiltIn.Concat(saved ?? Array.Empty<DocumentExportProfile>()).ToArray();

    /// <summary>Reports whether a profile identity is factory-provided and read-only.</summary>
    /// <param name="id">Profile identity.</param>
    /// <returns>True for built-in profiles.</returns>
    internal static bool IsBuiltIn(Guid id) => BuiltIn.Any(profile => profile.Id == id);

    /// <summary>Returns an independent editable copy of a profile under a fresh identity.</summary>
    /// <param name="source">Profile to copy.</param>
    /// <param name="name">New display name.</param>
    /// <param name="format">Canonical output format.</param>
    /// <returns>Profile with a new identity and edited fields.</returns>
    internal static DocumentExportProfile CopyAs(DocumentExportProfile source, string name, string format) =>
        source with { Id = Guid.NewGuid(), Name = name.Trim(), Format = DocumentExportFormats.Canonical(format) };
}

/// <summary>Explicit document export input; all content comes from the supplied local snapshot.</summary>
/// <param name="TaskName">Current task identity, used only when metadata inclusion is explicitly selected.</param>
/// <param name="Profile">Validated output preset.</param>
/// <param name="Pages">Selected pages in original order.</param>
/// <param name="Comments">Private passage comments considered only when explicitly included.</param>
/// <param name="ExportedAt">Local timestamp used only when metadata inclusion is explicitly selected.</param>
internal sealed record DocumentExportRequest(
    string TaskName,
    DocumentExportProfile Profile,
    NotebookPage[] Pages,
    PassageComment[] Comments,
    DateTimeOffset ExportedAt);

/// <summary>Complete exported document bytes, preview, warnings and summary.</summary>
/// <param name="Format">Canonical output format.</param>
/// <param name="Extension">Filename extension without a dot.</param>
/// <param name="Bytes">Encoded document content ready for explicit destination writing.</param>
/// <param name="PreviewText">Readable preview; exact cleaned Markdown for Markdown output.</param>
/// <param name="Summary">Counts and settings summary.</param>
/// <param name="Warnings">Reported unsupported constructs, missing assets, substitutions and exclusions.</param>
internal sealed record DocumentExportResult(string Format, string Extension, byte[] Bytes, string PreviewText, string Summary, string[] Warnings);

/// <summary>Pure formatted document export pipeline for Markdown, HTML, PDF and DOCX.</summary>
/// <remarks>Export never edits notebook source, never fetches remote resources and never launches external applications.</remarks>
internal static class DocumentExport
{
    private static readonly Regex ImagePattern = new(@"!\[([^\]]*)\]\(([^)\s]+)(?:\s+""[^""]*"")?\)", RegexOptions.CultureInvariant);
    private static readonly Regex RawHtmlPattern = new(@"<[A-Za-z!/][^>]*>", RegexOptions.CultureInvariant);
    private static readonly Regex TableSeparatorPattern = new(@"^\s*\|?\s*:?-{3,}:?\s*(\|\s*:?-{3,}:?\s*)+\|?\s*$", RegexOptions.CultureInvariant);
    private static readonly MarkdownPipeline HtmlPipeline = CreateHtmlPipeline();

    private sealed record PreparedPage(NotebookPage Page, string Text, string[] SourceComments);

    private sealed record ExportBlock(string Kind, string Text);

    private static MarkdownPipeline CreateHtmlPipeline()
    {
        var builder = new MarkdownPipelineBuilder()
            .UsePipeTables(new PipeTableOptions { UseGfmRules = true })
            .UseTaskLists()
            .UseEmphasisExtras(EmphasisExtraOptions.Strikethrough)
            .UseAutoLinks()
            .DisableHtml();
        return builder.Build();
    }

    /// <summary>Builds one formatted document from an explicit local snapshot without writing files.</summary>
    /// <param name="request">Valid profile, selected pages and metadata options.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Export result when validation succeeds; otherwise null.</returns>
    internal static DocumentExportResult? Build(DocumentExportRequest? request, out string error)
    {
        error = "";
        if (request is null)
        {
            error = "No export request was supplied.";
            return null;
        }
        var profile = request.Profile;
        if (!DocumentExportProfiles.Validate(profile, out error))
            return null;
        NotebookPage[] pages = request.Pages ?? Array.Empty<NotebookPage>();
        if (pages.Length == 0)
        {
            error = "Select at least one notebook page to export.";
            return null;
        }
        if (pages.Any(page => page is not { IsValid: true }))
        {
            error = "One or more selected notebook pages are invalid. Reopen document export.";
            return null;
        }
        if (pages.Select(page => page.Id).Distinct().Count() != pages.Length)
        {
            error = "One or more selected notebook pages are duplicated. Reopen document export.";
            return null;
        }

        var warnings = new List<string>();
        var warningSet = new HashSet<string>(StringComparer.Ordinal);
        void Warn(string message)
        {
            if (message.Length > 0 && warningSet.Add(message))
                warnings.Add(message);
        }

        var prepared = new List<PreparedPage>();
        foreach (NotebookPage page in pages)
        {
            string clean = StripHtmlComments(page.Text ?? "", out string[] sourceComments, out bool unclosed);
            if (unclosed)
                Warn("Page '" + page.Title + "' has an unclosed HTML comment; the remainder of that comment was omitted.");
            prepared.Add(new PreparedPage(page, clean, sourceComments));
            ScanConstructs(clean, page.Title, Warn);
        }

        Guid[] selectedIds = pages.Select(page => page.Id).ToArray();
        PassageComment[] comments = (request.Comments ?? Array.Empty<PassageComment>())
            .Where(comment => comment is { IsValid: true } && selectedIds.Contains(comment.PageId))
            .ToArray();
        bool includeComments = profile.IncludePrivateComments;
        bool includeMetadata = profile.IncludeTaskMetadata;
        string format = profile.Format;
        string taskName = (request.TaskName ?? "").Trim();
        string exportTime = request.ExportedAt.ToString("u", CultureInfo.InvariantCulture);
        string title = pages[0].Title;

        byte[] bytes;
        string preview;
        if (format == DocumentExportFormats.Markdown)
        {
            string text = BuildMarkdown(prepared, profile, comments, includeComments, includeMetadata, taskName, exportTime, Warn);
            bytes = new UTF8Encoding(false).GetBytes(text);
            preview = text;
        }
        else if (format == DocumentExportFormats.Html)
        {
            string html = BuildHtml(prepared, profile, comments, includeComments, includeMetadata, taskName, exportTime, Warn);
            bytes = new UTF8Encoding(false).GetBytes(html);
            preview = BuildPlainPreview(prepared, profile, comments, includeComments);
        }
        else if (format == DocumentExportFormats.Pdf)
        {
            Warn("PDF output uses built-in PDF font substitutes and does not embed local font files; unsupported characters are replaced.");
            bytes = BuildPdf(prepared, profile, comments, includeComments, includeMetadata, taskName, exportTime, out preview, Warn);
        }
        else
        {
            Warn("DOCX output uses basic headings, paragraphs, lists, quotes and code blocks; tables and images are shown as plain text.");
            bytes = BuildDocx(prepared, profile, comments, includeComments, includeMetadata, taskName, exportTime);
            preview = BuildPlainPreview(prepared, profile, comments, includeComments);
        }

        string commentSummary = includeComments
            ? (comments.Length + prepared.Sum(page => page.SourceComments.Length)).ToString("N0", CultureInfo.InvariantCulture) + " comment(s) included"
            : (comments.Length + prepared.Sum(page => page.SourceComments.Length)).ToString("N0", CultureInfo.InvariantCulture) + " comment(s) excluded by default";
        string summary = $"{format} · {pages.Length:N0} page(s) · {profile.MarginMillimeters.ToString("0.#", CultureInfo.InvariantCulture)} mm margins · " +
            $"{profile.BodyPointSize.ToString("0.#", CultureInfo.InvariantCulture)} pt {profile.BodyFont} body · " +
            $"{profile.HeadingPointSize.ToString("0.#", CultureInfo.InvariantCulture)} pt {profile.HeadingFont} headings · " +
            $"{profile.LineSpacing.ToString("0.##", CultureInfo.InvariantCulture)} line spacing · {commentSummary} · {bytes.Length:N0} bytes";
        if (!includeMetadata)
            summary += " · task metadata excluded";
        return new DocumentExportResult(format, DocumentExportFormats.Extension(format), bytes, preview, summary, warnings.ToArray());
    }

    /// <summary>Strips HTML comments outside fenced code while retaining source line endings and reporting unclosed comments.</summary>
    /// <param name="source">Original Markdown page.</param>
    /// <param name="extracted">Trimmed comment texts in first-appearance order.</param>
    /// <param name="unclosed">True when a comment started without a closing marker.</param>
    /// <returns>Copy with hidden comments removed; code fence contents are untouched.</returns>
    internal static string StripHtmlComments(string? source, out string[] extracted, out bool unclosed)
    {
        string text = source ?? "";
        var comments = new List<string>();
        var output = new StringBuilder();
        var comment = new StringBuilder();
        bool inComment = false;
        char fence = '\0';
        int fenceLength = 0;
        unclosed = false;
        foreach (var (line, ending) in SplitLines(text))
        {
            string trimmed = line.TrimStart(' ');
            if (!inComment)
            {
                bool fenceLine = false;
                if (fence == '\0')
                {
                    if (line.Length - trimmed.Length <= 3 && TryFenceStart(trimmed, out char open, out int count))
                    {
                        fence = open;
                        fenceLength = count;
                        fenceLine = true;
                    }
                }
                else if (line.Length - trimmed.Length <= 3 && TryFenceEnd(trimmed, fence, fenceLength))
                {
                    fence = '\0';
                    fenceLine = true;
                }
                if (fence != '\0' || fenceLine)
                {
                    output.Append(line).Append(ending);
                    continue;
                }
            }
            int position = 0;
            while (position < line.Length)
            {
                if (!inComment)
                {
                    int start = line.IndexOf("<!--", position, StringComparison.Ordinal);
                    if (start < 0)
                    {
                        output.Append(line, position, line.Length - position);
                        position = line.Length;
                    }
                    else
                    {
                        output.Append(line, position, start - position);
                        inComment = true;
                        position = start + 4;
                    }
                }
                else
                {
                    int end = line.IndexOf("-->", position, StringComparison.Ordinal);
                    if (end < 0)
                    {
                        comment.Append(line, position, line.Length - position);
                        position = line.Length;
                    }
                    else
                    {
                        comment.Append(line, position, end - position);
                        string value = comment.ToString().Trim();
                        if (value.Length > 0) comments.Add(value);
                        comment.Clear();
                        inComment = false;
                        position = end + 3;
                    }
                }
            }
            if (inComment)
                comment.Append('\n');
            output.Append(ending);
        }
        if (inComment)
        {
            unclosed = true;
            comment.Clear();
        }
        extracted = comments.ToArray();
        return output.ToString();
    }

    private static IEnumerable<(string Line, string Ending)> SplitLines(string text)
    {
        int index = 0;
        while (index < text.Length)
        {
            int start = index;
            while (index < text.Length && text[index] is not ('\r' or '\n')) index++;
            string line = text[start..index];
            string ending = "";
            if (index < text.Length)
            {
                if (text[index] == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    ending = "\r\n";
                    index += 2;
                }
                else
                {
                    ending = text[index].ToString();
                    index++;
                }
            }
            yield return (line, ending);
        }
    }

    private static bool TryFenceStart(string trimmed, out char fence, out int count)
    {
        fence = '\0';
        count = 0;
        if (trimmed.Length < 3 || trimmed[0] is not ('`' or '~')) return false;
        char fenceCharacter = trimmed[0];
        fence = fenceCharacter;
        count = trimmed.TakeWhile(character => character == fenceCharacter).Count();
        return count >= 3;
    }

    private static bool TryFenceEnd(string trimmed, char fence, int length)
    {
        if (trimmed.Length < length || trimmed[0] != fence) return false;
        int count = trimmed.TakeWhile(character => character == fence).Count();
        return count >= length && string.IsNullOrWhiteSpace(trimmed[count..]);
    }

    private static string TransformOutsideFences(string source, Func<string, string> transform)
    {
        var output = new StringBuilder();
        char fence = '\0';
        int fenceLength = 0;
        foreach (var (line, ending) in SplitLines(source))
        {
            string trimmed = line.TrimStart(' ');
            bool fenceLine = false;
            if (fence == '\0')
            {
                if (line.Length - trimmed.Length <= 3 && TryFenceStart(trimmed, out char open, out int count))
                {
                    fence = open;
                    fenceLength = count;
                    fenceLine = true;
                }
            }
            else if (line.Length - trimmed.Length <= 3 && TryFenceEnd(trimmed, fence, fenceLength))
            {
                fence = '\0';
                fenceLine = true;
            }
            if (fence != '\0' || fenceLine)
                output.Append(line);
            else
                output.Append(transform(line));
            output.Append(ending);
        }
        return output.ToString();
    }

    private static void ScanConstructs(string text, string pageTitle, Action<string> warn)
    {
        var images = new List<(string Alt, string Target)>();
        TransformOutsideFences(text, line =>
        {
            foreach (Match match in ImagePattern.Matches(line))
                images.Add((match.Groups[1].Value, match.Groups[2].Value));
            return line;
        });
        foreach (var (alt, target) in images)
        {
            if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                warn("Remote image not fetched: " + target);
            else if (Path.IsPathFullyQualified(target) && !File.Exists(target))
                warn("Missing local image: " + target);
            else
                warn("Local image reference not embedded: " + target);
        }
        int rawHtml = 0;
        TransformOutsideFences(text, line =>
        {
            foreach (Match match in RawHtmlPattern.Matches(line))
            {
                string tag = match.Value;
                if (tag.StartsWith("<http:", StringComparison.OrdinalIgnoreCase) || tag.StartsWith("<https:", StringComparison.OrdinalIgnoreCase) ||
                    tag.StartsWith("<mailto:", StringComparison.OrdinalIgnoreCase) || tag.Contains('@'))
                    continue;
                rawHtml++;
            }
            return line;
        });
        if (rawHtml > 0)
            warn("Raw HTML tags are escaped or shown as text (" + rawHtml.ToString("N0", CultureInfo.InvariantCulture) + " in page '" + pageTitle + "').");
        bool table = false;
        foreach (var (line, _) in SplitLines(text))
        {
            if (TableSeparatorPattern.IsMatch(line) && line.Contains('|'))
            {
                table = true;
                break;
            }
        }
        if (table)
            warn("Pipe tables are rendered in HTML; PDF and DOCX show table rows as plain text.");
    }

    private static string ReplaceImagesForFormatted(string source) =>
        TransformOutsideFences(source, line => ImagePattern.Replace(line, match =>
        {
            string alt = match.Groups[1].Value.Trim();
            return alt.Length == 0 ? "[Image not embedded]" : "[Image not embedded: " + alt + "]";
        }));

    private static string BuildMarkdown(List<PreparedPage> pages, DocumentExportProfile profile,
        PassageComment[] comments, bool includeComments, bool includeMetadata, string taskName, string exportTime,
        Action<string> warn)
    {
        var output = new StringBuilder();
        if (includeMetadata)
        {
            output.Append("---\n");
            if (taskName.Length > 0)
                output.Append("task: \"").Append(taskName.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)).Append("\"\n");
            output.Append("exported: \"").Append(exportTime).Append("\"\n---\n\n");
        }
        for (int index = 0; index < pages.Count; index++)
        {
            PreparedPage page = pages[index];
            if (index > 0)
                output.Append(profile.PageBreakBetweenPages ? "\n\n---\n\n" : "\n\n");
            if (profile.IncludePageHeadings)
                output.Append("# ").Append(page.Page.Title).Append("\n\n");
            output.Append(page.Text);
            if (page.Text.Length > 0 && !page.Text.EndsWith('\n'))
                output.Append('\n');
        }
        if (includeComments)
        {
            var appendix = new StringBuilder();
            foreach (PreparedPage page in pages)
            {
                foreach (string comment in page.SourceComments)
                    appendix.Append("\n\n### Source comment · ").Append(page.Page.Title).Append("\n\n").Append(comment);
                foreach (PassageComment comment in comments.Where(item => item.PageId == page.Page.Id))
                {
                    appendix.Append("\n\n### Passage comment · ").Append(page.Page.Title).Append(comment.Resolved ? " · Resolved" : " · Open").Append("\n\n");
                    appendix.Append(comment.Note);
                    if (comment.Excerpt.Length > 0)
                        appendix.Append("\n\nExcerpt: ").Append(comment.Excerpt);
                    if (comment.Anchor.Length > 0)
                        appendix.Append("\n\nHeading anchor: ").Append(comment.Anchor);
                }
            }
            if (appendix.Length > 0)
                output.Append("\n\n## Private comments\n").Append(appendix).Append('\n');
        }
        return output.ToString();
    }

    private static string BuildHtml(List<PreparedPage> pages, DocumentExportProfile profile,
        PassageComment[] comments, bool includeComments, bool includeMetadata, string taskName, string exportTime,
        Action<string> warn)
    {
        var output = new StringBuilder();
        output.Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n");
        output.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        output.Append("<title>").Append(HtmlEncode(profile.IncludePageHeadings ? pages[0].Page.Title : "Exported document")).Append("</title>\n");
        if (includeMetadata)
        {
            if (taskName.Length > 0)
                output.Append("<meta name=\"task\" content=\"").Append(HtmlEncode(taskName)).Append("\">\n");
            output.Append("<meta name=\"exported\" content=\"").Append(HtmlEncode(exportTime)).Append("\">\n");
        }
        output.Append("<style>\n@page { size: A4; margin: ").Append(profile.MarginMillimeters.ToString("0.##", CultureInfo.InvariantCulture)).Append("mm; }\n");
        output.Append("body { font-family: \"").Append(CssFont(profile.BodyFont)).Append("\", sans-serif; font-size: ")
            .Append(profile.BodyPointSize.ToString("0.##", CultureInfo.InvariantCulture)).Append("pt; line-height: ")
            .Append(profile.LineSpacing.ToString("0.##", CultureInfo.InvariantCulture)).Append("; margin: 0 auto; max-width: 900px; padding: ")
            .Append(profile.MarginMillimeters.ToString("0.##", CultureInfo.InvariantCulture)).Append("mm; }\n");
        output.Append("h1, h2, h3, h4, h5, h6 { font-family: \"").Append(CssFont(profile.HeadingFont)).Append("\", sans-serif; line-height: 1.2; }\n");
        output.Append("h1 { font-size: ").Append(profile.HeadingPointSize.ToString("0.##", CultureInfo.InvariantCulture)).Append("pt; }\n");
        output.Append("h2 { font-size: ").Append((profile.HeadingPointSize * 0.85).ToString("0.##", CultureInfo.InvariantCulture)).Append("pt; }\n");
        output.Append("h3, h4, h5, h6 { font-size: ").Append((profile.HeadingPointSize * 0.75).ToString("0.##", CultureInfo.InvariantCulture)).Append("pt; }\n");
        output.Append("pre, code { font-family: \"").Append(CssFont(profile.CodeFont)).Append("\", monospace; }\n");
        output.Append("pre { white-space: pre-wrap; overflow-wrap: anywhere; padding: 8pt; border: 1px solid #999; }\n");
        output.Append("blockquote { border-left: 3pt solid #999; margin-left: 0; padding-left: 10pt; }\n");
        output.Append("table { border-collapse: collapse; } th, td { border: 1px solid #999; padding: 3pt 6pt; }\n");
        output.Append(".notebook-page + .notebook-page { page-break-before: always; }\n");
        output.Append(".page-title { margin-top: 0; }\n");
        output.Append("</style>\n</head>\n<body>\n");
        for (int index = 0; index < pages.Count; index++)
        {
            PreparedPage page = pages[index];
            output.Append("<section class=\"notebook-page\"");
            if (profile.PageBreakBetweenPages && index > 0)
                output.Append(" style=\"page-break-before: always;\"");
            output.Append(">\n");
            if (profile.IncludePageHeadings)
                output.Append("<h1 class=\"page-title\">").Append(HtmlEncode(page.Page.Title)).Append("</h1>\n");
            string formatted = ReplaceImagesForFormatted(page.Text);
            output.Append(Markdig.Markdown.ToHtml(formatted, HtmlPipeline)).Append('\n');
            output.Append("</section>\n");
        }
        if (includeComments)
        {
            bool any = pages.Any(page => page.SourceComments.Length > 0 || comments.Any(comment => comment.PageId == page.Page.Id));
            if (any)
            {
                output.Append("<section class=\"private-comments\">\n<h1>Private comments</h1>\n");
                foreach (PreparedPage page in pages)
                {
                    foreach (string comment in page.SourceComments)
                        output.Append("<h2>Source comment · ").Append(HtmlEncode(page.Page.Title)).Append("</h2>\n<p>")
                            .Append(HtmlEncode(comment)).Append("</p>\n");
                    foreach (PassageComment comment in comments.Where(item => item.PageId == page.Page.Id))
                    {
                        output.Append("<h2>Passage comment · ").Append(HtmlEncode(page.Page.Title)).Append(comment.Resolved ? " · Resolved" : " · Open").Append("</h2>\n<p>")
                            .Append(HtmlEncode(comment.Note)).Append("</p>\n");
                        if (comment.Excerpt.Length > 0)
                            output.Append("<p><strong>Excerpt:</strong> ").Append(HtmlEncode(comment.Excerpt)).Append("</p>\n");
                        if (comment.Anchor.Length > 0)
                            output.Append("<p><strong>Heading anchor:</strong> ").Append(HtmlEncode(comment.Anchor)).Append("</p>\n");
                    }
                }
                output.Append("</section>\n");
            }
        }
        output.Append("</body>\n</html>\n");
        return output.ToString();
    }

    private static string BuildPlainPreview(List<PreparedPage> pages, DocumentExportProfile profile,
        PassageComment[] comments, bool includeComments)
    {
        var output = new StringBuilder();
        for (int index = 0; index < pages.Count; index++)
        {
            PreparedPage page = pages[index];
            if (index > 0) output.Append("\n\n");
            if (profile.IncludePageHeadings)
                output.Append("# ").Append(page.Page.Title).Append("\n\n");
            foreach (ExportBlock block in ParseBlocks(ReplaceImagesForFormatted(page.Text)))
            {
                if (block.Kind == "blank") { output.Append('\n'); continue; }
                if (block.Kind.StartsWith("heading", StringComparison.Ordinal))
                    output.Append(block.Text).Append('\n');
                else if (block.Kind == "code")
                    output.Append("    ").Append(block.Text).Append('\n');
                else if (block.Kind == "item")
                    output.Append("• ").Append(block.Text).Append('\n');
                else if (block.Kind == "quote")
                    output.Append("> ").Append(block.Text).Append('\n');
                else
                    output.Append(block.Text).Append('\n');
            }
        }
        if (includeComments)
        {
            var appendix = new List<string>();
            foreach (PreparedPage page in pages)
            {
                foreach (string comment in page.SourceComments)
                    appendix.Add("Source comment · " + page.Page.Title + ": " + comment);
                foreach (PassageComment comment in comments.Where(item => item.PageId == page.Page.Id))
                    appendix.Add("Passage comment · " + page.Page.Title + (comment.Resolved ? " · Resolved" : " · Open") + ": " + comment.Note +
                        (comment.Excerpt.Length > 0 ? " | Excerpt: " + comment.Excerpt : ""));
            }
            if (appendix.Count > 0)
                output.Append("\n\nPrivate comments\n").Append(string.Join("\n", appendix)).Append('\n');
        }
        return output.ToString();
    }

    private static List<ExportBlock> ParseBlocks(string text)
    {
        var blocks = new List<ExportBlock>();
        var paragraph = new List<string>();
        bool inFence = false;
        char fence = '\0';
        int fenceLength = 0;
        void FlushParagraph()
        {
            if (paragraph.Count == 0) return;
            blocks.Add(new ExportBlock("paragraph", string.Join(" ", paragraph.Select(PlainInline).Where(value => value.Length > 0))));
            paragraph.Clear();
        }
        foreach (var (line, _) in SplitLines(text.Replace("\r\n", "\n").Replace('\r', '\n')))
        {
            string trimmed = line.Trim();
            if (inFence)
            {
                if (trimmed.Length >= fenceLength && trimmed[0] == fence && trimmed.TakeWhile(character => character == fence).Count() >= fenceLength && string.IsNullOrWhiteSpace(trimmed[fenceLength..]))
                {
                    inFence = false;
                    fence = '\0';
                }
                else
                {
                    blocks.Add(new ExportBlock("code", line));
                }
                continue;
            }
            if (trimmed.Length >= 3 && trimmed[0] is '`' or '~' && trimmed.TakeWhile(character => character == trimmed[0]).Count() >= 3)
            {
                FlushParagraph();
                fence = trimmed[0];
                fenceLength = trimmed.TakeWhile(character => character == fence).Count();
                inFence = true;
                continue;
            }
            if (trimmed.Length == 0)
            {
                FlushParagraph();
                continue;
            }
            if (trimmed.StartsWith('#'))
            {
                int level = trimmed.TakeWhile(character => character == '#').Count();
                if (level is >= 1 and <= 6 && trimmed.Length > level && trimmed[level] == ' ')
                {
                    FlushParagraph();
                    blocks.Add(new ExportBlock("heading" + level, PlainInline(trimmed[(level + 1)..].Trim())));
                    continue;
                }
            }
            if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal) ||
                trimmed.StartsWith("+ ", StringComparison.Ordinal))
            {
                FlushParagraph();
                blocks.Add(new ExportBlock("item", PlainInline(trimmed[2..].Trim())));
                continue;
            }
            if (trimmed.Length > 2 && char.IsDigit(trimmed[0]))
            {
                int marker = trimmed.IndexOf(". ", StringComparison.Ordinal);
                if (marker > 0 && trimmed[..marker].All(character => char.IsDigit(character)))
                {
                    FlushParagraph();
                    blocks.Add(new ExportBlock("item", PlainInline(trimmed[(marker + 2)..].Trim())));
                    continue;
                }
            }
            if (trimmed.StartsWith("> ", StringComparison.Ordinal))
            {
                FlushParagraph();
                blocks.Add(new ExportBlock("quote", PlainInline(trimmed[2..].Trim())));
                continue;
            }
            if (trimmed.StartsWith('|') && trimmed.EndsWith('|') && TableSeparatorPattern.IsMatch(trimmed))
                continue;
            paragraph.Add(trimmed);
        }
        FlushParagraph();
        return blocks;
    }

    private static string PlainInline(string value)
    {
        string text = value ?? "";
        text = Regex.Replace(text, @"!\[([^\]]*)\]\([^)]*\)", match =>
        {
            string alt = match.Groups[1].Value.Trim();
            return alt.Length == 0 ? "[Image not embedded]" : "[Image not embedded: " + alt + "]";
        }, RegexOptions.CultureInvariant);
        text = Regex.Replace(text, @"\[([^\]]+)\]\(([^)]+)\)", "$1 ($2)", RegexOptions.CultureInvariant);
        text = Regex.Replace(text, @"\x60([^\x60]+)\x60", "$1", RegexOptions.CultureInvariant);
        text = Regex.Replace(text, @"\*\*([^*]+)\*\*", "$1", RegexOptions.CultureInvariant);
        text = Regex.Replace(text, @"__([^_]+)__", "$1", RegexOptions.CultureInvariant);
        text = Regex.Replace(text, @"~~([^~]+)~~", "$1", RegexOptions.CultureInvariant);
        text = Regex.Replace(text, @"\|\|([^|]+)\|\|", "$1", RegexOptions.CultureInvariant);
        text = Regex.Replace(text, @"(?<!\*)\*([^*]+)\*(?!\*)", "$1", RegexOptions.CultureInvariant);
        text = Regex.Replace(text, @"(?<!_)_([^_]+)_(?!_)", "$1", RegexOptions.CultureInvariant);
        return text.Replace("\\", "", StringComparison.Ordinal);
    }

    private static string HtmlEncode(string? value) => (value ?? "")
        .Replace("&", "&amp;", StringComparison.Ordinal)
        .Replace("<", "&lt;", StringComparison.Ordinal)
        .Replace(">", "&gt;", StringComparison.Ordinal)
        .Replace("\"", "&quot;", StringComparison.Ordinal)
        .Replace("'", "&#39;", StringComparison.Ordinal);

    private static string CssFont(string value) => value.Replace("\\", "", StringComparison.Ordinal)
        .Replace("\"", "", StringComparison.Ordinal).Replace(";", "", StringComparison.Ordinal).Replace("}", "", StringComparison.Ordinal);

    private static string PdfFontName(string? family, bool bold)
    {
        string value = (family ?? "").ToLowerInvariant();
        bool serif = new[] { "times", "georgia", "cambria", "garamond", "baskerville", "book", "constantia", "serif", "palatino", "alegreya", "fraunces" }.Any(value.Contains);
        bool mono = new[] { "consolas", "courier", "cascadia", "mono", "code", "iosevka" }.Any(value.Contains);
        if (mono) return bold ? "Courier-Bold" : "Courier";
        if (serif) return bold ? "Times-Bold" : "Times-Roman";
        return bold ? "Helvetica-Bold" : "Helvetica";
    }

    private static string PdfSafe(string? value, ref int replaced)
    {
        string text = value ?? "";
        var output = new StringBuilder(text.Length);
        foreach (char character in text)
        {
            switch (character)
            {
                case '\\': output.Append('\\'); output.Append('\\'); break;
                case '(': output.Append("\\("); break;
                case ')': output.Append("\\)"); break;
                case '\t': output.Append("    "); break;
                case '\u2018' or '\u2019': output.Append('\''); break;
                case '\u201C' or '\u201D': output.Append('"'); break;
                case '\u2013' or '\u2014': output.Append('-'); break;
                case '\u2026': output.Append("..."); break;
                case '\u2022': output.Append('-'); break;
                case '\u00A0': output.Append(' '); break;
                default:
                    if (character is >= ' ' and <= '~') output.Append(character);
                    else if (character is >= '\u00A0' and <= '\u00FF') output.Append('?');
                    else { output.Append('?'); replaced++; }
                    break;
            }
        }
        return output.ToString();
    }

    private static IEnumerable<string> PdfWrappedLines(string text, double width, double size, bool mono)
    {
        double charWidth = size * (mono ? 0.6 : 0.53);
        int maxCharacters = Math.Max(8, (int)Math.Floor(width / charWidth));
        if (text.Length == 0)
        {
            yield return "";
            yield break;
        }
        for (int offset = 0; offset < text.Length; offset += maxCharacters)
            yield return text.Substring(offset, Math.Min(maxCharacters, text.Length - offset));
    }

    private static byte[] BuildPdf(List<PreparedPage> pages, DocumentExportProfile profile,
        PassageComment[] comments, bool includeComments, bool includeMetadata, string taskName, string exportTime,
        out string preview, Action<string> warn)
    {
        const double pageWidth = 595.28, pageHeight = 841.89;
        double margin = profile.MarginMillimeters * 72.0 / 25.4;
        double contentWidth = Math.Max(72, pageWidth - 2 * margin);
        double contentTop = pageHeight - margin;
        double bottom = margin;
        string bodyFont = PdfFontName(profile.BodyFont, false);
        string headingFont = PdfFontName(profile.HeadingFont, true);
        string codeFont = "Courier";
        bool bodyMono = bodyFont == "Courier";
        int replaced = 0;
        var pageStreams = new List<StringBuilder>();
        var current = new StringBuilder();
        double y = contentTop;
        void NewPage()
        {
            if (current.Length > 0 || pageStreams.Count == 0)
                pageStreams.Add(current);
            current = new StringBuilder();
            y = contentTop;
        }
        void AddText(string text, double size, bool heading, bool code, double leadingFactor = 1.35)
        {
            double leading = size * leadingFactor;
            string safe = PdfSafe(text, ref replaced);
            bool mono = code || (!heading && bodyMono);
            string resource = heading ? "/F2" : code ? "/F3" : "/F1";
            foreach (string line in PdfWrappedLines(safe, contentWidth, size, mono))
            {
                if (y - leading < bottom - 0.01)
                {
                    NewPage();
                }
                y -= leading;
                double baseline = y + leading * 0.22;
                current.Append("BT ").Append(resource).Append(' ').Append(size.ToString("0.##", CultureInfo.InvariantCulture))
                    .Append(" Tf 1 0 0 1 ").Append(margin.ToString("0.##", CultureInfo.InvariantCulture)).Append(' ')
                    .Append(baseline.ToString("0.##", CultureInfo.InvariantCulture)).Append(" Tm (")
                    .Append(line).Append(") Tj ET\n");
            }
        }
        for (int index = 0; index < pages.Count; index++)
        {
            PreparedPage page = pages[index];
            if (index > 0 && profile.PageBreakBetweenPages)
                NewPage();
            else if (index > 0)
                AddText("", profile.BodyPointSize, false, false);
            if (profile.IncludePageHeadings)
                AddText(page.Page.Title, profile.HeadingPointSize, true, false, 1.2);
            foreach (ExportBlock block in ParseBlocks(ReplaceImagesForFormatted(page.Text)))
            {
                if (block.Kind == "blank") { AddText("", profile.BodyPointSize, false, false); continue; }
                if (block.Kind.StartsWith("heading", StringComparison.Ordinal))
                {
                    int level = block.Kind == "heading1" ? 0 : block.Kind == "heading2" ? 1 : 2;
                    double size = level == 0 ? profile.HeadingPointSize : level == 1 ? profile.HeadingPointSize * 0.82 : profile.HeadingPointSize * 0.7;
                    AddText(block.Text, Math.Max(profile.BodyPointSize, size), true, false, 1.2);
                }
                else if (block.Kind == "code")
                    AddText(block.Text, profile.BodyPointSize * 0.88, false, true);
                else if (block.Kind == "item")
                    AddText("- " + block.Text, profile.BodyPointSize, false, false);
                else if (block.Kind == "quote")
                    AddText("> " + block.Text, profile.BodyPointSize, false, false);
                else
                    AddText(block.Text, profile.BodyPointSize, false, false);
            }
        }
        if (includeComments)
        {
            var commentLines = CollectCommentLines(pages, comments);
            if (commentLines.Count > 0)
            {
                AddText("Private comments", profile.HeadingPointSize, true, false, 1.2);
                foreach (string line in commentLines)
                    AddText(line, profile.BodyPointSize, false, false);
            }
        }
        if (current.Length > 0 || pageStreams.Count == 0)
            pageStreams.Add(current);
        if (pageStreams.Count == 0)
            pageStreams.Add(new StringBuilder());
        if (replaced > 0)
            warn("PDF text replaced " + replaced.ToString("N0", CultureInfo.InvariantCulture) + " unsupported character(s) with '?'.");

        preview = BuildPlainPreview(pages, profile, comments, includeComments);
        var pdf = new StringBuilder();
        pdf.Append("%PDF-1.4\n");
        var objects = new List<string>();
        int pageCount = pageStreams.Count;
        int fontBase = 3 + pageCount * 2;
        var kids = new StringBuilder();
        for (int index = 0; index < pageCount; index++)
        {
            if (index > 0) kids.Append(' ');
            kids.Append((3 + index * 2).ToString(CultureInfo.InvariantCulture)).Append(" 0 R");
        }
        objects.Add("<< /Type /Catalog /Pages 2 0 R >>");
        objects.Add("<< /Type /Pages /Kids [" + kids + "] /Count " + pageCount.ToString(CultureInfo.InvariantCulture) + " >>");
        for (int index = 0; index < pageCount; index++)
        {
            int contentObject = 4 + index * 2;
            objects.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + pageWidth.ToString("0.##", CultureInfo.InvariantCulture) + " " +
                pageHeight.ToString("0.##", CultureInfo.InvariantCulture) + "] /Resources << /Font << /F1 " + fontBase.ToString(CultureInfo.InvariantCulture) +
                " 0 R /F2 " + (fontBase + 1).ToString(CultureInfo.InvariantCulture) + " 0 R /F3 " + (fontBase + 2).ToString(CultureInfo.InvariantCulture) +
                " 0 R >> >> /Contents " + contentObject.ToString(CultureInfo.InvariantCulture) + " 0 R >>");
            string stream = pageStreams[index].ToString();
            objects.Add("<< /Length " + Encoding.ASCII.GetByteCount(stream).ToString(CultureInfo.InvariantCulture) + " >>\nstream\n" + stream + "endstream");
        }
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /" + bodyFont + " /Encoding /WinAnsiEncoding >>");
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /" + headingFont + " /Encoding /WinAnsiEncoding >>");
        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /" + codeFont + " /Encoding /WinAnsiEncoding >>");
        int infoObject = 0;
        if (includeMetadata)
        {
            infoObject = objects.Count + 1;
            string metadata = taskName.Length == 0 ? "" : " /Title (" + PdfSafe(taskName, ref replaced) + ")";
            objects.Add("<< /Producer (Lockdown and Focus) /CreationDate (D:" + DateTimeOffset.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + ")" + metadata + " >>");
        }
        var offsets = new List<int>();
        foreach (string body in objects)
        {
            offsets.Add(pdf.Length);
            pdf.Append((offsets.Count).ToString(CultureInfo.InvariantCulture)).Append(" 0 obj\n").Append(body).Append("\nendobj\n");
        }
        int xref = pdf.Length;
        pdf.Append("xref\n0 ").Append((objects.Count + 1).ToString(CultureInfo.InvariantCulture)).Append("\n0000000000 65535 f \n");
        foreach (int offset in offsets)
            pdf.Append(offset.ToString("0000000000", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        pdf.Append("trailer\n<< /Size ").Append((objects.Count + 1).ToString(CultureInfo.InvariantCulture)).Append(" /Root 1 0 R");
        if (infoObject > 0) pdf.Append(" /Info ").Append(infoObject.ToString(CultureInfo.InvariantCulture)).Append(" 0 R");
        pdf.Append(" >>\nstartxref\n").Append(xref.ToString(CultureInfo.InvariantCulture)).Append("\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    private static byte[] BuildDocx(List<PreparedPage> pages, DocumentExportProfile profile,
        PassageComment[] comments, bool includeComments, bool includeMetadata, string taskName, string exportTime)
    {
        var body = new StringBuilder();
        void Paragraph(string style, string text, bool pageBreak = false)
        {
            if (pageBreak)
                body.Append("<w:p><w:r><w:br w:type=\"page\"/></w:r></w:p>");
            body.Append("<w:p><w:pPr><w:pStyle w:val=\"").Append(style).Append("\"/></w:pPr><w:r><w:t xml:space=\"preserve\">")
                .Append(XmlEscape(text)).Append("</w:t></w:r></w:p>");
        }
        for (int index = 0; index < pages.Count; index++)
        {
            PreparedPage page = pages[index];
            if (index > 0 && profile.PageBreakBetweenPages)
                Paragraph("Normal", "", pageBreak: true);
            if (profile.IncludePageHeadings)
                Paragraph("Heading1", page.Page.Title);
            foreach (ExportBlock block in ParseBlocks(ReplaceImagesForFormatted(page.Text)))
            {
                if (block.Kind == "blank") { Paragraph("Normal", ""); continue; }
                if (block.Kind.StartsWith("heading", StringComparison.Ordinal))
                {
                    string style = block.Kind is "heading1" or "heading2" ? "Heading1" : block.Kind == "heading3" ? "Heading2" : "Heading3";
                    Paragraph(style, block.Text);
                }
                else if (block.Kind == "code") Paragraph("Code", block.Text);
                else if (block.Kind == "item") Paragraph("Normal", "• " + block.Text);
                else if (block.Kind == "quote") Paragraph("Quote", block.Text);
                else Paragraph("Normal", block.Text);
            }
        }
        if (includeComments)
        {
            var commentLines = CollectCommentLines(pages, comments);
            if (commentLines.Count > 0)
            {
                Paragraph("Heading1", "Private comments");
                foreach (string line in commentLines)
                    Paragraph("Normal", line);
            }
        }
        string sect = "<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"" + Twips(profile.MarginMillimeters) +
            "\" w:right=\"" + Twips(profile.MarginMillimeters) + "\" w:bottom=\"" + Twips(profile.MarginMillimeters) +
            "\" w:left=\"" + Twips(profile.MarginMillimeters) + "\" w:header=\"720\" w:footer=\"720\" w:gutter=\"0\"/></w:sectPr>";
        string document = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
            "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>" + body + sect + "</w:body></w:document>";
        string styles = BuildDocxStyles(profile);
        string contentTypes = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
            "<Override PartName=\"/word/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/>" +
            (includeMetadata ? "<Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>" : "") +
            "</Types>";
        string rootRels = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
            (includeMetadata ? "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"docProps/core.xml\"/>" : "") +
            "</Relationships>";
        string documentRels = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
            "</Relationships>";
        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            AddZipEntry(archive, "[Content_Types].xml", contentTypes);
            AddZipEntry(archive, "_rels/.rels", rootRels);
            AddZipEntry(archive, "word/document.xml", document);
            AddZipEntry(archive, "word/styles.xml", styles);
            AddZipEntry(archive, "word/_rels/document.xml.rels", documentRels);
            if (includeMetadata)
            {
                string core = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
                    "<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" " +
                    "xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\">" +
                    (taskName.Length > 0 ? "<dc:title>" + XmlEscape(taskName) + "</dc:title>" : "") +
                    "<dc:creator>Lockdown and Focus</dc:creator><dc:description>Exported " + XmlEscape(exportTime) + "</dc:description></cp:coreProperties>";
                AddZipEntry(archive, "docProps/core.xml", core);
            }
        }
        return memory.ToArray();
    }

    private static string BuildDocxStyles(DocumentExportProfile profile)
    {
        string bodyFont = XmlEscape(profile.BodyFont);
        string headingFont = XmlEscape(profile.HeadingFont);
        string codeFont = XmlEscape(profile.CodeFont);
        string bodyHalf = Math.Round(profile.BodyPointSize * 2, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);
        string headingHalf = Math.Round(profile.HeadingPointSize * 2, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);
        string heading2Half = Math.Round(profile.HeadingPointSize * 0.85 * 2, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);
        string heading3Half = Math.Round(profile.HeadingPointSize * 0.72 * 2, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);
        string line = Math.Round(240 * profile.LineSpacing, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
            "<w:styles xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">" +
            "<w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii=\"" + bodyFont + "\" w:hAnsi=\"" + bodyFont + "\"/><w:sz w:val=\"" + bodyHalf + "\"/></w:rPr></w:rPrDefault>" +
            "<w:pPrDefault><w:pPr><w:spacing w:after=\"120\" w:line=\"" + line + "\" w:lineRule=\"auto\"/></w:pPr></w:pPrDefault></w:docDefaults>" +
            "<w:style w:type=\"paragraph\" w:default=\"1\" w:styleId=\"Normal\"><w:name w:val=\"Normal\"/><w:pPr><w:spacing w:after=\"120\" w:line=\"" + line + "\" w:lineRule=\"auto\"/></w:pPr><w:rPr><w:rFonts w:ascii=\"" + bodyFont + "\" w:hAnsi=\"" + bodyFont + "\"/><w:sz w:val=\"" + bodyHalf + "\"/></w:rPr></w:style>" +
            "<w:style w:type=\"paragraph\" w:styleId=\"Heading1\"><w:name w:val=\"heading 1\"/><w:basedOn w:val=\"Normal\"/><w:pPr><w:spacing w:before=\"240\" w:after=\"120\"/></w:pPr><w:rPr><w:rFonts w:ascii=\"" + headingFont + "\" w:hAnsi=\"" + headingFont + "\"/><w:b/><w:sz w:val=\"" + headingHalf + "\"/></w:rPr></w:style>" +
            "<w:style w:type=\"paragraph\" w:styleId=\"Heading2\"><w:name w:val=\"heading 2\"/><w:basedOn w:val=\"Normal\"/><w:pPr><w:spacing w:before=\"200\" w:after=\"100\"/></w:pPr><w:rPr><w:rFonts w:ascii=\"" + headingFont + "\" w:hAnsi=\"" + headingFont + "\"/><w:b/><w:sz w:val=\"" + heading2Half + "\"/></w:rPr></w:style>" +
            "<w:style w:type=\"paragraph\" w:styleId=\"Heading3\"><w:name w:val=\"heading 3\"/><w:basedOn w:val=\"Normal\"/><w:pPr><w:spacing w:before=\"160\" w:after=\"80\"/></w:pPr><w:rPr><w:rFonts w:ascii=\"" + headingFont + "\" w:hAnsi=\"" + headingFont + "\"/><w:b/><w:sz w:val=\"" + heading3Half + "\"/></w:rPr></w:style>" +
            "<w:style w:type=\"paragraph\" w:styleId=\"Code\"><w:name w:val=\"Code\"/><w:basedOn w:val=\"Normal\"/><w:pPr><w:spacing w:after=\"0\" w:line=\"" + line + "\" w:lineRule=\"auto\"/><w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"F2F2F2\"/></w:pPr><w:rPr><w:rFonts w:ascii=\"" + codeFont + "\" w:hAnsi=\"" + codeFont + "\"/><w:sz w:val=\"" + bodyHalf + "\"/></w:rPr></w:style>" +
            "<w:style w:type=\"paragraph\" w:styleId=\"Quote\"><w:name w:val=\"Quote\"/><w:basedOn w:val=\"Normal\"/><w:pPr><w:ind w:left=\"720\"/></w:pPr><w:rPr><w:i/></w:rPr></w:style>" +
            "</w:styles>";
    }

    private static string Twips(double millimeters) =>
        Math.Round(millimeters * 1440.0 / 25.4, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);

    private static void AddZipEntry(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        byte[] bytes = new UTF8Encoding(false).GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static string XmlEscape(string? value) => (value ?? "")
        .Replace("&", "&amp;", StringComparison.Ordinal)
        .Replace("<", "&lt;", StringComparison.Ordinal)
        .Replace(">", "&gt;", StringComparison.Ordinal)
        .Replace("\"", "&quot;", StringComparison.Ordinal)
        .Replace("'", "&apos;", StringComparison.Ordinal);

    private static List<string> CollectCommentLines(List<PreparedPage> pages, PassageComment[] comments)
    {
        var lines = new List<string>();
        foreach (PreparedPage page in pages)
        {
            foreach (string comment in page.SourceComments)
                lines.Add("Source comment · " + page.Page.Title + ": " + comment);
            foreach (PassageComment comment in comments.Where(item => item.PageId == page.Page.Id))
            {
                lines.Add("Passage comment · " + page.Page.Title + (comment.Resolved ? " · Resolved" : " · Open") + ": " + comment.Note +
                    (comment.Excerpt.Length > 0 ? " | Excerpt: " + comment.Excerpt : "") +
                    (comment.Anchor.Length > 0 ? " | Heading anchor: " + comment.Anchor : ""));
            }
        }
        return lines;
    }
}
