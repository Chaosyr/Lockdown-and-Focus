using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Automation;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private HashSet<string> personalWords = new(StringComparer.OrdinalIgnoreCase);
    private bool dictionaryLoaded;
    private readonly NativeEnglishLexicon manualEnglishLexicon = new();
    private HashSet<string> ignoredSessionWords = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Loads words without silently replacing an unreadable dictionary.</summary>
    private bool LoadPersonalDictionary()
    {
        if (dictionaryLoaded) return true;
        try
        {
            personalWords = focusStore.LoadNotebookDictionary();
            dictionaryLoaded = true;
            return true;
        }
        catch (Exception exception) { Status.Text = "Could not load personal dictionary: " + exception.Message; return false; }
    }

    /// <summary>Manual spelling uses the same accepted vocabulary and native dialect cache as automatic analysis.</summary>
    private bool AcceptEnglishVariant(string source, int start, int length)
    {
        string word = NotebookDictionary.WordAt(source, start, length);
        return NotebookDictionary.IsWord(word) &&
            (NotebookDictionary.Accepts(word, personalWords) ||
             ignoredSessionWords.Contains(NotebookDictionary.Normalize(word)) ||
             manualEnglishLexicon.Accepts(word));
    }

    /// <summary>Ignores a word in both panes until the task session ends.</summary>
    private void IgnoreSessionWord(string word)
    {
        if (!NotebookDictionary.IsWord(word)) return;
        var next = ignoredSessionWords.ToHashSet(StringComparer.OrdinalIgnoreCase);
        next.Add(NotebookDictionary.Normalize(word));
        ignoredSessionWords = next;
        InvalidateAutomaticSpelling();
        RefreshNotebookSpelling();
    }

    /// <summary>Saves accepted vocabulary only; refreshes both notebook panes.</summary>
    private bool SavePersonalWords(HashSet<string> words)
    {
        if (closing || !LoadPersonalDictionary()) return false;
        try
        {
            focusStore.SaveNotebookDictionary(words);
            personalWords = words;
            InvalidateAutomaticSpelling();
            RefreshNotebookSpelling();
            Status.Text = $"Personal dictionary saved ({words.Count:N0} entries).";
            return true;
        }
        catch (Exception exception) { Status.Text = "Could not save dictionary: " + exception.Message; return false; }
    }

    /// <summary>Adds a word for all tasks and future sessions without modifying the manuscript.</summary>
    private void AddPersonalWord(string word)
    {
        if (!NotebookDictionary.IsWord(word) || !LoadPersonalDictionary()) return;
        var draft = personalWords.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (draft.Add(NotebookDictionary.Normalize(word))) SavePersonalWords(draft);
    }

    /// <summary>Edits, imports and exports plain-text vocabulary; changes are saved only on acceptance.</summary>
    private void ShowPersonalDictionary()
    {
        if (closing || !LoadPersonalDictionary()) return;
        var dialog = WriterDialog("Personal English dictionary",
            "Accept words across all tasks. One word per line. Available Windows English dictionaries and a starter historical/regional supplement are also used. Import additional plain-text lists for wider coverage.", out var panel, 680);
        var input = new TextBox { Text = string.Join(Environment.NewLine, personalWords.OrderBy(word => word, StringComparer.OrdinalIgnoreCase)),
            AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 260, UndoLimit = -1, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(summary);
        var find = new TextBox { ToolTip = "Find text in the draft", Margin = new Thickness(0, 4, 0, 4) };
        panel.Children.Add(new Label { Content = "Find in word list", Target = find });
        panel.Children.Add(find);
        var searchOptions = new WrapPanel();
        var matchCase = new CheckBox { Content = "Match case", Margin = new Thickness(0, 4, 12, 4) };
        var exactLine = new CheckBox { Content = "Whole trimmed line", Margin = matchCase.Margin };
        var matchCount = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        searchOptions.Children.Add(matchCase);
        searchOptions.Children.Add(exactLine);
        searchOptions.Children.Add(matchCount);
        panel.Children.Add(searchOptions);
        panel.Children.Add(input);
        var position = new TextBlock { TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(position);
        panel.Children.Add(status);
        AutomationProperties.SetName(input, "Personal dictionary draft, one word per line");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        AutomationProperties.SetLiveSetting(matchCount, AutomationLiveSetting.Polite);
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        string[] Lines() => input.Text.Split('\n');
        int CurrentLine() => Math.Max(0, input.GetLineIndexFromCharacterIndex(input.CaretIndex));
        void UpdatePosition()
        {
            if (!input.IsLoaded || input.LineCount < 1) return;
            position.Text = $"Line {CurrentLine() + 1:N0} of {input.LineCount:N0} · {input.SelectionLength:N0} characters selected";
        }
        int[] Matches() => NotebookDictionary.FindDraftLines(Lines(), find.Text, exactLine.IsChecked == true, matchCase.IsChecked == true);
        void UpdateMatches()
        {
            matchCount.Text = find.Text.Length == 0 ? "Enter search text." : $"{Matches().Length:N0} matching lines";
        }
        var statsTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        void UpdateSummary()
        {
            statsTimer.Stop();
            var lines = Lines();
            var words = NotebookDictionary.ReadWords(lines, out int invalid);
            int duplicate = NotebookDictionary.InspectDraft(lines).Count(issue => issue.Duplicate);
            summary.Text = $"{words.Count:N0} unique words · {invalid:N0} invalid lines · {duplicate:N0} duplicate lines · +{words.Except(personalWords, StringComparer.OrdinalIgnoreCase).Count():N0} added · −{personalWords.Except(words, StringComparer.OrdinalIgnoreCase).Count():N0} removed";
            UpdateMatches();
        }
        statsTimer.Tick += (_, _) => UpdateSummary();
        input.TextChanged += (_, _) => { statsTimer.Stop(); statsTimer.Start(); UpdatePosition(); };
        input.SelectionChanged += (_, _) => UpdatePosition();
        input.Loaded += (_, _) => UpdatePosition();
        find.TextChanged += (_, _) => UpdateMatches();
        matchCase.Checked += (_, _) => UpdateMatches();
        matchCase.Unchecked += (_, _) => UpdateMatches();
        exactLine.Checked += (_, _) => UpdateMatches();
        exactLine.Unchecked += (_, _) => UpdateMatches();
        dialog.Closed += (_, _) => statsTimer.Stop();
        UpdateSummary();
        UpdatePosition();
        void SelectLine(int index)
        {
            // Source is not wrapped, so WPF visual lines correspond to the draft's source lines.
            if (index < 0 || index >= input.LineCount) return;
            int start = input.GetCharacterIndexFromLineIndex(index);
            if (start < 0) return;
            int length = input.GetLineText(index).TrimEnd('\r', '\n').Length;
            input.Focus();
            input.Select(start, length);
            input.ScrollToLine(index);
        }
        void Navigate(int[] lines, bool previous, string label)
        {
            if (lines.Length == 0) { status.Text = "No " + label + " lines."; return; }
            int current = CurrentLine();
            int next = previous ? lines.Where(index => index < current).DefaultIfEmpty(lines[^1]).Last() :
                lines.Where(index => index > current).DefaultIfEmpty(lines[0]).First();
            SelectLine(next);
            status.Text = $"{label}: line {next + 1:N0} ({Array.IndexOf(lines, next) + 1:N0} of {lines.Length:N0}).";
        }
        void FindText(bool previous)
        {
            string term = find.Text;
            if (term.Length == 0) { status.Text = "Enter search text."; return; }
            if (exactLine.IsChecked == true) { Navigate(Matches(), previous, "Search match"); return; }
            var comparison = matchCase.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int offset = previous
                ? (input.SelectionStart == 0 ? -1 : input.Text.LastIndexOf(term, input.SelectionStart - 1, comparison))
                : input.Text.IndexOf(term, Math.Min(input.Text.Length, input.SelectionStart + input.SelectionLength), comparison);
            if (offset < 0) offset = previous ? input.Text.LastIndexOf(term, comparison) : input.Text.IndexOf(term, comparison);
            if (offset < 0) { status.Text = "No matching text."; return; }
            input.Select(offset, term.Length);
            input.ScrollToLine(input.GetLineIndexFromCharacterIndex(offset));
            input.Focus();
            status.Text = $"Match selected on line {CurrentLine() + 1:N0}.";
        }
        void FindNext() => FindText(false);
        void FindPrevious() => FindText(true);
        find.KeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter) return;
            args.Handled = true;
            if (Keyboard.Modifiers == ModifierKeys.Shift) FindPrevious(); else FindNext();
        };
        dialog.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            { find.Focus(); find.SelectAll(); args.Handled = true; }
            else if (args.Key == Key.F3 && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)
            { if (Keyboard.Modifiers == ModifierKeys.Shift) FindPrevious(); else FindNext(); args.Handled = true; }
        };
        var tools = new WrapPanel();
        panel.Children.Add(tools);
        WorkspacePicker.Action(tools, "Find next", "Search", FindNext);
        WorkspacePicker.Action(tools, "Find previous", "Search", FindPrevious);
        WorkspacePicker.Action(tools, "Next invalid line", "Search", () => Navigate(NotebookDictionary.InspectDraft(Lines()).Where(issue => !issue.Duplicate).Select(issue => issue.Index).ToArray(), false, "Invalid"));
        WorkspacePicker.Action(tools, "Next duplicate line", "Search", () => Navigate(NotebookDictionary.InspectDraft(Lines()).Where(issue => issue.Duplicate).Select(issue => issue.Index).ToArray(), false, "Duplicate"));
        WorkspacePicker.Action(tools, "Select current line", "Check", () => SelectLine(CurrentLine()));
        WorkspacePicker.Action(tools, "Remove current line", "Delete", () =>
        {
            int index = CurrentLine();
            if (index >= input.LineCount) return;
            int start = input.GetCharacterIndexFromLineIndex(index);
            if (start < 0) return;
            int length = input.GetLineText(index).Length;
            input.Select(start, length);
            input.SelectedText = "";
            input.Focus();
            status.Text = "Removed from draft only. Undo or cancel to recover.";
        });
        WorkspacePicker.Action(tools, "Remove duplicates only…", "Delete", () =>
        {
            string[] lines = Lines();
            var duplicates = NotebookDictionary.InspectDraft(lines).Where(issue => issue.Duplicate).Select(issue => issue.Index).ToHashSet();
            if (duplicates.Count == 0) { status.Text = "No duplicate lines."; return; }
            if (!FocusDialog.Confirm(dialog, $"Remove {duplicates.Count:N0} repeated word lines from the draft? Other lines, including comments and invalid entries, stay in place.", "Remove duplicates")) return;
            input.SelectAll();
            input.SelectedText = string.Join("\n", lines.Where((_, index) => !duplicates.Contains(index)));
            status.Text = "Duplicate lines removed from draft. Save to apply.";
        });
        WorkspacePicker.Action(tools, "Copy matching lines", "Copy", () =>
        {
            string[] lines = Lines();
            int[] matches = Matches();
            if (matches.Length == 0) { status.Text = "No matching lines to copy."; return; }
            WorkspacePicker.CopyText(string.Join(Environment.NewLine, matches.Select(index => lines[index].TrimEnd('\r'))), message => status.Text = message);
        });
        void ReviewChanges(bool added)
        {
            var draft = NotebookDictionary.ReadWords(Lines(), out int invalid);
            if (invalid > 0) { status.Text = "Correct invalid lines before reviewing the saved vocabulary difference."; return; }
            string[] words = (added ? draft.Except(personalWords, StringComparer.OrdinalIgnoreCase) : personalWords.Except(draft, StringComparer.OrdinalIgnoreCase))
                .OrderBy(word => word, StringComparer.OrdinalIgnoreCase).ToArray();
            WorkspaceDialog.ShowReport(dialog, added ? "Words added to draft" : "Words removed from draft", words.Length == 0 ? "No changes in this direction." : string.Join(Environment.NewLine, words));
        }
        WorkspacePicker.Action(tools, "Review additions…", "Search", () => ReviewChanges(true));
        WorkspacePicker.Action(tools, "Review removals…", "Search", () => ReviewChanges(false));
        WorkspacePicker.Action(tools, "Sort Z–A", "Refresh", () =>
        {
            var draft = NotebookDictionary.ReadWords(Lines(), out int invalid);
            if (invalid != 0) { status.Text = "Correct invalid lines first; nothing was removed."; return; }
            input.SelectAll();
            input.SelectedText = string.Join(Environment.NewLine, draft.OrderByDescending(word => word, StringComparer.OrdinalIgnoreCase));
            status.Text = "Draft sorted Z–A. Save to apply.";
        });
        WorkspacePicker.Action(tools, "Clear draft…", "Delete", () =>
        {
            if (input.Text.Length == 0 || !FocusDialog.Confirm(dialog, "Clear the word-list draft? Nothing is saved until you select Save.", "Clear dictionary draft")) return;
            input.SelectAll(); input.SelectedText = ""; input.Focus();
            status.Text = "Draft cleared. Undo or cancel to recover.";
        });
        WorkspacePicker.Action(tools, "Sort and remove duplicates", "Refresh", () =>
        {
            var draft = NotebookDictionary.ReadWords(Lines(), out int invalid);
            if (invalid != 0) { status.Text = "Correct invalid lines first; nothing was removed."; return; }
            input.Text = string.Join(Environment.NewLine, draft.OrderBy(word => word, StringComparer.OrdinalIgnoreCase));
            status.Text = "Draft normalized. Save to apply.";
        });
        WorkspacePicker.Action(tools, "Restore saved words", "Undo", () =>
        {
            input.Text = string.Join(Environment.NewLine, personalWords.OrderBy(word => word, StringComparer.OrdinalIgnoreCase));
            status.Text = "Restored saved vocabulary to the draft.";
        });
        WorkspacePicker.Action(tools, "Copy draft", "Copy", () => WorkspacePicker.CopyText(input.Text, message => status.Text = message));
        var add = new TextBox { ToolTip = "One word to append", Margin = new Thickness(0, 4, 0, 4) };
        panel.Children.Add(new Label { Content = "Add a word to draft", Target = add });
        panel.Children.Add(add);
        void AddDraftWord()
        {
            if (!NotebookDictionary.IsWord(add.Text)) { status.Text = "Enter one valid word."; return; }
            string word = NotebookDictionary.Normalize(add.Text);
            if (NotebookDictionary.ReadWords(Lines(), out _).Contains(word)) { status.Text = "Already in draft."; return; }
            input.AppendText((input.Text.Length == 0 || input.Text.EndsWith('\n') ? "" : Environment.NewLine) + word);
            add.Clear();
            add.Focus();
            status.Text = "Word added to draft. Save to apply.";
        }
        WorkspacePicker.Action(tools, "Add word", "Plus", AddDraftWord);
        add.KeyDown += (_, args) => { if (args.Key == System.Windows.Input.Key.Enter) { args.Handled = true; AddDraftWord(); } };
        WriterAction(panel, "Review clipboard word list…", () =>
        {
            try
            {
                if (!Clipboard.ContainsText()) { status.Text = "Clipboard does not contain text."; return; }
                var imported = NotebookDictionary.ReadWords(Clipboard.GetText().Split('\n'), out int rejected);
                var draft = NotebookDictionary.ReadWords(Lines(), out int invalid);
                if (invalid != 0) { status.Text = "Correct invalid draft lines before importing."; return; }
                string[] additions = imported.Except(draft, StringComparer.OrdinalIgnoreCase).OrderBy(word => word, StringComparer.OrdinalIgnoreCase).ToArray();
                if (additions.Length == 0) { status.Text = $"No new words; {rejected:N0} unsupported lines."; return; }
                WorkspaceDialog.ShowReport(dialog, "Clipboard vocabulary preview", $"{additions.Length:N0} new words · {rejected:N0} unsupported lines\n\n" + string.Join(Environment.NewLine, additions));
                if (!FocusDialog.Confirm(dialog, $"Append these {additions.Length:N0} words to the draft? Existing lines remain unchanged.", "Append clipboard vocabulary")) return;
                input.AppendText((input.Text.Length == 0 || input.Text.EndsWith('\n') ? "" : Environment.NewLine) + string.Join(Environment.NewLine, additions));
                status.Text = $"Appended {additions.Length:N0} new words. Save to apply.";
            }
            catch (Exception exception) { status.Text = "Could not read clipboard: " + exception.Message; }
        });
        WriterAction(panel, "Import word list…", () =>
        {
            var file = new Microsoft.Win32.OpenFileDialog { Filter = "Plain text word lists (*.txt;*.dic)|*.txt;*.dic|All files|*.*" };
            if (file.ShowDialog(dialog) != true) return;
            try
            {
                var imported = NotebookDictionary.ReadWords(File.ReadLines(file.FileName), out int rejected);
                var draft = NotebookDictionary.ReadWords(Lines(), out int invalid);
                if (invalid != 0) { status.Text = "Correct invalid entries before importing."; return; }
                int before = draft.Count;
                draft.UnionWith(imported);
                int added = draft.Count - before;
                input.Text = string.Join(Environment.NewLine, draft.OrderBy(word => word, StringComparer.OrdinalIgnoreCase));
                status.Text = $"{added:N0} new words; {imported.Count - added:N0} already present; {rejected:N0} unsupported lines skipped. Save to apply.";
            }
            catch (Exception exception) { status.Text = exception.Message; }
        });
        WriterAction(panel, "Export word list…", () =>
        {
            var draft = NotebookDictionary.ReadWords(Lines(), out int invalid);
            if (invalid != 0) { status.Text = "Correct invalid entries before exporting."; return; }
            var file = new Microsoft.Win32.SaveFileDialog { Filter = "Text (*.txt)|*.txt", FileName = "English-words.txt" };
            if (file.ShowDialog(dialog) != true) return;
            try { File.WriteAllLines(file.FileName, draft.OrderBy(word => word, StringComparer.OrdinalIgnoreCase)); }
            catch (Exception exception) { status.Text = exception.Message; }
        });
        WriterAction(panel, "Save", () =>
        {
            var draft = NotebookDictionary.ReadWords(Lines(), out int rejected);
            if (rejected != 0) { status.Text = $"{rejected:N0} invalid entries. Use individual words, not phrases or affix rules."; return; }
            if (SavePersonalWords(draft)) dialog.DialogResult = true;
            else status.Text = "Dictionary not saved. Your previous dictionary remains intact.";
        });
        panel.Children.Add(new Button { Content = "Cancel", IsCancel = true });
        WorkspaceDialog.Show(dialog, this);
    }
}
