# Development guide

[README](../README.md) · [User guide](USER_GUIDE.md) · [Architecture](../APPLICATION_PRESENTATION.md) · [Testing](../TESTING.md) · [Project instructions](../AGENTS.md)

## Notebook heading section append, new fourteen-move expert sliders, fifty theme remediations and ordinary taxes

This pass follows `297fb299260e5c121c8d3e3a3f333a215d4b0747` on `review/native-titlebar-compatibility`. It adds source-only independent feature `UX-SECTIONAPPEND-001`: non-destructive append of one exact heading section to the end of a chosen notebook page, plus separate new expert cabinet slider boards with shortest plans of at least fourteen moves while the existing ten-move practice generator stays unchanged. It also pays one complete ordinary tax set, including fifty historical theme family remediations per the owner's recurring per-pass rule. No Windows WPF runtime was available, so UI interaction and the regression executable remain owner-run. No newer Raven Windows Release build output file was present in the workspace. The strict release build check `docs/tools/build-check` passes with `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`.

### Implementation summary

- **Notebook heading section append:** `NotebookSectionAppend.cs` validates the current source page, selected exact heading section and target page; `ResultText` preserves every existing target character, appends the exact section with an optional `\n\n---\n\n` rule separator or a `\n\n` blank line separator, and returns only the section for an empty target; `Append` returns the target identity and title with the new text; `Summary` reports target title, size change, separator and preserved target text. `MainWindow.NotebookSectionAppend.cs` adds the modal **Append heading section** dialog with section picker, target page picker, horizontal-rule and open-target checkboxes, live read-only resulting-page preview, Copy preview, Append default action, live feedback and guards for closing, task, session, page list, active page, source text, target existence and stale section; after confirmation it saves the updated target with the existing checkpoint/revision path and optionally opens the target. `MainWindow.CommandCenter.cs` and `MainWindow.NotebookWorkspace.cs` add Notes command, context-menu and page-options routes; `docs/POPUP_AUDIT.md` records the new dialog.
- **New expert slider puzzles (old sliders untouched):** `InscryptionSliderBoard.cs` keeps `Practice` and `PlanningMinimumMoves = 10` unchanged and adds `ExpertPlanningMinimumMoves = 14`, `ExpertLanePatterns` (six lane layouts over buried reserve, ground decoy, Airborne decoy and guarded decoy lanes), ground one/two-power and Airborne attacker pools, `ExpertPractice(Random)` and a four-buried `ExpertFallback`. Each candidate starts below the damage goal, passes attack-potential checks requiring all four lanes to total at least five and the best three to total less than five, and is accepted only when BFS finds a shortest plan of at least fourteen moves. Buried lanes start with a row-0 attacker above a zero-power row-1 blocker and empty rows 2–3, forcing two blocker slides down followed by two attacker slides down (four moves per buried lane). Standard and Airborne decoy lanes use 3- and 2-move paths; guarded Airborne lanes require moving the zero-power guard up before the decoy and Airborne attacker reach the attack row. `InscryptionSliderView.cs` adds **New expert board** and expert copy beside the unchanged **New practice board**; `FocusExitPuzzle.cs` adds **Expert cabinet sliders…** beside the unchanged **Inscryption sliders…**. A temporary pure harness verified 256 seeded expert boards: all solvable, initial damage below goal, shortest 14–16 moves, 256 distinct, all four lanes required on all 256, 256 with buried reserves, 87 with guarded Airborne lanes, 127 with standard ground decoy lanes, 131 with Airborne decoy lanes, fallback unused; four-buried fallback shortest plan 16. Existing practice generator remained min 10 / max 11 on the same 256 seeds.
- **Independent UX tax (32 accessible metadata/help improvements, no bindings/handlers/names/layout/styles/tab order/persistence changed):** `TaskConfigurationWindow.cs` (13): 1 root editor layout accessible region/help/tooltip; 2 guidance/header region; 3 read-only shortcuts content panel; 4 shortcut summary dynamic ItemStatus/tooltip; 5 bottom action group tooltip; 6 validation region tooltip; 7 validation results LabeledBy relation; 8 draft action feedback dynamic HelpText; 9 CSV editor LabeledBy relation; 10 editor surface editing-region name/help/tooltip; 11 editor help and Tab guidance; 12 validation status dynamic ItemStatus/HelpText/tooltip; 13 CSV editor dynamic ItemStatus for draft match state. `ExecutablePickerWindow.cs` (19): 14 root picker layout region; 15 search header region; 16 filename label; 17 discovery status tooltip; 18 search progress tooltip; 19 search action group; 20 search help reference; 21 selection/confirmation footer; 22 action feedback dynamic HelpText/tooltip; 23 confirmation action group; 24 results surface; 25 results header/filter group; 26 advanced filter fields group; 27 sort label; 28 search-scope label; 29 discovery-source label; 30 selected executable details dynamic ItemStatus; 31 results list dynamic tooltip; 32 filtered-out removal enabled help with confirmation cue.

### Tests and docs

- `Tests/Program.cs` updates puzzle/pool/classification/theme/exit-template counts, adds family IDs 736–744 diversity, name and group-cycle checks, two new theme family and 50 remediation assertions, new expert-slider 256-seed minimum/all-lane/variety/fallback assertions, and `NotebookSectionAppend` exact text, separator, empty-target, summary, stale-source and invalid-target tests. `Tests/FocusTasks.Tests.csproj` links `NotebookSectionAppend.cs`. The regression project still has pre-existing compile errors unrelated to this pass and was not claimed as a passing run.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record the feature, independent feature `UX-SECTIONAPPEND-001`, new expert sliders, raised remediation rule and updated counts. Ledger proposal totals remain 100 awaiting Windows, 0 partial, 0 unassessed; independent features are 57.

### Required ordinary taxes

- **Puzzle:** nine balanced families IDs 736–744 (Sum of proper divisors, Move last letter to front, Reversed A1Z26 decode, Speaker-order immediate-successor deduction, Grid diagonal reflection change count, Horology term definitions, Red high-rank count in five cards, Three-letter containment word choice, Tic-tac-toe immediate winning cell); stable IDs 745; selectable families 729; nine groups of 81; exit declarations 190 unique. All previously expanded curated and procedural pools gained two entries each: five-letter words 169; visual symbols 152; observed curated counts for families 18..34, 47 and 94 `145/146/146/145/144/143/145/144/144/146/141/146/146/146/144/146/143/144/146`; suffix ID 53 = 143; equalized IDs 63/68/73/78/83/88 = `146/146/142/144/138/139`; grammar/POS 149 entries with 148 observed pairs (one historical duplicate retained); instrument observed 158; contextual observed 158; adjective observed 143; negative-prefix observed 148; tense observed 144. Other expandable subject/name/people/object/symbol/color/activity/strategy/tool/syllable arrays and all previously taxed tuple/glossary arrays were extended by two entries each. Classification inventory is valid with 62 groups and 8,788 unique case-insensitive literals: 58 expandable categories at 148 and finite domains at 50/50/52/52. Certainty distinct counts are 104 for `(true,false)`, 103 for `(true,true)`, 106 for `(false,false)` and 105 for default `(false,true)`; test mapping `(true,false)=>104`, `(true,true)=>103`, `(false,false)=>106`, default 105. Parameter `a` extends through 137 (`Next(6, 138)`) and the procedural route maximum is 204 (`Next(3, 205)`). Corrected the pre-existing mirror-row choice set so its answer is always among the four options; all 745 families passed a temporary generation contract harness.
- **Theme:** two new complete eight-appearance families: Heron amber cartography and Iris quarry ledger (16 authored). Remediated fifty more historical families with 350 explicit reviewed companions (seven per family): Black raspberry typeset, Green obsidian folio, Frosted opal journal, Vanilla amber manuscript, Rose quartz stationery, Blue iris porcelain dawn, Green tea manuscript dawn, Pink clay ledger dawn, Deep harbour chart dusk, Mulberry silk ribbon dusk, Old bronze folio dusk, CRT phosphor atelier, Nocturnal violet neon, Ember foundry, Snowdrop laboratory, Lemon sorbet studio, Glacial orchid silk, Tropical lagoon tile dawn, Marigold plaster dawn, Thistle watercolor dawn, Storm petrol glass dusk, Burnt sienna wool dusk, Mossstone library dusk, Midnight oscilloscope, Aubergine ink vault, Burnished iron furnace, Porcelain mint laboratory, Sunlit peach stationery, Snowberry lavender vellum, Sea glass index dawn, Golden apricot fresco dawn, Periwinkle fabric dawn, Steel rain terminal dusk, Crimson tapestry dusk, Fern bronze archive dusk, Lemon porcelain index, Polar cyan paper, Orchid chalk atlas, Abyssal teal glass, Black cherry observatory, Obsidian ochre workshop, Glacial jade ledger dawn, Copper linen folio dawn, Bluebell ceramic dawn, Deep lagoon ceramic dusk, Mulberry felt dusk, Golden lichen dusk, Pearl olive manuscript, Icy lilac blueprint and Shell coral notebook. Authored 2,696; families 1,411; total 11,288; each phase 2,822; each subdivision 1,411; reviewed 6,660; legacy 1,932; generated 8,592; remaining legacy families 276; all 11,288 palette names and six-role colour tuples unique; changed/new minimum contrast 4.554029905756308:1; full minimum 4.5028075307024835:1.
- **Independent UX:** 32 accessible metadata/help improvements across `TaskConfigurationWindow.cs` (13) and `ExecutablePickerWindow.cs` (19) as listed above.

## Four-lane ten-move planning sliders, fifty theme remediations and ordinary taxes (previous)

This pass follows `c64c84ec4e7b636b64d228d71548674f97fce580` on `review/native-titlebar-compatibility`. It adds source-only independent feature `UX-SLIDERPLAN-001`: a further revamp of generated cabinet slider practice boards into deeper four-lane planning puzzles that require all four lanes and at least ten moves in the shortest plan, with Airborne-only lanes past locked reserves, locked-blocker bypass lanes and unlocked guarded lanes. It also pays one complete ordinary tax set, including fifty historical theme family remediations per the owner's recurring per-pass rule. No Windows WPF runtime was available, so UI interaction and the regression executable remain owner-run. No newer Raven Windows Release build output file was present in the workspace. The strict release build check `docs/tools/build-check` passes with `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`.

### Implementation summary

- **Four-lane ten-move planning slider revamp:** `InscryptionSliderBoard.cs` raises `PlanningMinimumMoves` to `10` and generates four archetypes, all of which need all four lanes to reach the damage goal: a locked-blocker bypass lane with an empty attack row and an Airborne attacker (one move, plus three three-move swap lanes = 10), an Airborne-only lane with a locked reserve blocking parking, an empty active lane and a decoy over an Airborne attacker (two moves, plus three swaps = 11), a bypass lane combined with an unlocked guarded lane (one plus three plus two swaps = 10), and an Airborne-only lane combined with a guarded lane (two plus three plus two swaps = 11). Attack-potential checks require all four lane attacks to total at least five and the best three to total less than five, forcing the fourth lane; the shortest-plan BFS rejects every board below ten moves. The deterministic fallback uses four decoys over non-Airborne attackers with attacks 2, 1, 1 and 1, so all four lanes need three-move swaps for a shortest plan of twelve. `InscryptionSliderView.cs` explains the ten-move requirement, all-lane planning and Airborne lane types; existing Hint shortest-remaining-move feedback, Check shortest-plan reporting, reset, undo, import/export, clipboard, skip and recovery behavior stay intact.
- **Independent UX tax (34 accessible metadata/help improvements, no bindings/handlers/names/layout/styles/tab order/persistence changed):** `FocusHistoryWindow.cs` (9): 1 header region; 2 emptyPanel; 3 listArea; 4 statePanel; 5 sortPanel; 6 dynamic AddFilter panel; 7 shortcutsHelpText; 8 footer; 9 footerPanel. `WorkspacePreferencesWindow.cs` (25): 10 previewBar; 11 previewTabs; 12 config sample tab; 13 active sample tab; 14 detail helper line; 15 previewProgress; 16 goalSurface; 17 workspaceSample; 18 notebookSample; 19 sourceSurface; 20 renderedSurface; 21 dependencyHeading; 22 picker; 23 custom editor region; 24 fontActions; 25 visibilityActions; 26 comfortLabel; 27 tintRow; 28 spokenDefault; 29 behaviorActions; 30 sizingActions; 31 notebookActions; 32 comfortActions; 33 compareActions; 34 profileActions.

### Tests and docs

- `Tests/Program.cs` updates puzzle/pool/classification/theme/exit-template counts, adds family IDs 727–735 diversity, name and group-cycle checks, two new theme family and 50 remediation assertions, and ten-move/all-lane/Airborne-only/locked-bypass/guarded-lane/twelve-move-fallback slider assertions. A temporary pure harness verified 256 seeded slider boards (all solvable, initial damage below goal, shortest 10–11 moves, 256 distinct boards from 256 seeds, 80 with locked row-1 blockers, 131 with unlocked guarded lanes, 176 with Airborne-only lanes, 80 with locked-blocker bypass lanes, fallback unused, elapsed about 2.5 seconds) and fallback shortest plan 12. The regression project still has pre-existing compile errors unrelated to this pass and was not claimed as a passing run.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record the feature, independent feature `UX-SLIDERPLAN-001`, raised remediation rule and updated counts. Ledger proposal totals remain 100 awaiting Windows, 0 partial, 0 unassessed; independent features are 56.

### Required ordinary taxes

- **Puzzle:** nine balanced families IDs 727–735 (Sum of squares of two consecutive integers, Swap second and fourth letters, Odd-position Caesar decode, Three-ticket exclusion deduction, Grid half-turn change count, Mineralogy term definitions, Ranks summing to fourteen pair count, Exact-vowel-count word choice, 2048 right-merge result); stable IDs 736; selectable families 720; nine groups of 80; exit declarations 188 unique. Pools: all 26 static curated question banks expanded with new unique Q/A pairs (observed 19-bank counts `144/144/143/144/142/141/143/142/143/144/140/144/143/144/141/144/143/142/144`; suffix ID53 142; equalized IDs 63/68/73/78/83/88 = `144/144/141/142/136/138`); five-letter 167/167; visual symbols 150/150; broad words/clues 250/250; assignment people 146/145 and objects 146/146; game symbols/colors 144/141 each; contextual words 156/155 and clues 156/156 (pairs 156); instrument terms 156/152 and uses 156/153 (pairs 156); POS examples 147/146 with 146 generated pairs; adjective degrees 146 tuples/438 strings with 141 pairs; tense 142 tuples/142 pairs; negative-prefix 146/146; subject 68/66 and name 68/68 pools; second assignment people/objects 68/68 each; syllable groups 92 each (276 unique words); study activities 66/66; study strategies/tools 46 each; events 12, keys 28, subject lists 20 each, trait pairs 10, people/items 10 and 8; all 41 pre-existing tuple/glossary arrays gained two new tuples (research/archive/writing/editing glossaries 54, 56, 66 and 68). Classification 8,672 unique case-insensitive literals (58 expandable categories at 146; finite 50/50/52/52), duplicates corrected. Certainty entries 102/102, 102/101, 104/104 and default 104/103 (distinct 102/101/104/103; test mapping `(true,false)=>102`, `(true,true)=>101`, `(false,false)=>104`, default 103); parameter `a` through 135; route maximum 202. Fixed a chained array insertion missing comma/brace at the labels pool, raised family 727's operand range to 29 outcomes and replaced duplicate candidate entries before edits.
- **Theme:** two new complete eight-appearance families: Foxglove tide ledger and Hazelnut lithograph folio (16 authored). Remediated fifty more historical families with 350 explicit reviewed companions (seven per family): Deep teal railway dusk, Plum leather folio dusk, Burnished ochre wool dusk, Blackened titanium desk, Mulled blackberry ink, Glacier pearl desktop, Warm vanilla typescript, Orchid icing paper, Morning fjord enamel dawn, Tea leaf parchment dawn, Rosewater ceramic dawn, Harbour basalt dusk, Damson brocade dusk, Antique olive vellum dusk, Black walnut inkstone, Night orchid lacquer, Deep spruce enamel, Silver rain stationery, Eggnog manuscript, Pink opal ledger, Seafoam lithograph dawn, Golden sage linen dawn, Peach cameo plaster dawn, Atlantic storm cloth dusk, Blackcurrant tapestry dusk, Old brass parchment dusk, Coal blue fountain pen, Dark cherrywood ledger, Pine tar sketchbook, Ice mint notepaper, Vanilla sand ceramic, Violet pearl folio, Foggy denim paper dawn, Celery ceramic dawn, Blush limestone dawn, Petrol bookbinding dusk, Crushed plum velvet dusk, Coal blue observatory, Black rose inkstone, Cedar shadow vellum, Glacial mint porcelain, Butter pastry ledger, Lavender pearl notebook, Morning denim frost dawn, Celadon garden paper dawn, Raspberry milk glass dawn, Ocean slate atlas dusk, Damson ribbon press dusk, Bronze olive folio dusk and Night tram console. Authored 2,680; families 1,409; total 11,272; each phase 2,818; each subdivision 1,409; reviewed 6,310; legacy 2,282; generated 8,592; unique explicit tuples 8,990 with all 11,272 palette names and six-role tuples unique; remaining legacy families 326; changed/new min contrast 4.510404108142609:1; full minimum 4.5028075307024835:1.
- **Independent UX:** 34 accessible metadata/help improvements across `FocusHistoryWindow.cs` (9) and `WorkspacePreferencesWindow.cs` (25) as listed above.

## Notebook section copy, nine-move planning sliders, fifty theme remediations and ordinary taxes (previous)

This pass follows `04673c2d8862fd7f241fa234def5769090d1d8eb` on `review/native-titlebar-compatibility`. It adds source-only independent feature `UX-SECTIONCOPY-001`: non-destructive notebook heading section clipboard copy and a further revamp of generated cabinet slider practice boards into deeper nine-move planning puzzles with frozen locked lanes and unlocked Airborne-guarded lanes. It also pays one complete ordinary tax set, including fifty historical theme family remediations per the owner's recurring per-pass rule. No Windows WPF runtime was available, so UI interaction and the regression executable remain owner-run. No newer Raven Windows Release build output file was present in the workspace. The strict release build check `docs/tools/build-check` passes with `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`.

### Implementation summary

- **Notebook heading section copy:** `MainWindow.NotebookSectionCopy.cs` adds `ShowNotebookSectionCopy` with a heading picker, section count/range summary, read-only exact Markdown preview, preview details, default Copy section Markdown action using `NotebookSectionExport.OutputText` for exact validation, live feedback, Close/Escape and guards for closing, session, task, page-list, active-page, source-text and stale-section changes. No file writes or save picker are added; the page, bookmarks, revisions and task data stay unchanged. `MainWindow.CommandCenter.cs` adds the Notes command and `MainWindow.NotebookWorkspace.cs` adds both page-menu entries. `NotebookSectionExport.cs` remains the tested pure output/text validation helper used by both export and copy.
- **Nine-move planning slider revamp:** `InscryptionSliderBoard.cs` raises `PlanningMinimumMoves` to `9` and generates three planning archetypes: a frozen locked lane (locked blocker between decoy and attacker so that lane can never yield damage while the other three lanes require three-move swaps), an unlocked guarded lane whose Airborne attacker bypasses the remaining decoy after the guard moves up, and both a guarded lane and a frozen dead lane. Potential checks ignore frozen lanes and the shortest-plan BFS rejects every board below nine moves. The deterministic fallback uses four non-Airborne two-attack cards behind decoys, so three lanes each need a three-move swap for a shortest plan of nine. `InscryptionSliderView.cs` explains the nine-move planning requirement, frozen lanes and guarded lanes; existing Hint shortest-remaining-move feedback, Check shortest-plan reporting, reset, undo, import/export, clipboard, skip and recovery behavior stay intact.
- **Independent UX tax (30 accessible metadata/help improvements, no bindings/handlers/names/layout/styles/tab order/persistence changed):** `ApplicationCatalogWindow.cs` (10): 1 header region name/help; 2 matchModeLabel; 3 categoryLabel; 4 sortLabel; 5 count view-only tooltip; 6 browseActions name/help; 7 toolMenu temporary-view tooltip; 8 shortlistStatus private unsaved tooltip; 9 footer name/help; 10 actions name/help. `FocusProgressWindow.cs` (20): 11 countActions; 12 countActionStatus; 13 workloadHeading; 14 workloadCopyStatus; 15 workloadButtons; 16 goalCopyStatus; 17 copyGoal; 18 dynamic checklist checkbox; 19 dynamic checklist remove button; 20 entryStatus; 21 checklistCopyStatus; 22 templateStatus; 23 parkingSummary; 24 noteStatus; 25 suggestionEnabled checkbox; 26 presetStatus; 27 defaultsPreview; 28 handoffStatus; 29 handoffDraftState; 30 handoffSavedSummary.

### Tests and docs

- `Tests/Program.cs` updates puzzle/pool/classification/theme/exit-template counts, adds family IDs 718–726 diversity, name and group-cycle checks, two new theme family and 50 remediation assertions, and nine-move/frozen-lane/Airborne-guarded-lane/three-swap-fallback slider assertions. Pure harness verified 256 seeded slider boards (all solvable, initial damage below goal, shortest 9 moves on every seed, 256 distinct boards from 256 seeds, 166 boards with frozen locked lanes, 175 with unlocked guarded lanes, all 256 with enemy row-1 cards or blockers, fallback unused) and a separate fallback board shortest plan of 9 moves. A second pure harness verified section export output and filename checks already shared by copy. The regression project still has pre-existing compile errors unrelated to this pass and was not claimed as a passing run.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record the feature, independent feature `UX-SECTIONCOPY-001`, raised remediation rule and updated counts. Ledger proposal totals remain 100 awaiting Windows, 0 partial, 0 unassessed; independent features are 55.

### Required ordinary taxes

- **Puzzle:** nine balanced families IDs 718–726 (Sum of two positive cubes, Swap first and third letters, Consonant-shift Caesar decode, Three-event time-slot deduction, Grid mirror missing cell, Bookbinding term definitions, Adjacent-rank card pair count, First-letter-after-second word choice, Tic-tac-toe winning move count); stable IDs 727; selectable families 711; nine groups of 79; exit declarations 186 unique. Pools: all 26 static curated question banks expanded with new unique Q/A pairs (observed 19-bank counts `142/142/142/142/141/139/140/140/141/142/138/142/142/142/140/142/141/140/142`; suffix ID53 140; equalized IDs 63/68/73/78/83/88 = `142/142/139/140/134/136`); five-letter 165/165; visual symbols 148/148; broad words/clues 248/248; assignment people 144/143 and objects 144/144; game symbols/colors 142/139 each; contextual words 154/153 and clues 154/154 (pairs 154); instrument terms 154/150 and uses 154/151 (pairs 154); POS examples 145/144 with 144 generated pairs; adjective degrees 144 tuples/432 strings with 139 pairs; tense 140 tuples/140 pairs; negative-prefix 144/144; subject 66/64 and name 66/66 pools; second assignment people/objects 66/66 each; study activities 64/64; study strategies/tools 46 each; all 38 pre-existing tuple/glossary arrays expanded by one tuple (+2 strings; research/archive/writing/editing glossaries 56, 54 and 66 as reported). Classification 8,556 unique case-insensitive literals (58 expandable categories at 144; finite 50/50/52/52), duplicates corrected. Certainty entries 100/100, 100/99, 102/102 and default 102/101 (distinct 100/99/102/101; test mapping `(true,false)=>100`, `(true,true)=>99`, `(false,false)=>102`, default 101); parameter `a` through 133; route maximum 200.
- **Theme:** two new complete eight-appearance families: Briar rose ledger and Cedar smoke folio (16 authored). Remediated fifty more historical families with 350 explicit reviewed companions (seven per family): Espresso marginalia, Newsprint frost dawn, Sundial glass dawn, Terracotta glass dawn, Newsprint canvas dusk, Sundial satin dusk, Terracotta satin dusk, Midnight copperplate, Deep plum neon, Carbon seaweed, Vanilla glacier ceramic, Pearl daffodil stationery, Powdered rose cameo, Lagoon glazed tile dawn, Olive linen swatch dawn, Rose clay fresco dawn, Darkroom ruby dusk, Graphite sonar dusk, Bronze herbarium dusk, Basalt fountain pen, Evergreen type case, Frosted peppermint porcelain, Champagne index card, Arctic lavender chalk, Celadon mosaic dawn, Pressed violet paper dawn, Antique apricot tile dawn, Juniper railway dusk, Damson velvet theatre dusk, Slate observatory dusk, Obsidian library stamp, Midnight mulled wine, Forest enamel terminal, Clouded sapphire porcelain, Buttercream folio, Peony silk paper, Blue hydrangea wash dawn, Pear orchard linen dawn, Rose quartz plaster dawn, Rainy harbour dusk, Mulberry velvet atlas dusk, Olive bronze chronicle dusk, Nightshade printing press, Midnight ocean brass, Smoked cinnamon ink, White jade sketchbook, Frosted lilac meringue, Morning mist porcelain dawn, Marzipan olive dawn and Raspberry plaster dawn. Authored 2,664; families 1,407; total 11,256; each phase 2,814; each subdivision 1,407; reviewed 5,960; legacy 2,632; generated 8,592; unique explicit tuples 8,624; changed/new min contrast 4.63798734038468:1; full minimum 4.5028075307024835:1.
- **Independent UX:** 30 accessible metadata/help improvements across `ApplicationCatalogWindow.cs` (10) and `FocusProgressWindow.cs` (20) as listed above.

## Notebook section export, seven-move planning sliders, fifty theme remediations and ordinary taxes (previous)

This pass follows `c314a96790685593b37ce79e95a1ef6300294c6a` on `review/native-titlebar-compatibility`. It adds source-only independent feature `UX-SECTIONEXPORT-001`: non-destructive notebook heading section export and a further revamp of generated cabinet slider practice boards into harder multi-stage planning puzzles that remain fair and solvable with a shortest plan of at least seven moves. It also pays one complete ordinary tax set, including fifty historical theme family remediations per the owner's new per-pass rule. No Windows WPF runtime was available, so UI interaction and the regression executable remain owner-run. No newer Raven Windows Release build output file was present in the workspace. The strict release build check `docs/tools/build-check` passes with `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`.

### Implementation summary

- **Notebook heading section export:** `NotebookSectionExport.cs` adds pure `OutputText`, `SuggestedFileName`, `ValidFileName` and `Summary`. `OutputText` revalidates the exact heading section against the current page and returns exact section Markdown without adding a newline; `SuggestedFileName` sanitizes invalid filesystem characters and control/whitespace runs, caps the suggestion at a filesystem-safe length and falls back to `notebook-section.md`; `ValidFileName` checks `.md` extension and rejects separators or invalid characters. `MainWindow.NotebookSectionExport.cs` adds `ShowNotebookSectionExport` with a heading picker, section count/range summary, read-only exact preview, preview summary, Copy preview, Export Markdown… save picker, Close/Escape, live feedback and guards for closing, session, task, page-list, active-page, source-text and stale-section changes. The file is written only after the save picker is confirmed; page, bookmarks, revisions and task data are unchanged. `MainWindow.CommandCenter.cs` adds the Notes command and `MainWindow.NotebookWorkspace.cs` adds both page-menu routes.
- **Seven-move planning slider revamp:** `InscryptionSliderBoard.cs` adds `PlanningMinimumMoves = 7`, low-power attacker pools, zero-attack decoys, locked-blocker lanes with Airborne bypass cards, unlocked-defender lanes and guarded swap lanes, plus a top-three attack-potential precheck and a three-swap fallback board (`Coyote|Raven|Elk|MudTurtle`). Every seeded board is verified before return to start below five direct damage, be solvable and require at least seven moves in its shortest plan. `InscryptionSliderView.cs` explains multi-stage planning; existing Hint shortest-remaining-move feedback, Check shortest-plan reporting, reset, undo, import/export, clipboard, skip and recovery behavior stay intact.
- **Independent UX tax (30 accessible metadata/help improvements, no bindings/handlers/names/layout/styles/tab order/persistence changed):** 1 totals tooltip; 2 status tooltip; 3 maxTime tooltip; 4 dateFeedback tooltip; 5 pageLabel tooltip; 6 headerScroll tooltip; 7 feedback tooltip; 8 copy help; 9 selectedSummary tooltip; 10 copyMatching tooltip; 11 moreMenu name/help/tooltip; 12 resetAdvanced name; 13 quick-range date button names; 14 clearDates name (all `FocusHistoryWindow.cs`); 15 previewTitle; 16 previewHelper; 17 previewGoal; 18 previewProse; 19 previewSource; 20 previewCode; 21 previewFooter; 22 notebookHeading; 23 copyPreviewStatus; 24 dependencySummary; 25 themeFontSummary; 26 tintSwatch; 27 compareCount; 28 compareStatus; 29 profileStatus; 30 simulatorSummary (all `WorkspacePreferencesWindow.cs`).

### Tests and docs

- `Tests/FocusTasks.Tests.csproj` links `NotebookSectionExport.cs`. `Tests/Program.cs` updates puzzle/pool/classification/theme/exit-template counts, adds IDs 709–717 diversity, names and group-cycle checks, two new theme family and 50 remediation assertions, export exact-output/filename/summary/stale tests, and seven-move planning slider seeded/defender/locked/fallback assertions. A temporary pure harness verified 256 seeded slider boards (all solvable, initial damage below goal, shortest 7–10 moves, defenders on all boards, 62 boards with locked blockers, 256 distinct boards from 256 seeds, fallback unused) and fallback shortest plan 8; a second pure harness verified section export output and filename checks. The regression project still has pre-existing compile errors unrelated to this pass and was not claimed as a passing run.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record the feature, independent feature `UX-SECTIONEXPORT-001`, raised remediation rule and updated counts. Ledger proposal totals remain 100 awaiting Windows, 0 partial, 0 unassessed; independent features are 54.

### Required ordinary taxes

- **Puzzle:** nine balanced families IDs 709–717 (Greatest common divisor of two numbers, Second and fifth letter swap, Keyboard-row shift decode, Relative seating left-right deduction, Vertical reflection overlap count, Nautical term definitions, Same-parity card pair count, Double-letter target choice, Alternating coin row minimum flips); stable IDs 718; selectable families 702; nine groups of 78; exit declarations 184 unique. Pools: all 26 static curated question banks expanded with new unique Q/A pairs (observed 19-bank counts `140/140/140/140/138/137/138/138/139/140/136/140/140/140/138/140/139/138/140`; suffix ID53 138; equalized IDs 63/68/73/78/83/88 = `140/140/137/138/132/134`); five-letter 163/163; visual symbols 146/146; broad words/clues 246/246; assignment people 142/141 and objects 142/142; game symbols/colors 140/137 each; contextual words 152/151 and clues 152/152; instrument terms 152/148 and uses 152/149; POS examples 143/142 with 142 distinct generated pairs; adjective degrees 142/137; tense 138/138; negative-prefix 142/142; subject 64/62 and name 64/64 pools; second assignment people/objects 64/64 each; syllable groups 88 each (264 words); study activities 62/62; all 38 pre-existing tuple/glossary arrays expanded by +2 entries (study strategies 44, study tools 44, research/archive glossary 54, writing glossary 52, editing glossary 34 and the rest). Classification 8,440 unique literals (58 expandable categories at 142; finite 50/50/52/52), with duplicates corrected (including gemstone `mali garnet`/`titanite` and mineral species `descloizite`/`autunite`). Certainty entries 98/98/100/100 (distinct 98/97/100/99; test mapping `(true,false)=>98`, `(true,true)=>97`, `(false,false)=>100`, default 99); parameter `a` through 131; route maximum 198.
- **Theme:** two new complete eight-appearance families: Kestrel paper atlas and Mirabelle quay folio (16 authored). Remediated fifty historical families with 350 explicit reviewed companions (seven per family): Aquamarine bookcloth dusk, Pistachio bookcloth dusk, Lemon rind bookcloth dusk, Verdigris velvet dusk, Goldenrod velvet dusk, Peach orchard slate dusk, Sea glass slate dusk, Olive grove slate dusk, Citron slate dusk, Honeycomb lacquer dusk, Copper leaf lacquer dusk, Hibiscus lacquer dusk, Mauve ribbon lacquer dusk, Cobalt ceramic lacquer dusk, Horizon lacquer dusk, Lagoon lacquer dusk, Mint sprig lacquer dusk, Moss lacquer dusk, Brasswork wool dusk, Salmon stone wool dusk, Iris petal wool dusk, Ultramarine wool dusk, Kingfisher wool dusk, Jade glaze wool dusk, Malachite wool dusk, Sage leaf wool dusk, Canary wool dusk, Pumice wool dusk, Archive wool dusk, Ambergris inkwash dusk, Paprika inkwash dusk, Carmine inkwash dusk, Heather inkwash dusk, Denim inkwash dusk, Turquoise inkwash dusk, Ochre inkwash dusk, Flint inkwash dusk, Wheatfield canvas dusk, Sunbaked tile canvas dusk, Lilac smoke canvas dusk, Aster canvas dusk, Tidal chart canvas dusk, Petrol glass canvas dusk, Spruce canvas dusk, Meadow canvas dusk, Frosted lemon meringue, Ice opal manuscript, Moonflower stationery, Black cherry terminal and Deep fjord observatory. Authored 2,648; families 1,405; total 11,240; each phase 2,810; each subdivision 1,405; reviewed 5,610; legacy 2,982; generated 8,592; unique explicit tuples 8,258; changed/new min contrast 4.840116830414654:1; full minimum 4.5028075307024835:1.
- **Independent UX:** 30 accessible metadata/help improvements across `FocusHistoryWindow.cs` (14) and `WorkspacePreferencesWindow.cs` (16) as listed above.

## Notebook heading extraction, planning slider revamp and ordinary taxes (previous)

This pass follows `6eba12ede86add610b8f9979877ef5cc55350645` on `review/native-titlebar-compatibility`. It adds source-only independent feature `UX-NOTEBOOKEXTRACT-001`: non-destructive notebook heading section extraction and a revamp of generated cabinet slider practice boards into harder multi-move planning puzzles that stay fair and solvable. It also pays one complete ordinary tax set across puzzle families and pools, themes and accessible metadata/help improvements. No Windows WPF runtime was available, so UI interaction and the regression executable remain owner-run. No newer Raven Windows Release build output file was present in the workspace. The strict release build check `docs/tools/build-check` passes with `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`.

### Implementation summary

- **Notebook heading section extraction:** `NotebookSectionExtract.cs` adds `NotebookSection` and pure `NotebookSectionExtract` (`Sections`, `BelongsTo`, `CreatePage`, `DefaultTitle`, `TitleExists`, `Summary`, `SelectedLabel`). Section extraction recognizes ATX headings levels 1–6 with optional closing hashes, ignores headings inside backtick or tilde fenced code blocks, includes nested content until the next same-or-higher heading and preserves exact source characters and CRLF/LF line endings. `BelongsTo` rejects stale or edited sections; `CreatePage` allocates a fresh non-colliding Guid and trimmed title without changing the source page. `MainWindow.NotebookExtract.cs` adds `ShowNotebookHeadingExtract` with a heading picker, exact count and range summary, auto-following editable title, duplicate-title hint, read-only Markdown preview, Copy preview, Create extracted page, Close/Escape, live feedback and guards for closing, session, task, page-list, active-page and source-text changes. The new page is appended, selected, synchronized and checkpointed; original pages, bookmarks and revisions stay unchanged. `MainWindow.CommandCenter.cs` adds the Notes command and `MainWindow.NotebookWorkspace.cs` adds both notebook page-menu routes.
- **Planning slider revamp:** `InscryptionSliderBoard.Practice(Random)` now builds fair planning boards with zero-attack reserve decoys in the attack row, hidden offensive cards in reserve, optional locked or unlocked enemy defenders, temporary empty space and a deterministic double-swap fallback board. `FindSolution(out int moves)` widens the existing BFS to report the shortest plan length; every seeded practice board is verified before return to start below five direct damage, be solvable and require at least five moves in its shortest plan. `InscryptionSliderView.cs` explains multi-move planning, updates generated-board labeling, makes Hint name a lane with the shortest remaining move count without revealing the solution and makes Check report shortest-plan length on solved boards; existing reset, undo, import/export, clipboard, skip and recovery behavior is unchanged. Imported/user layouts and the local combat model are unchanged.
- **Independent UX tax (32 accessible metadata/help improvements, no bindings/handlers/names/layout/styles/tab order/persistence changed):** In `FocusProgressWindow.cs` (25 controls): duplicates, summary, apply, restoreTemplate, unit, target, completed, barLabel, workloadPreview, next, draftSummary, clearNotes, export, breakSummary, optional break suggestion checkbox, suggestionSummary, savePreset, clearPreset, restoreHandoff, copyHandoff, useNext, saveHandoff, deleteHandoff, intention and definition now have explicit accessible names/help text and/or tooltips that state draft-only scope and that breaks, leaving, history and saved data are unaffected. In `ApplicationCatalogWindow.cs` (7 controls): feedback, cancel, headerScroll, list, filterMenu, shortlistMenu and copyMenu now state view-only scope and that catalogue actions never launch applications or change saved tasks.

### Tests and docs

- `Tests/FocusTasks.Tests.csproj` links `NotebookSectionExtract.cs`. `Tests/Program.cs` updates puzzle/pool/classification/theme/exit-template counts, add IDs 700–708 diversity, names and group-cycle checks, two new theme family and twelve remediation assertions, heading extraction/exact-source/create/stale-section/title tests and planning-slider seeded minimum-move/fallback tests. A temporary pure harness compiled the slider board separately and checked 256 seeded boards (all solvable, initial damage below goal, shortest plans 5–12 moves, 64 distinct boards across 64 seeds, fallback unused). The regression project still has pre-existing compile errors unrelated to this pass and was not claimed as a passing run.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record the feature, independent feature `UX-NOTEBOOKEXTRACT-001` and updated counts. Ledger proposal totals remain 100 awaiting Windows, 0 partial, 0 unassessed; independent features are 53.

### Required ordinary taxes

- **Puzzle:** nine balanced families IDs 700–708 (Median of five distinct numbers, Reverse consonants of five-letter word, Alternating-key Caesar decode, Three-person elimination deduction, Direction changes in route, Literary device definitions, Card pairs sharing a suit, Alphabetical-order word choice, Head-grouping adjacent swaps); stable IDs 709; selectable families 693; nine groups of 77; exit declarations 182 unique. Pools: all 26 curated banks expanded by +2 (raw 138 each; observed 19-bank counts `138/138/138/138/136/135/137/135/137/138/134/138/138/138/136/138/136/136/138`; suffix ID53 136; equalized IDs 63/68/73/78/83/88 = `138/138/135/136/134/132`); five-letter 161; visual symbols 144; broad words/clues 244/244; contextual words 150 entries/149 unique and clues 150/150; instrument terms 150 entries/146 unique and uses 150 entries/147 unique; POS examples 141 entries/140 unique with 140 distinct generated pairs; adjective degrees 138 entries/135 unique; tense 134/134; negative-prefix 140/140; assignment people 140/139 and objects 140/140; game symbols/colors 138/135 each; second assignment people/objects case-sensitive 62/62 each; objective/name pools 62/60 and 62/62; syllable groups 86 each (258 words); study activities 60/60; study strategies 42/42; study tools 42/42; research/archive glossary 52/52; writing glossary 50/50; editing glossary 32/32. Classification 8,324 unique literals (58 groups at 140; finite 50/50/52/52), with pre-existing duplicate `Norwegian Forest cat` corrected to `Chantilly-Tiffany cat`. Certainty entries 96/96/98/98 (distinct 96/95/98/97; test mapping `(true,false)=>96`, `(true,true)=>95`, `(false,false)=>98`, default 97); parameter `a` through 129; route maximum 196.
- **Theme:** two new complete eight-appearance families: Hazelnut quay ledger and Juniper mist portfolio (16 authored). Remediated twelve historical families: Rainwater bookcloth dusk, Apricot kiln velvet dusk, Raspberry cordial velvet dusk, Fern frond bookcloth dusk, Sandstone bookcloth dusk, Bookcloth velvet dusk, Indigo glaze velvet dusk, Lichen velvet dusk, Marigold slate dusk, Glacier slate dusk, Rosewood wool dusk and Limestone slate dusk. Authored 2,632; families 1,403; total 11,224; each phase 2,806; each subdivision 1,403; reviewed 5,260; legacy 3,332; generated 8,592; unique explicit tuples 7,892; changed/new min contrast 4.621202606197253:1; full minimum 4.5028075307024835:1.
- **Independent UX:** 32 accessible metadata/help improvements across `FocusProgressWindow.cs` (25 controls) and `ApplicationCatalogWindow.cs` (7 controls) as listed above.

## Study-compose usability pass (previous) · notebook merging, puzzle practice recap and ordinary taxes

This pass follows `38c3f83e24de8ac75bc3a2d6c396ab86c66a9a54` on `review/native-titlebar-compatibility`. It adds two source-only independent usability features under `UX-STUDYCOMPOSE-001`: non-destructive notebook page merging and a memory-only puzzle practice recap. It also pays one complete ordinary tax set across puzzle families and pools, themes and accessible metadata/help improvements. No Windows WPF runtime was available, so UI interaction and the regression executable remain owner-run. No newer Raven Windows Release build output file was present in the workspace. The strict release build check `docs/tools/build-check` passes with `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`.

### Implementation summary

- **Merge notebook pages:** `NotebookPageMerge.cs` adds pure validated `NotebookMergeRequest` and `NotebookPageMerge` (`Valid`, `Build`, `CreatePage`, `TitleExists`, `CountLabel`). `Build` preserves every source page text verbatim, optionally adds a sanitized level-two source-title heading before each block and joins blocks with `\n\n` or a horizontal rule separator; `CreatePage` allocates a fresh non-colliding Guid and trimmed title without changing source pages. `MainWindow.NotebookMerge.cs` adds `ShowNotebookMerge` with ordered source checkboxes, editable new title, duplicate-title hint, optional headings/rules, live read-only exact preview, source count summary, Copy preview, Create merged page, Close/Escape, live feedback and session/task/page-change guards. It appends one new page, selects it, synchronizes the notebook and saves the checkpoint; it never overwrites or deletes pages, bookmarks or revisions. `MainWindow.CommandCenter.cs` adds the Notes command and `MainWindow.NotebookWorkspace.cs` adds both notebook page-menu routes.
- **Puzzle practice recap:** `PuzzlePracticeRecap.cs` adds pure `PuzzlePracticeOutcome`, `PuzzlePracticeAttempt`, `PuzzlePracticeSummary` and `PuzzlePracticeRecap` (`ValidAll`, `Summarize`, `Format`, `CopyText`, `OutcomeLabel`). `FocusExitPuzzle.cs` adds optional memory-only practice recording and a Practice recap footer action only in practice mode; it records solved, solution-revealed and skipped outcomes with attempts and hint state, without changing skip/reveal behavior or non-practice exits. `PuzzleStudioWindow.cs` keeps the recap list in the practice window only, opens a read-only recap dialog with summary, item list, detail, Copy recap and Close/Escape, and clears it when the practice window closes. Nothing is written to task, history or recovery files; cabinet slider boards are not recorded. Practice remains independent of sessions, restrictions and exit verification.
- **Independent UX tax (26 accessible metadata/help improvements, no bindings/handlers/names/layout/styles/tab order/persistence changed):** 1 history max-time filter explains elapsed time is not activity and records stay unchanged; 2 Copy selected session details explicit name; 3 Reset all filters and sorting explicit name; 4 Clear search text distinguished from full reset; 5 Copy current view summary explicit name; 6 Copy matching-record summary lines without changing history; 7 post-break return-card setting scope and no auto-open; 8 next-action/checklist visibility without changing checklist data; 9 toolbar helper-text visibility without affecting shortcuts or restrictions; 10 elapsed-time display without starting/stopping timers; 11 icon visibility while labels/targets remain; 12 quick-thought-capture visibility and explicit parking behavior; 13 progress-strip visibility without changing progress or exit; 14 extended foreground shortcut filtering for next session and preserved recovery; 15 best-effort Start-menu masking for next session and preserved modifier/recovery; 16 next-session browser developer-tools restriction boundaries; 17 optional local-only persistent history consent and per-session opt-out; 18 restore saved typography explicit name; 19 copy effective five-role fonts without changing settings; 20 comparison filter is view-only until selected rows are restored; 21 restore selected comparison rows to saved values in draft only; 22 restore selected comparison rows to defaults in draft only; 23 copy differing rows as Markdown without changing settings; 24 selected focus-profile description and presentation-only scope; 25 apply only preset presentation values to draft; 26 undo last profile application in draft.

### Tests and docs

- `Tests/FocusTasks.Tests.csproj` links `NotebookPageMerge.cs` and `PuzzlePracticeRecap.cs`. `Tests/Program.cs` updates all puzzle/pool/classification/certainty/theme counts and exit-template count 180; adds IDs 691–699 names/group-cycle checks, two new theme family and twelve remediation assertions, notebook-merge validation/exact-source/create tests and practice-recap validation/summary/format/copy tests. The regression project still has pre-existing compile errors unrelated to this pass and was not claimed as a passing run.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record the two features, independent feature `UX-STUDYCOMPOSE-001` and updated counts. Ledger proposal totals remain 100 awaiting Windows, 0 partial, 0 unassessed; independent features are 52.

### Required ordinary taxes

- **Puzzle:** nine balanced families IDs 691–699 (Sum of multiples in a range, Middle-three letter reversal, Telephone keypad code, Three-way assignment deduction, Cells at exact grid distance, Music term definitions, Card pairs summing to thirteen, Single repeated-letter word choice, Longest identical coin run); stable IDs 700; selectable families 684; nine groups of 76. Pools: all 26 curated banks expanded by +2 (raw 136 each; observed 19-bank counts `136/136/136/136/134/133/135/134/135/136/132/136/136/136/134/136/134/134/136`; suffix 134; equalized `136/136/133/134/132/130`); five-letter 159; visual symbols 142; broad definitions 242 each; contextual/instrument 148 each; negative-prefix 138; POS 137 entries/136 distinct; adjective degrees 136 entries/131 unique; syllables 84 groups each (252 words); tense 132; study activities 58; declarations 180; editing glossary 30; study-strategy terms 40 entries/38 unique; study-tool terms 40 entries/39 unique; research/archive glossary 50; study/writing glossary 48; assignment people/objects 138 each; game symbols/colors 136 each; objective/name pools 60 each; second assignment 60 each. Classification 8,208 unique literals (58 groups at 138; finite 50/50/52/52); certainty entries 94/94/96/96 (distinct 94/93/96/95); parameter `a` through 127; route maximum 194.
- **Theme:** two new complete eight-appearance families: Sycamore abacus folio and Cardamom sea glass (16 authored). Remediated twelve historical families with seven reviewed companions each (84): Ambergris enamel dawn, Turquoise enamel dawn, Ochre enamel dawn, Wheatfield frost dawn, Sunbaked tile frost dawn, Lilac smoke frost dawn, Petrol glass frost dawn, Meadow frost dawn, Pollen frost dawn, Pebble frost dawn, Terracotta bookcloth dusk and Orchid glass bookcloth dusk. Authored 2,616; families 1,401; total 11,208; each phase 2,802; each subdivision 1,401; reviewed 5,176; legacy 3,416; generated 8,592; unique tuples 7,792; changed/new min contrast 4.509856508291682:1; full minimum 4.5028075307024835:1.
- **Independent UX:** 26 accessible metadata/help improvements across `FocusHistoryWindow.cs` and `WorkspacePreferencesWindow.cs` as numbered above.

## Workspace review roadmap pass · proposals 051 and 066

This pass follows `d686a8a452425d30ca96c2ea980321777e8909ac` on `review/native-titlebar-compatibility`. It implements proposal 051 (Workspace snapshots) and proposal 066 (Side-by-side document comparison) as awaiting Windows validation, plus independent feature `UX-WORKSPACEREVIEW-001`. It pays one complete ordinary tax set across puzzle families and pools, themes and accessible metadata/help improvements. No Windows WPF runtime was available, so UI interaction and the regression executable remain owner-run. No newer Raven Windows Release build output file was present in the workspace. The strict release build check `docs/tools/build-check` passes with `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`.

### Implementation summary

- **Workspace snapshots (051):** `WorkspaceSnapshots.cs` adds pure validated `WorkspaceSnapshotTab`, `WorkspaceSnapshot`, `WorkspaceSnapshotSelection` and `WorkspaceSnapshots` (`Valid`, `Capture` configured-only, `Upsert`, `Remove`, `Same`, `Preview`, `MatchCount`). Snapshots hold only configured tab metadata (name, exact target, pin/visibility, group, display name, width) and panel/presentation fields, with finite bounds and capped counts; they store no native handles, process IDs or temporary views. `WorkspaceSnapshotsStore.cs` adds task-local `workspace-snapshots-v1` load without creating files and save with validation, `.bak` backup and stale-snapshot rejection; `LocalDataSafety.cs` adds it to `TaskFileKinds`. `MainWindow.WorkspaceSnapshots.cs` adds `ShowWorkspaceSnapshots` with name entry, Save/Delete/Restore/Close, preview, selective tabs/panel/presentation checkboxes and confirmation; restore re-checks session, task and closing state, applies only checked sections, skips unavailable tabs honestly and never opens, activates, launches or captures resources. `MainWindow.CommandCenter.cs` adds the Appearance route.
- **Side-by-side document comparison (066):** `DocumentComparison.cs` adds pure immutable `DocumentComparisonSide`, `DocumentComparisonRow`, `DocumentComparisonResult`, line/word mode and `Compare` using `NotebookDifference`, logical line splitting, paired changed rows, addition/removal markers, changed-word annotations on both sides and copyable text. `MainWindow.DocumentComparison.cs` adds `ShowDocumentComparison` with left/right notebook page selectors, explicit local text file pickers, Line diff/Word diff mode, read-only side-by-side GridView rows, summary, Copy and Close. Both sides are labeled read-only and the dialog states the edit target is none; nothing writes back, and missing/cancelled files or a single-page task show honest guidance. `MainWindow.CommandCenter.cs` adds the Notes route and `MainWindow.NotebookWorkspace.cs` adds the page menu route.
- **Independent UX tax (24 accessible metadata/help improvements, no bindings/handlers/names/layout/styles/tab order changed):** 1 checkpoint scope and self-reported progress intro; 2 checkpoint inputs name/help for unit, target, completed, check-in intervals and related draft fields; 3 optional workload adjustment heading; 4 workload adjustment rules and non-achievement boundary; 5 workload copy-status feedback; 6 checklist draft editing guidance; 7 draft checklist summary and self-reported boundary; 8 draft step Move up and Move down help; 9 checklist reset/removal rules; 10 reusable checklist template guide; 11 template preview/apply feedback live region; 12 Browse/preview templates and Save reusable template buttons; 13 parking-lot action feedback; 14 Clear parking-lot draft and Export parking-lot draft help; 15 reusable goal/reminder defaults preview and status; 16 Save/Remove reusable defaults buttons; 17 resume-note scope, draft, feedback and draft-state metadata; 18 Copy next action, Save resume note locally and Delete saved resume note buttons; 19 intention/stopping-point scope guide (session versus task retention); 20 intention and definition-of-done field names/help; 21 neutral plan example; 22 minimum-viable-progress summary name/help/live region; 23 plan copy and validation/save feedback metadata; 24 history list, reset-filters button, advanced-filters expander and section controls, summary/filter region and More actions menu help/tooltip.

### Tests and docs

- `Tests/FocusTasks.Tests.csproj` links `DocumentComparison.cs`, `WorkspaceSnapshots.cs` and `WorkspaceSnapshotsStore.cs`. `Tests/Program.cs` updates curated pool/suffix/equalized/five-letter/visual/classification/POS/instrument/context/adjective/prefix/tense/certainty and puzzle-catalogue counts; adds IDs 682–690 names/group-cycle checks, two new theme families and twelve remediation assertions, workspace-snapshot pure/store tests (validation, capture, upsert/remove, selective preview, match count, no-write reads, round trip, `.bak`, stale rejection, allowlist and no handles/process IDs), and document-comparison line/word/immutable tests. The regression project still has pre-existing compile errors unrelated to this pass and was not claimed as a passing run.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record proposals 051/066 as awaiting Windows validation, independent feature `UX-WORKSPACEREVIEW-001` and updated counts. Ledger totals are 100 awaiting Windows, 0 partial, 0 unassessed and 51 independent features.

### Required ordinary taxes

- **Puzzle:** nine balanced families IDs 682–690 (Alternating-position sequence total, Next-vowel word encoding, Double-position Caesar decode, Disjunctive elimination inference, Grid cells crossed by diagonal, Textile term definitions, Red even-rank count in hand, Adjacent letter pair word choice, Adjacent coin face change count); stable IDs 691; selectable families 675; nine groups of 75. Pools: all 26 curated banks expanded by +2 (raw 134 each; observed 19-bank counts `134/134/134/134/132/131/133/132/133/134/130/134/134/134/132/134/132/132/134`; suffix 132; equalized `134/134/131/132/130/128`); five-letter 157; visual symbols 140; broad definitions 240 each; contextual/instrument 146 each; negative-prefix 136; POS 137 entries/136 distinct; adjective degrees 134 entries/129 unique; syllables 82 groups each (246 words); tense 130; study activities 56; declarations 178; editing glossary 28; study-method terms 38; research/archive glossary 48; study/writing glossary 46; assignment people/objects 136 each; game symbols/colors 134 each; objective/name pools 58 each; second assignment 58 each. Classification 8,092 unique literals (58 groups at 136; finite 50/50/52/52); certainty entries 92/92/94/94 (distinct 92/91/94/93); parameter `a` through 125; route maximum 192.
- **Theme:** two new complete eight-appearance families: Quince lantern index and Cobalt meadow dossier (16 authored). Remediated twelve historical families with seven reviewed companions each (84): Saffron plaster dawn, Sapphire enamel dawn, Chartreuse enamel dawn, Flint enamel dawn, Mulberry frost dawn, Index card bookcloth dusk, Tea chest velvet dusk, Blue porcelain velvet dusk, Juniper velvet dusk, Travertine velvet dusk, Wisteria velvet dusk and Graphite slate dusk. Authored 2,600; families 1,399; total 11,192; each phase 2,798; each subdivision 1,399; reviewed 5,092; legacy 3,500; generated 8,592; unique tuples 7,692; changed/new min contrast 4.648733400740138:1; full minimum 4.5028075307024835:1.
- **Independent UX:** 24 accessible metadata/help improvements across `FocusProgressWindow.cs` and `FocusHistoryWindow.cs` as numbered above.

## Optional guidance roadmap pass · proposals 040, 042 and 052

This pass follows `a7cfc7229e16ac37620e65e681d505ca653d0699` on `review/native-titlebar-compatibility`. It implements proposal 040 (Break activity suggestions), proposal 042 (Intentional tool switching) and proposal 052 (Replayable onboarding) as awaiting Windows validation, plus independent feature `UX-OPTIONALGUIDANCE-001`. It pays one complete ordinary tax set across puzzles, pools, themes and accessible XAML metadata. No Windows WPF runtime was available, so UI interaction and the regression executable remain owner-run. No newer Raven Windows Release build output file was present in the workspace. The strict release build check `docs/tools/build-check` passes with `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`.

### Implementation summary

- **Break activity suggestions (040):** `BreakSuggestions.cs` defines five built-in optional, non-medical ideas (Water, Movement, Eye rest, Slow breath, Stretch), validated enable/hidden/custom preferences, deterministic rotation and summaries. `BreakSuggestionsStore.cs` loads task-local `break-suggestions-v1` without creating files and saves only on explicit Save with validation, `.bak` backup and stale-snapshot rejection; `LocalDataSafety.cs` adds it to `TaskFileKinds`. `MainWindow.xaml` adds a nonmodal live-region suggestion line plus Dismiss suggestion and Hide suggestions buttons to the due-break reminder row; `MainWindow.OptionalGuidance.cs` and `MainWindow.FocusReminders.cs` rotate suggestions only when a break cue is newly due, keep dismissal for the current reminder only, keep session hide unsaved, and never couple suggestions to timers, leaving, recovery, history or health inference. `FocusProgressWindow.cs` adds the enable checkbox, per-built-in Hide boxes and optional Custom suggestion field in Breaks & history with draft-only restore and explicit Save validation.
- **Intentional tool switching (042):** `ToolPurpose.cs` validates short one-line labels up to 80 characters, rejects duplicate/malformed targets and combines labels with tooltip/preview text only. `ToolPurposeStore.cs` loads task-local `tool-purposes-v1` without creating files and saves with validation, `.bak` backup and stale-snapshot rejection; `LocalDataSafety.cs` adds it to `TaskFileKinds`. `MainWindow.OptionalGuidance.cs` adds a Set/Change/Clear purpose label dialog with explicit Save/Clear/Cancel and no automatic focus change; `MainWindow.xaml.cs` adds resource context-menu routes, applies validated labels to configured tool tooltips and HelpText and adds Purpose lines to Task home resource previews. Resource names, targets, toolbar order, CSV schema, click handlers, retained-tab lifecycle and selection are unchanged; there is no new gate or foreground enforcement.
- **Replayable onboarding (052):** `WorkspaceGuidance.cs` defines six ordered walkthrough steps tied to real controls (Configuration, resource strip, Focus tools/Break, notebook/Command center, Find actions, Emergency exit) with guidance, keyboard equivalents, explicit safety boundaries, local copy text and a non-mutating summary. `MainWindow.Guidance.cs` adds `ShowWorkspaceTour` with step list/detail, Show control, Copy walkthrough, Skip tour and Close/Escape; `FocusOnboardingTarget` only calls BringIntoView/Focus and announces that nothing was activated. `MainWindow.xaml` adds Configuration → Application → Feature walkthroughs and `MainWindow.CommandCenter.cs` adds the Help route. No mandatory tour exists, and viewing guidance changes no preference, task or session state.
- **Accessible XAML metadata tax (21 improvements, no binding/handler/name/layout/style/tab-order changes):** 1 `Apps.xaml` Expander names Executable identity; 2–5 Native embedding, Graphics capture (preview), Desktop compatibility and Virtual embedding (experimental) options explain their scope; 6 Presentation text explains the presentation modes; 7 `Browser.xaml` Website settings menu explains available per-tab actions; 8 Page menu explains tab-local page actions; 9 Read aloud menu explains explicit local speech; 10 Copy URL explains clipboard copy only; 11 `Choose A Task.xaml` heading names task selection; 12 search/preview text explains selection and review without starting; 13–16 All tasks, With web tools, With desktop tools and No configured tools explain filter scope; 17–18 Configured order and Name A–Z explain display order only; 19 TASK PREVIEW heading; 20 Instructions heading; 21 Configured tools heading explain the read-only review surface.

### Tests and docs

- `Tests/FocusTasks.Tests.csproj` links `BreakSuggestions.cs`, `BreakSuggestionsStore.cs`, `ToolPurpose.cs`, `ToolPurposeStore.cs` and the previously missing `InscryptionSliderPresentation.cs`. `Tests/Program.cs` updates curated pool, suffix, equalized vocabulary, five-letter/visual, classification, POS, instrument/context, adjective, prefix, tense, certainty, theme and palette counts; adds IDs 673–681 names/diversity/group-cycle checks, two new theme family and twelve remediation assertions, optional guidance pure/store tests including no-write reads, round trip, `.bak` backup, stale rejection and explicit allowlist checks. The regression project still has pre-existing compile errors unrelated to this pass and was not claimed as a passing run.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record proposals 040/042/052 as awaiting Windows validation, independent feature `UX-OPTIONALGUIDANCE-001` and updated counts. Ledger totals are 98 awaiting Windows, 0 partial, 2 unassessed (051 and 066) and 50 independent features.

### Required ordinary taxes

- **Puzzle:** nine balanced families IDs 673–681 (Product of consecutive odd numbers, Insert middle letter into word, Reversed paired Caesar decode, Conjunction denial inference, Four-way grid reflection, Astronomy term definitions, Queen and king honor count, Outer and inner letter extraction, Grid shortest route count); stable IDs 682; selectable families 666; nine groups of 74. Pools: `132/132/132/132/130/129/131/130/131/132/128/132/132/132/130/132/130`; suffix 130; ID47 130; ID94 132; equalized `132/132/129/130/128/126`; five-letter 155; visual symbols 138; broad definitions 238 each (236 observed pairs); contextual/instrument 144 each; negative-prefix 134; POS 135 entries/134 distinct; adjective degrees 132 entries/132 unique; syllables 80 groups each (240 words); tense 130; study activities 54; declarations 176; editing glossary 26; study-method terms 36; research/archive glossaries +2 each; assignment people/objects 134 each; game symbols/colors 132 each; subject/name pools 56 each; second assignment people/objects 56 each. Classification 7,976 unique literals (58 groups at 134; finite 50/50/52/52); certainty entries 90/90/92/92 (distinct 90/89/92/default 91); parameter `a` through 123; route maximum 190.
- **Theme:** two new complete eight-appearance families: Linden sailcloth atelier and Harbor walnut folio (16 authored). Remediated twelve historical families with seven reviewed companions each (84): Bluebell bookcloth dusk, Carmine enamel dawn, Clay tablet plaster dawn, Cobalt ceramic plaster dawn, Heather enamel dawn, Horizon plaster dawn, Lagoon plaster dawn, Mauve ribbon plaster dawn, Mint sprig plaster dawn, Moss plaster dawn, Paprika enamel dawn and Tracing vellum plaster dawn. Authored 2,584; families 1,397; total 11,176; each phase 2,794; each subdivision 1,397; reviewed 5,008; legacy 3,584; generated 8,592; unique tuples 7,592; changed/new min contrast 4.655873567720262:1; full minimum 4.5028075307024835:1.
- **Independent UX:** 21 accessible metadata improvements across `Apps.xaml`, `Browser.xaml` and `Choose A Task.xaml` as numbered above.

## Puzzle studio roadmap pass · proposals 056, 058, 059, 098, 099 and 100 (previous)

This pass follows `c8ebaa9465642f76ebeb17b674b97f6d05dbeb56` on `review/native-titlebar-compatibility`. It implements the six previously unassessed puzzle proposals as awaiting Windows validation and pays one complete ordinary tax set across puzzles, pools, themes and independent accessible XAML metadata. No Windows WPF runtime was available, so UI interaction and the full regression executable remain owner-run. No newer Raven Windows Release build output file was present in the workspace. The strict release build check `docs/tools/build-check` passes with `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`.

### Implementation summary

- `PuzzleStudio.cs` adds pure logic for the six studio sections: `PuzzleCatalogue` builds only actual selectable families, reports categories/baseline difficulty/variant counts/parameters, filters by query/category/difficulty and produces deterministic examples; `PuzzleDifficultyCalibration` replays version-1 draws, evaluates Gentle/Advanced from three deterministic candidates while keeping Standard identical to the unmodified default draw, validates preferences and computes baseline fallback; `PuzzleSeedCodec` formats/parses/validates/replays `LDF-1-family-seed-difficulty` codes and describes reproducibility boundaries; `PuzzleRulebook` builds searchable live examples, family rules, keyboard help, sigil coverage and 4x4 accessible text boards; `PuzzleSandbox` runs five reviewed local fixtures with expected/actual and counterexample results; and `PuzzleBossEncounter` runs three optional turns with three previewed plans each, difficulty targets 8/12/16 and immediate skip.
- `PuzzleStudioWindow.cs` adds the standalone six-tab window (Collection, Seed challenge, Boss encounter, Rulebook, Fixtures, Calibration), independent practice window using existing puzzle/cabinet views in practice mode, search/filter controls, copy/replay, previewed boss plans, rulebook/sigil reference, fixture step-through and draft-only calibration Save/Cancel. `PuzzleStudioStore.cs` adds task-local `puzzle-calibration-v1` load/save with validation, `.bak` backup and stale-snapshot rejection; `MainWindow.PuzzleStudio.cs` loads/saves against the active task and opens the studio; `MainWindow.CommandCenter.cs` adds six Study/Help routes. `LocalDataSafety.cs` adds `puzzle-calibration-v1` to `TaskFileKinds`. `FocusExitPuzzle.cs` and `InscryptionSliderView.cs` add optional `practiceMode` that replaces exit-session actions with next practice/close while leaving normal exit behavior unchanged and add a collection/rulebook link.
- **Preserved behavior and UX:** no session, progress, constraints, browser/native launch, network or recovery behavior changed. The studio is optional and closes freely. The boss encounter is a short local previewed model, not full turns or game parity. The 20 independent accessible metadata improvements are: 1 `Choose A Task.xaml` ConfigurationGrid names the task-selection/preview layout and clarifies width changes never start a session or alter tasks; `Browser.xaml`: 2 Website settings menu explains available per-tab actions and no change on open; 3 Advertising controls menu separates voluntary ad blocking from focus restrictions and extensions; 4 trusted uBlock Origin/Lite item explains explicit extension management and no automatic install; 5 Page controls menu explains tab-local page actions; 6 Copy page address explains clipboard copy only; 7 Copy page title and address explains combined citation/note copy; 8 Cite website page (MLA 9) explains opening a reviewed metadata draft; 9 Quote selection to notebook explains explicit preview/append of selected webpage text; 10 Add selection to vocabulary explains explicit preview/capture; 11 Page information explains local information without navigation or edits; 12 Duplicate page in new tab explains a separate temporary tab within the retained limit; 13 Local webpage speech menu explains explicit local Windows speech without editable fields or cloud upload; 14 ZoomLessButton explains bounded website zoom change only; 15 ZoomValueButton explains returning only this tab to 100%; 16 ZoomMoreButton explains bounded website zoom change only; `MainWindow.xaml`: 17 EmojiPickerButton explains local search/copy without inserting into another application; 18 WorkspaceZoomOutButton explains bounded workspace zoom only; 19 WorkspaceZoomResetButton explains reset without ending a session or changing task settings; 20 WorkspaceZoomInButton explains bounded workspace zoom without changing notebook font size. No bindings, handlers, `x:Name` values, layout, styles or tab order changed.

### Tests and docs

- `Tests/FocusTasks.Tests.csproj` links `PuzzleStudio.cs` and `PuzzleStudioStore.cs`. `Tests/Program.cs` updates curated pool, suffix, equalized vocabulary, classification, POS, instrument/context, adjective, prefix, tense, certainty, theme and palette counts; adds IDs 664–672 diversity/name/group-cycle checks, two new theme families plus twelve remediation assertions, puzzle-catalogue/calibration/seed-codec/rulebook/sandbox/boss tests, `puzzle-calibration-v1` allowlist and store round-trip/backup/stale-rejection tests.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record proposals 056/058/059/098/099/100 as awaiting Windows validation, independent feature UX-PUZZLESTUDIO-001 and updated tax counts. Ledger totals are 95 awaiting Windows, 5 unassessed, no partial and 49 independent features.
- The final strict build check runs after all taxes and docs, before commit and push. The source check is not Windows runtime evidence; Raven's latest Windows Release output if any must still be reviewed.

### Required ordinary taxes

- **Puzzle:** nine balanced families IDs 664–672 (Sum of consecutive squares, Move first letter after second, Position-weighted Caesar decode, Biconditional false-premise deduction, Double-axis grid reflection, Weather term definitions, High honor count in five cards, Initial final and inner letter deduction, Two-dice exact sum outcome count); stable IDs 673; selectable families 657; nine groups of 73. Pools: `130/130/130/130/128/127/129/128/129/130/126/130/130/130/128/130/128/128/130`; suffix 128; equalized `130/130/127/128/126/124`; five-letter 153; visual symbols 136; broad 236 each; contextual/instrument 142 each; negative-prefix 132; POS 133 entries/132 distinct; adjective degrees 130 entries/125 unique; syllables 78 groups each (234 words); tense 128; study activities 52; declarations 174; editing glossary 24; classification 7,860 (58 at 132; finite 50/50/52/52); certainty entries 88/88/90/90 (distinct 88/87/90/89); parameter `a` through 121; route maximum 188; 58 fixed practice cards.
- **Theme:** two new families Cinnamon quay almanac and Saffron ferry dossier (16 authored); twelve remediated historical families each with seven reviewed companions (84): Copper leaf plaster dawn, Hibiscus plaster dawn, Sage leaf paper dawn, Blueprint enamel dawn, Sundial bookcloth dusk, Canary paper dawn, Pumice paper dawn, Denim enamel dawn, Cedar leaf enamel dawn, Tidal chart frost dawn, Spruce frost dawn and Rose petal bookcloth dusk. Authored 2,568; families 1,395; total 11,160; each phase 2,790; each subdivision 1,395; reviewed 4,924; legacy 3,668; generated 8,592; unique tuples 7,492; changed/new min contrast 4.515323204124762:1; full minimum 4.5028075307024835:1.
- **Independent UX (20 accessible metadata improvements):** `Choose A Task.xaml` 1; `Browser.xaml` 15; `MainWindow.xaml` 4, numbered above and in `UX-PUZZLESTUDIO-001`.

## Compile-repair ordinary-tax pass and strict build checker · follow-up to 14b5588

This pass fixes all 159 errors and 105 warnings from Raven's Windows Release build of `14b5588`. The compile repair carries no roadmap work, so this commit pays one complete ordinary tax set. The real .NET 10 compiler now passes with 0 errors and 0 warnings. No Windows WPF runtime was available, so Windows interaction and runtime regression execution remain owner-run.

### Build repair and strict checker

- **Checker:** `docs/tools/build-check` runs `dotnet build 'Lockdown and Focus.csproj' -c Release -p:EnableWindowsTargeting=true --no-incremental -warnaserror` and prints diagnostics plus the warning/error summary. It rejects any compiler diagnostic and exits 2 if no SDK is found. Output: `0 Warning(s)`, `0 Error(s)`, `BUILD CHECK PASSED: 0 errors, 0 warnings`. Run it at the end of every pass and fix before the final push.
- **Errors fixed:** `DocumentExport.cs` (captured `out` parameter in lambda CS1628; char constant comparisons CS0266); `ExecutablePickerWindow.cs`, `LocalDataSafetyWindow.cs`, `MainWindow.ProgressDetails.cs`, `MainWindow.WritingExport.cs`, `WorkspaceDiagnosticsWindow.cs` and `WorkspacePreferencesWindow.cs` (unassigned captured locals CS0165, including `_dummyPrimitive` CS0170); `LocalDataSafety.cs` (qualified `IsKnownTaskTarget`/`TaskTargetMatches` CS0103); `ReadingDeskWindow.cs` (`SelectedBookmark` returns `ReadingDeskBookmark?` CS0029/CS1061/CS1503); `RetainedNoteSearch.cs` (added `using System.IO;`, two-argument `CheckpointRead` CS0246/CS0103/CS1729); `TaskLibrary.cs` (`ValidTaskRoundTrip` internal CS0122); `WorkspaceCommandToolbarWindow.cs` (added `using System.IO;` CS0103); `WorkspaceDiagnostics.cs` (explicit char comparisons CS9135); `WorkspacePreferencesWindow.cs` (added `using System.Windows.Automation;` CS0103).
- **Warnings fixed:** all remaining CS8602 dereference and CS8604 null-argument warnings in `ExecutablePickerWindow.cs`, `LocalDataSafetyWindow.cs`, `MainWindow.WritingExport.cs` and `WorkspacePreferencesWindow.cs`, by ensuring every captured control is definitely assigned before local functions and handlers can run; removed unused `choosing` in `MainWindow.WritingExport.cs` (CS0219). No behavior, bindings or persistence logic changed.

### Required ordinary taxes

- **Puzzle:** nine balanced families appended (IDs 655–663), one per category: Average of three consecutive integers, Replace first and last letters, Atbash with offset shift, Contrapositive validity check, Rotate grid ninety degrees, Culinary herb definitions, Queen count in four cards, Vowel count in five-letter word and Hex pile take-away check. Stable IDs 664, selectable families 648, nine groups of 72. `GenerateSixteenthTaxBatch` handles IDs 655–663; `BalanceTaxBatchEnds` ends at 664 with the historical `492` boundary repaired to `493`. Every expandable pool gains two distinct entries: 19 curated banks `128/128/128/128/126/125/127/126/127/128/124/128/128/128/126/128/126/126/128`; suffix 126; equalized vocabulary `128/128/125/126/124/122`; five-letter 151; visual symbols 134; broad word-definition words/clues 234 each; contextual and instrument pools 140 each; negative-prefix roots 130; POS 131 entries/130 distinct pairs; adjective degrees 128 entries/123 unique tuples; syllable pools 76 groups each (228 unique words); tense 126; study activities 50; declaration templates 172; editing glossary 22; mixed classification 7,744 unique literals (58 open groups at 130; finite 50/50/52/52 unchanged). Certainty branches 86/86/88/88 entries (distinct 86/85/88/87 with two retained duplicates). Parameter `a` uses `Next(6,120)` (through 119); route maximum uses `Next(3,187)` (186). Cabinet practice cards remain 58 fixed IDs.
- **Theme:** 2 complete new families (Ochre lantern atelier, Juniper ferry chronicle; 16 authored palettes) and 12 remediated historical families with 7 reviewed companions each (84): Eucalyptus linen dawn, Olive grove linen dawn, Citron linen dawn, Limestone linen dawn, Graphite linen dawn, Salmon stone paper dawn, Rosewood paper dawn, Iris petal paper dawn, Ultramarine paper dawn, Kingfisher paper dawn, Jade glaze paper dawn and Malachite paper dawn. Authored 2,552; families 1,393; total 11,144; each phase 2,786; each subdivision 1,393; reviewed 4,840; legacy 3,752; generated 8,592; unique explicit tuples 7,392. Changed/new minimum contrast 4.656979078335252:1; full catalogue minimum 4.5028075307024835:1.
- **Independent UX (18 accessible metadata improvements):** `Choose A Task.xaml` TaskPane, ConfigurationDetails, PreviewSummary, PreviewSessionState (4); `Apps.xaml` ApplicationIcon, SaveModeButton, PresentationArea, PresentationPlaceholderPanel (4); `Browser.xaml` BackButton, ForwardButton, ReloadButton, StopButton (4); `MainWindow.xaml` NotificationButton, ConfigurationTab, SessionHomeTab, FocusDeskTab, NotebookSnippetsButton, NotebookExportButton (6). Numbered benefits: 1 task list area is named as a selection pane; 2 right pane is identified as read-only task preview; 3 task summary is named without implying edits; 4 session state is identified before starting; 5 decorative application icon is described; 6 save-mode button is named before saving; 7 hosted/preview presentation area is identified; 8 presentation guidance and realign action are identified; 9 Back explains tab history and possible unsaved input loss; 10 Forward explains tab history and possible unsaved input loss; 11 Reload explains refresh and possible unsaved input loss; 12 Stop explains loading cancellation without closing the tab; 13 Notifications explains explicit opening only; 14 Configuration tab explains switching does not end the session; 15 Task home tab explains returning without ending the session; 16 Focus desk tab explains the session stays active; 17 Snippet explains plain-text snippet tools for the active selection; 18 Export explains formatted export profiles and preview. No bindings, handlers, `x:Name` values, layout, styles or tab order changed.
- **Tests and docs:** `Tests/Program.cs` updates all observed counts and adds the IDs 655–663 diversity/answer loop, family names/group cycle and new theme family/remediation assertions. `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/ROADMAP_WORKFLOW.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record the compile repair, checker and taxes; independent feature `UX-BUILDCHECK-001` is added while the 100-proposal split stays 89 awaiting Windows and 11 unassessed.
- **Final build-verify:** run `docs/tools/build-check` after taxes are paid and before every push. Inspect the latest Raven Windows Release output when available, re-read changed lines, check UTF-8/conflict markers and `git diff --check`, and do not push with any build error or warning.

## Unpaid ordinary-tax double payment and build-verify pass · follow-up to f333c41

This source-only corrective pass follows `f333c41` on `review/native-titlebar-compatibility`. Commit `f333c41` fixed the interpolation compile hazard but omitted its ordinary taxes, so this commit pays two complete ordinary tax sets across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available; no newer Raven Windows Release output file was present, so Windows compilation and regression execution remain owner-run. All statements below are source inspection only.

### Double required taxes

- **Puzzle (two ordinary sets): 18 balanced families appended (IDs 637–654), two per category:** Three-term progression sum, Second-third letter swap, Shift by letter position, Denied consequent deduction, Knight lower-right step, Architecture term definitions, Spade count in five cards, Alphabetically earliest letter, Two-pile Nim winning check, First n odd number sum, Last-two letter rotation, Alternating Atbash decode, Sufficient rule decision, Checkerboard coordinate colour, Botany term definitions, Ace count in four cards, Middle letter of sorted word and Two-dice sum parity. Stable IDs 637 → 655; selectable families 621 → 639; nine groups 69 → 71 each. `GenerateFifteenthTaxBatch` handles IDs 637–654 and `BalanceTaxBatchEnds` ends at 655. Every expandable curated/procedural bank gains four distinct entries: 19 curated pool checks move to `126/126/126/126/124/123/125/124/125/126/122/126/126/126/124/126/124/124/126`; suffix bank 124 distinct pairs; equalized vocabulary `126/126/123/124/122/120`; five-letter words 145 → 149; visual symbols 128 → 132; broad word-definition words/clues 228 → 232 each; contextual and instrument pools 134 → 138 each; negative-prefix roots 124 → 128; POS 125 → 129 entries with 124 → 128 distinct pairs (one historical duplicate preserved); adjective degrees 122 → 126 entries with 117 → 121 unique tuples (historical duplicates preserved); syllable pools 70 → 74 groups each (210 → 222 unique words); tense bank 120 → 124; study activities 44 → 48 in source (the prior snapshot's 42 was stale); declaration templates 166 → 170; editing term glossary 16 → 20; mixed classification 7,396 → 7,628 unique literals (58 open groups 124 → 128 plus finite 50/50/52/52 unchanged); family-local banks each gain four distinct entries. Certainty entries 80/80/82/82 → 84/84/86/86 (distinct 84/83/86/85 with two retained duplicates). Parameter `a` extends through 117 (`Next(6,118)`) and the procedural route maximum is 184 (`Next(3,185)`); cabinet practice cards remain 58 fixed supported vanilla IDs. Existing IDs, original answers, uniqueness and all historical batches remain preserved.
- **Theme (two ordinary sets): 4 complete new eight-appearance families and 24 historical remediations.** New families: **Thistle harbor almanac**, **Sage calico folio**, **Plum orchard cipher** and **Cocoa sailcloth atlas** (32 explicit authored palettes, 8 distinct subdivisions each). Remediated historical families with 7 individually reviewed companions each (168): Terracotta vellum dawn, Orchid glass vellum dawn, Rainwater vellum dawn, Aquamarine vellum dawn, Fern frond vellum dawn, Pistachio vellum dawn atelier, Lemon rind vellum dawn, Sandstone vellum dawn, Index card vellum dawn, Apricot kiln porcelain dawn, Raspberry cordial porcelain dawn, Indigo glaze porcelain dawn, Blue porcelain porcelain dawn, Verdigris porcelain dawn, Juniper porcelain dawn, Lichen porcelain dawn, Goldenrod porcelain dawn, Travertine porcelain dawn, Bookcloth porcelain dawn, Peach orchard linen dawn, Crimson silk linen dawn, Amethyst linen dawn, Glacier linen dawn and Sea glass linen dawn. Authored palettes 2,504 → 2,536; named families 1,387 → 1,391; total appearances 11,096 → 11,128; each permanent phase 2,774 → 2,782; each fixed subdivision 1,387 → 1,391; reviewed companions 4,588 → 4,756; legacy companions 4,004 → 3,836; generated companions remain 8,592. Explicit color tuples 7,092 → 7,292, all unique. Changed/new minimum contrast is 4.74543258603095:1 (Index card vellum dawn · early dusk); full catalogue minimum remains 4.5028075307024835:1. Existing seed identities, ordering, fonts, aliases, subphase classification and Researcher mapping remain unchanged.
- **Independent UX (two ordinary sets): 36 accessible metadata improvements across five existing XAML surfaces.** No bindings, handlers, `x:Name` values, layout, styles or persistence changed:
  1. `Choose A Task.xaml` Preview — names and explains the read-only task instructions preview.
  2. `Choose A Task.xaml` PreviewTools — names and explains the read-only configured tools list.
  3. `Choose A Task.xaml` NoTools — names and explains the empty-tools notice while noting notebook and focus desk tools remain.
  4. `Choose A Task.xaml` ConfirmButton — gives the Start focus session action a clear accessible name.
  5. `Choose A Task.xaml` SearchDetails — names the include-instructions-and-tools search option.
  6. `Apps.xaml` Title — identifies the selected application or document title without launching it.
  7. `Apps.xaml` CopyFeedback — labels and explains clipboard-only copy feedback.
  8. `Apps.xaml` InputNotice — explains blocked native input and desktop release.
  9. `Apps.xaml` HostSlot — labels the hosted application area.
  10. `Apps.xaml` PreviewImage — explains the read-only captured preview and input boundary.
  11. `Apps.xaml` PresentationPlaceholder — identifies the presentation-state guidance.
  12. `Browser.xaml` Title — identifies the webpage title.
  13. `Browser.xaml` ForceDarkToggle — explains forced dark rendering and when to disable it.
  14. `Browser.xaml` AdQuickToggle — explains session ad-blocking toggle behavior.
  15. `Browser.xaml` AdManage — labels local ad-filter management and Save behavior.
  16. `Browser.xaml` External — explains opening the current page outside the workspace.
  17. `Browser.xaml` Open URL… — explains opening an explicit address in a separate tab.
  18. `Browser.xaml` Address — explains the read-only page address.
  19. `Browser.xaml` LoadState — labels page loading status.
  20. `Browser.xaml` BrowserFeedback — labels copy, bookmark and reading action feedback.
  21. `Browser.xaml` Status — labels optional website status details.
  22. `Browser.xaml` Browse — labels the embedded webpage content area.
  23. `ConfirmExit.xaml` Prompt — identifies the exact statement to type.
  24. `ConfirmExit.xaml` PromptInput — explains that exact typing enables confirmation while Cancel and emergency exit stay available.
  25. `ConfirmExit.xaml` Status — identifies the confirmation status message.
  26. `MainWindow.xaml` InstructionsTitle — identifies the workspace start heading or active task name.
  27. `MainWindow.xaml` ToolbarHelper — labels toolbar guidance.
  28. `MainWindow.xaml` NextActionText — identifies the saved next-action reminder.
  29. `MainWindow.xaml` InstructionsTextBlock — identifies task instructions and the choose-task prompt.
  30. `MainWindow.xaml` ProgressStripLabel — labels recorded progress details.
  31. `MainWindow.xaml` UndoNoticeText — describes the undoable workspace action notice.
  32. `MainWindow.xaml` ReturnAction — identifies the break-return card text.
  33. `MainWindow.xaml` IntentionReminderText — labels the working-time intention reminder.
  34. `MainWindow.xaml` CheckInReminderText — labels the voluntary check-in reminder.
  35. `MainWindow.xaml` BreakReminderText — labels the optional break reminder text.
  36. `MainWindow.xaml` SessionState — identifies the active session state display.

### Tests, documentation and final build-verify

- `Tests/Program.cs` updates every puzzle/pool/classification/certainty/parameter/route count, adds the IDs 637–654 diversity and answer-contract loop, updates theme catalogue/reviewed/legacy counts and asserts the four new families and 24 remediated families with contrast-qualified appearances. `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record the counts, the numbered improvements and `UX-ACCESSIBLEMETADATA-001`; independent features increase 46 → 47 while the 100-proposal status split remains 89 awaiting Windows and 11 unassessed.
- **Final build-verify step for every pass and fix:** after all taxes are paid and immediately before the final push, run compile-hazard scans (conditionals directly inside interpolation holes without parentheses, unbalanced braces/parentheses/brackets in interpolation holes, missing commas in initializer lists, duplicate XML documentation), inspect the latest Raven Windows Release build output if available, re-read all changed lines, and confirm valid C# and clean UTF-8/diff checks. Do not push a commit that has a build error or warning.
- Source-only checks covered interpolation-hole hazards (0), raw-string-aware delimiter and initializer-comma checks, duplicate XML documentation scan, JSON ledger parse/invariants, XML parse of the five XAML files, UTF-8/conflict markers, test count literals, puzzle family/category/pool/classification source calculations, theme tuple/contrast/coverage simulation and `git diff --check`. Windows Release rebuild and C# regression execution remain owner-run and unverified here.

## Interpolation compile-hazard corrective pass (previous corrective)

This source-only corrective pass follows `79c550d` on `review/native-titlebar-compatibility`. The owner-supplied Windows Release MSBuild output reported CS8076, CS8361 and CS1003 at `FocusExitPrompts.cs(9284)`. The `changes == 1 ? "" : "s"` conditional inside the interpolated string is now parenthesized as `{(changes == 1 ? "" : "s")}`, so the colon stays inside the interpolation hole. A full-repository scan of all 194 C# files checked interpolation holes for top-level unparenthesized conditionals and unbalanced braces, parentheses and brackets; no other hazards were found. Source-only verification must include that scan before every commit. No `.NET` SDK, Windows build, test execution, packaging or interactive check was available; the Windows Release rebuild remains owner-run.

## Research and notes roadmap pass · proposals 075, 090 and 033

This source-only pass follows `312a909` on `review/native-titlebar-compatibility`. It implements P2 proposal 075 (Research capture inbox), P2 proposal 090 (Task search across retained notes) and P3 proposal 033 (Concept relationship board), now awaiting Windows validation, plus independent feature UX-RESEARCHNOTES-001 for the new helpers and 18 independent local-data-safety, group-picker and cabinet-workshop UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `ResearchInbox.cs` adds `ResearchInboxItem` and `ResearchInbox` link/excerpt validation, exact body preservation, filter/summary/valid/stale helpers, plain-text formatting and notebook merge formatting. `ResearchInboxStore.cs` extends `FocusLocalStore` with validated task-local `research-inbox-v1` storage, read-without-create behavior, `.bak` backup and stale-snapshot rejection. `MainWindow.ResearchInbox.cs` adds **Research capture inbox…** with explicit paste/entry capture plus selection capture from both notebook editor context menus, no clipboard polling, task-local queue with exact originals, preview/edit/copy, confirmed dismissal, merge preview and final confirmation appending to a chosen existing notebook page through the notebook document update pipeline, and explicit Save changes/Cancel. Merge preview and confirmation append to the chosen page and save the notebook checkpoint; **Cancel** before merging leaves queue and notebook unchanged, and after a merge discards only pending queue changes while the merged page remains changed.
- `RetainedNoteSearch.cs` adds pure literal query/field/case/whole-word validation, task filtering, bounded snippets (`MaximumSnippetLength=180`), line labels and cancellation-friendly `SearchTasks` reading one `task-checkpoint-*.json` at a time off the UI thread, with per-task error reporting and never loading all full checkpoints into UI memory. `MainWindow.RetainedNoteSearch.cs` adds **Search retained notes across tasks…** with explicit Search/Enter scans, task/scope/filter options, background cancellation and generation guards, copy excerpt, read-only preview dialogs for other-task results, active-task page opening only after recheck and no automatic task switch, write or deletion.
- `ConceptBoard.cs` adds task-local nodes (`Guid Id`, title, description, optional notebook page `Guid`, bounded X/Y), directed labeled edges, validation, add/update/confirmed delete (removing incident edges), clamped keyboard movement, viewport clamp/zoom/pan, linked/missing page state and accessible `TextAlternative`/`Summary`; no semantic inference. `ConceptBoardStore.cs` adds validated task-local `concept-board-v1` storage with `.bak` backup and stale rejection. `MainWindow.ConceptBoard.cs` adds **Concept relationship board…** with a code-drawn canvas using existing theme brush resources, zoom/pan controls and Ctrl shortcuts, mouse drag/wheel, arrow-key node movement, accessible side lists and text alternative copy, verified linked-page opening, confirmed deletion and explicit Save/Cancel recheck. `LocalDataSafety.TaskFileKinds` adds both new task-local file kinds to the known notebook/task backup and storage allowlist.
- **Shared wiring and preserved behavior:** routes were added in `MainWindow.CommandCenter.cs`, `MainWindow.xaml.cs`, `MainWindow.DashboardExtras.cs`, `MainWindow.NotebookWorkspace.cs` and `MainWindow.NotebookEditing.cs` without changing `MainWindow.xaml`. Existing handlers, persistence, validation, selection, discovery, launch, save/cancel and recovery behavior remain. No automatic clipboard monitoring, task switching, resource launching, folder scanning, notebook or history deletion, or automatic restore was added.
- **Independent UX:** the 18 accessible improvements add six to `LocalDataSafetyWindow.cs` (shortcuts and file-rules expander with Alt+1/Alt+2/Alt+3 and F5 refresh; Copy recovery report; Copy backup selection; Copy storage details; empty/error guidance; ItemStatus metadata), six to `WorkspaceGroupPicker.cs` (Clear preview filter; Copy visible selected; shortcuts and preview-rules expander with Alt+P/Alt+R/Alt+L; Copy filter summary; Copy destination details; destination and selection feedback) and six to `CabinetWorkshopWindow.cs` (Copy board summary with filled-slot roster; Copy explanation; shortcuts and local-only rules expander with Alt+C/Alt+B/Alt+E; per-slot ItemStatus/help text; empty/locked-slot guidance; Open/Save cancellation status).

### Tests and docs

- `Tests/FocusTasks.Tests.csproj` links `ResearchInbox.cs`, `ResearchInboxStore.cs`, `RetainedNoteSearch.cs`, `ConceptBoard.cs` and `ConceptBoardStore.cs`. `Tests/Program.cs` updates puzzle counts/pools/classification/certainty/parameter/route/theme counts, adds the 628–636 diversity and cycle checks, two new theme families plus 12 remediation checks, verifies the new allowlisted task-local kinds and adds pure and store tests for inbox capture/formatting/merge text, retained search filtering/snippets/malformed checkpoints/cancellation, concept board validation/edges/navigation/text alternative and both store round-trips, `.bak` backups and stale rejection.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record proposals 075/090/033 as awaiting Windows validation, independent feature UX-RESEARCHNOTES-001 and updated puzzle/theme/UX tax counts. Ledger totals become 89 awaiting Windows, 11 unassessed, 0 partial and 46 independent features.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 628–636), one per category:** Fifth-score integer mean, Last letter moved to front, Consonant Atbash decode, Four-book clue order, Two-leg grid endpoint, Editing term definitions, First heart in five cards, Five-letter anagram choice and Three-pile Nim winning moves. Stable IDs 628 → 637; selectable families 612 → 621; nine groups 68 → 69 each. Balance tax batch dispatch adds `GenerateFourteenthTaxBatch` at family >= 628 and `BalanceTaxBatchEnds` ends 637. Pre-existing expandable curated/procedural banks each gain two distinct entries: 19 curated pool checks move to `122/122/122/122/120/119/121/120/121/122/118/122/122/122/120/122/120/120/122`; suffix bank 120 distinct pairs; equalized vocabulary `122/122/119/120/118/116`; five-letter 145; visual symbols 128; broad word-definition words/clues 228 each; contextual and instrument pools 134 each; negative-prefix roots 124; POS 125 entries/124 distinct pairs (one historical duplicate preserved); adjective degrees 122 entries/117 unique tuples (historical duplicates preserved); syllable pools 70 groups each (210 unique words); tense 120 pairs across six tenses; study activities 42; declaration templates 166; mixed classification 7,396 unique literals (62 categories; 58 open groups at 124; finite 50/50/52/52 unchanged); family-local banks gain two distinct entries each; certainty entries 80/80/82/82 (distinct 80/79/82/81); parameter `a` extends through 113 (`Next(6,114)`); procedural route maximum 180 (`Next(3,181)`); cabinet practice cards remain 58 fixed supported IDs. Added question strings are globally unique; historical duplicates remain preserved.
- **Theme: 2 complete new families and 12 historical remediations:** Laurel index folio and Pomelo margin ledger each contribute 8 explicit appearances across all four phases and eight subphases. Twelve historical families each gain 7 individually designed companions: Almond lace stationery, Apricot linen morning, Arctic glass blueprint, Abyssal indigo velvet, Black fig jam, Deep cypress library, Amber vellum dawn, Aster frost dawn, Archive paper dawn, Amber olive atlas dusk, Chartreuse inkwash dusk and Amethyst slate dusk. Authored palettes 2,488 → 2,504; named families 1,385 → 1,387; total appearances 11,080 → 11,096; each permanent phase 2,770 → 2,774; each subdivision 1,385 → 1,387; reviewed companions 4,504 → 4,588; legacy companions 4,088 → 4,004; generated companions remain 8,592. Explicit color tuples 6,992 → 7,092, all unique; changed/new minimum contrast 4.566693443839999:1; full catalogue minimum remains 4.5028075307024835:1. Seeds, fonts, aliases, order and Researcher mapping remain unchanged. This is source calculation only, not WPF rendering evidence.
- **Independent UX: 18 improvements across local data safety, group picker and cabinet workshop:** `LocalDataSafetyWindow.cs` adds six accessible improvements (shortcuts/file-rules expander, Copy recovery report, Copy backup selection, Copy storage details, empty/error guidance, ItemStatus metadata and Alt+1/Alt+2/Alt+3/F5 routes); `WorkspaceGroupPicker.cs` adds six (Clear preview filter, Copy visible selected, shortcuts/preview-rules expander, Copy filter summary, Copy destination details, Alt+P/Alt+R/Alt+L shortcuts and destination/selection feedback); `CabinetWorkshopWindow.cs` adds six (Copy board summary, Copy explanation, shortcuts/local-only rules expander, Alt+C/Alt+B/Alt+E shortcuts, per-slot status/help, cancellation and empty/locked-slot guidance). All existing handlers, drafts, validation, save/cancel, selection, discovery, launch and recovery behavior remain unchanged.

## Writing output roadmap pass · proposals 067, 008 and 070

This source-only pass follows `845166d` on `review/native-titlebar-compatibility`. It implements P1 proposal 067 (Reusable text snippets), P2 proposal 008 (Formatted document export) and P2 proposal 070 (Document print and export profiles), now awaiting Windows validation, plus independent feature UX-WRITINGEXPORT-001 for the new helpers and 18 independent diagnostics, tab-manager and executable-picker UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `NotebookSnippets.cs` adds `NotebookSnippet` validation and read-only built-in citation shells, fenced code and research/study note structures; unique ordered `Placeholders`, `Render`, `MissingPlaceholders`, `Categories`, literal/category `Filter`, `Create`/`Edit`, `ValidCatalogue`, `SameCatalogue` and `Summary` helpers. Malformed double-brace placeholders are rejected, rendered values stay plain text and no template can execute commands or write files.
- `WritingExportStore.cs` extends `FocusLocalStore` with read-without-create task-local snippet storage (`notebook-snippets-v1` hashed task path) and global `document-export-profiles-v1.json` storage, both validated, backed up to `.bak` before change and protected by stale-snapshot rejection. `LocalDataSafety.SettingsFiles` adds `document-export-profiles-v1.json` to the explicit backup allowlist.
- `DocumentExport.cs` adds canonical Markdown/HTML/PDF/DOCX formats and filters, validated `DocumentExportProfile` bounded margins/fonts/sizes/line spacing, built-in Study sheet, Research report, Review handout and Plain Markdown profiles, profile catalogue/copy rules, and the pure `DocumentExport.Build` pipeline with fenced-code-aware HTML comment stripping, line-ending preservation, construct/image scans and warnings. Markdown/HTML/PDF/DOCX builders keep raw source untouched, escape raw HTML for HTML output, never fetch images, replace images with `[Image not embedded: alt]` text for formatted output and keep private comments/task metadata excluded unless explicitly opted in; PDF uses built-in Type1 fonts with honest substitution warnings and DOCX writes a minimal OOXML package with styles, margins and page breaks.
- `MainWindow.WritingExport.cs` adds `ShowNotebookSnippets` (search/category chooser, preview, summary, Add/Edit/Delete saved snippet drafts, placeholder fill dialog and Insert/Cancel) and `ShowDocumentExport` (page checkboxes, format/profile controls, margins/typography/options, profile Save/Replace/Delete/Reload, preview/warnings, destination chooser and explicit Export document). Snippet insertion rechecks closing state, task, session, page, editor target, source text and selection before one undoable `SelectedText` edit and restores the selection; export writes only the chosen local destination after explicit activation. Routes are wired in `MainWindow.xaml`, `MainWindow.xaml.cs`, `MainWindow.NotebookEditing.cs`, `MainWindow.NotebookWorkspace.cs` and `MainWindow.CommandCenter.cs`.
- **Preserved behavior and UX:** existing handlers, persistence, validation, selection, discovery, launch, save/cancel and recovery behavior remain. The 18 independent accessible improvements add to `WorkspaceDiagnosticsWindow.cs`: privacy/export/keyboard rules expander; Select all/Clear report actions; per-section ItemStatus and selected count; Copy section index; Copy offline summary; Alt+1/Alt+2/Alt+3 tab shortcuts. `WorkspaceTabManager.cs`: Copy visible names and states; Alt+R/Ctrl+Shift+T/Ctrl+Shift+P shortcuts; dynamic search/filter metadata; close confirmation names/count; window name reflects counts; result-count/filter-summary ItemStatus. `ExecutablePickerWindow.cs`: Copy visible filenames; Copy selected summary with verification boundary; discovery-source counts/filter summary; row-menu Search selected folder and Repeat last folder search; dynamic filename guidance; Alt+N/Ctrl+Shift+C shortcuts and Alt+R System-key handling. The pass repairs pre-existing compile hazards found in source: a stray classification date outside the last nested puzzle initializer, a premature `};` splitting the `ReviewedThemeCompanions` dictionary initializer, and executable-picker flow ordering for `cancel`/duplicate `filterHelp`.

### Tests and docs

- `Tests/FocusTasks.Tests.csproj` links `NotebookSnippets.cs`, `DocumentExport.cs` and `WritingExportStore.cs`. `Tests/Program.cs` updates puzzle pool/classification/template/certainty/theme counts and assertions, adds the 619–627 family cycle/diversity checks and two new theme families plus 12 remediation assertions, verifies `document-export-profiles-v1.json` in the backup allowlist, and adds snippet placeholder/catalogue, export format/profile/comment-exclusion/opt-in/image-warning/PDF/DOCX, snippet/profile store round-trip, backup and stale-rejection tests.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide record proposals 067/008/070 as awaiting Windows validation, independent feature UX-WRITINGEXPORT-001 and updated puzzle/theme/UX tax counts. Ledger totals become 86 awaiting Windows, 14 unassessed, 0 partial and 45 independent features.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 619–627), one per category:** Weighted three-score total, Cyclic vowel encoder, Paired swap Caesar cipher, Two-rule membership chain, Polygon diagonal fan triangles, Research verb definitions, Three-card aces-low total, Positional word mismatch count and Five-tile inversion count. Stable IDs 619 → 628; selectable families 603 → 612; nine groups 67 → 68 each. Balance tax batch dispatch adds `GenerateThirteenthTaxBatch` at family >= 619 and `BalanceTaxBatchEnds` ends 628. Pre-existing expandable curated/procedural banks each gain two distinct entries: 19 curated pool checks move to `120/120/120/120/118/117/119/118/119/120/116/120/120/120/118/120/118/118/120`; suffix 118 distinct pairs; equalized vocabulary `120/120/117/118/116/114`; five-letter 143; visual symbols 126; broad word-definition words/clues 226 each; contextual and instrument pools 132 each; assignment people/objects and game symbols/colors 120 each; negative-prefix roots 122; POS 123 entries/122 distinct pairs (one historical duplicate preserved); adjective degrees 120 entries/115 unique tuples (historical duplicates preserved); syllable pools 70 groups each (210 unique words); tense 118; study activities 42; declaration templates 164; mixed classification 7,280 unique literals (62 categories; 58 open groups at 122; finite 50/50/52/52 unchanged); family-570 glossary 34; certainty entries 78/78/80/80 (distinct 78/77/80/79); parameter `a` extends through 111 (`Next(6,112)`); procedural route maximum 178 (`Next(3,179)`); cabinet practice cards remain 58 fixed supported IDs. Added question strings are globally unique; historical duplicates remain preserved.
- **Theme: 2 complete new families and 12 historical remediations:** Cedar atrium gazette and Mulberry tram almanac each contribute 8 explicit appearances across all four phases and eight subphases. Twelve historical families each gain 7 individually designed companions: Crimson silk slate dusk, Periwinkle slate dusk, Eucalyptus slate dusk, Saffron lacquer dusk, Clay tablet lacquer dusk, Tracing vellum lacquer dusk, Sapphire inkwash dusk, Cedar leaf inkwash dusk, Mulberry canvas dusk, Pollen canvas dusk, Pebble canvas dusk and Blueprint inkwash dusk. Authored palettes 2,472 → 2,488; named families 1,383 → 1,385; total appearances 11,064 → 11,080; each permanent phase 2,766 → 2,770; each subdivision 1,383 → 1,385; reviewed companions 4,420 → 4,504; legacy companions 4,172 → 4,088; generated companions remain 8,592. Explicit color tuples 6,892 → 6,992, all unique; changed/new minimum contrast 4.533735852672221:1; full catalogue minimum remains 4.5028075307024835:1. Seeds, fonts, aliases, order and Researcher mapping remain unchanged. This is source calculation only, not WPF rendering evidence.
- **Independent UX: 18 improvements across diagnostics, tab manager and executable picker:** `WorkspaceDiagnosticsWindow.cs` adds six accessible improvements (privacy/export/keyboard rules expander, Select all/Clear report actions, per-section ItemStatus and selected count, Copy section index, Copy offline summary, Alt+1/Alt+2/Alt+3 tab shortcuts). `WorkspaceTabManager.cs` adds six (Copy visible names and states, Alt+R/Ctrl+Shift+T/Ctrl+Shift+P shortcuts, dynamic search/filter metadata, close confirmation names/count, window name counts, result-count/filter-summary ItemStatus). `ExecutablePickerWindow.cs` adds six (Copy visible filenames, Copy selected summary, discovery-source counts/filter summary, row-menu Search selected folder/Repeat last folder search, dynamic filename guidance, Alt+N/Ctrl+Shift+C shortcuts and Alt+R System-key handling). All existing handlers, drafts, validation, save/cancel, selection, discovery, launch and recovery behavior remain unchanged.

## Workspace presentation roadmap pass · proposals 043, 044 and 046

This source-only pass follows `a0b6275` on `review/native-titlebar-compatibility`. It implements P1 proposal 043 (Customizable command toolbar), P1 proposal 044 (Density presets) and P2 proposal 046 (Remembered dialog geometry), now awaiting Windows validation, plus independent feature UX-WORKSPACECHROME-001 for the new helpers and 18 independent task-library, task-configuration and palette-picker UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `WorkspaceChrome.cs` adds the optional secondary command catalogue (`WorkspaceCommandDefinition`, `WorkspaceCommandToolbarState`) and pure add/remove/move/reset, validation, same-state and summary rules. `WorkspaceCommandToolbarWindow.cs` provides a draft editor with available/selected lists, Move up/down, Remove, Reset draft, Save, Cancel/Escape, live summary/status and accessible metadata. `WorkspaceChromeStore.cs` persists `command-toolbar-v1.json` with read-without-create defaults, `.bak` backup, stale-snapshot rejection and confirmed reset, and persists `dialog-geometry-v1.json` with validation, backup and reset.
- `MainWindow.WorkspaceChrome.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs` and `MainWindow.CommandCenter.cs` add the optional `SecondaryCommandToolbar` row above Status, Configuration Appearance routes, and Find actions for **Custom command toolbar**, **Reset command toolbar** and **Reset dialog sizes and positions**. The optional row stays hidden when empty; existing primary footer, task, configured resource, reload, responsive footer and Emergency exit controls are unchanged. Task-dependent optional commands expose disabled reasons; command actions reuse existing handlers and never start sessions or launch resources automatically.
- `WorkspaceDensity` and `WorkspaceDensityProfile` in `WorkspaceSettingTools.cs` define Comfortable, Standard and Compact spacing plus pure content-margin, tab-padding, hit-target and summary calculations. `WorkspacePreferences.DensityPreset` persists in `workspace.json` with validation, settings-comparison/restore support and profile independence. `WorkspacePreferencesWindow.cs` adds the draft selector, live spacing summary and representative preview/simulator; `MainWindow.WorkspaceChrome.cs` `ApplyDensityLayout` applies content/footer/tab/button spacing and 28/30/34 DIP minimum hit targets without changing font sizes or workspace zoom, preserving native/high-contrast resources and active drafts.
- `DialogGeometry.cs` adds `DialogWorkArea`, `DialogGeometryEntry`, `DialogGeometryBook`, `DialogPlacement`, non-task stable `KeyFor`, validated `CreateEntry`, monitor-aware `Resolve` and summary rules. `WorkspaceDialog.cs` loads remembered geometry, restores logical sizes scaled by current zoom and positions clamped inside the owner work area (including off-screen/disconnected-display fallback), saves changed resizable manual-size dialog geometry after close, and exposes `ResetRememberedGeometry` clearing per-process sizes and the workspace file. Optional geometry storage failures never block dialogs. `LocalDataSafety.SettingsFiles` adds `command-toolbar-v1.json` and `dialog-geometry-v1.json` to the explicit backup allowlist.
- **Preserved behavior and UX:** existing handlers, persistence, validation, selection, discovery, launch, save/cancel, recovery, primary controls, native templates, high contrast and keyboard routes remain. The 18 independent accessible improvements add to `TaskLibraryWindow.cs`: keyboard-shortcuts/draft-boundaries expander; Copy summary action without notes/targets; live summary and Save-state ItemStatus/help; search result-count summaries and empty states; accessible Clear buttons with dynamic reasons; preview-region ItemStatus/boundary feedback. `TaskConfigurationWindow.cs`: Copy draft summary action; live draft-size/caret ItemStatus/help; dynamic editor wrap metadata; accessible names/status for remaining action buttons; Escape and validation-before-save expander guidance; shared action-feedback helper. `WorkspacePalettePicker.cs`: Copy page summary action; favorites/comparison/preview boundary expander; Compare themes accessible metadata and status; shared copy/preview/favorite feedback helper with guidance; live ItemStatus for draft/filter/gallery/page/copy state; dynamic favorite-button metadata refreshed with draft changes.

### Tests and docs

- `Tests/Program.cs` updates puzzle/theme counts and assertions, adds the twelfth puzzle family cycle/diversity tests and two new theme families plus 12 remediation assertions, and adds workspace-chrome tests for density presets/clamping/settings comparison, optional command toolbar state/store/stale/backup/reset, dialog geometry keys/validation/clamp/zoom/off-screen/backup/reset and explicit backup allowlist membership. `Tests/FocusTasks.Tests.csproj` links `WorkspaceChrome.cs`, `WorkspaceChromeStore.cs` and `DialogGeometry.cs`.
- `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/ROADMAP_ACCEPTANCE.json` and `docs/POPUP_AUDIT.md` record proposals 043/044/046 as awaiting Windows validation, independent feature UX-WORKSPACECHROME-001 and the updated puzzle/theme/UX tax counts. Ledger totals become 83 awaiting Windows, 17 unassessed, 0 partial and 44 independent features.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 610–618), one per category:** Alternating sign series sum, Repeated-letter word match, Vowel-consonant shift cipher, Two-negative matching deduction, Checkerboard shaded cell count, Culinary technique definition, Distinct ranked hand count, Common-letter tally between guesses and Connect-four landing row. Stable IDs 610 → 619; selectable families 594 → 603; nine groups 66 → 67 each. Balance tax batch dispatch adds `GenerateTwelfthTaxBatch` at family >= 610 and `BalanceTaxBatchEnds` ends 619. Pre-existing expandable curated and procedural banks each gain two distinct entries: 19 curated pool checks move to `118/118/118/118/116/115/117/116/117/118/114/118/118/118/116/118/116/116/118`; suffix 116 distinct pairs; equalized vocabulary `118/118/115/116/114/112`; five-letter 141; visual symbols 124; broad word-definition words/clues 224 each; contextual and instrument pools 130 each; assignment people/objects and game symbols/colors 118 each (other named pools gain two, case-327/318 people/subjects/names 42, case-361/369 labels 30); negative-prefix roots 120; POS 121 entries/120 distinct pairs (one historical duplicate preserved); adjective degrees 118 entries/113 unique tuples (historical duplicates preserved); syllable pools 68 groups each (204 unique words); tense 116; study activities 40; declaration templates 162; mixed classification 7,164 unique literals (62 categories; 58 open groups at 120; finite 50/50/52/52 unchanged); family-570 glossary 32; certainty entries 76/76/78/78 (distinct 76/75/78/77); parameter `a` extends through 109 (`Next(6,110)`); procedural route maximum 176 (`Next(3,177)`); cabinet practice cards remain 58 fixed supported IDs. Added question strings are globally unique; historical duplicates remain preserved.
- **Theme: 2 complete new families and 12 historical remediations:** Plumeria tide ledger and Wheatfield lantern atlas each contribute 8 explicit appearances across all four phases and eight subphases. Twelve historical families each gain 7 individually designed companions: Verdigris workshop, Cranberry wool dusk, Stormy slate archive, Sundial vellum dawn, Rose petal vellum dawn, Bluebell vellum dawn, Tea chest porcelain dawn, Wisteria porcelain dawn, Marigold linen dawn, Periwinkle linen dawn, Honeycomb plaster dawn and Brasswork paper dawn. Authored palettes 2,456 → 2,472; named families 1,381 → 1,383; total appearances 11,048 → 11,064; each permanent phase 2,762 → 2,766; each subdivision 1,381 → 1,383; reviewed companions 4,336 → 4,420; legacy companions 4,256 → 4,172; generated companions remain 8,592. Explicit color tuples 6,792 → 6,892, all unique; changed/new minimum contrast 4.718323666888944:1; full catalogue minimum remains 4.5028075307024835:1. The pass also repairs a missing closing brace on the pre-existing Alabaster blueprint · early dusk companion entry in `FocusCompanion.cs`. Seeds, fonts, aliases, order and Researcher mapping remain unchanged. This is source calculation only, not WPF rendering evidence.
- **Independent UX: 18 improvements across task library, task configuration and theme picker:** `TaskLibraryWindow.cs` adds six accessible improvements (shortcuts/draft-boundary expander, Copy summary, live summary/Save-state ItemStatus and help, per-search result-count summaries and empty states, accessible Clear buttons with dynamic reasons, preview-region ItemStatus/boundary feedback). `TaskConfigurationWindow.cs` adds six (Copy draft summary, live draft-size/caret ItemStatus/help, dynamic editor wrap metadata, accessible action metadata, Escape/validation expander guidance, shared action-feedback helper). `WorkspacePalettePicker.cs` adds six (Copy page summary, favorites/comparison/preview boundary expander, Compare themes accessible metadata/status, shared feedback helper with guidance, live draft/filter/gallery/page/action ItemStatus, dynamic favorite-button metadata). All existing handlers, drafts, validation, save/cancel, selection, discovery, launch, palette preview and recovery behavior remain unchanged.

## Local data safety roadmap pass · proposals 041, 094 and 095 (previous source snapshot)

This source-only pass follows `14ffa43` on `review/native-titlebar-compatibility`. It implements P1 proposal 041 (Interruption recovery), P1 proposal 094 (Selective local backup and restore) and P1 proposal 095 (Storage usage and revision management), now awaiting Windows validation, plus independent feature UX-LOCALDATA-001 for the new helpers and 18 independent history-window, workspace-preferences and executable-picker UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `LocalDataSafety.cs` adds pure records and rules: `InterruptedSessionMarker` validation, `LocalDataBackupSelection`, `LocalDataBackupEntry`, `LocalDataBackupManifest`, `LocalRestoreState`, `LocalRestoreItem`, `LocalDataRestorePreview`, `LocalDataRestoreResult`, `TaskStorageSummary`, `LocalStorageInventory`, `TaskRecoveryDetails`, allowlisted backup categories/targets and names, manifest/path/hash/size validation, task-hash/target matching, restore comparison, conflict-safe task-definition merge, recovery report formatting and readable storage usage helpers.
- `LocalDataSafetyStore.cs` extends `FocusLocalStore` with read-without-create interruption marker load, explicit marker save and marker-only clear; recovery inspection of the existing checkpoint and inspector; metadata-only storage scanning of known task-local records and revision batches; allowlisted zip export (`manifest.json` plus `payload/NNNN-kind.bin`) with SHA-256 hashes and bounded entries; zip package validation of manifest schema, categories, paths, task hashes, sizes and payload hashes; preview and confirmed restore with `.bak` copies, task-definition merge preserving unrelated tasks, malformed-current-configuration blocking and no unlisted-file deletion; and explicit retained-revision clearing through the existing `SaveTaskCheckpoint` with empty revisions and `clearNotebookRevisions: true`. No startup restore, automatic session, resource launch or revision deletion exists; browser caches, session history, last-task file, temporary files and unknown files are excluded from export.
- `LocalDataSafetyWindow.cs` adds the modal three-tab window. **Recovery** shows the pending marker report, read-only checkpoint inspection, existing task history route and marker-only clear confirmation. **Backup and restore** selects categories and configured tasks, saves or opens a native zip path, previews every New/Same/Different entry, requires the explicit overwrite checkbox for differing entries and confirms restore with `.bak` and no-deletion boundaries. **Storage and revisions** lists per-task known files, bytes, retained revisions, revision batch bytes and checkpoint time, exports selected task data and shows an impact preview before confirmed revision deletion with preserved current accepted pages.
- `MainWindow.LocalDataSafety.cs`, `MainWindow.xaml.cs`, `MainWindow.xaml` and `MainWindow.CommandCenter.cs` wire the Configuration Tasks **Local data safety…** item, Find actions entry and startup interruption check. The session marker writes after a new session starts and clears on explicit end, normal close, emergency close route and Windows session ending; failure to write or clear the marker is reported without blocking the session or exit route. Restore reloads validated tasks and refreshes the selector only when no session is active or the selector is current; an active session and open tools stay unchanged. No automatic sessions, resource launches, folder or process scanning, notebook/history deletion or automatic restore occurs.
- **Preserved behavior and UX:** existing handlers, CSV parsing/serialization and backups, task selection, session restrictions, hosted application lifecycle, launch confirmation, discovery and recovery routes are unchanged. The 18 independent accessible improvements add to `FocusHistoryWindow.cs`: history shortcuts/data rules expander; copy view summary; dynamic results ItemStatus; dynamic results help/tooltip; accessible metadata for unit/min-breaks/max-non-break/hide-current filters; ItemStatus/help on page label and page jump. `WorkspacePreferencesWindow.cs`: shortcuts/draft rules expander; draft-change live region/ItemStatus/tooltip; copy changed sections; live current-section status and accessible section announcements; accessible color validation and intention-reminder interval; live preview-visibility status/help. `ExecutablePickerWindow.cs`: search rules/shortcuts expander; accessible metadata for filters/buttons; copy filter summary; result count live ItemStatus/tooltip; selection ItemStatus and actions expander tooltip; explicit reset-filters feedback with counts and no-file-change boundary.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 601–609), one per category:** Square frame interior count, Middle letter position value, Reversed Caesar decode, Two-clue seating first, Two diagonal cell union, Reference term definition, Minimum red cards in oversized hand, Wordle feedback pattern string and 2048 left-merge result. Stable IDs 601 → 610; selectable families 585 → 594; nine groups 65 → 66 each. Pre-existing expandable curated and procedural banks gain two distinct entries each: the 19 curated pool checks move `114/114/114/114/112/111/113/112/113/114/110/114/114/114/112/114/112/112/114` → `116/116/116/116/114/113/115/114/115/116/112/116/116/116/114/116/114/114/116`; suffix distinct pairs 112 → 114 (116 entries); equalized vocabulary banks `114/114/111/112/110/108` → `116/116/113/114/112/110`. Five-letter words 137 → 139; visual symbols 120 → 122; broad word-definition words/clues 220 → 222 each; contextual definition and instrument pools 126 → 128 each; people/object and game symbol/color pools 114 → 116 each; negative-prefix roots 116 → 118; part-of-speech entries 117/116 distinct pairs → 119/118 (one historical duplicate preserved); adjective-degree entries 114/109 unique tuples → 116/111 (historical duplicates preserved); syllable pools 64 groups (192 words) → 66 groups (198 words); tense bank 112 → 114; study activities 36 → 38; declaration templates 158 → 160 distinct; certainty invitations 72/72/74/74 → 74/74/76/76; mixed classification inventory 6,932 → 7,048 unique literals (62 categories; 58 open groups 116 → 118; two 50 and two 52 finite domains unchanged); family 570 glossary 28 → 30; parameter domain `a` extends through 107 (`Next(6,108)`) and the procedural route maximum is 174 (`Next(3,175)`); cabinet practice cards remain 58 fixed supported vanilla IDs. The 22 previously taxed family-local tuple banks and 19 additional family-local procedural pools each gain two distinct entries; historical duplicates remain preserved.
- **Theme: 2 new individually designed eight-phase families and 12 remediated historical families:** Balsam lantern chronicle and Quince harbor atlas (16 explicit appearances) add to authored palettes 2,440 → 2,456, families 1,379 → 1,381, total appearances 11,032 → 11,048, each permanent phase 2,758 → 2,762 and each fixed subdivision 1,379 → 1,381. Twelve historical families each have all seven missing companions individually designed: Olive bronze manuscript dusk, Vanilla vellum astronomer, Frozen aquifer stationery, Pistachio porcelain folio, Nocturnal petrol typecase, Black currant observatory, Blackened walnut engraver, Honeyclay typesetter dawn, Thistle graphite typesetter dawn, Celadon limestone typesetter dawn, Mulled berry typesetter dusk and Tidal basalt typesetter dusk. Reviewed historical companions 4,252 → 4,336, leaving 4,340 → 4,256 of 8,592 generated compatibility companions; generated companions remain 8,592. Explicit authored and reviewed color tuples 6,692 → 6,792 are all unique. The minimum contrast for the changed or new appearances is 4.540884390617611:1 and the full catalogue minimum remains 4.5028075307024835:1. Researcher mapping, author seeds, typography and aliases remain.
- **Independent UX:** 18 accessible improvements in `FocusHistoryWindow.cs`, `WorkspacePreferencesWindow.cs` and `ExecutablePickerWindow.cs` as listed above, preserving existing save, filtering, selection, discovery, palette previews and recovery behavior.

### Tests, evidence and documentation

- `Tests/FocusTasks.Tests.csproj` links `LocalDataSafety.cs` and `LocalDataSafetyStore.cs`. `Tests/Program.cs` updates all puzzle/pool/classification/template/certainty/theme counts, adds the 601–609 diversity and group-cycle checks, new theme family and remediation assertions, and new pure/store checks for interruption markers, recovery reporting, storage inventory, allowlisted export, restore preview, conflict blocking, `.bak` retention, task-definition merge preserving unrelated tasks, tampered archive rejection, malformed configuration blocking, explicit revision clearing preserving accepted content and unlisted-file preservation.
- Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide. Proposal counts are 80 awaiting Windows, 0 partial and 20 unassessed; independent feature UX-LOCALDATA-001 brings independent features to 43. Source-only checks cover JSON parse and ledger invariants, UTF-8/conflict markers, raw-string-aware balanced C# delimiters, project-file XML parse, handler/menu/command wiring, source puzzle/theme/pool/classification counts and uniqueness, tests/docs count sync and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Task library roadmap pass · proposals 082, 086 and 087

This source-only pass follows `6fff084` on `review/native-titlebar-compatibility`. It implements P2 proposal 082 (Recurring task templates), P2 proposal 086 (Task archive and restore) and P2 proposal 087 (Task resource template sets), now awaiting Windows validation, plus independent feature UX-TASKLIBRARY-001 for the new helpers and 18 independent progress-window, tab-manager and theme-picker UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `TaskLibrary.cs` adds pure models and rules: `TaskLibraryTemplate`, `TaskLibraryResourceSet`, `TaskArchivedTask` and `TaskLibraryData` with bounded validation, legacy CSV round-trip checks and case-insensitive unique identities and names. Templates copy configured resources, store unchecked checklist defaults and carry an explicit Manual, Daily, Weekly or Monthly cadence label with deterministic local period keys (`yyyy-MM-dd`, ISO `yyyy-Www`, `yyyy-MM`). `InstanceProblem`, `InstanceFromTemplate` and `MarkPeriodUsed` preview explicit instances, reject duplicate active names and already-issued non-manual periods and never create a session. `CreateArchivedTask`, `RestoreConflict`, `UniqueTaskName`, `FilterArchives`, `FilterTemplates`, `FilterResourceSets`, `FormatTask`, `FormatArchivedTask`, `FormatTemplate`, `FormatResourceSet` and field-by-field equality helpers support archive preview, conflict-safe unique naming, literal search and stale-snapshot checks. `ApplyResourceSet` copies only selected descriptors, skips existing name-and-target duplicates and never launches, attaches or discovers resources.
- `TaskLibraryStore.cs` extends `FocusLocalStore` with workspace-level `task-library-v1.json` validation, read-without-create behavior, backup to `.bak`, stale-snapshot rejection and `TaskLocalDataSummary`, which counts and sizes associated task-local files and revisions without reading note content or deleting anything.
- `TaskLibraryWindow.cs` adds the modal draft window with **Archive and restore**, **Recurring templates** and **Resource template sets** tabs. Archive lists active and archived definitions, filters archives, previews retention, confirms archive/restore, offers replacement or unique-name conflict restore and applies only to the draft. Templates save selected task resources and checklist defaults, remove drafts, preview instances and store checklist defaults explicitly. Resource sets create from a target task, remove drafts and apply selected resources to a chosen draft task with added/skipped feedback. **Save changes** commits changed active definitions through the existing `FocusTasks.SaveConfiguration` backup/stale-check path, saves the workspace library through `SaveTaskLibrary` and stores pending checklist defaults through `SaveTemplate`; **Cancel** discards all draft edits.
- `MainWindow.TaskLibrary.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs`, `MainWindow.CommandCenter.cs`, `Choose A Task.xaml` and `Choose A Task.xaml.cs` wire Task library entry points in the Configuration Tasks menu, the Choose A Task action row and row menu, and Find actions. The window uses the active configured task only as a naming hint, never opens a session, never switches tasks and refreshes the selector only after an explicit saved task configuration change when the selector is current or no session is active.
- **Preserved behavior:** existing task CSV parsing/serialization, handler routes, session selection, restrictions, launch confirmation, discovery and recovery are unchanged. Task-local notebooks, checkpoints, revisions, checklist defaults and history stay under their original task names and are never copied, moved or deleted by archive, restore, resource-set application or cancellation. No automatic session, resource launch, folder or process scan, or notebook/history deletion occurs.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 592–600), one per category:** Integer triangle side count, Odd-position letter reversal, Adjacent-pair reversal cipher, Mislabeled-box deduction, Vertical mirror letter count, Occupation term from description, Same-suit card pair count, Wordle matched letter value sum and Coin adjacent-change sequence count. Stable IDs 592 → 601; selectable families 576 → 585; nine groups 64 → 65 each. Every pre-existing expandable curated/procedural bank gains two distinct entries: the 19 curated pool checks move `112/112/112/112/110/109/111/110/111/112/108/112/112/112/110/112/110/110/112` → `114/114/114/114/112/111/113/112/113/114/110/114/114/114/112/114/112/112/114`; suffix distinct pairs 110 → 112 (114 entries); equalized vocabulary banks `112/112/109/110/108/106` → `114/114/111/112/110/108`. Five-letter words 135 → 137; visual symbols 118 → 120; broad word-definition words/clues 218 → 220 each; contextual definition words/clues 124 → 126 each; instrument terms/uses 124 → 126 each; people/object pools 114 → 116 each; game symbols/colors 112 → 114 each; negative-prefix roots 114 → 116; POS entries 115/114 distinct pairs → 117/116; adjective-degree entries 112/107 unique tuples → 114/109 (historical duplicates preserved); syllable pools 62 each (186 words) → 64 each (192 words); tense bank 110 → 112; study activities 34 → 36; declaration templates 156 → 158 distinct; certainty invitations 70/70/72/72 → 72/72/74/74; mixed classification inventory 6,816 → 6,932 unique literals (62 categories; 58 open groups 114 → 116; two 50 and two 52 finite domains unchanged); family 570 glossary 26 → 28; parameter domain `a` Next(6,104) → Next(6,106) (values 6–105); procedural route max 170 → 172 (`Next(3,173)`); cabinet practice cards remain 58 fixed supported vanilla IDs. The 22 previously taxed family-local tuple banks (363, 372, 399, 417, 426, 444, 453, 471, 480, 435, 408, 381, 489, 498 archiveTerms, 507, 525, 534, 552, 579, 561, 543 and 516) and 19 additional family-local procedural pools each gain two distinct entries. Pre-existing historical duplicates remain preserved.
- **Theme: 2 complete families plus 12 historical remediations:** Cobalt ferry almanac and Ochre apiary ledger each add 8 phase-named explicit appearances with 8 distinct subdivisions and valid contrast. Twelve historical families each acquire 7 individually designed companions: Periwinkle slate dawn, Petrol sonar dusk, Mulberry phonograph, Rainy aquarium glass, Apricot terracotta wash, Fig orchard evening, Burnished olive brass, Violet spectrometer, Lilac sugar glass, Faded cinema ticket, Hydrangea drafting paper and Mauve typewriter ribbon. Authored palettes 2,424 → 2,440; named families 1,377 → 1,379; total palettes 11,016 → 11,032; each permanent phase 2,754 → 2,758; each subdivision 1,377 → 1,379; reviewed companions 4,168 → 4,252; automatic legacy companions 4,424 → 4,340; generated companions remain 8,592. All 6,692 explicit authored and reviewed color tuples are unique; changed/new minimum contrast 4.503455514394635:1 and full catalogue minimum 4.5028075307024835:1. This is source calculation only, not WPF rendering evidence.
- **Independent UX: 18 improvements across progress window, tab manager and theme picker:**
  1. `FocusProgressWindow.cs` shortcut and save-rules expander — accessible reference explains draft Save/Cancel boundaries and keyboard operation without changing data.
  2. `FocusProgressWindow.cs` live completed count — polite live-region and accessible help summarize completed progress and goal state.
  3. `FocusProgressWindow.cs` Copy workload preview — copies the current workload preview with explicit feedback and no draft edits.
  4. `FocusProgressWindow.cs` Copy checklist summary — copies completed and remaining checklist items with counts and no mutation.
  5. `FocusProgressWindow.cs` Parking-lot size summary — accessible name, help and live text describe parked notes count and retention boundaries.
  6. `FocusProgressWindow.cs` Resume-note summary — accessible name and help describe the optional resume note without exposing or saving unrelated content.
  7. `WorkspaceTabManager.cs` shortcut and session-boundary expander — named, described read-only summary of focus, selection and recovery shortcuts.
  8. `WorkspaceTabManager.cs` ItemStatus counts — visible and accessible selection/filter/position counts update with list state.
  9. `WorkspaceTabManager.cs` Copy filter summary — copies active filters and counts with live feedback and no tab changes.
  10. `WorkspaceTabManager.cs` Copy selection summary — copies selected resource names and targets with explicit confirmation boundary.
  11. `WorkspaceTabManager.cs` empty-state guidance — named, described guidance explains how to clear filters or restore tabs without launching anything.
  12. `WorkspaceTabManager.cs` refresh feedback — live-region and ItemStatus feedback confirms list refresh scope and drafts unchanged.
  13. `WorkspacePalettePicker.cs` shortcut and preview-rules expander — accessible reference explains preview, filters, paging and explicit Save/Cancel behavior.
  14. `WorkspacePalettePicker.cs` live active-filter summary — polite live region and accessible help describe active search, phase, readiness and page state.
  15. `WorkspacePalettePicker.cs` Copy filters — copies active filter settings with explicit feedback and no palette change.
  16. `WorkspacePalettePicker.cs` Copy current summary — copies the selected theme summary and contrast values without applying it.
  17. `WorkspacePalettePicker.cs` enriched theme-card automation and ItemStatus — cards expose row position, selection and preview state to assistive technology.
  18. `WorkspacePalettePicker.cs` page-button help, page position and ItemStatus — named paging controls announce current/total pages and enabled/disabled reasons while keeping existing paging behavior.
- **Tests and documentation:** `Tests/FocusTasks.Tests.csproj` links `TaskLibrary.cs` and `TaskLibraryStore.cs`. `Tests/Program.cs` updates every puzzle/pool/classification/template/certainty/theme count, adds the 592–600 diversity and Skip(592).Take(9) group-cycle check, new theme family/remediation assertions, template/cadence/duplicate checks, resource-set copy/skip checks, archive/restore conflict checks, library validation/filter/snapshot checks and persistent store backup/stale/summary checks. Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide. Proposal counts are 77 awaiting Windows, 0 partial and 23 unassessed; independent feature UX-TASKLIBRARY-001 brings independent features to 42. Source-only checks cover JSON parse and ledger invariants, UTF-8/conflict markers, raw-string-aware balanced C# delimiters, project-file XML parse, handler/menu/command wiring, source puzzle/theme/pool/classification counts and uniqueness, theme contrast and explicit tuple uniqueness, tests/docs count sync and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Reading positions, local reading desk and reading ruler roadmap pass · proposals 017, 073 and 079

This source-only pass follows `9ef1813` on `review/native-titlebar-compatibility`. It implements P1 proposal 017 (Reading position bookmarks), P2 proposal 073 (Local document reading desk) and P2 proposal 079 (Browser reading ruler), now awaiting Windows validation, plus independent feature UX-READINGDESK-001 for the new helpers and 18 independent task-configuration, interactive task-manager and running-window-picker UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `ReadingDesk.cs` adds pure read-only models and rules: `ReadingDeskBookmark` validation for web, local text and PDF positions; required notes; heading/text/scroll/line/page locators; bounded fallback percentages; `SamePage` normalization ignoring fragments; `PlanWebResume` guidance; literal filtering; copyable details; local path and extension validation; read-only local text opening; Markdown outline parsing that ignores fenced code; and `ResolveLine` percentage fallback for changed local text. Web positions require supported HTTP(S) addresses without credentials and never treat file/custom protocols as websites.
- `ReadingDeskStore.cs` adds task-local `reading-bookmarks-v1` load/save through `FocusLocalStore`, with validation, backup copy, stale-snapshot rejection and read-without-create behavior. Positions stay scoped to the configured task and are saved only by an explicit Save bookmarks action.
- `ReadingDeskWindow.cs` adds the task-local reading desk. **Saved positions** supports literal search, source filter, detail preview, copy details, confirmed removal from the draft, Resume reading, explicit Open saved address after a web page mismatch and Save current page bookmark. **Local reading desk** opens an explicitly chosen local text/Markdown file read-only with parsed heading navigation beside a read-only snapshot of a chosen notebook page; it supports adjusted one-based line positions with required notes, explicit local PDF picker and confirmed default-viewer opening, manual PDF page/section locators, and missing/changed-file fallbacks. It never scans folders, renders PDFs, reads PDF page content, edits notebook text or launches anything on dialog open. **Save bookmarks** commits the reviewed draft with backup/stale checks; **Cancel** discards unsaved bookmark edits.
- `MainWindow.ReadingDesk.cs` wires reading desk opening from Find actions, Tools & actions, the notebook research action and the Task home research action, passes the active browser tab when available, opens the shared explicit web bookmark form and saves a single confirmed web position with stale-change checks. `Browser.ReadingDesk.cs` captures the current page title, URL and bounded top-level scroll fallback only on explicit request; resumes matching pages by heading, text or fallback scroll; reports page mismatch without silently navigating; opens a saved address only on explicit confirmation; and exposes the reading ruler section.
- `BrowserReadingSettings.cs` extends the existing reading settings record with `ReadingRulerMode` and `ReadingRulerPosition`, boundary normalization and reversible CSS-only top-level rules: a fixed pointer-transparent line band positioned between 10% and 90% of viewport height, or paragraph emphasis that dims paragraphs except the hovered or focus-within paragraph. Existing neutral defaults, saved website profiles, per-site overrides and typography/CSS rules remain intact. `Browser.Reading.cs` adds the ruler controls in the Accessibility tab and opens that tab directly from Page → Reading ruler…; `Browser.xaml` and `Browser.xaml.cs` add explicit save/bookmarks/ruler entries without changing navigation or restriction behavior.
- **Preserved behavior:** no links, browser history, page data, notebook text, open tabs, restrictions, recovery, saved website profiles, original reading CSS or local source files are modified by opening the desk or applying one of the candidate drafts. Reports/notes copy only explicit bookmark details; no background position capture, folder scan, network fetch, PDF parsing or automatic launch occurs.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 583–591), one per category:** Prime factor multiplicity, First letter to third position, Alternating mirror shift cipher, Key and door elimination, Two-by-two block count, Field-of-study term recall, Card color transition count, Wordle missing answer letters and Coin-flip sequence count. Stable IDs 583 → 592; selectable families 567 → 576; nine groups 63 → 64 each. Every pre-existing expandable curated/procedural bank gains two distinct entries: the 19 curated pool checks move `110/110/110/110/108/107/109/108/109/110/106/110/110/110/108/110/108/108/110` → `112/112/112/112/110/109/111/110/111/112/108/112/112/112/110/112/110/110/112`; suffix distinct pairs 108 → 110 (112 entries); equalized vocabulary banks `110/110/107/108/106/104` → `112/112/109/110/108/106`. Five-letter words 133 → 135; visual symbols 116 → 118; broad word-definition words/clues 216 → 218 each; contextual definition words/clues 122 → 124 each; instrument terms/uses 122 → 124 each; people/object pools 112 → 114 each; game symbols/colors 110 → 112 each; negative-prefix roots 112 → 114; POS entries 113/112 distinct pairs → 115/114; adjective-degree entries 110/105 unique tuples → 112/107 (historical duplicates preserved); syllable pools 60 each (180 words) → 62 each (186 words); tense bank 108 → 110; study activities 32 → 34; declaration templates 154 → 156 distinct; certainty invitations 68/68/70/70 → 70/70/72/72; mixed classification inventory 6,700 → 6,816 unique literals (62 categories; 58 open groups 112 → 114; two 50 and two 52 finite domains unchanged); family 570 glossary 24 → 26; parameter domain `a` Next(6,102) → Next(6,104) (values 6–103); procedural route max 168 → 170 (`Next(3,171)`); cabinet practice cards remain 58 fixed supported vanilla IDs. Additionally expanded 22 family-local tuple banks by two distinct entries each: 363 (28→30), 372 (30→32), 399 (38→40), 417 (26→28), 426 (20→22), 444 (38→40), 453 (34→36), 471 (16→18), 480 (18→20), 435 (10→12), 408 (30→32), 381 (32→34), 489 (20→22), 498 archiveTerms (39→41), 507 (28→30), 525 (30→32), 534 (30→32), 552 (26→28), 579 (26→28), 561 (42→44), 543 (30→32) and 516 (30→32). Pre-existing historical duplicates remain preserved; no new duplicates were added and no justified corrections beyond those retained duplicates were needed.
- **Theme: 2 complete families plus 12 historical remediations:** Quartz rooftop observatory and Saffron conservatory atlas each add 8 phase-named explicit appearances with 8 distinct subdivisions and valid contrast. Twelve historical families each acquire 7 individually designed companions: Cantaloupe clay dawn, Glacier jade dawn, Raspberry ink dusk, Blackwater kelp, Custard recipe card, Cherry blossom paper, Pistachio chalkboard, Midnight tram upholstery, Cobalt ink terminal, Saffron cellar, Pear sorbet ledger and Snowfield porcelain. Authored palettes 2,408 → 2,424; named families 1,375 → 1,377; total palettes 11,000 → 11,016; each permanent phase 2,750 → 2,754; each subdivision 1,375 → 1,377; reviewed companions 4,084 → 4,168; automatic legacy companions 4,508 → 4,424; generated companions remain 8,592. All 6,592 explicit authored and reviewed color tuples are unique; changed/new minimum contrast 4.527294304311838:1 and full catalogue minimum remains 4.5028075307024835:1. This is source calculation only, not WPF rendering evidence.
- **Independent UX: 18 improvements across running-window picker, interactive task manager and task configuration editor:**
  1. `RunningWindowPicker.cs` Update selection count/list status — reports selected count even in single-select mode and mirrors status in AutomationProperties.ItemStatus.
  2. `RunningWindowPicker.cs` Ctrl+A visible rows — selects visible rows only in multi-select mode, refreshes action state and announces the count; help/shortcut summary document it.
  3. `RunningWindowPicker.cs` Copy visible window details — copies captions, process details and per-process counts for visible rows with enabled/disabled help and feedback.
  4. `RunningWindowPicker.cs` Copy filter summary — copies search presence, match mode, sort, case/repeated/multi-window flags and visible/selected counts without titles, paths or process IDs.
  5. `RunningWindowPicker.cs` Cancel accessibility contract — explicit tooltip/help state that Escape cancels without changing selection, attachment or process state.
  6. `RunningWindowPicker.cs` keyboard shortcut summary — named, described reference in the tools expander for F5, Ctrl+F, Alt+F, Enter, Escape and conditional Ctrl+A.
  7. `InteractiveTaskWindow.cs` task-list empty-state guidance — polite live hint explains whether to choose New or Reset task view when no tasks exist or match.
  8. `InteractiveTaskWindow.cs` task name/rename status — live name hint distinguishes new, unchanged, pending-rename and active-session-protected tasks and warns about duplicate draft names without adding validation/save behavior.
  9. `InteractiveTaskWindow.cs` Reset task view action — clears task search, include-details matching and display sort without changing draft tasks/order; restores search focus and announces.
  10. `InteractiveTaskWindow.cs` Alt+1 / Alt+2 section shortcuts — switches Details and Work tools without saving, focuses the first relevant field and announces the section; Tab help documents them.
  11. `InteractiveTaskWindow.cs` Escape-first search clearing — clears task search and work-tool search on Escape before window-cancel handling; help text documents it.
  12. `InteractiveTaskWindow.cs` work-tool row metadata — PositionInSet, SizeOfSet and row help for every draft tool row; tool count help clarifies classification only and that nothing launches or verifies.
  13. `TaskConfigurationWindow.cs` caret and selection summary — visible caret line, column and selected character count updates on caret/selection/text changes without saving.
  14. `TaskConfigurationWindow.cs` collapsible shortcut and CSV rules reference — named, described read-only summary in the header expander.
  15. `TaskConfigurationWindow.cs` unsaved-change window title — title adds `— unsaved changes` only when draft differs from loaded text.
  16. `TaskConfigurationWindow.cs` exact restore confirmation — restores confirmation shows current and loaded line/character counts before replacing draft while keeping the existing gate.
  17. `TaskConfigurationWindow.cs` Copy guidance action — copies format guidance and shortcut list inside the reference expander with live feedback and no draft/file changes.
  18. `TaskConfigurationWindow.cs` named regions and validation status — accessible names/help on action and validation regions plus AutomationProperties.ItemStatus updates for validation and draft status.
- **Tests and documentation:** `Tests/FocusTasks.Tests.csproj` links `ReadingDesk.cs` and `ReadingDeskStore.cs`. `Tests/Program.cs` updates every puzzle/pool/classification/template/certainty/theme count, adds the 583–591 diversity loop and ninth group-cycle check, reading ruler CSS tests, bookmark creation/validation/resume fallback tests, local text/outline/line fallback tests, bookmark filter/summary/deck tests and task-local store backup/stale tests, plus new-family/remediation assertions. Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide. Proposal counts are 74 awaiting Windows, 0 partial and 26 unassessed; independent feature UX-READINGDESK-001 brings independent features to 41. Source-only checks cover JSON parse and ledger invariants, UTF-8/conflict markers, raw-string-aware balanced C# delimiters, project-file XML parse, handler/menu/command wiring, source puzzle/theme/pool/classification counts and uniqueness, theme contrast and explicit tuple uniqueness, tests/docs count sync and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Diagnostics, performance and offline readiness roadmap pass · proposals 050, 096 and 097

This source-only pass follows `12df1f3` on `review/native-titlebar-compatibility`. It implements P1 proposal 050 (Diagnostic centre), P2 proposal 096 (Performance health panel) and P2 proposal 097 (Local offline readiness), now awaiting Windows validation, plus independent feature UX-DIAGNOSTICS-001 for the new helpers and 18 independent history-window, group-picker and application-catalogue UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `WorkspaceDiagnostics.cs` adds pure read-only helpers with no WPF dependency. `WorkspaceDiagnosticCenter` builds five local report sections (WebView2 runtime, workspace embedding counts, local storage metadata, local speech voice state, notebook spelling configuration), redacts private path roots by default, composes selected sections and keeps explicit boundaries. `WorkspacePerformanceHealth` validates and formats one deliberate on-demand sample per metric with conditions and clear limits; no background metric or stored history is accepted. `WorkspaceOfflineReadiness` evaluates explicitly supplied local resource, icon and soundscape observations into availability rows with redacted references and no network or implicit scanning.
- `WorkspaceDiagnosticsWindow.cs` adds a three-tab modal window: **Reports** with section checkboxes, read-only preview, selective **Copy selected** and **Export selected…**, and **Refresh reports**; **Offline readiness** with report rows, **Check local readiness again** and copy; and **Performance health** with **Measure now**, **Clear last sample** and **Copy sample**. All actions keep the read-only boundary: no saved settings, tasks, notes, restrictions or recovery behavior change, and no resource or website opens.
- `MainWindow.Diagnostics.cs` supplies the local snapshot providers. Reports read only the WebView2 runtime version, active/concrete resource counts, storage directory metadata, enabled voice count, spelling preference/dictionary count and pending-save state. Offline readiness checks configured local executable paths, cached website icons through `WebsiteIconCache.HasCached` and selected soundscapes through `AmbientRecordingCache.IsCached`; it never requests a website or downloads a recording. Performance health measures one explicit sample using Stopwatch around in-memory JSON save preparation, Markdown preview parsing and FlowDocument preview rendering; the sample stays in the window and is not persisted.
- `WebsiteIconCache.cs` adds `HasCached(address)` to report a bounded local PNG without decoding an image or opening a website. `MainWindow.CommandCenter.cs` and `MainWindow.NotebookWorkspace.cs` add direct Find actions and footer-menu entries for the diagnostic centre; existing entry points and handlers stay unchanged.
- **Preserved behavior:** no restrictions, history consent, keybindings, personal palette or typography overrides, task data, checkpoints, recovery, exit or milestone behavior changed. Diagnostic reports omit note text, task names, dictionary words, file contents, raw error text and secrets; redaction handles default user-profile roots.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 574–582), one per category:** Staircase multiple count, Swap first and last letters, Even-position alphabet cipher, Middle reading order, Checkerboard dark-cell count, Archive vocabulary recall, Card adjacent-rank pair count, Wordle absent letter value and Two-dice product threshold count. Stable IDs 574 → 583; selectable families 558 → 567; nine groups 62 → 63 each. Each expandable curated bank gains two distinct pairs: the 19 curated pool checks move `108/108/108/108/106/105/107/106/107/108/104/108/108/108/106/108/106/106/108` → `110/110/110/110/108/107/109/108/109/110/106/110/110/110/108/110/108/108/110`; suffix distinct pairs 106 → 108; equalized vocabulary banks 108/108/105/106/104/102 → 110/110/107/108/106/104. Five-letter words 131 → 133; visual symbols 114 → 116; broad word-definition words/clues 214 → 216 each; contextual definition words/clues 120 → 122 each; instrument terms/uses 120 → 122 each (122 distinct pairs; pre-existing duplicate literal entries retained); people/object pools 110 → 112 each; game symbols/colors 108 → 110 each; negative-prefix roots 110 → 112; part-of-speech entries 111 → 113 (110 → 112 observed distinct pairs; historical noun duplicate retained); adjective-degree entries 108 → 110 (103 → 105 observed unique tuples; historical duplicates preserved); syllable pools 58 → 60 groups each (180 unique words); tense bank 106 → 108; study activities 30 → 32; declaration templates 152 → 154; certainty invitations 66/66/68/68 → 68/68/70/70; mixed classification inventory 6,584 → 6,700 unique literals (58 open groups 110 → 112; two 50 and two 52 finite domains unchanged; 62 categories). Parameter domain `a` extends from `Next(6, 98)` through `Next(6, 102)` (values 6–101); procedural route maximum extends from 164 through 168. Cabinet practice cards remain 58 fixed supported vanilla IDs. Justified corrections in source: repaired the malformed closing classification line from the prior pass; expanded family 570 glossary from 12 to 24 entries while retaining originals; replaced two duplicate exit templates with new wording while retaining originals once so all 154 templates are distinct.
- **Theme: 2 complete families plus 12 historical remediations:** Harbor lantern ledger and Cedar ink almanac each add 8 phase-named explicit appearances with 8 distinct subdivisions and valid contrast. Twelve historical families each acquire 7 individually designed companions: Blueberry velvet dusk, Brick copper dusk, Cypress shadow dusk, Apricot soda paper, Spearmint enamel, Ultraviolet milkglass, Red laser console, Sapphire instrument night, Black forest phosphor, Ochre library dusk, Obsidian circuit and Alabaster blueprint. Authored palettes 2,392 → 2,408; named families 1,373 → 1,375; total palettes 10,984 → 11,000; each permanent phase 2,746 → 2,750; each subdivision 1,373 → 1,375; reviewed companions 4,000 → 4,084; automatic legacy companions 4,592 → 4,508; generated companions remain 8,592. All 6,492 explicit authored and reviewed color tuples are unique; changed/new minimum contrast 4.5403327907:1 and full catalogue minimum 4.5028075307:1. This is source calculation only, not WPF rendering evidence.
- **Independent UX: 18 improvements across history window, group picker and application catalogue:**
  1. `FocusHistoryWindow.cs` Auto-refresh checkbox — accessible name and state-aware help explain that toggling changes view refresh only.
  2. `FocusHistoryWindow.cs` Reverse sort order checkbox — accessible name and state-aware help explain the filter refresh and ordering-only scope.
  3. `FocusHistoryWindow.cs` Page position label — accessible name, help text and polite live region announce page changes.
  4. `FocusHistoryWindow.cs` First/Previous/Next/Last page buttons — accessible help states keyboard shortcuts and view-only paging.
  5. `FocusHistoryWindow.cs` Delete history and Refresh buttons — explicit accessible names and refined tooltip/help explain confirmation, preserved checklists, current-recording stop and unchanged automatic refresh.
  6. `FocusHistoryWindow.cs` Close button — tooltip, accessible name and help state Escape closes, stops automatic view refresh and changes no saved record, session or task.
  7. `WorkspaceGroupPicker.cs` Selected resource preview count — accessible name, tooltip and help explain preview-only filtering.
  8. `WorkspaceGroupPicker.cs` Existing groups shown count — accessible name, tooltip and help add keyboard selection guidance and view-only scope.
  9. `WorkspaceGroupPicker.cs` Move impact preview — accessible name, tooltip and help clarify that assignment requires explicit confirmation.
  10. `WorkspaceGroupPicker.cs` New group name field — tooltip and help explain exact-match selection, distinct similar names, explicit creation and blank-text behavior.
  11. `WorkspaceGroupPicker.cs` New group validation hint — accessible name, tooltip and help explain validation guidance and that it changes nothing by itself.
  12. `WorkspaceGroupPicker.cs` Action feedback text — accessible name, tooltip and help cover copy/locate/draft feedback and explicit confirmation boundary.
  13. `ApplicationCatalogWindow.cs` Catalogue results list — accessible help covers arrow keys, Ctrl+Home/End, Enter/double-click, row menu and no-launch guarantee.
  14. `ApplicationCatalogWindow.cs` Reset filters button — accessible name, tooltip and help explain what resets and that nothing launches or saves.
  15. `ApplicationCatalogWindow.cs` Category coverage text — tooltip and polite live region announce coverage changes.
  16. `ApplicationCatalogWindow.cs` Catalogue tools menu/menu item — accessible names, tooltip and help explain the private temporary shortlist and no-launch/no-certification scope.
  17. `ApplicationCatalogWindow.cs` Selected application details — tooltip and polite live region announce read-only selection details.
  18. `ApplicationCatalogWindow.cs` Selection-dependent actions — `WorkspacePicker.SetActionState` preserves exact enabled conditions while adding richer enabled/disabled tooltips and help.
- **Tests and documentation:** `Tests/FocusTasks.Tests.csproj` links `WorkspaceDiagnostics.cs`. `Tests/Program.cs` updates every puzzle/pool/classification/template/certainty/theme count, adds the 574–582 diversity and Skip(574).Take(9) group-cycle check, new theme family/remediation assertions, and pure tests for redacted diagnostic sections/selective composition, performance sample validation/formatting/limits, and offline readiness rows/redaction/no-probing boundaries. Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide. Proposal counts are 71 awaiting Windows, 0 partial and 29 unassessed; independent feature UX-DIAGNOSTICS-001 brings independent features to 40. Source-only checks cover JSON parse and ledger invariants, UTF-8/conflict markers, raw-string-aware balanced C# delimiters, project-file XML parse, handler/menu/dashboard/command wiring, source puzzle/theme/pool/classification counts and uniqueness, theme contrast and tuple uniqueness, tests/docs count sync and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Workspace settings roadmap pass · proposals 038, 053 and 092

This source-only pass follows `6e83e6e` on `review/native-titlebar-compatibility`. It implements P1 proposal 038 (Focus profile presets), P1 proposal 053 (Settings comparison) and P2 proposal 092 (Responsive layout simulator), now awaiting Windows validation, plus independent feature UX-WORKSPACESETTINGS-001 for the new helpers and 18 independent progress-window, tab-manager and cabinet-workshop UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `WorkspaceSettingTools.cs` adds pure settings helpers with no WPF dependency: `WorkspaceSettingKey` and `WorkspaceSettingValues` catalogue 51 workspace settings with reader-facing categories, labels, display formatting and single-key copy from saved or default snapshots; `WorkspaceSettingComparisonRow` and `WorkspaceSettingsComparison` build current/saved/default rows, literal trimmed case-insensitive filtering, scoped restore that copies only selected keys, and Markdown differences limited to rows differing from saved; `WorkspaceProfile`, `WorkspaceProfileChange` and `WorkspaceProfiles` define reading, writing, coding, research and revision presentation-only presets with preview changes and apply logic limited to explicit presentation keys; `WorkspaceLayoutPreviewResult` and `WorkspaceLayoutPreview` evaluate representative controls, spacing and overflow markers for simulated width, zoom and density with explicit preview-only limits.
- `WorkspacePreferencesWindow.cs` adds the `Review` settings page and a `Profiles, compare & preview` tab (Ctrl+8), available from Find actions and notebook settings. Settings comparison provides a filter field, multi-select rows showing draft/saved/default values, copy differences and scoped restore to saved or defaults. Focus profile presets preview every presentation change and apply only to the draft, with an Undo last preset action restoring the pre-apply draft; theme colors, typography, personal font overrides, keybindings, behavior, history, restrictions and personalization stay untouched. The responsive layout simulator uses width/zoom/density choices, representative controls and overflow markers in a model-only viewport, never resizes the real workspace or a foreign app and persists nothing. All actions keep the existing Save/Cancel draft boundary and live preview.
- `MainWindow.CommandCenter.cs` and `MainWindow.NotebookWorkspace.cs` add direct Find actions and notebook settings menu entries for settings comparison, focus profiles and responsive layout preview; existing entry points and handlers remain unchanged.
- **Preserved behavior:** no restrictions, history consent, keybindings, personal palette or typography overrides, task data, checkpoints, recovery, exit or milestone behavior changed. Profiles are layered presentation presets only; comparison restore is scoped and remains a draft until Save.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 565–573), one per category:** Locker row remainder, Drop first and fourth letters, Middle-three alphabet cipher, Reading order first step, Three-symbol repeat pattern, Glossary synonym recall, Below-threshold suit count, Wordle yellow letter count and Two-dice minimum outcome count. Stable IDs 565 → 574; selectable families 549 → 558; nine groups 61 → 62 each. Each expandable curated bank gains two distinct pairs: the 19 curated pool checks move 106/106/106/106/104/103/105/104/105/106/102/106/106/106/104/106/104/104/106 → 108/108/108/108/106/105/107/106/107/108/104/108/108/108/106/108/106/106/108; suffix distinct pairs 104 → 106; equalized vocabulary banks 106/106/103/104/102/100 → 108/108/105/106/104/102. Five-letter words 129 → 131; visual symbols 112 → 114; expanded word-definition pool 212 → 214; contextual and instrument banks 118 → 120 each; people and object pools 108 → 110 each; game symbols and colors 106 → 108 each; negative-prefix roots 108 → 110; part-of-speech entries 109 → 111 (108 → 110 observed distinct question/answer pairs; historical noun duplicate retained); adjective-degree entries 106 → 108 (101 → 103 observed unique tuples; historical duplicates preserved); syllable pools 56 → 58 groups each; tense bank 104 → 106; study activities 28 → 30; ordinary declaration templates 150 → 152; certainty invitation strings 62/62/64/64 → 66/66/68/68; mixed classification inventory 6,468 → 6,584 unique literals (58 open groups 108 → 110; two 50 and two 52 finite domains unchanged). Parameter domain `a` extends from `Next(6, 94)` through `Next(6, 98)` (values 6–97); procedural route maximum extends from 160 through 164. Cabinet practice cards remain 58 fixed supported vanilla IDs. All 26 curated banks gained two distinct question/answer pairs each and inserted single-line choice sets with unique choices and one occurrence of the answer.
- **Theme: 2 complete families plus 12 historical remediations:** Juniper ferry almanac and Copper plum archive each add 8 phase-named explicit appearances with 8 distinct subdivisions and valid contrast. Twelve historical families each acquire 7 individually designed companions: Indigo blacklight, Bluebell ash dawn, Fern forest dusk, Chilled lavender milk, Tangerine cream print, Spring jade paper, Black cherry laser, Midnight gold console, Pacific midnight glass, Mauve clay dawn, Golden linen dawn and Frosted aquamarine dawn. Authored palettes 2,376 → 2,392; named families 1,371 → 1,373; total palettes 10,968 → 10,984; each permanent phase 2,742 → 2,746; each subdivision 1,371 → 1,373; reviewed companions 3,916 → 4,000; automatic legacy companions 4,676 → 4,592; generated companions remain 8,592. All 6,392 explicit authored and reviewed color tuples are unique; changed/new minimum contrast 4.6321466380:1 and full catalogue minimum 4.5028075307:1. This is source calculation only, not WPF rendering evidence.
- **Independent UX: 18 improvements across progress window, tab manager and cabinet workshop:**
  1. `FocusProgressWindow.cs` Focus tools tabs — accessible help explains tab navigation and the Save/Cancel draft boundary.
  2. `FocusProgressWindow.cs` Goal count controls — accessible names, help and tooltips explain decrement, increment, reset and restore-saved behavior.
  3. `FocusProgressWindow.cs` Workload adjustment field and apply button — accessible names/help/tooltips explain draft-only adjustment preview and explicit application.
  4. `FocusProgressWindow.cs` Gentle check-in reminder selector — name, help and tooltip explain optional nonmodal reminders.
  5. `FocusProgressWindow.cs` Checklist entry and actions — accessible names/help/tooltips and live-region labeling explain entry, add, reset ticks and remove-checked behavior.
  6. `FocusProgressWindow.cs` Save checkpoint and Cancel — explicit accessible names/help/tooltips preserve save/cancel semantics.
  7. `WorkspaceTabManager.cs` View-state filter — accessible name, help and tooltip explain view-only filtering.
  8. `WorkspaceTabManager.cs` Toolbar-visibility filter — accessible name, help and tooltip clarify that it does not hide or show tabs.
  9. `WorkspaceTabManager.cs` Resource-group filter — accessible name, help and tooltip explain view-only group filtering.
  10. `WorkspaceTabManager.cs` Resource-type filter — accessible name, help and tooltip explain view-only filtering.
  11. `WorkspaceTabManager.cs` Sort selector — accessible name, help and tooltip clarify sorting does not reorder the toolbar.
  12. `WorkspaceTabManager.cs` Selection hint and action feedback — accessible names/help and polite live regions explain selection and action outcomes.
  13. `CabinetWorkshopWindow.cs` Card editor grid — accessible name and help explain row/lane navigation and keyboard controls.
  14. `CabinetWorkshopWindow.cs` Preview surface — tooltip and expanded help clarify read-only preview and no combat launch.
  15. `CabinetWorkshopWindow.cs` Combat explanation — help, tooltip and polite live-region setting describe board updates.
  16. `CabinetWorkshopWindow.cs` Lock checkboxes — dynamic help/tooltip identify card, lock state and workshop-only scope.
  17. `CabinetWorkshopWindow.cs` Undo, Reset and Clear buttons — explicit accessible names and tooltips preserve existing help.
  18. `CabinetWorkshopWindow.cs` Copy layout, Open/Save .pdef, Use this board and Close buttons — explicit accessible names and tooltips preserve existing help.
- **Tests and documentation:** `Tests/FocusTasks.Tests.csproj` links `WorkspaceSettingTools.cs`. `Tests/Program.cs` updates every puzzle/pool/classification/template/certainty/theme count, adds the 565–573 diversity and answer-contract loop, the Skip(565).Take(9) balance-cycle check, new theme family/remediation assertions, and pure tests for settings comparison rows/filtering/scoped restore/Markdown, profile preview/application/personalization preservation, and responsive layout preview bounds/overflow markers/validation note. Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide. Proposal counts are 68 awaiting Windows, 0 partial and 32 unassessed; independent feature UX-WORKSPACESETTINGS-001 brings independent features to 39. Source-only checks cover JSON parse and ledger invariants, UTF-8/conflict markers, raw-string-aware balanced C# delimiters, project-file XML parse, handler/menu/dashboard/command wiring, source puzzle/theme/pool/classification counts and uniqueness, theme contrast and tuple uniqueness, tests/docs count sync and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Progress details roadmap pass · proposals 020, 084 and 085

This source-only pass follows `7a73c69` on `review/native-titlebar-compatibility`. It implements P2 proposal 020 (Subtasks and dependencies), P2 proposal 084 (Progress correction ledger) and P1 proposal 085 (Milestone notes), now awaiting Windows validation, plus independent feature UX-PROGRESSDETAILS-001 for the new helpers and 18 independent workspace-preferences, history-window and palette-picker UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `ProgressDetails.cs` adds pure optional task-progress helpers separate from the original `FocusStep[]`: `ChecklistSubtask` (fresh identity, one original checklist anchor index and checklist text snapshot, optional same-step parent, trimmed nonempty description, optional checked state, prerequisite identities, ordering), `ChecklistSubtaskView` (nested/flat row projection with depth, prerequisite labels, anchor availability and summary), `ProgressCorrection` (recorded deliberate target/completed change, required reason, capture time, change line, summary and guarded undo), `MilestoneNote` (acknowledged reached milestone key/label, optional annotation, optional notebook page identity/title snapshot, capture time and summary/link label) and `ProgressDetails` (`Empty`, validation, `TryAddSubtask`/`TryEditSubtask`/`ToggleSubtask`/`TryMoveSubtask`/`TryRemoveSubtask`, cycle and prerequisite-reference checks, `Flatten` with stale-anchor reporting, `TrySetCorrectionLedger`, `TryAddCorrection`/`TryDeleteCorrection`/`ClearCorrections`/`TryUndoCorrection`, `MilestoneOffers`, `TrySaveMilestoneNote`/`TryDeleteMilestoneNote`, `SameAs`).
- `ProgressDetailsStore.cs` adds partial `FocusLocalStore` methods `LoadProgressDetails`/`SaveProgressDetails` using task-local `progress-details-v1.json` with read-without-file-creation, full validity checks, atomic write, `.bak` backup copy, stale-snapshot comparison and task isolation. Original checklist data is never rewritten.
- `MainWindow.ProgressDetails.cs` adds `ProgressDetailsSection` and the `Progress details` dialog with three tabs: Subtasks and dependencies (expandable anchors, nested expanders, compact flat view, prerequisite checkboxes, Add/Edit/Remove/Check, Alt+Up/Alt+Down and button sibling reorder, live status), Corrections (explicit opt-in preference, ledger list, record with draft target/completed and required reason, guarded undo, delete, clear, draft progress preview) and Milestones (reached offers in existing wording, optional annotation, optional notebook page link including default page, save/edit/delete). Save writes details and any recorded correction to the active task checkpoint/history; Cancel discards all draft changes; task/session changes close without saving. All three features are wired in `MainWindow.CommandCenter.cs`, `MainWindow.DashboardExtras.cs`, `MainWindow.WriterTools.cs` and `MainWindow.NotebookWorkspace.cs` without changing session, restriction, exit, recovery or milestone logic.
- **Preserved behavior:** existing handlers, persistence, validation, save/cancel, selection, discovery, recovery, focus milestones and voluntary continuation behavior are unchanged. Subtask completion is allowed out of order and never gates checking or breaks; prerequisites are informational labels with cycle prevention only.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 556–564), one per category:** Tray cell remainder, Middle letter advance, Odd-position alphabet shift, Workshop follow-up weekday, Diagonal symbol grid, Definition term recall, Rank gap count, Repeated-letter surplus tally and Take-away winning position. Stable IDs 556 → 565; selectable families 540 → 549; nine groups 60 → 61 each. Each expandable curated bank gains two distinct pairs: the 19 curated pool checks move 104/104/104/104/102/101/103/102/103/104/100/104/104/104/102/104/102/102/104 → 106/106/106/106/104/103/105/104/105/106/102/106/106/106/104/106/104/104/106; suffix distinct pairs 102 → 104; equalized vocabulary banks 104/104/101/102/100/98 → 106/106/103/104/102/100. Five-letter words 127 → 129; visual symbols 110 → 112; broad words and definitions 210 → 212 each; contextual and instrument banks 116 → 118 each; people and object pools 106 → 108 each; game symbols and colors 104 → 106 each; negative-prefix roots 106 → 108; part-of-speech entries 107 → 109 (106 → 108 observed distinct question/answer pairs; the historical noun duplicate is retained); adjective-degree entries 104 → 106 (99 → 101 observed unique tuples; historical duplicates preserved); syllable pools 54 → 56 groups each; tense bank 102 → 104; study activities 26 → 28; ordinary declaration templates 148 → 150; certainty invitation strings 60/60/62/62 → 62/62/64/64; mixed classification inventory 6,352 → 6,468 unique literals (58 open groups 106 → 108; two 50 and two 52 finite domains unchanged). Parameter domain `a` extends from `Next(6, 90)` through `Next(6, 94)` (values 6–93); procedural route maximum extends from 156 through 160. Cabinet practice cards remain 58 fixed supported vanilla IDs. All 26 curated banks gained two distinct question/answer pairs each and inserted single-line choice sets with unique choices and one occurrence of the answer.
- **Theme: 2 complete families plus 12 historical remediations:** Cobalt greenhouse index and Rosewood observatory itinerary each add 8 phase-named explicit appearances with 8 distinct subdivisions and valid contrast. Twelve historical families each acquire 7 individually designed companions: Pine lake dusk, Pink salt paper, Lemon ice enamel, Blue chalk copy, Plum noir screen, Green phosphor shell, Peach fog dawn, Tarnished turquoise dawn, Raisin ink dusk, Cinnamon clay dusk, Obsidian jade ledger and Mint ceramic ledger. Authored palettes 2,360 → 2,376; named families 1,369 → 1,371; total palettes 10,952 → 10,968; each permanent phase 2,738 → 2,742; each subdivision 1,369 → 1,371; reviewed companions 3,832 → 3,916; automatic legacy companions 4,760 → 4,676; generated companions remain 8,592. All 6,292 explicit authored and reviewed color tuples are unique; changed/new minimum contrast 5.0276486711:1 and full catalogue minimum 4.5028075307:1. This is source calculation only, not WPF rendering evidence.
- **Independent UX: 18 improvements across workspace preferences, history and palette picker:**
  1. `WorkspacePreferencesWindow.cs` Copy live preview summary button — accessible name, tooltip and help explain that the summary covers the current draft phase, polarity, contrast, comfort, zoom, dependencies and changed sections without saving and that Save is still required.
  2. `WorkspacePreferencesWindow.cs` Use theme typography checkbox — accessible name, tooltip and help explain draft inclusion, retained personal overrides and Save/Cancel behavior.
  3. `WorkspacePreferencesWindow.cs` Auto-fit control — accessible name, tooltip and help explain draft-only fit behavior, retained settings and explicit Save.
  4. `WorkspacePreferencesWindow.cs` Notebook spelling checkbox — accessible name, tooltip and help explain its draft scope and save requirement.
  5. `WorkspacePreferencesWindow.cs` Plain preview checkbox — accessible name, tooltip and help explain the view-only/draft preview effect and unchanged saved content.
  6. `WorkspacePreferencesWindow.cs` Cancel button — accessible name, tooltip and help explain closing without applying draft changes and preserving accepted settings.
  7. `FocusHistoryWindow.cs` Numeric progress filter — accessible name, tooltip and help explain target/reached/below/no-target semantics, zero-target handling and view-only filtering.
  8. `FocusHistoryWindow.cs` Checklist status filter — accessible name, tooltip and help explain any/all/open/none semantics, empty checklists and unchanged saved records.
  9. `FocusHistoryWindow.cs` Minimum recorded non-break time filter — accessible name, tooltip and help explain the recorded-time interval, non-activity labeling and conflict behavior.
  10. `FocusHistoryWindow.cs` Time-of-day filter — accessible name, tooltip and help explain local-time ranges and view-only matching.
  11. `FocusHistoryWindow.cs` Day-of-week filter — accessible name, tooltip and help explain weekday selection and unchanged saved records.
  12. `FocusHistoryWindow.cs` Swap filter bounds button — accessible name, tooltip and help explain exchanging range limits without altering saved records.
  13. `WorkspacePalettePicker.cs` Current draft theme summary — accessible name, help, tooltip and polite live setting explain draft preview state, contrast, polarity, typography and that workspace settings Save applies changes.
  14. `WorkspacePalettePicker.cs` Show family button — accessible name, tooltip and help explain family filtering/preview without applying a palette.
  15. `WorkspacePalettePicker.cs` Clear family button — accessible name, tooltip and help explain clearing only the family filter and keeping the saved theme.
  16. `WorkspacePalettePicker.cs` Family summary — accessible name, tooltip, help and polite live setting explain matching family counts and preview-only scope.
  17. `WorkspacePalettePicker.cs` Cards panel — tooltip and help explain card selection/focus navigation, preview-only behavior and Save/Cancel semantics.
  18. `WorkspacePalettePicker.cs` Created card button — help and tooltip explain keyboard focus, preview behavior and that creating a card changes no saved settings.
- **Tests and documentation:** `Tests/FocusTasks.Tests.csproj` links `ProgressDetails.cs` and `ProgressDetailsStore.cs`. `Tests/Program.cs` updates every puzzle/pool/classification/template/certainty/theme count, adds the 556–564 diversity and answer-contract loop, the Skip(556).Take(9) balance-cycle check, new theme family/remediation assertions, and pure tests for nested subtasks, validation, same-anchor parent rules, sibling reorder and edge failures, cycle rejection, out-of-order completion, stale anchors, removal protection and untouched original checklist; correction opt-in, required reason, unique identity, invalid values, minimum conflicts, ledger-disable protection, guarded undo safety, delete/clear; milestone offers, blank-note and linked page acknowledgement, duplicate/link validation, removed page reporting and deletion; and task-local store read-absence, round trip, array comparison, isolation, backup copy, stale-snapshot rejection and invalid-snapshot rejection. Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide. Proposal counts are 65 awaiting Windows, 0 partial and 35 unassessed; independent feature UX-PROGRESSDETAILS-001 brings independent features to 38. Source-only checks cover JSON parse and ledger invariants, UTF-8/conflict markers, raw-string-aware balanced C# delimiters, project-file XML parse, handler/menu/dashboard/command wiring, source puzzle/theme/pool/classification counts and uniqueness, theme contrast and tuple uniqueness, tests/docs count sync and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Planning and review roadmap pass · proposals 081, 083 and 089

This source-only pass follows `80a2ada` on `review/native-titlebar-compatibility`. It implements P1 proposal 081 (Weekly task planning board), P2 proposal 083 (Estimated versus actual review) and P2 proposal 089 (End-of-day review sheet), now awaiting Windows validation, plus independent feature UX-PLANNINGREVIEW-001 for the new helpers and 18 independent task-configuration, task-selection and running-window-picker UX improvements. It pays one complete ordinary tax set across puzzles, pools, themes and independent UX. A proactive source review confirmed that the part-of-speech bank has 107 entries but 106 distinct question/answer pairs because the existing noun sentence "The [compass] pointed north." already appeared twice at HEAD; all entries are kept and tests/docs now use the observed 106 distinct pairs. No `.NET` SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `WeeklyPlanning.cs` adds pure local planning helpers: `WeeklyAssignment` (stable identity, trimmed required title, optional exact task association, calendar date, normalized Low/Normal/High priority; `IsValid`, `DateLabel`, `Label`, `MarkdownLine`) and `WeeklyPlanning` (`Create`, `Edit`, `Move`, `ValidBoard`, `SameAssignment`, `SameBoard`, `Summary`, `Markdown`, `NormalizePriority`, `Priorities`, `MaximumTextLength`). Orders and edits are explicit drafts; nothing allocates time, launches, times or switches tasks.
- `EstimateReview.cs` adds `EstimateReviewResult` and `EstimateReview.Summarize`, reading only the task's entered remaining-time estimate and existing opted-in local session records. Task matching ignores case and outer whitespace; breaks clamp to recorded elapsed; unreadable file counts, unfinished checkpoint counts, unset estimates, no-session wording and more/less/equal comparison text are explicit and non-judgmental. Elapsed time is labeled as elapsed rather than measured work; no tracking, file writes, scoring or task/session changes occur.
- `EndOfDayReview.cs` adds `EndOfDayEntry` (`HasData`) and `EndOfDayReview` (`Build`, `EntryMarkdown`), formatting selected local task snapshots as copyable Markdown with progress, minimum viable progress, additional objectives, past-due/localtime deadline, entered estimate (never measured elapsed), checklist completion, next-action fallback to the first unchecked step, read-error notes and explicit no-grading/no-save wording.
- `PlanningReviewStore.cs` adds partial `FocusLocalStore` methods `LoadWeeklyPlanning`/`SaveWeeklyPlanning` using shared task-independent `weekly-planning-v1.json` with read-without-file-creation, valid unique-identity checks, atomic write, `.bak` backup copy and stale-snapshot rejection.
- `MainWindow.PlanningReview.cs` adds `ShowWeeklyPlanningBoard` (list, add/edit/remove, move buttons and Alt+Up/Alt+Down, Today/Tomorrow shortcuts, live summary, explicit Save board/Cancel and live feedback), `ShowEstimateReview` (read-only comparison details, Copy review, Close) and `ShowEndOfDayReview` (configured task checklist, Select all/Clear selection, live read-only Markdown preview, Copy Markdown, local read-error note and Close). All three are wired in `MainWindow.CommandCenter.cs`, `MainWindow.DashboardExtras.cs`, `MainWindow.WriterTools.cs` and `MainWindow.NotebookWorkspace.cs` without changing session, exit, recovery or task data behavior.
- **Proactive finding:** `FocusExitPrompts.cs` part-of-speech bank retains one historical duplicate sentence that maps to the noun answer on both occurrences; the 107 entries expose 106 distinct question/answer pairs and tests/docs record those observed values honestly rather than removing historical content.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 547–555), one per category:** Stamp sheet remainder, Swap second and fifth letters, Vowel advance cipher, Shortest height chain, Central mirror cell, Music term match, Heart rank range remainder, Remove second and fourth letters and Nim turning move tally. Stable IDs 547 → 556; selectable families 531 → 540; nine groups 59 → 60 each. Each expandable curated bank gains two distinct pairs: 19 pool checks move 102/102/102/102/100/99/101/100/101/102/98/102/102/102/100/102/100/100/102 → 104/104/104/104/102/101/103/102/103/104/100/104/104/104/102/104/102/102/104; suffix 100 → 102; equalized vocabulary banks 102/102/99/100/98/96 → 104/104/101/102/100/98. Five-letter words 125 → 127; visual symbols 108 → 110; broad words and definitions 208 → 210 each; contextual and instrument banks 114 → 116 each; people and object pools 104 → 106 each; game symbols and colors 102 → 104 each; negative-prefix roots 104 → 106; part-of-speech entries 102 → 107 (104 → 106 observed distinct question/answer pairs; one historical noun duplicate retained); adjective-degree entries 102 → 104 (99 unique tuples; existing historical duplicates preserved); syllable pools 52 → 54 groups each; tense bank 100 → 102; study activities 24 → 26; ordinary declaration templates 146 → 148; certainty invitation strings 58/58/60/60 → 60/60/62/62; mixed classification inventory 6,236 → 6,352 unique literals (58 open groups 104 → 106; two 50 and two 52 finite domains unchanged). Parameter domain `a` extends from `Next(6, 86)` through `Next(6, 90)` (values 6–89); procedural route maximum extends from 152 through 156. Cabinet practice cards remain 58 fixed supported vanilla IDs. All 26 curated banks gained two distinct question/answer pairs each and inserted single-line choice sets with unique choices and one occurrence of the answer.
- **Theme: 2 complete families plus 12 historical remediations:** Tidal glasshouse ledger and Apricot dusk scriptorium each add 8 phase-named explicit appearances with distinct subdivisions and valid contrast. Twelve historical families each acquire 7 individually designed companions: Spruce tide dusk, Icy peach glass, Lime sorbet sheet, Ultramarine milk, Deep aubergine radio, Amber CRT, Dark ocean teal, Dusty salmon dawn, Lavender zinc dawn, Mint stone dawn, Grape velvet dusk and Rust brick dusk. Authored palettes 2,344 → 2,360; named families 1,367 → 1,369; total palettes 10,936 → 10,952; each permanent phase 2,734 → 2,738; each subdivision 1,367 → 1,369; reviewed companions 3,748 → 3,832; automatic legacy companions 4,844 → 4,760; generated companions remain 8,592. All 6,192 explicit authored and reviewed color tuples are unique; changed/new minimum contrast 4.5068021:1 and full catalogue minimum 4.5028075:1. This is source calculation only, not WPF rendering evidence.
- **Independent UX: 18 improvements across task configuration, task selection and running-window picker:**
  1. `Choose A Task.xaml.cs` Task search — tooltip and accessible help explain configured-name search, Enter/Down moving to the task list, Escape clearing text and explicit confirmation before starting.
  2. `Choose A Task.xaml.cs` Task list — tooltip explains review-only selection, filter preservation of a visible selection and that filtering never selects an unrelated task or starts a session.
  3. `Choose A Task.xaml.cs` Preview toggle — dynamic accessible name, help and tooltip describe narrow-layout pane switching while preserving selection, filters and display-name draft.
  4. `Choose A Task.xaml.cs` Session relationship preview — accessible name, state-dependent help, tooltip and polite live setting explain same-task return versus switch confirmation that Cancel cancels.
  5. `Choose A Task.xaml.cs` Confirm button — accessible name names the selected task; help and tooltip explain disabled no-selection state, new session, same-task return and switch confirmation semantics.
  6. `Choose A Task.xaml.cs` Preview tool summary — accessible name, dynamic help and tooltip describe read-only web/desktop tool counts without loading or launching anything.
  7. `RunningWindowPicker.cs` Matching windows list — help and tooltip explain multi-selection, arrow/Ctrl/Shift use, row context menu and that selection changes nothing until explicit confirmation.
  8. `RunningWindowPicker.cs` Read-only executable identity — help explains that reading the filename/full path launches or attaches nothing.
  9. `RunningWindowPicker.cs` Window discovery status — accessible name, help and tooltip describe matching/visible/selected/process counts and errors updating only after filter or explicit refresh.
  10. `RunningWindowPicker.cs` Selection and clipboard tools expander — accessible name, help and tooltip explain expandable selection/copy helpers and unchanged process/window state.
  11. `RunningWindowPicker.cs` Window picker action feedback — accessible name, help and tooltip describe copy/filter/search/selection/refresh feedback with no activation or attachment.
  12. `RunningWindowPicker.cs` Last-refresh region — adds polite live setting and tooltip explaining explicit refresh time and appeared/disappeared counts with no automatic discovery.
  13. `TaskConfigurationWindow.cs` CSV format guidance heading — accessible name, help and tooltip explain legacy task-per-line CSV, quoting and that editing never launches tasks.
  14. `TaskConfigurationWindow.cs` CSV draft action feedback — adds accessible help and tooltip for copy/restore/wrap/draft messages and that nothing writes until Save tasks.
  15. `TaskConfigurationWindow.cs` Draft summary — dynamic accessible help reports line/character counts, whether text matches loaded content and that updates are live without saving.
  16. `TaskConfigurationWindow.cs` Validate button — accessible name "Validate draft without saving" matches existing validation-only help and shortcuts.
  17. `TaskConfigurationWindow.cs` Save tasks button — accessible name "Save valid CSV tasks" matches existing validation/atomic-save help and no-write-on-error contract.
  18. `TaskConfigurationWindow.cs` Wrap long CSV lines — dynamic tooltip and accessible help for on/off states, horizontal scrolling and Alt+Z, noting that view wrapping changes no saved text or validation.
- **Tests and documentation:** `Tests/FocusTasks.Tests.csproj` links `WeeklyPlanning.cs`, `EstimateReview.cs`, `EndOfDayReview.cs` and `PlanningReviewStore.cs`. `Tests/Program.cs` updates every puzzle/pool/classification/template/certainty/theme count, adds the 547–555 diversity and answer-contract loop, the Skip(547).Take(9) balance-cycle check, new theme family/remediation assertions, and pure tests for weekly planning create/edit/move/validation/summary/Markdown plus store round trip, backup, stale and invalid-file checks; estimate review filtering, clamping, unset/no-session wording and no-score labels; and end-of-day selected-task Markdown, minimum progress, objectives, past-due deadline, checklist next-action fallback, open-ended progress, read errors and empty selection. Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide. Proposal counts are 62 awaiting Windows, 0 partial and 38 unassessed; independent feature UX-PLANNINGREVIEW-001 brings independent features to 37. Source-only checks cover JSON parse and ledger invariants, UTF-8/conflict markers, raw-string-aware balanced C# delimiters, project-file XML parse, handler/menu/dashboard/command wiring, source puzzle/theme/pool/classification counts and uniqueness, theme contrast and tuple uniqueness, tests/docs count sync and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Reading sources roadmap pass · proposals 005, 016 and 018

This source-only pass follows `abddd84` on `review/native-titlebar-compatibility`. It implements P2 proposal 005 (Passage comments), P2 proposal 016 (Source comparison) and P2 proposal 018 (Research export bundle), now awaiting Windows validation, plus independent feature UX-READINGSOURCES-001 for the new helpers and 18 independent history, executable-picker and palette-picker UX improvements. It pays the required balanced puzzle (9 families plus pool expansion), theme (2 new complete families plus 12 historical remediations) and independent UX (18 improvements) taxes. A proactive check found a pre-existing duplicate family name at IDs 517 and 535 that would fail the distinct-name test; ID 535 is corrected to "Red cards after discards" without changing its answer or any earlier family. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `PassageComments.cs` adds pure task-local models and helpers with no page-source or automatic-extraction side effects: `PassageComment` (stable identity, notebook page identity, normalized optional heading anchor, exact excerpt locator, trimmed private note, resolved state and capture time), `PassageCommentMarker` (verified line, stale flag, glyph and accessible label) and `PassageComments` (`Create`, `Edit`, `SetResolved`, `Filter`, `Summary`, `Locate`, `IsStale`, `Markers`, `ExportMarkdown`, `SameComment`, `SameDeck`, `ValidDeck`). Editing changes only the note and resolved/reopen stays reversible; stale saved pages, headings or excerpts are reported without selecting stale text; Markdown export is explicit and excludes resolved/unselected comments by default.
- `ReadingSourcesStore.cs` adds partial `FocusLocalStore` methods `LoadPassageComments`/`SavePassageComments` (`passage-comments-v1`) with read-without-file-creation, duplicate-identity validation, backup copy, stale-snapshot rejection and atomic write so each task keeps independent comments.
- `SourceComparison.cs` adds `SourceComparisonChange`, `SourceComparisonResult` and `SourceComparison` (`Compare`, `TryReadLocalText`, `LineCount`, `Decorate`, `ChangedLines`) using the shared exact-line `NotebookDifference.Compare` algorithm. It preserves mixed CRLF/LF/CR endings and trailing-newline state, retains both originals, labels results as textual differences only, marks changed lines for presentation and reads only explicitly chosen local files with clear missing/binary errors.
- `ResearchExportBundle.cs` adds `ResearchExportResource`, `ResearchExportRequest`, `ResearchExportFile`, `ResearchExportBundleResult` and `ResearchExportBundle` (`Build`, `SafeSegment`, manifest schema `lockdown-research-export-v1`). It plans UTF-8 text entries with safe collision-free archive paths, SHA-256 checksums and manifest.json, builds ZIP bytes in memory, excludes cookies, browser storage, secrets, unrelated local files and private resource annotations, and includes passage comments only when explicitly checked.
- `MainWindow.ReadingSources.cs` adds the passage-comment review pane/editor with search, All/Open/Resolved filter, selection capture, resolve/reopen, jump-to-passage, remove and explicit draft Save/Cancel; the two-pane read-only source comparison dialog with active-page/selection/local-file loading, independent scroll, optional synchronized alignment, copy differences and narrow-width stacking; and the research export dialog with page/resource/category checkboxes, off-by-default comments option, destination chooser, live manifest preview and explicit ZIP export. `MainWindow.xaml` adds the narrow comment margin beside the primary editor; `MainWindow.NotebookOrientation.cs`, `MainWindow.NotebookWorkspace.cs`, `MainWindow.xaml.cs`, `MainWindow.WriterTools.cs`, `MainWindow.CommandCenter.cs` and `MainWindow.DashboardExtras.cs` wire commands, menus, margin refresh and state reset without changing session, exit or recovery behavior. No save, launch, restriction or recovery gate is added.
- **Proactive correction:** `FocusExitPrompts.cs` family ID 535 is renamed from duplicate "Red cards after removals" to "Red cards after discards", preserving ID 517, all prior question/answer content and dispatch order while restoring the distinct-family-name invariant tested by `Tests/Program.cs`.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 538–546), one per category:** Marker box remainder, First-three reversal, Alternating shift decode, Third-place chain, Wrapped up-left step, Cartography term match, Black suit removal, Remove third letter and Board track landing. Stable IDs 538 → 547; selectable families 522 → 531; nine groups 58 → 59 each. Each expandable curated bank gains two distinct pairs: 19 pool checks move 100/100/100/100/98/97/99/98/99/100/96/100/100/100/98/100/98/98/100 → 102/102/102/102/100/99/101/100/101/102/98/102/102/102/100/102/100/100/102; suffix 98 → 100; equalized vocabulary banks 100/100/97/98/96/94 → 102/102/99/100/98/96. Five-letter words 123 → 125; visual symbols 106 → 108; broad words and definitions 206 → 208 each; contextual and instrument banks 112 → 114 each; people and object pools 102 → 104 each; game symbols and colors 100 → 102 each; part-of-speech and negative-prefix roots 102 → 104 each; adjective-degree entries 100 → 102 (97 unique tuples; existing historical duplicates preserved); syllable pools 50 → 52 groups each; tense bank 98 → 100; study activities 22 → 24; ordinary declaration templates 144 → 146; certainty invitation strings 56/56/58/58 → 58/58/60/60; mixed classification inventory 6,120 → 6,236 unique literals (58 open groups 102 → 104; two 50 and two 52 finite domains unchanged). Parameter domain `a` extends from `Next(6, 82)` through `Next(6, 86)` (values 6–85); procedural route maximum extends from 148 through 152. Cabinet practice cards remain 58 fixed supported vanilla IDs. All 26 curated banks gained two distinct question/answer pairs each and inserted single-line choice sets with unique choices and one occurrence of the answer.
- **Theme: 2 complete new eight-appearance families and 12 historical remediations.** New complete families: **Cedar observatory folio** and **Mulberry greenhouse journal** (16 authored palettes, 8 distinct subdivisions each). Remediated historical families with 7 individually reviewed companions each (84): Sage olive dusk, Chilled rose soda, Citrine glass sheet, Sprout green paper, Black orchid radio, Marine trench, Sangria cinema, Peach plaster dawn, Pale denim dawn, Jade porcelain dawn, Blackberry wine dusk and Sepia brass dusk. Authored palettes 2,328 → 2,344; named families 1,365 → 1,367; total appearances 10,920 → 10,936; each permanent phase 2,730 → 2,734; each fixed subdivision 1,365 → 1,367; reviewed companions 3,664 → 3,748; legacy companions 4,928 → 4,844. Generated companions remain 8,592. The 100 changed or new appearances pass all six text/accent-versus-surface contrast pairs with minimum 5.0370689:1; the full catalogue minimum remains 4.5028075:1. All 6,092 explicit authored and reviewed color tuples are unique; seed identities, ordering, fonts, aliases, subphase classification and Researcher mapping are unchanged.
- **Independent UX: 18 improvements across FocusHistoryWindow.cs, ExecutablePickerWindow.cs and WorkspacePalettePicker.cs.** No handler, binding, save, restore, selection, discovery or recovery semantics changed. Ledger:
  1. `FocusHistoryWindow.cs` History totals summary — accessible name and help distinguish matching/all recorded time, counts and that recorded time is not an activity measurement.
  2. `FocusHistoryWindow.cs` History status live region — accessible name and help describe active view, matching and saved counts, skipped files, live session and refresh state.
  3. `FocusHistoryWindow.cs` Filter validation message — accessible name and help explain reversed date ranges and conflicting duration limits while matching pauses and saved records stay unchanged.
  4. `FocusHistoryWindow.cs` History action feedback live region — accessible name and help describe copy, refresh, reset and delete outcomes.
  5. `FocusHistoryWindow.cs` Selected session summary — accessible name and help describe live row position, timing, progress and checklist details and clarify selection-only behavior.
  6. `FocusHistoryWindow.cs` Empty-state message — accessible name and help explain why rows are hidden and how to recover via filters, reset or recording.
  7. `FocusHistoryWindow.cs` Search fields selector — tooltip, accessible name and help explain which saved fields task search checks and that it is view-only.
  8. `FocusHistoryWindow.cs` Exact task selector — tooltip, accessible name and help explain exact-task filtering and that clearing keeps other filters without changing records.
  9. `ExecutablePickerWindow.cs` Matching executable paths list — initial and dynamic help describe arrow-key selection, Enter/double-click acceptance, row menu actions and that selection changes no files.
  10. `ExecutablePickerWindow.cs` Result actions expander — tooltip, accessible name, dynamic header ("selection available") and dynamic help explain available secondary actions and disabled states.
  11. `ExecutablePickerWindow.cs` Result filter box — dynamic tooltip/help with visible and discovered counts, active-filter state, Escape clearing and Alt+R reset guidance.
  12. `ExecutablePickerWindow.cs` Cancel button — tooltip and accessible help explain that Escape/cancel closes without changing files or applications.
  13. `WorkspacePalettePicker.cs` Theme gallery results — accessible name and help explain matching counts, visible range and empty-state guidance without applying or saving palettes.
  14. `WorkspacePalettePicker.cs` Theme subdivision counts — accessible name and help explain view-only subdivision grouping and that the draft is unchanged.
  15. `WorkspacePalettePicker.cs` Theme picker feedback live region — accessible name and help for preview, favorite, comparison and filter feedback and the Save requirement.
  16. `WorkspacePalettePicker.cs` Clear filters button — accessible name and state-dependent help explain view-only reset behavior and unchanged draft/saved settings.
  17. `WorkspacePalettePicker.cs` Top and bottom page labels — accessible names and help describe page position and that page changes never apply a palette.
  18. `WorkspacePalettePicker.cs` Theme gallery container — dynamic help gives current page/card count, empty-state guidance and arrow/Home/End/Ctrl+PageUp/PageDown/Enter navigation instructions.
- **Tests and documentation:** `Tests/FocusTasks.Tests.csproj` links `PassageComments.cs`, `SourceComparison.cs`, `ResearchExportBundle.cs` and `ReadingSourcesStore.cs`. `Tests/Program.cs` updates every puzzle/pool/classification/template/certainty/theme count, adds the 538–546 diversity and answer-contract loop, the Skip(538).Take(9) balance-cycle check, new theme family/remediation assertions, and pure tests for passage comment creation/editing/filtering/markers/stale detection/export/snapshots, source comparison/diff decoration/local reads, research export manifest/ZIP/exclusions/explicit comments, and task-local passage-comment storage with stale and backup checks. Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md`, `docs/POPUP_AUDIT.md`, `docs/ROADMAP_ACCEPTANCE.json` and this guide. Proposal counts are 59 awaiting Windows, 0 partial and 41 unassessed; independent feature UX-READINGSOURCES-001 brings independent features to 36. Source-only checks cover JSON parse and ledger invariants, UTF-8/conflict markers, raw-string-aware balanced C# delimiters, initializer comma and XML-doc scans, XAML XML parse, handler/menu wiring, source puzzle/theme/pool/classification counts, theme contrast and unique keys, tests/docs count sync and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Proactive warning-repair corrective ordinary-tax pass · follow-up to d7b07b8

This source-only corrective pass follows `d7b07b8` on `review/native-titlebar-compatibility`. A pre-commit warning review of every changed C# block, long data list, XAML control and documentation comment found duplicate consecutive XML documentation tags before `GenerateSecondCorrectionTaxBatch` and missing XML documentation on `GenerateCorrectionTaxBatch`. It also found that the previous certainty expansion added four strings per branch instead of two and that the adjective pool exposed 93 observed unique tuples after the previous pass rather than the documented 95. The fixes preserve all existing entries, restore substantive docs and reconcile source, tests and living docs. Because this is a corrective commit, it independently pays one complete ordinary tax set. No `.NET` SDK, Windows/WPF runtime, compilation, regression execution, packaging, CI or interactive UI validation was available here; all statements below are source inspection only.

### Warning and data corrections

- `FocusExitPrompts.cs`: split the duplicated XML documentation block so `GenerateSecondCorrectionTaxBatch` has one `<summary>`, `<param>` for `random` and `family`, and `<returns>` block, while `GenerateCorrectionTaxBatch` regains its original 511–519 documentation. No duplicate parameter tags remain before either method.
- `FocusExitPrompts.cs`: preserved all existing certainty invitations, added one question-and-advice pair per branch, and reconciled the documented/tested counts to 56/56/58/58 after identifying the earlier pass had added four strings per branch. `Tests/Program.cs` now expects 56 break-state and 58 active-work invitations per stage.
- `FocusExitPrompts.cs`: added two distinct adjective degrees to the 98-entry bank, reaching 100 entries and 95 observed unique tuples with all five historical duplicate pairs intact; tests and docs record the observed 95 rather than the previous inferred 95 from a 93-tuple source.
- `FocusExitPrompts.cs`: restored 77 missing commas between consecutive `new(...)` entries in the curated and equalized initializer lists (51 already present at HEAD; 26 in this pass's additions), eliminating CS1003/CS1525 syntax errors. Replaced five newly added duplicate question/answer pairs with fresh distinct entries (families 25, 47, 53, 83 and 88) so observed pool counts equal authored distinct pairs; the equalized bank observations are 100/100/97/98/96/94.
- `Tests/Program.cs`: added `FamilyGroups.Skip(529).Take(9)` balanced-cycle validation, 2,048-sample answer/uniqueness/diversity checks for IDs 529–537, updated every changed curated/pool/classification/template/certainty/theme count, and added assertions for Saffron harbor manual, Indigo ferry atlas and the 12 remediated families.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 529–537), one per category:** Remaining shelf space, Drop second letter, Backward-shift alphabet decode, Last in queue deduction, Wrapped lance offset step, Archive term definition, Red cards after removals, Last letter to front and Three-turn token remainder. Stable IDs 529 → 538; selectable families 513 → 522; nine groups 57 → 58 each. Each expandable curated bank gains two distinct pairs: 19 pool checks move 98/98/98/98/96/95/97/96/97/98/94/98/98/98/96/98/96/96/98 → 100/100/100/100/98/97/99/98/99/100/96/100/100/100/98/100/98/98/100; suffix 96 → 98; equalized vocabulary banks 98/98/95/96/94/94 → 100/100/97/98/96/94. Five-letter words 121 → 123; visual symbols 104 → 106; broad words and definitions 204 → 206 each; contextual and instrument banks 110 → 112 each; people and object pools 100 → 102 each; game symbols and colors 98 → 100 each; part-of-speech and negative-prefix roots 100 → 102 each; adjective-degree entries 98 → 100 (95 unique tuples); syllable pools 48 → 50 groups each; tense bank 96 → 98; study activities 20 → 22; ordinary declaration templates 142 → 144; certainty invitation strings 54/54/56/56 → 56/56/58/58; mixed classification inventory 6,004 → 6,120 unique literals (58 open groups 100 → 102; two 50 and two 52 finite domains unchanged). Parameter domain `a` extends from `Next(6, 78)` through `Next(6, 82)` (values 6–81); procedural route maximum extends from 144 through 148. Cabinet practice cards remain 58 fixed supported vanilla IDs. All 26 curated banks gained two distinct question/answer pairs each and inserted single-line choice sets with unique choices and one occurrence of the answer.
- **Theme: 2 complete new eight-appearance families and 12 historical remediations.** New complete families: **Saffron harbor manual** and **Indigo ferry atlas** (16 authored palettes, 8 distinct subdivisions each). Remediated historical families with 7 individually reviewed companions each (84): Burnt sienna pottery dusk, Marsh green canvas dusk, Marzipan coral, Acid pear print, Violet arcade glass, Copper foundry night, Emerald radar, Dusty lemon wash, Adriatic tile dawn, Orchid ash dawn, Rust velvet dusk and Aegean ink dusk. Authored palettes 2,312 → 2,328; named families 1,363 → 1,365; total appearances 10,904 → 10,920; each permanent phase 2,726 → 2,730; each fixed subdivision 1,363 → 1,365; reviewed companions 3,580 → 3,664; legacy companions 5,012 → 4,928. Generated companions remain 8,592. The 100 changed or new appearances pass all six text/accent-versus-surface contrast pairs with minimum 5.0134368:1; the full catalogue minimum remains 4.5028075:1. All 5,992 explicit palette color keys are unique; seed identities, ordering, fonts, aliases, subphase classification and Researcher mapping are unchanged.
- **Independent UX: 18 improvements across Browser, MainWindow and Apps XAML metadata only.** No click handlers, bindings, launch, session, save, recovery or behavior logic changed. Ledger:
  1. `Browser.xaml` AdCount — tooltip, accessible name and help describe the read-only count of built-in blocked requests in this website session.
  2. `Browser.xaml` ReadPageItem — tooltip, accessible name and help describe reading whole page text with local Windows speech.
  3. `Browser.xaml` PausePageSpeechItem — tooltip, accessible name and help describe pausing or resuming page speech without closing the tab.
  4. `Browser.xaml` StopPageSpeechItem — tooltip, accessible name and help describe stopping page reading and clearing the speech queue.
  5. `MainWindow.xaml` UndoNoticeAction — accessible name and help describe reversing the most recent reversible workspace action without moving focus.
  6. `MainWindow.xaml` ReturnPage — tooltip, accessible name and help describe opening the notebook page linked from the undo notice.
  7. `MainWindow.xaml` BreakReminderAction — tooltip, accessible name and help describe starting a voluntary break without ending the session or closing tools.
  8. `MainWindow.xaml` BreakReminderLater — tooltip, accessible name and help describe postponing the break reminder for five minutes without changing the session.
  9. `MainWindow.xaml` MediaPlayPause — tooltip, accessible name and help describe sending play or pause to the selected Windows media session.
  10. `MainWindow.xaml` RefocusButton — accessible name and help describe reviewing the next action and returning to work without restarting the session.
  11. `MainWindow.xaml` RestoreFullscreenButton — accessible name and help describe maximizing the workspace explicitly without changing restrictions or session state.
  12. `MainWindow.xaml` AudioConsoleButton — tooltip, accessible name and help describe opening workspace audio controls without changing session settings.
  13. `MainWindow.xaml` CompactButton — accessible name and help describe switching compact presentation across Configuration, Task home and all tools without changing the session.
  14. `Apps.xaml` CancelRestartButton — tooltip, accessible name and help describe cancelling the current application wait without closing the task or ending the session.
  15. `Apps.xaml` TryVirtualButton — accessible name and help describe releasing native hosting and attempting virtual alignment for this document.
  16. `Apps.xaml` QuickRealignButton — tooltip, accessible name and help describe requesting the current hosted alignment again without releasing the application.
  17. `Apps.xaml` RefreshVisibilityButton — accessible name and help describe retrying visual presentation without releasing or resizing the aligned application.
  18. `Apps.xaml` PlaceholderRealignButton — accessible name and help describe realigning the selected document without restarting it or opening Application controls.
- **Evidence boundary:** static source inspection only. `git diff --check`, XML parse of every XAML file, raw-string-aware C# delimiter balance, source counts, curated bank choice validity, unique classification literals, theme contrast/key uniqueness and a manual type/nullability/warning review of changed blocks are checked; no compile, test, package or Windows UI run is claimed. README, user guide, testing matrix, roadmap status and this ledger carry the new counts and certificate of correction.

## Character-array compile repair corrective ordinary-tax pass · follow-up to 1c7d6e1 (previous pass)

This source-only corrective pass follows `1c7d6e1` on `review/native-titlebar-compatibility`. The owner-supplied Windows Release build reported two `CS0029` errors at `FocusExitPrompts.cs` lines 7893–7894. The local Distinct/char selection used `word.Distinct().ToArray()` (`char[]`) but declared `string[] letters`; line 7894 then assigned a `string` element to `char`. The declaration is now `char[] letters`, matching `char chosen = letters[random.Next(letters.Length)];`. Because corrective commits independently pay every applicable tax, this pass adds one complete ordinary tax set. No `.NET` SDK, Windows/WPF runtime, compilation, regression execution, packaging, CI or interactive UI validation was available here; all statements below are source inspection only.

### Compile-error correction

- `FocusExitPrompts.cs`: changed the local `letters` declaration at the Distinct/char selection site from `string[]` to `char[]`. Both reported `CS0029` errors are removed in source; no puzzle data or behavior expression changed.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 520–528), one per category:** Library fine total, Second-fourth letter swap, Forward-shift alphabet decode, Second in queue deduction, Wrapped knight offset step, Research term definition, Black cards after removals, First letter to end and Two-turn token remainder. Stable IDs 520 → 529; selectable families 504 → 513; nine groups 56 → 57 each. Each expandable curated bank gains two distinct pairs: the 19 curated pool checks move 96/96/96/96/94/93/95/94/95/96/92/96/96/96/94/96/94/94/96 → 98/98/98/98/96/95/97/96/97/98/94/98/98/98/96/98/96/96/98; suffix bank 94 → 96; equalized vocabulary banks 96/96/93/94/92/92 → 98/98/95/96/94/94. Five-letter words 119 → 121; visual symbols 102 → 104; broad words and definitions 202 → 204 each; contextual and instrument banks 108 → 110 each; people and object pools 98 → 100 each; game symbols and colors 96 → 98 each; part-of-speech and negative-prefix roots 98 → 100 each; adjective-degree entries 96 → 98 (95 unique tuples; existing historical duplicates preserved); syllable pools 46 → 48 groups each; tense bank 94 → 96; study activities 18 → 20; ordinary declaration templates 140 → 142; certainty invitation branches 50/50/52/52 → 52/52/54/54 per stage; mixed classification inventory 5,888 → 6,004 unique literals (58 open groups 98 → 100; two 50 and two 52 finite domains unchanged). Parameter domain `a` extends from `Next(6, 74)` through `Next(6, 78)` (values 6–77), and the procedural route maximum extends from 140 through 144. Cabinet practice cards remain 58 fixed supported vanilla IDs; slider rules are unchanged. All 26 curated banks gained exactly two new distinct question/answer pairs each; all single-line choice entries have unique choices with the answer present exactly once. IDs 520–528 are dispatched before the 511–519 batch; `FamilyGroups`, `HistoricalFamilyGroups`, `BalanceTaxBatchEnds` (ending at 529) and all answer/diversity tests are updated.
- **Theme: 2 complete new eight-appearance families and 12 historical remediations.** New complete families: **Prism harbor almanac** and **Copper ferry notebook** (16 authored palettes, 8 distinct subdivisions each). Remediated historical families with 7 individually reviewed companions each (84): Juniper storm dusk, Midnight raspberry neon, Wasabi ceramic dawn, Terracotta mural dawn, Powder blue lithograph dawn, Burgundy velvet dusk, Lichen bronze dusk, Midnight cobalt console, Coral sandstone dawn, Aquatic jade dawn, Graphite tracing dawn and Royal indigo ink dusk. Authored palettes 2,296 → 2,312; named families 1,361 → 1,363; total appearances 10,888 → 10,904; each permanent phase 2,722 → 2,726; each fixed subdivision 1,361 → 1,363; reviewed companions 3,496 → 3,580; legacy companions 5,096 → 5,012. Generated companions remain 8,592. The 100 changed or new appearances pass all six text/accent-versus-surface contrast pairs with minimum 5.0164683:1; the full catalogue minimum remains 4.5028075:1. All 5,892 explicit palette color keys are unique; seed identities, ordering, fonts, aliases, subphase classification and Researcher mapping are unchanged.
- **Independent UX: 18 improvements across Browser, MainWindow, Apps and Choose A Task XAML metadata only.** No click handlers, bindings, launch, session, save, recovery or other behavior logic changed. Ledger:
  1. `Browser.xaml` WebsiteSettingsSummary — accessible name and help explain the read-only tab-default summary before website-specific settings.
  2. `Browser.xaml` AdMenu — accessible name and help describe the request blocking, cosmetic hiding and site exception menu.
  3. `Browser.xaml` MuteItem — tooltip, accessible name and help describe muting this website tab without changing system volume.
  4. `Browser.xaml` ZoomInItem — tooltip, accessible name and help describe increasing webpage zoom in bounded steps.
  5. `Browser.xaml` ZoomOutItem — tooltip, accessible name and help describe decreasing webpage zoom in bounded steps.
  6. `Browser.xaml` ZoomResetItem — tooltip, accessible name and help describe returning webpage zoom to the default level.
  7. `Browser.xaml` ReadSelectionItem — tooltip, accessible name and help describe local Windows speech for the selected page text.
  8. `MainWindow.xaml` PinnedResourceMenu — accessible name and help describe opening a pinned resource without scrolling the tab strip.
  9. `MainWindow.xaml` EditNextActionButton — accessible name and help describe setting or clearing the immediate objective without opening Focus Tools.
  10. `MainWindow.xaml` ResumeToolButton — tooltip, accessible name and help describe reopening the last used tool without restarting the session.
  11. `MainWindow.xaml` ReleaseRestrictionsButton — accessible name and help describe releasing optional keyboard and browser restrictions for this session.
  12. `MainWindow.xaml` StartupButton — accessible name and help describe changing optional launch at sign-in outside an active session.
  13. `MainWindow.xaml` EndSessionMenu — tooltip, accessible name and help describe opening the normal end-session confirmation flow.
  14. `MainWindow.xaml` FooterEmergency — accessible name and help describe the task-independent emergency exit prompt and Windows recovery.
  15. `Apps.xaml` LaunchButton — tooltip, accessible name and help describe launching the selected application in the chosen presentation mode.
  16. `Apps.xaml` AttachButton — tooltip, accessible name and help describe choosing a compatible open window and attaching it in the chosen presentation mode.
  17. `Apps.xaml` QuickReleaseButton — tooltip, accessible name and help describe releasing the hosted application to the desktop while leaving it running.
  18. `Choose A Task.xaml` SelectCurrentButton — accessible name identifying restoration of the current session task without changing saved tasks.
- **Test correction and coverage:** `Tests/Program.cs` replaces the invalid `HistoricalFamilyGroups.Take(162)` nine-category × 18 assertion (the historical list is fixed at 153 entries) with valid balanced cycle checks on `FamilyGroups.Skip(511).Take(9)` and `FamilyGroups.Skip(520).Take(9)`. It updates every changed curated/pool/classification/template/certainty/theme count and appends 2,048-sample answer, uniqueness and diversity checks for family IDs 520–528. Additions cover Prism harbor almanac and Copper ferry notebook and all 12 remediated families with 8 distinct subdivisions, valid contrast and non-legacy status.
- **Evidence boundary:** static source inspection only. `git diff --check` passes; all six XAML files parse; C# delimiters balance after raw string handling; curated banks, classification literals, theme contrast and explicit key uniqueness are checked from source; no compile, test, package or Windows UI run is claimed. README, user guide, testing matrix and roadmap status are updated with the same counts.

## Syntax-repair corrective ordinary-tax pass · follow-up to 99e5a80 (previous pass)

This source-only corrective pass follows `99e5a80` on `review/native-titlebar-compatibility`. The owner-supplied Windows Release build reported 78 `CS1003` syntax errors in `FocusExitPrompts.cs`, all missing commas after newly appended entries in 26 curated banks (three missing commas per bank). All 78 commas are fixed in source. Because this corrective commit independently pays every applicable tax, it also adds one complete ordinary tax set across puzzles, pools, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, compilation, regression execution, packaging, CI or interactive UI validation was available here; all statements below are source inspection only.

### Compile-error correction

- `FocusExitPrompts.cs`: added the missing trailing comma to each of the first three appended rows in every expanded curated bank (26 banks × 3 = 78 commas), so each bank's final original entry and all new entries form a valid array initializer. No curated questions, answers, choices, IDs or selection weights changed.

### Required ordinary taxes

- **Puzzle: 9 balanced families appended (IDs 511–519), one per category:** Notebook budget remainder, Dropped final letter, Reverse alphabet decode, Last in order deduction, Wrapped diagonal step, Library term definition, Red cards after removals, Remove every chosen letter and Largest token removal. Stable IDs 511 → 520; selectable families 495 → 504; nine groups 55 → 56 each. Each expandable curated bank gains two distinct pairs: the 19 curated pool checks move 94/94/94/94/92/91/93/92/93/94/90/94/94/94/92/94/92/92/94 → 96/96/96/96/94/93/95/94/95/96/92/96/96/96/94/96/94/94/96; suffix bank 92 → 94; equalized vocabulary banks 94/94/91/92/90/90 → 96/96/93/94/92/92. Five-letter words 117 → 119; visual symbols 100 → 102; broad words and definitions 200 → 202 each; contextual and instrument banks 106 → 108 each; people and object pools 96 → 98 each; game symbols and colors 94 → 96 each; part-of-speech and negative-prefix roots 96 → 98 each; adjective-degree entries 94 → 96 (93 unique tuples; existing historical duplicates preserved); syllable pools 44 → 46 groups each; tense bank 92 → 94; study activities 16 → 18; ordinary declaration templates 138 → 140; certainty invitation branches 48/48/50/50 → 50/50/52/52 per stage; mixed classification inventory 5,772 → 5,888 unique literals (58 open groups 96 → 98; two 50 and two 52 finite domains unchanged). Cabinet practice cards remain 58 fixed supported vanilla IDs; parameter domains and slider rules are unchanged. The 26 curated banks gained exactly two new distinct question/answer pairs each; all 2,112 single-line choice entries have unique choices with the answer present exactly once. IDs 511–519 are dispatched before the 493–510 batch; `FamilyGroups`, `HistoricalFamilyGroups` (through 162 = nine groups of 18), `BalanceTaxBatchEnds` (ending at 520) and all answer/diversity tests are updated.
- **Theme: 2 complete new eight-appearance families and 12 historical remediations.** New complete families: **Garnet ferry notebook** and **Wren cipher ledger** (16 authored palettes, 8 distinct subdivisions each). Remediated historical families with 7 individually reviewed companions each (84): Highland cream print, Ice mint terminal, Lilac candy wrapper, Black gold instrument, Glacier navy terminal, Cobalt evening signal, Celadon enamel desk, Solar lemon drafting, French violet stationery, Crimson laser chamber, Deep emerald phonograph and Lapis drafting paper. Authored palettes 2,280 → 2,296; named families 1,359 → 1,361; total appearances 10,872 → 10,888; each permanent phase 2,718 → 2,722; each fixed subdivision 1,359 → 1,361; reviewed companions 3,412 → 3,496; legacy companions 5,180 → 5,096. Generated companions remain 8,592. The 100 changed or new appearances pass all six text/accent-versus-surface contrast pairs with minimum 4.9793166:1; the full catalogue minimum remains 4.5028075:1. All 5,792 explicit palette color keys are unique; seed identities, ordering, fonts, aliases, subphase classification and Researcher mapping are unchanged.
- **Independent UX: 18 improvements across Browser, ConfirmExit and MainWindow XAML metadata only.** No click handlers, bindings, launch, session, save, recovery or other behavior logic changed. Ledger:
  1. `Browser.xaml` HomeButton — accessible name “Open configured resource” and help explain return to the configured site without opening another tab.
  2. `Browser.xaml` DarkOptionsButton — name “Dark and light appearance options” and help state appearance choices apply without changing unrelated tabs.
  3. `Browser.xaml` ReadingOptionsButton — name “Reading accessibility options” and help describe local text sizing, spacing and reading options.
  4. `Browser.xaml` SaveWebsiteProfileItem — name “Save current website settings” and help clarify saving site overrides for this website only.
  5. `Browser.xaml` ProfilesButton — name “Manage saved websites” and help describe reviewing or removing saved per-website settings.
  6. `Browser.xaml` RestoreWebsiteSettingsItem — name “Discard temporary website overrides” and help clarify restoring the saved settings for this website.
  7. `Browser.xaml` AdEnabled — accessible name and help describe toggling local request blocking for this website session.
  8. `Browser.xaml` AdCosmetic — accessible name and help describe toggling visual hiding of recognizable ad containers without blocking page content.
  9. `Browser.xaml` AdException — accessible name and help describe pausing built-in blocking for this website only.
  10. `Browser.xaml` QuickMuteButton — existing tooltip plus accessible name and help describe toggling tab audio without changing system volume.
  11. `ConfirmExit.xaml` PromptHeading — named polite live-region heading whose help explains the exact typed statement requirement.
  12. `ConfirmExit.xaml` ConfirmButton — tooltip, accessible name and help explain confirming only after the statement matches exactly.
  13. `ConfirmExit.xaml` Cancel button — tooltip, accessible name and help explain returning to the current task without ending the session.
  14. `ConfirmExit.xaml` EmergencyButton — tooltip, accessible name and help describe the task-independent emergency prompt and retained Windows recovery.
  15. `MainWindow.xaml` TabManagerButton — accessible name and help describe searching, hiding, restoring, reordering, opening and closing workspace tools.
  16. `MainWindow.xaml` OpenUrlButton — accessible name and help describe opening a website in a new workspace tab from any active task view.
  17. `MainWindow.xaml` QuickStepButton — tooltip, accessible name and help describe completing the next open checklist step without opening Focus Tools.
  18. `MainWindow.xaml` UndoStepButton — tooltip, accessible name and help describe reversing the most recent checklist change without changing other task settings.

### Documentation review, regressions and source-only validation

`Tests/Program.cs` updates all curated pool, suffix, equalized vocabulary, expanded word, five-letter, visual, classification, declaration, certainty, tense, adjective-degree, prefix, contextual/instrument, study activity, template, group/family and theme counts; adds a diversity and answer-contract loop for IDs 511–519 and a `HistoricalFamilyGroups.Take(162)` equalization check; and asserts both new theme families and all 12 remediated families with eight subphases and 4.5:1 contrast. Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md` and this guide; proposal counts and `docs/ROADMAP_ACCEPTANCE.json` are unchanged because this corrective tax pass adds no roadmap proposal or independent feature. Regressions in existing behavior are not expected: changes are append-only to pools, curated banks, classifications, families and themes, plus accessibility metadata on existing XAML controls; existing IDs, names, aliases, fonts and handlers are preserved. Source-only checks cover UTF-8 without conflict markers, balanced C# delimiters, XML parse of the three changed XAML files, `git diff --check`, curated bank pair/choice validation, classification uniqueness, puzzle/family/pool/theme counts, theme contrast and explicit palette key uniqueness. The Windows Release rebuild and C# regression execution remain owner-run and unverified here.

## Warnings repair and corrective double-tax pass · follow-up to cdea889

This corrective source-only pass follows `cdea889` on `review/native-titlebar-compatibility`. The owner-supplied Windows Release build reported 18 warnings and 0 errors, representing nine unique warnings across the Builder and CoreCompile passes. All nine warnings are corrected in source, and because the corrective commit omitted its required taxes, this commit pays two complete ordinary tax sets (double taxes) across puzzles, themes and independent UX. No `.NET` SDK, Windows/WPF runtime, compilation, regression execution, packaging, CI or interactive UI validation was available here; all statements below are source inspection only.

### Warning corrections

- `StudyTools.cs`: `ClozeBlank.Answer(exercise.SourceText ?? "")` removes CS8604 possible-null argument for parameter `source`.
- `WorkspaceGuidance.cs`: the three `TryGetDefaultShortcut` calls use nullable `out string? chord` locals and test `!string.IsNullOrEmpty(chord)`, removing CS8600 null-to-non-nullable conversions.
- `MainWindow.NotebookStructure.cs`: the deselection `RoutedPropertyChangedEventArgs<object>` now passes `NotebookStructureTree.SelectedItem ?? item` as the non-null old value, removing CS8625.
- `NotebookStructure.cs`: `TryLocate` XML documentation now includes `<param name="start">` and `<param name="length">`, removing CS1573.
- `FocusExitPrompts.cs`: an orphaned duplicate XML parameter comment block above the synthesis batch was removed, leaving the documented `GenerateCore` param tags and removing both CS1571 duplicate warnings.

### Double required taxes

Warning fixes are primary corrective work and do not count toward the UX tax. Each of the two ordinary tax sets adds its balanced puzzle, theme and independent UX share, producing sixteen balance slots across the nine puzzle categories with two appended per category per round.

- **Puzzle (two ordinary sets): 18 balanced families appended (IDs 493–510), two per category:** Ledger share rounding, Vowel-middle swap, Backward shelf code, Two-clue desk order, Corner walk stop, Archive term match, Red odd-rank tally, Paired-letter selection, Token pile mirror, Reading plan leftover, Consonant-first reorder, Symmetric alphabet decode, Three-item priority, Adjacent grid pairs, Study method definition, Black card remainder, First-letter reduction and Board loop destination. Stable IDs 493 → 511; selectable families 477 → 495; nine groups 53 → 55 each. Every expandable curated bank gains four pairs per round set (19 curated pool checks observe 94/94/94/94/92/91/93/92/93/94/90/94/94/94/92/94/92/92/94; suffix bank 92; equalized vocabulary 94/94/91/92/90/90); five-letter words 113 → 117; visual symbols 96 → 100; broad words and clues 196 → 200 each; contextual and instrument banks 102 → 106 each; part-of-speech and negative-prefix pools 92 → 96 each; adjective entries 90 → 94 (91 unique tuples; existing historical duplicates preserved); syllable pools 40 → 44 groups each; tense bank 88 → 92; study activities 12 → 16; declarations 134 → 138; certainty branches 44/46 → 48/50 per stage; mixed classification inventory 5,540 → 5,772 literals (58 groups at 96; two 50 and two 52 finite domains unchanged). Parameter domain `a` now `random.Next(6, 74)` (6–73 inclusive) and the grid route maximum now `random.Next(3, 141)` (3–140 inclusive). Cabinet practice cards remain 58 fixed supported vanilla IDs; `SkeletonMage` stays excluded.
- **Theme (two ordinary sets): 4 complete new eight-appearance families and 24 historical remediations.** New complete families: **Walnut folio lamp**, **Heather kiln ledger**, **Spruce cipher slate** and **Tamarind ribbon press** (32 authored palettes, 8 distinct subdivisions each). Remediated historical families with 7 individually reviewed companions each (168): Damson twilight glass, Cloud porcelain index, Honeydew paper garden, Rose alabaster folio, Midnight cobalt atlas, Blackened amber library, Viridian night vault, Glacial parchment dawn, Apricot stone dawn, Wisteria clay dawn, Deep ocean slate dusk, Olive charcoal dusk, Heather smoke glass dusk, Electric blueprint paper, Saffron botanical plate, Bubblegum carbon copy, Phosphor submarine, Ember forge, Deep sea sonar, Pistachio milk dawn, Dusty rose suede dawn, Concrete newsprint dawn, Vintage navy dusk and Tobacco library dusk. Authored palettes 2,248 → 2,280; named families 1,355 → 1,359; total appearances 10,840 → 10,872; each permanent phase 2,710 → 2,718; each fixed subdivision 1,355 → 1,359; reviewed companions 3,244 → 3,412; legacy companions 5,348 → 5,180. Generated companions remain 8,592. The 200 changed or new appearances pass the six text/accent-versus-surface contrast pairs with minimum 5.1845331543:1; the full catalogue minimum remains 4.5028075307:1. Seed identities, ordering, fonts, aliases, subphase classification and Researcher mapping are unchanged; key uniqueness and all eight appearances per family were checked in memory.
- **Independent UX (two ordinary sets): 36 improvements across Choose A Task and Apps XAML metadata only.** No launching, session, task, search, draft, persistence or behavior logic changed; existing handlers and bindings are untouched. Ledger:
  1. Choose A Task — preview toggle names/help/tooltip describe read-only preview without starting a session.
  2. Choose A Task — active-session hint is a named polite live region with help that it does not change selection.
  3. Choose A Task — optional display name has accessible name/help explaining instruction personalization only.
  4. Choose A Task — Start focus session help/tooltip states selected-task scope.
  5. Choose A Task — selection guidance is a named polite live region with disabled/ready explanation help.
  6. Choose A Task — Edit or create tasks accessible name/help states no session starts.
  7. Choose A Task — All tasks overview accessible name/help states no session starts.
  8. Choose A Task — Select current session task help/tooltip states current-session restoration scope.
  9. Choose A Task — Reset accessible name/help describes clearing search, tool filter and sorting only.
  10. Choose A Task — task search help describes Enter start and Escape clear behavior.
  11. Choose A Task — Filters and sorting expander has accessible name/help/tooltip for its scope.
  12. Choose A Task — Include instructions and tools checkbox help describes the expanded search fields.
  13. Choose A Task — tool-type filter has accessible name/help/tooltip explaining view-only filtering.
  14. Choose A Task — sort selector has accessible name/help/tooltip explaining view-only display order.
  15. Choose A Task — filter result count has accessible name/help for match reporting.
  16. Choose A Task — task list help explains preview selection and Enter confirm when enabled.
  17. Choose A Task — preview scroll region has accessible name/help for read-only details scrolling.
  18. Choose A Task — previewed task title has accessible name/help for the selected task heading.
  19. Apps — Application controls expander has accessible name/help/tooltip describing contained actions without launching or switching.
  20. Apps — executable target path has accessible name/help for the resolved session path.
  21. Apps — Copy executable path has accessible name/help/tooltip stating clipboard-only behavior.
  22. Apps — presentation mode selector help/tooltip explains selection does not launch.
  23. Apps — Remember for this executable help/tooltip states saving mode without launching.
  24. Apps — mode hint is a named polite live region with help explaining selected-mode guidance.
  25. Apps — Additional windows and links expander has accessible name/help for its contained routes.
  26. Apps — Open another window has accessible name/help for separate-session-tab selection.
  27. Apps — Add open windows has accessible name/help for independent document-window review.
  28. Apps — Show application dialog has accessible name/help for detected native dialog activation when permitted.
  29. Apps — Open web link has accessible name/help for temporary workspace-tab pasted-link handling without changing the application session.
  30. Apps — Presentation recovery and diagnostics expander has accessible name/help for refresh/relaunch/release/diagnostics scope.
  31. Apps — Refresh presentation has accessible name/help/tooltip for non-relaunch retry.
  32. Apps — Close and relaunch has accessible name/help/tooltip for the confirmation flow.
  33. Apps — Release to desktop has accessible name/help/tooltip for mode-dependent release.
  34. Apps — View diagnostics has accessible name/help/tooltip for read-only presentation/window diagnostics.
  35. Apps — Copy window diagnostics has accessible name/help/tooltip for clipboard-only diagnostics.
  36. Apps — Application status is a named live region with help describing current presentation/attachment state.

### Documentation review and source-only validation

`Tests/Program.cs` updates all puzzle, pool, classification, declaration, certainty, parameter, group/family and theme counts; adds a diversity and answer-contract loop for IDs 493–510; and asserts the four new theme families, all 24 remediated families, exact counts and contrast-qualified appearances. Living sections were revised in `README.md`, `TESTING.md`, `docs/USER_GUIDE.md`, `docs/FEATURE_ROADMAP_STATUS.md` and this guide; proposal counts and `docs/ROADMAP_ACCEPTANCE.json` are unchanged because this is a corrective tax pass with no new roadmap proposal or independent feature. Source-only checks cover UTF-8/conflict markers, balanced C# delimiters, XAML XML parse, handler/name preservation, test count literals, source puzzle/family/theme/pool/classification counts, theme contrast and fail-free key checks, and `git diff --check`. The Windows Release rebuild and C# regression run remain owner-run and unverified here.

## Evidence cards, research question tracker and citation passages pass · proposals 014, 015 and 078

This source-only pass follows `2c1fa65` on `review/native-titlebar-compatibility`. It implements P2 proposal 014 (Evidence cards), P1 proposal 015 (Research question tracker) and P2 proposal 078 (Citation-to-passage navigation), now awaiting Windows validation, plus independent feature UX-RESEARCHSYNTH-001 for the new research synthesis helpers and 18 independent Markdown draft, task manager and confirmation dialog UX improvements. It pays the required balanced puzzle (9 families plus pool expansion), theme (2 new complete families plus 12 historical remediations) and independent UX (18 improvements) taxes. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `ResearchSynthesis.cs` adds pure task-local models and helpers with no file or automatic-extraction side effects: `ResearchPassageLink`, `ResearchPassageLocation` and `ResearchPassages` for normalized heading slugs matching notebook outline links, required page/anchor/exact-excerpt locators, nearest-preceding-heading inference, exact-excerpt resolution nearest a saved anchor, explicit anchor/excerpt fallback messages and missing-page/source reporting without editing text; `EvidenceCard` and `EvidenceCards` for fresh-identity trimmed claim cards keeping source claim, supporting evidence, counterevidence, uncertainty, personal analysis, optional source label and optional linked question distinct, with no truth ratings or forced categories plus filtering, summaries, snapshots and JSON-safe comparison; `ResearchQuestionStatuses`, `ResearchQuestion` and `ResearchQuestions` for Open/Partial/Resolved status, reversible status changes preserving resolution/notes/links, unique stable resource keys, duplicate-rejecting passage add/remove, literal/status filtering, summaries, missing-resource/missing-passage counts, snapshots and JSON-safe comparison; and `CitationPassageLink`, `CitationPassageStatus` and `CitationPassages` for explicit citation-use-to-excerpt links, association analysis covering missing citation, unreviewed draft, incomplete source metadata, unlinked passage, missing page, missing heading and changed excerpt, read-only metadata summaries and JSON-safe comparison.
- `ResearchSynthesisStore.cs` adds partial `FocusLocalStore` methods `LoadEvidenceCards`/`SaveEvidenceCards` (`evidence-cards-v1`), `LoadResearchQuestions`/`SaveResearchQuestions` (`research-questions-v1`) and `LoadCitationPassages`/`SaveCitationPassages` (`citation-passages-v1`), using the shared hashed task path, validation, stale-snapshot checks, backup copy and atomic write so each task keeps independent research synthesis data.
- `MainWindow.ResearchSynthesis.cs` adds bounded `WriterDialog`/`WriterActions` managers and editors: evidence card manager/editor with expanded field detail, search, draft add/edit/delete and Save/Cancel; research question manager/editor with status/search filters, reversible status actions, resource checkboxes including missing-key markers, explicit notebook-selection capture (exact read-only excerpt, inferred heading anchor and page identity), passage verification/removal and verified jump, and explicit linked-resource opening only after selection and close; citation navigator with search/issues-only filters, explicit captured-selection link editor, read-only copyable source metadata dialog, remove and verified excerpt jump. Text/formatted selection capture declines unmapped formatted selections and never captures automatically; citation navigation never opens or fetches external resources automatically, and stale or missing passages are reported without selecting a stale range. All three dialogs keep explicit draft Save/Cancel boundaries and never add exit, break, recovery or progress gates.
- `MainWindow.CommandCenter.cs`, `MainWindow.DashboardExtras.cs`, `MainWindow.NotebookWorkspace.cs` and `MainWindow.WriterTools.cs` expose Evidence cards, Research questions and Citation passages from command search, Focus planning dashboard actions, Tools & actions under Planning and progress, and the resource-groups dialog.
- `WorkspaceMarkdownEditor.cs`, `InteractiveTaskWindow.cs` and `FocusDialog.cs` carry the 18 independent UX improvements listed below without changing save, discovery, launch or draft semantics.
- `Tests/FocusTasks.Tests.csproj` links `ResearchSynthesis.cs` and `ResearchSynthesisStore.cs`; `Tests/Program.cs` appends pure helper, validation, filtering, association, JSON round-trip and task-local store tests, adds the research synthesis puzzle diversity loop, updates puzzle/theme tax counts and adds theme family/remediation assertions.

### Required taxes

- Puzzle: 9 balanced families appended (IDs 484–492): Research pages remaining, Notebook initial swap, Library shelf shift decode, Evidence card rotation, Study board corner union, Research method term match, Study deck odd black count, Word puzzle misplaced tally and Board game die threshold. Stable IDs 484 → 493; selectable families 468 → 477; nine groups 52 → 53 each. Each expandable curated bank gains two pairs (19 curated pool checks observe 90/90/90/90/88/87/89/88/89/90/86/90/90/90/88/90/88/88/90; suffix 88; equalized vocabulary 90/90/87/88/86/86); five-letter words 111 → 113; visual symbols 94 → 96; contextual and instrument banks 100 → 102; broad definitions 194 → 196; people/object pools 94 → 96 each; game symbols and colors 92 → 94; part-of-speech and negative-prefix pools 90 → 92; adjective entries 88 → 90 (87 unique tuples; existing historical duplicates preserved); syllable pools 38 → 40 groups each; tense bank 86 → 88; declarations 132 → 134; certainty branches 42/44 → 44/46; study activities 10 → 12; classification 5,424 → 5,540 literals (58 at 92; two 50 and two 52 finite domains unchanged). Cabinet practice cards remain 58 fixed supported IDs. Parameter domain `a` now `random.Next(6, 70)` (6–69 inclusive).
- Theme: 2 new complete eight-appearance families **Cinder pear atlas** and **Verdigris linen orrery** (16 authored palettes, 8 distinct subdivisions each) and 12 historical families individually remediated with 7 companions each (84): Indigo heather dusk, Porcelain sundial, Iced apricot folio, Frosted mint bookplate, Obsidian star chart, Cranberry furnace, Cypress moon archive, Pewter blue vellum dawn, Golden oat manuscript dawn, Lilac shell dawn, Atlantic iron dusk and Cedar moss dusk. Authored palettes 2,232 → 2,248; named families 1,353 → 1,355; total appearances 10,824 → 10,840; each permanent phase 2,706 → 2,710; each fixed subdivision 1,353 → 1,355; reviewed companions 3,160 → 3,244; legacy companions 5,432 → 5,348. Generated companions remain 8,592. The 100 changed or new appearances pass the 4.5:1 foreground/surface checks with minimum 4.8998423638:1; complete catalogue minimum remains 4.5028075307:1; seed identities, order, fonts, aliases, subphase classification and Researcher mapping are unchanged.
- UX: 18 independent improvements across three files, with no save, discovery, launch or draft semantics changed. Markdown draft editor (6): (1) draft scope help on the isolated source; (2) Undo/Redo availability state and help; (3) formatting and emoji controls add accessible names, help, tooltips and stateful disabled reasons; (4) Copy Markdown gives empty/copied feedback through a named polite status region; (5) find bar guidance, previous/next metadata, match count and Escape return; (6) preview/count metadata and show/hide feedback describe presentation-only state. Task manager (9): (7) task list scope and live visible count; (8) filter and display-sort metadata explain view-only order; (9) task field guidance explains draft scope, rename migration and unsaved state; (10) work-tool finder/result-list metadata and stateful match actions; (11) work-tool row names/type/target guidance and up/down/remove/browse help with honest no-launch wording; (12) task action metadata and stateful reorder/delete reasons; (13) primary draft feedback/action scope and validation-versus-save wording; (14) Add website dialog named fields, feedback and stateful Add reason; (15) Add-tool source guidance covers manual, catalogue and executable sources without launching. Confirmation dialog (3): (16) accessible Yes/No names/help, tab order, safe default focus on No and Escape decline; (17) named confirmation surface and scrollable message metadata; (18) work-area-clamped confirmation sizing remains usable in high contrast and narrow layouts without changing owner behavior.

### Documentation review and source-only validation

`Tests/Program.cs` updates curated pool, suffix, equalized vocabulary, five-letter, visual, classification, declaration, certainty, tense, adjective-degree, prefix, expanded-definition, contextual/instrument, group/family and theme counts, adds the IDs 484–492 diversity loop and theme assertions for both new families and all 12 remediated families, and appends pure assertions for passages, evidence cards, research questions, citation passages, JSON round trips and task-local stores. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/FEATURE_ROADMAP_STATUS.md, docs/DEVELOPMENT.md, docs/POPUP_AUDIT.md and docs/ROADMAP_ACCEPTANCE.json. `POPUP_AUDIT.md` adds MainWindow.ResearchSynthesis and refreshes FocusDialog, InteractiveTaskWindow, WorkspaceMarkdownEditor, MainWindow.CommandCenter and MainWindow.WriterTools line references. Proposal counts are 56 awaiting Windows, 0 partial and 44 unassessed; independent feature UX-RESEARCHSYNTH-001 was added, bringing independent features to 35. Source-only checks cover JSON parse and ledger invariants, proposal status changes limited to 014/015/078 plus the new independent feature, UTF-8/conflict markers, balanced C# delimiters, XAML XML parse, handler wiring, test count updates, source puzzle/theme counts and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Cloze exercises, vocabulary notebook and practice test builder pass · proposals 029, 031 and 034

This source-only pass follows `624ede4` on `review/native-titlebar-compatibility`. It implements P2 proposal 029 (Cloze exercises), P2 proposal 031 (Vocabulary notebook) and P2 proposal 034 (Practice test builder), now awaiting Windows validation, plus independent feature UX-STUDYTOOLS-001 for the new study helpers and 18 independent workspace-settings, task-configuration and cabinet-workshop UX improvements. It pays the required balanced puzzle (9 families plus pool expansion), theme (2 new complete families plus 12 historical remediations) and independent UX (18 improvements) taxes. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `StudyTools.cs` adds pure task-local models and helpers with no automatic extraction or file side effects: `ClozeBlank`, `ClozeExercise` and `ClozeExercises` for exact passage validation, notebook page keys, nonoverlapping span toggle/removal, normalized distinct alternatives, masked or revealed rendering, answer key export, flexible trimmed/case-insensitive answer checking preserving punctuation/internal spacing, answer-state labels and JSON-safe deck comparison; `VocabularyStatuses`, `VocabularyEntry` and `VocabularyNotebook` for words, user-confirmed meanings, context excerpts, source validation (Manual/Notebook/Website), suggestion and context-window helpers, explicit capture and editing preserving citations, status updates, literal search/status filter and summary; `PracticeQuestion`, `PracticeAnswerKey`, `PracticeTest`, `PracticeResponse`, `PracticeQuestionFeedback`, `PracticeSectionFeedback`, `PracticeReview` and `PracticeTests` for manually authored questions with section fallback/distinct alternatives/explanations, separate validated keys, untimed evaluation distinguishing Correct/Incorrect/Unanswered, exact selected/correct option text and section totals; and `StudyAnswerState` (`Unanswered`, `Correct`, `Incorrect`) plus shared trim/list/website-address validation helpers.
- `StudyToolsStore.cs` adds partial `FocusLocalStore` methods `LoadClozeExercises`/`SaveClozeExercises` (`cloze-exercises-v1`), `LoadVocabulary`/`SaveVocabulary` (`vocabulary-notebook-v1`) and `LoadPracticeTests`/`SavePracticeTests` (`practice-tests-v1`), using the shared hashed task path, validation, stale-snapshot checks, backup copy and atomic write so each task keeps independent data separate from spelling dictionaries and checkpoints.
- `MainWindow.StudyTools.cs` adds the task-local cloze manager/editor and review (manual or explicit notebook-selection capture, read-only captured passage and source identity, blank management/alternatives, masked preview, reveal and typed-answer check), vocabulary notebook/editor (manual, notebook-selection and website capture, user-confirmed meaning, search/status filter, status/edit/delete, Save/Cancel draft boundary) and practice test manager/test editor/question editor/untimed review (sections, alternatives, explanations, separate answer keys, Check/Clear responses and section feedback). All dialogs use accessible labels/help/live status, long-text wrapping and explicit draft-save semantics; no exit, break, recovery or progress gate was added.
- Browser capture adds **Page → Add selection to vocabulary…** in `Browser.xaml`. `Browser.Quotation.cs` refactors the quote selection handler into shared `CapturePageSelectionAsync(Action<string, string, string, Func<bool>>)` while preserving the existing quote flow; `Browser.Vocabulary.cs` adds `VocabularySelection_Click` to open the confirmation editor with the suggested word, exact selected excerpt, page title and address, save only after user confirmation and guard against task/page changes.
- Entry points are wired in `MainWindow.CommandCenter.cs`, `MainWindow.DashboardExtras.cs` and `MainWindow.NotebookWorkspace.cs`. `Tests/FocusTasks.Tests.csproj` links `StudyTools.cs`; `Tests/Program.cs` appends pure helper, validation, filtering, review and JSON round-trip tests and updates puzzle/theme tax counts.

### Required taxes

- Puzzle: 9 balanced families appended (IDs 475–483): Practice test unanswered count, Cloze middle reversal, Study note position cipher, Study tool matching deduction, Study board border cards, Study tool term match, Above-rank three-suit count, Cloze unique-letter removal and Study board loop landing. Stable IDs 475 → 484; selectable families 459 → 468; nine groups 51 → 52 each. Each expandable curated bank gains two pairs (observed curated pool checks 84–88; suffix 86; equalized vocabulary 88/88/85/86/84/84); five-letter words 109 → 111; visual symbols 92 → 94; contextual and instrument banks 98 → 100; broad definitions 192 → 194; people/object 92 → 94; game symbols/colors 90 → 92; POS/prefix 88 → 90; syllable groups 36 → 38 each (114 unique globally); adjective entries 86 → 88 (85 unique tuples; tall/brave/calm remain historical duplicates); tense 84 → 86; declarations 130 → 132; certainty branches 42/42/44/44; study activities 8 → 10; classification 5,308 → 5,424 literals (58 at 90; two 50 and two 52 finite unchanged). Cabinet practice cards remain 58 fixed supported IDs. Parameter domain `a` now `random.Next(6, 68)` (6–67 inclusive).
- Theme: 2 new complete eight-appearance families **Amber recital notebook** and **Peacock notation folio** (16 authored palettes, 8 distinct subdivisions each) and 12 historical families individually remediated with 7 companions each (84): Mulberry fog dusk, Eucalyptus clay dawn, Copper rain dusk, Storm lavender dusk, Lemon ice stationery, Eucalyptus white porcelain, Burnt cherry velvet, Wheatfield parchment dawn, Beryl fog dawn, Rosewater quartz dawn, Petrol rain dusk and Chestnut paper dusk. Authored palettes 2,216 → 2,232; named families 1,351 → 1,353; total appearances 10,808 → 10,824; each permanent phase 2,702 → 2,706; each fixed subdivision 1,351 → 1,353; reviewed companions 3,076 → 3,160; legacy companions 5,516 → 5,432. Generated companions remain 8,592. The 100 changed or new appearances pass the 4.5:1 foreground/surface checks with minimum 4.54634731287956:1; complete catalogue minimum remains 4.5028075307024835:1; seed identities, order, fonts, aliases, subphase classification and Researcher mapping are unchanged.
- UX: 18 independent improvements across three windows, with no save, discovery, launch or draft semantics changed. Workspace settings (7): (1) Ctrl+Shift+P preview toggle with help, tooltip and live show/hide feedback; (2) accessible names/help/tooltips and stateful disabled reasons/action feedback for Import, Export, Copy palette JSON, Revert colors and Reset colors; (3) six Restore saved section actions report disabled reasons and confirmation when already matching or restored; (4) comfort mode/strength/tint names, help, tooltips and disabled reasons explain Off/Reading-tint gating; (5) named tintStatus and polite comfortResult live region announce tint validity and high-contrast suspension; (6) state-aware clock/system-status tooltips/help and named/live clockDraft explain disabled retained choices; (7) compact presentation names/help/tooltips and Save-scope feedback distinguish current-mode from startup-default changes. Task configuration (5): (8) live draft size/change summary with matches/differs state, help and tooltip; (9) view-only Wrap long lines checkbox with Alt+Z, help/tooltips and unchanged-draft feedback; (10) Copy validation with stateful disabled reasons and copied-result feedback after validation or save check; (11) wording distinguishes “Nothing saved yet” validation from “Validated/saving” and “Not saved” failures; (12) Ctrl+Shift+C copy, Ctrl+Shift+R confirmed restore, button help/tooltips and Escape cancel help. Cabinet workshop (6): (13) card/lock accessible help and tooltips with stateful lock help when a slot is Empty; (14) named/described preview surface and per-slot dynamic accessible names for Empty and card/lock state; (15) stateful Undo/Reset/Clear disabled reasons and feedback plus help for Copy/Open/Save/Use board/Close, subject-aware copy feedback and saved filename feedback; (16) Ctrl+Z undo with explicit no-edits feedback; (17) Ctrl+Home/Ctrl+End first/last slot focus with status announcements and description help; (18) polite live board summary showing filled/locked counts, start-layout difference and named status help.

### Documentation review and source-only validation

`Tests/Program.cs` updates curated pool, suffix, equalized vocabulary, five-letter, visual, classification, declaration, certainty, tense, adjective-degree, prefix, expanded-definition and group/family counts, adds diversity loops for IDs 475–483, updates theme authored/family/palette/phase/reviewed/legacy counts and assertions for both new families and all 12 remediated families, and appends pure assertions for cloze, vocabulary, practice test helpers and JSON round trips. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/FEATURE_ROADMAP_STATUS.md, docs/DEVELOPMENT.md, docs/POPUP_AUDIT.md and docs/ROADMAP_ACCEPTANCE.json. `POPUP_AUDIT.md` adds MainWindow.StudyTools and CabinetWorkshopWindow rows and refreshes Browser.Quotation, TaskConfiguration, WorkspacePreferences and CommandCenter line references. Proposal counts are 53 awaiting Windows, 0 partial and 47 unassessed; independent feature UX-STUDYTOOLS-001 was added, bringing independent features to 34. Source-only checks cover JSON parse and ledger invariants, proposal status changes limited to 029/031/034 plus the new independent feature, UTF-8/conflict markers, balanced C# delimiters, XAML XML parse, handler wiring, test count updates, source puzzle/theme counts and `git diff --check`. Compilation, regression execution and Windows/WPF interaction remain owner-run work.

## Flashcard decks, spaced repetition and study review mode pass · proposals 027, 028 and 032

This source-only pass follows `097b0a2` on `review/native-titlebar-compatibility`. It implements P2 proposal 027 (Flashcard decks), P2 proposal 028 (Spaced repetition) and P2 proposal 032 (Study review mode), all now awaiting Windows validation, plus independent feature UX-STUDYCARDS-001 for the new study helpers and 18 independent progress-window, history-window and palette-picker UX improvements. It also pays the required balanced puzzle (9 families plus pool expansion), theme (2 new complete families plus 12 historical remediations) and independent UX (18 improvements) taxes. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `StudyCards.cs` adds pure task-local models and helpers with no file or automatic-extraction side effects: `Flashcard` with deck, question, answer, normalized tags, optional exact notebook source key/title/excerpt, stage and schedule history; `StudyCards` for creation, explicit `Capture` of selected notebook text, edit retaining source and schedule, deck/tag/literal search, due queue, summary with earliest/next review date, user-rated scheduling and 1/3/7-day postpone/reset; `FlashcardFile` and `FlashcardExport` for versioned local JSON serialization, validated parsing and non-destructive merge with renewed colliding identities; and `StudyReviewItem`, `StudyReviewQueue` and pure `StudyReviewSession` for explicit card/note/question queues, read-only answer reveal, unwrapped navigation, pause and empty-safe keyboard behavior.
- `StudyCardsStore.cs` adds the partial `FocusLocalStore` methods `LoadStudyCards` and `SaveStudyCards`, using the existing hashed task path `study-cards-v1`, validation, stale-snapshot checks, backup copy and atomic write so each task keeps an independent deck.
- `MainWindow.StudyCards.cs` adds bounded shared `WriterDialog`/`WriterActions` dialogs: `ShowFlashcardDecks`/`ShowFlashcardEditor` provide manual card add/edit/delete, explicit selected-notebook-text capture with read-only exact source, tags, deck/tag/search/due-queue views, live details and next dates, Again/Hard/Good/Easy, postpone 1/3/7 days, reset, validated JSON import/export with confirmation, and Save/Cancel draft boundaries; `ShowStudyReview`/`ShowStudyReviewWindow` provide explicit card scope/deck, unchecked-by-default notebook note checkboxes and temporary questions, then a read-only review view with Left/Right/Space/P/Escape keyboard controls, pause/resume, answer reveal and exit while preserving task, progress and restriction state with no timer or file writes.
- `MainWindow.CommandCenter.cs`, `MainWindow.DashboardExtras.cs` and `MainWindow.NotebookWorkspace.cs` expose Flashcard decks and Study review mode from command search, Task home/Focus desk and Tools & actions; `docs/POPUP_AUDIT.md` records the new routes and refreshed line references.
- `FocusProgressWindow.cs`, `FocusHistoryWindow.cs` and `WorkspacePalettePicker.cs` carry the 18 independent UX improvements listed below. No save validation, records, discovery, recovery or draft semantics changed and no new stored settings were added.
- `Tests/FocusTasks.Tests.csproj` links `StudyCards.cs`; `Tests/Program.cs` adds pure tests for manual capture, source preservation, validation, tag/deck/search/due filtering, all rating/postpone/reset transitions, import/export validation and merge, review queue selection and keyboard/pause/empty state, updates puzzle/theme counts and adds new diversity/remediation checks.

### Per-commit taxes

- Puzzle: 9 new balanced families IDs 466–474: Numerical — Three-day study average; Wordplay — Middle-three reversal; Ciphers — NATO spelling alphabet decode; Deduction & comprehension — Four-step study sequence; Patterns & spatial — Adjacent study desk pairs; Vocabulary — Study strategy term; Card puzzles — Black even-rank card count; Word deduction — Single-letter correction; Minigames — Rook shortest move count. Stable IDs 466 → 475, selectable families 450 → 459, groups 50 → 51 each. Curated banks grow 84 → 86 pairs; five-letter words 107 → 109; visual symbols 90 → 92; broad definitions 190 → 192; people/object pools 90 → 92; game symbols and colors 88 → 90; contextual and instrument banks 96 → 98; part-of-speech and negative-prefix pools 86 → 88; adjective degrees 84 → 86 (83 observed unique tuples); syllable groups 34 → 36; classification grows 5,192 → 5,308 across 62 categories (58 at 88; finite 50/50/52/52 unchanged); practice cards remain 58; declarations 128 → 130; certainty branches 38/40 → 40/42 per stage; parameter domain `a` extends through 67. Tense bank grows 82 → 84 examples.
- Theme: 2 new complete eight-appearance families Sage walnut seminar and Bluebell clay handbook (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Orchid mineral dawn, Fjord slate dusk, Bramble leaf dusk, Lemon custard manuscript, Abyssal viridian, Ultramarine eclipse, Glazed terracotta dawn, Amethyst frost dawn, Deep tidal dusk, Arctic lilac paper, Graphite aurora and Deep jade observatory. Authored palettes 2,200 → 2,216; named families 1,349 → 1,351; total appearances 10,792 → 10,808; each permanent phase 2,698 → 2,702; each subdivision 1,349 → 1,351; reviewed companions 2,992 → 3,076; legacy companions 5,600 → 5,516; generated companions remain 8,592. The 100 changed/new appearances meet 4.5:1 with minimum 5.014682:1; the full catalogue minimum remains 4.5028075:1. Subphase classes, tuple uniqueness, fonts, aliases, seeds and Researcher mapping are preserved.
- Independent UX: 18 improvements across the progress window, history window and palette picker (numbered ledger below).

### Independent UX tax ledger · progress window, history window and palette picker

All 18 entries are independent improvements in existing source, preserve exact records and task isolation, and add no stored data:

1. Focus tools checklist template picker, incoming text, application mode and duplicates have accessible names, help text and tooltips; summary warns that Replace discards current draft steps; Ctrl+Enter applies when valid.
2. Focus tools checklist move up/down buttons have stateful tooltips and disabled reasons with step position; moving a row announces its new position; step checkboxes and Remove buttons have contextual help.
3. Focus tools draft progress bar has an accessible name and help text; progress summary has an accessible name, help text and polite live announcements.
4. Focus tools sections support Ctrl+1 through Ctrl+6 (including numpad), with help text and tab-control focus.
5. Focus tools break interval, duration and local-record controls have accessible names, help text and tooltips; break draft summary is a polite live region.
6. Focus tools saved-defaults status is live; Save defaults has stateful enabled/disabled tooltips and reasons based on target validity.
7. History basic state and sort controls have accessible names, help text and tooltips explaining view-only effects.
8. History start/through dates and minimum elapsed filter have accessible names, help text and tooltips explaining inclusive local dates, reversed-range behavior and recorded-time meaning.
9. History breaks-only, no-breaks, match-case and whole-word controls have accessible names, help text and tooltips explaining mutual exclusion and search applicability.
10. History automatic-refresh toggle updates live feedback and stateful tooltip/help text.
11. History advanced expander tooltip and help text show the active filter count and point to Reset advanced filters.
12. Escape from the history result list clears search and announces that other history filters remain.
13. Palette search tooltip and help include keyboard shortcuts and the current matching preset count after filtering.
14. Palette category, appearance, order and minimum-contrast controls have names, help text and tooltips explaining view-only filtering and appearance semantics.
15. Palette detailed-card, favorites-only, installed-only, fallback-fonts-only and design-backlog checkboxes have explicit names, help text and tooltips.
16. Palette page navigation buttons have stateful tooltips/help and disabled reasons; page jump help explains empty, single-page and paged states.
17. Palette Find current theme and Previous preview expose stateful tooltips, disabled reasons and initial disabled state.
18. Compare themes controls, report and status have accessible names/help/tooltips and report/status are live regions.

### Tests and documentation

`Tests/Program.cs` updates puzzle counts and answer/diversity contracts for IDs 466–474, theme authored/family/total/reviewed/legacy counts and new-family/remediation assertions, and adds pure assertions for flashcard validation, exact capture/source preservation, scheduling transitions, postpone/reset, search/due summaries, export/import rejection and merge, review queue selection, keyboard bounds, pause/resume and empty sessions. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md, docs/POPUP_AUDIT.md and docs/ROADMAP_ACCEPTANCE.json. Proposal counts are 50 awaiting Windows, 0 partial and 50 unassessed; independent feature UX-STUDYCARDS-001 brings independent features to 33. Source-only checks cover JSON parse and ledger invariants, only proposals 027/028/032 plus the new independent feature changed, changed-file inventory, UTF-8 without conflict markers, balanced C# delimiters, XAML XML parse, handler wiring, puzzle counts/balance/unique classification, theme counts/contrast/unique keys, helper wiring and stale living-doc count checks. Debug/Release builds, the C# regression project and Windows/WPF interaction remain owner-run work.

## Task handoff, parking lot triage and session retrospective pass · proposals 023, 026 and 037

This source-only pass follows `576333f` on `review/native-titlebar-compatibility`. It implements P2 proposal 023 (Task handoff), P1 proposal 026 (Parking lot triage) and P2 proposal 037 (Session retrospective), all now awaiting Windows validation, plus independent feature UX-WRAPUP-001 for the new wrap-up helpers and 18 independent task-configuration, application-catalogue and workspace-preferences UX improvements. It also pays the required balanced puzzle (9 families plus pool expansion), theme (2 new complete families plus 12 historical remediations) and independent UX (18 improvements) taxes. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `WrapUpNotes.cs` adds pure models and helpers with no file or launch side effects: `ParkingItem` and `ParkingTriage` for original-text parsing, hidden `<!-- triage:... -->` category markers, Idea/Follow-up/Distraction/Future task/Unsorted handling, literal search, grouping, visible source-link promotion blocks, duplicate-safe append and multiline retention; `SessionRetrospective` and `SessionRetrospectives` for deterministic accepted-data summaries and optional obstacles/reflection composition without elapsed-time or attention claims; and `TaskHandoff` for configured-destination validation and explicit parked-item copy validation.
- `MainWindow.WrapUp.cs` adds three optional dialogs through the shared bounded `WriterDialog`/`WriterActions` helpers. `ShowParkingTriage` offers category rows, live literal search, group filter, live count/status, explicit Save for the current task parking lot and confirmed copy to another configured task using the existing destination checkpoint (preserving every other field, skipping duplicates, adding source links, never launching resources). `ShowTaskHandoff` shows the read-only accepted transition summary, loads/saves the resume note through existing `LoadHandoff`/`SaveHandoff`, and copies confirmed selected parked ideas into another configured task without changing the source. `ShowSessionRetrospective` shows accepted summary text, editable obstacles/reflection, live copy preview and explicit Copy summary with no file writes or background tracking. `MainWindow.DashboardExtras.cs` and `MainWindow.CommandCenter.cs` expose all three actions from Task home, Focus desk and command search; `MainWindow.WrapUp.cs` is recorded in `docs/POPUP_AUDIT.md`.
- `TaskConfigurationWindow.cs`, `ApplicationCatalogWindow.cs` and `WorkspacePreferencesWindow.cs` carry the 18 independent UX improvements listed below. No save validation, discovery, selection, launch or draft semantics changed and no new stored data was added.
- `Tests/FocusTasks.Tests.csproj` links `WrapUpNotes.cs`; `Tests/Program.cs` adds pure parsing/grouping/search/category/source-link/duplicate/destination/summary/reflection assertions, updates puzzle and theme expectations, and adds diversity/remediation assertions.

### Per-commit taxes

- Puzzle: 9 new balanced families IDs 457–465: Numerical — Daily page quotient; Wordplay — Adjacent alphabet pairs in word; Ciphers — Odd-even position cipher; Deduction & comprehension — Two-day workshop total; Patterns & spatial — Diagonally adjacent cell count; Vocabulary — Three-of-a-kind word group; Card puzzles — Heart fraction after removals; Word deduction — Unique-letter alphabetical pick; Minigames — Adjacent swap sorting moves. Stable IDs 457 → 466, selectable families 441 → 450, groups 49 → 50 each. Curated banks grow 82 → 84 pairs; five-letter words 105 → 107; visual symbols 88 → 90; broad definitions 188 → 190; people/object pools 88 → 90; game symbols and colors 86 → 88; contextual and instrument banks 94 → 96; part-of-speech and negative-prefix pools 84 → 86; adjective degrees 82 → 84 (81 observed unique tuples); syllable groups 32 → 34; classification grows 5,076 → 5,192 across 62 categories (58 at 86; finite 50/50/52/52 unchanged); practice cards remain 58; declarations 126 → 128; certainty branches 38/40 per stage; parameter domain `a` extends through 65. Tense bank grows 80 → 82 examples.
- Theme: 2 new complete eight-appearance families Copper fern workshop and Indigo oat press (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Iris paperstone dawn, Rainfall harbor dusk, Green tea slate dusk, Mulled plum dusk, Milkglass compass, Citrus fern paper, Petal ivory stationery, Nocturnal cartography, Spruce ink archive, Garnet ink library, Cobalt mist folio dawn and Vanilla clay dawn. Authored palettes 2,184 → 2,200; named families 1,347 → 1,349; total appearances 10,776 → 10,792; each permanent phase 2,694 → 2,698; each subdivision 1,347 → 1,349; reviewed companions 2,908 → 2,992; legacy companions 5,684 → 5,600; generated companions remain 8,592. The 100 changed/new appearances meet 4.5:1 with minimum 5.0007505:1; the full catalogue minimum remains 4.5028075:1. Subphase classes, tuple uniqueness, fonts, aliases, seeds and Researcher mapping are preserved.
- Independent UX: 18 improvements across task configuration, application catalogue and workspace settings (numbered ledger below).

### Independent UX tax ledger · task configuration, application catalogue and workspace settings

All 18 entries are independent improvements in existing source, preserve exact records and task isolation, and add no stored data:

1. Task configuration editor, validation results, action feedback and Validate/Save/Cancel actions have accessible names, help text and stateful tooltips.
2. Task configuration header has a polite live draft summary with current line and character counts.
3. Task configuration supports F5 and Ctrl+Enter to validate without saving, with shortcut help.
4. Task configuration supports Ctrl+S to validate and save, with failure feedback preserved.
5. Task configuration Restore loaded text requests confirmation, resets the draft to the loaded text, reports the result, returns focus and explains why disabled when unchanged.
6. Task configuration Copy source uses stateful disabled reasons and subject-aware clipboard feedback without validating or saving.
7. Application catalogue search, match mode, category, result order and result count have accessible names, help text and tooltips.
8. Application catalogue Shortlist only checkbox stays synchronized with the temporary shortlist and explains why disabled when empty.
9. Application catalogue Escape clears search only from search or results, returns focus and reports that other filters remain.
10. Application catalogue Reset filters, Clear search, First and Last actions expose stateful tooltips, disabled reasons and result feedback.
11. Application catalogue clipboard actions use subject-aware feedback for application details, names, descriptions, executable filenames, visible tables and categories.
12. Application catalogue Ctrl+Home and Ctrl+End select and reveal the first or last result without changing filters.
13. Workspace settings preview-area selector has accessible name, help text, tooltip and selection feedback without changing the draft.
14. Workspace settings Show live preview checkbox has accessible name, help text and tooltip explaining draft persistence.
15. Workspace settings font override controls have accessible names, help text and stateful Keep current fonts/Clear overrides/Use matching preset fonts reasons.
16. Workspace settings Save has validation-aware stateful tooltip and disabled reason, while Reset explains confirmation and draft-only effect.
17. Workspace settings supports Ctrl+S save and Ctrl+1–7 section shortcuts with tabs help text, operation feedback and unchanged draft behavior.
18. Workspace settings contrast/changed-section/copy/operation live regions and sliders have accessible names/help plus stateful Revert tooltips and disabled reasons.

### Tests and living documentation

`Tests/Program.cs` updates puzzle, classification, declaration, certainty and theme counts, adds diversity/answer-contract coverage for IDs 457–465, adds theme assertions for the two new families and 12 remediations, and adds pure assertions for parking parsing/categories/search/grouping/promotions, duplicate handling, destination validation, handed-off copy text, retrospective composition and no-tracking wording. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md, docs/POPUP_AUDIT.md and docs/ROADMAP_ACCEPTANCE.json. Proposal counts are 47 awaiting Windows, 0 partial and 53 unassessed; independent feature UX-WRAPUP-001 brings independent features to 32. Source-only checks cover JSON parse and ledger invariants, only proposals 023/026/037 plus the new independent feature changed, changed-file inventory, UTF-8 without conflict markers, balanced C# delimiters, XAML XML parse, handler wiring, puzzle counts/balance/unique classification, theme counts/contrast/unique keys, helper wiring and stale living-doc count checks. Debug/Release builds, the C# regression project and Windows/WPF interaction remain owner-run work.

## Optional session planning, workload adjustment and minimum viable progress pass · proposals 022, 036 and 039

This source-only pass follows `7df2b18` on `review/native-titlebar-compatibility`. It implements P1 proposal 022 (Session planning extension), P1 proposal 036 (Workload adjustment) and P1 proposal 039 (Minimum viable progress), all now awaiting Windows validation, plus independent feature UX-SESSIONPLAN-001 for the new session-planning helpers and 18 independent group-picker, running-window-picker and executable-picker UX improvements. It also pays the required balanced puzzle (9 families plus pool expansion), theme (2 new complete families plus 12 historical remediations) and independent UX (18 improvements) taxes. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `SessionPlanning.cs` adds pure validators and models: `SessionPlanObjective` and `SessionPlan` for optional objective/resource/estimate selections, `TryReadMinimumTarget` for blank/zero/positive smaller-than-target parsing, `TryCreatePlan` for estimate validation, duplicate removal and unlabeled-objective rejection, and `WorkloadAdjustment` with `TryAdjustWorkload` and `WorkloadTimeline` for smaller nonnegative target revisions that preserve recorded work and reject minimum conflicts without judgment. `SessionPlan.Summary` and `.Details` supply read-only session text; resource selection never opens or launches anything.
- `FocusProgress.cs` adds optional `MinimumTarget`, `IsMinimumReached`, `MinimumRemaining` and `MinimumSummary`, plus a `TryCreate` overload that validates a positive minimum smaller than the target while zero or null clears it. Older checkpoints load with a null default. `FocusCompanion.cs` extends `FocusTaskCheckpoint.IsValid` to accept only a smaller optional minimum. `FocusProgressWindow.cs` adds the optional minimum field, live progress/minimum display, Intention-tab minimum summary, copy-goal inclusion and workload preview/Apply controls in the Progress tab; save validates minimum and workload constraints without changing Cancel behavior or exit rules.
- `MainWindow.xaml.cs` expands the existing Plan focus session dialog with a collapsed Optional session plan expander containing saved primary/additional objectives, configured task resource names and an optional session-only whole-minute estimate. Invalid estimate text disables Start with plain feedback; no optional field is required; Cancel returns before switching task or clearing tabs; accepted plans stay session-local and appear on Task home, Focus desk and the read-only Session plan window. Dashboard/desk/IntentionSummary include minimum viable progress text, and `OpenFocusTools` records a distinct Workload adjusted timeline line when the saved target differs. `MainWindow.SessionPlanning.cs` and `MainWindow.CommandCenter.cs` add Session plan…, Adjust workload and minimum-progress discoverability.
- `WorkspaceGroupPicker.cs`, `RunningWindowPicker.cs` and `ExecutablePickerWindow.cs` carry the 18 independent UX improvements listed below. No discovery, selection, launch or attachment semantics changed and no new stored data was added.

### Per-commit taxes

- Puzzle: 9 new balanced families IDs 448–456: Numerical — Weighted pair total; Wordplay — First-letter anagram clue; Ciphers — Cumulative backward cipher; Deduction & comprehension — Median tally person; Patterns & spatial — Same row or column count; Vocabulary — Animal home noun; Card puzzles — Red face-card count; Word deduction — Letter removal remainder; Minigames — Misere one-or-two take-away. Stable IDs 448 → 457, selectable families 432 → 441, groups 48 → 49 each. Curated banks grow 80 → 82 pairs; five-letter words 103 → 105; visual symbols 86 → 88; broad definitions 186 → 188; people/object pools 86 → 88; game symbols and colors 84 → 86; contextual and instrument banks 92 → 94; part-of-speech and negative-prefix pools 82 → 84; adjective degrees 80 → 82; syllable groups 30 → 32; classification grows 4,960 → 5,076 across 62 categories (58 at 84; finite 50/50/52/52 unchanged); practice cards remain 58; declarations 124 → 126; certainty branches 36/38 per stage; parameter domain `a` extends through 63.
- Theme: 2 new complete eight-appearance families Aster tram journal and Sienna rooftop folio (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Plum smoke dusk, Meadow stone dawn, Tea olive dusk, Violet ash dusk, Chalk opal archive, Lemon thyme folio, Bluebell porcelain letter, Nightfall compass, Forest peat ledger, Damson velvet archive, Silver reed dawn and Buttercream clay dawn. Authored palettes 2,168 → 2,184; named families 1,345 → 1,347; total appearances 10,760 → 10,776; each permanent phase 2,688 → 2,694; each subdivision 1,345 → 1,347; reviewed companions 2,824 → 2,908; legacy companions 5,768 → 5,684; generated companions remain 8,592. The 100 changed/new appearances meet 4.5:1 with minimum 4.936129:1; the full catalogue minimum remains 4.502808:1. Subphase classes, tuple uniqueness, fonts, aliases, seeds and Researcher mapping are preserved.
- Independent UX: 18 improvements across group, running-window and executable pickers (numbered ledger below).

### Independent UX tax ledger · session planning, workload revision and picker controls

All 18 entries are independent improvements in existing source, preserve exact records and task isolation, and add no stored data:

1. Group picker selected-resource preview search has accessible name/help, Escape clears only the preview filter and live count plus expander header show matched selected resources.
2. Group picker sort, scope and member/exact-search controls expose accessible names, help text and tooltips explaining view-only effects.
3. Group picker Reset filters, Clear search, Remove grouping and Copy visible groups expose stateful tooltips and disabled reasons; empty filters describe recovery.
4. Group picker Locate current group and Find similar group explain why disabled and report success, no match, missing name or hidden group.
5. Group picker assignment, preview, copy, draft and create actions have stateful disabled reasons; clipboard feedback names copied groups, resources, moves or visible groups.
6. Group picker Enter on an exact existing group clears conflicting filters, selects that group and reports it.
7. Running-window picker filter expander, sort, match mode and checkboxes have accessible names/help/tooltips; Match case explains its disabled state in Exact process ID mode and is not counted as an active filter then.
8. Running-window picker Alt+F toggles Filters and sorting and reports expanded/collapsed feedback.
9. Running-window picker Reset filters and Clear search expose stateful disabled reasons and result counts or remaining filters; empty results distinguish no known windows from no matches.
10. Running-window picker acceptance, copy and multi-selection tools expose stateful tooltips and disabled reasons, including one-per-process and invert-selection availability.
11. Running-window picker selected-window details use a polite live region with accessible name/help and disclosure help; copy feedback names copied window details, titles, process IDs or executable path.
12. Running-window picker executable identity disclosure and last-refresh status have accessible metadata; Refresh explains F5, records failed refreshes and keeps read-only discovery wording.
13. Executable picker filename and search status have accessible names/help/live metadata; read-only supplied filenames explain why and status mentions Enter-to-search and browse routes.
14. Executable picker search progress and Stop search have accessible names/help and stateful enabled/disabled reasons through running, cancelled and finished states.
15. Executable picker filter expander and filter/sort controls have accessible names/help/tooltips; header and live result count show active filter count and recovery guidance.
16. Executable picker result actions expose stateful tooltips and disabled reasons for busy, no-selection, no-results, hidden-result, missing-folder and invalid-filename states.
17. Executable picker selected executable details use a polite live region with accessible help; clipboard feedback names copied path, containing folder, filename, visible paths or visible folders.
18. Executable picker Ctrl+F focuses result search, Alt+R resets result filters with feedback, and the result row menu adds Check selected file, Remove selected result and Clear selection.

### Documentation review and source-only validation

`Tests/Program.cs` updates puzzle, classification, declaration, certainty and theme counts, adds diversity contract coverage for IDs 448–456, adds pure assertions for minimum viable progress, workload adjustment, session-plan validation and theme remediation, and updates `FocusTasks.Tests.csproj` to link `SessionPlanning.cs`. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md, docs/POPUP_AUDIT.md and docs/ROADMAP_ACCEPTANCE.json. Proposal counts are 44 awaiting Windows, 0 partial and 56 unassessed; independent feature UX-SESSIONPLAN-001 brings independent features to 31. Source-only checks cover JSON parse and ledger invariants, only proposals 022/036/039 plus the new independent feature changed, changed-file inventory, UTF-8 without conflict markers, balanced C# delimiters, XAML XML parse, handler wiring, puzzle counts/balance/unique classification, theme counts/contrast/unique keys, helper wiring and stale living-doc count checks. Debug/Release builds, the C# regression project and Windows/WPF interaction remain owner-run work.

## Accessible undo, status announcements and keyboard navigation map pass · proposals 049, 093 and 091

This source-only pass follows `1689a22` on `review/native-titlebar-compatibility`. It implements P1 proposal 049 (Accessible undo notifications), P1 proposal 093 (Accessible status announcements) and P1 proposal 091 (Keyboard navigation map), all now awaiting Windows validation, plus independent feature UX-COMMUNICATION-001 for the new communication helpers and 18 related tab-manager, theme-gallery and history UX improvements. It also pays the required balanced puzzle (9 families plus pool expansion), theme (2 new complete families plus 12 historical remediations) and independent UX (18 improvements) taxes. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `WorkspaceCommunication.cs` adds pure policies. `UndoNotice` and `UndoNoticeController` issue monotonic tokens for one active exact-token offer, replace older offers and reject stale or repeated consumption. `StatusAnnouncementKind`, `WorkspaceAnnouncements` and `StatusAnnouncementPolicy` implement Off/Important/Standard/All verbosity, whitespace collapsing, 160-character concise text and two-second identical kind/text coalescing. `KeyboardRegion` and `WorkspaceNavigationMap` detect the focused region and build toolbar, resource, notebook and footer entries with effective saved shortcuts, availability, current marker, fixed Ctrl+Shift+F12 recovery and local-input policy.
- `MainWindow.Communication.cs` and `MainWindow.xaml` add a hidden polite `StatusAnnouncer`, a nonmodal footer `UndoNoticeBar` with dynamic Undo and Dismiss buttons, and the read-only Keyboard navigation map dialog with region list, detail pane, Copy map, Focus selected region, Keybindings… route and notebook-unavailable feedback. Quick checklist completion and quick progress adjustment offer exact-token undo validated against task, session, step index or progress snapshot; offering does not move focus, and bar activation or dismissal restores prior focus when possible. Checkpoint save success/failure/warning, newly due reminder types, settings/zoom/keybinding saved and error states and optional navigation focus are hooked to concise announcements. Modal puzzle views accept an optional announcement callback so existing feedback regions respect workspace verbosity without reading private notebook or task text.
- `FocusCompanion.cs` adds the persisted `StatusAnnouncementLevel` preference defaulting to Standard with validation; `WorkspacePreferencesWindow.cs` adds the Behavior selector and change tracking; `WorkspaceGuidance.cs` includes announcement state in accessibility and settings-dependency guidance. `WorkspaceKeybindings.cs`, `MainWindow.Keybindings.cs` and `MainWindow.CommandCenter.cs` add five local Workspace actions: Focus task toolbar Ctrl+Shift+F3, Focus resource content Ctrl+Shift+F4, Focus notebook editor Ctrl+Shift+F5, Focus footer actions Ctrl+Shift+F6 and Keyboard navigation map Ctrl+Shift+M. Focus moves use visible tabbable controls, fall back to the resource frame, report unavailable notebook state and never touch foreign input or recovery.
- `WorkspaceTabManager.cs`, `WorkspacePalettePicker.cs` and `FocusHistoryWindow.cs` carry the 18 independent UX improvements: tab-manager search Help fields and Escape/Down/Ctrl+F shortcuts, live active-filter count, Clear filters disabled/count feedback, empty-result context menu feedback, subject-aware clipboard feedback, Show all hidden and Locate current tab feedback; theme-gallery clear-search disabled reason/name, Show all phases/Clear theme family stateful tooltips, favorite and custom-color/random-preview disabled reasons, Home/End card movement, gallery name/help, favorite-toggle name/state/count feedback and dynamic empty-state count/reset; history advanced-filter tooltip/help/Alt+A feedback, quick-range/clear-date help, exact date-range confirmation, records-per-page accessible help/feedback, dynamic empty-state count/reset state and Escape clearing search only. See UX-COMMUNICATION-001 in the ledger for the numbered Windows checks.

### Per-commit taxes

- Puzzle: 9 new balanced families IDs 439–447: Numerical — Adjacent difference total; Wordplay — Vowel rotation transform; Ciphers — Keyboard-right cipher; Deduction & comprehension — Queue position total; Patterns & spatial — King distance on grid; Vocabulary — Young animal noun; Card puzzles — Black-red balance after removals; Word deduction — Endpoint alphabet gap; Minigames — One-to-three take-away. Stable IDs 439 → 448, selectable families 423 → 432, groups 47 → 48 each. Curated banks grow 78 → 80 pairs; five-letter words 101 → 103; visual symbols 84 → 86; broad definitions 184 → 186; people/object pools 84 → 86; game symbols and colors 82 → 84; contextual and instrument banks 90 → 92; part-of-speech and negative-prefix pools 80 → 82; syllable groups 28 → 30; classification grows 4,844 → 4,960 across 62 categories (58 at 82; finite 50/50/52/52 unchanged); practice cards remain 58; declarations 122 → 124; certainty branches 34/36 per stage; parameter domain `a` upper bound expands 59 → 61.
- Theme: 2 new complete eight-appearance families Baltic sailcloth and Saffron kiln (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Mauve blueprint dawn, Slate monsoon dusk, Moss lantern dusk, Shell ivory atlas, Spring quince folio, Porcelain coral letter, Midnight ferrotype, Juniper ink cellar, Cocoa eclipse ledger, Celestial linen dawn, Rose quartz paper dawn and Harbor glass dusk. Authored palettes 2,152 → 2,168; named families 1,343 → 1,345; total appearances 10,744 → 10,760; each permanent phase 2,686 → 2,688; each subdivision 1,343 → 1,345; reviewed companions 2,740 → 2,824; legacy companions 5,852 → 5,768; generated companions remain 8,592. The 600 changed/new foreground/surface comparisons meet 4.5:1 with minimum 4.519916:1; the full catalogue minimum remains 4.502808:1. Exact subphase and tuple uniqueness are covered by source tests; no WPF rendering was performed.
- Independent UX: 18 numbered improvements across `WorkspaceTabManager.cs`, `WorkspacePalettePicker.cs` and `FocusHistoryWindow.cs`, recorded as UX-COMMUNICATION-001 in the ledger with detailed Windows checks in TESTING.md. The only new persisted field is `StatusAnnouncementLevel` in workspace preferences; existing defaults load as Standard and storage remains compatible.

### Per-commit catalogue and review

`Tests/Program.cs` updates puzzle groups/selectable/stable counts, curated observed pools, expanded pools, classification totals, declaration and certainty counts, and adds diversity coverage for IDs 439–447. Theme tests update authored/family/total/phase/subdivision/reviewed/legacy counts and add the two new families plus 12 remediations. New pure tests cover undo offer/replacement/stale-token/consume/clear, announcement verbosity/text sanitization/coalescing, navigation-map regions/shortcuts/availability/recovery policy and preference validation. `Tests/FocusTasks.Tests.csproj` links `WorkspaceCommunication.cs`. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md, docs/POPUP_AUDIT.md and docs/ROADMAP_ACCEPTANCE.json. Proposal counts are 41 awaiting Windows, 0 partial and 59 unassessed; independent feature UX-COMMUNICATION-001 brings independent features to 30. Source-only checks cover JSON ledger invariants, only proposals 049/091/093 plus the new independent feature changed, UTF-8/conflict markers, balanced C# delimiters, XAML parse, handler wiring, source count checks, documentation counts and `git diff --check`. Debug/Release builds, C# regression execution and Windows/WPF interaction remain owner-run work.

## Contextual shortcuts, accessibility overview and settings dependencies pass · proposals 045, 054 and 047

This source-only pass follows `aca840c` on `review/native-titlebar-compatibility`. It implements P1 proposal 045 (Contextual shortcut reference), P1 proposal 054 (Accessibility overview) and P1 proposal 047 (Settings dependency indicators), all now awaiting Windows validation, plus independent feature UX-GUIDANCE-001 for the new guidance helpers and 18 related picker, history and progress UX improvements. It also pays the required balanced puzzle (9 families plus pool expansion), theme (2 new complete families plus 12 historical remediations) and independent UX (18 improvements) taxes. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Implementation summary

- `WorkspaceGuidance.cs` adds pure guidance helpers. `WorkspaceShortcutReference` detects focused-editor versus workspace scope, builds rows from `WorkspaceKeybindings.Effective`, searches action/scope/chord/state, reports saved validation issues without changing fallback bindings, detects conflicts, formats copy text and states the fixed native/recovery reservation note. `WorkspaceAccessibility` builds six central sections (contrast, typography, sizing/visibility, motion/comfort, shortcuts, assistive guidance) from accepted settings and `SystemParameters.HighContrast`, with an honest untested-certification and no-global-reduced-motion statement. `WorkspaceSettingsGuidance` explains typography inheritance/overrides, auto-fit instruction bounds, visual comfort tint/suspension/high contrast, compact next-session scope, future-session history/spoken defaults, shortcut profile/masking scope, notebook preview/zoom separation and task-theme overrides.
- `MainWindow.Guidance.cs` adds `ShowShortcutReference` and `ShowAccessibilityOverview` modal dialogs through the shared writer dialog factory. The shortcut sheet opens in the focused context, offers scope/all-scopes and search filters, live saved-state feedback, Copy shortcuts and an **Open keybindings…** route; it is read-only and never installs key handlers. The accessibility overview lists sections with current state, Copy overview, Escape cancellation and direct routes to Theme, Typography, Sizing, Comfort, Keybindings or the shortcut reference. `MainWindow.CommandCenter.cs` registers both routes.
- `WorkspacePreferencesWindow.cs` adds a live **Settings dependencies** indicator list to the preview and includes the same lines in Copy live preview summary. Draft-only related-section buttons select existing tabs without enabling, changing or applying values. The preview recomputes dependencies from `Read()` whenever the draft changes.
- `WorkspacePicker.cs`, `FocusHistoryWindow.cs` and `FocusProgressWindow.cs` carry the 18 independent UX improvements: picker search Help/Escape/Ctrl+F/Down movement, shared disabled-reason tooltips/help text, menu disabled reasons, empty-row menu feedback and subject-aware copy feedback; history auto-refresh/manual-refresh help, named paging controls and tooltips, disabled-reason states for copy/clear/reset/advanced-reset/swap/page-jump/context actions; progress template apply/restore, reset-ticks, parking clear/export, saved-break restore, Ctrl+Enter step entry, live goal/plan copy feedback and restore availability.

### Per-commit taxes

- Puzzle: 9 new balanced families IDs 430–438: Numerical — Consecutive even product; Wordplay — Middle letter removal; Ciphers — Alternating neighbour cipher; Deduction & comprehension — Relative height second; Patterns & spatial — Diagonal neighbour count; Vocabulary — Collective animal noun; Card puzzles — Below-rank suit count; Word deduction — Alphabetical cut count; Minigames — Chomp bite remainder. Stable IDs 430 → 439, selectable families 414 → 423, groups 46 → 47 each. Curated banks grow 78 → 80 pairs; five-letter words 99 → 101; visual symbols 82 → 84; contextual and instrument banks 88 → 90; broad definitions 182 → 184; classification grows 4,728 → 4,844 across 62 categories (58 at 80; finite 50/50/52/52 unchanged); practice cards remain 58; declarations 120 → 122; certainty branches 32/34 per stage. Parameter domain `a` upper bound expands 57 → 59.
- Theme: 2 new complete eight-appearance families Cobalt conservatory and Linen archipelago (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Royal ultraviolet, Lagoon ceramic dawn, Paprika suede dawn, Periwinkle drafting dawn, Storm signal dusk, Olive military canvas dusk, Mulberry opera dusk, Aquamarine laboratory, Peach sherbet ledger, Polar monochrome, Neon amethyst cave and Oxide red terminal. Authored palettes 2,136 → 2,152; named families 1,341 → 1,343; total appearances 10,728 → 10,744; each permanent phase 2,682 → 2,686; each subdivision 1,341 → 1,343; reviewed companions 2,656 → 2,740; legacy companions 5,936 → 5,852; generated companions remain 8,592. All required foreground/surface comparisons pass 4.5:1 with minimum 4.579629:1 for this pass's changed/new entries; the full catalogue minimum remains 4.502808:1.
- Independent UX: 18 numbered improvements across `WorkspacePicker.cs`, `FocusHistoryWindow.cs` and `FocusProgressWindow.cs`, recorded as `UX-GUIDANCE-001` in the ledger with detailed Windows checks in TESTING.md. No new persisted fields or storage formats are added.

### Documentation review and source-only validation

`Tests/Program.cs` updates puzzle, theme, declaration and certainty counts; adds diversity coverage for IDs 430–438; adds pure helper assertions for shortcut context/search/saved issues, accessibility overview sections/high contrast/honest guidance, and settings dependency indicators. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md, docs/POPUP_AUDIT.md and docs/ROADMAP_ACCEPTANCE.json. Proposal counts are 38 awaiting Windows, 0 partial and 62 unassessed; independent feature UX-GUIDANCE-001 brings independent features to 29. Source-only checks cover JSON ledger invariants, only proposals 045/047/054 plus the new independent feature changed, UTF-8/conflict markers, balanced C# delimiters, XAML parse, handler wiring, puzzle/theme counts, classification uniqueness, documentation counts and `git diff --check`. Debug/Release builds, C# regression execution and Windows/WPF interaction remain owner-run work.

## Notebook writing aids, reference review and advanced replacement pass · proposals 010, 080 and 069

This source-only pass follows `30ef0a6` on `review/native-titlebar-compatibility`. It implements P2 proposal 010 (Advanced search and replacement), P2 proposal 080 (Reference link review) and P2 proposal 069 (Writing readability aids), all now awaiting Windows validation, plus independent feature UX-WRITING-001 for notebook writing/reference helpers and the 18 related picker, exit-review and history UX improvements. It also pays the required balanced puzzle (9 families plus pool expansion), theme (2 new complete families plus 12 historical remediations) and independent UX (18 improvements) taxes. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Advanced search and replacement · proposal 010

`NotebookWritingAids.cs` adds `NotebookAdvancedSearch` with parsed heading scopes, bounded .NET regex timeout (150 ms) and 5000-match limit, whole-word filtering, exact match/replacement snippets and exact proposed source. `MainWindow.NotebookWritingAids.cs` provides the advanced find-and-replace dialog with literal/regex mode, match-case/whole-word options, heading scope, debounced preview, match navigation, locate-match source selection and one undoable Replace all after page/task/editor/source recheck. Invalid regular expressions, empty-match patterns and stale snapshots decline without editing.

### Reference link review · proposal 080

`NotebookReferenceReview.Review` performs local-only checks of inline links, internal notebook targets, reference-style definitions and uses, duplicate/empty definitions, missing definitions, invalid or suspicious URLs and unclosed inline links with exact line/offset data. The dialog lists findings with locate action and unique external http(s) URLs. External URL verification is explicit opt-in, unauthenticated, cookie-free, no-redirect, bounded to 30 unique links with an 8-second per-request timeout and cancellation; it reports reachability only and never bypasses task navigation policy or authentication.

### Writing readability aids · proposal 069

`NotebookWritingAids.Analyze` produces presentation-only paragraph, sentence and long-line markers while excluding headings, code blocks and fenced code. The optional reading view exposes paragraph focus, sentence focus, Previous/Next navigation, adjustable column width (40–110 characters), line spacing (1.3–2.2) and long-line markers (100+ characters). It never edits source, makes grammar claims, records attention or requires storage; the active source is reported unchanged on close.

### Independent UX tax ledger · picker, exit review and history

All 18 entries are independent improvements in existing source, preserve exact records and task isolation, and add no stored data:

1. Workspace picker: list item help text exposes the full detail for assistive technology.
2. Workspace picker: Ctrl+Backspace clears the search query.
3. Workspace picker: Alt+Down moves focus from search to results.
4. Workspace picker: Escape from results clears search or returns focus to search.
5. Workspace picker: focusing results selects the first result when none is selected.
6. Workspace picker: row menu copies the source button tooltip into the menu item.
7. Exit review: live word, character and line counts for the resume-note draft.
8. Exit review: Clear draft note action with disabled empty state.
9. Exit review: Copy summary as Markdown action.
10. Exit review: parked-thoughts copy uses shared failure-reporting feedback.
11. Exit review: Ctrl+Enter saves a nonempty resume note.
12. Exit review: saved/draft baseline state indicator.
13. Exit review: save action disabled for empty or unchanged drafts.
14. History: Yesterday quick date-range button.
15. History: Alt+A toggles advanced filters.
16. History: Shortest non-break time sort option.
17. History: Earliest checkpoint first sort option.
18. History: search tooltip and help text show live matching/total session counts.

### Puzzle and theme tax accounting

- Puzzle: 9 new families IDs 421–429 in category-balanced order: Numerical — Arithmetic progression step; Wordplay — Consonant mirror word; Ciphers — Alternating letter code; Deduction & comprehension — Circular seating order; Patterns & spatial — Grid path intersection count; Vocabulary — Portmanteau source word; Card puzzles — Card rank midpoint; Word deduction — Wordle exact-position count; Minigames — Mancala stone remainder. Stable IDs 421 → 430, selectable families 405 → 414, groups 45 → 46 each. All 26 curated banks grow 76 → 78 pairs; five-letter words 97 → 99; visual symbols 80 → 82; contextual and instrument banks 86 → 88; broad definitions 180 → 182; classification grows 4,612 → 4,728 across 62 categories (58 at 78; finite 50/50/52/52 unchanged); practice cards remain 58; declarations 118 → 120; certainty branches 30/32 per stage; two duplicate classification entries from the prior source were corrected (`sinhalite` mineral duplicate replaced with `leucite`, duplicate `Birman` cat breed replaced with `Chantilly-Tiffany`) keeping unique literals. Parameter domain `a` expands 6..54 to 6..56. Other expandable pools grow by two.
- Theme: 2 new complete eight-appearance families Quill margin and Woven index (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Oatmilk atelier dawn, Glacier lilac dawn, Olive press dusk, Rosewood ink dusk, Pearlescent bookbinder, Lemon verbena paper, Icy periwinkle folio, Inkwell meteorite, Cedar nocturne, Aubergine chronicle, Seaglass correspondence dawn and Honeyed linen dawn. Authored palettes 2,120 → 2,136; named families 1,339 → 1,341; total appearances 10,712 → 10,728; each permanent phase 2,678 → 2,682; each subdivision 1,339 → 1,341; reviewed companions 2,572 → 2,656; legacy companions 6,020 → 5,936; generated companions remain 8,592. All 600 required foreground/surface comparisons pass 4.5:1 with minimum 4.550046:1; complete tuple uniqueness and exact subphase classification verified across authored and reviewed entries.

### Documentation review and source-only validation

`Tests/Program.cs` updates puzzle, theme, declaration and certainty counts; adds diversity coverage for IDs 421–429; adds pure helper assertions for advanced replace, reference review, writing aids and the new UX helpers; and updates ledger/current counts. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md, docs/POPUP_AUDIT.md and docs/ROADMAP_ACCEPTANCE.json. Proposal counts are 35 awaiting Windows, 0 partial and 65 unassessed; independent feature UX-WRITING-001 brings independent features to 28. Source-only checks cover JSON parse and ledger invariants, only proposals 010/080/069 plus the new independent feature changed, UTF-8/conflict markers, balanced C# delimiters, XAML parse, handler wiring, puzzle/theme counts, classification uniqueness, documentation counts and `git diff --check`. Debug/Release builds, C# regression execution and Windows/WPF interaction remain owner-run work.

## Notebook references, table editing and footnote management pass · proposals 004, 063 and 064

This source-only pass follows `bae10d6` on `review/native-titlebar-compatibility`. It implements P2 proposal 004 (Internal notebook links and backlinks), P2 proposal 063 (Table editing assistant) and P2 proposal 064 (Footnote and reference manager), all now awaiting Windows validation, plus independent feature UX-REFERENCES-001 for notebook reference helpers and the 18 related progress, preferences and tab-manager UX improvements. It also pays the required balanced puzzle, theme and independent UX taxes (18 UX improvements). No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Internal notebook links and backlinks · proposal 004

`NotebookReferences.cs` adds `NotebookInternalLinks` for stable `notebook://page/<guid:N>#<slug>` targets, page and heading search options, link scanning with exact source bounds, target resolution, backlink collection and broken-target counts. Page renames stay resolved by page identifier and never rewrite stored links. `MainWindow.NotebookReferences.cs` lists internal links and backlinks with broken badges, locates exact source spans only when captured snapshots still match, opens resolved pages or heading anchors, refreshes toolbar badges on analysis, and inserts a searched page or heading link at the verified selection as one undoable edit. External links are preserved and never treated as internal.

### Table editing assistant · proposal 063

`NotebookTableAssistant` detects simple GFM pipe tables with exact spans, escaped-pipe preservation and per-column alignments, and declines table-like syntax containing inline-code pipes or unequal columns. `NotebookTableModel` provides independent editable header and body cells, row add/remove/move, column add/remove/move with last-column protection, alignment controls and formatting that preserves original pipe style and line endings. The table dialog shows an editable grid, alignment selectors, row/column operations and an exact proposed Markdown preview; Apply rechecks the captured page, task, editor, source and table span, then replaces only the exact table span as one undoable edit.

### Footnote and reference manager · proposal 064

`NotebookFootnotes` scans parsed definition and use tokens while ignoring fenced code, inline code spans and escaped markers, summarizes labels with missing, duplicate and unused badges, generates unique labels, and plans insertion or explicit rename with exact token bounds. The manager lists definitions, uses and issue badges, navigates to exact definition or use tokens, inserts a reference at the selection plus an appended definition, and previews a full-source explicit rename before applying it as one undoable replacement. Unrelated Markdown is not normalized, and code spans or conflicts are declined.

### Independent UX tax ledger · progress, preferences and tab manager

All 18 entries are independent improvements in existing source, preserve exact records and task isolation, and add no stored data:

1. Progress: draft summary of entered goal and next action.
2. Progress: remove checked steps action.
3. Progress: restore checklist template action.
4. Progress: copy goal independently of saving.
5. Progress: task-defaults preview.
6. Progress: resume-note dirty-state feedback.
7. Preferences: changed-sections summary.
8. Preferences: invalid-color draft summary.
9. Preferences: reading-tint swatch preview.
10. Preferences: restore visibility independently.
11. Preferences: restore behavior independently.
12. Preferences: copy live preview summary.
13. Tab manager: active-filter summary.
14. Tab manager: empty-results recovery with Clear filters.
15. Tab manager: disabled-action tooltips.
16. Tab manager: Alt+Up/Alt+Down reorder.
17. Tab manager: Ctrl+Shift+C copies selected tools.
18. Tab manager: Ctrl+A selects visible results only.

### Puzzle and theme tax accounting

- Puzzle: 9 new families IDs 412–420 in category-balanced order: Numerical — Consecutive range sum; Wordplay — Cyclic letter rotation; Ciphers — Alphabet half code; Deduction & comprehension — Relative order last; Patterns & spatial — Grid rotation coordinate; Vocabulary — Classical root meaning; Card puzzles — Rank interval size; Word deduction — Hangman missing letter; Minigames — Lights Out corner press. Stable IDs 412 → 421, selectable families 396 → 405, groups 44 → 45 each. All 26 curated banks grow 74 → 76 pairs; five-letter words 95 → 97; visual symbols 78 → 80; contextual and instrument banks 84 → 86; broad word definitions 178 → 180; classification grows to 4,612 literals across 62 categories (58 at 76; two 50 and two 52 finite domains unchanged); practice cards remain 58; declarations 116 → 118; certainty branches 28/30 per stage. Other expandable pools grow by two under the existing rules.
- Theme: 2 new complete eight-appearance families Alder colophon and Juniper teahouse (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Peach lithograph, Carbon sextant, Deep moss codex, Claret observatory, Celadon mist dawn, Stormglass dusk, Pearl circuit paper, Snowdrop herbarium, Crimson charcoal press, Nocturne aubergine ledger, Blue linen dawn and Rose porcelain studio. Authored palettes 2,104 → 2,120; named families 1,337 → 1,339; total appearances 10,696 → 10,712; each permanent phase 2,674 → 2,678; each fixed subdivision 1,337 → 1,339; reviewed companions 2,488 → 2,572; legacy companions 6,104 → 6,020. All 600 required foreground/surface comparisons pass 4.5:1 with minimum 5.237346:1; the complete catalogue minimum remains 4.502808:1; 100 new or changed palettes match their luminance/polarity subdivision; generated companions remain 8,592; seed identities, order, fonts, aliases and Researcher mapping are unchanged.

### Documentation review and source-only validation

`Tests/Program.cs` updates puzzle, theme, declaration and certainty counts, adds diversity contract coverage for IDs 412–420, adds pure helper assertions for internal links, footnotes and tables, and covers the new changed-section summary and tab-filter recovery copy. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md, docs/POPUP_AUDIT.md and docs/ROADMAP_ACCEPTANCE.json. Proposal counts are 32 awaiting Windows, 0 partial and 68 unassessed; independent feature UX-REFERENCES-001 was added, bringing independent features to 27. Source-only checks cover JSON parse and ledger invariants, only proposals 004/063/064 plus the new independent feature changed, changed-file inventory, no conflict markers, balanced C# delimiters, puzzle counts/balance, theme counts/contrast, helper wiring and stale living-doc count checks. Debug/Release builds, the C# regression project and Windows/WPF interaction remain owner-run work.

## Notebook structure, folding and outline editing pass · proposals 009, 061 and 062

This source-only pass follows `dedf980` on `review/native-titlebar-compatibility`. It implements P2 proposal 009 (Markdown folding), P2 proposal 061 (Structured outline editing) and P2 proposal 062 (Document structure inspector), all now awaiting Windows validation, plus independent feature UX-NOTEBOOK-003 for notebook structure helpers and the 18 related history, palette-gallery and picker UX improvements. It also pays the required balanced puzzle, theme and independent UX taxes (18 UX improvements). No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI, PR or automation was available under this source-only mandate.

### Parser-derived structure inspector · proposal 062

`NotebookStructure.cs` parses exact original source through `MarkdownParser.ParseExact` and flattens `NotebookStructure.Node` entries for headings, lists, tables, footnotes and fenced blocks with exact original line spans, nesting depth, parent/child relationships and content labels. Parsing uses Markdig's original-source parser and reports only parser-derived spans; it invents no structure and never rewrites text. `MainWindow.NotebookStructure.cs` builds the `NotebookStructurePanel` tree, selects the exact source span on node selection when the captured source snapshot is current, and declines stale snapshots instead of jumping to moved offsets. The panel is optional, session-only, cleared on workspace reset, and adds no task-keyed file, checkpoint property or persisted field. `NotebookMarkdownParser.cs` adds exact-source and heading-label helpers. `MainWindow.xaml`, `MainWindow.xaml.cs`, `MainWindow.NotebookWorkspace.cs`, `MainWindow.WriterTools.cs` and `MainWindow.CommandCenter.cs` wire the toolbar, page-options, shortcut and command-center routes.

### Presentation-only folding · proposal 009

`NotebookStructure.FoldRegions` derives foldable heading-body and fenced-block regions; `FoldPreview` replaces hidden lines with read-only placeholders showing hidden-line counts and automatically reveals lines that match the active search query. `MainWindow.NotebookStructure.cs` keeps fold state per task page for the session, drives the read-only `NotebookFoldView` and `NotebookSecondFoldView` overlays, and provides Fold view, Fold selected, Unfold all and Escape close. Source text is never edited: caret, selection, undo history and search remain authoritative, switching to formatted mode hides the overlay without discarding folds, and task/page switches retain each page's own folds. No fold state is persisted.

### Structured outline editing · proposal 061

`NotebookOutlineMove.Sections` identifies heading sections; `Plan` swaps sibling sections only and preserves exact source spans and CRLF/LF line endings; `AffectedLinks` reports internal heading-anchor links inside moved sections and links elsewhere that point at moved slugs; `Slug` handles heading anchor normalization. `MainWindow.NotebookStructure.cs` provides `ShowNotebookOutlineMove`, which lists sections, supports Move up/Move down buttons and Alt+Up/Alt+Down preview, displays the resulting Markdown and affected links, and applies the replacement through `SelectAll`/`SelectedText` as one undoable source edit after rechecking the captured task, page, editor and source snapshot. Nested or ambiguous siblings, non-sibling moves and stale snapshots are declined without editing. `NotebookMarkdownParser.cs` supplies exact source parsing and heading labels; tests cover moves, line endings, affected links, ambiguity and slug handling.

### Independent UX tax ledger · history, palette gallery and pickers

All 18 entries are independent improvements in existing source, preserve exact records and task isolation, and add no stored data:

1. History: selected-session detail summary with live-region announcement.
2. History: actionable empty state with **Show all sessions** reset.
3. History: Alt+Up/Alt+Down selects the previous/next visible record.
4. History: row action **Copy matching sessions as CSV** copies all filtered rows with RFC 4180 quoting and preserved embedded line breaks.
5. History: unit scope actions and right-click/Shift+F10/Menu-key scope reset.
6. History: **Hide current session** filter excludes the in-progress recording.
7. Palette gallery: **Closest brightness** draft-relative sort.
8. Palette gallery: arrow-key card focus movement with wrap-around.
9. Palette gallery: **Fallback fonts only** filter.
10. Palette gallery: **Previous preview** history list.
11. Palette gallery: compare role, size, sample text and **Changed roles only** persist across re-renders.
12. Palette gallery: Alt+D toggles detailed/compact cards.
13. Palette gallery: light controls keep correct text/background polarity.
14. Palette gallery: summary exposes minimum text contrast.
15. Workspace picker: accessible list-item names combine label and detail.
16. Workspace picker: Shift+F10, Menu key and row right-click open row actions.
17. Workspace picker: explicit copy feedback for empty or refused clipboard writes.
18. Workspace picker: search/results accessibility names and help text.

### Puzzle and theme tax accounting

- Puzzle: 9 new families IDs 403–411 in category-balanced order: Numerical — Reversed-digit difference; Wordplay — Word insertion transform; Ciphers — Phone keypad code; Deduction & comprehension — Stack instruction trace; Patterns & spatial — Grid rectangle count; Vocabulary — Literary device term; Card puzzles — High-card point tally; Word deduction — Hangman miss tally; Minigames — Tower of Hanoi disk position. Stable IDs 403 → 412, selectable families 387 → 396, groups 43 → 44 each. All 26 curated banks grow 72 → 74 pairs; five-letter words 93 → 95; visual symbols 76 → 78; contextual and instrument banks 82 → 84; broad word definitions 176 → 178; classification grows to 4,496 literals across 62 categories (58 at 74; two 50 and two 52 finite domains unchanged); practice cards remain 58; declarations 114 → 116; certainty branches 24/26 → 26/28. Other expandable pools grow by two under existing rules, with fixed domains retained. Pre-existing duplicate literals in touched pools were corrected with one copy kept: `CALIPER`, an `ANCHOR`/`LANTERN` duplicate pair, a `Mira`/`Nell` duplicate pair and a duplicate `compass`; no answer semantics were removed.
- Theme: 2 new complete eight-appearance families Linden bindery and Harbor lantern (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Verdigris after hours, Mulberry archive vault, Saffron midnight ledger, Abyssal blueprint studio, Pistachio vellum dawn, Dusty petal dawn, Blue fog notebook dawn, Rainy graphite dusk, Burnished walnut dusk, Heather evening desk, Opaline sketchbook and Mint theorem paper. Authored palettes 2,088 → 2,104; named families 1,335 → 1,337; total appearances 10,680 → 10,696; each permanent phase 2,670 → 2,674; each fixed subdivision 1,335 → 1,337; reviewed companions 2,404 → 2,488; legacy companions 6,188 → 6,104. All 600 required foreground/surface comparisons pass 4.5:1 with minimum 4.652932:1; the complete catalogue minimum remains 4.502808:1; 100 new or changed palettes match their luminance/polarity subdivision; seed identities, order, fonts, aliases and Researcher mapping are unchanged.

### Documentation review and source-only validation

Updated in place: README feature rows and counts; TESTING current pass and manual qualification checklist; USER_GUIDE notebook structure/folding/outline instructions, theme and puzzle counts and latest family lists; FEATURE_ROADMAP_STATUS table and pending counts; ROADMAP_ACCEPTANCE items 009, 061 and 062 plus independent feature UX-NOTEBOOK-003; POPUP_AUDIT route for the new dialog. Source-only checks validated ledger invariants and counts, puzzle/theme counts, UTF-8 and conflict markers, delimiter balance, documentation totals and `git diff --check`. Compilation, tests and Windows/WPF interaction remain pending with the owner.

## Cabinet presentation, workshop, replay and tax pass · proposals 055, 057 and 060 (previous pass)

This source-only pass follows `17f5000` on `review/native-titlebar-compatibility`. It implements the source side of P3 proposal 055 (Cabinet puzzle workshop), P2 proposal 057 (Puzzle replay and explanation) and P2 proposal 060 (Puzzle presentation customization), all now awaiting Windows validation, and adds independent feature UX-CABINET-002 for the Act 2-inspired cabinet redesign. It also includes the required balanced puzzle, theme and independent UX taxes. The owner-reported compiler errors in FocusExitPrompts.cs at lines 5515–5516 were fixed in the same pass by changing the case 379 label array initializer to `new[]` before `OrderBy`. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI or automation was available under this source-only mandate.

### Act 2-inspired cabinet and presentation customization · proposal 060

`InscryptionSliderView.cs` now draws an Act 2-inspired tray with a themed board surface, labelled lanes and rows, stable card/stat/sigil regions and compact A/H captions when icons or width are limited instead of clipped Power/Health labels. `InscryptionSliderPresentation.cs` adds pure session-only settings (`SliderPresentationSettings`, `SliderPresentation`): independent Compact/Standard/Large tile scale, symbolic local icons with text fallback or always-text sigils, Slow/Normal/Fast/Off slide animation, explicit Reduce motion, high-contrast board override using Windows system colors, live damage preview and card-name visibility. Presentation never changes combat rules, task data, puzzle availability or recovery. Direct upper/lower tile-edge clicks call the same legal `CanMove`/`Move` path; middle click selects; Left/Right/Home/End change lanes; Up/Down slide. Tooltips, accessible names/help text, focus return, undo, reset, hint, solution and skip remain available.

### Cabinet puzzle workshop · proposal 055

`CabinetWorkshopWindow.cs` is a standalone modal editor opened from the cabinet's puzzle tools. It presents a four-by-four card/lock editor, read-only preview, combat explanation, validation status and actions for undo, reset, clear, copy layout, open/save `.pdef`, optional apply-to-puzzle and Close. `SliderWorkshop` provides `AllowedCards`, `Empty` and copy-safe `SetCell`, preserving unrelated cards and locks and validating every edit through `InscryptionSliderBoard.Parse`. Unknown, unsupported or malformed input is rejected with visible feedback and leaves the current board unchanged. No mods, assemblies, wagering or compulsory play are introduced; closing or cancelling never requires a solution and skip/emergency recovery remain independent.

### Puzzle replay and explanation · proposal 057

`SliderReplay.Build` produces deterministic ordered steps from a board snapshot: a Model step disclosing the local single-attack limits and any recognized outside-phase sigils, four lane setup steps, resolution trace lines from `Evaluate`, and a final direct-damage summary. `SliderReplay.Format` renders numbered plain text. The cabinet's Combat replay & explanation expander provides Previous/Next step navigation, live step detail and Copy explanation; unsupported cards remain rejected at import and outside-phase sigils are explicitly disclosed as not simulated.

### Independent UX tax ledger · history, palette gallery and pickers

All 21 entries are independent improvements in `FocusHistoryWindow.cs`, `WorkspacePalettePicker.cs` and `WorkspacePicker.cs`; they do not alter stored task data, history records or theme identities.

1. History shows distinct no-session and no-match empty-state text in a polite live region.
2. History adds reverse sort order without changing the selected sort field.
3. History adds a direct page-jump combo with accessible name and help text.
4. History summarizes active search, task, state, advanced filters, sort field and reverse order.
5. History shows the last refresh time and keeps read errors visible.
6. History adds tooltips/help text for Reset filters, Clear search and reverse sort.
7. History adds Alt+R to reset filters and focus search.
8. History adds Ctrl+C to copy matching summaries when the result list has focus.
9. History disables the page jump when there are fewer than two pages and shows clear page counts.
10. Theme gallery uses a labelled search target and adds names/tooltips/help text for sort, contrast, installed-font, design-debt and favorites controls.
11. Theme gallery Clear search explains its narrow scope, and Escape with an empty search focuses the first card.
12. Theme gallery paging buttons have names and tooltips; top/bottom previous and next mirror them.
13. Theme gallery page jump has a tooltip.
14. Theme gallery adds Ctrl+F to focus/select search and Ctrl+Home/Ctrl+End for first/last page outside text/combo focus.
15. Theme gallery Clear filters is disabled when no filter is active and explains why.
16. Theme gallery favorites toggle shows the current favorite count and updates its accessible name.
17. Theme gallery empty states distinguish no favorites, an empty family filter and general no matches.
18. Workspace picker list rows show the primary label as tooltip when detail is empty.
19. Workspace picker search has tooltip/help text for filtering, Escape and Down/Enter.
20. Workspace picker PageUp/PageDown moves the result selection by ten rows and focuses results.
21. Workspace picker list help mentions Up/Down and action buttons add tooltips and activation help.

### Puzzle and theme tax accounting

- Puzzle: 9 new families IDs 394–402 in category-balanced order: Numerical — Valid triangle side count; Wordplay — Distinct letter count; Ciphers — Morse dot tally; Deduction & comprehension — Weekday offset deduction; Patterns & spatial — Diagonal edge endpoint; Vocabulary — Opposite prefix formation; Card puzzles — Higher rank suit exclusion; Word deduction — Wordle misplaced letter sequence; Minigames — Connect-four placement row. Stable IDs 394 → 403, selectable families 378 → 387, groups 42 → 43 each. All 26 curated banks grow 70 → 72 pairs; five-letter words 91 → 93; visual symbols 74 → 76; contextual and instrument banks 80 → 82; broad word definitions 174 → 176; classification grows to 4,380 literals across 62 groups (58 at 72; two 50 and two 52 finite domains unchanged); practice cards 56 → 58; declarations 112 → 114; certainty branches 22/24 → 24/26. Other expandable pools grow by two under the existing rules.
- Theme: 2 new complete eight-appearance families Wisteria conservatory and Terracotta fernery (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Pine needle, Blackberry ink, Morning tide, Apricot vellum, Lavender chalk, Iron blue dusk, Cypress shadow, Smoked amber, Ivory astrolabe, Frosted fjord porcelain, Marigold bookplate and Basalt ledger. Authored palettes 2,072 → 2,088; named families 1,333 → 1,335; total appearances 10,664 → 10,680; each permanent phase 2,666 → 2,670; each fixed subdivision 1,333 → 1,335; reviewed companions 2,320 → 2,404; legacy companions 6,272 → 6,188. All 600 required foreground/surface comparisons pass 4.5:1 with minimum 4.541384:1; the complete catalogue minimum remains 4.502808:1; 100 new or changed palettes match their luminance/polarity subdivision; seed identities, order, fonts, aliases and Researcher mapping are unchanged.

### Documentation review and source-only validation

`Tests/Program.cs` updates puzzle and theme counts, adds diversity contract coverage for IDs 394–402, and adds pure assertions for SliderPresentation, SliderReplay, SliderWorkshop and tile-edge click intent. Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md and docs/ROADMAP_ACCEPTANCE.json. Proposal counts are 26 awaiting Windows, 0 partial and 74 unassessed; independent feature UX-CABINET-002 was added, bringing independent features to 25. Source-only checks cover JSON parse and ledger invariants, only proposals 055/057/060 plus the new independent feature changed, changed-file inventory, no conflict markers, balanced C# delimiters, puzzle counts/balance, theme counts/contrast, helper wiring and stale living-doc count checks. Debug/Release builds, the C# regression project and Windows/WPF interaction remain owner-run work.

## Document minimap, template picker and tax pass · proposal 001 (earlier pass)

This source-only pass follows `f3ceb9e` on `review/native-titlebar-compatibility`. It implements the source side of P2 proposal 001 (now awaiting Windows validation), adds independent template-picker review controls, and records the ordinary puzzle, theme and UX taxes. No new task-keyed persistent data kind was introduced; the existing ten-kind rename migration and its tests remain unchanged. No .NET SDK, Windows/WPF runtime, restore, build, test execution, packaging, CI or automation was available under this source-only mandate.

### Document minimap

`MainWindow.xaml` adds an optional Minimap checkbox, a fifth `WritingGrid` column and a narrow `NotebookMinimapPanel` beside the primary page. The panel has a focusable, named canvas with transparent hit testing and resource-driven brushes for theme and high contrast. `NotebookLayoutMath.cs` adds pure `NotebookMinimap` helpers for CRLF/LF/CR line splitting, Markdown row classification, 160-row sampling that preserves headings and order, viewport geometry, pointer-to-offset mapping, bounded keyboard steps, heading wrapping, offset-to-line mapping, search-hit lines and bookmark-anchor lines. `MainWindow.NotebookEditing.cs` draws compact row bars, heading markers, search-hit markers, bookmark markers and the viewport rectangle without changing source text or the active selection. Click or drag scrolls the primary editor; the mouse wheel scrolls over the map; focus plus Up/Down/Page Up/Page Down/Home/End scrolls and Enter jumps to the next parsed heading. Search input changes and bookmark edits refresh markers. `MainWindow.NotebookOrientation.cs` updates split-pane column indices so the map remains beside the primary editor in horizontal splits. The map is hidden by default, session-only, reset by `ClearNotebookWorkspace`, and adds no `FocusLocalStore` record, checkpoint property or rename-migration kind.

### Task rename data persistence coverage

The pass adds no task-keyed file or stored field, so no new rename migration branch applies. Existing `FocusLocalStore.ValidateTaskDataRename` and `MigrateTaskData` coverage remains for all ten JSON kinds, backups, the notebook revision directory, remembered task, conflict preflight, rollback, case-only rename and active-task blocking. `Tests/Program.cs` keeps those assertions intact and adds minimap/template pure-helper assertions; none were executed here.

### UX tax ledger · template picker review controls

All 17 entries are independent improvements in `MainWindow.NotebookTemplates.cs` and pure helpers in `NotebookWorkspace.cs`. They preserve exact Markdown snapshots, task isolation, delete confirmation and stale-session rejection.

1. Choose search field: all fields, name, category or Markdown.
2. Match case in search.
3. Match whole words in search.
4. Filter source: all, built-in only or saved for this task.
5. Filter by exact available category.
6. Choose one of five deterministic sort orders.
7. Clear all filters and return focus to search.
8. Show active-filter count and result summary.
9. Show explicit no-match empty state.
10. Show selected template line, word, heading and character statistics.
11. Copy selected template Markdown.
12. Copy selected template name.
13. Copy selected template summary.
14. Toggle preview wrapping with horizontal scrolling when unwrapped.
15. Use Ctrl+F to focus search and Ctrl+Enter to create the page.
16. Use Enter in the list or double-click a row to create the page.
17. Use a row context menu for create, copy Markdown/name/summary and delete.

### Puzzle and theme tax accounting

- Puzzle: 9 new families IDs 385–393 in category-balanced order: Numerical — Digit sum of product; Wordplay — Pairwise letter swap; Ciphers — Baconian A/B decode; Deduction & comprehension — Eligibility rule check; Patterns & spatial — Clockwise border walk; Vocabulary — Syllable count choice; Card puzzles — Even rank count; Word deduction — Present-letter feedback count; Minigames — Tic-tac-toe blocking square. Stable IDs 385 → 394, selectable families 369 → 378, groups 41 → 42 each. All 26 curated banks grow 68 → 70 pairs; five-letter words 89 → 91; visual symbols 72 → 74; contextual and instrument banks 78 → 80; broad word definitions 172 → 174; classification grows to 4,264 literals across 62 groups (58 at 70; two 50 and two 52 finite domains unchanged); practice cards 54 → 56; declarations 110 → 112; certainty branches 20/22 → 22/24. Other expandable pools grow by two under the existing rules.
- Theme: 2 new complete eight-appearance families Juniper observatory and Mulberry atelier (16 authored palettes) and 12 historical families individually remediated with 7 companions each (84): Ultraviolet laboratory, Cobalt console, Cinnamon embers, Soft lead dusk, Aegean haze, Fern ceramic, Copper vellum, Wisteria slate, Alpine manuscript, Pear blossom, Porcelain rose, Obsidian atlas. Authored palettes 2,056 → 2,072; named families 1,331 → 1,333; total appearances 10,648 → 10,664; each permanent phase 2,662 → 2,666; each fixed subdivision 1,331 → 1,333; reviewed companions 2,236 → 2,320; legacy companions 6,356 → 6,272. All 600 required foreground/surface comparisons pass 4.5:1 with minimum 4.703192:1; 100 new or changed palettes match their luminance/polarity subdivision; seed identities, order, fonts, aliases and Researcher mapping are unchanged.

### Documentation review and source-only validation

Living sections were revised in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md and docs/ROADMAP_ACCEPTANCE.json. Proposal counts are 23 awaiting Windows, 0 partial and 77 unassessed; independent feature UX-TEMPLATES-001 was added, bringing independent features to 24. Source-only checks cover JSON parse and ledger invariants, only proposal 001 status/count changes, changed-file inventory, no conflict markers, balanced C# delimiters, puzzle counts/balance, theme counts/contrast, minimap/UX helper wiring and stale living-doc count checks. Debug/Release builds, the C# regression project and Windows/WPF interaction remain owner-run work.

## Workload overview and task-data rename pass · proposal 024

This source-only pass follows `ea0a533dd44b8623b1c9a0783a16d3c7f6e940d1` on `review/native-titlebar-compatibility`. It completes the source side of P1 proposal 024 (now awaiting Windows validation) and adds explicit task-data migration for interactive task renames requested by the owner. Existing task CSV format, task-keyed storage paths, checkpoints, history consent, recovery, exit order, optional puzzle behavior and accessibility expectations are preserved. Windows builds, C# regressions and WPF interaction remain pending owner-run qualification.

### Workload overview and estimates

StudyPlan.cs adds nullable `EstimatedRemainingMinutes`, `EstimateSummary`, `HasEstimate` and `HasRemainingTarget`. Absent values load as no estimate, so existing study-plan files stay compatible; `Valid` rejects negative minutes and accepts zero. MainWindow.StudyPlan.cs adds an optional whole-minute field with explicit "entered estimate, not elapsed time" wording and Clear estimate; stale-draft comparison includes the estimate. MainWindow.TaskOverview.cs adds Remaining and Estimate columns, task and estimate filters, deadline range, estimate sorting, workload detail copying and estimate totals. MainWindow.LocalClock.cs agenda adds explicit task choice, estimate/remaining/estimate-size filters (15–19), estimate labels, workload totals, measured active-session elapsed separate from entered estimates, and Copy workload summary. Read-only cross-task review still does not start a task.

### Task rename data migration

FocusLocalStore.ValidateTaskDataRename preflights all ten task-keyed JSON kinds plus `.bak` files and the notebook revision directory; existing destination data blocks the rename before configuration is written. MigrateTaskData moves every existing record, backup and revision batch under the existing task-name hash, updates `last-task.json` when it names the renamed task, clears checkpoint memory, rolls back partial moves and reports incomplete rollback. Case-only renames keep the same hash paths and update only the remembered name. Session history is not rewritten. InteractiveTaskWindow tracks original names through add, delete, duplicate and move, blocks non-case-only rename of the active task, validates conflicts before saving, and reports a saved configuration with stopped migration until the error is resolved. The raw Configuration editor does not infer renames. Tests/Program.cs adds file-migration, backup/journal, case-only, conflict, empty-name and stale-estimate assertions.

### UX tax ledger · history review controls

All entries are independent source improvements in FocusHistoryWindow.cs; filters and copy remain local and do not alter stored history.

1. Choose a search field (task and outcome, task only, outcome only, or progress and unit).
2. Match case in search.
3. Match whole words in search.
4. Filter by exact task from observed names.
5. Filter start time of day (morning, afternoon, evening, night).
6. Filter start day of week (weekdays, weekends or an individual day).
7. Filter by unit label.
8. Filter by minimum recorded break count.
9. Filter by maximum non-break duration.
10. Sort by latest checkpoint end.
11. Sort by most unchecked checklist steps.
12. Sort by task name Z–A.
13. Page with Ctrl+PageUp/PageDown and jump with Ctrl+Home/End outside text fields, with tooltips and help text.
14. Copy the selected row as tab-separated text with flattened line breaks.
15. Read average recorded elapsed time and recorded-break counts in totals.
16. Reset advanced filters separately from primary search, state and sort.
17. Show the active advanced-filter count in the disclosure header.

### Puzzle and theme tax accounting

- Puzzle: 9 new families IDs 376–384 in category-balanced order (Divisor exclusion count, Rotate then reverse word, Three-rail fence cipher, Blocked pair ordering, Turn and move grid trace, Greek and Latin root meaning, Deck suit guarantee, Remove-and-sort letter, Nim zero reduction). Stable IDs 376→385, selectable families 360→369, 40→41 per category, Inscryption still one family with 17 variants. BalanceTaxBatchEnds ends at 385. 30 curated banks 66→68 pairs with 6 duplicate rows replaced; shared five-letter words 89, visual symbols 72, assignment/memory/color pools 72, comparative subjects/names 20, pronoun 20, context/instrument 78, definitions 172, classification 4,032→4,148 (58×68 plus 50/50/52/52), route maximum 136, practice cards 52→54, declarations 108→110, certainty 18/20→20/22. Existing IDs and literal entries retained.
- Theme: 2 new complete eight-appearance families Basalt observatory and Saffron atelier (16 authored), 12 historical families individually remediated with 7 companions each (84): Orbit midnight, Maple morning, Pebble mist, Rose stationery, Winter archive, Citrus paper, Sea salt studio, Orchard paper, Amethyst stationery, Cotton drafting board, Black tea terminal, Boreal ink. Authored 2,040→2,056, families 1,329→1,331, total appearances 10,632→10,648, each permanent phase 2,658→2,662, each subdivision 1,329→1,331. Reviewed companions 2,152→2,236, legacy 6,440→6,356. 100 new or changed palettes validated: 600 foreground/surface comparisons, minimum 4.536943:1; uniqueness and untouched legacy keys preserved.

### Documentation review and source-only validation

Revised living sections in README.md, TESTING.md, docs/USER_GUIDE.md, docs/DEVELOPMENT.md, docs/FEATURE_ROADMAP_STATUS.md and docs/ROADMAP_ACCEPTANCE.json; proposal counts are 22 awaiting Windows, 0 partial, 78 unassessed. Existing task format, stored task data and estimate backward compatibility are documented. Source-only checks inspect exact counts, JSON validity, contrast, renamed-file migration behavior and C# structure. No restore, compile, C# tests, package build, CI or Windows automation was run; owner-run Windows evidence remains required before acceptance.

## Corrective double-tax pass · checkpoint review build repair

This cumulative pass follows the published checkpoint-review definite-assignment repair at `e1f483a`. History is not rewritten: the compensating commit deliberately carries double ordinary tax while retaining that parent and every Builder change. Source-only evidence is recorded here; Debug/Release, C# regressions, WPF/WebView2 behavior and packaging remain owner-run qualification gates.

### Tax accounting

- Puzzle catalogue: 358 → 376 stable generator IDs, 342 → 360 selectable families, and 38 → 40 selectable families in each of the existing nine categories. IDs 358–375 are two complete balanced category rounds; Inscryption IDs 128–143 and 152 still map to one Minigames family.
- Curated content: every one of the 30 established puzzle banks grows 62 → 66 distinct authored rows (1,860 → 1,980). Five-letter words 83 → 87; visual symbols, assignment people/objects and memory symbols/colours 66 → 70; broad word/definition pairs 166 → 170; contextual and instrument pairs 72 → 76; comparative subjects/names and pronoun people/objects 14 → 18. Classification retains its four finite domains and expands the other 58 from 62 → 66, for 3,800 → 4,032 literals. Grid-route maximum grows 126 → 130. Cabinet practice cards grow 48 → 52 using already-supported Mox entries. Exit declarations grow 104 → 108; each certainty branch gains four alternatives, 60 → 76 total.
- Historical palette debt: Forest, Heather silk, Plum ash, Muted orchid stone, Evening lilac, Orchid vellum, Thistle fog, Rose ash linen, Midtone manuscript, Evening index, Inkwell fog, Aged atlas, Blueprint vellum, Archivist's parchment, Evening typesetter, Aged ledger, Scribe's dusk, Parchment dust, Ink-stained vellum, Archive linen, Vanilla parchment, Indigo workstation, Milk tea vellum and Juniper trail each receive seven individually frozen missing companions. Reviewed historical companions 1,984 → 2,152; generated compatibility debt 6,608 → 6,440.
- New themes: 32 complete eight-appearance families, 256 explicit authored palettes: Raven ledger, Frankenstein folio, Moonlit marginalia, Copper bookmark, Stormglass desk, Juniper typeset, Violet binding, Saffron index, Cobalt notebook, Mossy bookcloth, Rosewood bookmark, Porcelain ink, Brass telescope, Teal blueprint, Mulberry stationery, Charcoal vellum, Amber footnote, Glacier folio, Plum annotation, Fern press, Carmine atlas, Slate quill, Honeyed archive, Indigo colophon, Seafoam ledger, Orchid cardfile, Rusted compass, Pewter chapter, Lilac proofsheet, Pine bookplate, Scarlet ribbon and Blueglass marginalia.
- Appearance totals: authored palettes 1,784 → 2,040; named families 1,297 → 1,329; gallery appearances 10,376 → 10,632; each permanent phase 2,594 → 2,658 and each fixed subdivision 1,297 → 1,329. Independent source calculation covered 424 new/revised appearances and 2,544 required foreground/surface comparisons; minimum calculated contrast 4.7077:1. This is source validation, not runtime rendering evidence.

### UX tax ledger · Inscryption cabinet presentation

All entries below are presentation/accessibility changes in `InscryptionSliderView.cs`; combat rules, import validation, solution search, skip, return-to-task and emergency recovery remain unchanged.

1. Four lane columns use equal star sizing instead of unconstrained content widths.
2. Board rows size to content so one tall card does not create mismatched row geometry.
3. The row-label gutter has a stable readable width.
4. Lane headings stretch and center over their actual lanes.
5. Row labels receive explicit readable hierarchy and wrapping.
6. The board receives an accessible name describing the four-lane cabinet.
7. The board receives accessible keyboard guidance without adding visible clutter.
8. Selected slots use a clear two-DIP border rather than font weight alone.
9. Selection emphasis updates without rebuilding every live card control.
10. Empty slots render a centered explicit Empty state with the same tile skeleton.
11. Card tiles use a stable minimum height across occupied and empty cells.
12. Power and health receive separate stat regions rather than overlapping label/value text.
13. Numeric and variable power labels receive explicit automation names.
14. Health values receive explicit automation names.
15. Sigils occupy a dedicated center region instead of competing with stats.
16. Cards with no local combat sigil show a quiet explicit empty-state label.
17. Locked state occupies a separate bottom region.
18. Optional card names occupy a separate wrapped bottom region.
19. Slot automation names include row, lane, identity, stats and lock state.
20. Card tooltips retain full sigil coverage explanations independently of compact tile text.
21. Left/Right move keyboard focus between lane peers.
22. Home/End jump to the first/last lane in the current row.
23. Up/Down keep their established legal vertical-move behavior from a focused slot.
24. Ctrl+Z performs the existing undo action from a board slot.
25. Selection feedback reports row, lane and card/empty identity.
26. Selection feedback reports currently legal vertical directions.
27. Source identity and move count share one aligned status band instead of stacking loosely.
28. Board display options are grouped under progressive disclosure.
29. Hint and solution actions are grouped under progressive disclosure while remaining immediate when opened.
30. Damage trace is hidden when empty and exposed through a dedicated Damage breakdown disclosure with polite live feedback.

### Regression and pending evidence

`Tests/Program.cs` records the new exact catalogue/pool counts, balanced IDs 358–375, 32 explicit new theme families, 24 historical remediations, 52 practice cards and the updated invitation/declaration counts. `TESTING.md` contains the Windows/manual cabinet matrix, including 75/100/125% zoom, narrow/wide windows, high contrast and keyboard-only operation. No restore, compile, C# test execution, CI, Windows runtime or packaging run was performed in this source-only pass.

## Checkpoint review · Batch C

003 builds on the task-wide recovery list. NotebookDifference aligns exact lines in forward order. Repeated lines can yield nonminimal groups. MainWindow.CheckpointReview compares one page ID at a time. MainWindow.NotebookWorkspace rechecks the captured session and page set before the existing save-before-replace path. Comparison is synchronous and holds both snapshots in memory. Profile large drafts on Windows.

048 retains one autosave writer. MainWindow.NotebookSaving checks session, generation, pages and parked text. MainWindow.xaml.cs uses acknowledgment time, independent of disk modification time. 088 uses an isolated store under the existing checkpoint lock, reads the file and referenced history, and reports unversioned storage honestly. Inspecting a large journal may queue a save. No schema migration, orphan deletion or implicit repair. 095 remains separate.

### UX-GLYPH-001 · unrelated character tools

MainWindow.SystemStatus.cs and UnicodeCharacterCatalog.cs extend a paginated picker whose earlier Recent list mixed casual copies with frequent choices. The old selection already displayed scalar codes. Filters stay collapsed, row actions use Shift+F10, and the normal insertion route still passes the entire value unchanged. Acceptance requires each result below and the shared checks in TESTING.md.

1. Pin a frequently used sequence for the workspace without adding it to recent use.
2. Browse Pinned independently of the 24 recent entries and remove obsolete pins.
3. Narrow broad categories to a catalogue subgroup.
4. Find single Unicode scalars for fields that require one.
5. Locate joined sequences to investigate renderer differences.
6. Find skin-tone sequences without typing a modifier.
7. Identify explicit emoji presentation selectors.
8. Find paired regional indicators for flag text.
9. Restrict results to ASCII for plain-text destinations.
10. Match the exact name or literal value instead of token fragments.
11. Sort the current result set by localized name.
12. Jump to the first or last results page without stepping through intermediate pages.
13. Reset all filters and return focus to search without losing pins or recent use.
14. Copy a descriptive name for text alternatives.
15. Copy all U+ code points in original order for issue reports.
16. Copy HTML numeric references for markup.
17. Copy UTF-16 C# escapes for string literals.
18. Copy UTF-8 hex for encoding comparisons.
19. Inspect byte length, UTF-16 length and per-scalar categories without using the clipboard.

### Checkpoint catalogue and historical ledger

FocusExitPrompts.cs appends IDs 349–357 in category order. Crate fees rounds up, Odd letter stencil finds singleton letters, Progressive shift undoes changing offsets, Lost ticket excludes the last ticket, Crease punches reflects off-fold holes, Paper quires converts bundles, Matched suit pairs counts unordered pairs, Remainder gap combines two residues and Stone clearance removes remainders before groups. IDs 349 → 358, selectable 333 → 342, each category 37 → 38. Slider IDs and independent skip remain unchanged.

Each of 26 literal banks and the grammar, degree, prefix and tense banks grows 60 → 62. Classification grows 60 → 62 groups, 3,564 → 3,800 distinct entries. September and October join the date sets. All 56 formerly expandable categories gain two entries. Complete states, capitals, cards and white keys remain 50/50/52/52. Five-letter words 81 → 83, visual symbols, assignments, memory symbols and colours 64 → 66 each, longer word/clue pairs 164 → 166, contextual and instrument pairs 70 → 72 each. Comparative subjects and names, pronoun names and objects 12 → 14 each. Route maximum 120 → 126. Practice cards 46 → 48 with Squirrel and Rabbit in InscryptionSliderBoard.cs. Declarations 102 → 104, invitations 52 → 60. The prior invitation assertion still expected 8/10 per branch. It now requires 14/16 with more samples. The declaration formatter now quotes titles once even in templates without quotation marks, preserving the original wording. Typed confirmation remains last.

FocusCompanion.cs adds eight appearances each for Plum marquetry and Porcelain lagoon. In addition to those 16, Abandoned manuscript contributes eight Writer-designed appearances. Authored 1,760 → 1,784, families 1,294 → 1,297, total 10,352 → 10,376, each phase 2,588 → 2,594. The twelve historical seeds retain their names, fonts, colours and saved aliases. Each receives seven reviewed companions. Reviewed 1,900 → 1,984, automatic debt 6,692 → 6,608. Earlier formula-derived authored debt remains separate. The minimum of 648 new foreground/surface comparisons is 4.68 to 1.

UX-MANUSCRIPT-001 credits the Writer. All 48 supplied roles passed contrast, but the original deep night fell in soft night and late dusk fell in dark. Only their backgrounds change, #251B14 → #231912 and #503A2B → #5C4534. Their luminances are now 0.010963 and 0.067795. Check the exact role order, all phase filters, typography fallback and saved identity after restart.

| Historical family | Replacements in ReviewedThemeCompanions |
| --- | --- |
| Muted cornflower | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dusk, early dusk |
| Atlantic dusk | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dawn, early dusk |
| Clouded topaz | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dusk, early dusk |
| Fjord shadow | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dawn, early dusk |
| Frosted denim | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dusk, early dusk |
| Cedar smoke | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dawn, early dusk |
| Muted honey | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dusk, early dusk |
| Mulberry mist | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dawn, late dusk |
| Lavender dusk haze | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dawn, late dusk |
| Rosewood fog | soft daylight, brilliant daylight, deep night, soft night, early dawn, late dawn, late dusk |
| Dusty lavender | soft daylight, brilliant daylight, deep night, soft night, late dawn, late dusk, early dusk |
| Rose quartz smoke | soft daylight, brilliant daylight, deep night, soft night, late dawn, late dusk, early dusk |

## Source organization

The project uses C#, WPF and WebView2. The app is a voluntary task-oriented focus workspace, not a security boundary. Keep UI presentation independent of session state, native hosting independent of progress, and recovery independent of storage success.

| Component | Responsibility |
| --- | --- |
| MainWindow.xaml / .cs | Session orchestration, toolbar/navigation, cached tools, dashboard views, optional focus actions and cleanup. |
| Choose A Task.xaml / .cs, FocusTasks.cs | Searchable task list, personalized preview, pinned confirmation, CSV parsing and validation. |
| InteractiveTaskWindow.cs, TaskConfigurationWindow.cs | Structured and advanced CSV editors. |
| ApplicationCatalog.cs, ApplicationCatalogWindow.cs, ExecutablePickerWindow.cs, RunningWindowPicker.cs, ExecutableDiscovery.cs, ExecutableFileSearch.cs, JetBrainsInstallations.cs | Searchable catalogue, category filtering, local executable discovery and explicit running-window selection. |
| FocusProgress.cs, FocusCompanion.cs | Goal, checklist, parking, sprint/break clocks, local storage, palette catalogue and history totals. |
| FocusProgressWindow.cs, FocusHistoryWindow.cs | Checkpoint editing and history. |
| WorkspacePreferencesWindow.cs, WorkspacePalettePicker.cs | Appearance, sizing, visibility and behavior drafts, palette selection and preview. |
| WorkspaceDashboard.cs, WorkspaceDialog.cs, WorkspacePicker.cs, WorkspaceIcons.cs, ToolIcons.cs, EditorRowDrag.cs | Shared layout, dialog styling (including fixed form action bands), local icons and row-ordering UI. |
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


### Focus workflow refinements

`MainWindow.WorkspaceFinders` provides notebook title/literal-source search and an exact recently closed website chooser. Page lookup uses immutable page snapshots and revalidates the live source before selection. Source search is explicit rather than scanning manuscripts on every keystroke. Command search uses deterministic relevance ranks; the local WPF shortcut is independent of keyboard filtering. Timeline search and copy expose only the existing bounded explicit-event list.

The command center uses a local command catalogue with exact button identities, session guards and explicit confirmation. Cached Task home retains filter controls across navigation; sorting never changes actual toolbar order. Group choices use exact identity and preserve an absent group as an empty result until explicitly cleared. Queue completion is a user-controlled session-only mark. History pagination and search use immutable snapshots; refresh retains selected identity when visible and skips unchanged row sets. Sixteen new theme presets extend the existing 308 in place. Starting at the 324-preset baseline, each commit appends twelve palettes with three Light, three Dark, three Twilight dawn and three Twilight dusk, tested in contiguous batches using actual appearance and control polarity.

`FocusDashboardTools` holds testable resource filters, work-block validation, planning arithmetic and checkpoint text composition. `MainWindow.DashboardExtras` builds session details, quick sprint/media actions and shared planning shortcuts; `MainWindow.FocusPlanning` holds the session-local editable queue and voluntary calculator/checkpoint dialogs. The queue uses a draft until explicit acceptance, resets with task teardown and never automatically starts or completes a block. Existing sprint guards, notebook/parking storage and recovery remain independent. Eight additional general-purpose palettes retain their validated colors, appended after the original 300 presets so existing ordering is preserved.

The theme gallery filters the complete palette data but realizes at most 24 WPF cards per page. Draft identity is independent of page controls; LocateCurrent resolves the catalogue index before focusing the realized card. NotebookChromeSize and NotebookRenderSize separate control layout from source font sizing; PlainNotebookPreview projects only heading/prose/code roles and does not modify accepted typography or Markdown. Mixer draft selections are session-local and reset at teardown, while custom mixes continue to use the validated atomic store. External media control requests verify that the explicitly selected Windows session still exists and do not fall back to another app. The tab manager's secondary organization controls are collapsible without changing any retained resource state.

Task home builds its resource shortcuts from the same TabEntries snapshots used by Manage tabs. Search toggles the existing shortcut visibility using FocusCompanion.ResourceSearchMatches; the original resource identity and click lifecycle remain unchanged. Dashboard resume resolves a surviving cached or retained exact button at activation, not a saved process/window handle. Theme search Enter/Down flushes pending search and focuses a card without applying it.

Task selection projects original FocusTask records with FilterTaskSelection; optional detail search and sort never rewrite configuration. Resource context menus use exact current-session button identity and existing retained-state, toolbar-order and manager callbacks. GroupChoice separates the display label from group identity (null = all, empty = ungrouped); the manager suppresses intermediate refreshes and restores only still-visible selection identities. No new native hooks or navigation bypasses are introduced.

The structured task editor duplicates authored draft configuration through FocusTasks.DuplicateDraft, never runtime/checkpoint state. Its work-tool finder navigates existing row controls without filtering their visual collection, so EditorRowDrag and capture keep the same order. Catalogue, executable-result and running-window searches reuse the local ResourceSearchMatches predicate; catalogue sort and clipboard actions do not trigger discovery. Exact executable validation and the caller's verified running-window selection remain unchanged.

The browser chrome tracks accepted navigation IDs and keeps clipboard feedback separate from load errors. Application chrome wraps existing recovery actions without altering native presentation. The 336–349 balancing batch adds two extra Dark presets; subsequent individual commits each require twelve again.

Picker sorting and task editor search operate on original identities and never reorder configuration unless the explicit reorder control is used. Theme gallery classification and minimum contrast are shared pure WorkspacePreferences helpers. The next twelve-theme tax after the 350-preset balancing checkpoint produces 362 themes.

Build repair: defer filter-reset callback registration until every captured control is definitely assigned, use four-component Thickness for group label padding, and adapt the optional-argument URL prompt to a zero-argument command delegate. This commit appends its own twelve-theme batch (374 total).

WorkspaceZoom and NotebookPreviewZoom are independent bounded persisted percentages, defaulting to 100 on older settings. A layout scale on WorkspaceRoot reflows application-owned UI; shared WorkspaceDialog content inherits the accepted scale with work-area bounds. Footer and pinned responsive thresholds use scaled layout width. Rendered notebook zoom uses the viewer and formatted editor's own reference size, not source font size. Validate actual HWND/WebView2 geometry on Windows. This commit pays a twelve-theme batch (386 total).

WorkspaceGroupPicker separates explicit existing-group selection, creation and ungrouping. WorkspacePicker.Search shares keyboard-only result focus and return-to-search behavior across picker dialogs; action arrow routing is opt-in on tab/group dialogs and leaves native text, combo and list keys untouched. Group counts preserve exact case-sensitive identities. Twelve new presets extend the catalogue to 398.

Task home groups its sorted resource snapshot by exact normalized group identity, retaining stable section/member order. Local collapsed sets distinguish ordinary and actively filtered presentations, and keyboard navigation enumerates displayed headers and expanded matching rows. Grouping does not touch toolbar ordering, persisted descriptors or tool lifecycle. This commit extends the theme catalogue to 410.

Notebook source panes use a shared PreviewKeyDown boundary handler with WPF visual line indices and the pure NotebookLayoutMath.VerticalBoundaryTarget helper. Unmodified Up/Down with a collapsed caret at a document edge moves to the exact source offset; other navigation remains native. The rendered formatted editor is unchanged. This commit extends the theme catalogue to 422.

Markdown rendering keeps named/reference link destinations as local tooltip metadata instead of generated inline text. Existing literal label runs and source mapping are preserved; no navigating Hyperlink or remote image is introduced. Parser regressions cover named and reference label/destination separation; actual WPF rendering is covered by the manual matrix. This commit adds twelve themes (434 total).

Open URL uses content-driven height instead of a fixed 320-DIP window. Its guidance and validation feedback live in the pinned action band of WorkspaceDialog.Form, separate from the scrolling input body. The shared work-area bounds remain unchanged; other scrolling dialogs are not globally resized. URL acceptance policy is unchanged. This commit adds twelve themes (446 total).

Open URL uses TryEnteredWorkspaceWebUri to infer HTTPS only for recognizable bare hosts, while TryWorkspaceWebUri remains the strict absolute HTTP(S) validator at existing navigation boundaries. The new helper rejects ambiguous addresses, unsupported schemes and credentials and delegates final validation to the strict helper. This commit adds twelve themes (458 total).

NotebookMarkup.Edit computes a localized source edit with an explicit replacement selection. Toolbar commands preserve surrounding text; no extra network behavior. The catalogue adds twelve palettes to 470.

WorkspacePicker centralizes result focus and optional explicit search submission, while shared dialog action arrows preserve native input navigation. Page match counting is nonoverlapping and allocation-free. The catalogue adds twelve palettes to 482.

WorkspaceDialog.Form identifies content-fitting forms; Show uses SizeToContent.Height with the work-area ceiling and outer workspace bounds. Long non-form dialogs retain explicit sizing. This commit adds twelve themes (494 total).

Improve notebook and toolbar keyboard UX; add twelve themes. 518 palettes.


WorkspacePreferencesWindow appends Typography and Notebook section identifiers without changing the original enum indices. The same controls and Read/Save draft remain authoritative across sections. Direct menu and command routes select the appropriate page; no persistence schema or native hosting changes are needed. Validation status is pinned and the Save action reflects draft validity. That settings-organization checkpoint contained 924 entries (231 per appearance phase).


Secondary UX pass: profile selection, result count and action feedback are independent; transient profile action availability is refreshed only while its modal window is open. No new settings storage or browser requests. The calendar and quick settings retain pinned feedback and actions. Reviewed website appearance/accessibility/profiles, quick settings, calendar, emoji picker, notification drawer and shared picker helpers; no changes to hosting or recovery.


Secondary UX review: history, progress/checklists, tab manager, notebook recovery, task theme, source/formatted context menus and resource group picker. History sorts a filtered snapshot before pagination; selection identity and totals are unchanged. Checklist entry is checked against remaining capacity before parsing to prevent silent truncation; no new persistence format or exit condition. Tab-manager copy feedback is separate from selection. Recovery copying does not mutate notebook data.


Notebook revision display uses a single wrapping template bound to the revision label (not both DisplayMemberPath and ItemTemplate). Documentation quality is now a standing AGENTS.md requirement, including in-place corrections, navigability, historical checkpoint accuracy and explicit evidence status. That documentation-policy checkpoint had 960 themes, 240 per phase.


README feature notes are now grouped under contextual actions, desktop utilities and embedded browser settings; the License heading contains only license information. That README checkpoint had 972 themes (243 per phase).


Final QOL pass: independent speech preview, pinned mixer/filter/extension feedback, task editor labels and initial focus, emoji picker callback initialization (CS0165), and optional Start menu discovery. No startup, hosting or exit changes. That checkpoint contained 984 themes, 246 per phase.


The selector now bounds the list and preview independently instead of placing both in an unbounded outer scroll viewer. Narrow mode switches the same controls between panes. WorkspaceVerticalScroll handles local unmodified routed wheel events on pixel-based WPF surfaces; coalesced offsets retain fractional deltas. No global input interception. That checkpoint contained 996 themes, 249 per phase.


WorkspaceIcons.IconOnly retains button content and automation names while removing the visible label and glyph spacing. Browser, workspace and rendered notebook zoom use it for decrease/increase controls; the percentage/reset button remains labeled. That checkpoint contained 1008 themes, 252 per phase.


Compact toolbar refinement: notebook source and rendered zoom groups wrap as units, browser zoom is grouped, browser navigation and media previous/next use labeled-accessible icon-only buttons. Mute and play/pause glyphs track the available action. That checkpoint contained 1020 themes, 255 per phase.


WorkspaceTextEditors registers a WPF Loaded class handler for text editors, binding the caret to the effective foreground unless a local caret brush is supplied. Notebook editors use explicit palette text caret brushes; source selection pairs accent and paper, formatted selection is translucent, and Windows high contrast supplies system selection colors. Multiline selection persists on focus loss. Scroll offset state now uses an explicit weak-table value factory. That checkpoint contained 1032 themes, 258 per phase.


The source-editor marker-only caret cue handles a single trailing space after an empty bullet marker, including escaped markers and indented lines. It is a local, noninteractive adorner, not inserted text or a replacement editor. Other caret positions retain native behavior. Formatted editing retains its verified literal mapping and source fallback; this cue is specifically for Markdown source. That checkpoint contained 1044 themes, 261 per phase.


Shared Markdown drafts use the notebook formatter, inert renderer, caret helpers and local spelling worker, while retaining caller-owned acceptance. Parking has a bounded non-scrolling tab body; capture and scratchpad have bounded editors. Background spelling now caches up to 48 suggestion sets (eight replacements each) per viewport and runs on a two-second pulse in addition to idle/viewport scheduling. Menus consume exact-source results only; the explicit full-document review remains separate. Single-click correction waits for the Windows double-click interval to preserve word selection. That checkpoint contained 1056 themes, 264 per phase.


The local character picker uses compact wrapping tiles, explicit categories and pinned selection/action feedback. The global entry point copies; editor menus and draft toolbar insert into a captured selection after validating source, session and page identity. No global clipboard reads, keyboard injection or external character services. That checkpoint contained 1068 themes, 267 per phase.


Edit formatted is a read-only WPF projection with explicit source-backed edits, not a second canonical editor. Its contextual toolbar opts in only for verified selections. Rendered viewport spelling uses separate worker pane IDs (2/3), source snapshots and verified literal runs; noninteractive adorners draw the cached errors without splitting runs. Selection, document, vocabulary and session/page checks protect correction actions. That checkpoint contained 1080 themes, 270 per phase.


Outline labels walk parsed inline nodes and cache the heading snapshot; logical source offsets and rendered heading anchors are independent of wrapping. Keybindings use local routed events, a validated chord catalogue and explicit workspace preference overrides. General appearance edits preserve the saved binding dictionary. No global hook changes. That checkpoint contained 1092 themes, 273 per phase.


Formatted editing mode is independent of range mapping. Document replacements preserve same-session/page pixel offsets and suppress programmatic source/preview scroll synchronization until layout settles. Mode toggles transfer relative viewport positions, and caret reveal is bounded to the minimum necessary adjustment. Split pages are never synchronized. That checkpoint contained 1104 themes, 276 per phase. The long-input and bulk checklist pass contained 1116 themes, 279 per phase. Task selector tool previews now build fallback rows immediately and resolve frozen local icons in a cancellable worker snapshot, deduplicating origin and executable lookups within each selection. Stale selections cannot update current rows; display-name edits do not recreate tool rows. That checkpoint contained 1140 themes, 285 per phase. That checkpoint contained 1152 themes, 288 per phase. That checkpoint contained 1164 themes, 291 per phase. That checkpoint contained 1176 themes, 294 per phase. That checkpoint contained 1188 themes, 297 per phase. That checkpoint contained 1200 themes, 300 per phase. That checkpoint contained 1212 themes, 303 per phase. That checkpoint contained 1224 themes, 306 per phase. That checkpoint contained 1236 themes, 309 per phase. Current catalogue: 1248 themes, 312 per phase and 156 per subdivision. The puzzle generator preserves five original families and adds ten parameterized families with deterministic family selection for tests. Puzzle and encore actions remain optional; the encore directly exposes verification. Progress uses the actual nonnegative Int32 range, with overflow-safe adjustments. The subsequent puzzle pass adds 20 nonnumeric families (35 total). Numeric answers retain integer parsing; text answers use case-insensitive whitespace normalization and explicit aliases; choice answers are shuffled and rendered using keyboard-accessible list selection.

The 35-family puzzle-tax baseline is retained. Atbash and Mirror directions extend the catalogue to 37 families. Select broad categories uniformly and then select a family; add two families per commit to least-populated categories, with documented reclassification when needed. Expand seeded generators and test actual distinct questions, not shuffled answer order alone. Detailed theme cards and a selectable workspace/notebook preview show more presentation roles without applying changes. Appearance slider and text updates coalesce over 80 ms, and Save still validates the current draft. Tab manager filters reuse a local snapshot and skip identical projections; notifications use a single sorted snapshot and preserve unchanged rows.

The next balanced puzzle tax introduces Rail fence cipher and Missing grid tile (39 families), extends the shared vocabulary to 48 entries and mirror trails to 3–9 directions. Command center results preserve unchanged projections and batch reset events; history is unique by command identity. Notification snapshots have no arbitrary item-count ceiling and late Windows access results are rejected by drawer generation. Theme gallery navigation is mirrored at both ends of each page.

Second UX commit: Morse decoding and Object assignment extend the balanced catalogue to 41 families; numeric parameter ranges expand with the digit generator constrained to individual digits. Notebook source search uses a cancellable worker over captured page data and discards obsolete generations. Shared preview layout avoids reapplying identical layout states. The UX tax ledger below describes the combined two-commit pass; the theme and puzzle taxes remain per commit.

### UX tax ledger (two-commit pass)
1. **Command center:** Optional recency preference for equally ranked search results.
2. **Command center:** Selected action description stays visible before invocation.
3. **Command center:** Copy/action feedback no longer overwrites result count.
4. **Command center:** Reset filters batches changes and unchanged result lists are retained.
5. **Command center:** Arrow navigation between action buttons.
6. **Command center:** All distinct session commands retained rather than last 16.
7. **Notifications:** Retain reminders and explicit Windows snapshots beyond 100 entries.
8. **Notifications:** Copy all filtered visible messages directly.
9. **Notifications:** Direct reset filters action batches changes.
10. **Notifications:** Up from first result returns to search; explicit open/hide restores focus.
11. **Notifications:** Wider drawer and recycling virtualization for long lists.
12. **Notifications:** Reject stale Windows snapshots after close/reopen.
13. **Theme gallery:** Bottom paging controls eliminate return to page header.
14. **Theme gallery:** Ctrl+PageUp/PageDown navigates without applying a palette.
15. **Theme gallery:** Preserve page across unchanged reload.
16. **Notebook finder:** Cancellable worker search with busy indicator and stale-result rejection.
17. **Notebook finder:** Total matches across pages in results summary.
18. **Notebook finder:** Full page copy available directly.
19. **Notebook finder:** Double-click opens an exact selected page.
20. **Notebook finder:** Preserve still-matching selection on repeated title search.
21. **Recently closed:** Full target tooltip and arrow navigation.
22. **Recently closed:** Preserve unchanged filtered projection.
23. **Shared preview layout:** Avoid repeated layout changes when responsive state is unchanged.

### UX tax ledger (citation, appearance and session utilities pass)
1. **Browser citations:** Restore captured page title and URL without changing optional fields.
2. **Browser citations:** Use today's access date or omit it directly.
3. **Browser citations:** Clear optional metadata without clearing required fields.
4. **Browser citations:** Copy direct Markdown link independently of selected citation format.
5. **Browser citations:** Retain citation validation while showing separate copy feedback.
6. **Browser citations:** Scrollable long fields with unrestricted undo; preserve unchanged preview text.
7. **Browser appearance:** Twenty-four-hour schedule tiles with current hour and textual dark/light states.
8. **Browser appearance:** Next effective switch hour, including overnight schedules.
9. **Browser appearance:** Evening/manual schedule shortcuts.
10. **Browser appearance:** Explicit neutral or adjusted draft summary.
11. **Browser appearance:** Live explanation of tab versus origin-specific scope.
12. **Resource groups:** Sort by name, total resources or selected membership.
13. **Resource groups:** Preview how many resources change group and resulting membership.
14. **Notebook pages:** Disable invalid blank page names and warn about duplicate titles without prohibiting them.
15. **Session timeline:** Retain all explicit session events, not only the last 100.
16. **Session timeline:** Select all shown or clear selection explicitly.
17. **Session timeline:** Separate copy feedback and retain unchanged filtered rows.
18. **Session timeline:** Virtualization, row-specific context actions and directional button navigation.
19. **Recently closed websites:** Retain all session-local closed pages rather than the last ten.
20. **Recently closed websites:** Sort by closure order or name without changing exact reopen identity.

Puzzle tax: vowel substitution and grid route tracing bring the catalogue to 43 families; the shared word pool grows from 48 to 60. BrowserAppearance.NextSwitchHour is deterministic and independent of web content. Session-only lists are not persisted.

Follow-up source review fixes switch-scope collisions in grid route tracing and draws route length once per puzzle. Second commit pays both catalogue taxes: Interrupted word and Category elimination; mirror direction sequences now span 3–12 moves. The 20-item UX ledger above applies to the combined pass.

### UX tax ledger (application discovery and selection pass)
1. **Application catalogue:** Full exact executable tooltip.
2. **Application catalogue:** Copy complete application identity.
3. **Application catalogue:** Separate copy feedback from selected identity.
4. **Application catalogue:** Double-click explicitly selects a catalogue entry for discovery.
5. **Application catalogue:** Preserve unchanged filtered rows and disable irrelevant resets.
6. **Application catalogue:** Context menu and directional action navigation.
7. **Executable finder:** Copy containing directory without opening it.
8. **Executable finder:** Copy filename independently of path.
9. **Executable finder:** Clear discovered results explicitly without affecting files.
10. **Executable finder:** Reset result filters in one operation.
11. **Executable finder:** Keep search status separate from clipboard feedback.
12. **Executable finder:** Recycle long result rows and retain unchanged projections.
13. **Executable finder:** Double-click uses the existing exact-path acceptance guard.
14. **Executable finder:** Reject cancelled results before publication.
15. **Executable finder:** Context actions and directional action navigation.
16. **Running-window chooser:** Scrollable full titles and process identities for every selected visible window.
17. **Running-window chooser:** Copy selected window identities without attachment.
18. **Running-window chooser:** Reset search/sort in a single action.
19. **Running-window chooser:** Batch bulk selection updates.
20. **Running-window chooser:** Avoid replacing unchanged candidate projection.
21. **Running-window chooser:** Explicit Enter confirmation and directional action navigation.

Puzzle pool tax checkpoint: 17 preexisting curated families each grow from 4 to 6 entries (68 to 102; +34). New Prefix meaning adds six more, for 108 curated entries overall. Shared vocabulary/clues 60→72; tile symbols 6→8; assignment people/objects 6→8 each; interruption markers 3→5; classification groups 4→6 and members per group 4→6. Fixed alphabets, compass directions, output option count and semantic constants are not expandable content pools. Mirror lengths 3–12→3–15; route lengths 3–6→3–9. New families Word definitions, Coordinate reflection, Prefix meaning and Tile parity pattern. Base tax 2 plus imbalance tax 2: category gap 10→9 (15 maximum, 6 minimum). The category catalogue remains extensible; newly introduced categories should include a documented catch-up plan. Record actual pool sizes and meaningful question/answer diversity separately, never count distractor shuffles as new questions.

### UX tax ledger (theme discovery and collection pass)
1. Search by installed or named font families.
2. Search by literal palette hex colors.
3. Filter by minimum text contrast.
4. Filter to themes with all five fonts installed.
5. Sort favorites first.
6. Sort by heading font.
7. Clear text search without clearing other filters.
8. First and last page jumps.
9. Show phase breakdown of current matching results.
10. Keep clipboard feedback separate from result counts.
11. Copy all five typography roles from a theme card.
12. Browse a theme's collection directly from its context menu.
13. Selected theme still displays its category and phase.
14. Preserve unchanged result cards; cache contrast and installed-font checks.
15. Visible favorite-save failure feedback.
16. Appearance filters and catalogue counts derive from actual available phases.
17. Explicit imported-draft status before Save.
18. Readable indented palette JSON export.
19. Adopt preset fonts remains enabled for named drafts with comfort adjustments.

Theme tax: Citrus enamel, Glacier glass and Botanical ink are new cross-phase collections, each with one preset in every existing phase. 306→309 per phase. The four historical phases remain permanent; new phases/subphases are permitted with a coordinated, tested classification and equalization migration, not an unbalanced append. Puzzle tax: 49→53 families, +2 base and +2 balance; the 18 existing curated pools each grow 6→8 (108→144); vocabulary/clues 72→84; both symbol pools 8→10; characters and objects 8→10 each; markers 5→7; classification groups 6→8 and members 6→8, 36→64 total. Mirror lengths 3–15→3–18; route lengths 3–9→3–12. Cipher and deduction categories each grow by two; category gap 9→8. New types: adjacent pair cipher, conditional chain, column reading cipher, exclusive choice inference.

### UX tax ledger (keybindings, dictionary and history pass)
1. Keybindings: search actions, scope and assigned chord without editing the draft.
2. Keybindings: scope filter.
3. Keybindings: changed-only filter relative to saved state.
4. Keybindings: unbound-only filter.
5. Keybindings: visible count and unsaved-change count.
6. Keybindings: revert draft to saved bindings rather than factory defaults.
7. Keybindings: reset only shown actions.
8. Keybindings: copy displayed shortcut reference independently of validation feedback.
9. Keybindings: initial search focus and directional action navigation.
10. Dictionary: live debounced unique/invalid/add/remove summary.
11. Dictionary: find-next within the full draft, with wraparound and selection.
12. Dictionary: explicit sort/deduplicate, refusing to discard invalid lines.
13. Dictionary: restore saved draft.
14. Dictionary: copy full draft.
15. Dictionary: add a single word with duplicate validation and Enter.
16. Dictionary: imported counts distinguish newly added words from existing ones.
17. History: pause automatic disk refresh while reading.
18. History: first/last page jump and page indicator.
19. History: copy all matching summaries, not just displayed page.
20. History: batch reset filters and restore search focus.
21. Theme gallery: eight luminance subdivisions accessible as filters, search terms and card identities.

Theme taxonomy checkpoint: permanent phases remain 312 each; eight nested subdivisions have 156 each. Fixed relative luminance boundaries: Light .93756, Dark .01111, Twilight dawn .4885, Twilight dusk .10163. These split current phase ranges into visibly brighter and deeper halves, retain original phase identifiers, and are not recalculated when filtering or adding presets. New cross-phase collections Lapis vellum, Rosewood porcelain and Pearl citrine each contain four presets. Future batches must be divisible by eight (minimum 12, thus normally 16) to keep subdivisions equal, or explicitly equalize a new taxonomy in the same commit. Historical 12-theme batches and this 12-theme migration remain intact.

Puzzle pools: all 18 existing curated banks 8→10 (144→180), new suffix pool adds 6 (186 total); shared vocabulary/clues 84→96; both symbol pools 10→12; characters and objects 10→12; markers 7→9; classification groups and members 8→10, 64→100 total. Mirror lengths 3–18→3–21 and grid routes 3–12→3–15. Four new families: suffix meaning, tile edge rotation, alphabetical neighbours, mirror row completion. Category gap 8→7. The arrow direction set is a fixed semantic alphabet, not a content pool.


### UX tax ledger (exact puzzle equalization and focus tools)
1. Puzzle: clear a mistaken submission directly.
2. Puzzle: copy question without solution; separate clipboard status.
3. Puzzle: clear stale error when editing the response.
4. Puzzle: disable completed answer actions and keep Continue focused on reload.
5. Puzzle: polite live regions for hints and clipboard feedback.
6. Puzzle: reduce empty minimum height of short choice lists.
7. Puzzle: unlimited undo for typed answers.
8. Checkpoint: copy recorded session summary.
9. Checkpoint: expose intention and stopping point without expanding manually.
10. Checkpoint: restore suggested resume note.
11. Checkpoint: copy note draft independently of save.
12. Checkpoint: directional action navigation.
13. Encore: directional action navigation.
14. Focus Tools: restore saved numerical goal fields as a group.
15. Break preferences: preview effective draft interval and duration.
16. Break preferences: restore saved settings independently.
17. Task defaults: reject negative target before save.
18. Task defaults: confirm destructive removal.
19. Resume note: restore last loaded or saved draft.
20. Resume note: copy draft without saving.
21. Resume note: confirm saved-note deletion.
22. Resume note: polite accessibility live status.
23. Intention: restore saved plan fields together.
24. Intention: copy draft plan.
25. Focus Tools: directional action navigation.

Puzzle families: 57→90; Numerical 15→15, Wordplay 8→15, Ciphers 8→15, Patterns & spatial 9→15, Vocabulary 9→15, Deduction & comprehension 8→15. All old IDs retained; additions allocated sequentially to a least-populated category. The 33-family odd batch is necessary for exact equality. Existing curated banks: 17 × 10→12, symbol patterns 10 rows/9 distinct→13 rows/12 distinct (historical duplicate preserved), suffix 6→8 (186→225 rows; 185→224 distinct question/answer pairs). Six new vocabulary banks start with four entries each, giving 249 rows and 248 distinct curated pairs in total. Paired vocabulary/clues 96→108; each of four existing symbol pools 12→14; assignment characters and objects 12→14 each; markers 9→11; classification groups 10→12, members 10→12 (100→144). Mirror lengths 3–21→3–24; routes 3–15→3–18. New curated banks excluded from old pool growth. Themes 1,248→1,264, eight subdivisions 156→158 each; Amber observatory and Iris archive each cover every subdivision. Minimum of the six foreground/surface contrasts for new themes is 4.98:1; source-level counts, sequential allocation and new color uniqueness checked. Scope: focused puzzle/checkpoint/encore and Focus Tools progress, break settings, resume note and intention surfaces; reviewed shared action navigation, dashboard and notification model. Other workspace surfaces are not comprehensively re-audited. Windows runtime and .NET test execution not verified.


### UX tax ledger (workspace settings and notification drawer)
1. **WorkspacePreferencesWindow:** Copy an individual valid palette hex value with a named action.
2. **WorkspacePreferencesWindow:** Invalid color tooltips explain the expected format; invalid copy is disabled.
3. **WorkspacePreferencesWindow:** Revert an individual sizing slider to its accepted value.
4. **WorkspacePreferencesWindow:** Show whether current settings differ from the accepted draft.
5. **WorkspacePreferencesWindow:** Disable no-op saved/default color restoration.
6. **WorkspacePreferencesWindow:** Disable palette export for invalid base color drafts.
7. **WorkspacePreferencesWindow:** Copy a valid draft palette as JSON without file dialogs.
8. **WorkspacePreferencesWindow:** Restore saved typography independently of palette and layout.
9. **WorkspacePreferencesWindow:** Copy the five effective font roles.
10. **WorkspacePreferencesWindow:** Keep import/export/copy results separate from validation.
11. **WorkspacePreferencesWindow:** Restore sizing settings without touching notebook settings.
12. **WorkspacePreferencesWindow:** Restore notebook settings without touching interface sizing.
13. **WorkspacePreferencesWindow:** Restore saved visual comfort independently.
14. **WorkspacePreferencesWindow:** Turn off comfort directly without discarding tint/strength.
15. **WorkspacePreferencesWindow:** Confirm replacing the whole draft with defaults.
16. **WorkspacePreferencesWindow:** Restore the actual default instruction-size value, not the heading value.
17. **WorkspacePreferencesWindow:** Show the effective clock-format dependency and retained dormant options.
18. **MainWindow.Notifications / MainWindow.xaml:** Sort by newest, oldest or sender without mutating inbox contents.
19. **MainWindow.Notifications:** Expose direct copy-selected action.
20. **MainWindow.Notifications:** Copy message body alone from the row menu.
21. **MainWindow.Notifications:** Explicitly discard Windows snapshot and invalidate stale reads.
22. **WorkspaceNotificationInbox:** Clear local reminders without discarding the Windows snapshot.
23. **MainWindow.Notifications:** Disable duplicate read requests and unavailable copy/reset/read actions.
24. **MainWindow.Notifications:** Show separate workspace/Windows source counts.
25. **MainWindow.Notifications:** Reset source, search and sort as one operation.
26. **MainWindow.Notifications:** Directional keyboard navigation on drawer actions.
27. **MainWindow.xaml:** Polite live-region status for inbox and operation feedback.
28. **MainWindow.Notifications:** Clear stale feedback when hiding the drawer.

Puzzle tax: 90→96, six categories 15→16; new IDs 90–95 are Greatest common divisor, Alphabetical letter sorting, Alternating alphabet shifts, Grid quarter turn, Contextual word sense and Set inclusion chain. Existing curated banks: 18 × 12→14 distinct pairs; suffix 8→10; six vocabulary banks 4→6 (248→298 distinct total across old banks); contextual word sense starts with four, giving 302 distinct curated pairs (303 rows; inherited duplicate preserved). Shared vocabulary/clues 108→116; four original symbol banks 14→16, transpose symbols 9→11, frequency symbols 6→8; people/objects 14→16 each; markers 11→13; classification groups 12→14, members 12→14 (144→196). Mirror route maximum 24→26, grid route maximum 18→20. No existing IDs removed. Themes 1264→1280, four phases 316→320 each, eight subdivisions 158→160 each; two new complete collections Verdigris atlas and Copper tide. Minimum new contrast 4.88:1, no duplicate new RGB tuples. Source inspection: workspace settings, main notification drawer, shared dialog, browser settings menu and workspace finder inventory; no exhaustive runtime audit. Deterministic source-level counts and palette math verified; .NET build, test execution and Windows runtime verification unavailable in this environment.


### Full theme-family coverage migration
The 1,280 explicitly authored presets remain in their original order and retain their colors, names, categories and font roles. 1,234 named families are recognized, merging only explicit category-qualified phase names (including historical daylight/midnight/sunrise/afterglow), not arbitrary phase-like words in distinct names. Fill the 8,592 missing companions deterministically from the first authored palette of each family, preserving its typography and category. All 9,872 names and six-color identities are unique. Each permanent phase has 2,468 presets and each subdivision has 1,234. Independently reproduced color math: every generated variant meets actual luminance classification and all six text/accent contrast checks; minimum 4.6205:1, no color collisions in the current catalogue. The generated layer is materialized once, not checked in as thousands of handwritten literals. The gallery supports exact family browsing from a card or the current draft and maintains 24-card pagination; cache searchable text, contrast and color identity lookup. Authored tax checkpoints still operate only on authored palettes. No new puzzle pass was counted for this follow-up; included with the pending 28-item UX pass and its six puzzle families. Actual .NET build and Windows execution are unverified.


### UX tax ledger: tab management and optional game puzzles
1. **WorkspaceTabManager:** Filter by resource type with per-kind counts.
2. **WorkspaceTabManager:** Sort results by name, kind or current/loaded state without altering toolbar order.
3. **WorkspaceTabManager:** Invert the visible selection.
4. **WorkspaceTabManager:** Locate current tab even when filters exclude it.
5. **WorkspaceTabManager:** Direct copy selected names.
6. **WorkspaceTabManager:** Move selected tab directly to start.
7. **WorkspaceTabManager:** Move selected tab directly to end.
8. **WorkspaceTabManager:** Remove group from selected tabs without closing views.
9. **WorkspaceTabManager:** Expanded retained and pinned counts.
10. **WorkspaceTabManager:** Feedback confirms visibility changes do not close loaded views.
11. **WorkspaceTabManager:** Reset type and sorting with other filters.
12. **WorkspaceTabManager:** F5 refresh while results have focus.
13. **WorkspaceTabManager:** Escape clears search from result list before closing dialog.
14. **WorkspaceTabManager:** Polite live-region metadata on counts and selection summary.
15. **WorkspaceTabManager:** Context menu exposes edge movement and inverse/current selection.
16. **FocusExitPuzzle:** Show checked attempt count without imposing a limit.
17. **FocusExitPuzzle:** Wordle feedback legend uses text, not color alone.
18. **FocusExitPuzzle:** Copy revealed hint independently.
19. **FocusExitPuzzle:** Copy solution only after puzzle completion or explicit reveal.
20. **FocusExitPuzzle:** Delete clears selected answer without triggering skip.

Puzzle taxonomy migration: 96→128 families. Card puzzles and Wordle & minigames start at zero and alternate additions at IDs 96–127 until each has 16, equal to all six existing categories. All original IDs remain unchanged. No mandatory games, timers or wagers added; these are self-contained puzzle snapshots. 26 prior curated banks each gain two distinct pairs (302→354); 18 established banks 14→16, suffix 10→12, six vocabulary banks 6→8, contextual sense 4→6. Shared words/clues 116→120; original symbol banks 16→18 each; transpose 11→13; frequency 8→10; people/objects 16→18; markers 13→15; classification 14→16 groups and 14→16 entries each (196→256); route maxima 26→28 and 20→22. New word-game bank starts at 32 five-letter words; standard deck and fixed board rules are semantic constants. New minigame symbol/peg pools subject to future pool tax. Theme milestone: 128 additional authored variants, sixteen named families across all eight subdivisions; 9,872→10,000 total, 1,408 authored, 8,592 generated, 1,250 named families, 2,500 per permanent phase and 1,250 per subdivision. New minimum contrast 4.6569:1; no duplicate RGB tuples against existing generated and authored palettes. Independent source-level verification only; Windows build and tests unavailable.


### UX tax ledger: Inscryption slider workspace and theme design provenance
1. **InscryptionSliderView:** Open a slider workspace directly from any optional puzzle.
2. **InscryptionSliderView:** Keyboard vertical movement and lateral focus navigation.
3. **InscryptionSliderView:** Accessible named tiles and explicit locked/empty states.
4. **InscryptionSliderView:** Selected tile indicator and legal-move availability.
5. **InscryptionSliderView:** Undo board changes without abandoning the puzzle.
6. **InscryptionSliderView:** Reset the current imported or generated arrangement.
7. **InscryptionSliderView:** Show checked damage and lane-by-lane reasoning.
8. **InscryptionSliderView:** Provide an optional lane hint and a reachable solution.
9. **InscryptionSliderView:** Copy board layout in the original portable format.
10. **InscryptionSliderView:** Copy the damage breakdown separately.
11. **InscryptionSliderView:** Load one local definition, with validation feedback and existing board preserved on error.
12. **InscryptionSliderView:** Import explicitly chosen folders with background validation and rejection details.
13. **InscryptionSliderView:** Navigate accepted imported files with previous/next and source index.
14. **InscryptionSliderView:** Display undoable board-change count.
15. **InscryptionSliderView:** Discard stale folder imports after moving/resetting/leaving a board.
16. **InscryptionSliderView:** Generate a new optional practice board without restarting verification.
17. **WorkspacePalettePicker:** Show historical automatic companion backlog count.
18. **WorkspacePalettePicker:** Filter the catalogue to historical companions needing individual design.
19. **WorkspacePalettePicker:** Label unresolved automatic companions on the cards.
20. **WorkspacePalettePicker:** Reset backlog filter when browsing a complete family or clearing filters.

Puzzle taxonomy 128→144 (nine categories, 16 each). IDs 128–143 are Inscryption families, stable historical IDs unchanged. Curated banks 354→406 distinct pairs (all 26 grow by two): established 16→18, suffix 12→14, equalization vocabulary 8→10, contextual word sense 6→8. Shared word/clue bank 120→122, original symbols 18→20, transpose 13→15, frequency 10→12, people/objects 18→20, interruption markers 15→17, classification 16→18 groups and members (256→324), route maxima 28→30 and 22→24, word-game bank 32→34, matching symbols 10→12, Mastermind colors 6→8. Standard deck/card rules are semantic constants. Imported puzzle board validation is conservative, not full game parity. No mods executed; unknown IDs or unsupported vanilla rules denied. Independent local-rule reproduction previously found reachable solutions in the four original drawer examples; .NET and actual Windows/game parity not run.

Theme tax: 16 separately hand-specified new variants (Cabin lantern and Pixel moss), 1,424 literal base presets and 10,016 total, 1,252 families, 2,504 each permanent phase and 1,252 per subdivision. Separately replace eight historical automatic companions with individually specified designs (Lapis vellum and Pearl citrine); outstanding automatic companions 8,592→8,584. Their old colors remain loadable and resolvable as aliases, existing names/favorites remain. New family automatic completion is disallowed beyond the historical 1,280 authored boundary. Historical fallback generation remains for compatibility until remaining debt is reviewed; it is not design credit. Earlier 128 algorithm-derived complete family literals at indices 1280–1407 also merit individual design audit and are not included in the 8,584 gap-companion count. No .NET or WPF runtime available; tests added, not executed.

Vanilla references reviewed: https://inscryption.fandom.com/wiki/Cards (base stats), https://inscryption.fandom.com/wiki/Stoat (Act I talking variant 1/3), https://inscryption.fandom.com/wiki/Sigils (combat effects), https://inscryption.fandom.com/wiki/Variable_Stats (Ants is variable power, not a sigil), https://inscryption.fandom.com/wiki/Loose_Tail (right then left, one 0/2 tail), https://inscryption.fandom.com/wiki/Waterborne and https://inscryption.fandom.com/wiki/Touch_of_Death. These establish card-rule intent; the local cabinet movement and combat sequencing still require comparison against the actual game. Direct access to some Fandom pages was blocked; indexed article content was available. No copied wiki art or prose is bundled.

Follow-up definition-derived rules: add Repulsive, Detonator (recursive adjacent/opposing damage), Leader, Attack/Null Conduit, Brittle, Great Mox and Gem Dependant to the single-phase evaluator, including exact vanilla IDs Bombbot, ForceMage, AttackConduit, NullConduit, Alpha, SkeletonMage, MoxTriple and TechMoxTriple. Sources: https://inscryption.fandom.com/wiki/Detonator , https://inscryption.fandom.com/wiki/Attack_Conduit , https://inscryption.fandom.com/wiki/Circuits , https://inscryption.fandom.com/wiki/Gem_Dependant , https://inscryption.fandom.com/wiki/Mox_Sigils , https://inscryption.fandom.com/wiki/Cards . No claim that the complete engine's trigger ordering has been reproduced.

Independent JavaScript reproduction of the final local evaluator and reachable-state search against all nine upstream .pdef files in Chaosyr/SliderPuzzlesAPIExpansions: six base puzzles and three bonus puzzles all found a reachable layout with at least five direct damage (eight score five, gem-dependent intro scores six). All nine fixtures added to C# regression source. This is an independent model check, not a C# test run or in-game verification. Final theme catalogue independently reproduced: 10,016 active distinct tuples, 1,252 per subdivision, eight reviewed historical replacements, minimum contrast 4.6801:1 on replacements and 4.8477:1 on new family tax. Remaining historical gap companions 8,584; separate 128 formula-derived complete literals awaiting design audit.


### Per-commit tax: sigil coverage, portrait-free cabinet and twelve-family remediation

UX ledger (15+): 1 portrait-free tile layout; 2 vanilla stat texture lookup; 3 vanilla sigil texture lookup; 4 local icon folder selection; 5 text fallback for missing assets; 6 optional tile names; 7 accessible individual icon tooltips; 8 live damage preview toggle; 9 scale progress display; 10 Home/End lane focus; 11 copy original layout; 12 paste validated layout; 13 save separate .pdef; 14 copy selected card ID; 15 explicit sigil coverage reference; 16 disable empty damage-copy action; 17 disable hint after solve; 18 show icon availability; 19 restore text-only presentation. Local folder selection is not a bundled texture pack or a game extraction tool.

Theme: 12 complete historical families remedied, 72 missing companions replaced, 80 cumulative reviewed, remaining 8,512 automatic companions (plus separate 128 formula-derived authored variants awaiting design audit). Amber cabinet and Violet astrolabe provide 16 explicitly specified new palettes. Independent reproduction of palette classification and uniqueness gives 10,032 active unique palettes, 1,254 families and each subdivision, 2,508 per permanent phase; minimum contrast new 4.6284:1, reviewed 4.5035:1. No automatic generation used for these designs.

Puzzle: 144→153, nine categories 17 each; 26 curated banks +2 pairs each (406→458); vocabulary/clues 122→124, symbol banks +2, assignment people/objects +2, markers +2, route maxima +2, classification 18×18→20×20; Wordle words 34→36, memory symbols 12→14, Mastermind colors 8→10. Practice card pool expanded. Sigil reference covers 94 printed playable sigil names (33 local combat model, 50 other event dependencies, 11 unresolved combat cases); not a full simulation. Added multi-strike, armor, stinky, power modifiers, combined burrow/flight defense, gem and conditional power hooks. Source references: https://inscryption.fandom.com/wiki/Sigils ; https://inscryption.fandom.com/wiki/Card_Battle ; https://old.thunderstore.io/c/inscryption/p/MADH95Mods/JSON_and_CSV_Loader_Nightly/wiki/5858-vanilla-card-names/ ; https://github-wiki-see.page/m/Chaosyr/JSONCardLoaderWiki/wiki/Vanilla-Enums . Runtime parity and Windows build not verified. Remaining sigils require explicit event/choice modeling; coverage registry is not behavioral support.

### Focus-retention implementation and owner-directed taxonomy correction

Primary scope: working-time intention reminders; explicit saved default for local timed reminder speech; manual top-level website read-aloud with navigation and visibility cancellation. Existing emergency, restriction, task, and storage contracts remain unchanged. Added preference and reminder-flag regressions; Windows speech and WebView2 behavior require manual verification. These primary changes do not count toward the unrelated UX tax. The owner specified fifteen previous UX improvements owed in addition to fifteen unrelated current-pass improvements. The following independent ledger and migration record separate those from the primary focus-retention work. Build and Windows runtime qualification are intentionally left to the owner.

#### Unrelated UX tax ledger

Current pass (15):
1. Application catalogue: independent search clear.
2. Application catalogue: first-result navigation.
3. Application catalogue: last-result navigation.
4. Application catalogue: category coverage and pre-search counts.
5. Application catalogue: copy selected name.
6. Application catalogue: copy selected description.
7. Application catalogue: Escape clears an active search before closing.
8. Application catalogue: polite result count.
9. Application catalogue: polite clipboard feedback.
10. Application catalogue: clear stale operation feedback when selection changes.
11. Running windows: copy executable path.
12. Running windows: copy selected titles.
13. Running windows: copy selected process IDs.
14. Running windows: F5 refresh from results.
15. Running windows: invert visible selection without adding hidden rows.

Prior debt (15):
1. Running windows: independent search clear.
2. Running windows: Escape clears an active search.
3. Running windows: accessible discovery and selection status.
4. Running windows: accessible operation feedback.
5. Running windows: clear stale feedback on selection change.
6. Resource groups: reset sort and search filters.
7. Resource groups: independently clear search.
8. Resource groups: locate the current exact group.
9. Resource groups: copy the selected group name.
10. Resource groups: copy selected resource names.
11. Resource groups: use a group name as an editable draft, without applying it.
12. Resource groups: clear new-name draft independently.
13. Resource groups: retain results and selection when filtering yields the same rows.
14. Resource groups: announce selection impact and group counts politely.
15. Resource groups: Escape clears active search before closing.

Additional uncredited refinements: contextual access to the new copy actions, accessible draft-validation and copy feedback, and stale group feedback clearing.

#### Puzzle and theme accounting

At ID 153 the old category taxonomy is retained solely for historical checkpoint tests. Inscryption IDs 128–143 and 152 are one selectable family in Minigames, not seventeen independent families. Split Word deduction from Minigames. Effective pre-migration counts: seven categories at 17, Word deduction at 5 and Minigames at 13. Add 25 generator IDs: one per each of the seven categories, thirteen Word deduction families and five non-Inscryption minigame families. The active catalogue has 162 selectable families, exactly eighteen per each of nine categories, with 178 preserved generator IDs. Random selection is category → family. The single Inscryption family always opens a generated playable cabinet board; legacy text-rule snapshot IDs remain explicitly callable for regression testing, not independently sampled.

All 26 curated banks gained two distinct question/answer rows (52 total; 458→510 distinct pairs). To meet the owner’s equalization goal, the suffix bank gained four additional rows, six smaller vocabulary banks gained eight each, and contextual sense gained ten, bringing every bank to 22 distinct pairs (572 total, +114 vs the prior checkpoint). One identical repeated pattern row was removed without losing any distinct content. Shared word/clue pairs 124→126; six symbol pools +2; assignment people/objects +2; interruption markers +2; mirror/grid route maxima +2; classification 20×20→22×22; Wordle words 36→38; memory symbols 14→16; Mastermind colors 10→12; practice attackers 6→8; the three previous nine-category word/definition banks each +2. Semantic constants such as the standard deck, Morse alphabet, directions and gem colors stay fixed. New migration families introduce their own banks. Counts checked by source inspection; the user will run tests.

Theme work adds Porcelain tide and Copper quill (eight individually specified appearances each), separately from Moss, Sepia, Ember, Burgundy, Lavender dusk, Graphite gold, Ink, Pewter, Carbon mint, Glacier, Cobalt and Storm. The latter replace 84 generated companions; cumulative reviewed 164; historical gap backlog 8,428. Total authored presets 1,456, named families 1,256, total gallery presets 10,048, each subdivision 1,256. Independent six-role palette checks passed for 100 new/replacement tuples (minimum contrast 4.602:1), with explicit existing literal-key collision checks. Full C# catalogue initialization and Windows visual review are not run.

#### Automatic cabinet icon provisioning

`SliderIconPack` retrieves only fixed vanilla ability PNG filenames derived from its mapping and five named variable-stat PNGs from the publicly accessible reference at https://ingoh.net/inscryption/textures/all/. Original artwork belongs to the Inscryption rights holders; no downloaded artwork is bundled or represented as freely licensed. Numeric Power/Health retain readable numbers and text when no verified standalone texture is available. Asset lookup is independent of sigil simulation coverage.

`InscryptionSliderView` opens immediately with local cached or text tiles, automatically fetches on loading, and replaces only the tile content, retaining arrangement, selection and keyboard focus. Explicit text-only and local-folder overrides remain. The cache is under the current user's LocalApplicationData/Lockdown and Focus/Cache/InscryptionIcons/v1; PNG signature, dimensions, bounded payload and decoding are checked before atomic cache replacement. No redirects, cookies, arbitrary remote URLs, portraits or executable content. A network outage leaves the cache usable. Per-request deadline: eight seconds; overall attempt budget: 45 seconds plus at most one in-flight request. Reopening a cabinet within 15 minutes of a completed attempt reuses the cache unless the user explicitly retries. Leaving the view cancels the fetch.

The procedural mirrored-symbol generator now samples its actual expanded symbol array, not only the first four positions. Comparable procedural content counts remain an ongoing equalization goal, with fixed semantic domains exempt.

#### C# style and XML documentation audit

The root .editorconfig records the adapted JSONLoader 3 conventions: four spaces, explicit types, file-scoped namespaces, Allman braces, predictable spacing and readable multi-line blocks. Main-project documentation output is enabled. The standalone, read-only Tools/StyleAudit C# project uses the selected SDK's Roslyn parser rather than regex-only declaration matching or a separately versioned package. It reports source locations for missing/empty summaries, individual parameter and generic-parameter contracts, and non-void returns, including private/internal members. The main WPF project excludes its tool sources.

Owner-run checks from the repository root:

```text
dotnet format "Lockdown and Focus.sln" --verify-no-changes
dotnet run --project Tools/StyleAudit/StyleAudit.csproj -- .
```

These checks were not executed in this source-only pass. XML contracts were added to the changed reminder, cabinet asset, and slider model paths. Existing repository-wide formatting and XML-documentation coverage are not represented as complete; the new audit reports remaining declarations for substantive review rather than inserting mechanical summaries. No canonical game rules, recovery controls or unrelated repositories were rewritten.

## Equalization and remediation follow-up

Primary work: reduce unequal procedural content banks, individually remediate historical theme appearances, and improve behavioral C# XML contracts. Compilation and runtime validation remain owner-executed. No changes to recovery, restrictions, puzzle optionality, or persistence formats.

### Puzzle and pool ledger

The nine-category migration remains stable: IDs 178–186 add Median of an odd sample, Two-word initial exchange, Run-length message decoding, Shared availability interval, Knight legal destination, Part of speech in context, Blackjack soft ace valuation, Hangman candidate inference, and Sokoban single-box push, respectively. The source catalogue reaches 171 independently selectable families, nineteen per category, and 187 generator IDs. Inscryption is still one selectable cabinet family.

- Existing curated banks: 26 × 22 → 26 × 24 = 624 distinct question/answer pairs (+52). The new grammar family has 24 authored sentence examples, separate from the growth tax; combined curated rows including that family are 648. Choices are not counted as extra variants.
- Four compatible five-letter banks (38, 12, 12, 24) → a shared union of 45 words, retaining all previous distinct words plus FABLE and QUEST. Generators use independent copies where applicable.
- Six compatible visual-symbol banks (24, 24, 24, 24, 19, 16) → a shared 28-symbol bank; independent copies prevent shuffle mutation. Four new symbols added to the union.
- Assignment people and objects: 24→28 each. Memory labels: 16→28. Mastermind colors: 12→28. Interruption markers: 20→22. Shared word/clue bank: 126→128.
- Classification: 22×22 → 24×24, adding two entries per old category and two new 24-entry categories (constellations and textile fabrics). Total 484→576. The vegetable label now describes both culinary roots and stems.
- Contextual word/clue recall: 12→34 pairs. Instrument terminology: 8→34 pairs. Practice attackers: 8→10. Reflective templates: 50→52.
- Mirror-route and grid-route length domains each extend by two. Fixed deck ranks, suits, board rules, Morse alphabet and direction domains are preserved.
- Pool-size targets are semantic: equalize comparable banks without replacing meaningful specialized content, and continue raising the shared targets. Source checks count literal content; seeded generator coverage and correctness tests are owner-run.

### Historical theme remediation and new authored families

The next twelve historical families (Aurora, Pine, Fern, Sage, Cedar, Amber, Terracotta, Mulberry, Amethyst, Rosewood, Library lamplight, Chalkboard) receive seven individually selected companion palettes each. Their existing authored appearance is untouched. Cumulative reviewed gap companions: 164→248; remaining 8,428→8,344. The previous formula-derived authored palette debt is tracked separately and not claimed as resolved. New families Juniper brass and Pearlescent plum each supply eight individually selected appearances; authored presets 1,456→1,472, named families 1,256→1,258, gallery 10,048→10,064. All 100 added/replacement six-role tuples passed independent contrast and appearance classification checks (minimum 4.5319:1) and literal color-key uniqueness checks. Full generated catalogue initialization and saved alias verification remain owner-run.

### Unrelated UX tax: session history

The following fifteen improvements are unrelated to the primary content and style remediation:
1. Inclusive local start-date range filtering with explicit reversed-range feedback.
2. Minimum elapsed-duration filtering.
3. Filter for sessions with recorded breaks.
4. Configurable page size (25, 50, 100, 200), preserving the approximate first visible record.
5. Sort by longest non-break time.
6. Sort by longest break duration.
7. Sort by most recorded breaks.
8. Independent search clearing without resetting the other filters.
9. Copy the current visible page rather than all matching records.
10. Copy matching elapsed/non-break/break totals.
11. Copy only the selected task name.
12. Copy only the selected timing breakdown.
13. Locate the current opted-in session, explicitly resetting filters and selecting its actual page.
14. F5 refreshes from anywhere in the history window.
15. Ctrl+F focuses and selects the current search text.

Additional uncredited refinements: Escape clears an active search from the results list, polite status announcements, contextual access to targeted actions, and a collapsed-by-default advanced filter section. Reset filters resets the new filtering controls; page size is an independent presentation choice. No change to stored records or deletion behavior.

### C# documentation remediation

This pass improves source contracts in the history viewer and selected pure helper files, including parameters, return values, units, state ownership and failure cases. Full repository-wide formatting and documentation coverage are still outstanding; no generated boilerplate or claimed compiler-verified coverage. The existing Roslyn-based StyleAudit remains read-only. See the per-file documentation remediation record below.

Reviewed helper files: FocusMilestones.cs, NotebookLayoutMath.cs, ToolbarScrollMath.cs, BrowserAppearance.cs, BrowserReadingSettings.cs, WebsiteCitation.cs, WorkspaceNotificationInbox.cs, FocusShortcutRules.cs. Added explicit parameter and return contracts to the previously underdocumented methods and positional records; documented private milestone and notification storage. Browser reading and appearance helpers also received local declaration/formatting cleanup. Shortcut-rule behavior is unchanged. These are source-level edits, not a successful StyleAudit execution.

## Feature backlog implementation: first slice of Batch A (007 and 030)

Source work based on the 100-proposal handoff dated 15 December 2026. Notebook page creation, duplication, revisions, and task-local checklist templates already existed; these are not counted as new features. Proposal 007 adds a searchable library of explicit task-local Markdown snapshots and five factory templates. Proposal 030 adds the reading journal template, with editable chapter/section and page-range fields in the generated document, distinct sections for quotations and personal interpretation, and no inferred completion. Optional progress associations, deadlines, multiple objectives, writing targets and checklist merge/append workflows are not included in this slice.

The new notebook template catalogue is stored through FocusLocalStore in a separate versioned task-local JSON file using existing task hashing and atomic write infrastructure. It does not change the checkpoint schema, existing notebook pages, history, template source, or consent. Saved templates are explicitly named and categorized, with immutable IDs and validation; deletion requires confirmation and does not modify derived pages. Factory templates cannot be deleted. Creation copies the exact previewed source into a new notebook page ID, then uses the normal checkpoint pathway. There is no cross-task template discovery or implicit capture.

This slice is admitted together with the separately scoped tax ledger below. Owner-run compile, regression and WPF validation remain outstanding.

### Notebook-template batch: unrelated notification-inbox UX tax

1. Clear notification search independently of source and sort.
2. Ctrl+F in the drawer focuses and selects search.
3. Jump to the first visible result.
4. Jump to the last visible result.
5. Open a selected notification in a read-only full-message report.
6. Copy only the selected sender.
7. Copy only the selected title.
8. Copy the selected timestamp in round-trip ISO format.
9. Copy visible titles.
10. Copy visible message bodies.
11. Copy distinct visible sender names.
12. Copy the visible result and source-count summary.
13. Filter by the selected exact sender.
14. Remove the sender filter independently of search and source.
15. Toggle a nonempty-message-body filter.

Additional uncredited changes: polite count announcements, stale selection feedback clearing, accessible contextual access, and resetting transient sender/body filters when closing the interactive drawer. Windows notifications remain read-only, explicitly retrieved and not persisted. Review/copy/filter actions do not dismiss or launch notifications.

### Content and palette tax

IDs 187–195: Weighted mean, Alternating letter extraction, Binary ASCII decoding, Two-set union membership, Manhattan distance, Adjective degree comparison, Card rank interval count, Excluded-letter candidate deduction, and Tents adjacent-cell deduction. The nine categories have 20 selectable families each (180 total), preserving 196 stable generator IDs and one selectable Inscryption cabinet family. The 26 original curated banks each gain two distinct question/answer pairs (624→676); grammar 24→26; new adjective degrees 26. Together 28 comparable banks have 26 entries each (728 total). The shared five-letter vocabulary 45→47, symbol pool 28→30, assignment names and objects 28→30 each, memory labels and colors 28→30 each, contextual and instrument pairs 34→36 each, definition pairs 128→130, interruption characters 22→24, route domains +2 each, and prompts 52→54. Classification 24×24→26×26 (576→676), including two new categories (buildings and map projections). Practice attackers 10→12. Fixed rule constants remain unchanged.

Twelve historical families receive seven manually specified companions each: Drafting blueprint, Ink & parchment, OLED neutral/cyan/amber/orchid/rose/moss, Candlelit vellum, Rainy windows, Fountain pen and Winter library. Saffron porcelain and Sea glass violet supply 16 independent new appearances. Historical companions 248→332 reviewed (8,344→8,260 remaining); named families 1,258→1,260; authored presets 1,472→1,488; total gallery 10,064→10,080. All 100 new/replacement palettes pass source-level appearance and six foreground/background contrast checks (minimum 4.5222:1); full WPF rendering and generated-catalogue initialization remain unexecuted.

No compilation/runtime checks performed by this pass, per owner handoff. The independent tax is not counted toward backlog feature completion. The optional progress association in 030 and other everyday-study proposals remain separate work.

## Everyday-study continuation: 006 and 025

Proposal 006 extends existing notebook statistics with one optional persistent whole-page goal per page (words, parsed prose paragraphs, or parsed outline headings as sections), current/target/remaining count, target-reached feedback, and signed net session change. Goal editing is available in the page menu, editor context and command centre. Selecting text does not alter goal counts. Session entry captures immutable source references; baseline counts are cached lazily per page/unit. New pages start from zero, including explicitly created template content. A separate task-local writing-targets-v1 record is atomically written only when accepted; zero removes the goal. Optional goal errors are nonfatal; cancellation and goal editing never change notebook source, revisions, accepted progress or exit/recovery. Retain goals keyed by page identity so deleting/recovering a page does not silently change the goal. No automatic goal is copied on duplication.

Proposal 025 extends the existing checklist template storage and parent draft. Browse the saved task template or built-in Reading, Writing, Research and Meeting descriptions; edit an incoming copy and inspect repeated labels and resulting checked/total counts. Merge is the default: append only new case-insensitive trimmed labels, preserving all existing items, order and completion marks (even existing duplicates). Append includes repeated incoming steps, all unchecked; explicit replacement is confirmed. No template completion marks are copied, and cancel leaves the parent draft unchanged. Save the parent checkpoint to accept the result. The existing independent Save reusable checklist action remains explicit. No parallel checklist system or implicit task launch.

See [feature roadmap status](FEATURE_ROADMAP_STATUS.md) for the proposal ledger. Source implementation is separate from owner validation.

### Unrelated UX tax: Manage tabs

1. Unpinned-only view state filter.
2. Current-tab-only filter.
3. Reverse alphabetical list sort.
4. Group then name sort.
5. Hidden-first sort.
6. Pinned-first sort.
7. Clear search without changing filters.
8. Ctrl+F focuses and selects search from anywhere in the dialog.
9. F5 refresh from anywhere in the dialog, extending the existing results-only shortcut.
10. Jump to first visible result.
11. Jump to last visible result.
12. Select only shown results.
13. Select only hidden results.
14. Copy full details of selected resources.
15. Copy the entire visible resource report.

Review actions are available from an explicit action menu and the existing row context menu. Filters, sorting, navigation, selection and reports do not load, close, reorder or change visibility of resources. Selection filters apply only to visible results; copy reports use existing local resource metadata and explicit clipboard actions. No new input restrictions or recovery changes.

### Content and theme ledger

IDs 196–204 introduce Arithmetic sequence sum, Outer letter exchange, Vigenere key stream, Symmetric difference membership, Grid line of sight, Verb tense identification, Card color and rank removal, Required-letter candidate deduction, and Nonogram row minimum length. Nine equally populated categories at 21 selectable families each (189 total; 205 stable IDs). Inscryption remains one selectable family. Historical 26 banks and the grammar/adjective banks grow from 26 to 28; the new tense bank starts at 28 (812 total curated entries, +84). Five-letter words 47→49; visual symbols, assignment names/objects, memory labels and Mastermind colors 30→32; contextual/instrument banks 36→38; shared definitions 130→132 distinct pairs. The prior HOURGLASS duplicate answer word is corrected (the original entry remains); 132 distinct words now. Classification 26×26→28×28 (676→784 unique items, +108), adding pasta shapes and punctuation marks. Interruption pool was actually 25 distinct letters, now complete at 26, correcting the preceding count label. Route length domains +2 each; reflective prompts 54→56; practice attackers 12→14. Existing fixed alphabets/deck/board rules remain unchanged.

Fourth historical family batch: OLED cobalt/copper/jade/amethyst/terminal/indigo ink/heather, Midnight quill, Sepia manuscript, Scriptorium, Editorial slate and Quill and vellum. Seven individually designed replacements each; 84 historical companions, 416 reviewed cumulative and 8,176 outstanding. Rosewater graphite and Glacial copper supply 16 separately authored appearances. Authored presets 1,488→1,504; families 1,260→1,262; gallery appearances 10,080→10,096. All 100 new/replacement six-role palettes passed literal color identity, brightness subdivision and six required contrast checks (minimum 4.5570:1). The formula-derived authored backlog is tracked separately; no claim of full WPF or compiler validation.

Owner-run compilation, seeded tests, WPF visuals and runtime interaction remain outstanding.

## Everyday study 035 and session history

The return card is opt-in. Only the preference persists. The action and page ID are transient, the session clock resumes before display, and the page is resolved again on activation. A missing resource never triggers a launch. The existing header and card share ResolveNextAction. No changes to exit or recording consent.

### Independent history improvements

FocusHistoryWindow.cs and FocusDashboardTools.cs provide the following controls for existing local summaries.

1. Filter by target status, with an explicit unset choice.
2. Filter by checklist status without treating empty lists as complete.
3. Limit elapsed time to find shorter sessions.
4. Require a minimum non-break duration independently of elapsed time.
5. Isolate records without breaks and prevent conflicting break filters.
6. Apply local date presets for today, seven days or month to date.
7. Clear date limits while keeping other criteria.
8. Swap reversed dates in place.
9. Explain incompatible duration limits.
10. Sort shortest sessions first.
11. Sort by fewest recorded breaks.
12. Sort by most checked steps.
13. Restrict results to the selected task with exact case-insensitive matching.
14. Find sessions on the selected record’s local start day.
15. Copy matching non-break totals grouped by task across pages.
16. Copy selected progress and checklist counts alone.
17. Copy start and end or checkpoint timestamps with offsets.
18. Show a recovery suggestion for empty filtered results.
19. Scroll expanded options separately on small screens.

### Catalogue and review

IDs 205–213 add remainder, sorted letter rank, shifted mirror decoding, inclusive overlap, border counting, dictionary guide words, deck indexing, missing-letter sums and circular elimination. The nine categories grow from 21 to 22 each. Selectable families rise from 189 to 198 and stable IDs from 205 to 214. Cabinet variants retain one share.

Each of 29 curated banks grows from 28 to 30 distinct pairs (812 to 870). Five-letter words grow from 49 to 51. Visual symbols, assignment names and objects, memory labels and colors each rise from 32 to 34. Context and instrument pairs each grow from 38 to 40, broad definitions from 132 to 134, classification from 28 × 28 to 30 × 30, practice attackers from 14 to 16 and reflections from 56 to 58. Maximum route length increases from 34 to 38 moves.

Moss and marigold and Ink and lilac each add eight authored appearances. Quiet graphite, OLED mulberry, Moonlit observatory, Arctic laboratory, Twilight fjord, Herbarium, Silver birch, Tidal marsh, Copper atelier, Saffron hearth, Orchid archive and Dusty peony replace seven companions each. Reviewed companions rise from 416 to 500, leaving 8,092. Earlier formula-derived authored debt is separate.

Reviewed README, user guide, roadmap, testing notes and contributor checkpoints. Source checks cover counts, XAML handlers, contrast and subphases. Windows layout, compilation, seeded test execution and packaging remain unverified.

## Calendar and study objectives cluster (019 and 021)

StudyPlan.cs and FocusLocalStore use one optional study-plan-v1 file per task. Each replacement backs up the previous file and uses the existing temporary write path. The editor compares the accepted snapshot before replacement. This check is optimistic and does not serialize independent application processes. Existing progress, session history, task CSV and sprint definitions are unchanged.

MainWindow.LocalClock.cs reads summaries on open and refresh. The chooser only suggests a task. MainWindow.StudyPlan.cs owns the private draft and MainWindow.xaml.cs exposes its summary. Date-only deadlines expire on the following local day. Timed dates use local civil time.

### Independent running-window picker improvements

All entries below are in RunningWindowPicker.cs. Source inspection covers the intended interaction. Windows verification is pending.

1. Search just the caption to avoid metadata matches.
2. Match a title prefix to find similarly named files.
3. Match an exact title without the appended PID.
4. Match an exact PID to prevent substring collisions.
5. Match case for filenames differing by capitalization.
6. Isolate repeated captions for disambiguation.
7. Filter to processes with multiple windows.
8. Reverse title sorting to reach the far end of the alphabet.
9. Order by oldest process first for long-running applications.
10. Sort by discovered window count to group large processes.
11. Show distinct process totals alongside matching window counts.
12. Show the number of sibling windows in selected details.
13. Report discovery additions and removals with the refresh time.
14. Copy visible captions without paths or appended process metadata.
15. Locate the first or last selected row without discarding a multi-selection.
16. Include visible windows belonging to already selected processes.
17. Reduce a selection to the first selected row per process in display order.
18. Ctrl+F focuses and selects the current search text.
19. F5 refreshes while focus is outside the result list.
20. Scroll header and footer independently so controls leave room for the results.

### Per-commit catalogue checks

Nine additions, IDs 214–222, cover common multiples, weaving, rail decoding, feasible appointments, quarter turns, insertion ranks, card replacement, cyclic letter clues and a take-away game. Stable IDs increase 214 to 223. Selectable families increase 198 to 207, with nine categories of 23 and one cabinet share.

Each of 29 curated banks grows 30 to 32 (870 to 928 pairs). Five-letter words grow 51 to 53. Visual symbols, names, objects, memory labels and colors each grow 34 to 36. Context and instrument pairs each grow 40 to 42, broad definitions 134 to 136, classification 30 × 30 to 32 × 32, practice attackers 16 to 18, reflective prompts 58 to 60. Maximum route length grows 38 to 42.

Honey and lapis and Wild mint and fig supply 16 individually selected appearances. Humanist folio, Gothic marginalia, Roman lecture, Modernist journal, Typewriter archive, OLED icefield, OLED emerald, OLED persimmon, OLED lunar violet, OLED silver, Sandalwood folio and OLED arctic plum each receive seven reviewed companions. Reviewed count rises 500 to 584, leaving 8,008. Earlier formula-derived authored presets remain separate.

Updated the README, guide, testing instructions and status ledger. The [continuation rules](ROADMAP_WORKFLOW.md) define the evidence required for acceptance. Source checks cover data, XAML handlers, changed palette contrast and balance. Build and runtime validation remain with the owner.

## Reading journal associations (030)

An optional ReadingLinks dictionary in the version 1 study plan maps page IDs to objective IDs. An absent property loads empty. An empty key refers to Notes and an empty value refers to the primary task goal. StudyPlan.WithReadingGoal copies the mapping before editing. MainWindow.ReadingLinks.cs verifies the session, page and objective, then saves via the existing backed-up plan store. The stale-draft comparison includes links. Goal edits preserve them. There is no Markdown mutation or progress inference. A removed goal remains explicitly unresolved. A deleted page's ID can remain dormant in the plan so restoring the same identity can recover the link. A fresh page does not inherit it.

### Independent UX work for UX-GROUP-001

WorkspaceGroupPicker.cs implements these changes. Source inspection checked event wiring and that assignment still uses the existing confirmation actions. Windows checks remain pending.

1. Find selected resources by name or current group to inspect large selections.
2. Search destination groups by member names when the group name is unfamiliar.
3. Use exact case and spelling to distinguish similar labels.
4. Limit destinations to groups already represented in the selection.
5. Find destinations untouched by the selection.
6. Locate open, pinned or hidden resources through group filters.
7. Identify single-resource groups for consolidation.
8. Sort small groups first to find sparse destinations.
9. Rank destinations by moves needed, breaking ties by size.
10. Browse names in reverse order.
11. Find busy groups by open resource count.
12. Preview current membership and resource type before assignment.
13. Inspect exactly which resources would move and their source groups.
14. Review counts of open, pinned and hidden members without leaving the picker.
15. Copy matching group names and sizes for planning.
16. Copy just the proposed moves without applying them.
17. Reuse the current search as a new-group draft.
18. Locate a similar existing group from a typed draft, including Enter on a duplicate.
19. Jump to search or the new-name draft with Ctrl+F or Ctrl+N.
20. Scroll filters and draft tools separately while retaining the primary action band.

### Per-commit catalogue and review

IDs 223–231 add missing mean, letter-pair cancellation, reversed alphabet indices, meeting buffers, interior grid points, ordinal endings, remaining suit fractions, overlapping word clues and reflected movement. Generator IDs rise 223 to 232 and selectable families 207 to 216. All nine categories grow 23 to 24 each. The cabinet keeps one family share.

Each of 29 curated banks grows 32 to 34 distinct pairs (928 to 986). Five-letter words grow 53 to 55. Visual symbols, assignment names and objects, memory labels and colors each grow 36 to 38. Context and instrument pairs each grow 42 to 44, broad definitions 136 to 138, classification 32 × 32 to 34 × 34, practice attackers 18 to 20 and reflections 60 to 62. Maximum route length rises 42 to 46.

Claret and parchment and Coastal iris add 16 authored presets. Rainwashed study, OLED dusk tide, Rain on copper, OLED forest dusk, Linen observatory, OLED violet glass and Researcher S01–S06 receive seven reviewed companions each. Original presets and legacy alias resolution remain intact. Reviewed count rises 584 to 668, leaving 7,924. Earlier formula-derived authored debt is separate.

Reviewed the README, user guide, testing matrix, plan persistence, notebook ownership, picker and catalogue contracts. Updated the workflow and acceptance records to preserve the owner's scope and branch instructions. No build or Windows execution was performed.

## Reading queue · 074

The sortable research table had status labels but no manual order or resume action. MainWindow.ReadingQueue.cs projects existing Group keys. MainWindow.WriterTools.cs uses the existing button dispatch only after explicit selection. ResearchNote.ReadingOrder defaults to zero. FocusLocalStore.OrderReading verifies each snapshot, backs up the file and writes one reordered set. MainWindow.Research.cs preserves ranks on unrelated edits. There is no parallel resource library, navigation observer, inferred completion or reading gate. Only stable resources in the selected group are shown. Shared resource positions are task-wide. The independent owner correction moves typed confirmation to stage five in MainWindow.ConfirmExitPrompt, FocusExitChallenge and FocusExitReview.

### UX-RANGE-001 · independent calendar improvements

The existing calendar could browse one day but could not estimate a workload between dates. MainWindow.LocalClock.cs opens MainWindow.DateRange.cs, with inclusive arithmetic in StudyPlan.cs (ReadingCalendarMath). All changes are local to this dialog except an explicit clipboard copy or calendar jump. Source observations follow. Windows evidence is pending.

1. Choose an inclusive calendar span to measure elapsed calendar days across clock changes.
2. Swap endpoints to recover a reversed range without retyping.
3. Jump to month end including February in leap years.
4. Align a plan with the current calendar quarter boundary.
5. Translate signed day offsets into an end date.
6. Locate the next available day after the start, skipping holidays.
7. Choose a personal workweek including optional weekends.
8. Exclude individual dates once even if repeated.
9. See the net count of available days after exclusions.
10. Inspect a weekday breakdown for recurring commitments.
11. Identify ISO week and week-year at both ends across New Year.
12. Distribute whole units of work and see how many days need an extra unit.
13. Compare the workload with a daily limit to expose shortages or spare capacity.
14. Estimate the minimum number of days at the chosen pace.
15. Copy a self-contained estimate without task or notebook data.
16. Return the calculated end to the calendar without setting a deadline.
17. Clear stale estimates and disable copying for invalid workloads or exclusions.

### Current puzzle and appearance accounting

FocusExitPrompts.cs adds IDs 295–303 for square area change, center-out reading, Gray code, locker remainders, painted cube edges, agreement with a distracting noun, team dealing, missing letter totals and charge gates. Stable IDs grow from 295 to 304, selectable families from 279 to 288 and each category from 31 to 32. All Inscryption variants still count once. Thirty banks grow from 48 to 50 pairs each (1,440 to 1,500). Classification grows from 48 × 48 to 50 × 50 including dog and cat breeds. US states and state capitals now reach their natural limit. Other shared pools grow from 69 to 71 five-letter words, 152 to 154 general words and clues, 58 to 60 contextual words and instruments each, 52 to 54 each for visual symbols, people, objects, memory symbols and colors. Route maximum rises from 84 to 90. InscryptionSliderBoard practice options grow from 34 to 36. Declarations grow from 90 to 92 and certainty invitations from 20 to 28. Source checks cover literal diversity and arithmetic. Exhaustive semantic uniqueness and runtime sampling remain unverified.

FocusCompanion.cs adds Glacier ink and Blackberry silk across eight subdivisions each. Authored palettes increase from 1,664 to 1,680, families from 1,282 to 1,284 and appearances from 10,256 to 10,272. Seven historical companions were specified individually for each of Sandstone, Marigold morning, Cinnamon milk, Lemon chiffon, Copper enamel, Toasted almond, Papaya frost, Coral clay, Golden vellum, Pumpkin latte, Amber ceramics and Biscuit parchment. Names, original seeds and fonts stay in place. Reviewed companions increase from 1,256 to 1,340 with 7,252 remaining. Earlier formula review is separate. The minimum calculated text or accent contrast on three surfaces across 100 additions is 5.40 to 1.

## Source review · 013, 076 and 077

MainWindow.Research.cs and MainWindow.SourceReview.cs extend the retained task resource table. ResearchNote.cs adds optional SourceFields with empty legacy defaults. Browser MLA drafting remains available. Group sources gain five draft styles instead of a manual citation alone, an explicit review step for missing metadata, numeric IEEE ordering and an exact export preview. Dates are never inferred. The custom parser inserts field values once and rejects unknown tokens. Missing APA publication dates use n.d. Review output against the applicable style guide.

The old identity deduplication in exports did not support cross-group comparisons. Similarity now detects exact HTTP(S) targets and matching normalized titles or a shared complete title prefix at least twelve characters long. Reviewers can only fill blank descriptive fields. The target and donor are checked again before writing. Existing keys, version-specific labels, approval boundaries and notebook links remain independent. No automatic tab deletion, lookup or navigation. Version labels remain available even when no URL can be drafted. Hashing reads an explicitly selected file asynchronously, rejects nonlocal drives, offline placeholders and file reparse points, and stores no file path. Confirm provider-managed paths and cancellation on Windows.

The owner Release log on the previous queue revision reported seven CS0165 errors and seven CS8602 warnings. A button initializer captured Change, which could call Refresh and Describe before the compiler could establish that every button had been assigned. WorkspacePicker.ActionButton now creates controls without invoking or capturing the callback. MainWindow.ReadingQueue.cs and MainWindow.Research.cs assign every control before attaching refresh-capable handlers. No warning suppression. The earlier build failed. Rebuild evidence is pending.

### UX-EXCERPT-001 · independent report controls

Shared reports previously supported direct copies that could include private information and unrelated lines. WorkspaceDialog.PrepareExcerpt and ReportExcerpt.Render provide these independent options. Only an explicit copy changes the clipboard.

1. Bound a report to an inclusive line range for a focused handoff.
2. Start from complete lines touched by the current selection.
3. Filter by a literal phrase without regular expression syntax.
4. Add neighboring context without duplicating overlapping spans.
5. Omit unwanted lines even inside matching context.
6. Distinguish case-sensitive identifiers during filtering.
7. Mask multiple literal values without changing the original.
8. Suppress blank rows in sparse logs.
9. Keep only the first occurrence of repeated visible lines.
10. Remove trailing whitespace from copied excerpts.
11. Preserve source line numbers for follow-up.
12. Reverse line order to inspect the newest entries first.
13. Format a Markdown block quotation.
14. Preserve indentation in a Markdown code block.
15. Inspect retained line and character counts before sharing.
16. Check the exact output in a read-only preview.
17. Prevent stale copies by invalidating the preview after any input change.

### Current content totals

FocusExitPrompts.cs adds IDs 304–312 for sum and gap, growing echo, sevenfold decoding, a missing label, shared cell edges, count versus mass, perfect shuffle, sorted indices and token reduction. Stable generators increase from 304 to 313, selectable families from 288 to 297 and each category from 32 to 33. Inscryption remains one family. All 30 curated banks increase from 50 to 52 pairs (1,500 to 1,560). Classification grows from 2,500 to 2,700 labels. The 50 states and capitals are complete sets. The other 48 banks reach 52 and two new 52-item banks cover standard playing cards and white piano keys. General words and clues rise from 154 to 156, five-letter words from 71 to 73, visual symbols, people, objects, memory symbols and colors each from 54 to 56, instrument and context banks each from 60 to 62. Practice tiles in InscryptionSliderBoard.cs increase from 36 to 38. Route maximum increases from 90 to 96, reflective statements from 92 to 94 and certainty invitations from 28 to 36. Typing remains last. Literal diversity and source arithmetic do not establish exhaustive semantic uniqueness or Windows sampling.

FocusCompanion.cs adds Caspian reed and Burnished fig, eight individually authored appearances each. Authored palettes rise from 1,680 to 1,696, families from 1,284 to 1,286 and total appearances from 10,272 to 10,288. The historical review adds 224 individually specified companions (seven per seed), raising reviewed companions from 1,340 to 1,564 and reducing remaining legacy work from 7,252 to 7,028. Earlier formula-derived work remains separate. The six color roles were selected from hand-authored swatches for each companion. The minimum calculated contrast for text and accent against three surfaces across 240 changes was 4.59 to 1. Original seeds, fonts and saved aliases are retained.

Historical families in this review include Honeyed folio, Lavender letter, Rosewater, Lilac porcelain, Blush linen, Orchid daylight, Dusty mauve, Periwinkle silk, Cherry blossom, Wisteria silk, Raspberry meringue, Amethyst dust, Peony petal, Violet porcelain, Mulberry cream, Pink quartzite, Hyacinth daylight, Heather glass, Lilac ink, Rosewater ink, Ivory manuscript, Oxford reading room, Botanical journal, Blue ink notebook, Sepia archive, Dawn library, Mathematics paper, Field notes, Letterpress, Architect's tracing paper, Marginalia, Surveyor's atlas.

## Research in existing Groups · 011 and 071

Groups already opened resources. WebsiteCitation already provided website snippets. Neither stored reviewed fields on group resources. MainWindow.WriterTools.cs now opens MainWindow.Research.cs from Groups. Its read-only table and private editor use one task-local group-research-v1 dictionary through FocusCompanion.cs. ResearchNote.cs hashes descriptor identity and projects reviewed bibliography entries. No duplicate library or crawl. Closing a tab does not delete its data. Blank and transient tabs cannot identify stable sources. Task and resource checks, latest-note comparison, backup and temporary replacement guard writes. The backup is local plaintext. Review is a manual decision. No quotation extraction or citation style validation is claimed.

### Independent UX work for this cluster

Source evidence for 1–12 is the card menu and CompareTheme in WorkspacePalettePicker.cs. Entries 13–18 are in ShowAmbientMixer in MainWindow.WriterTools.cs. These interactions are independent of research, theme creation and puzzles. Windows observations remain pending in TESTING.md.

1. Compare a card against the current draft before changing it.
2. Pin a reference across gallery pages and filters to compare distant cards.
3. Compare the same private text on both sides without saving the sample.
4. Inspect page, toolbar and selection surfaces together to spot readability differences.
5. Switch among five font roles to assess prose and code separately.
6. Change sample size independently of workspace zoom.
7. See when a requested font needs local fallback.
8. Inspect the numeric change in minimum contrast to assess trade-offs.
9. Hide unchanged color and type roles to isolate differences.
10. Swap sides to reverse the comparison direction.
11. Copy the comparison without exposing the sample text.
12. Preview either side directly without finding its gallery page again.
13. Inspect effective channel gain and the reason a channel is silent.
14. Halve the master level in one action for a sudden interruption.
15. Clear all solos to bring back other channels together.
16. Restore opening fader positions while keeping current playback choices.
17. Copy mixer settings for reuse without disclosing track paths.
18. Distinguish repeated mute and solo controls by channel in accessibility tools.

### Per-commit catalogue and review

IDs 232–240 add partial packs, reversed prefix transfer, six-column coordinates, reading overlap, fold partners, analysis agreement, clockwise deal, missing pair equations and slippery ascent. Stable generator IDs increase from 232 to 241. Selectable families grow 216 to 225, exactly 24 to 25 per category, with one slider family.

All 29 curated banks grow 34 to 36 distinct pairs each (986 to 1,044). Five-letter words grow 55 to 57. Visual symbols, assignment people and objects, memory labels and colors each grow 38 to 40. Contextual and instrument pairs each grow 44 to 46. Broad definitions grow 138 to 140. Classification grows 34 × 34 to 36 × 36. Practice attackers grow 20 to 22, reflections 62 to 64 and maximum route length 46 to 50.

Damson and flax and Tidal spruce each add eight individually specified appearances. Authored presets grow 1,552 to 1,568 and families 1,268 to 1,270. Researcher S07 through S18 retain original seeds and each gain seven individually reviewed companions. The historical review count grows 668 to 752 with 7,840 remaining. Earlier formula-derived authored debt remains separate. Source inspection covered 600 foreground and surface pairs across 100 new or revised palettes. Minimum calculated ratio was 5.1674 to 1. Tests/Program.cs adds model and storage cases and updates pool expectations. No builds, runtime execution or CI.

## Corrective compiler repair and independent catalogue work

The owner supplied a Release build log with seven C# errors and four nullable warnings on the research checkpoint. ExecutablePickerWindow, MainWindow.NotebookTemplates and MainWindow.Research now initialize captured controls before creating dependent callbacks and guard the transient nullable references. FocusExitPrompts uses distinct local identifiers in the affected cases without changing question or answer semantics. No warnings are suppressed. The fixes are source-inspected, not compiler-certified. No changes to roadmap acceptance criteria or native recovery were made.

### Independent UX/UI/GUI/GUX ledger

The following catalogue discovery changes are independent of the compiler repair, theme and puzzle taxes. ApplicationCatalog.cs provides static matching and copy-table contracts; ApplicationCatalogWindow.cs exposes them without probing installations or launching programs.

1. Match an exact friendly application name rather than all words.
2. Match an exact executable filename, including extension.
3. Match an executable prefix for incomplete filename recall.
4. See entry counts on category filter choices before selecting them.
5. Sort application names in reverse alphabetical order.
6. Sort executable filenames in reverse alphabetical order.
7. Sort first by category, then by application name.
8. Narrow to the currently selected application's category without retyping it.
9. Clear just the category while retaining the search and sort.
10. Convert the selected executable into an exact filename query.
11. Move to the previous or next result from the catalogue tools menu.
12. Maintain a temporary shortlist across search and sort changes.
13. Show only shortlisted entries without deleting the other catalogue choices.
14. Copy the entire shortlist as a table even if some entries are filtered out.
15. Explicitly clear the shortlist without changing the underlying catalogue.
16. Copy all visible executable filenames as a deduplicated newline list.
17. Copy the visible application/category/filename table in current display order.
18. Copy the selected category alone.
19. See selected result ordinal, category, filename and shortlist membership together.
20. Restore a previously selected application when a temporary filter is cleared.
21. Use Ctrl+F to focus and select search text and Ctrl+L to return to results.
22. Scroll the filter band separately on a small window to leave room for results.

All actions are session-local to the catalogue dialog, and cancellation remains nonmutating. The new shortlist is not a new launch path, task history or persistent resource library. Native WPF menu, keyboard, high-contrast, and small-window behavior remain owner-run checks.

### Per-commit catalogue and review

IDs 241–249 add discount/fee calculation, center insertion, XOR decoding, false-statement identification, diagonal crossing, possessive punctuation, alternating suit deal, masked-position elimination and domino train matching. Selectable families grow 225 to 234 (25 to 26 per category); stable IDs 241 to 250. All 29 curated banks grow 36 to 38 distinct pairs (1,044 to 1,102); shared five-letter words 57 to 59; symbols, people, objects, memory labels and colors 40 to 42; contextual and instrument pools 46 to 48 each; broad definitions 140 to 142; classification 36 × 36 to 38 × 38; practice attackers 22 to 24; ordinary reflections 64 to 66; maximum route length 50 to 54. The quoted-title regression checks now verify the exact quoted task identity and action rather than requiring a particular introductory phrase, preserving the existing reflective wording. Existing questions and IDs are preserved, and skip/hint/solution and independent emergency recovery remain unchanged.

Paprika ash and Kingfisher glass add sixteen independently specified appearances. Harbor parchment, Heather coal, Glacier vellum, Mulberry brass, Blue hour ink, Copper grove, Researcher S19, Researcher Mega Project, Researcher Appendices, Porcelain, Silver studio and Linen graphite each receive seven individually specified missing companions (84 replacements), retaining original typography and authored seeds. Authored presets 1,568 to 1,584, family count 1,270 to 1,272, reviewed historical companions 752 to 836; 7,756 remaining generated compatibility companions. All 600 independently calculated foreground/surface comparisons pass; minimum 4.6116:1. No new formula-generated designs count toward this tax. The separate historical formula-derived authored review remains outstanding.

Source checks cover the repair diff, distinct new content, family counts, palette luminance and contrasts, documentation and tests. No restore, compile, C# test execution, CI or Windows verification was performed. Existing acceptance claims remain pending owner verification.


## XML documentation repair and dictionary draft tools

Owner-provided Windows Release log from 15 December 2026, 22:18:44 local, reports success for the preceding corrective source (published c341080), 0 errors, 28 warnings in two WPF compilation stages, and 29.792 seconds. Fourteen distinct diagnostics remain: one CS1591, twelve CS1573 and one CS1572. The new revision corrects those contracts in App.xaml.cs, ApplicationCatalog.cs, FocusCompanion.cs, FocusProgressWindow.cs, MainWindow.xaml.cs, NotebookMarkdown.cs, WorkspaceDialog.cs, WorkspacePalettePicker.cs and WorkspaceTabManager.cs. The original erroneous ConfirmExitPrompt parameter documentation is moved from the field to the method; the field receives its own summary. The SaveTaskCheckpoint return contract is documented as well. No executable code is changed by the documentation repair itself; no suppression or warning-level adjustment is introduced. The owner log qualifies only the preceding build; the new source still requires a build and runtime tests.

### Independent UX/UI/GUI/GUX ledger

The following dictionary editor improvements are independent of XML documentation, theme and puzzle work. MainWindow.NotebookDictionary.cs uses the pure NotebookDictionary draft inspection and search helpers without changing manuscript source or saved words until Save.

1. Match case when searching exact vocabulary or substrings.
2. Match the entire trimmed line when a substring would be ambiguous.
3. See the number of matching draft lines before navigating.
4. Search backwards with wrap, retaining substring selection for ordinary find.
5. Navigate directly to the next invalid line.
6. Navigate directly to the next duplicate normalized word.
7. See the duplicate-line count, distinct from invalid and unique word counts.
8. See the current draft line and selected character count.
9. Select the complete current line with one action.
10. Remove the current draft line with native undo available.
11. Remove duplicate word lines only, after confirmation, preserving original comments, invalid entries and the order of all other lines.
12. Copy only matching lines, in draft order.
13. Inspect the exact proposed additions compared with saved words.
14. Inspect the exact proposed removals separately.
15. Sort valid draft vocabulary in descending alphabetic order.
16. Clear the draft only after explicit confirmation, with undo or cancellation available.
17. Review new clipboard words and the rejected-line count before explicitly appending them; existing draft lines remain unchanged.
18. Use Ctrl+F to select the search box and F3/Shift+F3 for forward/backward search.
19. Expose the draft name and live search, summary and feedback text to accessibility tools.

The dialog remains local and draft-only. The clipboard is read only on an explicitly requested action. Clipboard imports reject invalid draft state rather than dropping data; accepted vocabulary still uses existing normalization and persistence. Tests/Program.cs covers line identities, normalization, case-sensitive whole-line and substring selection rules, and empty query behavior. Windows dialog layout, screen-reader announcements, native undo, clipboard behavior and actual regression execution remain owner-run checks.

### Per-commit catalogue and review

IDs 250–258 add weighted remainder allocation, removal of every occurrence of a letter, affine modular decoding, a constrained pair sum, rectangle overlap, collective agreement in American English, ordered rank-product pairs, distinct-letter intersection and Connect Four landing cells. Selectable families 234 to 243 (26 to 27 per category), stable IDs 250 to 259, one slider family. All 29 curated banks 38 to 40 pairs (1,102 to 1,160); shared five-letter words 59 to 61; symbols, people, objects, memory labels and colors 42 to 44 each; contextual and instrument pairs 48 to 50 each; broad definitions 142 to 144; classification 38 × 38 to 40 × 40; practice attackers 24 to 26; ordinary reflective prompts 66 to 68; maximum route length 54 to 60. Classification corrects the inherited ambiguous bolero garment/dance entry: retain the dance form and use haori for the garment. No fixed semantic domains or existing stable family identities are changed. New puzzles remain optional and independent of exit verification and emergency recovery.

Persimmon linen and Moraine ink add eight separately specified appearances each (1,584 to 1,600 authored presets, 1,272 to 1,274 families). Alabaster, Frosted glass, Newsprint, Quartz, Chalkboard daylight, Cotton canvas, Titanium daylight, Pumice, Milk glass, Fogbound, Pencil sketch and Moonstone daylight each gain seven individually specified missing companions while preserving the original seed, typography and historical color aliases. Historical review increases 836 to 920, leaving 7,672 generated compatibility companions. The independent contrast calculation validates 600 foreground/surface pairs across all 100 new or revised palettes, with minimum 4.5156:1 and the expected eight appearance subdivisions. Historical formula-derived authored debt remains separate.

Validation is source-only: exact curated-bank and classification data checks, independent puzzle calculations, explicit palette contrast and appearance checks, XML documentation inspection, JSON/XAML/project parsing, Git whitespace and source-tree integrity. New regression assertions are provided, not executed. No restore, compilation, CI or Windows runtime tests were run for this revision.


## Task-home navigation, all-task overview and requirements consolidation

Primary scope: five existing task-home workflows are presented as separate pages, with a focused Overview by default; existing resource, goal, notebook and session controls are retained. Secondary footer actions move into Tools & actions at all widths. All tasks reads live counters or a read-only projection of saved task counters and deadline/extra-objective plans. No manuscript cache clearing, speculative estimates or implicit task confirmation. Proposal 024 is partial; its entered estimates remain outstanding. AGENTS.md is reorganized into current operational rules, mandatory domain rules and historical checkpoint record; the original rule paragraphs are preserved verbatim. Owner-authorized branch updates must be expected-head fast-forwards and interrupted workers must reconcile before continuing.

Independent executable-picker UX ledger (separate from the primary task-home work; source implementation, Windows verification pending):

1. Optional case-sensitive result matching.
2. Containing-folder-only path query.
3. Filename-only path query (distinct from the full path).
4. Discovery-source filtering, including dual-source matches.
5. Descending alphabetical path sort.
6. Containing-folder sort.
7. Longest-path-first sort for identifying long installations.
8. Copy all currently visible paths explicitly.
9. Copy unique visible containing folders explicitly.
10. Forget selected result without deleting the executable.
11. Confirm and forget filtered-out results without touching disk.
12. Explicit selected-file availability check without compatibility claims.
13. Deselect result without clearing the query.
14. Explicitly search the selected result's containing folder.
15. Repeat the last explicitly selected folder search.
16. Reopen folder picker at the last chosen directory, without persisting it.
17. Browse executable from the selected result's directory.
18. Selected result provenance and ordinal/count feedback.
19. Keep result filters and secondary actions in separate disclosure sections.

Tax checkpoint: nine optional families, IDs 259–267, 268 stable generator IDs, 252 selectable families, 28 per category. Interquartile range, alphabetical run length, indexed permutation decoding, exception override, joined rectangle perimeter, compound adjective hyphenation, ordered red-black draw, vowel and terminal clue, unblocked ship placements. Existing route length 3–60 → 3–66. Curated 29 × 40 → 29 × 42 = 1,218 unique question/answer pairs; shared five-letter words 61→63, visual/assignment/memory/color pools 44→46, contextual and instrument pools 50→52, broad definitions 144→146, classification 40 × 40→42 × 42 (1,764 unique entries), practice attackers 26→28, reflective prompts 68→70. Existing IDs and literal entries retained; source assertions updated.

Theme tax: Saffron frost and Obsidian orchid, 16 individual authored appearances, 1,616 authored total, 1,276 families / 10,208 total appearances. Twelve historical families completed: Oat silk, Rice paper, Porcelain desk, Chalk and linen, Cerulean coast, Arctic morning, Rainwashed slate, Bluebell paper, Tidal pool, Aquamarine atlas, Cornflower cloud, Icelandic mist. 84 individual replacements, 1,004 cumulative reviewed companions, 7,588 outstanding. Formula-derived authored debt remains separate. All 600 new contrast comparisons met 4.5:1 (minimum 4.504189); appearance boundaries and uniqueness checked. Source inspection, independent calculations and XML/JSON checks only. Owner-run Windows compilation, regressions and runtime qualification are outstanding.

## Owner-directed reflective exit sequence and independent all-task review

Active-task ordinary exit and End session now require the following explicit stages: review unfinished recorded responsibilities, visit the Inscryption cabinet (solve, reveal, skip, or choose a different optional puzzle), confirm 1000%, confirm 10000%, type the declaration last, then perform the original requested action. The percentages are playful labels, not measured certainty. Real alternatives are available during reflection and both certainty screens: continue the task, take or keep a break, start a short sprint when no sprint is running, or explicitly resume an existing paused sprint. Cancel and independent emergency recovery remain available; no puzzle solution, timer, note, goal or completed work is an exit condition. No-task and emergency paths retain independent typed statements. Current bank of 92 declarations and 28 contextual invitations. Cabinet source tools are disclosed on demand. The owner revision puts typing last and keeps all five stages.

Independent all-task UX ledger (not part of exit changes):

1. Due-today filter.
2. Filter out unreadable task records.
3. Filter by goal availability and completion.
4. Filter by checklist availability and completion.
5. Filter by next-action availability.
6. Filter for additional objectives.
7. Opt into expanded search of deadline, state and extra-objective labels.
8. Sort by task name in either direction.
9. Sort by numerical goal ratio rather than display text.
10. Sort by remaining unchecked steps.
11. Prioritize read problems in sort order.
12. Sort checklist column by numeric ratio.
13. Copy selected task summary on request.
14. Copy visible task names in displayed order.
15. Copy only visible deadlines on request.
16. Clear selected row without clearing filters.
17. Reset search and filters explicitly.
18. Locate the active task within current filters.
19. Keyboard Ctrl+F and F5 search/refresh.
20. Disclose detailed filters, selected-task details and copy actions separately to reduce crowding.

At that earlier checkpoint proposal 024 was partial; entered time estimates were still outstanding and are completed in the workload pass above. Read-only storage and explicit task confirmation were preserved. That pass's independent acceptance entries await Windows evidence.

Puzzle tax: nine new optional families IDs 268–276 (277 stable IDs; 261 selectable; 29 per category). Compound ratio sharing, repeated bigram count, rotating key transposition, schedule intersection, diagonal boundary travel, negative-prefix transformation, rank-sum replacement, repeated-letter structure, and forced nonogram overlap. All 29 existing curated banks 42→44; new negative-prefix bank starts at 44, giving 30 × 44 = 1,320 distinct pairs within their respective banks. Shared five-letter words 63→65; visual/assignment/memory/color pools 46→48; contextual and instrument pairs 52→54; broad definitions 146→148; classification 42 × 42→44 × 44 (1,936 unique entries); practice attackers 28→30; maximum route length 66→72. All original stable IDs and literal pairs retained; no fixed semantic domains inflated.

Theme tax: Cabinet brass and Lunar malachite add 16 separately authored appearances (1,632 authored; 1,278 families / 10,224 appearances). Twelve historical families completed: Glacial sapphire, Pacific foam, Hydrangea sky, Steel blue print, Polar lagoon, Iris morning, Sea salt, Electric denim, Harbor daylight, Winter estuary, Glacial stationery, Sage conservatory. 84 individually reviewed replacements, 1,088 cumulative, 7,504 generated companions outstanding. Existing seeds, typography, saved aliases and phase boundaries preserved; formula-derived debt remains separate. Independent validation of 600 contrast pairs meets 4.5:1, minimum 4.504999. Source-level checks and owner-run regression assertions only; no build, CI or Windows runtime execution.


## Morning presentation and running-window review

Primary scope: reduce application-pane chrome and restore a useful result viewport in the running-window selector. Default-collapse Application controls, group executable identity, secondary windows and recovery/diagnostics; expose launch, selection, cancel-wait and applicable release actions directly. Truncate the status line with its complete tooltip and retain diagnostic details. Avoid simultaneous direct realignment actions when the placeholder is visible. Larger picker default with bounded scrolling disclosures and a pinned confirmation band; existing refresh/filter/selection/clipboard routes retained. Preserve exact process/start-time/HWND identity and all native, preview, virtual and desktop compatibility rules. The reported 1912×590 versus 1912×600 Spotify refusal may benefit from the extra space; actual minimum-size behavior is not verified and geometry acceptance rules are unchanged.

Independent notification-review UX ledger (not part of the primary application and picker changes):

1. Search a chosen field rather than all fields (sender, title, body).
2. Case-sensitive matching option.
3. Contiguous phrase matching instead of separate terms.
4. Filter empty messages as well as the existing with-body mode.
5. Exclude the selected sender while retaining other results.
6. Match the selected title exactly.
7. Filter by the selected entry's workspace/Windows source type.
8. Local-day and rolling-time filters (today, last hour, last 24 hours).
9. Jump directly to the selected entry's local calendar day.
10. Sort by title rather than sender.
11. Sort by message length to review longer notices first.
12. Prioritize Windows snapshot entries in sort order.
13. Deselect without changing filters.
14. Traverse previous/next visible messages from the same sender.
15. Explicit visible ISO timestamp copy.
16. Explicit sender-frequency summary copy.
17. Explicit tab-separated visible data copy with flattened line breaks and formula-like cells retained as text.
18. Reset advanced filters separately from the primary query and sort.

All secondary actions are disclosed in menus. Projection changes do not alter unread state, dismiss OS entries or persist notification contents. Relevant paths: MainWindow.Notifications.cs, MainWindow.xaml, WorkspaceNotificationInbox.cs; owner-run regression assertions in Tests/Program.cs. Windows, accessibility and narrow-layout checks remain pending.

Puzzle tax: nine optional families IDs 277–285, 286 stable IDs, 270 selectable families, 30 per category. Successive percentage growth, interleaved vowel positions, alphabet complement and reversal, strict ordering ranks, grid diagonal steps, combining-element base extraction, circular rank distance, reverse blank-pair clue and Reversi two-direction capture. Existing maximum route length 72→78. All 30 curated banks 44→46 (1,380 distinct pairs within their respective banks), five-letter words 65→67, visual/assignment/memory/color pools 48→50, contextual/instrument pairs 54→56, broad definitions 148→150, classification 44×44→46×46 (2,116 distinct literal members; adds US states and state capitals), practice attackers 30→32; reflective prompts 86→88. Existing stable IDs and curated pairs retained. Historical semantic aliases in pre-existing classification content remain a review item, separate from literal uniqueness.

Theme tax: Blue hour glass and Apricot inkstone, 16 separately authored appearances, 1,648 authored / 1,280 families / 10,240 total. Twelve historical nature families completed: Fern folio, Olive grove, Pear orchard, Eucalyptus, Meadow dew, Bamboo leaf, Jade porcelain, Mint courtyard, Moss stone, Pistachio linen, Clover paper and Tea garden. 84 individual companions replaced, 1,172 cumulative, 7,420 outstanding; formula-authored debt separate. Preserve seeds, typography and saved aliases. All 600 contrast comparisons meet 4.5:1 (minimum 4.52401698), phases and uniqueness checked against literal baseline. Source-level validation only, no build, CI or Windows runtime claimed.

## Research capture pass · 012 and 072

The existing MLA page citation did not preserve an excerpt. Browser.Quotation.cs reuses navigation and session guards. ResearchNote.Quotation separates escaped lines from attribution. MainWindow.Research.cs extends the existing optional resource metadata instead of creating a second library. Older records default to an empty locator. Manual input avoids false page numbers. No automatic capture or clipboard write. The web document supplies its own title and selection. CSS occlusion, dynamic pages and editor synchronization still require Windows review.

### UX-REPORT-001 · independent report improvements

Long diagnostic reports previously required manual scanning or copying the whole snapshot. WorkspaceDialog.ShowReport now supports the following actions independently of research capture. View preferences last for the open report only.

1. Find text with Ctrl+F without exporting a report.
2. Match case to distinguish identifiers.
3. Match whole words to exclude substrings.
4. Cycle forward with F3 and wrap at the end.
5. Return to earlier results with Shift+F3.
6. Read match position and result total to judge coverage.
7. Jump to a one-based physical line with range feedback.
8. Copy one line without dragging.
9. Copy matching lines once per source line in source order.
10. Copy a selection via a visible action.
11. Reuse a selection as the search term.
12. Turn wrapping off for horizontal inspection.
13. Choose monospace to align columns.
14. Scale report text from 100% to 200% in four steps.
15. Read line and character totals to estimate report size.
16. Check the current logical line across soft wraps.
17. Check selection length before copying.
18. Retain the highlight while navigating controls.
19. Reset filters and return to the start.

### Puzzle and theme changes

FocusExitPrompts.cs adds IDs 286–294 for weighted checksum, end weave, paired base six, seats between guests, border tiles, article before a spoken letter, cut deck tracking, offset word and recharge jumps. Stable IDs grow from 286 to 295, selectable families from 270 to 279 and each of nine categories from 30 to 31. Inscryption remains one family. The 30 curated banks grow from 46 to 48 each (1,380 to 1,440). Repeated punctuation variants get distinct clues, including cannonball and ball bearing for the duplicated ball prompt. Five-letter words grow from 67 to 69, general words and clues from 150 to 152, symbols, people, objects, memory symbols and colors from 50 to 52 each, context and instrument pairs from 56 to 58 each. Classification grows from 46 × 46 to 48 × 48 with minerals and dinosaur genera. Slider attackers grow from 32 to 34, reflection templates from 88 to 90 and the procedural route maximum from 78 to 84. These are source counts. Semantic uniqueness across every generated question remains unverified.

FocusCompanion.cs adds eight appearances each for Lupine porcelain and Juniper ember. Authored palettes grow from 1,648 to 1,664, families from 1,280 to 1,282 and appearances from 10,240 to 10,256. Seven companions apiece were individually specified for Cypress daylight, Citrus leaf, Birch morning, Watercress, Orchard vellum, Willow paper, Honey parchment, Apricot cream, Terracotta plaster, Vanilla custard, Caramel paper and Peach sorbet. Reviewed companions rise from 1,172 to 1,256. The legacy queue drops from 7,420 to 7,336. Earlier formula review remains separate. Text and accent against background, toolbar and selection had a minimum calculated contrast of 4.98 to 1 across the 100 changed palettes. Windows rendering remains pending.

## Owner-directed doubled-tax continuation · Unicode checkpoint

Parent: 2cf07c913c052042d929e2043d73f79a380eb1a0. This independent source update settles the source obligations of the earlier owner-requested Unicode handoff using the doubled amounts requested by the owner. It preserves the interrupted popup worker's lock and artifacts; that worker must reconcile the actual remote head before publishing. It neither changes the picker layout nor claims its Unicode integration is complete. The preparation utility is now a standalone C# .NET 10 project under Tools/UnicodePreparation, with pinned Git blob verification, strict UTF-8, exact Unicode scalar sequences and a manifest. Remove the obsolete Python file; the main application's existing Tools exclusion keeps the utility out of WPF compilation. The owner-directed C# requirement is recorded in AGENTS.md.

### UX-TAX-DOUBLE-001 · independent source changes

All tasks (MainWindow.TaskOverview.cs):
1. Recover an available next action from a partial saved snapshot and align the action filter with that availability.
2. Filter tomorrow's deadlines.
3. Filter deadlines in the current month.
4. Filter out the active task.
5. Reset user-selected column sorting as part of filter reset.
6. Review a selected task with Enter, without starting it.
7. Copy just the selected next action.
8. Copy the selected unchecked checklist.
9. Inspect the complete selected read-error text.
10. Copy the complete selected task details.
11. Distinguish an empty configuration from a filter with no matches.

Notebook page finder and recently closed websites (MainWindow.WorkspaceFinders.cs):
12. Sort a completed page-result snapshot by title or source match count, without a new source scan.
13. Review full selected page source without navigating.
14. Copy the displayed page titles.
15. Copy the displayed per-page source match counts.
16. Restrict closed-site search to names or hosts.
17. Sort closed websites by host.
18. Copy visible closed-site addresses.
19. Copy the selected website host.

Date planning (MainWindow.DateRange.cs):
20. Report minimum daily capacity for the available days.
21. Identify exclusions that are outside the selected range.
22. Report first and last available dates.
23. Set the start to today and keep the end valid.
24. Set the end to year end.
25. Choose weekday, weekend or all-day presets in one action.
26. Append the parent calendar's selected date to the scratch exclusions.
27. Clear scratch exclusions.

Reading queue (MainWindow.ReadingQueue.cs):
28. Search forward/backward within a group by name/target without filtering or mutating order.
29. Display group totals by reading stage.
30. Copy the selected resource's target.
31. Copy the full group queue summary.
32. Navigate directly to the first Next or Reading resource.
33. Resume a selected resource with Enter through the existing explicit action.

Menus and expanders retain progressive disclosure; the extra host-search shortcut is not counted as a separate feature. Existing task selection confirmation, notes, checkpoints, review status, exit stages and emergency recovery are untouched. Inspected the workspace settings and gallery source alongside these review surfaces; no additional settings changes required for this slice. Windows layout, accessibility and behavior remain owner-run checks (TESTING.md).

### Doubled catalogue obligations

- 18 genuinely distinct stable generator IDs 313–330 (two per each of nine existing categories): 313→331 stable IDs, 297→315 selectable families, 33→35 per category. Inscryption internal variants remain one family. Named families cover fraction addition, vowel positions, ternary decoding, weighted votes, blocked routes, comparative adverbs, median card rank, vowel signatures, misère takeaway, box volume, first occurrences, digit substitution, exact inventory, lattice points, pronoun agreement, rank parity, repeated-letter positions and heap traversal.
- All 30 curated banks 52→56 (1,560→1,680 pairs). The 26 literal banks were checked for distinct question/answer pairs; grammar, adjective, tense and negative-prefix pools each gained four entries. Five-letter words 73→77; visual/assignment/memory/color pools 56→60; contextual and instrument pairs 62→66; broad definitions 156→160. Classification 52→56 groups and 2,700→3,116 literal entries (48 old expandable domains gain four each, four new 56-entry domains); complete US states/capitals and card/piano domains keep their exact 50/52 sizes. No new literal cross-category duplicates; inherited semantic aliases remain separate review debt. Practice cards 38→42, using four already-supported local utility cards without expanding the vanilla allowlist. Exit templates 94→98. Route domain maximum 96→108. Seeded test source updated; no C# suite executed.
- Four new eight-appearance families: Raven inkwell, Porcelain koi, Crocus glass and Cedar terrarium (32 distinct manually specified palettes). 24 historical families completed: Blue hour granite, Glacier linen, Moss at dusk, Eucalyptus shadow, Olive twilight, Sage stone, Seafoam slate, Lichen vellum, Juniper fog, Pale olive stone, Ivy ash, Misted willow, Fernstone dusk, Soft moss linen, Copper dusk, Ember ash, Spiced cocoa, Caramel stone, Dusty peach, Muted goldenrod, Russet smoke, Amber sandstone, Chestnut haze and Faded ochre. 168 distinct individually specified companions; preserve seed/typography and generated aliases.
- 1,696→1,728 authored palettes; 1,286→1,290 families; 10,288→10,320 total appearances, with 1,290 in each of eight fixed subphases. Historical replacements 1,564→1,732, leaving 6,860 of 8,592. All 1,200 changed-palette text/accent versus surface comparisons pass 4.5:1; minimum 4.50280753. Independent reconstruction of the complete C# colour algorithm from source found no invalid/duplicate generated or reviewed keys, no changed historical generated keys and exact phase equality. Formula-authored design review remains separate.
- Static Unicode source inventory: 12,498 unique entries, including 3,963 qualified emoji, nine components, 8,418 symbol/punctuation scalars and 108 curated kaomoji. The C# utility is prepared, not executed; no vendored resource or picker integration claimed here.
- Evidence boundary: static source inspections and independent data calculations only. No restore, compilation, C# tests, package or CI. Windows verification, runtime sampling, accessibility, semantic question review and final picker integration remain pending. README living counts and misplaced feature sections, user guide, testing matrix and instructions updated.
