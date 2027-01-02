using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// Destruction drops for defense satellites (RT-F274, RT-F276-RT-F279): VEH f[68]/f[69] place a Wreckage hull-wreck pile
/// through <see cref="WorldSimulation.DropHullWreck"/> when a structure is destroyed, and kinds with f[68]=0 drop nothing.
/// The default test ship starts at (0, 0) heading up (negative y) at rest.
/// </summary>
public sealed class DefenseSatelliteDestructionDropTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));
    private static DefenseSatelliteCatalog Shipped() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));
    private static StationDefinition Station() => StationDefinition.FromJson(Data("stations", "trading_outpost.json"));

    private static GameCatalog Gun(float damage)
    {
        var c = TestWorld.ExternalCatalog();
        return new GameCatalog(c.Ship, c.Weapon with { Damage = damage }, new SectorDefinition { PlayerSpawn = c.Sector.PlayerSpawn });
    }

    private static CargoCatalog WreckCargo() => new(1000, [new CargoItemDefinition("2008", 1)]);

    private static DefenseSatelliteSpawnDefinition Spawn(string? vehicleId, bool hostileToAll, int team = 0) =>
        new("test", "TestSpawn", team, 0, -300, 0, 0, 600, 600, InitialCount: 1, MaxInArea: 1, VehicleId: vehicleId, HostileToAll: hostileToAll);

    private static WorldSimulation SpawnerWorld(string? vehicleId, bool hostileToAll, int team = 0, float damage = 600, CargoCatalog? cargo = null)
    {
        var shipped = Shipped();
        var catalog = new DefenseSatelliteCatalog(shipped.Satellite, [Spawn(vehicleId, hostileToAll, team)], 7, shipped.OtherKinds);
        return new WorldSimulation(Gun(damage), cargo ?? WreckCargo(), satellites: catalog) { PlayerTeam = 0 };
    }

    /// <summary>Fires until the first kill is recorded; returns the satellite's position before it fell.</summary>
    private static Vector2 FireUntilKill(WorldSimulation world)
    {
        world.Tick(default);
        var position = Assert.Single(world.DefenseSatellites).Position;
        for (var i = 0; i < 1200 && world.DefenseSatelliteKills.Count == 0; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.Single(world.DefenseSatelliteKills);
        Assert.Empty(world.DefenseSatellites);
        return position;
    }

    private static void AssertWreckPile(WorldSimulation world, Vector2 position, int killIndex = 0)
    {
        var pile = Assert.Single(world.Collectibles);
        var kill = Assert.Single(world.DefenseSatelliteKills);
        Assert.Equal(("2008", 1, position, WorldSimulation.WreckPileRadius, $"wreck:sat:{killIndex}:hull:2008"),
            (pile.ItemId, pile.Quantity, pile.Position, pile.Radius, pile.Id));
        Assert.Null(pile.DroppedBy);
        Assert.Null(pile.DroppedFrom);
        Assert.Equal(kill.Tick + WorldSimulation.WreckDropExpireTicks, pile.ExpiresAt);
    }

    // ---- Spawner-placed kinds ------------------------------------------------------------------------------------------------

    [Fact]
    public void GunSatDestructionDropsWreckagePile()
    {
        var world = SpawnerWorld(null, hostileToAll: false, team: 1);
        var position = FireUntilKill(world);
        Assert.Equal(new Vector2(0, -300), position);
        AssertWreckPile(world, position);
    }

    [Fact]
    public void NullKillStationDestructionDropsWreckagePile()
    {
        var world = SpawnerWorld("405", hostileToAll: true);
        var position = FireUntilKill(world);
        AssertWreckPile(world, position);
    }

    [Fact]
    public void NullDeathOrbDestructionDropsWreckagePile()
    {
        var world = SpawnerWorld("401", hostileToAll: true);
        var position = FireUntilKill(world);
        AssertWreckPile(world, position);
    }

    [Fact]
    public void SolarMoldDestructionDropsNothing()
    {
        var world = SpawnerWorld("409", hostileToAll: true);
        var position = FireUntilKill(world);
        Assert.Equal(new Vector2(0, -300), position);
        Assert.Empty(world.Collectibles);
    }

    [Fact]
    public void UnknownDropItemPlacesNoPile()
    {
        var world = SpawnerWorld(null, hostileToAll: false, team: 1, cargo: new CargoCatalog(1000, []));
        FireUntilKill(world);
        Assert.Empty(world.Collectibles);
    }

    // ---- Partial damage, retry and respawn ----------------------------------------------------------------------------------

    [Fact]
    public void NonLethalDamageDropsNothing_ThenAKillDropsOnePile()
    {
        var world = SpawnerWorld(null, hostileToAll: false, team: 1, damage: 10);
        world.Tick(default);
        var sat = Assert.Single(world.DefenseSatellites);
        world.Tick(new ShipInput(0, 0, true));
        for (var i = 0; i < 120 && sat.Hull == 50; i++) world.Tick(default);
        Assert.InRange(sat.Hull, 40f, 50f); // damaged but standing: no kill, no pile
        Assert.Empty(world.DefenseSatelliteKills);
        Assert.Empty(world.Collectibles);

        for (var i = 0; i < 1200 && world.DefenseSatelliteKills.Count == 0; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.Single(world.DefenseSatelliteKills);
        AssertWreckPile(world, new Vector2(0, -300));
    }

    [Fact]
    public void KillingARespawnedSatelliteDropsASecondPileWithTheNextKillIndex()
    {
        var world = SpawnerWorld(null, hostileToAll: false, team: 1);
        var firstPosition = FireUntilKill(world);
        var first = Assert.Single(world.Collectibles);

        for (var i = 0; i < 1200 && world.DefenseSatellites.Count == 0; i++) world.Tick(default);
        Assert.Single(world.DefenseSatellites); // the spawner's next attempt brought one back
        var secondPosition = FireUntilKillSecond(world);

        Assert.Equal(2, world.DefenseSatelliteKills.Count);
        Assert.Equal(2, world.Collectibles.Count);
        var second = world.Collectibles.Single(p => p.Id == "wreck:sat:1:hull:2008");
        Assert.Equal(("2008", 1, secondPosition), (second.ItemId, second.Quantity, second.Position));
        // The first pile is unchanged: same instance, expiry and position.
        Assert.Same(first, world.Collectibles.Single(p => p.Id == "wreck:sat:0:hull:2008"));
        Assert.Equal(firstPosition, first.Position);
    }

    private static Vector2 FireUntilKillSecond(WorldSimulation world)
    {
        var position = Assert.Single(world.DefenseSatellites).Position;
        for (var i = 0; i < 1200 && world.DefenseSatelliteKills.Count < 2; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.Equal(2, world.DefenseSatelliteKills.Count);
        return position;
    }

    // ---- Player-built structures ---------------------------------------------------------------------------------------------

    private static WorldSimulation BuiltWorld(string kit, float damage = 28)
    {
        var c = TestWorld.ExternalCatalog();
        var station = Station();
        return new WorldSimulation(new GameCatalog(c.Ship, c.Weapon with { Damage = damage },
                new SectorDefinition { PlayerSpawn = new SpawnDefinition { Heading = 0 } }),
            station.CreateCargoCatalog(4_000_000), new Dictionary<string, int> { [kit] = 1 }, structures: station.PlayerStructures)
        { PlayerTeam = 0 };
    }

    /// <summary>Builds at the origin, switches team so the player's shots hit it, and fires from below heading up.</summary>
    private static void BuildThenShoot(WorldSimulation world, string kit)
    {
        Assert.True(world.BuildStructure(kit).Succeeded);
        world.PlayerTeam = 1;
        world.RestorePlayer(new Vector2(0, 300), -MathF.PI / 2, world.Player.Hull);
        for (var i = 0; i < 1200 && world.DefenseSatelliteKills.Count == 0; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.Single(world.DefenseSatelliteKills);
        Assert.Empty(world.BuiltStructures);
    }

    [Fact]
    public void BuiltBeamSatDestructionDropsWreckagePile()
    {
        var world = BuiltWorld("48"); // kit 48 -> VEH 411 BeamSat
        Assert.Equal((2008, 1), (Station().PlayerStructures.Single(s => s.Kind.VehicleId == "411").Kind.DropItemId,
            Station().PlayerStructures.Single(s => s.Kind.VehicleId == "411").Kind.DropItemQuantity));
        var before = world.Collectibles.Count; // the station catalog seeds three launch piles
        BuildThenShoot(world, "48");
        Assert.Equal(before + 1, world.Collectibles.Count);
        var pile = Assert.Single(world.Collectibles, p => p.Id == "wreck:sat:0:hull:2008");
        var kill = Assert.Single(world.DefenseSatelliteKills);
        Assert.Equal(("2008", 1, Vector2.Zero, WorldSimulation.WreckPileRadius, kill.Tick + WorldSimulation.WreckDropExpireTicks),
            (pile.ItemId, pile.Quantity, pile.Position, pile.Radius, pile.ExpiresAt));
        Assert.Null(pile.DroppedBy);
        Assert.Null(pile.DroppedFrom);
    }

    [Fact]
    public void BuiltMicroRepairDockDestructionDropsNothing()
    {
        var world = BuiltWorld("49"); // kit 49 -> VEH 408 Micro Repair Dock
        Assert.Equal((0, 0), (Station().PlayerStructures.Single(s => s.Kind.VehicleId == "408").Kind.DropItemId,
            Station().PlayerStructures.Single(s => s.Kind.VehicleId == "408").Kind.DropItemQuantity));
        var before = world.Collectibles.Count;
        BuildThenShoot(world, "49");
        Assert.Equal(before, world.Collectibles.Count);
    }

    // ---- Partial drops, validation and shared collections --------------------------------------------------------------------

    private static DefenseSatelliteDefinition FixtureKind(int dropItemId, int dropItemQuantity) =>
        new("410", "GunSat", 50, 36, 1000, 1000, 15, 5, 90, 30, 0.5f, 5, true, null, DropItemId: dropItemId, DropItemQuantity: dropItemQuantity);

    [Theory]
    [InlineData(2008, 0)] // an item with no quantity drops nothing
    [InlineData(0, 1)]    // a quantity with no item drops nothing
    public void PartialDropDropsNothing(int dropItemId, int dropItemQuantity)
    {
        var catalog = new DefenseSatelliteCatalog(FixtureKind(dropItemId, dropItemQuantity), [Spawn(null, hostileToAll: false, team: 1)], 7);
        var world = new WorldSimulation(Gun(600), WreckCargo(), satellites: catalog) { PlayerTeam = 0 };
        FireUntilKill(world);
        Assert.Empty(world.Collectibles);
    }

    [Fact]
    public void DropValidation_MixedValidAndInvalid()
    {
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(FixtureKind(-1, 1), [], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(FixtureKind(2008, -1), [], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(FixtureKind(-2008, -1), [], 1));
        // 0/0 and a full drop are both valid definitions.
        Assert.Equal((0, 0), (new DefenseSatelliteCatalog(FixtureKind(0, 0), [], 1).Satellite.DropItemId,
            new DefenseSatelliteCatalog(FixtureKind(0, 0), [], 1).Satellite.DropItemQuantity));
        Assert.Equal((2008, 1), (new DefenseSatelliteCatalog(FixtureKind(2008, 1), [], 1).Satellite.DropItemId,
            new DefenseSatelliteCatalog(FixtureKind(2008, 1), [], 1).Satellite.DropItemQuantity));
    }

    [Fact]
    public void DuplicateKindId_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(FixtureKind(2008, 1), [], 1, [FixtureKind(2008, 1)]));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(FixtureKind(0, 0), [Spawn(null, hostileToAll: false, team: 1), Spawn(null, hostileToAll: false, team: 1)], 1));
    }

    [Fact]
    public void CatalogCollections_CannotBeMutatedByCaller()
    {
        var spawns = new[] { Spawn(null, hostileToAll: false, team: 1) };
        var catalog = new DefenseSatelliteCatalog(FixtureKind(2008, 1), spawns, 7, [FixtureKind(0, 0) with { VehicleId = "409" }]);
        spawns[0] = Spawn(null, hostileToAll: false, team: 2); // mutating the caller's array changes nothing
        Assert.Equal(1, catalog.Spawns[0].Team);
        Assert.Throws<NotSupportedException>(() => ((System.Collections.IList)catalog.Spawns).Add(Spawn(null, hostileToAll: false)));
        Assert.Throws<NotSupportedException>(() => ((System.Collections.IList)catalog.OtherKinds).Clear());
    }

    // ---- Shipped and derived data ---------------------------------------------------------------------------------------------

    [Fact]
    public void ShippedJsonDropValuesArePinned()
    {
        var catalog = Shipped();
        Assert.Equal((2008, 1), (catalog.Satellite.DropItemId, catalog.Satellite.DropItemQuantity));
        Assert.Equal(new[] { ("401", 2008, 1), ("405", 2008, 1), ("409", 0, 0), ("414", 2008, 1) },
            catalog.OtherKinds.Select(k => (k.VehicleId, k.DropItemId, k.DropItemQuantity)));
    }

    [RequiresOriginalAssetsFact]
    public void DerivedSatellites_CarryDropValuesFromTheOriginalRows()
    {
        var derived = OriginalDefenseSatelliteBuilder.Build(OriginalAssets.Root!);
        Assert.Equal((2008, 1), (derived.Satellite.DropItemId, derived.Satellite.DropItemQuantity));
        Assert.Equal(new[] { ("401", 2008, 1), ("405", 2008, 1), ("409", 0, 0), ("414", 2008, 1) },
            derived.OtherSatellites.Select(k => (k.VehicleId, k.DropItemId, k.DropItemQuantity)));
        // DeriveUnarmed records the raw drop fields too (409: f[68]=0, f[69]=0).
        var mold = derived.OtherSatellites.Single(k => k.VehicleId == "409");
        Assert.Equal((0, 0), (mold.Source.Raw["vehDropItemId"], mold.Source.Raw["vehDropItemQuantity"]));
    }

    // ---- Persistence ----------------------------------------------------------------------------------------------------------

    [Fact]
    public void WreckPileSurvivesCaptureAndRestoreExactlyOnce()
    {
        var world = SpawnerWorld(null, hostileToAll: false, team: 1);
        var position = FireUntilKill(world);
        var pile = Assert.Single(world.Collectibles);
        var snapshot = world.CaptureSector();

        var next = SpawnerWorld(null, hostileToAll: false, team: 1);
        Assert.True(next.RestoreSector(snapshot));
        var restored = Assert.Single(next.Collectibles);
        Assert.Equal((pile.Id, pile.ItemId, pile.Quantity, pile.Position, pile.DroppedBy, pile.DroppedFrom),
            (restored.Id, restored.ItemId, restored.Quantity, restored.Position, restored.DroppedBy, restored.DroppedFrom));
        // Restore rebases expiry onto the fresh world's clock (capture tick removed).
        Assert.Equal(pile.ExpiresAt - world.TickNumber, restored.ExpiresAt);
        Assert.Equal(position, restored.Position);
    }
}
