using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracle: VEH/Rogue.veh row 7 (id 407 Repair Dock) product blocks and ITM/Rogue_mp.itm rows 149-152, checked by an independent
/// Python read of the pinned files (eb1514ea) against the emulator's ComputerProduct, MultiItem and UpgradeItem layouts.
/// Skipped, never passed, without the assets.
/// </summary>
public sealed class OriginalRepairDockTests
{
    [RequiresOriginalAssetsFact]
    public void ThreeProductsResolveToMultiItemRepairsAndTheRemoveArmorUpgradeItem()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var s = OriginalRepairDock.Load(OriginalAssets.Root!, items);
        Assert.Equal(new[] { "Repair 5 Hull Points", "Repair 10 Hull Points", "Remove Armor" }, s.Select(x => x.Name));
        Assert.Equal(new[] { 253, 267, 281 }, s.Select(x => x.FirstFieldIndex));
        Assert.Equal(new[] { 39, 40, 41 }, s.Select(x => x.ProductId.Value));
        Assert.Equal(new[] { "Minor Repair", "Major Repair", "Remove Armor" }, s.Select(x => x.Product.Name));
        Assert.Equal(new[] { 1, 1, 15 }, s.Select(x => x.Product.RecordType));
        Assert.All(s, x => Assert.Equal((1, 150, 0), (x.Quantity.Value, x.Time.Value, x.NeededItemId.Value)));
        Assert.Equal(new[] { 10, 20, 100 }, s.Select(x => x.Cost.Value));
        Assert.Equal(new[] { 5, 10, 0 }, s.Select(x => x.HullPoints));
        Assert.Equal(new[] { 37, 38, 23, 5, 4, 24, 6, 13, 16 }, s[2].RemovesItemIds);
        Assert.Equal(42, s[2].ReplacementItemId);
        Assert.Equal("ArmorRemoveHack", items.ById(42).Name);
        Assert.All(s[2].RemovesItemIds, id => Assert.Equal(OriginalArmor.ArmorCategory, items.ById(id).Category));
    }
}
