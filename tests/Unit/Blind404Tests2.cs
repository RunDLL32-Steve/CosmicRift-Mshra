using System.Collections;
using System.Text.Json;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class Blind404Byaa35b8582
{
    private static string LoadShippedText() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "hazards", "meteor_showers.json"));

    private static MeteorShowerCatalog LoadShipped() => MeteorShowerCatalog.FromJson(LoadShippedText());

    private static void AssertId13Full(MeteorShowerSpawnDefinition spawn)
    {
        Assert.Equal("13", spawn.Id);
        Assert.Equal(16016f, spawn.X);
        Assert.Equal(13824f, spawn.Y);
        Assert.Equal(15000f, spawn.Width);
        Assert.Equal(15000f, spawn.Height);
        Assert.Equal(18000, spawn.AttemptTicks);
        Assert.Equal(36000, spawn.SucceedTicks);
        Assert.Equal(1, spawn.InitialCount);
        Assert.Equal(1, spawn.Probability);
        Assert.Equal(0, spawn.MinPlayers);
        Assert.Equal(500, spawn.MaxPlayers);
        Assert.Equal(500f, spawn.MinPlayerDistance);
        Assert.Equal(0f, spawn.MaxPlayerDistance);
        Assert.Equal(-1, spawn.MaxInArea);
        Assert.Equal(3, spawn.MaxInLevel);
        Assert.Equal("Meteor Shower Detected!", spawn.Announcement);
    }

    private static string ReplaceOnceAfter(string text, string marker, string target, string replacement)
    {
        var markerIndex = text.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(markerIndex >= 0, $"Marker not found: {marker}");
        var targetIndex = text.IndexOf(target, markerIndex, StringComparison.Ordinal);
        Assert.True(targetIndex >= 0, $"Target not found after marker: {target}");
        return text[..targetIndex] + replacement + text[(targetIndex + target.Length)..];
    }

    [Fact]
    public void ReloadingShippedFileTwiceGivesSameId13AndLeavesFirstCatalogUnchanged()
    {
        var first = LoadShipped();
        var firstSpawnBefore = first.Spawns.Single(s => s.Id == "13");
        AssertId13Full(firstSpawnBefore);

        var second = LoadShipped();
        Assert.Equal(4, second.Spawns.Count);
        AssertId13Full(second.Spawns.Single(s => s.Id == "13"));

        Assert.Equal(4, first.Spawns.Count);
        AssertId13Full(first.Spawns.Single(s => s.Id == "13"));
        Assert.Same(firstSpawnBefore, first.Spawns.Single(s => s.Id == "13"));
    }

    [Fact]
    public void SpawnsListRejectsMutationAndId13Unchanged()
    {
        var catalog = LoadShipped();
        Assert.Throws<NotSupportedException>(() => ((IList)catalog.Spawns).Add(null!));
        Assert.Equal(4, catalog.Spawns.Count);
        var spawn = catalog.Spawns.Single(s => s.Id == "13");
        Assert.Equal(16016f, spawn.X);
        Assert.Equal(18000, spawn.AttemptTicks);
        Assert.Equal(3, spawn.MaxInLevel);
        Assert.Equal("Meteor Shower Detected!", spawn.Announcement);
    }

    [Fact]
    public void DuplicateId13InJsonIsRejected()
    {
        var original = LoadShippedText();
        Assert.Contains("\"id\": \"83\"", original, StringComparison.Ordinal);
        var modified = original.Replace("\"id\": \"83\"", "\"id\": \"13\"", StringComparison.Ordinal);
        Assert.NotEqual(original, modified);
        Assert.Throws<ArgumentException>(() => MeteorShowerCatalog.FromJson(modified));
    }

    [Fact]
    public void MixedValidEntriesWithInvalidId13AttemptTicksIsRejected()
    {
        var original = LoadShippedText();
        var modified = ReplaceOnceAfter(original, "\"id\": \"13\"", "\"attemptTicks\": 18000", "\"attemptTicks\": 0");
        Assert.NotEqual(original, modified);
        Assert.Throws<ArgumentException>(() => MeteorShowerCatalog.FromJson(modified));
    }

    [Fact]
    public void CallerMutatingInputListAfterConstructionDoesNotChangeCatalog()
    {
        var shower = new MeteorShowerDefinition("402", 20000f, 21, 300, new WeaponDefinition
        {
            Id = "1007",
            MuzzleVelocity = 600f,
            ProjectileRadius = 10f,
            LifetimeSeconds = 5f,
            Damage = 15f,
            ShieldDrain = 750f,
            EnergyCost = 0f,
            InheritsShipVelocity = false,
        });
        var spawns = new List<MeteorShowerSpawnDefinition>
        {
            new("13", 16016f, 13824f, 15000f, 15000f, 18000, 36000, 1, 1, 0, 500, 500f, 0f, -1, 3, "Meteor Shower Detected!"),
        };

        var catalog = new MeteorShowerCatalog(shower, spawns, 7);

        spawns.Clear();
        spawns.Add(new MeteorShowerSpawnDefinition("99", 0f, 0f, 1f, 1f, 1, 1));

        Assert.Single(catalog.Spawns);
        var spawn = catalog.Spawns.Single(s => s.Id == "13");
        Assert.Equal(16016f, spawn.X);
        Assert.Equal(18000, spawn.AttemptTicks);
        Assert.Equal(3, spawn.MaxInLevel);
        Assert.Equal("Meteor Shower Detected!", spawn.Announcement);
        Assert.DoesNotContain(catalog.Spawns, s => s.Id == "99");
    }

    [Fact]
    public void JsonWithoutSpawnsIsRejected()
    {
        const string json = """
            {"seed":7,"shower":{"vehicleId":"402","fireRadius":20000,"fireIntervalTicks":21,"lifetimeTicks":300,"meteor":{"id":"1007","muzzleVelocity":600,"projectileRadius":10,"lifetimeSeconds":5,"damage":15,"shieldDrain":750,"energyCost":0,"inheritsShipVelocity":false}}}
            """;
        Assert.Throws<JsonException>(() => MeteorShowerCatalog.FromJson(json));
    }
}
