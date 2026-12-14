using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Lockdown_and_Focus;

/// <summary>
/// Temporarily filters selected distraction shortcuts only when the active workspace owns the foreground.
/// </summary>
/// <remarks>Never records input or filters outside the workspace. Recovery and accessibility shortcuts remain available.</remarks>
internal sealed class FocusKeyboardHook : IDisposable
{
    private readonly KeyboardCallback callback;
    private IntPtr registration;
    private IntPtr workspace;
    private bool enabled;
    /// <summary>Whether the active session selected the expanded distraction filter.</summary>
    private bool extended;
    private readonly HashSet<uint> suppressed = new();

    /// <summary>Retains the callback without installing a hook.</summary>
    internal FocusKeyboardHook() => callback = Filter;

    /// <summary>Installs the filter for an explicitly started session.</summary>
    /// <param name="window">Existing workspace HWND.</param>
    /// <param name="extended">Whether to include additional distraction shortcuts.</param>
    internal void Start(IntPtr window, bool extended = false)
    {
        Stop();
        if (window == IntPtr.Zero)
            throw new InvalidOperationException("The workspace window is not ready.");
        workspace = window;
        if (registration == IntPtr.Zero)
        {
            registration = SetWindowsHookEx(13, callback, GetModuleHandle(null), 0);
            if (registration == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
        this.extended = extended;
        enabled = true;
    }

    /// <summary>Immediately releases filtering and removes its native registration.</summary>
    internal void Stop()
    {
        enabled = false;
        workspace = IntPtr.Zero;
        suppressed.Clear();
        if (registration == IntPtr.Zero)
            return;
        if (UnhookWindowsHookEx(registration))
            registration = IntPtr.Zero;
        else
            Debug.WriteLine("Keyboard filter removal: " + Marshal.GetLastPInvokeError());
    }

    /// <summary>Processes selected shortcut events, passing everything else through.</summary>
    /// <param name="code">Hook notification code.</param>
    /// <param name="message">Native keyboard message.</param>
    /// <param name="data">Native keyboard event data.</param>
    /// <returns>Hook-chain result or nonzero for a filtered event.</returns>
    private IntPtr Filter(int code, IntPtr message, IntPtr data)
    {
        try
        {
            if (enabled && code >= 0 && data != IntPtr.Zero)
            {
                IntPtr foreground = GetForegroundWindow();
                if (foreground != IntPtr.Zero && GetAncestor(foreground, 2) == workspace)
                {
                    uint key = unchecked((uint)Marshal.ReadInt32(data));
                    if (message == (IntPtr)0x0101 || message == (IntPtr)0x0105)
                    {
                        if (suppressed.Remove(key))
                            return (IntPtr)1;
                    }
                    else if (message == (IntPtr)0x0100 || message == (IntPtr)0x0104)
                    {
                        uint flags = unchecked((uint)Marshal.ReadInt32(data, 8));
                        if (FocusShortcutRules.Suppress(key, (flags & 0x20) != 0 || Down(0x12),
                            Down(0x11), Down(0x10), Down(0x5B) || Down(0x5C), extended))
                        {
                            suppressed.Add(key);
                            return (IntPtr)1;
                        }
                    }
                }
                else
                    suppressed.Clear();
            }
        }
        catch
        {
            // Fail open rather than obstruct recovery from an interop failure.
        }
        return CallNextHookEx(registration, code, message, data);
    }

    /// <summary>Reads a modifier's current pressed state.</summary>
    /// <param name="key">Modifier virtual key.</param>
    /// <returns>True while pressed.</returns>
    private static bool Down(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    /// <inheritdoc/>
    public void Dispose() => Stop();

    private delegate IntPtr KeyboardCallback(int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int id, KeyboardCallback callback, IntPtr module, uint threadId);
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr handle);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr handle, int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? name);
}
