# Feature roadmap status

The criterion ledger in [ROADMAP_ACCEPTANCE.json](ROADMAP_ACCEPTANCE.json) and [continuation rules](ROADMAP_WORKFLOW.md) govern completion. This table describes source implementation only. IDs refer to the original proposal numbering, not commit numbers. This ledger covers the Batch A and the first Groups cluster in Batch B; the remaining roadmap proposals have not been individually assessed here and are not marked completed. Owner-run compilation, seeded regression execution and Windows interaction are pending for the entries below.

| ID | Proposal | Source status | Evidence and boundaries |
| --- | --- | --- | --- |
| 006 | Per-page writing targets | Awaiting Windows validation | Word/paragraph/section targets beside existing statistics; signed net session change; explicit reset; per-task and page persistence. No exit/progress gate. `MainWindow.NotebookWritingTargets.cs`, `NotebookWorkspace.cs`, `FocusLocalStore`. |
| 007 | Notebook templates | Awaiting Windows validation | Searchable built-in and task-local personal snapshots, exact Markdown preview and fresh page identity/title. Original pages and template source retained. `MainWindow.NotebookTemplates.cs`. First admitted in 69f2c4e. |
| 011 | Research metadata in Groups | Awaiting Windows validation | Existing retained resources, optional task notes, manual review, notebook ID and reviewed plain-text export. MainWindow.Research.cs and ResearchNote.cs. |
| 019 | Deadlines and agenda | Awaiting Windows validation | MainWindow.LocalClock.cs and MainWindow.StudyPlan.cs. Date-only, timed or unset, five filters and explicit task preview. |
| 021 | Multiple progress objectives | Awaiting Windows validation | StudyPlan.cs and MainWindow.StudyPlan.cs. Extra counters on three surfaces using separate versioned storage. Primary checkpoint unchanged. |
| 025 | Reusable checklist enhancements | Awaiting Windows validation | Existing saved description plus built-in templates, editable preview, duplicate review, merge/append and confirmed replace in the private draft. No implicit completion; merge/append preserve all existing steps and marks. `FocusProgressWindow.cs`, `FocusCompanion.ApplyChecklistTemplate`. |
| 030 | Reading comprehension journal | Awaiting Windows validation | Editable chapter/section and page-range fields plus summary, quote/source locator, questions, vocabulary, interpretation and next reading action. Exact ordinary Markdown, no inferred reading completion. MainWindow.ReadingLinks.cs associates pages with the primary slot or an additional objective by ID. Windows restart, split editing and missing-link checks remain pending. First admitted in 69f2c4e. |
| 035 | Resume ritual | Awaiting Windows validation | Opt-in footer in MainWindow.xaml and MainWindow.xaml.cs. Break-start action with checklist fallback, stable page ID, Continue and session dismissal. Only an explicit page click opens the notebook. Windows interaction pending. |
| 071 | Group metadata table | Awaiting Windows validation | Sortable projection over 011 records, with missing and unavailable states. Check keyboard sorting and identity on Windows. |

## Implementation approach

Use coherent slices and reuse existing task, notebook, calendar and progress models. Preserve accessibility, recovery, voluntary breaks and established preferences. Prefer optional work-support features that make returning and continuing easier over increasing friction to leave. Tax changes remain separately documented and do not count as roadmap proposals. Distinguish source-level checks from actual owner-run validation; update this ledger when the scope or status changes.
