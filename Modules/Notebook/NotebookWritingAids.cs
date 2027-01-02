using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Markdown;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Lockdown_and_Focus.Notebook;

/// <summary>One source range available as a search-and-replace scope.</summary>
/// <param name="Label">Readable scope name.</param>
/// <param name="Start">Zero-based inclusive source offset.</param>
/// <param name="End">Zero-based exclusive source offset.</param>
internal sealed record NotebookSearchScope(string Label, int Start, int End);

/// <summary>One validated replacement match with enough context for a source preview.</summary>
/// <param name="Index">Zero-based source offset of the match.</param>
/// <param name="Length">Exact matched source length.</param>
/// <param name="Line">One-based source line.</param>
/// <param name="MatchedText">Exact matched text.</param>
/// <param name="ReplacementText">Text that will replace the match.</param>
/// <param name="Snippet">Short display-only context excerpt.</param>
internal sealed record NotebookAdvancedMatch(int Index, int Length, int Line, string MatchedText,
    string ReplacementText, string Snippet)
{
    /// <summary>Readable list row with line, excerpt and proposed replacement.</summary>
    public string Display => "Line " + Line.ToString(CultureInfo.InvariantCulture) + " · " +
        Snippet + " → " + ReplacementText.Replace("\r", " ").Replace("\n", " ");
}

/// <summary>Complete planned replacement with exact original bounds and proposed source.</summary>
/// <param name="Success">True when the query and scope produced a valid plan.</param>
/// <param name="Message">Readable outcome or decline reason.</param>
/// <param name="Matches">Validated matches in source order.</param>
/// <param name="Updated">Exact proposed full source when successful.</param>
internal sealed record NotebookAdvancedReplaceResult(bool Success, string Message,
    NotebookAdvancedMatch[] Matches, string Updated);

/// <summary>Bounded literal or regex replacement planning with heading scopes and exact previews.</summary>
internal static class NotebookAdvancedSearch
{
    /// <summary>Maximum planned matches before a query is declined.</summary>
    internal const int MaxMatches = 5000;
    private const int RegexTimeoutMilliseconds = 150;

    /// <summary>Builds whole-page and heading-section scopes without changing source spans.</summary>
    /// <param name="source">Exact Markdown source.</param>
    /// <returns>Whole-page scope followed by one scope per parsed heading.</returns>
    internal static NotebookSearchScope[] Scopes(string source)
    {
        string text = source ?? "";
        var headings = NotebookMarkdownParser.Outline(text);
        var scopes = new List<NotebookSearchScope> { new("Whole page", 0, text.Length) };
        for (int index = 0; index < headings.Length; index++)
        {
            var heading = headings[index];
            int start = NotebookMarkdownParser.OutlineLineOffset(text, heading.Line);
            int end = text.Length;
            for (int later = index + 1; later < headings.Length; later++)
            {
                if (headings[later].Level > heading.Level) continue;
                end = NotebookMarkdownParser.OutlineLineOffset(text, headings[later].Line);
                break;
            }
            scopes.Add(new NotebookSearchScope("H" + heading.Level.ToString(CultureInfo.InvariantCulture) + " " +
                heading.Text, Math.Clamp(start, 0, text.Length), Math.Clamp(end, Math.Clamp(start, 0, text.Length), text.Length)));
        }
        return scopes.ToArray();
    }

