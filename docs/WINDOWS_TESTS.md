# Windows verification matrix

[Current test plan](../TESTING.md) · [Popup inventory](POPUP_AUDIT.md)

## Build and package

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

## Recovery, lifecycle and voluntary session behavior

Test these first using disposable work and a harmless app.

- [ ] Normal close/Alt+F4, Exit, End session, cancellation and correct/incorrect ordinary typed statements; statement remains fixed while typing, varies on reopening, handles punctuation/braces in names.
- [ ] Exit review with empty/partial/complete goals and checklist, optional note and parked thoughts; return to task without state loss. No completion, wait or successful storage requirement.
- [ ] Direct task-independent Emergency exit, Ctrl+Shift+F12 when WPF has focus, no-task exit, correct/incorrect/cancelled emergency statement, emergency from ordinary review and verification, independent Windows Task Manager/accessibility/secure sign-in.
- [ ] Failed native restoration, incompatible application, pending attachment or relaunch, failed checkpoint write and failed note save cannot veto emergency exit. Normal cleanup cancels work and attempts restoration before disposing hosts; external processes remain alive.
- [ ] Verify foreground-only optional shortcut filtering and browser-local restrictions, unlisted input, outside-workspace pass-through and independent Windows recovery. Explicit release updates cached and newly opened tabs, remains released through same-task navigation/reload and resets only on a new session.
- [ ] Verify optional extended shortcut profile and standalone Windows-key preference independently, off by default and applied only on new sessions. Check modifier combinations, taps, repeat, foreground changes, release, Windows recovery and accessibility; no stuck modifier/unexpected typing. Best effort, not a shell-security boundary. Verify status before and during a session, after release, and after changing the future-session preference. Check each physical Windows key present (one is sufficient on single-Windows-key keyboards); separately test the Copilot key where present, quick taps, held taps, chords, focus changes and rejection of dummy input; accepted input is not a verified shell outcome. Confirm Windows recovery remains available. Check direct task editor access, picker Home/End, aliases in Find actions, and queue action enablement/new-draft behavior.
- [ ] Startup is off initially; opt in before a session, verify in-app preference stays unavailable during the session and after release, remove it after ending; sign out/in enabled and disabled. Windows startup controls independently remove it; removed entry is not recreated; no automatic session or relaunch.

## Task configuration, selection and navigation

- [ ] No Contexts.csv shows samples; mixed valid/malformed rows retain valid tasks with line diagnostics; raw repair, valid save, backup, reload, malformed/empty save rejection, read-only directory and external edit conflict.
- [ ] Structured editor: add/remove/edit/reorder tasks and resources, icon browsing, web shortcuts, direct save, Cancel, CSV round trip with commas, semicolons and quotes, long paths and names. Drag tool rows without losing edits; arrows remain available. Active definition changes only on next new session.
- [ ] Display name fallback Someone, whitespace, personalization preview and original placeholder. Search mixed-case partial names, Ctrl+A, paste/backspace, no matches, Clear, select by mouse/keyboard, retain a visible selection, no replacement when hidden, Enter in search never starts a task, personalized preview/tool list and pinned confirmation at narrow/wide sizes. Arbitrary text cannot start a task.
- [ ] Last task remembered after explicit start, not highlight/cancel; deleted/renamed task fallback, corrupt/missing preference, older history fallback, history-disabled and cleared-history cases. No automatic session.
- [ ] Start with zero, one and many tools. Test Configuration, Task home, Focus desk, Resume last tool, Previous tool, Refocus, cached browser state, closing active/background popup and last tab, reopening configured resources. No session reset on same-task confirmation/name/reload, no disposed view resumed.
- [ ] Switch tasks with pending native work; confirm/cancel, release previous presentation before showing selector or next session, retain each task's progress separately. Failed native release remains a visible error.

## Focus aids, persistence and history

