using Lockdown_and_Focus.Dashboard;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads task-local optional tool purpose labels without creating files.</summary>
    /// <param name="task">Configured task name.</param>
    /// <returns>Validated entries, or empty when absent.</returns>
    internal ToolPurposeEntry[] LoadToolPurposes(string task)
    {
        string path = TaskPath(task, "tool-purposes-v1");
        try
        {
            var entries = JsonSerializer.Deserialize<ToolPurposeEntry[]>(File.ReadAllText(path));
            if (entries is null || !ToolPurposes.Valid(entries))
                throw new FormatException("Invalid tool purpose labels. Check the backup before editing.");
            return entries;
        }
        catch (FileNotFoundException) { return Array.Empty<ToolPurposeEntry>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<ToolPurposeEntry>(); }
    }

    /// <summary>Backs up prior purpose labels, rejects stale saves and stores validated replacements.</summary>
    /// <param name="task">Configured task name.</param>
    /// <param name="original">Snapshot loaded when editing began.</param>
    /// <param name="updated">Validated entries to store.</param>
    internal void SaveToolPurposes(string task, ToolPurposeEntry[] original, ToolPurposeEntry[] updated)
    {
        if (!ToolPurposes.Valid(original) || !ToolPurposes.Valid(updated))
            throw new ArgumentException("Invalid tool purpose labels.");
        var current = LoadToolPurposes(task);
        if (!ToolPurposes.Same(current, original))
            throw new IOException("Tool purpose labels changed. Reopen the dialog to see the latest version.");
        string path = TaskPath(task, "tool-purposes-v1");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
