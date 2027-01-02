using Lockdown_and_Focus.Session;

namespace Lockdown_and_Focus.Settings;

/// <summary>Locally saved presentation settings, independent of session restrictions.</summary>
/// <param name="HeadingSize">Task title and instruction size in DIPs.</param>
/// <param name="ContentMargin">Inset around embedded content in DIPs.</param>
/// <param name="ShowNextAction">Whether to display the next action in the header.</param>
/// <param name="ShowHelper">Whether to display the toolbar helper line.</param>
/// <param name="ShowClock">Whether to display elapsed session time.</param>
internal sealed partial record WorkspacePreferences(int HeadingSize, int ContentMargin, bool ShowNextAction, bool ShowHelper, bool ShowClock)
{
    /// <summary>Offers an optional reminder after explicitly returning from a voluntary break.</summary>
    public bool ShowBreakReturn { get; init; }

    /// <summary>Existing workspace appearance.</summary>
    internal static WorkspacePreferences Default { get; } = new(32, 16, true, true, true);

    /// <summary>Optional local shortcut overrides; absent entries use defaults and empty values disable commands.</summary>
    public Dictionary<string, string> Keybindings { get; init; } = new(StringComparer.Ordinal);

    /// <summary>Five font-family roles included with theme colors; sizing and behavior remain independent.</summary>
    public WorkspaceTypography Typography { get; init; } = WorkspaceTypography.Default;

    /// <summary>Whether the selected global or task theme supplies the base font families.</summary>
    public bool UseThemeTypography { get; init; } = true;

    /// <summary>Optional personal role overrides, independent of theme selection and task palette.</summary>
    public WorkspaceFontOverrides FontOverrides { get; init; } = WorkspaceFontOverrides.Empty;

    /// <summary>Personal roles take precedence over the enabled theme or original application defaults.</summary>
    internal WorkspaceTypography EffectiveTypography => FontOverrides.Apply(UseThemeTypography ? Typography : WorkspaceTypography.Default);

    /// <summary>Named theme presets with color and font roles; all other settings retain their defaults.</summary>
    private static IReadOnlyList<(string Name, string Category, WorkspacePreferences Colors)> AuthoredPalettes { get; } = CreateAuthoredPalettes();

    /// <summary>Explicitly authored presets precede all deterministic phase companions.</summary>
    internal static int AuthoredPaletteCount => AuthoredPalettes.Count;

    /// <summary>Only historical families may use the legacy compatibility generator.</summary>
    internal const int LegacyThemeCompletionBoundary = 1280;

    /// <summary>Identifies historical automatically filled companions, not individually designed themes.</summary>
    internal static bool IsLegacyThemeCompanion(string name) => LegacyCompanionNames.Contains(name);

    internal static int LegacyThemeCompanionCount => LegacyCompanionNames.Count;

    /// <summary>Stable names for the eight actual luminance subdivisions.</summary>
    private static readonly string[] ThemeVariantSuffixes =
        { "soft daylight", "brilliant daylight", "deep night", "soft night", "early dawn", "late dawn", "late dusk", "early dusk" };

    private static readonly string[] ThemeVariantPhases =
        { "Light · Soft daylight", "Light · Brilliant daylight", "Dark · Deep night", "Dark · Soft night",
          "Twilight dawn · Early dawn", "Twilight dawn · Late dawn", "Twilight dusk · Late dusk", "Twilight dusk · Early dusk" };

    /// <summary>Resolves one exact theme identity. Historical category-qualified phase names remain aliases of their original family.</summary>
    internal static string ThemeFamilyName(string name, string category)
    {
        foreach (string suffix in ThemeVariantSuffixes)
        {
            if (name.EndsWith(" · " + suffix, StringComparison.Ordinal))
                return name[..^(suffix.Length + 3)];
            if (name == category + " " + suffix) return category;
        }
        if (name == category + " daylight" || name == category + " midnight" ||
            name == category + " sunrise" || name == category + " afterglow") return category;
        return name;
    }

    /// <summary>Individually designed replacements for historical generated companions. Separate from new-theme tax.</summary>
    private static readonly Dictionary<string, WorkspacePreferences> ReviewedThemeCompanions = CreateReviewedThemeCompanions();

    // Keep old saved colors resolvable even after their gallery companion receives individual design.
    private static readonly Dictionary<(string, string, string, string, string, string), string> LegacyColorAliases = new();

