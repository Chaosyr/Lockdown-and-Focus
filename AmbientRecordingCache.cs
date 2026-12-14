using System.IO;
using System.Net.Http;
using System.Text;
using NVorbis;

namespace Lockdown_and_Focus;

/// <summary>Acquires an explicitly selected recording and caches a PCM version for offline playback.</summary>
internal static class AmbientRecordingCache
{
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(5) };
    private static readonly SemaphoreSlim Gate = new(1, 1);

    internal static string PathFor(string directory, AmbientRecording recording) =>
        Path.Combine(directory, "recording-v1-" + recording.Id + ".wav");

    internal static bool IsCached(string directory, AmbientRecording recording)
    {
        string path = PathFor(directory, recording);
        try
        {
            if (!File.Exists(path) || !File.Exists(path + ".txt")) return false;
            using var reader = new BinaryReader(File.OpenRead(path));
            long size = reader.BaseStream.Length;
            if (size <= 44 || new string(reader.ReadChars(4)) != "RIFF" || reader.ReadUInt32() != size - 8 ||
                new string(reader.ReadChars(4)) != "WAVE") return false;
            reader.BaseStream.Position = 36;
            return new string(reader.ReadChars(4)) == "data" && reader.ReadUInt32() == size - 44;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    /// <summary>Downloads only a curated fixed HTTPS URL; no streaming, automatic downloads or generated substitute.</summary>
    internal static async Task<string> GetOrDownloadAsync(string directory, AmbientRecording recording, CancellationToken cancellation)
    {
        if (!AmbientPresets.Recordings.Contains(recording)) throw new ArgumentException("Unknown recording.", nameof(recording));
        await Gate.WaitAsync(cancellation).ConfigureAwait(false);
        string path = PathFor(directory, recording);
        string temporary = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            if (IsCached(directory, recording)) return path;
            Directory.CreateDirectory(directory);
            using var request = new HttpRequestMessage(HttpMethod.Get, recording.MediaUrl);
            request.Headers.UserAgent.ParseAdd("LockdownAndFocus/1.0 (user-selected ambient recording)");
            using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            await using (var download = File.Create(temporary + ".ogg"))
                await response.Content.CopyToAsync(download, cancellation).ConfigureAwait(false);
            await Task.Run(() => Decode(temporary + ".ogg", temporary + ".wav", cancellation), cancellation).ConfigureAwait(false);
            cancellation.ThrowIfCancellationRequested();
            File.WriteAllText(path + ".txt", recording.Credit + Environment.NewLine + recording.SourceUrl + Environment.NewLine + recording.LicenseUrl);
            File.Move(temporary + ".wav", path, true);
            return path;
        }
        finally
        {
            try
            {
                foreach (string suffix in new[] { ".ogg", ".wav" })
                    if (File.Exists(temporary + suffix)) File.Delete(temporary + suffix);
            }
            finally { Gate.Release(); }
        }
    }

    /// <summary>Decodes actual recorded samples; preserves channels and rate and adds no generated sound.</summary>
    private static void Decode(string original, string destination, CancellationToken cancellation)
    {
        using var vorbis = new VorbisReader(original);
        int channels = vorbis.Channels, rate = vorbis.SampleRate;
        if (channels < 1 || channels > 8 || rate <= 0) throw new FormatException("Unsupported audio format.");
        using var stream = File.Create(destination);
        using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);
        void Tag(string value) => writer.Write(Encoding.ASCII.GetBytes(value));
        Tag("RIFF"); writer.Write(0); Tag("WAVE"); Tag("fmt ");
        writer.Write(16); writer.Write((short)1); writer.Write((short)channels); writer.Write(rate);
        writer.Write(checked(rate * channels * 2)); writer.Write((short)(channels * 2)); writer.Write((short)16);
        Tag("data"); writer.Write(0);
        var buffer = new float[8192 * channels];
        long bytes = 0;
        int count;
        while ((count = vorbis.ReadSamples(buffer, 0, buffer.Length)) > 0)
        {
            cancellation.ThrowIfCancellationRequested();
            for (int i = 0; i < count; i++) writer.Write((short)Math.Round(Math.Clamp(buffer[i], -1f, 1f) * short.MaxValue));
            bytes += count * 2L;
            if (bytes > uint.MaxValue - 36) throw new FormatException("Recording exceeds the PCM WAV format capacity.");
        }
        if (bytes == 0) throw new FormatException("Empty recording.");
        writer.Flush();
        stream.Position = 4; writer.Write((uint)(36 + bytes));
        stream.Position = 40; writer.Write((uint)bytes);
    }
}
