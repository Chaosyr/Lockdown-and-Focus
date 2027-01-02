using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Notebook;
using System.Text;

namespace Lockdown_and_Focus.Research;

/// <summary>Stable notebook passage reference used by research questions and citation links.</summary>
/// <param name="PageId">Notebook page identity, including Guid.Empty for the original Notes page.</param>
/// <param name="Anchor">Optional normalized heading slug.</param>
/// <param name="Excerpt">Exact saved excerpt used as a stable text locator; may be blank when only a heading anchor is kept.</param>
internal sealed record ResearchPassageLink(Guid PageId, string Anchor, string Excerpt)
{
    /// <summary>Whether the passage reference has valid fields and at least one usable locator.</summary>
    internal bool IsValid => Anchor is not null && Excerpt is not null &&
        Anchor == Anchor.Trim() && (Excerpt.Length == 0 || !string.IsNullOrWhiteSpace(Excerpt)) &&
        (!string.IsNullOrWhiteSpace(Anchor) || !string.IsNullOrWhiteSpace(Excerpt));

    /// <summary>Readable passage label for lists and confirmation text.</summary>
    public string Label => string.IsNullOrWhiteSpace(Excerpt)
        ? "Heading · " + Anchor
        : Excerpt.Length <= 64 ? Excerpt : Excerpt[..64] + "…";
}

/// <summary>Resolution result for a saved notebook passage against the current page set.</summary>
/// <param name="PageId">Requested page identity.</param>
/// <param name="PageTitle">Current page title, or a missing-page label.</param>
/// <param name="Offset">Verified selection start, or zero when no locator resolved.</param>
/// <param name="Length">Exact excerpt length when verified, otherwise zero.</param>
/// <param name="Line">Zero-based source line for scrolling.</param>
/// <param name="PageFound">Whether the page still exists.</param>
/// <param name="AnchorFound">Whether a requested heading anchor resolved.</param>
/// <param name="ExcerptFound">Whether a requested exact excerpt resolved.</param>
/// <param name="Message">Readable result including any fallback or missing association.</param>
internal sealed record ResearchPassageLocation(
    Guid PageId,
    string PageTitle,
    int Offset,
    int Length,
    int Line,
    bool PageFound,
    bool AnchorFound,
    bool ExcerptFound,
    string Message)
{
    /// <summary>Whether at least one verified page locator resolved.</summary>
    public bool Verified => PageFound && (AnchorFound || ExcerptFound);

    /// <summary>Whether the jump selected an exact saved excerpt.</summary>
    public bool ExactExcerpt => PageFound && ExcerptFound;
}

/// <summary>Shared notebook passage validation, heading inference and exact locator resolution.</summary>
internal static class ResearchPassages
{
    /// <summary>Normalizes heading text to the same conservative anchor slug used by notebook links.</summary>
    /// <param name="text">Heading text or anchor fragment.</param>
    /// <returns>Lowercase slug without punctuation.</returns>
    internal static string Slug(string text)
    {
        var builder = new StringBuilder();
        bool separator = false;
        foreach (char value in (text ?? "").Trim())
        {
            if (char.IsLetterOrDigit(value))
            {
                if (separator && builder.Length > 0) builder.Append('-');
                builder.Append(char.ToLowerInvariant(value));
                separator = false;
            }
            else if (value is ' ' or '-' or '_')
                separator = true;
        }
        return builder.ToString();
    }

