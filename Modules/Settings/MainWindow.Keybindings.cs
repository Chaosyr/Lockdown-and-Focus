using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Settings;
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
        var original = new Dictionary<string, string>(draft, StringComparer.Ordinal);
        var fields = new Dictionary<string, TextBox>();
        var rows = new Dictionary<string, FrameworkElement>();
        var headings = new Dictionary<string, FrameworkElement>();
        var search = new TextBox { Margin = new Thickness(0, 0, 0, 4), ToolTip = "Search action, scope or shortcut" };
        var scope = new ComboBox { ItemsSource = new[] { "All scopes", "Workspace", "Editor" }, SelectedIndex = 0 };
        var changedOnly = new CheckBox { Content = "Changed from saved only", Margin = new Thickness(0, 4, 0, 4) };
        var unboundOnly = new CheckBox { Content = "Unbound only", Margin = new Thickness(0, 4, 0, 4) };
        var filterStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(new Label { Content = "Find keybindings", Target = search });
        panel.Children.Add(search);
        panel.Children.Add(new Label { Content = "Scope", Target = scope });
        panel.Children.Add(scope);
        panel.Children.Add(changedOnly);
        panel.Children.Add(unboundOnly);
        panel.Children.Add(filterStatus);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var footer = new StackPanel();
        footer.Children.Add(feedback);
        var actions = WorkspaceDialog.Actions();
        footer.Children.Add(actions);
        var save = WorkspacePicker.Action(actions, "Save keybindings", "Save", () => dialog.DialogResult = true);
        save.IsDefault = true;
        void Filter()
        {
            int count = 0;
            foreach (var action in WorkspaceKeybindings.Actions)
            {
                bool visible = (scope.SelectedIndex == 0 || Equals(scope.SelectedItem, action.Scope)) &&
                    (changedOnly.IsChecked != true || draft[action.Id] != original[action.Id]) &&
                    (unboundOnly.IsChecked != true || draft[action.Id].Length == 0) &&
                    FocusCompanion.ResourceSearchMatches(action.Name + " " + action.Scope + " " + draft[action.Id], search.Text);
                rows[action.Id].Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                if (visible) count++;
            }
            foreach (var pair in headings)
                pair.Value.Visibility = WorkspaceKeybindings.Actions.Any(action => action.Scope == pair.Key && rows[action.Id].Visibility == Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
            filterStatus.Text = $"{count} of {rows.Count} actions · {draft.Count(pair => pair.Value != original[pair.Key])} unsaved changes";
        }
        void Refresh()
        {
            foreach (var pair in fields)
            {
                string value = draft[pair.Key].Length == 0 ? "Unbound" : draft[pair.Key];
                if (pair.Value.Text != value) pair.Value.Text = value;
            }
            Filter();
            string? error = WorkspaceKeybindings.Validate(draft);
            feedback.Text = error ?? "No conflicts. Changes take effect on Save.";
            save.IsEnabled = error is null;
        }
        foreach (var group in WorkspaceKeybindings.Actions.GroupBy(action => action.Scope))
        {
            var groupHeading = new TextBlock { Text = group.Key, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) };
            headings[group.Key] = groupHeading;
            panel.Children.Add(groupHeading);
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
                rows[action.Id] = row;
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
        WorkspacePicker.Action(actions, "Revert to saved", "Undo", () =>
        {
            foreach (var pair in original) draft[pair.Key] = pair.Value;
            Refresh();
        });
        WorkspacePicker.Action(actions, "Reset shown to defaults", "Undo", () =>
        {
            foreach (var action in WorkspaceKeybindings.Actions.Where(action => rows[action.Id].Visibility == Visibility.Visible))
                draft[action.Id] = action.Default;
            Refresh();
        });
        var copyFeedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        footer.Children.Insert(1, copyFeedback);
        WorkspacePicker.Action(actions, "Copy shown shortcuts", "Copy", () =>
            WorkspacePicker.CopyText(string.Join(Environment.NewLine, WorkspaceKeybindings.Actions
                .Where(action => rows[action.Id].Visibility == Visibility.Visible)
                .Select(action => action.Scope + " · " + action.Name + ": " + (draft[action.Id].Length == 0 ? "Unbound" : draft[action.Id]))),
                message => copyFeedback.Text = message));
        search.TextChanged += (_, _) => Filter();
        scope.SelectionChanged += (_, _) => Filter();
        changedOnly.Checked += (_, _) => Filter();
        changedOnly.Unchecked += (_, _) => Filter();
        unboundOnly.Checked += (_, _) => Filter();
        unboundOnly.Unchecked += (_, _) => Filter();
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        Refresh();
        var layout = WorkspaceDialog.Form(heading, panel, footer);
        WorkspacePicker.EnableActionArrows(layout);
        dialog.Content = layout;
        dialog.Loaded += (_, _) => search.Focus();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || WorkspaceKeybindings.Validate(draft) is not null) return;
        try
        {
            var updated = workspacePreferences with { Keybindings = new Dictionary<string, string>(draft, StringComparer.Ordinal) };
            focusStore.SaveWorkspacePreferences(updated);
            workspacePreferences = updated;
            Status.Text = "Keybindings saved.";
            AnnounceStatus(StatusAnnouncementKind.SavedState, "Keybindings saved.");
        }
        catch (Exception exception)
        {
            Status.Text = "Could not save keybindings: " + exception.Message;
            AnnounceStatus(StatusAnnouncementKind.Error, "Keybindings could not be saved.");
        }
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
            case "focus-toolbar": FocusNavigationRegion("toolbar"); break;
            case "focus-resource": FocusNavigationRegion("resource"); break;
            case "focus-notebook": FocusNavigationRegion("notebook"); break;
            case "focus-footer": FocusNavigationRegion("footer"); break;
            case "navigation-map": ShowKeyboardNavigationMap(); break;
        }
    }
}
