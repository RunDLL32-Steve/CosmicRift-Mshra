using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Blind verification of VEH rows 1-6 (type-5 computer rows): each row's raw f[6]/f[7]
/// values, identity fields and field count, read from the original assets. Asset tests
/// skip when assets are unavailable; the synthetic test always runs.
/// </summary>
public sealed class BlindVehComputerRows1To6Tests
{
    private static void AssertRow(int id, int rowNumber, string name, int f6, int f7)
    {
        var row = OriginalVehicleCatalog.Load(OriginalAssets.Root!).ById(id);
        Assert.Equal(rowNumber, row.RowNumber);
        Assert.Equal(5, row.RecordType);
        Assert.Equal(id, row.Id);
        Assert.Equal(name, row.Name);
        Assert.Equal("v53", row.VersionToken);
        Assert.Equal(477, row.FieldCount);
        Assert.True(row.IsComputer);
        var int6 = row.Int(6);
        Assert.Equal(6, int6.FieldIndex);
        Assert.Equal(f6, int6.Value);
        var int7 = row.Int(7);
        Assert.Equal(7, int7.FieldIndex);
        Assert.Equal(f7, int7.Value);
    }

    [RequiresOriginalAssetsFact]
    public void Row1RefineryPinsF6F7() => AssertRow(400, 1, "Refinery", 500, 0);

    [RequiresOriginalAssetsFact]
    public void Row2NullDeathOrbPinsF6F7() => AssertRow(401, 2, "Null Death Orb", 500, 0);

    [RequiresOriginalAssetsFact]
    public void Row3MeteorShowerPinsF6F7() => AssertRow(402, 3, "MeteorShower", 50, 100000);

    [RequiresOriginalAssetsFact]
    public void Row4PirateStationPinsF6F7() => AssertRow(403, 4, "PirateStation", 300, 0);

    [RequiresOriginalAssetsFact]
    public void Row5TradingOutpostPinsF6F7() => AssertRow(404, 5, "Trading Outpost", 500, 0);

    [RequiresOriginalAssetsFact]
    public void Row6NullKillStationPinsF6F7() => AssertRow(405, 6, "Null Kill Station", 500, 0);

    [RequiresOriginalAssetsFact]
    public void Rows1To6AreTheFirstSixComputerRowsInOrder()
    {
        var firstSix = OriginalVehicleCatalog.Load(OriginalAssets.Root!).Computers.Take(6).ToList();
        Assert.Equal(6, firstSix.Count);
        var expected = new[]
        {
            (1, 400), (2, 401), (3, 402), (4, 403), (5, 404), (6, 405),
        };
        Assert.Equal(expected, firstSix.Select(r => (r.RowNumber, r.Id)).ToArray());
    }

    [RequiresOriginalAssetsFact]
    public void MissingId406ThrowsAndLeavesCatalogUnchanged()
    {
        var catalog = OriginalVehicleCatalog.Load(OriginalAssets.Root!);
        Assert.Throws<KeyNotFoundException>(() => catalog.ById(406));
        Assert.Equal(30, catalog.All.Count);
        var row = catalog.ById(405);
        Assert.Equal(6, row.RowNumber);
        Assert.Equal(500, row.Int(6).Value);
        Assert.Equal(0, row.Int(7).Value);
    }

    [Fact]
    public void SyntheticMixedValidF6AndInvalidF7KeepsF6AndThrowsOnF7()
    {
        var records = RawRecordReader.Parse(
            "5,v53,900,\"Synthetic\",,desc,500,x", "VEH/test.veh");
        var catalog = OriginalVehicleCatalog.FromRecords(records);
        var row = catalog.ById(900);
        Assert.Equal(8, row.FieldCount);
        var int6 = row.Int(6);
        Assert.Equal(6, int6.FieldIndex);
        Assert.Equal(500, int6.Value);
        Assert.Throws<OriginalDataFormatException>(() => row.Int(7));
    }

    [RequiresOriginalAssetsFact]
    public void ReloadingReturnsIdenticalRow3Pins()
    {
        var first = OriginalVehicleCatalog.Load(OriginalAssets.Root!);
        var second = OriginalVehicleCatalog.Load(OriginalAssets.Root!);

        static (int, int, int, string, string, int, int, int) Pin(OriginalVehicleCatalog c)
        {
            var r = c.ById(402);
            return (r.RowNumber, r.RecordType, r.Id, r.Name, r.VersionToken, r.FieldCount, r.Int(6).Value, r.Int(7).Value);
        }

        var expected = (3, 5, 402, "MeteorShower", "v53", 477, 50, 100000);
        Assert.Equal(expected, Pin(first));
        Assert.Equal(expected, Pin(second));
        Assert.Equal(expected, Pin(first));
    }
}
