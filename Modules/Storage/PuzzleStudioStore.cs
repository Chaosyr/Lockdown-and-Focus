using Lockdown_and_Focus.Puzzles;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads task-local per-family puzzle difficulty preferences without creating data.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated preferences, or an empty array when absent.</returns>
    internal PuzzleDifficultyEntry[] LoadPuzzleCalibration(string task)
    {
        string path = TaskPath(task, "puzzle-calibration-v1");
        try
        {
            var entries = JsonSerializer.Deserialize<PuzzleDifficultyEntry[]>(File.ReadAllText(path));
            if (entries is null || !PuzzleDifficultyCalibration.ValidPreferences(entries))
                throw new FormatException("Invalid puzzle calibration preferences. Check the backup before editing.");
            return entries;
        }
        catch (FileNotFoundException) { return Array.Empty<PuzzleDifficultyEntry>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<PuzzleDifficultyEntry>(); }
    }

    /// <summary>Checks for intervening changes, backs up the prior preferences and atomically stores accepted values.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved preferences.</param>
    internal void SavePuzzleCalibration(string task, PuzzleDifficultyEntry[] original, PuzzleDifficultyEntry[] updated)
    {
        if (!PuzzleDifficultyCalibration.ValidPreferences(original) || !PuzzleDifficultyCalibration.ValidPreferences(updated))
            throw new ArgumentException("Invalid puzzle calibration preferences.");
        var current = LoadPuzzleCalibration(task);
        if (!PuzzleDifficultyCalibration.SamePreferences(current, original))
            throw new IOException("These puzzle calibration preferences changed. Reopen the puzzle studio to see the latest version.");
        string path = TaskPath(task, "puzzle-calibration-v1");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
