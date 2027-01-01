using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F051: the emulator's player-kill reward formula (Rewards.cs calculatePlayerKillRewards, InfantryOnline commit bb97579) over the
/// pinned rogue.cfg [Cash]/[Experience]/[Point]/[Bounty] numbers. Golden values were worked out by hand from the formula; the
/// bounties, positions and pilot ids are NEW fixtures.
/// </summary>
public sealed class PilotKillRewardsTests
{
    // The pinned rogue.cfg values (lines 176, 234, 241, 844), written out so the arithmetic is checkable without the asset package.
    // A raw string literal takes the source file's line endings (CRLF in a Windows checkout); the tests edit it with "\n" patterns.
    private static readonly string PinnedCfg = """
        [Bounty]
        Start=1
        PercentToKillerBounty=80
        PercentToAssistBounty=20
        FixedToKillerBounty=0
        [Cash]
        ShareRadius=0
        SharePercent=0
        PercentOfKiller=100
        PercentOfTarget=1000
        KillReward=75
        [Experience]
        ShareRadius=0
        SharePercent=0
        PercentOfKiller=0
        PercentOfTarget=0
        KillReward=0
        [Point]
        ShareRadius=500
        SharePercent=250
        PercentOfKiller=100
        PercentOfTarget=1000
        KillReward=0
        """.ReplaceLineEndings("\n");

    private static PilotKillRewards Rules() => PilotKillRewards.From(OriginalCfg.Parse(PinnedCfg, "pinned.cfg"));

    [RequiresOriginalAssetsFact]
    public void FixtureNumbersAreTheOnesInThePinnedRogueCfg()
    {
        var pinned = PilotKillRewards.From(OriginalCfg.LoadRogue(OriginalAssets.Root!));
        var fixture = Rules();
        Assert.Equal(pinned.Cash with { Line = 0 }, fixture.Cash with { Line = 0 });
        Assert.Equal(pinned.Experience with { Line = 0 }, fixture.Experience with { Line = 0 });
        Assert.Equal(pinned.Points with { Line = 0 }, fixture.Points with { Line = 0 });
        Assert.Equal(pinned.Bounty with { Line = 0 }, fixture.Bounty with { Line = 0 });
    }

    [Fact]
    public void StartingBounties_PayTheKillRewardPlusOnePointOnePercent()
    {
        // cash (int)(75 + 1*1.0f + 1*0.1f) = 76; points (int)(0 + 1.0f + 0.1f) = 1; bounty (int)(0/1000 + 1*0.08f) = 0.
        var award = Rules().Calculate("k", 1, 1, Vector2.Zero, []);
        Assert.Equal(new PilotKillPayout("k", 76, 0, 1, 0), award.Killer);
        Assert.Empty(award.Assists);
    }

    [Fact]
    public void BountyBuysCashAndPoints_AndAssistsShareWithinThePointRadius()
    {
        // killer 100, victim 500: cash 75 + 500 + 10 = 585; points 0 + 500 + 10 = 510; killer bounty (int)(510 * 0.08f) = 40.
        // Share (point block): (int)(510f / 1000 * 250) = 127; assist bounty (int)(510 * 0.02f) = 10, paid twice (20) because the pilot is only in the point radius (emulator quirk). Cash share radius 0: no cash.
        var mates = new[]
        {
            new KillWitness("near", new Vector2(1000 + 499, 2000)),
            new KillWitness("edge", new Vector2(1000 + 500, 2000)),   // strict less-than: exactly 500 away is out
            new KillWitness("far", new Vector2(1000, 2000 + 501)),
        };
        var award = Rules().Calculate("k", 100, 500, new Vector2(1000, 2000), mates);
        Assert.Equal(new PilotKillPayout("k", 585, 0, 510, 40), award.Killer);
        Assert.Equal([new PilotKillPayout("near", 0, 0, 127, 20)], award.Assists);
    }

    [Fact]
    public void AssistBounty_IsPaidOnceInsideTheCashRadius_TwiceOutsideIt()
    {
        // Cash radius 100 (share 333): a mate 50 away is paid in the cash loop, so the point loop's bounty is the only one: once.
        // A mate 400 away is only in the point radius: the bounty is added in the point loop and again in the last loop: twice.
        var cfg = PinnedCfg.Replace("[Cash]\nShareRadius=0\nSharePercent=0", "[Cash]\nShareRadius=100\nSharePercent=333");
        var rules = PilotKillRewards.From(OriginalCfg.Parse(cfg.Replace("\r", ""), "quirk.cfg"));
        var award = rules.Calculate("k", 100, 500, Vector2.Zero, [new KillWitness("cash", new Vector2(50, 0)), new KillWitness("points", new Vector2(400, 0))]);
        Assert.Equal(10, award.Assists.Single(a => a.PilotId == "cash").Bounty);
        Assert.Equal(20, award.Assists.Single(a => a.PilotId == "points").Bounty);
    }

