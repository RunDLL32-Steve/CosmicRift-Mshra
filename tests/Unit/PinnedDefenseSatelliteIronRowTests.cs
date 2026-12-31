using System.Text.Json;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class PinnedDefenseSatelliteIronRowTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static DefenseSatelliteCatalog LoadDefenseCatalog() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    private static MineralFieldCatalog LoadMineralCatalog() => MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));

    private static readonly int[] RawIndexes = [.. Enumerable.Range(4, 19), 24, 25, 26, 27];

    private static void AssertRawSatellite(OriginalDefenseSatelliteSpawn row, int rowNumber, int id, string name, int[] expected)
    {
        Assert.Equal(rowNumber, row.Row);
        Assert.Equal(id, row.Id);
        Assert.Equal(name, row.Name);
        Assert.Equal(RawIndexes.Length, expected.Length);
        Assert.Equal(RawIndexes, row.Raw.Select(r => r.FieldIndex).ToArray());
        for (var i = 0; i < RawIndexes.Length; i++)
            Assert.Equal(expected[i], row.F(RawIndexes[i]));
    }

    private static void AssertRawMineral(OriginalMineralSpawn row, int rowNumber, int id, string name, int[] expected)
    {
        Assert.Equal(rowNumber, row.Row);
        Assert.Equal(id, row.Id);
        Assert.Equal(name, row.Name);
        Assert.Equal(RawIndexes.Length, expected.Length);
        Assert.Equal(RawIndexes, row.Raw.Select(r => r.FieldIndex).ToArray());
        for (var i = 0; i < RawIndexes.Length; i++)
            Assert.Equal(expected[i], row.F(RawIndexes[i]));
    }

    private static void AssertShippedDefense(DefenseSatelliteSpawnDefinition s, string id, string name, int team, float x, float y)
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
    }

    private static void AssertShippedMineral(MineralSpawnDefinition s, string id, float x, float y, float width, float height)
    {
        Assert.Equal(id, s.Id);
        Assert.Equal("2019", s.ItemId);
        Assert.Equal(1, s.Quantity);
        Assert.Equal(x, s.X);
        Assert.Equal(y, s.Y);
        Assert.Equal(width, s.Width);
        Assert.Equal(height, s.Height);
        Assert.Equal(18000, s.AttemptTicks);
        Assert.Equal(36000, s.SucceedTicks);
        Assert.Equal(80f, s.PileRadius);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(1, s.MaxInArea);
        Assert.Equal(100, s.MaxInLevel);
        Assert.Equal(350f, s.ClumpRadius);
        Assert.Equal(15, s.ClumpQuantity);
        Assert.Equal(0, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(0f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(43200L, s.ExpireTicks);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.RelativeId);
    }

    private static DefenseSatelliteDefinition SatelliteFixture() => new(
        "410", "GunSat", 50f, 36f, 2500f, 2500f, 15, 5, 90, 30, 0.5f, 5f, true, null);

    private static DefenseSatelliteSpawnDefinition DefenseSpawn(string id, string name, int team, float x, float y) => new(
        id, name, team, x, y, 100f, 100f, 36000, 36000,
        InitialCount: 1, Probability: 1, MinPlayers: 0, MaxPlayers: 500,
        MinPlayerDistance: 0f, MaxPlayerDistance: 0f, MaxInArea: 1, MaxInLevel: -1, VehicleId: null);

    private static MineralSpawnDefinition MineralSpawn(string id, float x, float y) => new(
        id, "2019", 1, x, y, 500f, 2000f, 18000, 36000, 80f,
        InitialCount: 1, MaxInArea: 1, MaxInLevel: 100, ClumpRadius: 350f, ClumpQuantity: 15,
        MinPlayers: 0, MaxPlayers: 500, MinPlayerDistance: 0f, MaxPlayerDistance: 0f,
        ExpireTicks: 43200, Probability: 1, RelativeId: 0);

    [RequiresOriginalAssetsFact]
    public void RawCassandraDefSatC_Row73_Id98()
    {
        var row = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 73);
        AssertRawSatellite(row, 73, 98, "CassandraDefSatC",
            [22640, 22896, 100, 100, 0, -3, 1, 6000, 6000, 1, 0, 500, 0, 99999, 1, -1, -410, 0, 0, 0, 2, 0, 0]);
    }

    [RequiresOriginalAssetsFact]
    public void RawYankeeDefStatA_Row74_Id99()
    {
        var row = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 74);
        AssertRawSatellite(row, 74, 99, "YankeeDefStatA",
            [8960, 27600, 100, 100, 0, -3, 1, 6000, 6000, 1, 0, 500, 0, 99999, 1, -1, -410, 0, 0, 0, 3, 0, 0]);
    }

    [RequiresOriginalAssetsFact]
    public void RawYankeeDefStatB_Row75_Id100()
    {
        var row = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 75);
        AssertRawSatellite(row, 75, 100, "YankeeDefStatB",
            [4624, 27600, 100, 100, 0, -3, 1, 6000, 6000, 1, 0, 500, 0, 99999, 1, -1, -410, 0, 0, 0, 3, 0, 0]);
    }

    [RequiresOriginalAssetsFact]
    public void RawYankeeDefStatC_Row76_Id101()
    {
        var row = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 76);
        AssertRawSatellite(row, 76, 101, "YankeeDefStatC",
            [6944, 24240, 100, 100, 0, -3, 1, 6000, 6000, 1, 0, 500, 0, 99999, 1, -1, -410, 0, 0, 0, 3, 0, 0]);
    }

    [RequiresOriginalAssetsFact]
    public void RawGlobalIronSpawnA_Row77_Id14()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var row = OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Single(r => r.Row == 77);
        Assert.Equal(2019, row.Item.Id);
        Assert.Equal("Iron Ore", row.Item.Name);
        AssertRawMineral(row, 77, 14, "Global Iron SpawnA",
            [30816, 16992, 500, 2000, 0, -3, 1, 3000, 6000, 1, 0, 500, 0, 99999, 1, 100, 2019, 1, 0, 0, 0, 350, 15]);
    }

    [RequiresOriginalAssetsFact]
    public void RawGlobalIronSpawnB_Row78_Id15()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var row = OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Single(r => r.Row == 78);
        Assert.Equal(2019, row.Item.Id);
        Assert.Equal("Iron Ore", row.Item.Name);
        AssertRawMineral(row, 78, 15, "Global Iron SpawnB",
            [8976, 14992, 500, 2000, 0, -3, 1, 3000, 6000, 1, 0, 500, 0, 99999, 1, 100, 2019, 1, 0, 0, 0, 350, 15]);
    }

    [Fact]
    public void ShippedCassandraDefSatC_Id98() =>
        AssertShippedDefense(LoadDefenseCatalog().Spawns.Single(s => s.Id == "98"), "98", "CassandraDefSatC", 2, 22592f, 22848f);

    [Fact]
    public void ShippedYankeeDefStatA_Id99() =>
        AssertShippedDefense(LoadDefenseCatalog().Spawns.Single(s => s.Id == "99"), "99", "YankeeDefStatA", 3, 8912f, 27552f);

    [Fact]
    public void ShippedYankeeDefStatB_Id100() =>
        AssertShippedDefense(LoadDefenseCatalog().Spawns.Single(s => s.Id == "100"), "100", "YankeeDefStatB", 3, 4576f, 27552f);

    [Fact]
    public void ShippedYankeeDefStatC_Id101() =>
        AssertShippedDefense(LoadDefenseCatalog().Spawns.Single(s => s.Id == "101"), "101", "YankeeDefStatC", 3, 6896f, 24192f);

    [Fact]
    public void ShippedGlobalIronSpawnA_Id14() =>
        AssertShippedMineral(LoadMineralCatalog().Spawns.Single(s => s.Id == "14"), "14", 30768f, 16944f, 500f, 2000f);

    [Fact]
    public void ShippedGlobalIronSpawnB_Id15() =>
        AssertShippedMineral(LoadMineralCatalog().Spawns.Single(s => s.Id == "15"), "15", 8928f, 14944f, 500f, 2000f);

    [RequiresOriginalAssetsFact]
    public void RawRows_ExcludeEmptyF23()
    {
        var sat = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 73);
        Assert.Equal(23, sat.Raw.Count);
        Assert.Equal(RawIndexes, sat.Raw.Select(r => r.FieldIndex).ToArray());
        Assert.Throws<InvalidOperationException>(() => sat.F(23));

        var mineral = OriginalMineralSpawns.Load(OriginalAssets.Root!, OriginalItemCatalog.Load(OriginalAssets.Root!)).Single(r => r.Row == 77);
        Assert.Equal(23, mineral.Raw.Count);
        Assert.Equal(RawIndexes, mineral.Raw.Select(r => r.FieldIndex).ToArray());
        Assert.Throws<InvalidOperationException>(() => mineral.F(23));
    }

    [Fact]
    public void DefenseCatalog_RejectsDuplicateSpawnId()
    {
        var spawns = new List<DefenseSatelliteSpawnDefinition>
        {
            DefenseSpawn("98", "CassandraDefSatC", 2, 22592f, 22848f),
            DefenseSpawn("98", "CassandraDefSatC", 2, 22592f, 22848f),
        };
        var ex = Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(), spawns, 7));
        Assert.Equal("spawns", ex.ParamName);
        Assert.Equal(2, spawns.Count);
        Assert.All(spawns, s => Assert.Equal("98", s.Id));
    }

    [Fact]
    public void DefenseCatalog_CopiesCallerSpawnList()
    {
        var spawns = new List<DefenseSatelliteSpawnDefinition>
        {
            DefenseSpawn("98", "CassandraDefSatC", 2, 22592f, 22848f),
        };
        var catalog = new DefenseSatelliteCatalog(SatelliteFixture(), spawns, 7);
        spawns[0] = DefenseSpawn("99", "YankeeDefStatA", 3, 8912f, 27552f);
        spawns.Add(DefenseSpawn("100", "YankeeDefStatB", 3, 4576f, 27552f));
        Assert.Single(catalog.Spawns);
        Assert.Equal("98", catalog.Spawns[0].Id);
        Assert.Equal(22592f, catalog.Spawns[0].X);
        Assert.Equal(22848f, catalog.Spawns[0].Y);
        Assert.Equal(2, catalog.Spawns[0].Team);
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
        Assert.All(spawns, s => Assert.Equal("14", s.Id));
    }

    [Fact]
    public void MineralCatalog_CopiesCallerSpawnList()
    {
        var spawns = new List<MineralSpawnDefinition> { MineralSpawn("14", 30768f, 16944f) };
        var catalog = new MineralFieldCatalog(spawns, 7);
        spawns[0] = MineralSpawn("15", 8928f, 14944f);
        spawns.Add(MineralSpawn("99", 0f, 0f));
        Assert.Single(catalog.Spawns);
        Assert.Equal("14", catalog.Spawns[0].Id);
        Assert.Equal(30768f, catalog.Spawns[0].X);
        Assert.Equal(16944f, catalog.Spawns[0].Y);
        Assert.Equal(1, catalog.Spawns[0].MaxInArea);
        Assert.Equal(100, catalog.Spawns[0].MaxInLevel);
    }

    [Fact]
    public void MineralCatalog_AcceptsLimitedAndUnlimitedLimitsTogether()
    {
        var spawns = new List<MineralSpawnDefinition>
        {
            MineralSpawn("14", 30768f, 16944f),
            MineralSpawn("unlimited-fixture", 0f, 0f) with { Width = 0f, Height = 0f, MaxInArea = -1, MaxInLevel = -1 },
        };
        var catalog = new MineralFieldCatalog(spawns, 7);
        Assert.Equal(["14", "unlimited-fixture"], catalog.Spawns.Select(s => s.Id).ToArray());
        Assert.Equal((1, 100), (catalog.Spawns[0].MaxInArea, catalog.Spawns[0].MaxInLevel));
        Assert.Equal((-1, -1), (catalog.Spawns[1].MaxInArea, catalog.Spawns[1].MaxInLevel));
        Assert.Equal((30768f, 16944f, 500f, 2000f), (catalog.Spawns[0].X, catalog.Spawns[0].Y, catalog.Spawns[0].Width, catalog.Spawns[0].Height));
        Assert.Equal(("2019", 1, 18000, 36000, 80f, 1, 350f, 15, 43200L, 1, 0),
            (catalog.Spawns[1].ItemId, catalog.Spawns[1].Quantity, catalog.Spawns[1].AttemptTicks, catalog.Spawns[1].SucceedTicks,
             catalog.Spawns[1].PileRadius, catalog.Spawns[1].InitialCount, catalog.Spawns[1].ClumpRadius, catalog.Spawns[1].ClumpQuantity,
             catalog.Spawns[1].ExpireTicks, catalog.Spawns[1].Probability, catalog.Spawns[1].RelativeId));
    }

    [Fact]
    public void MineralCatalog_RejectsLimitBelowMinusOne()
    {
        var spawn = MineralSpawn("14", 30768f, 16944f) with { MaxInArea = -2, MaxInLevel = 100 };
        var ex = Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([spawn], 7));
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
        var defense97 = LoadDefenseCatalog().Spawns.Single(s => s.Id == "97");
        Assert.Equal("CassandraDefSatB", defense97.Name);
        Assert.Equal(2, defense97.Team);
        Assert.Equal(27936f, defense97.X);
        Assert.Equal(22848f, defense97.Y);
        Assert.NotEqual(22592f, defense97.X);

        var mineral17 = LoadMineralCatalog().Spawns.Single(s => s.Id == "17");
        Assert.Equal(10944f, mineral17.X);
        Assert.Equal(29984f, mineral17.Y);
        Assert.Equal(2000f, mineral17.Width);
        Assert.Equal(500f, mineral17.Height);
        Assert.NotEqual(30768f, mineral17.X);
    }

    [Fact]
    public void ForWorld_ReseedsWithoutMutatingOriginalCatalogs()
    {
        var defense = LoadDefenseCatalog();
        var mineral = LoadMineralCatalog();
        Assert.Equal(5932471355978437441UL, defense.Seed);
        Assert.Equal(5932471394700772690UL, mineral.Seed);

        var defenseWorld = defense.ForWorld(7);
        var mineralWorld = mineral.ForWorld(7);

        Assert.Equal(defense.Seed ^ 7, defenseWorld.Seed);
        Assert.Equal(mineral.Seed ^ 7, mineralWorld.Seed);
        Assert.Equal(defense.Spawns.Count, defenseWorld.Spawns.Count);
        Assert.Equal(mineral.Spawns.Count, mineralWorld.Spawns.Count);
        Assert.Equal(22592f, defenseWorld.Spawns.Single(s => s.Id == "98").X);
        Assert.Equal(30768f, mineralWorld.Spawns.Single(s => s.Id == "14").X);
        Assert.Equal(5932471355978437441UL, defense.Seed);
        Assert.Equal(5932471394700772690UL, mineral.Seed);
    }
}
