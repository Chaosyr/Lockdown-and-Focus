using Lockdown_and_Focus.Session;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Reorders only the existing resource buttons and separators in a session toolbar.</summary>
/// <remarks>Never navigates, reloads a view, modifies task configuration or accepts foreign drag data.</remarks>
internal sealed class ToolbarTabOrder
{
    /// <summary>Private drag format, validated against the current local operation token.</summary>
    private const string Format = "LockdownAndFocus.ToolbarTab";
    /// <summary>Panel containing alternating tool buttons and separators.</summary>
    private readonly StackPanel panel;
    /// <summary>Existing horizontal scroll host.</summary>
    private readonly ScrollViewer scroll;
    /// <summary>Called after a successful move.</summary>
    private readonly Action moved;
    /// <summary>Only the button being dragged by this toolbar.</summary>
    private Button? active;
    /// <summary>Unique token for the current local drag.</summary>
    private string? token;
    /// <summary>Optional insertion indicator.</summary>
    private InsertionMarker? marker;
    /// <summary>Layer containing the indicator.</summary>
    private AdornerLayer? layer;

    /// <summary>Connects local drag/drop handling to the existing toolbar.</summary>
    /// <param name="panel">Resource-only panel, excluding built-in tabs.</param>
    /// <param name="scroll">Horizontal scroll host.</param>
    /// <param name="moved">Callback to synchronize resource shortcuts.</param>
    internal ToolbarTabOrder(StackPanel panel, ScrollViewer scroll, Action moved)
    {
        this.panel = panel;
        this.scroll = scroll;
        this.moved = moved;
        panel.AllowDrop = true;
        panel.Background ??= Brushes.Transparent;
        panel.PreviewDragOver += DragOver;
        panel.PreviewDrop += Drop;
        panel.PreviewDragLeave += (_, _) => ClearMarker();
    }

