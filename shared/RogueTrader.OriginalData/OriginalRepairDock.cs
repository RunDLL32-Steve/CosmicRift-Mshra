namespace RogueTrader.OriginalData;

/// <summary>
/// One ComputerProduct block of the Repair Dock (VEH Rogue.veh row 7, id 407) for RT-F047, read with the emulator's layout
/// (<see cref="VehComputerFields"/>): f+0 title, f+1 ProductToCreate, f+2 Quantity, f+4 Time (x 10 ms), f+5/f+6 the item and
/// quantity needed (none), f+7 Cost in credits. The product is either a type 1 MultiItem whose f[33] Health is the hull points
/// restored (Minor Repair 39, Major Repair 40) or the type 15 UpgradeItem Remove Armor (41), whose (input, output) pairs from
/// f[31] swap the first armour the pilot holds for the empty ArmorRemoveHack (42) (emulator Player.applyUpgradeItem).
/// </summary>
public sealed record OriginalRepairService(
    string Name,
    int FirstFieldIndex,
    OriginalInt ProductId,
    OriginalInt Quantity,
    OriginalInt Time,
    OriginalInt NeededItemId,
    OriginalInt Cost,
    OriginalItem Product)
{
    /// <summary>MultiItem f[33] Health: hull points restored per product; 0 for an UpgradeItem.</summary>
    public int HullPoints => Product.RecordType == OriginalRepairDock.MultiItemType ? Product.Record.Int(OriginalRepairDock.HealthField).Value : 0;

    /// <summary>For an UpgradeItem, the input item ids of its non-empty (input, output) pairs, in record order; empty otherwise.</summary>
    public IReadOnlyList<int> RemovesItemIds { get; init; } = [];

    /// <summary>For an UpgradeItem, the one output every pair swaps its input for (ArmorRemoveHack 42); 0 otherwise.</summary>
    public int ReplacementItemId { get; init; }
}

public static class OriginalRepairDock
{
    public const int VehicleId = 407;
    public const int ServiceCount = 3;
    public const int MultiItemType = 1;
    public const int UpgradeItemType = 15;
    /// <summary>MultiItem f[33] Health (emulator ItmInfo.MultiItem: f[31] Cash, f[32] Energy, f[33] Health, f[34] Repair).</summary>
    public const int HealthField = 33;
    /// <summary>UpgradeItem pairs: 15 (inputID, outputID) pairs from f[31] (emulator ItmInfo.UpgradeItem).</summary>
    public const int UpgradeFirstField = 31;
    public const int UpgradePairCount = 15;

    public static IReadOnlyList<OriginalRepairService> Load(string assetsRoot, OriginalItemCatalog items)
    {
        var veh = AssetIntegrity.ReadVerified(assetsRoot, PinnedAssets.Veh);
        return FromRecords(RawRecordReader.Parse(veh, PinnedAssets.Veh.RelativePath), items);
    }

    public static IReadOnlyList<OriginalRepairService> FromRecords(IReadOnlyList<RawRecord> vehRecords, OriginalItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var rows = vehRecords.Where(v => v.FieldCount > 2 && v.Value(2) == VehicleId.ToString()).ToList();
        if (rows.Count != 1) throw new OriginalDataException($"VEH id {VehicleId} matches {rows.Count} rows, expected exactly one.");
        var r = rows[0];
        var list = new List<OriginalRepairService>();
        for (var k = 0; k < VehComputerFields.ProductCount; k++)
        {
            var f = OriginalTradingPost.FirstRecipeField + k * OriginalTradingPost.RecipeStride;
            var product = r.Int(f + VehComputerFields.ProductToCreate);
            if (product.Value == 0) continue;
            var item = items.ById(product.Value);
            var service = new OriginalRepairService(r.Value(f).Trim('"'), f, product, r.Int(f + VehComputerFields.ProductQuantity),
                r.Int(f + VehComputerFields.ProductTime), r.Int(f + VehComputerFields.ProductPlayerItemNeededId), r.Int(f + VehComputerFields.ProductCost), item);
            if (item.RecordType == UpgradeItemType)
            {
                var pairs = Enumerable.Range(0, UpgradePairCount)
                    .Select(i => (In: item.Record.Int(UpgradeFirstField + 2 * i).Value, Out: item.Record.Int(UpgradeFirstField + 2 * i + 1).Value))
                    .Where(p => p.In != 0 || p.Out != 0).ToList();
                var outputs = pairs.Select(p => p.Out).Distinct().ToList();
                if (pairs.Any(p => p.In == 0) || outputs.Count != 1)
                    throw new OriginalDataException($"UpgradeItem {item.Id} must swap each input for one shared output.");
                service = service with { RemovesItemIds = pairs.Select(p => p.In).ToList(), ReplacementItemId = outputs[0] };
            }
            else if (item.RecordType != MultiItemType)
                throw new OriginalDataException($"Repair Dock product {item.Id} is type {item.RecordType}, expected a MultiItem or an UpgradeItem.");
            list.Add(service);
        }
        if (list.Count != ServiceCount) throw new OriginalDataException($"VEH id {VehicleId} has {list.Count} products, expected {ServiceCount}.");
        return list;
    }
}
