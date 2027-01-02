using Lockdown_and_Focus.Tasks;
using System.Globalization;
using System.IO;
using System.Text;

namespace Lockdown_and_Focus.Research;

/// <summary>One explicitly saved web or local-document reading position for a task.</summary>
/// <param name="Id">Stable bookmark identity.</param>
/// <param name="Kind">Reading source kind: web, text or pdf.</param>
/// <param name="Reference">Normalized HTTP(S) address or full local file path.</param>
/// <param name="Title">Visible page title or local document name.</param>
/// <param name="LocatorKind">Locator style: scroll, heading, text, line or page.</param>
/// <param name="Locator">Exact heading, text or local line/page locator.</param>
/// <param name="PositionPercent">Fallback position from 0 to 100 for the reading source.</param>
/// <param name="Note">User-entered note explaining what to return to.</param>
/// <param name="SavedAt">Explicit save time.</param>
internal sealed record ReadingDeskBookmark(Guid Id, string Kind, string Reference, string Title,
    string LocatorKind, string Locator, double PositionPercent, string Note, DateTimeOffset SavedAt)
{
    /// <summary>Whether all fields are bounded, supported and internally consistent for their kind.</summary>
    internal bool IsValid
    {
        get
        {
            if (Id == Guid.Empty || SavedAt == default) return false;
            if (string.IsNullOrWhiteSpace(Title) || Title.Any(char.IsControl) || string.IsNullOrWhiteSpace(Note) || Note.Any(character => character == '\0'))
                return false;
            if (double.IsNaN(PositionPercent) || double.IsInfinity(PositionPercent) || PositionPercent < 0 || PositionPercent > 100)
                return false;
            string locator = Locator?.Trim() ?? "";
            if (locator.Any(char.IsControl)) return false;
            if (Kind == ReadingDesk.WebKind)
            {
                if (!FocusTasks.TryWorkspaceWebUri(Reference, out _)) return false;
                return LocatorKind switch
                {
                    ReadingDesk.ScrollLocator => locator.Length == 0,
                    ReadingDesk.HeadingLocator or ReadingDesk.TextLocator => locator.Length > 0,
                    _ => false
                };
            }
            if (Kind == ReadingDesk.TextKind)
                return Reference is not null && Path.IsPathFullyQualified(Reference) &&
                    ReadingDesk.TryLocalKind(Reference, out string textKind, out _) && textKind == ReadingDesk.TextKind &&
                    LocatorKind == ReadingDesk.LineLocator && int.TryParse(locator, NumberStyles.None, CultureInfo.InvariantCulture, out int line) && line >= 1;
            if (Kind == ReadingDesk.PdfKind)
                return Reference is not null && Path.IsPathFullyQualified(Reference) &&
                    ReadingDesk.TryLocalKind(Reference, out string pdfKind, out _) && pdfKind == ReadingDesk.PdfKind &&
                    LocatorKind == ReadingDesk.PageLocator && locator.Length > 0;
            return false;
        }
    }

    /// <summary>Single-line list label without control characters.</summary>
    internal string ListLabel
    {
        get
        {
            string kind = Kind switch
            {
                ReadingDesk.WebKind => "Web",
                ReadingDesk.TextKind => "Text",
                ReadingDesk.PdfKind => "PDF",
                _ => "Position"
            };
            string locator = LocatorKind switch
            {
                ReadingDesk.ScrollLocator => $"scroll {PositionPercent:0}%",
                ReadingDesk.HeadingLocator => $"heading \"{Locator}\"",
                ReadingDesk.TextLocator => $"text \"{Locator}\"",
                ReadingDesk.LineLocator => $"line {Locator}",
                ReadingDesk.PageLocator => $"page/section {Locator}",
                _ => "position"
            };
            string flatNote = Note.Replace('\r', ' ').Replace('\n', ' ');
            return $"{kind} · {Title} · {locator} · {flatNote}";
        }
    }
}

/// <summary>One parsed heading row in a local Markdown/text reading document.</summary>
/// <param name="Line">One-based source line number.</param>
/// <param name="Level">Markdown heading level from 1 to 6.</param>
/// <param name="Title">Visible heading text.</param>
internal sealed record ReadingOutlineEntry(int Line, int Level, string Title)
{
    /// <summary>Readable outline label with line number.</summary>
    internal string ListLabel => $"{new string('#', Math.Clamp(Level, 1, 6))} line {Line}: {Title}";
}

