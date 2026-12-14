using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

/// <summary>Searches and manages the current session's tools without loading unopened views.</summary>
internal sealed class WorkspaceTabManager : Window
{
    /// <summary>Local snapshot of an existing toolbar button and its current view state.</summary>
    internal sealed record Entry(Button Button, string Name, string Kind, string Detail, bool IsOpen, bool IsCurrent, bool IsRetained = false, bool IsPinned = false, string Group = "")
    {
        /// <summary>Readable name, kind and status for the list's wrapping template.</summary>
        public string Label => $"{Name} · {Kind} · {(IsCurrent ? "Current" : IsRetained ? "Retained · click to resume" : IsOpen ? "Open" : "Not open")}" +
            (IsPinned ? " · Pinned" : "") + (string.IsNullOrWhiteSpace(Group) ? "" : " · Group: " + Group) + (string.IsNullOrWhiteSpace(Detail) || Detail == Name ? "" : "\n" + Detail);
    }

    /// <summary>Resource to activate after the dialog closes.</summary>
    internal Button? OpenButton { get; private set; }
    /// <summary>Explicitly selected cached views to close after the dialog closes.</summary>
    internal Button[] CloseButtons { get; private set; } = Array.Empty<Button>();

    /// <summary>Creates the tab manager with live snapshot and reorder callbacks.</summary>
    /// <param name="snapshot">Returns the current toolbar entries in session order.</param>
    /// <param name="move">Moves an existing button to a final index.</param>
    internal WorkspaceTabManager(Func<Entry[]> snapshot, Func<Button, int, bool> move, Func<Button, bool> togglePin, Action<Button[], string> assignGroup)
    {
        Title = "Manage tabs";
        Width = 800;
        Height = 570;
        MinWidth = 340;
        MinHeight = 300;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading("Manage tabs", "List",
            "Search or reorder tools, open a selected tab, or close selected views. Reordering applies immediately. Retained tabs load only when selected. Configured tools remain available to reopen.");
        var list = new ListBox { SelectionMode = SelectionMode.Extended };
        var search = WorkspacePicker.Search(header, "Search session tools", list);
        var filter = new ComboBox
        {
            ItemsSource = new[] { "All tools", "Loaded", "Retained", "Not open", "Pinned" },
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap)
        };
        header.Children.Add(new Label { Content = "Show", Target = filter, Padding = new Thickness(0, 0, 0, WorkspaceDialog.SmallGap) });
        header.Children.Add(filter);
        var count = new TextBlock { TextWrapping = TextWrapping.Wrap };
        header.Children.Add(count);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        WorkspaceDialog.WrapList(list, "Label");
        System.Windows.Automation.AutomationProperties.SetName(list, "Workspace tabs in toolbar order");
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        Button ActionButton(string label, string glyph)
        {
            var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 6, 4) };
            WorkspaceIcons.SetGlyph(button, glyph);
            actions.Children.Add(button);
            return button;
        }
        var earlier = ActionButton("Move earlier", "Back");
        var later = ActionButton("Move later", "Forward");
        var pin = ActionButton("Pin / unpin", "Check");
        var group = ActionButton("Set group…", "List");
        var refresh = ActionButton("Refresh list", "Refresh");
        var open = ActionButton("Open selected", "Play");
        var close = ActionButton("Close selected views", "Close");
        var done = ActionButton("Done", "Check");
        done.IsCancel = true;
        var selectionHint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap) };
        var footer = new StackPanel();
        footer.Children.Add(selectionHint);
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        Content = root;

        void UpdateActions()
        {
            var selected = list.SelectedItems.Cast<Entry>().ToArray();
            var all = snapshot();
            int index = selected.Length == 1 ? Array.FindIndex(all, item => ReferenceEquals(item.Button, selected[0].Button)) : -1;
            earlier.IsEnabled = index > 0;
            later.IsEnabled = index >= 0 && index < all.Length - 1;
            open.IsEnabled = index >= 0;
            pin.IsEnabled = index >= 0 && (selected[0].IsPinned || all.Count(item => item.IsPinned) < RetainedWorkspaceTab.MaximumPins);
            pin.Content = index >= 0 && selected[0].IsPinned ? "Unpin selected" : "Pin selected";
            pin.ToolTip = $"Up to {RetainedWorkspaceTab.MaximumPins} fixed shortcuts per task.";
            close.IsEnabled = selected.Any(item => item.IsOpen);
            group.IsEnabled = selected.Length > 0;
            selectionHint.Text = selected.Length == 0 ? "Choose a visible tool to manage." :
                selected.Length == 1 ? "Selected: " + selected[0].Name : $"{selected.Length} visible tools selected.";
        }

        void Refresh(bool first = false)
        {
            var previous = list.SelectedItems.Cast<Entry>().Select(item => item.Button).ToHashSet();
            var all = snapshot();
            string query = search.Text.Trim();
            bool MatchesState(Entry item) => filter.SelectedIndex switch
            {
                1 => item.IsOpen && !item.IsRetained,
                2 => item.IsRetained,
                3 => !item.IsOpen && !item.IsRetained,
                4 => item.IsPinned,
                _ => true
            };
            var visible = all.Where(item => MatchesState(item) && item.Label.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
            list.ItemsSource = visible;
            foreach (var item in visible)
                if (previous.Contains(item.Button))
                    list.SelectedItems.Add(item);
            if (first && list.SelectedItems.Count == 0 && visible.FirstOrDefault(item => item.IsCurrent) is { } current)
                list.SelectedItem = current;
            count.Text = visible.Length == 0 ? "No matching tools. Clear the search or change the state filter." :
                $"{visible.Length} of {all.Length} tools · {all.Count(item => item.IsOpen && !item.IsRetained)} loaded · {all.Count(item => item.IsRetained)} retained";
            UpdateActions();
        }

        void Reorder(int direction)
        {
            if (list.SelectedItems.Count != 1 || list.SelectedItem is not Entry selected)
                return;
            var all = snapshot();
            int index = Array.FindIndex(all, item => ReferenceEquals(item.Button, selected.Button));
            if (FocusCompanion.TryStepDestination(index, direction, all.Length, out int destination) && move(selected.Button, destination))
            {
                Refresh();
                if (list.SelectedItem is not null)
                    list.ScrollIntoView(list.SelectedItem);
            }
        }

        void OpenSelected()
        {
            if (list.SelectedItems.Count != 1 || list.SelectedItem is not Entry item)
                return;
            OpenButton = item.Button;
            DialogResult = true;
        }

        earlier.Click += (_, _) => Reorder(-1);
        later.Click += (_, _) => Reorder(1);
        pin.Click += (_, _) =>
        {
            if (list.SelectedItems.Count == 1 && list.SelectedItem is Entry item && togglePin(item.Button))
                Refresh();
        };
        group.Click += (_, _) =>
        {
            var selected = list.SelectedItems.Cast<Entry>().ToArray();
            if (selected.Length == 0)
                return;
            var dialog = new Window { Title = "Resource group", Width = 420, SizeToContent = SizeToContent.Height };
            var heading = WorkspaceDialog.Heading("Resource group", "List", "Enter a group name for selected resources, or leave blank to remove their grouping.");
            var panel = new StackPanel();
            var input = new TextBox { Text = selected.Select(item => item.Group).Distinct().Count() == 1 ? selected[0].Group : "", Margin = new Thickness(0, 8, 0, 8) };
            panel.Children.Add(input);
            var save = new Button { Content = "Apply group", IsDefault = true, Padding = WorkspaceDialog.ButtonPadding };
            save.Click += (_, _) => dialog.DialogResult = true;
            var groupActions = WorkspaceDialog.Actions();
            WorkspaceIcons.SetGlyph(save, "Save");
            groupActions.Children.Add(save);
            WorkspacePicker.Action(groupActions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
            dialog.Content = WorkspaceDialog.Form(heading, panel, groupActions);
            dialog.Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
            if (WorkspaceDialog.Show(dialog, this) == true)
            {
                assignGroup(selected.Select(item => item.Button).ToArray(), input.Text.Trim());
                Refresh();
            }
        };
        refresh.Click += (_, _) => Refresh();
        open.Click += (_, _) => OpenSelected();
        close.Click += (_, _) =>
        {
            var chosen = list.SelectedItems.Cast<Entry>().Where(item => item.IsOpen).Select(item => item.Button).ToArray();
            if (chosen.Length == 0)
                return;
            if (!FocusDialog.Confirm(this, $"Close {chosen.Length} selected workspace view(s)? Embedded applications will be released, not closed. Browser page state may be lost.", "Close selected views"))
                return;
            CloseButtons = chosen;
            DialogResult = true;
        };
        search.TextChanged += (_, _) => Refresh();
        filter.SelectionChanged += (_, _) => Refresh();
        list.SelectionChanged += (_, _) => UpdateActions();
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter)
            {
                args.Handled = true;
                OpenSelected();
            }
        };
        list.MouseDoubleClick += (_, args) =>
        {
            if (list.SelectedItems.Count == 1 && args.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(list, source) is ListBoxItem)
                OpenSelected();
        };
        Refresh(first: true);
        Loaded += (_, _) => search.Focus();
    }
}
