using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that deletes one exact heading section and all nested content from the active page.</summary>
    private void ShowNotebookSectionDelete()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid pageId = ActiveNotebookPageId;
        NotebookPage page = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(page);
        var dialog = WriterDialog("Delete heading section",
            "Choose one heading section on the active page to remove it together with all nested headings and body text. The exact preview shows the resulting page: only the selected section is removed and every other character stays in its original order. Headings inside fenced code blocks are ignored. The previous saved page version stays in revision history, and the active page saves one checkpoint revision. The deletion cannot be undone from this dialog, so review the preview before confirming.",
            out var panel, 840);
        var sectionLabel = new Label { Content = "Heading section on " + page.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section on active page to delete");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section from the active page. Headings inside fenced code blocks are ignored; nested headings and body text are removed with the selected section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(page.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to delete");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 240, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Active page Markdown after heading delete preview");
        AutomationProperties.SetHelpText(preview, "Exact resulting active page Markdown after removing the selected heading section. Read-only preview; nothing changes until Delete heading section.");
        var previewLabel = new Label { Content = "Active page after heading delete preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Delete heading section details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Delete heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? apply = null;
        NotebookSection? pendingSection = null;
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        void Update()
        {
            var section = SelectedSection();
            string text = "";
            if (section is not null)
            {
                try
                {
                    text = NotebookSectionDelete.ResultText(page, section);
                }
                catch (ArgumentException)
                {
                    text = "";
                }
            }
            preview.Text = text;
            selectedLabel.Text = NotebookSectionDelete.Summary(page, section);
            if (section is not null)
                AutomationProperties.SetName(preview, "Active page preview after deleting heading " + section.Heading);
            if (apply is not null) apply.IsEnabled = section is not null && text.Length != (page.Text ?? "").Length;
        }
        sectionPicker.SelectionChanged += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            var section = SelectedSection();
            if (section is null)
            {
                feedback.Text = "Choose a heading section to preview first.";
                return;
            }
            if (preview.Text.Length == (page.Text ?? "").Length)
            {
                feedback.Text = NotebookSectionDelete.Summary(page, section);
                return;
            }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "active page after heading delete preview");
        });
        apply = WorkspacePicker.Action(actions, "Delete heading section", "Delete", () =>
        {
            var section = SelectedSection();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(page, section))
            {
                feedback.Text = "The selected heading section no longer matches the active page. Reopen the delete dialog.";
                return;
            }
            try
            {
                _ = NotebookSectionDelete.ResultText(page, section);
            }
            catch (ArgumentException exception)
            {
                feedback.Text = exception.Message;
                return;
            }
            pendingSection = section;
            dialog.DialogResult = true;
        });
        apply.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        if (sections.Length > 0) sectionPicker.SelectedIndex = 0;
        Update();
        dialog.Loaded += (_, _) => { sectionPicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pendingSection is null) return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase)) return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Delete heading section to review the current page.";
            return;
        }
        if (ActiveNotebookPageId != pageId)
        {
            Status.Text = "The active notebook page changed. Reopen Delete heading section.";
            return;
        }
        var current = ActiveNotebookPage();
        if (current.Id != page.Id || current.Title != page.Title || current.Text != page.Text ||
            !NotebookSectionExtract.BelongsTo(current, pendingSection))
        {
            Status.Text = "The active page text changed. Reopen Delete heading section.";
            return;
        }
        NotebookSectionDeleteResult result;
        try
        {
            result = NotebookSectionDelete.Delete(current, pendingSection);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not delete the heading section: " + exception.Message;
            return;
        }
        companion = NotebookWorkspace.SetText(companion, result.Page.Id, result.Page.Text);
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        Status.Text = $"Deleted heading '{pendingSection.Heading}' and {result.RemovedHeadings - 1} nested heading(s) on '{page.Title}'. All other text stays in order, the previous version stays in revision history, and the active page saves a revision in one checkpoint.";
    }
}
