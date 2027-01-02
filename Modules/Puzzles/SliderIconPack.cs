using System.Net.Http;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lockdown_and_Focus.Puzzles;

/// <summary>Loads validated vanilla sigil/stat PNGs from local exports or an automatically populated, per-user cache. Never loads portraits or executable content.</summary>
internal sealed class SliderIconPack
{
    private static readonly Dictionary<string,string> AbilityIds = new(StringComparer.Ordinal)
    {
        ["Airborne"] = "Flying",
        ["Mighty Leap"] = "Reach",
        ["Loose Tail"] = "TailOnHit",
        ["Sharp Quills"] = "Sharp",
        ["Bifurcated Strike"] = "SplitStrike",
        ["Touch of Death"] = "Deathtouch",
        ["Waterborne"] = "Submerge",
        ["Burrower"] = "WhackAMole",
        ["Detonator"] = "ExplodeOnDeath",
        ["Repulsive"] = "PreventAttack",
        ["Attack Conduit"] = "ConduitBuffAttack",
        ["Null Conduit"] = "ConduitNull",
        ["Leader"] = "BuffNeighbours",
        ["Brittle"] = "Brittle",
        ["Gem Dependant"] = "GemDependant",
        ["Great Mox"] = "GainGemTriple",
        ["Trifurcated Strike"] = "TriStrike",
        ["Armored"] = "DeathShield",
        ["Stinky"] = "DebuffEnemy",
        ["Double Strike"] = "DoubleStrike",
        ["Bone Digger"] = "BoneDigger",
        ["Fledgling"] = "Evolve",
        ["Brood Parasite"] = "CreateEgg",
        ["Unkillable"] = "DrawCopyOnDeath",
        ["Rabbit Hole"] = "DrawRabbits",
        ["Guardian"] = "GuardDog",
        ["Sprinter"] = "Strafe",
        ["Hefty"] = "StrafePush",
        ["Dam Builder"] = "CreateDams",
        ["Bone King"] = "QuadrupleBones",
        ["Worthy Sacrifice"] = "TripleBlood",
        ["Ant Spawner"] = "DrawAnt",
        ["Green Mox"] = "GainGemGreen",
        ["Orange Mox"] = "GainGemOrange",
        ["Blue Mox"] = "GainGemBlue",
        ["Steel Trap"] = "SteelTrap",
        ["Many Lives"] = "Sacrificial",
        ["Nano Armor"] = "DeathShield",
        ["Annoying"] = "BuffEnemy",
        ["Made of Stone"] = "MadeOfStone",
        ["Blood Lust"] = "GainAttackOnKill",
        ["Swapper"] = "SwapStats",
        ["Ruby Heart"] = "DropRubyOnDeath",
        ["Gem Animator"] = "BuffGems",
        ["Buff When Powered"] = "CellBuffSelf",
        ["Trifurcated When Powered"] = "CellTriStrike",
        ["Energy Conduit"] = "ConduitEnergy",
        ["Spawn Conduit"] = "ConduitFactory",
        ["Healing Conduit"] = "ConduitHeal",
        ["Gem Spawn Conduit"] = "ConduitSpawnGems",
    };
    /// <summary>Fixed reference asset origin; no user-controlled addresses are accepted.</summary>
    private static readonly Uri AssetOrigin = new("https://ingoh.net/inscryption/textures/all/");

    /// <summary>Per-user cache, independent of the workspace and puzzle files.</summary>
    internal static string AutomaticDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Lockdown and Focus", "Cache", "InscryptionIcons", "v1");

