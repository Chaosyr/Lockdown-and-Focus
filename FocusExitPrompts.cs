namespace Lockdown_and_Focus;

/// <summary>
/// Selects reflective, task-specific exit statements without repeating the last template.
/// </summary>
/// <remarks>Selection occurs only when opening an ordinary confirmation. The emergency statement remains predictable.</remarks>
internal sealed class FocusExitPrompts
{
    /// <summary>Original-style wording and reflective alternatives with quoted task titles; none are verified claims of completion.</summary>
    private static readonly string[] Templates =
    {
        "I, {0}, confirm that I have completed my task \"{1}\", as well as I am able, and confirm that I am ready to {2}.",
        "I have considered my goal for my task \"{1}\", and I deliberately choose to {2}.",
        "I know what I set out to accomplish with my task \"{1}\". I have considered my next step and choose to {2}.",
        "I have checked whether I need more time for my task \"{1}\", and I am ready to {2}.",
        "I can return to my task \"{1}\" later if I need to. Right now, I choose to {2}.",
        "I have considered doing one more useful step toward my task \"{1}\". I now choose to {2}.",
        "I remember why I started my task \"{1}\". Having considered that purpose, I choose to {2}.",
        "I have considered whether a short break would help me continue my task \"{1}\", and I choose to {2}.",
        "I am making a conscious decision about my task \"{1}\", rather than leaving on autopilot. I choose to {2}.",
        "I have considered the progress I made on my task \"{1}\", and I am ready to {2}.",
        "I have checked what remains to be done for my task \"{1}\". I choose to {2}.",
        "I can decide what is realistic for my task \"{1}\". After reflecting on that, I choose to {2}.",
        "I have given myself a moment to consider continuing my task \"{1}\", and I choose to {2}.",
        "I know that leaving my task \"{1}\" is a decision I can make deliberately. I am ready to {2}.",
        "I have considered my available time and energy for my task \"{1}\", and I choose to {2}.",
        "I have considered the smallest remaining step for my task \"{1}\". I choose to {2}.",
        "I have considered what I want to remember about my task \"{1}\" when I return. I choose to {2}.",
        "I have considered whether I am satisfied with today's progress on my task \"{1}\". I choose to {2}.",
        "I have considered whether this is a useful stopping point for my task \"{1}\". I am ready to {2}.",
        "I remember the intention I set for my task \"{1}\", and I choose to {2} after considering it.",
        "I have considered how to resume my task \"{1}\" later. I choose to {2}.",
        "I have considered whether I would benefit from finishing the current step of my task \"{1}\". I choose to {2}.",
        "I have considered whether my next action belongs to my task \"{1}\" or to another priority. I choose to {2}.",
        "I can acknowledge unfinished work on my task \"{1}\" without judgment. I choose to {2}.",
        "I have considered what would make my next session working on my task \"{1}\" easier. I choose to {2}.",
        "I have considered my reasons for leaving my task \"{1}\", and I am ready to {2}.",
        "I have considered what I have learned or achieved during my task \"{1}\". I choose to {2}.",
        "I have considered whether I need to rest or continue with my task \"{1}\". I choose to {2}.",
        "I have considered the goal I chose for my task \"{1}\", and I choose to {2} intentionally.",
        "I have considered whether I want to record my progress on my task \"{1}\" before I {2}. I am ready.",
        "I, {0}, have considered my intention for my task \"{1}\" and choose to {2}.",
        "I, {0}, am making an intentional choice about my task \"{1}\". I am ready to {2}.",
        "I have considered whether two more minutes on my task \"{1}\" would make returning easier. I choose to {2}.",
        "I have considered whether making my task \"{1}\" smaller would help. I choose to {2}.",
        "I have considered whether a brief rest would serve my task \"{1}\" better than stopping. I choose to {2}.",
        "I have considered what my future self would find useful when returning to my task \"{1}\". I choose to {2}.",
        "I can leave my task \"{1}\" unfinished and still recognize the progress I made. I choose to {2}.",
        "I have considered whether the current difficulty changes my plan for my task \"{1}\". I choose to {2}.",
        "I have considered whether I can finish just the current part of my task \"{1}\". I choose to {2}.",
        "I have considered what I would do next if I continued my task \"{1}\". I choose to {2}.",
        "I can choose a realistic stopping point for my task \"{1}\" rather than an automatic one. I choose to {2}.",
        "I have considered whether changing my approach to my task \"{1}\" would help. I choose to {2}.",
        "I have considered whether leaving my task \"{1}\" now fits my current priorities. I choose to {2}.",
        "I can decide that my task \"{1}\" has received enough time today. I choose to {2}.",
        "I have considered what one last useful action on my task \"{1}\" could be. I choose to {2}.",
        "I have considered both continuing and stopping my task \"{1}\". I deliberately choose to {2}.",
        "I have considered whether changing pace would help me with my task \"{1}\". I choose to {2}.",
        "I have considered a practical place to resume my task \"{1}\". I choose to {2}.",
    };

    /// <summary>Shuffled indices remaining in the current cycle.</summary>
    private readonly Queue<int> remaining = new();
    /// <summary>Most recently selected template index.</summary>
    private int previous = -1;

    /// <summary>Number of available ordinary exit templates.</summary>
    internal static int Count => Templates.Length;

    /// <summary>Offers context-sensitive reflection without treating recorded progress as verified activity.</summary>
    internal static string Reflection(FocusProgress progress, FocusCompanion companion, bool onBreak)
    {
        if (onBreak)
            return "You're already taking a break. Would continuing that break be useful, or is now the right stopping point?";
        if (progress.IsComplete && companion.NextStepIndex < 0)
            return "Your recorded goal is reached. Is this a natural stopping point, or is there something else you want to do?";
        if (companion.Steps.Length > 0 && companion.NextStepIndex < 0 && progress.Target == 0)
            return "Your recorded checklist is complete. You can finish here, or choose another useful action.";
        if (progress.Target > 0 && progress.Remaining == 1)
            return "Your recorded goal has one unit remaining. Would a smaller final step help, or would stopping be more useful?";
        if (!string.IsNullOrWhiteSpace(progress.NextAction) || companion.NextStepIndex >= 0)
            return "You don't have to finish everything right now. Would two minutes on the next action make a difference, or is this a good stopping point?";
        return "What would be more useful right now: one small action, a voluntary break, or leaving intentionally?";
    }

    /// <summary>Chooses a fresh statement, retaining the existing action and task identity.</summary>
    /// <param name="name">Display name.</param>
    /// <param name="task">Task name.</param>
    /// <param name="action">Exit or end-session action.</param>
    /// <returns>One fixed statement for the lifetime of the prompt.</returns>
    internal string Next(string name, string task, string action)
    {
        if (remaining.Count == 0)
        {
            int[] order = Enumerable.Range(0, Templates.Length).ToArray();
            Random.Shared.Shuffle(order.AsSpan());
            if (order[0] == previous)
                (order[0], order[1]) = (order[1], order[0]);
            foreach (int candidate in order)
                remaining.Enqueue(candidate);
        }
        int index = remaining.Dequeue();
        previous = index;
        return string.Format(Templates[index], name, task, action);
    }
}

