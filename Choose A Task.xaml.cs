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

    /// <summary>Initializes the responsive task selector.</summary>
    /// <param name="tasks">Valid task records.</param>
    /// <param name="current">Previously selected task.</param>
    /// <param name="name">Last display name.</param>
    public Choose_A_Task(List<FocusTask> tasks, FocusTask? current, string name)
    {
        InitializeComponent();
        TextEntry.Text = name;
        TaskDropdown.ItemsSource = tasks;
        TaskDropdown.SelectedItem = tasks.FirstOrDefault(task => task.TaskName == current?.TaskName) ?? tasks.FirstOrDefault();
        UpdatePreview();
    }

    /// <summary>Refreshes the task preview when selection changes.</summary>
    private void SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();

    /// <summary>Refreshes personalized instructions when the operator edits their display name.</summary>
    private void NameChanged(object sender, TextChangedEventArgs e) => UpdatePreview();

    /// <summary>Shows instructions and disables confirmation when no task is available.</summary>
    private void UpdatePreview()
    {
        if (Preview is null || ConfirmButton is null || TaskDropdown is null || TextEntry is null)
            return;
        var task = TaskDropdown.SelectedItem as FocusTask;
        ConfirmButton.IsEnabled = task is not null;
        Preview.Text = task is null ? "No valid tasks. Use Edit tasks to create or repair the configuration." :
            task.Instructions.Replace("%PreficedToBeCalled%", string.IsNullOrWhiteSpace(TextEntry.Text) ? "there" : TextEntry.Text.Trim()) + $"\n\n{task.Tools.Count} configured tools.";
    }

    /// <summary>Starts the selected task, if any.</summary>
    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (TaskDropdown.SelectedItem is FocusTask task)
            OnTaskConfirmed?.Invoke(task, TextEntry.Text.Trim());
    }
}