    internal static int ReviewedThemeCompanionCount => ReviewedThemeCompanions.Count;

    /// <summary>Completes every named family without modifying or reordering authored presets.</summary>
    internal static IReadOnlyList<(string Name, string Category, WorkspacePreferences Colors)> Palettes { get; } = CompleteThemeFamilies();

    private static readonly HashSet<string> LegacyCompanionNames = Palettes.Skip(AuthoredPaletteCount).Where(item => !ReviewedThemeCompanions.ContainsKey(item.Name)).Select(item => item.Name).ToHashSet(StringComparer.Ordinal);

    private static readonly Dictionary<(string, string, string, string, string, string), string> PaletteNamesByColor =
        Palettes.ToDictionary(palette => palette.Colors.PaletteColorKey(), palette => palette.Name);

    /// <summary>Case-insensitive, six-role identity key, independent of presentation settings.</summary>
    private (string, string, string, string, string, string) PaletteColorKey() =>
        (Background.ToUpperInvariant(), Toolbar.ToUpperInvariant(), Selection.ToUpperInvariant(),
         TextColor.ToUpperInvariant(), Accent.ToUpperInvariant(), Separator.ToUpperInvariant());

    /// <summary>Materializes missing companions once, preserving source category and typography. Seed order and color math are stable.</summary>
    private static IReadOnlyList<(string Name, string Category, WorkspacePreferences Colors)> CompleteThemeFamilies()
    {
        var result = AuthoredPalettes.ToList();
        var colors = result.Select(palette => palette.Colors.PaletteColorKey()).ToHashSet();
        var names = result.Select(palette => palette.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var group in AuthoredPalettes.Select((palette, index) => (Palette: palette, Index: index))
            .GroupBy(item => ThemeFamilyName(item.Palette.Name, item.Palette.Category), StringComparer.Ordinal))
        {
            var seed = group.First();
            var occupied = group.Select(item => item.Palette.Colors.PaletteSubphase).ToHashSet(StringComparer.Ordinal);
            for (int phase = 0; phase < ThemeVariantPhases.Length; phase++)
            {
                if (occupied.Contains(ThemeVariantPhases[phase])) continue;
                if (seed.Index >= LegacyThemeCompletionBoundary)
                    throw new InvalidOperationException("New theme family must explicitly define all eight appearances: " + group.Key);
                string name = group.Key + " · " + ThemeVariantSuffixes[phase];
                if (!names.Add(name)) throw new InvalidOperationException("Duplicate theme variant name: " + name);
                WorkspacePreferences? candidate = null;
                for (int attempt = 0; attempt < 100; attempt++)
                {
                    var proposed = CreateThemeVariant(seed.Palette.Colors, seed.Index, phase, attempt);
                    if (!proposed.IsValid || proposed.PaletteSubphase != ThemeVariantPhases[phase])
                        throw new InvalidOperationException("Invalid theme variant: " + name);
                    if (!colors.Add(proposed.PaletteColorKey())) continue;
                    candidate = proposed;
                    break;
                }
                if (candidate is null) throw new InvalidOperationException("Could not produce unique theme variant: " + name);
                if (ReviewedThemeCompanions.TryGetValue(name, out var reviewed))
                {
                    if (!reviewed.IsValid || reviewed.PaletteSubphase != ThemeVariantPhases[phase] || !colors.Add(reviewed.PaletteColorKey()))
                        throw new InvalidOperationException("Invalid or duplicate individually designed companion: " + name);
                    LegacyColorAliases.Add(candidate.PaletteColorKey(), name);
                    candidate = reviewed;
                }
                result.Add((name, seed.Palette.Category, candidate));
            }
        }
        return result.AsReadOnly();
    }

