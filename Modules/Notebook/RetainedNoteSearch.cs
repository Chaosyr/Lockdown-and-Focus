using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Tasks;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lockdown_and_Focus.Notebook;

/// <summary>Fields available to a literal search over retained notebook pages.</summary>
internal enum RetainedNoteSearchField
{
    /// <summary>Search page titles and Markdown source.</summary>
    All,
    /// <summary>Search page titles only.</summary>
    Title,
    /// <summary>Search Markdown source only.</summary>
    Body
}

/// <summary>Explicit literal search settings for configured tasks' retained notebook pages.</summary>
/// <param name="Text">Literal word or phrase to find. Leading and trailing whitespace is ignored.</param>
/// <param name="TaskFilter">Optional exact task name filter; empty searches all selected tasks.</param>
/// <param name="Field">Title or Markdown source fields to inspect.</param>
/// <param name="MatchCase">Whether letter case must match exactly.</param>
/// <param name="WholeWord">Whether matches must respect word boundaries.</param>
internal sealed record RetainedNoteSearchQuery(
    string Text = "",
    string TaskFilter = "",
    RetainedNoteSearchField Field = RetainedNoteSearchField.All,
    bool MatchCase = false,
    bool WholeWord = false);

/// <summary>One retained notebook page supplied to the pure search operation.</summary>
/// <param name="Task">Configured task that owns the page.</param>
/// <param name="PageId">Stable page identifier; empty identifies the original Notes page.</param>
/// <param name="Title">Visible page title.</param>
/// <param name="Text">Exact Markdown source for this page.</param>
internal sealed record RetainedNotePage(string Task, Guid PageId, string Title, string Text);

/// <summary>Bounded result for one matching retained page; full note source is never stored here.</summary>
/// <param name="Task">Configured task that owns the matching page.</param>
/// <param name="PageId">Stable page identifier; empty identifies the original Notes page.</param>
/// <param name="PageTitle">Visible page title at scan time.</param>
/// <param name="LineNumber">One-based line in the Markdown source for a body match, or zero for a title-only match.</param>
/// <param name="Snippet">One-line compact excerpt around the first match, bounded by <see cref="RetainedNoteSearch.MaximumSnippetLength"/>.</param>
/// <param name="MatchCount">Total literal matches in the selected fields for this page.</param>
/// <param name="TitleMatched">Whether the page title contained a match.</param>
internal sealed record RetainedNoteSearchResult(
    string Task,
    Guid PageId,
    string PageTitle,
    int LineNumber,
    string Snippet,
    int MatchCount,
    bool TitleMatched);

/// <summary>Read problem for one task; reported instead of silently hiding malformed retained data.</summary>
/// <param name="Task">Task whose checkpoint could not be read.</param>
/// <param name="Message">Local diagnostic for the read or validation failure.</param>
internal sealed record RetainedNoteSearchError(string Task, string Message);

/// <summary>Bounded cross-task search result containing snippets and per-task read diagnostics only.</summary>
/// <param name="Results">Matching page results in configured task and page order.</param>
/// <param name="Errors">Task-specific checkpoint read or validation errors.</param>
/// <param name="TasksScanned">Tasks in scope whose local checkpoint storage was inspected.</param>
/// <param name="PagesScanned">Retained pages scanned for the query.</param>
/// <param name="TotalMatches">Sum of match counts across the returned page results.</param>
/// <param name="Cancelled">Whether cancellation stopped the scan before all in-scope tasks were processed.</param>
internal sealed record RetainedNoteSearchOutcome(
    RetainedNoteSearchResult[] Results,
    RetainedNoteSearchError[] Errors,
    int TasksScanned,
    int PagesScanned,
    int TotalMatches,
    bool Cancelled);

/// <summary>Pure literal search rules and task-by-task checkpoint scanning for retained notebook pages.</summary>
/// <remarks>The scanner reads and releases one task checkpoint at a time off the UI thread. It never retains
/// complete page documents in result objects and never reads browser history, session records or external files.</remarks>
internal static class RetainedNoteSearch
{
    /// <summary>Maximum characters in a displayed snippet, including optional ellipses.</summary>
    internal const int MaximumSnippetLength = 180;

    /// <summary>Validates the explicit query before a scan is started.</summary>
    /// <param name="query">Candidate query.</param>
    /// <returns>A user-facing problem, or null when the query contains a non-whitespace literal.</returns>
    internal static string? Validate(RetainedNoteSearchQuery? query)
    {
        if (query is null || string.IsNullOrWhiteSpace(query.Text))
            return "Enter a word or phrase to search retained notebook pages.";
        return null;
    }

