# Application presentation architecture

[README](README.md) · [User guide](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/docs/USER_GUIDE.md) · [Testing](TESTING.md)

Lockdown and Focus offers four explicitly selected application presentation modes. Native embedding remains the default. Alternatives are not silent fallbacks and catalogue entries are not claims of compatibility.

| Backend | Interaction | Foreign window changes | Leaving the tab |
| --- | --- | --- | --- |
| Native embedding | Native input inside the hosted HWND | Temporary parent, style and placement changes | Restore ordinary desktop window |
| Virtual embedding (experimental) | Ordinary native input through an opening | Temporary independent-window geometry; bounded ordinary stacking | Close opening and conditionally restore placement |
| Windows Graphics Capture (preview) | Read-only live image | No parent/style/geometry changes | Stop capture and clear image |
| Desktop compatibility | Ordinary Windows interaction | None | Leave independent window alone |

## Shared lifecycle and identity

All four backends rely on exact executable path, process creation identity and the selected HWND. Where a launcher hands off to another process, or a process owns multiple document/project windows, the operator explicitly chooses a matching window. Do not acquire an unrelated window by name, attach splash screens automatically or guess which document the operator intended.

Application controls provide launch, selection, refresh, release, explicit mode preference and graceful close/relaunch. The previous mode is released before changing modes. A failed native restoration is an error, not proof that the HWND is independent. Normal navigation can be refused when restoration fails; cleanup failures do not veto emergency recovery or exit. Pending attachment/relaunch work is cancelled before disposal. External processes are not force-killed. A graceful close can wait up to 30 seconds and be cancelled; native save dialogs may require manual interaction.

Mode preferences are hashed local records keyed by executable path, not by display name or task. Remembering a mode is not permission to begin capture automatically.

## Native embedding

The native host temporarily parents a verified compatible HWND into its WPF presentation surface. It saves original native parent, styles, placement and geometry and attempts to restore them on release, navigation, mode change, task switch, session end, exit or partial failure.

Restoration verifies the resulting top-level state, including normalized desktop parent, root/owner and child-style state. A desktop-parented HWND can still have WS_CHILD after SetParent(null); restoration must allow the intermediate tracked state to proceed to style restoration. An untracked damaged child window must not be repaired by guessing its prior style. Use a freshly reopened application.

A brief hide/show transition is used during reparenting/restoration to refresh taskbar eligibility; visibility recovery is attempted on failure. Normal release uses nonactivating placement where possible, preserves originally maximized placement and may request one ordinary behind-workspace stacking adjustment for navigation. Foreground displaced by its own restore may be corrected only when the workspace was foreground at the start. No later activation is intercepted. Final exit and graceful relaunch do not request behind-workspace stacking.

Cross-process parenting can affect input queues and DPI behavior. Single-instance launchers, elevated processes, modern app architectures, native dialogs and popup windows can limit compatibility. Native restoration is best effort; process crashes cannot guarantee cleanup. The earlier Spotify shell activation/restoration reports still require targeted reproduction on a fresh process. Do not treat a successful reparenting call as evidence of native interaction or restoration.

## Virtual embedding (experimental)

Virtual presentation aligns one independently managed desktop window to a transparent rectangular opening in the workspace's own native region. It uses genuine native window input, not capture or forwarded clicks. It does not reparent, restyle, change ownership or topmost status, or alter shell/taskbar controls.

### Alignment and health checks

The target must be visible, enabled, independent, unowned and non-topmost. An initially maximized target can be temporarily restored with its original placement saved; a minimized target must be restored normally by the user. Same-monitor system-aware and per-monitor-aware combinations are supported only at equal effective DPI. Incompatible coordinates, existing custom workspace regions, differing effective DPI, cross-monitor alignment, inaccessible HWNDs or insufficient space fail safely.

The application-controls expander collapses before measuring the presentation area. A bounded layout-settling wait and cancellable restore/size transitions verify the actual geometry before opening the region. Applications that enforce minimum dimensions may require compact view, smaller workspace settings or a larger display; refusal is reported rather than overriding their constraints. Workspace layout changes may realign an otherwise unchanged target, with the opening closed during geometry changes.

A bounded timer verifies the target's identity, geometry, workspace region and foreground eligibility. Deliberate moves, minimize/maximize, closure and incompatible geometry invalidate alignment. Temporary unrelated foreground (including Start or screen-snipping UI) instead suspends only the workspace opening without restoring or moving the application. Returning to either verified window may resume the unchanged opening; unrelated windows are not manipulated.

