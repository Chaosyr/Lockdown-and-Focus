using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Reads disk independently of unsaved edits and discards late replies after task changes.</summary>
    private async void InspectNotebookCheckpoint()
    {
        if (activeTask is null || closing) return;
        Guid session = focusSessionId;
        string task = activeTask.TaskName;
        string report = await Task.Run(() => focusStore.InspectCheckpoint(task));
        if (closing || session != focusSessionId || activeTask?.TaskName != task) return;
        WorkspaceDialog.ShowReport(this, "Checkpoint integrity · " + task, report +
            "\n\nDisk snapshot only. Use Backup all notebook pages for an explicit export of current pages, excluding history. No repair was performed.");
    }

    /// <summary>Shows one exact change at a time. Restore mode always compares against the captured live page.</summary>
    /// <param name="owner">Task history window.</param>
    /// <param name="target">Immutable destination revision.</param>
    /// <param name="pages">Captured task pages from before the history window opened.</param>
    /// <param name="restore">Whether to offer the separate confirmation step.</param>
    /// <returns>True only when the reader explicitly advances to confirmation.</returns>
    private bool PreviewNotebookChange(Window owner, NotebookRevision target, NotebookPage[] pages, bool restore)
    {
        var current = pages.FirstOrDefault(page => page.Id == target.Page.Id);
        var others = notebookRevisions.Where(row => row.Page.Id == target.Page.Id && !ReferenceEquals(row, target)).ToArray();
        var dialog = new Window { Title = restore ? "Preview page restore" : "Compare notebook versions",
            Width = 800, Height = 620, MinWidth = 360, MinHeight = 340 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var top = new StackPanel();
        var baseline = new ComboBox { ItemsSource = new[] { current is null ? "Page missing · recreate" : "Current · " + current.Title }
            .Concat(others.Select((row, i) => $"{i + 1} · {row.Label}")).ToArray(), SelectedIndex = 0, IsEnabled = !restore };
        AutomationProperties.SetName(baseline, "Compare from the same page");
        top.Children.Add(baseline);
        top.Children.Add(new TextBlock { Text = "To · " + target.Label, TextWrapping = TextWrapping.Wrap });
        var progress = new TextBlock { TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetLiveSetting(progress, AutomationLiveSetting.Polite);
        top.Children.Add(progress);
        var body = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        AutomationProperties.SetName(body, "Removed and added source lines");
        var navigation = new WrapPanel();
        top.Children.Add(navigation);
        NotebookDifference[] changes = Array.Empty<NotebookDifference>();
        int index = 0;
        Button? previous = null;
        Button? next = null;
        previous = WorkspacePicker.Action(navigation, "Previous", "Back", () => ShowChange(index - 1));
        next = WorkspacePicker.Action(navigation, "Next", "Forward", () => ShowChange(index + 1));
        void ShowChange(int at)
        {
            index = Math.Clamp(at, 0, Math.Max(0, changes.Length - 1));
            if (previous is not null)
            {
                previous.IsEnabled = index > 0;
            }
            if (next is not null)
            {
                next.IsEnabled = index + 1 < changes.Length;
            }
            progress.Text = changes.Length == 0 ? "Identical text. Check page titles above." :
                $"Change {index + 1} of {changes.Length} · − removed / + added";
            body.Text = changes.Length == 0 ? target.Page.Text : changes[index].Preview;
            body.ScrollToHome();
        }
        void Compare()
        {
            var from = baseline.SelectedIndex <= 0 ? current : others[baseline.SelectedIndex - 1].Page;
            changes = NotebookDifference.Compare(from?.Text ?? "", target.Page.Text);
            ShowChange(0);
        }
        baseline.SelectionChanged += (_, _) => Compare();
        var actions = WorkspaceDialog.Actions();
        if (restore)
            WorkspacePicker.Action(actions, "Continue…", "Undo", () => dialog.DialogResult = true).IsEnabled = current != target.Page;
        WorkspacePicker.Action(actions, "Back", "Back", () => dialog.DialogResult = false).IsCancel = true;
        root.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Band(top, Dock.Top));
        root.Children.Add(body);
        dialog.Content = root;
        Compare();
        return WorkspaceDialog.Show(dialog, owner) == true && restore;
    }
}
