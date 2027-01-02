using System.Numerics;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F341/RT-F342 acceptance: the derived shipped-map form of LIO/Rogue.lio warp rows 55/56
/// (pinned raw in <see cref="OriginalWarpFieldRows55_56Tests"/>) and the seeded
/// <see cref="WarpResolver"/> reaching them. Tests only; RT-F341/RT-F342 stay unchecked pending
/// RT-F052 native acceptance.
/// </summary>
public sealed class OriginalWarpField55_56DerivedTests
{
    private static WarpFieldDefinition Row(int lioRow) => TestWorld.RogueMap.WarpFields.Single(f => f.LioRow == lioRow);

    [Fact]
    public void DerivedMap_Row55_EqualsExpectedTuple()
    {
        var field = Row(55);
        Assert.Equal(
            new WarpFieldDefinition(55, "Northern CrossD", 25856, 3296, 25808f, 3248f, 80, 100, 0, -3, 0, 500, 0, 500, 0, WarpFieldMode.SpecificTeam, 1, ""),
            field);
        // LIO minus 48, field by field (the raw line is pinned in OriginalWarpFieldRows55_56Tests).
        Assert.Equal(25856 - 48, (int)field.X);
        Assert.Equal(3296 - 48, (int)field.Y);
        Assert.Equal(new Vector2(25808, 3248), field.Centre);
    }

    [Fact]
    public void DerivedMap_Row56_EqualsExpectedTuple()
    {
        var field = Row(56);
        Assert.Equal(
            new WarpFieldDefinition(56, "YankeeStationD", 7152, 27328, 7104f, 27280f, 100, 100, 0, -3, 0, 500, 0, 500, 0, WarpFieldMode.SpecificTeam, 3, ""),
            field);
        Assert.Equal(7152 - 48, (int)field.X);
        Assert.Equal(27328 - 48, (int)field.Y);
        Assert.Equal(new Vector2(7104, 27280), field.Centre);
    }

    [Fact]
    public void DerivedMap_Rows55And56_AreUniqueAndWorldCentreIsLioMinus48()
    {
        var map = TestWorld.RogueMap;
        Assert.Single(map.WarpFields, f => f.LioRow == 55);
        Assert.Single(map.WarpFields, f => f.LioRow == 56);
        Assert.Equal(new[] { 55, 56 }, map.WarpFields.Where(f => f.LioRow is 55 or 56).Select(f => f.LioRow).OrderBy(r => r).ToArray());
        foreach (var row in new[] { 55, 56 })
        {
            var field = Row(row);
            Assert.Equal(field.LioX - 48, (int)field.X);
            Assert.Equal(field.LioY - 48, (int)field.Y);
            Assert.Equal((0, 500, 0, 500, 0, -3, WarpFieldMode.SpecificTeam, ""), (field.MinPlayerCount, field.MaxPlayerCount, field.MinPlayersInArea, field.MaxPlayersInArea, field.WarpGroup, field.HuntFrequency, field.Mode, field.SkillLogic));
        }
        Assert.Equal(1, Row(55).ModeParameter);
        Assert.Equal(3, Row(56).ModeParameter);
    }