    /// <summary>Translates a seed palette to six contrast-qualified color roles at the requested luminance subdivision.</summary>
    private static WorkspacePreferences CreateThemeVariant(WorkspacePreferences seed, int index, int phase, int attempt)
    {
        double[][] targets =
        {
            new[] { .83, .91, .74, .035, .07, .33 },
            new[] { .975, .91, .82, .035, .07, .35 },
            new[] { .006, .003, .030, .91, .70, .24 },
            new[] { .03, .015, .07, .91, .74, .27 },
            new[] { .34, .42, .52, .012, .023, .20 },
            new[] { .60, .68, .75, .025, .06, .30 },
            new[] { .08, .055, .035, .92, .74, .31 },
            new[] { .14, .095, .065, .94, .86, .37 },

        };
        double[] target = targets[phase];
        double offset = ((index * 37L + phase * 19 + attempt * 13) % 101 - 50) / 50.0;
        target[0] += offset * (phase == 2 ? .0007 : phase == 3 ? .004 : .008);
        target[4] += offset * .009;
        target[5] += offset * .055;
        var accent = ThemeRgb.Parse(seed.Accent);
        return seed with
        {
            Background = ThemeRgb.Parse(seed.Background).Blend(accent, .23).AtLuminance(target[0]),
            Toolbar = ThemeRgb.Parse(seed.Toolbar).Blend(accent, .25).AtLuminance(target[1]),
            Selection = ThemeRgb.Parse(seed.Selection).Blend(accent, .34).AtLuminance(target[2]),
            TextColor = ThemeRgb.Parse(seed.TextColor).Blend(accent, .18).AtLuminance(target[3]),
            Accent = accent.AtLuminance(target[4]),
            Separator = ThemeRgb.Parse(seed.Separator).Blend(accent, .25).AtLuminance(target[5])
        };
    }

    /// <summary>Continuous sRGB interpolation followed by explicit, reproducible channel rounding.</summary>
    private readonly record struct ThemeRgb(double R, double G, double B)
    {
        internal static ThemeRgb Parse(string value) => new(Convert.ToInt32(value.Substring(1, 2), 16),
            Convert.ToInt32(value.Substring(3, 2), 16), Convert.ToInt32(value.Substring(5, 2), 16));

        internal ThemeRgb Blend(ThemeRgb other, double amount) => new(R + (other.R - R) * amount,
            G + (other.G - G) * amount, B + (other.B - B) * amount);

        private static double Linear(double value)
        {
            double normalized = value / 255;
            return normalized <= .04045 ? normalized / 12.92 : Math.Pow((normalized + .055) / 1.055, 2.4);
        }

        private double Brightness => .2126 * Linear(R) + .7152 * Linear(G) + .0722 * Linear(B);

        internal string AtLuminance(double target)
        {
            bool brighter = Brightness < target;
            var end = brighter ? new ThemeRgb(255, 255, 255) : new ThemeRgb(0, 0, 0);
            double lower = 0, upper = 1;
            for (int iteration = 0; iteration < 18; iteration++)
            {
                double middle = (lower + upper) / 2;
                if ((Blend(end, middle).Brightness < target) == brighter) lower = middle;
                else upper = middle;
            }
            var value = Blend(end, (lower + upper) / 2);
            return $"#{(int)Math.Floor(value.R + .5):X2}{(int)Math.Floor(value.G + .5):X2}{(int)Math.Floor(value.B + .5):X2}";
        }
    }

