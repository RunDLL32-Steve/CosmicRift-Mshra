using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// Destruction drops for VEH 412/413/414 (RT-F280..RT-F282): a destroyed structure drops its VEH f[68]/f[69]
/// item as an unattributed hull-wreck pile when both values are positive and the item is known, and drops
/// nothing when either is zero. The default test ship starts at (0, 0) heading up.
/// </summary>
public sealed class DefenseSatelliteDestructionDropTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));
    private static DefenseSatelliteCatalog LoadSatellites() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));
    private static StationDefinition Station() => StationDefinition.FromJson(Data("stations", "trading_outpost.json"));

    private static GameCatalog Gun(float damage)
    {
        var c = TestWorld.ExternalCatalog();
        return new GameCatalog(c.Ship, c.Weapon with { Damage = damage }, new SectorDefinition { PlayerSpawn = c.Sector.PlayerSpawn });
    }

    private static CargoCatalog WreckageCargo() => new(1000, [new CargoItemDefinition("2008", 1)]);

    private static List<CollectibleState> WreckPiles(WorldSimulation world) =>
        world.Collectibles.Where(p => p.Id.StartsWith("wreck:sat:", StringComparison.Ordinal)).ToList();

    private static void FireUntilKill(WorldSimulation world, int timeoutTicks = 900)
    {
        var before = world.DefenseSatelliteKills.Count;
        for (var i = 0; i < timeoutTicks && world.DefenseSatelliteKills.Count == before; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.Equal(before + 1, world.DefenseSatelliteKills.Count);
    }

    private static void FireUntilHullChanges(WorldSimulation world, DefenseSatelliteState satellite)
    {
        var before = satellite.Hull;
        world.Tick(new ShipInput(0, 0, true));
        for (var i = 0; i < 120 && satellite.Hull == before; i++) world.Tick(default);
        Assert.NotEqual(before, satellite.Hull);
    }

    private static (WorldSimulation World, DefenseSatelliteState Placed) BuildAtOrigin(string kit, float damage)
    {
        var station = Station();
        var world = new WorldSimulation(Gun(damage), station.CreateCargoCatalog(4_000_000),
            new Dictionary<string, int> { [kit] = 1 },
            structures: station.PlayerStructures)
        { PlayerTeam = 0 };
        var placement = world.BuildStructure(kit);
        Assert.True(placement.Succeeded);
        var placed = placement.Placed!;
        world.PlayerTeam = 1; // own-team shots pass through; switch before firing
        return (world, placed);
    }

    private static DefenseSatelliteCatalog SporeCatalog(DefenseSatelliteDefinition? kind = null)
    {
        var shipped = LoadSatellites();
        var spore = kind ?? shipped.OtherKinds.Single(k => k.VehicleId == "414");
        var spawn = new DefenseSatelliteSpawnDefinition("test-spore", "TestMoldSpore", 0, 0, -300, 0, 0, 600, 600,
            InitialCount: 1, MaxInArea: 1, VehicleId: "414", HostileToAll: true);
        return new DefenseSatelliteCatalog(shipped.Satellite, [spawn], 7, [spore]);
    }

    private static WorldSimulation SporeWorld(float damage, CargoCatalog? cargo = null, DefenseSatelliteDefinition? kind = null)
    {
        return new WorldSimulation(Gun(damage), cargo ?? WreckageCargo(), satellites: SporeCatalog(kind)) { PlayerTeam = 0 };
    }

    [Fact]
    public void BuiltMicroRefinery412_DropsNothingButRecordsKill()
    {
        var (world, placed) = BuildAtOrigin("46", 250);
        Assert.Equal((0, 0), (placed.Kind.DropItemId, placed.Kind.DropItemQuantity));
        FireUntilKill(world);
        Assert.Empty(world.DefenseSatellites);
        Assert.Single(world.DefenseSatelliteKills);
        Assert.Empty(WreckPiles(world));
    }

    [Fact]
    public void BuiltRogueTraderOutpost413_DropsOneWreckagePile()
    {
        var (world, placed) = BuildAtOrigin("45", 500);
        Assert.Equal((2008, 1), (placed.Kind.DropItemId, placed.Kind.DropItemQuantity));
        var position = placed.Position;
        FireUntilKill(world);
        Assert.Empty(world.DefenseSatellites);
        var kill = Assert.Single(world.DefenseSatelliteKills);
        Assert.Equal(0, kill.Sequence);
        var pile = Assert.Single(WreckPiles(world));
        Assert.Equal(("wreck:sat:0:hull:2008", "2008", 1, position, WorldSimulation.WreckPileRadius),
            (pile.Id, pile.ItemId, pile.Quantity, pile.Position, pile.Radius));
        Assert.Equal((null, null), (pile.DroppedBy, pile.DroppedFrom));
        Assert.Equal(world.TickNumber + WorldSimulation.WreckDropExpireTicks, pile.ExpiresAt);
    }

    [Fact]
    public void SpawnerMoldSpore414_DropsOneWreckagePile()
    {
        var world = SporeWorld(100);
        world.Tick(default);
        var spore = Assert.Single(world.DefenseSatellites);
        Assert.Equal(("414", 75f, 2008, 1), (spore.Kind.VehicleId, spore.Hull, spore.Kind.DropItemId, spore.Kind.DropItemQuantity));
        FireUntilKill(world);
        Assert.Empty(world.DefenseSatellites);
        Assert.Single(world.DefenseSatelliteKills);
        var pile = Assert.Single(WreckPiles(world));
        Assert.Equal(("wreck:sat:0:hull:2008", "2008", 1, new Vector2(0, -300), WorldSimulation.WreckPileRadius),
            (pile.Id, pile.ItemId, pile.Quantity, pile.Position, pile.Radius));
        Assert.Equal((null, null), (pile.DroppedBy, pile.DroppedFrom));
        Assert.Equal(world.TickNumber + WorldSimulation.WreckDropExpireTicks, pile.ExpiresAt);
    }

    [Fact]
    public void SpawnerMoldSpore414_PartialDamageThenSecondShotDropsExactlyOnePile()
    {
        var world = SporeWorld(74);
        world.Tick(default);
        var spore = Assert.Single(world.DefenseSatellites);
        FireUntilHullChanges(world, spore);
        Assert.Equal(1f, spore.Hull);
        Assert.Single(world.DefenseSatellites);
        Assert.Empty(world.DefenseSatelliteKills);
        Assert.Empty(WreckPiles(world));
        FireUntilKill(world);
        Assert.Single(world.DefenseSatelliteKills);
        Assert.Single(WreckPiles(world));
    }

    [Fact]
    public void SpawnerMoldSpore414_RespawnedKillDropsSecondPileWithNextIndex()
    {
        var world = SporeWorld(100);
        FireUntilKill(world);
        var first = Assert.Single(WreckPiles(world));
        Assert.Equal("wreck:sat:0:hull:2008", first.Id);
        var remaining = (int)(600 - world.TickNumber);
        for (var i = 0; i < remaining; i++) world.Tick(default);
        Assert.Empty(world.DefenseSatellites);
        world.Tick(default);
        Assert.Single(world.DefenseSatellites);
        FireUntilKill(world);
        Assert.Equal(2, world.DefenseSatelliteKills.Count);
        var piles = WreckPiles(world);
        Assert.Equal(new[] { "wreck:sat:0:hull:2008", "wreck:sat:1:hull:2008" }, piles.Select(p => p.Id));
        Assert.Same(first, piles[0]);
        Assert.Equal(("2008", 1, new Vector2(0, -300)), (first.ItemId, first.Quantity, first.Position));
    }

    [Fact]
    public void AfterKill_FiringAgainCreatesNoSecondPile()
    {
        var (world, _) = BuildAtOrigin("45", 500);
        FireUntilKill(world);
        Assert.Single(WreckPiles(world));
        // Step away so the pile at the structure's position is not collected by standing on it.
        world.RestorePlayer(new Vector2(2000, 0), 0, world.Player.Hull);
        for (var i = 0; i < 120; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.Single(world.DefenseSatelliteKills);
        Assert.Single(WreckPiles(world));
    }

    [Fact]
    public void ShippedDefenseCatalog_CarriesDropValuesFor414AndOthers()
    {
        var catalog = LoadSatellites();
        Assert.Equal((2008, 1), (catalog.Satellite.DropItemId, catalog.Satellite.DropItemQuantity));
        Assert.Equal((2008, 1), (catalog.OtherKinds.Single(k => k.VehicleId == "414").DropItemId,
            catalog.OtherKinds.Single(k => k.VehicleId == "414").DropItemQuantity));
        Assert.Equal((0, 0), (catalog.OtherKinds.Single(k => k.VehicleId == "409").DropItemId,
            catalog.OtherKinds.Single(k => k.VehicleId == "409").DropItemQuantity));
    }

    [Fact]
    public void ShippedStation_CarriesDropValuesFor412And413()
    {
        var station = Station();
        PlayerStructureDefinition Kind(string kit) => station.PlayerStructures.Single(s => s.ItemId == kit);
        Assert.Equal((0, 0), (Kind("46").Kind.DropItemId, Kind("46").Kind.DropItemQuantity));
        Assert.Equal((2008, 1), (Kind("45").Kind.DropItemId, Kind("45").Kind.DropItemQuantity));
        Assert.Equal((66, 1), (Kind("83").Kind.DropItemId, Kind("83").Kind.DropItemQuantity));
        Assert.Equal((66, 1), (Kind("85").Kind.DropItemId, Kind("85").Kind.DropItemQuantity));
    }

    [RequiresOriginalAssetsFact]
    public void DerivedBuilders_CarryDropValuesFor412_413_414()
    {
        var station = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        PlayerStructureDefinition Kind(string kit) => station.PlayerStructures.Single(s => s.ItemId == kit);
        Assert.Equal((0, 0), (Kind("46").Kind.DropItemId, Kind("46").Kind.DropItemQuantity));
        Assert.Equal((2008, 1), (Kind("45").Kind.DropItemId, Kind("45").Kind.DropItemQuantity));
        Assert.Equal((66, 1), (Kind("83").Kind.DropItemId, Kind("83").Kind.DropItemQuantity));

        var defenses = OriginalDefenseSatelliteBuilder.Build(OriginalAssets.Root!);
        var spore = defenses.OtherSatellites.Single(k => k.VehicleId == "414");
        Assert.Equal((2008, 1), (spore.DropItemId, spore.DropItemQuantity));
        Assert.Equal((2008, 1), (spore.Source.Raw["vehDropItemId"], spore.Source.Raw["vehDropItemQuantity"]));
        Assert.Equal((0, 0), (defenses.OtherSatellites.Single(k => k.VehicleId == "409").DropItemId,
            defenses.OtherSatellites.Single(k => k.VehicleId == "409").DropItemQuantity));
    }

    [Fact]
    public void ValidateKind_RejectsNegativeDropValues_AcceptsZeroAndSingleSided()
    {
        var baseKind = new DefenseSatelliteDefinition("999", "Test", 10, 10, 0, 0, 0, 0, 0, 0, 0, 0, false, null);
        Assert.Equal((0, 0), (baseKind.DropItemId, baseKind.DropItemQuantity));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(baseKind with { DropItemId = -1 }, [], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(baseKind with { DropItemQuantity = -1 }, [], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(baseKind with { DropItemId = -2008, DropItemQuantity = -1 }, [], 1));
        // 0/0 and single-sided values are valid definitions; the both-positive gate decides dropping.
        Assert.Equal("999", new DefenseSatelliteCatalog(baseKind, [], 1).Satellite.VehicleId);
        Assert.Equal("999", new DefenseSatelliteCatalog(baseKind with { DropItemId = 2008 }, [], 1).Satellite.VehicleId);
        Assert.Equal("999", new DefenseSatelliteCatalog(baseKind with { DropItemQuantity = 1 }, [], 1).Satellite.VehicleId);
    }

    [Fact]
    public void MixedValidAndInvalidDropDefinitions_AreHandledIndependently()
    {
        var shipped = LoadSatellites();
        var spore = shipped.OtherKinds.Single(k => k.VehicleId == "414");
        foreach (var ((id, quantity), expected) in new[] { ((2008, 0), 0), ((0, 1), 0), ((2008, 1), 1) })
        {
            var world = SporeWorld(100, kind: spore with { DropItemId = id, DropItemQuantity = quantity });
            FireUntilKill(world);
            Assert.Single(world.DefenseSatelliteKills);
            Assert.Equal(expected, WreckPiles(world).Count);
        }
    }

    [Fact]
    public void UnknownCargoItem2008_DropsNoPile()
    {
        var world = SporeWorld(100, cargo: new CargoCatalog(1000, [new CargoItemDefinition("2004", 1)]));
        FireUntilKill(world);
        Assert.Single(world.DefenseSatelliteKills);
        Assert.Empty(WreckPiles(world));
    }

    [Fact]
    public void DropItem66_UnknownToCargoDropsNoPile()
    {
        var spore = LoadSatellites().OtherKinds.Single(k => k.VehicleId == "414") with { DropItemId = 66, DropItemQuantity = 1 };
        var world = SporeWorld(100, kind: spore);
        FireUntilKill(world);
        Assert.Single(world.DefenseSatelliteKills);
        Assert.Empty(WreckPiles(world));
    }

    [Fact]
    public void DropItem66_KnownToCargoDropsPile()
    {
        var spore = LoadSatellites().OtherKinds.Single(k => k.VehicleId == "414") with { DropItemId = 66, DropItemQuantity = 1 };
        var cargo = new CargoCatalog(1000, [new CargoItemDefinition("2008", 1), new CargoItemDefinition("66", 1)]);
        var world = SporeWorld(100, cargo: cargo, kind: spore);
        FireUntilKill(world);
        var pile = Assert.Single(WreckPiles(world));
        Assert.Equal(("wreck:sat:0:hull:66", "66", 1), (pile.Id, pile.ItemId, pile.Quantity));
    }

    [Fact]
    public void DuplicateKindsAndCargoItems_AreRejected()
    {
        var spore = LoadSatellites().OtherKinds.Single(k => k.VehicleId == "414");
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(LoadSatellites().Satellite, [], 7, [spore, spore]));
        Assert.Throws<ArgumentException>(() => new CargoCatalog(1000, [new CargoItemDefinition("2008", 1), new CargoItemDefinition("2008", 1)]));
    }

    [Fact]
    public void RepeatedDropHullWreck_SameDropIdPlacesPileOnce()
    {
        var world = new WorldSimulation(Gun(100), WreckageCargo());
        var wreck = new ShipWreck { ItemId = "2008", Quantity = 1 };
        var first = world.DropHullWreck("sat:0", new Vector2(0, -300), wreck, droppedBy: null);
        Assert.NotNull(first);
        Assert.Null(world.DropHullWreck("sat:0", new Vector2(0, -300), wreck, droppedBy: null));
        Assert.Null(world.DropHullWreck("sat:0", new Vector2(9, -9), wreck, droppedBy: null));
        Assert.NotNull(world.DropHullWreck("sat:1", new Vector2(0, -300), wreck, droppedBy: null));
        Assert.Equal(new[] { "wreck:sat:0:hull:2008", "wreck:sat:1:hull:2008" }, WreckPiles(world).Select(p => p.Id));
    }

    [Fact]
    public void CatalogCopiesKindLists_CallersLaterChangesDoNotLeak()
    {
        var kinds = new List<DefenseSatelliteDefinition> { LoadSatellites().OtherKinds.Single(k => k.VehicleId == "414") };
        var catalog = new DefenseSatelliteCatalog(LoadSatellites().Satellite, [], 7, kinds);
        kinds.Clear();
        var only = Assert.Single(catalog.OtherKinds);
        Assert.Equal("414", only.VehicleId);
        Assert.Throws<NotSupportedException>(() => ((System.Collections.IList)catalog.OtherKinds).Add(only));
    }

    [Fact]
    public void Persistence_RestoredSectorKeepsWreckPileExactlyOnce()
    {
        var (world, placed) = BuildAtOrigin("45", 500);
        FireUntilKill(world);
        var pile = Assert.Single(WreckPiles(world));
        var capturedAt = world.TickNumber;
        var station = Station();
        var next = new WorldSimulation(Gun(500), station.CreateCargoCatalog(4_000_000), structures: station.PlayerStructures) { PlayerTeam = 0 };
        Assert.True(next.RestoreSector(world.CaptureSector()));
        var kept = Assert.Single(WreckPiles(next));
        Assert.Equal((pile.Id, pile.ItemId, pile.Quantity, placed.Position, pile.Radius, pile.DroppedBy, pile.DroppedFrom),
            (kept.Id, kept.ItemId, kept.Quantity, kept.Position, kept.Radius, kept.DroppedBy, kept.DroppedFrom));
        Assert.Equal(pile.ExpiresAt - capturedAt, kept.ExpiresAt);
    }
}
