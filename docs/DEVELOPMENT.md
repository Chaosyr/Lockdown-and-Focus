# Development guide

[README](../README.md) · [User guide](USER_GUIDE.md) · [Architecture](../APPLICATION_PRESENTATION.md) · [Testing](../TESTING.md) · [Project instructions](../AGENTS.md)

## Source organization

The project uses C#, WPF and WebView2. The app is a voluntary task-oriented focus workspace, not a security boundary. Keep UI presentation independent of session state, native hosting independent of progress, and recovery independent of storage success.

| Component | Responsibility |
| --- | --- |
| MainWindow.xaml / .cs | Session orchestration, toolbar/navigation, cached tools, dashboard views, optional focus actions and cleanup. |
| Choose A Task.xaml / .cs, FocusTasks.cs | Task selection, CSV parsing, validation and configuration model. |
| InteractiveTaskWindow.cs, TaskConfigurationWindow.cs | Structured and advanced CSV editors. |
| ApplicationCatalog.cs, ExecutablePickerWindow.cs, ExecutableDiscovery.cs, ExecutableFileSearch.cs, JetBrainsInstallations.cs | Local executable discovery and explicit selection. |
| FocusProgress.cs, FocusCompanion.cs | Goal, checklist, parking, sprint/break clocks, local storage, palette catalogue and history totals. |
| FocusProgressWindow.cs, FocusHistoryWindow.cs | Checkpoint editing and history. |
| WorkspacePreferencesWindow.cs, WorkspacePalettePicker.cs | Appearance, sizing, visibility and behavior drafts, palette selection and preview. |
| WorkspaceDashboard.cs, WorkspaceDialog.cs, WorkspaceIcons.cs, ToolIcons.cs, EditorRowDrag.cs | Shared layout, dialog styling, local icons and row-ordering UI. |
| Browser.xaml / .cs | WebView2 navigation, appearance, popups and per-tab controls. |
| Apps.xaml / .cs, EmbeddedWindowHost.cs, VirtualWindowPresentation.cs, GraphicsPreview.cs, RunningApplications.cs, NativeWindowDiagnostics.cs | Explicit application selection and presentation lifecycle. |
| FocusExitPrompts.cs, FocusExitReview.cs, ConfirmExit.xaml / .cs, FocusDialog.cs | Reflective exit review, verification and confirmations. |
| FocusKeyboardHook.cs, FocusShortcutRules.cs, StartupPreference.cs | Optional foreground-scoped session behavior and ordinary startup preference. |
| Tests/FocusTasks.Tests.csproj, Tests/Program.cs | Standalone .NET 10 model/logic regression executable; no WPF runtime qualification. |

The legacy WindowHostingHelper.cs is excluded from compilation by the current project file. The application uses the current host/presentation classes.

## Local storage and compatibility

The task configuration remains `Configuration/Contexts.csv` beside the executable. Shared validated save preserves external edit checks and `Contexts.csv.bak`. Keep the four-column format and the original `%PreficedToBeCalled%` token compatible.

Focus data lives under `%LOCALAPPDATA%\LockdownAndFocus\Focus`. The local store creates its directory on write, not construction. It writes JSON using its existing replacement path. Task-specific filenames use the SHA-256 hash of the trimmed, upper-invariant task name; executable presentation keys use the full executable path under the same naming scheme.

| File pattern | Data |
| --- | --- |
| `workspace.json` | Accepted workspace colors, sizing, visibility and future-session preferences. |
| `last-task.json` | Last explicitly started task name; not a session-resume instruction. |
| `task-checkpoint-<hash>.json` | Accepted goal/units/count/objective/check-in preference, ordered checklist and parking text. |
| `checklist-<hash>.json` | Reusable unchecked descriptions, independent of retained ticks. |
| `preset-<hash>.json` | Explicit reusable goal and reminder/break preferences. |
| `handoff-<hash>.json` | Explicit saved resume note and timestamp. |
| `application-presentation-<hash>.json` | User-chosen presentation mode for an executable. |
| `session-<id>.json` | Opted-in session summary/checkpoint. |

Legacy templates and presets supply defaults when a retained checkpoint does not exist. A saved empty checkpoint is authoritative; do not resurrect its template. A saved resume note overrides the retained objective at new-session initialization. Task names identify checkpoint ownership, so non-case-only renames require explicit migration if ever implemented.

History consent, active sprint/break/clock state, cached views and browsing/input activity do not belong in task checkpoints. Notes do not belong in history. Deleting history leaves task data intact. Keep local data failures visible and nonblocking for exit. Avoid schema changes unless needed; theme identity is derived from the six accepted RGB values.

## Build and packaging

The main project targets `net10.0-windows10.0.19041.0`, with supported OS platform version `10.0.19041.0`, WPF enabled, nullable and implicit usings enabled, and WebView2 pinned to `1.0.4370.26` at the reviewed baseline. The test executable targets `net10.0` and links pure model files.

On Windows with .NET 10 SDK:

```cmd
dotnet build "Lockdown and Focus.csproj" -c Debug
dotnet build "Lockdown and Focus.csproj" -c Release
dotnet run --project Tests/FocusTasks.Tests.csproj
dotnet publish "Lockdown and Focus.csproj" -c Release -r win-x64 --self-contained true
```

The existing `Build.bat [Release|Debug]` publishes `win-x64`, `win-arm64` and `win-x86` as self-contained packages with README, TESTING and LICENSE. It stages outputs before moving ZIPs to `GITHUB RELEASE/NET` or `GITHUB PRERELEASE/NET` respectively. Archive names remain `net10.0-windows-<runtime>.zip`. The extended documentation is available in the source repository and linked from the packaged README. No new packaging script or dependency is required by this documentation reorganization.

## Contribution workflow

Read AGENTS.md before implementation. Preserve original configuration semantics, attributions, license, recovery and packaging. Use file-scoped namespaces, four spaces, Allman braces for nontrivial blocks, meaningful XML documentation and the author's existing C# conventions. Keep plain responsive WPF surfaces, local icon fallback and native/high-contrast behavior. Do not add decorative generated imagery or alter reference repositories.

Use review branches and pull requests for substantive changes; keep related changes in one coherent commit and do not rewrite history. Main merges require owner authorization. Documentation-only maintenance may be pushed directly when explicitly authorized. Report exact commits and source ZIPs; distinguish source inspection, mathematical/model checks, executed builds/tests and owner-reported runtime evidence.

## Verification

Run both build configurations, the standalone regression executable, packaging and the manual Windows matrix in TESTING.md before claiming qualification. Test the actual desktop backend and architecture being advertised. HTML/CSS/SVG previews illustrate layout and are not WPF runtime evidence. A successful build does not certify native window restoration or recovery; report these separately.

- `task-workspace-<hash>.json` stores validated ordered tab descriptors and a last-used index, separately from task progress and history. No HWNDs, process identities, capture consent or browser form state. The same atomic write path is used, with unchanged snapshots skipped and a five-second periodic checkpoint plus transition flush. Configured resources reconcile against current CSV; temporary documents require a still-configured executable and explicit native selection.
