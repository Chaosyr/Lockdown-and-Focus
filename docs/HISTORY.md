# Historical record

[Back to README](../README.md) · [Current testing](../TESTING.md)

## Project history and attribution

Lockdown and Focus was originally an experimental personal focus browser. The original author, Chaosyr, described the initial implementation as vibe-coded over approximately five days with little sleep and limited testing, and noted that they did not intend to maintain it actively but would consider submitted fixes through pull requests. These are historical author notes, not a new maintenance policy or compatibility claim.

The workability revision retained the original task-oriented fullscreen workflow, legacy configuration, ordinary typed exit, application/browser tools, author attribution, original license and packaging. It introduced an independent emergency statement, bounded voluntary focus restrictions, native restoration safeguards, alternative presentation modes, local self-reported focus aids, task checkpoints, responsive UI, consistent iconography and a 52-theme gallery.

The review branch was merged into main on December 14, 2026 following owner authorization. [PR #1](https://github.com/Chaosyr/Lockdown-and-Focus/pull/1) preserves the individual development passes and evidence. The merge baseline is [277a9a1](https://github.com/Chaosyr/Lockdown-and-Focus/commit/277a9a145eeb79a5d7ecf0eebf87aabbe5809fe5). The owner reported using the revised workspace for reading, including its progress and Focus desk, and supplied screenshots of the running interface. This does not establish independent full Windows or architecture qualification.

## Original configuration examples

These are the original author examples, preserved for reference. Replace the example user-specific paths with your own.

```csv
Task Type,Safe to have in Taskbar [Executable:Path to Executable;(Next Item and So On (links are just a link))],Task To Do,Browser Icon Path
German 1,[German 1:https://pasco.instructure.com/;Langensheidt:https://en.langenscheidt.com/;Spotify:"C:\Users\Chaos\AppData\Roaming\Spotify\Spotify.exe";Visual Studio Code:"C:\Users\Chaos\AppData\Local\Programs\Microsoft VS Code\Code.exe"],Hey there %PreficedToBeCalled% your task is to knock out at least 3 German 1 lessons today.,"C:\Program Files\Mozilla Firefox\firefox.exe"
Read the Devil in White City,[Spotify:"C:\Users\Chaos\AppData\Roaming\Spotify\Spotify.exe"],Hey there %PreficedToBeCalled% your task is to knock out a few pages of reading. This should be pretty simple!,"C:\Program Files\Mozilla Firefox\firefox.exe"
CollegeBoard Assingments,[AP Classroom:https://apclassroom.collegeboard.org/login],Hey there %PreficedToBeCalled% your task is to do whatever APClassroom assignment you were assigned and complete it.,"C:\Program Files\Mozilla Firefox\firefox.exe"
Advanced Placement; Language and Composition,[AP Lang:https://login.flvs.net/;Spotify:"C:\Users\Chaos\AppData\Roaming\Spotify\Spotify.exe";Visual Studio Code:"C:\Users\Chaos\AppData\Local\Programs\Microsoft VS Code\Code.exe"],Hey there %PreficedToBeCalled% your task is to knock out at least 2 AP Language Assignments today.,"C:\Program Files\Mozilla Firefox\firefox.exe"
```

The structure resembles `Task Name,Taskbar Items[],Task Description,Browser Icon Path`.

* Task Name: a string; quote the CSV field when it contains commas.
* Taskbar Items: a semicolon-separated set of name/target pairs within square brackets. A colon separates the name from the target. Quote executable paths containing separators.
* Task Description: a string supporting the original `%PreficedToBeCalled%` placeholder. Quote descriptions containing commas.
* Browser Icon Path: an optional exact path to an executable or icon representing the browser.

Malformed rows are reported individually when loading. The editor refuses to save invalid or empty configurations. Review configured executable paths before launching them.

## Pre-consolidation documentation

The complete earlier documents remain available at the immutable merge baseline, including original wording, exact investigation details, diagnostic examples, historical parity notes and all previous testing requests. They are retained as historical evidence, not current operating instructions.

- [Original and accumulated README](https://github.com/Chaosyr/Lockdown-and-Focus/blob/277a9a145eeb79a5d7ecf0eebf87aabbe5809fe5/README.md)
- [Accumulated testing and owner-reported observations](https://github.com/Chaosyr/Lockdown-and-Focus/blob/277a9a145eeb79a5d7ecf0eebf87aabbe5809fe5/TESTING.md)
- [Application presentation investigations](https://github.com/Chaosyr/Lockdown-and-Focus/blob/277a9a145eeb79a5d7ecf0eebf87aabbe5809fe5/APPLICATION_PRESENTATION.md)
- [Project instructions at the merge baseline](https://github.com/Chaosyr/Lockdown-and-Focus/blob/277a9a145eeb79a5d7ecf0eebf87aabbe5809fe5/AGENTS.md)

Consult the current README, user guide, architecture and testing guide for the present behavior. In particular, the earlier descriptions of session-only progress and parking, five or fifteen palettes, dropdown/expander task filtering, and unrelated-foreground ending virtual alignment were superseded by the later implementation.
