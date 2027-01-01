using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind226By7747321b2
{
    [RequiresOriginalAssetsFact]
    public void Drop2008ResolvesToWreckageUnlike66DropItem66()
    {
        var catalog = OriginalItemCatalog.Load(OriginalAssets.Root!);

        var wreckage = catalog.ById(2008);
        Assert.Equal(2008, wreckage.Id);
        Assert.NotEqual(66, wreckage.Id);
        Assert.Equal("Wreckage", wreckage.Name);
        Assert.Equal(87, wreckage.RowNumber);
        Assert.Equal(4, wreckage.RecordType);
        Assert.Equal("Resources", wreckage.Category);
        Assert.Throws<KeyNotFoundException>(() => catalog.ById(66));
        Assert.Equal(200, catalog.Items.Count);
    }

    [RequiresOriginalAssetsFact]
    public void ManufactoryDropFieldsAreRawF68AndF69DropItem66()
    {
        var rows = OriginalComputerRecord.All(OriginalVehicleCatalog.Load(OriginalAssets.Root!));

        foreach (var id in new[] { 425, 426, 427 })
        {
            var row = rows.Single(r => r.Id == id);
            Assert.Equal(68, row.DropItemId.FieldIndex);
            Assert.Equal(66, row.DropItemId.Value);
            Assert.Equal(69, row.DropItemQuantity.FieldIndex);
            Assert.Equal(1, row.DropItemQuantity.Value);
            Assert.Equal((68, 66), (row.Int(68).FieldIndex, row.Int(68).Value));
            Assert.Equal((69, 1), (row.Int(69).FieldIndex, row.Int(69).Value));
        }
    }

    [RequiresOriginalAssetsFact]
    public void ReloadReproducesDropItem66AbsenceAndRowsDropItem66()
    {
        var firstItems = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var firstRows = OriginalComputerRecord.All(OriginalVehicleCatalog.Load(OriginalAssets.Root!));

        var secondItems = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var secondRows = OriginalComputerRecord.All(OriginalVehicleCatalog.Load(OriginalAssets.Root!));

        Assert.NotSame(firstItems, secondItems);
        Assert.NotSame(firstRows, secondRows);

        Assert.Equal(200, secondItems.Items.Count);
        Assert.Throws<KeyNotFoundException>(() => secondItems.ById(66));
        Assert.Equal(17, secondRows.Count);
        foreach (var id in new[] { 425, 426, 427 })
        {
            var row = secondRows.Single(r => r.Id == id);
            Assert.Equal(66, row.DropItemId.Value);
            Assert.Equal(1, row.DropItemQuantity.Value);
        }

        Assert.Equal(200, firstItems.Items.Count);
        Assert.Throws<KeyNotFoundException>(() => firstItems.ById(66));
        foreach (var id in new[] { 425, 426, 427 })
        {
            var row = firstRows.Single(r => r.Id == id);
            Assert.Equal(66, row.DropItemId.Value);
            Assert.Equal(1, row.DropItemQuantity.Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Valid2008LookupUnaffectedByInvalid66LookupDropItem66()
    {
        var catalog = OriginalItemCatalog.Load(OriginalAssets.Root!);

        var first = catalog.ById(2008);
        Assert.Equal((2008, "Wreckage", 87), (first.Id, first.Name, first.RowNumber));

        Assert.Throws<KeyNotFoundException>(() => catalog.ById(66));

        var second = catalog.ById(2008);
        Assert.Equal((2008, "Wreckage", 87), (second.Id, second.Name, second.RowNumber));
        Assert.Equal(200, catalog.Items.Count);
        Assert.DoesNotContain(catalog.Items, i => i.Id == 66);
    }
}
