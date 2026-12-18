# Lockdown and Focus

A personal fullscreen focus workspace for Windows. Bring the websites, desktop applications, instructions and progress you need for a task into one place, whether you are reading, studying, writing or developing.

Lockdown and Focus is a voluntary commitment device: it gives you a reason to pause before leaving, not a way to prove that you have completed your work.

[Getting started](#getting-started) · [Features](#features) · [Recovery and limitations](#recovery-and-limitations) · [Documentation](#documentation) · [Support](#support-the-project)

## Features

| Area | What you can do |
| --- | --- |
| Configuration | Create tasks in a tabbed editor, add websites and discover or browse executables, validate drafts, search local task names, rename tasks with explicit task-data migration and preview the selected task. |
| Task home | Quiet overview of the next action, resume target, intention, optional session plan, goal, checklist and break. Dedicated Planning, Research & resources, Notebook & notes and Session & settings pages keep advanced controls discoverable without displaying them all at once, including task handoff, parking triage and session retrospective. |
| All tasks | Review configured tasks, saved progress, remaining self-reported units, entered time estimates, checklists, next actions, objectives and deadlines without starting another session. Search, filter by task, deadline range, estimate status or size and read state, copy workload details, review read problems or open the existing agenda; review a task before confirming it. |
| Focus desk | Work with a larger timer, optional preset or custom sprints, prominent voluntary timer reminders, milestones, and quick progress actions. |
| Websites | Cached WebView2 tabs, dark rendering, local ad filtering, optional unpacked uBlock Origin/Lite integration, navigation, zoom, mute, page information, editable MLA 9 drafts, Markdown links and copyable page references and external-browser access. |
| Desktop applications | Launch or select compatible windows and choose among four presentation modes. |
| Task checkpoints | Retain goals, optional smaller minimum viable progress, checklist ticks, next actions, definitions of done and independent parked thoughts across sessions. |
| Writer's notebook | Multiple uncapped Markdown pages, opt-in formatted editing, split views, stable internal page/heading links with backlinks and broken-target badges, a simple table editing assistant, footnote and reference management, reusable plain-text snippet shells with editable placeholders, formatted Markdown/HTML/PDF/DOCX document export with saved output profiles and preview, advanced literal/regex find-and-replace with heading scopes and snippet preview, local reference link review with opt-in URL checks, presentation-only writing readability aids, a parser-derived structure inspector, presentation-only fold view, structured outline-section editing, counts, local mixed-English spelling, bookmarks, incremental autosaves, unlimited retained revisions and portable backups. |
| Appearance | Browse 11,080 theme presets (1,385 named families; 2,770 per permanent phase and 1,385 per subdivision; 4,088 historical automatic companions awaiting individual design) in sortable 24-card pages, including 168 Researcher palettes (21 named families), with optional five-role typography, personal overrides, task palettes, favorites and theme exchange; optional workspace reading tint, blue-light reduction and Comfortable/Standard/Compact spacing density presets. |
| Session tools | Voluntary breaks, contextual exit reflection, distraction parking, scratchpad, eleven account-free recorded downloads, a CC0 vinyl import, seven factory soundscapes, saved mixes, channel/master controls, session-local mixer drafts, Windows media-session controls, custom local audio, optional Windows TTS reminders and opt-in session history. |
| Workspace | Searchable tab manager with independent view and visibility filters, bulk hide/show, retained tab order, widths, groups, pinned resources and restorable addresses; optional customizable secondary command toolbar; explicit URL entry, reopening and layout profiles; monitor-aware remembered dialog sizes and positions with reset. |

The interface uses plain Fluent Dark by default, with matching Fluent Light controls for light palettes, icon-labelled tools, responsive dashboards and compact/full presentation. Native apps and websites retain their own appearance, apart from optional browser dark rendering and ad-slot hiding. No external browser or native application is filtered.

### Navigation and contextual actions

Right-click or use Shift+F10 on workspace resource buttons, supported result rows, theme cards and notebook editors for contextual actions. Opening a menu does not launch or close a tool. **Tools & actions** groups session utilities; tab context menus group organization and copying. Recent commands reset at the session boundary.

### Desktop utilities

The header offers a local clock, with optional Windows regional formatting, 12/24-hour time, seconds and date, plus date/time-zone details and copyable local timestamps. Click the clock for the local calendar, or the read-only system status area for workspace quick settings. **Emoji and more** provides a local character picker with memory-only recents, compact tiles and direct insertion through notebook and Markdown-draft context menus.

The command center opens a read-only contextual shortcut reference for the focused notebook editor or workspace, with search, saved custom/unbound/conflict state and a Keybindings link. It also opens an accessibility overview for contrast, typography, sizing, motion, shortcuts and honest assistive guidance with direct settings routes. Workspace settings shows live dependency indicators for the current draft and offers related-section buttons.

Checklist completion and quick progress changes offer a nonmodal footer Undo bar with exact-action labels and no focus theft. Concise UI Automation status announcements cover saved state, errors, reminders, puzzle feedback, undo and optional navigation; Workspace settings chooses Off, Important, Standard or All. A Keyboard navigation map lists toolbar, resource, notebook and footer regions with current focus, saved shortcuts and availability, and Ctrl+Shift+F3–F6 move focus locally while Ctrl+Shift+F12 recovery stays fixed.

Plan a session inside the existing intention and stopping-point start dialog with an optional collapsible selection of saved objectives, configured resources and a session-only estimate; selecting a resource does not launch it and Cancel leaves the active session unchanged. Review the optional plan from Task home or Focus desk, lower a full target from Focus tools → Progress with previous and revised values kept distinct from achievement, and set an optional smaller minimum viable stopping point alongside the target and intention/done controls. None of these thresholds gates leaving, recovery or breaks. Task handoff shows an accepted-progress summary, saves or edits a resume note and copies explicitly selected parked ideas to another configured task after confirmation with source links while keeping the source unchanged and never launching destination resources. Parking triage groups, searches and labels parked items as idea, follow-up, distraction or future task while keeping original text and task identity. An optional session retrospective combines accepted progress, checklist, next action, plan and saved-note counts with user-entered obstacles and reflection, live preview and Copy summary; it writes no file and performs no activity or attention tracking. Optional task-local flashcard decks support manual cards or explicit capture of selected notebook text with exact source references and tags, validated local JSON import/export, answer reveal and an optional spaced review queue with user-reported Again/Hard/Good/Easy ratings, 1/3/7-day postpone controls, next review dates and schedule reset without streaks, penalties or exit effects. Study review mode shows explicitly selected cards, notebook notes and temporary questions in a read-only view with keyboard navigation, pause and exit while preserving task, progress and restriction state. Optional task-local cloze exercises hide chosen spans in exact manual or notebook-captured passages with editable alternatives, preview, reveal and answer checks. A separate vocabulary notebook stores words, user-confirmed meanings, contextual excerpts and review status from manual entry, notebook selection or an explicit website Page menu action, and stays separate from the spelling dictionary. A practice test builder keeps manually authored questions, sections, alternatives, explanations and editable answer keys separate, with untimed review that distinguishes unanswered from incorrect. None of these tools adds an exit, break, recovery or progress gate.

The notification button opens a local drawer for voluntary reminders and optional explicitly requested, read-only Windows notification snapshots, with search and source filtering. Windows Do Not Disturb remains a user-controlled OS setting; Windows access may require a notification-listener-capable package.

### Deadlines and objectives

Open Deadline & objectives on Task home → Planning, Plan on Focus desk or Tools & actions → Planning and progress to track extra counters independently of the primary checkpoint. An optional remaining-minute estimate stores what the user enters, separate from measured session elapsed time. All tasks and Agenda show remaining recorded units, due dates and entered estimates with task/date/estimate filters. Selecting a task opens a preview for confirmation. See the [user guide](docs/USER_GUIDE.md#3-record-work-and-take-breaks).

### Focus retention and optional reading

In Workspace settings → Visibility, enable the optional break-return card to see the next action and a link to the previous notebook page when you resume. Continue hides it once, and Dismiss for session silences it until the next session.

**Workspace settings review.** Workspace settings → Profiles, compare & preview opens the comparison tab, focus profile presets and responsive layout simulator (also available from Find actions and the notebook settings menu). Comparison filters draft/saved/default rows and restores only selected rows into the draft; profiles preview presentation changes and apply only to the draft with Undo last preset; the simulator previews narrow/wide widths, zoom and density with overflow markers without resizing the workspace or foreign apps. Colors, typography, personal overrides, keybindings, behavior, history, restrictions and the Save/Cancel boundary stay unchanged. See the [user guide](docs/USER_GUIDE.md#workspace-settings-review-and-layout-preview).

Workspace settings include a working-time intention reminder interval and an opt-in default for local Windows spoken reminders in future sessions. The browser's Read aloud menu supports page text, selection, pause/resume and stop. Speech is local and explicit; navigating away or hiding a tab cancels reading. Optional puzzles are organized into nine equally represented categories with 612 selectable families (68 per category; 628 stable generator IDs including retained internal variants). Inscryption cabinet sliders count as one Minigames family. Puzzle skips and existing recovery remain available.

**Workspace diagnostic centre.** Open Find actions → Workspace diagnostic centre or Tools & actions → Workspace diagnostics. Read-only reports cover WebView2 runtime, embedding counts, redacted local storage metadata, local speech voices and notebook spelling; choose sections to copy or export. Offline readiness checks only explicitly selected local resources, cached icons and selected soundscapes with local retry and no website probing. Performance health records one on-demand local notebook sample with conditions and stays in the window; no background tracking. See the [user guide](docs/USER_GUIDE.md#workspace-diagnostic-centre-performance-health-and-offline-readiness).

**Reading positions and local desk.** Save an explicit web reading bookmark with a heading, visible text locator or bounded scroll fallback and a required note from a browser tab's Page menu; resume validates the current page, reports changed pages and offers fallback plus explicit saved-address opening. The reading desk also opens an explicitly chosen local text or Markdown file read-only beside a read-only notebook snapshot, stores manual text line or PDF page/section locators and required notes, and never renders PDFs, scans folders or saves positions automatically. Browser accessibility adds an independent per-site CSS-only reading ruler with off, movable line guide and paragraph emphasis modes for top-level pages. See the [user guide](docs/USER_GUIDE.md#reading-bookmarks-local-reading-desk-and-reading-ruler).

**Task library: archive, restore, recurring templates and resource sets.** Open **Configuration → Tasks → Task library and archive…**, **Choose A Task → Task library…**, or **Find actions → Task library and archive**. The modal draft has three tabs: **Archive and restore** hides, searches and explicitly restores task definitions while keeping associated notebooks, checkpoints, revisions, checklist defaults and history in task-local storage; **Recurring templates** defines explicit Manual, Daily, Weekly or Monthly templates with resources, unchecked checklist defaults, duplicate-name and issued-period checks, and creates new instances only on explicit request; **Resource template sets** saves reusable groups of configured resource descriptors and copies only selected nonduplicate resources into a task. Nothing launches, attaches, schedules, starts a session, scans files or deletes task-local data. Choose **Save changes** to commit the legacy CSV task configuration with backup and stale-change checks plus the workspace task library with its own backup and stale check; **Cancel** discards all pending changes. See the [user guide](docs/USER_GUIDE.md#task-library-archive-restore-recurring-templates-and-resource-sets).

**Local data safety: recovery, selective backup and restore, storage and revisions.** Open **Configuration → Tasks → Local data safety…** or **Find actions → Local data safety**. **Recovery** shows whether an interrupted-session marker is pending, the last successful checkpoint timestamp, page and retained revision counts and an honest pending-save limit; it offers read-only checkpoint inspection, the existing task history window and clearing only the notice. Startup with a pending notice opens this tab without restarting a session, resource or application. **Backup and restore** exports only selected categories and configured tasks into one zip with a versioned manifest and SHA-256 hashes; browser caches, session history, temporary files and unknown files are excluded. Restore validates schema, paths, categories, task hashes, sizes and hashes, previews every entry as New, Same or Different, requires explicit approval for differing entries, keeps `.bak` copies, merges selected task definitions while preserving unrelated tasks, blocks malformed current configuration and never deletes unlisted files. **Storage and revisions** shows per-task known files, byte usage, retained revisions and checkpoint timestamp; selected task export and explicit revision deletion include an impact preview and confirmation, with no automatic eviction or ceiling and current accepted pages preserved. Workspace-level backup settings also include the optional `command-toolbar-v1.json`, `dialog-geometry-v1.json` and `document-export-profiles-v1.json` files, each with `.bak` recovery on change. See the [user guide](docs/USER_GUIDE.md#local-data-safety-recovery-selective-backup-and-restore-storage-and-revisions).

**Workspace presentation: optional command toolbar, density and remembered dialogs.** **Configuration → Appearance → Command toolbar…** and **Find actions → Custom command toolbar** open a draft editor for optional secondary commands (focus tools, quick progress, parked thought, plan, find actions, tools, history, compact view and local data safety) with add/remove/move, Save/Cancel, backup and stale checks. The optional bar stays hidden when empty; primary footer, task, configured resource, reload and Emergency exit controls are never removed or hidden. **Find actions → Reset command toolbar** or the editor reset clears it after confirmation. **Configuration → Appearance → Sizing and spacing…** offers Comfortable, Standard and Compact spacing density independent of font size and workspace zoom, with live preview, retained minimum hit targets, existing templates/high contrast and a representative layout simulator; nothing changes until Save. Resizable manual-size dialogs remember logical width, height and usable location in `dialog-geometry-v1.json`, clamped to the current monitor work area after zoom and DPI changes; off-screen or disconnected-display coordinates return inside bounds. **Appearance → Reset dialog sizes and positions** or the matching Find action clears persisted and per-process layout after confirmation. See the [user guide](docs/USER_GUIDE.md#workspace-presentation-optional-command-toolbar-density-and-remembered-dialogs).

The optional cabinet automatically retrieves mapped vanilla sigil and variable-stat PNGs from https://ingoh.net/inscryption/textures/all/ into a per-user cache; it works with text labels offline and does not require manual asset export. Game artwork remains the property of its respective rights holders and is not bundled. Local override and text-only modes remain available. An Act 2-inspired tray adds session-only tile scale, symbol/text sigil display, motion speed, reduced motion, high-contrast board, live preview and card-name controls, direct upper/lower edge clicks and arrow-key play. A step-by-step replay explains the local model and direct damage, and the standalone puzzle workshop edits, validates, undoes, previews, opens/saves/copies portable .pdef layouts and optionally applies a board without requiring a solution. Presentation and workshop actions never change combat rules or recovery.

Recorded session history supports inclusive date and duration filters, search scopes with case and whole-word matching, exact task, unit, start time/day and break filters, more sorts, keyboard paging, tab-separated row copy, average elapsed totals, separate advanced-filter reset and direct navigation to the current opted-in session. History adds reverse sorting, direct page jump, active-view and refresh summaries, Ctrl+C summary copy, Alt+R reset, Page Up/Page Down search-row navigation, explicit empty states, selected-session details, Alt+Up/Alt+Down record movement, CSV copy, unit-scope actions and a hide-current-session filter. Workspace pickers add result-row tooltips, Page Up/Page Down movement, action help text, accessible row names, Shift+F10/Menu-key row menus, empty-copy feedback and clearer search guidance; the theme gallery adds named paging controls, favorites count, disabled-state clear feedback, Ctrl+F/Ctrl+Home/Ctrl+End, draft-relative brightness sorting, arrow-key card focus, fallback-font filtering, previous-preview history, retained compare controls, Alt+D card detail and light/dark control polarity.

The personal dictionary editor includes case-sensitive and whole-line search, invalid and duplicate line navigation, addition/removal review, draft-only cleanup and an explicit clipboard word-list preview. Save commits accepted vocabulary; Cancel leaves the saved list unchanged.

Notebook templates provide five built-in study/writing structures and explicit task-local snapshots with exact Markdown previews, new page titles, field/case/whole-word search, source/category filters, sort orders, template statistics, copy actions, preview wrapping, filter reset and keyboard or row context actions. **Link reading progress** displays a live primary or extra counter on the current page. Progress remains self-reported. Notification review adds independent sender/body filtering and targeted local copy actions.

Optional notebook writing targets use the existing page statistics, with signed session change and explicit reset. Reusable checklists support editable previews, duplicate review and non-destructive merge/append. The [feature roadmap status](docs/FEATURE_ROADMAP_STATUS.md) distinguishes implemented source from owner-run validation and pending proposals.

**Notebook writing.** Page options offers centred and wide writing, local document review, session navigation, same-page revision comparisons and a read-only checkpoint report. An optional session-only Minimap shows headings, bookmarks, search hits and the viewport beside the primary page with click/drag, wheel and keyboard navigation. **Links…** searches pages and headings to insert stable internal links, lists backlinks and broken-target badges, locates source spans and opens resolved targets; page renames keep links resolved without rewriting text. **Table…** edits a simple GFM pipe table in a grid with row, column and alignment controls, preserved escaped pipes and an exact source preview. **Footnotes…** lists definitions, uses, missing/duplicate/unused labels, inserts unique-label notes and previews explicit renames as one undoable edit. **Find and replace…** runs literal or bounded regex queries in the whole page or a heading section with snippet preview, match navigation and one undoable replacement. **Review reference links…** checks local Markdown references and internal targets, with explicit opt-in external URL reachability checks. **Writing aids…** opens a presentation-only view with paragraph/sentence focus, column width, line spacing and long-line markers. **Structure…** opens a parser-derived tree of headings, lists, tables, footnotes and fenced blocks that locates exact source spans without rewriting text. Fold selected heading bodies or fenced blocks in a read-only view with hidden-line counts and automatic search-hit reveal. **Move section…** previews sibling heading moves, resulting Markdown and affected relative or in-page links, then applies the exact swap as one undoable edit. The notebook status shows when the current edit was acknowledged. In Emoji and more, use Shift+F10 for pins and Unicode copy formats. Click the clock for agenda filters and date tools. See [writing and review](docs/USER_GUIDE.md#write-and-review-a-notebook-page).

**Emoji and more.** Search the offline Unicode 18 catalogue by name or code point. Page through results and opt into size memory until restart. Read-only reports now support temporary marks and copying line references. See [picker and report controls](docs/USER_GUIDE.md#characters-and-window-sizing).

**Source review.** In Groups, open the research table to draft web citations in five formats, record edition, revision, access date and an optional local checksum, or compare possible duplicate resources. See [source review](docs/USER_GUIDE.md#draft-and-compare-sources-in-groups) for review and export steps. Read-only reports can now preview filtered excerpts before copying.

**Reading queue.** Use Groups → Reading queue to prioritize retained resources, resume one tab and mark reading complete manually. Use Find & review queue for non-destructive navigation and group summaries. The clock calendar also includes a date range and workload planner with weekday presets, exclusion management and minimum daily capacity.

**Research in Groups.** Choose Research table and bibliography to classify existing resources, record reading status, link a notebook page and edit private notes. Review each citation explicitly before exporting the group to a new text file. No page contents are fetched. See the user guide for identity and retention details.

**Research synthesis.** Evidence cards keep source claims separate from counterevidence, uncertainty and personal analysis without truth ratings or forced categories. Research questions track Open, Partial and Resolved status with stable group-resource and notebook-passage links, missing-association reporting and verified jumps. Citation passages link explicit citation uses to saved source metadata and exact notebook excerpts, show missing associations and copy read-only metadata; nothing opens or loads externally without explicit action. All three use task-local versioned storage with backup and stale-write checks. See the [user guide](docs/USER_GUIDE.md#research-synthesis).

**Text snippets and formatted document export.** **Text snippets…** opens a searchable chooser for read-only built-in citation shells, fenced code and note structures plus task-local saved snippets with category/search filters, Add/Edit/Delete, `.bak` backup and stale-change checks. `{{placeholder}}` values are edited in a secondary dialog, and **Insert snippet** writes plain text as one undoable edit only after rechecking the task, session, page, editor, source and selection; templates are never executable commands. **Export formatted document…** selects pages, Markdown/HTML/PDF/DOCX format, margins, local fonts and typography, page titles, page breaks, read-only preview and warnings. Built-in Study sheet, Research report, Review handout and Plain Markdown profiles plus validated saved profiles use the same shared pipeline; profiles persist globally in `document-export-profiles-v1.json` with `.bak` recovery. Hidden HTML comments, private passage comments and task metadata are excluded unless explicitly selected; remote and local images are never fetched and formatted output replaces them with explicit `[Image not embedded: alt]` text, while raw HTML, pipe tables, PDF font substitution and unsupported characters are reported. Source pages stay unchanged and a file is written only after **Export document**. See the [user guide](docs/USER_GUIDE.md#reusable-text-snippets-and-formatted-document-export).

**Reading notes and sharing.** Passage comments attach private notes to selected notebook passages, show margin markers for the active page and open a review pane with resolve/reopen, search and state filters. Comments use separate task-local storage with backup and stale checks, never insert text into page Markdown and stay out of ordinary exports unless explicitly requested. Source comparison shows exact textual differences between selected excerpts or explicitly chosen local documents in two read-only panes with independent scroll and optional synchronized alignment; it labels differences as textual only and never changes either source. Research export bundle builds a local ZIP from explicitly selected notes, group metadata, citations and captured excerpts, shows a live manifest and destination before writing, includes manifest.json, excludes cookies, secrets, private annotations and unrelated local files, and includes private comments only when explicitly checked. See the [user guide](docs/USER_GUIDE.md#passage-comments-source-comparison-and-export).

**Planning and review.** The weekly planning board keeps user-chosen dated assignments with optional exact configured task names, Low/Normal/High priorities and explicit order; reorder by button or Alt+Up/Alt+Down, then Save board to task-independent local storage with backup and stale-change checks. Assignments never allocate time, launch or switch tasks. Estimate versus elapsed review compares the active task's entered remaining-time estimate with opted-in local session history, labels recorded non-break time as elapsed rather than measured work, and applies no score. End-of-day review builds copyable Markdown from explicitly selected local tasks' progress, minimum viable progress, additional objectives, deadlines, entered estimates, checklists and next actions without saving or grading anything. All three open from command search, Focus planning actions and Tools & actions. See the [user guide](docs/USER_GUIDE.md#weekly-planning-and-review).

**Progress details.** Optional task-local nested subtasks keep the original checklist unchanged, show expandable parent and child rows with prerequisite labels, support cycle-safe keyboard and button reordering, and offer a compact flat view. The deliberate progress correction ledger is off by default, requires a reason, separates corrections from milestones, allows deletion and allows undo only while the current goal still matches the recorded result and valid bounds. Milestone notes acknowledge already-reached goal or checklist milestones using existing milestone wording, allow a blank note and an optional notebook page link, and change no milestone or continuation logic. All three open from command search, the Focus planning dashboard, notebook planning actions and Tools & actions. See the [user guide](docs/USER_GUIDE.md#progress-details).

### Quoting sources

Select website text and use Page → Quote selection to notebook. Review the Markdown and destination before appending. Groups research details now support entered locators. Shared reports have Ctrl+F and selective copying. See the [user guide](docs/USER_GUIDE.md) and [pending validation](TESTING.md).

## Getting started

### Requirements

- Windows. The application targets .NET 10 and Windows SDK projection 10.0.19041.0 (Windows 10 version 2004 minimum target; not a certification of every Windows version).
- Microsoft Edge WebView2 Runtime for embedded websites.
- The .NET 10 SDK if building from source. The existing packaging entry point produces self-contained x64, ARM64 and x86 ZIPs.

### Start a focus session

1. Open Lockdown and Focus. If no task configuration exists, sample tasks are available.
2. Choose **Edit or create tasks…** on the task selector, or **Configuration → Tasks → Edit tasks…**, to create or edit a task. Add any websites or desktop executable paths you need and save the configuration.
3. Enter an optional display name in the fixed footer, search the task list, choose a configured task, review its instructions and icon-labeled tools (including full targets) and select **Start focus session**. On narrow layouts, use Show task preview / Show tasks to switch panes. Expand Filters and sorting only when needed.
4. Use **Task home** to review your objective and resources, or **Focus desk** to work with a timer and progress controls. Open a configured tool from the toolbar or Task home → Research & resources.
5. Record progress as you go. Quick actions save task content immediately; **Save checkpoint** applies edits made in Focus Tools.

Returning to the same task during an active session preserves the session. Starting a different task opens a new session with that task's retained checkpoint. The last selected task is remembered, but a session never starts automatically on launch. During a session, **Find actions…** (Ctrl+Shift+F2 when the WPF workspace has focus) searches common terms such as browser, timer, and colors. **Configuration → Focus → Keyboard filter status…** explains the current registration and next-session preferences.

### Leaving a session

Use **Configuration → Session → End session…** to return to task selection, or **Exit…** to close the application. Ordinary close requests also open exit verification. The active-task flow reviews unfinished responsibilities, offers voluntary alternatives, opens the optional Inscryption cabinet or another puzzle, then presents explicit 1000% and 10000% certainty confirmations. Type the declaration last and confirm to exit or end the session directly. Completing a goal, solving a puzzle, saving a note or waiting out a timer is never required. Emergency recovery remains independent.

## Embedded browser settings

The browser toolbar provides a built-in Block ads checkbox and appearance controls for dark/light rendering, brightness, contrast, sepia and grayscale. Appearance and reading accessibility are independent, with tab defaults, temporary exact-site overrides, explicitly saved origin profiles and optional local-hour appearance scheduling. See the [user guide](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/docs/USER_GUIDE.md#embedded-websites) for details.

### Ad filtering

The built-in filter is enabled by default and works without downloading an extension. Use **Ads** in a browser tab to pause filtering for a site, disable it globally, hide recognized ad slots or import local domain lists. The supported uBO-style syntax is limited to exact hostname anchors and exceptions; it is not the full uBlock engine. For upstream filtering, **Ads → uBlock Origin / Lite…** can load a trusted, explicitly selected unpacked release into the shared WebView2 profile. Lite is recommended on modern Chromium runtimes. Installation and runtime compatibility are not guaranteed; see the [user guide](docs/USER_GUIDE.md#embedded-websites) for setup and limitations.

## Recovery and limitations

> [!IMPORTANT]
> This is a voluntary personal focus application, not an examination-security boundary, kiosk or enforced lockdown. Save your work before experimenting with desktop application presentation. Test normal exit and independent Windows recovery before enabling optional startup.

- **Emergency exit…** is available independently of the active task. When the WPF workspace has focus, Ctrl+Shift+F12 opens its separate typed prompt. Windows Task Manager, accessibility, secure sign-in and independent recovery remain available; use them if the application freezes.
- The optional foreground-scoped keyboard and browser restrictions can be released from **Configuration → Focus → Disable focus restrictions…**. This is a one-way change for the current session; it does not remove ordinary typed verification.
- Native and virtual embedding are compatibility-dependent. Windows may reject geometry or restoration requests, and abrupt termination cannot guarantee restoration. Release the application to desktop or use Desktop compatibility if hosting fails.
- **Configuration → Application → Keybindings…** captures, resets and unbinds local workspace and Markdown shortcuts; recovery and native editing remain fixed.
- Windows Search discovery is available from **Configuration → Application → Windows Search & Start menu…**. Add/update creates a current-user Start menu shortcut to the running executable; Remove deletes only that shortcut. Windows controls indexing, and the shortcut does not enable launch at sign-in.
- Startup registration is optional and off by default. It opens the task selector at sign-in, not an active session. Windows startup settings can remove the registration independently.

The original author tested the initial project on Windows 11 25H2 with .NET 10. The owner has since exercised the reworked workspace and approved its merge to main on December 14, 2026. This is owner-reported evidence, not independent qualification of every backend, platform or regression test. See [TESTING.md](TESTING.md) for current verification requirements.

## Application presentation

| Mode | Interaction | Best use |
| --- | --- | --- |
| Native embedding (default) | Native input in a hosted window | Compatible desktop applications. |
| Virtual embedding (experimental) | Native input through an aligned workspace opening | Independent windows where reparenting is problematic. |
| Graphics capture (preview) | Read-only live image | Viewing a selected application without hosting its input. |
| Desktop compatibility | Ordinary independent Windows window | When embedding is unreliable or unnecessary. |

Choose the mode in Application controls. Mode preferences can be remembered per executable; capture still requires explicit initiation. Native and virtual modes attempt to restore the application on release. External processes are not force-terminated by workspace exit. Application catalogue entries are discovery conveniences, not compatibility certifications.

For implementation details and limitations, see [Application presentation architecture](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/APPLICATION_PRESENTATION.md).

## Build from source

From the repository root:

```cmd
dotnet build "Lockdown and Focus.csproj" -c Debug
dotnet build "Lockdown and Focus.csproj" -c Release
dotnet run --project Tests/FocusTasks.Tests.csproj
```

For self-contained distribution packages, use the existing `Build.bat Release` or `Build.bat Debug` entry point. The release layout, architecture ZIP names and SML-1.0.0 license are retained.

## Documentation

| Document | Contents |
| --- | --- |
| [User guide](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/docs/USER_GUIDE.md) | Workspace navigation, task configuration, progress, themes, history, recovery and privacy. |
| [Application presentation architecture](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/APPLICATION_PRESENTATION.md) | Native hosting, virtual alignment, capture, desktop compatibility and troubleshooting. |
| [Development guide](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/docs/DEVELOPMENT.md) | Source organization, persisted data, build and packaging, contribution workflow. |
| [Testing and qualification](TESTING.md) | Current verification matrix, known regressions and evidence requirements. |
| [Project instructions](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/AGENTS.md) | Contributor and automated-agent implementation contracts. |
| [Historical record](https://github.com/Chaosyr/Lockdown-and-Focus/blob/main/docs/HISTORY.md) | Original author notes, configuration examples and archived review evidence. |
| [License](LICENSE.md) | SML-1.0.0 license. |

The source repository hosts the extended guides; distributed ZIPs include this README, TESTING and the license.

## Support the project

* You can donate to Chaosyr (The Primary Developer in this case) here:
    * Use code `Chaosyr` in Hytale Checkout, they will receive a portion of the Checkout proceeds.
    * Use their KO-FI and donate or commission: https://ko-fi.com/thincreator3483
* You can help Financially Support Stoat Games here:
    * Use our affiliate link with IONOS: https://aklam.io/thGxWQTD (This is the most powerful method for keeping The Docs site alive.)
    * Use our affiliate link with The Free Website Guys: https://thefreewebsiteguys.com/?js=a16638001b (Less powerful but it will support The Docs Site, and them)
    * When the Option opens you can choose US to host your Projects Docs or Your Organizations Subsite under [Stoat Games](https://stoatgames.icu)
* Contribute to our Projects
    * You can send Pull Requests to any of our Projects to help make them work better for future users.
    * You can submit Bug Reports so that we can help More Users have a better time with our Projects.
    * You can Translate our Project [Stoat Games](https://stoatgames.icu).
    * You can Contribute to the Project [Stoat Games](https://stoatgames.icu) by shooting us emails with Feedback and better code.

## License

Licensed under [SML-1.0.0](https://stoatgames.icu/license-repository/licenses/sml-1-0-0/#content). See [LICENSE.md](LICENSE.md).
