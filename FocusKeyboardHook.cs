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
    /// <summary>Whether to mask the Start-menu action without suppressing the Windows modifier.</summary>
    private bool maskWindowsKey;
    private readonly HashSet<uint> suppressed = new();

    /// <summary>Retains the callback without installing a hook.</summary>
    internal FocusKeyboardHook() => callback = Filter;

    /// <summary>Installs the filter for an explicitly started session.</summary>
    /// <param name="window">Existing workspace HWND.</param>
    /// <param name="extended">Whether to include additional distraction shortcuts.</param>
    /// <param name="maskWindowsKey">Whether to attempt masking standalone Windows-key activation.</param>
    internal void Start(IntPtr window, bool extended = false, bool maskWindowsKey = false)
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
        this.maskWindowsKey = maskWindowsKey;
        enabled = true;
    }

    /// <summary>Immediately releases filtering and removes its native registration.</summary>
    internal void Stop()
    {
        enabled = false;
        maskWindowsKey = false;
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
                        if (maskWindowsKey && FocusShortcutRules.CanMaskStart(key, (flags & 0x10) != 0,
                            Down(0x5B) || Down(0x5C), Down(0x11) || Down(0x12) || Down(0x10)))
                            MaskStartMenu();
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

    /// <summary>Attempts to mask the shell action using a dummy key pair, leaving the real modifier down/up events intact.</summary>
    /// <remarks>Best-effort only: Windows may reject injected input. The reserved dummy key approach is also used by PowerToys; no physical key event is swallowed by this method.</remarks>
    private static void MaskStartMenu()
    {
        var events = new Input[]
        {
            new() { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = 0xFF } } },
            new() { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = 0xFF, Flags = 2 } } }
        };
        // Never retry or suppress the physical modifier if injection fails.
        _ = SendInput((uint)events.Length, events, Marshal.SizeOf<Input>());
    }

    // Include the largest native union member to preserve INPUT layout on x86, x64 and ARM64.
    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        internal uint Type;
        internal InputData Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)] internal KeyboardInput Keyboard;
        [FieldOffset(0)] internal MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        internal ushort VirtualKey;
        internal ushort ScanCode;
        internal uint Flags;
        internal uint Time;
        internal UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        internal int X;
        internal int Y;
        internal uint MouseData;
        internal uint Flags;
        internal uint Time;
        internal UIntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, [In] Input[] inputs, int size);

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
