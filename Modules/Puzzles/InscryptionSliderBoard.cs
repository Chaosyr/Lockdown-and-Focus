using System.IO;

namespace Lockdown_and_Focus.Puzzles;

/// <summary>A portable SliderPuzzlesAPI slot. A locked card cannot be moved.</summary>
internal sealed record SliderTile(string Id, bool Locked = false);
/// <summary>Frozen vanilla card stats and supported slider-relevant ability or variable power. References: Inscryption Wiki Cards, Sigils, Variable Stats, Loose Tail, Waterborne and Touch of Death. This is a local single-phase model, not the game engine.</summary>
internal sealed record SliderCard(int Attack, int Health, string Ability = "")
{
    /// <summary>Variable-stat name when applicable; otherwise the printed attack value.</summary>
    internal string PowerLabel => Ability.Split(", ").FirstOrDefault(a => a is "Ants" or "Bell" or "Mirror") ?? Attack.ToString();
}

/// <summary>Four rows and four lanes. The middle two rows resolve one player attack phase.</summary>
internal sealed class InscryptionSliderBoard
{
    /// <summary>Number of cabinet rows and opposing lanes.</summary>
    internal const int Size = 4;

    /// <summary>Direct damage needed to satisfy the local cabinet scale.</summary>
    internal const int Goal = 5;

    /// <summary>Row-major slot storage; null denotes an unoccupied slot.</summary>
    private readonly SliderTile?[] cells;

    /// <summary>Creates a board with independently owned slot storage.</summary>
    /// <param name="slots">Sixteen row-major slots to copy.</param>
    private InscryptionSliderBoard(SliderTile?[] slots) => cells = slots.ToArray();

    /// <summary>Reads the immutable tile identity at a known-valid coordinate.</summary>
    /// <param name="row">Zero-based row.</param>
    /// <param name="column">Zero-based lane.</param>
    /// <returns>The tile, or null for an empty slot.</returns>
    internal SliderTile? At(int row, int column) => cells[row * Size + column];

    /// <summary>Creates a board that can be moved independently of this arrangement.</summary>
    /// <returns>An independent board copy.</returns>
    internal InscryptionSliderBoard Copy() => new(cells);

    /// <summary>Exact, case-sensitive vanilla allowlist. No mod registry, DLLs or external card overrides are loaded.</summary>
    internal static IReadOnlyDictionary<string, SliderCard> Cards { get; } =
        new System.Collections.ObjectModel.ReadOnlyDictionary<string, SliderCard>(new Dictionary<string, SliderCard>(StringComparer.Ordinal)
        {
            ["Coyote"] = new(2,1), ["Wolf"] = new(3,2), ["Stoat_Talking"] = new(1,3),
            ["Sparrow"] = new(1,2,"Airborne"), ["Raven"] = new(2,3,"Airborne"),
            ["Bullfrog"] = new(1,2,"Mighty Leap"), ["Skink"] = new(1,2,"Loose Tail"),
            ["Ant"] = new(0,2,"Ants"), ["Porcupine"] = new(1,2,"Sharp Quills"),
            ["Mantis"] = new(1,1,"Bifurcated Strike"), ["RingWorm"] = new(0,1),
            ["Automaton"] = new(1,1), ["LeapBot"] = new(0,2,"Mighty Leap"),
            ["Adder"] = new(1,1,"Touch of Death"), ["Otter"] = new(1,1,"Waterborne"), ["Mole"] = new(0,4,"Burrower"),
            ["Bombbot"] = new(1,1,"Detonator"), ["ForceMage"] = new(0,1,"Repulsive"),
            ["AttackConduit"] = new(0,2,"Attack Conduit"), ["NullConduit"] = new(0,1,"Null Conduit"),
            ["Alpha"] = new(1,2,"Leader"), ["SkeletonMage"] = new(4,1,"Brittle, Gem Dependant"),
            ["MoxTriple"] = new(0,9,"Great Mox"), ["TechMoxTriple"] = new(0,3,"Great Mox"),
            ["MantisGod"] = new(1,1,"Trifurcated Strike"), ["MoleMan"] = new(0,6,"Burrower, Mighty Leap"),
            ["MudTurtle"] = new(2,2,"Armored"), ["Skunk"] = new(0,3,"Stinky"), ["DireWolf"] = new(2,5,"Double Strike"),
            ["DireWolfCub"] = new(1,1,"Bone Digger, Fledgling"), ["Cuckoo"] = new(1,1,"Airborne, Brood Parasite"),
            ["Cockroach"] = new(1,1,"Unkillable"), ["Warren"] = new(0,2,"Rabbit Hole"), ["Vulture"] = new(3,3,"Airborne"),
            ["Bloodhound"] = new(2,3,"Guardian"), ["Elk"] = new(2,4,"Sprinter"), ["ElkCub"] = new(1,1,"Sprinter, Fledgling"),
            ["Moose"] = new(3,7,"Hefty"), ["Pronghorn"] = new(1,3,"Bifurcated Strike, Sprinter"),
            ["Beaver"] = new(1,4,"Dam Builder"), ["RatKing"] = new(2,1,"Bone King"), ["Goat"] = new(0,1,"Worthy Sacrifice"),
            ["Squirrel"] = new(0,1), ["Rabbit"] = new(0,1), ["Boulder"] = new(0,5), ["Dam"] = new(0,2),
            ["Skeleton"] = new(1,1,"Brittle"), ["SquidBell"] = new(0,3,"Bell"),
            ["AntQueen"] = new(0,3,"Ants, Ant Spawner"), ["AntFlying"] = new(0,1,"Ants, Airborne"),
            ["MoxEmerald"] = new(0,1,"Green Mox"), ["MoxRuby"] = new(0,1,"Orange Mox"), ["MoxSapphire"] = new(0,1,"Blue Mox"),
            ["Trap"] = new(0,1,"Steel Trap, Mighty Leap"), ["Cat"] = new(0,1,"Many Lives"), ["Hodag"] = new(1,5,"Blood Lust"), ["Wolverine"] = new(1,3,"Blood Lust"),
            ["SwapBot"] = new(1,5,"Swapper"), ["Shieldbot"] = new(1,1,"Nano Armor")
        });

