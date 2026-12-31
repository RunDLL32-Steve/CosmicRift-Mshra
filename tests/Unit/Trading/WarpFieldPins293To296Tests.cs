using System.Numerics;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class WarpFieldPins293To296Tests
{
    private sealed class CountingWarpRandom : IWarpRandom
    {
        public int Calls { get; private set; }
        public int Next(int minInclusive, int maxExclusive)
        {
            Calls++;
            return minInclusive;
        }
    }

    [RequiresOriginalAssetsFact]
    public void Row7_NorthernCrossA_ExactRecord()
    {
        var rows = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(
            new OriginalWarpField(7, 5, "Northern CrossA", 26176, 2976, 100, 80, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""),
            rows.Single(r => r.Row == 7));
    }

    [RequiresOriginalAssetsFact]
    public void Row8_NorthernCrossB_ExactRecord()
    {
        var rows = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(
            new OriginalWarpField(8, 6, "Northern CrossB", 26176, 3616, 100, 80, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""),
            rows.Single(r => r.Row == 8));
    }

    [RequiresOriginalAssetsFact]
    public void Row9_NorthernCrossC_ExactRecord()
    {
        var rows = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(
            new OriginalWarpField(9, 7, "Northern CrossC", 26496, 3296, 80, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""),
            rows.Single(r => r.Row == 9));
    }

    [RequiresOriginalAssetsFact]
    public void Row10_HyperBuoyWarp_ExactRecord()
    {
        var rows = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(
            new OriginalWarpField(10, 8, "HyperBuoyWarp", 0, 0, 250, 250, 10, -3, 0, 500, 0, 500, 10, OriginalWarpMode.Anybody, 0, ""),
            rows.Single(r => r.Row == 10));
    }

    [Fact]
    public void DerivedMap_FourRows_RawLioAndWorldCentreMinus48()
    {
        var map = TestWorld.RogueMap;
        Assert.Equal((26176, 2976, 26128f, 2928f, 100, 80, 0, WarpFieldMode.SpecificTeam, 1, 0),
            TupleOf(map.WarpFields.Single(f => f.LioRow == 7)));
        Assert.Equal((26176, 3616, 26128f, 3568f, 100, 80, 0, WarpFieldMode.SpecificTeam, 1, 0),
            TupleOf(map.WarpFields.Single(f => f.LioRow == 8)));
        Assert.Equal((26496, 3296, 26448f, 3248f, 80, 100, 0, WarpFieldMode.SpecificTeam, 1, 0),
            TupleOf(map.WarpFields.Single(f => f.LioRow == 9)));
        Assert.Equal((0, 0, -48f, -48f, 250, 250, 10, WarpFieldMode.Anybody, 0, 10),
            TupleOf(map.WarpFields.Single(f => f.LioRow == 10)));

        static (int LioX, int LioY, float X, float Y, int Width, int Height, int WarpGroup, WarpFieldMode Mode, int ModeParameter, int RelativeId) TupleOf(WarpFieldDefinition f) =>
            (f.LioX, f.LioY, f.X, f.Y, f.Width, f.Height, f.WarpGroup, f.Mode, f.ModeParameter, f.RelativeId);
    }

    [Fact]
    public void CandidatesGroup0_Team1_IncludesNorthernCrossRowsOnly()
    {
        var random = new CountingWarpRandom();
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, random).Candidates(0, new WarpContext { Team = 1 });
        Assert.Equal(new[] { 7, 8, 9, 55 }, valid.Select(c => c.Field.LioRow));
        Assert.Equal(new[] { new Vector2(26128, 2928), new Vector2(26128, 3568), new Vector2(26448, 3248), new Vector2(25808, 3248) },
            valid.Select(c => c.Centre));
        Assert.NotNull(escape);
        Assert.Equal(28, escape!.Field.LioRow);
        Assert.Equal(WarpFieldMode.Unassigned, escape.Field.Mode);
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 28);
        Assert.Equal(0, random.Calls);
    }

    [Fact]
    public void CandidatesGroup0_Team0_ExcludesNorthernCrossRows()
    {
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1)).Candidates(0, new WarpContext { Team = 0 });
        Assert.Equal(new[] { 6 }, valid.Select(c => c.Field.LioRow));
        Assert.NotNull(escape);
        Assert.Equal(28, escape!.Field.LioRow);
    }

    [Fact]
    public void CandidatesGroup0_ArenaCountLimitsInclusive500_ZeroCountsAsOne()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        Assert.Equal(new[] { 7, 8, 9, 55 }, resolver.Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 500 }).Valid.Select(c => c.Field.LioRow));
        var over = resolver.Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 501 });
        Assert.Empty(over.Valid);
        Assert.Null(over.Escape);
        Assert.Equal(new[] { 7, 8, 9, 55 }, resolver.Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 0 }).Valid.Select(c => c.Field.LioRow));
    }

    [Fact]
    public void CandidatesGroup10_NoRelativePoints_ReturnsNoCandidate()
    {
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1)).Candidates(10, new WarpContext { Team = 1 });
        Assert.Empty(valid);
        Assert.Null(escape);
    }

    [Fact]
    public void CandidatesGroup10_RelativePoint_ExpandsToSuppliedPoint()
    {
        var seen = new List<(int Hunt, int Id)>();
        Func<int, int, IReadOnlyList<Vector2>?> relative = (hunt, id) =>
        {
            seen.Add((hunt, id));
            return hunt == -3 && id == 10 ? new[] { new Vector2(1234, 2345) } : null;
        };
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(10, new WarpContext { Team = 1, RelativePoints = relative });
        Assert.Contains((-3, 10), seen);
        var only = Assert.Single(valid);
        Assert.Equal(10, only.Field.LioRow);
        Assert.Equal(new Vector2(1234, 2345), only.Centre);
        Assert.Equal((250, 250), (only.Field.Width, only.Field.Height));
        Assert.Null(escape);
    }

    [Fact]
    public void CandidatesGroup10_EmptyPointsOrWrongKey_ReturnsNoCandidate()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        var empty = resolver.Candidates(10, new WarpContext { Team = 1, RelativePoints = (hunt, id) => hunt == -3 && id == 10 ? Array.Empty<Vector2>() : null });
        Assert.Empty(empty.Valid);
        Assert.Null(empty.Escape);
        var wrongKey = resolver.Candidates(10, new WarpContext { Team = 1, RelativePoints = (hunt, id) => hunt == -3 && id == 11 ? new[] { new Vector2(1, 1) } : null });
        Assert.Empty(wrongKey.Valid);
        Assert.Null(wrongKey.Escape);
    }

    [Fact]
    public void CandidatesGroup10_ReturnedCandidateUnaffectedBySourceListMutation()
    {
        var source = new List<Vector2> { new(500, 600) };
        var result = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(10, new WarpContext { Team = 1, RelativePoints = (hunt, id) => hunt == -3 && id == 10 ? source : null });
        var only = Assert.Single(result.Valid);
        Assert.Equal(new Vector2(500, 600), only.Centre);
        source.Add(new Vector2(9999, 9999));
        source.Clear();
        Assert.Single(result.Valid);
        Assert.Equal(new Vector2(500, 600), result.Valid[0].Centre);
    }

    [Fact]
    public void RecallGroup10_NoBuoy_FallsBackToTeam1Spawn()
    {
        var result = TeamEntry.Recall(TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3));
        Assert.False(result.UsedBuoy);
        var boxes = new[] { (26128f, 2928f, 50f, 40f), (26128f, 3568f, 50f, 40f), (26448f, 3248f, 40f, 50f), (25808f, 3248f, 40f, 50f) };
        Assert.Contains(boxes, b => MathF.Abs(result.Position.X - b.Item1) <= b.Item3 && MathF.Abs(result.Position.Y - b.Item2) <= b.Item4);
    }

    [Fact]
    public void RecallGroup10_WithRelativePoint_UsesBuoy()
    {
        var seen = new List<(int Hunt, int Id)>();
        Func<int, int, IReadOnlyList<Vector2>?> buoys = (hunt, id) =>
        {
            seen.Add((hunt, id));
            return id == 10 ? new[] { new Vector2(8000, 8000) } : null;
        };
        var result = TeamEntry.Recall(TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3), buoys: buoys);
        Assert.Contains((-3, 10), seen);
        Assert.True(result.UsedBuoy);
        Assert.InRange(MathF.Abs(result.Position.X - 8000), 0, 125);
        Assert.InRange(MathF.Abs(result.Position.Y - 8000), 0, 125);
    }

    [Fact]
    public void RecallGroup10_SameSeedAndBuoy_ReplaysIdentically()
    {
        Func<int, int, IReadOnlyList<Vector2>?> buoys = (hunt, id) => id == 10 ? new[] { new Vector2(8000, 8000) } : null;
        var first = TeamEntry.Recall(TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3), buoys: buoys);
        var second = TeamEntry.Recall(TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3), buoys: buoys);
        Assert.True(first.UsedBuoy);
        Assert.True(second.UsedBuoy);
        Assert.Equal(first.Position, second.Position);
    }
}
