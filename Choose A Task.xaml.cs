using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Tasks;
using Lockdown_and_Focus.Web;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;

namespace Lockdown_and_Focus;

/// <summary>Selects an existing local task with a persistent search list and independent preview.</summary>
public partial class Choose_A_Task : UserControl
{
    /// <summary>Raised only after explicit confirmation of an existing task.</summary>
    public event Action<FocusTask, string>? OnTaskConfirmed;
    /// <summary>Opens the existing interactive task editor without starting or replacing a session.</summary>
    public event Action? OnEditTasksRequested;
    /// <summary>Requests the read-only cross-task overview.</summary>
    public event Action? OnOverviewRequested;
    /// <summary>Opens the draft task library without starting a session.</summary>
    public event Action? OnTaskLibraryRequested;
    private readonly List<FocusTask> allTasks;
    private readonly string? activeTaskName;
    private bool updating;
    private bool showNarrowPreview;
    private FocusTask? previewedTask;
    private CancellationTokenSource? previewIconsCancellation;

    /// <summary>Initializes the selector using its last accepted task and display name.</summary>
    public Choose_A_Task(List<FocusTask> tasks, FocusTask? current, string name, string? activeTaskName = null)
    {
        allTasks = tasks;
        this.activeTaskName = activeTaskName;
        updating = true;
        InitializeComponent();
        System.Windows.Automation.AutomationProperties.SetHelpText(TaskSearch, "Searches configured task names. Enter or Down moves to the task list; Escape clears search text. Starting requires explicit confirmation of a selected task.");
        TaskSearch.ToolTip = "Ctrl+F searches tasks. F6 switches between the list and preview. Enter or Down moves to the list; Escape clears your text. Nothing starts automatically.";
        TaskList.ToolTip = "Select a task to review it. Shift+F10 opens review and copy actions. F6 moves to the preview. Filters preserve a still-visible selection; they never select an unrelated task or start a session.";
        ConfigurationGrid.SizeChanged += (_, _) => Reflow();
        Loaded += (_, _) => { Reflow(); UpdatePreview(); };
        Unloaded += (_, _) =>
        {
            previewIconsCancellation?.Cancel();
            previewIconsCancellation?.Dispose();
            previewIconsCancellation = null;
            previewedTask = null;
        };
        TextEntry.Text = FocusTasks.ResolveDisplayName(name);
        TaskList.ItemsSource = allTasks;
        TaskList.SelectedItem = FocusTasks.PreferredTask(tasks, current?.TaskName);
        ActiveSessionHint.Visibility = activeTaskName is null ? Visibility.Collapsed : Visibility.Visible;
        SelectCurrentButton.Visibility = activeTaskName is null ? Visibility.Collapsed : Visibility.Visible;
        updating = false;
        UpdatePreview();
        WorkspacePicker.RowMenu(TaskList, menu =>
        {
            if (TaskList.SelectedItem is not FocusTask task) return;
            WorkspacePicker.MenuButton(menu, ConfirmButton);
            var copy = WorkspacePicker.MenuGroup(menu, "Copy", "Copy");
            WorkspacePicker.MenuAction(copy, "Copy task name", () => WorkspacePicker.CopyText(task.TaskName, message => ConfirmHint.Text = message), glyph: "Copy");
            WorkspacePicker.MenuAction(copy, "Copy instructions", () => WorkspacePicker.CopyText(FocusTasks.Personalize(task.Instructions, TextEntry.Text), message => ConfirmHint.Text = message), glyph: "Copy");
            WorkspacePicker.MenuAction(copy, "Copy tool targets", () => WorkspacePicker.CopyText(string.Join(Environment.NewLine, task.Tools.Select(tool => tool.Target)), message => ConfirmHint.Text = message), task.Tools.Count > 0, "Copy");
            WorkspacePicker.MenuAction(copy, "Copy task summary", () => WorkspacePicker.CopyText(
                task.TaskName + Environment.NewLine + Environment.NewLine + FocusTasks.Personalize(task.Instructions, TextEntry.Text) +
                Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, task.Tools.Select(tool => tool.Target)),
                message => ConfirmHint.Text = message), glyph: "Copy");
            AddReviewActions(menu, copy, task);
            menu.Items.Add(new Separator());
            WorkspacePicker.MenuAction(menu, "Edit or create tasks…", () => OnEditTasksRequested?.Invoke(), glyph: "Edit");
            WorkspacePicker.MenuAction(menu, "Task library and archive…", () => OnTaskLibraryRequested?.Invoke(), glyph: "History");
        });
        PreviewKeyDown += SelectorKeys;
        TaskList.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.None && args.Key == Key.Up && TaskList.SelectedIndex == 0)
            {
                TaskSearch.Focus();
                args.Handled = true;
            }
        };
    }

    /// <summary>Moves between the selector's live regions without confirming a task.</summary>
    /// <param name="sender">Active selector.</param>
    /// <param name="args">Keyboard input from a selector descendant.</param>
    private void SelectorKeys(object sender, KeyEventArgs args)
    {
        if (ToolFilter.IsDropDownOpen || TaskSort.IsDropDownOpen) return;
        if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.F)
        {
            showNarrowPreview = false;
            Reflow();
            TaskSearch.Focus();
            TaskSearch.SelectAll();
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.L)
        {
            showNarrowPreview = false;
            Reflow();
            TaskFilters.IsExpanded = true;
            ToolFilter.Focus();
        }
        else if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && args.Key == Key.F)
        {
            SearchDetails.IsChecked = SearchDetails.IsChecked != true;
            showNarrowPreview = false;
            Reflow();
            TaskSearch.Focus();
        }
        else if (Keyboard.Modifiers == ModifierKeys.None && args.Key == Key.F6)
        {
            showNarrowPreview = !ConfigurationDetails.IsKeyboardFocusWithin;
            Reflow();
            if (showNarrowPreview) PreviewScroll.Focus();
            else if (TaskList.SelectedItem is null) TaskSearch.Focus();
            else WorkspacePicker.FocusResults(TaskList);
        }
        else if (Keyboard.Modifiers == ModifierKeys.None && args.Key == Key.Escape && ConfigurationDetails.IsKeyboardFocusWithin)
        {
            showNarrowPreview = false;
            Reflow();
            if (TaskList.SelectedItem is null) TaskSearch.Focus();
            else WorkspacePicker.FocusResults(TaskList);
        }
        else return;
        args.Handled = true;
    }

    /// <summary>Offers read-only comparisons and exports for the selected configuration.</summary>
    /// <param name="menu">Context menu for the exact selected row.</param>
    /// <param name="copy">Clipboard submenu.</param>
    /// <param name="task">Selected configuration, never launched by these actions.</param>
    private void AddReviewActions(ContextMenu menu, MenuItem copy, FocusTask task)
    {
        void Copy(IEnumerable<string> values) => WorkspacePicker.CopyText(string.Join(Environment.NewLine, values),
            message => ConfirmHint.Text = message);
        WorkspacePicker.MenuAction(copy, "Tool checklist", () => Copy(task.Tools.Select(tool => "- [ ] " + tool.Name)),
            task.Tools.Count > 0, "Check", "This task has no configured tools.");
        WorkspacePicker.MenuAction(copy, "Matching task names", () =>
            Copy(TaskList.Items.Cast<FocusTask>().Select(item => item.TaskName)), glyph: "List");
        WorkspacePicker.MenuAction(copy, "Website addresses", () =>
            Copy(task.Tools.Where(tool => tool.IsWebsite).Select(tool => tool.Target)),
            task.Tools.Any(tool => tool.IsWebsite), "Web", "No websites in this task.");
        WorkspacePicker.MenuAction(copy, "Desktop paths", () =>
            Copy(task.Tools.Where(tool => !tool.IsWebsite).Select(tool => tool.Target)),
            task.Tools.Any(tool => !tool.IsWebsite), "App", "No applications in this task.");
        var hosts = task.Tools.Select(FocusTasks.WebsiteHost).Where(host => host.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        WorkspacePicker.MenuAction(copy, "Website hosts only", () => Copy(hosts),
            hosts.Length > 0, "Web", "No website hosts to copy.");
        var review = WorkspacePicker.MenuGroup(menu, "Review", "Search");
        FocusTask[] Results() => TaskList.Items.Cast<FocusTask>().ToArray();
        var export = WorkspacePicker.MenuGroup(copy, "Planning lists", "List");
        WorkspacePicker.MenuAction(export, "Tool names only", () => Copy(task.Tools.Select(tool => tool.Name)),
            task.Tools.Count > 0, "Copy", "No tools to copy.");
        WorkspacePicker.MenuAction(export, "Matching tasks as checklist", () =>
            Copy(Results().Select(item => "- [ ] " + item.TaskName)));
        var audit = WorkspacePicker.MenuGroup(review, "Check matching tasks", "Search");
        WorkspacePicker.MenuAction(audit, "Personalized instructions", () =>
            WorkspaceDialog.ShowReport(Window.GetWindow(this), "Instructions for matching tasks",
                string.Join(Environment.NewLine + Environment.NewLine, Results().Select(item => item.TaskName +
                    Environment.NewLine + (string.IsNullOrWhiteSpace(item.Instructions) ? "(No instructions)" :
                    FocusTasks.Personalize(item.Instructions, TextEntry.Text))))));
        WorkspacePicker.MenuAction(audit, "Shared tool targets", () =>
        {
            var shared = Results().SelectMany(item => item.Tools.Select(tool => (Task: item, Tool: tool)))
                .GroupBy(pair => pair.Tool.Target, StringComparer.Ordinal)
                .Where(group => group.Select(pair => pair.Task).Distinct().Skip(1).Any())
                .Select(group => string.Join(" · ", group.Select(pair => pair.Task.TaskName + " / " + pair.Tool.Name).Distinct()));
            WorkspaceDialog.ShowReport(Window.GetWindow(this), "Targets shared across matching tasks",
                string.Join(Environment.NewLine, shared.DefaultIfEmpty("No shared targets.")));
        });
        WorkspacePicker.MenuAction(audit, "Website host usage", () =>
        {
            var usages = Results().SelectMany(item => item.Tools.Select(FocusTasks.WebsiteHost)
                .Where(host => host.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(host => (Host: host, Task: item.TaskName)))
                .GroupBy(pair => pair.Host, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(group => group.Count())
                .Select(group => $"{group.Key} ({group.Count()}) — " + string.Join(", ", group.Select(pair => pair.Task)));
            WorkspaceDialog.ShowReport(Window.GetWindow(this), "Website hosts by task count",
                string.Join(Environment.NewLine, usages.DefaultIfEmpty("No website hosts.")));
        });
        WorkspacePicker.MenuAction(review, "Review matching tasks", () =>
            WorkspaceDialog.ShowReport(Window.GetWindow(this), "Matching tasks",
                string.Join(Environment.NewLine, TaskList.Items.Cast<FocusTask>().Select(item => item.TaskName + " — " + item.ToolSummary))),
            glyph: "List");
        WorkspacePicker.MenuAction(review, "Find tasks sharing tools", () =>
        {
            var targets = task.Tools.Select(tool => tool.Target).ToHashSet(StringComparer.Ordinal);
            var shared = allTasks.Where(other => !ReferenceEquals(other, task))
                .Select(other => (other.TaskName, Names: other.Tools.Where(tool => targets.Contains(tool.Target)).Select(tool => tool.Name).ToArray()))
                .Where(row => row.Names.Length > 0).Select(row => row.TaskName + " — " + string.Join(", ", row.Names));
            WorkspaceDialog.ShowReport(Window.GetWindow(this), "Shared targets · " + task.TaskName,
                string.Join(Environment.NewLine, shared.DefaultIfEmpty("No other task uses these exact targets.")));
        }, task.Tools.Count > 0, "Search", "This task has no tools to compare.");
        var current = allTasks.FirstOrDefault(item => string.Equals(item.TaskName, activeTaskName, StringComparison.OrdinalIgnoreCase));
        WorkspacePicker.MenuAction(review, "Compare with current task", () =>
        {
            if (current is null) return;
            var before = current.Tools.Select(tool => tool.Target).ToHashSet(StringComparer.Ordinal);
            var after = task.Tools.Select(tool => tool.Target).ToHashSet(StringComparer.Ordinal);
            string Group(string label, IEnumerable<string> targets) =>
                label + Environment.NewLine + string.Join(Environment.NewLine, targets.DefaultIfEmpty("None"));
            WorkspaceDialog.ShowReport(Window.GetWindow(this), current.TaskName + " → " + task.TaskName,
                string.Join(Environment.NewLine + Environment.NewLine, Group("Only in selection", after.Except(before)),
                    Group("Shared targets", before.Intersect(after)), Group("Only in current task", before.Except(after))));
        }, current is not null && !ReferenceEquals(current, task), "List", "Select a different task during a session to compare.");
        WorkspacePicker.MenuAction(review, "Read instructions in a larger window", () =>
            WorkspaceDialog.ShowReport(Window.GetWindow(this), task.TaskName, FocusTasks.Personalize(task.Instructions, TextEntry.Text)),
            !string.IsNullOrWhiteSpace(task.Instructions), "Note", "No instructions are configured.");
    }

    /// <summary>Allocates the available space without measuring the list at its full content height.</summary>
    private void Reflow()
    {
        bool wide = FocusDashboardTools.SideBySide(ConfigurationGrid.ActualWidth);
        PreviewToggle.Visibility = wide ? Visibility.Collapsed : Visibility.Visible;
        ConfigurationGrid.ColumnDefinitions[0].Width = new GridLength(wide ? 1.5 : 1, GridUnitType.Star);
        ConfigurationGrid.ColumnDefinitions[1].Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetColumn(ConfigurationDetails, wide ? 1 : 0);
        ConfigurationDetails.Margin = wide ? new Thickness(8, 0, 0, 0) : new Thickness(0);
        TaskPane.Visibility = wide || !showNarrowPreview ? Visibility.Visible : Visibility.Collapsed;
        ConfigurationDetails.Visibility = wide || showNarrowPreview ? Visibility.Visible : Visibility.Collapsed;
        PreviewToggle.Content = showNarrowPreview ? "Show tasks" : "Show task preview";
        System.Windows.Automation.AutomationProperties.SetName(PreviewToggle, showNarrowPreview ? "Show task list pane" : "Show task preview pane");
        System.Windows.Automation.AutomationProperties.SetHelpText(PreviewToggle, showNarrowPreview
            ? "Switches from the read-only task preview back to the task list in this narrow layout. Selection, filters and display-name draft are kept."
            : "Switches from the task list to the read-only task preview in this narrow layout. Selection and display-name draft are kept; nothing starts.");
        PreviewToggle.ToolTip = showNarrowPreview
            ? "Return to the task list. Selection and display-name draft stay unchanged."
            : "Show the read-only task preview. Selection and display-name draft stay unchanged.";
    }

    /// <summary>Switches the visible pane without changing the selected task or its draft.</summary>
    private void PreviewToggle_Click(object sender, RoutedEventArgs e)
    {
        showNarrowPreview = !showNarrowPreview;
        Reflow();
        if (!showNarrowPreview) TaskSearch.Focus();
        else PreviewScroll.Focus();
    }

    /// <summary>Preserves a visible selection but never substitutes a different task after filtering.</summary>
    private void SearchChanged(object sender, TextChangedEventArgs e) => RefreshResults();

    /// <summary>Changes only the local projection; never confirms a task.</summary>
    private void FilterChanged(object sender, RoutedEventArgs e) => RefreshResults();

    /// <summary>Refreshes the visible original records, without selecting an unrelated task.</summary>
    private void RefreshResults()
    {
        if (updating || TaskList is null || ToolFilter is null || TaskSort is null || SearchDetails is null) return;
        var previous = TaskList.SelectedItem as FocusTask;
        updating = true;
        try
        {
            var matches = FocusTasks.FilterTaskSelection(allTasks, TaskSearch.Text, SearchDetails.IsChecked == true,
                (TaskToolFilter)Math.Max(0, ToolFilter.SelectedIndex), TaskSort.SelectedIndex == 1);
            TaskList.ItemsSource = TaskSort.SelectedIndex switch
            {
                2 => matches.OrderByDescending(item => item.TaskName, StringComparer.OrdinalIgnoreCase).ToArray(),
                3 => matches.OrderBy(item => item.Tools.Count).ToArray(),
                4 => matches.OrderByDescending(item => item.Tools.Count).ToArray(),
                5 => matches.OrderByDescending(item => item.Tools.Count(tool => tool.IsWebsite)).ToArray(),
                6 => matches.OrderByDescending(item => item.Instructions.Trim().Length).ToArray(),
                _ => matches
            };
            TaskList.SelectedItem = previous is not null && matches.Contains(previous) ? previous : null;
        }
        finally { updating = false; }
        UpdatePreview();
    }

    /// <summary>Enter moves to the result list; it never starts a session from the search box.</summary>
    private void Search_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && TaskSearch.Text.Length > 0)
        {
            TaskSearch.Clear();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Up && Keyboard.Modifiers == ModifierKeys.None && TaskList.Items.Count > 0)
        {
            TaskList.SelectedIndex = TaskList.Items.Count - 1;
            WorkspacePicker.FocusResults(TaskList);
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers != ModifierKeys.None || (e.Key != Key.Enter && e.Key != Key.Down)) return;
        WorkspacePicker.FocusResults(TaskList);
        e.Handled = true;
    }

    /// <summary>Clears the search without selecting an unrelated task.</summary>
    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        ResetFilters();
        TaskSearch.Focus();
    }

    /// <summary>Resets all filters together, preserving a still-visible selection.</summary>
    private void ResetFilters()
    {
        updating = true;
        try
        {
            TaskSearch.Clear();
            SearchDetails.IsChecked = false;
            ToolFilter.SelectedIndex = 0;
            TaskSort.SelectedIndex = 0;
        }
        finally { updating = false; }
        RefreshResults();
    }

    /// <summary>Locates the current configured task without confirming or switching sessions.</summary>
    private void SelectCurrent_Click(object sender, RoutedEventArgs e)
    {
        var current = allTasks.FirstOrDefault(task => string.Equals(task.TaskName, activeTaskName, StringComparison.OrdinalIgnoreCase));
        if (current is null) return;
        ResetFilters();
        TaskList.SelectedItem = current;
        WorkspacePicker.FocusResults(TaskList);
    }

    /// <summary>Routes the direct editor shortcut through the existing workspace task manager.</summary>
    private void EditTasks_Click(object sender, RoutedEventArgs e) => OnEditTasksRequested?.Invoke();

    /// <summary>Opens the cross-task overview without confirming this selection.</summary>
    private void Overview_Click(object sender, RoutedEventArgs e) => OnOverviewRequested?.Invoke();

    /// <summary>Opens the draft task library without confirming this selection.</summary>
    private void TaskLibrary_Click(object sender, RoutedEventArgs e) => OnTaskLibraryRequested?.Invoke();

    /// <summary>Reviews an exact configured task while keeping the current name draft.</summary>
    /// <param name="task">Previously reviewed configured task.</param>
    internal void ReviewTask(FocusTask task)
    {
        if (!allTasks.Contains(task)) return;
        ResetFilters();
        TaskList.SelectedItem = task;
        WorkspacePicker.FocusResults(TaskList);
    }

    private void SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();
    private void NameChanged(object sender, TextChangedEventArgs e) => UpdatePreview();

    /// <summary>Shows the selected configuration and its exact tool count; no tools are loaded or launched.</summary>
    private void UpdatePreview()
    {
        if (updating || Preview is null || TaskList is null || TextEntry is null || ConfirmHint is null) return;
        var task = TaskList.SelectedItem as FocusTask;
        bool sameTask = task is not null && string.Equals(task.TaskName, activeTaskName, StringComparison.OrdinalIgnoreCase);
        int activeFilters = (SearchDetails.IsChecked == true ? 1 : 0) + (ToolFilter.SelectedIndex > 0 ? 1 : 0) + (TaskSort.SelectedIndex > 0 ? 1 : 0);
        TaskFilters.Header = activeFilters == 0 ? "Filters and sorting" : $"Filters and sorting ({activeFilters} active)";
        ShowAllButton.IsEnabled = activeFilters > 0 || TaskSearch.Text.Length > 0;
        FilterCount.Text = TaskList.Items.Count == 0
            ? (allTasks.Count == 0 ? "No configured tasks. Use Edit tasks to create one." : "No matching tasks. Clear or change your search.")
            : $"{TaskList.Items.Count} of {allTasks.Count} configured tasks";
        SelectCurrentButton.IsEnabled = allTasks.Any(item => string.Equals(item.TaskName, activeTaskName, StringComparison.OrdinalIgnoreCase));
        ConfirmButton.IsEnabled = task is not null;
        PreviewSessionState.Visibility = task is not null && activeTaskName is not null ? Visibility.Visible : Visibility.Collapsed;
        PreviewSessionState.Text = sameTask ? "Current session · confirmation returns to your work." :
            "Different task · switching uses the existing session confirmation.";
        System.Windows.Automation.AutomationProperties.SetName(PreviewSessionState, "Session relationship for selected task");
        System.Windows.Automation.AutomationProperties.SetHelpText(PreviewSessionState, sameTask
            ? "The selected task matches the active session. Confirming returns to current work without switching."
            : "The selected task differs from the active session. Confirming opens the existing switch confirmation; Cancel keeps the current session.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(PreviewSessionState, System.Windows.Automation.AutomationLiveSetting.Polite);
        PreviewSessionState.ToolTip = sameTask ? "Current task session; confirming returns to existing work." : "Different task; switching requires the existing session confirmation.";
        ConfirmButton.Content = activeTaskName is null ? "Start focus session" : sameTask ? "Return to current task" : "Switch focus task…";
        System.Windows.Automation.AutomationProperties.SetName(ConfirmButton, task is null ? "Start focus session" : ConfirmButton.Content + " for " + task.TaskName);
        System.Windows.Automation.AutomationProperties.SetHelpText(ConfirmButton, task is null
            ? "Unavailable until a configured task is selected. No session starts while disabled."
            : activeTaskName is null
                ? "Starts a new focus session for the selected configured task after this explicit activation."
                : sameTask
                    ? "Returns to the existing focus session for this task without switching."
                    : "Starts the existing confirmation flow before switching from the current task. Cancel keeps the current session.");
        ConfirmButton.ToolTip = task is null ? "Select a configured task to start a session." :
            activeTaskName is null ? "Start a focus session with the selected task." :
            sameTask ? "Return to the current focus session." : "Open the existing confirmation before switching tasks.";
        ConfirmHint.Text = task is null ? "Choose a configured task." : sameTask ? "Resume the current session." :
            activeTaskName is null ? "Ready: " + task.TaskName : "Review before switching from your current task.";
        MarkdownField.SetSource(ActiveSessionHint, activeTaskName is null ? "" : "Current session: " + FocusTasks.Personalize(activeTaskName, TextEntry.Text));
        MarkdownField.SetSource(PreviewTitle, task is null ? "No task selected" : FocusTasks.Personalize(task.TaskName, TextEntry.Text));
        int websites = task?.Tools.Count(tool => tool.IsWebsite) ?? 0;
        PreviewSummary.Text = task is null ? "Select a result to see the objective and tools." :
            $"{websites} web tools · {task.Tools.Count - websites} desktop tools" + (sameTask ? " · Current session" : "");
        System.Windows.Automation.AutomationProperties.SetName(PreviewSummary, "Selected task tool summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(PreviewSummary, task is null
            ? "No task is selected; choose a result to review its configured tools."
            : $"Read-only summary: {websites} website tool(s) and {task.Tools.Count - websites} desktop tool(s)" + (sameTask ? ", matching the current session." : "."));
        PreviewSummary.ToolTip = task is null ? "Select a task to see its web and desktop tool counts." : "Read-only tool count for the selected task; no tool is loaded or launched by previewing.";
        MarkdownField.SetSource(Preview, task is null ? "No instructions to preview." : FocusTasks.Personalize(task.Instructions, TextEntry.Text));
        if (!ReferenceEquals(previewedTask, task))
        {
            previewedTask = task;
            RebuildToolPreview(task);
            PreviewScroll.ScrollToTop();
        }
        else if (task is null && PreviewTools.Children.Count != 0)
            RebuildToolPreview(null);
        NoTools.Visibility = task is not null && task.Tools.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Creates immediate local fallback rows, then resolves existing file icons and cached favicons off the dispatcher.</summary>
    /// <param name="task">Selected configuration, or null to clear the preview.</param>
    private void RebuildToolPreview(FocusTask? task)
    {
        previewIconsCancellation?.Cancel();
        previewIconsCancellation?.Dispose();
        previewIconsCancellation = null;
        PreviewTools.Children.Clear();
        if (task is null || task.Tools.Count == 0)
            return;

        FocusTool[] tools = task.Tools.ToArray();
        var rows = new DockPanel[tools.Length];
        for (int index = 0; index < tools.Length; index++)
        {
            FocusTool tool = tools[index];
            var row = new DockPanel { LastChildFill = true };
            var icon = WorkspaceIcons.Resource(null, tool.IsWebsite);
            DockPanel.SetDock(icon, Dock.Left);
            row.Children.Add(icon);
            var labels = new StackPanel();
            var toolTitle = MarkdownField.Label(tool.Name);
            toolTitle.FontWeight = FontWeights.SemiBold;
            labels.Children.Add(toolTitle);
            labels.Children.Add(new TextBlock { Text = tool.IsWebsite ? "Website" : "Desktop application", FontSize = 12, TextWrapping = TextWrapping.Wrap });
            labels.Children.Add(new TextBlock { Text = tool.Target, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
            row.Children.Add(labels);
            var surface = WorkspaceDialog.Surface(row, 8);
            surface.Margin = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap);
            surface.SetResourceReference(Border.BackgroundProperty, "WorkspaceHeaderBrush");
            System.Windows.Automation.AutomationProperties.SetName(surface, tool.Name + ", " + (tool.IsWebsite ? "Website" : "Desktop application"));
            PreviewTools.Children.Add(surface);
            rows[index] = row;
        }

        previewIconsCancellation = new CancellationTokenSource();
        _ = ResolvePreviewIconsAsync(task, tools, rows, previewIconsCancellation.Token);
    }

    /// <summary>Updates only the current preview with frozen local icons; never opens a website or launches a tool.</summary>
    /// <param name="task">Original selected task identity.</param>
    /// <param name="tools">Immutable selection snapshot in configured order.</param>
    /// <param name="rows">Corresponding dispatcher-owned preview rows.</param>
    /// <param name="cancellation">Cancelled when the selection or selector lifetime changes.</param>
    private async Task ResolvePreviewIconsAsync(FocusTask task, FocusTool[] tools, DockPanel[] rows, CancellationToken cancellation)
    {
        try
        {
            var icons = await Task.Run(() =>
            {
                var result = new ImageSource?[tools.Length];
                var websites = new Dictionary<string, ImageSource?>(StringComparer.OrdinalIgnoreCase);
                var applications = new Dictionary<string, ImageSource?>(StringComparer.OrdinalIgnoreCase);
                ImageSource? browser = null;
                bool browserResolved = false;
                for (int index = 0; index < tools.Length; index++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    FocusTool tool = tools[index];
                    if (tool.IsWebsite)
                    {
                        string key = WebsiteIconCache.Origin(tool.Target) ?? tool.Target;
                        if (!websites.TryGetValue(key, out var image))
                        {
                            image = WebsiteIconCache.Read(tool.Target);
                            websites[key] = image;
                        }
                        if (image is null && !browserResolved)
                        {
                            browser = ToolIcons.Read(task.BrowserIcon);
                            browserResolved = true;
                        }
                        result[index] = image ?? browser;
                    }
                    else
                    {
                        if (!applications.TryGetValue(tool.Target, out var image))
                        {
                            image = ToolIcons.Read(tool.Target);
                            applications[tool.Target] = image;
                        }
                        result[index] = image;
                    }
                }
                return result;
            }, cancellation);
            if (cancellation.IsCancellationRequested || !ReferenceEquals(previewedTask, task))
                return;
            for (int index = 0; index < icons.Length; index++)
            {
                if (icons[index] is not { } image)
                    continue;
                var icon = WorkspaceIcons.Resource(image, tools[index].IsWebsite);
                DockPanel.SetDock(icon, Dock.Left);
                rows[index].Children.RemoveAt(0);
                rows[index].Children.Insert(0, icon);
            }
        }
        catch (OperationCanceledException)
        {
            // The replacement selection already owns its own fallback rows.
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine("Task preview icons unavailable: " + exception.Message);
        }
    }

    /// <summary>Confirms only a selected record, never an unfinished search.</summary>
    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (TaskList.SelectedItem is FocusTask task && allTasks.Contains(task))
            OnTaskConfirmed?.Invoke(task, FocusTasks.ResolveDisplayName(TextEntry.Text));
    }
}
