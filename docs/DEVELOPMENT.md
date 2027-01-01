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

- **Shared controls** live in [WorkspaceDesign](../WorkspaceDesign.cs). The main window and [owned dialogs](../WorkspaceDialog.cs) install window-local styles derived from application resources. Preserve explicit styles, system high contrast, native templates and automation peers. Use the Primary attached property for presentation. Set IsDefault only when pressing Enter should invoke the button.
- **Page structure** lives in [MainWindow](../MainWindow.xaml), [dashboard builders](../WorkspaceDashboard.cs) and [icon helpers](../WorkspaceIcons.cs). Keep decorative icons out of the keyboard path and allow long text to wrap.
- **Task selection** starts in [the picker](../Choose%20A%20Task.xaml.cs). Keep filter predicates in [FocusTasks](../FocusTasks.cs). Preserve the actual selected record across view changes. Review and clipboard actions must never start a task.
- **Web and desktop tools** have separate lifecycles. Read [application presentation](../APPLICATION_PRESENTATION.md) before changing focus, ownership, release or recovery.
- **More components** are listed in the [source map](ENGINEERING_REFERENCE.md#source-organization).

## Local storage and compatibility

Keep `Configuration/Contexts.csv` beside the application separate from per-user data under `%LOCALAPPDATA%\LockdownAndFocus\Focus`. Try migrations only with copies. Preserve task identity, saved aliases, palette order and old numeric filter values. Confirm cancellation leaves the original data intact. See [recovery](RECOVERY.md) and the [engineering reference](ENGINEERING_REFERENCE.md) for backup and compatibility details.

## Review ledger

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
