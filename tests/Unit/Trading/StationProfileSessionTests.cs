using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// Queue M8 client boundary: the station session the Godot HUD and station screen drive, over the shipped derived Trading
/// Outpost (data/stations/trading_outpost.json). Wallets granted below are NEW test fixtures.
/// </summary>
public sealed class StationProfileSessionTests
{
    private const string Profile = "m8-pilot";
    private const float FullHull = 100f;

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    /// <summary>The first original Trading Post (goods sell only there) and Repair Dock (repairs only there).</summary>
    private static ServiceSite Post(StationDefinition station) => station.SitesOffering(SiteServices.Trade)[0];
    private static ServiceSite Dock(StationDefinition station) => station.SitesOffering(SiteServices.Repair)[0];

    [Fact]
    public async Task Services_AreSplitBetweenTradingPostsRepairDocksAndStores()
    {
        // Steve, Nov 4 2026: goods sell at the original Trading Posts and repairs are bought at the Repair Docks.
        var station = LoadStation();
        var session = await OpenAsync(station: station);
        var trade = station.Trades.OrderByDescending(t => t.CreditsPerUnit).First();
        await Give(session, trade.InputItemId, 10);
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.SellAsync(trade.InputItemId, 1, station.X, station.Y)).Reason);
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.SellAsync(trade.InputItemId, 1, Dock(station).X, Dock(station).Y)).Reason);
        foreach (var post in station.SitesOffering(SiteServices.Trade))
        {
            Assert.Equal(post, session.DockedAt(post.X, post.Y));
            Assert.Equal(TransactionStatus.Applied, (await session.SellAsync(trade.InputItemId, 1, post.X, post.Y)).Status);
        }
        var repair = station.Repairs[0];
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.RepairAsync(repair.Id, station.X, station.Y, 60, FullHull)).Reason);
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.RepairAsync(repair.Id, Post(station).X, Post(station).Y, 60, FullHull)).Reason);
        foreach (var dock in station.SitesOffering(SiteServices.Repair))
            Assert.Equal(TransactionStatus.Applied, (await session.RepairAsync(repair.Id, dock.X, dock.Y, 60, FullHull)).Status);
        Assert.Equal(TransactionStatus.Applied, (await session.SellAsync(trade.InputItemId, 8, Post(station).X, Post(station).Y)).Status);
        // Upgrades and hulls sell at every team's home store, never at a Trading Post or Repair Dock.
        var cheapest = station.Upgrades.Where(u => u.Effect != UpgradeEffect.None).OrderBy(u => u.Price).First();
        Assert.True(session.Profile!.Wallet >= cheapest.Price, $"{session.Profile.Wallet} credits cannot buy {cheapest.Name} at {cheapest.Price}.");
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.BuyUpgradeAsync(cheapest.Id, Post(station).X, Post(station).Y)).Reason);
        var store = station.SitesOffering(SiteServices.Store)[^1];
        Assert.NotEqual(station.StationId, store.StationId);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(cheapest.Id, store.X, store.Y)).Status);
    }

    [Fact]
    public void ShippedOutposts_StandOnTheirOriginalTerrains()
    {
        var station = LoadStation();
        var map = TestWorld.RogueMap;
        Assert.Equal(new[] { "trading_post_a", "trading_post_b" }, station.SitesOffering(SiteServices.Trade).Select(s => s.StationId));
        Assert.Equal(new[] { 36, 37, 38, 39, 58 }, station.SitesOffering(SiteServices.Repair).Select(s => s.LioRow));
        Assert.Equal(new[] { "Cold Harbor", "Northern Cross", "Cassandra", "Yankee Station" }, station.SitesOffering(SiteServices.Store).Select(s => s.Name));
        foreach (var site in station.ServiceSites)
        {
            var at = new System.Numerics.Vector2(site.X, site.Y);
            Assert.False(map.IsBlocked(at), $"{site.Name} stands on a wall.");
            var expected = site.Service switch { SiteServices.Trade or SiteServices.Refine => 15, SiteServices.Repair => 9, _ => 10 };
            Assert.Equal(expected, map.TerrainAt(at));
        }
        // No two sites overlap, so the ship is never docked at two at once.
        foreach (var a in station.ServiceSites)
        foreach (var b in station.ServiceSites.Where(b => b != a))
            Assert.True(System.Numerics.Vector2.Distance(new(a.X, a.Y), new(b.X, b.Y)) > a.DockRadius + b.DockRadius, $"{a.Name} overlaps {b.Name}.");
        // Every team's home store is a store of this station.
        foreach (var team in TestWorld.RogueCatalog().Sector.Teams.Where(t => t.HasHomeStation))
            Assert.Contains(station.SitesOffering(SiteServices.Store), s => s.StationId == team.HomeStationId);
    }

    [Fact]
    public void ShippedRepairDockA_MatchesLioRow36Derivation()
    {
        var station = LoadStation();
        var site = Assert.Single(station.ServiceSites, s => s.StationId == "repair_dock_a");
        Assert.Single(station.ServiceSites, s => s.LioRow == 36);
        Assert.Single(station.ServiceSites, s => s.Name == "Repair Dock A");
        Assert.Single(station.SitesOffering(SiteServices.Repair), s => s.StationId == "repair_dock_a");
        Assert.Equal(("repair_dock_a", "Repair Dock A", SiteServices.Repair, 1760f, 2976f, 250f, 36),
            (site.StationId, site.Name, site.Service, site.X, site.Y, site.DockRadius, site.LioRow));
        // LIO row 36 is (1808, 3024); the shipped site is that point minus the 48-pixel LVL offset.
        Assert.Equal((1808 - 48, 3024 - 48), ((int)site.X, (int)site.Y));

        // Repeated load returns the same shipped site.
        var again = Assert.Single(LoadStation().ServiceSites, s => s.StationId == "repair_dock_a");
        Assert.Equal((site.Name, site.Service, site.X, site.Y, site.DockRadius, site.LioRow),
            (again.Name, again.Service, again.X, again.Y, again.DockRadius, again.LioRow));
    }

    private static async Task<StationProfileSession> OpenAsync(IProfileRepository? repo = null, StationDefinition? station = null, string hull = "starter_interceptor")
    {
        var session = new StationProfileSession(repo ?? new InMemoryProfileRepository(), station ?? LoadStation(), hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(Profile)).Succeeded);
        return session;
    }

    private static async Task Give(StationProfileSession session, string item, int quantity)
    {
        var pickup = new CargoPickup(0, "fixture-pile", item, quantity, 0);
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync(Guid.NewGuid().ToString("N"), pickup)).Status);
    }

    [Fact]
    public void ShippedDefinition_IsDerivedAndInternallyConsistent()
    {
        var station = LoadStation();

        Assert.Equal("ORIGINAL+NEW", station.EvidenceClassification);
        Assert.NotEmpty(station.NewValues);
        var cargo = station.CreateCargoCatalog(TestCargo.Capacity);
        Assert.All(station.Collectibles, pile => Assert.True(cargo.IsKnown(pile.ItemId)));
        Assert.All(station.Trades, t => Assert.Equal(t.CreditsPerUnit, station.SellPrice(t.InputItemId)));
        var sector = TestWorld.RogueCatalog().Sector; // the game spawns inside the Cold Harbor dock
        Assert.True(Docking.IsDocked(station.Site, sector.PlayerSpawn.X, sector.PlayerSpawn.Y));
    }

    [Fact]
    public void Definition_RejectsNonPositiveRepair()
    {
        const string json = """{ "stationId": "s", "name": "S", "dockRadius": 5, "repairs": [ { "id": "r", "name": "R", "price": 1, "hullPoints": 0 } ] }""";
        Assert.Throws<InvalidDataException>(() => StationDefinition.FromJson(json));
    }

    [Fact]
    public async Task OpenOrCreate_CreatesWithStartingWallet_ThenLoadsExisting()
    {
        var repo = new InMemoryProfileRepository();
        var station = LoadStation();
        var session = new StationProfileSession(repo, station, "starter_interceptor", TestCargo.Capacity);

        var first = await session.OpenOrCreateAsync(Profile);
        Assert.True(first.Succeeded && first.Created);
        Assert.Equal(station.StartingWallet, session.Profile!.Wallet);
        Assert.Null(session.Profile.Ship);

        var again = await new StationProfileSession(repo, station, "starter_interceptor", TestCargo.Capacity).OpenOrCreateAsync(Profile);
        Assert.True(again.Succeeded);
        Assert.False(again.Created);
    }

    [Fact]
    public async Task SellUpgrade_AtTheStore_PaysRawResale_AndUnfitsTheModule()
    {
        // RT-F049: the shipped station carries ITM f[15] for every upgrade; SuperBoosters buy 10000, resale 7500.
        var station = LoadStation();
        var boosters = station.Upgrades.Single(u => u.Name == "SuperBoosters");
        var armour = station.Upgrades.Single(u => u.Name == "Duraplas Armor");
        Assert.Equal((10000L, (long?)7500), (boosters.Price, boosters.Sell));
        Assert.Equal((long?)0, armour.Sell); // every original armour resells for 0 credits (legal 0-credit sale)
        var repo = new InMemoryProfileRepository();
        await repo.CreateAsync(PlayerProfile.CreateNew(Profile, 30000, "2011")); // Excelsior: SuperBoosters' f[5] excludes the Asp starter hull (RT-F161–F163 gating)
        var session = await OpenAsync(repo, station, hull: "2011");
        var wallet = session.Profile!.Wallet;
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(boosters.Id, station.X, station.Y)).Status);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(armour.Id, station.X, station.Y)).Status);
        Assert.Contains(armour.Id, UpgradeEffects.Active(station, session.Profile!.Upgrades).Select(u => u.Id));

        // Not at a Trading Post, and not while out of range.
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.SellUpgradeAsync(boosters.Id, Post(station).X, Post(station).Y)).Reason);

        var sold = await session.SellUpgradeAsync(boosters.Id, station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, sold.Status);
        Assert.Equal(7500, sold.CurrencyDelta);
        Assert.Equal(wallet - 10000 - armour.Price + 7500, session.Profile!.Wallet);
        Assert.DoesNotContain(boosters.Id, session.Profile.Upgrades);

        var armourSold = await session.SellUpgradeAsync(armour.Id, station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, armourSold.Status);
        Assert.Equal(0, armourSold.CurrencyDelta);
        Assert.Empty(session.Profile!.Upgrades);
        Assert.Empty(UpgradeEffects.Active(station, session.Profile.Upgrades)); // the armour no longer applies
        Assert.Equal(RejectionReason.UpgradeNotOwned, (await session.SellUpgradeAsync(armour.Id, station.X, station.Y)).Reason);

        // Sold modules can be bought again, and a reload keeps the sale.
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(boosters.Id, station.X, station.Y)).Status);
        Assert.Equal(7500, session.UpgradeResale(boosters.Id));
    }

    [Fact]
    public void ShippedStation_RecordsBuyResaleDropAndCapFlags_AndNeverOffersAFreeUpgrade()
    {
        var station = LoadStation();
        Assert.All(station.Upgrades, u => Assert.Equal(-1, u.MaxAllowed)); // one of each; ownership is a set
        Assert.All(station.Upgrades, u => Assert.False(u.Droppable));
        Assert.All(station.Upgrades, u => Assert.NotNull(u.Sell)); // no upgrade row of the pinned ITM has f[15] -1
        var prices = station.CreatePriceTable();
        var store = station.StationId;
        foreach (var u in station.Upgrades)
        {
            Assert.Equal(u.Price > 0, prices.TryGetUpgradePrice(store, u.Id, out _));
            Assert.True(prices.TryGetUpgradeSellPrice(store, u.Id, out var resale));
            Assert.Equal(u.Sell, resale);
        }
        Assert.False(prices.TryGetUpgradeSellPrice(Post(station).StationId, station.Upgrades[0].Id, out _)); // resale is a store service
        // Raw droppable flags: the three mined ores and the wreckage can be dropped, refined goods cannot.
        Assert.Equal(["2003", "2005", "2008", "2019"], station.Goods.Where(g => g.Droppable).Select(g => g.Id).ToArray());
    }

    [Fact]
    public async Task TradingOutpost_PaysRecipeCreditsPerUnit_AndUpgradeUsesOriginalPrice()
    {
        var station = LoadStation();
        var session = await OpenAsync(station: station);
        var trade = station.Trades.OrderByDescending(t => t.CreditsPerUnit).First();
        await Give(session, trade.InputItemId, 9);

        var sold = await session.SellAsync(trade.InputItemId, 9, Post(station).X, Post(station).Y);

        Assert.Equal(TransactionStatus.Applied, sold.Status);
        Assert.Equal(station.StartingWallet + 9 * trade.CreditsPerUnit, session.Profile!.Wallet);
        var affordable = station.Upgrades.Where(u => u.Price <= session.Profile.Wallet).OrderBy(u => u.Price).First();
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(affordable.Id, station.X, station.Y)).Status);
        Assert.Equal(station.StartingWallet + 9 * trade.CreditsPerUnit - affordable.Price, session.Profile.Wallet);
        Assert.Equal(RejectionReason.UpgradeAlreadyOwned, (await session.BuyUpgradeAsync(affordable.Id, station.X, station.Y)).Reason);
    }

    [Fact]
    public async Task ResourceWithoutRecipe_IsNotTraded()
    {
        var station = LoadStation();
        var session = await OpenAsync(station: station);
        var noRecipe = station.Goods.First(g => station.Trades.All(t => t.InputItemId != g.Id));
        await Give(session, noRecipe.Id, 1);

        Assert.Equal(RejectionReason.NotForSale, (await session.SellAsync(noRecipe.Id, 1, Post(station).X, Post(station).Y)).Reason);
        Assert.Equal(RejectionReason.NotForSale, (await session.BuyAsync(noRecipe.Id, 1, Post(station).X, Post(station).Y)).Reason);
    }

    [Theory]
    [InlineData(FullHull)]
    [InlineData(0f)]
    public async Task Repair_AtFullHullOrDestroyed_IsRefusedWithoutCharge(float hull)
    {
        var station = LoadStation();
        var session = await OpenAsync(station: station);
        await Give(session, station.Trades[0].InputItemId, 20);
        await session.SellAsync(station.Trades[0].InputItemId, 20, Post(station).X, Post(station).Y);
        var before = session.Profile!;

        var result = await session.RepairAsync(station.Repairs[^1].Id, Dock(station).X, Dock(station).Y, hull, FullHull);

        Assert.Equal(RejectionReason.NothingToRepair, result.Reason);
        Assert.Same(before, session.Profile);
    }

    [Fact]
    public async Task Repair_WhenDamaged_ChargesAndReportsOriginalAmount()
    {
        var station = LoadStation();
        var session = await OpenAsync(station: station);
        var trade = station.Trades.OrderByDescending(t => t.CreditsPerUnit).First();
        await Give(session, trade.InputItemId, 5);
        await session.SellAsync(trade.InputItemId, 5, Post(station).X, Post(station).Y);
        var minor = station.Repairs[0];
        var wallet = session.Profile!.Wallet;

        Assert.Equal(TransactionStatus.Applied, (await session.RepairAsync(minor.Id, Dock(station).X, Dock(station).Y, 60, FullHull)).Status);
        Assert.Equal(wallet - minor.Price, session.Profile.Wallet);
        Assert.Equal(minor.HullPoints, session.RepairHullPoints(minor.Id, 100f));
    }

    [Fact]
    public async Task StationServices_OutsideDockRadius_AreRefused()
    {
        var station = LoadStation();
        var session = await OpenAsync(station: station, hull: station.Upgrades[0].Hulls[0]); // eligible hull, so the dock check is what refuses
        var trade = station.Trades[0];
        await Give(session, trade.InputItemId, 2);
        var before = session.Profile;
        var far = station.X + station.DockRadius + 1;

        Assert.False(session.IsDocked(far, station.Y));
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.SellAsync(trade.InputItemId, 1, far, station.Y)).Reason);
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.RepairAsync(station.Repairs[0].Id, far, station.Y, 50, FullHull)).Reason);
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.BuyUpgradeAsync(station.Upgrades[0].Id, far, station.Y)).Reason);
        Assert.Same(before, session.Profile);
    }

    [Fact]
    public async Task GrantPickup_AppliesOnce_AndRespectsCapacity()
    {
        var station = LoadStation();
        var session = await OpenAsync(station: station);
        var pile = station.Collectibles[0];
        var pickup = new CargoPickup(0, pile.Id, pile.ItemId, 5, 5); // two grants of a full 9-unit Wreckage pile would exceed the Asp hold

        var granted = await session.GrantPickupAsync("sector-a", pickup);
        Assert.Equal(TransactionStatus.Applied, granted.Status);
        Assert.Equal(pickup.Quantity, session.Profile!.Inventory[pile.ItemId]);
        Assert.Equal("pickup-sector-a-0", granted.TransactionId);
        Assert.Contains(session.Profile.Ledger, e => e.TransactionId == granted.TransactionId);
        var replay = await session.GrantPickupAsync("sector-a", pickup);
        Assert.True(replay.IsReplay);
        Assert.Equal(pickup.Quantity, session.Profile!.Inventory[pile.ItemId]);
        // The same sequence in another sector instance is a different pickup.
        Assert.False((await session.GrantPickupAsync("sector-b", pickup)).IsReplay);
        Assert.Equal(2 * pickup.Quantity, session.Profile!.Inventory[pile.ItemId]);

        var heavy = station.Goods.OrderByDescending(g => g.UnitWeight).First();
        var overflow = await session.GrantPickupAsync("sector-a", new CargoPickup(1, "x", heavy.Id, (int)(TestCargo.Capacity / heavy.UnitWeight) + 1, 9));
        Assert.Equal(RejectionReason.CargoCapacityExceeded, overflow.Reason);
    }

    [Fact]
    public async Task Upgrade_ThatWouldNotBecomeActive_IsRefusedWithoutCharge()
    {
        var station = LoadStation();
        var session = await OpenAsync(station: station, hull: "2011"); // Super AfterBurners' f[5] excludes the Asp starter hull (RT-F161–F163 gating)
        var trade = station.Trades.OrderByDescending(t => t.CreditsPerUnit).First();
        for (var round = 0; round < 3; round++) // 9,000 credits; the hold takes 20 units at a time
        {
            await Give(session, trade.InputItemId, 10);
            await session.SellAsync(trade.InputItemId, 10, Post(station).X, Post(station).Y);
        }
        var hyper = station.Upgrades.Single(u => u.Name == "Hyper AfterBurners");   // 7,500, same held category
        var turbo = station.Upgrades.Single(u => u.Name == "Turbo AfterBurners");   // 2,500, same held category
        var super = station.Upgrades.Single(u => u.Name == "Super AfterBurners");   // 5,000, same held category
        Assert.Equal(turbo.HeldCategory, super.HeldCategory);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(super.Id, station.X, station.Y)).Status);
        var before = session.Profile!;

        Assert.Equal(RejectionReason.UpgradeSlotHeld, (await session.BuyUpgradeAsync(turbo.Id, station.X, station.Y)).Reason);
        Assert.Equal(super.Id, session.SlotHolder(turbo.Id)!.Id);
        // RT-F054: the shipped station now has no no-effect upgrade — Beacon, Controlled and Gate are key actions, so
        // they are purchasable (UpgradeRefusal None) rather than UpgradeHasNoEffect. A synthetic no-effect upgrade is
        // covered in HyperBeaconControlledGateTests.
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal(WarpAbility.BeaconId));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal(WarpAbility.ControlledId));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal(WarpAbility.GateId));
        Assert.Same(before, session.Profile);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal(hyper.Id)); // a higher-priced item in the slot would become active
    }

    [Fact]
    public async Task ShipCondition_IsSaved_AndSurvivesRelaunch()
    {
        using var dir = new TempDirectory();
        var station = LoadStation();
        PlayerProfile beforeExit;
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(repo, station);
            await Give(session, station.Trades[0].InputItemId, 3);
            var saved = await session.SaveShipAsync(42.5f, -120f, 33f, 1.25f);
            Assert.True(saved.Saved);
            Assert.Equal(new ShipCondition(42.5f, -120f, 33f, 1.25f), session.Profile!.Ship);
            Assert.Equal(saved.Revision, session.Profile.Revision);
            var unchanged = await session.SaveShipAsync(42.5f, -120f, 33f, 1.25f);
            Assert.Equal(saved.Revision, unchanged.Revision); // identical condition is not rewritten
            Assert.True((await session.ReloadAsync()).Succeeded);
            beforeExit = session.Profile!;
        }

        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(repo, station);
            var after = session.Profile!;
            Assert.Equal(beforeExit.Revision, after.Revision);
            Assert.Equal(beforeExit.Wallet, after.Wallet);
            Assert.Equal(beforeExit.Inventory.ToArray(), after.Inventory.ToArray());
            Assert.Equal(beforeExit.Ship, after.Ship);
        }
    }

    [Fact]
    public async Task ShipCondition_RejectsNonFiniteValues()
    {
        var session = await OpenAsync();
        var before = session.Profile;

        var result = await session.SaveShipAsync(float.NaN, 0, 0, 0);

        Assert.False(result.Saved);
        Assert.Equal(RejectionReason.InvalidRequest, result.Reason);
        Assert.Same(before, session.Profile);
    }

    [Fact]
    public async Task CorruptSave_IsReportedAndNeverReplacedWithAFreshProfile()
    {
        using var dir = new TempDirectory();
        var station = LoadStation();
        File.WriteAllText(dir.File(Profile + ".profile.json"), "{ not json");
        using var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn);
        var session = new StationProfileSession(repo, station, null, TestCargo.Capacity);

        var outcome = await session.OpenOrCreateAsync(Profile);

        Assert.False(outcome.Succeeded || outcome.Created);
        Assert.Equal(ProfileLoadStatus.Corrupt, outcome.Status);
        Assert.Null(session.Profile);
        Assert.Equal(RejectionReason.ProfileNotOpen, (await session.BuyUpgradeAsync(station.Upgrades[0].Id, station.X, station.Y)).Reason);
    }

    [Fact]
    public void CargoHold_ReplaceContents_MatchesAuthoritativeInventory()
    {
        var catalog = new CargoCatalog(20, [new CargoItemDefinition("a", 2), new CargoItemDefinition("b", 1)]);
        var hold = new CargoHold(catalog, [new("a", 3)]);

        hold.ReplaceContents([new("b", 4)]);

        Assert.Equal(0, hold.Quantity("a"));
        Assert.Equal(4, hold.Quantity("b"));
        Assert.Equal(4, hold.TotalWeight);
        Assert.Throws<ArgumentException>(() => hold.ReplaceContents([new("unknown", 1)]));
        Assert.Equal(4, hold.Quantity("b"));
    }

    [Fact]
    public void ApplyPlayerDefinition_ChangesStatsInPlace_WithoutRespawningTheWorld()
    {
        var station = LoadStation();
        var world = new WorldSimulation(TestWorld.ExternalCatalog(), station.CreateCargoCatalog(TestCargo.Capacity));
        world.RestorePlayer(new System.Numerics.Vector2(30, -40), 0.25f, 10);
        TestWorld.Tick(world, 5, new ShipInput(1, 0, false));
        var (position, velocity, piles) = (world.Player.Position, world.Player.Velocity, world.Collectibles.Count);
        var faster = UpgradeEffects.Apply(world.Player.Definition, station, [station.Upgrades.Single(u => u.Name == "Turbo AfterBurners").Id]);

        world.ApplyPlayerDefinition(faster);

        Assert.Same(faster, world.Player.Definition);
        Assert.Equal(position, world.Player.Position);
        Assert.Equal(velocity, world.Player.Velocity);
        Assert.Equal(10, world.Player.Hull); // not refilled, so a destroyed ship (hull 0) stays destroyed too
        Assert.Equal(piles, world.Collectibles.Count);
        Assert.Throws<ArgumentException>(() => world.ApplyPlayerDefinition(faster with { Radius = faster.Radius + 1 }));
    }

    [Fact]
    public void RepairAndRestore_ClampToMaximum_AndRejectBadValues()
    {
        var world = new WorldSimulation(TestWorld.ExternalCatalog());
        var max = world.Player.Definition.Defense.MaximumHull;

        Assert.Equal(0, world.RepairPlayerHull(50));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.RepairPlayerHull(float.NaN));
        Assert.True(world.RestorePlayer(new System.Numerics.Vector2(10, -20), 0.5f, max / 2));
        Assert.Equal(max / 2, world.Player.Hull);
        Assert.Equal(new System.Numerics.Vector2(10, -20), world.Player.Position);
        Assert.Equal(max / 2, world.RepairPlayerHull(max * 3));
        Assert.False(world.RestorePlayer(new System.Numerics.Vector2(0, 0), 0, 0)); // a destroyed save keeps the fresh spawn
    }
}