    /// <summary>Checks whether a task name is included by an optional exact task filter.</summary>
    /// <param name="task">Configured task name.</param>
    /// <param name="filter">Optional task name filter; empty includes every task.</param>
    /// <returns>True when the filter is empty or matches the task name without case sensitivity.</returns>
    internal static bool TaskMatchesFilter(string? task, string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter)) return true;
        if (string.IsNullOrWhiteSpace(task)) return false;
        return string.Equals(task.Trim(), filter.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Searches one retained page and computes a bounded snippet without changing the page.</summary>
    /// <param name="query">Validated literal search settings.</param>
    /// <param name="page">Retained page to inspect.</param>
    /// <returns>A result with match count and compact snippet, or null when nothing matches or the page is invalid.</returns>
    internal static RetainedNoteSearchResult? SearchPage(RetainedNoteSearchQuery? query, RetainedNotePage? page)
    {
        if (query is null || Validate(query) is not null || page is null ||
            string.IsNullOrWhiteSpace(page.Task) || string.IsNullOrWhiteSpace(page.Title) || page.Text is null ||
            !TaskMatchesFilter(page.Task, query.TaskFilter))
            return null;
        string term = query.Text.Trim();
        bool searchTitle = query.Field is RetainedNoteSearchField.All or RetainedNoteSearchField.Title;
        bool searchBody = query.Field is RetainedNoteSearchField.All or RetainedNoteSearchField.Body;
        int titleFirst = -1, bodyFirst = -1;
        int titleMatches = searchTitle ? CountMatches(page.Title, term, query.MatchCase, query.WholeWord, out titleFirst) : 0;
        int bodyMatches = searchBody ? CountMatches(page.Text, term, query.MatchCase, query.WholeWord, out bodyFirst) : 0;
        if (titleMatches == 0 && bodyMatches == 0)
            return null;
        bool bodyMatched = bodyMatches > 0;
        string snippet = bodyMatched
            ? Snippet(page.Text, bodyFirst, term.Length)
            : Snippet(page.Title, titleFirst, term.Length);
        int lineNumber = bodyMatched ? LineNumberAt(page.Text, bodyFirst) : 0;
        return new RetainedNoteSearchResult(
            page.Task.Trim(),
            page.PageId,
            page.Title,
            lineNumber,
            snippet,
            titleMatches + bodyMatches,
            titleMatches > 0);
    }

    /// <summary>Yields results one page at a time from a lazy page source, checking cancellation before each page.</summary>
    /// <param name="query">Literal search settings.</param>
    /// <param name="pages">Pages supplied by the caller in display order.</param>
    /// <param name="cancellationToken">Cancellation signal for outdated scans.</param>
    /// <returns>Page results in the supplied order; each result contains only a bounded snippet.</returns>
    internal static IEnumerable<RetainedNoteSearchResult> SearchPages(
        RetainedNoteSearchQuery query,
        IEnumerable<RetainedNotePage> pages,
        CancellationToken cancellationToken = default)
    {
        if (Validate(query) is not null || pages is null)
            yield break;
        foreach (RetainedNotePage page in pages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RetainedNoteSearchResult? result = SearchPage(query, page);
            if (result is not null)
                yield return result;
        }
    }

    /// <summary>Scans configured tasks one local checkpoint at a time and returns only bounded snippets and errors.</summary>
    /// <param name="query">Literal search settings.</param>
    /// <param name="tasks">Configured tasks in display order; only their retained notebook pages are inspected.</param>
    /// <param name="directoryPath">Local focus-tool storage directory containing task checkpoints.</param>
    /// <param name="cancellationToken">Cancellation signal checked before each task and page.</param>
    /// <returns>Bounded search results, per-task read errors and scan counts.</returns>
    /// <exception cref="ArgumentException">Thrown when no storage directory is supplied.</exception>
    internal static RetainedNoteSearchOutcome SearchTasks(
        RetainedNoteSearchQuery? query,
        IEnumerable<FocusTask>? tasks,
        string directoryPath,
        CancellationToken cancellationToken = default)
    {
        if (query is null || Validate(query) is not null)
            return new(Array.Empty<RetainedNoteSearchResult>(), Array.Empty<RetainedNoteSearchError>(), 0, 0, 0, false);
        if (string.IsNullOrWhiteSpace(directoryPath))
            throw new ArgumentException("A local storage directory is required.", nameof(directoryPath));
        var results = new List<RetainedNoteSearchResult>();
        var errors = new List<RetainedNoteSearchError>();
        int tasksScanned = 0, pagesScanned = 0, totalMatches = 0;
        try
        {
            foreach (FocusTask? task in tasks ?? Array.Empty<FocusTask>())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (task is null || string.IsNullOrWhiteSpace(task.TaskName) ||
                    !TaskMatchesFilter(task.TaskName, query.TaskFilter))
                    continue;
                tasksScanned++;
                CheckpointRead read = ReadTaskPages(task.TaskName, directoryPath, cancellationToken);
                if (read.Error is not null)
                {
                    errors.Add(new RetainedNoteSearchError(task.TaskName.Trim(), read.Error));
                    continue;
                }
                foreach (RetainedNotePage page in read.Pages)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    pagesScanned++;
                    RetainedNoteSearchResult? result = SearchPage(query, page);
                    if (result is null) continue;
                    results.Add(result);
                    totalMatches += result.MatchCount;
                }
            }
            return new(results.ToArray(), errors.ToArray(), tasksScanned, pagesScanned, totalMatches, false);
        }
        catch (OperationCanceledException)
        {
            return new(results.ToArray(), errors.ToArray(), tasksScanned, pagesScanned, totalMatches, true);
        }
    }

    /// <summary>Locates a page's first body match offset without retaining source; used only by explicit navigation checks.</summary>
    /// <param name="source">Current page source text.</param>
    /// <param name="query">Literal search settings.</param>
    /// <returns>Character offset of the first body match, or -1 when absent or invalid.</returns>
    internal static int FindBodyMatch(string? source, RetainedNoteSearchQuery? query)
    {
        if (source is null || query is null || Validate(query) is not null) return -1;
        string term = query.Text.Trim();
        CountMatches(source, term, query.MatchCase, query.WholeWord, out int first);
        return first;
    }

    /// <summary>Builds a compact one-line snippet around the first match, bounded to the requested maximum.</summary>
    /// <param name="source">Source field containing the match.</param>
    /// <param name="index">Zero-based match offset in <paramref name="source"/>.</param>
    /// <param name="length">Match length in UTF-16 code units.</param>
    /// <param name="maximumLength">Maximum snippet characters; clamped to <see cref="MaximumSnippetLength"/>.</param>
    /// <returns>A whitespace-collapsed excerpt with ellipses when context was trimmed, or empty for invalid bounds.</returns>
    internal static string Snippet(string? source, int index, int length, int maximumLength = MaximumSnippetLength)
    {
        if (string.IsNullOrEmpty(source) || index < 0 || index >= source.Length || maximumLength <= 0)
            return "";
        int maximum = Math.Min(maximumLength, MaximumSnippetLength);
        int span = Math.Clamp(length, 1, source.Length - index);
        int matchBudget = Math.Min(span, maximum);
        int start = Math.Max(0, index - Math.Max(0, (maximum - matchBudget) / 2));
        int end = Math.Min(source.Length, start + maximum);
        if (end < index + matchBudget)
        {
            end = Math.Min(source.Length, index + matchBudget);
            start = Math.Max(0, end - maximum);
        }
        if (start > index) start = index;
        string raw = source.Substring(start, end - start);
        var compact = new StringBuilder(raw.Length);
        bool pendingSpace = false;
        foreach (char character in raw)
        {
            if (char.IsWhiteSpace(character))
            {
                if (compact.Length > 0) pendingSpace = true;
                continue;
            }
            if (pendingSpace) { compact.Append(' '); pendingSpace = false; }
            compact.Append(character);
        }
        string text = compact.ToString().Trim();
        bool prefix = start > 0;
        bool suffix = end < source.Length;
        int available = maximum - (prefix ? 1 : 0) - (suffix ? 1 : 0);
        if (available < 1)
        {
            prefix = false;
            suffix = false;
            available = maximum;
        }
        if (text.Length > available)
        {
            suffix = true;
            int trimmedAvailable = maximum - (prefix ? 1 : 0) - 1;
            if (trimmedAvailable < 1)
            {
                prefix = false;
                suffix = false;
                trimmedAvailable = maximum;
            }
            text = text[..Math.Min(trimmedAvailable, text.Length)].TrimEnd();
            if (text.Length == 0) text = compact.ToString().Trim();
            if (text.Length > trimmedAvailable) text = text[..trimmedAvailable];
        }
        return (prefix ? "…" : "") + text + (suffix ? "…" : "");
    }

    /// <summary>Computes the one-based line containing a source offset, treating CRLF as one break.</summary>
    /// <param name="source">Markdown source text.</param>
    /// <param name="index">Zero-based source offset.</param>
    /// <returns>One-based line number, or 1 for the start of an empty source.</returns>
    internal static int LineNumberAt(string? source, int index)
    {
        if (string.IsNullOrEmpty(source) || index <= 0) return 1;
        int limit = Math.Min(index, source.Length);
        int line = 1;
        for (int position = 0; position < limit; position++)
        {
            if (source[position] == '\r')
            {
                line++;
                if (position + 1 < limit && source[position + 1] == '\n') position++;
            }
            else if (source[position] == '\n')
            {
                line++;
            }
        }
        return line;
    }

    /// <summary>Formats scan counts, cancellation state and task read errors for the dialog's live summary.</summary>
    /// <param name="outcome">Completed scan outcome.</param>
    /// <returns>Plain-language summary that never claims notes were changed or tasks switched.</returns>
    internal static string Summary(RetainedNoteSearchOutcome? outcome)
    {
        if (outcome is null) return "";
        if (outcome.Cancelled)
            return $"Search cancelled after {outcome.PagesScanned.ToString("N0", CultureInfo.InvariantCulture)} page(s) across " +
                $"{outcome.TasksScanned.ToString("N0", CultureInfo.InvariantCulture)} task(s). Nothing was opened or changed.";
        string results = outcome.Results.Length == 0
            ? "No matching retained notebook pages."
            : $"{outcome.Results.Length.ToString("N0", CultureInfo.InvariantCulture)} page(s) with " +
                $"{outcome.TotalMatches.ToString("N0", CultureInfo.InvariantCulture)} match(es)";
        string errors = outcome.Errors.Length == 0
            ? ""
            : $" · {outcome.Errors.Length.ToString("N0", CultureInfo.InvariantCulture)} task read error(s)";
        return results + " · " + outcome.PagesScanned.ToString("N0", CultureInfo.InvariantCulture) + " page(s) scanned across " +
            outcome.TasksScanned.ToString("N0", CultureInfo.InvariantCulture) + " task(s)" + errors +
            " · No task was switched and no note was changed.";
    }

    /// <summary>Reads one task checkpoint, validates retained fields and releases the full page content before the next task.</summary>
    /// <param name="task">Exact configured task name.</param>
    /// <param name="directoryPath">Local focus-tool storage directory.</param>
    /// <param name="cancellationToken">Cancellation signal checked before opening the checkpoint.</param>
    /// <returns>Current retained pages or a task-specific diagnostic; a missing checkpoint is normal and returns no pages.</returns>
    private static CheckpointRead ReadTaskPages(string task, string directoryPath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string path = CheckpointPath(directoryPath, task);
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            RetainedCheckpointFile? file = JsonSerializer.Deserialize<RetainedCheckpointFile>(stream);
            if (file is null || !ValidCheckpoint(file))
                return new(Array.Empty<RetainedNotePage>(), "Invalid retained task checkpoint.");
            NotebookPage[] additional;
            if (file.NotebookPages is null)
            {
                additional = Array.Empty<NotebookPage>();
            }
            else
            {
                additional = new NotebookPage[file.NotebookPages.Length];
                for (int index = 0; index < file.NotebookPages.Length; index++)
                {
                    RetainedPageFile? raw = file.NotebookPages[index];
                    if (raw is null || raw.Id == Guid.Empty || string.IsNullOrWhiteSpace(raw.Title) || raw.Text is null)
                        return new(Array.Empty<RetainedNotePage>(), "Invalid retained notebook pages.");
                    additional[index] = new NotebookPage(raw.Id, raw.Title, raw.Text);
                }
                if (!NotebookWorkspace.ValidPages(additional))
                    return new(Array.Empty<RetainedNotePage>(), "Invalid retained notebook pages.");
            }
            string primary = file.Notebook ?? file.Parked ?? "";
            var pages = new List<RetainedNotePage>(additional.Length + 1)
            {
                new(task.Trim(), Guid.Empty, "Notes", primary)
            };
            pages.AddRange(additional.Select(page => new RetainedNotePage(task.Trim(), page.Id, page.Title, page.Text)));
            return new(pages.ToArray(), null);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(Array.Empty<RetainedNotePage>(), null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return new(Array.Empty<RetainedNotePage>(), "Could not read retained notes: " + exception.Message);
        }
    }

    /// <summary>Computes the existing task-local checkpoint path without mutating the shared store cache.</summary>
    /// <param name="directoryPath">Local focus-tool storage directory.</param>
    /// <param name="task">Configured task name.</param>
    /// <returns>Exact task-checkpoint JSON path used by the application store.</returns>
    private static string CheckpointPath(string directoryPath, string task)
    {
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(task.Trim().ToUpperInvariant())));
        return Path.Combine(directoryPath, "task-checkpoint-" + hash + ".json");
    }

    /// <summary>Mirrors the validated core checkpoint fields without deserializing revision batches or page bodies from other tasks.</summary>
    /// <param name="file">Lightweight deserialized checkpoint view.</param>
    /// <returns>True when the retained checkpoint has valid progress, checklist and note fields.</returns>
    private static bool ValidCheckpoint(RetainedCheckpointFile file) =>
        file.Progress is { } progress &&
        progress.Unit is not null && progress.NextAction is not null &&
        progress.Target is >= 0 and <= int.MaxValue && progress.Completed is >= 0 and <= int.MaxValue &&
        (progress.MinimumTarget is null || (progress.MinimumTarget > 0 && progress.MinimumTarget < progress.Target)) &&
        progress.CheckInMinutes is 0 or 15 or 25 or 45 or 60 &&
        file.Steps is not null && file.Steps.All(step => step is not null && !string.IsNullOrWhiteSpace(step.Text)) &&
        file.Parked is not null;

    /// <summary>Counts valid literal matches in one field and reports the first accepted offset.</summary>
    /// <param name="source">Field text to inspect.</param>
    /// <param name="term">Nonempty literal term.</param>
    /// <param name="matchCase">Whether letter case must match exactly.</param>
    /// <param name="wholeWord">Whether word boundaries are enforced.</param>
    /// <param name="first">Zero-based offset of the first accepted match, or -1.</param>
    /// <returns>Total number of accepted non-overlapping matches.</returns>
    private static int CountMatches(string? source, string term, bool matchCase, bool wholeWord, out int first)
    {
        first = -1;
        if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(term)) return 0;
        StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        int count = 0;
        int searchFrom = 0;
        while (searchFrom <= source.Length - term.Length)
        {
            int index = source.IndexOf(term, searchFrom, comparison);
            if (index < 0) break;
            bool accepted = !wholeWord ||
                ((!IsWordCharacter(term[0]) || index == 0 || !IsWordCharacter(source[index - 1])) &&
                 (!IsWordCharacter(term[^1]) || index + term.Length >= source.Length || !IsWordCharacter(source[index + term.Length])));
            if (accepted)
            {
                count++;
                if (first < 0) first = index;
            }
            searchFrom = index + Math.Max(1, term.Length);
        }
        return count;
    }

    /// <summary>Recognizes letters, digits and underscore as whole-word boundary characters.</summary>
    /// <param name="character">Character adjacent to a candidate match.</param>
    /// <returns>True when the character belongs to a word for whole-word matching.</returns>
    private static bool IsWordCharacter(char character) => char.IsLetterOrDigit(character) || character == '_';

    /// <summary>Result of reading one task's retained notebook pages.</summary>
    /// <param name="Pages">Pages for the task, or an empty array on error or absence.</param>
    /// <param name="Error">Read or validation error, or null.</param>
    private sealed record CheckpointRead(RetainedNotePage[] Pages, string? Error);
}

/// <summary>Minimal read view of one retained checkpoint; unknown fields are skipped by the serializer.</summary>
internal sealed class RetainedCheckpointFile
{
    /// <summary>Retained progress required by the checkpoint validation contract.</summary>
    public FocusProgress? Progress { get; set; }

    /// <summary>Retained checklist required by the checkpoint validation contract.</summary>
    public FocusStep[]? Steps { get; set; }

    /// <summary>Legacy combined work notes when <see cref="Notebook"/> is null.</summary>
    public string? Parked { get; set; }

    /// <summary>Current work-notes source; null identifies a legacy combined-notes checkpoint.</summary>
    public string? Notebook { get; set; }

    /// <summary>Additional independent notebook pages, or null for older checkpoints.</summary>
    public RetainedPageFile?[]? NotebookPages { get; set; }
}

/// <summary>Serialized page shape used only to validate retained notebook pages.</summary>
internal sealed class RetainedPageFile
{
    /// <summary>Stable additional-page identifier.</summary>
    public Guid Id { get; set; }

    /// <summary>Visible page title.</summary>
    public string? Title { get; set; }

    /// <summary>Exact Markdown source.</summary>
    public string? Text { get; set; }
}