    /// <summary>Plans literal or regex replacements with a bounded regex timeout and optional whole-word filtering.</summary>
    /// <param name="source">Exact source snapshot.</param>
    /// <param name="query">Literal query or .NET regular expression.</param>
    /// <param name="replacement">Replacement text; regex plans support substitution groups.</param>
    /// <param name="useRegex">Whether to interpret query as a regular expression.</param>
    /// <param name="matchCase">Whether matching observes letter case.</param>
    /// <param name="wholeWord">Whether matches must have non-word boundaries.</param>
    /// <param name="scopeStart">Verified zero-based scope start.</param>
    /// <param name="scopeEnd">Verified zero-based scope end.</param>
    /// <returns>Exact proposed source and match snippets, or a decline reason.</returns>
    internal static NotebookAdvancedReplaceResult Plan(string source, string query, string replacement,
        bool useRegex, bool matchCase, bool wholeWord, int scopeStart, int scopeEnd)
    {
        string text = source ?? "";
        if (scopeStart < 0 || scopeEnd < scopeStart || scopeEnd > text.Length)
            return Fail("The selected heading scope is outside the current source.", text);
        if (string.IsNullOrEmpty(query))
            return Fail("Enter text or a regular expression to find.", text);
        replacement ??= "";
        Regex? regex = null;
        if (useRegex)
        {
            try
            {
                regex = new Regex(query, RegexOptions.CultureInvariant | (matchCase ? RegexOptions.None : RegexOptions.IgnoreCase),
                    TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds));
            }
            catch (ArgumentException exception)
            {
                return Fail("Invalid regular expression: " + exception.Message, text);
            }
        }
        var candidates = new List<(int Index, int Length, string Value, string Replacement)>();
        try
        {
            if (regex is not null)
            {
                int cursor = scopeStart;
                while (cursor <= scopeEnd)
                {
                    Match match = regex.Match(text, cursor, scopeEnd - cursor);
                    if (!match.Success) break;
                    if (match.Length == 0)
                        return Fail("The regular expression matches empty text, so replacement was declined.", text);
                    if (!wholeWord || HasWordBoundaries(text, match.Index, match.Length))
                    {
                        string value = match.Result(replacement);
                        candidates.Add((match.Index, match.Length, match.Value, value));
                        if (candidates.Count > MaxMatches)
                            return Fail("More than " + MaxMatches.ToString(CultureInfo.InvariantCulture) + " matches were found. Narrow the query or heading scope.", text);
                    }
                    cursor = match.Index + match.Length;
                }
            }
            else
            {
                var comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                for (int cursor = scopeStart; cursor <= scopeEnd - query.Length;)
                {
                    int found = text.IndexOf(query, cursor, scopeEnd - cursor, comparison);
                    if (found < 0) break;
                    if (!wholeWord || HasWordBoundaries(text, found, query.Length))
                    {
                        candidates.Add((found, query.Length, text.Substring(found, query.Length), replacement));
                        if (candidates.Count > MaxMatches)
                            return Fail("More than " + MaxMatches.ToString(CultureInfo.InvariantCulture) + " matches were found. Narrow the query or heading scope.", text);
                    }
                    cursor = found + Math.Max(1, query.Length);
                }
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return Fail("The regular expression exceeded its bounded time limit. Narrow the pattern or scope.", text);
        }
        catch (ArgumentException exception)
        {
            return Fail("The replacement text is invalid: " + exception.Message, text);
        }
        var matches = new List<NotebookAdvancedMatch>();
        var updated = new StringBuilder(text.Length + candidates.Count * Math.Max(8, replacement.Length));
        int offset = 0;
        foreach (var candidate in candidates)
        {
            updated.Append(text, offset, candidate.Index - offset).Append(candidate.Replacement);
            offset = candidate.Index + candidate.Length;
            matches.Add(new NotebookAdvancedMatch(candidate.Index, candidate.Length, LineNumber(text, candidate.Index),
                candidate.Value, candidate.Replacement, FocusDashboardTools.MatchExcerpt(text, candidate.Index, candidate.Length)));
        }
        updated.Append(text, offset, text.Length - offset);
        return new NotebookAdvancedReplaceResult(true,
            matches.Count == 0 ? "No matching text in the selected scope." :
            matches.Count.ToString("N0", CultureInfo.InvariantCulture) + " matching occurrence(s). Preview only; source is unchanged until Replace all.",
            matches.ToArray(), updated.ToString());
    }

    private static NotebookAdvancedReplaceResult Fail(string message, string text) =>
        new(false, message, Array.Empty<NotebookAdvancedMatch>(), text);

