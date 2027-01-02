using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Presentation;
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
    /// <summary>Registers workspace icons and input behaviors before normal WPF startup.</summary>
    /// <param name="e">Application startup event arguments.</param>
    protected override void OnStartup(StartupEventArgs e)
    {
        WorkspaceIcons.RegisterDefaults();
        WorkspaceVerticalScroll.Register();
        WorkspaceTextEditors.Register();
        MarkdownField.Register();
        base.OnStartup(e);
    }
    
    
}