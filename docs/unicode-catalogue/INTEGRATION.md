# Emoji and more — Unicode 18.0 expansion

Prepared against review/native-titlebar-compatibility, published baseline d457a6f5853d9929311efd7f58cc86aef32c7005. The Builder's interrupted popup pass edits the same picker. This is an owner-requested committed integration handoff, not an accepted application implementation or a replacement for that pass. The saved interrupted worker must reconcile this newer branch head before publication. Reconcile against the saved in-progress source first; apply all normal AGENTS.md requirements once as part of the eventual taxed commit. Do not override its pass lock or restore the older radio-button layout.

## Data coverage

* 3,963 fully qualified Unicode Emoji 18.0 sequences, plus 9 standalone components. Includes flags, keycaps, all published skin-tone variants, ZWJ sequences, gender variants, mixed-tone handshakes, and the exact qualification selectors. Excludes the 1,029 minimally qualified and 243 unqualified spellings as duplicate presentation alternatives; they need not clutter the picker.
* 8,418 additional distinct assigned Unicode 18.0 symbol and punctuation scalar values (9,620 before removing exact duplicates already present in emoji). This includes mathematical operators, currency signs, arrows, technical symbols, musical and other symbols, and punctuation. It does not claim to include every writing-system letter or control character.
* 108 curated distinct kaomoji and text emoticons, including the existing 15. There is no finite standard of all possible kaomoji. More can be appended to the TSV without UI changes.
* Expected generated data: 12,498 distinct sequences (before merging any distinct legacy application-specific entries). Exact count is verified by the generator manifest. Text versus emoji-presentation forms that differ by a variation selector remain distinct strings by design.

## Prepare the pinned data once

Copy the accompanying `UnicodeCharacterCatalog.cs.txt` to the project root as `UnicodeCharacterCatalog.cs`. The text extension deliberately prevents SDK automatic compilation before integration. The standalone C# preparation tool lives under `Tools/UnicodePreparation/`, excluded from application compilation by the existing project rule. From the repository root, in a network-enabled environment with the .NET 10 SDK, execute:

```
dotnet run --project Tools/UnicodePreparation -- --output Resources --kaomoji docs/unicode-catalogue/kaomoji.tsv
```

Alternatively download the three exact blobs manually to a directory, then use `--sources /path/to/data`. The generator verifies the Git blob SHA-1 of each source before use; it refuses silently changed files. The source paths and immutable IDs were verified through the upstream GitHub repository. Official references:

* https://www.unicode.org/Public/18.0.0/emoji/emoji-test.txt
* https://www.unicode.org/Public/18.0.0/ucd/UnicodeData.txt
* https://www.unicode.org/reports/tr51/
* https://github.com/unicode-org/unicodetools/blob/main/unicodetools/data/emoji/18.0/emoji-test.txt
* https://github.com/unicode-org/unicodetools/blob/main/unicodetools/data/ucd/18.0.0/UnicodeData.txt

The generated resources, manifest and Unicode license belong in the published source. Include the license in distribution as associated documentation. The generator is a one-off preparation tool, not an application dependency, and uses only the .NET base class library; no Python tooling is required. No runtime downloads, telemetry, new package dependencies or network permissions are required.

Add these items to the existing SDK project's ItemGroup (no change to target framework or platform configurations):

```xml
<EmbeddedResource Include="Resources/UnicodeCharacters.tsv" LogicalName="Lockdown_and_Focus.UnicodeCharacters.tsv" />
<None Update="Resources/Unicode-LICENSE.txt" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
```

Keep `Resources/UnicodeCharacters.manifest.json` for provenance and update the user's documentation with the version and verified counts.

## Integrate into the existing picker

`MainWindow.SystemStatus.cs`, `ShowEmojiPicker(Window owner, Func<string, bool>? insert)`, currently builds a List<CharacterChoice> from three hardcoded Add calls. Retain those old calls for backward-compatible aliases, names, and fallback; do not replace the whole window. The paused Builder version may have different layout anchors.

1. Extend the existing private record with optional metadata, retaining the exact Value and Label behavior:

```csharp
private sealed record CharacterChoice(string Value, string Name, string Group,
    string Subgroup = "", string SearchText = "")
{
    public string Label => Value + "   " + Name;
}
```

2. Immediately after the existing Emoji, Kaomoji, and Symbols Add calls, merge the new entries. Preserve the old display labels as search aliases while using the official name for newly added entries. In case of a missing/corrupt resource, the existing 127 choices remain available with an explicit warning (do not claim the expanded catalogue was loaded).

