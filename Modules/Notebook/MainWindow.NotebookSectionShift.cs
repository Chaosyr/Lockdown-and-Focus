using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that promotes or demotes one exact heading section and all nested headings of the active page together.</summary>
    private void ShowNotebookSectionShift()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid pageId = ActiveNotebookPageId;
        NotebookPage page = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(page);
        var dialog = WriterDialog("Shift heading levels",
            "Choose one heading section on the active page and shift its heading level together with every nested heading inside it. Promote moves the whole subtree one level closer to level 1; Demote moves it one level deeper. Only the leading hash markers on heading lines in the selected subtree change, preserving indentation, spacing, closing hash marks, body text and every other character. Headings inside fenced code blocks are ignored. A shift that would go below level 1 or above level 6 is rejected, and choosing the current level is not possible because every shift changes the subtree by one level. The active page saves one checkpoint revision.",
            out var panel, 860);
        var sectionLabel = new Label { Content = "Heading section on " + page.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section on active page whose subtree levels will shift");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section from the active page. Every nested heading inside the selected section shifts together with it; headings inside fenced code blocks are ignored.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(page.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to shift");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var directionLabel = new Label { Content = "Shift direction", Padding = new Thickness(0, 0, 0, 4) };
        var directionPicker = new ComboBox
        {
            ItemsSource = new[] { "Promote one level (toward level 1)", "Demote one level (deeper)" },
            IsEnabled = false, Margin = new Thickness(0, 0, 0, 4)
        };
        directionLabel.Target = directionPicker;
        AutomationProperties.SetName(directionPicker, "Direction to shift the selected heading section and its nested headings");
        AutomationProperties.SetHelpText(directionPicker, "Promote subtracts one heading level from the selected section and all nested headings. Demote adds one. Shifts outside levels one through six are rejected.");
        panel.Children.Add(directionLabel);
        panel.Children.Add(directionPicker);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 240, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Active page Markdown after heading level shift preview");
        AutomationProperties.SetHelpText(preview, "Exact resulting active page Markdown after shifting the selected section subtree. Read-only preview; nothing changes until Shift heading levels.");
        var previewLabel = new Label { Content = "Active page after heading shift preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Shift heading levels details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Shift heading levels status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? apply = null;
        NotebookSection? pendingSection = null;
        int pendingDelta = 0;
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        int SelectedDelta() => directionPicker.SelectedIndex == 0 ? -1 : directionPicker.SelectedIndex == 1 ? 1 : 0;
        void Update()
        {
            var section = SelectedSection();
            int delta = SelectedDelta();
            bool ready = section is not null && delta is -1 or 1;
            string resultText = "";
            if (ready)
            {
                try
                {
                    resultText = NotebookSectionShift.ResultText(page, section, delta);
                }
                catch (ArgumentException)
                {
                    resultText = "";
                }
            }
            preview.Text = resultText;
            selectedLabel.Text = NotebookSectionShift.Summary(page, section, delta);
            if (section is not null)
                AutomationProperties.SetName(preview, "Active page preview after shifting heading " + section.Heading + " and nested headings");
            if (apply is not null) apply.IsEnabled = ready && resultText.Length > 0 && resultText != (page.Text ?? "");
        }
        void RefreshDirection()
        {
            var section = SelectedSection();
            directionPicker.IsEnabled = section is not null;
            directionPicker.SelectedIndex = section is null ? -1 : section.Level == 1 ? 1 : 0;
            Update();
        }
        sectionPicker.SelectionChanged += (_, _) => RefreshDirection();
        directionPicker.SelectionChanged += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            var section = SelectedSection();
            if (section is null || SelectedDelta() == 0)
            {
                feedback.Text = "Choose a section and shift direction to preview first.";
                return;
            }
            if (preview.Text.Length == 0)
            {
                feedback.Text = NotebookSectionShift.Summary(page, section, SelectedDelta());
                return;
            }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "active page after heading shift preview");
        });
        apply = WorkspacePicker.Action(actions, "Shift heading levels", "Edit", () =>
        {
            var section = SelectedSection();
            int delta = SelectedDelta();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (delta is not (-1 or 1)) { feedback.Text = "Choose Promote one level or Demote one level."; directionPicker.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(page, section))
            {
                feedback.Text = "The selected heading section no longer matches the active page. Reopen the heading shift dialog.";
                return;
            }
            string resultText;
            try
            {
                resultText = NotebookSectionShift.ResultText(page, section, delta);
            }
            catch (ArgumentException exception)
            {
                feedback.Text = exception.Message;
                directionPicker.Focus();
                return;
            }
            if (resultText == (page.Text ?? ""))
            {
                feedback.Text = "The selected section subtree cannot be shifted without changing it.";
                return;
            }
            pendingSection = section;
            pendingDelta = delta;
            dialog.DialogResult = true;
        });
        apply.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        if (sections.Length > 0) sectionPicker.SelectedIndex = 0;
        RefreshDirection();
        dialog.Loaded += (_, _) => { sectionPicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pendingSection is null) return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase)) return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Shift heading levels to review the current page.";
            return;
        }
        if (ActiveNotebookPageId != pageId)
        {
            Status.Text = "The active notebook page changed. Reopen Shift heading levels.";
            return;
        }
        var current = ActiveNotebookPage();
        if (current.Id != page.Id || current.Title != page.Title || current.Text != page.Text ||
            !NotebookSectionExtract.BelongsTo(current, pendingSection))
        {
            Status.Text = "The active page text changed. Reopen Shift heading levels.";
            return;
        }
        NotebookSectionShiftResult result;
        try
        {
            result = NotebookSectionShift.Shift(current, pendingSection, pendingDelta);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not shift the heading levels: " + exception.Message;
            return;
        }
        companion = NotebookWorkspace.SetText(companion, result.Page.Id, result.Page.Text);
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        string direction = pendingDelta < 0 ? "Promoted" : "Demoted";
        Status.Text = $"{direction} heading '{pendingSection.Heading}' and {result.HeadingCount - 1} nested heading(s) by one level on '{page.Title}'. Only subtree heading markers changed, all other text stays in order, and the active page saves a revision in one checkpoint.";
    }
}
