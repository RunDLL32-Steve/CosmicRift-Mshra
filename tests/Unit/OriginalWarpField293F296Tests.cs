using System.Numerics;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F293–RT-F296: LIO/Rogue.lio type 4 rows 7–10 (Northern CrossA/B/C and HyperBuoyWarp), their derived
/// sector-map centres, and the warp-group 0 / group 10 resolver and recall behaviour they exercise.
/// </summary>
public sealed class OriginalWarpField293F296Tests
{
    private static IReadOnlyList<OriginalWarpField> Rows() => OriginalWarpField.LoadRogue(OriginalAssets.Root!);

    [RequiresOriginalAssetsFact]
    public void NorthernCrossAndHyperBuoyRows_MatchTheLioTextExactly()
    {
        var rows = Rows().ToDictionary(r => r.Row);
        Assert.Equal(new OriginalWarpField(7, 5, "Northern CrossA", 26176, 2976, 100, 80, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""), rows[7]);
        Assert.Equal(new OriginalWarpField(8, 6, "Northern CrossB", 26176, 3616, 100, 80, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""), rows[8]);
        Assert.Equal(new OriginalWarpField(9, 7, "Northern CrossC", 26496, 3296, 80, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""), rows[9]);
        Assert.Equal(new OriginalWarpField(10, 8, "HyperBuoyWarp", 0, 0, 250, 250, 10, -3, 0, 500, 0, 500, 10, OriginalWarpMode.Anybody, 0, ""), rows[10]);
        // Northern CrossD: the fourth team-1 row of group 0, included by the Candidates assertion below.
        Assert.Equal(new OriginalWarpField(55, 3, "Northern CrossD", 25856, 3296, 80, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""), rows[55]);
    }

    [Fact]
    public void DerivedMap_RowsKeepRawLioAndWorldCentreIsLioMinus48()
    {
        var map = TestWorld.RogueMap;
        (int LioRow, int LioX, int LioY, float X, float Y, int Width, int Height, int RelativeId, int HuntFrequency, int WarpGroup, WarpFieldMode Mode, int ModeParameter) Expected(int row, int lioX, int lioY, float x, float y, int w, int h, int relative, int group, WarpFieldMode mode, int param) =>
            (row, lioX, lioY, x, y, w, h, relative, -3, group, mode, param);
        var expectedRows = new[]
        {
            Expected(7, 26176, 2976, 26128f, 2928f, 100, 80, 0, 0, WarpFieldMode.SpecificTeam, 1),
            Expected(8, 26176, 3616, 26128f, 3568f, 100, 80, 0, 0, WarpFieldMode.SpecificTeam, 1),
            Expected(9, 26496, 3296, 26448f, 3248f, 80, 100, 0, 0, WarpFieldMode.SpecificTeam, 1),
            Expected(10, 0, 0, -48f, -48f, 250, 250, 10, 10, WarpFieldMode.Anybody, 0),
        };
        foreach (var expected in expectedRows)
        {
            var field = map.WarpFields.Single(f => f.LioRow == expected.LioRow);
            Assert.Equal(expected, (field.LioRow, field.LioX, field.LioY, field.X, field.Y, field.Width, field.Height, field.RelativeId, field.HuntFrequency, field.WarpGroup, field.Mode, field.ModeParameter));
            Assert.Equal((0, 500, 0, 500, ""), (field.MinPlayerCount, field.MaxPlayerCount, field.MinPlayersInArea, field.MaxPlayersInArea, field.SkillLogic));
        }
    }

