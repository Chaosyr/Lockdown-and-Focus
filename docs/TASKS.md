# Set up and choose tasks

[User guide](USER_GUIDE.md) · [Quick start](../README.md#getting-started) · [Help](TROUBLESHOOTING.md)

## Review your setup

Open **Filters and sorting** to find personalized briefs, multiple hosts, repeated tool names, plain HTTP links or single-tool tasks. Sort by website count or instruction length to review larger setups first.

Try `host:school.example` for an exact host, `path:chapter` for a website path without parameters or `exe:editor.exe` for a desktop filename. A leading minus excludes a match.

Select a result and use Shift+F10. **Copy → Planning lists** offers tool names and matching tasks as a checklist. **Review → Check matching tasks** opens personalized instructions, shared targets or website host usage. Check personalized text before sharing.

Create a reusable task, choose its websites and desktop tools, or repair the original CSV.

## Review before starting

Press **Ctrl+F** to search. Use **Web only** or **Desktop only** when you need just one kind of tool. **With web tools** and **With desktop tools** also include mixed tasks. **Both web and desktop** finds those mixed tasks directly. **Repeated tool targets** finds exact repeats within a task. **Missing instructions** helps you finish incomplete setups.

Search for a phrase in quotes, such as `"AP Lit"`. Exclude a word with `-draft`. Try `site:example.org tools:2` to find tasks with two tools that use that host. Use `name:` for titles, `notes:` for instructions, `tool:` for labels, `app:` for desktop names or paths and `url:` for a whole web address or part of one. These filters work even with **Include instructions and tools** off.

Ctrl+L opens the filter controls. Ctrl+Shift+F toggles detailed search. In search, Up goes to the last result. Use **Review → Review matching tasks** to compare tool counts or **Copy → Website hosts only** to omit paths and query strings. Host names can still be private.

Sort by name in either direction, or choose **Fewest tools first** to find a lightweight setup. **Most tools first** surfaces larger setups. Choose **Configured order** to return to the saved sequence. Sorting never rewrites your CSV.

Select a task and press **F6** to read its preview. Press **F6** again or **Escape** from the preview to return. Right-click the row or use **Shift+F10** for two groups of actions.

- **Review** opens larger instructions, finds other tasks with the same exact targets or compares tools with the current task. A difference in case or a trailing slash can change a match.
- **Copy** can put a Markdown checklist, matching task names, website addresses or desktop paths on the clipboard. Review paths and private URLs before sharing.

These actions leave your session alone. To proceed, check the name in the preview and choose **Start focus session**.

<details>
<summary>In this chapter</summary>

- [Create or edit a task](#create-or-edit-a-task)
- [Task configuration format](#task-configuration-format)
- [Finding desktop applications](#finding-desktop-applications)
- [Task library: archive, restore, recurring templates and resource sets](#task-library-archive-restore-recurring-templates-and-resource-sets)
- [Application and group picker refinements](#application-and-group-picker-refinements)

</details>

## Create or edit a task

In **Task manager**, filter task names to find a task; drafts survive filtering and switching tasks. Clear the filter to reorder tasks. Choose a task from the list, then use **Details** for its name, instructions and optional browser icon, or **Work tools** to configure its toolbar. Websites have a dedicated name/address form. Desktop tools can be chosen via the application catalogue, exact executable discovery or Browse; More options contains IDE shortcuts and manual entry. Each draft row identifies the target type and allows editing, moving or removal. Details offers Duplicate task to copy the current draft configuration under a unique name (not any runtime state). In Work tools, expand Find a work tool to search by name/target, jump through matches with Previous/Next or Enter/Shift+Enter, and choose Edit match to focus the row. The finder never hides or reorders rows. Counts show web, desktop and incomplete/other draft targets. The website form can fill its name from the URL hostname without loading it. Added tools scroll into view and focus their name; unavailable reorder arrows are disabled. Editing after validation replaces stale feedback with a draft-change message. Executable finder results can be filtered by path without another scan. The editor does not launch anything. Validate checks the entire draft without writing; Save tasks commits the validated configuration, and Cancel discards changes. Renaming an existing task moves its task-local data to the new name: checkpoints, notebook revisions, checklists, presets, handoffs, workspace tabs, task palettes, writing goals, templates, research notes and study plans move together. Rename the active task only after ending its session. The raw CSV editor does not infer renames.

Configuration is both the startup view and the place to manage task definitions. Its command strip has Tasks, Appearance, Focus, History, Application and Session menus.

- **Edit tasks…** opens the structured editor. Add, remove or reorder tasks, edit their instructions, and associate named websites or desktop executables. Drag tool rows by their grips or use the arrows. Task order can be changed with arrows.
- **Advanced CSV editor…** edits the original configuration format directly. Invalid existing configurations open for repair instead of silently discarding malformed records.
- **Reload tasks** rereads the configuration. Active task instructions and resources remain the session's existing definitions until the next new session.
- Use the searchable task list to choose an existing task. Clear restores the list; filtering preserves a visible selection but never substitutes another task. Review the personalized instructions, web/desktop counts and configured resources before confirming using the pinned action band. Enter in the search field moves to results rather than launching a task. Your last explicitly selected task is remembered; missing or renamed tasks fall back to a valid task. Older installations can use the most recent recorded task as a fallback.
- The optional display name defaults to `Someone`. The task preview updates while typing. Configured tool rows show local file icons or cached website favicons, tool type and full target; icons respect the workspace icon setting and fall back to local glyphs without launching tools or fetching websites. The original `%PreficedToBeCalled%` token in authored instructions is replaced with this name.

Confirming the same active task returns to its cached tool or overview without restarting it. Confirming a different task requests a switch and releases hosted applications first.

## Task configuration format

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

## Finding desktop applications

The task manager provides a searchable application catalogue with category filtering, explicit selection and filename previews and shortcuts for common web tools, including Notion, Word and PowerPoint. The catalogue supports multiword search, optional name/executable sorting and copying the selected filename. The executable finder separates search actions from confirmation, displays search progress and selected paths, permits copying a selected path, and preserves a still-valid selection across repeated searches. Search requires an exact .exe filename; browsing remains available without one. Running-window search accepts multiple words across window titles and process details. Catalogue entries prefill executable filenames; they do not certify compatibility or assume vendor installation paths. JetBrains entries include Rider, IntelliJ IDEA, PyCharm, WebStorm, CLion, GoLand, RustRover and DataGrip; Aseprite is included in Creative.

The application catalogue supports exact application names, exact executable filenames and filename prefixes in addition to ordinary multi-term search. Category counts, reverse sorts and category/name sorting help narrow results. The Catalogue tools menu includes temporary shortlist controls, current-category navigation, previous/next result, an exact filename query from the selection, and copy commands for visible results or the whole shortlist. Nothing is launched or saved by browsing, filtering, shortlisting or copying. Ctrl+F focuses search; Ctrl+L focuses results. The filter band scrolls on small windows.

Use the generic executable picker to search running processes, PATH, Windows App Paths, uninstall metadata and shortcuts. If needed, browse directly, select a folder to search recursively, or explicitly search local fixed drives. Directory search is cancellable, skips junctions and inaccessible folders, and has a reported 250,000-directory budget. No application launches during discovery. Select the exact executable and update the task if an installation moves.

## Task library: archive, restore, recurring templates and resource sets

Open **Configuration → Tasks → Task library and archive…**, **Choose A Task → Task library…**, or **Find actions → Task library and archive**. The window is a draft with three tabs and explicit **Save changes** / **Cancel** buttons. **Save changes** first commits the reviewed legacy `Contexts.csv` task configuration through the existing backup and stale-change checks when the active task definitions changed, then saves the workspace task library `task-library-v1.json` with its own backup and stale-change check, and stores pending template checklist defaults as reusable task checklists. **Cancel** discards every pending archive, template, resource-set and checklist change. No session starts, no task switches and no resource launches when the window opens or saves.

**Archive and restore** lists active configured tasks and archived definitions. Archiving hides a definition from the active draft only after confirmation, with an optional single-line note; associated notebooks, checkpoints, revisions, checklist defaults and history remain in task-local storage, are never copied into the archive and are never deleted or moved. The retained-data summary reports counts and sizes only and reads no note or history content. Archived definitions search literal words across task name, instructions, resources and archive note. **Restore archived task** previews the definition and task-local retention boundary; if an active task already uses the name, choose a unique replacement name (such as `Task 2`) or confirm replacing the active definition. Restoring appends or replaces only the definition in the draft and writes nothing until **Save changes**.

**Recurring templates** stores a named task setup, resources, unchecked checklist defaults and an explicit **Manual**, **Daily**, **Weekly** or **Monthly** cadence label. Cadence never schedules or creates work automatically. **Create task instance…** previews the instance and validates duplicate active names and already-issued Daily (`yyyy-MM-dd`), ISO Weekly (`yyyy-Www`) or Monthly (`yyyy-MM`) periods before adding a new definition to the draft; Manual templates keep their period empty and allow distinct named instances. **Save selected task as template…** opens the explicit template and checklist-default form, and **Remove template…** changes only the draft subject to explicit Save changes. No completion, history, private notes or consent is copied into an instance.

**Resource template sets** saves reusable named groups of configured website or absolute executable descriptors from an available task. Select a target task and one or more set members, then choose **Copy selected resources to target task…** and confirm; only new descriptors are copied, existing matching name-and-target resources are skipped, and the preview reports added and skipped counts. **Save target task resources as set…** and **Remove set…** change only the draft. Saving or applying a set never launches, attaches, discovers or opens a resource and does not use automatic scanning.

## Application and group picker refinements

The application catalogue has category counts, first/last result navigation, independent search clearing, and separate name and description copy actions. In the running-window picker, use F5 to refresh, Escape to clear an active search, invert the visible selection in multi-select mode, or copy the executable path, window titles or process IDs. Resource groups provide independent search clearing and filter reset, current-group location, copy actions, a new-name draft from the selected group and a separate draft-clear action. Accessible status announcements do not change the current selection. These actions do not launch, attach, close or regroup an application unless you explicitly accept the existing operation.

[Return to the guide](USER_GUIDE.md)
