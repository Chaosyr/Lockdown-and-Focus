using Lockdown_and_Focus.Research;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads the task's explicit flashcard deck without creating a task or reading notebook text.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated cards, or an empty array when absent.</returns>
    internal Flashcard[] LoadStudyCards(string task)
    {
        string path = TaskPath(task, "study-cards-v1");
        try
        {
            var cards = JsonSerializer.Deserialize<Flashcard[]>(File.ReadAllText(path));
            if (cards is null || !StudyCards.ValidDeck(cards))
                throw new FormatException("Invalid flashcard deck. Check the backup before editing.");
            return cards;
        }
        catch (FileNotFoundException) { return Array.Empty<Flashcard>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<Flashcard>(); }
    }

    /// <summary>Checks for intervening changes, backs up the prior deck and atomically stores the accepted deck.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved cards.</param>
    internal void SaveStudyCards(string task, Flashcard[] original, Flashcard[] updated)
    {
        if (!StudyCards.ValidDeck(original) || !StudyCards.ValidDeck(updated))
            throw new ArgumentException("Invalid flashcard deck.");
        var current = LoadStudyCards(task);
        if (!StudyCards.SameDeck(current, original))
            throw new IOException("This flashcard deck changed. Reopen it to see the latest version.");
        string path = TaskPath(task, "study-cards-v1");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
