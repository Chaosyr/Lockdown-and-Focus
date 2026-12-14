# Qualification checklist

Run the application on Windows with the .NET 10 SDK and WebView2 Runtime. No checks below are claimed to have been executed by this change.

- Build Debug and Release and run the standalone parser tests.
- Start without Contexts.csv: sample tasks, editor, normal close, Alt+Tab and Task Manager remain available.
- Load a mixture of valid and malformed legacy CSV rows; valid tasks remain selectable, with line diagnostics.
- Save a valid configuration; check reload, backup and rejection of malformed records. Try a read-only installation.
- Select a task and switch between two websites; verify navigation, retained page state, popups and login flows.
- Check WebView2 initialization failure, navigation failure, external-browser fallback and closing a tab during initialization. Popups require a user gesture and are bounded; verify expected login flows and external fallback.
- Launch a harmless configured desktop app and close the workspace. Confirm the external app stays visible and normally closable.
- Start and end sessions, switch tasks, close the window while a page loads, and check that no background hooks or hidden external applications remain.
- Check resizing, keyboard-only operation, display scaling and Windows high-contrast settings.
- Test x64, x86 and ARM64 packages on matching systems before declaring architecture support.
