using System.Globalization;
using System.Text;

namespace Lockdown_and_Focus.Research;

/// <summary>Result of checking one cloze answer or one practice question.</summary>
internal enum StudyAnswerState
{
    Unanswered,
    Correct,
    Incorrect
}

/// <summary>One hidden span within an exact cloze passage with optional accepted alternatives.</summary>
/// <param name="Start">Zero-based start offset in the exact source passage.</param>
/// <param name="Length">Positive number of characters hidden by this blank.</param>
/// <param name="Alternatives">Optional user-entered extra accepted answers; the exact source span is always accepted.</param>
internal sealed record ClozeBlank(int Start, int Length, string[] Alternatives)
{
    /// <summary>Exclusive end offset in the source passage.</summary>
    internal int End => Start + Length;

    /// <summary>Whether this blank fits the supplied exact passage and has clean alternatives.</summary>
    /// <param name="source">Exact passage text.</param>
    /// <returns>True when offsets fit and alternatives are trimmed, nonblank and distinct.</returns>
    internal bool IsValid(string source) => source is not null && Start >= 0 && Length > 0 && End <= source.Length &&
        StudyTools.ValidTrimmedList(Alternatives);

    /// <summary>Exact answer text taken from the source passage, preserving punctuation and case.</summary>
    /// <param name="source">Exact passage text.</param>
    /// <returns>Selected source substring.</returns>
    internal string Answer(string source) => source.Substring(Start, Length);
}

/// <summary>One task-local cloze exercise built from an exact selected or typed passage.</summary>
/// <param name="Id">Stable exercise identity within the task.</param>
/// <param name="Title">User-authored title.</param>
/// <param name="SourceText">Exact passage text whose offsets the blanks use.</param>
/// <param name="SourcePageKey">Notebook page identity in D format for captured passages, or empty for manual passages.</param>
/// <param name="SourceTitle">Captured notebook page title, or empty for manual passages.</param>
/// <param name="Blanks">Ordered, non-overlapping hidden spans.</param>
/// <param name="Notes">Optional user notes; saved without automatic extraction.</param>
internal sealed record ClozeExercise(
    Guid Id,
    string Title,
    string SourceText,
    string SourcePageKey,
    string SourceTitle,
    ClozeBlank[] Blanks,
    string Notes)
{
    /// <summary>Whether this exercise keeps an explicit captured notebook source reference.</summary>
    internal bool HasSource => SourcePageKey is { Length: > 0 };

    /// <summary>Whether source identity fields agree with manual or captured state.</summary>
    internal bool SourceValid => SourcePageKey is not null && SourceTitle is not null &&
        (SourcePageKey.Length == 0
            ? SourceTitle.Length == 0
            : Guid.TryParseExact(SourcePageKey, "D", out _) && !string.IsNullOrWhiteSpace(SourceTitle));

    /// <summary>Whether exercise title, exact passage, blanks, source reference and notes are valid.</summary>
    internal bool IsValid => Id != Guid.Empty && Title is not null && Title.Length > 0 && Title == Title.Trim() &&
        SourceText is not null && !string.IsNullOrWhiteSpace(SourceText) && Notes is not null &&
        Blanks is { Length: > 0 } && StudyTools.ValidClozeBlanks(SourceText, Blanks) && SourceValid;

    /// <summary>Single-line list label for the exercise manager.</summary>
    internal string ListLabel => $"{Title} · {Blanks?.Length ?? 0} blank(s)" + (HasSource ? " · source" : " · manual");
}

/// <summary>Pure cloze creation, selection, preview, answer checking and rendering helpers.</summary>
internal static class ClozeExercises
{
    /// <summary>Formats a notebook page identity for source references.</summary>
    /// <param name="pageId">Notebook page identity, including Guid.Empty for the original page.</param>
    /// <returns>Page identity in D format.</returns>
    internal static string SourceKey(Guid pageId) => pageId.ToString("D");

    /// <summary>Parses one-alternative-per-line text into trimmed, nonblank, case-insensitively distinct answers.</summary>
    /// <param name="text">User-entered alternatives, one per line.</param>
    /// <returns>Normalized alternatives in first-seen order.</returns>
    internal static string[] ParseAlternatives(string? text) =>
        StudyTools.NormalizeTextLines(text).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Formats accepted alternatives for editing, one per line.</summary>
    /// <param name="alternatives">Alternatives to format.</param>
    /// <returns>Newline-separated alternatives.</returns>
    internal static string FormatAlternatives(IEnumerable<string>? alternatives) =>
        string.Join("\n", StudyTools.NormalizeTextLines(string.Join("\n", alternatives ?? Array.Empty<string>())));

    /// <summary>Creates and validates a complete cloze exercise without changing any task data.</summary>
    /// <param name="id">Fresh stable identity.</param>
    /// <param name="title">Exercise title.</param>
    /// <param name="sourceText">Exact passage text.</param>
    /// <param name="sourcePageKey">Captured page identity in D format, or empty for a manual passage.</param>
    /// <param name="sourceTitle">Captured page title, or empty for a manual passage.</param>
    /// <param name="blanks">Blank spans relative to the exact passage.</param>
    /// <param name="notes">Optional notes.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid exercise, or null with an explanation.</returns>
    internal static ClozeExercise? Create(Guid id, string? title, string? sourceText, string? sourcePageKey,
        string? sourceTitle, ClozeBlank[]? blanks, string? notes, out string error)
    {
        error = "";
        if (id == Guid.Empty)
        {
            error = "An exercise needs a fresh identity.";
            return null;
        }
        string titleText = (title ?? "").Trim();
        if (titleText.Length == 0)
        {
            error = "Enter a title for this cloze exercise.";
            return null;
        }
        string passage = sourceText ?? "";
        if (string.IsNullOrWhiteSpace(passage))
        {
            error = "Provide an exact passage before adding blanks.";
            return null;
        }
        string key = (sourcePageKey ?? "").Trim();
        string pageTitle = sourceTitle ?? "";
        if (key.Length == 0 && pageTitle.Length > 0)
        {
            error = "A source reference needs its notebook page identity.";
            return null;
        }
        if (key.Length > 0 && (!Guid.TryParseExact(key, "D", out _) || string.IsNullOrWhiteSpace(pageTitle)))
        {
            error = "A captured passage needs a valid page identity and page title.";
            return null;
        }
        if (blanks is null || blanks.Length == 0)
        {
            error = "Hide at least one selected passage span.";
            return null;
        }
        if (!StudyTools.ValidClozeBlanks(passage, blanks, out string blankError))
        {
            error = blankError;
            return null;
        }
        var exercise = new ClozeExercise(id, titleText, passage, key, pageTitle, blanks, notes ?? "");
        if (!exercise.IsValid)
        {
            error = "Check the passage, blanks and source reference.";
            return null;
        }
        return exercise;
    }

