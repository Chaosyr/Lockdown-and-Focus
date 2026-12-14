using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

/// <summary>Selects an existing local task with a persistent search list and independent preview.</summary>
public partial class Choose_A_Task : UserControl
{
    /// <summary>Raised only after explicit confirmation of an existing task.</summary>
    public event Action<FocusTask, string>? OnTaskConfirmed;
    private readonly List<FocusTask> allTasks;
    private readonly string? activeTaskName;
    private bool updating;

    /// <summary>Initializes the selector using its last accepted task and display name.</summary>
    public Choose_A_Task(List<FocusTask> tasks, FocusTask? current, string name, string? activeTaskName = null)
    {
        allTasks = tasks;
        this.activeTaskName = activeTaskName;
        updating = true;
        InitializeComponent();
        WorkspaceDashboard.ConfigureColumns(ConfigurationScroll, ConfigurationGrid, ConfigurationDetails);
        TextEntry.Text = FocusTasks.ResolveDisplayName(name);
        TaskList.ItemsSource = allTasks;
        TaskList.SelectedItem = FocusTasks.PreferredTask(tasks, current?.TaskName);
        ActiveSessionHint.Visibility = activeTaskName is null ? Visibility.Collapsed : Visibility.Visible;
        updating = false;
        UpdatePreview();
    }

    /// <summary>Preserves a visible selection but never substitutes a different task after filtering.</summary>
    private void SearchChanged(object sender, TextChangedEventArgs e)
    {
        if (updating || TaskList is null) return;
        var previous = TaskList.SelectedItem as FocusTask;
        updating = true;
        try
        {
            var matches = FocusTasks.FilterTasks(allTasks, TaskSearch.Text);
            TaskList.ItemsSource = matches;
            TaskList.SelectedItem = previous is not null && matches.Contains(previous) ? previous : null;
        }
        finally { updating = false; }
        UpdatePreview();
    }

    /// <summary>Enter moves to the result list; it never starts a session from the search box.</summary>
    private void Search_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter && e.Key != Key.Down) return;
        if (TaskList.Items.Count > 0)
        {
            if (TaskList.SelectedIndex < 0) TaskList.SelectedIndex = 0;
            TaskList.ScrollIntoView(TaskList.SelectedItem);
            TaskList.Focus();
        }
        e.Handled = true;
    }

    /// <summary>Clears the search without selecting an unrelated task.</summary>
    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        TaskSearch.Clear();
        TaskSearch.Focus();
    }

    private void SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();
    private void NameChanged(object sender, TextChangedEventArgs e) => UpdatePreview();

    /// <summary>Shows the selected configuration and its exact tool count; no tools are loaded or launched.</summary>
    private void UpdatePreview()
    {
        if (updating || Preview is null || TaskList is null || TextEntry is null || ConfirmHint is null) return;
        var task = TaskList.SelectedItem as FocusTask;
        bool sameTask = task is not null && string.Equals(task.TaskName, activeTaskName, StringComparison.OrdinalIgnoreCase);
        FilterCount.Text = TaskList.Items.Count == 0
            ? (allTasks.Count == 0 ? "No configured tasks. Use Edit tasks to create one." : "No matching tasks. Clear or change your search.")
            : $"{TaskList.Items.Count} of {allTasks.Count} configured tasks";
        ConfirmButton.IsEnabled = task is not null;
        ConfirmButton.Content = activeTaskName is null ? "Start focus session" : sameTask ? "Return to current task" : "Switch focus task…";
        ConfirmHint.Text = task is null ? "Choose a configured task." : sameTask ? "Resume the current session." :
            activeTaskName is null ? "Ready: " + task.TaskName : "Review before switching from your current task.";
        ActiveSessionHint.Text = activeTaskName is null ? "" : "Current session: " + FocusTasks.Personalize(activeTaskName, TextEntry.Text);
        PreviewTitle.Text = task is null ? "No task selected" : FocusTasks.Personalize(task.TaskName, TextEntry.Text);
        int websites = task?.Tools.Count(tool => tool.IsWebsite) ?? 0;
        PreviewSummary.Text = task is null ? "Select a result to see the objective and tools." :
            $"{websites} web tools · {task.Tools.Count - websites} desktop tools" + (sameTask ? " · Current session" : "");
        Preview.Text = task is null ? "No instructions to preview." : FocusTasks.Personalize(task.Instructions, TextEntry.Text);
        PreviewTools.ItemsSource = task?.Tools;
        NoTools.Visibility = task is not null && task.Tools.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Confirms only a selected record, never an unfinished search.</summary>
    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (TaskList.SelectedItem is FocusTask task && allTasks.Contains(task))
            OnTaskConfirmed?.Invoke(task, FocusTasks.ResolveDisplayName(TextEntry.Text));
    }
}
