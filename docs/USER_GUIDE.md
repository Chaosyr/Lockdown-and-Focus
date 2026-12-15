# User guide

[Back to README](../README.md) · [Presentation modes](../APPLICATION_PRESENTATION.md) · [Development](DEVELOPMENT.md)

Lockdown and Focus helps you voluntarily concentrate on a chosen task. It does not measure attention, determine whether work is finished, or replace Windows recovery.

## 1. Configure and select a task

In **Task manager**, filter task names to find a task; drafts survive filtering and switching tasks. Clear the filter to reorder tasks. Choose a task from the list, then use **Details** for its name, instructions and optional browser icon, or **Work tools** to configure its toolbar. Websites have a dedicated name/address form. Desktop tools can be chosen via the application catalogue, exact executable discovery or Browse; More options contains IDE shortcuts and manual entry. Each draft row identifies the target type and allows editing, moving or removal. Details offers Duplicate task to copy the current draft configuration under a unique name (not any runtime state). In Work tools, expand Find a work tool to search by name/target, jump through matches with Previous/Next or Enter/Shift+Enter, and choose Edit match to focus the row. The finder never hides or reorders rows. Counts show web, desktop and incomplete/other draft targets. The website form can fill its name from the URL hostname without loading it. Added tools scroll into view and focus their name; unavailable reorder arrows are disabled. Editing after validation replaces stale feedback with a draft-change message. Executable finder results can be filtered by path without another scan. The editor does not launch anything. Validate checks the entire draft without writing; Save tasks commits the validated configuration, and Cancel discards changes.

Configuration is both the startup view and the place to manage task definitions. Its command strip has Tasks, Appearance, Focus, History, Application and Session menus.

- **Edit tasks…** opens the structured editor. Add, remove or reorder tasks, edit their instructions, and associate named websites or desktop executables. Drag tool rows by their grips or use the arrows. Task order can be changed with arrows.
- **Advanced CSV editor…** edits the original configuration format directly. Invalid existing configurations open for repair instead of silently discarding malformed records.
- **Reload tasks** rereads the configuration. Active task instructions and resources remain the session's existing definitions until the next new session.
- Use the searchable task list to choose an existing task. Clear restores the list; filtering preserves a visible selection but never substitutes another task. Review the personalized instructions, web/desktop counts and configured resources before confirming using the pinned action band. Enter in the search field moves to results rather than launching a task. Your last explicitly selected task is remembered; missing or renamed tasks fall back to a valid task. Older installations can use the most recent recorded task as a fallback.
- The optional display name defaults to `Someone`. The task preview updates while typing. The original `%PreficedToBeCalled%` token in authored instructions is replaced with this name.

Confirming the same active task returns to its cached tool or overview without restarting it. Confirming a different task requests a switch and releases hosted applications first.

### Task configuration format

The original file is `Configuration/Contexts.csv`, next to the executable. Use a writable installation directory. The editor creates the directory on first save, validates the full configuration, checks for conflicting external edits and keeps the preceding file as `Contexts.csv.bak`. Valid rows remain usable when loading a partly malformed file; invalid rows receive diagnostics.

```csv
Task Type,Tools,Task To Do,Browser Icon Path
German 1,[Dictionary:https://en.langenscheidt.com/],Complete one lesson.,
Reading,[],Read a few pages.,
Writing,"[Editor:""C:\Users\Example\AppData\Local\Programs\Microsoft VS Code\Code.exe""]","Draft, revise and review.",
```

| Column | Meaning |
| --- | --- |
| Task Type | Name of the configured task. |
| Tools | Bracketed list of `Name:target` pairs separated by semicolons; `[]` means no tools. |
| Task To Do | Instructions; supports the original display-name token. |
| Browser Icon Path | Optional associated icon or executable path for website tabs. |

