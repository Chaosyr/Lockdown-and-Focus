using System.Globalization;
using System.Text;

namespace Lockdown_and_Focus.Puzzles;

/// <summary>Puzzle studio sections available from the standalone optional practice window.</summary>
internal enum PuzzleStudioTab
{
    /// <summary>Searchable selectable-family browser with examples and practice.</summary>
    Collection,
    /// <summary>Seeded challenge code replay and copying.</summary>
    Seed,
    /// <summary>Optional short cabinet boss encounter.</summary>
    Boss,
    /// <summary>Searchable rules, sigil coverage and text board reference.</summary>
    Rulebook,
    /// <summary>Reviewed local fixtures and counterexample viewer.</summary>
    Sandbox,
    /// <summary>Optional per-family difficulty preferences with examples.</summary>
    Calibration
}

/// <summary>Optional per-family puzzle calibration level. It never changes category sampling.</summary>
internal enum PuzzleDifficulty
{
    /// <summary>Shorter prompts and fewer answer choices when calibration ranks candidates.</summary>
    Gentle,
    /// <summary>Unmodified default generator draw.</summary>
    Standard,
    /// <summary>Longer prompts and more answer choices when calibration ranks candidates.</summary>
    Advanced
}

/// <summary>Selectable puzzle family metadata used by the collection browser and rulebook.</summary>
/// <param name="FamilyId">Stable selectable family ID.</param>
/// <param name="Name">Stable family name.</param>
/// <param name="Category">Current broad category.</param>
/// <param name="BaselineDifficulty">Documented default difficulty derived from category and fixed rules.</param>
/// <param name="VariantCount">Number of stable variant IDs that map to this selectable family.</param>
/// <param name="Parameters">Human-readable documented generator parameters.</param>
internal sealed record PuzzleFamilyInfo(int FamilyId, string Name, string Category, PuzzleDifficulty BaselineDifficulty, int VariantCount, string Parameters)
{
    /// <summary>Stable ID label that keeps internal variants distinct from selectable families.</summary>
    internal string IdLabel => VariantCount > 1
        ? $"Stable ID {FamilyId} · 1 selectable family across {VariantCount} variant IDs"
        : $"Stable ID {FamilyId} · 1 variant";

    /// <summary>Browser row summary with category, ID and difficulty.</summary>
    internal string Summary => $"{Category} · {PuzzleCatalogue.DifficultyLabel(BaselineDifficulty)} · {IdLabel}";
}

/// <summary>Deterministic example snapshot shown before choosing a family or difficulty.</summary>
/// <param name="FamilyId">Selectable family ID.</param>
/// <param name="FamilyName">Stable family name.</param>
/// <param name="Category">Broad category.</param>
/// <param name="Difficulty">Calibration used for the example.</param>
/// <param name="Seed">Seed used for the exact example.</param>
/// <param name="Puzzle">Generated puzzle.</param>
internal sealed record PuzzleExample(int FamilyId, string FamilyName, string Category, PuzzleDifficulty Difficulty, int Seed, FocusExitPuzzleSpec Puzzle);

/// <summary>One saved optional difficulty preference for a selectable family.</summary>
/// <param name="FamilyId">Stable selectable family ID.</param>
/// <param name="Difficulty">Exact difficulty name: Gentle, Standard or Advanced.</param>
internal sealed record PuzzleDifficultyEntry(int FamilyId, string Difficulty);

/// <summary>Counts for the selectable collection, independent of session and progress.</summary>
/// <param name="TotalFamilies">Number of selectable families.</param>
/// <param name="Groups">Per-category selectable counts in stable order.</param>
internal sealed record PuzzleCatalogueSummary(int TotalFamilies, IReadOnlyList<(string Category, int Count)> Groups);

/// <summary>Pure browse, filter and difficulty-description helpers for selectable puzzle families.</summary>
internal static class PuzzleCatalogue
{
    /// <summary>All selectable families in stable ID order; internal slider variants are excluded.</summary>
    internal static IReadOnlyList<PuzzleFamilyInfo> Families { get; } = BuildFamilies();

    /// <summary>Whether the supplied stable ID names one independently selectable family.</summary>
    /// <param name="familyId">Candidate stable ID.</param>
    /// <returns>True for a selectable family ID, false for an internal variant or out-of-range ID.</returns>
    internal static bool IsSelectable(int familyId) =>
        familyId >= 0 && familyId < FocusExitPuzzleSpec.Families.Count && FocusExitPuzzleSpec.FamilyIdentity(familyId) == familyId;

    /// <summary>Finds metadata for one selectable family ID.</summary>
    /// <param name="familyId">Selectable family ID.</param>
    /// <returns>Family metadata.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The ID is not selectable.</exception>
    internal static PuzzleFamilyInfo Find(int familyId)
    {
        if (!IsSelectable(familyId)) throw new ArgumentOutOfRangeException(nameof(familyId), "Choose a selectable family ID.");
        foreach (var info in Families)
            if (info.FamilyId == familyId) return info;
        throw new ArgumentOutOfRangeException(nameof(familyId), "Choose a selectable family ID.");
    }

    /// <summary>Readable label for a difficulty choice.</summary>
    /// <param name="difficulty">Difficulty choice.</param>
    /// <returns>Gentle, Standard or Advanced.</returns>
    internal static string DifficultyLabel(PuzzleDifficulty difficulty) => difficulty switch
    {
        PuzzleDifficulty.Gentle => "Gentle",
        PuzzleDifficulty.Advanced => "Advanced",
        _ => "Standard"
    };

