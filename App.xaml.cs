using System.Configuration;
using System.Data;
using System.Windows;
using Application = System.Windows.Application;

namespace Lockdown_and_Focus;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        WorkspaceIcons.RegisterDefaults();
        WorkspaceVerticalScroll.Register();
        WorkspaceTextEditors.Register();
        base.OnStartup(e);
    }
    
    
}