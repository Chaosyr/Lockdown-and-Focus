using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace Lockdown_and_Focus;

/// <summary>
/// Hosts a voluntary task workspace with reusable browser tabs and explicit desktop application launchers.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Configuration beside the executable, preserving the original file location.</summary>
    private readonly string configPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Contexts.csv");
    /// <summary>Active task tabs and their retained views.</summary>
    private readonly Dictionary<string, (UserControl View, Button Button)> tabs = new(StringComparer.Ordinal);
    /// <summary>Valid tasks from the last configuration load.</summary>
    private List<FocusTask> tasks = new();
    /// <summary>Elapsed time for the current voluntary focus session.</summary>
    private readonly Stopwatch session = new();
    /// <summary>Updates the visible session clock.</summary>
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    /// <summary>Current task, if a session is active.</summary>
    private FocusTask? activeTask;
    /// <summary>Last entered display name.</summary>
    private string activeName = "";
    /// <summary>Whether shutdown has started.</summary>
    private bool closing;

    /// <summary>Initializes the recoverable workspace without global hooks or automatic app launches.</summary>
    public MainWindow()
    {
        InitializeComponent();
        timer.Tick += (_, _) => SessionTime.Text = session.IsRunning ? $"Elapsed: {session.Elapsed:hh\\:mm\\:ss}" : "No active session";
        timer.Start();
        Closed += (_, _) =>
        {
            closing = true;
            timer.Stop();
            ClearTabs();
        };
        ReloadTasks();
        ShowSelector();
    }

    /// <summary>Loads configuration, retaining valid rows and showing errors.</summary>
    private void ReloadTasks()
    {
        try
        {
            if (!File.Exists(configPath))
            {
                tasks = FocusTasks.Parse(FocusTasks.Example).Tasks;
                Status.Text = "No Contexts.csv yet. Sample tasks are available; use Edit tasks to save your own.";
                return;
            }
            var result = FocusTasks.Parse(File.ReadAllText(configPath));
            tasks = result.Tasks;
            Status.Text = result.Problems.Count == 0 ? $"{tasks.Count} tasks available." : string.Join(" | ", result.Problems);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Status.Text = "Could not load tasks: " + exception.Message;
        }
    }

    /// <summary>Displays the task selector without disposing the current session's tabs.</summary>
    private void ShowSelector()
    {
        var selector = new Choose_A_Task(tasks, activeTask, activeName);
        selector.OnTaskConfirmed += StartSession;
        MainContentFrame.Content = selector;
    }

    /// <summary>Starts a selected task only after explicit confirmation.</summary>
    /// <param name="task">Selected task.</param>
    /// <param name="name">Operator display name.</param>
    private void StartSession(FocusTask task, string name)
    {
        if (activeTask is not null && activeTask != task &&
            MessageBox.Show(this, "Switch tasks and close the current embedded browser tabs? External applications will remain open.",
                "Switch focus task", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        if (activeTask != task)
        {
            ClearTabs();
            activeTask = task;
            session.Restart();
            foreach (FocusTool tool in task.Tools)
            {
                var button = new Button { Content = tool.Name, Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 6, 0), ToolTip = tool.Target };
                string key = Guid.NewGuid().ToString("N");
                button.Click += (_, _) => OpenTool(key, tool, button);
                WhitelistIcons.Children.Add(button);
            }
        }
        activeName = name;
        InstructionsTitle.Text = "Your task: " + Personalize(task.TaskName);
        InstructionsTextBlock.Text = Personalize(task.Instructions);
        MainContentFrame.Content = new TextBlock
        {
            Text = task.Tools.Count == 0 ? "No tools are needed. Your task is ready." : "Choose a tool from the workspace bar.",
            TextWrapping = TextWrapping.Wrap, FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Status.Text = "Focus session active. Windows shortcuts and normal exit remain available.";
    }

    /// <summary>Expands the original display-name placeholder.</summary>
    /// <param name="text">Task text.</param>
    /// <returns>Personalized instructions.</returns>
    private string Personalize(string text) => text.Replace("%PreficedToBeCalled%", string.IsNullOrWhiteSpace(activeName) ? "there" : activeName);

    /// <summary>Opens a configured tool, retaining an existing browser view when possible.</summary>
    /// <param name="key">Unique tab identity.</param>
    /// <param name="tool">Configured target.</param>
    /// <param name="button">Owning toolbar button.</param>
    private void OpenTool(string key, FocusTool tool, Button button)
    {
        if (!tabs.TryGetValue(key, out var entry))
        {
            UserControl view = tool.IsWebsite ? new Browser(this, tool.Target, tool.Name) : new Apps(tool.Target, tool.Name);
            entry = (view, button);
            tabs.Add(key, entry);
        }
        MainContentFrame.Content = entry.View;
    }

    /// <summary>Creates a new embedded view for a browser-requested window without losing its opener context.</summary>
    /// <param name="request">WebView2 popup request.</param>
    internal async Task OpenPopup(CoreWebView2NewWindowRequestedEventArgs request)
    {
        if (closing || activeTask is null)
        {
            request.Handled = true;
            return;
        }
        if (!request.IsUserInitiated || tabs.Count >= 32 || (request.Uri != "about:blank" && !FocusTasks.TryWebUri(request.Uri, out _)))
        {
            request.Handled = true;
            Status.Text = "A non-user-initiated, unsupported, or excessive popup was declined. Open the page externally if needed.";
            return;
        }
        var popup = new Browser(this, null, "New tab");
        string key = Guid.NewGuid().ToString("N");
        var button = new Button { Content = "New tab", Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 6, 0) };
        button.Click += (_, _) => MainContentFrame.Content = popup;
        tabs.Add(key, (popup, button));
        WhitelistIcons.Children.Add(button);
        MainContentFrame.Content = popup;
        try
        {
            await popup.Ready.WaitAsync(TimeSpan.FromSeconds(30));
            if (closing || !tabs.ContainsKey(key))
                return;
            request.NewWindow = popup.Browse.CoreWebView2;
            popup.Browse.CoreWebView2.DocumentTitleChanged += (_, _) =>
            {
                button.Content = popup.Browse.CoreWebView2.DocumentTitle;
                button.MaxWidth = 240;
            };
        }
        catch (Exception exception)
        {
            if (tabs.Remove(key))
            {
                if (ReferenceEquals(MainContentFrame.Content, popup))
                    MainContentFrame.Content = null;
                WhitelistIcons.Children.Remove(button);
                popup.Dispose();
            }
            Status.Text = "Could not open the embedded tab: " + exception.Message;
        }
        finally
        {
            request.Handled = true;
        }
    }

    /// <summary>Closes cached views, including WebView2 resources, without terminating other programs.</summary>
    private void ClearTabs()
    {
        MainContentFrame.Content = null;
        foreach (var entry in tabs.Values)
            if (entry.View is IDisposable disposable)
                disposable.Dispose();
        tabs.Clear();
        WhitelistIcons.Children.Clear();
    }

    /// <summary>Returns to task selection.</summary>
    private void SwitchUser_Click(object sender, RoutedEventArgs e) => ShowSelector();

    /// <summary>Reloads the local file without modifying an active session.</summary>
    private void ReloadTasks_Click(object sender, RoutedEventArgs e)
    {
        ReloadTasks();
        ShowSelector();
    }

    /// <summary>Opens the in-app task file editor with validation before saving.</summary>
    private void EditTasks_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string text = File.Exists(configPath) ? File.ReadAllText(configPath) : FocusTasks.Example;
            var editor = new TaskConfigurationWindow(configPath, text) { Owner = this };
            if (editor.ShowDialog() == true)
            {
                ReloadTasks();
                ShowSelector();
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Status.Text = "Could not open configuration: " + exception.Message;
        }
    }

    /// <summary>Closes the selected view, allowing configured tools to be opened again.</summary>
    private void CloseTab_Click(object sender, RoutedEventArgs e)
    {
        var match = tabs.FirstOrDefault(pair => ReferenceEquals(pair.Value.View, MainContentFrame.Content));
        if (match.Key is null)
            return;
        MainContentFrame.Content = null;
        if (match.Value.View is IDisposable disposable)
            disposable.Dispose();
        tabs.Remove(match.Key);
        // Configured tool buttons can reopen their view; popup buttons belong only to the closed tab.
        if (match.Value.View is Browser browser && browser.IsPopup)
            WhitelistIcons.Children.Remove(match.Value.Button);
        ShowSelector();
    }

    /// <summary>Ends a focus session without requiring a completion claim.</summary>
    private void EndSession_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null)
            return;
        var result = MessageBox.Show(this, $"End '{activeTask.TaskName}' after {session.Elapsed:hh\\:mm\\:ss}?\n\nYou may end a session even if the task is unfinished.",
            "End focus session", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes)
            return;
        session.Reset();
        activeTask = null;
        ClearTabs();
        InstructionsTitle.Text = "Choose a task";
        InstructionsTextBlock.Text = "Select a task to begin.";
        Status.Text = "Session ended. External applications remain available.";
        ShowSelector();
    }

    /// <summary>Maximizes or restores the workspace using normal Windows window controls.</summary>
    private void FocusView_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    /// <summary>Closes the workspace normally, regardless of task status.</summary>
    private void Exit_Click(object sender, RoutedEventArgs e) => Close();
}
