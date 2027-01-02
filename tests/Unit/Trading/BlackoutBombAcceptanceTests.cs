using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F225 end-to-end acceptance for the Blackout Bomb (id 1074, ITM row 155): what the store sells, what the derived
/// weapon file carries, and what firing it does in a running world. Positions are NEW fixtures; every value asserted
/// comes from the row or the derived file. No original assets are needed. The RT-F225 box stays open: this is
/// in-process acceptance, not native comparison (card:99).
/// </summary>
public sealed class BlackoutBombAcceptanceTests
{
    private const string BlackoutBomb = "1074";
    private const float ShipRadius = 14, TargetRadius = 20;

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon() => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == BlackoutBomb).Definition));

    private static readonly ShipInput Bomb = new(0, 0, false, Bomb: true);

    private static ShipDefinition Ship(float recharge = 60) => new()
    {
        Radius = ShipRadius,
        Reactor = new ShipReactor { MaximumEnergy = 5000, EnergyRegenerationPerSecond = recharge },
        Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = true },
    };

    /// <summary>A firing ship with no energy shield: a blast that reaches it hurts its hull.</summary>
    private static ShipDefinition VulnerableShip() => Ship() with
    {
        Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = false },
    };

    private static TargetDefinition Target(string id, float x, float y, float hull = 500) => new() { Id = id, X = x, Y = y, Radius = TargetRadius, Hull = hull, Shield = 0 };
    private static AsteroidDefinition Rock(float x) => new() { Id = "rock", X = x, Y = 200, Radius = 20 };

    /// <summary>A ship at (200, 200) facing right with the Blackout Bomb in its bomb slot.</summary>
    private static WorldSimulation World(WeaponDefinition bomb, float? rock = null, ShipDefinition? ship = null, params TargetDefinition[] targets)
    {
        var sector = new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = 200, Y = 200, Heading = 0 },
            Targets = targets,
            Asteroids = rock is { } x ? [Rock(x)] : [],
        };
        var world = new WorldSimulation(TestWorld.Catalog(ship ?? Ship(), null, sector),
            Station.CreateCargoCatalog(100_000));
        world.ApplyPlayerBomb(bomb);
        return world;
    }

    /// <summary>Fires the bomb slot once and runs until the shot is gone; returns where it went off.</summary>
    private static Vector2 FireAndExplode(WorldSimulation world)
    {
        world.Tick(Bomb);
        var shot = world.Projectiles[^1];
        for (var i = 0; i < 1300 && world.Projectiles.Contains(shot); i++) world.Tick(default);
        Assert.DoesNotContain(shot, world.Projectiles);
        return shot.Position;
    }

    private static (long Recharge, long Fire, long Thrust, long Turn) OffUntil(ShipState ship) => (ship.RechargeOffUntil, ship.FireOffUntil, ship.ThrustOffUntil, ship.TurnOffUntil);
    private static readonly (long, long, long, long) AllOn = (0, 0, 0, 0);

    // ---- The store ----

    [Fact]
    public void StoreSellsBlackoutBombAtItsRowValues()
    {
        var sold = Station.Weapons.Single(w => w.Id == BlackoutBomb);
        Assert.Equal("Blackout Bomb", sold.Name);
        Assert.Equal((8500L, (long?)6000, WeaponFitting.BombSlot), (sold.Price, sold.Sell, sold.HeldCategory));
        Assert.Equal(new[] { "2002", "2006", "2010", "starter_interceptor" }, sold.Hulls.Order(StringComparer.Ordinal).ToArray());
        Assert.Empty(sold.StartsOn);
    }

    [Fact]
    public void RakkirDoesNotFitBlackoutBomb()
    {
        Assert.Null(WeaponFitting.Fitted(Station, "2005", [BlackoutBomb], WeaponFitting.BombSlot));
    }

    [Fact]
    public void FittedReturnsBlackoutBombForAListedHullAndIgnoresDuplicateOwnership()
    {
        Assert.Equal(BlackoutBomb, WeaponFitting.Fitted(Station, "2002", [BlackoutBomb, BlackoutBomb], WeaponFitting.BombSlot)?.Id);
        Assert.Equal(BlackoutBomb, WeaponFitting.Fitted(Station, "starter_interceptor", [BlackoutBomb], WeaponFitting.BombSlot)?.Id);
    }

    [Fact]
    public void UnknownWeaponIdThrows()
    {
        Assert.Throws<InvalidOperationException>(() => Station.Weapons.Single(w => w.Id == "9999"));
    }

    // ---- The derived weapon ----

    [Fact]
    public void WeaponDefinitionCarriesRow155Values()
    {
        var weapon = Weapon();
        Assert.Equal((BlackoutBomb, "Blackout Bomb"), (weapon.Id, weapon.Name));
        Assert.Equal((450f, 2.5f), (weapon.EnergyCost, weapon.CooldownSeconds));
        Assert.Equal((1050f, 4f, DamageType.Energy), (weapon.ShieldDrain, weapon.Damage, weapon.DamageType));
        Assert.Equal(new WeaponBlast { HullRadius = 100, HullOuter = 1, DrainRadius = 100, DrainOuter = 0, HurtsOwner = true }, weapon.Blast);
        Assert.Null(weapon.Disables);
    }

    [Fact]
    public void WeaponBlastAtFallsOffLinearlyToTheOuterValues()
    {
        Assert.Equal(1050f, WeaponBlast.At(0, 100, 1050, 0), 0.001f);
        Assert.Equal(525f, WeaponBlast.At(50, 100, 1050, 0), 0.001f);
        Assert.Equal(0f, WeaponBlast.At(100, 100, 1050, 0), 0.001f);
        Assert.Equal(0f, WeaponBlast.At(101, 100, 1050, 0), 0.001f);
        Assert.Equal(4f, WeaponBlast.At(0, 100, 4, 1), 0.001f);
        Assert.Equal(2.5f, WeaponBlast.At(50, 100, 4, 1), 0.001f);
        Assert.Equal(1f, WeaponBlast.At(100, 100, 4, 1), 0.001f);
        Assert.Equal(0f, WeaponBlast.At(101, 100, 4, 1), 0.001f);
    }

    // ---- Firing ----

    [Fact]
    public void OneBombTickFiresOnceAndCostsItsEnergy()
    {
        var world = World(Weapon());
        world.Tick(Bomb);
        Assert.Equal(1, world.ShotsFired);
        Assert.Equal(4550f, world.Player.Energy, 0.001f);
        Assert.Single(world.Projectiles);
    }

    [Fact]
    public void HoldingBombFiresAgainOnlyOnThe151stTick()
    {
        var held = World(Weapon());
        TestWorld.Tick(held, 150, Bomb);
        Assert.Equal(1, held.ShotsFired);
        held.Tick(Bomb);
        Assert.Equal(2, held.ShotsFired);
    }

    [Fact]
    public void ShipBelowTheEnergyCostDoesNotFire()
    {
        var poor = Ship(recharge: 0) with { Reactor = new ShipReactor { MaximumEnergy = 449, EnergyRegenerationPerSecond = 0 } };
        var world = World(Weapon(), ship: poor);
        world.Tick(Bomb);
        Assert.Equal(0, world.ShotsFired);
        Assert.Equal(449f, world.Player.Energy, 0.001f);
        Assert.Empty(world.Projectiles);
    }

    // ---- Direct hits ----

    [Theory]
    [InlineData(0f, 0f, 496f)]
    [InlineData(2000f, 950f, 500f)]
    [InlineData(500f, 0f, 496f)]
    public void DirectHitAppliesTheShieldRule(float shield, float expectedShield, float expectedHull)
    {
        var world = World(Weapon(), targets: Target("t", 500, 200) with { Shield = shield });
        FireAndExplode(world);
        Assert.Equal(expectedShield, world.Targets[0].Shield, 0.001f);
        Assert.Equal(expectedHull, world.Targets[0].Hull, 0.001f);
    }

    // ---- Blast falloff, caught by a rock ----

    [Fact]
    public void BlastAtEdgeDistance50TakesHalfTheFalloff()
    {
        var at = FireAndExplode(World(Weapon(), 700));
        var world = World(Weapon(), 700, targets: Target("t", at.X, at.Y + TargetRadius + 50));
        Assert.Equal(at, FireAndExplode(world));
        Assert.Equal(497.5f, world.Targets[0].Hull, 0.001f);
    }

    [Fact]
    public void BlastAtEdgeDistance50DrainsHalfTheShieldOnly()
    {
        var at = FireAndExplode(World(Weapon(), 700));
        var world = World(Weapon(), 700, targets: Target("t", at.X, at.Y + TargetRadius + 50) with { Shield = 2000 });
        Assert.Equal(at, FireAndExplode(world));
        Assert.Equal((1475f, 500f), (world.Targets[0].Shield, world.Targets[0].Hull));
    }

    [Fact]
    public void BlastAtEdgeDistance100LeavesOnlyTheOuterHullDamage()
    {
        var at = FireAndExplode(World(Weapon(), 700));
        var world = World(Weapon(), 700, targets: Target("t", at.X, at.Y + TargetRadius + 100));
        Assert.Equal(at, FireAndExplode(world));
        Assert.Equal(499f, world.Targets[0].Hull, 0.001f);
    }

    [Fact]
    public void BlastOneUlpBeyond100ReachesNoOne()
    {
        var at = FireAndExplode(World(Weapon(), 700));
        var world = World(Weapon(), 700, targets: Target("t", at.X, MathF.BitIncrement(at.Y + TargetRadius + 100)));
        Assert.Equal(at, FireAndExplode(world));
        Assert.Equal((0f, 500f), (world.Targets[0].Shield, world.Targets[0].Hull));
    }

    // ---- The firing ship ----

    [Fact]
    public void RockCaughtBlastHurtsTheFiringShip()
    {
        var world = World(Weapon(), 260, ship: VulnerableShip());
        FireAndExplode(world);
        Assert.True(world.Player.Hull < 100);
    }

    [Fact]
    public void RockCaughtBlastWithHurtsOwnerFalseSparesTheFiringShip()
    {
        var weapon = Weapon();
        var world = World(weapon with { Blast = weapon.Blast! with { HurtsOwner = false } }, 260, ship: VulnerableShip());
        FireAndExplode(world);
        Assert.Equal(100f, world.Player.Hull, 0.001f);
    }

    // ---- No disable ----

    [Fact]
    public void DirectHitSwitchesNothingOff()
    {
        var world = World(Weapon(), targets: Target("t", 500, 200));
        FireAndExplode(world);
        Assert.Equal(AllOn, OffUntil(world.Player));
        Assert.Equal(AllOn, OffUntil(world.Targets[0]));
    }

    [Fact]
    public void RockCaughtBlastSwitchesNothingOff()
    {
        // The rock at 260 catches the shot within 100 px of both the firing ship and the target at (240, 260),
        // so the blast reaches them; the row's disable fields are all zero, so nothing switches off.
        var world = World(Weapon(), 260, ship: VulnerableShip(), targets: Target("t", 240, 260));
        FireAndExplode(world);
        Assert.True(world.Player.Hull < 100);
        Assert.True(world.Targets[0].Hull < 500);
        Assert.Equal(AllOn, OffUntil(world.Player));
        Assert.Equal(AllOn, OffUntil(world.Targets[0]));
    }
}
