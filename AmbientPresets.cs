using System.IO;
using System.Text;

namespace Lockdown_and_Focus;

/// <summary>Original deterministic, offline synthesized soundscapes. No recordings or external assets are required.</summary>
internal static class AmbientPresets
{
    internal static string[] Names { get; } =
    {
        "Gentle rain", "Ocean surf", "Soft wind", "Fireplace", "Desk fan",
        "White noise", "Pink noise", "Brown noise"
    };

    internal const int SampleRate = 24000;
    internal const int Seconds = 24;

    /// <summary>Creates and caches a seamless PCM WAV; callers may generate on a worker thread.</summary>
    internal static string GetOrCreate(string directory, int preset)
    {
        if (preset < 0 || preset >= Names.Length) throw new ArgumentOutOfRangeException(nameof(preset));
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, $"ambient-v1-{preset}.wav");
        const int expectedBytes = 44 + SampleRate * Seconds * 2;
        if (File.Exists(path) && new FileInfo(path).Length == expectedBytes) return path;
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = File.Create(temporary)) WriteWave(stream, preset);
            File.Move(temporary, path, true);
            return path;
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    /// <summary>Writes a mono 16-bit waveform with a periodic crossfade and conservative peak levels.</summary>
    internal static void WriteWave(Stream output, int preset)
    {
        if (preset < 0 || preset >= Names.Length) throw new ArgumentOutOfRangeException(nameof(preset));
        int count = SampleRate * Seconds, overlap = SampleRate / 2;
        var samples = new double[count + overlap];
        var random = new Random(41023 + preset);
        double low = 0, mid = 0, slow = 0, ember = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double n = random.NextDouble() * 2 - 1;
            low = .975 * low + .025 * n;
            mid = .82 * mid + .18 * n;
            slow = .9985 * slow + .0015 * n;
            if (random.NextDouble() < .00065) ember = .3 + random.NextDouble() * .5;
            ember *= .94;
            double t = (double)i / SampleRate;
            double phase = 2 * Math.PI * t / Seconds;
            double pink = .20 * n + .65 * mid + 1.5 * low + 2.2 * slow;
            samples[i] = preset switch
            {
                0 => (.24 * n + .58 * mid + .6 * low) * (.78 + .16 * Math.Sin(3 * phase)),
                1 => (.22 * mid + 1.7 * low + 4 * slow) * (.42 + .30 * Math.Sin(4 * phase) + .12 * Math.Sin(3 * phase)),
                2 => (1.7 * low + 4 * slow + .08 * mid) * (.60 + .24 * Math.Sin(3 * phase)),
                3 => .12 * mid + .9 * low + ember * n * .65,
                4 => .11 * n + .52 * mid + .7 * low + .035 * Math.Sin(2 * Math.PI * 60 * t) + .02 * Math.Sin(2 * Math.PI * 120 * t),
                5 => .30 * n,
                6 => pink * .55,
                _ => 5 * slow + 1.2 * low
            };
        }
        // The tail blends into the opening; the final sample leads directly into sample zero.
        for (int i = 0; i < overlap; i++)
        {
            double weight = .5 - .5 * Math.Cos(Math.PI * i / (overlap - 1));
            samples[i] = samples[count + i] * (1 - weight) + samples[i] * weight;
        }
        double peak = 0;
        for (int i = 0; i < count; i++) peak = Math.Max(peak, Math.Abs(samples[i]));
        double gain = Math.Min(1, .65 / Math.Max(peak, .0001));
        using var writer = new BinaryWriter(output, Encoding.ASCII, leaveOpen: true);
        void Tag(string value) => writer.Write(Encoding.ASCII.GetBytes(value));
        Tag("RIFF"); writer.Write(36 + count * 2); Tag("WAVE"); Tag("fmt ");
        writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(SampleRate);
        writer.Write(SampleRate * 2); writer.Write((short)2); writer.Write((short)16);
        Tag("data"); writer.Write(count * 2);
        for (int i = 0; i < count; i++) writer.Write((short)Math.Round(Math.Clamp(samples[i] * gain, -.65, .65) * short.MaxValue));
    }
}
