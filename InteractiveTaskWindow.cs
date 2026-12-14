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
    internal InteractiveTaskWindow(string configPath, string? original, string source)
    {
        Title = "Task manager";
        Width = 1120;
        Height = 720;
        MinWidth = 560;
        MinHeight = 380;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var tasks = FocusTasks.Parse(source).Tasks;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var heading = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
        heading.Children.Add(WorkspaceDialog.Heading("Manage focus tasks", "Tasks", "Edit your task instructions and work tools. Save applies all changes together."));
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4) };
        var footer = new StackPanel();
        footer.Children.Add(status);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        var side = new DockPanel { Width = 208 };
        var sideSurface = WorkspaceDialog.Surface(side, 8);
        sideSurface.Margin = new Thickness(0, 0, 12, 0);
        DockPanel.SetDock(sideSurface, Dock.Left);
        root.Children.Add(sideSurface);
        var list = new ListBox { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        var itemText = new FrameworkElementFactory(typeof(TextBlock));
        itemText.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("TaskName"));
        itemText.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        list.ItemTemplate = new DataTemplate { VisualTree = itemText };
        var listHeading = new TextBlock { Text = "Your tasks (↑ / ↓ to reorder)", TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(listHeading, Dock.Top);
        side.Children.Add(listHeading);
        var sideActions = new WrapPanel();
        DockPanel.SetDock(sideActions, Dock.Bottom);
        side.Children.Add(sideActions);
        side.Children.Add(list);
        var fields = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
        root.Children.Add(WorkspaceDialog.Surface(new ScrollViewer { Content = fields, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }));
        fields.Children.Add(WorkspaceDialog.Heading("Task details", "Edit"));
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
                "Save tasks" => "Save", "Cancel" or "Remove" or "Delete…" => "Close", "New" => "Add",
                "Add website" or "Notion web" or "Word web" or "PowerPoint web" => "Web", "Add application" => "App",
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
        instructions.MinHeight = 72;
        instructions.VerticalContentAlignment = VerticalAlignment.Top;
        var icon = Field("Browser icon path (optional)");
        fields.Children.Add(Action("Browse browser icon…", () =>
        {
            var picker = new OpenFileDialog { Filter = "Icons and executables|*.ico;*.exe;*.png|All files|*.*" };
            if (picker.ShowDialog(this) == true) icon.Text = picker.FileName;
        }));
        fields.Children.Add(WorkspaceDialog.Heading("Associated websites and applications", "App"));
        fields.Children.Add(new TextBlock { Text = "Drag tool grips or use the arrows to change their toolbar order. Save tasks to apply the order to future sessions.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        var toolList = new StackPanel();
        fields.Children.Add(toolList);
        var rows = new List<(TextBox Name, TextBox Target, DockPanel Row)>();
        // The visual order is the authoritative draft order; existing fields and their unsaved text are retained.
        void SyncToolOrder() => rows.Sort((first, second) => toolList.Children.IndexOf(first.Row).CompareTo(toolList.Children.IndexOf(second.Row)));
        void AddTool(string label, string target)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var toolName = new TextBox { Text = label, MinWidth = 64, Margin = new Thickness(0, 0, 8, 4) };
            System.Windows.Automation.AutomationProperties.SetName(toolName, "Tool name");
            var address = new TextBox { Text = target, MinWidth = 64, ToolTip = target, Margin = new Thickness(0, 0, 0, 4) };
            address.TextChanged += (_, _) => address.ToolTip = address.Text;
            System.Windows.Automation.AutomationProperties.SetName(address, "Tool URL or executable path");
            var remove = Action("Remove", () =>
            {
                rows.RemoveAll(item => ReferenceEquals(item.Row, row));
                toolList.Children.Remove(row);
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
            var pair = new Grid();
            pair.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pair.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            Grid.SetColumn(address, 1);
            pair.Children.Add(toolName);
            pair.Children.Add(address);
            row.Children.Add(pair);
            toolList.Children.Add(row);
            rows.Add((toolName, address, row));
            EditorRowDrag.Attach(toolList, row, "Drag to reorder tool", SyncToolOrder);
        }
        void AddExecutable(string label, string executable)
        {
            var picker = new ExecutablePickerWindow(executable) { Owner = this };
            if (WorkspaceDialog.Show(picker, this) == true && picker.Result is { } path)
                AddTool(string.IsNullOrWhiteSpace(label) ? Path.GetFileNameWithoutExtension(path) : label, path);
        }
        void AddFromCatalog()
        {
            var dialog = new Window { Owner = this, Title = "Find a work application", Width = 600, Height = 520,
                MinWidth = 320, MinHeight = 260, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var layout = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
            var header = WorkspaceDialog.Heading("Application catalogue", "App");
            header.Children.Add(new TextBlock { Text = "Choose an application to locate its installed executable. Native hosting depends on the application and Windows.",
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
            var search = new TextBox { Margin = new Thickness(0, 0, 0, 8), ToolTip = "Search by application, category or executable filename." };
            System.Windows.Automation.AutomationProperties.SetName(search, "Search application catalogue");
            header.Children.Add(search);
            layout.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
            var results = new ListBox();
            WorkspaceDialog.WrapList(results, "Label");
            void Refresh()
            {
                results.ItemsSource = ApplicationCatalog.Search(search.Text).ToArray();
                results.SelectedIndex = results.Items.Count > 0 ? 0 : -1;
            }
            search.TextChanged += (_, _) => Refresh();
            var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            buttons.Children.Add(Action("Find selected…", () =>
            {
                if (results.SelectedItem is ApplicationPreset)
                    dialog.DialogResult = true;
            }));
            buttons.Children.Add(Action("Cancel", () => dialog.DialogResult = false));
            layout.Children.Add(WorkspaceDialog.Band(buttons, Dock.Bottom));
            layout.Children.Add(WorkspaceDialog.Surface(results, 4));
            dialog.Content = layout;
            Refresh();
            dialog.Loaded += (_, _) => search.Focus();
            if (WorkspaceDialog.Show(dialog, this) == true && results.SelectedItem is ApplicationPreset preset)
                AddExecutable(preset.Name, preset.Executable);
        }
        var add = new WrapPanel();
        add.Children.Add(Action("Add website", () => AddTool("", "https://")));
        add.Children.Add(Action("Add application", () => AddTool("", "")));
        add.Children.Add(Action("Find executable…", () => AddExecutable("", "")));
        add.Children.Add(Action("Application catalogue…", AddFromCatalog));
        add.Children.Add(Action("Notion web", () => AddTool("Notion", "https://www.notion.so/")));
        add.Children.Add(Action("Word web", () => AddTool("Word", "https://word.cloud.microsoft/")));
        add.Children.Add(Action("PowerPoint web", () => AddTool("PowerPoint", "https://powerpoint.cloud.microsoft/")));
        add.Children.Add(Action("IntelliJ IDEA…", () => AddExecutable("IntelliJ IDEA", "idea64.exe")));
        add.Children.Add(Action("JetBrains Rider…", () => AddExecutable("JetBrains Rider", "rider64.exe")));
        fields.Children.Add(add);
        int selected = -1;
        bool updating = false;
        void Load(int index)
        {
            selected = index;
            fields.IsEnabled = index >= 0;
            var task = index >= 0 ? tasks[index] : new FocusTask("", Array.Empty<FocusTool>(), "", "");
            name.Text = task.TaskName;
            instructions.Text = task.Instructions;
            icon.Text = task.BrowserIcon;
            rows.Clear();
            toolList.Children.Clear();
            foreach (var tool in task.Tools) AddTool(tool.Name, tool.Target);
        }
        void Capture()
        {
            if (selected < 0) return;
            tasks[selected] = new FocusTask(name.Text.Trim(), rows.Select(row => new FocusTool(row.Name.Text.Trim(), row.Target.Text.Trim(),
                FocusTasks.TryWebUri(row.Target.Text.Trim(), out _))).ToArray(), instructions.Text, icon.Text.Trim());
        }
        void Refresh(int index)
        {
            updating = true;
            list.ItemsSource = null;
            list.ItemsSource = tasks;
            list.SelectedIndex = index;
            Load(index);
            updating = false;
        }
        list.SelectionChanged += (_, _) =>
        {
            if (updating) return;
            int index = list.SelectedIndex;
            Capture();
            Refresh(index);
        };
        void MoveTask(int destination)
        {
            if (selected < 0 || destination < 0 || destination >= tasks.Count || destination == selected)
                return;
            Capture();
            var task = tasks[selected];
            tasks.RemoveAt(selected);
            tasks.Insert(destination, task);
            Refresh(destination);
        }
        sideActions.Children.Add(Action("↑", () => MoveTask(selected - 1)));
        sideActions.Children.Add(Action("↓", () => MoveTask(selected + 1)));
        sideActions.Children.Add(Action("New", () =>
        {
            Capture();
            string label = "New task";
            for (int i = 2; tasks.Any(task => task.TaskName.Equals(label, StringComparison.OrdinalIgnoreCase)); i++) label = "New task " + i;
            tasks.Add(new FocusTask(label, Array.Empty<FocusTool>(), "", ""));
            Refresh(tasks.Count - 1);
        }));
        sideActions.Children.Add(Action("Delete…", () =>
        {
            if (selected < 0 || !FocusDialog.Confirm(this, "Remove this task from the edited configuration?", "Delete task")) return;
            tasks.RemoveAt(selected);
            Refresh(tasks.Count == 0 ? -1 : Math.Min(selected, tasks.Count - 1));
        }));
        var saveTasks = Action("Save tasks", () =>
        {
            try
            {
                Capture();
                if (tasks.Count == 0) throw new FormatException("Add at least one task.");
                string? problem = FocusTasks.SaveConfiguration(configPath, original, FocusTasks.Serialize(tasks));
                if (problem is null)
                    DialogResult = true;
                else
                    status.Text = problem;
            }
            catch (FormatException exception) { status.Text = exception.Message; }
        });
        saveTasks.IsDefault = true;
        actions.Children.Add(saveTasks);
        var cancel = Action("Cancel", () => DialogResult = false);
        cancel.IsCancel = true;
        actions.Children.Add(cancel);
        Content = root;
        Refresh(tasks.Count == 0 ? -1 : 0);
    }
}
