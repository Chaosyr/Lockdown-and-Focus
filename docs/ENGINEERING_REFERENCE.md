# Engineering reference

[Developer guide](DEVELOPMENT.md) · [Test plan](../TESTING.md)

## Source organization

[Modules](../Modules) groups WPF code by responsibility. Each of the 18 feature folders uses a file-scoped namespace matching `Lockdown_and_Focus.<Folder>`. Use local imports for dependencies. Keep WPF entry points beside their XAML. Only the MainWindow and Browser partials in feature folders share the root namespace with their generated WPF types. Use `ui:` for Presentation attached properties and `md:` for Markdown. The assembly identity and embedded Unicode resource name stay stable. The SDK includes their source files recursively. The portable regression project links the parser and markup helpers explicitly. Keep WPF dependencies out of those two files.

- [Dashboard](../Modules/Dashboard) contains Task home, Focus desk, checkpoint actions and layout. MainWindow retains the active session and owns persistence.
- [Markdown](../Modules/Markdown) owns parsing, projections and field commands. Read MarkdownField.GetSource for edits or export. A rendered TextBlock can lose delimiters.
- [Presentation](../Modules/Presentation) owns navigation, window styles, scroll behavior, dialogs, icons, fonts and picker helpers.
- [Settings](../Modules/Settings) contains the preference, toolbar and palette editors.
- [Session](../Modules/Session) holds live checklist state, timers and retained tabs. [Storage](../Modules/Storage) contains the shared store and its persistence partials. [History](../Modules/History) owns past sessions and exports.
- [Tasks](../Modules/Tasks) owns configuration and checkpoints. [Planning](../Modules/Planning) handles targets, breaks and progress.
- [Notebook](../Modules/Notebook) contains pages, section edits and spelling. [Writing](../Modules/Writing) handles document comparison and export. [Research](../Modules/Research) holds citations, study tools and quotation review.
- [Web](../Modules/Web) owns browser capture and reading. [Desktop](../Modules/Desktop) handles executable discovery and native window hosting. [Platform](../Modules/Platform) holds Windows services and audio. [Diagnostics](../Modules/Diagnostics) owns the diagnostic report.
- [Puzzles](../Modules/Puzzles) contains practice content and rules.
- [Exit](../Modules/Exit) contains the review, challenge and board views. Puzzle generation stays separate from WPF.


The project uses C#, WPF and WebView2. The app is a voluntary task-oriented focus workspace, not a security boundary. Keep UI presentation independent of session state, native hosting independent of progress, and recovery independent of storage success.

