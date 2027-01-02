using System.IO;
using System.Net.Http;
using System.Text;
using System.Security.Cryptography;
using System.Net;
using NVorbis;

namespace Lockdown_and_Focus.Platform;

/// <summary>Acquires an explicitly selected recording and caches a PCM version for offline playback.</summary>
internal static class AmbientRecordingCache
{
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(5) };
    private static readonly SemaphoreSlim Gate = new(1, 1);
    // Accessed only under Gate; cached playback remains available during a provider cooldown.
    private static DateTimeOffset retryAfter;

    internal static string PathFor(string directory, AmbientRecording recording) =>
        Path.Combine(directory, "recording-v2-" + recording.Id + "-" + recording.BlobSha[..12] + ".wav");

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
            if (DateTimeOffset.UtcNow < retryAfter)
                throw new InvalidOperationException("Audio provider is temporarily rate limited. Try again after " + retryAfter.ToLocalTime().ToString("g") + " or play a cached/local track.");
            Directory.CreateDirectory(directory);
            using var request = new HttpRequestMessage(HttpMethod.Get, recording.MediaUrl);
            request.Headers.UserAgent.ParseAdd("LockdownAndFocus/1.0 (user-selected ambient recording)");
            using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var now = DateTimeOffset.UtcNow;
                retryAfter = response.Headers.RetryAfter?.Date ?? now.Add(response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(2));
                if (retryAfter <= now) retryAfter = now.AddMinutes(2);
                throw new InvalidOperationException("Audio provider is rate limited. Try again after " + retryAfter.ToLocalTime().ToString("g") + " or play a cached/local track.");
            }
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is long length && length != recording.ByteCount)
                throw new FormatException("Unexpected recording size.");
            // Bound acquisition to the exact published asset size, including chunked responses.
            await using (var download = File.Create(temporary + ".ogg"))
            await using (var input = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false))
            {
                byte[] buffer = new byte[65536];
                long total = 0;
                int read;
                while ((read = await input.ReadAsync(buffer.AsMemory(), cancellation).ConfigureAwait(false)) != 0)
                {
                    total += read;
                    if (total > recording.ByteCount)
                        throw new FormatException("Recording exceeded its published size.");
                    await download.WriteAsync(buffer.AsMemory(0, read), cancellation).ConfigureAwait(false);
                }
                if (total != recording.ByteCount)
                    throw new FormatException("Incomplete recording.");
            }
            if (!MatchesPublishedBlob(temporary + ".ogg", recording, cancellation))
                throw new FormatException("Recording does not match the pinned upstream asset.");
            await Task.Run(() => Decode(temporary + ".ogg", temporary + ".wav", cancellation), cancellation).ConfigureAwait(false);
            cancellation.ThrowIfCancellationRequested();
            File.WriteAllText(path + ".txt", recording.FullCredit);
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

    /// <summary>Matches Git's published blob identity and size before decoding. This is an integrity check, not a signature.</summary>
    private static bool MatchesPublishedBlob(string path, AmbientRecording recording, CancellationToken cancellation)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length != recording.ByteCount) return false;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        hash.AppendData(Encoding.ASCII.GetBytes("blob " + stream.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\0"));
        byte[] buffer = new byte[65536];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) != 0)
        {
            cancellation.ThrowIfCancellationRequested();
            hash.AppendData(buffer, 0, read);
        }
        return string.Equals(Convert.ToHexString(hash.GetHashAndReset()), recording.BlobSha, StringComparison.OrdinalIgnoreCase);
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
