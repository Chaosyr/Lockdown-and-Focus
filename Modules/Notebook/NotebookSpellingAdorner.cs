using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Lockdown_and_Focus.Notebook;

/// <summary>Non-interactive spelling marks drawn only over currently visible source characters.</summary>
internal sealed class NotebookSpellingAdorner : Adorner
{
    private readonly TextBox source;
    private (int Start, int Length)[] errors = Array.Empty<(int, int)>();
    internal NotebookSpellingAdorner(TextBox source) : base(source)
    {
        this.source = source;
        IsHitTestVisible = false;
    }

    internal void SetErrors((int Start, int Length)[] value)
    {
        errors = value;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var pen = new Pen(SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Brushes.IndianRed, 1);
        drawingContext.PushClip(new RectangleGeometry(new Rect(RenderSize)));
        foreach (var error in errors)
        {
            if (error.Start < 0 || error.Start + error.Length > source.Text.Length) continue;
            for (int i = error.Start; i < error.Start + error.Length; i++)
            {
                Rect a = source.GetRectFromCharacterIndex(i, false), b = source.GetRectFromCharacterIndex(i, true);
                if (a.IsEmpty || b.IsEmpty || a.Bottom < 0 || a.Top > RenderSize.Height) continue;
                double y = a.Bottom - 1;
                drawingContext.DrawLine(pen, new Point(a.X, y), new Point(b.X, y));
            }
        }
        drawingContext.Pop();
    }
}
