using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that appends one exact heading section of the active page to a chosen page.</summary>
    private void ShowNotebookSectionAppend()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid sourceId = ActiveNotebookPageId;
        NotebookPage sourcePage = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(sourcePage);
        var dialog = WriterDialog("Append heading section",
            "Choose one heading section from the active page and append its exact Markdown to the end of a chosen notebook page. Headings inside fenced code blocks are ignored. Existing target text stays exactly as it is, the result is saved with a target revision, and the active page stays unchanged unless it is also the target.",
            out var panel, 760);
        var sectionLabel = new Label { Content = "Heading section from " + sourcePage.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section to append");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section from the active page. Headings inside fenced code blocks are ignored; nested headings remain part of their parent section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(sourcePage.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to append");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var targetLabel = new Label { Content = "Target page to receive the appended section", Padding = new Thickness(0, 0, 0, 4) };
        var targetPicker = new ComboBox
        {
            ItemsSource = baseline, DisplayMemberPath = nameof(NotebookPage.Title),
            Margin = new Thickness(0, 0, 0, 4)
        };
        TextSearch.SetTextPath(targetPicker, nameof(NotebookPage.Title));
        targetLabel.Target = targetPicker;
        AutomationProperties.SetName(targetPicker, "Target notebook page for appended section");
        AutomationProperties.SetHelpText(targetPicker, "Choose the page that receives the appended section at its end. Existing target text is preserved exactly and a previous saved version remains in revision history.");
        panel.Children.Add(targetLabel);
        panel.Children.Add(targetPicker);
        var rule = new CheckBox
        {
            Content = "Separate the appended section with a horizontal rule",
            IsChecked = true, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(rule, "Separate appended section with a horizontal rule");
        AutomationProperties.SetHelpText(rule, "When checked, two blank lines, three hyphens and two more blank lines separate existing target text from the appended section. Clear to use a single blank line instead.");
        panel.Children.Add(rule);
        var openTarget = new CheckBox
        {
            Content = "Open the target page after appending",
            IsChecked = false, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(openTarget, "Open target notebook page after appending section");
        AutomationProperties.SetHelpText(openTarget, "When checked, switch the active page to the target so you can review the result. Clear to stay on the current page.");
        panel.Children.Add(openTarget);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 220, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Appended target page Markdown preview");
        AutomationProperties.SetHelpText(preview, "Exact resulting target page Markdown after appending the selected section. This preview is read-only and never changes any page by itself.");
        var previewLabel = new Label { Content = "Resulting target page preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Append heading section details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Append heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? append = null;
        NotebookSection? pendingSection = null;
        Guid pendingTargetId = Guid.Empty;
        bool pendingRule = true;
        bool pendingOpen = false;
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        NotebookPage? SelectedTarget() => targetPicker.SelectedItem as NotebookPage;
        void Update()
        {
            var section = SelectedSection();
            var target = SelectedTarget();
            bool includeRule = rule.IsChecked == true;
            string result = section is not null && target is not null
                ? NotebookSectionAppend.ResultText(target, section, includeRule)
                : "";
            preview.Text = result;
            selectedLabel.Text = NotebookSectionAppend.Summary(target, section, includeRule);
            if (section is not null && target is not null && preview.IsLoaded)
                AutomationProperties.SetName(preview, "Appended page preview for " + target.Title + " with " + section.Heading);
            if (append is not null) append.IsEnabled = section is not null && target is not null;
        }
        if (sections.Length > 0)
            sectionPicker.SelectedIndex = 0;
        int defaultTarget = 0;
        for (int index = 0; index < baseline.Length; index++)
            if (baseline[index].Id != sourcePage.Id) { defaultTarget = index; break; }
        if (baseline.Length > 0)
            targetPicker.SelectedIndex = defaultTarget;
        sectionPicker.SelectionChanged += (_, _) => Update();
        targetPicker.SelectionChanged += (_, _) => Update();
        rule.Checked += (_, _) => Update();
        rule.Unchecked += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            if (preview.Text.Length == 0) { feedback.Text = "No append preview to copy yet."; return; }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "appended target page preview");
        });
        append = WorkspacePicker.Action(actions, "Append section", "Add", () =>
        {
            var section = SelectedSection();
            var target = SelectedTarget();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (target is null) { feedback.Text = "Select a target page first."; targetPicker.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(sourcePage, section))
            {
                feedback.Text = "The selected section no longer matches the active page. Close and reopen the append dialog.";
                return;
            }
            pendingSection = section;
            pendingTargetId = target.Id;
            pendingRule = rule.IsChecked == true;
            pendingOpen = openTarget.IsChecked == true;
            dialog.DialogResult = true;
        });
        append.IsDefault = true;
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
            Status.Text = "Notebook pages changed. Reopen Append heading section to review the current pages.";
            return;
        }
        if (ActiveNotebookPageId != sourceId)
        {
            Status.Text = "The active notebook page changed. Reopen Append heading section.";
            return;
        }
        var currentSource = ActiveNotebookPage();
        if (currentSource.Id != sourcePage.Id || currentSource.Text != sourcePage.Text ||
            !NotebookSectionExtract.BelongsTo(currentSource, pendingSection))
        {
            Status.Text = "The active page text changed. Reopen Append heading section.";
            return;
        }
        var currentTarget = currentPages.FirstOrDefault(page => page.Id == pendingTargetId);
        if (currentTarget is null)
        {
            Status.Text = "The target page changed or no longer exists. Reopen Append heading section.";
            return;
        }
        NotebookPage updated;
        try
        {
            updated = NotebookSectionAppend.Append(currentSource, pendingSection, currentTarget, pendingRule);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not append the heading section: " + exception.Message;
            return;
        }
        if (pendingOpen)
        {
            SetNotebookTarget(false, false);
            notebookPageId = updated.Id;
        }
        companion = NotebookWorkspace.SetText(companion, updated.Id, updated.Text);
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        long added = updated.Text.Length - (currentTarget.Text ?? "").Length;
        Status.Text = $"Appended section '{pendingSection.Heading}' from '{sourcePage.Title}' to '{updated.Title}' ({added:N0} source characters added). Existing target text is preserved.";
    }
}
