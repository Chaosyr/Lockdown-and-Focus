using Lockdown_and_Focus.Writing;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads this task's private passage comments without changing notebook pages.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated comments, or an empty array when absent.</returns>
    internal PassageComment[] LoadPassageComments(string task) =>
        LoadReadingSourceArray<PassageComment>(task, "passage-comments-v1", PassageComments.ValidDeck,
            "Invalid passage comments. Check the backup before editing.");

    /// <summary>Checks for intervening changes, backs up the previous comments and atomically saves the snapshot.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when review started.</param>
    /// <param name="updated">Explicitly saved comments.</param>
    internal void SavePassageComments(string task, PassageComment[] original, PassageComment[] updated) =>
        SaveReadingSourceArray<PassageComment>(task, "passage-comments-v1", original, updated,
            PassageComments.ValidDeck, PassageComments.SameDeck, "Invalid passage comments.",
            "These passage comments changed. Reopen the review pane to see the latest version.");

    /// <summary>Reads and validates one task-local reading-source snapshot.</summary>
    /// <typeparam name="T">Stored reading-source record type.</typeparam>
    /// <param name="task">Configured task identity.</param>
    /// <param name="kind">Storage file category.</param>
    /// <param name="valid">Validation predicate for the complete snapshot.</param>
    /// <param name="invalidMessage">Message when stored data fails validation.</param>
    /// <returns>Validated snapshot, or an empty array when absent.</returns>
    private T[] LoadReadingSourceArray<T>(string task, string kind, Func<T[]?, bool> valid, string invalidMessage)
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
    /// <typeparam name="T">Stored reading-source record type.</typeparam>
    /// <param name="task">Configured task identity.</param>
    /// <param name="kind">Storage file category.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved snapshot.</param>
    /// <param name="valid">Validation predicate for snapshots.</param>
    /// <param name="same">Field comparison for stale-write detection.</param>
    /// <param name="invalidMessage">Message when a snapshot is invalid.</param>
    /// <param name="changedMessage">Message when another edit changed the stored snapshot.</param>
    private void SaveReadingSourceArray<T>(string task, string kind, T[] original, T[] updated,
        Func<T[]?, bool> valid, Func<T[], T[], bool> same, string invalidMessage, string changedMessage)
    {
        if (!valid(original) || !valid(updated))
            throw new ArgumentException(invalidMessage);
        string path = TaskPath(task, kind);
        var current = LoadReadingSourceArray(task, kind, valid, invalidMessage);
        if (!same(current, original))
            throw new IOException(changedMessage);
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
