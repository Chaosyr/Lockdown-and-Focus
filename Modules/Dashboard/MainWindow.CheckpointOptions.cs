using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Reads current session data on demand. Drafts require Apply and count edits retain undo.</summary>
    /// <param name="anchor">Planning command.</param>
    /// <param name="instructions">Personalized reading surface.</param>
    private void OpenCheckpointOptions(Button anchor, TextBlock instructions)
    {
        if (activeTask is null) return;
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        string List(bool? done) => string.Join(Environment.NewLine, companion.Steps
            .Where(step => done is null || step.Completed == done)
            .Select(step => (step.Completed ? "- [x] " : "- [ ] ") + step.Text));
        string step = companion.Steps.FirstOrDefault(item => !item.Completed)?.Text ?? "";
        string next = string.IsNullOrWhiteSpace(progress.NextAction) ? step : progress.NextAction;
        string goal = progress.Target > 0 ? $"{progress.Completed}/{progress.Target} {progress.Unit}" : "";
        string handoff = string.Join(Environment.NewLine + Environment.NewLine, new[]
        {
            next.Length > 0 ? "Next action: " + next : "",
            IntentionSummary(), goal, List(false)
        }.Where(value => !string.IsNullOrWhiteSpace(value)));

        void Review(string title, string text) => WorkspacePicker.MenuAction(menu, title + "…",
            () => WorkspaceDialog.ShowReport(this, title, text), text.Length > 0);
        Review("Review checkpoint", handoff);
        Review("Remaining steps", List(false));
        Review("Completed steps", List(true));

        var draft = WorkspacePicker.MenuGroup(menu, "Draft next action from", "Edit");
        void Suggest(string name, string value) => WorkspacePicker.MenuAction(draft, name + "…",
            () => EditNextAction(value), !string.IsNullOrWhiteSpace(value));
        Suggest("First unchecked step", step);
        Suggest("Session intention", companion.Intention);
        Suggest("Definition of done", companion.DefinitionOfDone);
        Suggest("Last unchecked step", companion.Steps.LastOrDefault(item => !item.Completed)?.Text ?? "");

        var copy = WorkspacePicker.MenuGroup(menu, "Copy", "Copy");
        void Copy(string name, string text) => WorkspacePicker.MenuAction(copy, name,
            () => WorkspacePicker.CopyText(text, message => Status.Text = message), !string.IsNullOrWhiteSpace(text));
        Copy("Checkpoint with remaining steps", handoff);
        Copy("Full checklist", List(null));
        Copy("Unchecked steps", List(false));
        Copy("Completed steps", List(true));
        Copy("Next action", next);
        Copy("Intention and stopping point", IntentionSummary());
        Copy("Goal progress", goal);
        Copy("Task instructions", MarkdownField.GetSource(instructions));

        if (progress.Target > 0)
        {
            var counts = WorkspacePicker.MenuGroup(menu, "Adjust progress", "Edit");
            WorkspacePicker.MenuAction(counts, "Record exact count…", () => EditGoalCount(false));
            WorkspacePicker.MenuAction(counts, "Plan next block…", () => EditGoalCount(true), !progress.IsComplete,
                "Calendar", "The goal is already complete.");
            foreach (int change in new[] { -10, -5, 5, 10 })
                WorkspacePicker.MenuAction(counts, change.ToString("+0;-0"), () => AdjustQuickProgress(change),
                    FocusProgress.AdjustCount(progress.Completed, change) != progress.Completed);
        }
        menu.IsOpen = true;
    }

    /// <summary>Records a corrected count or drafts an action for a bounded block of work.</summary>
    /// <param name="plan">If true, propose a next action and leave the recorded count untouched.</param>
    private void EditGoalCount(bool plan)
    {
        var snapshot = progress;
        var id = focusSessionId;
        string title = plan ? "Plan next block" : "Record exact count";
        var dialog = new System.Windows.Window { Title = title, Width = 460, Height = 310 };
        var field = new TextBox { Text = (plan ? Math.Min(10, snapshot.Remaining) : snapshot.Completed).ToString() };
        var note = new TextBlock { TextWrapping = System.Windows.TextWrapping.Wrap };
        var panel = new StackPanel();
        panel.Children.Add(new Label { Content = plan ? "Units to work on" : "Completed units", Target = field });
        panel.Children.Add(field);
        panel.Children.Add(note);
        var actions = WorkspaceDialog.Actions();
        var save = WorkspacePicker.Action(actions, plan ? "Review draft…" : "Record", "Check", () => dialog.DialogResult = true);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        int count = 0;
        void Update()
        {
            save.IsEnabled = int.TryParse(field.Text, out count) && count >= 0 &&
                (!plan || count > 0 && count <= snapshot.Remaining);
            note.Text = !save.IsEnabled ? (plan ? $"Enter 1 to {snapshot.Remaining}." : "Enter a whole number of zero or more.") :
                plan ? $"Aim for {snapshot.Completed + count}/{snapshot.Target} {snapshot.Unit}. Recorded progress stays unchanged." :
                $"{snapshot.Completed} → {count} {snapshot.Unit} · {Math.Max(0, snapshot.Target - count)} remaining";
        }
        field.TextChanged += (_, _) => Update();
        Update();
        dialog.Loaded += (_, _) => { field.Focus(); field.SelectAll(); };
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(title, "Edit"), panel, actions);
        if (WorkspaceDialog.Show(dialog, this) != true || focusSessionId != id || progress != snapshot) return;
        if (plan) EditNextAction($"Complete {count} {snapshot.Unit} to reach {snapshot.Completed + count}/{snapshot.Target}.");
        else AdjustQuickProgress(count - snapshot.Completed);
    }
}