- [ ] Long-input regression: paste 20,000 characters into intention, stopping point, next action and resume note; save, reopen and compare the accepted text. Add and load 501 checklist lines; verify the final entry, ordering, ticks, reset, cancellation and template persistence. Verify input remains above the draft, focus returns after adding, long editors scroll, and Save/Cancel remain reachable at narrow widths and high DPI. Check long tab and soundscape names, and more than 512 website profiles. Record timings for opening, adding and loading a large checklist; no fixed elapsed-time claim.
- [ ] Goal validation, zero target, overcompletion, count boundaries (0–2,147,483,647), values above the old million-unit cap, overflow-safe increments, +1/+5/−1 and reset count. Goal and checklist indicators independent. Objective edit/cancel/clear, first unchecked fallback; no unrelated reminder changes.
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

## Interface, themes and accessibility

- [ ] Open URL at 75/100/125% workspace zoom and narrow widths. Submit a bare domain, domain/path and port (HTTPS inferred), explicit HTTP, invalid protocol, credentials and empty input; the full wrapped error should be visible above the actions without scrolling at normal work-area sizes. Verify auto-height, focus returned to address, edit clears stale error, empty/unavailable clipboard feedback, arrow navigation between action buttons, Enter and Escape, and unchanged URL validation and navigation lifecycle.

- [ ] Render `[GDPR](https://en.wikipedia.org/wiki/General_Data_Protection_Regulation)` inside a bullet and `[Policy][ref]` with a reference definition. Verify only the formatted label is visible, destination tooltip wraps, bare/autolinks remain visible, ordinary following prose is preserved, and no navigation or network request occurs. Check nested emphasis, empty labels, image alt placeholders, narrow widths, source-mapped formatted editing and unchanged raw Markdown.

- [ ] Notebook source navigation in primary and secondary panes: Up from first visual line, Down from last visual line, intermediate wrapped lines, single-line/empty pages, trailing blank lines, CRLF, repeated arrows at either edge, different font sizes/zoom, Ctrl/Shift/Alt arrows and existing selections. Verify the caret is visible, synchronized preview scroll remains usable, and no note text, undo history or task state changes.

- [ ] Task home groups: interleaved named groups, ungrouped resources, case-distinct groups and literal Ungrouped name; verify stable grouping, full-width wrapped rows, counts, collapse/expand all, filtered matches and restoration of ordinary collapse state, changes from Manage tabs and session reset. Keyboard-only: search Down/Enter, Up/Down/Home/End across visible headers and rows, Left/Right and Enter/Space on headers, Up to search, no hidden row focus or implicit tool activation. Verify actual toolbar order, hidden/retained state and native release behavior unchanged.

- [ ] Keyboard-only Manage tabs and group assignment: Down/Enter from search, Up from first item, Home/End, Ctrl/Shift multiselect, arrow focus among action buttons, Tab/Shift+Tab, Enter/Space, Escape to clear then cancel. Verify no activation merely by moving focus. Test mixed selection, existing groups, new names, blank input, case variants, literal All groups, explicit ungroup, cancellation, group count and disappearing filtered group. Confirm retained resource identities, view lifecycle and zoomed/narrow dialog bounds.

- [ ] Workspace UI zoom 75/100/125%, direct reset and settings save/cancel, before/during a session, wide/narrow layout, dialog sizing, high contrast and DPI changes. Verify footer emergency access, tab scrolling, notebook splitter, WebView2 and native/virtual presentation bounds and focus. Foreign content zoom must remain independent.
- [ ] Rendered notebook zoom 75/100/200%, source 10/24 DIP independently, plain fonts, formatted editing including nested headings/tables, split pages, source selection, synced scroll, reset and restart; no Markdown writes from zoom alone.

- [ ] Build both configurations with WPF markup compilation; verify Manage tabs and Application catalogue clear/reset filters after controls are initialized, and Find actions → Open URL invokes the ordinary address prompt. Check that clearing filters preserves surviving selection and no nullable warnings occur in these dialogs.

- [ ] Catalogue relevance, executable sorting and Enter on selected verified path, running-window sorts and selection retention, task-editor instruction/tool search and sort without modifying saved order, keyboard return to task search.
- [ ] Theme phase filters (including combined Twilight), minimum contrast and highest-contrast/newest sort, base/adjusted contrast, invalid color draft and the four-way balanced 1104-theme catalogue.

