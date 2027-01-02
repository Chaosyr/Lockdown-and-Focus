using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Lockdown_and_Focus.Desktop;

/// <summary>
/// Experimental interactive presentation through a region opening in our own workspace.
/// The selected application remains a normal independent top-level window.
/// </summary>
/// <remarks>Never forwards input, changes foreign styles or ownership, or continually enforces foreground or stacking.</remarks>
internal sealed class VirtualWindowPresentation : IDisposable
{
    private const uint NoActivate = 0x0010;
    private const uint NoSize = 0x0001;
    private const uint NoMove = 0x0002;
    private const uint RootAncestor = 2;
    private const uint PreviousWindow = 3;
    private const uint NextWindow = 2;
    private const uint Invalidate = 0x0001;
    private const uint AllChildren = 0x0080;
    private const uint NoZOrder = 0x0004;
    private const uint NoOwnerZOrder = 0x0200;
    private const int Topmost = 0x00000008;
    private readonly Window workspace;
    private readonly FrameworkElement area;
    private readonly IntPtr workspaceHandle;
    private readonly IntPtr target;
    private readonly int processId;
    private readonly Action<string> stopped;
    /// <summary>Bounded, read-only diagnostics supplied by the owning tab.</summary>
    private readonly Action<string> trace;
    /// <summary>Revalidates exact executable and process creation identity before geometry operations.</summary>
    private readonly Func<bool> identityMatches;
    private readonly DispatcherTimer timer;
    private readonly Bounds original;
    /// <summary>Original native placement, including a maximized window's normal restore rectangle.</summary>
    private readonly Placement originalPlacement;
    private bool restoredMaximized;
    private Bounds aligned;
    private Bounds workspaceBounds;
    private bool moved;
    private bool regionOpen;
    /// <summary>Whether an unrelated foreground window temporarily suspended the aperture without moving the target.</summary>
    private bool suspended;
    /// <summary>One pending presentation adjustment following ordinary activation of our own workspace.</summary>
    private bool workspacePresentationPending;
    /// <summary>Last observed foreground window; supplements WPF activation notifications.</summary>
    private IntPtr lastForeground;
    /// <summary>One deferred composition check per explicit alignment or workspace activation.</summary>
    private bool presentationCheckPending;
    /// <summary>Whether the current presentation has reported a stacking limitation.</summary>
    private bool presentationLimited;
    /// <summary>Reports a presentation warning without releasing the aligned window.</summary>
    private readonly Action<string> presentationStatus;
    private bool disposed;

