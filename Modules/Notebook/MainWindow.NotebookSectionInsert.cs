using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that inserts one exact heading section before or after a chosen heading of a page.</summary>
    private void ShowNotebookSectionInsert()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        Guid sourceId = ActiveNotebookPageId;
        NotebookPage sourcePage = ActiveNotebookPage();
        var baseline = NotebookWorkspace.Pages(companion);
        var sections = NotebookSectionExtract.Sections(sourcePage);
        var dialog = WriterDialog("Insert heading section",
            "Choose one heading section from the active page and insert its exact Markdown before or after a chosen heading section of a notebook page. Headings inside fenced code blocks are ignored. Existing target text stays exactly as it is and a target revision is saved. The active page stays unchanged unless it is also the target.",
            out var panel, 780);
        var sectionLabel = new Label { Content = "Heading section from " + sourcePage.Title, Padding = new Thickness(0, 0, 0, 4) };
        var sectionPicker = new ComboBox
        {
            ItemsSource = sections, DisplayMemberPath = nameof(NotebookSection.Label),
            IsEnabled = sections.Length > 0, Margin = new Thickness(0, 0, 0, 4)
        };
        sectionLabel.Target = sectionPicker;
        AutomationProperties.SetName(sectionPicker, "Heading section to insert");
        AutomationProperties.SetHelpText(sectionPicker, "Choose one Markdown heading section from the active page. Headings inside fenced code blocks are ignored; nested headings remain part of their parent section.");
        panel.Children.Add(sectionLabel);
        panel.Children.Add(sectionPicker);
        var countLabel = new TextBlock { Text = NotebookSectionExtract.Summary(sourcePage.Text, sections), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(countLabel, "Available heading sections to insert");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var targetLabel = new Label { Content = "Target page to receive the inserted section", Padding = new Thickness(0, 0, 0, 4) };
        var targetPicker = new ComboBox
        {
            ItemsSource = baseline, DisplayMemberPath = nameof(NotebookPage.Title),
            Margin = new Thickness(0, 0, 0, 4)
        };
        TextSearch.SetTextPath(targetPicker, nameof(NotebookPage.Title));
        targetLabel.Target = targetPicker;
        AutomationProperties.SetName(targetPicker, "Target notebook page for inserted section");
        AutomationProperties.SetHelpText(targetPicker, "Choose the page that receives the inserted section. Existing target text is preserved exactly and a previous saved version remains in revision history.");
        panel.Children.Add(targetLabel);
        panel.Children.Add(targetPicker);
        var anchorLabel = new Label { Content = "Target heading boundary", Padding = new Thickness(0, 0, 0, 4) };
        var anchorPicker = new ComboBox
        {
            DisplayMemberPath = nameof(NotebookSection.Label), Margin = new Thickness(0, 0, 0, 4)
        };
        anchorLabel.Target = anchorPicker;
        AutomationProperties.SetName(anchorPicker, "Target heading boundary for inserted section");
        AutomationProperties.SetHelpText(anchorPicker, "Choose a heading section of the target page. The inserted section goes before or after this exact heading section; fenced code headings are ignored.");
        panel.Children.Add(anchorLabel);
        panel.Children.Add(anchorPicker);
        var positionLabel = new Label { Content = "Insertion position", Padding = new Thickness(0, 0, 0, 4) };
        var positionPicker = new ComboBox
        {
            ItemsSource = new[] { "Before target heading", "After target heading" },
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 4)
        };
        positionLabel.Target = positionPicker;
        AutomationProperties.SetName(positionPicker, "Insertion position relative to target heading");
        AutomationProperties.SetHelpText(positionPicker, "Choose whether the exact section goes before or after the selected target heading section.");
        panel.Children.Add(positionLabel);
        panel.Children.Add(positionPicker);
        var rule = new CheckBox
        {
            Content = "Separate the inserted section with a horizontal rule",
            IsChecked = true, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(rule, "Separate inserted section with a horizontal rule");
        AutomationProperties.SetHelpText(rule, "When checked, two blank lines, three hyphens and two more blank lines separate the inserted section from existing target text at its boundary. Clear to use blank lines only.");
        panel.Children.Add(rule);
        var openTarget = new CheckBox
        {
            Content = "Open the target page after inserting",
            IsChecked = false, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(openTarget, "Open target notebook page after inserting section");
        AutomationProperties.SetHelpText(openTarget, "When checked, switch the active page to the target so you can review the result. Clear to stay on the current page.");
        panel.Children.Add(openTarget);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 220, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Inserted target page Markdown preview");
        AutomationProperties.SetHelpText(preview, "Exact resulting target page Markdown after inserting the selected section. This preview is read-only and never changes any page by itself.");
        var previewLabel = new Label { Content = "Resulting target page preview", Target = preview, Padding = new Thickness(0, 0, 0, 4) };
        panel.Children.Add(previewLabel);
        panel.Children.Add(preview);
        var selectedLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(selectedLabel, "Insert heading section details");
        AutomationProperties.SetLiveSetting(selectedLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(selectedLabel);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Insert heading section status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? insert = null;
        NotebookSection? pendingSection = null;
        NotebookSection? pendingAnchor = null;
        NotebookPage? pendingTarget = null;
        Guid pendingTargetId = Guid.Empty;
        bool pendingAfter = false;
        bool pendingRule = true;
        bool pendingOpen = false;
        NotebookSection? SelectedSection() => sectionPicker.SelectedItem as NotebookSection;
        NotebookPage? SelectedTarget() => targetPicker.SelectedItem as NotebookPage;
        NotebookSection? SelectedAnchor() => anchorPicker.SelectedItem as NotebookSection;
        bool SelectedAfter() => positionPicker.SelectedIndex == 1;
        void Update()
        {
            var section = SelectedSection();
            var target = SelectedTarget();
            var anchor = SelectedAnchor();
            bool includeRule = rule.IsChecked == true;
            bool after = SelectedAfter();
            string result = section is not null && target is not null && anchor is not null
                ? NotebookSectionInsert.ResultText(target, section, anchor, after, includeRule)
                : "";
            preview.Text = result;
            selectedLabel.Text = NotebookSectionInsert.Summary(target, section, anchor, after, includeRule);
            if (section is not null && target is not null && anchor is not null && preview.IsLoaded)
                AutomationProperties.SetName(preview, "Inserted page preview for " + target.Title + " around " + anchor.Heading);
            if (insert is not null) insert.IsEnabled = section is not null && target is not null && anchor is not null;
        }
        void RefreshAnchors()
        {
            var target = SelectedTarget();
            var anchors = target is not null ? NotebookSectionExtract.Sections(target) : Array.Empty<NotebookSection>();
            anchorPicker.ItemsSource = anchors;
            anchorPicker.IsEnabled = anchors.Length > 0;
            if (anchors.Length > 0)
            {
                int initial = 0;
                var section = SelectedSection();
                if (section is not null && target is not null && target.Id == sourcePage.Id)
                {
                    int next = Array.FindIndex(anchors, candidate => candidate.StartLine >= section.EndLine);
                    if (next >= 0) initial = next;
                }
                anchorPicker.SelectedIndex = initial;
            }
            Update();
        }
        if (sections.Length > 0)
            sectionPicker.SelectedIndex = 0;
        int defaultTarget = 0;
        for (int index = 0; index < baseline.Length; index++)
            if (baseline[index].Id != sourcePage.Id) { defaultTarget = index; break; }
        if (baseline.Length > 0)
            targetPicker.SelectedIndex = defaultTarget;
        sectionPicker.SelectionChanged += (_, _) => Update();
        targetPicker.SelectionChanged += (_, _) => RefreshAnchors();
        anchorPicker.SelectionChanged += (_, _) => Update();
        positionPicker.SelectionChanged += (_, _) => Update();
        rule.Checked += (_, _) => Update();
        rule.Unchecked += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            if (preview.Text.Length == 0) { feedback.Text = "No insert preview to copy yet."; return; }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "inserted target page preview");
        });
        insert = WorkspacePicker.Action(actions, "Insert section", "Add", () =>
        {
            var section = SelectedSection();
            var target = SelectedTarget();
            var anchor = SelectedAnchor();
            if (section is null) { feedback.Text = "Select a heading section first."; sectionPicker.Focus(); return; }
            if (target is null) { feedback.Text = "Select a target page first."; targetPicker.Focus(); return; }
            if (anchor is null) { feedback.Text = "Select a target heading boundary first."; anchorPicker.Focus(); return; }
            if (!NotebookSectionExtract.BelongsTo(sourcePage, section))
            {
                feedback.Text = "The selected section no longer matches the active page. Close and reopen the insert dialog.";
                return;
            }
            if (!NotebookSectionExtract.BelongsTo(target, anchor))
            {
                feedback.Text = "The selected target heading no longer matches the target page. Close and reopen the insert dialog.";
                return;
            }
            pendingSection = section;
            pendingAnchor = anchor;
            pendingTarget = target;
            pendingTargetId = target.Id;
            pendingAfter = SelectedAfter();
            pendingRule = rule.IsChecked == true;
            pendingOpen = openTarget.IsChecked == true;
            dialog.DialogResult = true;
        });
        insert.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        RefreshAnchors();
        dialog.Loaded += (_, _) => { sectionPicker.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pendingSection is null || pendingAnchor is null || pendingTarget is null)
            return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase))
            return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Insert heading section to review the current pages.";
            return;
        }
        if (ActiveNotebookPageId != sourceId)
        {
            Status.Text = "The active notebook page changed. Reopen Insert heading section.";
            return;
        }
        var currentSource = ActiveNotebookPage();
        if (currentSource.Id != sourcePage.Id || currentSource.Text != sourcePage.Text ||
            !NotebookSectionExtract.BelongsTo(currentSource, pendingSection))
        {
            Status.Text = "The active page text changed. Reopen Insert heading section.";
            return;
        }
        var currentTarget = currentPages.FirstOrDefault(page => page.Id == pendingTargetId);
        if (currentTarget is null || currentTarget.Title != pendingTarget.Title || currentTarget.Text != pendingTarget.Text ||
            !NotebookSectionExtract.BelongsTo(currentTarget, pendingAnchor))
        {
            Status.Text = "The target page or heading changed. Reopen Insert heading section.";
            return;
        }
        NotebookPage updated;
        try
        {
            updated = NotebookSectionInsert.Insert(currentSource, pendingSection, currentTarget, pendingAnchor, pendingAfter, pendingRule);
        }
        catch (ArgumentException exception)
        {
            Status.Text = "Could not insert the heading section: " + exception.Message;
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
        Status.Text = $"Inserted section '{pendingSection.Heading}' from '{sourcePage.Title}' {(pendingAfter ? "after" : "before")} heading '{pendingAnchor.Heading}' on '{updated.Title}' ({added:N0} source characters added). Existing target text is preserved.";
    }
}
