using Lockdown_and_Focus.Planning;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads the local weekly planning board without creating a file when absent.</summary>
    /// <returns>Validated assignments in saved order, or an empty board.</returns>
    internal WeeklyAssignment[] LoadWeeklyPlanning()
    {
        string path = Path.Combine(DirectoryPath, "weekly-planning-v1.json");
        try
        {
            var values = JsonSerializer.Deserialize<WeeklyAssignment[]>(File.ReadAllText(path));
            if (values is null || !WeeklyPlanning.ValidBoard(values))
                throw new FormatException("Invalid weekly planning board. Check the backup before editing.");
            return values;
        }
        catch (FileNotFoundException) { return Array.Empty<WeeklyAssignment>(); }
        catch (DirectoryNotFoundException) { return Array.Empty<WeeklyAssignment>(); }
    }

    /// <summary>Checks for intervening changes, backs up the prior board and atomically saves validated assignments.</summary>
    /// <param name="original">Board snapshot when editing started.</param>
    /// <param name="updated">Explicitly saved board in user-chosen order.</param>
    internal void SaveWeeklyPlanning(WeeklyAssignment[] original, WeeklyAssignment[] updated)
    {
        if (!WeeklyPlanning.ValidBoard(original) || !WeeklyPlanning.ValidBoard(updated))
            throw new ArgumentException("Invalid weekly planning board.");
        var current = LoadWeeklyPlanning();
        if (!WeeklyPlanning.SameBoard(current, original))
            throw new IOException("This weekly planning board changed. Reopen it to see the latest version.");
        string path = Path.Combine(DirectoryPath, "weekly-planning-v1.json");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }
}