    /// <summary>Coverage of the single-phase drawer model; recognition is not simulation.</summary>
    internal static IReadOnlyList<string> CombatSigils { get; } = Array.AsReadOnly(new[] { "Airborne", "Mighty Leap", "Loose Tail", "Sharp Quills", "Bifurcated Strike", "Touch of Death", "Waterborne", "Burrower", "Detonator", "Repulsive", "Attack Conduit", "Null Conduit", "Leader", "Brittle", "Gem Dependant", "Great Mox", "Trifurcated Strike", "Armored", "Stinky", "Double Strike", "Green Mox", "Orange Mox", "Blue Mox", "Steel Trap", "Nano Armor", "Annoying", "Made of Stone", "Blood Lust", "Swapper", "Ruby Heart", "Gem Animator", "Buff When Powered", "Trifurcated When Powered" });
    /// <summary>Recognized sigils requiring events outside the local single-attack model.</summary>
    internal static IReadOnlyList<string> OutsidePhaseSigils { get; } = Array.AsReadOnly(new[] { "Rabbit Hole", "Bees Within", "Sprinter", "Fledgling", "Dam Builder", "Hoarder", "Fecundity", "Corpse Eater", "Bone King", "Unkillable", "Hefty", "Ant Spawner", "Guardian", "Many Lives", "Worthy Sacrifice", "Trinket Bearer", "Amorphous", "Tidal Lock", "Bellist", "Bone Digger", "Skeleton Crew", "Mental Gemnastics", "Handy", "Squirrel Shedder", "Spawn Conduit", "Battery Bearer", "Energy Conduit", "Bomb Spewer", "Power Dice", "Enlarge", "Disentomb", "Energy Gun", "Looter", "True Scholar", "Stimulate", "Bonehorn", "Overclocked", "Hostage File", "Transformer", "Gem Guardian", "Vessel Printer", "Gem Spawn Conduit", "Gift Bearer", "Gift When Powered", "Clinger", "Brood Parasite", "Rampager", "Morsel", "Scavenger", "Finical Hatchling" });
    /// <summary>Combat-dependent sigils not yet modeled; affected cards are rejected during import.</summary>
    internal static IReadOnlyList<string> UnresolvedSigils { get; } = Array.AsReadOnly(new[] { "Frozen Away", "Omni Strike", "Sentry", "Double Death", "Kraken Waterborne", "Sniper", "Bomb Latch", "Brittle Latch", "Shield Latch", "Dead Byte", "Gem Detonator" });
    /// <summary>Classifies a printed sigil or variable power by implemented local behavior.</summary>
    /// <param name="name">Exact printed ability name.</param>
    /// <returns>Human-readable coverage label, not a claim of game-engine equivalence.</returns>
    internal static string SigilCoverage(string name) =>
        CombatSigils.Contains(name) ? "Local combat model" :
        OutsidePhaseSigils.Contains(name) ? "Requires other game events; not simulated" :
        UnresolvedSigils.Contains(name) ? "Unresolved combat behavior" :
        name is "Ants" or "Bell" ? "Variable power" : "Unrecognized";

    /// <summary>Parses four pipe-delimited rows. Rejects the entire puzzle if any card is not in the supported vanilla catalogue.</summary>
    /// <param name="source">Portable cabinet text containing four pipe-delimited rows.</param>
    /// <returns>Validated local board, or a format exception for unsupported input.</returns>
    internal static InscryptionSliderBoard Parse(string source)
    {
        var rows = source.TrimStart('\uFEFF').Split('\n').Where(line => line.Contains('|')).ToArray();
        if (source.Length > 65536) throw new FormatException("Puzzle text exceeds 64 KiB.");
        if (rows.Length != Size) throw new FormatException("Expected four pipe-delimited rows.");
        var slots = new SliderTile?[16];
        var unknown = new HashSet<string>(StringComparer.Ordinal);
        for (int row = 0; row < Size; row++)
        {
            string[] parts = rows[row].Split('|');
            if (parts.Length != Size) throw new FormatException($"Row {row + 1} must have exactly four slots.");
            for (int col = 0; col < Size; col++)
            {
                string value = parts[col].Trim();
                if (value.Length == 0) continue;
                bool locked = value.StartsWith('!');
                string id = locked ? value[1..].Trim() : value;
                if (id.Length == 0 || id.Contains('!') || id.Any(char.IsControl))
                    throw new FormatException($"Invalid card ID at row {row + 1}, lane {col + 1}.");
                if (!Cards.TryGetValue(id,out var definition) || definition.Ability.Split(", ",StringSplitOptions.RemoveEmptyEntries).Any(a => SigilCoverage(a) is "Unrecognized" or "Unresolved combat behavior")) unknown.Add(id);
                slots[row * Size + col] = new SliderTile(id, locked);
            }
        }
        if (unknown.Count > 0)
            throw new FormatException("Puzzle rejected: mod-added, unknown or not-yet-supported vanilla cards/sigils: " +
                string.Join(", ", unknown.OrderBy(id => id, StringComparer.Ordinal)));
        return new(slots);
    }

    /// <summary>Returns the portable layout with its exact IDs and lock markers.</summary>
    internal string Export() => string.Join("\n", Enumerable.Range(0, Size).Select(row =>
        string.Join(" | ", Enumerable.Range(0, Size).Select(col => At(row,col) is { } tile ? (tile.Locked ? "!" : "") + tile.Id : ""))));

    /// <summary>Checks a single vertical move without modifying board state.</summary>
    /// <param name="row">Origin row.</param>
    /// <param name="col">Origin lane.</param>
    /// <param name="direction">One row up (-1) or down (1).</param>
    /// <returns>True only when an unlocked tile can enter an adjacent empty slot.</returns>
    internal bool CanMove(int row, int col, int direction) =>
        row is >= 0 and < Size && col is >= 0 and < Size && direction is -1 or 1 &&
        row + direction is >= 0 and < Size && At(row,col) is { Locked: false } && At(row+direction,col) is null;

