using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Shows a preview dialog that creates a new merged notebook page from selected source pages.</summary>
    private void ShowNotebookMerge()
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid captured = focusSessionId;
        var baseline = NotebookWorkspace.Pages(companion);
        var dialog = WriterDialog("Merge notebook pages",
            "Choose two or more notebook pages in list order and create a new merged page. Original pages, bookmarks and revisions stay unchanged; nothing is overwritten or deleted.",
            out var panel, 760);
        var titleLabel = new Label { Content = "Title for the merged page", Target = null, Padding = new Thickness(0, 0, 0, 4) };
        var titleInput = new TextBox { Text = "Merged notebook page", Margin = new Thickness(0, 0, 0, 4) };
        titleLabel.Target = titleInput;
        AutomationProperties.SetName(titleInput, "Title for merged notebook page");
        AutomationProperties.SetHelpText(titleInput, "Name for the new merged page only. Existing page titles are never changed; duplicate names are allowed but distinct names are easier to find.");
        var titleHint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(titleHint, "Merged page title guidance");
        AutomationProperties.SetLiveSetting(titleHint, AutomationLiveSetting.Polite);
        panel.Children.Add(titleLabel);
        panel.Children.Add(titleInput);
        panel.Children.Add(titleHint);
        panel.Children.Add(new Label { Content = "Source pages (checked pages merge in the order shown)", Padding = new Thickness(0, 0, 0, 4) });
        var pageRows = new List<(NotebookPage Page, CheckBox Box)>();
        var pagePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
        foreach (var sourcePage in baseline)
        {
            var box = new CheckBox { Content = sourcePage.Title, Margin = new Thickness(0, 2, 0, 4) };
            AutomationProperties.SetName(box, "Include page " + sourcePage.Title + " in merged page");
            AutomationProperties.SetHelpText(box, "Check to copy this page into the new merged page in list order. The original page, its bookmarks and revisions stay unchanged.");
            pageRows.Add((sourcePage, box));
            pagePanel.Children.Add(box);
        }
        if (baseline.Length < 2)
            pagePanel.Children.Add(new TextBlock { Text = "This task has fewer than two notebook pages. Create another page first, then return to merge pages.", TextWrapping = TextWrapping.Wrap });
        var scroll = new ScrollViewer
        {
            MaxHeight = 170, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = pagePanel, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(scroll, "Notebook pages available for merging");
        panel.Children.Add(scroll);
        var headings = new CheckBox { Content = "Add source title headings", IsChecked = true, Margin = new Thickness(0, 0, 0, 4) };
        var rules = new CheckBox { Content = "Separate source pages with a horizontal rule", IsChecked = true, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(headings, "Add source title headings before each merged block");
        AutomationProperties.SetHelpText(headings, "Adds a level-two Markdown heading with each source page title before its verbatim text. Source text itself is not changed.");
        AutomationProperties.SetName(rules, "Separate merged pages with a horizontal rule");
        AutomationProperties.SetHelpText(rules, "Inserts a Markdown horizontal rule between successive source blocks in the new page only.");
        panel.Children.Add(headings);
        panel.Children.Add(rules);
        var countLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(countLabel, "Merged page source count");
        AutomationProperties.SetLiveSetting(countLabel, AutomationLiveSetting.Polite);
        panel.Children.Add(countLabel);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 210, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(preview, "Merged Markdown preview");
        AutomationProperties.SetHelpText(preview, "Exact Markdown that will be placed in the new page. This preview is read-only and never changes source pages.");
        panel.Children.Add(new Label { Content = "New page preview", Target = preview });
        panel.Children.Add(preview);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Merge notebook pages status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        Button? create = null;
        NotebookMergeRequest? pending = null;
        NotebookPage[] SelectedPages() => pageRows.Where(row => row.Box.IsChecked == true).Select(row => row.Page).ToArray();
        void Update()
        {
            string title = titleInput.Text.Trim();
            var selected = SelectedPages();
            bool titleExists = NotebookPageMerge.TitleExists(title, baseline);
            titleHint.Text = title.Length == 0
                ? "Enter a title for the new page before creating it."
                : titleExists
                    ? "A page already uses this title. Duplicate names are allowed, but a distinct name is easier to find."
                    : "Title is ready. Only the new merged page receives this name.";
            countLabel.Text = NotebookPageMerge.CountLabel(selected);
            if (selected.Length < 2)
                preview.Text = baseline.Length < 2
                    ? "No preview yet: at least two notebook pages are needed for a merge."
                    : "No preview yet: check at least two source pages.";
            else
                preview.Text = NotebookPageMerge.Build(selected, headings.IsChecked == true, rules.IsChecked == true);
            if (create is not null) create.IsEnabled = title.Length > 0 && selected.Length >= 2;
            if (selected.Length >= 2 && preview.IsLoaded)
                AutomationProperties.SetName(preview, "Merged Markdown preview for " + selected.Length + " source pages");
        }
        if (pageRows.Count >= 2)
        {
            pageRows[0].Box.IsChecked = true;
            pageRows[1].Box.IsChecked = true;
        }
        foreach (var row in pageRows)
        {
            row.Box.Checked += (_, _) => Update();
            row.Box.Unchecked += (_, _) => Update();
        }
        titleInput.TextChanged += (_, _) => Update();
        headings.Checked += (_, _) => Update();
        headings.Unchecked += (_, _) => Update();
        rules.Checked += (_, _) => Update();
        rules.Unchecked += (_, _) => Update();
        WorkspacePicker.Action(actions, "Copy preview Markdown", "Copy", () =>
        {
            if (preview.Text.Length == 0) { feedback.Text = "No preview to copy yet."; return; }
            WorkspacePicker.CopyText(preview.Text, message => feedback.Text = message, "merged notebook preview");
        });
        create = WorkspacePicker.Action(actions, "Create merged page", "Add", () =>
        {
            var selected = SelectedPages();
            if (selected.Length < 2) { feedback.Text = "Check at least two source pages."; return; }
            if (string.IsNullOrWhiteSpace(titleInput.Text)) { feedback.Text = "Enter a title for the merged page."; titleInput.Focus(); return; }
            var request = new NotebookMergeRequest(titleInput.Text, selected, headings.IsChecked == true, rules.IsChecked == true);
            if (!NotebookPageMerge.Valid(request, baseline)) { feedback.Text = "The merge request or current page list changed. Check the selected pages."; return; }
            pending = request;
            dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        Update();
        dialog.Loaded += (_, _) => { titleInput.Focus(); titleInput.SelectAll(); };
        if (WorkspaceDialog.Show(dialog, this) != true || pending is null)
            return;
        if (closing || activeTask is null || focusSessionId != captured || !string.Equals(activeTask.TaskName, task, StringComparison.OrdinalIgnoreCase))
            return;
        var currentPages = NotebookWorkspace.Pages(companion);
        if (!baseline.SequenceEqual(currentPages))
        {
            Status.Text = "Notebook pages changed. Reopen Merge notebook pages to review the current pages.";
            return;
        }
        if (!NotebookPageMerge.Valid(pending, currentPages))
        {
            Status.Text = "The merge request is no longer valid. Reopen Merge notebook pages.";
            return;
        }
        var page = NotebookPageMerge.CreatePage(pending, currentPages);
        SetNotebookTarget(false, false);
        notebookPageId = page.Id;
        companion = companion with { NotebookPages = companion.NotebookPages.Append(page).ToArray() };
        SynchronizeNotebook();
        SaveTaskCheckpoint();
        Status.Text = "Created merged page '" + page.Title + "' from " + pending.Sources.Length + " source page(s). Original pages are unchanged.";
    }
}
