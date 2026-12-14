# Qualification checklist

Run the application on Windows with the .NET 10 SDK and WebView2 Runtime. No checks below are claimed to have been executed by this change.

## Owner-reported runtime evidence

On December 14, 2026 the owner reported that emergency exit and exit via Configuration worked on their locally installed earlier build. The exact commit was not provided; this is not qualification of the current branch or all exit paths.

## Pending qualification

- Build Debug and Release and run the standalone parser tests.
- Start without Contexts.csv: sample tasks and editor are available. Verify ordinary exit prompts, incorrect/correct statement, cancel, separate typed Emergency exit (correct, incorrect and cancelled), Ctrl+Shift+F12 in WPF, Alt+Tab and Task Manager.
- Load a mixture of valid and malformed legacy CSV rows; valid tasks remain selectable, with line diagnostics.
- Save a valid configuration; check reload, backup and rejection of malformed records. Try a read-only installation.
- Select a task and switch between two websites; verify navigation, retained page state, popups and login flows.
- Verify forced dark mode on a light-only site, a site with a native dark theme, media, cross-origin frames and popup tabs; toggle forced rendering off and back on without losing input. Test fallback on a runtime that lacks the Chromium command and check Windows high contrast.
- Check WebView2 initialization failure, navigation failure, external-browser fallback and closing a tab during initialization. Popups are bounded; verify expected login flows and external fallback.
- Verify selected foreground shortcut filtering (including Win+C and Win+Shift+F23), unlisted input, Task Manager and accessibility recovery. Verify all shortcuts pass through outside the workspace. Verify browser context menus and accelerators default to restricted; release them with confirmation, verify existing and newly opened tabs follow the session state, and verify only a new session resets it. Check configured icons and missing-icon fallback.
- Select a matching running application by its verified path; reject unrelated executables and stale process selections.
- Launch a harmless compatible desktop app, inspect native embedding at different DPI settings, release to desktop, re-embed, switch tabs and close the workspace. Verify the original window style and placement return. Test a single-instance launcher and an incompatible program; verify no unrelated processes are acquired.
- Start and end sessions, switch tasks, close the window while a page loads, and check that no background hooks or hidden external applications remain after exit. Test emergency exit with a failed or incompatible application host; cleanup errors must not veto exit.
- Verify the original centered Configuration/tool toolbar, 28-pixel icons, subtle separators, newer neutral charcoal header and toolbar palette, centered task typography, selected state, horizontal scrolling, configuration-only actions, popup insertion/removal and footer controls, including narrow and high-DPI layouts.
- Compare the top bar with the original reference screenshot while verifying that the newer application-host controls, browser layout, configuration view and footer remain intact. Check high contrast and narrow display scrolling.
- Check dark appearance of the main window, task selector, combo box dropdown, CSV editor, running-application picker, all Yes/No dialogs, typed exit prompts, disabled controls and WebView2 startup background. Test keyboard focus, Escape, cancel and affirmative actions without changing session behavior.
- Check resizing, keyboard-only operation, display scaling and Windows high-contrast settings.
- Run Build.bat for Debug and Release; check the original architecture ZIP names and paths, documentation, and failure behavior.
- Verify startup is not registered by default. Opt in before a session, check that the in-app setting remains unavailable during the session and after restriction release, then end the session and remove the entry. Test sign-out/in with the entry enabled and disabled; confirm that Windows startup controls remain independently available and removed entries are not recreated.
- Test x64, x86 and ARM64 packages on matching systems before declaring architecture support.

- With Spotify or another compatible app embedded, select Configuration and verify the app is detached before the selector appears, the restored desktop window does not cover the selector, and playback continues. Return to the app tab and verify the same process re-embeds. Repeat rapidly during pending attachment, test explicit Release to desktop, and verify failed restoration is reported rather than silently switching views.

