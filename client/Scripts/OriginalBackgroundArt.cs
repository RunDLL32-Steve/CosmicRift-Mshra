using System.Text.Json;
using Godot;
using RogueTrader.OriginalData;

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
    private const string ResourceRoot = "res://OriginalContent/background/";

    private readonly Texture2D[] _textures;
    public IReadOnlyList<OriginalBackgroundDocument.BackgroundObject> Objects { get; }
    public int Count => Objects.Count;

    private OriginalBackgroundArt(OriginalBackgroundDocument document, Func<string, Texture2D?> load)
    {
        var objects = new List<OriginalBackgroundDocument.BackgroundObject>();
        var textures = new List<Texture2D>();
        foreach (var sprite in document.Objects)
        {
            try
            {
                textures.Add(LoadTexture(sprite, load));
                objects.Add(sprite);
            }
            catch (InvalidOperationException exception)
            {
                GD.PushWarning($"Original background object omitted: {exception.Message}");
            }
        }
        Objects = objects;
        _textures = textures.ToArray();
    }

    /// <summary>Validates the staged document (shared pure parser) and loads each atlas texture.</summary>
    public static OriginalBackgroundArt Parse(string json, Func<string, Texture2D?> load) =>
        new(OriginalBackgroundDocument.Parse(json), load);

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
    public List<int> Visible(Rect2 view) =>
        OriginalBackgroundDocument.VisibleIndices(Objects, view.Position.X, view.Position.Y, view.Size.X, view.Size.Y);

    /// <summary>Draws one background object on its first frame at its raw LIO position.</summary>
    public void Draw(CanvasItem canvas, int index)
    {
        var sprite = Objects[index];
        var (destX, destY, destWidth, destHeight) = sprite.Destination;
        var (sourceX, sourceY, sourceWidth, sourceHeight) = sprite.FirstFrameSource;
        canvas.DrawTextureRectRegion(_textures[index], new Rect2(destX, destY, destWidth, destHeight),
            new Rect2(sourceX, sourceY, sourceWidth, sourceHeight));
    }

    private static Texture2D LoadTexture(OriginalBackgroundDocument.BackgroundObject sprite, Func<string, Texture2D?> load)
    {
        var relative = sprite.Png;
        if (!OriginalBackgroundDocument.IsSafeRelativePath(relative))
            throw new InvalidOperationException($"Unsafe original resource path: {relative}");
        var texture = load(relative)
            ?? throw new InvalidOperationException($"Missing original texture: {relative}. Run stage_background_art.py and import.");
        if (!OriginalBackgroundDocument.HasAtlasSize(sprite, texture.GetWidth(), texture.GetHeight()))
            throw new InvalidOperationException($"Original background atlas dimensions changed: {relative}.");
        return texture;
    }
}
