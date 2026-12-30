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

    private static OriginalWarpField RogueRow(int row) =>
        OriginalWarpField.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == row);

    [RequiresOriginalAssetsFact]
    public void Row7_NorthernCrossA_ExactRecord()
    {
        Assert.Equal(
            new OriginalWarpField(7, 5, "Northern CrossA", 26176, 2976, 100, 80, 0, -3, 0, 500, 0, 500, 0,
                OriginalWarpMode.SpecificTeam, 1, ""),
            RogueRow(7));
    }

    [RequiresOriginalAssetsFact]
    public void Row8_NorthernCrossB_ExactRecord()
    {
        Assert.Equal(
            new OriginalWarpField(8, 6, "Northern CrossB", 26176, 3616, 100, 80, 0, -3, 0, 500, 0, 500, 0,
                OriginalWarpMode.SpecificTeam, 1, ""),
            RogueRow(8));
    }

    [RequiresOriginalAssetsFact]
    public void Row9_NorthernCrossC_ExactRecord()
    {
        Assert.Equal(
            new OriginalWarpField(9, 7, "Northern CrossC", 26496, 3296, 80, 100, 0, -3, 0, 500, 0, 500, 0,
                OriginalWarpMode.SpecificTeam, 1, ""),
            RogueRow(9));
    }

    [RequiresOriginalAssetsFact]
    public void Row10_HyperBuoyWarp_ExactRecord()
    {
        Assert.Equal(
            new OriginalWarpField(10, 8, "HyperBuoyWarp", 0, 0, 250, 250, 10, -3, 0, 500, 0, 500, 10,
                OriginalWarpMode.Anybody, 0, ""),
            RogueRow(10));
    }

    [Fact]
    public void DerivedMap_FourRows_RawLioAndWorldCentreMinus48()
    {
        var fields = TestWorld.RogueMap.WarpFields;
        var expected = new[]
        {
            (LioRow: 7, LioX: 26176, LioY: 2976, X: 26128f, Y: 2928f, Width: 100, Height: 80, WarpGroup: 0, Mode: WarpFieldMode.SpecificTeam, ModeParameter: 1, RelativeId: 0),
            (LioRow: 8, LioX: 26176, LioY: 3616, X: 26128f, Y: 3568f, Width: 100, Height: 80, WarpGroup: 0, Mode: WarpFieldMode.SpecificTeam, ModeParameter: 1, RelativeId: 0),
            (LioRow: 9, LioX: 26496, LioY: 3296, X: 26448f, Y: 3248f, Width: 80, Height: 100, WarpGroup: 0, Mode: WarpFieldMode.SpecificTeam, ModeParameter: 1, RelativeId: 0),
            (LioRow: 10, LioX: 0, LioY: 0, X: -48f, Y: -48f, Width: 250, Height: 250, WarpGroup: 10, Mode: WarpFieldMode.Anybody, ModeParameter: 0, RelativeId: 10),
        };

        foreach (var e in expected)
        {
            var field = fields.Single(f => f.LioRow == e.LioRow);
            Assert.Equal(e.LioX, field.LioX);
            Assert.Equal(e.LioY, field.LioY);
            Assert.Equal(e.X, field.X);
            Assert.Equal(e.Y, field.Y);
            Assert.Equal(e.Width, field.Width);
            Assert.Equal(e.Height, field.Height);
            Assert.Equal(e.WarpGroup, field.WarpGroup);
            Assert.Equal(e.Mode, field.Mode);
            Assert.Equal(e.ModeParameter, field.ModeParameter);
            Assert.Equal(e.RelativeId, field.RelativeId);
            Assert.Equal(new Vector2(e.X, e.Y), field.Centre);
        }
    }

    [Fact]
    public void CandidatesGroup0_Team1_IncludesNorthernCrossRowsOnly()
    {
        var random = new CountingWarpRandom();
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, random)
            .Candidates(0, new WarpContext { Team = 1 });

        Assert.Equal(new[] { 7, 8, 9, 55 }, valid.Select(c => c.Field.LioRow));
        Assert.Equal(
            new[] { new Vector2(26128, 2928), new Vector2(26128, 3568), new Vector2(26448, 3248), new Vector2(25808, 3248) },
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
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(0, new WarpContext { Team = 0 });

        Assert.Equal(new[] { 6 }, valid.Select(c => c.Field.LioRow));
        Assert.DoesNotContain(valid, c => c.Field.LioRow is 7 or 8 or 9 or 55);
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
        var (valid, escape) = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(10, new WarpContext
            {
                Team = 1,
                RelativePoints = (hunt, id) =>
                {
                    seen.Add((hunt, id));
                    return hunt == -3 && id == 10 ? new[] { new Vector2(1234, 2345) } : null;
                },
            });

        Assert.Contains((-3, 10), seen);
        Assert.Single(valid);
        Assert.Equal(10, valid[0].Field.LioRow);
        Assert.Equal(new Vector2(1234, 2345), valid[0].Centre);
        Assert.Equal(250, valid[0].Field.Width);
        Assert.Equal(250, valid[0].Field.Height);
        Assert.Null(escape);
    }

    [Fact]
    public void CandidatesGroup10_EmptyPointsOrWrongKey_ReturnsNoCandidate()
    {
        var empty = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(10, new WarpContext
            {
                Team = 1,
                RelativePoints = (hunt, id) => hunt == -3 && id == 10 ? Array.Empty<Vector2>() : null,
            });
        Assert.Empty(empty.Valid);
        Assert.Null(empty.Escape);

        var wrongKey = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(10, new WarpContext
            {
                Team = 1,
                RelativePoints = (hunt, id) => hunt == -3 && id == 11 ? new[] { new Vector2(1, 1) } : null,
            });
        Assert.Empty(wrongKey.Valid);
        Assert.Null(wrongKey.Escape);
    }

    [Fact]
    public void CandidatesGroup10_ReturnedCandidateUnaffectedBySourceListMutation()
    {
        var source = new List<Vector2> { new(500, 600) };
        var (valid, _) = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(10, new WarpContext
            {
                Team = 1,
                RelativePoints = (hunt, id) => hunt == -3 && id == 10 ? source : null,
            });

        Assert.Single(valid);
        Assert.Equal(new Vector2(500, 600), valid[0].Centre);

        source.Add(new Vector2(9999, 9999));
        source.Clear();

        Assert.Single(valid);
        Assert.Equal(new Vector2(500, 600), valid[0].Centre);
    }

    [Fact]
    public void RecallGroup10_NoBuoy_FallsBackToTeam1Spawn()
    {
        var result = TeamEntry.Recall(
            TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3));

        Assert.False(result.UsedBuoy);
        var boxes = new[]
        {
            (Centre: new Vector2(26128, 2928), HalfW: 50, HalfH: 40),
            (Centre: new Vector2(26128, 3568), HalfW: 50, HalfH: 40),
            (Centre: new Vector2(26448, 3248), HalfW: 40, HalfH: 50),
            (Centre: new Vector2(25808, 3248), HalfW: 40, HalfH: 50),
        };
        Assert.True(
            boxes.Any(b => Math.Abs(result.Position.X - b.Centre.X) <= b.HalfW && Math.Abs(result.Position.Y - b.Centre.Y) <= b.HalfH),
            $"Position {result.Position} is not inside any team-1 group-0 box.");
    }

    [Fact]
    public void RecallGroup10_WithRelativePoint_UsesBuoy()
    {
        var seen = new List<(int Hunt, int Id)>();
        var result = TeamEntry.Recall(
            TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3),
            buoys: (hunt, id) =>
            {
                seen.Add((hunt, id));
                return id == 10 ? new[] { new Vector2(8000, 8000) } : null;
            });

        Assert.Contains((-3, 10), seen);
        Assert.True(result.UsedBuoy);
        Assert.True(Math.Abs(result.Position.X - 8000) <= 125, $"Position {result.Position} is not within 125 of (8000, 8000) on X.");
        Assert.True(Math.Abs(result.Position.Y - 8000) <= 125, $"Position {result.Position} is not within 125 of (8000, 8000) on Y.");
    }

    [Fact]
    public void RecallGroup10_SameSeedAndBuoy_ReplaysIdentically()
    {
        RecallResult Call() => TeamEntry.Recall(
            TestWorld.RogueCatalog().Sector, TestWorld.RogueMap, 10, team: 1, arenaPlayerCount: 1, new SeededWarpRandom(3),
            buoys: (hunt, id) => id == 10 ? new[] { new Vector2(8000, 8000) } : null);

        var first = Call();
        var second = Call();

        Assert.True(first.UsedBuoy);
        Assert.True(second.UsedBuoy);
        Assert.Equal(first.Position, second.Position);
    }
}
