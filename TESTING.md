# Verification guide

[Build instructions](docs/DEVELOPMENT.md) · [Windows test matrix](docs/WINDOWS_TESTS.md) · [Historical test plans](docs/TEST_HISTORY.md) · [Troubleshooting](docs/TROUBLESHOOTING.md)

Use a disposable task configuration and a backed-up local profile. Save external work and locate Emergency exit before enabling optional restrictions or testing hosted windows.

## Compiler and regression checks

Run `bash docs/tools/build-check` with the .NET 10 SDK. Require a clean Release build with zero errors and warnings. Also run Debug on Windows. Run `dotnet run --project Tests/FocusTasks.Tests.csproj -c Release` separately and retain its output. The full regression project currently has compilation failures. Report any isolated checks with their scope and count.

## Read-only reports and task audits

Open a short checkpoint and a long report. Check initial text focus, copy, Close, Ctrl+F, F3, Shift+F3 and collapse with marks and search active. Verify focus, scroll and live feedback at 75%, 100% and 125% zoom. Check that two open reports do not share marks.

Combine each audit filter with an excluded scope, clear filters and confirm the original order. Check host versus subdomain, path versus query and exact executable names. Open each matching-task report with Shift+F10. Verify that repeated sites count once per task and a shared target report never prints a raw address. Confirm no task starts.

## Markdown and navigation on Windows

1. Enter `***Read first***` as a next action and checklist item. Expect combined emphasis. Save, reorder, tick and reopen. Check exact source including the six stars. Verify Cancel leaves saved text alone.
2. Check Ctrl+Shift+Space, right-click, spell suggestions and Undo in single-line and multiline fields. Preview a list and table. Verify links do not fetch anything on preview and literal URL, number and exit inputs still validate the exact string.
3. In Planning, draft from an unchecked step. Cancel and then apply. Check copied Markdown against completed and remaining items. Adjust a goal by ten and undo.
4. Resize across 1040 logical units at 75%, 100% and 125%. Check the active tab, draft, focus order, scroll position and visible exit actions. Repeat with high contrast. Check arrow keys from picker search with zero and multiple results.

## Task selection

Create a website-only task, a desktop task with two identical targets, a mixed task sharing a website, and an instruction-free task without tools. Include a long name and personalized text.

1. Try all nine filters and five sorts with search. Verify the result count, configured order on reset, stable ties and no writes to Contexts.csv. Clear a selected row by filtering it out. Confirm a different task never starts automatically.
2. With zero results, Start should be unavailable. Use Ctrl+F, clear search and move to the list. Test F6 in both directions and Escape from the preview at wide and narrow widths. Test with both dropdowns open individually.
3. Use Shift+F10 and right-click. Verify checklist syntax, displayed name order and exact URL and desktop exports. Missing data should disable the corresponding action. Check that the review report distinguishes repeated targets within one task from shared targets across tasks.
4. Start one task and inspect a second. Check added, removed and shared tools, large personalized instructions and cancellation. Confirm that only an explicit switch changes the session.

## Popup layout and keyboard checks

1. At 1920 × 1080 and 75% workspace zoom, open Workspace settings from the task picker with a fresh profile. Check that preview and review are closed, the eight sections appear on the left and the editor uses the available width. Then repeat with an existing saved window size.
2. Toggle Ctrl+Shift+P, change preview area and verify the sample appears above dependency text. Resize across the 840-unit preview breakpoint, then try a very short window. Scroll to the last setting and confirm Save and Cancel remain reachable. Check Ctrl+1 through Ctrl+8 and return from Shortcuts and help.
3. Enter an invalid color with Review changes closed. Verify visible feedback and disabled Save. Fix it, open Review changes and inspect font fallback, copy the changes, try restoring defaults, then cancel and check the accepted settings. Repeat at 100% and 125%.
4. Open reports, nested dialogs and short confirmations. Check saved position and size, small work areas, per-monitor scaling and keyboard access to scrolled header and footer actions.
5. Test quoted, excluded and field-specific task searches from the [task guide](docs/TASKS.md). Check Up from search, Ctrl+L, Ctrl+Shift+F, reset availability, mixed tool totals, matching task review and host-only clipboard contents.

## Exit puzzle and recovery

