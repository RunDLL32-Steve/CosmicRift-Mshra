using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracle: InfantryOnline emulator UtilityItem layout (ItmInfo.UtilityItem.cs, Docs/Itm/Utility.txt at bb97579) read against the
/// pinned Rogue_mp.itm (eb1514ea), cross-checked with each item's own description text. Skipped, never passed, without the assets.
/// </summary>
public sealed class OriginalUtilityItemTests
{
    private static readonly Lazy<OriginalItemCatalog> Items = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static OriginalUtilityItem Of(string name) => OriginalUtilityItem.All(Items.Value).Single(u => u.Item.Name == name);

    [RequiresOriginalAssetsFact]
    public void FieldsMatchWhatEachDescriptionPromises()
    {
        Assert.Equal((50, 50, 0), (Of("TurboBoosters").VehicleTopSpeed.Value, Of("TurboBoosters").VehicleHyperTopSpeed.Value, Of("TurboBoosters").VehicleThrust.Value));
        Assert.Equal(180, Of("Hyper AfterBurners").VehicleHyperTopSpeed.Value);
        Assert.Equal(0, Of("Hyper AfterBurners").VehicleTopSpeed.Value);
        Assert.Equal(50, Of("Turbo Reaction Thrusters").VehicleThrust.Value);
        Assert.Equal(100, Of("Super Maneuver Thrusters").VehicleRotate.Value);
        Assert.Equal((150, 250, 400), (Of("Turbo Capacitor").ExtraCapacity.Value, Of("Super Capacitor").ExtraCapacity.Value, Of("Hyper Capacitor").ExtraCapacity.Value));
        Assert.Equal((100, 200), (Of("Turbocharger").RechargeRate.Value, Of("Supercharger").RechargeRate.Value));
        Assert.Equal(-35, Of("HyperBoosters").RechargeRate.Value);
    }

    [RequiresOriginalAssetsFact]
    public void PerItemWeightAndThrustOverridesAreUnusedInThePinnedFile()
    {
        var all = OriginalUtilityItem.All(Items.Value);
        Assert.NotEmpty(all);
        Assert.All(all, u => Assert.All(u.WeightAndThrust, v => Assert.Equal(0, v.Value)));
    }
}
