using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that moves one exact heading section before or after another heading on the active page.</summary>
    private void ShowNotebookSectionReorder()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid pageId = ActiveNotebookPageId;
        NotebookPage page = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(page);
        var dialog = WriterDialog("Reorder heading section",
            "Choose one heading section to move and one different anchor heading on the active page, then choose whether to place the moved section before or after the anchor. The exact selected section Markdown moves within the active page, every other character stays in the same order, headings inside fenced code blocks are ignored, and the active page gets one saved checkpoint and revision. Choosing the section's current position is rejected so a no-op revision is not created.",
            out var panel, 840);
        var sectionLabel = new Label { Content = "Heading section to move on " + page.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 1, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section on active page to reorder");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section from the active page to move. Headings inside fenced code blocks are ignored; nested headings remain part of their parent section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(page.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to reorder");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var anchorLabel = new Label { Content = "Different anchor heading section on " + page.Title, Padding = new Thickness(0, 0, 0, 4) };
        var anchorPicker = new ComboBox
        {
            DisplayMemberPath = nameof(NotebookSection.Label), IsEnabled = false, Margin = new Thickness(0, 0, 0, 4)
        };
        anchorLabel.Target = anchorPicker;
        AutomationProperties.SetName(anchorPicker, "Anchor heading section for the reorder boundary");
        AutomationProperties.SetHelpText(anchorPicker, "Choose one different heading section from the active page. The list excludes the section you are moving and refreshes when that section changes.");
        panel.Children.Add(anchorLabel);
        panel.Children.Add(anchorPicker);
        var after = new CheckBox
        {
            Content = "Place the moved section after the anchor section",
            IsChecked = true, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(after, "Place moved heading section after the anchor section");
        AutomationProperties.SetHelpText(after, "When checked, the moved section appears immediately after the anchor section. Clear to place it immediately before the anchor section.");
        panel.Children.Add(after);
        var noAnchorLabel = new TextBlock
        {
            Text = sections.Length < 2 ? "At least two Markdown heading sections are needed to reorder this page." : "",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(noAnchorLabel, "Reorder heading section availability");
        panel.Children.Add(noAnchorLabel);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 220, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Active page Markdown after reorder preview");
        AutomationProperties.SetHelpText(preview, "Exact resulting active page Markdown after moving the selected heading section. Read-only preview; nothing changes until Reorder section.");
        var previewLabel = new Label { Content = "Active page after reorder preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Reorder heading section details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Reorder heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? reorder = null;
        NotebookSection? pendingSection = null;
        NotebookSection? pendingAnchor = null;
        bool pendingAfter = false;
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        NotebookSection? SelectedAnchor() => anchorPicker.SelectedItem as NotebookSection;
        void Update()
        {
            var section = SelectedSection();
            var anchor = SelectedAnchor();
            bool placeAfter = after.IsChecked == true;
            bool ready = section is not null && anchor is not null && section.StartLine != anchor.StartLine;
            string resultText = "";
            if (ready)
            {
                try { resultText = NotebookSectionReorder.ResultText(page, section, anchor, placeAfter); }
                catch (ArgumentException) { resultText = ""; }
            }
            preview.Text = resultText;
            selectedLabel.Text = NotebookSectionReorder.Summary(page, section, anchor, placeAfter);
            if (ready)
                AutomationProperties.SetName(preview, "Active page preview after moving " + section!.Heading + " " + (placeAfter ? "after " : "before ") + anchor!.Heading);
            if (reorder is not null) reorder.IsEnabled = ready && resultText != (page.Text ?? "");
        }
        void RefreshAnchors()
        {
            var section = SelectedSection();
            var anchors = section is null ? Array.Empty<NotebookSection>() : sections.Where(item =>
                item.StartLine != section.StartLine &&
                (item.EndLine <= section.StartLine || item.StartLine >= section.EndLine)).ToArray();
            anchorPicker.ItemsSource = anchors;
            anchorPicker.IsEnabled = anchors.Length > 0;
            noAnchorLabel.Text = sections.Length < 2
                ? "At least two Markdown heading sections are needed to reorder this page."
                : anchors.Length == 0
                    ? "This section contains the other headings or has no separate anchor section. Choose a smaller section to reorder."
                    : "";
            if (anchors.Length > 0) anchorPicker.SelectedIndex = 0;
            else anchorPicker.SelectedIndex = -1;
            Update();
        }
        if (sections.Length > 0) sectionPicker.SelectedIndex = 0;
        sectionPicker.SelectionChanged += (_, _) => RefreshAnchors();
        anchorPicker.SelectionChanged += (_, _) => Update();
        after.Checked += (_, _) => Update();
        after.Unchecked += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            if (preview.Text.Length == 0)
            {
                feedback.Text = SelectedSection() is null || SelectedAnchor() is null
                    ? "Choose a section and anchor to preview first."
                    : "The selected section is already in that position, so there is no changed preview to copy.";
                return;
            }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "active page after reorder preview");
        });
        reorder = WorkspacePicker.Action(actions, "Reorder section", "Forward", () =>
        {
            var section = SelectedSection();
            var anchor = SelectedAnchor();
            if (section is null) { feedback.Text = "Select a heading section to move first."; sectionPicker.Focus(); return; }
            if (anchor is null) { feedback.Text = "Select a different anchor heading section first."; anchorPicker.Focus(); return; }
            if (section.StartLine == anchor.StartLine) { feedback.Text = "Choose an anchor section different from the section you are moving."; anchorPicker.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(page, section) || !NotebookSectionExtract.BelongsTo(page, anchor))
            {
                feedback.Text = "The selected section or anchor no longer matches the active page. Reopen the reorder dialog.";
                return;
            }
            bool placeAfter = after.IsChecked == true;
            string resultText;
            try
            {
                resultText = NotebookSectionReorder.ResultText(page, section, anchor, placeAfter);
            }
            catch (ArgumentException exception)
            {
                feedback.Text = exception.Message;
                return;
            }
            if (resultText == (page.Text ?? ""))
            {
                feedback.Text = "The selected section is already in that position. Choose another anchor or before/after position.";
                anchorPicker.Focus();
                return;
            }
            pendingSection = section;
            pendingAnchor = anchor;
            pendingAfter = placeAfter;
            dialog.DialogResult = true;
        });
        reorder.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        RefreshAnchors();
        dialog.Loaded += (_, _) => { sectionPicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pendingSection is null || pendingAnchor is null)
            return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase))
            return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Reorder heading section to review the current page.";
            return;
        }
        if (ActiveNotebookPageId != pageId)
        {
            Status.Text = "The active notebook page changed. Reopen Reorder heading section.";
            return;
        }
        var current = ActiveNotebookPage();
        if (current.Id != page.Id || current.Title != page.Title || current.Text != page.Text ||
            !NotebookSectionExtract.BelongsTo(current, pendingSection) ||
            !NotebookSectionExtract.BelongsTo(current, pendingAnchor))
        {
            Status.Text = "The active page text changed. Reopen Reorder heading section.";
            return;
        }
        NotebookSectionReorderResult result;
        try
        {
            result = NotebookSectionReorder.Reorder(current, pendingSection, pendingAnchor, pendingAfter);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not reorder the heading section: " + exception.Message;
            return;
        }
        companion = NotebookWorkspace.SetText(companion, result.Page.Id, result.Page.Text);
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        Status.Text = $"Moved section '{pendingSection.Heading}' {(pendingAfter ? "after" : "before")} '{pendingAnchor.Heading}' on '{page.Title}'. All other text stays in order, and the active page saves a revision in one checkpoint.";
    }
}
