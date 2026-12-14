# Lockdown and Focus

A Windows personal focus workspace for studying, reading and working with a curated set of websites and desktop applications.

## Workability revision

This revision restores the **fullscreen focus workspace and typed exit verification** as the normal workflow. It is not a tamper-resistant examination browser or Windows kiosk: Windows shortcuts, accessibility features and Task Manager remain available. An independent Emergency exit button and Ctrl+Shift+F12 when the WPF workspace has focus remain available. No global keyboard hooks or automatic startup are installed.

Compatible desktop application windows are embedded in a dedicated WPF native host only after an explicit launch. The host checks process identity, does not acquire existing apps by name, and attempts to restore original parent, style and placement when switching tabs or closing normally. Single-instance launchers, elevated apps, separate-process windows, DPI differences and modern app architectures may prevent embedding. Save work before using experimental hosting; process crashes cannot guarantee native window restoration.

## Getting started

1. On Windows, install the .NET 10 SDK for development and the Microsoft Edge WebView2 Runtime for embedded browsing.
2. Open the solution in Rider or Visual Studio, or run `dotnet build "Lockdown and Focus.csproj"`.
3. Start the application. If no configuration exists, two sample tasks appear automatically.
4. Choose **Edit tasks** to edit, validate and save your task configuration. Select a task and optionally enter a display name.
5. Open a configured website in an embedded tab or explicitly launch and embed a compatible configured desktop application.

Close requests and End session use the typed statement. The emergency route is independent of the task and prompt. Switching tabs releases a hosted desktop application to its original window and revisiting its tab attempts re-embedding. The elapsed session clock is informational only.

## Browser appearance

Every embedded browser tab starts with native dark preference and Chromium forced dark rendering enabled, including popup tabs. If the local runtime does not support the Chromium command, a visual-only stylesheet darkens light pages and attempts to preserve media colors. Use **Force dark** to disable the forced transformation for a tab if a site renders poorly; native site dark preferences remain. Windows high contrast takes priority at initialization. This is best-effort rendering, not a guarantee that every protected document, PDF, cross-origin frame, image or custom-drawn page will appear dark.

## Task configuration

The original location is retained: `Configuration/Contexts.csv` next to the executable. The directory is created on first save; if the executable is in a read-only location, use a writable installation folder. Existing configuration is not overwritten until the editor validates it and you select Save. External edits are checked before saving. The preceding file is retained as `Contexts.csv.bak`.

```csv
Task Type,Tools,Task To Do,Browser Icon Path
German 1,[Dictionary:https://en.langenscheidt.com/],Complete one lesson.,
Reading,[],Read a few pages.,
Writing,[Editor:"C:\Users\Example\AppData\Local\Programs\Microsoft VS Code\Code.exe"],"Draft, revise and review.",
```

Each task is a single line with four columns. The tool list is enclosed in square brackets; separate named tools with semicolons, and put a colon between the name and target. URLs must be absolute HTTP(S) URLs and desktop targets must be absolute .exe paths. Quote executable paths when they include delimiters. Standard quoted CSV fields support commas and escaped double quotes. The legacy browser icon field is accepted but not used in this revision. The original `%PreficedToBeCalled%` placeholder still inserts the supplied display name.

Malformed rows are reported individually when loading. The editor refuses to save invalid or empty configurations. Review configured executable paths before launching them.

## Build and verification

```cmd
dotnet build "Lockdown and Focus.csproj"
dotnet run --project Tests/FocusTasks.Tests.csproj
dotnet publish "Lockdown and Focus.csproj" -c Release -r win-x64 --self-contained true
```

The existing Build.bat now uses repository-relative paths, stops on errors, and publishes separate architecture folders under artifacts. No user-specific NuGet package directory is required. The WebView2 dependency is pinned to a stable version; the preview drawing dependency is no longer needed.

See [TESTING.md](TESTING.md) for manual Windows checks. The revision needs Windows/WPF/WebView2 runtime testing before release.

## How you can support our Projects and their Developers:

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

# LICENSED UNDER [SML-1.0.0](https://stoatgames.icu/license-repository/licenses/sml-1-0-0/#content)