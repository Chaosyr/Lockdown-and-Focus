using Lockdown_and_Focus.Settings;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads task-local saved workspace snapshots without creating files.</summary>
    /// <param name="task">Configured task name.</param>
    /// <returns>Validated snapshots, or an empty list when absent.</returns>
    internal WorkspaceSnapshot[] LoadWorkspaceSnapshots(string task)
    {
        string path = TaskPath(task, "workspace-snapshots-v1");
        try
        {
            var snapshots = JsonSerializer.Deserialize<WorkspaceSnapshot[]>(File.ReadAllText(path));
            if (snapshots is null || !WorkspaceSnapshots.Valid(snapshots))
                throw new FormatException("Invalid workspace snapshots. Check the backup before editing.");
            return snapshots;
        }
        catch (FileNotFoundException) { return Array.Empty<WorkspaceSnapshot>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<WorkspaceSnapshot>(); }
    }

    /// <summary>Backs up prior snapshots, rejects stale edits and stores validated replacements atomically.</summary>
    /// <param name="task">Configured task name.</param>
    /// <param name="original">Snapshot list loaded when editing began.</param>
    /// <param name="updated">Validated snapshots to store.</param>
    internal void SaveWorkspaceSnapshots(string task, WorkspaceSnapshot[] original, WorkspaceSnapshot[] updated)
    {
        if (!WorkspaceSnapshots.Valid(original) || !WorkspaceSnapshots.Valid(updated))
            throw new ArgumentException("Invalid workspace snapshots.");
        var current = LoadWorkspaceSnapshots(task);
        if (!WorkspaceSnapshots.Same(current, original))
            throw new IOException("Saved workspace snapshots changed. Reopen the dialog to see the latest version.");
        string path = TaskPath(task, "workspace-snapshots-v1");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
