using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that changes the Markdown heading level of one exact heading section on the active page.</summary>
    private void ShowNotebookSectionLevel()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid pageId = ActiveNotebookPageId;
        NotebookPage page = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(page);
        var dialog = WriterDialog("Change heading level",
            "Choose one heading section on the active page and a different heading level from one through six. Only the leading hash markers on that heading line change, including its indentation and any closing hash marks; body text, nested headings and every other character stay exactly in order. Headings inside fenced code blocks are ignored. Changing a heading level can change how later headings are grouped, so review the exact preview. The active page saves one checkpoint revision, and choosing the current level is rejected so a no-op revision is not created.",
            out var panel, 840);
        var sectionLabel = new Label { Content = "Heading section on " + page.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section on active page whose level will change");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section from the active page. Headings inside fenced code blocks are ignored; nested headings remain in place when only the selected marker changes.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(page.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to change");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var levelLabel = new Label { Content = "New heading level", Padding = new Thickness(0, 0, 0, 4) };
        var levelPicker = new ComboBox
        {
            ItemsSource = new[] { "Level 1 (#)", "Level 2 (##)", "Level 3 (###)", "Level 4 (####)", "Level 5 (#####)", "Level 6 (######)" },
            IsEnabled = false, Margin = new Thickness(0, 0, 0, 4)
        };
        levelLabel.Target = levelPicker;
        AutomationProperties.SetName(levelPicker, "New heading level for selected heading section");
        AutomationProperties.SetHelpText(levelPicker, "Choose a heading level from one through six. The current level is rejected; a different level updates only the leading hash markers on the selected heading line.");
        panel.Children.Add(levelLabel);
        panel.Children.Add(levelPicker);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 220, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Active page Markdown after heading level preview");
        AutomationProperties.SetHelpText(preview, "Exact resulting active page Markdown after changing the selected heading level. Read-only preview; nothing changes until Change heading level.");
        var previewLabel = new Label { Content = "Active page after heading level preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Change heading level details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Change heading level status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? apply = null;
        NotebookSection? pendingSection = null;
        int pendingLevel = 0;
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        int SelectedLevel() => levelPicker.SelectedIndex >= 0 ? levelPicker.SelectedIndex + 1 : 0;
        void Update()
        {
            var section = SelectedSection();
            int level = SelectedLevel();
            bool ready = section is not null && level is >= 1 and <= 6;
            string resultText = "";
            bool changed = false;
            if (ready)
            {
                try
                {
                    resultText = NotebookSectionLevel.ResultText(page, section, level);
                    changed = resultText != (page.Text ?? "");
                }
                catch (ArgumentException)
                {
                    resultText = "";
                }
            }
            preview.Text = resultText;
            selectedLabel.Text = NotebookSectionLevel.Summary(page, section, level);
            if (ready && section is not null)
                AutomationProperties.SetName(preview, "Active page preview after changing heading " + section.Heading + " to level " + level);
            if (apply is not null) apply.IsEnabled = ready && changed;
        }
        void RefreshLevel()
        {
            var section = SelectedSection();
            levelPicker.IsEnabled = section is not null;
            levelPicker.SelectedIndex = section is null ? -1 : section.Level == 1 ? 1 : 0;
            Update();
        }
        sectionPicker.SelectionChanged += (_, _) => RefreshLevel();
        levelPicker.SelectionChanged += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            var section = SelectedSection();
            if (section is null || levelPicker.SelectedIndex < 0)
            {
                feedback.Text = "Choose a section and new heading level to preview first.";
                return;
            }
            if (preview.Text.Length == 0 || SelectedLevel() == section.Level)
            {
                feedback.Text = "The selected heading already uses that level, so there is no changed preview to copy.";
                return;
            }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "active page after heading level preview");
        });
        apply = WorkspacePicker.Action(actions, "Change heading level", "Edit", () =>
        {
            var section = SelectedSection();
            int level = SelectedLevel();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (level is < 1 or > 6) { feedback.Text = "Choose a heading level from one through six."; levelPicker.Focus(); return; }
            if (section.Level == level) { feedback.Text = "The selected heading already uses that level. Choose a different level."; levelPicker.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(page, section))
            {
                feedback.Text = "The selected heading section no longer matches the active page. Reopen the heading level dialog.";
                return;
            }
            string resultText;
            try
            {
                resultText = NotebookSectionLevel.ResultText(page, section, level);
            }
            catch (ArgumentException exception)
            {
                feedback.Text = exception.Message;
                return;
            }
            if (resultText == (page.Text ?? ""))
            {
                feedback.Text = "The selected heading already uses that level. Choose a different level.";
                levelPicker.Focus();
                return;
            }
            pendingSection = section;
            pendingLevel = level;
            dialog.DialogResult = true;
        });
        apply.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        if (sections.Length > 0) sectionPicker.SelectedIndex = 0;
        RefreshLevel();
        dialog.Loaded += (_, _) => { sectionPicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pendingSection is null) return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase)) return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Change heading level to review the current page.";
            return;
        }
        if (ActiveNotebookPageId != pageId)
        {
            Status.Text = "The active notebook page changed. Reopen Change heading level.";
            return;
        }
        var current = ActiveNotebookPage();
        if (current.Id != page.Id || current.Title != page.Title || current.Text != page.Text ||
            !NotebookSectionExtract.BelongsTo(current, pendingSection))
        {
            Status.Text = "The active page text changed. Reopen Change heading level.";
            return;
        }
        NotebookSectionLevelResult result;
        try
        {
            result = NotebookSectionLevel.Change(current, pendingSection, pendingLevel);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not change the heading level: " + exception.Message;
            return;
        }
        companion = NotebookWorkspace.SetText(companion, result.Page.Id, result.Page.Text);
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        Status.Text = $"Changed heading '{pendingSection.Heading}' from level {pendingSection.Level} to level {pendingLevel} on '{page.Title}'. Only the selected heading marker changed, all other text stays in order, and the active page saves a revision in one checkpoint.";
    }
}
