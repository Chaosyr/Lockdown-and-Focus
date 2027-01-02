namespace Lockdown_and_Focus.Planning;

/// <summary>One optional, non-medical activity idea shown with a voluntary break reminder.</summary>
/// <param name="Id">Stable built-in identity, or "custom" for the optional custom text.</param>
/// <param name="Title">Short activity name.</param>
/// <param name="Detail">Plain-language suggestion with no pressure or health claim.</param>
internal sealed record BreakSuggestion(string Id, string Title, string Detail)
{
    /// <summary>Readable line suitable for the nonmodal reminder or dashboard.</summary>
    internal string Display => Title + ": " + Detail;
}

/// <summary>Task-local optional break activity suggestions settings, independent of history.</summary>
/// <param name="Enabled">Whether optional activity suggestions appear with due break reminders.</param>
/// <param name="HiddenIds">Built-in suggestion IDs the user chose to hide.</param>
/// <param name="CustomText">Optional user-written suggestion; blank means none.</param>
internal sealed record BreakSuggestionPreferences(bool Enabled, string[] HiddenIds, string CustomText)
{
    /// <summary>Default preference: enabled with only the built-in suggestions and no custom text.</summary>
    internal static BreakSuggestionPreferences Default => new(true, Array.Empty<string>(), "");

    /// <summary>Validates arrays, built-in identifiers, uniqueness and non-null custom text.</summary>
    internal bool IsValid => HiddenIds is not null &&
        HiddenIds.All(id => BreakSuggestions.Find(id) is not null) &&
        HiddenIds.Distinct(StringComparer.Ordinal).Count() == HiddenIds.Length &&
        CustomText is not null;
}

/// <summary>Pure selection and summary helpers for optional break activity suggestions.</summary>
internal static class BreakSuggestions
{
    private static readonly BreakSuggestion[] BuiltIn =
    {
        new("water", "Water", "If you want, drink a glass of water."),
        new("movement", "Movement", "If you want, stand up and move gently for a minute."),
        new("eyes", "Eye rest", "If you want, look away from the screen and rest your eyes."),
        new("breath", "Slow breath", "If you want, take a few slow breaths."),
        new("stretch", "Stretch", "If you want, stretch your shoulders or back a little.")
    };

    /// <summary>All built-in suggestions in stable order.</summary>
    internal static IReadOnlyList<BreakSuggestion> All => BuiltIn;

    /// <summary>Finds one built-in suggestion by exact stable ID.</summary>
    /// <param name="id">Candidate stable ID.</param>
    /// <returns>The suggestion, or null when the ID is not built in.</returns>
    internal static BreakSuggestion? Find(string? id) => BuiltIn.FirstOrDefault(item => item.Id == id);

    /// <summary>Returns the enabled suggestions in stable order, including optional custom text.</summary>
    /// <param name="preferences">Validated preferences.</param>
    /// <returns>Visible suggestion list; empty when disabled or everything is hidden.</returns>
    internal static BreakSuggestion[] Active(BreakSuggestionPreferences preferences)
    {
        if (preferences is null || !preferences.IsValid || !preferences.Enabled)
            return Array.Empty<BreakSuggestion>();
        var hidden = preferences.HiddenIds.ToHashSet(StringComparer.Ordinal);
        var list = BuiltIn.Where(item => !hidden.Contains(item.Id)).ToList();
        if (!string.IsNullOrWhiteSpace(preferences.CustomText))
            list.Add(new BreakSuggestion("custom", "Your suggestion", preferences.CustomText.Trim()));
        return list.ToArray();
    }

    /// <summary>Selects one suggestion by a nonnegative session-local index, or null when none apply.</summary>
    /// <param name="preferences">Validated preferences.</param>
    /// <param name="selectionIndex">Nonnegative index such as the current session's break count.</param>
    /// <returns>One enabled suggestion, or null.</returns>
    internal static BreakSuggestion? Pick(BreakSuggestionPreferences preferences, int selectionIndex)
    {
        var active = Active(preferences);
        if (active.Length == 0) return null;
        return active[Math.Abs(selectionIndex) % active.Length];
    }

    /// <summary>Updates one built-in hidden state without changing enabled state or custom text.</summary>
    /// <param name="preferences">Current validated preferences.</param>
    /// <param name="id">Built-in suggestion ID.</param>
    /// <param name="hidden">Whether to hide it.</param>
    /// <returns>Validated replacement preferences.</returns>
    internal static BreakSuggestionPreferences SetHidden(BreakSuggestionPreferences preferences, string id, bool hidden)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        if (Find(id) is null) throw new ArgumentOutOfRangeException(nameof(id), "Unknown built-in break suggestion.");
        var ids = preferences.HiddenIds.Where(item => item != id).ToList();
        if (hidden) ids.Add(id);
        return new BreakSuggestionPreferences(preferences.Enabled, ids.OrderBy(item => item, StringComparer.Ordinal).ToArray(), preferences.CustomText);
    }

    /// <summary>Produces a readable summary without implying health tracking or compulsory activity.</summary>
    /// <param name="preferences">Validated preferences.</param>
    /// <returns>Short description for the settings draft.</returns>
    internal static string Summary(BreakSuggestionPreferences preferences)
    {
        if (preferences is null || !preferences.IsValid)
            return "Invalid break suggestion preferences.";
        if (!preferences.Enabled)
            return "Break activity suggestions are off. Break reminders and manual breaks are unchanged.";
        int count = Active(preferences).Length;
        return count == 0
            ? "Suggestions are enabled, but no suggestion is currently visible."
            : count + " optional suggestion(s) available. Suggestions are not medical advice and do not measure health.";
    }
}