- Verify the full-width integrated toolbar strip with a single Configuration tab and many tools; no oversized padding, consistent tab sizes, visible selected underline, keyboard focus, and scrolling on overflow. Confirm the selector's task preview updates as the display name changes.
- Verify progress is optional, new sessions reset it, switching tabs or changing a display name retains it, invalid numeric values are rejected, cancel preserves the checkpoint, due reminders are nonmodal, and reaching the target stops reminders. Verify exit and recovery are unaffected.

- Open, cancel and reopen ordinary exit and session-end verification; check the statement varies between attempts, remains fixed while typing, includes the task and correct action, and handles punctuation/braces in task names. Verify the emergency prompt remains predictable and recovery is unchanged.

- Verify focus-tool tabs, +1, checklist add/remove/check, template save/reload (unchecked), note copy/export, cancellation, break suggestion/resume and history opt-in, history deletion, task switches and storage failure. Ensure no notes or display names appear in history; forced termination may lose the current summary. Verify all exit and recovery behavior is unchanged.

- Re-select the active task after reloading configuration; progress, checklist, parked thoughts, history preference and break state remain unchanged. Verify the progress bar handles zero, invalid and exceeded goals, and check-in reminders are not displayed during voluntary breaks.

- Verify saved task defaults and resume notes load for the same task only, are removable, never persist history consent or completed counts, and do not contain parked thoughts. Verify footer +1, next action fallback, and check-in deadline adjustment after a break.

- Verify ordinary exit review for an empty and partially completed checklist, with and without a numerical goal and parking lot. Return to task or cancel without changing session state; optionally save a handoff and verify it is available next session. Continue to the same fixed typed prompt. Verify emergency exit from either page, no-task exit, failed note storage, and Windows recovery are unaffected.

- Verify interactive task creation, editing, deletion, application/icon browsing, web shortcuts, cancellation, CSV round-trip with commas and semicolons, malformed rows and external edit conflicts.

- Word, PowerPoint and Notion: select exact document/window from multiple windows in one process; test open/save dialogs, new documents, DPI scaling, closing/recreating a window, refresh embedding, normal close cancellation and graceful relaunch. Do not claim native compatibility until these are tested on Windows. Check web alternatives and login flows separately.

- Verify workspace presentation preferences, reset, persistence, invalid settings fallback, zero content margin and unchanged active-session state. Verify normal close addresses only the selected native window, not another document in the same process.

- Close a previously selected document while another document in the same process remains open: refresh must request explicit window selection instead of silently embedding the other document. Check a cancelled save dialog does not force termination or create another instance.

- IntelliJ IDEA and Rider: test standalone and Toolbox installations, multiple installed versions, custom paths, launch without auto-attaching a splash, explicit project-window selection after startup/single-instance handoff, multiple projects in one process, file choosers, menus, completion popups, terminal, debug/run windows, shortcuts, DPI, refresh and restore. Verify project closure never silently attaches another project, and graceful relaunch respects native save/close dialogs. Record IDE and JBR versions; do not claim certified compatibility until tested.


- Verify generic discovery through running processes, App Paths, PATH, uninstall metadata, shortcuts, user-chosen arbitrary folders and fixed-drive search. Test exact filename matching, duplicate candidates, cancellation, missing files, junctions, inaccessible folders and reported scan limits. Verify no automatic launch or vendor-specific directory assumption.

- Verify catalogue search, discovery of selected executable, generic fallback, cancellation and extended JetBrains project selection. Try additional Office, coding, research and reading apps; record actual executable and runtime behavior rather than assuming catalogue presence means compatible embedding. While one document is embedded, select another matching window; cancellation preserves the current window and successful selection restores the previous window first.

- Check quick thought capture, cancel, capacity errors, step completion/undo, full checklist editing, task reset, and Resume last tool after Configuration, including closed and detached native views.

- Check theme presets, custom RGB values, invalid color and low contrast rejection, legacy settings JSON, saved custom values, reset and cancellation. Verify existing and newly created tab sizes/icons update, including long tab lists, high contrast, narrow displays and large font settings. Confirm emergency exit remains visible and no task resets occur.

