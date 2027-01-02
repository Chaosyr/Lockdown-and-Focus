using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Settings;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace Lockdown_and_Focus.Markdown;

/// <summary>Bounded Markdown draft editor for capture, parking and temporary notes.</summary>
/// <remarks>Shares notebook formatting, inert rendering, typography and local spelling; the caller alone accepts the draft.</remarks>
internal sealed class WorkspaceMarkdownEditor : DockPanel
{
    /// <summary>Canonical editable Markdown for the isolated draft.</summary>
    internal TextBox Source { get; }

    /// <summary>Creates an editor with optional preview and background spelling on immutable viewport snapshots.</summary>
    internal WorkspaceMarkdownEditor(string text, string name, WorkspacePreferences preferences, WorkspaceTypography typography,
        Func<(HashSet<string> Personal, HashSet<string> Ignored)>? vocabulary = null,
        Action<string>? accept = null, Action<string>? ignore = null, Action<TextBox>? insertCharacter = null)
    {
        Source = new TextBox { Text = text, AcceptsReturn = true, UndoLimit = -1, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalContentAlignment = VerticalAlignment.Top, Padding = new Thickness(8),
            FontSize = preferences.NotebookFontSize, FontFamily = WorkspaceFonts.Resolve(typography.Source),
            IsInactiveSelectionHighlightEnabled = true };
        Source.SetResourceReference(Control.BackgroundProperty, "WorkspaceHeaderBrush");
        Source.SetResourceReference(Control.ForegroundProperty, "WorkspaceTextBrush");
        Source.SetResourceReference(TextBoxBase.CaretBrushProperty, "WorkspaceTextBrush");
        System.Windows.Automation.AutomationProperties.SetName(Source, name);
        System.Windows.Automation.AutomationProperties.SetHelpText(Source, "Edit this isolated Markdown draft. Formatting, spelling and preview never change saved task data; the caller accepts or cancels the draft. Press Ctrl+F to find and Escape to leave find.");
        WorkspaceTextEditors.AttachMarkerCaret(Source);
        void Format(string operation) { WorkspaceTextEditors.Format(Source, operation); Source.Focus(); }
        WorkspaceTextEditors.AttachSelectionToolbar(Source, () => Source.SelectionLength > 0, Format);

        var header = new StackPanel();
        var tools = new WrapPanel();
        header.Children.Add(tools);
        var format = WorkspacePicker.Action(tools, "Markdown", "Edit", () => { });
        format.ToolTip = "Open formatting actions for the selected draft text.";
        System.Windows.Automation.AutomationProperties.SetName(format, "Markdown formatting");
        System.Windows.Automation.AutomationProperties.SetHelpText(format, "Open formatting actions for the selected draft text. Formatting changes stay in this draft until the caller accepts it.");
        var formatting = new ContextMenu { PlacementTarget = format, Placement = PlacementMode.Bottom };
        formatting.Items.Add(WorkspaceTextEditors.FormattingMenu(Format));
        format.Click += (_, _) => formatting.IsOpen = true;
        var undo = WorkspacePicker.Action(tools, "Undo", "Undo", () => { if (Source.CanUndo) Source.Undo(); Source.Focus(); });
        var redo = WorkspacePicker.Action(tools, "Redo", "Redo", () => { if (Source.CanRedo) Source.Redo(); Source.Focus(); });
        var showPreview = new CheckBox { Content = "Preview", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0),
            ToolTip = "Show a read-only Markdown preview. At narrow widths the source stays visible beside it." };
        System.Windows.Automation.AutomationProperties.SetName(showPreview, "Show rendered Markdown preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(showPreview, "Shows a read-only rendering of this draft without editing its Markdown source. At narrow widths the source remains visible with the preview.");
        tools.Children.Add(showPreview);
        Button? characters = null;
        if (insertCharacter is not null)
        {
            characters = WorkspacePicker.Action(tools, "Emoji & symbols", "Emoji", () => insertCharacter(Source));
            characters.ToolTip = "Insert a character into this draft at the caret.";
            System.Windows.Automation.AutomationProperties.SetName(characters, "Insert emoji or symbol into draft");
            System.Windows.Automation.AutomationProperties.SetHelpText(characters, "Opens the local character picker and inserts at the current draft caret. Available when the Markdown source is visible.");
        }
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(feedback, "Draft editor status");
        System.Windows.Automation.AutomationProperties.SetHelpText(feedback, "Reports copy, find, preview and editor feedback for this draft. Nothing here is saved automatically.");
        var copyMarkdown = WorkspacePicker.Action(tools, "Copy Markdown", "Copy", () => WorkspacePicker.CopyText(Source.Text, message => feedback.Text = message, "draft Markdown"));
        System.Windows.Automation.AutomationProperties.SetName(copyMarkdown, "Copy draft Markdown");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyMarkdown, "Copies the exact Markdown draft to the clipboard without changing or accepting it.");
        var findPanel = new DockPanel { Visibility = Visibility.Collapsed };
        var query = new TextBox { MinWidth = 60 };
        System.Windows.Automation.AutomationProperties.SetName(query, "Find in this draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(query, "Find literal text in the draft. Enter moves to the next match, Shift+Enter to the previous match, and Escape closes find and returns to the draft.");
        query.ToolTip = "Find literal text. Enter next, Shift+Enter previous, Escape returns to the draft.";
        var findActions = new WrapPanel();
        SetDock(findActions, Dock.Right);
        findPanel.Children.Add(findActions);
        findPanel.Children.Add(query);
        header.Children.Add(findPanel);
        void Find(bool previous)
        {
            int index = NotebookMarkup.Find(Source.Text, query.Text, Source.SelectionStart, Source.SelectionLength, previous);
            if (index < 0) { feedback.Text = query.Text.Length == 0 ? "Enter a search term." : "No matches."; return; }
            showPreview.IsChecked = false;
            Source.Select(index, query.Text.Length);
            int line = Source.GetLineIndexFromCharacterIndex(index);
            if (line >= 0) Source.ScrollToLine(line);
            Source.Focus();
            feedback.Text = "Match selected.";
        }
        var previousFind = WorkspacePicker.Action(findActions, "Previous", "Back", () => Find(true));
        var nextFind = WorkspacePicker.Action(findActions, "Next", "Forward", () => Find(false));
        System.Windows.Automation.AutomationProperties.SetName(previousFind, "Find previous match in draft");
        System.Windows.Automation.AutomationProperties.SetName(nextFind, "Find next match in draft");
        foreach (var button in new[] { previousFind, nextFind })
            System.Windows.Automation.AutomationProperties.SetHelpText(button, "Find literal text in the draft. Enter a search term first; Shift+Enter searches backward.");
        void UpdateFindState()
        {
            bool hasTerm = query.Text.Length > 0;
            WorkspacePicker.SetActionState(previousFind, hasTerm, "Find the previous match in the draft.", "Enter a search term first.");
            WorkspacePicker.SetActionState(nextFind, hasTerm, "Find the next match in the draft.", "Enter a search term first.");
        }
        query.TextChanged += (_, _) => UpdateFindState();
        UpdateFindState();
        void OpenFind()
        {
            findPanel.Visibility = Visibility.Visible;
            feedback.Text = "Find open. Enter searches forward, Shift+Enter backward, and Escape returns to the draft.";
            query.Focus();
            query.SelectAll();
            UpdateFindState();
        }
        WorkspacePicker.Action(tools, "Find", "Search", () =>
        {
            if (findPanel.Visibility == Visibility.Visible)
            {
                findPanel.Visibility = Visibility.Collapsed;
                feedback.Text = "Find closed. Editing returned to the draft.";
                Source.Focus();
            }
            else OpenFind();
        });
        query.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter) { Find(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)); args.Handled = true; }
            else if (args.Key == Key.Escape)
            {
                findPanel.Visibility = Visibility.Collapsed;
                feedback.Text = "Find closed. Editing returned to the draft.";
                Source.Focus();
                args.Handled = true;
            }
        };
        SetDock(header, Dock.Top);
        Children.Add(header);
        var footer = new StackPanel();
        var counts = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(counts, "Draft character and selection count");
        System.Windows.Automation.AutomationProperties.SetHelpText(counts, "Reports the number of characters in this draft and the selected character count. This is not a saved task count.");
        footer.Children.Add(counts);
        footer.Children.Add(feedback);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        SetDock(footer, Dock.Bottom);
        Children.Add(footer);
        var preview = new FlowDocumentScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            IsToolBarVisible = false, Zoom = preferences.NotebookPreviewZoom, MinZoom = 50, MaxZoom = 250 };
        System.Windows.Automation.AutomationProperties.SetName(preview, "Rendered Markdown preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(preview, "Read-only preview of the current draft. Rendering never edits or accepts the Markdown source.");
        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition());
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0) });
        layout.Children.Add(Source);
        layout.Children.Add(preview);
        Children.Add(layout);
        var renderFonts = preferences.NotebookRenderTypography(typography);
        var refresh = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(450) };
        string? rendered = null;
        void UpdateControls()
        {
            WorkspacePicker.SetActionState(undo, Source.IsVisible && Source.CanUndo, "Undo the last edit in the visible draft.", "Nothing to undo while the Markdown source is hidden or unchanged.");
            WorkspacePicker.SetActionState(redo, Source.IsVisible && Source.CanRedo, "Redo the last undone edit in the visible draft.", "Nothing to redo while the Markdown source is hidden or unchanged.");
            WorkspacePicker.SetActionState(copyMarkdown, Source.Text.Length > 0, "Copy the exact Markdown draft to the clipboard.", "The draft is empty; nothing to copy.");
            counts.Text = $"{Source.Text.Length:N0} UTF-16 characters" +
                (Source.SelectionLength > 0 ? $" · {Source.SelectionLength:N0} selected" : "");
        }
        void Render()
        {
            refresh.Stop();
            UpdateControls();
            if (showPreview.IsChecked != true || rendered == Source.Text) return;
            try { preview.Document = NotebookMarkdown.Render(Source.Text, renderFonts); rendered = Source.Text; }
            catch (Exception exception) { feedback.Text = "Preview unavailable: " + exception.Message; }
        }
        void Reflow()
        {
            bool visible = showPreview.IsChecked == true;
            bool wide = visible && layout.ActualWidth >= 760;
            layout.ColumnDefinitions[1].Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            Grid.SetColumn(preview, wide ? 1 : 0);
            preview.Margin = wide ? new Thickness(8, 0, 0, 0) : new Thickness(0);
            Source.Visibility = !visible || wide ? Visibility.Visible : Visibility.Collapsed;
            preview.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            bool sourceVisible = Source.Visibility == Visibility.Visible;
            WorkspacePicker.SetActionState(format, sourceVisible, "Open formatting actions for the selected draft text.", "Formatting needs the Markdown source visible. Hide the preview or widen the editor.");
            if (characters is not null)
                WorkspacePicker.SetActionState(characters, sourceVisible, "Insert a character into this draft at the caret.", "Character insertion needs the Markdown source visible. Hide the preview or widen the editor.");
            UpdateControls();
        }

        NotebookSpellingWorker? worker = null;
        NotebookSpellingWorker.Request? requested = null;
        NotebookSpellingWorker.Result? result = null;
        NotebookSpellingAdorner? adorner = null;
        AdornerLayer? layer = null;
        var emptyWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pulse = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
        var spellingDelay = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(650) };
        void InvalidateSpelling()
        {
            requested = null; result = null; worker?.Cancel(0);
            adorner?.SetErrors(Array.Empty<(int, int)>());
        }
        void CheckSpelling()
        {
            spellingDelay.Stop();
            if (!preferences.NotebookSpellCheck || !Source.IsLoaded || !Source.IsVisible || Source.Text.Length == 0)
            { InvalidateSpelling(); return; }
            if (adorner is null && AdornerLayer.GetAdornerLayer(Source) is { } current)
            { layer = current; adorner = new NotebookSpellingAdorner(Source); layer.Add(adorner); }
            int first = Source.GetFirstVisibleLineIndex(), last = Source.GetLastVisibleLineIndex();
            if (first < 0 || last < first) return;
            int start = Math.Max(0, Source.GetCharacterIndexFromLineIndex(first));
            int end = last + 1 < Source.LineCount ? Source.GetCharacterIndexFromLineIndex(last + 1) : Source.Text.Length;
            var words = vocabulary?.Invoke() ?? (emptyWords, emptyWords);
            var request = new NotebookSpellingWorker.Request(0, Source.Text, start, end, words.Item1, words.Item2);
            if (requested == request) return;
            InvalidateSpelling();
            requested = request;
            worker ??= new NotebookSpellingWorker();
            worker.Queue(request, completed =>
            {
                if (Dispatcher.HasShutdownStarted) return;
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                {
                    if (!Source.IsLoaded || !Source.IsVisible || !ReferenceEquals(requested, request) || Source.Text != request.Source) return;
                    result = completed;
                    adorner?.SetErrors(completed.Errors);
                }));
            });
        }
        bool AddCorrections(ItemsControl menu, int position)
        {
            var words = vocabulary?.Invoke() ?? (emptyWords, emptyWords);
            if (requested is null || requested.Source != Source.Text || !ReferenceEquals(requested.Personal, words.Item1) ||
                !ReferenceEquals(requested.Ignored, words.Item2)) return false;
            return WorkspaceTextEditors.FillSpellingMenu(menu, Source, position, result, (start, length, replacement) =>
            {
                Source.Select(start, length); Source.SelectedText = replacement; Source.Focus();
            }, word => { accept?.Invoke(word); InvalidateSpelling(); CheckSpelling(); },
                word => { ignore?.Invoke(word); InvalidateSpelling(); CheckSpelling(); });
        }
        WorkspaceTextEditors.AttachSpellingClick(Source, position =>
        {
            var menu = new ContextMenu();
            return AddCorrections(menu, position) ? menu : null;
        });
        Source.ContextMenu = new ContextMenu();
        Source.ContextMenu.Opened += (_, _) =>
        {
            var menu = Source.ContextMenu;
            menu.Items.Clear();
            int position = Source.IsMouseOver ? Source.GetCharacterIndexFromPoint(Mouse.GetPosition(Source), false) : Source.SelectionStart;
            if (position >= 0 && AddCorrections(menu, position)) menu.Items.Add(new Separator());
            foreach (var command in new[] { ApplicationCommands.Undo, ApplicationCommands.Redo, ApplicationCommands.Cut,
                ApplicationCommands.Copy, ApplicationCommands.Paste, ApplicationCommands.SelectAll })
            {
                var item = new MenuItem { Header = command.Text, Command = command, CommandTarget = Source };
                WorkspaceIcons.SetGlyph(item, WorkspaceIcons.ForLabel(command.Text));
                menu.Items.Add(item);
            }
            menu.Items.Add(new Separator());
            menu.Items.Add(WorkspaceTextEditors.FormattingMenu(Format));
            if (insertCharacter is not null)
                WorkspacePicker.MenuAction(menu, "Insert emoji or symbol…", () => insertCharacter(Source), glyph: "Emoji");
        };
        pulse.Tick += (_, _) => CheckSpelling();
        spellingDelay.Tick += (_, _) => CheckSpelling();
        refresh.Tick += (_, _) => Render();
        Source.TextChanged += (_, _) =>
        {
            UpdateControls(); refresh.Stop(); refresh.Start();
            InvalidateSpelling(); spellingDelay.Stop(); spellingDelay.Start();
        };
        Source.SelectionChanged += (_, _) => UpdateControls();
        Source.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, args) =>
        { if (args.VerticalChange != 0) { spellingDelay.Stop(); spellingDelay.Start(); } }));
        Source.PreviewKeyDown += (_, args) =>
        {
            if (args.Handled || WorkspaceKeybindings.Match(preferences.Keybindings, "Editor", args) is not { } action || action == "outline" ||
                (action == "characters" && insertCharacter is null)) return;
            args.Handled = true;
            if (args.IsRepeat) return;
            if (action == "find") OpenFind();
            else if (action == "characters") insertCharacter?.Invoke(Source);
            else Format(action);
        };
        showPreview.Checked += (_, _) =>
        {
            feedback.Text = "Preview shown for the current draft. Markdown source stays unchanged.";
            Reflow();
            Render();
        };
        showPreview.Unchecked += (_, _) =>
        {
            feedback.Text = "Preview hidden. Editing returned to the Markdown draft.";
            Reflow();
            Render();
            Source.Focus();
        };
        layout.SizeChanged += (_, _) => Reflow();
        Loaded += (_, _) => { Reflow(); Render(); pulse.Start(); spellingDelay.Start(); };
        Unloaded += (_, _) =>
        {
            refresh.Stop(); pulse.Stop(); spellingDelay.Stop(); InvalidateSpelling();
            worker?.Dispose(); worker = null;
            if (adorner is not null) layer?.Remove(adorner);
            adorner = null; layer = null;
        };
        Render();
    }
}
