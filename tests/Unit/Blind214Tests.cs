using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class Blind214By0cfc94a2
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static void AssertRawIndexes(IReadOnlyList<OriginalInt> raw)
    {
        Assert.Equal(23, raw.Count);
        Assert.Equal(Enumerable.Range(4, 19).Concat(new[] { 24, 25, 26, 27 }), raw.Select(f => f.FieldIndex));
    }

    private static void AssertRaw<T>(T row, Func<T, int, int> f, params (int Index, int Value)[] expected)
    {
        foreach (var (index, value) in expected) Assert.Equal(value, f(row, index));
    }

    [RequiresOriginalAssetsFact]
    public void Row79_RawAllFields()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        var row = rows.Single(r => r.Row == 79);
        Assert.Equal((79, 17, "Global Iron SpawnC"), (row.Row, row.Id, row.Name));
        Assert.Equal((2019, "Iron Ore"), (row.Item.Id, row.Item.Name));
        AssertRawIndexes(row.Raw);
        AssertRaw(row, (r, i) => r.F(i),
            (4, 10992), (5, 30032), (6, 2000), (7, 500), (8, 0), (9, -3), (10, 1),
            (11, 3000), (12, 6000), (13, 1), (14, 0), (15, 500), (16, 0), (17, 99999),
            (18, 1), (19, 100), (20, 2019), (21, 1), (22, 0),
            (24, 0), (25, 0), (26, 350), (27, 15));
    }

    [Fact]
    public void Row79_ShippedAllFields()
    {
        var catalog = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var s = catalog.Spawns.Single(x => x.Id == "17");
        Assert.Equal("17", s.Id);
        Assert.Equal("2019", s.ItemId);
        Assert.Equal(1, s.Quantity);
        Assert.Equal(10944f, s.X);
        Assert.Equal(29984f, s.Y);
        Assert.Equal(2000f, s.Width);
        Assert.Equal(500f, s.Height);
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

    [RequiresOriginalAssetsFact]
    public void Row80_RawAllFieldsAndAnnouncement()
    {
        var spawns = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns;
        var row = spawns.Single(r => r.Row == 80);
        Assert.Equal((80, 18, "Solar Mold Spawn"), (row.Row, row.Id, row.Name));
        Assert.Equal(409, row.VehicleId);
        Assert.Equal("Solar Mold infestation reported!", row.Announcement);
        AssertRawIndexes(row.Raw);
        AssertRaw(row, (r, i) => r.F(i),
            (4, 16512), (5, 17136), (6, 8000), (7, 8000), (8, 0), (9, -3), (10, 1),
            (11, 48000), (12, 48000), (13, 1), (14, 0), (15, 500), (16, 1000), (17, 99999),
            (18, 1), (19, 1), (20, -409), (21, 20), (22, 0),
            (24, 0), (25, 9999), (26, 0), (27, 0));
    }

    [Fact]
    public void Row80_ShippedAllFields()
    {
        var catalog = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));
        var s = catalog.Spawns.Single(x => x.Id == "18");
        Assert.Equal("18", s.Id);
        Assert.Equal("Solar Mold Spawn", s.Name);
        Assert.Equal(0, s.Team);
        Assert.Equal(16464f, s.X);
        Assert.Equal(17088f, s.Y);
        Assert.Equal(8000f, s.Width);
        Assert.Equal(8000f, s.Height);
        Assert.Equal(288000, s.AttemptTicks);
        Assert.Equal(288000, s.SucceedTicks);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(1000f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(1, s.MaxInArea);
        Assert.Equal(1, s.MaxInLevel);
        Assert.Equal("409", s.VehicleId);
        Assert.True(s.HostileToAll);
        Assert.Equal("Solar Mold infestation reported!", s.Announcement);
        Assert.Equal(0, s.RelativeId);
    }

    [RequiresOriginalAssetsFact]
    public void Row81_RawAllFieldsAndEmptyAnnouncement()
    {
        var spawns = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns;
        var row = spawns.Single(r => r.Row == 81);
        Assert.Equal((81, 19, "MoldSporeSpawn"), (row.Row, row.Id, row.Name));
        Assert.Equal(414, row.VehicleId);
        Assert.Equal("", row.Announcement);
        AssertRawIndexes(row.Raw);
        AssertRaw(row, (r, i) => r.F(i),
            (4, 0), (5, 0), (6, 500), (7, 500), (8, 20), (9, -3), (10, 0),
            (11, 1000), (12, 500), (13, 1), (14, 0), (15, 500), (16, 0), (17, 99999),
            (18, 20), (19, 20), (20, -414), (21, 0), (22, 0),
            (24, 0), (25, 9999), (26, 0), (27, 0));
    }

    [Fact]
    public void Row81_ShippedAllFields()
    {
        var catalog = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));
        var s = catalog.Spawns.Single(x => x.Id == "19");
        Assert.Equal("19", s.Id);
        Assert.Equal("MoldSporeSpawn", s.Name);
        Assert.Equal(0, s.Team);
        Assert.Equal(-48f, s.X);
        Assert.Equal(-48f, s.Y);
        Assert.Equal(500f, s.Width);
        Assert.Equal(500f, s.Height);
        Assert.Equal(6000, s.AttemptTicks);
        Assert.Equal(3000, s.SucceedTicks);
        Assert.Equal(0, s.InitialCount);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(0f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(20, s.MaxInArea);
        Assert.Equal(20, s.MaxInLevel);
        Assert.Equal("414", s.VehicleId);
        Assert.True(s.HostileToAll);
        Assert.Null(s.Announcement);
        Assert.Equal(20, s.RelativeId);
    }

    [RequiresOriginalAssetsFact]
    public void Rows79To81_AreNotSwappedBetweenLoadersAndCatalogs()
    {
        var mold = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!);
        Assert.Equal(new[] { (80, 18, 409), (81, 19, 414) }, mold.Spawns.Select(r => (r.Row, r.Id, r.VehicleId)));
        var defsats = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns;
        Assert.DoesNotContain(defsats, r => r.Row is 80 or 81);
        Assert.DoesNotContain(defsats, r => r.Id is 18 or 19);

        var shippedDef = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));
        var s18 = shippedDef.Spawns.Single(x => x.Id == "18");
        var s19 = shippedDef.Spawns.Single(x => x.Id == "19");
        Assert.NotEqual((s18.X, s18.Y, s18.Width, s18.Height, s18.VehicleId, s18.RelativeId),
            (s19.X, s19.Y, s19.Width, s19.Height, s19.VehicleId, s19.RelativeId));
        Assert.NotEqual(s18.X, s19.X);
        Assert.NotEqual(s18.Y, s19.Y);
        Assert.NotEqual(s18.Width, s19.Width);
        Assert.NotEqual(s18.Height, s19.Height);
        Assert.NotEqual(s18.VehicleId, s19.VehicleId);
        Assert.NotEqual(s18.RelativeId, s19.RelativeId);

        var shippedMin = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var m17 = shippedMin.Spawns.Single(x => x.Id == "17");
        Assert.Equal("2019", m17.ItemId);
        Assert.DoesNotContain(shippedDef.Spawns, x => x.Id == "17");
    }

    [RequiresOriginalAssetsFact]
    public void Row79_F23IsNotAnIntegerField()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        var row = rows.Single(r => r.Row == 79);
        var before = rows.Select(r => (r.Row, r.Id)).ToArray();
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        Assert.Equal(before, rows.Select(r => (r.Row, r.Id)).ToArray());
        Assert.Equal((2019, 1, 350), (row.F(20), row.F(21), row.F(26)));
    }

    [RequiresOriginalAssetsFact]
    public void Rows80And81_F23IsAnnouncementTextNotInteger()
    {
        var spawns = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns;
        var row80 = spawns.Single(r => r.Row == 80);
        var row81 = spawns.Single(r => r.Row == 81);
        Assert.Throws<InvalidOperationException>(() => row80.F(23));
        Assert.Throws<InvalidOperationException>(() => row81.F(23));
        Assert.Equal("Solar Mold infestation reported!", row80.Announcement);
        Assert.Equal("", row81.Announcement);
        Assert.Equal((-409, -414), (row80.F(20), row81.F(20)));
    }
}
