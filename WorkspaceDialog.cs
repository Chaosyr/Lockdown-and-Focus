using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace Lockdown_and_Focus;

/// <summary>Provides consistent modal ownership and bounds for workspace dialogs.</summary>
internal static class WorkspaceDialog
{
    /// <summary>Standard outer dialog inset, in device-independent pixels.</summary>
    internal const double Outer = 16;
    /// <summary>Standard gap between related controls.</summary>
    internal const double Gap = 8;
    /// <summary>Standard gap between a label and its input.</summary>
    internal const double SmallGap = 4;
    /// <summary>Standard button padding.</summary>
    internal static Thickness ButtonPadding => new(12, 6, 12, 6);

    /// <summary>Creates a consistent icon-and-label heading for a dialog or a section.</summary>
    /// <param name="title">Visible heading.</param>
    /// <param name="glyph">Named local Windows symbol.</param>
    /// <param name="description">Optional explanation.</param>
    /// <returns>Heading and supporting text.</returns>
    internal static StackPanel Heading(string title, string glyph, string? description = null)
    {
        var panel = new StackPanel();
        var heading = new TextBlock { Text = title, FontSize = 22, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        heading.SetResourceReference(TextBlock.FontFamilyProperty, "WorkspaceHeadingFont");
        var titleRow = WorkspaceDesign.Heading(glyph, heading);
        titleRow.Margin = new Thickness(0, 0, 0, description is null ? 0 : Gap);
        panel.Children.Add(titleRow);
        if (description is not null)
            panel.Children.Add(new TextBlock { Text = description, TextWrapping = TextWrapping.Wrap });
        return panel;
    }

    /// <summary>Wraps existing content in a flat palette-aware surface without changing the child controls.</summary>
    /// <param name="content">Unparented content.</param>
    /// <param name="padding">Inner inset.</param>
    /// <returns>Plain section border.</returns>
    internal static Border Surface(UIElement content, double padding = 12)
    {
        var border = new Border { Child = content, CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(1), Padding = new Thickness(padding) };
        border.SetResourceReference(Border.BackgroundProperty, "WorkspaceToolbarBrush");
        border.SetResourceReference(Border.BorderBrushProperty, "WorkspaceSeparatorBrush");
        border.SetResourceReference(TextElement.ForegroundProperty, "WorkspaceTextBrush");
        return border;
    }

    /// <summary>Creates a pinned header or action band, independent of the scrolling body.</summary>
    /// <param name="content">Unparented header or footer content.</param>
    /// <param name="dock">Dock position.</param>
    /// <returns>Styled band ready to append to the root DockPanel.</returns>
    internal static Border Band(UIElement content, Dock dock)
    {
        var border = Surface(new BandViewport
        {
            Content = content, VerticalScrollBarVisibility = content is ScrollViewer ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, Focusable = false
        }, 6);
        border.BorderThickness = dock == Dock.Top ? new Thickness(3, 0, 0, 0) : new Thickness(0, 1, 0, 0);
        border.CornerRadius = new CornerRadius(0);
        if (dock == Dock.Top)
        {
            border.SetResourceReference(Border.BorderBrushProperty, "WorkspaceConfigurationBrush");
            border.SetResourceReference(Border.BackgroundProperty, "WorkspaceHeaderBrush");
        }
        border.Padding = new Thickness(10, 6, 10, 6);
        border.Margin = dock == Dock.Top ? new Thickness(0, 0, 0, Gap) : new Thickness(0, Gap, 0, 0);
        DockPanel.SetDock(border, dock);
        return border;
    }

    /// <summary>Identifies a short form that should fit its content before introducing scrolling.</summary>
    private sealed class ContentFittingForm : DockPanel { }

    /// <summary>Builds a fixed heading and action band around an independently scrolling draft.</summary>
    /// <param name="heading">Unparented heading.</param>
    /// <param name="body">Unparented draft controls.</param>
    /// <param name="actions">Optional unparented footer.</param>
    /// <returns>Responsive layout retaining the original control instances.</returns>
    internal static DockPanel Form(UIElement heading, UIElement body, UIElement? actions = null)
    {
        var root = new ContentFittingForm { Margin = new Thickness(Outer) };
        root.Children.Add(Band(heading, Dock.Top));
        if (actions is not null)
            root.Children.Add(Band(actions, Dock.Bottom));
        root.Children.Add(Surface(new ScrollViewer
        {
            Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        }));
        return root;
    }

    /// <summary>Groups secondary controls behind a keyboard-accessible native disclosure.</summary>
    /// <param name="title">Short, visible action group name.</param>
    /// <param name="items">Existing controls in reading order, each with no current visual parent.</param>
    /// <returns>A collapsed section that keeps its contents and their state while folded.</returns>
    internal static Expander Details(string title, params UIElement[] items)
    {
        var panel = new StackPanel();
        foreach (var item in items) panel.Children.Add(item);
        return new Expander { Header = title, Content = panel, Margin = new Thickness(0, 4, 0, 4) };
    }

    /// <summary>Creates a wrapping action row for a fixed dialog footer.</summary>
    internal static WrapPanel Actions() => new() { HorizontalAlignment = HorizontalAlignment.Right };

    /// <summary>Creates a labeled tab with a local icon and a scrollable, consistently inset body.</summary>
    /// <param name="title">Tab label.</param>
    /// <param name="glyph">Named Windows symbol.</param>
    /// <param name="content">Unparented editor controls.</param>
    /// <param name="scrollBody">True to wrap the inset body in a vertical scroll viewer; false to use an inset surface directly.</param>
    /// <returns>Tab preserving the supplied controls and their state.</returns>
    internal static TabItem Page(string title, string glyph, UIElement content, bool scrollBody = true)
    {
        var label = new StackPanel { Orientation = Orientation.Horizontal };
        label.Children.Add(WorkspaceIcons.Create(glyph));
        label.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
        var tab = new TabItem { Header = label, Content = scrollBody ? new ScrollViewer
        {
            Content = Surface(content, 12), VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(0, Gap, 0, 0)
        } : Surface(content, 8) };
        System.Windows.Automation.AutomationProperties.SetName(tab, title);
        return tab;
    }

    /// <summary>Arranges an editor and its live preview side by side when space permits, otherwise stacks them.</summary>
    /// <param name="editor">Existing editor control.</param>
    /// <param name="preview">Existing live preview.</param>
    /// <param name="showPreview">Optional visibility toggle; null keeps the preview visible, otherwise only a checked toggle shows it.</param>
    /// <returns>Responsive layout that does not reconstruct either control.</returns>
    internal static Grid EditorWithPreview(FrameworkElement editor, UIElement preview, CheckBox? showPreview = null)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var sample = new ScrollViewer { Content = preview, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxHeight = 160, Margin = new Thickness(0, 0, 0, Gap) };
        grid.Children.Add(sample);
        grid.Children.Add(editor);
        Grid.SetRow(editor, 1);
        bool? previousVisible = null, previousWide = null;
        void Reflow()
        {
            bool visible = showPreview is null || showPreview.IsChecked == true;
            bool wide = visible && grid.ActualWidth >= 840;
            sample.MaxHeight = wide ? double.PositiveInfinity : Math.Min(160, Math.Max(1, grid.ActualHeight * 0.28));
            if (previousVisible == visible && previousWide == wide) return;
            previousVisible = visible;
            previousWide = wide;
            sample.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            grid.ColumnDefinitions[0].Width = new GridLength(wide ? 1.7 : 1, GridUnitType.Star);
            grid.ColumnDefinitions[1].Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            grid.RowDefinitions[0].Height = wide || !visible ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
            grid.RowDefinitions[1].Height = wide || !visible ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            Grid.SetRow(editor, wide || !visible ? 0 : 1);
            Grid.SetColumn(sample, wide ? 1 : 0);
            sample.Margin = wide ? new Thickness(Gap, 0, 0, 0) : new Thickness(0, 0, 0, Gap);
        }
        if (showPreview is not null)
        {
            showPreview.Checked += (_, _) => Reflow();
            showPreview.Unchecked += (_, _) => Reflow();
        }
        grid.Loaded += (sender, args) => Reflow();
        grid.SizeChanged += (sender, args) => Reflow();
        return grid;
    }