    /// <summary>Compares the six palette colors without considering unrelated workspace preferences or hex casing.</summary>
    /// <param name="other">Palette to compare with this workspace.</param>
    /// <returns>True when all six colors match.</returns>
    internal bool MatchesPalette(WorkspacePreferences other) =>
        string.Equals(Background, other.Background, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Toolbar, other.Toolbar, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Selection, other.Selection, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(TextColor, other.TextColor, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Accent, other.Accent, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Separator, other.Separator, StringComparison.OrdinalIgnoreCase);

    /// <summary>Identifies a named preset from its actual colors, rather than persisting a potentially stale preset name.</summary>
    /// <returns>The matching preset name, or null for custom colors.</returns>
    internal string? PaletteName() => new[] { Background, Toolbar, Selection, TextColor, Accent, Separator }.All(IsColor) &&
        (PaletteNamesByColor.TryGetValue(PaletteColorKey(), out string? name) || LegacyColorAliases.TryGetValue(PaletteColorKey(), out name)) ? name : null;

    /// <summary>Tests a preset against the selected category and optional local search text.</summary>
    /// <param name="name">Preset name.</param>
    /// <param name="category">Preset category.</param>
    /// <param name="selectedCategory">Selected category, or null for all.</param>
    /// <param name="query">Name or category search text.</param>
    /// <returns>True when the preset should remain visible.</returns>
    internal static bool PaletteVisible(string name, string category, string? selectedCategory, string query) =>
        (selectedCategory is null || string.Equals(category, selectedCategory, StringComparison.OrdinalIgnoreCase)) &&
        FocusCompanion.ResourceSearchMatches(name + " " + category, query);

    /// <summary>Comfortable, Standard or Compact spacing preset independent of font size and workspace zoom.</summary>
    public string DensityPreset { get; init; } = WorkspaceDensity.DefaultName;
    /// <summary>Separate instruction size, or null to inherit the original heading size.</summary>
    public int? InstructionSize { get; init; }
    /// <summary>Reduce long instructions to fit the available width when possible.</summary>
    public bool AutoFitInstructions { get; init; } = true;
    /// <summary>Smallest preferred fitted instruction size, capped by the current layout maximum.</summary>
    public int MinimumInstructionSize { get; init; } = 16;
    /// <summary>Toolbar label size.</summary>
    public int ToolbarTextSize { get; init; } = 14;
    /// <summary>Toolbar icon size.</summary>
    public int IconSize { get; init; } = 28;
    /// <summary>Horizontal spacing within tabs.</summary>
    public int TabSpacing { get; init; } = 8;
    /// <summary>Vertical padding within tabs.</summary>
    public int TabVerticalSpacing { get; init; } = 3;
    /// <summary>Helper and next-action text size.</summary>
    public int DetailSize { get; init; } = 14;
    /// <summary>Footer control text size.</summary>
    public int FooterSize { get; init; } = 14;
    /// <summary>Minimum notebook base text size, in device-independent pixels.</summary>
    internal const int MinimumNotebookFontSize = 10;
    /// <summary>Maximum notebook base text size, in device-independent pixels.</summary>
    internal const int MaximumNotebookFontSize = 24;
    /// <summary>Minimum and maximum layout zoom for application-owned workspace UI.</summary>
    internal const int MinimumWorkspaceZoom = 75, MaximumWorkspaceZoom = 125;
    /// <summary>Persisted global application UI scale in percent; independent of native application and browser page zoom.</summary>
    public int WorkspaceZoom { get; init; } = 100;
    /// <summary>Minimum and maximum zoom for the rendered notebook document.</summary>
    internal const int MinimumNotebookPreviewZoom = 75, MaximumNotebookPreviewZoom = 200;
    /// <summary>Independent rendered notebook zoom in percent.</summary>
    public int NotebookPreviewZoom { get; init; } = 100;
    /// <summary>Workspace scale for reflow and modal dialog layout.</summary>
    internal double WorkspaceZoomFactor => WorkspaceZoom / 100.0;
    /// <summary>Moves a percentage by one increment or resets it, respecting its own bounds.</summary>
    internal static int ZoomStep(int current, string action, int minimum, int maximum, int step) =>
        Math.Clamp(action switch { "out" => current - step, "in" => current + step, "reset" => 100, _ => current }, minimum, maximum);

    /// <summary>Independent base size for notebook controls and Markdown source.</summary>
    public int NotebookFontSize { get; init; } = 14;

    /// <summary>Use plain, readable fonts in rendered notes without changing theme or source fonts.</summary>
    public bool PlainNotebookPreview { get; init; }

    /// <summary>Notebook controls stay readable independently of the chosen source text size.</summary>
    internal int NotebookChromeSize => Math.Clamp(NotebookFontSize, 13, 16);

    /// <summary>Rendered prose scales from its own 14-DIP reference, independently of source text size.</summary>
    internal double NotebookRenderSize => 14.0 * NotebookPreviewZoom / 100.0;

    /// <summary>Resolves the optional notebook-only reading font roles.</summary>
    internal WorkspaceTypography NotebookRenderTypography(WorkspaceTypography effective) => PlainNotebookPreview
        ? effective with { Heading = "Segoe UI", Prose = "Segoe UI", Code = "Consolas" }
        : effective;

    /// <summary>Number of theme cards instantiated per gallery page.</summary>
    internal const int ThemePageSize = 24;

    /// <summary>Returns the zero-based gallery page for an item, with empty results on page zero.</summary>
    internal static int ThemePageFor(int index) => Math.Max(0, index) / ThemePageSize;
    /// <summary>Whether native local spelling assistance is enabled in the notebook editor.</summary>
    public bool NotebookSpellCheck { get; init; } = true;
    /// <summary>Whether to show application icons alongside their labels.</summary>
    public bool ShowIcons { get; init; } = true;
    /// <summary>Whether to show the quick thought-capture button.</summary>
    public bool ShowQuickCapture { get; init; } = true;
    /// <summary>Whether to show a self-reported progress strip.</summary>
    public bool ShowProgressStrip { get; init; } = true;
    /// <summary>Whether the header displays real-world local time independently of session durations.</summary>
    public bool ShowLocalClock { get; init; } = true;
    /// <summary>Whether to display the local clock using twenty-four-hour notation.</summary>
    public bool LocalClock24Hour { get; init; }
    /// <summary>Whether the header clock includes seconds.</summary>
    public bool LocalClockSeconds { get; init; }
    /// <summary>Uses Windows regional time formatting, including custom day-period designators.</summary>
    public bool FollowWindowsClock { get; init; } = true;
    /// <summary>Shows the short local date beneath the time.</summary>
    public bool ShowLocalDate { get; init; } = true;
    /// <summary>Shows the read-only system status area.</summary>
    public bool ShowSystemStatus { get; init; } = true;
    /// <summary>Shows the character picker independently of system status.</summary>
    public bool ShowEmojiPicker { get; init; } = true;
    /// <summary>Uses a concise system status button instead of all indicators in the header.</summary>
    public bool CompactSystemStatus { get; init; }

    /// <summary>Formats a supplied local time independently of the monotonic session clocks.</summary>
    internal string LocalClockText(DateTimeOffset local, System.Globalization.CultureInfo? culture = null)
    {
        culture ??= System.Globalization.CultureInfo.CurrentCulture;
        string format = FollowWindowsClock ? (LocalClockSeconds ? "T" : "t") :
            LocalClock24Hour ? (LocalClockSeconds ? "HH:mm:ss" : "HH:mm") : (LocalClockSeconds ? "h:mm:ss tt" : "h:mm tt");
        return local.ToString(format, culture);
    }
    /// <summary>Whether new sessions prefer a compact layout while a tool is open.</summary>
    public bool StartCompact { get; init; }
    /// <summary>Whether future sessions filter additional foreground distraction shortcuts.</summary>
    public bool ExtendedShortcuts { get; init; }
    /// <summary>Whether future sessions mask standalone Windows-key Start menu activation.</summary>
    public bool MaskWindowsKey { get; init; }
    /// <summary>Opt-in original-inspired embedded browser developer-tools preference for the next session.</summary>
    public bool LegacyLocalKeys { get; init; }
    /// <summary>Explicit opt-in to recording future sessions by default.</summary>
    public bool RecordHistoryByDefault { get; init; }
    /// <summary>Explicit local speech preference for newly started task sessions.</summary>
    public bool SpokenRemindersByDefault { get; init; }
    /// <summary>Concise UI Automation status announcement verbosity: Off, Important, Standard or All.</summary>
    public string StatusAnnouncementLevel { get; init; } = "Standard";
    /// <summary>Supported persisted announcement verbosity labels.</summary>
    internal static readonly string[] StatusAnnouncementOptions = { "Off", "Important", "Standard", "All" };
    /// <summary>Working minutes between voluntary intention reminders; zero disables them.</summary>
    public int IntentionReminderMinutes { get; init; } = 20;
    /// <summary>Optional visual comfort mode, independent of the theme and task.</summary>
    public string ComfortMode { get; init; } = "Off";
    /// <summary>Requested visual adjustment strength, in percent.</summary>
    public int ComfortStrength { get; init; } = 30;
    /// <summary>Reading tint hue, in opaque RGB notation.</summary>
    public string ComfortTint { get; init; } = "#E6C890";
    /// <summary>Workspace background.</summary>
    public string Background { get; init; } = "#202020";
    /// <summary>Toolbar surface.</summary>
    public string Toolbar { get; init; } = "#2A2A2A";
    /// <summary>Selected and hovered tab surface.</summary>
    public string Selection { get; init; } = "#3A3A3A";
    /// <summary>Ordinary workspace text.</summary>
    public string TextColor { get; init; } = "#FFFFFF";
    /// <summary>Configuration, next-action and selection accent.</summary>
    public string Accent { get; init; } = "#ADD8E6";
    /// <summary>Toolbar separators.</summary>
    public string Separator { get; init; } = "#626262";

    /// <summary>Validates an opaque RGB color, without a WPF dependency.</summary>
    /// <param name="value">Hex color string.</param>
    /// <returns>True for #RRGGBB.</returns>
    internal static bool IsColor(string? value) => value is { Length: 7 } && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit);