    /// <summary>Parses one exact difficulty name without accepting numeric enum text.</summary>
    /// <param name="value">Candidate text.</param>
    /// <param name="difficulty">Parsed difficulty when valid.</param>
    /// <returns>True for Gentle, Standard or Advanced in any case.</returns>
    internal static bool TryParseDifficulty(string? value, out PuzzleDifficulty difficulty)
    {
        difficulty = PuzzleDifficulty.Standard;
        string text = (value ?? "").Trim();
        foreach (PuzzleDifficulty candidate in Enum.GetValues<PuzzleDifficulty>())
        {
            if (!DifficultyLabel(candidate).Equals(text, StringComparison.OrdinalIgnoreCase)) continue;
            difficulty = candidate;
            return true;
        }
        return false;
    }

    /// <summary>Filters selectable families by literal text, category and difficulty.</summary>
    /// <param name="query">Optional case-insensitive substring for name, category or ID.</param>
    /// <param name="category">Optional exact category, or null/empty for all.</param>
    /// <param name="difficulty">Optional baseline difficulty filter.</param>
    /// <returns>Matching selectable families in stable ID order.</returns>
    internal static PuzzleFamilyInfo[] Filter(string? query, string? category, PuzzleDifficulty? difficulty)
    {
        string text = (query ?? "").Trim();
        string? group = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        return Families.Where(info => (group is null || info.Category == group) &&
            (difficulty is null || info.BaselineDifficulty == difficulty.Value) &&
            (text.Length == 0 || info.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                info.Category.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                info.FamilyId.ToString(CultureInfo.InvariantCulture).Contains(text, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
    }

    /// <summary>Counts selectable families by category for browser summaries.</summary>
    /// <returns>Total and per-category counts in stable category order.</returns>
    internal static PuzzleCatalogueSummary Summary()
    {
        var groups = Families.GroupBy(info => info.Category, StringComparer.Ordinal)
            .Select(group => (group.Key, group.Count())).ToArray();
        return new PuzzleCatalogueSummary(Families.Count, groups);
    }

    /// <summary>Builds a deterministic example before a family or difficulty is selected.</summary>
    /// <param name="familyId">Selectable family ID.</param>
    /// <param name="difficulty">Optional difficulty override; family baseline when null.</param>
    /// <returns>Example metadata and generated puzzle.</returns>
    internal static PuzzleExample Example(int familyId, PuzzleDifficulty? difficulty = null)
    {
        var info = Find(familyId);
        PuzzleDifficulty tier = difficulty ?? info.BaselineDifficulty;
        int seed = unchecked((1009 + familyId * 37) & int.MaxValue);
        var puzzle = PuzzleDifficultyCalibration.Replay(familyId, seed, tier);
        return new PuzzleExample(familyId, info.Name, info.Category, tier, seed, puzzle);
    }

    /// <summary>Documents the generator parameters that calibration and replay use for a family.</summary>
    /// <param name="info">Family metadata.</param>
    /// <returns>Short parameter description tied to the implemented generator rules.</returns>
    internal static string DocumentedParameters(PuzzleFamilyInfo info)
    {
        if (info.VariantCount > 1)
            return "Seed selects one optional four-row, four-lane cabinet board. The local single-attack model uses Goal = 5 direct damage and only supported vanilla cards and sigils.";
        return info.Category switch
        {
            "Numerical" => "Seed selects operands from the family's documented numeric ranges; shared parameter a reaches 121 and the route maximum is 188.",
            "Wordplay" => "Seed selects one curated word or letter entry; fixed word lengths, alphabet order and letter positions stay unchanged.",
            "Ciphers" => "Seed selects the shift or key and the shared letter pool; alphabet positions wrap modulo 26.",
            "Deduction & comprehension" => "Seed selects codes, rules or names from fixed semantic pools; answer choices are shuffled without changing the valid conclusion.",
            "Patterns & spatial" => "Seed selects coordinates, directions and fixed shape constants; grids use zero-based coordinates where the question says so.",
            "Vocabulary" => "Seed selects one curated definition pair from the shared vocabulary bank; the semantic domain remains fixed.",
            "Card puzzles" => "Seed deals from the standard 52-card deck; Ace is low only where the question uses numeric rank.",
            "Word deduction" => "Seed selects one word or feedback instance from the curated pool; duplicate letters follow the stated matching rule.",
            "Minigames" => "Seed selects the instance from the family's curated or finite game pool; board, deck and token rules remain fixed.",
            _ => "Seed selects one family-generated instance; documented semantic constants remain fixed."
        };
    }

    private static PuzzleFamilyInfo[] BuildFamilies()
    {
        var result = new List<PuzzleFamilyInfo>();
        for (int id = 0; id < FocusExitPuzzleSpec.Families.Count; id++)
        {
            if (FocusExitPuzzleSpec.FamilyIdentity(id) != id) continue;
            string category = FocusExitPuzzleSpec.FamilyGroups[id];
            string name = FocusExitPuzzleSpec.Families[id];
            int variants = FocusExitPuzzleSpec.IsSliderVariant(id)
                ? Enumerable.Range(0, FocusExitPuzzleSpec.Families.Count).Count(candidate => FocusExitPuzzleSpec.FamilyIdentity(candidate) == id)
                : 1;
            var baseline = BaselineDifficulty(category, name);
            string parameters = "";
            var info = new PuzzleFamilyInfo(id, name, category, baseline, variants, parameters);
            result.Add(info with { Parameters = DocumentedParameters(info) });
        }
        return result.ToArray();
    }

    private static PuzzleDifficulty BaselineDifficulty(string category, string name)
    {
        bool complexClue = name.Contains("Two-clue", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Three-", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Weighted", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Multiple", StringComparison.OrdinalIgnoreCase);
        return category switch
        {
            "Vocabulary" or "Wordplay" or "Card puzzles" => complexClue ? PuzzleDifficulty.Standard : PuzzleDifficulty.Gentle,
            "Deduction & comprehension" or "Patterns & spatial" => PuzzleDifficulty.Advanced,
            _ => PuzzleDifficulty.Standard
        };
    }
}

/// <summary>Optional difficulty calibration and preference validation. Category sampling stays untouched.</summary>
internal static class PuzzleDifficultyCalibration
{
    /// <summary>Draws one calibrated candidate using the supplied seed source.</summary>
    /// <param name="random">Seed source.</param>
    /// <param name="familyId">Selectable family ID.</param>
    /// <param name="difficulty">Requested calibration level.</param>
    /// <returns>Generated optional puzzle.</returns>
    internal static FocusExitPuzzleSpec Generate(Random random, int familyId, PuzzleDifficulty difficulty)
    {
        ArgumentNullException.ThrowIfNull(random);
        int seed = random.Next();
        return Replay(familyId, seed, difficulty);
    }

    /// <summary>Replays an exact seed and difficulty deterministically for generator version 1.</summary>
    /// <param name="familyId">Selectable family ID.</param>
    /// <param name="seed">Nonnegative seed value.</param>
    /// <param name="difficulty">Requested calibration level.</param>
    /// <returns>Reproducible optional puzzle.</returns>
    internal static FocusExitPuzzleSpec Replay(int familyId, int seed, PuzzleDifficulty difficulty)
    {
        if (!PuzzleCatalogue.IsSelectable(familyId))
            throw new ArgumentOutOfRangeException(nameof(familyId), "Choose a selectable family ID.");
        if (seed < 0)
            throw new ArgumentOutOfRangeException(nameof(seed), "The seed must be zero or greater.");
        if (difficulty == PuzzleDifficulty.Standard)
            return FocusExitPuzzleSpec.Generate(new Random(seed), familyId);
        var candidates = new List<(int Seed, FocusExitPuzzleSpec Puzzle)>();
        foreach (int offset in new[] { 0, 104729, 224737 })
        {
            int candidateSeed = unchecked((seed + offset) & int.MaxValue);
            candidates.Add((candidateSeed, FocusExitPuzzleSpec.Generate(new Random(candidateSeed), familyId)));
        }
        var ordered = candidates.OrderBy(item => ComplexityScore(item.Puzzle)).ThenBy(item => item.Seed).ToArray();
        return difficulty == PuzzleDifficulty.Gentle ? ordered[0].Puzzle : ordered[^1].Puzzle;
    }

    /// <summary>Checks saved per-family preferences for duplicate, unselectable or invalid entries.</summary>
    /// <param name="entries">Candidate preference entries.</param>
    /// <returns>True when every entry is valid and family IDs are unique.</returns>
    internal static bool ValidPreferences(IReadOnlyList<PuzzleDifficultyEntry>? entries)
    {
        if (entries is null) return false;
        var seen = new HashSet<int>();
        foreach (var entry in entries)
        {
            if (entry is null || !PuzzleCatalogue.IsSelectable(entry.FamilyId) || !seen.Add(entry.FamilyId) ||
                !PuzzleCatalogue.TryParseDifficulty(entry.Difficulty, out _)) return false;
        }
        return true;
    }

    /// <summary>Compares saved preference snapshots for stale-write checks.</summary>
    /// <param name="left">First valid snapshot.</param>
    /// <param name="right">Second valid snapshot.</param>
    /// <returns>True when both snapshots contain the same family tiers.</returns>
    internal static bool SamePreferences(IReadOnlyList<PuzzleDifficultyEntry> left, IReadOnlyList<PuzzleDifficultyEntry> right)
    {
        if (left.Count != right.Count) return false;
        var first = left.OrderBy(entry => entry.FamilyId).ToArray();
        var second = right.OrderBy(entry => entry.FamilyId).ToArray();
        for (int index = 0; index < first.Length; index++)
        {
            if (first[index].FamilyId != second[index].FamilyId) return false;
            if (!PuzzleCatalogue.TryParseDifficulty(first[index].Difficulty, out var leftTier) ||
                !PuzzleCatalogue.TryParseDifficulty(second[index].Difficulty, out var rightTier) ||
                leftTier != rightTier) return false;
        }
        return true;
    }

    /// <summary>Returns the effective difficulty for one family from preferences or its baseline.</summary>
    /// <param name="entries">Saved valid preferences.</param>
    /// <param name="familyId">Selectable family ID.</param>
    /// <returns>Saved preference when present, otherwise the family baseline.</returns>
    internal static PuzzleDifficulty EffectiveDifficulty(IReadOnlyList<PuzzleDifficultyEntry> entries, int familyId)
    {
        foreach (var entry in entries)
            if (entry.FamilyId == familyId && PuzzleCatalogue.TryParseDifficulty(entry.Difficulty, out var parsed)) return parsed;
        return PuzzleCatalogue.Find(familyId).BaselineDifficulty;
    }

    /// <summary>Produces a new preference snapshot with one family tier replaced, added or removed.</summary>
    /// <param name="current">Current valid entries.</param>
    /// <param name="familyId">Selectable family ID.</param>
    /// <param name="difficulty">New tier, or null to return the family to its baseline.</param>
    /// <returns>Sorted distinct replacement snapshot.</returns>
    internal static PuzzleDifficultyEntry[] SetDifficulty(IReadOnlyList<PuzzleDifficultyEntry> current, int familyId, PuzzleDifficulty? difficulty)
    {
        _ = PuzzleCatalogue.Find(familyId);
        var entries = current.Where(entry => entry.FamilyId != familyId).ToList();
        if (difficulty is not null)
            entries.Add(new PuzzleDifficultyEntry(familyId, PuzzleCatalogue.DifficultyLabel(difficulty.Value)));
        return entries.OrderBy(entry => entry.FamilyId).ToArray();
    }

    private static int ComplexityScore(FocusExitPuzzleSpec puzzle)
    {
        if (puzzle.SliderLayout is { } layout)
        {
            var board = InscryptionSliderBoard.Parse(layout);
            var evaluation = board.Evaluate();
            return 200 + evaluation.Damage * 10 + evaluation.Trace.Length * 3;
        }
        int choices = puzzle.Choices.Count * 25;
        int sentences = puzzle.Question.Split(new[] { '.', '?', '!' }, StringSplitOptions.RemoveEmptyEntries).Length * 12;
        int numeric = puzzle.IsNumeric ? puzzle.Answer.Length * 3 : 0;
        return puzzle.Question.Length + puzzle.Explanation.Length / 2 + puzzle.Hint.Length / 2 + choices + sentences + numeric;
    }
}

/// <summary>Versioned seed challenge carrying the family, seed and calibration needed for exact replay.</summary>
/// <param name="Version">Generator version embedded in the copied code; currently 1.</param>
/// <param name="FamilyId">Selectable family ID.</param>
/// <param name="Seed">Nonnegative seed used for deterministic generation.</param>
/// <param name="Difficulty">Calibration level used for the replay.</param>
internal sealed record PuzzleSeedChallenge(int Version, int FamilyId, int Seed, PuzzleDifficulty Difficulty)
{
    /// <summary>Canonical copyable seed code.</summary>
    internal string Code => PuzzleSeedCodec.Format(this);
}

/// <summary>Copies, validates and replays seeded puzzle challenges without promising cross-version compatibility.</summary>
internal static class PuzzleSeedCodec
{
    /// <summary>Current embedded generator version; changed generators need a new version or reviewed fixture.</summary>
    internal const int CurrentVersion = 1;

    /// <summary>Formats a validated challenge as LDF-1-family-seed-difficulty.</summary>
    /// <param name="challenge">Challenge to format.</param>
    /// <returns>Canonical seed code.</returns>
    internal static string Format(PuzzleSeedChallenge challenge)
    {
        if (challenge is null) throw new ArgumentNullException(nameof(challenge));
        return string.Join("-", "LDF", challenge.Version.ToString(CultureInfo.InvariantCulture),
            challenge.FamilyId.ToString(CultureInfo.InvariantCulture), challenge.Seed.ToString(CultureInfo.InvariantCulture),
            PuzzleCatalogue.DifficultyLabel(challenge.Difficulty).ToLowerInvariant());
    }

    /// <summary>Validates a copied seed code and rejects unsupported versions or internal variant IDs.</summary>
    /// <param name="input">Candidate seed code text.</param>
    /// <param name="challenge">Parsed challenge when valid.</param>
    /// <param name="error">Visible validation error when invalid.</param>
    /// <returns>True when the code can be replayed exactly.</returns>
    internal static bool TryParse(string? input, out PuzzleSeedChallenge? challenge, out string error)
    {
        challenge = null;
        error = "";
        string text = (input ?? "").Trim();
        if (text.Length == 0)
        {
            error = "Enter a seed code such as LDF-1-0-7-standard.";
            return false;
        }
        string[] parts = text.Split('-');
        if (parts.Length != 5 || !parts[0].Equals("LDF", StringComparison.OrdinalIgnoreCase))
        {
            error = "Seed code format: LDF-1-family-seed-difficulty.";
            return false;
        }
        if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int version) || version != CurrentVersion)
        {
            error = $"Only generator version {CurrentVersion} can replay here. Changed generators need a new version or reviewed fixture.";
            return false;
        }
        if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int family) ||
            !PuzzleCatalogue.IsSelectable(family))
        {
            error = "Enter a selectable family ID. Internal slider variant IDs are not separate families.";
            return false;
        }
        if (!int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out int seed))
        {
            error = "The seed must be a nonnegative whole number up to 2147483647.";
            return false;
        }
        if (!PuzzleCatalogue.TryParseDifficulty(parts[4], out var difficulty))
        {
            error = "Difficulty must be gentle, standard or advanced.";
            return false;
        }
        challenge = new PuzzleSeedChallenge(version, family, seed, difficulty);
        return true;
    }

    /// <summary>Replays a validated seed challenge with the same family, seed and calibration.</summary>
    /// <param name="challenge">Validated challenge.</param>
    /// <returns>Generated optional puzzle.</returns>
    internal static FocusExitPuzzleSpec Replay(PuzzleSeedChallenge challenge)
    {
        if (challenge is null) throw new ArgumentNullException(nameof(challenge));
        if (challenge.Version != CurrentVersion || !PuzzleCatalogue.IsSelectable(challenge.FamilyId) || challenge.Seed < 0)
            throw new FormatException("Unsupported or invalid seed challenge.");
        return PuzzleDifficultyCalibration.Replay(challenge.FamilyId, challenge.Seed, challenge.Difficulty);
    }

    /// <summary>Builds a readable copy summary with version, family and reproducibility boundary.</summary>
    /// <param name="challenge">Validated challenge.</param>
    /// <returns>Multi-line summary suitable for copying into notes.</returns>
    internal static string Describe(PuzzleSeedChallenge challenge)
    {
        var info = PuzzleCatalogue.Find(challenge.FamilyId);
        return $"Seed code: {challenge.Code}{Environment.NewLine}" +
            $"Generator version: {challenge.Version}{Environment.NewLine}" +
            $"Family: {info.Name} (#{challenge.FamilyId}, {info.Category}){Environment.NewLine}" +
            $"Seed: {challenge.Seed.ToString(CultureInfo.InvariantCulture)}{Environment.NewLine}" +
            $"Difficulty: {PuzzleCatalogue.DifficultyLabel(challenge.Difficulty)}{Environment.NewLine}" +
            $"Parameters: {info.Parameters}{Environment.NewLine}" +
            "Reproducibility: the same code replays with generator version 1. A changed generator needs a new version or a reviewed local fixture; do not assume cross-version compatibility.";
    }
}

