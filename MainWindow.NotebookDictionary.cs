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
    private readonly Dictionary<string, bool> dialectAcceptance = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<TextBox> dialectProbes = new();
    private bool dialectsInitialized;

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

    /// <summary>Discovers working native English checkers, rejecting unsupported no-op dictionaries.</summary>
    private void InitializeEnglishDialects()
    {
        if (dialectsInitialized) return;
        dialectsInitialized = true;
        foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures)
            .Where(item => item.TwoLetterISOLanguageName == "en" && item.Name != "en-US"))
        {
            try
            {
                var probe = new TextBox { Language = XmlLanguage.GetLanguage(culture.Name), AcceptsReturn = true };
                probe.SpellCheck.IsEnabled = true;
                probe.Text = "hello qzxvfjkqzxv";
                int error = probe.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward);
                if (error >= 6 && error < probe.Text.Length) dialectProbes.Add(probe);
                else probe.SpellCheck.IsEnabled = false;
            }
            catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); }
        }
    }

    /// <summary>Accepts a word recognized by any working English locale or supplementary/personal vocabulary.</summary>
    private bool AcceptEnglishVariant(string source, int start, int length)
    {
        string word = NotebookDictionary.WordAt(source, start, length);
        if (!NotebookDictionary.IsWord(word)) return false;
        if (NotebookDictionary.Accepts(word, personalWords)) return true;
        if (dialectAcceptance.TryGetValue(word, out bool accepted)) return accepted;
        InitializeEnglishDialects();
        foreach (TextBox probe in dialectProbes)
        {
            try
            {
                probe.Text = word + " qzxvfjkqzxv";
                int error = probe.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward);
                if (error >= word.Length + 1 && error < probe.Text.Length) { accepted = true; break; }
            }
            catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); }
        }
        dialectAcceptance[word] = accepted;
        return accepted;
    }

    /// <summary>Saves accepted vocabulary only; refreshes both notebook panes.</summary>
    private bool SavePersonalWords(HashSet<string> words)
    {
        if (closing || !LoadPersonalDictionary()) return false;
        try
        {
            focusStore.SaveNotebookDictionary(words);
            personalWords = words;
            dialectAcceptance.Clear();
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
            AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 260 };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(input);
        panel.Children.Add(status);
        string[] Lines() => input.Text.Split('\n');
        WriterAction(panel, "Import word list…", () =>
        {
            var file = new Microsoft.Win32.OpenFileDialog { Filter = "Plain text word lists (*.txt;*.dic)|*.txt;*.dic|All files|*.*" };
            if (file.ShowDialog(dialog) != true) return;
            try
            {
                var imported = NotebookDictionary.ReadWords(File.ReadLines(file.FileName), out int rejected);
                var draft = NotebookDictionary.ReadWords(Lines(), out int invalid);
                if (invalid != 0) { status.Text = "Correct invalid entries before importing."; return; }
                draft.UnionWith(imported);
                input.Text = string.Join(Environment.NewLine, draft.OrderBy(word => word, StringComparer.OrdinalIgnoreCase));
                status.Text = $"{imported.Count:N0} distinct imported words; {rejected:N0} unsupported lines skipped. Save to apply.";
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