    /// <summary>Adds a non-overlapping blank from an exact passage selection, or removes an identical existing blank.</summary>
    /// <param name="exercise">Current draft exercise.</param>
    /// <param name="start">Selection start offset in the exact passage.</param>
    /// <param name="length">Selection length in characters.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated draft, or null when the selection is invalid or overlaps another blank.</returns>
    internal static ClozeExercise? ToggleSelection(ClozeExercise exercise, int start, int length, out string error)
    {
        error = "";
        if (start < 0 || length <= 0 || start + length > exercise.SourceText.Length)
        {
            error = "Select a nonblank span inside the exact passage.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(exercise.SourceText.Substring(start, length)))
        {
            error = "Select a nonblank span; whitespace cannot be hidden as a blank.";
            return null;
        }
        int existing = Array.FindIndex(exercise.Blanks ?? Array.Empty<ClozeBlank>(),
            blank => blank.Start == start && blank.Length == length);
        if (existing >= 0)
        {
            var removed = (exercise.Blanks ?? Array.Empty<ClozeBlank>()).Where((_, index) => index != existing).ToArray();
            return exercise with { Blanks = removed };
        }
        foreach (var blank in exercise.Blanks ?? Array.Empty<ClozeBlank>())
        {
            if (start < blank.End && start + length > blank.Start)
            {
                error = "This selection overlaps an existing blank. Remove that blank first.";
                return null;
            }
        }
        var updated = (exercise.Blanks ?? Array.Empty<ClozeBlank>())
            .Append(new ClozeBlank(start, length, Array.Empty<string>())).OrderBy(blank => blank.Start).ToArray();
        return exercise with { Blanks = updated };
    }

    /// <summary>Updates one blank's editable answer alternatives from one-per-line text.</summary>
    /// <param name="exercise">Current draft exercise.</param>
    /// <param name="blankIndex">Zero-based blank index.</param>
    /// <param name="alternativesText">User-entered alternatives, one per line.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated draft, or null when the blank index is invalid.</returns>
    internal static ClozeExercise? SetAlternatives(ClozeExercise exercise, int blankIndex, string? alternativesText, out string error)
    {
        error = "";
        var blanks = exercise.Blanks ?? Array.Empty<ClozeBlank>();
        if (blankIndex < 0 || blankIndex >= blanks.Length)
        {
            error = "Select an existing blank to edit alternatives.";
            return null;
        }
        var updated = blanks.ToArray();
        updated[blankIndex] = updated[blankIndex] with { Alternatives = ParseAlternatives(alternativesText) };
        return exercise with { Blanks = updated };
    }

    /// <summary>Removes one blank from an editable draft.</summary>
    /// <param name="exercise">Current draft exercise.</param>
    /// <param name="blankIndex">Zero-based blank index.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated draft, or null when the blank index is invalid.</returns>
    internal static ClozeExercise? RemoveBlank(ClozeExercise exercise, int blankIndex, out string error)
    {
        error = "";
        var blanks = exercise.Blanks ?? Array.Empty<ClozeBlank>();
        if (blankIndex < 0 || blankIndex >= blanks.Length)
        {
            error = "Select an existing blank to remove.";
            return null;
        }
        return exercise with { Blanks = blanks.Where((_, index) => index != blankIndex).ToArray() };
    }

    /// <summary>Renders the exact passage with unrevealed hidden spans replaced by numbered labels.</summary>
    /// <param name="exercise">Exercise to render.</param>
    /// <param name="revealAll">Whether every hidden span is shown as exact source text.</param>
    /// <param name="revealed">Optional zero-based blank indexes shown as exact source text.</param>
    /// <returns>Preview text preserving all punctuation outside the blank labels.</returns>
    internal static string Render(ClozeExercise exercise, bool revealAll = false, IReadOnlySet<int>? revealed = null)
    {
        var source = exercise.SourceText ?? "";
        var blanks = exercise.Blanks ?? Array.Empty<ClozeBlank>();
        var text = new StringBuilder();
        int cursor = 0;
        for (int index = 0; index < blanks.Length; index++)
        {
            var blank = blanks[index];
            if (blank.Start < cursor || blank.End > source.Length)
                break;
            text.Append(source, cursor, blank.Start - cursor);
            bool shown = revealAll || revealed?.Contains(index) == true;
            text.Append(shown ? source.Substring(blank.Start, blank.Length) : $"[Blank {index + 1}]");
            cursor = blank.End;
        }
        if (cursor <= source.Length)
            text.Append(source, cursor, source.Length - cursor);
        return text.ToString();
    }

    /// <summary>Builds a readable answer key with exact source answers and editable accepted alternatives.</summary>
    /// <param name="exercise">Exercise whose blanks are described.</param>
    /// <returns>One line per blank.</returns>
    internal static string AnswerKey(ClozeExercise exercise)
    {
        var blanks = exercise.Blanks ?? Array.Empty<ClozeBlank>();
        var lines = new List<string>();
        for (int index = 0; index < blanks.Length; index++)
        {
            var blank = blanks[index];
            string source = exercise.SourceText ?? "";
            string exact = blank.IsValid(source) ? blank.Answer(source) : "(invalid span)";
            string alternatives = blank.Alternatives is { Length: > 0 } ? " · also accepts: " + string.Join(", ", blank.Alternatives) : "";
            lines.Add($"Blank {index + 1}: {exact}{alternatives}");
        }
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Checks one typed answer, preserving punctuation and internal spacing while ignoring outer whitespace and letter case.</summary>
    /// <param name="exercise">Exercise whose blank is checked.</param>
    /// <param name="blankIndex">Zero-based blank index.</param>
    /// <param name="input">User-typed answer.</param>
    /// <returns>Unanswered, Correct or Incorrect.</returns>
    internal static StudyAnswerState Check(ClozeExercise exercise, int blankIndex, string? input)
    {
        var blanks = exercise.Blanks ?? Array.Empty<ClozeBlank>();
        if (blankIndex < 0 || blankIndex >= blanks.Length)
            throw new ArgumentOutOfRangeException(nameof(blankIndex));
        string answer = (input ?? "").Trim();
        if (answer.Length == 0)
            return StudyAnswerState.Unanswered;
        var blank = blanks[blankIndex];
        string source = exercise.SourceText ?? "";
        string exact = blank.Answer(source);
        if (string.Equals(answer, exact, StringComparison.OrdinalIgnoreCase))
            return StudyAnswerState.Correct;
        return (blank.Alternatives ?? Array.Empty<string>()).Any(value =>
            string.Equals(answer, value, StringComparison.OrdinalIgnoreCase))
            ? StudyAnswerState.Correct : StudyAnswerState.Incorrect;
    }

    /// <summary>Checks every blank input and returns states in blank order.</summary>
    /// <param name="exercise">Exercise to check.</param>
    /// <param name="inputs">Typed answers; missing or null inputs count as unanswered.</param>
    /// <returns>One state per blank.</returns>
    internal static StudyAnswerState[] CheckAll(ClozeExercise exercise, string?[]? inputs)
    {
        var blanks = exercise.Blanks ?? Array.Empty<ClozeBlank>();
        var states = new StudyAnswerState[blanks.Length];
        for (int index = 0; index < blanks.Length; index++)
            states[index] = Check(exercise, index, inputs is not null && index < inputs.Length ? inputs[index] : null);
        return states;
    }

    /// <summary>Describes a check state without shaming wording.</summary>
    /// <param name="state">Answer state.</param>
    /// <returns>Short status label.</returns>
    internal static string StateLabel(StudyAnswerState state) => state switch
    {
        StudyAnswerState.Correct => "Correct",
        StudyAnswerState.Incorrect => "Incorrect",
        _ => "Unanswered"
    };

    /// <summary>Compares all cloze exercise fields including text and blank order.</summary>
    /// <param name="left">One exercise.</param>
    /// <param name="right">Other exercise.</param>
    /// <returns>True when every saved field agrees.</returns>
    internal static bool SameExercise(ClozeExercise left, ClozeExercise right) =>
        left.Id == right.Id && left.Title == right.Title && left.SourceText == right.SourceText &&
        left.SourcePageKey == right.SourcePageKey && left.SourceTitle == right.SourceTitle && left.Notes == right.Notes &&
        (left.Blanks ?? Array.Empty<ClozeBlank>()).Length == (right.Blanks ?? Array.Empty<ClozeBlank>()).Length &&
        (left.Blanks ?? Array.Empty<ClozeBlank>()).Zip(right.Blanks ?? Array.Empty<ClozeBlank>()).All(pair =>
            pair.First.Start == pair.Second.Start && pair.First.Length == pair.Second.Length &&
            (pair.First.Alternatives ?? Array.Empty<string>()).SequenceEqual(pair.Second.Alternatives ?? Array.Empty<string>(), StringComparer.Ordinal));

    /// <summary>Compares complete cloze deck snapshots for stale-write checks.</summary>
    /// <param name="left">First snapshot.</param>
    /// <param name="right">Second snapshot.</param>
    /// <returns>True when both snapshots contain the same exercises in the same order.</returns>
    internal static bool SameDeck(ClozeExercise[]? left, ClozeExercise[]? right) =>
        left is not null && right is not null && left.Length == right.Length && left.Zip(right).All(pair => SameExercise(pair.First, pair.Second));
}

/// <summary>Exact allowed vocabulary review status names.</summary>
internal static class VocabularyStatuses
{
    /// <summary>Newly captured word not yet reviewed.</summary>
    internal const string New = "New";

    /// <summary>Word currently being learned.</summary>
    internal const string Learning = "Learning";

    /// <summary>Word selected for review.</summary>
    internal const string Reviewing = "Reviewing";

    /// <summary>Word marked known by the user.</summary>
    internal const string Known = "Known";

    /// <summary>All valid review status names in display order.</summary>
    internal static readonly string[] All = { New, Learning, Reviewing, Known };

    /// <summary>Checks an exact review status name.</summary>
    /// <param name="value">Candidate status.</param>
    /// <returns>True only for New, Learning, Reviewing or Known.</returns>
    internal static bool Valid(string? value) => value is New or Learning or Reviewing or Known;
}

/// <summary>One task-local vocabulary entry kept separate from the spelling dictionary.</summary>
/// <param name="Id">Stable entry identity within the task.</param>
/// <param name="Word">User-confirmed word or phrase.</param>
/// <param name="Meaning">User-entered meaning; never auto-filled or validated as fact.</param>
/// <param name="ContextExcerpt">Exact notebook/website context or user-entered manual context.</param>
/// <param name="SourceKind">Manual, Notebook or Website.</param>
/// <param name="SourcePageKey">Notebook page identity in D format for Notebook captures, otherwise empty.</param>
/// <param name="SourceTitle">Notebook page title or website title, or empty for manual entries.</param>
/// <param name="SourceLocator">Verified website address for Website captures, otherwise empty.</param>
/// <param name="ReviewStatus">User-controlled New, Learning, Reviewing or Known status.</param>
internal sealed record VocabularyEntry(
    Guid Id,
    string Word,
    string Meaning,
    string ContextExcerpt,
    string SourceKind,
    string SourcePageKey,
    string SourceTitle,
    string SourceLocator,
    string ReviewStatus)
{
    /// <summary>Whether source fields match the declared source kind.</summary>
    internal bool SourceValid => SourceKind switch
    {
        "Manual" => SourcePageKey == "" && SourceTitle == "" && SourceLocator == "",
        "Notebook" => SourcePageKey is not null && Guid.TryParseExact(SourcePageKey, "D", out _) &&
            !string.IsNullOrWhiteSpace(SourceTitle) && SourceLocator == "",
        "Website" => SourcePageKey == "" && !string.IsNullOrWhiteSpace(SourceTitle) && StudyTools.ValidWebsiteAddress(SourceLocator),
        _ => false
    };

    /// <summary>Whether all vocabulary fields and the separate source reference are valid.</summary>
    internal bool IsValid => Id != Guid.Empty && Word is not null && Word.Length > 0 && Word == Word.Trim() &&
        Meaning is not null && !string.IsNullOrWhiteSpace(Meaning) && Meaning == Meaning.Trim() &&
        ContextExcerpt is not null && !string.IsNullOrWhiteSpace(ContextExcerpt) &&
        SourceKind is not null && SourcePageKey is not null && SourceTitle is not null && SourceLocator is not null &&
        SourceValid && VocabularyStatuses.Valid(ReviewStatus);

    /// <summary>Single-line list label with word, status and source kind.</summary>
    internal string ListLabel => $"{Word} · {ReviewStatus} · {SourceKind}";
}

/// <summary>Pure vocabulary capture, context extraction, validation, filtering and status helpers.</summary>
internal static class VocabularyNotebook
{
    /// <summary>Formats a notebook page identity for source references.</summary>
    /// <param name="pageId">Notebook page identity, including Guid.Empty for the original page.</param>
    /// <returns>Page identity in D format.</returns>
    internal static string SourceKey(Guid pageId) => pageId.ToString("D");

    /// <summary>Suggests a word only when the explicit selection is a single token without whitespace.</summary>
    /// <param name="selectedText">Explicitly selected text.</param>
    /// <returns>Trimmed single word, or empty when the user must confirm the word.</returns>
    internal static string SuggestWord(string? selectedText)
    {
        string text = (selectedText ?? "").Trim();
        return text.Length > 0 && !text.Any(char.IsWhiteSpace) ? text : "";
    }

    /// <summary>Extracts the exact containing line, or the exact selection when it spans lines.</summary>
    /// <param name="sourceText">Exact current page or page text.</param>
    /// <param name="selectionStart">Selection start offset.</param>
    /// <param name="selectionLength">Selection length in characters.</param>
    /// <returns>Exact context excerpt, or empty when the selection is outside the text.</returns>
    internal static string ContextExcerpt(string? sourceText, int selectionStart, int selectionLength)
    {
        string source = sourceText ?? "";
        if (selectionStart < 0 || selectionLength <= 0 || selectionStart + selectionLength > source.Length)
            return "";
        string selected = source.Substring(selectionStart, selectionLength);
        if (selected.Contains('\n') || selected.Contains('\r'))
            return selected;
        int lineStart = selectionStart;
        while (lineStart > 0 && source[lineStart - 1] != '\n' && source[lineStart - 1] != '\r')
            lineStart--;
        int lineEnd = selectionStart + selectionLength;
        while (lineEnd < source.Length && source[lineEnd] != '\n' && source[lineEnd] != '\r')
            lineEnd++;
        return source.Substring(lineStart, lineEnd - lineStart);
    }

    /// <summary>Creates a manual vocabulary entry with user-entered definition and context.</summary>
    /// <param name="id">Fresh stable identity.</param>
    /// <param name="word">Word or phrase.</param>
    /// <param name="meaning">User-confirmed meaning.</param>
    /// <param name="excerpt">User-entered context excerpt.</param>
    /// <param name="status">Review status, defaulting to New when blank.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid entry, or null with an explanation.</returns>
    internal static VocabularyEntry? CreateManual(Guid id, string? word, string? meaning, string? excerpt,
        string? status, out string error) =>
        Create(id, word, meaning, excerpt, "Manual", "", "", "", status, out error);

    /// <summary>Creates a notebook capture using the exact page identity, title and context excerpt.</summary>
    /// <param name="id">Fresh stable identity.</param>
    /// <param name="word">User-confirmed word or phrase.</param>
    /// <param name="meaning">User-confirmed meaning.</param>
    /// <param name="pageId">Notebook page identity.</param>
    /// <param name="pageTitle">Notebook page title.</param>
    /// <param name="excerpt">Exact captured context excerpt.</param>
    /// <param name="status">Review status, defaulting to New when blank.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid entry, or null with an explanation.</returns>
    internal static VocabularyEntry? CaptureNotebook(Guid id, string? word, string? meaning, Guid pageId,
        string? pageTitle, string? excerpt, string? status, out string error) =>
        Create(id, word, meaning, excerpt, "Notebook", SourceKey(pageId), pageTitle ?? "", "", status, out error);

    /// <summary>Creates a website capture with the verified page address and exact selected excerpt.</summary>
    /// <param name="id">Fresh stable identity.</param>
    /// <param name="word">User-confirmed word or phrase.</param>
    /// <param name="meaning">User-confirmed meaning.</param>
    /// <param name="pageTitle">Website page title or page address label.</param>
    /// <param name="address">Verified absolute http(s) address.</param>
    /// <param name="excerpt">Exact selected website passage.</param>
    /// <param name="status">Review status, defaulting to New when blank.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid entry, or null with an explanation.</returns>
    internal static VocabularyEntry? CaptureWebsite(Guid id, string? word, string? meaning, string? pageTitle,
        string? address, string? excerpt, string? status, out string error) =>
        Create(id, word, meaning, excerpt, "Website", "", pageTitle ?? "", address ?? "", status, out error);

    private static VocabularyEntry? Create(Guid id, string? word, string? meaning, string? excerpt, string kind,
        string pageKey, string pageTitle, string locator, string? status, out string error)
    {
        error = "";
        if (id == Guid.Empty)
        {
            error = "A vocabulary entry needs a fresh identity.";
            return null;
        }
        string wordText = (word ?? "").Trim();
        string meaningText = (meaning ?? "").Trim();
        string excerptText = excerpt ?? "";
        string statusText = string.IsNullOrWhiteSpace(status) ? VocabularyStatuses.New : status.Trim();
        if (wordText.Length == 0)
        {
            error = "Enter the word or phrase.";
            return null;
        }
        if (meaningText.Length == 0)
        {
            error = "Enter and confirm a meaning; definitions are never generated automatically.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(excerptText))
        {
            error = "Provide or capture a contextual excerpt.";
            return null;
        }
        if (!VocabularyStatuses.Valid(statusText))
        {
            error = "Choose New, Learning, Reviewing or Known status.";
            return null;
        }
        var entry = new VocabularyEntry(id, wordText, meaningText, excerptText, kind, pageKey, pageTitle, locator, statusText);
        if (!entry.IsValid)
        {
            error = kind == "Website" && !StudyTools.ValidWebsiteAddress(locator)
                ? "A website capture needs a verified absolute http or https address."
                : kind == "Notebook" && (pageKey.Length == 0 || string.IsNullOrWhiteSpace(pageTitle))
                    ? "A notebook capture needs its page identity and title."
                    : "Check the word, meaning, excerpt, source reference and status.";
            return null;
        }
        return entry;
    }

    /// <summary>Edits word, meaning and status while preserving captured citations and excerpts.</summary>
    /// <param name="original">Existing valid entry.</param>
    /// <param name="word">Updated word or phrase.</param>
    /// <param name="meaning">Updated user-confirmed meaning.</param>
    /// <param name="manualExcerpt">Updated context for manual entries; captured excerpts remain unchanged.</param>
    /// <param name="status">Updated review status.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated entry, or null with an explanation.</returns>
    internal static VocabularyEntry? Edit(VocabularyEntry original, string? word, string? meaning,
        string? manualExcerpt, string? status, out string error)
    {
        error = "";
        if (!original.IsValid)
        {
            error = "The existing vocabulary entry is invalid.";
            return null;
        }
        string wordText = (word ?? "").Trim();
        string meaningText = (meaning ?? "").Trim();
        string excerptText = original.SourceKind == "Manual" ? manualExcerpt ?? "" : original.ContextExcerpt;
        string statusText = (status ?? "").Trim();
        if (wordText.Length == 0 || meaningText.Length == 0 || string.IsNullOrWhiteSpace(excerptText))
        {
            error = "Enter a word, confirmed meaning and contextual excerpt.";
            return null;
        }
        if (!VocabularyStatuses.Valid(statusText))
        {
            error = "Choose New, Learning, Reviewing or Known status.";
            return null;
        }
        var updated = original with { Word = wordText, Meaning = meaningText, ContextExcerpt = excerptText, ReviewStatus = statusText };
        if (!updated.IsValid)
        {
            error = "Check the vocabulary entry fields.";
            return null;
        }
        return updated;
    }

    /// <summary>Changes only the explicit user-controlled review status.</summary>
    /// <param name="entry">Existing valid entry.</param>
    /// <param name="status">New review status.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated entry, or null with an explanation.</returns>
    internal static VocabularyEntry? SetStatus(VocabularyEntry entry, string? status, out string error)
    {
        error = "";
        if (!entry.IsValid)
        {
            error = "The existing vocabulary entry is invalid.";
            return null;
        }
        string statusText = (status ?? "").Trim();
        if (!VocabularyStatuses.Valid(statusText))
        {
            error = "Choose New, Learning, Reviewing or Known status.";
            return null;
        }
        return entry with { ReviewStatus = statusText };
    }

    /// <summary>Filters entries by literal words across all fields and an optional exact status.</summary>
    /// <param name="entries">Entries to filter.</param>
    /// <param name="search">Whitespace-separated literal search words; every word must match.</param>
    /// <param name="status">Exact review status, All, or blank for every status.</param>
    /// <returns>Matching entries in original order.</returns>
    internal static VocabularyEntry[] Filter(VocabularyEntry[]? entries, string? search, string? status)
    {
        if (entries is null)
            return Array.Empty<VocabularyEntry>();
        string statusFilter = (status ?? "").Trim();
        string[] terms = (search ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return entries.Where(entry => entry is not null &&
            (statusFilter.Length == 0 || string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(entry.ReviewStatus, statusFilter, StringComparison.OrdinalIgnoreCase)) &&
            terms.All(word => Haystack(entry).Contains(word, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    private static string Haystack(VocabularyEntry entry) =>
        (entry.Word ?? "") + "\n" + (entry.Meaning ?? "") + "\n" + (entry.ContextExcerpt ?? "") + "\n" +
        (entry.SourceKind ?? "") + "\n" + (entry.SourceTitle ?? "") + "\n" + (entry.SourceLocator ?? "");

    /// <summary>Builds a short status summary with counts per user-controlled review status.</summary>
    /// <param name="entries">Entries to summarize.</param>
    /// <returns>Status text or an empty-notebook message.</returns>
    internal static string Summary(VocabularyEntry[]? entries)
    {
        if (entries is null || entries.Length == 0)
            return "No vocabulary words saved.";
        return $"{entries.Length} word(s) · " + string.Join(" · ", VocabularyStatuses.All.Select(status =>
            $"{entries.Count(entry => entry.ReviewStatus == status)} {status.ToLowerInvariant()}"));
    }

    /// <summary>Compares all vocabulary entry fields.</summary>
    /// <param name="left">One entry.</param>
    /// <param name="right">Other entry.</param>
    /// <returns>True when every saved field agrees.</returns>
    internal static bool SameEntry(VocabularyEntry left, VocabularyEntry right) =>
        left.Id == right.Id && left.Word == right.Word && left.Meaning == right.Meaning &&
        left.ContextExcerpt == right.ContextExcerpt && left.SourceKind == right.SourceKind &&
        left.SourcePageKey == right.SourcePageKey && left.SourceTitle == right.SourceTitle &&
        left.SourceLocator == right.SourceLocator && left.ReviewStatus == right.ReviewStatus;

    /// <summary>Compares complete vocabulary snapshots for stale-write checks.</summary>
    /// <param name="left">First snapshot.</param>
    /// <param name="right">Second snapshot.</param>
    /// <returns>True when both snapshots contain the same entries in the same order.</returns>
    internal static bool SameDeck(VocabularyEntry[]? left, VocabularyEntry[]? right) =>
        left is not null && right is not null && left.Length == right.Length && left.Zip(right).All(pair => SameEntry(pair.First, pair.Second));
}

/// <summary>One manually authored practice question with alternatives and an explanation.</summary>
/// <param name="Id">Stable question identity.</param>
/// <param name="Section">Section label used for grouped feedback.</param>
/// <param name="Prompt">Question prompt.</param>
/// <param name="Options">Two to six distinct answer alternatives in display order.</param>
/// <param name="Explanation">User-authored explanation shown during untimed review.</param>
internal sealed record PracticeQuestion(Guid Id, string Section, string Prompt, string[] Options, string Explanation)
{
    /// <summary>Whether question fields and alternatives are valid.</summary>
    internal bool IsValid => Id != Guid.Empty && Section is not null && Section.Length > 0 && Section == Section.Trim() &&
        Prompt is not null && Prompt.Length > 0 && Prompt == Prompt.Trim() &&
        Explanation is not null && !string.IsNullOrWhiteSpace(Explanation) && Explanation == Explanation.Trim() &&
        Options is { Length: >= 2 and <= 6 } && StudyTools.ValidTrimmedList(Options);

    /// <summary>Single-line list label with section and prompt.</summary>
    internal string ListLabel => Section + " · " + Prompt;
}

/// <summary>Editable answer key entry kept separate from question text and user responses.</summary>
/// <param name="QuestionId">Question identity this key answers.</param>
/// <param name="CorrectIndex">Zero-based correct option index.</param>
internal sealed record PracticeAnswerKey(Guid QuestionId, int CorrectIndex);

/// <summary>One manually authored task-local practice test.</summary>
/// <param name="Id">Stable test identity.</param>
/// <param name="Title">User-authored test title.</param>
/// <param name="Questions">Ordered questions grouped by section label.</param>
/// <param name="AnswerKeys">Editable answer key entries separate from the questions.</param>
internal sealed record PracticeTest(Guid Id, string Title, PracticeQuestion[] Questions, PracticeAnswerKey[] AnswerKeys)
{
    /// <summary>Whether questions, separate answer keys and test identity agree.</summary>
    internal bool IsValid => Id != Guid.Empty && Title is not null && Title.Length > 0 && Title == Title.Trim() &&
        Questions is { Length: > 0 } && Questions.All(question => question is { IsValid: true }) &&
        Questions.Select(question => question.Id).Distinct().Count() == Questions.Length &&
        AnswerKeys is not null && AnswerKeys.Length == Questions.Length &&
        AnswerKeys.All(key => key is not null) &&
        AnswerKeys.Select(key => key.QuestionId).Distinct().Count() == AnswerKeys.Length &&
        AnswerKeys.All(key => Questions.Any(question => question.Id == key.QuestionId &&
            key.CorrectIndex >= 0 && key.CorrectIndex < question.Options.Length));

    /// <summary>Single-line list label for the test manager.</summary>
    internal string ListLabel => $"{Title} · {Questions?.Length ?? 0} question(s)";
}

/// <summary>A user's selected option for one question; null means unanswered.</summary>
/// <param name="QuestionId">Question identity.</param>
/// <param name="SelectedIndex">Zero-based selected option, or null when unanswered.</param>
internal sealed record PracticeResponse(Guid QuestionId, int? SelectedIndex);

/// <summary>One question's feedback after untimed review.</summary>
/// <param name="QuestionId">Question identity.</param>
/// <param name="Section">Section label.</param>
/// <param name="Prompt">Question prompt.</param>
/// <param name="Options">Answer alternatives.</param>
/// <param name="SelectedIndex">User-selected option, or null when unanswered.</param>
/// <param name="CorrectIndex">Read-only answer key index.</param>
/// <param name="SelectedOption">Selected option text, or empty when unanswered.</param>
/// <param name="CorrectOption">Correct option text.</param>
/// <param name="State">Unanswered, Correct or Incorrect.</param>
/// <param name="Explanation">User-authored explanation.</param>
internal sealed record PracticeQuestionFeedback(
    Guid QuestionId,
    string Section,
    string Prompt,
    string[] Options,
    int? SelectedIndex,
    int CorrectIndex,
    string SelectedOption,
    string CorrectOption,
    StudyAnswerState State,
    string Explanation);

/// <summary>Aggregated feedback for one section of a practice test.</summary>
/// <param name="Section">Section label.</param>
/// <param name="Total">Total questions in this section.</param>
/// <param name="Correct">Explicitly answered correctly.</param>
/// <param name="Incorrect">Explicitly answered incorrectly.</param>
/// <param name="Unanswered">Questions with no selected answer.</param>
/// <param name="Questions">Per-question feedback in question order.</param>
internal sealed record PracticeSectionFeedback(
    string Section,
    int Total,
    int Correct,
    int Incorrect,
    int Unanswered,
    PracticeQuestionFeedback[] Questions);

/// <summary>Complete untimed review feedback grouped by question and section.</summary>
/// <param name="Questions">Per-question feedback in test order.</param>
/// <param name="Sections">Section summaries in first-seen section order.</param>
internal sealed record PracticeReview(PracticeQuestionFeedback[] Questions, PracticeSectionFeedback[] Sections);

/// <summary>Pure manually authored practice test creation, answer-key editing and untimed review helpers.</summary>
internal static class PracticeTests
{
    /// <summary>Parses one-alternative-per-line text into trimmed options without dropping nonblank content.</summary>
    /// <param name="text">Options, one per line.</param>
    /// <returns>Trimmed options in order; duplicate validation happens on creation.</returns>
    internal static string[] ParseOptions(string? text) => StudyTools.NormalizeTextLines(text);

    /// <summary>Formats options for editing, one per line.</summary>
    /// <param name="options">Options to format.</param>
    /// <returns>Newline-separated options.</returns>
    internal static string FormatOptions(IEnumerable<string>? options) =>
        string.Join("\n", options ?? Array.Empty<string>());

    /// <summary>Creates and validates one manually authored question.</summary>
    /// <param name="id">Fresh stable question identity.</param>
    /// <param name="section">Section label; blank becomes General.</param>
    /// <param name="prompt">Question prompt.</param>
    /// <param name="optionsText">Answer alternatives, one per line.</param>
    /// <param name="explanation">User-authored explanation.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid question, or null with an explanation.</returns>
    internal static PracticeQuestion? CreateQuestion(Guid id, string? section, string? prompt, string? optionsText,
        string? explanation, out string error)
    {
        error = "";
        if (id == Guid.Empty)
        {
            error = "A question needs a fresh identity.";
            return null;
        }
        string sectionText = string.IsNullOrWhiteSpace(section) ? "General" : section.Trim();
        string promptText = (prompt ?? "").Trim();
        string explanationText = (explanation ?? "").Trim();
        string[] options = ParseOptions(optionsText);
        if (promptText.Length == 0)
        {
            error = "Enter a question prompt.";
            return null;
        }
        if (options.Length < 2 || options.Length > 6)
        {
            error = "Enter between 2 and 6 nonblank answer alternatives, one per line.";
            return null;
        }
        if (options.Select(option => option.ToUpperInvariant()).Distinct().Count() != options.Length)
        {
            error = "Answer alternatives must be distinct.";
            return null;
        }
        if (explanationText.Length == 0)
        {
            error = "Enter an explanation for review feedback.";
            return null;
        }
        var question = new PracticeQuestion(id, sectionText, promptText, options, explanationText);
        if (!question.IsValid)
        {
            error = "Check the question, alternatives and explanation.";
            return null;
        }
        return question;
    }

    /// <summary>Creates and validates a practice test with separate answer keys.</summary>
    /// <param name="id">Fresh stable test identity.</param>
    /// <param name="title">Test title.</param>
    /// <param name="questions">Ordered questions.</param>
    /// <param name="answerKeys">Separate answer keys matching every question.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid test, or null with an explanation.</returns>
    internal static PracticeTest? CreateTest(Guid id, string? title, PracticeQuestion[]? questions,
        PracticeAnswerKey[]? answerKeys, out string error)
    {
        error = "";
        if (id == Guid.Empty)
        {
            error = "A practice test needs a fresh identity.";
            return null;
        }
        string titleText = (title ?? "").Trim();
        if (titleText.Length == 0)
        {
            error = "Enter a title for the practice test.";
            return null;
        }
        if (questions is null || questions.Length == 0)
        {
            error = "Add at least one manually authored question.";
            return null;
        }
        if (questions.Any(question => question is not { IsValid: true }))
        {
            error = "Every question needs a prompt, two to six distinct alternatives and an explanation.";
            return null;
        }
        if (questions.Select(question => question.Id).Distinct().Count() != questions.Length)
        {
            error = "Questions need unique identities.";
            return null;
        }
        if (answerKeys is null || answerKeys.Length != questions.Length)
        {
            error = "Every question needs exactly one separate answer key entry.";
            return null;
        }
        if (answerKeys.Any(key => key is null))
        {
            error = "Answer key entries cannot be empty.";
            return null;
        }
        if (answerKeys.Select(key => key.QuestionId).Distinct().Count() != answerKeys.Length)
        {
            error = "Each question can have only one answer key entry.";
            return null;
        }
        foreach (var question in questions)
        {
            var key = answerKeys.FirstOrDefault(item => item.QuestionId == question.Id);
            if (key is null || key.CorrectIndex < 0 || key.CorrectIndex >= question.Options.Length)
            {
                error = "Choose a valid correct alternative for every question in the separate answer key.";
                return null;
            }
        }
        var test = new PracticeTest(id, titleText, questions, answerKeys);
        if (!test.IsValid)
        {
            error = "Check the practice test, questions and separate answer keys.";
            return null;
        }
        return test;
    }

    /// <summary>Edits one answer key while leaving questions, explanations and attempts untouched.</summary>
    /// <param name="test">Existing valid test.</param>
    /// <param name="questionId">Question whose correct alternative changes.</param>
    /// <param name="correctIndex">New zero-based correct alternative index.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated test, or null with an explanation.</returns>
    internal static PracticeTest? SetAnswerKey(PracticeTest test, Guid questionId, int correctIndex, out string error)
    {
        error = "";
        if (!test.IsValid)
        {
            error = "The existing practice test is invalid.";
            return null;
        }
        var question = test.Questions.FirstOrDefault(item => item.Id == questionId);
        if (question is null)
        {
            error = "Select an existing question to edit its answer key.";
            return null;
        }
        if (correctIndex < 0 || correctIndex >= question.Options.Length)
        {
            error = "Choose a valid correct alternative.";
            return null;
        }
        var keys = test.AnswerKeys.Select(key => key.QuestionId == questionId
            ? new PracticeAnswerKey(questionId, correctIndex) : key).ToArray();
        var updated = test with { AnswerKeys = keys };
        if (!updated.IsValid)
        {
            error = "Check the separate answer key.";
            return null;
        }
        return updated;
    }

    /// <summary>Returns the editable correct alternative index for one question.</summary>
    /// <param name="test">Valid test.</param>
    /// <param name="questionId">Question identity.</param>
    /// <returns>Correct option index, or -1 when absent.</returns>
    internal static int CorrectIndex(PracticeTest test, Guid questionId) =>
        test.AnswerKeys.FirstOrDefault(key => key.QuestionId == questionId)?.CorrectIndex ?? -1;

    /// <summary>Evaluates selected responses without timers, distinguishing unanswered from incorrect.</summary>
    /// <param name="test">Valid test.</param>
    /// <param name="responses">User responses; null or absent means unanswered.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Question and section feedback, or null with an explanation.</returns>
    internal static PracticeReview? Evaluate(PracticeTest test, IEnumerable<PracticeResponse>? responses, out string error)
    {
        error = "";
        if (test is null || !test.IsValid)
        {
            error = "The practice test or its separate answer key is invalid.";
            return null;
        }
        var selected = new Dictionary<Guid, int?>();
        foreach (var response in responses ?? Array.Empty<PracticeResponse>())
        {
            if (response is null)
            {
                error = "Response entries cannot be empty.";
                return null;
            }
            var question = test.Questions.FirstOrDefault(item => item.Id == response.QuestionId);
            if (question is null)
            {
                error = "A response refers to a question outside this test.";
                return null;
            }
            if (selected.ContainsKey(response.QuestionId))
            {
                error = "Each question can have only one response.";
                return null;
            }
            if (response.SelectedIndex is int index && (index < 0 || index >= question.Options.Length))
            {
                error = "A response selected an alternative outside the question options.";
                return null;
            }
            selected[response.QuestionId] = response.SelectedIndex;
        }
        var feedback = new List<PracticeQuestionFeedback>();
        var sectionOrder = new List<string>();
        var sectionItems = new Dictionary<string, List<PracticeQuestionFeedback>>(StringComparer.Ordinal);
        foreach (var question in test.Questions)
        {
            int correctIndex = CorrectIndex(test, question.Id);
            int? selectedIndex = selected.TryGetValue(question.Id, out int? value) ? value : null;
            var state = selectedIndex is null ? StudyAnswerState.Unanswered
                : selectedIndex.Value == correctIndex ? StudyAnswerState.Correct : StudyAnswerState.Incorrect;
            string selectedOption = selectedIndex is int chosen && chosen >= 0 && chosen < question.Options.Length
                ? question.Options[chosen] : "";
            var item = new PracticeQuestionFeedback(question.Id, question.Section, question.Prompt, question.Options,
                selectedIndex, correctIndex, selectedOption, question.Options[correctIndex], state, question.Explanation);
            feedback.Add(item);
            if (!sectionItems.TryGetValue(question.Section, out var sectionList))
            {
                sectionList = new List<PracticeQuestionFeedback>();
                sectionItems[question.Section] = sectionList;
                sectionOrder.Add(question.Section);
            }
            sectionList.Add(item);
        }
        var sections = sectionOrder.Select(section =>
        {
            var items = sectionItems[section].ToArray();
            return new PracticeSectionFeedback(section, items.Length,
                items.Count(item => item.State == StudyAnswerState.Correct),
                items.Count(item => item.State == StudyAnswerState.Incorrect),
                items.Count(item => item.State == StudyAnswerState.Unanswered), items);
        }).ToArray();
        return new PracticeReview(feedback.ToArray(), sections);
    }

    /// <summary>Formats one section count summary with explicit unanswered count.</summary>
    /// <param name="section">Section feedback.</param>
    /// <returns>Readable summary text.</returns>
    internal static string SectionSummary(PracticeSectionFeedback section) =>
        $"{section.Section}: {section.Correct} correct · {section.Incorrect} incorrect · {section.Unanswered} unanswered · {section.Total} total";

    /// <summary>Compares all question fields including option order.</summary>
    /// <param name="left">One question.</param>
    /// <param name="right">Other question.</param>
    /// <returns>True when every question field agrees.</returns>
    internal static bool SameQuestion(PracticeQuestion left, PracticeQuestion right) =>
        left.Id == right.Id && left.Section == right.Section && left.Prompt == right.Prompt &&
        left.Explanation == right.Explanation &&
        (left.Options ?? Array.Empty<string>()).SequenceEqual(right.Options ?? Array.Empty<string>(), StringComparer.Ordinal);

    /// <summary>Compares all test fields including question order and separate answer keys.</summary>
    /// <param name="left">One test.</param>
    /// <param name="right">Other test.</param>
    /// <returns>True when every saved test field agrees.</returns>
    internal static bool SameTest(PracticeTest left, PracticeTest right) =>
        left.Id == right.Id && left.Title == right.Title &&
        (left.Questions ?? Array.Empty<PracticeQuestion>()).Length == (right.Questions ?? Array.Empty<PracticeQuestion>()).Length &&
        (left.Questions ?? Array.Empty<PracticeQuestion>()).Zip(right.Questions ?? Array.Empty<PracticeQuestion>()).All(pair => SameQuestion(pair.First, pair.Second)) &&
        (left.AnswerKeys ?? Array.Empty<PracticeAnswerKey>()).Length == (right.AnswerKeys ?? Array.Empty<PracticeAnswerKey>()).Length &&
        (left.AnswerKeys ?? Array.Empty<PracticeAnswerKey>()).Zip(right.AnswerKeys ?? Array.Empty<PracticeAnswerKey>()).All(pair =>
            pair.First.QuestionId == pair.Second.QuestionId && pair.First.CorrectIndex == pair.Second.CorrectIndex);

    /// <summary>Compares complete practice test snapshots for stale-write checks.</summary>
    /// <param name="left">First snapshot.</param>
    /// <param name="right">Second snapshot.</param>
    /// <returns>True when both snapshots contain the same tests in the same order.</returns>
    internal static bool SameDeck(PracticeTest[]? left, PracticeTest[]? right) =>
        left is not null && right is not null && left.Length == right.Length && left.Zip(right).All(pair => SameTest(pair.First, pair.Second));
}

/// <summary>Shared source validation and comparison helpers for the study tools.</summary>
internal static class StudyTools
{
    /// <summary>Whether a list has nonnull trimmed entries and no case-insensitive duplicates.</summary>
    /// <param name="values">Candidate entries; null is invalid.</param>
    /// <returns>True when every entry is clean and distinct.</returns>
    internal static bool ValidTrimmedList(string[]? values) => values is not null &&
        values.All(value => value is not null && value.Length > 0 && value == value.Trim()) &&
        values.Distinct(StringComparer.OrdinalIgnoreCase).Count() == values.Length;

    /// <summary>Splits line-separated text, trims entries and removes blanks while preserving first spelling and order.</summary>
    /// <param name="text">Line-separated user input.</param>
    /// <returns>Trimmed nonblank entries.</returns>
    internal static string[] NormalizeTextLines(string? text) =>
        (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
            .Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();

    /// <summary>Whether a string is an absolute http or https address without outer whitespace.</summary>
    /// <param name="address">Candidate website address.</param>
    /// <returns>True for a clean http(s) absolute URI.</returns>
    internal static bool ValidWebsiteAddress(string? address) =>
        !string.IsNullOrWhiteSpace(address) && address == address.Trim() &&
        Uri.TryCreate(address, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>Validates ordered non-overlapping cloze blanks and their alternatives.</summary>
    /// <param name="source">Exact passage text.</param>
    /// <param name="blanks">Blank list.</param>
    /// <param name="error">Specific validation reason on failure.</param>
    /// <returns>True when every blank is valid, ordered and non-overlapping.</returns>
    internal static bool ValidClozeBlanks(string? source, ClozeBlank[]? blanks, out string error)
    {
        error = "";
        if (source is null)
        {
            error = "The passage is missing.";
            return false;
        }
        int previousEnd = 0;
        for (int index = 0; index < (blanks?.Length ?? 0); index++)
        {
            var blank = blanks![index];
            if (blank is null)
            {
                error = "Blank entries cannot be empty.";
                return false;
            }
            if (!blank.IsValid(source))
            {
                error = "Each blank needs an in-range span and trimmed, distinct alternatives.";
                return false;
            }
            if (index > 0 && blank.Start < previousEnd)
            {
                error = "Blanks must stay in order and must not overlap.";
                return false;
            }
            previousEnd = blank.End;
        }
        return true;
    }

    /// <summary>Validates cloze blanks without an error message.</summary>
    /// <param name="source">Exact passage text.</param>
    /// <param name="blanks">Blank list.</param>
    /// <returns>True when all blanks are valid and non-overlapping.</returns>
    internal static bool ValidClozeBlanks(string source, ClozeBlank[] blanks) => ValidClozeBlanks(source, blanks, out _);

    /// <summary>Whether a cloze deck is nonnull, all valid and has unique identities.</summary>
    /// <param name="exercises">Candidate exercises.</param>
    /// <returns>True for a valid deck snapshot.</returns>
    internal static bool ValidClozeDeck(ClozeExercise[]? exercises) => exercises is not null &&
        exercises.All(exercise => exercise is { IsValid: true }) &&
        exercises.Select(exercise => exercise.Id).Distinct().Count() == exercises.Length;

    /// <summary>Whether a vocabulary snapshot is nonnull, all valid and has unique identities.</summary>
    /// <param name="entries">Candidate entries.</param>
    /// <returns>True for a valid vocabulary snapshot.</returns>
    internal static bool ValidVocabularyDeck(VocabularyEntry[]? entries) => entries is not null &&
        entries.All(entry => entry is { IsValid: true }) &&
        entries.Select(entry => entry.Id).Distinct().Count() == entries.Length;

    /// <summary>Whether a practice test snapshot is nonnull, all valid and has unique identities.</summary>
    /// <param name="tests">Candidate tests.</param>
    /// <returns>True for a valid practice test snapshot.</returns>
    internal static bool ValidPracticeTests(PracticeTest[]? tests) => tests is not null &&
        tests.All(test => test is { IsValid: true }) &&
        tests.Select(test => test.Id).Distinct().Count() == tests.Length;

    /// <summary>Formats a local calendar date for display.</summary>
    /// <param name="date">Date to format.</param>
    /// <returns>ISO-style date text.</returns>
    internal static string DateLabel(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
