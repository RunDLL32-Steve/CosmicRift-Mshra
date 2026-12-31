using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// Blind tests for card 208 (RT-F335–F340): per-row raw pins for LIO type 5 v23 rows 49–54 and the
/// derived shipped values (centre = raw f[4]/f[5] − 48, ticks = f[11]/f[12] × 6).
/// </summary>
public sealed class Blind208
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static void AssertRawIndexes<T>(T row, Func<T, IReadOnlyList<OriginalInt>> raw)
    {
        Assert.Equal(23, raw(row).Count);
        Assert.Equal(Enumerable.Range(4, 19).Concat(new[] { 24, 25, 26, 27 }), raw(row).Select(f => f.FieldIndex));
    }

    private static void AssertRaw<T>(T row, Func<T, int, int> f, params (int Index, int Value)[] expected)
    {
        foreach (var (index, value) in expected) Assert.Equal(value, f(row, index));
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow49_RawTupleMatchesLio()
    {
        var rows = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        var row = rows.Single(r => r.Row == 49);
        Assert.Equal((49, 80, "MeteorShowerB"), (row.Row, row.Id, row.Name));
        Assert.Equal("Meteor Shower Detected!", row.Announcement);
        AssertRawIndexes(row, r => r.Raw);
        AssertRaw(row, (r, i) => r.F(i),
            (4, 16064), (5, 13872), (6, 15000), (7, 15000), (8, 0), (9, -3), (10, 1),
            (11, 6000), (12, 12000), (13, 1), (14, 0), (15, 500), (16, 500), (17, 99999),
            (18, -1), (19, 3), (20, -402), (21, 0), (22, 0),
            (24, 0), (25, 9999), (26, 0), (27, 0));
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow52_RawTupleMatchesLio()
    {
        var rows = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        var row = rows.Single(r => r.Row == 52);
        Assert.Equal((52, 83, "MeteorShowerC"), (row.Row, row.Id, row.Name));
        Assert.Equal("Meteor Shower Detected!", row.Announcement);
        AssertRawIndexes(row, r => r.Raw);
        AssertRaw(row, (r, i) => r.F(i),
            (4, 16064), (5, 13872), (6, 15000), (7, 15000), (8, 0), (9, -3), (10, 1),
            (11, 3000), (12, 6000), (13, 1), (14, 0), (15, 500), (16, 500), (17, 99999),
            (18, -1), (19, 3), (20, -402), (21, 0), (22, 0),
            (24, 0), (25, 9999), (26, 0), (27, 0));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow50_RawTupleMatchesLio()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        var row = rows.Single(r => r.Row == 50);
        Assert.Equal((50, 81, "Global Tellerium SpawnE"), (row.Row, row.Id, row.Name));
        Assert.Equal((2003, "Tellerium"), (row.Item.Id, row.Item.Name));
        AssertRawIndexes(row, r => r.Raw);
        AssertRaw(row, (r, i) => r.F(i),
            (4, 9248), (5, 9648), (6, 8000), (7, 8000), (8, 0), (9, -3), (10, 1),
            (11, 3000), (12, 6000), (13, 1), (14, 60), (15, 500), (16, 0), (17, 99999),
            (18, 1), (19, 100), (20, 2003), (21, 1), (22, 0),
            (24, 0), (25, 0), (26, 350), (27, 15));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow51_RawTupleMatchesLio()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        var row = rows.Single(r => r.Row == 51);
        Assert.Equal((51, 82, "Global Tellerium SpawnF"), (row.Row, row.Id, row.Name));
        Assert.Equal((2003, "Tellerium"), (row.Item.Id, row.Item.Name));
        AssertRawIndexes(row, r => r.Raw);
        AssertRaw(row, (r, i) => r.F(i),
            (4, 19328), (5, 11312), (6, 8000), (7, 8000), (8, 0), (9, -3), (10, 1),
            (11, 1000), (12, 7500), (13, 1), (14, 60), (15, 500), (16, 0), (17, 99999),
            (18, 1), (19, 100), (20, 2003), (21, 1), (22, 0),
            (24, 0), (25, 0), (26, 350), (27, 15));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow53_RawTupleMatchesLio()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        var row = rows.Single(r => r.Row == 53);
        Assert.Equal((53, 84, "Global Krandazite SpawnB"), (row.Row, row.Id, row.Name));
        Assert.Equal((2005, "Krandazite"), (row.Item.Id, row.Item.Name));
        AssertRawIndexes(row, r => r.Raw);
        AssertRaw(row, (r, i) => r.F(i),
            (4, 14752), (5, 23056), (6, 8000), (7, 8000), (8, 0), (9, -3), (10, 1),
            (11, 3000), (12, 6000), (13, 1), (14, 60), (15, 500), (16, 0), (17, 99999),
            (18, 1), (19, 50), (20, 2005), (21, 1), (22, 0),
            (24, 0), (25, 0), (26, 350), (27, 10));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow54_RawTupleMatchesLio()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        var row = rows.Single(r => r.Row == 54);
        Assert.Equal((54, 85, "Global Tellerium SpawnG"), (row.Row, row.Id, row.Name));
        Assert.Equal((2003, "Tellerium"), (row.Item.Id, row.Item.Name));
        AssertRawIndexes(row, r => r.Raw);
        AssertRaw(row, (r, i) => r.F(i),
            (4, 13936), (5, 14880), (6, 8000), (7, 8000), (8, 0), (9, -3), (10, 1),
            (11, 1500), (12, 7500), (13, 1), (14, 80), (15, 500), (16, 0), (17, 99999),
            (18, -1), (19, -1), (20, 2003), (21, 1), (22, 0),
            (24, 4), (25, -1), (26, 350), (27, 15));
    }

    [Fact]
    public void ShippedMeteor80_DerivedCentreAndTicksMatchRaw()
    {
        var catalog = MeteorShowerCatalog.FromJson(Data("hazards", "meteor_showers.json"));
        var s = catalog.Spawns.Single(x => x.Id == "80");
        Assert.Equal((16016f, 13824f, 15000f, 15000f), (s.X, s.Y, s.Width, s.Height));
        Assert.Equal((36000, 72000), (s.AttemptTicks, s.SucceedTicks));
        Assert.Equal((1, 1, 0, 500, 500f, 0f, -1, 3, "Meteor Shower Detected!"),
            (s.InitialCount, s.Probability, s.MinPlayers, s.MaxPlayers, s.MinPlayerDistance, s.MaxPlayerDistance, s.MaxInArea, s.MaxInLevel, s.Announcement));
    }

    [Fact]
    public void ShippedMeteor83_DerivedCentreAndTicksMatchRaw()
    {
        var catalog = MeteorShowerCatalog.FromJson(Data("hazards", "meteor_showers.json"));
        var s = catalog.Spawns.Single(x => x.Id == "83");
        Assert.Equal((16016f, 13824f, 15000f, 15000f), (s.X, s.Y, s.Width, s.Height));
        Assert.Equal((18000, 36000), (s.AttemptTicks, s.SucceedTicks));
        Assert.Equal((1, 1, 0, 500, 500f, 0f, -1, 3, "Meteor Shower Detected!"),
            (s.InitialCount, s.Probability, s.MinPlayers, s.MaxPlayers, s.MinPlayerDistance, s.MaxPlayerDistance, s.MaxInArea, s.MaxInLevel, s.Announcement));
    }

    [Fact]
    public void ShippedMineral81_DerivedFieldsMatchRaw()
    {
        var catalog = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var s = catalog.Spawns.Single(x => x.Id == "81");
        Assert.Equal(("2003", 1, 9200f, 9600f, 8000f, 8000f, 18000, 36000, 80f, 1, 1, 100, 350f, 15, 60, 500, 0f, 0f, 43200L, 1, 0),
            (s.ItemId, s.Quantity, s.X, s.Y, s.Width, s.Height, s.AttemptTicks, s.SucceedTicks, s.PileRadius, s.InitialCount,
                s.MaxInArea, s.MaxInLevel, s.ClumpRadius, s.ClumpQuantity, s.MinPlayers, s.MaxPlayers, s.MinPlayerDistance,
                s.MaxPlayerDistance, s.ExpireTicks, s.Probability, s.RelativeId));
    }

    [Fact]
    public void ShippedMineral82_DerivedFieldsMatchRaw()
    {
        var catalog = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var s = catalog.Spawns.Single(x => x.Id == "82");
        Assert.Equal(("2003", 1, 19280f, 11264f, 8000f, 8000f, 6000, 45000, 80f, 1, 1, 100, 350f, 15, 60, 500, 0f, 0f, 43200L, 1, 0),
            (s.ItemId, s.Quantity, s.X, s.Y, s.Width, s.Height, s.AttemptTicks, s.SucceedTicks, s.PileRadius, s.InitialCount,
                s.MaxInArea, s.MaxInLevel, s.ClumpRadius, s.ClumpQuantity, s.MinPlayers, s.MaxPlayers, s.MinPlayerDistance,
                s.MaxPlayerDistance, s.ExpireTicks, s.Probability, s.RelativeId));
    }

    [Fact]
    public void ShippedMineral84_DerivedFieldsMatchRaw()
    {
        var catalog = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var s = catalog.Spawns.Single(x => x.Id == "84");
        Assert.Equal(("2005", 1, 14704f, 23008f, 8000f, 8000f, 18000, 36000, 80f, 1, 1, 50, 350f, 10, 60, 500, 0f, 0f, 43200L, 1, 0),
            (s.ItemId, s.Quantity, s.X, s.Y, s.Width, s.Height, s.AttemptTicks, s.SucceedTicks, s.PileRadius, s.InitialCount,
                s.MaxInArea, s.MaxInLevel, s.ClumpRadius, s.ClumpQuantity, s.MinPlayers, s.MaxPlayers, s.MinPlayerDistance,
                s.MaxPlayerDistance, s.ExpireTicks, s.Probability, s.RelativeId));
    }

    [Fact]
    public void ShippedMineral85_UnlimitedDerivedFieldsMatchRaw()
    {
        var catalog = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var s = catalog.Spawns.Single(x => x.Id == "85");
        Assert.Equal(("2003", 1, 13888f, 14832f, 8000f, 8000f, 9000, 45000, 80f, 1, -1, -1, 350f, 15, 80, 500, 0f, 0f, 43200L, 1, 4),
            (s.ItemId, s.Quantity, s.X, s.Y, s.Width, s.Height, s.AttemptTicks, s.SucceedTicks, s.PileRadius, s.InitialCount,
                s.MaxInArea, s.MaxInLevel, s.ClumpRadius, s.ClumpQuantity, s.MinPlayers, s.MaxPlayers, s.MinPlayerDistance,
                s.MaxPlayerDistance, s.ExpireTicks, s.Probability, s.RelativeId));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow54_F23IsNotExposed()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        var row = rows.Single(r => r.Row == 54);
        Assert.Equal(85, row.Id);
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        Assert.Equal((4, -1, 350, 15), (row.F(24), row.F(25), row.F(26), row.F(27)));
        Assert.Equal(85, rows.Single(r => r.Row == 54).Id);
    }
}