    [Fact]
    public void KillerHimselfIsNeverAnAssist()
    {
        var award = Rules().Calculate("k", 100, 500, Vector2.Zero, [new KillWitness("k", Vector2.Zero), new KillWitness("m", Vector2.Zero)]);
        Assert.Equal(["m"], award.Assists.Select(a => a.PilotId));
    }

    [Fact]
    public void FloatMathAndTruncationOrder_FollowTheEmulator_ForAnUnusualBlock()
    {
        // Fixed bounty uses integer division (2500 / 1000 = 2), percent uses float: (int)(2 + 333 * 0.5f) = 168.
        // Cash share (int)(1000f / 1000 * 333) = 333 in a radius that includes the mate; experience gets its own radius (none here).
        var cfg = PinnedCfg.Replace("FixedToKillerBounty=0", "FixedToKillerBounty=2500").Replace("PercentToKillerBounty=80", "PercentToKillerBounty=500")
            .Replace("[Cash]\nShareRadius=0\nSharePercent=0\nPercentOfKiller=100\nPercentOfTarget=1000\nKillReward=75",
                "[Cash]\nShareRadius=100\nSharePercent=333\nPercentOfKiller=0\nPercentOfTarget=0\nKillReward=1000")
            .Replace("[Point]\nShareRadius=500\nSharePercent=250\nPercentOfKiller=100\nPercentOfTarget=1000\nKillReward=0",
                "[Point]\nShareRadius=0\nSharePercent=0\nPercentOfKiller=0\nPercentOfTarget=0\nKillReward=333");
        var rules = PilotKillRewards.From(OriginalCfg.Parse(cfg.Replace("\r", ""), "unusual.cfg"));
        Assert.Equal(168, rules.KillerBountyGain(333));
        var award = rules.Calculate("k", 7, 9, Vector2.Zero, [new KillWitness("m", new Vector2(99, 0))]);
        Assert.Equal(new PilotKillPayout("k", 1000, 0, 333, 168), award.Killer);
        Assert.Equal([new PilotKillPayout("m", 333, 0, 0, 0)], award.Assists);
    }

    [Fact]
    public void KillMessage_UsesTheEmulatorFormat() =>
        Assert.Equal("Rogue killed by Ace (Cash=585 Exp=0 Points=510)",
            PilotKillAward.Message("Rogue", "Ace", new PilotKillPayout("k", 585, 0, 510, 40)));

    private static TeamRoster Roster()
    {
        var roster = new TeamRoster([new TeamDefinition { Index = 0, Name = "A", MaxPlayers = 8 }, new TeamDefinition { Index = 1, Name = "B", MaxPlayers = 8 }]);
        Assert.Equal(0, roster.Join("a1")!.Index);
        Assert.Equal(1, roster.Join("b1")!.Index);
        Assert.Equal(0, roster.Join("a2")!.Index);
        return roster;
    }

    [Fact]
    public void Resolve_PaysOnlyEnemyKills_AndSharesToTeammates()
    {
        var roster = Roster();
        var positions = new Dictionary<string, Vector2> { ["a1"] = new(0, 0), ["a2"] = new(10, 10), ["b1"] = new(20, 20) };
        var bounties = new Dictionary<string, int> { ["a1"] = 100, ["b1"] = 500 };

        var award = Rules().Resolve(roster, "a1", "b1", bounties, positions)!;
        Assert.Equal(new PilotKillPayout("a1", 585, 0, 510, 40), award.Killer);
        Assert.Equal([new PilotKillPayout("a2", 0, 0, 127, 20)], award.Assists);

        Assert.Null(Rules().Resolve(roster, "a1", "a2", bounties, positions)); // team kill pays nothing
        Assert.Null(Rules().Resolve(roster, "a1", "a1", bounties, positions));
        Assert.Null(Rules().Resolve(roster, "a1", "stranger", bounties, positions));
    }

    [Fact]
    public void Resolve_AMissingBountyCountsAtTheStart()
    {
        var roster = Roster();
        var positions = new Dictionary<string, Vector2> { ["a1"] = Vector2.Zero, ["b1"] = Vector2.Zero };
        var award = Rules().Resolve(roster, "a1", "b1", new Dictionary<string, int>(), positions)!;
        Assert.Equal(76, award.Killer.Cash);
    }

