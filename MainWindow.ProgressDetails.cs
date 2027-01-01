using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

/// <summary>Section of the optional task progress details dialog.</summary>
internal enum ProgressDetailsSection
{
    Subtasks,
    Corrections,
    Milestones
}

public partial class MainWindow
{
    /// <summary>Optional parent choice used for nested subtask editing.</summary>
    private sealed record SubtaskParentChoice(Guid? Id, string Label)
    {
        /// <summary>Visible option label.</summary>
        public override string ToString() => Label;
    }

    /// <summary>Optional notebook page choice preserving a saved title when a page is unavailable.</summary>
    private sealed record MilestonePageChoice(Guid? Id, string Title, string Label)
    {
        /// <summary>Visible option label.</summary>
        public override string ToString() => Label;
    }

    /// <summary>Opens optional subtasks/dependencies, correction ledger and milestone notes for the active task.</summary>
    /// <param name="section">Initially selected section.</param>
    private void ShowProgressDetails(ProgressDetailsSection section = ProgressDetailsSection.Subtasks)
    {
        if (activeTask is null || closing)
            return;
        if (taskCheckpointPending)
            SaveTaskCheckpoint();
        string taskName = activeTask.TaskName;
        Guid capturedSession = focusSessionId;
        ProgressDetails original;
        try
        {
            original = focusStore.LoadProgressDetails(taskName);
        }
        catch (Exception error)
        {
            WorkspaceDialog.ShowReport(this, "Could not load progress details", error.Message);
            return;
        }
        ProgressDetails draft = original;
        FocusProgress originalProgress = progress;
        FocusProgress draftProgress = progress;
        FocusStep[] checklist = companion.Steps.ToArray();
        NotebookPage[] notebookPages = NotebookWorkspace.Pages(companion).ToArray();
        var dialog = new Window
        {
            Title = "Progress details", Width = 780, MinWidth = 340, Height = 700, MinHeight = 420,
            MaxHeight = SystemParameters.WorkArea.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };
        var tabs = WorkspaceDesign.Navigation();
        AutomationProperties.SetName(tabs, "Progress detail sections");
        var footer = new StackPanel();
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(status, "Progress details feedback");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        footer.Children.Add(status);
        var actions = WorkspaceDialog.Actions();
        footer.Children.Add(actions);
        var save = WorkspacePicker.ActionButton(actions, "Save details", "Save");
        AutomationProperties.SetHelpText(save, "Save these progress details and any recorded correction to the active task checkpoint. Cancel discards all draft changes.");
        save.Click += (_, _) =>
        {
            if (!draft.IsValid)
            {
                status.Text = draft.RetainCorrectionLedger || draft.Corrections.Length == 0
                    ? "Fix the invalid progress details before saving."
                    : "Turn on the correction ledger preference or delete all correction entries before saving.";
                return;
            }
            try
            {
                focusStore.SaveProgressDetails(taskName, original, draft);
            }
            catch (Exception error)
            {
                status.Text = "Could not save progress details: " + error.Message;
                return;
            }
            dialog.DialogResult = true;
        };
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;

        // Subtasks and dependencies section.
        var subtasksPanel = new StackPanel();
        subtasksPanel.Children.Add(WorkspaceDialog.Heading("Subtasks and dependencies", "Check"));
        subtasksPanel.Children.Add(new TextBlock
        {
            Text = "Optional nested steps attach to an original checklist step by position and text. The original checklist text, order and ticks are never edited here. Prerequisites are labels only; you may work out of order, and progress never blocks breaks or leaving.",
            TextWrapping = TextWrapping.Wrap
        });
        var checklistNote = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        AutomationProperties.SetName(checklistNote, "Original checklist and subtask count");
        subtasksPanel.Children.Add(checklistNote);
        var compactFlat = new CheckBox
        {
            Content = "Compact flat view", Margin = new Thickness(0, 8, 0, 0),
            ToolTip = "Show all subtasks in one indented flat list instead of expandable checklist groups."
        };
        AutomationProperties.SetName(compactFlat, "Compact flat subtask view");
        AutomationProperties.SetHelpText(compactFlat, "Switch between expandable checklist groups and a compact flat list of all subtasks. This changes presentation only, not saved data.");
        subtasksPanel.Children.Add(compactFlat);
        var subtaskTree = new StackPanel { Margin = new Thickness(0, 6, 0, 8) };
        subtasksPanel.Children.Add(new ScrollViewer
        {
            Content = subtaskTree, MaxHeight = 240, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        });
        var subtaskAnchorDescription = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        subtasksPanel.Children.Add(subtaskAnchorDescription);
        var anchorChoices = checklist.Select((step, index) => $"{index + 1}. {step.Text}").ToArray();
        var anchorCombo = new ComboBox { ItemsSource = anchorChoices, SelectedIndex = checklist.Length > 0 ? 0 : -1, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(anchorCombo, "Original checklist step for a new subtask");
        AutomationProperties.SetHelpText(anchorCombo, "Choose the original checklist step this new subtask belongs to. The original checklist itself is never changed.");
        subtasksPanel.Children.Add(new Label { Content = "Original checklist step (for a new subtask)", Target = anchorCombo });
        subtasksPanel.Children.Add(anchorCombo);
        var parentCombo = new ComboBox { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(parentCombo, "Optional parent subtask");
        AutomationProperties.SetHelpText(parentCombo, "Choose None for a direct child of the checklist step, or an existing subtask from the same step to nest under it.");
        subtasksPanel.Children.Add(new Label { Content = "Parent subtask · optional nesting", Target = parentCombo });
        subtasksPanel.Children.Add(parentCombo);
        var subtaskText = new TextBox
        {
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 40, MaxHeight = 100,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(subtaskText, "Subtask description");
        AutomationProperties.SetHelpText(subtaskText, "Required description for the subtask. Editing this additional detail never changes original checklist text.");
        subtasksPanel.Children.Add(new Label { Content = "Subtask description", Target = subtaskText });
        subtasksPanel.Children.Add(subtaskText);
        var subtaskCompleted = new CheckBox
        {
            Content = "Completed (self-reported; prerequisites never block)", IsEnabled = false,
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(subtaskCompleted, "Completed draft subtask");
        AutomationProperties.SetHelpText(subtaskCompleted, "Self-reported completion for the selected subtask. Prerequisites are labels only and never prevent checking this step or leaving.");
        subtasksPanel.Children.Add(subtaskCompleted);
        subtasksPanel.Children.Add(new Label { Content = "Prerequisites · optional labels only", Target = null });
        var prerequisitePanel = new StackPanel();
        subtasksPanel.Children.Add(new ScrollViewer
        {
            Content = prerequisitePanel, MaxHeight = 105, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(0, 2, 0, 6)
        });
        var subtaskEdits = new WrapPanel();
        subtasksPanel.Children.Add(subtaskEdits);
        var addSubtask = WorkspacePicker.ActionButton(subtaskEdits, "Add subtask", "Add");
        var updateSubtask = WorkspacePicker.ActionButton(subtaskEdits, "Update selected", "Edit");
        var removeSubtask = WorkspacePicker.ActionButton(subtaskEdits, "Remove selected", "Close");
        var clearSubtask = WorkspacePicker.ActionButton(subtaskEdits, "Clear editor", "Undo");
        Guid editingSubtaskId = Guid.Empty;
        bool syncingSubtasks = false;

        string AnchorLabel(int index, string snapshot)
        {
            bool available = index >= 0 && index < checklist.Length &&
                string.Equals(checklist[index].Text ?? "", snapshot, StringComparison.Ordinal);
            return available ? $"{index + 1}. {checklist[index].Text}" : $"step {index + 1}: {snapshot} (changed or unavailable)";
        }

        bool IsFreshAnchor(ChecklistSubtask item) => item.ChecklistIndex >= 0 && item.ChecklistIndex < checklist.Length &&
            string.Equals(checklist[item.ChecklistIndex].Text ?? "", item.ChecklistText, StringComparison.Ordinal);

        void UpdateChecklistNote()
        {
            checklistNote.Text = checklist.Length == 0
                ? $"Original checklist is empty. {draft.Subtasks.Length:N0} optional subtask(s) remain stored separately and unchanged."
                : $"Original checklist: {checklist.Length:N0} step(s), never modified here. Optional subtasks stored separately: {draft.Subtasks.Length:N0}.";
        }

        void UpdateSubtaskActions()
        {
            bool editing = editingSubtaskId != Guid.Empty;
            bool validAnchor = anchorCombo.SelectedIndex >= 0 && anchorCombo.SelectedIndex < checklist.Length;
            WorkspacePicker.SetActionState(addSubtask, validAnchor && !editing && subtaskText.Text.Trim().Length > 0,
                "Add this subtask to the draft under the chosen original checklist step.",
                editing ? "Choose Clear editor before adding a different subtask." :
                !validAnchor ? "Add an original checklist step in Focus tools before adding subtasks." : "Enter a subtask description first.");
            WorkspacePicker.SetActionState(updateSubtask, editing && subtaskText.Text.Trim().Length > 0,
                "Apply the edited text, completion, parent and prerequisites to the selected subtask in the draft.",
                !editing ? "Select Edit on a subtask first." : "Enter a subtask description first.");
            WorkspacePicker.SetActionState(removeSubtask, editing,
                "Remove the selected subtask from the draft after confirmation.",
                "Select Edit on a subtask first.");
            WorkspacePicker.SetActionState(clearSubtask, editing,
                "Clear the subtask editor and return to adding a new subtask.",
                "The subtask editor is already empty.");
        }

        void RefreshParentChoices(Guid? selectedId, int anchorIndex, string anchorText, Guid excludeId)
        {
            var choices = new List<SubtaskParentChoice> { new(null, "None (direct under checklist step)") };
            foreach (ChecklistSubtask item in draft.Subtasks)
                if (item.Id != excludeId && item.ChecklistIndex == anchorIndex &&
                    string.Equals(item.ChecklistText, anchorText, StringComparison.Ordinal))
                    choices.Add(new SubtaskParentChoice(item.Id, "Under: " + item.Text));
            parentCombo.ItemsSource = choices;
            parentCombo.SelectedItem = choices.FirstOrDefault(item => item.Id == selectedId) ?? choices[0];
        }

        void RefreshPrerequisiteChecks(IEnumerable<Guid> checkedIds, Guid excludeId)
        {
            prerequisitePanel.Children.Clear();
            var selected = checkedIds.ToHashSet();
            ChecklistSubtask[] choices = draft.Subtasks.Where(item => item.Id != excludeId).ToArray();
            if (choices.Length == 0)
            {
                prerequisitePanel.Children.Add(new TextBlock
                {
                    Text = "No other subtasks exist yet. Prerequisites stay optional and never block checking or leaving.",
                    TextWrapping = TextWrapping.Wrap
                });
                return;
            }
            foreach (ChecklistSubtask item in choices)
            {
                var choice = new CheckBox
                {
                    Content = new TextBlock { Text = $"{item.Text} — {AnchorLabel(item.ChecklistIndex, item.ChecklistText)}", TextWrapping = TextWrapping.Wrap },
                    Tag = item.Id, IsChecked = selected.Contains(item.Id), Margin = new Thickness(0, 2, 0, 2)
                };
                AutomationProperties.SetName(choice, "Prerequisite subtask: " + item.Text);
                AutomationProperties.SetHelpText(choice, "Show this subtask as a prerequisite label for the edited subtask. The label never blocks completion or leaving.");
                prerequisitePanel.Children.Add(choice);
            }
        }

        void ToggleSubtaskFromRow(Guid id)
        {
            if (!ProgressDetails.ToggleSubtask(draft, id, out ProgressDetails toggled, out string error))
            {
                status.Text = error;
                return;
            }
            draft = toggled;
            status.Text = "Subtask completion updated in draft. Save details to keep it.";
            RebuildSubtasks();
            UpdateSubtaskActions();
            UpdateChecklistNote();
        }

        void MoveSubtask(Guid id, int direction)
        {
            if (!ProgressDetails.TryMoveSubtask(draft, id, direction, out ProgressDetails moved, out string error))
            {
                status.Text = error;
                return;
            }
            draft = moved;
            status.Text = $"Moved subtask {(direction < 0 ? "up" : "down")} among its siblings in the draft. Save details to keep it.";
            RebuildSubtasks();
            UpdateSubtaskActions();
        }

        void RemoveSubtaskById(Guid id)
        {
            ChecklistSubtask? target = draft.Subtasks.FirstOrDefault(item => item.Id == id);
            if (target is null)
                return;
            if (!FocusDialog.Confirm(dialog, $"Remove subtask \"{target.Text}\" from this task's optional details? The original checklist is not changed. Save details to keep the removal.",
                "Remove subtask"))
                return;
            if (!ProgressDetails.TryRemoveSubtask(draft, id, out ProgressDetails removed, out string error))
            {
                status.Text = error;
                return;
            }
            draft = removed;
            if (editingSubtaskId == id)
                ClearSubtaskEditor();
            status.Text = "Removed subtask from draft. Save details to keep it.";
            RebuildSubtasks();
            RefreshPrerequisiteChecks(Array.Empty<Guid>(), editingSubtaskId);
            UpdateSubtaskActions();
            UpdateChecklistNote();
        }

        void BeginEditSubtask(Guid id)
        {
            ChecklistSubtask? item = draft.Subtasks.FirstOrDefault(candidate => candidate.Id == id);
            if (item is null)
                return;
            editingSubtaskId = id;
            syncingSubtasks = true;
            try
            {
                anchorCombo.IsEnabled = false;
                subtaskAnchorDescription.Text = "Editing subtask anchored to original checklist " + AnchorLabel(item.ChecklistIndex, item.ChecklistText) + ". Anchor changes require removing and adding the subtask.";
                subtaskText.Text = item.Text;
                subtaskCompleted.IsChecked = item.Completed;
                subtaskCompleted.IsEnabled = true;
                RefreshParentChoices(item.ParentId, item.ChecklistIndex, item.ChecklistText, id);
                RefreshPrerequisiteChecks(item.PrerequisiteIds, id);
            }
            finally { syncingSubtasks = false; }
            UpdateSubtaskActions();
            status.Text = "Editing selected subtask in the draft. Choose Update selected to apply edits.";
            subtaskText.Focus();
            subtaskText.SelectAll();
        }

        void ClearSubtaskEditor()
        {
            editingSubtaskId = Guid.Empty;
            syncingSubtasks = true;
            try
            {
                anchorCombo.IsEnabled = checklist.Length > 0;
                subtaskAnchorDescription.Text = checklist.Length == 0
                    ? "Add steps in Focus tools → Checklist before adding subtasks."
                    : "New subtasks attach to the chosen original checklist step without changing it.";
                subtaskText.Clear();
                subtaskCompleted.IsChecked = false;
                subtaskCompleted.IsEnabled = false;
                if (anchorCombo.SelectedIndex >= 0 && anchorCombo.SelectedIndex < checklist.Length)
                    RefreshParentChoices(null, anchorCombo.SelectedIndex, checklist[anchorCombo.SelectedIndex].Text ?? "", Guid.Empty);
                RefreshPrerequisiteChecks(Array.Empty<Guid>(), Guid.Empty);
            }
            finally { syncingSubtasks = false; }
            UpdateSubtaskActions();
        }

        DockPanel BuildSubtaskRow(ChecklistSubtaskView view, int depth)
        {
            ChecklistSubtask item = view.Item;
            var row = new DockPanel { Margin = new Thickness(depth * 14, 3, 0, 3) };
            var rowActions = new WrapPanel { Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(rowActions, Dock.Right);
            var check = new CheckBox
            {
                IsChecked = item.Completed, VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Self-reported completion. Prerequisites never block checking or leaving."
            };
            AutomationProperties.SetName(check, "Subtask completed: " + item.Text);
            AutomationProperties.SetHelpText(check, "Self-reported completion tick for this subtask. Prerequisites are labels only and never gate progress or leaving.");
            check.Click += (_, _) => ToggleSubtaskFromRow(item.Id);
            var details = new StackPanel();
            details.Children.Add(new TextBlock { Text = item.Text, TextWrapping = TextWrapping.Wrap });
            details.Children.Add(new TextBlock
            {
                Text = $"Checklist: {view.ChecklistLabel}" + (view.AnchorAvailable ? "" : " (changed or unavailable)"),
                TextWrapping = TextWrapping.Wrap
            });
            details.Children.Add(new TextBlock
            {
                Text = view.PrerequisiteLine + (item.ParentId is null ? "" : " · nested under: " + view.ParentLabel),
                TextWrapping = TextWrapping.Wrap
            });
            var up = new Button { Content = "↑", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4, 0, 0, 0), ToolTip = "Move sibling subtask up (Alt+Up)" };
            var down = new Button { Content = "↓", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4, 0, 0, 0), ToolTip = "Move sibling subtask down (Alt+Down)" };
            var edit = new Button { Content = "Edit", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4, 0, 0, 0), ToolTip = "Edit selected subtask" };
            var remove = new Button { Content = "Remove", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4, 0, 0, 0), ToolTip = "Remove subtask from draft" };
            AutomationProperties.SetName(up, "Move subtask up: " + item.Text);
            AutomationProperties.SetName(down, "Move subtask down: " + item.Text);
            AutomationProperties.SetName(edit, "Edit subtask: " + item.Text);
            AutomationProperties.SetName(remove, "Remove subtask: " + item.Text);
            AutomationProperties.SetHelpText(up, "Move this subtask earlier among siblings with the same parent. Alt+Up also works while focus is on this row's controls.");
            AutomationProperties.SetHelpText(down, "Move this subtask later among siblings with the same parent. Alt+Down also works while focus is on this row's controls.");
            AutomationProperties.SetHelpText(edit, "Load this subtask into the editor. Changes apply to the draft only until Save details.");
            AutomationProperties.SetHelpText(remove, "Remove this subtask from the draft after confirmation if no nested steps or prerequisites depend on it.");
            up.Click += (_, _) => MoveSubtask(item.Id, -1);
            down.Click += (_, _) => MoveSubtask(item.Id, 1);
            edit.Click += (_, _) => BeginEditSubtask(item.Id);
            remove.Click += (_, _) => RemoveSubtaskById(item.Id);
            KeyEventHandler keyMove = (_, args) =>
            {
                if (Keyboard.Modifiers == ModifierKeys.Alt && args.Key is Key.Up or Key.Down)
                {
                    MoveSubtask(item.Id, args.Key == Key.Up ? -1 : 1);
                    args.Handled = true;
                }
            };
            up.PreviewKeyDown += keyMove;
            down.PreviewKeyDown += keyMove;
            edit.PreviewKeyDown += keyMove;
            remove.PreviewKeyDown += keyMove;
            check.PreviewKeyDown += keyMove;
            rowActions.Children.Add(up);
            rowActions.Children.Add(down);
            rowActions.Children.Add(edit);
            rowActions.Children.Add(remove);
            row.Children.Add(rowActions);
            row.Children.Add(check);
            row.Children.Add(details);
            return row;
        }

        void RebuildSubtasks()
        {
            subtaskTree.Children.Clear();
            ChecklistSubtaskView[] views = ProgressDetails.Flatten(draft, checklist);
            if (views.Length == 0)
            {
                subtaskTree.Children.Add(new TextBlock
                {
                    Text = checklist.Length == 0
                        ? "No subtasks yet. Add original checklist steps first or continue without subtasks."
                        : "No subtasks yet. Choose an original checklist step and add an optional nested step above.",
                    TextWrapping = TextWrapping.Wrap
                });
                return;
            }
            if (compactFlat.IsChecked == true)
            {
                foreach (ChecklistSubtaskView view in views)
                    subtaskTree.Children.Add(BuildSubtaskRow(view, view.Depth));
                return;
            }
            void AddNested(StackPanel host, IReadOnlyList<ChecklistSubtask> roots, int depth)
            {
                foreach (ChecklistSubtask item in roots)
                {
                    ChecklistSubtaskView view = views.First(candidate => candidate.Item.Id == item.Id);
                    host.Children.Add(BuildSubtaskRow(view, depth));
                    ChecklistSubtask[] children = draft.Subtasks.Where(candidate => candidate.ParentId == item.Id).ToArray();
                    if (children.Length == 0)
                        continue;
                    var nestedPanel = new StackPanel();
                    AddNested(nestedPanel, children, depth + 1);
                    host.Children.Add(new Expander
                    {
                        Header = $"{children.Length} nested step(s) under \"{item.Text}\"", IsExpanded = true,
                        Content = nestedPanel, Margin = new Thickness((depth + 1) * 14, 0, 0, 2)
                    });
                }
            }
            for (int index = 0; index < checklist.Length; index++)
            {
                string anchorText = checklist[index].Text ?? "";
                ChecklistSubtask[] anchored = draft.Subtasks.Where(item => item.ChecklistIndex == index &&
                    string.Equals(item.ChecklistText, anchorText, StringComparison.Ordinal)).ToArray();
                if (anchored.Length == 0)
                    continue;
                var host = new StackPanel();
                AddNested(host, anchored.Where(item => item.ParentId is null).ToArray(), 0);
                subtaskTree.Children.Add(new Expander
                {
                    Header = $"{index + 1}. {anchorText} · {anchored.Count(item => item.Completed)}/{anchored.Length} subtasks",
                    IsExpanded = true, Content = host, Margin = new Thickness(0, 2, 0, 2)
                });
            }
            foreach (var group in draft.Subtasks.Where(item => !IsFreshAnchor(item))
                .GroupBy(item => (item.ChecklistIndex, item.ChecklistText)))
            {
                var host = new StackPanel();
                AddNested(host, group.Where(item => item.ParentId is null).ToArray(), 0);
                subtaskTree.Children.Add(new Expander
                {
                    Header = $"Changed or unavailable checklist step {group.Key.Item1 + 1}: {group.Key.Item2} · {group.Count(item => item.Completed)}/{group.Count()} subtasks",
                    IsExpanded = true, Content = host, Margin = new Thickness(0, 2, 0, 2)
                });
            }
        }

        anchorCombo.SelectionChanged += (_, _) =>
        {
            if (syncingSubtasks || editingSubtaskId != Guid.Empty || anchorCombo.SelectedIndex < 0 || anchorCombo.SelectedIndex >= checklist.Length)
                return;
            syncingSubtasks = true;
            try
            {
                RefreshParentChoices(null, anchorCombo.SelectedIndex, checklist[anchorCombo.SelectedIndex].Text ?? "", Guid.Empty);
                RefreshPrerequisiteChecks(Array.Empty<Guid>(), Guid.Empty);
            }
            finally { syncingSubtasks = false; }
            UpdateSubtaskActions();
        };
        subtaskText.TextChanged += (_, _) => UpdateSubtaskActions();
        compactFlat.Checked += (_, _) => { RebuildSubtasks(); status.Text = "Compact flat view shown; saved data is unchanged."; };
        compactFlat.Unchecked += (_, _) => { RebuildSubtasks(); status.Text = "Expandable checklist groups shown; saved data is unchanged."; };
        addSubtask.Click += (_, _) =>
        {
            if (anchorCombo.SelectedIndex < 0 || anchorCombo.SelectedIndex >= checklist.Length)
            {
                status.Text = "Add an original checklist step first.";
                return;
            }
            SubtaskParentChoice? parent = parentCombo.SelectedItem as SubtaskParentChoice;
            if (!ProgressDetails.TryAddSubtask(draft, checklist, Guid.NewGuid(), anchorCombo.SelectedIndex,
                parent?.Id, subtaskText.Text, out ProgressDetails added, out string error))
            {
                status.Text = error;
                return;
            }
            draft = added;
            syncingSubtasks = true;
            try
            {
                subtaskText.Clear();
                RefreshParentChoices(null, anchorCombo.SelectedIndex, checklist[anchorCombo.SelectedIndex].Text ?? "", Guid.Empty);
                RefreshPrerequisiteChecks(Array.Empty<Guid>(), Guid.Empty);
            }
            finally { syncingSubtasks = false; }
            status.Text = "Subtask added to draft. Save details to keep it; the original checklist is unchanged.";
            RebuildSubtasks();
            UpdateChecklistNote();
            UpdateSubtaskActions();
            subtaskText.Focus();
        };
        updateSubtask.Click += (_, _) =>
        {
            if (editingSubtaskId == Guid.Empty)
            {
                status.Text = "Select Edit on a subtask first.";
                return;
            }
            Guid[] prerequisites = prerequisitePanel.Children.OfType<CheckBox>()
                .Where(box => box.IsChecked == true && box.Tag is Guid).Select(box => (Guid)box.Tag).ToArray();
            SubtaskParentChoice? parent = parentCombo.SelectedItem as SubtaskParentChoice;
            if (!ProgressDetails.TryEditSubtask(draft, editingSubtaskId, subtaskText.Text, subtaskCompleted.IsChecked == true,
                parent?.Id, prerequisites, out ProgressDetails edited, out string error))
            {
                status.Text = error;
                return;
            }
            draft = edited;
            ChecklistSubtask? current = draft.Subtasks.FirstOrDefault(item => item.Id == editingSubtaskId);
            if (current is not null)
                RefreshPrerequisiteChecks(current.PrerequisiteIds, current.Id);
            status.Text = "Subtask updated in draft. Save details to keep it.";
            RebuildSubtasks();
            UpdateChecklistNote();
            UpdateSubtaskActions();
        };
        removeSubtask.Click += (_, _) =>
        {
            if (editingSubtaskId != Guid.Empty)
                RemoveSubtaskById(editingSubtaskId);
            else
                status.Text = "Select Edit on a subtask first.";
        };
        clearSubtask.Click += (_, _) =>
        {
            ClearSubtaskEditor();
            status.Text = "Subtask editor cleared. Saved and draft subtasks are unchanged until you choose actions.";
        };
        subtasksPanel.Children.Add(new TextBlock
        {
            Text = "Nested rows may be collapsed with their group expanders. Alt+Up and Alt+Down on a focused row control move the subtask among its siblings. Checking or unchecking never waits for prerequisites.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
        });
        tabs.Items.Add(WorkspaceDialog.Page("Subtasks", "Check", subtasksPanel));

        // Correction ledger section.
        var correctionsPanel = new StackPanel();
        correctionsPanel.Children.Add(WorkspaceDialog.Heading("Progress correction ledger", "History"));
        correctionsPanel.Children.Add(new TextBlock
        {
            Text = "Optional local record of deliberate target or count corrections with a required reason. It is off by default, separate from milestone notes, never automatic, and never evidence of achievement. Save details applies the latest draft correction to the checkpoint.",
            TextWrapping = TextWrapping.Wrap
        });
        var ledgerCheck = new CheckBox
        {
            Content = "Keep a correction ledger for this task (explicit opt-in)", IsChecked = draft.RetainCorrectionLedger,
            Margin = new Thickness(0, 8, 0, 6)
        };
        AutomationProperties.SetName(ledgerCheck, "Keep correction ledger for this task");
        AutomationProperties.SetHelpText(ledgerCheck, "Explicit opt-in for retaining deliberate target and count corrections. Turning it off requires deleting existing entries first. Saving details is still required.");
        correctionsPanel.Children.Add(ledgerCheck);
        var ledgerSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(ledgerSummary, "Correction ledger draft summary");
        AutomationProperties.SetLiveSetting(ledgerSummary, AutomationLiveSetting.Polite);
        correctionsPanel.Children.Add(ledgerSummary);
        var correctionList = new ListBox { MinHeight = 95, MaxHeight = 170, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(correctionList, "Correction ledger entries");
        AutomationProperties.SetHelpText(correctionList, "Saved draft corrections. Selecting an entry enables explicit undo where safe and deletion. Entries never affect milestones.");
        correctionsPanel.Children.Add(correctionList);
        var ledgerEdits = new WrapPanel();
        correctionsPanel.Children.Add(ledgerEdits);
        var undoCorrection = WorkspacePicker.ActionButton(ledgerEdits, "Undo selected correction", "Undo");
        var deleteCorrection = WorkspacePicker.ActionButton(ledgerEdits, "Delete selected entry", "Close");
        var clearCorrections = WorkspacePicker.ActionButton(ledgerEdits, "Delete all entries", "Delete");
        var correctionTarget = new TextBox { Text = draftProgress.Target.ToString(), Margin = new Thickness(0, 0, 0, 6) };
        var correctionCompleted = new TextBox { Text = draftProgress.Completed.ToString(), Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(correctionTarget, "Corrected target");
        AutomationProperties.SetHelpText(correctionTarget, "Explicit corrected full target. This is a deliberate correction, not a milestone or measured achievement.");
        AutomationProperties.SetName(correctionCompleted, "Corrected completed count");
        AutomationProperties.SetHelpText(correctionCompleted, "Explicit corrected completed count for the task. The task stays self-reported and leaving is never blocked.");
        correctionsPanel.Children.Add(new Label { Content = "Corrected target · whole number from 0", Target = correctionTarget });
        correctionsPanel.Children.Add(correctionTarget);
        correctionsPanel.Children.Add(new Label { Content = "Corrected completed count · whole number from 0", Target = correctionCompleted });
        correctionsPanel.Children.Add(correctionCompleted);
        var correctionReason = new TextBox
        {
            AcceptsReturn = false, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(correctionReason, "Reason for correction");
        AutomationProperties.SetHelpText(correctionReason, "Required reason for this deliberate correction. It is stored only in this task's optional ledger and never used to judge you.");
        correctionsPanel.Children.Add(new Label { Content = "Reason for correction · required", Target = correctionReason });
        correctionsPanel.Children.Add(correctionReason);
        var recordCorrection = WorkspacePicker.ActionButton(correctionsPanel, "Record correction in draft", "Add");
        AutomationProperties.SetHelpText(recordCorrection, "Validate and add this deliberate correction to the draft ledger and preview the corrected target and count. Save details keeps it.");
        bool syncingLedger = false;

        void RefreshCorrectionState(int keepSelection)
        {
            syncingLedger = true;
            try
            {
                ledgerCheck.IsChecked = draft.RetainCorrectionLedger;
                int selected = keepSelection >= 0 && keepSelection < draft.Corrections.Length
                    ? keepSelection : correctionList.SelectedIndex;
                correctionList.ItemsSource = draft.Corrections.Select(item => item.Summary).ToArray();
                correctionList.SelectedIndex = selected >= 0 && selected < draft.Corrections.Length ? selected : -1;
                ledgerSummary.Text = (draft.RetainCorrectionLedger
                    ? $"Ledger on · {draft.Corrections.Length:N0} entr{(draft.Corrections.Length == 1 ? "y" : "ies")}. "
                    : "Ledger off · no entries may be retained. ") +
                    $"Draft checkpoint goal: {draftProgress.Completed:N0}/{draftProgress.Target:N0} {draftProgress.Unit}".TrimEnd() +
                    (draftProgress.MinimumTarget is int minimum ? $" · minimum stopping point {minimum:N0}" : "") + ".";
            }
            finally { syncingLedger = false; }
            UpdateCorrectionActions();
        }

        void UpdateCorrectionActions()
        {
            int selectedIndex = correctionList.SelectedIndex;
            bool selected = selectedIndex >= 0 && selectedIndex < draft.Corrections.Length;
            bool canUndo = false;
            string undoReason = "Select a correction entry first.";
            if (selected)
            {
                ProgressCorrection selectedCorrection = draft.Corrections[selectedIndex];
                canUndo = selectedCorrection.TryUndo(draftProgress, out _, out string undoError);
                undoReason = canUndo ? undoReason : undoError;
            }
            WorkspacePicker.SetActionState(undoCorrection, canUndo,
                "Restore the previous target, count and unit for this correction and remove its entry. Save details keeps both.",
                undoReason);
            WorkspacePicker.SetActionState(deleteCorrection, selected,
                "Delete the selected ledger entry without changing current progress. Save details keeps the deletion.",
                "Select a correction entry first.");
            WorkspacePicker.SetActionState(clearCorrections, draft.Corrections.Length > 0,
                "Delete every correction entry after confirmation. Current progress is not changed; Save details keeps the deletion.",
                "There are no correction entries to delete.");
            bool ledgerOn = draft.RetainCorrectionLedger;
            WorkspacePicker.SetActionState(recordCorrection, ledgerOn,
                "Validate and add this deliberate correction to the draft ledger using the current accepted draft as the previous value.",
                "Turn on the correction ledger preference before recording a correction.");
        }

        ledgerCheck.Checked += (_, _) =>
        {
            if (syncingLedger)
                return;
            if (!ProgressDetails.TrySetCorrectionLedger(draft, true, out ProgressDetails enabled, out string error))
            {
                status.Text = error;
                RefreshCorrectionState(-1);
                return;
            }
            draft = enabled;
            status.Text = "Correction ledger preference enabled in draft. Save details to keep it.";
            RefreshCorrectionState(-1);
        };
        ledgerCheck.Unchecked += (_, _) =>
        {
            if (syncingLedger)
                return;
            if (!ProgressDetails.TrySetCorrectionLedger(draft, false, out ProgressDetails disabled, out string error))
            {
                status.Text = error;
                RefreshCorrectionState(-1);
                return;
            }
            draft = disabled;
            status.Text = "Correction ledger preference turned off in draft. Save details to keep it.";
            RefreshCorrectionState(-1);
        };
        correctionList.SelectionChanged += (_, _) => UpdateCorrectionActions();
        deleteCorrection.Click += (_, _) =>
        {
            int index = correctionList.SelectedIndex;
            if (index < 0 || index >= draft.Corrections.Length)
            {
                status.Text = "Select a correction entry first.";
                return;
            }
            ProgressCorrection selected = draft.Corrections[index];
            if (!FocusDialog.Confirm(dialog, $"Delete this correction entry from the ledger? Current progress is not changed. Reason: {selected.Reason}",
                "Delete correction entry"))
                return;
            if (!ProgressDetails.TryDeleteCorrection(draft, selected.Id, out ProgressDetails deleted, out string error))
            {
                status.Text = error;
                return;
            }
            draft = deleted;
            status.Text = "Correction entry deleted from draft without changing current progress. Save details to keep it.";
            RefreshCorrectionState(Math.Min(index, draft.Corrections.Length - 1));
        };
        clearCorrections.Click += (_, _) =>
        {
            if (draft.Corrections.Length == 0)
                return;
            if (!FocusDialog.Confirm(dialog, $"Delete all {draft.Corrections.Length:N0} correction ledger entries? Current progress is not changed; the opt-in preference stays visible until you turn it off. Cancel keeps every entry.",
                "Delete all correction entries"))
                return;
            draft = ProgressDetails.ClearCorrections(draft);
            status.Text = "All correction entries deleted from draft without changing current progress. Save details to keep it.";
            RefreshCorrectionState(-1);
        };
        tabs.Items.Add(WorkspaceDialog.Page("Corrections", "History", correctionsPanel));

        // Milestone notes section.
        var milestonesPanel = new StackPanel();
        milestonesPanel.Children.Add(WorkspaceDialog.Heading("Milestone notes", "Note"));
        milestonesPanel.Children.Add(new TextBlock
        {
            Text = "Optional annotation and optional notebook link for a milestone you acknowledge. No note is required. Existing milestone logic, goal completion, breaks and leaving stay unchanged, and acknowledging never forces continuation.",
            TextWrapping = TextWrapping.Wrap
        });
        var offerStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) };
        AutomationProperties.SetName(offerStatus, "Reached milestone status");
        AutomationProperties.SetLiveSetting(offerStatus, AutomationLiveSetting.Polite);
        milestonesPanel.Children.Add(offerStatus);
        var milestoneOffer = new ComboBox { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(milestoneOffer, "Reached milestone to acknowledge or edit");
        AutomationProperties.SetHelpText(milestoneOffer, "Choose a reached goal or checklist milestone. Acknowledged milestones show their optional note and notebook link.");
        milestonesPanel.Children.Add(new Label { Content = "Reached milestone", Target = milestoneOffer });
        milestonesPanel.Children.Add(milestoneOffer);
        var savedMilestones = new ListBox { MinHeight = 90, MaxHeight = 170, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(savedMilestones, "Saved milestone acknowledgements");
        AutomationProperties.SetHelpText(savedMilestones, "Saved milestone notes with optional notebook links. Selecting one loads it for explicit editing or deletion.");
        milestonesPanel.Children.Add(new Label { Content = "Acknowledgements saved in this task", Target = savedMilestones });
        milestonesPanel.Children.Add(savedMilestones);
        var noteBox = new TextBox
        {
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 70, MaxHeight = 150,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(noteBox, "Milestone annotation");
        AutomationProperties.SetHelpText(noteBox, "Optional short annotation for the chosen milestone. Leave blank to acknowledge without a note.");
        milestonesPanel.Children.Add(new Label { Content = "Annotation · optional", Target = noteBox });
        milestonesPanel.Children.Add(noteBox);
        var notebookChoice = new ComboBox { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(notebookChoice, "Optional notebook page link");
        AutomationProperties.SetHelpText(notebookChoice, "Optional link to an existing notebook page in this task. No link is required, and pages are never opened automatically.");
        milestonesPanel.Children.Add(new Label { Content = "Notebook link · optional", Target = notebookChoice });
        milestonesPanel.Children.Add(notebookChoice);
        var milestoneEdits = new WrapPanel();
        milestonesPanel.Children.Add(milestoneEdits);
        var saveMilestone = WorkspacePicker.ActionButton(milestoneEdits, "Acknowledge milestone", "Check");
        var deleteMilestone = WorkspacePicker.ActionButton(milestoneEdits, "Delete selected acknowledgement", "Close");
        var clearMilestoneEditor = WorkspacePicker.ActionButton(milestoneEdits, "Clear milestone editor", "Undo");
        AutomationProperties.SetHelpText(saveMilestone, "Acknowledge the chosen reached milestone with the optional annotation and optional notebook link. Save details keeps it.");
        bool syncingMilestones = false;
        Guid activeMilestoneNoteId = Guid.Empty;
        DateTimeOffset activeMilestoneAt = DateTimeOffset.Now;
        string activeMilestoneKey = "";
        string activeMilestoneLabel = "";
        MilestoneOffer[] currentOffers = ProgressDetails.MilestoneOffers(draftProgress, checklist);

        string MilestoneOfferLabel(MilestoneOffer offer) =>
            offer.Label + (draft.MilestoneNotes.Any(note => note.MilestoneKey == offer.Key) ? " · acknowledged" : "");

        void RefreshNotebookChoices(Guid? selectedId, string savedTitle)
        {
            var choices = new List<MilestonePageChoice> { new(null, "", "No notebook link") };
            foreach (NotebookPage page in notebookPages)
                choices.Add(new MilestonePageChoice(page.Id, page.Title, "Notebook: " + page.Title));
            if (selectedId is Guid saved && !notebookPages.Any(page => page.Id == saved))
                choices.Add(new MilestonePageChoice(saved, savedTitle, $"Notebook link unavailable: {savedTitle}"));
            notebookChoice.ItemsSource = choices;
            notebookChoice.SelectedItem = choices.FirstOrDefault(choice => choice.Id == selectedId) ?? choices[0];
        }

        void UpdateMilestoneActions()
        {
            bool canSave = activeMilestoneKey.Length > 0 && activeMilestoneLabel.Length > 0;
            WorkspacePicker.SetActionState(saveMilestone, canSave,
                activeMilestoneNoteId == Guid.Empty ? "Acknowledge the chosen milestone with its optional annotation and notebook link."
                    : "Update the chosen acknowledged milestone with its optional annotation and notebook link.",
                currentOffers.Length == 0 && activeMilestoneNoteId == Guid.Empty
                    ? "No goal or checklist milestone has been reached yet." : "Choose a reached milestone first.");
            WorkspacePicker.SetActionState(deleteMilestone, activeMilestoneNoteId != Guid.Empty,
                "Delete the selected milestone acknowledgement after confirmation. Milestone logic and progress stay unchanged.",
                "Choose an acknowledged milestone to delete its note.");
            WorkspacePicker.SetActionState(clearMilestoneEditor, activeMilestoneKey.Length > 0 || noteBox.Text.Length > 0,
                "Clear the milestone editor and reload the first reached milestone if available.",
                "The milestone editor is already empty.");
            saveMilestone.Content = activeMilestoneNoteId == Guid.Empty ? "Acknowledge milestone" : "Save milestone note";
            AutomationProperties.SetName(saveMilestone, saveMilestone.Content.ToString() ?? "Save milestone note");
        }

        void LoadMilestoneOffer(MilestoneOffer? offer)
        {
            syncingMilestones = true;
            try
            {
                if (offer is null)
                {
                    activeMilestoneNoteId = Guid.Empty;
                    activeMilestoneAt = DateTimeOffset.Now;
                    activeMilestoneKey = "";
                    activeMilestoneLabel = "";
                    noteBox.Clear();
                    RefreshNotebookChoices(null, "");
                    return;
                }
                MilestoneNote? existing = draft.MilestoneNotes.FirstOrDefault(note => note.MilestoneKey == offer.Key);
                activeMilestoneKey = offer.Key;
                activeMilestoneLabel = offer.Label;
                activeMilestoneNoteId = existing?.Id ?? Guid.Empty;
                activeMilestoneAt = existing?.AcknowledgedAt ?? DateTimeOffset.Now;
                noteBox.Text = existing?.Note ?? "";
                RefreshNotebookChoices(existing?.NotebookPageId, existing?.NotebookPageTitle ?? "");
            }
            finally { syncingMilestones = false; }
            UpdateMilestoneActions();
        }

        void RefreshMilestoneState()
        {
            currentOffers = ProgressDetails.MilestoneOffers(draftProgress, checklist);
            var offerChoices = currentOffers.Select(offer => new { Offer = offer, Label = MilestoneOfferLabel(offer) }).ToArray();
            string keepKey = activeMilestoneKey;
            int selectedOffer = Array.FindIndex(offerChoices, choice => choice.Offer.Key == keepKey);
            syncingMilestones = true;
            try
            {
                milestoneOffer.ItemsSource = offerChoices.Select(choice => choice.Label).ToArray();
                milestoneOffer.SelectedIndex = selectedOffer >= 0 ? selectedOffer : (offerChoices.Length > 0 ? 0 : -1);
                offerStatus.Text = offerChoices.Length == 0
                    ? "No goal or checklist milestone has been reached yet. This section stays optional."
                    : $"{offerChoices.Length:N0} reached milestone(s). Acknowledged: {draft.MilestoneNotes.Count(note => currentOffers.Any(offer => offer.Key == note.MilestoneKey)):N0}. Notes are optional.";
                savedMilestones.ItemsSource = draft.MilestoneNotes.Select(note => note.Summary(notebookPages)).ToArray();
                savedMilestones.SelectedIndex = -1;
            }
            finally { syncingMilestones = false; }
            if (selectedOffer >= 0)
                LoadMilestoneOffer(offerChoices[selectedOffer].Offer);
            else if (activeMilestoneNoteId == Guid.Empty)
                LoadMilestoneOffer(null);
            UpdateMilestoneActions();
        }

        recordCorrection.Click += (_, _) =>
        {
            if (!draft.RetainCorrectionLedger)
            {
                status.Text = "Turn on the correction ledger preference before recording a correction.";
                return;
            }
            if (!int.TryParse(correctionTarget.Text.Trim(), out int newTarget) || newTarget < 0 ||
                !int.TryParse(correctionCompleted.Text.Trim(), out int newCompleted) || newCompleted < 0)
            {
                status.Text = "Enter whole numbers from 0 to 2,147,483,647 for the corrected target and completed count.";
                return;
            }
            FocusProgress after = draftProgress with { Target = newTarget, Completed = newCompleted };
            if (!ProgressDetails.TryAddCorrection(draft, Guid.NewGuid(), DateTimeOffset.Now, draftProgress, after,
                correctionReason.Text, out ProgressDetails added, out string error))
            {
                status.Text = error;
                return;
            }
            draft = added;
            draftProgress = after;
            correctionReason.Clear();
            status.Text = "Correction recorded in draft and applied to the draft checkpoint goal. Save details to keep both.";
            RefreshCorrectionState(draft.Corrections.Length - 1);
            RefreshMilestoneState();
        };
        undoCorrection.Click += (_, _) =>
        {
            int index = correctionList.SelectedIndex;
            if (index < 0 || index >= draft.Corrections.Length)
            {
                status.Text = "Select a correction entry first.";
                return;
            }
            Guid correctionId = draft.Corrections[index].Id;
            if (!ProgressDetails.TryUndoCorrection(draft, correctionId, draftProgress, out ProgressDetails undone,
                out FocusProgress restored, out string error))
            {
                status.Text = error;
                return;
            }
            draft = undone;
            draftProgress = restored;
            correctionTarget.Text = draftProgress.Target.ToString();
            correctionCompleted.Text = draftProgress.Completed.ToString();
            status.Text = "Correction undone safely in draft: previous goal values restored and entry removed. Save details to keep both.";
            RefreshCorrectionState(Math.Min(index, draft.Corrections.Length - 1));
            RefreshMilestoneState();
        };
        milestoneOffer.SelectionChanged += (_, _) =>
        {
            if (syncingMilestones || milestoneOffer.SelectedIndex < 0 || milestoneOffer.SelectedIndex >= currentOffers.Length)
                return;
            savedMilestones.SelectedIndex = -1;
            LoadMilestoneOffer(currentOffers[milestoneOffer.SelectedIndex]);
            offerStatus.Text = "Selected " + activeMilestoneLabel + ". Annotation and notebook link are optional; Save details keeps changes.";
        };
        savedMilestones.SelectionChanged += (_, _) =>
        {
            if (syncingMilestones || savedMilestones.SelectedIndex < 0 || savedMilestones.SelectedIndex >= draft.MilestoneNotes.Length)
                return;
            MilestoneNote note = draft.MilestoneNotes[savedMilestones.SelectedIndex];
            syncingMilestones = true;
            try
            {
                activeMilestoneNoteId = note.Id;
                activeMilestoneAt = note.AcknowledgedAt;
                activeMilestoneKey = note.MilestoneKey;
                activeMilestoneLabel = note.Label;
                noteBox.Text = note.Note;
                RefreshNotebookChoices(note.NotebookPageId, note.NotebookPageTitle);
                int offerIndex = Array.FindIndex(currentOffers, offer => offer.Key == note.MilestoneKey);
                if (offerIndex >= 0)
                    milestoneOffer.SelectedIndex = offerIndex;
            }
            finally { syncingMilestones = false; }
            UpdateMilestoneActions();
            offerStatus.Text = "Editing saved acknowledgement for " + note.Label + ". Milestone logic and progress stay unchanged.";
        };
        noteBox.TextChanged += (_, _) => { if (!syncingMilestones) UpdateMilestoneActions(); };
        saveMilestone.Click += (_, _) =>
        {
            if (activeMilestoneKey.Length == 0 || activeMilestoneLabel.Length == 0)
            {
                status.Text = "Choose a reached milestone first. No goal or checklist milestone may have been reached yet.";
                return;
            }
            MilestonePageChoice? page = notebookChoice.SelectedItem as MilestonePageChoice;
            Guid noteId = activeMilestoneNoteId == Guid.Empty ? Guid.NewGuid() : activeMilestoneNoteId;
            DateTimeOffset noteAt = activeMilestoneNoteId == Guid.Empty ? DateTimeOffset.Now : activeMilestoneAt;
            if (!ProgressDetails.TrySaveMilestoneNote(draft, noteId, activeMilestoneKey, activeMilestoneLabel, noteBox.Text,
                page?.Id, page?.Title ?? "", noteAt, out ProgressDetails saved, out string error))
            {
                status.Text = error;
                return;
            }
            draft = saved;
            activeMilestoneNoteId = noteId;
            activeMilestoneAt = noteAt;
            status.Text = "Milestone acknowledged in draft. Save details to keep it; milestone rules and progress are unchanged.";
            RefreshMilestoneState();
        };
        deleteMilestone.Click += (_, _) =>
        {
            if (activeMilestoneNoteId == Guid.Empty)
            {
                status.Text = "Choose an acknowledged milestone first.";
                return;
            }
            if (!FocusDialog.Confirm(dialog, "Delete this milestone acknowledgement, including its optional annotation and notebook link? Existing milestone logic and progress stay unchanged. Save details to keep the deletion.",
                "Delete milestone acknowledgement"))
                return;
            if (!ProgressDetails.TryDeleteMilestoneNote(draft, activeMilestoneNoteId, out ProgressDetails removed, out string error))
            {
                status.Text = error;
                return;
            }
            draft = removed;
            activeMilestoneNoteId = Guid.Empty;
            status.Text = "Milestone acknowledgement deleted from draft. Save details to keep it.";
            RefreshMilestoneState();
        };
        clearMilestoneEditor.Click += (_, _) =>
        {
            savedMilestones.SelectedIndex = -1;
            if (currentOffers.Length > 0)
            {
                syncingMilestones = true;
                try { milestoneOffer.SelectedIndex = 0; }
                finally { syncingMilestones = false; }
                LoadMilestoneOffer(currentOffers[0]);
            }
            else
                LoadMilestoneOffer(null);
            status.Text = "Milestone editor cleared. Saved acknowledgements are unchanged.";
        };
        tabs.Items.Add(WorkspaceDialog.Page("Milestones", "Note", milestonesPanel));

        tabs.SelectionChanged += (_, _) =>
        {
            if (tabs.SelectedIndex == (int)ProgressDetailsSection.Milestones && !syncingMilestones)
                RefreshMilestoneState();
        };
        AutomationProperties.SetHelpText(tabs, "Use Ctrl+1, Ctrl+2 and Ctrl+3 to switch between subtasks, corrections and milestone notes.");
        tabs.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.Control)
                return;
            int index = args.Key switch
            {
                Key.D1 or Key.NumPad1 => 0,
                Key.D2 or Key.NumPad2 => 1,
                Key.D3 or Key.NumPad3 => 2,
                _ => -1
            };
            if (index < 0 || index >= tabs.Items.Count)
                return;
            tabs.SelectedIndex = index;
            tabs.Focus();
            args.Handled = true;
        };
        UpdateChecklistNote();
        if (anchorCombo.SelectedIndex >= 0 && anchorCombo.SelectedIndex < checklist.Length)
            RefreshParentChoices(null, anchorCombo.SelectedIndex, checklist[anchorCombo.SelectedIndex].Text ?? "", Guid.Empty);
        RefreshPrerequisiteChecks(Array.Empty<Guid>(), Guid.Empty);
        RebuildSubtasks();
        UpdateSubtaskActions();
        RefreshCorrectionState(-1);
        RefreshMilestoneState();
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        root.Children.Add(WorkspaceDialog.Band(WorkspaceDialog.Heading("Progress details", "Tasks",
            "Optional nested subtasks, deliberate correction ledger and milestone notes for this task. Everything remains local, self-reported and never required to continue, take a break or leave."), Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(tabs);
        dialog.Content = root;
        dialog.Loaded += (_, _) => tabs.Focus();
        tabs.SelectedIndex = (int)section;
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || capturedSession != focusSessionId)
            return;
        if (draftProgress != originalProgress)
        {
            progress = draftProgress;
            milestones.Reconcile(progress, companion);
            RecordTimeline($"Progress correction applied · {progress.Completed}/{progress.Target} {progress.Unit}");
            SaveTaskCheckpoint();
            if (companion.RecordHistory)
                SaveHistoryCheckpoint();
            RefreshSessionIndicators();
        }
    }
}