### Visibility and release

Opening verification and a center-point hit test confirm geometric/input conditions, not the compositor's rendered pixels. On explicit alignment or an ordinary workspace activation, the backend may make one nonactivating ordinary stacking adjustment of the exact target. If necessary, it can adjust the workspace immediately adjacent to the target only when no unrelated visible window would be exposed. Actual relative Z-order is inspected, and an asynchronous repaint may be requested. This is not continuous stacking enforcement or input capture. The next health check records observed stacking without repeatedly raising the window.

**Refresh visibility** explicitly retries presentation at unchanged geometry. **Realign window** restarts alignment when the target is normally available. Release closes the opening before conditionally restoring original placement; user-initiated moves and state changes take priority. Navigation may request placement behind the workspace; explicit desktop release leaves normal desktop behavior. The region is not reapplied after disposal.

The aperture is not a security boundary. An intervening window or system flyout may be briefly visible. Separate native popups, GPU rendering/occlusion, application-specific minimum sizes and unusual DPI conditions can prevent correct presentation. Verify actual pixels and interaction manually.

## Windows Graphics Capture (preview)

The app targets .NET 10 with Windows SDK projection 10.0.19041.0. Capture obtains a GraphicsCaptureItem for the verified selected HWND via documented interop. The backend uses BGRA D3D11 (hardware, then WARP fallback), a two-frame free-threaded pool, approximately 8-Hz UI polling, at most one asynchronous SoftwareBitmap copy in flight, reusable pixel buffers and a WPF bitmap. Maximum frame area is 8,847,360 pixels. Resize recreates the pool after disposing the prior frame.

Capture is a read-only preview. It requires an explicit start for the active view and stops on tab change, release, target closure or exit. It never forwards input, captures audio or a monitor, disables the OS indicator, records frames or writes imagery to disk. Protected, minimized, inactive or HDR content may be unavailable or imperfect. An old frame timestamp is not evidence of current activity. Profile CPU/GPU/memory before optimizing.

## Desktop compatibility

This mode leaves the selected application as an ordinary independent Windows window. It does not mutate foreign parent, style or placement. Use it when native or virtual hosting is unnecessary or unreliable, or when normal external interaction is preferable. Windows recovery and native accessibility remain independent in all modes.

## Diagnostics and troubleshooting

Use **Copy window diagnostics** after initial selection, presentation, release or a failed refresh. The bounded local report includes available before/after/current HWND topology, style, visibility, bounds, DPI context, GUI-thread state and virtual transition trace. It excludes titles, paths and input content; sharing is explicit. A diagnostic snapshot does not establish input-queue attachment, pixel visibility or app compatibility.

For reproducible native/virtual failures, compare a fresh target against a never-hosted control. Record the exact Windows version, app/runtime version, mode, DPI and monitor, initial placement, requested versus actual bounds, foreground transitions, status and restoration outcome. Try direct desktop release or another presentation mode without terminating unsaved work. See [TESTING.md](TESTING.md) for the complete qualification checklist.

## Platform references

