using Lockdown_and_Focus.Markdown;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Lockdown_and_Focus.Notebook;

/// <summary>One inline Markdown link occurrence with exact original-source bounds.</summary>
/// <param name="Label">Visible link label text.</param>
/// <param name="Target">Trimmed link destination.</param>
/// <param name="Start">UTF-16 offset of the opening bracket.</param>
/// <param name="Length">Exact source length including label and destination.</param>
/// <param name="Line">One-based source line.</param>
internal sealed record NotebookLinkOccurrence(string Label, string Target, int Start, int Length, int Line);

/// <summary>Resolution result for an internal notebook link against the current page set.</summary>
/// <param name="Link">Original link occurrence.</param>
/// <param name="PageId">Parsed stable target page identifier, or null for an external link.</param>
/// <param name="Anchor">Optional heading slug.</param>
/// <param name="PageTitle">Current title of the target page, or a missing-page label.</param>
/// <param name="HeadingText">Matched heading text when an anchor resolves.</param>
/// <param name="Broken">True when the target page or heading cannot be resolved.</param>
internal sealed record NotebookLinkResolution(NotebookLinkOccurrence Link, Guid? PageId, string? Anchor,
    string PageTitle, string HeadingText, bool Broken)
{
    /// <summary>Indicates whether this link uses the stable internal notebook scheme.</summary>
    public bool IsInternal => PageId is not null;

    /// <summary>Chrome-ready badge text describing link health.</summary>
    public string Badge => !IsInternal ? "EXTERNAL" : HeadingText.Length > 0 ? "OK · heading" : Broken ? "BROKEN" : "OK · page";

    /// <summary>Readable row text for link and backlink review lists.</summary>
    public string Display => Badge + " · [" + Link.Label + "](" + Link.Target + ") · " + PageTitle +
        (HeadingText.Length > 0 ? " · " + HeadingText : "") + " · source line " + Link.Line.ToString(CultureInfo.InvariantCulture);
}

/// <summary>One link from another retained page that targets the active page.</summary>
/// <param name="SourcePage">Page that contains the link.</param>
/// <param name="Resolution">Resolved target information for the link.</param>
internal sealed record NotebookBacklink(NotebookPage SourcePage, NotebookLinkResolution Resolution);

