using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Tasks;
using System.IO;
using System.Windows;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Opens the task library directly from the Configuration menu.</summary>
    private void ShowTaskLibrary_Click(object sender, RoutedEventArgs e) => ShowTaskLibrary();

    /// <summary>Opens the draft task library without starting a session, scanning files or changing task-local data.</summary>
    private void ShowTaskLibrary()
    {
        if (closing) return;
        string? original = null;
        try
        {
            if (File.Exists(configPath)) original = File.ReadAllText(configPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Status.Text = "Could not read task configuration for the task library: " + exception.Message;
            return;
        }
        string text = original ?? FocusTasks.Example;
        var parsed = FocusTasks.Parse(text);
        if (parsed.Problems.Count > 0)
        {
            WorkspaceDialog.ShowReport(this, "Task library needs a valid configuration",
                "The task library works with validated task definitions so malformed rows are never discarded or rewritten. Fix these configuration problems first:\n\n" +
                string.Join(Environment.NewLine, parsed.Problems));
            return;
        }
        TaskLibraryData library;
        try
        {
            library = focusStore.LoadTaskLibrary();
        }
        catch (Exception exception)
        {
            WorkspaceDialog.ShowReport(this, "Could not load the task library", exception.Message);
            return;
        }
        var dialog = new TaskLibraryWindow(configPath, original, parsed.Tasks.ToArray(), library, focusStore, activeTask?.TaskName)
        {
            Owner = this
        };
        WorkspaceDialog.Show(dialog, this);
        if (closing || dialog.CompletionMessage.Length == 0) return;
        ReloadTasks();
        if (activeTask is null || MainContentFrame.Content is Choose_A_Task)
            ShowSelector();
        else
            Status.Text = dialog.CompletionMessage;
    }
}
