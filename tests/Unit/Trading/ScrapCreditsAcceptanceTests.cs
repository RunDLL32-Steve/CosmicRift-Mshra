using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F160 Scrap Credits acceptance: ITM/Rogue_mp.itm row 90 (id 19, type 1) and VEH id 404 Trade Wreckage
/// (input 2008, f[281]) pay 300 per Wreckage unit. Item 19 is a credit item, not a station good: the shipped
/// station derives goods only from type-4 Resources, so there is no StationGood "19" and its raw buy 0 /
/// sell -1 map to no good. No production behaviour is asserted beyond what TradingPostTests already covers
/// for one unit; this file adds the multi-unit case and the absence/raw-value pins.
/// </summary>
public sealed class ScrapCreditsAcceptanceTests
{
    private const string Profile = "rt-f160-scrap-credits";

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private static async Task<StationProfileSession> OpenAsync()
    {
        var session = new StationProfileSession(new InMemoryProfileRepository(), LoadStation(), "starter_interceptor", TestCargo.Capacity, time: new ManualClock());
        Assert.True((await session.OpenOrCreateAsync(Profile)).Succeeded);
        return session;
    }

    private static string TradeFor(StationProfileSession s, string input) => s.Station.Trades.Single(t => t.InputItemId == input).Id;

    private static async Task GrantAsync(StationProfileSession session, string pickupId, string itemId, int quantity)
    {
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync(pickupId, new CargoPickup(0, "p:" + pickupId, itemId, quantity, 1))).Status);
    }

    [RequiresOriginalAssetsFact]
    public void RawItem19_IsAScrapCreditsCreditItem_NotAType4Resource()
    {
        var catalog = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var item = catalog.ById(19);
        Assert.Equal((90, 19, 1), (item.RowNumber, item.Id, item.RecordType));
        Assert.Equal("Scrap Credits", item.Name);
        Assert.Equal("Resources", item.Category);
        Assert.Equal("v57", item.Record.Value(1));
        Assert.Equal("", item.Record.Value(5)); // f[5] empty
        Assert.Equal(0L, item.Mass.Value);
        Assert.Equal(0L, item.Buy.Value);
        Assert.Equal(-1L, item.Sell.Value);
        Assert.Equal(300L, item.Record.Int(31).Value); // f[31] Cash, paid per unit
        // Goods derive only from type-4 Resources; item 19 is type 1, so it is not among them.
        Assert.DoesNotContain(catalog.Resources, i => i.Id == 19);
        Assert.All(catalog.Resources, i => Assert.Equal(4, i.RecordType));
    }

    [Fact]
    public void ShippedStation_HasNoGood19_AndItsWreckageTradePays300PerUnit()
    {
        var station = LoadStation();
        Assert.Null(station.Goods.SingleOrDefault(g => g.Id == "19"));
        Assert.Equal(new[] { "2003", "2004", "2005", "2006", "2008", "2019", "2020" }, station.Goods.Select(g => g.Id));

        var trade = station.Trades.Single(t => t.InputItemId == "2008");
        Assert.Equal(("trade_wreckage", "Trade Wreckage", "19", "Scrap Credits", 300L, 0),
            (trade.Id, trade.Name, trade.CreditItemId, trade.CreditName, trade.CreditsPerUnit, trade.Time));
        Assert.Equal((-1, -1, 0L), (trade.OutputQuantity, trade.InputQuantity, trade.Cost));
        Assert.Equal(TimeSpan.Zero, trade.Duration);
    }

    [Fact]
    public async Task ThreeWreckage_Pay900AtOnce_AndLeaveNoWreckageOrCreditItems()
    {
        var session = await OpenAsync();
        var post = session.Station.SitesOffering(SiteServices.Trade)[0];
        Assert.Equal(250, post.DockRadius);
        await GrantAsync(session, "wreckage", "2008", 3);
        var wallet = session.Profile!.Wallet;

        var result = await session.TradeNowAsync(TradeFor(session, "2008"), post.X + 249, post.Y);

        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(wallet + 900, session.Profile!.Wallet); // 3 x 300, in the one completion
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));
        Assert.False(session.Profile.Inventory.ContainsKey("19")); // credit item pays cash, not cargo
        Assert.Empty(session.TradeOrders);
    }

    [Fact]
    public async Task MixedHold_OnlyWreckageIsTraded_OtherGoodsStayPut()
    {
        var session = await OpenAsync();
        var post = session.Station.SitesOffering(SiteServices.Trade)[0];
        await GrantAsync(session, "wreckage", "2008", 3);
        await GrantAsync(session, "tellerium", "2004", 2);
        var wallet = session.Profile!.Wallet;

        Assert.Equal(TransactionStatus.Applied, (await session.TradeNowAsync(TradeFor(session, "2008"), post.X, post.Y)).Status);

        Assert.Equal(wallet + 900, session.Profile!.Wallet);
        Assert.Equal(2, session.Profile.Inventory["2004"]);
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
    }

    [Fact]
    public async Task DuplicateAndRepeatedTradeNow_PaysOnceOnly()
    {
        var session = await OpenAsync();
        var post = session.Station.SitesOffering(SiteServices.Trade)[0];
        await GrantAsync(session, "wreckage", "2008", 3);
        var wallet = session.Profile!.Wallet;
        var tradeId = TradeFor(session, "2008");

        Assert.Equal(TransactionStatus.Applied, (await session.TradeNowAsync(tradeId, post.X, post.Y)).Status);
        Assert.Equal(wallet + 900, session.Profile!.Wallet);

        // Same call again: nothing held any more, so it is refused and changes nothing.
        var again = await session.TradeNowAsync(tradeId, post.X, post.Y);
        Assert.Equal(TransactionStatus.Rejected, again.Status);
        Assert.Equal(RejectionReason.InsufficientInventory, again.Reason);
        Assert.Equal(wallet + 900, session.Profile.Wallet);
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
    }

    [Fact]
    public async Task InvalidTradeNow_OutOfRangeOrWithoutInventory_ChangesNothing()
    {
        var session = await OpenAsync();
        var post = session.Station.SitesOffering(SiteServices.Trade)[0];
        await GrantAsync(session, "wreckage", "2008", 3);
        var wallet = session.Profile!.Wallet;

        // One pixel beyond the 250 dock radius.
        var outOfRange = await session.TradeNowAsync(TradeFor(session, "2008"), post.X + 251, post.Y);
        Assert.Equal(TransactionStatus.Rejected, outOfRange.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, outOfRange.Reason);

        // A different trade with nothing held.
        var noInventory = await session.TradeNowAsync(TradeFor(session, "2006"), post.X, post.Y);
        Assert.Equal(TransactionStatus.Rejected, noInventory.Status);
        Assert.Equal(RejectionReason.InsufficientInventory, noInventory.Reason);

        Assert.Equal(wallet, session.Profile!.Wallet);
        Assert.Equal(3, session.Profile.Inventory["2008"]);
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
    }
}