Website targets are absolute HTTP(S) URLs; desktop targets are absolute .exe paths. Quote CSV fields containing commas, and double embedded quotes inside quoted CSV fields. Quote tool paths containing tool-list delimiters. Desktop tools use their associated executable icon; missing icons use a local fallback. The structured editor is recommended for complex escaping. See [historical examples](HISTORY.md#original-configuration-examples).

### Finding desktop applications

The task manager provides a searchable application catalogue with category filtering, explicit selection and filename previews and shortcuts for common web tools, including Notion, Word and PowerPoint. The catalogue supports multiword search, optional name/executable sorting and copying the selected filename. The executable finder separates search actions from confirmation, displays search progress and selected paths, permits copying a selected path, and preserves a still-valid selection across repeated searches. Search requires an exact .exe filename; browsing remains available without one. Running-window search accepts multiple words across window titles and process details. Catalogue entries prefill executable filenames; they do not certify compatibility or assume vendor installation paths. JetBrains entries include Rider, IntelliJ IDEA, PyCharm, WebStorm, CLion, GoLand, RustRover and DataGrip; Aseprite is included in Creative.

Use the generic executable picker to search running processes, PATH, Windows App Paths, uninstall metadata and shortcuts. If needed, browse directly, select a folder to search recursively, or explicitly search local fixed drives. Directory search is cancellable, skips junctions and inaccessible folders, and has a reported 250,000-directory budget. No application launches during discovery. Select the exact executable and update the task if an installation moves.

## 2. Navigate the workspace

**Find actions…** on the footer (or More on narrow windows, or Ctrl+Shift+F2 when the WPF workspace has keyboard focus) searches built-in commands and exact task resources by category and availability. Exact action names rank first, followed by prefixes, name words and matching descriptions. Select a result and run it explicitly; filtering never launches anything. Double-click a result or press Enter on a selected row to run it. Recently closed websites offers an exact searchable choice among the session's existing temporary-tab entries. Task home preserves search, filters and sort within a session, and Last used refers to the surviving resume target rather than the dashboard itself. Name and pinned-first sorting affect only the resource list, not toolbar order.

The focus queue supports explicit completion/reopening, duplication, selecting the next unfinished block and using the next action directly from either dashboard. Remaining minutes are planned estimates, not measured activity. Completed blocks must be reopened before starting them. History offers task/outcome search, checkpoint/finalized filters, 50-record pages and separate matching/all-record totals. Deleting history still deletes all records, not only the filtered page.

| View | Purpose |
| --- | --- |
| Configuration | Select tasks and manage application, appearance and session settings. |
| Task home | Overview of the current objective, numerical goal, checklist, breaks, notes and configured resources. |
| Focus desk | Quiet work surface with a prominent objective, clock, optional sprint and quick actions. |
| Website/application tabs | Open individual configured tools, with icons and a selected-tab indicator. |

Task home includes a searchable resource list with independent All/Loaded/Retained/Not open/Pinned/Hidden filters, status and group labels, and direct Manage tabs and Open URL actions. Search matches each word across resource details; Enter or Down focuses the first matching result without opening it. The Last used state and independent toolbar visibility, web/desktop type and exact group filters can be combined; the collapsed filter header reports active extra filters. Up/Down and Home/End move within the visible shortcuts, Up from the first returns to search, and Escape in a nonempty search clears the query. Clear filters resets all filters. None of these actions opens a resource. Task home and Focus desk show the exact surviving resume target, including a lazily retained resource; explicit activation is still required. Task selection offers name search with optional instructions/tool matching, web/desktop/tool-free filters and alphabetical or configured order. Reset restores the full view without choosing an unrelated task; Select current session task locates the current task without confirming it. The toolbar supports overflow scrolling. Right-click a resource tab (or focus it and press Shift+F10) to pin/unpin, hide, reset width, move among visible neighbors or open Manage this tab with that resource selected. None of these presentation shortcuts activate its view. **Previous tool** returns to the most recently viewed alternative cached tool; **Resume last tool** returns to the last tool from the overview or Configuration. Closing a view discards it and returns to a surviving recent tool or Task home. Cached websites retain page state; desktop presentation is released when leaving a tab and can be re-established on return according to the mode.

**Compact / Full view** changes presentation without resetting your session. Configuration, Task home and Focus desk use responsive two-column layouts at wide widths and stack below 920 device-independent pixels. Dialogs use shared palette-aware sections and scrollable content.

## 3. Record work and take breaks

### Progress and checklists

Open Focus Tools or the relevant quick action in Task home or Focus desk.

- Set a unit, target, completed count and optional next action. Counts are self-reported and bounded between 0 and 1,000,000. A target of zero means no numerical goal.
- Use quick count adjustments and checklist completion/undo. Numerical goals and checklist completion are independent. When the explicit next action is blank, the first unchecked step supplies the objective.
- Add checklist steps one per line, tick them, reorder using drag grips/arrows or remove them. Reordering retains ticks, including duplicate descriptions.
- **Save checkpoint** accepts the draft; **Cancel** discards it. Quick actions outside the editor save immediately. Reset count and Reset all ticks operate on the draft, without deleting the goal or descriptions.
- **Save reusable checklist** explicitly saves only step descriptions and order. **Load reusable template** replaces the draft with an unchecked copy. The active retained checklist is separate; an explicitly saved empty checklist stays empty.

### Check-ins, sprints and breaks

Task home now offers the same voluntary sprint clock as Focus desk, with 5/10/25/45/60-minute presets, a custom interval, progress and cancel/dismiss. The session summary separates elapsed time, non-break elapsed, recorded breaks and the current working interval; it respects the Show clock preference and is not an activity measurement. Task home also opens the existing soundscape mixer and media controls directly. Both dashboards include Focus planning: build and reorder a session-only queue of estimated work blocks, explicitly use a selected action or start its sprint, calculate a planned pace from units and minutes, or apply a reset checkpoint with a next action, separate parked distraction and optional notebook note. Saving a queue never starts a timer; selecting or starting a block never marks it complete or removes it. Explicitly mark completion or reopen a block. Cancel discards edits, and a new task session clears the queue. Checkpoints reuse the existing local persistence, and the pace calculator stores nothing. Scratchpad and layout actions are available here too.

Check-ins are optional 15-, 25-, 45- or 60-minute reminders. They are nonmodal; a due reminder can be acknowledged or deferred five minutes from Focus desk. Reaching a goal clears its reminder; reopening the goal can schedule it again. Unrelated edits do not reset an existing deadline.

Choose a preset 2, 5, 10, 15, 25 or 45-minute sprint, a custom whole-minute interval, or work without one. A sprint follows the non-break elapsed clock, remains available when switching tools, pauses during voluntary breaks and can be cancelled. Its end is informational.

Start or resume a break whenever you choose. Optional suggestions occur after 25, 45 or 60 minutes, with a suggested break of 5, 10 or 15 minutes. Resuming starts a new working interval and adjusts the check-in deadline for break time. There is no forced break or minimum waiting period.

The footer clock shows the current working interval or break. Its tooltip distinguishes total elapsed, recorded breaks, non-break elapsed and the current interval. None of these measures verified work or attention. The exit review and history use the same whole-second formatting, including hours above 24.

### Parked thoughts and resume notes

**Park distraction…** captures a thought independently of your work notebook without unloading the current tool. Accepted notes are saved locally for this task across sessions. Edit, copy or export them in Parking lot; clear the draft and save the checkpoint to remove the retained text.

A **Resume note** is separate and explicitly saved or deleted. A saved resume note supplies the next action at the start of the next task session, taking precedence over the retained objective. Reusable task defaults separately store goal and reminder/break preferences. Clocks, active break/sprint state and session history consent are not saved in the retained task checkpoint.

### What survives a new session?

| Item | Behavior |
| --- | --- |
| Goal, units, completed count, explicit objective, check-in preference | Restored from the retained task checkpoint. |
| Checklist descriptions, order and ticks | Restored exactly; reusable templates are separate. |
| Parking lot | Restored for the same configured task name. |
| Reusable defaults and resume notes | Independently saved and removable. |
| Current sprint, working interval, active break and reminder deadline | New session starts fresh; preference can schedule a new reminder. |
| History recording | Independent opt-in, with an optional saved default. |
| Cached tools | Session-local. |

Checkpoints are keyed by configured task name, case-insensitively after trimming. Renaming a task to a different name is not a checkpoint migration. Storage failures are reported and never make exit contingent on a successful write.

## 4. Websites and desktop applications

### Embedded websites

WebView2 tabs provide back, forward, reload, configured resource home, read-only address, explicit address copy, zoom, tab-scoped mute and external-browser access. HTTP(S) popups open as tabs within the tab limit. Initialization and navigation failures are shown rather than treated as success.

Native dark preference and forced dark rendering are enabled initially, including popups. A visual-only fallback is used if the runtime does not support the forced dark command. Toggle **Force dark** for poorly rendered pages; protected documents, custom graphics, PDFs and cross-origin frames may not render as expected. Windows high contrast takes priority at initialization.

#### Advertising controls

**Ads** in the embedded browser enables the built-in local filter by default. Its request rules block known advertising domains and matched subdomains, excluding document navigation and same-host requests. The cosmetic toggle hides recognizable advertising slots. Pause built-in blocking on this site adds a persistent domain exception. Reload manually if previously loaded or blocked content needs to be restored; changes never force a reload. The counter covers built-in blocked requests in the current navigation, not hidden elements or extension-blocked requests.

Use **Manage built-in filters…** to edit blocking domains, allowed resource domains and site exceptions. Import local plain-domain or hosts files, or the simple uBO rules `||domain.example^` and `@@||domain.example^`. Complex URL patterns, options, cosmetic and scriptlet rules are skipped and counted. The built-in list is maintained locally; there is no automatic list download. It is not a full uBlock implementation.

#### Optional upstream uBlock Origin / Lite

1. Obtain an official Chromium release from [uBlock Origin Lite](https://github.com/uBlockOrigin/uBOL-home/releases) (recommended) or [uBlock Origin](https://github.com/gorhill/uBlock/releases), and extract the installable extension into a permanent local folder.
2. Open **Ads → uBlock Origin / Lite… → Install unpacked release…** and select its `manifest.json`.
3. Review the permission warning and confirm only if you trust the extracted extension. A recognized name is not a signature or authenticity check.
4. Use the extension manager to enable, disable or remove the installed extension. Reload pages manually when needed. Extension settings and installation are shared across this embedded WebView2 profile; they are not installed in your external browser.

WebView2's extension API and Chromium manifest support are runtime-dependent. The original Manifest V2 edition may be rejected. The app does not provide the upstream toolbar popup or settings dashboard, automatic extension updates, or automatic upstream asset acquisition. Keep the selected folder available. The built-in filter remains a separate fallback; its site exceptions do not disable an upstream extension. Disable the extension separately if necessary. First-party ads, framed documents, service-worker requests and unusual ad layouts may evade the built-in filter. Nothing here promises complete ad removal.

### Desktop applications

Open a configured tool and use **Launch and embed** or **Select application window…**. The running-window picker shows individual matching windows with titles, process IDs, start times and exact configured executable. Filter the list and use Refresh windows for a new snapshot. Only a selected result can be confirmed; filtering never selects a replacement. Select the exact project or document when a single process owns several windows. Changing the selected window releases the previous presentation first; cancellation preserves it.

Choose Native embedding, Virtual embedding (experimental), Graphics capture (preview) or Desktop compatibility. Remember for this executable saves only the presentation preference. See [Application presentation architecture](../APPLICATION_PRESENTATION.md) for detailed differences.

- **Refresh presentation** retries the selected backend. In virtual mode, **Realign window** explicitly retries geometry and **Refresh visibility** retries visual presentation without resizing an aligned target.
- **Release to desktop** restores independent desktop use. Switching to another workspace tab releases the hosted window as appropriate.
- **Close and relaunch…** requests normal closure and waits up to 30 seconds; **Cancel wait** stops waiting. Native save dialogs and background/multi-document processes may require manual action. No force quit is performed.
- **Copy window diagnostics** copies bounded local diagnostic data only when requested. It can help distinguish a geometry, restoration, activation or visibility failure. Do not infer the cause of a failed presentation from a single handle or hit test.

If native restoration or virtual presentation fails, use normal desktop access, a fresh application window, another mode or independent Windows recovery. Save work before testing.

## 5. Appearance

Open **Configuration → Appearance → Theme…**. The gallery contains 792 palettes: 198 dark, 198 light, 198 twilight dawn and 198 twilight dusk, retaining the original 300 and extending existing collections. Combine the All appearances / Light / Twilight / Dark / Twilight dawn / Twilight dusk filter with name/category search and favorites. Twilight backgrounds use 6.5–70% relative luminance, split between dusk with light text and dawn with dark text; native Fluent controls still follow text polarity. Browse up to 24 cards per page with Previous/Next or the page selector; sort by catalogue order, name, darkest, lightest, highest contrast or newest first. Cards show minimum text contrast and the detailed appearance phase. Filters reset the page and Find current theme jumps to the recognized card even on later pages. Search accepts words across name and category; Preview random match chooses a different matching draft without saving. Task theme has collapsible font-role controls so the gallery stays accessible. Clear filters as needed. On Save, native Fluent controls follow the accepted background/text polarity, including custom and imported palettes and per-task overrides. Windows high contrast takes precedence; website Force dark and hosted application appearance remain independent. Visual comfort is available from Configuration → Appearance → Visual comfort or the footer menu. Choose Off, Reading tint (amber, rose, mint, blue, lavender, gray or custom hex), or Blue light reduction; adjust strength from 0–60%. Preview then Save. The effective adjustment is automatically limited to preserve 4.5:1 text/accent contrast and is suspended in Windows high contrast. The footer menu also turns it off directly. It changes workspace palette surfaces and notebook colors only, not monitor gamma, website contents or native applications. It is independent of base theme colors, task overrides, theme exchange and focus restrictions. Find current theme clears the filters and focuses the recognized draft card without applying a new palette. Custom colors do not match a card. Selecting a tile changes the draft and live sample only. **Save** applies it; **Cancel** discards the draft.

Each palette has six RGB roles: background, toolbar, selected/hovered surface, text, accent and separators. Custom colours can be edited as `#RRGGBB` values. Text and accent must each achieve at least 4.5:1 contrast against each of the three workspace surfaces. Revert to saved colors and Reset colors only affect colours; Restore defaults resets the settings draft more broadly. Theme identity is derived from the actual six values, not a stored theme name.

The Researcher collection includes seasons 01–19, Mega Project and Appendices. Its source background, panel, card, foreground, accent and emphasis map directly to the six workspace roles; secondary and codeHighlight have no independent workspace role. All imported RGB values remain unchanged.

**Sizing and spacing** includes title and instruction sizes, instruction auto-fit and readable minimum, toolbar text, icons, tab padding, detail/footer text and content margin. Long instructions wrap when they cannot fit at the minimum. **Visibility** controls optional indicators, icons, quick capture and compact presentation. Use compact view now and the saved startup/new-session default are independent. Settings preview and editor appear side by side on wide dialogs, stacking below 840 DIP.

The app-owned shell and dialog surfaces follow the accepted workspace palette. Small forms and writer dialogs use separate headings, scrollable bodies and fixed action bands. Audio download consent uses the same themed confirmation; native file dialogs remain native. Native Fluent controls retain their templates, independent apps retain their own styling, and Windows high contrast takes priority.

## 6. Local data and history

The task CSV is separate from local focus data, stored under `%LOCALAPPDATA%\LockdownAndFocus\Focus`. Accepted task checkpoints include independent notebook pages and parking notes in local JSON; historical notebook revisions are stored in separate immutable batches; they are not encrypted by a separate application mechanism. Do not use the parking lot for secrets on a shared Windows account.

History is off by default unless you opt into a saved default in Session behavior. Enable or disable a particular session in Focus Tools → Breaks & history. Opted-in sessions save an initial record, updates after relevant actions and periodic checkpoints about every 30 seconds. Finalization replaces the same session ID. Revoking current consent removes its checkpoint; deleting history stops current recording without changing future consent or retained task content.

History is accessible from Configuration and, when shown, the footer. It refreshes about every five seconds and totals all readable records, not only the up-to-200 visible rows. A current session replaces its saved checkpoint, duplicate IDs count once, and interrupted records use their last recorded duration. History stores task name, start/end/checkpoint times, counts, units, break durations and outcome; it does not include parked notes, display names, browsing or input activity. Progress values in history are cumulative task checkpoint values, not necessarily units completed during that session.

See [development guide: local storage](DEVELOPMENT.md#local-storage-and-compatibility) for file roles. Clearing history does not clear notes, checklists, task defaults, resume notes or theme preferences.

## 7. Leaving, startup and recovery

Normal exit, End session and normal close use a reflective typed statement. The ordinary exit review displays progress and remaining steps, with optional resume-note saving and return to task. The statement is selected from 48 templates, stays fixed during a dialog and avoids immediate repeats; the original wording remains available:

> I, {name}, confirm that I have completed the given task; {task}, as well as I am able, and confirm that I am ready to exit.

Emergency exit has its own task-independent statement:

> I acknowledge that my task may be unfinished, and I choose to exit Lockdown and Focus now.

The direct button and Ctrl+Shift+F12 while the WPF workspace has focus open the emergency prompt. Cancel returns without ending the session. If the app freezes or prompts are inaccessible, use independent Windows recovery. No progress, note, timer or file save is required for either exit.

The optional keyboard filter is active only for the foreground workspace during an active session, and browser-local restrictions are released together with it through **Disable focus restrictions…**. This release is irreversible within the current session. Session behavior has separate optional extended shortcut and Reduce accidental Start-menu activation preferences for future sessions. Start masking attempts a dummy input pair after the physical Windows-key down, with a best-effort attempt on a short tap's release if still pending; neither physical modifier event is swallowed. Configuration → Focus → Keyboard filter status reports the active registration, latest injection result and next-session preferences without recording input. Input accepted is not proof that Start was suppressed. Test outside the status dialog with the workspace itself in the foreground; external windows and owned dialogs are intentionally excluded. The task selector also offers Edit or create tasks directly. Find actions accepts common terminology (browser, timer, colors), and search-list Home/End jump to first/last result. The focus block queue has a separate new-draft action and disables unavailable editing actions. The application must preserve Windows recovery, accessibility and independent desktop controls.

Startup preference is available before a session. It registers an ordinary per-user startup entry only on explicit confirmation and opens task selection at the next sign-in. It does not auto-start a task, relaunch after exit, restore restrictions, or recreate a removed entry. The in-app option is unavailable during an active session even after releasing restrictions. Use Windows startup settings or Task Manager if needed.

## 8. Workspace and notebook reference

### Additional document windows

If Word or another configured application opens a second document or instance, expand Application controls and choose **Open another window…**. Select the exact matching window to add a separate session-local tab; the original tab stays available. Selecting a window already represented by a tab returns to that tab. Closing an additional tab releases it without closing the document. Native application dialogs stay independent; **Show application dialog** becomes available for a detected related owned popup and requests normal activation. If Windows refuses or the dialog belongs to a helper process, use ordinary Windows switching or Release to desktop. Browser popups continue to open in their own bounded tabs.

For an explicit Word or PowerPoint launch, the workspace now registers all verified startup editor windows in the newly launched process as separate tabs (within the shared tab limit). The initial document stays in the configured tab and additional documents appear without switching focus. Discovery lasts up to 15 seconds while that view remains selected. Already-running instances, launcher handoffs, later documents and unrecognized windows still use Open another window; dialogs and slide shows remain independent.

**Open web link…** in Application controls lets you paste a copied HTTP(S) hyperlink into a temporary embedded browser tab. Closing the link tab returns to the previous tool when available. Ordinary hyperlink clicks inside native applications still use their own Windows browser integration; this does not change your default browser.

Excel workbook windows use the same bounded startup discovery as Word and PowerPoint. **Add open windows…** lets you review and select multiple additional existing documents in one operation; filter by title or process, refresh and select or clear visible results. Hidden filtered rows are excluded from confirmation; they appear as inactive tabs. The active document caption updates after Save As. Close and relaunch targets the selected window and only launches again if its process has exited; if sibling documents remain, use the selection controls. Background/script-created browser popups open inactive, while a user-triggered popup from the selected browser opens as the current tab.

### Rearrange the toolbar

In **Manage tabs**, combine text search with independent view-state, toolbar-visibility and resource-group filters. Expand State, visibility & group filters; its header indicates active filters even when collapsed. Select one or more results and choose **Hide selected** to remove their toolbar buttons and resize handles without closing their views or deleting their configuration. **Show selected** restores them in their existing order, or **Show all tabs** restores every hidden resource. Hidden pins are temporarily suppressed but keep their pin assignment. Hidden tools remain accessible from Tabs, Task home (marked hidden), and existing resume/navigation actions; even hiding the current or all resource tabs does not change the active view. Tabs displays shown/total counts and its tooltip identifies a hidden current tool. Visibility is retained per task and older saved tabs default to shown. Only selected results are actionable; changing filters does not substitute an unrelated selection. Reordering in the manager uses full order; toolbar dragging and keyboard moves use visible neighbors.

Drag a tool tab left or right and drop it at the insertion line. Keyboard users can focus a tool tab and press **Ctrl+Shift+Left/Right**. Configured resources, browser popups and additional application windows can be mixed; Configuration, Task home and Focus desk remain fixed. The Task home resource list groups resources by their exact assigned group, keeping the chosen sort within each section and ordering sections by first appearance in that sort. Search and state filters only affect dashboard visibility, not the toolbar or retained state. Reordering never switches or recreates the current tool. Same-task navigation retains the order; a new session restores the retained per-task order, reconciled with configured resources. For permanent changes, reorder tools in Edit tasks and save the task configuration.

The fixed **Tabs (count)** button opens a searchable overview even when the toolbar overflows. It lists configured resources (including unopened ones), open websites, temporary popups and application documents. Move one earlier/later, open one, or select several cached views to close. Reordering applies immediately; closing configured views retains their tool buttons, while temporary tabs disappear. Applications are released, not closed. Refresh list updates the snapshot.

If Office ribbon or custom title-bar controls misbehave under native hosting, **Try virtual embedding** releases the same document and explicitly starts virtual alignment, without restarting it or writing a mode preference. Use Remember for this executable to retain the chosen mode. Release to desktop remains available; a disabled-window notice may indicate an ordinary modal dialog needing attention. The virtual backend is experimental, and native Office ribbon compatibility is not established.

When returning to a released virtual application tab, use **Realign window** in the center of the empty presentation area or in its status row. Both are available for a retained live document even with Application controls collapsed, and disappear during alignment. If the original document closed, select its replacement explicitly. The action does not relaunch the application.

### Notebook sidebar

**Notebook…** (formerly Park thought) opens an editable, resizable sidebar beside the active tool instead of blocking it with a dialog. Hide it to recover the full content width. It stays open when switching tools within a session, and uses independent work-notebook pages rather than the parking lot. Edits update accepted text immediately; autosave starts after a 500 ms typing pause on a worker, and Save now explicitly requests a write. Copy and optional Quick capture are available. Hiding, switching tasks, ending a session and ordinary/emergency exit flush pending accepted notes through the existing checkpoint path. Storage errors never veto exit. Notes remain separate from history. The sidebar closes on a new session and opens on request with that task's retained notes. Virtual embedding may need realignment or a narrower notebook if the application cannot fit the reduced space.

### Retained workspace tabs

Each task now retains its toolbar order, open resource descriptors, temporary browser addresses and additional document labels locally, independently of history. On starting that task again, tabs are restored lazily; choose one or use Resume last tab on Task home. The last HTTP(S) address is restored, with the original configured Resource home still available. Browser page memory, forms, back/forward history and opener relationships are not serialized. Additional native document tabs retain their name and executable, not a live HWND, and require explicit selection of the matching window. No program or capture starts automatically. Tab manager distinguishes loaded and retained tabs; closing a retained temporary tab removes its descriptor, while closing a configured view clears its saved address and keeps its resource. The Configuration, Task home and Focus desk buttons remain outside the scrolling resource strip. Current task CSV remains authoritative for configured resources. Saved URLs (including ordinary query strings) and document labels are local plaintext; close views you do not want retained. Embedded URL credentials are excluded.

The resource strip supports left/right touchpad gestures delivered as Windows horizontal wheel messages, horizontal tilt wheels, ordinary/Shift+mouse wheel over the strip and horizontal touch panning. Small wheel movements scroll proportionally. Fixed navigation and the Tabs manager stay stationary; scrolling does not change the selected tool or tab order. Driver-specific gestures must be delivered to the workspace; use the scrollbar or Shift+wheel if necessary.

Website tabs display the current page's actual favicon from WebView2 when available. Previously observed origin icons are cached locally (up to 128 icons); unvisited pages use the configured icon or globe until opened. Drag the separator to the right of a resource tab to resize it between 96 and 640 DIP; double-click the separator to return to automatic sizing (up to 260 DIP). Widths are retained with task tab order. Drag the tab itself to reorder.

### Universal URL and Markdown notebook

**Open URL…** is fixed beside Tabs during an active task. Enter a full HTTP(S) address or a bare domain (such as google.com or example.com/path). Bare domains and recognized IP/localhost addresses default to HTTPS; explicit HTTP remains HTTP. Unsupported protocols, embedded credentials, relative paths and search phrases are rejected. Paste remains available. The prompt sizes to its content and shows validation and clipboard errors in its pinned action band, outside the scrollable input body. Editing the address restores the guidance. The existing application link action opens the same dialog. The browser Page menu can duplicate the current page address, not its forms or history. Temporary tabs use the normal retention and release behavior.

Notebook **Live preview** displays formatted Markdown beside or below the editable source. Use the formatting buttons on a selection, or insert starter text. Table inserts three columns with plain `---` separators; select an individual separator and use Align to cycle `---`, `:---`, `:---:`, `---:` and back. Default `---` centers the header and left-aligns body cells; explicit markers align both header and body left, center or right. Named and reference links display only their formatted label; their destination is available in a local tooltip. Bare URLs remain visible. Image placeholders show their alt text rather than an appended destination. Links remain inert, and no images or HTML execute. The notebook combines GitHub and Discord Markdown using the Markdig parser. It supports nested emphasis, ordered and nested lists, reference links, task lists, tables, footnotes, GitHub alerts, fenced code and emoji shortcodes. Double underscores mean underline, not GitHub-style bold; use double asterisks for bold. Discord spoiler reveal, subtext, soft line breaks and top-level persistent quotes are supported in the same preview. Links and images remain inert, HTML is disabled, platform mentions and embeds are not resolved, code is monospaced rather than syntax-highlighted, and the rendered pane is not a WYSIWYG editor. Copy and local retention preserve the raw source.

When the resource toolbar overflows, its horizontal scrollbar occupies a separate row below the tabs rather than overlaying their labels or selection underline. It disappears when all tabs fit.

The notebook's left divider accepts a direct pointer drag: move left to widen or right to narrow, then release to apply the indicated width. The focused divider also supports Left/Right keys in 24-DIP increments. This avoids repeatedly changing application geometry during a drag. The preferred width is retained within the running workspace, subject to available space.

Use **Source A− / A+** in the notebook to adjust Markdown source text (10–24 DIP); its size label resets to 14 DIP. **Rendered − / +** independently scales the preview and formatted editing (75–200% in 5% steps); its percentage resets to 100%. Notebook controls retain bounded font sizes. **UI − / +** in the footer adjusts the entire application-owned workspace layout (75–125% in 5% steps); click the UI percentage to reset to 100%. Shared workspace dialogs inherit this scale. Browser pages and foreign application content retain their own zoom. The scales multiply visually but are stored separately. The same preference is available in Configuration > Appearance > Sizing and spacing and is saved locally across restarts.

### Optional refocusing and exit reflection

The ordinary exit review retains its existing typed verification and emergency route. It shows the next action and a reflection based on recorded progress or an active break. Choose **Try 2 more minutes**, **Take a break instead**, **Return to task**, or continue directly to verification. No alternative is required. The original 32 statements remain available with 16 new alternatives, shuffled without repetition within each cycle. The footer offers a two-minute sprint with stop/dismiss, and due check-ins, suggested breaks, elapsed breaks and completed sprints appear in a dedicated persistent reminder strip above the footer, even in compact mode. Check in or snooze for five minutes, start/resume a break or defer its reminder for five minutes, and dismiss a finished sprint without leaving the tool. Multiple due reminders are shown together. No modal dialog, focus stealing or flashing is used. Optional local speech is off by default; enable it through More → Spoken focus reminders for the current session, with a voice and volume preview. Sprints pause during recorded breaks and do not block exit. Notebook Find searches the editable source, wraps next/previous and does not alter notes.

### Planning, milestones and quick navigation

Task home and Focus desk offer **Intention & done**: a session-only reason to focus and a task-retained satisfactory stopping point. Both are optional and editable in Focus Tools. The exit review exposes them in an optional expander without changing verification. Milestones show net recorded units/checklist ticks and newly crossed quarter thresholds relative to the accepted session checkpoint, not measured activity. Corrections and structural edits update comparisons, with no streaks or penalties. **Park distraction…** adds a Later checklist item to the separate parking lot. **Outline…** lists top-level Markdown headings and jumps to their editable source line. In Tabs, select a resource and choose Pin selected; up to three per task have fixed shortcuts on wide windows or a compact Pinned menu on narrow windows. Original tab order, sizes and lazy opening stay unchanged.

The notebook footer shows live words, characters and paragraphs. Selecting source text displays selected/total counts; hover for characters excluding whitespace. Word counts use letter/number tokens with internal apostrophes and hyphens; characters are Unicode text elements including Markdown syntax and whitespace. Paragraphs count parsed Markdown prose blocks, including list/quote paragraphs but excluding headings, code and tables. These are notebook-source statistics, not counts of the embedded application or a word processor's rendering. Selection counts parse the selected source independently.

### Notebook spelling and separate notes

The notebook **Spelling** checkbox enables native local spelling assistance in the editable Markdown source (on by default). Right-click a marked word for available corrections or Ignore All. The preference is also in Appearance > Sizing and spacing and persists across restarts. Suggestions depend on local Windows/WPF language support; Markdown code and specialist terms may be flagged. No automatic correction or remote grammar service is added.

Work notes and parked distractions now have separate fields in the task checkpoint. **Add note…** appends only to the notebook; **Park distraction…** appends only to the parking lot. Open the parking lot from the notebook footer, Task home, Focus desk or Focus Tools. Clearing or exporting the parking lot does not touch work notes. Older checkpoints are interpreted as a notebook containing the original combined text verbatim, with an empty separate parking lot; the next checkpoint save writes both fields. Older distraction entries are not automatically classified or removed. Copy or move them manually if desired.

### Notebook pages and recovery, themes and session utilities

Find notebook pages is available from page options, Find actions and both dashboards. Title search updates as you type; literal Markdown source search requires an explicit Search and returns the first occurrence in each matching page, with optional case matching. Opening a result uses its exact page ID and rechecks the current source before selecting text. No page text is rewritten. The session timeline supports search, newest-first ordering and explicit copying of selected or visible events; it remains session-only.

Use the page selector and **Page options…** to create, rename or delete additional pages. Original Notes cannot be deleted; there is no application-imposed text length or page count ceiling. The selected page is retained per task. Practical limits depend on available memory, disk and WPF rendering performance. Export this page writes exact Markdown to a chosen `.md` file. Revision history retains all previous saved page versions across the task, including removed pages. Recovery copies remain local even if session history is off; clear them explicitly in Revision history. Rapid edits before the first checkpoint are recoverable only by normal editor undo, and recovery versions are not automatically evicted. Sidebar width and preview proportion are remembered separately across restarts; optional Sync scroll maps relative vertical positions, not exact semantic lines. Source remains authoritative; Edit formatted permits direct mapped prose edits and retains source fallback for structural edits.

The footer **More…** menu includes secondary actions, reopening the last explicitly closed temporary website (address only, up to ten per session), a session timeline of explicit progress and break events (up to 100, session-only), and task theme selection. Narrow layouts consolidate previous tool, park distraction and progress correction into More while keeping recovery available. Task theme overrides global colors and supplied typography; Use global theme removes the override. Global theme custom colors can import/export bounded theme JSON files with six color roles and optional font roles with contrast validation, independent of other settings.

### Long-form writing and additional workspace tools

There is no fixed notebook or parking text length ceiling. Preview and statistics refresh after a short typing idle period; source is accepted immediately and checkpoint JSON is streamed to disk. Actual capacity is governed by available system resources. Page options offers two independently editable source pages (toolbar/search/statistics target the last focused pane), literal Find and replace with case/whole-word options, textual bookmarks, and backup/import of all current pages. Import adds copies, never overwrites. Bookmarks use exact selected text and may require recreation if the passage changes. Revisions retain every distinct previous saved version until explicitly cleared, without truncating their text. Edit formatted supports direct verified literal editing; structural Markdown edits remain available in source mode.

More offers session-only scratchpad, custom sprint durations (1–1440 minutes), a three-channel soundscape mixer with eleven account-free recorded downloads and a separate CC0 vinyl import (rainfall, ocean waves, fireplace, wind, birdsong, stream, summer night crickets, coffee shop, boat, train and city street), layout presets (reading/writing/research/coding), and resource groups. Assign groups to selected tabs in Tabs; the group menu opens the existing resource without changing tab order. Audio starts only on explicit playback or local file selection and stops on session teardown. Audio in the footer and Focus desk opens the soundscape mixer or optional Windows media strip. Choose Rainy reading room, Vinyl study, Forest desk, Coastal quiet, Late-night café, Night train or Quiet room, load its selections and faders, then Play mix. Save/replace/delete custom mixes locally; they store curated IDs and levels only, not private file paths. Master gain/mute, channel mute/solo, pause/resume and Stop all are independent of other players. For vinyl, choose Vinyl crackle, copy its BigSoundBank source link, download MP3 without an account, then import once. It is user-supplied and its identity is not independently verified. The media strip exposes selected Windows-reported sessions (Spotify and compatible players); select a player to control supported previous/play/pause/next and refresh the list as needed. Hiding the strip or ending a task stops polling but does not alter external playback. More groups focus intervals, sound/reminders, notes/session and workspace actions, including 5/15/25/45/60-minute voluntary intervals. The Audio menu offers quick master volume levels without affecting external music or clearing mute. The mixer remembers draft sound selections during the current task, including silence; Pause all/Resume all operate only on loaded ambience. Its Audio menu shows muted/paused/playing state. The media strip requires an explicit session selection and never substitutes a disconnected player. The first use requires explicit permission to download the pinned Ogg recording from Blanket's public GitHub audio collection, then a decoded PCM copy plays offline. The download is checked against its published size and Git blob identity. If the provider rate limits requests, uncached downloads pause until the indicated retry time; cached and local tracks remain available. Original author, editor, source and license links are available in the mixer and alongside cached recordings. All eleven allow commercial use; attribution is required for CC BY tracks. Previous Wikimedia files remain on disk, but are not treated as the new recordings. See [recording credits](AMBIENT_CREDITS.md). Older synthesized cache files are never selected. Favorites are independent of accepted theme colors and persist immediately; filter the gallery to favorites.

### Formatted editing, pane targeting and permanent revision retention

Enable Edit formatted to type directly in the rendered preview or either split pane. The source remains authoritative: direct typing, paste, cut and deletion affect verified literal spans only. If a selection crosses formatting boundaries, generated text, decoded syntax, or structural delimiters, switch to source mode; this avoids silently rewriting unrelated Markdown. Use the formatting toolbar on the active pane, and source mode for structural operations such as changing table separators. The active page label identifies the target of Find, Outline, Find and replace, Bookmarks, formatting, copying, export and statistics. Search or formatting that cannot be mapped back into a single rendered run returns to source mode. The spelling toggle checks a local prose-only projection; fenced and inline code, link destinations, raw URLs, email addresses and common technical identifiers are excluded. Visible source spelling marks and the Review spelling action use native WPF suggestions; available languages depend on Windows. No text is sent to a service. Recovery copies have no fixed count limit and are retained until explicitly cleared; previous automatically evicted versions cannot be recovered. Page titles, source search and table rendering no longer impose the previous fixed ceilings. Large documents and histories can still consume memory and disk. Four additional themes: Midnight quill, Sepia manuscript, OLED jade, OLED amethyst.

Markdown source is always the default when a task session starts. Enable Edit formatted only when desired; Live preview can be used independently. Both raw editors retain their in-memory undo histories without a fixed entry-count ceiling while their page is loaded. Switching pages can reset editor-local undo; saved revision recovery is separate and retained until explicitly cleared.

### Theme typography

Notebook source size remains independently adjustable from 10–24 DIP; controls stay 13–16 DIP before global zoom, and rendered prose has a separate 14-DIP reference at 100%. Plain preview fonts switches only rendered notes to Segoe UI and Consolas, retaining the source and theme fonts. Expand Formatting & spelling tools when needed. In Tabs, expand More organization actions to move, pin and group resources; core lifecycle and visibility controls remain accessible.

Every preset has five font roles: interface, headings, Markdown source, rendered prose and rendered code. Existing color-only saved settings retain the original fonts. Select a theme to apply its typography, or use Theme typography to choose installed families independently; Personal overrides persist across theme changes, and theme typography can be disabled independently. Clear personal overrides and Reset colors only are separate. Font sizes and spacing remain independent. Theme previews show headings, prose and code; missing families fall back locally and are identified in the settings preview. Imported legacy palettes inherit the receiving fonts; exported themes include all five names, not font files. Task themes apply colors and fonts without changing global preferences; embedded web and external application typography is not changed.

### Notebook orientation and English vocabulary

Page options offers Side-by-side editor panes (Markdown on the left and preview on the right) or Stack editor panes. It also applies to dual-page editing. Enable Live preview and optionally Edit formatted. Drag the internal divider; horizontal and vertical proportions are stored separately. Dock notebook left/right mirrors the sidebar independently. Original default is right-docked and stacked. Personal dictionary is available in Page options, spelling review and the editor context menu. Add a flagged word or edit the list directly; saved words apply across tasks and restarts. Import/export UTF-8 plain-text lists, one word per line; native Hunspell affix rules are not supported. Available native English locales are checked alongside a starter regional/historical supplement (including mandation). Coverage is not exhaustive, particularly for Old and Middle English; import additional lists. All checking is local and never automatically rewrites your source.

### Faster notebook saves

Notebook edits are accepted immediately. Autosave begins after a 500 ms typing pause; Save now requests an immediate write. A single worker writes immutable snapshots and the dispatcher acknowledges success; newer edits are saved next. Current content remains in the task checkpoint, while previous saved versions are stored as immutable linked batches in a task-specific revision directory. On the first save after upgrading, existing inline history is migrated without removing any revisions. The checkpoint is atomically replaced only after its new batch is written. Unreferenced batches from interrupted writes are ignored. Clear recovery copies explicitly removes the journal, leaving current pages intact. Copy the entire Focus storage directory for a complete manual backup (the page export excludes revisions). Loading a task still reads its full revision history. Keep a backup until the upgrade is verified; older application versions cannot read the new journal format. Preview work is cached and scheduled after the save timer; native spelling and rendering still use the dispatcher.

Automatic spelling now uses a dedicated local STA worker. Only the visible source range is sent to the native checker, and obsolete viewport jobs are coalesced. Markdown masking and locale discovery run outside the main UI dispatcher; explicit right-click and Review spelling retain their normal suggestion behavior. Ignore all is shared by the two notebook panes for the current session. The active task's checkpoint cache is released when another task loads. Clearing history requires a distinct explicit operation; a stale empty history cannot silently erase saved revisions.

### Optional typography and the expanded theme catalogue

The theme catalogue contains 792 presets, including Sandalwood folio and OLED arctic plum. All existing color values and names are retained; the original Neutral charcoal remains the exact default. The other existing palettes have curated typography, including the Researcher collection. Existing saved typography is retained until you explicitly select a preset or choose Use matching preset fonts. Under Theme typography and optional overrides, switch Use theme typography off to inherit the original application fonts. Each personal override is optional: choose Follow theme / default for inheritance, or select any installed local family. Keep current fonts pins the current effective five roles as personal overrides; Clear personal overrides returns all roles to inheritance. Personal roles always take precedence, including over task themes. In Task theme, toggle each font role to inherit the global family or apply the selected task theme's font; colors are independent. Export can include effective typography or colors only; importing a color-only or partial-font file preserves unspecified underlying font families. Theme cards disclose local fallback when a requested font is absent. No fonts are downloaded or bundled; optional catalogue families may require separate installation. Known serif and monospace families use matching local fallbacks when possible.

### Browser and application chrome

The embedded browser exposes loading state, Stop, direct URL copying, bounded zoom controls and per-tab mute in its toolbar. The application view keeps status separate from wrapping recovery actions and reports clipboard success or failure without replacing diagnostics. Neither changes navigation policy, native hosting or release.

### Selection and settings improvements

Application catalogue relevance, executable path sorting and running-window sorting affect only presentation; selection verification remains mandatory. The task editor supports optional instruction/tool search and name/tool-count ordering without changing saved task order; reorder only in unfiltered configuration order. The task selector supports Escape to clear and Up from the first result to return to search. Theme settings show base and adjusted contrast, and the gallery includes separate dawn and dusk filters.

### Resource groups and keyboard navigation

Manage tabs exposes Assign group and Show selected group without expanding advanced actions. Select one or several resources, then assign to an existing exact group, create a named group, or explicitly remove grouping. The chooser shows group counts, selected membership and a collapsible list of selected resources. Blank text is never an ungroup operation. Shared picker search supports Down or Enter to move to results without activation, Up from the first row back to search, Escape to clear a query, and native list arrows, Home/End and modifier-based selection. Tab and Shift+Tab reach other controls; action buttons in Manage tabs and Resource groups support directional arrow focus, then Enter/Space to activate. The group picker accepts Enter or double-click on a selected existing group. No grouping operation opens or closes views.

Task home presents named resource groups as full-width collapsible sections, with a separate Ungrouped section when needed. Expand/Collapse groups affects the dashboard only. Search and active state/type/group filters reveal matching groups with their own temporary collapse choices; clearing filters restores ordinary session-local collapse choices. Headers show matching/total resource counts, and empty sections are hidden. Use Up/Down and Home/End across headers and visible resource buttons, Left/Right to collapse/expand a focused header, and Enter/Space to toggle it or explicitly open a focused resource. Up from the first visible control returns to search. Group names are exact, including case, and grouping never changes actual toolbar order.

In either Markdown source pane, pressing Up on the first visual line moves the caret to the beginning of the document; Down on the final visual line moves it to the end. Wrapped lines count as visual lines. Intermediate lines, modified arrows and nonempty selections retain normal editor navigation; the action does not change note text.

The notebook formatting toolbar now groups inline formatting, six heading levels, numbered and bullet lists, checkboxes, indentation, block quotes, Discord subtext, rules, code fences, table tools and five GitHub callouts. Line operations expand to the selected logical lines; links/images insert editable templates, not network requests. Use arrow keys between buttons and Enter/Space to apply to the active source pane.

Shared workspace dialogs support directional focus between action buttons without replacing text or list navigation. Notebook source finder accepts Enter to submit a literal search and shows nonoverlapping match counts. Recently closed websites preserves surviving selection, shows result counts, supports Enter/double-click to reopen and can copy the address without reopening. Find actions includes resource group names in search and provides Reset filters.

Short shared forms automatically fit their content at the current UI scale, with scrolling only when limited by the available work area. Nested dialogs use the workspace's bounds rather than the small parent prompt's dimensions. Longer pickers retain their intended sizes. Note capture and Add website keep validation above the pinned action buttons.

Every new focus session requires an intention. First series require a stopping point; returning series retain it unless you choose a new series. Cancel leaves the current session unchanged. Returning to the already active task is not a new session.

Notebook controls and footer support directional button focus; Left/Right/Home/End navigate visible resource tabs without activating them.

Right-click a tool or press Shift+F10 to add, change or remove its group using the existing picker. Grouping refreshes Task home without activating the tool.

Grouped resource tabs show a secondary group caption below their title. Changing grouping updates the caption without moving the tool; resizing and website icons remain supported.

Edit or reset a resource display name from its context menu. The alias is retained separately from the configured name, live title and target.

The work notebook is available beside resource tools only, not in Task home, Focus desk or Configuration. An open notebook temporarily hides on these surfaces and restores when you return to a resource; explicit closing cancels that preference. Parking distractions and resume notes remain available.

Ordinary exit from an active task proceeds through the checkpoint review, One more thing?, a separate generated session puzzle, and typed verification. The encore menu offers voluntary one-, two- and five-minute sprints, a useful next step and a break. The puzzle offers a hint after 15 seconds and a skip reminder after 30 seconds, with direct verification available throughout. Emergency exit remains independent. No puzzle, sprint, timer or progress is required to leave.

### Work-surface utilities

The task editor uses F7 to validate, Ctrl+S to save, and View feedback to open the full selectable report. The browser Page menu offers Copy page title and address and Page information; Open URL in the address strip opens a separate tab. Application controls offer View diagnostics as a selectable report. Notebook page options and Find actions include Copy active page Markdown, including the second pane when targeted. Test whichever physical Windows keys are present; a Copilot key is tested separately.

### Research and original-inspired browser behavior

Browser Page → Cite website page (MLA 9) creates an editable Works Cited draft or direct Markdown link. Review the prefilled title and URL, enter verified optional author, site, publisher and publication date, and clear the access date if not needed. Plain copies need final-document italics; Markdown copies mark the website title. No metadata is inferred or uploaded. Find actions offers the citation tool when a browser is selected. Duplicate active page copies notebook text without sharing revisions or bookmarks; the notebook finder can copy a selected source excerpt. The theme gallery shows all four phase totals. Configuration → Focus → Session behavior offers original-inspired local browser keys (next session), which disables WebView2 developer tools while restrictions are active. This is not a restoration of the initial system-wide hook: Windows recovery, accessibility, native apps and normal exit remain independent.

### Contextual actions

Right-click or use Shift+F10 on a resource in the toolbar or Task home to open, copy its target/name, show or hide, organize or explicitly close its view. Close uses the existing release-aware workflow and a confirmation. Manage tabs provides the same existing selection actions from a row menu; right-clicking a selected row preserves a multi-selection, while clicking another row replaces it. Right-click empty list space does not act on a prior selection. Task selection, Find actions, notebook finder and recently closed websites offer row-specific copying and existing explicit actions. Notebook source and formatted editors retain editing/spelling commands and add page utilities. The page picker menu acts on the active pane. Browser address-field context actions include citations and page information without changing website-content context restrictions. Theme cards can be favorited directly without choosing the palette, or copied by name/colors. Preview still requires explicit Save to apply.