    /// <summary>Applies one legal vertical move; invalid requests leave the arrangement unchanged.</summary>
    /// <param name="row">Origin row.</param>
    /// <param name="col">Origin lane.</param>
    /// <param name="direction">One row up (-1) or down (1).</param>
    /// <returns>Whether the move changed the arrangement.</returns>
    internal bool Move(int row, int col, int direction)
    {
        if (!CanMove(row,col,direction)) return false;
        int from = row * Size + col, to = (row + direction) * Size + col;
        (cells[from],cells[to]) = (cells[to],cells[from]);
        return true;
    }

    /// <summary>Supported movable practice cards, including zero-power utility cards.</summary>
    internal static IReadOnlyList<string> PracticeCards { get; } = Array.AsReadOnly(new[] { "Coyote", "Wolf", "Raven", "Sparrow", "Vulture", "MantisGod", "Automaton", "Adder", "Stoat_Talking", "Bullfrog", "Porcupine", "Mantis", "Cuckoo", "Elk", "Otter", "MudTurtle", "Bloodhound", "RatKing", "Cockroach", "Shieldbot", "Moose", "Skink", "ElkCub", "DireWolf", "Pronghorn", "Beaver", "Hodag", "Wolverine", "SwapBot", "Skeleton", "DireWolfCub", "Bombbot", "Alpha", "Ant", "AntFlying", "AntQueen", "SquidBell", "RingWorm", "Mole", "MoleMan", "Skunk", "LeapBot", "Warren", "Goat", "Cat", "Trap", "Squirrel", "Rabbit", "MoxEmerald", "MoxRuby", "MoxSapphire", "MoxTriple", "ForceMage", "AttackConduit", "NullConduit", "TechMoxTriple", "Boulder", "Dam" });

    /// <summary>Shortest plan length required for every generated planning board.</summary>
    internal const int PlanningMinimumMoves = 10;

    /// <summary>Zero-power reserve decoys used to create planning boards that need several slides.</summary>
    private static readonly string[] PracticeDecoys = { "RingWorm", "Squirrel", "Rabbit", "Goat", "Cat" };

    /// <summary>Low-power offensive cards for multi-stage generated planning boards.</summary>
    private static readonly string[] PracticeAttackers = { "Coyote", "Raven", "Elk", "MudTurtle", "Bloodhound", "RatKing", "Stoat_Talking", "Sparrow", "Bullfrog", "Porcupine", "Skink", "Automaton", "Adder", "Cuckoo", "Shieldbot", "Mantis" };

    /// <summary>Airborne attackers that can bypass a locked blocker when placed in the attack row.</summary>
    private static readonly string[] PracticeAirborneAttackers = { "Raven", "Sparrow", "Cuckoo" };

    /// <summary>Supported enemy defenders used to make generated planning boards require lane choices.</summary>
    private static readonly string[] PracticeDefenders = { "Wolf", "Coyote", "Bullfrog", "Skink", "Porcupine", "MudTurtle", "Stoat_Talking", "Mole", "Shieldbot" };

    /// <summary>Locked blockers without Mighty Leap so Airborne attackers have a fair bypass.</summary>
    private static readonly string[] PracticeBlockers = { "Wolf", "Coyote", "Skink", "Porcupine", "MudTurtle", "Stoat_Talking", "Mole", "Shieldbot" };

    /// <summary>Fallback planning board requiring four three-move swaps to reach the damage goal.</summary>
    private const string PracticeFallback = "|||\n|||\nRingWorm|RingWorm|RingWorm|RingWorm\nCoyote|Stoat_Talking|Automaton|Adder";

    /// <summary>Shortest plan length required for every generated expert planning board.</summary>
    internal const int ExpertPlanningMinimumMoves = 14;

    /// <summary>Ground attackers with two printed power for buried and standard expert lanes.</summary>
    private static readonly string[] ExpertGroundTwoAttackers = { "Coyote", "RatKing", "MudTurtle", "Bloodhound" };

    /// <summary>Ground attackers with one printed power for buried and standard expert lanes.</summary>
    private static readonly string[] ExpertGroundOneAttackers = { "Stoat_Talking", "Automaton", "Adder", "Bullfrog", "Skink", "Porcupine", "Shieldbot" };

    /// <summary>Airborne attackers with one printed power for guarded and airborne expert lanes.</summary>
    private static readonly string[] ExpertAirOneAttackers = { "Sparrow", "Cuckoo" };

    /// <summary>Lane layouts for expert planning boards: buried reserve, ground decoy, airborne decoy and guarded decoy.</summary>
    private static readonly char[][] ExpertLanePatterns =
    {
        new[] { 'B', 'B', 'B', 'B' },
        new[] { 'B', 'B', 'B', 'G' },
        new[] { 'B', 'B', 'B', 'H' },
        new[] { 'B', 'B', 'G', 'G' },
        new[] { 'B', 'B', 'B', 'A' },
        new[] { 'B', 'B', 'G', 'H' }
    };

    /// <summary>Fallback expert board with four buried reserves and a shortest plan of sixteen moves.</summary>
    private const string ExpertFallback = "Coyote|Stoat_Talking|Automaton|Adder\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||";