/// <summary>Read-only local text document snapshot with a parser-derived outline.</summary>
/// <param name="Path">Full local file path chosen explicitly by the user.</param>
/// <param name="Title">File name shown in the desk.</param>
/// <param name="Text">Exact local file text; never modified by the desk.</param>
/// <param name="Outline">Heading rows parsed from ordinary Markdown headings.</param>
internal sealed record LocalReadingDocument(string Path, string Title, string Text, ReadingOutlineEntry[] Outline)
{
    /// <summary>Number of source lines, always at least one for an empty document.</summary>
    internal int LineCount => ReadingDesk.LineCount(Text);
}

/// <summary>Outcome of an explicit resume attempt against a browser or local reading source.</summary>
/// <param name="PageMatched">Whether the saved page or local file was found unchanged enough to locate.</param>
/// <param name="UsedFallback">Whether the saved locator was unavailable and the fallback position was used.</param>
/// <param name="Message">Visible explanation of the result and any fallback.</param>
internal sealed record ReadingResumeResult(bool PageMatched, bool UsedFallback, string Message);

/// <summary>Pure rules for explicit reading positions, local text reading and saved resume fallbacks.</summary>
internal static class ReadingDesk
{
    /// <summary>Kind for explicit HTTP(S) web page positions.</summary>
    internal const string WebKind = "web";

    /// <summary>Kind for explicit local text or Markdown reading positions.</summary>
    internal const string TextKind = "text";

    /// <summary>Kind for explicit local PDF reading positions and notes.</summary>
    internal const string PdfKind = "pdf";

    /// <summary>Locator kind using only the bounded scroll percentage.</summary>
    internal const string ScrollLocator = "scroll";

    /// <summary>Locator kind matching a visible page heading.</summary>
    internal const string HeadingLocator = "heading";

    /// <summary>Locator kind matching literal visible page text.</summary>
    internal const string TextLocator = "text";

    /// <summary>Locator kind storing a one-based local text line number.</summary>
    internal const string LineLocator = "line";

    /// <summary>Locator kind storing a manually entered PDF page or section label.</summary>
    internal const string PageLocator = "page";

    private static readonly string[] textExtensions =
    {
        ".txt", ".md", ".markdown", ".log", ".csv", ".tsv", ".json", ".xml", ".yaml", ".yml", ".ini", ".cfg", ".rst"
    };

    /// <summary>Supported explicit text document extensions, displayed by the local file picker.</summary>
    internal static string TextPickerPattern => "Text and Markdown documents|" + string.Join(";", textExtensions.Select(extension => "*" + extension));

    /// <summary>Creates and validates an explicit web reading bookmark.</summary>
    /// <param name="id">New stable identity.</param>
    /// <param name="address">Current HTTP(S) page address.</param>
    /// <param name="title">Current page title or a readable fallback.</param>
    /// <param name="locatorKind">Scroll, heading or text locator style.</param>
    /// <param name="locator">Heading or text locator; empty for scroll.</param>
    /// <param name="scrollPercent">Captured or entered fallback percentage from 0 to 100.</param>
    /// <param name="note">User-entered note for returning to the page.</param>
    /// <param name="savedAt">Explicit save time.</param>
    /// <param name="error">Validation message or empty on success.</param>
    /// <returns>Validated bookmark, or null when an input is unsupported.</returns>
    internal static ReadingDeskBookmark? CreateWeb(Guid id, string address, string title, string locatorKind,
        string locator, double scrollPercent, string note, DateTimeOffset savedAt, out string error)
    {
        string normalizedAddress = (address ?? "").Trim();
        if (!FocusTasks.TryWorkspaceWebUri(normalizedAddress, out _))
        {
            error = "Enter or capture a supported HTTP or HTTPS page address without embedded credentials.";
            return null;
        }
        string normalizedKind = locatorKind switch
        {
            HeadingLocator => HeadingLocator,
            TextLocator => TextLocator,
            _ => ScrollLocator
        };
        string normalizedLocator = normalizedKind == ScrollLocator ? "" : (locator ?? "").Trim();
        if (normalizedKind != ScrollLocator && normalizedLocator.Length == 0)
        {
            error = "Enter a heading or visible text locator, or choose the goal scroll position instead.";
            return null;
        }
        double percentage = double.IsNaN(scrollPercent) || double.IsInfinity(scrollPercent) ? 0 : Math.Clamp(scrollPercent, 0, 100);
        var value = new ReadingDeskBookmark(id, WebKind, normalizedAddress, CleanSingleLine(title, normalizedAddress),
            normalizedKind, normalizedLocator, Math.Round(percentage, 1, MidpointRounding.AwayFromZero), CleanNote(note), savedAt);
        if (!value.IsValid)
        {
            error = "Enter a readable title and a required note without control characters.";
            return null;
        }
        error = "";
        return value;
    }