- At the smallest supported window width and largest footer font size, verify footer actions wrap and the separately docked emergency exit stays accessible. Verify custom color parsing and high-contrast override.

- Verify compact/full toggles on browser and native views without losing tool or task state, default compact preference, Configuration layout restoration, collapsible application controls and visible error status, progress strip with no goal, goal only, checklist only and both, and high contrast.
- Verify extended shortcut profile is off by default and saved changes only apply on starting a new session. Test Win+S/W/G/0–9 with and without the profile, standalone Windows and recovery/accessibility combinations, outside-workspace pass-through and the one-way release. Test actual keyboard behavior on Windows before claiming support.

- Verify standalone Windows-key masking independently of the extended profile, off by default. Test left/right Windows taps, rapid taps, repeats, Win+L, Win+U, Ctrl+Shift+Esc, release of restrictions, foreground changes, elevated applications and injection failure. Verify no stuck modifier or unexpected typing, including x86/x64/ARM64. The mask is best-effort; never treat successful source tests as proof of shell behavior.

- Aseprite: find the executable from a standalone, portable or Steam installation (including custom library locations); verify launch and explicit window selection, pixel-canvas mouse input, tablet input if available, zoom, menus, animation timeline, file dialogs, unsaved-work prompts, refresh and restoration on tab switch. Native embedding remains unqualified until tested on Windows.

- Verify opt-in writes a current checkpoint immediately, periodic 30-second writes and immediate updates after progress, checklist and break changes. Open History directly from a native tab, check live updates and persisted status, finalize normally and verify one record per session. Terminate a test session and verify the last checkpoint is labeled interrupted, without inventing elapsed time. Check another running instance, unknown process identity, legacy history JSON, revoked consent/deletion, global default opt-in and reset, failed writes and retry. Ensure history does not gate exit or change embedding.

- Configuration menus: test all categories and keyboard navigation, direct settings sections, disabled startup during sessions, disabled End session outside sessions, restriction-release state, and Resume last tool. Click Configuration directly while Spotify is embedded; no manual release should be necessary. Return to Spotify and verify same process/playback, progress and history. Owner reported completed-session history working on an earlier local build, including a 1:40:43 session (revision unknown).
- Exit restoration: test normal exit, emergency exit, End session and task switch with Spotify and multiple cached native tabs, pending attachment and graceful-relaunch waits. Verify external processes remain alive, original parent/style/placement restored before host disposal, and no queued attachment after cleanup. Test normal/minimized/maximized original placement and partial restoration failure. Recovery must remain available even when restoration fails.

- Verify Configuration menu chevrons and compact spacing. Edit tasks opens only the interactive manager; Advanced CSV editor opens only raw editing; invalid input opens raw repair mode. Verify direct save, backup, cancel, conflict, long names, long paths and narrow windows.

- Verify application-owned dialogs center within the available work area, including small screens and DPI changes. Confirm visible Save/Cancel actions, readable text and keyboard traversal in the task manager, Focus Tools, History, preferences, application catalogue, executable picker and exit dialogs. Verify file pickers and necessary confirmations still work; no hidden or unnecessary parent editor should be opened.

- Reorder first/middle/last checklist items including duplicate descriptions and mixed checked states. Verify disabled boundary buttons, keyboard focus, Cancel, saved next action and template order. Test −1 at zero, after reaching a goal, with reminders enabled, and opted-in history updates. Test release and Configuration switch with Spotify; restored application should initially appear behind the workspace, remain normally accessible, and keep playback. Verify topmost state, final exit, graceful restart/save dialogs and Z-order failures do not interfere with normal recovery.

