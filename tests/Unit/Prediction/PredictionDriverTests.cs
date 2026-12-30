using RogueTrader.GameData;
using RogueTrader.Prediction;
using RogueTrader.Protocol;
using RogueTrader.Server;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests.Prediction;

// Loopback harness identities/geometry/controls are NEW/provisional fixtures.
public sealed class PredictionDriverTests
{
    private const uint ControlledId = 17;

    private static GameCatalog Catalog() => TestWorld.Catalog(sector: new SectorDefinition
    {
        PlayerSpawn = new SpawnDefinition { Heading = 0, VelocityX = 23, VelocityY = -7 }
    });

    private static EntityState Ship(AuthoritativeSession s)
    {
        var p = s.World.Player;
        return new EntityState(ControlledId, EntityKind.Ship, p.Position.X, p.Position.Y,
            p.Velocity.X, p.Velocity.Y, p.Heading, p.Hull, p.Shield, p.Energy);
    }

    private static WorldSnapshot Snapshot(AuthoritativeSession s) =>
        new(checked((uint)s.ServerTick), s.LastProcessedInputSequence, [Ship(s)]);

    private static PredictionDriver Driver(AuthoritativeSession s, int maxPending = 60) =>
        new(s.World.Catalog, ControlledId, Snapshot(s), maxPending);

    private static PlayerInput Issue(PredictionDriver d, float thrust = 1, float turn = 0, InputFlags flags = InputFlags.None)
    {
        Assert.True(d.TryIssueLocalTick(thrust, turn, flags, out var input));
        return input!;
    }

    private static void SubmitAndStep(AuthoritativeSession s, PlayerInput input)
    {
        Assert.Equal(InputVerdict.Accepted, s.Submit(input));
        s.Step();
    }

    private static void AssertConverged(PredictionDriver d, AuthoritativeSession s)
    {
        Assert.Equal(0, d.PendingCount);
        Assert.Equal(d.LastIssuedSequence, d.LastAcknowledgedSequence);
        Assert.Equal(Ship(s), d.Ship);
    }