    /// <summary>Creates and validates an explicit local text or PDF reading bookmark.</summary>
    /// <param name="id">New stable identity.</param>
    /// <param name="path">Explicitly chosen full local file path.</param>
    /// <param name="title">Document title; falls back to the file name.</param>
    /// <param name="locatorKind">Line for text or page for PDF.</param>
    /// <param name="locator">One-based line number text or PDF page/section label.</param>
    /// <param name="positionPercent">Approximate local text percentage from 0 to 100.</param>
    /// <param name="note">User-entered note for returning to the local document.</param>
    /// <param name="savedAt">Explicit save time.</param>
    /// <param name="error">Validation message or empty on success.</param>
    /// <returns>Validated bookmark, or null when the path, locator or note is unsupported.</returns>
    internal static ReadingDeskBookmark? CreateLocal(Guid id, string path, string title, string locatorKind,
        string locator, double positionPercent, string note, DateTimeOffset savedAt, out string error)
    {
        string normalizedPath = (path ?? "").Trim();
        if (!TryLocalKind(normalizedPath, out string kind, out error))
            return null;
        string expectedKind = kind == TextKind ? LineLocator : PageLocator;
        if (locatorKind != expectedKind)
        {
            error = kind == TextKind ? "Use a one-based line number for a local text position." : "Use a page or section label for a local PDF position.";
            return null;
        }
        string normalizedLocator = (locator ?? "").Trim();
        if (kind == TextKind && (!int.TryParse(normalizedLocator, NumberStyles.None, CultureInfo.InvariantCulture, out int line) || line < 1))
        {
            error = "Enter a whole line number of at least 1 for the local text position.";
            return null;
        }
        if (kind == PdfKind && normalizedLocator.Length == 0)
        {
            error = "Enter the PDF page, section or printed locator you want to return to.";
            return null;
        }
        double percentage = double.IsNaN(positionPercent) || double.IsInfinity(positionPercent) ? 0 : Math.Clamp(positionPercent, 0, 100);
        var value = new ReadingDeskBookmark(id, kind, normalizedPath, CleanSingleLine(title, Path.GetFileName(normalizedPath)),
            expectedKind, normalizedLocator, Math.Round(percentage, 1, MidpointRounding.AwayFromZero), CleanNote(note), savedAt);
        if (!value.IsValid)
        {
            error = "Enter a readable title and a required note without control characters.";
            return null;
        }
        error = "";
        return value;
    }

