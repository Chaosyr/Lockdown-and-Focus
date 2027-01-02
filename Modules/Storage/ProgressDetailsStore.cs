using Lockdown_and_Focus.Planning;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads optional task-local subtasks, correction ledger and milestone notes without creating a file.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated details, or an empty snapshot when no file exists.</returns>
    internal ProgressDetails LoadProgressDetails(string task)
    {
        string path = TaskPath(task, "progress-details-v1");
        try
        {
            var value = JsonSerializer.Deserialize<ProgressDetails>(File.ReadAllText(path));
            return value is { IsValid: true } ? value : throw new FormatException("Invalid progress details. Check the backup before editing.");
        }
        catch (FileNotFoundException) { return ProgressDetails.Empty; }
        catch (DirectoryNotFoundException) { return ProgressDetails.Empty; }
    }

    /// <summary>Checks for intervening changes, backs up the previous snapshot and atomically stores validated details.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved details.</param>
    internal void SaveProgressDetails(string task, ProgressDetails original, ProgressDetails updated)
    {
        if (original is null || updated is null || !original.IsValid || !updated.IsValid)
            throw new ArgumentException("Invalid progress details.");
        string path = TaskPath(task, "progress-details-v1");
        var current = LoadProgressDetails(task);
        if (!current.SameAs(original))
            throw new IOException("These progress details changed. Reopen the dialog to see the latest version.");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