    /// <summary>Wraps long text-only list entries, keeping the existing data records and selection.</summary>
    /// <param name="list">List to style.</param>
    /// <param name="property">Optional display property instead of the item itself.</param>
    internal static void WrapList(ListBox list, string? property = null)
    {
        list.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty, property is null ? new Binding() : new Binding(property));
        text.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        text.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 6, 4, 6));
        list.ItemTemplate = new DataTemplate { VisualTree = text };
    }

    /// <summary>Copies only the accepted workspace palette to the owned dialog; native Fluent controls retain their templates.</summary>
    /// <param name="dialog">Dialog being opened.</param>
    /// <param name="owner">Existing owner or parent dialog.</param>
    private static void ApplyPalette(Window dialog, Window? owner)
    {
        var defaults = new (string Key, Brush Value)[]
        {
            ("WorkspaceHeaderBrush", new SolidColorBrush(Color.FromRgb(32, 32, 32))),
            ("WorkspaceToolbarBrush", new SolidColorBrush(Color.FromRgb(42, 42, 42))),
            ("WorkspaceSelectionBrush", new SolidColorBrush(Color.FromRgb(58, 58, 58))),
            ("WorkspaceTextBrush", Brushes.White),
            ("WorkspaceConfigurationBrush", Brushes.LightBlue),
            ("WorkspaceSeparatorBrush", new SolidColorBrush(Color.FromRgb(98, 98, 98)))
        };
        foreach (var entry in defaults)
        {
            bool background = entry.Key is "WorkspaceHeaderBrush" or "WorkspaceToolbarBrush" or "WorkspaceSelectionBrush";
            dialog.Resources[entry.Key] = SystemParameters.HighContrast
                ? (background ? SystemColors.WindowBrush : SystemColors.WindowTextBrush)
                : owner?.TryFindResource(entry.Key) as Brush ?? entry.Value;
        }
        dialog.FontFamily = owner?.FontFamily ?? WorkspaceFonts.Resolve(WorkspaceTypography.Default.Interface);
        dialog.Resources["WorkspaceHeadingFont"] = owner?.TryFindResource("WorkspaceHeadingFont") as FontFamily ?? WorkspaceFonts.Resolve(WorkspaceTypography.Default.Heading);
        dialog.SetResourceReference(Control.BackgroundProperty, "WorkspaceHeaderBrush");
        dialog.SetResourceReference(Control.ForegroundProperty, "WorkspaceTextBrush");
    }

    /// <summary>Displays a selectable local report with explicit copying and a pinned close action.</summary>
    internal static void ShowReport(Window? owner, string title, string report)
    {
        var dialog = new Window { Title = title, Width = 760, Height = 500, MinWidth = 320, MinHeight = 260 };
        var root = new DockPanel { Margin = new Thickness(Outer) };
        root.Children.Add(Band(Heading(title, "Info", "Read-only snapshot. Select text or copy the complete report."), Dock.Top));
        var footer = new StackPanel();
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(feedback);
        var actions = Actions();
        WorkspacePicker.Action(actions, "Copy report", "Copy", () =>
        {
            try { Clipboard.SetText(report); feedback.Text = "Report copied."; }
            catch (Exception exception) { feedback.Text = "Could not copy report: " + exception.Message; }
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = true).IsCancel = true;
        footer.Children.Add(actions);
        root.Children.Add(Band(footer, Dock.Bottom));
        var text = new TextBox { Text = report, IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8) };
        System.Windows.Automation.AutomationProperties.SetName(text, title);
        var tools = new StackPanel();
        var query = new TextBox();
        tools.Children.Add(new Label { Content = "Find in report · Ctrl+F", Target = query });
        tools.Children.Add(query);
        var options = new WrapPanel();
        tools.Children.Add(options);
        var exact = new CheckBox { Content = "Match case", Margin = new Thickness(4) };
        var whole = new CheckBox { Content = "Whole words", Margin = new Thickness(4) };
        options.Children.Add(exact);
        options.Children.Add(whole);
        string original = text.Text;
        int position = -1;
        var matches = new List<int>();
        var lines = new List<int> { 0 };
        for (int i = 0; i < original.Length; i++)
            if (original[i] == '\n' || (original[i] == '\r' && (i + 1 == original.Length || original[i + 1] != '\n'))) lines.Add(i + 1);
        int CurrentLine()
        {
            int at = lines.BinarySearch(text.SelectionStart);
            return at >= 0 ? at : ~at - 1;
        }
        string Line(int index) => original[lines[index]..(index + 1 < lines.Count ? lines[index + 1] : original.Length)].TrimEnd('\r', '\n');
        void Reveal(int offset, int length)
        {
            text.Select(offset, length);
            int row = text.GetLineIndexFromCharacterIndex(offset);
            if (row >= 0) text.ScrollToLine(row);
        }
        void Move(int direction)
        {
            if (matches.Count == 0) { feedback.Text = "No matches. Check spelling or clear filters."; return; }
            position = position < 0 ? (direction < 0 ? matches.Count - 1 : 0) : (position + direction + matches.Count) % matches.Count;
            Reveal(matches[position], query.Text.Length);
            feedback.Text = $"Match {position + 1} of {matches.Count} · Line {CurrentLine() + 1}";
        }
        var previous = WorkspacePicker.Action(options, "Previous", "Back", () => Move(-1));
        var next = WorkspacePicker.Action(options, "Next", "Forward", () => Move(1));
        var more = new WrapPanel();
        tools.Children.Add(new Expander { Header = "Line navigation, display and copying", Content = more });
        var number = new TextBox { MinWidth = 62, VerticalContentAlignment = VerticalAlignment.Center };
        more.Children.Add(new Label { Content = "Line", Target = number });
        more.Children.Add(number);
        void Jump()
        {
            if (!int.TryParse(number.Text, out int index) || index < 1 || index > lines.Count)
            { feedback.Text = $"Choose a line from 1 to {lines.Count}."; return; }
            text.Focus();
            Reveal(lines[index - 1], Line(index - 1).Length);
        }
        WorkspacePicker.Action(more, "Go to line", "Forward", Jump);
        number.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; Jump(); } };
        var wrap = new CheckBox { Content = "Wrap", Margin = new Thickness(5), IsChecked = true };
        more.Children.Add(wrap);
        more.Children.Add(RememberSize(dialog, "reports"));
        wrap.Click += (_, _) =>
        {
            text.TextWrapping = wrap.IsChecked == true ? TextWrapping.Wrap : TextWrapping.NoWrap;
            text.HorizontalScrollBarVisibility = wrap.IsChecked == true ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        };
        var mono = new CheckBox { Content = "Monospace", Margin = new Thickness(5) };
        more.Children.Add(mono);
        mono.Click += (_, _) =>
        {
            if (mono.IsChecked == true) text.FontFamily = WorkspaceFonts.Resolve("Consolas");
            else text.ClearValue(Control.FontFamilyProperty);
        };
        var zoom = new ComboBox { ItemsSource = new[] { "100%", "125%", "150%", "200%" }, SelectedIndex = 0 };
        more.Children.Add(new Label { Content = "Text size", Target = zoom });
        System.Windows.Automation.AutomationProperties.SetName(zoom, "Report text size");
        more.Children.Add(zoom);
        dialog.Loaded += (_, _) =>
        {
            double initial = text.FontSize;
            zoom.SelectionChanged += (_, _) => { if (zoom.SelectedIndex >= 0) text.FontSize = initial * new[] { 1d, 1.25, 1.5, 2 }[zoom.SelectedIndex]; };
        };
        void Copy(string value)
        {
            if (value.Length == 0) { feedback.Text = "Nothing selected to copy."; return; }
            WorkspacePicker.CopyText(value, message => feedback.Text = message);
        }
        WorkspacePicker.Action(more, "Copy selection", "Copy", () => Copy(text.SelectedText));
        WorkspacePicker.Action(more, "Copy line", "Copy", () => Copy(Line(CurrentLine())));
        WorkspacePicker.Action(more, "Prepare excerpt…", "Edit", () => PrepareExcerpt(dialog, original, text.SelectionStart, text.SelectionLength));
        var copyMatches = WorkspacePicker.Action(more, "Copy matching lines", "Copy", () =>
        {
            var hits = matches.Select(offset => lines.BinarySearch(offset)).Select(index => index >= 0 ? index : ~index - 1).Distinct();
            Copy(string.Join(Environment.NewLine, hits.Select(Line)));
        });
        WorkspacePicker.Action(more, "Find selection", "Search", () =>
        {
            if (text.SelectionLength > 0) { query.Text = text.SelectedText; query.Focus(); }
        });
        var review = new Menu { Background = Brushes.Transparent };
        options.Children.Add(review);
        var marked = WorkspacePicker.MenuGroup(review, "_Marks", "Note");
        var navigation = WorkspacePicker.MenuGroup(review, "_Navigate", "Forward");
        var inspect = WorkspacePicker.MenuGroup(review, "_Inspect", "Search");
        var marks = new SortedSet<int>();
        var trail = new Stack<(int Offset, int Length)>();
        int? anchor = null;

        void Visit(int first, int last)
        {
            trail.Push((text.SelectionStart, text.SelectionLength));
            text.Focus();
            Reveal(lines[first], lines[last] + Line(last).Length - lines[first]);
            feedback.Text = $"Line {first + 1}" + (marks.Contains(first) ? " · Marked" : "");
        }

        void Scan(Func<int, bool> include, int step = 1)
        {
            int start = CurrentLine();
            for (int i = 1; i <= lines.Count; i++)
            {
                int candidate = (start + i * step + lines.Count) % lines.Count;
                if (!include(candidate)) continue;
                Visit(candidate, candidate);
                return;
            }
            feedback.Text = "No qualifying lines in this report.";
        }

        WorkspacePicker.MenuAction(marked, "Toggle mark", () =>
        {
            int index = CurrentLine();
            if (!marks.Add(index)) marks.Remove(index);
            feedback.Text = $"Line {index + 1} {(marks.Contains(index) ? "marked" : "unmarked")} · {marks.Count} marked";
        });
        WorkspacePicker.MenuAction(marked, "Next mark", () => Scan(marks.Contains));
        WorkspacePicker.MenuAction(marked, "Previous mark", () => Scan(marks.Contains, -1));
        WorkspacePicker.MenuAction(marked, "Copy marked lines", () => Copy(string.Join(Environment.NewLine, marks.Select(Line))));
        WorkspacePicker.MenuAction(marked, "Copy line references", () => Copy(string.Join(", ", marks.Select(i => i + 1))));
        WorkspacePicker.MenuAction(marked, "Clear marks", () =>
        {
            marks.Clear();
            feedback.Text = "All marks cleared.";
        });
        WorkspacePicker.MenuAction(navigation, "Return to last location", () =>
        {
            if (!trail.TryPop(out var prior)) { feedback.Text = "No earlier review location."; return; }
            text.Focus();
            Reveal(prior.Offset, prior.Length);
            feedback.Text = $"Returned to line {CurrentLine() + 1}.";
        });
        WorkspacePicker.MenuAction(navigation, "Select paragraph", () =>
        {
            int first = CurrentLine(), last = first;
            if (string.IsNullOrWhiteSpace(Line(first))) { feedback.Text = "Choose a nonblank line."; return; }
            while (first > 0 && !string.IsNullOrWhiteSpace(Line(first - 1))) first--;
            while (last + 1 < lines.Count && !string.IsNullOrWhiteSpace(Line(last + 1))) last++;
            Visit(first, last);
        });
        WorkspacePicker.MenuAction(navigation, "Set range start", () =>
        {
            anchor = CurrentLine();
            feedback.Text = $"Range starts at line {anchor + 1}. Move to the other end and choose Select range.";
        });
        WorkspacePicker.MenuAction(navigation, "Select range", () =>
        {
            if (anchor is not int saved) { feedback.Text = "Set range start first."; return; }
            Visit(Math.Min(saved, CurrentLine()), Math.Max(saved, CurrentLine()));
        });
        WorkspacePicker.MenuAction(marked, "Mark search hits", () =>
        {
            foreach (int offset in matches)
            {
                int index = lines.BinarySearch(offset);
                marks.Add(index >= 0 ? index : ~index - 1);
            }
            feedback.Text = $"{matches.Count} hits · {marks.Count} lines marked in total.";
        });
        WorkspacePicker.MenuAction(navigation, "Next paragraph", () =>
            Scan(i => !string.IsNullOrWhiteSpace(Line(i)) && (i == 0 || string.IsNullOrWhiteSpace(Line(i - 1)))));
        WorkspacePicker.MenuAction(inspect, "Next repeated line", () =>
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var repeats = new HashSet<int>();
            for (int i = 0; i < lines.Count; i++)
            {
                string value = Line(i);
                if (!string.IsNullOrWhiteSpace(value) && !seen.Add(value)) repeats.Add(i);
            }
            Scan(repeats.Contains);
        });
        WorkspacePicker.MenuAction(inspect, "Longest line", () =>
        {
            int longest = Enumerable.Range(0, lines.Count).MaxBy(i => Line(i).Length);
            Visit(longest, longest);
        });
        WorkspacePicker.MenuAction(inspect, "Next trailing space", () => Scan(i => Line(i) is [.., ' ' or '\t']));
        WorkspacePicker.MenuAction(inspect, "Next tab", () => Scan(i => Line(i).Contains('\t')));
        WorkspacePicker.MenuAction(inspect, "Next error", () => Scan(i => Line(i).Contains("error", StringComparison.OrdinalIgnoreCase)));
        WorkspacePicker.MenuAction(inspect, "Next warning", () => Scan(i => Line(i).Contains("warning", StringComparison.OrdinalIgnoreCase)));
        WorkspacePicker.MenuAction(inspect, "Next web link", () => Scan(i =>
            Line(i).Contains("https://", StringComparison.OrdinalIgnoreCase) || Line(i).Contains("http://", StringComparison.OrdinalIgnoreCase)));
        WorkspacePicker.MenuAction(marked, "Mark blank separators", () =>
        {
            for (int i = 0; i < lines.Count; i++)
                if (string.IsNullOrWhiteSpace(Line(i))) marks.Add(i);
            feedback.Text = $"{marks.Count} lines marked including separators.";
        });
        int SelectionEndLine()
        {
            int end = text.SelectionStart + Math.Max(0, text.SelectionLength - 1);
            int index = lines.BinarySearch(end);
            return index >= 0 ? index : ~index - 1;
        }
        IEnumerable<int> SelectionLines() => Enumerable.Range(CurrentLine(), SelectionEndLine() - CurrentLine() + 1);
        void ChangeMarks(IEnumerable<int> indices, bool remove = false)
        {
            if (remove) marks.ExceptWith(indices);
            else marks.UnionWith(indices);
            feedback.Text = $"{marks.Count} lines marked in total.";
        }
        WorkspacePicker.MenuAction(marked, "Mark selected lines", () => ChangeMarks(SelectionLines()));
        WorkspacePicker.MenuAction(marked, "Unmark selected lines", () => ChangeMarks(SelectionLines(), true));
        WorkspacePicker.MenuAction(marked, "Invert marks", () =>
        {
            marks.SymmetricExceptWith(Enumerable.Range(0, lines.Count));
            feedback.Text = $"{marks.Count} lines marked in total.";
        });
        WorkspacePicker.MenuAction(marked, "Mark errors and warnings", () => ChangeMarks(
            Enumerable.Range(0, lines.Count).Where(i => Line(i).Contains("warning", StringComparison.OrdinalIgnoreCase) ||
                Line(i).Contains("error", StringComparison.OrdinalIgnoreCase))));
        WorkspacePicker.MenuAction(marked, "Mark surrounding lines", () => ChangeMarks(
            marks.SelectMany(i => new[] { i - 1, i + 1 }).Where(i => i >= 0 && i < lines.Count).ToArray()));
        WorkspacePicker.MenuAction(marked, "Copy marks with line numbers", () =>
            Copy(string.Join(Environment.NewLine, marks.Select(i => $"{i + 1}: {Line(i)}"))));
        WorkspacePicker.MenuAction(navigation, "Previous paragraph", () =>
            Scan(i => !string.IsNullOrWhiteSpace(Line(i)) && (i == 0 || string.IsNullOrWhiteSpace(Line(i - 1))), -1));
        WorkspacePicker.MenuAction(navigation, "Select complete lines", () => Visit(CurrentLine(), SelectionEndLine()));
        WorkspacePicker.MenuAction(navigation, "Return to range start", () =>
        {
            if (anchor is int saved) Visit(saved, saved);
            else feedback.Text = "Set range start first.";
        });
        WorkspacePicker.MenuAction(navigation, "Next unmarked line", () => Scan(i => !marks.Contains(i) && !string.IsNullOrWhiteSpace(Line(i))));
        WorkspacePicker.MenuAction(inspect, "Next unfinished item", () => Scan(i =>
            Line(i).Contains("TODO", StringComparison.OrdinalIgnoreCase) || Line(i).Contains("[ ]", StringComparison.Ordinal)));
        WorkspacePicker.MenuAction(inspect, "Next line with mixed indentation", () => Scan(i =>
        {
            string value = Line(i);
            string indent = value[..(value.Length - value.TrimStart().Length)];
            return indent.Contains(' ') && indent.Contains('\t');
        }));
        WorkspacePicker.MenuAction(inspect, "Next line over 120 characters", () => Scan(i => Line(i).Length > 120));
        WorkspacePicker.MenuAction(inspect, "Count words in selection or report", () =>
        {
            string value = text.SelectionLength > 0 ? text.SelectedText : original;
            int count = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
            feedback.Text = $"{(text.SelectionLength > 0 ? "Selection" : "Report")}: {count} whitespace-separated words.";
        });
        WorkspacePicker.MenuAction(inspect, "Copy distinct nonblank lines", () =>
            Copy(string.Join(Environment.NewLine, Enumerable.Range(0, lines.Count).Select(Line)
                .Where(line => !string.IsNullOrWhiteSpace(line)).Distinct(StringComparer.Ordinal))));
        var stats = new TextBlock { TextWrapping = TextWrapping.Wrap };
        tools.Children.Add(stats);
        void Describe() => stats.Text = $"{lines.Count} lines · {original.Length} characters · Line {CurrentLine() + 1} · {text.SelectionLength} selected";
        text.SelectionChanged += (_, _) => Describe();
        text.IsInactiveSelectionHighlightEnabled = true;
        static bool Word(char value) => char.IsLetterOrDigit(value) || value == '_';
        void Search()
        {
            matches.Clear();
            position = -1;
            string term = query.Text;
            if (term.Length > 0)
            {
                var comparison = exact.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                for (int i = 0; (i = original.IndexOf(term, i, comparison)) >= 0; i += term.Length)
                    if (whole.IsChecked != true || ((i == 0 || !Word(original[i - 1])) &&
                        (i + term.Length == original.Length || !Word(original[i + term.Length])))) matches.Add(i);
            }
            copyMatches.IsEnabled = next.IsEnabled = previous.IsEnabled = matches.Count > 0;
            if (term.Length > 0) Move(1);
            else feedback.Text = "";
        }
        query.TextChanged += (_, _) => Search();
        exact.Click += (_, _) => Search();
        whole.Click += (_, _) => Search();
        WorkspacePicker.Action(options, "Reset search", "Refresh", () =>
        {
            whole.IsChecked = exact.IsChecked = false;
            query.Clear();
            text.Select(0, 0);
            text.ScrollToHome();
            query.Focus();
        });
        dialog.PreviewKeyDown += (_, e) =>
        {
            var keys = System.Windows.Input.Keyboard.Modifiers;
            if (e.Key == System.Windows.Input.Key.F && keys == System.Windows.Input.ModifierKeys.Control)
            { query.Focus(); query.SelectAll(); e.Handled = true; }
            else if (e.Key == System.Windows.Input.Key.F3 || (query.IsKeyboardFocused && e.Key == System.Windows.Input.Key.Enter))
            { Move(keys.HasFlag(System.Windows.Input.ModifierKeys.Shift) ? -1 : 1); e.Handled = true; }
        };
        Describe();
        Search();
        root.Children.Add(Band(tools, Dock.Top));
        root.Children.Add(Surface(text, 4));
        dialog.Content = root;
        Show(dialog, owner);
    }

    /// <summary>Marks pinned bands that may need their own overflow fallback.</summary>
    private sealed class BandViewport : ScrollViewer { }

    /// <summary>Preferred unzoomed DIPs by fixed surface kind. No task names or coordinates.</summary>
    private static readonly Dictionary<string, Size> Sizes = new();
    private static readonly object GeometryGate = new();

    /// <summary>Restores a per-process preference before monitor and workspace constraints apply.</summary>
    /// <param name="dialog">Resizable picker or report.</param>
    /// <param name="kind">Fixed key independent of report contents.</param>
    /// <returns>Opt-in toggle to place under secondary controls.</returns>
    internal static CheckBox RememberSize(Window dialog, string kind)
    {
        bool saved = Sizes.TryGetValue(kind, out Size size);
        if (saved)
        {
            dialog.Resources["SessionSizeRestored"] = true;
            dialog.Width = size.Width;
            dialog.Height = size.Height;
        }
        var option = new CheckBox { Content = "Remember size until restart", IsChecked = saved, Margin = new Thickness(4) };
        dialog.Closed += (_, _) =>
        {
            if (option.IsChecked != true) Sizes.Remove(kind);
            else if (dialog.WindowState == WindowState.Normal && dialog.ActualWidth > 0 && dialog.ActualHeight > 0)
            {
                double zoom = dialog.Resources["WorkspaceZoomFactor"] is double factor ? factor : 1;
                Sizes[kind] = new Size(dialog.ActualWidth / zoom, dialog.ActualHeight / zoom);
            }
        };
        return option;
    }

    /// <summary>Protects the fill child while preserving control instances and keyboard order.</summary>
    /// <param name="root">Finite-height dock layout in unscaled coordinates.</param>
    private static void ReserveBody(DockPanel root)
    {
        var bands = root.Children.OfType<Border>().Where(item => item.Child is BandViewport).ToArray();
        if (bands.Length == 0) return;
        void Resize()
        {
            if (root.ActualHeight <= 0) return;
            double share = root.ActualHeight * 0.52 / bands.Length;
            foreach (var band in bands)
            {
                double limit = bands.Length == 1 ? root.ActualHeight * 0.36 : share;
                band.MaxHeight = Math.Max(1, limit - band.Margin.Top - band.Margin.Bottom);
            }
        }
        root.Loaded += (_, _) => Resize();
        root.SizeChanged += (_, _) => Resize();
    }

    /// <summary>Native MONITORINFO with both rectangles expressed as screen edges.</summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct MonitorBounds
    {
        public int Size;
        public int ScreenLeft, ScreenTop, ScreenRight, ScreenBottom;
        public int Left, Top, Right, Bottom;
        public int Flags;
    }

    /// <summary>Finds the owner's display without moving the window.</summary>
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr handle, uint flags);

    /// <summary>Reads monitor and usable work rectangles, failing if the display disconnected.</summary>
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorBounds info);

    /// <summary>Converts the owner monitor's usable work rectangle into WPF units.</summary>
    /// <param name="owner">Parent window or null during startup.</param>
    /// <returns>Monitor-aware work area with finite positive dimensions.</returns>
    private static DialogWorkArea AvailableWorkArea(Window? owner)
    {
        if (owner is not null && PresentationSource.FromVisual(owner) is System.Windows.Interop.HwndSource source)
        {
            var info = new MonitorBounds { Size = System.Runtime.InteropServices.Marshal.SizeOf<MonitorBounds>() };
            if (GetMonitorInfo(MonitorFromWindow(source.Handle, 2), ref info))
            {
                var dpi = VisualTreeHelper.GetDpi(owner);
                double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1;
                double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1;
                var area = new DialogWorkArea(info.Left / scaleX, info.Top / scaleY,
                    (info.Right - info.Left) / scaleX, (info.Bottom - info.Top) / scaleY);
                if (area.IsValid) return area;
            }
        }
        Rect work = SystemParameters.WorkArea;
        return new DialogWorkArea(work.Left, work.Top, work.Width, work.Height);
    }

    /// <summary>Converts the owner monitor's work area into WPF units before applying workspace zoom.</summary>
    /// <param name="owner">Parent window or null during startup.</param>
    /// <returns>Available size or the primary display fallback.</returns>
    private static Size AvailableArea(Window? owner)
    {
        DialogWorkArea area = AvailableWorkArea(owner);
        return new Size(area.Width, area.Height);
    }

    /// <summary>Clears per-process remembered sizes and persisted dialog geometry after explicit user reset.</summary>
    /// <param name="store">Workspace-level store whose geometry file is reset after a backup.</param>
    /// <returns>Empty geometry book.</returns>
    internal static DialogGeometryBook ResetRememberedGeometry(FocusLocalStore store)
    {
        lock (GeometryGate)
        {
            Sizes.Clear();
            return store.ResetDialogGeometry();
        }
    }

    /// <summary>Centers a dialog on its existing owner and limits its size to the available work area.</summary>
    /// <param name="dialog">Window to display.</param>
    /// <param name="owner">Existing owner, if available.</param>
    /// <returns>Modal result.</returns>
    internal static bool? Show(Window dialog, Window? owner)
    {
        if (owner is not null && dialog.Owner != owner)
            dialog.Owner = owner;
        ApplyPalette(dialog, owner);
        WorkspaceDesign.Apply(dialog);
        double scale = owner?.TryFindResource("WorkspaceZoomFactor") is double factor ? factor : 1;
        dialog.Resources["WorkspaceZoomFactor"] = scale;
        if (scale != 1 && dialog.Content is FrameworkElement content)
        {
            var transform = new TransformGroup();
            if (content.LayoutTransform is { } existing && !existing.Value.IsIdentity)
                transform.Children.Add(existing);
            transform.Children.Add(new ScaleTransform(scale, scale));
            content.LayoutTransform = transform;
            if (double.IsFinite(dialog.Width)) dialog.Width *= scale;
            if (double.IsFinite(dialog.Height)) dialog.Height *= scale;
            dialog.MinWidth *= scale;
            dialog.MinHeight *= scale;
        }
        WorkspacePicker.EnableActionArrows(dialog);
        dialog.ShowInTaskbar = false;
        dialog.WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        bool rememberGeometry = dialog.SizeToContent == SizeToContent.Manual && dialog.ResizeMode != ResizeMode.NoResize &&
            double.IsFinite(dialog.Width) && double.IsFinite(dialog.Height) && dialog.Content is not ContentFittingForm;
        string geometryKey = DialogGeometry.KeyFor(dialog.GetType().FullName ?? dialog.GetType().Name, dialog.Title, dialog.Tag as string);
        DialogGeometryEntry? savedGeometry = null;
        if (rememberGeometry)
        {
            try
            {
                lock (GeometryGate)
                    savedGeometry = new FocusLocalStore().LoadDialogGeometry().Find(geometryKey);
            }
            catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException or FormatException or System.Text.Json.JsonException)
            {
                savedGeometry = null;
            }
        }
        Size area = AvailableArea(owner);
        double width = area.Width;
        double height = area.Height;
        if (dialog.Content is DockPanel panel && panel is not ContentFittingForm && dialog.SizeToContent == SizeToContent.Manual)
        {
            ReserveBody(panel);
            dialog.MinHeight = Math.Max(dialog.MinHeight, 380 * scale);
            dialog.MinWidth = Math.Max(dialog.MinWidth, 360 * scale);
            if (double.IsFinite(dialog.Height)) dialog.Height = Math.Max(dialog.Height, dialog.MinHeight);
        }
        // A nested prompt may be smaller than the workspace; do not inherit that prompt's bounds.
        Window? workspace = owner;
        while (workspace?.Owner is { } parent)
            workspace = parent;
        if (workspace is not null && workspace.ActualWidth > 0 && workspace.ActualHeight > 0)
        {
            width = Math.Min(width, workspace.ActualWidth);
            height = Math.Min(height, workspace.ActualHeight);
        }
        width = Math.Max(1, width - 24);
        height = Math.Max(1, height - 24);
        if (dialog.Content is DockPanel fitting && (fitting is ContentFittingForm || dialog.SizeToContent != SizeToContent.Manual))
        {
            // Use the available ceiling rather than feeding the form's desired height back into measure.
            var bands = fitting.Children.OfType<Border>().Where(item => item.Child is BandViewport).ToArray();
            double ceiling = Math.Min(height, dialog.MaxHeight) / scale - 2 * Outer - 48;
            foreach (var band in bands)
                band.MaxHeight = Math.Max(1, ceiling * 0.7 / Math.Max(2, bands.Length) - Gap);
        }
        dialog.MinWidth = Math.Min(dialog.MinWidth, Math.Min(width, dialog.MaxWidth));
        dialog.MinHeight = Math.Min(dialog.MinHeight, Math.Min(height, dialog.MaxHeight));
        dialog.MaxWidth = Math.Min(dialog.MaxWidth, width);
        dialog.MaxHeight = Math.Min(dialog.MaxHeight, height);
        if (double.IsFinite(dialog.Width))
            dialog.Width = Math.Min(dialog.Width, dialog.MaxWidth);
        // Preserve editing space at reduced zoom unless the user already chose a window size.
        if (rememberGeometry && savedGeometry is null && scale < 1 && dialog.Width >= 640 * scale &&
            dialog.Height >= 460 * scale && !dialog.Resources.Contains("SessionSizeRestored"))
        {
            dialog.Width = Math.Min(dialog.Width / scale, dialog.MaxWidth);
            dialog.Height = Math.Min(dialog.Height / scale, dialog.MaxHeight);
        }
        if (rememberGeometry)
        {
            DialogPlacement placement = DialogGeometry.Resolve(savedGeometry, AvailableWorkArea(owner),
                dialog.Width, dialog.Height, dialog.MinWidth, dialog.MinHeight, dialog.MaxWidth, dialog.MaxHeight, scale);
            if (savedGeometry is not null)
            {
                dialog.Width = placement.Width;
                dialog.Height = placement.Height;
                if (placement.HasPosition)
                {
                    dialog.WindowStartupLocation = WindowStartupLocation.Manual;
                    dialog.Left = placement.Left;
                    dialog.Top = placement.Top;
                }
            }
        }
        if (dialog.Content is ContentFittingForm)
        {
            // WPF measures the form at the bounded width; the scrolling body gets the remaining
            // space only after the natural height reaches MaxHeight.
            dialog.SizeToContent = SizeToContent.Height;
            dialog.ClearValue(FrameworkElement.HeightProperty);
        }
        else if (double.IsFinite(dialog.Height))
            dialog.Height = Math.Min(dialog.Height, dialog.MaxHeight);
        bool? result = dialog.ShowDialog();
        if (rememberGeometry && dialog.WindowState == WindowState.Normal)
        {
            double actualWidth = dialog.ActualWidth > 0 ? dialog.ActualWidth : dialog.Width;
            double actualHeight = dialog.ActualHeight > 0 ? dialog.ActualHeight : dialog.Height;
            bool hasPosition = double.IsFinite(dialog.Left) && double.IsFinite(dialog.Top);
            DialogGeometryEntry? entry = DialogGeometry.CreateEntry(geometryKey, actualWidth / scale, actualHeight / scale,
                dialog.Left, dialog.Top, hasPosition);
            if (entry is not null)
            {
                try
                {
                    lock (GeometryGate)
                    {
                        var store = new FocusLocalStore();
                        DialogGeometryBook book = store.LoadDialogGeometry();
                        DialogGeometryEntry? existing = book.Find(geometryKey);
                        if (existing != entry)
                            store.SaveDialogGeometry(book.With(entry));
                    }
                }
                catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException or FormatException or System.Text.Json.JsonException)
                {
                    // Layout memory is optional; dialogs still close normally if storage is unavailable.
                }
            }
        }
        return result;
    }

    /// <summary>Prepares a temporary filtered copy without changing the original report or clipboard on entry.</summary>
    /// <param name="owner">Read-only report.</param>
    /// <param name="original">Snapshot shown to the reader.</param>
    /// <param name="offset">Current selection or insertion position.</param>
    /// <param name="length">Selected character count.</param>
    private static void PrepareExcerpt(Window owner, string original, int offset, int length)
    {
        var lines = original.ReplaceLineEndings("\n").Split('\n');
        int Row(int position) => original[..position].ReplaceLineEndings("\n").Count(c => c == '\n') + 1;
        var dialog = new Window { Title = "Prepare report excerpt", Width = 660, MinWidth = 320,
            MaxHeight = SystemParameters.WorkArea.Height, SizeToContent = SizeToContent.Height };
        var body = new StackPanel();
        var footer = Actions();
        dialog.Content = Form(Heading(dialog.Title, "Edit", "Check the complete preview before copying. Literal masking cannot guarantee removal of private information."), body, footer);
        var note = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(note, System.Windows.Automation.AutomationLiveSetting.Polite);
        var preview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MinLines = 3, MaxLines = 10,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var copy = WorkspacePicker.Action(footer, "Copy preview", "Copy", () =>
            WorkspacePicker.CopyText(preview.Text, value => note.Text = value));
        WorkspacePicker.Action(footer, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void Invalidate()
        {
            preview.Clear();
            note.Text = "Choose Preview to check the result.";
            copy.IsEnabled = false;
        }
        TextBox Field(Panel parent, string name, string value)
        {
            var box = new TextBox { Text = value, MinWidth = 64 };
            parent.Children.Add(new Label { Content = name, Target = box });
            parent.Children.Add(box);
            box.TextChanged += (_, _) => Invalidate();
            return box;
        }
        var range = new WrapPanel();
        body.Children.Add(range);
        var first = Field(range, "From", "1");
        var last = Field(range, "Through", lines.Length.ToString());
        var context = Field(range, "Surrounding lines", "0");
        WorkspacePicker.Action(range, "Selection lines", "List", () =>
        {
            first.Text = Row(offset).ToString();
            last.Text = Row(offset + Math.Max(0, length - 1)).ToString();
        });
        WorkspacePicker.Action(range, "Whole report", "Expand", () => { first.Text = "1"; last.Text = lines.Length.ToString(); });
        var include = Field(body, "Keep lines containing", "");
        var exclude = Field(body, "Always omit lines containing", "");
        var mask = Field(body, "Mask literal text · one per line, all letter cases", "");
        mask.AcceptsReturn = true;
        mask.MinLines = 2;
        mask.MaxLines = 5;
        mask.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        var options = new WrapPanel();
        body.Children.Add(options);
        CheckBox Toggle(string name)
        {
            var option = new CheckBox { Content = name, Margin = new Thickness(4) };
            options.Children.Add(option);
            option.Click += (_, _) => Invalidate();
            return option;
        }
        var exact = Toggle("Case-sensitive filters");
        var nonblank = Toggle("Omit blanks");
        var unique = Toggle("Keep first occurrence");
        var trim = Toggle("Trim line ends");
        var number = Toggle("Source line numbers");
        var reverse = Toggle("Reverse order");
        var style = new ComboBox { ItemsSource = new[] { "Plain text", "Markdown quote", "Indented code" }, SelectedIndex = 0 };
        body.Children.Add(new Label { Content = "Copy format", Target = style });
        body.Children.Add(style);
        style.SelectionChanged += (_, _) => Invalidate();
        body.Children.Add(new Label { Content = "Exact output", Target = preview });
        body.Children.Add(preview);
        body.Children.Add(note);
        WorkspacePicker.Action(footer, "Preview", "Search", () =>
        {
            Invalidate();
            if (!int.TryParse(first.Text, out int start) || !int.TryParse(last.Text, out int end) ||
                !int.TryParse(context.Text, out int nearby) || start < 1 || end < start || end > lines.Length || nearby < 0)
            { note.Text = $"Choose lines 1 to {lines.Length} in order and nonnegative context."; return; }
            var output = new ReportExcerpt(start, end, include.Text, exclude.Text, nearby, mask.Text,
                exact.IsChecked == true, nonblank.IsChecked == true, unique.IsChecked == true, trim.IsChecked == true,
                number.IsChecked == true, reverse.IsChecked == true, style.SelectedIndex).Render(lines);
            preview.Text = output.Text;
            note.Text = $"{output.Count} of {lines.Length} lines · {output.Text.Length} characters";
            copy.IsEnabled = output.Text.Length > 0;
        });
        Invalidate();
        Show(dialog, owner);
    }
}