| Component | Responsibility |
| --- | --- |
| MainWindow.xaml / .cs | Session orchestration, toolbar/navigation, cached tools, dashboard coordination, optional focus actions and cleanup. |
| Choose A Task.xaml / .cs, FocusTasks.cs | Searchable task list, personalized preview, pinned confirmation, CSV parsing and validation. |
| InteractiveTaskWindow.cs, TaskConfigurationWindow.cs | Structured and advanced CSV editors. |
| ApplicationCatalog.cs, ApplicationCatalogWindow.cs, ExecutablePickerWindow.cs, RunningWindowPicker.cs, ExecutableDiscovery.cs, ExecutableFileSearch.cs, JetBrainsInstallations.cs | Searchable catalogue, category filtering, local executable discovery and explicit running-window selection. |
| FocusProgress.cs, FocusCompanion.cs, FocusTimers.cs | Goal, checklist, parking and clocks. |
| FocusLocalStore.cs, WorkspacePreferences.cs, FocusSessionRecord.cs | Persistence, theme selection and session totals. |
| FocusProgressWindow.cs, FocusHistoryWindow.cs | Checkpoint editing and history. |
| WorkspacePreferencesWindow.cs, WorkspacePalettePicker.cs | Appearance, sizing, visibility and behavior drafts, palette selection and preview. |
| WorkspaceDesign.cs, WorkspaceDashboard.cs, WorkspaceDialog.cs, WorkspacePicker.cs, WorkspaceIcons.cs, ToolIcons.cs, EditorRowDrag.cs | Shared layout, dialog styling (including fixed form action bands), local icons and row-ordering UI. |
| Browser.xaml / .cs, Browser.AdBlocking.cs, Browser.AdExtensions.cs, BrowserAdRules.cs | Shared WebView2 environment, navigation, dark rendering, popups, local domain rules, reversible cosmetic filtering and explicit extension lifecycle. |
| MainWindow.NotebookWorkspace.cs, MainWindow.NotebookEditing.cs, MainWindow.NotebookSaving.cs, MainWindow.WriterTools.cs, NotebookWorkspace.cs | Page identity, editing modes, pane-aware tools, immutable snapshots and revision recovery. |
| NotebookMarkdown.cs, NotebookMarkdownParser.cs, NotebookMarkup.cs, NotebookDictionary.cs, NotebookSpellingWorker.cs | Local Markdown rendering, statistics, prose-only spelling projection and worker-based native spelling. |
| WorkspaceFonts.cs, MainWindow.NotebookOrientation.cs | Local font resolution and independent notebook layout. |
| Apps.xaml / .cs, EmbeddedWindowHost.cs, VirtualWindowPresentation.cs, GraphicsPreview.cs, RunningApplications.cs, NativeWindowDiagnostics.cs | Explicit application selection and presentation lifecycle. |
| FocusExitPrompts.cs, FocusExitReview.cs, ConfirmExit.xaml / .cs, FocusDialog.cs | Reflective exit review, verification and confirmations. |
| FocusKeyboardHook.cs, FocusShortcutRules.cs, StartupPreference.cs | Optional foreground-scoped session behavior and ordinary startup preference. |
| WindowsSearchShortcut.cs | Explicit current-user Start menu link registration; independent of startup and search indexing. |
| Tests/FocusTasks.Tests.csproj, Tests/Program.cs | Standalone .NET 10 model/logic regression executable; no WPF runtime qualification. |

The legacy WindowHostingHelper.cs is excluded from compilation by the current project file. The application uses the current host/presentation classes.

## Notebook writing and review

002 reuses NotebookColumn, WritingGrid and existing source and rich controls. ResizeNotebook gives the notebook a 5:1 allocation in either dock orientation. SetWritingMode hides auxiliary rows without rebuilding editors. The resource remains present. A hosted application can enforce a minimum width and requires Windows verification.

065 reuses NotebookMarkdownParser.Outline for top-level headings and line offsets. NotebookReview.Scan compares normalized heading titles independent of case and depth. The literal pass uses UTF-16 offsets, preserves line endings and does not parse citations. Checks run on demand on a snapshot. Very large pages may pause during review. ShowDocumentReview checks session, page and source before selecting.

068 adds explicit navigation to the existing page selectors, page finder, outline, Find and review. MainWindow.Writing.cs records page GUID, preferred pane and view, source selection, vertical offset, label and SHA-256 of the UTF-16 source. No per-keystroke recording. ClearNotebookWorkspace clears both stacks. Page changes still use existing synchronization and its undo semantics. An unmappable rendered selection retains the existing warning. No disk schema, exit sequence or recovery changes.

### UX-AGENDA-001 · unrelated calendar improvements

MainWindow.LocalClock.cs, ShowLocalCalendar. Reviewed clock shortcuts, agenda, date range planner, task selector and active-plan editor. The following changes are local to calendar review. Existing explicit task confirmation, errors for unavailable plans and time-zone reporting remain.

1. Filter names by multiple terms without changing the task selector.
2. Review deadlines in the selected Monday–Sunday week across year boundaries.
3. Review the selected calendar month without mixing years.
4. Isolate appointments with an explicit time.
5. Find all-day deadlines with no time.
6. Locate weekend commitments.
7. Spot dates shared by multiple tasks across readable plans.
8. Show work due strictly before the selected day.
9. Show work scheduled after the selected day.
10. Limit review to tasks with objectives.
11. Find tasks with reading links.
12. Reverse deadline order while leaving undated tasks last.
13. Go directly to a validated ISO date.
14. Move to the next or preceding distinct due date across all readable plans.
15. Locate the selected task's deadline on the calendar.
16. Pin and revisit a day until closing the calendar.
17. Measure signed elapsed days from a pin.
18. Read the ISO week number and week-year at New Year.
19. Copy only the displayed agenda in displayed order.
20. Reset the filters, title query and ordering together.

### Writing pass catalogue