    [Fact]
    public void Candidates_Team1_IncludesExactlyOneRow55_AndExcludes56()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        var valid = resolver.Candidates(0, new WarpContext { Team = 1 }).Valid;
        Assert.Single(valid, c => c.Field.LioRow == 55);
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 56);
        Assert.Equal(new Vector2(25808, 3248), valid.Single(c => c.Field.LioRow == 55).Centre);
        Assert.Equal(valid.Select(c => c.Field.LioRow).Distinct().Count(), valid.Count);
    }

    [Fact]
    public void Candidates_Team3_IncludesExactlyOneRow56_AndExcludes55()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        var valid = resolver.Candidates(0, new WarpContext { Team = 3 }).Valid;
        Assert.Single(valid, c => c.Field.LioRow == 56);
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 55);
        Assert.Equal(new Vector2(7104, 27280), valid.Single(c => c.Field.LioRow == 56).Centre);
        Assert.Equal(valid.Select(c => c.Field.LioRow).Distinct().Count(), valid.Count);
    }

    [Fact]
    public void Candidates_Teams0And2_ExcludeRows55And56()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        foreach (var team in new[] { 0, 2 })
        {
            var valid = resolver.Candidates(0, new WarpContext { Team = team }).Valid;
            Assert.DoesNotContain(valid, c => c.Field.LioRow == 55);
            Assert.DoesNotContain(valid, c => c.Field.LioRow == 56);
        }
    }

    [Fact]
    public void Candidates_MixedTeams_OnlyOwnRowAppears()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        foreach (var team in new[] { -1, 0, 1, 2, 3, 4, 99 })
        {
            var valid = resolver.Candidates(0, new WarpContext { Team = team }).Valid;
            Assert.Equal(team == 1 ? 1 : 0, valid.Count(c => c.Field.LioRow == 55));
            Assert.Equal(team == 3 ? 1 : 0, valid.Count(c => c.Field.LioRow == 56));
        }
    }

    [Fact]
    public void Candidates_InvalidArenaCount501_ExcludesRows55And56()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        foreach (var team in new[] { 1, 3 })
        {
            var valid = resolver.Candidates(0, new WarpContext { Team = team, ArenaPlayerCount = 501 }).Valid;
            Assert.DoesNotContain(valid, c => c.Field.LioRow is 55 or 56);
            var result = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1)).Resolve(0, new WarpContext { Team = team, ArenaPlayerCount = 501 });
            Assert.NotEqual(55, result?.Field.LioRow);
            Assert.NotEqual(56, result?.Field.LioRow);
        }
    }

    [Fact]
    public void Resolve_InvalidGroup999_ReturnsNull()
    {
        var resolver = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        Assert.Null(resolver.Resolve(999, new WarpContext { Team = 1 }));
        Assert.Null(resolver.Resolve(999, new WarpContext { Team = 3 }));
    }

    [Fact]
    public void Resolve_Seeds0To199_Team1_ReachesRow55_WithUnblockedInBoxPositions()
    {
        var map = TestWorld.RogueMap;
        var seen = new HashSet<int>();
        for (ulong seed = 0; seed < 200; seed++)
        {
            var result = new WarpResolver(map, new SeededWarpRandom(seed)).Resolve(0, new WarpContext { Team = 1 });
            Assert.NotNull(result);
            Assert.False(map.IsBlocked(result.Position));
            Assert.InRange(result.Position.X, result.Field.X - result.Field.Width / 2f, result.Field.X + result.Field.Width / 2f);
            Assert.InRange(result.Position.Y, result.Field.Y - result.Field.Height / 2f, result.Field.Y + result.Field.Height / 2f);
            seen.Add(result.Field.LioRow);
        }
        Assert.Contains(55, seen);
        Assert.DoesNotContain(56, seen);
    }

    [Fact]
    public void Resolve_Seeds0To199_Team3_ReachesRow56_WithUnblockedInBoxPositions()
    {
        var map = TestWorld.RogueMap;
        var seen = new HashSet<int>();
        for (ulong seed = 0; seed < 200; seed++)
        {
            var result = new WarpResolver(map, new SeededWarpRandom(seed)).Resolve(0, new WarpContext { Team = 3 });
            Assert.NotNull(result);
            Assert.False(map.IsBlocked(result.Position));
            Assert.InRange(result.Position.X, result.Field.X - result.Field.Width / 2f, result.Field.X + result.Field.Width / 2f);
            Assert.InRange(result.Position.Y, result.Field.Y - result.Field.Height / 2f, result.Field.Y + result.Field.Height / 2f);
            seen.Add(result.Field.LioRow);
        }
        Assert.Contains(56, seen);
        Assert.DoesNotContain(55, seen);
    }

    [Fact]
    public void RepeatedCalls_SameSeed_GiveSameCandidatesAndResolve()
    {
        var context = new WarpContext { Team = 1 };
        var first = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(42));
        var second = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(42));
        Assert.Equal(first.Candidates(0, context).Valid, second.Candidates(0, context).Valid);
        Assert.Equal(first.Resolve(0, context), second.Resolve(0, context));
        // Calling the same resolver twice with a fresh context returns the same candidates (Candidates draws no random numbers).
        Assert.Equal(first.Candidates(0, context).Valid, first.Candidates(0, context).Valid);
    }
}