- [SetParent](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setparent)
- [SetWindowRgn](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowrgn)
- [SetWindowPos](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowpos)
- [Windows taskbar](https://learn.microsoft.com/en-us/windows/win32/shell/taskbar)
- [GraphicsCaptureItem interop](https://learn.microsoft.com/en-us/windows/win32/api/windows.graphics.capture.interop/nf-windows-graphics-capture-interop-igraphicscaptureiteminterop-createforwindow)
- [Free-threaded frame pool](https://learn.microsoft.com/en-us/uwp/api/windows.graphics.capture.direct3d11captureframepool.createfreethreaded)
- [SoftwareBitmap surface copy](https://learn.microsoft.com/en-us/uwp/api/windows.graphics.imaging.softwarebitmap.createcopyfromsurfaceasync)
- [Windows screen capture](https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/screen-capture)

The [pre-consolidation presentation document](https://github.com/Chaosyr/Lockdown-and-Focus/blob/277a9a145eeb79a5d7ecf0eebf87aabbe5809fe5/APPLICATION_PRESENTATION.md) retains the earlier investigation narrative. Where historical descriptions disagree with this guide, the current implementation takes precedence.

### Custom title-bar compatibility

Owner reported double-clicking the title bar of natively hosted Microsoft Word restores the fullscreen workspace to a smaller window. The exact message route is unverified. Native attachment now also clears the temporary child window's desktop system-menu/minimize/maximize-box style bits, restoring the saved original style on release. Custom-drawn captions may ignore these flags. A Restore fullscreen action appears if the workspace enters Normal state; it acts only when explicitly clicked, without automatically maximizing, intercepting system commands, or changing recovery. Explicit diagnostics include the workspace's own native state. Use Virtual embedding or Desktop compatibility if Word's custom frame still misbehaves.

### Additional document windows and native popups

WebView2 HTTP(S)/about:blank popups retain their opener context in a session tab; page-requested close removes the tab. Native modal dialogs remain ordinary application-owned windows, never reparented or treated as separate tools. The selected application view detects visible enabled same-process popups through a bounded owner chain, with an explicit Show application dialog action for ordinary activation (Windows may refuse it). Unowned/helper-process dialogs remain accessible through ordinary desktop controls or Release to desktop. Standard Win32 dialog-class windows are excluded from document selection. Custom unowned windows cannot reliably be classified automatically.

Open another window opens the exact-executable picker for a separate session-local document tab, including another Word window in the same process or a separate verified process. It never launches or automatically acquires a new instance, does not alter the task CSV, and keeps the original tab. Existing selected document identities are reused rather than acquired twice. Additional tabs share the existing 32-tab bound; closing one releases its presentation and removes its temporary toolbar button, without closing the document. Saved non-native presentation modes still require explicit start/realign. No background foreground enforcement or automatic popup embedding is introduced.

### Office startup document discovery

An explicit Word or PowerPoint launch now collects every verified visible independent enabled editor frame in the newly launched exact executable/process identity, using OpusApp and PPTFrameClass respectively. The initial set settles for two seconds within a 15-second startup window; the foreground candidate (or first enumerated candidate) becomes the original tab, with its document caption shown in the application view. All other eligible frames become inactive session-local tabs without native mutation or activation. The existing selected-view health check collects late arrivals until the deadline; navigation/release cancels discovery, and already registered handles are not reopened automatically. The shared 32-tab limit applies. Pre-existing processes, launcher handoffs, unrecognized classes, dialogs and presentation/slideshow windows are not automatically acquired. Use Open another window for those independent documents or later arrivals. Capture/virtual modes retain explicit presentation consent on sibling tabs. No generic automatic attachment or process-wide close is introduced.

### Native application hyperlinks

Native application HTTP(S) clicks normally use the Windows default browser, not WebView2 NewWindowRequested. The application does not install a URL handler, alter browser associations, inject code or intercept foreign processes. Open web link in Application controls accepts an explicitly pasted HTTP(S) URL and creates a temporary browser tab with ordinary release-aware navigation, shared WebView2 profile, existing restrictions and tab bounds, dynamic title and close cleanup. The original document remains available. Direct native-click redirection is not implemented; browser-originated popups retain their existing opener behavior.

### Shared document integration follow-up

Excel joins Word and PowerPoint in bounded direct-launch editor discovery using the XLMAIN frame class. Office manual document selection also checks the editor class and enabled state, excluding known slideshow/popup frames; other applications retain ordinary independent-window eligibility. Add open windows offers a reviewed multi-selection of untracked exact-executable documents as inactive session tabs, including later arrivals and already-running instances. Active Office/additional document captions refresh after Save As without changing the selected HWND; configured labels are preserved, with the current caption in the tooltip. Close and relaunch waits for the selected HWND rather than waiting thirty seconds for unrelated sibling documents to close; if the process remains alive after a brief shutdown allowance, report that state and do not launch another instance or silently select another document. Browser popups verify their opener still belongs to the session and only select a popup automatically for a user-initiated request from the selected browser; script/background requests retain their opener in inactive tabs. The HTTP(S) paste-link action remains the native hyperlink fallback.

### Owner-reported Office ribbon issue

The owner reports working ribbon input in virtual embedding but mostly unresponsive native Word controls, plus title-bar double-click restoring the workspace. The supplied snapshot shows an enabled and visible hosted child with equal System DPI and the workspace HWND recorded as active/focused when diagnostics were copied. This does not establish the precise input route. Native mode now offers a quick explicit Try virtual embedding action for the same verified document, visible Release to desktop, a disabled-window notice and read-only GUI focus/capture/menu-owner ancestry diagnostics. No forced focus, input forwarding, foreign subclassing, EnableWindow or system command interception is introduced. Existing executable-specific preferences remain unchanged. Actual native ribbon correction is not claimed.
