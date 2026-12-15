using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;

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
        panel.Children.Add(input);
        panel.Children.Add(status);
        string[] Lines() => input.Text.Split('\n');
        var statsTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        void UpdateSummary()
        {
            statsTimer.Stop();
            var words = NotebookDictionary.ReadWords(Lines(), out int invalid);
            summary.Text = $"{words.Count:N0} unique words · {invalid:N0} invalid lines · +{words.Except(personalWords, StringComparer.OrdinalIgnoreCase).Count():N0} added · −{personalWords.Except(words, StringComparer.OrdinalIgnoreCase).Count():N0} removed";
        }
        statsTimer.Tick += (_, _) => UpdateSummary();
        input.TextChanged += (_, _) => { statsTimer.Stop(); statsTimer.Start(); };
        dialog.Closed += (_, _) => statsTimer.Stop();
        UpdateSummary();
        void FindNext()
        {
            string term = find.Text;
            if (term.Length == 0) return;
            int offset = input.Text.IndexOf(term, Math.Min(input.Text.Length, input.SelectionStart + input.SelectionLength), StringComparison.OrdinalIgnoreCase);
            if (offset < 0) offset = input.Text.IndexOf(term, StringComparison.OrdinalIgnoreCase);
            if (offset < 0) { status.Text = "No matching text."; return; }
            input.Select(offset, term.Length);
            input.ScrollToLine(input.GetLineIndexFromCharacterIndex(offset));
            input.Focus();
            status.Text = "Match selected.";
        }
        find.KeyDown += (_, args) => { if (args.Key == System.Windows.Input.Key.Enter) { args.Handled = true; FindNext(); } };
        var tools = new WrapPanel();
        panel.Children.Add(tools);
        WorkspacePicker.Action(tools, "Find next", "Search", FindNext);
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