- Owner reported that an earlier build detaches Spotify but clicking its Windows shell entry does not bring it forward, and the released window feels stuck. Exact revision and cause unverified. Retest after the desktop-style restoration change: release behind the workspace, select Spotify through the taskbar/Start and ordinary task switching, drag/resize when supported, minimize/restore, and return to the workspace. Verify no delayed workspace activation steals focus, no repeated stacking occurs, and exit still restores the process. Check the original and restored parent/root/owner and extended styles if the issue persists.

- Verify short instructions keep the configured size, long personalized instructions shrink using actual width, and very long or multiline text wraps at the minimum. Test shrinking and expanding width, DPI/display changes, compact/full mode, same-task name changes, new task, ending task, auto-fit disabled, custom minimum greater than maximum, and saved preferences. No clipping or session reset.

- Owner reports Spotify still comes forward on release and subsequent Windows taskbar selection does not reliably activate it. Retest a fresh Spotify process (not one previously reparented by an older build), normal and maximized placement, direct Release and Configuration switch, and taskbar selection from another application. Verify shell visibility transitions, no persistent hiding or foreground enforcement, ordinary mouse interactions, and repeated embed/release. Inspect Desktop restoration debug output if still reproducible. Test partial failure and exit separately; the original application must remain accessible.

- For a fresh Spotify process, copy window diagnostics after attach and again after release and attempted taskbar selection. Compare parent/root/owner, style bits, DPI awareness, visible/enabled state, bounds and GUI activation/capture. Repeat with a simple desktop app. Determine whether only taskbar activation fails or native mouse/keyboard interaction also fails. Compare against a never-embedded control process. Do not infer queue attachment solely from matching focus handles. Explicit copying must not modify the target window or record titles/paths/input.

- Exercise all presentation transitions, exact path preference round-trip, same-name different-path isolation, native restoration failure and capture initialization failure. Check capture stops on tab switch, explicit stop, process disappearance, close, restart, and exit; no automatic restart on returning to the tab. Check resize, minimize, protected content, closed window, 4K bounds, resource cleanup, taskbar activation and stable session state. Test graceful-close timeout and Cancel wait with a tray-resident app; no force quit, no accidental relaunch after switching tabs. Verify architecture ZIPs still build for x64/x86/ARM64 with the Windows SDK projection.

- Virtual embedding: start with fresh normal Spotify and a simple desktop app; verify real pointer, scrolling, keyboard, drag, native menus and taskbar activation. Test expand/collapse controls, compact/full, adaptive description, workspace resizing and DPI changes; verify bounded layout realignment and region cleanup before repositioning. Test deliberate move, minimize, maximize, target close, unrelated foreground window, native modal popup, task switch, both exits and failed SetWindowPos/SetWindowRgn. Confirm Realign resumes only explicitly, no unrelated window is moved, no permanent region remains, no topmost/parent changes, no lost task state, and shell/notification area remains normally usable. Test size-constrained apps, existing custom region and DPI mismatch. An abnormal termination may leave the app at its last ordinary desktop position; no persistent recovery agent.

- Verify the selector initially displays Someone, blank/whitespace previews use Someone, and a custom name appears consistently in the preview, active task and personalized exit prompts. No CSV changes should occur.

- Regression from owner diagnostic: desktop-rooted Spotify HWND with WS_CHILD still set, invisible and maximized. Verify SetParent(null) followed by original style restoration even when GA_PARENT returns the desktop handle before style restoration. Verify a retry of a tracked partially restored window can finish; orphaned untracked child windows must be rejected by every presentation backend, not repaired by guessing original styles. Compare a freshly launched process with the old window.

- Start Reading, exit normally, relaunch and verify Reading is selected but no session is active. Cancel a task switch and verify the remembered task does not change. Verify older recorded-session fallback, history disabled, cleared history, missing/corrupt preference, case-only task renaming, deleted task, and empty task configuration. No CSV changes or automatic session activation.

