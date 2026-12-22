using System.Numerics;
using System.Text.Json;
using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F055 Rogue Trader Outpost and RT-F056 GunSat / BeamSat built from kits, over the shipped derived data. The placement order and
/// limits are the emulator's <c>handlePlayerMakeVehicle</c>, the products its <c>produceRequest</c>. Positions and wallets are NEW fixtures.
/// </summary>
public sealed class PlayerStructureTests
{
    private const string Pilot = "rt-f055-pilot", PostKit = "45", GunSatKit = "47", BeamSatKit = "48", Alloy = "2020";

    private static StationDefinition Station() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    /// <summary>The practice ship at the origin in empty space.</summary>
    private static WorldSimulation World(Dictionary<string, int>? hold = null, int? team = 0, StationDefinition? station = null)
    {
        station ??= Station();
        return new WorldSimulation(TestWorld.Catalog(sector: new SectorDefinition { PlayerSpawn = new SpawnDefinition { Heading = 0 } }),
            station.CreateCargoCatalog(4_000_000), hold ?? new() { [PostKit] = 1, [GunSatKit] = 1, [BeamSatKit] = 1 }, structures: station.PlayerStructures)
        {
            PlayerTeam = team,
            PilotId = Pilot,
        };
    }

    /// <summary>Builds one structure at a position after the use delay, with a fresh kit.</summary>
    private static StructurePlacement BuildAt(WorldSimulation world, string kit, float x, float y = 0)
    {
        if (world.Cargo.Quantity(kit) == 0) Assert.Equal(1, world.Cargo.Add(kit, 1).Accepted);
        world.RestorePlayer(new Vector2(x, y), 0, world.Player.Hull);
        TestWorld.Tick(world, 30);
        world.RestorePlayer(new Vector2(x, y), 0, world.Player.Hull);
        return world.BuildStructure(kit);
    }

    [Fact]
    public void TheKitsKeepTheirOriginalPricesHullsAndLimits()
    {
        var station = Station();
        Assert.Equal(new[] { (PostKit, "Trading Post", 5000L, 5000L, 0L), (GunSatKit, "GunSat", 0L, 0L, 500_000L), (BeamSatKit, "BeamSat", 0L, 0L, 500_000L) },
            station.Structures.Select(s => (s.Id, s.Name, s.Buy, s.Sell, s.UnitWeight)));
        Assert.Equal(new[] { ("413", 500f, "1038"), ("410", 50f, "1038"), ("411", 75f, "1083") },
            station.PlayerStructures.Select(s => (s.Kind.VehicleId, s.Kind.MaximumHull, s.Kind.Cannon!.Id)));
        Assert.Equal(new[] { (1, 1, -1), (8, 4, 8), (8, 4, -1) }, station.PlayerStructures.Select(s => (s.MaxOfKindPerTeam, s.MaxOfKindNearby, s.MaxNearby)));
        Assert.All(station.PlayerStructures, s => Assert.Equal((3500f, 0.5f, -1, -1), (s.NearbyRadius, s.UseDelaySeconds, s.MaxOfKindPerPilot, s.MaxPerTeam)));
        var post = station.Structures[0];
        Assert.Equal(new[] { ("47", 10, 200L), ("48", 20, 400L) }, post.Products.Select(p => (p.OutputItemId, p.InputQuantity, p.Cost)));
        Assert.All(post.Products, p => Assert.Equal((Alloy, 1), (p.InputItemId, p.OutputQuantity)));
        Assert.Equal(station.Trades.Select(t => (t.InputItemId, t.CreditsPerUnit)), post.Trades.Select(t => (t.InputItemId, t.CreditsPerUnit)));
        Assert.All(post.Trades, t => Assert.Equal(TimeSpan.Zero, t.Duration));
    }

    [Fact]
    public void AKitBuildsTheStructureWhereTheShipIs_AndIsUsedUpOnce()
    {
        var world = World();
        var result = world.BuildStructure(PostKit);
        Assert.True(result.Succeeded);
        var post = Assert.Single(world.BuiltStructures);
        Assert.Same(post, result.Placed);
        Assert.Equal((0, Pilot, 500f, Vector2.Zero), (post.Team, post.BuiltBy, post.Hull, post.Position));
        Assert.Equal(0, world.Cargo.Quantity(PostKit));
        var use = Assert.Single(world.Pickups);
        Assert.Equal((WorldSimulation.StructureUsePilePrefix + post.Id, PostKit, -1), (use.PileId, use.ItemId, use.Quantity));

        Assert.Equal(StructureRefusal.NoKit, world.BuildStructure(PostKit).Refusal);
        Assert.Equal(StructureRefusal.TooSoon, world.BuildStructure(GunSatKit).Refusal);
        Assert.Equal(1, world.Cargo.Quantity(GunSatKit));
        TestWorld.Tick(world, 30); // f[54] = 0.5 s
        Assert.True(world.BuildStructure(GunSatKit).Succeeded);
        Assert.Equal(2, world.Pickups.Count);
    }

