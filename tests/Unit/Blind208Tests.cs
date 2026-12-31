using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// Blind independent tests for PR 252 (RT-F335-F340): LIO type-5 meteor/mineral rows 49-54,
/// raw tuples from the hash-pinned originals and the derived shipped catalog entries.
/// </summary>
public sealed class Blind208
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static void AssertMeteorRaw(OriginalMeteorShowerSpawn row, int expectedRow, int expectedId, string expectedName,
        int f11, int f12)
    {
        Assert.Equal(expectedRow, row.Row);
        Assert.Equal(expectedId, row.Id);
        Assert.Equal(expectedName, row.Name);
        Assert.Equal("Meteor Shower Detected!", row.Announcement);
        Assert.Equal(16064, row.F(4));
        Assert.Equal(13872, row.F(5));
        Assert.Equal(15000, row.F(6));
        Assert.Equal(15000, row.F(7));
        Assert.Equal(0, row.F(8));
        Assert.Equal(-3, row.F(9));
        Assert.Equal(1, row.F(10));
        Assert.Equal(f11, row.F(11));
        Assert.Equal(f12, row.F(12));
        Assert.Equal(1, row.F(13));
        Assert.Equal(0, row.F(14));
        Assert.Equal(500, row.F(15));
        Assert.Equal(500, row.F(16));
        Assert.Equal(99999, row.F(17));
        Assert.Equal(-1, row.F(18));
        Assert.Equal(3, row.F(19));
        Assert.Equal(-402, row.F(20));
        Assert.Equal(0, row.F(21));
        Assert.Equal(0, row.F(22));
        Assert.Equal(0, row.F(24));
        Assert.Equal(9999, row.F(25));
        Assert.Equal(0, row.F(26));
        Assert.Equal(0, row.F(27));
    }

    private static void AssertMineralRaw(OriginalMineralSpawn row, int expectedRow, int expectedId, string expectedName,
        int itemId, string itemName, int f4, int f5, int f11, int f12, int f14, int f18, int f19, int f20,
        int f24, int f25, int f27)
    {
        Assert.Equal(expectedRow, row.Row);
        Assert.Equal(expectedId, row.Id);
        Assert.Equal(expectedName, row.Name);
        Assert.Equal(itemId, row.Item.Id);
        Assert.Equal(itemName, row.Item.Name);
        Assert.Equal(f4, row.F(4));
        Assert.Equal(f5, row.F(5));
        Assert.Equal(8000, row.F(6));
        Assert.Equal(8000, row.F(7));
        Assert.Equal(0, row.F(8));
        Assert.Equal(-3, row.F(9));
        Assert.Equal(1, row.F(10));
        Assert.Equal(f11, row.F(11));
        Assert.Equal(f12, row.F(12));
        Assert.Equal(1, row.F(13));
        Assert.Equal(f14, row.F(14));
        Assert.Equal(500, row.F(15));
        Assert.Equal(0, row.F(16));
        Assert.Equal(99999, row.F(17));
        Assert.Equal(f18, row.F(18));
        Assert.Equal(f19, row.F(19));
        Assert.Equal(f20, row.F(20));
        Assert.Equal(1, row.F(21));
        Assert.Equal(0, row.F(22));
        Assert.Equal(f24, row.F(24));
        Assert.Equal(f25, row.F(25));
        Assert.Equal(350, row.F(26));
        Assert.Equal(f27, row.F(27));
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow49_RawTupleMatchesLio()
    {
        var rows = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        AssertMeteorRaw(rows.Single(r => r.Row == 49), 49, 80, "MeteorShowerB", 6000, 12000);
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow52_RawTupleMatchesLio()
    {
        var rows = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        AssertMeteorRaw(rows.Single(r => r.Row == 52), 52, 83, "MeteorShowerC", 3000, 6000);
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow50_RawTupleMatchesLio()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        AssertMineralRaw(rows.Single(r => r.Row == 50), 50, 81, "Global Tellerium SpawnE", 2003, "Tellerium",
            9248, 9648, 3000, 6000, 60, 1, 100, 2003, 0, 0, 15);
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow51_RawTupleMatchesLio()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        AssertMineralRaw(rows.Single(r => r.Row == 51), 51, 82, "Global Tellerium SpawnF", 2003, "Tellerium",
            19328, 11312, 1000, 7500, 60, 1, 100, 2003, 0, 0, 15);
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow53_RawTupleMatchesLio()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        AssertMineralRaw(rows.Single(r => r.Row == 53), 53, 84, "Global Krandazite SpawnB", 2005, "Krandazite",
            14752, 23056, 3000, 6000, 60, 1, 50, 2005, 0, 0, 10);
    }

    [RequiresOriginalAssetsFact]
    public void MineralRow54_RawTupleMatchesLio()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        AssertMineralRaw(rows.Single(r => r.Row == 54), 54, 85, "Global Tellerium SpawnG", 2003, "Tellerium",
            13936, 14880, 1500, 7500, 80, -1, -1, 2003, 4, -1, 15);
    }

    [Fact]
    public void ShippedMeteor80_DerivedCentreAndTicksMatchRaw()
    {
        var catalog = MeteorShowerCatalog.FromJson(Data("hazards", "meteor_showers.json"));
        var s = catalog.Spawns.Single(x => x.Id == "80");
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
        var catalog = MeteorShowerCatalog.FromJson(Data("hazards", "meteor_showers.json"));
        var s = catalog.Spawns.Single(x => x.Id == "83");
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
        var catalog = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var s = catalog.Spawns.Single(x => x.Id == "81");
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
        var catalog = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var s = catalog.Spawns.Single(x => x.Id == "82");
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
        var catalog = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var s = catalog.Spawns.Single(x => x.Id == "84");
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
        var catalog = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var s = catalog.Spawns.Single(x => x.Id == "85");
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
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        Assert.Equal(4, row.F(24));
        Assert.Equal(-1, row.F(25));
        Assert.Equal(350, row.F(26));
        Assert.Equal(15, row.F(27));
        Assert.Equal(85, row.Id);
        Assert.Single(rows, r => r.Row == 54);
    }
}