- [ ] Browser: start/stop/reload, overlapping navigation IDs, blocked protocol, failed startup, failed navigation, zoom boundaries/reset and native zoom changes, mute synchronization, clipboard success/failure. Verify page state, ad rules and recovery are unchanged.
- [ ] Desktop application: narrow and wide recovery action wrapping, collapsed controls, copy path and diagnostics while an error is visible; no change to native hosting or release.
- [ ] One-time 350-preset balancing checkpoint; 14 new palettes classified 3/5/3/3.

- [ ] Theme tax: each new twelve-preset batch contains 3 Light, 3 Dark, 3 Twilight dawn and 3 Twilight dusk, with valid text/accent contrast, unique identities and optional local font roles. Check all new cards and saved theme compatibility.
- [ ] Command ranking: exact names, prefixes, words and descriptions; Ctrl+Shift+F2 only while the workspace receives WPF input, no emergency shortcut changes; Escape clears nonempty shared searches, Enter/double click require a selected result.
- [ ] Find notebook pages with duplicate titles, long manuscripts, empty query, literal source with mixed case, missing match, split panes and closed sidebar. Verify exact identity, first match, selection revalidation and no source edits. Search titles live; content scan only on explicit Search.
- [ ] Recently closed chooser: identical names/addresses, filtering, cancellation, failed navigation, changed snapshot, successful exact reopen. Timeline search, sorting, selected/visible copy, empty result and clipboard failure.

- [ ] Find actions on wide/narrow windows: filter by name, category and availability, cancel, select exact hidden/retained resources, reject stale actions and verify no launch on search. Check keyboard selection, Enter and recovery.
- [ ] Return to cached Task home after switching resources; check filters, sort, Last used, exact group (including a removed group), keyboard focus preservation, updated task instructions, reflow and new-session reset. Sorting must not reorder the toolbar.
- [ ] Focus queue: mark done/reopen, duplicate with unchecked status, edit completed blocks without clearing marks, select next unfinished, reject completed block start, dashboard remaining minutes and explicit action only.
- [ ] History: search task/outcome, filter checkpoints, navigate past 200 records, clamp pages when filtered, retain selected ID on refresh, distinguish matching/all totals, report read failure, verify delete confirmation applies to all.
- [ ] Preview all sixteen added light, dark and twilight palettes, test font fallback, actual contrast and high contrast.

- [ ] Dashboard quick sprint: start on Task home, switch to Focus desk, take/resume a break, return home, dismiss/cancel, test custom duration and session change. Verify one shared clock, disabled start during running/break, no automatic launch and no exit/restriction effects. Toggle Show clock; elapsed summary hides, explicit home sprint remains available. Verify mixer/media shortcuts and existing keyboard recovery.
- [ ] Combine resource state, toolbar visibility, type and text; check current, retained, hidden pinned, empty results, active filter count, Clear filters, Up/Down/Home/End, Escape in search and explicit activation. Verify no toolbar changes from filters.
- [ ] Focus planning on both dashboards: add/update/remove/reorder blocks, reject blank and invalid durations, save/cancel, reopen within the session, explicitly use a block or start its sprint, reject start on break or while running, retain the selected block after use, and clear queue on task switch. Verify pace calculations, invalid input and no automatic measurement. Apply/cancel reset checkpoints with blank/nonblank fields and existing notes; no loss of existing notebook/parking content or restriction changes. Preview the eight additional palettes in dark/light/twilight and high contrast; confirm font fallback and legibility.

- [ ] Task editor: duplicate selected draft after edits, verify unique copy names including case-insensitive collisions, independent tool edits, no session state copied, filter reset, explicit save/cancel. Locate work tools by multiple words in name/target, wrap next/previous, edit match, clear, reorder/remove matched row, change task; all original rows remain in order and save unchanged unless edited. Verify live web/desktop/other counts and hostname helper without website requests.
- [ ] Application pickers: catalogue multiword search, sorting, copy filename, reset, selection preservation; executable exact-name validation, copy selected path, multiword local result filter, stop/cancel status and offline paths. Running-window search across title and process details; selection remains explicit and hidden rows cannot be confirmed. Verify no discovery/launch on copying or filtering.

