using System.Numerics;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>RT-F052: the warp-group algorithm of Logic_Lio.Warp (bb97579), the injectable random source and the entry/respawn use.</summary>
public sealed class WarpResolverTests
{
    /// <summary>Plays back chosen numbers, then 0s; records every request.</summary>
    private sealed class ScriptedRandom(params int[] values) : IWarpRandom
    {
        private int _next;
        public int Calls { get; private set; }
        public int Next(int min, int max)
        {
            Calls++;
            return _next < values.Length ? Math.Clamp(values[_next++], min, max - 1) : min;
        }
    }

    private static WarpFieldDefinition Field(string name, float x, float y, int w = 64, int h = 64, int group = 0, WarpFieldMode mode = WarpFieldMode.Anybody,
        int param = 0, int minCount = 0, int maxCount = 500, int minArea = 0, int maxArea = 500, int relative = 0, int hunt = -3, string skill = "") =>
        new(1, name, (int)x + 48, (int)y + 48, x, y, w, h, relative, hunt, minCount, maxCount, minArea, maxArea, group, mode, param, skill);

    /// <summary>A 100x100 tile open map, with the listed tiles blocked.</summary>
    private static SectorMap Map(IEnumerable<WarpFieldDefinition> fields, params (int X, int Y)[] blocked)
    {
        var tiles = new byte[100 * 100];
        foreach (var (x, y) in blocked) tiles[y * 100 + x] = SectorMap.BlockedBit;
        return new SectorMap(100, 100, tiles, new int[16], 48, 48, null, fields.ToArray());
    }

    private static readonly WarpContext Team1 = new() { Team = 1 };

    [Fact]
    public void SpecificTeam_OnlyMatchingTeamRowsAreValid()
    {
        var map = Map([Field("t0", 100, 100, mode: WarpFieldMode.SpecificTeam, param: 0), Field("t1", 500, 500, mode: WarpFieldMode.SpecificTeam, param: 1),
            Field("other-group", 900, 900, group: 5)]);
        var resolver = new WarpResolver(map, new ScriptedRandom());
        var result = resolver.Resolve(0, Team1)!;
        Assert.Equal("t1", result.Field.Name);
        Assert.Equal(new Vector2(500, 500), result.Position);
        Assert.Null(resolver.Resolve(0, new WarpContext { Team = 7 }));
    }

    [Fact]
    public void ArenaPlayerCount_FiltersMinAndMax_AndZeroCountsAsOne()
    {
        var map = Map([Field("needs2", 100, 100, minCount: 2), Field("max1", 300, 300, maxCount: 1)]);
        var resolver = new WarpResolver(map, new ScriptedRandom());
        Assert.Equal(new[] { "max1" }, resolver.Candidates(0, new WarpContext { ArenaPlayerCount = 0 }).Valid.Select(c => c.Field.Name));
        Assert.Equal(new[] { "max1" }, resolver.Candidates(0, new WarpContext { ArenaPlayerCount = 1 }).Valid.Select(c => c.Field.Name));
        Assert.Equal(new[] { "needs2" }, resolver.Candidates(0, new WarpContext { ArenaPlayerCount = 2 }).Valid.Select(c => c.Field.Name));
    }

    [Fact]
    public void PlayersInBox_FiltersMinAndMax()
    {
        var map = Map([Field("crowded-only", 100, 100, minArea: 2), Field("empty-only", 300, 300, maxArea: 0)]);
        var resolver = new WarpResolver(map, new ScriptedRandom());
        Assert.Equal(new[] { "empty-only" }, resolver.Candidates(0, new WarpContext { PlayersInBox = (_, _, _) => 0 }).Valid.Select(c => c.Field.Name));
        Assert.Equal(new[] { "crowded-only" }, resolver.Candidates(0, new WarpContext { PlayersInBox = (_, _, _) => 3 }).Valid.Select(c => c.Field.Name));
    }

    [Fact]
    public void SkillLogic_NonEmptyNeedsTheCallbackToApprove()
    {
        var map = Map([Field("skilled", 100, 100, skill: "5"), Field("open", 300, 300)]);
        var resolver = new WarpResolver(map, new ScriptedRandom());
        Assert.Equal(new[] { "open" }, resolver.Candidates(0, new WarpContext()).Valid.Select(c => c.Field.Name));
        Assert.Equal(new[] { "skilled", "open" }, resolver.Candidates(0, new WarpContext { SkillLogicSatisfied = s => s == "5" }).Valid.Select(c => c.Field.Name));
    }

