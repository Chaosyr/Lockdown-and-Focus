namespace Lockdown_and_Focus.Presentation;

/// <summary>Pure native wheel decoding and pixel-based toolbar offset arithmetic.</summary>
internal static class ToolbarScrollMath
{
    /// <summary>Device-independent pixels per standard wheel detent.</summary>
    private const double PixelsPerDetent = 48;

    /// <summary>Reads a signed low word, including negative virtual-screen coordinates.</summary>
    /// <param name="value">Packed native message value.</param>
    /// <returns>Sign-extended low 16-bit word.</returns>
    internal static short LowWord(long value) => unchecked((short)(value & 0xffff));

    /// <summary>Reads a signed high word, including high-resolution horizontal wheel deltas.</summary>
    /// <param name="value">Packed native message value.</param>
    /// <returns>Sign-extended high 16-bit word.</returns>
    internal static short HighWord(long value) => unchecked((short)((value >> 16) & 0xffff));

    /// <summary>Converts a signed Windows wheel delta into proportional horizontal distance.</summary>
    /// <param name="delta">Native delta; positive means scroll toward the right.</param>
    /// <returns>Signed device-independent distance, including partial detents.</returns>
    internal static double Distance(int delta) => delta * (PixelsPerDetent / 120.0);

    /// <summary>Converts vertical wheel deltas to a restrained proportional pixel distance; positive wheel deltas move up.</summary>
    /// <param name="delta">Signed native vertical-wheel delta.</param>
    /// <returns>Signed device-independent displacement, including partial detents.</returns>
    internal static double VerticalDistance(int delta) => -delta * (32.0 / 120.0);

    /// <summary>Clamps a requested horizontal offset to the available scroll range.</summary>
    /// <param name="current">Current horizontal offset in device-independent pixels.</param>
    /// <param name="distance">Requested signed displacement.</param>
    /// <param name="maximum">Maximum scrollable offset; negative values are treated as zero.</param>
    /// <returns>Requested offset clamped to the available scroll range.</returns>
    internal static double Offset(double current, double distance, double maximum) =>
        Math.Clamp(current + distance, 0, Math.Max(0, maximum));
}