```csharp
string? catalogueWarning = null;
try
{
    var oldNames = entries.GroupBy(item => item.Value, StringComparer.Ordinal)
        .ToDictionary(group => group.Key, group => string.Join(" ", group.Select(item => item.Name)),
            StringComparer.Ordinal);
    var expanded = UnicodeCharacterCatalog.Entries.Select(item => new CharacterChoice(
        item.Value, item.Name, item.Group, item.Subgroup,
        item.SearchText + " " + oldNames.GetValueOrDefault(item.Value, ""))).ToList();
    var known = new HashSet<string>(expanded.Select(item => item.Value), StringComparer.Ordinal);
    expanded.AddRange(entries.Where(item => known.Add(item.Value)));
    entries = expanded;
}
catch (Exception error) when (error is IOException or InvalidDataException or DecoderFallbackException)
{
    catalogueWarning = "Expanded catalogue unavailable: " + error.Message;
}
```

Ensure `System.IO` and `System.Text` are in scope; the project may use implicit imports. Display the warning separately from count/status feedback so it survives searches. `GetValueOrDefault` is supported by the .NET 10 target. No change to clipboard or exact editor-selection insertion.

3. Keep the Builder's new compact category dropdown. Optionally add a subgroup selector that changes with Emoji, Symbols, and Kaomoji, including an All subgroups choice. Search over `item.Name + " " + item.Value + " " + item.Subgroup + " " + item.SearchText`. This supports code point queries (e.g. U+1F600), official English names, old aliases (e.g. raven), and subgroup terms. Consider treating colon-surrounded common shortcode queries as plain search words, but do not imply every platform's proprietary shortcode is supported.

4. Preserve recent history as exact strings. Change `entries.First(...)` lookup to a dictionary or `FirstOrDefault` with missing entries omitted; an invalid/stale recent item must never crash the picker. Use ordinal equality; do not normalize, trim, split, or strip variation selectors, ZWJ, modifiers or tag characters.

5. **Do not bind all 12,498 entries to the existing non-virtualized WrapPanel.** Keep a filtered array and display at most 128 items per page (or use a properly virtualizing wrapping panel if one exists). Reset the page on changed query/category/subgroup; clamp when the results shrink; show `1–128 of 12,498` and explicit Previous/Next with disabled states. Retain a selected item only if visible and still valid. Page controls belong in a compact row, not in a large header. Keep copy, insert, close and keyboard navigation accessible. This is a functional integration requirement, not a claimed existing behavior. The existing recent list is at most 24 entries.

6. Preserve the Builder's protected body allocation, dropdown, Options menu and opt-in sizing memory. Increase tile width for long kaomoji, use non-wrapping text and a tooltip/selection preview of the complete value. If an optional preview font cannot render a sequence, show its name and code points and retain exact copy/insert. Unicode completeness and full-colour display are distinct; WPF/Windows font and OS support may vary. A colour renderer is a separate qualification task; do not introduce a dependency on a remote image CDN or substitute images for copied Unicode text.

## Verification and acceptance

Source evidence: authoritative dataset accessed through GitHub, 3,963 fully qualified + 9 component counts confirmed; 8,418 additional unique symbol/punctuation scalars confirmed; no invalid source row patterns, duplicate accepted emoji sequences, or symbol ranges requiring expansion found. The C# port is source-only and has not been compiled or executed. The original preparation environment could not run the full network-dependent generation. Before publishing, run the generator from the exact blobs and verify its manifest (12,498 total generated entries) and included Unicode license.

Add source-level tests to the existing test harness as appropriate: load the actual embedded resource; count the full emoji set and components; assert uniqueness by ordinal value; check known multi-scalar entries (rainbow flag, black bird, country/subdivision flags, mixed-skin-tone handshake, keycap and family sequences); check existing labels remain searchable; confirm a missing-resource state fails visibly without losing the old catalogue. Test all supported architectures in the owner-run Windows build, not during source-only preparation.

Manual Windows acceptance: open global copy-only picker and from each editor entry point; search by name, actual character, code point, alias, group; check recent history after copy and insertion; page forward/back; use keyboard-only selection; resize at 75/100/125% workspace zoom and different DPI; confirm no clipped primary controls; compare the clipboard/inserted Unicode scalars exactly, even where display falls back; cancel without modifying the editor or clipboard; verify no network access or excessive UI stalls. Test a newly standardized character that the OS font does not yet support. No existing session or recovery behavior should change.

## Publication boundary

The owner requires C# only for preparation and application code. Remove the superseded Python utility. This handoff includes actual loader and data-preparation code, not a generated full resource or a tested Windows implementation. The owner explicitly requested publication of this handoff before the interrupted worker resumes. It is a documentation-only checkpoint; no compiled application behavior is changed. The ordinary per-commit tax requirements have not been fulfilled for this checkpoint and no exemption or accepted pass is claimed. Reconcile the branch and saved pass; integrate the loader, generate the actual resource, complete all applicable outstanding acceptance and tax obligations, and publish with an expected-head fast-forward and `[skip ci]`. Do not clear or replace the interrupted worker's lock.