- [ ] Task selection: name-only and optional detail search, multiword query, web/desktop/no-tools filters (mixed tasks match both), alphabetical/configured order, reset, empty results, explicit Select current session task, no unrelated selection or launch. Display-name edits preserve identity; narrow layout and keyboard navigation remain usable.
- [ ] Resource context menu: right-click or Shift+F10 on background/current resources, pin/unpin, hide, reset width, move among visible neighbors and Manage this tab. Verify no implicit navigation or release, exact preselection, retained settings after restart, all-hidden recovery through Tabs, original keyboard/drag reorder. Group filter distinguishes all, ungrouped and literal group names (including “All groups”); hidden selection cannot be acted on. Reset filters and collapse/expand active filters.

- [ ] Task home resources: search multiple words across name/group/state/target, clear, combine state filters, hidden and retained resources, empty results, keyboard Down/Enter focuses without opening, explicit selection opens only the original resource. Verify loaded/retained/hidden changes and order after tab manager, pin, close and return. No automatic launch or restriction changes.
- [ ] Resume target on Task home and Focus desk: named loaded or retained tool, hidden target, invalidated target, no target, task change, failed application release, explicit activation only. Test notebook preference, next-action visibility, 60-minute interval, and disabled custom interval while running/on break. Theme search Enter/Down flushes pending search and focuses first result without applying it.

- [ ] Twilight gallery: filter Light/Twilight/Dark, verify both twilight text polarities and native controls, imported/custom intermediate colors, high contrast and visual comfort. Sort alphabetically and by luminance, jump pages, rapidly type/clear search, favorite a later-page card without resetting the page, locate a draft under changed filters. Confirm task override draft status, disabled font roles when using global theme, and explicit Save/Cancel.
- [ ] Quick ambience volume changes master gain only, preserves mute and external media; paused sprint label reflects a break without changing timer semantics.

- [ ] Gallery: page 1/last, 24-card boundary, empty result, filtering/favorite on a later page, Find current theme on a later page, keyboard focus after layout, custom draft preserved, Save/Cancel and narrow Task theme with font roles collapsed/expanded.
- [ ] Notebook: 10-DIP source with 13-DIP controls and 14-DIP minimum rendered prose, 24-DIP source with bounded chrome, plain preview fonts toggle/restart/reset, formatted/source selection and note text unchanged, collapsed/expanded formatting controls at narrow dimensions.
- [ ] Tab manager: narrow/small window, expand/collapse organization actions, clear filters, multiple selection and hidden/current views; open/close/done stay reachable.
- [ ] Audio: close/reopen mixer before playback, retain selections including Silence, pause/resume all and quick footer state, saved mix name and delete state, no autoplay or external player mutation. Disconnect selected external player, refresh with a different sole session, require explicit selection; no fallback commands.
- [ ] More menu: keyboard navigation through all four groups, voluntary interval availability, resource group access and direct emergency exit unchanged.

- [ ] Soundscape mixer: load all seven factory mixes, save/replace/delete custom mixes, restart without autoplay, reject invalid saved paths, play all three channels, stop/cancel pending acquisitions, verify channel pause/resume, mute, solo and master mute/gain, import the account-free CC0 BigSoundBank vinyl MP3 and copy credits, confirm external playback is unaffected. Test no login prompts, narrow layouts, high contrast and teardown.
- [ ] Windows media strip: explicitly show, select Spotify or another exposed session, verify title/artist, supported previous/play/pause/next, switching selection, refresh after player closes/opens, unavailable API and declined command. Hide and change task; polling ceases, external playback unchanged. Test rapid hide/show and no automatic player substitution after disconnect.
- [ ] Preview readability: light/dark theme, decorative font, missing font fallback, minimum UI sample sizes and wrapping, Markdown preview/format/source, nested code, subtext and high contrast. Verify theme selections remain unchanged.

- [ ] Visual comfort: preview custom tint, presets and blue-light reduction on light/dark themes; test 0 and 60 percent, contrast-limited strength, invalid hex, Cancel, Save, restart, task theme overrides, quick footer mode changes and Off, storage failure, high contrast suspension and restoration. Verify base palette identity, notebook source/formatted/preview readability, dialog brushes, foreign windows, browser rendering, navigation and independent emergency exit remain intact. No display-wide gamma or overlay is applied.

