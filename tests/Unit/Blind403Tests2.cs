using System.Numerics;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class Blind403By3a018d4b2
{
    [Fact]
    public void Resolve_Seeds0To199_Team1_ReachesRow55_WithUnblockedInBoxPositions()
    {
        var seen = new HashSet<int>();
        for (var seed = 0; seed <= 199; seed++)
        {
            var result = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom((ulong)seed))
                .Resolve(0, new WarpContext { Team = 1 });
            Assert.NotNull(result);
            seen.Add(result.Field.LioRow);
            Assert.False(TestWorld.RogueMap.IsBlocked(result.Position));
            Assert.InRange(result.Position.X, result.Field.X - result.Field.Width / 2f, result.Field.X + result.Field.Width / 2f);
            Assert.InRange(result.Position.Y, result.Field.Y - result.Field.Height / 2f, result.Field.Y + result.Field.Height / 2f);
        }
        Assert.Contains(55, seen);
    }

    [Fact]
    public void Resolve_Seeds0To199_Team3_ReachesRow56_WithUnblockedInBoxPositions()
    {
        var seen = new HashSet<int>();
        for (var seed = 0; seed <= 199; seed++)
        {
            var result = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom((ulong)seed))
                .Resolve(0, new WarpContext { Team = 3 });
            Assert.NotNull(result);
            seen.Add(result.Field.LioRow);
            Assert.False(TestWorld.RogueMap.IsBlocked(result.Position));
            Assert.InRange(result.Position.X, result.Field.X - result.Field.Width / 2f, result.Field.X + result.Field.Width / 2f);
            Assert.InRange(result.Position.Y, result.Field.Y - result.Field.Height / 2f, result.Field.Y + result.Field.Height / 2f);
        }
        Assert.Contains(56, seen);
    }

    [Fact]
    public void Candidates_Team1_ArenaPlayerCount501_ExcludesRow55()
    {
        var valid = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 501 }).Valid;
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 55);
    }

    [Fact]
    public void Candidates_Team1_ArenaPlayerCount0_CountsAs1_IncludesRow55()
    {
        var valid = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(0, new WarpContext { Team = 1, ArenaPlayerCount = 0 }).Valid;
        var row55 = valid.Where(c => c.Field.LioRow == 55).ToArray();
        Assert.Single(row55);
        Assert.Equal(new Vector2(25808, 3248), row55[0].Centre);
    }

    [Fact]
    public void Resolve_CandidatesFirst_DoesNotChangeSeededResult()
    {
        var context = new WarpContext { Team = 1 };
        var resolverA = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        _ = resolverA.Candidates(0, context);
        var resultA = resolverA.Resolve(0, context);

        var resolverB = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1));
        var resultB = resolverB.Resolve(0, context);

        Assert.NotNull(resultA);
        Assert.NotNull(resultB);
        Assert.Equal(resultB, resultA);
    }
}
