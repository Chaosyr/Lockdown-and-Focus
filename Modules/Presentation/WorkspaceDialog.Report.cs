using Lockdown_and_Focus.Markdown;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Keeps the report viewer and its transient search and line marks together.</summary>
internal static partial class WorkspaceDialog
{
    /// <summary>Displays a selectable local report with explicit copying and a pinned close action.</summary>
    internal static void ShowReport(Window? owner, string title, string report)
    {
        var dialog = new Window { Title = title, Width = 760, Height = 500, MinWidth = 320, MinHeight = 260 };
        var root = new DockPanel { Margin = new Thickness(Outer) };
        root.Children.Add(Band(Heading(title, "Info"), Dock.Top));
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
        var find = Details("Find and review  ·  Ctrl+F", tools);
        void OpenSearch()
        {
            find.IsExpanded = true;
            query.UpdateLayout();
            query.Focus();
            query.SelectAll();
        }
        find.Collapsed += (sender, args) =>
        {
            if (ReferenceEquals(args.OriginalSource, find))
                find.Header = query.Text.Length == 0 ? "Find and review  ·  Ctrl+F" : $"Find and review  ·  {query.Text.Length} characters in search";
        };
        find.Expanded += (_, _) => find.Header = "Find and review  ·  Ctrl+F";
        tools.Children.Add(new Label { Content = "Find in report", Target = query });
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
        var advanced = new Expander { Header = "Line navigation, display and copying", Content = more };
        tools.Children.Add(advanced);
        var number = new TextBox { MinWidth = 62, VerticalContentAlignment = VerticalAlignment.Center };
        more.Children.Add(new Label { Content = "Line · Ctrl+G", Target = number });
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
        WorkspacePicker.Action(more, "Find selection · Ctrl+Shift+F", "Search", () =>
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
        // Defer parsing until the reader opens an outline command. Report text is immutable.
        var headings = new Lazy<NotebookMarkdownParser.OutlineHeading[]>(() =>
            NotebookMarkdownParser.Outline(original).Where(item => item.Line >= 0 && item.Line < lines.Count).ToArray());
        var outline = WorkspacePicker.MenuGroup(navigation, "Headings", "List");
        void HeadingJump(int direction)
        {
            if (headings.Value.Length == 0) { feedback.Text = "No Markdown headings."; return; }
            int current = CurrentLine();
            var target = direction > 0
                ? headings.Value.FirstOrDefault(entry => entry.Line > current) ?? headings.Value.First()
                : headings.Value.LastOrDefault(entry => entry.Line < current) ?? headings.Value.Last();
            Visit(target.Line, target.Line);
        }
        WorkspacePicker.MenuAction(outline, "Next heading", () => HeadingJump(1));
        WorkspacePicker.MenuAction(outline, "Previous heading", () => HeadingJump(-1));
        WorkspacePicker.MenuAction(outline, "Select section", () =>
        {
            var start = headings.Value.LastOrDefault(entry => entry.Line <= CurrentLine());
            if (start is null) { feedback.Text = "Move into a section first."; return; }
            int end = headings.Value.FirstOrDefault(entry => entry.Line > start.Line && entry.Level <= start.Level)?.Line ?? lines.Count;
            Visit(start.Line, end - 1);
        });
        WorkspacePicker.MenuAction(outline, "Copy outline", () =>
            Copy(string.Join(Environment.NewLine, headings.Value.Select(entry => entry.Label))));
        IEnumerable<int> AllLines() => Enumerable.Range(0, lines.Count);
        bool Unfinished(int i) => Line(i).Contains("TODO", StringComparison.OrdinalIgnoreCase) || Line(i).Contains("[ ]", StringComparison.Ordinal);
        bool Checked(int i) => Line(i).Contains("[x]", StringComparison.OrdinalIgnoreCase);
        var tasks = WorkspacePicker.MenuGroup(inspect, "Checklist", "Tasks");
        WorkspacePicker.MenuAction(tasks, "Mark unfinished items", () => ChangeMarks(AllLines().Where(Unfinished)));
        WorkspacePicker.MenuAction(tasks, "Next checked item", () => Scan(Checked));
        WorkspacePicker.MenuAction(tasks, "Copy unfinished items", () =>
            Copy(string.Join(Environment.NewLine, AllLines().Where(Unfinished).Select(Line))));
        WorkspacePicker.MenuAction(tasks, "Count checked and unchecked lines", () =>
            feedback.Text = $"{AllLines().Count(Checked)} checked · {AllLines().Count(i => Line(i).Contains("[ ]", StringComparison.Ordinal))} unchecked");
        var cleanup = WorkspacePicker.MenuGroup(marked, "Review lines", "List");
        var repeated = new Lazy<IGrouping<string, int>[]>(() => AllLines().Where(i => !string.IsNullOrWhiteSpace(Line(i)))
            .GroupBy(Line, StringComparer.Ordinal).Where(group => group.Count() > 1).ToArray());
        WorkspacePicker.MenuAction(cleanup, "Mark all repeated lines", () =>
            ChangeMarks(repeated.Value.SelectMany(group => group)));
        WorkspacePicker.MenuAction(cleanup, "Copy repetition counts", () =>
            Copy(string.Join(Environment.NewLine, repeated.Value.Select(group => $"{group.Count()} × {group.Key}"))));
        WorkspacePicker.MenuAction(cleanup, "Unmark blank lines", () =>
            ChangeMarks(AllLines().Where(i => string.IsNullOrWhiteSpace(Line(i))), true));
        WorkspacePicker.MenuAction(cleanup, "Copy nonblank lines", () =>
            Copy(string.Join(Environment.NewLine, AllLines().Select(Line).Where(value => !string.IsNullOrWhiteSpace(value)))));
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
        WorkspacePicker.MenuAction(inspect, "Next unfinished item", () => Scan(Unfinished));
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
            if (e.Key == System.Windows.Input.Key.G && keys == System.Windows.Input.ModifierKeys.Control)
            {
                find.IsExpanded = advanced.IsExpanded = true;
                number.UpdateLayout();
                number.Focus();
                number.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == System.Windows.Input.Key.F && keys == (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift)
                && text.SelectionLength > 0)
            {
                query.Text = text.SelectedText;
                OpenSearch();
                e.Handled = true;
            }
            else if (e.Key == System.Windows.Input.Key.F && keys == System.Windows.Input.ModifierKeys.Control)
            { OpenSearch(); e.Handled = true; }
            else if (e.Key == System.Windows.Input.Key.F3 || (query.IsKeyboardFocused && e.Key == System.Windows.Input.Key.Enter))
            { if (!find.IsExpanded) OpenSearch(); Move(keys.HasFlag(System.Windows.Input.ModifierKeys.Shift) ? -1 : 1); e.Handled = true; }
        };
        dialog.Loaded += (_, _) => text.Focus();
        Describe();
        Search();
        root.Children.Add(Band(find, Dock.Top));
        root.Children.Add(Surface(text, 4));
        dialog.Content = root;
        Show(dialog, owner);
    }
}
