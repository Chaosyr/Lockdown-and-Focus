using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;

namespace Lockdown_and_Focus;

/// <summary>Opt-in webpage reading overrides. Defaults leave the document's authored CSS unchanged.</summary>
internal sealed record BrowserReadingSettings(string DocumentFont = "", string CodeFont = "", int TextSize = 100,
    int CodeSize = 100, int LineHeight = 0, int LetterSpacing = 0, int WordSpacing = 0,
    int CodeLineHeight = 0, int CodeLetterSpacing = 0, int CodeWordSpacing = 0,
    int HeadingLineHeight = 0, int HeadingLetterSpacing = 0, int HeadingWordSpacing = 0,
    bool HighlightLinks = false, bool ReduceMotion = false, bool HideImages = false,
    bool StrongFocus = false, bool LeftAlign = false)
{
    /// <summary>Only permits bounded plain font family names, never CSS fragments or remote font URLs.</summary>
    internal static string SafeFont(string? font) => font is not null && Regex.IsMatch(font, @"\A[\p{L}\p{N} _.,()-]{1,100}\z") ? font.Trim() : "";

    /// <summary>Normalizes settings from both local files and the editor.</summary>
    internal BrowserReadingSettings Normalize() => this with
    {
        DocumentFont = SafeFont(DocumentFont), CodeFont = SafeFont(CodeFont),
        TextSize = Math.Clamp(TextSize, 100, 200), CodeSize = Math.Clamp(CodeSize, 100, 200),
        LineHeight = Math.Clamp(LineHeight, 0, 25), LetterSpacing = Math.Clamp(LetterSpacing, 0, 30), WordSpacing = Math.Clamp(WordSpacing, 0, 50),
        CodeLineHeight = Math.Clamp(CodeLineHeight, 0, 25), CodeLetterSpacing = Math.Clamp(CodeLetterSpacing, 0, 30), CodeWordSpacing = Math.Clamp(CodeWordSpacing, 0, 50),
        HeadingLineHeight = Math.Clamp(HeadingLineHeight, 0, 25), HeadingLetterSpacing = Math.Clamp(HeadingLetterSpacing, 0, 30), HeadingWordSpacing = Math.Clamp(HeadingWordSpacing, 0, 50)
    };

    /// <summary>Produces reversible CSS only for explicitly changed settings. Does not modify text, controls, or page data.</summary>
    internal string Css()
    {
        var v = Normalize();
        var css = new StringBuilder();
        string Number(int value, int divisor) => ((decimal)value / divisor).ToString("0.##", CultureInfo.InvariantCulture);
        void Rule(string selector, string body) { if (body.Length > 0) css.Append(selector).Append(" { ").Append(body).Append(" }\n"); }
        string Typography(string font, int size, int height, int letter, int word)
        {
            var result = new StringBuilder();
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
        return css.ToString();
    }
}

/// <summary>An explicit saved origin profile; never stores paths, query strings, titles or browsing history.</summary>
internal sealed record BrowserSiteProfile(string Origin, BrowserAppearance Appearance, BrowserReadingSettings Reading)
{
    internal bool IsValid => Origin is not null && BrowserAppearance.SiteKey(Origin) == Origin && Appearance is not null && Reading is not null;
}
