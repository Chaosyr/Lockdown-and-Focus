using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Switches between stacked and left-to-right editing, preserving the active page and source.</summary>
    private void ToggleNotebookOrientation()
    {
        PersistNotebookLayout(notebookLayout with { SideBySide = !notebookLayout.SideBySide });
        ApplyNotebookPaneLayout();
    }

    /// <summary>Mirrors the sidebar without reparenting or recreating the hosted tool.</summary>
    private void ToggleNotebookDock()
    {
        if (closing) return;
        PersistNotebookLayout(notebookLayout with { DockLeft = !notebookLayout.DockLeft });
        ApplyNotebookDock();
        if (NotebookPanel.Visibility == Visibility.Visible) ResizeNotebook(notebookWidth);
    }

    /// <summary>Reorders the existing columns and mirrors divider instructions.</summary>
    private void ApplyNotebookDock()
    {
        WorkspaceContent.ColumnDefinitions.Clear();
        WorkspaceContent.ColumnDefinitions.Add(notebookLayout.DockLeft ? NotebookColumn : WorkspaceToolColumn);
        WorkspaceContent.ColumnDefinitions.Add(WorkspaceDividerColumn);
        WorkspaceContent.ColumnDefinitions.Add(notebookLayout.DockLeft ? WorkspaceToolColumn : NotebookColumn);
        Grid.SetColumn(NotebookPanel, notebookLayout.DockLeft ? 0 : 2);
        Grid.SetColumn(MainContentFrame, notebookLayout.DockLeft ? 2 : 0);
        NotebookPanel.Margin = notebookLayout.DockLeft ? new Thickness(4, 4, 0, 4) : new Thickness(0, 4, 4, 4);
        string instruction = notebookLayout.DockLeft ? "Drag right to widen or left to narrow." : "Drag left to widen or right to narrow.";
        NotebookSplitter.ToolTip = instruction + " Release to apply. Use Left or Right when focused.";
        System.Windows.Automation.AutomationProperties.SetHelpText(NotebookSplitter, instruction);
    }

    /// <summary>Positions a secondary view to the right or below the primary source.</summary>
    private void PositionNotebookSecondary(UIElement element, bool secondary)
    {
        Grid.SetRow(element, secondary && !notebookLayout.SideBySide ? 2 : 0);
        Grid.SetColumn(element, secondary && notebookLayout.SideBySide ? 3 : 0);
    }

    /// <summary>Applies independent remembered horizontal and vertical split proportions.</summary>
    private void ApplyNotebookSplitGeometry(bool split)
    {
        bool horizontal = split && notebookLayout.SideBySide;
        bool vertical = split && !notebookLayout.SideBySide;
        NotebookEditorRow.Height = new GridLength(vertical ? 1 - notebookLayout.PreviewRatio : 1, GridUnitType.Star);
        NotebookDividerRow.Height = vertical ? GridLength.Auto : new GridLength(0);
        NotebookPreviewRow.Height = new GridLength(vertical ? notebookLayout.PreviewRatio : 0, vertical ? GridUnitType.Star : GridUnitType.Pixel);
        NotebookEditorColumn.Width = new GridLength(horizontal ? 1 - notebookLayout.HorizontalRatio : 1, GridUnitType.Star);
        NotebookPaneDividerColumn.Width = horizontal ? GridLength.Auto : new GridLength(0);
        NotebookPreviewColumn.Width = new GridLength(horizontal ? notebookLayout.HorizontalRatio : 0, horizontal ? GridUnitType.Star : GridUnitType.Pixel);
        Grid.SetRow(NotebookPreviewSplitter, horizontal ? 0 : 1);
        Grid.SetColumn(NotebookPreviewSplitter, horizontal ? 2 : 0);
        NotebookPreviewSplitter.Width = horizontal ? 6 : double.NaN;
        NotebookPreviewSplitter.Height = horizontal ? double.NaN : 6;
        NotebookPreviewSplitter.HorizontalAlignment = HorizontalAlignment.Stretch;
        NotebookPreviewSplitter.VerticalAlignment = VerticalAlignment.Stretch;
        NotebookPreviewSplitter.ResizeDirection = horizontal ? GridResizeDirection.Columns : GridResizeDirection.Rows;
        PositionNotebookSecondary(NotebookPreview, true);
        PositionNotebookSecondary(NotebookSecondPanel, true);
    }

    /// <summary>Describes the target consistently with the chosen orientation.</summary>
    private string NotebookPaneLabel() => notebookLayout.SideBySide
        ? (secondNotebookTarget ? " (right pane)" : " (left pane)")
        : (secondNotebookTarget ? " (lower pane)" : " (upper pane)");
}