    /// <summary>Checks whether a path has a supported local text or PDF extension.</summary>
    /// <param name="path">Candidate local path.</param>
    /// <param name="kind">Resolved text or pdf kind on success.</param>
    /// <param name="error">Visible unsupported-path message on failure.</param>
    /// <returns>True for a full path with a supported extension.</returns>
    internal static bool TryLocalKind(string path, out string kind, out string error)
    {
        kind = "";
        error = "";
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path.Trim()))
        {
            error = "Choose an explicit full local file path. Relative paths and arbitrary scans are not supported.";
            return false;
        }
        string extension = Path.GetExtension(path.Trim()).ToLowerInvariant();
        if (extension == ".pdf")
        {
            kind = PdfKind;
            return true;
        }
        if (textExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            kind = TextKind;
            return true;
        }
        error = "Unsupported local reading file type. Choose a plain text, Markdown, structured text or PDF document explicitly.";
        return false;
    }

    /// <summary>Reads one explicitly selected local text document without modifying it.</summary>
    /// <param name="path">Explicit local text document path.</param>
    /// <param name="error">Visible failure reason or empty on success.</param>
    /// <returns>Read-only document snapshot, or null when unsupported, missing or unreadable.</returns>
    internal static LocalReadingDocument? OpenText(string path, out string error)
    {
        if (!TryLocalKind(path, out string kind, out error)) return null;
        if (kind != TextKind)
        {
            error = "PDF documents open in the compatible Windows viewer. The reading desk stores a manual page locator and note instead of rendering the PDF itself.";
            return null;
        }
        string fullPath = Path.GetFullPath(path.Trim());
        if (!File.Exists(fullPath))
        {
            error = "The local text document could not be found. It may have moved or been removed; choose another explicit local file.";
            return null;
        }
        try
        {
            string text = File.ReadAllText(fullPath);
            return new LocalReadingDocument(fullPath, Path.GetFileName(fullPath), text, Outline(text));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            error = "Could not read the local text document: " + exception.Message;
            return null;
        }
    }

    /// <summary>Parses ordinary Markdown heading lines into a lightweight document outline.</summary>
    /// <param name="text">Exact local text to inspect; no content is changed.</param>
    /// <returns>Heading rows with one-based line numbers, ignoring fenced code blocks and empty heading text.</returns>
    internal static ReadingOutlineEntry[] Outline(string text)
    {
        var entries = new List<ReadingOutlineEntry>();
        if (string.IsNullOrEmpty(text)) return entries.ToArray();
        string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        bool fenced = false;
        for (int index = 0; index < lines.Length; index++)
        {
            string candidate = lines[index].TrimStart();
            if (candidate.StartsWith("```", StringComparison.Ordinal) || candidate.StartsWith("~~~", StringComparison.Ordinal))
            {
                fenced = !fenced;
                continue;
            }
            if (fenced) continue;
            int hashes = 0;
            while (hashes < candidate.Length && hashes < 6 && candidate[hashes] == '#') hashes++;
            if (hashes == 0 || hashes >= candidate.Length || candidate[hashes] != ' ') continue;
            string heading = candidate[(hashes + 1)..].Trim().TrimEnd('#').Trim();
            if (heading.Length > 0)
                entries.Add(new ReadingOutlineEntry(index + 1, hashes, heading));
        }
        return entries.ToArray();
    }

    /// <summary>Counts logical lines in a local text snapshot.</summary>
    /// <param name="text">Exact local document text.</param>
    /// <returns>Line count, at least one.</returns>
    internal static int LineCount(string text) =>
        string.IsNullOrEmpty(text) ? 1 : text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Length;

    /// <summary>Converts a one-based line number into an approximate bounded reading percentage.</summary>
    /// <param name="line">One-based line number.</param>
    /// <param name="lineCount">Current document line count.</param>
    /// <returns>Bounded percentage from 0 to 100.</returns>
    internal static double PercentForLine(int line, int lineCount)
    {
        int count = Math.Max(1, lineCount);
        return count <= 1 ? 0 : Math.Clamp((line - 1) * 100d / (count - 1), 0, 100);
    }

    /// <summary>Resolves a saved line against changed local text, offering a percentage fallback if the line no longer exists.</summary>
    /// <param name="savedLine">One-based line number stored with the bookmark.</param>
    /// <param name="fallbackPercent">Stored fallback percentage from 0 to 100.</param>
    /// <param name="lineCount">Current document line count.</param>
    /// <param name="resolvedLine">One-based line to select, clamped into the current document.</param>
    /// <param name="usedFallback">True when the saved line no longer exists and the percentage position was used.</param>
    internal static void ResolveLine(int savedLine, double fallbackPercent, int lineCount, out int resolvedLine, out bool usedFallback)
    {
        int count = Math.Max(1, lineCount);
        if (savedLine >= 1 && savedLine <= count)
        {
            resolvedLine = savedLine;
            usedFallback = false;
            return;
        }
        double percent = double.IsNaN(fallbackPercent) || double.IsInfinity(fallbackPercent) ? 0 : Math.Clamp(fallbackPercent, 0, 100);
        resolvedLine = Math.Clamp((int)Math.Round(percent / 100d * (count - 1), MidpointRounding.AwayFromZero) + 1, 1, count);
        usedFallback = true;
    }

    /// <summary>Compares saved and current HTTP(S) pages by scheme, server and path/query, ignoring fragments.</summary>
    /// <param name="savedAddress">Explicit saved page address.</param>
    /// <param name="currentAddress">Current browser page address, if any.</param>
    /// <returns>True when both are supported addresses for the same page ignoring URL fragments.</returns>
    internal static bool SamePage(string? savedAddress, string? currentAddress)
    {
        if (!FocusTasks.TryWorkspaceWebUri(savedAddress ?? "", out Uri? saved) || saved is null) return false;
        if (!FocusTasks.TryWorkspaceWebUri(currentAddress ?? "", out Uri? current) || current is null) return false;
        return Uri.Compare(saved, current, UriComponents.SchemeAndServer | UriComponents.PathAndQuery, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;
    }

    /// <summary>Builds the visible resume guidance and fallback state for a web bookmark on the current page.</summary>
    /// <param name="bookmark">Saved web bookmark.</param>
    /// <param name="currentAddress">Current browser address.</param>
    /// <returns>Plan stating whether the page matches and what fallback text to show.</returns>
    internal static ReadingResumeResult PlanWebResume(ReadingDeskBookmark bookmark, string? currentAddress)
    {
        if (bookmark.Kind != WebKind)
            return new ReadingResumeResult(false, false, "Only saved web positions can be resumed on a webpage.");
        if (!SamePage(bookmark.Reference, currentAddress))
            return new ReadingResumeResult(false, true,
                $"Saved page differs from the current page. Open the saved address explicitly, then choose Resume reading again. Fallback position: {bookmark.PositionPercent:0.#}%.");
        string locator = bookmark.LocatorKind switch
        {
            HeadingLocator => $"Locate heading \"{bookmark.Locator}\"",
            TextLocator => $"Locate text \"{bookmark.Locator}\"",
            _ => $"Scroll to {bookmark.PositionPercent:0.#}%"
        };
        return new ReadingResumeResult(true, false,
            $"{locator}; if it is missing, the fallback is {bookmark.PositionPercent:0.#}% of the saved page.");
    }

    /// <summary>Filters saved reading positions by literal words and kind without changing them.</summary>
    /// <param name="bookmarks">Saved positions in stored order.</param>
    /// <param name="query">Optional literal words matched against title, reference, locator and note.</param>
    /// <param name="kindFilter">All, Web, Text or PDF.</param>
    /// <returns>Matching bookmarks in original order.</returns>
    internal static ReadingDeskBookmark[] Filter(IEnumerable<ReadingDeskBookmark> bookmarks, string? query, string? kindFilter)
    {
        string[] words = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string filter = kindFilter ?? "All";
        bool KindMatches(string kind) => filter switch
        {
            "Web" => kind == WebKind,
            "Text" => kind == TextKind,
            "PDF" => kind == PdfKind,
            _ => true
        };
        return bookmarks.Where(item => item is { IsValid: true } && KindMatches(item.Kind) &&
            words.All(word => (item.Title + "\n" + item.Reference + "\n" + item.Locator + "\n" + item.Note)
                .Contains(word, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    /// <summary>Checks that two bookmark arrays are valid, unique by identity and identical field by field.</summary>
    /// <param name="first">First snapshot.</param>
    /// <param name="second">Second snapshot.</param>
    /// <returns>True when both snapshots are valid and equal.</returns>
    internal static bool SameDeck(ReadingDeskBookmark[]? first, ReadingDeskBookmark[]? second) =>
        first is not null && second is not null && ValidDeck(first) && ValidDeck(second) &&
        first.Length == second.Length && first.Zip(second, (left, right) => left == right).All(equal => equal);

    /// <summary>Checks that every saved bookmark is valid and identities are unique.</summary>
    /// <param name="bookmarks">Candidate saved positions.</param>
    /// <returns>True when the complete snapshot is valid.</returns>
    internal static bool ValidDeck(ReadingDeskBookmark[]? bookmarks) =>
        bookmarks is not null && bookmarks.All(item => item is { IsValid: true }) &&
        bookmarks.Select(item => item.Id).Distinct().Count() == bookmarks.Length;

    /// <summary>Formats a selected bookmark as copyable plain text with an explicit local path notice.</summary>
    /// <param name="bookmark">Saved reading position.</param>
    /// <returns>Read-only details for review and copying.</returns>
    internal static string FormatDetails(ReadingDeskBookmark bookmark)
    {
        string locator = bookmark.LocatorKind switch
        {
            ScrollLocator => "Goal scroll position",
            HeadingLocator => "Heading locator",
            TextLocator => "Visible text locator",
            LineLocator => "Local text line",
            PageLocator => "PDF page or section locator",
            _ => "Locator"
        };
        return $"Title: {bookmark.Title}\nKind: {bookmark.Kind}\nReference: {bookmark.Reference}\n" +
            $"{locator}: {(bookmark.Locator.Length == 0 ? "(none)" : bookmark.Locator)}\n" +
            $"Fallback position: {bookmark.PositionPercent:0.#}%\nNote: {bookmark.Note}\nSaved: {bookmark.SavedAt.LocalDateTime:g}";
    }

    /// <summary>Summarizes saved positions by source kind for the desk header and tests.</summary>
    /// <param name="bookmarks">Saved reading positions.</param>
    /// <returns>Readable count summary with an explicit no-automatic-save boundary.</returns>
    internal static string Summary(ReadingDeskBookmark[] bookmarks) =>
        $"{bookmarks.Length} saved reading position(s) · {bookmarks.Count(item => item.Kind == WebKind)} web · " +
        $"{bookmarks.Count(item => item.Kind == TextKind)} local text · {bookmarks.Count(item => item.Kind == PdfKind)} PDF. " +
        "Positions are saved only when you choose Save bookmarks; browsing and opening local documents never save positions automatically.";

    private static string CleanSingleLine(string? value, string fallback)
    {
        string text = new((value ?? "").Where(character => !char.IsControl(character)).ToArray());
        text = text.Trim();
        return text.Length == 0 ? fallback : text;
    }

    private static string CleanNote(string? value) => (value ?? "").Trim();
}
