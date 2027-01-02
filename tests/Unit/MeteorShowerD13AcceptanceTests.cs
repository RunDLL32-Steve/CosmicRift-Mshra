using System.Text.Json;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F343 (card 404): derived-spawn acceptance for MeteorShowerD (id "13", LIO row 57) through the shipped
/// <c>data/hazards/meteor_showers.json</c> catalog, mirroring the id "80"/"83" assertions in
/// <see cref="MeteorShowerTests"/>. The raw row 57 pin itself is already covered by card 209
/// (<see cref="MeteorShowerRow57Tests"/>); RT-F343 stays unchecked pending RT-F061 acceptance.
/// </summary>
public sealed class MeteorShowerD13AcceptanceTests
{
    private static MeteorShowerCatalog LoadShipped() =>
        MeteorShowerCatalog.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "hazards", "meteor_showers.json")));

    private static MeteorShowerSpawnDefinition Id13() => LoadShipped().Spawns.Single(s => s.Id == "13");

    [Fact]
    public void ShippedId13_FullDerivedTuple()
    {
        var spawn = Id13();

        Assert.Equal((16016f, 13824f, 15000f, 15000f, 18000, 36000),
            (spawn.X, spawn.Y, spawn.Width, spawn.Height, spawn.AttemptTicks, spawn.SucceedTicks));
        Assert.Equal((1, 1, 0, 500, 500f, 0f, -1, 3, "Meteor Shower Detected!"),
            (spawn.InitialCount, spawn.Probability, spawn.MinPlayers, spawn.MaxPlayers,
                spawn.MinPlayerDistance, spawn.MaxPlayerDistance, spawn.MaxInArea, spawn.MaxInLevel, spawn.Announcement));
    }

    [Fact]
    public void ShippedJsonSourceForId13_PinsRawRow57Fields()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "hazards", "meteor_showers.json")));
        var source = document.RootElement.GetProperty("spawns").EnumerateArray()
            .Single(s => s.GetProperty("id").GetString() == "13").GetProperty("source");
        var raw = source.GetProperty("raw");

        Assert.Equal((57, "MeteorShowerD"), (source.GetProperty("lioRow").GetInt32(), source.GetProperty("name").GetString()));
        Assert.Equal((16064, 13872, 15000, 15000), (raw.GetProperty("f4").GetInt32(), raw.GetProperty("f5").GetInt32(),
            raw.GetProperty("f6").GetInt32(), raw.GetProperty("f7").GetInt32()));
        Assert.Equal((1, 3000, 6000, 1, 0, 500, 500, 99999, -1, 3, -402),
            (raw.GetProperty("f10").GetInt32(), raw.GetProperty("f11").GetInt32(), raw.GetProperty("f12").GetInt32(),
                raw.GetProperty("f13").GetInt32(), raw.GetProperty("f14").GetInt32(), raw.GetProperty("f15").GetInt32(),
                raw.GetProperty("f16").GetInt32(), raw.GetProperty("f17").GetInt32(), raw.GetProperty("f18").GetInt32(),
                raw.GetProperty("f19").GetInt32(), raw.GetProperty("f20").GetInt32()));
    }

    [Fact]
    public void ShippedCatalog_ExactlyFourSpawnsWithUniqueId13()
    {
        var catalog = LoadShipped();

        Assert.Equal(4, catalog.Spawns.Count);
        Assert.Equal(4, catalog.Spawns.Select(s => s.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.Single(catalog.Spawns, s => s.Id == "13");
        Assert.Equal("13", Id13().Id);
    }

    [Fact]
    public void ReloadingShippedCatalog_GivesSameId13Tuple()
    {
        var first = Id13();
        var second = Id13();

        Assert.Equal(first, second);
        Assert.Equal((16016f, 13824f, 18000, 36000), (second.X, second.Y, second.AttemptTicks, second.SucceedTicks));
        // Lookup order does not matter: the last spawn is still the unique id "13" on a fresh load.
        Assert.Equal("13", LoadShipped().Spawns.Last(s => s.Id == "13").Id);
    }

    [Fact]
    public void ShippedSpawns_AreReadOnly()
    {
        var catalog = LoadShipped();

        Assert.Throws<NotSupportedException>(() => ((System.Collections.IList)catalog.Spawns).Add(null!));
        Assert.Equal(4, LoadShipped().Spawns.Count);
    }

    private static string SpawnJson(string id, int attemptTicks = 18000, int succeedTicks = 36000, int maxInArea = -1, int maxInLevel = 3,
        string announcement = "\"Meteor Shower Detected!\"") =>
        "{\"id\":" + id + ",\"x\":16016,\"y\":13824,\"width\":15000,\"height\":15000,\"attemptTicks\":" + attemptTicks
        + ",\"succeedTicks\":" + succeedTicks + ",\"initialCount\":1,\"probability\":1,\"minPlayers\":0,\"maxPlayers\":500"
        + ",\"minPlayerDistance\":500,\"maxPlayerDistance\":0,\"maxInArea\":" + maxInArea + ",\"maxInLevel\":" + maxInLevel
        + ",\"announcement\":" + announcement + "}";

    private static string CatalogJson(params string[] spawns) =>
        "{\"seed\":1,\"shower\":{\"vehicleId\":\"402\",\"fireRadius\":20000,\"fireIntervalTicks\":21,\"lifetimeTicks\":300,"
        + "\"meteor\":{\"id\":\"1007\",\"muzzleVelocity\":425,\"projectileRadius\":42,\"damage\":15,\"shieldDrain\":750,\"lifetimeSeconds\":20,\"inheritsShipVelocity\":false}},"
        + "\"spawns\":[" + string.Join(",", spawns) + "]}";

    [Fact]
    public void MixedValidSpawns_KeepDistinctIdsAndOrder()
    {
        var catalog = MeteorShowerCatalog.FromJson(CatalogJson(
            SpawnJson("\"13\""), SpawnJson("\"80\"", attemptTicks: 36000, succeedTicks: 72000)));

        Assert.Equal(new[] { "13", "80" }, catalog.Spawns.Select(s => s.Id));
        Assert.Equal((18000, 36000), (catalog.Spawns[0].AttemptTicks, catalog.Spawns[0].SucceedTicks));
        Assert.Equal((36000, 72000), (catalog.Spawns[1].AttemptTicks, catalog.Spawns[1].SucceedTicks));
    }

    [Fact]
    public void IdsContainingSeparators_AreDistinctFromTheirParts()
    {
        var catalog = MeteorShowerCatalog.FromJson(CatalogJson(SpawnJson("\"a-1\""), SpawnJson("\"a\""), SpawnJson("\"1\"")));

        Assert.Equal(new[] { "a-1", "a", "1" }, catalog.Spawns.Select(s => s.Id));
    }

    [Fact]
    public void DuplicateId13_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            MeteorShowerCatalog.FromJson(CatalogJson(SpawnJson("\"13\""), SpawnJson("\"13\""))));
    }

    [Fact]
    public void InvalidSpawnValues_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => MeteorShowerCatalog.FromJson(CatalogJson(SpawnJson("\"13\"", attemptTicks: 0))));
        Assert.Throws<ArgumentException>(() => MeteorShowerCatalog.FromJson(CatalogJson(SpawnJson("\"13\"", succeedTicks: 0))));
        Assert.Throws<ArgumentException>(() => MeteorShowerCatalog.FromJson(CatalogJson(SpawnJson("\"13\"", maxInArea: -2))));
        Assert.Throws<ArgumentException>(() => MeteorShowerCatalog.FromJson(CatalogJson(SpawnJson("\"13\"", maxInLevel: -2))));
        Assert.Throws<ArgumentException>(() => MeteorShowerCatalog.FromJson(CatalogJson(SpawnJson("\"  \""))));
    }

    [Fact]
    public void BoundaryUnlimitedLimits_AreAccepted()
    {
        var catalog = MeteorShowerCatalog.FromJson(CatalogJson(
            SpawnJson("\"13\"", attemptTicks: 1, succeedTicks: 1, maxInArea: -1, maxInLevel: -1)));

        Assert.Equal((1, 1, -1, -1),
            (catalog.Spawns[0].AttemptTicks, catalog.Spawns[0].SucceedTicks, catalog.Spawns[0].MaxInArea, catalog.Spawns[0].MaxInLevel));
    }

    [Fact]
    public void MissingOrEmptyDocument_IsRejected()
    {
        Assert.Throws<JsonException>(() => MeteorShowerCatalog.FromJson(string.Empty));
        Assert.Throws<JsonException>(() => MeteorShowerCatalog.FromJson("""{"seed":1}"""));
        Assert.Throws<JsonException>(() => MeteorShowerCatalog.FromJson(
            """{"seed":1,"shower":{"vehicleId":"402","fireRadius":20000,"fireIntervalTicks":21,"lifetimeTicks":300,"meteor":{"id":"1007"}}}"""));
    }

    [Fact]
    public void Announcement_IsKeptExactlyAsWritten()
    {
        var catalog = MeteorShowerCatalog.FromJson(CatalogJson(SpawnJson("\"13\"", announcement: "\"  Meteor Shower Detected!  \"")));

        Assert.Equal("  Meteor Shower Detected!  ", catalog.Spawns[0].Announcement);
    }
}
