using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F047 Repair Docks: the VEH id 407 ComputerProduct blocks ('Repair 5 Hull Points' for 10, 'Repair 10 Hull Points' for 20,
/// 'Remove Armor' for 100, each Time 150 x 10 ms) used within CFG ComputerProduceRadius=250, with Steve's NEW Full Repair kept.
/// Wallets granted below are NEW test fixtures. RT-F047 stays open.
/// </summary>
public sealed class RepairDockTests
{
    private const string Profile = "rt-f047-pilot";
    private const float FullHull = 50f;

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }

    private static async Task<StationProfileSession> OpenAsync(ManualClock clock, IProfileRepository? repo = null)
    {
        var session = new StationProfileSession(repo ?? new InMemoryProfileRepository(), LoadStation(), "starter_interceptor", TestCargo.Capacity, time: clock);
        Assert.True((await session.OpenOrCreateAsync(Profile)).Succeeded);
        return session;
    }

    /// <summary>Earns credits by trading Wreckage (instant, 300 each) at the first Trading Post.</summary>
    private static async Task Earn(StationProfileSession session, int wreckage)
    {
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync(Guid.NewGuid().ToString("N"), new CargoPickup(0, "fixture", "2008", wreckage, 0))).Status);
        var post = session.Station.SitesOffering(SiteServices.Trade)[0];
        Assert.Equal(TransactionStatus.Applied, (await session.TradeNowAsync(session.Station.Trades.Single(t => t.InputItemId == "2008").Id, post.X, post.Y)).Status);
    }

    [Fact]
    public void ShippedStation_SellsTheOriginalRepairDockServices()
    {
        var station = LoadStation();
        Assert.Equal(new[] { ("39", "Repair 5 Hull Points", 10L, 5f, 150), ("40", "Repair 10 Hull Points", 20L, 10f, 150), ("41", "Remove Armor", 100L, 0f, 150), ("43", "Full Repair", 500L, 50f, 0) },
            station.Repairs.Select(r => (r.Id, r.Name, r.Price, r.HullPoints, r.Time)));
        Assert.True(station.Repair("41")!.RemovesUpgrade);
        Assert.All(station.Repair("41")!.RemovesUpgrades!, id => Assert.Equal(OriginalArmor.ArmorCategory, station.Upgrades.Single(u => u.Id == id).Family));
        Assert.True(station.Repair("43")!.RestoresFullHull);
        var docks = station.SitesOffering(SiteServices.Repair);
        Assert.Equal(5, docks.Count);
        Assert.All(docks, d => Assert.Equal(250, d.DockRadius)); // CFG [Vehicle] ComputerProduceRadius
    }

    [Fact]
    public async Task HullRepair_IsChargedAndDeliveredAfterTheOriginalTime_OnlyAtARepairDock()
    {
        var clock = new ManualClock();
        var session = await OpenAsync(clock);
        await Earn(session, 1);
        var dock = session.Station.SitesOffering(SiteServices.Repair)[0];
        var wallet = session.Profile!.Wallet;

        Assert.Equal(RejectionReason.StationAccessDenied, session.OrderRepair("39", session.Station.X, session.Station.Y, 30, FullHull));
        Assert.Equal(RejectionReason.StationAccessDenied, session.OrderRepair("39", dock.X + 251, dock.Y, 30, FullHull));
        Assert.Equal(RejectionReason.NothingToRepair, session.OrderRepair("39", dock.X, dock.Y, FullHull, FullHull));
        Assert.Equal(RejectionReason.NothingToRepair, session.OrderRepair("39", dock.X, dock.Y, 0, FullHull));
        Assert.Equal(RejectionReason.NotForSale, session.OrderRepair("no_such_repair", dock.X, dock.Y, 30, FullHull));

        Assert.Equal(RejectionReason.None, session.OrderRepair("39", dock.X + 249, dock.Y, 30, FullHull));
        Assert.Equal(RejectionReason.SiteBusy, session.OrderRepair("40", dock.X, dock.Y, 30, FullHull)); // one repair at a time
        Assert.Null(await session.DeliverRepairedAsync());
        Assert.Equal(wallet, session.Profile!.Wallet); // nothing is charged until delivery

        clock.Advance(TimeSpan.FromMilliseconds(1499));
        Assert.False(session.RepairOrderDue);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        var (order, result) = (await session.DeliverRepairedAsync())!.Value;
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal("39", result.RepairId);
        Assert.Null(result.UpgradeId);
        Assert.Equal(wallet - 10, session.Profile!.Wallet);
        Assert.Equal(5f, session.RepairHullPoints(order.Repair.Id, FullHull));
        Assert.Empty(session.RepairOrders);
    }

    [Fact]
    public async Task ATimedRepairWaitsForATimedTradeOrRefine()
    {
        var clock = new ManualClock();
        var session = await OpenAsync(clock);
        await Earn(session, 2);
        await session.GrantPickupAsync("o", new CargoPickup(1, "p:o", "2003", 3, 1));
        var refinery = session.Station.Refinery!;
        Assert.Equal(RejectionReason.None, session.OrderRefine(refinery.Recipes.Single(r => r.InputItemId == "2003").Id, refinery.X, refinery.Y));
        var dock = session.Station.SitesOffering(SiteServices.Repair)[0];
        Assert.Equal(RejectionReason.SiteBusy, session.OrderRepair("39", dock.X, dock.Y, 30, FullHull));
        // Steve's Full Repair is instant, so it is not held up by the busy line.
        Assert.Equal(TransactionStatus.Applied, (await session.RepairNowAsync("43", dock.X, dock.Y, 30, FullHull)).Status);
    }

    [Fact]
    public async Task RemoveArmor_TakesOffTheFittedArmour_ForItsOriginalCost()
    {
        var clock = new ManualClock();
        var session = await OpenAsync(clock);
        for (var i = 0; i < 8; i++) await Earn(session, 5); // 12,000 credits, five Wreckage at a time to fit the hold
        var dock = session.Station.SitesOffering(SiteServices.Repair)[0];
        var remove = session.Station.Repair("41")!;

        // No armour fitted: refused and never charged (the emulator's applyUpgradeItem would do nothing).
        Assert.Equal(RejectionReason.NothingToRepair, session.OrderRepair(remove.Id, dock.X, dock.Y, FullHull, FullHull));
        Assert.Equal(RejectionReason.NothingToRepair, (await session.RepairAsync(remove.Id, dock.X, dock.Y, 30, FullHull)).Reason);

        var armour = session.Station.Upgrades.Single(u => u.Name == "Duraplas Armor");
        var store = session.Station.SitesOffering(SiteServices.Store)[0];
        var bought = await session.BuyUpgradeAsync(armour.Id, store.X, store.Y);
        Assert.True(bought.Status == TransactionStatus.Applied, $"{bought.Reason} wallet {session.Profile!.Wallet}");
        var booster = session.Station.Upgrades.Single(u => u.Name == "TurboBoosters");
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(booster.Id, store.X, store.Y)).Status);
        var wallet = session.Profile!.Wallet;

        // Removing armour needs no hull damage: it is not a hull repair.
        Assert.Equal(RejectionReason.None, session.OrderRepair(remove.Id, dock.X, dock.Y, FullHull, FullHull));
        clock.Advance(TimeSpan.FromSeconds(1.5));
        var (_, result) = (await session.DeliverRepairedAsync())!.Value;
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(armour.Id, result.UpgradeId);
        Assert.Equal(wallet - 100, session.Profile!.Wallet);
        Assert.DoesNotContain(armour.Id, session.Profile.Upgrades);
        Assert.Contains(booster.Id, session.Profile.Upgrades); // only armour is removed
        Assert.Equal(0f, session.RepairHullPoints(remove.Id, FullHull));

        // A replay of the same transaction id returns the first outcome and charges nothing more.
        await session.ReloadAsync();
        Assert.DoesNotContain(armour.Id, session.Profile!.Upgrades);
        Assert.Equal(wallet - 100, session.Profile.Wallet);
    }

    [Fact]
    public void RemoveArmor_TakesOffTheActiveArmour_NotTheFirstInTheOriginalInputOrder()
    {
        var station = LoadStation();
        var remove = station.Repair("41")!;
        string Id(string name) => station.Upgrades.Single(u => u.Name == name).Id;
        string[] owned = [Id("Maxilite Armor"), Id("Sillicate Armor")];
        // The original input order lists Maxilite (2,000) before Sillicate (12,000); Sillicate is the one in force.
        Assert.True(remove.RemovesUpgrades!.ToList().IndexOf(owned[0]) < remove.RemovesUpgrades!.ToList().IndexOf(owned[1]));
        Assert.Equal(owned[1], station.RemovalOrder(remove).First(owned.Contains));
        Assert.Equal(UpgradeEffects.Active(station, owned).Single().Id, station.RemovalOrder(remove).First(owned.Contains));

        var dock = station.SitesOffering(SiteServices.Repair)[0].StationId;
        Assert.True(station.CreatePriceTable().TryGetRepairRemovals(dock, "41", out var ids));
        Assert.Equal(owned[1], ids.First(owned.Contains));
        Assert.Equal(remove.RemovesUpgrades!.OrderBy(i => i), ids.OrderBy(i => i)); // same nine upgrades, reordered
    }

    [Fact]
    public void PriceTable_RemovesTheFirstOwnedListedUpgrade()
    {
        var table = LoadStation().CreatePriceTable();
        var dock = LoadStation().SitesOffering(SiteServices.Repair)[0].StationId;
        Assert.True(table.TryGetRepairRemovals(dock, "41", out var ids));
        Assert.Equal(9, ids.Count);
        Assert.False(table.TryGetRepairRemovals(dock, "39", out _));
        Assert.False(table.TryGetRepairRemovals(LoadStation().StationId, "41", out _)); // repairs only at the Repair Docks
    }

    [Theory]
    [InlineData("\"hullPoints\": 5, \"removesUpgrades\": [\"u\"]")]
    [InlineData("\"hullPoints\": 0, \"removesUpgrades\": [\"nope\"]")]
    [InlineData("\"hullPoints\": 5, \"time\": -1")]
    [InlineData("\"hullPoints\": 0")]
    public void Station_RejectsARepairTheCoreCannotApply(string fields)
    {
        var json = """
            { "stationId": "s", "name": "S", "dockRadius": 5,
              "upgrades": [ { "id": "u", "name": "U", "price": 1 } ],
              "repairs": [ { "id": "r", "name": "R", "price": 1, FIELDS } ] }
            """.Replace("FIELDS", fields);
        Assert.Throws<InvalidDataException>(() => StationDefinition.FromJson(json));
    }
}
