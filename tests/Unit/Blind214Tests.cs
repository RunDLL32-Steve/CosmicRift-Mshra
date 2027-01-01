using System.Globalization;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// Blind independent pins for LIO rows 79-81 (Global Iron SpawnC, Solar Mold Spawn, MoldSporeSpawn):
/// raw values through the original loaders and derived values through the shipped JSON catalogs.
/// </summary>
public sealed class Blind214By0bbbcdb6
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static readonly int[] ExpectedIndexes = [.. Enumerable.Range(4, 19), 24, 25, 26, 27];

    private static void AssertRawIndexes(IReadOnlyList<OriginalInt> raw)
    {
        Assert.Equal(23, raw.Count);
        Assert.Equal(ExpectedIndexes, raw.Select(r => r.FieldIndex));
    }

    private static void AssertRaw(IReadOnlyList<OriginalInt> raw, params (int Index, int Value)[] expected)
    {
        Assert.Equal(23, expected.Length);
        foreach (var (index, value) in expected)
            Assert.Equal(value, raw.Single(r => r.FieldIndex == index).Value);
    }

    private static MineralSpawnDefinition Mineral17() => new(
        "17", "2019", 1, 10944f, 29984f, 2000f, 500f, 18000, 36000, 80f,
        InitialCount: 1, MaxInArea: 1, MaxInLevel: 100, ClumpRadius: 350f, ClumpQuantity: 15,
        MinPlayers: 0, MaxPlayers: 500, MinPlayerDistance: 0f, MaxPlayerDistance: 0f,
        ExpireTicks: 43200L, Probability: 1, RelativeId: 0);

    private static DefenseSatelliteDefinition GunSat() =>
        new("410", "GunSat", 50, 36, 2500, 2500, 15, 5, 90, 30, 0.5f, 5, true, null);

    private static DefenseSatelliteDefinition MoldKind() =>
        new("409", "Solar Mold", 500, 60, 0, 0, 0, 0, 0, 60, 1, 0, false, null, 20);

    private static DefenseSatelliteDefinition SporeKind() =>
        new("414", "Mold Spore", 75, 36, 2500, 2500, 21, 3, 120, 30, 0.5f, 5, true, null);

    private static DefenseSatelliteSpawnDefinition Defense18() => new(
        "18", "Solar Mold Spawn", 0, 16464f, 17088f, 8000f, 8000f, 288000, 288000,
        InitialCount: 1, Probability: 1, MinPlayers: 0, MaxPlayers: 500,
        MinPlayerDistance: 1000f, MaxPlayerDistance: 0f, MaxInArea: 1, MaxInLevel: 1,
        VehicleId: "409", HostileToAll: true, Announcement: "Solar Mold infestation reported!", RelativeId: 0);

    private static DefenseSatelliteSpawnDefinition Defense19() => new(
        "19", "MoldSporeSpawn", 0, -48f, -48f, 500f, 500f, 6000, 3000,
        InitialCount: 0, Probability: 1, MinPlayers: 0, MaxPlayers: 500,
        MinPlayerDistance: 0f, MaxPlayerDistance: 0f, MaxInArea: 20, MaxInLevel: 20,
        VehicleId: "414", HostileToAll: true, RelativeId: 20);

    private static void AssertShippedMineral17(MineralSpawnDefinition s)
    {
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

    private static void AssertShippedDefense18(DefenseSatelliteSpawnDefinition s)
    {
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

    private static void AssertShippedDefense19(DefenseSatelliteSpawnDefinition s)
    {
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

    private static string HideRow(int id, string name, int f20, int fieldCount = 28)
    {
        var fields = Enumerable.Repeat("0", fieldCount).ToArray();
        fields[0] = "5";
        fields[1] = "v23";
        fields[2] = id.ToString(CultureInfo.InvariantCulture);
        fields[3] = $"\"{name}\"";
        if (fieldCount > 20) fields[20] = f20.ToString(CultureInfo.InvariantCulture);
        return string.Join(",", fields);
    }

    private static OriginalItemCatalog SyntheticIronItems()
    {
        var fields = Enumerable.Repeat("0", 31).ToArray();
        fields[0] = "4";
        fields[1] = "v57";
        fields[2] = "2019";
        fields[3] = "\"Iron Ore\"";
        fields[4] = "\"Resources\"";
        return OriginalItemCatalog.FromRecords(RawRecordReader.Parse(string.Join(",", fields), "t.itm"));
    }

    // AC01
    [RequiresOriginalAssetsFact]
    public void Row79_RawAllFields()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var row = OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Single(r => r.Row == 79);
        Assert.Equal(17, row.Id);
        Assert.Equal("Global Iron SpawnC", row.Name);
        Assert.Equal((2019, "Iron Ore"), (row.Item.Id, row.Item.Name));
        AssertRawIndexes(row.Raw);
        AssertRaw(row.Raw,
            (4, 10992), (5, 30032), (6, 2000), (7, 500), (8, 0), (9, -3), (10, 1),
            (11, 3000), (12, 6000), (13, 1), (14, 0), (15, 500), (16, 0), (17, 99999),
            (18, 1), (19, 100), (20, 2019), (21, 1), (22, 0),
            (24, 0), (25, 0), (26, 350), (27, 15));
        // Cross-check F(int) against Raw for every carried index.
        foreach (var index in ExpectedIndexes) Assert.Equal(row.Raw.Single(r => r.FieldIndex == index).Value, row.F(index));
    }

    // AC02
    [Fact]
    public void Row79_ShippedAllFields()
    {
        AssertShippedMineral17(MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json")).Spawns.Single(s => s.Id == "17"));
    }

    // AC03
    [RequiresOriginalAssetsFact]
    public void Row80_RawAllFieldsAndAnnouncement()
    {
        var row = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 80);
        Assert.Equal((18, "Solar Mold Spawn", 409), (row.Id, row.Name, row.VehicleId));
        Assert.Equal("Solar Mold infestation reported!", row.Announcement);
        AssertRawIndexes(row.Raw);
        AssertRaw(row.Raw,
            (4, 16512), (5, 17136), (6, 8000), (7, 8000), (8, 0), (9, -3), (10, 1),
            (11, 48000), (12, 48000), (13, 1), (14, 0), (15, 500), (16, 1000), (17, 99999),
            (18, 1), (19, 1), (20, -409), (21, 20), (22, 0),
            (24, 0), (25, 9999), (26, 0), (27, 0));
    }

    // AC04
    [Fact]
    public void Row80_ShippedAllFields()
    {
        AssertShippedDefense18(DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json")).Spawns.Single(s => s.Id == "18"));
    }

    // AC05
    [RequiresOriginalAssetsFact]
    public void Row81_RawAllFieldsAndEmptyAnnouncement()
    {
        var row = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 81);
        Assert.Equal((19, "MoldSporeSpawn", 414), (row.Id, row.Name, row.VehicleId));
        Assert.Equal("", row.Announcement);
        AssertRawIndexes(row.Raw);
        AssertRaw(row.Raw,
            (4, 0), (5, 0), (6, 500), (7, 500), (8, 20), (9, -3), (10, 0),
            (11, 1000), (12, 500), (13, 1), (14, 0), (15, 500), (16, 0), (17, 99999),
            (18, 20), (19, 20), (20, -414), (21, 0), (22, 0),
            (24, 0), (25, 9999), (26, 0), (27, 0));
    }

    // AC06
    [Fact]
    public void Row81_ShippedAllFields()
    {
        AssertShippedDefense19(DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json")).Spawns.Single(s => s.Id == "19"));
    }

    // AC07
    [RequiresOriginalAssetsFact]
    public void Rows79To81_AreNotSwappedBetweenLoadersAndCatalogs()
    {
        var solar = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns;
        Assert.Equal([(80, 18, 409), (81, 19, 414)], solar.Select(r => (r.Row, r.Id, r.VehicleId)).ToArray());

        var defense = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns;
        Assert.DoesNotContain(defense, r => r.Row is 80 or 81);
        Assert.DoesNotContain(defense, r => r.Id is 18 or 19);

        var shippedDefense = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json")).Spawns;
        var d18 = shippedDefense.Single(s => s.Id == "18");
        var d19 = shippedDefense.Single(s => s.Id == "19");
        Assert.NotEqual((d18.X, d18.Y), (d19.X, d19.Y));
        Assert.NotEqual((d18.Width, d18.Height), (d19.Width, d19.Height));
        Assert.NotEqual(d18.VehicleId, d19.VehicleId);
        Assert.NotEqual(d18.RelativeId, d19.RelativeId);

        var mineral17 = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json")).Spawns.Single(s => s.Id == "17");
        Assert.DoesNotContain(shippedDefense, s => s.Id == mineral17.Id);
    }

    // AC08
    [RequiresOriginalAssetsFact]
    public void Row79_F23IsNotAnIntegerField()
    {
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, OriginalItemCatalog.Load(OriginalAssets.Root!));
        var row = rows.Single(r => r.Row == 79);
        var countBefore = rows.Count;
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        Assert.Equal(countBefore, rows.Count);
        Assert.Same(row, rows.Single(r => r.Row == 79));
        Assert.Equal((10992, 2019), (row.F(4), row.F(20)));
    }

    // AC09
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
    }

    // AC10
    [RequiresOriginalAssetsFact]
    public void Row79_RepeatedLoadReturnsSamePin()
    {
        var first = OriginalMineralSpawns.Load(OriginalAssets.Root!, OriginalItemCatalog.Load(OriginalAssets.Root!));
        var firstRow = first.Single(r => r.Row == 79);
        var firstCount = first.Count;
        var firstRaw = firstRow.Raw.Select(r => (r.FieldIndex, r.Value)).ToArray();

        var second = OriginalMineralSpawns.Load(OriginalAssets.Root!, OriginalItemCatalog.Load(OriginalAssets.Root!));
        var secondRow = second.Single(r => r.Row == 79);

        Assert.NotSame(first, second);
        Assert.Equal((firstRow.Row, firstRow.Id, firstRow.Name, firstRow.Item.Id, firstRow.Item.Name),
            (secondRow.Row, secondRow.Id, secondRow.Name, secondRow.Item.Id, secondRow.Item.Name));
        Assert.Equal(firstRaw, secondRow.Raw.Select(r => (r.FieldIndex, r.Value)).ToArray());
        Assert.Equal(firstCount, first.Count);
        Assert.Equal(firstRaw, firstRow.Raw.Select(r => (r.FieldIndex, r.Value)).ToArray());
    }

    // AC11
    [Fact]
    public void MixedValidAndWrongShapeMineralRows_ThrowOriginalDataException()
    {
        var text = string.Join("\r\n", HideRow(17, "Global Iron SpawnC", 2019), HideRow(18, "Bad", 2019, fieldCount: 27));
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(text, "t.lio"), SyntheticIronItems()));
    }

    // AC12
    [Fact]
    public void UnknownPositiveItemMineralRow_ThrowsOriginalDataException()
    {
        var ex = Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(HideRow(17, "Global Iron SpawnC", 9999), "t.lio"), SyntheticIronItems()));
        Assert.Contains("9999", ex.Message);
    }

    // AC13
    [Fact]
    public void ShippedJsonWithCrlfLineEndings_ParsesSamePins()
    {
        AssertShippedMineral17(MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json").ReplaceLineEndings("\r\n")).Spawns.Single(s => s.Id == "17"));
        var defense = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json").ReplaceLineEndings("\r\n")).Spawns;
        AssertShippedDefense18(defense.Single(s => s.Id == "18"));
        AssertShippedDefense19(defense.Single(s => s.Id == "19"));
    }

    // AC14
    [Fact]
    public void DuplicateSpawnIds_AreRejectedByBothCatalogs()
    {
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Mineral17(), Mineral17() with { ItemId = "2003", X = 1, Y = 2 }], 1));
        var dup18 = Defense18() with { X = 1, Y = 2 };
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat(), [Defense18(), dup18], 1, [MoldKind(), SporeKind()]));
    }

    // AC15
    [Fact]
    public void CallerListMutationAfterConstruction_DoesNotChangeCatalogs()
    {
        var mineralList = new List<MineralSpawnDefinition> { Mineral17() };
        var minerals = new MineralFieldCatalog(mineralList, 1);
        mineralList.Clear();
        Assert.Equal(["17"], minerals.Spawns.Select(s => s.Id).ToArray());

        var defenseList = new List<DefenseSatelliteSpawnDefinition> { Defense18(), Defense19() };
        var defense = new DefenseSatelliteCatalog(GunSat(), defenseList, 1, [MoldKind(), SporeKind()]);
        defenseList.Clear();
        Assert.Equal(["18", "19"], defense.Spawns.Select(s => s.Id).ToArray());
    }

    // AC16
    [Fact]
    public void MixedLimitedAndUnlimitedMineralLimits_ArePreserved()
    {
        var unlimited = Mineral17() with { Id = "85", ItemId = "2003", X = 13888f, Y = 14832f, AttemptTicks = 9000, SucceedTicks = 45000, MaxInArea = -1, MaxInLevel = -1, MinPlayers = 80, RelativeId = 4 };
        var catalog = new MineralFieldCatalog([Mineral17(), unlimited], 1);
        Assert.Equal(["17", "85"], catalog.Spawns.Select(s => s.Id).ToArray());
        Assert.Equal((1, 100), (catalog.Spawns[0].MaxInArea, catalog.Spawns[0].MaxInLevel));
        Assert.Equal((-1, -1), (catalog.Spawns[1].MaxInArea, catalog.Spawns[1].MaxInLevel));
    }

    // AC17
    [Fact]
    public void MixedLimitedAndUnlimitedDefenseLimits_ArePreserved()
    {
        var unlimited = Defense19() with { Id = "unlimited", MaxInArea = -1, MaxInLevel = -1, InitialCount = 1, X = 0, Y = 0 };
        var catalog = new DefenseSatelliteCatalog(GunSat(), [Defense18(), unlimited], 1, [MoldKind(), SporeKind()]);
        Assert.Equal(["18", "unlimited"], catalog.Spawns.Select(s => s.Id).ToArray());
        Assert.Equal((1, 1), (catalog.Spawns[0].MaxInArea, catalog.Spawns[0].MaxInLevel));
        Assert.Equal((-1, -1), (catalog.Spawns[1].MaxInArea, catalog.Spawns[1].MaxInLevel));
        Assert.Equal("414", catalog.Spawns[1].VehicleId);
        Assert.Equal(0, catalog.Spawns[1].Team);
    }

    // AC18
    [Fact]
    public void SeparatorContainingMineralId_FollowsConstructorRule()
    {
        var catalog = new MineralFieldCatalog([Mineral17() with { Id = "mineral:17" }], 1);
        Assert.Equal("mineral:17", Assert.Single(catalog.Spawns).Id);
    }
}
