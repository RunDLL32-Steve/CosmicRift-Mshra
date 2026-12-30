using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class NpcShipFiringTests
{
    private sealed class ScriptedController(ShipInput input) : IShipController
    {
        public ShipInput Think(AiWorldView view) => input;
    }

    private static ShipState Ship(GameCatalog catalog, string id, float x, WeaponDefinition? weapon = null) =>
        new(id, catalog.Ship, weapon ?? catalog.Weapon, new Vector2(x, 0), 0);

    private static WorldSimulation World(GameCatalog catalog, ShipState npc) =>
        new(catalog, npcShips: [new NpcShipSlot("pirates", npc, new ScriptedController(new ShipInput(0, 0, true)))]);

    [Fact]
    public void FiringControllerLaunchesProjectileOwnedByNpcAndChargesEnergy()
    {
        var catalog = TestWorld.Catalog();
        var npc = Ship(catalog, "npc1", 100);
        var world = World(catalog, npc);
        world.Tick(default);

        Assert.Equal(1, world.ShotsFired);
        var projectile = Assert.Single(world.Projectiles);
        Assert.Equal("npc1", projectile.OwnerShipId);
        Assert.Equal(catalog.Weapon.Id, projectile.WeaponId);
        Assert.Equal(new Vector2(700, 0), projectile.Velocity);
        // Muzzle is ship radius + projectile radius + 1 ahead (100 + 14 + 3 + 1 = 118), then one tick of flight.
        TestWorld.Near(new Vector2(118 + 700f / 60f, 0), projectile.Position);
        Assert.Equal(94f, npc.Energy); // full 100, minus the default weapon's 6 energy cost
        Assert.Equal(13, npc.NextFireTick); // tick 1 + ceil(0.2s * 60)
    }

    [Fact]
    public void FiringAgainBeforeCooldownProducesNoSecondProjectile()
    {
        var catalog = TestWorld.Catalog();
        var npc = Ship(catalog, "npc1", 100);
        var world = World(catalog, npc);
        world.Tick(default);
        for (var i = 0; i < 11; i++) world.Tick(default); // ticks 2..12: still inside the cooldown
        Assert.Equal(1, world.ShotsFired);
        Assert.Equal(13, npc.NextFireTick);
        world.Tick(default); // tick 13: the cooldown has run out
        Assert.Equal(2, world.ShotsFired);
        Assert.Equal(25, npc.NextFireTick);
    }

    [Fact]
    public void InsufficientEnergyFiresNothing()
    {
        var catalog = TestWorld.Catalog();
        var npc = Ship(catalog, "npc1", 100);
        npc.Energy = 5; // below the default weapon's 6 cost, even after one tick of recharge
        var world = World(catalog, npc);
        world.Tick(default);
        Assert.Equal(0, world.ShotsFired);
        Assert.Empty(world.Projectiles);
        Assert.Equal(0, npc.NextFireTick);
        Assert.True(npc.Energy >= 0 && npc.Energy < 6);
    }

    [Fact]
    public void FireOffUntilRefusesShot()
    {
        var catalog = TestWorld.Catalog();
        var npc = Ship(catalog, "npc1", 100);
        npc.FireOffUntil = 10;
        var world = World(catalog, npc);
        world.Tick(default);
        Assert.Equal(0, world.ShotsFired);
        Assert.Empty(world.Projectiles);
        Assert.Equal(100f, npc.Energy);
        Assert.Equal(0, npc.NextFireTick);
    }

    [Fact]
    public void ClipWithoutShotReadyRefusesShot()
    {
        var catalog = TestWorld.Catalog(weapon: new WeaponDefinition { CooldownSeconds = 0.1f, Clip = new WeaponClip(1, 1f) });
        var npc = Ship(catalog, "npc1", 100);
        var world = World(catalog, npc);
        world.Tick(default); // first shot spends the one-shot clip
        Assert.Equal(1, world.ShotsFired);
        for (var i = 0; i < 6; i++) world.Tick(default); // ticks 2..7: cooldown (6 ticks) is out, clip is not
        Assert.Equal(1, world.ShotsFired);
        for (var i = 0; i < 54; i++) world.Tick(default); // ticks 8..61: the clip refills at tick 61
        Assert.Equal(2, world.ShotsFired);
    }

    [Fact]
    public void AmmoWeaponLeavesPlayerCargoUnchanged()
    {
        var catalog = TestWorld.Catalog(weapon: new WeaponDefinition { Ammo = new WeaponAmmo("rounds", 3) });
        var npc = Ship(catalog, "npc1", 100);
        var cargo = new CargoCatalog(1000, [new CargoItemDefinition("rounds", 1)]);
        var world = new WorldSimulation(catalog, cargo: cargo, initialCargo: [new KeyValuePair<string, int>("rounds", 10)],
            npcShips: [new NpcShipSlot("pirates", npc, new ScriptedController(new ShipInput(0, 0, true)))]);
        world.Tick(default);
        Assert.Equal(1, world.ShotsFired);
        Assert.Equal(10, world.Cargo.Quantity("rounds"));
        Assert.Equal(94f, npc.Energy);
    }

    [Fact]
    public void NpcInASafeZoneFiresNothing()
    {
        var rules = Enumerable.Repeat(TerrainRule.Open, SectorMap.TerrainCount).ToArray();
        rules[9] = new TerrainRule(Safety: true, DeleteLiveWeapons: false, EnergyRate: 0);
        var tiles = new byte[40 * 40];
        for (var y = 0; y < 40; y++)
        for (var x = 0; x < 40; x++)
            tiles[y * 40 + x] = (byte)(x < 10 ? 9 : 0);
        var map = new SectorMap(40, 40, tiles, [720, .. Enumerable.Repeat(120, 15)], terrainRules: rules);
        var catalog = TestWorld.Catalog();
        var npc = new ShipState("npc1", catalog.Ship, catalog.Weapon, new Vector2(80, 320), 0);
        var world = new WorldSimulation(catalog, map: map,
            npcShips: [new NpcShipSlot("pirates", npc, new ScriptedController(new ShipInput(0, 0, true)))]);
        Assert.True(map.IsSafeAt(npc.Position));
        world.Tick(default);
        Assert.Equal(0, world.ShotsFired);
        Assert.Empty(world.Projectiles);
        Assert.Equal(100f, npc.Energy);
        Assert.Equal(0, npc.NextFireTick);
    }

    [Fact]
    public void WorldWithoutNpcSlotsMatchesBaselineTickForTick()
    {
        var catalog = TestWorld.Catalog();
        var baseline = new WorldSimulation(catalog);
        var empty = new WorldSimulation(catalog, npcShips: []);
        for (var i = 0; i < 5; i++)
        {
            var input = new ShipInput(1, 0.1f, i % 2 == 0);
            baseline.Tick(input);
            empty.Tick(input);
        }
        TestWorld.SameWorld(baseline, empty);
    }
}
