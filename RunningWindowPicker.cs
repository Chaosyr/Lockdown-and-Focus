using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lockdown_and_Focus;

/// <summary>Reviews verified running-window candidates without launching or attaching them.</summary>
internal sealed class RunningWindowPicker : Window
{
    private sealed record Choice(RunningApplications.Entry Entry)
    {
        public string Title => Entry.Label;
        public string Detail => "Process " + Entry.Id + " · Started " + Entry.StartTime.ToString("g");
    }

    /// <summary>Only the visible, explicitly selected results are returned after confirmation.</summary>
    internal RunningApplications.Entry[] Result { get; private set; } = Array.Empty<RunningApplications.Entry>();

    /// <summary>Uses the caller's existing candidate discovery and exclusion rules, including on refresh.</summary>
    internal RunningWindowPicker(string path, IReadOnlyList<RunningApplications.Entry> initial, Func<List<RunningApplications.Entry>> discover,
        bool additional, bool multiple)
    {
        Title = multiple ? "Add open windows" : "Select running application";
        Width = 790; Height = 580; MinWidth = 340; MinHeight = 320;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var list = new ListBox { SelectionMode = multiple ? SelectionMode.Extended : SelectionMode.Single };
        WorkspacePicker.Describe(list, "Title", "Detail");
        System.Windows.Automation.AutomationProperties.SetName(list, "Matching application windows");
        var header = WorkspaceDialog.Heading(Title, "App", multiple
            ? "Select documents to add as inactive tabs. Hidden filtered rows are not included."
            : additional ? "Select another document to open in a new tab."
            : "Select a window to present in this tab. The current presentation is released only after confirmation.");
        var identity = new DockPanel { Margin = new Thickness(0, 8, 0, 4) };
        var image = ToolIcons.Read(path);
        if (image is not null)
        {
            var icon = new Image { Source = image, Width = 28, Height = 28, Margin = new Thickness(0, 0, 8, 0) };
            DockPanel.SetDock(icon, Dock.Left); identity.Children.Add(icon);
        }
        var executable = new TextBlock { Text = Path.GetFileName(path) + Environment.NewLine + path, TextWrapping = TextWrapping.Wrap };
        identity.Children.Add(executable);
        header.Children.Add(identity);
        var search = WorkspacePicker.Search(header, "Filter window titles or process IDs", list);
        var sort = new ComboBox { ItemsSource = new[] { "Discovery order", "Title A–Z", "Newest process first", "Process ID" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        header.Children.Add(new Label { Content = "Sort windows", Target = sort, Padding = new Thickness(0, 0, 0, 4) });
        header.Children.Add(sort);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(status);
        var tools = new WrapPanel();
        header.Children.Add(tools);
        var footer = new StackPanel();
        var details = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        footer.Children.Add(new ScrollViewer { Content = details, MaxHeight = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(feedback);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        var candidates = initial.Select(entry => new Choice(entry)).ToArray();
        bool updating = false;
        string? discoveryError = null;
        Choice[] displayed = Array.Empty<Choice>();
        var copy = WorkspacePicker.Action(actions, "Copy selected window details", "Copy", () =>
            WorkspacePicker.CopyText(string.Join(Environment.NewLine + Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Title + Environment.NewLine + choice.Detail)), message => feedback.Text = message));
        var copyPath = WorkspacePicker.Action(actions, "Copy executable path", "Copy", () => WorkspacePicker.CopyText(path, message => feedback.Text = message));
        var copyTitles = WorkspacePicker.Action(actions, "Copy window titles", "Copy", () => WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Title)), message => feedback.Text = message));
        var copyIds = WorkspacePicker.Action(actions, "Copy process IDs", "Copy", () => WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Entry.Id).Distinct()), message => feedback.Text = message));
        void Confirm()
        {
            var selected = list.SelectedItems.Cast<Choice>().Select(choice => choice.Entry).ToArray();
            if (selected.Length == 0) return;
            Result = selected;
            DialogResult = true;
        }
        var accept = WorkspacePicker.Action(actions, multiple ? "Add selected" : additional ? "Open in new tab" : "Use selected window", "Check", Confirm);
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => DialogResult = false);
        cancel.IsCancel = true;
        void Update()
        {
            accept.IsEnabled = copy.IsEnabled = copyTitles.IsEnabled = copyIds.IsEnabled = list.SelectedItems.Count > 0;
            status.Text = discoveryError ?? $"{list.Items.Count} of {candidates.Length} matching windows";
            if (list.Items.Count == 0 && discoveryError is null)
                status.Text += candidates.Length == 0 ? ". Refresh after restoring or opening an application window." : ". Clear or change the search.";
            else if (multiple && discoveryError is null)
                status.Text += $" · {list.SelectedItems.Count} selected";
            details.Text = list.SelectedItems.Count == 0 ? "No window selected." :
                string.Join(Environment.NewLine, list.SelectedItems.Cast<Choice>().Select(choice => choice.Title + " · " + choice.Detail));
        }
        void Filter(bool first = false)
        {
            var selected = list.SelectedItems.Cast<Choice>().Select(choice => (choice.Entry.Id, choice.Entry.StartTime, choice.Entry.Handle)).ToHashSet();
            string query = search.Text.Trim();
            var matches = candidates.Where(choice => FocusCompanion.ResourceSearchMatches(choice.Title + " " + choice.Detail, query));
            var visible = (sort.SelectedIndex switch
            {
                1 => matches.OrderBy(choice => choice.Title, StringComparer.OrdinalIgnoreCase),
                2 => matches.OrderByDescending(choice => choice.Entry.StartTime),
                3 => matches.OrderBy(choice => choice.Entry.Id),
                _ => matches
            }).ToArray();
            if (!first && displayed.SequenceEqual(visible)) { Update(); return; }
            updating = true;
            try
            {
                displayed = visible;
                list.ItemsSource = visible;
                foreach (var choice in visible)
                    if (selected.Contains((choice.Entry.Id, choice.Entry.StartTime, choice.Entry.Handle)) || (first && multiple))
                    {
                        if (multiple) list.SelectedItems.Add(choice);
                        else list.SelectedItem = choice;
                    }
                if (first && !multiple && visible.Length > 0) list.SelectedIndex = 0;
            }
            finally { updating = false; }
            Update();
        }
        var refreshWindows = WorkspacePicker.Action(tools, "Refresh windows", "Refresh", () =>
        {
            try { candidates = discover().Select(entry => new Choice(entry)).ToArray(); discoveryError = null; Filter(); }
            catch (Exception exception) { discoveryError = "Refresh failed: " + exception.Message; Update(); }
        });
        WorkspacePicker.Action(tools, "Reset filters", "Refresh", () =>
        {
            updating = true;
            try { search.Clear(); sort.SelectedIndex = 0; }
            finally { updating = false; }
            Filter(); search.Focus();
        });
        var clearQuery = WorkspacePicker.Action(tools, "Clear search", "Close", () => { search.Clear(); search.Focus(); });
        if (multiple)
        {
            void ChangeSelection(Action change)
            {
                updating = true;
                try { change(); }
                finally { updating = false; }
                Update();
            }
            WorkspacePicker.Action(tools, "Select visible", "Check", () => ChangeSelection(list.SelectAll));
            WorkspacePicker.Action(tools, "Clear selection", "Close", () => ChangeSelection(list.UnselectAll));
            WorkspacePicker.Action(tools, "Invert visible selection", "Refresh", () => ChangeSelection(() => { var previous = list.SelectedItems.Cast<Choice>().ToHashSet(); list.UnselectAll(); foreach (Choice choice in list.Items) if (!previous.Contains(choice)) list.SelectedItems.Add(choice); }));
        }
        list.SelectionChanged += (_, _) => { if (!updating) { feedback.Text = ""; Update(); } };
        search.TextChanged += (_, _) => { if (!updating) Filter(); };
        sort.SelectionChanged += (_, _) => { if (!updating) Filter(); };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.F5) { refreshWindows.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, refreshWindows)); args.Handled = true; return; }
            if (args.Key == System.Windows.Input.Key.Escape && search.Text.Length > 0) { search.Clear(); search.Focus(); args.Handled = true; return; }
            if (args.Key == System.Windows.Input.Key.Enter && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None && accept.IsEnabled)
            { args.Handled = true; Confirm(); }
        };
        WorkspacePicker.RowMenu(list, menu => { WorkspacePicker.MenuButton(menu, accept); WorkspacePicker.MenuButton(menu, copy); WorkspacePicker.MenuButton(menu, copyTitles); WorkspacePicker.MenuButton(menu, copyIds); WorkspacePicker.MenuButton(menu, copyPath); });
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        WorkspacePicker.EnableActionArrows(root);
        Content = root;
        Filter(first: true);
        Loaded += (_, _) => search.Focus();
    }
}