FocusExitPrompts adds IDs 340–348 in existing group order. Stable IDs 340 → 349, selectable families 324 → 333, each group 36 → 37. The 30 curated banks grow 58 → 60. Classification 58 → 60 groups and 3,336 → 3,564 distinct literals, expanding May and June and adding July and August. The finite state, capital, playing card and white key sets retain their 50/50/52/52 members. Five-letter words 79 → 81, visual symbols, assignments, memory symbols and colours 62 → 64, long words 162 → 164, contextual and instrument pairs 68 → 70, comparative subjects and names and pronoun people and objects 10 → 12 each. Route ceiling 114 → 120. Invitations 44 → 52 and declarations 100 → 102. InscryptionSliderBoard adds Cat and Trap to practice, 44 → 46, still one slider family.

FocusCompanion adds Amber binding and Fernarium, eight individually chosen appearances each. Authored 1,744 → 1,760. Families 1,292 → 1,294. Total appearances 10,336 → 10,352. Seven replacements each for Faded newsprint, Slate ash, Dove plaster, Ashen marble, Weathered limestone, Flint haze, Worn chalk, Harbor fog, Stormglass, Deep periwinkle haze, Rainwashed blue, Glacier smoke. Reviewed 1,816 → 1,900, generated companions outstanding 6,776 → 6,692. Seed identities, typography, legacy aliases and Researcher mapping retained. Earlier formula-derived design debt remains separate. Minimum across 600 changed contrast comparisons is 5.19:1.

## Dialog layout and local review

See [the popup inventory](POPUP_AUDIT.md). WorkspaceDialog.Show bounds the requested size using owner monitor DIPs and root workspace size. Manual dock panels keep an unzoomed 360 × 380 floor when space allows. Character selection requests 760 × 650 with a 420 × 450 floor. Size preferences store unscaled DIPs only. ReserveBody shares 66% between multiple direct bands and caps a single band at 45%. Form uses a work-area ceiling to avoid a size-to-content feedback loop. No control reparenting on resize. Native and hosted surfaces retain their own layouts.

UnicodeCharacterCatalog reads the embedded TSV. The three upstream Git blobs matched the preparation manifest. A source-only transcription followed the pinned format without executing the C# generator. Compare its output on Windows. Paging bounds realized tiles, while filtering still scans the local catalogue. No speed or glyph-rendering claim.

### UX-LINES-001 · unrelated report features

WorkspaceDialog.ShowReport, Mark and inspect lines. The following are independent of the sizing work. All await Windows verification.

1. Toggle a temporary line mark without changing the original.
2. Traverse marks in either direction with wraparound.
3. Copy marked text in source order.
4. Copy only one-based line references to avoid disclosing text.
5. Clear the mark set without closing the report.
6. Return to a previous review location with the selection restored.
7. Select a complete blank-delimited paragraph.
8. Anchor an inclusive range and select it in either direction.
9. Add all search hits to marks with one mark per line.
10. Navigate to the next paragraph boundary.
11. Find subsequent exact duplicate nonblank lines.
12. Locate the longest line to inspect wrapping.
13. Find trailing spaces or tabs.
14. Locate embedded tab delimiters.
15. Jump to lines containing error.
16. Jump to lines containing warning.
17. Find HTTP or HTTPS references without launching them.
18. Mark blank separators to inspect report structure.

### Catalogue ledger for the popup pass

FocusExitPrompts adds IDs 331–339 in established category order. The 331 stable IDs become 340 and 315 selectable families become 324, 35 → 36 per group. All 30 curated pools grow from 56 to 58. Classification grows from 56 groups and 3,116 identities to 58 and 3,336. Added May and June dates. Two 50-member and two 52-member domains stay fixed. Five-letter words 77 → 79, visual symbols, assignments, memory symbols and colours 60 → 62, definitions and instruments 66 → 68, long words 160 → 162. Subjects, names, pronoun people and objects 8 → 10 each. Routes extend from 108 to 114. Exit templates 98 → 100 and each invitation set gains two. InscryptionSliderBoard practice cards 42 → 44 with Warren and Goat. One slider family remains.

