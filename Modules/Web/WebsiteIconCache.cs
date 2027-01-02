using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Tasks;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media.Imaging;

namespace Lockdown_and_Focus.Web;

/// <summary>Bounded local cache of page favicons downloaded by the embedded browser.</summary>
/// <remarks>Never issues independent network requests or stores full page addresses.</remarks>
internal static class WebsiteIconCache
{
    /// <summary>Maximum encoded image size.</summary>
    private const int MaximumBytes = 262144;
    /// <summary>Maximum cached origins.</summary>
    private const int MaximumEntries = 128;
    /// <summary>Dedicated local icon directory.</summary>
    private static string DirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LockdownAndFocus", "Favicons");

    /// <summary>Returns the HTTP(S) origin without path, query or credentials.</summary>
    internal static string? Origin(string? address) =>
        RetainedWorkspaceTab.RestorableAddress(address) && FocusTasks.TryWebUri(address!, out Uri? uri)
            ? uri!.GetLeftPart(UriPartial.Authority) : null;

    /// <summary>Returns an origin-hashed filename.</summary>
    private static string FileFor(string origin) =>
        Path.Combine(DirectoryPath, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(origin))) + ".png");

    /// <summary>Reports whether a bounded cached PNG exists without opening the website or decoding an image.</summary>
    /// <param name="address">Restorable HTTP(S) address whose origin may have a cached icon.</param>
    /// <returns>True only when a cached file exists within the encoded size limit.</returns>
    internal static bool HasCached(string? address)
    {
        try
        {
            return Origin(address) is { } origin && File.Exists(FileFor(origin)) && new FileInfo(FileFor(origin)).Length <= MaximumBytes;
        }
        catch (Exception exception)
        {
            Debug.WriteLine("Cached website icon lookup unavailable: " + exception.Message);
            return false;
        }
    }

    /// <summary>Loads a previously observed icon without opening the website.</summary>
    internal static BitmapSource? Read(string? address)
    {
        try
        {
            if (Origin(address) is not { } origin)
                return null;
            string file = FileFor(origin);
            if (!File.Exists(file) || new FileInfo(file).Length > MaximumBytes)
                return null;
            using var stream = File.OpenRead(file);
            return Decode(stream);
        }
        catch (Exception exception)
        {
            Debug.WriteLine("Cached website icon unavailable: " + exception.Message);
            return null;
        }
    }

    /// <summary>Decodes a bounded PNG and caches it for later sessions.</summary>
    internal static BitmapSource? Store(string address, Stream source)
    {
        if (Origin(address) is not { } origin)
            return null;
        try
        {
            using var data = new MemoryStream();
            byte[] buffer = new byte[8192];
            int count;
            while ((count = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (data.Length + count > MaximumBytes)
                    return null;
                data.Write(buffer, 0, count);
            }
            data.Position = 0;
            var image = Decode(data);
            if (image is null)
                return null;
            try
            {
                Directory.CreateDirectory(DirectoryPath);
                File.WriteAllBytes(FileFor(origin), data.ToArray());
                foreach (FileInfo stale in new DirectoryInfo(DirectoryPath).EnumerateFiles("*.png")
                    .OrderByDescending(file => file.LastWriteTimeUtc).Skip(MaximumEntries))
                    stale.Delete();
            }
            catch (Exception exception)
            {
                Debug.WriteLine("Could not cache website icon: " + exception.Message);
            }
            return image;
        }
        catch (Exception exception)
        {
            Debug.WriteLine("Could not decode website icon: " + exception.Message);
            return null;
        }
    }

    /// <summary>Validates PNG header and dimensions before decoding a frozen WPF bitmap.</summary>
    private static BitmapSource? Decode(Stream stream)
    {
        if (!stream.CanSeek || stream.Length < 24 || stream.Length > MaximumBytes)
            return null;
        Span<byte> header = stackalloc byte[24];
        stream.Position = 0;
        stream.ReadExactly(header);
        if (!header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
            !header.Slice(12, 4).SequenceEqual("IHDR"u8))
            return null;
        int width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(header.Slice(16, 4));
        int height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(header.Slice(20, 4));
        if (width <= 0 || height <= 0 || width > 1024 || height > 1024)
            return null;
        stream.Position = 0;
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.DecodePixelWidth = Math.Min(64, width);
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }
}