- Owner's fresh Spotify diagnostic: visible independent maximized HWND, style 0x17CF0000, Per-monitor V2, workspace System-aware, both 96 DPI. Test explicit alignment from the workspace at equal DPI on one monitor, including launch taking foreground, restoration of maximized placement, manual move/minimize during alignment, refusal to restore, same-monitor scaling and differing DPI rejection. Verify no parent/awareness/foreground enforcement changes and no aperture after failure.

- Reproduce owner report: Realign briefly changes maximized Spotify and returns it to its original size. Copy diagnostics after failure and inspect initial placement, actual and requested bounds, foreground and exact stop reason. Verify cancellation during either 180-ms yield, no aperture on failure, no retry loop, and user-driven geometry changes take precedence. Diagnostics must retain the visible error and no titles, paths or input content.

- History totals: six recorded durations of 1:40:43, 0:16:03, 0:15:02, 0:05:32, 0:06:28 and 0:03:45 must total 2:27:33 elapsed and 2:27:31 non-break with two seconds of breaks. Verify live checkpoint replacement, duplicate IDs, over-24-hour formatting, more than 200 saved sessions, corrupt files, deleted history and history-disabled sessions. Start/end timestamps are labeled; do not infer time spent between sessions or rewrite existing data.


### Focus-first workspace and minimum-size regression (pending Windows verification)

- Start a task with zero, one and many tools; open each configured resource from the landing screen and confirm the same task returns to its cached tool without resetting elapsed time, progress or restriction release. Verify keyboard navigation and narrow layout.
- Set, edit, cancel and clear the immediate objective; verify fallback to the next unchecked checklist step and unchanged numerical goal, reminders, checklist and history consent. Refocus from a tool and Configuration; verify no session restart and that a voluntary break remains active.
- Verify interval duration starts at zero, freezes during a break and resets on explicit resume; total elapsed and cumulative break duration remain independent. No actual activity is inferred. Verify history visibility in compact view, including error visibility and access through Configuration.
- Reproduce the reported 1910×525 request / 1910×600 actual window rectangle at 96 DPI: select a verified initially maximized application that enforces a 600-pixel minimum height. Verify application controls collapse before measurement, direct release remains accessible and the resulting rectangle is verified. Expand settings, toggle compact view, resize the layout, and test a genuinely insufficient aperture; failure must close the opening and conditionally restore the original placement without hiding or overlapping emergency controls. Check cancellation, unrelated foreground, deliberate move, minimize, and release. Do not claim successful reproduction until tested on Windows.


### Flow and navigation follow-up (Windows verification pending)

- Open three configured tools and alternate Previous tool; verify cached state, selected toolbar indication and overflow scrolling. Visit Task home and Configuration, resume a tool, and verify the session clock, goal, checklist, break and released restriction state are preserved. Close active and background popups and ordinary tabs; verify no disposed view is resumed, the configured resource can reopen, and the last tab returns to Task home. Verify failed native release still prevents ordinary switching and closing.
- Search for mixed-case and partial task names; clear the search, try no matches, and confirm an explicit selection. Verify current-session versus switch labels, cancel task switching, and reload malformed configuration. Confirm no search result silently starts a session.
- In Compact view check long next actions and status messages at narrow width, tooltips, keyboard access, high contrast and emergency controls. Verify full view still wraps text and native/virtual presentation is not covered by the workspace chrome.
- In a configured website and a popup verify Resource is available only for a configured URL; page zoom is bounded, reset works, mute is scoped to the tab, explicit address copy works, empty status collapses, and navigation or initialization errors remain visible. Check keyboard access, cache reuse, and no changes to optional focus restrictions.


### Virtual visibility follow-up (Windows verification pending)

- Reproduce the accepted 1910×685 rectangle at 96 DPI with an initially maximized target. Verify the own-region center is excluded, header is retained, the one-time ordinary Z-order request does not activate or make the target topmost, and the center hit resolves to the exact selected HWND. Confirm actual rendered content is visible and interactive; the hit test alone is not evidence of rendering. Check both foreground transitions, layout realignment without repeated stacking, unrelated foreground diagnostics, direct Realign and Release, restoration, cancellation and independent OS recovery. Test a covered target and verify a visible failure rather than a misleading success.


