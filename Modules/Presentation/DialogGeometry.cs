namespace Lockdown_and_Focus.Presentation;

/// <summary>Work-area rectangle in device-independent units for pure placement calculations.</summary>
/// <param name="Left">Work-area left edge.</param>
/// <param name="Top">Work-area top edge.</param>
/// <param name="Width">Work-area width.</param>
/// <param name="Height">Work-area height.</param>
internal sealed record DialogWorkArea(double Left, double Top, double Width, double Height)
{
    /// <summary>True when all edges and dimensions are finite and positive.</summary>
    internal bool IsValid => double.IsFinite(Left) && double.IsFinite(Top) &&
        double.IsFinite(Width) && double.IsFinite(Height) && Width > 0 && Height > 0;
}

/// <summary>One validated remembered dialog size and usable screen position.</summary>
/// <param name="Key">Stable non-task identity for the dialog.</param>
/// <param name="Width">Logical width in unscaled device-independent units.</param>
/// <param name="Height">Logical height in unscaled device-independent units.</param>
/// <param name="Left">Last usable left screen edge in device-independent units.</param>
/// <param name="Top">Last usable top screen edge in device-independent units.</param>
/// <param name="HasPosition">False when only the size is known.</param>
internal sealed record DialogGeometryEntry(string Key, double Width, double Height, double Left, double Top, bool HasPosition)
{
    /// <summary>True when the key and all geometry values are safe finite bounds.</summary>
    internal bool IsValid => DialogGeometry.IsValidKey(Key) &&
        double.IsFinite(Width) && Width is >= 240 and <= 8000 &&
        double.IsFinite(Height) && Height is >= 160 and <= 8000 &&
        double.IsFinite(Left) && Left is >= -200000 and <= 200000 &&
        double.IsFinite(Top) && Top is >= -200000 and <= 200000;
}

/// <summary>Validated workspace-wide book of remembered dialog layouts, separate from task content.</summary>
/// <param name="SchemaVersion">Format version.</param>
/// <param name="Entries">Unique dialog entries sorted as persisted.</param>
internal sealed record DialogGeometryBook(int SchemaVersion, DialogGeometryEntry[] Entries)
{
    /// <summary>Current file format version.</summary>
    internal const int CurrentSchemaVersion = 1;

    /// <summary>Empty geometry book.</summary>
    internal static DialogGeometryBook Empty => new(CurrentSchemaVersion, Array.Empty<DialogGeometryEntry>());

