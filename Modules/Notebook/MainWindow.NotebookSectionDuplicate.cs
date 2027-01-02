using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that duplicates one exact heading section on the active page immediately after itself.</summary>
    private void ShowNotebookSectionDuplicate()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid pageId = ActiveNotebookPageId;
        NotebookPage page = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(page);
        var dialog = WriterDialog("Duplicate heading section",
            "Choose one heading section on the active page to copy its exact Markdown immediately after itself. The original heading, body, nested headings and every other character stay unchanged; the duplicate keeps the same heading level and text and appears directly after the selected section. Headings inside fenced code blocks are ignored. If the selected section ends at the end of the page without a line ending, a matching line ending is added before the copy. The active page saves one checkpoint revision.",
            out var panel, 840);
        var sectionLabel = new Label { Content = "Heading section on " + page.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section on active page to duplicate");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section from the active page. Headings inside fenced code blocks are ignored; nested headings stay part of the copied section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(page.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to duplicate");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 240, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Active page Markdown after heading duplicate preview");
        AutomationProperties.SetHelpText(preview, "Exact resulting active page Markdown after inserting an exact copy of the selected heading section. Read-only preview; nothing changes until Duplicate heading section.");
        var previewLabel = new Label { Content = "Active page after heading duplicate preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Duplicate heading section details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Duplicate heading section status");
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
                    text = NotebookSectionDuplicate.ResultText(page, section);
                }
                catch (ArgumentException)
                {
                    text = "";
                }
            }
            preview.Text = text;
            selectedLabel.Text = NotebookSectionDuplicate.Summary(page, section);
            if (section is not null)
                AutomationProperties.SetName(preview, "Active page preview after duplicating heading " + section.Heading);
            if (apply is not null) apply.IsEnabled = section is not null && text.Length > 0;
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
            if (preview.Text.Length == 0)
            {
                feedback.Text = "The selected heading section cannot be duplicated safely.";
                return;
            }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "active page after heading duplicate preview");
        });
        apply = WorkspacePicker.Action(actions, "Duplicate heading section", "Edit", () =>
        {
            var section = SelectedSection();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(page, section))
            {
                feedback.Text = "The selected heading section no longer matches the active page. Reopen the duplicate dialog.";
                return;
            }
            try
            {
                _ = NotebookSectionDuplicate.ResultText(page, section);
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
            Status.Text = "Notebook pages changed. Reopen Duplicate heading section to review the current page.";
            return;
        }
        if (ActiveNotebookPageId != pageId)
        {
            Status.Text = "The active notebook page changed. Reopen Duplicate heading section.";
            return;
        }
        var current = ActiveNotebookPage();
        if (current.Id != page.Id || current.Title != page.Title || current.Text != page.Text ||
            !NotebookSectionExtract.BelongsTo(current, pendingSection))
        {
            Status.Text = "The active page text changed. Reopen Duplicate heading section.";
            return;
        }
        NotebookSectionDuplicateResult result;
        try
        {
            result = NotebookSectionDuplicate.Duplicate(current, pendingSection);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not duplicate the heading section: " + exception.Message;
            return;
        }
        companion = NotebookWorkspace.SetText(companion, result.Page.Id, result.Page.Text);
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        Status.Text = $"Duplicated heading '{pendingSection.Heading}' on '{page.Title}' as an exact copy directly after the original. All other text stays in order, and the active page saves a revision in one checkpoint.";
    }
}
