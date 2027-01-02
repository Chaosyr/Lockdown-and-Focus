using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Lockdown_and_Focus.Desktop;

/// <summary>
/// Owns a native child HWND and temporarily embeds a compatible top-level window from one explicitly launched process.
/// </summary>
/// <remarks>Restores the original style and placement on ordinary detach. Forced process termination and incompatible applications cannot be guaranteed recoverable.</remarks>
internal sealed class EmbeddedWindowHost : HwndHost
{
    private const int StyleIndex = -16;
    private const int ExtendedStyleIndex = -20;
    private const int Topmost = 0x00000008;
    private const int DesktopPresentationMask = 0x08040080; // NOACTIVATE, APPWINDOW, TOOLWINDOW.
    private const int Child = 0x40000000;
    private const int Popup = unchecked((int)0x80000000);
    private const int Caption = 0x00C00000;
    private const int ThickFrame = 0x00040000;
    private const int SystemMenu = 0x00080000;
    private const int MinimizeBox = 0x00020000;
    private const int MaximizeBox = 0x00010000;
    private const int Visible = 0x10000000;
    private const int ClipChildren = 0x02000000;
    private const uint FrameChanged = 0x0020;
    private const uint NoActivate = 0x0010;
    private const uint NoZOrder = 0x0004;
    private const uint NoMove = 0x0002;
    private const uint NoSize = 0x0001;
    private const uint NoOwnerZOrder = 0x0200;
    private const uint Show = 0x0040;
    private const int Hide = 0;
    private const int ShowNormalNoActivate = 4;
    private const int ShowMinimizedNoActivate = 7;

    /// <summary>Native WPF hosting surface.</summary>
    private IntPtr container;
    /// <summary>Currently embedded window.</summary>
    private IntPtr child;
    /// <summary>Verified process owner of the embedded window.</summary>
    private int processId;
    /// <summary>Original top-level window style.</summary>
    private int originalStyle;
    /// <summary>Original activation and taskbar-related extended style bits.</summary>
    private int originalDesktopStyle;
    /// <summary>Whether the selected desktop window was visible before embedding.</summary>
    private bool originallyVisible;
    /// <summary>Original top-level window placement.</summary>
    private Placement originalPlacement;
    /// <summary>Original screen rectangle for a normal-window placement fallback.</summary>
    private Rectangle originalBounds;
    /// <summary>Whether the original screen rectangle was captured.</summary>
    private bool hasOriginalBounds;
    /// <summary>Last attachment lifecycle snapshots, retained in memory only.</summary>
    private string beforeEmbedding = "No attachment recorded.";
    private string afterEmbedding = "No attachment recorded.";
    private string afterRelease = "No release recorded.";
    /// <summary>Whether the native surface has been created.</summary>
    internal bool IsReady => container != IntPtr.Zero;
    /// <summary>Whether an embedded window is currently tracked.</summary>
    internal bool IsAttached => child != IntPtr.Zero;
    /// <summary>Whether the tracked child still exists in the original process and host.</summary>
    internal bool HasLiveChild => IsAttached && IsWindow(child) && NativeParent(child) == container &&
        GetWindowThreadProcessId(child, out uint owner) != 0 && owner == (uint)processId;

