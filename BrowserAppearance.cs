namespace Lockdown_and_Focus;

/// <summary>Validated, local website appearance settings independent of the workspace theme.</summary>
internal sealed record BrowserAppearance(bool Enabled = true, bool UseCssInversion = false, int Brightness = 100,
    int Contrast = 100, int Sepia = 0, int Grayscale = 0)
{
    /// <summary>Restricts values to supported CSS filter ranges.</summary>
    internal BrowserAppearance Normalize() => this with
    {
        Brightness = Math.Clamp(Brightness, 50, 150), Contrast = Math.Clamp(Contrast, 50, 150),
        Sepia = Math.Clamp(Sepia, 0, 100), Grayscale = Math.Clamp(Grayscale, 0, 100)
    };

    /// <summary>Builds a CSS filter from validated integers only; neutral adjustments omit the filter.</summary>
    internal string Filter()
    {
        var value = Normalize();
        if (value.Brightness == 100 && value.Contrast == 100 && value.Sepia == 0 && value.Grayscale == 0) return "";
        return FormattableString.Invariant($"brightness({value.Brightness}%) contrast({value.Contrast}%) sepia({value.Sepia}%) grayscale({value.Grayscale}%)");
    }

    /// <summary>Uses the exact HTTP(S) origin, not a suffix or a URL path, as a site override key.</summary>
    internal static string? SiteKey(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" &&
        string.IsNullOrEmpty(uri.UserInfo) ? uri.GetLeftPart(UriPartial.Authority) : null;
}
