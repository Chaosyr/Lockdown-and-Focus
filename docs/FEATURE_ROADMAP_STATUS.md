# Feature roadmap status

The criterion ledger in [ROADMAP_ACCEPTANCE.json](ROADMAP_ACCEPTANCE.json) and [continuation rules](ROADMAP_WORKFLOW.md) govern completion. This table describes source implementation only. IDs refer to the original proposal numbering, not commit numbers. This ledger covers the Batch A and the Groups, quotation, reading queue and source review clusters in Batch B and both writing reliability clusters in Batch C; the remaining roadmap proposals have not been individually assessed here and are not marked completed. Owner-run compilation, seeded regression execution and Windows interaction are pending for the entries below.

UX-DIALOG-001 and UX-LINES-001 are independent source changes awaiting Windows checks. See the [popup inventory](POPUP_AUDIT.md) and numbered report review in DEVELOPMENT.md. No proposal status or exclusion changed.

| ID | Proposal | Source status | Evidence and boundaries |
| --- | --- | --- | --- |
| 001 | Document minimap [P2] | Awaiting Windows validation | Optional session-only narrow map beside the primary page. Shows compact source rows, heading/bookmark/search-hit markers and a bounded viewport marker; click/drag, mouse wheel and keyboard Up/Down/Page Up/Page Down/Home/End/Enter navigate without editing source or selection. Long-document sampling keeps headings; no task-keyed data added. `NotebookLayoutMath.cs`, `MainWindow.NotebookEditing.cs`, `MainWindow.xaml`. |
| 002 | Distraction-free writing | Awaiting Windows validation | Existing editors, centred or wide, one-action sidebar return. Check split pages, resource and undo. |
| 003 | Revision comparison | Awaiting Windows validation | Same-page comparisons and confirmed restore preview. Check duplicate lines, recovery and stale snapshots. |
| 006 | Per-page writing targets | Awaiting Windows validation | Word/paragraph/section targets beside existing statistics; signed net session change; explicit reset; per-task and page persistence. No exit/progress gate. `MainWindow.NotebookWritingTargets.cs`, `NotebookWorkspace.cs`, `FocusLocalStore`. |
| 007 | Notebook templates | Awaiting Windows validation | Searchable built-in and task-local personal snapshots, exact Markdown preview and fresh page identity/title. Original pages and template source retained. Advanced picker controls add field/case/whole-word search, source/category filters, sorting, statistics, copy actions, wrap toggle and context actions. `MainWindow.NotebookTemplates.cs`, `NotebookWorkspace.cs`. First admitted in 69f2c4e. |
| 011 | Research metadata in Groups | Awaiting Windows validation | Existing retained resources, optional task notes, manual review, notebook ID and reviewed plain-text export. MainWindow.Research.cs and ResearchNote.cs. |
| 012 | Web quotation capture | Awaiting Windows validation | Browser.Quotation.cs and ResearchNote.cs. Explicit preview and guarded append. Check visibility, editing and restart. |
| 013 | Citation extensions | Awaiting Windows validation | SourceFields.Draft and MainWindow.SourceReview.cs. Verify all formats, review gates and bibliography order. |
| 019 | Deadlines and agenda | Awaiting Windows validation | MainWindow.LocalClock.cs and MainWindow.StudyPlan.cs. Date-only, timed or unset, five filters and explicit task preview. |
| 021 | Multiple progress objectives | Awaiting Windows validation | StudyPlan.cs and MainWindow.StudyPlan.cs. Extra counters on three surfaces using separate versioned storage. Primary checkpoint unchanged. |
| 024 | Workload overview [P1] | Awaiting Windows validation | All tasks and Agenda show remaining self-reported units, entered remaining-minute estimates, task/date/estimate filters and totals; measured elapsed time stays distinct. StudyPlan.cs, MainWindow.StudyPlan.cs, MainWindow.TaskOverview.cs, MainWindow.LocalClock.cs, FocusLocalStore. Explicit rename migration moves task-local data after preflight. |
| 025 | Reusable checklist enhancements | Awaiting Windows validation | Existing saved description plus built-in templates, editable preview, duplicate review, merge/append and confirmed replace in the private draft. No implicit completion; merge/append preserve all existing steps and marks. `FocusProgressWindow.cs`, `FocusCompanion.ApplyChecklistTemplate`. |
| 030 | Reading comprehension journal | Awaiting Windows validation | Editable chapter/section and page-range fields plus summary, quote/source locator, questions, vocabulary, interpretation and next reading action. Exact ordinary Markdown, no inferred reading completion. MainWindow.ReadingLinks.cs associates pages with the primary slot or an additional objective by ID. Windows restart, split editing and missing-link checks remain pending. First admitted in 69f2c4e. |
| 035 | Resume ritual | Awaiting Windows validation | Opt-in footer in MainWindow.xaml and MainWindow.xaml.cs. Break-start action with checklist fallback, stable page ID, Continue and session dismissal. Only an explicit page click opens the notebook. Windows interaction pending. |
| 048 | Notebook save feedback | Awaiting Windows validation | Dispatcher acknowledgment with session, generation, pages and parking text. Check failed writes and retry. |
| 065 | Document review checklist | Awaiting Windows validation | Local marker and parsed heading candidates. Check selection and stale rejection. |
| 068 | Editor navigation history | Awaiting Windows validation | Session trail for explicit jumps. Check split targets, stale pages, branching and viewport. |
| 071 | Group metadata table | Awaiting Windows validation | Sortable projection over 011 records, with missing and unavailable states. Check keyboard sorting and identity on Windows. |
| 072 | Source locators | Awaiting Windows validation | MainWindow.Research.cs and Browser.Quotation.cs. Entered positions with standalone copy. Check review, export and persistence. |
| 074 | Reading queue | Awaiting Windows validation | MainWindow.ReadingQueue.cs, ResearchNote.cs and FocusLocalStore.OrderReading. Verify manual order, persistence, explicit activation and recovery. |
| 076 | Duplicate-source review | Awaiting Windows validation | CompareSources and SourceFields.Fill. Verify cross-group comparison, explicit fill, stale rejection and retained versions. |
| 077 | Version labels | Awaiting Windows validation | SourceEditor and ResearchNote.Source. Verify local file consent, bytes, cancellation and legacy persistence. |
| 088 | Checkpoint integrity | Awaiting Windows validation | Independent read of the checkpoint and linked history. Verify malformed records and explicit export. |

