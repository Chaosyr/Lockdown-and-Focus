using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Settings;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>One external URL row with its explicit verification state.</summary>
    private sealed record NotebookExternalCheckRow(NotebookExternalLink Link, string Status)
    {
        /// <summary>Readable list row with line, URL and state.</summary>
        public string Display => "Line " + Link.Line.ToString(CultureInfo.InvariantCulture) + " · " +
            Link.Target + " · " + Status;
    }

    /// <summary>Plans, previews and applies literal or bounded regex replacement in a heading scope.</summary>
    private void ShowNotebookReplace()
    {
        if (activeTask is null || closing) return;
        if (!PrepareActiveSourceSelection()) return;
        var editor = ActiveNotebookSource;
        Guid captured = focusSessionId, page = ActiveNotebookPageId;
        string original = editor.Text;
        var scopes = NotebookAdvancedSearch.Scopes(original);
        var dialog = WriterDialog("Advanced find and replace",
            "Find literal text or a bounded regular expression, restrict the search to a heading section, and review affected snippets before replacement. Regex matching has a short timeout and a match limit; Apply replaces the whole source as one undoable edit.",
            out var panel, 780);
        var query = new TextBox { Text = editor.SelectionLength is > 0 and <= 200 ? editor.SelectedText : "", Margin = new Thickness(0, 4, 0, 8) };
        AutomationProperties.SetName(query, "Search query");
        var replacement = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 62, Margin = new Thickness(0, 4, 0, 8) };
        AutomationProperties.SetName(replacement, "Replacement text");
        var useRegex = new CheckBox { Content = "Regular expression (.NET syntax)", ToolTip = "Treat the query as a regular expression. Replacement text supports $1 group substitutions." };
        var matchCase = new CheckBox { Content = "Match case", Margin = new Thickness(16, 0, 0, 0) };
        var wholeWord = new CheckBox { Content = "Whole words", Margin = new Thickness(16, 0, 0, 0) };
        var options = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        options.Children.Add(useRegex);
        options.Children.Add(matchCase);
        options.Children.Add(wholeWord);
        var scope = new ComboBox
        {
            ItemsSource = scopes,
            DisplayMemberPath = nameof(NotebookSearchScope.Label),
            SelectedIndex = 0,
            Margin = new Thickness(0, 4, 0, 8)
        };
        AutomationProperties.SetName(scope, "Heading scope");
        var list = new ListBox
        {
            DisplayMemberPath = nameof(NotebookAdvancedMatch.Display),
            MinHeight = 130,
            MaxHeight = 210,
            Margin = new Thickness(0, 4, 0, 0)
        };
        AutomationProperties.SetName(list, "Replacement matches");
        var preview = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 76,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 4, 0, 0)
        };
        AutomationProperties.SetName(preview, "Matched text and replacement preview");
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(new Label { Content = "Find", Target = query });
        panel.Children.Add(query);
        panel.Children.Add(new Label { Content = "Replace with", Target = replacement });
        panel.Children.Add(replacement);
        panel.Children.Add(options);
        panel.Children.Add(new Label { Content = "Search scope", Target = scope });
        panel.Children.Add(scope);
        panel.Children.Add(new Label { Content = "Affected snippets", Target = list });
        panel.Children.Add(list);
        panel.Children.Add(new Label { Content = "Selected match detail", Target = preview });
        panel.Children.Add(preview);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        bool applyRequested = false, locateRequested = false;
        int locateIndex = 0, locateLength = 0;
        int selectedScopeStart = 0, selectedScopeEnd = original.Length;
        string appliedQuery = query.Text, appliedReplacement = replacement.Text;
        bool appliedRegex = false, appliedCase = false, appliedWhole = false;
        NotebookAdvancedReplaceResult? plan = null;
        var replaceAll = WriterAction(actions, "Replace all…", () =>
        {
            if (plan is not { Success: true } || plan.Matches.Length == 0) return;
            if (!FocusDialog.Confirm(dialog, $"Replace {plan.Matches.Length:N0} matching occurrence(s) in the selected scope? Review the affected snippets first; Ctrl+Z restores the original page.", "Replace all")) return;
            appliedQuery = query.Text;
            appliedReplacement = replacement.Text;
            appliedRegex = useRegex.IsChecked == true;
            appliedCase = matchCase.IsChecked == true;
            appliedWhole = wholeWord.IsChecked == true;
            selectedScopeStart = scope.SelectedItem is NotebookSearchScope chosen ? chosen.Start : 0;
            selectedScopeEnd = scope.SelectedItem is NotebookSearchScope chosenScope ? chosenScope.End : original.Length;
            applyRequested = true;
            dialog.DialogResult = true;
        });
        replaceAll.IsEnabled = false;
        var locate = WriterAction(actions, "Locate match", () =>
        {
            if (list.SelectedItem is not NotebookAdvancedMatch match || plan is not { Success: true }) return;
            locateIndex = match.Index;
            locateLength = match.Length;
            locateRequested = true;
            dialog.DialogResult = true;
        });
        locate.IsEnabled = false;
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void RefreshPreview()
        {
            var selectedScope = scope.SelectedItem as NotebookSearchScope;
            var next = NotebookAdvancedSearch.Plan(original,
                query.Text, replacement.Text, useRegex.IsChecked == true, matchCase.IsChecked == true,
                wholeWord.IsChecked == true, selectedScope?.Start ?? 0, selectedScope?.End ?? original.Length);
            plan = next;
            list.ItemsSource = next.Matches;
            replaceAll.IsEnabled = next.Success && next.Matches.Length > 0;
            if (next.Matches.Length > 0) list.SelectedIndex = 0;
            else preview.Clear();
            status.Text = next.Message + (next.Success && next.Matches.Length > 0
                ? " Preview only; nothing changes until Replace all." : "");
        }
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) };
        void QueueRefresh()
        {
            timer.Stop();
            timer.Start();
        }
        timer.Tick += (_, _) => { timer.Stop(); RefreshPreview(); };
        query.TextChanged += (_, _) => QueueRefresh();
        replacement.TextChanged += (_, _) => QueueRefresh();
        useRegex.Click += (_, _) => QueueRefresh();
        matchCase.Click += (_, _) => QueueRefresh();
        wholeWord.Click += (_, _) => QueueRefresh();
        scope.SelectionChanged += (_, _) => QueueRefresh();
        list.SelectionChanged += (_, _) =>
        {
            bool hasMatch = list.SelectedItem is NotebookAdvancedMatch;
            locate.IsEnabled = hasMatch && plan is { Success: true };
            if (list.SelectedItem is NotebookAdvancedMatch match)
            {
                preview.Text = "Line " + match.Line.ToString(CultureInfo.InvariantCulture) + " · offset " +
                    match.Index.ToString(CultureInfo.InvariantCulture) + " · length " + match.Length.ToString(CultureInfo.InvariantCulture) +
                    Environment.NewLine + "Matched: " + match.MatchedText + Environment.NewLine + "Replace with: " +
                    match.ReplacementText + Environment.NewLine + "Context: " + match.Snippet;
            }
        };
        list.MouseDoubleClick += (_, _) => { if (locate.IsEnabled) locate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); };
        dialog.Closed += (_, _) => timer.Stop();
        dialog.Loaded += (_, _) => { query.Focus(); query.SelectAll(); };
        RefreshPreview();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || focusSessionId != captured ||
            ActiveNotebookPageId != page || !ReferenceEquals(ActiveNotebookSource, editor) || editor.Text != original)
        {
            if (activeTask is not null) Status.Text = "Search or page changed. No replacement was applied.";
            return;
        }
        if (locateRequested)
        {
            if (locateIndex < 0 || locateIndex >= editor.Text.Length || locateLength <= 0 || locateIndex + locateLength > editor.Text.Length)
            {
                Status.Text = "The match is outside the current source. Reopen find and replace.";
                return;
            }
            editor.Select(locateIndex, locateLength);
            editor.ScrollToLine(editor.GetLineIndexFromCharacterIndex(locateIndex));
            RestoreNotebookSelection();
            Status.Text = "Selected match in source. No text was changed.";
            return;
        }
        if (!applyRequested) return;
        var fresh = NotebookAdvancedSearch.Plan(original, appliedQuery, appliedReplacement, appliedRegex,
            appliedCase, appliedWhole, selectedScopeStart, selectedScopeEnd);
        if (!fresh.Success || fresh.Matches.Length == 0 || fresh.Updated == original)
        {
            Status.Text = fresh.Message + " No replacement was applied.";
            return;
        }
        editor.SelectAll();
        editor.SelectedText = fresh.Updated;
        editor.Select(Math.Min(fresh.Matches[0].Index, editor.Text.Length), 0);
        RestoreNotebookSelection();
        Status.Text = "Replaced " + fresh.Matches.Length.ToString("N0", CultureInfo.InvariantCulture) +
            " matching occurrence(s) as one undoable edit; Ctrl+Z restores the original source.";
        RefreshNotebookReferenceBadges();
    }

    /// <summary>Shows on-demand local reference checks and optional explicit external URL verification.</summary>
    private void ShowNotebookReferenceReview()
    {
        if (closing || activeTask is null) return;
        var editor = ActiveNotebookSource;
        Guid captured = focusSessionId, page = ActiveNotebookPageId;
        string original = editor.Text;
        var pages = NotebookWorkspace.Pages(companion);
        var review = NotebookReferenceReview.Review(original, pages);
        var dialog = WriterDialog("Reference link review",
            "Local reference checks are the default and never use the network. They review inline links, internal notebook targets, reference definitions, missing or duplicate labels and unclosed links. Optional external URL verification sends only unauthenticated HEAD requests (GET fallback where HEAD is refused), with no cookies, credentials or redirects, an 8-second timeout and a 30-link limit.",
            out var panel, 820);
        var summary = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 6),
            Text = review.Badge + " · " + review.InlineLinkCount.ToString(CultureInfo.InvariantCulture) +
                " inline link(s) · " + review.ReferenceDefinitionCount.ToString(CultureInfo.InvariantCulture) +
                " reference definition(s) · " + review.ErrorCount.ToString(CultureInfo.InvariantCulture) +
                " error(s) · " + review.WarningCount.ToString(CultureInfo.InvariantCulture) +
                " warning(s) · " + review.ExternalLinks.Length.ToString(CultureInfo.InvariantCulture) + " external URL(s)."
        };
        var findings = new ListBox
        {
            ItemsSource = review.Findings,
            DisplayMemberPath = nameof(NotebookReferenceFinding.Display),
            MinHeight = 150,
            MaxHeight = 230
        };
        AutomationProperties.SetName(findings, "Local reference findings");
        var findingsNote = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 6),
            Text = review.Findings.Length == 0
                ? "Local reference checks passed for this source snapshot. External URLs were not contacted."
                : "Select a finding to locate its exact source span. Local checks do not edit the page."
        };
        AutomationProperties.SetLiveSetting(findingsNote, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        panel.Children.Add(new Label { Content = "Local findings", Target = findings });
        panel.Children.Add(findings);
        panel.Children.Add(findingsNote);
        var externalRows = review.ExternalLinks.Select(link => new NotebookExternalCheckRow(link, "Not checked")).ToArray();
        var externalList = new ListBox
        {
            ItemsSource = externalRows,
            DisplayMemberPath = nameof(NotebookExternalCheckRow.Display),
            MinHeight = 80,
            MaxHeight = 150,
            Visibility = externalRows.Length == 0 ? Visibility.Collapsed : Visibility.Visible
        };
        AutomationProperties.SetName(externalList, "External URLs for optional verification");
        var externalPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        var verify = new Button { Content = "Verify external URLs", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
        WorkspaceIcons.SetGlyph(verify, "Refresh");
        AutomationProperties.SetHelpText(verify, "Explicitly checks unique http(s) URLs with unauthenticated requests. Local checks never use the network.");
        var cancelChecks = new Button { Content = "Cancel checks", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4), IsEnabled = false };
        WorkspaceIcons.SetGlyph(cancelChecks, "Close");
        externalPanel.Children.Add(verify);
        externalPanel.Children.Add(cancelChecks);
        var progress = new ProgressBar { Height = 8, Minimum = 0, Maximum = Math.Min(30, Math.Max(1, externalRows.Length)), Value = 0, Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetName(progress, "External URL verification progress");
        var checkStatus = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 4),
            Text = externalRows.Length == 0 ? "No external http(s) URLs to verify." :
                "External URLs are not checked unless you choose Verify external URLs. Results report reachability only; they do not verify content or authenticity."
        };
        AutomationProperties.SetLiveSetting(checkStatus, AutomationLiveSetting.Polite);
        panel.Children.Add(new Label { Content = "External URLs", Target = externalList });
        panel.Children.Add(externalList);
        panel.Children.Add(externalPanel);
        panel.Children.Add(progress);
        panel.Children.Add(checkStatus);
        verify.IsEnabled = externalRows.Length > 0;
        cancelChecks.IsEnabled = false;
        var actions = WriterActions(dialog);
        bool locateRequested = false;
        int locateOffset = -1, locateLength = 0;
        var locate = WriterAction(actions, "Locate finding", () =>
        {
            if (findings.SelectedItem is not NotebookReferenceFinding finding || finding.Offset < 0) return;
            locateOffset = finding.Offset;
            locateLength = Math.Max(1, finding.Length);
            locateRequested = true;
            dialog.DialogResult = true;
        });
        locate.IsEnabled = false;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        findings.SelectionChanged += (_, _) =>
            locate.IsEnabled = findings.SelectedItem is NotebookReferenceFinding { Offset: >= 0 };
        findings.MouseDoubleClick += (_, _) => { if (locate.IsEnabled) locate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); };
        if (review.Findings.Length > 0) findings.SelectedIndex = 0;
        CancellationTokenSource? cancellation = null;
        dialog.Closed += (_, _) => cancellation?.Cancel();
        verify.Click += async (_, _) =>
        {
            if (cancellation is not null || externalRows.Length == 0) return;
            cancellation = new CancellationTokenSource();
            var token = cancellation.Token;
            verify.IsEnabled = false;
            cancelChecks.IsEnabled = true;
            progress.Value = 0;
            checkStatus.Text = "Checking external URLs…";
            int checkedCount = 0, limit = Math.Min(30, externalRows.Length);
            try
            {
                for (int index = 0; index < externalRows.Length; index++)
                {
                    token.ThrowIfCancellationRequested();
                    if (index >= limit)
                    {
                        externalRows[index] = externalRows[index] with { Status = "Not checked · 30-link limit" };
                        continue;
                    }
                    var row = externalRows[index];
                    externalRows[index] = row with { Status = "Checking…" };
                    externalList.ItemsSource = externalRows.ToArray();
                    string result = await CheckExternalUrlAsync(row.Link.Target, token);
                    if (!dialog.IsVisible) return;
                    externalRows[index] = row with { Status = result };
                    checkedCount++;
                    progress.Value = checkedCount;
                    externalList.ItemsSource = externalRows.ToArray();
                    checkStatus.Text = checkedCount.ToString(CultureInfo.InvariantCulture) + " of " +
                        limit.ToString(CultureInfo.InvariantCulture) + " external URL(s) checked.";
                }
                checkStatus.Text = "External check finished. Results report reachability only and do not verify content or authenticity.";
            }
            catch (OperationCanceledException)
            {
                if (dialog.IsVisible) checkStatus.Text = "External URL check cancelled. Unchecked links were not contacted.";
            }
            finally
            {
                cancellation?.Dispose();
                cancellation = null;
                if (dialog.IsVisible)
                {
                    verify.IsEnabled = externalRows.Length > 0;
                    cancelChecks.IsEnabled = false;
                }
            }
        };
        cancelChecks.Click += (_, _) => cancellation?.Cancel();
        dialog.Loaded += (_, _) => { if (review.Findings.Length > 0) findings.Focus(); else verify.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || focusSessionId != captured ||
            ActiveNotebookPageId != page || !ReferenceEquals(ActiveNotebookSource, editor) || editor.Text != original)
        {
            if (locateRequested && activeTask is not null) Status.Text = "Source changed before the finding could be located.";
            return;
        }
        if (locateRequested && locateOffset >= 0 && locateLength > 0 && locateOffset + locateLength <= editor.Text.Length)
        {
            editor.Select(locateOffset, locateLength);
            editor.ScrollToLine(editor.GetLineIndexFromCharacterIndex(locateOffset));
            RestoreNotebookSelection();
            Status.Text = "Selected reference finding in source. No text was changed.";
        }
    }

    /// <summary>Checks one explicit http(s) URL with an unauthenticated bounded request.</summary>
    private static async Task<string> CheckExternalUrlAsync(string target, CancellationToken cancellation)
    {
        if (!Uri.TryCreate(target, UriKind.Absolute, out Uri? uri) ||
            uri.Scheme is not ("http" or "https")) return "Not checked · not http(s)";
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        linked.CancelAfter(TimeSpan.FromSeconds(8));
        using var handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
        using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        try
        {
            using var head = new HttpRequestMessage(HttpMethod.Head, uri);
            using var response = await client.SendAsync(head, HttpCompletionOption.ResponseHeadersRead, linked.Token);
            int code = (int)response.StatusCode;
            if (code is 405 or 501)
            {
                using var get = new HttpRequestMessage(HttpMethod.Get, uri);
                using var getResponse = await client.SendAsync(get, HttpCompletionOption.ResponseHeadersRead, linked.Token);
                int getCode = (int)getResponse.StatusCode;
                return "Reachable · " + getCode.ToString(CultureInfo.InvariantCulture) +
                    (string.IsNullOrEmpty(getResponse.ReasonPhrase) ? "" : " " + getResponse.ReasonPhrase);
            }
            return "Reachable · " + code.ToString(CultureInfo.InvariantCulture) +
                (string.IsNullOrEmpty(response.ReasonPhrase) ? "" : " " + response.ReasonPhrase);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return "Timed out after 8 seconds";
        }
        catch (HttpRequestException exception)
        {
            return "Unreachable · " + exception.Message;
        }
    }

    /// <summary>Opens an optional presentation-only reading view with focus and long-line aids.</summary>
    private void ShowNotebookWritingAids()
    {
        if (closing || activeTask is null) return;
        var editor = ActiveNotebookSource;
        string source = editor.Text;
        var analysis = NotebookWritingAids.Analyze(source);
        var paragraphs = analysis.Paragraphs;
        var dialog = WriterDialog("Writing aids",
            "Optional presentation-only aids for the active page. Sentence and paragraph focus, long-line markers, column width and line spacing affect this view only; source text is never edited, no grammar judgments are made and no attention activity is recorded.",
            out var panel, 860);
        var viewer = new FlowDocumentScrollViewer
        {
            Height = 320,
            IsToolBarVisible = false,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = true,
            Margin = new Thickness(0, 4, 0, 8)
        };
        AutomationProperties.SetName(viewer, "Presentation-only writing aids text");
        var columns = new Slider { Minimum = 40, Maximum = 110, Value = 72, TickFrequency = 2, Width = 220, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(columns, "Reading column width");
        var spacing = new Slider { Minimum = 1.3, Maximum = 2.2, Value = 1.6, TickFrequency = 0.1, IsSnapToTickEnabled = true, Width = 220, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(spacing, "Reading line spacing");
        var paragraphFocus = new CheckBox { Content = "Paragraph focus", IsChecked = true, ToolTip = "Emphasize only the current prose paragraph." };
        var sentenceFocus = new CheckBox { Content = "Sentence focus", IsChecked = true, ToolTip = "Emphasize the current sentence inside the current paragraph." };
        var longHighlight = new CheckBox { Content = "Highlight long lines (100+ characters)", IsChecked = true, ToolTip = "Mark non-code source lines longer than 100 characters. This is a visual marker, not a grammar claim." };
        var toggles = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        toggles.Children.Add(paragraphFocus);
        toggles.Children.Add(sentenceFocus);
        toggles.Children.Add(longHighlight);
        var controls = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        var columnsPanel = new StackPanel { Margin = new Thickness(0, 0, 16, 4) };
        columnsPanel.Children.Add(new Label { Content = "Column width (characters)", Target = columns });
        columnsPanel.Children.Add(columns);
        var spacingPanel = new StackPanel { Margin = new Thickness(0, 0, 16, 4) };
        spacingPanel.Children.Add(new Label { Content = "Line spacing", Target = spacing });
        spacingPanel.Children.Add(spacing);
        controls.Children.Add(columnsPanel);
        controls.Children.Add(spacingPanel);
        var navigation = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        var previousParagraph = WorkspacePicker.ActionButton(navigation, "Previous paragraph", "Back");
        var nextParagraph = WorkspacePicker.ActionButton(navigation, "Next paragraph", "Forward");
        var previousSentence = WorkspacePicker.ActionButton(navigation, "Previous sentence", "Back");
        var nextSentence = WorkspacePicker.ActionButton(navigation, "Next sentence", "Forward");
        var longPanel = new StackPanel();
        var longScroll = new ScrollViewer
        {
            Content = longPanel,
            MaxHeight = 100,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 4, 0, 0)
        };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(new Label { Content = "Presentation-only page view", Target = viewer });
        panel.Children.Add(viewer);
        panel.Children.Add(controls);
        panel.Children.Add(toggles);
        panel.Children.Add(navigation);
        panel.Children.Add(new Label { Content = "Long-line markers", Target = longScroll });
        panel.Children.Add(longScroll);
        panel.Children.Add(status);
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        int flatSentence = 0;
        (int Paragraph, int Sentence) Current()
        {
            if (paragraphs.Length == 0) return (-1, -1);
            int remaining = Math.Clamp(flatSentence, 0, Math.Max(0, analysis.SentenceCount - 1));
            for (int index = 0; index < paragraphs.Length; index++)
            {
                if (remaining < paragraphs[index].Sentences.Length) return (index, remaining);
                remaining -= paragraphs[index].Sentences.Length;
            }
            return (paragraphs.Length - 1, Math.Max(0, paragraphs[^1].Sentences.Length - 1));
        }
        void MoveParagraph(int delta)
        {
            if (paragraphs.Length == 0) return;
            var (currentParagraph, _) = Current();
            int target = Math.Clamp(currentParagraph + delta, 0, paragraphs.Length - 1);
            int start = 0;
            for (int index = 0; index < target; index++) start += paragraphs[index].Sentences.Length;
            flatSentence = start;
            Render();
        }
        void MoveSentence(int delta)
        {
            if (paragraphs.Length == 0) return;
            flatSentence = Math.Clamp(flatSentence + delta, 0, Math.Max(0, analysis.SentenceCount - 1));
            Render();
        }
        void Render()
        {
            if (closing || activeTask is null) return;
            int width = (int)Math.Round(NotebookWritingAids.ColumnWidthPixels((int)Math.Round(columns.Value)));
            viewer.Width = width;
            viewer.HorizontalAlignment = HorizontalAlignment.Center;
            var (currentParagraph, currentSentence) = Current();
            bool paragraphMode = paragraphFocus.IsChecked == true;
            bool sentenceMode = sentenceFocus.IsChecked == true;
            var document = new FlowDocument
            {
                FontSize = 14,
                PagePadding = new Thickness(10),
                FontFamily = WorkspaceFonts.Resolve(WorkspaceTypography.Default.Prose)
            };
            document.SetResourceReference(TextElement.ForegroundProperty, "WorkspaceTextBrush");
            document.SetResourceReference(FlowDocument.BackgroundProperty, "WorkspaceHeaderBrush");
            if (paragraphs.Length == 0)
            {
                var empty = new Paragraph(new Run("No prose paragraphs were found on this page. Headings, code blocks and empty lines are excluded from this presentation view."));
                empty.LineHeight = NotebookWritingAids.LineHeightPixels(spacing.Value, 14);
                document.Blocks.Add(empty);
            }
            else
            {
                for (int index = 0; index < paragraphs.Length; index++)
                {
                    var paragraph = paragraphs[index];
                    bool current = index == currentParagraph;
                    var block = new Paragraph
                    {
                        Margin = new Thickness(0, current && paragraphMode ? 10 : 6, 0, 6),
                        LineHeight = NotebookWritingAids.LineHeightPixels(spacing.Value, 14),
                        LineStackingStrategy = LineStackingStrategy.BlockLineHeight
                    };
                    if (paragraphMode && current)
                    {
                        block.SetResourceReference(TextElement.BackgroundProperty, "WorkspaceSelectionBrush");
                        block.Padding = new Thickness(8, 4, 8, 4);
                        block.Inlines.Add(new Run("▸ ") { FontWeight = FontWeights.Bold });
                    }
                    else if (paragraphMode)
                    {
                        block.SetResourceReference(TextElement.ForegroundProperty, "WorkspaceConfigurationBrush");
                    }
                    for (int sentence = 0; sentence < paragraph.Sentences.Length; sentence++)
                    {
                        if (sentence > 0) block.Inlines.Add(new Run(" "));
                        var run = new Run(paragraph.Sentences[sentence]);
                        if (sentenceMode && current && sentence == currentSentence)
                        {
                            run.SetResourceReference(TextElement.BackgroundProperty, "WorkspaceSelectionBrush");
                            run.FontWeight = FontWeights.SemiBold;
                        }
                        block.Inlines.Add(run);
                    }
                    document.Blocks.Add(block);
                }
            }
            viewer.Document = document;
            longPanel.Children.Clear();
            if (longHighlight.IsChecked == true)
            {
                foreach (var line in analysis.Lines.Where(item => item.IsLong))
                {
                    var border = new Border { Padding = new Thickness(4, 2, 4, 2), Margin = new Thickness(0, 2, 0, 2), CornerRadius = new CornerRadius(2) };
                    border.SetResourceReference(Border.BackgroundProperty, "WorkspaceSelectionBrush");
                    var text = new TextBlock
                    {
                        TextWrapping = TextWrapping.Wrap,
                        Text = "LONG · line " + (line.Line + 1).ToString(CultureInfo.InvariantCulture) + " · " +
                            line.Text.Length.ToString(CultureInfo.InvariantCulture) + " chars · " + line.Text.Trim()
                    };
                    text.SetResourceReference(TextElement.ForegroundProperty, "WorkspaceTextBrush");
                    border.Child = text;
                    longPanel.Children.Add(border);
                }
                if (analysis.LongLineCount == 0)
                    longPanel.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "No non-code source lines exceed 100 characters." });
            }
            else
            {
                longPanel.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Long-line markers are off." });
            }
            bool hasParagraphs = paragraphs.Length > 0;
            previousParagraph.IsEnabled = hasParagraphs && currentParagraph > 0;
            nextParagraph.IsEnabled = hasParagraphs && currentParagraph >= 0 && currentParagraph < paragraphs.Length - 1;
            previousSentence.IsEnabled = hasParagraphs && flatSentence > 0;
            nextSentence.IsEnabled = hasParagraphs && flatSentence < Math.Max(0, analysis.SentenceCount - 1);
            status.Text = hasParagraphs
                ? "Paragraph " + (currentParagraph + 1).ToString(CultureInfo.InvariantCulture) + " of " +
                    paragraphs.Length.ToString(CultureInfo.InvariantCulture) + " · Sentence " +
                    (currentSentence + 1).ToString(CultureInfo.InvariantCulture) + " of " +
                    paragraphs[currentParagraph].Sentences.Length.ToString(CultureInfo.InvariantCulture) + " in this paragraph · " +
                    analysis.SentenceCount.ToString(CultureInfo.InvariantCulture) + " sentence(s) total · " +
                    analysis.WordCount.ToString("N0", CultureInfo.InvariantCulture) + " word token(s) · " +
                    analysis.LongLineCount.ToString(CultureInfo.InvariantCulture) + " long line(s) · column " +
                    ((int)Math.Round(columns.Value)).ToString(CultureInfo.InvariantCulture) + " chars · spacing " +
                    spacing.Value.ToString("0.0", CultureInfo.InvariantCulture) + " · source unchanged."
                : "No prose paragraphs found. Long line count: " +
                    analysis.LongLineCount.ToString(CultureInfo.InvariantCulture) + " · source unchanged.";
        }
        previousParagraph.Click += (_, _) => MoveParagraph(-1);
        nextParagraph.Click += (_, _) => MoveParagraph(1);
        previousSentence.Click += (_, _) => MoveSentence(-1);
        nextSentence.Click += (_, _) => MoveSentence(1);
        columns.ValueChanged += (_, _) => Render();
        spacing.ValueChanged += (_, _) => Render();
        paragraphFocus.Click += (_, _) => Render();
        sentenceFocus.Click += (_, _) => Render();
        longHighlight.Click += (_, _) => Render();
        dialog.Loaded += (_, _) => viewer.Focus();
        Render();
        WorkspaceDialog.Show(dialog, this);
        if (closing || activeTask is null) return;
        Status.Text = "Writing aids closed. The active notebook source was not changed.";
    }
}
