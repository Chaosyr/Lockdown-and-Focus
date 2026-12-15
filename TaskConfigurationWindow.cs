using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lockdown_and_Focus;

/// <summary>
/// Edits the existing task configuration with validation and atomic replacement.
/// </summary>
internal sealed class TaskConfigurationWindow : Window
{
    /// <summary>Creates a task configuration editor without modifying the existing file until Save.</summary>
    /// <param name="path">Original configuration location.</param>
    /// <param name="original">Original file contents, or null when absent.</param>
    /// <param name="text">Original text or initial sample.</param>
    internal TaskConfigurationWindow(string path, string? original, string text)
    {
        Title = "Advanced CSV editor";
        Width = 900;
        Height = 620;
        MinWidth = 480;
        MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var layout = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var heading = new TextBlock
        {
            Text = "One task per line: Task name,[Name:URL;Name:\"C:\\Path\\App.exe\"],Instructions,Browser icon path\n" +
                "Use double quotes around CSV fields containing commas. Tools are optional. Nothing is launched while editing.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        var header = WorkspaceDialog.Heading("Advanced CSV editor", "Edit");
        header.Children.Add(heading);
        layout.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        layout.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        var status = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 90, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var validation = WorkspaceDialog.Heading("Validation", "Check");
        validation.Children.Add(status);
        layout.Children.Add(WorkspaceDialog.Band(validation, Dock.Bottom));
        System.Windows.Automation.AutomationProperties.SetName(status, "CSV validation results");
        var editor = new TextBox
        {
            Text = text, AcceptsReturn = true, AcceptsTab = true, FontFamily = new FontFamily("Consolas"),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        System.Windows.Automation.AutomationProperties.SetName(editor, "Task CSV source");
        layout.Children.Add(WorkspaceDialog.Surface(editor, 4));
        void Validate(bool save)
        {
            var result = FocusTasks.Parse(editor.Text);
            status.Text = result.Problems.Count == 0 ? $"{result.Tasks.Count} valid tasks." : string.Join(Environment.NewLine, result.Problems);
            if (!save || result.Problems.Count > 0)
                return;
            string? problem = FocusTasks.SaveConfiguration(path, original, editor.Text);
            if (problem is null)
                DialogResult = true;
            else
                status.Text = problem;
        }
        Button Action(string label, Action action)
        {
            var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
            WorkspaceIcons.SetGlyph(button, label == "Validate" ? "Check" : label == "Save tasks" ? "Save" : "Close");
            button.Click += (_, _) => action();
            return button;
        }
        editor.TextChanged += (_, _) => status.Text = "Draft changed. Validate or save to check the current text.";
        actions.Children.Add(Action("Validate", () => Validate(false)));
        actions.Children.Add(Action("Save tasks", () => Validate(true)));
        var cancel = Action("Cancel", () => DialogResult = false);
        cancel.IsCancel = true;
        actions.Children.Add(cancel);
        Content = layout;
        Validate(false);
        Loaded += (_, _) => editor.Focus();
    }
}
