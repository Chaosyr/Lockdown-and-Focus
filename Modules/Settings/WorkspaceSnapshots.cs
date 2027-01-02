using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Session;

namespace Lockdown_and_Focus.Settings;

/// <summary>Presentation and tab metadata for one configured resource; never native handles or process IDs.</summary>
/// <param name="Name">Configured resource name.</param>
/// <param name="Target">Exact configured target.</param>
/// <param name="Pinned">Whether the resource was pinned.</param>
/// <param name="Hidden">Whether the resource was hidden from the toolbar.</param>
/// <param name="Group">Optional resource group.</param>
/// <param name="DisplayName">Optional presentation-only name.</param>
/// <param name="Width">Optional explicit toolbar width.</param>
internal sealed record WorkspaceSnapshotTab(string Name, string Target, bool Pinned, bool Hidden, string Group, string DisplayName, double? Width)
{
    /// <summary>Checks supported configured-target and presentation bounds without creating a view.</summary>
    internal bool IsValid => !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Target) &&
        Name.Length <= 1024 && Target.Length <= 65536 && Group is not null && DisplayName is not null &&
        (Width is null || double.IsFinite(Width.Value) && Width.Value >= RetainedWorkspaceTab.MinimumWidth && Width.Value <= RetainedWorkspaceTab.MaximumWidth) &&
        (RetainedWorkspaceTab.RestorableAddress(Target) ||
            (System.IO.Path.IsPathFullyQualified(Target) && System.IO.Path.GetExtension(Target).Equals(".exe", StringComparison.OrdinalIgnoreCase)));
}

/// <summary>Named task-local panel, presentation and configured-tab-group arrangement.</summary>
/// <param name="Name">Unique snapshot name.</param>
/// <param name="Tabs">Configured resource metadata in toolbar order.</param>
/// <param name="Compact">Whether compact presentation was active in the snapshot.</param>
/// <param name="NotebookVisible">Whether the notebook sidebar was visible.</param>
/// <param name="SplitNotebook">Whether the notebook was split across two panes.</param>
/// <param name="NotebookWidth">Notebook sidebar width.</param>
/// <param name="PreviewRatio">Vertical preview proportion.</param>
/// <param name="HorizontalRatio">Horizontal split proportion.</param>
/// <param name="NotebookDockLeft">Whether the notebook was docked left.</param>
/// <param name="SideBySide">Whether preview was side by side.</param>
/// <param name="PreviewMode">Whether live preview was enabled.</param>
/// <param name="SyncScroll">Whether synchronized notebook scrolling was enabled.</param>
/// <param name="Minimap">Whether the notebook minimap was enabled.</param>
internal sealed record WorkspaceSnapshot(string Name, WorkspaceSnapshotTab[] Tabs, bool Compact, bool NotebookVisible,
    bool SplitNotebook, double NotebookWidth, double PreviewRatio, double HorizontalRatio, bool NotebookDockLeft,
    bool SideBySide, bool PreviewMode, bool SyncScroll, bool Minimap)
{
    /// <summary>Checks names, finite arrangement bounds and configured tab metadata.</summary>
    internal bool IsValid => !string.IsNullOrWhiteSpace(Name) && Name.Length <= 1024 &&
        Tabs is not null && Tabs.Length <= 1024 && Tabs.All(tab => tab is not null && tab.IsValid) &&
        double.IsFinite(NotebookWidth) && NotebookWidth is >= 220 and <= 4096 &&
        double.IsFinite(PreviewRatio) && PreviewRatio is >= 0.15 and <= 0.85 &&
        double.IsFinite(HorizontalRatio) && HorizontalRatio is >= 0.15 and <= 0.85;
}

/// <summary>Selective restore sections; no section is applied unless explicitly checked.</summary>
/// <param name="TabsAndGroups">Restore configured tab order, visibility, pins, groups, names and widths.</param>
/// <param name="PanelArrangement">Restore notebook dock, width, split and preview proportions.</param>
/// <param name="Presentation">Restore compact view, notebook visibility and preview/scroll/minimap choices.</param>
internal sealed record WorkspaceSnapshotSelection(bool TabsAndGroups, bool PanelArrangement, bool Presentation)
{
    /// <summary>Whether at least one selective restore section is enabled.</summary>
    internal bool Any => TabsAndGroups || PanelArrangement || Presentation;
}