/// <summary>An optional brain teaser with numeric, written or choice-based answers.</summary>
internal sealed record FocusExitPuzzleSpec(string Question, string Answer, string Hint, string Explanation)
{
    /// <summary>Preserves integer matching for the original arithmetic puzzles.</summary>
    internal FocusExitPuzzleSpec(string question, int answer, string hint, string explanation)
        : this(question, answer.ToString(System.Globalization.CultureInfo.InvariantCulture), hint, explanation)
    {
        IsNumeric = true;
    }

    /// <summary>Whether the answer is an integer rather than a word or selection.</summary>
    internal bool IsNumeric { get; init; }

    /// <summary>Shuffled choices; empty for typed puzzles.</summary>
    internal IReadOnlyList<string> Choices { get; init; } = Array.Empty<string>();

    /// <summary>Explicitly accepted equivalent written answers.</summary>
    internal IReadOnlyList<string> Alternatives { get; init; } = Array.Empty<string>();

    /// <summary>Whether the puzzle uses a selection control rather than text input.</summary>
    internal bool IsChoice => Choices.Count > 0;

    /// <summary>Human-readable family label, independent of the submitted answer.</summary>
    internal string Category { get; init; } = "Number puzzle";

    /// <summary>Stable puzzle families, in generator order.</summary>
    internal static IReadOnlyList<string> Families { get; } = Array.AsReadOnly(new[]
    {
        "Growing differences", "Algebra", "Sum and difference", "Token grouping", "Percentages",
        "Geometric sequence", "Alternating pattern", "Clock arithmetic", "Binary decoding", "Digit reasoning",
        "Grid navigation", "Set overlap", "Ordering logic", "Remainders", "Counting possibilities",
        "Anagrams", "Reverse words", "Caesar ciphers", "Acrostics", "Hidden words", "Symbol patterns", "Riddles", "Synonyms", "Antonyms", "Word analogies", "Odd one out", "Compound words", "Word ladders", "Spelling", "Deductive ordering", "Logical conclusions", "Truth and lies", "Spatial orientation", "Reading comprehension", "Semantic connections", "Atbash cipher", "Mirror directions", "Rail fence cipher", "Missing grid tile", "Morse decoding", "Object assignment", "Vowel substitution", "Grid route tracing", "Interrupted word", "Category elimination", "Word definitions", "Coordinate reflection", "Prefix meaning", "Tile parity pattern"
    });

    /// <summary>Original family count before the recurring two-family tax.</summary>
    internal const int TaxBaseline = 35;

    /// <summary>Recorded batch boundaries after the owner introduced the additive balance tax.</summary>
    internal static IReadOnlyList<int> BalanceTaxBatchEnds { get; } = Array.AsReadOnly(new[] { 49 });

    /// <summary>Checks base and balance tax sizes at each recorded batch boundary.</summary>
    internal static bool BalanceTaxPaid()
    {
        int start = 45;
        foreach (int end in BalanceTaxBatchEnds)
        {
            if (end > Families.Count || end <= start) return false;
            var before = FamilyGroups.Take(start).GroupBy(group => group).Select(group => group.Count()).ToArray();
            int minimum = before.Max() == before.Min() ? 2 : 4;
            if (end - start < minimum || (end - start) % 2 != 0) return false;
            start = end;
        }
        return start == Families.Count;
    }

    /// <summary>Broad category membership in stable family order. New categories may be introduced.</summary>
    internal static IReadOnlyList<string> FamilyGroups { get; } = Array.AsReadOnly(new[]
    {
        "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical",
        "Wordplay", "Wordplay", "Ciphers", "Wordplay", "Wordplay", "Patterns & spatial", "Wordplay", "Vocabulary", "Vocabulary", "Vocabulary", "Vocabulary", "Wordplay", "Wordplay",
        "Vocabulary", "Deduction & comprehension", "Deduction & comprehension", "Deduction & comprehension", "Patterns & spatial", "Deduction & comprehension", "Wordplay", "Ciphers", "Patterns & spatial", "Ciphers", "Patterns & spatial", "Ciphers", "Deduction & comprehension", "Ciphers", "Patterns & spatial", "Ciphers", "Deduction & comprehension", "Vocabulary", "Patterns & spatial", "Vocabulary", "Patterns & spatial"
    });

    /// <summary>Broad category, independent of the existing family label.</summary>
    internal string Group { get; init; } = "";

    /// <summary>Category catalogue derived from family membership rather than fixed selection weights.</summary>
    internal static IReadOnlyList<IGrouping<string, int>> Groups { get; } =
        Array.AsReadOnly(Enumerable.Range(0, FamilyGroups.Count).GroupBy(index => FamilyGroups[index], StringComparer.Ordinal).ToArray());

    /// <summary>Selects a broad category uniformly, then a family uniformly within it.</summary>
    internal static FocusExitPuzzleSpec Generate(Random random)
    {
        var group = Groups[random.Next(Groups.Count)];
        return Generate(random, group.ElementAt(random.Next(group.Count())));
    }

