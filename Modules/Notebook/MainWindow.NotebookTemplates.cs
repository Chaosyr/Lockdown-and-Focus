using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Input;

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

        Window dialog = new() { Title = "Notebook templates", Width = 720, MinWidth = 360 };
        StackPanel body = new();
        ListBox list = new() { Height = 156 };
        WorkspacePicker.Describe(list, nameof(NotebookTemplate.Name), nameof(NotebookTemplate.Category));
        AutomationProperties.SetName(list, "Matching notebook templates");
        AutomationProperties.SetHelpText(list, "Press Enter to create a page, Shift+F10 for row actions, or Ctrl+F to search.");
        TextBox search = WorkspacePicker.Search(body, "Search templates", list);
        ComboBox field = new()
        {
            ItemsSource = new[] { "All fields", "Name", "Category", "Markdown" }, SelectedIndex = 0,
            MinWidth = 120, Margin = new Thickness(0, 0, 8, 4)
        };
        AutomationProperties.SetName(field, "Search field");
        CheckBox matchCase = new() { Content = "Match case", Margin = new Thickness(0, 0, 8, 4) };
        CheckBox wholeWord = new() { Content = "Whole words", Margin = new Thickness(0, 0, 8, 4) };
        ComboBox source = new()
        {
            ItemsSource = new[] { "All templates", "Built-in only", "Saved for this task" }, SelectedIndex = 0,
            MinWidth = 150, Margin = new Thickness(0, 0, 8, 4)
        };
        AutomationProperties.SetName(source, "Template source");
        ComboBox category = new()
        {
            ItemsSource = new[] { "All categories" }, SelectedIndex = 0,
            MinWidth = 140, Margin = new Thickness(0, 0, 8, 4)
        };
        AutomationProperties.SetName(category, "Template category");
        ComboBox sort = new()
        {
            ItemsSource = new[] { "Category, then name", "Name A–Z", "Name Z–A", "Shortest Markdown first", "Longest Markdown first" },
            SelectedIndex = 0, MinWidth = 170, Margin = new Thickness(0, 0, 8, 4)
        };
        AutomationProperties.SetName(sort, "Template sort order");
        WrapPanel filters = new() { Margin = new Thickness(0, 0, 0, 4) };
        filters.Children.Add(new Label { Content = "Search in", Target = field, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(field);
        filters.Children.Add(matchCase);
        filters.Children.Add(wholeWord);
        filters.Children.Add(new Label { Content = "Source", Target = source, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(source);
        filters.Children.Add(new Label { Content = "Category", Target = category, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(category);
        filters.Children.Add(new Label { Content = "Sort", Target = sort, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(sort);
        body.Children.Add(filters);
        TextBlock filterStatus = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(filterStatus, AutomationLiveSetting.Polite);
        body.Children.Add(filterStatus);
        body.Children.Add(list);
        TextBlock emptyState = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4), Visibility = Visibility.Collapsed };
        AutomationProperties.SetLiveSetting(emptyState, AutomationLiveSetting.Polite);
        body.Children.Add(emptyState);
        TextBlock details = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) };
        AutomationProperties.SetLiveSetting(details, AutomationLiveSetting.Polite);
        body.Children.Add(details);
        TextBox title = new() { Margin = new Thickness(0, 4, 0, 6) };
        AutomationProperties.SetName(title, "New page title");
        body.Children.Add(new Label { Content = "New page title", Target = title });
        body.Children.Add(title);
        TextBox preview = new()
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 180,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        AutomationProperties.SetName(preview, "Exact Markdown preview");
        body.Children.Add(new Label { Content = "Exact Markdown preview", Target = preview });
        body.Children.Add(preview);
        CheckBox wrapPreview = new() { Content = "Wrap preview", IsChecked = true, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetName(wrapPreview, "Wrap Markdown preview");
        body.Children.Add(wrapPreview);
        TextBlock feedback = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        bool refreshing = false;
        Button clearFilters = WorkspacePicker.ActionButton(filters, "Clear filters", "Close");
        WrapPanel copyRow = new() { Margin = new Thickness(0, 0, 0, 4) };
        Button copyMarkdown = WorkspacePicker.Action(copyRow, "Copy Markdown", "Copy", () => CopySelected(item => item.Markdown, "Markdown"));
        Button copyName = WorkspacePicker.Action(copyRow, "Copy name", "Copy", () => CopySelected(item => item.Name, "Name"));
        Button copySummary = WorkspacePicker.Action(copyRow, "Copy summary", "Copy", () => CopySelected(item => NotebookTemplates.Summary(item, saved.Any(entry => entry.Id == item.Id)), "Summary"));
        body.Children.Add(copyRow);
        body.Children.Add(feedback);
        var actions = WorkspaceDialog.Actions();
        Button create = WorkspacePicker.Action(actions, "Create page", "Add", () => dialog.DialogResult = true);
        Button? remove = null;
        remove = WorkspacePicker.Action(actions, "Delete saved template…", "Delete", DeleteSelected);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        create.IsEnabled = remove.IsEnabled = copyMarkdown.IsEnabled = copyName.IsEnabled = copySummary.IsEnabled = false;

        void CopySelected(Func<NotebookTemplate, string> value, string label)
        {
            if (list.SelectedItem is not NotebookTemplate selected)
                return;
            WorkspacePicker.CopyText(value(selected), message => feedback.Text = label + ": " + message);
        }

        void ApplyPreviewWrap()
        {
            bool wrap = wrapPreview.IsChecked == true;
            preview.TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
            preview.HorizontalScrollBarVisibility = wrap ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        }

        void UpdateSelection()
        {
            NotebookTemplate? selected = list.SelectedItem as NotebookTemplate;
            bool isSaved = selected is not null && saved.Any(item => item.Id == selected.Id);
            preview.Text = selected?.Markdown ?? "";
            title.Text = selected?.Name ?? "";
            details.Text = selected is null ? "Choose a template to preview." : NotebookTemplates.Summary(selected, isSaved);
            if (remove is not null)
                remove.IsEnabled = isSaved;
            create.IsEnabled = selected is not null && !string.IsNullOrWhiteSpace(title.Text);
            copyMarkdown.IsEnabled = copyName.IsEnabled = copySummary.IsEnabled = selected is not null;
        }

        void Refresh()
        {
            if (refreshing)
                return;
            refreshing = true;
            try
            {
                Guid? previous = (list.SelectedItem as NotebookTemplate)?.Id;
                string previousTitle = title.Text;
                NotebookTemplate[] all = NotebookTemplates.BuiltIn.Concat(saved).ToArray();
                string[] categoryItems = new[] { "All categories" }.Concat(NotebookTemplates.Categories(all)).ToArray();
                string selectedCategory = category.SelectedItem as string ?? "All categories";
                if (!categoryItems.SequenceEqual(category.Items.Cast<string>()))
                {
                    category.ItemsSource = categoryItems;
                    category.SelectedItem = categoryItems.Contains(selectedCategory) ? selectedCategory : "All categories";
                }
                string? categoryFilter = category.SelectedItem as string;
                if (categoryFilter == "All categories")
                    categoryFilter = null;
                var query = new NotebookTemplateQuery(
                    search.Text,
                    field.SelectedIndex switch
                    {
                        1 => NotebookTemplateSearchField.Name,
                        2 => NotebookTemplateSearchField.Category,
                        3 => NotebookTemplateSearchField.Markdown,
                        _ => NotebookTemplateSearchField.All
                    },
                    matchCase.IsChecked == true,
                    wholeWord.IsChecked == true,
                    source.SelectedIndex switch
                    {
                        1 => NotebookTemplateSourceFilter.BuiltIn,
                        2 => NotebookTemplateSourceFilter.Saved,
                        _ => NotebookTemplateSourceFilter.All
                    },
                    categoryFilter,
                    sort.SelectedIndex switch
                    {
                        1 => NotebookTemplateSort.NameAscending,
                        2 => NotebookTemplateSort.NameDescending,
                        3 => NotebookTemplateSort.ShortestFirst,
                        4 => NotebookTemplateSort.LongestFirst,
                        _ => NotebookTemplateSort.CategoryThenName
                    });
                NotebookTemplate[] matching = NotebookTemplates.Filter(all, query, saved.Select(item => item.Id).ToArray());
                list.ItemsSource = matching;
                list.SelectedItem = matching.FirstOrDefault(item => item.Id == previous) ?? matching.FirstOrDefault();
                UpdateSelection();
                if (previous is not null && (list.SelectedItem as NotebookTemplate)?.Id == previous)
                    title.Text = previousTitle;
                filterStatus.Text = NotebookTemplates.FilterStatus(query, all.Length, matching.Length);
                emptyState.Visibility = matching.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                emptyState.Text = matching.Length == 0 ? "No templates match the current search and filters. Clear filters or change the search field." : "";
                clearFilters.IsEnabled = NotebookTemplates.ActiveFilterCount(query) > 0;
            }
            finally { refreshing = false; }
        }

        void ClearFilters()
        {
            refreshing = true;
            try
            {
                search.Clear();
                field.SelectedIndex = 0;
                matchCase.IsChecked = false;
                wholeWord.IsChecked = false;
                source.SelectedIndex = 0;
                category.SelectedIndex = 0;
                sort.SelectedIndex = 0;
            }
            finally { refreshing = false; }
            Refresh();
            search.Focus();
        }
        clearFilters.Click += (_, _) => ClearFilters();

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
                feedback.Text = "Saved template deleted.";
                Refresh();
            }
            catch (Exception exception)
            {
                details.Text = "Could not delete template: " + exception.Message;
            }
        }

        list.SelectionChanged += (_, _) => UpdateSelection();
        search.TextChanged += (_, _) => Refresh();
        field.SelectionChanged += (_, _) => Refresh();
        matchCase.Checked += (_, _) => Refresh();
        matchCase.Unchecked += (_, _) => Refresh();
        wholeWord.Checked += (_, _) => Refresh();
        wholeWord.Unchecked += (_, _) => Refresh();
        source.SelectionChanged += (_, _) => Refresh();
        category.SelectionChanged += (_, _) => Refresh();
        sort.SelectionChanged += (_, _) => Refresh();
        wrapPreview.Checked += (_, _) => ApplyPreviewWrap();
        wrapPreview.Unchecked += (_, _) => ApplyPreviewWrap();
        title.TextChanged += (_, _) =>
            create.IsEnabled = list.SelectedItem is NotebookTemplate && !string.IsNullOrWhiteSpace(title.Text);
        list.MouseDoubleClick += (_, args) =>
        {
            if (create.IsEnabled && args.OriginalSource is DependencyObject hit &&
                ItemsControl.ContainerFromElement(list, hit) is ListBoxItem)
                create.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && create.IsEnabled)
            {
                create.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                args.Handled = true;
            }
        };
        dialog.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
                args.Handled = true;
            }
            else if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control && create.IsEnabled)
            {
                create.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                args.Handled = true;
            }
        };
        WorkspacePicker.RowMenu(list, menu =>
        {
            WorkspacePicker.MenuAction(menu, "Create page", () =>
            {
                if (create.IsEnabled)
                    create.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            }, create.IsEnabled, "Add");
            WorkspacePicker.MenuAction(menu, "Copy Markdown", () => CopySelected(item => item.Markdown, "Markdown"), list.SelectedItem is NotebookTemplate, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy name", () => CopySelected(item => item.Name, "Name"), list.SelectedItem is NotebookTemplate, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy summary", () => CopySelected(item => NotebookTemplates.Summary(item, saved.Any(entry => entry.Id == item.Id)), "Summary"), list.SelectedItem is NotebookTemplate, "Copy");
            WorkspacePicker.MenuAction(menu, "Delete saved template…", DeleteSelected, remove?.IsEnabled == true, "Delete");
        });
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Note",
            "Create a new page from an exact snapshot. Fill in the journal after creation. Page options can link a progress counter. No reading progress is inferred."), body, actions);
        dialog.Loaded += (_, _) => search.Focus();
        ApplyPreviewWrap();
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
