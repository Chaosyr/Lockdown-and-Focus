using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class Browser : UserControl
{
    public bool _isDarkModeEnabled = true;
    
    public Browser(string url, string title)
    {
        InitializeComponent();
        Title.Text = title;
        InitializeBrowser(url);
    }
    
    public void GiveFocus()
    {
        this.Focus();
        if (Browse.IsInitialized)
        {
            Browse.Focus();
        }
    }

    public async void InitializeBrowser(string url)
    {
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string cachePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LockdownAndFocus_Cache");
            var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, cachePath);
            await Browse.EnsureCoreWebView2Async(env);
            Browse.CoreWebView2.Profile.PreferredTrackingPreventionLevel = Microsoft.Web.WebView2.Core.CoreWebView2TrackingPreventionLevel.Basic;
            Browse.CoreWebView2.Profile.AreWebViewScriptApisEnabledForServiceWorkers = true;
            Browse.CoreWebView2.Profile.PreferredColorScheme = Microsoft.Web.WebView2.Core.CoreWebView2PreferredColorScheme.Dark;
            
            Browse.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;

            Browse.CoreWebView2.NewWindowRequested += (s, e) => 
            {
                // Block the actual popup window from opening
                e.Handled = true;

                // Find the MainWindow instance
                var mainWin = Application.Current.MainWindow as MainWindow;
                if (mainWin != null)
                {
                    // Call the refactored method to create a new tab in the bar
                    mainWin.Dispatcher.Invoke(() => 
                    {
                        mainWin.CreateTemporaryTab(e.Uri, "New Tab");
                    });
                }
            };

            Browse.CoreWebView2.DocumentTitleChanged += (sender, args) =>
            {
                Title.Text = Browse.CoreWebView2.DocumentTitle;
            };
            
            Browse.CoreWebView2.IsMuted = false;
            Browse.Visibility = Visibility.Visible;

            Browse.NavigationCompleted += (s, e) => {
                Browse.Focus();
            };

            Browse.Source = new Uri(url);
        }catch (Exception ex) {
            System.Diagnostics.Debug.WriteLine($"WebView2 Init Failed: {ex.Message}");
        }
    }
}