using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Settings;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Opens task-local named workspace snapshots with preview, save, delete and selective restore.</summary>
    private void ShowWorkspaceSnapshots()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        WorkspaceSnapshot[] saved;
        try { saved = focusStore.LoadWorkspaceSnapshots(task); }
        catch (Exception exception)
        {
            Status.Text = "Could not load workspace snapshots: " + exception.Message;
            return;
        }
        var dialog = WriterDialog("Workspace snapshots",
            "Save named arrangements of panel layout, presentation and configured tab groups for this task. Preview each saved snapshot, choose only the parts to restore, and keep all resources closed until you explicitly open them. No native handles or process IDs are stored.",
            out var panel, 780);
        var nameLabel = new Label { Content = "New snapshot name", Padding = new Thickness(0, 0, 0, 4) };
        var nameBox = new TextBox { Margin = new Thickness(0, 0, 0, 6) };
        nameLabel.Target = nameBox;
        AutomationProperties.SetName(nameBox, "New snapshot name");
        AutomationProperties.SetHelpText(nameBox, "Name this task-local arrangement. Names are unique ignoring case and never start a session or launch a resource.");
        var list = new ListBox { ItemsSource = saved, DisplayMemberPath = nameof(WorkspaceSnapshot.Name), Height = 130, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(list, "Saved workspace snapshots");
        AutomationProperties.SetHelpText(list, "Select a snapshot to preview its tabs, panel arrangement and presentation before restoring any part.");
        panel.Children.Add(new Label { Content = "Saved snapshots", Target = list });
        panel.Children.Add(list);
        var tabsCheck = new CheckBox { Content = "Restore configured tabs and groups (order, visibility, pins, names, widths)", IsChecked = true, Margin = new Thickness(0, 0, 0, 4) };
        var panelCheck = new CheckBox { Content = "Restore panel arrangement (notebook dock, width, split, preview ratio)", IsChecked = true, Margin = new Thickness(0, 0, 0, 4) };
        var presentationCheck = new CheckBox { Content = "Restore presentation (compact view, notebook visibility, preview, scroll and minimap)", IsChecked = true, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(tabsCheck, "Restore tabs and groups only when selected");
        AutomationProperties.SetName(panelCheck, "Restore panel arrangement only when selected");
        AutomationProperties.SetName(presentationCheck, "Restore presentation only when selected");
        panel.Children.Add(tabsCheck); panel.Children.Add(panelCheck); panel.Children.Add(presentationCheck);
        var preview = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(preview, "Selected snapshot preview");
        AutomationProperties.SetLiveSetting(preview, AutomationLiveSetting.Polite);
        panel.Children.Add(preview);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(feedback, "Workspace snapshot status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        var saveRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        WorkspacePicker.Action(saveRow, "Save current as snapshot", "Save", () =>
        {
            string name = nameBox.Text.Trim();
            if (name.Length == 0) { feedback.Text = "Enter a snapshot name before saving."; nameBox.Focus(); return; }
            if (saved.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                feedback.Text = "A snapshot with this name already exists. Choose another name or delete the old snapshot first.";
                nameBox.Focus(); nameBox.SelectAll(); return;
            }
            try
            {
                var configured = WhitelistIcons.Children.OfType<Button>()
                    .Where(button => retainedTabs.TryGetValue(button, out var descriptor) && descriptor.Configured)
                    .Select(button => retainedTabs[button]).ToArray();
                var snapshot = WorkspaceSnapshots.Capture(name, configured, compactView, NotebookPanel.Visibility == Visibility.Visible,
                    splitNotebook, notebookWidth, notebookLayout, NotebookPreviewMode.IsChecked == true, NotebookMinimapToggle.IsChecked == true);
                var updated = WorkspaceSnapshots.Upsert(saved, snapshot);
                focusStore.SaveWorkspaceSnapshots(task, saved, updated);
                saved = updated;
                list.ItemsSource = saved;
                list.SelectedItem = saved.First(item => item.Name == snapshot.Name);
                nameBox.Clear();
                feedback.Text = "Saved snapshot '" + snapshot.Name + "' with " + snapshot.Tabs.Length + " configured resource(s).";
                UpdatePreview();
            }
            catch (Exception exception)
            {
                feedback.Text = "Could not save snapshot: " + exception.Message;
            }
        });
        panel.Children.Add(nameLabel);
        panel.Children.Add(nameBox);
        panel.Children.Add(saveRow);
        void ReloadList(string? selectName)
        {
            list.ItemsSource = null; list.ItemsSource = saved;
            if (selectName is not null) list.SelectedItem = saved.FirstOrDefault(item => string.Equals(item.Name, selectName, StringComparison.OrdinalIgnoreCase));
            UpdatePreview();
        }
        void UpdatePreview()
        {
            if (list.SelectedItem is not WorkspaceSnapshot selected)
            {
                preview.Text = saved.Length == 0 ? "No snapshots saved for this task yet. Save the current arrangement above." : "Select a snapshot to preview it.";
                return;
            }
            var selection = new WorkspaceSnapshotSelection(tabsCheck.IsChecked == true, panelCheck.IsChecked == true, presentationCheck.IsChecked == true);
            var configuration = retainedTabs.Values.Where(item => item.Configured);
            var match = WorkspaceSnapshots.MatchCount(selected, configuration);
            preview.Text = WorkspaceSnapshots.Preview(selected, selection) + Environment.NewLine +
                "Current task matches " + match.Matched + " of " + selected.Tabs.Length + " saved configured tab(s)" +
                (match.Skipped > 0 ? "; " + match.Skipped + " unavailable tab(s) will be skipped." : ".");
        }
        list.SelectionChanged += (_, _) => UpdatePreview();
        tabsCheck.Checked += (_, _) => UpdatePreview(); tabsCheck.Unchecked += (_, _) => UpdatePreview();
        panelCheck.Checked += (_, _) => UpdatePreview(); panelCheck.Unchecked += (_, _) => UpdatePreview();
        presentationCheck.Checked += (_, _) => UpdatePreview(); presentationCheck.Unchecked += (_, _) => UpdatePreview();
        WorkspacePicker.Action(actions, "Delete selected snapshot", "Close", () =>
        {
            if (list.SelectedItem is not WorkspaceSnapshot selected) { feedback.Text = "Select a snapshot to delete."; return; }
            if (!FocusDialog.Confirm(this, "Delete saved snapshot '" + selected.Name + "'? Current workspace, tabs and notes are not changed.", "Delete snapshot")) return;
            try
            {
                var updated = WorkspaceSnapshots.Remove(saved, selected.Name);
                focusStore.SaveWorkspaceSnapshots(task, saved, updated);
                saved = updated;
                ReloadList(null);
                feedback.Text = "Deleted snapshot '" + selected.Name + "'. Current workspace is unchanged.";
            }
            catch (Exception exception) { feedback.Text = "Could not delete snapshot: " + exception.Message; }
        });
        WorkspacePicker.Action(actions, "Restore selected", "Undo", () =>
        {
            if (list.SelectedItem is not WorkspaceSnapshot selected) { feedback.Text = "Select a snapshot to restore."; return; }
            var selection = new WorkspaceSnapshotSelection(tabsCheck.IsChecked == true, panelCheck.IsChecked == true, presentationCheck.IsChecked == true);
            if (!selection.Any) { feedback.Text = "Choose at least one part to restore: tabs and groups, panel arrangement or presentation."; return; }
            if (!FocusDialog.Confirm(this, "Restore selected parts of snapshot '" + selected.Name + "'? " +
                "Only checked sections change. No resource opens, no notes are edited and no native application is launched or captured.", "Restore workspace snapshot")) return;
            if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase)) return;
            string result = ApplyWorkspaceSnapshot(selected, selection);
            UpdatePreview();
            feedback.Text = result;
            Status.Text = result;
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Loaded += (_, _) => { if (saved.Length > 0) list.SelectedIndex = 0; UpdatePreview(); nameBox.Focus(); };
        UpdatePreview();
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Applies only explicitly selected snapshot sections after confirming the session is unchanged.</summary>
    /// <param name="snapshot">Selected validated snapshot.</param>
    /// <param name="selection">Checked restore sections.</param>
    /// <returns>Visible completion summary including any skipped unavailable panel action.</returns>
    private string ApplyWorkspaceSnapshot(WorkspaceSnapshot snapshot, WorkspaceSnapshotSelection selection)
    {
        var notes = new List<string>();
        if (selection.TabsAndGroups) notes.Add(ApplySnapshotTabs(snapshot));
        if (selection.PanelArrangement) notes.Add(ApplySnapshotPanel(snapshot));
        if (selection.Presentation)
        {
            compactView = snapshot.Compact;
            NotebookPreviewMode.IsChecked = snapshot.PreviewMode;
            NotebookSyncToggle.IsChecked = snapshot.SyncScroll;
            NotebookMinimapToggle.IsChecked = snapshot.Minimap;
            PersistNotebookLayout(notebookLayout with { SyncScroll = snapshot.SyncScroll });
            ApplyCompactLayout();
            ApplyNotebookPaneLayout();
            ScheduleNotebookMinimapRefresh();
            notes.Add("presentation restored");
        }
        RefreshSessionIndicators();
        return "Restored '" + snapshot.Name + "': " + string.Join("; ", notes) + ". Resources were not opened or launched.";
    }

    /// <summary>Restores configured tab order and presentation metadata without opening or closing any view.</summary>
    /// <param name="snapshot">Selected snapshot.</param>
    /// <returns>Count summary.</returns>
    private string ApplySnapshotTabs(WorkspaceSnapshot snapshot)
    {
        var currentButtons = WhitelistIcons.Children.OfType<Button>().Where(retainedTabs.ContainsKey).ToArray();
        var configured = currentButtons.Where(button => retainedTabs[button].Configured).ToArray();
        var desired = new List<Button>();
        int skipped = 0;
        foreach (var savedTab in snapshot.Tabs)
        {
            var button = configured.FirstOrDefault(candidate =>
            {
                var descriptor = retainedTabs[candidate];
                return descriptor.Name == savedTab.Name && string.Equals(descriptor.Target, savedTab.Target, StringComparison.OrdinalIgnoreCase);
            });
            if (button is null) { skipped++; continue; }
            var descriptor = retainedTabs[button];
            retainedTabs[button] = descriptor with
            {
                Pinned = savedTab.Pinned, Hidden = savedTab.Hidden, Group = savedTab.Group ?? "", DisplayName = savedTab.DisplayName ?? "", Width = savedTab.Width
            };
            UpdateToolName(button, descriptor.Name);
            RefreshToolGroup(button);
            ApplyTabWidth(button, savedTab.Width);
            ApplyToolVisibility(button);
            if (!desired.Contains(button)) desired.Add(button);
        }
        foreach (var button in configured)
            if (!desired.Contains(button)) desired.Add(button);
        for (int index = 0; index < desired.Count; index++)
        {
            var now = WhitelistIcons.Children.OfType<Button>().ToArray();
            int at = Array.IndexOf(now, desired[index]);
            if (at >= 0 && at != index) toolbarOrder.Move(desired[index], index);
        }
        RefreshPinnedResources();
        RefreshTabManagerButton();
        refreshLandingResources?.Invoke();
        SaveRetainedTabs();
        return "restored " + desired.Count + " configured tab(s)" + (skipped > 0 ? " and skipped " + skipped + " unavailable tab(s)" : "");
    }

    /// <summary>Restores notebook panel arrangement only when the current view can host the notebook.</summary>
    /// <param name="snapshot">Selected snapshot.</param>
    /// <returns>Count summary, including an honest skip when no resource view is active.</returns>
    private string ApplySnapshotPanel(WorkspaceSnapshot snapshot)
    {
        bool canHost = NotebookAvailable(MainContentFrame.Content);
        if (snapshot.NotebookVisible && !canHost)
            return "panel arrangement skipped because no active resource view can host the notebook";
        notebookWidth = snapshot.NotebookWidth;
        PersistNotebookLayout(notebookLayout with
        {
            Width = snapshot.NotebookWidth, PreviewRatio = snapshot.PreviewRatio, HorizontalRatio = snapshot.HorizontalRatio,
            DockLeft = snapshot.NotebookDockLeft, SideBySide = snapshot.SideBySide
        });
        ApplyNotebookDock();
        if (snapshot.NotebookVisible) OpenNotebook();
        else if (NotebookPanel.Visibility == Visibility.Visible) HideNotebook();
        splitNotebook = snapshot.SplitNotebook && NotebookWorkspace.Pages(companion).Length >= 2;
        ResizeNotebook(notebookWidth);
        ApplyNotebookPaneLayout();
        return "panel arrangement restored";
    }
}