/// <summary>Searchable rulebook entry tied to one actual selectable family and generated exemplar.</summary>
/// <param name="FamilyId">Selectable family ID.</param>
/// <param name="FamilyName">Stable family name.</param>
/// <param name="Category">Broad category.</param>
/// <param name="AnswerMode">Exact response contract.</param>
/// <param name="Rules">Implemented local rules and boundaries.</param>
/// <param name="Keyboard">Keyboard controls for answering or operating the board.</param>
/// <param name="ExampleQuestion">Deterministic example question.</param>
/// <param name="ExampleHint">Example hint from the real generator.</param>
/// <param name="ExampleAnswer">Example canonical answer.</param>
/// <param name="ExampleExplanation">Example explanation from the real generator.</param>
internal sealed record PuzzleRulebookEntry(int FamilyId, string FamilyName, string Category, string AnswerMode,
    string Rules, string Keyboard, string ExampleQuestion, string ExampleHint, string ExampleAnswer, string ExampleExplanation);

/// <summary>Sigil coverage row for the accessible rulebook.</summary>
/// <param name="Name">Exact printed sigil or variable power name.</param>
/// <param name="Coverage">Implemented, outside-phase, unresolved or variable-power classification.</param>
internal sealed record PuzzleSigilRule(string Name, string Coverage);

