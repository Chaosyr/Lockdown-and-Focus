using Lockdown_and_Focus.Planning;
using System.IO;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    /// <summary>Loads task-local break activity suggestion preferences without creating files.</summary>
    /// <param name="task">Configured task name.</param>
    /// <returns>Validated preferences, or defaults when absent.</returns>
    internal BreakSuggestionPreferences LoadBreakSuggestions(string task)
    {
        string path = TaskPath(task, "break-suggestions-v1");
        try
        {
            var preferences = JsonSerializer.Deserialize<BreakSuggestionPreferences>(File.ReadAllText(path));
            if (preferences is null || !preferences.IsValid)
                throw new FormatException("Invalid break suggestion preferences. Check the backup before editing.");
            return preferences;
        }
        catch (FileNotFoundException) { return BreakSuggestionPreferences.Default; }
        catch (DirectoryNotFoundException) { return BreakSuggestionPreferences.Default; }
    }

    /// <summary>Backs up the previous preferences, rejects stale edits and saves validated values atomically.</summary>
    /// <param name="task">Configured task name.</param>
    /// <param name="original">Snapshot loaded when editing began.</param>
    /// <param name="updated">Validated preferences to save.</param>
    internal void SaveBreakSuggestions(string task, BreakSuggestionPreferences original, BreakSuggestionPreferences updated)
    {
        if (original is null || !original.IsValid || updated is null || !updated.IsValid)
            throw new ArgumentException("Invalid break suggestion preferences.");
        var current = LoadBreakSuggestions(task);
        if (!SameBreakSuggestions(current, original))
            throw new IOException("Break suggestion preferences changed. Reopen break settings to see the latest version.");
        string path = TaskPath(task, "break-suggestions-v1");
        if (File.Exists(path))
            File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }

    /// <summary>Compares two valid break suggestion snapshots without depending on hidden-ID order.</summary>
    /// <param name="left">First valid snapshot.</param>
    /// <param name="right">Second valid snapshot.</param>
    /// <returns>True when all values and hidden sets match.</returns>
    internal static bool SameBreakSuggestions(BreakSuggestionPreferences left, BreakSuggestionPreferences right) =>
        left.Enabled == right.Enabled && left.CustomText == right.CustomText &&
        left.HiddenIds.OrderBy(id => id, StringComparer.Ordinal)
            .SequenceEqual(right.HiddenIds.OrderBy(id => id, StringComparer.Ordinal));
}
