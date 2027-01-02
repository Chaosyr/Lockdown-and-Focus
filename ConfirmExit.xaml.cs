using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>
/// Confirms an ordinary exit or session end using an explicit typed statement, with independent emergency recovery.
/// </summary>
public partial class ConfirmExit : UserControl
{
    private readonly Action confirm;
    private readonly Action cancel;
    private readonly Action? emergency;

    /// <summary>Creates a typed confirmation view.</summary>
    /// <param name="prompt">Exact statement displayed to the operator.</param>
    /// <param name="onConfirm">Ordinary confirmed action.</param>
    /// <param name="onCancel">Return to the active workspace.</param>
    /// <param name="onEmergency">Opens the separate emergency verification, or null to omit the action.</param>
    /// <param name="heading">Optional stage heading for ordinary staged exit.</param>
    /// <param name="continueLabel">Optional explicit next-stage action label.</param>
    public ConfirmExit(string prompt, Action onConfirm, Action onCancel, Action? onEmergency, string? heading = null, string? continueLabel = null)
    {
        confirm = onConfirm;
        cancel = onCancel;
        emergency = onEmergency;
        InitializeComponent();
        Prompt.Text = prompt;
        if (heading is not null) PromptHeading.Text = heading;
        if (continueLabel is not null) ConfirmButton.Content = continueLabel;
        EmergencyButton.Visibility = emergency is null ? Visibility.Collapsed : Visibility.Visible;
        Loaded += (_, _) => PromptInput.Focus();
    }

    /// <summary>Only enables normal confirmation when the statement matches.</summary>
    private void PromptChanged(object sender, TextChangedEventArgs e)
    {
        if (ConfirmButton is null || Prompt is null || Status is null)
            return;
        ConfirmButton.IsEnabled = Matches();
        Status.Text = ConfirmButton.IsEnabled ? "Statement matches." : "Enter the complete statement to enable confirmation.";
    }

    /// <summary>Checks the typed statement without requiring matching capitalization.</summary>
    /// <returns>True when the complete text matches.</returns>
    private bool Matches() => string.Equals(PromptInput.Text.Trim(), Prompt.Text.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>Confirms only a matching statement.</summary>
    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (Matches())
            confirm();
    }

    /// <summary>Cancels the prompt.</summary>
    private void Cancel_Click(object sender, RoutedEventArgs e) => cancel();

    /// <summary>Invokes independent emergency recovery.</summary>
    private void Emergency_Click(object sender, RoutedEventArgs e) => emergency?.Invoke();
}
