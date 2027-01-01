using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind226By7747321b
{
    [RequiresOriginalAssetsFact]
    public void ById66ThrowsKeyNotFoundDropItem66()
    {
        var catalog = OriginalItemCatalog.Load(OriginalAssets.Root!);

        Assert.Throws<KeyNotFoundException>(() => catalog.ById(66));
        Assert.Equal(200, catalog.Items.Count);
        Assert.DoesNotContain(catalog.Items, i => i.Id == 66);
    }

    [RequiresOriginalAssetsFact]
    public void CatalogHas200ItemsAndNoId66DropItem66()
    {
        var catalog = OriginalItemCatalog.Load(OriginalAssets.Root!);

        Assert.Equal(200, catalog.Items.Count);
        Assert.DoesNotContain(catalog.Items, i => i.Id == 66);
    }

    [RequiresOriginalAssetsFact]
    public void ManufactoryRows425To427CarryDropItem66DropItem66()
    {
        var rows = OriginalComputerRecord.All(OriginalVehicleCatalog.Load(OriginalAssets.Root!));
        var manufactory = rows.Where(r => r.Id is 425 or 426 or 427).OrderBy(r => r.Id).ToArray();

        Assert.Equal(
            new[]
            {
                (425, "Manufactory - Missile", 66, 1),
                (426, "Manufactory - Munitions", 66, 1),
                (427, "Manufactory - Defense", 66, 1),
            },
            manufactory.Select(r => (r.Id, r.Name, r.DropItemId.Value, r.DropItemQuantity.Value)));
        foreach (var row in manufactory)
        {
            Assert.Equal(5, row.Vehicle.RecordType);
            Assert.Equal("v53", row.Record.VersionToken);
            Assert.Equal(477, row.Record.FieldCount);
        }
    }

    [RequiresOriginalAssetsFact]
    public void All17RowsPositiveDropsAreOnly66And2008DropItem66()
    {
        var rows = OriginalComputerRecord.All(OriginalVehicleCatalog.Load(OriginalAssets.Root!));

        Assert.Equal(
            new[] { 400, 401, 402, 403, 404, 405, 407, 408, 409, 410, 411, 412, 413, 414, 425, 426, 427 },
            rows.Select(r => r.Id));
        Assert.Equal(new[] { 66, 2008 }, rows.Where(r => r.DropItemId.Value > 0)
            .Select(r => r.DropItemId.Value).Distinct().OrderBy(v => v));

        Assert.Equal(new[] { 425, 426, 427 },
            rows.Where(r => r.DropItemId.Value == 66).Select(r => r.Id).OrderBy(id => id));
        Assert.All(rows.Where(r => r.DropItemId.Value == 66), r => Assert.Equal(1, r.DropItemQuantity.Value));

        Assert.Equal(new[] { 401, 403, 405, 410, 411, 413, 414 },
            rows.Where(r => r.DropItemId.Value == 2008).Select(r => r.Id).OrderBy(id => id));
        Assert.All(rows.Where(r => r.DropItemId.Value == 2008), r => Assert.Equal(1, r.DropItemQuantity.Value));

        foreach (var id in new[] { 400, 402, 404, 407, 408, 409, 412 })
        {
            var row = rows.Single(r => r.Id == id);
            Assert.Equal(0, row.DropItemId.Value);
            Assert.Equal(0, row.DropItemQuantity.Value);
        }
        Assert.Equal(17, rows.Count);
    }
}
