using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Globalization;

namespace Lockdown_and_Focus;

/// <summary>Shared caret and selection presentation for application-owned text editors.</summary>
/// <remarks>Preserves native editing, IME, clipboard, keyboard focus, text content and Windows pointer preferences.</remarks>
internal static class WorkspaceTextEditors
{
    /// <summary>Applies the shared appearance when WPF editors are loaded, including dynamically created dialogs.</summary>
    internal static void Register() =>
        EventManager.RegisterClassHandler(typeof(TextBoxBase), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnLoaded));

    /// <summary>Attaches a narrowly scoped visual fallback to a notebook source editor, without intercepting its input.</summary>
    internal static void AttachMarkerCaret(TextBox source)
    {
        var cue = new MarkerCaretAdorner(source);
        AdornerLayer? layer = null;
        void Attach()
        {
            if (layer is null && AdornerLayer.GetAdornerLayer(source) is { } current)
            {
                current.Add(cue);
                layer = current;
            }
            cue.InvalidateVisual();
        }
        source.Loaded += (_, _) => Attach();
        source.Unloaded += (_, _) => { layer?.Remove(cue); layer = null; };
        source.SelectionChanged += (_, _) => cue.InvalidateVisual();
        source.TextChanged += (_, _) => cue.InvalidateVisual();
        source.GotKeyboardFocus += (_, _) => cue.InvalidateVisual();
        source.LostKeyboardFocus += (_, _) => cue.InvalidateVisual();
        source.IsVisibleChanged += (_, _) => cue.InvalidateVisual();
        source.SizeChanged += (_, _) => cue.InvalidateVisual();
        source.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => cue.InvalidateVisual()));
        if (source.IsLoaded) Attach();
    }

    /// <summary>Draws a steady insertion cue only for the exact marker-only line that can lose its native caret.</summary>
    private sealed class MarkerCaretAdorner : Adorner
    {
        private readonly TextBox source;

        internal MarkerCaretAdorner(TextBox source) : base(source)
        {
            this.source = source;
            IsHitTestVisible = false;
            Focusable = false;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            int caret = source.CaretIndex;
            if (!source.IsKeyboardFocused || !source.IsVisible || source.IsReadOnly || source.SelectionLength != 0 ||
                !NotebookLayoutMath.NeedsMarkerCaretCue(source.Text, caret))
                return;

            Rect edge = source.GetRectFromCharacterIndex(caret - 1, true);
            Rect marker = source.GetRectFromCharacterIndex(caret - 2, true);
            if (marker.IsEmpty || marker.Height <= 0) return;

            // The trailing space's geometry can collapse onto the preceding marker.
            // Measure only that missing advance rather than editing or padding Markdown.
            double x = edge.IsEmpty ? marker.X : edge.X;
            if (edge.IsEmpty || Math.Abs(x - marker.X) < 0.1)
            {
                var space = new FormattedText(" ", CultureInfo.CurrentUICulture, source.FlowDirection,
                    new Typeface(source.FontFamily, source.FontStyle, source.FontWeight, source.FontStretch),
                    source.FontSize, source.Foreground, VisualTreeHelper.GetDpi(source).PixelsPerDip);
                x = marker.X + (source.FlowDirection == FlowDirection.RightToLeft ? -1 : 1) * space.WidthIncludingTrailingWhitespace;
            }

            Rect bounds = new Rect(RenderSize);
            if (source.Template?.FindName("PART_ContentHost", source) is FrameworkElement host && host.IsVisible)
                bounds.Intersect(host.TransformToAncestor(source).TransformBounds(new Rect(host.RenderSize)));
            if (bounds.IsEmpty || marker.Bottom <= bounds.Top || marker.Top >= bounds.Bottom || x < bounds.Left || x > bounds.Right)
                return;
            var brush = source.CaretBrush ?? source.Foreground;
            drawingContext.PushClip(new RectangleGeometry(bounds));
            drawingContext.DrawRectangle(brush, null, new Rect(x, marker.Top, 1.5, marker.Height));
            drawingContext.Pop();
        }
    }

    /// <summary>Uses the effective foreground for the caret unless the editor explicitly supplies its own brush.</summary>
    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (sender is not TextBoxBase editor || !ReferenceEquals(sender, args.OriginalSource)) return;
        if (editor.ReadLocalValue(TextBoxBase.CaretBrushProperty) == DependencyProperty.UnsetValue)
            BindingOperations.SetBinding(editor, TextBoxBase.CaretBrushProperty,
                new Binding(nameof(Control.Foreground)) { RelativeSource = RelativeSource.Self, Mode = BindingMode.OneWay });
        if (editor is RichTextBox || editor is TextBox { AcceptsReturn: true })
        {
            if (editor.ReadLocalValue(TextBoxBase.IsInactiveSelectionHighlightEnabledProperty) == DependencyProperty.UnsetValue)
                editor.SetCurrentValue(TextBoxBase.IsInactiveSelectionHighlightEnabledProperty, true);
        }
    }
}