### Workspace-wide compact mode (Windows verification pending)

- Toggle Compact / Full view on the startup Configuration selector, during a session on Configuration, Task home and a browser/native tool. Confirm the same heading/instruction caps, helper visibility, content margin and text trimming across views, with task selection, cached views, progress, clock and restriction release unchanged. Verify emergency exit and Configuration menus remain accessible, including History. Wait for multiple timer ticks and confirm history shortcut does not reappear unless an error occurs.
- Change Use compact view now in Visibility, verify the sample changes, Save and check the current workspace; Cancel must not apply changes. Change only the saved default, verify the current mode is unchanged, restart the application or explicitly start a new task and verify the new default. Confirm same-task continuation does not reset the mode. Restore defaults resets both mode and default only on Save.


### Restored-window and foreground transition follow-up (Windows verification pending)

- On Spotify at 1920×1080 and 96 DPI reproduce an initially normal target with a 600 px minimum height and expanded application controls. Confirm the collapsed layout settles before the first Position request, with the same available height as the initially maximized case (owner observed 685 px versus stale 519 px). Confirm cancellation and re-expansion during the bounded wait cause no foreign geometry change. Test genuinely insufficient display area and verify safe failure with direct Realign.
- Once visible and aligned, open Start and Win+Shift+S, return to the workspace and target separately, and check the trace shows aperture suspension/resumption without any positioning or original-placement restoration. Test unrelated applications, target moves/maximize/minimize, a layout change during suspension, release while suspended, tab changes and emergency exit. Confirm independent Windows controls remain functional and no foreground is forced. Verify actual rendering visually; a native hit test is not a pixel test.


### Virtual presentation persistence (Windows verification pending)

- With the selected Spotify window visibly aligned, alternate clicking its content and the workspace toolbar, progress controls and objective editor. Confirm target rendering remains visible after workspace activation, keyboard focus follows the clicked control, and each activation logs at most one nonactivating Z-order adjustment. Confirm no repeated adjustment while foreground is unchanged, no adjustment for unrelated windows, no topmost/owner/parent changes, no movement or sizing from activation, and no new input forwarding. Exercise Start and Win+Shift+S, return to workspace/target, and confirm conditional aperture resume and no forced focus. Verify release, failed restoration, changed bounds, tab switch and emergency recovery. Actual rendered pixels require manual confirmation.


### Reading and study checkpoint follow-up (Windows verification pending)

- Open Task home with no goal/checklist, a 25-page goal and independent chapter checklist. Verify goal remaining, separate bars, +1/+5/−1, overcompletion, checklist quick completion and undo, next-action fallback and direct editor sections; verify immediate updates without losing scroll or keyboard focus. Test voluntary break/resume and parking lot from Task home. Accepted parked thoughts are retained locally for the configured task; no notes are included in history. Emergency exit remains available at all progress levels.
- Expand/collapse the optional configured-task filter, type a partial name, test zero results and Clear. The match count and dropdown must agree, and the filter must not select a replacement or switch tasks. Verify keyboard navigation.
- Test a scheduled check-in while editing checklist, notes or progress: its original deadline remains unless explicitly acknowledged via a due footer check-in, changed interval, disabled reminder or reopened goal. Change the interval during an active break and resume; the deadline should be exactly the new interval after resume, not additionally delayed by already elapsed break time. Test cancellation, goal completion and corrections. Run the new pure-model regression cases.


### Draft ordering follow-up (Windows verification pending)

- Drag checklist rows above/below other rows, including first/last, duplicates, checked entries, adjacent no-op, canceled and outside drops. Verify no text or completion changes; arrows remain usable, template save retains order but not completion, checkpoint save applies order and Cancel discards draft.
- Reorder configured tool rows by grip and arrows after editing names/paths; verify serialized CSV order and toolbar order on a new session. Reorder configured tasks with arrows and verify current edits remain captured, selected task stays selected, save retains ordering and cancel does not modify CSV. Verify native and browser views are not opened by reordering.


