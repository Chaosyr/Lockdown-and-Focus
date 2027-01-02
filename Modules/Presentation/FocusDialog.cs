using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus.Presentation;

/// <summary>
/// Provides an application-themed confirmation dialog rather than a native message box that follows the desktop theme.
/// </summary>
internal static class FocusDialog
{
    /// <summary>
    /// Shows an owned confirmation using the shared WPF theme. Closing the window or pressing Escape declines the action.
    /// </summary>
    /// <param name="owner">Owning workspace or dialog, if available.</param>
    /// <param name="message">Full explanation of the proposed action.</param>
    /// <param name="title">Dialog title.</param>
    /// <returns>True only when the operator explicitly selects Yes.</returns>
    internal static bool Confirm(Window? owner, string message, string title)
    {
        double usableWidth = Math.Max(1, SystemParameters.WorkArea.Width);
        var dialog = new Window
        {
            Title = title,
            Width = Math.Min(560, usableWidth),
            MinWidth = Math.Min(320, usableWidth),
            MaxWidth = usableWidth,
            MaxHeight = SystemParameters.WorkArea.Height,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner
        };
        System.Windows.Automation.AutomationProperties.SetHelpText(dialog, "Confirmation dialog. Yes confirms the action described in the message; No, Escape or closing declines without changes.");
        if (owner is not null)
            dialog.Owner = owner;

        var layout = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var actions = WorkspaceDialog.Actions();
        var accept = new Button { Content = "Yes", MinWidth = 84, TabIndex = 0, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        System.Windows.Automation.AutomationProperties.SetName(accept, "Yes, confirm " + title);
        System.Windows.Automation.AutomationProperties.SetHelpText(accept, "Confirms the action described in the confirmation message. This closes the dialog and applies the requested action.");
        WorkspaceIcons.SetGlyph(accept, "Check");
        var decline = new Button { Content = "No", MinWidth = 84, TabIndex = 1, Padding = WorkspaceDialog.ButtonPadding, IsCancel = true, IsDefault = true };
        System.Windows.Automation.AutomationProperties.SetName(decline, "No, cancel " + title);
        System.Windows.Automation.AutomationProperties.SetHelpText(decline, "Declines the confirmation without changing anything. Escape or closing the dialog also declines; No remains the default button.");
        WorkspaceIcons.SetGlyph(decline, "Close");
        accept.Click += (_, _) => dialog.DialogResult = true;
        decline.Click += (_, _) => dialog.DialogResult = false;
        actions.Children.Add(accept);
        actions.Children.Add(decline);
        layout.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        layout.Children.Add(WorkspaceDialog.Band(WorkspaceDialog.Heading(title, "Info"), Dock.Top));
        var messageView = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, FontSize = 14 };
        System.Windows.Automation.AutomationProperties.SetName(messageView, "Confirmation details");
        System.Windows.Automation.AutomationProperties.SetHelpText(messageView, "Full explanation of the proposed action. Choose No or press Escape to decline without changes.");
        var messageScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = messageView
        };
        System.Windows.Automation.AutomationProperties.SetName(messageScroll, "Confirmation message scroll area");
        System.Windows.Automation.AutomationProperties.SetHelpText(messageScroll, "Scrollable confirmation explanation. Use arrow keys or page keys when the message exceeds the visible area.");
        layout.Children.Add(WorkspaceDialog.Surface(messageScroll));
        dialog.Content = layout;
        dialog.Loaded += (_, _) => decline.Focus();
        return WorkspaceDialog.Show(dialog, owner) == true;
    }
}
