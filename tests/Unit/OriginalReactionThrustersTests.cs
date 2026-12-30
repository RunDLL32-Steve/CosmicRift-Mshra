using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F201/RT-F202: raw pin for ITM/Rogue_mp.itm rows 131/132 (ids 34 Turbo, 35 Super Reaction Thrusters)
/// through <see cref="OriginalItemCatalog"/> and <see cref="OriginalUtilityItem"/>, plus the derived
/// data/stations/trading_outpost.json entries and the <see cref="UpgradeEffects.Apply"/> thrust effect.
/// Raw values are unscaled; the derived effect uses the existing NEW per-mille reading (f[42..45] / 1000,
/// f[34] tenths of energy per second). No hull gating is asserted: the Super f[5] list is pinned raw only.
/// Asset tests are skipped without the original assets; derived/effect tests are plain facts.
/// </summary>
public sealed class OriginalReactionThrustersTests
{
    private static readonly Lazy<OriginalItemCatalog> Items = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static OriginalItem Row(int id) => Items.Value.ById(id);

    private static StationDefinition Station() => StationDefinition.FromJson(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    [RequiresOriginalAssetsFact]
    public void TurboRawRowMatchesPinnedRecord()
    {
        var item = Row(34);
        Assert.Equal(131, item.RowNumber);
        Assert.Equal(13, item.RecordType);
        Assert.Equal(137, item.Record.FieldCount);
        Assert.Equal(34, item.Id);
        Assert.Equal("Turbo Reaction Thrusters", item.Name);
        Assert.Equal("Thruster Mods", item.Category);
        Assert.Equal("", item.Record.Value(5));
        Assert.Equal("This mod enhances your basic thrust rate.", item.Record.Value(6));
        Assert.Equal(0, item.Mass.Value);
        Assert.Equal(5000, item.Buy.Value);
        Assert.Equal(-1, item.Record.Int(13).Value);
        Assert.Equal(3000, item.Sell.Value);
        Assert.Equal(44800, item.Record.Int(17).Value);
        Assert.Equal(1, item.Record.Int(18).Value);
        Assert.Equal(13, item.Record.Int(20).Value);
        Assert.Equal(0, item.Record.Int(33).Value);
        Assert.Equal(-10, item.Record.Int(34).Value);
        Assert.Equal(-1, item.Record.Int(35).Value);
        Assert.Equal(-1, item.Record.Int(36).Value);
        Assert.Equal(0, item.Record.Int(42).Value);
        Assert.Equal(0, item.Record.Int(43).Value);
        Assert.Equal(50, item.Record.Int(44).Value);
        Assert.Equal(0, item.Record.Int(45).Value);
        Assert.Equal(2, item.Record.Int(47).Value);
        Assert.Equal(new[] { -1, -1, -1 }, item.Record.Ints(124, 3).Select(f => f.Value));
        Assert.Equal(new[] { 0, 0, 0, 0, 0 }, item.Record.Ints(131, 5).Select(f => f.Value));
    }

    [RequiresOriginalAssetsFact]
    public void SuperRawRowMatchesPinnedRecord()
    {
        var item = Row(35);
        Assert.Equal(132, item.RowNumber);
        Assert.Equal(13, item.RecordType);
        Assert.Equal(137, item.Record.FieldCount);
        Assert.Equal(35, item.Id);
        Assert.Equal("Super Reaction Thrusters", item.Name);
        Assert.Equal("Thruster Mods", item.Category);
        Assert.Equal("5|6|4|11|2|8", item.Record.Value(5));
        Assert.Equal("This mod enhances your basic thrust rate.", item.Record.Value(6));
        Assert.Equal(0, item.Mass.Value);
        Assert.Equal(10000, item.Buy.Value);
        Assert.Equal(-1, item.Record.Int(13).Value);
        Assert.Equal(7500, item.Sell.Value);
        Assert.Equal(44800, item.Record.Int(17).Value);
        Assert.Equal(1, item.Record.Int(18).Value);
        Assert.Equal(13, item.Record.Int(20).Value);
        Assert.Equal(0, item.Record.Int(33).Value);
        Assert.Equal(-10, item.Record.Int(34).Value);
        Assert.Equal(-1, item.Record.Int(35).Value);
        Assert.Equal(-1, item.Record.Int(36).Value);
        Assert.Equal(0, item.Record.Int(42).Value);
        Assert.Equal(0, item.Record.Int(43).Value);
        Assert.Equal(100, item.Record.Int(44).Value);
        Assert.Equal(0, item.Record.Int(45).Value);
        Assert.Equal(2, item.Record.Int(47).Value);
        Assert.Equal(new[] { -1, -1, -1 }, item.Record.Ints(124, 3).Select(f => f.Value));
        Assert.Equal(new[] { 0, 0, 0, 0, 0 }, item.Record.Ints(131, 5).Select(f => f.Value));
    }

    [RequiresOriginalAssetsFact]
    public void SuperSkillLogicIdsMapToHullsInRawOrder()
    {
        // Pin only: f[5] is not interpreted as enforced eligibility anywhere.
        var hullBySkillId = new Dictionary<int, string>
        {
            [2] = "Asp",
            [4] = "Mastakith",
            [5] = "Rak'Kir",
            [6] = "Rip'Pir",
            [8] = "Hornet",
            [11] = "Tarthist",
        };
        var ids = Row(35).Record.Value(5).Split('|').Select(int.Parse).ToArray();
        Assert.Equal([5, 6, 4, 11, 2, 8], ids);
        Assert.Equal(["Rak'Kir", "Rip'Pir", "Mastakith", "Tarthist", "Asp", "Hornet"], ids.Select(id => hullBySkillId[id]));
    }

    [RequiresOriginalAssetsFact]
    public void UtilityViewReportsPinnedFieldsForBoth()
    {
        Assert.True(OriginalUtilityItem.TryOf(Row(34), out var turbo));
        Assert.True(OriginalUtilityItem.TryOf(Row(35), out var super));
        var all = OriginalUtilityItem.All(Items.Value);
        Assert.Contains(all, u => u.Item.Id == 34);
        Assert.Contains(all, u => u.Item.Id == 35);

        Assert.Equal((0, 0, 50, 0, 0, -10), (turbo!.VehicleTopSpeed.Value, turbo.VehicleHyperTopSpeed.Value,
            turbo.VehicleThrust.Value, turbo.VehicleRotate.Value, turbo.ExtraCapacity.Value, turbo.RechargeRate.Value));
        Assert.Equal((0, 0, 100, 0, 0, -10), (super!.VehicleTopSpeed.Value, super.VehicleHyperTopSpeed.Value,
            super.VehicleThrust.Value, super.VehicleRotate.Value, super.ExtraCapacity.Value, super.RechargeRate.Value));
    }

    [Fact]
    public void DerivedStationEntriesMatchRawRows()
    {
        var station = Station();
        var turbo = station.Upgrades.Single(u => u.Id == "34");
        var super = station.Upgrades.Single(u => u.Id == "35");

        Assert.Equal(("Turbo Reaction Thrusters", 5000L, 3000L, "Thruster Mods", 13),
            (turbo.Name, turbo.Price, turbo.Sell, turbo.Family, turbo.HeldCategory));
        Assert.Equal(new[] { 0, 0, 50 }, turbo.RawModifiers);
        Assert.Equal((0.05f, 0f, 0f, 0f, 0f, -1f), (turbo.Effect.ForwardThrust, turbo.Effect.MaximumSpeed,
            turbo.Effect.HyperMaximumSpeed, turbo.Effect.RotationSpeed, turbo.Effect.ExtraEnergy, turbo.Effect.ExtraEnergyPerSecond));

        Assert.Equal(("Super Reaction Thrusters", 10000L, 7500L, "Thruster Mods", 13),
            (super.Name, super.Price, super.Sell, super.Family, super.HeldCategory));
        Assert.Equal(new[] { 0, 0, 100 }, super.RawModifiers);
        Assert.Equal((0.1f, 0f, 0f, 0f, 0f, -1f), (super.Effect.ForwardThrust, super.Effect.MaximumSpeed,
            super.Effect.HyperMaximumSpeed, super.Effect.RotationSpeed, super.Effect.ExtraEnergy, super.Effect.ExtraEnergyPerSecond));
    }

    [Fact]
    public void TurboRaisesThrustOnly()
    {
        var station = Station();
        var ship = new ShipDefinition();
        var upgraded = UpgradeEffects.Apply(ship, station, ["34"]);
        Assert.Equal(ship.Physics.ForwardThrust * 1.05f, upgraded.Physics.ForwardThrust, 3);
        Assert.Equal(ship.Physics.ReverseThrust * 1.05f, upgraded.Physics.ReverseThrust, 3);
        Assert.Equal(ship.Physics.MaximumSpeed, upgraded.Physics.MaximumSpeed, 3);
        Assert.Equal(ship.Physics.RotationSpeed, upgraded.Physics.RotationSpeed, 3);
    }

    [Fact]
    public void SuperRaisesThrustOnly()
    {
        var station = Station();
        var ship = new ShipDefinition();
        var upgraded = UpgradeEffects.Apply(ship, station, ["35"]);
        Assert.Equal(ship.Physics.ForwardThrust * 1.10f, upgraded.Physics.ForwardThrust, 3);
        Assert.Equal(ship.Physics.ReverseThrust * 1.10f, upgraded.Physics.ReverseThrust, 3);
        Assert.Equal(ship.Physics.MaximumSpeed, upgraded.Physics.MaximumSpeed, 3);
        Assert.Equal(ship.Physics.RotationSpeed, upgraded.Physics.RotationSpeed, 3);
    }

    [Fact]
    public void BothOwnedActivatesOnlySuper()
    {
        var station = Station();
        var ship = new ShipDefinition();
        Assert.Equal(["35"], UpgradeEffects.Active(station, ["34", "35"]).Select(u => u.Id));
        var upgraded = UpgradeEffects.Apply(ship, station, ["34", "35"]);
        Assert.Equal(ship.Physics.ForwardThrust * 1.10f, upgraded.Physics.ForwardThrust, 3);
        Assert.Equal(ship.Physics.ReverseThrust * 1.10f, upgraded.Physics.ReverseThrust, 3);
        Assert.Equal(ship.Physics.MaximumSpeed, upgraded.Physics.MaximumSpeed, 3);
        Assert.Equal(ship.Physics.RotationSpeed, upgraded.Physics.RotationSpeed, 3);
    }
}
