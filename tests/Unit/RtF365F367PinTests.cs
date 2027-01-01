using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// Per-row golden pins for RT-F365 (LIO row 79, Global Iron SpawnC), RT-F366 (row 80, Solar Mold Spawn) and
/// RT-F367 (row 81, MoldSporeSpawn). Raw values come from the pinned LIO/Rogue.lio through
/// <see cref="OriginalMineralSpawns"/> and <see cref="OriginalSolarMoldSpawns"/>; shipped values come from
/// <c>data/minerals/mineral_spawns.json</c> and <c>data/defenses/defense_satellites.json</c> (LIO position minus
/// the 48-pixel LVL offset, f[11]/f[12] tenths of a second x6 = 60 Hz ticks). No loader, builder, data or
/// simulation behaviour is changed. Asset tests skip without the pinned assets.
/// </summary>
public sealed class RtF365F367PinTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));
    private static MineralFieldCatalog ShippedMinerals() => MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
    private static DefenseSatelliteCatalog ShippedDefense() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    // Raw field indexes kept by both loaders: f[4..22] and f[24..27]. f[23] is not in Raw or F(int): empty for mineral rows, the Announcement text for mold rows.
    private static readonly int[] RawIndexes = [.. Enumerable.Range(4, 19), 24, 25, 26, 27];

    private static void AssertRaw(IReadOnlyList<OriginalInt> raw, int[] expected)
    {
        Assert.Equal(23, raw.Count);
        Assert.Equal(RawIndexes, raw.Select(f => f.FieldIndex));
        Assert.Equal(expected, raw.Select(f => f.Value));
    }

    [RequiresOriginalAssetsFact]
    public void Row79RawMatchesOriginalRecord()
    {
        var row = OriginalMineralSpawns.Load(OriginalAssets.Root!, OriginalItemCatalog.Load(OriginalAssets.Root!))
            .Single(r => r.Row == 79);
        Assert.Equal((17, "Global Iron SpawnC", 2019, "Iron Ore"), (row.Id, row.Name, row.Item.Id, row.Item.Name));
        Assert.Equal((10992, 30032, 2000, 500), (row.F(4), row.F(5), row.F(6), row.F(7)));
        AssertRaw(row.Raw, [10992, 30032, 2000, 500, 0, -3, 1, 3000, 6000, 1, 0, 500, 0, 99999, 1, 100, 2019, 1, 0, 0, 0, 350, 15]);
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        Assert.Throws<InvalidOperationException>(() => row.F(999));
    }

    [Fact]
    public void ShippedRow79MatchesDerivedCatalog()
    {
        var spawn = ShippedMinerals().Spawns.Single(s => s.Id == "17");
        Assert.Equal(("2019", 1), (spawn.ItemId, spawn.Quantity));
        Assert.Equal((10992 - 48, 30032 - 48), ((int)spawn.X, (int)spawn.Y));
        Assert.Equal((2000f, 500f), (spawn.Width, spawn.Height));
        Assert.Equal((3000 * 6, 6000 * 6), (spawn.AttemptTicks, spawn.SucceedTicks));
        Assert.Equal((80f, 1, 1, 100), (spawn.PileRadius, spawn.InitialCount, spawn.MaxInArea, spawn.MaxInLevel));
        Assert.Equal((350f, 15), (spawn.ClumpRadius, spawn.ClumpQuantity));
        Assert.Equal((0, 500, 0f, 0f), (spawn.MinPlayers, spawn.MaxPlayers, spawn.MinPlayerDistance, spawn.MaxPlayerDistance));
        Assert.Equal((43200L, 1, 0), (spawn.ExpireTicks, spawn.Probability, spawn.RelativeId));
    }

    [RequiresOriginalAssetsFact]
    public void Row80RawMatchesOriginalRecord()
    {
        var spawn = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 80);
        Assert.Equal((18, "Solar Mold Spawn", 409), (spawn.Id, spawn.Name, spawn.VehicleId));
        Assert.Equal("Solar Mold infestation reported!", spawn.Announcement);
        Assert.Equal((16512, 17136, 8000, 8000), (spawn.F(4), spawn.F(5), spawn.F(6), spawn.F(7)));
        Assert.Equal(-409, spawn.F(20));
        AssertRaw(spawn.Raw, [16512, 17136, 8000, 8000, 0, -3, 1, 48000, 48000, 1, 0, 500, 1000, 99999, 1, 1, -409, 20, 0, 0, 9999, 0, 0]);
        Assert.Throws<InvalidOperationException>(() => spawn.F(23));
    }

    [Fact]
    public void ShippedRow80MatchesDerivedCatalog()
    {
        var spawn = ShippedDefense().Spawns.Single(s => s.Id == "18");
        Assert.Equal("Solar Mold Spawn", spawn.Name);
        Assert.Equal((16512 - 48, 17136 - 48), ((int)spawn.X, (int)spawn.Y));
        Assert.Equal((8000f, 8000f), (spawn.Width, spawn.Height));
        Assert.Equal((48000 * 6, 48000 * 6), (spawn.AttemptTicks, spawn.SucceedTicks));
        Assert.Equal((1, 1, 0, 500, 1, 1, "409", true), (spawn.InitialCount, spawn.Probability, spawn.MinPlayers, spawn.MaxPlayers,
            spawn.MaxInArea, spawn.MaxInLevel, spawn.VehicleId, spawn.HostileToAll));
        Assert.Equal((1000f, 0f), (spawn.MinPlayerDistance, spawn.MaxPlayerDistance));
        Assert.Equal("Solar Mold infestation reported!", spawn.Announcement);
    }

    [RequiresOriginalAssetsFact]
    public void Row81RawMatchesOriginalRecord()
    {
        var spawn = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns.Single(r => r.Row == 81);
        Assert.Equal((19, "MoldSporeSpawn", 414), (spawn.Id, spawn.Name, spawn.VehicleId));
        Assert.Equal("", spawn.Announcement);
        Assert.Equal((0, 0, 500, 500), (spawn.F(4), spawn.F(5), spawn.F(6), spawn.F(7)));
        Assert.Equal(20, spawn.F(8));
        Assert.Equal(-414, spawn.F(20));
        AssertRaw(spawn.Raw, [0, 0, 500, 500, 20, -3, 0, 1000, 500, 1, 0, 500, 0, 99999, 20, 20, -414, 0, 0, 0, 9999, 0, 0]);
        Assert.Throws<InvalidOperationException>(() => spawn.F(23));
    }

    [Fact]
    public void ShippedRow81MatchesDerivedCatalog()
    {
        var spawn = ShippedDefense().Spawns.Single(s => s.Id == "19");
        Assert.Equal("MoldSporeSpawn", spawn.Name);
        Assert.Equal((0 - 48, 0 - 48), ((int)spawn.X, (int)spawn.Y));
        Assert.Equal((500f, 500f), (spawn.Width, spawn.Height));
        Assert.Equal((1000 * 6, 500 * 6), (spawn.AttemptTicks, spawn.SucceedTicks));
        Assert.Equal((0, 1, 0, 500, 20, 20, "414", true, 20), (spawn.InitialCount, spawn.Probability, spawn.MinPlayers, spawn.MaxPlayers,
            spawn.MaxInArea, spawn.MaxInLevel, spawn.VehicleId, spawn.HostileToAll, spawn.RelativeId));
        Assert.Equal((0f, 0f), (spawn.MinPlayerDistance, spawn.MaxPlayerDistance));
        Assert.True(string.IsNullOrEmpty(spawn.Announcement));
    }

    [RequiresOriginalAssetsFact]
    public void MoldSporeRowsAreNotDefenseSatelliteRows()
    {
        var satellites = OriginalDefenseSatellites.Load(OriginalAssets.Root!);
        Assert.All(satellites.Spawns, r => Assert.Equal(-410, r.F(20)));
        Assert.DoesNotContain(satellites.Spawns, r => r.Row is 80 or 81);
        Assert.DoesNotContain(satellites.Spawns, r => r.Id is 18 or 19);
        // OriginalSolarMoldSpawns is the only raw loader for rows 80-81.
        var mold = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!);
        Assert.Equal([80, 81], mold.Spawns.Select(r => r.Row));
        Assert.Equal([18, 19], mold.Spawns.Select(r => r.Id));
        Assert.Equal(mold.Spawns.Count, mold.Spawns.Select(r => r.Row).Distinct().Count());
        Assert.Equal(mold.Spawns.Count, mold.Spawns.Select(r => r.Id).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void RawLoadsAreRepeatable()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var first = OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Single(r => r.Row == 79);
        var second = OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Single(r => r.Row == 79);
        Assert.Equal((first.Row, first.Id, first.Name, first.Item.Id), (second.Row, second.Id, second.Name, second.Item.Id));
        Assert.Equal(first.Raw.Select(f => (f.FieldIndex, f.Value)), second.Raw.Select(f => (f.FieldIndex, f.Value)));
        var moldFirst = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns.Select(r => (r.Row, r.Id, r.Name, r.VehicleId, r.Announcement));
        var moldSecond = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!).Spawns.Select(r => (r.Row, r.Id, r.Name, r.VehicleId, r.Announcement));
        Assert.Equal(moldFirst, moldSecond);
    }

    [Fact]
    public void ShippedCatalogsLoadIdenticallyOnRepeat()
    {
        var mineralsFirst = ShippedMinerals().Spawns.Select(s => (s.Id, s.ItemId, s.X, s.Y, s.AttemptTicks, s.SucceedTicks, s.MaxInArea, s.MaxInLevel));
        var mineralsSecond = ShippedMinerals().Spawns.Select(s => (s.Id, s.ItemId, s.X, s.Y, s.AttemptTicks, s.SucceedTicks, s.MaxInArea, s.MaxInLevel));
        Assert.Equal(mineralsFirst, mineralsSecond);
        var defenseFirst = ShippedDefense().Spawns.Select(s => (s.Id, s.Name, s.X, s.Y, s.AttemptTicks, s.VehicleId, s.Announcement));
        var defenseSecond = ShippedDefense().Spawns.Select(s => (s.Id, s.Name, s.X, s.Y, s.AttemptTicks, s.VehicleId, s.Announcement));
        Assert.Equal(defenseFirst, defenseSecond);
        Assert.Equal(ShippedMinerals().Spawns.Count, ShippedMinerals().Spawns.Select(s => s.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(ShippedDefense().Spawns.Count, ShippedDefense().Spawns.Select(s => s.Id).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void AnnouncementAndNameTextIsExact()
    {
        var mold = ShippedDefense().Spawns.Single(s => s.Id == "18");
        var spore = ShippedDefense().Spawns.Single(s => s.Id == "19");
        Assert.Equal("Solar Mold Spawn", mold.Name);
        Assert.Equal("MoldSporeSpawn", spore.Name);
        Assert.NotEqual(mold.Name, spore.Name);
        Assert.Equal("Solar Mold infestation reported!", mold.Announcement);
        Assert.True(string.IsNullOrEmpty(spore.Announcement));
    }

    private static MineralSpawnDefinition Mineral(string id = "17", int quantity = 1, int attemptTicks = 18000, int maxInArea = 1, int maxInLevel = 100) =>
        new(id, "2019", quantity, 10944, 29984, 2000, 500, attemptTicks, 36000, 80, InitialCount: 1, MaxInArea: maxInArea, MaxInLevel: maxInLevel,
            ClumpRadius: 350, ClumpQuantity: 15, MinPlayers: 0, MaxPlayers: 500);

    private static readonly DefenseSatelliteDefinition GunSat = new("410", "GunSat", 500, 60, 0, 0, 0, 0, 0, 60, 1, 0, false, null);

    private static DefenseSatelliteSpawnDefinition Defense(string id = "18", int attemptTicks = 288000, int maxInArea = 1, int maxInLevel = 1) =>
        new(id, "Solar Mold Spawn", 0, 16464, 17088, 8000, 8000, attemptTicks, 288000, InitialCount: 1, Probability: 1,
            MinPlayers: 0, MaxPlayers: 500, MinPlayerDistance: 1000, MaxInArea: maxInArea, MaxInLevel: maxInLevel);

    [Fact]
    public void CatalogsRejectDuplicateSpawnIds()
    {
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Mineral(), Mineral()], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat, [Defense(), Defense()], 1));
        // Different ids, even differing only by case or prefix, stay distinct (ordinal comparison).
        var minerals = new MineralFieldCatalog([Mineral("17"), Mineral("X17"), Mineral("x17")], 1);
        Assert.Equal(3, minerals.Spawns.Count);
    }

    [Fact]
    public void CatalogsRejectInvalidSpawnValues()
    {
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Mineral(quantity: 0)], 1));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Mineral(attemptTicks: 0)], 1));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Mineral(maxInArea: -2)], 1));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Mineral(maxInLevel: -2)], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat, [Defense(attemptTicks: 0)], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat, [Defense(maxInArea: -2)], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat, [Defense(maxInLevel: -2)], 1));
    }

    [Fact]
    public void MixedLimitedAndUnlimitedSpawnsCoexist()
    {
        var minerals = new MineralFieldCatalog([Mineral("a", maxInArea: -1, maxInLevel: -1), Mineral("b", maxInArea: 1, maxInLevel: 100)], 1);
        Assert.Equal([(-1, -1), (1, 100)], minerals.Spawns.Select(s => (s.MaxInArea, s.MaxInLevel)));
        var defense = new DefenseSatelliteCatalog(GunSat, [Defense("18", maxInArea: 1, maxInLevel: 1), Defense("19", maxInArea: 20, maxInLevel: 20)], 1);
        Assert.Equal([(1, 1), (20, 20)], defense.Spawns.Select(s => (s.MaxInArea, s.MaxInLevel)));
        // Shipped data mixes them too: row 79 is 1/100 while row 54 is -1/-1, and rows 80/81 are 1/1 and 20/20.
        Assert.Contains(ShippedMinerals().Spawns, s => s.Id == "17" && s.MaxInArea == 1 && s.MaxInLevel == 100);
        Assert.Contains(ShippedMinerals().Spawns, s => s.MaxInArea == -1 && s.MaxInLevel == -1);
        Assert.Contains(ShippedDefense().Spawns, s => s.Id == "18" && s.MaxInArea == 1 && s.MaxInLevel == 1);
        Assert.Contains(ShippedDefense().Spawns, s => s.Id == "19" && s.MaxInArea == 20 && s.MaxInLevel == 20);
    }

    [Fact]
    public void CatalogsCopyInputAndExposeReadOnlySpawns()
    {
        var mineralInput = new List<MineralSpawnDefinition> { Mineral() };
        var minerals = new MineralFieldCatalog(mineralInput, 1);
        mineralInput.Clear();
        Assert.Single(minerals.Spawns);
        Assert.Throws<NotSupportedException>(() => ((System.Collections.IList)minerals.Spawns).Add(null!));
        var defenseInput = new List<DefenseSatelliteSpawnDefinition> { Defense() };
        var defense = new DefenseSatelliteCatalog(GunSat, defenseInput, 1);
        defenseInput.Clear();
        Assert.Single(defense.Spawns);
        Assert.Throws<NotSupportedException>(() => ((System.Collections.IList)defense.Spawns).Add(null!));
        var reseeded = minerals.ForWorld(7);
        Assert.Equal(1UL, minerals.Seed);
        Assert.Equal(6UL, reseeded.Seed); // 1 ^ 7
        Assert.Equal(minerals.Spawns.Select(s => s.Id), reseeded.Spawns.Select(s => s.Id));
    }

    private static string SyntheticItemRow(int id) =>
        string.Join(",", Enumerable.Repeat("0", 31).Select((field, i) => i switch
        {
            0 => "4",
            1 => "v57",
            2 => id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            3 => "\"n\"",
            4 => "\"Resources\"",
            _ => field,
        }));

    private static string SyntheticMineralRow(string version = "v23", int fieldCount = 28, int item = 2019, int id = 17)
    {
        var fields = Enumerable.Repeat("0", fieldCount).ToArray();
        fields[0] = "5";
        fields[1] = version;
        fields[2] = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        fields[3] = "\"Global Iron SpawnC\"";
        if (fieldCount > 20) fields[20] = item.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return string.Join(",", fields);
    }

    [Fact]
    public void SyntheticRow79ShapeRejectsWrongShapeAndUnknownItem()
    {
        var items = OriginalItemCatalog.FromRecords(RawRecordReader.Parse(SyntheticItemRow(2019), "t.itm"));
        var rows = OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(), "LIO/Rogue.lio"), items);
        var row = Assert.Single(rows);
        Assert.Equal((1, 17, "Global Iron SpawnC", 2019), (row.Row, row.Id, row.Name, row.Item.Id));
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(version: "v22"), "LIO/Rogue.lio"), items));
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(fieldCount: 27), "LIO/Rogue.lio"), items));
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(item: 9999), "LIO/Rogue.lio"), items));
        // Negative f[20] rows place actors (VEH 409/414), not minerals, so they are skipped rather than rejected.
        Assert.Empty(OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(item: -409), "LIO/Rogue.lio"), items));
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        // Loading the same text again gives the same row, not a duplicate.
        var again = OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(), "LIO/Rogue.lio"), items);
        Assert.Equal(rows.Select(r => (r.Row, r.Id, r.Name, r.Item.Id)), again.Select(r => (r.Row, r.Id, r.Name, r.Item.Id)));
    }
}
