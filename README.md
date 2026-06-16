# Lockdown and Focus

I will not be maintaining this, but if fixes are sent via Pull Request I'll check if they work with the system before merging them.

# **WARNING THIS IS DANGEROUS, IF THE EXIT SYSTEM FAILS YOU WILL BE TEMPORARILY STUCK IN THE APP. PERMANENTLY IF THIS LAUNCHES ON STARTUP, UNLESS YOU FIND A WAY THAT IS NOT BLOCKED BY THIS APP. [SML-1.0.0](https://stoatgames.icu/license-repository/licenses/sml-1-0-0/#content) DICTATES THAT WE CANNOT BE HELD LIABLE IF YOUR SYSTEM BECOMES BRICKED, EVEN MORE SO IF YOU FAILED TO READ THE MANY WARNINGS THROUGHOUT THIS README OR RELEASE PAGE, OR WHATEVER OTHER FORM THIS DOCUMENTATION IS FOUND WITHIN. THIS IS YOUR FINAL WARNING TO TREAD WITH CAUTION AND MAYBE DON'T RUN IT IF YOU DON'T KNOW WHAT YOU ARE DOING! ALSO BY DEFAULT THE ONLY WAYS TO FORCIBLY CLOSE THIS APPLICATION IS TO UTILIZE THE BUILT-IN EXIT SYSTEM OR TO FORCE RESTART THE SYSTEM. THE LATTER ONLY WORKS ON THE CONDITION THAT YOU DID NOT SET THIS APP UP TO START WHEN YOUR SYSTEM STARTS. IF YOU DID YOU MAY VERY WELL OF MESSED UP YOUR COMPUTER, ESPECIALLY IF THIS CODE EVER BREAKS ON YOUR SYSTEM. THIS WAS TESTED SPECIFICALLY ON A WINDOWS 11 DEVICE WITH .NET 10.0 ON WINDOWS 11 25H2 AND MAY NOT WORK OUTSIDE OF THAT CONTEXT.**

## What this is?

This is a full-fledged Lockdown Browser, and if it ever breaks it is Dangerous, the only way out would be a force restart under condition nothing auto-starts the application.

This has browser compatibility via CoreWebView2 and basic app support, the app support is highly finicky. Spotify I have confirmed for the most part works, any other application is finicky in terms of it rendering properly.

To exit the application you must hit `Configuration`, than `Exit` and enter the prompt exactly into the text box provided, than hit `Enter` or `Exit`. If you build this yourself you can add new prompts in `Choose A Task.xaml.cs`.

To configure and initialize the Tasks add a csv called `Contexts.csv` in a subfolder of the executables folder called `Configuration`.

The CSV file should resemble something akin to this;
```csv
Task Type,Safe to have in Taskbar [Executable:Path to Executable;(Next Item and So On (links are just a link))],Task To Do,Browser Icon Path
German 1,[German 1:https://pasco.instructure.com/;Langensheidt:https://en.langenscheidt.com/;Spotify:"C:\Users\Chaos\AppData\Roaming\Spotify\Spotify.exe";Visual Studio Code:"C:\Users\Chaos\AppData\Local\Programs\Microsoft VS Code\Code.exe"],Hey there %PreficedToBeCalled% your task is to knock out at least 3 German 1 lessons today.,"C:\Program Files\Mozilla Firefox\firefox.exe"
Read the Devil in White City,[Spotify:"C:\Users\Chaos\AppData\Roaming\Spotify\Spotify.exe"],Hey there %PreficedToBeCalled% your task is to knock out a few pages of reading. This should be pretty simple!,"C:\Program Files\Mozilla Firefox\firefox.exe"
CollegeBoard Assingments,[AP Classroom:https://apclassroom.collegeboard.org/login],Hey there %PreficedToBeCalled% your task is to do whatever APClassroom assignment you were assigned and complete it.,"C:\Program Files\Mozilla Firefox\firefox.exe"
Advanced Placement; Language and Composition,[AP Lang:https://login.flvs.net/;Spotify:"C:\Users\Chaos\AppData\Roaming\Spotify\Spotify.exe";Visual Studio Code:"C:\Users\Chaos\AppData\Local\Programs\Microsoft VS Code\Code.exe"],Hey there %PreficedToBeCalled% your task is to knock out at least 2 AP Language Assignments today.,"C:\Program Files\Mozilla Firefox\firefox.exe"
```

This is highly sensitive for executables you must have `Name:EXACT PATH IN QUOTATIONS TO THE EXECUTABLE`, for links it should be `Name:Link`. 

The structure resembles `Task Name,Taskbar Items[],Task Description,Browser Icon Path`

* Where `Task Name` is a String that cannot contain any commas.
* Where `Taskbar Items` is affectively a sub `;` separated KeyValuePair csv in `[]`.
  * Where the Key is a String that cannot contain any commas or semicolons.
  * Where the Value is an Exact Path to an Executable or a Link to a Website.
* Where `Task Description` is a String that cannot contain any commas and can have `%PreficedToBeCalled%` in use for making the description call out the user using the programs name (e.g. the one inputted on Startup).
* Where `Browser Icon Path` is an Exact Path to an Executable representing your Browser.

## Setup

1. Install or have any of the following Runtimes/Frameworks or OS's in the form of a DeveloperKit, if you have none the newest (non-prerelease) is recommended:
    1. Operating Systems
        1. Windows
    2. Runtimes/Frameworks
       1. net10.0
