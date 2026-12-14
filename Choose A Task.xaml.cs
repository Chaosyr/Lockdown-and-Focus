using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>
/// Selects a valid task and optional display name.
/// </summary>
public partial class Choose_A_Task : UserControl
{
    /// <summary>Raised after explicit selection of a valid task.</summary>
    public event Action<FocusTask, string>? OnTaskConfirmed;
    /// <summary>All currently valid tasks, independent of the filtered selector.</summary>
    private readonly List<FocusTask> allTasks;
    /// <summary>Name of the running task, distinct from the remembered startup preference.</summary>
    private readonly string? activeTaskName;

    /// <summary>Initializes the responsive task selector.</summary>
    /// <param name="tasks">Valid task records.</param>
    /// <param name="current">Previously selected task.</param>
    /// <param name="name">Last display name.</param>
    /// <param name="activeTaskName">Current running task name, or null before a session begins.</param>
    public Choose_A_Task(List<FocusTask> tasks, FocusTask? current, string name, string? activeTaskName = null)
    {
        allTasks = tasks;
        this.activeTaskName = activeTaskName;
        InitializeComponent();
        ActiveSessionHint.Visibility = activeTaskName is null ? Visibility.Collapsed : Visibility.Visible;
        ActiveSessionHint.Text = activeTaskName is null ? "" : "Current session: " + FocusTasks.Personalize(activeTaskName, name);
        TextEntry.Text = FocusTasks.ResolveDisplayName(name);
        TaskDropdown.ItemsSource = tasks;
        TaskDropdown.SelectedItem = FocusTasks.PreferredTask(tasks, current?.TaskName);
        UpdatePreview();
        RefreshFilterCount();
    }

    /// <summary>Clears the optional name filter without selecting a replacement task.</summary>
    private void ClearFilter_Click(object sender, RoutedEventArgs e) => TaskFilter.Clear();

    /// <summary>Reports the number of matching configured task names.</summary>
    private void RefreshFilterCount()
    {
        if (FilterCount is null || TaskFilter is null || ClearFilterButton is null || TaskSearch is null)
            return;
        int count = FocusTasks.FilterTasks(allTasks, TaskFilter.Text).Length;
        FilterCount.Text = $"{count} of {allTasks.Count} configured tasks";
        TaskSearch.Header = string.IsNullOrWhiteSpace(TaskFilter.Text) ? "Filter configured tasks (optional)" : $"Filter configured tasks ({count} of {allTasks.Count})";
        ClearFilterButton.IsEnabled = TaskFilter.Text.Length > 0;
    }

    /// <summary>Filters the task selector without silently selecting a different task.</summary>
    private void TaskFilterChanged(object sender, TextChangedEventArgs e)
    {
        if (TaskDropdown is null || TaskFilter is null)
            return;
        var selected = TaskDropdown.SelectedItem as FocusTask;
        var filtered = FocusTasks.FilterTasks(allTasks, TaskFilter.Text);
        TaskDropdown.ItemsSource = filtered;
        TaskDropdown.SelectedItem = selected is not null && filtered.Contains(selected) ? selected : null;
        UpdatePreview();
        RefreshFilterCount();
    }

    /// <summary>Refreshes the task preview when selection changes.</summary>
    private void SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();

    /// <summary>Refreshes personalized instructions when the operator edits their display name.</summary>
    private void NameChanged(object sender, TextChangedEventArgs e) => UpdatePreview();

    /// <summary>Shows instructions and disables confirmation when no task is available.</summary>
    private void UpdatePreview()
    {
        if (Preview is null || ConfirmButton is null || TaskDropdown is null || TextEntry is null || ActiveSessionHint is null)
            return;
        var task = TaskDropdown.SelectedItem as FocusTask;
        ConfirmButton.IsEnabled = task is not null;
        bool sameTask = task is not null && string.Equals(task.TaskName, activeTaskName, StringComparison.OrdinalIgnoreCase);
        ConfirmButton.Content = activeTaskName is null ? "Start focus session" : sameTask ? "Return to current task" : "Switch focus task…";
        ActiveSessionHint.Text = activeTaskName is null ? "" : "Current session: " + FocusTasks.Personalize(activeTaskName, TextEntry.Text);
        Preview.Text = task is null ? (allTasks.Count == 0 ? "No valid tasks. Use Edit tasks to create or repair the configuration." :
            "Select a matching task, or clear the search to see all tasks.") :
            FocusTasks.Personalize(task.Instructions, TextEntry.Text) + $"\n\n{task.Tools.Count} configured tools.";
    }

    /// <summary>Starts the selected task, if any.</summary>
    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (TaskDropdown.SelectedItem is FocusTask task)
            OnTaskConfirmed?.Invoke(task, FocusTasks.ResolveDisplayName(TextEntry.Text));
    }
}