    // ---- Transactions and persistence -------------------------------------------------------------

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static async Task<StationProfileSession> OpenAsync(IProfileRepository repo, string profile = "f051-pilot")
    {
        var rules = Rules();
        var session = new StationProfileSession(repo, LoadStation(), "starter_interceptor", TestCargo.Capacity, rules.CreatePersistenceOptions()) { PilotRewards = rules };
        Assert.True((await session.OpenOrCreateAsync(profile)).Succeeded);
        return session;
    }

    [Fact]
    public async Task PilotStartsAtTheBountyStart_AndAKillPaysCashAndBountyOnce()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        Assert.Equal(1, session.PilotBounty);
        var wallet = session.Profile!.Wallet;
        var payout = Rules().Calculate("f051-pilot", session.PilotBounty, 500, Vector2.Zero, []).Killer; // cash 75 + 500 + 0.1 = 575, points 500, bounty (int)(500*.08f)=40

        var paid = await session.GrantPilotKillPayoutAsync("world", 99, "victim", payout);
        var replay = await session.GrantPilotKillPayoutAsync("world", 99, "victim", payout);

        Assert.Equal(TransactionStatus.Applied, paid!.Status);
        Assert.True(replay!.IsReplay);
        Assert.Equal(wallet + 575, session.Profile.Wallet);
        Assert.Equal(40 + 1, session.PilotBounty);
        // another victim, same tick, is a different kill
        var other = await session.GrantPilotKillPayoutAsync("world", 99, "victim2", payout);
        Assert.False(other!.IsReplay);
    }

    [Fact]
    public void PilotKillTransactionId_IsStableBoundedAndDistinctForHyphenShiftedParts()
    {
        var id = StationProfileSession.PilotKillTransactionId;
        Assert.Equal("pilotkill-5:world|99|6:victim|10:f051-pilot", id("world", 99, "victim", "f051-pilot"));
        Assert.NotEqual(id("w", 1, "a-b", "c"), id("w", 1, "a", "b-c"));
        Assert.NotEqual(id("w-1", 2, "v", "p"), id("w", 1, "2-v", "p"));
        var longId = id(new string('w', 32), 1, new string('v', 64), new string('p', 64));
        Assert.True(longId.Length <= ProfileInvariants.MaxTransactionIdLength);
        Assert.Equal(longId, id(new string('w', 32), 1, new string('v', 64), new string('p', 64)));
        Assert.NotEqual(longId, id(new string('w', 32), 1, new string('v', 63) + "u", new string('p', 64)));
    }

    [Fact]
    public async Task PayoutsWhoseIdsDifferOnlyInWhereAHyphenFalls_AreBothPaid()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        var start = session.Profile!.Wallet;
        var payout = new PilotKillPayout("f051-pilot", 100, 0, 0, 0);

        var first = await session.GrantPilotKillPayoutAsync("w-1", 2, "v", payout);
        var second = await session.GrantPilotKillPayoutAsync("w", 1, "2-v", payout);

        Assert.Equal((TransactionStatus.Applied, false), (first!.Status, first.IsReplay));
        Assert.Equal((TransactionStatus.Applied, false), (second!.Status, second.IsReplay));
        Assert.Equal(start + 200, session.Profile.Wallet);
    }

    [Fact]
    public async Task APayoutForAnotherPilot_IsRefused_AndEachMatchingPayoutAppliesOnceAndReplaysOnce()
    {
        var repo = new InMemoryProfileRepository();
        var a = await OpenAsync(repo, "pilot-a");
        var b = await OpenAsync(repo, "pilot-b");
        var payoutA = new PilotKillPayout("pilot-a", 100, 0, 50, 30);
        var payoutB = new PilotKillPayout("pilot-b", 40, 0, 20, 10);
        var walletA = a.Profile!.Wallet;
        var walletB = b.Profile!.Wallet;
        var revisionA = a.Profile.Revision;
        var bountyA = a.PilotBounty;

        // B's payout handed to A's session (and an empty recipient) changes nothing.
        var wrong = await a.GrantPilotKillPayoutAsync("w", 7, "v", payoutB);
        Assert.Equal(TransactionStatus.Rejected, wrong!.Status);
        Assert.Equal(RejectionReason.IdentityMismatch, wrong.Reason);
        Assert.Equal(RejectionReason.IdentityMismatch, (await a.GrantPilotKillPayoutAsync("w", 7, "v", payoutB with { PilotId = "" }))!.Reason);
        Assert.Equal(RejectionReason.IdentityMismatch, (await a.GrantPilotKillPayoutAsync("w", 7, "v", payoutB with { PilotId = "PILOT-A" }))!.Reason);
        Assert.Equal(walletA, a.Profile.Wallet);
        Assert.Equal(revisionA, a.Profile.Revision);
        Assert.Equal(bountyA, a.PilotBounty);

        // Each matching payout still applies once and replays once.
        Assert.Equal(TransactionStatus.Applied, (await a.GrantPilotKillPayoutAsync("w", 7, "v", payoutA))!.Status);
        Assert.True((await a.GrantPilotKillPayoutAsync("w", 7, "v", payoutA))!.IsReplay);
        Assert.Equal(TransactionStatus.Applied, (await b.GrantPilotKillPayoutAsync("w", 7, "v", payoutB))!.Status);
        Assert.True((await b.GrantPilotKillPayoutAsync("w", 7, "v", payoutB))!.IsReplay);
        Assert.Equal(walletA + 100, a.Profile.Wallet);
        Assert.Equal(bountyA + 30, a.PilotBounty);
        Assert.Equal(walletB + 40, b.Profile!.Wallet);
    }

    [Fact]
    public async Task EmptyPayout_IsNotATransaction()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        // All four parts at or below zero: no transaction. (Points/experience alone are a real payout; see PilotKillPointsPersistenceTests.)
        Assert.Null(await session.GrantPilotKillPayoutAsync("w", 1, "v", new PilotKillPayout("f051-pilot", 0, 0, 0, 0)));
        Assert.Equal(0, session.Profile!.Revision);
    }

    [Fact]
    public async Task Bounty_IsKeptAcrossARelaunch_AndAKillOnlyPaysOnceAfterIt()
    {
        using var dir = new TempDirectory();
        var payout = new PilotKillPayout("f051-pilot", 100, 0, 50, 30);
        long wallet;
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(repo);
            Assert.Equal(TransactionStatus.Applied, (await session.GrantPilotKillPayoutAsync("w", 5, "v", payout))!.Status);
            wallet = session.Profile!.Wallet;
            Assert.Equal(31, session.PilotBounty);
        }
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(repo);
            Assert.Equal(31, session.PilotBounty);
            Assert.True((await session.GrantPilotKillPayoutAsync("w", 5, "v", payout))!.IsReplay);
            Assert.Equal(wallet, session.Profile!.Wallet);
            Assert.Equal(31, session.PilotBounty);
        }
    }

    [Fact]
    public async Task Death_ResetsTheBountyToTheStart_OnceAndSurvivesRelaunch()
    {
        using var dir = new TempDirectory();
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(repo);
            await session.GrantPilotKillPayoutAsync("w", 5, "v", new PilotKillPayout("f051-pilot", 100, 0, 50, 30));
            Assert.Equal(31, session.PilotBounty);
            Assert.Equal(TransactionStatus.Applied, (await session.RecordShipDestroyedAsync("w", 9)).Status);
            Assert.Equal(1, session.PilotBounty);
        }
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
            Assert.Equal(1, (await OpenAsync(repo)).PilotBounty);
    }

    [Fact]
    public async Task Bounty_IsCappedAt30000()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        await session.GrantPilotKillPayoutAsync("w", 1, "v", new PilotKillPayout("f051-pilot", 1, 0, 0, 29990));
        await session.GrantPilotKillPayoutAsync("w", 2, "v", new PilotKillPayout("f051-pilot", 1, 0, 0, 500));
        Assert.Equal(30000, session.PilotBounty);
    }

    [Fact]
    public async Task ARetriedPayoutAfterAFailedSave_PaysOnce()
    {
        var repo = new FaultInjectingProfileRepository(new InMemoryProfileRepository()) { Mode = FaultMode.ThrowAfterWrite };
        var session = await OpenAsync(repo);
        var wallet = session.Profile!.Wallet;
        var payout = new PilotKillPayout("f051-pilot", 100, 0, 50, 30);
        Assert.Equal(RejectionReason.PersistenceFailed, (await session.GrantPilotKillPayoutAsync("w", 5, "v", payout))!.Reason);
        repo.Mode = FaultMode.None;
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.True((await session.GrantPilotKillPayoutAsync("w", 5, "v", payout))!.IsReplay);
        Assert.Equal(wallet + 100, session.Profile!.Wallet);
        Assert.Equal(31, session.PilotBounty);
    }

    [Fact]
    public async Task WithoutPilotRules_DeathKeepsTheStoredBounty_AndTheGrantFlooredAtZero()
    {
        var session = new StationProfileSession(new InMemoryProfileRepository(), LoadStation(), "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("plain")).Succeeded);
        await session.GrantPilotKillPayoutAsync("w", 1, "v", new PilotKillPayout("plain", 0, 0, 0, 7));
        Assert.Equal(7, session.Profile!.Bounty);
        await session.RecordShipDestroyedAsync("w", 2);
        Assert.Equal(7, session.Profile.Bounty);
    }
}
