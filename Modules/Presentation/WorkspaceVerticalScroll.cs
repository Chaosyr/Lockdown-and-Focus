using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Proportional vertical wheel scrolling for the application's own pixel-based WPF surfaces.</summary>
/// <remarks>Leaves horizontal tabs, native hosted windows, web content, editors, modifier gestures and logical scrolling alone.</remarks>
internal static class WorkspaceVerticalScroll
{
    private sealed class PendingOffset
    {
        internal double Target;
        internal bool Queued;
    }

    private static readonly ConditionalWeakTable<ScrollViewer, PendingOffset> Offsets = new();

    /// <summary>Registers a local WPF routed-event handler for workspace windows and their owned dialogs.</summary>
    internal static void Register() =>
        EventManager.RegisterClassHandler(typeof(Window), UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnWheel));

    /// <summary>Returns the visual or content parent for routed input traversal.</summary>
    private static DependencyObject? Parent(DependencyObject item) =>
        item is Visual or Visual3D ? VisualTreeHelper.GetParent(item) :
        item is FrameworkContentElement content ? content.Parent : LogicalTreeHelper.GetParent(item);

    /// <summary>Uses the innermost eligible viewer and retains fractional input across a queued burst.</summary>
    private static void OnWheel(object sender, MouseWheelEventArgs args)
    {
        if (args.Handled || args.Delta == 0 || Keyboard.Modifiers != ModifierKeys.None ||
            args.LeftButton == MouseButtonState.Pressed || args.RightButton == MouseButtonState.Pressed ||
            args.MiddleButton == MouseButtonState.Pressed) return;

        ScrollViewer? target = null;
        ListBox? list = null;
        for (var node = args.OriginalSource as DependencyObject; node is not null; node = Parent(node))
        {
            if (node is TextBoxBase or ComboBox or Slider or FlowDocumentScrollViewer or System.Windows.Interop.HwndHost)
                return;
            if (node is ScrollViewer viewer && target is null) target = viewer;
            if (node is ListBox owner && target is not null && list is null) list = owner;
            if (ReferenceEquals(node, sender)) break;
        }
        if (target is null || !target.IsEnabled || !target.IsVisible || target.Name == "TaskToolbarScroll" ||
            target.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled || target.ScrollableHeight <= 0 ||
            (target.CanContentScroll && (list is null || VirtualizingPanel.GetScrollUnit(list) != ScrollUnit.Pixel)))
            return;

        var scroll = target;
        var state = Offsets.GetValue(scroll, _ => new PendingOffset());
        double current = state.Queued ? state.Target : scroll.VerticalOffset;
        double next = ToolbarScrollMath.Offset(current, ToolbarScrollMath.VerticalDistance(args.Delta), scroll.ScrollableHeight);
        if (next == current) return;
        state.Target = next;
        args.Handled = true;
        if (state.Queued) return;
        state.Queued = true;
        scroll.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            state.Queued = false;
            if (scroll.IsLoaded && scroll.IsVisible)
                scroll.ScrollToVerticalOffset(ToolbarScrollMath.Offset(0, state.Target, scroll.ScrollableHeight));
        }));
    }
}
