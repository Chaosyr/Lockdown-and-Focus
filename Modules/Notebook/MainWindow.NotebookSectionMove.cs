using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that moves one exact heading section of the active page to the end of another page.</summary>
    private void ShowNotebookSectionMove()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid sourceId = ActiveNotebookPageId;
        NotebookPage sourcePage = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(sourcePage);
        var targetPages = baseline.Where(page => page.Id != sourcePage.Id).ToArray();
        var dialog = WriterDialog("Move heading section",
            "Choose one heading section from the active page and one different target page. The exact section Markdown is removed from the active page and appended to the end of the target page. Headings inside fenced code blocks are ignored. Every remaining source character and every existing target character stay exactly as it is, both changed pages get a saved revision, and the active page stays on the source unless you choose to open the target.",
            out var panel, 840);
        var sectionLabel = new Label { Content = "Heading section from " + sourcePage.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section to move");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section from the active page. Headings inside fenced code blocks are ignored; nested headings remain part of their parent section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(sourcePage.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to move");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var targetLabel = new Label { Content = "Different target page to receive the moved section", Padding = new Thickness(0, 0, 0, 4) };
        var targetPicker = new ComboBox
        {
            ItemsSource = targetPages, DisplayMemberPath = nameof(NotebookPage.Title),
            IsEnabled = targetPages.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        TextSearch.SetTextPath(targetPicker, nameof(NotebookPage.Title));
        targetLabel.Target = targetPicker;
        AutomationProperties.SetName(targetPicker, "Different target notebook page for moved section");
        AutomationProperties.SetHelpText(targetPicker, "Choose a different page that receives the moved section at its end. The active source page and every target page must have no changes since this dialog opened.");
        panel.Children.Add(targetLabel);
        panel.Children.Add(targetPicker);
        var noTargetLabel = new TextBlock
        {
            Text = targetPages.Length == 0 ? "No other notebook page exists. Create or duplicate a page first, then move a heading section to it." : "",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(noTargetLabel, "Move heading section target availability");
        panel.Children.Add(noTargetLabel);
        var rule = new CheckBox
        {
            Content = "Separate the moved section with a horizontal rule on the target page",
            IsChecked = true, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(rule, "Separate moved section with a horizontal rule on target page");
        AutomationProperties.SetHelpText(rule, "When checked, two blank lines, three hyphens and two more blank lines separate existing target text from the moved section. Clear to use blank lines only.");
        panel.Children.Add(rule);
        var openTarget = new CheckBox
        {
            Content = "Open the target page after moving",
            IsChecked = false, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(openTarget, "Open target notebook page after moving section");
        AutomationProperties.SetHelpText(openTarget, "When checked, switch the active page to the target so you can review the result. Clear to stay on the source page.");
        panel.Children.Add(openTarget);
        var sourcePreview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 130, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(sourcePreview, "Source page Markdown after move preview");
        AutomationProperties.SetHelpText(sourcePreview, "Exact resulting source page Markdown after removing the selected heading section. Read-only preview; nothing changes until Move section.");
        var sourcePreviewLabel = new Label { Content = "Source page after move preview", Target = sourcePreview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(sourcePreviewLabel);
        panel.Children.Add(sourcePreview);
        var targetPreview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 150, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(targetPreview, "Target page Markdown after move preview");
        AutomationProperties.SetHelpText(targetPreview, "Exact resulting target page Markdown after appending the moved section. Read-only preview; nothing changes until Move section.");
        var targetPreviewLabel = new Label { Content = "Target page after move preview", Target = targetPreview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(targetPreviewLabel);
        panel.Children.Add(targetPreview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Move heading section details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Move heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? move = null;
        NotebookSection? pendingSection = null;
        NotebookPage? pendingTarget = null;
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
            string sourceText = section is not null ? NotebookSectionMove.SourceText(sourcePage, section) : "";
            string targetText = section is not null && target is not null
                ? NotebookSectionMove.TargetText(target, section, includeRule)
                : "";
            sourcePreview.Text = sourceText;
            targetPreview.Text = targetText;
            selectedLabel.Text = NotebookSectionMove.Summary(sourcePage, section, target, includeRule);
            if (section is not null && target is not null && targetPreview.IsLoaded)
            {
                AutomationProperties.SetName(sourcePreview, "Source page preview after moving " + section.Heading);
                AutomationProperties.SetName(targetPreview, "Target page preview for " + target.Title + " with moved " + section.Heading);
            }
            if (move is not null) move.IsEnabled = section is not null && target is not null;
        }
        if (sections.Length > 0)
            sectionPicker.SelectedIndex = 0;
        if (targetPages.Length > 0)
            targetPicker.SelectedIndex = 0;
        sectionPicker.SelectionChanged += (_, _) => Update();
        targetPicker.SelectionChanged += (_, _) => Update();
        rule.Checked += (_, _) => Update();
        rule.Unchecked += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy source preview Markdown", "Copy", () =>
        {
            if (sourcePreview.Text.Length == 0 && SelectedSection() is null) { feedback.Text = "No source move preview to copy yet."; return; }
            WorkspacePicker.CopyText(sourcePreview.Text, message => feedback.Text = message, "source page after move preview");
        });
        WorkspacePicker.Action(actions, "Copy target preview Markdown", "Copy", () =>
        {
            if (targetPreview.Text.Length == 0) { feedback.Text = "No target move preview to copy yet."; return; }
            WorkspacePicker.CopyText(targetPreview.Text, message => feedback.Text = message, "target page after move preview");
        });
        move = WorkspacePicker.Action(actions, "Move section", "Add", () =>
        {
            var section = SelectedSection();
            var target = SelectedTarget();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (target is null) { feedback.Text = "Select a different target page first."; targetPicker.Focus(); return; }
            if (target.Id == sourcePage.Id) { feedback.Text = "Choose a target page different from the source page."; targetPicker.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(sourcePage, section))
            {
                feedback.Text = "The selected section no longer matches the active page. Close and reopen the move dialog.";
                return;
            }
            pendingSection = section;
            pendingTarget = target;
            pendingTargetId = target.Id;
            pendingRule = rule.IsChecked == true;
            pendingOpen = openTarget.IsChecked == true;
            dialog.DialogResult = true;
        });
        move.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        Update();
        dialog.Loaded += (_, _) => { sectionPicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pendingSection is null || pendingTarget is null)
            return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase))
            return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Move heading section to review the current pages.";
            return;
        }
        if (ActiveNotebookPageId != sourceId)
        {
            Status.Text = "The active notebook page changed. Reopen Move heading section.";
            return;
        }
        var currentSource = ActiveNotebookPage();
        if (currentSource.Id != sourcePage.Id || currentSource.Text != sourcePage.Text ||
            !NotebookSectionExtract.BelongsTo(currentSource, pendingSection))
        {
            Status.Text = "The active page text changed. Reopen Move heading section.";
            return;
        }
        var currentTarget = currentPages.FirstOrDefault(page => page.Id == pendingTargetId);
        if (currentTarget is null || currentTarget.Id == currentSource.Id ||
            currentTarget.Title != pendingTarget.Title || currentTarget.Text != pendingTarget.Text)
        {
            Status.Text = "The target page changed or no longer exists. Reopen Move heading section.";
            return;
        }
        NotebookSectionMoveResult result;
        try
        {
            result = NotebookSectionMove.Move(currentSource, pendingSection, currentTarget, pendingRule);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not move the heading section: " + exception.Message;
            return;
        }
        companion = NotebookWorkspace.SetText(companion, result.Source.Id, result.Source.Text);
        companion = NotebookWorkspace.SetText(companion, result.Target.Id, result.Target.Text);
        if (pendingOpen)
        {
            SetNotebookTarget(false, false);
            notebookPageId = result.Target.Id;
        }
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        long removed = (currentSource.Text ?? "").Length - result.Source.Text.Length;
        long added = result.Target.Text.Length - (currentTarget.Text ?? "").Length;
        Status.Text = $"Moved section '{pendingSection.Heading}' from '{sourcePage.Title}' to '{currentTarget.Title}' ({removed:N0} source characters removed, {added:N0} added). Remaining source text and existing target text are preserved, and both changed pages save a revision.";
    }
}
