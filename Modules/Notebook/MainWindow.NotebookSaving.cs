using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Tasks;
using System.Diagnostics;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Accepted immutable snapshot captured on the dispatcher, without passing controls to the worker.</summary>
    private sealed record CheckpointSnapshot(string TaskName, Guid SessionId, long Generation, FocusTaskCheckpoint Content,
        NotebookPage[] PreviousPages, NotebookPage[] Pages, bool ClearRevisions);

    private sealed record CheckpointResult(CheckpointSnapshot Snapshot, NotebookRevision[] Revisions, string? Error, string? Warning, TimeSpan Duration);
    /// <summary>Only the originating session and exact generation may display this acknowledgment.</summary>
    private (Guid Session, long Generation, DateTimeOffset At)? notebookAcknowledgment;
    private Task<CheckpointResult>? pendingCheckpointWrite;

    /// <summary>Marks an accepted edit and schedules one debounced write.</summary>
    private void MarkNotebookEdited()
    {
        notebookEditGeneration++;
        taskCheckpointPending = true;
        UpdateNotebookStatus();
        notebookSaveTimer.Stop();
        notebookSaveTimer.Start();
    }

    /// <summary>Copies immutable source strings and replacement-only collections, never WPF controls.</summary>
    private CheckpointSnapshot CaptureCheckpoint(bool clearRevisions = false) => new(activeTask!.TaskName, focusSessionId, notebookEditGeneration,
        new FocusTaskCheckpoint(progress, companion.Steps, companion.Parked)
        {
            DefinitionOfDone = companion.DefinitionOfDone,
            Notebook = companion.Notebook,
            NotebookPages = companion.NotebookPages,
            NotebookRevisions = clearRevisions ? Array.Empty<NotebookRevision>() : notebookRevisions,
            NotebookBookmarks = notebookBookmarks,
            ActiveNotebookPage = notebookPageId
        }, lastSavedNotebookPages, NotebookWorkspace.Pages(companion), clearRevisions);

    /// <summary>Writes the snapshot on a worker without dispatcher dependencies.</summary>
    private CheckpointResult WriteCheckpoint(CheckpointSnapshot snapshot)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            var revisions = NotebookWorkspace.Capture(snapshot.PreviousPages, snapshot.Pages, snapshot.Content.NotebookRevisions, DateTimeOffset.Now);
            string? warning = focusStore.SaveTaskCheckpoint(snapshot.TaskName, snapshot.Content with { NotebookRevisions = revisions }, snapshot.ClearRevisions);
            return new CheckpointResult(snapshot, revisions, null, warning, watch.Elapsed);
        }
        catch (Exception exception)
        {
            return new CheckpointResult(snapshot, snapshot.Content.NotebookRevisions, "Could not save task checkpoint: " + exception.Message, null, watch.Elapsed);
        }
    }

    /// <summary>Starts one automatic or manual write, coalescing newer edits behind the current snapshot.</summary>
    private void BeginNotebookAutosave(bool force = false)
    {
        notebookSaveTimer.Stop();
        if (closing || activeTask is null || (!force && !taskCheckpointPending) || pendingCheckpointWrite is not null)
            return;
        taskCheckpointPending = true;
        var snapshot = CaptureCheckpoint();
        var write = Task.Run(() => WriteCheckpoint(snapshot));
        pendingCheckpointWrite = write;
        UpdateNotebookStatus();
        _ = write.ContinueWith(_ =>
        {
            if (!Dispatcher.HasShutdownStarted)
                Dispatcher.BeginInvoke(new Action(() => CompletePendingCheckpoint(write)), DispatcherPriority.Normal);
        }, TaskScheduler.Default);
    }

    /// <summary>Acknowledges a write once, on the dispatcher and for the originating session only.</summary>
    private void CompletePendingCheckpoint(Task<CheckpointResult> write)
    {
        if (!ReferenceEquals(write, pendingCheckpointWrite))
            return;
        var result = write.GetAwaiter().GetResult();
        pendingCheckpointWrite = null;
        AcceptCheckpointResult(result);
        if (!closing && taskCheckpointPending && result.Error is null)
        {
            notebookSaveTimer.Stop();
            notebookSaveTimer.Start();
        }
    }

    /// <summary>Advances recovery baselines only after commit; newer edits remain pending.</summary>
    private void AcceptCheckpointResult(CheckpointResult result)
    {
        if (activeTask is null || focusSessionId != result.Snapshot.SessionId)
            return;
        if (result.Error is not null)
        {
            taskCheckpointPending = true;
            taskCheckpointError = result.Error;
            Status.Text = result.Error;
            AnnounceStatus(StatusAnnouncementKind.Error, "Local save failed. See notebook status for details.");
        }
        else
        {
            lastSavedNotebookPages = result.Snapshot.Pages;
            notebookRevisions = result.Revisions;
            taskCheckpointPending = notebookEditGeneration != result.Snapshot.Generation ||
                !result.Snapshot.Pages.SequenceEqual(NotebookWorkspace.Pages(companion)) ||
                result.Snapshot.Content.Parked != companion.Parked;
            if (!taskCheckpointPending)
                notebookAcknowledgment = (focusSessionId, notebookEditGeneration, DateTimeOffset.Now);
            if (taskCheckpointError is not null)
                Status.Text = "Task checkpoint saved locally.";
            taskCheckpointError = null;
            if (result.Warning is not null)
                Status.Text = result.Warning;
            if (result.Warning is not null)
                AnnounceStatus(StatusAnnouncementKind.Error, "Saved locally with a warning. See notebook status.");
            else if (!taskCheckpointPending)
                AnnounceStatus(StatusAnnouncementKind.SavedState, "Saved locally.");
            Debug.WriteLine($"Notebook checkpoint disk write: {result.Duration.TotalMilliseconds:N0} ms");
        }
        UpdateNotebookStatus();
    }

    /// <summary>Preserves write ordering for explicit operations, revision restore and existing task teardown.</summary>
    private void SaveTaskCheckpoint(bool clearRevisions = false)
    {
        notebookSaveTimer.Stop();
        if (activeTask is null)
            return;
        if (pendingCheckpointWrite is { } write)
            CompletePendingCheckpoint(write);
        notebookSaveTimer.Stop();
        taskCheckpointPending = true;
        AcceptCheckpointResult(WriteCheckpoint(CaptureCheckpoint(clearRevisions)));
    }
}
