using Lockdown_and_Focus.Notebook;
using System.Globalization;
using System.Text.Json;

namespace Lockdown_and_Focus.Research;

/// <summary>User-reported recall difficulty for one optional flashcard review.</summary>
internal enum RecallDifficulty
{
    Again,
    Hard,
    Good,
    Easy
}

/// <summary>One task-local flashcard with optional notebook source identity and spaced review state.</summary>
/// <param name="Id">Stable card identity within the task deck.</param>
/// <param name="Deck">User-authored deck label.</param>
/// <param name="Front">Question, term or prompt text.</param>
/// <param name="Back">Answer or explanation text.</param>
/// <param name="Tags">Optional normalized tags without duplicates.</param>
/// <param name="SourcePageKey">Empty for manual cards; otherwise a notebook page identifier in D format.</param>
/// <param name="SourceTitle">Title of the captured notebook page, or empty for manual cards.</param>
/// <param name="SourceExcerpt">Exact explicitly captured notebook selection, or empty for manual cards.</param>
/// <param name="Stage">Review interval stage from 0 through 5.</param>
/// <param name="NextReview">Local calendar date when the card next appears in the due queue.</param>
/// <param name="LastReviewedOn">Date of the last explicit recall rating, or null before review or after reset.</param>
/// <param name="LastDifficulty">Last explicit difficulty name, or empty before review or after reset.</param>
internal sealed record Flashcard(
    Guid Id,
    string Deck,
    string Front,
    string Back,
    string[] Tags,
    string SourcePageKey,
    string SourceTitle,
    string SourceExcerpt,
    int Stage,
    DateOnly NextReview,
    DateOnly? LastReviewedOn,
    string LastDifficulty)
{
    /// <summary>Whether this card keeps an explicit captured notebook reference.</summary>
    internal bool HasSource => SourcePageKey is { Length: > 0 };

    /// <summary>Whether source identity fields agree with the manual or captured card state.</summary>
    internal bool SourceValid => SourcePageKey is not null && SourceTitle is not null && SourceExcerpt is not null &&
        (SourcePageKey.Length == 0
            ? SourceTitle.Length == 0 && SourceExcerpt.Length == 0
            : Guid.TryParseExact(SourcePageKey, "D", out _) && !string.IsNullOrWhiteSpace(SourceTitle) && !string.IsNullOrWhiteSpace(SourceExcerpt));

    /// <summary>Whether schedule history is empty or names a defined recall difficulty with a review date.</summary>
    internal bool HistoryValid => LastDifficulty is not null &&
        (LastDifficulty.Length == 0 ? LastReviewedOn is null
            : LastReviewedOn is not null && StudyCards.ValidDifficultyName(LastDifficulty));

    /// <summary>Validates content, tags, source identity and review state before storage, import or review.</summary>
    internal bool IsValid => Id != Guid.Empty && !string.IsNullOrWhiteSpace(Deck) && Front is not null && Back is not null &&
        !string.IsNullOrWhiteSpace(Front) && !string.IsNullOrWhiteSpace(Back) && Tags is not null &&
        Tags.All(tag => tag is not null && tag.Length > 0 && tag == tag.Trim()) &&
        Tags.Distinct(StringComparer.OrdinalIgnoreCase).Count() == Tags.Length &&
        Stage >= 0 && Stage <= StudyCards.MaximumStage && SourceValid && HistoryValid;

    /// <summary>Normalized tags for accessible summaries.</summary>
    internal string TagsLabel => Tags is { Length: > 0 } ? string.Join(", ", Tags) : "";

    /// <summary>Stable local date text for next review.</summary>
    internal string NextReviewLabel => NextReview.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Short schedule readout that never implies measured activity.</summary>
    internal string ScheduleLabel => string.IsNullOrEmpty(LastDifficulty)
        ? "Not reviewed yet · next review " + NextReviewLabel
        : $"Last rating {LastDifficulty} on {LastReviewedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} · next review {NextReviewLabel}";

    /// <summary>Single-line deck list label with deck, next review, tags and source marker.</summary>
    internal string ListLabel => $"{Front} · {Deck} · next {NextReviewLabel}" +
        (Tags is { Length: > 0 } ? " · " + TagsLabel : "") + (HasSource ? " · source" : "");
}

