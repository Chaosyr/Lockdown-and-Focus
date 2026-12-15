using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private void Keybindings_Click(object sender, RoutedEventArgs e) => ShowKeybindings();

    /// <summary>Captures and saves local rebindings as a single validated settings draft.</summary>
    private void ShowKeybindings()
    {
        if (closing) return;
        var dialog = new Window { Title = "Keybindings", Width = 730, Height = 660, MinWidth = 360, MinHeight = 320 };
        var heading = WorkspaceDialog.Heading(dialog.Title, "Edit",
            "Select a binding field and press the desired chord. Workspace: Ctrl+Shift+letter/function key. Editor: Ctrl or Ctrl+Shift+letter/function key. Native editing and recovery shortcuts remain reserved.");
        var panel = new StackPanel();
        var draft = WorkspaceKeybindings.Effective(workspacePreferences.Keybindings);
        var fields = new Dictionary<string, TextBox>();
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var footer = new StackPanel();
        footer.Children.Add(feedback);
        var actions = WorkspaceDialog.Actions();
        footer.Children.Add(actions);
        var save = WorkspacePicker.Action(actions, "Save keybindings", "Save", () => dialog.DialogResult = true);
        save.IsDefault = true;
        void Refresh()
        {
            foreach (var pair in fields)
                pair.Value.Text = draft[pair.Key].Length == 0 ? "Unbound" : draft[pair.Key];
            string? error = WorkspaceKeybindings.Validate(draft);
            feedback.Text = error ?? "No conflicts. Changes take effect on Save.";
            save.IsEnabled = error is null;
        }
        foreach (var group in WorkspaceKeybindings.Actions.GroupBy(action => action.Scope))
        {
            panel.Children.Add(new TextBlock { Text = group.Key, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) });
            foreach (var action in group)
            {
                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                var buttons = new WrapPanel();
                DockPanel.SetDock(buttons, Dock.Right);
                row.Children.Add(buttons);
                var field = new TextBox { IsReadOnly = true, MinWidth = 105, Margin = new Thickness(6, 0, 4, 0),
                    ToolTip = "Focus this field and press a new shortcut. Tab moves focus; use Unbind to disable." };
                System.Windows.Automation.AutomationProperties.SetName(field, action.Name + " shortcut");
                fields.Add(action.Id, field);
                field.PreviewKeyDown += (_, args) =>
                {
                    if (args.Key is Key.Tab or Key.Escape or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift) return;
                    args.Handled = true;
                    if (args.IsRepeat) return;
                    string? chord = WorkspaceKeybindings.Chord(args.Key, Keyboard.Modifiers, action.Scope);
                    if (chord is null) { feedback.Text = "Unsupported or reserved shortcut for " + action.Name + "."; return; }
                    draft[action.Id] = chord;
                    Refresh();
                };
                buttons.Children.Add(field);
                WorkspacePicker.Action(buttons, "Reset", "Undo", () => { draft[action.Id] = action.Default; Refresh(); });
                WorkspacePicker.Action(buttons, "Unbind", "Close", () => { draft[action.Id] = ""; Refresh(); });
                row.Children.Add(new TextBlock { Text = action.Name, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
                panel.Children.Add(row);
            }
        }
        panel.Children.Add(new TextBlock { Text = "Fixed recovery: Ctrl+Shift+F12. Windows shortcuts and native copy, paste, undo, redo, select all and navigation remain unchanged.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        WorkspacePicker.Action(actions, "Reset all", "Undo", () =>
        {
            foreach (var action in WorkspaceKeybindings.Actions) draft[action.Id] = action.Default;
            Refresh();
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        Refresh();
        dialog.Content = WorkspaceDialog.Form(heading, panel, footer);
        if (WorkspaceDialog.Show(dialog, this) != true || closing || WorkspaceKeybindings.Validate(draft) is not null) return;
        try
        {
            var updated = workspacePreferences with { Keybindings = new Dictionary<string, string>(draft, StringComparer.Ordinal) };
            focusStore.SaveWorkspacePreferences(updated);
            workspacePreferences = updated;
            Status.Text = "Keybindings saved.";
        }
        catch (Exception exception) { Status.Text = "Could not save keybindings: " + exception.Message; }
    }

    /// <summary>Dispatches only local workspace actions; no hooks or synthetic input are involved.</summary>
    private void HandleWorkspaceKeybinding(KeyEventArgs e)
    {
        if (WorkspaceKeybindings.Match(workspacePreferences.Keybindings, "Workspace", e) is not { } action) return;
        if (action == "notes" && !NotebookAvailable(MainContentFrame.Content)) return;
        e.Handled = true;
        if (e.IsRepeat) return;
        switch (action)
        {
            case "commands": ShowCommandCenter(); break;
            case "home": ShowSessionLanding(); break;
            case "desk": FocusDesk_Click(this, new RoutedEventArgs()); break;
            case "tabs": ShowTabManager(); break;
            case "park": CaptureThought(true); break;
            case "parking": OpenFocusTools(FocusToolsPage.ParkingLot); break;
            case "scratch": ShowScratchpad(); break;
            case "notes": ParkThought_Click(this, new RoutedEventArgs()); break;
        }
    }
}
