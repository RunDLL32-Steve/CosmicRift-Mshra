using System.Text.Json;
using Godot;

namespace RogueTrader.Client;

/// <summary>
/// The original shot, trail, mine, engine and explosion sprites staged by scripts/original-assets/stage_shot_art.py, already in the
/// colours each ITM and VEH record asks for. Originals are never read here; only the derived, git-ignored
/// client/OriginalContent/shots/ folder.
/// </summary>
public sealed class OriginalShotArt
{
    private const string CanonicalCommit = "eb1514eaae7f9b9425307d9cc043c74ecdd15e35";
    private const int SchemaVersion = 1;
    private const string ResourceRoot = "res://OriginalContent/shots/";

    private sealed class Sheet
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public int RowCount { get; set; }
        public int ColumnCount { get; set; }
        /// <summary>One row per direction, row 0 up and clockwise, as for the ships.</summary>
        public bool Directional { get; set; }
        public int AnimationTime { get; set; }
    }

    private sealed class Reference
    {
        public string Png { get; set; } = "";
        public int AnimationTime { get; set; }
    }

    private sealed class ItemRecord
    {
        public Reference? Shot { get; set; }
        public Reference? Trail { get; set; }
        public Reference? Explosion { get; set; }
        public int TrailDelay { get; set; }
    }

    private sealed class ShipRecord
    {
        public Reference? Death { get; set; }
        public Reference? Thrust { get; set; }
        public int ThrustX { get; set; }
        public int ThrustY { get; set; }
        public int ThrustDelay { get; set; }
    }

    private sealed class Document
    {
        public int SchemaVersion { get; set; }
        public string CanonicalCommit { get; set; } = "";
        public Dictionary<string, Sheet> Sprites { get; set; } = [];
        public Dictionary<string, ItemRecord> Items { get; set; } = [];
        public Dictionary<string, ShipRecord> Ships { get; set; } = [];
    }

    /// <summary>A sprite as one record uses it.</summary>
    public sealed class Picture
    {
        private readonly Texture2D _texture;
        private readonly Vector2 _cell;
        private readonly int _rows, _columns, _frameMilliseconds;

        internal Picture(Texture2D texture, Vector2 cell, int rows, int columns, bool directional, int frameMilliseconds)
        {
            (_texture, _cell, _rows, _columns, _frameMilliseconds) = (texture, cell, rows, columns, frameMilliseconds);
            Directional = directional;
        }

        public bool Directional { get; }
        /// <summary>How long the frames last once through.</summary>
        public double DurationMilliseconds => _columns * (double)_frameMilliseconds;

        /// <summary>Draws the frame of <paramref name="ageMilliseconds"/> centred on a point; the animation repeats.</summary>
        public void Draw(CanvasItem canvas, Vector2 centre, float heading, double ageMilliseconds)
        {
            var row = Directional ? OriginalSpriteLibrary.DirectionRow(heading, _rows) : 0;
            var column = OriginalLevelArt.FrameAt(_columns, _frameMilliseconds, 0, ageMilliseconds);
            canvas.DrawTextureRectRegion(_texture, new Rect2(centre - _cell / 2, _cell), new Rect2(new Vector2(column, row) * _cell, _cell));
        }
    }

    /// <summary>What an item looks like in flight. A puff of the trail is left every <paramref name="TrailMilliseconds"/>.</summary>
    public sealed record Item(Picture? Shot, Picture? Trail, Picture? Explosion, double TrailMilliseconds);

    /// <summary>What a ship looks like when it is destroyed, and its engine trail: how far back and to each side of its centre the engines are.</summary>
    public sealed record Ship(Picture? Death, Picture? Thrust, float ThrustSide, float ThrustBack, double ThrustMilliseconds);

    private readonly Dictionary<string, Item> _items = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ship> _ships = new(StringComparer.Ordinal);

    private OriginalShotArt(Document document, Func<string, Texture2D?> load)
    {
        if (document.SchemaVersion != SchemaVersion || document.CanonicalCommit != CanonicalCommit)
            throw new InvalidOperationException("Original shot art schema or canonical commit mismatch; re-run stage_shot_art.py.");
        var textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        foreach (var (png, sheet) in document.Sprites)
        {
            if (string.IsNullOrWhiteSpace(png) || png.Contains('\\') || png.Contains(':') || png.StartsWith('/') || png.Split('/').Any(part => part is "" or "." or ".."))
                throw new InvalidOperationException($"Unsafe original resource path: {png}");
            if (sheet.Width <= 0 || sheet.Height <= 0 || sheet.RowCount <= 0 || sheet.ColumnCount <= 0 || sheet.AnimationTime < 0)
                throw new InvalidOperationException($"Invalid original sprite layout: {png}");
            var texture = load(png) ?? throw new InvalidOperationException($"Missing original texture: {png}. Run stage_shot_art.py and import.");
            if (texture.GetWidth() != sheet.Width * sheet.ColumnCount || texture.GetHeight() != sheet.Height * sheet.RowCount)
                throw new InvalidOperationException($"Original atlas dimensions changed: {png}.");
            textures.Add(png, texture);
        }
        Picture? Use(Reference? reference)
        {
            if (reference is null) return null;
            if (!document.Sprites.TryGetValue(reference.Png, out var sheet)) throw new InvalidOperationException($"A record names an unknown sprite: {reference.Png}");
            var time = reference.AnimationTime > 0 ? reference.AnimationTime : sheet.AnimationTime;
            // Two sprites give no time at all, neither in the record nor of their own (NEW: 50 ms a frame).
            return new Picture(textures[reference.Png], new Vector2(sheet.Width, sheet.Height), sheet.RowCount, sheet.ColumnCount, sheet.Directional, time > 0 ? time : 50);
        }
        foreach (var (id, item) in document.Items)
            _items.Add(id, new Item(Use(item.Shot), Use(item.Trail), Use(item.Explosion), item.TrailDelay * 10));
        foreach (var (id, ship) in document.Ships)
            _ships.Add(id, new Ship(Use(ship.Death), Use(ship.Thrust), ship.ThrustX, ship.ThrustY, ship.ThrustDelay * 10));
    }

    public Item? ForItem(string itemId) => _items.GetValueOrDefault(itemId);
    public Ship? ForShip(string hullId) => _ships.GetValueOrDefault(hullId);

    public static OriginalShotArt Parse(string json, Func<string, Texture2D?> load) =>
        new(JsonSerializer.Deserialize<Document>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid original shot art JSON."), load);

    /// <summary>Null when the art is not staged: shots and explosions keep their NEW shapes.</summary>
    public static OriginalShotArt? LoadIfAvailable()
    {
        const string path = ResourceRoot + "shots.json";
        if (!Godot.FileAccess.FileExists(path)) return null;
        try
        {
            var art = Parse(Godot.FileAccess.GetFileAsString(path), png => ResourceLoader.Exists(ResourceRoot + png) ? GD.Load(ResourceRoot + png) as Texture2D : null);
            GD.Print($"ORIGINAL_SHOT_ART_PASS: {art._items.Count} items; {art._ships.Count} ships.");
            return art;
        }
        catch (Exception exception) when (exception is InvalidOperationException or JsonException)
        {
            GD.PushWarning($"Original shot art not used: {exception.Message}");
            return null;
        }
    }
}
