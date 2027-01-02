using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Tasks;
using System.Globalization;
using System.Text.Json;
using System.Windows;

namespace Lockdown_and_Focus;

public partial class Browser
{
    /// <summary>Saves the current page as an explicit reading bookmark only after the user confirms the note and fallback.</summary>
    private async void SaveReadingBookmark_Click(object sender, RoutedEventArgs e)
    {
        var capture = await CaptureReadingStateAsync();
        if (capture is null)
        {
            BrowserFeedback.Text = "No supported HTTP or HTTPS page is available to save. The reading desk saves positions only on explicit request and never records browsing automatically.";
            return;
        }
        if (!disposed)
            owner.SaveReadingBookmark(this, capture.Value.Address, capture.Value.Title, capture.Value.Percent);
    }

    /// <summary>Opens the task-local reading desk focused on saved web positions for this browser.</summary>
    private void ReadingBookmarks_Click(object sender, RoutedEventArgs e) => owner.ShowReadingDesk(this);

    /// <summary>Opens the reading accessibility section where the per-site reading ruler is configured.</summary>
    private async void ReadingRuler_Click(object sender, RoutedEventArgs e) => await ShowReadingOptionsAsync(3);

    /// <summary>Opens reading preferences on the Accessibility section for the active browser.</summary>
    internal void ShowReadingRulerOptions()
    {
        if (!disposed && ReadingOptionsButton.IsEnabled) _ = ShowReadingOptionsAsync(3);
    }