    /// <summary>Creates a fair, solvable planning board whose shortest solution needs at least ten moves.</summary>
    /// <param name="random">Seedable source for cards, lanes, defenders and blockers.</param>
    /// <returns>An independent cabinet board with a reachable multi-stage solution.</returns>
    internal static InscryptionSliderBoard Practice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            for (int col = 0; col < Size; col++)
            {
                slots[2 * Size + col] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
                slots[3 * Size + col] = new SliderTile(PracticeAttackers[random.Next(PracticeAttackers.Length)]);
            }
            int pattern = random.Next(4);
            if (pattern == 0)
            {
                int bypass = random.Next(Size);
                slots[2 * Size + bypass] = null;
                slots[1 * Size + bypass] = new SliderTile(PracticeBlockers[random.Next(PracticeBlockers.Length)], true);
                slots[3 * Size + bypass] = new SliderTile(PracticeAirborneAttackers[random.Next(PracticeAirborneAttackers.Length)]);
            }
            else if (pattern == 1)
            {
                int airborneOnly = random.Next(Size);
                slots[0 * Size + airborneOnly] = new SliderTile(PracticeBlockers[random.Next(PracticeBlockers.Length)], true);
                slots[1 * Size + airborneOnly] = null;
                slots[3 * Size + airborneOnly] = new SliderTile(PracticeAirborneAttackers[random.Next(PracticeAirborneAttackers.Length)]);
            }
            else if (pattern == 2)
            {
                int bypass = random.Next(Size);
                int guarded = (bypass + 1 + random.Next(Size - 1)) % Size;
                slots[2 * Size + bypass] = null;
                slots[1 * Size + bypass] = new SliderTile(PracticeBlockers[random.Next(PracticeBlockers.Length)], true);
                slots[3 * Size + bypass] = new SliderTile(PracticeAirborneAttackers[random.Next(PracticeAirborneAttackers.Length)]);
                slots[1 * Size + guarded] = new SliderTile(PracticeDefenders[random.Next(PracticeDefenders.Length)]);
                slots[3 * Size + guarded] = new SliderTile(PracticeAirborneAttackers[random.Next(PracticeAirborneAttackers.Length)]);
            }
            else
            {
                int airborneOnly = random.Next(Size);
                int guarded = (airborneOnly + 1 + random.Next(Size - 1)) % Size;
                slots[0 * Size + airborneOnly] = new SliderTile(PracticeBlockers[random.Next(PracticeBlockers.Length)], true);
                slots[1 * Size + airborneOnly] = null;
                slots[3 * Size + airborneOnly] = new SliderTile(PracticeAirborneAttackers[random.Next(PracticeAirborneAttackers.Length)]);
                slots[1 * Size + guarded] = new SliderTile(PracticeDefenders[random.Next(PracticeDefenders.Length)]);
                slots[3 * Size + guarded] = new SliderTile(PracticeAirborneAttackers[random.Next(PracticeAirborneAttackers.Length)]);
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            int[] potential = Enumerable.Range(0, Size).Select(col => candidate.At(3, col) is { } tile ? Cards[tile.Id].Attack : 0).ToArray();
            if (potential.Sum() < Goal) continue;
            if (potential.OrderByDescending(value => value).Take(3).Sum() >= Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < PlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(PracticeFallback);
    }

    /// <summary>Shortest plan length required for every generated master planning board.</summary>
    internal const int MasterPlanningMinimumMoves = 16;

    /// <summary>Fallback master board with four buried reserves and a shortest plan of sixteen moves.</summary>
    private const string MasterFallback = "RatKing|Bullfrog|Skink|Shieldbot\nGoat|Cat|Rabbit|Squirrel\n|||\n|||";

    /// <summary>Creates a fair, solvable master planning board whose shortest solution needs at least sixteen moves.</summary>
    /// <param name="random">Seedable source for attackers and zero-power blockers.</param>
    /// <returns>An independent cabinet board with four buried lanes, a reachable multi-stage solution and all four lanes required.</returns>
    internal static InscryptionSliderBoard MasterPractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            int twoAttackLane = random.Next(Size);
            for (int lane = 0; lane < Size; lane++)
            {
                bool twoAttack = lane == twoAttackLane;
                string attacker = twoAttack
                    ? ExpertGroundTwoAttackers[random.Next(ExpertGroundTwoAttackers.Length)]
                    : ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)];
                string decoy = PracticeDecoys[random.Next(PracticeDecoys.Length)];
                slots[lane] = new SliderTile(attacker);
                slots[Size + lane] = new SliderTile(decoy);
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            int[] potential = slots.OfType<SliderTile>().Select(tile => Cards[tile.Id].Attack)
                .Where(attack => attack > 0).OrderByDescending(attack => attack).ToArray();
            if (potential.Sum() < Goal) continue;
            if (potential.Take(3).Sum() >= Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < MasterPlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(MasterFallback);
    }

