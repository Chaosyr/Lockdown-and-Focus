using Lockdown_and_Focus.Planning;

namespace Lockdown_and_Focus.Tasks;

/// <summary>Explicitly saved task defaults, excluding completed work and history consent.</summary>
/// <param name="Unit">Default goal unit.</param>
/// <param name="Target">Default numerical goal.</param>
/// <param name="CheckInMinutes">Optional check-in interval.</param>
/// <param name="WorkMinutes">Optional break suggestion interval.</param>
/// <param name="BreakMinutes">Suggested break duration.</param>
internal sealed record FocusPreset(string Unit, int Target, int CheckInMinutes, int WorkMinutes, int BreakMinutes)
{
    /// <summary>Whether the persisted values are supported.</summary>
    internal bool IsValid => Unit is not null && Target is >= 0 and <= int.MaxValue &&
        CheckInMinutes is (0 or 15 or 25 or 45 or 60) && WorkMinutes is (0 or 25 or 45 or 60) && BreakMinutes is (5 or 10 or 15);

    /// <summary>Creates fresh progress without inheriting completion counts.</summary>
    internal FocusProgress CreateProgress() => new(Unit, Target, 0, "", CheckInMinutes);
}

/// <summary>A deliberately saved next-action note for a future session.</summary>
/// <param name="Text">User-authored resume note.</param>
/// <param name="Saved">Time the note was saved.</param>
internal sealed record FocusHandoff(string Text, DateTimeOffset Saved);
