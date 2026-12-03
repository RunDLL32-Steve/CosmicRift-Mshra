namespace RogueTrader.OriginalData;

/// <summary>
/// Raw view of an original type 13 item for RT-F048/RT-F032, read with the InfantryOnline emulator's UtilityItem layout
/// (<c>dotnetcore/Assets/Itm/ItmInfo.UtilityItem.cs</c> and <c>Docs/Itm/Utility.txt</c> at bb97579, both 0-based here): f[31]
/// Max Slotted, f[32] Max Slotted Category Code, f[33] Extra Capacity, f[34] Recharge Rate, f[42] Vehicle Top Speed, f[43]
/// Vehicle Hyper Top Speed, f[44] Vehicle Thrust, f[45] Vehicle Rotate, f[131..135] Normal/Stop Weight and Strafe/Forward/
/// Reverse Thrust. The names agree with every pinned description: the boosters' f[42]/f[43] ("Top Speed and HyperThrust"), the
/// Maneuver Thrusters' f[45] ("rotation speed"), the Reaction Thrusters' f[44] ("basic thrust rate"), the Capacitors' f[33]
/// ("energy capacity") and the Chargers' f[34] ("energy recharge rate"). The emulator stores these fields but never applies
/// them (the native client did), so their units are not in the emulator.
/// </summary>
public sealed class OriginalUtilityItem
{
    public const int RecordType = 13;
    public const int FieldCount = 137;
    public const int MaxSlottedField = 31;
    public const int MaxSlottedCategoryField = 32;
    public const int ExtraCapacityField = 33;
    public const int RechargeRateField = 34;
    public const int VehicleTopSpeedField = 42;
    public const int VehicleHyperTopSpeedField = 43;
    public const int VehicleThrustField = 44;
    public const int VehicleRotateField = 45;
    public const int NormalWeightField = 131;
    public const int ReverseThrustField = 135;

    private OriginalUtilityItem(OriginalItem item) => Item = item;

    public OriginalItem Item { get; }
    public OriginalInt MaxSlotted => Item.Record.Int(MaxSlottedField);
    public OriginalInt MaxSlottedCategoryCode => Item.Record.Int(MaxSlottedCategoryField);
    /// <summary>f[33] Extra Capacity: added energy capacity (Capacitors, Advanced Moltor Core).</summary>
    public OriginalInt ExtraCapacity => Item.Record.Int(ExtraCapacityField);
    /// <summary>f[34] Recharge Rate: added energy recharge (Chargers; negative for the boosters' "energy cost").</summary>
    public OriginalInt RechargeRate => Item.Record.Int(RechargeRateField);
    public OriginalInt VehicleTopSpeed => Item.Record.Int(VehicleTopSpeedField);
    public OriginalInt VehicleHyperTopSpeed => Item.Record.Int(VehicleHyperTopSpeedField);
    public OriginalInt VehicleThrust => Item.Record.Int(VehicleThrustField);
    public OriginalInt VehicleRotate => Item.Record.Int(VehicleRotateField);
    /// <summary>f[131..135] Normal Weight, Stop Weight, Strafe, Forward and Reverse Thrust (0 in every pinned row).</summary>
    public IReadOnlyList<OriginalInt> WeightAndThrust => Item.Record.Ints(NormalWeightField, ReverseThrustField - NormalWeightField + 1);

    public static bool TryOf(OriginalItem item, out OriginalUtilityItem? view)
    {
        ArgumentNullException.ThrowIfNull(item);
        var ok = item.RecordType == RecordType && item.Record.FieldCount == FieldCount;
        view = ok ? new OriginalUtilityItem(item) : null;
        return ok;
    }

    /// <summary>Every type 13 row in file order.</summary>
    public static IReadOnlyList<OriginalUtilityItem> All(OriginalItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var list = new List<OriginalUtilityItem>();
        foreach (var i in catalog.Items)
            if (TryOf(i, out var u)) list.Add(u!);
        return list;
    }
}
