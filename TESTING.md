# Verification guide

[Build instructions](docs/DEVELOPMENT.md) · [Windows test matrix](docs/WINDOWS_TESTS.md) · [Historical test plans](docs/TEST_HISTORY.md) · [Troubleshooting](docs/TROUBLESHOOTING.md)

Use a disposable task configuration and a backed-up local profile. Save external work and locate Emergency exit before enabling optional restrictions or testing hosted windows.

## Compiler and regression checks

Run `bash docs/tools/build-check` with the .NET 10 SDK. Require a clean Release build with zero errors and warnings. Also run Debug on Windows. Run `dotnet run --project Tests/FocusTasks.Tests.csproj -c Release` separately and retain its output. The full regression project currently has compilation failures. Report any isolated checks with their scope and count.

## Task selection

Create a website-only task, a desktop task with two identical targets, a mixed task sharing a website, and an instruction-free task without tools. Include a long name and personalized text.

1. Try all nine filters and five sorts with search. Verify the result count, configured order on reset, stable ties and no writes to Contexts.csv. Clear a selected row by filtering it out. Confirm a different task never starts automatically.
2. With zero results, Start should be unavailable. Use Ctrl+F, clear search and move to the list. Test F6 in both directions and Escape from the preview at wide and narrow widths. Test with both dropdowns open individually.
3. Use Shift+F10 and right-click. Verify checklist syntax, displayed name order and exact URL and desktop exports. Missing data should disable the corresponding action. Check that the review report distinguishes repeated targets within one task from shared targets across tasks.
4. Start one task and inspect a second. Check added, removed and shared tools, large personalized instructions and cancellation. Confirm that only an explicit switch changes the session.

## Shared interface on Windows

- Check the picker, Task home, dashboard, Notebook, settings, nested dialogs, app picker, browser and exit review at 75%, 100% and 125% app zoom. Repeat at mixed monitor DPI, compact density and minimum supported size. Check long headings, scrolling, tab overflow and reachable footer actions.
- Switch between light, dark, both twilight phases and Windows high contrast. Check Maple bindery and Evening iris in all eight appearances. Verify selected rows, tabs, disabled buttons, hover, pressed state, tooltips and visible keyboard focus. Cancel a palette draft and reopen it.
- Use Tab, Shift+Tab, arrows, Space, Enter and Escape. Verify that visual emphasis never changes the default action. Check screen reader names and count announcements. Confirm native title bars and window controls remain usable.
- Open a website and a disposable desktop document. Change the layout, realign, release and reopen. Check focus and external ownership. Cancel each ordinary exit stage, skip a puzzle, then test typed emergency exit independently.
- Save and reopen notes and checkpoints. Check malformed CSV handling on a copy. Exercise backup, cancellation and restore on disposable data. Follow the [extended matrix](docs/WINDOWS_TESTS.md) for integration and distribution checks.

## Record a result

Record the commit, Windows build, architecture, .NET SDK, WebView2 version, monitor DPI, zoom, palette and steps. Include expected and observed behavior, a redacted screenshot where useful and any recovery steps. Mark unrun cases pending. Keep compiler output, executed checks, Windows observations and packaged results separate.
