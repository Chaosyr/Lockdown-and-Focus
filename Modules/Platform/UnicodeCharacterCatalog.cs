using System.Globalization;
using System.IO;
using System.Text;

namespace Lockdown_and_Focus.Platform;

/// <summary>Offline character data, independent of WPF, clipboard and editor state.</summary>
internal static class UnicodeCharacterCatalog
{
    /// <summary>A catalogue entry; Value is the complete original Unicode sequence.</summary>
    /// <param name="Value">Exact text to insert or copy.</param>
    /// <param name="Name">Human-readable Unicode or curated name.</param>
    /// <param name="Group">Top-level picker category.</param>
    /// <param name="Subgroup">More specific category for optional filtering.</param>
    /// <param name="SearchText">Additional names and code-point search keys.</param>
    internal sealed record Entry(string Value, string Name, string Group, string Subgroup, string SearchText);

    /// <summary>Classifies complete sequences without splitting a joined emoji into picker entries.</summary>
    /// <param name="value">Exact catalogue text.</param>
    /// <param name="filter">Selected sequence property, with zero for all.</param>
    /// <returns>Whether the sequence has the requested property.</returns>
    internal static bool MatchesSequence(string value, int filter) => filter switch
    {
        1 => value.EnumerateRunes().Count() == 1,
        2 => value.Contains('\u200D'),
        3 => value.EnumerateRunes().Any(r => r.Value is >= 0x1F3FB and <= 0x1F3FF),
        4 => value.Contains('\uFE0F'),
        5 => value.EnumerateRunes().Count(r => r.Value is >= 0x1F1E6 and <= 0x1F1FF) == 2,
        6 => value.All(c => c <= 127),
        _ => true
    };

    /// <summary>Creates lossless, explicit clipboard representations of a selected catalogue sequence.</summary>
    /// <param name="value">Original text, including joiners and presentation selectors.</param>
    /// <returns>Named formats in menu order.</returns>
    internal static (string Label, string Text)[] Representations(string value) => new[]
    {
        ("Code points", string.Join(" ", value.EnumerateRunes().Select(r => $"U+{r.Value:X4}"))),
        ("HTML references", string.Concat(value.EnumerateRunes().Select(r => $"&#x{r.Value:X};"))),
        ("C# escapes", string.Concat(value.Select(c => $"\\u{(int)c:X4}"))),
        ("UTF-8 bytes", Convert.ToHexString(Encoding.UTF8.GetBytes(value)))
    };

    /// <summary>Version of the vendored Unicode data.</summary>
    internal const string Version = "18.0";

    /// <summary>Logical manifest name of the generated UTF-8 catalogue.</summary>
    internal const string ResourceName = "Lockdown_and_Focus.UnicodeCharacters.tsv";

    /// <summary>Loads and caches the immutable catalogue without contacting a network service.</summary>
    private static readonly Lazy<IReadOnlyList<Entry>> Catalogue = new(ReadResource);

    /// <summary>Returns the complete vendored catalogue, or throws on missing or malformed data.</summary>
    internal static IReadOnlyList<Entry> Entries => Catalogue.Value;

    /// <summary>Reads the embedded data and checks the version and expected emoji coverage.</summary>
    /// <returns>A read-only list of validated rows.</returns>
    private static IReadOnlyList<Entry> ReadResource()
    {
        using Stream stream = typeof(UnicodeCharacterCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidDataException("The Unicode character catalogue is missing.");
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true));
        return Parse(reader);
    }

    /// <summary>Parses the versioned hexadecimal scalar format used by the generator.</summary>
    /// <param name="reader">Catalogue text reader.</param>
    /// <returns>Validated entries, in source order.</returns>
    internal static IReadOnlyList<Entry> Parse(TextReader reader)
    {
        if (reader.ReadLine() != "# Unicode character catalogue 18.0")
            throw new InvalidDataException("Unsupported character catalogue version.");
        var entries = new List<Entry>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int emoji = 0, components = 0;
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            string[] parts = line.Split('\t');
            if (parts.Length != 5 || parts.Any(string.IsNullOrWhiteSpace))
                throw new InvalidDataException("Invalid character catalogue row.");
            string[] codes = parts[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var value = new StringBuilder();
            foreach (string code in codes)
            {
                if (!int.TryParse(code, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int scalar) ||
                    !Rune.IsValid(scalar))
                    throw new InvalidDataException("Invalid Unicode scalar in character catalogue.");
                value.Append(char.ConvertFromUtf32(scalar));
            }
            string exact = value.ToString();
            if (!seen.Add(exact)) throw new InvalidDataException("Duplicate character sequence in catalogue.");
            if (parts[1] == "Emoji")
            {
                if (parts[4] == "component") components++;
                else if (parts[4] == "fully-qualified") emoji++;
                else throw new InvalidDataException("Unexpected emoji qualification.");
            }
            else if (parts[1] is not ("Symbols" or "Kaomoji"))
                throw new InvalidDataException("Unknown character category.");
            entries.Add(new Entry(exact, parts[3], parts[1], parts[2],
                parts[2] + " " + string.Join(" ", codes.Select(code => "U+" + code)) + " " + parts[0]));
        }
        if (emoji != 3963 || components != 9 || entries.Count != 12498 || entries.Count(item => item.Group == "Symbols") != 8418)
            throw new InvalidDataException($"Incomplete emoji catalogue: {emoji} sequences and {components} components.");
        return entries.AsReadOnly();
    }
}
