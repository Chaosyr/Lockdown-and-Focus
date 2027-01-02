# User guide

[Quick start](../README.md#getting-started) · [Troubleshooting](TROUBLESHOOTING.md) · [Exit and recovery](RECOVERY.md#leaving-startup-and-recovery)

## Edit several lines together

Select text in a multiline text box and press **Ctrl+Shift+Space**. Open **Markdown formatting → Edit selected lines**. Choose a command, check both versions, then choose **Apply to selection** or **Cancel**. A single Undo reverses the edit. Only selected characters are processed, so include the markers when changing a list.

- **Lists** turns pasted lines into tasks, extracts pending items and resets checkmarks for reuse.
- **Structure** changes quote depth and heading levels, collects headings that start with # and removes shared indentation.
- **Cleanup** joins wrapped prose, reviews duplicates, reverses lines and changes whitespace.
- **Extract** keeps checked tasks, quotations, links, questions or lines that occur exactly once. A filter with no matches leaves Apply disabled.
- **Outline** turns lines into bullets, completes existing checkboxes, indents lines or promotes or removes heading markers.
- **Text** separates paragraphs, removes outer blank lines, converts tabs into column separators or changes letter case.

The tools work on literal lines, including selected code. Check paragraph breaks and indentation before applying. If a filter finds nothing, the selection stays intact. Removing empty lines can clear an all-blank selection.

Notebook links to a page work with or without a heading. A jump to an underlined heading lands on its text. Folding hides nested content up to the next heading of equal or higher rank.

## Workspace shortcuts

- Inside the [theme picker](SETTINGS.md#appearance), press **Alt+V** to try another appearance in the current family.
- In a shared tab group, **Ctrl+F8** lists available pages and **Ctrl+Shift+F8** returns to the previous one.
- In a text report, press **Ctrl+G** for a line or **Ctrl+Shift+F** to find selected text. Expand **Find and review** for headings, checklists and repeated lines.
- In a multiline text box, select lines and use **Ctrl+Shift+Space → Markdown formatting → Edit selected lines**. Review the change before applying it. Trimming spaces can remove intentional Markdown breaks.

To revisit an action, use **Pin** in Find workspace actions, then **Action filters → Pinned actions only**. Pins last for this session. Right-click an action to explore its category or forget a recent entry. Resource tabs cannot be pinned.

In Planning, use **Checkpoint options → Adjust progress**. **Record exact count** corrects the saved count. **Plan next block** drafts a next action while leaving progress alone. In History, filter first and choose **Review matching sessions** from the additional actions menu for a summary of that subset.


## Start small

You can use Lockdown and Focus with one task, an instruction and no tools. Add a checklist, a timer or a website when you know what you want it to do.

For a first writing session, create a task called **Draft chapter one**. Put *Describe the opening scene* in Instructions. Save the task, select it and review the preview. Choose **Start focus session**. A useful intention might be *Write the first conversation*. A stopping point might be *Two characters have agreed on a plan*. These are your own cues. The app does not grade them.

## Read a report

Copy report and Close stay visible. Expand **Find and review** or press Ctrl+F to search. Press F3 for the next match or Shift+F3 for the previous one. Fold the controls again to read with more space. The query and temporary line marks last until you close the report.

## Write and preview

Try typing `Read ***chapter eight*** before lunch` in **Edit next action**. Expand **Markdown preview** to check your draft. Choose **Apply** to see the emphasis on Task home. Reopen the editor to see the original stars.

Use **Ctrl+Shift+Space** in an editable workspace text box to open **Markdown formatting**. Select text first to format a phrase. **Preview Markdown** opens a larger view without saving. Ordinary context menus also offer formatting. The Notebook keeps its own commands.

Short labels show inline formatting. Use the preview for full documents and tables. Keep paths, addresses, search expressions, numbers and verification answers literal. The app still validates the characters you enter in these fields. Web pages and hosted desktop apps have their own editors.

## Find your way around

**Configuration** is where you manage tasks and preferences. **Task home** shows the current goal and next action. **Focus desk** keeps the timer and progress tools nearby. Opening a tool tab leaves the session running.

| To do this | Open |
| --- | --- |
| Create, filter or compare tasks, edit the CSV, or manage templates | [Task setup](TASKS.md) |
| Set a goal, track steps, pause or resume | [Session guide](SESSION.md) |
| Use browser profiles, reading controls or desktop windows | [Websites and apps](TOOLS.md) |
| Capture an idea, edit Markdown, organize headings or recover a draft | [Notebook and writing](NOTEBOOK.md) |
| Turn a passage into an exercise or trace a citation | [Study and research](STUDY.md) |
| Adjust the display, notifications, sound or shortcuts | [Personalization](SETTINGS.md) |
| Review history, back up data, release restrictions or exit | [Local data and recovery](RECOVERY.md) |
| Try puzzles or review a practice attempt | [Optional practice](PRACTICE.md) |

## Finding a tool

With the workspace focused, use **Find actions** or Ctrl+Shift+F2. Search for the action you want, such as *checklist*, *flashcards* or *export*. Some commands need a selected task, page or tool. Focus a folded heading and press Space to show its controls.

On the task picker, Ctrl+F focuses search. Enter in search moves to results. Enter on a selected result can confirm the task. F6 moves between results and preview. Shift+F10 on a task opens its menu. [More about task selection](TASKS.md#review-before-starting).

## Know what saves

Quick progress actions save immediately. In Focus tools, **Save checkpoint** applies the draft and **Cancel** discards it. In Settings, changing the preview only affects your draft until you save. Save work in external programs through their own controls.

A resume note is for the next session. A parked thought is something to revisit later. A notebook page is for the work itself. [See what survives a new session](RECOVERY.md#what-survives-a-new-session).

## Finish or return

Choose **Take a break** to pause with your work in place. Choose **Configuration → Session → End session** to go back to the selector. Ordinary exit includes a review and typed statement. The puzzle is optional. **Emergency exit** has a separate typed statement and remains available independently of the puzzle.

[Resolve a problem](TROUBLESHOOTING.md) · [Browse the full feature reference](FEATURES.md) · [Build and contribute](DEVELOPMENT.md)