FocusCompanion adds Harbour glass and Damson jam, eight appearances each. Authored 1,728 → 1,744. Families 1,290 → 1,292. Total appearances 10,320 → 10,336. Individually reviewed replacements 1,732 → 1,816. Historical automatic companions 6,860 → 6,776. Seven replacements per family in Library index, Proofreader's desk, Graph paper, Naturalist's folio, Field journal cream, Typesetter's cream, Library card cream, Graphite mist, Pewter dusk, Smoky quartz, Silver linen, Clay vellum. Original seed colours, typography, alias logic and Researcher mapping remain. Formula-derived historical audit debt is separate. All 600 changed foreground/background comparisons exceed 4.5:1. No runtime qualification.

## Local storage and compatibility

The task configuration remains `Configuration/Contexts.csv` beside the executable. Shared validated save preserves external edit checks and `Contexts.csv.bak`. Keep the four-column format and the original `%PreficedToBeCalled%` token compatible.

Focus data lives under `%LOCALAPPDATA%\LockdownAndFocus\Focus`. The local store creates its directory on write, not construction. It writes JSON using its existing replacement path. Task-specific filenames use the SHA-256 hash of the trimmed, upper-invariant task name; executable presentation keys use the full executable path under the same naming scheme.

| File pattern | Data |
| --- | --- |
| `workspace.json` | Accepted colors, typography/optional overrides, sizing, visibility and future-session preferences. |
| `last-task.json` | Last explicitly started task name; not a session-resume instruction. |
| `task-checkpoint-<hash>.json` | Accepted goals, checklist, independent parking text, notebook pages, bookmarks and revision head. |
| `task-notebook-revisions-<hash>/` | Immutable linked revision batches; no automatic history eviction. |
| `task-workspace-<hash>.json` | Ordered retained tab descriptors (including optional Hidden presentation flag) and last-used index, not native HWNDs or browser forms. |
| `notebook-layout.json` | Sidebar geometry, orientation and split proportions. |
| `notebook-dictionary.json` | Explicit personal English vocabulary. |
| `theme-favorites.json`, `task-palette-<hash>.json` | Local favorites and task-specific colors/optional typography. |
| `browser-ad-block.json` | Global built-in ad settings and explicit domain rules/exceptions; no request log. |
| `checklist-<hash>.json` | Reusable unchecked descriptions, independent of retained ticks. |
| `preset-<hash>.json` | Explicit reusable goal and reminder/break preferences. |
| `handoff-<hash>.json` | Explicit saved resume note and timestamp. |
| `application-presentation-<hash>.json` | User-chosen presentation mode for an executable. |
| `session-<id>.json` | Opted-in session summary/checkpoint. |

Legacy templates and presets supply defaults when a retained checkpoint does not exist. A saved empty checkpoint is authoritative; do not resurrect its template. A saved resume note overrides the retained objective at new-session initialization. Task names identify checkpoint ownership, so non-case-only renames require explicit migration if ever implemented.

History consent, active sprint/break/clock state, live cached views and browsing/input activity do not belong in task checkpoints. Explicit restorable resource addresses belong in the separate task-workspace descriptor. Notes do not belong in history. Deleting history leaves task data intact. Keep local data failures visible and nonblocking for exit. Avoid schema changes unless needed; theme identity is derived from the six accepted RGB values.

## Browser filtering and extension lifecycle

The pure domain matcher is linked into the regression executable. It treats domain suffixes on label boundaries, rejects unsupported filter syntax, gives explicit allows priority, and leaves document navigation intact. The WebView2 adapter intercepts document-origin subresources, supplies empty responses and applies reversible CSS. Global local settings are shared by live tabs; no request log or automatic list fetch is retained. Disposal removes native and static subscriptions.

The shared environment enables WebView2 extensions using `AreBrowserExtensionsEnabled`. The profile API installs only an explicitly chosen extracted extension. Upstream files are not vendored, relicensed or modified; a name check is not provenance verification. The profile's native extension store owns enabled state. Keep the main navigation protocol policy intact; extension toolbar and settings pages are not implemented. Extension compatibility and WebView2 process-option conflicts must be tested on Windows. No extension operation may gate session exit or recovery.

## Focus reminders and audio

