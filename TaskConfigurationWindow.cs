using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
        var draftSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(draftSummary, "CSV draft size summary");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(draftSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(draftSummary);
        layout.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        layout.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        var status = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 90, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var validation = WorkspaceDialog.Heading("Validation", "Check");
        validation.Children.Add(status);
        layout.Children.Add(WorkspaceDialog.Band(validation, Dock.Bottom));
        System.Windows.Automation.AutomationProperties.SetName(status, "CSV validation results");
        System.Windows.Automation.AutomationProperties.SetHelpText(status, "Shows validation results or the result of restoring, copying or saving the draft. F5 or Ctrl+Enter validates without saving.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        status.ToolTip = "Validation results for the current draft.";
        var copyStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(copyStatus, "CSV draft action feedback");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(copyStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        validation.Children.Add(copyStatus);
        var editor = new TextBox
        {
            Text = text, AcceptsReturn = true, AcceptsTab = true, FontFamily = new FontFamily("Consolas"),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        System.Windows.Automation.AutomationProperties.SetName(editor, "Task CSV source");
        System.Windows.Automation.AutomationProperties.SetHelpText(editor, "Edit one task per line using the legacy CSV format. Nothing is launched while editing and no file changes until Save tasks.");
        editor.ToolTip = "Draft only. Press Ctrl+S to validate and save tasks, or F5 / Ctrl+Enter to validate without saving.";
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
        string loadedText = text;
        void UpdateDraftInfo()
        {
            string normalized = editor.Text.Replace("\r\n", "\n").Replace('\r', '\n');
            int lineCount = normalized.Length == 0 ? 0 : normalized.Split('\n').Length;
            draftSummary.Text = $"Current draft: {lineCount:N0} line(s) · {editor.Text.Length:N0} character(s).";
        }
        var copySource = WorkspacePicker.Action(actions, "Copy source", "Copy", () =>
            WorkspacePicker.CopyText(editor.Text, message => copyStatus.Text = message, "CSV source"));
        System.Windows.Automation.AutomationProperties.SetHelpText(copySource, "Copies the current draft CSV text without validating or saving it.");
        var restore = WorkspacePicker.Action(actions, "Restore loaded text", "Undo", () =>
        {
            if (!FocusDialog.Confirm(this, "Replace the current draft with the text loaded when this editor opened? Save tasks writes changes only when you choose it.", "Restore loaded text"))
                return;
            editor.Text = loadedText;
            copyStatus.Text = "Draft restored to the loaded text.";
            editor.Focus();
        });
        System.Windows.Automation.AutomationProperties.SetHelpText(restore, "Replaces the draft with the text loaded when this editor opened. No file changes until Save tasks.");
        editor.TextChanged += (_, _) =>
        {
            status.Text = "Draft changed. Validate or save to check the current text.";
            copyStatus.Text = "";
            UpdateDraftInfo();
            WorkspacePicker.SetActionState(copySource, editor.Text.Length > 0, "Copy the current draft CSV source.", "The draft is empty.");
            WorkspacePicker.SetActionState(restore, !string.Equals(editor.Text, loadedText, StringComparison.Ordinal),
                "Restore the text loaded when this editor opened.", "The draft already matches the loaded text.");
        };
        var validateButton = Action("Validate", () => Validate(false));
        validateButton.ToolTip = "Check the draft without saving (F5 or Ctrl+Enter).";
        System.Windows.Automation.AutomationProperties.SetHelpText(validateButton, "Parses the current draft and reports problems without writing the configuration file. Shortcut: F5 or Ctrl+Enter.");
        var saveButton = Action("Save tasks", () => Validate(true));
        saveButton.ToolTip = "Validate and save tasks (Ctrl+S). No file changes if validation fails.";
        System.Windows.Automation.AutomationProperties.SetHelpText(saveButton, "Validates the current draft and atomically saves the configuration. Shortcut: Ctrl+S. Nothing is saved when problems exist.");
        actions.Children.Add(validateButton);
        actions.Children.Add(saveButton);
        var cancel = Action("Cancel", () => DialogResult = false);
        cancel.IsCancel = true;
        cancel.ToolTip = "Close without saving changes to the configuration file.";
        actions.Children.Add(cancel);
        PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.S)
            {
                Validate(true);
                args.Handled = true;
            }
            else if (args.Key == Key.F5 || (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.Enter))
            {
                Validate(false);
                args.Handled = true;
            }
        };
        UpdateDraftInfo();
        WorkspacePicker.SetActionState(copySource, editor.Text.Length > 0, "Copy the current draft CSV source.", "The draft is empty.");
        WorkspacePicker.SetActionState(restore, !string.Equals(editor.Text, loadedText, StringComparison.Ordinal),
            "Restore the text loaded when this editor opened.", "The draft already matches the loaded text.");
        Content = layout;
        Validate(false);
        Loaded += (_, _) => editor.Focus();
    }
}
