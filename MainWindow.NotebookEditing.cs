using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private bool secondNotebookTarget;
    private bool formattedNotebookTarget;
    private bool refreshingFormatted;
    private bool restoringNotebookViewport;
    private long notebookViewportGeneration;
    private bool notebookMinimapVisible;
    private bool draggingNotebookMinimap;
    private string? notebookMinimapSource;
    private int notebookMinimapLineCount;
    private NotebookMinimapRow[] notebookMinimapRows = Array.Empty<NotebookMinimapRow>();
    private NotebookMarkdownParser.OutlineHeading[] notebookMinimapHeadings = Array.Empty<NotebookMarkdownParser.OutlineHeading>();
    private int[] notebookMinimapBookmarkLines = Array.Empty<int>();
    private int[] notebookMinimapSearchLines = Array.Empty<int>();
    private int notebookMinimapSearchHitCount;
    private Rectangle? notebookMinimapViewport;
    private readonly Dictionary<RichTextBox, FormattedState> formattedStates = new();
    private readonly Dictionary<TextBox, TextBox> spellingProbes = new();
    private readonly Dictionary<TextBox, string> spellingSources = new();
    private readonly Dictionary<TextBox, NotebookSpellingAdorner> spellingAdorners = new();
    private readonly NotebookSpellingWorker automaticSpelling = new();
    private readonly Dictionary<TextBox, NotebookSpellingWorker.Request> spellingRequests = new();
    private readonly Dictionary<TextBox, NotebookSpellingWorker.Result> spellingResults = new();
    private readonly Dictionary<RichTextBox, NotebookSpellingWorker.Request> formattedSpellingRequests = new();
    private readonly Dictionary<RichTextBox, NotebookSpellingWorker.Result> formattedSpellingResults = new();
    private readonly Dictionary<RichTextBox, FormattedSpellingAdorner> formattedSpellingAdorners = new();

    /// <summary>Current source is selected by the last focused editor, not by a toolbar button.</summary>
    private TextBox ActiveNotebookSource => splitNotebook && secondNotebookTarget ? NotebookSecondText : NotebookText;
    private Guid ActiveNotebookPageId => splitNotebook && secondNotebookTarget ? secondNotebookPageId : notebookPageId;
    private RichTextBox ActiveNotebookRich => splitNotebook && secondNotebookTarget ? NotebookRichSecond : NotebookRichPrimary;
    private NotebookPage ActiveNotebookPage() => NotebookWorkspace.Pages(companion).FirstOrDefault(page => page.Id == ActiveNotebookPageId) ?? CurrentNotebookPage();

    /// <summary>Associates each rendered view with its exact original source and verified editable runs.</summary>
    private sealed record FormattedState(string Source, WorkspaceTypography Typography, (Run Run, int Start)[] Runs, Guid Session, Guid Page);

    /// <summary>Wires both raw and formatted surfaces to common page-aware tools and local spelling.</summary>
    private void InitializeNotebookEditing()
    {
        LoadPersonalDictionary();
        var spellingPulse = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
        spellingPulse.Tick += (_, _) => RefreshNotebookSpelling();
        spellingPulse.Start();
        Closed += (_, _) => spellingPulse.Stop();
        foreach (var item in new[] { (Source: NotebookText, Rich: NotebookRichPrimary, Second: false), (Source: NotebookSecondText, Rich: NotebookRichSecond, Second: true) })
        {
            WorkspaceTextEditors.AttachMarkerCaret(item.Source);
            WorkspaceTextEditors.AttachSelectionToolbar(item.Source, () => item.Source.SelectionLength > 0, operation =>
            { SetNotebookTarget(item.Second, false); ApplyNotebookFormat(operation); });
            WorkspaceTextEditors.AttachSelectionToolbar(item.Rich, () => TryFormattedRange(item.Rich, out _, out int length) && length > 0, operation =>
            { SetNotebookTarget(item.Second, true); ApplyNotebookFormat(operation); }, verifiedProjection: true);
            WorkspaceTextEditors.AttachSpellingClick(item.Rich, point => FormattedHit(item.Rich, point),
                () => (item.Source.Text, item.Rich.Document, item.Second ? secondNotebookPageId : notebookPageId, focusSessionId),
                () => item.Rich.Selection.IsEmpty, position =>
                {
                    var menu = new ContextMenu();
                    return AddCachedFormattedSpelling(menu, item.Rich, item.Source, item.Second, position) ? menu : null;
                });
            item.Rich.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, args) =>
            {
                if (formattedSpellingAdorners.TryGetValue(item.Rich, out var marks)) marks.InvalidateVisual();
                if (args.VerticalChange != 0 || args.HorizontalChange != 0 || args.ViewportHeightChange != 0)
                    QueueNotebookAnalysis();
            }));
            item.Source.TextChanged += (_, _) =>
            {
                spellingRequests.Remove(item.Source);
                spellingResults.Remove(item.Source);
                automaticSpelling.Cancel(item.Second ? 1 : 0);
                if (spellingAdorners.TryGetValue(item.Source, out var marks)) marks.SetErrors(Array.Empty<(int, int)>());
                ClearFormattedSpelling(item.Rich);
            };
            WorkspaceTextEditors.AttachSpellingClick(item.Source, position =>
            {
                var menu = new ContextMenu();
                return AddCachedSpelling(menu, item.Source, item.Second, position) ? menu : null;
            });
            foreach (TextBoxBase editor in new TextBoxBase[] { item.Source, item.Rich })
                editor.PreviewKeyDown += (_, args) =>
                {
                    if (args.Handled || WorkspaceKeybindings.Match(workspacePreferences.Keybindings, "Editor", args) is not { } action) return;
                    SetNotebookTarget(item.Second, editor == item.Rich);
                    args.Handled = true;
                    if (args.IsRepeat) return;
                    if (action == "find") NotebookFind_Click(this, new RoutedEventArgs());
                    else if (action == "outline") NotebookOutline_Click(this, new RoutedEventArgs());
                    else if (action == "characters") InsertNotebookCharacter(item.Second, editor == item.Rich);
                    else ApplyNotebookFormat(action);
                };
            item.Source.GotKeyboardFocus += (_, _) => SetNotebookTarget(item.Second, false);
            item.Source.PreviewKeyDown += (_, args) => MoveNotebookBoundary(item.Source, args);
            item.Rich.GotKeyboardFocus += (_, _) => SetNotebookTarget(item.Second, true);
            item.Rich.SelectionChanged += (_, _) =>
            {
                if (refreshingFormatted || !item.Rich.IsKeyboardFocusWithin) return;
                if (TryFormattedRange(item.Rich, out int start, out int length))
                    item.Source.Select(start, length);
                QueueNotebookAnalysis();
            };
            item.Rich.PreviewTextInput += (_, e) =>
            {
                if (e.Text.Length == 0) return;
                e.Handled = true;
                SetNotebookTarget(item.Second, true);
                EditFormattedText(e.Text);
            };
            item.Rich.PreviewKeyDown += (_, e) =>
            {
                if (e.Key is not (Key.Back or Key.Delete or Key.Enter or Key.Tab)) return;
                if (e.Key == Key.Tab) return;
                e.Handled = true;
                SetNotebookTarget(item.Second, true);
                EditFormattedText(e.Key == Key.Enter ? Environment.NewLine + Environment.NewLine : "", e.Key);
            };
            item.Rich.CommandBindings.Add(new CommandBinding(ApplicationCommands.Paste, (_, _) =>
            {
                SetNotebookTarget(item.Second, true);
                try { if (Clipboard.ContainsText()) EditFormattedText(Clipboard.GetText()); }
                catch (Exception exception) { Status.Text = exception.Message; }
            }, (_, e) => { e.CanExecute = true; e.Handled = true; }));
            item.Rich.CommandBindings.Add(new CommandBinding(ApplicationCommands.Cut, (_, _) =>
            {
                SetNotebookTarget(item.Second, true);
                if (!TryFormattedRange(item.Rich, out _, out int length) || length == 0) return;
                try { Clipboard.SetText(item.Rich.Selection.Text); EditFormattedText(""); }
                catch (Exception exception) { Status.Text = exception.Message; }
            }, (_, e) => { e.CanExecute = !item.Rich.Selection.IsEmpty; e.Handled = true; }));
            foreach (var command in new[] { ApplicationCommands.Undo, ApplicationCommands.Redo })
            {
                var captured = command;
                item.Rich.CommandBindings.Add(new CommandBinding(captured, (_, _) =>
                {
                    SetNotebookTarget(item.Second, true);
                    if (captured == ApplicationCommands.Undo && item.Source.CanUndo) item.Source.Undo();
                    else if (captured == ApplicationCommands.Redo && item.Source.CanRedo) item.Source.Redo();
                    RestoreNotebookSelection();
                }, (_, e) => { e.CanExecute = captured == ApplicationCommands.Undo ? item.Source.CanUndo : item.Source.CanRedo; e.Handled = true; }));
            }
            item.Source.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, args) =>
            {
                if (args.VerticalChange != 0 && workspacePreferences.NotebookSpellCheck && item.Source.IsVisible)
                    QueueNotebookAnalysis();
            }));
            item.Source.ContextMenu = new ContextMenu();
            item.Source.ContextMenu.Items.Add(new MenuItem { Header = "Editor actions", IsEnabled = false });
            item.Source.ContextMenu.Opened += (_, _) => BuildSourceSpellingMenu(item.Source, item.Second);
            item.Rich.ContextMenu = new ContextMenu();
            item.Rich.ContextMenu.Items.Add(new MenuItem { Header = "Editor actions", IsEnabled = false });
            item.Rich.ContextMenu.Opened += (_, _) =>
            {
                SetNotebookTarget(item.Second, true);
                var menu = item.Rich.ContextMenu;
                menu.Items.Clear();
                int position = item.Rich.IsMouseOver ? FormattedHit(item.Rich, Mouse.GetPosition(item.Rich)) :
                    TryFormattedRange(item.Rich, out int offset, out _) ? offset : -1;
                if (position >= 0 && AddCachedFormattedSpelling(menu, item.Rich, item.Source, item.Second, position))
                    menu.Items.Add(new Separator());
                var copy = new MenuItem { Header = "Copy", Command = ApplicationCommands.Copy, CommandTarget = item.Rich };
                WorkspaceIcons.SetGlyph(copy, "Copy");
                menu.Items.Add(copy);
                var paste = new MenuItem { Header = "Paste plain text", Command = ApplicationCommands.Paste, CommandTarget = item.Rich };
                WorkspaceIcons.SetGlyph(paste, "Paste");
                menu.Items.Add(paste);
                foreach (var command in new[] { ApplicationCommands.Cut, ApplicationCommands.Undo, ApplicationCommands.Redo, ApplicationCommands.SelectAll })
                {
                    var action = new MenuItem { Header = command.Text, Command = command, CommandTarget = item.Rich };
                    WorkspaceIcons.SetGlyph(action, WorkspaceIcons.ForLabel(command.Text));
                    menu.Items.Add(action);
                }
                menu.Items.Add(new Separator());
                menu.Items.Add(WorkspaceTextEditors.FormattingMenu(operation => { SetNotebookTarget(item.Second, true); ApplyNotebookFormat(operation); }));
                WorkspacePicker.MenuAction(menu, "Insert emoji or symbol…", () => InsertNotebookCharacter(item.Second, true), glyph: "Emoji");
                WorkspacePicker.MenuAction(menu, "Insert text snippet…", () => ShowNotebookSnippets(item.Second, true), glyph: "Note");
                WorkspacePicker.MenuAction(menu, "Capture selection in research inbox…", ShowResearchInbox, glyph: "Note");
                WorkspacePicker.MenuAction(menu, "Export formatted document…", ShowDocumentExport, glyph: "Save");
                WorkspacePicker.MenuAction(menu, "Find and replace…", ShowNotebookReplace, glyph: "Search");
                WorkspacePicker.MenuAction(menu, "Review reference links…", ShowNotebookReferenceReview, glyph: "Check");
                WorkspacePicker.MenuAction(menu, "Writing aids…", ShowNotebookWritingAids, glyph: "Note");
                WorkspacePicker.MenuAction(menu, "Copy active page Markdown", CopyActiveNotebookMarkdown, glyph: "Copy");
                WorkspacePicker.MenuAction(menu, "Duplicate active page…", DuplicateNotebookPage, glyph: "Add");
                menu.Items.Add(new Separator());
                var spelling = new MenuItem { Header = "Review spelling…" };
                WorkspaceIcons.SetGlyph(spelling, "Check");
                spelling.Click += (_, _) => NotebookSpellingReview_Click(this, new RoutedEventArgs());
                menu.Items.Add(spelling);
                var dictionary = new MenuItem { Header = "Personal dictionary…" };
                WorkspaceIcons.SetGlyph(dictionary, "Note");
                dictionary.Click += (_, _) => ShowPersonalDictionary();
                menu.Items.Add(dictionary);
            };
        }
    }

    /// <summary>Completes unmodified vertical navigation at the first or last visual source line.</summary>
    /// <remarks>Intermediate wrapped lines, selection gestures and modified shortcuts retain native WPF behavior.</remarks>
    private static void MoveNotebookBoundary(TextBox source, KeyEventArgs args)
    {
        if (args.Handled || Keyboard.Modifiers != ModifierKeys.None || source.SelectionLength != 0 ||
            args.Key is not (Key.Up or Key.Down))
            return;

        // WPF's visual line indices account for word wrapping, including a trailing empty line.
        int lineCount = source.LineCount;
        if (lineCount <= 0) return;
        int line = source.GetLineIndexFromCharacterIndex(source.CaretIndex);
        int? target = NotebookLayoutMath.VerticalBoundaryTarget(line, lineCount, source.Text.Length, args.Key == Key.Down);
        if (target is not int offset) return;

        args.Handled = true;
        if (source.CaretIndex != offset)
            source.CaretIndex = offset;
        source.ScrollToLine(args.Key == Key.Down ? lineCount - 1 : 0);
    }

    /// <summary>Clears page selection and transient projections at task teardown.</summary>
    private void ClearNotebookEditing()
    {
        secondNotebookTarget = formattedNotebookTarget = false;
        formattedStates.Clear();
        notebookViewportGeneration++;
        restoringNotebookViewport = false;
        NotebookRichMode.IsChecked = false;
        NotebookPreviewMode.IsChecked = false;
        ApplyNotebookSplitGeometry(false);
        NotebookPreview.Visibility = NotebookPreviewSplitter.Visibility = Visibility.Collapsed;
        NotebookSecondPanel.Visibility = Visibility.Collapsed;
        ApplyFormattedLayout(false);
        NotebookRichPrimary.Document = new FlowDocument();
        NotebookRichSecond.Document = new FlowDocument();
        foreach (var probe in spellingProbes.Values) probe.Clear();
        spellingSources.Clear();
        ignoredSessionWords = new(StringComparer.OrdinalIgnoreCase);
        InvalidateAutomaticSpelling();
        foreach (var adorner in spellingAdorners.Values) adorner.SetErrors(Array.Empty<(int, int)>());
    }

    /// <summary>Maintains target identity across focus moving to toolbar, dialogs or search fields.</summary>
    private void SetNotebookTarget(bool second, bool formatted)
    {
        bool next = second && splitNotebook;
        bool changed = next != secondNotebookTarget;
        secondNotebookTarget = next;
        formattedNotebookTarget = NotebookRichMode.IsChecked == true &&
            (formatted || (next ? !NotebookSecondText.IsVisible : !NotebookText.IsVisible));
        if (changed && NotebookSearchPanel is not null)
        {
            CollapseNotebookStructurePanel();
            NotebookSearchPanel.Visibility = NotebookOutlinePanel.Visibility = Visibility.Collapsed;
            NotebookOutlineList.ItemsSource = null;
        }
        if (activeTask is not null && !closing && !synchronizingNotebook)
        {
            RefreshReadingLink();
            NotebookActivePaneLabel.Text = splitNotebook ? "Tools: " + ActiveNotebookPage().Title +
                NotebookPaneLabel() : "";
            QueueNotebookAnalysis();
        }
    }

    private void NotebookRichMode_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null) return;
        bool rich = NotebookRichMode.IsChecked == true;
        // The checkbox is already toggled; the old layout still contains the visible editor.
        var pairs = new[] { (Source: NotebookText, Rich: NotebookRichPrimary), (Source: NotebookSecondText, Rich: NotebookRichSecond) };
        var positions = pairs.Select(pair =>
        {
            UIElement oldView = pair.Rich.IsVisible ? pair.Rich : pair.Source;
            var scroll = NotebookScrollSurface(oldView);
            return (pair.Source, pair.Rich, Fraction: scroll is null ? 0 : NotebookLayoutMath.ScrollFraction(scroll.VerticalOffset, scroll.ScrollableHeight));
        }).ToArray();
        if (!rich && TryFormattedRange(ActiveNotebookRich, out int start, out int length))
            ActiveNotebookSource.Select(start, length);
        SuppressNotebookScrollSync();
        formattedNotebookTarget = rich;
        ApplyNotebookPaneLayout();
        UpdateLayout();
        if (rich)
        {
            var target = ActiveNotebookRich;
            if (!SelectRendered(target, ActiveNotebookSource.SelectionStart, ActiveNotebookSource.SelectionLength))
            {
                // Entering formatted mode is a view choice, not an edit. An ambiguous selection
                // must not undo the choice or silently move the source selection.
                Status.Text = "Edit formatted is on. Click rendered prose to place the caret; use source for Markdown structure.";
            }
            target.Focus();
        }
        else ActiveNotebookSource.Focus();
        foreach (var position in positions)
        {
            if (position.Source == NotebookSecondText && !splitNotebook) continue;
            UIElement target = rich ? position.Rich : position.Source;
            if (target.IsVisible && NotebookScrollSurface(target) is { } scroll)
                scroll.ScrollToVerticalOffset(NotebookLayoutMath.ScrollOffset(position.Fraction, scroll.ScrollableHeight));
        }
        UpdateLayout();
        RefreshNotebookCounts();
    }

    /// <summary>Ignores programmatic scroll changes until WPF finishes the current layout transaction.</summary>
    private void SuppressNotebookScrollSync()
    {
        restoringNotebookViewport = true;
        long generation = ++notebookViewportGeneration;
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
        {
            if (generation == notebookViewportGeneration) restoringNotebookViewport = false;
        }));
    }

    /// <summary>Shows formatted editing in the preview or as a replacement for each source pane.</summary>
    private void ApplyFormattedLayout(bool preview)
    {
        bool rich = NotebookRichMode.IsChecked == true;
        PositionNotebookSecondary(NotebookRichPrimary, preview);
        NotebookRichPrimary.Visibility = rich ? Visibility.Visible : Visibility.Collapsed;
        NotebookText.Visibility = !rich || preview ? Visibility.Visible : Visibility.Collapsed;
        NotebookRichSecond.Visibility = rich && splitNotebook ? Visibility.Visible : Visibility.Collapsed;
        NotebookSecondText.Visibility = rich && splitNotebook ? Visibility.Collapsed : Visibility.Visible;
        if (!rich) formattedNotebookTarget = false;
    }

    /// <summary>Enumerates WPF runs without visiting generated embedded controls.</summary>
    private static IEnumerable<Run> DocumentRuns(FlowDocument document)
    {
        for (TextPointer? pointer = document.ContentStart; pointer is not null && pointer.CompareTo(document.ContentEnd) < 0;
             pointer = pointer.GetNextContextPosition(LogicalDirection.Forward))
            if (pointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart &&
                pointer.GetAdjacentElement(LogicalDirection.Forward) is Run run)
                yield return run;
    }

    /// <summary>Rebuilds a rendered page only when source or typography changes.</summary>
    private void RefreshFormattedEditors()
    {
        if (NotebookRichMode is null || NotebookRichMode.IsChecked != true || closing || activeTask is null || refreshingFormatted) return;
        refreshingFormatted = true;
        try
        {
            foreach (var pair in new[] { (Rich: NotebookRichPrimary, Source: NotebookText), (Rich: NotebookRichSecond, Source: NotebookSecondText) })
            {
                if (pair.Rich == NotebookRichSecond && !splitNotebook) continue;
                string source = pair.Source.Text;
                double size = workspacePreferences.NotebookRenderSize;
                var typography = workspacePreferences.NotebookRenderTypography(EffectiveTypography);
                Guid page = pair.Rich == NotebookRichSecond ? secondNotebookPageId : notebookPageId;
                bool samePage = formattedStates.TryGetValue(pair.Rich, out var prior) && prior.Session == focusSessionId && prior.Page == page;
                if (samePage && prior!.Source == source && prior.Typography == typography && pair.Rich.Document.FontSize == size)
                    continue;
                var oldScroll = NotebookScrollSurface(pair.Rich);
                double oldOffset = samePage ? oldScroll?.VerticalOffset ?? 0 : 0;
                double oldHorizontal = samePage ? oldScroll?.HorizontalOffset ?? 0 : 0;
                bool focused = pair.Rich.IsKeyboardFocusWithin;
                SuppressNotebookScrollSync();
                var document = NotebookMarkdown.Render(source, typography);
                double scale = size / 14.0;
                for (TextPointer? pointer = document.ContentStart; pointer is not null && pointer.CompareTo(document.ContentEnd) < 0;
                     pointer = pointer.GetNextContextPosition(LogicalDirection.Forward))
                    if (pointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart &&
                        pointer.GetAdjacentElement(LogicalDirection.Forward) is TextElement element &&
                        element.ReadLocalValue(TextElement.FontSizeProperty) is double value)
                        element.FontSize = value * scale;
                document.FontSize = size;
                var map = new NotebookSourceMap(source, NotebookMarkdownParser.ExpandDiscordQuote(source));
                var runs = DocumentRuns(document).Where(run => run.Tag is NotebookRenderedSpan).Select(run =>
                {
                    bool valid = map.TryLiteral((NotebookRenderedSpan)run.Tag, run.Text, out int start);
                    return (Run: run, Start: valid ? start : -1);
                }).Where(item => item.Start >= 0).ToArray();
                ClearFormattedSpelling(pair.Rich);
                pair.Rich.Document = document;
                formattedStates[pair.Rich] = new FormattedState(source, typography, runs, focusSessionId, page);
                SelectRendered(pair.Rich, pair.Source.SelectionStart, pair.Source.SelectionLength);
                // Document replacement resets WPF's scroll extent. Restore only this page,
                // after layout, without feeding its transient zero into the other pane.
                if (pair.Rich.IsVisible)
                {
                    pair.Rich.UpdateLayout();
                    if (NotebookScrollSurface(pair.Rich) is { } scroll)
                    {
                        scroll.ScrollToVerticalOffset(Math.Clamp(oldOffset, 0, Math.Max(0, scroll.ScrollableHeight)));
                        scroll.ScrollToHorizontalOffset(Math.Clamp(oldHorizontal, 0, Math.Max(0, scroll.ScrollableWidth)));
                        pair.Rich.UpdateLayout();
                    }
                    if (focused) RevealFormattedCaretIfNeeded(pair.Rich);
                }
            }
        }
        catch (Exception exception) { Status.Text = "Formatted editor unavailable; use Markdown source: " + exception.Message; }
        finally { refreshingFormatted = false; }
    }

    /// <summary>Moves the viewport only enough to expose an active caret outside the visible area.</summary>
    private static void RevealFormattedCaretIfNeeded(RichTextBox rich)
    {
        if (!rich.IsVisible || !rich.CaretPosition.HasValidLayout || NotebookScrollSurface(rich) is not { } scroll) return;
        Rect caret = rich.CaretPosition.GetCharacterRect(LogicalDirection.Forward);
        Rect viewport = FormattedSpellingAdorner.Viewport(rich);
        if (caret.IsEmpty || viewport.IsEmpty) return;
        double next = NotebookLayoutMath.RevealOffset(scroll.VerticalOffset, scroll.ScrollableHeight,
            caret.Top, caret.Bottom, viewport.Top, viewport.Bottom);
        if (Math.Abs(next - scroll.VerticalOffset) > 0.5) scroll.ScrollToVerticalOffset(next);
    }

    /// <summary>Maps an edit only when its endpoints belong to the same verified literal run.</summary>
    private bool TryFormattedRange(RichTextBox rich, out int start, out int length)
    {
        start = length = 0;
        if (!formattedStates.TryGetValue(rich, out var state)) return false;
        var source = rich == NotebookRichSecond ? NotebookSecondText : NotebookText;
        if (state.Source != source.Text || state.Session != focusSessionId ||
            state.Page != (rich == NotebookRichSecond ? secondNotebookPageId : notebookPageId)) return false;
        foreach (var item in state.Runs)
        {
            if (rich.Selection.Start.CompareTo(item.Run.ContentStart) < 0 || rich.Selection.End.CompareTo(item.Run.ContentEnd) > 0) continue;
            int from = item.Run.ContentStart.GetOffsetToPosition(rich.Selection.Start);
            int to = item.Run.ContentStart.GetOffsetToPosition(rich.Selection.End);
            if (from < 0 || to < from || to > item.Run.Text.Length) continue;
            start = item.Start + from; length = to - from;
            return true;
        }
        if (state.Source.Length == 0 && rich.Selection.IsEmpty) return true;
        return false;
    }

    /// <summary>Restores a source selection in a rendered literal when a verified mapping exists.</summary>
    private bool SelectRendered(RichTextBox rich, int start, int length)
    {
        if (!formattedStates.TryGetValue(rich, out var state)) return false;
        foreach (var item in state.Runs)
        {
            if (start < item.Start || (long)start + length > (long)item.Start + item.Run.Text.Length) continue;
            var a = item.Run.ContentStart.GetPositionAtOffset(start - item.Start);
            var b = item.Run.ContentStart.GetPositionAtOffset(start - item.Start + length);
            if (a is null || b is null) continue;
            rich.Selection.Select(a, b);
            return true;
        }
        return state.Source.Length == 0 && start == 0 && length == 0;
    }

    /// <summary>Synchronizes a verified formatted selection to the active source before toolbar commands.</summary>
    private bool PrepareActiveSourceSelection()
    {
        if (!formattedNotebookTarget || NotebookRichMode.IsChecked != true) return true;
        if (!TryFormattedRange(ActiveNotebookRich, out int start, out int length))
        {
            Status.Text = "This selection crosses generated Markdown structure. Switch off Edit formatted to edit its exact source.";
            return false;
        }
        ActiveNotebookSource.Select(start, length);
        return true;
    }

    /// <summary>Inserts a chosen local character at a verified range, preserving task and page identity.</summary>
    private void InsertNotebookCharacter(bool second, bool formatted)
    {
        if (closing || activeTask is null) return;
        SetNotebookTarget(second, formatted);
        if (!PrepareActiveSourceSelection()) return;
        var source = ActiveNotebookSource;
        string expected = source.Text;
        int start = source.SelectionStart, length = source.SelectionLength;
        Guid session = focusSessionId, page = ActiveNotebookPageId;
        ShowEmojiPicker(this, value =>
        {
            if (closing || activeTask is null || focusSessionId != session) return false;
            SetNotebookTarget(second, formatted);
            if (ActiveNotebookPageId != page || ActiveNotebookSource != source || source.Text != expected) return false;
            source.Select(start, length);
            source.SelectedText = value;
            source.Select(start + value.Length, 0);
            RestoreNotebookSelection();
            return true;
        });
    }

    /// <summary>Returns to the active editor without silently changing the selected editing mode.</summary>
    private void RestoreNotebookSelection()
    {
        var source = ActiveNotebookSource;
        if (formattedNotebookTarget && NotebookRichMode.IsChecked == true)
        {
            RefreshFormattedEditors();
            var rich = ActiveNotebookRich;
            if (SelectRendered(rich, source.SelectionStart, source.SelectionLength))
            {
                rich.Focus();
                RevealFormattedCaretIfNeeded(rich);
            }
            else
            {
                // Do not silently switch the user's selected mode after an unmappable edit.
                rich.Focus();
                Status.Text = "This position contains Markdown structure. Click rendered prose or switch off Edit formatted to edit the source.";
            }
            return;
        }
        source.Focus();
        source.ScrollToLine(source.GetLineIndexFromCharacterIndex(source.SelectionStart));
        RefreshNotebookCounts();
    }

    /// <summary>Performs direct rich-text typing, cut, paste and deletion as a normal source undo unit.</summary>
    private void EditFormattedText(string text, Key? key = null)
    {
        if (closing || activeTask is null || !PrepareActiveSourceSelection()) return;
        var source = ActiveNotebookSource;
        int start = source.SelectionStart, length = source.SelectionLength;
        if (length == 0 && key is (Key.Back or Key.Delete))
        {
            // Restrict deletion to the literal under the caret; never remove hidden delimiters by accident.
            var rich = ActiveNotebookRich;
            var state = formattedStates[rich];
            var item = state.Runs.FirstOrDefault(value => start >= value.Start && start <= value.Start + value.Run.Text.Length);
            if (item.Run is null) return;
            int local = start - item.Start;
            int[] boundaries = StringInfo.ParseCombiningCharacters(item.Run.Text);
            if (key == Key.Back)
            {
                if (local == 0) { Status.Text = "Use Markdown source to remove a structural boundary."; return; }
                int before = boundaries.LastOrDefault(value => value < local);
                length = local - before; start = item.Start + before;
            }
            else
            {
                if (local == item.Run.Text.Length) { Status.Text = "Use Markdown source to remove a structural boundary."; return; }
                int after = boundaries.FirstOrDefault(value => value > local, item.Run.Text.Length);
                length = after - local;
            }
        }
        string replacement = NotebookSourceMap.Escape(text);
        source.Select(start, length);
        source.SelectedText = replacement;
        source.Select(start + replacement.Length, 0);
        RefreshFormattedEditors();
        RestoreNotebookSelection();
    }

    /// <summary>Uses native local WPF spelling on an equal-offset prose-only projection, never on Markdown syntax.</summary>
    private TextBox SpellingProbe(TextBox source)
    {
        if (!spellingProbes.TryGetValue(source, out var probe))
        {
            probe = new TextBox { Language = System.Windows.Markup.XmlLanguage.GetLanguage("en-US"), AcceptsReturn = true };
            probe.SpellCheck.IsEnabled = true;
            spellingProbes[source] = probe;
        }
        if (!spellingSources.TryGetValue(source, out string? previous) || previous != source.Text)
        {
            probe.Text = NotebookMarkdownParser.SpellingText(source.Text);
            spellingSources[source] = source.Text;
        }
        return probe;
    }

    /// <summary>Collects native spelling ranges inside a source interval, with no document-length ceiling.</summary>
    private IEnumerable<(int Start, int Length)> SpellingRanges(TextBox probe, int start, int end)
    {
        for (int index = start; index < end;)
        {
            int next = probe.GetNextSpellingErrorCharacterIndex(index, LogicalDirection.Forward);
            if (next < 0 || next >= end) yield break;
            int length = probe.GetSpellingErrorLength(next);
            if (length > 0 && !AcceptEnglishVariant(probe.Text, next, length)) yield return (next, length);
            index = next + Math.Max(1, length);
        }
    }

    /// <summary>Invalidates pending viewport work when content identity or accepted vocabulary changes.</summary>
    private void InvalidateAutomaticSpelling()
    {
        spellingRequests.Clear();
        spellingResults.Clear();
        automaticSpelling.Cancel(0);
        automaticSpelling.Cancel(1);
        foreach (var rich in new[] { NotebookRichPrimary, NotebookRichSecond })
            ClearFormattedSpelling(rich);
        foreach (var marks in spellingAdorners.Values) marks.SetErrors(Array.Empty<(int, int)>());
    }

    /// <summary>Queues only visible source ranges; full-document Review spelling remains an explicit action.</summary>
    private void RefreshNotebookSpelling()
    {
        if (NotebookText is null || NotebookSecondText is null || closing || activeTask is null) return;
        foreach (TextBox source in new[] { NotebookText, NotebookSecondText })
        {
            try
            {
                if (!spellingAdorners.TryGetValue(source, out var adorner) && AdornerLayer.GetAdornerLayer(source) is { } layer)
                {
                    adorner = new NotebookSpellingAdorner(source);
                    layer.Add(adorner);
                    spellingAdorners[source] = adorner;
                }
                if (adorner is null) continue;
                int pane = source == NotebookSecondText ? 1 : 0;
                if (!workspacePreferences.NotebookSpellCheck || !source.IsVisible || source.Text.Length == 0)
                {
                    spellingRequests.Remove(source);
                    spellingResults.Remove(source);
                    automaticSpelling.Cancel(pane);
                    adorner.SetErrors(Array.Empty<(int, int)>());
                    continue;
                }
                int first = source.GetFirstVisibleLineIndex(), last = source.GetLastVisibleLineIndex();
                if (first < 0 || last < first) continue;
                int start = Math.Max(0, source.GetCharacterIndexFromLineIndex(first));
                int end = last + 1 < source.LineCount ? source.GetCharacterIndexFromLineIndex(last + 1) : source.Text.Length;
                var request = new NotebookSpellingWorker.Request(pane, source.Text, start, end, personalWords, ignoredSessionWords);
                if (spellingRequests.TryGetValue(source, out var previous) && previous == request)
                    continue;
                spellingRequests[source] = request;
                spellingResults.Remove(source);
                adorner.SetErrors(Array.Empty<(int, int)>());
                automaticSpelling.Queue(request, result =>
                {
                    if (Dispatcher.HasShutdownStarted) return;
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (closing || activeTask is null || !workspacePreferences.NotebookSpellCheck || !source.IsVisible ||
                            !spellingRequests.TryGetValue(source, out var current) || !ReferenceEquals(current, request) ||
                            source.Text != request.Source)
                            return;
                        spellingResults[source] = result;
                        adorner.SetErrors(result.Errors);
                        if (result.Error is not null)
                            System.Diagnostics.Debug.WriteLine("Notebook spelling worker: " + result.Error);
                    }), DispatcherPriority.Background);
                });
            }
            catch (Exception exception) { System.Diagnostics.Debug.WriteLine("Notebook spelling: " + exception.Message); }
        }
        RefreshFormattedSpelling(NotebookRichPrimary, NotebookText, false);
        RefreshFormattedSpelling(NotebookRichSecond, NotebookSecondText, true);
    }

    /// <summary>Clears projected marks and cancels only this rendered viewport's work.</summary>
    private void ClearFormattedSpelling(RichTextBox rich)
    {
        formattedSpellingRequests.Remove(rich);
        formattedSpellingResults.Remove(rich);
        automaticSpelling.Cancel(rich == NotebookRichSecond ? 3 : 2);
        if (formattedSpellingAdorners.TryGetValue(rich, out var marks))
            marks.SetRanges(Array.Empty<(TextPointer, TextPointer)>());
    }

    /// <summary>Returns the exact source offset under a rendered literal, never a generated label or delimiter.</summary>
    private int FormattedHit(RichTextBox rich, Point point)
    {
        if (!formattedStates.TryGetValue(rich, out var state) ||
            state.Source != (rich == NotebookRichSecond ? NotebookSecondText : NotebookText).Text ||
            rich.GetPositionFromPoint(point, false) is not { } pointer) return -1;
        foreach (var item in state.Runs)
        {
            if (pointer.CompareTo(item.Run.ContentStart) < 0 || pointer.CompareTo(item.Run.ContentEnd) > 0) continue;
            int offset = item.Run.ContentStart.GetOffsetToPosition(pointer);
            if (offset >= 0 && offset <= item.Run.Text.Length) return item.Start + offset;
        }
        return -1;
    }

    /// <summary>Determines the visible source interval from WPF document positions and verified literal runs.</summary>
    private static bool FormattedViewport(RichTextBox rich, FormattedState state, out int start, out int end)
    {
        start = state.Source.Length;
        end = 0;
        Rect bounds = FormattedSpellingAdorner.Viewport(rich);
        if (bounds.IsEmpty || bounds.Width <= 1 || bounds.Height <= 1 ||
            rich.GetPositionFromPoint(new Point(bounds.Left + 1, bounds.Top + 1), true) is not { } first ||
            rich.GetPositionFromPoint(new Point(bounds.Right - 1, bounds.Bottom - 1), true) is not { } last)
            return false;
        if (first.CompareTo(last) > 0) (first, last) = (last, first);
        foreach (var item in state.Runs)
        {
            var a = item.Run.ContentStart;
            var b = item.Run.ContentEnd;
            if (b.CompareTo(first) < 0 || a.CompareTo(last) > 0) continue;
            int from = first.CompareTo(a) > 0 ? a.GetOffsetToPosition(first) : 0;
            int to = last.CompareTo(b) < 0 ? a.GetOffsetToPosition(last) : item.Run.Text.Length;
            start = Math.Min(start, item.Start + Math.Clamp(from, 0, item.Run.Text.Length));
            end = Math.Max(end, item.Start + Math.Clamp(to, 0, item.Run.Text.Length));
        }
        return end > start;
    }

    /// <summary>Queues rendered viewport spelling on the same worker, with independent request identities.</summary>
    private void RefreshFormattedSpelling(RichTextBox rich, TextBox source, bool second)
    {
        try
        {
            if (!workspacePreferences.NotebookSpellCheck || NotebookRichMode.IsChecked != true || !rich.IsVisible ||
                (second && !splitNotebook) || !formattedStates.TryGetValue(rich, out var state) || state.Source != source.Text)
            { ClearFormattedSpelling(rich); return; }
            if (!formattedSpellingAdorners.TryGetValue(rich, out var marks))
            {
                if (AdornerLayer.GetAdornerLayer(rich) is not { } layer) return;
                marks = new FormattedSpellingAdorner(rich);
                layer.Add(marks);
                formattedSpellingAdorners[rich] = marks;
            }
            if (!FormattedViewport(rich, state, out int start, out int end)) { ClearFormattedSpelling(rich); return; }
            int pane = second ? 3 : 2;
            var request = new NotebookSpellingWorker.Request(pane, source.Text, start, end, personalWords, ignoredSessionWords);
            if (formattedSpellingRequests.TryGetValue(rich, out var previous) && previous == request) return;
            ClearFormattedSpelling(rich);
            formattedSpellingRequests[rich] = request;
            Guid session = focusSessionId, page = second ? secondNotebookPageId : notebookPageId;
            automaticSpelling.Queue(request, result =>
            {
                if (Dispatcher.HasShutdownStarted) return;
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (closing || activeTask is null || !workspacePreferences.NotebookSpellCheck || !rich.IsVisible ||
                        focusSessionId != session || (second ? secondNotebookPageId : notebookPageId) != page ||
                        !formattedSpellingRequests.TryGetValue(rich, out var current) || !ReferenceEquals(current, request) ||
                        source.Text != request.Source || !formattedStates.TryGetValue(rich, out var shown) || !ReferenceEquals(shown, state))
                        return;
                    var ranges = new List<(TextPointer, TextPointer)>();
                    var errors = result.Errors.Where(error =>
                    {
                        foreach (var item in state.Runs)
                        {
                            if (!NotebookLayoutMath.ContainsLiteralRange(item.Start, item.Run.Text.Length, error.Start, error.Length)) continue;
                            var a = item.Run.ContentStart.GetPositionAtOffset(error.Start - item.Start);
                            var b = item.Run.ContentStart.GetPositionAtOffset(error.Start - item.Start + error.Length);
                            if (a is null || b is null) continue;
                            ranges.Add((a, b));
                            return true;
                        }
                        return false;
                    }).ToArray();
                    formattedSpellingResults[rich] = result with { Errors = errors };
                    marks.SetRanges(ranges.ToArray());
                }), DispatcherPriority.Background);
            });
        }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine("Formatted spelling: " + exception.Message); }
    }

    /// <summary>Offers cached corrections only within one verified literal and the same task/page/vocabulary.</summary>
    private bool AddCachedFormattedSpelling(ItemsControl menu, RichTextBox rich, TextBox source, bool second, int position)
    {
        if (!workspacePreferences.NotebookSpellCheck || !formattedSpellingRequests.TryGetValue(rich, out var request) ||
            request.Source != source.Text || !formattedSpellingResults.TryGetValue(rich, out var result) ||
            !ReferenceEquals(request.Personal, personalWords) || !ReferenceEquals(request.Ignored, ignoredSessionWords)) return false;
        Guid session = focusSessionId, page = second ? secondNotebookPageId : notebookPageId;
        bool Current() => !closing && activeTask is not null && rich.IsVisible && focusSessionId == session &&
            (second ? secondNotebookPageId : notebookPageId) == page && source.Text == request.Source &&
            ReferenceEquals(request.Personal, personalWords) && ReferenceEquals(request.Ignored, ignoredSessionWords) &&
            formattedStates.TryGetValue(rich, out var state) && state.Source == source.Text;
        return WorkspaceTextEditors.FillSpellingMenu(menu, source, position, result, (start, length, replacement) =>
        {
            if (!Current() || !formattedStates[rich].Runs.Any(item =>
                NotebookLayoutMath.ContainsLiteralRange(item.Start, item.Run.Text.Length, start, length))) return;
            SetNotebookTarget(second, true);
            CorrectNotebookSpelling(source, request.Source, start, length, NotebookSourceMap.Escape(replacement));
        }, word => { if (Current()) AddPersonalWord(word); }, word => { if (Current()) IgnoreSessionWord(word); });
    }

    /// <summary>Applies a spelling correction only if the original page and exact text still match.</summary>
    private void CorrectNotebookSpelling(TextBox source, string expected, int start, int length, string replacement)
    {
        if (closing || activeTask is null || source.Text != expected) return;
        source.BeginChange();
        try { source.Select(start, length); source.SelectedText = replacement; }
        finally { source.EndChange(); }
        source.Select(start, replacement.Length);
        RestoreNotebookSelection();
        RefreshNotebookSpelling();
    }

    /// <summary>Uses only completed background results for the current source and vocabulary.</summary>
    private bool AddCachedSpelling(ItemsControl menu, TextBox source, bool second, int position)
    {
        if (!workspacePreferences.NotebookSpellCheck || !spellingRequests.TryGetValue(source, out var request) ||
            request.Source != source.Text || !spellingResults.TryGetValue(source, out var result)) return false;
        return WorkspaceTextEditors.FillSpellingMenu(menu, source, position, result,
            (start, length, replacement) =>
            {
                SetNotebookTarget(second, false);
                CorrectNotebookSpelling(source, request.Source, start, length, replacement);
            }, AddPersonalWord, IgnoreSessionWord);
    }

    /// <summary>Preserves ordinary text commands and uses cached spelling suggestions.</summary>
    private void BuildSourceSpellingMenu(TextBox source, bool second)
    {
        SetNotebookTarget(second, false);
        var menu = source.ContextMenu;
        menu.Items.Clear();
        int position = source.IsMouseOver ? source.GetCharacterIndexFromPoint(Mouse.GetPosition(source), false) : source.SelectionStart;
        if (position >= 0 && AddCachedSpelling(menu, source, second, position))
            menu.Items.Add(new Separator());
        var dictionary = new MenuItem { Header = "Personal dictionary…" };
        WorkspaceIcons.SetGlyph(dictionary, "Note");
        dictionary.Click += (_, _) => ShowPersonalDictionary();
        menu.Items.Add(dictionary);
        menu.Items.Add(new Separator());
        foreach (var command in new[] { ApplicationCommands.Undo, ApplicationCommands.Redo, ApplicationCommands.Cut, ApplicationCommands.Copy, ApplicationCommands.Paste, ApplicationCommands.SelectAll })
        {
            var action = new MenuItem { Header = command.Text, Command = command, CommandTarget = source };
            WorkspaceIcons.SetGlyph(action, WorkspaceIcons.ForLabel(command.Text));
            menu.Items.Add(action);
        }
        menu.Items.Add(new Separator());
        menu.Items.Add(WorkspaceTextEditors.FormattingMenu(operation => { SetNotebookTarget(second, false); ApplyNotebookFormat(operation); }));
        WorkspacePicker.MenuAction(menu, "Insert emoji or symbol…", () => InsertNotebookCharacter(second, false), glyph: "Emoji");
        WorkspacePicker.MenuAction(menu, "Insert text snippet…", () => ShowNotebookSnippets(second, false), glyph: "Note");
        WorkspacePicker.MenuAction(menu, "Capture selection in research inbox…", ShowResearchInbox, glyph: "Note");
        WorkspacePicker.MenuAction(menu, "Export formatted document…", ShowDocumentExport, glyph: "Save");
        WorkspacePicker.MenuAction(menu, "Find and replace…", ShowNotebookReplace, glyph: "Search");
        WorkspacePicker.MenuAction(menu, "Review reference links…", ShowNotebookReferenceReview, glyph: "Check");
        WorkspacePicker.MenuAction(menu, "Writing aids…", ShowNotebookWritingAids, glyph: "Note");
        WorkspacePicker.MenuAction(menu, "Review spelling…", () => NotebookSpellingReview_Click(this, new RoutedEventArgs()), glyph: "Check");
        WorkspacePicker.MenuAction(menu, "Copy active page Markdown", CopyActiveNotebookMarkdown, glyph: "Copy");
        WorkspacePicker.MenuAction(menu, "Duplicate active page…", DuplicateNotebookPage, glyph: "Add");
    }

    /// <summary>Reviews the next native spelling error in the active page, excluding Markdown and technical ranges.</summary>
    private void NotebookSpellingReview_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null || !workspacePreferences.NotebookSpellCheck) return;
        var source = ActiveNotebookSource;
        string original = source.Text;
        try
        {
            var probe = SpellingProbe(source);
            int offset = source.SelectionStart + source.SelectionLength;
            var next = SpellingRanges(probe, offset, original.Length).Concat(SpellingRanges(probe, 0, offset)).FirstOrDefault();
            if (next.Length == 0) { Status.Text = "No spelling errors found in notebook prose."; return; }
            var error = probe.GetSpellingError(next.Start);
            if (error is null) return;
            var dialog = WriterDialog("Review spelling", "Local spelling suggestions for the active notebook page.", out var panel);
            panel.Children.Add(new TextBlock { Text = original.Substring(next.Start, next.Length), TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold });
            string? replacement = null;
            bool ignore = false, acceptWord = false;
            string word = NotebookDictionary.WordAt(probe.Text, next.Start, next.Length);
            foreach (string suggestion in error.Suggestions)
                WriterAction(panel, suggestion, () => { replacement = suggestion; dialog.DialogResult = true; });
            WriterAction(panel, $"Add '{word}' to personal dictionary", () => { acceptWord = true; dialog.DialogResult = true; }).IsEnabled = NotebookDictionary.IsWord(word);
            WriterAction(panel, "Ignore all in this session", () => { ignore = true; dialog.DialogResult = true; });
            WriterAction(panel, "Select in notebook", () => dialog.DialogResult = true);
            WorkspacePicker.Action(WriterActions(dialog), "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
            if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || source.Text != original) return;
            if (replacement is not null) CorrectNotebookSpelling(source, original, next.Start, next.Length, replacement);
            else
            {
                if (acceptWord) AddPersonalWord(word);
                else if (ignore) IgnoreSessionWord(word);
                source.Select(next.Start, next.Length);
                RestoreNotebookSelection();
                RefreshNotebookSpelling();
            }
        }
        catch (Exception exception) { Status.Text = "Local spelling unavailable: " + exception.Message; }
    }

    /// <summary>Shows or hides the narrow primary-page minimap without changing the page.</summary>
    private void NotebookMinimap_Click(object sender, RoutedEventArgs e)
    {
        if (closing || NotebookMinimapToggle is null) return;
        notebookMinimapVisible = NotebookMinimapToggle.IsChecked == true;
        ApplyNotebookMinimapVisibility();
    }

    /// <summary>Applies map visibility and schedules a layout-aware refresh.</summary>
    private void ApplyNotebookMinimapVisibility()
    {
        if (NotebookMinimapPanel is null || NotebookMinimapColumn is null) return;
        NotebookMinimapPanel.Visibility = notebookMinimapVisible ? Visibility.Visible : Visibility.Collapsed;
        NotebookMinimapColumn.Width = new GridLength(notebookMinimapVisible ? 68 : 0);
        if (notebookMinimapVisible)
        {
            ScheduleNotebookMinimapRefresh();
            return;
        }
        draggingNotebookMinimap = false;
        notebookMinimapSource = null;
        notebookMinimapRows = Array.Empty<NotebookMinimapRow>();
        notebookMinimapHeadings = Array.Empty<NotebookMarkdownParser.OutlineHeading>();
        notebookMinimapBookmarkLines = Array.Empty<int>();
        notebookMinimapSearchLines = Array.Empty<int>();
        notebookMinimapSearchHitCount = 0;
        notebookMinimapViewport = null;
        if (NotebookMinimapCanvas is not null)
            NotebookMinimapCanvas.Children.Clear();
    }

    /// <summary>Resets session-only map state when the task workspace ends.</summary>
    private void ResetNotebookMinimap()
    {
        notebookMinimapVisible = false;
        draggingNotebookMinimap = false;
        notebookMinimapSource = null;
        notebookMinimapLineCount = 0;
        notebookMinimapRows = Array.Empty<NotebookMinimapRow>();
        notebookMinimapHeadings = Array.Empty<NotebookMarkdownParser.OutlineHeading>();
        notebookMinimapBookmarkLines = Array.Empty<int>();
        notebookMinimapSearchLines = Array.Empty<int>();
        notebookMinimapSearchHitCount = 0;
        notebookMinimapViewport = null;
        if (NotebookMinimapToggle is not null)
            NotebookMinimapToggle.IsChecked = false;
        if (NotebookMinimapPanel is not null)
            NotebookMinimapPanel.Visibility = Visibility.Collapsed;
        if (NotebookMinimapColumn is not null)
            NotebookMinimapColumn.Width = new GridLength(0);
        if (NotebookMinimapCanvas is not null)
            NotebookMinimapCanvas.Children.Clear();
    }

    /// <summary>Refreshes map geometry after WPF finishes the next layout pass.</summary>
    private void ScheduleNotebookMinimapRefresh()
    {
        if (!notebookMinimapVisible || NotebookMinimapCanvas is null) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (!closing && notebookMinimapVisible && NotebookPanel.Visibility == Visibility.Visible)
            {
                RefreshNotebookMinimap(true);
                UpdateNotebookMinimapViewport();
            }
        }));
    }

    /// <summary>Rebuilds the compact row view when the primary page source changes.</summary>
    /// <param name="force">True to rebuild even when the source text is unchanged.</param>
    private void RefreshNotebookMinimap(bool force = false)
    {
        if (!notebookMinimapVisible || closing || NotebookMinimapCanvas is null || NotebookMinimapPanel is null ||
            NotebookPanel.Visibility != Visibility.Visible)
            return;
        string source = NotebookText.Text ?? "";
        if (!force && notebookMinimapSource is not null && source == notebookMinimapSource)
        {
            UpdateNotebookMinimapViewport();
            return;
        }
        notebookMinimapSource = source;
        try
        {
            notebookMinimapLineCount = NotebookMinimap.LineCount(source);
            notebookMinimapRows = NotebookMinimap.Rows(source, 160);
            notebookMinimapHeadings = NotebookMarkdownParser.Outline(source);
            notebookMinimapBookmarkLines = NotebookMinimap.BookmarkLines(source, notebookBookmarks, notebookPageId);
            string search = NotebookSearchInput?.Text ?? "";
            notebookMinimapSearchLines = NotebookMinimap.SearchLines(source, search);
            notebookMinimapSearchHitCount = NotebookReplace.Matches(source, search, false, false).Length;
        }
        catch (Exception exception)
        {
            notebookMinimapLineCount = 0;
            notebookMinimapRows = Array.Empty<NotebookMinimapRow>();
            notebookMinimapHeadings = Array.Empty<NotebookMarkdownParser.OutlineHeading>();
            notebookMinimapBookmarkLines = Array.Empty<int>();
            notebookMinimapSearchLines = Array.Empty<int>();
            notebookMinimapSearchHitCount = 0;
            NotebookMinimapPanel.ToolTip = "Minimap unavailable: " + exception.Message;
        }
        BuildNotebookMinimapShapes();
        string summary = notebookMinimapRows.Length == 0
            ? "Empty page. Type to add map rows."
            : $"{notebookMinimapRows.Length:N0} map rows · {notebookMinimapHeadings.Length:N0} headings · " +
              $"{notebookMinimapBookmarkLines.Length:N0} bookmarks · {notebookMinimapSearchHitCount:N0} search hits. Click or drag to scroll. Enter jumps to the next heading.";
        NotebookMinimapPanel.ToolTip = summary;
        AutomationProperties.SetName(NotebookMinimapCanvas, $"Document minimap for {CurrentNotebookPage().Title}");
        AutomationProperties.SetHelpText(NotebookMinimapCanvas,
            summary + " Use Up, Down, Page Up, Page Down, Home and End keys. Mouse wheel scrolls the page.");
        UpdateNotebookMinimapViewport();
    }

    /// <summary>Creates lightweight non-interactive row marks that follow the current theme.</summary>
    private void BuildNotebookMinimapShapes()
    {
        var canvas = NotebookMinimapCanvas;
        if (canvas is null) return;
        canvas.Children.Clear();
        notebookMinimapViewport = null;
        double width = canvas.ActualWidth;
        double height = canvas.ActualHeight;
        if (width <= 0 || height <= 0 || notebookMinimapRows.Length == 0) return;
        double rowHeight = height / notebookMinimapRows.Length;
        for (int index = 0; index < notebookMinimapRows.Length; index++)
        {
            NotebookMinimapRow row = notebookMinimapRows[index];
            if (row.Kind == NotebookMinimapLineKind.Blank) continue;
            bool heading = row.Kind == NotebookMinimapLineKind.Heading;
            double left = Math.Clamp(row.Indent * 1.5 + (heading ? 4 : 0), 0, Math.Max(0, width - 6));
            double available = Math.Max(3, width - left - 2);
            double requested = heading ? Math.Max(12, row.Length * 0.9) : Math.Max(4, row.Length * 0.75);
            double barWidth = Math.Clamp(requested, 3, available);
            double barHeight = heading ? Math.Clamp(rowHeight * 0.75, 2, 4) : Math.Clamp(rowHeight * 0.45, 1, 2.5);
            var bar = new Rectangle
            {
                Width = barWidth,
                Height = barHeight,
                IsHitTestVisible = false,
                RadiusX = 1,
                RadiusY = 1,
                Opacity = row.Kind switch
                {
                    NotebookMinimapLineKind.Heading => 1,
                    NotebookMinimapLineKind.Code => 0.35,
                    NotebookMinimapLineKind.Rule => 0.4,
                    NotebookMinimapLineKind.List or NotebookMinimapLineKind.Quote => 0.68,
                    _ => 0.5
                }
            };
            bar.SetResourceReference(Shape.FillProperty, "WorkspaceTextBrush");
            Canvas.SetLeft(bar, left);
            Canvas.SetTop(bar, index * rowHeight + (rowHeight - barHeight) / 2);
            canvas.Children.Add(bar);
            if (heading)
            {
                double markerHeight = Math.Clamp(rowHeight * 0.8, 2, 5);
                var marker = new Rectangle
                {
                    Width = 2,
                    Height = markerHeight,
                    IsHitTestVisible = false,
                    RadiusX = 1,
                    RadiusY = 1
                };
                marker.SetResourceReference(Shape.FillProperty, "WorkspaceTextBrush");
                Canvas.SetLeft(marker, 4);
                Canvas.SetTop(marker, index * rowHeight + (rowHeight - markerHeight) / 2);
                canvas.Children.Add(marker);
            }
        }
        void AddEdgeMarkers(int[] lines, string brushResource, double markerWidth, double opacity, bool right)
        {
            foreach (int line in lines)
            {
                int rowIndex = NotebookMinimap.IndexForLine(notebookMinimapRows, line);
                if (rowIndex < 0) continue;
                double markerHeight = Math.Clamp(rowHeight * 0.85, 2, 6);
                var marker = new Rectangle
                {
                    Width = markerWidth,
                    Height = markerHeight,
                    IsHitTestVisible = false,
                    RadiusX = 1,
                    RadiusY = 1,
                    Opacity = opacity
                };
                marker.SetResourceReference(Shape.FillProperty, brushResource);
                Canvas.SetLeft(marker, right ? Math.Max(1, width - markerWidth - 1) : 0);
                Canvas.SetTop(marker, rowIndex * rowHeight + (rowHeight - markerHeight) / 2);
                canvas.Children.Add(marker);
            }
        }
        AddEdgeMarkers(notebookMinimapSearchLines, "WorkspaceUnderlineBrush", 2, 1, false);
        AddEdgeMarkers(notebookMinimapBookmarkLines, "WorkspaceHeaderBrush", 3, 0.9, true);
        var viewport = new Rectangle
        {
            Width = Math.Max(0, width - 2),
            Height = 12,
            StrokeThickness = 1,
            RadiusX = 2,
            RadiusY = 2,
            IsHitTestVisible = false,
            Opacity = 0.85
        };
        viewport.SetResourceReference(Shape.StrokeProperty, "WorkspaceTextBrush");
        viewport.SetResourceReference(Shape.FillProperty, "WorkspaceSelectionBrush");
        Canvas.SetLeft(viewport, 1);
        Canvas.SetTop(viewport, 0);
        canvas.Children.Add(viewport);
        notebookMinimapViewport = viewport;
    }

    /// <summary>Moves the viewport marker without rebuilding map rows.</summary>
    private void UpdateNotebookMinimapViewport()
    {
        if (!notebookMinimapVisible || closing || NotebookMinimapCanvas is null || notebookMinimapViewport is null) return;
        var canvas = NotebookMinimapCanvas;
        if (canvas.ActualWidth <= 0 || canvas.ActualHeight <= 0)
            return;
        DependencyObject editor = NotebookText.IsVisible ? NotebookText : NotebookRichPrimary;
        var scroll = NotebookScrollSurface(editor);
        if (scroll is null)
        {
            notebookMinimapViewport.Visibility = Visibility.Collapsed;
            return;
        }
        NotebookMinimapViewport view = NotebookMinimap.Viewport(
            scroll.VerticalOffset, scroll.ScrollableHeight, scroll.ViewportHeight, canvas.ActualHeight);
        notebookMinimapViewport.Visibility = Visibility.Visible;
        notebookMinimapViewport.Width = Math.Max(0, canvas.ActualWidth - 2);
        notebookMinimapViewport.Height = Math.Max(1, view.Height);
        Canvas.SetTop(notebookMinimapViewport, Math.Clamp(view.Top, 0, Math.Max(0, canvas.ActualHeight - view.Height)));
    }

    /// <summary>Returns the visible primary editor represented by the minimap.</summary>
    private DependencyObject NotebookMinimapEditor() => NotebookText.IsVisible ? NotebookText : NotebookRichPrimary;

    /// <summary>Scrolls the primary editor to the document fraction under a map pointer.</summary>
    private void ScrollNotebookMinimapTo(double y)
    {
        if (closing || activeTask is null || NotebookMinimapCanvas is null || NotebookMinimapCanvas.ActualHeight <= 0) return;
        var scroll = NotebookScrollSurface(NotebookMinimapEditor());
        if (scroll is null) return;
        scroll.ScrollToVerticalOffset(NotebookMinimap.OffsetForPosition(
            y, NotebookMinimapCanvas.ActualHeight, scroll.ScrollableHeight, scroll.ViewportHeight));
        UpdateNotebookMinimapViewport();
    }

    private void NotebookSearchInput_Changed(object sender, TextChangedEventArgs e)
    {
        if (!closing && notebookMinimapVisible)
            RefreshNotebookMinimap(true);
        if (!closing && notebookFoldViewVisible)
            RefreshNotebookFoldView();
    }

    private void NotebookMinimap_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (closing || activeTask is null || e.ChangedButton != MouseButton.Left || NotebookMinimapCanvas is null) return;
        draggingNotebookMinimap = true;
        NotebookMinimapCanvas.Focus();
        NotebookMinimapCanvas.CaptureMouse();
        ScrollNotebookMinimapTo(e.GetPosition(NotebookMinimapCanvas).Y);
        e.Handled = true;
    }

    private void NotebookMinimap_MouseMove(object sender, MouseEventArgs e)
    {
        if (!draggingNotebookMinimap || e.LeftButton != MouseButtonState.Pressed || NotebookMinimapCanvas is null) return;
        ScrollNotebookMinimapTo(e.GetPosition(NotebookMinimapCanvas).Y);
        e.Handled = true;
    }

    private void NotebookMinimap_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!draggingNotebookMinimap || NotebookMinimapCanvas is null) return;
        draggingNotebookMinimap = false;
        NotebookMinimapCanvas.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void NotebookMinimap_LostMouseCapture(object sender, MouseEventArgs e) => draggingNotebookMinimap = false;

    private void NotebookMinimap_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (closing || activeTask is null) return;
        var scroll = NotebookScrollSurface(NotebookMinimapEditor());
        if (scroll is null) return;
        double delta = e.Delta / 120.0 * Math.Max(24, scroll.ViewportHeight * 0.2);
        scroll.ScrollToVerticalOffset(Math.Clamp(scroll.VerticalOffset - delta, 0, scroll.ScrollableHeight));
        UpdateNotebookMinimapViewport();
        e.Handled = true;
    }

    private void NotebookMinimap_KeyDown(object sender, KeyEventArgs e)
    {
        if (closing || activeTask is null) return;
        var scroll = NotebookScrollSurface(NotebookMinimapEditor());
        if (scroll is null) return;
        double next;
        switch (e.Key)
        {
            case Key.Enter:
                JumpNotebookMinimapHeading();
                e.Handled = true;
                return;
            case Key.Home: next = 0; break;
            case Key.End: next = scroll.ScrollableHeight; break;
            case Key.Up: next = NotebookMinimap.StepOffset(scroll.VerticalOffset, scroll.ScrollableHeight, scroll.ViewportHeight, -1, false); break;
            case Key.Down: next = NotebookMinimap.StepOffset(scroll.VerticalOffset, scroll.ScrollableHeight, scroll.ViewportHeight, 1, false); break;
            case Key.PageUp: next = NotebookMinimap.StepOffset(scroll.VerticalOffset, scroll.ScrollableHeight, scroll.ViewportHeight, -1, true); break;
            case Key.PageDown: next = NotebookMinimap.StepOffset(scroll.VerticalOffset, scroll.ScrollableHeight, scroll.ViewportHeight, 1, true); break;
            default: return;
        }
        scroll.ScrollToVerticalOffset(next);
        UpdateNotebookMinimapViewport();
        e.Handled = true;
    }

    /// <summary>Scrolls to the next parsed heading without editing the source.</summary>
    private void JumpNotebookMinimapHeading()
    {
        if (closing || activeTask is null || notebookMinimapHeadings.Length == 0) return;
        var scroll = NotebookScrollSurface(NotebookMinimapEditor());
        if (scroll is null || scroll.ScrollableHeight <= 0) return;
        double fraction = Math.Clamp(scroll.VerticalOffset / scroll.ScrollableHeight, 0, 1);
        int currentLine = notebookMinimapLineCount <= 1 ? 0 : (int)Math.Floor(fraction * (notebookMinimapLineCount - 1));
        var heading = NotebookMinimap.NextHeading(notebookMinimapHeadings, currentLine);
        if (heading is null) return;
        double target = notebookMinimapLineCount <= 1 ? 0 : heading.Line / (double)(notebookMinimapLineCount - 1);
        scroll.ScrollToVerticalOffset(Math.Clamp(target * scroll.ScrollableHeight, 0, scroll.ScrollableHeight));
        UpdateNotebookMinimapViewport();
    }

    private void NotebookMinimap_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (notebookMinimapVisible && !closing)
            RefreshNotebookMinimap(true);
    }
}

