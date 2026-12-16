# Feature roadmap status

Source implementation ledger for the Writer's 100-proposal roadmap. IDs refer to the original proposal numbering, not commit numbers. This ledger covers the known Batch A group (Everyday Study); the remaining roadmap proposals have not been individually assessed here and are not marked completed. Owner-run compilation, seeded regression execution and Windows interaction are pending for the entries below.

| ID | Proposal | Source status | Evidence and boundaries |
| --- | --- | --- | --- |
| 006 | Per-page writing targets | Core implemented | Word/paragraph/section targets beside existing statistics; signed net session change; explicit reset; per-task and page persistence. No exit/progress gate. `MainWindow.NotebookWritingTargets.cs`, `NotebookWorkspace.cs`, `FocusLocalStore`. |
| 007 | Notebook templates | Core implemented | Searchable built-in and task-local personal snapshots, exact Markdown preview and fresh page identity/title. Original pages and template source retained. `MainWindow.NotebookTemplates.cs`. First admitted in 69f2c4e. |
| 019 | Deadlines and agenda | Pending | Extend the existing calendar for optional date-only/timed deadlines, agenda filtering and explicit task shortcuts. Distinguish deadlines from sprint starts; no forced launch or overdue penalties. |
| 021 | Multiple progress objectives | Pending | Independent units and targets on Task home, Focus desk and footer; preserve existing single-objective checkpoints, corrections, unset targets and overachievement. |
| 025 | Reusable checklist enhancements | Core implemented | Existing saved description plus built-in templates, editable preview, duplicate review, merge/append and confirmed replace in the private draft. No implicit completion; merge/append preserve all existing steps and marks. `FocusProgressWindow.cs`, `FocusCompanion.ApplyChecklistTemplate`. |
| 030 | Reading comprehension journal | Core implemented | Editable chapter/section and page-range fields plus summary, quote/source locator, questions, vocabulary, interpretation and next reading action. Exact ordinary Markdown, no inferred reading completion. Optional link to numerical progress is not implemented and would be separate work. First admitted in 69f2c4e. |
| 035 | Resume ritual | Core implemented | Opt-in footer in MainWindow.xaml and MainWindow.xaml.cs. Break-start action with checklist fallback, stable page ID, Continue and session dismissal. Only an explicit page click opens the notebook. Windows interaction pending. |

## Implementation approach

Use coherent slices and reuse existing task, notebook, calendar and progress models. Preserve accessibility, recovery, voluntary breaks and established preferences. Prefer optional work-support features that make returning and continuing easier over increasing friction to leave. Tax changes remain separately documented and do not count as roadmap proposals. Distinguish source-level checks from actual owner-run validation; update this ledger when the scope or status changes.
