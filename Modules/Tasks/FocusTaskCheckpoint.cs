using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Session;

namespace Lockdown_and_Focus.Tasks;

/// <summary>Read-only projection of the saved task counters; does not load manuscript revisions.</summary>
/// <param name="Progress">Accepted numerical goal and next action.</param>
/// <param name="Steps">Accepted ordered checklist marks.</param>
internal sealed record TaskOverviewCheckpoint(FocusProgress Progress, FocusStep[] Steps)
{
    /// <summary>Validates the fields exposed by this projection, independently of the manuscript.</summary>
    internal bool IsValid => Progress is not null && Progress.Unit is not null && Progress.NextAction is not null &&
        Progress.Target >= 0 && Progress.Completed >= 0 &&
        (Progress.MinimumTarget is null || (Progress.MinimumTarget > 0 && Progress.MinimumTarget < Progress.Target)) &&
        Progress.CheckInMinutes is 0 or 15 or 25 or 45 or 60 &&
        Steps is not null && Steps.All(step => step is not null && !string.IsNullOrWhiteSpace(step.Text));
}

/// <summary>Current task content, independent of session history, clocks, breaks and reusable defaults.</summary>
/// <param name="Progress">Self-reported goal, count, objective and reminder preference.</param>
/// <param name="Steps">Ordered checklist including completion marks.</param>
/// <param name="Parked">Locally retained parking lot text.</param>
internal sealed record FocusTaskCheckpoint(FocusProgress Progress, FocusStep[] Steps, string Parked)
{
    /// <summary>Optional stopping point, retained with the task independently of history.</summary>
    public string DefinitionOfDone { get; init; } = "";

    /// <summary>Separate notebook content; null identifies older checkpoints with combined notes in Parked.</summary>
    public string? Notebook { get; init; }
    /// <summary>Additional work-note pages; older checkpoints default to no extra pages.</summary>
    public NotebookPage[] NotebookPages { get; init; } = Array.Empty<NotebookPage>();
    /// <summary>Previous saved page contents retained until explicitly cleared, independent of opt-in session history.</summary>
    public NotebookRevision[] NotebookRevisions { get; init; } = Array.Empty<NotebookRevision>();
    /// <summary>Head of immutable revision batches; older checkpoints contain inline revisions instead.</summary>
    public Guid? NotebookRevisionHead { get; init; }
    /// <summary>Explicit user-authored navigation anchors for notebook pages.</summary>
    public NotebookBookmark[] NotebookBookmarks { get; init; } = Array.Empty<NotebookBookmark>();
    /// <summary>Last explicitly selected notebook page.</summary>
    public Guid ActiveNotebookPage { get; init; }

    /// <summary>Restores independent note areas, preserving all legacy text verbatim as work notes.</summary>
    internal FocusCompanion RestoreContent(FocusCompanion current) => current with
    {
        Steps = Steps,
        DefinitionOfDone = DefinitionOfDone,
        Notebook = Notebook ?? Parked,
        NotebookPages = NotebookPages,
        Parked = Notebook is null ? "" : Parked
    };

    /// <summary>Validates persisted content without a WPF dependency.</summary>
    internal bool IsValid => Progress is not null && Progress.Unit is not null && Progress.NextAction is not null &&
        Progress.Target is >= 0 and <= int.MaxValue && Progress.Completed is >= 0 and <= int.MaxValue &&
        (Progress.MinimumTarget is null || (Progress.MinimumTarget > 0 && Progress.MinimumTarget < Progress.Target)) &&
        Progress.CheckInMinutes is 0 or 15 or 25 or 45 or 60 &&
        Steps is not null && Steps.All(step => step is not null && !string.IsNullOrWhiteSpace(step.Text)) &&
        Parked is not null &&
        NotebookWorkspace.ValidPages(NotebookPages) &&
        NotebookRevisions is not null &&
        NotebookRevisions.All(revision => revision is { IsValid: true }) &&
        NotebookBookmarks is not null && NotebookBookmarks.All(mark => mark is { IsValid: true } &&
            (mark.PageId == Guid.Empty || NotebookPages.Any(page => page.Id == mark.PageId))) &&
        (ActiveNotebookPage == Guid.Empty || NotebookPages.Any(page => page.Id == ActiveNotebookPage)) &&
        DefinitionOfDone is not null;
}
