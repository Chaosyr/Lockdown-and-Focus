namespace Lockdown_and_Focus;

/// <summary>Commercially reusable recorded audio with pinned asset identity and original attribution.</summary>
internal sealed record AmbientRecording(string Id, string Name, string FileName, string Author, string Editor, string License, string LicenseUrl, string SourceUrl, string BlobSha, long ByteCount)
{
    /// <summary>Immutable upstream recording URL; no Wikimedia request is needed.</summary>
    internal string MediaUrl => "https://raw.githubusercontent.com/rafaelmardojai/blanket/" + AmbientPresets.Revision + "/data/resources/sounds/" + Uri.EscapeDataString(FileName);
    /// <summary>Original author, upstream editor, license and conversion disclosure.</summary>
    internal string Credit => $"{Name} ({FileName}) — {Author}" + (string.IsNullOrEmpty(Editor) ? "" : $"; loop editing by {Editor}") +
        $"; {License}. Audio distributed by Blanket; converted to PCM WAV for playback.";
    /// <summary>Complete portable attribution, including original recording and pinned collection.</summary>
    internal string FullCredit => string.Join(Environment.NewLine, Credit, SourceUrl, LicenseUrl, MediaUrl, AmbientPresets.CreditsUrl);
}

/// <summary>Recorded ambience only; excludes upstream generated noise and application code.</summary>
internal static class AmbientPresets
{
    internal const string Revision = "0555c2f8df2c3e250279703e79cecf9c349fd7db";
    internal const string CreditsUrl = "https://github.com/rafaelmardojai/blanket/blob/" + Revision + "/SOUNDS_LICENSING.md";

    internal static IReadOnlyList<AmbientRecording> Recordings { get; } = Array.AsReadOnly(new[]
    {
        new AmbientRecording("rain", "Rainfall", "rain.ogg", "alex36917", "Porrumentzio", "CC BY 4.0", "https://creativecommons.org/licenses/by/4.0/", "https://freesound.org/people/alex36917/sounds/524605/", "8363fa856dce8c271c08bb136abde73959f6138e", 3133874),
        new AmbientRecording("waves", "Ocean waves", "waves.ogg", "Luftrum", "Porrumentzio", "CC BY 4.0", "https://creativecommons.org/licenses/by/4.0/", "https://freesound.org/people/Luftrum/sounds/48412/", "f63eeccdf887b25c5062ccb1e2c85f5573649bdc", 2765739),
        new AmbientRecording("fireplace", "Fireplace", "fireplace.ogg", "ezwa", "", "Public domain", "https://creativecommons.org/publicdomain/mark/1.0/", "https://soundbible.com/1543-Fireplace.html", "10890350b03b3644bc11299637a915a8738faceb", 325065),
        new AmbientRecording("wind", "Wind", "wind.ogg", "felix.blume", "Porrumentzio", "CC0 1.0", "https://creativecommons.org/publicdomain/zero/1.0/", "https://freesound.org/people/felix.blume/sounds/217506/", "349b7d398194e60e60629b8952fadf2b54b64fd9", 289537),
        new AmbientRecording("birds", "Birdsong", "birds.ogg", "kvgarlic", "Porrumentzio", "CC0 1.0", "https://creativecommons.org/publicdomain/zero/1.0/", "https://freesound.org/people/kvgarlic/sounds/156826/", "87f926da092e3fe2ad4327e311f17c38dee10249", 3063230),
        new AmbientRecording("stream", "Flowing stream", "stream.ogg", "gluckose", "", "CC0 1.0", "https://creativecommons.org/publicdomain/zero/1.0/", "https://freesound.org/people/gluckose/sounds/333987/", "0c32014af816cbce410634b4c680d4f69b9dba5e", 5025476),
        new AmbientRecording("summer-night", "Summer night crickets", "summer-night.ogg", "Lisa Redfern", "", "Public domain", "https://creativecommons.org/publicdomain/mark/1.0/", "https://soundbible.com/2083-Crickets-Chirping-At-Night.html", "303abbe962245dcc1bbb60f1ae3d8e4250d7fd28", 612962),
        new AmbientRecording("coffee-shop", "Coffee shop ambience", "coffee-shop.ogg", "stephan", "", "Public domain", "https://creativecommons.org/publicdomain/mark/1.0/", "https://soundbible.com/1664-Restaurant-Ambiance.html", "a93acfbde2c3cddf4ac31bc27d14f19b44121aa5", 265612),
        new AmbientRecording("boat", "Boat ambience", "boat.ogg", "Falcet", "Porrumentzio", "CC0 1.0", "https://creativecommons.org/publicdomain/zero/1.0/", "https://freesound.org/people/Falcet/sounds/439365/", "d79e378a66d725d2957eebe4e7da55ec22226b24", 635043),
        new AmbientRecording("train", "Train ambience", "train.ogg", "SDLx", "", "CC BY 3.0", "https://creativecommons.org/licenses/by/3.0/", "https://freesound.org/people/SDLx/sounds/259988/", "87ea7f1774fd3dc6f3f180c4360cf10db4d11f12", 126212),
        new AmbientRecording("city", "City street ambience", "city.ogg", "gezortenplotz", "Porrumentzio", "CC BY 3.0", "https://creativecommons.org/licenses/by/3.0/", "https://freesound.org/people/gezortenplotz/sounds/44796/", "e73d1bf8f4a315d11c198ef1c1bf75512899ac77", 359659),
    });
}
