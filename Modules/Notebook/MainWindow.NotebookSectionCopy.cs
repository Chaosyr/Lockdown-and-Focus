using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that copies one exact heading section of the active page as Markdown.</summary>
    private void ShowNotebookSectionCopy()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid sourceId = ActiveNotebookPageId;
        NotebookPage sourcePage = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(sourcePage);
        var dialog = WriterDialog("Copy heading section",
            "Choose one heading section from the active page and copy its exact Markdown to the clipboard. Headings inside fenced code blocks are ignored. The page, bookmarks, revisions and task data stay unchanged; no file is written.",
            out var panel, 720);
        var sectionLabel = new Label { Content = "Heading section from " + sourcePage.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section to copy");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section. Headings inside fenced code blocks are ignored; nested headings remain part of their parent section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(sourcePage.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to copy");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 230, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Heading section Markdown copy preview");
        AutomationProperties.SetHelpText(preview, "Exact Markdown that will be copied to the clipboard. This preview is read-only and never changes the active page.");
        var previewLabel = new Label { Content = "Exact Markdown preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Selected heading section copy details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Copy heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? copy = null;
        string? copiedHeading = null;
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        void Update()
        {
            var section = SelectedSection();
            preview.Text = section?.Markdown ?? "";
            selectedLabel.Text = NotebookSectionExport.Summary(sourcePage, section);
            if (section is not null && preview.IsLoaded)
                AutomationProperties.SetName(preview, "Markdown copy preview for " + section.Heading);
            if (copy is not null) copy.IsEnabled = section is not null;
        }
        if (sections.Length > 0)
            sectionPicker.SelectedIndex = 0;
        sectionPicker.SelectionChanged += (_, _) => Update();
        copy = WorkspacePicker.Action(actions, "Copy section Markdown", "Copy", () =>
        {
            var section = SelectedSection();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase))
            {
                feedback.Text = "The task or session changed. Close and reopen Copy heading section.";
                return;
            }
            var currentPages = NotebookWorkspace.Pages(companion);
            if (!baseline.SequenceEqual(currentPages) || ActiveNotebookPageId != sourceId)
            {
                feedback.Text = "Notebook pages or the active page changed. Close and reopen Copy heading section.";
                return;
            }
            var currentSource = ActiveNotebookPage();
            if (currentSource.Id != sourcePage.Id || currentSource.Text != sourcePage.Text ||
                !NotebookSectionExtract.BelongsTo(currentSource, section))
            {
                feedback.Text = "The active page text changed. Close and reopen Copy heading section.";
                return;
            }
            string output = NotebookSectionExport.OutputText(currentSource, section);
            WorkspacePicker.CopyText(output, message => feedback.Text = message, "heading section " + section.Heading);
            copiedHeading = section.Heading;
        });
        copy.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        Update();
        dialog.Loaded += (_, _) => { sectionPicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) == true && copiedHeading is not null && !closing)
            Status.Text = $"Copied heading section '{copiedHeading}' from '{sourcePage.Title}' as exact Markdown. Page unchanged.";
    }
}
