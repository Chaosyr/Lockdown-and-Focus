using Lockdown_and_Focus.Research;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads only explicitly saved task-local reading positions without creating files.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated saved positions, or an empty array when absent.</returns>
    internal ReadingDeskBookmark[] LoadReadingBookmarks(string task)
    {
        string path = TaskPath(task, "reading-bookmarks-v1");
        try
        {
            var items = JsonSerializer.Deserialize<ReadingDeskBookmark[]>(File.ReadAllText(path));
            if (!ReadingDesk.ValidDeck(items))
                throw new FormatException("Invalid saved reading positions. Check the backup before editing.");
            return items!;
        }
        catch (FileNotFoundException) { return Array.Empty<ReadingDeskBookmark>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<ReadingDeskBookmark>(); }
    }

    /// <summary>Backs up the prior positions, detects intervening changes and atomically saves the explicit snapshot.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot shown when review started.</param>
    /// <param name="updated">Explicitly saved reading positions.</param>
    internal void SaveReadingBookmarks(string task, ReadingDeskBookmark[] original, ReadingDeskBookmark[] updated)
    {
        if (!ReadingDesk.ValidDeck(original) || !ReadingDesk.ValidDeck(updated))
            throw new ArgumentException("Invalid saved reading positions.");
        string path = TaskPath(task, "reading-bookmarks-v1");
        var current = LoadReadingBookmarks(task);
        if (!ReadingDesk.SameDeck(current, original))
            throw new IOException("Saved reading positions changed. Reopen the reading desk to see the latest version.");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
