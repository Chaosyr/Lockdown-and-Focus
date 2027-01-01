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
            foreach (int change in new[] { -10, -5, 5, 10 })
                WorkspacePicker.MenuAction(counts, change.ToString("+0;-0"), () => AdjustQuickProgress(change),
                    FocusProgress.AdjustCount(progress.Completed, change) != progress.Completed);
        }
        menu.IsOpen = true;
    }
}
