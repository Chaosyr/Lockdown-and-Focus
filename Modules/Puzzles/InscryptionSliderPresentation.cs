namespace Lockdown_and_Focus.Puzzles;

/// <summary>Independent visual size of a cabinet tile, separate from workspace zoom and font size.</summary>
internal enum SliderTileScale
{
    /// <summary>Denser board for small displays.</summary>
    Compact,
    /// <summary>Default readable tile size.</summary>
    Standard,
    /// <summary>Larger tiles for touch or low-vision use.</summary>
    Large
}

/// <summary>How printed sigils are presented on cabinet tiles.</summary>
internal enum SliderSigilDisplay
{
    /// <summary>Use local vanilla icons when available, otherwise readable compact text.</summary>
    Symbols,
    /// <summary>Always show textual sigil names, without relying on local image files.</summary>
    Text
}

/// <summary>Speed of the optional short tile slide after a legal move.</summary>
internal enum SliderMotionSpeed
{
    /// <summary>Longer, visible slide.</summary>
    Slow,
    /// <summary>Default slide duration.</summary>
    Normal,
    /// <summary>Brief slide duration.</summary>
    Fast,
    /// <summary>Disable move animation.</summary>
    Off
}

/// <summary>Session-local presentation choices for the optional cabinet. No choice changes combat rules or recovery.</summary>
/// <param name="TileScale">Independent tile size.</param>
/// <param name="Sigils">Symbolic or textual sigil presentation.</param>
/// <param name="Motion">Move animation speed.</param>
/// <param name="ReduceMotion">Disable move animation without changing the chosen speed.</param>
/// <param name="HighContrastBoard">Use Windows system colors for the board independent of the workspace palette.</param>
/// <param name="ShowNames">Show readable card names on tiles.</param>
/// <param name="LivePreview">Show live damage preview while arranging cards.</param>
internal sealed record SliderPresentationSettings(
    SliderTileScale TileScale = SliderTileScale.Standard,
    SliderSigilDisplay Sigils = SliderSigilDisplay.Symbols,
    SliderMotionSpeed Motion = SliderMotionSpeed.Normal,
    bool ReduceMotion = false,
    bool HighContrastBoard = false,
    bool ShowNames = true,
    bool LivePreview = true)
{
    /// <summary>Current tile height in device-independent pixels.</summary>
    internal double TileHeight => SliderPresentation.TileHeight(TileScale);

    /// <summary>Current animation duration in milliseconds; zero disables animation.</summary>
    internal double AnimationMilliseconds => SliderPresentation.MoveAnimationMilliseconds(Motion, ReduceMotion);

    /// <summary>Compact visible summary of the active presentation choices.</summary>
    internal string Summary => string.Join(" · ",
        SliderPresentation.ScaleLabel(TileScale),
        SliderPresentation.SigilLabel(Sigils),
        SliderPresentation.MotionLabel(Motion),
        ReduceMotion ? "reduced motion" : "motion on",
        HighContrastBoard ? "high contrast" : "workspace palette");
}

/// <summary>Pure presentation, replay and workshop helpers shared by the cabinet, its tests and the workshop window.</summary>
internal static class SliderPresentation
{
    /// <summary>Explains only abilities present on this layout without evaluating or solving it.</summary>
    /// <param name="board">Current generated, imported or edited cabinet.</param>
    /// <returns>Distinct ability notes in board order, or an empty string for plain cards.</returns>
    internal static string BoardGuide(InscryptionSliderBoard board)
    {
        var abilities = new List<string>();
        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
        for (int column = 0; column < InscryptionSliderBoard.Size; column++)
        {
            if (board.At(row, column) is not { } tile) continue;
            foreach (string ability in InscryptionSliderBoard.Cards[tile.Id].Ability.Split(", ", StringSplitOptions.RemoveEmptyEntries))
                if (!abilities.Contains(ability)) abilities.Add(ability);
        }
        return string.Join(Environment.NewLine, abilities.Select(ability => ability + " — " + (ability switch
        {
            "Airborne" => "Flies over defenders unless they have Mighty Leap.",
            "Mighty Leap" => "Blocks flying attacks.",
            "Loose Tail" => "If a neighboring slot is free, the defender moves and leaves a tail to block.",
            "Leader" => "Adds one power to adjacent allies.",
            "Bell" => "Power is four in the leftmost lane and decreases by one per lane to the right.",
            "Bifurcated Strike" => "Attacks the neighboring lanes instead of the lane ahead.",
            "Trifurcated Strike" => "Attacks ahead and in both neighboring lanes.",
            "Burrower" => "Can move to intercept an attack on an open lane.",
            "Waterborne" => "Submerges when attacked, letting damage through.",
            "Sharp Quills" => "Deals one damage back when hit.",
            "Ants" => "Power depends on the number of allied ants in the active row.",
            "Attack Conduit" => "Boosts allies between connected conduits.",
            "Null Conduit" => "Can complete a circuit with another conduit.",
            _ => InscryptionSliderBoard.SigilCoverage(ability)
        })));
    }

