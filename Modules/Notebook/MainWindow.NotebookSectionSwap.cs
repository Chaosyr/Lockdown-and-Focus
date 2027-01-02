using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that swaps one exact heading section of the active page with one exact heading section of another page.</summary>
    private void ShowNotebookSectionSwap()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid sourceId = ActiveNotebookPageId;
        NotebookPage sourcePage = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sourceSections = NotebookSectionExtract.Sections(sourcePage);
        var targetPages = baseline.Where(page => page.Id != sourcePage.Id).ToArray();
        var dialog = WriterDialog("Swap heading sections",
            "Choose one heading section from the active page, one different target page and one heading section from that target page. The exact source section Markdown replaces the target section range, and the exact target section Markdown replaces the source section range. Headings inside fenced code blocks are ignored. Every remaining source character and every remaining target character stay exactly in order, both changed pages get a saved revision in one checkpoint, and the active page stays on the source unless you choose to open the target.",
            out var panel, 860);
        var sourceLabel = new Label { Content = "Heading section from " + sourcePage.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sourcePicker = new ComboBox
        {
            ItemsSource = sourceSections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sourceSections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sourceLabel.Target = sourcePicker;
        AutomationProperties.SetName(sourcePicker, "Heading section on source page to swap out");
        AutomationProperties.SetHelpText(sourcePicker, "Choose one Markdown heading section from the active page. Headings inside fenced code blocks are ignored; nested headings remain part of their parent section.");
        panel.Children.Add(sourceLabel);
        panel.Children.Add(sourcePicker);
        var sourceCount = new TextBlock { Text = NotebookSectionExtract.Summary(sourcePage.Text, sourceSections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(sourceCount, "Available source heading sections to swap");
        AutomationProperties.SetLiveSetting(sourceCount, AutomationLiveSetting.Polite);
        panel.Children.Add(sourceCount);
        var targetLabel = new Label { Content = "Different target page whose section will be swapped in", Padding = new Thickness(0, 0, 0, 4) };
        var targetPicker = new ComboBox
        {
            ItemsSource = targetPages, DisplayMemberPath = nameof(NotebookPage.Title),
            IsEnabled = targetPages.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        TextSearch.SetTextPath(targetPicker, nameof(NotebookPage.Title));
        targetLabel.Target = targetPicker;
        AutomationProperties.SetName(targetPicker, "Different target notebook page for the section swap");
        AutomationProperties.SetHelpText(targetPicker, "Choose a different page whose selected heading section is exchanged with the source section. Both pages must stay unchanged while this dialog is open.");
        panel.Children.Add(targetLabel);
        panel.Children.Add(targetPicker);
        var noTargetLabel = new TextBlock
        {
            Text = targetPages.Length == 0 ? "No other notebook page exists. Create or duplicate a page first, then swap a heading section with it." : "",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(noTargetLabel, "Swap heading sections target availability");
        panel.Children.Add(noTargetLabel);
        var targetSectionLabel = new Label { Content = "Heading section from target page", Padding = new Thickness(0, 0, 0, 4) };
        var targetSectionPicker = new ComboBox
        {
            DisplayMemberPath = nameof(NotebookSection.Label), IsEnabled = false, Margin = new Thickness(0, 0, 0, 4)
        };
        targetSectionLabel.Target = targetSectionPicker;
        AutomationProperties.SetName(targetSectionPicker, "Target page heading section to swap out");
        AutomationProperties.SetHelpText(targetSectionPicker, "Choose one Markdown heading section from the selected target page. The list refreshes when the target page changes.");
        panel.Children.Add(targetSectionLabel);
        panel.Children.Add(targetSectionPicker);
        var targetCount = new TextBlock { Text = "Select a target page to list its heading sections.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(targetCount, "Available target heading sections to swap");
        AutomationProperties.SetLiveSetting(targetCount, AutomationLiveSetting.Polite);
        panel.Children.Add(targetCount);
        var openTarget = new CheckBox
        {
            Content = "Open the target page after swapping",
            IsChecked = false, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(openTarget, "Open target notebook page after swapping sections");
        AutomationProperties.SetHelpText(openTarget, "When checked, switch the active page to the target so you can review the result. Clear to stay on the source page.");
        panel.Children.Add(openTarget);
        var sourcePreview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 130, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(sourcePreview, "Source page Markdown after swap preview");
        AutomationProperties.SetHelpText(sourcePreview, "Exact resulting source page Markdown after its selected section is replaced by the target section. Read-only preview; nothing changes until Swap sections.");
        var sourcePreviewLabel = new Label { Content = "Source page after swap preview", Target = sourcePreview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(sourcePreviewLabel);
        panel.Children.Add(sourcePreview);
        var targetPreview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 150, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(targetPreview, "Target page Markdown after swap preview");
        AutomationProperties.SetHelpText(targetPreview, "Exact resulting target page Markdown after its selected section is replaced by the source section. Read-only preview; nothing changes until Swap sections.");
        var targetPreviewLabel = new Label { Content = "Target page after swap preview", Target = targetPreview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(targetPreviewLabel);
        panel.Children.Add(targetPreview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Swap heading section details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Swap heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? swap = null;
        NotebookSection? pendingSourceSection = null;
        NotebookSection? pendingTargetSection = null;
        NotebookPage? pendingTarget = null;
        Guid pendingTargetId = Guid.Empty;
        bool pendingOpen = false;
        NotebookSection? SelectedSource() => sourcePicker.SelectedItem as NotebookSection;
        NotebookPage? SelectedTarget() => targetPicker.SelectedItem as NotebookPage;
        NotebookSection? SelectedTargetSection() => targetSectionPicker.SelectedItem as NotebookSection;
        void Update()
        {
            var sourceSection = SelectedSource();
            var target = SelectedTarget();
            var targetSection = SelectedTargetSection();
            bool ready = sourceSection is not null && target is not null && targetSection is not null;
            sourcePreview.Text = ready ? NotebookSectionSwap.SourceText(sourcePage, sourceSection, targetSection) : "";
            targetPreview.Text = ready ? NotebookSectionSwap.TargetText(target!, targetSection, sourceSection) : "";
            selectedLabel.Text = NotebookSectionSwap.Summary(sourcePage, sourceSection, target, targetSection);
            if (ready)
            {
                AutomationProperties.SetName(sourcePreview, "Source page preview after swapping out " + sourceSection!.Heading);
                AutomationProperties.SetName(targetPreview, "Target page preview for " + target!.Title + " after swapping out " + targetSection!.Heading);
            }
            if (swap is not null) swap.IsEnabled = ready;
        }
        void RefreshTargetSections()
        {
            var target = SelectedTarget();
            NotebookSection[] sections = target is not null ? NotebookSectionExtract.Sections(target) : Array.Empty<NotebookSection>();
            targetSectionPicker.ItemsSource = sections;
            targetSectionPicker.IsEnabled = sections.Length > 0;
            targetSectionLabel.Content = target is null ? "Heading section from target page" : "Heading section from " + target.Title;
            targetCount.Text = target is null ? "Select a target page to list its heading sections."
                : sections.Length == 0 ? "The selected target page has no heading sections to swap. Choose a different target page."
                : NotebookSectionExtract.Summary(target.Text, sections);
            if (sections.Length > 0) targetSectionPicker.SelectedIndex = 0;
            else targetSectionPicker.SelectedIndex = -1;
            Update();
        }
        if (sourceSections.Length > 0) sourcePicker.SelectedIndex = 0;
        if (targetPages.Length > 0) targetPicker.SelectedIndex = 0;
        sourcePicker.SelectionChanged += (_, _) => Update();
        targetPicker.SelectionChanged += (_, _) => RefreshTargetSections();
        targetSectionPicker.SelectionChanged += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy source preview Markdown", "Copy", () =>
        {
            if (SelectedSource() is null || SelectedTarget() is null || SelectedTargetSection() is null)
            {
                feedback.Text = "Choose a source section, target page and target section to preview first.";
                return;
            }
            WorkspacePicker.CopyText(sourcePreview.Text, message => feedback.Text = message, "source page after swap preview");
        });
        WorkspacePicker.Action(actions, "Copy target preview Markdown", "Copy", () =>
        {
            if (SelectedSource() is null || SelectedTarget() is null || SelectedTargetSection() is null)
            {
                feedback.Text = "Choose a source section, target page and target section to preview first.";
                return;
            }
            WorkspacePicker.CopyText(targetPreview.Text, message => feedback.Text = message, "target page after swap preview");
        });
        swap = WorkspacePicker.Action(actions, "Swap sections", "Refresh", () =>
        {
            var sourceSection = SelectedSource();
            var target = SelectedTarget();
            var targetSection = SelectedTargetSection();
            if (sourceSection is null) { feedback.Text = "Select a source heading section first."; sourcePicker.Focus(); return; }
            if (target is null) { feedback.Text = "Select a different target page first."; targetPicker.Focus(); return; }
            if (target.Id == sourcePage.Id) { feedback.Text = "Choose a target page different from the source page."; targetPicker.Focus(); return; }
            if (targetSection is null) { feedback.Text = "Choose a target page with a heading section and select one target heading section."; targetSectionPicker.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(sourcePage, sourceSection) || !NotebookSectionExtract.BelongsTo(target, targetSection))
            {
                feedback.Text = "The selected source or target section no longer matches its page. Reopen the swap dialog.";
                return;
            }
            pendingSourceSection = sourceSection;
            pendingTargetSection = targetSection;
            pendingTarget = target;
            pendingTargetId = target.Id;
            pendingOpen = openTarget.IsChecked == true;
            dialog.DialogResult = true;
        });
        swap.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        RefreshTargetSections();
        dialog.Loaded += (_, _) => { sourcePicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pendingSourceSection is null || pendingTargetSection is null || pendingTarget is null)
            return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase))
            return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Swap heading sections to review the current pages.";
            return;
        }
        if (ActiveNotebookPageId != sourceId)
        {
            Status.Text = "The active notebook page changed. Reopen Swap heading sections.";
            return;
        }
        var currentSource = ActiveNotebookPage();
        if (currentSource.Id != sourcePage.Id || currentSource.Text != sourcePage.Text ||
            !NotebookSectionExtract.BelongsTo(currentSource, pendingSourceSection))
        {
            Status.Text = "The active page text changed. Reopen Swap heading sections.";
            return;
        }
        var currentTarget = currentPages.FirstOrDefault(page => page.Id == pendingTargetId);
        if (currentTarget is null || currentTarget.Id == currentSource.Id ||
            currentTarget.Title != pendingTarget.Title || currentTarget.Text != pendingTarget.Text ||
            !NotebookSectionExtract.BelongsTo(currentTarget, pendingTargetSection))
        {
            Status.Text = "The target page changed or no longer exists. Reopen Swap heading sections.";
            return;
        }
        NotebookSectionSwapResult result;
        try
        {
            result = NotebookSectionSwap.Swap(currentSource, pendingSourceSection, currentTarget, pendingTargetSection);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not swap the heading sections: " + exception.Message;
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
        Status.Text = $"Swapped section '{pendingSourceSection.Heading}' on '{sourcePage.Title}' with section '{pendingTargetSection.Heading}' on '{currentTarget.Title}'. Remaining source and target text stay in order, and both changed pages save a revision in one checkpoint.";
    }
}
