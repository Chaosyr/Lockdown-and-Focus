using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>Reviews and deletes explicitly saved local session summaries.</summary>
internal sealed class FocusHistoryWindow : Window
{
    /// <summary>Creates a history viewer without creating new records.</summary>
    /// <param name="store">Local history store.</param>
    internal FocusHistoryWindow(FocusLocalStore store)
    {
        Title = "Local focus history";
        Width = 840;
        Height = 540;
        MinWidth = 360;
        MinHeight = 280;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        var root = new DockPanel { Margin = new Thickness(16) };
        var header = new StackPanel();
        header.Children.Add(new TextBlock { Text = "Session history", FontSize = 24, FontWeight = FontWeights.SemiBold });
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12) };
        header.Children.Add(status);
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);
        var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var clear = new Button { Content = "Delete history…", Margin = new Thickness(0, 6, 8, 0) };
        var close = new Button { Content = "Close", IsCancel = true, Margin = new Thickness(0, 6, 0, 0) };
        footer.Children.Add(clear);
        footer.Children.Add(close);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        var list = new ListBox { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        root.Children.Add(list);

        void Refresh()
        {
            try
            {
                var (records, skipped) = store.Read();
                list.ItemsSource = records.Select(record =>
                    $"{record.Task} · {record.Ended.ToLocalTime():g}\n" +
                    $"Elapsed {TimeSpan.FromSeconds(record.ElapsedSeconds):g} · Breaks {record.BreakCount} ({TimeSpan.FromSeconds(record.BreakSeconds):g})\n" +
                     $"Progress {record.Completed}/{record.Target} {record.Unit} · Checklist {record.CompletedSteps}/{record.Steps} · {record.Outcome}").ToArray();
                status.Text = $"{records.Length} recent summaries. {skipped} unreadable files skipped. History stays on this device.";
            }
            catch (Exception exception)
            {
                status.Text = "Could not read history: " + exception.Message;
            }
        }
        clear.Click += (_, _) =>
        {
            if (!FocusDialog.Confirm(this, "Delete all stored session summaries? Reusable checklists will remain.", "Delete local history"))
                return;
            try { store.ClearHistory(); Refresh(); }
            catch (Exception exception) { status.Text = "Could not delete history: " + exception.Message; }
        };
        close.Click += (_, _) => Close();
        Content = root;
        Refresh();
    }
}
