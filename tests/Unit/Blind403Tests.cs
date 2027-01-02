using System.Numerics;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class Blind403By3a018d4b
{
    [Fact]
    public void DerivedRow55_MatchesRogueMapTupleExactly()
    {
        var field = TestWorld.RogueMap.WarpFields.Single(f => f.LioRow == 55);
        Assert.Equal(55, field.LioRow);
        Assert.Equal("Northern CrossD", field.Name);
        Assert.Equal(25856, field.LioX);
        Assert.Equal(3296, field.LioY);
        Assert.Equal(25808f, field.X);
        Assert.Equal(3248f, field.Y);
        Assert.Equal(80, field.Width);
        Assert.Equal(100, field.Height);
        Assert.Equal(0, field.RelativeId);
        Assert.Equal(-3, field.HuntFrequency);
        Assert.Equal(0, field.MinPlayerCount);
        Assert.Equal(500, field.MaxPlayerCount);
        Assert.Equal(0, field.MinPlayersInArea);
        Assert.Equal(500, field.MaxPlayersInArea);
        Assert.Equal(0, field.WarpGroup);
        Assert.Equal(WarpFieldMode.SpecificTeam, field.Mode);
        Assert.Equal(1, field.ModeParameter);
        Assert.Equal("", field.SkillLogic);
        Assert.Equal(new Vector2(25808, 3248), field.Centre);
        Assert.Equal(field.LioX - 48, field.X);
        Assert.Equal(field.LioY - 48, field.Y);
    }

    [Fact]
    public void DerivedRow56_MatchesRogueMapTupleExactly()
    {
        var field = TestWorld.RogueMap.WarpFields.Single(f => f.LioRow == 56);
        Assert.Equal(56, field.LioRow);
        Assert.Equal("YankeeStationD", field.Name);
        Assert.Equal(7152, field.LioX);
        Assert.Equal(27328, field.LioY);
        Assert.Equal(7104f, field.X);
        Assert.Equal(27280f, field.Y);
        Assert.Equal(100, field.Width);
        Assert.Equal(100, field.Height);
        Assert.Equal(0, field.RelativeId);
        Assert.Equal(-3, field.HuntFrequency);
        Assert.Equal(0, field.MinPlayerCount);
        Assert.Equal(500, field.MaxPlayerCount);
        Assert.Equal(0, field.MinPlayersInArea);
        Assert.Equal(500, field.MaxPlayersInArea);
        Assert.Equal(0, field.WarpGroup);
        Assert.Equal(WarpFieldMode.SpecificTeam, field.Mode);
        Assert.Equal(3, field.ModeParameter);
        Assert.Equal("", field.SkillLogic);
        Assert.Equal(new Vector2(7104, 27280), field.Centre);
        Assert.Equal(field.LioX - 48, field.X);
        Assert.Equal(field.LioY - 48, field.Y);
    }

    [Fact]
    public void Candidates_Team1_ContainsRow55_Once_AndNoRow56()
    {
        var valid = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(0, new WarpContext { Team = 1 }).Valid;
        var row55 = valid.Where(c => c.Field.LioRow == 55).ToArray();
        Assert.Single(row55);
        Assert.Equal(new Vector2(25808, 3248), row55[0].Centre);
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 56);
    }

    [Fact]
    public void Candidates_Team3_ContainsRow56_Once_AndNoRow55()
    {
        var valid = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(0, new WarpContext { Team = 3 }).Valid;
        var row56 = valid.Where(c => c.Field.LioRow == 56).ToArray();
        Assert.Single(row56);
        Assert.Equal(new Vector2(7104, 27280), row56[0].Centre);
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 55);
    }

    [Fact]
    public void Candidates_Team0_ContainsNeitherRow55NorRow56()
    {
        var valid = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(0, new WarpContext { Team = 0 }).Valid;
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 55);
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 56);
    }

    [Fact]
    public void Candidates_Team2_ContainsNeitherRow55NorRow56()
    {
        var valid = new WarpResolver(TestWorld.RogueMap, new SeededWarpRandom(1))
            .Candidates(0, new WarpContext { Team = 2 }).Valid;
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 55);
        Assert.DoesNotContain(valid, c => c.Field.LioRow == 56);
    }
}