    /// <summary>True when the schema, entry count, keys and bounds are valid.</summary>
    internal bool IsValid => SchemaVersion == CurrentSchemaVersion && Entries is not null && Entries.Length <= 128 &&
        Entries.All(entry => entry is { IsValid: true }) &&
        Entries.Select(entry => entry.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Entries.Length;

    /// <summary>Finds one entry by stable key.</summary>
    /// <param name="key">Dialog identity.</param>
    /// <returns>Matching entry, or null.</returns>
    internal DialogGeometryEntry? Find(string? key) =>
        Entries?.FirstOrDefault(entry => string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>Returns a copy with the key replaced in place or appended.</summary>
    /// <param name="entry">Validated entry to store.</param>
    /// <returns>Updated geometry book.</returns>
    internal DialogGeometryBook With(DialogGeometryEntry entry)
    {
        var entries = (Entries ?? Array.Empty<DialogGeometryEntry>()).Where(item =>
            !string.Equals(item.Key, entry.Key, StringComparison.OrdinalIgnoreCase)).ToList();
        entries.Add(entry);
        return new DialogGeometryBook(CurrentSchemaVersion, entries.ToArray());
    }
}

/// <summary>Monitor-clamped dialog placement result in device-independent units.</summary>
/// <param name="Left">Usable left edge.</param>
/// <param name="Top">Usable top edge.</param>
/// <param name="Width">Clamped width.</param>
/// <param name="Height">Clamped height.</param>
/// <param name="HasPosition">True when a remembered position was applied after clamping.</param>
/// <param name="UsedSavedGeometry">True when saved dimensions were applied.</param>
internal sealed record DialogPlacement(double Left, double Top, double Width, double Height, bool HasPosition, bool UsedSavedGeometry);

/// <summary>Pure dialog identity and monitor-aware bounds rules shared by the runtime and tests.</summary>
internal static class DialogGeometry
{
    /// <summary>Clearance kept between a restored dialog and the work-area edges.</summary>
    internal const double EdgeMargin = 8;

    /// <summary>True when a dialog key is short, printable and free of path or control separators.</summary>
    /// <param name="key">Candidate key.</param>
    internal static bool IsValidKey(string? key) => !string.IsNullOrWhiteSpace(key) && key.Length <= 120 &&
        key.Trim() == key && !key.Any(character => char.IsControl(character) || character is '/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|' or '·');

    /// <summary>Derives a stable dialog key without including dynamic task titles.</summary>
    /// <param name="typeName">Concrete window type name.</param>
    /// <param name="title">Optional window title; only used for generic prompts and stripped at list separators.</param>
    /// <param name="explicitKey">Optional caller-selected stable key.</param>
    /// <returns>Valid normalized key.</returns>
    internal static string KeyFor(string? typeName, string? title, string? explicitKey = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitKey))
        {
            string normalized = NormalizeKey(explicitKey);
            if (normalized.Length > 0) return normalized;
        }
        string value = typeName ?? "";
        int dot = value.LastIndexOf('.');
        if (dot >= 0) value = value[(dot + 1)..];
        if (value.Length == 0 || string.Equals(value, "Window", StringComparison.Ordinal))
        {
            string heading = (title ?? "Dialog").Split(new[] { " · ", " — ", " - " }, StringSplitOptions.None)[0];
            value = heading.Trim();
        }
        string key = NormalizeKey(value);
        return key.Length == 0 ? "Dialog" : key;
    }

