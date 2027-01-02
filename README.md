# Lockdown and Focus

A fullscreen workspace for Windows. Choose a task and bring its instructions, websites, desktop tools and notes into one place. You choose when to take a break and when to finish. The app adds a pause before leaving and does not measure attention.

[User guide](docs/USER_GUIDE.md) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [Build from source](#build-from-source) · [Find a module](docs/ENGINEERING_REFERENCE.md#source-organization) · [Support](#support-the-project)

To switch between daylight, dawn, dusk and night, choose **Appearance → Theme… → Theme family → Appearance**. [Theme controls](docs/SETTINGS.md#appearance) · [Workspace shortcuts](docs/USER_GUIDE.md#workspace-shortcuts)

> **Need to leave?** Open **Configuration → Session → End session** to return to the task picker, or **Exit** to close the app. **Emergency exit** opens a separate typed prompt. With the workspace focused, Ctrl+Shift+F12 opens the same prompt. If the app stops responding, use Windows recovery or Task Manager. Save work in external apps before testing window hosting.

Use **Ctrl+Shift+Space** in a text box for Markdown tools and preview. Select several lines to extract completed tasks, clean up an outline or preview a text edit. [See the writing guide](docs/USER_GUIDE.md#write-and-preview).

[Edit several lines together](docs/USER_GUIDE.md#edit-several-lines-together) · [Run workspace checks](TESTING.md#workspace-regression-checks)

## Getting started

Use Windows and the Microsoft Edge WebView2 Runtime for embedded sites. The project targets Windows 10 version 2004 or later. Check your system architecture before choosing an x64, ARM64 or x86 package. Extract the whole ZIP to a writable folder and open **Lockdown and Focus**. The packaged application includes its .NET runtime.

1. **Pick one task.** Select an example, or open **Edit or create tasks**. Try a task named *Reading* with the instruction *Read one section and write down one question*. You can leave Work tools empty.
2. **Review it.** Enter an optional display name. Select the task to see its instructions and tools. On smaller windows use **Show task preview** or press F6.
3. **Start deliberately.** Choose **Start focus session** and review the starting prompts. On Task home, set a next action. Open **Focus desk** if a timer helps.
4. **Leave yourself a place to resume.** Record a step, save a resume note or take a break. Use **End session** when you are finished.

A selected task does not start by itself. Returning to the same active task resumes it. Choosing a different one asks you to confirm the switch.

## Features

| I want to… | Start here |
| --- | --- |
| Add a website or program | [Task editor → Work tools](docs/TASKS.md) |
| Find a command | [Find actions](docs/SESSION.md#finding-a-tool) or Ctrl+Shift+F2 with workspace focus |
| Plan a session or take a break | [Task home and Focus desk](docs/SESSION.md) |
| Write and recover notes | [Notebook](docs/NOTEBOOK.md) |
| Review sources or practice flashcards | [Study and research](docs/STUDY.md) |
| Choose how an application opens | [Websites and desktop apps](docs/TOOLS.md) |
| Change fonts, density or colors | [Settings](docs/SETTINGS.md) |
| Practice a puzzle | [Puzzle studio](docs/PRACTICE.md) |

## Recovery and limitations

Lockdown and Focus is a voluntary focus aid. Windows recovery remains available. Try the exit controls before enabling optional sign-in startup. **Configuration → Focus → Disable focus restrictions** releases the optional restrictions for the rest of the session. Typed exit confirmation stays active.

Task definitions live in `Configuration/Contexts.csv` beside the program. Notes, checkpoints and other focus data live separately under `%LOCALAPPDATA%\LockdownAndFocus\Focus`. Back up both before moving installations. History recording is optional. See [data, history and recovery](docs/RECOVERY.md).

## Build from source

Install the .NET 10 SDK and build from the repository root on Windows.

```cmd
dotnet build "Lockdown and Focus.csproj" -c Release
```

Use `Build.bat Release` for the three self-contained packages. Read the [developer guide](docs/DEVELOPMENT.md) and [test plan](TESTING.md) before treating a build as qualified.

## Documentation

[Guide by task](docs/USER_GUIDE.md) · [Detailed feature reference](docs/FEATURES.md) · [Window hosting](APPLICATION_PRESENTATION.md) · [Contributor rules](AGENTS.md) · [Original notes and examples](docs/HISTORY.md)

For a package containing only the README, license and test plan, open the [online guides](https://github.com/Chaosyr/Lockdown-and-Focus/tree/review/native-titlebar-compatibility/docs) for this review branch.

## Support the project

* You can donate to Chaosyr (The Primary Developer in this case) here:
    * Use code `Chaosyr` in Hytale Checkout, they will receive a portion of the Checkout proceeds.
    * Use their KO-FI and donate or commission: https://ko-fi.com/thincreator3483
* You can help Financially Support Stoat Games here:
    * Use our affiliate link with IONOS: https://aklam.io/thGxWQTD (This is the most powerful method for keeping The Docs site alive.)
    * Use our affiliate link with The Free Website Guys: https://thefreewebsiteguys.com/?js=a16638001b (Less powerful but it will support The Docs Site, and them)
    * When the Option opens you can choose US to host your Projects Docs or Your Organizations Subsite under [Stoat Games](https://stoatgames.icu)
* Contribute to our Projects
    * You can send Pull Requests to any of our Projects to help make them work better for future users.
    * You can submit Bug Reports so that we can help More Users have a better time with our Projects.
    * You can Translate our Project [Stoat Games](https://stoatgames.icu).
    * You can Contribute to the Project [Stoat Games](https://stoatgames.icu) by shooting us emails with Feedback and better code.

## License

Licensed under [SML-1.0.0](https://stoatgames.icu/license-repository/licenses/sml-1-0-0/#content). See [LICENSE.md](LICENSE.md).
