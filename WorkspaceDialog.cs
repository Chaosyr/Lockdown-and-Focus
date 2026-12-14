using System.Windows;

namespace Lockdown_and_Focus;

/// <summary>Provides consistent modal ownership and bounds for workspace dialogs.</summary>
internal static class WorkspaceDialog
{
    /// <summary>Centers a dialog on its existing owner and limits its size to the available work area.</summary>
    /// <param name="dialog">Window to display.</param>
    /// <param name="owner">Existing owner, if available.</param>
    /// <returns>Modal result.</returns>
    internal static bool? Show(Window dialog, Window? owner)
    {
        if (owner is not null)
            dialog.Owner = owner;
        dialog.ShowInTaskbar = false;
        dialog.WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        double width = SystemParameters.WorkArea.Width;
        double height = SystemParameters.WorkArea.Height;
        if (owner is not null && owner.ActualWidth > 0 && owner.ActualHeight > 0)
        {
            width = Math.Min(width, owner.ActualWidth);
            height = Math.Min(height, owner.ActualHeight);
        }
        width = Math.Max(1, width - 24);
        height = Math.Max(1, height - 24);
        dialog.MinWidth = Math.Min(dialog.MinWidth, width);
        dialog.MinHeight = Math.Min(dialog.MinHeight, height);
        dialog.MaxWidth = Math.Min(dialog.MaxWidth, width);
        dialog.MaxHeight = Math.Min(dialog.MaxHeight, height);
        return dialog.ShowDialog();
    }
}
