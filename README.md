# Lockdown and Focus

I will not be maintaining this, but if fixes are sent via Pull Request I'll check if they work with the system before merging them.

A Windows personal focus workspace for studying, reading and working with a curated set of websites and desktop applications.

## Important warnings

The original project was experimental and could leave the operator temporarily stuck if its exit or native window hosting failed. This revision retains intentional exit friction while leaving Windows recovery available. Save your work before experimenting with application embedding. Test ordinary operation and recovery before enabling optional startup. Never configure enforced or unattended lockdown. The original release was tested by its author on Windows 11 25H2 with .NET 10; the revised build has not yet been qualified on Windows. The original [SML-1.0.0](https://stoatgames.icu/license-repository/licenses/sml-1-0-0/#content) license remains unchanged.

## What this is?

A personal fullscreen focus browser designed to encourage finishing a selected task before leaving. The typed statement adds intentional friction: it asks you to reflect on the task and your decision to exit, without claiming that the application can determine whether the work is complete.

## Workability revision

This revision restores the **fullscreen focus workspace and typed exit verification** as the normal workflow. It is not a tamper-resistant examination browser or Windows kiosk: Windows shortcuts, accessibility features and Task Manager remain available. The Emergency exit button and Ctrl+Shift+F12 when the WPF workspace has focus open a separate task-independent typed prompt; Windows Task Manager and session termination remain independent recovery routes. The keyboard hook is enabled only during an active focus session and filters selected shortcuts only while the workspace owns the foreground. It is removed when restrictions are released or the session ends.

Compatible desktop application windows are embedded in a dedicated WPF native host after an explicit launch or selection of an existing instance. The host checks process identity and exact executable paths, and attempts to restore original parent, style and placement when switching tabs or closing normally. Single-instance launchers, elevated apps, separate-process windows, DPI differences and modern app architectures may prevent embedding. Save work before using experimental hosting; process crashes cannot guarantee native window restoration.

## Setup and getting started

1. On Windows, install the .NET 10 SDK for development and the Microsoft Edge WebView2 Runtime for embedded browsing.
2. Open the solution in Rider or Visual Studio, or run `dotnet build "Lockdown and Focus.csproj"`.
3. Start the application. If no configuration exists, two sample tasks appear automatically.
4. Choose **Edit tasks** to edit, validate and save your task configuration. Select a task and optionally enter a display name.
5. Open a configured website in an embedded tab or explicitly launch and embed a compatible configured desktop application.

Close requests and End session use the typed statement. The emergency statement is independent of the active task, but still requires typing. Windows recovery does not require a statement. Switching tabs releases a hosted desktop application to its original window and revisiting its tab attempts re-embedding. The elapsed session clock is informational only.

## While Active What Happens?

1. The workspace opens fullscreen with task-specific instructions and tools.
2. Normal close requests (including Alt+F4) open exit verification. The foreground workspace filters Alt+Tab, Alt+Esc, Win+Tab, Win+D, Win+M, Win+C and Win+Shift+F23 (on compatible Copilot keyboards). Start, Task Manager, accessibility and secure sign-in remain available.
3. Embedded browser context menus and browser accelerator keys are disabled by default during a focus session. The original Basic tracking prevention setting and service-worker script API preference are retained. HTTP(S) popup windows open as tabs, subject to the existing tab limit.
4. Compatible desktop applications can be embedded using **Launch and embed** or **Embed running application…**. The latter lists accessible matching executable paths and requires explicit selection. Native application popup windows are not yet represented by separate tabs.
5. **Disable focus restrictions…** asks for confirmation and releases the optional keyboard and browser restrictions for the remainder of that session. They cannot be restored within the same session; starting a new task session restores defaults. The button does not disable typed exit verification or dark mode.

## How do I switch Tasks/Names?

Choose **⚙ Configuration** in the centered custom toolbar, select the task and change your display name if desired. Confirming a different task starts a new session and releases the old embedded applications. The configuration editor can be used to add or change tasks.

## How do I switch Tabs?

Choose an icon-and-label item in the original-style centered workspace toolbar. Vertical separators distinguish tools, and the selected tab is highlighted. Configuration opens the task selector and the session/configuration actions; close-tab and emergency exit remain accessible in the footer. Browser views retain their state while cached. Desktop application views attempt to restore the native window when leaving the tab and re-embed it when revisiting. Use **Close current tab** to discard its view. Website and application icons are drawn from the configured paths when available.

## How do I exit the app?

Choose **⚙ Configuration**, then **Exit…**, or request a normal window close. Type the displayed statement to confirm. Ordinary exit and session termination randomly select from 32 reflective statements, including the original wording below. The statement remains fixed while the dialog is open; consecutive attempts use different templates. The separate emergency statement remains unchanged:

> I, {name}, confirm that I have completed the given task; {task}, as well as I am able, and confirm that I am ready to exit.

If you need to leave without completing the task, choose **Emergency exit…** and type:

> I acknowledge that my task may be unfinished, and I choose to exit Lockdown and Focus now.

Cancel returns to the workspace. Ending a session also uses typed verification. If the interface is frozen, use normal Windows recovery rather than relying on a prompt.

## How do I make this Launch on Startup?

Startup is off by default. Before starting a focus session, use **Startup not registered…** and confirm to add a normal per-user Windows startup entry. At the next sign-in after a restart, the workspace opens at task selection. The startup preference cannot be changed inside the application during an active session, even if optional focus restrictions are released. Once the session ends, select **Startup registered…** to remove it. Windows startup settings remain independently available. The app does not automatically resume a task, restore keyboard restrictions, reopen after ordinary exit during the same sign-in, or recreate a removed startup entry. Test recovery before enabling startup.

## If you have issues while the Application is setup to Launch on Startup

Use Windows Task Manager to close the application if necessary and disable its startup entry using Windows startup settings. A forced termination may leave embedded windows in an unexpected state; save work before testing. If problems persist, contact Chaosyr or a qualified support specialist.

## How Can I disable the OS-Level Locking?

The foreground-scoped keyboard filter and optional browser-local restrictions can be released once per session using the confirmed button described above. Copilot shortcut filtering is best effort and does not uninstall or disable the Windows Copilot service; other activation routes may remain available. The operating system's own accessibility and emergency controls are never suppressed.

## Application appearance

The header retains the newer neutral charcoal (#202020) background and a subtly lighter (#2A2A2A) integrated toolbar strip, with the original layout, light-blue Configuration label and large centered task text. The newer application content layout, hosting controls and footer remain in place; the session timer is in the footer to keep the header close to the original. The application uses the built-in WPF Fluent Dark theme by default, including task selection, native controls, configuration editor, confirmation dialogs and running-application selection. Windows high-contrast themes remain supported by Fluent. External applications and operating-system-owned UI retain their own appearance; embedding does not recolor another process.

## Optional focus progress

Use **Focus tools…** in the footer to set an optional unit (such as lessons or pages), target, completed count, and concrete next action. Choose an optional 15-, 25-, 45- or 60-minute check-in reminder. Reminders appear in the footer rather than interrupting the active tool. Saving a checkpoint schedules the next reminder; reaching a numerical target clears it. Progress is session-local, self-reported, and does not gate task switching, exit, breaks or recovery. A new task session resets it. The task selector also previews the display-name placeholder live.

### Checklists, parking lot, breaks and history

- **Checklist:** Add one step per line, mark steps complete, or explicitly save a reusable checklist for the task. Templates load unchecked when no retained task checkpoint exists, or when explicitly loaded in the editor.
- **Parking lot:** Capture unrelated thoughts without switching tasks. Copy or export them explicitly before ending the session if you want to keep them.
- **Breaks:** Start or resume a break from the footer whenever you choose. Optional suggestions occur after 25, 45 or 60 minutes, with a suggested 5, 10 or 15 minute duration. No forced waiting or restriction changes.
- **History:** Opt in for each session under Breaks & history. Review or delete saved summaries under Configuration > Session history. They are stored under `%LOCALAPPDATA%\LockdownAndFocus\Focus` and contain the task name, timing, optional goal units, self-reported counts and exit reason. Notes and display names are not stored. Unexpected termination may prevent a final summary.
- The progress tab includes a live progress bar and quick +1 control. Reloading task configuration or changing the display name does not reset a session of the same task; updated task definitions take effect the next time that task starts a new session. All changes in the dialog are applied with Save checkpoint; explicit template saves and note exports take effect immediately.

### Reusable defaults and resume notes

Use **Breaks & history** to explicitly save goal units, targets and reminder intervals for a particular task, or remove those defaults. New tasks start with zero completed units; existing tasks resume their retained checkpoint. History remains independently opt-in. A separate **Resume note** tab saves a user-authored next action for the next session, with independent deletion. The header displays the next action or first unchecked checklist step, and the footer +1 button records progress without opening a dialog. The clock tooltip separates recorded break time from non-break elapsed time; neither proves active work. Check-in deadlines are shifted by voluntary break duration.

### Ordinary exit review

During a task, ordinary exit and End session first show elapsed time, recorded progress and up to four remaining checklist steps. Return to the task, optionally save a resume note or copy parked thoughts, or continue to the randomized typed verification. No note, completion target, delay or successful file operation is required. The separate emergency prompt can be reached from either page and remains unchanged. The same review dialog is reused for verification.

## Browser appearance

Every embedded browser tab starts with native dark preference and Chromium forced dark rendering enabled, including popup tabs. If the local runtime does not support the Chromium command, a visual-only stylesheet darkens light pages and attempts to preserve media colors. Use **Force dark** to disable the forced transformation for a tab if a site renders poorly; native site dark preferences remain. Windows high contrast takes priority at initialization. This is best-effort rendering, not a guarantee that every protected document, PDF, cross-origin frame, image or custom-drawn page will appear dark.

## Task configuration

The original location is retained: `Configuration/Contexts.csv` next to the executable. The directory is created on first save; if the executable is in a read-only location, use a writable installation folder. Existing configuration is not overwritten until the editor validates it and you select Save. External edits are checked before saving. The preceding file is retained as `Contexts.csv.bak`.

```csv
Task Type,Tools,Task To Do,Browser Icon Path
German 1,[Dictionary:https://en.langenscheidt.com/],Complete one lesson.,
Reading,[],Read a few pages.,
Writing,[Editor:"C:\Users\Example\AppData\Local\Programs\Microsoft VS Code\Code.exe"],"Draft, revise and review.",
```

Each task is a single line with four columns. The tool list is enclosed in square brackets; separate named tools with semicolons, and put a colon between the name and target. URLs must be absolute HTTP(S) URLs and desktop targets must be absolute .exe paths. Quote executable paths when they include delimiters. Standard quoted CSV fields support commas and escaped double quotes. The browser icon field supplies the associated executable or icon image for website tabs; desktop tools use their own executable icon. Missing icons fall back to text. The original `%PreficedToBeCalled%` placeholder still inserts the supplied display name.

### Original configuration examples

These are the original author examples, preserved for reference. Replace the example user-specific paths with your own.

```csv
Task Type,Safe to have in Taskbar [Executable:Path to Executable;(Next Item and So On (links are just a link))],Task To Do,Browser Icon Path
German 1,[German 1:https://pasco.instructure.com/;Langensheidt:https://en.langenscheidt.com/;Spotify:"C:\Users\Chaos\AppData\Roaming\Spotify\Spotify.exe";Visual Studio Code:"C:\Users\Chaos\AppData\Local\Programs\Microsoft VS Code\Code.exe"],Hey there %PreficedToBeCalled% your task is to knock out at least 3 German 1 lessons today.,"C:\Program Files\Mozilla Firefox\firefox.exe"
Read the Devil in White City,[Spotify:"C:\Users\Chaos\AppData\Roaming\Spotify\Spotify.exe"],Hey there %PreficedToBeCalled% your task is to knock out a few pages of reading. This should be pretty simple!,"C:\Program Files\Mozilla Firefox\firefox.exe"
CollegeBoard Assingments,[AP Classroom:https://apclassroom.collegeboard.org/login],Hey there %PreficedToBeCalled% your task is to do whatever APClassroom assignment you were assigned and complete it.,"C:\Program Files\Mozilla Firefox\firefox.exe"
Advanced Placement; Language and Composition,[AP Lang:https://login.flvs.net/;Spotify:"C:\Users\Chaos\AppData\Roaming\Spotify\Spotify.exe";Visual Studio Code:"C:\Users\Chaos\AppData\Local\Programs\Microsoft VS Code\Code.exe"],Hey there %PreficedToBeCalled% your task is to knock out at least 2 AP Language Assignments today.,"C:\Program Files\Mozilla Firefox\firefox.exe"
```

The structure resembles `Task Name,Taskbar Items[],Task Description,Browser Icon Path`.

* Task Name: a string; quote the CSV field when it contains commas.
* Taskbar Items: a semicolon-separated set of name/target pairs within square brackets. A colon separates the name from the target. Quote executable paths containing separators.
* Task Description: a string supporting the original `%PreficedToBeCalled%` placeholder. Quote descriptions containing commas.
* Browser Icon Path: an optional exact path to an executable or icon representing the browser.

Malformed rows are reported individually when loading. The editor refuses to save invalid or empty configurations. Review configured executable paths before launching them.

## Build and verification

```cmd
dotnet build "Lockdown and Focus.csproj"
dotnet run --project Tests/FocusTasks.Tests.csproj
dotnet publish "Lockdown and Focus.csproj" -c Release -r win-x64 --self-contained true
```

The existing Build.bat uses repository-relative paths, stops on errors, and publishes separate architecture ZIPs in the original GITHUB RELEASE/NET or GITHUB PRERELEASE/NET folder. No user-specific NuGet package directory is required. The WebView2 dependency is pinned to a stable version; the preview drawing dependency is no longer needed.

See [TESTING.md](TESTING.md) for manual Windows checks. The revision needs Windows/WPF/WebView2 runtime testing before release.

## More Warnings

The original author noted that the application was initially vibe-coded over approximately five days with little sleep and limited testing. Native application hosting is experimental, and Spotify working in the original implementation is not evidence that it works in this revision. The revised version still requires independent Windows testing. It is not an examination-security boundary and cannot reliably host every Windows application.

## How you can support our Projects and their Developers:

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

# LICENSED UNDER [SML-1.0.0](https://stoatgames.icu/license-repository/licenses/sml-1-0-0/#content)
### Interactive task manager

Edit tasks opens the structured manager directly for valid CSV, with task creation/removal, instructions, icon browsing, website/application associations and web shortcuts for Notion, Word and PowerPoint. Save tasks writes directly through the shared validated save operation, preserving conflict detection and backups. Advanced CSV editor is a separate menu action. Invalid existing records open the raw editor for repair rather than discarding rows.

### Desktop application recovery

The running-window picker lists individual visible windows, not just one per process. This is intended to improve Word, PowerPoint and Notion compatibility; these applications still require Windows qualification. Refresh embedding reattaches without restarting the task. Close and relaunch requests normal closure and waits up to 30 seconds for process exit; it never force-kills the process, and may require manual closure for multi-document or background applications. If a single-instance launcher hands off to another process, explicitly choose the resulting window. Web alternatives are available in the task editor.

### Workspace preferences

Configuration > Workspace settings adjusts task text size (18–48 DIPs), content inset (0–32 DIPs), next-action visibility, helper text and elapsed clock. Restore defaults is available. Settings are saved locally without changing task definitions, active progress, restrictions or recovery. Graceful relaunch requests closure of the exact selected window; if the application process continues hosting other documents, it will not be terminated or automatically duplicated.

### JetBrains IDEs for coding tasks

The interactive task manager includes IntelliJ IDEA and JetBrains Rider shortcuts that prefill the exact executable filenames, `idea64.exe` and `rider64.exe`. They use the same generic **Find executable** picker as other desktop applications. It searches running processes, PATH, Windows App Paths, uninstall metadata and existing Start Menu/Desktop shortcuts. No vendor-specific installation directories or version names are assumed. If metadata is unavailable, select any folder to search recursively, explicitly search local fixed drives, or browse directly. Directory searches run off the UI thread, are cancellable, skip junctions and inaccessible folders, and report their 250,000-directory budget. Network/removable drives are excluded from automatic drive enumeration. The exact path is selected by the user and stored in CSV; no executable is launched during discovery. After launching an IDE, select its project window explicitly. If an update moves an executable, use the picker again. Native IDE hosting remains experimental and needs Windows qualification.

### Application catalogue and window switching

The interactive task manager offers a searchable catalogue of coding, Office, notes, research, reading, creative and audio applications. Each entry supplies only an exact executable filename to the generic discovery picker. Entries are conveniences, not proof of native hosting compatibility; different editions may use different executables. Choose a custom filename when needed. The Creative category includes Aseprite (`aseprite.exe`), discovered through the same generic picker for standalone, portable or Steam installations; browse or search the actual library folder if registration metadata does not expose the executable. Supported JetBrains launcher names also include PyCharm, WebStorm, CLion, GoLand, RustRover and DataGrip and retain explicit project-window selection. Select application window can be used while an app is embedded: cancelling leaves the original window attached; confirming another exact matching window releases the original first. No task restart is required.

### Quick focus actions

Park thought captures a note without unloading the current tool. Complete next step and Undo update the checklist independently of numerical progress. Configuration offers Resume last tool while the last selected view is cached. Accepted parked thoughts are retained locally per task; copying and exporting remain explicit.

### Expanded workspace customization

Theme settings provide six editable RGB colors, five palette presets, a sample preview and readable text-contrast validation. Sizing includes separate title/instruction sizes, toolbar text, icons, horizontal/vertical tab padding, detail/footer text and content margins. Visibility settings include toolbar icons and quick capture alongside the previous options. Older saved settings load with defaults for new fields. Changes affect the workspace shell, not external apps, web pages or Fluent Dark dialogs. High contrast overrides custom brushes. Restore defaults returns to the neutral charcoal baseline.

### Compact workspace and session behavior

Compact view reduces task heading sizes and content margins while a tool is open; Full view restores the configured sizes. Both retain the toolbar, task instructions and recovery controls. Workspace settings can prefer compact mode for new sessions and show/hide the recorded progress strip. Numerical goals take priority in the bar; both goal and checklist counts are shown when available. Native application controls can be collapsed manually; status stays visible. Optional extended foreground shortcut filtering in Workspace settings > Session behavior applies at the next new session and adds Win+S, Win+W, Win+G and Win+0–9. Standalone Windows is unchanged by default. A separate opt-in Disable standalone Windows key setting attempts to mask Start-menu activation using a dummy key event, without suppressing the physical Windows modifier. Recovery and accessibility shortcuts remain available. This is best-effort, foreground-only, and requires runtime verification; Windows can reject injected input. The existing one-way release still stops all optional filtering.

### Live session history and recovery

Opted-in history now saves immediately when Save checkpoint enables recording, whenever recorded progress/checklist/break state changes, and every 30 seconds while the UI is running. Finalization overwrites the same session file. History is available from the footer even when a native tool remains embedded. The viewer includes the current opted-in session and refreshes every five seconds. An unfinished checkpoint whose originating process no longer exists is labeled interrupted; unknown process identity is labeled unfinalized. The saved duration is the last checkpoint, not estimated time after a crash. Workspace settings > Session behavior provides a separate opt-in default for future sessions. Turning off recording removes that session's checkpoint. Deleting history stops recording the active session and does not alter future consent. Storage failures are reported and never prevent exiting. Existing finalized records remain compatible. No notes, browsing or input activity are collected.

### Configuration navigation and desktop restoration

Click Configuration to return to task selection, automatically releasing an embedded native window. The configuration command strip groups Tasks, Appearance, Focus, History, Application and Session into keyboard-accessible menus. Appearance opens the corresponding Theme, Sizing or Visibility section directly; Focus opens Session behavior. Resume last tool remains a direct button. The footer history and emergency exit remain directly available. On ordinary exit, emergency exit, task switch or session end, cached native views cancel pending attachment/relaunch and attempt desktop restoration before their WPF hosts are unloaded. Application processes are not terminated. Original window style and placement are restored when Windows allows; a saved screen rectangle provides a normal-window fallback. Windows interop and abrupt termination can still prevent full restoration.

### Dialog layout conventions

Application-owned dialogs use consistent 16-DIP outer margins, 8-DIP control spacing, 4-DIP label spacing and 12×6-DIP button padding where appropriate. The shared modal presentation helper centers windows on the existing owner, bounds their dimensions to the available work area and avoids redundant taskbar entries. Native file pickers and deliberate confirmation dialogs remain separate where needed. The task manager opens directly and the advanced CSV editor is a separate command.

### Checklist order and progress corrections

Use the up/down arrows in Focus Tools > Checklist to reorder steps without changing completion marks. Save checkpoint retains the order and completion marks for the task; Save reusable checklist stores descriptions only. The first incomplete step follows the new order unless an explicit next action is set. Quick −1 and +1 controls are available in the footer for numerical goals and in the Progress editor; counts remain within 0–1,000,000. Footer corrections update opted-in history immediately and resume configured check-ins when a previously completed goal becomes incomplete.

Releasing an embedded application during an active workspace attempts a one-time ordinary Z-order adjustment behind Lockdown and Focus after restoring its original parent, style and placement. This does not hide the application or force topmost status. Final exit and graceful close/relaunch do not request the adjustment; native save dialogs and normal desktop access remain available. Windows may reject the stacking request, and existing topmost windows retain their status.

Released windows must remain independently usable: the host restores original activation/taskbar-related extended styles and verifies top-level parent, root, owner and child-style state before reporting successful restoration. Initial placement behind the workspace is a one-time adjustment only. Navigation does not queue foreground activation. Users can subsequently select the released app from Windows, move or resize it normally when supported by that app, or return to its workspace tab. No extra activation button is required.

### Adaptive task instructions

Task descriptions automatically shrink from the configured instruction size to the largest whole-DIP size that fits the available width, using WPF text measurement. Short instructions retain their configured size; descriptions that remain too long at the minimum wrap without truncation. Appearance > Sizing and spacing includes an auto-fit toggle and a minimum fitted size (16 DIP by default). Compact mode retains its existing size cap. Settings are backward-compatible and changing width or presentation does not reset task state.

Native embedding and release now include a brief visibility transition around changes to parent and taskbar eligibility, following Windows Shell guidance (https://learn.microsoft.com/en-us/windows/win32/shell/taskbar). The same window is shown again without requesting activation. Release uses nonactivating normal/minimized placement when possible, preserves maximized placement, and attempts the initial behind-workspace arrangement once. If placement itself activates the restored app during explicit release, foreground is returned to the workspace only if it was foreground immediately beforehand. No subsequent activation is intercepted. Visibility recovery runs on partial failure, and the debug output records the restored HWND, parent, style, extended style, visibility and enabled state for diagnosis. External processes are not restarted or closed.

### Native compatibility investigation

Cross-process parenting implicitly couples input queues and can reset process DPI awareness when awareness modes differ (Microsoft SetParent documentation and The Old New Thing, April 12, 2013). Application controls > Copy window diagnostics copies before/after hosting, after release and current snapshots, including topology, style, bounds, DPI context and GUI thread state. Reports are retained in memory only and exclude titles, paths and input contents; copying is explicit. GUI state is a snapshot and does not prove that input queues are attached. No taskbar COM registration or input-queue manipulation is performed. Consider explicit shell registration only if the window is otherwise normally interactive and the shell entry alone is stale. Non-reparenting desktop presentation or graphics capture are optional architectural alternatives, not equivalent native embedding; neither is implemented.

### Application presentation modes

Choose Native embedding, Graphics capture (preview), or Desktop compatibility under Application controls. Native embedding remains the legacy default. Remember for this executable saves a local preference keyed by the exact path, separate from CSV and session history. Changing modes stops the old presentation first; a failed native release prevents claiming that the new backend is active. Launch, select an exact window, or refresh explicitly starts the selected presentation. Capture is read-only, with no input forwarding, audio capture or recording; selecting another workspace tab, releasing, ending the session or exiting stops capture. Remembering a mode does not consent to automatic capture on tab return. Desktop compatibility never changes the foreign HWND. The actual application remains accessible through ordinary Windows controls. See APPLICATION_PRESENTATION.md for the design and qualification requirements.

Virtual embedding (experimental) is a fourth presentation option. It aligns the original normal desktop window with a transparent opening in the workspace, without reparenting or forwarding clicks. Realign window explicitly resumes alignment after the app is restored normally. Workspace layout changes realign an unchanged target; deliberate moves, maximize/minimize, closure, or unrelated foreground windows stop the view. Release closes the opening first and attempts to restore original bounds if the user has not changed them. Native taskbar, tray and accessibility controls remain available; shell flyouts are not hosted or suppressed. See APPLICATION_PRESENTATION.md.

The optional display name defaults to `Someone`. Clearing the field or entering only whitespace uses the same fallback in previews, task titles, instructions and ordinary exit prompts. Explicit names are trimmed; authored CSV text remains unchanged.

The task selector remembers the last explicitly started session's task in local `last-task.json`. On older installations without that preference, it uses the most recently started recorded session when available. The active task takes priority; missing or renamed tasks fall back to the first valid configured task. The preference is separate from history and does not save the display name, progress or checklist state, enable history, or automatically start a session. Highlighting a task or cancelling a task switch does not change it. No CSV modification is needed.

Virtual embedding now accepts an initially maximized independent window and attempts to restore it for alignment. The original placement is restored on release if the app remains at the assigned bounds. System-aware and per-monitor-aware apps can align on the same monitor at equal effective DPI. Return to the workspace and choose Realign window if an app launch takes foreground. Actual native bounds are checked before the aperture opens; unsupported geometry remains a visible failure, never forced alignment.

Session history now displays cumulative recorded elapsed, break and non-break durations across all readable local records, even when the visible list is limited to 200 sessions. The current opted-in session replaces its saved checkpoint by session ID; duplicate IDs are counted once. Each row explicitly identifies its start and end or latest checkpoint. Totals do not estimate time between sessions, recover unrecorded sessions, or measure verified work. Existing history records remain unchanged.


### Focus-first workspace refinements

The session landing screen offers direct access to configured resources, optional next-action editing and Focus Tools. Confirming the same task returns to its cached tool when available without restarting the session. The next-action shortcut changes only the current objective; a blank objective uses the first unchecked checklist item. Refocus returns to the existing tool or landing screen without resetting progress, reminders or restrictions. Compact view hides the redundant history shortcut unless an error needs attention; history remains available in Configuration. The footer shows the current working interval or voluntary break, with total session, non-break and break durations in its tooltip. These durations are not verified activity. A resumed break starts a new working interval.

Virtual embedding now collapses the application settings expander before measuring the available presentation rectangle and retains a direct Release to desktop button. Applications enforcing minimum dimensions may still require Compact view, smaller workspace presentation settings or a larger display. The verified actual rectangle must match the requested safe opening; failure restores the original window rather than covering workspace controls. No foreign window styles, DPI or minimum-size constraints are overridden.


### Flow and navigation refinements

The task toolbar includes Task home during a session; it opens a resource overview rather than the task-changing Configuration page. Previous tool returns to the most recently viewed alternative cached tool. Closing a tool or popup returns to a surviving recent tool, or the task overview when none remain; configured tools can still be reopened. Navigation recency is in memory and cleared at session end. Task selection supports case-insensitive name filtering and distinguishes return to current task from switching tasks. Filtering never selects a different task for you. Compact view keeps the next action and status on one line with full text available as a tooltip; task instructions still retain their readable wrapping. Browser resources offer return-to-configured-site, per-tab audio mute, zoom and explicit address copy. Empty browser status no longer consumes space. No browsing history or input tracking was added.


Virtual embedding visibility follow-up: after exact geometry and own-region verification, an explicit alignment can place the normal target at the top of ordinary Z-order once without activation, topmost, parent or ownership changes. A center-point native hit test verifies the opening reaches the selected target; this does not verify rendered pixels. Layout realignment does not repeat the Z-order adjustment. Unrelated foreground still ends alignment and now logs the HWND, PID and root. A direct Realign action is available after a stopped presentation.


Compact presentation applies throughout the workspace, including Configuration before and during sessions, Task home and all browser/application tools. The footer toggle is always available and changes only the current presentation. Visibility settings separate **Use compact view now** (applied on Save) from the saved default at application launch and new sessions; Cancel leaves both unchanged. The settings sample previews the current compact mode. History remains available in Configuration and history errors remain visible in the footer.


Virtual alignment now waits for the collapsed Fluent application-controls layout to stabilize before touching a foreign window, regardless of whether the target starts maximized or restored. A failed attempt leaves controls collapsed for direct Realign. Temporary unrelated foreground (such as Start or screen-snipping UI) suspends the workspace opening without restoring the application; returning to either existing window reopens only the unchanged verified aperture. No window movement, foreground activation or stacking enforcement occurs on return. Deliberate target movement, minimization, closure or geometry changes still invalidate alignment; explicit release restores placement conditionally as before.


Virtual presentation persistence: ordinary activation of Lockdown and Focus may make the fullscreen WPF surface obscure a previously aligned target. Each such activation permits one nonactivating normal Z-order adjustment of the verified target at unchanged geometry. Clicking the toolbar or the target retains normal independent keyboard focus, rather than forcing input back into the target. No continuous stacking enforcement, topmost change or unrelated-foreground adjustment occurs. Returning to the workspace after temporary suspension uses the same bounded presentation adjustment; returning to the target does not.


### Reading and study checkpoint refinements

Task home now includes a live optional checkpoint with next action, separate numerical goal and checklist indicators, remaining units, quick −1/+1/+5 progress, checklist completion and undo, voluntary break state and direct access to the relevant Focus Tools sections. This is self-reported progress, not a completion requirement. The configured-task filter is tucked into an optional expander with match count and Clear; it searches local task names, not the internet, and never switches tasks. Unrelated Focus Tools edits preserve the check-in deadline; saving a due footer check-in, changing the interval or reopening a completed goal reschedules it. Editing during a break uses the frozen break-start time so the later resume adjustment is applied only once.


Checklist and configured tool rows now support dedicated drag grips: drop in the upper or lower half of another row to insert before or after it. Arrow buttons remain available; task manager task order can also be changed with arrows. Reordering preserves existing check marks and unsaved field values; the respective checkpoint/configuration save applies the draft order, and Cancel discards it. Active task tool configuration remains unchanged until a new session.


### Focus desk and integrated task selection

The Focus desk is a quiet session surface for reading, studying or work away from the keyboard. Choose an optional 5/10/15/25/45-minute sprint, or work without one. The sprint uses non-break elapsed time, remains active when switching tools, pauses during voluntary breaks and can be cancelled without changing the session. Its toolbar entry indicates a running or elapsed interval without a modal or sound. The desk shares existing goal/checklist actions, next action, parking, resume note, break controls and cached navigation. A due check-in can be acknowledged or deferred five minutes without opening a full editor. No sprint or check-in activity is separately persisted, and elapsed time is not evidence of concentration. The task selector is now an editable dropdown: type a partial local task name, select a matching configured task and confirm explicitly. Show all clears the filter; arbitrary typed text cannot start a task. This replaces the separate optional filter expander.


Virtual embedding visibility follow-up: ordinary workspace activation and explicit Refresh visibility now check actual stacking, with a guarded own-window adjacency fallback and an ordinary asynchronous repaint request. No automatic recurring restacking or keyboard focus capture. Switching away from a virtual tool restores its original geometry and requests placement behind the workspace when navigation started in the foreground workspace; explicit Release to desktop does not request that stacking. The visual result still requires Windows confirmation.


### Plain responsive dashboards

Task home and Focus desk now use the available desktop width in a 60/40 two-column layout, stacking below a 920-DIP viewport. Flat sections use the existing palette and high-contrast resources, not fixed Forest colors or generated art. Task home separates the next action, goal, checklist, breaks/check-ins, notes and configured resources; Focus desk gives the objective and timer a larger main area with progress and support on the right. Personalized instructions remain in the content, and repeated header/footer actions are removed only on the dashboards, with Focus Tools, navigation and emergency exit retained. The original header and footer actions return on other views. No change to clocks, restrictions, embedding or persistence.


### Consistent workspace tool styling

Configuration uses responsive selection and task-preview panels with the same breakpoint as Task home and Focus desk. Existing configuration category menus remain available. Built-in tools, configured website/application tabs, popup tabs and resource shortcuts have icons; file-associated icons are reused when available, otherwise a Windows symbol is shown. The tool icon size/visibility preference still applies to tool icons; command icons supplement text labels. Browser navigation wraps on narrow widths with a separate read-only address field; application controls retain a compact, collapsible header and the original presentation area and release actions. No new icon network lookups, browser behavior or native embedding changes.


### Consistent submenus and dialogs

App-owned settings, Focus Tools, history, structured/CSV editors, executable and application pickers, quick capture and exit/confirmation views share plain palette-aware sections, labeled local Windows icons, readable wrapping and consistent action bands. Workspace settings shows its existing live preview alongside the editor on wide dialogs, stacking on narrow ones. Focus Tools has stable dialog bounds, a task heading and scrollable icon-labeled tabs. Dialog palettes reflect the accepted workspace theme at opening, including high contrast; native Fluent controls retain their templates. Existing edit, save, cancel, deletion, discovery, exit and recovery semantics are unchanged.


### Retained task checkpoints and expanded palettes

Accepted goal units, target, completed count, next action, check-in interval, ordered checklist ticks and parked thoughts persist locally per configured task name across sessions and restarts. Quick completion, Undo, count changes, next-action edits and quick capture save immediately. Focus Tools retains draft changes on Save checkpoint; Cancel discards them. Reset count, Reset all ticks, Clear parking lot and Load reusable template operate on the draft. An empty saved checklist stays empty rather than reloading a template. Reusable defaults and resume notes remain separate; an explicitly saved resume note still supplies the next action at session start. Clocks, sprint, break state and history consent do not carry over. History entries show cumulative task progress at the time of the session, not units necessarily completed in that session. Retained content is stored in local task-checkpoint JSON, independent of history; deleting history does not delete it. Storage failures are reported without blocking recovery. Theme offers 52 named dark palettes; selecting a preset changes only its six colors and retains other preferences.


### Theme gallery

Workspace settings > Theme replaces the preset dropdown with a searchable, category-filtered gallery of 52 local palettes. Every tile contains a miniature toolbar and content sample, six color swatches and a current-selection marker. The current draft is recognized by its actual six colors (case insensitive), not a stored theme name; manual edits show Custom colors unless they exactly match a preset. Filtering never applies a theme. Selecting a tile updates only the draft and live preview, including a sample progress strip and separator. Expand Custom colors for individual hex fields, Revert to saved colors or Reset colors only. Save applies the accepted settings; Cancel discards changes, and Restore defaults still resets all settings. Existing JSON preferences need no migration. Native Fluent control styling and Windows high contrast retain their existing behavior.

The Researcher collection adds all 19 supplied season palettes, Mega Project and Appendices. Its six roles map directly from the supplied source: background, panel, card, foreground, accent and emphasis become workspace background, toolbar, selection, text, accent and separator respectively. The separate secondary and code-highlight roles are not needed by the workspace. The source values are unchanged; filter by Researcher to browse the collection. Custom colors are available above the gallery and Clear filters restores the full list without applying a theme.
