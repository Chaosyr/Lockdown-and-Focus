using Lockdown_and_Focus.Settings;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Lockdown_and_Focus.Platform;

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
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private uint pendingWindowsKey;
    private int maskRequest;
    private string maskStatus = "Not requested.";

    /// <summary>Reports configuration and the latest masking attempt, not keyboard activity or confirmed shell behavior.</summary>
    internal string Describe()
    {
        string hook = enabled && registration != IntPtr.Zero ? "Registered (Windows can remove a stalled hook without notification)." : "Not active.";
        return $"Foreground keyboard filter: {hook}\nExtended shortcuts: {(enabled && extended ? "On" : "Off")}\nStandalone Start masking: {(enabled && maskWindowsKey ? maskStatus : "Off")}";
    }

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
        maskStatus = maskWindowsKey ? "Requested; no injection result yet." : "Not requested.";
        enabled = true;
    }

    /// <summary>Immediately releases filtering and removes its native registration.</summary>
    internal void Stop()
    {
        enabled = false;
        maskWindowsKey = false;
        CancelPendingMask();
        maskStatus = "Not requested.";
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
                    uint flags = unchecked((uint)Marshal.ReadInt32(data, 8));
                    bool injected = (flags & 0x10) != 0;
                    if (message == (IntPtr)0x0101 || message == (IntPtr)0x0105)
                    {
                        if (!injected && pendingWindowsKey == key)
                        {
                            // A very short tap can release before the dispatched attempt runs.
                            // Try once while the release is still being processed, without swallowing it.
                            CompleteMask(maskRequest, key);
                        }
                        if (suppressed.Remove(key))
                            return (IntPtr)1;
                    }
                    else if (message == (IntPtr)0x0100 || message == (IntPtr)0x0104)
                    {
                        if (!injected && pendingWindowsKey != 0 && pendingWindowsKey != key)
                            CancelPendingMask();
                        if (maskWindowsKey && FocusShortcutRules.CanMaskStart(key, injected,
                            Down(0x5B) || Down(0x5C), Down(0x11) || Down(0x12) || Down(0x10)))
                            ScheduleMask(key);
                        if (FocusShortcutRules.Suppress(key, (flags & 0x20) != 0 || Down(0x12),
                            Down(0x11), Down(0x10), Down(0x5B) || Down(0x5C), extended))
                        {
                            suppressed.Add(key);
                            return (IntPtr)1;
                        }
                    }
                }
                else
                {
                    suppressed.Clear();
                    CancelPendingMask();
                }
            }
        }
        catch
        {
            // Fail open rather than obstruct recovery from an interop failure.
        }
        return CallNextHookEx(registration, code, message, data);
    }

    /// <summary>Invalidates an outstanding attempt when the session, foreground or chord changes.</summary>
    private void CancelPendingMask()
    {
        pendingWindowsKey = 0;
        unchecked { maskRequest++; }
    }

    /// <summary>Queues a single masking attempt after the physical key-down has passed through the hook.</summary>
    private void ScheduleMask(uint key)
    {
        CancelPendingMask();
        pendingWindowsKey = key;
        int request = maskRequest;
        dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => CompleteMask(request, key)));
    }

    /// <summary>Attempts masking only while the original foreground and physical modifier remain valid.</summary>
    private void CompleteMask(int request, uint key)
    {
        if (request != maskRequest || pendingWindowsKey != key)
            return;
        CancelPendingMask();
        try
        {
            IntPtr foreground = GetForegroundWindow();
            if (!enabled || !maskWindowsKey || foreground == IntPtr.Zero ||
                GetAncestor(foreground, 2) != workspace ||
                !FocusShortcutRules.CanCompleteStartMask(key, Down((int)key), Down(0x11) || Down(0x12) || Down(0x10)))
                return;
            maskStatus = MaskStartMenu() ? "Input pair accepted; Start suppression is not verified." :
                "Input pair rejected or incomplete; Windows may still open Start.";
        }
        catch
        {
            maskStatus = "Masking attempt failed; physical keys remain available.";
        }
    }

    /// <summary>Attempts to mask the shell action using a dummy key pair, leaving the real modifier down/up events intact.</summary>
    /// <remarks>Best-effort only: Windows may reject injected input. The reserved dummy key approach is also used by PowerToys; no physical key event is swallowed by this method.</remarks>
    private static bool MaskStartMenu()
    {
        var events = new Input[]
        {
            new() { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = 0xFF } } },
            new() { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = 0xFF, Flags = 2 } } }
        };
        // Never retry or suppress the physical modifier if injection fails.
        return SendInput((uint)events.Length, events, Marshal.SizeOf<Input>()) == (uint)events.Length;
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