    /// <summary>Captures the current top-level page address, title and bounded fallback scroll percentage on explicit request.</summary>
    /// <returns>Visible page snapshot, or null when no supported HTTP(S) page is available.</returns>
    internal async Task<(string Address, string Title, double Percent)?> CaptureReadingStateAsync()
    {
        if (disposed || !FocusTasks.TryWorkspaceWebUri(Address.Text, out Uri? valid) || valid is null)
            return null;
        string address = valid.AbsoluteUri;
        string title = (Browse.CoreWebView2?.DocumentTitle ?? Title.Text ?? "").Trim();
        if (title.Length == 0) title = valid.Host;
        double percent = 0;
        if (Browse.CoreWebView2 is { } core)
        {
            try
            {
                const string script = "(function(){var s=document.scrollingElement||document.documentElement;if(!s)return 0;var m=Math.max(1,s.scrollHeight-innerHeight);return Math.min(100,Math.max(0,Math.round(s.scrollTop/m*100)));})()";
                string raw = await core.ExecuteScriptAsync(script).WaitAsync(TimeSpan.FromSeconds(5));
                if (double.TryParse((raw ?? "").Trim('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
                    percent = Math.Clamp(parsed, 0, 100);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine("Reading bookmark scroll capture unavailable: " + exception.Message);
            }
        }
        if (disposed) return null;
        return (address, title, percent);
    }

    /// <summary>Resumes a saved web position only when the current page matches; otherwise reports an explicit fallback.</summary>
    /// <param name="bookmark">Saved web reading position.</param>
    /// <returns>Result explaining whether the saved page matched, whether the locator fell back and any fallback guidance.</returns>
    internal async Task<ReadingResumeResult> ResumeReadingAsync(ReadingDeskBookmark bookmark)
    {
        if (bookmark.Kind != ReadingDesk.WebKind)
            return new ReadingResumeResult(false, false, "This saved position is not a web page position.");
        if (disposed || Browse.CoreWebView2 is not { } core)
            return new ReadingResumeResult(false, true, "Open a loaded browser page in this tab before resuming a saved web position.");
        string current = core.Source ?? Address.Text;
        ReadingResumeResult plan = ReadingDesk.PlanWebResume(bookmark, current);
        if (!plan.PageMatched)
            return plan;
        try
        {
            string options = JsonSerializer.Serialize(new
            {
                kind = bookmark.LocatorKind,
                locator = bookmark.Locator,
                percent = bookmark.PositionPercent
            });
            const string script = """
                (options => {
                    const scrollToPercent = () => {
                        const s = document.scrollingElement || document.documentElement;
                        if (!s) return;
                        const max = Math.max(0, s.scrollHeight - innerHeight);
                        const top = Math.round(max * options.percent / 100);
                        s.scrollTop = top;
                        window.scrollTo(0, top);
                    };
                    const wantedText = (options.locator || '').trim().toLowerCase();
                    if (wantedText && options.kind === 'heading') {
                        const heading = Array.from(document.querySelectorAll('h1,h2,h3,h4,h5,h6'))
                            .find(item => (item.textContent || '').trim().toLowerCase() === wantedText);
                        if (heading) { heading.scrollIntoView({ block: 'center' }); return 'anchor'; }
                    }
                    if (wantedText && options.kind === 'text' && document.body) {
                        const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
                        let node;
                        while ((node = walker.nextNode())) {
                            const text = (node.nodeValue || '').toLowerCase();
                            const index = text.indexOf(wantedText);
                            if (index < 0) continue;
                            const range = document.createRange();
                            range.setStart(node, index);
                            range.setEnd(node, Math.min(node.nodeValue.length, index + wantedText.length));
                            const rect = range.getBoundingClientRect();
                            const s = document.scrollingElement || document.documentElement;
                            if (rect.height > 0 || rect.width > 0) {
                                const top = Math.max(0, s.scrollTop + rect.top - innerHeight / 2);
                                s.scrollTop = top;
                                window.scrollTo(0, top);
                                return 'anchor';
                            }
                        }
                    }
                    scrollToPercent();
                    return 'fallback';
                })
                """;
            string result = await core.ExecuteScriptAsync(script + "(" + options + ");").WaitAsync(TimeSpan.FromSeconds(5));
            if (disposed) return new ReadingResumeResult(false, true, "The browser tab closed before the saved position could be restored.");
            bool anchorFound = (result ?? "").Contains("anchor", StringComparison.Ordinal);
            if (anchorFound)
                return new ReadingResumeResult(true, false,
                    bookmark.LocatorKind == ReadingDesk.ScrollLocator
                        ? $"Resumed on the matching page at the saved fallback scroll position ({bookmark.PositionPercent:0.#}%)."
                        : $"Resumed on the matching page at the saved {(bookmark.LocatorKind == ReadingDesk.HeadingLocator ? "heading" : "visible text")} locator.");
            return new ReadingResumeResult(true, true,
                $"The saved locator was not found on the current page. Resumed at the fallback scroll position ({bookmark.PositionPercent:0.#}%). The page may have changed since the position was saved.");
        }
        catch (Exception exception)
        {
            return new ReadingResumeResult(true, true,
                "The browser could not restore the saved locator. Use the fallback position (" + bookmark.PositionPercent.ToString("0.#", CultureInfo.InvariantCulture) +
                "%) or check the page. " + exception.Message);
        }
    }

    /// <summary>Opens the saved HTTP(S) address explicitly after a page mismatch; never changes position or saves a bookmark.</summary>
    /// <param name="address">Saved page address to open in this tab.</param>
    internal void OpenReadingAddress(string address)
    {
        if (disposed) return;
        if (!FocusTasks.TryWorkspaceWebUri(address, out Uri? uri) || uri is null)
        {
            BrowserFeedback.Text = "The saved reading address is not a supported HTTP or HTTPS page.";
            return;
        }
        if (Browse.CoreWebView2 is not { } core)
        {
            BrowserFeedback.Text = "Open a loaded browser page before opening a saved reading address.";
            return;
        }
        try
        {
            core.Navigate(uri.AbsoluteUri);
            BrowserFeedback.Text = "Opened the saved address in this tab. Choose Resume reading again after the page loads to restore the saved position.";
        }
        catch (Exception exception)
        {
            BrowserFeedback.Text = "Could not open the saved reading address: " + exception.Message;
        }
    }
}