    /// <summary>Aligns one explicitly selected independent window with the workspace presentation area.</summary>
    /// <param name="workspace">Own WPF workspace.</param>
    /// <param name="area">Rectangular presentation area inside the workspace.</param>
    /// <param name="target">Verified independent native window.</param>
    /// <param name="processId">Expected target process identifier.</param>
    /// <param name="identityMatches">Read-only verification of the original executable and process creation time.</param>
    /// <param name="trace">Local lifecycle diagnostic sink.</param>
    /// <param name="stopped">UI notification after alignment stops.</param>
    /// <param name="presentationStatus">Nonfatal visibility status, without changing target placement.</param>
    internal VirtualWindowPresentation(Window workspace, FrameworkElement area, IntPtr target, int processId, Func<bool> identityMatches, Action<string> trace, Action<string> stopped, Action<string> presentationStatus)
    {
        this.workspace = workspace;
        this.area = area;
        this.target = target;
        this.processId = processId;
        this.stopped = stopped;
        this.presentationStatus = presentationStatus;
        this.trace = trace;
        this.identityMatches = identityMatches;
        workspaceHandle = new WindowInteropHelper(workspace).Handle;
        timer = new DispatcherTimer(DispatcherPriority.Normal, workspace.Dispatcher) { Interval = TimeSpan.FromMilliseconds(150) };
        timer.Tick += CheckAlignment;
        Trace("Initial candidate");

        if (workspaceHandle == IntPtr.Zero || GetWindowThreadProcessId(workspaceHandle, out uint owner) == 0 ||
            owner != (uint)Environment.ProcessId || !IsUsableTarget())
            throw new InvalidOperationException("Select a visible, enabled, independent, non-minimized application window.");
        if (GetForegroundWindow() != workspaceHandle)
            throw new InvalidOperationException("Return to Lockdown and Focus and choose Realign window.");
        if (IsTopmost(workspaceHandle) || IsTopmost(target))
            throw new NotSupportedException("Virtual embedding does not modify topmost windows.");
        if (!CompatibleDpi())
            throw new NotSupportedException("Virtual embedding requires both windows on the same monitor with compatible effective DPI.");

        IntPtr existing = CreateRectRgn(0, 0, 0, 0);
        if (existing == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        try
        {
            // A preexisting region could be owned by another presentation or window customization.
            if (GetWindowRgn(workspaceHandle, existing) != 0)
                throw new NotSupportedException("The workspace already has a custom window region.");
        }
        finally { DeleteObject(existing); }

        original = ReadBounds(target);
        var placement = new Placement { Length = Marshal.SizeOf<Placement>() };
        if (!GetWindowPlacement(target, ref placement))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        originalPlacement = placement;
        // Validate the aperture before making any changes to the selected window.
        var measured = Measure();
        trace($"Initial area: {measured.Area}; workspace: {measured.Workspace}; placement show={originalPlacement.ShowCommand}, flags=0x{originalPlacement.Flags:X}, normal={originalPlacement.NormalPosition}");
    }

    /// <summary>Starts the initial alignment after allowing native restore and geometry transitions to settle.</summary>
    /// <param name="cancellation">Cancellation tied to the selected workspace tab.</param>
    /// <remarks>Only one restore and one initial positioning request are issued. No retries force the target into place.</remarks>
    internal async Task StartAsync(CancellationToken cancellation)
    {
        VerifyStarting(cancellation);
        workspace.Closing += WorkspaceClosing;
        if (IsZoomed(target))
        {
            var placement = originalPlacement;
            placement.Flags = 0;
            placement.ShowCommand = 4; // SW_SHOWNOACTIVATE
            trace("Request nonactivating normal placement.");
            if (!SetWindowPlacement(target, ref placement))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            Trace("Immediately after normal placement");
            if (IsNormalTarget())
            {
                aligned = ReadBounds(target);
                restoredMaximized = true;
            }
            await Task.Delay(180, cancellation);
            VerifyStarting(cancellation);
            Trace("Normal placement settled");
            if (!IsNormalTarget())
                throw new InvalidOperationException("The application did not restore its normal window. Restore it manually and choose Realign window.");
            if (restoredMaximized && ReadBounds(target) != aligned)
                throw new InvalidOperationException("The application changed its restored bounds during startup. Realign from its normal window.");
            aligned = ReadBounds(target);
            restoredMaximized = true;
        }
        var measured = Position(initial: true);
        await Task.Delay(180, cancellation);
        VerifyStarting(cancellation);
        Trace("Initial position settled");
        VerifyPosition(measured.Area);
        var current = Measure();
        if (current != measured)
            throw new InvalidOperationException($"Workspace layout changed during alignment: requested {measured.Area}, current {current.Area}. Choose Realign window.");
        workspaceBounds = measured.Workspace;
        OpenRegion(measured.Area, measured.Workspace);
        VerifyOpening(measured.Area, measured.Workspace);
        PresentAboveWorkspace("Initial alignment");
        VerifyStarting(cancellation);
        VerifyPosition(measured.Area);
        VerifyHitTarget(measured.Area);
        lastForeground = GetForegroundWindow();
        presentationCheckPending = true;
        trace("Workspace opening and input target verified; rendered pixels are not inspected.");
        workspace.Activated += WorkspaceActivated;
        timer.Start();
    }

    /// <summary>Queues one nonactivating presentation adjustment when the user returns to the workspace.</summary>
    private void WorkspaceActivated(object? sender, EventArgs args)
    {
        if (!disposed && timer.IsEnabled)
            workspacePresentationPending = true;
    }

    /// <summary>Keeps a verified aligned target visually above the active workspace without giving it keyboard focus.</summary>
    /// <param name="reason">Explicit alignment or ordinary workspace activation that caused this single adjustment.</param>
    /// <remarks>Never called repeatedly to enforce stacking; no activation, size, position, topmost, parent or ownership change.</remarks>
    private void PresentAboveWorkspace(string reason)
    {
        if (GetForegroundWindow() != workspaceHandle)
            return;
        if (!regionOpen || !IsNormalTarget() || !CompatibleDpi() || IsTopmost(workspaceHandle) ||
            ReadBounds(target) != aligned)
            throw new InvalidOperationException("The selected application is no longer safely aligned.");
        bool above = IsAbove(target, workspaceHandle);
        trace($"{reason}: before stacking, target above workspace={above}.");
        if (!above)
        {
            // The foreground process may not be permitted to raise another process's window.
            // Try the ordinary nonactivating request, then inspect the actual result.
            bool raised = SetWindowPos(target, IntPtr.Zero, 0, 0, 0, 0, NoMove | NoSize | NoActivate | NoOwnerZOrder);
            trace($"Target raise request={raised}; above workspace={IsAbove(target, workspaceHandle)}.");
            // If Windows did not raise it, adjust our own window instead, but only when
            // lowering it cannot expose another visible window between the two surfaces.
            if (!IsAbove(target, workspaceHandle) && GetForegroundWindow() == workspaceHandle &&
                CanPlaceWorkspaceBelowTarget())
            {
                bool lowered = SetWindowPos(workspaceHandle, target, 0, 0, 0, 0, NoMove | NoSize | NoActivate | NoOwnerZOrder);
                trace($"Own workspace adjacency request={lowered}; target above workspace={IsAbove(target, workspaceHandle)}.");
            }
        }
        if (GetForegroundWindow() == workspaceHandle && IsNormalTarget() && ReadBounds(target) == aligned)
        {
            // Request an ordinary asynchronous paint, not synthetic input or synchronous
            // cross-process rendering. Some GPU-backed apps may still ignore a repaint.
            bool repaint = RedrawWindow(target, IntPtr.Zero, IntPtr.Zero, Invalidate | AllChildren);
            trace($"{reason}: repaint requested={repaint}; foreground=0x{GetForegroundWindow().ToInt64():X}; target above workspace={IsAbove(target, workspaceHandle)}.");
        }
        presentationCheckPending = true;
    }

    /// <summary>Checks relative native stacking using a bounded, read-only walk.</summary>
    /// <param name="upper">Window expected above the other.</param>
    /// <param name="lower">Reference window.</param>
    /// <returns>True if the upper window is observed above the lower window.</returns>
    private static bool IsAbove(IntPtr upper, IntPtr lower)
    {
        IntPtr current = lower;
        for (int index = 0; index < 512; index++)
        {
            current = GetWindow(current, PreviousWindow);
            if (current == upper)
                return true;
            if (current == IntPtr.Zero || current == lower)
                break;
        }
        return false;
    }

    /// <summary>Allows adjusting our own stacking only if no unrelated visible window would be exposed.</summary>
    private bool CanPlaceWorkspaceBelowTarget()
    {
        IntPtr current = workspaceHandle;
        for (int index = 0; index < 128; index++)
        {
            current = GetWindow(current, NextWindow);
            if (current == target)
                return true;
            if (current == IntPtr.Zero || current == workspaceHandle || IsWindowVisible(current))
                return false;
        }
        return false;
    }

    /// <summary>Reports observed stacking limitations without destroying a geometrically valid opening.</summary>
    private void CheckPresentation()
    {
        bool above = IsAbove(target, workspaceHandle);
        trace($"Settled presentation: target above workspace={above}; foreground=0x{GetForegroundWindow().ToInt64():X}.");
        if (!above && GetForegroundWindow() == workspaceHandle)
        {
            presentationLimited = true;
            presentationStatus("Window aligned; visibility may be limited while Lockdown is active. Use Refresh visibility or click the application.");
        }
        else if (presentationLimited)
        {
            presentationLimited = false;
            presentationStatus("Virtual embedding active. Click either surface to interact; expand controls for settings.");
        }
    }

    /// <summary>Explicitly retries visual presentation at unchanged geometry, without releasing the target.</summary>
    internal void RefreshVisibility()
    {
        if (disposed || suspended || GetForegroundWindow() != workspaceHandle)
            return;
        var measured = Measure();
        if (measured.Area != aligned || measured.Workspace != workspaceBounds || !IsNormalTarget() || ReadBounds(target) != aligned)
            throw new InvalidOperationException("The window or workspace moved. Choose Realign window instead.");
        VerifyOpening(measured.Area, measured.Workspace);
        PresentAboveWorkspace("Explicit visibility refresh");
    }

    /// <summary>Checks that the same explicit start is still current after yielding to the dispatcher.</summary>
    private void VerifyStarting(CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        if (disposed)
            throw new OperationCanceledException("Virtual presentation was released.");
        if (!IsUsableTarget() || !CompatibleDpi())
            throw new InvalidOperationException("The selected application changed state or DPI during alignment.");
        IntPtr foreground = GetForegroundWindow();
        if (foreground != workspaceHandle && foreground != target)
            throw new InvalidOperationException("Another window became active during alignment.");
    }

    /// <summary>Records one native state snapshot for this explicit alignment attempt.</summary>
    private void Trace(string stage) =>
        trace(stage + ": " + NativeWindowDiagnostics.Snapshot(target, processId, workspaceHandle));

    /// <summary>Checks the exact window identity and normal, usable top-level state.</summary>
    private bool IsNormalTarget() => IsUsableTarget() && !IsZoomed(target);

    /// <summary>Verifies independent window identity without excluding an initially maximized target.</summary>
    private bool IsUsableTarget() => identityMatches() && RunningApplications.IsCandidate(target, processId) &&
        IsWindowEnabled(target) && !IsIconic(target) && !IsTopmost(target);

    /// <summary>Allows compatible screen coordinates without changing either process's DPI awareness.</summary>
    /// <remarks>Mixed system/per-monitor awareness is allowed only on the same monitor at the same
    /// effective DPI. The resulting native rectangle is still checked before opening the aperture.
    /// Unaware contexts and cross-monitor alignment are intentionally not supported.</remarks>
    private bool CompatibleDpi()
    {
        IntPtr monitor = MonitorFromWindow(workspaceHandle, 0);
        if (monitor == IntPtr.Zero || monitor != MonitorFromWindow(target, 0))
            return false;
        uint dpi = GetDpiForWindow(workspaceHandle);
        if (dpi == 0 || dpi != GetDpiForWindow(target))
            return false;
        int workspaceAwareness = GetAwarenessFromDpiAwarenessContext(GetWindowDpiAwarenessContext(workspaceHandle));
        int targetAwareness = GetAwarenessFromDpiAwarenessContext(GetWindowDpiAwarenessContext(target));
        return workspaceAwareness is 1 or 2 && targetAwareness is 1 or 2;
    }

    /// <summary>Measures the requested area in screen pixels and validates it is safely inside the workspace.</summary>
    private (Bounds Area, Bounds Workspace) Measure()
    {
        if (!area.IsLoaded || !area.IsVisible || workspace.WindowState == WindowState.Minimized ||
            area.ActualWidth <= 0 || area.ActualHeight <= 0)
            throw new InvalidOperationException("The presentation area is unavailable.");
        var first = area.PointToScreen(new Point(0, 0));
        var last = area.PointToScreen(new Point(area.ActualWidth, area.ActualHeight));
        var requested = new Bounds((int)Math.Ceiling(first.X), (int)Math.Ceiling(first.Y),
            (int)Math.Floor(last.X), (int)Math.Floor(last.Y));
        Bounds outer = ReadBounds(workspaceHandle);
        // Keep the task toolbar, footer, window perimeter and recovery controls outside the opening.
        if (requested.Width < 240 || requested.Height < 160 || requested.Left < outer.Left ||
            requested.Right > outer.Right || requested.Top <= outer.Top + 24 ||
            requested.Bottom >= outer.Bottom - 24)
            throw new InvalidOperationException("The workspace has insufficient safe space for virtual embedding.");
        return (requested, outer);
    }

    /// <summary>Moves the target once after closing the opening and records the actual returned geometry.</summary>
    /// <param name="initial">Whether to request initial ordinary stacking behind the workspace.</param>
    /// <returns>Measured presentation and workspace rectangles.</returns>
    private (Bounds Area, Bounds Workspace) Position(bool initial)
    {
        CloseRegion();
        var measured = Measure();
        if (!IsNormalTarget() || !CompatibleDpi())
            throw new InvalidOperationException("The selected window is no longer compatible with alignment.");

        Bounds previous = ReadBounds(target);
        trace($"Position request: {measured.Area}; prior bounds: {previous}; initial={initial}");
        uint flags = NoActivate | NoOwnerZOrder | (initial ? 0u : NoZOrder);
        if (!SetWindowPos(target, initial ? workspaceHandle : IntPtr.Zero, measured.Area.Left, measured.Area.Top,
            measured.Area.Width, measured.Area.Height, flags))
            throw new Win32Exception(Marshal.GetLastPInvokeError());

        // Store the actual result, including an app-imposed minimum size, for conditional rollback.
        aligned = ReadBounds(target);
        moved = moved || aligned != previous;
        Trace("Immediately after positioning");
        return measured;
    }

    /// <summary>Checks actual geometry and window state before exposing the desktop opening.</summary>
    private void VerifyPosition(Bounds requested)
    {
        Bounds actual = ReadBounds(target);
        trace($"Position verification: requested={requested}; actual={actual}; initial result={aligned}");
        if (actual != aligned)
            throw new InvalidOperationException($"The window moved after the position request. Requested {requested}; actual {actual}.");
        if (actual != requested)
            throw new InvalidOperationException($"The application did not accept the requested bounds. Requested {requested}; actual {actual}. " +
                (actual.Width > requested.Width || actual.Height > requested.Height
                    ? "The application may enforce a minimum size. Use Compact view, collapse Application controls, or increase the available display area before choosing Realign window."
                    : "Choose Realign window after restoring the application to a normal window."));
        if (!IsNormalTarget() || !CompatibleDpi())
            throw new InvalidOperationException("The application changed state or DPI after positioning.");
    }

    /// <summary>Realigns an unchanged target after a workspace layout change.</summary>
    private void Align()
    {
        var measured = Position(initial: false);
        VerifyPosition(measured.Area);
        workspaceBounds = measured.Workspace;
        OpenRegion(measured.Area, measured.Workspace);
        VerifyOpening(measured.Area, measured.Workspace);
        if (workspacePresentationPending)
        {
            workspacePresentationPending = false;
            PresentAboveWorkspace("Workspace activation with layout change");
        }
        VerifyHitTarget(measured.Area);
        trace("Layout realignment succeeded.");
    }

    /// <summary>Subtracts the verified presentation rectangle from the workspace's own window region.</summary>
    private void OpenRegion(Bounds opening, Bounds outer)
    {
        IntPtr whole = CreateRectRgn(0, 0, outer.Width, outer.Height);
        IntPtr hole = CreateRectRgn(opening.Left - outer.Left, opening.Top - outer.Top,
            opening.Right - outer.Left, opening.Bottom - outer.Top);
        try
        {
            if (whole == IntPtr.Zero || hole == IntPtr.Zero || CombineRgn(whole, whole, hole, 4) == 0)
                throw new InvalidOperationException("Could not construct the workspace opening.");
            if (SetWindowRgn(workspaceHandle, whole, true) == 0)
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            // Windows owns the region after success; never delete that handle ourselves.
            whole = IntPtr.Zero;
            regionOpen = true;
        }
        finally
        {
            if (whole != IntPtr.Zero) DeleteObject(whole);
            if (hole != IntPtr.Zero) DeleteObject(hole);
        }
    }

    /// <summary>Checks that Windows retained the intended opening in our own native region.</summary>
    /// <param name="opening">Verified screen rectangle of the application.</param>
    /// <param name="outer">Workspace window rectangle.</param>
    private void VerifyOpening(Bounds opening, Bounds outer)
    {
        IntPtr region = CreateRectRgn(0, 0, 0, 0);
        if (region == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        try
        {
            int result = GetWindowRgn(workspaceHandle, region);
            int x = opening.Left - outer.Left + opening.Width / 2;
            int y = opening.Top - outer.Top + opening.Height / 2;
            bool centerExcluded = result != 0 && !PtInRegion(region, x, y);
            bool headerIncluded = result != 0 && PtInRegion(region, outer.Width / 2, 12);
            trace($"Region verification: type={result}; center excluded={centerExcluded}; header included={headerIncluded}");
            if (!centerExcluded || !headerIncluded)
                throw new InvalidOperationException("Windows did not retain the expected workspace opening.");
        }
        finally { DeleteObject(region); }
    }

    /// <summary>Verifies that a central point in the opening hits the selected top-level target, not the workspace or another application.</summary>
    /// <param name="opening">Verified presentation rectangle.</param>
    /// <remarks>This is an input routing check, not a rendered-image or capture test.</remarks>
    private void VerifyHitTarget(Bounds opening)
    {
        var point = new NativePoint { X = opening.Left + opening.Width / 2, Y = opening.Top + opening.Height / 2 };
        IntPtr hit = WindowFromPoint(point);
        IntPtr root = hit == IntPtr.Zero ? IntPtr.Zero : GetAncestor(hit, RootAncestor);
        trace($"Opening hit test: point={point.X},{point.Y}; hit=0x{hit.ToInt64():X}; root=0x{root.ToInt64():X}; expected=0x{target.ToInt64():X}");
        if (root != target && hit != target)
            throw new InvalidOperationException("The opening is not reaching the selected application. Another window or the workspace may cover it. Choose Realign window or desktop compatibility.");
    }

    /// <summary>Removes our region before changing geometry, showing dialogs or leaving the tab.</summary>
    private void CloseRegion()
    {
        if (!regionOpen)
            return;
        if (IsWindow(workspaceHandle) && SetWindowRgn(workspaceHandle, IntPtr.Zero, true) == 0)
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        regionOpen = false;
    }

    /// <summary>Realigns on workspace geometry changes only when the user has not moved the target.</summary>
    private void CheckAlignment(object? sender, EventArgs args)
    {
        if (disposed)
            return;
        try
        {
            if (!IsNormalTarget() || !CompatibleDpi() || !area.IsVisible || ReadBounds(target) != aligned)
            {
                Stop("Alignment ended because the application moved or changed state. Restore it normally, then choose Realign window.");
                return;
            }
            IntPtr foreground = GetForegroundWindow();
            bool returnedToWorkspace = foreground == workspaceHandle && lastForeground != workspaceHandle;
            lastForeground = foreground;
            if (returnedToWorkspace)
                workspacePresentationPending = true;
            if (foreground != workspaceHandle)
                workspacePresentationPending = false;
            if (foreground != workspaceHandle && foreground != target)
            {
                presentationCheckPending = false;
                if (!suspended)
                {
                    GetWindowThreadProcessId(foreground, out uint foregroundProcess);
                    IntPtr foregroundRoot = GetAncestor(foreground, RootAncestor);
                    trace($"Unrelated foreground: HWND=0x{foreground.ToInt64():X}; PID={foregroundProcess}; root=0x{foregroundRoot.ToInt64():X}");
                    // Start, snipping overlays and other applications may take foreground briefly.
                    // Close only our aperture. Do not restore, move, activate or restack the target.
                    CloseRegion();
                    suspended = true;
                    trace("Opening suspended; target placement preserved.");
                }
                return;
            }
            var measured = Measure();
            if (suspended)
            {
                // Returning to either existing window may reopen only the exact previously verified
                // aperture. A changed layout requires a new explicit alignment, never a foreground-driven move.
                if (measured.Area != aligned || measured.Workspace != workspaceBounds)
                {
                    Stop("Workspace layout changed while alignment was suspended. Choose Realign window.");
                    return;
                }
                OpenRegion(measured.Area, measured.Workspace);
                VerifyOpening(measured.Area, measured.Workspace);
                suspended = false;
                // Only returning to the workspace itself permits a single nonactivating
                // stacking adjustment. Returning to the target needs no adjustment at all.
                workspacePresentationPending = false;
                if (foreground == workspaceHandle)
                    PresentAboveWorkspace("Workspace return after suspension");
                else
                    presentationCheckPending = true;
                trace("Opening resumed at unchanged verified geometry; no size, move or focus request.");
                return;
            }
            if (measured.Area != aligned || measured.Workspace != workspaceBounds)
                Align();
            else if (workspacePresentationPending)
            {
                workspacePresentationPending = false;
                VerifyOpening(measured.Area, measured.Workspace);
                PresentAboveWorkspace("Workspace activation");
                // Input targeting is observable, but the compositor's pixels are not.
                VerifyHitTarget(measured.Area);
            }
            else if (presentationCheckPending)
            {
                presentationCheckPending = false;
                CheckPresentation();
            }
        }
        catch (Exception exception)
        {
            Stop("Virtual alignment unavailable: " + exception.Message);
        }
    }

    /// <summary>Stops observation and reports the reason; the view owns retryable cleanup.</summary>
    private void Stop(string message)
    {
        timer.Stop();
        trace("Alignment stopped: " + message);
        Trace("State at stop");
        stopped(message);
    }

    /// <summary>Closes the aperture during ordinary workspace shutdown, independently of view disposal.</summary>
    private void WorkspaceClosing(object? sender, CancelEventArgs args)
    {
        if (!disposed)
            Stop("Virtual embedding released for workspace exit.");
    }

    /// <summary>Closes the aperture and restores original bounds only when the target still matches our last assigned geometry.</summary>
    public void Dispose() => Release();

    /// <summary>Releases the geometry and optionally keeps the restored window behind the selected workspace on tab navigation.</summary>
    /// <param name="behind">The workspace HWND, or zero for ordinary desktop release.</param>
    internal void Release(IntPtr behind = default)
    {
        if (disposed)
            return;
        bool workspaceWasForeground = behind == workspaceHandle && GetForegroundWindow() == workspaceHandle;
        timer.Stop();
        Trace("Before release");
        CloseRegion();
        workspace.Closing -= WorkspaceClosing;
        workspace.Activated -= WorkspaceActivated;
        workspacePresentationPending = false;
        presentationCheckPending = false;
        timer.Tick -= CheckAlignment;

        // Do not override user moves, minimization, maximization, or a replacement window.
        if ((moved || restoredMaximized) && IsNormalTarget() && ReadBounds(target) == aligned)
        {
            if (restoredMaximized)
            {
                var placement = originalPlacement;
                if (!SetWindowPlacement(target, ref placement))
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                // Restoring maximized placement can activate the target. Navigation below
                // corrects only that transition, not an unrelated user foreground choice.
            }
            else if (!SetWindowPos(target, IntPtr.Zero, original.Left, original.Top, original.Width, original.Height,
                NoActivate | NoOwnerZOrder | NoZOrder))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        if (workspaceWasForeground && IsUsableTarget() && !IsTopmost(workspaceHandle))
        {
            IntPtr foreground = GetForegroundWindow();
            if (foreground == target)
            {
                // Recover our own foreground only when our placement restore displaced it.
                bool returned = SetForegroundWindow(workspaceHandle);
                trace($"Tab release: own foreground restoration={returned}.");
            }
            if (GetForegroundWindow() == workspaceHandle)
            {
                bool placed = SetWindowPos(target, workspaceHandle, 0, 0, 0, 0, NoMove | NoSize | NoActivate | NoOwnerZOrder);
                trace($"Tab release: behind-workspace request={placed}; workspace above target={IsAbove(workspaceHandle, target)}.");
            }
        }
        disposed = true;
        Trace("After release");
    }

    /// <summary>Reads current native screen bounds with an explicit failure check.</summary>
    private static Bounds ReadBounds(IntPtr window)
    {
        if (!GetWindowRect(window, out Bounds bounds))
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        return bounds;
    }

    /// <summary>Detects topmost windows without modifying their stacking band.</summary>
    private static bool IsTopmost(IntPtr window) => (GetWindowLong(window, -20) & Topmost) != 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds : IEquatable<Bounds>
    {
        internal int Left, Top, Right, Bottom;
        internal Bounds(int left, int top, int right, int bottom) { Left = left; Top = top; Right = right; Bottom = bottom; }
        internal int Width => Right - Left;
        internal int Height => Bottom - Top;
        public bool Equals(Bounds other) => Left == other.Left && Top == other.Top && Right == other.Right && Bottom == other.Bottom;
        public override bool Equals(object? obj) => obj is Bounds other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Left, Top, Right, Bottom);
        public override string ToString() => $"{Left},{Top},{Right},{Bottom} ({Width}×{Height})";
        public static bool operator ==(Bounds first, Bounds second) => first.Equals(second);
        public static bool operator !=(Bounds first, Bounds second) => !first.Equals(second);
    }

    /// <summary>Screen point for a native window hit test.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        internal int X, Y;
    }

    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(NativePoint point);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("gdi32.dll")] private static extern bool PtInRegion(IntPtr region, int x, int y);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr window, out Bounds bounds);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll", SetLastError = true)] private static extern int SetWindowRgn(IntPtr window, IntPtr region, bool redraw);
    [DllImport("user32.dll")] private static extern int GetWindowRgn(IntPtr window, IntPtr region);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr window);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool RedrawWindow(IntPtr window, IntPtr update, IntPtr region, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetWindowDpiAwarenessContext(IntPtr window);
    [DllImport("user32.dll")] private static extern int GetAwarenessFromDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowPlacement(IntPtr window, ref Placement placement);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPlacement(IntPtr window, ref Placement placement);

    /// <summary>Native WINDOWPLACEMENT in workspace coordinates; use only with placement APIs.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Placement
    {
        internal int Length, Flags, ShowCommand;
        internal int MinX, MinY, MaxX, MaxY;
        internal Bounds NormalPosition;
    }
    [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")] private static extern int CombineRgn(IntPtr destination, IntPtr first, IntPtr second, int mode);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr handle);
}
