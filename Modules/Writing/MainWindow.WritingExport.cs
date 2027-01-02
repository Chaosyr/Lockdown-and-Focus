using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Writing;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Opens reusable plain-text snippets for the active task and inserts one at the verified notebook selection.</summary>
    /// <param name="second">Whether the secondary split editor is the intended insertion target.</param>
    /// <param name="formatted">Whether the formatted notebook editor was the intended insertion target.</param>
    private void ShowNotebookSnippets(bool second, bool formatted)
    {
        if (closing || activeTask is null)
            return;
        if (!NotebookAvailable(MainContentFrame.Content) || NotebookPanel.Visibility != Visibility.Visible)
        {
            Status.Text = "Open the notebook to insert a text snippet.";
            return;
        }
        if (second && !splitNotebook)
            second = false;
        SetNotebookTarget(second, formatted);
        if (!PrepareActiveSourceSelection())
            return;
        var editor = ActiveNotebookSource;
        Guid session = focusSessionId, pageId = ActiveNotebookPageId;
        string task = activeTask.TaskName;
        string original = editor.Text;
        int start = editor.SelectionStart, length = editor.SelectionLength;
        NotebookSnippet[] saved;
        try
        {
            saved = focusStore.LoadNotebookSnippets(task);
        }
        catch (Exception exception)
        {
            Status.Text = "Could not load text snippets: " + exception.Message;
            return;
        }

        var dialog = WriterDialog("Text snippets",
            "Search, preview and insert reusable plain-text citation shells, code fences and note structures. Saved snippets belong to this task only. Body text stays plain text, placeholders are edited before insertion, and Insert requires the verified active notebook selection with no file or task side effects.",
            out var panel, 720);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(summary, "Text snippets summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);

        var filters = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        var search = new TextBox
        {
            Width = 260, Margin = new Thickness(0, 0, 8, 4),
            ToolTip = "Filter snippets by name, category or body. Filtering changes nothing."
        };
        AutomationProperties.SetName(search, "Search text snippets");
        AutomationProperties.SetHelpText(search, "Type literal words to filter snippet names, categories and bodies. Filtering never changes saved snippets or notebook text.");
        var category = new ComboBox
        {
            ItemsSource = new[] { "All categories" }, SelectedIndex = 0,
            MinWidth = 150, Margin = new Thickness(0, 0, 8, 4)
        };
        AutomationProperties.SetName(category, "Text snippet category filter");
        AutomationProperties.SetHelpText(category, "Choose a category to restrict the visible snippets. Changing the filter changes nothing else.");
        var wrapPreview = new CheckBox { Content = "Wrap preview", IsChecked = true, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(wrapPreview, "Wrap snippet preview");
        filters.Children.Add(new Label { Content = "Search", Target = search, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(search);
        filters.Children.Add(new Label { Content = "Category", Target = category, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(category);
        filters.Children.Add(wrapPreview);
        panel.Children.Add(filters);

        var list = new ListBox
        {
            DisplayMemberPath = nameof(NotebookSnippet.Display),
            MinHeight = 150, MaxHeight = 210,
            Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(list, "Available text snippets");
        AutomationProperties.SetHelpText(list, "Use Up and Down to choose a snippet. Enter or Ctrl+Enter inserts the selected snippet; Shift+F10 opens actions.");
        panel.Children.Add(list);
        var empty = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4), Visibility = Visibility.Collapsed };
        AutomationProperties.SetLiveSetting(empty, AutomationLiveSetting.Polite);
        panel.Children.Add(empty);

        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            Height = 132, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Selected snippet plain-text preview");
        AutomationProperties.SetHelpText(preview, "Read-only preview of the selected snippet body, including its editable placeholders. Previewing never inserts or saves anything.");
        panel.Children.Add(new Label { Content = "Snippet preview", Target = preview });
        panel.Children.Add(preview);
        var details = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(details, AutomationLiveSetting.Polite);
        panel.Children.Add(details);

        var manage = new WrapPanel();
        panel.Children.Add(manage);

        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        var actions = WriterActions(dialog);
        var insert = WorkspacePicker.Action(actions, "Insert snippet", "Note", () => { });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;

        bool refreshing = false;
        var builtInIds = NotebookSnippets.BuiltIn.Select(item => item.Id).ToHashSet();
        NotebookSnippet? chosen = null;
        string? chosenRendered = null;

        Button editButton = null!, deleteButton = null!, copyBody = null!, copySummary = null!;
        var addButton = WorkspacePicker.Action(manage, "Add snippet…", "Add", AddSnippet);
        editButton = WorkspacePicker.Action(manage, "Edit snippet…", "Edit", EditSnippet);
        deleteButton = WorkspacePicker.Action(manage, "Delete saved snippet…", "Delete", DeleteSnippet);
        copyBody = WorkspacePicker.Action(manage, "Copy snippet", "Copy", CopySnippetBody);
        copySummary = WorkspacePicker.Action(manage, "Copy summary", "Copy", CopySnippetSummary);
        AutomationProperties.SetName(addButton, "Add saved text snippet");
        AutomationProperties.SetName(editButton, "Edit selected saved text snippet");
        AutomationProperties.SetName(deleteButton, "Delete selected saved text snippet");
        AutomationProperties.SetHelpText(deleteButton, "Deletes only the selected task-local snippet after confirmation. Built-in snippets cannot be deleted and existing notebook text is unchanged.");

        bool IsSaved(NotebookSnippet? snippet) => snippet is not null && saved.Any(item => item.Id == snippet.Id);

        void UpdateSelection()
        {
            var selected = list.SelectedItem as NotebookSnippet;
            bool savedItem = IsSaved(selected);
            preview.Text = selected?.Body ?? "";
            details.Text = NotebookSnippets.Summary(selected, selected is not null && !savedItem);
            WorkspacePicker.SetActionState(insert, selected is not null,
                "Insert this plain text at the verified active notebook selection.", "Choose a snippet first.");
            WorkspacePicker.SetActionState(editButton, savedItem,
                "Edit the selected task-local snippet draft.", selected is null ? "Choose a saved snippet first." : "Built-in snippets are read-only; add a saved copy to edit.");
            WorkspacePicker.SetActionState(deleteButton, savedItem,
                "Delete only the selected saved snippet after confirmation.", selected is null ? "Choose a saved snippet first." : "Built-in snippets cannot be deleted.");
            copyBody.IsEnabled = copySummary.IsEnabled = selected is not null;
            summary.Text = $"{NotebookSnippets.BuiltIn.Count + saved.Length:N0} snippet(s) available · {saved.Length:N0} saved for this task · Plain text only; nothing is inserted or saved until you choose an explicit action.";
            AutomationProperties.SetItemStatus(summary, summary.Text);
        }

        void Refresh(string? keepId = null)
        {
            if (refreshing) return;
            refreshing = true;
            try
            {
                Guid? previous = keepId is not null && Guid.TryParse(keepId, out Guid parsed) ? parsed : (list.SelectedItem as NotebookSnippet)?.Id;
                NotebookSnippet[] all = NotebookSnippets.BuiltIn.Concat(saved).ToArray();
                string[] categories = new[] { "All categories" }.Concat(NotebookSnippets.Categories(all)).ToArray();
                string currentCategory = category.SelectedItem as string ?? "All categories";
                if (!categories.SequenceEqual(category.Items.Cast<string>()))
                {
                    category.ItemsSource = categories;
                    category.SelectedItem = categories.Contains(currentCategory) ? currentCategory : "All categories";
                }
                string? filter = category.SelectedItem as string;
                if (filter == "All categories") filter = null;
                NotebookSnippet[] matching = NotebookSnippets.Filter(all, search.Text, filter);
                list.ItemsSource = matching;
                list.SelectedItem = matching.FirstOrDefault(item => item.Id == previous) ?? matching.FirstOrDefault();
                UpdateSelection();
                empty.Visibility = matching.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                empty.Text = matching.Length == 0 ? (all.Length == 0 ? "No snippets available." : "No snippets match the current search and category. Clear the search or choose All categories.") : "";
                feedback.Text = matching.Length == 0 ? "" : $"{matching.Length:N0} matching snippet(s). Preview only; choose Insert snippet to use the selected text.";
            }
            finally { refreshing = false; }
        }

        void ApplyPreviewWrap()
        {
            bool wrap = wrapPreview.IsChecked == true;
            preview.TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
            preview.HorizontalScrollBarVisibility = wrap ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        }

        void CopySnippetBody()
        {
            if (list.SelectedItem is NotebookSnippet selected)
                WorkspacePicker.CopyText(selected.Body, message => feedback.Text = "Snippet body: " + message, "snippet body");
        }

        void CopySnippetSummary()
        {
            if (list.SelectedItem is NotebookSnippet selected)
                WorkspacePicker.CopyText(NotebookSnippets.Summary(selected, !IsSaved(selected)), message => feedback.Text = "Summary: " + message, "snippet summary");
        }

        string? AskPlaceholders(Window owner, NotebookSnippet snippet)
        {
            string[] placeholders = NotebookSnippets.Placeholders(snippet.Body);
            if (placeholders.Length == 0)
                return snippet.Body;
            var fill = WriterDialog("Fill snippet placeholders",
                $"Enter values for the placeholders in '{snippet.Name}'. Values are plain text; nothing is inserted until you choose Insert snippet.",
                out var fillPanel, 560);
            var fields = new Dictionary<string, TextBox>(StringComparer.OrdinalIgnoreCase);
            foreach (string placeholder in placeholders)
            {
                var box = new TextBox { Margin = new Thickness(0, 0, 0, 4), ToolTip = "Value for {{" + placeholder + "}}" };
                AutomationProperties.SetName(box, "Snippet placeholder " + placeholder);
                AutomationProperties.SetHelpText(box, "Enter plain text to replace {{" + placeholder + "}}. This does not change stored snippets or notebook text until Insert snippet.");
                fields[placeholder] = box;
                fillPanel.Children.Add(new Label { Content = placeholder, Target = box });
                fillPanel.Children.Add(box);
            }
            var fillPreview = new TextBox
            {
                IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                Height = 160, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(6), Margin = new Thickness(0, 6, 0, 4)
            };
            AutomationProperties.SetName(fillPreview, "Rendered snippet preview");
            fillPanel.Children.Add(new Label { Content = "Rendered snippet preview", Target = fillPreview });
            fillPanel.Children.Add(fillPreview);
            var fillStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            AutomationProperties.SetLiveSetting(fillStatus, AutomationLiveSetting.Polite);
            fillPanel.Children.Add(fillStatus);
            var fillActions = WriterActions(fill);
            var confirmInsert = WorkspacePicker.Action(fillActions, "Insert snippet", "Note", () => { });
            WorkspacePicker.Action(fillActions, "Cancel", "Close", () => fill.DialogResult = false).IsCancel = true;
            Dictionary<string, string> Values() => fields
                .Where(pair => !string.IsNullOrWhiteSpace(pair.Value.Text))
                .ToDictionary(pair => pair.Key, pair => pair.Value.Text, StringComparer.OrdinalIgnoreCase);
            string? result = null;
            void RefreshFill()
            {
                var values = Values();
                fillPreview.Text = NotebookSnippets.Render(snippet.Body, values);
                string[] missing = NotebookSnippets.MissingPlaceholders(snippet.Body, values);
                WorkspacePicker.SetActionState(confirmInsert, missing.Length == 0,
                    "Insert the rendered plain text into the active notebook selection after closing this dialog.",
                    missing.Length == 0 ? "" : "Fill every placeholder first: " + string.Join(", ", missing));
                fillStatus.Text = missing.Length == 0
                    ? "All placeholders filled. Preview only; nothing changes until Insert snippet."
                    : "Missing placeholder value(s): " + string.Join(", ", missing) + ". Nothing changes yet.";
            }
            foreach (var pair in fields)
            {
                var box = pair.Value;
                box.TextChanged += (_, _) => RefreshFill();
            }
            confirmInsert.Click += (_, _) =>
            {
                var values = Values();
                if (NotebookSnippets.MissingPlaceholders(snippet.Body, values).Length > 0)
                {
                    RefreshFill();
                    return;
                }
                result = NotebookSnippets.Render(snippet.Body, values);
                fill.DialogResult = true;
            };
            fill.Loaded += (_, _) => { if (fields.Count > 0) fields.Values.First().Focus(); };
            RefreshFill();
            return WorkspaceDialog.Show(fill, owner) == true ? result : null;
        }

        void FinishInsert()
        {
            if (list.SelectedItem is not NotebookSnippet selected)
            {
                feedback.Text = "Choose a snippet first.";
                return;
            }
            string? rendered = AskPlaceholders(dialog, selected);
            if (rendered is null)
            {
                feedback.Text = "Placeholder entry cancelled. Nothing was inserted.";
                return;
            }
            chosen = selected;
            chosenRendered = rendered;
            dialog.DialogResult = true;
        }

        void AddSnippet() => EditSnippetCore(null);
        void EditSnippet() => EditSnippetCore(list.SelectedItem as NotebookSnippet);

        void EditSnippetCore(NotebookSnippet? editing)
        {
            if (editing is not null && !IsSaved(editing))
            {
                feedback.Text = "Built-in snippets are read-only. Add a saved snippet to create an editable copy.";
                return;
            }
            string? taskAtOpen = activeTask?.TaskName;
            Guid sessionAtOpen = focusSessionId;
            var edit = WriterDialog(editing is null ? "Add text snippet" : "Edit text snippet",
                "Define plain-text content for this task. Use {{placeholder}} names for values entered at insertion time. Saving changes only this task's snippet catalogue; notebook pages are unchanged.",
                out var editPanel, 620);
            TextBox nameBox = new() { Text = editing?.Name ?? "", Margin = new Thickness(0, 0, 0, 4) };
            TextBox categoryBox = new() { Text = editing?.Category ?? "Personal", Margin = new Thickness(0, 0, 0, 4) };
            TextBox bodyBox = new()
            {
                Text = editing?.Body ?? "", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                Height = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4)
            };
            AutomationProperties.SetName(nameBox, "Snippet name");
            AutomationProperties.SetName(categoryBox, "Snippet category");
            AutomationProperties.SetName(bodyBox, "Snippet plain-text body");
            editPanel.Children.Add(new Label { Content = "Name", Target = nameBox });
            editPanel.Children.Add(nameBox);
            editPanel.Children.Add(new Label { Content = "Category", Target = categoryBox });
            editPanel.Children.Add(categoryBox);
            editPanel.Children.Add(new Label { Content = "Plain-text body", Target = bodyBox });
            editPanel.Children.Add(bodyBox);
            var placeholderInfo = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            editPanel.Children.Add(placeholderInfo);
            var editFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            AutomationProperties.SetLiveSetting(editFeedback, AutomationLiveSetting.Polite);
            editPanel.Children.Add(editFeedback);
            var editActions = WriterActions(edit);
            var save = WorkspacePicker.Action(editActions, "Save snippet", "Save", () => { });
            WorkspacePicker.Action(editActions, "Cancel", "Close", () => edit.DialogResult = false).IsCancel = true;
            void RefreshEditState()
            {
                string[] placeholders = NotebookSnippets.Placeholders(bodyBox.Text);
                placeholderInfo.Text = placeholders.Length == 0
                    ? "No editable placeholders detected. Body text is inserted exactly as written."
                    : "Editable placeholders detected: " + string.Join(", ", placeholders) + ". Each value is requested before insertion; snippet body stays plain text.";
                WorkspacePicker.SetActionState(save,
                    !string.IsNullOrWhiteSpace(nameBox.Text) && !string.IsNullOrWhiteSpace(categoryBox.Text) && !string.IsNullOrWhiteSpace(bodyBox.Text),
                    "Save this snippet to the task-local plain-text catalogue with a backup and stale-change check.",
                    "Enter a name, category and non-empty plain-text body first.");
            }
            nameBox.TextChanged += (_, _) => RefreshEditState();
            categoryBox.TextChanged += (_, _) => RefreshEditState();
            bodyBox.TextChanged += (_, _) => RefreshEditState();
            save.Click += (_, _) =>
            {
                if (closing || activeTask is null || taskAtOpen != activeTask.TaskName || sessionAtOpen != focusSessionId)
                {
                    editFeedback.Text = "The task or session changed. Reopen text snippets before saving.";
                    return;
                }
                string taskNow = activeTask.TaskName;
                string error;
                var candidate = editing is null
                    ? NotebookSnippets.Create(Guid.NewGuid(), nameBox.Text, categoryBox.Text, bodyBox.Text, out error)
                    : NotebookSnippets.Edit(editing, nameBox.Text, categoryBox.Text, bodyBox.Text, out error);
                if (candidate is null)
                {
                    editFeedback.Text = error;
                    return;
                }
                try
                {
                    NotebookSnippet[] latest = focusStore.LoadNotebookSnippets(taskNow);
                    if (!NotebookSnippets.SameCatalogue(latest, saved))
                    {
                        editFeedback.Text = "Saved text snippets changed. Close and reopen the chooser before saving.";
                        return;
                    }
                    NotebookSnippet[] updated = editing is null
                        ? latest.Append(candidate).ToArray()
                        : latest.Select(item => item.Id == editing.Id ? candidate : item).ToArray();
                    if (!NotebookSnippets.ValidCatalogue(updated))
                    {
                        editFeedback.Text = "That category already has a saved snippet with this name. Choose another name or category.";
                        return;
                    }
                    focusStore.SaveNotebookSnippets(taskNow, latest, updated);
                    saved = updated;
                    edit.DialogResult = true;
                    feedback.Text = editing is null ? "Saved text snippet added." : "Saved text snippet updated.";
                }
                catch (Exception exception)
                {
                    editFeedback.Text = "Could not save text snippet: " + exception.Message;
                }
            };
            edit.Loaded += (_, _) => { nameBox.Focus(); nameBox.SelectAll(); };
            RefreshEditState();
            if (WorkspaceDialog.Show(edit, dialog) != true || closing || activeTask is null || sessionAtOpen != focusSessionId)
                return;
            Refresh(editing?.Id.ToString());
        }

        void DeleteSnippet()
        {
            if (list.SelectedItem is not NotebookSnippet selected || !IsSaved(selected) || closing || activeTask is null)
            {
                feedback.Text = "Choose a saved snippet to delete.";
                return;
            }
            string taskAtDelete = activeTask.TaskName;
            Guid sessionAtDelete = focusSessionId;
            if (!FocusDialog.Confirm(dialog, "Delete the saved snippet '" + selected.Name + "'? Built-in snippets and notebook pages are unchanged.", "Delete snippet"))
                return;
            try
            {
                NotebookSnippet[] latest = focusStore.LoadNotebookSnippets(taskAtDelete);
                if (!NotebookSnippets.SameCatalogue(latest, saved))
                {
                    feedback.Text = "Saved text snippets changed. Close and reopen the chooser.";
                    return;
                }
                NotebookSnippet[] updated = latest.Where(item => item.Id != selected.Id).ToArray();
                focusStore.SaveNotebookSnippets(taskAtDelete, latest, updated);
                saved = updated;
                feedback.Text = "Saved text snippet deleted. Notebook pages are unchanged.";
                Refresh();
            }
            catch (Exception exception)
            {
                feedback.Text = "Could not delete text snippet: " + exception.Message;
            }
        }

        insert.Click += (_, _) => FinishInsert();
        list.MouseDoubleClick += (_, args) =>
        {
            if (insert.IsEnabled && args.OriginalSource is DependencyObject hit &&
                ItemsControl.ContainerFromElement(list, hit) is ListBoxItem)
                FinishInsert();
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Control && insert.IsEnabled)
            {
                FinishInsert();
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
        };
        WorkspacePicker.RowMenu(list, menu =>
        {
            WorkspacePicker.MenuAction(menu, "Insert snippet", FinishInsert, list.SelectedItem is NotebookSnippet, "Note");
            WorkspacePicker.MenuAction(menu, "Copy snippet", CopySnippetBody, list.SelectedItem is NotebookSnippet, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy summary", CopySnippetSummary, list.SelectedItem is NotebookSnippet, "Copy");
            WorkspacePicker.MenuAction(menu, "Add snippet…", AddSnippet, true, "Add");
            WorkspacePicker.MenuAction(menu, "Edit snippet…", EditSnippet, editButton.IsEnabled, "Edit");
            WorkspacePicker.MenuAction(menu, "Delete saved snippet…", DeleteSnippet, deleteButton.IsEnabled, "Delete");
        });
        search.TextChanged += (_, _) => Refresh();
        category.SelectionChanged += (_, _) => Refresh();
        wrapPreview.Checked += (_, _) => ApplyPreviewWrap();
        wrapPreview.Unchecked += (_, _) => ApplyPreviewWrap();
        dialog.Loaded += (_, _) => { search.Focus(); search.SelectAll(); };
        ApplyPreviewWrap();
        Refresh();

        if (WorkspaceDialog.Show(dialog, this) != true || chosen is null || chosenRendered is null ||
            closing || activeTask is null || focusSessionId != session || activeTask.TaskName != task ||
            ActiveNotebookPageId != pageId || !ReferenceEquals(ActiveNotebookSource, editor) ||
            editor.Text != original || editor.SelectionStart != start || editor.SelectionLength != length)
        {
            if (activeTask is not null && chosen is not null)
                Status.Text = "Snippet not inserted: the task, page, source or selection changed. Reopen text snippets.";
            return;
        }
        if (chosenRendered.Length == 0)
        {
            Status.Text = "Snippet is empty; nothing was inserted.";
            return;
        }
        editor.Select(start, length);
        editor.SelectedText = chosenRendered;
        editor.Select(Math.Min(start + chosenRendered.Length, editor.Text.Length), 0);
        RestoreNotebookSelection();
        RefreshNotebookReferenceBadges();
        Status.Text = $"Inserted '{chosen.Name}' at the verified selection as one undoable edit. Nothing was written to disk by the snippet itself.";
    }

    /// <summary>Opens the formatted document export dialog for selected notebook pages with preview and output profiles.</summary>
    private void ShowDocumentExport()
    {
        if (closing || activeTask is null || activeTask.TaskName.Length == 0)
            return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        NotebookPage[] pages = NotebookWorkspace.Pages(companion);
        if (pages.Length == 0)
        {
            Status.Text = "No notebook pages are available to export.";
            return;
        }
        DocumentExportProfile[] savedProfiles;
        PassageComment[] taskComments;
        try
        {
            savedProfiles = focusStore.LoadDocumentExportProfiles();
            taskComments = focusStore.LoadPassageComments(taskName);
        }
        catch (Exception exception)
        {
            WorkspaceDialog.ShowReport(this, "Could not load document export data", exception.Message);
            return;
        }

        var dialog = WriterDialog("Export formatted document",
            "Choose notebook pages, output format, margins and typography, then review a read-only preview before writing one local file. Markdown, HTML, PDF and DOCX use a shared pipeline with built-in or saved output profiles. The notebook source is never changed. HTML comments, private passage comments and task metadata are excluded unless explicitly selected. Remote images are never fetched and unsupported constructs or missing assets are reported.",
            out var panel, 840);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetName(summary, "Document export summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);

        panel.Children.Add(new TextBlock { Text = "1. Output profile and format", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var profileRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        var profileCombo = new ComboBox
        {
            DisplayMemberPath = nameof(DocumentExportProfile.Name),
            MinWidth = 190, Margin = new Thickness(0, 0, 8, 4)
        };
        AutomationProperties.SetName(profileCombo, "Document export profile");
        AutomationProperties.SetHelpText(profileCombo, "Choose a built-in or saved output preset. Changing selection loads its settings into the draft; nothing is written until Export document.");
        var profileName = new TextBox { Width = 200, Margin = new Thickness(0, 0, 8, 4), ToolTip = "Name used when saving an output profile for later documents." };
        AutomationProperties.SetName(profileName, "Output profile name");
        var saveProfile = WorkspacePicker.Action(profileRow, "Save profile", "Save", () => { });
        var deleteProfile = WorkspacePicker.Action(profileRow, "Delete saved profile…", "Delete", () => { });
        var resetFields = WorkspacePicker.Action(profileRow, "Reload profile", "Refresh", () => { });
        profileRow.Children.Add(new Label { Content = "Profile", Target = profileCombo, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        profileRow.Children.Add(profileCombo);
        profileRow.Children.Add(new Label { Content = "Profile name", Target = profileName, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        profileRow.Children.Add(profileName);
        panel.Children.Add(profileRow);
        var format = new ComboBox
        {
            ItemsSource = DocumentExportFormats.All, SelectedIndex = 0, MinWidth = 120, Margin = new Thickness(0, 0, 12, 4)
        };
        AutomationProperties.SetName(format, "Document export format");
        AutomationProperties.SetHelpText(format, "Choose Markdown, HTML, PDF or DOCX. Changing format clears a chosen destination so the extension and filter match.");
        profileRow.Children.Add(new Label { Content = "Format", Target = format, Padding = new Thickness(8, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        profileRow.Children.Add(format);

        panel.Children.Add(new TextBlock { Text = "2. Page margins and typography", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var layoutRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        TextBox NumericBox(string label, string tooltip, double width = 76)
        {
            var box = new TextBox { Width = width, Margin = new Thickness(0, 0, 10, 4), ToolTip = tooltip };
            AutomationProperties.SetName(box, label);
            AutomationProperties.SetHelpText(box, tooltip);
            layoutRow.Children.Add(new Label { Content = label, Target = box, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
            layoutRow.Children.Add(box);
            return box;
        }
        TextBox FontBox(string label, string tooltip)
        {
            var box = new TextBox { Width = 150, Margin = new Thickness(0, 0, 10, 4), ToolTip = tooltip };
            AutomationProperties.SetName(box, label);
            AutomationProperties.SetHelpText(box, tooltip);
            layoutRow.Children.Add(new Label { Content = label, Target = box, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
            layoutRow.Children.Add(box);
            return box;
        }
        var marginBox = NumericBox("Margins (mm)", "Page margin in millimetres from 5 to 50. Applied to print layout; Markdown keeps exact text.");
        var bodySizeBox = NumericBox("Body (pt)", "Body font size from 8 to 24 points.");
        var headingSizeBox = NumericBox("Headings (pt)", "Heading font size from 10 to 36 points.");
        var lineBox = NumericBox("Line spacing", "Line height multiplier from 1 to 2.5.", 66);
        var bodyFont = FontBox("Body font", "Installed local font family name for body text; no font file is downloaded or embedded.");
        var headingFont = FontBox("Heading font", "Installed local font family name for headings.");
        var codeFont = FontBox("Code font", "Installed local font family name for code blocks.");
        panel.Children.Add(layoutRow);
        var optionsRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        var includeHeadings = new CheckBox { Content = "Include page titles", Margin = new Thickness(0, 0, 12, 4) };
        var pageBreaks = new CheckBox { Content = "New page for each selected page", Margin = new Thickness(0, 0, 12, 4) };
        var includeComments = new CheckBox { Content = "Include source comments and private passage comments", Margin = new Thickness(0, 0, 12, 4) };
        var includeMetadata = new CheckBox { Content = "Include task name metadata", Margin = new Thickness(0, 0, 12, 4) };
        AutomationProperties.SetName(includeHeadings, "Include page titles");
        AutomationProperties.SetName(pageBreaks, "New page for each selected page");
        AutomationProperties.SetName(includeComments, "Include source and private passage comments");
        AutomationProperties.SetHelpText(includeComments, "Off by default so hidden HTML comments and private passage comments are excluded. Checking includes them explicitly in a visible comments appendix.");
        AutomationProperties.SetName(includeMetadata, "Include task name metadata");
        AutomationProperties.SetHelpText(includeMetadata, "Off by default so task name metadata is not written into exported documents. Checking includes it in document metadata.");
        optionsRow.Children.Add(includeHeadings);
        optionsRow.Children.Add(pageBreaks);
        optionsRow.Children.Add(includeComments);
        optionsRow.Children.Add(includeMetadata);
        panel.Children.Add(optionsRow);

        panel.Children.Add(new TextBlock { Text = "3. Notebook pages", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        var pageChecks = new List<(NotebookPage Page, CheckBox Box)>();
        var pagesHost = new StackPanel();
        foreach (NotebookPage page in pages)
        {
            var box = new CheckBox
            {
                Content = page.Title + " · " + page.Text.Length.ToString("N0", CultureInfo.InvariantCulture) + " source units",
                IsChecked = true, Margin = new Thickness(0, 0, 0, 3), Tag = page.Id
            };
            AutomationProperties.SetName(box, "Include notebook page " + page.Title);
            AutomationProperties.SetHelpText(box, "Include this page's current Markdown in the export preview and output. Notebook source is never changed.");
            pagesHost.Children.Add(box);
            pageChecks.Add((page, box));
        }
        var pagesScroll = new ScrollViewer
        {
            Content = pagesHost, MaxHeight = 118, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(pagesScroll, "Notebook pages available for document export");
        panel.Children.Add(pagesScroll);
        var pageActions = new WrapPanel();
        var selectAllPages = WorkspacePicker.Action(pageActions, "Select all pages", "Check", () => { });
        var clearPages = WorkspacePicker.Action(pageActions, "Clear page selection", "Close", () => { });
        AutomationProperties.SetHelpText(selectAllPages, "Select every listed notebook page for export. No file is written.");
        AutomationProperties.SetHelpText(clearPages, "Clear every page selection so no page is exported until one is selected. No file is written.");
        panel.Children.Add(pageActions);

        panel.Children.Add(new TextBlock { Text = "4. Destination file", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 3) });
        var destinationBox = new TextBox
        {
            IsReadOnly = true, Text = "", Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "No destination chosen yet. No file is written until Export document is activated."
        };
        AutomationProperties.SetName(destinationBox, "Export destination");
        panel.Children.Add(new Label { Content = "Destination (nothing is written until Export document)", Target = destinationBox });
        panel.Children.Add(destinationBox);
        var destinationActions = new WrapPanel();
        panel.Children.Add(destinationActions);
        var chooseButton = WorkspacePicker.ActionButton(destinationActions, "Choose destination…", "Save");
        AutomationProperties.SetHelpText(chooseButton, "Choose a local destination path. No file is written until Export document is activated.");

        panel.Children.Add(new TextBlock { Text = "5. Preview and warnings", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 3) });
        var previewBox = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 180,
            Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(previewBox, "Document export preview");
        AutomationProperties.SetHelpText(previewBox, "Read-only preview of cleaned document content. No file is written and no network resource is fetched.");
        panel.Children.Add(previewBox);
        var warningsBox = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(warningsBox, "Document export warnings");
        AutomationProperties.SetLiveSetting(warningsBox, AutomationLiveSetting.Polite);
        panel.Children.Add(warningsBox);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        var exportActions = WriterActions(dialog);
        var exportButton = WorkspacePicker.Action(exportActions, "Export document", "Save", () => { });
        WorkspacePicker.Action(exportActions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;

        string destination = "";
        bool loading = false;
        bool changingProfiles = false;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
        void QueuePreview()
        {
            timer.Stop();
            timer.Start();
        }

        DocumentExportProfile? BuildDraft(out string error)
        {
            error = "";
            string formatName = DocumentExportFormats.Canonical(format.SelectedItem as string);
            if (formatName.Length == 0)
            {
                error = "Choose Markdown, HTML, PDF or DOCX.";
                return null;
            }
            if (!double.TryParse(marginBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double margin))
            {
                error = "Margins must be a number from 5 to 50 millimetres.";
                return null;
            }
            if (!double.TryParse(bodySizeBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double bodySize))
            {
                error = "Body size must be a number from 8 to 24 points.";
                return null;
            }
            if (!double.TryParse(headingSizeBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double headingSize))
            {
                error = "Heading size must be a number from 10 to 36 points.";
                return null;
            }
            if (!double.TryParse(lineBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double lineSpacing))
            {
                error = "Line spacing must be a number from 1 to 2.5.";
                return null;
            }
            string name = profileName.Text.Trim();
            if (name.Length == 0) name = "Working export profile";
            var draft = new DocumentExportProfile(Guid.NewGuid(), name, formatName, margin,
                bodyFont.Text.Trim(), headingFont.Text.Trim(), codeFont.Text.Trim(),
                bodySize, headingSize, lineSpacing, includeHeadings.IsChecked == true,
                pageBreaks.IsChecked == true, includeComments.IsChecked == true, includeMetadata.IsChecked == true);
            return DocumentExportProfiles.Validate(draft, out error) ? draft : null;
        }

        NotebookPage[] SelectedPages() => pageChecks.Where(item => item.Box.IsChecked == true).Select(item => item.Page).ToArray();

        void ValidateProfileControls()
        {
            DocumentExportProfile? draft = BuildDraft(out string error);
            string name = profileName.Text.Trim();
            bool existingSavedName = savedProfiles.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)) is not null;
            bool nameIsBuiltIn = DocumentExportProfiles.BuiltIn.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
            bool canSave = draft is not null && name.Length > 0 && !nameIsBuiltIn;
            WorkspacePicker.SetActionState(saveProfile, canSave,
                existingSavedName ? "Replace the saved profile with this name after confirmation." : "Save these output settings as a reusable local profile with a backup and stale-change check.",
                name.Length == 0 ? "Enter a profile name first." :
                nameIsBuiltIn ? "Built-in profile names are reserved. Choose a different name." :
                error.Length > 0 ? error : "Fix invalid profile settings before saving.");
            var selected = profileCombo.SelectedItem as DocumentExportProfile;
            bool savedSelected = selected is not null && DocumentExportProfiles.IsBuiltIn(selected.Id) == false;
            WorkspacePicker.SetActionState(deleteProfile, savedSelected,
                "Delete the selected saved output profile after confirmation. Built-in profiles cannot be deleted.",
                selected is null ? "Choose a saved profile first." : "Built-in profiles cannot be deleted.");
            WorkspacePicker.SetActionState(resetFields, selected is not null,
                "Reload the selected profile's saved settings into these fields; any unsaved field edits are discarded.",
                "Choose a profile first.");
        }

        void RefreshPreview()
        {
            timer.Stop();
            if (loading) return;
            ValidateProfileControls();
            DocumentExportProfile? draft = BuildDraft(out string error);
            NotebookPage[] selectedPages = SelectedPages();
            if (draft is null)
            {
                previewBox.Text = "Cannot preview yet: " + error;
                warningsBox.Text = "";
                summary.Text = "No exportable preview · " + error;
                WorkspacePicker.SetActionState(exportButton, false, "Write the reviewed document to the chosen destination.", error);
                return;
            }
            var request = new DocumentExportRequest(taskName, draft, selectedPages, taskComments, DateTimeOffset.Now);
            DocumentExportResult? built = DocumentExport.Build(request, out error);
            if (built is null)
            {
                previewBox.Text = "Cannot preview yet: " + error;
                warningsBox.Text = "";
                summary.Text = "No exportable preview · " + error;
                WorkspacePicker.SetActionState(exportButton, false, "Write the reviewed document to the chosen destination.", error);
                return;
            }
            previewBox.Text = built.PreviewText;
            warningsBox.Text = built.Warnings.Length == 0
                ? "No unsupported constructs, missing assets or substitutions reported. Preview only; nothing has been written."
                : "Warnings (" + built.Warnings.Length.ToString("N0", CultureInfo.InvariantCulture) + "): " + string.Join(" · ", built.Warnings);
            string target = destination.Length == 0 ? "destination not chosen" : destination;
            summary.Text = built.Summary + " · " + target + (destination.Length == 0 ? " · Choose a destination before exporting." : " · Nothing written yet.");
            WorkspacePicker.SetActionState(exportButton, destination.Length > 0,
                "Write the reviewed document to the chosen local destination. No notebook source or task state changes.",
                "Choose a destination file before exporting.");
        }

        void LoadProfileToFields(DocumentExportProfile profile)
        {
            loading = true;
            try
            {
                string formatName = DocumentExportFormats.Canonical(profile.Format);
                format.SelectedItem = DocumentExportFormats.All.Contains(formatName) ? formatName : DocumentExportFormats.Html;
                marginBox.Text = profile.MarginMillimeters.ToString("0.##", CultureInfo.InvariantCulture);
                bodyFont.Text = profile.BodyFont;
                headingFont.Text = profile.HeadingFont;
                codeFont.Text = profile.CodeFont;
                bodySizeBox.Text = profile.BodyPointSize.ToString("0.##", CultureInfo.InvariantCulture);
                headingSizeBox.Text = profile.HeadingPointSize.ToString("0.##", CultureInfo.InvariantCulture);
                lineBox.Text = profile.LineSpacing.ToString("0.##", CultureInfo.InvariantCulture);
                includeHeadings.IsChecked = profile.IncludePageHeadings;
                pageBreaks.IsChecked = profile.PageBreakBetweenPages;
                includeComments.IsChecked = profile.IncludePrivateComments;
                includeMetadata.IsChecked = profile.IncludeTaskMetadata;
                profileName.Text = profile.Name;
            }
            finally { loading = false; }
            ValidateProfileControls();
            RefreshPreview();
        }

        void RefreshProfileChoices(Guid? preferredId = null)
        {
            changingProfiles = true;
            try
            {
                DocumentExportProfile[] all = DocumentExportProfiles.All(savedProfiles);
                Guid? current = preferredId ?? (profileCombo.SelectedItem as DocumentExportProfile)?.Id ?? all[0].Id;
                profileCombo.ItemsSource = all;
                profileCombo.SelectedItem = all.FirstOrDefault(item => item.Id == current) ?? all[0];
            }
            finally { changingProfiles = false; }
            if (profileCombo.SelectedItem is DocumentExportProfile selected)
                LoadProfileToFields(selected);
        }

        void ClearDestination()
        {
            destination = "";
            destinationBox.Text = "";
            destinationBox.ToolTip = "No destination chosen yet. No file is written until Export document is activated.";
        }

        string DefaultFileName()
        {
            NotebookPage? activePage = pages.FirstOrDefault(page => page.Id == ActiveNotebookPageId) ?? pages[0];
            string baseName = string.Concat(activePage.Title.Select(character => Path.GetInvalidFileNameChars().Contains(character) ? '_' : character)).Trim();
            return baseName.Length == 0 ? "Document" : baseName;
        }

        void SaveProfileClick()
        {
            if (closing || activeTask is null || session != focusSessionId || taskName != activeTask.TaskName)
            {
                status.Text = "The task or session changed. Reopen document export before saving a profile.";
                return;
            }
            string name = profileName.Text.Trim();
            if (name.Length == 0)
            {
                status.Text = "Enter a profile name first.";
                return;
            }
            DocumentExportProfile? draft = BuildDraft(out string error);
            if (draft is null)
            {
                status.Text = error;
                return;
            }
            if (DocumentExportProfiles.BuiltIn.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                status.Text = "Built-in profile names are reserved. Choose a different name.";
                return;
            }
            DocumentExportProfile? existing = savedProfiles.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing is not null && !FocusDialog.Confirm(dialog, "Replace the saved output profile '" + existing.Name + "' with these settings? The previous saved profile will be backed up.", "Replace profile"))
                return;
            try
            {
                DocumentExportProfile[] latest = focusStore.LoadDocumentExportProfiles();
                if (!DocumentExportProfiles.SameCatalogue(latest, savedProfiles))
                {
                    status.Text = "Saved export profiles changed. Reopen document export before saving.";
                    return;
                }
                DocumentExportProfile stored = draft with { Id = existing?.Id ?? Guid.NewGuid(), Name = name };
                DocumentExportProfile[] updated = existing is null
                    ? latest.Append(stored).ToArray()
                    : latest.Select(item => item.Id == existing.Id ? stored : item).ToArray();
                if (!DocumentExportProfiles.ValidCatalogue(updated))
                {
                    status.Text = "Could not save profile: check name uniqueness and settings.";
                    return;
                }
                focusStore.SaveDocumentExportProfiles(latest, updated);
                savedProfiles = updated;
                RefreshProfileChoices(stored.Id);
                status.Text = existing is null ? "Saved output profile added for future documents." : "Saved output profile replaced with a backup.";
            }
            catch (Exception exception)
            {
                status.Text = "Could not save output profile: " + exception.Message;
            }
        }

        void DeleteProfileClick()
        {
            if (profileCombo.SelectedItem is not DocumentExportProfile selected || DocumentExportProfiles.IsBuiltIn(selected.Id) ||
                closing || activeTask is null)
            {
                status.Text = "Choose a saved profile to delete.";
                return;
            }
            if (!FocusDialog.Confirm(dialog, "Delete the saved output profile '" + selected.Name + "'? Built-in profiles and notebook source are unchanged.", "Delete profile"))
                return;
            try
            {
                DocumentExportProfile[] latest = focusStore.LoadDocumentExportProfiles();
                if (!DocumentExportProfiles.SameCatalogue(latest, savedProfiles))
                {
                    status.Text = "Saved export profiles changed. Reopen document export before deleting.";
                    return;
                }
                DocumentExportProfile[] updated = latest.Where(item => item.Id != selected.Id).ToArray();
                focusStore.SaveDocumentExportProfiles(latest, updated);
                savedProfiles = updated;
                RefreshProfileChoices(DocumentExportProfiles.BuiltIn[0].Id);
                status.Text = "Saved output profile deleted. Built-in profiles remain available.";
            }
            catch (Exception exception)
            {
                status.Text = "Could not delete output profile: " + exception.Message;
            }
        }

        profileCombo.SelectionChanged += (_, _) =>
        {
            if (changingProfiles || loading) return;
            if (profileCombo.SelectedItem is DocumentExportProfile selected)
                LoadProfileToFields(selected);
        };
        format.SelectionChanged += (_, _) =>
        {
            if (loading) return;
            if (destination.Length > 0)
            {
                ClearDestination();
                status.Text = "Format changed. Choose a destination again before exporting.";
            }
            QueuePreview();
        };
        foreach (Control control in new Control[] { marginBox, bodyFont, headingFont, codeFont, bodySizeBox, headingSizeBox, lineBox })
        {
            if (control is TextBox box)
                box.TextChanged += (_, _) => { ValidateProfileControls(); QueuePreview(); };
        }
        profileName.TextChanged += (_, _) => ValidateProfileControls();
        includeHeadings.Checked += (_, _) => QueuePreview();
        includeHeadings.Unchecked += (_, _) => QueuePreview();
        pageBreaks.Checked += (_, _) => QueuePreview();
        pageBreaks.Unchecked += (_, _) => QueuePreview();
        includeComments.Checked += (_, _) => QueuePreview();
        includeComments.Unchecked += (_, _) => QueuePreview();
        includeMetadata.Checked += (_, _) => QueuePreview();
        includeMetadata.Unchecked += (_, _) => QueuePreview();
        foreach (var item in pageChecks)
        {
            item.Box.Checked += (_, _) => { ValidateProfileControls(); QueuePreview(); };
            item.Box.Unchecked += (_, _) => { ValidateProfileControls(); QueuePreview(); };
        }
        selectAllPages.Click += (_, _) =>
        {
            foreach (var item in pageChecks) item.Box.IsChecked = true;
            QueuePreview();
        };
        clearPages.Click += (_, _) =>
        {
            foreach (var item in pageChecks) item.Box.IsChecked = false;
            QueuePreview();
        };
        saveProfile.Click += (_, _) => SaveProfileClick();
        deleteProfile.Click += (_, _) => DeleteProfileClick();
        resetFields.Click += (_, _) =>
        {
            if (profileCombo.SelectedItem is DocumentExportProfile selected)
                LoadProfileToFields(selected);
        };
        chooseButton.Click += (_, _) =>
        {
            string formatName = DocumentExportFormats.Canonical(format.SelectedItem as string);
            if (formatName.Length == 0)
            {
                status.Text = "Choose a format first.";
                return;
            }
            string extension = DocumentExportFormats.Extension(formatName);
            var file = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Choose document export destination",
                Filter = DocumentExportFormats.Filter(formatName),
                DefaultExt = "." + extension,
                AddExtension = true,
                FileName = DefaultFileName() + "." + extension,
                OverwritePrompt = true
            };
            if (file.ShowDialog(dialog) != true) return;
            destination = file.FileName;
            destinationBox.Text = destination;
            destinationBox.ToolTip = "Chosen destination for the local export. No file is written until Export document is activated.";
            status.Text = "Destination selected. Nothing has been written yet. Review the preview and warnings, then choose Export document.";
            RefreshPreview();
        };
        exportButton.Click += (_, _) =>
        {
            if (closing || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
            {
                status.Text = "The task or session changed. Reopen document export before exporting.";
                return;
            }
            if (destination.Length == 0)
            {
                status.Text = "Choose a destination file first.";
                return;
            }
            DocumentExportProfile? draft = BuildDraft(out string error);
            if (draft is null)
            {
                status.Text = error;
                return;
            }
            var request = new DocumentExportRequest(taskName, draft, SelectedPages(), taskComments, DateTimeOffset.Now);
            DocumentExportResult? built = DocumentExport.Build(request, out error);
            if (built is null)
            {
                status.Text = error;
                return;
            }
            try
            {
                File.WriteAllBytes(destination, built.Bytes);
                status.Text = $"Exported {built.Format} document ({built.Bytes.Length.ToString("N0", CultureInfo.InvariantCulture)} bytes) to {destination}. Notebook source and task state are unchanged.";
            }
            catch (Exception exception)
            {
                status.Text = "Could not write the formatted document: " + exception.Message;
            }
        };
        timer.Tick += (_, _) => { timer.Stop(); RefreshPreview(); };
        dialog.Closed += (_, _) => timer.Stop();
        dialog.Loaded += (_, _) => profileCombo.Focus();
        RefreshProfileChoices(DocumentExportProfiles.BuiltIn[0].Id);
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Opens snippets from the notebook header using the current active editor target.</summary>
    private void NotebookSnippets_Click(object sender, RoutedEventArgs e) =>
        ShowNotebookSnippets(secondNotebookTarget, formattedNotebookTarget);

    /// <summary>Opens formatted document export from the notebook header.</summary>
    private void NotebookExport_Click(object sender, RoutedEventArgs e) => ShowDocumentExport();
}