    [Fact]
    public void NothingIsBuiltWithoutATeamAKitOrAShip()
    {
        Assert.Equal(StructureRefusal.NoTeam, World(team: null).BuildStructure(PostKit).Refusal);
        Assert.Equal(StructureRefusal.NoKit, World(hold: []).BuildStructure(PostKit).Refusal);
        Assert.Equal(StructureRefusal.NoKit, World().BuildStructure(Alloy).Refusal);
        var dead = World();
        dead.DamagePlayer(float.MaxValue);
        Assert.Equal(StructureRefusal.OutOfGame, dead.BuildStructure(PostKit).Refusal);
        Assert.Equal(1, dead.Cargo.Quantity(PostKit));
        Assert.Empty(dead.Pickups);
    }

    [Fact]
    public void ATeamHasOneOutpost_AndAnotherTeamItsOwn()
    {
        var world = World();
        Assert.True(BuildAt(world, PostKit, 0).Succeeded);
        Assert.Equal(StructureRefusal.TeamKindLimit, BuildAt(world, PostKit, 20_000).Refusal);
        Assert.Equal(1, world.Cargo.Quantity(PostKit));
        world.PlayerTeam = 1;
        Assert.True(BuildAt(world, PostKit, 20_000).Succeeded);
        Assert.Equal(new[] { 0, 1 }, world.BuiltStructures.Select(s => s.Team));
    }

    [Fact]
    public void FourGunSatsStandWithin3500_AndEightPerTeam()
    {
        var world = World();
        for (var i = 0; i < 4; i++) Assert.True(BuildAt(world, GunSatKit, i * 100).Succeeded);
        Assert.Equal(StructureRefusal.NearbyKindLimit, BuildAt(world, GunSatKit, 3499).Refusal);
        for (var i = 0; i < 4; i++) Assert.True(BuildAt(world, GunSatKit, 10_000 + i * 100).Succeeded);
        Assert.Equal(StructureRefusal.TeamKindLimit, BuildAt(world, GunSatKit, 30_000).Refusal);
        // The GunSat also counts every other kind nearby (f[227] = 8), and 4 + 4 are here now.
        for (var i = 0; i < 4; i++) Assert.True(BuildAt(world, BeamSatKit, i * 100, 200).Succeeded);
        Assert.Equal(StructureRefusal.NearbyKindLimit, BuildAt(world, BeamSatKit, 0, 200).Refusal);
        Assert.True(BuildAt(world, PostKit, 0, 400).Succeeded); // the outpost has no such limit
    }

    [Fact]
    public void ABuiltSatelliteSparesItsTeamAndFiresAtOthers()
    {
        var world = World();
        Assert.True(world.BuildStructure(GunSatKit).Succeeded);
        world.RestorePlayer(new Vector2(500, 0), 0, world.Player.Hull);
        TestWorld.Tick(world, 180);
        Assert.Equal(0, world.SatelliteHits);
        world.PlayerTeam = 1;
        TestWorld.Tick(world, 180);
        Assert.True(world.SatelliteHits > 0);
    }

    [Fact]
    public void ASavedSectorKeepsTheStructureItsTeamBuilderAndDamage()
    {
        var world = World(new() { [PostKit] = 1, [GunSatKit] = 2 });
        Assert.True(world.BuildStructure(GunSatKit).Succeeded);
        world.PlayerTeam = 3;
        var damaged = JsonSerializer.Deserialize<SectorSnapshot>(JsonSerializer.Serialize(world.CaptureSector()))!;
        damaged = damaged with { DefenseSatellites = damaged.DefenseSatellites!.Select(s => s with { Hull = 7 }).ToArray() };

        var next = World(team: 3);
        Assert.True(next.RestoreSector(damaged));
        var kept = Assert.Single(next.BuiltStructures);
        Assert.Equal((0, Pilot, 7f, "410"), (kept.Team, kept.BuiltBy, kept.Hull, kept.Kind.VehicleId));
        // The next one gets its own number, so its shots and its use record are never mistaken for the first one's.
        Assert.NotEqual(kept.Id, next.BuildStructure(GunSatKit).Placed!.Id);

        // A build whose data lost the kit drops the structure instead of failing the whole sector.
        var without = new WorldSimulation(TestWorld.Catalog(), Station().CreateCargoCatalog(4_000_000));
        Assert.True(without.RestoreSector(damaged));
        Assert.Empty(without.BuiltStructures);
    }

