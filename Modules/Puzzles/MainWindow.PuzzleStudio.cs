using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Puzzles;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Opens the optional puzzle studio from the command center without starting or ending a session.</summary>
    private void ShowPuzzleStudio()
    {
        ShowPuzzleStudio(PuzzleStudioTab.Collection);
    }

    /// <summary>Opens the puzzle studio on one section with task-local calibration persistence.</summary>
    /// <param name="tab">Initial studio section.</param>
    private void ShowPuzzleStudio(PuzzleStudioTab tab)
    {
        if (closing || activeTask is null) return;
        string taskName = activeTask.TaskName;
        PuzzleDifficultyEntry[] original;
        try
        {
            original = focusStore.LoadPuzzleCalibration(taskName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException or JsonException)
        {
            WorkspaceDialog.ShowReport(this, "Could not load puzzle calibration", exception.Message);
            return;
        }
        PuzzleDifficultyEntry[] baseline = original;
        Func<PuzzleDifficultyEntry[], string?> save = updated =>
        {
            try
            {
                focusStore.SavePuzzleCalibration(taskName, baseline, updated);
                baseline = updated.ToArray();
                return null;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or FormatException or JsonException)
            {
                return exception.Message;
            }
        };
        var studio = new PuzzleStudioWindow(taskName, original, save, tab)
        {
            Owner = this
        };
        WorkspaceDialog.Show(studio, this);
    }
}
