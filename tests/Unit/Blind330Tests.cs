using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>Blind acceptance tests for RT-F160 Scrap Credits (card 330, PR 261).</summary>
public sealed class Blind330Bye0ee76a8
{
    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static async Task<(ManualClock Clock, StationProfileSession Session)> OpenAsync()
    {
        var clock = new ManualClock();
        var session = new StationProfileSession(new InMemoryProfileRepository(), LoadStation(), "starter_interceptor", TestCargo.Capacity, time: clock);
        Assert.True((await session.OpenOrCreateAsync("rt-f160-scrap-credits")).Succeeded);
        Assert.Equal(0L, session.Profile!.Wallet);
        return (clock, session);
    }

    private static string WreckageTradeId(StationProfileSession session) =>
        session.Station.Trades.Single(t => t.InputItemId == "2008").Id;

    private static ServiceSite TradePost(StationProfileSession session) =>
        session.Station.SitesOffering(SiteServices.Trade)[0];

    [RequiresOriginalAssetsFact]
    public void RawItem19_HasScrapCreditsRawValues()
    {
        var item = OriginalItemCatalog.Load(OriginalAssets.Root!).ById(19);
        Assert.Equal(90, item.RowNumber);
        Assert.Equal(1, item.RecordType);
        Assert.Equal(19, item.Id);
        Assert.Equal("Scrap Credits", item.Name);
        Assert.Equal("Resources", item.Category);
        Assert.Empty(item.Record.Value(5));
        Assert.Equal(0, item.Mass.Value);
        Assert.Equal(0, item.Buy.Value);
        Assert.Equal(-1, item.Sell.Value);
        Assert.Equal(300, item.Record.Int(31).Value);
    }

    [Fact]
    public void ShippedStation_HasNoStationGood19()
    {
        var station = LoadStation();
        Assert.Equal(new[] { "2003", "2004", "2005", "2006", "2008", "2019", "2020" },
            station.Goods.Select(g => g.Id));
        Assert.Null(station.Goods.SingleOrDefault(g => g.Id == "19"));
    }

    [Fact]
    public void ShippedStation_TradeWreckageTupleMatchesOriginal()
    {
        var trade = LoadStation().Trades.Single(t => t.InputItemId == "2008");
        Assert.Equal("trade_wreckage", trade.Id);
        Assert.Equal("Trade Wreckage", trade.Name);
        Assert.Equal("2008", trade.InputItemId);
        Assert.Equal("19", trade.CreditItemId);
        Assert.Equal("Scrap Credits", trade.CreditName);
        Assert.Equal(300L, trade.CreditsPerUnit);
        Assert.Equal(0, trade.Time);
        Assert.Equal(TimeSpan.Zero, trade.Duration);
        Assert.Equal(-1, trade.OutputQuantity);
        Assert.Equal(-1, trade.InputQuantity);
        Assert.Equal(0L, trade.Cost);
    }

    [Fact]
    public async Task ThreeWreckage_TradeNowPays900AndRemovesOnlyWreckage()
    {
        var (_, session) = await OpenAsync();
        var post = TradePost(session);
        Assert.Equal(250, post.DockRadius);
        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2008", 3, 1))).Status);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Equal(3, session.Profile.Inventory["2008"]);

        var result = await session.TradeNowAsync(WreckageTradeId(session), post.X, post.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(900L, session.Profile!.Wallet);
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
        Assert.Empty(session.TradeOrders);
    }

    [Fact]
    public async Task ThreeWreckageWithOtherCargo_TradeNowPays900AndLeavesOtherCargo()
    {
        var (_, session) = await OpenAsync();
        var post = TradePost(session);
        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2008", 3, 1))).Status);
        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPickupAsync("b", new CargoPickup(1, "p:2", "2006", 2, 1))).Status);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Equal(3, session.Profile.Inventory["2008"]);
        Assert.Equal(2, session.Profile.Inventory["2006"]);

        var result = await session.TradeNowAsync(WreckageTradeId(session), post.X, post.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(900L, session.Profile!.Wallet);
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));
        Assert.Equal(2, session.Profile.Inventory["2006"]);
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
    }

    [Fact]
    public async Task NoWreckageHeld_TradeNowIsRefusedAndChangesNothing()
    {
        var (_, session) = await OpenAsync();
        var post = TradePost(session);
        Assert.Empty(session.Profile!.Inventory);

        var result = await session.TradeNowAsync(WreckageTradeId(session), post.X, post.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.InsufficientInventory, result.Reason);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Empty(session.Profile.Inventory);
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
        Assert.Empty(session.TradeOrders);
    }

    [Fact]
    public async Task WreckageHeldButOutOfRange_TradeNowIsRefusedAndChangesNothing()
    {
        var (_, session) = await OpenAsync();
        var post = TradePost(session);
        Assert.Equal(250, post.DockRadius);
        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2008", 3, 1))).Status);

        var result = await session.TradeNowAsync(WreckageTradeId(session), post.X + 251, post.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, result.Reason);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Equal(3, session.Profile.Inventory["2008"]);
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
    }

    [Fact]
    public async Task RepeatedTradeNowAfterPayment_PaysNothingAgain()
    {
        var (_, session) = await OpenAsync();
        var post = TradePost(session);
        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2008", 3, 1))).Status);

        var first = await session.TradeNowAsync(WreckageTradeId(session), post.X, post.Y);
        Assert.Equal(TransactionStatus.Applied, first.Status);
        Assert.Equal(900L, session.Profile!.Wallet);
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));

        var second = await session.TradeNowAsync(WreckageTradeId(session), post.X, post.Y);
        Assert.Equal(TransactionStatus.Rejected, second.Status);
        Assert.Equal(RejectionReason.InsufficientInventory, second.Reason);
        Assert.Equal(900L, session.Profile!.Wallet);
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
    }
}
