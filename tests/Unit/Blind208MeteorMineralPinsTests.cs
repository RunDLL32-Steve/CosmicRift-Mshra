using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

// Blind tests for RT-F335-F340: LIO type-5 meteor/mineral pins (rows 49-54),
// written from the H-provided expected behaviour only.
public sealed class Blind208
{
    private static OriginalMeteorShowerSpawn MeteorRow(int row)
    {
        var rows = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        return rows.Single(r => r.Row == row);
    }

    private static OriginalMineralSpawn MineralRow(int row)
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        return rows.Single(r => r.Row == row);
    }

    private static void AssertRaw<T>(T row, IReadOnlyList<OriginalInt> raw, IReadOnlyDictionary<int, int> expected)
        where T : class
    {
        Assert.Equal(expected.Keys.OrderBy(k => k).ToArray(), raw.Select(r => r.FieldIndex).OrderBy(k => k).ToArray());
        foreach (var (index, value) in expected)
        {
            var actual = raw.Single(r => r.FieldIndex == index).Value;
            Assert.Equal(value, actual);
        }
        // Also exercise F(index) on the row itself where available via dynamic-free helpers below.
        _ = row;
    }

    private static void AssertMeteorRaw(OriginalMeteorShowerSpawn row, IReadOnlyDictionary<int, int> expected)
    {
        AssertRaw(row, row.Raw, expected);
        foreach (var (index, value) in expected) Assert.Equal(value, row.F(index));
    }

    private static void AssertMineralRaw(OriginalMineralSpawn row, IReadOnlyDictionary<int, int> expected)
    {
        AssertRaw(row, row.Raw, expected);
        foreach (var (index, value) in expected) Assert.Equal(value, row.F(index));
    }

    private static string Data(params string[] parts) =>
        File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static MeteorShowerSpawnDefinition ShippedMeteor(string id) =>
        MeteorShowerCatalog.FromJson(Data("hazards", "meteor_showers.json")).Spawns.Single(s => s.Id == id);

    private static MineralSpawnDefinition ShippedMineral(string id) =>
        MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json")).Spawns.Single(s => s.Id == id);

    private static readonly IReadOnlyDictionary<int, int> MeteorCommon = new Dictionary<int, int>
    {
        [8] = 0,
        [9] = -3,
        [10] = 1,
        [13] = 1,
        [14] = 0,
        [15] = 500,
        [16] = 500,
        [17] = 99999,
        [18] = -1,
        [19] = 3,
        [20] = -402,
        [21] = 0,
        [22] = 0,
        [24] = 0,
        [25] = 9999,
        [26] = 0,
        [27] = 0,
    };

    private static IReadOnlyDictionary<int, int> MeteorExpected(int x, int y, int width, int height, int f11, int f12)
    {
        var d = new Dictionary<int, int>(MeteorCommon) { [4] = x, [5] = y, [6] = width, [7] = height, [11] = f11, [12] = f12 };
        return d;
    }

    private static readonly IReadOnlyDictionary<int, int> MineralCommon = new Dictionary<int, int>
    {
        [8] = 0,
        [9] = -3,
        [10] = 1,
        [13] = 1,
        [15] = 500,
        [16] = 0,
        [17] = 99999,
        [21] = 1,
        [22] = 0,
        [26] = 350,
    };

    private static IReadOnlyDictionary<int, int> MineralExpected(
        int x, int y, int width, int height, int f11, int f12, int f14, int f18, int f19, int f20, int f24, int f25, int f27)
    {
        var d = new Dictionary<int, int>(MineralCommon)
        {
            [4] = x,
            [5] = y,
            [6] = width,
            [7] = height,
            [11] = f11,
            [12] = f12,
            [14] = f14,
            [18] = f18,
            [19] = f19,
            [20] = f20,
            [24] = f24,
            [25] = f25,
            [27] = f27,
        };
        return d;
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow49_RawTupleMatchesLio()
    {
        var row = MeteorRow(49);
        Assert.Equal(49, row.Row);
        Assert.Equal(80, row.Id);
        Assert.Equal("MeteorShowerB", row.Name);
        Assert.Equal("Meteor Shower Detected!", row.Announcement);
        AssertMeteorRaw(row, MeteorExpected(16064, 13872, 15000, 15000, 6000, 12000));
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow52_RawTupleMatchesLio()
    {
        var row = MeteorRow(52);
        Assert.Equal(52, row.Row);
        Assert.Equal(83, row.Id);
        Assert.Equal("MeteorShowerC", row.Name);
        Assert.Equal("Meteor Shower Detected!", row.Announcement);
        AssertMeteorRaw(row, MeteorExpected(16064, 13872, 15000, 15000, 3000, 6000));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow50_RawTupleMatchesLio()
    {
        var row = MineralRow(50);
        Assert.Equal(50, row.Row);
        Assert.Equal(81, row.Id);
        Assert.Equal("Global Tellerium SpawnE", row.Name);
        Assert.Equal(2003, row.Item.Id);
        Assert.Equal("Tellerium", row.Item.Name);
        AssertMineralRaw(row, MineralExpected(9248, 9648, 8000, 8000, 3000, 6000, 60, 1, 100, 2003, 0, 0, 15));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow51_RawTupleMatchesLio()
    {
        var row = MineralRow(51);
        Assert.Equal(51, row.Row);
        Assert.Equal(82, row.Id);
        Assert.Equal("Global Tellerium SpawnF", row.Name);
        Assert.Equal(2003, row.Item.Id);
        Assert.Equal("Tellerium", row.Item.Name);
        AssertMineralRaw(row, MineralExpected(19328, 11312, 8000, 8000, 1000, 7500, 60, 1, 100, 2003, 0, 0, 15));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow53_RawTupleMatchesLio()
    {
        var row = MineralRow(53);
        Assert.Equal(53, row.Row);
        Assert.Equal(84, row.Id);
        Assert.Equal("Global Krandazite SpawnB", row.Name);
        Assert.Equal(2005, row.Item.Id);
        Assert.Equal("Krandazite", row.Item.Name);
        AssertMineralRaw(row, MineralExpected(14752, 23056, 8000, 8000, 3000, 6000, 60, 1, 50, 2005, 0, 0, 10));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow54_RawTupleMatchesLio()
    {
        var row = MineralRow(54);
        Assert.Equal(54, row.Row);
        Assert.Equal(85, row.Id);
        Assert.Equal("Global Tellerium SpawnG", row.Name);
        Assert.Equal(2003, row.Item.Id);
        Assert.Equal("Tellerium", row.Item.Name);
        AssertMineralRaw(row, MineralExpected(13936, 14880, 8000, 8000, 1500, 7500, 80, -1, -1, 2003, 4, -1, 15));
    }

    [Fact]
    public void ShippedMeteor80_DerivedCentreAndTicksMatchRaw()
    {
        var s = ShippedMeteor("80");
        Assert.Equal(16016f, s.X);
        Assert.Equal(13824f, s.Y);
        Assert.Equal(15000f, s.Width);
        Assert.Equal(15000f, s.Height);
        Assert.Equal(36000, s.AttemptTicks);
        Assert.Equal(72000, s.SucceedTicks);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(500f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(-1, s.MaxInArea);
        Assert.Equal(3, s.MaxInLevel);
        Assert.Equal("Meteor Shower Detected!", s.Announcement);
    }

    [Fact]
    public void ShippedMeteor83_DerivedCentreAndTicksMatchRaw()
    {
        var s = ShippedMeteor("83");
        Assert.Equal(16016f, s.X);
        Assert.Equal(13824f, s.Y);
        Assert.Equal(15000f, s.Width);
        Assert.Equal(15000f, s.Height);
        Assert.Equal(18000, s.AttemptTicks);
        Assert.Equal(36000, s.SucceedTicks);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(500f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(-1, s.MaxInArea);
        Assert.Equal(3, s.MaxInLevel);
        Assert.Equal("Meteor Shower Detected!", s.Announcement);
    }

    [Fact]
    public void ShippedMineral81_DerivedFieldsMatchRaw()
    {
        var s = ShippedMineral("81");
        Assert.Equal("2003", s.ItemId);
        Assert.Equal(1, s.Quantity);
        Assert.Equal(9200f, s.X);
        Assert.Equal(9600f, s.Y);
        Assert.Equal(8000f, s.Width);
        Assert.Equal(8000f, s.Height);
        Assert.Equal(18000, s.AttemptTicks);
        Assert.Equal(36000, s.SucceedTicks);
        Assert.Equal(80f, s.PileRadius);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(1, s.MaxInArea);
        Assert.Equal(100, s.MaxInLevel);
        Assert.Equal(350f, s.ClumpRadius);
        Assert.Equal(15, s.ClumpQuantity);
        Assert.Equal(60, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(0f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(43200L, s.ExpireTicks);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.RelativeId);
    }

    [Fact]
    public void ShippedMineral82_DerivedFieldsMatchRaw()
    {
        var s = ShippedMineral("82");
        Assert.Equal("2003", s.ItemId);
        Assert.Equal(1, s.Quantity);
        Assert.Equal(19280f, s.X);
        Assert.Equal(11264f, s.Y);
        Assert.Equal(8000f, s.Width);
        Assert.Equal(8000f, s.Height);
        Assert.Equal(6000, s.AttemptTicks);
        Assert.Equal(45000, s.SucceedTicks);
        Assert.Equal(80f, s.PileRadius);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(1, s.MaxInArea);
        Assert.Equal(100, s.MaxInLevel);
        Assert.Equal(350f, s.ClumpRadius);
        Assert.Equal(15, s.ClumpQuantity);
        Assert.Equal(60, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(0f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(43200L, s.ExpireTicks);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.RelativeId);
    }

    [Fact]
    public void ShippedMineral84_DerivedFieldsMatchRaw()
    {
        var s = ShippedMineral("84");
        Assert.Equal("2005", s.ItemId);
        Assert.Equal(1, s.Quantity);
        Assert.Equal(14704f, s.X);
        Assert.Equal(23008f, s.Y);
        Assert.Equal(8000f, s.Width);
        Assert.Equal(8000f, s.Height);
        Assert.Equal(18000, s.AttemptTicks);
        Assert.Equal(36000, s.SucceedTicks);
        Assert.Equal(80f, s.PileRadius);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(1, s.MaxInArea);
        Assert.Equal(50, s.MaxInLevel);
        Assert.Equal(350f, s.ClumpRadius);
        Assert.Equal(10, s.ClumpQuantity);
        Assert.Equal(60, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(0f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(43200L, s.ExpireTicks);
        Assert.Equal(1, s.Probability);
        Assert.Equal(0, s.RelativeId);
    }

    [Fact]
    public void ShippedMineral85_UnlimitedDerivedFieldsMatchRaw()
    {
        var s = ShippedMineral("85");
        Assert.Equal("2003", s.ItemId);
        Assert.Equal(1, s.Quantity);
        Assert.Equal(13888f, s.X);
        Assert.Equal(14832f, s.Y);
        Assert.Equal(8000f, s.Width);
        Assert.Equal(8000f, s.Height);
        Assert.Equal(9000, s.AttemptTicks);
        Assert.Equal(45000, s.SucceedTicks);
        Assert.Equal(80f, s.PileRadius);
        Assert.Equal(1, s.InitialCount);
        Assert.Equal(-1, s.MaxInArea);
        Assert.Equal(-1, s.MaxInLevel);
        Assert.Equal(350f, s.ClumpRadius);
        Assert.Equal(15, s.ClumpQuantity);
        Assert.Equal(80, s.MinPlayers);
        Assert.Equal(500, s.MaxPlayers);
        Assert.Equal(0f, s.MinPlayerDistance);
        Assert.Equal(0f, s.MaxPlayerDistance);
        Assert.Equal(43200L, s.ExpireTicks);
        Assert.Equal(1, s.Probability);
        Assert.Equal(4, s.RelativeId);
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow54_F23IsNotExposed()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        var row = rows.Single(r => r.Row == 54);
        Assert.Equal(85, row.Id);

        Assert.Throws<InvalidOperationException>(() => row.F(23));

        Assert.Equal(4, row.F(24));
        Assert.Equal(-1, row.F(25));
        Assert.Equal(350, row.F(26));
        Assert.Equal(15, row.F(27));
        Assert.Single(rows, r => r.Row == 54 && r.Id == 85);
    }
}