`FocusReminderState.cs` determines independent due indicators; `MainWindow.FocusReminders.cs` presents them without modal dialogs or foreground changes. `AmbientPresets.cs` lists commercially reusable field recordings and `AmbientRecordingCache.cs` downloads only after explicit confirmation, using NVorbis to decode to PCM in `ambient-cache/`. No synthesized ambience remains in the active catalogue. Cache derivatives retain original author/editor attribution, source, license and pinned upstream asset links. The v2 cache identity includes the published blob ID, avoiding accidental reuse of differently sourced Wikimedia files. Acquisition verifies byte count and Git blob identity, respects a shared HTTP 429 cooldown, and uses only curated fixed HTTPS URLs. No upstream application code is imported. AmbientMix saves validated curated identities and channel/master levels using the existing atomic store; a separate user-imported CC0 BigSoundBank vinyl file keeps source attribution and is not claimed as a verified pinned blob. MainWindow.MediaControls uses Windows global media-session enumeration and selected-session requests only, polls metadata while explicitly visible, and releases state at session teardown; no injected global keys, external service login, launch or history. `MainWindow.ReminderSpeech.cs` uses System.Speech for optional local Windows voices, off by default each session. Session teardown releases speech and the three players. See [recording credits](AMBIENT_CREDITS.md).

## Notebook persistence

Automatic checkpoint saves use a single worker over immutable snapshots. Migration writes a revision batch before atomically updating the head; prior committed batches are not rewritten. Empty history is not accepted as implicit deletion. The whole Focus directory is required for complete backup including history. Loading history still reads all committed batches. Older builds cannot reconstruct the new journal. Source remains authoritative; formatted edits are mapped to safe source spans rather than lossy document conversion.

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

Palette polarity is derived from relative luminance of the effective background and text colors, not a new serialized field. Gallery appearance is a separate derived classification: Twilight is a 0.065–0.70 base-background luminance band; other valid colors are Light or Dark according to text polarity. Both Twilight variants use existing native Light/Dark modes. Sort and paging act on catalogue data; search is coalesced and bulk reset realizes one page. The .NET 10 experimental Fluent ThemeMode API is explicitly opted into only in ApplyNativeAppearance; accepted global and task palettes drive application-owned native controls, Windows high contrast selects System mode, and browser/foreign application appearance is independent. Gallery filtering is draft-only. Visual comfort is a separate persisted global preference; ComfortPalette projects transient effective brushes after applying the task palette, decreasing strength until existing contrast and polarity checks pass. High contrast bypasses projection. No screen overlay, gamma adjustment, browser script, foreign window mutation or input interception is used. Theme export retains original colors.

Task manager uses separate Details and Work tools pages and reflows its existing task list without replacing draft controls. Tool addition uses explicit website confirmation or the existing executable picker/file browser, with manual entry still available. The task editor maps filtered rows back to draft indices and captures edits before filtering; reordering is disabled while filtered. Tab and executable pickers preserve only filtered result identities. Toolbar hiding collapses the existing resource button/separator pair while retaining the descriptor, view, order, pin and width; pinned shortcuts are suppressed until shown. All-resource manager moves operate on full order; pointer and keyboard toolbar reordering use visible neighbors mapped back to full indices. Validation is read-only; final Save uses the original CSV serializer and atomic replacement. Keep app-owned form action bands outside the scrolling body; keep native file dialogs and exit/recovery callbacks unchanged.

Read AGENTS.md before implementation. Preserve original configuration semantics, attributions, license, recovery and packaging. Use file-scoped namespaces, four spaces, Allman braces for nontrivial blocks, meaningful XML documentation and the author's existing C# conventions. Keep plain responsive WPF surfaces, local icon fallback and native/high-contrast behavior. Do not add decorative generated imagery or alter reference repositories.

Use review branches and pull requests for substantive changes; keep related changes in one coherent commit and do not rewrite history. Main merges require owner authorization. Documentation-only maintenance may be pushed directly when explicitly authorized. Report exact commits and source ZIPs; distinguish source inspection, mathematical/model checks, executed builds/tests and owner-reported runtime evidence.

## Verification

Run both build configurations, the standalone regression executable, packaging and the manual Windows matrix in TESTING.md before claiming qualification. Test the actual desktop backend and architecture being advertised. HTML/CSS/SVG previews illustrate layout and are not WPF runtime evidence. A successful build does not certify native window restoration or recovery; report these separately.
