using RogueTrader.GameData;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;

namespace RogueTrader.UnitTests;

/// <summary>Blast damage around a hit and the live gun swap. Positions and ship sizes are NEW test fixtures.</summary>
public sealed class WeaponBlastTests
{
    private static readonly WeaponDefinition Meson = Load("original_meson_cannon.json");
    private static readonly WeaponDefinition Torch = Load("original_fusion_torch.json");

    private static readonly WeaponDefinition Bomb = Load("original_plasma_bomb.json");

    private static WeaponDefinition Load(string file) =>
        GameCatalog.WeaponFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "weapons", file)));

    private static TargetDefinition Target(string id, float x, float y, float shield = 0) =>
        new() { Id = id, X = x, Y = y, Radius = 20, Hull = 50, Shield = shield };

    /// <summary>A ship at the origin facing +X fires one shot and the world runs until it is gone.</summary>
    private static WorldSimulation FireOnce(WeaponDefinition weapon, SectorDefinition sector)
    {
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1000 } };
        var world = new WorldSimulation(TestWorld.Catalog(ship, weapon, sector with { PlayerSpawn = new SpawnDefinition { Heading = 0 } }));
        world.Tick(new ShipInput(0, 0, true));
        Assert.Single(world.Projectiles);
        for (var i = 0; i < 600 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Empty(world.Projectiles);
        return world;
    }

    [Theory]
    [InlineData(0, 7)]
    [InlineData(30, 5)]
    [InlineData(60, 3)]
    [InlineData(60.1f, 0)]
    public void FalloffIsAStraightLineToTheOuterValue(float distance, float expected) =>
        Assert.Equal(expected, WeaponBlast.At(distance, 60, 7, 3), 0.0001f);

    [Fact]
    public void AStruckShipTakesTheFullHitOnce_AndANeighbourTakesTheFalloff()
    {
        // The shot stops where its edge touches the struck ship: x = 200 - 20 - 3 = 177.
        var world = FireOnce(Meson, new SectorDefinition { Targets = [Target("struck", 200, 0), Target("near", 177, 50), Target("far", 177, 81)] });
        Assert.Equal(50 - 7, world.Targets[0].Hull, 0.001f);
        Assert.Equal(50 - 5, world.Targets[1].Hull, 0.01f);  // 30 px from its edge: halfway from 7 to 3
        Assert.Equal(50, world.Targets[2].Hull);              // 61 px from its edge
        Assert.Equal("1084", world.Targets[1].LastDamageWeaponId);
        Assert.Equal(WorldSimulation.PlayerShipId, world.Targets[1].LastDamagedByShipId);
        Assert.Equal(world.Player.Definition.Defense.MaximumHull, world.Player.Hull);
    }

    [Fact]
    public void TheBlastDrainsAShieldBeforeItReachesTheHull()
    {
        var world = FireOnce(Meson, new SectorDefinition { Targets = [Target("struck", 200, 0), Target("near", 177, 50, shield: 500)] });
        Assert.Equal(500 - 175, world.Targets[1].Shield, 0.5f);
        Assert.Equal(50, world.Targets[1].Hull);
    }

    [Fact]
    public void AShotThatHitsARockStillHurtsShipsBesideIt()
    {
        var world = FireOnce(Meson with { Bounces = null }, new SectorDefinition
        {
            Asteroids = [new AsteroidDefinition { Id = "rock", X = 200, Y = 0, Radius = 20 }],
            Targets = [Target("near", 177, 50)],
        });
        Assert.Equal(45, world.Targets[0].Hull, 0.01f);
    }

    [Theory]
    [InlineData(0, 1.375f)] // no shield left: 4 - 3 * 14/16 at 14 px
    [InlineData(5, 0)]   // the drain ends at 10 px, so any shield left keeps the hull whole
    public void OutsideTheTorchsDrainRadiusOnlyAShieldlessShipIsHurt(float shield, float hullDamage)
    {
        var world = FireOnce(Torch, new SectorDefinition { Targets = [Target("struck", 200, 0), Target("near", 177, 34, shield)] });
        Assert.Equal(shield, world.Targets[1].Shield);
        Assert.Equal(50 - hullDamage, world.Targets[1].Hull, 0.01f);
    }

    [Fact]
    public void AShotWhoseLifeRunsOutVanishesWithoutABlast()
    {
        // The Torch flies 300 px in its 1.5 s, from 18 px ahead of the ship. The ship's edge is 10 px to the side of that point.
        var sector = new SectorDefinition { Targets = [Target("near", 318, 30)] };
        Assert.Equal(50, FireOnce(Torch, sector).Targets[0].Hull);
        // The same ship is hurt when a rock stops the shot there.
        var rock = FireOnce(Torch, sector with { Asteroids = [new AsteroidDefinition { Id = "rock", X = 330, Y = 0, Radius = 10 }] });
        Assert.True(rock.Targets[0].Hull < 50);
    }

    [Fact]
    public void ASwappedGunFiresFromTheNextShot_AndShotsInFlightKeepTheirOwn()
    {
        var world = new WorldSimulation(TestWorld.Catalog(new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1000 } }));
        world.Tick(new ShipInput(0, 0, true));
        var before = world.Player.Energy;
        world.ApplyPlayerWeapon(Meson);
        world.Tick(new ShipInput(0, 0, true));
        Assert.Single(world.Projectiles); // the delay after the last shot still runs
        for (var i = 0; i < 20; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.Equal(new[] { "plasma_cannon", "1084" }, world.Projectiles.Select(p => p.WeaponId));
        Assert.True(world.Player.Energy < before);
    }

    [Fact]
    public void ABlastWithNoTargetFilterHurtsTheFiringShip_AndAnEnemiesOnlyOneDoesNot()
    {
        // The rock's face is 40 px away and the ship's radius is 14, so the shot stops at x = 37, 23 px from the ship's edge.
        WorldSimulation Fire(WeaponDefinition weapon) => FireOnce(weapon with { Bounces = null }, new SectorDefinition { Asteroids = [new AsteroidDefinition { Id = "rock", X = 60, Y = 0, Radius = 20 }] });
        var expected = 7 - 4 * 23f / 60;
        var world = Fire(Meson);
        // This fixture hull has a separate shield, which takes the whole drain before any hull is lost.
        Assert.True(world.Player.Shield < world.Player.Definition.Defense.MaximumShield);
        Assert.Equal(WorldSimulation.PlayerShipId, world.Player.LastDamagedByShipId);
        Assert.Equal(world.Player.Definition.Defense.MaximumHull - expected, world.Player.Hull, 0.2f);
        Assert.Empty(world.Kills);
        var spared = Fire(Meson with { Blast = Meson.Blast! with { HurtsOwner = false } });
        Assert.Equal(spared.Player.Definition.Defense.MaximumHull, spared.Player.Hull);
        Assert.Equal(spared.Player.Definition.Defense.MaximumShield, spared.Player.Shield);
        Assert.False(Torch.Blast!.HurtsOwner); // damageMode 2
        Assert.True(Meson.Blast.HurtsOwner && Bomb.Blast!.HurtsOwner);
    }

    [Fact]
    public void ThePlayersOwnDestructionByTheirBombIsNoKill()
    {
        var ship = new ShipDefinition { Defense = new ShipDefense { MaximumHull = 5, MaximumShield = 0 }, Reactor = new ShipReactor { MaximumEnergy = 1000 } };
        var world = new WorldSimulation(TestWorld.Catalog(ship, sector: new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { Heading = 0 }, Asteroids = [new AsteroidDefinition { Id = "rock", X = 60, Y = 0, Radius = 20 }],
        }));
        world.ApplyPlayerBomb(Bomb);
        world.Tick(new ShipInput(0, 0, false, Bomb: true));
        TestWorld.Tick(world, 30);
        Assert.True(world.Player.IsDestroyed);
        Assert.Equal(0, world.DestroyedTargets);
        Assert.Empty(world.Kills);
    }

    [Fact]
    public void TheBombFiresOnItsOwnKeyAndDelay_BesideTheGun()
    {
        var world = new WorldSimulation(TestWorld.Catalog(new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 5000, EnergyRegenerationPerSecond = 0 } }));
        world.Tick(new ShipInput(0, 0, false, Bomb: true));
        Assert.Empty(world.Projectiles); // no projector fitted
        world.ApplyPlayerBomb(Bomb);
        for (var i = 0; i < 90; i++) world.Tick(new ShipInput(0, 0, true, Bomb: true));
        Assert.Equal(1, world.Projectiles.Count(p => p.WeaponId == Bomb.Id)); // one every 1.5 s
        Assert.Equal(8, world.Projectiles.Count(p => p.WeaponId == "plasma_cannon")); // one every 0.2 s
        world.Tick(new ShipInput(0, 0, false, Bomb: true));
        Assert.Equal(2, world.Projectiles.Count(p => p.WeaponId == Bomb.Id));
        Assert.Equal(5000 - 2 * 350 - 8 * 6, world.Player.Energy);
        world.ApplyPlayerBomb(null);
        TestWorld.Tick(world, 100, new ShipInput(0, 0, false, Bomb: true));
        Assert.Equal(10, world.ShotsFired);
    }

    [Fact]
    public void ARecordingKeepsTheBombKey()
    {
        ShipInput[] inputs = [new(1, 0, true, Bomb: true), new(0, -1, false, Hyper: true), new(0, 0, false, true, true, true)];
        Assert.Equal(inputs, SimulationRecording.FromBytes(new SimulationRecording(60, inputs, [], 0).ToBytes()).Inputs);
    }

    [Fact]
    public void AnInvalidBlastIsRefused()
    {
        Assert.Throws<ArgumentException>(() => TestWorld.Catalog(weapon: Meson with { Blast = new WeaponBlast() }));
        Assert.Throws<ArgumentException>(() => TestWorld.Catalog(weapon: Meson with { Blast = Meson.Blast! with { HullRadius = float.NaN } }));
        Assert.Throws<ArgumentException>(() => TestWorld.Catalog(weapon: Meson with { ShieldDrain = null }));
    }
}
