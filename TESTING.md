# Testing and qualification

[README](README.md) · [Architecture](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/APPLICATION_PRESENTATION.md) · [Development guide](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/docs/DEVELOPMENT.md)

This is the current verification matrix, consolidated after the owner-authorized workability merge on December 14, 2026. The previous detailed chronological checklist is preserved [at the merge baseline](https://github.com/Chaosyr/Lockdown-and-Focus/blob/277a9a145eeb79a5d7ecf0eebf87aabbe5809fe5/TESTING.md). Pending checks below are requirements, not claims of execution.

## Evidence and current status

| Evidence | Status |
| --- | --- |
| Owner's initial project testing | Windows 11 25H2 / .NET 10; applies to the original implementation. |
| Owner-reported revised workspace | Earlier local builds launched, ordinary and emergency exits worked, history recorded sessions, and the owner used the Focus desk for reading. Exact build hashes were not supplied for the screenshots. |
| Reported Release compilation failure | Rider / SDK 11.0.100-rc.3 reported CS1503 in EditorRowDrag and CS4014/CS9191 warnings. Source fix `8478f91`; owner subsequently confirmed launch. |
| Virtual presentation | Owner observed successful alignment and later a gray surface during workspace activation and a foreground issue on navigation. Source mitigation exists; full compatibility remains unqualified. |
| Theme catalogue | Independent calculation over all 312 text/accent/surface pairs for 52 presets: lowest 5.72:1 overall, 5.81:1 in Researcher. This is not a WPF rendering test. |
| Exit duration | Owner reported fractional seconds; source correction `bf1af48` shares whole-second formatting. Owner authorized main merge. |
| Build, regression, packaging and manual matrix at merged HEAD | Independent execution not established. No CI runs or statuses were reported during merge. |

The source revision was merged through PR #1 at `277a9a1`; this documentation-only reorganization does not change that implementation. Record actual results and exact commits separately from owner acceptance. Do not mark a platform or application certified based on screenshots, catalogue membership, successful alignment or a model test alone.

## 1. Build and package

- [ ] On Windows with .NET 10 SDK and WebView2 Runtime, build Debug and Release; run `dotnet run --project Tests/FocusTasks.Tests.csproj`.
- [ ] Execute the existing Build.bat for Release and Debug. Verify x64, x86 and ARM64 self-contained ZIPs, original filenames/directories, README, TESTING and LICENSE, error handling and appropriate-architecture runtime behavior.
- [ ] Record SDK, OS, WebView2 runtime, architecture and exact commit. Distinguish model tests from WPF and Win32 manual verification.

```cmd
dotnet build "Lockdown and Focus.csproj" -c Debug
dotnet build "Lockdown and Focus.csproj" -c Release
dotnet run --project Tests/FocusTasks.Tests.csproj
Build.bat Release
Build.bat Debug
```

## 2. Recovery, lifecycle and voluntary session behavior

Test these first using disposable work and a harmless app.

- [ ] Normal close/Alt+F4, Exit, End session, cancellation and correct/incorrect ordinary typed statements; statement remains fixed while typing, varies on reopening, handles punctuation/braces in names.
- [ ] Exit review with empty/partial/complete goals and checklist, optional note and parked thoughts; return to task without state loss. No completion, wait or successful storage requirement.
- [ ] Direct task-independent Emergency exit, Ctrl+Shift+F12 when WPF has focus, no-task exit, correct/incorrect/cancelled emergency statement, emergency from ordinary review and verification, independent Windows Task Manager/accessibility/secure sign-in.
- [ ] Failed native restoration, incompatible application, pending attachment or relaunch, failed checkpoint write and failed note save cannot veto emergency exit. Normal cleanup cancels work and attempts restoration before disposing hosts; external processes remain alive.
- [ ] Verify foreground-only optional shortcut filtering and browser-local restrictions, unlisted input, outside-workspace pass-through and independent Windows recovery. Explicit release updates cached and newly opened tabs, remains released through same-task navigation/reload and resets only on a new session.
- [ ] Verify optional extended shortcut profile and standalone Windows-key preference independently, off by default and applied only on new sessions. Check modifier combinations, taps, repeat, foreground changes, release, Windows recovery and accessibility; no stuck modifier/unexpected typing. Best effort, not a shell-security boundary.
- [ ] Startup is off initially; opt in before a session, verify in-app preference stays unavailable during the session and after release, remove it after ending; sign out/in enabled and disabled. Windows startup controls independently remove it; removed entry is not recreated; no automatic session or relaunch.

## 3. Task configuration, selection and navigation

- [ ] No Contexts.csv shows samples; mixed valid/malformed rows retain valid tasks with line diagnostics; raw repair, valid save, backup, reload, malformed/empty save rejection, read-only directory and external edit conflict.
- [ ] Structured editor: add/remove/edit/reorder tasks and resources, icon browsing, web shortcuts, direct save, Cancel, CSV round trip with commas, semicolons and quotes, long paths and names. Drag tool rows without losing edits; arrows remain available. Active definition changes only on next new session.
- [ ] Display name fallback Someone, whitespace, personalization preview and original placeholder. Search mixed-case partial names, Ctrl+A, paste/backspace, no matches, Clear, select by mouse/keyboard, retain a visible selection, no replacement when hidden, Enter in search never starts a task, personalized preview/tool list and pinned confirmation at narrow/wide sizes. Arbitrary text cannot start a task.
- [ ] Last task remembered after explicit start, not highlight/cancel; deleted/renamed task fallback, corrupt/missing preference, older history fallback, history-disabled and cleared-history cases. No automatic session.
- [ ] Start with zero, one and many tools. Test Configuration, Task home, Focus desk, Resume last tool, Previous tool, Refocus, cached browser state, closing active/background popup and last tab, reopening configured resources. No session reset on same-task confirmation/name/reload, no disposed view resumed.
- [ ] Switch tasks with pending native work; confirm/cancel, release previous presentation before showing selector or next session, retain each task's progress separately. Failed native release remains a visible error.

## 4. Focus aids, persistence and history

- [ ] Goal validation, zero target, overcompletion, count boundaries (0–1,000,000), +1/+5/−1 and reset count. Goal and checklist indicators independent. Objective edit/cancel/clear, first unchecked fallback; no unrelated reminder changes.
- [ ] Add/remove/check/undo steps, duplicates, first/middle/last order with arrows and drag grips, boundary/no-op/outside/cancelled drop, keyboard focus. Save checkpoint retains exact order and ticks; Cancel preserves original.
- [ ] Save and explicitly load reusable unchecked template, empty template, explicitly empty retained checklist not resurrected. Reset all ticks and Clear parking lot affect draft until Save.
- [ ] Quick capture, long unrestricted text, copy/export, local retained notes and clearing; quick actions save immediately. Save a partially complete task with duplicate checklist descriptions, numerical count and notes; switch, end, restart and verify exact restoration per task, even with history off. Corrupt/read-only storage reported; unrelated task unaffected.
- [ ] Legacy preset/template fallback, independent handoff save/delete and precedence, saved defaults exclude completion and consent; checkpoint excludes clocks, active break/sprint and history consent. Case-insensitive task key and rename behavior.
- [ ] Check-in 15/25/45/60 minutes, disable, due acknowledgment/defer five minutes, goal completion/reopen, unrelated edits preserve deadline. Edit interval during break and resume; only correct break adjustment applied.
- [ ] Start/cancel/finish each sprint (2/5/10/15/25/45 and custom), switch tools, break pauses non-break time, resume, same-task continuation, new-session reset; no modal completion or forced exit. Voluntary break suggestions and durations; resume starts a new interval.
- [ ] Footer, Focus desk, exit review and history duration formatting: zero, negative, fractional, 24+ hours; reported `0:13:17.8932648` displays `0:13:17`. Total elapsed, non-break, break and interval remain distinct.
- [ ] History off by default, explicit current/default opt-in, immediate checkpoint, relevant action updates and periodic 30-second writes; live viewer refresh about five seconds. Finalization replaces one record. Forced termination labels last checkpoint interrupted; unknown process identity unfinalized; legacy/corrupt data, duplicates, multiple instances, more than 200 entries.
- [ ] History totals: durations 1:40:43, 0:16:03, 0:15:02, 0:05:32, 0:06:28, 0:03:45 total 2:27:33 elapsed and 2:27:31 non-break with two seconds of breaks. Current checkpoint replaces saved ID; no fabricated inter-session time.
- [ ] Revoke current recording, delete history, preserve future default and retained task content; notes/display names/browsing/input absent from history. Errors visible; compact history shortcut remains hidden unless needed and available via Configuration.

## 5. Interface, themes and accessibility

- [ ] Tab visibility: hide/show unopened, loaded, retained, active, pinned, configured, temporary browser and additional native document tabs. Verify the button and its resize separator collapse together, active view does not change, hidden pins are suppressed but retained, home remains an alternate resource entry point, hidden current tool is identified in the Tabs tooltip, and the manager stays accessible with all tabs hidden. Restore from the Hidden filter or Show all. Verify hidden open views retain the existing open limit, close semantics, release behavior and resume target; restart and switch tasks; confirm legacy descriptors default to visible and newly configured resources are visible.
- [ ] Tab manager layout: combine view/visibility filters and text search, bulk select only results, hide/show mixed selections, inspect selected exact targets, restore after filtering without fallback selection. Reorder through the manager in full order, drag and Ctrl+Shift+arrow between visible toolbar neighbors with hidden entries between them; verify full saved order, widths and separators, no implicit view changes. Test small work area, high DPI, high contrast and long resource names.

- [ ] Filter tasks while an unsaved draft is active; switching or hiding a draft retains its edits and does not select another task automatically. Clear the filter, select the prior task and confirm its values and tool order. Reordering tasks is unavailable while filtering; tool arrows disable at list boundaries. Add a tool and verify it scrolls into view and focuses its name. Validate, edit again and verify stale validation feedback is replaced. Enter in a task field does not save; Save tasks still validates all drafts.
- [ ] Tab manager state filters (Loaded, Retained, Not open, Pinned), search/clear, empty results, selected-count hint, hidden multi-selection exclusion, double-click a row vs empty space, group form focus and cancellation. Verify filtering never switches tabs or substitutes another resource for a hidden selection.
- [ ] Executable search: filter accumulated paths without launching or searching again, preserve only visible selection, clear filter, change filename to invalidate old paths and status, Enter to search exact name, cancel during discovery and verify explicit final path checks. Catalogue reset clears both filters without selecting an unrelated entry.

- [ ] Popup consistency: small and large owner windows, high DPI, non-default palette/fonts, high contrast, long text, scroll body independently of footer, Escape and cancel; exercise writer tools, URL entry, quick notes, page names, audio download consent (No/Escape must not download), exit review and verification (including emergency action). No changes to native file pickers.
- [ ] Task editor: switch Details/Work tools and resize across 800 DIP with unsaved edits; select, add, delete and reorder tasks; add named HTTP(S) website, reject malformed input, cancel without a row; use catalogue, exact executable discovery and Browse (cancel leaves draft unchanged); add manual entry and presets; edit/remove/drag/reorder rows, switch tasks and return, validate without writing, Save/Cancel and invalid CSV handling. Verify no application is launched by editing.

- [ ] Centered integrated toolbar, Configuration gear, default 28-DIP icons, separators, selected state, many-tool overflow, popup insertion/removal, keyboard access and missing-icon fallback. Existing/new tabs honor icon sizing/visibility; dynamic labels remain readable.
- [ ] Task home, Focus desk and Configuration at 1920×1080, 640 DIP and either side of 920-DIP breakpoint; reflow preserves controls/state. Long objectives/instructions, empty/many resources, wrapping, scrolling, no clipping. Check dashboard duplicate controls return on ordinary tool views.
- [ ] Compact/Full across startup, Configuration, dashboards and tools; current toggle versus saved new-session default; Save/Cancel/reset; no session or embedding reset. Long status/next-action tooltip; footer at largest font and narrow width retains emergency access. Goal-only/checklist-only/both/empty progress strip.
- [ ] All settings and Focus Tools tabs via direct entry points; responsive live preview above/below 840 DIP, resize without draft loss, high DPI, small work area, focus, Escape, Save/Cancel, validation. Shared dialog surfaces and native pickers/confirmations remain accessible.
- [ ] All 114 palette tiles, eight categories, mixed-case search, category+query, zero results, Clear filters, keyboard navigation. Hidden selected tile still retains draft. Existing preset recognized by six RGB values, custom edits recognized, invalid/low contrast rejected, reset colors only/revert preserve typography/behavior, full reset, restart persistence.
- [ ] Researcher 21 entries (S01–S19, Mega Project and Appendices); exact six-role mapping; no changes to original source colours.
- [ ] Windows high contrast, palette inheritance, text/icon contrast, native Fluent controls, custom sizes and adaptive instructions: short text at configured size, long text fits to minimum then wraps, auto-fit off, minimum above compact cap, DPI changes. Code-rendered previews are not WPF runtime evidence.

## 6. Browser and discovery

- [ ] WebView2 startup, cached navigation, HTTP(S) popup limit/login flows, closing during initialization, navigation and initialization failures, external fallback, configured resource home vs popup, zoom/reset, tab-scoped mute and explicit address copy. Empty status collapses; error remains visible.
- [ ] Native dark preference, forced dark toggle on light-only/native-dark sites and popups, media, PDF/cross-origin/custom drawing limitations, fallback if Chromium command unsupported, high contrast. Existing and subsequent browser restrictions obey session release.
- [ ] Discovery via processes, PATH, App Paths, uninstall metadata, shortcuts, user folders and explicit fixed-drive scan. Exact filenames, duplicate candidates, missing files, junctions, inaccessible directories, cancellation and 250,000-directory budget. No automatic launch or assumed vendor directory. Catalogue and custom filename.
- [ ] Running-window picker: exact executable heading, title/PID filtering, refresh preserving process/handle identity, no matches, multi-select visible/clear, filtered-out rows not confirmed, canceled selection leaves current presentation unchanged, stale-window validation and explicit additional tab registration. Catalogue category + text search, no implicit selection, executable finder progress/cancel, selected path, no automatic launch, theme fonts and high contrast. New palettes Linen observatory and OLED violet glass: minimum calculated contrast 6.64:1; Windows visual verification pending.
- [ ] JetBrains standalone/Toolbox, multiple versions, custom paths, splash/single-instance handoff, explicit project selection; Word, PowerPoint, Notion multi-document windows and web alternatives; Aseprite standalone/portable/Steam custom location. Record versions; catalogue presence is not compatibility evidence.

- [ ] Built-in ad filtering: domain and subdomain matching, unrelated lookalike domains, same-host assets, document navigation, explicit allows, site exceptions, malformed domain/hosts/uBO lists and unsupported rule counts. Verify blocked counts, redirects, cached/pop-up tabs, global preference changes, CSS removal, manual reload and no request logging.
- [ ] Extension integration: install trusted unpacked upstream Lite package, validate profile persistence, enable/disable/remove, unsupported manifests/runtimes, invalid directories, canceled install, process-option conflicts and browser closure. Verify the extension's actual network and cosmetic behavior rather than assuming API installation establishes filtering. Check built-in and extension controls independently, authentication/forms, media and external browsers. No automatic reload or download.
- [ ] Sandalwood folio and OLED arctic plum: verify local font fallback, actual gallery rendering and palette selection. New colors independently calculated at minimum 7.65:1; runtime tests not executed.

## 7. Desktop presentation matrix

Use a fresh conventional app and fresh Spotify process, then test additional apps individually. Consult the [presentation architecture](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/APPLICATION_PRESENTATION.md).

### Shared

- [ ] Exact path/process creation identity/HWND checks, reject unrelated/stale/child windows; matching multi-window selection and cancellation; previously closed document cannot silently select a different one. Single-instance handoff and incompatible/elevated target failure.
- [ ] Launch, explicit running-window selection, refresh, mode change while active, same-name different-path preference isolation, rapid switches, task switch, close, both exits and partial failure. No pending attach or relaunch after cleanup.
- [ ] Graceful close/relaunch addresses selected window, respects native save/close dialogs, handles background/tray/multi-document process, 30-second timeout and Cancel wait; no force termination or duplicate launch.
- [ ] Native/virtual real pointer, keyboard, scrolling, menus, document dialogs, DPI/resize, and normal desktop activation after release. IDE terminal/debug/completion/file choosers and Aseprite canvas/zoom/tablet/timeline/file dialogs where applicable. Do not infer compatibility from catalogue.
- [ ] Copy diagnostics before/after/release/current; inspect topology, bounds, DPI, visibility/enabled and GUI state without titles, paths or input. Sharing explicit; compare never-hosted control.

### Native embedding

- [ ] Original parent/root/owner/style/extended styles and placement restored for normal/minimized/maximized origins, including desktop-parented WS_CHILD intermediate state. Tracked partial restore retry; reject untracked damaged child rather than guess styles.
- [ ] Repeated Configuration/Task home/other-tool switches, playback continuity, same-process re-embed, direct release, failure and exit restoration. Initial behind-workspace request does not hide app, alter topmost or steal later user foreground.
- [ ] Fresh Spotify taskbar/Start/task-switch activation after release; drag/resize/minimize/restore and return to workspace. Investigate prior invisible maximized/stuck shell entry using topology and style evidence, not assumptions about input queues.

### Virtual embedding

- [ ] Normal/maximized target, same-monitor equal-DPI system/per-monitor awareness, different-DPI/cross-monitor rejection, minimized target user restoration, exact geometry before opening. Verify cancellation during layout wait and native transitions, refusal/rollback, no region left after failure/disposal.
- [ ] Reproduce owner geometry examples: 1910×525 request vs 1910×600 actual, stale 519-pixel height vs settled 685-pixel height, accepted 1910×685 at 96 DPI. Collapse Fluent expander before measure; min-size refusal, compact/full, resize, re-expansion/cancel during wait. Direct Realign and release remain accessible.
- [ ] Initially maximized Spotify restore/rollback cycle: record requested/actual bounds, placement, foreground and stop reason. No retry loop or forced foreign styles/DPI changes. User moves/minimize/maximize/closure invalidate geometry; conditional release respects them.
- [ ] Actual pixels and input visible through verified own-region opening. Center hit test alone insufficient. Alternate clicks between Spotify and workspace; confirm no gray surface, keyboard follows click, bounded ordinary stacking and settled verification. Explicit Refresh visibility must not resize. Intervening unrelated visible window must not be exposed by own-window adjacency fallback.
- [ ] Start, Win+Shift+S, other foreground and native dialogs suspend aperture without restoring target; unchanged return resumes, no forced focus/geometry. Layout change during suspension, user move, release while suspended, tab navigation, both exits and independent taskbar/flyout access.
- [ ] Navigation restores behind workspace when eligible; explicit Release to desktop remains independent. No persistent region, parent/owner/topmost changes, shell hiding, forwarded input or continuous stacking.

### Graphics capture / desktop compatibility

- [ ] Explicit capture start, frame update, resize, 4K/frame bound, minimized/inactive/protected content, unsupported device/no frames, target close and resource cleanup. Verify indicator retained, no audio/recording/file output or input forwarding. Tab switch/release/exit stops capture; remembered mode does not auto-capture.
- [ ] Repeated capture CPU/GPU/memory measurement; static frame timestamp not proof of activity. Desktop compatibility leaves foreign geometry/style alone and native desktop access remains normal.
- [ ] Test all backend transitions including failed native restore and failed capture initialization; report failures and maintain independent recovery.

## Reporting results

Record commit, architecture, OS/build, SDK/runtime, target application and version, selected mode, initial state, steps, expected and actual outcome, diagnostics and whether recovery worked. Use Pass, Fail, Blocked or Not run per case. Source changes and owner observations do not replace execution evidence. Preserve prior failures until a targeted test demonstrates correction.

Historical details and exact earlier investigation requests remain available in the [pre-consolidation checklist](https://github.com/Chaosyr/Lockdown-and-Focus/blob/277a9a145eeb79a5d7ecf0eebf87aabbe5809fe5/TESTING.md).

### Word custom title-bar regression (owner report)

- [ ] Native Word with a disposable document: double-click its title bar while the workspace is maximized, compare actual outer and hosted window states, and verify editing, ribbon, normal document dialogs and close remain functional. Test conventional apps, initially maximized targets, and release restoring the original caption/system menu/minimize/maximize styles and placement. If Word still restores the workspace, use Restore fullscreen and verify the same task, document, timer and restrictions are preserved. Confirm ordinary Windows minimize/restore and independent recovery remain unaffected. Copy diagnostics before/after including workspace native state. No Windows execution or confirmed causal fix is claimed by this source change.

### Popup and additional document regression (Windows verification pending)

- [ ] Browser login/new-window flow, HTTP(S)/about:blank, popup title updates with fallback icon and configured icon, page close and manual close, tab bound and unsupported URI.
- [ ] Native Word Save As, Open, unsaved-work confirmation, nested owned dialogs; Show application dialog enabled only for verified visible enabled same-process owned popup, normal activation only by explicit click, no input forwarding, no dialog reparenting, independent recovery if Windows refuses activation. Test helper-process/unowned custom dialogs, ordinary Win32 dialog exclusion and virtual suspension/resumption. No foreground changes from periodic detection.
- [ ] Word New/Open creates another document in the same process or another Word process. Use Open another window, select exact document, confirm/cancel, switch between both original and additional tabs, reuse a previously selected HWND, close temporary tab without closing document, and ensure no duplicate acquisition or CSV mutation. Test different executable rejection, stale identity, tab limit, failed release, session end, saved capture/virtual modes requiring explicit start and ordinary desktop access.

### Office startup document registration (Windows verification pending)

- [ ] Launch Word with one, two, three and more recovered/blank documents; verify original tab displays the selected primary caption and each other verified HWND appears once as an inactive tab. Test delayed startup frames within 15 seconds, initial two-second settling, tab limit, cancellation on navigation/release, no reopening a closed sibling, and no change to the configured CSV.
- [ ] Repeat with PowerPoint and multiple presentations; verify slideshow, presenter view, splash and modal dialogs are not automatically registered as editor tabs. Verify previously running processes and single-instance handoff remain manual; inaccessible or unrecognized frames stay on desktop. Test saved native/virtual/capture/desktop modes, no background capture or focus changes, switching/releasing all tabs and session cleanup without closing documents. Pure-model frame-class mapping cases added; actual Office compatibility and builds remain unverified.

- [ ] Copy a hyperlink in Word/PowerPoint, open Open web link, paste, cancel, reject malformed/non-HTTP(S) URLs, open a valid site, check navigation/title/icon, close/return to original document, tab limit, failed release, WebView2 initialization failure and session cleanup. Verify no clipboard polling, default-browser changes, external process interception or automatic native hyperlink redirection. Browser-originated popup opener/close behavior unchanged.

### Additional integration cases (Windows verification pending)

- [ ] Excel launch with several workbook windows, protected-view/disabled editor, modal dialog and existing process; verify only enabled independent XLMAIN frames in the new process are automatically registered. Word/PowerPoint manual pickers exclude noneditor frame classes; other executable pickers retain independent document eligibility.
- [ ] Add open windows on a selected app with multiple existing/new documents, select all/subset/cancel, already-tracked tabs, stale selection, 32-tab bound and failed validation. No focus changes or foreign native mutation before selecting a tab. Verify active document caption and tooltip refresh on Save As and rename while retaining exact identity.
- [ ] Close and relaunch one of multiple Office/other application windows sharing a process: normal save prompt, cancel, timeout, selected HWND closes but sibling process survives, last window closes and process exits. No sibling closure or duplicate launch. Closed selection remains stale until explicit reselection; no silent acquisition of another document.
- [ ] Background browser script popup, foreground user-click popup, opener closed while deferred, session cleared during initialization, nested popup and authentication flows, page/manual closure. Inactive requests do not steal selection; valid request retains its opener and shared profile. Verify existing explicit pasted hyperlinks and normal release/recovery remain functional.

- [ ] Revalidate frame class, enabled state and existing tab ownership immediately before presentation, including a window that opens a modal dialog or is selected by another tab after discovery. Leave the window independent and report the reason if validation fails.

### Session toolbar reordering (Windows verification pending)

- [ ] Drag configured, unopened, browser popup and native document tabs before/after other tools. Verify insertion line, drag threshold vs normal click, no-op/self/foreign/cancelled/outside drops, first/last positions and horizontal overflow edge scrolling. Built-in Configuration, Task home and Focus desk remain anchored. Verify separators stay paired, selected styling persists, the visible view/clock/native HWND and browser state are unchanged, and the Task home resource list follows the new order without rebuilding the rest of the dashboard.
- [ ] Focus a resource tab and use Ctrl+Shift+Left/Right; verify boundary no-ops and keyboard focus stays on the moved button. Close/reopen configured views and remove/add temporary tabs after reordering; same-task continuation retains order, a new session returns to configured CSV order. No storage, restriction or recovery changes. Existing pure destination tests cover shared index arithmetic; Windows drag/drop execution remains pending.

### Tab manager and Office input compatibility (Windows verification pending)

- [ ] Tabs button remains visible at the right of the toolbar during horizontal overflow. Search names, kinds and details; verify unopened, cached and current state, refresh after late popup, move earlier/later against the complete order, open using keyboard, cancel, multi-select and close. Closing configured views keeps their buttons; temporary views disappear. Close background views without changing the selected view; close current and other views together, navigate once, preserve failed native releases. No document closure or session reset.
- [ ] Owner reports Word ribbon mostly unresponsive in native mode, search and title bar still respond, title double-click restores workspace; virtual mode ribbon works. Supplied native snapshot shows HWND visible/enabled, System DPI 96 both sides, focus/active HWND is workspace at copy time. Reproduce with a fresh document and compare independent, native and virtual interaction; use Try virtual embedding, verify exact document identity and unsaved work retained, no relaunch, no automatic preference write, successful/failed restore, virtual alignment and quick release. Test disabled modal state notice and explicit Show application dialog. Input topology is read-only and copying may itself change focus; do not infer causation or claim a native fix from it.

### Direct virtual realignment (Windows verification pending)

- [ ] Align a Word/Spotify document, switch to another tool and return with Application controls collapsed. Both status-row and centered Realign window actions appear for the retained live document. Click either, verify alignment uses the same HWND and no new process, and both disappear before aperture measurement. Test explicit release, spontaneous stop, failed alignment/retry, rapid navigation, stale/closed document, modal/minimized target, cancellation and busy state. No auto-realignment, capture consent or foreign input changes. A closed document requires explicit selection; do not silently acquire a sibling.

### Docked task notebook (Windows verification pending)

- [ ] Open Notebook from a website, native application and virtual application, type and interact with the adjacent tool without modal blocking. Resize the divider, hide/show and switch tools without reloading them. Verify virtual aperture settles to the reduced content width; if the application refuses its minimum size, use existing release/realign controls or hide the notebook. No overlay over hosted HWNDs, no forced activation.
- [ ] Edit retained notes (including empty text and manuscripts exceeding the former 100,000-character boundary), wait for 750-ms idle save, Save now, copy, optional Quick capture append, Focus Tools parking edits and Cancel. Both editors share one accepted checkpoint; no stale draft overwrites. Hide, switch tasks, end session or exit immediately after editing; accepted text is flushed before session reset. Return to task/restart with history off, verify exact text and isolation. Failed writes remain visible and retryable; exit is never blocked. Check narrow layouts, custom palettes, high contrast, keyboard splitter and long multiline notes.

### Retained task tabs and overflow UX (Windows verification pending)

- [ ] Open configured sites, navigate away from Resource home, create several temporary web/document tabs, reorder, select last tool, switch tasks/end/exit and restart. Verify exact retained order, lazy web address resume and original configured Resource home, Resume last tab, no automatic application launch or capture. Additional native document tabs retain labels and executable only; explicitly select the live window. Remove configured tool from CSV, rename or change target, add new tool, duplicate configured name/target; match saved descriptors once and append new resources. Remove disallowed document executable. Check 32 open/retained limit, close unloaded temporary tabs in manager, close configured view clears saved address, page-requested closure, corrupt/read-only storage, history off and task isolation. Verify fixed Configuration/Home/Desk and Tabs at overflow, double-click manager row, retained/loaded counts, narrow display and large icons. No claim of restored forms, back stack, authentication opener state or unsaved native documents.

### Horizontal resource-tab scrolling (Windows verification pending)

- [ ] With enough configured/retained tabs to overflow, swipe left/right on a precision touchpad over the resource strip. Test both directions, small deltas, rapid reversals, inertia, edges, ordinary wheel and Shift+wheel, horizontal tilt wheel and touch panning. Verify fixed Configuration/Home/Desk and Tabs remain stationary, no tab selection/reorder/reload, drag and keyboard ordering still work, and no scroll interception over notebook, browser, native application, fixed controls or dialogs. Test Control+wheel pass-through, no overflow, resize, mixed DPI/negative monitor coordinates and shutdown during a queued offset. Native delivery depends on device/driver; test actual hardware. Pure signed-delta/coordinate and offset regression cases added, not executed here.

### Retained resume action compilation correction (December 14, 2026)

Owner supplied a Rider Release build log using SDK 11.0.100-rc.3 targeting .NET 10: CS0136 in MainWindow.xaml.cs line 299, one error and zero warnings. The retained-tab pattern variable conflicted with the existing live resume button local. Renamed it to savedResumeTarget, checked that the saved entry remains open when clicked, and show the retained resume action only when there is no live last tool to avoid duplicate resume buttons. NETSDK1057 is an informational preview-SDK message. Rebuild and verify both lazy and live resume paths; independent compilation has not been executed here.

### Website icons and tab widths (Windows verification pending)

- [ ] Open configured sites and popups with distinct favicons; navigate between origins, change favicon dynamically, close during retrieval, test fallback, malformed/oversized icon and cache failure. Restart and verify previously observed origin icons on lazy retained tabs. No independent network requests. Verify icon size/visibility and Task home shortcuts.
- [ ] Drag a tab's right separator to resize (96–640 DIP), check title ellipsis, cancellation, double-click automatic sizing (max 260 DIP), reorder, overflow scroll, retention across restart and older descriptors without width. No navigation or reload. Pure descriptor regression cases added; Windows build/runtime pending.

### Universal URL entry and Markdown notebook (Windows verification pending)

- [ ] Open URL from Task home, Focus desk, Configuration, browser and native/virtual application; verify fixed visibility at overflow, compact mode and empty resource lists. Test Enter, Escape, Paste, invalid and credential URLs, 32-tab limit, failed native release, initialization failure, session changes and retention. Duplicate page opens a separate tab at the current address without form/history cloning. No clipboard polling or recovery changes.
- [ ] Edit notes with live preview visible; use formatter buttons, undo, resize preview, hide/show, switch tasks, quick-capture and copy. Verify raw Markdown retention, headings, emphasis, lists, code, quotes, links, escaped table pipes and default alignment (centered headers, left-aligned body), with explicit left/center/right alignment overriding both. No network or HTML execution; unsupported syntax is not full CommonMark. Test large notes, narrow widths, high contrast and native window restoration.

### Combined GitHub and Discord notebook Markdown (Windows verification pending)

- [ ] Restore pinned Markdig 1.6.0, build Debug/Release and run the parser regression executable. Check bold, underline, italic, nested formatting, ordered/nested lists, task markers, reference/autolinks, footnotes, alerts, code fences and escaped punctuation. Verify spoilers are hidden until explicitly revealed, subtext and persistent quotes render, and quote syntax in fenced code remains literal. Verify table columns including missing/extra cells, escaped pipes and default/explicit alignment. HTML, remote images, mentions and links must not execute or load anything. Check malformed Markdown, 100k-character notes, narrow layout, high contrast and source retention.

- [ ] Resource toolbar overflow reserves a separate horizontal scrollbar row beneath tab labels, resize separators and selection underline. Verify no extra row when all tabs fit, scrollbar dragging, touchpad and mouse wheel, drag reorder, resize and keyboard navigation at normal/compact sizes, custom icon/text sizes and high contrast. Fixed navigation and Open URL/Tabs remain above the scrollbar.

- [ ] Notebook width: drag its left divider in both directions while a website, native app or virtual app is selected. Width hint follows the pointer; release applies one bounded layout change. Escape/canceled drag leaves width unchanged. Test keyboard Left/Right, limits, hide/reopen, switching tools, compact mode, workspace shrink/re-expand, high DPI and native minimum-width refusal. No foreign-window movement during drag; existing virtual alignment handles committed layout changes. Pure width arithmetic tests added.

- [ ] Notebook typography: decrease/increase/reset from the notebook, verify source, preview (including relative heading sizes and table cells), toolbar labels and status shrink/grow without changing the surrounding workspace. Check settings slider, bounds, old workspace.json, restart persistence, canceled settings, failed writes, high contrast and native/virtual embedding. Preview uses Segoe UI and left-aligned prose; explicit table alignment remains authoritative. No note modifications or caret reset.

- [ ] Optional exit reflection: all original 32 prompts remain in a 48-template shuffled cycle. Test contextual review with no goal, unfinished, completed, one unit remaining and active break. Continue to existing typed verification directly; cancel, emergency exit and OS recovery unchanged. Try two minutes or take a break cancels exit explicitly, never auto-exits and never gates exit on the timer. Verify same task and view, no duplicate timer, paused sprint, no saved-note requirement, session switch and exit cleanup.
- [ ] Footer micro-sprint start/stop/dismiss; persistent reminder strip for check-in, suggested/elapsed breaks and sprint completion; concurrent reminders, five-minute deferrals, compact/narrow presentation, high contrast, screen-reader announcements, task switch, no focus stealing and dashboard synchronization. Verify all six real recordings, license/credit display, explicit first download, offline reuse, decode, independent mix/volume, cancellation, local file replacement, stop all and teardown. Verify speech off by default, installed voice preview, opt-in once-per-reminder speech and teardown. Rain on copper and OLED forest dusk contrast minimum 7.04:1. Rainwashed study and OLED dusk tide contrast minimum 6.37:1. Notebook Find supports case-insensitive next/previous wrapping, empty/no-match states, source selection, task isolation and no modification of stored notes. Verify native/virtual presentation, narrow workspace and keyboard navigation.

- [ ] Focus planning: edit intention and definition from both dashboards and cancel/save. Definition survives restart per task, intention clears on session end/switch, neither enters history or gates exit. Review optional expander and unchanged verification/emergency path. Check milestones against inherited progress, correction, goal/checklist edits and session resets. Park a distraction into notebook, cancel and test full notes; no URL opens. Outline jumps to ATX/setext headings with CRLF, wrapped text and fenced code; task switch clears navigation. Pins toggle in Tabs, persist per task (max three), use fixed shortcuts on wide layouts and menu on narrow; verify order, custom widths, titles, selection, close/remove, native release, keyboard/high contrast and overflow. Test no pins, old settings/checkpoints and storage errors.

- [ ] Notebook statistics: live words/characters/paragraphs update on edits, undo, paste, formatter, quick capture, loaded notes and task switch. Select text and verify selected/total values, deselect for totals, check tooltip non-whitespace counts, combining characters, emoji, CRLF, headings, lists, quotes, tables and fenced code. Confirm narrow-sidebar wrapping, font-size settings, preview on/off, and that selection alone does not write notes or change focus/session state. Run the added pure statistics tests.

- [ ] Notebook spelling: check native underlines and right-click suggestions/Ignore All with installed supported language; correction, undo, live preview, counts and autosave; toggle/reset/persistence and settings cancellation. No automatic correction or remote service.
- [ ] Separate note areas: load legacy combined checkpoint verbatim into notebook with empty parking lot, save and reload, verify an explicitly empty notebook never triggers migration. Add note, park distraction, edit and clear parking draft, copy/export and exit review; confirm no cross-contamination, task isolation, long text in both areas and failed writes. Notebook stats/search/outline operate only on notebook source.

- [ ] Study and Near black collections: four presets each, category/search, unique six-role identity and unchanged defaults/Researcher colors. Find current theme clears filters and focuses the recognized draft without modifying it; disabled for custom colors. Verify keyboard, high contrast, narrow gallery and Save/Cancel. New palette contrast independently calculated across 48 foreground/accent/surface pairs; minimum 6.94:1. This is not runtime rendering evidence.

- [ ] Notebook page migration, new/rename/delete/restore, selected page persistence, exact Markdown export, page isolation, quick capture to selected page, Focus Tools preserving pages, many extra pages and unlimited revision retention, clearing recovery copies, explicit empty source, storage failure and task transitions. Sidebar dimensions and relative scroll sync survive restart; test resize and preview toggles, feedback loops, high DPI and narrow viewport. More menu keeps secondary actions reachable at narrow width and recovery unchanged; reopen temporary address only, failure and session reset; timeline explicit actions only. Theme import/export validation, task palette override/reset/switch, high contrast and global preferences isolation. Four additional palettes: 24 independently calculated contrast pairs, minimum 6.89:1. WPF runtime checks remain pending.

- [ ] Long-form regression: paste/edit/save/reload/export manuscripts over one million characters and many pages; check exact CRLF, Unicode and full revision restore. Verify preview/count debounce, selection, split page independence, find/replace undo, bookmarks, non-overwriting backup import, task isolation and disk failures. Test custom timers, scratchpad, layout profiles, group assignment/navigation, favorites and local audio stop/volume/loop/cleanup. Four new palettes have independently computed minimum text/accent contrast 6.04:1. No Windows runtime evidence yet.

- [ ] Formatted editing: empty page, normal prose, nested emphasis, headings, list/table cell literals, CRLF and Discord quotes, keyboard insertion/deletion/paste/cut/undo/redo, Unicode, mapped selection toolbar, unsupported structural selection fallback without source mutation. Verify both split panes independently, focus target indication, search/outline/replace/bookmarks/copy/export and counts, switching tasks and page deletion/restore. Native spelling mask excludes code, URLs, destinations and identifiers; test visible source underlines, local suggestions, ignore, correction, scroll, font/contrast and unsupported language. Verify 75+ revisions and no automatic eviction, exact restart recovery, explicit clear, disk failure and long manuscripts. New themes minimum independently calculated contrast 7.13:1; WPF runtime verification pending.

- [ ] Verify source is the default after initial startup, session switch, and teardown from rich-only and rich split modes. Hide/reopen preserves the current mode within the session; search and outline select the intended active pane and return to its visible editor. Verify source/edited-preview scroll sync, both raw editor undo histories, and reset to Markdown after ending a session.

- [ ] Theme typography: check five roles in gallery and live preview, custom installed families, missing-font fallback, keep current fonts, separate resets, Save/Cancel, older settings and color-only imports, portable round trip, per-task override/reset and global isolation. Verify both notebook panes, formatted headings and inline/fenced code, source selection/undo, dashboard/dialog headings, icon glyphs, high contrast, tab widths and instruction fitting. Embedded application and website fonts remain independent. New palettes minimum independently calculated contrast 6.41:1; WPF runtime testing pending.

- [ ] Side-by-side source/preview, editable formatted view and split pages, stacked/side-by-side ratio retention, left/right sidebar drag and keyboard, page switching, source default and native/virtual tool layout. Test narrow sidebar behavior. Mixed English: verify available locale probes reject nonsense sentinel, regional/historical accepted words, personal add/remove/import/export, restart and task isolation of notes, unsupported language and corrupted dictionary handling. New themes independently calculated minimum contrast 7.39:1; Windows checks pending.

- [ ] Compare notebook disk-write timing and visible status before/after migration using a copy of a large checkpoint. Verify immutable batches, restart, exact history order/text, unchanged saves, explicit clear, failed commit, edits during writes, explicit operations during writes, task transition and recovery. Test preview cache and delayed analysis with scroll, selection, theme changes, split panes and spelling. New palettes independently calculated minimum contrast 7.51:1; Windows checks pending.

- [ ] Automatic spelling: type/scroll rapidly in both panes, verify outdated results never underline newer source, mixed locale acceptance, shared session ignore, add/remove personal words, toggle, task switch and window close. Verify manual suggestions agree with automatic marks; inspect debug diagnostics on unsupported Windows spell checkers. Explicit history clear failures must not discard an uncommitted history or misreport current source as unsaved after a committed clear.

- [ ] Optional theme typography: global toggle, per-role inheritance and custom installed families, pin effective fonts, clear overrides, adopt updated preset fonts without changing colors, task partial overrides, theme switching and restart, legacy JSON, color-only and partial imports, optional export, favorites, fallback labels and missing local families. Check controls, both notebook panes, formatted prose/code, icons and high contrast. All 20 new palettes independently checked across 120 foreground/accent/surface combinations; minimum 5.93:1. No Windows rendering evidence yet.
