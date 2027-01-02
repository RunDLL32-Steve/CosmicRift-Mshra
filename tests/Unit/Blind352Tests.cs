using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind352Bya74f0beb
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

    [Fact]
    public void StoreCarriesBlackoutBombForItsHullsAtItsPrices()
    {
        var sold = Station.Weapons.Single(w => w.Id == BlackoutBomb);
        Assert.Equal("Blackout Bomb", sold.Name);
        Assert.Equal(8500, sold.Price);
        Assert.Equal((long?)6000, sold.Sell);
        Assert.Equal(WeaponFitting.BombSlot, sold.HeldCategory);
        Assert.Equal(new[] { "2002", "2006", "2010", "starter_interceptor" }, sold.Hulls.Order(StringComparer.Ordinal));
        Assert.Empty(sold.StartsOn);
    }

    [Fact]
    public void RakKirCannotFitBlackoutBomb()
    {
        Assert.Null(WeaponFitting.Fitted(Station, "2005", [BlackoutBomb], WeaponFitting.BombSlot));
    }

    [Fact]
    public void AspFitsBlackoutBomb()
    {
        var fitted = WeaponFitting.Fitted(Station, "2002", [BlackoutBomb], WeaponFitting.BombSlot);
        Assert.NotNull(fitted);
        Assert.Equal(BlackoutBomb, fitted.Id);
    }

    [Fact]
    public void MixedKnownAndUnknownOwnedIdsKeepFitAndRefusal()
    {
        var fitted = WeaponFitting.Fitted(Station, "2002", [BlackoutBomb, "9999"], WeaponFitting.BombSlot);
        Assert.NotNull(fitted);
        Assert.Equal(BlackoutBomb, fitted.Id);
        Assert.Null(WeaponFitting.Fitted(Station, "2005", [BlackoutBomb, "9999"], WeaponFitting.BombSlot));
    }

    [Fact]
    public void DuplicateOwnedIdStillFitsOnce()
    {
        var fitted = WeaponFitting.Fitted(Station, "2002", [BlackoutBomb, BlackoutBomb], WeaponFitting.BombSlot);
        Assert.NotNull(fitted);
        Assert.Equal(BlackoutBomb, fitted.Id);
    }

    [Fact]
    public void UnknownStoreIdThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => Station.Weapons.Single(w => w.Id == "9999"));
    }

    [Fact]
    public void WeaponDefinitionCarriesRow155Values()
    {
        var weapon = Weapon(BlackoutBomb);
        Assert.Equal(BlackoutBomb, weapon.Id);
        Assert.Equal("Blackout Bomb", weapon.Name);
        Assert.Equal(450, weapon.EnergyCost, 0.001f);
        Assert.Equal(2.5f, weapon.CooldownSeconds, 0.001f);
        Assert.Equal(4, weapon.Damage, 0.001f);
        Assert.Equal(DamageType.Energy, weapon.DamageType);
        Assert.Equal(1050, weapon.ShieldDrain!.Value, 0.001f);
        Assert.NotNull(weapon.Blast);
        Assert.Equal(100, weapon.Blast!.HullRadius, 0.001f);
        Assert.Equal(1, weapon.Blast.HullOuter, 0.001f);
        Assert.Equal(100, weapon.Blast.DrainRadius, 0.001f);
        Assert.Equal(0, weapon.Blast.DrainOuter, 0.001f);
        Assert.True(weapon.Blast.HurtsOwner);
        Assert.Null(weapon.Disables);
    }

    [Fact]
    public void OneBombTickFiresOnceAndCosts450Energy()
    {
        var world = World(Weapon(BlackoutBomb));
        world.Tick(Bomb);
        Assert.Equal(1, world.ShotsFired);
        Assert.Single(world.Projectiles);
        Assert.Equal(4550, world.Player.Energy, 0.001f);
    }

    [Fact]
    public void HeldBombRefiresOnlyOnTick151()
    {
        var world = World(Weapon(BlackoutBomb));
        TestWorld.Tick(world, 150, Bomb);
        Assert.Equal(1, world.ShotsFired);
        world.Tick(Bomb);
        Assert.Equal(2, world.ShotsFired);
    }

    [Fact]
    public void ShipOneEnergyShortDoesNotFire()
    {
        var world = World(Weapon(BlackoutBomb), Ship(maxEnergy: 449, recharge: 0));
        world.Tick(Bomb);
        Assert.Equal(0, world.ShotsFired);
        Assert.Equal(449, world.Player.Energy, 0.001f);
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void ShipWithExactly450EnergyFiresAndEmpties()
    {
        var world = World(Weapon(BlackoutBomb), Ship(maxEnergy: 450, recharge: 0));
        world.Tick(Bomb);
        Assert.Equal(1, world.ShotsFired);
        Assert.Equal(0, world.Player.Energy, 0.001f);
        Assert.Single(world.Projectiles);
    }

    [Fact]
    public void DirectHitOnBareTargetTakesFourHull()
    {
        var world = World(Weapon(BlackoutBomb), targets: Target("t", 500, 200));
        FireAndExplode(world);
        Assert.Equal(1, world.ShotsFired);
        Assert.Equal(496, world.Targets[0].Hull, 0.001f);
        Assert.Equal(0, world.Targets[0].Shield, 0.001f);
        Assert.Equal(100, world.Player.Hull, 0.001f);
    }
}