/// <summary>Accessible rulebook and text board descriptions tied to implemented local rules.</summary>
internal static class PuzzleRulebook
{
    /// <summary>Keyboard and accessibility help shared by text puzzles and the cabinet.</summary>
    internal const string KeyboardHelp = "Text puzzle: Enter checks the answer, Tab moves between controls, Delete clears a selected choice, and Skip or Close works immediately. " +
        "Cabinet: Tab or arrow keys move between controls; Up/Down on a focused board tile slide an unlocked card; Ctrl+Z undoes; Ring bell / check resolves the board. " +
        "Studio tabs: Alt+1 to Alt+6 switch sections; Escape closes the window. No answer or encounter is required.";

    /// <summary>Returns whether a sigil is required to be listed in the reference.</summary>
    /// <param name="name">Exact sigil name.</param>
    /// <returns>Coverage classification.</returns>
    internal static string Coverage(string name) => InscryptionSliderBoard.SigilCoverage(name);

    /// <summary>Lists every recognized local sigil and variable power with its coverage label.</summary>
    /// <returns>Alphabetical sigil reference rows.</returns>
    internal static PuzzleSigilRule[] SigilReference()
    {
        var names = InscryptionSliderBoard.CombatSigils.Concat(InscryptionSliderBoard.OutsidePhaseSigils)
            .Concat(InscryptionSliderBoard.UnresolvedSigils).Concat(new[] { "Ants", "Bell" })
            .Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal);
        return names.Select(name => new PuzzleSigilRule(name, InscryptionSliderBoard.SigilCoverage(name))).ToArray();
    }

    /// <summary>Builds a searchable rulebook entry for one family using an actual generated example.</summary>
    /// <param name="familyId">Selectable family ID.</param>
    /// <returns>Rulebook entry tied to the live generator.</returns>
    internal static PuzzleRulebookEntry Entry(int familyId)
    {
        var info = PuzzleCatalogue.Find(familyId);
        var example = PuzzleCatalogue.Example(familyId, null);
        var puzzle = example.Puzzle;
        string answerMode = info.VariantCount > 1 ? "Cabinet board interaction: reach 5 direct damage" :
            puzzle.IsChoice ? $"Choose one of {puzzle.Choices.Count} shuffled choices" :
            puzzle.IsNumeric ? "Whole number" :
            puzzle.Alternatives.Count > 0 ? "Text with explicit accepted aliases" : "Text";
        string rules = info.VariantCount > 1
            ? "Optional local single-attack cabinet model. Rows are enemy reserve, enemy active, your attack and your reserve; lanes resolve left to right. Move unlocked cards vertically into empty slots. A defender blocks direct damage unless the attacker is Airborne or the defender lacks Mighty Leap; supported combat sigils resolve in the local model. Reach 5 direct damage. Locked cards never move. Recognized outside-phase sigils are listed but not simulated; unresolved sigils reject imports, and no mods, assemblies or card overrides load. Example board below is generated with seed " + example.Seed.ToString(CultureInfo.InvariantCulture) + "."
            : CategoryRule(info.Category) + $" Family seed {example.Seed.ToString(CultureInfo.InvariantCulture)} selects the worked example with the same generator used during optional exit. No answer is required to skip or leave.";
        string exampleQuestion = puzzle.Question;
        if (puzzle.SliderLayout is { } layout)
            exampleQuestion = puzzle.Question + Environment.NewLine + Environment.NewLine + DescribeBoard(InscryptionSliderBoard.Parse(layout));
        return new PuzzleRulebookEntry(familyId, info.Name, info.Category, answerMode, rules, KeyboardHelp,
            exampleQuestion, puzzle.Hint, puzzle.Answer, puzzle.Explanation);
    }

    /// <summary>Formats the cabinet board as an accessible plain-text alternative.</summary>
    /// <param name="board">Board snapshot; never modified.</param>
    /// <returns>Row-by-row card list and direct damage preview.</returns>
    internal static string DescribeBoard(InscryptionSliderBoard board)
    {
        if (board is null) throw new ArgumentNullException(nameof(board));
        var builder = new StringBuilder();
        builder.AppendLine("Accessible cabinet text board (4 rows × 4 lanes):");
        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
        {
            builder.Append(SliderPresentation.RowNames[row]).Append(": ");
            var lanes = new List<string>();
            for (int col = 0; col < InscryptionSliderBoard.Size; col++)
            {
                var tile = board.At(row, col);
                if (tile is null)
                {
                    lanes.Add($"lane {col + 1} empty");
                    continue;
                }
                if (!InscryptionSliderBoard.Cards.TryGetValue(tile.Id, out var card))
                {
                    lanes.Add($"lane {col + 1} {tile.Id}");
                    continue;
                }
                string abilities = card.Ability.Length == 0 ? "no printed sigils" : card.Ability;
                lanes.Add($"lane {col + 1} {(tile.Locked ? "locked " : "")}{SliderPresentation.CardName(tile.Id)} " +
                    $"power {card.PowerLabel} health {card.Health} ({abilities})");
            }
            builder.AppendLine(string.Join("; ", lanes) + ".");
        }
        var evaluation = board.Evaluate();
        builder.Append($"Direct damage preview: {evaluation.Damage} of {InscryptionSliderBoard.Goal}. ");
        builder.AppendLine(evaluation.Damage >= InscryptionSliderBoard.Goal ? "Local goal met." : "Local goal not met.");
        builder.AppendLine("Keyboard: Tab/arrows move focus; Up/Down slide a focused unlocked card into an empty slot; Ctrl+Z undoes; Ring bell / check resolves.");
        return builder.ToString().TrimEnd();
    }

    private static string CategoryRule(string category) => category switch
    {
        "Numerical" => "Compute the requested integer from the stated arithmetic rule. Numeric answers accept whole numbers with invariant digits; unlimited checks and immediate skip are always available.",
        "Wordplay" => "Apply the stated letter, word or ordering operation and enter the resulting text. Case and surrounding whitespace are ignored; explicit alternatives listed by the live puzzle are accepted.",
        "Ciphers" => "Apply the stated alphabet shift, substitution or coordinate code. Letters wrap inside A-Z unless the question names another alphabet.",
        "Deduction & comprehension" => "Choose or enter only the conclusion forced by the stated premises. The explanation states why the accepted answer follows.",
        "Patterns & spatial" => "Apply the stated grid, rotation, reflection or route rule. Coordinates are zero-based where the question gives row and column numbers.",
        "Vocabulary" => "Match the definition to its term or the term to its definition. Choice order is shuffled per instance; the semantic pool stays fixed.",
        "Card puzzles" => "Use a standard 52-card deck with ranks Ace through King and four suits. Ace is low only where the question uses numeric rank.",
        "Word deduction" => "Use the live letter constraints or Guess feedback. For Wordle-style feedback, G means exact, Y means misplaced and X means absent or exhausted, consuming duplicate letters only once after exact matches.",
        "Minigames" => "Apply the stated board, deck or token rule. Each optional instance resolves from the live question, and no game installation is needed.",
        _ => "Follow the live question and use the shared hint or solution at any time."
    };
}

