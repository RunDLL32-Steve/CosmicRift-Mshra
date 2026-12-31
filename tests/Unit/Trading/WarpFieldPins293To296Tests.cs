using System.Numerics;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests;

namespace RogueTrader.UnitTests.Trading;

public sealed class WarpFieldPins293To296Tests
{
    private sealed class CountingRandom : IWarpRandom
    {
        public int Calls { get; private set; }
        public int Next(int minInclusive, int maxExclusive)
        {
            Calls++;
            return minInclusive;
        }
    }

    private static WarpFieldDefinition FieldByRow(int row) =>
        TestWorld.RogueMap.WarpFields.Single(f => f.LioRow == row);

    [RequiresOriginalAssetsFact]
    public void Row7_NorthernCrossA_ExactRecord()
    {
        var row = OriginalWarpField.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 7);
        Assert.Equal(new OriginalWarpField(7, 5, "Northern CrossA", 26176, 2976, 100, 80, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""), row);
    }

    [RequiresOriginalAssetsFact]
    public void Row8_NorthernCrossB_ExactRecord()
    {
        var row = OriginalWarpField.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 8);
        Assert.Equal(new OriginalWarpField(8, 6, "Northern CrossB", 26176, 3616, 100, 80, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""), row);
    }

    [RequiresOriginalAssetsFact]
    public void Row9_NorthernCrossC_ExactRecord()
    {
        var row = OriginalWarpField.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 9);
        Assert.Equal(new OriginalWarpField(9, 7, "Northern CrossC", 26496, 3296, 80, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""), row);
    }

    [RequiresOriginalAssetsFact]
    public void Row10_HyperBuoyWarp_ExactRecord()
    {
        var row = OriginalWarpField.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 10);
        Assert.Equal(new OriginalWarpField(10, 8, "HyperBuoyWarp", 0, 0, 250, 250, 10, -3, 0, 500, 0, 500, 10, OriginalWarpMode.Anybody, 0, ""), row);
    }

    [Fact]
    public void DerivedMap_FourRows_RawLioAndWorldCentreMinus48()
    {
        Assert.Equal((26176, 2976, 26128f, 2928f, 100, 80, 0, WarpFieldMode.SpecificTeam, 1, 0),
            (FieldByRow(7).LioX, FieldByRow(7).LioY, FieldByRow(7).X, FieldByRow(7).Y, FieldByRow(7).Width, FieldByRow(7).Height, FieldByRow(7).WarpGroup, FieldByRow(7).Mode, FieldByRow(7).ModeParameter, FieldByRow(7).RelativeId));
        Assert.Equal((26176, 3616, 26128f, 3568f, 100, 80, 0, WarpFieldMode.SpecificTeam, 1, 0),
            (FieldByRow(8).LioX, FieldByRow(8).LioY, FieldByRow(8).X, FieldByRow(8).Y, FieldByRow(8).Width, FieldByRow(8).Height, FieldByRow(8).WarpGroup, FieldByRow(8).Mode, FieldByRow(8).ModeParameter, FieldByRow(8).RelativeId));
        Assert.Equal((26496, 3296, 26448f, 3248f, 80, 100, 0, WarpFieldMode.SpecificTeam, 1, 0),
            (FieldByRow(9).LioX, FieldByRow(9).LioY, FieldByRow(9).X, FieldByRow(9).Y, FieldByRow(9).Width, FieldByRow(9).Height, FieldByRow(9).WarpGroup, FieldByRow(9).Mode, FieldByRow(9).ModeParameter, FieldByRow(9).RelativeId));
        Assert.Equal((0, 0, -48f, -48f, 250, 250, 10, WarpFieldMode.Anybody, 0, 10),
            (FieldByRow(10).LioX, FieldByRow(10).LioY, FieldByRow(10).X, FieldByRow(10).Y, FieldByRow(10).Width, FieldByRow(10).Height, FieldByRow(10).WarpGroup, FieldByRow(10).Mode, FieldByRow(10).ModeParameter, FieldByRow(10).RelativeId));
    }

    [Fact]
    public void CandidatesGroup0_Team1_IncludesNorthernCrossRowsOnly()
    {
        var random = new CountingRandom();
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, random).Candidates(0, new WarpContext { Team = 1 });
        Assert.Equal(new[] { 7, 8, 9, 55 }, valid.Select(c => c.Field.LioRow));
        Assert.Equal(new[] { new Vector2(26128, 2928), new Vector2(26128, 3568), new Vector2(26448, 3248), new Vector2(25808, 3248) }, valid.Select(c => c.Centre));
        Assert.NotNull(escape);
        Assert.Equal(28, escape!.Field.LioRow);
        Assert.Equal(WarpFieldMode.Unassigned, escape.Field.Mode);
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
        var at500 = resolver.Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 500 });
        Assert.Equal(new[] { 7, 8, 9, 55 }, at500.Valid.Select(c => c.Field.LioRow));
        var at501 = resolver.Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 501 });
        Assert.Empty(at501.Valid);
        Assert.Null(at501.Escape);
        var atZero = resolver.Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 0 });
        Assert.Equal(new[] { 7, 8, 9, 55 }, atZero.Valid.Select(c => c.Field.LioRow));
    }

    [Fact]
    public void CandidatesGroup10_NoRelativePoints_ReturnsNoCandidate()
    {
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(10, new WarpContext { Team = 1 });
        Assert.Empty(valid);
        Assert.Null(escape);
    }

    [Fact]
    public void CandidatesGroup10_RelativePoint_ExpandsToSuppliedPoint()
    {
        var seen = new List<(int Hunt, int Id)>();
        IReadOnlyList<Vector2>? Points(int hunt, int id)
        {
            seen.Add((hunt, id));
            return hunt == -3 && id == 10 ? [new Vector2(1234, 2345)] : null;
        }
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(10, new WarpContext { Team = 1, RelativePoints = Points });
        Assert.Contains((-3, 10), seen);
        Assert.Single(valid);
        Assert.Equal(10, valid[0].Field.LioRow);
        Assert.Equal(new Vector2(1234, 2345), valid[0].Centre);
        Assert.Equal((250, 250), (valid[0].Field.Width, valid[0].Field.Height));
        Assert.Null(escape);
    }

    [Fact]
    public void CandidatesGroup10_EmptyPointsOrWrongKey_ReturnsNoCandidate()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        var empty = resolver.Candidates(10, new WarpContext
        {
            Team = 1,
            RelativePoints = (hunt, id) => hunt == -3 && id == 10 ? [] : null,
        });
        Assert.Empty(empty.Valid);
        Assert.Null(empty.Escape);

        var wrongKey = resolver.Candidates(10, new WarpContext
        {
            Team = 1,
            RelativePoints = (hunt, id) => hunt == -3 && id == 11 ? [new Vector2(1, 1)] : null,
        });
        Assert.Empty(wrongKey.Valid);
        Assert.Null(wrongKey.Escape);
    }

    [Fact]
    public void CandidatesGroup10_ReturnedCandidateUnaffectedBySourceListMutation()
    {
        var source = new List<Vector2> { new(500, 600) };
        var (valid, _) = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1)).Candidates(10, new WarpContext
        {
            Team = 1,
            RelativePoints = (hunt, id) => hunt == -3 && id == 10 ? source : null,
        });
        source.Add(new Vector2(9999, 9999));
        source.Clear();
        Assert.Single(valid);
        Assert.Equal(new Vector2(500, 600), valid[0].Centre);
    }

    [Fact]
    public void RecallGroup10_NoBuoy_FallsBackToTeam1Spawn()
    {
        var result = TeamEntry.Recall(TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3));
        Assert.False(result.UsedBuoy);
        var boxes = new[]
        {
            (new Vector2(26128, 2928), 50f, 40f),
            (new Vector2(26128, 3568), 50f, 40f),
            (new Vector2(26448, 3248), 40f, 50f),
            (new Vector2(25808, 3248), 40f, 50f),
        };
        Assert.Contains(boxes, b => MathF.Abs(result.Position.X - b.Item1.X) <= b.Item2 && MathF.Abs(result.Position.Y - b.Item1.Y) <= b.Item3);
    }

    [Fact]
    public void RecallGroup10_WithRelativePoint_UsesBuoy()
    {
        var seen = new List<(int Hunt, int Id)>();
        IReadOnlyList<Vector2>? Buoys(int hunt, int id)
        {
            seen.Add((hunt, id));
            return id == 10 ? [new Vector2(8000, 8000)] : null;
        }
        var result = TeamEntry.Recall(TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3), buoys: Buoys);
        Assert.Contains((-3, 10), seen);
        Assert.True(result.UsedBuoy);
        Assert.True(MathF.Abs(result.Position.X - 8000) <= 125, $"X {result.Position.X} not within 125 of 8000");
        Assert.True(MathF.Abs(result.Position.Y - 8000) <= 125, $"Y {result.Position.Y} not within 125 of 8000");
    }

    [Fact]
    public void RecallGroup10_SameSeedAndBuoy_ReplaysIdentically()
    {
        IReadOnlyList<Vector2>? Buoys(int hunt, int id) => id == 10 ? [new Vector2(8000, 8000)] : null;
        var first = TeamEntry.Recall(TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3), buoys: Buoys);
        var second = TeamEntry.Recall(TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3), buoys: Buoys);
        Assert.True(first.UsedBuoy);
        Assert.True(second.UsedBuoy);
        Assert.Equal(first.Position, second.Position);
    }
}
