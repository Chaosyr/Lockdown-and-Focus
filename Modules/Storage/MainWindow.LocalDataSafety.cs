using Lockdown_and_Focus.History;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Storage;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Most recent interruption marker or local restore notice shown in the status line.</summary>
    private string? localDataSafetyError;

    /// <summary>Opens local data safety from the Configuration Tasks menu without starting or restoring a session.</summary>
    private void ShowLocalDataSafety_Click(object sender, RoutedEventArgs e) => ShowLocalDataSafety();

    /// <summary>Opens the explicit recovery, backup/restore and storage window.</summary>
    /// <param name="openRecoveryTab">True when opened from a startup interruption notice.</param>
    private void ShowLocalDataSafety(bool openRecoveryTab = false)
    {
        if (closing) return;
        var dialog = new LocalDataSafetyWindow(configPath, focusStore, () => tasks, ReloadAfterLocalDataRestore,
            OpenTaskHistoryFromSafety, openRecoveryTab);
        WorkspaceDialog.Show(dialog, this);
        if (!closing && localDataSafetyError is not null)
            Status.Text = localDataSafetyError;
    }

    /// <summary>Reloads validated task definitions after a confirmed restore without disturbing an active session.</summary>
    private void ReloadAfterLocalDataRestore()
    {
        ReloadTasks();
        if (activeTask is null || MainContentFrame.Content is Choose_A_Task)
            ShowSelector();
        else
            Status.Text = "Local backup restored and task definitions reloaded. The active session and open tools were not restarted.";
    }

    /// <summary>Opens the existing task history window from local data safety with the safety dialog as owner.</summary>
    /// <param name="owner">Active local data safety dialog.</param>
    private void OpenTaskHistoryFromSafety(Window owner)
    {
        SaveHistoryCheckpoint();
        var dialog = new FocusHistoryWindow(focusStore, () => Snapshot(FocusSessionRecord.InProgress), () => historyError,
            StopHistoryRecording);
        WorkspaceDialog.Show(dialog, owner);
        RefreshSessionIndicators();
    }

    /// <summary>Writes the active-session interruption marker; failure is reported without blocking the session.</summary>
    private void SaveInterruptedRecoveryMarker()
    {
        if (activeTask is null || focusSessionId == Guid.Empty || focusSessionStarted == default) return;
        try
        {
            focusStore.SaveInterruptedSession(activeTask.TaskName, focusSessionId, focusSessionStarted);
            localDataSafetyError = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            localDataSafetyError = "Could not write the interruption recovery marker: " + exception.Message;
        }
    }

    /// <summary>Clears only the interruption marker on explicit end, normal close or Windows session ending.</summary>
    private void ClearInterruptedRecoveryMarker()
    {
        try
        {
            focusStore.ClearInterruptedSession();
            localDataSafetyError = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            localDataSafetyError = "Could not clear the interruption recovery marker: " + exception.Message;
        }
    }

    /// <summary>Checks for a prior interruption marker on startup and opens its explicit read-only notice when present.</summary>
    private void CheckInterruptedRecovery()
    {
        if (closing) return;
        InterruptedSessionMarker? marker;
        try
        {
            marker = focusStore.LoadInterruptedSession();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException or JsonException)
        {
            Status.Text = "Previous interruption notice could not be read: " + exception.Message + " No task session was started.";
            return;
        }
        if (marker is null) return;
        Status.Text = "Previous session did not close normally. Review the recovery notice before starting a task.";
        ShowLocalDataSafety(true);
    }
}
