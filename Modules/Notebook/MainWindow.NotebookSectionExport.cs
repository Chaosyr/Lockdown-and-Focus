using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that exports one exact heading section of the active page to a chosen Markdown file.</summary>
    private void ShowNotebookSectionExport()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid sourceId = ActiveNotebookPageId;
        NotebookPage sourcePage = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(sourcePage);
        var dialog = WriterDialog("Export heading section",
            "Choose one heading section from the active page and export its exact Markdown to a local file. Headings inside fenced code blocks are ignored. The page, bookmarks, revisions and task data stay unchanged; nothing is overwritten until you confirm a save location.",
            out var panel, 720);
        var sectionLabel = new Label { Content = "Heading section from " + sourcePage.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section to export");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section. Headings inside fenced code blocks are ignored; nested headings remain part of their parent section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(sourcePage.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to export");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 230, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Heading section Markdown export preview");
        AutomationProperties.SetHelpText(preview, "Exact Markdown that will be written to the chosen file. This preview is read-only and never changes the active page.");
        var previewLabel = new Label { Content = "Exact Markdown preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Selected heading section export details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Export heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? export = null;
        NotebookSection? pendingSection = null;
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        void Update()
        {
            var section = SelectedSection();
            preview.Text = section?.Markdown ?? "";
            selectedLabel.Text = NotebookSectionExport.Summary(sourcePage, section);
            if (section is not null && preview.IsLoaded)
                AutomationProperties.SetName(preview, "Markdown export preview for " + section.Heading);
            if (export is not null) export.IsEnabled = section is not null;
        }
        if (sections.Length > 0)
            sectionPicker.SelectedIndex = 0;
        sectionPicker.SelectionChanged += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            if (preview.Text.Length == 0) { feedback.Text = "No section preview to copy yet."; return; }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "heading section export preview");
        });
        export = WorkspacePicker.Action(actions, "Export Markdown…", "Save", () =>
        {
            var section = SelectedSection();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (!NotebookSectionExport.ValidFileName(NotebookSectionExport.SuggestedFileName(sourcePage, section)))
            {
                feedback.Text = "The suggested filename is not valid. Choose another section or close.";
                return;
            }
            if (!NotebookSectionExtract.BelongsTo(sourcePage, section))
            {
                feedback.Text = "The selected section no longer matches the active page. Close and reopen the export dialog.";
                return;
            }
            pendingSection = section;
            dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        Update();
        dialog.Loaded += (_, _) => { sectionPicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pendingSection is null)
            return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase))
            return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages) || ActiveNotebookPageId != sourceId)
        {
            Status.Text = "Notebook pages or the active page changed. Reopen Export heading section.";
            return;
        }
        var currentSource = ActiveNotebookPage();
        if (currentSource.Id != sourcePage.Id || currentSource.Text != sourcePage.Text ||
            !NotebookSectionExtract.BelongsTo(currentSource, pendingSection))
        {
            Status.Text = "The active page text changed. Reopen Export heading section.";
            return;
        }
        string suggested = NotebookSectionExport.SuggestedFileName(currentSource, pendingSection);
        var file = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "Markdown (*.md)|*.md", DefaultExt = ".md",
            FileName = suggested, OverwritePrompt = true
        };
        if (file.ShowDialog(this) != true)
            return;
        try
        {
            string output = NotebookSectionExport.OutputText(currentSource, pendingSection);
            File.WriteAllText(file.FileName, output);
            Status.Text = $"Exported section '{pendingSection.Heading}' from '{currentSource.Title}' ({output.Length:N0} source characters). Page unchanged.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Status.Text = "Could not export heading section: " + exception.Message;
        }
    }
}
