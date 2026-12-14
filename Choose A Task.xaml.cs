using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>Selects a locally configured task and optional display name.</summary>
public partial class Choose_A_Task : UserControl
{
    /// <summary>Raised after explicit confirmation of a valid task.</summary>
    public event Action<FocusTask, string>? OnTaskConfirmed;
    /// <summary>All valid tasks, independent of the filtered dropdown.</summary>
    private readonly List<FocusTask> allTasks;
    /// <summary>Name of the running task, if any.</summary>
    private readonly string? activeTaskName;
    /// <summary>Whether the selector is updating its own items and text.</summary>
    private bool updating;
    /// <summary>Whether a typed filter is currently applied.</summary>
    private bool filtered;
    /// <summary>Coalesces editable text and selection changes after WPF synchronizes them.</summary>
    private bool refreshQueued;

    /// <summary>Initializes the task selector with its last accepted selection.</summary>
    /// <param name="tasks">Valid task records.</param>
    /// <param name="current">Previously selected task.</param>
    /// <param name="name">Last display name.</param>
    /// <param name="activeTaskName">Current running task name, or null.</param>
    public Choose_A_Task(List<FocusTask> tasks, FocusTask? current, string name, string? activeTaskName = null)
    {
        allTasks = tasks;
        this.activeTaskName = activeTaskName;
        InitializeComponent();
        WorkspaceDashboard.ConfigureColumns(ConfigurationScroll, ConfigurationGrid, ConfigurationDetails);
        updating = true;
        ActiveSessionHint.Visibility = activeTaskName is null ? Visibility.Collapsed : Visibility.Visible;
        TextEntry.Text = FocusTasks.ResolveDisplayName(name);
        TaskDropdown.ItemsSource = allTasks;
        TaskDropdown.SelectedItem = FocusTasks.PreferredTask(tasks, current?.TaskName);
        TaskDropdown.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(TaskTextChanged), true);
        updating = false;
        RefreshFilterCount(allTasks.Count);
        UpdatePreview();
    }

    /// <summary>Gets the native editable text box after the control template is applied.</summary>
    private TextBox? Editor => TaskDropdown.Template?.FindName("PART_EditableTextBox", TaskDropdown) as TextBox;

    /// <summary>Accepts only a selected record whose name matches the editable text.</summary>
    private FocusTask? SelectedTask()
    {
        var task = TaskDropdown.SelectedItem as FocusTask;
        return task is not null && string.Equals(task.TaskName, Editor?.Text ?? TaskDropdown.Text, StringComparison.Ordinal)
            ? task : null;
    }

    /// <summary>Queues a filter after the editable ComboBox updates its native selection and text.</summary>
    private void TaskTextChanged(object sender, TextChangedEventArgs e)
    {
        if (updating || refreshQueued || !ReferenceEquals(e.OriginalSource, Editor))
            return;
        refreshQueued = true;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            refreshQueued = false;
            if (updating || !IsLoaded)
                return;
            if (SelectedTask() is not null)
            {
                UpdatePreview();
                return;
            }
            string query = Editor?.Text ?? TaskDropdown.Text;
            ApplyFilter(query, true);
        }), DispatcherPriority.Background);
        UpdatePreview();
    }

    /// <summary>Filters local names without selecting a replacement or losing the typed query.</summary>
    /// <param name="query">Editable text.</param>
    /// <param name="open">Whether to display matching options.</param>
    private void ApplyFilter(string query, bool open)
    {
        var matches = FocusTasks.FilterTasks(allTasks, query);
        int caret = Editor?.CaretIndex ?? query.Length;
        updating = true;
        try
        {
            TaskDropdown.SelectedIndex = -1;
            TaskDropdown.ItemsSource = matches;
            TaskDropdown.Text = query;
            if (Editor is TextBox editor)
            {
                editor.Text = query;
                editor.CaretIndex = Math.Min(caret, query.Length);
            }
            filtered = !string.IsNullOrWhiteSpace(query);
            TaskDropdown.IsDropDownOpen = open && matches.Length > 0;
        }
        finally { updating = false; }
        RefreshFilterCount(matches.Length);
        UpdatePreview();
    }

    /// <summary>Restores the complete list when opening a previously selected filtered result.</summary>
    private void TaskDropdownOpened(object sender, EventArgs e)
    {
        if (updating || !filtered || SelectedTask() is not FocusTask selected)
            return;
        updating = true;
        try
        {
            TaskDropdown.ItemsSource = allTasks;
            TaskDropdown.SelectedItem = selected;
            TaskDropdown.Text = selected.TaskName;
            filtered = false;
        }
        finally { updating = false; }
        RefreshFilterCount(allTasks.Count);
        UpdatePreview();
    }

    /// <summary>Clears the query, leaving selection to the operator.</summary>
    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        ApplyFilter("", false);
        TaskDropdown.Focus();
        Editor?.Focus();
        TaskDropdown.IsDropDownOpen = allTasks.Count > 0;
    }

    /// <summary>Reports matching local task names and explains the combined selector.</summary>
    /// <param name="count">Number of visible results.</param>
    private void RefreshFilterCount(int count)
    {
        FilterCount.Text = $"{count} of {allTasks.Count} configured tasks · Type a name to filter, then choose a result.";
    }

    /// <summary>Refreshes preview when native selection changes.</summary>
    private void SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (updating)
            return;
        UpdatePreview();
        Dispatcher.BeginInvoke(new Action(UpdatePreview), DispatcherPriority.Background);
    }

    /// <summary>Refreshes personalized instructions when the display name changes.</summary>
    private void NameChanged(object sender, TextChangedEventArgs e) => UpdatePreview();

    /// <summary>Disables confirmation while the text does not identify a selected record.</summary>
    private void UpdatePreview()
    {
        if (updating || Preview is null || ConfirmButton is null || TaskDropdown is null || TextEntry is null || ActiveSessionHint is null)
            return;
        var task = SelectedTask();
        ConfirmButton.IsEnabled = task is not null;
        bool sameTask = task is not null && string.Equals(task.TaskName, activeTaskName, StringComparison.OrdinalIgnoreCase);
        ConfirmButton.Content = activeTaskName is null ? "Start focus session" : sameTask ? "Return to current task" : "Switch focus task…";
        ActiveSessionHint.Text = activeTaskName is null ? "" : "Current session: " + FocusTasks.Personalize(activeTaskName, TextEntry.Text);
        Preview.Text = task is null ? (allTasks.Count == 0 ? "No valid tasks. Use Edit tasks to create or repair the configuration." :
            "Choose a matching configured task, or use Show all.") :
            FocusTasks.Personalize(task.Instructions, TextEntry.Text) + $"\n\n{task.Tools.Count} configured tools.";
    }

    /// <summary>Confirms an explicitly selected record, never an unfinished search.</summary>
    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (!TaskDropdown.IsDropDownOpen && SelectedTask() is FocusTask task)
            OnTaskConfirmed?.Invoke(task, FocusTasks.ResolveDisplayName(TextEntry.Text));
    }
}
