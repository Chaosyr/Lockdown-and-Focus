using System.Windows;
using System.Windows.Controls;
using System.IO;
using Microsoft.Win32;

namespace Lockdown_and_Focus;

/// <summary>Edits task associations through structured fields while retaining the existing CSV format and save validation.</summary>
internal sealed class InteractiveTaskWindow : Window
{
    /// <summary>Creates a structured editor for a valid configuration.</summary>
    /// <param name="configPath">Configuration file path.</param>
    /// <param name="original">Original contents, or null if absent.</param>
    /// <param name="source">Original CSV or initial sample.</param>
    /// <param name="store">Local task store whose task-keyed data follows an explicit rename.</param>
    /// <param name="activeTaskName">Currently active task, which cannot be renamed until its session ends.</param>
    internal InteractiveTaskWindow(string configPath, string? original, string source, FocusLocalStore store, string? activeTaskName = null)
    {
        Title = "Task manager";
        Width = 1120;
        Height = 720;
        MinWidth = 560;
        MinHeight = 380;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var tasks = FocusTasks.Parse(source).Tasks;
        var originalNames = tasks.Select(task => (string?)task.TaskName).ToList();
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var heading = WorkspaceDialog.Heading("Manage focus tasks", "Tasks", "Edit instructions, appearance and work tools. Changes are drafts until you save all tasks.");
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));
        var status = new TextBlock { Text = "Changes are not saved until you choose Save tasks.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        var footer = new StackPanel();
        footer.Children.Add(new ScrollViewer { Content = status, MaxHeight = 80, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        var side = new DockPanel();
        var sideSurface = WorkspaceDialog.Surface(side, 8);
        sideSurface.Width = 260;
        sideSurface.Margin = new Thickness(0, 0, WorkspaceDialog.Gap, 0);
        DockPanel.SetDock(sideSurface, Dock.Left);
        root.Children.Add(sideSurface);
        var list = new ListBox { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        WorkspacePicker.Describe(list, "TaskName", "ToolSummary");
        var listHeading = new TextBlock { Text = "Your tasks · use arrows to reorder", TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };
        var listHeader = new StackPanel();
        listHeader.Children.Add(listHeading);
        var taskSearch = WorkspacePicker.Search(listHeader, "Filter tasks", list);
        var includeDetails = new CheckBox { Content = "Include instructions and tools", Margin = new Thickness(0, 0, 0, 6) };
        listHeader.Children.Add(includeDetails);
        var taskSort = new ComboBox { ItemsSource = new[] { "Configuration order", "Name A–Z", "Most tools first" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        System.Windows.Automation.AutomationProperties.SetName(taskSort, "Task editor display order");
        listHeader.Children.Add(new Label { Content = "Display order", Target = taskSort });
        listHeader.Children.Add(taskSort);
        DockPanel.SetDock(listHeader, Dock.Top);
        side.Children.Add(listHeader);
        System.Windows.Automation.AutomationProperties.SetName(list, "Tasks in configuration order");
        var sideActions = new WrapPanel();
        DockPanel.SetDock(sideActions, Dock.Bottom);
        side.Children.Add(sideActions);
        side.Children.Add(list);
        var editor = new DockPanel();
        var selectedHeading = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 20, FontWeight = FontWeights.SemiBold };
        selectedHeading.SetResourceReference(TextBlock.FontFamilyProperty, "WorkspaceHeadingFont");
        editor.Children.Add(WorkspaceDialog.Band(selectedHeading, Dock.Top));
        var tabs = new TabControl();
        System.Windows.Automation.AutomationProperties.SetName(tabs, "Task configuration sections");
        editor.Children.Add(tabs);
        root.Children.Add(editor);
        void Reflow()
        {
            bool narrow = root.ActualWidth < 800;
            DockPanel.SetDock(sideSurface, narrow ? Dock.Top : Dock.Left);
            sideSurface.Width = narrow ? double.NaN : 260;
            sideSurface.MaxHeight = narrow ? Math.Max(180, root.ActualHeight * .43) : double.PositiveInfinity;
            sideSurface.Margin = narrow ? new Thickness(0, 0, 0, WorkspaceDialog.Gap) : new Thickness(0, 0, WorkspaceDialog.Gap, 0);
        }
        root.SizeChanged += (_, _) => Reflow();
        var fields = new StackPanel();
        fields.Children.Add(WorkspaceDialog.Heading("Task details", "Edit", "The name and instructions appear when you start this task."));
        tabs.Items.Add(WorkspaceDialog.Page("Details", "Edit", fields));
        TextBox Field(string label)
        {
            var box = new TextBox { Margin = new Thickness(0, 0, 0, 8) };
            fields.Children.Add(new Label { Content = label, Target = box, Padding = new Thickness(0, 0, 0, 4) });
            fields.Children.Add(box);
            return box;
        }
        Button Action(string label, Action action)
        {
            var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4) };
            string? symbol = label switch
            {
                "Save tasks" => "Save", "Validate" => "Check", "Cancel" or "Remove" or "Delete…" => "Close", "New" or "Add manual entry" => "Add",
                "Add website…" or "Notion web" or "Word web" or "PowerPoint web" => "Web",
                "Browse browser icon…" or "Browse…" or "Find executable…" or "Find selected…" or "Application catalogue…" or "IntelliJ IDEA…" or "JetBrains Rider…" => "Search", _ => null
            };
            if (symbol is not null)
                WorkspaceIcons.SetGlyph(button, symbol);
            button.Click += (_, _) => action();
            return button;
        }
        var name = Field("Task name");
        var instructions = Field("Task instructions (%PreficedToBeCalled% inserts the display name)");
        instructions.TextWrapping = TextWrapping.Wrap;
        instructions.MinHeight = 112;
        instructions.MaxHeight = 220;
        instructions.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        instructions.VerticalContentAlignment = VerticalAlignment.Top;
        var icon = Field("Browser icon path (optional)");
        fields.Children.Add(Action("Browse browser icon…", () =>
        {
            var picker = new OpenFileDialog { Filter = "Icons and executables|*.ico;*.exe;*.png|All files|*.*" };
            if (picker.ShowDialog(this) == true) icon.Text = picker.FileName;
        }));
        var tools = new StackPanel();
        tools.Children.Add(WorkspaceDialog.Heading("Work tools", "App", "Add the websites and applications you need. Their order below becomes the task toolbar."));
        tabs.Items.Add(WorkspaceDialog.Page("Work tools", "App", tools));
        var toolCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
        var toolList = new StackPanel();
        var finder = new StackPanel();
        var toolSearch = new TextBox { Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 0, 0, 4) };
        finder.Children.Add(new Label { Content = "Find a work tool by name or target", Target = toolSearch, Padding = new Thickness(0, 0, 0, 4) });
        finder.Children.Add(toolSearch);
        var finderActions = new WrapPanel();
        finder.Children.Add(finderActions);
        var matchCount = new TextBlock { TextWrapping = TextWrapping.Wrap };
        finder.Children.Add(matchCount);
        var rows = new List<(TextBox Name, TextBox Target, DockPanel Row, Button Up, Button Down)>();
        DockPanel? lastMatch = null;
        Button? previousMatch = null, nextMatch = null;
        bool Matches((TextBox Name, TextBox Target, DockPanel Row, Button Up, Button Down) row) =>
            FocusCompanion.ResourceSearchMatches(row.Name.Text + " " + row.Target.Text, toolSearch.Text);
        void RefreshFinder()
        {
            var matching = rows.Where(Matches).ToArray();
            bool hasQuery = !string.IsNullOrWhiteSpace(toolSearch.Text);
            int current = Array.FindIndex(matching, row => ReferenceEquals(row.Row, lastMatch));
            if (current < 0) lastMatch = null;
            matchCount.Text = !hasQuery ? "Type a search, then jump to a matching row. All tools stay in their original order." :
                matching.Length == 0 ? "No matching tools." :
                current < 0 ? $"{matching.Length} matching tools · choose Next match" : $"Match {current + 1} of {matching.Length}";
            if (previousMatch is not null) previousMatch.IsEnabled = hasQuery && matching.Length > 0;
            if (nextMatch is not null) nextMatch.IsEnabled = hasQuery && matching.Length > 0;
        }
        void JumpMatch(int direction)
        {
            if (string.IsNullOrWhiteSpace(toolSearch.Text)) return;
            var matching = rows.Where(Matches).ToArray();
            if (matching.Length == 0) return;
            int current = Array.FindIndex(matching, row => ReferenceEquals(row.Row, lastMatch));
            int index = current < 0 ? (direction > 0 ? 0 : matching.Length - 1) :
                (current + direction + matching.Length) % matching.Length;
            var match = matching[index];
            lastMatch = match.Row;
            match.Row.BringIntoView();
            // Retain search focus for repeated Enter/Shift+Enter; the row remains editable by click.
            RefreshFinder();
        }
        previousMatch = WorkspacePicker.Action(finderActions, "Previous match", "Back", () => JumpMatch(-1));
        nextMatch = WorkspacePicker.Action(finderActions, "Next match", "Forward", () => JumpMatch(1));
        WorkspacePicker.Action(finderActions, "Clear search", "Close", () => { toolSearch.Clear(); toolSearch.Focus(); });
        var focusMatch = WorkspacePicker.Action(finderActions, "Edit match", "Edit", () =>
        {
            var match = rows.FirstOrDefault(row => ReferenceEquals(row.Row, lastMatch) && Matches(row));
            if (match.Name is null) return;
            match.Row.BringIntoView();
            match.Name.Focus();
            match.Name.SelectAll();
        });
        void RefreshToolCount()
        {
            int websites = rows.Count(row => FocusTasks.TryWebUri(row.Target.Text.Trim(), out _));
            int desktop = rows.Count(row => !FocusTasks.TryWebUri(row.Target.Text.Trim(), out _) && row.Target.Text.Trim().EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
            toolCount.Text = rows.Count == 0 ? "No work tools yet. Choose a website or application above." :
                $"{rows.Count} work tools · {websites} web · {desktop} desktop · {rows.Count - websites - desktop} other / incomplete";
            RefreshFinder();
            focusMatch.IsEnabled = lastMatch is not null;
        }
        toolSearch.TextChanged += (_, _) => { lastMatch = null; RefreshToolCount(); };
        toolSearch.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != System.Windows.Input.Key.Enter) return;
            args.Handled = true;
            JumpMatch(System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift) ? -1 : 1);
            focusMatch.IsEnabled = lastMatch is not null;
        };
        previousMatch.Click += (_, _) => focusMatch.IsEnabled = lastMatch is not null;
        nextMatch.Click += (_, _) => focusMatch.IsEnabled = lastMatch is not null;
        RefreshToolCount();
        bool loading = false;
        void DraftChanged()
        {
            if (!loading)
                status.Text = "Draft changed · Validate or Save tasks to check the configuration.";
        }
        void RefreshToolActions()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].Up.IsEnabled = i > 0;
                rows[i].Down.IsEnabled = i < rows.Count - 1;
            }
            RefreshToolCount();
        }
        // The visual order is the authoritative draft order; existing fields and their unsaved text are retained.
        void SyncToolOrder()
        {
            rows.Sort((first, second) => toolList.Children.IndexOf(first.Row).CompareTo(toolList.Children.IndexOf(second.Row)));
            RefreshToolActions();
            DraftChanged();
        }
        void AddTool(string label, string target)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var toolName = new TextBox { Text = label, MinWidth = 64, Margin = new Thickness(0, 0, 8, 4) };
            System.Windows.Automation.AutomationProperties.SetName(toolName, "Tool name");
            var address = new TextBox { Text = target, MinWidth = 64, ToolTip = target, Margin = new Thickness(0, 0, 0, 4) };
            address.TextChanged += (_, _) => { address.ToolTip = address.Text; DraftChanged(); RefreshToolCount(); };
            toolName.TextChanged += (_, _) => { DraftChanged(); RefreshToolCount(); };
            System.Windows.Automation.AutomationProperties.SetName(address, "Tool URL or executable path");
            var remove = Action("Remove", () =>
            {
                rows.RemoveAll(item => ReferenceEquals(item.Row, row));
                toolList.Children.Remove(row);
                RefreshToolActions();
                DraftChanged();
            });
            var browse = Action("Browse…", () =>
            {
                var picker = new OpenFileDialog { Filter = "Windows applications|*.exe" };
                if (picker.ShowDialog(this) == true)
                {
                    address.Text = picker.FileName;
                    if (string.IsNullOrWhiteSpace(toolName.Text)) toolName.Text = Path.GetFileNameWithoutExtension(picker.FileName);
                }
            });
            var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            void MoveTool(int direction)
            {
                int index = toolList.Children.IndexOf(row);
                if (!FocusCompanion.TryStepDestination(index, direction, toolList.Children.Count, out int destination))
                    return;
                toolList.Children.RemoveAt(index);
                toolList.Children.Insert(destination, row);
                SyncToolOrder();
                row.BringIntoView();
            }
            var up = Action("↑", () => MoveTool(-1));
            var down = Action("↓", () => MoveTool(1));
            up.ToolTip = "Move tool up";
            down.ToolTip = "Move tool down";
            System.Windows.Automation.AutomationProperties.SetName(up, "Move tool up");
            System.Windows.Automation.AutomationProperties.SetName(down, "Move tool down");
            buttons.Children.Add(up);
            buttons.Children.Add(down);
            buttons.Children.Add(browse);
            buttons.Children.Add(remove);
            DockPanel.SetDock(buttons, Dock.Bottom);
            row.Children.Add(buttons);
            var pair = new StackPanel();
            var kind = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
            void DescribeTool()
            {
                kind.Text = FocusTasks.TryWebUri(address.Text.Trim(), out _) ? "Website" :
                    string.IsNullOrWhiteSpace(address.Text) ? "Unconfigured tool" :
                    address.Text.Trim().EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? "Desktop application" : "Tool address · check before saving";
            }
            address.TextChanged += (_, _) => DescribeTool();
            DescribeTool();
            pair.Children.Add(kind);
            pair.Children.Add(new Label { Content = "Display name", Target = toolName, Padding = new Thickness(0, 4, 0, 4) });
            pair.Children.Add(toolName);
            pair.Children.Add(new Label { Content = "URL or executable path", Target = address, Padding = new Thickness(0, 4, 0, 4) });
            pair.Children.Add(address);
            row.Children.Add(WorkspaceDialog.Surface(pair, 8));
            toolList.Children.Add(row);
            rows.Add((toolName, address, row, up, down));
            EditorRowDrag.Attach(toolList, row, "Drag to reorder tool", SyncToolOrder);
            RefreshToolActions();
            if (!loading)
            {
                DraftChanged();
                row.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
                {
                    if (toolList.Children.Contains(row))
                    {
                        row.BringIntoView();
                        toolName.Focus();
                        toolName.SelectAll();
                    }
                }));
            }
        }
        void AddExecutable(string label, string executable)
        {
            var picker = new ExecutablePickerWindow(executable) { Owner = this };
            if (WorkspaceDialog.Show(picker, this) == true && picker.Result is { } path)
                AddTool(string.IsNullOrWhiteSpace(label) ? Path.GetFileNameWithoutExtension(path) : label, path);
        }
        void AddFromCatalog()
        {
            var dialog = new ApplicationCatalogWindow();
            if (WorkspaceDialog.Show(dialog, this) == true && dialog.Result is { } preset)
                AddExecutable(preset.Name, preset.Executable);
        }
        // Explicit add flows only create draft rows; nothing is launched or saved here.
        void AddWebsite()
        {
            var dialog = new Window { Title = "Add website", Width = 520, MinWidth = 320, SizeToContent = SizeToContent.Height };
            var body = new StackPanel();
            var label = new TextBox { Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
            var address = new TextBox { Text = "https://", Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
            body.Children.Add(new Label { Content = "Display name", Target = label });
            body.Children.Add(label);
            body.Children.Add(new Label { Content = "Website address", Target = address });
            body.Children.Add(address);
            WorkspacePicker.Action(body, "Use website hostname as name", "Web", () =>
            {
                if (FocusTasks.TryWebUri(address.Text.Trim(), out var uri) && uri is not null)
                    label.Text = uri.Host;
            }).ToolTip = "Fill the display name from the entered URL without loading the site.";
            var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
            System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
            var footerActions = WorkspaceDialog.Actions();
            var accept = WorkspacePicker.Action(footerActions, "Add website", "Add", () =>
            {
                if (string.IsNullOrWhiteSpace(label.Text) || !FocusTasks.TryWebUri(address.Text.Trim(), out _))
                {
                    feedback.Text = "Enter a display name and a valid HTTP or HTTPS URL.";
                    return;
                }
                dialog.DialogResult = true;
            });
            void UpdateWebsiteDraft()
            {
                bool valid = FocusTasks.TryWebUri(address.Text.Trim(), out _);
                accept.IsEnabled = valid && !string.IsNullOrWhiteSpace(label.Text);
                feedback.Text = !valid ? "Enter an HTTP or HTTPS URL." :
                    string.IsNullOrWhiteSpace(label.Text) ? "Enter a name or use the hostname." : "Ready to add to the draft. No website will be opened.";
            }
            label.TextChanged += (_, _) => UpdateWebsiteDraft();
            address.TextChanged += (_, _) => UpdateWebsiteDraft();
            UpdateWebsiteDraft();
            accept.IsDefault = true;
            WorkspacePicker.Action(footerActions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
            var footer = new StackPanel();
            footer.Children.Add(feedback);
            footer.Children.Add(footerActions);
            dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Add website", "Web", "Add a named website to this task's draft toolbar."), body, footer);
            dialog.Loaded += (_, _) => label.Focus();
            if (WorkspaceDialog.Show(dialog, this) == true)
                AddTool(label.Text.Trim(), address.Text.Trim());
        }
        void BrowseApplication()
        {
            var picker = new OpenFileDialog { Filter = "Windows applications|*.exe" };
            if (picker.ShowDialog(this) == true)
                AddTool(Path.GetFileNameWithoutExtension(picker.FileName), picker.FileName);
        }
        var addPanel = new StackPanel();
        addPanel.Children.Add(WorkspaceDialog.Heading("Add a tool", "Add", "Choose a source. Applications are never launched during editing."));
        var websites = new WrapPanel();
        websites.Children.Add(Action("Add website…", AddWebsite));
        websites.Children.Add(Action("Notion web", () => AddTool("Notion", "https://www.notion.so/")));
        websites.Children.Add(Action("Word web", () => AddTool("Word", "https://word.cloud.microsoft/")));
        websites.Children.Add(Action("PowerPoint web", () => AddTool("PowerPoint", "https://powerpoint.cloud.microsoft/")));
        addPanel.Children.Add(new TextBlock { Text = "Websites", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        addPanel.Children.Add(websites);
        var applications = new WrapPanel();
        applications.Children.Add(Action("Application catalogue…", AddFromCatalog));
        applications.Children.Add(Action("Find executable…", () => AddExecutable("", "")));
        applications.Children.Add(Action("Browse…", BrowseApplication));
        addPanel.Children.Add(new TextBlock { Text = "Desktop applications", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        addPanel.Children.Add(applications);
        var shortcuts = new WrapPanel();
        shortcuts.Children.Add(Action("IntelliJ IDEA…", () => AddExecutable("IntelliJ IDEA", "idea64.exe")));
        shortcuts.Children.Add(Action("JetBrains Rider…", () => AddExecutable("JetBrains Rider", "rider64.exe")));
        shortcuts.Children.Add(Action("Add manual entry", () => AddTool("", "")));
        addPanel.Children.Add(new Expander { Header = "More options", Content = shortcuts, Margin = new Thickness(0, 4, 0, 0) });
        var addSurface = WorkspaceDialog.Surface(addPanel, 8);
        addSurface.Margin = new Thickness(0, WorkspaceDialog.Gap, 0, WorkspaceDialog.Gap);
        tools.Children.Add(addSurface);
        tools.Children.Add(toolCount);
        tools.Children.Add(new Expander { Header = "Find a work tool", Content = WorkspaceDialog.Surface(finder, 8),
            Margin = new Thickness(0, 0, 0, 8), IsExpanded = false });
        tools.Children.Add(toolList);
        int selected = -1;
        int[] visibleIndices = Array.Empty<int>();
        bool updating = false;
        Button? moveUp = null, moveDown = null, delete = null;
        void RefreshTaskActions()
        {
            bool unfiltered = string.IsNullOrWhiteSpace(taskSearch.Text) && taskSort.SelectedIndex == 0;
            if (moveUp is not null) moveUp.IsEnabled = unfiltered && selected > 0;
            if (moveDown is not null) moveDown.IsEnabled = unfiltered && selected >= 0 && selected < tasks.Count - 1;
            if (delete is not null) delete.IsEnabled = selected >= 0;
        }
        void Load(int index)
        {
            loading = true;
            selected = index;
            tabs.IsEnabled = index >= 0;
            var task = index >= 0 ? tasks[index] : new FocusTask("", Array.Empty<FocusTool>(), "", "");
            name.Text = task.TaskName;
            selectedHeading.Text = index >= 0 ? task.TaskName : "No task selected";
            instructions.Text = task.Instructions;
            icon.Text = task.BrowserIcon;
            rows.Clear();
            toolList.Children.Clear();
            lastMatch = null;
            toolSearch.Clear();
            foreach (var tool in task.Tools) AddTool(tool.Name, tool.Target);
            RefreshToolActions();
            loading = false;
            RefreshTaskActions();
        }
        void Capture()
        {
            if (selected < 0) return;
            tasks[selected] = new FocusTask(name.Text.Trim(), rows.Select(row => new FocusTool(row.Name.Text.Trim(), row.Target.Text.Trim(),
                FocusTasks.TryWebUri(row.Target.Text.Trim(), out _))).ToArray(), instructions.Text, icon.Text.Trim());
        }
        void Refresh(int index, bool reload = true)
        {
            updating = true;
            try
            {
                string query = taskSearch.Text.Trim();
                var matches = Enumerable.Range(0, tasks.Count).Where(i => query.Length == 0 || FocusCompanion.ResourceSearchMatches(
                    includeDetails.IsChecked == true ? tasks[i].TaskName + " " + tasks[i].Instructions + " " +
                        string.Join(" ", tasks[i].Tools.Select(tool => tool.Name + " " + tool.Target)) : tasks[i].TaskName, query));
                visibleIndices = (taskSort.SelectedIndex switch
                {
                    1 => matches.OrderBy(i => tasks[i].TaskName, StringComparer.OrdinalIgnoreCase),
                    2 => matches.OrderByDescending(i => tasks[i].Tools.Count),
                    _ => matches
                }).ToArray();
                list.ItemsSource = visibleIndices.Select(i => tasks[i]).ToArray();
                list.SelectedIndex = Array.IndexOf(visibleIndices, index);
                listHeading.Text = visibleIndices.Length == 0 ? (tasks.Count == 0 ? "No tasks yet" : "No matching tasks") :
                    $"{visibleIndices.Length} of {tasks.Count} tasks";
                if (list.SelectedItem is not null)
                    list.ScrollIntoView(list.SelectedItem);
                int visibleSelection = list.SelectedIndex < 0 ? -1 : visibleIndices[list.SelectedIndex];
                if (reload || visibleSelection != selected)
                    Load(visibleSelection);
                else
                    RefreshTaskActions();
            }
            finally { updating = false; }
        }
        void FilterTasks()
        {
            if (updating) return;
            Capture();
            Refresh(selected, reload: false);
        }
        taskSearch.TextChanged += (_, _) => FilterTasks();
        includeDetails.Checked += (_, _) => FilterTasks();
        includeDetails.Unchecked += (_, _) => FilterTasks();
        taskSort.SelectionChanged += (_, _) => FilterTasks();
        list.SelectionChanged += (_, _) =>
        {
            if (updating) return;
            int index = list.SelectedIndex < 0 ? -1 : visibleIndices[list.SelectedIndex];
            Capture();
            Refresh(index);
        };
        void MoveTask(int destination)
        {
            if (!string.IsNullOrWhiteSpace(taskSearch.Text) || taskSort.SelectedIndex != 0 || selected < 0 || destination < 0 || destination >= tasks.Count || destination == selected)
                return;
            Capture();
            var task = tasks[selected];
            var originalName = originalNames[selected];
            tasks.RemoveAt(selected);
            originalNames.RemoveAt(selected);
            tasks.Insert(destination, task);
            originalNames.Insert(destination, originalName);
            Refresh(destination);
            DraftChanged();
        }
        moveUp = Action("↑", () => MoveTask(selected - 1));
        moveDown = Action("↓", () => MoveTask(selected + 1));
        moveUp.ToolTip = "Move task up in configuration order (clear filter first)";
        moveDown.ToolTip = "Move task down in configuration order (clear filter first)";
        System.Windows.Automation.AutomationProperties.SetName(moveUp, "Move task up");
        System.Windows.Automation.AutomationProperties.SetName(moveDown, "Move task down");
        sideActions.Children.Add(moveUp);
        sideActions.Children.Add(moveDown);
        sideActions.Children.Add(Action("New", () =>
        {
            Capture();
            string label = "New task";
            for (int i = 2; tasks.Any(task => task.TaskName.Equals(label, StringComparison.OrdinalIgnoreCase)); i++) label = "New task " + i;
            tasks.Add(new FocusTask(label, Array.Empty<FocusTool>(), "", ""));
            originalNames.Add(null);
            updating = true;
            taskSearch.Clear();
            updating = false;
            Refresh(tasks.Count - 1);
            DraftChanged();
            tabs.SelectedIndex = 0;
            name.Focus();
            name.SelectAll();
        }));
        delete = Action("Delete…", () =>
        {
            if (selected < 0 || !FocusDialog.Confirm(this, "Remove this task from the edited configuration?", "Delete task")) return;
            tasks.RemoveAt(selected);
            originalNames.RemoveAt(selected);
            Refresh(-1);
            DraftChanged();
        });
        sideActions.Children.Add(delete);
        fields.Children.Add(Action("Duplicate task…", () =>
        {
            if (selected < 0) return;
            Capture();
            var copy = FocusTasks.DuplicateDraft(tasks[selected], tasks);
            int destination = selected + 1;
            tasks.Insert(destination, copy);
            originalNames.Insert(destination, null);
            updating = true;
            try { taskSearch.Clear(); }
            finally { updating = false; }
            Refresh(destination);
            DraftChanged();
            status.Text = "Task copied into the draft. Only its configuration was copied; save explicitly to keep it.";
            tabs.SelectedIndex = 0;
            name.Focus();
            name.SelectAll();
        }));
        name.TextChanged += (_, _) =>
        {
            if (selected >= 0) selectedHeading.Text = name.Text;
            DraftChanged();
        };
        instructions.TextChanged += (_, _) => DraftChanged();
        icon.TextChanged += (_, _) => DraftChanged();
        var validate = Action("Validate", () =>
        {
            try
            {
                Capture();
                if (tasks.Count == 0) throw new FormatException("Add at least one task.");
                var result = FocusTasks.Parse(FocusTasks.Serialize(tasks));
                status.Text = result.Problems.Count == 0 ? $"{result.Tasks.Count} valid tasks. Nothing saved yet." : string.Join(Environment.NewLine, result.Problems);
            }
            catch (FormatException exception) { status.Text = exception.Message; }
        });
        validate.ToolTip = "Validate the full draft without writing (F7).";
        actions.Children.Add(validate);
        actions.Children.Add(Action("View feedback…", () => WorkspaceDialog.ShowReport(this, "Task manager feedback", status.Text)));
        var saveTasks = Action("Save tasks", () =>
        {
            try
            {
                Capture();
                if (tasks.Count == 0) throw new FormatException("Add at least one task.");
                string csv = FocusTasks.Serialize(tasks);
                var renames = new List<(int Index, string OldName, string NewName)>();
                for (int index = 0; index < tasks.Count; index++)
                {
                    string? oldName = originalNames[index];
                    string newName = tasks[index].TaskName;
                    if (oldName is null || string.Equals(oldName, newName, StringComparison.Ordinal))
                        continue;
                    if (!string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase) &&
                        activeTaskName is not null && string.Equals(oldName, activeTaskName, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("End the active session before renaming its task. No changes were saved.");
                    renames.Add((index, oldName, newName));
                }
                foreach (var rename in renames)
                    store.ValidateTaskDataRename(rename.OldName, rename.NewName);
                string? problem = FocusTasks.SaveConfiguration(configPath, original, csv);
                if (problem is not null)
                {
                    status.Text = problem;
                    return;
                }
                original = csv;
                int migrated = 0;
                string? migrateProblem = null;
                foreach (var rename in renames)
                {
                    try
                    {
                        store.MigrateTaskData(rename.OldName, rename.NewName);
                        originalNames[rename.Index] = rename.NewName;
                        migrated++;
                    }
                    catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
                    {
                        migrateProblem = error.Message;
                        break;
                    }
                }
                if (migrateProblem is not null)
                    status.Text = $"Task configuration was saved, but task data migration stopped after {migrated} rename(s): {migrateProblem}";
                else
                    DialogResult = true;
            }
            catch (Exception exception) when (exception is FormatException or InvalidOperationException or IOException or UnauthorizedAccessException or ArgumentException)
            { status.Text = exception.Message; }
        });
        // Enter in a text field must not unexpectedly persist the entire draft.
        saveTasks.ToolTip = "Validate and save every configured task (Ctrl+S).";
        actions.Children.Add(saveTasks);
        var cancel = Action("Cancel", () => DialogResult = false);
        cancel.IsCancel = true;
        actions.Children.Add(cancel);
        PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.S && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            {
                args.Handled = true;
                if (!args.IsRepeat) saveTasks.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, saveTasks));
            }
            else if (args.Key == System.Windows.Input.Key.F7 && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None)
            {
                args.Handled = true;
                if (!args.IsRepeat) validate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, validate));
            }
        };
        Content = root;
        Loaded += (_, _) => taskSearch.Focus();
        Refresh(tasks.Count == 0 ? -1 : 0);
    }
}
