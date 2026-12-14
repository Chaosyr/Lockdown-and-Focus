namespace Lockdown_and_Focus;

/// <summary>Real field recording with commercial-use permission and explicit attribution.</summary>
internal sealed record AmbientRecording(string Id, string Name, string FileName, string HashPath, string Author, string License, string LicenseUrl)
{
    internal string SourceUrl => "https://commons.wikimedia.org/wiki/File:" + Uri.EscapeDataString(FileName);
    internal string MediaUrl => "https://upload.wikimedia.org/wikipedia/commons/" + HashPath + "/" + Uri.EscapeDataString(FileName);
    internal string Credit => $"{FileName} — {Author}; {License}. Converted to PCM WAV for playback.";
}

/// <summary>Commercially reusable recorded ambience, not synthesized audio. No acquisition occurs on startup.</summary>
internal static class AmbientPresets
{
    internal static IReadOnlyList<AmbientRecording> Recordings { get; } = Array.AsReadOnly(new[]
    {
        new AmbientRecording("rain", "Light rainfall", "Sound_of_light_rainfall.ogg", "1/15", "Mijesty", "CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/"),
        new AmbientRecording("waves", "Lake Ontario waves", "Waves.ogg", "1/1f", "Dsw4", "Public domain", "https://creativecommons.org/publicdomain/mark/1.0/"),
        new AmbientRecording("campfire", "Campfire", "Campfire_sound_ambience.ogg", "b/b1", "Glaneur de sons", "CC BY 3.0", "https://creativecommons.org/licenses/by/3.0/"),
        new AmbientRecording("wind", "Howling wind", "Howling_wind.ogg", "2/2d", "Tvabutzku1234", "CC0 1.0", "https://creativecommons.org/publicdomain/zero/1.0/"),
        new AmbientRecording("birds", "Morning woodland birds", "Birdsong_morning_01.ogg", "e/e7", "Martin Thurnherr", "CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/"),
        new AmbientRecording("stream", "Hemlock stream", "Hemlock_stream.ogg", "3/32", "Dirtslayer", "Public domain", "https://creativecommons.org/publicdomain/mark/1.0/")
    });
}
