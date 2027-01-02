using Lockdown_and_Focus.Research;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads this task's staged research captures without creating files or reading other tasks.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated staged captures, or an empty queue when not yet created.</returns>
    internal ResearchInboxItem[] LoadResearchInbox(string task)
    {
        string path = TaskPath(task, "research-inbox-v1");
        try
        {
            ResearchInboxItem[]? items = JsonSerializer.Deserialize<ResearchInboxItem[]>(File.ReadAllText(path));
            if (!ResearchInbox.ValidCatalogue(items))
                throw new FormatException("Invalid saved research inbox. Check the backup before editing.");
            return items!.ToArray();
        }
        catch (FileNotFoundException) { return Array.Empty<ResearchInboxItem>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<ResearchInboxItem>(); }
    }

    /// <summary>Backs up the prior task-local research inbox, rejects intervening changes and writes the reviewed queue.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Queue snapshot shown when review opened.</param>
    /// <param name="updated">Explicitly saved queue snapshot.</param>
    internal void SaveResearchInbox(string task, ResearchInboxItem[] original, ResearchInboxItem[] updated)
    {
        if (!ResearchInbox.ValidCatalogue(original) || !ResearchInbox.ValidCatalogue(updated))
            throw new ArgumentException("Invalid saved research inbox.");
        var current = LoadResearchInbox(task);
        if (!ResearchInbox.SameCatalogue(current, original))
            throw new IOException("Saved research inbox changed. Close and reopen the research inbox to see the latest version.");
        string path = TaskPath(task, "research-inbox-v1");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
