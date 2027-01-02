using System.Text;

namespace Lockdown_and_Focus.Puzzles;

/// <summary>Memory-only outcome recorded for one optional practice puzzle.</summary>
internal enum PuzzlePracticeOutcome
{
    Solved,
    SolutionRevealed,
    Skipped
}

/// <summary>One memory-only practice recap entry; it is never saved to task or history files.</summary>
/// <param name="Family">Practice family name, or the category/group fallback.</param>
/// <param name="Group">Optional display group.</param>
/// <param name="Category">Puzzle category.</param>
/// <param name="Question">Exact displayed question.</param>
/// <param name="Answer">Canonical answer.</param>
/// <param name="Explanation">Canonical explanation.</param>
/// <param name="Attempts">Checked attempts before the outcome, or zero when skipped.</param>
/// <param name="HintRevealed">Whether the hint was explicitly revealed.</param>
/// <param name="Outcome">Solved, revealed or skipped result.</param>
internal sealed record PuzzlePracticeAttempt(string Family, string Group, string Category, string Question, string Answer,
    string Explanation, int Attempts, bool HintRevealed, PuzzlePracticeOutcome Outcome)
{
    /// <summary>Checks supported recap fields without imposing arbitrary question or answer length ceilings.</summary>
    internal bool IsValid => !string.IsNullOrWhiteSpace(Family) && Group is not null && !string.IsNullOrWhiteSpace(Category) &&
        !string.IsNullOrWhiteSpace(Question) && !string.IsNullOrWhiteSpace(Answer) && Explanation is not null &&
        Attempts >= 0 && Enum.IsDefined(Outcome);

    /// <summary>Short list label with outcome, family and attempt count.</summary>
    internal string Label => PuzzlePracticeRecap.OutcomeLabel(Outcome) + " · " + Family +
        (Outcome == PuzzlePracticeOutcome.Skipped ? " · not finished" : " · " + Attempts + " checked attempt(s)") +
        (HintRevealed ? " · hint used" : "");
}

/// <summary>Aggregate counts for a memory-only practice recap.</summary>
/// <param name="Total">Total recorded entries.</param>
/// <param name="Solved">Entries solved correctly.</param>
/// <param name="Revealed">Entries where the solution was revealed.</param>
/// <param name="Skipped">Entries moved past without finishing.</param>
/// <param name="CheckedAttempts">Sum of checked attempts across all entries.</param>
internal sealed record PuzzlePracticeSummary(int Total, int Solved, int Revealed, int Skipped, int CheckedAttempts)
{
    /// <summary>Readable one-line summary with the no-save boundary.</summary>
    internal string Text => "Practice recap · " + Total + " recorded item(s): " + Solved + " solved, " + Revealed +
        " solution(s) revealed, " + Skipped + " skipped · " + CheckedAttempts + " checked attempt(s). Memory-only; nothing is saved.";
}

/// <summary>Pure formatting and validation for the optional, session-only puzzle practice recap.</summary>
internal static class PuzzlePracticeRecap
{
    /// <summary>Reads a human-readable outcome name.</summary>
    /// <param name="outcome">Recorded practice outcome.</param>
    /// <returns>Short label for list and copy output.</returns>
    internal static string OutcomeLabel(PuzzlePracticeOutcome outcome) => outcome switch
    {
        PuzzlePracticeOutcome.Solved => "Solved",
        PuzzlePracticeOutcome.SolutionRevealed => "Solution revealed",
        PuzzlePracticeOutcome.Skipped => "Skipped",
        _ => "Unknown"
    };

    /// <summary>Validates every entry; null lists are rejected.</summary>
    /// <param name="attempts">Candidate recap entries.</param>
    /// <returns>True when every entry is valid.</returns>
    internal static bool ValidAll(IReadOnlyList<PuzzlePracticeAttempt>? attempts) =>
        attempts is not null && attempts.All(item => item is not null && item.IsValid);

    /// <summary>Counts outcomes and checked attempts without changing entries.</summary>
    /// <param name="attempts">Recorded recap entries.</param>
    /// <returns>Aggregate summary; invalid or null input is treated as empty.</returns>
    internal static PuzzlePracticeSummary Summarize(IEnumerable<PuzzlePracticeAttempt>? attempts)
    {
        var items = attempts?.Where(item => item is not null && item.IsValid).ToArray() ?? Array.Empty<PuzzlePracticeAttempt>();
        return new PuzzlePracticeSummary(items.Length,
            items.Count(item => item.Outcome == PuzzlePracticeOutcome.Solved),
            items.Count(item => item.Outcome == PuzzlePracticeOutcome.SolutionRevealed),
            items.Count(item => item.Outcome == PuzzlePracticeOutcome.Skipped),
            items.Sum(item => item.Attempts));
    }

    /// <summary>Formats one recap entry with answer and explanation for read-only review.</summary>
    /// <param name="attempt">Valid recap entry.</param>
    /// <returns>Multi-line local detail text.</returns>
    internal static string Format(PuzzlePracticeAttempt attempt)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        if (!attempt.IsValid) throw new ArgumentException("Invalid practice recap entry.", nameof(attempt));
        var text = new StringBuilder();
        text.AppendLine("Family: " + attempt.Family);
        text.AppendLine("Category: " + (string.IsNullOrWhiteSpace(attempt.Group) ? attempt.Category : attempt.Group + " · " + attempt.Category));
        text.AppendLine("Outcome: " + OutcomeLabel(attempt.Outcome) + " · " + attempt.Attempts + " checked attempt(s) · " +
            (attempt.HintRevealed ? "hint revealed" : "hint not revealed"));
        text.AppendLine();
        text.AppendLine("Question:");
        text.AppendLine(attempt.Question);
        text.AppendLine();
        text.AppendLine("Answer: " + attempt.Answer);
        text.AppendLine("Explanation: " + attempt.Explanation);
        return text.ToString().TrimEnd();
    }

    /// <summary>Formats the complete recap for explicit clipboard copying, preserving questions and explanations.</summary>
    /// <param name="attempts">Recorded recap entries.</param>
    /// <returns>Plain text recap containing summary and numbered entries, or an honest empty message.</returns>
    internal static string CopyText(IEnumerable<PuzzlePracticeAttempt>? attempts)
    {
        var items = attempts?.Where(item => item is not null && item.IsValid).ToArray() ?? Array.Empty<PuzzlePracticeAttempt>();
        var summary = Summarize(items);
        var text = new StringBuilder();
        text.AppendLine(summary.Text);
        if (items.Length == 0)
            text.AppendLine("No completed or skipped practice puzzles are recorded yet.");
        for (int index = 0; index < items.Length; index++)
        {
            text.AppendLine();
            text.AppendLine((index + 1) + ". " + items[index].Label);
            text.AppendLine(Format(items[index]));
        }
        return text.ToString().TrimEnd();
    }
}