/// <summary>Stable internal notebook link syntax, occurrence scanning and target resolution.</summary>
internal static class NotebookInternalLinks
{
    private const string Prefix = "notebook://page/";
    private static readonly Regex InlineLink = new(@"(?<!!)\[([^\]\r\n]*)\]\(([^)\r\n]+)\)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Builds the stable target URI for a page and optional heading slug.</summary>
    /// <param name="pageId">Stable page identifier; Guid.Empty addresses the original Notes page.</param>
    /// <param name="anchor">Optional normalized heading slug.</param>
    /// <returns>Stable internal target text.</returns>
    internal static string FormatTarget(Guid pageId, string? anchor = null)
    {
        string slug = NotebookOutlineMove.Slug(anchor ?? "");
        return Prefix + pageId.ToString("N") + (slug.Length == 0 ? "" : "#" + slug);
    }

    /// <summary>Parses the stable internal target syntax without rewriting another URL form.</summary>
    /// <param name="target">Link destination text.</param>
    /// <param name="pageId">Parsed page identifier when this is an internal notebook link.</param>
    /// <param name="anchor">Optional heading slug.</param>
    /// <returns>True when the destination uses the internal notebook page scheme.</returns>
    internal static bool TryParseTarget(string target, out Guid pageId, out string? anchor)
    {
        pageId = Guid.Empty;
        anchor = null;
        string value = (target ?? "").Trim();
        if (!value.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            return false;
        string rest = value[Prefix.Length..];
        int hash = rest.IndexOf('#');
        string identifier = hash < 0 ? rest : rest[..hash];
        string fragment = hash < 0 ? "" : rest[(hash + 1)..].Trim();
        if (identifier.Length != 32 || !Guid.TryParseExact(identifier, "N", out pageId))
            return false;
        anchor = fragment.Length == 0 ? null : NotebookOutlineMove.Slug(fragment);
        return hash < 0 || anchor is { Length: > 0 };
    }

    /// <summary>Escapes a visible label so brackets remain literal Markdown text.</summary>
    /// <param name="label">Readable link label.</param>
    /// <returns>Label safe for an inline Markdown link.</returns>
    internal static string EscapeLabel(string label) =>
        (label ?? "").Replace("\\", "\\\\").Replace("]", "\\]").Trim();

    /// <summary>Builds complete inline Markdown for a stable internal link.</summary>
    /// <param name="label">Visible link label.</param>
    /// <param name="pageId">Stable page identifier.</param>
    /// <param name="anchor">Optional heading slug.</param>
    /// <returns>Exact Markdown link text to insert.</returns>
    internal static string BuildMarkdown(string label, Guid pageId, string? anchor = null) =>
        "[" + EscapeLabel(label) + "](" + FormatTarget(pageId, anchor) + ")";

    /// <summary>Scans inline Markdown links with exact original offsets and line numbers.</summary>
    /// <param name="source">Exact Markdown source.</param>
    /// <returns>Links in source order.</returns>
    internal static NotebookLinkOccurrence[] FindLinks(string source)
    {
        var result = new List<NotebookLinkOccurrence>();
        foreach (Match match in InlineLink.Matches(source ?? ""))
        {
            string target = match.Groups[2].Value.Trim();
            if (target.Length >= 2 && target[0] == '<' && target[^1] == '>')
                target = target[1..^1].Trim();
            result.Add(new NotebookLinkOccurrence(match.Groups[1].Value, target, match.Index, match.Length,
                LineNumber(source!, match.Index)));
        }
        return result.ToArray();
    }

    /// <summary>Resolves a link against the current page identities and parsed headings.</summary>
    /// <param name="link">Link occurrence to resolve.</param>
    /// <param name="pages">All retained pages for this task.</param>
    /// <returns>Resolution with broken-target state and readable target labels.</returns>
    internal static NotebookLinkResolution Resolve(NotebookLinkOccurrence link, IEnumerable<NotebookPage> pages)
    {
        var list = pages.ToArray();
        if (!TryParseTarget(link.Target, out Guid pageId, out string? anchor))
            return new NotebookLinkResolution(link, null, null, "not an internal notebook link", "", false);
        var page = list.FirstOrDefault(item => item.Id == pageId);
        if (page is null)
            return new NotebookLinkResolution(link, pageId, anchor, "missing page", "", true);
        if (anchor is null || anchor.Length == 0)
            return new NotebookLinkResolution(link, pageId, null, page.Title, "", false);
        var heading = NotebookMarkdownParser.Outline(page.Text)
            .FirstOrDefault(item => string.Equals(NotebookOutlineMove.Slug(item.Text), anchor, StringComparison.OrdinalIgnoreCase));
        return heading is null
            ? new NotebookLinkResolution(link, pageId, anchor, page.Title, "", true)
            : new NotebookLinkResolution(link, pageId, anchor, page.Title, "H" + heading.Level + " " + heading.Text, false);
    }

    /// <summary>Lists internal links from all pages that point to one target page.</summary>
    /// <param name="pages">All retained pages for this task.</param>
    /// <param name="targetPageId">Page whose backlinks are requested.</param>
    /// <returns>Backlinks in source page order, then source position.</returns>
    internal static NotebookBacklink[] Backlinks(IEnumerable<NotebookPage> pages, Guid targetPageId)
    {
        var list = pages.ToArray();
        var result = new List<NotebookBacklink>();
        foreach (var page in list)
        {
            foreach (var link in FindLinks(page.Text))
            {
                if (!TryParseTarget(link.Target, out Guid pageId, out _) || pageId != targetPageId)
                    continue;
                result.Add(new NotebookBacklink(page, Resolve(link, list)));
            }
        }
        return result.ToArray();
    }

    /// <summary>Counts broken internal targets on one page.</summary>
    /// <param name="source">Exact Markdown source.</param>
    /// <param name="pages">All retained pages for this task.</param>
    /// <returns>Number of internal links whose page or heading is missing.</returns>
    internal static int BrokenCount(string source, IEnumerable<NotebookPage> pages)
    {
        var list = pages.ToArray();
        return FindLinks(source).Select(link => Resolve(link, list)).Count(item => item.IsInternal && item.Broken);
    }

    /// <summary>Builds searchable destination choices from all page titles and headings.</summary>
    /// <param name="pages">All retained pages for this task.</param>
    /// <returns>One page-top entry per page plus one entry per parsed heading.</returns>
    internal static NotebookLinkOption[] LinkOptions(IEnumerable<NotebookPage> pages)
    {
        var result = new List<NotebookLinkOption>();
        foreach (var page in pages)
        {
            string pageLabel = page.Title + " · Page top";
            result.Add(new NotebookLinkOption(page.Id, page.Title, "", "", pageLabel,
                BuildMarkdown(page.Title, page.Id)));
            foreach (var heading in NotebookMarkdownParser.Outline(page.Text))
            {
                string slug = NotebookOutlineMove.Slug(heading.Text);
                if (slug.Length == 0) continue;
                string label = page.Title + " › " + heading.Text;
                result.Add(new NotebookLinkOption(page.Id, page.Title, heading.Text, slug, label,
                    BuildMarkdown(label, page.Id, slug)));
            }
        }
        return result.ToArray();
    }

    /// <summary>Filters destination choices by page title and heading text, retaining exact Markdown.</summary>
    /// <param name="options">Destination choices.</param>
    /// <param name="query">Whitespace-separated search terms.</param>
    /// <returns>Matching options in source order.</returns>
    internal static NotebookLinkOption[] FilterOptions(IEnumerable<NotebookLinkOption> options, string query)
    {
        string[] terms = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0) return options.ToArray();
        return options.Where(option => terms.All(term =>
            (option.PageTitle + " " + option.HeadingText).Contains(term, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    /// <summary>Replaces an exact source selection with one internal link as a single caller-owned edit.</summary>
    /// <param name="source">Exact source snapshot.</param>
    /// <param name="start">Verified selection start.</param>
    /// <param name="length">Verified selection length.</param>
    /// <param name="markdown">Exact link Markdown to insert.</param>
    /// <returns>Updated source, or null when the selection is invalid.</returns>
    internal static string? Insert(string source, int start, int length, string markdown)
    {
        if (start < 0 || length < 0 || start + length > source.Length || string.IsNullOrEmpty(markdown))
            return null;
        return source[..start] + markdown + source[(start + length)..];
    }

    private static int LineNumber(string source, int offset)
    {
        int line = 1;
        for (int index = 0; index < Math.Min(offset, source.Length); index++)
        {
            if (source[index] == '\r')
            {
                line++;
                if (index + 1 < offset && source[index + 1] == '\n') index++;
            }
            else if (source[index] == '\n') line++;
        }
        return line;
    }
}

/// <summary>Searchable page or heading destination for internal-link insertion.</summary>
/// <param name="PageId">Stable target page identifier.</param>
/// <param name="PageTitle">Current page title.</param>
/// <param name="HeadingText">Heading text, or empty for page top.</param>
/// <param name="Anchor">Normalized heading slug, or empty for page top.</param>
/// <param name="Display">Searchable display label.</param>
/// <param name="Markdown">Exact Markdown link to insert.</param>
internal sealed record NotebookLinkOption(Guid PageId, string PageTitle, string HeadingText, string Anchor,
    string Display, string Markdown);

/// <summary>One parsed footnote definition with exact marker bounds for navigation and explicit rename.</summary>
/// <param name="Label">Original label text without brackets or caret.</param>
/// <param name="NormalizedLabel">Case-insensitive identity used for matching.</param>
/// <param name="TokenStart">UTF-16 start of the [^label] token.</param>
/// <param name="TokenLength">Length of the bracket token including brackets.</param>
/// <param name="Line">One-based source line.</param>
internal sealed record NotebookFootnoteDefinition(string Label, string NormalizedLabel, int TokenStart, int TokenLength, int Line);

/// <summary>One parsed footnote use with exact marker bounds.</summary>
/// <param name="Label">Original label text without brackets or caret.</param>
/// <param name="NormalizedLabel">Case-insensitive identity used for matching.</param>
/// <param name="TokenStart">UTF-16 start of the [^label] token.</param>
/// <param name="TokenLength">Length of the bracket token including brackets.</param>
/// <param name="Line">One-based source line.</param>
internal sealed record NotebookFootnoteUse(string Label, string NormalizedLabel, int TokenStart, int TokenLength, int Line);

/// <summary>Summary row for one footnote identity.</summary>
/// <param name="Label">Original displayed label.</param>
/// <param name="NormalizedLabel">Case-insensitive identity.</param>
/// <param name="Definitions">Number of definitions for this label.</param>
/// <param name="Uses">Number of non-definition uses.</param>
/// <param name="FirstDefinitionOffset">First definition token offset, if present.</param>
/// <param name="FirstDefinitionLength">First definition token length, if present.</param>
/// <param name="FirstUseOffset">First use token offset, if present.</param>
/// <param name="FirstUseLength">First use token length, if present.</param>
internal sealed record NotebookFootnoteItem(string Label, string NormalizedLabel, int Definitions, int Uses,
    int? FirstDefinitionOffset, int FirstDefinitionLength, int? FirstUseOffset, int FirstUseLength)
{
    /// <summary>True when uses exist without any definition.</summary>
    public bool Missing => Uses > 0 && Definitions == 0;

    /// <summary>True when more than one definition shares the label.</summary>
    public bool Duplicate => Definitions > 1;

    /// <summary>True when a definition has no uses.</summary>
    public bool Unused => Definitions > 0 && Uses == 0;

    /// <summary>Chrome-ready status badge.</summary>
    public string Badge => Missing ? "MISSING" : Duplicate ? "DUPLICATE" : Unused ? "UNUSED" : "OK";

    /// <summary>Readable manager row with definition and use counts.</summary>
    public string Display => "[^" + Label + "] · " + Definitions.ToString(CultureInfo.InvariantCulture) + " definition(s) · " +
        Uses.ToString(CultureInfo.InvariantCulture) + " use(s) · " + Badge;
}

/// <summary>Complete parsed footnote inventory for one page snapshot.</summary>
/// <param name="Definitions">Definitions in source order.</param>
/// <param name="Uses">Uses in source order.</param>
/// <param name="Items">Distinct labels in first-seen order.</param>
internal sealed record NotebookFootnoteReport(NotebookFootnoteDefinition[] Definitions, NotebookFootnoteUse[] Uses,
    NotebookFootnoteItem[] Items)
{
    /// <summary>Number of labels with missing definitions.</summary>
    public int MissingCount => Items.Count(item => item.Missing);

    /// <summary>Number of labels with duplicate definitions.</summary>
    public int DuplicateCount => Items.Count(item => item.Duplicate);

    /// <summary>Number of defined labels without uses.</summary>
    public int UnusedCount => Items.Count(item => item.Unused);
}

/// <summary>Result of planning a new footnote insertion at a verified source selection.</summary>
/// <param name="Success">True when the plan is valid and complete.</param>
/// <param name="Message">Readable outcome or decline reason.</param>
/// <param name="Updated">Exact full proposed source when successful.</param>
/// <param name="Label">Generated unique label.</param>
/// <param name="ReferenceOffset">Start offset of the inserted reference.</param>
/// <param name="ReferenceLength">Length of the inserted reference token.</param>
/// <param name="DefinitionOffset">Start offset of the appended definition token.</param>
/// <param name="DefinitionLength">Length of the appended definition line.</param>
internal sealed record NotebookFootnoteInsertResult(bool Success, string Message, string Updated, string Label,
    int ReferenceOffset, int ReferenceLength, int DefinitionOffset, int DefinitionLength);

/// <summary>One exact token replacement in an explicit footnote rename preview.</summary>
/// <param name="Line">One-based source line.</param>
/// <param name="OldToken">Original bracket token.</param>
/// <param name="NewToken">Replacement bracket token.</param>
internal sealed record NotebookFootnoteChange(int Line, string OldToken, string NewToken);

/// <summary>Result of planning an explicit rename of one parsed footnote identity.</summary>
/// <param name="Success">True when the rename is valid and unambiguous.</param>
/// <param name="Message">Readable outcome or decline reason.</param>
/// <param name="Updated">Exact full proposed source when successful.</param>
/// <param name="Replacements">Exact changed token records in source order.</param>
internal sealed record NotebookFootnoteRenameResult(bool Success, string Message, string Updated, NotebookFootnoteChange[] Replacements);

/// <summary>Parsed footnote identities, exact source markers, unique labels and explicit rename planning.</summary>
internal static class NotebookFootnotes
{
    /// <summary>Scans definitions and uses while ignoring fenced code and inline code spans.</summary>
    /// <param name="source">Exact stored Markdown source.</param>
    /// <returns>Definitions, uses and summarized identities in source order.</returns>
    internal static NotebookFootnoteReport Scan(string source)
    {
        string text = source ?? "";
        var definitions = new List<NotebookFootnoteDefinition>();
        var uses = new List<NotebookFootnoteUse>();
        char fenceChar = '\0';
        int fenceLength = 0;
        int offset = 0, lineNumber = 1;
        while (offset <= text.Length)
        {
            int contentEnd = offset;
            while (contentEnd < text.Length && text[contentEnd] is not ('\r' or '\n')) contentEnd++;
            int next = contentEnd;
            if (next < text.Length && text[next] == '\r') next++;
            if (next < text.Length && text[next] == '\n') next++;
            string line = text[offset..contentEnd];
            string trimmed = line.TrimStart(' ');
            int indent = line.Length - trimmed.Length;
            if (indent <= 3 && IsFence(trimmed, out char candidate, out int run, out bool closing, fenceChar, fenceLength))
            {
                if (closing)
                {
                    fenceChar = '\0';
                    fenceLength = 0;
                }
                else
                {
                    fenceChar = candidate;
                    fenceLength = run;
                }
            }
            else if (fenceChar == '\0')
            {
                int definitionStart = -1, definitionEnd = -1;
                if (indent <= 3 && trimmed.StartsWith("[^", StringComparison.Ordinal))
                {
                    int close = line.IndexOf(']', indent + 2);
                    if (close > indent + 2 && close + 1 < line.Length && line[close + 1] == ':')
                    {
                        string label = line[(indent + 2)..close];
                        if (ValidParsedLabel(label))
                        {
                            definitionStart = offset + indent;
                            definitionEnd = offset + close + 1;
                            definitions.Add(new NotebookFootnoteDefinition(label.Trim(), Normalize(label),
                                definitionStart, definitionEnd - definitionStart, lineNumber));
                        }
                    }
                }
                int cursor = 0;
                while (cursor < line.Length)
                {
                    if (line[cursor] == '`')
                    {
                        int runLength = 1;
                        while (cursor + runLength < line.Length && line[cursor + runLength] == '`') runLength++;
                        int close = FindBacktickClose(line, cursor + runLength, runLength);
                        if (close >= 0)
                        {
                            cursor = close + runLength;
                            continue;
                        }
                        cursor += runLength;
                        continue;
                    }
                    if (line[cursor] == '\\')
                    {
                        cursor += 2;
                        continue;
                    }
                    if (line[cursor] == '[' && cursor + 1 < line.Length && line[cursor + 1] == '^')
                    {
                        int close = line.IndexOf(']', cursor + 2);
                        if (close > cursor + 2)
                        {
                            string label = line[(cursor + 2)..close];
                            int tokenStart = offset + cursor;
                            bool definitionMarker = tokenStart == definitionStart && offset + close + 1 == definitionEnd;
                            if (!definitionMarker && ValidParsedLabel(label))
                            {
                                uses.Add(new NotebookFootnoteUse(label.Trim(), Normalize(label), tokenStart,
                                    close + 1 - cursor, lineNumber));
                            }
                            cursor = close + 1;
                            continue;
                        }
                    }
                    cursor++;
                }
            }
            if (next <= offset || next >= text.Length) break;
            offset = next;
            lineNumber++;
        }
        var order = new List<string>();
        var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in definitions.Select(entry => (Offset: entry.TokenStart, entry.Label, entry.NormalizedLabel))
            .Concat(uses.Select(entry => (Offset: entry.TokenStart, entry.Label, entry.NormalizedLabel)))
            .OrderBy(entry => entry.Offset))
        {
            if (labels.ContainsKey(item.NormalizedLabel)) continue;
            labels[item.NormalizedLabel] = item.Label;
            order.Add(item.NormalizedLabel);
        }
        var rows = order.Select(key =>
        {
            var matchingDefinitions = definitions.Where(item => item.NormalizedLabel == key).ToArray();
            var matchingUses = uses.Where(item => item.NormalizedLabel == key).ToArray();
            return new NotebookFootnoteItem(labels[key], key, matchingDefinitions.Length, matchingUses.Length,
                matchingDefinitions.FirstOrDefault()?.TokenStart, matchingDefinitions.FirstOrDefault()?.TokenLength ?? 0,
                matchingUses.FirstOrDefault()?.TokenStart, matchingUses.FirstOrDefault()?.TokenLength ?? 0);
        }).ToArray();
        return new NotebookFootnoteReport(definitions.ToArray(), uses.ToArray(), rows);
    }

    /// <summary>Generates a valid unique label that does not collide with definitions or uses.</summary>
    /// <param name="source">Exact source snapshot.</param>
    /// <param name="preferred">Optional requested label.</param>
    /// <returns>Unique label safe for bracket syntax.</returns>
    internal static string UniqueLabel(string source, string? preferred = null)
    {
        var report = Scan(source);
        var used = report.Items.Select(item => item.NormalizedLabel).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string sanitized = SanitizeLabel(preferred);
        if (sanitized.Length == 0) sanitized = "note";
        string candidate = sanitized;
        int suffix = 2;
        while (used.Contains(candidate))
            candidate = sanitized + "-" + suffix++.ToString(CultureInfo.InvariantCulture);
        return candidate;
    }

    /// <summary>Plans a new footnote reference plus an appended definition without normalizing existing text.</summary>
    /// <param name="source">Exact source snapshot.</param>
    /// <param name="start">Verified selection start where the reference is inserted.</param>
    /// <param name="length">Verified selection length replaced by the reference.</param>
    /// <param name="body">Footnote definition body text.</param>
    /// <param name="preferredLabel">Optional requested label; collisions receive a numeric suffix.</param>
    /// <returns>Exact proposed full source and reference/definition offsets.</returns>
    internal static NotebookFootnoteInsertResult PlanInsert(string source, int start, int length, string body,
        string? preferredLabel = null)
    {
        string text = source ?? "";
        if (start < 0 || length < 0 || start + length > text.Length)
            return new NotebookFootnoteInsertResult(false, "Selection is outside the current page source.", "", "", 0, 0, 0, 0);
        string cleanedBody = (body ?? "").Trim();
        if (cleanedBody.Length == 0)
            return new NotebookFootnoteInsertResult(false, "Enter footnote text before inserting.", "", "", 0, 0, 0, 0);
        string label = UniqueLabel(text, preferredLabel);
        string reference = "[^" + label + "]";
        string newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        string core = text[..start] + reference + text[(start + length)..];
        string separator;
        if (core.Length == 0) separator = "";
        else if (core.EndsWith("\r\n\r\n", StringComparison.Ordinal) || core.EndsWith("\n\n", StringComparison.Ordinal) ||
            core.EndsWith("\r\r", StringComparison.Ordinal)) separator = "";
        else if (core.EndsWith("\r\n", StringComparison.Ordinal) || core.EndsWith("\n", StringComparison.Ordinal) ||
            core.EndsWith("\r", StringComparison.Ordinal)) separator = newline;
        else separator = newline + newline;
        string definition = "[^" + label + "]: " + cleanedBody.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", " ");
        bool trailing = text.EndsWith("\n", StringComparison.Ordinal) || text.EndsWith("\r", StringComparison.Ordinal);
        int definitionOffset = core.Length + separator.Length;
        string updated = core + separator + definition + (trailing ? newline : "");
        return new NotebookFootnoteInsertResult(true,
            "Insert reference [^" + label + "] and append its definition.", updated, label, start, reference.Length,
            definitionOffset, definition.Length);
    }

    /// <summary>Plans an explicit rename of every parsed definition and use token for one label.</summary>
    /// <param name="source">Exact source snapshot.</param>
    /// <param name="oldLabel">Existing label to rename.</param>
    /// <param name="newLabel">Requested replacement label.</param>
    /// <returns>Full proposed source and exact token changes; declines conflicts and invalid labels.</returns>
    internal static NotebookFootnoteRenameResult PlanRename(string source, string oldLabel, string newLabel)
    {
        string text = source ?? "";
        string oldNormalized = Normalize(oldLabel);
        string replacement = (newLabel ?? "").Trim();
        if (oldNormalized.Length == 0)
            return new NotebookFootnoteRenameResult(false, "Choose a footnote label to rename.", "", Array.Empty<NotebookFootnoteChange>());
        if (!ValidUserLabel(replacement))
            return new NotebookFootnoteRenameResult(false,
                "Use letters, numbers, hyphens or underscores for the new label; spaces and brackets are not supported.", "",
                Array.Empty<NotebookFootnoteChange>());
        var report = Scan(text);
        var matches = report.Definitions.Where(item => item.NormalizedLabel == oldNormalized)
            .Select(item => (item.TokenStart, item.TokenLength, item.Line, Kind: "definition"))
            .Concat(report.Uses.Where(item => item.NormalizedLabel == oldNormalized)
                .Select(item => (item.TokenStart, item.TokenLength, item.Line, Kind: "use")))
            .OrderBy(item => item.TokenStart).ToArray();
        if (matches.Length == 0)
            return new NotebookFootnoteRenameResult(false, "The selected footnote label no longer exists in this source.", "",
                Array.Empty<NotebookFootnoteChange>());
        string newNormalized = Normalize(replacement);
        if (string.Equals(newNormalized, oldNormalized, StringComparison.OrdinalIgnoreCase))
            return new NotebookFootnoteRenameResult(false, "The new label is the same as the current label.", "",
                Array.Empty<NotebookFootnoteChange>());
        if (report.Items.Any(item => string.Equals(item.NormalizedLabel, newNormalized, StringComparison.OrdinalIgnoreCase)))
            return new NotebookFootnoteRenameResult(false, "Another footnote already uses that label.", "",
                Array.Empty<NotebookFootnoteChange>());
        var changes = new List<NotebookFootnoteChange>();
        string updated = text;
        string oldToken = "[^" + oldLabel.Trim() + "]", newToken = "[^" + replacement + "]";
        for (int index = matches.Length - 1; index >= 0; index--)
        {
            var match = matches[index];
            updated = updated[..match.TokenStart] + newToken + updated[(match.TokenStart + match.TokenLength)..];
        }
        foreach (var match in matches)
            changes.Add(new NotebookFootnoteChange(match.Line, oldToken, newToken));
        return new NotebookFootnoteRenameResult(true,
            "Rename " + matches.Length.ToString(CultureInfo.InvariantCulture) + " exact token(s) from [^" + oldLabel.Trim() +
            "] to [^" + replacement + "].", updated, changes.ToArray());
    }

    /// <summary>Returns whether a user-entered footnote label is safe and unambiguous.</summary>
    /// <param name="label">Candidate label.</param>
    /// <returns>True for nonempty letters, digits, hyphens or underscores.</returns>
    internal static bool ValidUserLabel(string? label)
    {
        string value = (label ?? "").Trim();
        return value.Length > 0 && value.All(character => char.IsLetterOrDigit(character) || character is '-' or '_');
    }

    private static string Normalize(string? label) => (label ?? "").Trim().ToLowerInvariant();

    private static bool ValidParsedLabel(string label) =>
        label.Length > 0 && label.Trim().Length > 0 && !label.Any(char.IsWhiteSpace) && !label.Contains('[') && !label.Contains(']');

    private static string SanitizeLabel(string? preferred)
    {
        var builder = new StringBuilder();
        foreach (char character in (preferred ?? "").Trim())
        {
            if (char.IsLetterOrDigit(character) || character is '-' or '_')
                builder.Append(character);
            else if (char.IsWhiteSpace(character) && builder.Length > 0 && builder[^1] != '-')
                builder.Append('-');
        }
        return builder.ToString().Trim('-');
    }

    private static bool IsFence(string trimmed, out char character, out int length, out bool closing,
        char activeCharacter, int activeLength)
    {
        character = '\0';
        length = 0;
        closing = false;
        if (trimmed.Length < 3 || trimmed[0] is not ('`' or '~')) return false;
        char candidate = trimmed[0];
        int run = 1;
        while (run < trimmed.Length && trimmed[run] == candidate) run++;
        if (run < 3) return false;
        if (activeCharacter != '\0')
        {
            if (candidate != activeCharacter || run < activeLength || trimmed[run..].Trim().Length != 0) return false;
            character = candidate;
            length = run;
            closing = true;
            return true;
        }
        character = candidate;
        length = run;
        return true;
    }

    private static int FindBacktickClose(string line, int start, int count)
    {
        int index = start;
        while (index < line.Length)
        {
            if (line[index] != '`')
            {
                index++;
                continue;
            }
            int run = 1;
            while (index + run < line.Length && line[index + run] == '`') run++;
            if (run == count) return index;
            index += run;
        }
        return -1;
    }
}

/// <summary>Column alignment for one simple GFM pipe-table column.</summary>
internal enum NotebookTableAlignment
{
    Default,
    Left,
    Center,
    Right
}

/// <summary>Editable in-memory model of a simple Markdown pipe table with preserved raw cell text.</summary>
internal sealed class NotebookTableModel
{
    /// <summary>Creates an independent model from parsed header cells, rows and alignments.</summary>
    /// <param name="header">Header cell text preserving escapes.</param>
    /// <param name="rows">Body cell text preserving escapes.</param>
    /// <param name="alignments">Per-column alignments.</param>
    /// <param name="newline">Original line ending sequence.</param>
    /// <param name="leadingPipe">Whether rows preserve a leading outer pipe.</param>
    /// <param name="trailingPipe">Whether rows preserve a trailing outer pipe.</param>
    internal NotebookTableModel(IEnumerable<string> header, IEnumerable<IEnumerable<string>> rows,
        IEnumerable<NotebookTableAlignment> alignments, string newline, bool leadingPipe, bool trailingPipe)
    {
        Header = header.ToList();
        Rows = rows.Select(row => row.ToList()).ToList();
        Alignments = alignments.ToList();
        Newline = newline;
        LeadingPipe = leadingPipe;
        TrailingPipe = trailingPipe;
    }

    /// <summary>Header cells in column order.</summary>
    internal List<string> Header { get; }

    /// <summary>Body rows in display order; each row contains one raw cell per column.</summary>
    internal List<List<string>> Rows { get; }

    /// <summary>Per-column alignment values.</summary>
    internal List<NotebookTableAlignment> Alignments { get; }

    /// <summary>Line ending used between formatted rows.</summary>
    internal string Newline { get; set; }

    /// <summary>Whether formatted rows include a leading outer pipe.</summary>
    internal bool LeadingPipe { get; set; }

    /// <summary>Whether formatted rows include a trailing outer pipe.</summary>
    internal bool TrailingPipe { get; set; }

    /// <summary>Creates a deep copy that can be edited and cancelled independently.</summary>
    /// <returns>Independent model copy.</returns>
    internal NotebookTableModel Clone() => new(Header, Rows, Alignments, Newline, LeadingPipe, TrailingPipe);

    /// <summary>Updates one cell; row zero is the header and positive rows address body rows.</summary>
    /// <param name="row">Zero-based display row.</param>
    /// <param name="column">Zero-based column.</param>
    /// <param name="value">Replacement raw cell text; line breaks are rejected.</param>
    /// <returns>True when the cell exists and the value is safe.</returns>
    internal bool SetCell(int row, int column, string value)
    {
        if (row < 0 || row > Rows.Count || column < 0 || column >= Header.Count) return false;
        string cleaned = (value ?? "").Trim();
        if (cleaned.Contains('\r') || cleaned.Contains('\n')) return false;
        if (row == 0) Header[column] = cleaned;
        else if (column < Rows[row - 1].Count) Rows[row - 1][column] = cleaned;
        else return false;
        return true;
    }

    /// <summary>Inserts one empty body row before the given body-row index, or at the end.</summary>
    /// <param name="index">Body row insertion index from zero through count.</param>
    /// <returns>True when the row was inserted.</returns>
    internal bool InsertRow(int index)
    {
        if (index < 0 || index > Rows.Count) return false;
        Rows.Insert(index, Enumerable.Repeat("", Header.Count).ToList());
        return true;
    }

    /// <summary>Removes one body row without changing the header.</summary>
    /// <param name="index">Body row index.</param>
    /// <returns>True when the row existed.</returns>
    internal bool RemoveRow(int index)
    {
        if (index < 0 || index >= Rows.Count) return false;
        Rows.RemoveAt(index);
        return true;
    }

    /// <summary>Moves one body row by the requested offset without leaving the body range.</summary>
    /// <param name="index">Source body row index.</param>
    /// <param name="delta">Negative for up or positive for down.</param>
    /// <returns>True when the row moved.</returns>
    internal bool MoveRow(int index, int delta)
    {
        int target = index + delta;
        if (index < 0 || index >= Rows.Count || target < 0 || target >= Rows.Count || delta == 0) return false;
        (Rows[index], Rows[target]) = (Rows[target], Rows[index]);
        return true;
    }

    /// <summary>Inserts one empty column at the requested index.</summary>
    /// <param name="index">Column insertion index from zero through count.</param>
    /// <returns>True when the column was inserted.</returns>
    internal bool InsertColumn(int index)
    {
        if (index < 0 || index > Header.Count) return false;
        Header.Insert(index, "");
        foreach (var row in Rows) row.Insert(index, "");
        Alignments.Insert(index, NotebookTableAlignment.Default);
        return true;
    }

    /// <summary>Removes one column while retaining at least one column.</summary>
    /// <param name="index">Column index.</param>
    /// <returns>True when the column was removed.</returns>
    internal bool RemoveColumn(int index)
    {
        if (Header.Count <= 1 || index < 0 || index >= Header.Count) return false;
        Header.RemoveAt(index);
        foreach (var row in Rows) row.RemoveAt(index);
        Alignments.RemoveAt(index);
        return true;
    }

    /// <summary>Moves one column by the requested offset without leaving the table.</summary>
    /// <param name="index">Source column index.</param>
    /// <param name="delta">Negative for left or positive for right.</param>
    /// <returns>True when the column moved.</returns>
    internal bool MoveColumn(int index, int delta)
    {
        int target = index + delta;
        if (index < 0 || index >= Header.Count || target < 0 || target >= Header.Count || delta == 0) return false;
        (Header[index], Header[target]) = (Header[target], Header[index]);
        foreach (var row in Rows) (row[index], row[target]) = (row[target], row[index]);
        (Alignments[index], Alignments[target]) = (Alignments[target], Alignments[index]);
        return true;
    }

    /// <summary>Sets the alignment for one column.</summary>
    /// <param name="column">Column index.</param>
    /// <param name="alignment">Requested alignment.</param>
    /// <returns>True when the column exists.</returns>
    internal bool SetAlignment(int column, NotebookTableAlignment alignment)
    {
        if (column < 0 || column >= Alignments.Count) return false;
        Alignments[column] = alignment;
        return true;
    }

    /// <summary>Formats the complete Markdown table using the original pipe style and line endings.</summary>
    /// <returns>Exact proposed table source.</returns>
    internal string Format()
    {
        var lines = new List<string>
        {
            FormatRow(Header),
            FormatRow(Alignments.Select(alignment => alignment switch
            {
                NotebookTableAlignment.Left => ":---",
                NotebookTableAlignment.Center => ":---:",
                NotebookTableAlignment.Right => "---:",
                _ => "---"
            }))
        };
        foreach (var row in Rows) lines.Add(FormatRow(row));
        return string.Join(Newline, lines);
    }

    private string FormatRow(IEnumerable<string> cells)
    {
        string inner = string.Join(" | ", cells);
        if (LeadingPipe) inner = "| " + inner;
        if (TrailingPipe) inner = inner + " |";
        return inner;
    }
}

/// <summary>One validated simple pipe table with exact original-source bounds.</summary>
/// <param name="Index">Zero-based table index on the page.</param>
/// <param name="Start">UTF-16 start offset of the header line.</param>
/// <param name="Length">Exact source length through the last table line without its trailing line ending.</param>
/// <param name="StartLine">Zero-based header line.</param>
/// <param name="EndLine">Zero-based last table line.</param>
/// <param name="Raw">Exact original table source slice.</param>
/// <param name="Model">Independent editable model parsed from raw source.</param>
internal sealed record NotebookTable(int Index, int Start, int Length, int StartLine, int EndLine, string Raw,
    NotebookTableModel Model)
{
    /// <summary>Readable selector label.</summary>
    public string Label => "Table " + (Index + 1).ToString(CultureInfo.InvariantCulture) + " · lines " +
        (StartLine + 1).ToString(CultureInfo.InvariantCulture) + "–" + (EndLine + 1).ToString(CultureInfo.InvariantCulture) +
        " · " + Model.Header.Count.ToString(CultureInfo.InvariantCulture) + " column(s) · " +
        Model.Rows.Count.ToString(CultureInfo.InvariantCulture) + " row(s)";
}

/// <summary>Finds simple GFM pipe tables with escaped-pipe preservation and unsupported-syntax declines.</summary>
internal static class NotebookTableAssistant
{
    private static readonly Regex DelimiterCell = new(@"^:?-+:?$", RegexOptions.CultureInvariant);

    /// <summary>Finds every valid simple pipe table and skips unsupported table-like syntax.</summary>
    /// <param name="source">Exact Markdown source.</param>
    /// <returns>Valid tables in source order.</returns>
    internal static NotebookTable[] FindTables(string source)
    {
        string text = source ?? "";
        var lines = SourceLines(text);
        var tables = new List<NotebookTable>();
        int index = 0;
        while (index + 1 < lines.Count)
        {
            var header = lines[index];
            var delimiter = lines[index + 1];
            if (!HasUnescapedPipe(header.Text) || !HasUnescapedPipe(delimiter.Text) ||
                !TrySplitRow(header.Text, out var headerCells) ||
                !TrySplitAlignment(delimiter.Text, out var alignments) ||
                headerCells.Count == 0 || headerCells.Count != alignments.Length)
            {
                index++;
                continue;
            }
            var rows = new List<string[]>();
            int last = index + 1;
            bool valid = true;
            int cursor = index + 2;
            while (cursor < lines.Count)
            {
                var body = lines[cursor];
                if (string.IsNullOrWhiteSpace(body.Text) || !HasUnescapedPipe(body.Text))
                    break;
                if (!TrySplitRow(body.Text, out var cells) || cells.Count != headerCells.Count)
                {
                    valid = false;
                    break;
                }
                rows.Add(cells.ToArray());
                last = cursor;
                cursor++;
            }
            if (!valid)
            {
                index = last + 1;
                continue;
            }
            int start = header.Start;
            int end = lines[last].ContentEnd;
            string raw = text[start..end];
            string newline = header.Next > header.ContentEnd ? text[header.ContentEnd..header.Next] : "\n";
            string trimmed = header.Text.Trim();
            bool leading = trimmed.StartsWith("|", StringComparison.Ordinal);
            bool trailing = trimmed.Length > 1 && trimmed.EndsWith("|", StringComparison.Ordinal) &&
                !IsEscapedAt(trimmed, trimmed.Length - 1);
            int tableIndex = tables.Count;
            var model = new NotebookTableModel(headerCells, rows, alignments, newline, leading, trailing);
            tables.Add(new NotebookTable(tableIndex, start, end - start, header.Line, lines[last].Line, raw, model));
            index = last + 1;
        }
        return tables.ToArray();
    }

    /// <summary>Finds the table containing a caret offset, or returns null when none contains it.</summary>
    /// <param name="tables">Tables returned by <see cref="FindTables"/>.</param>
    /// <param name="offset">Zero-based caret offset.</param>
    /// <returns>Matching table or null.</returns>
    internal static NotebookTable? TableAt(IEnumerable<NotebookTable> tables, int offset) =>
        tables.FirstOrDefault(table => offset >= table.Start && offset <= table.Start + table.Length);

    /// <summary>Replaces one exact original table slice with formatted table text.</summary>
    /// <param name="source">Exact source snapshot captured before editing.</param>
    /// <param name="table">Validated table captured from that snapshot.</param>
    /// <param name="model">Edited model to format.</param>
    /// <returns>Updated full source, or null when the original snapshot no longer matches the table.</returns>
    internal static string? ApplyModel(string source, NotebookTable table, NotebookTableModel model)
    {
        if (table.Start < 0 || table.Length < 0 || table.Start + table.Length > source.Length ||
            !string.Equals(source.Substring(table.Start, table.Length), table.Raw, StringComparison.Ordinal))
            return null;
        string formatted = model.Format();
        if (string.IsNullOrWhiteSpace(formatted)) return null;
        return source[..table.Start] + formatted + source[(table.Start + table.Length)..];
    }

    /// <summary>Explains why table-like source near an offset cannot be edited by this simple assistant.</summary>
    /// <param name="source">Exact Markdown source.</param>
    /// <param name="offset">Caret offset.</param>
    /// <returns>Readable reason, or empty when no nearby unsupported syntax is detected.</returns>
    internal static string UnsupportedReason(string source, int offset)
    {
        var lines = SourceLines(source ?? "");
        int line = 0;
        for (int index = 0; index < lines.Count; index++)
            if (offset >= lines[index].Start && offset <= lines[index].ContentEnd) { line = index; break; }
        int from = Math.Max(0, line - 1), to = Math.Min(lines.Count - 1, line + 2);
        bool nearPipe = false;
        for (int index = from; index <= to; index++)
        {
            if (!HasUnescapedPipe(lines[index].Text)) continue;
            nearPipe = true;
            if (lines[index].Text.Contains('`'))
                return "This table-like line contains inline code with pipes; only simple pipe tables without code-span pipes are supported.";
        }
        return nearPipe ? "A consistent header, delimiter row and equal columns are required; no edit was made." : "";
    }

    private static bool TrySplitRow(string line, out List<string> cells)
    {
        cells = new List<string>();
        string core = line.Trim();
        if (core.Length == 0 || !HasUnescapedPipe(core)) return false;
        bool leading = core.StartsWith("|", StringComparison.Ordinal);
        if (leading) core = core[1..];
        if (core.Length > 0 && core.EndsWith("|", StringComparison.Ordinal) && !IsEscapedAt(core, core.Length - 1))
            core = core[..^1];
        int start = 0;
        int backtickRun = 0;
        for (int index = 0; index < core.Length; index++)
        {
            char value = core[index];
            if (value == '`')
            {
                int run = 1;
                while (index + run < core.Length && core[index + run] == '`') run++;
                backtickRun = backtickRun == 0 ? run : backtickRun == run ? 0 : backtickRun;
                index += run - 1;
                continue;
            }
            if (value != '|' || IsEscapedAt(core, index)) continue;
            if (backtickRun > 0)
            {
                cells.Clear();
                return false;
            }
            cells.Add(core[start..index].Trim());
            start = index + 1;
        }
        cells.Add(core[start..].Trim());
        return cells.Count > 0;
    }

    private static bool TrySplitAlignment(string line, out NotebookTableAlignment[] alignments)
    {
        alignments = Array.Empty<NotebookTableAlignment>();
        if (!TrySplitRow(line, out var cells)) return false;
        var result = new List<NotebookTableAlignment>();
        foreach (string cell in cells)
        {
            string value = cell.Trim();
            if (!DelimiterCell.IsMatch(value)) return false;
            bool left = value.StartsWith(':'), right = value.EndsWith(':');
            result.Add(left && right ? NotebookTableAlignment.Center : left ? NotebookTableAlignment.Left :
                right ? NotebookTableAlignment.Right : NotebookTableAlignment.Default);
        }
        alignments = result.ToArray();
        return alignments.Length > 0;
    }

    private static bool HasUnescapedPipe(string line)
    {
        for (int index = 0; index < line.Length; index++)
            if (line[index] == '|' && !IsEscapedAt(line, index)) return true;
        return false;
    }

    private static bool IsEscapedAt(string text, int index)
    {
        int backslashes = 0;
        for (int cursor = index - 1; cursor >= 0 && text[cursor] == '\\'; cursor--) backslashes++;
        return backslashes % 2 == 1;
    }

    private sealed record SourceLine(int Line, int Start, int ContentEnd, int Next, string Text);

    private static List<SourceLine> SourceLines(string source)
    {
        var result = new List<SourceLine>();
        int offset = 0, line = 0;
        while (offset <= source.Length)
        {
            int contentEnd = offset;
            while (contentEnd < source.Length && source[contentEnd] is not ('\r' or '\n')) contentEnd++;
            int next = contentEnd;
            if (next < source.Length && source[next] == '\r') next++;
            if (next < source.Length && source[next] == '\n') next++;
            result.Add(new SourceLine(line, offset, contentEnd, next, source[offset..contentEnd]));
            if (next <= offset || next >= source.Length) break;
            offset = next;
            line++;
        }
        return result;
    }
}
