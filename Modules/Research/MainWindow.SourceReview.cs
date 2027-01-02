using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Edits metadata inside a private research draft. No implicit requests or file reads.</summary>
    /// <param name="row">Selected retained identity.</param>
    /// <param name="original">Current draft fields.</param>
    /// <param name="prior">Existing citation for comparison.</param>
    /// <param name="owner">Parent details editor.</param>
    /// <returns>Accepted fields and optional replacement text, or null on cancel.</returns>
    private static (SourceFields Fields, string? Citation)? SourceEditor(ResearchRow row, SourceFields original,
        string prior, Window owner)
    {
        string url = row.Tab.Target;
        bool web = WebsiteCitation.TryAddress(url, out _);
        var dialog = WriterDialog("Source and citation", "Original target · " + url +
            "\nUse verified facts only. Enter names and dates in the selected style. Blank fields stay unknown.", out var body, 690);
        var preview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MinLines = 2, MaxLines = 7,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var verified = new CheckBox { Content = "I checked this draft, its style and missing information.", Margin = new Thickness(4) };
        TextBox Field(string caption, string value)
        {
            var input = new TextBox { Text = value };
            body.Children.Add(new Label { Content = caption, Target = input });
            body.Children.Add(input);
            return input;
        }
        var title = Field("Source title", original.Title);
        var edition = Field("Edition", original.Edition);
        var revision = Field("Revision", original.Revision);
        var accessed = Field("Access date", original.Accessed);
        var digest = Field("Optional SHA-256 · 64 hexadecimal characters", original.Digest);
        var fileActions = new WrapPanel();
        body.Children.Add(fileActions);
        var fileStatus = new TextBlock { Text = "A checksum compares bytes only. It does not verify authenticity. No path is stored.",
            TextWrapping = TextWrapping.Wrap };
        body.Children.Add(fileStatus);
        var hash = WorkspacePicker.ActionButton(fileActions, "Hash local file…", "Search");
        using var cancellation = new CancellationTokenSource();
        dialog.Closed += (_, _) => cancellation.Cancel();
        hash.Click += async (_, _) =>
        {
            try
            {
                var picker = new Microsoft.Win32.OpenFileDialog { Title = "Choose a local copy to hash", CheckFileExists = true };
                if (picker.ShowDialog(dialog) != true) return;
                var file = new FileInfo(picker.FileName);
                if (file.FullName.StartsWith(@"\\", StringComparison.Ordinal) ||
                    new DriveInfo(Path.GetPathRoot(file.FullName) ?? "").DriveType is not (DriveType.Fixed or DriveType.Removable) ||
                    (file.Attributes & (FileAttributes.Offline | FileAttributes.ReparsePoint | (FileAttributes)0x400000 | (FileAttributes)0x40000)) != 0)
                { fileStatus.Text = "Choose a local, fully downloaded regular file."; return; }
                hash.IsEnabled = digest.IsEnabled = false;
                fileStatus.Text = "Computing SHA-256…";
                using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, true);
                byte[] result = await SHA256.HashDataAsync(stream, cancellation.Token);
                if (!dialog.IsVisible) return;
                digest.Text = Convert.ToHexString(result);
                fileStatus.Text = "Draft checksum for " + file.Name + ". Verify the selected copy before saving.";
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { fileStatus.Text = "Could not hash this file. " + error.Message; }
            finally { hash.IsEnabled = digest.IsEnabled = true; }
        };
        var style = new ComboBox { ItemsSource = SourceFields.Styles, SelectedItem = original.Style };
        body.Children.Add(new Label { Content = "Web reference style · plain text draft", Target = style });
        body.Children.Add(style);
        var guidance = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(guidance);
        var author = Field("Author or organization", original.Author);
        var site = Field("Website", original.Site);
        var publisher = Field("Publisher", original.Publisher);
        var published = Field("Publication date", original.Published);
        var number = Field("IEEE reference number · assign in citation order", original.Number);
        var template = Field("Custom · require {title} and {url}", original.Template);
        body.Children.Add(new TextBlock { Text = "Also available · {author} {site} {publisher} {published} {accessed} {edition} {revision}",
            TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new TextBlock { Text = "Current citation · " + prior, TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new Label { Content = "Proposed citation", Target = preview });
        body.Children.Add(preview);
        body.Children.Add(feedback);
        body.Children.Add(verified);
        var actions = WriterActions(dialog);
        (SourceFields, string?)? resultDraft = null;
        SourceFields Read() => new(title.Text.Trim(), author.Text.Trim(), site.Text.Trim(), publisher.Text.Trim(),
            published.Text.Trim(), accessed.Text.Trim(), edition.Text.Trim(), revision.Text.Trim(), digest.Text.Trim().ToUpperInvariant(),
            style.SelectedItem as string ?? "", template.Text, number.Text.Trim());
        void Accept(bool replace)
        {
            var fields = Read();
            if (!hash.IsEnabled || !fields.Valid) { feedback.Text = "Wait for hashing or check the checksum."; return; }
            if (replace && (verified.IsChecked != true || preview.Text.Length == 0 || fields.Draft(url) != preview.Text)) return;
            resultDraft = (fields, replace ? preview.Text : null);
            dialog.DialogResult = true;
        }
        WorkspacePicker.Action(actions, "Keep fields only", "Save", () => Accept(false));
        var use = WorkspacePicker.Action(actions, "Use draft", "Check", () => Accept(true));
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void Refresh()
        {
            verified.IsChecked = false;
            var fields = Read();
            guidance.Text = fields.Style switch
            {
                "APA" => "Enter surname and initials, then a year-first date. An unknown date appears as n.d. Check if a retrieval date is needed.",
                "IEEE" => "Use initials and surname. Assign each reference a unique positive number in order of use. Check the access date.",
                "Chicago" => "Use bibliography name order. Check site, version, publication and access dates.",
                "Custom" => "Edit the literal template. Unknown fields and unmatched braces prevent drafting.",
                _ => "Check author, page title, website, publisher and MLA-formatted dates."
            };
            number.IsEnabled = fields.Style == "IEEE";
            template.IsEnabled = fields.Style == "Custom";
            preview.Text = fields.Draft(url);
            var missing = new List<string>();
            if (fields.Author == "") missing.Add("author");
            if (fields.Site == "") missing.Add("website");
            if (fields.Publisher == "") missing.Add("publisher");
            if (fields.Published == "") missing.Add("publication date");
            if (fields.Accessed == "") missing.Add("access date");
            feedback.Text = !fields.Valid ? "Check the SHA-256 value." : !web ? "Non-web resource. Keep fields and draft the citation manually." :
                fields.Title == "" ? "Enter the verified title." : preview.Text.Length == 0 ? "Check the number or template fields." :
                (missing.Count == 0 ? "Check names, dates and formatting." : "Missing · " + string.Join(", ", missing)) +
                " Review the exact output. Not every style uses every field.";
            verified.IsEnabled = preview.Text.Length > 0;
            use.IsEnabled = false;
        }
        verified.Click += (_, _) => use.IsEnabled = verified.IsChecked == true && preview.Text.Length > 0;
        foreach (var box in new[] { title, edition, revision, accessed, digest, author, site, publisher, published, number, template })
            box.TextChanged += (_, _) => Refresh();
        style.SelectionChanged += (_, _) => Refresh();
        Refresh();
        return WorkspaceDialog.Show(dialog, owner) == true ? resultDraft : null;
    }

    /// <summary>Compares an explicit selection with possible matches without navigating or deleting resources.</summary>
    /// <param name="owner">Research table.</param>
    /// <param name="target">Resource whose blank fields may be filled.</param>
    /// <param name="matches">Other retained tabs and reasons to inspect them.</param>
    /// <returns>Chosen donor and reviewed merge draft, or null to leave both records alone.</returns>
    private static (ResearchRow Donor, ResearchNote Draft)? CompareSources(Window owner, ResearchRow target,
        (ResearchRow Row, string Reason)[] matches)
    {
        var dialog = WriterDialog("Compare possible duplicates", "Both tabs and their versions are retained. Compare before filling missing fields on the selected resource.", out var body, 760);
        var choices = new ListBox { ItemsSource = matches.Select((item, i) =>
            $"{i + 1}. {item.Reason} · {item.Row.Resource} · {item.Row.Tab.Group}").ToArray(), MaxHeight = 160 };
        body.Children.Add(new Label { Content = "Compare with", Target = choices });
        body.Children.Add(choices);
        var preview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MaxHeight = 340,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        body.Children.Add(new Label { Content = "Originals and merge preview", Target = preview });
        body.Children.Add(preview);
        var actions = WriterActions(dialog);
        (ResearchRow, ResearchNote)? result = null;
        var apply = WorkspacePicker.Action(actions, "Fill missing fields…", "Add", () =>
        {
            if (choices.SelectedIndex < 0) return;
            var other = matches[choices.SelectedIndex].Row;
            var merged = target.Note.Source.Fill(other.Note.Source);
            if (merged == target.Note.Source || other.Key == target.Key ||
                !FocusDialog.Confirm(dialog, "Save the previewed fields on " + target.Resource + " and clear its citation approval? Both originals remain available.", "Confirm metadata merge")) return;
            result = (other, target.Note with { Source = merged, Reviewed = false });
            dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Keep separate", "Close", () => dialog.DialogResult = false).IsCancel = true;
        static string Fields(SourceFields fields) =>
            $"Title · {fields.Title}\nAuthor · {fields.Author}\nSite · {fields.Site}\nPublisher · {fields.Publisher}";
        static string Show(ResearchRow row)
        {
            var fields = row.Note.Source;
            return $"{row.Resource}\n{row.Tab.Target}\n{Fields(fields)}\nPublished · {fields.Published}\nEdition · {fields.Edition}\nRevision · {fields.Revision}\nAccessed · {fields.Accessed}\nSHA-256 · {fields.Digest}\nCitation · {row.Note.Citation}";
        }
        choices.SelectionChanged += (_, _) =>
        {
            if (choices.SelectedIndex < 0) { apply.IsEnabled = false; return; }
            var other = matches[choices.SelectedIndex].Row;
            var merged = target.Note.Source.Fill(other.Note.Source);
            apply.IsEnabled = target.Key != other.Key && merged != target.Note.Source;
            string outcome = target.Key == other.Key ? "These tabs already share a resource key." :
                merged == target.Note.Source ? "No empty descriptive fields to fill." :
                "After filling blanks on the first resource · review citation again\n" + Fields(merged);
            preview.Text = Show(target) + "\n\n" + Show(other) + "\n\n" + outcome;
        };
        choices.SelectedIndex = 0;
        return WorkspaceDialog.Show(dialog, owner) == true ? result : null;
    }
}