/// <summary>One reviewed local fixture with a fixed expected outcome and optional counterexample claim.</summary>
/// <param name="Id">Stable local fixture ID.</param>
/// <param name="Title">Readable title.</param>
/// <param name="Claim">Expected or claimed outcome being checked.</param>
/// <param name="Layout">Portable four-row cabinet layout.</param>
/// <param name="ExpectedDamage">Expected direct damage for the claim.</param>
/// <param name="Counterexample">True when the fixture demonstrates that a claim is false or blocked.</param>
internal sealed record PuzzleFixture(string Id, string Title, string Claim, string Layout, int ExpectedDamage, bool Counterexample);

/// <summary>Step-through result of one reviewed local fixture.</summary>
/// <param name="Fixture">Fixture definition.</param>
/// <param name="Expected">Expected text.</param>
/// <param name="Actual">Observed model text.</param>
/// <param name="ActualDamage">Observed direct damage.</param>
/// <param name="MatchesClaim">Whether observed damage equals the claimed amount.</param>
/// <param name="Passed">Whether the fixture behaved as documented (normal match or reproduced counterexample).</param>
/// <param name="Steps">Ordered expected, setup, resolution and actual steps.</param>
internal sealed record PuzzleFixtureResult(PuzzleFixture Fixture, string Expected, string Actual, int ActualDamage,
    bool MatchesClaim, bool Passed, IReadOnlyList<SliderReplayStep> Steps)
{
    /// <summary>Model-only boundary shown with every fixture result.</summary>
    internal const string Boundary = "Model-only local fixture. It opens no session, contacts no network, does not inspect files and never gates exit.";
}

