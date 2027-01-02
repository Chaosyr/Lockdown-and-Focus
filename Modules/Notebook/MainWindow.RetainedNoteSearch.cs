using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Tasks;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Display row for one bounded retained-note search result; no full page source is held.</summary>
    /// <param name="Result">Bounded search result returned by the scanner.</param>
    private sealed record RetainedSearchRow(RetainedNoteSearchResult Result)
    {
        /// <summary>Primary line naming the task, page and body line or title match.</summary>
        public string Primary => Result.Task + " · " + Result.PageTitle +
            (Result.LineNumber > 0 ? " · line " + Result.LineNumber.ToString("N0", CultureInfo.InvariantCulture) : " · title match");

        /// <summary>Secondary line showing match count and the bounded excerpt.</summary>
        public string Secondary => Result.MatchCount.ToString("N0", CultureInfo.InvariantCulture) + " match(es) · " + Result.Snippet;

        /// <summary>Complete row detail used for accessible help and tooltip text.</summary>
        public string FullDetail => Primary + Environment.NewLine + Secondary;
    }

    /// <summary>Opens an explicit cross-task literal search over retained notebook pages.</summary>
    /// <remarks>Search starts only on an explicit Search action or Enter. Scanning runs on a background task,
    /// cancels outdated requests and stores only bounded snippets in the dialog. Results from other tasks open a
    /// read-only preview and never switch tasks automatically.</remarks>
    private void ShowRetainedNoteSearch()
    {
        if (closing) return;
        FocusTask[] configured = tasks.Where(task => task is not null && !string.IsNullOrWhiteSpace(task.TaskName)).ToArray();
        if (configured.Length == 0)
        {
            WorkspaceDialog.ShowReport(this, "Task search across retained notes",
                "No configured tasks are available to search. Create or select a task before searching retained notebook pages.");
            return;
        }
        Guid sessionAtOpen = focusSessionId;
        string directory = focusStore.DirectoryPath;
        string[] taskNames = configured.Select(task => task.TaskName.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var dialog = WriterDialog("Task search across retained notes",
            "Search configured tasks' retained notebook pages by literal word or phrase. Search runs only when you choose Search or press Enter. One local task checkpoint is read at a time off the UI thread; results hold only bounded snippets. No task is switched automatically, no notebook note is edited and no browser history or external files are read.",
            out var panel, 840);

        var guidance = new TextBlock
        {
            Text = "Search starts only on your explicit action. Escape cancels or closes; Ctrl+F returns to the search box from results. Opening a result works only for the active task's notebook page; results from another task show a read-only excerpt preview.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(guidance, "Retained note search rules");
        panel.Children.Add(guidance);

        var query = new TextBox
        {
            Margin = new Thickness(0, 0, 0, 6),
            ToolTip = "Type a literal word or phrase, then press Enter or choose Search. Typing alone never reads local files."
        };
        AutomationProperties.SetName(query, "Search retained notebook pages");
        AutomationProperties.SetHelpText(query, "Enter a literal word or phrase. Press Enter or choose Search to scan configured tasks one task at a time. Changing the query cancels an active scan and clears old results.");
        panel.Children.Add(new Label { Content = "Literal word or phrase", Target = query, Padding = new Thickness(0, 0, 0, 3) });
        panel.Children.Add(query);

        var filters = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        var taskChoice = new ComboBox
        {
            ItemsSource = new[] { "All configured tasks" }.Concat(taskNames).ToArray(),
            SelectedIndex = 0,
            MinWidth = 210,
            Margin = new Thickness(0, 0, 10, 4)
        };
        AutomationProperties.SetName(taskChoice, "Task filter for retained note search");
        AutomationProperties.SetHelpText(taskChoice, "Restrict the scan to one configured task. Changing the filter cancels an active scan and clears old results.");
        filters.Children.Add(new Label { Content = "Task", Target = taskChoice, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(taskChoice);

        var scope = new ComboBox
        {
            ItemsSource = new[] { "Title and body", "Title only", "Body only" },
            SelectedIndex = 0,
            MinWidth = 140,
            Margin = new Thickness(0, 0, 10, 4)
        };
        AutomationProperties.SetName(scope, "Search field scope");
        AutomationProperties.SetHelpText(scope, "Choose whether to search both page titles and Markdown source, titles only, or Markdown source only.");
        filters.Children.Add(new Label { Content = "Scope", Target = scope, Padding = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
        filters.Children.Add(scope);

        var matchCase = new CheckBox { Content = "Match case", Margin = new Thickness(0, 0, 10, 4) };
        var wholeWord = new CheckBox { Content = "Whole word", Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(matchCase, "Match letter case");
        AutomationProperties.SetHelpText(matchCase, "When checked, literal matches must use the same letter case as the query.");
        AutomationProperties.SetName(wholeWord, "Match whole words");
        AutomationProperties.SetHelpText(wholeWord, "When checked, letter and digit neighbors must not touch the matched literal.");
        filters.Children.Add(matchCase);
        filters.Children.Add(wholeWord);
        panel.Children.Add(filters);

        var tools = new WrapPanel();
        panel.Children.Add(tools);
        var cancelSearchButton = WorkspacePicker.ActionButton(tools, "Cancel search", "Close");
        AutomationProperties.SetHelpText(cancelSearchButton, "Stop the active background scan. Existing results are cleared; no task or note is changed.");

        var progress = new ProgressBar
        {
            IsIndeterminate = true,
            Height = 4,
            Visibility = Visibility.Collapsed,
            Margin = new Thickness(0, 4, 0, 6)
        };
        AutomationProperties.SetName(progress, "Retained note search background scan progress");
        panel.Children.Add(progress);

        var list = new ListBox { MinHeight = 150, MaxHeight = 220, Margin = new Thickness(0, 0, 0, 6) };
        WorkspacePicker.Describe(list, nameof(RetainedSearchRow.Primary), nameof(RetainedSearchRow.Secondary), nameof(RetainedSearchRow.FullDetail));
        VirtualizingPanel.SetScrollUnit(list, ScrollUnit.Pixel);
        AutomationProperties.SetName(list, "Retained note search results");
        AutomationProperties.SetHelpText(list, "Use Up and Down or Page keys to choose a bounded result. Enter opens an active-task page or previews another task's excerpt. Ctrl+F returns to the search box.");
        panel.Children.Add(list);

        var empty = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(empty, AutomationLiveSetting.Polite);
        panel.Children.Add(empty);

        var errorsBox = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = 78,
            Padding = new Thickness(6),
            Margin = new Thickness(0, 0, 0, 4),
            Visibility = Visibility.Collapsed
        };
        AutomationProperties.SetName(errorsBox, "Retained note search task read errors");
        AutomationProperties.SetHelpText(errorsBox, "Read-only list of tasks whose retained checkpoint could not be read or validated. Valid tasks are still searched and no malformed file is changed.");
        panel.Children.Add(errorsBox);

        var preview = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 112,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(6),
            Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(preview, "Selected retained note result preview");
        AutomationProperties.SetHelpText(preview, "Read-only details and bounded excerpt for the selected result. The preview never loads complete notes into the dialog and never edits a page.");
        panel.Children.Add(new Label { Content = "Selected result · bounded excerpt only", Target = preview });
        panel.Children.Add(preview);

        var status = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0)
        };
        AutomationProperties.SetName(status, "Retained note search status");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);

        var actions = WriterActions(dialog);
        var searchButton = WorkspacePicker.ActionButton(actions, "Search", "Search");
        var copyButton = WorkspacePicker.ActionButton(actions, "Copy excerpt", "Copy");
        var openButton = WorkspacePicker.ActionButton(actions, "Open or preview result", "Forward");
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;

        CancellationTokenSource? scanCancellation = null;
        int scanGeneration = 0;
        bool dialogClosed = false;
        RetainedNoteSearchResult? selectedToOpen = null;

        RetainedNoteSearchField SelectedField() => scope.SelectedIndex switch
        {
            1 => RetainedNoteSearchField.Title,
            2 => RetainedNoteSearchField.Body,
            _ => RetainedNoteSearchField.All
        };

        string ResultDetails(RetainedNoteSearchResult result) =>
            "Task: " + result.Task + Environment.NewLine +
            "Page: " + result.PageTitle + Environment.NewLine +
            "Page identity: " + (result.PageId == Guid.Empty ? "Original Notes page" : result.PageId.ToString("D")) + Environment.NewLine +
            "Location: " + (result.LineNumber > 0
                ? "line " + result.LineNumber.ToString("N0", CultureInfo.InvariantCulture) + " in Markdown source"
                : "title match; no body line selected") + Environment.NewLine +
            "Matches on page: " + result.MatchCount.ToString("N0", CultureInfo.InvariantCulture) + Environment.NewLine +
            Environment.NewLine +
            "Excerpt (bounded snippet; full note source is not loaded into the dialog):" + Environment.NewLine +
            result.Snippet;

        bool CanOpenInActiveTask(RetainedNoteSearchResult result) =>
            !closing && !dialogClosed && activeTask is not null &&
            string.Equals(activeTask.TaskName, result.Task, StringComparison.OrdinalIgnoreCase) &&
            NotebookWorkspace.Pages(companion).Any(page => page.Id == result.PageId);

        void UpdateSelectionActions()
        {
            if (list.SelectedItem is not RetainedSearchRow row)
            {
                copyButton.Content = "Copy excerpt";
                WorkspacePicker.SetActionState(copyButton, false,
                    "Copy only the selected result's bounded excerpt.", "Choose a result first.");
                WorkspacePicker.SetActionState(openButton, false,
                    "Open an active-task page or preview another task's excerpt.", "Choose a result first.");
                openButton.Content = "Open or preview result";
                WorkspaceIcons.SetGlyph(openButton, "Forward");
                AutomationProperties.SetName(openButton, "Open or preview selected result");
                AutomationProperties.SetHelpText(openButton, "Choose a result first. Opening a page is limited to the active task; other tasks show a read-only preview without switching tasks.");
                return;
            }
            WorkspacePicker.SetActionState(copyButton, true,
                "Copy only the selected result's bounded excerpt. The full note is not copied and nothing is changed.", "");
            bool active = CanOpenInActiveTask(row.Result);
            openButton.Content = active ? "Open selected page" : "Preview selected excerpt";
            WorkspaceIcons.SetGlyph(openButton, active ? "Forward" : "Note");
            string help = active
                ? "Open this page in the active task's notebook. No note text is changed."
                : "Show a read-only preview of this bounded excerpt. The result belongs to another task or its page is not present in the active task, so no task is switched.";
            WorkspacePicker.SetActionState(openButton, true, help, "");
            AutomationProperties.SetName(openButton, openButton.Content?.ToString() ?? "Open or preview selected result");
            AutomationProperties.SetHelpText(openButton, help);
        }

        void CancelCurrentScan(bool updateActions = true)
        {
            scanGeneration++;
            var cts = scanCancellation;
            scanCancellation = null;
            if (cts is not null)
            {
                try { cts.Cancel(); }
                catch (ObjectDisposedException) { }
            }
            if (!dialogClosed) progress.Visibility = Visibility.Collapsed;
            if (updateActions && !dialogClosed) UpdateActions();
        }

        void UpdateActions()
        {
            bool scanning = scanCancellation is not null;
            WorkspacePicker.SetActionState(searchButton, !scanning,
                "Run this explicit literal search across configured tasks' retained notebook pages.",
                scanning ? "A search is already running. Cancel it or wait for completion." : "Enter search words first.");
            WorkspacePicker.SetActionState(cancelSearchButton, scanning,
                "Stop the active background scan without changing tasks or notes.",
                "No search is running.");
            UpdateSelectionActions();
        }

        void RefreshSelection()
        {
            if (list.SelectedItem is RetainedSearchRow row)
            {
                preview.Text = ResultDetails(row.Result);
                bool active = CanOpenInActiveTask(row.Result);
                empty.Text = "";
                AutomationProperties.SetHelpText(preview, active
                    ? "Selected result from the active task. Choose Open selected page to navigate only after this dialog closes."
                    : "Selected result from another task or a missing page. Choose Preview selected excerpt for a read-only preview without switching tasks.");
            }
            else
            {
                preview.Text = "No result selected. Results show only bounded snippets; no note text has been loaded into this dialog.";
                empty.Text = scanCancellation is null && list.Items.Count == 0
                    ? "Enter search words and choose Search or press Enter. Nothing is read from local files until you start a search."
                    : "";
            }
            UpdateSelectionActions();
        }

        void CopySelected()
        {
            if (list.SelectedItem is not RetainedSearchRow row) return;
            WorkspacePicker.CopyText(row.Result.Snippet, message => status.Text = "Excerpt copy: " + message, "result excerpt");
        }

        void OpenOrPreviewSelected()
        {
            if (list.SelectedItem is not RetainedSearchRow row) return;
            RetainedNoteSearchResult result = row.Result;
            if (CanOpenInActiveTask(result))
            {
                selectedToOpen = result;
                dialog.DialogResult = true;
                return;
            }
            string? activeName = activeTask?.TaskName;
            string reason = activeName is null
                ? "No active focus session is open, so the page cannot be opened."
                : !string.Equals(activeName, result.Task, StringComparison.OrdinalIgnoreCase)
                    ? "This result belongs to the task '" + result.Task + "', not the active task '" + activeName + "'."
                    : "The selected page is no longer present in the active task.";
            WorkspaceDialog.ShowReport(dialog, "Retained note preview · " + result.Task,
                ResultDetails(result) + Environment.NewLine + Environment.NewLine +
                "Read-only preview. " + reason + " No task was switched and no notebook page or local file was changed.");
            status.Text = "Read-only preview shown. No task was switched and no notebook page was changed.";
        }

        void InvalidateFromEdit()
        {
            bool wasScanning = scanCancellation is not null;
            CancelCurrentScan(false);
            list.ItemsSource = null;
            errorsBox.Text = "";
            errorsBox.Visibility = Visibility.Collapsed;
            selectedToOpen = null;
            RefreshSelection();
            status.Text = wasScanning
                ? "Search cancelled because the query or filters changed. Choose Search or press Enter to run the new search."
                : "Query or filters changed. Choose Search or press Enter to run the search.";
            progress.Visibility = Visibility.Collapsed;
            UpdateActions();
        }

        async Task SearchAsync(bool focusResults)
        {
            if (closing || dialogClosed) return;
            CancelCurrentScan(false);
            var querySnapshot = new RetainedNoteSearchQuery(
                query.Text,
                taskChoice.SelectedIndex > 0 ? taskChoice.SelectedItem as string ?? "" : "",
                SelectedField(),
                matchCase.IsChecked == true,
                wholeWord.IsChecked == true);
            string? validation = RetainedNoteSearch.Validate(querySnapshot);
            if (validation is not null)
            {
                list.ItemsSource = null;
                errorsBox.Text = "";
                errorsBox.Visibility = Visibility.Collapsed;
                selectedToOpen = null;
                RefreshSelection();
                status.Text = validation;
                UpdateActions();
                query.Focus();
                return;
            }
            list.ItemsSource = null;
            errorsBox.Text = "";
            errorsBox.Visibility = Visibility.Collapsed;
            selectedToOpen = null;
            RefreshSelection();
            empty.Text = "";
            FocusTask[] configuredSnapshot = configured;
            var cts = new CancellationTokenSource();
            scanCancellation = cts;
            int generation = ++scanGeneration;
            progress.Visibility = Visibility.Visible;
            status.Text = "Searching retained notebook pages one task at a time in the background…";
            UpdateActions();
            try
            {
                RetainedNoteSearchOutcome outcome = await Task.Run(
                    () => RetainedNoteSearch.SearchTasks(querySnapshot, configuredSnapshot, directory, cts.Token), cts.Token);
                if (generation != scanGeneration || closing || dialogClosed || cts.IsCancellationRequested)
                    return;
                var rows = outcome.Cancelled
                    ? Array.Empty<RetainedSearchRow>()
                    : outcome.Results.Select(result => new RetainedSearchRow(result)).ToArray();
                list.ItemsSource = rows;
                if (rows.Length > 0) list.SelectedIndex = 0;
                else list.SelectedIndex = -1;
                errorsBox.Text = string.Join(Environment.NewLine, outcome.Errors.Select(error => error.Task + ": " + error.Message));
                errorsBox.Visibility = outcome.Errors.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                string noRowsText = outcome.Cancelled
                    ? "Search cancelled. Change the query or filters and choose Search again."
                    : "No matching retained notebook pages for this search and filters." +
                        (outcome.Errors.Length > 0 ? " Some tasks could not be read; review the error list above." : "");
                status.Text = RetainedNoteSearch.Summary(outcome);
                RefreshSelection();
                empty.Text = rows.Length == 0 ? noRowsText : "";
                if (focusResults && rows.Length > 0) WorkspacePicker.FocusResults(list);
            }
            catch (OperationCanceledException)
            {
                if (generation == scanGeneration && !closing && !dialogClosed)
                {
                    status.Text = "Search cancelled. Nothing was opened or changed.";
                    RefreshSelection();
                    empty.Text = "Search cancelled. Change the query or filters and choose Search again.";
                }
            }
            catch (Exception exception)
            {
                if (generation == scanGeneration && !closing && !dialogClosed)
                {
                    list.ItemsSource = null;
                    errorsBox.Text = "";
                    errorsBox.Visibility = Visibility.Collapsed;
                    selectedToOpen = null;
                    RefreshSelection();
                    status.Text = "Search failed: " + exception.Message;
                }
            }
            finally
            {
                cts.Dispose();
                if (ReferenceEquals(scanCancellation, cts) && !dialogClosed)
                {
                    scanCancellation = null;
                    progress.Visibility = Visibility.Collapsed;
                    UpdateActions();
                }
            }
        }

        query.TextChanged += (_, _) => InvalidateFromEdit();
        taskChoice.SelectionChanged += (_, _) => InvalidateFromEdit();
        scope.SelectionChanged += (_, _) => InvalidateFromEdit();
        matchCase.Checked += (_, _) => InvalidateFromEdit();
        matchCase.Unchecked += (_, _) => InvalidateFromEdit();
        wholeWord.Checked += (_, _) => InvalidateFromEdit();
        wholeWord.Unchecked += (_, _) => InvalidateFromEdit();
        searchButton.Click += (_, _) => _ = SearchAsync(true);
        cancelSearchButton.Click += (_, _) =>
        {
            if (scanCancellation is null) return;
            CancelCurrentScan();
            list.ItemsSource = null;
            errorsBox.Text = "";
            errorsBox.Visibility = Visibility.Collapsed;
            selectedToOpen = null;
            RefreshSelection();
            empty.Text = "Search cancelled. Change the query or filters and choose Search again.";
            status.Text = "Search cancelled. Nothing was opened or changed.";
        };
        copyButton.Click += (_, _) => CopySelected();
        openButton.Click += (_, _) => OpenOrPreviewSelected();
        list.SelectionChanged += (_, _) => RefreshSelection();
        query.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
            {
                args.Handled = true;
                _ = SearchAsync(true);
            }
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                query.Focus();
                query.SelectAll();
                args.Handled = true;
                return;
            }
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && openButton.IsEnabled)
            {
                OpenOrPreviewSelected();
                args.Handled = true;
                return;
            }
            if (args.Key == Key.Escape)
            {
                dialog.DialogResult = false;
                args.Handled = true;
            }
        };
        dialog.Closed += (_, _) =>
        {
            dialogClosed = true;
            CancelCurrentScan(false);
        };
        if (dialog.Content is UIElement root)
            WorkspacePicker.EnableActionArrows(root);
        dialog.Loaded += (_, _) => query.Focus();
        RefreshSelection();
        UpdateActions();
        status.Text = "Enter search words and choose Search or press Enter. Nothing is read from local files until you start a search.";

        if (WorkspaceDialog.Show(dialog, this) != true || closing || selectedToOpen is null)
            return;
        RetainedNoteSearchResult target = selectedToOpen;
        if (activeTask is null || focusSessionId != sessionAtOpen ||
            !string.Equals(activeTask.TaskName, target.Task, StringComparison.OrdinalIgnoreCase))
        {
            Status.Text = "The task or session changed before the selected page could open. No page was changed.";
            return;
        }
        NotebookPage? page = NotebookWorkspace.Pages(companion).FirstOrDefault(item => item.Id == target.PageId);
        if (page is null)
        {
            Status.Text = "The selected notebook page no longer exists in this task. No page was opened.";
            return;
        }
        if (NotebookPanel.Visibility != Visibility.Visible)
            ParkThought_Click(this, new RoutedEventArgs());
        ActivateNotebookReferencePage(page);
        var editor = ActiveNotebookSource;
        if (target.LineNumber > 0)
        {
            int line = Math.Clamp(target.LineNumber - 1, 0, Math.Max(0, editor.LineCount - 1));
            editor.ScrollToLine(line);
        }
        RestoreNotebookSelection();
        Status.Text = "Opened " + page.Title + " from retained note search" +
            (target.LineNumber > 0 ? " · line " + target.LineNumber.ToString("N0", CultureInfo.InvariantCulture) : "") +
            ". No note text was changed or task switched.";
    }
}