/// <summary>Non-interactive spelling marks drawn only over currently visible source characters.</summary>
internal sealed class NotebookSpellingAdorner : Adorner
{
    private readonly TextBox source;
    private (int Start, int Length)[] errors = Array.Empty<(int, int)>();
    internal NotebookSpellingAdorner(TextBox source) : base(source)
    {
        this.source = source;
        IsHitTestVisible = false;
    }

    internal void SetErrors((int Start, int Length)[] value)
    {
        errors = value;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var pen = new Pen(SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Brushes.IndianRed, 1);
        drawingContext.PushClip(new RectangleGeometry(new Rect(RenderSize)));
        foreach (var error in errors)
        {
            if (error.Start < 0 || error.Start + error.Length > source.Text.Length) continue;
            for (int i = error.Start; i < error.Start + error.Length; i++)
            {
                Rect a = source.GetRectFromCharacterIndex(i, false), b = source.GetRectFromCharacterIndex(i, true);
                if (a.IsEmpty || b.IsEmpty || a.Bottom < 0 || a.Top > RenderSize.Height) continue;
                double y = a.Bottom - 1;
                drawingContext.DrawLine(pen, new Point(a.X, y), new Point(b.X, y));
            }
        }
        drawingContext.Pop();
    }
}


/// <summary>Non-interactive spelling decoration on verified rendered text, never on generated Markdown controls.</summary>
internal sealed class FormattedSpellingAdorner : Adorner
{
    private readonly RichTextBox rich;
    private (TextPointer Start, TextPointer End)[] ranges = Array.Empty<(TextPointer, TextPointer)>();

