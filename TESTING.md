# Qualification checklist

Run the application on Windows with the .NET 10 SDK and WebView2 Runtime. No checks below are claimed to have been executed by this change.

- Build Debug and Release and run the standalone parser tests.
- Start without Contexts.csv: sample tasks and editor are available. Verify ordinary exit prompts, incorrect/correct statement, cancel, independent Emergency exit, Ctrl+Shift+F12 in WPF, Alt+Tab and Task Manager.
- Load a mixture of valid and malformed legacy CSV rows; valid tasks remain selectable, with line diagnostics.
- Save a valid configuration; check reload, backup and rejection of malformed records. Try a read-only installation.
- Select a task and switch between two websites; verify navigation, retained page state, popups and login flows.
- Verify forced dark mode on a light-only site, a site with a native dark theme, media, cross-origin frames and popup tabs; toggle forced rendering off and back on without losing input. Test fallback on a runtime that lacks the Chromium command and check Windows high contrast.
- Check WebView2 initialization failure, navigation failure, external-browser fallback and closing a tab during initialization. Popups require a user gesture and are bounded; verify expected login flows and external fallback.
- Launch a harmless compatible desktop app, inspect native embedding at different DPI settings, release to desktop, re-embed, switch tabs and close the workspace. Verify the original window style and placement return. Test a single-instance launcher and an incompatible program; verify no unrelated processes are acquired.
- Start and end sessions, switch tasks, close the window while a page loads, and check that no background hooks or hidden external applications remain. Test emergency exit with a failed or incompatible application host; cleanup errors must not veto exit.
- Check resizing, keyboard-only operation, display scaling and Windows high-contrast settings.
- Test x64, x86 and ARM64 packages on matching systems before declaring architecture support.
