using Lockdown_and_Focus.Tasks;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads explicit workspace-level task library data without creating files or reading task-local content.</summary>
    /// <returns>Validated library data, or an empty library when the explicit file does not exist.</returns>
    internal TaskLibraryData LoadTaskLibrary()
    {
        string path = Path.Combine(DirectoryPath, "task-library-v1.json");
        try
        {
            var value = JsonSerializer.Deserialize<TaskLibraryData>(File.ReadAllText(path));
            if (value is null || !value.IsValid)
                throw new FormatException("Invalid task library data. Check the backup before editing.");
            return value;
        }
        catch (FileNotFoundException) { return TaskLibraryData.Empty; }
        catch (DirectoryNotFoundException) { return TaskLibraryData.Empty; }
    }

    /// <summary>Backs up the prior library, rejects intervening changes and saves only the explicit reviewed snapshot.</summary>
    /// <param name="original">Library snapshot shown when the task library dialog opened.</param>
    /// <param name="updated">Reviewed library snapshot to save.</param>
    internal void SaveTaskLibrary(TaskLibraryData original, TaskLibraryData updated)
    {
        if (original is not { IsValid: true } || updated is not { IsValid: true })
            throw new ArgumentException("Invalid task library data.");
        var current = LoadTaskLibrary();
        if (!TaskLibrary.SameDeck(current, original))
            throw new IOException("Saved task library data changed. Reopen the task library to see the latest version.");
        string path = Path.Combine(DirectoryPath, "task-library-v1.json");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }

    /// <summary>Summarizes task-local stored items without reading private notes or history and without creating files.</summary>
    /// <param name="task">Configured task name.</param>
    /// <returns>Readable count and size summary plus the no-delete boundary.</returns>
    internal string TaskLocalDataSummary(string task)
    {
        string[] kinds =
        {
            "task-checkpoint", "checklist", "notebook-templates-v1", "notebook-writing-targets-v1",
            "handoff", "preset", "task-workspace", "task-palette", "study-plan-v1", "group-research-v1",
            "reading-bookmarks-v1", "study-cards-v1", "study-tools-v1", "progress-details-v1",
            "evidence-cards-v1", "research-questions-v1", "reading-planning-v1"
        };
        int items = 0;
        long bytes = 0;
        foreach (string kind in kinds)
        {
            var info = new FileInfo(TaskPath(task, kind));
            if (!info.Exists) continue;
            items++;
            bytes += info.Length;
        }
        string revisionDirectory = Path.ChangeExtension(TaskPath(task, "task-notebook-revisions"), null);
        if (Directory.Exists(revisionDirectory))
        {
            foreach (string file in Directory.EnumerateFiles(revisionDirectory))
            {
                var info = new FileInfo(file);
                items++;
                bytes += info.Length;
            }
        }
        return $"{items:N0} associated task-local stored item(s), {bytes:N0} byte(s). Local notebooks, checkpoints, revisions, checklist defaults and history are never copied into the archive or deleted by archiving or restoring.";
    }
}