/// <summary>Pure capture, validation, preview and restore-help helpers for workspace snapshots.</summary>
internal static class WorkspaceSnapshots
{
    /// <summary>Validates snapshot arrays, unique names and every arrangement field.</summary>
    /// <param name="snapshots">Candidate saved snapshots.</param>
    /// <returns>True when every snapshot is valid and names are unique ignoring case.</returns>
    internal static bool Valid(IReadOnlyList<WorkspaceSnapshot>? snapshots) => snapshots is not null &&
        snapshots.All(item => item is not null && item.IsValid) &&
        snapshots.Select(item => item.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == snapshots.Count;

    /// <summary>Captures configured tab metadata in current order without storing handles or open temporary views.</summary>
    /// <param name="name">Snapshot name.</param>
    /// <param name="configuredTabs">Current configured tab descriptors in toolbar order.</param>
    /// <param name="compact">Current compact presentation.</param>
    /// <param name="notebookVisible">Current notebook visibility.</param>
    /// <param name="splitNotebook">Current split state.</param>
    /// <param name="notebookWidth">Current notebook width.</param>
    /// <param name="notebookLayout">Current notebook layout preferences.</param>
    /// <param name="previewMode">Current live preview choice.</param>
    /// <param name="minimap">Current minimap choice.</param>
    /// <returns>Validated snapshot; throws when name or bounds are invalid.</returns>
    internal static WorkspaceSnapshot Capture(string name, IEnumerable<RetainedWorkspaceTab> configuredTabs, bool compact,
        bool notebookVisible, bool splitNotebook, double notebookWidth, NotebookLayoutPreferences notebookLayout,
        bool previewMode, bool minimap)
    {
        string trimmed = (name ?? "").Trim();
        var tabs = configuredTabs.Where(tab => tab.Kind == "configured").Select(tab =>
            new WorkspaceSnapshotTab(tab.Name, tab.Target, tab.Pinned, tab.Hidden, tab.Group ?? "", tab.DisplayName ?? "", tab.Width)).ToArray();
        var snapshot = new WorkspaceSnapshot(trimmed, tabs, compact, notebookVisible, splitNotebook,
            Math.Clamp(notebookWidth, 220, 4096), notebookLayout.PreviewRatio, notebookLayout.HorizontalRatio,
            notebookLayout.DockLeft, notebookLayout.SideBySide, previewMode, notebookLayout.SyncScroll, minimap);
        if (!snapshot.IsValid) throw new ArgumentException("Enter a unique snapshot name and valid presentation values.");
        return snapshot;
    }

    /// <summary>Adds or replaces one snapshot by case-insensitive name.</summary>
    /// <param name="snapshots">Validated existing snapshots.</param>
    /// <param name="snapshot">Validated replacement snapshot.</param>
    /// <returns>Sorted saved snapshots.</returns>
    internal static WorkspaceSnapshot[] Upsert(IReadOnlyList<WorkspaceSnapshot> snapshots, WorkspaceSnapshot snapshot)
    {
        if (!Valid(snapshots) || snapshot is null || !snapshot.IsValid)
            throw new ArgumentException("Invalid workspace snapshot.");
        return snapshots.Where(item => !string.Equals(item.Name, snapshot.Name, StringComparison.OrdinalIgnoreCase))
            .Append(snapshot).OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <summary>Removes one snapshot by exact name after validation.</summary>
    /// <param name="snapshots">Validated existing snapshots.</param>
    /// <param name="name">Snapshot name to remove.</param>
    /// <returns>Remaining snapshots.</returns>
    internal static WorkspaceSnapshot[] Remove(IReadOnlyList<WorkspaceSnapshot> snapshots, string name)
    {
        if (!Valid(snapshots)) throw new ArgumentException("Invalid workspace snapshots.");
        return snapshots.Where(item => !string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    /// <summary>Compares two valid snapshot lists for stale-write checks.</summary>
    /// <param name="left">First list.</param>
    /// <param name="right">Second list.</param>
    /// <returns>True when names, order and every field match.</returns>
    internal static bool Same(IReadOnlyList<WorkspaceSnapshot> left, IReadOnlyList<WorkspaceSnapshot> right)
    {
        if (!Valid(left) || !Valid(right) || left.Count != right.Count) return false;
        for (int index = 0; index < left.Count; index++)
        {
            var a = left[index]; var b = right[index];
            if (!string.Equals(a.Name, b.Name, StringComparison.OrdinalIgnoreCase) || a.Compact != b.Compact ||
                a.NotebookVisible != b.NotebookVisible || a.SplitNotebook != b.SplitNotebook ||
                a.NotebookWidth != b.NotebookWidth || a.PreviewRatio != b.PreviewRatio || a.HorizontalRatio != b.HorizontalRatio ||
                a.NotebookDockLeft != b.NotebookDockLeft || a.SideBySide != b.SideBySide || a.PreviewMode != b.PreviewMode ||
                a.SyncScroll != b.SyncScroll || a.Minimap != b.Minimap || a.Tabs.Length != b.Tabs.Length) return false;
            for (int tab = 0; tab < a.Tabs.Length; tab++)
            {
                var x = a.Tabs[tab]; var y = b.Tabs[tab];
                if (x != y) return false;
            }
        }
        return true;
    }

    /// <summary>Readable preview of all saved parts with explicit counts and restore-selection wording.</summary>
    /// <param name="snapshot">Valid snapshot.</param>
    /// <param name="selection">Selected restore sections.</param>
    /// <returns>Multi-line local preview text.</returns>
    internal static string Preview(WorkspaceSnapshot snapshot, WorkspaceSnapshotSelection selection)
    {
        if (snapshot is null || !snapshot.IsValid) return "Invalid snapshot.";
        int groups = snapshot.Tabs.Select(tab => tab.Group).Where(group => !string.IsNullOrWhiteSpace(group)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        string tabs = snapshot.Tabs.Length + " configured tab(s), " + groups + " group(s), " +
            snapshot.Tabs.Count(tab => tab.Hidden) + " hidden, " + snapshot.Tabs.Count(tab => tab.Pinned) + " pinned";
        string restore = selection.Any
            ? "Restore selection: " + (selection.TabsAndGroups ? "tabs and groups; " : "") +
              (selection.PanelArrangement ? "panel arrangement; " : "") + (selection.Presentation ? "presentation; " : "")
            : "Restore selection: none chosen.";
        return "Snapshot: " + snapshot.Name + Environment.NewLine +
            "Tabs: " + tabs + Environment.NewLine +
            "Panel: " + (snapshot.NotebookVisible ? "notebook visible" : "notebook hidden") +
            (snapshot.SplitNotebook ? ", split panes" : ", single pane") + ", width " + snapshot.NotebookWidth.ToString("0") +
            ", preview " + (snapshot.PreviewRatio * 100).ToString("0") + "%" +
            (snapshot.NotebookDockLeft ? ", docked left" : ", docked right") + Environment.NewLine +
            "Presentation: " + (snapshot.Compact ? "compact" : "standard") + ", live preview " + (snapshot.PreviewMode ? "on" : "off") +
            ", sync scroll " + (snapshot.SyncScroll ? "on" : "off") + ", minimap " + (snapshot.Minimap ? "on" : "off") + Environment.NewLine +
            restore + Environment.NewLine +
            "No native handles or process IDs are stored. Restoring never launches or captures external applications; open a resource explicitly.";
    }

    /// <summary>Counts configured tabs that match a current descriptor by exact name and target.</summary>
    /// <param name="snapshot">Valid snapshot.</param>
    /// <param name="current">Current configured descriptors.</param>
    /// <returns>Matched count and skipped count.</returns>
    internal static (int Matched, int Skipped) MatchCount(WorkspaceSnapshot snapshot, IEnumerable<RetainedWorkspaceTab> current)
    {
        var currentList = current.Where(tab => tab.Kind == "configured").ToArray();
        int matched = snapshot.Tabs.Count(tab => currentList.Any(item =>
            item.Name == tab.Name && string.Equals(item.Target, tab.Target, StringComparison.OrdinalIgnoreCase)));
        return (matched, snapshot.Tabs.Length - matched);
    }
}
