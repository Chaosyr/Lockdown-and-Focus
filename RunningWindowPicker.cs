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
        header.Children.Add(status);
        var tools = new WrapPanel();
        header.Children.Add(tools);
        var footer = new StackPanel();
        var details = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        footer.Children.Add(details);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        var candidates = initial.Select(entry => new Choice(entry)).ToArray();
        bool updating = false;
        string? discoveryError = null;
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
            accept.IsEnabled = list.SelectedItems.Count > 0;
            status.Text = discoveryError ?? $"{list.Items.Count} of {candidates.Length} matching windows";
            if (list.Items.Count == 0 && discoveryError is null)
                status.Text += candidates.Length == 0 ? ". Refresh after restoring or opening an application window." : ". Clear or change the search.";
            else if (multiple && discoveryError is null)
                status.Text += $" · {list.SelectedItems.Count} selected";
            details.Text = list.SelectedItems.Count == 0 ? "No window selected." :
                multiple ? $"{list.SelectedItems.Count} visible window(s) selected." :
                ((Choice)list.SelectedItem).Title;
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
            updating = true;
            try
            {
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
        WorkspacePicker.Action(tools, "Refresh windows", "Refresh", () =>
        {
            try { candidates = discover().Select(entry => new Choice(entry)).ToArray(); discoveryError = null; Filter(); }
            catch (Exception exception) { discoveryError = "Refresh failed: " + exception.Message; Update(); }
        });
        if (multiple)
        {
            WorkspacePicker.Action(tools, "Select visible", "Check", () => list.SelectAll());
            WorkspacePicker.Action(tools, "Clear selection", "Close", () => list.UnselectAll());
        }
        list.SelectionChanged += (_, _) => { if (!updating) Update(); };
        search.TextChanged += (_, _) => Filter();
        sort.SelectionChanged += (_, _) => Filter();
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        Content = root;
        Filter(first: true);
        Loaded += (_, _) => search.Focus();
    }
}
