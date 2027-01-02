# Developer guide

[Run the app](../README.md) · [Test plan](../TESTING.md) · [Engineering reference](ENGINEERING_REFERENCE.md) · [Development history](DEVELOPMENT_HISTORY.md)

## Build and verify

Use the .NET 10 SDK. Windows is required to run the WPF interface. Install the WebView2 Runtime for embedded websites. Start in the repository root.

```cmd
dotnet build "Lockdown and Focus.csproj" -c Debug
dotnet build "Lockdown and Focus.csproj" -c Release -warnaserror
dotnet run --project Tests/FocusTasks.Tests.csproj -c Release
```

The app and regression project compile separately. The latter currently has unresolved references and definite-assignment errors. Record these separately from application failures. Run `bash docs/tools/build-check` for the clean Windows-targeted Release compiler gate. Cross-compilation cannot verify WPF layout, live window behavior or package startup.

Use [the branch rules](../AGENTS.md) for delivery. Check the remote parent before publishing one cumulative review commit with `[skip ci]`. Never overwrite concurrent work. Keep Windows qualification and main integration separate. The original roadmap is complete. Its records are historical.

## Where to make a change

- **Shared controls** live in [WorkspaceDesign](../Modules/Presentation/WorkspaceDesign.cs). The main window and [owned dialogs](../Modules/Presentation/WorkspaceDialog.cs) install window-local styles derived from application resources. Preserve explicit styles, system high contrast, native templates and automation peers. Use the Primary attached property for presentation. Set IsDefault only when pressing Enter should invoke the button.
- **Page structure** lives in [MainWindow](../MainWindow.xaml), [dashboard builders](../Modules/Dashboard/WorkspaceDashboard.cs) and [icon helpers](../Modules/Presentation/WorkspaceIcons.cs). Keep decorative icons out of the keyboard path and allow long text to wrap.
- **Task selection** starts in [the picker](../Choose%20A%20Task.xaml.cs). Keep filter predicates in [FocusTasks](../Modules/Tasks/FocusTasks.cs). Preserve the actual selected record across view changes. Review and clipboard actions must never start a task.
- **Web and desktop tools** have separate lifecycles. Read [application presentation](../APPLICATION_PRESENTATION.md) before changing focus, ownership, release or recovery.
- **More components** are listed in the [source map](ENGINEERING_REFERENCE.md#source-organization).

## Local storage and compatibility

Keep `Configuration/Contexts.csv` beside the application separate from per-user data under `%LOCALAPPDATA%\LockdownAndFocus\Focus`. Try migrations only with copies. Preserve task identity, saved aliases, palette order and old numeric filter values. Confirm cancellation leaves the original data intact. See [recovery](RECOVERY.md) and the [engineering reference](ENGINEERING_REFERENCE.md) for backup and compatibility details.

## Feature namespaces and source layout

Start at the [module map](ENGINEERING_REFERENCE.md#source-organization). Root C# files fell from 214 to seven, six XAML companions and AssemblyInfo. The 257 files under Modules include 175 feature files and 82 WPF partials. The latter must match the corresponding generated type. Test helpers use `Lockdown_and_Focus.Tests`. The existing top-level runner links the same portable files using their module paths. Run `dotnet run --project Tools/StyleAudit -- --namespaces` to detect misplaced declarations.

The former FocusCompanion.cs now has nine destinations. Session owns FocusCompanion, FocusTimers and RetainedWorkspace. Tasks owns FocusPreset and FocusTaskCheckpoint. History owns FocusSessionRecord. Desktop owns ApplicationPresentationMode. Settings owns WorkspacePreferences and the palette and font contracts formerly inside NotebookWorkspace. Storage owns FocusLocalStore. Keep partial store methods together and reuse existing serialization and path logic. DialogGeometry still uses the final type name, so the saved window keys survive qualification. Browser.Quotation captures a selection and MainWindow.Quotation reviews it before explicitly appending it.

### Selection edits and review

Open a multiline field, select source and use Ctrl+Shift+Space → Markdown formatting → Edit selected lines. The six groups keep 36 commands off the main toolbar, up from 21 commands in three groups. [DraftLines](../Modules/Markdown/DraftLines.cs) computes the result and protects empty filters. [MarkdownField](../Modules/Markdown/MarkdownField.cs) owns the preview and validates the original before applying. An unchanged preview now shows the text once. A destructive empty result still carries a warning. Verify with [WorkspaceChecks](../Tests/WorkspaceChecks.cs) and the [Windows checklist](../TESTING.md#workspace-regression-checks). Review high contrast, keyboard operation and narrow and wide dialogs at 75%, 100% and 125% on Windows.

1. **Keep completed tasks** — Collect checked tasks for a recap.
2. **Keep quotes** — Extract Markdown quotations.
3. **Keep links** — Find inline Markdown links and web addresses.
4. **Keep questions** — Gather lines ending in a question mark.
5. **Keep unique lines** — Keep nonblank lines that occur exactly once.
6. **Make bullets** — Use bullets and retain check marks.
7. **Mark tasks complete** — Finish only existing checkboxes.
8. **Indent one level** — Add four spaces to each nonblank line.
9. **Promote headings** — Raise headings by one level without losing the title.
10. **Remove heading markers** — Turn headings into ordinary lines and preserve hashtags.
11. **Separate paragraphs** — Separate adjacent nonblank lines with one blank line.
12. **Trim outer blank lines** — Keep interior spacing and a final line ending.
13. **Convert tabs to columns** — Turn tab stops into Markdown column separators.
14. **Uppercase selection** — Use invariant uppercase.
15. **Lowercase selection** — Use invariant lowercase.

### Catalogue and practice

Amber sundial and Lilac radio add 16 authored presets (2,952 → 2,968). The full catalogue grows from 11,544 to 11,560 across 1,445 families, with 2,890 per permanent phase and 1,445 per subdivision. Minimum contrast for the new foreground and surface pairs exceeds 4.9 to 1.

The 810 selectable practice families retain their identities. Each of the 26 question banks, four language banks, reflection pools and 58 expandable classification groups gained two entries. Classification membership rises from 10,644 to 10,760, declarations from 222 to 224, words from 201 to 203, symbols from 184 to 186, definitions from 284 to 286 and instruments and contexts from 190 to 192 each. Route and arithmetic bounds each gain two values. Seeded prompts can change. Increasing the question samples from 1,024 to 8,192 exposes previously missed pairs. Count distinct questions with their answers independently of option shuffling.

## Previous cleanup and regression coverage

The previous test project stopped at 110 compile errors. It now links the notebook modules and the same platform-independent helpers as the desktop app. Tests/WorkspaceChecks.cs runs in the normal suite and separately with --workspace. Tests/DocumentChecks.cs groups comparisons, snapshots, page transfers, reordering and heading edits. Run it independently with --documents. The runner defaults to failing fast. The optional --continue-on-failure switch records failed assertions and preserves a failing exit code. See [verification](../TESTING.md#workspace-regression-checks).

FocusCompanion.cs shrank from 13,416 to 1,856 lines. Modules/Settings/AuthoredPalettes.cs and ReviewedThemeCompanions.cs provide data through factories. Static field initialization stays with WorkspacePreferences so the default record exists before the factories execute. The original 2,936 authored entries and 8,592 historical entries retain their order and values.

SessionExport, ToolFilters, SettingsChanges and WorkspaceKeybindings.Actions separate data and formatting from the windows that display them. Settings persistence tests compare the shortcut dictionary by content alongside every remaining record field. Long definitions are checked for exact storage beyond the retired limit. Separate checklist assertions retain the preconditions and help locate failures. Backup fixtures save a second version before checking for a backup, then attempt a stale write. Recap and section-swap checks verify the actual family and destination labels.

### Editor and notebook review

The six selection edits previously appeared in a flat menu. Modules/Markdown/DraftLines.cs now groups 21 under Lists, Structure and Cleanup. MarkdownField.cs keeps the menu, preview, stale-source guard and native undo. The current selection remains visible and an empty extraction cannot overwrite it. The first fifteen examples cover the additional edits. The remaining examples cover navigation, study, practice, document comparison and guidance.

1. **Make checklist** — Turn notes into tasks and keep existing checkmarks.
2. **Number paragraphs** — Number each nonblank line and keep the gaps.
3. **Strip list markers** — Remove bullets, numbers and checkboxes without flattening nested lines.
4. **Keep pending tasks** — Extract unchecked Markdown tasks. An empty result leaves your text alone.
5. **Clear completed checks** — Reopen completed tasks for reuse.
6. **Quote selection** — Quote several paragraphs with their blank lines.
7. **Remove quote layer** — Remove just the outer quote marker.
8. **Demote headings** — Move ATX headings down one level, stopping at six.
9. **Keep headings** — Extract ATX heading lines for an outline.
10. **Remove common indent** — Remove only the common indentation prefix.
11. **Unwrap paragraphs** — Join wrapped prose while keeping paragraph breaks.
12. **Remove empty lines** — Compact a list by removing whitespace-only lines.
13. **Expand leading tabs** — Use four spaces per leading tab while preserving tabs inside the text.
14. **Reverse order** — Restore chronology by reversing the lines.
15. **Keep repeated lines** — Collect each exact duplicate once, in first appearance order.
16. **Open a whole-page link** — A page link works without a heading. Malformed anchors stay invalid.
17. **Jump to an underlined heading** — The outline takes you to the words above the underline.
18. **Fold a section** — Count the lines up to the next peer, including nested headings.
19. **Save alternative answers** — Trim cloze answers and keep the first spelling of each alternative.
20. **Preview a filter with no matches** — Try Keep pending tasks on text with no checkboxes. Apply stays disabled.
21. **Check the tense choices** — The choices include the correct tense even when it falls outside the original six labels.
22. **Count ordered outcomes** — The total and minimum questions can now use 4, 6, 8 or 12 faces.
23. **Check a letter range** — Compare the indicated run or the full word. Equal neighbors do not qualify.
24. **Compare an appended line** — The original last line stays unchanged when a new line follows it.
25. **Copy a walkthrough** — Copied guidance retains the step numbers shown in the app.

DocumentComparison.cs compares logical lines in the read-only viewer. NotebookDifference still compares exact revision text, including line terminators. WorkspaceGuidance.cs reuses the displayed step number in the exported walkthrough.

NotebookReferences.cs accepts a page identifier without requiring a fragment. NotebookMarkdownParser.cs maps source spans to heading lines, and NotebookStructure.cs counts the actual covered range excluding its trailing terminator. StudyTools.cs normalizes cloze alternatives. Modules/Puzzles/PracticeVariants.cs separates ordered dice totals and letter runs from presentation. Question IDs 782 and 789 have distinct display names to disambiguate 575 and 771. IDs and categories are unchanged. Seeded prompts for extended variants can differ from older builds.

### Catalogue verification

Jade pergola and Coral marquetry each add eight appearances. Authored entries increase from 2,936 to 2,952. Totals increase from 11,528 to 11,544 and from 1,441 to 1,443 families. There are 2,886 per permanent phase and 1,443 per subdivision. Minimum contrast across the 96 new foreground and surface pairs is 4.75 to 1.

All 810 selectable families remain. Each of 26 question banks, four language banks, the reflection pools and 58 expandable classification groups gains two entries. Classification membership grows from 10,528 to 10,644, declarations from 220 to 222, words from 199 to 201, symbols from 182 to 184, definitions from 282 to 284 and instruments and contexts from 188 to 190 each. Sequence starts and route lengths gain two values each. Sampled diversity checks use actual seeded question and answer pairs.

Windows rendering, editor undo, keyboard focus, high contrast and native hosting remain pending Windows verification. The accompanying offline explorer uses sample data and records the executed results separately.

## Quick theme selection and workspace tools

Previously, changing time of day required finding a sibling card among gallery results. The shared picker now leads with a family, an appearance and a draft sample. Filters, detailed tools and help open on demand. The card context menu can also preview a sibling. Save and Cancel remain with the host. A gallery filter never limits the variant lookup.

[ThemeVariants](../Modules/Settings/ThemeVariants.cs) indexes the existing catalogue by resolved family and measured appearance. ThemeVariantSelector renders that choice in both hosts. WorkspacePalettePicker routes it through the existing preview path. No second saved palette or comparison slot is needed. Tests round-trip every preset and reject missing keys. SessionReview and DraftLines operate on snapshots outside WPF. PageNavigation watches existing tab items and retains a single previous page per host.

### Supporting changes and additional workspace improvements

Items 1–15 cover shared pickers and reports. The additional 20 cover History (16–20), workspace actions (21–25), multiline drafts (26–31), adaptive tabs (32–33) and Planning (34–35).

1. **Count picker matches** — See how far a search narrowed the list without moving focus.
2. **Jump to a line** — Press Ctrl+G and enter 3 to reach a known line.
3. **Find selection** — Use Ctrl+Shift+F to reuse selected text as a query.
4. **Next heading** — Skip long paragraphs on the way to the next heading.
5. **Previous heading** — Recover the heading above a passage.
6. **Select section** — Include nested headings and stop before a peer.
7. **Copy outline** — Take heading levels and line locations without copying the prose.
8. **Mark unfinished items** — Collect both TODO reminders and unchecked steps.
9. **Next checked item** — Visit completed work without changing its state.
10. **Copy unfinished items** — Transfer remaining lines in source order.
11. **Count checklist lines** — Count explicit checkbox lines separately from reminders.
12. **Mark all repeated lines** — Include the first occurrence when reviewing duplicates.
13. **Copy repetition counts** — See frequencies for repeated nonblank lines only.
14. **Unmark blank lines** — Clean a marked range without clearing the other marks.
15. **Copy nonblank lines** — Remove blank separators while retaining deliberate repeats.
16. **Daily totals** — Group matching sessions by local start date.
17. **Weekday patterns** — Compare weekdays across dates without treating elapsed time as attention.
18. **Task activity spans** — Find the first and last matching day for each task.
19. **Latest progress by task** — Read the last ending checkpoint without summing cumulative goals.
20. **Break frequency** — Group sessions by zero, one or multiple breaks.
21. **Pin an action** — Pin a command for this session and find it through Action filters.
22. **Search titles only** — Exclude matches found only in command details.
23. **Review results** — Inspect a report without running a command.
24. **Explore this category** — Open a result’s context menu to explore related actions.
25. **Forget this recent action** — Remove one entry from recents while keeping the command available.
26. **Trim line endings** — Remove trailing tabs and spaces. Check intentional Markdown line breaks first.
27. **Collapse blank runs** — Keep a single paragraph break between blocks.
28. **Remove duplicate lines** — Keep the first exact occurrence and preserve blank separators.
29. **Renumber list** — Repair list numbers in order while keeping punctuation.
30. **Toggle checklist** — Invert each selected Markdown checkbox independently.
31. **Sort lines A–Z** — Alphabetize the selected lines with a preview before applying.
32. **Open page directory** — Use Ctrl+F8 in an adaptive tab group to jump directly to an available page.
33. **Previous page** — Use Ctrl+Shift+F8 to return without rebuilding the page.
34. **Record exact count** — Correct a checkpoint directly with the existing undo path.
35. **Plan next block** — Review a next-action draft without recording work in advance.

### Inventory and qualification

Saffron arcade and Wisteria tide add 16 authored palettes. Authored entries rise from 2,920 to 2,936 alongside 8,592 historical entries. Totals move from 11,512 to 11,528, from 1,439 to 1,441 families and from 2,878 to 2,882 per permanent phase. Each subdivision has 1,441 entries. The lowest new contrast across 96 foreground and surface pairs is 4.93 to 1.

The 810 puzzle families retain their identities. Each of 26 question banks, four language banks and 58 expandable classification groups gains two entries. Classification membership grows from 10,412 to 10,528. Sequence starts and route lengths gain two values each. Words grow from 197 to 199, symbols from 180 to 182, definitions from 280 to 282, instruments and contexts from 186 to 188 each and declarations from 218 to 220. Reflection pools also gain two entries each.

The Release compiler gate passed and 94 focused checks passed in a separate harness. This does not qualify the full regression project, which has existing compile errors. Windows interaction and accessibility checks remain open in [TESTING](../TESTING.md).

## Reports and task setup review

Read-only reports previously kept the search field, match options, movement controls and statistics above even a short checkpoint. A single Find and review expander now reveals them. The text takes initial focus. Copy report, Close and feedback remain available. Ctrl+F opens the expander and selects the query. F3 and Shift+F3 expose the search before moving. Folding the controls retains the query, marks and selection.

The report body moved from WorkspaceDialog.cs to Modules/Presentation/WorkspaceDialog.Report.cs. Both share the same dialog host, palette, zoom and overflow rules. Marks and searches stay local to each window. Verify narrow and wide views, keyboard access, cancellation and 75%, 100% and 125% zoom on Windows.

### Supporting improvements

FocusTasks.cs and Choose A Task.xaml extend nine filters to fourteen. Five sort orders become seven. Choose A Task.xaml.cs builds the reports from the currently displayed items. Existing filter positions and confirmation remain unchanged.

1. Personalized instructions finds briefs that substitute the display name.
2. Multiple website hosts identifies tasks that span sites without counting repeated pages twice.
3. Repeated tool names highlights ambiguous labels even when their targets differ.
4. HTTP links locates tasks with plain HTTP addresses for review.
5. Exactly one tool isolates simple setups.
6. Most websites first puts browser-heavy tasks at the top.
7. Longest instructions first helps prioritize lengthy briefs for editing.
8. The host scope matches a complete host, excluding subdomains.
9. The path scope searches a website path without its query or fragment.
10. The exe scope matches the full desktop filename independently of its directory.
11. Copy tool names without disclosing targets or adding checkbox syntax.
12. Copy matching tasks as an ordered Markdown checklist.
13. Review personalized instructions together, with a placeholder for missing ones.
14. Identify targets shared between matching tasks through task and tool names.
15. Review website host usage by distinct task count without exposing paths or query strings.

### Catalogue and evidence

FocusCompanion.cs adds Orchid letterpress and Fjord lantern. Authored appearances grow from 2,904 to 2,920, families from 1,437 to 1,439 and total appearances from 11,496 to 11,512. Each phase grows from 2,874 to 2,878. Historical entries stay at 8,592. All 96 contrast checks on the new appearances meet 4.5 to 1.

FocusExitPrompts.cs expands each of 26 question and four language banks by two, along with two additional values for sequence starts and route lengths. The 58 expandable classification groups grow from 174 to 176 each, taking membership from 10,296 to 10,412. Words grow from 195 to 197, symbols from 178 to 180, definitions from 278 to 280, instruments and contexts from 184 to 186 each. Declarations grow from 216 to 218 and each reflection stage gains two. Family identities are unchanged.

Tests/Program.cs checks exact and negative scopes, selection identity, catalogue totals and updated seeded samples. The full regression project has pre-existing compile errors. Report focused runs separately. See TESTING.md for Windows checks and AGENTS.md for the interactive report requirement.

## Authored text and workspace layout

Task home used to show a generic heading, then repeat the next action label inside a bold paragraph. One heading now introduces normal-weight text so emphasis in the user's writing stands out. The editor opens with a folded preview and keeps Apply and Cancel. Context commands stay in a submenu. Eleven tab hosts share WorkspaceDesign.Navigation. At four or more tabs the rail needs 1040 logical units and sufficient height. Smaller layouts retain top tabs and the same child controls.

The [module map](ENGINEERING_REFERENCE.md#source-organization) covers all 18 feature folders. Task home and Focus desk moved out of MainWindow.xaml.cs into separate partial files. These are source boundaries in one assembly. MainWindow owns session state. MarkdownField owns the original string on labels and delegates to NotebookMarkdown. FocusProgressWindow uses the original string when rebuilding steps. Test triple emphasis in Tests/Program.cs and repeat the checklist round trip on Windows.

### Supporting workflow ledger

[Checkpoint options](../Modules/Dashboard/MainWindow.CheckpointOptions.cs) adds one on-demand menu under Planning. Previously these operations required manually assembling text or editing individual fields. No clipboard change happens until a copy command is selected.

1. Review the current checkpoint in one report before sharing it.
2. Isolate remaining work without ticking or reordering steps.
3. Review completed work separately for a session recap.
4. Draft from the first pending step to customize it before saving.
5. Use the last pending step to plan backwards.
6. Use the intention as a starting point when the checklist is empty.
7. Turn the definition of done into a concrete action with Apply or Cancel.
8. Copy a complete handoff for the next session.
9. Export the ordered checklist with both tick states intact.
10. Transfer only pending work to a new list.
11. Copy only completed work to a log.
12. Copy the effective next action including the automatic step fallback.
13. Capture the intention and stopping point together.
14. Copy the goal count and unit independently of private notes.
15. Copy personalized instructions as source.
16. Correct larger count errors in either direction through the existing undo path.
17. In [shared pickers](../Modules/Presentation/WorkspacePicker.cs), Up from search reaches the last result directly.

### Inventory and checks

FocusCompanion.cs adds Honeycomb press and Cobalt observatory with eight authored appearances each. The 96 text and accent comparisons clear 4.5 to 1. Authored entries grow from 2,888 to 2,904, total entries from 11,480 to 11,496, families from 1,435 to 1,437 and each phase from 2,870 to 2,874. Historical entries stay at 8,592.

FocusExitPrompts.cs adds two questions to each of 26 banks and two examples per language bank. The 58 expandable classification groups grow from 172 to 174 members each, taking the total from 10,180 to 10,296. Four fixed groups stay intact. Words grow from 193 to 195, symbols from 176 to 178, definitions from 276 to 278, contexts and instruments each from 182 to 184. Declarations grow from 214 to 216. Each reflection stage, sequence starts and route lengths gain two options. Family IDs stay unchanged.

A focused portable run passed 69 checks including seeded samples, classification, palette coverage and nested emphasis. Counts of sampled distinct question and answer pairs are seed-dependent. The full regression project has separate compilation issues. [Windows checks](../TESTING.md#markdown-and-navigation-on-windows) remain pending.

## Popup layout and verification

WorkspaceDialog.Show distinguishes new resizable editors from remembered windows and content-fitting prompts. When zoom is below 100%, a fresh manual editor at least 640 × 460 keeps its nominal dimensions within the work area. Layout zoom still applies to its content. ReserveBody caps a single scrolling band at 36% of root height and multiple bands at 52% combined. Normal settings actions dock independently. A stacked preview uses at most 28% of the available editor height or 160 units, whichever is smaller.

WorkspacePreferencesWindow starts at 1180 × 800 instead of 1080 × 720 before zoom and placement limits. The preview starts closed. The section list switches to the left at 740 × 450 editor units when the tabs fit. Short panes gain an outer scroll fallback. The draft, page order and shortcut handlers stay in place. Feedback, validation and restore paths are covered by the [popup test plan](../TESTING.md#popup-layout-and-keyboard-checks).

### Information overload and architecture review

Previously the exit puzzle put a complete strategy reference above the first row. The initial view now places one objective above the board. SliderPresentation.BoardGuide reads the loaded layout and deduplicates its abilities. It has no WPF dependency and performs no combat evaluation. InscryptionSliderView refreshes the notes when a layout is replaced. The [practice guide](PRACTICE.md) retains the longer comparison.

MainWindow owns one ContentControl throughout verification so WorkspaceDialog applies zoom once. The review, text puzzle and cabinet share WorkspaceDialog.Details for optional sections. Eleven repeated board-launch handlers now share a single factory path in FocusExitPuzzle. Each launch still captures its own return view. The tests check that reading help leaves the layout unchanged, hides unrelated abilities and handles a board without sigils. See the [exit scenarios](../TESTING.md#exit-puzzle-and-recovery) for remaining Windows checks.

### Task selection ledger

FocusTasks.cs handles the search grammar and tool summaries. Choose A Task.xaml and its code-behind expose these independent shortcuts and review actions. No additional always-visible buttons are required.

1. Quote words to require an adjacent phrase.
2. Exclude unwanted words or scopes with a leading minus.
3. Restrict a term to the name while broader matching is enabled.
4. Find an instruction using notes even with detail search off.
5. Locate a tool by its display label.
6. Search website hosts without matching query text.
7. Inspect URL fragments independently of desktop paths.
8. Find desktop labels or executables without matching websites.
9. Match an exact tool count.
10. Review the mix of website and desktop tools directly in each row.
11. Copy distinct hosts without private paths or query strings.
12. Compare the current result set in a read-only report.
13. Press Ctrl+L to reach a folded filter.
14. Toggle detail matching with Ctrl+Shift+F without moving through the filters.
15. Press Up in search to reach the last result without launching it.
16. Disable Reset when the search and filters are already clear.

### Catalogue changes for popup review

FocusCompanion.cs adds eight hand-picked appearances each for Fern alcove and Briar stationery. Authored entries grow from 2,872 to 2,888, total entries from 11,464 to 11,480, families from 1,433 to 1,435 and each phase from 2,866 to 2,870. The 8,592 historical entries are unchanged. The minimum of 96 text and accent contrast comparisons across the new backgrounds, toolbars and selections is 5.47 to 1.

FocusExitPrompts.cs adds two entries to each of 26 question banks and four language banks. The 58 expandable classification groups rise from 170 to 172 members each, giving 10,064 to 10,180 members including four fixed groups. Words rise from 191 to 193, symbols from 174 to 176, definitions from 274 to 276, and contexts and instruments from 180 to 182 each. Sequence starts and route lengths each gain two values. Declarations rise from 212 to 214 with two added options per reflection stage. Tests/Program.cs records seeded sample counts and checks scoped search. No new puzzle families were introduced.

The settings, task and recovery guides, feature reference and Windows test plan reflect this revision. Live Windows screenshots and keyboard, monitor and recovery checks remain pending.

## Previous shared interface review

The shared presentation change covers the shell, dashboard, picker, Notebook heading, browser and application surfaces, confirmation and shared dialogs. The following independent picker improvements are implemented in Choose A Task.xaml, its code-behind and FocusTasks.cs. Check behavior with [the selector scenarios](../TESTING.md#task-selection).

1. Web only isolates browser sessions.
2. Desktop only isolates installed tools.
3. Both web and desktop finds mixed setups.
4. Repeated tool targets flags duplicate entries within one task.
5. Missing instructions locates tasks needing a brief.
6. Reverse name sorting makes the end of a long list easy to reach.
7. Tool-count sorting in either direction separates simple and complex setups.
8. Ctrl+F returns to search and selects the old query.
9. F6 and Escape provide a keyboard round trip through narrow previews.
10. Copy a Markdown checklist to plan tool setup.
11. Copy the current result names in display order to share a shortlist.
12. Copy only URLs or only desktop paths to separate resources.
13. Find other tasks using exact targets before editing a shared setup.
14. Compare the proposed tools with the current task before switching.
15. Read personalized instructions in a larger report without starting a session.

Filter choices grow from four to nine and sorts from two to five. Existing entries retain their positions.

### Catalogues and evidence

FocusCompanion.cs adds Maple bindery and Evening iris, eight appearances each. Authored palettes increase from 2,856 to 2,872. The 8,592 historical entries remain in place. Totals move from 11,448 to 11,464 across 1,431 to 1,433 families, or 2,862 to 2,866 per phase. All 96 text and accent comparisons for the new palettes exceed 4.5 to 1.

FocusExitPrompts.cs keeps 810 selectable families. Each of 26 literal and four language banks gains two entries. Classification grows from 9,948 to 10,064 across 58 expandable groups and one fixed group of 204. Five-letter words grow from 189 to 191, symbols from 172 to 174, definitions from 272 to 274, contexts and instruments from 178 to 180 each. Ordinary exit statements grow from 210 to 212 with two more prompts per reflection stage. See [seeded checks](../Tests/Program.cs) for exact distinct sample counts. Samples can contain repeats or miss entries.

The README, user chapters, recovery paths, engineering map and test entry point were reorganized together. Earlier ledgers and test plans remain in the archives. Windows screenshots, interaction checks and package verification are still pending.
