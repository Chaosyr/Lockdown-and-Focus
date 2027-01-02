using Lockdown_and_Focus.Presentation;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

namespace Lockdown_and_Focus;

public partial class Browser
{
    /// <summary>Recognizes the displayed upstream extension name; this is not a signature or authenticity check.</summary>
    private static bool IsUBlockName(string name) => name.Equals("uBlock Origin", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("uBlock Origin Lite", StringComparison.OrdinalIgnoreCase) || name.Equals("uBO Lite", StringComparison.OrdinalIgnoreCase);

    /// <summary>Installs a deliberately selected local unpacked extension and exposes its profile-wide lifecycle.</summary>
    private void AdExtension_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || Browse.CoreWebView2 is not { } core) return;
        var profile = core.Profile;
        var dialog = new Window { Title = "uBlock Origin integration", Width = 620, Height = 560, MinWidth = 350, MinHeight = 300 };
        var heading = WorkspaceDialog.Heading("uBlock Origin integration", "List",
            "Use a trusted official unpacked Chromium release. uBlock Origin Lite (Manifest V3) is recommended; original uBlock Origin requires compatible Manifest V2 support. Extensions may read or modify websites across this shared profile. No automatic download or authenticity check is performed.");
        var links = new TextBox { Text = "https://github.com/uBlockOrigin/uBOL-home/releases\nhttps://github.com/gorhill/uBlock/releases",
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        var panel = new StackPanel();
        panel.Children.Add(new Label { Content = "Official upstream release links", Target = links });
        panel.Children.Add(links);
        var list = new ListBox { Height = 120, Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(list);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        var footer = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(status);
        var controls = WorkspaceDialog.Actions();
        footer.Children.Add(controls);
        bool busy = false, closed = false;
        dialog.Closed += (_, _) => closed = true;
        CoreWebView2BrowserExtension? Selected() => (list.SelectedItem as ListBoxItem)?.Tag as CoreWebView2BrowserExtension;
        async Task Run(Func<Task> operation)
        {
            if (busy || closed || disposed) return;
            busy = true;
            controls.IsEnabled = false;
            status.Text = "Working…";
            try { await operation(); }
            catch (Exception exception) { if (!closed) status.Text = "Extension operation unavailable: " + exception.Message; }
            finally { busy = false; if (!closed) controls.IsEnabled = true; }
        }
        async Task Refresh()
        {
            string? previous = Selected()?.Id;
            var extensions = await profile.GetBrowserExtensionsAsync();
            if (closed || disposed) return;
            list.Items.Clear();
            foreach (var extension in extensions)
            {
                var row = new ListBoxItem { Content = extension.Name + (extension.IsEnabled ? " · Enabled" : " · Disabled"), Tag = extension };
                list.Items.Add(row);
                if (extension.Id == previous) list.SelectedItem = row;
            }
            status.Text = list.Items.Count == 0 ? "No installed profile extensions." :
                "Extensions apply across all embedded tabs. Built-in filtering is controlled separately.";
        }
        void Add(string title, Func<Task> action)
        {
            var button = new Button { Content = title, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
            WorkspaceIcons.SetGlyph(button, WorkspaceIcons.ForLabel(title));
            button.Click += async (_, _) => await Run(action);
            controls.Children.Add(button);
        }
        Add("Install unpacked release…", async () =>
        {
            var file = new Microsoft.Win32.OpenFileDialog { Filter = "Extension manifest (manifest.json)|manifest.json", FileName = "manifest.json" };
            if (file.ShowDialog(dialog) != true || closed || disposed) return;
            if (!Path.GetFileName(file.FileName).Equals("manifest.json", StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Select the extracted extension's manifest.json.");
            using var stream = File.OpenRead(file.FileName);
            using var manifest = JsonDocument.Parse(stream);
            var root = manifest.RootElement;
            string name = root.GetProperty("name").GetString() ?? "";
            int version = root.GetProperty("manifest_version").GetInt32();
            // Chromium localization replaces manifest message tokens at install time.
            if ((!IsUBlockName(name) && !name.StartsWith("__MSG_", StringComparison.Ordinal)) || version is not (2 or 3))
                throw new FormatException("Select a Chromium uBlock Origin or Lite release. This check does not establish authenticity.");
            if (MessageBox.Show(dialog, "Install this local extension into every embedded browser tab? Only continue if you obtained it from the trusted upstream project. Keep its folder in place.", "Install browser extension", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            var extension = await profile.AddBrowserExtensionAsync(Path.GetDirectoryName(file.FileName)!);
            if (!IsUBlockName(extension.Name))
            {
                await extension.RemoveAsync();
                throw new FormatException("The installed extension did not report a recognized uBlock name and was removed.");
            }
            await Refresh();
        });
        Add("Enable / disable", async () =>
        {
            if (Selected() is { } extension)
            {
                await extension.EnableAsync(!extension.IsEnabled);
                await Refresh();
            }
        });
        Add("Remove selected…", async () =>
        {
            if (Selected() is { } extension && MessageBox.Show(dialog, "Remove " + extension.Name + " from the shared embedded browser profile?", "Remove extension", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            {
                await extension.RemoveAsync();
                await Refresh();
            }
        });
        Add("Refresh", Refresh);
        panel.Children.Add(new TextBlock { Text = "The embedded browser does not currently provide the extension's toolbar popup or settings dashboard. Use built-in filtering on sites requiring per-site exceptions; disable the extension separately if a page fails. Reload manually after changes.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) });
        var closeActions = WorkspaceDialog.Actions();
        WorkspacePicker.Action(closeActions, "Copy release links", "Copy", () => WorkspacePicker.CopyText(links.Text, message => status.Text = message));
        WorkspacePicker.Action(closeActions, "Done", "Check", () => dialog.DialogResult = false).IsCancel = true;
        footer.Children.Add(closeActions);
        dialog.Content = WorkspaceDialog.Form(heading, panel, footer);
        dialog.Loaded += async (_, _) => await Run(Refresh);
        WorkspaceDialog.Show(dialog, owner);
    }
}
