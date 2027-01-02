using Lockdown_and_Focus.Research;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads only explicitly saved task-local concept boards without creating files or reading other tasks.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated saved board, or an empty valid board when not yet created.</returns>
    internal ConceptBoardData LoadConceptBoard(string task)
    {
        string path = TaskPath(task, "concept-board-v1");
        try
        {
            ConceptBoardData? board = JsonSerializer.Deserialize<ConceptBoardData>(File.ReadAllText(path));
            if (!ConceptBoard.ValidBoard(board))
                throw new FormatException("Invalid saved concept board. Check the backup before editing.");
            return board!;
        }
        catch (FileNotFoundException) { return ConceptBoard.Empty; }
        catch (DirectoryNotFoundException) { return ConceptBoard.Empty; }
    }

    /// <summary>Backs up the prior task-local board, rejects intervening changes and writes the reviewed board.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Board shown when editing opened.</param>
    /// <param name="updated">Reviewed board draft to save.</param>
    internal void SaveConceptBoard(string task, ConceptBoardData original, ConceptBoardData updated)
    {
        if (!ConceptBoard.ValidBoard(original) || !ConceptBoard.ValidBoard(updated))
            throw new ArgumentException("Invalid concept board draft.");
        string path = TaskPath(task, "concept-board-v1");
        ConceptBoardData current = LoadConceptBoard(task);
        if (!ConceptBoard.SameBoard(current, original))
            throw new IOException("Saved concept board changed. Reopen the concept board to see the latest version.");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
