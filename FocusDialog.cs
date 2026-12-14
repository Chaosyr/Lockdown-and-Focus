using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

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
        var dialog = new Window
        {
            Title = title,
            Width = 560,
            MinWidth = 320,
            MaxWidth = SystemParameters.WorkArea.Width,
            MaxHeight = SystemParameters.WorkArea.Height,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner
        };
        if (owner is not null)
            dialog.Owner = owner;

        var layout = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var accept = new Button { Content = "Yes", MinWidth = 84, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        WorkspaceIcons.SetGlyph(accept, "Check");
        var decline = new Button { Content = "No", MinWidth = 84, Padding = WorkspaceDialog.ButtonPadding, IsCancel = true, IsDefault = true };
        WorkspaceIcons.SetGlyph(decline, "Close");
        accept.Click += (_, _) => dialog.DialogResult = true;
        decline.Click += (_, _) => dialog.DialogResult = false;
        actions.Children.Add(accept);
        actions.Children.Add(decline);
        layout.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        layout.Children.Add(WorkspaceDialog.Band(WorkspaceDialog.Heading(title, "Info"), Dock.Top));
        layout.Children.Add(WorkspaceDialog.Surface(new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, FontSize = 14 }
        }));
        dialog.Content = layout;
        dialog.Loaded += (_, _) => decline.Focus();
        return WorkspaceDialog.Show(dialog, owner) == true;
    }
}
