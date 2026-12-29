using System.Text.Json;
using Godot;

namespace RogueTrader.Client;

/// <summary>
/// The five type-9 (Parallax) background sprites of Rogue.lio — Jupiter, Mars, the LNebula2 nebula and two
/// moons — staged by scripts/original-assets/stage_background_art.py. Originals are never read here; only
/// the derived, git-ignored client/OriginalContent/background/ folder. Each sprite is drawn still, on its
/// first frame, at its raw LIO x/y in map pixels (no scaling), behind the placed level art. The raw f[10]
/// and f[19] values are kept in the staged data and shown as uninterpreted; no parallax, depth or
/// animation meaning is claimed for them.
/// </summary>
public sealed class OriginalBackgroundArt
{
    public sealed class BackgroundObject
    {
        public int Row { get; set; }
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int X { get; set; }
        public int Y { get; set; }
        public int F10 { get; set; }
        public string Group { get; set; } = "";
        public string Member { get; set; } = "";
        public int F19 { get; set; }
        public string Archive { get; set; } = "";
        public string Png { get; set; } = "";
        public int Width { get; set; }
        public int Height { get; set; }
        public int RowCount { get; set; }
        public int ColumnCount { get; set; }
        public int FrameCount { get; set; }
        public int AnimationTime { get; set; }
    }

    private sealed class Document
    {
        public int SchemaVersion { get; set; }
        public string CanonicalCommit { get; set; } = "";
        public List<BackgroundObject> Objects { get; set; } = [];
    }

    private const string CanonicalCommit = "eb1514eaae7f9b9425307d9cc043c74ecdd15e35";
    private const int SchemaVersion = 1;
    private const string ResourceRoot = "res://OriginalContent/background/";

    private readonly Texture2D[] _textures;
    public IReadOnlyList<BackgroundObject> Objects { get; }
    public int Count => Objects.Count;

    private OriginalBackgroundArt(Document document, Func<string, Texture2D?> load)
    {
        if (document.SchemaVersion != SchemaVersion || document.CanonicalCommit != CanonicalCommit ||
            document.Objects is not { Count: > 0 })
            throw new InvalidOperationException("Original background art schema or canonical commit mismatch; re-run stage_background_art.py.");
        for (var i = 0; i < document.Objects.Count; i++)
        {
            var sprite = document.Objects[i];
            if (sprite is null || string.IsNullOrWhiteSpace(sprite.Name) || sprite.Width <= 0 || sprite.Height <= 0 ||
                sprite.RowCount <= 0 || sprite.ColumnCount <= 0 || sprite.FrameCount <= 0 ||
                sprite.FrameCount > (long)sprite.RowCount * sprite.ColumnCount ||
                (i > 0 && sprite.Row <= document.Objects[i - 1].Row))
                throw new InvalidOperationException($"Invalid original background object at index {i}: {sprite?.Name}");
        }
        Objects = document.Objects;
        _textures = new Texture2D[Objects.Count];
        for (var i = 0; i < Objects.Count; i++) _textures[i] = LoadTexture(Objects[i], load);
    }

    public static OriginalBackgroundArt Parse(string json, Func<string, Texture2D?> load)
    {
        var document = JsonSerializer.Deserialize<Document>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid original background art JSON.");
        return new OriginalBackgroundArt(document, load);
    }

    /// <summary>Null when the art is not staged: the game starts and draws no background objects.</summary>
    public static OriginalBackgroundArt? LoadIfAvailable()
    {
        var path = ResourceRoot + "background.json";
        if (!Godot.FileAccess.FileExists(path))
        {
            GD.Print("BACKGROUND_OBJECTS: 0");
            return null;
        }
        try
        {
            var art = Parse(Godot.FileAccess.GetFileAsString(path),
                png => ResourceLoader.Exists(ResourceRoot + png) ? GD.Load(ResourceRoot + png) as Texture2D : null);
            GD.Print($"BACKGROUND_OBJECTS: {art.Count}");
            return art;
        }
        catch (Exception exception) when (exception is InvalidOperationException or JsonException)
        {
            GD.PushWarning($"Original background art not used: {exception.Message}");
            GD.Print("BACKGROUND_OBJECTS: 0");
            return null;
        }
    }

    /// <summary>Indices of the objects whose cell can overlap <paramref name="view"/>, in LIO row order.</summary>
    public List<int> Visible(Rect2 view)
    {
        var result = new List<int>();
        for (var i = 0; i < Objects.Count; i++)
        {
            var sprite = Objects[i];
            if (view.Intersects(new Rect2(sprite.X, sprite.Y, sprite.Width, sprite.Height))) result.Add(i);
        }
        return result;
    }

    /// <summary>Draws one background object on its first frame at its raw LIO position.</summary>
    public void Draw(CanvasItem canvas, int index)
    {
        var sprite = Objects[index];
        canvas.DrawTextureRectRegion(_textures[index], new Rect2(sprite.X, sprite.Y, sprite.Width, sprite.Height),
            new Rect2(0, 0, sprite.Width, sprite.Height));
    }

    private static Texture2D LoadTexture(BackgroundObject sprite, Func<string, Texture2D?> load)
    {
        var relative = sprite.Png;
        if (string.IsNullOrWhiteSpace(relative) || relative.Contains('\\') || relative.Contains(':') || relative.StartsWith('/') ||
            relative.Split('/').Any(part => part is "" or "." or ".."))
            throw new InvalidOperationException($"Unsafe original resource path: {relative}");
        var texture = load(relative)
            ?? throw new InvalidOperationException($"Missing original texture: {relative}. Run stage_background_art.py and import.");
        if (texture.GetWidth() != (long)sprite.Width * sprite.ColumnCount || texture.GetHeight() != (long)sprite.Height * sprite.RowCount)
            throw new InvalidOperationException($"Original background atlas dimensions changed: {relative}.");
        return texture;
    }
}
