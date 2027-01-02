using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that renames the visible text of one exact heading section on the active page.</summary>
    private void ShowNotebookSectionRename()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid pageId = ActiveNotebookPageId;
        NotebookPage page = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(page);
        var dialog = WriterDialog("Rename heading section",
            "Choose one heading section on the active page and enter new visible heading text. Only the heading line's visible text changes; its heading level, indentation, spacing, closing hash marks, body text, nested headings and every other character stay exactly in order. Headings inside fenced code blocks are ignored. Heading text must stay on one line and cannot end with closing hash marks. The active page saves one checkpoint revision, and choosing the current heading text is rejected so a no-op revision is not created.",
            out var panel, 840);
        var sectionLabel = new Label { Content = "Heading section on " + page.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section on active page to rename");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section from the active page. Headings inside fenced code blocks are ignored; nested headings remain part of their parent section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(page.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to rename");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var headingLabel = new Label { Content = "New heading text", Padding = new Thickness(0, 0, 0, 4) };
        var headingInput = new TextBox
        {
            IsEnabled = false, AcceptsReturn = false, TextWrapping = TextWrapping.NoWrap,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(0, 0, 0, 4)
        };
        headingLabel.Target = headingInput;
        AutomationProperties.SetName(headingInput, "New visible heading text for selected section");
        AutomationProperties.SetHelpText(headingInput, "Enter single-line visible heading text. Surrounding whitespace is trimmed, line breaks are rejected, and ending closing hash marks are rejected so the resulting heading is unambiguous.");
        panel.Children.Add(headingLabel);
        panel.Children.Add(headingInput);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 220, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Active page Markdown after heading rename preview");
        AutomationProperties.SetHelpText(preview, "Exact resulting active page Markdown after renaming the selected heading section. Read-only preview; nothing changes until Rename heading.");
        var previewLabel = new Label { Content = "Active page after heading rename preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Rename heading section details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Rename heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? rename = null;
        NotebookSection? pendingSection = null;
        string pendingHeading = "";
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        void Update()
        {
            var section = SelectedSection();
            string text = "";
            bool changed = false;
            if (section is not null)
            {
                try
                {
                    text = NotebookSectionRename.ResultText(page, section, headingInput.Text);
                    changed = text != (page.Text ?? "");
                }
                catch (ArgumentException)
                {
                    text = "";
                }
            }
            preview.Text = text;
            selectedLabel.Text = NotebookSectionRename.Summary(page, section, headingInput.Text);
            if (section is not null && changed)
                AutomationProperties.SetName(preview, "Active page preview after renaming heading " + section.Heading);
            if (rename is not null) rename.IsEnabled = section is not null && changed;
        }
        void SyncInput()
        {
            var section = SelectedSection();
            headingInput.IsEnabled = section is not null;
            headingInput.Text = section?.Heading ?? "";
            Update();
        }
        sectionPicker.SelectionChanged += (_, _) => SyncInput();
        headingInput.TextChanged += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            var section = SelectedSection();
            if (section is null)
            {
                feedback.Text = "Choose a heading section to preview first.";
                return;
            }
            if (preview.Text.Length == 0 || preview.Text == (page.Text ?? ""))
            {
                feedback.Text = "The heading text is unchanged, so there is no changed preview to copy.";
                return;
            }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "active page after heading rename preview");
        });
        rename = WorkspacePicker.Action(actions, "Rename heading", "Edit", () =>
        {
            var section = SelectedSection();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            string entered = (headingInput.Text ?? "").Trim();
            if (entered.Length == 0) { feedback.Text = "Enter new visible heading text first."; headingInput.Focus(); return; }
            if (entered.Contains('\r') || entered.Contains('\n')) { feedback.Text = "Heading text must stay on one line."; headingInput.Focus(); return; }
            if (section.Level is < 1 or > 6) { feedback.Text = "The selected heading section is not valid."; return; }
            if (entered == section.Heading) { feedback.Text = "The selected heading already uses that text. Enter a different heading."; headingInput.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(page, section))
            {
                feedback.Text = "The selected heading section no longer matches the active page. Reopen the rename dialog.";
                return;
            }
            string resultText;
            try
            {
                resultText = NotebookSectionRename.ResultText(page, section, entered);
            }
            catch (ArgumentException exception)
            {
                feedback.Text = exception.Message;
                return;
            }
            if (resultText == (page.Text ?? ""))
            {
                feedback.Text = "The selected heading already uses that text. Enter a different heading.";
                headingInput.Focus();
                return;
            }
            pendingSection = section;
            pendingHeading = entered;
            dialog.DialogResult = true;
        });
        rename.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        if (sections.Length > 0) sectionPicker.SelectedIndex = 0;
        SyncInput();
        dialog.Loaded += (_, _) => { sectionPicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pendingSection is null) return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase)) return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Rename heading section to review the current page.";
            return;
        }
        if (ActiveNotebookPageId != pageId)
        {
            Status.Text = "The active notebook page changed. Reopen Rename heading section.";
            return;
        }
        var current = ActiveNotebookPage();
        if (current.Id != page.Id || current.Title != page.Title || current.Text != page.Text ||
            !NotebookSectionExtract.BelongsTo(current, pendingSection))
        {
            Status.Text = "The active page text changed. Reopen Rename heading section.";
            return;
        }
        NotebookSectionRenameResult result;
        try
        {
            result = NotebookSectionRename.Rename(current, pendingSection, pendingHeading);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not rename the heading section: " + exception.Message;
            return;
        }
        companion = NotebookWorkspace.SetText(companion, result.Page.Id, result.Page.Text);
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        Status.Text = $"Renamed heading '{pendingSection.Heading}' to '{pendingHeading}' on '{page.Title}'. Its level and all other text stay in order, and the active page saves a revision in one checkpoint.";
    }
}
