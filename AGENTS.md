# AGENTS.md

## Project purpose

Lockdown and Focus is a Windows WPF/.NET 10 personal focus workspace and voluntary commitment device. Its intended workflow is to select a task, concentrate on its curated websites and applications in a fullscreen workspace, and consciously confirm the decision to leave. Do not silently turn it into a general-purpose launcher or ordinary browser.

## Functional preservation

- Treat main and the author's documented requirements as the functional baseline. Inspect both before changing behavior. Prefer targeted improvements; distinguish refactoring from a behavioral redesign. Do not remove working features, configuration fields, documentation sections, original examples, attribution, licensing, or packaging formats merely to simplify implementation.
- Preserve the original task-based fullscreen interface, personalized instructions, browser and executable icons, embedded WebView2 navigation, cached browser tabs, popup handling, desktop application embedding, and the legacy Configuration/Contexts.csv format, including %PreficedToBeCalled%. Keep the in-app editor, validation and backups compatible with that format.
- Normal exit and session termination use the original reflective typed statement. The application cannot establish that a task is actually finished. The separate emergency exit statement acknowledges an unfinished task without requiring a valid task selection. Keep cancel behavior and independent Windows recovery available.
- Optional foreground keyboard and browser-local focus restrictions are enabled at the start of a new task session. Releasing them requires explicit confirmation and is irreversible within that session; apply the released state to existing and subsequent tabs. Do not silently re-enable restrictions on a tab change, reload, or name change.
- Do not suppress operating-system emergency, accessibility, shutdown or recovery controls. The optional keyboard filter is scoped to the foreground workspace, never records input, fails open, and is released on session end or restriction release. Startup may be explicitly registered before a task session through ordinary per-user Windows startup controls. Keep the in-app preference locked for the duration of an active session and independently removable in Windows settings. Do not add watchdog relaunch, forced startup, or repair of removed registrations. Focus friction is intentional, but the application must not make the user's device unrecoverable.
- Preserve universal website dark rendering, native dark preference, reversible fallback and the per-tab override. Respect Windows high contrast; document limitations instead of claiming every site or document will render perfectly.
- Embed only compatible desktop windows of directly launched or explicitly selected processes; verify executable path and process identity for existing instances. Never acquire unrelated windows by name alone, terminate external programs on exit, or knowingly strand hidden windows. Preserve native style and placement and attempt restoration on tab change, normal exit and partial failure. Do not claim arbitrary app or native popup support without testing.

## C# and UI style

- Use modern file-scoped namespaces, four-space indentation, Allman braces for nontrivial blocks, descriptive names and separate readable declarations. Prefer the author's established style in Chaosyr/JSONLoader (Refactor-JSONLoader-3), Tribal_Pelts, DraftingMod and TextureReplacerInscryption; these are read-only references.
- Write substantive XML documentation for types, members, constructors and meaningful helpers, including parameters, returns and important contracts. Avoid boilerplate, unnecessary null-forgiving operators, warning suppression and unrelated formatting churn.
- Keep the WPF layout responsive and keyboard accessible. Provide visible failure states, descriptive tooltips, readable theme colors and high-contrast fallbacks. Keep browser and native hosting lifecycle operations cancellable where possible, bounded, and independent of emergency recovery.
- Keep platform interop isolated and check errors and actual window ownership. Do not assume that a nonzero native handle establishes successful hosting. Dispose native handles, process wrappers and WebView2 resources; report limitations honestly.

## Build, documentation and verification

- Retain the Windows .NET 10 target, stable dependencies, x64/x86/ARM64 publish support and original architecture-specific ZIP filenames and release directories. Do not hardcode developer-specific paths. Preserve the existing Build.bat entry point; avoid introducing new helper scripts when the existing C# or build pipeline suffices.
- Keep README.md and TESTING.md current. Preserve historical author notes and examples while clearly distinguishing original behavior from the revised implementation. Maintain an explicit parity/difference record for any intentional behavioral changes.
- Inspect the current branch, diff and applicable tests before editing. Build Debug and Release, run parser regressions, check packaging, and test Windows/WPF/WebView2 behavior using TESTING.md before calling a revision qualified. Include negative tests for malformed configuration, exit cancellation, one-way restriction release, inaccessible or unrelated applications and failed window restoration. Test architecture-specific behavior on appropriate systems.
- Report source inspection, builds, automated tests and manual Windows verification separately. Never imply unexecuted checks passed. Do not suppress failures or remove safeguards to obtain a successful build.
- Use review branches and pull requests for substantive changes. Keep main unchanged until qualification and owner authorization to merge. Do not force-push, delete unrelated work or modify reference repositories. Provide the exact commit, integrated source ZIP, concise diff summary and outstanding parity/verification limitations at delivery.