    private static string NormalizeKey(string value)
    {
        var characters = value.Trim().Select(character =>
            char.IsControl(character) || character is '/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|' or '·'
                ? ' ' : character).ToArray();
        string flattened = string.Join(' ', new string(characters).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return flattened.Length <= 120 ? flattened : flattened[..120].TrimEnd();
    }

    /// <summary>Creates a validated entry when dimensions are finite and positive.</summary>
    /// <param name="key">Stable dialog key.</param>
    /// <param name="width">Logical unscaled width.</param>
    /// <param name="height">Logical unscaled height.</param>
    /// <param name="left">Current left edge.</param>
    /// <param name="top">Current top edge.</param>
    /// <param name="hasPosition">True when left and top are usable screen coordinates.</param>
    /// <returns>Validated entry, or null.</returns>
    internal static DialogGeometryEntry? CreateEntry(string key, double width, double height, double left, double top, bool hasPosition)
    {
        if (!IsValidKey(key) || !double.IsFinite(width) || !double.IsFinite(height)) return null;
        double safeLeft = hasPosition && double.IsFinite(left) ? left : 0;
        double safeTop = hasPosition && double.IsFinite(top) ? top : 0;
        var entry = new DialogGeometryEntry(key, Math.Round(width, 2), Math.Round(height, 2),
            Math.Round(safeLeft, 2), Math.Round(safeTop, 2), hasPosition);
        return entry.IsValid ? entry : null;
    }

    /// <summary>Clamps saved or requested dimensions and location inside the current work area.</summary>
    /// <param name="saved">Remembered geometry, or null for first use.</param>
    /// <param name="area">Current monitor or owner work area in device-independent units.</param>
    /// <param name="requestedWidth">Current scaled width before restoring.</param>
    /// <param name="requestedHeight">Current scaled height before restoring.</param>
    /// <param name="minWidth">Minimum scaled width.</param>
    /// <param name="minHeight">Minimum scaled height.</param>
    /// <param name="maxWidth">Maximum scaled width, possibly infinity.</param>
    /// <param name="maxHeight">Maximum scaled height, possibly infinity.</param>
    /// <param name="scale">Current UI zoom factor applied to saved logical dimensions.</param>
    /// <returns>Usable placement fully inside the work area with the edge margin where space allows.</returns>
    internal static DialogPlacement Resolve(DialogGeometryEntry? saved, DialogWorkArea area,
        double requestedWidth, double requestedHeight, double minWidth, double minHeight,
        double maxWidth, double maxHeight, double scale)
    {
        if (!area.IsValid)
            area = new DialogWorkArea(0, 0, 1280, 720);
        double zoom = double.IsFinite(scale) && scale > 0 ? scale : 1;
        double usableWidth = Math.Max(1, area.Width - 2 * EdgeMargin);
        double usableHeight = Math.Max(1, area.Height - 2 * EdgeMargin);
        double width = ClampDimension(saved is { IsValid: true } ? saved.Width * zoom : requestedWidth * zoom,
            minWidth, maxWidth, usableWidth);
        double height = ClampDimension(saved is { IsValid: true } ? saved.Height * zoom : requestedHeight * zoom,
            minHeight, maxHeight, usableHeight);
        bool hasPosition = saved is { IsValid: true, HasPosition: true };
        if (hasPosition)
        {
            double minLeft = area.Left + EdgeMargin;
            double maxLeft = Math.Max(minLeft, area.Left + area.Width - EdgeMargin - width);
            double minTop = area.Top + EdgeMargin;
            double maxTop = Math.Max(minTop, area.Top + area.Height - EdgeMargin - height);
            double left = Math.Clamp(saved!.Left, minLeft, maxLeft);
            double top = Math.Clamp(saved.Top, minTop, maxTop);
            return new DialogPlacement(left, top, width, height, true, true);
        }
        double centeredLeft = area.Left + Math.Max(EdgeMargin, (area.Width - width) / 2);
        double centeredTop = area.Top + Math.Max(EdgeMargin, (area.Height - height) / 2);
        return new DialogPlacement(centeredLeft, centeredTop, width, height, false, saved is { IsValid: true });
    }

    private static double ClampDimension(double value, double minimum, double maximum, double available)
    {
        double safeAvailable = Math.Max(1, available);
        double upper = double.IsFinite(maximum) ? Math.Min(maximum, safeAvailable) : safeAvailable;
        upper = Math.Max(1, upper);
        double lower = Math.Min(Math.Max(1, minimum), upper);
        double requested = double.IsFinite(value) ? value : lower;
        return Math.Clamp(requested, lower, upper);
    }

    /// <summary>Compares geometry books explicitly because record equality keeps array references.</summary>
    /// <param name="left">First book.</param>
    /// <param name="right">Second book.</param>
    /// <returns>True when schema and ordered entries match exactly.</returns>
    internal static bool SameBook(DialogGeometryBook? left, DialogGeometryBook? right) =>
        left is not null && right is not null && left.SchemaVersion == right.SchemaVersion &&
        left.Entries is not null && right.Entries is not null && left.Entries.Length == right.Entries.Length &&
        left.Entries.Zip(right.Entries).All(pair => pair.First == pair.Second);

    /// <summary>Readable storage and reset summary without task titles.</summary>
    /// <param name="book">Geometry book to describe.</param>
    internal static string Summary(DialogGeometryBook? book)
    {
        int count = book is { IsValid: true } ? book.Entries.Length : 0;
        return count == 0
            ? "No remembered dialog sizes or positions. Dialogs use their centered defaults."
            : $"{count} remembered dialog layout(s). Off-screen or disconnected-display positions clamp to the current work area; reset returns all dialogs to centered defaults.";
    }
}
