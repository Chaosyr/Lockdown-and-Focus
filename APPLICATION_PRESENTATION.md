# Application presentation architecture

Native embedding remains the default; the new modes are alternatives, not a silent fallback.

| Backend | Interaction | Foreign window changes | On leaving tab |
| --- | --- | --- | --- |
| Native embedding | Real native input and window | Temporary parenting, styling and placement | Restore desktop window |
| Windows Graphics Capture | Read-only live image | None | Stop capture, clear image |
| Desktop compatibility | Ordinary Windows interaction | None | Leave the window alone |
| Virtual embedding (experimental) | Real native input through a workspace opening | Temporary normal-window geometry only | Close opening, restore original bounds if unchanged |

All four use the existing exact executable path, process creation time, and selected HWND verification. A single-instance launcher or multi-window app requires explicit window selection when the original launched process cannot provide a unique candidate. Mode changes release the previous presentation before adopting the new mode. A failed release remains a failure; never claim that a still-parented window is independent. Saved mode preferences are stored in hashed local files keyed by executable path and are independent of legacy CSV, task goals and history.

## Windows Graphics Capture implementation

The WPF application targets .NET 10 with Windows SDK projection 10.0.19041.0 (Windows 10 2004 minimum). The existing publish architectures and ZIP names remain unchanged. The capture backend obtains the selected HWND's GraphicsCaptureItem through documented interop, uses a BGRA D3D11 device (hardware then WARP fallback) and a two-frame free-threaded pool. The UI polls at about 8 Hz with one asynchronous SoftwareBitmap copy in flight, reuses pixel buffers and writes a WPF bitmap. The maximum frame area is 8,847,360 pixels. This first backend prioritizes bounded resource use and maintainability over high frame rate or zero-copy rendering. Resize recreates the pool after disposing the previous frame. Capture is explicit for each active view, stops when leaving, and never sends input, records frames or audio, captures a monitor, changes the app's parent, disables the OS indicator, or writes imagery to disk. Protected, minimized, inactive and HDR content may be unavailable or imperfect. A static image can have an old frame timestamp; do not treat it as proof of live activity.

References:
- https://learn.microsoft.com/en-us/windows/win32/api/windows.graphics.capture.interop/nf-windows-graphics-capture-interop-igraphicscaptureiteminterop-createforwindow
- https://learn.microsoft.com/en-us/uwp/api/windows.graphics.capture.direct3d11captureframepool.createfreethreaded
- https://learn.microsoft.com/en-us/uwp/api/windows.graphics.imaging.softwarebitmap.createcopyfromsurfaceasync
- https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/screen-capture

## Qualification gates

Build Debug/Release and publish all supported architectures. Verify a fresh Spotify process and a conventional native application in each mode. Validate taskbar activation and drag/resize after release, mode change while attached, explicit capture start, target closure, minimize/restore, resized capture, no frames, unsupported devices, protected content, multi-instance choice, close-to-tray, cancellation, graceful timeout, and exit. Confirm no capture remains active off-tab, no persistent foreign-window changes occur in the two nonnative modes, and no task state or recovery controls are lost. Measure CPU/GPU/memory during repeated captures; optimize the frame path only with evidence. The native Spotify restoration defect remains unresolved until Windows testing confirms otherwise.

## Experimental virtual embedding

The fourth mode uses a rectangular opening in Lockdown and Focus's own native window region (SetWindowRgn). The independent application is placed once immediately behind the workspace, aligned to the WPF presentation area using screen coordinates. The actual app is visible through the opening and receives ordinary input directly from Windows. No image capture, parent/owner/style changes, injected input, topmost changes, global shell changes or foreground enforcement. Native title bars and popups remain native. Visible, enabled, unowned, non-topmost windows are accepted; initially maximized windows are temporarily restored using their saved placement. Minimized windows require normal user restoration. Existing custom workspace regions, incompatible screen coordinates, inaccessible handles and insufficient area fail safely. A bounded UI timer checks alignment and workspace/target foreground state. Layout changes automatically realign an unchanged app, with the opening closed during geometry updates. A user-moved, minimized, maximized or closed app ends alignment; explicit Realign window can resume once the original window is restored. Unrelated foreground windows and native dialogs also end alignment; the user can explicitly restart. On release restore original screen bounds only if the target still occupies the last geometry assigned by this backend; do not undo the user's own moves or state changes. If a size request is refused, close the opening and restore the original bounds where safe. A region is never reapplied after disposal. This is an experimental geometry-based presentation, not guaranteed embedding; intervening windows, app size restrictions, DPI, and separate popups can affect it. The Windows taskbar and notification-area flyouts are not part of a selected application window and are not modified or globally hidden.

References: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowrgn and https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowpos .

An aperture is a genuine desktop opening, not a security boundary. Another window or a native system flyout can briefly be visible in it before the health check notices the changed foreground or geometry. No shell modification or click redirection is attempted. Exact executable and process creation identity are rechecked before every geometry operation. System-aware and per-monitor-aware windows may align on the same monitor at equal effective DPI, without changing either awareness context. Unaware windows, cross-monitor alignment and differing effective DPI remain unsupported. Actual bounds must still match before opening the region. An initially maximized target's saved WINDOWPLACEMENT is restored on release if the target remains unchanged; Windows may activate it when remaximizing. Deliberate user moves or state changes take priority.

### Native restoration regression

A desktop-parented HWND can still have WS_CHILD set after SetParent(null). Native restoration now checks GA_PARENT normalized against GetDesktopWindow rather than using GetParent, which can return a parent or owner depending on style. This allows the intermediate desktop-parented child state to proceed to saved style restoration. All shared window candidates explicitly reject WS_CHILD, even if their root is themselves. An untracked previously damaged window is not repaired by guessing its original style; quit and reopen the application normally, then select its fresh window. Source change is not a runtime certification.

### Initial virtual alignment diagnostics

Initial restore and sizing now run as a cancellable two-stage operation. A short 180-ms dispatcher yield follows each native transition before checking its settled state. The aperture remains closed until actual geometry, foreground eligibility and workspace layout are verified. No repeated sizing or activation requests are made. Copy window diagnostics includes the original status and a bounded in-memory trace of the initial candidate, placement flags, requested/actual bounds, state transitions, and rollback. Geometry changes observed after a request are conservatively rejected instead of forcing the app into position. The actual cause of Spotify's reported restore/rollback cycle remains unverified pending the next diagnostic.


### Activation and tab-navigation visibility

A successful region or hit test does not prove rendered pixels. Explicit alignment and ordinary workspace activation now inspect actual relative Z-order, request a nonactivating target raise only if needed, and may place the workspace itself immediately below the target if no unrelated visible window would be exposed. The next health tick observes stacking without issuing another request; the explicit Refresh visibility action can retry at unchanged geometry. An asynchronous invalidation requests ordinary repaint but does not guarantee GPU-backed content. No permanent topmost or keyboard focus enforcement is used. On tab navigation, virtual release conditionally restores the original placement and requests placement behind the workspace, correcting an activation caused by that restoration only if the workspace was foreground when release began. Explicit Release to desktop leaves normal desktop behavior. Unrelated foreground choices are respected. The prior paragraph describing unrelated foreground as ending alignment is superseded by the suspension behavior documented in README.
