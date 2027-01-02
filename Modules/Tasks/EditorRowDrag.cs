using Lockdown_and_Focus.Session;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Lockdown_and_Focus.Tasks;

/// <summary>Provides local, explicit row dragging without changing editable text or checkbox state.</summary>
/// <remarks>Only rows belonging to the same editor panel can be moved. The editor owns commit and cancellation.</remarks>
internal static class EditorRowDrag
{
    /// <summary>Adds a dedicated grip and accepts row drops in the upper or lower half.</summary>
    /// <param name="panel">Panel containing the editable rows.</param>
    /// <param name="row">Row to move, retaining its original controls.</param>
    /// <param name="description">Accessible grip description.</param>
    /// <param name="moved">Callback after the panel order changes.</param>
    internal static void Attach(Panel panel, DockPanel row, string description, Action moved)
    {
        const string format = "LockdownAndFocus.EditorRow";
        var grip = new TextBlock
        {
            Text = "⠿",
            FontSize = 20,
            Width = 28,
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.SizeAll,
            ToolTip = "Drag to reorder; drop above or below another row. Use the arrows for keyboard reordering."
        };
        System.Windows.Automation.AutomationProperties.SetName(grip, description);
        DockPanel.SetDock(grip, Dock.Left);
        row.Children.Insert(0, grip);
        row.Background = Brushes.Transparent;
        row.AllowDrop = true;
        Point? start = null;
        grip.MouseLeftButtonDown += (_, args) => start = args.GetPosition(grip);
        grip.MouseLeftButtonUp += (_, _) => start = null;
        grip.MouseMove += (_, args) =>
        {
            if (args.LeftButton != MouseButtonState.Pressed || start is not Point origin)
            {
                start = null;
                return;
            }
            Point current = args.GetPosition(grip);
            if (Math.Abs(current.X - origin.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(current.Y - origin.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;
            start = null;
            try
            {
                var data = new DataObject(format, row);
                DragDrop.DoDragDrop(grip, data, DragDropEffects.Move);
            }
            finally { grip.Opacity = 1; }
        };
        bool TryDestination(DragEventArgs args, out int source, out int destination)
        {
            source = -1;
            destination = -1;
            if (!args.Data.GetDataPresent(format, false) || args.Data.GetData(format, false) is not DockPanel original)
                return false;
            source = panel.Children.IndexOf(original);
            int target = panel.Children.IndexOf(row);
            return FocusCompanion.TryDropDestination(source, target, args.GetPosition(row).Y >= row.ActualHeight / 2,
                panel.Children.Count, out destination);
        }
        row.PreviewDragOver += (sender, args) =>
        {
            if (!args.Data.GetDataPresent(format, false))
                return;
            args.Effects = TryDestination(args, out _, out _) ? DragDropEffects.Move : DragDropEffects.None;
            row.Opacity = args.Effects == DragDropEffects.Move ? 0.65 : 1;
            args.Handled = true;
        };
        row.PreviewDragLeave += (_, _) => row.Opacity = 1;
        row.PreviewDrop += (_, args) =>
        {
            if (!args.Data.GetDataPresent(format, false))
                return;
            row.Opacity = 1;
            args.Effects = DragDropEffects.None;
            if (TryDestination(args, out int source, out int destination))
            {
                UIElement original = panel.Children[source];
                panel.Children.RemoveAt(source);
                panel.Children.Insert(destination, original);
                args.Effects = DragDropEffects.Move;
                moved();
            }
            args.Handled = true;
        };
    }
}
