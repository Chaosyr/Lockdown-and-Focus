using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Lockdown_and_Focus.Notebook;

/// <summary>Non-interactive spelling decoration on verified rendered text, never on generated Markdown controls.</summary>
internal sealed class FormattedSpellingAdorner : Adorner
{
    private readonly RichTextBox rich;
    private (TextPointer Start, TextPointer End)[] ranges = Array.Empty<(TextPointer, TextPointer)>();

    internal FormattedSpellingAdorner(RichTextBox rich) : base(rich)
    {
        this.rich = rich;
        IsHitTestVisible = false;
        Focusable = false;
    }

    internal void SetRanges((TextPointer Start, TextPointer End)[] value)
    {
        ranges = value;
        InvalidateVisual();
    }

    /// <summary>Clips decorations to the actual content host, excluding scrollbars.</summary>
    internal static Rect Viewport(RichTextBox rich)
    {
        Rect bounds = new Rect(rich.RenderSize);
        if (rich.Template?.FindName("PART_ContentHost", rich) is ScrollViewer scroll)
        {
            var viewport = new Rect(new Size(Math.Max(0, scroll.ViewportWidth), Math.Max(0, scroll.ViewportHeight)));
            bounds.Intersect(scroll.TransformToAncestor(rich).TransformBounds(viewport));
        }
        return bounds;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!rich.IsVisible || !rich.IsArrangeValid || ranges.Length == 0) return;
        Rect bounds = Viewport(rich);
        if (bounds.IsEmpty) return;
        var pen = new Pen(SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Brushes.IndianRed, 1);
        drawingContext.PushClip(new RectangleGeometry(bounds));
        try
        {
            foreach (var range in ranges)
            {
                for (TextPointer? pointer = range.Start; pointer is not null && pointer.CompareTo(range.End) < 0;)
                {
                    var next = pointer.GetNextInsertionPosition(LogicalDirection.Forward);
                    if (next is null || next.CompareTo(range.End) > 0) break;
                    if (pointer.HasValidLayout && next.HasValidLayout)
                    {
                        Rect a = pointer.GetCharacterRect(LogicalDirection.Forward);
                        Rect b = next.GetCharacterRect(LogicalDirection.Backward);
                        if (!a.IsEmpty && !b.IsEmpty && Math.Abs(a.Top - b.Top) < 2 && a.Bottom >= bounds.Top && a.Top <= bounds.Bottom)
                        {
                            double y = a.Bottom - 1;
                            drawingContext.DrawLine(pen, new Point(a.X, y), new Point(b.X, y));
                        }
                    }
                    pointer = next;
                }
            }
        }
        finally { drawingContext.Pop(); }
    }
}
