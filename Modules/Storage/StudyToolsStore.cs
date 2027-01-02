using Lockdown_and_Focus.Research;
using System.Text.Json;
using System.IO;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads this task's cloze exercises without extracting notebook text or creating a task.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated exercises, or an empty array when absent.</returns>
    internal ClozeExercise[] LoadClozeExercises(string task) =>
        LoadStudyArray<ClozeExercise>(task, "cloze-exercises-v1", StudyTools.ValidClozeDeck,
            "Invalid cloze exercises. Check the backup before editing.");

    /// <summary>Checks for intervening changes, backs up the old deck and atomically stores cloze exercises.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved exercises.</param>
    internal void SaveClozeExercises(string task, ClozeExercise[] original, ClozeExercise[] updated) =>
        SaveStudyArray<ClozeExercise>(task, "cloze-exercises-v1", original, updated, StudyTools.ValidClozeDeck,
            ClozeExercises.SameDeck, "Invalid cloze exercise deck.", "This cloze exercise deck changed. Reopen it to see the latest version.");

    /// <summary>Loads this task's vocabulary notebook separate from the spelling dictionary.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated entries, or an empty array when absent.</returns>
    internal VocabularyEntry[] LoadVocabulary(string task) =>
        LoadStudyArray<VocabularyEntry>(task, "vocabulary-notebook-v1", StudyTools.ValidVocabularyDeck,
            "Invalid vocabulary notebook. Check the backup before editing.");

    /// <summary>Checks for intervening changes, backs up the old notebook and atomically stores vocabulary entries.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved entries.</param>
    internal void SaveVocabulary(string task, VocabularyEntry[] original, VocabularyEntry[] updated) =>
        SaveStudyArray<VocabularyEntry>(task, "vocabulary-notebook-v1", original, updated, StudyTools.ValidVocabularyDeck,
            VocabularyNotebook.SameDeck, "Invalid vocabulary notebook.", "This vocabulary notebook changed. Reopen it to see the latest version.");

    /// <summary>Loads this task's manually authored practice tests and separate answer keys.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated tests, or an empty array when absent.</returns>
    internal PracticeTest[] LoadPracticeTests(string task) =>
        LoadStudyArray<PracticeTest>(task, "practice-tests-v1", StudyTools.ValidPracticeTests,
            "Invalid practice tests. Check the backup before editing.");

    /// <summary>Checks for intervening changes, backs up the old tests and atomically stores practice tests.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved tests.</param>
    internal void SavePracticeTests(string task, PracticeTest[] original, PracticeTest[] updated) =>
        SaveStudyArray<PracticeTest>(task, "practice-tests-v1", original, updated, StudyTools.ValidPracticeTests,
            PracticeTests.SameDeck, "Invalid practice tests.", "These practice tests changed. Reopen them to see the latest version.");

    /// <summary>Reads and validates one task-local study-tool snapshot.</summary>
    /// <typeparam name="T">Stored study-tool record type.</typeparam>
    /// <param name="task">Configured task identity.</param>
    /// <param name="kind">Storage file category.</param>
    /// <param name="valid">Validation predicate for the complete snapshot.</param>
    /// <param name="invalidMessage">Message when stored data fails validation.</param>
    /// <returns>Validated snapshot, or an empty array when the file is absent.</returns>
    private T[] LoadStudyArray<T>(string task, string kind, Func<T[]?, bool> valid, string invalidMessage)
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
    /// <typeparam name="T">Stored study-tool record type.</typeparam>
    /// <param name="task">Configured task identity.</param>
    /// <param name="kind">Storage file category.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved snapshot.</param>
    /// <param name="valid">Validation predicate for snapshots.</param>
    /// <param name="same">Field comparison for stale-write detection.</param>
    /// <param name="invalidMessage">Message when a snapshot is invalid.</param>
    /// <param name="changedMessage">Message when another edit changed the stored snapshot.</param>
    private void SaveStudyArray<T>(string task, string kind, T[] original, T[] updated, Func<T[]?, bool> valid,
        Func<T[], T[], bool> same, string invalidMessage, string changedMessage)
    {
        if (!valid(original) || !valid(updated))
            throw new ArgumentException(invalidMessage);
        string path = TaskPath(task, kind);
        var current = LoadStudyArray(task, kind, valid, invalidMessage);
        if (!same(current, original))
            throw new IOException(changedMessage);
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