/// <summary>Reviewed local fixture catalogue and deterministic step runner.</summary>
internal static class PuzzleSandbox
{
    /// <summary>Reviewed fixtures covering supported rules and reproduced counterexamples.</summary>
    internal static IReadOnlyList<PuzzleFixture> Fixtures { get; } = Array.AsReadOnly(new[]
    {
        new PuzzleFixture("trifurcated-strike", "Trifurcated strike reaches three lanes",
            "Claimed 3 direct damage: MantisGod in lane 2 hits lanes 1, 2 and 3.", "|||\n|||\n|MantisGod||\n|||", 3, false),
        new PuzzleFixture("double-strike", "Double strike attacks twice",
            "Claimed 4 direct damage: DireWolf attacks its lane twice.", "|||\n|||\nDireWolf|||\n|||", 4, false),
        new PuzzleFixture("outside-phase", "Recognized outside-phase sigil",
            "Claimed 2 direct damage: Elk attacks lane 1 while its outside-phase sigils are listed but not simulated.", "|||\n|||\nElk|||\n|||", 2, false),
        new PuzzleFixture("counterexample-stinky", "Counterexample: Stinky blocks a claimed Wolf hit",
            "Claimed 3 direct damage from Wolf; enemy Skunk reduces its power and blocks the hit.", "|||\nSkunk|||\nWolf|||\n|||", 3, true),
        new PuzzleFixture("counterexample-armor", "Counterexample: armor stops both DireWolf strikes",
            "Claimed 4 direct damage from DireWolf; MudTurtle armor prevents the first strike and the defender absorbs the second.", "|||\nMudTurtle|||\nDireWolf|||\n|||", 4, true)
    });

