using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Lockdown_and_Focus.Web;

/// <summary>Opt-in webpage reading overrides. Defaults leave the document's authored CSS unchanged.</summary>
/// <param name="DocumentFont">Optional local document font family name.</param>
/// <param name="CodeFont">Optional local code font family name.</param>
/// <param name="TextSize">Root text scale percentage, 100–200.</param>
/// <param name="CodeSize">Code text scale percentage, 100–200.</param>
/// <param name="LineHeight">Document line-height multiplier in tenths; zero leaves authored CSS unchanged.</param>
/// <param name="LetterSpacing">Document letter spacing in tenths of a pixel; zero leaves authored CSS unchanged.</param>
/// <param name="WordSpacing">Document word spacing in tenths of a pixel.</param>
/// <param name="CodeLineHeight">Code line-height multiplier in tenths.</param>
/// <param name="CodeLetterSpacing">Code letter spacing in tenths of a pixel.</param>
/// <param name="CodeWordSpacing">Code word spacing in tenths of a pixel.</param>
/// <param name="HeadingLineHeight">Heading line-height multiplier in tenths.</param>
/// <param name="HeadingLetterSpacing">Heading letter spacing in tenths of a pixel.</param>
/// <param name="HeadingWordSpacing">Heading word spacing in tenths of a pixel.</param>
/// <param name="HighlightLinks">Whether links receive an explicit prominent underline.</param>
/// <param name="ReduceMotion">Whether CSS animations and transitions are reduced.</param>
/// <param name="HideImages">Whether image opacity is reduced to zero without changing layout.</param>
/// <param name="StrongFocus">Whether visible keyboard focus receives a stronger outline.</param>
/// <param name="LeftAlign">Whether document paragraphs use start alignment.</param>
/// <param name="ReadingRulerMode">Optional CSS-only top-level reading ruler: 0 off, 1 movable line guide, 2 paragraph emphasis.</param>
/// <param name="ReadingRulerPosition">Line guide vertical position as a viewport percentage from 10 to 90.</param>
internal sealed record BrowserReadingSettings(string DocumentFont = "", string CodeFont = "", int TextSize = 100,
    int CodeSize = 100, int LineHeight = 0, int LetterSpacing = 0, int WordSpacing = 0,
    int CodeLineHeight = 0, int CodeLetterSpacing = 0, int CodeWordSpacing = 0,
    int HeadingLineHeight = 0, int HeadingLetterSpacing = 0, int HeadingWordSpacing = 0,
    bool HighlightLinks = false, bool ReduceMotion = false, bool HideImages = false,
    bool StrongFocus = false, bool LeftAlign = false, int ReadingRulerMode = 0, int ReadingRulerPosition = 35)
{
    /// <summary>Display names for the optional top-level reading ruler modes.</summary>
    internal static readonly string[] RulerModeNames = { "Off", "Line guide", "Paragraph emphasis" };

    /// <summary>Only permits bounded plain font family names, never CSS fragments or remote font URLs.</summary>
    /// <param name="font">Candidate plain local font family name.</param>
    /// <returns>Trimmed safe font name or an empty string for unsupported input.</returns>
    internal static string SafeFont(string? font) => font is not null && Regex.IsMatch(font, @"\A[\p{L}\p{N} _.,()-]{1,100}\z") ? font.Trim() : "";

    /// <summary>Normalizes settings from both local files and the editor.</summary>
    /// <returns>A new bounded settings value suitable for persistence and CSS generation.</returns>
    internal BrowserReadingSettings Normalize() => this with
    {
        DocumentFont = SafeFont(DocumentFont), CodeFont = SafeFont(CodeFont),
        TextSize = Math.Clamp(TextSize, 100, 200), CodeSize = Math.Clamp(CodeSize, 100, 200),
        LineHeight = Math.Clamp(LineHeight, 0, 25), LetterSpacing = Math.Clamp(LetterSpacing, 0, 30), WordSpacing = Math.Clamp(WordSpacing, 0, 50),
        CodeLineHeight = Math.Clamp(CodeLineHeight, 0, 25), CodeLetterSpacing = Math.Clamp(CodeLetterSpacing, 0, 30), CodeWordSpacing = Math.Clamp(CodeWordSpacing, 0, 50),
        HeadingLineHeight = Math.Clamp(HeadingLineHeight, 0, 25), HeadingLetterSpacing = Math.Clamp(HeadingLetterSpacing, 0, 30), HeadingWordSpacing = Math.Clamp(HeadingWordSpacing, 0, 50),
        ReadingRulerMode = Math.Clamp(ReadingRulerMode, 0, 2), ReadingRulerPosition = Math.Clamp(ReadingRulerPosition, 10, 90)
    };

    /// <summary>Produces reversible CSS only for explicitly changed settings. Does not modify text, controls, or page data.</summary>
    /// <returns>Reversible CSS rules for the non-default, normalized options, or an empty string.</returns>
    internal string Css()
    {
        BrowserReadingSettings v = Normalize();
        StringBuilder css = new();
        string Number(int value, int divisor) => ((decimal)value / divisor).ToString("0.##", CultureInfo.InvariantCulture);
        void Rule(string selector, string body)
        {
            if (body.Length > 0)
                css.Append(selector).Append(" { ").Append(body).Append(" }\n");
        }
        string Typography(string font, int size, int height, int letter, int word)
        {
            StringBuilder result = new();
            if (font.Length > 0) result.Append("font-family: \"").Append(font).Append("\" !important;");
            if (size != 100) result.Append("font-size: ").Append(size).Append("% !important;");
            if (height > 0) result.Append("line-height: ").Append(Number(Math.Max(10, height), 10)).Append(" !important;");
            if (letter > 0) result.Append("letter-spacing: ").Append(Number(letter, 10)).Append("px !important;");
            if (word > 0) result.Append("word-spacing: ").Append(Number(word, 10)).Append("px !important;");
            return result.ToString();
        }
        // Font size on the root affects rem-based text without repeatedly scaling nested paragraphs.
        if (v.TextSize != 100) Rule("html", $"font-size: {v.TextSize}% !important;");
        Rule(":where(p,li,dt,dd,blockquote,figcaption)", Typography(v.DocumentFont, 100, v.LineHeight, v.LetterSpacing, v.WordSpacing)
            + (v.LeftAlign ? "text-align: start !important;" : ""));
        Rule(":where(h1,h2,h3,h4,h5,h6)", Typography(v.DocumentFont, 100, v.HeadingLineHeight, v.HeadingLetterSpacing, v.HeadingWordSpacing));
        Rule(":where(pre,code,kbd,samp)", Typography(v.CodeFont, 100, v.CodeLineHeight, v.CodeLetterSpacing, v.CodeWordSpacing));
        if (v.CodeSize != 100)
        {
            Rule("pre, :not(pre):not(code):not(kbd):not(samp) > :is(code,kbd,samp)", $"font-size: {v.CodeSize}% !important;");
            Rule("pre :is(code,kbd,samp)", "font-size: inherit !important;");
        }
        if (v.HighlightLinks) Rule("a[href]", "text-decoration: underline !important; text-decoration-thickness: .16em !important; text-underline-offset: .15em !important;");
        if (v.StrongFocus) Rule(":focus-visible", "outline: 3px solid currentColor !important; outline-offset: 3px !important;");
        if (v.ReduceMotion) Rule("*,*::before,*::after", "animation-duration: .001s !important; animation-iteration-count: 1 !important; transition-duration: .001s !important; scroll-behavior: auto !important;");
        if (v.HideImages) Rule("img,picture", "opacity: 0 !important;");
        if (v.ReadingRulerMode == 1)
            Rule("html::after", "content: \"\" !important; position: fixed !important; left: 0 !important; right: 0 !important; " +
                $"top: {v.ReadingRulerPosition}vh !important; height: 2.8em !important; " +
                "border-top: 2px solid currentColor !important; border-bottom: 2px solid currentColor !important; " +
                "background: rgba(128,128,128,.06) !important; pointer-events: none !important; z-index: 2147483647 !important;");
        else if (v.ReadingRulerMode == 2)
        {
            Rule(":where(p,li,dt,dd,blockquote,figcaption)", "transition: opacity .15s linear !important;");
            Rule(":where(p,li,dt,dd,blockquote,figcaption):not(:hover):not(:focus-within)", "opacity: .62 !important;");
        }
        return css.ToString();
    }
}

/// <summary>An explicit saved origin profile; never stores paths, query strings, titles or browsing history.</summary>
/// <param name="Origin">Exact normalized HTTP or HTTPS origin.</param>
/// <param name="Appearance">Saved local appearance overrides.</param>
/// <param name="Reading">Saved local reading overrides.</param>
internal sealed record BrowserSiteProfile(string Origin, BrowserAppearance Appearance, BrowserReadingSettings Reading)
{
    /// <summary>Checks that the origin is canonical and both local override objects are present.</summary>
    internal bool IsValid => Origin is not null && BrowserAppearance.SiteKey(Origin) == Origin && Appearance is not null && Reading is not null;
}
