using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Lockdown_and_Focus;

public partial class Apps : UserControl
{
    public Process _childProcess;
    public IntPtr _appHandle;
    private System.Windows.Threading.DispatcherTimer _focusWatcher;

    public Apps(string path, string title)
    {
        InitializeComponent();
        Title.Text = title;
        this.Unloaded += Apps_Unloaded;
        this.Loaded += Apps_Loaded;
        this.SizeChanged += (s, e) => UpdateChildPosition(); 
        this.GotFocus += (s, e) => {
            if (_appHandle != IntPtr.Zero) {
                WindowHostingHelper.SetFocus(_appHandle);
            }
        };
        HostApplication(path);
        StartFocusWatcher();
    }
    
    public void GiveFocus()
    {
        // 1. Focus the WPF UserControl first
        this.Focus();
        Keyboard.Focus(this);

        if (_appHandle != IntPtr.Zero)
        {
            // 2. Attach thread input to allow seamless focus transfer
            uint targetThread = WindowHostingHelper.GetWindowThreadProcessId(_appHandle, IntPtr.Zero);
            uint currentThread = (uint)AppDomain.GetCurrentThreadId(); // Or use P/Invoke GetCurrentThreadId

            WindowHostingHelper.AttachThreadInput(currentThread, targetThread, true);
        
            // 3. Set Win32 Focus
            WindowHostingHelper.SetForegroundWindow(_appHandle);
            WindowHostingHelper.SetFocus(_appHandle);
        
            // 4. Detach
            WindowHostingHelper.AttachThreadInput(currentThread, targetThread, false);
        }
    }
    
    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        GiveFocus();
    }
    
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        this.Focus();
        if (_appHandle != IntPtr.Zero)
        {
            WindowHostingHelper.SetForegroundWindow(_appHandle);
            WindowHostingHelper.SetFocus(_appHandle);
        }
    }
    
    private void StartFocusWatcher()
    {
        _focusWatcher = new System.Windows.Threading.DispatcherTimer();
        _focusWatcher.Interval = TimeSpan.FromMilliseconds(150);
        _focusWatcher.Tick += (s, e) =>
        {
            var mainWin = Window.GetWindow(this) as MainWindow;
            if (mainWin == null || mainWin.IsSwitchingTabs) return; // DON'T fight the tab switch

            if (_appHandle == IntPtr.Zero) return;

            // Check if mouse is pressed over our child window
            if (Mouse.LeftButton == MouseButtonState.Pressed)
            {
                WindowHostingHelper.POINT p;
                WindowHostingHelper.GetCursorPos(out p);
                IntPtr hWndUnderMouse = WindowHostingHelper.WindowFromPoint(p);

                // If the user clicked the child, ensure WPF knows we are focused
                if (hWndUnderMouse == _appHandle && !this.IsFocused)
                {
                    this.Focus();
                }
            }
        };
        _focusWatcher.Start();
    }
    
    private void SetupEvents()
    {
        this.Unloaded += Apps_Unloaded;
        this.Loaded += Apps_Loaded;
        this.SizeChanged += (s, e) => UpdateChildPosition();
    }

    private void AttachExistingHandle()
    {
        var helper = new WindowInteropHelper(Window.GetWindow(this));
        WindowHostingHelper.SetParent(_appHandle, helper.Handle);
        int style = WindowHostingHelper.GetWindowLong(_appHandle, WindowHostingHelper.GWL_STYLE);
        WindowHostingHelper.SetWindowLong(_appHandle, WindowHostingHelper.GWL_STYLE, (style | 0x40000000) & ~0x00C00000);
        UpdateChildPosition();
    }

    public async void HostApplication(string path)
    {
        try
        {
            string procName = Path.GetFileNameWithoutExtension(path);
            Process targetProc = Process.GetProcessesByName(procName).FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);

            if (targetProc == null)
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }

            IntPtr foundHandle = IntPtr.Zero;
            for (int i = 0; i < 60; i++) // 10-ish seconds
            {
                await Task.Delay(200);
                targetProc = Process.GetProcessesByName(procName).FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
                if (targetProc != null)
                {
                    foundHandle = targetProc.MainWindowHandle;
                    _childProcess = targetProc;
                    break;
                }
            }

            if (foundHandle == IntPtr.Zero) return;
            _appHandle = foundHandle;

            var helper = new WindowInteropHelper(Window.GetWindow(this));
            WindowHostingHelper.SetParent(_appHandle, helper.Handle);

            int style = WindowHostingHelper.GetWindowLong(_appHandle, WindowHostingHelper.GWL_STYLE);
            WindowHostingHelper.SetWindowLong(_appHandle, WindowHostingHelper.GWL_STYLE, (style | 0x40000000) & ~0x00C00000);

            UpdateChildPosition();
            
            IntPtr hMenu = WindowHostingHelper.GetSystemMenu(_appHandle, false);
            if (hMenu != IntPtr.Zero)
            {
                WindowHostingHelper.DeleteMenu(hMenu, WindowHostingHelper.SC_CLOSE, WindowHostingHelper.MF_BYCOMMAND);
            }
        }
        catch (Exception ex) { Title.Text = "Error: " + ex.Message; }
    }

    public void UpdateChildPosition()
    {
        if (_appHandle == IntPtr.Zero) return;

        // Use the 'StandinApplication' (the border/grid inside your Apps.xaml)
        // to get the exact coordinates where the app should sit.
        Visual visual = this; 
        HwndSource source = (HwndSource)PresentationSource.FromVisual(visual);
        if (source == null) return;

        Point relativePoint = StandinApplication.TransformToAncestor(Window.GetWindow(this))
            .Transform(new Point(0, 0));

        // Convert WPF points to Screen Pixels
        Point screenPoint = source.RootVisual.PointToScreen(relativePoint);

        WindowHostingHelper.MoveWindow(
            _appHandle, 
            (int)screenPoint.X, 
            (int)screenPoint.Y, 
            (int)(StandinApplication.ActualWidth), 
            (int)(StandinApplication.ActualHeight), 
            true);
    }
    
    public void Apps_Loaded(object sender, RoutedEventArgs e)
    {
        if (_appHandle != IntPtr.Zero)
        {
            var helper = new WindowInteropHelper(Window.GetWindow(this));
            WindowHostingHelper.SetParent(_appHandle, helper.Handle);
        
            // Explicitly show the window
            WindowHostingHelper.ShowWindow(_appHandle, WindowHostingHelper.SW_SHOW);
        
            UpdateChildPosition();
        }
    }

    public void Apps_Unloaded(object sender, RoutedEventArgs e)
    {
        if (_appHandle != IntPtr.Zero)
        {
            // 1. Hide it immediately so it can't block mouse clicks
            WindowHostingHelper.ShowWindow(_appHandle, 0); // 0 = SW_HIDE

            // 2. Detach it from WPF
            WindowHostingHelper.SetParent(_appHandle, IntPtr.Zero);

            // 3. Reset styles to a standard window so it doesn't glitch
            // WS_OVERLAPPEDWINDOW = 0x00CF0000
            WindowHostingHelper.SetWindowLong(_appHandle, WindowHostingHelper.GWL_STYLE, 0x00CF0000);
        }
    }
}