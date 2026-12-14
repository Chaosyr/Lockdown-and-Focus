# Application presentation architecture

Native embedding remains the default; the new modes are alternatives, not a silent fallback.

| Backend | Interaction | Foreign window changes | On leaving tab |
| --- | --- | --- | --- |
| Native embedding | Real native input and window | Temporary parenting, styling and placement | Restore desktop window |
| Windows Graphics Capture | Read-only live image | None | Stop capture, clear image |
| Desktop compatibility | Ordinary Windows interaction | None | Leave the window alone |

All three use the existing exact executable path, process creation time, and selected HWND verification. A single-instance launcher or multi-window app requires explicit window selection when the original launched process cannot provide a unique candidate. Mode changes release the previous presentation before adopting the new mode. A failed release remains a failure; never claim that a still-parented window is independent. Saved mode preferences are stored in hashed local files keyed by executable path and are independent of legacy CSV, task goals and history.

## Windows Graphics Capture implementation

The WPF application targets .NET 10 with Windows SDK projection 10.0.19041.0 (Windows 10 2004 minimum). The existing publish architectures and ZIP names remain unchanged. The capture backend obtains the selected HWND's GraphicsCaptureItem through documented interop, uses a BGRA D3D11 device (hardware then WARP fallback) and a two-frame free-threaded pool. The UI polls at about 8 Hz with one asynchronous SoftwareBitmap copy in flight, reuses pixel buffers and writes a WPF bitmap. The maximum frame area is 8,847,360 pixels. This first backend prioritizes bounded resource use and maintainability over high frame rate or zero-copy rendering. Resize recreates the pool after disposing the previous frame. Capture is explicit for each active view, stops when leaving, and never sends input, records frames or audio, captures a monitor, changes the app's parent, disables the OS indicator, or writes imagery to disk. Protected, minimized, inactive and HDR content may be unavailable or imperfect. A static image can have an old frame timestamp; do not treat it as proof of live activity.

References:
- https://learn.microsoft.com/en-us/windows/win32/api/windows.graphics.capture.interop/nf-windows-graphics-capture-interop-igraphicscaptureiteminterop-createforwindow
- https://learn.microsoft.com/en-us/uwp/api/windows.graphics.capture.direct3d11captureframepool.createfreethreaded
- https://learn.microsoft.com/en-us/uwp/api/windows.graphics.imaging.softwarebitmap.createcopyfromsurfaceasync
- https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/screen-capture

## Qualification gates

Build Debug/Release and publish all supported architectures. Verify a fresh Spotify process and a conventional native application in each mode. Validate taskbar activation and drag/resize after release, mode change while attached, explicit capture start, target closure, minimize/restore, resized capture, no frames, unsupported devices, protected content, multi-instance choice, close-to-tray, cancellation, graceful timeout, and exit. Confirm no capture remains active off-tab, no persistent foreign-window changes occur in the two nonnative modes, and no task state or recovery controls are lost. Measure CPU/GPU/memory during repeated captures; optimize the frame path only with evidence. The native Spotify restoration defect remains unresolved until Windows testing confirms otherwise.
