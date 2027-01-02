namespace Lockdown_and_Focus.Settings;

/// <summary>
/// Determines which explicitly selected distraction shortcuts to filter in the foreground workspace.
/// </summary>
internal static class FocusShortcutRules
{
    /// <summary>Determines whether a fresh physical Windows-key press is eligible for Start-menu masking.</summary>
    /// <param name="key">Virtual key.</param>
    /// <param name="injected">Whether Windows marked the event as injected.</param>
    /// <param name="alreadyDown">Whether either Windows key is already pressed.</param>
    /// <param name="otherModifier">Whether Ctrl, Alt or Shift is pressed.</param>
    /// <returns>True for a fresh unmodified physical Windows-key press only.</returns>
    internal static bool CanMaskStart(uint key, bool injected, bool alreadyDown, bool otherModifier) =>
        (key is 0x5B or 0x5C) && !injected && !alreadyDown && !otherModifier;

    /// <summary>Allows a deferred masking attempt only while the original Windows modifier remains pressed and no other modifier is held.</summary>
    /// <param name="key">Original virtual key.</param>
    /// <param name="stillDown">Whether the original modifier is still physically held.</param>
    /// <param name="otherModifier">Whether another modifier is held.</param>
    /// <returns>True only when the existing deferred operation remains eligible; no input is changed by this check.</returns>
    internal static bool CanCompleteStartMask(uint key, bool stillDown, bool otherModifier) =>
        (key is 0x5B or 0x5C) && stillDown && !otherModifier;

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
