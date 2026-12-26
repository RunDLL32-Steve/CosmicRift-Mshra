using System.Text.Json;
using Godot;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.Client;

/// <summary>Checks the trails and explosions with blank generated sprites, so it runs where the original art is not staged. It flies its own world.</summary>
public static class ClientShotArtSmokeTest
{
    public static bool Run(GameCatalog catalog)
    {
        try
        {
            var art = Generated(catalog.Weapon.Id, catalog.Ship.Id);
            Require(art.ForItem(catalog.Weapon.Id)!.Trail!.DurationMilliseconds == 200, "The record's own frame time must win over the sprite's.");

            // Engines: two of them leave a puff each every 100 ms, and a puff lasts 200 ms.
            var world = World(catalog, 5000);
            var effects = new ShotEffects(art);
            for (var tick = 0; tick < 30; tick++) Step(world, effects, new ShipInput(1, 0, false));
            Require(effects.Trails == 4, $"Two engines must keep two puffs each, got {effects.Trails}.");
            for (var tick = 0; tick < 13; tick++) Step(world, effects, default);
            Require(effects.Trails == 0, "Engine puffs must end after their frames.");

            // One shot: a puff every 50 ms along its way, then one explosion and the target's own.
            world = World(catalog, 200);
            Step(world, effects, new ShipInput(0, 0, true));
            for (var tick = 0; tick < 12; tick++) Step(world, effects, default);
            Require(effects.Trails is 3 or 4 && effects.Explosions == 0, $"A shot must leave a puff every 50 ms for 200 ms, got {effects.Trails}.");
            for (var tick = 0; tick < 600 && !world.Targets[0].IsDestroyed; tick++) Step(world, effects, default);
            Require(world.Targets[0].IsDestroyed && effects.Explosions == 2, $"The shot and the ship it destroys must both explode, got {effects.Explosions}.");
            for (var tick = 0; tick < 13; tick++) Step(world, effects, default);
            Require(effects.Explosions == 0, "An explosion must play once.");
            GD.Print("SHOT_ART_SMOKE_PASS: engine and shot trails, explosions and their frame times verified.");
            return true;
        }
        catch (Exception exception)
        {
            GD.PushError($"SHOT_ART_SMOKE_FAILED: {exception.Message}");
            return false;
        }
    }

    /// <summary>One blank sprite of four frames for the weapon's trail and explosion and the ship's engine and death.</summary>
    internal static OriginalShotArt Generated(string weapon, string hull)
    {
        var picture = new { png = "a/b.png", animationTime = 50 };
        var json = JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            canonicalCommit = OriginalSounds.CanonicalCommit,
            sprites = new Dictionary<string, object> { ["a/b.png"] = new { width = 4, height = 4, rowCount = 1, columnCount = 4, directional = false, animationTime = 100 } },
            items = new Dictionary<string, object> { [weapon] = new { trail = picture, explosion = picture, trailDelay = 5 } },
            ships = new Dictionary<string, object> { [hull] = new { death = picture, thrust = picture, thrustX = 6, thrustY = 10, thrustDelay = 10 } },
        });
        return OriginalShotArt.Parse(json, _ => ImageTexture.CreateFromImage(Image.CreateEmpty(16, 4, false, Image.Format.Rgba8)));
    }

    private static void Step(WorldSimulation world, ShotEffects effects, ShipInput input)
    {
        world.Tick(input);
        effects.AfterTick(world, input);
    }

    /// <summary>Open space with one weak target straight ahead.</summary>
    private static WorldSimulation World(GameCatalog catalog, float distance) => new(new GameCatalog(catalog.Ship, catalog.Weapon, new SectorDefinition
    {
        PlayerSpawn = new SpawnDefinition { X = 0, Y = 0, Heading = 0 },
        Targets = [new TargetDefinition { Id = "target", X = distance, Y = 0, Radius = 20, Hull = 1, Shield = 0 }]
    }));

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