UX-MANUSCRIPT-001 awaits Windows checks for the additional Writer family. UX-GLYPH-001 awaits Windows checks for the picker controls in DEVELOPMENT.md. Across 100 candidates, 23 await Windows, no proposal remains partial and 77 await assessment. None accepted, blocked, deferred or excluded. Independent features UX-RENAME-001 (task rename data migration), UX-HISTORY-001 (history advanced filters and keyboard review) and UX-TEMPLATES-001 (template picker advanced review controls) also await Windows validation.

UX-AGENDA-001 awaits independent Windows review. See the numbered calendar actions in DEVELOPMENT.md.

074 has a reported failed Release build. The control initialization correction needs owner rebuild evidence. UX-EXCERPT-001 awaits Windows checks. No accepted items or exclusions were added.

UX-RANGE-001 and the owner change making typed confirmation the final normal exit stage await Windows evidence.

Independent UX-REPORT-001 awaits Windows evidence for the numbered report controls in DEVELOPMENT.md. Proposal 024 awaits Windows validation; proposal 001 now also awaits Windows validation, with source-side minimap support for headings, bookmarks, search hits, viewport tracking, click/drag/wheel and keyboard navigation. No proposals excluded. The five owner commits through b016433 reorganized the instructions. Preserve the original baseline, current domain rules, history and workflow together. Only the review/native-titlebar-compatibility branch has owner authorization for guarded incremental publication with `[skip ci]`. No merges, CI or main updates.

## Implementation approach

Use coherent slices and reuse existing task, notebook, calendar and progress models. Preserve accessibility, recovery, voluntary breaks and established preferences. Prefer optional work-support features that make returning and continuing easier over increasing friction to leave. Tax changes remain separately documented and do not count as roadmap proposals. Distinguish source-level checks from actual owner-run validation; update this ledger when the scope or status changes.
