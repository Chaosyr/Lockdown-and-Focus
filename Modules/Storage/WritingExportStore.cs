using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Writing;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    private const string DocumentExportProfilesFileName = "document-export-profiles-v1.json";

    /// <summary>Loads task-local reusable plain-text snippets without creating files or reading other tasks.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated saved snippets, or an empty catalogue when not yet created.</returns>
    internal NotebookSnippet[] LoadNotebookSnippets(string task)
    {
        string path = TaskPath(task, "notebook-snippets-v1");
        try
        {
            NotebookSnippet[]? snippets = JsonSerializer.Deserialize<NotebookSnippet[]>(File.ReadAllText(path));
            if (!NotebookSnippets.ValidCatalogue(snippets))
                throw new FormatException("Invalid saved notebook snippets. Check the backup before editing.");
            return snippets!.ToArray();
        }
        catch (FileNotFoundException) { return Array.Empty<NotebookSnippet>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<NotebookSnippet>(); }
    }

    /// <summary>Backs up the prior task-local snippet catalogue, rejects intervening changes and writes the reviewed catalogue.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Catalogue shown when editing opened.</param>
    /// <param name="updated">Reviewed catalogue to save.</param>
    internal void SaveNotebookSnippets(string task, NotebookSnippet[] original, NotebookSnippet[] updated)
    {
        if (!NotebookSnippets.ValidCatalogue(original) || !NotebookSnippets.ValidCatalogue(updated))
            throw new ArgumentException("Invalid saved notebook snippets.");
        var current = LoadNotebookSnippets(task);
        if (!NotebookSnippets.SameCatalogue(current, original))
            throw new IOException("Saved text snippets changed. Close and reopen text snippets to see the latest version.");
        string path = TaskPath(task, "notebook-snippets-v1");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }

    /// <summary>Loads saved document export profiles without creating files or reading task content.</summary>
    /// <returns>Validated saved profiles, or an empty catalogue when not yet created.</returns>
    internal DocumentExportProfile[] LoadDocumentExportProfiles()
    {
        string path = Path.Combine(DirectoryPath, DocumentExportProfilesFileName);
        try
        {
            DocumentExportProfile[]? profiles = JsonSerializer.Deserialize<DocumentExportProfile[]>(File.ReadAllText(path));
            if (!DocumentExportProfiles.ValidCatalogue(profiles))
                throw new FormatException("Invalid saved document export profiles. Check the backup before editing.");
            return profiles!.ToArray();
        }
        catch (FileNotFoundException) { return Array.Empty<DocumentExportProfile>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<DocumentExportProfile>(); }
    }

    /// <summary>Backs up prior export profiles, rejects intervening changes and writes the reviewed saved catalogue.</summary>
    /// <param name="original">Saved catalogue shown when editing opened.</param>
    /// <param name="updated">Reviewed saved catalogue.</param>
    internal void SaveDocumentExportProfiles(DocumentExportProfile[] original, DocumentExportProfile[] updated)
    {
        if (!DocumentExportProfiles.ValidCatalogue(original) || !DocumentExportProfiles.ValidCatalogue(updated))
            throw new ArgumentException("Invalid saved document export profiles.");
        string currentPath = Path.Combine(DirectoryPath, DocumentExportProfilesFileName);
        var current = LoadDocumentExportProfiles();
        if (!DocumentExportProfiles.SameCatalogue(current, original))
            throw new IOException("Saved export profiles changed. Reopen document export to see the latest version.");
        if (File.Exists(currentPath))
            File.Copy(currentPath, currentPath + ".bak", true);
        Write(currentPath, updated);
    }
}
