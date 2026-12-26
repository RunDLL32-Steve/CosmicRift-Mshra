using System.Numerics;
using System.Text.Json;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F055 Rogue Trader Outpost the RT-F056 structures it makes kits for (Micro Refinery, GunSat, BeamSat, Micro Repair Dock) the RT-F057 Defense Manufactory and the RT-F264 Missile Manufactory, over the shipped derived data. The placement order and
/// limits are the emulator's <c>handlePlayerMakeVehicle</c>, the products its <c>produceRequest</c>. Positions and wallets are NEW fixtures.
/// </summary>
public sealed class PlayerStructureTests
{
    private const string Pilot = "rt-f055-pilot", PostKit = "45", GunSatKit = "47", BeamSatKit = "48", RefineryKit = "46", RepairKit = "49", MissileKit = "83", DefenseKit = "85", Nanobots = "2023", Alloy = "2020";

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
        Assert.Equal(new[] { (PostKit, "Trading Post", 5000L, 5000L, 0L), (RefineryKit, "Micro Refinery", 0L, 0L, 2_000_000L),
                (GunSatKit, "GunSat", 0L, 0L, 500_000L), (BeamSatKit, "BeamSat", 0L, 0L, 500_000L), (RepairKit, "Micro Repair Dock", 0L, 0L, 2_000_000L), (MissileKit, "Missile Manufactory", 1200L, 500L, 12_000L), (DefenseKit, "Defense Manufactory", 750L, 200L, 12_000L) },
            station.Structures.Select(s => (s.Id, s.Name, s.Buy, s.Sell, s.UnitWeight)));
        Assert.Equal(new[] { ("413", 500f, "1038"), ("412", 250f, null), ("410", 50f, "1038"), ("411", 75f, "1083"), ("408", 250f, null), ("425", 250f, null), ("427", 250f, null) },
            station.PlayerStructures.Select(s => (s.Kind.VehicleId, s.Kind.MaximumHull, s.Kind.Cannon?.Id)));
        Assert.Equal(new[] { (1, 1, -1), (2, 2, -1), (8, 4, 8), (8, 4, -1), (1, 1, -1), (1, 1, -1), (1, 1, -1) }, station.PlayerStructures.Select(s => (s.MaxOfKindPerTeam, s.MaxOfKindNearby, s.MaxNearby)));
        Assert.All(station.PlayerStructures, s => Assert.Equal((3500f, 0.5f, -1, -1), (s.NearbyRadius, s.UseDelaySeconds, s.MaxOfKindPerPilot, s.MaxPerTeam)));
        var post = station.Structures[0];
        Assert.Equal(new[] { (GunSatKit, 10, 200L), (BeamSatKit, 20, 400L), (RefineryKit, 20, 500L), (RepairKit, 20, 500L) }, post.Products.Select(p => (p.OutputItemId, p.InputQuantity, p.Cost)));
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

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 22, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }

    private static async Task<StationProfileSession> OpenAsync(TimeProvider? time = null)
    {
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew(Pilot, 10_000, "2002"))).Status);
        var session = new StationProfileSession(repo, Station(), "2002", 4_000_000, time: time);
        Assert.True((await session.OpenOrCreateAsync(Pilot)).Succeeded);
        return session;
    }

    private int _grants;

    private async Task GrantAsync(StationProfileSession session, string item, int quantity) =>
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("grant", new CargoPickup(_grants++, "p:" + item, item, quantity, 1))).Status);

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

        Assert.Equal(RejectionReason.InsufficientInventory, (await session.ProduceNowAsync("build_gunsat", 9000, 9000)).Reason);
        await GrantAsync(session, Alloy, 30);
        wallet = session.Profile.Wallet;
        var made = await session.ProduceNowAsync("build_gunsat", 9000, 9000);
        Assert.Equal((TransactionStatus.Applied, wallet - 200, 20, 1), (made.Status, session.Profile.Wallet, session.Profile.Inventory[Alloy], session.Profile.Inventory[GunSatKit]));
        Assert.Equal(TransactionKind.Produce, session.Profile.Ledger[^1].Kind);
        // The hold takes one kit of a kind: nothing is charged for a second.
        var before = session.Profile;
        Assert.Equal(RejectionReason.MaxAllowedExceeded, (await session.ProduceNowAsync("build_gunsat", 9000, 9000)).Reason);
        Assert.Equal(RejectionReason.NotForSale, (await session.ProduceNowAsync("no_such_product", 9000, 9000)).Reason);
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.ProduceNowAsync("build_beamsat", 9251, 9000)).Reason);
        // The fixed Trading Posts make nothing.
        var post = station.SitesOffering(SiteServices.Trade)[0];
        Assert.Equal(RejectionReason.NotForSale, (await session.ProduceNowAsync("build_beamsat", post.X, post.Y)).Reason);
        Assert.Same(before, session.Profile);

        session.BuiltSites = [];
        Assert.Null(session.DockedAt(9000, 9000));
        Assert.Equal(RejectionReason.StationAccessDenied, session.OrderTrade("trade_alloy", 9000, 9000));
        Assert.Equal(20, session.Profile.Inventory[Alloy]);
    }

    [Fact]
    public async Task AMicroRefineryRefinesLikeTheOriginalRefineries()
    {
        var time = new ManualClock();
        var session = await OpenAsync(time);
        var world = World(new() { [RefineryKit] = 1 });
        Assert.True(BuildAt(world, RefineryKit, 9000, 9000).Succeeded);
        session.BuiltSites = session.Station.BuiltSites(world.BuiltStructures);
        await GrantAsync(session, "2003", 4);
        var recipe = session.Station.Refinery!.Recipes.Single(r => r.InputItemId == "2003");
        Assert.Equal(RejectionReason.None, session.OrderRefine(recipe.Id, 9000, 9000));
        Assert.Null(await session.DeliverRefinedAsync());
        time.Advance(TimeSpan.FromSeconds(1.5));
        Assert.Equal(TransactionStatus.Applied, (await session.DeliverRefinedAsync())!.Value.Result.Status);
        Assert.Equal(4, session.Profile!.Inventory[recipe.OutputItemId]);
        Assert.Equal(RejectionReason.StationAccessDenied, session.OrderTrade("trade_tellerium", 9000, 9000));
    }

    [Fact]
    public async Task StructuresBuiltInTheSamePlaceAreAllUsable()
    {
        var time = new ManualClock();
        var session = await OpenAsync(time);
        var station = session.Station;
        var world = World(new() { [PostKit] = 1 });
        foreach (var kit in new[] { PostKit, RefineryKit, RepairKit, DefenseKit })
        {
            if (kit == DefenseKit) world.Cargo.Add(Nanobots, 1);
            Assert.True(BuildAt(world, kit, 9000, 9000).Succeeded, kit);
        }
        session.BuiltSites = station.BuiltSites(world.BuiltStructures);
        Assert.Equal(new[] { "built_45", "built_46", "built_49", "built_85" }, session.SitesAt(9000, 9000).Select(s => s.StationId));
        Assert.Equal("built_45", session.DockedAt(9000, 9000)!.StationId);
        Assert.Empty(session.SitesAt(9251, 9000));

        // Each takes its own orders, named or not.
        await GrantAsync(session, "2003", 4);
        await GrantAsync(session, "2004", 3);
        await GrantAsync(session, Alloy, 25);
        var recipe = station.Refinery!.Recipes.Single(r => r.InputItemId == "2003");
        Assert.Equal(TransactionStatus.Applied, (await session.TradeNowAsync("trade_tellerium", 9000, 9000)).Status);
        Assert.Equal(RejectionReason.StationAccessDenied, session.OrderRefine(recipe.Id, 9000, 9000, "built_45"));
        async Task Timed(Func<RejectionReason> order, Func<Task<TransactionResult>> deliver)
        {
            Assert.Equal(RejectionReason.None, order());
            time.Advance(TimeSpan.FromSeconds(1.5));
            Assert.Equal(TransactionStatus.Applied, (await deliver()).Status);
        }
        await Timed(() => session.OrderRefine(recipe.Id, 9000, 9000), async () => (await session.DeliverRefinedAsync())!.Value.Result);
        await Timed(() => session.OrderRepair("40", 9000, 9000, 10, 50, "built_49"), async () => (await session.DeliverRepairedAsync())!.Value.Result);
        await Timed(() => session.OrderProduct("produce_gunsat_1_25_a", 9000, 9000), async () => (await session.DeliverProducedAsync())!.Value.Result);
        Assert.Equal(1, session.Profile!.Inventory[GunSatKit]);
        Assert.Equal(RejectionReason.NotForSale, session.OrderProduct("build_beamsat", 9000, 9000, "built_85"));
    }

    [Fact]
    public async Task AStructureBuiltAtAFixedSiteKeepsItsOwnPrices()
    {
        var time = new ManualClock();
        var session = await OpenAsync(time);
        var station = session.Station;
        var dock = station.SitesOffering(SiteServices.Repair)[0];
        var world = World(new() { [RepairKit] = 1 });
        Assert.True(BuildAt(world, RepairKit, dock.X, dock.Y).Succeeded);
        session.BuiltSites = station.BuiltSites(world.BuiltStructures);
        Assert.Equal(new[] { dock.StationId, "built_49" }, session.SitesAt(dock.X, dock.Y).Select(s => s.StationId));
        foreach (var (site, price) in new[] { ((string?)null, 20L), ("built_49", 10L), (dock.StationId, 20L) })
        {
            var wallet = session.Profile!.Wallet;
            Assert.Equal(RejectionReason.None, session.OrderRepair("40", dock.X, dock.Y, 10, 50, site));
            time.Advance(TimeSpan.FromSeconds(1.5));
            Assert.Equal(TransactionStatus.Applied, (await session.DeliverRepairedAsync())!.Value.Result.Status);
            Assert.Equal(wallet - price, session.Profile.Wallet);
        }
    }

    [Fact]
    public async Task AMicroRepairDockRepairsForHalfThePrice_AndSellsNoFullRepair()
    {
        var time = new ManualClock();
        var session = await OpenAsync(time);
        var station = session.Station;
        var world = World(new() { [RepairKit] = 1 });
        Assert.True(BuildAt(world, RepairKit, 9000, 9000).Succeeded);
        session.BuiltSites = station.BuiltSites(world.BuiltStructures);
        var site = session.DockedAt(9000, 9000)!;
        Assert.Equal(new[] { ("39", 5L), ("40", 10L), ("41", 50L) }, station.RepairsAt(site.StationId).Select(r => (r.Id, r.Price)));
        Assert.All(station.RepairsAt(site.StationId), r => Assert.Equal(station.Repair(r.Id)!.Price, 2 * r.Price));

        var full = station.Repairs.Single(r => r.RestoresFullHull);
        Assert.Equal(RejectionReason.NotForSale, session.OrderRepair(full.Id, 9000, 9000, 10, 50));
        var wallet = session.Profile!.Wallet;
        Assert.Equal(RejectionReason.None, session.OrderRepair("40", 9000, 9000, 10, 50));
        time.Advance(TimeSpan.FromSeconds(1.5));
        Assert.Equal(TransactionStatus.Applied, (await session.DeliverRepairedAsync())!.Value.Result.Status);
        Assert.Equal(wallet - 10, session.Profile.Wallet);
        // The Repair Docks keep their own prices.
        var dock = station.SitesOffering(SiteServices.Repair)[0];
        Assert.Equal(RejectionReason.None, session.OrderRepair("40", dock.X, dock.Y, 10, 50));
        time.Advance(TimeSpan.FromSeconds(1.5));
        await session.DeliverRepairedAsync();
        Assert.Equal(wallet - 30, session.Profile.Wallet);
    }

    [Fact]
    public void AnUnarmedStructureNeverFires()
    {
        var world = World(new() { [RefineryKit] = 1 });
        Assert.True(world.BuildStructure(RefineryKit).Succeeded);
        world.PlayerTeam = 1;
        TestWorld.Tick(world, 300);
        Assert.Equal(0, world.SatelliteHits);
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void OnlyAManufactoryNeedsTheNanobotControlSystem_WhichIsNotUsedUp()
    {
        var station = Station();
        var tool = Assert.Single(station.Tools);
        Assert.Equal((Nanobots, 5000L, 2500L, 1), (tool.Id, tool.Buy, tool.Sell, tool.MaxCarried));
        Assert.Equal(new[] { MissileKit, DefenseKit }, station.PlayerStructures.Where(s => s.RequiredItemId == Nanobots).Select(s => s.ItemId));

        var world = World(new() { [DefenseKit] = 1 });
        Assert.Equal(StructureRefusal.NeedsItem, world.BuildStructure(DefenseKit).Refusal);
        Assert.Equal(1, world.Cargo.Quantity(DefenseKit));
        world.Cargo.Add(Nanobots, 1);
        Assert.True(world.BuildStructure(DefenseKit).Succeeded);
        Assert.Equal((0, 1), (world.Cargo.Quantity(DefenseKit), world.Cargo.Quantity(Nanobots)));
    }

    [Fact]
    public void AKitForOtherHullsIsNotUsed()
    {
        var station = Station();
        var structures = station.PlayerStructures.Select(s => s.ItemId == GunSatKit ? s with { Hulls = ["2000"] } : s).ToArray();
        WorldSimulation Flying(string hull) => new(TestWorld.Catalog(new ShipDefinition { Id = hull }), station.CreateCargoCatalog(4_000_000),
            new Dictionary<string, int> { [GunSatKit] = 1 }, structures: structures) { PlayerTeam = 0, PilotId = Pilot };
        Assert.Equal(StructureRefusal.WrongHull, Flying("2002").BuildStructure(GunSatKit).Refusal);
        Assert.True(Flying("2000").BuildStructure(GunSatKit).Succeeded);
    }

    [Fact]
    public async Task ADefenseManufactoryMakesASatelliteInOneAndAHalfSeconds_AndNothingIsTakenIfItIsLostFirst()
    {
        var time = new ManualClock();
        var session = await OpenAsync(time);
        var station = session.Station;
        var world = World(new() { [DefenseKit] = 1, [Nanobots] = 1 });
        Assert.True(BuildAt(world, DefenseKit, 9000, 9000).Succeeded);
        session.BuiltSites = station.BuiltSites(world.BuiltStructures);
        Assert.Equal(SiteServices.Build, session.DockedAt(9000, 9000)!.Service);
        await GrantAsync(session, Alloy, 40);
        var products = station.Structures.Single(s => s.Id == DefenseKit).Products;
        Assert.Equal(new[] { (GunSatKit, 25, 0L, 1.5), (BeamSatKit, 35, 0L, 1.5) },
            products.Select(p => (p.OutputItemId, p.InputQuantity, p.Cost, p.Duration.TotalSeconds)));

        var wallet = session.Profile!.Wallet;
        Assert.Equal(RejectionReason.None, session.OrderProduct(products[0].Id, 9000, 9000));
        Assert.Null(await session.DeliverProducedAsync());
        Assert.Equal(40, session.Profile.Inventory[Alloy]);
        Assert.Equal(RejectionReason.SiteBusy, session.OrderProduct(products[1].Id, 9000, 9000));
        time.Advance(TimeSpan.FromSeconds(1.5));
        Assert.Equal(TransactionStatus.Applied, (await session.DeliverProducedAsync())!.Value.Result.Status);
        Assert.Equal((wallet, 15, 1), (session.Profile.Wallet, session.Profile.Inventory[Alloy], session.Profile.Inventory[GunSatKit]));

        await GrantAsync(session, Alloy, 25);
        Assert.Equal(RejectionReason.None, session.OrderProduct(products[1].Id, 9000, 9000));
        session.BuiltSites = [];
        time.Advance(TimeSpan.FromSeconds(1.5));
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.DeliverProducedAsync())!.Value.Result.Reason);
        Assert.Equal(40, session.Profile.Inventory[Alloy]);
    }

    [Fact]
    public async Task AMissileManufactoryTurnsRefinedTelleriumIntoTheMissilesALauncherFires()
    {
        const string RefinedTellerium = "2004", TachyonRockets = "2007", Crystals = "2010";
        var time = new ManualClock();
        var session = await OpenAsync(time);
        var station = session.Station;
        var world = World(new() { [MissileKit] = 1, [Nanobots] = 1 });
        Assert.True(BuildAt(world, MissileKit, 9000, 9000).Succeeded);
        session.BuiltSites = station.BuiltSites(world.BuiltStructures);
        var products = station.Structures.Single(s => s.Id == MissileKit).Products;
        Assert.Equal(new[] { ("2012", 2), ("2013", 1), ("2001", 1), ("2002", 1), (Crystals, 1), ("2017", 1), ("2018", 5), ("2009", 1), (TachyonRockets, 1) },
            products.Select(p => (p.OutputItemId, p.OutputQuantity)));
        Assert.All(products, p => Assert.Equal((RefinedTellerium, 1, 0L, 1.5), (p.InputItemId, p.InputQuantity, p.Cost, p.Duration.TotalSeconds)));
        await GrantAsync(session, RefinedTellerium, 20);
        var rockets = products.Single(p => p.OutputItemId == TachyonRockets).Id;
        for (var made = 1; made <= 12; made++)
        {
            Assert.Equal(RejectionReason.None, session.OrderProduct(rockets, 9000, 9000));
            time.Advance(TimeSpan.FromSeconds(1.5));
            Assert.Equal(TransactionStatus.Applied, (await session.DeliverProducedAsync())!.Value.Result.Status);
            Assert.Equal((made, 20 - made), (session.Profile!.Inventory[TachyonRockets], session.Profile.Inventory[RefinedTellerium]));
        }
        // The thirteenth would pass the original carry limit of 12: nothing is taken for it.
        if (session.OrderProduct(rockets, 9000, 9000) == RejectionReason.None)
        {
            time.Advance(TimeSpan.FromSeconds(1.5));
            Assert.NotEqual(TransactionStatus.Applied, (await session.DeliverProducedAsync())!.Value.Result.Status);
        }
        Assert.Equal((12, 8), (session.Profile!.Inventory[TachyonRockets], session.Profile.Inventory[RefinedTellerium]));
    }

    [RequiresOriginalAssetsFact]
    public void TheMunitionsManufactoryIsLeftOut_BecauseNoHullCanUseItsKit()
    {
        var root = OriginalAssets.Root!;
        var munitions = OriginalItemCatalog.Load(root).ById(84);
        Assert.Empty(OriginalSkills(munitions, root));
        Assert.DoesNotContain(Station().Structures, s => s.Id == "84");
    }

    private static IEnumerable<int> OriginalSkills(OriginalItem item, string root)
    {
        var logic = OriginalSkillLogic.Parse(item.Record.Value(5));
        return OriginalHullCatalog.Load(root).Hulls.Select(h => h.SkillId).Where(skill => logic.Evaluate(s => s == skill, _ => false));
    }
}
