using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind352Bya74f0beb2
{
    private const string BlackoutBomb = "1074";
    private const float ShipRadius = 14, TargetRadius = 20;

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));

    private static readonly ShipInput Bomb = new(0, 0, false, Bomb: true);

    private static ShipDefinition Ship(float maxEnergy = 5000, float recharge = 60, bool energyShield = true) => new()
    {
        Radius = ShipRadius,
        Reactor = new ShipReactor { MaximumEnergy = maxEnergy, EnergyRegenerationPerSecond = recharge },
        Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = energyShield },
    };

    private static TargetDefinition Target(string id, float x, float y, float hull = 500, float shield = 0) =>
        new() { Id = id, X = x, Y = y, Radius = TargetRadius, Hull = hull, Shield = shield };

    private static AsteroidDefinition Rock(float x, float y = 200) => new() { Id = "rock", X = x, Y = y, Radius = 20 };

    private static WorldSimulation World(WeaponDefinition bomb, ShipDefinition? ship = null, AsteroidDefinition? asteroid = null, params TargetDefinition[] targets)
    {
        var sector = new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = 200, Y = 200, Heading = 0 },
            Targets = targets,
            Asteroids = asteroid is null ? [] : [asteroid],
        };
        var world = new WorldSimulation(TestWorld.Catalog(ship ?? Ship(), null, sector), Station.CreateCargoCatalog(100_000));
        world.ApplyPlayerBomb(bomb);
        return world;
    }

    private static Vector2 FireAndExplode(WorldSimulation world)
    {
        world.Tick(Bomb);
        var shot = world.Projectiles[^1];
        for (var i = 0; i < 1300 && world.Projectiles.Contains(shot); i++) world.Tick(default);
        Assert.DoesNotContain(shot, world.Projectiles);
        return shot.Position;
    }

    private static (long Recharge, long Fire, long Thrust, long Turn) OffUntil(ShipState ship) =>
        (ship.RechargeOffUntil, ship.FireOffUntil, ship.ThrustOffUntil, ship.TurnOffUntil);

    private static Vector2 ProbeExplosionPoint()
    {
        var probe = World(Weapon(BlackoutBomb), asteroid: Rock(700));
        return FireAndExplode(probe);
    }

    [Fact]
    public void DirectHitOnShieldedTargetDrainsShieldOnly()
    {
        var world = World(Weapon(BlackoutBomb), targets: Target("t", 500, 200, shield: 2000));
        FireAndExplode(world);
        Assert.Equal(950, world.Targets[0].Shield, 0.001f);
        Assert.Equal(500, world.Targets[0].Hull, 0.001f);
    }

    [Fact]
    public void DirectHitThatEmptiesShieldAlsoHurtsHull()
    {
        var world = World(Weapon(BlackoutBomb), targets: Target("t", 500, 200, shield: 500));
        FireAndExplode(world);
        Assert.Equal(0, world.Targets[0].Shield, 0.001f);
        Assert.Equal(496, world.Targets[0].Hull, 0.001f);
    }

    [Fact]
    public void BlastFalloffIsLinearFromEdgeToOuterAndZeroBeyond()
    {
        Assert.Equal(525, WeaponBlast.At(50, 100, 1050, 0), 0.001f);
        Assert.Equal(2.5f, WeaponBlast.At(50, 100, 4, 1), 0.001f);
        Assert.Equal(1, WeaponBlast.At(100, 100, 4, 1), 0.001f);
        Assert.Equal(0, WeaponBlast.At(100, 100, 1050, 0), 0.001f);
        Assert.Equal(0, WeaponBlast.At(MathF.BitIncrement(100f), 100, 4, 1), 0.001f);
    }

    [Fact]
    public void RockCaughtBlastAtEdge50HurtsBareTargetByTwoAndHalf()
    {
        var at = ProbeExplosionPoint();
        var world = World(Weapon(BlackoutBomb), asteroid: Rock(700), targets: Target("t", at.X, at.Y + TargetRadius + 50));
        Assert.Equal(at, FireAndExplode(world));
        Assert.Equal(497.5f, world.Targets[0].Hull, 0.001f);
        Assert.Equal(0, world.Targets[0].Shield, 0.001f);
    }

    [Fact]
    public void RockCaughtBlastAtEdge50DrainsShieldedTargetOnly()
    {
        var at = ProbeExplosionPoint();
        var world = World(Weapon(BlackoutBomb), asteroid: Rock(700), targets: Target("t", at.X, at.Y + TargetRadius + 50, shield: 2000));
        Assert.Equal(at, FireAndExplode(world));
        Assert.Equal(1475, world.Targets[0].Shield, 0.001f);
        Assert.Equal(500, world.Targets[0].Hull, 0.001f);
    }

    [Fact]
    public void RockCaughtBlastAtEdge100HurtsBareTargetByHullOuterOnly()
    {
        var at = ProbeExplosionPoint();
        var world = World(Weapon(BlackoutBomb), asteroid: Rock(700), targets: Target("t", at.X, at.Y + TargetRadius + 100));
        Assert.Equal(at, FireAndExplode(world));
        Assert.Equal(499, world.Targets[0].Hull, 0.001f);
        Assert.Equal(0, world.Targets[0].Shield, 0.001f);
    }

    [Fact]
    public void RockCaughtBlastOneUlpBeyond100LeavesTargetUnchanged()
    {
        var at = ProbeExplosionPoint();
        var world = World(Weapon(BlackoutBomb), asteroid: Rock(700), targets: Target("t", at.X, MathF.BitIncrement(at.Y + TargetRadius + 100)));
        Assert.Equal(at, FireAndExplode(world));
        Assert.Equal(500, world.Targets[0].Hull, 0.001f);
        Assert.Equal(0, world.Targets[0].Shield, 0.001f);
        Assert.Equal(1, world.ShotsFired);
    }

    [Fact]
    public void RockCaughtBlastHurtsFiringShipWhenDamageModeZero()
    {
        var world = World(Weapon(BlackoutBomb), Ship(energyShield: false), asteroid: Rock(260));
        FireAndExplode(world);
        Assert.True(world.Player.Hull < 100);
        Assert.Equal(0, world.Player.Shield, 0.001f);
    }

    [Fact]
    public void HurtsOwnerFalseLeavesFiringShipAtFullHull()
    {
        var weapon = Weapon(BlackoutBomb);
        var spared = weapon with { Blast = weapon.Blast! with { HurtsOwner = false } };
        var world = World(spared, Ship(energyShield: false), asteroid: Rock(260));
        FireAndExplode(world);
        Assert.Equal(100, world.Player.Hull, 0.001f);
        Assert.Equal(0, world.Player.Shield, 0.001f);
    }

    [Fact]
    public void DirectHitLeavesEveryOffUntilAtZero()
    {
        var world = World(Weapon(BlackoutBomb), targets: Target("t", 500, 200));
        FireAndExplode(world);
        Assert.Equal((0L, 0L, 0L, 0L), OffUntil(world.Player));
        Assert.Equal((0L, 0L, 0L, 0L), OffUntil(world.Targets[0]));
    }

    [Fact]
    public void RockCaughtBlastLeavesOffUntilsAtZeroForShooterAndTarget()
    {
        var world = World(Weapon(BlackoutBomb), asteroid: Rock(260), targets: Target("t", 280, 200));
        FireAndExplode(world);
        Assert.Equal((0L, 0L, 0L, 0L), OffUntil(world.Player));
        Assert.Equal((0L, 0L, 0L, 0L), OffUntil(world.Targets[0]));
        Assert.True(world.Targets[0].Hull < 500);
    }
}