    private static bool HasWordBoundaries(string text, int index, int length)
    {
        static bool Word(char value) => char.IsLetterOrDigit(value) || value == '_';
        int end = index + length;
        return (index == 0 || !Word(text[index - 1])) && (end >= text.Length || !Word(text[end]));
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

/// <summary>Severity of one local reference-review finding.</summary>
internal enum NotebookReferenceSeverity
{
    Info,
    Warning,
    Error
}

/// <summary>One local reference syntax or target finding with exact source position when available.</summary>
/// <param name="Severity">Finding severity.</param>
/// <param name="Label">Short finding label.</param>
/// <param name="Line">One-based source line.</param>
/// <param name="Offset">Zero-based source offset, or -1 for summary findings.</param>
/// <param name="Length">Exact source span length for locate actions.</param>
/// <param name="Target">Related reference label or target.</param>
/// <param name="Detail">Readable explanation.</param>
internal sealed record NotebookReferenceFinding(NotebookReferenceSeverity Severity, string Label, int Line,
    int Offset, int Length, string Target, string Detail)
{
    /// <summary>Readable list row with badge, position and target.</summary>
    public string Display => Severity.ToString().ToUpperInvariant() + " · " + Label + " · line " +
        Line.ToString(CultureInfo.InvariantCulture) + (Target.Length == 0 ? "" : " · " + Target) + " · " + Detail;
}

/// <summary>One unique external http(s) target offered for explicit opt-in URL checking.</summary>
/// <param name="Line">First one-based source line where the target appears.</param>
/// <param name="Target">Exact external URL text.</param>
internal sealed record NotebookExternalLink(int Line, string Target)
{
    /// <summary>Readable line and URL label.</summary>
    public string Display => "Line " + Line.ToString(CultureInfo.InvariantCulture) + " · " + Target;
}

/// <summary>Complete local reference-review result for one source snapshot and page set.</summary>
/// <param name="Findings">Findings in source order; an empty list means local checks passed.</param>
/// <param name="ExternalLinks">Unique http(s) targets available for explicit verification.</param>
/// <param name="InlineLinkCount">Number of inline links parsed on the page.</param>
/// <param name="ReferenceDefinitionCount">Number of reference-style definitions parsed.</param>
internal sealed record NotebookReferenceReviewResult(NotebookReferenceFinding[] Findings,
    NotebookExternalLink[] ExternalLinks, int InlineLinkCount, int ReferenceDefinitionCount)
{
    /// <summary>Number of error findings.</summary>
    public int ErrorCount => Findings.Count(item => item.Severity == NotebookReferenceSeverity.Error);

    /// <summary>Number of warning findings.</summary>
    public int WarningCount => Findings.Count(item => item.Severity == NotebookReferenceSeverity.Warning);

    /// <summary>Chrome-ready local review summary.</summary>
    public string Badge => Findings.Length == 0 ? "LOCAL CHECKS OK" : ErrorCount > 0 ? "LOCAL ERRORS" : "LOCAL WARNINGS";
}

/// <summary>On-demand local Markdown reference checks with no implicit network or file access.</summary>
internal static class NotebookReferenceReview
{
    private static readonly Regex DefinitionLine = new(@"^\s{0,3}\[([^\]\r\n]+)\]:\s*(\S+)?\s*$",
        RegexOptions.CultureInvariant | RegexOptions.Multiline);
    private static readonly Regex ReferenceUse = new(@"\[([^\]\r\n]+)\]\[([^\]\r\n]*)\]",
        RegexOptions.CultureInvariant);
    private static readonly Regex UnclosedInline = new(@"\[[^\]\r\n]+\]\([^)\r\n]*$",
        RegexOptions.CultureInvariant | RegexOptions.Multiline);

    /// <summary>Checks local Markdown reference syntax and internal notebook targets without changing source.</summary>
    /// <param name="source">Exact page source.</param>
    /// <param name="pages">All retained pages for internal target resolution.</param>
    /// <returns>Findings and unique external URLs for explicit opt-in verification.</returns>
    internal static NotebookReferenceReviewResult Review(string source, IEnumerable<NotebookPage> pages)
    {
        string text = source ?? "";
        var pageList = pages.ToArray();
        var findings = new List<NotebookReferenceFinding>();
        var definitions = new Dictionary<string, (string Label, int Line, string Target)>(StringComparer.OrdinalIgnoreCase);
        foreach (Match definition in DefinitionLine.Matches(text))
        {
            string label = definition.Groups[1].Value.Trim();
            if (label.Length == 0 || label.StartsWith("^", StringComparison.Ordinal)) continue;
            int line = LineNumber(text, definition.Index);
            string target = definition.Groups[2].Success ? definition.Groups[2].Value.Trim() : "";
            if (target.Length >= 2 && target[0] == '<' && target[^1] == '>') target = target[1..^1].Trim();
            if (target.Length == 0)
            {
                findings.Add(new NotebookReferenceFinding(NotebookReferenceSeverity.Error, "Empty reference target",
                    line, definition.Index, definition.Length, label, "The definition has no destination."));
                continue;
            }
            if (definitions.ContainsKey(label))
            {
                findings.Add(new NotebookReferenceFinding(NotebookReferenceSeverity.Error, "Duplicate reference definition",
                    line, definition.Index, definition.Length, label, "Another definition already uses this label."));
                continue;
            }
            definitions[label] = (label, line, target);
        }
        var external = new List<NotebookExternalLink>();
        var inlineLinks = NotebookInternalLinks.FindLinks(text);
        foreach (var link in inlineLinks)
        {
            var resolution = NotebookInternalLinks.Resolve(link, pageList);
            if (resolution.IsInternal)
            {
                if (resolution.Broken)
                {
                    findings.Add(new NotebookReferenceFinding(NotebookReferenceSeverity.Error, "Broken internal target",
                        link.Line, link.Start, link.Length, link.Label, resolution.PageTitle +
                        (resolution.Anchor is null ? "" : " · missing heading #" + resolution.Anchor)));
                }
            }
            else
            {
                CheckExternalTarget(link.Target, link.Line, link.Start, link.Length, link.Label, findings, external);
            }
        }
        foreach (var definition in definitions.Values)
        {
            if (NotebookInternalLinks.TryParseTarget(definition.Target, out _, out _))
            {
                var occurrence = new NotebookLinkOccurrence(definition.Label, definition.Target, 0, 0, definition.Line);
                var resolution = NotebookInternalLinks.Resolve(occurrence, pageList);
                if (resolution.Broken)
                {
                    findings.Add(new NotebookReferenceFinding(NotebookReferenceSeverity.Error, "Broken reference target",
                        definition.Line, -1, 0, definition.Label, resolution.PageTitle +
                        (resolution.Anchor is null ? "" : " · missing heading #" + resolution.Anchor)));
                }
            }
            else
            {
                CheckExternalTarget(definition.Target, definition.Line, -1, 0, definition.Label, findings, external);
            }
        }
        foreach (Match use in ReferenceUse.Matches(text))
        {
            string label = use.Groups[1].Value.Trim();
            if (label.Length == 0 || label.StartsWith("^", StringComparison.Ordinal)) continue;
            string key = (use.Groups[2].Value.Length == 0 ? label : use.Groups[2].Value).Trim();
            if (key.Length == 0 || key.StartsWith("^", StringComparison.Ordinal)) continue;
            if (!definitions.ContainsKey(key))
            {
                findings.Add(new NotebookReferenceFinding(NotebookReferenceSeverity.Error, "Missing reference definition",
                    LineNumber(text, use.Index), use.Index, use.Length, key, "No matching [label]: destination definition was found."));
            }
        }
        foreach (Match unclosed in UnclosedInline.Matches(text))
        {
            findings.Add(new NotebookReferenceFinding(NotebookReferenceSeverity.Warning, "Unclosed inline link",
                LineNumber(text, unclosed.Index), unclosed.Index, unclosed.Length, "", "The link is missing its closing parenthesis."));
        }
        var ordered = findings.OrderBy(item => item.Offset < 0 ? int.MaxValue : item.Offset)
            .ThenBy(item => item.Line).ThenBy(item => item.Label, StringComparer.Ordinal).ToArray();
        var uniqueExternal = external.GroupBy(item => item.Target, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderBy(item => item.Line).First()).ToArray();
        return new NotebookReferenceReviewResult(ordered, uniqueExternal, inlineLinks.Length, definitions.Count);
    }

    private static void CheckExternalTarget(string target, int line, int offset, int length, string label,
        List<NotebookReferenceFinding> findings, List<NotebookExternalLink> external)
    {
        if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (!Uri.TryCreate(target, UriKind.Absolute, out Uri? uri) || uri.Host.Length == 0)
            {
                findings.Add(new NotebookReferenceFinding(NotebookReferenceSeverity.Warning, "Invalid URL syntax",
                    line, offset, length, label, "The http(s) target is not a valid absolute URL."));
                return;
            }
            external.Add(new NotebookExternalLink(line, target));
            return;
        }
        if (target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            target.StartsWith("#", StringComparison.Ordinal) ||
            target.StartsWith("/", StringComparison.Ordinal) ||
            target.StartsWith("./", StringComparison.Ordinal) ||
            target.StartsWith("../", StringComparison.Ordinal)) return;
        if (target.Any(char.IsWhiteSpace) || target.StartsWith("notebook://", StringComparison.OrdinalIgnoreCase) &&
            !NotebookInternalLinks.TryParseTarget(target, out _, out _))
        {
            findings.Add(new NotebookReferenceFinding(NotebookReferenceSeverity.Warning, "Suspicious reference target",
                line, offset, length, label, "The target contains whitespace or an invalid internal notebook address."));
        }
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

/// <summary>One source line tagged for presentation-only writing aids.</summary>
/// <param name="Line">Zero-based source line.</param>
/// <param name="Text">Exact source line text.</param>
/// <param name="IsLong">Whether the nonempty prose line exceeds the display threshold.</param>
/// <param name="IsHeading">Whether the line is an ATX heading.</param>
/// <param name="InCode">Whether the line belongs to an inline or fenced code context.</param>
internal sealed record NotebookAidsLine(int Line, string Text, bool IsLong, bool IsHeading, bool InCode);

/// <summary>One prose paragraph with display sentences for optional focus presentation.</summary>
/// <param name="Index">Zero-based paragraph index in source order.</param>
/// <param name="StartLine">Zero-based first source line.</param>
/// <param name="EndLine">Zero-based last source line.</param>
/// <param name="Text">Joined display text for the paragraph.</param>
/// <param name="Sentences">Display sentences in source order.</param>
internal sealed record NotebookAidsParagraph(int Index, int StartLine, int EndLine, string Text, string[] Sentences);

/// <summary>Pure readability presentation analysis with no grammar claims and no source changes.</summary>
/// <param name="Paragraphs">Prose paragraphs in source order.</param>
/// <param name="Lines">All source lines with presentation tags.</param>
/// <param name="SentenceCount">Total display sentence count.</param>
/// <param name="WordCount">Simple word token count.</param>
/// <param name="LongLineCount">Number of long non-code source lines.</param>
internal sealed record NotebookAidsAnalysis(NotebookAidsParagraph[] Paragraphs, NotebookAidsLine[] Lines,
    int SentenceCount, int WordCount, int LongLineCount);

/// <summary>Pure presentation helpers for sentence/paragraph focus, long-line markers and text column sizing.</summary>
internal static class NotebookWritingAids
{
    /// <summary>Analyzes source lines, paragraphs and sentences without changing stored text.</summary>
    /// <param name="source">Exact Markdown source.</param>
    /// <param name="longLineThreshold">Character count above which a non-code line is marked long.</param>
    /// <returns>Presentation-only paragraph and line data.</returns>
    internal static NotebookAidsAnalysis Analyze(string source, int longLineThreshold = 100)
    {
        string text = source ?? "";
        var lines = new List<NotebookAidsLine>();
        var paragraphs = new List<NotebookAidsParagraph>();
        var paragraphLines = new List<(int Line, string Text)>();
        bool inFence = false;
        char fenceChar = '\0';
        int fenceLength = 0;
        int offset = 0, lineNumber = 0;
        void FlushParagraph()
        {
            if (paragraphLines.Count == 0) return;
            string joined = string.Join(" ", paragraphLines.Select(item => item.Text));
            paragraphs.Add(new NotebookAidsParagraph(paragraphs.Count, paragraphLines[0].Line,
                paragraphLines[^1].Line, joined, Sentences(joined)));
            paragraphLines.Clear();
        }
        while (offset <= text.Length)
        {
            int contentEnd = offset;
            while (contentEnd < text.Length && text[contentEnd] is not ('\r' or '\n')) contentEnd++;
            int next = contentEnd;
            if (next < text.Length && text[next] == '\r') next++;
            if (next < text.Length && text[next] == '\n') next++;
            string line = text[offset..contentEnd];
            string trimmed = line.Trim();
            bool fence = false;
            if (trimmed.Length >= 3 && trimmed[0] is '`' or '~')
            {
                char candidate = trimmed[0];
                int run = 1;
                while (run < trimmed.Length && trimmed[run] == candidate) run++;
                if (run >= 3)
                {
                    fence = true;
                    if (!inFence) { inFence = true; fenceChar = candidate; fenceLength = run; }
                    else if (candidate == fenceChar && run >= fenceLength && trimmed[run..].Trim().Length == 0) inFence = false;
                }
            }
            bool code = inFence || fence;
            bool heading = !code && IsAtxHeading(trimmed);
            bool longLine = !code && trimmed.Length > longLineThreshold;
            lines.Add(new NotebookAidsLine(lineNumber, line, longLine, heading, code));
            if (!code && !heading)
            {
                if (trimmed.Length == 0) FlushParagraph();
                else paragraphLines.Add((lineNumber, trimmed));
            }
            else FlushParagraph();
            if (next <= offset || next >= text.Length) break;
            offset = next;
            lineNumber++;
        }
        FlushParagraph();
        var resultParagraphs = paragraphs.ToArray();
        int sentenceCount = resultParagraphs.Sum(item => item.Sentences.Length);
        int wordCount = 0;
        bool inWord = false;
        foreach (char character in text)
        {
            bool word = char.IsLetterOrDigit(character);
            if (word && !inWord) wordCount++;
            inWord = word;
        }
        return new NotebookAidsAnalysis(resultParagraphs, lines.ToArray(), sentenceCount, wordCount,
            lines.Count(item => item.IsLong));
    }

    /// <summary>Calculates a bounded presentation column width in DIPs from a character count.</summary>
    /// <param name="characters">Target characters per line.</param>
    /// <param name="fontSize">Presentation font size in DIPs.</param>
    /// <returns>Bounded column width.</returns>
    internal static double ColumnWidthPixels(int characters, double fontSize = 14) =>
        Math.Clamp(characters * fontSize * 0.62, 240, 900);

    /// <summary>Calculates a bounded paragraph line height from a spacing multiplier.</summary>
    /// <param name="spacing">Line spacing multiplier from 1.3 through 2.2.</param>
    /// <param name="fontSize">Presentation font size in DIPs.</param>
    /// <returns>Line height in DIPs.</returns>
    internal static double LineHeightPixels(double spacing, double fontSize = 14) =>
        Math.Clamp(fontSize * spacing, fontSize * 1.3, fontSize * 2.2);

    private static bool IsAtxHeading(string trimmed)
    {
        int hashes = 0;
        while (hashes < trimmed.Length && trimmed[hashes] == '#') hashes++;
        return hashes is >= 1 and <= 6 && hashes < trimmed.Length && char.IsWhiteSpace(trimmed[hashes]);
    }

    private static string[] Sentences(string paragraph)
    {
        var sentences = new List<string>();
        int start = 0;
        for (int index = 0; index < paragraph.Length; index++)
        {
            char value = paragraph[index];
            if (value is not ('.' or '!' or '?')) continue;
            int next = index + 1;
            while (next < paragraph.Length && paragraph[next] is '"' or '\'' or ')' or ']' or '”' or '’') next++;
            if (next < paragraph.Length && !char.IsWhiteSpace(paragraph[next])) continue;
            string sentence = paragraph[start..next].Trim();
            if (sentence.Length > 0) sentences.Add(sentence);
            start = next;
        }
        string tail = start < paragraph.Length ? paragraph[start..].Trim() : "";
        if (tail.Length > 0) sentences.Add(tail);
        if (sentences.Count == 0) sentences.Add(paragraph);
        return sentences.ToArray();
    }
}
