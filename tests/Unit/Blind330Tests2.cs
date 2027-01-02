using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind330By0d41fd4e2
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

    [Fact]
    public async Task ThreeWreckageWithOtherCargo_TradeNowPays900AndLeavesOtherCargo()
    {
        var session = await OpenAsync();
        var post = TradePost(session);
        var trade = WreckageTrade(session);

        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2008", 3, 1))).Status);
        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPickupAsync("b", new CargoPickup(1, "p:2", "2006", 2, 1))).Status);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Equal(3, session.Profile.Inventory["2008"]);
        Assert.Equal(2, session.Profile.Inventory["2006"]);

        var result = await session.TradeNowAsync(trade.Id, post.X, post.Y);

        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(RejectionReason.None, result.Reason);
        Assert.Equal(900L, session.Profile!.Wallet);
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));
        Assert.Equal(2, session.Profile.Inventory["2006"]);
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
        Assert.Empty(session.TradeOrders);
    }

    [Fact]
    public async Task NoWreckageHeld_TradeNowIsRefusedAndChangesNothing()
    {
        var session = await OpenAsync();
        var post = TradePost(session);
        var trade = WreckageTrade(session);

        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Empty(session.Profile.Inventory);

        var result = await session.TradeNowAsync(trade.Id, post.X, post.Y);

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
        var session = await OpenAsync();
        var post = TradePost(session);
        var trade = WreckageTrade(session);

        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2008", 3, 1))).Status);
        Assert.Equal(3, session.Profile!.Inventory["2008"]);

        var result = await session.TradeNowAsync(trade.Id, post.X + 251, post.Y);

        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, result.Reason);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Equal(3, session.Profile.Inventory["2008"]);
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
        Assert.Empty(session.TradeOrders);
    }

    [Fact]
    public async Task RepeatedTradeNowAfterPayment_PaysNothingAgain()
    {
        var session = await OpenAsync();
        var post = TradePost(session);
        var trade = WreckageTrade(session);

        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2008", 3, 1))).Status);

        var first = await session.TradeNowAsync(trade.Id, post.X, post.Y);
        Assert.Equal(TransactionStatus.Applied, first.Status);
        Assert.Equal(900L, session.Profile!.Wallet);
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));

        var second = await session.TradeNowAsync(trade.Id, post.X, post.Y);

        Assert.Equal(TransactionStatus.Rejected, second.Status);
        Assert.Equal(RejectionReason.InsufficientInventory, second.Reason);
        Assert.Equal(900L, session.Profile!.Wallet);
        Assert.False(session.Profile.Inventory.ContainsKey("2008"));
        Assert.False(session.Profile.Inventory.ContainsKey("19"));
        Assert.Empty(session.TradeOrders);
    }
}