    /// <summary>Visible row labels for the four cabinet rows, top to bottom.</summary>
    internal static IReadOnlyList<string> RowNames { get; } = Array.AsReadOnly(new[] { "Enemy reserve", "Enemy active", "Your attack", "Your reserve" });

    /// <summary>Short row labels used where width is limited.</summary>
    internal static IReadOnlyList<string> RowShortNames { get; } = Array.AsReadOnly(new[] { "Reserve", "Active", "Attack", "Reserve" });

    /// <summary>User-facing name for an independent tile scale.</summary>
    /// <param name="scale">Scale choice.</param>
    /// <returns>Readable option label.</returns>
    internal static string ScaleLabel(SliderTileScale scale) => scale switch
    {
        SliderTileScale.Compact => "Compact tiles",
        SliderTileScale.Large => "Large tiles",
        _ => "Standard tiles"
    };

    /// <summary>User-facing name for a sigil presentation mode.</summary>
    /// <param name="display">Sigil mode.</param>
    /// <returns>Readable option label.</returns>
    internal static string SigilLabel(SliderSigilDisplay display) =>
        display == SliderSigilDisplay.Text ? "Text sigils" : "Symbol sigils";

    /// <summary>User-facing name for a move animation speed.</summary>
    /// <param name="speed">Animation speed choice.</param>
    /// <returns>Readable option label.</returns>
    internal static string MotionLabel(SliderMotionSpeed speed) => speed switch
    {
        SliderMotionSpeed.Slow => "Slow motion",
        SliderMotionSpeed.Fast => "Fast motion",
        SliderMotionSpeed.Off => "Motion off",
        _ => "Normal motion"
    };

    /// <summary>Returns the independent tile height for a scale choice.</summary>
    /// <param name="scale">Tile scale.</param>
    /// <returns>Height in device-independent pixels.</returns>
    internal static double TileHeight(SliderTileScale scale) => scale switch
    {
        SliderTileScale.Compact => 68,
        SliderTileScale.Large => 112,
        _ => 88
    };

    /// <summary>Returns the stat value font size for a scale choice.</summary>
    /// <param name="scale">Tile scale.</param>
    /// <returns>Font size in device-independent pixels.</returns>
    internal static double StatFontSize(SliderTileScale scale) => scale switch
    {
        SliderTileScale.Compact => 12,
        SliderTileScale.Large => 17,
        _ => 14
    };

    /// <summary>Returns the small stat caption font size for a scale choice.</summary>
    /// <param name="scale">Tile scale.</param>
    /// <returns>Font size in device-independent pixels.</returns>
    internal static double CaptionFontSize(SliderTileScale scale) => scale switch
    {
        SliderTileScale.Compact => 8,
        SliderTileScale.Large => 10,
        _ => 9
    };

    /// <summary>Returns the optional local icon extent for a scale choice.</summary>
    /// <param name="scale">Tile scale.</param>
    /// <returns>Icon extent in device-independent pixels.</returns>
    internal static double IconSize(SliderTileScale scale) => scale switch
    {
        SliderTileScale.Compact => 14,
        SliderTileScale.Large => 20,
        _ => 17
    };

    /// <summary>Returns the tile name font size for a scale choice.</summary>
    /// <param name="scale">Tile scale.</param>
    /// <returns>Font size in device-independent pixels.</returns>
    internal static double NameFontSize(SliderTileScale scale) => scale switch
    {
        SliderTileScale.Compact => 8.5,
        SliderTileScale.Large => 11,
        _ => 9.5
    };

    /// <summary>Returns the sigil text wrapping width for a scale choice.</summary>
    /// <param name="scale">Tile scale.</param>
    /// <returns>Maximum text width in device-independent pixels.</returns>
    internal static double SigilTextWidth(SliderTileScale scale) => scale switch
    {
        SliderTileScale.Compact => 48,
        SliderTileScale.Large => 82,
        _ => 64
    };

