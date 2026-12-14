using System.Windows;
using System.Windows.Controls;
using System.IO;
using Microsoft.Win32;

namespace Lockdown_and_Focus;

/// <summary>Edits task associations through structured fields while retaining the existing CSV format and save validation.</summary>
internal sealed class InteractiveTaskWindow : Window
{
    /// <summary>Validated serialized configuration after accepting the form.</summary>
    internal string Result { get; private set; }

    /// <summary>Creates a structured editor for a valid configuration.</summary>
    /// <param name="source">Original task CSV.</param>
    internal InteractiveTaskWindow(string source)
    {
        Result = source;
        Title = "Task manager";
        Width = 940;
        Height = 680;
        MinWidth = 650;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var tasks = FocusTasks.Parse(source).Tasks;
        var root = new DockPanel { Margin = new Thickness(16) };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4) };
        var footer = new StackPanel();
        footer.Children.Add(status);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        var side = new DockPanel { Width = 230, Margin = new Thickness(0, 0, 12, 0) };
        DockPanel.SetDock(side, Dock.Left);
        root.Children.Add(side);
        var list = new ListBox { DisplayMemberPath = "TaskName" };
        var sideActions = new WrapPanel();
        DockPanel.SetDock(sideActions, Dock.Bottom);
        side.Children.Add(sideActions);
        side.Children.Add(list);
        var fields = new StackPanel();
        root.Children.Add(new ScrollViewer { Content = fields, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        TextBox Field(string label)
        {
            var box = new TextBox { Margin = new Thickness(0, 0, 0, 8) };
            fields.Children.Add(new Label { Content = label, Target = box });
            fields.Children.Add(box);
            return box;
        }
        Button Action(string label, Action action)
        {
            var button = new Button { Content = label, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 4, 6, 4) };
            button.Click += (_, _) => action();
            return button;
        }
        var name = Field("Task name");
        var instructions = Field("Task instructions (%PreficedToBeCalled% inserts the display name)");
        instructions.TextWrapping = TextWrapping.Wrap;
        var icon = Field("Browser icon path (optional)");
        fields.Children.Add(Action("Browse browser icon…", () =>
        {
            var picker = new OpenFileDialog { Filter = "Icons and executables|*.ico;*.exe;*.png|All files|*.*" };
            if (picker.ShowDialog(this) == true) icon.Text = picker.FileName;
        }));
        fields.Children.Add(new TextBlock { Text = "Associated websites and applications", FontSize = 20, Margin = new Thickness(0, 12, 0, 4) });
        var toolList = new StackPanel();
        fields.Children.Add(toolList);
        var rows = new List<(TextBox Name, TextBox Target, DockPanel Row)>();
        void AddTool(string label, string target)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var toolName = new TextBox { Text = label, Width = 130, Margin = new Thickness(0, 0, 4, 0) };
            var address = new TextBox { Text = target, MinWidth = 80 };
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
            DockPanel.SetDock(remove, Dock.Right);
            DockPanel.SetDock(browse, Dock.Right);
            row.Children.Add(remove);
            row.Children.Add(browse);
            row.Children.Add(toolName);
            row.Children.Add(address);
            toolList.Children.Add(row);
            rows.Add((toolName, address, row));
        }
        void AddIde(string label, string executable)
        {
            try
            {
                var candidates = JetBrainsInstallations.Find(executable);
                var dialog = new Window { Owner = this, Title = "Choose " + label + " installation", Width = 760, Height = 360,
                    MinWidth = 360, MinHeight = 220, WindowStartupLocation = WindowStartupLocation.CenterOwner };
                var layout = new DockPanel { Margin = new Thickness(12) };
                var message = new TextBlock { Text = candidates.Length == 0 ?
                    "No installation found in common locations. Browse to the IDE's bin folder." :
                    "Select the exact IDE executable. Multiple installed versions may be listed.",
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
                DockPanel.SetDock(message, Dock.Top);
                layout.Children.Add(message);
                var choices = new ListBox { ItemsSource = candidates, SelectedIndex = candidates.Length > 0 ? 0 : -1 };
                string? chosen = null;
                var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
                buttons.Children.Add(Action("Use selected", () =>
                {
                    if (choices.SelectedItem is not string path || !File.Exists(path)) return;
                    chosen = path;
                    dialog.DialogResult = true;
                }));
                buttons.Children.Add(Action("Browse…", () =>
                {
                    var picker = new OpenFileDialog { Filter = label + "|" + executable, FileName = executable, CheckFileExists = true };
                    if (picker.ShowDialog(dialog) != true) return;
                    if (!string.Equals(Path.GetFileName(picker.FileName), executable, StringComparison.OrdinalIgnoreCase))
                    {
                        message.Text = "Choose " + executable + " from the IDE installation's bin folder.";
                        return;
                    }
                    chosen = picker.FileName;
                    dialog.DialogResult = true;
                }));
                buttons.Children.Add(Action("Cancel", () => dialog.DialogResult = false));
                DockPanel.SetDock(buttons, Dock.Bottom);
                layout.Children.Add(buttons);
                layout.Children.Add(choices);
                dialog.Content = layout;
                if (dialog.ShowDialog() == true && chosen is not null)
                    AddTool(label, chosen);
            }
            catch (Exception exception)
            {
                status.Text = "Could not locate the IDE: " + exception.Message + ". Use Add application to browse manually.";
            }
        }
        var add = new WrapPanel();
        add.Children.Add(Action("Add website", () => AddTool("", "https://")));
        add.Children.Add(Action("Add application", () => AddTool("", "")));
        add.Children.Add(Action("Notion web", () => AddTool("Notion", "https://www.notion.so/")));
        add.Children.Add(Action("Word web", () => AddTool("Word", "https://word.cloud.microsoft/")));
        add.Children.Add(Action("PowerPoint web", () => AddTool("PowerPoint", "https://powerpoint.cloud.microsoft/")));
        add.Children.Add(Action("IntelliJ IDEA…", () => AddIde("IntelliJ IDEA", "idea64.exe")));
        add.Children.Add(Action("JetBrains Rider…", () => AddIde("JetBrains Rider", "rider64.exe")));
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
        actions.Children.Add(Action("Apply to CSV", () =>
        {
            try
            {
                Capture();
                if (tasks.Count == 0) throw new FormatException("Add at least one task.");
                Result = FocusTasks.Serialize(tasks);
                DialogResult = true;
            }
            catch (FormatException exception) { status.Text = exception.Message; }
        }));
        actions.Children.Add(Action("Cancel", () => DialogResult = false));
        Content = root;
        Refresh(tasks.Count == 0 ? -1 : 0);
    }
}