    internal FormattedSpellingAdorner(RichTextBox rich) : base(rich)
    {
        this.rich = rich;
        IsHitTestVisible = false;
        Focusable = false;
    }

    internal void SetRanges((TextPointer Start, TextPointer End)[] value)
    {
        ranges = value;
        InvalidateVisual();
    }

    /// <summary>Clips decorations to the actual content host, excluding scrollbars.</summary>
    internal static Rect Viewport(RichTextBox rich)
    {
        Rect bounds = new Rect(rich.RenderSize);
        if (rich.Template?.FindName("PART_ContentHost", rich) is ScrollViewer scroll)
        {
            var viewport = new Rect(new Size(Math.Max(0, scroll.ViewportWidth), Math.Max(0, scroll.ViewportHeight)));
            bounds.Intersect(scroll.TransformToAncestor(rich).TransformBounds(viewport));
        }
        return bounds;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!rich.IsVisible || !rich.IsArrangeValid || ranges.Length == 0) return;
        Rect bounds = Viewport(rich);
        if (bounds.IsEmpty) return;
        var pen = new Pen(SystemParameters.HighContrast ? SystemColors.WindowTextBrush : Brushes.IndianRed, 1);
        drawingContext.PushClip(new RectangleGeometry(bounds));
        try
        {
            foreach (var range in ranges)
            {
                for (TextPointer? pointer = range.Start; pointer is not null && pointer.CompareTo(range.End) < 0;)
                {
                    var next = pointer.GetNextInsertionPosition(LogicalDirection.Forward);
                    if (next is null || next.CompareTo(range.End) > 0) break;
                    if (pointer.HasValidLayout && next.HasValidLayout)
                    {
                        Rect a = pointer.GetCharacterRect(LogicalDirection.Forward);
                        Rect b = next.GetCharacterRect(LogicalDirection.Backward);
                        if (!a.IsEmpty && !b.IsEmpty && Math.Abs(a.Top - b.Top) < 2 && a.Bottom >= bounds.Top && a.Top <= bounds.Bottom)
                        {
                            double y = a.Bottom - 1;
                            drawingContext.DrawLine(pen, new Point(a.X, y), new Point(b.X, y));
                        }
                    }
                    pointer = next;
                }
            }
        }
        finally { drawingContext.Pop(); }
    }
}
