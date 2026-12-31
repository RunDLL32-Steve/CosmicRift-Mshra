using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Raw-record pins for RT-F227-RT-F232: ITM/Rogue_mp.itm rows 157-162 (file line numbers = row numbers).
/// Every value is read raw through <see cref="OriginalItemCatalog.Load"/> / <see cref="OriginalItemCatalog.ById"/> /
/// <see cref="RawRecord.Value"/>: no scaling, defaulting or renaming. Operational meaning is deliberately not
/// asserted: no production reader implements the Repulsor Mine (1079) or Orion Booster (1080) effects, and
/// Full Repair's f[33] is only exposed raw by <c>OriginalRepairItems</c> (no unit attached there) and read as
/// hull points by <c>OriginalRepairDock</c> — neither reading is asserted here, so the RT-F227-RT-F232 boxes
/// stay open. Tests are Skipped, never passed, without the pinned assets.
/// </summary>
public sealed class OriginalItemRows157To162Tests
{
    private static readonly Lazy<OriginalItemCatalog> Catalog = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    // (row, record type f[0], id f[2], name f[3], category f[4], logic f[5], mass f[7], buy f[8], sell f[15], field count)
    public static TheoryData<int, int, int, string, string, string, int, int, int, int> Rows => new()
    {
        { 157, 8, 3017, "Dual Rocket Pods", "Rocket/Missile Systems", "8|15|16|4", 0, 5000, 4500, 109 },
        { 158, 6, 1077, "Rocket Pod", "Rocket/Missile Systems", "5|4|11|8|15|16", 0, 3000, 3000, 227 },
        { 159, 4, 2018, "Rocket Pod Ammo", "Ammo-Rocket/Missile", "", 0, 30, 15, 31 },
        { 160, 6, 1079, "Repulsor Mine", "Defensive Weapons", "!%1", 0, 35, 35, 227 },
        { 161, 6, 1080, "Orion Booster", "Defensive Weapons", "!%1", 0, 0, -1, 227 },
        { 162, 1, 43, "Full Repair", "Resources", "", 0, 0, 0, 53 },
    };

    [RequiresOriginalAssetsTheory]
    [MemberData(nameof(Rows))]
    public void RowPinsRawIdentityLogicCostsAndFieldCount(
        int row, int recordType, int id, string name, string category, string logic,
        int mass, int buy, int sell, int fieldCount)
    {
        var item = Catalog.Value.ById(id);
        Assert.Equal(row, item.RowNumber);
        Assert.Equal(recordType, item.RecordType);
        Assert.Equal(id, item.Id);
        Assert.Equal(name, item.Name);
        Assert.Equal(category, item.Category);
        Assert.Equal(logic, item.Record.Value(5));
        Assert.Equal((7, mass), (item.Mass.FieldIndex, item.Mass.Value));
        Assert.Equal((8, buy), (item.Buy.FieldIndex, item.Buy.Value));
        Assert.Equal((15, sell), (item.Sell.FieldIndex, item.Sell.Value));
        Assert.Equal(fieldCount, item.Record.FieldCount);
        Assert.Equal(fieldCount, item.Record.Fields.Count);
        Assert.Equal(sell < 0, item.Sell.IsNegativeSentinel);
    }

    [RequiresOriginalAssetsFact]
    public void Rows157To162AreExactlySixDistinctIdsInFileOrder()
    {
        var rows = Catalog.Value.Items.Where(i => i.RowNumber is >= 157 and <= 162).ToList();
        Assert.Equal([157, 158, 159, 160, 161, 162], rows.Select(i => i.RowNumber));
        Assert.Equal([3017, 1077, 2018, 1079, 1080, 43], rows.Select(i => i.Id));
        Assert.Equal(6, rows.Select(i => i.Id).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void ReloadingReturnsTheSameRawValues()
    {
        var reloaded = OriginalItemCatalog.Load(OriginalAssets.Root!);
        foreach (var row in Rows)
        {
            var first = Catalog.Value.ById((int)row[2]!);
            var second = reloaded.ById((int)row[2]!);
            Assert.Equal(
                (first.RowNumber, first.RecordType, first.Id, first.Name, first.Category,
                 first.Record.Value(5), first.Mass.Value, first.Buy.Value, first.Sell.Value, first.Record.FieldCount),
                (second.RowNumber, second.RecordType, second.Id, second.Name, second.Category,
                 second.Record.Value(5), second.Mass.Value, second.Buy.Value, second.Sell.Value, second.Record.FieldCount));
        }
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsKeyNotFound()
    {
        foreach (var id in new[] { 0, -1, 999999 })
            Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(id));
    }
}
