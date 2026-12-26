using System.Text.Json;
using Godot;

namespace RogueTrader.Client;

/// <summary>Checks which atlas each placed map sprite uses, with blank generated sprites, so it runs where the original art is not staged.</summary>
public static class ClientLevelArtSmokeTest
{
    public static bool Run()
    {
        try
        {
            var textures = new Dictionary<string, Texture2D>();
            Texture2D Load(string png) => textures.TryGetValue(png, out var known) ? known
                : textures[png] = ImageTexture.CreateFromImage(Image.CreateEmpty(4, 4, false, Image.Format.Rgba8));

            var art = OriginalLevelArt.Parse(Level(withRecolour: true), Load);
            Require(art.TextureOf(0) == textures["a/wall.png"], "A sprite without a hue must keep its original colours.");
            Require(art.TextureOf(1) == textures["a/wall_h45_s0.png"], "A sprite with a hue must use the atlas in that colour.");
            var refused = false;
            try { OriginalLevelArt.Parse(Level(withRecolour: false), Load); }
            catch (InvalidOperationException) { refused = true; }
            Require(refused, "A hue without its atlas must be refused.");
            GD.Print("LEVEL_ART_SMOKE_PASS: placed sprites use the atlas of their hue.");
            return true;
        }
        catch (Exception exception)
        {
            GD.PushError($"LEVEL_ART_SMOKE_FAILED: {exception.Message}");
            return false;
        }
    }

    /// <summary>One wall sprite placed twice: as it is, and with hue 45.</summary>
    private static string Level(bool withRecolour) => JsonSerializer.Serialize(new
    {
        schemaVersion = 5,
        canonicalCommit = OriginalSounds.CanonicalCommit,
        objects = new[] { new { index = 0, png = "a/wall.png", width = 4, height = 4, rowCount = 1, columnCount = 1, frameCount = 1 } },
        recolours = withRecolour ? new object[] { new { @object = 0, hue = 45, saturation = 0, png = "a/wall_h45_s0.png" } } : [],
        minerals = Array.Empty<object>(),
        entityStride = 19,
        entities = new int[19].Concat(new int[19].Select((_, field) => field == 11 ? 45 : 0)).ToArray(),
    });

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
