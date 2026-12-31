using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class Blind214By0cfc94a22
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static string HideRow(int id, string name, int f20, int fieldCount = 28)
    {
        var fields = Enumerable.Repeat("0", fieldCount).ToArray();
        fields[0] = "5";
        fields[1] = "v23";
        fields[2] = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        fields[3] = $"\"{name}\"";
        if (fieldCount > 20) fields[20] = f20.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (fieldCount > 23) fields[23] = "";
        return string.Join(",", fields);
    }

    private static OriginalItemCatalog SyntheticItems(int id = 2019)
    {
        var fields = Enumerable.Repeat("0", 31).ToArray();
        fields[0] = "4";
        fields[1] = "v57";
        fields[2] = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        fields[3] = "\"Iron Ore\"";
        fields[4] = "\"Resources\"";
        return OriginalItemCatalog.FromRecords(RawRecordReader.Parse(string.Join(",", fields), "t.itm"));
    }

    private static DefenseSatelliteDefinition Kind(string vehicleId) =>
        new(vehicleId, "Kind" + vehicleId, 50, 36, 0, 0, 0, 0, 0, 0, 0.5f, 0, false, null);

    private static MineralSpawnDefinition Mineral(string id, int maxInArea, int maxInLevel) =>
        new(id, "2019", 1, 10944, 29984, 2000, 500, 18000, 36000, 80f,
            InitialCount: 1, MaxInArea: maxInArea, MaxInLevel: maxInLevel, ClumpRadius: 350, ClumpQuantity: 15,
            MinPlayers: 0, MaxPlayers: 500, MinPlayerDistance: 0, MaxPlayerDistance: 0, ExpireTicks: 43200, Probability: 1, RelativeId: 0);

    private static DefenseSatelliteSpawnDefinition DefSpawn(string id, string? vehicleId, int maxInArea, int maxInLevel) =>
        new(id, "Spawn" + id, 0, 0, 0, 500, 500, 6000, 3000,
            InitialCount: 1, Probability: 1, MinPlayers: 0, MaxPlayers: 500,
            MinPlayerDistance: 0, MaxPlayerDistance: 0, MaxInArea: maxInArea, MaxInLevel: maxInLevel,
            VehicleId: vehicleId, HostileToAll: true);

    [RequiresOriginalAssetsFact]
    public void Row79_RepeatedLoadReturnsSamePin()
    {
        var first = OriginalMineralSpawns.Load(OriginalAssets.Root!, OriginalItemCatalog.Load(OriginalAssets.Root!));
        var firstRow = first.Single(r => r.Row == 79);
        var firstSnapshot = (first.Count, first.Select(r => (r.Row, r.Id)).ToArray(),
            firstRow.Id, firstRow.Name, firstRow.Item.Id, firstRow.Item.Name, firstRow.Raw.Select(f => (f.FieldIndex, f.Value)).ToArray());
        var second = OriginalMineralSpawns.Load(OriginalAssets.Root!, OriginalItemCatalog.Load(OriginalAssets.Root!));
        var secondRow = second.Single(r => r.Row == 79);
        Assert.Equal(firstSnapshot.Item3, secondRow.Id);
        Assert.Equal(firstSnapshot.Item4, secondRow.Name);
        Assert.Equal(firstSnapshot.Item5, secondRow.Item.Id);
        Assert.Equal(firstSnapshot.Item6, secondRow.Item.Name);
        Assert.Equal(firstSnapshot.Item7, secondRow.Raw.Select(f => (f.FieldIndex, f.Value)).ToArray());
        Assert.Equal(firstSnapshot.Item1, first.Count);
        Assert.Equal(firstSnapshot.Item2, first.Select(r => (r.Row, r.Id)).ToArray());
        Assert.Equal((17, "Global Iron SpawnC", 2019, "Iron Ore"), (secondRow.Id, secondRow.Name, secondRow.Item.Id, secondRow.Item.Name));
        Assert.Equal((10992, 30032, 3000, 6000, 2019, 350, 15),
            (secondRow.F(4), secondRow.F(5), secondRow.F(11), secondRow.F(12), secondRow.F(20), secondRow.F(26), secondRow.F(27)));
        Assert.NotSame(first, second);
    }

    [Fact]
    public void MixedValidAndWrongShapeMineralRows_ThrowOriginalDataException()
    {
        var items = SyntheticItems(2019);
        var text = HideRow(17, "Global Iron SpawnC", 2019) + "\r\n" + HideRow(99, "Bad", 2019, fieldCount: 27);
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(text, "t.lio"), items));
    }

    [Fact]
    public void UnknownPositiveItemMineralRow_ThrowsOriginalDataException()
    {
        var items = SyntheticItems(2019);
        var ex = Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(HideRow(17, "Spawn", 9999), "t.lio"), items));
        Assert.Contains("9999", ex.Message);
        Assert.Contains("f[20]=9999", ex.Message);
    }

    [Fact]
    public void ShippedJsonWithCrlfLineEndings_ParsesSamePins()
    {
        var mineral = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json").ReplaceLineEndings("\r\n"));
        var s17 = mineral.Spawns.Single(x => x.Id == "17");
        Assert.Equal(("2019", 1, 10944f, 29984f, 2000f, 500f, 18000, 36000, 80f, 1, 1, 100, 350f, 15, 0, 500, 0f, 0f, 43200L, 1, 0),
            (s17.ItemId, s17.Quantity, s17.X, s17.Y, s17.Width, s17.Height, s17.AttemptTicks, s17.SucceedTicks, s17.PileRadius,
                s17.InitialCount, s17.MaxInArea, s17.MaxInLevel, s17.ClumpRadius, s17.ClumpQuantity, s17.MinPlayers, s17.MaxPlayers,
                s17.MinPlayerDistance, s17.MaxPlayerDistance, s17.ExpireTicks, s17.Probability, s17.RelativeId));

        var def = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json").ReplaceLineEndings("\r\n"));
        var s18 = def.Spawns.Single(x => x.Id == "18");
        Assert.Equal(("Solar Mold Spawn", 0, 16464f, 17088f, 8000f, 8000f, 288000, 288000, 1, 1, 0, 500, 1000f, 0f, 1, 1, "409", true, "Solar Mold infestation reported!", 0),
            (s18.Name, s18.Team, s18.X, s18.Y, s18.Width, s18.Height, s18.AttemptTicks, s18.SucceedTicks, s18.InitialCount,
                s18.Probability, s18.MinPlayers, s18.MaxPlayers, s18.MinPlayerDistance, s18.MaxPlayerDistance, s18.MaxInArea,
                s18.MaxInLevel, s18.VehicleId, s18.HostileToAll, s18.Announcement, s18.RelativeId));
        var s19 = def.Spawns.Single(x => x.Id == "19");
        Assert.Equal(("MoldSporeSpawn", 0, -48f, -48f, 500f, 500f, 6000, 3000, 0, 1, 0, 500, 0f, 0f, 20, 20, "414", true, 20),
            (s19.Name, s19.Team, s19.X, s19.Y, s19.Width, s19.Height, s19.AttemptTicks, s19.SucceedTicks, s19.InitialCount,
                s19.Probability, s19.MinPlayers, s19.MaxPlayers, s19.MinPlayerDistance, s19.MaxPlayerDistance, s19.MaxInArea,
                s19.MaxInLevel, s19.VehicleId, s19.HostileToAll, s19.RelativeId));
        Assert.Null(s19.Announcement);
    }

    [Fact]
    public void DuplicateSpawnIds_AreRejectedByBothCatalogs()
    {
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog(
            new List<MineralSpawnDefinition> { Mineral("17", 1, 100), Mineral("17", 1, 100) }, 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(
            Kind("410"),
            new List<DefenseSatelliteSpawnDefinition> { DefSpawn("18", null, 1, 1), DefSpawn("18", null, 1, 1) }, 1));
    }

    [Fact]
    public void CallerListMutationAfterConstruction_DoesNotChangeCatalogs()
    {
        var mineralList = new List<MineralSpawnDefinition> { Mineral("17", 1, 100) };
        var minerals = new MineralFieldCatalog(mineralList, 1);
        mineralList.Clear();
        Assert.Equal(new[] { "17" }, minerals.Spawns.Select(s => s.Id).ToArray());

        var defList = new List<DefenseSatelliteSpawnDefinition> { DefSpawn("18", "409", 1, 1), DefSpawn("19", "414", 20, 20) };
        var defs = new DefenseSatelliteCatalog(Kind("410"), defList, 1, new List<DefenseSatelliteDefinition> { Kind("409"), Kind("414") });
        defList.Clear();
        Assert.Equal(new[] { "18", "19" }, defs.Spawns.Select(s => s.Id).ToArray());
        Assert.Equal(new[] { "409", "414" }, defs.Spawns.Select(s => s.VehicleId).ToArray());
    }

    [Fact]
    public void MixedLimitedAndUnlimitedMineralLimits_ArePreserved()
    {
        var catalog = new MineralFieldCatalog(new List<MineralSpawnDefinition> { Mineral("17", 1, 100), Mineral("85", -1, -1) }, 1);
        Assert.Equal(new[] { ("17", 1, 100), ("85", -1, -1) },
            catalog.Spawns.Select(s => (s.Id, s.MaxInArea, s.MaxInLevel)).ToArray());
    }

    [Fact]
    public void MixedLimitedAndUnlimitedDefenseLimits_ArePreserved()
    {
        var catalog = new DefenseSatelliteCatalog(Kind("410"),
            new List<DefenseSatelliteSpawnDefinition> { DefSpawn("18", "409", 1, 1), DefSpawn("unlimited", "414", -1, -1) }, 1,
            new List<DefenseSatelliteDefinition> { Kind("409"), Kind("414") });
        Assert.Equal(new[] { ("18", 1, 1, "409"), ("unlimited", -1, -1, "414") },
            catalog.Spawns.Select(s => (s.Id, s.MaxInArea, s.MaxInLevel, s.VehicleId)).ToArray());
    }

    [Fact]
    public void SeparatorContainingMineralId_FollowsConstructorRule()
    {
        var catalog = new MineralFieldCatalog(new List<MineralSpawnDefinition> { Mineral("mineral:17", 1, 100) }, 1);
        Assert.Equal("mineral:17", catalog.Spawns.Single().Id);
    }
}
