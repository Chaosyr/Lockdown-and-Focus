namespace Lockdown_and_Focus;

/// <summary>
/// Determines which explicitly selected distraction shortcuts to filter in the foreground workspace.
/// </summary>
internal static class FocusShortcutRules
{
    /// <summary>
    /// Checks a shortcut without suppressing ordinary input, accessibility or recovery controls.
    /// </summary>
    /// <param name="key">Windows virtual key code.</param>
    /// <param name="alt">Alt modifier state.</param>
    /// <param name="control">Control modifier state.</param>
    /// <param name="shift">Shift modifier state.</param>
    /// <param name="windows">Windows modifier state.</param>
    /// <param name="extended">Whether optional extra distraction combinations are enabled.</param>
    /// <returns>True for a selected distraction shortcut only.</returns>
    internal static bool Suppress(uint key, bool alt, bool control, bool shift, bool windows, bool extended = false)
    {
        if (control)
            return false;
        if (alt && !windows)
            return key is 0x09 or 0x1B; // Alt+Tab and Alt+Esc.
        if (!windows || alt)
            return false;
        if (!shift)
            return key is 0x43 or 0x09 or 0x44 or 0x4D || // Win+C, Win+Tab, Win+D and Win+M.
                (extended && (key is 0x53 or 0x57 or 0x47 || key is >= 0x30 and <= 0x39)); // Search, Widgets, Game Bar, taskbar numbers.
        return key == 0x86; // Win+Shift+F23, emitted by some Copilot keyboards.
    }
}
