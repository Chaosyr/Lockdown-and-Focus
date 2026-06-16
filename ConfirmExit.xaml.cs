using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class ConfirmExit : UserControl
{
    private Action _onCancel;
    public ConfirmExit(string PromptText, Action onCancel)
    {
        InitializeComponent();
        Prompt.Text = PromptText;
        _onCancel = onCancel;
    }

    public void Cancel(object sender, RoutedEventArgs e) => _onCancel?.Invoke();
    
    private void PromptInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Confirm_Click(this, new RoutedEventArgs());
        }
    }


    public void Confirm_Click(object sender, RoutedEventArgs e)
    {
        // Null check for safety
        if (PromptInput == null || Prompt == null) return;

        string input = PromptInput.Text?.Trim() ?? string.Empty;
        string target = Prompt.Text?.Trim() ?? string.Empty;

        if (string.Equals(input, target, StringComparison.OrdinalIgnoreCase))
        {
            Application.Current.Shutdown();
        }
        else
        {
            PromptInput.Background = System.Windows.Media.Brushes.Red;
            PromptInput.BorderBrush = System.Windows.Media.Brushes.Red;
        }
    }
}