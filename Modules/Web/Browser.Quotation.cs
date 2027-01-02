using Lockdown_and_Focus.Research;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class Browser
{
    /// <summary>Reads an explicit visible page selection for the quotation action.</summary>
    private async void QuoteSelection_Click(object sender, RoutedEventArgs e) =>
        await CapturePageSelectionAsync((selection, title, address, current) =>
            owner.ReviewQuotation(selection, title, address, current));

    /// <summary>Reads only an explicitly selected range from the current top-level page and hands it to an explicit action.</summary>
    /// <param name="capture">Handler receiving exact selected text, page title, verified address and navigation guard.</param>
    private async Task CapturePageSelectionAsync(Action<string, string, string, Func<bool>> capture)
    {
        if (!CanReadPageSpeech() || Browse.CoreWebView2 is not { } core) return;
        string address = core.Source;
        if (!WebsiteCitation.TryAddress(address, out _)) return;
        long revision = pageSpeechRevision;
        Guid session = owner.QuotationSession;
        bool Current() => !disposed && IsVisible && revision == pageSpeechRevision && visibleNavigationId is null &&
            Browse.CoreWebView2 == core && core.Source == address && owner.QuotationSession == session;
        const string script = """
            (() => {
                const s = window.getSelection();
                if (!s || s.rangeCount !== 1 || s.isCollapsed || document.designMode === 'on') return null;
                const r = s.getRangeAt(0);
                const blocked = 'form,input,textarea,select,button,[contenteditable],[role="textbox"],iframe,object,embed,script,style,template,noscript,[hidden],[inert],[aria-hidden="true"]';
                if (document.activeElement?.closest(blocked)) return null;
                const root = r.commonAncestorContainer;
                if (root.getRootNode() !== document) return null;
                function allowed(node) {
                    let e = node.nodeType === 1 ? node : node.parentElement;
                    if (!e || e.closest(blocked) || e.isContentEditable) return false;
                    for (; e; e = e.parentElement) {
                        const css = getComputedStyle(e);
                        if (css.display === 'none' || css.visibility !== 'visible' || +css.opacity === 0 ||
                            css.contentVisibility === 'hidden' || css.clipPath !== 'none' || css.clip !== 'auto' ||
                            css.color === 'rgba(0, 0, 0, 0)' || css.webkitTextFillColor === 'rgba(0, 0, 0, 0)') return false;
                    }
                    if (node.nodeType !== 3 || !node.data.trim()) return true;
                    const part = document.createRange();
                    part.selectNodeContents(node);
                    if (node === r.startContainer) part.setStart(node, r.startOffset);
                    if (node === r.endContainer) part.setEnd(node, r.endOffset);
                    if (part.collapsed) return true;
                    const boxes = [...part.getClientRects()].filter(b => b.width > 0 && b.height > 0);
                    if (!boxes.length) return false;
                    for (let parent = node.parentElement; parent; parent = parent.parentElement) {
                        const style = getComputedStyle(parent);
                        const bounds = parent.getBoundingClientRect();
                        if (['hidden','clip'].includes(style.overflowX) && boxes.some(b => b.left < bounds.left || b.right > bounds.right)) return false;
                        if (['hidden','clip'].includes(style.overflowY) && boxes.some(b => b.top < bounds.top || b.bottom > bounds.bottom)) return false;
                    }
                    return true;
                }
                if (!allowed(root)) return null;
                const walker = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT,
                    {acceptNode: n => r.intersectsNode(n) ? NodeFilter.FILTER_ACCEPT : NodeFilter.FILTER_REJECT});
                let n;
                while ((n = walker.nextNode())) if (!allowed(n)) return null;
                return s.toString();
            })()
            """;
        try
        {
            string json = await core.ExecuteScriptAsync(script).WaitAsync(TimeSpan.FromSeconds(5));
            if (!Current()) return;
            string? selection = JsonSerializer.Deserialize<string>(json);
            if (string.IsNullOrWhiteSpace(selection))
            {
                BrowserFeedback.Text = "Select visible article text outside forms, editors and frames.";
                return;
            }
            capture(selection, core.DocumentTitle, address, Current);
        }
        catch (Exception error) { if (!disposed) BrowserFeedback.Text = "Quotation unavailable. " + error.Message; }
    }
}