    /// <summary>Enables mouse dragging and focused keyboard reordering on a resource button.</summary>
    /// <param name="button">Configured or temporary tool button.</param>
    internal void Attach(Button button)
    {
        System.Windows.Automation.AutomationProperties.SetHelpText(button,
            "Drag to reorder this session's tools, or focus the tab and press Ctrl+Shift+Left or Right.");
        Point? start = null;
        button.PreviewMouseLeftButtonDown += (_, args) => start = args.GetPosition(scroll);
        button.PreviewMouseLeftButtonUp += (_, _) => start = null;
        button.LostMouseCapture += (_, _) => start = null;
        button.PreviewMouseMove += (_, args) =>
        {
            if (args.LeftButton != MouseButtonState.Pressed || start is not Point origin)
            {
                start = null;
                return;
            }
            Point current = args.GetPosition(scroll);
            if (Math.Abs(current.X - origin.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(current.Y - origin.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;
            start = null;
            if (active is not null || VisibleButtons().Length < 2 || !panel.Children.Contains(button))
                return;
            // Cancel the native button press before starting the drag, so a drop is not a Click.
            args.Handled = true;
            button.ReleaseMouseCapture();
            active = button;
            token = Guid.NewGuid().ToString("N");
            try
            {
                var data = new DataObject();
                data.SetData(Format, token, false);
                DragDrop.DoDragDrop(button, data, DragDropEffects.Move);
            }
            catch (Exception exception) when (exception is InvalidOperationException or System.Runtime.InteropServices.COMException)
            {
                Debug.WriteLine("Toolbar drag unavailable: " + exception.Message);
            }
            finally
            {
                ClearMarker();
                active = null;
                token = null;
            }
        };
        button.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.Modifiers != (ModifierKeys.Control | ModifierKeys.Shift) ||
                args.Key is not (Key.Left or Key.Right))
                return;
            args.Handled = true;
            Button[] visible = VisibleButtons();
            int source = Array.IndexOf(visible, button);
            if (FocusCompanion.TryStepDestination(source, args.Key == Key.Left ? -1 : 1, visible.Length, out int destination) &&
                Move(button, Array.IndexOf(Buttons(), visible[destination])))
            {
                button.Focus();
                button.BringIntoView();
            }
        };
    }

    /// <summary>Returns only resource buttons, not their visual separators.</summary>
    private Button[] Buttons() => panel.Children.OfType<Button>().ToArray();

    /// <summary>Returns the resource buttons that occupy actual toolbar space.</summary>
    private Button[] VisibleButtons() => Buttons().Where(button => button.Visibility == Visibility.Visible).ToArray();

    /// <summary>Converts a pointer location into an insertion index and marker coordinate.</summary>
    /// <param name="args">Current local drag event.</param>
    /// <param name="destination">Final button index.</param>
    /// <param name="position">Horizontal indicator position in the panel.</param>
    /// <returns>True only for a valid move within this toolbar.</returns>
    private bool TryDestination(DragEventArgs args, out int destination, out double position)
    {
        destination = -1;
        position = 0;
        if (active is null || token is null || !args.Data.GetDataPresent(Format, false) ||
            args.Data.GetData(Format, false) is not string supplied || supplied != token)
            return false;
        Button[] buttons = Buttons();
        Button[] visible = VisibleButtons();
        int source = Array.IndexOf(buttons, active);
        if (source < 0 || visible.Length < 2 || !visible.Contains(active))
            return false;
        double x = args.GetPosition(panel).X;
        int target = visible.Length - 1;
        for (int index = 0; index < visible.Length - 1; index++)
        {
            double right = visible[index].TranslatePoint(new Point(visible[index].ActualWidth, 0), panel).X;
            double next = visible[index + 1].TranslatePoint(new Point(0, 0), panel).X;
            if (x <= (right + next) / 2)
            {
                target = index;
                break;
            }
        }
        Button other = visible[target];
        double left = other.TranslatePoint(new Point(0, 0), panel).X;
        bool after = x >= left + other.ActualWidth / 2;
        position = after ? left + other.ActualWidth : left;
        return FocusCompanion.TryDropDestination(source, Array.IndexOf(buttons, other), after, buttons.Length, out destination);
    }

    /// <summary>Shows the prospective insertion position and permits horizontal edge scrolling during a local drag.</summary>
    private void DragOver(object sender, DragEventArgs args)
    {
        if (active is null)
            return;
        args.Handled = true;
        double x = args.GetPosition(scroll).X;
        if (scroll.ScrollableWidth > 0)
        {
            if (x < 24)
                scroll.ScrollToHorizontalOffset(Math.Max(0, scroll.HorizontalOffset - 24));
            else if (x > scroll.ViewportWidth - 24)
                scroll.ScrollToHorizontalOffset(Math.Min(scroll.ScrollableWidth, scroll.HorizontalOffset + 24));
        }
        if (TryDestination(args, out _, out double position))
        {
            args.Effects = DragDropEffects.Move;
            ShowMarker(position);
        }
        else
        {
            args.Effects = DragDropEffects.None;
            ClearMarker();
        }
    }

    /// <summary>Applies a valid local drop without dispatching a tool click.</summary>
    private void Drop(object sender, DragEventArgs args)
    {
        if (active is null)
            return;
        args.Handled = true;
        args.Effects = DragDropEffects.None;
        ClearMarker();
        if (TryDestination(args, out int destination, out _) && Move(active, destination))
            args.Effects = DragDropEffects.Move;
    }

    /// <summary>Moves the existing button/separator pair, keeping its identity, event handlers and selected state.</summary>
    /// <param name="button">Existing resource button.</param>
    /// <param name="destination">Final button index after removal.</param>
    /// <returns>True when the pair moved.</returns>
    internal bool Move(Button button, int destination)
    {
        Button[] buttons = Buttons();
        int source = Array.IndexOf(buttons, button);
        int index = panel.Children.IndexOf(button);
        if (source < 0 || destination < 0 || destination >= buttons.Length || source == destination ||
            index < 0 || index + 1 >= panel.Children.Count || panel.Children[index + 1] is not Border separator)
            return false;
        // Validate the alternating layout before changing anything.
        if (panel.Children.Count != buttons.Length * 2 ||
            buttons.Where((item, i) => !ReferenceEquals(panel.Children[i * 2], item) || panel.Children[i * 2 + 1] is not Border).Any())
            return false;
        panel.Children.RemoveAt(index + 1);
        panel.Children.RemoveAt(index);
        panel.Children.Insert(destination * 2, button);
        panel.Children.Insert(destination * 2 + 1, separator);
        moved();
        return true;
    }

    /// <summary>Displays a palette-aware, noninteractive insertion line above the toolbar.</summary>
    private void ShowMarker(double position)
    {
        if (marker is null)
        {
            layer = AdornerLayer.GetAdornerLayer(panel);
            if (layer is null)
                return;
            marker = new InsertionMarker(panel);
            layer.Add(marker);
        }
        marker.Position = position;
        marker.InvalidateVisual();
    }

    /// <summary>Removes transient feedback on leaving, cancelling or dropping.</summary>
    private void ClearMarker()
    {
        if (marker is not null)
            layer?.Remove(marker);
        marker = null;
        layer = null;
    }

    /// <summary>Visual insertion line that does not alter the layout or intercept input.</summary>
    private sealed class InsertionMarker : Adorner
    {
        /// <summary>Horizontal position of the proposed insertion.</summary>
        internal double Position { get; set; }

        /// <summary>Creates a noninteractive marker for the resource panel.</summary>
        internal InsertionMarker(UIElement target) : base(target) => IsHitTestVisible = false;

        /// <summary>Draws the marker using the current workspace accent or high-contrast brush.</summary>
        protected override void OnRender(DrawingContext context)
        {
            Brush brush = SystemParameters.HighContrast ? SystemColors.HighlightBrush :
                (AdornedElement as FrameworkElement)?.TryFindResource("WorkspaceConfigurationBrush") as Brush ?? SystemColors.HighlightBrush;
            double x = Math.Clamp(Position, 1, Math.Max(1, AdornedElement.RenderSize.Width - 1));
            context.DrawLine(new Pen(brush, 2), new Point(x, 2), new Point(x, Math.Max(2, AdornedElement.RenderSize.Height - 2)));
        }
    }
}
