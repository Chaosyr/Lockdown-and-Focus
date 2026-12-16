namespace Lockdown_and_Focus;

/// <summary>Pure notebook layout and visual-line boundary calculations.</summary>
internal static class NotebookLayoutMath
{
    /// <summary>Converts a valid viewport offset to a bounded relative position.</summary>
    /// <param name="offset">Current viewport offset in device-independent pixels.</param>
    /// <param name="extent">Current maximum scroll offset in device-independent pixels.</param>
    /// <returns>Clamped fraction from zero to one; zero for unavailable or nonfinite geometry.</returns>
    internal static double ScrollFraction(double offset, double extent) =>
        double.IsFinite(offset) && double.IsFinite(extent) && extent > 0 ? Math.Clamp(offset / extent, 0, 1) : 0;

    /// <summary>Maps a relative viewport position into a new scrollable extent.</summary>
    /// <param name="fraction">Relative scroll position, clamped to zero through one.</param>
    /// <param name="extent">New maximum scroll offset in device-independent pixels.</param>
    /// <returns>Restored pixel offset, or zero for invalid geometry.</returns>
    internal static double ScrollOffset(double fraction, double extent) =>
        double.IsFinite(fraction) && double.IsFinite(extent) && extent > 0 ? Math.Clamp(fraction, 0, 1) * extent : 0;

    /// <summary>Preserves a visible caret; otherwise scrolls by only the distance required to reveal it.</summary>
    /// <param name="offset">Current scroll offset.</param>
    /// <param name="extent">Maximum legal scroll offset.</param>
    /// <param name="top">Caret or target top in viewport coordinates.</param>
    /// <param name="bottom">Caret or target bottom in viewport coordinates.</param>
    /// <param name="viewportTop">Visible viewport top in the same coordinate space.</param>
    /// <param name="viewportBottom">Visible viewport bottom in the same coordinate space.</param>
    /// <returns>Nearest bounded offset that reveals the target; invalid target geometry preserves the bounded current offset.</returns>
    internal static double RevealOffset(double offset, double extent, double top, double bottom, double viewportTop, double viewportBottom)
    {
        if (!double.IsFinite(offset) || !double.IsFinite(extent) || extent <= 0) return 0;
        if (!double.IsFinite(top) || !double.IsFinite(bottom) || !double.IsFinite(viewportTop) ||
            !double.IsFinite(viewportBottom) || viewportBottom <= viewportTop)
            return Math.Clamp(offset, 0, extent);
        double delta = top < viewportTop ? top - viewportTop : bottom > viewportBottom ? bottom - viewportBottom : 0;
        return Math.Clamp(offset + delta, 0, extent);
    }

    /// <summary>Checks that a nonempty correction lies wholly in one verified literal run.</summary>
    /// <param name="runStart">Verified literal run start in UTF-16 code units.</param>
    /// <param name="runLength">Verified literal run length.</param>
    /// <param name="start">Requested replacement start.</param>
    /// <param name="length">Requested nonzero replacement length.</param>
    /// <returns>True only when the entire replacement lies within the verified run without integer-overflow ambiguity.</returns>
    internal static bool ContainsLiteralRange(int runStart, int runLength, int start, int length) =>
        runStart >= 0 && runLength >= 0 && start >= runStart && length > 0 &&
        (long)start + length <= (long)runStart + runLength;

    /// <summary>Returns the document edge for a vertical move beyond its first or last visual line.</summary>
    /// <param name="line">Zero-based caret visual-line index, supplied by the editor.</param>
    /// <param name="lineCount">Number of visual lines in the current layout.</param>
    /// <param name="length">Exact source length in UTF-16 code units.</param>
    /// <param name="down">True for Down; false for Up.</param>
    /// <returns>The target caret offset, or null for ordinary vertical movement or unavailable layout.</returns>
    internal static int? VerticalBoundaryTarget(int line, int lineCount, int length, bool down)
    {
        if (lineCount <= 0 || line < 0 || line >= lineCount || length < 0)
            return null;
        if (down) return line == lineCount - 1 ? length : null;
        return line == 0 ? 0 : null;
    }

    /// <summary>Identifies a caret after exactly one space on an otherwise empty Markdown bullet line.</summary>
    /// <remarks>Includes a literal escaped marker and indentation; ordinary text, a bare marker and two spaces retain native caret rendering.</remarks>
    /// <param name="source">Unmodified Markdown editor text.</param>
    /// <param name="caret">Current UTF-16 caret offset.</param>
    /// <returns>True for an otherwise empty bullet line with exactly one trailing space, including escaped markers and indentation.</returns>
    internal static bool NeedsMarkerCaretCue(string source, int caret)
    {
        if (caret < 2 || caret > source.Length || source[caret - 1] != ' ' ||
            source[caret - 2] is not ('*' or '-' or '+') ||
            (caret < source.Length && source[caret] is not ('\r' or '\n')))
            return false;
        int first = caret - 2;
        if (first > 0 && source[first - 1] == '\\') first--;
        while (first > 0 && source[first - 1] is (' ' or '\t')) first--;
        return first == 0 || source[first - 1] is ('\r' or '\n');
    }

    /// <summary>Bounds the notebook to a readable minimum and a limited share of the workspace.</summary>
    /// <param name="available">Workspace width in device-independent pixels.</param>
    /// <returns>Minimum and maximum allowed sidebar widths.</returns>
    internal static (double Minimum, double Maximum) Bounds(double available)
    {
        double maximum = available > 0 && double.IsFinite(available) ? available * 0.52 : 520;
        return (Math.Min(220, maximum), maximum);
    }

    /// <summary>Clamps the requested sidebar width to the current workspace bounds.</summary>
    /// <param name="width">Requested notebook width in device-independent pixels.</param>
    /// <param name="available">Current available workspace width.</param>
    /// <returns>Width bounded by the current minimum and maximum.</returns>
    internal static double Clamp(double width, double available)
    {
        var bounds = Bounds(available);
        return Math.Clamp(width, bounds.Minimum, bounds.Maximum);
    }

    /// <summary>Computes an absolute drag target; moving the right-docked divider left widens the notebook.</summary>
    /// <param name="initialWidth">Sidebar width at drag start.</param>
    /// <param name="origin">Initial pointer coordinate in the stationary workspace.</param>
    /// <param name="current">Latest pointer coordinate in the same workspace.</param>
    /// <param name="available">Current workspace width.</param>
    /// <returns>Bounded requested sidebar width.</returns>
    internal static double DragWidth(double initialWidth, double origin, double current, double available) =>
        Clamp(initialWidth + origin - current, available);

    /// <summary>Computes a mirrored drag target for the selected sidebar dock.</summary>
    /// <param name="initialWidth">Notebook width at the start of dragging.</param>
    /// <param name="origin">Initial pointer coordinate in the stationary workspace.</param>
    /// <param name="current">Current pointer coordinate.</param>
    /// <param name="available">Current available workspace width.</param>
    /// <param name="dockLeft">Whether the notebook is docked on the left.</param>
    /// <returns>Bounded width with the drag direction mirrored for the selected dock.</returns>
    internal static double DragWidth(double initialWidth, double origin, double current, double available, bool dockLeft) =>
        DragWidth(initialWidth, dockLeft ? current : origin, dockLeft ? origin : current, available);
}
