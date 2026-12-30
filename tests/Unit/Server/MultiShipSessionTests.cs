using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Protocol;
using RogueTrader.Server;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests.Server;

public sealed class MultiShipSessionTests
{
    private static MultiShipSession NewSession(SessionOptions? options = null, WorldSimulation? world = null, IWarpRandom? warpRandom = null) =>
        new(world ?? new WorldSimulation(TestWorld.ExternalCatalog()), options, warpRandom);

    private static SectorMap WarpMap(params WarpFieldDefinition[] fields) =>
        new(100, 100, new byte[100 * 100], new int[16], 48, 48, null, fields, initialEntryWarpGroup: 0);

    private static WarpFieldDefinition WarpField(float x, float y, int group = 0, WarpFieldMode mode = WarpFieldMode.Anybody, int param = 0) =>
        new(1, "warp", (int)x + 48, (int)y + 48, x, y, 64, 64, 0, -3, 0, 500, 0, 500, group, mode, param, "");

    private static PlayerInput Input(uint tick, uint seq, float thrust = 1, float turn = 0, InputFlags flags = InputFlags.None) =>
        new(tick, seq, 0, thrust, turn, flags);

    [Fact]
    public void TwoShipsIndependentWithSequenceReuse()
    {
        var s = NewSession();
        var hull = s.World.Catalog.Ship.Id;
        Assert.True(s.Join("a", hull, 0).Accepted);
        Assert.True(s.Join("b", hull, 0).Accepted);
        Assert.Equal(InputVerdict.Accepted, s.SubmitInput("a", Input(1, 1, 1, 0)));
        Assert.Equal(InputVerdict.Accepted, s.SubmitInput("b", Input(1, 1, 0, 1))); // same seq, other profile
        var beforeB = s.World.JoinedShips[1].Position;
        s.Step();
        Assert.NotEqual(s.World.JoinedShips[0].Velocity, Vector2.Zero);
        Assert.Equal(beforeB, s.World.JoinedShips[1].Position); // turning only: no thrust displacement yet
        Assert.Equal(1u, s.SnapshotFor("a").LastProcessedInputSequence);
        Assert.Equal(1u, s.SnapshotFor("b").LastProcessedInputSequence);
    }

    [Fact]
    public void SavedPositionWinsAndVelocityZero()
    {
        var s = NewSession();
        var r = s.Join("a", s.World.Catalog.Ship.Id, 0, new SpawnDefinition { X = 10, Y = 20, Heading = 0.5f, VelocityX = 99 });
        Assert.Equal((10f, 20f, 0.5f), (r.X, r.Y, r.Heading));
        Assert.Equal(Vector2.Zero, s.World.JoinedShips[0].Velocity);
        s.Step(); // neutral
        Assert.Equal(new Vector2(10, 20), s.World.JoinedShips[0].Position);
    }

    [Fact]
    public void JoinWithMapUsesWarpGroupPositionAndFallbackHeading()
    {
        var world = new WorldSimulation(TestWorld.ExternalCatalog(), map: WarpMap(WarpField(500, 500, mode: WarpFieldMode.SpecificTeam, param: 0)));
        var s = NewSession(world: world, warpRandom: new SeededWarpRandom(0));
        var fallback = s.World.Catalog.Sector.SpawnOf(0);
        var r = s.Join("a", s.World.Catalog.Ship.Id, 0);
        Assert.True(r.Accepted);
        Assert.Equal((500f, 500f), (r.X, r.Y));
        Assert.Equal(fallback.Heading, r.Heading);
        Assert.Equal(new Vector2(500, 500), s.World.JoinedShips[0].Position);
    }

    [Fact]
    public void JoinWithMapWithoutResolvingWarpFallsBackToSectorSpawn()
    {
        var world = new WorldSimulation(TestWorld.ExternalCatalog(), map: WarpMap(WarpField(500, 500, group: 5)));
        var s = NewSession(world: world, warpRandom: new SeededWarpRandom(0));
        var fallback = s.World.Catalog.Sector.SpawnOf(0);
        var r = s.Join("a", s.World.Catalog.Ship.Id, 0);
        Assert.True(r.Accepted);
        Assert.Equal((fallback.X, fallback.Y, fallback.Heading), (r.X, r.Y, r.Heading));
    }

    [Fact]
    public void RejectionsDuplicateUnknownFullAndBlank()
    {
        var s = NewSession(new SessionOptions(MaxPlayers: 1));
        var hull = s.World.Catalog.Ship.Id;
        Assert.Equal(InputVerdict.Invalid, s.SubmitInput("ghost", Input(1, 1)));
        Assert.True(s.Join("a", hull, 0).Accepted);
        Assert.Equal(JoinRejection.DuplicateProfile, s.Join("a", hull, 0).Rejection);
        Assert.Equal(JoinRejection.UnknownHull, s.Join("b", "nope", 0).Rejection);
        Assert.Equal(JoinRejection.SessionFull, s.Join("b", hull, 0).Rejection);
        Assert.Equal(1, s.PlayerCount);
        Assert.Throws<ArgumentException>(() => s.Join(" ", hull, 0));
        Assert.Throws<ArgumentException>(() => s.SnapshotFor("ghost"));
        Assert.Throws<ArgumentNullException>(() => s.SubmitInput(null!, Input(1, 1)));
    }

    [Fact]
    public void ThirtyTwoJoinsThenFull()
    {
        var s = NewSession();
        var hull = s.World.Catalog.Ship.Id;
        for (var i = 0; i < 32; i++) Assert.True(s.Join("p" + i, hull, 0).Accepted);
        Assert.Equal(JoinRejection.SessionFull, s.Join("p32", hull, 0).Rejection);
        Assert.Equal(32, s.PlayerCount);
        Assert.Equal(32, s.Snapshot().Entities.Length);
    }

    [Fact]
    public void RejectedInputChangesNothingAndGhostSpendsNoAllowance()
    {
        var s = NewSession(new SessionOptions(InputBurst: 1, InputsPerTick: 1));
        var hull = s.World.Catalog.Ship.Id;
        s.Join("a", hull, 0);
        Assert.Equal(InputVerdict.Invalid, s.SubmitInput("ghost", Input(1, 1)));
        Assert.Equal(InputVerdict.Accepted, s.SubmitInput("a", Input(1, 1))); // allowance untouched by ghost
        Assert.Equal(InputVerdict.RateLimited, s.SubmitInput("a", Input(2, 2)));
    }

    [Fact]
    public void SnapshotProjectileAndAckDefaults()
    {
        var s = NewSession();
        s.Join("a", s.World.Catalog.Ship.Id, 0);
        Assert.Equal(0u, s.Snapshot().LastProcessedInputSequence);
        Assert.Equal(InputVerdict.Accepted, s.SubmitInput("a", Input(1, 7, 1, 0, InputFlags.Fire)));
        s.Step();
        var snap = s.SnapshotFor("a");
        Assert.Equal(7u, snap.LastProcessedInputSequence);
        Assert.Equal(1u, snap.ServerTick);
        Assert.Equal(2, snap.Entities.Length);
        Assert.Equal(EntityKind.Projectile, snap.Entities[1].Kind);
        Assert.Equal(1_000_000 + (uint)s.World.Projectiles[0].Id, snap.Entities[1].EntityId);
    }
}
