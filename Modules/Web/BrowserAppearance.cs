namespace Lockdown_and_Focus.Web;

/// <summary>Validated, local website appearance settings independent of the workspace theme.</summary>
/// <param name="Enabled">Manual dark-appearance preference used when scheduling is off or has equal endpoints.</param>
/// <param name="UseCssInversion">Whether the explicitly selected CSS inversion method is used.</param>
/// <param name="Brightness">Brightness filter percentage, normalized to 50–150.</param>
/// <param name="Contrast">Contrast filter percentage, normalized to 50–150.</param>
/// <param name="Sepia">Sepia filter percentage, normalized to 0–100.</param>
/// <param name="Grayscale">Grayscale filter percentage, normalized to 0–100.</param>
/// <param name="LightAdjustments">Whether selected filter adjustments also apply to light appearance.</param>
/// <param name="UseSchedule">Whether the local-hour dark appearance schedule is enabled.</param>
/// <param name="DarkFrom">Local hour at which the scheduled dark interval begins.</param>
/// <param name="LightFrom">Local hour at which the scheduled light interval begins.</param>
internal sealed record BrowserAppearance(bool Enabled = true, bool UseCssInversion = false, int Brightness = 100,
    int Contrast = 100, int Sepia = 0, int Grayscale = 0, bool LightAdjustments = false,
    bool UseSchedule = false, int DarkFrom = 20, int LightFrom = 7)
{
    /// <summary>Restricts values to supported CSS filter ranges.</summary>
    /// <returns>New settings value with all numeric ranges normalized.</returns>
    internal BrowserAppearance Normalize() => this with
    {
        Brightness = Math.Clamp(Brightness, 50, 150), Contrast = Math.Clamp(Contrast, 50, 150),
        Sepia = Math.Clamp(Sepia, 0, 100), Grayscale = Math.Clamp(Grayscale, 0, 100),
        DarkFrom = Math.Clamp(DarkFrom, 0, 23), LightFrom = Math.Clamp(LightFrom, 0, 23)
    };

    /// <summary>Resolves the optional local-hour schedule; equal endpoints fall back to the manual setting.</summary>
    /// <param name="hour">Local hour, clamped to zero through twenty-three.</param>
    /// <returns>True when the manual preference or scheduled interval selects dark appearance.</returns>
    internal bool IsDarkAt(int hour)
    {
        BrowserAppearance value = Normalize();
        if (!value.UseSchedule || value.DarkFrom == value.LightFrom) return value.Enabled;
        hour = Math.Clamp(hour, 0, 23);
        return value.DarkFrom < value.LightFrom ? hour >= value.DarkFrom && hour < value.LightFrom :
            hour >= value.DarkFrom || hour < value.LightFrom;
    }

    /// <summary>Returns the next hour boundary at which the effective appearance changes, if any.</summary>
    /// <param name="hour">Current local hour, clamped to zero through twenty-three.</param>
    /// <returns>Next local hour at which the effective appearance changes, or null for a constant setting.</returns>
    internal int? NextSwitchHour(int hour)
    {
        hour = Math.Clamp(hour, 0, 23);
        bool current = IsDarkAt(hour);
        for (int delta = 1; delta <= 24; delta++)
        {
            int next = (hour + delta) % 24;
            if (IsDarkAt(next) != current) return next;
        }
        return null;
    }

    /// <summary>Builds a CSS filter from validated integers only; neutral adjustments omit the filter.</summary>
    /// <returns>Invariant-culture CSS filter value, or an empty string for neutral settings.</returns>
    internal string Filter()
    {
        BrowserAppearance value = Normalize();
        if (value.Brightness == 100 && value.Contrast == 100 && value.Sepia == 0 && value.Grayscale == 0) return "";
        return FormattableString.Invariant($"brightness({value.Brightness}%) contrast({value.Contrast}%) sepia({value.Sepia}%) grayscale({value.Grayscale}%)");
    }

    /// <summary>Uses the exact HTTP(S) origin, not a suffix or a URL path, as a site override key.</summary>
    /// <param name="address">Candidate absolute address.</param>
    /// <returns>Exact HTTP or HTTPS origin without credentials or path, or null when unsupported.</returns>
    internal static string? SiteKey(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" &&
        string.IsNullOrEmpty(uri.UserInfo) ? uri.GetLeftPart(UriPartial.Authority) : null;
}
