using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind330By0d41fd4e
{
    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private static async Task<StationProfileSession> OpenAsync()
    {
        var session = new StationProfileSession(
            new InMemoryProfileRepository(), LoadStation(), "starter_interceptor", TestCargo.Capacity,
            time: new ManualClock());
        var opened = await session.OpenOrCreateAsync("rt-f160-scrap-credits");
        Assert.True(opened.Succeeded);
        Assert.Equal(0L, session.Profile!.Wallet);
        return session;
    }

    private static StationTrade WreckageTrade(StationProfileSession session) =>
        session.Station.Trades.Single(t => t.InputItemId == "2008");

    private static ServiceSite TradePost(StationProfileSession session)
    {
        var post = session.Station.SitesOffering(SiteServices.Trade)[0];
        Assert.Equal(250f, post.DockRadius);
        return post;
    }

    [RequiresOriginalAssetsFact]
    public void RawItem19_HasScrapCreditsRawValues()
    {
        var item = OriginalItemCatalog.Load(OriginalAssets.Root!).ById(19);

        Assert.Equal(90, item.RowNumber);
        Assert.Equal(1, item.RecordType);
        Assert.Equal(19, item.Id);
        Assert.Equal("Scrap Credits", item.Name);
        Assert.Equal("Resources", item.Category);
        Assert.Equal("", item.Record.Value(5));
        Assert.Equal(7, item.Mass.FieldIndex);
        Assert.Equal(0, item.Mass.Value);
        Assert.Equal(8, item.Buy.FieldIndex);
        Assert.Equal(0, item.Buy.Value);
        Assert.Equal(15, item.Sell.FieldIndex);
        Assert.Equal(-1, item.Sell.Value);
        Assert.Equal(31, item.Record.Int(31).FieldIndex);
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
        var station = LoadStation();
        var trade = station.Trades.Single(t => t.InputItemId == "2008");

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
        var session = await OpenAsync();
        var post = TradePost(session);
        var trade = WreckageTrade(session);

        var grant = await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2008", 3, 1));
        Assert.Equal(TransactionStatus.Applied, grant.Status);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Equal(3, session.Profile.Inventory["2008"]);
        Assert.Single(session.Profile.Inventory);

        var result = await session.TradeNowAsync(trade.Id, post.X, post.Y);

        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(RejectionReason.None, result.Reason);
        Assert.Equal(900L, session.Profile!.Wallet);
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
        Assert.Empty(session.TradeOrders);
    }
}
