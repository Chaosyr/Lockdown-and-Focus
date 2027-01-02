using Lockdown_and_Focus.Desktop;
using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Storage;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using Microsoft.Win32;

namespace Lockdown_and_Focus.Tasks;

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
        System.Windows.Automation.AutomationProperties.SetName(status, "Task manager feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(status, "Reports draft state, validation results, save outcomes and task-data migration status. This text is not saved to configuration.");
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
        System.Windows.Automation.AutomationProperties.SetName(listHeading, "Visible task count");
        System.Windows.Automation.AutomationProperties.SetHelpText(listHeading, "Shows how many tasks match the current filter out of all configured tasks. Filtering and display sorting never change saved configuration order.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(listHeading, System.Windows.Automation.AutomationLiveSetting.Polite);
        var listHeader = new StackPanel();
        listHeader.Children.Add(listHeading);
        var taskSearch = WorkspacePicker.Search(listHeader, "Filter tasks", list);
        System.Windows.Automation.AutomationProperties.SetHelpText(taskSearch, "Filter draft tasks by name. Press Escape while text is entered to clear this filter before closing the manager. Filtering changes no task data or saved order.");
        var includeDetails = new CheckBox { Content = "Include instructions and tools", Margin = new Thickness(0, 0, 0, 6),
            ToolTip = "Also match task instructions, tool names and tool targets when filtering. This changes only the visible task list." };
        System.Windows.Automation.AutomationProperties.SetName(includeDetails, "Include instructions and tools in task filter");
        System.Windows.Automation.AutomationProperties.SetHelpText(includeDetails, "When checked, task filtering also searches instructions and tool names or targets. It changes neither task data nor saved order.");
        listHeader.Children.Add(includeDetails);
        var taskSort = new ComboBox { ItemsSource = new[] { "Configuration order", "Name A–Z", "Most tools first" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6),
            ToolTip = "Change only the visible task order. Saved configuration order is preserved; choose Configuration order to reorder tasks." };
        System.Windows.Automation.AutomationProperties.SetName(taskSort, "Task editor display order");
        System.Windows.Automation.AutomationProperties.SetHelpText(taskSort, "Changes the visible order of tasks in this editor only. Saved configuration order and task data stay unchanged; reordering requires Configuration order with no filter.");
        listHeader.Children.Add(new Label { Content = "Display order", Target = taskSort });
        listHeader.Children.Add(taskSort);
        var taskViewActions = new WrapPanel();
        listHeader.Children.Add(taskViewActions);
        var emptyHint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4), Visibility = Visibility.Collapsed };
        System.Windows.Automation.AutomationProperties.SetName(emptyHint, "Task list empty-state guidance");
        System.Windows.Automation.AutomationProperties.SetHelpText(emptyHint, "Explains whether no tasks are configured or no tasks match the current view, and suggests the next action without changing task data.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(emptyHint, System.Windows.Automation.AutomationLiveSetting.Polite);
        listHeader.Children.Add(emptyHint);
        DockPanel.SetDock(listHeader, Dock.Top);
        side.Children.Add(listHeader);
        System.Windows.Automation.AutomationProperties.SetName(list, "Tasks in configuration order");
        System.Windows.Automation.AutomationProperties.SetHelpText(list, "Select a task with arrow keys. The list follows the current filter and display order; saved configuration order is unchanged. Use the side buttons to add, duplicate or move tasks in an unfiltered configuration-order view.");
        var sideActions = new WrapPanel();
        DockPanel.SetDock(sideActions, Dock.Bottom);
        side.Children.Add(sideActions);
        side.Children.Add(list);
        var editor = new DockPanel();
        var selectedHeading = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 20, FontWeight = FontWeights.SemiBold };
        selectedHeading.SetResourceReference(TextBlock.FontFamilyProperty, "WorkspaceHeadingFont");
        editor.Children.Add(WorkspaceDialog.Band(selectedHeading, Dock.Top));
        var tabs = WorkspaceDesign.Navigation();
        System.Windows.Automation.AutomationProperties.SetName(tabs, "Task configuration sections");
        System.Windows.Automation.AutomationProperties.SetHelpText(tabs, "Choose Details or Work tools. Native arrow-key tab navigation works; Alt+1 opens Details and Alt+2 opens Work tools without saving or changing draft data.");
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
            var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 8, 4), ToolTip = label };
            System.Windows.Automation.AutomationProperties.SetName(button, label);
            System.Windows.Automation.AutomationProperties.SetHelpText(button, "Activate " + label + ". Changes remain in this draft until Save tasks.");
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
        var nameHint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(nameHint, "Task name and rename status");
        System.Windows.Automation.AutomationProperties.SetHelpText(nameHint, "Explains whether the selected draft task is new, unchanged, renamed, active-session protected or shares a name. It adds no validation or save behavior.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(nameHint, System.Windows.Automation.AutomationLiveSetting.Polite);
        fields.Children.Add(nameHint);
        var instructions = Field("Task instructions (%PreficedToBeCalled% inserts the display name)");
        System.Windows.Automation.AutomationProperties.SetHelpText(name, "Task name used in the manager and saved configuration. Renaming an existing task validates and moves its task-local data on Save tasks; an active task cannot be renamed until its session ends.");
        System.Windows.Automation.AutomationProperties.SetHelpText(instructions, "Instructions shown when this task starts. Use %PreficedToBeCalled% to insert the display name. Changes are draft-only until Save tasks.");
        instructions.TextWrapping = TextWrapping.Wrap;
        instructions.MinHeight = 112;
        instructions.MaxHeight = 220;
        instructions.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        instructions.VerticalContentAlignment = VerticalAlignment.Top;
        var icon = Field("Browser icon path (optional)");
        System.Windows.Automation.AutomationProperties.SetHelpText(icon, "Optional local browser icon path. Browse selects a local file only; no file is loaded or downloaded when this dialog opens.");
        System.Windows.Automation.AutomationProperties.SetHelpText(selectedHeading, "Heading of the task currently shown in the editor. Typing a new task name updates this heading in the draft.");
        fields.Children.Add(Action("Browse browser icon…", () =>
        {
            var picker = new OpenFileDialog { Filter = "Icons and executables|*.ico;*.exe;*.png|All files|*.*" };
            if (picker.ShowDialog(this) == true) icon.Text = picker.FileName;
        }));
        var tools = new StackPanel();
        tools.Children.Add(WorkspaceDialog.Heading("Work tools", "App", "Add the websites and applications you need. Their order below becomes the task toolbar."));
        tabs.Items.Add(WorkspaceDialog.Page("Work tools", "App", tools));
        var toolCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(toolCount, "Work tool count");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(toolCount, System.Windows.Automation.AutomationLiveSetting.Polite);
        var toolList = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(toolList, "Work tools in this task draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(toolList, "Work-tool rows in draft toolbar order. Reorder with each row's up and down buttons or drag header; nothing launches during editing.");
        var finder = new StackPanel();
        var toolSearch = new TextBox { Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "Filter work tools by name or target for this task. All rows stay in their original order." };
        System.Windows.Automation.AutomationProperties.SetName(toolSearch, "Find a work tool by name or target");
        System.Windows.Automation.AutomationProperties.SetHelpText(toolSearch, "Enter search text to find work-tool rows in this task. Press Enter for the next match or Shift+Enter for the previous match. Press Escape while text is entered to clear this search before closing. Filtering never reorders or launches tools.");
        finder.Children.Add(new Label { Content = "Find a work tool by name or target", Target = toolSearch, Padding = new Thickness(0, 0, 0, 4) });
        finder.Children.Add(toolSearch);
        var finderActions = new WrapPanel();
        finder.Children.Add(finderActions);
        var matchCount = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(matchCount, "Work tool match summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(matchCount, "Reports how many work tools match the current search and which match is active. It never changes the saved tool order.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(matchCount, System.Windows.Automation.AutomationLiveSetting.Polite);
        finder.Children.Add(matchCount);
        var rows = new List<(TextBox Name, TextBox Target, DockPanel Row, Button Up, Button Down)>();
        DockPanel? lastMatch = null;
        Button? previousMatch = null, nextMatch = null, focusMatch = null;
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
            string disabled = !hasQuery ? "Enter a work-tool search first." : "No tools match the current search.";
            if (previousMatch is not null) WorkspacePicker.SetActionState(previousMatch, hasQuery && matching.Length > 0, "Jump to the previous matching work-tool row.", disabled);
            if (nextMatch is not null) WorkspacePicker.SetActionState(nextMatch, hasQuery && matching.Length > 0, "Jump to the next matching work-tool row.", disabled);
            if (focusMatch is not null)
            {
                bool hasActiveMatch = current >= 0;
                WorkspacePicker.SetActionState(focusMatch, hasActiveMatch, "Focus the active matching work-tool name to edit it.", hasQuery ? "Choose Previous match or Next match first." : "Enter a work-tool search first.");
            }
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
        var clearToolSearch = WorkspacePicker.Action(finderActions, "Clear search", "Close", () => { toolSearch.Clear(); toolSearch.Focus(); });
        System.Windows.Automation.AutomationProperties.SetHelpText(clearToolSearch, "Clears the work-tool search and returns focus to the search box. Work-tool rows and draft order stay unchanged.");
        focusMatch = WorkspacePicker.Action(finderActions, "Edit match", "Edit", () =>
        {
            var match = rows.FirstOrDefault(row => ReferenceEquals(row.Row, lastMatch) && Matches(row));
            if (match.Name is null) return;
            match.Row.BringIntoView();
            match.Name.Focus();
            match.Name.SelectAll();
        });
        System.Windows.Automation.AutomationProperties.SetHelpText(focusMatch, "Moves focus to the active matching work-tool name and selects its text for editing. Choose a match first.");
        void RefreshToolCount()
        {
            int websites = rows.Count(row => FocusTasks.TryWebUri(row.Target.Text.Trim(), out _));
            int desktop = rows.Count(row => !FocusTasks.TryWebUri(row.Target.Text.Trim(), out _) && row.Target.Text.Trim().EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
            toolCount.Text = rows.Count == 0 ? "No work tools yet. Choose a website or application above." :
                $"{rows.Count} work tools · {websites} web · {desktop} desktop · {rows.Count - websites - desktop} other / incomplete";
            System.Windows.Automation.AutomationProperties.SetHelpText(toolCount,
                "Counts classify draft target text only; nothing is launched, attached or verified. Incomplete or other rows can still be edited before validation or saving.");
            RefreshFinder();
            if (focusMatch is not null)
                WorkspacePicker.SetActionState(focusMatch, lastMatch is not null && rows.Any(row => ReferenceEquals(row.Row, lastMatch) && Matches(row)), "Focus the active matching work-tool name to edit it.", lastMatch is null ? "Choose Previous match or Next match first." : "The active match is no longer in the search results.");
        }
        toolSearch.TextChanged += (_, _) => { lastMatch = null; RefreshToolCount(); };
        toolSearch.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.Escape && toolSearch.Text.Length > 0)
            {
                toolSearch.Clear();
                args.Handled = true;
                return;
            }
            if (args.Key != System.Windows.Input.Key.Enter) return;
            args.Handled = true;
            JumpMatch(System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift) ? -1 : 1);
            RefreshFinder();
        };
        previousMatch.Click += (_, _) => RefreshFinder();
        nextMatch.Click += (_, _) => RefreshFinder();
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
                WorkspacePicker.SetActionState(rows[i].Up, i > 0, "Move this work tool up in the draft toolbar.", "This work tool is already first.");
                WorkspacePicker.SetActionState(rows[i].Down, i < rows.Count - 1, "Move this work tool down in the draft toolbar.", "This work tool is already last.");
                System.Windows.Automation.AutomationProperties.SetPositionInSet(rows[i].Row, i + 1);
                System.Windows.Automation.AutomationProperties.SetSizeOfSet(rows[i].Row, rows.Count);
                System.Windows.Automation.AutomationProperties.SetHelpText(rows[i].Row,
                    $"Draft work tool {i + 1} of {rows.Count}. Reorder with its up and down buttons or drag the row header. Nothing launches or saves until Save tasks.");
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
            var toolName = new TextBox { Text = label, MinWidth = 64, Margin = new Thickness(0, 0, 8, 4),
                ToolTip = "Display name shown on the task toolbar. Changes stay in this draft until Save tasks." };
            System.Windows.Automation.AutomationProperties.SetName(toolName, "Tool name");
            System.Windows.Automation.AutomationProperties.SetHelpText(toolName, "Editable work-tool name for this draft task. It does not launch or save anything by itself.");
            var address = new TextBox { Text = target, MinWidth = 64, ToolTip = target.Length > 0 ? target : "No target entered yet.", Margin = new Thickness(0, 0, 0, 4) };
            System.Windows.Automation.AutomationProperties.SetName(address, "Tool URL or executable path");
            System.Windows.Automation.AutomationProperties.SetHelpText(address, "Website address or local executable path for this draft work tool. Nothing is opened, launched or verified automatically when typing.");
            address.TextChanged += (_, _) => { address.ToolTip = address.Text.Length > 0 ? address.Text : "No target entered yet."; DraftChanged(); RefreshToolCount(); };
            toolName.TextChanged += (_, _) => { DraftChanged(); RefreshToolCount(); };
            System.Windows.Automation.AutomationProperties.SetName(address, "Tool URL or executable path");
            var remove = Action("Remove", () =>
            {
                rows.RemoveAll(item => ReferenceEquals(item.Row, row));
                toolList.Children.Remove(row);
                RefreshToolActions();
                DraftChanged();
            });
            remove.ToolTip = "Remove this work tool from the draft. Nothing is deleted from disk until Save tasks.";
            System.Windows.Automation.AutomationProperties.SetHelpText(remove, "Removes this work-tool row from the draft task only. Saved task data is unchanged until Save tasks.");
            var browse = Action("Browse…", () =>
            {
                var picker = new OpenFileDialog { Filter = "Windows applications|*.exe" };
                if (picker.ShowDialog(this) == true)
                {
                    address.Text = picker.FileName;
                    if (string.IsNullOrWhiteSpace(toolName.Text)) toolName.Text = Path.GetFileNameWithoutExtension(picker.FileName);
                }
            });
            browse.ToolTip = "Browse for a local .exe to fill the target. Nothing is launched or attached.";
            System.Windows.Automation.AutomationProperties.SetHelpText(browse, "Choose a local executable path for this draft work tool. Selecting a file does not launch or attach a process.");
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
            System.Windows.Automation.AutomationProperties.SetName(kind, "Work tool type");
            System.Windows.Automation.AutomationProperties.SetHelpText(kind, "Editor classification from the target text only. It does not launch, attach to or verify any website or application.");
            void DescribeTool()
            {
                kind.Text = FocusTasks.TryWebUri(address.Text.Trim(), out _) ? "Website" :
                    string.IsNullOrWhiteSpace(address.Text) ? "Unconfigured tool" :
                    address.Text.Trim().EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? "Desktop application" : "Tool address · check before saving";
                kind.ToolTip = kind.Text + " · classification from draft target text only; nothing is launched or verified.";
                System.Windows.Automation.AutomationProperties.SetName(row, "Work tool " + (string.IsNullOrWhiteSpace(toolName.Text) ? "(unnamed)" : toolName.Text.Trim()) + " · " + kind.Text);
            }
            address.TextChanged += (_, _) => DescribeTool();
            toolName.TextChanged += (_, _) => DescribeTool();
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
            System.Windows.Automation.AutomationProperties.SetName(label, "Website display name");
            System.Windows.Automation.AutomationProperties.SetHelpText(label, "Name shown on this task's draft toolbar. It does not open or save the website until the website is added and tasks are saved.");
            var address = new TextBox { Text = "https://", Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
            System.Windows.Automation.AutomationProperties.SetName(address, "Website address");
            System.Windows.Automation.AutomationProperties.SetHelpText(address, "HTTP or HTTPS address for the draft work tool. No website is loaded, opened or verified while editing.");
            body.Children.Add(new Label { Content = "Display name", Target = label });
            body.Children.Add(label);
            body.Children.Add(new Label { Content = "Website address", Target = address });
            body.Children.Add(address);
            var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
            System.Windows.Automation.AutomationProperties.SetName(feedback, "Add website feedback");
            System.Windows.Automation.AutomationProperties.SetHelpText(feedback, "Reports whether the draft website has a valid address and display name. Nothing is opened or saved from this dialog.");
            System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
            var hostnameButton = WorkspacePicker.Action(body, "Use website hostname as name", "Web", () =>
            {
                if (FocusTasks.TryWebUri(address.Text.Trim(), out var uri) && uri is not null)
                {
                    label.Text = uri.Host;
                    feedback.Text = "Display name filled from the hostname. No website was opened.";
                }
                else feedback.Text = "Enter an HTTP or HTTPS URL before using its hostname.";
            });
            hostnameButton.ToolTip = "Fill the display name from the entered URL without loading the site.";
            System.Windows.Automation.AutomationProperties.SetHelpText(hostnameButton, "Fills the display name from a valid HTTP or HTTPS address. It does not load or open the website.");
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
            System.Windows.Automation.AutomationProperties.SetHelpText(accept, "Adds this named website to the task draft without opening it. Tasks are unchanged on disk until Save tasks.");
            void UpdateWebsiteDraft()
            {
                bool valid = FocusTasks.TryWebUri(address.Text.Trim(), out _);
                bool hasName = !string.IsNullOrWhiteSpace(label.Text);
                WorkspacePicker.SetActionState(accept, valid && hasName, "Add this website to the task draft without opening it.",
                    !valid ? "Enter an HTTP or HTTPS URL first." : "Enter a display name or use the hostname.");
                feedback.Text = !valid ? "Enter an HTTP or HTTPS URL." :
                    !hasName ? "Enter a name or use the hostname." : "Ready to add to the draft. No website will be opened.";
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
        System.Windows.Automation.AutomationProperties.SetName(addPanel, "Add work tool sources");
        System.Windows.Automation.AutomationProperties.SetHelpText(addPanel, "Choose a website or desktop tool source to add a draft row. No website loads and no application launches during editing.");
        addPanel.Children.Add(WorkspaceDialog.Heading("Add a tool", "Add", "Choose a source. Applications are never launched during editing."));
        var websites = new WrapPanel();
        var addWebsiteButton = Action("Add website…", AddWebsite);
        addWebsiteButton.ToolTip = "Open a small form to add a named website to this task draft. Nothing loads or opens.";
        System.Windows.Automation.AutomationProperties.SetHelpText(addWebsiteButton, "Opens the add website dialog for this draft task without loading the site or saving configuration.");
        websites.Children.Add(addWebsiteButton);
        var notion = Action("Notion web", () => AddTool("Notion", "https://www.notion.so/"));
        notion.ToolTip = "Add a Notion website row to this task draft. Nothing opens.";
        System.Windows.Automation.AutomationProperties.SetHelpText(notion, "Adds a draft website tool for Notion. It does not open or verify the site.");
        websites.Children.Add(notion);
        var wordWeb = Action("Word web", () => AddTool("Word", "https://word.cloud.microsoft/"));
        wordWeb.ToolTip = "Add a Word website row to this task draft. Nothing opens.";
        System.Windows.Automation.AutomationProperties.SetHelpText(wordWeb, "Adds a draft website tool for Word on the web. It does not open or verify the site.");
        websites.Children.Add(wordWeb);
        var powerpointWeb = Action("PowerPoint web", () => AddTool("PowerPoint", "https://powerpoint.cloud.microsoft/"));
        powerpointWeb.ToolTip = "Add a PowerPoint website row to this task draft. Nothing opens.";
        System.Windows.Automation.AutomationProperties.SetHelpText(powerpointWeb, "Adds a draft website tool for PowerPoint on the web. It does not open or verify the site.");
        websites.Children.Add(powerpointWeb);
        addPanel.Children.Add(new TextBlock { Text = "Websites", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        addPanel.Children.Add(websites);
        var applications = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(applications, "Add desktop application sources");
        applications.Children.Add(Action("Application catalogue…", AddFromCatalog));
        applications.Children.Add(Action("Find executable…", () => AddExecutable("", "")));
        applications.Children.Add(Action("Browse…", BrowseApplication));
        addPanel.Children.Add(new TextBlock { Text = "Desktop applications", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        addPanel.Children.Add(applications);
        var shortcuts = new WrapPanel();
        shortcuts.Children.Add(Action("IntelliJ IDEA…", () => AddExecutable("IntelliJ IDEA", "idea64.exe")));
        shortcuts.Children.Add(Action("JetBrains Rider…", () => AddExecutable("JetBrains Rider", "rider64.exe")));
        shortcuts.Children.Add(Action("Add manual entry", () => AddTool("", "")));
        var moreOptions = new Expander { Header = "IDE shortcuts & manual entry", Content = shortcuts, Margin = new Thickness(0, 4, 0, 0),
            ToolTip = "Show IDE shortcuts and a blank manual tool row. Expanding changes only this editor view." };
        System.Windows.Automation.AutomationProperties.SetName(moreOptions, "More work tool source options");
        System.Windows.Automation.AutomationProperties.SetHelpText(moreOptions, "Expands additional IDE shortcut buttons and a blank manual tool row. It adds nothing until a button is activated.");
        addPanel.Children.Add(moreOptions);
        var addSurface = WorkspaceDialog.Surface(addPanel, 8);
        addSurface.Margin = new Thickness(0, WorkspaceDialog.Gap, 0, WorkspaceDialog.Gap);
        tools.Children.Add(new Expander { Header = "Add a website or application", Content = addSurface });
        tools.Children.Add(toolCount);
        tools.Children.Add(new Expander { Header = "Find a work tool", Content = WorkspaceDialog.Surface(finder, 8),
            Margin = new Thickness(0, 0, 0, 8), IsExpanded = false });
        tools.Children.Add(toolList);
        int selected = -1;
        int[] visibleIndices = Array.Empty<int>();
        bool updating = false;
        Button? moveUp = null, moveDown = null, delete = null, clearTaskView = null;
        void RefreshNameHint()
        {
            if (selected < 0)
            {
                nameHint.Text = "Select a task or choose New to start a task draft.";
                return;
            }
            string current = name.Text.Trim();
            string? oldName = originalNames[selected];
            string state = oldName is null ? "New draft task. Save tasks adds it to the configuration." :
                string.Equals(oldName, current, StringComparison.Ordinal) ? "Existing task. The name is unchanged." :
                activeTaskName is not null && string.Equals(oldName, activeTaskName, StringComparison.OrdinalIgnoreCase)
                    ? "Active task. End the session before renaming; Save tasks reports this instead of saving." :
                    "Rename pending. Save tasks validates and moves this task's local data after confirmation.";
            bool duplicate = tasks.Where((task, index) => index != selected &&
                string.Equals(task.TaskName.Trim(), current, StringComparison.OrdinalIgnoreCase)).Any();
            nameHint.Text = state + (duplicate ? " Another draft task uses this name; rename one for distinct task identities." : "");
        }
        void RefreshTaskActions()
        {
            bool unfiltered = string.IsNullOrWhiteSpace(taskSearch.Text) && taskSort.SelectedIndex == 0;
            bool viewChanged = !string.IsNullOrWhiteSpace(taskSearch.Text) || includeDetails.IsChecked == true || taskSort.SelectedIndex != 0;
            string reorderBlocked = "Clear the task filter and choose Configuration order before reordering tasks.";
            if (clearTaskView is not null)
                WorkspacePicker.SetActionState(clearTaskView, viewChanged, "Clear the task search, include-details matching and display order without changing draft tasks.",
                    "The task list already uses the default view.");
            if (moveUp is not null)
                WorkspacePicker.SetActionState(moveUp, unfiltered && selected > 0, "Move the selected task up in configuration order.",
                    !unfiltered ? reorderBlocked : selected < 0 ? "Select a task first." : "This task is already first.");
            if (moveDown is not null)
                WorkspacePicker.SetActionState(moveDown, unfiltered && selected >= 0 && selected < tasks.Count - 1, "Move the selected task down in configuration order.",
                    !unfiltered ? reorderBlocked : selected < 0 ? "Select a task first." : "This task is already last.");
            if (delete is not null)
                WorkspacePicker.SetActionState(delete, selected >= 0, "Remove the selected task from this draft configuration.", "Select a task to delete.");
        }
        void Load(int index)
        {
            loading = true;
            selected = index;
            tabs.IsEnabled = index >= 0;
            var task = index >= 0 ? tasks[index] : new FocusTask("", Array.Empty<FocusTool>(), "", "");
            name.Text = task.TaskName;
            MarkdownField.SetSource(selectedHeading, index >= 0 ? task.TaskName : "No task selected");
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
            RefreshNameHint();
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
                emptyHint.Visibility = visibleIndices.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                emptyHint.Text = visibleIndices.Length > 0 ? "" : tasks.Count == 0
                    ? "No tasks are configured. Choose New to start a task draft; nothing is saved until Save tasks."
                    : "No tasks match the current task filter or display order. Choose Reset task view or change the filter; draft tasks are unchanged.";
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
        void ResetTaskView()
        {
            updating = true;
            try { taskSearch.Clear(); includeDetails.IsChecked = false; taskSort.SelectedIndex = 0; }
            finally { updating = false; }
            Capture();
            Refresh(selected, reload: false);
            status.Text = "Task view reset. Draft tasks are unchanged.";
            taskSearch.Focus();
        }
        clearTaskView = WorkspacePicker.Action(taskViewActions, "Reset task view", "Refresh", ResetTaskView);
        System.Windows.Automation.AutomationProperties.SetHelpText(clearTaskView, "Clears the task search text, include-details matching and display order without changing draft tasks or their configured order. Filtering and display sorting never save or launch anything.");
        taskSearch.TextChanged += (_, _) => FilterTasks();
        taskSearch.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.Escape && taskSearch.Text.Length > 0)
            {
                taskSearch.Clear();
                args.Handled = true;
            }
        };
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
        var newTask = Action("New", () =>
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
        });
        newTask.ToolTip = "Add a blank task to this draft configuration. Nothing is saved until Save tasks.";
        System.Windows.Automation.AutomationProperties.SetHelpText(newTask, "Creates a new named draft task and selects it for editing. Save tasks is still required to keep it.");
        sideActions.Children.Add(newTask);
        delete = Action("Delete…", () =>
        {
            if (selected < 0 || !FocusDialog.Confirm(this, "Remove this task from the edited configuration?", "Delete task")) return;
            tasks.RemoveAt(selected);
            originalNames.RemoveAt(selected);
            Refresh(-1);
            DraftChanged();
        });
        delete.ToolTip = "Remove the selected task from this draft configuration after confirmation.";
        System.Windows.Automation.AutomationProperties.SetHelpText(delete, "Asks for confirmation, then removes the selected task from this draft only. Saved tasks and task data stay unchanged until Save tasks.");
        sideActions.Children.Add(delete);
        var duplicateTask = Action("Duplicate task…", () =>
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
        });
        duplicateTask.ToolTip = "Copy the selected task configuration into a new draft task under a unique name.";
        System.Windows.Automation.AutomationProperties.SetHelpText(duplicateTask, "Copies the selected task name, instructions, icon and tool list into a new draft task. Task-local data is not copied and Save tasks is required.");
        fields.Children.Add(duplicateTask);
        name.TextChanged += (_, _) =>
        {
            if (selected >= 0) MarkdownField.SetSource(selectedHeading, name.Text);
            RefreshNameHint();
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
        System.Windows.Automation.AutomationProperties.SetHelpText(validate, "Checks the whole draft task configuration without saving or writing files. Press F7 from anywhere in this dialog.");
        actions.Children.Add(validate);
        var viewFeedback = Action("View feedback…", () => WorkspaceDialog.ShowReport(this, "Task manager feedback", status.Text));
        viewFeedback.ToolTip = "Open a read-only view of the current task manager feedback.";
        System.Windows.Automation.AutomationProperties.SetHelpText(viewFeedback, "Opens a read-only dialog with the current draft, validation or save feedback. It does not save or change task data.");
        actions.Children.Add(viewFeedback);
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
        System.Windows.Automation.AutomationProperties.SetHelpText(saveTasks, "Validates and writes every configured task after confirming task-data migration for renames. Press Ctrl+S; Enter in a field does not save.");
        actions.Children.Add(saveTasks);
        var cancel = Action("Cancel", () => DialogResult = false);
        cancel.IsCancel = true;
        cancel.ToolTip = "Discard unsaved task draft changes (Escape).";
        System.Windows.Automation.AutomationProperties.SetHelpText(cancel, "Closes the task manager without saving draft changes. Escape also cancels; saved configuration remains unchanged.");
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
            else if (System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Alt)
            {
                var key = args.Key == System.Windows.Input.Key.System ? args.SystemKey : args.Key;
                if (selected >= 0 && (key == System.Windows.Input.Key.D1 || key == System.Windows.Input.Key.NumPad1 ||
                    key == System.Windows.Input.Key.D2 || key == System.Windows.Input.Key.NumPad2))
                {
                    int tabIndex = key == System.Windows.Input.Key.D1 || key == System.Windows.Input.Key.NumPad1 ? 0 : 1;
                    tabs.SelectedIndex = tabIndex;
                    if (tabIndex == 0) name.Focus(); else addWebsiteButton.Focus();
                    status.Text = tabIndex == 0
                        ? "Details section selected. Draft changes remain unsaved."
                        : "Work tools section selected. Draft changes remain unsaved.";
                    args.Handled = true;
                }
            }
        };
        Content = root;
        Loaded += (_, _) => taskSearch.Focus();
        Refresh(tasks.Count == 0 ? -1 : 0);
    }
}