    /// <summary>Creates a validated passage reference with a normalized optional heading anchor.</summary>
    /// <param name="pageId">Stable notebook page identity.</param>
    /// <param name="anchor">Optional heading text or slug; blank is allowed when an excerpt exists.</param>
    /// <param name="excerpt">Exact notebook selection; may be blank only when a heading anchor exists.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid passage link, or null with an explanation.</returns>
    internal static ResearchPassageLink? CreateLink(Guid pageId, string? anchor, string? excerpt, out string error)
    {
        error = "";
        string anchorText = (anchor ?? "").Trim();
        string excerptText = excerpt ?? "";
        if (anchorText.Length > 0)
            anchorText = Slug(anchorText);
        if (excerptText.Length == 0 && anchorText.Length == 0)
        {
            error = "Select notebook text or keep a heading anchor for this passage.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(excerptText) && excerptText.Length > 0)
        {
            error = "The saved notebook excerpt is only whitespace.";
            return null;
        }
        var link = new ResearchPassageLink(pageId, anchorText, excerptText);
        if (!link.IsValid)
        {
            error = "Check the notebook page, heading anchor and excerpt.";
            return null;
        }
        return link;
    }

    /// <summary>Infers the closest heading anchor at or before a source offset.</summary>
    /// <param name="source">Exact page source text.</param>
    /// <param name="offset">Selection start offset in the source.</param>
    /// <returns>Normalized heading slug, or empty when no preceding heading exists.</returns>
    internal static string InferAnchor(string? source, int offset)
    {
        string text = source ?? "";
        if (offset < 0 || offset > text.Length) return "";
        string anchor = "";
        int best = -1;
        foreach (var heading in NotebookMarkdownParser.Outline(text))
        {
            int start = NotebookMarkdownParser.OutlineLineOffset(text, heading.Line);
            if (start <= offset && start >= best)
            {
                best = start;
                anchor = Slug(heading.Text);
            }
        }
        return anchor;
    }

    /// <summary>Resolves an exact page, optional heading anchor and exact excerpt without modifying the page.</summary>
    /// <param name="link">Saved passage link.</param>
    /// <param name="pages">Current notebook pages.</param>
    /// <returns>Resolution, including explicit fallback or missing-association wording.</returns>
    internal static ResearchPassageLocation Locate(ResearchPassageLink? link, IEnumerable<NotebookPage>? pages)
    {
        if (link is null)
            return new ResearchPassageLocation(Guid.Empty, "No page", 0, 0, 0, false, false, false, "No notebook passage is linked.");
        var page = (pages ?? Array.Empty<NotebookPage>()).FirstOrDefault(item => item is not null && item.Id == link.PageId);
        if (page is null)
            return new ResearchPassageLocation(link.PageId, "Missing notebook page", 0, 0, 0, false, false, false,
                "The linked notebook page is missing.");
        string source = page.Text ?? "";
        string anchor = (link.Anchor ?? "").Trim();
        string excerpt = link.Excerpt ?? "";
        bool anchorRequested = anchor.Length > 0;
        bool excerptRequested = !string.IsNullOrWhiteSpace(excerpt);
        bool anchorFound = false;
        bool excerptFound = false;
        int anchorOffset = -1;
        int anchorLine = 0;
        if (anchorRequested)
        {
            var heading = NotebookMarkdownParser.Outline(source).FirstOrDefault(item =>
                string.Equals(Slug(item.Text), anchor, StringComparison.OrdinalIgnoreCase));
            if (heading is not null)
            {
                anchorFound = true;
                anchorLine = heading.Line;
                anchorOffset = NotebookMarkdownParser.OutlineLineOffset(source, heading.Line);
            }
        }
        int excerptOffset = -1;
        if (excerptRequested && !string.IsNullOrWhiteSpace(excerpt))
        {
            int start = 0;
            while (start <= source.Length - excerpt.Length)
            {
                int found = source.IndexOf(excerpt, start, StringComparison.Ordinal);
                if (found < 0) break;
                if (excerptOffset < 0 || (anchorOffset >= 0 &&
                    Math.Abs((long)found - anchorOffset) < Math.Abs((long)excerptOffset - anchorOffset)))
                    excerptOffset = found;
                start = found + 1;
            }
            excerptFound = excerptOffset >= 0;
        }
        string title = page.Title;
        if (excerptFound)
        {
            int length = excerpt.Length;
            int line = LineForOffset(source, excerptOffset);
            string message = anchorRequested && !anchorFound
                ? "Heading anchor is missing. Jumped to the exact saved excerpt in " + title + " instead."
                : "Verified exact saved excerpt in " + title + ".";
            return new ResearchPassageLocation(link.PageId, title, excerptOffset, length, line, true, anchorFound, true, message);
        }
        if (anchorFound)
        {
            string message = excerptRequested
                ? "Saved excerpt changed or is missing. Jumped to the saved heading in " + title + " instead."
                : "Verified saved heading in " + title + ".";
            return new ResearchPassageLocation(link.PageId, title, anchorOffset, 0, anchorLine, true, true, false, message);
        }
        if (!anchorRequested && !excerptRequested)
            return new ResearchPassageLocation(link.PageId, title, 0, 0, 0, true, false, false,
                "This passage has no saved heading or excerpt locator.");
        return new ResearchPassageLocation(link.PageId, title, 0, 0, 0, true, false, false,
            anchorRequested && excerptRequested
                ? "The saved heading and exact excerpt are missing from " + title + ". Re-link the passage."
                : anchorRequested ? "The saved heading is missing from " + title + ". Re-link the passage."
                : "The saved excerpt changed or is missing from " + title + ". Re-link the passage.");
    }

    private static int LineForOffset(string source, int offset)
    {
        int line = 0;
        int limit = Math.Clamp(offset, 0, source.Length);
        for (int index = 0; index < limit; index++)
        {
            if (source[index] == '\r')
            {
                line++;
                if (index + 1 < limit && source[index + 1] == '\n') index++;
            }
            else if (source[index] == '\n')
                line++;
        }
        return line;
    }
}

/// <summary>User-authored claim card keeping source assertions and personal interpretation separate.</summary>
/// <param name="Id">Stable card identity within the task.</param>
/// <param name="Claim">Research claim or question being examined.</param>
/// <param name="SourceClaim">Source assertion as written or closely paraphrased, kept separate from interpretation.</param>
/// <param name="SupportingEvidence">User-selected supporting evidence.</param>
/// <param name="Counterevidence">User-selected counterevidence.</param>
/// <param name="Uncertainty">Known uncertainty, limits or open questions.</param>
/// <param name="PersonalAnalysis">User interpretation and reasoning; never treated as a truth rating.</param>
/// <param name="SourceLabel">Optional citation or source reference entered by the user.</param>
/// <param name="QuestionId">Optional linked research question identity.</param>
internal sealed record EvidenceCard(
    Guid Id,
    string Claim,
    string SourceClaim,
    string SupportingEvidence,
    string Counterevidence,
    string Uncertainty,
    string PersonalAnalysis,
    string SourceLabel,
    Guid? QuestionId)
{
    /// <summary>Whether the card has a clean claim, explicit separate fields and a valid optional link.</summary>
    internal bool IsValid => Id != Guid.Empty && Claim is not null && Claim.Length > 0 && Claim == Claim.Trim() &&
        SourceClaim is not null && SourceClaim == SourceClaim.Trim() &&
        SupportingEvidence is not null && SupportingEvidence == SupportingEvidence.Trim() &&
        Counterevidence is not null && Counterevidence == Counterevidence.Trim() &&
        Uncertainty is not null && Uncertainty == Uncertainty.Trim() &&
        PersonalAnalysis is not null && PersonalAnalysis == PersonalAnalysis.Trim() &&
        SourceLabel is not null && SourceLabel == SourceLabel.Trim() && QuestionId != Guid.Empty;

    /// <summary>Single-line list label for the card manager.</summary>
    public string ListLabel => Claim.Length <= 76 ? Claim : Claim[..76] + "…";

    /// <summary>Whether the user recorded counterevidence for this claim.</summary>
    public bool HasCounterevidence => !string.IsNullOrWhiteSpace(Counterevidence);
}

/// <summary>Pure claim-card creation, search, summary and snapshot comparison helpers.</summary>
internal static class EvidenceCards
{
    /// <summary>Creates a validated claim card without ratings, forced categories or automatic extraction.</summary>
    /// <param name="id">Fresh stable identity.</param>
    /// <param name="claim">Claim or question being examined.</param>
    /// <param name="sourceClaim">Source assertion.</param>
    /// <param name="supportingEvidence">Supporting evidence text.</param>
    /// <param name="counterevidence">Counterevidence text.</param>
    /// <param name="uncertainty">Known uncertainty or limits.</param>
    /// <param name="personalAnalysis">User interpretation.</param>
    /// <param name="sourceLabel">Optional citation or source reference.</param>
    /// <param name="questionId">Optional linked question identity.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid card, or null with an explanation.</returns>
    internal static EvidenceCard? Create(Guid id, string? claim, string? sourceClaim, string? supportingEvidence,
        string? counterevidence, string? uncertainty, string? personalAnalysis, string? sourceLabel,
        Guid? questionId, out string error)
    {
        error = "";
        if (id == Guid.Empty)
        {
            error = "An evidence card needs a fresh identity.";
            return null;
        }
        string claimText = (claim ?? "").Trim();
        if (claimText.Length == 0)
        {
            error = "Enter the claim to examine.";
            return null;
        }
        var card = new EvidenceCard(id, claimText, (sourceClaim ?? "").Trim(), (supportingEvidence ?? "").Trim(),
            (counterevidence ?? "").Trim(), (uncertainty ?? "").Trim(), (personalAnalysis ?? "").Trim(),
            (sourceLabel ?? "").Trim(), questionId == Guid.Empty ? null : questionId);
        if (!card.IsValid)
        {
            error = "Check the claim card fields.";
            return null;
        }
        return card;
    }

