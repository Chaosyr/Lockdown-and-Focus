using System.IO;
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
    /// <param name="text">Original text or initial sample.</param>
    internal TaskConfigurationWindow(string path, string text)
    {
        Title = "Edit focus tasks";
        Width = 900;
        Height = 620;
        MinWidth = 480;
        MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var layout = new DockPanel { Margin = new Thickness(16) };
        var heading = new TextBlock
        {
            Text = "One task per line: Task name,[Name:URL;Name:\"C:\\Path\\App.exe\"],Instructions,Browser icon path\n" +
                "Use double quotes around CSV fields containing commas. Tools are optional. Nothing is launched while editing.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
        };
        DockPanel.SetDock(heading, Dock.Top);
        layout.Children.Add(heading);
        var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(actions, Dock.Bottom);
        layout.Children.Add(actions);
        var status = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 90, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DockPanel.SetDock(status, Dock.Bottom);
        layout.Children.Add(status);
        var editor = new TextBox
        {
            Text = text, AcceptsReturn = true, AcceptsTab = true, FontFamily = new FontFamily("Consolas"),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        layout.Children.Add(editor);
        string? original = File.Exists(path) ? text : null;
        void Validate(bool save)
        {
            var result = FocusTasks.Parse(editor.Text);
            status.Text = result.Problems.Count == 0 ? $"{result.Tasks.Count} valid tasks." : string.Join(Environment.NewLine, result.Problems);
            if (!save || result.Problems.Count > 0)
                return;
            if (result.Tasks.Count == 0)
            {
                status.Text = "Add at least one valid task before saving.";
                return;
            }
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                string? current = File.Exists(path) ? File.ReadAllText(path) : null;
                if (!string.Equals(current, original, StringComparison.Ordinal))
                {
                    status.Text = "Configuration changed outside this editor. Cancel and reopen it before saving.";
                    return;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(temporary, editor.Text);
                if (File.Exists(path))
                    File.Replace(temporary, path, path + ".bak");
                else
                    File.Move(temporary, path);
                DialogResult = true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                status.Text = "Save failed: " + exception.Message;
            }
            finally
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        Button Action(string label, Action action)
        {
            var button = new Button { Content = label, Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 8, 0) };
            button.Click += (_, _) => action();
            return button;
        }
        actions.Children.Add(Action("Interactive editor…", () =>
        {
            if (FocusTasks.Parse(editor.Text).Problems.Count > 0)
            {
                status.Text = "Repair invalid CSV rows before opening the interactive editor; no rows will be silently discarded.";
                return;
            }
            var form = new InteractiveTaskWindow(editor.Text) { Owner = this };
            if (form.ShowDialog() == true)
            {
                editor.Text = form.Result;
                Validate(false);
            }
        }));
        actions.Children.Add(Action("Validate", () => Validate(false)));
        actions.Children.Add(Action("Save tasks", () => Validate(true)));
        actions.Children.Add(Action("Cancel", () => DialogResult = false));
        Content = layout;
        Validate(false);
        Loaded += (_, _) =>
        {
            if (FocusTasks.Parse(editor.Text).Problems.Count != 0) return;
            var form = new InteractiveTaskWindow(editor.Text) { Owner = this };
            if (form.ShowDialog() == true)
            {
                editor.Text = form.Result;
                Validate(true);
            }
        };
    }
}