    private static async Task<StationProfileSession> OpenAsync()
    {
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew(Pilot, 10_000, "2002"))).Status);
        var session = new StationProfileSession(repo, Station(), "2002", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(Pilot)).Succeeded);
        return session;
    }

    private static async Task GrantAsync(StationProfileSession session, string item, int quantity) =>
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("grant", new CargoPickup(int.Parse(item), "p:" + item, item, quantity, 1))).Status);

    [Fact]
    public async Task TheStoreSellsOneTradingPostKit_AndNoSatellites()
    {
        var session = await OpenAsync();
        var (x, y, wallet) = (session.Station.X, session.Station.Y, session.Profile!.Wallet);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(PostKit, 1, x, y)).Status);
        Assert.Equal((wallet - 5000, 1), (session.Profile.Wallet, session.Profile.Inventory[PostKit]));
        Assert.Equal(RejectionReason.CargoCapacityExceeded, (await session.BuyMunitionAsync(PostKit, 1, x, y)).Reason);
        Assert.Equal(RejectionReason.NotForSale, (await session.BuyMunitionAsync(GunSatKit, 1, x, y)).Reason);
        Assert.Equal(TransactionStatus.Applied, (await session.SellMunitionAsync(PostKit, 1, x, y)).Status);
        Assert.Equal(wallet, session.Profile.Wallet);
    }

    [Fact]
    public async Task UsingAKitIsSavedOnce()
    {
        var session = await OpenAsync();
        await GrantAsync(session, GunSatKit, 1);
        var world = World(new() { [GunSatKit] = 1 });
        Assert.True(world.BuildStructure(GunSatKit).Succeeded);
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("w", world.Pickups[0])).Status);
        Assert.True((await session.GrantPickupAsync("w", world.Pickups[0])).IsReplay);
        Assert.False(session.Profile!.Inventory.ContainsKey(GunSatKit));
        Assert.Equal(TransactionKind.UseItems, session.Profile.Ledger[^1].Kind);
    }

    [Fact]
    public async Task AStandingOutpostTradesAndBuildsKits_UntilItIsGone()
    {
        var session = await OpenAsync();
        var station = session.Station;
        var world = World(new() { [PostKit] = 1 });
        world.RestorePlayer(new Vector2(9000, 9000), 0, world.Player.Hull);
        Assert.Null(session.DockedAt(9000, 9000));
        Assert.True(world.BuildStructure(PostKit).Succeeded);
        session.BuiltSites = station.BuiltSites(world.BuiltStructures);
        var site = session.DockedAt(9249, 9000)!;
        Assert.Equal(("built_45", "Rogue Trader Outpost", SiteServices.Trade), (site.StationId, site.Name, site.Service));
        Assert.Null(session.DockedAt(9251, 9000));

        // Refined Tellerium trades at once here; a Trading Post takes 1.5 s.
        await GrantAsync(session, "2004", 3);
        var wallet = session.Profile!.Wallet;
        Assert.Equal(RejectionReason.None, session.OrderTrade("trade_tellerium", 9000, 9000));
        Assert.Equal(TransactionStatus.Applied, (await session.DeliverTradedAsync())!.Value.Result.Status);
        Assert.Equal(wallet + 3 * 55, session.Profile.Wallet);

        Assert.Equal(RejectionReason.InsufficientInventory, (await session.ProduceAsync("build_gunsat", 9000, 9000)).Reason);
        await GrantAsync(session, Alloy, 30);
        wallet = session.Profile.Wallet;
        var made = await session.ProduceAsync("build_gunsat", 9000, 9000);
        Assert.Equal((TransactionStatus.Applied, wallet - 200, 20, 1), (made.Status, session.Profile.Wallet, session.Profile.Inventory[Alloy], session.Profile.Inventory[GunSatKit]));
        Assert.Equal(TransactionKind.Produce, session.Profile.Ledger[^1].Kind);
        // The hold takes one kit of a kind: nothing is charged for a second.
        var before = session.Profile;
        Assert.Equal(RejectionReason.CargoCapacityExceeded, (await session.ProduceAsync("build_gunsat", 9000, 9000)).Reason);
        Assert.Equal(RejectionReason.NotForSale, (await session.ProduceAsync("no_such_product", 9000, 9000)).Reason);
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.ProduceAsync("build_beamsat", 9251, 9000)).Reason);
        // The fixed Trading Posts make nothing.
        var post = station.SitesOffering(SiteServices.Trade)[0];
        Assert.Equal(RejectionReason.NotForSale, (await session.ProduceAsync("build_beamsat", post.X, post.Y)).Reason);
        Assert.Same(before, session.Profile);

        session.BuiltSites = [];
        Assert.Null(session.DockedAt(9000, 9000));
        Assert.Equal(RejectionReason.StationAccessDenied, session.OrderTrade("trade_alloy", 9000, 9000));
        Assert.Equal(20, session.Profile.Inventory[Alloy]);
    }
}
