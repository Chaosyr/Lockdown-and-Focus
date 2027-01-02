using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Handles horizontal wheel gestures received by the workspace over its own resource toolbar.</summary>
/// <remarks>No global mouse hook, foreign window interception, tab navigation or configuration writes.</remarks>
internal sealed class ToolbarHorizontalScroll : IDisposable
{
    /// <summary>Windows horizontal mouse-wheel message, also emitted by many precision touchpads.</summary>
    private const int MouseHorizontalWheel = 0x020E;
    /// <summary>Native mouse-button flags and Control modifier; leave drags and zoom gestures alone.</summary>
    private const long ExcludedWheelFlags = 0x007B;
    /// <summary>Own workspace window.</summary>
    private readonly Window owner;
    /// <summary>Resource-only scrolling surface.</summary>
    private readonly ScrollViewer scroll;
    /// <summary>Own window message source, registered once after HWND creation.</summary>
    private HwndSource? source;
    /// <summary>Coalesced destination for a burst of high-resolution wheel messages.</summary>
    private double? destination;
    /// <summary>Pending offset application on the UI dispatcher.</summary>
    private DispatcherOperation? pending;
    /// <summary>Whether this local input handler has been removed.</summary>
    private bool disposed;

    /// <summary>Connects local input handlers; the native hook is limited to this WPF window.</summary>
    internal ToolbarHorizontalScroll(Window owner, ScrollViewer scroll)
    {
        this.owner = owner;
        this.scroll = scroll;
        owner.SourceInitialized += SourceInitialized;
        scroll.PreviewMouseWheel += MouseWheel;
        if (PresentationSource.FromVisual(owner) is HwndSource existing)
            Attach(existing);
    }

    /// <summary>Registers the hook when the workspace HWND becomes available.</summary>
    private void SourceInitialized(object? sender, EventArgs e)
    {
        if (PresentationSource.FromVisual(owner) is HwndSource current)
            Attach(current);
    }

    /// <summary>Installs exactly one local message handler.</summary>
    private void Attach(HwndSource current)
    {
        if (disposed || source is not null)
            return;
        source = current;
        source.AddHook(WindowMessage);
    }

    /// <summary>Handles horizontal wheel messages only when their screen point lies within the resource strip.</summary>
    private IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (handled || disposed || message != MouseHorizontalWheel || !CanScroll() ||
            (wParam.ToInt64() & ExcludedWheelFlags) != 0 || Keyboard.Modifiers.HasFlag(ModifierKeys.Alt) ||
            Keyboard.Modifiers.HasFlag(ModifierKeys.Windows))
            return IntPtr.Zero;
        long coordinates = lParam.ToInt64();
        Point point = scroll.PointFromScreen(new Point(ToolbarScrollMath.LowWord(coordinates), ToolbarScrollMath.HighWord(coordinates)));
        if (point.X < 0 || point.Y < 0 || point.X >= scroll.ActualWidth || point.Y >= scroll.ActualHeight)
            return IntPtr.Zero;
        handled = QueueDelta(ToolbarScrollMath.HighWord(wParam.ToInt64()));
        return IntPtr.Zero;
    }

    /// <summary>Provides ordinary or Shift-modified vertical-wheel scrolling over the horizontal-only tab strip.</summary>
    private void MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled || !CanScroll() || (Keyboard.Modifiers & ~ModifierKeys.Shift) != ModifierKeys.None ||
            e.LeftButton == MouseButtonState.Pressed || e.RightButton == MouseButtonState.Pressed ||
            e.MiddleButton == MouseButtonState.Pressed)
            return;
        e.Handled = QueueDelta(-e.Delta);
    }

    /// <summary>Checks only the local, visible, enabled and overflowing scroll surface.</summary>
    private bool CanScroll() => !disposed && scroll.IsVisible && scroll.IsEnabled &&
        scroll.ScrollableWidth > 0 && PresentationSource.FromVisual(scroll) is HwndSource;

    /// <summary>Accumulates successive fractional wheel movements before applying an offset, without losing small deltas.</summary>
    private bool QueueDelta(int delta)
    {
        if (delta == 0)
            return false;
        double current = destination ?? scroll.HorizontalOffset;
        double next = ToolbarScrollMath.Offset(current, ToolbarScrollMath.Distance(delta), scroll.ScrollableWidth);
        if (next == current)
            return false;
        destination = next;
        if (pending is null)
            pending = scroll.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(ApplyOffset));
        return true;
    }

    /// <summary>Applies the latest bounded offset without selecting or reordering a tab.</summary>
    private void ApplyOffset()
    {
        pending = null;
        double? offset = destination;
        destination = null;
        if (offset.HasValue && CanScroll())
            scroll.ScrollToHorizontalOffset(ToolbarScrollMath.Offset(0, offset.Value, scroll.ScrollableWidth));
    }

    /// <summary>Removes local handlers and cancels pending scroll work during workspace shutdown.</summary>
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        owner.SourceInitialized -= SourceInitialized;
        scroll.PreviewMouseWheel -= MouseWheel;
        pending?.Abort();
        pending = null;
        destination = null;
        if (source is not null && !source.IsDisposed)
            source.RemoveHook(WindowMessage);
        source = null;
    }
}