    /// <summary>Computes WCAG relative luminance of an already validated RGB color.</summary>
    /// <param name="value">Opaque RGB color.</param>
    /// <returns>Relative luminance.</returns>
    private static double Luminance(string value)
    {
        static double Linear(int channel)
        {
            double normalized = channel / 255.0;
            return normalized <= 0.04045 ? normalized / 12.92 : Math.Pow((normalized + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linear(Convert.ToInt32(value.Substring(1, 2), 16)) +
            0.7152 * Linear(Convert.ToInt32(value.Substring(3, 2), 16)) +
            0.0722 * Linear(Convert.ToInt32(value.Substring(5, 2), 16));
    }

    /// <summary>Derives native control appearance from the actual palette polarity, not a saved theme name.
    /// Invalid in-progress colors retain the dark fallback until a valid palette is accepted.</summary>
    internal bool UsesLightControls => IsColor(Background) && IsColor(TextColor) && Luminance(Background) > Luminance(TextColor);

    /// <summary>Relative brightness of valid base colors; invalid drafts sort first without parsing exceptions.</summary>
    internal double PaletteBrightness => IsColor(Background) ? Luminance(Background) : 0;

    /// <summary>Three-way gallery classification independent of native Fluent control polarity.
    /// Intermediate backgrounds have 6.5–70% relative luminance, with either light or dark text.</summary>
    internal string PaletteAppearance => !IsColor(Background) || !IsColor(TextColor) ? "Custom" :
        PaletteBrightness is >= .065 and <= .70 ? "Twilight" : UsesLightControls ? "Light" : "Dark";

    /// <summary>Detailed brightness category independent of the named theme collection.</summary>
    internal string PalettePhase => PaletteAppearance == "Twilight" ? (UsesLightControls ? "Twilight dawn" : "Twilight dusk") : PaletteAppearance;

    /// <summary>Matches a detailed gallery filter while retaining the combined Twilight choice.</summary>
    internal bool MatchesAppearance(string? filter) => filter is null || filter == PaletteAppearance || filter == PalettePhase || filter == PaletteSubphase;

    /// <summary>Stable luminance subdivisions within the four permanent appearance phases.
    /// Thresholds are fixed at the 1,236-preset checkpoint and independent of gallery filters.</summary>
    internal string PaletteSubphase => PalettePhase switch
    {
        "Light" => PaletteBrightness < .93756 ? "Light · Soft daylight" : "Light · Brilliant daylight",
        "Dark" => PaletteBrightness < .01111 ? "Dark · Deep night" : "Dark · Soft night",
        "Twilight dawn" => PaletteBrightness < .4885 ? "Twilight dawn · Early dawn" : "Twilight dawn · Late dawn",
        "Twilight dusk" => PaletteBrightness < .10163 ? "Twilight dusk · Late dusk" : "Twilight dusk · Early dusk",
        _ => PalettePhase
    };

    /// <summary>Minimum of the six required foreground and surface contrast pairs, or zero for invalid colors.</summary>
    internal double MinimumTextContrast
    {
        get
        {
            string[] foregrounds = { TextColor, Accent };
            string[] surfaces = { Background, Toolbar, Selection };
            if (foregrounds.Concat(surfaces).Any(color => !IsColor(color))) return 0;
            return foregrounds.SelectMany(foreground => surfaces.Select(surface =>
            {
                double first = Luminance(foreground), second = Luminance(surface);
                return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
            })).Min();
        }
    }

    /// <summary>Checks normal-sized text contrast on the workspace surfaces.</summary>
    /// <param name="foreground">Text color.</param>
    /// <param name="background">Surface color.</param>
    /// <returns>True for at least 4.5:1 contrast.</returns>
    internal static bool HasContrast(string foreground, string background)
    {
        if (!IsColor(foreground) || !IsColor(background))
            return false;
        double first = Luminance(foreground), second = Luminance(background);
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05) >= 4.5;
    }

    /// <summary>Projects a temporary visual comfort palette, preserving accepted colors and contrast.
    /// This modifies only workspace brushes, never device gamma, foreign windows or browser content.</summary>
    /// <param name="appliedStrength">Actual strength after reducing the request if contrast would be lost.</param>
    /// <returns>Effective presentation colors, not a new saved theme.</returns>
    internal WorkspacePreferences ComfortPalette(out int appliedStrength)
    {
        appliedStrength = 0;
        if (!IsValid || ComfortMode == "Off" || ComfortStrength == 0)
            return this;
        static int Channel(string color, int offset) => Convert.ToInt32(color.Substring(offset, 2), 16);
        for (int strength = ComfortStrength; strength > 0; strength--)
        {
            double amount = strength / 100.0;
            string Adjust(string color)
            {
                int red = Channel(color, 1), green = Channel(color, 3), blue = Channel(color, 5);
                if (ComfortMode == "Reading tint")
                {
                    red = (int)Math.Round(red * (1 - amount) + Channel(ComfortTint, 1) * amount);
                    green = (int)Math.Round(green * (1 - amount) + Channel(ComfortTint, 3) * amount);
                    blue = (int)Math.Round(blue * (1 - amount) + Channel(ComfortTint, 5) * amount);
                }
                else
                {
                    green = (int)Math.Round(green * (1 - amount * .18));
                    blue = (int)Math.Round(blue * (1 - amount * .75));
                }
                return $"#{red:X2}{green:X2}{blue:X2}";
            }
            var candidate = this with
            {
                Background = Adjust(Background), Toolbar = Adjust(Toolbar), Selection = Adjust(Selection),
                TextColor = Adjust(TextColor), Accent = Adjust(Accent), Separator = Adjust(Separator)
            };
            if (candidate.IsValid && candidate.UsesLightControls == UsesLightControls)
            {
                appliedStrength = strength;
                return candidate;
            }
        }
        return this;
    }

    /// <summary>Chooses the largest allowed instruction size that fits without additional wrapping.</summary>
    /// <param name="compact">Whether the compact workspace layout is active.</param>
    /// <param name="fits">Measures whether text fits at a candidate font size.</param>
    /// <returns>Configured maximum when fitting is off, or a readable fitted size.</returns>
    internal int FitInstructionSize(bool compact, Func<int, bool> fits)
    {
        int maximum = InstructionSize ?? HeadingSize;
        if (compact)
            maximum = Math.Min(18, maximum);
        if (!AutoFitInstructions)
            return maximum;

        int minimum = Math.Min(MinimumInstructionSize, maximum);
        for (int size = maximum; size > minimum; size--)
        {
            if (fits(size))
                return size;
        }
        // Long instructions wrap at the minimum instead of being clipped or made unreadable.
        return minimum;
    }

    /// <summary>Checks all persisted sizing, color and text-contrast requirements.</summary>
    internal bool IsValid => HeadingSize is >= 18 and <= 48 && ContentMargin is >= 0 and <= 32 && WorkspaceDensity.IsValid(DensityPreset) &&
        (InstructionSize is null or (>= 16 and <= 48)) && MinimumInstructionSize is >= 16 and <= 48 && ToolbarTextSize is >= 10 and <= 24 &&
        IconSize is >= 16 and <= 48 && TabSpacing is >= 2 and <= 24 && TabVerticalSpacing is >= 2 and <= 12 &&
        DetailSize is >= 10 and <= 24 && FooterSize is >= 10 and <= 24 &&
        NotebookFontSize is >= MinimumNotebookFontSize and <= MaximumNotebookFontSize &&
        WorkspaceZoom is >= MinimumWorkspaceZoom and <= MaximumWorkspaceZoom &&
        NotebookPreviewZoom is >= MinimumNotebookPreviewZoom and <= MaximumNotebookPreviewZoom &&
        IntentionReminderMinutes is >= 0 and <= 120 &&
        StatusAnnouncementLevel is ("Off" or "Important" or "Standard" or "All") &&
        Typography is { IsValid: true } && FontOverrides is { IsValid: true } &&
        ComfortMode is ("Off" or "Reading tint" or "Blue light reduction") && ComfortStrength is >= 0 and <= 60 &&
        IsColor(ComfortTint) && IsColor(Separator) && new[] { Background, Toolbar, Selection }.All(surface =>
            HasContrast(TextColor, surface) && HasContrast(Accent, surface));
}