2. Configure and Setup `Configuration/Contexts.csv`
3. Final warning that the code could be broken for your system and to tread with caution.
4. Run the Executable.

## While Active What Happens?

1. You cannot exit the browser except via the built-in Exit System or force restarting your computer.
2. The Windows Key, Alt+F4, CTRL+SHIFT+ESC, CTRL+ESC, ALT+TAB, ALT+ESC, ALT+SPACE, F11, F12, and possibly some more.
3. In browsers Context Menu is disabled, any popup browser windows should automatically become a new tab.
4. For apps the system focuses the mouse into the application unless you click off the application into the gray area. App Pop-Up windows should also be added to the Tab List, and removed when resolved.

## How do I switch Tasks/Names?

1. Hit `Configuration`.
2. Enter your new Name, and Select the Task List to choose a new one.

## How do I switch Tabs?

1. In the Taskbar (Middle Top of the Screen), select one of the items, it will switch the context to the given task and hide the old one. For browsers context will be remembered.

## How do I exit the app?

1. Well since you can't exit normally you have two options;
   1. Go to `Configuration` in the Taskbar, hit `EXIT APP`, than follow the prompt.
   2. Force-Restart the PC (only works if you don't have the lockdown set to autostart on computer startup)

## How do I make this Launch on Startup?

**WARNING THIS IS DANGEROUS, IF THE EXIT SYSTEM FAILS YOU WILL BE STUCK PERMANENTLY IN THE APP. UNLESS YOU FIND A WAY THAT IS NOT BLOCKED BY THIS APP.**

1. Create a new `.bat` file called whatever you want.
2. Inside it give it the following code and save the file
   1. ```batch 
      @echo off
      cd "PATH TO EXECUTABLE FOLDER"
      "EXACT PATH TO THE EXECUTABLE"
      ```
3. Right-Click the file, hit `Show More Options`, than `Create Shortcut`.
4. In a New File Explorer Window enter `shell:startup` into the Address bar.
5. Move the shortcut into this folder. If it works the next restart will launch the executable on Startup.
6. AGAIN BEFORE COMMITTING TO THIS AND HITTING RESTART, PLEASE ENSURE THERE ARE NO ACTIVE ISSUES WHEN RUNNING IT NORMALLY, AND FOR EXTRA CAUTION YOU MAY WANT TO REBUILD IT AND REMOVE THE OS-SPECIFIC BLOCKS.

## If you have issues while the Application is setup to Launch on Startup

**First, if the APP is not set to launch on Startup a Force Restart will suffice as long as you do not start it up again.**

1. Try contacting Chaosyr directly first.
2. If they don't get back with anything concrete and your stuck in the APP we ask that you take your device to your best Tech Repair Shop or Specialist, they should more than likely know how to resolve the issues. 

## How Can I disable the OS-Level Locking?

Get rid of the below codeblock from `MainWindow.xaml.cs`, and anything that references it and build the application from source.

```csharp
    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        // WM_KEYDOWN = 0x0100, WM_SYSKEYDOWN = 0x0104
        if (nCode >= 0 && (wParam == (IntPtr)0x0100 || wParam == (IntPtr)0x0104))
        {
            int vkCode = Marshal.ReadInt32(lParam);
            Key key = KeyInterop.KeyFromVirtualKey(vkCode);

            // Detect Modifier States
            bool isAlt = (Keyboard.Modifiers & ModifierKeys.Alt) != 0 || key == Key.System;
            bool isCtrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            bool isShift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

            // 1. BLOCK ALT+F4 (Redirect to Exit Prompt)
            if (isAlt && key == Key.F4)
            {
                Dispatcher.Invoke(ForceToExitPrompt);
                return (IntPtr)1;
            }

            // 2. BLOCK START MENU ESCAPES
            // LWin/RWin = Start Menu, Ctrl+Esc = Start Menu
            if (key == Key.LWin || key == Key.RWin || (isCtrl && key == Key.Escape))
            {
                return (IntPtr)1;
            }

            // 3. BLOCK TASK SWITCHING / CYCLING
            // Alt+Tab = Switcher, Alt+Esc = Cycle Windows, Alt+Space = System Menu
            if (isAlt && (key == Key.Tab || key == Key.Escape || key == Key.Space))
            {
                return (IntPtr)1;
            }

            // 4. BLOCK ACCESSIBILITY / SYSTEM SHORTCUTS
            // Ctrl+Shift+Esc = Task Manager
            // Shift (5 times) = Sticky Keys (handled better by GPO, but partially blockable here)
            if (isCtrl && isShift && key == Key.Escape)
            {
                return (IntPtr)1;
            }
        
            // 5. BLOCK BROWSER/APP DEFAULTS (Optional but recommended)
            // F11 (Fullscreen toggle), F12 (Dev Tools)
            if (key == Key.F11 || key == Key.F12)
            {
                return (IntPtr)1;
            }
        }

        return WindowHostingHelper.CallNextHookEx(_hookID, nCode, wParam, lParam);
    }
```
      
## More Warnings

1. This app was unfortunately Vibe-Coded during Creation, meaning the code may break due to how it was written.
2. I was not thinking the straightest during creation so Code Quality may not be great.
3. This was made in the span of ~5 days straight with sleepless nights so another warning that Quality may not be great and things may break.
4. This app disables a ton of escape mechanisms thus we advise you to tread cautiously.
5. This app has not been tested on other systems only our own.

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