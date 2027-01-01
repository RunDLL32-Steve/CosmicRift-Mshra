using System.Text.Json;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class Blind213By7071858d
{
    private static string ShippedJson(params string[] parts) =>
        File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static DefenseSatelliteCatalog LoadShippedSatellites() =>
        DefenseSatelliteCatalog.FromJson(ShippedJson("defenses", "defense_satellites.json"));

    private static MineralFieldCatalog LoadShippedMinerals() =>
        MineralFieldCatalog.FromJson(ShippedJson("minerals", "mineral_spawns.json"));

    private static void AssertDefenseRaw(OriginalDefenseSatelliteSpawn row, int expectedRow, int expectedId, string expectedName,
        int f4, int f5, int team)
    {
        Assert.Equal(expectedRow, row.Row);
        Assert.Equal(expectedId, row.Id);
        Assert.Equal(expectedName, row.Name);
        Assert.Equal(f4, row.F(4));
        Assert.Equal(f5, row.F(5));
        Assert.Equal(100, row.F(6));
        Assert.Equal(100, row.F(7));
        Assert.Equal(0, row.F(8));
        Assert.Equal(-3, row.F(9));
        Assert.Equal(1, row.F(10));
        Assert.Equal(6000, row.F(11));
        Assert.Equal(6000, row.F(12));
        Assert.Equal(1, row.F(13));
        Assert.Equal(0, row.F(14));
        Assert.Equal(500, row.F(15));
        Assert.Equal(0, row.F(16));
        Assert.Equal(99999, row.F(17));
        Assert.Equal(1, row.F(18));
        Assert.Equal(-1, row.F(19));
        Assert.Equal(-410, row.F(20));
        Assert.Equal(0, row.F(21));
        Assert.Equal(0, row.F(22));
        Assert.Equal(0, row.F(24));
        Assert.Equal(team, row.F(25));
        Assert.Equal(0, row.F(26));
        Assert.Equal(0, row.F(27));
    }

    private static void AssertMineralRaw(OriginalMineralSpawn row, int expectedRow, int expectedId, string expectedName, int f4, int f5)
    {
        Assert.Equal(expectedRow, row.Row);
        Assert.Equal(expectedId, row.Id);
        Assert.Equal(expectedName, row.Name);
        Assert.Equal(2019, row.Item.Id);
        Assert.Equal("Iron Ore", row.Item.Name);
        Assert.Equal(f4, row.F(4));
        Assert.Equal(f5, row.F(5));
        Assert.Equal(500, row.F(6));
        Assert.Equal(2000, row.F(7));
        Assert.Equal(0, row.F(8));
        Assert.Equal(-3, row.F(9));
        Assert.Equal(1, row.F(10));
        Assert.Equal(3000, row.F(11));
        Assert.Equal(6000, row.F(12));
        Assert.Equal(1, row.F(13));
        Assert.Equal(0, row.F(14));
        Assert.Equal(500, row.F(15));
        Assert.Equal(0, row.F(16));
        Assert.Equal(99999, row.F(17));
        Assert.Equal(1, row.F(18));
        Assert.Equal(100, row.F(19));
        Assert.Equal(2019, row.F(20));
        Assert.Equal(1, row.F(21));
        Assert.Equal(0, row.F(22));
        Assert.Equal(0, row.F(24));
        Assert.Equal(0, row.F(25));
        Assert.Equal(350, row.F(26));
        Assert.Equal(15, row.F(27));
    }

    private static void AssertShippedDefense(DefenseSatelliteSpawnDefinition spawn, string expectedId, string expectedName,
        int expectedTeam, float expectedX, float expectedY)
    {
        Assert.Equal(expectedId, spawn.Id);
        Assert.Equal(expectedName, spawn.Name);
        Assert.Equal(expectedTeam, spawn.Team);
        Assert.Equal(expectedX, spawn.X);
        Assert.Equal(expectedY, spawn.Y);
        Assert.Equal(100f, spawn.Width);
        Assert.Equal(100f, spawn.Height);
        Assert.Equal(36000, spawn.AttemptTicks);
        Assert.Equal(36000, spawn.SucceedTicks);
        Assert.Equal(1, spawn.InitialCount);
        Assert.Equal(1, spawn.Probability);
        Assert.Equal(0, spawn.MinPlayers);
        Assert.Equal(500, spawn.MaxPlayers);
        Assert.Equal(0f, spawn.MinPlayerDistance);
        Assert.Equal(0f, spawn.MaxPlayerDistance);
        Assert.Equal(1, spawn.MaxInArea);
        Assert.Equal(-1, spawn.MaxInLevel);
        Assert.Null(spawn.VehicleId);
    }

    private static void AssertShippedMineral(MineralSpawnDefinition spawn, string expectedId, float expectedX, float expectedY)
    {
        Assert.Equal(expectedId, spawn.Id);
        Assert.Equal("2019", spawn.ItemId);
        Assert.Equal(1, spawn.Quantity);
        Assert.Equal(expectedX, spawn.X);
        Assert.Equal(expectedY, spawn.Y);
        Assert.Equal(500f, spawn.Width);
        Assert.Equal(2000f, spawn.Height);
        Assert.Equal(18000, spawn.AttemptTicks);
        Assert.Equal(36000, spawn.SucceedTicks);
        Assert.Equal(80f, spawn.PileRadius);
        Assert.Equal(1, spawn.InitialCount);
        Assert.Equal(1, spawn.MaxInArea);
        Assert.Equal(100, spawn.MaxInLevel);
        Assert.Equal(350f, spawn.ClumpRadius);
        Assert.Equal(15, spawn.ClumpQuantity);
        Assert.Equal(0, spawn.MinPlayers);
        Assert.Equal(500, spawn.MaxPlayers);
        Assert.Equal(0f, spawn.MinPlayerDistance);
        Assert.Equal(0f, spawn.MaxPlayerDistance);
        Assert.Equal(43200L, spawn.ExpireTicks);
        Assert.Equal(1, spawn.Probability);
        Assert.Equal(0, spawn.RelativeId);
    }

    private static DefenseSatelliteDefinition SatelliteFixture() =>
        new("410", "GunSat", 50f, 36f, 2500f, 2500f, 15, 5, 90, 30, 0.5f, 5f, true, null);

    private static DefenseSatelliteSpawnDefinition DefenseSpawn(string id, int team, float x, float y) =>
        new(id, "FixtureSat", team, x, y, 100f, 100f, 36000, 36000, InitialCount: 1, Probability: 1, MinPlayers: 0,
            MaxPlayers: 500, MinPlayerDistance: 0f, MaxPlayerDistance: 0f, MaxInArea: 1, MaxInLevel: -1);

    private static MineralSpawnDefinition MineralSpawn(string id, float x, float y, int maxInArea = 1, int maxInLevel = 100) =>
        new(id, "2019", 1, x, y, 500f, 2000f, 18000, 36000, 80f, InitialCount: 1, MaxInArea: maxInArea,
            MaxInLevel: maxInLevel, ClumpRadius: 350f, ClumpQuantity: 15, MinPlayers: 0, MaxPlayers: 500,
            MinPlayerDistance: 0f, MaxPlayerDistance: 0f, ExpireTicks: 43200, Probability: 1, RelativeId: 0);

    [RequiresOriginalAssetsFact]
    public void RawCassandraDefSatC_Row73_Id98() =>
        AssertDefenseRaw(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 73),
            73, 98, "CassandraDefSatC", 22640, 22896, 2);

    [RequiresOriginalAssetsFact]
    public void RawYankeeDefStatA_Row74_Id99() =>
        AssertDefenseRaw(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 74),
            74, 99, "YankeeDefStatA", 8960, 27600, 3);

    [RequiresOriginalAssetsFact]
    public void RawYankeeDefStatB_Row75_Id100() =>
        AssertDefenseRaw(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 75),
            75, 100, "YankeeDefStatB", 4624, 27600, 3);

    [RequiresOriginalAssetsFact]
    public void RawYankeeDefStatC_Row76_Id101() =>
        AssertDefenseRaw(OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 76),
            76, 101, "YankeeDefStatC", 6944, 24240, 3);

    [RequiresOriginalAssetsFact]
    public void RawGlobalIronSpawnA_Row77_Id14()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        AssertMineralRaw(OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Single(r => r.Row == 77),
            77, 14, "Global Iron SpawnA", 30816, 16992);
    }

    [RequiresOriginalAssetsFact]
    public void RawGlobalIronSpawnB_Row78_Id15()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        AssertMineralRaw(OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Single(r => r.Row == 78),
            78, 15, "Global Iron SpawnB", 8976, 14992);
    }

    [Fact]
    public void ShippedCassandraDefSatC_Id98() =>
        AssertShippedDefense(LoadShippedSatellites().Spawns.Single(s => s.Id == "98"), "98", "CassandraDefSatC", 2, 22592f, 22848f);

    [Fact]
    public void ShippedYankeeDefStatA_Id99() =>
        AssertShippedDefense(LoadShippedSatellites().Spawns.Single(s => s.Id == "99"), "99", "YankeeDefStatA", 3, 8912f, 27552f);

    [Fact]
    public void ShippedYankeeDefStatB_Id100() =>
        AssertShippedDefense(LoadShippedSatellites().Spawns.Single(s => s.Id == "100"), "100", "YankeeDefStatB", 3, 4576f, 27552f);

    [Fact]
    public void ShippedYankeeDefStatC_Id101() =>
        AssertShippedDefense(LoadShippedSatellites().Spawns.Single(s => s.Id == "101"), "101", "YankeeDefStatC", 3, 6896f, 24192f);

    [Fact]
    public void ShippedGlobalIronSpawnA_Id14() =>
        AssertShippedMineral(LoadShippedMinerals().Spawns.Single(s => s.Id == "14"), "14", 30768f, 16944f);

    [Fact]
    public void ShippedGlobalIronSpawnB_Id15() =>
        AssertShippedMineral(LoadShippedMinerals().Spawns.Single(s => s.Id == "15"), "15", 8928f, 14944f);

    [RequiresOriginalAssetsFact]
    public void RawRows_ExcludeEmptyF23()
    {
        var expectedIndexes = new[] { 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 24, 25, 26, 27 };
        var defense = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 73);
        Assert.Equal(23, defense.Raw.Count);
        Assert.Equal(expectedIndexes, defense.Raw.Select(r => r.FieldIndex));
        Assert.Throws<InvalidOperationException>(() => defense.F(23));
        Assert.Equal((22640, 22896), (defense.F(4), defense.F(5)));

        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var mineral = OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Single(r => r.Row == 77);
        Assert.Equal(23, mineral.Raw.Count);
        Assert.Equal(expectedIndexes, mineral.Raw.Select(r => r.FieldIndex));
        Assert.Throws<InvalidOperationException>(() => mineral.F(23));
        Assert.Equal((30816, 16992), (mineral.F(4), mineral.F(5)));
    }

    [Fact]
    public void DefenseCatalog_RejectsDuplicateSpawnId()
    {
        var spawns = new List<DefenseSatelliteSpawnDefinition>
        {
            DefenseSpawn("98", 2, 22592f, 22848f),
            DefenseSpawn("98", 2, 22592f, 22848f),
        };
        var ex = Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(), spawns, 7));
        Assert.Equal("spawns", ex.ParamName);
        Assert.Equal(2, spawns.Count);
    }

    [Fact]
    public void DefenseCatalog_CopiesCallerSpawnList()
    {
        var spawns = new List<DefenseSatelliteSpawnDefinition> { DefenseSpawn("98", 2, 22592f, 22848f) };
        var catalog = new DefenseSatelliteCatalog(SatelliteFixture(), spawns, 7);
        spawns[0] = DefenseSpawn("99", 3, 8912f, 27552f);
        spawns.Add(DefenseSpawn("100", 3, 4576f, 27552f));
        Assert.Single(catalog.Spawns);
        Assert.Equal(("98", 22592f, 22848f, 2), (catalog.Spawns[0].Id, catalog.Spawns[0].X, catalog.Spawns[0].Y, catalog.Spawns[0].Team));
    }

    [Fact]
    public void MineralCatalog_RejectsDuplicateSpawnId()
    {
        var spawns = new List<MineralSpawnDefinition>
        {
            MineralSpawn("14", 30768f, 16944f),
            MineralSpawn("14", 30768f, 16944f),
        };
        var ex = Assert.Throws<ArgumentException>(() => new MineralFieldCatalog(spawns, 7));
        Assert.Equal("spawns", ex.ParamName);
        Assert.Equal(2, spawns.Count);
    }

    [Fact]
    public void MineralCatalog_CopiesCallerSpawnList()
    {
        var spawns = new List<MineralSpawnDefinition> { MineralSpawn("14", 30768f, 16944f) };
        var catalog = new MineralFieldCatalog(spawns, 7);
        spawns[0] = MineralSpawn("15", 8928f, 14944f);
        spawns.Add(MineralSpawn("99", 0f, 0f));
        Assert.Single(catalog.Spawns);
        Assert.Equal(("14", 30768f, 16944f, 1, 100),
            (catalog.Spawns[0].Id, catalog.Spawns[0].X, catalog.Spawns[0].Y, catalog.Spawns[0].MaxInArea, catalog.Spawns[0].MaxInLevel));
    }

    [Fact]
    public void MineralCatalog_AcceptsLimitedAndUnlimitedLimitsTogether()
    {
        var catalog = new MineralFieldCatalog(new List<MineralSpawnDefinition>
        {
            MineralSpawn("14", 30768f, 16944f, maxInArea: 1, maxInLevel: 100),
            MineralSpawn("unlimited-fixture", 0f, 0f, maxInArea: -1, maxInLevel: -1),
        }, 7);
        Assert.Equal(new[] { "14", "unlimited-fixture" }, catalog.Spawns.Select(s => s.Id));
        Assert.Equal((1, 100), (catalog.Spawns[0].MaxInArea, catalog.Spawns[0].MaxInLevel));
        Assert.Equal((30768f, 16944f, 500f, 2000f), (catalog.Spawns[0].X, catalog.Spawns[0].Y, catalog.Spawns[0].Width, catalog.Spawns[0].Height));
        Assert.Equal((-1, -1), (catalog.Spawns[1].MaxInArea, catalog.Spawns[1].MaxInLevel));
        Assert.Equal((0f, 0f, 350f, 15), (catalog.Spawns[1].X, catalog.Spawns[1].Y, catalog.Spawns[1].ClumpRadius, catalog.Spawns[1].ClumpQuantity));
    }

    [Fact]
    public void MineralCatalog_RejectsLimitBelowMinusOne()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new MineralFieldCatalog(new List<MineralSpawnDefinition> { MineralSpawn("14", 30768f, 16944f, maxInArea: -2, maxInLevel: 100) }, 7));
        Assert.Equal("spawns", ex.ParamName);
    }

    [Fact]
    public void DefenseCatalogFromJson_RejectsNullDocument()
    {
        var ex = Assert.Throws<JsonException>(() => DefenseSatelliteCatalog.FromJson("null"));
        Assert.Equal("Empty defense satellite definition.", ex.Message);
    }

    [Fact]
    public void MineralCatalogFromJson_RejectsMissingSpawns()
    {
        var ex = Assert.Throws<JsonException>(() => MineralFieldCatalog.FromJson("{}"));
        Assert.Equal("Missing spawns.", ex.Message);
    }

    [Fact]
    public void NeighbouringRows_StayDistinctFromPinnedRows()
    {
        var defense = LoadShippedSatellites().Spawns.Single(s => s.Id == "97");
        Assert.Equal(("97", "CassandraDefSatB", 2, 27936f, 22848f), (defense.Id, defense.Name, defense.Team, defense.X, defense.Y));
        Assert.NotEqual(22592f, defense.X);

        var mineral = LoadShippedMinerals().Spawns.Single(s => s.Id == "17");
        Assert.Equal(("17", 10944f, 29984f, 2000f, 500f), (mineral.Id, mineral.X, mineral.Y, mineral.Width, mineral.Height));
        Assert.NotEqual(30768f, mineral.X);
    }

    [Fact]
    public void ForWorld_ReseedsWithoutMutatingOriginalCatalogs()
    {
        var defense = LoadShippedSatellites();
        var minerals = LoadShippedMinerals();
        Assert.Equal(5932471355978437441UL, defense.Seed);
        Assert.Equal(5932471394700772690UL, minerals.Seed);
        var defenseCount = defense.Spawns.Count;
        var mineralCount = minerals.Spawns.Count;

        var reseededDefense = defense.ForWorld(7);
        var reseededMinerals = minerals.ForWorld(7);

        Assert.Equal(defense.Seed ^ 7, reseededDefense.Seed);
        Assert.Equal(minerals.Seed ^ 7, reseededMinerals.Seed);
        Assert.Equal(defenseCount, reseededDefense.Spawns.Count);
        Assert.Equal(mineralCount, reseededMinerals.Spawns.Count);
        Assert.Equal(22592f, reseededDefense.Spawns.Single(s => s.Id == "98").X);
        Assert.Equal(30768f, reseededMinerals.Spawns.Single(s => s.Id == "14").X);
        Assert.Equal(5932471355978437441UL, defense.Seed);
        Assert.Equal(5932471394700772690UL, minerals.Seed);
    }
}