    /// <summary>Single bounded HTTP client for static PNG retrieval; redirects are not followed.</summary>
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(8)
    };

    /// <summary>Serializes cache writes across cabinet views.</summary>
    private static readonly SemaphoreSlim DownloadGate = new(1, 1);

    /// <summary>Last completed automatic attempt. Explicit retry bypasses the cooldown.</summary>
    private static DateTimeOffset lastAutomaticAttempt = DateTimeOffset.MinValue;

    /// <summary>Maps variable-stat labels to their vanilla texture names.</summary>
    private static readonly IReadOnlyDictionary<string, string> StatSources = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Ants"] = "ants_stat_icon.png",
        ["Bell"] = "bell_stat_icon.png",
        ["Mirror"] = "mirror_stat_icon.png",
        ["Bones"] = "bones_stat_icon.png",
        ["Sacrifices"] = "sacrifices_stat_icon.png"
    };

    /// <summary>Automatic source names are derived solely from the compiled vanilla allowlist, never from imported puzzle text.</summary>
    private static IEnumerable<(string Key, string File)> AutomaticFiles() =>
        AbilityIds.Values.Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(id => ("ability_" + id, "ability_" + id.ToLowerInvariant() + ".png"))
            .Concat(StatSources.Select(stat => ("stat_" + stat.Key, stat.Value)));

    /// <summary>Obtains missing reference textures without blocking cabinet interactions. Each validated PNG is atomically cached.</summary>
    /// <param name="cancellationToken">Cancels outstanding reads when the cabinet is closed or automatic mode is disabled.</param>
    /// <returns>A snapshot of the local cache, including any partial successes.</returns>
    /// <param name="forceRetry">Whether the user explicitly requested another fetch.</param>
    internal static async Task<SliderIconPack> FetchAutomaticAsync(CancellationToken cancellationToken, bool forceRetry = false)
    {
        await DownloadGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            string directory = AutomaticDirectory;
            if (!forceRetry && DateTimeOffset.UtcNow - lastAutomaticAttempt < TimeSpan.FromMinutes(15))
                return new SliderIconPack(directory);

            Directory.CreateDirectory(directory);
            var attempt = System.Diagnostics.Stopwatch.StartNew();
            foreach (var (key, file) in AutomaticFiles())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (attempt.Elapsed >= TimeSpan.FromSeconds(45))
                    break;
                string target = Path.Combine(directory, key + ".png");
                try
                {
                    var existing = new FileInfo(target);
                    if (existing.Exists && existing.Length <= 262144 &&
                        IsValidPng(await File.ReadAllBytesAsync(target, cancellationToken).ConfigureAwait(false)))
                        continue;
                }
                catch (IOException)
                {
                    // An interrupted or unreadable cache entry can be replaced.
                }

                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(AssetOrigin, file));
                    request.Headers.UserAgent.ParseAdd("LockdownAndFocus/1.0 (optional cabinet icons)");
                    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    deadline.CancelAfter(TimeSpan.FromSeconds(8));
                    using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength is > 262144)
                        continue;

                    await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token).ConfigureAwait(false);
                    using var buffer = new MemoryStream();
                    byte[] chunk = new byte[8192];
                    int count;
                    while ((count = await stream.ReadAsync(chunk.AsMemory(), deadline.Token).ConfigureAwait(false)) > 0)
                    {
                        if (buffer.Length + count > 262144)
                            break;
                        buffer.Write(chunk, 0, count);
                    }
                    if (count != 0 || !IsValidPng(buffer.ToArray()))
                        continue;

                    string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        await File.WriteAllBytesAsync(temporary, buffer.ToArray(), deadline.Token).ConfigureAwait(false);
                        File.Move(temporary, target, true);
                    }
                    finally
                    {
                        if (File.Exists(temporary))
                            File.Delete(temporary);
                    }
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    // Unavailable source: keep the cache and avoid a series of network timeouts.
                    break;
                }
                catch (HttpRequestException)
                {
                    break;
                }
                catch (IOException)
                {
                    // A single inaccessible asset must not prevent use of the rest of the cache.
                }
            }
            lastAutomaticAttempt = DateTimeOffset.UtcNow;
            return new SliderIconPack(directory);
        }
        finally
        {
            DownloadGate.Release();
        }
    }

    /// <summary>Rejects non-PNG, oversized, malformed or unexpectedly large images before caching.</summary>
    /// <param name="bytes">Entire bounded response body.</param>
    /// <returns>Whether the payload decodes as a small vanilla-style PNG.</returns>
    private static bool IsValidPng(byte[] bytes)
    {
        if (bytes.Length is < 33 or > 262144 ||
            !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
            !bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8))
            return false;
        uint width = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16, 4));
        uint height = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20, 4));
        if (width is 0 or > 512 || height is 0 or > 512)
            return false;
        try
        {
            using var stream = new MemoryStream(bytes, false);
            var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            return decoder.Frames.Count == 1 && decoder.Frames[0].PixelWidth == (int)width &&
                decoder.Frames[0].PixelHeight == (int)height;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Indexed local texture paths, restricted to sigil and stat filename conventions.</summary>
    private readonly Dictionary<string, string> files = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Decoded immutable bitmaps, including negative lookups for this snapshot.</summary>
    private readonly Dictionary<string, BitmapSource?> cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Number of indexed local icon files; unreadable files may still use text.</summary>
    internal int Count => files.Count;

    /// <summary>Indexes an optional local override or the automatic per-user cache.</summary>
    /// <param name="directory">Local directory, or null for text-only mode.</param>
    internal SliderIconPack(string? directory)
    {
        if (directory is null || !Directory.Exists(directory))
            return;

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        try
        {
            foreach (string path in Directory.EnumerateFiles(directory, "*.png", options).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (name.StartsWith("ability_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("stat_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("statIcon_", StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith("_stat_icon", StringComparison.OrdinalIgnoreCase))
                {
                    files.TryAdd(name, path);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // An inaccessible or concurrently removed cache must not prevent the optional puzzle from opening.
        }
    }

    /// <summary>Resolves a known printed ability through the local vanilla filename mapping.</summary>
    /// <param name="name">Printed ability name.</param>
    /// <returns>Decoded local icon, or null when unavailable.</returns>
    internal BitmapSource? Ability(string name) => AbilityIds.TryGetValue(name,out string? id) ? Load("ability_"+id) : null;
    /// <summary>Resolves a stat using recognized export names, including the original variable-stat suffix.</summary>
    /// <param name="name">Printed stat label.</param>
    /// <returns>Decoded local icon, or null when unavailable.</returns>
    internal BitmapSource? Stat(string name) => Load("stat_"+name) ?? Load("statIcon_"+name) ?? Load("stat_icon_"+name) ?? Load(name+"_stat_icon");

    /// <summary>Decodes a bounded local PNG and freezes it before sharing with tile visuals.</summary>
    /// <param name="name">Indexed texture key.</param>
    /// <returns>Cached bitmap or null on failure.</returns>
    private BitmapSource? Load(string name)
    {
        if (cache.TryGetValue(name,out var cached)) return cached;
        BitmapSource? result = null;
        if (files.TryGetValue(name,out string? path))
        {
            try
            {
                if (new FileInfo(path).Length <= 4*1024*1024)
                {
                    using var stream = File.OpenRead(path);
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = 128;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    result = bitmap;
                }
            }
            catch (Exception) { /* Text remains available for missing or unreadable icons. */ }
        }
        cache[name] = result;
        return result;
    }

    /// <summary>Creates an accessible icon or equivalent readable text for a cabinet tile.</summary>
    /// <param name="image">Decoded optional bitmap.</param>
    /// <param name="label">Accessible and fallback label.</param>
    /// <param name="size">Requested icon extent in device-independent pixels.</param>
    /// <returns>Noninteractive image or text element.</returns>
    internal static FrameworkElement Display(BitmapSource? image, string label, double size)
    {
        if (image is null) return new TextBlock { Text=label,TextWrapping=TextWrapping.Wrap,FontSize=11,TextAlignment=TextAlignment.Center,ToolTip=label };
        var view = new Image { Source=image,Width=size,Height=size,Stretch=Stretch.Uniform,ToolTip=label };
        RenderOptions.SetBitmapScalingMode(view,BitmapScalingMode.NearestNeighbor);
        System.Windows.Automation.AutomationProperties.SetName(view,label);
        return view;
    }
}