/// <summary>Pure flashcard validation, tagging, scheduling, filtering and explicit import/export helpers.</summary>
internal static class StudyCards
{
    /// <summary>Highest review stage; later reviews remain at this interval.</summary>
    internal const int MaximumStage = 5;

    /// <summary>Fixed local-day intervals for stages 0 through 5.</summary>
    internal static readonly int[] ReviewIntervals = { 1, 3, 7, 14, 30, 60 };

    /// <summary>Explicit postpone choices in local calendar days.</summary>
    internal static readonly int[] PostponeChoices = { 1, 3, 7 };

    /// <summary>Checks an exact serialized difficulty name without accepting numeric enum text.</summary>
    /// <param name="value">Difficulty name to check.</param>
    /// <returns>True only for Again, Hard, Good or Easy.</returns>
    internal static bool ValidDifficultyName(string? value) =>
        value is nameof(RecallDifficulty.Again) or nameof(RecallDifficulty.Hard) or
            nameof(RecallDifficulty.Good) or nameof(RecallDifficulty.Easy);

    /// <summary>Parses an exact named recall difficulty.</summary>
    /// <param name="value">Difficulty name.</param>
    /// <param name="difficulty">Parsed difficulty when valid.</param>
    /// <returns>True only for a defined name.</returns>
    internal static bool TryParseDifficulty(string? value, out RecallDifficulty difficulty)
    {
        difficulty = RecallDifficulty.Again;
        if (!ValidDifficultyName(value))
            return false;
        return Enum.TryParse(value, false, out difficulty) && Enum.IsDefined(difficulty);
    }