    /// <summary>Updates one card while keeping its identity and explicit source/interpretation separation.</summary>
    /// <param name="original">Existing card.</param>
    /// <param name="claim">Updated claim.</param>
    /// <param name="sourceClaim">Updated source assertion.</param>
    /// <param name="supportingEvidence">Updated supporting evidence.</param>
    /// <param name="counterevidence">Updated counterevidence.</param>
    /// <param name="uncertainty">Updated uncertainty.</param>
    /// <param name="personalAnalysis">Updated personal analysis.</param>
    /// <param name="sourceLabel">Updated source label.</param>
    /// <param name="questionId">Updated optional question link.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated card, or null with an explanation.</returns>
    internal static EvidenceCard? Edit(EvidenceCard original, string? claim, string? sourceClaim,
        string? supportingEvidence, string? counterevidence, string? uncertainty, string? personalAnalysis,
        string? sourceLabel, Guid? questionId, out string error)
    {
        if (original is not { IsValid: true })
        {
            error = "The existing evidence card is invalid.";
            return null;
        }
        return Create(original.Id, claim, sourceClaim, supportingEvidence, counterevidence, uncertainty,
            personalAnalysis, sourceLabel, questionId, out error);
    }

    /// <summary>Filters cards by literal search terms and an optional linked question identity.</summary>
    /// <param name="cards">Cards to filter.</param>
    /// <param name="search">Whitespace-separated literal search words; every word must match.</param>
    /// <param name="questionId">Exact linked question identity, or null to include all questions.</param>
    /// <returns>Matching cards in original order.</returns>
    internal static EvidenceCard[] Filter(EvidenceCard[]? cards, string? search, Guid? questionId = null)
    {
        if (cards is null) return Array.Empty<EvidenceCard>();
        string[] terms = (search ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return cards.Where(card => card is not null &&
            (questionId is null || card.QuestionId == questionId) &&
            terms.All(word => Haystack(card).Contains(word, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    private static string Haystack(EvidenceCard card) => string.Join("\n", card.Claim, card.SourceClaim,
        card.SupportingEvidence, card.Counterevidence, card.Uncertainty, card.PersonalAnalysis, card.SourceLabel);

    /// <summary>Builds a short card count summary without truth or certainty scores.</summary>
    /// <param name="cards">Cards to summarize.</param>
    /// <returns>Readable counts or an empty-cards message.</returns>
    internal static string Summary(EvidenceCard[]? cards)
    {
        if (cards is null || cards.Length == 0) return "No evidence cards saved.";
        return $"{cards.Length} card(s) · {cards.Count(card => card.HasCounterevidence)} with counterevidence · " +
            $"{cards.Count(card => card.QuestionId is not null)} linked to a question";
    }

    /// <summary>Compares all evidence card fields.</summary>
    /// <param name="left">One card.</param>
    /// <param name="right">Other card.</param>
    /// <returns>True when every saved field agrees.</returns>
    internal static bool SameCard(EvidenceCard left, EvidenceCard right) =>
        left.Id == right.Id && left.Claim == right.Claim && left.SourceClaim == right.SourceClaim &&
        left.SupportingEvidence == right.SupportingEvidence && left.Counterevidence == right.Counterevidence &&
        left.Uncertainty == right.Uncertainty && left.PersonalAnalysis == right.PersonalAnalysis &&
        left.SourceLabel == right.SourceLabel && left.QuestionId == right.QuestionId;

    /// <summary>Compares complete card snapshots for stale-write checks.</summary>
    /// <param name="left">First snapshot.</param>
    /// <param name="right">Second snapshot.</param>
    /// <returns>True when both snapshots contain the same cards in the same order.</returns>
    internal static bool SameDeck(EvidenceCard[]? left, EvidenceCard[]? right) =>
        left is not null && right is not null && left.Length == right.Length &&
        left.Zip(right).All(pair => SameCard(pair.First, pair.Second));

    /// <summary>Whether a card snapshot is nonnull, all valid and has unique identities.</summary>
    /// <param name="cards">Candidate cards.</param>
    /// <returns>True for a valid snapshot.</returns>
    internal static bool ValidDeck(EvidenceCard[]? cards) => cards is not null &&
        cards.All(card => card is { IsValid: true }) &&
        cards.Select(card => card.Id).Distinct().Count() == cards.Length;
}

/// <summary>Allowed user-controlled research question statuses.</summary>
internal static class ResearchQuestionStatuses
{
    /// <summary>Question not yet partially answered.</summary>
    internal const string Open = "Open";
    /// <summary>Question with partial working answer or evidence.</summary>
    internal const string Partial = "Partial";
    /// <summary>Question marked resolved by the user; reopening is always allowed.</summary>
    internal const string Resolved = "Resolved";
    /// <summary>Filter value meaning every status.</summary>
    internal const string All = "All";
    /// <summary>Ordered editable status choices.</summary>
    internal static readonly string[] Choices = { Open, Partial, Resolved };

    /// <summary>Whether a stored or entered status is valid.</summary>
    /// <param name="status">Candidate status.</param>
    /// <returns>True for Open, Partial or Resolved.</returns>
    internal static bool Valid(string? status) => status is Open or Partial or Resolved;
}

/// <summary>User-controlled research question with optional resource and notebook passage associations.</summary>
/// <param name="Id">Stable question identity.</param>
/// <param name="Text">Question text.</param>
/// <param name="Status">Open, Partial or Resolved.</param>
/// <param name="Resolution">User-entered resolution or working answer; retained when reopened.</param>
/// <param name="ResourceKeys">Stable retained-resource keys associated with this question.</param>
/// <param name="Passages">Stable notebook passage references.</param>
/// <param name="Notes">Optional user notes.</param>
internal sealed record ResearchQuestion(
    Guid Id,
    string Text,
    string Status,
    string Resolution,
    string[] ResourceKeys,
    ResearchPassageLink[] Passages,
    string Notes)
{
    /// <summary>Whether identity, text, status, links and unique keys are valid.</summary>
    internal bool IsValid => Id != Guid.Empty && Text is not null && Text.Length > 0 && Text == Text.Trim() &&
        ResearchQuestionStatuses.Valid(Status) && Resolution is not null && Resolution == Resolution.Trim() &&
        Notes is not null && Notes == Notes.Trim() &&
        ResourceKeys is not null && ResourceKeys.All(key => key is not null && key.Length > 0 && key == key.Trim()) &&
        ResourceKeys.Distinct(StringComparer.Ordinal).Count() == ResourceKeys.Length &&
        Passages is not null && Passages.All(passage => passage is { IsValid: true });

    /// <summary>Single-line list label with status and question text.</summary>
    public string ListLabel => Status + " · " + (Text.Length <= 80 ? Text : Text[..80] + "…");
}

/// <summary>Pure question creation, reversible status changes, association and filtering helpers.</summary>
internal static class ResearchQuestions
{
    /// <summary>Creates a validated question with user-controlled status and explicit associations.</summary>
    /// <param name="id">Fresh stable identity.</param>
    /// <param name="text">Question text.</param>
    /// <param name="status">Open, Partial or Resolved; blank defaults to Open.</param>
    /// <param name="resolution">User-entered working answer or resolution.</param>
    /// <param name="resourceKeys">Stable resource keys to associate.</param>
    /// <param name="passages">Notebook passages to associate.</param>
    /// <param name="notes">Optional notes.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid question, or null with an explanation.</returns>
    internal static ResearchQuestion? Create(Guid id, string? text, string? status, string? resolution,
        IEnumerable<string>? resourceKeys, IEnumerable<ResearchPassageLink>? passages, string? notes, out string error)
    {
        error = "";
        if (id == Guid.Empty)
        {
            error = "A research question needs a fresh identity.";
            return null;
        }
        string textValue = (text ?? "").Trim();
        if (textValue.Length == 0)
        {
            error = "Enter the research question.";
            return null;
        }
        string statusValue = string.IsNullOrWhiteSpace(status) ? ResearchQuestionStatuses.Open : status.Trim();
        if (!ResearchQuestionStatuses.Valid(statusValue))
        {
            error = "Choose Open, Partial or Resolved status.";
            return null;
        }
        var keys = new List<string>();
        foreach (string? raw in resourceKeys ?? Array.Empty<string>())
        {
            string key = (raw ?? "").Trim();
            if (key.Length == 0 || keys.Contains(key, StringComparer.Ordinal)) continue;
            keys.Add(key);
        }
        var links = new List<ResearchPassageLink>();
        foreach (var passage in passages ?? Array.Empty<ResearchPassageLink>())
        {
            if (passage is not { IsValid: true })
            {
                error = "Check every linked notebook passage.";
                return null;
            }
            links.Add(passage with { Anchor = passage.Anchor.Trim(), Excerpt = passage.Excerpt });
        }
        var question = new ResearchQuestion(id, textValue, statusValue, (resolution ?? "").Trim(),
            keys.ToArray(), links.ToArray(), (notes ?? "").Trim());
        if (!question.IsValid)
        {
            error = "Check the question, links and status.";
            return null;
        }
        return question;
    }

    /// <summary>Changes only user-controlled status while preserving resolution text, notes and links.</summary>
    /// <param name="question">Existing valid question.</param>
    /// <param name="status">New status.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated question, or null with an explanation.</returns>
    internal static ResearchQuestion? SetStatus(ResearchQuestion question, string? status, out string error)
    {
        error = "";
        if (question is not { IsValid: true })
        {
            error = "The existing research question is invalid.";
            return null;
        }
        string value = (status ?? "").Trim();
        if (!ResearchQuestionStatuses.Valid(value))
        {
            error = "Choose Open, Partial or Resolved status.";
            return null;
        }
        return question with { Status = value };
    }

    /// <summary>Adds one validated notebook passage without changing other links or status.</summary>
    /// <param name="question">Existing valid question.</param>
    /// <param name="passage">Passage to add.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated question, or null with an explanation.</returns>
    internal static ResearchQuestion? AddPassage(ResearchQuestion question, ResearchPassageLink? passage, out string error)
    {
        error = "";
        if (question is not { IsValid: true } || passage is not { IsValid: true })
        {
            error = "Choose a valid question and notebook passage.";
            return null;
        }
        if (question.Passages.Any(item => item.PageId == passage.PageId && item.Anchor == passage.Anchor &&
            item.Excerpt == passage.Excerpt))
        {
            error = "This notebook passage is already linked to the question.";
            return null;
        }
        return question with { Passages = question.Passages.Append(passage with { Anchor = passage.Anchor.Trim() }).ToArray() };
    }

    /// <summary>Removes one passage association while retaining the question and all other links.</summary>
    /// <param name="question">Existing valid question.</param>
    /// <param name="index">Zero-based passage index.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated question, or null with an explanation.</returns>
    internal static ResearchQuestion? RemovePassage(ResearchQuestion question, int index, out string error)
    {
        error = "";
        if (question is not { IsValid: true } || index < 0 || index >= question.Passages.Length)
        {
            error = "Select a linked passage to remove.";
            return null;
        }
        return question with { Passages = question.Passages.Where((_, item) => item != index).ToArray() };
    }

    /// <summary>Filters questions by literal terms and optional exact status.</summary>
    /// <param name="questions">Questions to filter.</param>
    /// <param name="search">Whitespace-separated literal search words; every word must match.</param>
    /// <param name="status">Open, Partial, Resolved, All or blank.</param>
    /// <returns>Matching questions in original order.</returns>
    internal static ResearchQuestion[] Filter(ResearchQuestion[]? questions, string? search, string? status)
    {
        if (questions is null) return Array.Empty<ResearchQuestion>();
        string statusFilter = (status ?? "").Trim();
        string[] terms = (search ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return questions.Where(question => question is not null &&
            (statusFilter.Length == 0 || string.Equals(statusFilter, ResearchQuestionStatuses.All, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(question.Status, statusFilter, StringComparison.OrdinalIgnoreCase)) &&
            terms.All(term => Haystack(question).Contains(term, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    private static string Haystack(ResearchQuestion question) => string.Join("\n", question.Text, question.Resolution,
        question.Notes, string.Join("\n", question.ResourceKeys), string.Join("\n", question.Passages.Select(passage => passage.Excerpt + " " + passage.Anchor)));

    /// <summary>Builds a short count summary by user-controlled status.</summary>
    /// <param name="questions">Questions to summarize.</param>
    /// <returns>Readable counts or an empty-questions message.</returns>
    internal static string Summary(ResearchQuestion[]? questions)
    {
        if (questions is null || questions.Length == 0) return "No research questions saved.";
        return $"{questions.Length} question(s) · {questions.Count(item => item.Status == ResearchQuestionStatuses.Open)} open · " +
            $"{questions.Count(item => item.Status == ResearchQuestionStatuses.Partial)} partial · " +
            $"{questions.Count(item => item.Status == ResearchQuestionStatuses.Resolved)} resolved";
    }

    /// <summary>Returns associated resource keys that no longer match a retained resource.</summary>
    /// <param name="question">Question to inspect.</param>
    /// <param name="knownKeys">Currently available stable resource keys.</param>
    /// <returns>Missing keys in saved order.</returns>
    internal static string[] MissingResources(ResearchQuestion question, ISet<string> knownKeys) =>
        question.ResourceKeys.Where(key => !knownKeys.Contains(key)).ToArray();

    /// <summary>Counts passage links whose page, heading or excerpt no longer verifies.</summary>
    /// <param name="question">Question to inspect.</param>
    /// <param name="pages">Current notebook pages.</param>
    /// <returns>Number of linked passages without a verified locator.</returns>
    internal static int MissingPassageCount(ResearchQuestion question, IEnumerable<NotebookPage>? pages) =>
        question.Passages.Count(passage => !ResearchPassages.Locate(passage, pages).Verified);

    /// <summary>Compares all research question fields.</summary>
    /// <param name="left">One question.</param>
    /// <param name="right">Other question.</param>
    /// <returns>True when every saved field agrees.</returns>
    internal static bool SameQuestion(ResearchQuestion left, ResearchQuestion right) =>
        left.Id == right.Id && left.Text == right.Text && left.Status == right.Status &&
        left.Resolution == right.Resolution && left.Notes == right.Notes &&
        left.ResourceKeys.SequenceEqual(right.ResourceKeys) &&
        left.Passages.Length == right.Passages.Length &&
        left.Passages.Zip(right.Passages).All(pair => pair.First.PageId == pair.Second.PageId &&
            pair.First.Anchor == pair.Second.Anchor && pair.First.Excerpt == pair.Second.Excerpt);

    /// <summary>Compares complete question snapshots for stale-write checks.</summary>
    /// <param name="left">First snapshot.</param>
    /// <param name="right">Second snapshot.</param>
    /// <returns>True when both snapshots contain the same questions in the same order.</returns>
    internal static bool SameDeck(ResearchQuestion[]? left, ResearchQuestion[]? right) =>
        left is not null && right is not null && left.Length == right.Length &&
        left.Zip(right).All(pair => SameQuestion(pair.First, pair.Second));

    /// <summary>Whether a question snapshot is nonnull, all valid and has unique identities.</summary>
    /// <param name="questions">Candidate questions.</param>
    /// <returns>True for a valid snapshot.</returns>
    internal static bool ValidDeck(ResearchQuestion[]? questions) => questions is not null &&
        questions.All(question => question is { IsValid: true }) &&
        questions.Select(question => question.Id).Distinct().Count() == questions.Length;
}

/// <summary>Saved link from a citation use to a verified notebook passage.</summary>
/// <param name="Id">Stable link identity.</param>
/// <param name="ResourceKey">Stable retained-resource key holding saved source metadata.</param>
/// <param name="CitationUse">Citation marker or short use label shown in the document.</param>
/// <param name="PageId">Notebook page identity.</param>
/// <param name="Anchor">Normalized heading anchor slug, or empty.</param>
/// <param name="Excerpt">Exact saved notebook excerpt.</param>
/// <param name="Notes">Optional private notes.</param>
internal sealed record CitationPassageLink(
    Guid Id,
    string ResourceKey,
    string CitationUse,
    Guid PageId,
    string Anchor,
    string Excerpt,
    string Notes)
{
    /// <summary>Whether the citation use, stable resource key and exact excerpt are valid.</summary>
    internal bool IsValid => Id != Guid.Empty && ResourceKey is not null && ResourceKey.Length > 0 && ResourceKey == ResourceKey.Trim() &&
        CitationUse is not null && !string.IsNullOrWhiteSpace(CitationUse) && CitationUse == CitationUse.Trim() &&
        Anchor is not null && Anchor == Anchor.Trim() && Excerpt is not null && !string.IsNullOrWhiteSpace(Excerpt) &&
        Notes is not null && Notes == Notes.Trim();

    /// <summary>Readable list label.</summary>
    public string ListLabel => CitationUse + " · " + (Excerpt.Length <= 56 ? Excerpt : Excerpt[..56] + "…");

    /// <summary>Converts this citation association to the shared notebook passage locator.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    internal ResearchPassageLink Passage => new(PageId, Anchor, Excerpt);
}

/// <summary>Association analysis for one citation use, its source metadata and linked notebook passage.</summary>
/// <param name="ResourceKey">Stable resource key.</param>
/// <param name="ResourceName">Visible retained-resource name.</param>
/// <param name="Citation">Saved citation text.</param>
/// <param name="CitationState">Missing, Draft or Reviewed.</param>
/// <param name="MetadataComplete">Whether source title metadata is present.</param>
/// <param name="Link">Saved passage link, or null when unlinked.</param>
/// <param name="Issues">Explicit missing associations or citation review notices.</param>
internal sealed record CitationPassageStatus(
    string ResourceKey,
    string ResourceName,
    string Citation,
    string CitationState,
    bool MetadataComplete,
    CitationPassageLink? Link,
    string[] Issues)
{
    /// <summary>Whether this citation row has any missing association or review issue.</summary>
    public bool HasIssues => Issues.Length > 0;

    /// <summary>Single-line status label for navigator lists.</summary>
    public string Label => ResourceName + " · " + CitationState + " · " +
        (Link is null ? "Notebook passage not linked" : Link.CitationUse) +
        (HasIssues ? " · " + string.Join("; ", Issues) : " · verified");
}

/// <summary>Pure citation-to-passage linking, missing-association analysis and metadata summary helpers.</summary>
internal static class CitationPassages
{
    /// <summary>Creates a validated link from an explicit citation use to an exact notebook passage.</summary>
    /// <param name="id">Fresh stable link identity.</param>
    /// <param name="resourceKey">Stable retained-resource key for saved metadata.</param>
    /// <param name="citationUse">Citation marker or short use label.</param>
    /// <param name="pageId">Notebook page identity.</param>
    /// <param name="anchor">Optional heading text or slug.</param>
    /// <param name="excerpt">Exact saved notebook excerpt.</param>
    /// <param name="notes">Optional notes.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid link, or null with an explanation.</returns>
    internal static CitationPassageLink? Create(Guid id, string? resourceKey, string? citationUse, Guid pageId,
        string? anchor, string? excerpt, string? notes, out string error)
    {
        error = "";
        if (id == Guid.Empty)
        {
            error = "A citation passage needs a fresh identity.";
            return null;
        }
        string key = (resourceKey ?? "").Trim();
        string use = (citationUse ?? "").Trim();
        string anchorText = (anchor ?? "").Trim();
        if (anchorText.Length > 0) anchorText = ResearchPassages.Slug(anchorText);
        string excerptText = excerpt ?? "";
        if (key.Length == 0)
        {
            error = "Choose a source resource for this citation use.";
            return null;
        }
        if (use.Length == 0)
        {
            error = "Enter the citation use or short marker.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(excerptText))
        {
            error = "Select and keep an exact notebook excerpt.";
            return null;
        }
        var link = new CitationPassageLink(id, key, use, pageId, anchorText, excerptText, (notes ?? "").Trim());
        if (!link.IsValid)
        {
            error = "Check the citation use, source resource and notebook excerpt.";
            return null;
        }
        return link;
    }

    /// <summary>Evaluates citation metadata, missing associations and every saved passage link for one resource.</summary>
    /// <param name="resourceKey">Stable resource key.</param>
    /// <param name="resourceName">Visible resource name.</param>
    /// <param name="note">Saved research note, or null when absent.</param>
    /// <param name="links">All saved citation passage links.</param>
    /// <param name="pages">Current notebook pages.</param>
    /// <returns>One status per linked passage, or one unlinked status when no link exists.</returns>
    internal static CitationPassageStatus[] Evaluate(string resourceKey, string resourceName, ResearchNote? note,
        CitationPassageLink[]? links, IEnumerable<NotebookPage>? pages)
    {
        string citation = note?.Citation ?? "";
        string state = string.IsNullOrWhiteSpace(citation) ? "Missing" : note?.Reviewed == true ? "Reviewed" : "Draft";
        bool metadataComplete = note is { Valid: true } && !string.IsNullOrWhiteSpace(note.Source.Title);
        var issues = new List<string>();
        if (string.IsNullOrWhiteSpace(citation)) issues.Add("Citation missing");
        else if (note?.Reviewed != true) issues.Add("Citation not reviewed");
        if (!metadataComplete) issues.Add("Source metadata title missing");
        var matching = (links ?? Array.Empty<CitationPassageLink>())
            .Where(link => link is not null && string.Equals(link.ResourceKey, resourceKey, StringComparison.Ordinal)).ToArray();
        if (matching.Length == 0)
        {
            issues.Add("Notebook passage not linked");
            return new[] { new CitationPassageStatus(resourceKey, resourceName, citation, state, metadataComplete, null, issues.ToArray()) };
        }
        var result = new List<CitationPassageStatus>();
        foreach (var link in matching)
        {
            var linkIssues = new List<string>(issues);
            var location = ResearchPassages.Locate(link.Passage, pages);
            if (!location.PageFound) linkIssues.Add("Linked notebook page missing");
            else
            {
                if (!string.IsNullOrWhiteSpace(link.Anchor) && !location.AnchorFound) linkIssues.Add("Heading anchor missing");
                if (!location.ExcerptFound) linkIssues.Add("Excerpt not found or changed");
            }
            result.Add(new CitationPassageStatus(resourceKey, resourceName, citation, state, metadataComplete, link,
                linkIssues.Distinct(StringComparer.Ordinal).ToArray()));
        }
        return result.ToArray();
    }

    /// <summary>Builds a read-only metadata and excerpt summary for one citation row.</summary>
    /// <param name="resourceName">Visible resource name.</param>
    /// <param name="target">Configured target or address; shown only as saved metadata.</param>
    /// <param name="note">Saved research note, or null.</param>
    /// <param name="status">Association analysis for the selected row.</param>
    /// <param name="location">Current passage resolution, or null when unlinked.</param>
    /// <returns>Readable text; never opens, fetches or launches any external resource.</returns>
    internal static string MetadataText(string resourceName, string target, ResearchNote? note,
        CitationPassageStatus status, ResearchPassageLocation? location)
    {
        var lines = new List<string> { "Resource · " + resourceName, "Target · " + target,
            "Citation state · " + status.CitationState, "Citation · " + (string.IsNullOrWhiteSpace(status.Citation) ? "(missing)" : status.Citation),
            "Source metadata · " + (status.MetadataComplete ? "Title present" : "Incomplete") };
        if (note is not null)
        {
            lines.Add("Title · " + note.Source.Title);
            lines.Add("Author · " + note.Source.Author);
            lines.Add("Site · " + note.Source.Site);
            lines.Add("Publisher · " + note.Source.Publisher);
            lines.Add("Published · " + note.Source.Published);
            lines.Add("Edition · " + note.Source.Edition);
            lines.Add("Revision · " + note.Source.Revision);
            lines.Add("Accessed · " + note.Source.Accessed);
            lines.Add("SHA-256 · " + note.Source.Digest);
            lines.Add("Citation style · " + note.Source.Style);
            lines.Add("Entered locator · " + note.Locator);
            lines.Add("Notebook page note · " + (note.Page is Guid page ? page.ToString("D") : "None"));
        }
        if (status.Link is { } link)
        {
            lines.Add("Citation use · " + link.CitationUse);
            lines.Add("Linked page identity · " + link.PageId.ToString("D"));
            lines.Add("Linked heading anchor · " + (link.Anchor.Length == 0 ? "(none)" : link.Anchor));
            lines.Add("Exact notebook excerpt · " + link.Excerpt);
            if (link.Notes.Length > 0) lines.Add("Passage notes · " + link.Notes);
        }
        if (location is not null) lines.Add("Passage resolution · " + location.Message);
        lines.Add("Missing associations · " + (status.Issues.Length == 0 ? "None" : string.Join("; ", status.Issues)));
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Builds a short count summary of citation links and missing associations.</summary>
    /// <param name="statuses">Analyzed citation rows.</param>
    /// <returns>Readable counts.</returns>
    internal static string Summary(IEnumerable<CitationPassageStatus>? statuses)
    {
        var items = (statuses ?? Array.Empty<CitationPassageStatus>()).Where(item => item is not null).ToArray();
        if (items.Length == 0) return "No citations or retained resources available.";
        int linked = items.Count(item => item.Link is not null);
        return $"{items.Length} citation row(s) · {linked} linked passage(s) · {items.Count(item => item.HasIssues)} with missing associations or review notices";
    }

    /// <summary>Compares all citation passage fields.</summary>
    /// <param name="left">One link.</param>
    /// <param name="right">Other link.</param>
    /// <returns>True when every saved field agrees.</returns>
    internal static bool SameLink(CitationPassageLink left, CitationPassageLink right) =>
        left.Id == right.Id && left.ResourceKey == right.ResourceKey && left.CitationUse == right.CitationUse &&
        left.PageId == right.PageId && left.Anchor == right.Anchor && left.Excerpt == right.Excerpt &&
        left.Notes == right.Notes;

    /// <summary>Compares complete citation link snapshots for stale-write checks.</summary>
    /// <param name="left">First snapshot.</param>
    /// <param name="right">Second snapshot.</param>
    /// <returns>True when both snapshots contain the same links in the same order.</returns>
    internal static bool SameDeck(CitationPassageLink[]? left, CitationPassageLink[]? right) =>
        left is not null && right is not null && left.Length == right.Length &&
        left.Zip(right).All(pair => SameLink(pair.First, pair.Second));

    /// <summary>Whether a citation link snapshot is nonnull, all valid and has unique identities.</summary>
    /// <param name="links">Candidate links.</param>
    /// <returns>True for a valid snapshot.</returns>
    internal static bool ValidDeck(CitationPassageLink[]? links) => links is not null &&
        links.All(link => link is { IsValid: true }) &&
        links.Select(link => link.Id).Distinct().Count() == links.Length;
}