- [ ] Light appearance: choose each of six light categories, combine appearance/category/search/favorites filters, clear filters and Find current theme. Preview then Cancel without changing live controls. Save a light palette, verify native inputs, buttons, menu/dropdowns, scrollbars, lists, notebook source/preview/formatted panes, title/chrome and owned dialogs, then return to dark. Test custom light hex and color-only import, task-specific light/dark override and reset, restart persistence, and Windows high contrast toggled in both modes. Website Force dark and hosted applications must remain independent. Validate 114 light palettes (19 in each light category), 72 twilight palettes (twelve per family) and 114 existing dark palettes; verify old preset colors and default unchanged.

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
- [ ] All 1104 palette tiles across bounded 24-card pages, twenty categories, mixed-case search, category+query, zero results, Clear filters, keyboard navigation. Hidden selected tile still retains draft. Existing preset recognized by six RGB values, custom edits recognized, invalid/low contrast rejected, reset colors only/revert preserve typography/behavior, full reset, restart persistence.
- [ ] Researcher 21 entries (S01–S19, Mega Project and Appendices); exact six-role mapping; no changes to original source colours.
- [ ] Windows high contrast, palette inheritance, text/icon contrast, native Fluent controls, custom sizes and adaptive instructions: short text at configured size, long text fits to minimum then wraps, auto-fit off, minimum above compact cap, DPI changes. Code-rendered previews are not WPF runtime evidence.

## Browser and discovery

- [ ] WebView2 startup, cached navigation, HTTP(S) popup limit/login flows, closing during initialization, navigation and initialization failures, external fallback, configured resource home vs popup, zoom/reset, tab-scoped mute and explicit address copy. Empty status collapses; error remains visible.
- [ ] Native dark preference, forced dark toggle on light-only/native-dark sites and popups, media, PDF/cross-origin/custom drawing limitations, fallback if Chromium command unsupported, high contrast. Existing and subsequent browser restrictions obey session release.
- [ ] Discovery via processes, PATH, App Paths, uninstall metadata, shortcuts, user folders and explicit fixed-drive scan. Exact filenames, duplicate candidates, missing files, junctions, inaccessible directories, cancellation and 250,000-directory budget. No automatic launch or assumed vendor directory. Catalogue and custom filename.
- [ ] Running-window picker: exact executable heading, title/PID filtering, refresh preserving process/handle identity, no matches, multi-select visible/clear, filtered-out rows not confirmed, canceled selection leaves current presentation unchanged, stale-window validation and explicit additional tab registration. Catalogue category + text search, no implicit selection, executable finder progress/cancel, selected path, no automatic launch, theme fonts and high contrast. New palettes Linen observatory and OLED violet glass: minimum calculated contrast 6.64:1; Windows visual verification pending.
- [ ] JetBrains standalone/Toolbox, multiple versions, custom paths, splash/single-instance handoff, explicit project selection; Word, PowerPoint, Notion multi-document windows and web alternatives; Aseprite standalone/portable/Steam custom location. Record versions; catalogue presence is not compatibility evidence.

- [ ] Built-in ad filtering: domain and subdomain matching, unrelated lookalike domains, same-host assets, document navigation, explicit allows, site exceptions, malformed domain/hosts/uBO lists and unsupported rule counts. Verify blocked counts, redirects, cached/pop-up tabs, global preference changes, CSS removal, manual reload and no request logging.
- [ ] Extension integration: install trusted unpacked upstream Lite package, validate profile persistence, enable/disable/remove, unsupported manifests/runtimes, invalid directories, canceled install, process-option conflicts and browser closure. Verify the extension's actual network and cosmetic behavior rather than assuming API installation establishes filtering. Check built-in and extension controls independently, authentication/forms, media and external browsers. No automatic reload or download.
- [ ] Sandalwood folio and OLED arctic plum: verify local font fallback, actual gallery rendering and palette selection. New colors independently calculated at minimum 7.65:1; runtime tests not executed.

## Desktop presentation matrix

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