### Focus desk and type-to-filter selector (Windows verification pending)

- From a task with and without configured tools, open Focus desk, start each supported sprint, cancel, finish, switch tools and return. Confirm timer continuity, pause during voluntary break, resume, no duplicate timer, nonmodal completion, no automatic task completion or new restrictions. Test a task switch/end and same-task continuation. Verify compact and full presentation, long objectives, small display, visibility preferences and keyboard/emergency access. Check direct capture, resume note, goal and checklist actions, and that no sprint data is written to history or reusable defaults.
- Set a check-in, acknowledge a due reminder or defer five minutes from the desk. Verify only its deadline changes, pause during breaks, goal completion and disable behavior. Run pure sprint-clock regression cases.
- In the editable task dropdown use Ctrl+A and type a partial mixed-case name, backspace, paste, choose with mouse/keyboard, test zero results, Show all, reopen after a filtered choice, and cancel switching tasks. Verify caret and query survive filter refresh, the native selection and preview agree, and a partial or arbitrary name cannot confirm a session. Validate initial remembered selection and keyboard-only use in the Fluent theme.


### Owner-reported Release build correction (2026-12-14)

The supplied Rider Release build targeting .NET 10 Windows with SDK 11.0.100-rc.3 reported two CS1503 errors at EditorRowDrag.cs:72 (the named lambda parameter `_` shadowed the intended `out` discards), CS4014 at Apps.xaml.cs:546 (intentionally queued dispatcher operation), and CS9191 at GraphicsPreview.cs:274 (QueryInterface read-only IID). The source correction renames the event sender, explicitly discards the queued operation without changing its scheduling, and uses `in` for the IID. Rebuild Debug and Release, run regression tests, and verify drag/drop, native cancellation/retry and graphics preview on Windows. No successful post-correction build is claimed until one is observed.


### Focus transition and virtual tab navigation (Windows verification pending)

Owner confirms the previous version launches after the compiler fix and Spotify remains aligned across clicks, but renders gray when Lockdown is clicked; switching tabs can restore Spotify in front of the workspace. Alternate clicks repeatedly between Spotify and workspace controls; inspect before/after actual Z-order and settled presentation trace, verify visible pixels, keyboard input remains where clicked, and use Refresh visibility without geometry changes. Test a normal and initially maximized target; switch to Task home, Focus desk, Configuration and other tools, checking restoration and behind-workspace placement. Explicit release, unrelated foreground, Start, Win+Shift+S, user moves, dialogs and emergency exit must retain independent desktop behavior. Test a visible intervening window, ensure the own-window fallback never lowers past it, and verify no periodic stacking or focus enforcement. The owner screenshot establishes a running build, not a new successful post-change build or runtime qualification.


### Responsive dashboard follow-up (Windows verification pending)

- Visit Task home and Focus desk on a 1920×1080 desktop, then at widths above and below 920 DIP (including scaled displays). Check full-width columns, stacked narrow layout, wrapping, vertical scrolling, keyboard traversal, long instructions and objectives, and retained controls without horizontal clipping. Verify palette changes and Windows high contrast. Toggle compact/full view and check header instructions and duplicated actions return when switching to Configuration or native/browser tools. Check every dashboard action, sprint, recorded goal/checklist, reminders, notes and resource buttons. Verify emergency exit remains available and normal embedding lifecycle and task state are unchanged. Code-driven HTML/PNG previews are layout illustrations, not Windows screenshots or runtime evidence.


### Configuration and tool styling follow-up (Windows verification pending)

