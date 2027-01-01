# Use websites and desktop apps

[User guide](USER_GUIDE.md) · [Quick start](../README.md#getting-started) · [Help](TROUBLESHOOTING.md)

Choose where a tool runs, adjust reading preferences and recover a window safely.

<details>
<summary>In this chapter</summary>

- [Websites and desktop applications](#websites-and-desktop-applications)
- [Embedded websites](#embedded-websites)
- [Desktop applications](#desktop-applications)
- [Additional document windows](#additional-document-windows)
- [Retained workspace tabs](#retained-workspace-tabs)
- [Browser and application chrome](#browser-and-application-chrome)
- [Website appearance and quick ad blocking](#website-appearance-and-quick-ad-blocking)
- [Reading accessibility and saved website profiles](#reading-accessibility-and-saved-website-profiles)

</details>

## Websites and desktop applications

In the running-window picker, Ctrl+F focuses search and F5 refreshes discovery. Choose exact title or process ID to disambiguate documents. Repeated titles and multi-window filters use the full discovery snapshot. One per process retains the first selected visible document for each process in display order. Review the resulting selection before confirming.


## Embedded websites

WebView2 tabs provide back, forward, reload, configured resource home, read-only address, explicit address copy, zoom, tab-scoped mute and external-browser access. HTTP(S) popups open as tabs within the tab limit. Initialization and navigation failures are shown rather than treated as success.

Native dark preference and forced dark rendering are enabled initially, including popups. A visual-only fallback is used if the runtime does not support the forced dark command. Toggle **Force dark** for poorly rendered pages; protected documents, custom graphics, PDFs and cross-origin frames may not render as expected. Windows high contrast takes priority at initialization.

### Advertising controls

**Ads** in the embedded browser enables the built-in local filter by default. Its request rules block known advertising domains and matched subdomains, excluding document navigation and same-host requests. The cosmetic toggle hides recognizable advertising slots. Pause built-in blocking on this site adds a persistent domain exception. Reload manually if previously loaded or blocked content needs to be restored; changes never force a reload. The counter covers built-in blocked requests in the current navigation, not hidden elements or extension-blocked requests.

Use **Manage built-in filters…** to edit blocking domains, allowed resource domains and site exceptions in three separate tabs. Import, Save all filters, Cancel and validation feedback stay in the footer; all tabs share one draft. Import local plain-domain or hosts files, or the simple uBO rules `||domain.example^` and `@@||domain.example^`. Complex URL patterns, options, cosmetic and scriptlet rules are skipped and counted. The built-in list is maintained locally; there is no automatic list download. It is not a full uBlock implementation.

### Optional upstream uBlock Origin / Lite

1. Obtain an official Chromium release from [uBlock Origin Lite](https://github.com/uBlockOrigin/uBOL-home/releases) (recommended) or [uBlock Origin](https://github.com/gorhill/uBlock/releases), and extract the installable extension into a permanent local folder.
2. Open **Ads → uBlock Origin / Lite… → Install unpacked release…** and select its `manifest.json`.
3. Review the permission warning and confirm only if you trust the extracted extension. A recognized name is not a signature or authenticity check.
4. Use the extension manager to enable, disable or remove the installed extension. Reload pages manually when needed. Extension settings and installation are shared across this embedded WebView2 profile; they are not installed in your external browser.

WebView2's extension API and Chromium manifest support are runtime-dependent. The original Manifest V2 edition may be rejected. The app does not provide the upstream toolbar popup or settings dashboard, automatic extension updates, or automatic upstream asset acquisition. Keep the selected folder available. The built-in filter remains a separate fallback; its site exceptions do not disable an upstream extension. Disable the extension separately if necessary. First-party ads, framed documents, service-worker requests and unusual ad layouts may evade the built-in filter. Nothing here promises complete ad removal.

## Desktop applications

Open a configured tool and use **Launch and embed** or **Select application window…** from its compact action strip. The running-window picker prioritizes the search, matching window list and pinned confirmation/cancel controls. Expand executable details for the exact path, Filters and sorting for advanced matching and selection tools, or Selected window details for the process information and explicit clipboard actions. The disclosures retain their current selections and filters. Refresh windows takes a new snapshot. Only a selected result can be confirmed; filtering never selects a replacement. Select the exact project or document when a single process owns several windows. Changing the selected window releases the previous presentation first; cancellation preserves it.

Application controls starts collapsed to preserve the presentation area. Expand it to choose Native embedding, Virtual embedding (experimental), Graphics capture (preview) or Desktop compatibility, or open the separate additional-window, executable-identity and recovery/diagnostic disclosures. Remember for this executable saves only the presentation preference. The compact status line shows the full message in its tooltip and diagnostics report; failed presentations retain the detailed explanation in the central placeholder. See [Application presentation architecture](../APPLICATION_PRESENTATION.md) for detailed differences.

- **Refresh presentation** retries the selected backend. In virtual mode, **Realign window** explicitly retries geometry and **Refresh visibility** retries visual presentation without resizing an aligned target.
- **Release to desktop** restores independent desktop use. Switching to another workspace tab releases the hosted window as appropriate.
- **Close and relaunch…** requests normal closure and waits up to 30 seconds; **Cancel wait** stops waiting. Native save dialogs and background/multi-document processes may require manual action. No force quit is performed.
- **Copy window diagnostics** copies bounded local diagnostic data only when requested. It can help distinguish a geometry, restoration, activation or visibility failure. Do not infer the cause of a failed presentation from a single handle or hit test.

If native restoration or virtual presentation fails, use normal desktop access, a fresh application window, another mode or independent Windows recovery. Save work before testing.

## Additional document windows

If Word or another configured application opens a second document or instance, expand Application controls and choose **Open another window…**. Select the exact matching window to add a separate session-local tab; the original tab stays available. Selecting a window already represented by a tab returns to that tab. Closing an additional tab releases it without closing the document. Native application dialogs stay independent; **Show application dialog** becomes available for a detected related owned popup and requests normal activation. If Windows refuses or the dialog belongs to a helper process, use ordinary Windows switching or Release to desktop. Browser popups continue to open in their own bounded tabs.

For an explicit Word or PowerPoint launch, the workspace now registers all verified startup editor windows in the newly launched process as separate tabs (within the shared tab limit). The initial document stays in the configured tab and additional documents appear without switching focus. Discovery lasts up to 15 seconds while that view remains selected. Already-running instances, launcher handoffs, later documents and unrecognized windows still use Open another window; dialogs and slide shows remain independent.

**Open web link…** in Application controls lets you paste a copied HTTP(S) hyperlink into a temporary embedded browser tab. Closing the link tab returns to the previous tool when available. Ordinary hyperlink clicks inside native applications still use their own Windows browser integration; this does not change your default browser.

Excel workbook windows use the same bounded startup discovery as Word and PowerPoint. **Add open windows…** lets you review and select multiple additional existing documents in one operation; filter by title or process, refresh and select or clear visible results. Hidden filtered rows are excluded from confirmation; they appear as inactive tabs. The active document caption updates after Save As. Close and relaunch targets the selected window and only launches again if its process has exited; if sibling documents remain, use the selection controls. Background/script-created browser popups open inactive, while a user-triggered popup from the selected browser opens as the current tab.

## Retained workspace tabs

Each task now retains its toolbar order, open resource descriptors, temporary browser addresses and additional document labels locally, independently of history. On starting that task again, tabs are restored lazily; choose one or use Resume last tab on Task home. The last HTTP(S) address is restored, with the original configured Resource home still available. Browser page memory, forms, back/forward history and opener relationships are not serialized. Additional native document tabs retain their name and executable, not a live HWND, and require explicit selection of the matching window. No program or capture starts automatically. Tab manager distinguishes loaded and retained tabs; closing a retained temporary tab removes its descriptor, while closing a configured view clears its saved address and keeps its resource. The Configuration, Task home and Focus desk buttons remain outside the scrolling resource strip. Current task CSV remains authoritative for configured resources. Saved URLs (including ordinary query strings) and document labels are local plaintext; close views you do not want retained. Embedded URL credentials are excluded.

Workspace pixel-based lists and panels use proportional vertical wheel deltas (32 DIP per full detent); partial touchpad movements no longer become full notches on these surfaces. Editors, browser pages, hosted windows and modifier gestures retain native behavior. The resource strip supports left/right touchpad gestures delivered as Windows horizontal wheel messages, horizontal tilt wheels, ordinary/Shift+mouse wheel over the strip and horizontal touch panning. Small wheel movements scroll proportionally. Fixed navigation and the Tabs manager stay stationary; scrolling does not change the selected tool or tab order. Driver-specific gestures must be delivered to the workspace; use the scrollbar or Shift+wheel if necessary.

Website tabs display the current page's actual favicon from WebView2 when available. Previously observed origin icons are cached locally (up to 128 icons); unvisited pages use the configured icon or globe until opened. Drag the separator to the right of a resource tab to resize it between 96 and 640 DIP; double-click the separator to return to automatic sizing (up to 260 DIP). Widths are retained with task tab order. Drag the tab itself to reorder.

## Browser and application chrome

The embedded browser exposes loading state, Stop, direct URL copying, bounded zoom controls and per-tab mute in its toolbar. The application view keeps status separate from wrapping recovery actions and reports clipboard success or failure without replacing diagnostics. Neither changes navigation policy, native hosting or release.

## Website appearance and quick ad blocking

Block ads changes the existing built-in global setting across tabs; the adjacent Ads menu still shows effective site status and exceptions, cosmetic settings, counts and independent extension controls. Reload manually if needed. Force dark toggles the current tab or existing exact-origin override. Dark settings allows automatic Chromium rendering with a reversible CSS fallback, explicit CSS inversion, brightness/contrast (50–150%), sepia/grayscale (0–100%), and an optional exact-origin override in the current tab. Apply commits the draft; Cancel changes nothing; Use tab default removes the override. Reset sliders returns neutral adjustments. Overrides last until the view closes and are not a browsing log. Turning off removes our stylesheet and forced rendering, not the shared native dark preference. High contrast suspends these controls; page-level CSS filters may affect media, fixed-position layouts or complex pages and are not Dark Reader's full engine.

## Reading accessibility and saved website profiles

Accessibility… independently adjusts document and code fonts, root text and code scale, paragraph/code/heading line height and spacing, link underlines, keyboard focus outlines, CSS motion reduction, image opacity, reading-direction alignment and an optional reading ruler. Website default leaves that adjustment unchanged. Comfortable reading and Reduced motion are editable presets; Reset all resets the draft, Apply commits it, and Cancel discards it. The CSS affects the top-level page only, may not affect fixed-size text, and does not disable every scripted animation or video. Browser zoom remains available. The reading ruler starts Off and offers a Line guide or Paragraph emphasis mode independent per site. Line guide draws a movable CSS-only band at 10–90% of the top-level viewport with no pointer interception; Paragraph emphasis dims paragraphs except the one under the pointer or keyboard focus. Both are reversible presentation styles, do not edit page data or run in frames or foreign windows, and are removed when set to Off. Page styles and high contrast may limit visibility. Dark settings offers optional light-mode filters and a local-hour dark/light schedule (equal endpoints use manual mode). Manually toggling Force dark disables the temporary schedule. Website profiles… saves the current exact HTTP(S) origin's appearance and reading settings explicitly, provides search, removal and temporary override reset. Saved settings are stored locally in browser-site-profiles.json; opening a website does not create a profile or log a visit. Existing tabs pick up applicable changes on navigation or a bounded periodic refresh unless a temporary override takes precedence. Light preference uses browser emulation and CSS where supported; it does not guarantee inversion of authored dark themes. Windows high contrast takes precedence over color adjustments.

[Return to the guide](USER_GUIDE.md)
