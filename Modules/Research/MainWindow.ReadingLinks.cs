using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Refreshes only the active page's reference. It never infers progress from page content.</summary>
    private void RefreshReadingLink()
    {
        if (ReadingLinkButton is null) return;
        if (activeTask is null || !studyPlan.ReadingLinks.TryGetValue(ActiveNotebookPageId, out Guid id))
        {
            if (ReadingLinkButton.Visibility == Visibility.Collapsed) return;
            ReadingLinkButton.Visibility = Visibility.Collapsed;
            ReadingLinkButton.Content = "";
            ReadingLinkButton.ToolTip = null;
            return;
        }
        string text = studyPlan.DescribeReadingGoal(id, progress);
        string caption = "Linked · " + text;
        if (ReadingLinkButton.Visibility == Visibility.Visible && Equals(ReadingLinkButton.Content, caption)) return;
        ReadingLinkButton.Content = caption;
        ReadingLinkButton.ToolTip = text + Environment.NewLine + "Review, change or remove the link.";
        ReadingLinkButton.Visibility = Visibility.Visible;
    }

    /// <summary>Opens the link chooser from the active page's status area.</summary>
    private void ReadingLink_Click(object sender, RoutedEventArgs e) => ShowReadingLink();

    /// <summary>Associates the active notebook page with an existing counter after explicit confirmation.</summary>
    private void ShowReadingLink()
    {
        if (activeTask is null || closing) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        var page = ActiveNotebookPage();
        StudyPlan original;
        try { original = focusStore.LoadStudyPlan(task); }
        catch (Exception error) { WorkspaceDialog.ShowReport(this, "Could not open links", error.Message); return; }

        var dialog = new Window { Title = "Link reading progress", Width = 540, MinWidth = 320 };
        var body = new StackPanel();
        bool linked = original.ReadingLinks.TryGetValue(page.Id, out Guid current);
        var ids = original.Objectives.Select(item => item.Id).Prepend(Guid.Empty).ToArray();
        var choices = new ListBox
        {
            ItemsSource = ids.Select((id, index) => index == 0 ? original.DescribeReadingGoal(id, progress) :
                $"Objective {index} · {original.DescribeReadingGoal(id, progress)}").ToArray(),
            SelectedIndex = linked ? Array.IndexOf(ids, current) : -1,
            MinHeight = 80, MaxHeight = 220
        };
        body.Children.Add(new TextBlock { Text = linked ? "Current · " + original.DescribeReadingGoal(current, progress) :
            "This page has no linked goal.", TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new Label { Content = "Show this counter beside the page statistics", Target = choices });
        body.Children.Add(choices);
        body.Children.Add(new TextBlock { Text = "Only the link changes. Edit progress separately in Focus tools or Plan. Reading, writing and saving never increment a counter.", TextWrapping = TextWrapping.Wrap });
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(message, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(message);
        bool SamePage() => !closing && activeTask is not null && captured == focusSessionId &&
            ActiveNotebookPageId == page.Id && NotebookWorkspace.Pages(companion).Any(item => item.Id == page.Id);
        void Save(Guid? target)
        {
            if (!SamePage()) { message.Text = "The page changed. Close and reopen this dialog."; return; }
            try
            {
                var updated = original.WithReadingGoal(page.Id, target);
                focusStore.SaveStudyPlan(task, original, updated);
                studyPlan = updated;
                dialog.DialogResult = true;
            }
            catch (Exception error) { message.Text = "Could not save link. " + error.Message; }
        }
        var actions = WorkspaceDialog.Actions();
        var save = WorkspacePicker.Action(actions, "Save link", "Save", () =>
        {
            if (choices.SelectedIndex >= 0) Save(ids[choices.SelectedIndex]);
        });
        void SelectionChanged() => save.IsEnabled = choices.SelectedIndex >= 0 && (!linked || ids[choices.SelectedIndex] != current);
        choices.SelectionChanged += (_, _) => SelectionChanged();
        SelectionChanged();
        WorkspacePicker.Action(actions, "Unlink", "Minus", () => Save(null)).IsEnabled = linked;
        bool review = false;
        if (linked)
        {
            WorkspacePicker.Action(actions, current == Guid.Empty ? "Edit primary goal…" : "Open plan…", "Edit", () =>
            {
                review = true;
                dialog.DialogResult = true;
            }).ToolTip = "Open the currently linked counter editor without applying a draft change.";
        }
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Link reading progress", "Note", page.Title), body, actions);
        WorkspacePicker.EnableActionArrows(dialog);
        if (WorkspaceDialog.Show(dialog, this) != true || !SamePage()) return;
        if (review)
        {
            if (current == Guid.Empty) OpenFocusTools(FocusToolsPage.Progress);
            else ShowStudyPlan(this);
        }
        RefreshSessionIndicators();
    }
}