    /// <summary>Creates a fair, solvable expert planning board whose shortest solution needs at least fourteen moves.</summary>
    /// <param name="random">Seedable source for lane patterns, cards and decoys.</param>
    /// <returns>An independent cabinet board with a reachable multi-stage solution and all four lanes required.</returns>
    internal static InscryptionSliderBoard ExpertPractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            char[] lanes = ExpertLanePatterns[random.Next(ExpertLanePatterns.Length)].ToArray();
            for (int index = lanes.Length - 1; index > 0; index--)
            {
                int swap = random.Next(index + 1);
                (lanes[index], lanes[swap]) = (lanes[swap], lanes[index]);
            }
            int twoAttackLane = random.Next(Size);
            for (int lane = 0; lane < Size; lane++)
            {
                bool twoAttack = lane == twoAttackLane;
                char laneType = lanes[lane];
                string attacker = (laneType is 'A' or 'H')
                    ? (twoAttack ? "Raven" : ExpertAirOneAttackers[random.Next(ExpertAirOneAttackers.Length)])
                    : (twoAttack ? ExpertGroundTwoAttackers[random.Next(ExpertGroundTwoAttackers.Length)]
                        : ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)]);
                string decoy = PracticeDecoys[random.Next(PracticeDecoys.Length)];
                if (laneType == 'B')
                {
                    slots[lane] = new SliderTile(attacker);
                    slots[Size + lane] = new SliderTile(decoy);
                }
                else if (laneType is 'G' or 'A')
                {
                    slots[2 * Size + lane] = new SliderTile(decoy);
                    slots[3 * Size + lane] = new SliderTile(attacker);
                }
                else
                {
                    slots[Size + lane] = new SliderTile(decoy);
                    slots[2 * Size + lane] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
                    slots[3 * Size + lane] = new SliderTile(attacker);
                }
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            int[] potential = slots.OfType<SliderTile>().Select(tile => Cards[tile.Id].Attack)
                .Where(attack => attack > 0).OrderByDescending(attack => attack).ToArray();
            if (potential.Sum() < Goal) continue;
            if (potential.Take(3).Sum() >= Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < ExpertPlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(ExpertFallback);
    }

    /// <summary>Shortest plan length required for every generated tactician planning board.</summary>
    internal const int TacticianPlanningMinimumMoves = 15;

    /// <summary>Airborne attackers with one printed power for the guarded tactician lane.</summary>
    private static readonly string[] TacticianAirOneAttackers = { "Sparrow", "Cuckoo" };

    /// <summary>Fallback tactician board with three buried lanes and one guarded Airborne lane in fifteen moves.</summary>
    private const string TacticianFallback = "Coyote|Stoat_Talking|Automaton|\nRingWorm|Squirrel|Rabbit|Goat\n|||Cat\n|||Sparrow";

    /// <summary>Creates a fair, solvable tactician planning board whose shortest solution needs at least fifteen moves.</summary>
    /// <param name="random">Seedable source for the guarded lane, attackers and zero-power blockers.</param>
    /// <returns>An independent cabinet board with three buried lanes, one guarded Airborne lane, a reachable multi-stage solution and all four lanes required.</returns>
    internal static InscryptionSliderBoard TacticianPractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            int guardedLane = random.Next(Size);
            int twoAttackLane = random.Next(Size);
            for (int lane = 0; lane < Size; lane++)
            {
                bool guarded = lane == guardedLane;
                bool twoAttack = lane == twoAttackLane;
                string attacker = guarded
                    ? (twoAttack ? "Raven" : TacticianAirOneAttackers[random.Next(TacticianAirOneAttackers.Length)])
                    : (twoAttack ? ExpertGroundTwoAttackers[random.Next(ExpertGroundTwoAttackers.Length)]
                        : ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)]);
                string decoy = PracticeDecoys[random.Next(PracticeDecoys.Length)];
                if (guarded)
                {
                    slots[Size + lane] = new SliderTile(decoy);
                    slots[2 * Size + lane] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
                    slots[3 * Size + lane] = new SliderTile(attacker);
                }
                else
                {
                    slots[lane] = new SliderTile(attacker);
                    slots[Size + lane] = new SliderTile(decoy);
                }
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            int[] potential = slots.OfType<SliderTile>().Select(tile => Cards[tile.Id].Attack)
                .Where(attack => attack > 0).OrderByDescending(attack => attack).ToArray();
            if (potential.Sum() < Goal) continue;
            if (potential.Take(3).Sum() >= Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < TacticianPlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(TacticianFallback);
    }

    /// <summary>Shortest plan length required for every generated conductor planning board.</summary>
    internal const int ConductorPlanningMinimumMoves = 16;

    /// <summary>Fallback conductor board with an edge Leader and three buried one-power allies in sixteen moves.</summary>
    private const string ConductorFallback = "Alpha|Stoat_Talking|Automaton|Adder\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||";

    /// <summary>Creates a fair, solvable conductor planning board whose shortest solution needs at least sixteen moves.</summary>
    /// <param name="random">Seedable source for the Leader edge, one-power attackers and zero-power blockers.</param>
    /// <returns>An independent cabinet board with an edge Leader plus three buried allies, a reachable solution and all four lanes required.</returns>
    internal static InscryptionSliderBoard ConductorPractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            int leaderLane = random.Next(2) == 0 ? 0 : Size - 1;
            int neighborLane = leaderLane == 0 ? 1 : Size - 2;
            for (int lane = 0; lane < Size; lane++)
            {
                slots[lane] = new SliderTile(lane == leaderLane
                    ? "Alpha"
                    : ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)]);
                slots[Size + lane] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            int[] attacks = slots.OfType<SliderTile>().Select(tile => Cards[tile.Id].Attack)
                .Where(attack => attack > 0).OrderByDescending(attack => attack).ToArray();
            int adjacentAttack = Cards[slots[neighborLane]!.Id].Attack;
            int totalPotential = attacks.Sum() + (adjacentAttack > 0 ? 1 : 0);
            if (totalPotential < Goal) continue;
            if (attacks.Take(3).Sum() + 1 >= Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < ConductorPlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(ConductorFallback);
    }

    /// <summary>Shortest plan length required for every generated echo planning board.</summary>
    internal const int EchoPlanningMinimumMoves = 16;

    /// <summary>Fallback echo board with a bifurcated Mantis in an internal lane and four buried lanes in sixteen moves.</summary>
    private const string EchoFallback = "Stoat_Talking|Mantis|Automaton|Adder\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||";

    /// <summary>Creates a fair, solvable echo planning board whose shortest solution needs at least sixteen moves.</summary>
    /// <param name="random">Seedable source for the bifurcated lane, one-power allies and zero-power blockers.</param>
    /// <returns>An independent cabinet board with an internal bifurcated-strike attacker plus three buried allies, a reachable solution and all four lanes required.</returns>
    internal static InscryptionSliderBoard EchoPractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            int echoLane = random.Next(1, Size - 1);
            for (int lane = 0; lane < Size; lane++)
            {
                slots[lane] = new SliderTile(lane == echoLane
                    ? "Mantis"
                    : ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)]);
                slots[Size + lane] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            int[] attacks = slots.OfType<SliderTile>().Select(tile => Cards[tile.Id].Attack)
                .Where(attack => attack > 0).OrderByDescending(attack => attack).ToArray();
            if (attacks.Sum() + 1 < Goal) continue;
            if (attacks.Take(3).Sum() + 1 >= Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < EchoPlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(EchoFallback);
    }

    /// <summary>Shortest plan length required for every generated relay planning board.</summary>
    internal const int RelayPlanningMinimumMoves = 16;

    /// <summary>Fallback relay board with a bifurcated Mantis, three-power total from two allies, and an edge Bell in sixteen moves.</summary>
    private const string RelayFallback = "Stoat_Talking|Mantis|Automaton|SquidBell\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||";

    /// <summary>Creates a fair, solvable relay planning board whose shortest solution needs at least sixteen moves.</summary>
    /// <param name="random">Seedable source for the internal Mantis lane, allies, Bell edge and zero-power blockers.</param>
    /// <returns>An independent cabinet board with an internal bifurcated-strike Mantis, an edge Bell and two buried allies, a reachable solution and all four lanes required.</returns>
    internal static InscryptionSliderBoard RelayPractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            int mantisLane = random.Next(1, Size - 1);
            for (int lane = 0; lane < Size; lane++)
            {
                string card = lane == mantisLane
                    ? "Mantis"
                    : lane == Size - 1
                        ? "SquidBell"
                        : ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)];
                slots[lane] = new SliderTile(card);
                slots[Size + lane] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            var probe = candidate.Copy();
            for (int lane = 0; lane < Size; lane++)
            {
                probe.Move(1, lane, 1);
                probe.Move(0, lane, 1);
                probe.Move(2, lane, 1);
                probe.Move(1, lane, 1);
            }
            if (probe.Evaluate().Damage != Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < RelayPlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(RelayFallback);
    }

    /// <summary>Shortest plan length required for every generated trident planning board.</summary>
    internal const int TridentPlanningMinimumMoves = 16;

    /// <summary>Fallback trident board with an edge MantisGod and three buried allies in sixteen moves.</summary>
    private const string TridentFallback = "Stoat_Talking|Automaton|Adder|MantisGod\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||";

    /// <summary>Creates a fair, solvable trident planning board whose shortest solution needs at least sixteen moves.</summary>
    /// <param name="random">Seedable source for the edge MantisGod lane, allies and zero-power blockers.</param>
    /// <returns>An independent cabinet board with an edge Trifurcated Strike MantisGod plus three buried allies, a reachable solution and all four lanes required.</returns>
    internal static InscryptionSliderBoard TridentPractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            int tridentLane = random.Next(2) == 0 ? 0 : Size - 1;
            for (int lane = 0; lane < Size; lane++)
            {
                slots[lane] = new SliderTile(lane == tridentLane
                    ? "MantisGod"
                    : ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)]);
                slots[Size + lane] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            var probe = candidate.Copy();
            for (int lane = 0; lane < Size; lane++)
            {
                probe.Move(1, lane, 1);
                probe.Move(0, lane, 1);
                probe.Move(2, lane, 1);
                probe.Move(1, lane, 1);
            }
            if (probe.Evaluate().Damage != Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < TridentPlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(TridentFallback);
    }

    /// <summary>Shortest plan length required for every generated circuit planning board.</summary>
    internal const int CircuitPlanningMinimumMoves = 16;

    /// <summary>Fallback circuit board with two conduits powering an internal Bell and a buried ally in sixteen moves.</summary>
    private const string CircuitFallback = "NullConduit|SquidBell|AttackConduit|Stoat_Talking\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||";

    /// <summary>Creates a fair, solvable circuit planning board whose shortest solution needs at least sixteen moves.</summary>
    /// <param name="random">Seedable source for the circuit pattern, conduit roles, one-power ally and zero-power blockers.</param>
    /// <returns>An independent cabinet board requiring all four buried cards to reach the attack row so two conduits can power an internal Bell and supply the fifth damage, with every lane required.</returns>
    internal static InscryptionSliderBoard CircuitPractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            string ally = ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)];
            string firstConduit = random.Next(2) == 0 ? "AttackConduit" : "NullConduit";
            string secondConduit = firstConduit == "AttackConduit" ? "NullConduit" : "AttackConduit";
            string[] cards;
            int pattern = random.Next(3);
            if (pattern == 0)
                cards = new[] { firstConduit, "SquidBell", secondConduit, ally };
            else if (pattern == 1)
                cards = new[] { firstConduit, ally, "SquidBell", secondConduit };
            else
                cards = new[] { "AttackConduit", "SquidBell", "NullConduit", "NullConduit" };
            for (int lane = 0; lane < Size; lane++)
            {
                slots[lane] = new SliderTile(cards[lane]);
                slots[Size + lane] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            var probe = candidate.Copy();
            for (int lane = 0; lane < Size; lane++)
            {
                probe.Move(1, lane, 1);
                probe.Move(0, lane, 1);
                probe.Move(2, lane, 1);
                probe.Move(1, lane, 1);
            }
            if (probe.Evaluate().Damage != Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < CircuitPlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(CircuitFallback);
    }

    /// <summary>Shortest plan length required for every generated chime planning board.</summary>
    internal const int ChimePlanningMinimumMoves = 16;

    /// <summary>Fallback chime board with two one-power allies and two Bells in sixteen moves.</summary>
    private const string ChimeFallback = "Stoat_Talking|Automaton|SquidBell|SquidBell\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||";

    /// <summary>Creates a fair, solvable chime planning board whose shortest solution needs at least sixteen moves.</summary>
    /// <param name="random">Seedable source for the two one-power allies and zero-power blockers.</param>
    /// <returns>An independent cabinet board with four buried lanes, a Bell in lane 3 worth two and a Bell in lane 4 worth one, all four lanes required and a reachable sixteen-move solution.</returns>
    internal static InscryptionSliderBoard ChimePractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            for (int lane = 0; lane < Size; lane++)
            {
                string card = lane >= 2
                    ? "SquidBell"
                    : ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)];
                slots[lane] = new SliderTile(card);
                slots[Size + lane] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            var probe = candidate.Copy();
            for (int lane = 0; lane < Size; lane++)
            {
                probe.Move(1, lane, 1);
                probe.Move(0, lane, 1);
                probe.Move(2, lane, 1);
                probe.Move(1, lane, 1);
            }
            if (probe.Evaluate().Damage != Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < ChimePlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(ChimeFallback);
    }

    /// <summary>Shortest plan length required for every generated wing planning board.</summary>
    internal const int WingPlanningMinimumMoves = 16;

    /// <summary>Fallback wing board with edge Bifurcated and Trifurcated strikers plus two buried middle allies in sixteen moves.</summary>
    private const string WingFallback = "Mantis|Stoat_Talking|Automaton|MantisGod\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||";

    /// <summary>Creates a fair, solvable wing planning board whose shortest solution needs at least sixteen moves.</summary>
    /// <param name="random">Seedable source for the edge-striker order, two middle one-power allies and zero-power blockers.</param>
    /// <returns>An independent cabinet board with four buried lanes, one edge Bifurcated Mantis, the opposite edge Trifurcated Strike MantisGod and two middle one-power allies, with every card required for exactly five damage and a reachable sixteen-move solution.</returns>
    internal static InscryptionSliderBoard WingPractice(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        for (int attempt = 0; attempt < 192; attempt++)
        {
            var slots = new SliderTile?[16];
            bool godLeft = random.Next(2) == 0;
            string[] cards = new string[Size];
            cards[0] = godLeft ? "MantisGod" : "Mantis";
            cards[Size - 1] = godLeft ? "Mantis" : "MantisGod";
            cards[1] = ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)];
            cards[2] = ExpertGroundOneAttackers[random.Next(ExpertGroundOneAttackers.Length)];
            for (int lane = 0; lane < Size; lane++)
            {
                slots[lane] = new SliderTile(cards[lane]);
                slots[Size + lane] = new SliderTile(PracticeDecoys[random.Next(PracticeDecoys.Length)]);
            }
            var candidate = new InscryptionSliderBoard(slots);
            if (candidate.Evaluate().Damage >= Goal) continue;
            var probe = candidate.Copy();
            for (int lane = 0; lane < Size; lane++)
            {
                probe.Move(1, lane, 1);
                probe.Move(0, lane, 1);
                probe.Move(2, lane, 1);
                probe.Move(1, lane, 1);
            }
            if (probe.Evaluate().Damage != Goal) continue;
            if (candidate.FindSolution(out int minimumMoves) is null || minimumMoves < WingPlanningMinimumMoves) continue;
            return candidate;
        }
        return Parse(WingFallback);
    }

    private sealed class CombatCard(SliderCard info)
    {
        internal SliderCard Info { get; } = info;
        internal int Health { get; set; } = info.Health;
        internal bool TailUsed { get; set; }
        internal bool ShieldUsed { get; set; }
        internal int Attack { get; set; } = info.Attack;
        internal bool Has(string ability) => Info.Ability.Split(", ", StringSplitOptions.RemoveEmptyEntries).Contains(ability, StringComparer.Ordinal);
    }

    /// <summary>Evaluates the supported drawer rules without modifying the arrangement.</summary>
    /// <returns>Direct damage and an ordered local combat trace.</returns>
    internal (int Damage, string[] Trace) Evaluate()
    {
        var player = Enumerable.Range(0,Size).Select(c => At(2,c) is { } t ? new CombatCard(Cards[t.Id]) : null).ToArray();
        var enemy = Enumerable.Range(0,Size).Select(c => At(1,c) is { } t ? new CombatCard(Cards[t.Id]) : null).ToArray();
        int damage = 0;
        var trace = new List<string>();
        bool IsConduit(CombatCard? card) => card is not null && new[] { "Attack Conduit", "Null Conduit", "Energy Conduit", "Spawn Conduit", "Healing Conduit", "Gem Spawn Conduit" }.Any(card.Has);

        void ResolveDependencies(CombatCard?[] side)
        {
            if (side.Any(card => card is not null && new[] { "Great Mox", "Green Mox", "Orange Mox", "Blue Mox" }.Any(card.Has))) return;
            for (int lane = 0; lane < Size; lane++)
                if (side[lane]?.Has("Gem Dependant") == true)
                {
                    side[lane] = null;
                    trace.Add($"Lane {lane+1}: gem-dependent creature perishes without Mox.");
                }
        }

        void DealDamage(CombatCard?[] side, CombatCard?[] opposing, int lane, int power, bool lethal = false)
        {
            if (lane < 0 || lane >= Size || side[lane] is not { } card) return;
            if (power > 0 && !card.ShieldUsed && (card.Has("Armored") || card.Has("Nano Armor")))
            {
                card.ShieldUsed = true;
                trace.Add($"Lane {lane+1}: armor prevents damage.");
                return;
            }
            if (power > 0 && card.Has("Made of Stone")) lethal = false;
            card.Health = lethal ? 0 : card.Health - power;
            if (card.Health > 0 && power > 0 && card.Has("Swapper")) (card.Attack, card.Health) = (card.Health, card.Attack);
            if (card.Health > 0) return;
            side[lane] = null;
            if (card.Has("Detonator"))
            {
                trace.Add($"Lane {lane+1}: Detonator damages neighboring and opposing creatures.");
                DealDamage(side, opposing, lane-1, 10);
                DealDamage(side, opposing, lane+1, 10);
                DealDamage(opposing, side, lane, 10);
            }
            if (card.Has("Steel Trap") && opposing[lane] is not null)
                DealDamage(opposing,side,lane,0,true);
            if (card.Has("Ruby Heart")) side[lane] = new CombatCard(new SliderCard(0,1,"Orange Mox"));
            ResolveDependencies(side);
        }

        bool Powered(CombatCard?[] side,int lane)
        {
            int[] endpoints = Enumerable.Range(0,Size).Where(i => IsConduit(side[i])).ToArray();
            return endpoints.Length >= 2 && lane > endpoints[0] && lane < endpoints[^1];
        }

        int Power(CombatCard?[] side, int lane, CombatCard attacker)
        {
            int value = attacker.Has("Ants") ? side.Count(card => card?.Has("Ants") == true) : attacker.Has("Bell") ? Size-lane : attacker.Has("Mirror") ? (enemy[lane]?.Has("Mirror")==true ? 0 : enemy[lane]?.Attack ?? 0) : attacker.Attack;
            if (enemy[lane]?.Has("Stinky") == true && !attacker.Has("Made of Stone")) value--;
            if (enemy[lane]?.Has("Annoying") == true) value++;
            if (attacker.Has("Buff When Powered") && Powered(side,lane)) value += 2;
            if (new[] { "Great Mox", "Green Mox", "Orange Mox", "Blue Mox" }.Any(attacker.Has)) value += side.Count(card => card?.Has("Gem Animator") == true);
            if (lane > 0 && side[lane-1]?.Has("Leader") == true) value++;
            if (lane < Size-1 && side[lane+1]?.Has("Leader") == true) value++;
            int[] conduits = Enumerable.Range(0, Size).Where(i => IsConduit(side[i])).ToArray();
            if (conduits.Length >= 2 && lane > conduits[0] && lane < conduits[^1])
                value += conduits.Count(i => i != lane && side[i]?.Has("Attack Conduit") == true);
            return value;
        }

        ResolveDependencies(player);
        ResolveDependencies(enemy);
        for (int lane = 0; lane < Size; lane++)
        {
            if (player[lane] is not { } attacker) continue;
            int[] targets = attacker.Has("Trifurcated Strike") || (attacker.Has("Trifurcated When Powered") && Powered(player,lane)) ? [lane-1,lane,lane+1] : attacker.Has("Bifurcated Strike") ? [lane-1,lane+1] : attacker.Has("Double Strike") ? [lane,lane] : [lane];
            bool attacked = false;
            foreach (int target in targets)
            {
                if (target < 0 || target >= Size || player[lane] is null) continue;
                int power = Power(player,lane,attacker);
                if (power <= 0) continue;
                if (enemy[target]?.Has("Repulsive") == true)
                {
                    trace.Add($"Lane {lane+1} → {target+1}: attack prevented by Repulsive.");
                    continue;
                }
                attacked = true;
                if (enemy[target] is null)
                {
                    int burrower = Array.FindIndex(enemy, card => card?.Has("Burrower") == true && (!attacker.Has("Airborne") || card.Has("Mighty Leap")));
                    if (burrower >= 0)
                    {
                        enemy[target] = enemy[burrower]; enemy[burrower] = null;
                        trace.Add($"Lane {target+1}: burrower intercepts from lane {burrower+1}.");
                    }
                }
                if (enemy[target] is { } defender && !defender.Has("Waterborne") && (!attacker.Has("Airborne") || defender.Has("Mighty Leap")))
                {
                    if (defender.Has("Loose Tail") && !defender.TailUsed)
                    {
                        int escape = target+1 < Size && enemy[target+1] is null ? target+1 :
                            target > 0 && enemy[target-1] is null ? target-1 : -1;
                        if (escape >= 0)
                        {
                            defender.TailUsed = true;
                            enemy[escape] = defender;
                            enemy[target] = defender = new CombatCard(new SliderCard(0,2));
                            trace.Add($"Lane {target+1}: loose tail moves the defender to lane {escape+1}.");
                        }
                    }
                    trace.Add($"Lane {lane+1} → {target+1}: {power} blocked damage.");
                    bool quills = defender.Has("Sharp Quills");
                    DealDamage(enemy,player,target,power,attacker.Has("Touch of Death"));
                    if (enemy[target] is null && attacker.Has("Blood Lust")) attacker.Attack++;
                    if (attacker.Has("Blood Guzzler")) attacker.Health += power;
                    if (quills) DealDamage(player,enemy,lane,1);
                }
                else
                {
                    damage += power;
                    trace.Add($"Lane {lane+1} → {target+1}: {power} direct damage.");
                }
            }
            if (attacked && attacker.Has("Brittle") && ReferenceEquals(player[lane],attacker))
                DealDamage(player,enemy,lane,0,true);
        }
        return (damage,trace.ToArray());
    }

    /// <summary>Searches reachable arrangements, with a finite lane-order-preserving state space.</summary>
    /// <returns>An independently movable solved arrangement, or null when unreachable.</returns>
    internal InscryptionSliderBoard? FindSolution() => FindSolution(out _);

    /// <summary>Searches reachable arrangements and reports the shortest plan length.</summary>
    /// <param name="moves">Number of legal moves in the shortest solution, or -1 when unreachable.</param>
    /// <returns>An independently movable solved arrangement, or null when unreachable.</returns>
    internal InscryptionSliderBoard? FindSolution(out int moves)
    {
        var queue = new Queue<(InscryptionSliderBoard Board, int Moves)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        queue.Enqueue((Copy(), 0)); seen.Add(Export());
        while (queue.TryDequeue(out var entry))
        {
            var board = entry.Board;
            if (board.Evaluate().Damage >= Goal)
            {
                moves = entry.Moves;
                return board;
            }
            for (int row = 0; row < Size; row++)
            for (int col = 0; col < Size; col++)
            foreach (int direction in new[] { -1, 1 })
            {
                if (!board.CanMove(row, col, direction)) continue;
                var next = board.Copy();
                next.Move(row, col, direction);
                if (seen.Add(next.Export())) queue.Enqueue((next, entry.Moves + 1));
            }
        }
        moves = -1;
        return null;
    }

    /// <summary>Loads only a local data file, with exact card-ID validation and a reachable solution.</summary>
    /// <param name="path">Explicitly selected local puzzle definition path.</param>
    /// <returns>Validated board with a reachable local solution.</returns>
    internal static InscryptionSliderBoard LoadFile(string path)
    {
        if (!IsLoadablePath(path)) throw new FormatException("Choose a .pdef puzzle (not an _example.pdef template).");
        var file = new FileInfo(path);
        if (file.Length > 65536) throw new FormatException("Puzzle file exceeds 64 KiB.");
        var board = Parse(File.ReadAllText(file.FullName));
        if (board.FindSolution() is null) throw new FormatException("No reachable solution under the supported local rules.");
        return board;
    }

    /// <summary>Checks the expected puzzle extension and excludes example templates.</summary>
    /// <param name="path">Candidate path; no filesystem operation is performed.</param>
    /// <returns>Whether the name is eligible for explicit import.</returns>
    internal static bool IsLoadablePath(string path) => path.EndsWith(".pdef",StringComparison.OrdinalIgnoreCase) &&
        !path.EndsWith("_example.pdef",StringComparison.OrdinalIgnoreCase);
}