    /// <summary>Normalizes comma- or semicolon-separated tags while preserving first spelling and order.</summary>
    /// <param name="input">User-entered tag text.</param>
    /// <returns>Trimmed, nonblank, case-insensitively distinct tags.</returns>
    internal static string[] NormalizeTags(string? input) =>
        (input ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(tag => tag.Trim()).Where(tag => tag.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Formats tags for editing and summaries.</summary>
    /// <param name="tags">Tag list.</param>
    /// <returns>Comma-separated tag text.</returns>
    internal static string FormatTags(IEnumerable<string>? tags) =>
        string.Join(", ", (tags ?? Array.Empty<string>()).Where(tag => !string.IsNullOrWhiteSpace(tag)));

    /// <summary>Stable notebook page key used in source references.</summary>
    /// <param name="pageId">Notebook page identity, including Guid.Empty for the original Notes page.</param>
    /// <returns>Page identity in D format.</returns>
    internal static string SourceKey(Guid pageId) => pageId.ToString("D");

    /// <summary>Validates an ordinary deck before writing or exporting it.</summary>
    /// <param name="cards">Candidate cards.</param>
    /// <returns>True for valid cards with unique identities.</returns>
    internal static bool ValidDeck(Flashcard[]? cards) => cards is not null && cards.All(card => card is { IsValid: true }) &&
        cards.Select(card => card.Id).Distinct().Count() == cards.Length;

    /// <summary>Compares every persisted card field, including tag order.</summary>
    /// <param name="left">One card.</param>
    /// <param name="right">Other card.</param>
    /// <returns>True when all card fields agree.</returns>
    internal static bool SameCard(Flashcard left, Flashcard right) =>
        left.Id == right.Id && left.Deck == right.Deck && left.Front == right.Front && left.Back == right.Back &&
        left.Tags.SequenceEqual(right.Tags, StringComparer.Ordinal) && left.SourcePageKey == right.SourcePageKey &&
        left.SourceTitle == right.SourceTitle && left.SourceExcerpt == right.SourceExcerpt && left.Stage == right.Stage &&
        left.NextReview == right.NextReview && left.LastReviewedOn == right.LastReviewedOn && left.LastDifficulty == right.LastDifficulty;

    /// <summary>Compares two complete deck snapshots for stale-write and draft checks.</summary>
    /// <param name="left">First snapshot.</param>
    /// <param name="right">Second snapshot.</param>
    /// <returns>True when both arrays contain the same cards in the same order.</returns>
    internal static bool SameDeck(Flashcard[]? left, Flashcard[]? right) =>
        left is not null && right is not null && left.Length == right.Length &&
        left.Zip(right).All(pair => SameCard(pair.First, pair.Second));

    /// <summary>Creates a manual or captured card after explicit validation.</summary>
    /// <param name="id">Fresh stable identity.</param>
    /// <param name="deck">Deck label.</param>
    /// <param name="front">Question text.</param>
    /// <param name="back">Answer text.</param>
    /// <param name="tags">Optional comma- or semicolon-separated tags.</param>
    /// <param name="sourcePageKey">Page key for captured cards, or empty for manual cards.</param>
    /// <param name="sourceTitle">Captured page title.</param>
    /// <param name="sourceExcerpt">Exact selected notebook text.</param>
    /// <param name="today">Local date used for the initial review date.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>The valid card, or null with an explanation.</returns>
    internal static Flashcard? Create(Guid id, string? deck, string? front, string? back, string? tags,
        string? sourcePageKey, string? sourceTitle, string? sourceExcerpt, DateOnly today, out string error)
    {
        error = "";
        if (id == Guid.Empty)
        {
            error = "A card needs a fresh identity.";
            return null;
        }
        string deckText = (deck ?? "").Trim();
        string frontText = (front ?? "").Trim();
        string backText = (back ?? "").Trim();
        if (deckText.Length == 0)
        {
            error = "Enter a deck name.";
            return null;
        }
        if (frontText.Length == 0)
        {
            error = "Enter the question or front text.";
            return null;
        }
        if (backText.Length == 0)
        {
            error = "Enter the answer or back text.";
            return null;
        }
        string key = (sourcePageKey ?? "").Trim();
        string title = sourceTitle ?? "";
        string excerpt = sourceExcerpt ?? "";
        if (key.Length == 0 && (title.Length > 0 || excerpt.Length > 0))
        {
            error = "A source reference needs its notebook page identity.";
            return null;
        }
        if (key.Length > 0 && (!Guid.TryParseExact(key, "D", out _) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(excerpt)))
        {
            error = "A captured card needs a valid page identity, page title and selected text.";
            return null;
        }
        var card = new Flashcard(id, deckText, frontText, backText, NormalizeTags(tags), key, key.Length == 0 ? "" : title,
            key.Length == 0 ? "" : excerpt, 0, today, null, "");
        if (!card.IsValid)
        {
            error = "Check the card text, tags and source fields.";
            return null;
        }
        return card;
    }

    /// <summary>Creates an explicit selection-to-card capture while preserving the exact source excerpt.</summary>
    /// <param name="id">Fresh stable identity.</param>
    /// <param name="deck">Deck label.</param>
    /// <param name="front">Question text, usually prefilled from the selection but explicitly editable.</param>
    /// <param name="back">Answer text.</param>
    /// <param name="tags">Optional tags.</param>
    /// <param name="pageId">Active notebook page identity.</param>
    /// <param name="pageTitle">Active notebook page title.</param>
    /// <param name="selectedText">Exact user-selected source text.</param>
    /// <param name="today">Local date used for the initial review date.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>The valid captured card, or null with an explanation.</returns>
    internal static Flashcard? Capture(Guid id, string? deck, string? front, string? back, string? tags,
        Guid pageId, string? pageTitle, string? selectedText, DateOnly today, out string error)
    {
        if (string.IsNullOrWhiteSpace(selectedText))
        {
            error = "Select text in the active notebook editor first.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(pageTitle))
        {
            error = "The selected notebook page has no title.";
            return null;
        }
        return Create(id, deck, front, back, tags, SourceKey(pageId), pageTitle, selectedText, today, out error);
    }

    /// <summary>Edits content and tags while preserving source identity and review scheduling.</summary>
    /// <param name="original">Existing valid card.</param>
    /// <param name="deck">Updated deck label.</param>
    /// <param name="front">Updated question text.</param>
    /// <param name="back">Updated answer text.</param>
    /// <param name="tags">Updated tags.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated card, or null with an explanation.</returns>
    internal static Flashcard? Edit(Flashcard original, string? deck, string? front, string? back, string? tags, out string error)
    {
        error = "";
        if (!original.IsValid)
        {
            error = "The existing card data is invalid.";
            return null;
        }
        string deckText = (deck ?? "").Trim();
        string frontText = (front ?? "").Trim();
        string backText = (back ?? "").Trim();
        if (deckText.Length == 0 || frontText.Length == 0 || backText.Length == 0)
        {
            error = "Enter a deck, front text and back text.";
            return null;
        }
        var updated = original with { Deck = deckText, Front = frontText, Back = backText, Tags = NormalizeTags(tags) };
        if (!updated.IsValid)
        {
            error = "Check the card text and tags.";
            return null;
        }
        return updated;
    }

    /// <summary>Returns distinct deck labels in stable case-insensitive order.</summary>
    /// <param name="cards">Cards to inspect.</param>
    /// <returns>Deck names.</returns>
    internal static string[] Decks(Flashcard[]? cards) =>
        (cards ?? Array.Empty<Flashcard>()).Select(card => card.Deck)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(deck => deck, StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Returns distinct tag labels in stable case-insensitive order.</summary>
    /// <param name="cards">Cards to inspect.</param>
    /// <returns>Tag names.</returns>
    internal static string[] Tags(Flashcard[]? cards) =>
        (cards ?? Array.Empty<Flashcard>()).SelectMany(card => card.Tags ?? Array.Empty<string>())
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Filters cards by exact deck, exact tag and literal words across text, tags and source.</summary>
    /// <param name="cards">Cards to filter.</param>
    /// <param name="deck">Deck label, or blank for every deck.</param>
    /// <param name="tag">Tag label, or blank for every tag.</param>
    /// <param name="search">Whitespace-separated literal search words; every word must match.</param>
    /// <returns>Matching cards in their original order.</returns>
    internal static Flashcard[] Filter(Flashcard[]? cards, string? deck, string? tag, string? search)
    {
        if (cards is null)
            return Array.Empty<Flashcard>();
        string deckFilter = (deck ?? "").Trim();
        string tagFilter = (tag ?? "").Trim();
        string[] terms = (search ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return cards.Where(card => card is not null &&
            (deckFilter.Length == 0 || string.Equals(card.Deck?.Trim(), deckFilter, StringComparison.OrdinalIgnoreCase)) &&
            (tagFilter.Length == 0 || (card.Tags ?? Array.Empty<string>()).Any(value => string.Equals(value, tagFilter, StringComparison.OrdinalIgnoreCase))) &&
            terms.All(word => Haystack(card).Contains(word, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    /// <summary>Builds a searchable, case-insensitive view of card content without changing stored fields.</summary>
    /// <param name="card">Card to read.</param>
    /// <returns>Combined searchable text.</returns>
    private static string Haystack(Flashcard card) =>
        (card.Deck ?? "") + "\n" + (card.Front ?? "") + "\n" + (card.Back ?? "") + "\n" +
        string.Join("\n", card.Tags ?? Array.Empty<string>()) + "\n" + (card.SourceTitle ?? "") + "\n" + (card.SourceExcerpt ?? "");

    /// <summary>Whether a card belongs in the optional due queue on the supplied local date.</summary>
    /// <param name="card">Card to check.</param>
    /// <param name="today">Local review date.</param>
    /// <returns>True when the next review date is on or before today.</returns>
    internal static bool IsDue(Flashcard card, DateOnly today) => card.NextReview <= today;

    /// <summary>Builds the optional due queue ordered by review date, deck, front and identity.</summary>
    /// <param name="cards">Cards to inspect.</param>
    /// <param name="today">Local review date.</param>
    /// <returns>Due cards in deterministic order.</returns>
    internal static Flashcard[] DueQueue(Flashcard[]? cards, DateOnly today) =>
        (cards ?? Array.Empty<Flashcard>()).Where(card => IsDue(card, today))
            .OrderBy(card => card.NextReview).ThenBy(card => card.Deck, StringComparer.OrdinalIgnoreCase)
            .ThenBy(card => card.Front, StringComparer.OrdinalIgnoreCase).ThenBy(card => card.Id).ToArray();

    /// <summary>Summarizes the deck with due count and earliest/next review date.</summary>
    /// <param name="cards">Cards to summarize.</param>
    /// <param name="today">Local review date.</param>
    /// <returns>Short status text, or an empty-deck message.</returns>
    internal static string Summary(Flashcard[]? cards, DateOnly today)
    {
        if (cards is null || cards.Length == 0)
            return "No cards saved.";
        int due = cards.Count(card => IsDue(card, today));
        DateOnly next = cards.Min(card => card.NextReview);
        string nextText = (next <= today ? "earliest due " : "next review ") + next.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return $"{cards.Length} card(s) · {due} due on or before {today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} · {nextText}";
    }

    /// <summary>Applies one explicitly chosen recall difficulty and returns the next review date.</summary>
    /// <param name="card">Valid card.</param>
    /// <param name="difficulty">User-reported recall difficulty.</param>
    /// <param name="today">Local review date.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated card, or null with an explanation.</returns>
    internal static Flashcard? Rate(Flashcard card, RecallDifficulty difficulty, DateOnly today, out string error)
    {
        error = "";
        if (!card.IsValid)
        {
            error = "The card data is invalid.";
            return null;
        }
        if (!Enum.IsDefined(difficulty))
        {
            error = "Choose Again, Hard, Good or Easy.";
            return null;
        }
        int stage = difficulty switch
        {
            RecallDifficulty.Again => 0,
            RecallDifficulty.Hard => Math.Max(0, card.Stage - 1),
            RecallDifficulty.Good => Math.Min(MaximumStage, card.Stage + 1),
            _ => Math.Min(MaximumStage, card.Stage + 2)
        };
        return card with
        {
            Stage = stage,
            NextReview = today.AddDays(ReviewIntervals[stage]),
            LastReviewedOn = today,
            LastDifficulty = difficulty.ToString()
        };
    }

    /// <summary>Moves the next review to today plus an explicit 1, 3 or 7 day postpone without changing stage.</summary>
    /// <param name="card">Valid card.</param>
    /// <param name="days">One of the explicit postpone choices.</param>
    /// <param name="today">Local date of the postpone action.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated card, or null with an explanation.</returns>
    internal static Flashcard? Postpone(Flashcard card, int days, DateOnly today, out string error)
    {
        error = "";
        if (!card.IsValid)
        {
            error = "The card data is invalid.";
            return null;
        }
        if (Array.IndexOf(PostponeChoices, days) < 0)
        {
            error = "Choose a 1, 3 or 7 day postpone.";
            return null;
        }
        return card with { NextReview = today.AddDays(days) };
    }

    /// <summary>Resets the review schedule to stage zero due today and clears the last explicit rating.</summary>
    /// <param name="card">Valid card.</param>
    /// <param name="today">Local review date.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated card, or null with an explanation.</returns>
    internal static Flashcard? ResetSchedule(Flashcard card, DateOnly today, out string error)
    {
        error = "";
        if (!card.IsValid)
        {
            error = "The card data is invalid.";
            return null;
        }
        return card with { Stage = 0, NextReview = today, LastReviewedOn = null, LastDifficulty = "" };
    }
}

/// <summary>Versioned explicit local flashcard document.</summary>
/// <param name="Version">Schema version; currently 1.</param>
/// <param name="Cards">Complete exported or imported cards.</param>
internal sealed record FlashcardFile(int Version, Flashcard[] Cards);

/// <summary>Explicit JSON card export and validated import without automatic note extraction.</summary>
internal static class FlashcardExport
{
    /// <summary>Current supported file schema version.</summary>
    internal const int CurrentVersion = 1;

    /// <summary>Serializes a nonempty valid deck using a stable versioned object.</summary>
    /// <param name="cards">Cards to export.</param>
    /// <param name="json">Resulting UTF-8 JSON text when valid.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>True when the deck was serialized.</returns>
    internal static bool TrySerialize(Flashcard[]? cards, out string json, out string error)
    {
        json = "";
        error = "";
        if (cards is null || cards.Length == 0)
        {
            error = "There are no cards to export.";
            return false;
        }
        if (!StudyCards.ValidDeck(cards))
        {
            error = "The deck contains invalid or duplicate cards.";
            return false;
        }
        try
        {
            json = JsonSerializer.Serialize(new FlashcardFile(CurrentVersion, cards), new JsonSerializerOptions { WriteIndented = true });
            return true;
        }
        catch (Exception exception)
        {
            error = "Could not export cards: " + exception.Message;
            return false;
        }
    }

    /// <summary>Parses and validates an explicit flashcard JSON file without changing existing task data.</summary>
    /// <param name="json">Raw local file text.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Validated cards, or null with an explanation.</returns>
    internal static Flashcard[]? Parse(string? json, out string error)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(json))
        {
            error = "The selected flashcard file is empty.";
            return null;
        }
        try
        {
            var file = JsonSerializer.Deserialize<FlashcardFile>(json);
            if (file is null || file.Version != CurrentVersion)
            {
                error = "Unsupported flashcard file format or version.";
                return null;
            }
            if (file.Cards is null || file.Cards.Length == 0 || !StudyCards.ValidDeck(file.Cards))
            {
                error = "The flashcard file contains missing, invalid or duplicate cards.";
                return null;
            }
            return file.Cards;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or ArgumentException or InvalidOperationException)
        {
            error = "Could not read the flashcard file: " + exception.Message;
            return null;
        }
    }

    /// <summary>Copies validated imported cards into a deck without replacing existing cards.</summary>
    /// <param name="existing">Existing valid deck; null is treated as empty only when explicitly valid empty array.</param>
    /// <param name="imported">Validated nonempty cards from Parse.</param>
    /// <param name="added">Number of imported cards added.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <param name="freshId">Optional identity factory for tests; collisions receive a fresh identifier.</param>
    /// <returns>Combined deck, or null with an explanation.</returns>
    internal static Flashcard[]? Merge(Flashcard[]? existing, Flashcard[]? imported, out int added, out string error, Func<Guid>? freshId = null)
    {
        added = 0;
        error = "";
        if (existing is null || !StudyCards.ValidDeck(existing))
        {
            error = "The existing deck contains invalid or duplicate cards.";
            return null;
        }
        if (imported is null || imported.Length == 0 || !StudyCards.ValidDeck(imported))
        {
            error = "The imported cards are missing, invalid or duplicated.";
            return null;
        }
        var used = new HashSet<Guid>(existing.Select(card => card.Id));
        Func<Guid> factory = freshId ?? Guid.NewGuid;
        var merged = existing.ToList();
        foreach (var source in imported)
        {
            var card = source;
            if (used.Contains(card.Id))
            {
                Guid replacement = Guid.Empty;
                bool found = false;
                for (int attempt = 0; attempt < 1000 && !found; attempt++)
                {
                    replacement = factory();
                    if (replacement != Guid.Empty && !used.Contains(replacement))
                        found = true;
                }
                if (!found)
                {
                    error = "Could not assign a fresh identity to an imported card.";
                    return null;
                }
                card = card with { Id = replacement };
                if (!card.IsValid)
                {
                    error = "An imported card became invalid after identity renewal.";
                    return null;
                }
            }
            used.Add(card.Id);
            merged.Add(card);
            added++;
        }
        return merged.ToArray();
    }
}

/// <summary>Kind of explicit item in a temporary study review queue.</summary>
internal enum StudyReviewItemKind
{
    Question,
    Note,
    Card
}

/// <summary>One read-only study review item drawn from an explicit card, notebook note or temporary question.</summary>
/// <param name="Kind">Item kind.</param>
/// <param name="Title">Deck or note title.</param>
/// <param name="Prompt">Question, note text or prompt.</param>
/// <param name="Answer">Card answer when applicable.</param>
/// <param name="Detail">Supporting tags and source marker.</param>
internal sealed record StudyReviewItem(StudyReviewItemKind Kind, string Title, string Prompt, string Answer, string Detail)
{
    /// <summary>Whether an explicit reveal control applies to this item.</summary>
    internal bool CanReveal => Kind == StudyReviewItemKind.Card;
}

/// <summary>Builds deterministic temporary study review queues from explicitly selected local items.</summary>
internal static class StudyReviewQueue
{
    /// <summary>Builds a queue without reading files, extracting notes or changing task state.</summary>
    /// <param name="cards">Validated cards available to explicitly chosen deck/due scope.</param>
    /// <param name="dueOnly">Whether to include only cards due on or before today.</param>
    /// <param name="deck">Exact deck filter, or blank for all decks.</param>
    /// <param name="today">Local review date.</param>
    /// <param name="pages">Notebook pages available for explicit note selection.</param>
    /// <param name="selectedPageIds">Explicitly selected notebook page identities.</param>
    /// <param name="questions">Optional temporary review questions, one per line.</param>
    /// <returns>Ordered cards, then selected notes, then explicitly entered questions.</returns>
    internal static StudyReviewItem[] Build(Flashcard[]? cards, bool dueOnly, string? deck, DateOnly today,
        IEnumerable<NotebookPage>? pages, IEnumerable<Guid>? selectedPageIds, IEnumerable<string>? questions)
    {
        var items = new List<StudyReviewItem>();
        var selectedCards = StudyCards.Filter(cards, deck, null, "");
        if (dueOnly)
            selectedCards = StudyCards.DueQueue(selectedCards, today);
        else
            selectedCards = selectedCards.OrderBy(card => card.Deck, StringComparer.OrdinalIgnoreCase)
                .ThenBy(card => card.Front, StringComparer.OrdinalIgnoreCase).ThenBy(card => card.Id).ToArray();
        foreach (var card in selectedCards)
        {
            string detail = (card.TagsLabel.Length > 0 ? card.TagsLabel : "No tags") +
                (card.HasSource ? " · source: " + card.SourceTitle : " · manual card");
            items.Add(new StudyReviewItem(StudyReviewItemKind.Card, card.Deck, card.Front, card.Back, detail));
        }
        if (pages is not null && selectedPageIds is not null)
        {
            var selected = selectedPageIds.ToHashSet();
            foreach (var page in pages)
            {
                if (!selected.Contains(page.Id) || string.IsNullOrWhiteSpace(page.Text))
                    continue;
                items.Add(new StudyReviewItem(StudyReviewItemKind.Note, page.Title, page.Text, "", "Notebook note · read-only"));
            }
        }
        if (questions is not null)
        {
            foreach (string? line in questions)
            {
                string question = (line ?? "").Trim();
                if (question.Length > 0)
                    items.Add(new StudyReviewItem(StudyReviewItemKind.Question, "Review question", question, "", "Entered for this review only"));
            }
        }
        return items.ToArray();
    }
}

/// <summary>Pure keyboard-oriented state for one temporary study review view.</summary>
/// <param name="Items">Review queue.</param>
/// <param name="Index">Current item index.</param>
/// <param name="AnswerShown">Whether the current card answer is visible.</param>
/// <param name="Paused">Whether the review is paused in this session.</param>
internal sealed record StudyReviewSession(StudyReviewItem[] Items, int Index, bool AnswerShown, bool Paused)
{
    /// <summary>Creates an empty-safe review session at the first item, unpaused.</summary>
    /// <param name="items">Explicit review items.</param>
    /// <returns>Initial session.</returns>
    internal static StudyReviewSession Create(StudyReviewItem[]? items) =>
        new(items ?? Array.Empty<StudyReviewItem>(), 0, false, false);

    /// <summary>Current item, or null for an empty queue.</summary>
    internal StudyReviewItem? Current => Items.Length == 0 || Index < 0 || Index >= Items.Length ? null : Items[Index];

    /// <summary>Whether a card answer can be revealed now.</summary>
    internal bool CanReveal => !Paused && !AnswerShown && Current is { Kind: StudyReviewItemKind.Card };

    /// <summary>Moves to the next item when unpaused and available; never wraps.</summary>
    /// <returns>Updated session.</returns>
    internal StudyReviewSession Next() => Paused || Current is null || Index >= Items.Length - 1
        ? this : this with { Index = Index + 1, AnswerShown = false };

    /// <summary>Moves to the previous item when unpaused and available; never wraps.</summary>
    /// <returns>Updated session.</returns>
    internal StudyReviewSession Previous() => Paused || Current is null || Index <= 0
        ? this : this with { Index = Index - 1, AnswerShown = false };

    /// <summary>Reveals the current card answer without changing task or deck data.</summary>
    /// <returns>Updated session.</returns>
    internal StudyReviewSession Reveal() => CanReveal ? this with { AnswerShown = true } : this;

    /// <summary>Toggles pause; resume returns to the same item with its answer hidden again.</summary>
    /// <returns>Updated session.</returns>
    internal StudyReviewSession TogglePause() => Current is null ? this : this with { Paused = !Paused, AnswerShown = false };

    /// <summary>Accessible progress summary for the dedicated review view.</summary>
    internal string PositionLabel => Current is null ? "No review items" : $"Item {Index + 1} of {Items.Length}" + (Paused ? " · paused" : "");
}