    [Fact]
    public void ThreeTickLeadSnapshotsEveryThreeTicksConverge()
    {
        var authority = new AuthoritativeSession(new WorldSimulation(Catalog()));
        var driver = Driver(authority);
        var inputs = new List<PlayerInput>();
        for (var round = 0; round < 5; round++)
        {
            // Issue three ticks ahead of the authority, then run and deliver one snapshot.
            for (var i = 0; i < 3; i++)
            {
                var input = Issue(driver, round % 2 == 0 ? 1 : -1, 0.3f * (i - 1));
                inputs.Add(input);
                Assert.Equal(driver.PredictedTick, input.ClientTick);
            }
            Assert.Equal(3, driver.PendingCount);
            for (var i = 0; i < 3; i++) SubmitAndStep(authority, inputs[inputs.Count - 3 + i]);
            Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(Snapshot(authority)));
            AssertConverged(driver, authority);
        }
    }

    [Fact]
    public void DelayedSnapshotStillConverges()
    {
        var authority = new AuthoritativeSession(new WorldSimulation(Catalog()));
        var driver = Driver(authority);
        var first = new[] { Issue(driver, 1, 0.2f), Issue(driver, 0, -0.2f), Issue(driver, -1, 0) };
        foreach (var input in first) SubmitAndStep(authority, input);
        var delayed = Snapshot(authority);
        // Keep predicting/submitting while the snapshot is in flight.
        var second = new[] { Issue(driver, 0.5f, 0.1f), Issue(driver, -0.5f, -0.1f) };
        foreach (var input in second) SubmitAndStep(authority, input);
        Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(delayed));
        Assert.Equal(2, driver.PendingCount);
        Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(Snapshot(authority)));
        AssertConverged(driver, authority);
    }

    [Fact]
    public void LostInputIsCorrectedWithoutReusingSequence()
    {
        var authority = new AuthoritativeSession(new WorldSimulation(Catalog()));
        var driver = Driver(authority);
        var first = Issue(driver, 1, 0.5f);
        var lost = Issue(driver, -1, -1);
        var third = Issue(driver, 0.25f, 0.2f);
        SubmitAndStep(authority, first);
        authority.Step(); // lost input never submitted: authority drifts neutrally
        Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(Snapshot(authority)));
        Assert.Equal(1, driver.PendingCount);
        Assert.Equal(InputVerdict.Accepted, authority.Submit(third));
        authority.Step();
        Assert.Equal(Ship(authority), driver.Ship);
        Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(Snapshot(authority)));
        AssertConverged(driver, authority);
        Assert.Equal(4u, Issue(driver).Sequence);
    }

    [Fact]
    public void DuplicateAndOutOfOrderSnapshotsAreStale()
    {
        var authority = new AuthoritativeSession(new WorldSimulation(Catalog()));
        var driver = Driver(authority);
        SubmitAndStep(authority, Issue(driver));
        var first = Snapshot(authority);
        Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(first));
        SubmitAndStep(authority, Issue(driver, -1));
        var second = Snapshot(authority);
        Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(second));
        Assert.Equal(ReconciliationVerdict.Stale, driver.OnSnapshot(first));
        Assert.Equal(ReconciliationVerdict.Stale, driver.OnSnapshot(second));
        Assert.Equal(2u, driver.LastAcceptedServerTick);
        AssertConverged(driver, authority);
    }

    [Fact]
    public void InvalidAcknowledgementLeavesStateUntouched()
    {
        var authority = new AuthoritativeSession(new WorldSimulation(Catalog()));
        var driver = Driver(authority);
        foreach (var input in new[] { Issue(driver), Issue(driver, -1, 0.5f), Issue(driver, 0, -0.5f) })
            Assert.Equal(InputVerdict.Accepted, authority.Submit(input));
        authority.Step();
        Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(Snapshot(authority)));
        authority.Step();
        var valid = Snapshot(authority);
        var before = (driver.Ship, driver.PredictedTick, driver.LastAcceptedServerTick,
            driver.LastAcknowledgedSequence, driver.LastIssuedSequence, driver.PendingCount);
        Assert.Equal(ReconciliationVerdict.InvalidAcknowledgement,
            driver.OnSnapshot(valid with { LastProcessedInputSequence = 99u }));
        Assert.Equal(before, (driver.Ship, driver.PredictedTick, driver.LastAcceptedServerTick,
            driver.LastAcknowledgedSequence, driver.LastIssuedSequence, driver.PendingCount));
        Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(valid));
        Assert.Throws<ArgumentNullException>(() => driver.OnSnapshot(null!));
    }

    [Theory]
    [InlineData(float.NaN, 0f)]
    [InlineData(0f, 1.01f)]
    public void InvalidIssueConsumesNoTickOrSequence(float thrust, float turn)
    {
        var driver = Driver(new AuthoritativeSession(new WorldSimulation(Catalog())));
        Assert.False(driver.TryIssueLocalTick(thrust, turn, InputFlags.None, out var rejected));
        Assert.Null(rejected);
        Assert.Equal(1u, Issue(driver).Sequence);
    }

    [Fact]
    public void JumpOverSeveralTicksAcceptsAndConverges()
    {
        var authority = new AuthoritativeSession(new WorldSimulation(Catalog()));
        var driver = Driver(authority, 2);
        Issue(driver); Issue(driver);
        for (var i = 0; i < 10; i++) authority.Step();
        Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(Snapshot(authority)));
        Assert.Equal(0, driver.PendingCount);
        Assert.Equal(3u, Issue(driver).Sequence);
    }

    [Fact]
    public void SectorMapIsForwardedSoAWallBounceConverges()
    {
        // 40 x 40 open tiles with a wall column at tile x = 30 (pixels 480 to 496); the ship flies straight at it.
        var tiles = new byte[40 * 40];
        for (var y = 0; y < 40; y++) tiles[y * 40 + 30] = SectorMap.BlockedBit;
        var map = new SectorMap(40, 40, tiles, [720, .. Enumerable.Repeat(120, 15)]);
        var catalog = TestWorld.Catalog(sector: new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = 440, Y = 320, Heading = 0, VelocityX = 200 }
        });
        var authority = new AuthoritativeSession(new WorldSimulation(catalog, map: map));
        var driver = new PredictionDriver(catalog, ControlledId, Snapshot(authority), 60, map);
        var withoutMap = new PredictionDriver(catalog, ControlledId, Snapshot(authority), 60);
        var bounced = false;
        for (var round = 0; round < 15; round++)
        {
            var inputs = new[] { Issue(driver), Issue(driver), Issue(driver) };
            foreach (var input in inputs)
            {
                Issue(withoutMap);
                SubmitAndStep(authority, input);
            }
            // The three-tick prediction already matches before the snapshot arrives, so nothing had to be corrected.
            Assert.Equal(Ship(authority), driver.Ship);
            bounced |= driver.Ship.VelX < 0;
            Assert.Equal(ReconciliationVerdict.Accepted, driver.OnSnapshot(Snapshot(authority)));
            AssertConverged(driver, authority);
        }
        Assert.True(bounced, "the ship never bounced off the wall");
        Assert.True(driver.Ship.X < 480, $"x {driver.Ship.X}");
        // Without the map the same inputs fly through the wall: the agreement above really comes from the forwarded map.
        Assert.True(withoutMap.Ship.X > 496, $"x without map {withoutMap.Ship.X}");
    }

    [Fact]
    public void DelegatesStateAndConstructorValidation()
    {
        var authority = new AuthoritativeSession(new WorldSimulation(Catalog()));
        var driver = Driver(authority, 7);
        Assert.Equal(ControlledId, driver.ControlledEntityId);
        Assert.Equal(7, driver.MaxPending);
        Assert.Equal(0u, driver.LastAcceptedServerTick);
        Assert.Throws<ArgumentNullException>(() => new PredictionDriver(null!, ControlledId, Snapshot(authority), 1));
        Assert.Throws<ArgumentNullException>(() => new PredictionDriver(authority.World.Catalog, ControlledId, null!, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PredictionDriver(authority.World.Catalog, ControlledId, Snapshot(authority), 0));
    }
}