- Verify Configuration at 640, 920 and 1920 DIP widths; select/filter tasks, confirm and cancel switches, change display name, invoke all configuration categories and check accessibility. Verify built-in, website, executable and popup icons, missing file fallback, resource shortcut icons, icon size/visibility, theme changes and high contrast. Dynamic labels (sprint, break, progress, application modes) must update without losing icons. Check browser navigation, popup, external open, dark, zoom and mute in narrow/wide layouts. Check application controls expanded/collapsed and the virtual aperture after settling; native hosting, capture, direct refresh/release, recovery and switching must still work. No Windows build or runtime checks claimed for this source-only pass.


### Submenu consistency follow-up (Windows verification pending)

- Open every Workspace settings and Focus Tools tab directly from its existing entry point. Check settings preview at widths above/below 840 DIP, resize across breakpoint, verify settings validation/reset/Save/Cancel, and ensure drafts survive resizing and tab navigation. Check keyboard navigation, icon labels, focus, scroll overflow and action bands at small work areas and high DPI. Compare Forest, charcoal and high contrast; unsaved palette values affect only the preview. Verify focus checkpoint Save/Cancel, row drag and arrows, history consent, template/default and resume-note explicit saves and parking export.
- Review history totals and refresh/delete, structured task fields/ordering and save/cancel, raw CSV validation, catalogue and executable picker long names/paths, cancellable search and running-window selection. Ensure no searches start implicitly and selected records are unchanged by display templates.
- Check quick next-action/parking dialogs, generic confirmations (Escape/No default), ordinary exit review, typed verification and task-independent emergency exit. No new exit requirements or change to native presentation. Verify original controls and keyboard actions remain available. Windows build, regression execution and interactive verification remain pending.


### Retained task content and palette follow-up (Windows verification pending)

- Save a partially checked, reordered checklist with duplicate descriptions, numerical progress and parked thoughts. End, switch tasks, restart, and verify exact recovery per task; quick +1/+5/−1, quick tick/undo, next-action edits and quick capture persist without enabling history. Confirm editor Cancel discards draft changes, Reset count/Reset all ticks/Clear parking lot require Save, and an explicitly empty checklist does not resurrect a template. Verify legacy template/preset/handoff behavior, new check-in deadlines (not prior clock state), corrupt/read-only storage errors, and independent history deletion. Never block exit on a failed write.
- Verify each of the 15 palette options, live preview, Save/Cancel/reset and dialog inheritance. Presets must preserve typography, visibility and behavior settings. Pure-model checks validate all text/accent contrasts and unique names; Windows visual and high-contrast verification remains pending.


### Theme gallery follow-up (Windows verification pending)

- Browse all 52 palette tiles, search mixed-case partial names and color families, filter categories, test no results and keyboard traversal. Filtering must preserve the current draft even if its tile is hidden. Select a tile and verify the six values, selected marker, sample toolbar/progress, and unchanged sizing/behavior. Edit each hex field; verify custom recognition and contrast errors, revert colors, reset colors only, full reset, Save/Cancel, restart and existing custom settings. Resize at narrow/wide and high DPI; check wrapping, scrolling, focus and high contrast without treating literal swatches as the actual system appearance. Pure-model coverage includes all palette validity, identity, category and filtering cases; Windows build/runtime verification pending.

- Filter the Researcher collection and verify 21 source-derived presets, including S01–S19, Mega Project and Appendices. Check Clear filters leaves the current draft intact and Custom colors is accessible without scrolling past all 52 tiles. Validate exact source role mapping and all palette contrasts.


### Exit-review duration display (owner report, December 14, 2026)

The owner screenshot shows `Elapsed: 0:13:17.8932648` and otherwise indicates readiness for main. The exit review and live workspace now share the same whole-second duration formatter as recorded history, retaining total hours beyond 24 and clamping negative values. Added regression cases for the supplied example, zero, negative, fractional and multi-day durations. Recheck ordinary exit review, footer, focus desk, and history against live elapsed/break durations. Formatting changes presentation only; no timing, progress, verification or recovery behavior changes. Windows build and automated C# execution were not available in this environment; owner acceptance is not a new independent post-fix runtime test.