    /// <summary>Steps through one fixture with expected/actual comparison and replay trace.</summary>
    /// <param name="fixture">Reviewed local fixture.</param>
    /// <returns>Deterministic result without touching session, files or network.</returns>
    internal static PuzzleFixtureResult Run(PuzzleFixture fixture)
    {
        if (fixture is null) throw new ArgumentNullException(nameof(fixture));
        var board = InscryptionSliderBoard.Parse(fixture.Layout);
        var evaluation = board.Evaluate();
        string expected = $"{fixture.Claim} (claimed {fixture.ExpectedDamage} direct damage)";
        string actual = $"{evaluation.Damage} direct damage; " + (evaluation.Damage >= InscryptionSliderBoard.Goal ? "local goal met" : "local goal not met");
        bool matches = evaluation.Damage == fixture.ExpectedDamage;
        bool passed = fixture.Counterexample ? !matches : matches;
        var steps = new List<SliderReplayStep> { new("Expected", expected) };
        steps.AddRange(SliderReplay.Build(board));
        steps.Add(new SliderReplayStep("Actual", actual + (matches ? " · matches claim" : " · differs from claim")));
        return new PuzzleFixtureResult(fixture, expected, actual, evaluation.Damage, matches, passed, steps.AsReadOnly());
    }
}

/// <summary>Difficulty choices for the optional standalone cabinet boss encounter.</summary>
internal enum BossDifficulty
{
    /// <summary>Three turns, target 8 direct damage.</summary>
    Gentle,
    /// <summary>Three turns, target 12 direct damage.</summary>
    Standard,
    /// <summary>Three turns, target 16 direct damage.</summary>
    Challenging
}

/// <summary>One previewed turn plan in the optional cabinet boss encounter.</summary>
/// <param name="Id">Stable option ID within the encounter.</param>
/// <param name="Title">Visible plan label.</param>
/// <param name="Board">Independent board snapshot for this plan.</param>
/// <param name="Damage">Previewed direct damage from the local model.</param>
/// <param name="Preview">Plain-text resolution preview.</param>
/// <param name="BoardText">Accessible text alternative for the board.</param>
internal sealed record PuzzleBossOption(string Id, string Title, InscryptionSliderBoard Board, int Damage, string Preview, string BoardText);

/// <summary>Optional three-turn cabinet boss encounter with previews, clear rules and immediate skip.</summary>
internal sealed class PuzzleBossEncounter
{
    /// <summary>Number of turns in the short encounter.</summary>
    internal const int TurnCount = 3;

