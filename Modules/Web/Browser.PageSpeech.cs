using Lockdown_and_Focus.Web;
using System.Speech.Synthesis;
using System.Text.Json;
using System.Windows;

namespace Lockdown_and_Focus;

public partial class Browser
{
    /// <summary>Local speech instance for an explicitly requested read of this visible tab.</summary>
    private SpeechSynthesizer? pageSpeech;

    /// <summary>Invalidates pending document reads when navigation, visibility or the requested speech changes.</summary>
    private long pageSpeechRevision;

    /// <summary>Whether the currently requested document extraction is pending.</summary>
    private bool pageSpeechPending;

    /// <summary>Updates speech menu state without touching the document.</summary>
    private void PageSpeechMenu_Opened(object sender, RoutedEventArgs e)
    {
        bool canRead = CanReadPageSpeech();
        ReadPageItem.IsEnabled = ReadSelectionItem.IsEnabled = canRead;
        StopPageSpeechItem.IsEnabled = pageSpeechPending || pageSpeech is not null;
        PausePageSpeechItem.IsEnabled = pageSpeech is not null;
        PausePageSpeechItem.Header = pageSpeech?.State == SynthesizerState.Paused ? "Resume reading" : "Pause reading";
    }

    /// <summary>Requires a visible, initialized HTTP(S) document with no pending navigation.</summary>
    private bool CanReadPageSpeech() =>
        !disposed && IsVisible && Browse.CoreWebView2 is not null && visibleNavigationId is null &&
        BrowserAppearance.SiteKey(Address.Text) is not null;

    /// <summary>Reads visible main-document text on an explicit user request.</summary>
    private async void ReadPage_Click(object sender, RoutedEventArgs e) => await StartPageSpeechAsync(false);

    /// <summary>Reads only the user's selected document text on an explicit user request.</summary>
    private async void ReadSelection_Click(object sender, RoutedEventArgs e) => await StartPageSpeechAsync(true);

    /// <summary>Extracts visible top-level text into memory and speaks it using the installed Windows voice.</summary>
    /// <param name="selectionOnly">Whether an explicit, non-editable selection is required.</param>
    private async Task StartPageSpeechAsync(bool selectionOnly)
    {
        if (!CanReadPageSpeech())
            return;

        StopPageSpeech();
        long revision = pageSpeechRevision;
        string address = Address.Text;
        pageSpeechPending = true;
        BrowserFeedback.Text = "Preparing local speech…";

        // No form values, editable content, cross-origin frames, persistence or network speech service.
        const string selectionScript = """
            (() => {
                const selection = window.getSelection();
                if (!selection || selection.isCollapsed) return "";
                const editable = node => {
                    const element = node?.nodeType === 1 ? node : node?.parentElement;
                    return !element || element.closest("input,textarea,select,form,[contenteditable]:not([contenteditable='false'])");
                };
                if (editable(selection.anchorNode) || editable(selection.focusNode)) return "";
                for (let i = 0; i < selection.rangeCount; i++) {
                    const fragment = selection.getRangeAt(i).cloneContents();
                    if (fragment.querySelector("input,textarea,select,form,[contenteditable]:not([contenteditable='false'])")) return "";
                }
                return selection.toString();
            })()
            """;
        const string pageScript = """
            (() => {
                const root = document.querySelector("main, [role='main'], article") || document.body;
                if (!root) return "";
                const excluded = "script,style,template,noscript,form,input,textarea,select,button,[contenteditable]:not([contenteditable='false']),[hidden],[aria-hidden='true']";
                const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
                const blocks = [];
                let node;
                while ((node = walker.nextNode())) {
                    const parent = node.parentElement;
                    if (!parent || parent.closest(excluded) || !node.textContent.trim()) continue;
                    if (!parent.getClientRects().length || getComputedStyle(parent).visibility !== "visible") continue;
                    const range = document.createRange();
                    range.selectNodeContents(node);
                    if (!range.getClientRects().length) continue;
                    blocks.push(node.textContent.trim());
                }
                return blocks.join(" ");
            })()
            """;

        try
        {
            var core = Browse.CoreWebView2;
            string result = await core.ExecuteScriptAsync(selectionOnly ? selectionScript : pageScript);
            if (revision != pageSpeechRevision || !CanReadPageSpeech() || Address.Text != address)
                return;

            string? content = JsonSerializer.Deserialize<string>(result);
            if (string.IsNullOrWhiteSpace(content))
            {
                BrowserFeedback.Text = selectionOnly ? "Select ordinary webpage text first." : "No readable text was found on this page.";
                return;
            }

            var speech = new SpeechSynthesizer();
            pageSpeech = speech;
            speech.SetOutputToDefaultAudioDevice();
            speech.SpeakCompleted += (_, args) =>
            {
                string message = args.Error is not null ? "Reading failed: " + args.Error.Message :
                    args.Cancelled ? "Reading stopped." : "Reading complete.";
                if (Dispatcher.HasShutdownStarted)
                    return;
                _ = Dispatcher.InvokeAsync(() =>
                {
                    if (disposed || revision != pageSpeechRevision || !ReferenceEquals(pageSpeech, speech))
                        return;
                    StopPageSpeech();
                    BrowserFeedback.Text = message;
                });
            };
            speech.SpeakAsync(content);
            BrowserFeedback.Text = selectionOnly ? "Reading selected text locally." : "Reading page text locally.";
        }
        catch (Exception exception)
        {
            if (!disposed && revision == pageSpeechRevision)
            {
                StopPageSpeech();
                BrowserFeedback.Text = "Local webpage speech unavailable: " + exception.Message;
            }
        }
        finally
        {
            if (revision == pageSpeechRevision)
                pageSpeechPending = false;
        }
    }

    /// <summary>Pauses or resumes only this tab's current local speech.</summary>
    private void PausePageSpeech_Click(object sender, RoutedEventArgs e)
    {
        if (pageSpeech is not { } speech)
            return;
        try
        {
            if (speech.State == SynthesizerState.Paused)
            {
                speech.Resume();
                BrowserFeedback.Text = "Reading resumed.";
            }
            else if (speech.State == SynthesizerState.Speaking)
            {
                speech.Pause();
                BrowserFeedback.Text = "Reading paused.";
            }
        }
        catch (Exception exception)
        {
            StopPageSpeech();
            BrowserFeedback.Text = "Could not change reading state: " + exception.Message;
        }
    }

    /// <summary>Stops a pending or active read at the user's request.</summary>
    private void StopPageSpeech_Click(object sender, RoutedEventArgs e)
    {
        StopPageSpeech();
        BrowserFeedback.Text = "Reading stopped.";
    }

    /// <summary>Invalidates pending work and releases local speech on navigation, tab hide, or teardown.</summary>
    private void StopPageSpeech()
    {
        pageSpeechRevision++;
        pageSpeechPending = false;
        var speech = pageSpeech;
        pageSpeech = null;
        try
        {
            speech?.SpeakAsyncCancelAll();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception.Message);
        }
        try
        {
            speech?.Dispose();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception.Message);
        }
    }
}