    [Fact]
    public void Candidates_GroupZero_TeamOne_IncludesNorthernCrossRowsOnly()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        var (valid, escape) = resolver.Candidates(0, new WarpContext { Team = 1 });
        Assert.Equal(new[] { 7, 8, 9, 55 }, valid.Select(c => c.Field.LioRow).ToArray());
        Assert.Equal(new[] { new Vector2(26128, 2928), new Vector2(26128, 3568), new Vector2(26448, 3248), new Vector2(25808, 3248) },
            valid.Select(c => c.Centre).ToArray());
        Assert.Equal(28, escape!.Field.LioRow); // the Unassigned escape is kept apart from Valid
        // Other teams see only their own rows, and no Northern Cross row.
        Assert.Equal(new[] { 6 }, resolver.Candidates(0, new WarpContext { Team = 0 }).Valid.Select(c => c.Field.LioRow).ToArray());
        Assert.Equal(new[] { 29 }, resolver.Candidates(0, new WarpContext { Team = 2 }).Valid.Select(c => c.Field.LioRow).ToArray());
        Assert.Equal(new[] { 30, 31, 32, 56 }, resolver.Candidates(0, new WarpContext { Team = 3 }).Valid.Select(c => c.Field.LioRow).ToArray());
    }

    [Fact]
    public void Candidates_GroupTen_WithoutRelativePoints_HasNoCandidate()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        var (valid, escape) = resolver.Candidates(10, new WarpContext { Team = 1 });
        Assert.Empty(valid);
        Assert.Null(escape);
        // A delegate that never resolves (-3, 10) also leaves the group empty.
        var (noPoint, _) = resolver.Candidates(10, new WarpContext { Team = 1, RelativePoints = (hunt, id) => null });
        Assert.Empty(noPoint);
        // Only the exact (huntFrequency -3, relativeId 10) pair resolves; a point for another hunt does not.
        var (wrongHunt, _) = resolver.Candidates(10, new WarpContext { Team = 1, RelativePoints = (hunt, id) => hunt == -2 && id == 10 ? [new Vector2(8000, 8000)] : null });
        Assert.Empty(wrongHunt);
        var (found, _) = resolver.Candidates(10, new WarpContext { Team = 1, RelativePoints = (hunt, id) => hunt == -3 && id == 10 ? [new Vector2(8000, 8000)] : null });
        Assert.Single(found);
        Assert.Equal((10, new Vector2(8000, 8000)), (found[0].Field.LioRow, found[0].Centre));
    }

    [Fact]
    public void Recall_GroupTen_WithoutRelativePoint_FallsBackToRespawnGroupZero()
    {
        var sector = TestWorld.RogueCatalog().Sector;
        var map = TestWorld.RogueMap;
        var recall = TeamEntry.Recall(sector, map, 10, 1, 1, new SeededWarpRandom(3));
        Assert.False(recall.UsedBuoy);
        var boxes = map.WarpFields.Where(f => f.WarpGroup == 0 && f.Mode == WarpFieldMode.SpecificTeam && f.ModeParameter == 1).ToArray();
        Assert.Contains(boxes, b => MathF.Abs(recall.Position.X - b.X) <= b.Width / 2f && MathF.Abs(recall.Position.Y - b.Y) <= b.Height / 2f);
        Assert.False(map.IsBlocked(recall.Position));
        // A delegate that resolves nothing behaves the same as no delegate at all.
        Assert.False(TeamEntry.Recall(sector, map, 10, 1, 1, new SeededWarpRandom(3), (hunt, id) => null).UsedBuoy);
    }

    [Fact]
    public void Recall_GroupTen_WithRelativePoint_UsesBuoy()
    {
        var sector = TestWorld.RogueCatalog().Sector;
        var map = TestWorld.RogueMap;
        var calls = new List<(int Hunt, int Id)>();
        var buoy = new Vector2(8000, 8000);
        var recall = TeamEntry.Recall(sector, map, 10, 1, 1, new SeededWarpRandom(3),
            (hunt, id) => { calls.Add((hunt, id)); return hunt == -3 && id == 10 ? [buoy] : null; });
        Assert.True(recall.UsedBuoy);
        Assert.Equal(new[] { (-3, 10) }, calls.ToArray());
        var box = map.WarpFields.Single(f => f.WarpGroup == 10);
        Assert.InRange(recall.Position.X, buoy.X - box.Width / 2f, buoy.X + box.Width / 2f);
        Assert.InRange(recall.Position.Y, buoy.Y - box.Height / 2f, buoy.Y + box.Height / 2f);
        Assert.False(map.IsBlocked(recall.Position));
    }

    [Fact]
    public void Candidates_RejectsCountsOutsideEveryRowRange()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        Assert.Empty(resolver.Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 501 }).Valid);
        Assert.Equal(resolver.Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 1 }).Valid.Select(c => c.Field.LioRow).ToArray(),
            resolver.Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 0 }).Valid.Select(c => c.Field.LioRow).ToArray());
    }

    [RequiresOriginalAssetsFact]
    public void Rows_HaveUniqueRowAndId_AndReloadingIsIdentical()
    {
        var first = Rows();
        var second = Rows();
        Assert.Equal(first, second);
        Assert.Equal(13, first.Select(r => r.Row).Distinct().Count());
        Assert.Equal(13, first.Select(r => r.Id).Distinct().Count());
    }

    [Fact]
    public void RepeatedCalls_GiveTheSameCandidatesAndRecall()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        var context = new WarpContext { Team = 1 };
        Assert.Equal(resolver.Candidates(0, context).Valid, resolver.Candidates(0, context).Valid);
        var sector = TestWorld.RogueCatalog().Sector;
        var first = TeamEntry.Recall(sector, TestWorld.RogueMap, 10, 1, 1, new SeededWarpRandom(7));
        var second = TeamEntry.Recall(sector, TestWorld.RogueMap, 10, 1, 1, new SeededWarpRandom(7));
        Assert.Equal(first, second);
    }
}
