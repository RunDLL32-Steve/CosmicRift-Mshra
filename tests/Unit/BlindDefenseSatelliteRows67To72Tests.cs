using System.Collections;
using System.Text.Json;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class BlindDefenseSatelliteRows67To72Tests
{
    private static string ShippedJson() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "defenses", "defense_satellites.json"));

    private static DefenseSatelliteCatalog LoadShipped() => DefenseSatelliteCatalog.FromJson(ShippedJson());

    private static void AssertRow67To72Spawn(DefenseSatelliteSpawnDefinition s, string id, string name, int team, float x, float y)
    {
        Assert.Equal(id, s.Id);
        Assert.Equal(name, s.Name);
        Assert.Equal(team, s.Team);
        Assert.Equal(x, s.X);
        Assert.Equal(y, s.Y);
        Assert.Equal(100f, s.Width);
        Assert.Equal(100f, s.Height);
        Assert.Equal(36000, s.AttemptTicks);
        Assert.Equal(36000, s.SucceedTicks);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(0f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(1, s.MaxInArea);
        Assert.Equal(-1, s.MaxInLevel);
        Assert.Null(s.VehicleId);
        Assert.False(s.HostileToAll);
        Assert.Null(s.Announcement);
        Assert.Equal(0, s.RelativeId);
    }

    private static void AssertOriginalRow(OriginalDefenseSatelliteSpawn s, int row, int id, string name, int x, int y, int team)
    {
        Assert.Equal(row, s.Row);
        Assert.Equal(id, s.Id);
        Assert.Equal(name, s.Name);
        Assert.Equal(x, s.F(4));
        Assert.Equal(y, s.F(5));
        Assert.Equal(100, s.F(6));
        Assert.Equal(100, s.F(7));
        Assert.Equal(0, s.F(8));
        Assert.Equal(-3, s.F(9));
        Assert.Equal(1, s.F(10));
        Assert.Equal(6000, s.F(11));
        Assert.Equal(6000, s.F(12));
        Assert.Equal(1, s.F(13));
        Assert.Equal(0, s.F(14));
        Assert.Equal(500, s.F(15));
        Assert.Equal(0, s.F(16));
        Assert.Equal(99999, s.F(17));
        Assert.Equal(1, s.F(18));
        Assert.Equal(-1, s.F(19));
        Assert.Equal(-410, s.F(20));
        Assert.Equal(0, s.F(21));
        Assert.Equal(0, s.F(22));
        Assert.Equal(0, s.F(24));
        Assert.Equal(team, s.F(25));
        Assert.Equal(0, s.F(26));
        Assert.Equal(0, s.F(27));
    }

    private const string SatelliteJson =
        """{"vehicleId":"410","name":"GunSat","maximumHull":50,"radius":36,"trackingRadius":2500,"fireRadius":2500,"fireIntervalTicks":15,"clipSize":5,"reloadTicks":90,"repairIntervalTicks":30,"repairAmount":0.5,"hullToOperate":5,"obeyLos":true,"cannon":null}""";

    private static string SpawnJson(string id, string name, int team, float x, float y, int attemptTicks = 36000) =>
        $$"""{"id":"{{id}}","name":"{{name}}","team":{{team}},"x":{{x}},"y":{{y}},"width":100,"height":100,"attemptTicks":{{attemptTicks}},"succeedTicks":36000,"initialCount":1,"probability":1,"minPlayers":0,"maxPlayers":500,"minPlayerDistance":0,"maxPlayerDistance":0,"maxInArea":1,"maxInLevel":-1,"vehicleId":null,"hostileToAll":false,"announcement":null,"relativeId":0}""";

    private static string DocumentJson(params string[] spawns) =>
        $$"""{"seed":7,"satellite":{{SatelliteJson}},"spawns":[{{string.Join(",", spawns)}}]}""";

    [Fact]
    public void ShippedRow67_Id92ColdHarbourDefSatC_DerivedValues()
    {
        AssertRow67To72Spawn(LoadShipped().Spawns[2], "92", "ColdHarbourDefSatC", 0, 3872f, 2896f);
    }

    [Fact]
    public void ShippedRow68_Id93NorthernDefSatA_DerivedValues()
    {
        AssertRow67To72Spawn(LoadShipped().Spawns[3], "93", "NorthernDefSatA", 1, 24496f, 3360f);
    }

    [Fact]
    public void ShippedRow69_Id94NorthernDefSatB_DerivedValues()
    {
        AssertRow67To72Spawn(LoadShipped().Spawns[4], "94", "NorthernDefSatB", 1, 25920f, 5040f);
    }

    [Fact]
    public void ShippedRow70_Id95NorthernDefSatC_DerivedValues()
    {
        AssertRow67To72Spawn(LoadShipped().Spawns[5], "95", "NorthernDefSatC", 1, 28032f, 2496f);
    }

    [Fact]
    public void ShippedRow71_Id96CassandraDefSatA_DerivedValues()
    {
        AssertRow67To72Spawn(LoadShipped().Spawns[6], "96", "CassandraDefSatA", 2, 26384f, 18448f);
    }

    [Fact]
    public void ShippedRow72_Id97CassandraDefSatB_DerivedValues()
    {
        AssertRow67To72Spawn(LoadShipped().Spawns[7], "97", "CassandraDefSatB", 2, 27936f, 22848f);
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRow67_Id92ColdHarbourDefSatC_RawFields()
    {
        AssertOriginalRow(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns[2], 67, 92, "ColdHarbourDefSatC", 3920, 2944, 0);
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRow68_Id93NorthernDefSatA_RawFields()
    {
        AssertOriginalRow(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns[3], 68, 93, "NorthernDefSatA", 24544, 3408, 1);
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRow69_Id94NorthernDefSatB_RawFields()
    {
        AssertOriginalRow(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns[4], 69, 94, "NorthernDefSatB", 25968, 5088, 1);
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRow70_Id95NorthernDefSatC_RawFields()
    {
        AssertOriginalRow(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns[5], 70, 95, "NorthernDefSatC", 28080, 2544, 1);
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRow71_Id96CassandraDefSatA_RawFields()
    {
        AssertOriginalRow(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns[6], 71, 96, "CassandraDefSatA", 26432, 18496, 2);
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRow72_Id97CassandraDefSatB_RawFields()
    {
        AssertOriginalRow(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns[7], 72, 97, "CassandraDefSatB", 27984, 22896, 2);
    }

    [Fact]
    public void ShippedGunSatSpawns_AreIds90To101WithRows67To72AtIndexes2To7()
    {
        var catalog = LoadShipped();
        var gunSats = catalog.Spawns.Where(s => s.VehicleId is null).ToArray();
        Assert.Equal(12, gunSats.Length);
        Assert.Equal(new[] { "90", "91", "92", "93", "94", "95", "96", "97", "98", "99", "100", "101" }, gunSats.Select(s => s.Id));
        Assert.Equal(("91", "ColdHarbourDefSatB"), (catalog.Spawns[1].Id, catalog.Spawns[1].Name));
        Assert.Equal(("92", "ColdHarbourDefSatC"), (catalog.Spawns[2].Id, catalog.Spawns[2].Name));
        Assert.Equal(("97", "CassandraDefSatB"), (catalog.Spawns[7].Id, catalog.Spawns[7].Name));
        Assert.Equal(("98", "CassandraDefSatC"), (catalog.Spawns[8].Id, catalog.Spawns[8].Name));
    }

    [RequiresOriginalAssetsFact]
    public void OriginalSpawns_AreRows65To76WithRows67To72AtIndexes2To7()
    {
        var spawns = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns;
        Assert.Equal(12, spawns.Count);
        Assert.Equal(Enumerable.Range(65, 12), spawns.Select(s => s.Row));
        Assert.Equal(Enumerable.Range(90, 12), spawns.Select(s => s.Id));
        Assert.Equal((66, 91, "ColdHarbourDefSatB"), (spawns[1].Row, spawns[1].Id, spawns[1].Name));
        Assert.Equal((67, 92, "ColdHarbourDefSatC"), (spawns[2].Row, spawns[2].Id, spawns[2].Name));
        Assert.Equal((72, 97, "CassandraDefSatB"), (spawns[7].Row, spawns[7].Id, spawns[7].Name));
        Assert.Equal((73, 98, "CassandraDefSatC"), (spawns[8].Row, spawns[8].Id, spawns[8].Name));
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRows67To72_ExposeEveryRawFieldExceptEmptyF23()
    {
        var spawns = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns;
        var expectedIndexes = new[] { 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 24, 25, 26, 27 };
        foreach (var index in new[] { 2, 3, 4, 5, 6, 7 })
        {
            Assert.Equal(23, spawns[index].Raw.Count);
            Assert.Equal(expectedIndexes, spawns[index].Raw.Select(r => r.FieldIndex));
            Assert.Throws<InvalidOperationException>(() => spawns[index].F(23));
        }
    }

    [Fact]
    public void FromJson_DuplicateSpawnId92_ThrowsArgumentException()
    {
        var json = DocumentJson(
            SpawnJson("92", "ColdHarbourDefSatC", 0, 3872f, 2896f),
            SpawnJson("92", "NorthernDefSatA", 1, 24496f, 3360f));
        Assert.Throws<ArgumentException>(() => DefenseSatelliteCatalog.FromJson(json));
    }

    [Fact]
    public void FromJson_MixedValid92AndAttemptTicksZero93_ThrowsArgumentException()
    {
        var json = DocumentJson(
            SpawnJson("92", "ColdHarbourDefSatC", 0, 3872f, 2896f),
            SpawnJson("93", "NorthernDefSatA", 1, 24496f, 3360f, attemptTicks: 0));
        Assert.Throws<ArgumentException>(() => DefenseSatelliteCatalog.FromJson(json));
    }

    [Fact]
    public void CatalogConstructor_CallerMutatingSourceList_DoesNotChangeSpawns()
    {
        var satellite = new DefenseSatelliteDefinition("410", "GunSat", 50f, 36f, 2500f, 2500f, 15, 5, 90, 30, 0.5f, 5f, true, null);
        var sourceList = new List<DefenseSatelliteSpawnDefinition>
        {
            new("92", "ColdHarbourDefSatC", 0, 3872f, 2896f, 100f, 100f, 36000, 36000, 1, 1, 0, 500, 0f, 0f, 1, -1, null, false, null, 0),
        };
        var catalog = new DefenseSatelliteCatalog(satellite, sourceList, 7UL);
        sourceList.Clear();
        sourceList.Add(new DefenseSatelliteSpawnDefinition("99", "YankeeDefStatA", 3, 0f, 0f, 100f, 100f, 36000, 36000, 1, 1, 0, 500, 0f, 0f, 1, -1, null, false, null, 0));
        Assert.Single(catalog.Spawns);
        var spawn = catalog.Spawns[0];
        Assert.Equal(("92", "ColdHarbourDefSatC", 0, 3872f, 2896f, 36000, 36000, 1, -1),
            (spawn.Id, spawn.Name, spawn.Team, spawn.X, spawn.Y, spawn.AttemptTicks, spawn.SucceedTicks, spawn.MaxInArea, spawn.MaxInLevel));
        Assert.Null(spawn.VehicleId);
        Assert.Throws<NotSupportedException>(() => ((IList)catalog.Spawns).Add(spawn));
    }

    [Fact]
    public void ShippedJson_LoadedTwice_SecondLoadMatchesAndFirstIsUnchanged()
    {
        var first = LoadShipped();
        var second = LoadShipped();
        Assert.Equal(first.Spawns.ToArray()[2..8], second.Spawns.ToArray()[2..8]);
        Assert.Equal(("92", 3872f, 2896f), (first.Spawns[2].Id, first.Spawns[2].X, first.Spawns[2].Y));
        Assert.Equal(("97", 27936f, 22848f), (first.Spawns[7].Id, first.Spawns[7].X, first.Spawns[7].Y));
    }

    [Fact]
    public void Load_NonexistentAssetsRoot_ThrowsAssetIntegrityException()
    {
        Assert.Throws<AssetIntegrityException>(() => OriginalDefenseSatellites.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));
    }

    [Fact]
    public void FromJson_MissingSatellite_ThrowsJsonException()
    {
        Assert.Throws<JsonException>(() => DefenseSatelliteCatalog.FromJson("{ \"spawns\": [] }"));
    }
}
