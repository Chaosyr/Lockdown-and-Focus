using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Offers an explicit preview of built-in and task-local Markdown templates before creating an independent page.</summary>
    private void ShowNotebookTemplates()
    {
        if (closing || activeTask is null)
            return;
        Guid captured = focusSessionId;
        string task = activeTask.TaskName;
        NotebookTemplate[] saved;
        try
        {
            saved = focusStore.LoadNotebookTemplates(task);
        }
        catch (Exception exception)
        {
            Status.Text = "Could not load notebook templates: " + exception.Message;
            return;
        }

        Window dialog = new() { Title = "Notebook templates", Width = 690, MinWidth = 360 };
        StackPanel body = new();
        ListBox list = new() { Height = 156 };
        WorkspacePicker.Describe(list, nameof(NotebookTemplate.Name), nameof(NotebookTemplate.Category));
        AutomationProperties.SetName(list, "Matching notebook templates");
        TextBox search = WorkspacePicker.Search(body, "Search template names and categories", list);
        body.Children.Add(list);
        TextBlock details = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) };
        AutomationProperties.SetLiveSetting(details, AutomationLiveSetting.Polite);
        body.Children.Add(details);
        TextBox title = new() { Margin = new Thickness(0, 4, 0, 6) };
        body.Children.Add(new Label { Content = "New page title", Target = title });
        body.Children.Add(title);
        TextBox preview = new()
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 180,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        body.Children.Add(new Label { Content = "Exact Markdown preview", Target = preview });
        body.Children.Add(preview);
        var actions = WorkspaceDialog.Actions();
        Button create = WorkspacePicker.Action(actions, "Create page", "Add", () => dialog.DialogResult = true);
        Button? remove = null;
        remove = WorkspacePicker.Action(actions, "Delete saved template…", "Delete", DeleteSelected);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        create.IsEnabled = remove.IsEnabled = false;

        void UpdateSelection()
        {
            NotebookTemplate? selected = list.SelectedItem as NotebookTemplate;
            preview.Text = selected?.Markdown ?? "";
            title.Text = selected?.Name ?? "";
            details.Text = selected is null ? "Choose a template to preview." :
                selected.Category + (saved.Any(item => item.Id == selected.Id) ? " · Saved for this task" : " · Built-in");
            if (remove is not null)
                remove.IsEnabled = selected is not null && saved.Any(item => item.Id == selected.Id);
            create.IsEnabled = selected is not null && !string.IsNullOrWhiteSpace(title.Text);
        }

        void Refresh()
        {
            Guid? previous = (list.SelectedItem as NotebookTemplate)?.Id;
            string previousTitle = title.Text;
            NotebookTemplate[] matching = NotebookTemplates.BuiltIn.Concat(saved)
                .Where(item => item.Matches(search.Text)).OrderBy(item => item.Category, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray();
            list.ItemsSource = matching;
            list.SelectedItem = matching.FirstOrDefault(item => item.Id == previous);
            UpdateSelection();
            if (previous is not null && (list.SelectedItem as NotebookTemplate)?.Id == previous)
                title.Text = previousTitle;
        }

        void DeleteSelected()
        {
            if (list.SelectedItem is not NotebookTemplate selected || !saved.Any(item => item.Id == selected.Id) ||
                closing || activeTask is null || captured != focusSessionId ||
                !FocusDialog.Confirm(dialog, "Delete this saved template? Existing notebook pages will not change.", "Delete template"))
                return;
            try
            {
                NotebookTemplate[] latest = focusStore.LoadNotebookTemplates(task);
                if (!latest.Any(item => item == selected))
                    throw new InvalidOperationException("The saved template changed; close and reopen the picker.");
                NotebookTemplate[] updated = latest.Where(item => item.Id != selected.Id).ToArray();
                focusStore.SaveNotebookTemplates(task, updated);
                saved = updated;
                Refresh();
            }
            catch (Exception exception)
            {
                details.Text = "Could not delete template: " + exception.Message;
            }
        }

        list.SelectionChanged += (_, _) => UpdateSelection();
        search.TextChanged += (_, _) => Refresh();
        title.TextChanged += (_, _) =>
            create.IsEnabled = list.SelectedItem is NotebookTemplate && !string.IsNullOrWhiteSpace(title.Text);
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Note",
            "Create a new page from an exact snapshot. Fill in the journal after creation. Page options can link a progress counter. No reading progress is inferred."), body, actions);
        dialog.Loaded += (_, _) => search.Focus();
        Refresh();

        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null ||
            captured != focusSessionId || list.SelectedItem is not NotebookTemplate template ||
            string.IsNullOrWhiteSpace(title.Text))
            return;
        Guid pageId = Guid.NewGuid();
        NotebookPage page = template.CreatePage(pageId, title.Text);
        SetNotebookTarget(false, false);
        notebookPageId = page.Id;
        companion = companion with { NotebookPages = companion.NotebookPages.Append(page).ToArray() };
        SynchronizeNotebook();
        SaveTaskCheckpoint();
    }

    /// <summary>Copies an explicitly selected active notebook page into a named task-local template without changing the page.</summary>
    private void SaveActiveNotebookTemplate()
    {
        if (closing || activeTask is null)
            return;
        Guid captured = focusSessionId;
        string task = activeTask.TaskName;
        NotebookPage source = ActiveNotebookPage();
        Window dialog = new() { Title = "Save notebook template", Width = 500, MinWidth = 320 };
        StackPanel body = new();
        TextBox name = new() { Text = source.Title };
        TextBox category = new() { Text = "Personal", Margin = new Thickness(0, 4, 0, 4) };
        body.Children.Add(new Label { Content = "Template name", Target = name });
        body.Children.Add(name);
        body.Children.Add(new Label { Content = "Category", Target = category });
        body.Children.Add(category);
        TextBox sourcePreview = new()
        {
            Text = source.Text, IsReadOnly = true, AcceptsReturn = true, Height = 130,
            TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        body.Children.Add(new Label { Content = "Captured Markdown (read-only)", Target = sourcePreview });
        body.Children.Add(sourcePreview);
        TextBlock feedback = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        body.Children.Add(feedback);
        var actions = WorkspaceDialog.Actions();
        Button save = WorkspacePicker.Action(actions, "Save template", "Save", Save);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void Validate() => save.IsEnabled = !string.IsNullOrWhiteSpace(name.Text) && !string.IsNullOrWhiteSpace(category.Text);
        name.TextChanged += (_, _) => Validate();
        category.TextChanged += (_, _) => Validate();
        void Save()
        {
            if (closing || activeTask is null || captured != focusSessionId ||
                string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(category.Text))
                return;
            try
            {
                NotebookTemplate[] latest = focusStore.LoadNotebookTemplates(task);
                NotebookTemplate template = new(Guid.NewGuid(), name.Text.Trim(), category.Text.Trim(), source.Text);
                if (!NotebookTemplate.ValidCatalogue(latest.Append(template).ToArray()))
                {
                    feedback.Text = "That category already has a template with this name. Choose another name.";
                    return;
                }
                focusStore.SaveNotebookTemplates(task, latest.Append(template).ToArray());
                dialog.DialogResult = true;
            }
            catch (Exception exception)
            {
                feedback.Text = "Could not save template: " + exception.Message;
            }
        }
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Save",
            "Save the captured page as a separate exact Markdown snapshot. Private task templates are not included in notebook page exports."), body, actions);
        dialog.Loaded += (_, _) => { name.Focus(); name.SelectAll(); };
        Validate();
        if (WorkspaceDialog.Show(dialog, this) == true && !closing && captured == focusSessionId)
            Status.Text = "Notebook template saved for this task.";
    }
}
