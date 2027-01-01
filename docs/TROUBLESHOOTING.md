# Troubleshooting

[User guide](USER_GUIDE.md) · [Exit and recovery](RECOVERY.md) · [Report a problem](../TESTING.md#record-a-result)

## I need to leave

Save your work. For a normal return to the picker use **Configuration → Session → End session**. You can skip the puzzle. For **Emergency exit**, focus the workspace and press Ctrl+Shift+F12 or use the menu. Type the statement shown. If the workspace is unresponsive, use Windows recovery or Task Manager. Forced closure can lose unsaved changes.

## My task is missing or Start is unavailable

Select **All tasks**, clear search and turn off any additional filters. Check the result count and select the intended row. Opening a preview does not confirm a task. Press Escape from the preview to return. If the list is still empty, check the installation's `Configuration/Contexts.csv`. Back it up before editing. Use the [task editor](TASKS.md) to review errors and save a valid task. Check that you opened the copy of the program you intended.

## A control looks disabled or a command is missing

Select the relevant page, task or tool first. For example, **Compare with current task** needs another active task. Expand the section or try **Find actions** with Ctrl+Shift+F2 from the workspace. If a setting disappeared after closing a dialog, reopen it and check whether you saved the draft. See [Settings](SETTINGS.md) for the difference between current layout and startup preferences.

## A website is blank

Verify the address and connection in an external browser. Check that the Microsoft Edge WebView2 Runtime is installed. If just one site fails, compare its behavior with the site's reading and filtering options disabled. Restore the options after the test. Avoid clearing a profile as a first step because it may contain sign-ins.

## A desktop app is misplaced or frozen

Save the document in its own application first. Try **Realign** after a size or monitor change. Release the hosted window if it remains inaccessible. Use desktop compatibility when the application needs its original Windows frame. See [presentation choices](../APPLICATION_PRESENTATION.md) before retrying. Record the mode, display scale and whether the original window was maximized.

## I cannot find my notes after a move

Check the Windows account and selected task. Task definitions and local progress are separate. Before restoring, close the app and copy both the task configuration and the local Focus folder to a safe location. Review the [backup and restore options](RECOVERY.md) and select only the data you intend to replace. Reopen the task and check a known page and checkpoint before discarding any backup.
