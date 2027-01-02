using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that creates a new notebook page from one heading section of the active page.</summary>
    private void ShowNotebookHeadingExtract()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid sourceId = ActiveNotebookPageId;
        NotebookPage sourcePage = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(sourcePage);
        var dialog = WriterDialog("Extract heading section",
            "Choose one heading section from the active page to copy into a new page. The heading, nested content and source line endings are kept exactly. The original page, bookmarks and revisions stay unchanged; nothing is overwritten or deleted.",
            out var panel, 720);
        var sectionLabel = new Label { Content = "Heading section from " + sourcePage.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section to extract");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section. Headings inside fenced code blocks are ignored; nested headings remain part of their parent section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(sourcePage.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var titleLabel = new Label { Content = "Title for the extracted page", Padding = new Thickness(0, 0, 0, 4) };
        var titleInput = new TextBox { Text = sections.Length > 0 ? NotebookSectionExtract.DefaultTitle(sections[0]) : "", Margin = new Thickness(0, 0, 0, 4) };
        titleLabel.Target = titleInput;
        AutomationProperties.SetName(titleInput, "Title for extracted notebook page");
        AutomationProperties.SetHelpText(titleInput, "Name for the new page only. Existing page titles are never changed; duplicate names are allowed but distinct names are easier to find.");
        var titleHint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(titleHint, "Extracted page title guidance");
        AutomationProperties.SetLiveSetting(titleHint, AutomationLiveSetting.Polite);
        panel.Children.Add(titleLabel);
        panel.Children.Add(titleInput);
        panel.Children.Add(titleHint);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 220, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Extracted section Markdown preview");
        AutomationProperties.SetHelpText(preview, "Exact Markdown copied into the new page. This preview is read-only and never changes the active page.");
        var previewLabel = new Label { Content = "Extracted page preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Selected heading section details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Extract heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? create = null;
        string autoTitle = sections.Length > 0 ? NotebookSectionExtract.DefaultTitle(sections[0]) : "";
        bool autoTitleActive = true;
        NotebookSection? pendingSection = null;
        string pendingTitle = "";
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        void Update()
        {
            var section = SelectedSection();
            string title = titleInput.Text.Trim();
            bool titleExists = NotebookSectionExtract.TitleExists(title, baseline);
            titleHint.Text = title.Length == 0
                ? "Enter a title for the new page before creating it."
                : titleExists
                    ? "A page already uses this title. Duplicate names are allowed, but a distinct name is easier to find."
                    : "Title is ready. Only the new extracted page receives this name.";
            preview.Text = section?.Markdown ?? "";
            selectedLabel.Text = NotebookSectionExtract.SelectedLabel(section);
            if (section is not null && preview.IsLoaded)
                AutomationProperties.SetName(preview, "Extracted Markdown preview for " + section.Heading);
            if (create is not null) create.IsEnabled = section is not null && title.Length > 0;
        }
        if (sections.Length > 0)
            sectionPicker.SelectedIndex = 0;
        sectionPicker.SelectionChanged += (_, _) =>
        {
            var section = SelectedSection();
            if (section is not null && autoTitleActive && string.Equals(titleInput.Text, autoTitle, StringComparison.Ordinal))
            {
                autoTitle = NotebookSectionExtract.DefaultTitle(section);
                titleInput.Text = autoTitle;
            }
            Update();
        };
        titleInput.TextChanged += (_, _) =>
        {
            if (!string.Equals(titleInput.Text, autoTitle, StringComparison.Ordinal))
                autoTitleActive = false;
            Update();
        };
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            if (preview.Text.Length == 0) { feedback.Text = "No section preview to copy yet."; return; }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "extracted notebook section");
        });
        create = WorkspacePicker.Action(actions, "Create extracted page", "Add", () =>
        {
            var section = SelectedSection();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (string.IsNullOrWhiteSpace(titleInput.Text)) { feedback.Text = "Enter a title for the extracted page."; titleInput.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(sourcePage, section))
            {
                feedback.Text = "The selected section no longer matches the active page. Close and reopen the extractor.";
                return;
            }
            pendingSection = section;
            pendingTitle = titleInput.Text;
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
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Extract heading section to review the current pages.";
            return;
        }
        if (ActiveNotebookPageId != sourceId)
        {
            Status.Text = "The active notebook page changed. Reopen Extract heading section.";
            return;
        }
        var currentSource = ActiveNotebookPage();
        if (currentSource.Id != sourcePage.Id || currentSource.Text != sourcePage.Text)
        {
            Status.Text = "The active page text changed. Reopen Extract heading section to review its headings.";
            return;
        }
        NotebookPage page;
        try
        {
            page = NotebookSectionExtract.CreatePage(currentSource, pendingSection, pendingTitle, currentPages);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not extract the heading section: " + exception.Message;
            return;
        }
        SetNotebookTarget(false, false);
        notebookPageId = page.Id;
        companion = companion with { NotebookPages = companion.NotebookPages.Append(page).ToArray() };
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        Status.Text = "Created extracted page '" + page.Title + "' from '" + sourcePage.Title + "' section '" + pendingSection.Heading + "'. Original page is unchanged.";
    }
}
