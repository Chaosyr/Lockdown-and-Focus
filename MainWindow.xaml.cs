using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;


namespace Lockdown_and_Focus;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public Dictionary<string, UserControl> _viewCache = new Dictionary<string, UserControl>();
    private WindowHostingHelper.LowLevelKeyboardProc _proc;
    private IntPtr _hookID = IntPtr.Zero;
    public Dictionary<string, FrameworkElement> _tabButtons = new Dictionary<string, FrameworkElement>();
    public Dictionary<string, Choose_A_Task> _taskSelectors = new Dictionary<string, Choose_A_Task>();
    
    public FocusTask CurrentStickyTask { get; set; }
    public string CurrentStickyName { get; set; }
    public bool IsSwitchingTabs { get; private set; }

    public MainWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        Topmost = false;
        WindowState = WindowState.Maximized;

        // Setup Hook
        _proc = HookCallback;
        _hookID = SetHook(_proc);

        // Proper Cleanup using the Helper
        this.Closed += (s, e) =>
        {
            if (_hookID != IntPtr.Zero)
                WindowHostingHelper.UnhookWindowsHookEx(_hookID);
        };

        InitializeComponent();
        Browser browserView = new Browser("https://google.com/404", "Select a Tab!");
        MainContentFrame.Content = browserView;
        MainContentFrame.Visibility = Visibility.Hidden;
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string configPath = Path.Combine(baseDir, "Configuration", "Contexts.csv");
        if (File.Exists(configPath))
        {
            string[] myData = File.ReadAllLines(configPath);
            LoadTask(myData, "Nan");
        }
        
        this.Closing += (s, e) => {
            e.Cancel = true; 
            ForceToExitPrompt();
        };
    }
    
    private void ForceToExitPrompt()
    {
        // 1. Ensure the Config UI is actually initialized and cleared
        SwitchUser_Click(null, null);

        // 2. We need to wait a tiny bit for the ViewCache to clear and the 
        // Choose_A_Task control to load into the Frame
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (MainContentFrame.Content is Choose_A_Task selector)
            {
                // 3. Programmatically trigger the Exit method to show the prompt
                selector.Exit(null, null);
            }
        }), System.Windows.Threading.DispatcherPriority.ContextIdle);
    }

    private void Window_MouseDown(object sender, MouseButtonEventArgs e)
    {
        // Ensure the frame itself is focused in the WPF tree
        MainContentFrame.Focus();

        if (MainContentFrame.Content is Apps appControl)
        {
            // 1. Focus the WPF UserControl
            appControl.Focus();
        
            // 2. Force Win32 Focus to the external application
            if (appControl._appHandle != IntPtr.Zero)
            {
                WindowHostingHelper.SetForegroundWindow(appControl._appHandle);
                WindowHostingHelper.SetFocus(appControl._appHandle);
            }
        }
        else if (MainContentFrame.Content is Browser browserControl)
        {
            // 1. Focus the WPF UserControl
            browserControl.Focus();

            // 2. Drill down to the WebView2 element
            // Ensure WebView2 is initialized before calling focus
            if (browserControl.Browse != null && browserControl.Browse.IsInitialized)
            {
                browserControl.Browse.Focus();
            }
        }
    }

    public void CreateTemporaryTab(string url, string title)
    {
        string tabKey = "BrowserPopup_" + url;
        if (_viewCache.ContainsKey(tabKey)) return;

        // 1. Create the new browser instance for the "Popup"
        var tempBrowser = new Browser(url, title);
        _viewCache[tabKey] = tempBrowser;

        // 2. Create the Tab Button
        Button tempButton = new Button
        {
            Background = System.Windows.Media.Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            Tag = tabKey,
            Margin = new Thickness(5, 0, 5, 0)
        };

        StackPanel stack = new StackPanel { Orientation = Orientation.Horizontal };

        // Use a generic web icon or your Firefox icon
        stack.Children.Add(new TextBlock
        {
            Text = "🌐 " + title, // Added an emoji to distinguish popups
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = System.Windows.Media.Brushes.LightSkyBlue,
            Margin = new Thickness(0, 0, 8, 0)
        });

        tempButton.Content = stack;

        // 3. Handle Navigation
        tempButton.Click += (s, e) =>
        {
            MainContentFrame.Content = tempBrowser;
            MainContentFrame.Visibility = Visibility.Visible;
        };

        _tabButtons[tabKey] = tempButton;
    
        // Add to the UI (ensure you have a separator before it)
        AddSeparator();
        WhitelistIcons.Children.Add(tempButton);

        // Switch to it immediately so the user knows the popup worked
        MainContentFrame.Content = tempBrowser;
    }

    private IntPtr SetHook(WindowHostingHelper.LowLevelKeyboardProc proc)
    {
        using (Process curProcess = Process.GetCurrentProcess())
        using (ProcessModule curModule = curProcess.MainModule)
        {
            // Call into WindowHostingHelper
            return WindowHostingHelper.SetWindowsHookEx(13, proc,
                WindowHostingHelper.GetModuleHandle(curModule.ModuleName), 0);
        }
    }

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

    public async void SwitchUser_Click(object sender, RoutedEventArgs e)
    {
        _taskSelectors.Clear();
        _viewCache.Clear();

        // Re-load the data
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string configPath = Path.Combine(baseDir, "Configuration", "Contexts.csv");
        if (File.Exists(configPath))
        {
            string[] myData = File.ReadAllLines(configPath);
            LoadTask(myData, "Nan");
        }
    }

    // Source - https://stackoverflow.com/a/6008639
    // Posted by Thomas Levesque, modified by community. See post 'Timeline' for change history
    // Retrieved 2026-04-19, License - CC BY-SA 3.0

    public static ImageSource? GetIcon(string fileName)
    {
        if (!File.Exists(fileName))
            return null;

        Icon icon = System.Drawing.Icon.ExtractAssociatedIcon(fileName);
        if (icon == null)
            return null;

        return Imaging.CreateBitmapSourceFromHIcon(
            icon.Handle,
            Int32Rect.Empty,
            BitmapSizeOptions.FromEmptyOptions());
    }

    public class FocusTask
    {
        public string TaskName { get; set; }
        public List<string> Whitelist { get; set; } = new List<string>();
        public string Instructions { get; set; }
        public string BrowserIcon { get; set; }
    }

    public void LoadTask(string[] rawData, string activeMemberName)
    {
        List<FocusTask> tasks = new List<FocusTask>();
        foreach (var line in rawData)
        {
            if (line ==
                "Task Type,Safe to have in Taskbar [Executable:Path to Executable;(Next Item and So On (links are just a link))],Task To Do,Browser Icon Path")
            {
                continue;
            }

            FocusTask task = new FocusTask();
            string[] parts = line.Split(',');
            if (parts.Length < 4) return;

            task.TaskName = parts[0];

            string whitelistRaw = parts[1].Trim('[', ']');
            task.Whitelist = whitelistRaw.Split(';').ToList();

            task.Instructions = parts[2];

            task.BrowserIcon = parts[3];

            tasks.Add(task);
        }

        CurrentStickyName = "Someone";
        UpdateUI(tasks);
    }

    private List<FocusTask> _allTasks;

    public void UpdateUI(List<FocusTask> tasks)
    {
        _allTasks = tasks;
        
        var selector = new Choose_A_Task(_allTasks);
        MainContentFrame.Content = selector;
        MainContentFrame.Visibility = Visibility.Visible;

        selector.OnTaskConfirmed += (task, name) => 
        {
            UpdateRelev(task, name);
        };
    }

    public void UpdateRelev(FocusTask task, string activeMemberName)
    {
        CurrentStickyTask = task;
        CurrentStickyName = activeMemberName;
        
        WhitelistIcons.Children.Clear();

        AddSeparator();

        Button configBtn = new Button
        {
            Background = System.Windows.Media.Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            Margin = new Thickness(10, 0, 10, 0)
        };
        configBtn.Content = new TextBlock
        {
            Text = "⚙ Configuration",
            Foreground = System.Windows.Media.Brushes.LightBlue,
            VerticalAlignment = VerticalAlignment.Center
        };
        configBtn.Click += SwitchUser_Click;

        WhitelistIcons.Children.Add(configBtn);

        InstructionsTitle.Text = "Your Task: " + task.TaskName.Replace("%PreficedToBeCalled%", activeMemberName);
        InstructionsTextBlock.Text = task.Instructions.Replace("%PreficedToBeCalled%", activeMemberName);

        AddSeparator();

        // Build the Whitelist Tabs
        foreach (var item in task.Whitelist)
        {
            if (string.IsNullOrWhiteSpace(item)) continue;
            if (item.Contains("http")) AddWebTab(item, task.BrowserIcon);
            else if (item.Contains(':')) AddAppTab(item);
            AddSeparator();
        }

        // Default view: Show the first whitelisted item or a placeholder
        MainContentFrame.Content = new TextBlock 
        { 
            Text = "Select a tool from the bar to begin.", 
            Foreground = System.Windows.Media.Brushes.White, 
            FontSize = 24, 
            HorizontalAlignment = HorizontalAlignment.Center, 
            VerticalAlignment = VerticalAlignment.Center 
        };
    }

    private void AddSeparator()
    {
        WhitelistIcons.Children.Add(new Separator
        {
            Background = System.Windows.Media.Brushes.White,
            Width = 2,
            Height = 30,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(5, 0, 5, 0)
        });
    }

    private void AddWebTab(string item, string iconPath)
    {
        int firstColon = item.IndexOf(':');
        string name = item.Substring(0, firstColon);
        string url = item.Substring(firstColon + 1).Trim();

        Button tabButton = CreateTabButton(name, iconPath.Trim('"'));
        tabButton.Click += (s, e) =>
        {
            if (!_viewCache.ContainsKey(url)) _viewCache[url] = new Browser(url, name);
            MainContentFrame.Content = _viewCache[url];
            MainContentFrame.Visibility = Visibility.Visible;
        };
        WhitelistIcons.Children.Add(tabButton);
    }

    private void AddAppTab(string item)
    {
        int firstColon = item.IndexOf(':');
        string name = item.Substring(0, firstColon);
        string path = item.Substring(firstColon + 1).Trim('"');

        Button appButton = CreateTabButton(name, path);
        appButton.Click += (s, e) =>
        {
            // Clear content first to force a UI reset
            MainContentFrame.Content = null;

            // Use a slight delay to let WPF process the 'null' before adding the new App
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!_viewCache.ContainsKey(path)) 
                    _viewCache[path] = new Apps(path, name);

                MainContentFrame.Content = _viewCache[path];
                MainContentFrame.Visibility = Visibility.Visible;
            }), System.Windows.Threading.DispatcherPriority.Background);
        };
        WhitelistIcons.Children.Add(appButton);
    }

    private Button CreateTabButton(string text, string iconPath)
    {
        Button btn = new Button
            { Background = System.Windows.Media.Brushes.Transparent, BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
        StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(new System.Windows.Controls.Image
            { Source = GetIcon(iconPath), Width = 28, Height = 28, Margin = new Thickness(5, 0, 5, 0) });
        sp.Children.Add(new TextBlock
            { Text = text, Foreground = System.Windows.Media.Brushes.White, VerticalAlignment = VerticalAlignment.Center });
        btn.Content = sp;
        return btn;
    }
}