    /// <summary>Checks each tax addition against the least represented existing category.
    /// New categories are eligible on first introduction; reclassification requires a documented baseline.</summary>
    internal static bool TaxIsBalanced()
    {
        if (FamilyGroups.Count != Families.Count || Families.Count < TaxBaseline || (Families.Count - TaxBaseline) % 2 != 0)
            return false;
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int index = 0; index < FamilyGroups.Count; index++)
        {
            string group = FamilyGroups[index];
            if (string.IsNullOrWhiteSpace(group)) return false;
            int count = counts.GetValueOrDefault(group);
            if (index >= TaxBaseline && counts.ContainsKey(group) && count != counts.Values.Min())
                return false;
            counts[group] = count + 1;
        }
        return true;
    }

    /// <summary>Generates a specified family for deterministic family-by-family regression tests.</summary>
    /// <param name="random">Random source for puzzle parameters.</param>
    /// <param name="family">Index into the stable family catalogue.</param>
    /// <returns>A generated question with a typed or selectable answer and explanation.</returns>
    internal static FocusExitPuzzleSpec Generate(Random random, int family)
    {
        if (family < 0 || family >= Families.Count)
            throw new ArgumentOutOfRangeException(nameof(family));
        return GenerateCore(random, family) with { Category = Families[family], Group = FamilyGroups[family] };
    }

    /// <summary>Constructs a question and its answer from the same parameters.</summary>
    private static FocusExitPuzzleSpec GenerateCore(Random random, int family)
    {
        if (family >= 15)
            return GenerateNonNumeric(random, family);
        int a = random.Next(6, 51), b = random.Next(3, 21), c = random.Next(2, 13);
        switch (family)
        {
            case 0:
                int[] terms = Enumerable.Range(0, 6).Select(n => a + n * b + c * n * (n - 1) / 2).ToArray();
                return new("Complete the sequence: " + string.Join(", ", terms.Take(5)) + ", ?",
                    terms[5], "Look at the differences between consecutive terms.",
                    $"The differences increase by {c}. The next difference is {b + 4 * c}.");
            case 1:
                int right = b * (a + c) - c;
                return new($"Find x: {b} × (x + {c}) − {c} = {right}.", a,
                    "Undo subtraction, then division, then addition.",
                    $"Add {c}, divide by {b}, then subtract {c}.");
            case 2:
                int larger = a + b + c, smaller = a;
                return new($"Two positive integers add to {larger + smaller}. Their difference is {larger - smaller}. What is the larger integer?",
                    larger, "Combine the sum and the difference.",
                    $"({larger + smaller} + {larger - smaller}) ÷ 2 = {larger}.");
            case 3:
                int total = a * b + c;
                return new($"A box contains {total} tokens. Remove {c}, divide the rest into {b} equal groups, then add {b} tokens to each group. How many tokens are in one group?",
                    a + b, "Calculate one group before adding the extra tokens.",
                    $"({total} − {c}) ÷ {b} + {b} = {a + b}.");
            case 4:
                int units = a * 10;
                int percent = (b % 8 + 1) * 10;
                int discounted = units * (100 - percent) / 100;
                return new($"A value starts at {units}. Reduce it by {percent}%, then add {c}. What is the result?",
                    discounted + c, "First calculate the percentage reduction.",
                    $"{units} × {(100 - percent) / 10}/10 + {c} = {discounted + c}.");
            case 5:
                int ratio = c % 3 + 2;
                int[] geometric = Enumerable.Range(0, 5).Select(index => a * (int)Math.Pow(ratio, index)).ToArray();
                return new("Complete the sequence: " + string.Join(", ", geometric.Take(4)) + ", ?",
                    geometric[4], "Each term is multiplied by the same integer.", $"Multiply {geometric[3]} by {ratio}.");
            case 6:
                int[] alternating = { a, a + b, a + b - c, a + 2 * b - c, a + 2 * b - 2 * c };
                return new("Complete the alternating sequence: " + string.Join(", ", alternating) + ", ?",
                    alternating[4] + b, "The operations alternate between addition and subtraction.", $"Alternate adding {b} and subtracting {c}; the next operation is +{b}.");
            case 7:
                int hour = a % 12 + 1;
                int elapsed = b + c;
                int clockAnswer = (hour - 1 + elapsed) % 12 + 1;
                return new($"A 12-hour clock shows {hour}:00. What hour will it show {elapsed} hours later? Use 1–12.",
                    clockAnswer, "Wrap from 12 back to 1.", $"Advance {elapsed} hours around a 12-hour clock to {clockAnswer}:00.");
            case 8:
                int number = a + b * c;
                return new($"Convert binary {Convert.ToString(number, 2)} into decimal.",
                    number, "Binary places are powers of two, starting with 1 on the right.", $"Add the powers of two represented by the 1 digits to get {number}.");
            case 9:
                int digits = (a % 9 + 1) * 100 + (b % 10) * 10 + c % 10;
                int digitSum = digits / 100 + digits / 10 % 10 + digits % 10;
                return new($"Add all three digits of {digits}. What is their sum?",
                    digitSum, "Separate the hundreds, tens and ones.", $"{digits / 100} + {digits / 10 % 10} + {digits % 10} = {digitSum}.");
            case 10:
                int east = a + b, north = c + b;
                return new($"On a square grid, walk {east} blocks east, {north} north, then {b} west. How many blocks are needed to return to the start by the shortest grid route?",
                    a + north, "Only horizontal and vertical moves are allowed. Add the remaining distances.", $"{east} − {b} = {a} blocks east of the start, plus {north} blocks north.");
            case 11:
                int groupA = a + c, groupB = b + c;
                return new($"A club has {groupA} readers and {groupB} writers. Exactly {c} are both. How many distinct members are readers or writers?",
                    a + b + c, "Members in both groups must not be counted twice.", $"{groupA} + {groupB} − {c} = {a + b + c}.");
            case 12:
                int before = a, after = b, rank = before + 1;
                return new($"In a queue, Mira has {before} people ahead of her and {after} behind her. What is her position counting from the front, starting at 1?",
                    rank, "Count the people ahead, then include Mira.", $"{before} people ahead plus Mira gives position {rank}.");
            case 13:
                int divisor = b + c, remainder = a % divisor, dividend = divisor * c + remainder;
                return new($"What is the remainder when {dividend} is divided by {divisor}?",
                    remainder, "Subtract the largest multiple of the divisor not exceeding the dividend.", $"{dividend} = {divisor} × {c} + {remainder}.");
            case 14:
                int shirts = c, trousers = b;
                return new($"A wardrobe contains {shirts} distinct shirts and {trousers} distinct pairs of trousers. How many different outfits use exactly one of each?",
                    shirts * trousers, "Every shirt can be paired with every pair of trousers.", $"{shirts} × {trousers} = {shirts * trousers}.");
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Builds language, deduction and symbol puzzles without requiring numerical answers.</summary>
    private static FocusExitPuzzleSpec GenerateNonNumeric(Random random, int family)
    {
        string[] words = { "LANTERN", "ORCHID", "CASTLE", "COMPASS", "BISCUIT", "JOURNAL", "VELVET", "FALCON", "ANCHOR", "PENCIL", "MARBLE", "THUNDER", "TELESCOPE", "SEAHORSE", "QUARTZ", "MONARCH", "PARCHMENT", "HARMONICA", "WATERFALL", "SUNDIAL", "BLUEBERRY", "PELICAN", "CROCHET", "MOSAIC", "OBSIDIAN", "FIREFLY", "GARGOYLE", "RAINBOW", "SAPPHIRE", "TURTLE", "CELLO", "WHISPER", "PENDULUM", "MAGNOLIA", "CAROUSEL", "TAPESTRY", "FOSSIL", "PENGUIN", "CINNAMON", "VOLCANO", "STARDUST", "KEYBOARD", "DRAGONFLY", "HOURGLASS", "WALRUS", "LAVENDER", "SNOWFLAKE", "WILLOW", "CHAMELEON", "AMETHYST", "OCTOPUS", "HONEYCOMB", "DRIFTWOOD", "MUSHROOM", "ORIGAMI", "MEADOW", "PEPPERMINT", "SANDSTONE", "LIGHTHOUSE", "WISTERIA", "ACORN", "BANYAN", "CARNATION", "DOLPHIN", "ECLIPSE", "FJORD", "GLACIER", "HEDGEHOG", "JASMINE", "KETTLE", "LAGOON", "NUTMEG" };
        string[] clues = { "a portable light", "a flowering plant", "a fortified building", "a navigation instrument", "a baked snack", "a book for personal notes", "a soft fabric", "a bird of prey", "holds a ship in place", "a writing instrument", "a polished stone or small glass ball", "sound heard during a storm", "an instrument for viewing distant objects", "a marine fish with a horse-shaped head", "a common crystalline mineral", "a sovereign or a butterfly", "a traditional writing material", "a small free-reed mouth instrument", "water flowing over a steep drop", "a timepiece using a shadow", "a small blue edible berry", "a bird with a large throat pouch", "making fabric with a hooked needle", "a picture made from small pieces", "dark volcanic glass", "an insect that produces light", "a carved architectural water spout", "a coloured arc in the sky", "a precious variety of corundum", "a reptile with a shell", "a large bowed string instrument", "very quiet speech", "a suspended swinging weight", "a tree with large flowers", "a rotating amusement ride", "a woven wall hanging", "preserved remains of ancient life", "a flightless aquatic bird", "a fragrant spice from bark", "a mountain that can erupt", "dust from stars", "a device with keys for typing", "an insect with two pairs of long wings", "a sand-filled timekeeper", "a marine mammal with tusks", "a fragrant purple flowering herb", "a single snow crystal", "a tree often associated with drooping branches", "a lizard known for changing colour", "a purple variety of quartz", "a marine animal with eight arms", "a wax structure made by bees", "wood washed ashore", "the fruiting body of a fungus", "the art of paper folding", "a grassy field", "a mint with a strong cool flavour", "a rock formed from sand grains", "a tower guiding ships with light", "a climbing plant with hanging flower clusters", "the nut of an oak", "a fig tree with aerial roots", "a fragrant flowering plant", "a marine mammal with a streamlined body", "one celestial body blocking light from another", "a long narrow inlet with steep sides", "a slowly moving mass of ice", "a small spiny mammal", "a plant with fragrant flowers", "a vessel for boiling water", "a shallow body of water separated from the sea", "a spice made from a seed" };
        switch (family)
        {
            case 15:
                int index = random.Next(words.Length);
                string word = words[index];
                char[] letters = word.ToCharArray();
                random.Shuffle(letters.AsSpan());
                if (new string(letters) == word)
                    Array.Reverse(letters);
                return new($"Unscramble {new string(letters)}. Clue: {clues[index]}.", word,
                    $"The word begins with {word[0]}.", $"The letters rearrange to {word}.");
            case 16:
                string reversed = words[random.Next(words.Length)];
                return new($"Read this backwards: {new string(reversed.Reverse().ToArray())}.", reversed,
                    "Start with the final letter.", $"Reversing the letters gives {reversed}.");
            case 17:
                string plain = words[random.Next(words.Length)];
                int shift = random.Next(1, 26);
                string cipher = new(plain.Select(letter => (char)('A' + (letter - 'A' + shift) % 26)).ToArray());
                return new($"Decode {cipher}. Each letter was shifted {shift} places forward through the alphabet, wrapping Z to A.",
                    plain, $"Move each letter {shift} places backwards.", $"Undo the Caesar shift to obtain {plain}.");
            case 18:
                return Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Read the first letter of each word: Silver Owls Find Trees.", "SOFT", "Read the initials in order.", "S, O, F, T spell SOFT."),
                    new("Read the first letter of each word: Calm Owls Dream Easily.", "CODE", "Read the initials in order.", "C, O, D, E spell CODE."),
                    new("Read the first letter of each word: Tiny Ink Desks Echo.", "TIDE", "Read the initials in order.", "T, I, D, E spell TIDE."),
                    new("Read the first letter of each word: Warm Ink Never Dries.", "WIND", "Read the initials in order.", "W, I, N, D spell WIND."),
                    new("Read the first letter of each word: Gentle Owls Light Dusk.", "GOLD", "Read initials.", "G, O, L, D spell GOLD."),
                    new("Read the first letter of each word: Pale Ink Notes Echo.", "PINE", "Read initials.", "P, I, N, E spell PINE."),
                });
            case 19:
                return Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Find the animal hidden across words in 'the caT IG ERed fabric'. Ignore spaces and capitalisation.", "TIGER", "A striped big cat.", "caT IG ERed contains TIGER."),
                    new("Find the animal hidden across words in 'a slow lorry'. Ignore spaces and capitalisation.", "OWL", "A nocturnal bird.", "slOW Lorry contains OWL."),
                    new("Find the animal hidden across words in 'the cliff oxide'. Ignore spaces and capitalisation.", "FOX", "A small canid.", "clifF OXide contains FOX."),
                    new("Find the animal hidden across words in 'a pilot termed it unusual'. Ignore spaces and capitalisation.", "OTTER", "A river-dwelling mammal.", "pilOT TERmed contains OTTER."),
                    new("Find the animal hidden across words in 'a music atelier'. Ignore spaces and capitalisation.", "CAT", "A domesticated feline.", "musiC ATelier contains CAT."),
                    new("Find the animal hidden across words in 'a grand eerie tale'. Ignore spaces and capitalisation.", "DEER", "A hoofed woodland animal.", "granD EERie contains DEER."),
                });
            case 20:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Continue the repeating pattern: ▲ ● ■ ▲ ● ■ ▲ ?", "●", "Find the three-symbol block.", "The block repeats ▲ ● ■.") { Choices = new[] { "●", "■", "▲", "◆" } },
                    new("Continue the repeating pattern: ◇ ◇ ★ ◇ ◇ ★ ◇ ?", "◇", "The block has two diamonds.", "The block repeats ◇ ◇ ★.") { Choices = new[] { "◇", "★", "○", "■" } },
                    new("Continue the rotating pattern: ↑ → ↓ ← ↑ → ↓ ?", "←", "Each arrow rotates clockwise.", "After ↓ comes ←.") { Choices = new[] { "←", "↑", "→", "↓" } },
                    new("Continue the repeating pattern: A B B C A B B C A ?", "B", "Find the four-letter block.", "The block repeats A B B C.") { Choices = new[] { "B", "A", "C", "D" } },
                    new("Continue the repeating pattern: ○ ◆ ◆ ○ ◆ ◆ ○ ?", "◆", "Find the three-symbol block.", "The block is ○ ◆ ◆.") { Choices = new[] { "◆", "○", "▲", "★" } },
                    new("Continue the repeating pattern: A C D A C D A C ?", "D", "Find the block.", "The block is A C D.") { Choices = new[] { "D", "A", "B", "C" } },
                }));
            case 21:
                return Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("I have a neck but no head, and I often hold water. What am I?", "bottle", "Think of a container.", "A bottle has a neck and can hold water.") { Alternatives = new[] { "a bottle" } },
                    new("I have keys but no locks, and a space but no room. What am I?", "keyboard", "Think of typing.", "A keyboard has keys and a space bar.") { Alternatives = new[] { "a keyboard", "computer keyboard" } },
                    new("I have pages and a spine but no bones. What am I?", "book", "You can read me.", "A book has pages and a spine.") { Alternatives = new[] { "a book" } },
                    new("I can be cracked, told, or shared to make people laugh. What am I?", "joke", "Think of humour.", "A joke can be cracked, told or shared.") { Alternatives = new[] { "a joke" } },
                    new("I tell the time and have hands but no fingers. What am I?", "clock", "Think of a wall timepiece.", "An analogue clock has hands.") { Alternatives = new[] { "a clock", "analogue clock", "analog clock" } },
                    new("I have teeth but cannot bite, and I tidy hair. What am I?", "comb", "Think of grooming.", "A comb has teeth.") { Alternatives = new[] { "a comb" } },
                });
            case 22:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Which word is closest in meaning to 'tranquil'?", "calm", "Think of stillness.", "Tranquil means calm or peaceful.") { Choices = new[] { "calm", "noisy", "fragile", "swift" } },
                    new("Which word is closest in meaning to 'brief'?", "short", "Think of duration.", "Brief means short in duration.") { Choices = new[] { "short", "bright", "lengthy", "heavy" } },
                    new("Which word is closest in meaning to 'enormous'?", "huge", "Think of size.", "Enormous means very large.") { Choices = new[] { "huge", "tiny", "narrow", "hollow" } },
                    new("Which word is closest in meaning to 'reluctant'?", "hesitant", "Think of willingness.", "Reluctant means unwilling or hesitant.") { Choices = new[] { "hesitant", "eager", "certain", "joyful" } },
                    new("Which word is closest in meaning to 'vivid'?", "bright", "Think of strong colour.", "Vivid can mean bright.") { Choices = new[] { "bright", "dull", "silent", "weak" } },
                    new("Which word is closest in meaning to 'sturdy'?", "strong", "Think of resistance to damage.", "Sturdy means strong.") { Choices = new[] { "strong", "fragile", "tiny", "empty" } },
                }));
            case 23:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Which is the opposite of 'scarce'?", "abundant", "Think of supply.", "Abundant means plentiful.") { Choices = new[] { "abundant", "rare", "limited", "missing" } },
                    new("Which is the opposite of 'opaque'?", "transparent", "Think of light passing through.", "Transparent materials let light pass through clearly.") { Choices = new[] { "transparent", "solid", "cloudy", "dark" } },
                    new("Which is the opposite of 'expand'?", "contract", "Think of size decreasing.", "Contract means become smaller.") { Choices = new[] { "contract", "stretch", "extend", "unfold" } },
                    new("Which is the opposite of 'temporary'?", "permanent", "Think of duration.", "Permanent means intended to last indefinitely.") { Choices = new[] { "permanent", "brief", "fleeting", "momentary" } },
                    new("Which is the opposite of 'rigid'?", "flexible", "Think of bending.", "Flexible means able to bend.") { Choices = new[] { "flexible", "stiff", "solid", "fixed" } },
                    new("Which is the opposite of 'ancient'?", "modern", "Think of age.", "Modern contrasts with ancient.") { Choices = new[] { "modern", "old", "historic", "aged" } },
                }));
            case 24:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Bird is to nest as bee is to what?", "hive", "Think of a home.", "A bee lives in a hive.") { Choices = new[] { "hive", "web", "den", "burrow" } },
                    new("Author is to novel as composer is to what?", "symphony", "Think of created works.", "A composer writes music, including symphonies.") { Choices = new[] { "symphony", "canvas", "sculpture", "recipe" } },
                    new("Glove is to hand as sock is to what?", "foot", "What does the garment cover?", "A sock covers a foot.") { Choices = new[] { "foot", "head", "elbow", "neck" } },
                    new("Sapling is to tree as puppy is to what?", "dog", "Think of the adult form.", "A puppy grows into a dog.") { Choices = new[] { "dog", "kitten", "horse", "bird" } },
                    new("Brush is to painter as chisel is to what?", "sculptor", "Think of the tool's user.", "A sculptor uses a chisel.") { Choices = new[] { "sculptor", "singer", "dancer", "baker" } },
                    new("Wheel is to bicycle as wing is to what?", "airplane", "Think of a vehicle part.", "An airplane has wings.") { Choices = new[] { "airplane", "train", "sailboat", "truck" } },
                }));
            case 25:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Which item is not a musical instrument?", "telescope", "Three make music.", "A telescope observes distant objects.") { Choices = new[] { "telescope", "violin", "flute", "trumpet" } },
                    new("Which item is not a bird?", "bat", "Three have feathers.", "A bat is a mammal.") { Choices = new[] { "bat", "owl", "falcon", "robin" } },
                    new("Which item is not a gemstone mineral?", "granite", "Three are gemstone minerals.", "Granite is a rock.") { Choices = new[] { "granite", "ruby", "sapphire", "emerald" } },
                    new("Which item is not a punctuation mark?", "paragraph", "Three are marks used in text.", "A paragraph is a block of text.") { Choices = new[] { "paragraph", "comma", "semicolon", "colon" } },
                    new("Which item is not a fruit?", "hammer", "Three grow on plants.", "A hammer is a tool.") { Choices = new[] { "hammer", "apple", "pear", "peach" } },
                    new("Which item is not a unit of time?", "metre", "Three measure duration.", "A metre measures length.") { Choices = new[] { "metre", "second", "minute", "hour" } },
                }));
            case 26:
                return Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Complete SUN + ___ = a bright flower grown for seeds.", "flower", "A bloom.", "Sunflower is the compound word."),
                    new("Complete BOOK + ___ = a place marker between pages.", "mark", "A sign or indication.", "Bookmark is the compound word."),
                    new("Complete RAIN + ___ = the coloured arc after a shower.", "bow", "An arched shape.", "Rainbow is the compound word."),
                    new("Complete SNOW + ___ = a frozen crystal falling from the sky.", "flake", "A thin piece or particle.", "Snowflake is the compound word."),
                    new("Complete MOON + ___ = light from the moon.", "light", "Illumination.", "Moonlight is the compound word."),
                    new("Complete STAR + ___ = a marine animal with arms radiating from its centre.", "fish", "An aquatic animal.", "Starfish is the compound word."),
                });
            case 27:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Change one letter at a time: CAT → ? → DOT. The missing word means a small bed.", "COT", "Change A to O first.", "CAT → COT → DOT changes one letter each time.") { Choices = new[] { "COT", "CUT", "CAP", "CAN" } },
                    new("Change one letter at a time: COLD → ? → CARD. The missing word means a length of string.", "CORD", "Change L to R first.", "COLD → CORD → CARD changes one letter each time.") { Choices = new[] { "CORD", "COAL", "HOLD", "BOLD" } },
                    new("Change one letter at a time: HAT → ? → HIT. The missing word means having a high temperature.", "HOT", "Change the middle vowel.", "HAT → HOT → HIT changes one letter each time.") { Choices = new[] { "HOT", "HUT", "BAT", "HAY" } },
                    new("Change one letter at a time: MAN → ? → PEN. The missing word means a cooking vessel.", "PAN", "Change the first letter first.", "MAN → PAN → PEN changes one letter each time.") { Choices = new[] { "PAN", "MAT", "MEN", "MAP" } },
                    new("Change one letter at a time: DOG → ? → LOG. The missing word means a layer of water droplets in air.", "FOG", "Change the first letter.", "DOG → FOG → LOG.") { Choices = new[] { "FOG", "DIG", "DOT", "DUG" } },
                    new("Change one letter at a time: BED → ? → BAT. The missing word means a wager.", "BET", "Change D to T first.", "BED → BET → BAT.") { Choices = new[] { "BET", "BID", "BUD", "BAG" } },
                }));
            case 28:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Choose the correctly spelled word.", "accommodate", "Two c's and two m's.", "Accommodate contains double c and double m.") { Choices = new[] { "accommodate", "accomodate", "acommodate", "accommadate" } },
                    new("Choose the correctly spelled word.", "necessary", "One c, two s's.", "Necessary contains one c and two s's.") { Choices = new[] { "necessary", "neccessary", "necesary", "necessery" } },
                    new("Choose the correctly spelled word.", "separate", "The middle vowel is a.", "Separate has an a between p and r.") { Choices = new[] { "separate", "seperate", "seperrate", "separrate" } },
                    new("Choose the correctly spelled word.", "rhythm", "No ordinary vowel letter.", "Rhythm is spelled r-h-y-t-h-m.") { Choices = new[] { "rhythm", "rythm", "rhythym", "rythym" } },
                    new("Choose the correctly spelled word.", "definitely", "Think of 'finite'.", "Definitely contains finite.") { Choices = new[] { "definitely", "definately", "definatly", "definetely" } },
                    new("Choose the correctly spelled word.", "occasion", "Two c's, one s.", "Occasion has two c's and one s.") { Choices = new[] { "occasion", "ocasion", "occassion", "occation" } },
                }));
            case 29:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Ari arrives before Bea. Bea arrives before Cy. Who arrives last?", "Cy", "Follow the order.", "Ari, Bea, then Cy.") { Choices = new[] { "Cy", "Ari", "Bea", "Cannot determine" } },
                    new("Red is above blue. Green is below blue. Which is highest?", "red", "Compare vertical positions.", "Red is above both others.") { Choices = new[] { "red", "blue", "green", "Cannot determine" } },
                    new("Ivo is older than Lin. Lin is older than Mara. Who is youngest?", "Mara", "Read the ages as a chain.", "Mara is younger than both.") { Choices = new[] { "Mara", "Ivo", "Lin", "Cannot determine" } },
                    new("Oak is taller than pine. Birch is taller than oak. Which is shortest?", "pine", "Order the heights.", "Pine, oak, birch.") { Choices = new[] { "pine", "oak", "birch", "Cannot determine" } },
                    new("Mina finishes before Jo. Jo finishes before Lee. Who finishes first?", "Mina", "Follow the order.", "Mina precedes Jo and Lee.") { Choices = new[] { "Mina", "Jo", "Lee", "Cannot determine" } },
                    new("A shelf is below the desk and the floor is below the shelf. Which is highest?", "desk", "Order vertically.", "Desk, shelf, floor.") { Choices = new[] { "desk", "shelf", "floor", "Cannot determine" } },
                }));
            case 30:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("All lanterns in a crate are green. This is a lantern from that crate. What must follow?", "It is green", "Apply the rule only.", "Every lantern from the crate is green.") { Choices = new[] { "It is green", "It is blue", "All green objects are lanterns", "It is metal" } },
                    new("No wooden tokens in a bag are round. This is a wooden token from the bag. What must follow?", "It is not round", "Apply the exclusion rule.", "The rule excludes round wooden tokens.") { Choices = new[] { "It is not round", "It is square", "It is red", "It is round" } },
                    new("Every chess club member has a badge. Sam is a member. What must follow?", "Sam has a badge", "Apply the rule to Sam.", "Membership establishes badge possession.") { Choices = new[] { "Sam has a badge", "Sam is president", "Sam has two badges", "Everyone with a badge is a member" } },
                    new("All sealed envelopes in a drawer have a stamp. This is a sealed envelope in the drawer. What must follow?", "It has a stamp", "Use only the stated rule.", "All such envelopes have a stamp.") { Choices = new[] { "It has a stamp", "It contains a letter", "It was mailed", "It is empty" } },
                    new("All blue tickets admit one guest. This ticket is blue. What must follow?", "It admits one guest", "Apply only the stated rule.", "All blue tickets admit one guest.") { Choices = new[] { "It admits one guest", "It admits two guests", "It is free", "It is red" } },
                    new("No square tiles here are yellow. This tile is square and here. What must follow?", "It is not yellow", "Use the exclusion.", "The rule excludes yellow square tiles.") { Choices = new[] { "It is not yellow", "It is green", "It is yellow", "It is glass" } },
                }));
            case 31:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Exactly one statement is true. Ava and Chen say 'The key is in the red box.' Ben says 'The key is not in the red box.' Where is the key?", "Not in the red box", "The identical claims share a truth value.", "Only Ben can be true.") { Choices = new[] { "Not in the red box", "In the red box", "Both places", "Cannot determine" } },
                    new("Exactly one statement is true. Dee says 'The door is open.' Eli and Fay say 'The door is closed.' What is the door's state?", "Open", "Two people make the same claim.", "Closed would make two claims true.") { Choices = new[] { "Open", "Closed", "Both open and closed", "Cannot determine" } },
                    new("Exactly one statement is true. Gia and Hal say 'The lamp is on.' Ira says 'The lamp is off.' What follows?", "The lamp is off", "Identical claims share a truth value.", "On makes two true; off makes only Ira true.") { Choices = new[] { "The lamp is off", "The lamp is on", "Both", "Cannot determine" } },
                    new("Exactly one statement is true. Jo and Kai say 'The parcel is here.' Lou says 'The parcel is not here.' What follows?", "The parcel is not here", "Consider the two matching claims.", "If the parcel were here, two would be true.") { Choices = new[] { "The parcel is not here", "The parcel is here", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. Two people say the window is shut; one says it is not shut. What follows?", "Not shut", "Two claims are identical.", "Shut would make two claims true.") { Choices = new[] { "Not shut", "Shut", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. One person says the flag is red; two say it is not red. What follows?", "Red", "Consider the duplicated claim.", "Not red would make two true.") { Choices = new[] { "Red", "Not red", "Both", "Cannot determine" } },
                }));
            case 32:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Face north, turn right, then right again. Which direction are you facing?", "south", "Each turn is a quarter turn.", "North → east → south.") { Choices = new[] { "south", "east", "west", "north" } },
                    new("Face east, turn left, then left again. Which direction are you facing?", "west", "Each turn is a quarter turn.", "East → north → west.") { Choices = new[] { "west", "north", "south", "east" } },
                    new("Face south, turn right, then left. Which direction are you facing?", "south", "The turns cancel.", "South → west → south.") { Choices = new[] { "south", "west", "east", "north" } },
                    new("Face west, turn right, then right again. Which direction are you facing?", "east", "Two turns reverse your direction.", "West → north → east.") { Choices = new[] { "east", "north", "south", "west" } },
                    new("Face north, turn left, then left again. Which direction are you facing?", "south", "Two quarter turns reverse direction.", "North → west → south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face west, turn left, then right, then right. Which direction are you facing?", "north", "The first two cancel.", "West → south → west → north.") { Choices = new[] { "north", "west", "south", "east" } },
                }));
            case 33:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Nia put her notebook on the desk before putting keys in the drawer. Which item is on the desk?", "notebook", "Read the first action.", "The notebook was placed on the desk.") { Choices = new[] { "notebook", "keys", "drawer", "Neither" } },
                    new("A blue train leaves after a red train but before a green train. Which leaves second?", "blue", "Follow the stated order.", "Red, blue, green.") { Choices = new[] { "blue", "red", "green", "Cannot determine" } },
                    new("The library opens Monday and Wednesday but is closed Tuesday. Which day is it closed?", "Tuesday", "Look for the exception.", "Tuesday is explicitly listed as closed.") { Choices = new[] { "Tuesday", "Monday", "Wednesday", "Both Monday and Wednesday" } },
                    new("Kai packed a scarf because the forecast was cold. He left his umbrella at home. What did he pack?", "scarf", "Distinguish packed from left behind.", "The passage says he packed a scarf.") { Choices = new[] { "scarf", "umbrella", "coat", "gloves" } },
                    new("Sam put tea in the blue mug and water in the red mug. What is in the red mug?", "water", "Read the second clause.", "Water is in the red mug.") { Choices = new[] { "water", "tea", "coffee", "milk" } },
                    new("Eli returned the novel on Tuesday and the atlas on Friday. Which was returned on Friday?", "atlas", "Match the day to the item.", "The atlas was returned Friday.") { Choices = new[] { "atlas", "novel", "both", "neither" } },
                }));
            case 34:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Which word links 'coffee ___' and '___ plant'?", "bean", "Think of a seed.", "Coffee bean and bean plant share bean.") { Choices = new[] { "bean", "leaf", "mug", "root" } },
                    new("Which word links 'door ___' and '___ board'?", "key", "Think of a lock.", "Door key and keyboard share key.") { Choices = new[] { "key", "frame", "hinge", "bell" } },
                    new("Which word links 'rain ___' and '___ tie'?", "bow", "Think of an arc and clothing.", "Rainbow and bow tie share bow.") { Choices = new[] { "bow", "coat", "drop", "cloud" } },
                    new("Which word links 'moon ___' and '___ house'?", "light", "Think of illumination.", "Moonlight and lighthouse share light.") { Choices = new[] { "light", "rock", "beam", "night" } },
                    new("Which word links 'tooth ___' and '___ stroke'?", "brush", "Think of grooming.", "Toothbrush and brushstroke share brush.") { Choices = new[] { "brush", "paste", "pick", "soap" } },
                    new("Which word links 'foot ___' and '___ room'?", "ball", "Think of a round object.", "Football and ballroom share ball.") { Choices = new[] { "ball", "step", "shoe", "path" } },
                }));
            case 35:
                string original = words[random.Next(words.Length)];
                string encoded = new(original.Select(letter => (char)('Z' - (letter - 'A'))).ToArray());
                return new($"Decode {encoded} using the reversed alphabet: A↔Z, B↔Y, C↔X, and so on.",
                    original, "Replace each letter with its opposite in the alphabet.", $"Atbash is its own inverse; the decoded word is {original}.");
            case 36:
                string[] directions = { "left", "right", "up", "down" };
                string[] trail = Enumerable.Range(0, random.Next(3, 16)).Select(_ => directions[random.Next(directions.Length)]).ToArray();
                string[] reflected = trail.Select(direction => direction == "left" ? "right" : direction == "right" ? "left" : direction).ToArray();
                string solution = string.Join(", ", reflected);
                var options = new List<string> { solution };
                int position = random.Next(reflected.Length);
                foreach (string direction in directions.Where(direction => direction != reflected[position]))
                {
                    string[] wrong = (string[])reflected.Clone();
                    wrong[position] = direction;
                    options.Add(string.Join(", ", wrong));
                }
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    "Reflect each direction in a vertical mirror, without changing their order: " + string.Join(", ", trail),
                    solution, "Left and right swap; up and down stay the same.", "The mirrored directions are " + solution + ".")
                    { Choices = options.AsReadOnly() });
            case 37:
                string railWord = words[random.Next(words.Length)];
                string firstRail = new(railWord.Where((_, index) => index % 2 == 0).ToArray());
                string secondRail = new(railWord.Where((_, index) => index % 2 != 0).ToArray());
                return new($"Decode the two-rail transposition: {firstRail} / {secondRail}. The first rail holds odd-position letters; the second holds even-position letters.",
                    railWord, "Alternate letters from the first and second rails, starting with the first.", $"Interleaving the two rails gives {railWord}.");
            case 38:
                string[] tiles = { "▲", "●", "■", "◆", "★", "○", "□", "◇" };
                random.Shuffle(tiles.AsSpan());
                string[] pattern = tiles.Take(4).ToArray();
                int missingRow = random.Next(4), missingColumn = random.Next(4);
                string gridAnswer = pattern[(missingRow + missingColumn) % 4];
                string grid = string.Join("\n", Enumerable.Range(0, 4).Select(row => string.Join("   ",
                    Enumerable.Range(0, 4).Select(column => row == missingRow && column == missingColumn ? "?" : pattern[(row + column) % 4]))));
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    "Complete the grid. Each row is the preceding row shifted one tile to the left; each column uses every tile once.\n\n" + grid,
                    gridAnswer, "Look at the complete row above or below the missing tile.", $"The missing tile is {gridAnswer}; every row and column contains each symbol once.")
                    { Choices = Array.AsReadOnly(pattern) });
            case 39:
                string morseWord = words[random.Next(words.Length)];
                string[] morse = { ".-", "-...", "-.-.", "-..", ".", "..-.", "--.", "....", "..", ".---", "-.-", ".-..", "--",
                    "-.", "---", ".--.", "--.-", ".-.", "...", "-", "..-", "...-", ".--", "-..-", "-.--", "--.." };
                string message = string.Join(" / ", morseWord.Select(letter => morse[letter - 'A']));
                string key = string.Join("   ", morseWord.Distinct().OrderBy(letter => letter).Select(letter => $"{letter}={morse[letter - 'A']}"));
                return new($"Decode the Morse letters (separated by /):\n{message}\n\nReference: {key}",
                    morseWord, "Match each group of dots and dashes to its letter in the reference.", $"Reading the groups in order gives {morseWord}.");
            case 40:
                string[] people = { "Ari", "Bea", "Cy", "Dee", "Eli", "Fay", "Gia", "Hal" };
                string[] objects = { "lantern", "book", "compass", "scarf", "pencil", "key", "mug", "map" };
                random.Shuffle(people.AsSpan());
                random.Shuffle(objects.AsSpan());
                string[] given = objects.Take(3).ToArray();
                string[] offered = given.Append("Cannot determine").ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"{people[0]}, {people[1]} and {people[2]} each have exactly one different object: {given[0]}, {given[1]} or {given[2]}. " +
                    $"{people[0]} has neither the {given[1]} nor the {given[2]}. {people[1]} does not have the {given[2]}. What does {people[2]} have?",
                    given[2], "Determine the first person's object, then eliminate it from the other two possibilities.",
                    $"{people[0]} has the {given[0]}, leaving the {given[1]} for {people[1]} and the {given[2]} for {people[2]}.")
                    { Choices = offered });
            case 41:
                string vowelWord = words[random.Next(words.Length)];
                const string vowels = "AEIOU";
                int vowelShift = random.Next(1, vowels.Length);
                string vowelCipher = new(vowelWord.Select(letter => vowels.Contains(letter) ? vowels[(vowels.IndexOf(letter) + vowelShift) % vowels.Length] : letter).ToArray());
                string mapping = string.Join(", ", vowels.Select((letter, index) => $"{letter}→{vowels[(index + vowelShift) % vowels.Length]}"));
                return new($"Decode {vowelCipher}. Only vowels were replaced, using this forward key: {mapping}.",
                    vowelWord, "Reverse the vowel mapping; keep consonants unchanged.", $"Reversing the mapping restores {vowelWord}.");
            case 42:
                string[] cells = "ABCDEFGHIJKLMNOP".Select(letter => letter.ToString()).ToArray();
                random.Shuffle(cells.AsSpan());
                int origin = random.Next(cells.Length);
                int routePosition = origin;
                var moves = new List<string>();
                int routeLength = random.Next(3, 10);
                for (int step = 0; step < routeLength; step++)
                {
                    var legal = new List<(int Offset, string Name)>();
                    if (routePosition >= 4) legal.Add((-4, "up"));
                    if (routePosition < 12) legal.Add((4, "down"));
                    if (routePosition % 4 > 0) legal.Add((-1, "left"));
                    if (routePosition % 4 < 3) legal.Add((1, "right"));
                    var move = legal[random.Next(legal.Count)];
                    routePosition += move.Offset;
                    moves.Add(move.Name);
                }
                string routeGrid = string.Join("\n", Enumerable.Range(0, 4).Select(row => string.Join("  ", cells.Skip(row * 4).Take(4))));
                string[] routeChoices = cells.Where(cell => cell != cells[routePosition]).Take(3).Append(cells[routePosition]).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Start at {cells[origin]}. Follow these moves: {string.Join(", ", moves)}. Which letter do you reach?\n\n{routeGrid}",
                    cells[routePosition], "Move one cell at a time, keeping your position after each move.", $"Following the route ends at {cells[routePosition]}.")
                    { Choices = routeChoices });
            case 43:
                string hiddenWord = words[random.Next(words.Length)];
                string noise = "XZQJV";
                int noiseIndex = random.Next(noise.Length);
                char marker = noise[noiseIndex];
                string interrupted = string.Join(marker.ToString(), hiddenWord.Select(letter => letter.ToString()));
                return new($"Decode the interrupted word: {interrupted}. Remove only the character inserted BETWEEN each pair of original letters (every second character).",
                    hiddenWord, "Keep the first, third, fifth and subsequent odd-position characters.", $"Reading the odd positions restores {hiddenWord}.");
            case 44:
                string[][] categories = { new[] { "oak", "birch", "maple", "willow", "cedar", "pine" }, new[] { "salmon", "trout", "cod", "tuna", "perch", "herring" },
                    new[] { "violin", "cello", "harp", "guitar", "viola", "mandolin" }, new[] { "ruby", "opal", "diamond", "emerald", "sapphire", "garnet" },
                    new[] { "flute", "clarinet", "oboe", "bassoon", "piccolo", "recorder" }, new[] { "wrench", "hammer", "pliers", "saw", "chisel", "file" } };
                string[] categoryNames = { "tree", "fish", "string instrument", "gemstone", "woodwind instrument", "hand tool" };
                int excludedGroup = random.Next(categories.Length);
                int remainingGroup = (excludedGroup + random.Next(1, categories.Length)) % categories.Length;
                string correctObject = categories[remainingGroup][random.Next(categories[remainingGroup].Length)];
                string[] rejectedObjects = categories[excludedGroup].ToArray();
                random.Shuffle(rejectedObjects.AsSpan());
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"A collection may contain {categoryNames[remainingGroup]} items, but it must not contain any {categoryNames[excludedGroup]} items. Which candidate is permitted?",
                    correctObject, $"Eliminate every {categoryNames[excludedGroup]}.", $"{correctObject} belongs to the permitted category.")
                    { Choices = rejectedObjects.Take(3).Append(correctObject).ToArray() });
            case 45:
                int definitionIndex = random.Next(words.Length);
                string definitionAnswer = words[definitionIndex];
                string[] definitionOptions = words.Where(word => word != definitionAnswer).OrderBy(_ => random.Next()).Take(3).Append(definitionAnswer).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Which word best fits this definition: {clues[definitionIndex]}?",
                    definitionAnswer, $"The word begins with {definitionAnswer[0]}.", $"{definitionAnswer} means {clues[definitionIndex]}.") { Choices = definitionOptions });
            case 46:
                int reflectionRow = random.Next(1, 6), reflectionColumn = random.Next(1, 6);
                bool horizontalAxis = random.Next(2) == 0;
                string reflectedCell = $"{(char)('A' + (horizontalAxis ? reflectionColumn : 6 - reflectionColumn) - 1)}{(horizontalAxis ? 6 - reflectionRow : reflectionRow)}";
                string originalCell = $"{(char)('A' + reflectionColumn - 1)}{reflectionRow}";
                string[] reflectionOptions = Enumerable.Range(0, 25).Select(index => $"{(char)('A' + index % 5)}{index / 5 + 1}")
                    .Where(cell => cell != reflectedCell).OrderBy(_ => random.Next()).Take(3).Append(reflectedCell).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"On a 5×5 board, columns A–E run left to right and rows 1–5 top to bottom. Reflect cell {originalCell} across the {(horizontalAxis ? "horizontal middle row" : "vertical middle column")}. Which cell results?",
                    reflectedCell, horizontalAxis ? "Swap top and bottom; keep the column." : "Swap left and right; keep the row.", $"The reflected cell is {reflectedCell}.") { Choices = reflectionOptions });
            case 47:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("What does the prefix 're-' mean in rewrite?", "again", "Think of doing something twice.", "Rewrite means write again.") { Choices = new[] { "again", "before", "under", "not" } },
                    new("What does the prefix 'pre-' mean in preheat?", "before", "Think of preparation.", "Preheat means heat beforehand.") { Choices = new[] { "before", "after", "without", "across" } },
                    new("What does the prefix 'mis-' mean in misread?", "incorrectly", "Think of an error.", "Misread means read incorrectly.") { Choices = new[] { "incorrectly", "again", "together", "above" } },
                    new("What does the prefix 'sub-' mean in submarine?", "under", "Think of the surface of water.", "Submarine means under the sea.") { Choices = new[] { "under", "above", "between", "after" } },
                    new("What does the prefix 'inter-' mean in international?", "between", "Think of relationships among nations.", "Inter- means between or among.") { Choices = new[] { "between", "under", "against", "again" } },
                    new("What does the prefix 'anti-' mean in antifreeze?", "against", "Think of preventing freezing.", "Anti- means against or opposing.") { Choices = new[] { "against", "before", "together", "within" } },
                }));
            case 48:
                string[] parityTiles = { "▲", "●", "■", "◆", "★", "○", "□", "◇" };
                random.Shuffle(parityTiles.AsSpan());
                int paritySize = random.Next(3, 6);
                int parityRow = random.Next(paritySize), parityColumn = random.Next(paritySize);
                string parityAnswer = parityTiles[(parityRow + parityColumn) % 2];
                string parityGrid = string.Join("\n", Enumerable.Range(0, paritySize).Select(row => string.Join("   ",
                    Enumerable.Range(0, paritySize).Select(column => row == parityRow && column == parityColumn ? "?" : parityTiles[(row + column) % 2]))));
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    "Complete the checkerboard pattern: adjacent horizontal and vertical tiles alternate.\n\n" + parityGrid,
                    parityAnswer, "Every adjacent tile is the other symbol.", $"The missing tile is {parityAnswer}.") { Choices = parityTiles.Take(4).ToArray() });
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Selects one curated puzzle using the supplied random source.</summary>
    private static FocusExitPuzzleSpec Pick(Random random, FocusExitPuzzleSpec[] puzzles) => puzzles[random.Next(puzzles.Length)];

    /// <summary>Returns a shuffled choice order without mutating the source puzzle.</summary>
    private static FocusExitPuzzleSpec WithShuffledChoices(Random random, FocusExitPuzzleSpec puzzle)
    {
        string[] choices = puzzle.Choices.ToArray();
        random.Shuffle(choices.AsSpan());
        return puzzle with { Choices = Array.AsReadOnly(choices) };
    }

    /// <summary>Normalizes whitespace without removing meaningful punctuation or symbols.</summary>
    private static string Normalize(string input) => string.Join(" ", input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Checks whether a submission has the expected format, independently of correctness.</summary>
    internal bool IsValidSubmission(string input) => IsNumeric
        ? int.TryParse(input.Trim(), out _)
        : !string.IsNullOrWhiteSpace(input);

    /// <summary>Checks a submitted answer without changing any exit state.</summary>
    internal bool Matches(string input)
    {
        if (IsNumeric)
            return int.TryParse(input.Trim(), out int value) &&
                int.TryParse(Answer, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int expected) && value == expected;
        string normalized = Normalize(input);
        return normalized.Length > 0 && (string.Equals(normalized, Normalize(Answer), StringComparison.OrdinalIgnoreCase) ||
            Alternatives.Any(alternative => string.Equals(normalized, Normalize(alternative), StringComparison.OrdinalIgnoreCase)));
    }
}