1. Repeat End session and Exit at 75%, 100% and 125%. Use the same workspace zoom for all five stages. On the cabinet, check that the board follows the short objective, with no strategy catalogue above it. On a short screen scroll the body and verify the independent footer remains reachable.
2. Open How to play this board on a Skink layout. Load another board and check the ability list changes. Verify move, undo, hint, ring bell, damage breakdown, solution and return. Check the practice label after a reset or unsuccessful check.
3. Switch to a text puzzle. Confirm initial attempts and hints use no space. Try an answer, reveal a hint and open Other puzzles. Return from a cabinet and verify the draft remains. Copy a revealed hint or solution. Confirm keyboard access to each group.
4. At every stage verify the existing cancel and emergency routes. Skip the puzzle without answering or saving. Confirm normal and emergency statements retain their separate typing requirements.

## Shared interface on Windows

- Check the picker, Task home, dashboard, Notebook, settings, nested dialogs, app picker, browser and exit review at 75%, 100% and 125% app zoom. Repeat at mixed monitor DPI, compact density and minimum supported size. Check long headings, scrolling, tab overflow and reachable footer actions.
- Switch between light, dark, both twilight phases and Windows high contrast. Check Maple bindery and Evening iris in all eight appearances. Verify selected rows, tabs, disabled buttons, hover, pressed state, tooltips and visible keyboard focus. Cancel a palette draft and reopen it.
- Use Tab, Shift+Tab, arrows, Space, Enter and Escape. Verify that visual emphasis never changes the default action. Check screen reader names and count announcements. Confirm native title bars and window controls remain usable.
- Open a website and a disposable desktop document. Change the layout, realign, release and reopen. Check focus and external ownership. Cancel each ordinary exit stage, skip a puzzle, then test typed emergency exit independently.
- Save and reopen notes and checkpoints. Check malformed CSV handling on a copy. Exercise backup, cancellation and restore on disposable data. Follow the [extended matrix](docs/WINDOWS_TESTS.md) for integration and distribution checks.

## Record a result

Record the commit, Windows build, architecture, .NET SDK, WebView2 version, monitor DPI, zoom, palette and steps. Include expected and observed behavior, a redacted screenshot where useful and any recovery steps. Mark unrun cases pending. Keep compiler output, executed checks, Windows observations and packaged results separate.

## Workspace regression checks

With .NET 10, run `dotnet run --project Tests -c Release -- --workspace` to check the workspace without the long simulation batches. For document comparisons, snapshots, merges and section operations use `dotnet run --project Tests -c Release -- --documents`. For the full suite run `dotnet run --project Tests -c Release`. Append `-- --continue-on-failure` to the full command to collect failed assertions. Failures return a nonzero status. Exceptions outside an assertion stop execution.

Run `dotnet run --project Tools/StyleAudit -- --namespaces` from the repository root. In a disposable copy, give a feature class the root namespace and confirm the audit names the file and expected namespace. Restore the file and check for zero findings. Rebuild both projects and verify the saved size of Task library survives the namespace change. Open the task picker and check formatted titles and attached icons on Windows.

On Windows try the six Edit selected lines submenus at 75%, 100% and 125%, narrow and wide. Verify keyboard navigation, preview readability, Cancel, Apply and single Undo. Try Keep pending tasks on a fully checked list. Applying that empty result should be unavailable. Removing blank lines shows a warning if it clears the selection.

Open a whole-page notebook link, navigate to an underlined heading and fold a heading with a nested child and a following peer. Confirm the peer remains visible. Verify that the cloze editor removes duplicates while preserving the first spelling. Reopen prior palettes and confirm favorites resolve.

## Quick switching and workspace review on Windows

1. In global settings and a task override, try both new families across eight appearances. Change family under a conflicting gallery filter. Verify the draft, previous preview, card menu, favorite identity, custom colors, Save, reopen and Cancel. Check Alt+V, keyboard traversal, high contrast, narrow and wide layouts at 75%, 100% and 125%. Verify Save, Cancel and emergency access remain reachable.
2. In a report with nested headings, repeated lines and mixed checkboxes, test Ctrl+G, selected search, outline, section boundaries, marks and copies. Confirm no source edits. Check picker counts on zero results.
3. Filter History across midnight and compare local dates, breaks and latest progress. Test action pins, titles, review, category and recents with unavailable actions. Check session cleanup.
4. Preview each multiline edit with CRLF and trailing whitespace. Cancel, apply and undo. Check stale drafts. Navigate between tabs with Ctrl+F8 and Ctrl+Shift+F8, including a disabled destination.
5. Record an exact count, undo, plan a block and cancel its draft. Try negative, excessive and completed-goal inputs. Verify planning alone leaves the count unchanged.
