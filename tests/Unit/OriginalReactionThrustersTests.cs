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
        var ids = Row(35).Record.Value(5).Split('|').Select(int.Parse).ToArray();
        Assert.Equal([5, 6, 4, 11, 2, 8], ids);
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!);
        Assert.Equal(["Rak'Kir", "Rip'Pir", "Mastakith", "Tarthist", "Asp", "Hornet"],
            ids.Select(id => hulls.BySkillId(id).Name));
    }

    [RequiresOriginalAssetsFact]
    public void TryOfRejectsNonUtilityRow()
    {
        var item = Row(1004);
        Assert.Equal(6, item.RecordType);
        Assert.False(OriginalUtilityItem.TryOf(item, out var view));
        Assert.Null(view);
    }

    [RequiresOriginalAssetsFact]
    public void UtilityViewReportsPinnedFieldsForBoth()
    {
        Assert.True(OriginalUtilityItem.TryOf(Row(34), out var turbo));
        Assert.True(OriginalUtilityItem.TryOf(Row(35), out var super));
        var all = OriginalUtilityItem.All(Items.Value).ToList();
        Assert.Single(all, u => u.Item.Id == 34);
        Assert.Single(all, u => u.Item.Id == 35);
        Assert.True(all.FindIndex(u => u.Item.Id == 34) < all.FindIndex(u => u.Item.Id == 35));

        Assert.Equal((0, 0, 50, 0, 0, -10), (turbo!.VehicleTopSpeed.Value, turbo.VehicleHyperTopSpeed.Value,
            turbo.VehicleThrust.Value, turbo.VehicleRotate.Value, turbo.ExtraCapacity.Value, turbo.RechargeRate.Value));
        Assert.All(turbo.WeightAndThrust, v => Assert.Equal(0, v.Value));
        Assert.Equal((0, 0, 100, 0, 0, -10), (super!.VehicleTopSpeed.Value, super.VehicleHyperTopSpeed.Value,
            super.VehicleThrust.Value, super.VehicleRotate.Value, super.ExtraCapacity.Value, super.RechargeRate.Value));
        Assert.All(super.WeightAndThrust, v => Assert.Equal(0, v.Value));
    }

    private static void AssertDerived(StationUpgrade upgrade, string name, long price, long sell, int rawThrust,
        float forwardThrust, string basisFragment)
    {
        Assert.Equal(name, upgrade.Name);
        Assert.Equal(price, upgrade.Price);
        Assert.Equal(sell, upgrade.Sell);
        Assert.Equal("Thruster Mods", upgrade.Family);
        Assert.Equal(13, upgrade.HeldCategory);
        Assert.Equal(new[] { 0, 0, rawThrust }, upgrade.RawModifiers);
        Assert.False(upgrade.Droppable);
        Assert.Equal(-1, upgrade.MaxAllowed);
        Assert.Equal((forwardThrust, 0f, 0f, 0f, 0f, 0f, 0f, -1f, 0f), (upgrade.Effect.ForwardThrust,
            upgrade.Effect.MaximumSpeed, upgrade.Effect.HyperMaximumSpeed, upgrade.Effect.RotationSpeed,
            upgrade.Effect.MaximumEnergy, upgrade.Effect.EnergyRegeneration, upgrade.Effect.ExtraEnergy,
            upgrade.Effect.ExtraEnergyPerSecond, upgrade.Effect.MaximumHull));
        Assert.Null(upgrade.Effect.WarpAbility);
        Assert.Contains(basisFragment, upgrade.EffectBasis);
    }

    [Fact]
    public void DerivedTurboEntryMatchesRawRow() =>
        AssertDerived(Station().Upgrades.Single(u => u.Id == "34"), "Turbo Reaction Thrusters", 5000, 3000,
            50, 0.05f, "f[44] Vehicle Thrust 50");

    [Fact]
    public void DerivedSuperEntryMatchesRawRow() =>
        AssertDerived(Station().Upgrades.Single(u => u.Id == "35"), "Super Reaction Thrusters", 10000, 7500,
            100, 0.1f, "f[44] Vehicle Thrust 100");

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
        foreach (var owned in new[] { new[] { "34", "35" }, new[] { "35", "34" } })
        {
            Assert.Equal(["35"], UpgradeEffects.Active(station, owned).Select(u => u.Id));
            var upgraded = UpgradeEffects.Apply(ship, station, owned);
            Assert.Equal(ship.Physics.ForwardThrust * 1.10f, upgraded.Physics.ForwardThrust, 3);
            Assert.Equal(ship.Physics.ReverseThrust * 1.10f, upgraded.Physics.ReverseThrust, 3);
            Assert.Equal(ship.Physics.MaximumSpeed, upgraded.Physics.MaximumSpeed, 3);
            Assert.Equal(ship.Physics.RotationSpeed, upgraded.Physics.RotationSpeed, 3);
        }
    }

    [Fact]
    public void NoOrUnknownOwnedReturnsSameShipReference()
    {
        var station = Station();
        var ship = new ShipDefinition();
        Assert.Same(ship, UpgradeEffects.Apply(ship, station, []));
        Assert.Same(ship, UpgradeEffects.Apply(ship, station, ["9999"]));
    }

    [Fact]
    public void MixedValidAndUnknownAppliesOnlyValid()
    {
        var station = Station();
        var ship = new ShipDefinition();
        Assert.Equal(ship.Physics.ForwardThrust * 1.10f,
            UpgradeEffects.Apply(ship, station, ["35", "9999"]).Physics.ForwardThrust, 3);
        Assert.Equal(ship.Physics.ForwardThrust * 1.05f,
            UpgradeEffects.Apply(ship, station, ["9999", "34"]).Physics.ForwardThrust, 3);
    }

    [Fact]
    public void DuplicateOwnedDoesNotStack()
    {
        var station = Station();
        var ship = new ShipDefinition();
        Assert.Equal(["35"], UpgradeEffects.Active(station, ["35", "35"]).Select(u => u.Id));
        var upgraded = UpgradeEffects.Apply(ship, station, ["35", "35"]);
        Assert.Equal(ship.Physics.ForwardThrust * 1.10f, upgraded.Physics.ForwardThrust, 3);
        Assert.Equal(ship.Physics.ReverseThrust * 1.10f, upgraded.Physics.ReverseThrust, 3);
    }

    [Fact]
    public void ThrusterCostReducesRechargeOnly()
    {
        var station = Station();
        foreach (var id in new[] { "34", "35" })
        {
            var upgraded = UpgradeEffects.Apply(new ShipDefinition(), station, [id]);
            Assert.Equal(100, upgraded.Reactor.MaximumEnergy, 3);
            Assert.Equal(19, upgraded.Reactor.EnergyRegenerationPerSecond, 3);
            Assert.Equal(100, upgraded.Defense.MaximumHull, 3);
        }
    }

    [Fact]
    public void HyperThrustFollowsForwardButHyperTopSpeedAndEnergyUnchanged()
    {
        var ship = new ShipDefinition
        {
            Hyper = new ShipHyper { ForwardThrust = 18750, ReverseThrust = 18750, MaximumSpeed = 350, EnergyPerSecond = 110 },
        };
        var upgraded = UpgradeEffects.Apply(ship, Station(), ["35"]);
        Assert.Equal(ship.Hyper!.ForwardThrust * 1.10f, upgraded.Hyper!.ForwardThrust, 3);
        Assert.Equal(ship.Hyper.ReverseThrust * 1.10f, upgraded.Hyper.ReverseThrust, 3);
        Assert.Equal(ship.Hyper.MaximumSpeed, upgraded.Hyper.MaximumSpeed, 3);
        Assert.Equal(ship.Hyper.EnergyPerSecond, upgraded.Hyper.EnergyPerSecond, 3);
        Assert.Equal(ship.Physics.ForwardThrust * 1.10f, upgraded.Physics.ForwardThrust, 3);
    }

    [Fact]
    public void ApplyDoesNotMutateInputShip()
    {
        var ship = new ShipDefinition();
        var upgraded = UpgradeEffects.Apply(ship, Station(), ["35"]);
        Assert.NotSame(ship, upgraded);
        Assert.Equal(12000, ship.Physics.ForwardThrust, 3);
        Assert.Equal(12000, ship.Physics.ReverseThrust, 3);
        Assert.Equal(360, ship.Physics.MaximumSpeed, 3);
        Assert.Equal(3.3f, ship.Physics.RotationSpeed, 3);
        Assert.Equal(20, ship.Reactor.EnergyRegenerationPerSecond, 3);
        Assert.Equal(12000f * 1.10f, upgraded.Physics.ForwardThrust, 3);
    }
}