    /// <summary>Returns the compact stat caption for missing icon files.</summary>
    /// <param name="attack">True for attack, false for health.</param>
    /// <param name="scale">Tile scale.</param>
    /// <returns>Short readable caption that fits narrow tiles.</returns>
    internal static string StatCaption(bool attack, SliderTileScale scale) =>
        scale == SliderTileScale.Compact ? (attack ? "A" : "H") : (attack ? "ATK" : "HP");

    /// <summary>Computes the optional slide animation duration.</summary>
    /// <param name="speed">Selected animation speed.</param>
    /// <param name="reduceMotion">Whether reduced motion suppresses animation.</param>
    /// <returns>Duration in milliseconds, or zero when motion is disabled.</returns>
    internal static double MoveAnimationMilliseconds(SliderMotionSpeed speed, bool reduceMotion)
    {
        if (reduceMotion || speed == SliderMotionSpeed.Off)
            return 0;
        return speed switch
        {
            SliderMotionSpeed.Slow => 280,
            SliderMotionSpeed.Fast => 90,
            _ => 170
        };
    }

    /// <summary>Converts a pointer position within a tile into an upper/lower slide intent.</summary>
    /// <param name="pointerY">Pointer Y relative to the tile.</param>
    /// <param name="tileHeight">Measured tile height.</param>
    /// <returns>-1 for the upper edge, 1 for the lower edge and 0 for the middle or invalid input.</returns>
    internal static int ClickDirection(double pointerY, double tileHeight)
    {
        if (!double.IsFinite(pointerY) || !double.IsFinite(tileHeight) || tileHeight <= 0 || pointerY < 0 || pointerY > tileHeight)
            return 0;
        if (pointerY <= tileHeight * 0.30)
            return -1;
        return pointerY >= tileHeight * 0.70 ? 1 : 0;
    }

    /// <summary>Formats a raw card identifier for visible labels without changing portable data.</summary>
    /// <param name="id">Raw vanilla card identifier.</param>
    /// <returns>Readable name with underscores replaced by spaces.</returns>
    internal static string CardName(string id) => id.Replace('_', ' ');

    /// <summary>Returns an accessible role label for a row.</summary>
    /// <param name="row">Zero-based row.</param>
    /// <returns>Enemy, your attack or your reserve label.</returns>
    internal static string RowSide(int row) => row switch
    {
        0 or 1 => "Enemy",
        2 => "Your attack",
        _ => "Your reserve"
    };
}

/// <summary>One inspectable step in the deterministic cabinet explanation.</summary>
/// <param name="Title">Short step heading.</param>
/// <param name="Detail">Observed setup, resolution or damage result.</param>
/// <param name="IsDamageSummary">True for the final direct-damage summary step.</param>
internal sealed record SliderReplayStep(string Title, string Detail, bool IsDamageSummary = false);

/// <summary>Builds ordered, deterministic explanations from the same board model used for checking.</summary>
internal static class SliderReplay
{
    /// <summary>Creates lane setup steps, resolution trace steps and a final direct-damage summary.</summary>
    /// <param name="board">Current board snapshot; never modified.</param>
    /// <returns>Ordered explanation steps for replay navigation and tests.</returns>
    internal static IReadOnlyList<SliderReplayStep> Build(InscryptionSliderBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);
        var steps = new List<SliderReplayStep>();
        var outside = new SortedSet<string>(StringComparer.Ordinal);
        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
            for (int col = 0; col < InscryptionSliderBoard.Size; col++)
                if (board.At(row, col) is { } tile && InscryptionSliderBoard.Cards.TryGetValue(tile.Id, out var definition))
                    foreach (string ability in definition.Ability.Split(", ", StringSplitOptions.RemoveEmptyEntries))
                        if (InscryptionSliderBoard.OutsidePhaseSigils.Contains(ability))
                            outside.Add(ability);

        steps.Add(new SliderReplayStep("Model",
            "Local single-attack model. Row 2 is enemy active, row 3 is your attack, and lanes resolve left to right. " +
            (outside.Count == 0 ? "No outside-phase sigils are on this board." :
                "Recognized but not simulated outside-phase sigils: " + string.Join(", ", outside) + ". Unsupported cards are rejected at import.")));

        for (int lane = 0; lane < InscryptionSliderBoard.Size; lane++)
        {
            string attacker = Describe(board.At(2, lane));
            string defender = Describe(board.At(1, lane));
            steps.Add(new SliderReplayStep($"Lane {lane + 1}", $"Your attacker: {attacker}. Enemy defender: {defender}."));
        }

