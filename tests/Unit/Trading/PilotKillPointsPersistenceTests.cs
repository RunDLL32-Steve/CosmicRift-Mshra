using System.Text.Json.Nodes;
using RogueTrader.Persistence;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F051 (schema 10): pilot-kill points and experience are stored, accumulated without a cap, and paid in the same idempotent
/// transaction as cash and bounty. All numbers are NEW fixtures.
/// </summary>
public sealed class PilotKillPointsPersistenceTests
{
    private const string Pilot = "f051-points-pilot";

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static async Task<StationProfileSession> OpenAsync(IProfileRepository repo)
    {
        var session = new StationProfileSession(repo, LoadStation(), "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(Pilot)).Succeeded);
        return session;
    }

    [Fact]
    public async Task FirstGrant_AccumulatesPointsAndExperienceAlongsideCashAndBounty_AndReplayAddsNothing()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        var wallet = session.Profile!.Wallet;
        var payout = new PilotKillPayout(Pilot, 100, 25, 50, 30);

        var paid = await session.GrantPilotKillPayoutAsync("world", 99, "victim", payout);
        Assert.Equal(TransactionStatus.Applied, paid!.Status);
        Assert.Equal(wallet + 100, session.Profile.Wallet);
        Assert.Equal(30, session.Profile.Bounty);
        Assert.Equal(50, session.Profile.Points);
        Assert.Equal(25, session.Profile.Experience);

        var replay = await session.GrantPilotKillPayoutAsync("world", 99, "victim", payout);
        Assert.True(replay!.IsReplay);
        Assert.Equal(wallet + 100, session.Profile.Wallet);
        Assert.Equal(50, session.Profile.Points);
        Assert.Equal(25, session.Profile.Experience);

        // A different kill accumulates on top.
        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPilotKillPayoutAsync("world", 99, "victim2", payout with { Cash = 10, Experience = 15, Points = 30, Bounty = 0 }))!.Status);
        Assert.Equal(80, session.Profile.Points);
        Assert.Equal(40, session.Profile.Experience);
        Assert.Equal(wallet + 110, session.Profile.Wallet);
    }

    [Fact]
    public async Task PointsOnlyAndExperienceOnlyPayouts_AreRealTransactions()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPilotKillPayoutAsync("w", 1, "v", new PilotKillPayout(Pilot, 0, 0, 42, 0)))!.Status);
        Assert.Equal(42, session.Profile!.Points);
        Assert.Equal(0, session.Profile.Experience);
        Assert.Equal(TransactionStatus.Applied,
            (await session.GrantPilotKillPayoutAsync("w", 2, "v", new PilotKillPayout(Pilot, 0, 7, 0, 0)))!.Status);
        Assert.Equal(42, session.Profile.Points);
        Assert.Equal(7, session.Profile.Experience);
    }

    [Fact]
    public async Task NegativeCashAndBountyAreFloored()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        var wallet = session.Profile!.Wallet;
        var paid = await session.GrantPilotKillPayoutAsync("w", 1, "v", new PilotKillPayout(Pilot, -5, 3, 10, -2));
        Assert.Equal(TransactionStatus.Applied, paid!.Status);
        Assert.Equal(wallet, session.Profile.Wallet);
        Assert.Equal(0, session.Profile.Bounty);
        Assert.Equal(10, session.Profile.Points);
        Assert.Equal(3, session.Profile.Experience);
    }

    [Theory]
    [InlineData(-1, 3)]
    [InlineData(3, -1)]
    public async Task MixedPayoutWithNegativePointsOrExperienceIsRejected(int points, int experience)
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        var before = session.Profile!;
        var wallet = before.Wallet;
        var revision = before.Revision;
        var result = await session.GrantPilotKillPayoutAsync("w", 1, "v", new PilotKillPayout(Pilot, 100, experience, points, 10));
        Assert.Equal(TransactionStatus.Rejected, result!.Status);
        Assert.Equal(wallet, session.Profile!.Wallet);
        Assert.Equal(revision, session.Profile.Revision);
        Assert.Equal(0, session.Profile.Bounty);
        Assert.Equal(0, session.Profile.Points);
        Assert.Equal(0, session.Profile.Experience);
        Assert.Null(await session.GrantPilotKillPayoutAsync("w", 2, "v", new PilotKillPayout(Pilot, -1, -1, -1, -1)));
    }
    [Fact]
    public async Task PayoutForAnotherPilot_ChangesNoPointsOrExperience()
    {
        var session = await OpenAsync(new InMemoryProfileRepository());
        await session.GrantPilotKillPayoutAsync("w", 1, "v", new PilotKillPayout(Pilot, 0, 5, 10, 0));
        var revision = session.Profile!.Revision;
        var wrong = await session.GrantPilotKillPayoutAsync("w", 2, "v", new PilotKillPayout("someone-else", 100, 50, 60, 0));
        Assert.Equal(TransactionStatus.Rejected, wrong!.Status);
        Assert.Equal(RejectionReason.IdentityMismatch, wrong.Reason);
        Assert.Equal(revision, session.Profile.Revision);
        Assert.Equal(10, session.Profile.Points);
        Assert.Equal(5, session.Profile.Experience);
    }

    [Fact]
    public async Task PointsAndExperience_SurviveRelaunch_AndReplayStillAddsNothing()
    {
        using var dir = new TempDirectory();
        var payout = new PilotKillPayout(Pilot, 100, 25, 50, 30);
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(repo);
            Assert.Equal(TransactionStatus.Applied, (await session.GrantPilotKillPayoutAsync("w", 5, "v", payout))!.Status);
            Assert.Equal(50, session.Profile!.Points);
            Assert.Equal(25, session.Profile.Experience);
        }
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(repo);
            Assert.Equal(50, session.Profile!.Points);
            Assert.Equal(25, session.Profile.Experience);
            Assert.True((await session.GrantPilotKillPayoutAsync("w", 5, "v", payout))!.IsReplay);
            Assert.Equal(50, session.Profile.Points);
            Assert.Equal(25, session.Profile.Experience);
        }
    }

    [Fact]
    public void OlderSchemaProfile_OpensWithZeroPointsAndExperience()
    {
        var profile = PlayerProfile.CreateNew(Pilot, 100, "starter_interceptor") with { Points = 123, Experience = 456 };
        var decoded = ProfileSerializer.Decode(ProfileSerializer.Serialize(profile), []);
        Assert.Equal(123, decoded.Profile!.Points);
        Assert.Equal(456, decoded.Profile.Experience);

        // A schema 9 payload (no points/experience) migrates to 10 and reads as 0/0.
        var envelope = JsonNode.Parse(ProfileSerializer.Serialize(profile))!.AsObject();
        var payload = JsonNode.Parse(envelope["payload"]!.GetValue<string>())!.AsObject();
        payload.Remove("points");
        payload.Remove("experience");
        var text = payload.ToJsonString();
        envelope["payload"] = text;
        envelope["sha256"] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
        envelope["schemaVersion"] = 9;
        var migrated = ProfileSerializer.Decode(System.Text.Encoding.UTF8.GetBytes(envelope.ToJsonString()), ProfileSchemaMigrations.BuiltIn);
        Assert.True(migrated.Succeeded, string.Join("; ", migrated.Diagnostics.Select(d => d.Message)));
        Assert.Equal(10, migrated.Profile!.SchemaVersion);
        Assert.Equal(0, migrated.Profile.Points);
        Assert.Equal(0, migrated.Profile.Experience);
    }

    [Fact]
    public async Task NegativePointsOrExperienceDeltas_AreRefused()
    {
        var env = await Env.CreateAsync(wallet: 0);
        var before = env.Snapshot;
        var negativePoints = await env.Proc.GrantRewardAsync(env.Ctx(false),
            new GrantRewardRequest(Fx.NewId(), Fx.ProfileId, "fixture-source-1", 0, new Dictionary<string, int>(), PointsDelta: -1));
        Assert.Equal(TransactionStatus.Rejected, negativePoints.Status);
        Assert.Equal(RejectionReason.InvalidRequest, negativePoints.Reason);
        var negativeExperience = await env.Proc.GrantRewardAsync(env.Ctx(false),
            new GrantRewardRequest(Fx.NewId(), Fx.ProfileId, "fixture-source-1", 0, new Dictionary<string, int>(), ExperienceDelta: -5));
        Assert.Equal(TransactionStatus.Rejected, negativeExperience.Status);
        Assert.Same(before, env.Snapshot);
        Assert.Equal(0, env.Snapshot.Points);
        Assert.Equal(0, env.Snapshot.Experience);
    }

    [Fact]
    public async Task PointsOnlyGrantApplies_AndRetryWithDifferentPointsOrExperience_IsNotAReplay()
    {
        var env = await Env.CreateAsync(wallet: 0);
        var first = await env.Proc.GrantRewardAsync(env.Ctx(false),
            new GrantRewardRequest("f051-points-tx", Fx.ProfileId, "fixture-source-1", 0, new Dictionary<string, int>(), PointsDelta: 10, ExperienceDelta: 3));
        Assert.Equal(TransactionStatus.Applied, first.Status);
        Assert.Equal(10, env.Snapshot.Points);
        Assert.Equal(3, env.Snapshot.Experience);

        // Same id, different points: not a replay.
        var differentPoints = await env.Proc.GrantRewardAsync(env.Ctx(false),
            new GrantRewardRequest("f051-points-tx", Fx.ProfileId, "fixture-source-1", 0, new Dictionary<string, int>(), PointsDelta: 20, ExperienceDelta: 3));
        Assert.Equal(RejectionReason.TransactionIdReused, differentPoints.Reason);
        // Same id, different experience: not a replay.
        var differentExperience = await env.Proc.GrantRewardAsync(env.Ctx(false),
            new GrantRewardRequest("f051-points-tx", Fx.ProfileId, "fixture-source-1", 0, new Dictionary<string, int>(), PointsDelta: 10, ExperienceDelta: 4));
        Assert.Equal(RejectionReason.TransactionIdReused, differentExperience.Reason);
        // Exact retry is a replay.
        Assert.True((await env.Proc.GrantRewardAsync(env.Ctx(false),
            new GrantRewardRequest("f051-points-tx", Fx.ProfileId, "fixture-source-1", 0, new Dictionary<string, int>(), PointsDelta: 10, ExperienceDelta: 3))).IsReplay);
        Assert.Equal(10, env.Snapshot.Points);
        Assert.Equal(3, env.Snapshot.Experience);
    }
}
