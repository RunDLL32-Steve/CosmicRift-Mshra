using System.Text.Json;

namespace RogueTrader.OriginalData;

/// <summary>
/// The derived <c>background.json</c> written by <c>scripts/original-assets/stage_background_art.py</c> for the five
/// type-9 (Parallax) rows of Rogue.lio (RT-F066). Pure JSON validation only: no Godot types and no original bytes are
/// read here, so the staged document can be unit-tested without running the Python staging script. <c>F10</c> and the
/// raw <c>F19</c> values are kept verbatim; their meaning is not claimed. Throws <see cref="InvalidOperationException"/>
/// (or <see cref="JsonException"/> for malformed JSON) when the document is not the staged schema/commit, so the
/// client falls back to drawing no background objects.
/// </summary>
public sealed class OriginalBackgroundDocument
{
    public sealed class BackgroundObject
    {
        public int Row { get; set; }
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int F10 { get; set; }
        public string Group { get; set; } = "";
        public string Member { get; set; } = "";
        public int F19 { get; set; }
        public string Archive { get; set; } = "";
        public string Png { get; set; } = "";
        public string PngSha256 { get; set; } = "";
        public int RowCount { get; set; }
        public int ColumnCount { get; set; }
        public int FrameCount { get; set; }
        public int AnimationTime { get; set; }

        /// <summary>Atlas pixel size implied by the cell size and grid: width x ColumnCount by height x RowCount.</summary>
        public (long Width, long Height) AtlasSize => ((long)Width * ColumnCount, (long)Height * RowCount);
    }

    public const int SchemaVersion = 1;
    public const string CanonicalCommit = "eb1514eaae7f9b9425307d9cc043c74ecdd15e35";

    public int SchemaVersionValue { get; }
    public string CanonicalCommitValue { get; }
    public IReadOnlyList<BackgroundObject> Objects { get; }
    public int Count => Objects.Count;

    private OriginalBackgroundDocument(int schemaVersion, string canonicalCommit, List<BackgroundObject> objects)
    {
        SchemaVersionValue = schemaVersion;
        CanonicalCommitValue = canonicalCommit;
        Objects = objects;
    }

    public static OriginalBackgroundDocument Parse(string json)
    {
        var raw = JsonSerializer.Deserialize<RawDocument>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid original background art JSON.");
        if (raw.SchemaVersion != SchemaVersion || raw.CanonicalCommit != CanonicalCommit || raw.Objects is not { Count: > 0 })
            throw new InvalidOperationException("Original background art schema or canonical commit mismatch; re-run stage_background_art.py.");
        for (var i = 0; i < raw.Objects.Count; i++)
        {
            var sprite = raw.Objects[i];
            if (sprite is null || string.IsNullOrWhiteSpace(sprite.Name) || sprite.Width <= 0 || sprite.Height <= 0 ||
                sprite.RowCount <= 0 || sprite.ColumnCount <= 0 || sprite.FrameCount <= 0 ||
                sprite.FrameCount > (long)sprite.RowCount * sprite.ColumnCount ||
                (i > 0 && sprite.Row <= raw.Objects[i - 1].Row) || !IsSafeRelativePath(sprite.Png))
                throw new InvalidOperationException($"Invalid original background object at index {i}: {sprite?.Name}");
        }
        return new OriginalBackgroundDocument(raw.SchemaVersion, raw.CanonicalCommit, raw.Objects);
    }

    /// <summary>A staged PNG reference must stay a plain relative path inside the background folder.</summary>
    public static bool IsSafeRelativePath(string? relative) =>
        !string.IsNullOrWhiteSpace(relative) && !relative.Contains('\\') && !relative.Contains(':') &&
        !relative.StartsWith('/') && relative.Split('/').All(part => part is not ("" or "." or ".."));

    /// <summary>Whether a loaded atlas texture has exactly the pixel size the staged cell/grid implies.</summary>
    public static bool HasAtlasSize(BackgroundObject sprite, int textureWidth, int textureHeight)
    {
        var (width, height) = sprite.AtlasSize;
        return textureWidth == width && textureHeight == height;
    }

    private sealed class RawDocument
    {
        public int SchemaVersion { get; set; }
        public string CanonicalCommit { get; set; } = "";
        public List<BackgroundObject> Objects { get; set; } = [];
    }
}
