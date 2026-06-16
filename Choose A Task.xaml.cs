using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;

namespace Lockdown_and_Focus;

public partial class Choose_A_Task : UserControl
{
    public MainWindow.FocusTask SelectedTask { get; set; }
    public string SelectedName { get; set; }
    
    public Choose_A_Task(List<MainWindow.FocusTask> tasks)
    {
        InitializeComponent();
        TaskDropdown.ItemsSource = tasks;
        this.Loaded += UserControl_Loaded;
    }

    public event Action<MainWindow.FocusTask, string> OnTaskConfirmed;

    public void Confirm_Click(object sender, RoutedEventArgs e)
    {
        SelectedTask = (MainWindow.FocusTask)TaskDropdown.SelectedItem;
        SelectedName = TextEntry.Text;
    
        // Notify the MainWindow
        OnTaskConfirmed?.Invoke(SelectedTask, SelectedName);
    }

    private readonly string[] _exitTemplates = new[]
    {
        "I, {0}, confirm that I have completed the given task; {1}, as well as I am able, and confirm that I am ready to exit."
    };

    public void Exit(object sender, RoutedEventArgs e)
    {
        // Reach back to MainWindow for the sticky data
        var main = (MainWindow)Window.GetWindow(this);
        string name = main.CurrentStickyName ?? "Someone";
        string task = main.CurrentStickyTask?.TaskName ?? "General Session";

        TITLE.Text = "Exit Verification";
        MainConfigStack.Visibility = Visibility.Collapsed;

        Random rand = new Random();
        string template = _exitTemplates[rand.Next(_exitTemplates.Length)];
        string finalPrompt = string.Format(template, name, task);

        Exiter.Content = new ConfirmExit(finalPrompt, () => {
            MainConfigStack.Visibility = Visibility.Visible;
            Exiter.Content = null;
            TITLE.Text = "Configurations";
        });
    }

    // Ensure the dropdown and text box reflect the sticky data when loaded
    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        var main = (MainWindow)Window.GetWindow(this);
        if (!string.IsNullOrEmpty(main.CurrentStickyName))
        {
            TextEntry.Text = main.CurrentStickyName;
        }
        if (main.CurrentStickyTask != null)
        {
            TaskDropdown.SelectedItem = main.CurrentStickyTask;
        }
    }
}