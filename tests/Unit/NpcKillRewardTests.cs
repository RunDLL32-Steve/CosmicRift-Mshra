using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests;

public sealed class NpcKillRewardTests
{
    private const string Profile = "m2-14-pilot";

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static KillRewardDefinition LoadReward() =>
        KillRewardDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "rewards", "kill_reward.json")));

    private static async Task<StationProfileSession> OpenAsync(IProfileRepository repo, KillRewardDefinition? reward = null)
    {
        var session = new StationProfileSession(repo, LoadStation(), "starter_interceptor", TestCargo.Capacity) { KillReward = reward ?? LoadReward() };
        Assert.True((await session.OpenOrCreateAsync(Profile)).Succeeded);
        return session;
    }

    private static NpcKill PlayerKill(string npcShipId = "npc-1", long sequence = 0) =>
        new(npcShipId, WorldSimulation.PlayerShipId, 42, sequence);

    [Fact]
    public async Task PlayerDestroysNpc_PaysExactly75Once()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        var start = session.Profile!.Wallet;

        var paid = await session.GrantKillRewardAsync("sector-1", PlayerKill());
        var replay = await session.GrantKillRewardAsync("sector-1", PlayerKill());

        Assert.Equal(TransactionStatus.Applied, paid!.Status);
        Assert.False(paid.IsReplay);
        Assert.Equal(75, paid.CurrencyDelta);
        Assert.True(replay!.IsReplay);
        Assert.Equal(start + 75, session.Profile!.Wallet);
        Assert.Equal(paid.Revision, session.Profile.Revision);
    }

    [Fact]
    public async Task SameNpcInANewSectorInstance_PaysAgain()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        await session.GrantKillRewardAsync("sector-1", PlayerKill());
        var again = await session.GrantKillRewardAsync("sector-2", PlayerKill());

        Assert.False(again!.IsReplay);
        Assert.Equal(150, session.Profile!.Wallet);
    }

    [Fact]
    public async Task NonPlayerKiller_GrantsNothing()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        var before = session.Profile!;

        Assert.Null(await session.GrantKillRewardAsync("sector-1", new NpcKill("npc-1", "npc-2", 42, 0)));
        Assert.Equal(0, session.Profile!.Revision);
        Assert.Equal(before.Wallet, session.Profile.Wallet);
    }

    [Fact]
    public async Task NoRewardConfigured_GrantsNothing()
    {
        var session = await OpenAsync(new InMemoryProfileRepository(), KillRewardDefinition.None);

        Assert.Null(await session.GrantKillRewardAsync("sector-1", PlayerKill()));
        Assert.Equal(0, session.Profile!.Revision);
    }

    [Fact]
    public async Task SectorTargetGrantStillWorksUnchanged()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());

        var paid = await session.GrantKillRewardAsync("sector-1", new TargetKill("target_alpha", WorldSimulation.PlayerShipId, 42));
        var replay = await session.GrantKillRewardAsync("sector-1", new TargetKill("target_alpha", WorldSimulation.PlayerShipId, 42));

        Assert.Equal(TransactionStatus.Applied, paid!.Status);
        Assert.Equal(75, paid.CurrencyDelta);
        Assert.True(replay!.IsReplay);
        Assert.Equal(75, session.Profile!.Wallet);
    }

    [Fact]
    public void NpcKillTransactionId_IsStableDistinctAndBounded()
    {
        Assert.Equal("npckill-3:abc|0|5:npc-1", StationProfileSession.NpcKillTransactionId("abc", 0, "npc-1"));
        Assert.NotEqual(StationProfileSession.NpcKillTransactionId("abc", 0, "npc-1"),
            StationProfileSession.KillTransactionId("abc", 0, "npc-1"));
        Assert.NotEqual(StationProfileSession.NpcKillTransactionId("abc", 0, "npc-1"),
            StationProfileSession.NpcKillTransactionId("abc", 1, "npc-1"));
        var longId = StationProfileSession.NpcKillTransactionId(new string('s', 32), 0, new string('n', 200));
        Assert.True(longId.Length <= ProfileInvariants.MaxTransactionIdLength);
        Assert.Equal(longId, StationProfileSession.NpcKillTransactionId(new string('s', 32), 0, new string('n', 200)));
        Assert.Throws<ArgumentOutOfRangeException>(() => StationProfileSession.NpcKillTransactionId("abc", -1, "npc-1"));
    }

    [Fact]
    public void NpcKillTransactionId_DistinctForHyphenShiftedComponents()
    {
        Assert.NotEqual(StationProfileSession.NpcKillTransactionId("a-1", 2, "b"),
            StationProfileSession.NpcKillTransactionId("a", 1, "2-b"));
        Assert.NotEqual(StationProfileSession.NpcKillTransactionId("sector-1", 1, "npc-1"),
            StationProfileSession.NpcKillTransactionId("sector", 1, "1-npc-1"));
    }

    [Fact]
    public async Task HyphenShiftedSectorAndNpc_PaySeparately()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        var first = await session.GrantKillRewardAsync("sector-1", new NpcKill("npc-1", WorldSimulation.PlayerShipId, 42, 1));
        var second = await session.GrantKillRewardAsync("sector", new NpcKill("1-npc-1", WorldSimulation.PlayerShipId, 42, 1));

        Assert.False(first!.IsReplay);
        Assert.False(second!.IsReplay);
        Assert.Equal(150, session.Profile!.Wallet);
    }

    [Fact]
    public async Task NullArguments_ThrowSynchronously()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        await Assert.ThrowsAsync<ArgumentNullException>(() => session.GrantKillRewardAsync(null!, PlayerKill()));
        await Assert.ThrowsAsync<ArgumentNullException>(() => session.GrantKillRewardAsync("sector-1", (NpcKill)null!));
    }
}