    [Fact]
    public void RelativeIdRows_AreSkippedWithoutPoints_AndExpandToEachPoint()
    {
        var map = Map([Field("buoy", 0, 0, group: 10, relative: 10, hunt: -3)]);
        var resolver = new WarpResolver(map, new ScriptedRandom());
        Assert.Null(resolver.Resolve(10, new WarpContext()));
        var points = new WarpContext { RelativePoints = (hunt, id) => hunt == -3 && id == 10 ? [new Vector2(800, 800), new Vector2(1200, 400)] : null };
        Assert.Equal(new[] { new Vector2(800, 800), new Vector2(1200, 400) }, resolver.Candidates(10, points).Valid.Select(c => c.Centre));
        Assert.Equal(new Vector2(1200, 400), new WarpResolver(map, new ScriptedRandom(1)).Resolve(10, points)!.Position);
    }

    [Fact]
    public void UnassignedRow_IsOnlyTheEscape()
    {
        var map = Map([Field("team1", 500, 500, mode: WarpFieldMode.SpecificTeam, param: 1), Field("escape", 900, 900, mode: WarpFieldMode.Unassigned)]);
        var resolver = new WarpResolver(map, new ScriptedRandom());
        var normal = resolver.Resolve(0, Team1)!;
        Assert.Equal(("team1", false), (normal.Field.Name, normal.UsedUnassignedEscape));
        var escaped = resolver.Resolve(0, new WarpContext { Team = 9 })!;
        Assert.Equal(("escape", true), (escaped.Field.Name, escaped.UsedUnassignedEscape));
    }

    [Fact]
    public void SeveralValidRows_ArePickedUniformly_AndOneRowDrawsNoRandomNumber()
    {
        var map = Map([Field("a", 100, 100), Field("b", 300, 300), Field("c", 500, 500)]);
        Assert.Equal("c", new WarpResolver(map, new ScriptedRandom(2)).Resolve(0, new WarpContext())!.Field.Name);
        Assert.Equal("a", new WarpResolver(map, new ScriptedRandom(0)).Resolve(0, new WarpContext())!.Field.Name);
        var single = new ScriptedRandom();
        new WarpResolver(Map([Field("only", 100, 100)]), single).Resolve(0, new WarpContext());
        Assert.Equal(0, single.Calls);
        var counts = new int[3];
        var seeded = new SeededWarpRandom(7);
        for (var i = 0; i < 3000; i++) counts[new WarpResolver(map, seeded).Resolve(0, new WarpContext())!.Field.Name[0] - 'a']++;
        Assert.All(counts, c => Assert.InRange(c, 850, 1150));
    }

    [Fact]
    public void BlockedCentre_RetriesRandomPointsInTheBox_UpToTenTimes()
    {
        // box 160x160 around (800, 800): the centre tile (50, 50) is blocked
        var field = Field("walled", 800, 800, 160, 160);
        var map = Map([field], (50, 50));
        // first random point (730, 790) is open
        var open = new WarpResolver(map, new ScriptedRandom(730, 790)).Resolve(0, new WarpContext())!;
        Assert.Equal((new Vector2(730, 790), 2), (open.Position, open.Attempts));
        // every random point is the blocked centre tile: ten tries, then the nearest open tile centre
        var blockedMap = Map([field], (50, 50));
        var stuck = new WarpResolver(blockedMap, new ScriptedRandom(Enumerable.Repeat(805, 20).ToArray())).Resolve(0, new WarpContext())!;
        Assert.Equal(WarpResolver.RandomAttempts + 2, stuck.Attempts);
        Assert.False(blockedMap.IsBlocked(stuck.Position));
        Assert.True(Vector2.Distance(stuck.Position, new Vector2(800, 800)) < 24);
    }

    [Fact]
    public void BoxWithoutAnyOpenTile_DropsTheRow_AndUsesTheNextOne()
    {
        var walls = Enumerable.Range(0, 100).SelectMany(x => Enumerable.Range(0, 100).Select(y => (x, y))).Where(p => p.x is >= 20 and <= 30 && p.y is >= 20 and <= 30).ToArray();
        var map = Map([Field("buried", 400, 400, 100, 100), Field("clear", 1200, 1200)], walls);
        var result = new WarpResolver(map, new ScriptedRandom(0)).Resolve(0, new WarpContext())!;
        Assert.Equal("clear", result.Field.Name);
        Assert.Null(new WarpResolver(Map([Field("buried", 400, 400, 100, 100)], walls), new ScriptedRandom()).Resolve(0, new WarpContext()));
    }

