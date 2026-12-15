using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class Browser
{
    private void CitePage_Click(object sender, RoutedEventArgs e) => ShowWebsiteCitation();

    /// <summary>Creates a local citation draft from reviewed metadata without network requests or browsing logs.</summary>
    internal void ShowWebsiteCitation()
    {
        if (disposed || !WebsiteCitation.TryAddress(Address.Text, out Uri? location) || location is null)
        {
            BrowserFeedback.Text = "Open an HTTP(S) page before creating a citation.";
            return;
        }
        string pageTitle;
        try { pageTitle = Browse.CoreWebView2?.DocumentTitle ?? Title.Text; }
        catch (Exception) { pageTitle = Title.Text; }
        var dialog = new Window { Title = "Cite website page", Width = 760, MinWidth = 340 };
        var body = new StackPanel();
        TextBox Field(string label, string value = "", string? hint = null)
        {
            var field = new TextBox { Text = value, Padding = new Thickness(6), Margin = new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap };
            body.Children.Add(new Label { Content = label, Target = field, Padding = new Thickness(0, 4, 0, 4) });
            body.Children.Add(field);
            if (hint is not null) body.Children.Add(new TextBlock { Text = hint, TextWrapping = TextWrapping.Wrap });
            return field;
        }
        var title = Field("Page title (required)", pageTitle, "Verify the actual title of the work.");
        var url = Field("Source URL (required)", location.AbsoluteUri);
        var author = Field("Author (optional)", "", "Use MLA order, for example Smith, Jane.");
        var site = Field("Website / container title (optional)", "", "Use the actual website name, not a guessed domain.");
        var publisher = Field("Publisher (optional)", "", "Omit if unavailable or essentially the same as the website name.");
        var date = Field("Publication date (optional)", "", "Use verified details, for example 4 Sept. 2025.");
        var access = Field("Access date (optional)", WebsiteCitation.Date(DateTime.Today), "Useful for undated or changing pages. Clear to omit.");
        var format = new ComboBox { ItemsSource = new[] { "MLA 9 · plain text", "MLA 9 · Markdown italics", "Direct Markdown link" }, SelectedIndex = 0 };
        body.Children.Add(new Label { Content = "Copy format", Target = format });
        body.Children.Add(format);
        var footer = new StackPanel();
        var preview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 65, MaxHeight = 125,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8) };
        footer.Children.Add(new Label { Content = "Citation preview", Target = preview });
        footer.Children.Add(preview);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(status);
        var actions = WorkspaceDialog.Actions();
        var copy = WorkspacePicker.Action(actions, "Copy citation / link", "Copy", () =>
        {
            if (preview.Text.Length == 0) return;
            try { Clipboard.SetText(preview.Text); status.Text = "Copied."; }
            catch (Exception exception) { status.Text = "Could not copy: " + exception.Message; }
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = true).IsCancel = true;
        footer.Children.Add(actions);
        void Refresh()
        {
            var draft = new WebsiteCitation(author.Text, title.Text, site.Text, publisher.Text, date.Text, url.Text, access.Text);
            preview.Text = format.SelectedIndex == 2 ? draft.DirectLink() : draft.WorksCited(format.SelectedIndex == 1);
            copy.IsEnabled = draft.IsValid && preview.Text.Length > 0;
            status.Text = !draft.IsValid ? "Enter a page title and an explicit HTTP(S) URL without embedded credentials." :
                format.SelectedIndex == 2 ? "Direct link ready." : string.IsNullOrWhiteSpace(site.Text) ? "Draft ready; verify the website/container title." :
                format.SelectedIndex == 0 ? "Draft ready. Italicize the website title in your final document." : "Draft ready. Check metadata and assignment requirements.";
        }
        foreach (TextBox field in new[] { title, url, author, site, publisher, date, access }) field.TextChanged += (_, _) => Refresh();
        format.SelectionChanged += (_, _) => Refresh();
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Cite website page", "Note",
            "Create an MLA 9 draft or direct link. Title and URL are prefilled; verify the details. Nothing is saved or uploaded."), body, footer);
        Refresh();
        WorkspaceDialog.Show(dialog, owner);
    }
}
