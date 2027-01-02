using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Explicitly accepted work blocks, discarded when the task session ends.</summary>
    private FocusBlock[] focusBlocks = Array.Empty<FocusBlock>();

    /// <summary>Uses the first unfinished block without starting a sprint or marking it complete.</summary>
    private void UseNextPlannedAction()
    {
        if (closing || activeTask is null || focusBlocks.FirstOrDefault(block => !block.Completed) is not { } block)
            return;
        progress = progress with { NextAction = block.Title };
        SaveTaskCheckpoint();
        SaveHistoryCheckpoint();
        RefreshSessionIndicators();
    }

    /// <summary>Edits a session-local queue. Selecting a row never starts a timer or alters the task.</summary>
    private void ShowFocusBlocks()
    {
        if (closing || activeTask is null)
            return;
        Guid captured = focusSessionId;
        var draft = focusBlocks.ToList();
        var dialog = WriterDialog("Focus block queue", "Plan actions and time budgets for this session. Save the queue, use an action, or explicitly start a sprint. Nothing starts automatically.", out var panel, 680);
        var list = new ListBox { MinHeight = 110, MaxHeight = 260 };
        WorkspacePicker.Describe(list, nameof(FocusBlock.Title), nameof(FocusBlock.Label));
        System.Windows.Automation.AutomationProperties.SetName(list, "Planned focus blocks");
        panel.Children.Add(list);
        var title = PlanningInput(panel, "Action", "", true);
        var minutes = PlanningInput(panel, "Minutes (1–1440)", "25");
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) };
        panel.Children.Add(status);
        var edits = new WrapPanel();
        panel.Children.Add(edits);
        void Refresh(int index = -1)
        {
            list.ItemsSource = draft.ToArray();
            list.SelectedIndex = index >= 0 && index < draft.Count ? index : -1;
            status.Text = $"{draft.Count(block => block.Completed)}/{draft.Count} marked complete · {draft.Where(block => !block.Completed).Sum(block => (long)block.Minutes)} planned minutes remaining";
        }
        bool ReadBlock(out FocusBlock block)
        {
            if (FocusDashboardTools.TryBlock(title.Text, minutes.Text, out block))
                return true;
            status.Text = "Enter an action and a whole-minute duration from 1 to 1440.";
            return false;
        }
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is not FocusBlock selected)
                return;
            title.Text = selected.Title;
            minutes.Text = selected.Minutes.ToString();
        };
        var add = WorkspacePicker.Action(edits, "Add block", "Add", () =>
        {
            if (!ReadBlock(out var block))
                return;
            draft.Add(block);
            Refresh(draft.Count - 1);
        });
        var update = WorkspacePicker.Action(edits, "Update selected", "Edit", () =>
        {
            int index = list.SelectedIndex;
            if (index < 0 || !ReadBlock(out var block))
                return;
            draft[index] = block with { Completed = draft[index].Completed };
            Refresh(index);
        });
        var remove = WorkspacePicker.Action(edits, "Remove selected", "Close", () =>
        {
            int index = list.SelectedIndex;
            if (index < 0)
                return;
            draft.RemoveAt(index);
            Refresh(Math.Min(index, draft.Count - 1));
        });
        var duplicate = WorkspacePicker.Action(edits, "Duplicate selected", "Copy", () =>
        {
            int index = list.SelectedIndex;
            if (index < 0) return;
            draft.Insert(index + 1, draft[index] with { Completed = false });
            Refresh(index + 1);
        });
        var toggle = WorkspacePicker.Action(edits, "Mark done / reopen", "Check", () =>
        {
            int index = list.SelectedIndex;
            if (index < 0) return;
            draft[index] = draft[index] with { Completed = !draft[index].Completed };
            Refresh(index);
        });
        var next = WorkspacePicker.Action(edits, "Next unfinished", "Forward", () =>
        {
            int index = draft.FindIndex(block => !block.Completed);
            if (index >= 0)
            {
                list.SelectedIndex = index;
                list.ScrollIntoView(draft[index]);
            }
            else status.Text = "No unfinished blocks.";
        });
        void Move(int direction)
        {
            int index = list.SelectedIndex;
            if (!FocusCompanion.TryStepDestination(index, direction, draft.Count, out int destination))
                return;
            (draft[index], draft[destination]) = (draft[destination], draft[index]);
            Refresh(destination);
        }
        var up = WorkspacePicker.Action(edits, "Move up", "Back", () => Move(-1));
        var down = WorkspacePicker.Action(edits, "Move down", "Forward", () => Move(1));
        var actions = WriterActions(dialog);
        FocusBlock? chosen = null;
        bool start = false;
        void Accept(bool startTimer)
        {
            if (list.SelectedItem is not FocusBlock block)
            {
                status.Text = "Select a planned block first.";
                return;
            }
            if (block.Completed)
            {
                status.Text = "Reopen the completed block before using it.";
                return;
            }
            if (startTimer && (breaks.Started is not null || sprint.IsRunning(session.Elapsed - breaks.TotalAt(session.Elapsed))))
            {
                status.Text = "Resume your break or finish/cancel the existing sprint before starting another.";
                return;
            }
            chosen = block;
            start = startTimer;
            dialog.DialogResult = true;
        }
        WorkspacePicker.Action(actions, "Save queue", "Save", () => dialog.DialogResult = true);
        var use = WorkspacePicker.Action(actions, "Use selected action", "Check", () => Accept(false));
        var startBlock = WorkspacePicker.Action(actions, "Start selected block", "Play", () => Accept(true));
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void UpdateActions()
        {
            bool valid = FocusDashboardTools.TryBlock(title.Text, minutes.Text, out _);
            int index = list.SelectedIndex;
            bool selected = index >= 0 && index < draft.Count;
            bool unfinished = selected && !draft[index].Completed;
            add.IsEnabled = valid;
            update.IsEnabled = selected && valid;
            remove.IsEnabled = duplicate.IsEnabled = toggle.IsEnabled = selected;
            toggle.Content = selected && draft[index].Completed ? "Reopen selected" : "Mark selected done";
            System.Windows.Automation.AutomationProperties.SetName(toggle, toggle.Content.ToString() ?? "Change completion");
            next.IsEnabled = draft.Any(block => !block.Completed);
            up.IsEnabled = selected && index > 0;
            down.IsEnabled = selected && index < draft.Count - 1;
            use.IsEnabled = unfinished;
            startBlock.IsEnabled = unfinished && breaks.Started is null && !sprint.IsRunning(session.Elapsed - breaks.TotalAt(session.Elapsed));
            startBlock.ToolTip = !unfinished ? "Select an unfinished block." : breaks.Started is not null ? "Resume your break first." :
                !startBlock.IsEnabled ? "An existing sprint is still running." : "Save the queue and start the selected block.";
            ToolTipService.SetShowOnDisabled(startBlock, true);
        }
        var clear = WorkspacePicker.Action(edits, "New block draft", "Add", () =>
        {
            list.SelectedIndex = -1;
            title.Clear();
            minutes.Text = "25";
            title.Focus();
        });
        clear.ToolTip = "Clear the editor only; saved queue rows are unchanged.";
        list.SelectionChanged += (_, _) => UpdateActions();
        title.TextChanged += (_, _) => UpdateActions();
        minutes.TextChanged += (_, _) => UpdateActions();
        // Refresh can leave the list unselected both before and after a mutation.
        dialog.Activated += (_, _) => UpdateActions();
        WorkspacePicker.RowMenu(list, menu =>
        {
            UpdateActions();
            WorkspacePicker.MenuButton(menu, use);
            WorkspacePicker.MenuButton(menu, startBlock);
            WorkspacePicker.MenuButton(menu, toggle);
            WorkspacePicker.MenuButton(menu, duplicate);
            WorkspacePicker.MenuButton(menu, up);
            WorkspacePicker.MenuButton(menu, down);
            menu.Items.Add(new Separator());
            WorkspacePicker.MenuButton(menu, remove);
        });
        Refresh();
        UpdateActions();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId)
            return;
        focusBlocks = draft.ToArray();
        if (chosen is not null)
        {
            if (start)
            {
                if (breaks.Started is not null || !sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), chosen.Minutes))
                {
                    Status.Text = "Queue saved; sprint was not started because the session clock changed.";
                    return;
                }
                RecordTimeline($"Optional {chosen.Minutes} minute sprint started");
            }
            progress = progress with { NextAction = chosen.Title };
            SaveTaskCheckpoint();
            SaveHistoryCheckpoint();
        }
        RefreshSessionIndicators();
    }

    /// <summary>Shows a calculator for a manually chosen work budget, independent of all session timers.</summary>
    private void ShowFocusPace()
    {
        if (closing || activeTask is null)
            return;
        var dialog = WriterDialog("Pace calculator", "Estimate a pace from the units you intend to finish and the minutes you choose. This does not measure your performance.", out var panel);
        var units = PlanningInput(panel, "Units remaining or planned", progress.Remaining > 0 ? progress.Remaining.ToString() : "");
        var minutes = PlanningInput(panel, "Available minutes (1–1440)", "25");
        var result = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 18, Margin = new Thickness(0, 8, 0, 8) };
        panel.Children.Add(result);
        void Refresh()
        {
            if (!int.TryParse(units.Text, out int count) || !int.TryParse(minutes.Text, out int duration) ||
                FocusDashboardTools.UnitsPerHour(count, duration) is not decimal hourly ||
                FocusDashboardTools.MinutesPerUnit(count, duration) is not decimal perUnit)
            {
                result.Text = "Enter positive whole units and a budget from 1 to 1440 minutes.";
                return;
            }
            result.Text = $"Planned pace: {hourly:0.##} units/hour\n{perUnit:0.####} minutes per unit\nBudget: {duration} minutes";
        }
        units.TextChanged += (_, _) => Refresh();
        minutes.TextChanged += (_, _) => Refresh();
        Refresh();
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Collects a deliberate reorientation checkpoint without changing restrictions or automatically navigating.</summary>
    private void ShowFocusCheckpoint()
    {
        if (closing || activeTask is null)
            return;
        Guid captured = focusSessionId;
        var dialog = WriterDialog("Reset & checkpoint", "Reorient when you feel stuck, interrupted or ready to switch gears. Only the fields you explicitly apply are retained.", out var panel, 680);
        var action = PlanningInput(panel, "What is the next concrete action?", progress.NextAction, true);
        var distraction = PlanningInput(panel, "Anything to park for later? (optional)", "", true);
        var note = PlanningInput(panel, "What should future you know? (optional work note)", "", true);
        var changeAction = new CheckBox { Content = "Update next action (blank uses the next checklist step)", IsChecked = true, Margin = new Thickness(0, 8, 0, 8) };
        panel.Children.Add(changeAction);
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Apply checkpoint", "Check", () => dialog.DialogResult = true);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId)
            return;
        if (changeAction.IsChecked == true)
            progress = progress with { NextAction = action.Text.Trim() };
        if (!string.IsNullOrWhiteSpace(distraction.Text))
            companion = companion.Park(NotebookMarkup.Distraction(distraction.Text));
        if (!string.IsNullOrWhiteSpace(note.Text))
            companion = NotebookWorkspace.SetText(companion, ActiveNotebookPageId,
                FocusDashboardTools.AppendCheckpoint(ActiveNotebookPage().Text, note.Text));
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        SaveHistoryCheckpoint();
        RefreshSessionIndicators();
    }

    /// <summary>Creates a labeled accessible planning input, optionally allowing multiline notes.</summary>
    private static TextBox PlanningInput(Panel panel, string label, string value, bool multiline = false)
    {
        var input = new TextBox
        {
            Text = value, AcceptsReturn = multiline, TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
            MinHeight = multiline ? 54 : 28, MaxHeight = multiline ? 160 : double.PositiveInfinity,
            VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
            Margin = new Thickness(0, 0, 0, 6)
        };
        panel.Children.Add(new Label { Content = label, Target = input, Padding = new Thickness(0, 6, 0, 4) });
        System.Windows.Automation.AutomationProperties.SetName(input, label);
        panel.Children.Add(input);
        return input;
    }
}
