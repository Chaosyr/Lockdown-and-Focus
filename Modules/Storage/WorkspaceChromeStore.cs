using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Settings;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    private const string CommandToolbarFileName = "command-toolbar-v1.json";
    private const string DialogGeometryFileName = "dialog-geometry-v1.json";

    /// <summary>Loads the optional secondary command composition without creating or changing files.</summary>
    /// <returns>Validated command toolbar state, or an empty bar when the file does not exist.</returns>
    internal WorkspaceCommandToolbarState LoadWorkspaceCommandToolbar()
    {
        string path = Path.Combine(DirectoryPath, CommandToolbarFileName);
        try
        {
            var value = JsonSerializer.Deserialize<WorkspaceCommandToolbarState>(File.ReadAllText(path));
            if (value is null || !value.IsValid)
                throw new FormatException("Invalid command toolbar data. Check the backup before editing.");
            return new WorkspaceCommandToolbarState(value.SchemaVersion, value.Commands.ToArray());
        }
        catch (FileNotFoundException) { return WorkspaceCommandToolbarState.Empty; }
        catch (DirectoryNotFoundException) { return WorkspaceCommandToolbarState.Empty; }
    }

    /// <summary>Backs up the prior optional toolbar, rejects intervening changes and saves the reviewed order.</summary>
    /// <param name="original">State shown when customization opened.</param>
    /// <param name="updated">Reviewed state to save.</param>
    internal void SaveWorkspaceCommandToolbar(WorkspaceCommandToolbarState original, WorkspaceCommandToolbarState updated)
    {
        if (original is not { IsValid: true } || updated is not { IsValid: true })
            throw new ArgumentException("Invalid command toolbar data.");
        var current = LoadWorkspaceCommandToolbar();
        if (!WorkspaceCommandToolbar.Same(current, original))
            throw new IOException("Saved command toolbar changed. Reopen command toolbar customization to see the latest version.");
        string path = Path.Combine(DirectoryPath, CommandToolbarFileName);
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }

    /// <summary>Clears the optional secondary command bar after backing up the prior file.</summary>
    /// <param name="original">State shown when the reset was requested.</param>
    /// <returns>Empty command toolbar state.</returns>
    internal WorkspaceCommandToolbarState ResetWorkspaceCommandToolbar(WorkspaceCommandToolbarState? original = null)
    {
        var updated = WorkspaceCommandToolbarState.Empty;
        if (original is { IsValid: true })
            SaveWorkspaceCommandToolbar(original, updated);
        else
        {
            string path = Path.Combine(DirectoryPath, CommandToolbarFileName);
            if (File.Exists(path))
                File.Copy(path, path + ".bak", true);
            Write(path, updated);
        }
        return updated;
    }

    /// <summary>Loads remembered dialog geometry without creating files or reading task content.</summary>
    /// <returns>Validated geometry book, or an empty book when the file does not exist.</returns>
    internal DialogGeometryBook LoadDialogGeometry()
    {
        string path = Path.Combine(DirectoryPath, DialogGeometryFileName);
        try
        {
            var value = JsonSerializer.Deserialize<DialogGeometryBook>(File.ReadAllText(path));
            if (value is null || !value.IsValid)
                throw new FormatException("Invalid remembered dialog geometry. Check the backup before editing.");
            return new DialogGeometryBook(value.SchemaVersion, value.Entries.ToArray());
        }
        catch (FileNotFoundException) { return DialogGeometryBook.Empty; }
        catch (DirectoryNotFoundException) { return DialogGeometryBook.Empty; }
    }

    /// <summary>Backs up the prior geometry file and writes a validated book.</summary>
    /// <param name="updated">Reviewed geometry book to save.</param>
    internal void SaveDialogGeometry(DialogGeometryBook updated)
    {
        if (updated is not { IsValid: true })
            throw new ArgumentException("Invalid dialog geometry data.");
        string path = Path.Combine(DirectoryPath, DialogGeometryFileName);
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }

    /// <summary>Resets all remembered dialog layouts to centered defaults after backing up the prior file.</summary>
    /// <returns>Empty geometry book.</returns>
    internal DialogGeometryBook ResetDialogGeometry()
    {
        var empty = DialogGeometryBook.Empty;
        SaveDialogGeometry(empty);
        return empty;
    }
}
