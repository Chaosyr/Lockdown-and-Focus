# Local data, exit and recovery

[User guide](USER_GUIDE.md) · [Quick start](../README.md#getting-started) · [Help](TROUBLESHOOTING.md)

Find the right exit, understand persistence and recover local drafts or window access.

<details>
<summary>In this chapter</summary>

- [Leaving, startup and recovery](#leaving-startup-and-recovery)
- [What survives a new session?](#what-survives-a-new-session)
- [Local data and history](#local-data-and-history)
- [Local data safety: recovery, selective backup and restore, storage and revisions](#local-data-safety-recovery-selective-backup-and-restore-storage-and-revisions)
- [Workspace diagnostic centre, performance health and offline readiness](#workspace-diagnostic-centre-performance-health-and-offline-readiness)
- [Reviewing recorded sessions](#reviewing-recorded-sessions)
- [Review a read-only report](#review-a-read-only-report)
- [Prepare a report excerpt](#prepare-a-report-excerpt)

</details>

## Leaving, startup and recovery

Normal exit, End session and normal close use five active-task stages. The review shows your next action. Expand **Remaining steps** for the checklist and **Copy checkpoint** for sharing options. On the [cabinet puzzle](PRACTICE.md#inscryption-puzzles-and-local-sliderpuzzlesapi-files), choose **Skip puzzle & continue** to move on immediately.

Review unfinished responsibilities, solve or skip the optional puzzle, confirm 1000%, confirm 10000%, then type the statement. The final button performs the requested action directly. Cancel remains available while typing. The review shows recorded progress, remaining steps, an optional resume note and alternatives to leaving. The declaration is selected from 214 templates, stays fixed during a dialog and avoids immediate repeats; the original wording remains available:

> I, {name}, confirm that I have completed my task "{task}", as well as I am able, and confirm that I am ready to exit.

Emergency exit has its own task-independent statement:

> I acknowledge that my task may be unfinished, and I choose to exit Lockdown and Focus now.

The direct button and Ctrl+Shift+F12 while the WPF workspace has focus open the emergency prompt. Cancel returns without ending the session. If the app freezes or prompts are inaccessible, use independent Windows recovery. No progress, note, timer or file save is required for either exit.

The optional keyboard filter is active only for the foreground workspace during an active session, and browser-local restrictions are released together with it through **Disable focus restrictions…**. This release is irreversible within the current session. Session behavior has separate optional extended shortcut and Reduce accidental Start-menu activation preferences for future sessions. Start masking attempts a dummy input pair after the physical Windows-key down, with a best-effort attempt on a short tap's release if still pending; neither physical modifier event is swallowed. Configuration → Focus → Keyboard filter status reports the active registration, latest injection result and next-session preferences without recording input. Input accepted is not proof that Start was suppressed. Test outside the status dialog with the workspace itself in the foreground; external windows and owned dialogs are intentionally excluded. The task selector also offers Edit or create tasks directly. Find actions accepts common terminology (browser, timer, colors), and search-list Home/End jump to first/last result. The focus block queue has a separate new-draft action and disables unavailable editing actions. The application must preserve Windows recovery, accessibility and independent desktop controls.

**Windows Search & Start menu…** under Configuration → Application adds or updates a current-user Start menu shortcut to the running executable, or removes it. Refresh after moving the portable application. Windows Search indexing is controlled by Windows and may be delayed. This does not enable launch at sign-in.

Startup preference is available before a session. It registers an ordinary per-user startup entry only on explicit confirmation and opens task selection at the next sign-in. It does not auto-start a task, relaunch after exit, restore restrictions, or recreate a removed entry. The in-app option is unavailable during an active session even after releasing restrictions. Use Windows startup settings or Task Manager if needed.

## What survives a new session?

| Item | Behavior |
| --- | --- |
| Goal, units, completed count, explicit objective, check-in preference | Restored from the retained task checkpoint. |
| Checklist descriptions, order and ticks | Restored exactly; reusable templates are separate. |
| Parking lot | Restored for the same configured task name. |
| Reusable defaults and resume notes | Independently saved and removable. |
| Current sprint, working interval, active break and reminder deadline | New session starts fresh; preference can schedule a new reminder. |
| History recording | Independent opt-in, with an optional saved default. |
| Flashcards and review schedules | Restored for the same configured task from separate versioned local storage; exact notebook source references stay attached. Review mode selections and pause state are temporary. |
| Cloze exercises | Restored for the same configured task from separate versioned local storage; captured passage, page identity and title stay read-only. Typed review answers and reveal state are temporary. |
| Vocabulary entries | Restored for the same configured task in a separate notebook; captured citations and excerpts stay attached and remain separate from the spelling dictionary. |
| Practice tests and answer keys | Restored for the same configured task, including sections, explanations and separate editable keys. Review selections, answers and feedback are temporary. |
| Evidence cards | Restored for the same configured task from separate task-local versioned storage; source claims and personal analysis stay separate, and no truth ratings are generated. |
| Research questions | Restored for the same configured task with status, resolution text, notes, stable resource keys and notebook passage links; missing resource or passage associations are reported on return. |
| Citation passages | Restored for the same configured task from separate versioned local storage; explicit citation uses stay linked to verified notebook excerpts and missing associations remain visible. |
| Cached tools | Session-local. |

Checkpoints are keyed by configured task name, case-insensitively after trimming. In the structured Task manager, renaming a task moves all task-local files, backups and notebook revision batches to the new key and updates the remembered task; it refuses to overwrite data for an existing name. Case-only renames keep the same key. The raw CSV editor does not infer renames. Session history keeps the task name recorded at the time. Storage failures are reported and never make exit contingent on a successful write.

## Local data and history

Open **Dates, duration, progress and page options** to narrow sessions by local start date, elapsed time, non-break duration, recorded breaks, numeric targets or checklist state. Today and Last 7 days include today. Swap dates corrects reversed ranges. Non-break duration is recorded elapsed time less breaks and cannot establish activity.

Use **More history actions** for an exact task filter, same-day lookup, selected progress, timestamps with offsets or matching totals by task across pages. Reset filters restores the full list. Deleting history still affects every record.

The task CSV is separate from local focus data, stored under `%LOCALAPPDATA%\LockdownAndFocus\Focus`. Accepted task checkpoints include independent notebook pages and parking notes in local JSON; historical notebook revisions are stored in separate immutable batches; they are not encrypted by a separate application mechanism. Do not use the parking lot for secrets on a shared Windows account.

History is off by default unless you opt into a saved default in Session behavior. Enable or disable a particular session in Focus Tools → Breaks & history. Opted-in sessions save an initial record, updates after relevant actions and periodic checkpoints about every 30 seconds. Finalization replaces the same session ID. Revoking current consent removes its checkpoint; deleting history stops current recording without changing future consent or retained task content.

History is accessible from Configuration and, when shown, the footer. It refreshes about every five seconds and totals all readable records, not only the up-to-200 visible rows. Advanced filters explain Alt+A expansion, quick ranges and Clear dates report the exact applied dates, records per page reports the chosen page size, empty results count active view options, and Escape outside editors clears only search. Advanced filters explain Alt+A expansion, quick ranges and Clear dates report the exact applied dates, records per page reports the chosen page size, empty results count active view options, and Escape outside editors clears only search. A current session replaces its saved checkpoint, duplicate IDs count once, and interrupted records use their last recorded duration. History stores task name, start/end/checkpoint times, counts, units, break durations and outcome; it does not include parked notes, display names, browsing or input activity. Progress values in history are cumulative task checkpoint values, not necessarily units completed during that session. Selecting a row shows an exact timing, progress, checklist and outcome summary. Alt+Up and Alt+Down move to the previous or next visible record. Use **Show all sessions** from an empty result list, **Hide current session** to exclude the live recording, and row actions to restrict to one unit, restore all units, or copy matching sessions as RFC 4180 CSV with preserved embedded line breaks.

See [development guide: local storage](DEVELOPMENT.md#local-storage-and-compatibility) for file roles. Clearing history does not clear notes, checklists, task defaults, resume notes or theme preferences.

## Local data safety: recovery, selective backup and restore, storage and revisions

Open **Configuration → Tasks → Data & advanced tools → Local data safety…** or **Find actions → Local data safety**. The modal window has three tabs and changes nothing when opened. If a previous session did not close normally, startup opens the Recovery tab with a status notice; that notice never starts a task session, browser resource or native application.

**Recovery** shows whether an interruption marker is pending, the interrupted task, the last successful checkpoint timestamp, current notebook page count and retained revision count. It states the pending-save limit clearly: edits after the last successful checkpoint were never flushed to disk and cannot be recovered by the notice. **Inspect checkpoint…** opens the existing read-only checkpoint integrity report. **Open task history…** opens the existing task history window for explicit revision inspection, comparison and restore. **Clear recovery notice…** removes only the marker after confirmation; checkpoints, revisions, notebooks and history stay intact. Normal session end, normal close and Windows session ending clear the marker automatically.

**Backup and restore** selects any combination of task definitions, notebook and task data, workspace settings and palettes, plus the configured tasks used for task definitions, task-local records and task palettes. **Export backup…** writes only selected allowlisted local files to one zip file chosen by you, with a versioned manifest and SHA-256 hashes. Browser caches, browser site data, session history, the last-task file, temporary files, backups and unknown files are excluded. **Preview restore from backup…** validates the manifest, schema, archive and target paths, categories, task hashes, sizes and hashes, then lists every reviewed entry as **New**, **Same** or **Different**. No file changes during preview. If any entry is Different, you must check **Allow replacing different existing entries with reviewed backup copies (keeps .bak copies)** before **Restore reviewed backup…** is enabled, and you still confirm the restore. Same entries are skipped. Replaced files keep `.bak` copies. Selected task definitions merge into the current configuration while unrelated tasks remain; malformed current `Contexts.csv` blocks restore and is never rewritten or discarded. Unlisted local files are never deleted. Restored workspace settings or palettes may need a restart to appear in already open controls.

**Storage and revisions** lists each configured task with known local file count, disk usage, readable retained revision count, revision batch files and bytes, last checkpoint time and readability. **Export selected task data…** creates a selective backup for that task. **Delete retained revisions…** shows an impact preview with revision count and bytes and requires confirmation before calling the existing explicit clear operation. Current accepted notebook pages, checkpoint progress, checklist, parked items and notes stay intact; deleted revisions cannot be restored afterward. Revision history is never deleted automatically, no automatic eviction or size ceiling is applied, and opening or refreshing the window changes nothing.

## Workspace diagnostic centre, performance health and offline readiness

Open **Find actions → Workspace diagnostic centre** or **Tools & actions → Workspace diagnostics**. **Reports** lists five read-only local sections: WebView2 runtime availability, workspace embedding counts, redacted local storage metadata, local speech voices and notebook spelling configuration. Choose sections with the checkboxes, review the preview, then **Copy selected** or **Export selected…**; only selected sections are copied or written. Raw profile paths are redacted, and note text, task names, dictionary words, file contents and secrets are never included. Observed state is not a compatibility, security, privacy or health certification. **Refresh reports** reads local observations again without changing state.

**Offline readiness** checks only explicitly selected local executable resources, cached website icons and selected soundscapes. Each row shows Available offline or Needs attention with redacted local references. **Check local readiness again** rechecks local files and caches only; it never probes or prefetches websites, bypasses restrictions, launches resources or delays puzzle skipping and recovery. **Performance health** runs only when **Measure now** is chosen: one deliberate local sample of in-memory notebook save preparation, preview parsing and preview rendering on the current snapshot, with page and character conditions. The last sample stays in this window only, can be cleared or copied, and is not saved or used for background tracking; it is not a universal speed claim.

## Reviewing recorded sessions

In Local focus history, expand Date, duration and page options for inclusive start-date filters, a minimum elapsed duration, a recorded-break filter and adjustable page sizes. Sort by recorded non-break time, break time or break count as well as the existing options. Reverse sort order reverses the result without changing the selected field, Page jump moves directly to a page, and the status summarizes active view choices and the last refresh time. More history actions and the result context menu can copy the current page, matching time totals, selected task name or timing breakdown, or locate the current opted-in session (resetting filters). Page Up/Page Down move through search rows; Alt+R resets filters and focuses search; Ctrl+C copies matching summaries when the result list has focus; F5 refreshes the view and Ctrl+F focuses search. Empty-state text distinguishes no saved sessions from no matching filters. Filters and page presentation do not alter saved sessions.

## Review a read-only report

Open **Marks**. Mark the current line or find a phrase and mark all hits. Change the query to build a combined set. Copy the marked text or just the line numbers. Use Set range start, move to the other end and Select range. Navigation wraps. Error, warning and URL searches are literal text helpers. They never open links. Marks and review history disappear on close.

Use **Insert emoji or symbol…** in a notebook or Markdown draft context menu (or Emoji & symbols in a draft toolbar). Search or choose a category, select a tile and Insert selected, or double-click it. Cancel leaves text untouched. Copy remains available; the global header picker remains copy-only. The selected text is replaced only when its original source and task/page identity still match.

Theme previews: Detailed workspace cards show sample tabs, selection, progress and all five typography roles. Turn off Detailed workspace cards for the compact gallery. Live preview can show the workspace, notebook or both; the footer responds to visibility preferences. These are local representative samples, not hosted websites or desktop windows. Save is still required to apply any changes.

Find actions now shows selected-action details and separate copy feedback; optionally prefer recent actions within equal search ranks. The session-local recent command list retains all distinct commands used in the session. Notifications provide direct Copy visible and Reset filters actions, retain all local reminders until explicitly cleared, and discard Windows snapshots when hidden. Gallery paging is available above and below the cards, and Ctrl+PageUp/PageDown while a card is focused moves between pages without selecting a theme.

Workspace pickers expose accessible row names, Shift+F10/Menu-key and right-click row actions, explicit empty-copy feedback and search/result accessibility help. Notebook page source search runs off the UI thread against a local page snapshot, with a busy indicator, cancellation, total match count, copy full page, and double-click to open. Changing the query cancels outdated results. Sort a completed notebook result set by title or match count without rescanning; row actions preview full source and copy result titles or match counts. Recently closed websites retain the visible selection when filtering does not change results; search by name or host, sort by host, and use row actions to copy visible addresses or the selected host. Theme gallery retains the current page when reloaded with unchanged filters.

Citation drafts offer captured title/URL restoration, optional metadata clearing, access-date controls and direct Markdown link copying. Website appearance displays a representative 24-hour schedule and the next scheduled switch; changes still require Apply. Group assignment can sort by membership and previews the number of affected resources. Session timeline and recently closed websites no longer discard older entries at fixed counts; both remain session-local. Notebook page names warn about duplicates but keep distinct page identities.

Application discovery dialogs offer exact identity copy actions, contextual shortcuts, filter resets and improved keyboard navigation. No discovery or copy action launches an application. Puzzle question pools grow alongside new families; the optional puzzle still permits immediate skipping.

Theme gallery search also covers phase, fonts and hex colors. Filter by text contrast or installed fonts; sort favorites or heading fonts, jump to first/last page, copy typography roles, and browse collections directly. The matching phase counts are independent of global catalogue balance. Imported palettes remain drafts until Save.

Keybindings can be searched and filtered by scope, changes and unbound state; copy the visible reference or reset only visible bindings. Personal dictionary drafts show unique, invalid, duplicate, added and removed counts and the current line/selection size. Search with Ctrl+F, F3 and Shift+F3, optionally matching case or whole trimmed lines. Find invalid or duplicate lines, select or remove a current line, remove only duplicate words while preserving other draft lines, copy matching lines, and inspect additions or removals independently. Sort in either direction, restore saved words or clear the draft after confirmation. Review and explicitly append new valid clipboard words; file import and export remain available. Only Save persists changes. History can pause auto-refresh, jump to first/last page and copy matching summaries. Themes retain the four permanent phases plus eight selectable brighter/deeper subdivisions.


The optional text puzzle offers **Copy puzzle details → Copy question** and **Clear answer** without reopening the puzzle. Focus Tools offers draft restore and copy actions for goals, break preferences, resume notes and planning; saved note/default deletion requests explicit confirmation. The checkpoint can copy the recorded summary and the optional draft note independently of saving.


Workspace settings show separate draft-change and operation feedback. Individual sizing sliders can restore their saved value; Sizing, Notebook, Typography and Visual comfort offer scoped restoration.

## Prepare a report excerpt

In a read-only report such as Application window diagnostics, expand Line navigation, display and copying → Prepare excerpt. Use Selection lines for complete lines touched by the selection. Choose a range, search phrase, context and exclusions. Enter literal strings to mask, one per line. Blank filters are optional. Choose Preview and inspect every line before Copy preview. Masks are case-insensitive text replacements and can miss variants or partial values. Never assume the output is anonymous. Changes clear the prior preview. Closing leaves the original report unchanged.

[Return to the guide](USER_GUIDE.md)
