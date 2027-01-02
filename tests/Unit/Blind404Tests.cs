using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class Blind404Byaa35b858
{
    private static MeteorShowerCatalog LoadShipped() =>
        MeteorShowerCatalog.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "hazards", "meteor_showers.json")));

    private static MeteorShowerSpawnDefinition Id13() => LoadShipped().Spawns.Single(s => s.Id == "13");

    [Fact]
    public void Id13GeometryMatchesRawMinus48()
    {
        var spawn = Id13();
        Assert.Equal("13", spawn.Id);
        Assert.Equal(16016f, spawn.X);
        Assert.Equal(13824f, spawn.Y);
        Assert.Equal(15000f, spawn.Width);
        Assert.Equal(15000f, spawn.Height);
    }

    [Fact]
    public void Id13DelaysAreRawTimesSix()
    {
        var spawn = Id13();
        Assert.Equal("13", spawn.Id);
        Assert.Equal(18000, spawn.AttemptTicks);
        Assert.Equal(36000, spawn.SucceedTicks);
    }

    [Fact]
    public void Id13InitialCountAndProbability()
    {
        var spawn = Id13();
        Assert.Equal("13", spawn.Id);
        Assert.Equal(1, spawn.InitialCount);
        Assert.Equal(1, spawn.Probability);
    }

    [Fact]
    public void Id13PlayerCountLimits()
    {
        var spawn = Id13();
        Assert.Equal("13", spawn.Id);
        Assert.Equal(0, spawn.MinPlayers);
        Assert.Equal(500, spawn.MaxPlayers);
    }

    [Fact]
    public void Id13DistancesAndLimitsMixUnlimitedAndLimited()
    {
        var spawn = Id13();
        Assert.Equal("13", spawn.Id);
        Assert.Equal(500f, spawn.MinPlayerDistance);
        Assert.Equal(0f, spawn.MaxPlayerDistance);
        Assert.Equal(-1, spawn.MaxInArea);
        Assert.Equal(3, spawn.MaxInLevel);
    }

    [Fact]
    public void Id13Announcement()
    {
        var spawn = Id13();
        Assert.Equal("13", spawn.Id);
        Assert.Equal("Meteor Shower Detected!", spawn.Announcement);
    }

    [Fact]
    public void CatalogHasExactlyFourSpawnsWithUniqueId13()
    {
        var catalog = LoadShipped();
        Assert.Equal(4, catalog.Spawns.Count);
        Assert.Equal(4, catalog.Spawns.Select(s => s.Id).Distinct().Count());
        Assert.Equal(new[] { "46", "80", "83", "13" }, catalog.Spawns.Select(s => s.Id));
        Assert.Single(catalog.Spawns, s => s.Id == "13");
    }
}