        var evaluation = board.Evaluate();
        foreach (string line in evaluation.Trace)
            steps.Add(new SliderReplayStep("Resolution", line));
        steps.Add(new SliderReplayStep("Direct damage",
            $"{evaluation.Damage} of {InscryptionSliderBoard.Goal} direct damage. " +
            (evaluation.Damage >= InscryptionSliderBoard.Goal ? "The local cabinet goal is met." : "The local cabinet goal is not yet met.") +
            " Blocked attacks and creature damage are not direct damage.", true));
        return steps.AsReadOnly();
    }

    /// <summary>Formats a complete explanation for copying into notes or a workshop report.</summary>
    /// <param name="steps">Steps from <see cref="Build"/>.</param>
    /// <returns>Numbered plain-text explanation.</returns>
    internal static string Format(IReadOnlyList<SliderReplayStep> steps) =>
        string.Join(Environment.NewLine, steps.Select((step, index) => $"{index + 1}. {step.Title}: {step.Detail}"));

    /// <summary>Describes one occupied or empty cabinet slot with supported abilities.</summary>
    /// <param name="tile">Slot contents, or null when empty.</param>
    /// <returns>Readable slot summary.</returns>
    private static string Describe(SliderTile? tile)
    {
        if (tile is null)
            return "empty";
        if (!InscryptionSliderBoard.Cards.TryGetValue(tile.Id, out var card))
            return tile.Id;
        string[] abilities = card.Ability.Split(", ", StringSplitOptions.RemoveEmptyEntries);
        string abilityText = abilities.Length == 0 ? "no printed sigils" :
            string.Join("; ", abilities.Select(ability => $"{ability} ({InscryptionSliderBoard.SigilCoverage(ability)})"));
        return $"{SliderPresentation.CardName(tile.Id)} ({card.PowerLabel}/{card.Health}; {abilityText}{(tile.Locked ? "; locked" : "")})";
    }
}

/// <summary>Pure local editing operations for the standalone cabinet workshop.</summary>
internal static class SliderWorkshop
{
    /// <summary>Supported vanilla card identifiers accepted by the portable cabinet parser.</summary>
    internal static IReadOnlyList<string> AllowedCards { get; } = InscryptionSliderBoard.Cards
        .Where(pair => pair.Value.Ability.Split(", ", StringSplitOptions.RemoveEmptyEntries)
            .All(ability => InscryptionSliderBoard.SigilCoverage(ability) is not ("Unrecognized" or "Unresolved combat behavior")))
        .Select(pair => pair.Key)
        .OrderBy(id => id, StringComparer.Ordinal)
        .ToArray();

    /// <summary>Creates a new empty board with four rows and four lanes.</summary>
    /// <returns>Validated empty cabinet board.</returns>
    internal static InscryptionSliderBoard Empty() => InscryptionSliderBoard.Parse("|||\n|||\n|||\n|||");

    /// <summary>Updates one grid cell and validates the complete board again.</summary>
    /// <param name="board">Existing board; not modified.</param>
    /// <param name="row">Zero-based row.</param>
    /// <param name="lane">Zero-based lane.</param>
    /// <param name="id">Vanilla card identifier, or null/empty to clear the slot.</param>
    /// <param name="locked">Whether the new card is locked in place.</param>
    /// <returns>Validated replacement board.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The coordinate is outside the four-by-four grid.</exception>
    internal static InscryptionSliderBoard SetCell(InscryptionSliderBoard board, int row, int lane, string? id, bool locked)
    {
        ArgumentNullException.ThrowIfNull(board);
        if (row is < 0 or >= InscryptionSliderBoard.Size || lane is < 0 or >= InscryptionSliderBoard.Size)
            throw new ArgumentOutOfRangeException(nameof(row), "Workshop coordinates must be inside the four-by-four grid.");
        string? value = string.IsNullOrWhiteSpace(id) ? null : id.Trim();
        // Preserve locks and all other cells from the original portable layout.
        var rows = board.Export().Split('\n').Select(line => line.Split('|').Select(part => part.Trim()).ToArray()).ToArray();
        rows[row][lane] = value is null ? "" : (locked ? "!" : "") + value;
        return InscryptionSliderBoard.Parse(string.Join("\n", rows.Select(parts => string.Join(" | ", parts))));
    }
}