    /// <summary>Creates a dedicated child window for WPF layout and clipping.</summary>
    /// <param name="hwndParent">WPF's native parent.</param>
    /// <returns>Handle of the dedicated hosting surface.</returns>
    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        container = CreateWindowEx(0, "STATIC", "", Child | Visible | ClipChildren,
            0, 0, 1, 1, hwndParent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (container == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        return new HandleRef(this, container);
    }

    /// <summary>Attaches an unowned top-level window only after checking its actual process identity.</summary>
    /// <param name="handle">Candidate process main window.</param>
    /// <param name="ownerId">Expected directly launched process ID.</param>
    internal void Attach(IntPtr handle, int ownerId)
    {
        if (!IsReady || IsAttached || !IsWindow(handle) || NativeParent(handle) != IntPtr.Zero ||
            GetAncestor(handle, 2) != handle || GetWindow(handle, 4) != IntPtr.Zero ||
            GetWindowThreadProcessId(handle, out uint actualId) == 0 || actualId != (uint)ownerId)
            throw new InvalidOperationException("The window is not a compatible unowned window of the launched process.");
        int style = ReadStyle(handle, StyleIndex);
        int desktopStyle = ReadStyle(handle, ExtendedStyleIndex) & DesktopPresentationMask;
        if ((style & Child) != 0)
            throw new InvalidOperationException("The selected window is already hosted.");
        var placement = new Placement { Length = Marshal.SizeOf<Placement>() };
        if (!GetWindowPlacement(handle, ref placement))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        child = handle;
        processId = ownerId;
        originalStyle = style;
        originalDesktopStyle = desktopStyle;
        originallyVisible = IsWindowVisible(handle);
        originalPlacement = placement;
        hasOriginalBounds = GetWindowRect(handle, out originalBounds);
        beforeEmbedding = NativeWindowDiagnostics.Snapshot(handle, ownerId, container);
        afterEmbedding = "Attachment not yet completed.";
        afterRelease = "No release recorded for this attachment.";
        try
        {
            // Give the shell a visibility transition before changing top-level eligibility.
            // The hide is temporary and the same window is shown again inside the host.
            if (originallyVisible)
                ShowWindow(child, Hide);
            // A hosted child is sized by the WPF host, not by desktop caption commands.
            // Custom-drawn application title bars may still issue their own window commands.
            ChangeStyle(child, (style | Child) & ~(Popup | Caption | ThickFrame | SystemMenu | MinimizeBox | MaximizeBox | Visible));
            ChangeParent(child, container);
            if (!SetWindowPos(child, IntPtr.Zero, 0, 0, 0, 0, FrameChanged | NoActivate | NoZOrder | NoMove | NoSize))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            ResizeChild();
            RestoreVisibility(child);
            afterEmbedding = NativeWindowDiagnostics.Snapshot(child, processId, container);
        }
        catch
        {
            Detach();
            throw;
        }
    }

    /// <summary>Restores the original desktop parent, style and placement while the owning process still matches.</summary>
    /// <param name="behind">Optional workspace window for a one-time desktop stacking adjustment.</param>
    internal void Detach(IntPtr behind = default)
    {
        if (child == IntPtr.Zero)
            return;
        if (!IsWindow(child) || GetWindowThreadProcessId(child, out uint owner) == 0 || owner != (uint)processId)
        {
            child = IntPtr.Zero;
            return;
        }
        IntPtr parent = NativeParent(child);
        if (parent == container || parent == IntPtr.Zero)
        {
            IntPtr restoring = child;
            bool workspaceWasForeground = behind != IntPtr.Zero &&
                GetAncestor(GetForegroundWindow(), 2) == behind;
            try
            {
                // Reset the shell's window eligibility before restoring the independent top-level style.
                if (IsWindowVisible(restoring))
                    ShowWindow(restoring, Hide);
                if (parent == container)
                    ChangeParent(restoring, IntPtr.Zero);
                ChangeStyle(restoring, originalStyle & ~Visible);
                int extended = ReadStyle(child, ExtendedStyleIndex);
                int restored = (extended & ~DesktopPresentationMask) | originalDesktopStyle;
                if (restored != extended)
                    ChangeStyle(child, restored, ExtendedStyleIndex);
                // Apply the saved placement even if the frame refresh fails; a placement error must not
                // unnecessarily strand an already restored top-level window.
                bool frameRestored = SetWindowPos(child, IntPtr.Zero, 0, 0, 0, 0, FrameChanged | NoActivate | NoZOrder | NoMove | NoSize);
                var placement = originalPlacement;
                placement.Length = Marshal.SizeOf<Placement>();
                if (behind != IntPtr.Zero)
                {
                    // Ordinary placement commands can activate a window. Keep its normal/minimized
                    // placement without requesting activation. Maximized placement keeps its saved state.
                    if (placement.ShowCommand is 1 or 4 or 5 or 8 or 9)
                        placement.ShowCommand = ShowNormalNoActivate;
                    else if (placement.ShowCommand is 2 or 6 or 7 or 11)
                        placement.ShowCommand = ShowMinimizedNoActivate;
                }
                if (!SetWindowPlacement(child, ref placement))
                {
                    int error = Marshal.GetLastPInvokeError();
                    // For originally normal windows, use the actual saved screen rectangle as a fallback.
                    // Do not approximate minimized or maximized placement with ordinary coordinates.
                    if (originalPlacement.ShowCommand is not (1 or 4 or 5 or 8 or 9) || !hasOriginalBounds ||
                        !SetWindowPos(child, IntPtr.Zero, originalBounds.Left, originalBounds.Top,
                            Math.Max(1, originalBounds.Right - originalBounds.Left), Math.Max(1, originalBounds.Bottom - originalBounds.Top),
                            FrameChanged | NoActivate | NoZOrder))
                        throw new Win32Exception(error);
                    System.Diagnostics.Debug.WriteLine("Original placement restored using screen bounds.");
                }
                else if (!frameRestored)
                {
                    // Placement succeeded; refresh the frame once more rather than reparenting again.
                    if (!SetWindowPos(child, IntPtr.Zero, 0, 0, 0, 0, FrameChanged | NoActivate | NoZOrder | NoMove | NoSize))
                        System.Diagnostics.Debug.WriteLine("Window frame refresh failed after placement restoration.");
                }
                if (NativeParent(child) != IntPtr.Zero || GetAncestor(child, 2) != child ||
                    GetWindow(child, 4) != IntPtr.Zero || (ReadStyle(child, StyleIndex) & Child) != 0 ||
                    (ReadStyle(child, ExtendedStyleIndex) & DesktopPresentationMask) != originalDesktopStyle)
                    throw new InvalidOperationException("Windows did not restore the original independent desktop window state.");
                RestoreVisibility(restoring);
                // SetWindowPlacement can activate maximized windows despite a nonactivating frame refresh.
                // Only undo that activation during this explicit release, if the workspace was foreground
                // immediately before it. Never reclaim focus from an unrelated window.
                if (workspaceWasForeground && GetAncestor(GetForegroundWindow(), 2) == restoring)
                    _ = SetForegroundWindow(behind);
                PlaceBehindWorkspace(restoring, behind);
                System.Diagnostics.Debug.WriteLine("Desktop restoration: " + NativeWindowDiagnostics.Snapshot(restoring, processId, behind));
            }
            finally
            {
                // A partial interop failure must not leave the originally visible application hidden.
                if (originallyVisible && IsWindow(restoring) &&
                    GetWindowThreadProcessId(restoring, out uint currentOwner) != 0 && currentOwner == (uint)processId &&
                    !IsWindowVisible(restoring))
                {
                    if (!SetWindowPos(restoring, IntPtr.Zero, 0, 0, 0, 0,
                        Show | NoActivate | NoZOrder | NoMove | NoSize))
                        System.Diagnostics.Debug.WriteLine("Window visibility recovery failed: " + Marshal.GetLastPInvokeError());
                }
                afterRelease = NativeWindowDiagnostics.Snapshot(restoring, processId, behind);
            }
        }
        else
        {
            afterRelease = NativeWindowDiagnostics.Snapshot(child, processId, behind);
            throw new InvalidOperationException("Unexpected parent or owner; the window was not modified.");
        }
        child = IntPtr.Zero;
    }

    /// <summary>Describes the last hosting lifecycle and current selected window without modifying either.</summary>
    /// <param name="selected">Selected window or zero.</param>
    /// <param name="selectedProcess">Verified process identifier or zero.</param>
    /// <param name="workspace">Current workspace handle.</param>
    /// <returns>Diagnostic text, excluding titles and executable paths.</returns>
    internal string DescribeLifecycle(IntPtr selected, int selectedProcess, IntPtr workspace) =>
        "Before embedding: " + beforeEmbedding + Environment.NewLine +
        "After embedding: " + afterEmbedding + Environment.NewLine +
        "After release: " + afterRelease + Environment.NewLine +
        "Current: " + NativeWindowDiagnostics.Snapshot(selected, selectedProcess, workspace);

    /// <summary>Returns an originally visible window to the screen without activating it.</summary>
    /// <param name="window">Verified window currently being restored or embedded.</param>
    private void RestoreVisibility(IntPtr window)
    {
        if (originallyVisible && !IsWindowVisible(window) &&
            !SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0, Show | NoActivate | NoZOrder | NoMove | NoSize))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    /// <summary>Attempts one ordinary Z-order change after successful desktop restoration.</summary>
    /// <param name="window">Restored external top-level window.</param>
    /// <param name="workspace">Workspace window, or zero when no adjustment is requested.</param>
    /// <remarks>Never changes topmost status, hides the window, changes ownership, or continuously enforces stacking.</remarks>
    private static void PlaceBehindWorkspace(IntPtr window, IntPtr workspace)
    {
        if (workspace == IntPtr.Zero || workspace == window || !IsWindow(workspace) ||
            NativeParent(window) != IntPtr.Zero || NativeParent(workspace) != IntPtr.Zero ||
            GetWindowThreadProcessId(workspace, out uint owner) == 0 || owner != (uint)Environment.ProcessId)
            return;
        // A normal window already belongs below topmost windows. Do not mix Z-order bands.
        if ((GetWindowLong(window, ExtendedStyleIndex) & Topmost) != 0 ||
            (GetWindowLong(workspace, ExtendedStyleIndex) & Topmost) != 0)
            return;
        if (!SetWindowPos(window, workspace, 0, 0, 0, 0, NoActivate | NoMove | NoSize | NoOwnerZOrder))
            System.Diagnostics.Debug.WriteLine("Could not place released window behind workspace: " + Marshal.GetLastPInvokeError());
    }

    /// <summary>Resizes the embedded window using native client pixel dimensions.</summary>
    private void ResizeChild()
    {
        if (child != IntPtr.Zero && IsWindow(child) && NativeParent(child) == container &&
            GetWindowThreadProcessId(child, out uint owner) != 0 && owner == (uint)processId &&
            GetClientRect(container, out Rectangle bounds))
            SetWindowPos(child, IntPtr.Zero, 0, 0, Math.Max(1, bounds.Right - bounds.Left),
                Math.Max(1, bounds.Bottom - bounds.Top), NoActivate | NoZOrder);
    }

    /// <inheritdoc/>
    protected override void OnWindowPositionChanged(Rect rcBoundingBox)
    {
        base.OnWindowPositionChanged(rcBoundingBox);
        ResizeChild();
    }

    /// <summary>Restores the external window before destroying only the owned host surface.</summary>
    /// <param name="hwnd">Owned surface handle.</param>
    protected override void DestroyWindowCore(HandleRef hwnd)
    {
        try
        {
            Detach();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine("Native window restoration: " + exception.Message);
            // Do not deliberately destroy a container that still owns a foreign window.
            if (child != IntPtr.Zero && IsWindow(child) && NativeParent(child) == hwnd.Handle)
                return;
        }
        DestroyWindow(hwnd.Handle);
        container = IntPtr.Zero;
    }

    /// <summary>Reads a window style and distinguishes a zero value from an interop error.</summary>
    /// <param name="handle">Verified window.</param>
    /// <param name="index">Style or extended style index.</param>
    /// <returns>Native style bits.</returns>
    private static int ReadStyle(IntPtr handle, int index)
    {
        Marshal.SetLastPInvokeError(0);
        int style = GetWindowLong(handle, index);
        int error = Marshal.GetLastPInvokeError();
        if (style == 0 && error != 0)
            throw new Win32Exception(error);
        return style;
    }

    /// <summary>Sets a window style and checks ambiguous zero return values.</summary>
    /// <param name="handle">Verified target window.</param>
    /// <param name="style">Requested style flags.</param>
    /// <param name="index">Style or extended style index.</param>
    private static void ChangeStyle(IntPtr handle, int style, int index = StyleIndex)
    {
        Marshal.SetLastPInvokeError(0);
        int previous = SetWindowLong(handle, index, style);
        int error = Marshal.GetLastPInvokeError();
        if (previous == 0 && error != 0)
            throw new Win32Exception(error);
    }

    /// <summary>Reads actual native parentage, independently of the current child or popup style.</summary>
    /// <param name="handle">Window to inspect.</param>
    /// <returns>Parent handle, or zero for the desktop.</returns>
    /// <remarks>SetParent(null) changes the parent to the desktop without clearing WS_CHILD. GetParent
    /// can therefore return the desktop HWND during the intermediate restoration state.</remarks>
    private static IntPtr NativeParent(IntPtr handle)
    {
        IntPtr parent = GetAncestor(handle, 1); // GA_PARENT excludes popup ownership.
        return parent == GetDesktopWindow() ? IntPtr.Zero : parent;
    }

    /// <summary>Changes the parent, distinguishing a null previous parent from failure.</summary>
    /// <param name="handle">Verified target window.</param>
    /// <param name="parent">New native parent, or zero for desktop.</param>
    private static void ChangeParent(IntPtr handle, IntPtr parent)
    {
        Marshal.SetLastPInvokeError(0);
        IntPtr previous = SetParent(handle, parent);
        int error = Marshal.GetLastPInvokeError();
        if (previous == IntPtr.Zero && error != 0)
            throw new Win32Exception(error);
        if (NativeParent(handle) != parent)
            throw new InvalidOperationException("Windows did not accept the requested parent.");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { internal int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangle { internal int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Placement
    {
        internal int Length, Flags, ShowCommand;
        internal Point Minimum, Maximum;
        internal Rectangle Normal;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(int exStyle, string className, string name, int style, int x, int y,
        int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyWindow(IntPtr handle);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindow(IntPtr handle);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr handle);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowEnabled(IntPtr handle);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr handle, int command);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")]
    private static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr handle, uint flags);
    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr handle, uint command);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint processId);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr handle, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr handle, int index, int value);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetParent(IntPtr handle, IntPtr parent);
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowPlacement(IntPtr handle, ref Placement placement);
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPlacement(IntPtr handle, ref Placement placement);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr handle, out Rectangle rectangle);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetClientRect(IntPtr handle, out Rectangle rectangle);
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr handle, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
}
