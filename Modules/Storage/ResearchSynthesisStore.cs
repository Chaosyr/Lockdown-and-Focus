using Lockdown_and_Focus.Research;
using System.Text.Json;
using System.IO;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads this task's evidence cards without extracting or changing research notes.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated cards, or an empty array when absent.</returns>
    internal EvidenceCard[] LoadEvidenceCards(string task) =>
        LoadResearchSynthesisArray<EvidenceCard>(task, "evidence-cards-v1", EvidenceCards.ValidDeck,
            "Invalid evidence cards. Check the backup before editing.");

    /// <summary>Checks for intervening changes, backs up the old cards and atomically stores evidence cards.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved cards.</param>
    internal void SaveEvidenceCards(string task, EvidenceCard[] original, EvidenceCard[] updated) =>
        SaveResearchSynthesisArray<EvidenceCard>(task, "evidence-cards-v1", original, updated, EvidenceCards.ValidDeck,
            EvidenceCards.SameDeck, "Invalid evidence cards.", "These evidence cards changed. Reopen the card manager to see the latest version.");

    /// <summary>Loads this task's research questions and explicit associations.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated questions, or an empty array when absent.</returns>
    internal ResearchQuestion[] LoadResearchQuestions(string task) =>
        LoadResearchSynthesisArray<ResearchQuestion>(task, "research-questions-v1", ResearchQuestions.ValidDeck,
            "Invalid research questions. Check the backup before editing.");

    /// <summary>Checks for intervening changes, backs up the old questions and atomically stores research questions.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved questions and associations.</param>
    internal void SaveResearchQuestions(string task, ResearchQuestion[] original, ResearchQuestion[] updated) =>
        SaveResearchSynthesisArray<ResearchQuestion>(task, "research-questions-v1", original, updated, ResearchQuestions.ValidDeck,
            ResearchQuestions.SameDeck, "Invalid research questions.", "These research questions changed. Reopen the question tracker to see the latest version.");

    /// <summary>Loads this task's citation-to-passage links without checking or opening external resources.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated links, or an empty array when absent.</returns>
    internal CitationPassageLink[] LoadCitationPassages(string task) =>
        LoadResearchSynthesisArray<CitationPassageLink>(task, "citation-passages-v1", CitationPassages.ValidDeck,
            "Invalid citation passages. Check the backup before editing.");

    /// <summary>Checks for intervening changes, backs up old links and atomically stores citation passages.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved citation passage links.</param>
    internal void SaveCitationPassages(string task, CitationPassageLink[] original, CitationPassageLink[] updated) =>
        SaveResearchSynthesisArray<CitationPassageLink>(task, "citation-passages-v1", original, updated, CitationPassages.ValidDeck,
            CitationPassages.SameDeck, "Invalid citation passages.", "These citation passages changed. Reopen citation passages to see the latest version.");

    /// <summary>Reads and validates one task-local research synthesis snapshot.</summary>
    /// <typeparam name="T">Stored research synthesis record type.</typeparam>
    /// <param name="task">Configured task identity.</param>
    /// <param name="kind">Storage file category.</param>
    /// <param name="valid">Validation predicate for the complete snapshot.</param>
    /// <param name="invalidMessage">Message when stored data fails validation.</param>
    /// <returns>Validated snapshot, or an empty array when the file is absent.</returns>
    private T[] LoadResearchSynthesisArray<T>(string task, string kind, Func<T[]?, bool> valid, string invalidMessage)
    {
        string path = TaskPath(task, kind);
        try
        {
            var values = JsonSerializer.Deserialize<T[]>(File.ReadAllText(path));
            if (values is null || !valid(values))
                throw new FormatException(invalidMessage);
            return values;
        }
        catch (FileNotFoundException) { return Array.Empty<T>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<T>(); }
    }

    /// <summary>Checks for intervening changes, backs up the prior snapshot and atomically stores validated data.</summary>
    /// <typeparam name="T">Stored record type.</typeparam>
    /// <param name="task">Configured task identity.</param>
    /// <param name="kind">Storage file category.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved snapshot.</param>
    /// <param name="valid">Validation predicate for snapshots.</param>
    /// <param name="same">Field comparison for stale-write detection.</param>
    /// <param name="invalidMessage">Message when a snapshot is invalid.</param>
    /// <param name="changedMessage">Message when another edit changed the stored snapshot.</param>
    private void SaveResearchSynthesisArray<T>(string task, string kind, T[] original, T[] updated,
        Func<T[]?, bool> valid, Func<T[], T[], bool> same, string invalidMessage, string changedMessage)
    {
        if (!valid(original) || !valid(updated))
            throw new ArgumentException(invalidMessage);
        string path = TaskPath(task, kind);
        var current = LoadResearchSynthesisArray(task, kind, valid, invalidMessage);
        if (!same(current, original))
            throw new IOException(changedMessage);
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
