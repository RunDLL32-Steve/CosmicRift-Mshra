using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Raw-record pins for RT-F263-RT-F268: ITM/Rogue_mp.itm rows 195-200 (file line numbers = row numbers).
/// Every value is read raw through <see cref="OriginalItemCatalog.Load"/> / <see cref="OriginalItemCatalog.ById"/>
/// / <see cref="RawRecord.Value"/>: no scaling, defaulting or renaming. No operational effect is asserted:
/// Hyper AfterBurners thrust, manufactory production, Nanobot Control System repair and DeathRay v2 firing
/// are all left open, and f[5] is preserved raw without decoding. Tests are Skipped, never passed, without
/// the pinned assets.
/// </summary>
public sealed class OriginalItemRows195To200Tests
{
    private static readonly Lazy<OriginalItemCatalog> Catalog = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    // (row, record type f[0], id f[2], name f[3], category f[4], logic f[5], mass f[7], buy f[8], sell f[15], field count)
    public static TheoryData<int, int, int, string, string, string, int, int, int, int> Rows => new()
    {
        { 195, 13, 63, "Hyper AfterBurners", "Engine Mods", "15|1|10", 0, 7500, 5000, 137 },
        { 196, 7, 83, "Missile Manufactory", "Equipment", "", 12000, 1200, 500, 94 },
        { 197, 7, 84, "Munitions Manufactory", "Equipment", "!1&!2&!3&!4&!5&!6&!8&!9&!10&!11&!15&!16", 12000, 1000, 500, 94 },
        { 198, 7, 85, "Defense Manufactory", "Equipment", "", 12000, 750, 200, 94 },
        { 199, 4, 2023, "Nanobot Control System", "Computer Mods", "", 0, 5000, 2500, 31 },
        { 200, 6, 1089, "DeathRay v2", "SpecialEffects", "!%1", 1000, 0, -1, 227 },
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
        Assert.Equal("v57", item.Record.VersionToken);
        Assert.Equal("ITM/Rogue_mp.itm", item.Record.SourceFile);
        Assert.Equal(logic, item.Record.Value(5));
        Assert.Equal((7, mass), (item.Mass.FieldIndex, item.Mass.Value));
        Assert.Equal((8, buy), (item.Buy.FieldIndex, item.Buy.Value));
        Assert.Equal((15, sell), (item.Sell.FieldIndex, item.Sell.Value));
        Assert.Equal(fieldCount, item.Record.FieldCount);
        Assert.Equal(fieldCount, item.Record.Fields.Count);
        Assert.Equal(sell < 0, item.Sell.IsNegativeSentinel);
    }

    [RequiresOriginalAssetsFact]
    public void Rows195To200AreExactlySixDistinctIdsInFileOrder()
    {
        var rows = Catalog.Value.Items.Where(i => i.RowNumber is >= 195 and <= 200).ToList();
        Assert.Equal([195, 196, 197, 198, 199, 200], rows.Select(i => i.RowNumber));
        Assert.Equal([63, 83, 84, 85, 2023, 1089], rows.Select(i => i.Id));
        Assert.Equal(6, rows.Select(i => i.Id).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void PinnedRowsMixEmptyAndNonEmptyF5AndSentinelSell()
    {
        var logic = Rows.Select(r => (string)r[5]!).ToList();
        Assert.Equal(3, logic.Count(v => v.Length == 0));
        Assert.Equal(3, logic.Count(v => v.Length > 0));
        var sells = Rows.Select(r => (int)r[8]!).ToList();
        Assert.Equal([-1], sells.Where(s => s < 0));
        Assert.Equal(5, sells.Count(s => s >= 0));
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
    public void RepeatedByIdReturnsTheSameInstance()
    {
        foreach (var row in Rows)
        {
            var id = (int)row[2]!;
            Assert.Same(Catalog.Value.ById(id), Catalog.Value.ById(id));
        }
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsKeyNotFoundAndPriorValidResultUnchanged()
    {
        var before = Catalog.Value.ById(1089);
        var beforeTuple = (before.RowNumber, before.RecordType, before.Id, before.Name, before.Category,
            before.Record.Value(5), before.Mass.Value, before.Buy.Value, before.Sell.Value, before.Record.FieldCount);
        foreach (var id in new[] { 0, -1, 999999 })
            Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(id));
        var after = Catalog.Value.ById(1089);
        Assert.Same(before, after);
        Assert.Equal(beforeTuple, (after.RowNumber, after.RecordType, after.Id, after.Name, after.Category,
            after.Record.Value(5), after.Mass.Value, after.Buy.Value, after.Sell.Value, after.Record.FieldCount));
    }
}
