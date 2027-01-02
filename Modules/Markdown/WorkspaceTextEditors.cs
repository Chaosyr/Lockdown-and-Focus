using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Threading;

namespace Lockdown_and_Focus.Markdown;

/// <summary>Shared caret and selection presentation for application-owned text editors.</summary>
/// <remarks>Preserves native editing, IME, clipboard, keyboard focus, text content and Windows pointer preferences.</remarks>
internal static class WorkspaceTextEditors
{
    /// <summary>Applies the shared appearance when WPF editors are loaded, including dynamically created dialogs.</summary>
    internal static void Register() =>
        EventManager.RegisterClassHandler(typeof(TextBoxBase), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnLoaded));

    /// <summary>Common Markdown actions shared by the notebook and local draft editors.</summary>
    private static readonly (string Label, string Glyph, string Operation)[] Formats =
    {
        ("Bold", "Bold", "bold"), ("Italic", "Italic", "italic"), ("Underline", "Underline", "underline"),
        ("Strikethrough", "Strike", "strike"), ("Spoiler", "Hide", "spoiler"), ("Inline code", "Code", "code"),
        ("Link template", "Link", "link"), ("Heading", "Edit", "heading"), ("Bullet list", "Bullets", "list"),
        ("Checklist", "Check", "task"), ("Quote", "Note", "quote"), ("Code block", "Code", "codeblock"),
        ("Indent", "Forward", "indent"), ("Outdent", "Back", "outdent")
    };

    /// <summary>Performs a localized Markdown edit as one native undo transaction.</summary>
    internal static void Format(TextBox source, string operation)
    {
        var edit = NotebookMarkup.Edit(source.Text, source.SelectionStart, source.SelectionLength, operation);
        if (source.Text.Substring(edit.Start, edit.Length) != edit.Text)
        {
            source.BeginChange();
            try { source.Select(edit.Start, edit.Length); source.SelectedText = edit.Text; }
            finally { source.EndChange(); }
        }
        source.Select(edit.Start + edit.SelectionOffset, edit.SelectionLength);
    }

    /// <summary>Provides keyboard-accessible formatting commands without relying on a floating toolbar.</summary>
    internal static MenuItem FormattingMenu(Action<string> apply)
    {
        var menu = new MenuItem { Header = "Markdown formatting" };
        WorkspaceIcons.SetGlyph(menu, "Edit");
        foreach (var format in Formats)
        {
            string operation = format.Operation;
            var item = new MenuItem { Header = format.Label };
            WorkspaceIcons.SetGlyph(item, format.Glyph);
            item.Click += (_, _) => apply(operation);
            menu.Items.Add(item);
        }
        return menu;
    }

    /// <summary>Shows a compact toolbar after native double-click selection.</summary>
    internal static void AttachSelectionToolbar(TextBoxBase editor, Func<bool> hasSelection, Action<string> apply, bool verifiedProjection = false)
    {
        var toolbar = new WrapPanel { MaxWidth = 310 };
        var surface = WorkspaceDialog.Surface(toolbar, 4);
        var popup = new Popup { PlacementTarget = editor, Placement = PlacementMode.MousePoint,
            VerticalOffset = 14, StaysOpen = false, Child = surface, Focusable = false };
        bool doubleClick = false;
        foreach (var format in Formats.Take(7))
        {
            string operation = format.Operation;
            var button = WorkspacePicker.Action(toolbar, format.Label, format.Glyph, () =>
            {
                popup.IsOpen = false;
                if (editor.IsLoaded && editor.IsVisible && (!editor.IsReadOnly || verifiedProjection) && hasSelection()) apply(operation);
            });
            WorkspaceIcons.SetIconOnly(button, true);
            button.Focusable = false;
            button.IsTabStop = false;
            button.ToolTip = format.Label;
            button.Padding = new Thickness(7);
            button.Margin = new Thickness(2);
        }
        void Close() => popup.IsOpen = false;
        editor.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler((_, args) =>
        {
            Close();
            doubleClick = args.ClickCount == 2 && Keyboard.Modifiers == ModifierKeys.None;
        }), true);
        editor.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler((_, _) =>
        {
            if (!doubleClick) return;
            doubleClick = false;
            editor.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (!editor.IsLoaded || !editor.IsVisible || (editor.IsReadOnly && !verifiedProjection) || !editor.IsKeyboardFocusWithin || !hasSelection()) return;
                surface.Background = editor.TryFindResource("WorkspaceToolbarBrush") as Brush ?? SystemColors.WindowBrush;
                surface.BorderBrush = editor.TryFindResource("WorkspaceSeparatorBrush") as Brush ?? SystemColors.WindowTextBrush;
                surface.SetValue(TextElement.ForegroundProperty, editor.TryFindResource("WorkspaceTextBrush") as Brush ?? SystemColors.WindowTextBrush);
                toolbar.Resources["WorkspaceTextBrush"] = surface.GetValue(TextElement.ForegroundProperty);
                popup.IsOpen = true;
            }));
        }), true);
        editor.PreviewKeyDown += (_, _) => Close();
        editor.LostKeyboardFocus += (_, _) => Close();
        editor.TextChanged += (_, _) => Close();
        editor.ContextMenuOpening += (_, _) => Close();
        editor.IsVisibleChanged += (_, _) => Close();
        editor.Unloaded += (_, _) => Close();
    }

    /// <summary>Builds correction commands from an exact-source background result; never queries native spelling here.</summary>
    internal static bool FillSpellingMenu(ItemsControl menu, TextBox source, int position, NotebookSpellingWorker.Result? result,
        Action<int, int, string> replace, Action<string> accept, Action<string> ignore)
    {
        if (result is null) return false;
        var error = result.Errors.FirstOrDefault(item => position >= item.Start && position < item.Start + item.Length);
        if (error.Length <= 0 || error.Start < 0 || error.Start > source.Text.Length - error.Length) return false;
        string expected = source.Text;
        string word = NotebookDictionary.WordAt(expected, error.Start, error.Length);
        var cached = result.Suggestions.FirstOrDefault(item => item.Start == error.Start && item.Length == error.Length);
        foreach (string replacement in cached?.Replacements ?? Array.Empty<string>())
        {
            var item = new MenuItem { Header = replacement };
            item.Click += (_, _) => { if (source.Text == expected) replace(error.Start, error.Length, replacement); };
            menu.Items.Add(item);
        }
        if (cached is null || cached.Replacements.Length == 0)
            menu.Items.Add(new MenuItem { Header = "No cached replacements", IsEnabled = false });
        if (NotebookDictionary.IsWord(word))
        {
            var add = new MenuItem { Header = "Add to personal dictionary: " + word };
            WorkspaceIcons.SetGlyph(add, "Add");
            add.Click += (_, _) => { if (source.Text == expected) accept(word); };
            menu.Items.Add(add);
            var skip = new MenuItem { Header = "Ignore for this session" };
            skip.Click += (_, _) => { if (source.Text == expected) ignore(word); };
            menu.Items.Add(skip);
        }
        return true;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDoubleClickTime();

    /// <summary>Opens cached corrections after a single word click, allowing double-click selection to take precedence.</summary>
    internal static void AttachSpellingClick(TextBox source, Func<int, ContextMenu?> build) =>
        AttachSpellingClick(source, point => source.GetCharacterIndexFromPoint(point, false), () => source.Text,
            () => source.SelectionLength == 0, build);

    /// <summary>Shares the click gesture with a verified rendered projection without changing native selection.</summary>
    internal static void AttachSpellingClick(TextBoxBase editor, Func<Point, int> hitTest, Func<object> snapshotOf,
        Func<bool> selectionEmpty, Func<int, ContextMenu?> build)
    {
        var delay = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(GetDoubleClickTime() + 20) };
        int position = -1;
        object? snapshot = null;
        Point origin = default;
        bool single = false;
        editor.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler((_, args) =>
        {
            delay.Stop();
            single = args.ClickCount == 1 && Keyboard.Modifiers == ModifierKeys.None;
            origin = args.GetPosition(editor);
            position = single ? hitTest(origin) : -1;
            snapshot = snapshotOf();
        }), true);
        editor.AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler((_, args) =>
        {
            Point end = args.GetPosition(editor);
            if (single && position >= 0 && selectionEmpty() &&
                Math.Abs(origin.X - end.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(origin.Y - end.Y) < SystemParameters.MinimumVerticalDragDistance) delay.Start();
            single = false;
        }), true);
        delay.Tick += (_, _) =>
        {
            delay.Stop();
            if (!editor.IsLoaded || !editor.IsVisible || !editor.IsKeyboardFocusWithin || !Equals(snapshotOf(), snapshot) || !selectionEmpty()) return;
            if (build(position) is { } menu)
            {
                menu.PlacementTarget = editor;
                menu.Placement = PlacementMode.RelativePoint;
                menu.HorizontalOffset = origin.X;
                menu.VerticalOffset = origin.Y + 12;
                menu.IsOpen = true;
            }
        };
        editor.PreviewKeyDown += (_, _) => delay.Stop();
        editor.ContextMenuOpening += (_, _) => delay.Stop();
        editor.LostKeyboardFocus += (_, _) => delay.Stop();
        editor.TextChanged += (_, _) => delay.Stop();
        editor.Unloaded += (_, _) => delay.Stop();
        editor.IsVisibleChanged += (_, _) => delay.Stop();
        editor.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => delay.Stop()));
    }

    /// <summary>Attaches a narrowly scoped visual fallback to a notebook source editor, without intercepting its input.</summary>
    internal static void AttachMarkerCaret(TextBox source)
    {
        var cue = new MarkerCaretAdorner(source);
        AdornerLayer? layer = null;
        void Attach()
        {
            if (layer is null && AdornerLayer.GetAdornerLayer(source) is { } current)
            {
                current.Add(cue);
                layer = current;
            }
            cue.InvalidateVisual();
        }
        source.Loaded += (_, _) => Attach();
        source.Unloaded += (_, _) => { layer?.Remove(cue); layer = null; };
        source.SelectionChanged += (_, _) => cue.InvalidateVisual();
        source.TextChanged += (_, _) => cue.InvalidateVisual();
        source.GotKeyboardFocus += (_, _) => cue.InvalidateVisual();
        source.LostKeyboardFocus += (_, _) => cue.InvalidateVisual();
        source.IsVisibleChanged += (_, _) => cue.InvalidateVisual();
        source.SizeChanged += (_, _) => cue.InvalidateVisual();
        source.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => cue.InvalidateVisual()));
        if (source.IsLoaded) Attach();
    }

    /// <summary>Draws a steady insertion cue only for the exact marker-only line that can lose its native caret.</summary>
    private sealed class MarkerCaretAdorner : Adorner
    {
        private readonly TextBox source;

        internal MarkerCaretAdorner(TextBox source) : base(source)
        {
            this.source = source;
            IsHitTestVisible = false;
            Focusable = false;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            int caret = source.CaretIndex;
            if (!source.IsKeyboardFocused || !source.IsVisible || source.IsReadOnly || source.SelectionLength != 0 ||
                !NotebookLayoutMath.NeedsMarkerCaretCue(source.Text, caret))
                return;

            Rect edge = source.GetRectFromCharacterIndex(caret - 1, true);
            Rect marker = source.GetRectFromCharacterIndex(caret - 2, true);
            if (marker.IsEmpty || marker.Height <= 0) return;

            // The trailing space's geometry can collapse onto the preceding marker.
            // Measure only that missing advance rather than editing or padding Markdown.
            double x = edge.IsEmpty ? marker.X : edge.X;
            if (edge.IsEmpty || Math.Abs(x - marker.X) < 0.1)
            {
                var space = new FormattedText(" ", CultureInfo.CurrentUICulture, source.FlowDirection,
                    new Typeface(source.FontFamily, source.FontStyle, source.FontWeight, source.FontStretch),
                    source.FontSize, source.Foreground, VisualTreeHelper.GetDpi(source).PixelsPerDip);
                x = marker.X + (source.FlowDirection == FlowDirection.RightToLeft ? -1 : 1) * space.WidthIncludingTrailingWhitespace;
            }

            Rect bounds = new Rect(RenderSize);
            if (source.Template?.FindName("PART_ContentHost", source) is FrameworkElement host && host.IsVisible)
                bounds.Intersect(host.TransformToAncestor(source).TransformBounds(new Rect(host.RenderSize)));
            if (bounds.IsEmpty || marker.Bottom <= bounds.Top || marker.Top >= bounds.Bottom || x < bounds.Left || x > bounds.Right)
                return;
            var brush = source.CaretBrush ?? source.Foreground;
            drawingContext.PushClip(new RectangleGeometry(bounds));
            drawingContext.DrawRectangle(brush, null, new Rect(x, marker.Top, 1.5, marker.Height));
            drawingContext.Pop();
        }
    }

    /// <summary>Uses the effective foreground for the caret unless the editor explicitly supplies its own brush.</summary>
    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (sender is not TextBoxBase editor || !ReferenceEquals(sender, args.OriginalSource)) return;
        if (editor.ReadLocalValue(TextBoxBase.CaretBrushProperty) == DependencyProperty.UnsetValue)
            BindingOperations.SetBinding(editor, TextBoxBase.CaretBrushProperty,
                new Binding(nameof(Control.Foreground)) { RelativeSource = RelativeSource.Self, Mode = BindingMode.OneWay });
        if (editor is RichTextBox || editor is TextBox { AcceptsReturn: true })
        {
            if (editor.ReadLocalValue(TextBoxBase.IsInactiveSelectionHighlightEnabledProperty) == DependencyProperty.UnsetValue)
                editor.SetCurrentValue(TextBoxBase.IsInactiveSelectionHighlightEnabledProperty, true);
        }
    }
}
