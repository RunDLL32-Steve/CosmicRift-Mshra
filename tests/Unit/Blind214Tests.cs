using System.Globalization;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class Blind214Byc4123497
{
    private static readonly int[] Indexes = [.. Enumerable.Range(4, 19), 24, 25, 26, 27];

    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static void AssertRawMineral(OriginalMineralSpawn row, int[] expected)
    {
        Assert.Equal(23, row.Raw.Count);
        Assert.Equal(Indexes, row.Raw.Select(r => r.FieldIndex));
        Assert.Equal(expected.Length, row.Raw.Count);
        for (var i = 0; i < Indexes.Length; i++) Assert.Equal(expected[i], row.F(Indexes[i]));
    }

    private static void AssertRawMold(OriginalSolarMoldSpawn row, int[] expected)
    {
        Assert.Equal(23, row.Raw.Count);
        Assert.Equal(Indexes, row.Raw.Select(r => r.FieldIndex));
        Assert.Equal(expected.Length, row.Raw.Count);
        for (var i = 0; i < Indexes.Length; i++) Assert.Equal(expected[i], row.F(Indexes[i]));
    }

    [RequiresOriginalAssetsFact]
    public void Row79_RawAllFields()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var row = OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Single(r => r.Row == 79);
        Assert.Equal((79, 17, "Global Iron SpawnC"), (row.Row, row.Id, row.Name));
        Assert.Equal((2019, "Iron Ore"), (row.Item.Id, row.Item.Name));
        AssertRawMineral(row, [10992, 30032, 2000, 500, 0, -3, 1, 3000, 6000, 1, 0, 500, 0, 99999, 1, 100, 2019, 1, 0, 0, 0, 350, 15]);
    }

    [Fact]
    public void Row79_ShippedAllFields()
    {
        var s = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json")).Spawns.Single(s => s.Id == "17");
        Assert.Equal("17", s.Id);
        Assert.Equal("2019", s.ItemId);
        Assert.Equal(1, s.Quantity);
        Assert.Equal((10944f, 29984f), (s.X, s.Y));
        Assert.Equal((2000f, 500f), (s.Width, s.Height));
        Assert.Equal((18000, 36000), (s.AttemptTicks, s.SucceedTicks));
        Assert.Equal(80f, s.PileRadius);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal((1, 100), (s.MaxInArea, s.MaxInLevel));
        Assert.Equal((350f, 15), (s.ClumpRadius, s.ClumpQuantity));
        Assert.Equal((0, 500), (s.MinPlayers, s.MaxPlayers));
        Assert.Equal((0f, 0f), (s.MinPlayerDistance, s.MaxPlayerDistance));
        Assert.Equal(43200L, s.ExpireTicks);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.RelativeId);
    }

    [RequiresOriginalAssetsFact]
    public void Row80_RawAllFieldsAndAnnouncement()
    {
        var row = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 80);
        Assert.Equal((80, 18, "Solar Mold Spawn", 409), (row.Row, row.Id, row.Name, row.VehicleId));
        Assert.Equal("Solar Mold infestation reported!", row.Announcement);
        AssertRawMold(row, [16512, 17136, 8000, 8000, 0, -3, 1, 48000, 48000, 1, 0, 500, 1000, 99999, 1, 1, -409, 20, 0, 0, 9999, 0, 0]);
    }

    [Fact]
    public void Row80_ShippedAllFields()
    {
        var s = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json")).Spawns.Single(s => s.Id == "18");
        Assert.Equal("18", s.Id);
        Assert.Equal("Solar Mold Spawn", s.Name);
        Assert.Equal(0, s.Team);
        Assert.Equal((16464f, 17088f), (s.X, s.Y));
        Assert.Equal((8000f, 8000f), (s.Width, s.Height));
        Assert.Equal((288000, 288000), (s.AttemptTicks, s.SucceedTicks));
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(1, s.Probability);
        Assert.Equal((0, 500), (s.MinPlayers, s.MaxPlayers));
        Assert.Equal((1000f, 0f), (s.MinPlayerDistance, s.MaxPlayerDistance));
        Assert.Equal((1, 1), (s.MaxInArea, s.MaxInLevel));
        Assert.Equal("409", s.VehicleId);
        Assert.True(s.HostileToAll);
        Assert.Equal("Solar Mold infestation reported!", s.Announcement);
        Assert.Equal(0, s.RelativeId);
    }

    [RequiresOriginalAssetsFact]
    public void Row81_RawAllFieldsAndEmptyAnnouncement()
    {
        var row = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 81);
        Assert.Equal((81, 19, "MoldSporeSpawn", 414), (row.Row, row.Id, row.Name, row.VehicleId));
        Assert.Equal("", row.Announcement);
        AssertRawMold(row, [0, 0, 500, 500, 20, -3, 0, 1000, 500, 1, 0, 500, 0, 99999, 20, 20, -414, 0, 0, 0, 9999, 0, 0]);
    }

    [Fact]
    public void Row81_ShippedAllFields()
    {
        var s = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json")).Spawns.Single(s => s.Id == "19");
        Assert.Equal("19", s.Id);
        Assert.Equal("MoldSporeSpawn", s.Name);
        Assert.Equal(0, s.Team);
        Assert.Equal((-48f, -48f), (s.X, s.Y));
        Assert.Equal((500f, 500f), (s.Width, s.Height));
        Assert.Equal((6000, 3000), (s.AttemptTicks, s.SucceedTicks));
        Assert.Equal(0, s.InitialCount);
        Assert.Equal(1, s.Probability);
        Assert.Equal((0, 500), (s.MinPlayers, s.MaxPlayers));
        Assert.Equal((0f, 0f), (s.MinPlayerDistance, s.MaxPlayerDistance));
        Assert.Equal((20, 20), (s.MaxInArea, s.MaxInLevel));
        Assert.Equal("414", s.VehicleId);
        Assert.True(s.HostileToAll);
        Assert.Null(s.Announcement);
        Assert.Equal(20, s.RelativeId);
    }

    [RequiresOriginalAssetsFact]
    public void Rows79To81_AreNotSwappedBetweenLoadersAndCatalogs()
    {
        var mold = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!);
        Assert.Equal([(80, 18, 409), (81, 19, 414)], mold.Spawns.Select(r => (r.Row, r.Id, r.VehicleId)));
        var defs = OriginalDefenseSatellites.Load(OriginalAssets.Root!);
        Assert.DoesNotContain(defs.Spawns, r => r.Row is 80 or 81);
        Assert.DoesNotContain(defs.Spawns, r => r.Id is 18 or 19);
        var shippedDef = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));
        var d18 = shippedDef.Spawns.Single(s => s.Id == "18");
        var d19 = shippedDef.Spawns.Single(s => s.Id == "19");
        Assert.NotEqual((d18.X, d18.Y), (d19.X, d19.Y));
        Assert.NotEqual((d18.Width, d18.Height), (d19.Width, d19.Height));
        Assert.NotEqual(d18.VehicleId, d19.VehicleId);
        Assert.NotEqual(d18.RelativeId, d19.RelativeId);
        var mineral17 = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json")).Spawns.Single(s => s.Id == "17");
        Assert.Equal("2019", mineral17.ItemId);
        Assert.DoesNotContain(shippedDef.Spawns, s => s.Id == "17");
    }

    [RequiresOriginalAssetsFact]
    public void Row79_F23IsNotAnIntegerField()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        var row = rows.Single(r => r.Row == 79);
        var before = rows.ToArray();
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        Assert.Equal(before, rows.ToArray());
    }

    [RequiresOriginalAssetsFact]
    public void Rows80And81_F23IsAnnouncementTextNotInteger()
    {
        var spawns = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns;
        Assert.Equal(2, spawns.Count);
        foreach (var r in spawns) Assert.Throws<InvalidOperationException>(() => r.F(23));
        Assert.Equal("Solar Mold infestation reported!", spawns.Single(r => r.Row == 80).Announcement);
        Assert.Equal("", spawns.Single(r => r.Row == 81).Announcement);
    }

    [RequiresOriginalAssetsFact]
    public void Row79_RepeatedLoadReturnsSamePin()
    {
        var firstItems = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var first = OriginalMineralSpawns.Load(OriginalAssets.Root!, firstItems);
        var firstRow = first.Single(r => r.Row == 79);
        var firstSnapshot = first.ToArray();
        var firstRaw = firstRow.Raw.Select(f => (f.FieldIndex, f.Value)).ToArray();
        var secondItems = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var second = OriginalMineralSpawns.Load(OriginalAssets.Root!, secondItems);
        var secondRow = second.Single(r => r.Row == 79);
        Assert.Equal((firstRow.Row, firstRow.Id, firstRow.Name, firstRow.Item.Id, firstRow.Item.Name),
            (secondRow.Row, secondRow.Id, secondRow.Name, secondRow.Item.Id, secondRow.Item.Name));
        Assert.Equal(firstRaw, secondRow.Raw.Select(f => (f.FieldIndex, f.Value)));
        Assert.Equal(firstSnapshot, first.ToArray());
        Assert.Equal(firstRaw, firstRow.Raw.Select(f => (f.FieldIndex, f.Value)));
    }

    private static string SyntheticItemRow(int id) =>
        string.Join(",", Enumerable.Repeat("0", 31).Select((field, i) => i switch
        {
            0 => "4",
            1 => "v57",
            2 => id.ToString(CultureInfo.InvariantCulture),
            3 => "\"n\"",
            4 => "\"Resources\"",
            _ => field,
        }));

    private static string SyntheticMineralRow(int fieldCount, int item, int id = 17, string name = "\"Global Iron SpawnC\"")
    {
        var fields = Enumerable.Repeat("0", fieldCount).ToArray();
        fields[0] = "5";
        fields[1] = "v23";
        fields[2] = id.ToString(CultureInfo.InvariantCulture);
        fields[3] = name;
        if (fieldCount > 20) fields[20] = item.ToString(CultureInfo.InvariantCulture);
        return string.Join(",", fields);
    }

    [Fact]
    public void MixedValidAndWrongShapeMineralRows_ThrowOriginalDataException()
    {
        var items = OriginalItemCatalog.FromRecords(RawRecordReader.Parse(SyntheticItemRow(2019), "t.itm"));
        var text = SyntheticMineralRow(28, 2019) + "\r\n" + SyntheticMineralRow(27, 2019, id: 18);
        Assert.Throws<OriginalDataException>(() => OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(text, "t.lio"), items));
    }

    [Fact]
    public void UnknownPositiveItemMineralRow_ThrowsOriginalDataException()
    {
        var items = OriginalItemCatalog.FromRecords(RawRecordReader.Parse(SyntheticItemRow(2019), "t.itm"));
        var ex = Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(28, 9999), "t.lio"), items));
        Assert.Contains("9999", ex.Message);
    }

    [Fact]
    public void ShippedJsonWithCrlfLineEndings_ParsesSamePins()
    {
        var minerals = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json").ReplaceLineEndings("\r\n"));
        var m = minerals.Spawns.Single(s => s.Id == "17");
        Assert.Equal(("2019", 1, 10944f, 29984f, 18000, 36000), (m.ItemId, m.Quantity, m.X, m.Y, m.AttemptTicks, m.SucceedTicks));
        var defs = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json").ReplaceLineEndings("\r\n"));
        var d18 = defs.Spawns.Single(s => s.Id == "18");
        var d19 = defs.Spawns.Single(s => s.Id == "19");
        Assert.Equal((16464f, 17088f, "409", 0), (d18.X, d18.Y, d18.VehicleId, d18.RelativeId));
        Assert.Equal((-48f, -48f, "414", 20), (d19.X, d19.Y, d19.VehicleId, d19.RelativeId));
    }

    private static DefenseSatelliteDefinition Kind(string id) =>
        new(id, "Kind" + id, 50, 36, 2500, 2500, 15, 5, 90, 30, 0.5f, 5, true, Cannon: null);

    private static MineralSpawnDefinition Mineral(string id = "17", string itemId = "2019", float x = 10944, float y = 29984,
        int maxInArea = 1, int maxInLevel = 100) =>
        new(id, itemId, 1, x, y, 2000, 500, 18000, 36000, 80,
            InitialCount: 1, MaxInArea: maxInArea, MaxInLevel: maxInLevel, ClumpRadius: 350, ClumpQuantity: 15,
            MinPlayers: 0, MaxPlayers: 500, MinPlayerDistance: 0, MaxPlayerDistance: 0, ExpireTicks: 43200, Probability: 1, RelativeId: 0);

    private static DefenseSatelliteSpawnDefinition DefenseSpawn(string id = "18", string? vehicleId = null,
        int maxInArea = 1, int maxInLevel = 1, float x = 16464, float y = 17088) =>
        new(id, "Spawn" + id, 0, x, y, 8000, 8000, 288000, 288000,
            InitialCount: 1, Probability: 1, MinPlayers: 0, MaxPlayers: 500,
            MinPlayerDistance: 0, MaxPlayerDistance: 0, MaxInArea: maxInArea, MaxInLevel: maxInLevel, VehicleId: vehicleId);

    [Fact]
    public void DuplicateSpawnIds_AreRejectedByBothCatalogs()
    {
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog(
            [Mineral("17", "2019", 10944, 29984), Mineral("17", "2003", 0, 0)], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(Kind("410"),
            [DefenseSpawn("18"), DefenseSpawn("18", x: 0)], 1));
    }

    [Fact]
    public void CallerListMutationAfterConstruction_DoesNotChangeCatalogs()
    {
        var mineralList = new List<MineralSpawnDefinition> { Mineral("17") };
        var minerals = new MineralFieldCatalog(mineralList, 1);
        mineralList.Clear();
        Assert.Equal(["17"], minerals.Spawns.Select(s => s.Id));

        var defList = new List<DefenseSatelliteSpawnDefinition>
        {
            DefenseSpawn("18", "409"), DefenseSpawn("19", "414", maxInArea: 20, maxInLevel: 20),
        };
        var defs = new DefenseSatelliteCatalog(Kind("410"), defList, 1, [Kind("409"), Kind("414")]);
        defList.Clear();
        Assert.Equal(["18", "19"], defs.Spawns.Select(s => s.Id));
    }

    [Fact]
    public void MixedLimitedAndUnlimitedMineralLimits_ArePreserved()
    {
        var catalog = new MineralFieldCatalog(
            [Mineral("17", maxInArea: 1, maxInLevel: 100), Mineral("85", maxInArea: -1, maxInLevel: -1)], 1);
        Assert.Equal([("17", 1, 100), ("85", -1, -1)], catalog.Spawns.Select(s => (s.Id, s.MaxInArea, s.MaxInLevel)));
    }

    [Fact]
    public void MixedLimitedAndUnlimitedDefenseLimits_ArePreserved()
    {
        var catalog = new DefenseSatelliteCatalog(Kind("410"),
            [DefenseSpawn("18", "409", 1, 1), DefenseSpawn("unlimited", "414", -1, -1)], 1, [Kind("409"), Kind("414")]);
        Assert.Equal([("18", 1, 1), ("unlimited", -1, -1)], catalog.Spawns.Select(s => (s.Id, s.MaxInArea, s.MaxInLevel)));
    }

    [Fact]
    public void SeparatorContainingMineralId_FollowsConstructorRule()
    {
        var catalog = new MineralFieldCatalog([Mineral("mineral:17")], 1);
        Assert.Equal("mineral:17", catalog.Spawns.Single().Id);
    }
}
