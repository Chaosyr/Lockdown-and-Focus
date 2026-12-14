namespace Lockdown_and_Focus;

/// <summary>Pure width calculations for the right-docked notebook divider.</summary>
internal static class NotebookLayoutMath
{
    /// <summary>Bounds the notebook to a readable minimum and a limited share of the workspace.</summary>
    /// <param name="available">Workspace width in device-independent pixels.</param>
    /// <returns>Minimum and maximum allowed sidebar widths.</returns>
    internal static (double Minimum, double Maximum) Bounds(double available)
    {
        double maximum = available > 0 && double.IsFinite(available) ? available * 0.52 : 520;
        return (Math.Min(220, maximum), maximum);
    }

    /// <summary>Clamps the requested sidebar width to the current workspace bounds.</summary>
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
    internal static double DragWidth(double initialWidth, double origin, double current, double available, bool dockLeft) =>
        DragWidth(initialWidth, dockLeft ? current : origin, dockLeft ? origin : current, available);
}
