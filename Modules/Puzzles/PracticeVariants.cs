namespace Lockdown_and_Focus.Puzzles;

/// <summary>Shared rules for ordered dice totals and increasing runs in five-letter questions.</summary>
internal static class PracticeVariants
{
    /// <summary>Chooses one of the familiar die sizes used for both kinds of ordered outcome.</summary>
    /// <param name="random">The puzzle's seeded generator.</param>
    /// <returns>Number of faces on each die.</returns>
    internal static int Sides(Random random) => random.Next(4) switch { 0 => 4, 1 => 6, 2 => 8, _ => 12 };

    /// <summary>Counts pairs of numbered faces. Reversing unequal dice produces a different outcome.</summary>
    /// <param name="sides">Faces per die, numbered from one.</param>
    /// <param name="target">Required sum or lower bound.</param>
    /// <param name="atLeast">Whether a larger sum also qualifies.</param>
    /// <returns>Number of qualifying ordered pairs.</returns>
    internal static int Count(int sides, int target, bool atLeast)
    {
        int count = 0;
        for (int first = 1; first <= sides; first++)
        {
            int needed = target - first;
            if (atLeast) count += Math.Clamp(sides - needed + 1, 0, sides);
            else if (needed >= 1 && needed <= sides) count++;
        }
        return count;
    }

    /// <summary>Checks only the indicated contiguous letters. Ties do not count as an increase.</summary>
    /// <param name="word">Candidate from the shared vocabulary.</param>
    /// <param name="start">Zero-based start of the run.</param>
    /// <param name="length">Number of letters to compare.</param>
    /// <returns>Whether the run is strictly increasing.</returns>
    internal static bool Increasing(string word, int start, int length)
    {
        for (int index = start + 1; index < start + length; index++)
            if (word[index - 1] >= word[index]) return false;
        return true;
    }
}
