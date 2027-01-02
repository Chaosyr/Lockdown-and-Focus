using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Input;

namespace Lockdown_and_Focus.Markdown;

/// <summary>Separates authored Markdown from the text displayed by a compact WPF label.</summary>
public static class MarkdownField
{
    /// <summary>Raw Markdown, including any delimiters removed by the presentation.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.RegisterAttached(
        "Source", typeof(string), typeof(MarkdownField), new PropertyMetadata(null, Render));

    /// <summary>Reads the original source for copying and persistence.</summary>
    /// <param name="target">Label with an authored value.</param>
    /// <returns>The unformatted source, or plain label text if never projected.</returns>
    public static string GetSource(TextBlock target) => (string?)target.GetValue(SourceProperty) ?? target.Text;

    /// <summary>Updates a label only when its source changes, including during dashboard timer ticks.</summary>
    /// <param name="target">Display-only label.</param>
    /// <param name="value">Authored text to preserve exactly.</param>
    public static void SetSource(TextBlock target, string value) => target.SetValue(SourceProperty, value);

    /// <summary>Creates a wrapping label without modifying the record supplying the text.</summary>
    /// <param name="source">Original text.</param>
    /// <returns>The formatted reading surface.</returns>
    internal static TextBlock Label(string source)
    {
        var label = new TextBlock { TextWrapping = TextWrapping.Wrap };
        SetSource(label, source);
        return label;
    }

    /// <summary>Replaces the projection, including any previous spoiler state, when the source changes.</summary>
    /// <param name="sender">A compact label.</param>
    /// <param name="args">Updated source property.</param>
    private static void Render(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is TextBlock label)
            NotebookMarkdown.RenderLabel(label, args.NewValue as string ?? "");
    }

    /// <summary>Shows a live local rendering only while the optional preview is expanded.</summary>
    /// <param name="field">Source editor, still responsible for its own save and cancel behavior.</param>
    /// <returns>Folded preview with a short delay for typing.</returns>
    internal static Expander DraftPreview(TextBox field)
    {
        var view = new FlowDocumentScrollViewer { IsToolBarVisible = false, MaxHeight = 260, MinHeight = 64 };
        var preview = WorkspaceDialog.Details("Markdown preview", view);
        var delay = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(200) };
        void Refresh()
        {
            delay.Stop();
            if (preview.IsExpanded && preview.IsVisible) view.Document = NotebookMarkdown.Render(field.Text);
        }
        field.TextChanged += (_, _) =>
        {
            if (!preview.IsExpanded || !preview.IsVisible) return;
            delay.Stop();
            delay.Start();
        };
        delay.Tick += (_, _) => Refresh();
        preview.IsVisibleChanged += (_, _) => Refresh();
        preview.Expanded += (_, _) => Refresh();
        preview.Collapsed += (_, _) => { delay.Stop(); view.Document = null; };
        preview.Unloaded += (_, _) => delay.Stop();
        return preview;
    }

    /// <summary>Installs the shared field menu once. Literal values keep their own validators and bindings.</summary>
    internal static void Register()
    {
        EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler(OnOpened));
        EventManager.RegisterClassHandler(typeof(TextBox), UIElement.PreviewKeyDownEvent, new KeyEventHandler(OnKey));
    }

    /// <summary>Extends existing native menus without replacing spelling or clipboard commands.</summary>
    /// <param name="sender">Menu opened by an editor.</param>
    /// <param name="args">Menu event.</param>
    private static void OnOpened(object sender, RoutedEventArgs args)
    {
        if (sender is not ContextMenu { PlacementTarget: TextBox { IsReadOnly: false } field, ItemsSource: null } menu ||
            menu.Items.OfType<MenuItem>().Any(item => Equals(item.Header, "Markdown formatting"))) return;
        var group = Commands(field);
        menu.Items.Add(group);
        void Remove(object sender, RoutedEventArgs args)
        {
            menu.Closed -= Remove;
            if (menu.ItemsSource is null) menu.Items.Remove(group);
        }
        menu.Closed += Remove;
    }

    /// <summary>Provides a keyboard route even when an editor constructs its own menu on demand.</summary>
    /// <param name="sender">Editable source field.</param>
    /// <param name="args">Keyboard gesture.</param>
    private static void OnKey(object sender, KeyEventArgs args)
    {
        if (sender is not TextBox { IsReadOnly: false } field ||
            Keyboard.Modifiers != (ModifierKeys.Control | ModifierKeys.Shift) || args.Key != Key.Space) return;
        var menu = new ContextMenu { PlacementTarget = field, Placement = PlacementMode.Bottom };
        menu.Items.Add(Commands(field));
        args.Handled = true;
        menu.IsOpen = true;
    }

    /// <summary>Builds commands against the source field, preserving selection and native undo.</summary>
    /// <param name="field">Current draft.</param>
    /// <returns>Formatting and preview group.</returns>
    private static MenuItem Commands(TextBox field)
    {
        var menu = WorkspaceTextEditors.FormattingMenu(operation =>
        {
            if (!field.IsEnabled || field.IsReadOnly) return;
            WorkspaceTextEditors.Format(field, operation);
            field.Focus();
        });
        if (field.AcceptsReturn)
        {
            var edits = WorkspacePicker.MenuGroup(menu, "Edit selected lines", "Edit");
            foreach (var (label, actions) in DraftLines.Groups)
            {
                var group = WorkspacePicker.MenuGroup(edits, label, "List");
                foreach (string action in actions)
                    WorkspacePicker.MenuAction(group, action + "…", () => ReviewEdit(field, action), field.SelectionLength > 0,
                        "Edit", "Select some text first.");
            }
        }
        var preview = new MenuItem { Header = "Preview Markdown…" };
        preview.Click += (_, _) =>
        {
            var view = new FlowDocumentScrollViewer
            {
                Document = NotebookMarkdown.Render(field.Text),
                IsToolBarVisible = false,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            var dialog = new Window { Title = "Markdown preview", Width = 680, Height = 480, MinWidth = 300, MinHeight = 220 };
            var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
            var close = new Button { Content = "Back to editing", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right };
            root.Children.Add(WorkspaceDialog.Band(close, Dock.Bottom));
            root.Children.Add(view);
            dialog.Content = root;
            WorkspaceDialog.Show(dialog, Window.GetWindow(field));
            field.Focus();
        };
        menu.Items.Insert(0, preview);
        menu.Items.Insert(1, new Separator());
        return menu;
    }

    /// <summary>Gives multiline edits an explicit before/after review and a single native Undo operation.</summary>
    /// <param name="field">Source editor, checked again when returning from the modal preview.</param>
    /// <param name="action">Operation requested on the selected substring.</param>
    private static void ReviewEdit(TextBox field, string action)
    {
        var owner = Window.GetWindow(field);
        int start = field.SelectionStart;
        string original = field.Text;
        string before = field.SelectedText;
        if (owner is null || before.Length == 0) return;
        string after = DraftLines.Prepare(before, action);
        var dialog = new Window { Title = action, Width = 670, Height = 540 };
        var body = new StackPanel();
        void ShowSource(string label, string value)
        {
            var source = new TextBox { IsReadOnly = true, Text = value, MaxHeight = 185, MinHeight = 50,
                TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            body.Children.Add(new Label { Content = label, Target = source });
            body.Children.Add(source);
        }
        if (before != after) ShowSource("Selected source", before);
        bool noMatches = DraftLines.MissingMatches(action, after);
        if (noMatches)
            body.Children.Add(new TextBlock { Text = "No matching lines. Your selection will stay as it is.", TextWrapping = TextWrapping.Wrap });
        else
            ShowSource(before == after ? "No change" : after.Length == 0 ? "This removes the entire selection" : "Proposed source", after);
        var actions = WorkspaceDialog.Actions();
        WorkspacePicker.Action(actions, "Apply to selection", "Check", () => dialog.DialogResult = true).IsEnabled = !noMatches && before != after;
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(action, "Edit"), body, actions);
        if (WorkspaceDialog.Show(dialog, owner) != true || field.Text != original || !field.IsEnabled || field.IsReadOnly) return;
        field.BeginChange();
        try
        {
            field.Select(start, before.Length);
            field.SelectedText = after;
            field.Select(start, after.Length);
        }
        finally { field.EndChange(); }
        field.Focus();
    }
}