    [Fact]
    public void SameSeed_GivesTheSameWarps_AndSeedsDiffer()
    {
        var sector = TestWorld.RogueMap;
        WarpResult?[] Run(ulong seed)
        {
            var resolver = new WarpResolver(sector, new SeededWarpRandom(seed));
            return Enumerable.Range(0, 40).Select(i => resolver.Resolve(sector.InitialEntryWarpGroup, new WarpContext { Team = i % 4 })).ToArray();
        }
        Assert.Equal(Run(1234), Run(1234));
        Assert.NotEqual(Run(1234).Select(r => r!.Position), Run(99).Select(r => r!.Position));
        var first = Enumerable.Range(0, 8).Select(_ => 0).Select((_, i) => i).ToArray();
        var one = new SeededWarpRandom(42);
        var two = new SeededWarpRandom(42);
        Assert.Equal(first.Select(_ => one.Next(0, 1000)), first.Select(_ => two.Next(0, 1000)));
        Assert.Equal(5, new SeededWarpRandom(42).Next(5, 5)); // an empty range gives the minimum
    }

    // ---- The shipped Rogue map ------------------------------------------------------------------------------------

    private static readonly (float X, float Y, int W, int H)[] NorthernCross =
        [(26176 - 48, 2976 - 48, 100, 80), (26176 - 48, 3616 - 48, 100, 80), (26496 - 48, 3296 - 48, 80, 100), (25856 - 48, 3296 - 48, 80, 100)];

    [Fact]
    public void RogueMap_CarriesAllThirteenWarpRows_AtLioMinus48()
    {
        var map = TestWorld.RogueMap;
        Assert.Equal((13, 0, 0), (map.WarpFields.Count, map.InitialEntryWarpGroup, map.RespawnWarpGroup));
        var cold = map.WarpFields.Single(f => f.Name == "Cold Harbor SpawnA");
        Assert.Equal((6, 1936, 1776, 1888f, 1728f), (cold.LioRow, cold.LioX, cold.LioY, cold.X, cold.Y));
        Assert.Equal(new[] { 0, 9, 10 }, map.WarpFields.Select(f => f.WarpGroup).Distinct().OrderBy(g => g));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 4)]
    [InlineData(2, 1)]
    [InlineData(3, 4)]
    public void RogueMap_EveryTeamSpawnsInsideOneOfItsOwnBoxes(int team, int boxes)
    {
        var map = TestWorld.RogueMap;
        var group = map.WarpFields.Where(f => f.WarpGroup == 0 && f.Mode == WarpFieldMode.SpecificTeam && f.ModeParameter == team).ToArray();
        Assert.Equal(boxes, group.Length);
        var seen = new HashSet<int>();
        for (ulong seed = 0; seed < 200; seed++)
        {
            var result = new WarpResolver(map, new SeededWarpRandom(seed)).Resolve(0, new WarpContext { Team = team })!;
            Assert.False(map.IsBlocked(result.Position));
            Assert.Contains(result.Field, group);
            Assert.InRange(result.Position.X, result.Field.X - result.Field.Width / 2f, result.Field.X + result.Field.Width / 2f);
            Assert.InRange(result.Position.Y, result.Field.Y - result.Field.Height / 2f, result.Field.Y + result.Field.Height / 2f);
            seen.Add(result.Field.LioRow);
        }
        if (boxes > 1) Assert.True(seen.Count > 1, "random choice should reach several boxes");
    }

    [Fact]
    public void TeamOnePilot_EntersInsideANorthernCrossBox_AndRespawnsThere()
    {
        var map = TestWorld.RogueMap;
        var sector = TestWorld.RogueCatalog().Sector;
        for (ulong seed = 0; seed < 100; seed++)
        {
            foreach (var spawn in new[] { TeamEntry.Enter(sector, map, 1, 1, new SeededWarpRandom(seed)), TeamEntry.Respawn(sector, map, 1, 1, new SeededWarpRandom(seed)) })
            {
                Assert.Contains(NorthernCross, b => MathF.Abs(spawn.X - b.X) <= b.W / 2f && MathF.Abs(spawn.Y - b.Y) <= b.H / 2f);
                Assert.False(map.IsBlocked(new Vector2(spawn.X, spawn.Y)));
            }
        }
    }

    [Fact]
    public void TeamEntry_FallsBackToTheTeamSpawn_WithoutAMap()
    {
        var sector = TestWorld.RogueCatalog().Sector;
        var spawn = TeamEntry.Enter(sector, null, 2, 1, new SeededWarpRandom(1));
        Assert.Equal(sector.SpawnOf(2), spawn);
    }

    [Fact]
    public void SavedShipPosition_IsStillUsedOnRelaunch()
    {
        var map = TestWorld.RogueMap;
        var ship = new RogueTrader.Persistence.ShipCondition(100, 12345, 6789, 0, SectorMap.CoordinateVersion);
        Assert.Equal(new Vector2(12345, 6789), ShipPlacement.Position(ship, map, new Vector2(1, 1)));
    }
}