    private static readonly string[][] TurnLayouts =
    {
        new[] { "|||\n|||\nWolf|||\n|||", "|||\n|||\nRaven|||\n|||", "|||\n|||\nWolf|Wolf||\n|||" },
        new[] { "|||\n|||\nDireWolf|||\n|||", "|||\n|||\nVulture|||\n|||", "|||\n|||\nWolf|Raven||\n|||" },
        new[] { "|||\n|||\n|MantisGod||\n|||", "|||\n|||\nWolf|Wolf|Wolf|\n|||", "|||\n|||\nDireWolf||DireWolf|\n|||" }
    };

    private readonly PuzzleBossOption[][] turns;

    /// <summary>Creates a deterministic optional encounter for the chosen difficulty and seed.</summary>
    /// <param name="difficulty">Encounter difficulty target.</param>
    /// <param name="seed">Seed used only to rotate the three plan choices.</param>
    internal PuzzleBossEncounter(BossDifficulty difficulty, int seed)
    {
        Difficulty = difficulty;
        Seed = seed;
        turns = new PuzzleBossOption[TurnCount][];
        int rotation = (unchecked(seed & int.MaxValue)) % 3;
        for (int turn = 0; turn < TurnCount; turn++)
        {
            var options = new PuzzleBossOption[3];
            for (int index = 0; index < 3; index++)
            {
                int layoutIndex = (index + rotation) % 3;
                var board = InscryptionSliderBoard.Parse(TurnLayouts[turn][layoutIndex]);
                var evaluation = board.Evaluate();
                string id = $"turn-{turn + 1}-plan-{index + 1}";
                string title = $"Turn {turn + 1} plan {(char)('A' + index)}";
                string preview = $"Preview: {evaluation.Damage} direct damage. " +
                    (evaluation.Trace.Length == 0 ? "No lane resolution events; direct lanes hit." : string.Join(" ", evaluation.Trace));
                options[index] = new PuzzleBossOption(id, title, board, evaluation.Damage, preview, PuzzleRulebook.DescribeBoard(board));
            }
            turns[turn] = options;
        }
    }

    /// <summary>Chosen difficulty.</summary>
    internal BossDifficulty Difficulty { get; }

    /// <summary>Deterministic option rotation seed.</summary>
    internal int Seed { get; }

    /// <summary>Zero-based current turn index.</summary>
    internal int TurnIndex { get; private set; }

    /// <summary>Direct damage target for the chosen difficulty.</summary>
    internal int TargetDamage => Difficulty switch
    {
        BossDifficulty.Gentle => 8,
        BossDifficulty.Standard => 12,
        _ => 16
    };

    /// <summary>Accumulated direct damage from resolved turns.</summary>
    internal int TotalDamage { get; private set; }

    /// <summary>Whether the user skipped or closed the encounter.</summary>
    internal bool Skipped { get; private set; }

    /// <summary>Whether the encounter ended by skip or after all turns.</summary>
    internal bool Finished => Skipped || TurnIndex >= TurnCount;

    /// <summary>Whether the optional direct-damage target was reached.</summary>
    internal bool ReachedTarget => TotalDamage >= TargetDamage;

    /// <summary>Plans available for the current turn, or empty after completion.</summary>
    internal PuzzleBossOption[] CurrentOptions => Finished ? Array.Empty<PuzzleBossOption>() : turns[TurnIndex];

    /// <summary>Resolves one explicitly chosen previewed plan and advances one turn.</summary>
    /// <param name="optionIndex">Index in <see cref="CurrentOptions"/>.</param>
    /// <returns>Visible feedback; never blocks leaving or requires a win.</returns>
    internal string Resolve(int optionIndex)
    {
        if (Finished) return "The encounter is finished or skipped. You can close it or start another.";
        if (optionIndex < 0 || optionIndex >= CurrentOptions.Length) return "Choose one previewed turn plan first.";
        var option = CurrentOptions[optionIndex];
        TotalDamage += option.Damage;
        TurnIndex++;
        return $"Resolved {option.Title}: {option.Damage} direct damage. Total {TotalDamage} of {TargetDamage}.";
    }

    /// <summary>Skips the encounter immediately without confirmation or further stages.</summary>
    internal void Skip() => Skipped = true;

    /// <summary>Readable current state and non-punitive outcome.</summary>
    internal string Summary
    {
        get
        {
            if (Skipped)
                return $"Encounter skipped after {TurnIndex} of {TurnCount} turn(s) with {TotalDamage} direct damage. Nothing further is required.";
            if (TurnIndex >= TurnCount)
                return $"Encounter complete: {TotalDamage} of {TargetDamage} direct damage. " +
                    (ReachedTarget ? "Target met." : "Target not met; that is fine and you can leave freely.");
            return $"Turn {TurnIndex + 1} of {TurnCount} · {TotalDamage} of {TargetDamage} direct damage · {PuzzleCatalogue.DifficultyLabel((PuzzleDifficulty)(int)Difficulty)} target.";
        }
    }

    /// <summary>Readable label for a boss difficulty.</summary>
    /// <param name="difficulty">Difficulty choice.</param>
    /// <returns>Label with its target.</returns>
    internal static string DifficultyLabel(BossDifficulty difficulty) => difficulty switch
    {
        BossDifficulty.Gentle => "Gentle · target 8 direct damage",
        BossDifficulty.Challenging => "Challenging · target 16 direct damage",
        _ => "Standard · target 12 direct damage"
    };
}
