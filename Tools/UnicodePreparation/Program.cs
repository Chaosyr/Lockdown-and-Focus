using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Lockdown.UnicodePreparation;

/// <summary>One-off, pinned Unicode resource preparation. Not referenced by the WPF application.</summary>
internal static class Program
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly Dictionary<string, string> Sources = new(StringComparer.Ordinal)
    {
        ["emoji-test.txt"] = "1ab3cf0cbee9a14a1dfd587b1bfc87e65d5765a7",
        ["UnicodeData.txt"] = "ebccf021c4fcf31c2ecbb9bd7da3f5eb7ed44851",
        ["LICENSE"] = "d7e7973c2fd6f2586a8999a69dc21e39af26be0f"
    };
    private static readonly Dictionary<string, string> SymbolGroups = new(StringComparer.Ordinal)
    {
        ["Sm"] = "Mathematics", ["Sc"] = "Currency", ["Sk"] = "Modifier symbols", ["So"] = "Other symbols",
        ["Pc"] = "Connector punctuation", ["Pd"] = "Dash punctuation", ["Ps"] = "Opening punctuation",
        ["Pe"] = "Closing punctuation", ["Pi"] = "Initial quotes", ["Pf"] = "Final quotes", ["Po"] = "Other punctuation"
    };
    private static readonly Regex EmojiRow = new(@"^([0-9A-F ]+)\s*;\s*([a-z-]+)\s*#\s*\S+\s+E[\d.]+\s+(.+)$", RegexOptions.CultureInvariant);
    
    /// <summary>Prepare resources from exact pinned upstream blobs, or a local copy of them.</summary>
    private static async Task<int> Main(string[] args)
    {
        try
        {
            var options = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < args.Length; i += 2)
            {
                if (i + 1 >= args.Length || args[i] is not ("--sources" or "--output" or "--kaomoji") ||
                    !options.TryAdd(args[i], args[i + 1]))
                    throw new ArgumentException("Use --output DIRECTORY --kaomoji FILE [--sources DIRECTORY].");
            }
            if (!options.TryGetValue("--output", out string? output) || !options.TryGetValue("--kaomoji", out string? kaomoji))
                throw new ArgumentException("Both --output and --kaomoji are required.");
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Lockdown-Unicode-catalogue-preparation/1.0");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            var raw = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var source in Sources)
                raw.Add(source.Key, await ReadSource(client, source.Key, source.Value, options.GetValueOrDefault("--sources")));
            var (rows, counts) = Catalogue(Utf8.GetString(raw["emoji-test.txt"]), Utf8.GetString(raw["UnicodeData.txt"]),
                await File.ReadAllTextAsync(kaomoji, Utf8));
            if (rows.Count != 12498 || counts.GetValueOrDefault("Symbols / assigned") != 8418 ||
                counts.GetValueOrDefault("Kaomoji / curated") != 108)
                throw new InvalidDataException("Unexpected total or category count; review the pinned data and curated entries.");
            byte[] data = Utf8.GetBytes("# Unicode character catalogue 18.0\n" + string.Join("\n", rows) + "\n");
            string manifest = JsonSerializer.Serialize(new
            {
                unicode_version = "18.0", source_git_blobs = Sources, rows = rows.Count,
                counts, catalogue_sha256 = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant()
            }, new JsonSerializerOptions { WriteIndented = true }) + "\n";
            Directory.CreateDirectory(output);
            await File.WriteAllBytesAsync(Path.Combine(output, "UnicodeCharacters.tsv"), data);
            await File.WriteAllBytesAsync(Path.Combine(output, "Unicode-LICENSE.txt"), raw["LICENSE"]);
            await File.WriteAllTextAsync(Path.Combine(output, "UnicodeCharacters.manifest.json"), manifest, Utf8);
            Console.WriteLine(manifest);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    private static async Task<byte[]> ReadSource(HttpClient client, string name, string sha, string? directory)
    {
        byte[] raw;
        if (directory is not null)
            raw = await File.ReadAllBytesAsync(Path.Combine(directory, name));
        else
        {
            using var response = await client.GetAsync("https://api.github.com/repos/unicode-org/unicodetools/git/blobs/" + sha);
            response.EnsureSuccessStatusCode();
            using var payload = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync());
            raw = Convert.FromBase64String(payload.RootElement.GetProperty("content").GetString() ??
                throw new InvalidDataException("Missing upstream blob content."));
        }
        byte[] header = Encoding.ASCII.GetBytes("blob " + raw.Length.ToString(CultureInfo.InvariantCulture) + "\0");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        hash.AppendData(header);
        hash.AppendData(raw);
        if (!string.Equals(Convert.ToHexString(hash.GetHashAndReset()), sha, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(name + ": pinned Git blob mismatch.");
        return raw;
    }

    private static (List<string> Rows, Dictionary<string, int> Counts) Catalogue(string emoji, string unicode, string kaomoji)
    {
        var rows = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        void Add(string codes, string group, string subgroup, string name, string status)
        {
            var scalars = codes.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(code => int.Parse(code, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)).ToArray();
            if (scalars.Length == 0 || scalars.Any(scalar => !Rune.IsValid(scalar)))
                throw new InvalidDataException("Invalid Unicode scalar.");
            string canonical = string.Join(" ", scalars.Select(scalar => scalar.ToString("X4", CultureInfo.InvariantCulture)));
            if (!seen.Add(canonical)) return;
            string[] fields = { canonical, group, subgroup, name, status };
            if (fields.Any(field => string.IsNullOrWhiteSpace(field) || field.IndexOfAny(new[] { '\t', '\r', '\n' }) >= 0))
                throw new InvalidDataException("Invalid catalogue field.");
            rows.Add(string.Join("\t", fields));
            string key = group + " / " + status;
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }
        if (!emoji.Contains("# Version: 18.0", StringComparison.Ordinal))
            throw new InvalidDataException("Unexpected emoji version.");
        string group = "", subgroup = "";
        using (var reader = new StringReader(emoji))
            while (reader.ReadLine() is { } line)
            {
                if (line.StartsWith("# group: ", StringComparison.Ordinal)) { group = line[9..]; subgroup = ""; }
                else if (line.StartsWith("# subgroup: ", StringComparison.Ordinal)) subgroup = line[12..];
                else if (line.Length > 0 && !line.StartsWith('#'))
                {
                    var match = EmojiRow.Match(line);
                    if (!match.Success) throw new InvalidDataException("Unexpected emoji row: " + line);
                    string status = match.Groups[2].Value;
                    if (status is not ("fully-qualified" or "component")) continue;
                    if (group.Length == 0 || subgroup.Length == 0) throw new InvalidDataException("Missing emoji group.");
                    Add(match.Groups[1].Value, "Emoji", group + " / " + subgroup, match.Groups[3].Value, status);
                }
            }
        if (counts.GetValueOrDefault("Emoji / fully-qualified") != 3963 || counts.GetValueOrDefault("Emoji / component") != 9)
            throw new InvalidDataException("Incomplete emoji catalogue.");
        using (var reader = new StringReader(unicode))
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0) continue;
                string[] fields = line.Split(';');
                if (fields.Length != 15) throw new InvalidDataException("Malformed UnicodeData row.");
                if (!SymbolGroups.TryGetValue(fields[2], out string? category)) continue;
                if (fields[1].StartsWith('<')) throw new InvalidDataException("Unexpected symbol range.");
                Add(fields[0], "Symbols", category, fields[1], "assigned");
            }
        using (var reader = new StringReader(kaomoji))
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0 || line.StartsWith('#')) continue;
                string[] fields = line.Split('\t');
                if (fields.Length != 3) throw new InvalidDataException("Malformed kaomoji row.");
                var codes = new List<string>();
                foreach (Rune rune in fields[2].EnumerateRunes())
                    codes.Add(rune.Value.ToString("X4", CultureInfo.InvariantCulture));
                Add(string.Join(" ", codes), "Kaomoji", fields[0], fields[1], "curated");
            }
        return (rows, counts);
    }
}
