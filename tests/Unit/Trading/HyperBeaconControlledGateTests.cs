using System.Numerics;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F054 slice: Hyper Beacon (29), Controlled Hyper Jump (30) and Hyper Gate (33). Their pinned ITM rows carry warp
/// group f[94] = 0, which determines no destination, so <see cref="HyperDrive.Use"/> must refuse them with
/// <see cref="HyperDriveRefusal.NoDestination"/> after the existing ownership, core, delay and energy checks, with no
/// state change. No destination is invented for any of them.
/// </summary>
public sealed class HyperBeaconControlledGateTests
{
    private static readonly Vector2 DeepSpace = new(16528, 14560);

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static HashSet<string> Own(params string[] ids) => ids.ToHashSet(StringComparer.Ordinal);

    private static HashSet<string> All() => Own(WarpAbility.CoreId, WarpAbility.BeaconId, WarpAbility.ControlledId, WarpAbility.GateId);

    /// <summary>A Rogue world with the ship at rest in open space and past the entry delay; energy full.</summary>
    private static WorldSimulation Flying()
    {
        var world = new WorldSimulation(TestWorld.RogueCatalog(), map: TestWorld.RogueMap);
        Assert.True(world.RestorePlayer(DeepSpace, 0, world.Player.Definition.Defense.MaximumHull));
        TestWorld.Tick(world, 700); // past the 10 s entry delay
        Assert.Equal(world.Player.Definition.Reactor.MaximumEnergy, world.Player.Energy, 1);
        return world;
    }

    private static HyperDriveResult Use(WorldSimulation world, string id, HashSet<string>? owned = null, ulong seed = 1) =>
        HyperDrive.Use(world, LoadStation(), owned ?? All(), id, TestWorld.RogueCatalog().Sector, 0, new SeededWarpRandom(seed));

    [Fact]
    public void ShippedAbilities_CarryThePinnedFields()
    {
        var station = LoadStation();
        var expected = new[]
        {
            (WarpAbility.BeaconId, WarpAbility.BeaconKind, "Hyper Beacon System", 5),
            (WarpAbility.ControlledId, WarpAbility.ControlledKind, "Controlled Hyper Jump", 1),
            (WarpAbility.GateId, WarpAbility.GateKind, "Hyper Gate", 3),
        };
        Assert.Equal(5, station.WarpAbilities.Count);
        foreach (var (id, kind, name, mode) in expected)
        {
            var ability = station.WarpAbilities.Single(a => a.UpgradeId == id);
            Assert.Equal((kind, name, mode, 0, WarpAbility.CoreId, 1, 50, 1000),
                (ability.Kind, ability.Name, ability.WarpMode, ability.WarpGroup, ability.RequiredItemId, ability.RequiredItemAmount, ability.FireDelay, ability.EntryFireDelay));
            Assert.Equal(Enumerable.Repeat(-2, 16), ability.EnergyCostTerrain);
        }
    }

    [Theory]
    [InlineData(WarpAbility.BeaconId)]
    [InlineData(WarpAbility.ControlledId)]
    [InlineData(WarpAbility.GateId)]
    public void Use_IsRefusedNoDestination_WithNoStateChange(string id)
    {
        var world = Flying();
        var (at, energy, warps, ready) = (world.Player.Position, world.Player.Energy, world.Warps, world.NextWarpTick);
        var result = Use(world, id);
        Assert.Equal(HyperDriveRefusal.NoDestination, result.Refusal);
        Assert.Equal(id, result.Ability!.UpgradeId);
        Assert.Equal((at, energy, warps, ready), (world.Player.Position, world.Player.Energy, world.Warps, world.NextWarpTick));
    }

    [Theory]
    [InlineData(WarpAbility.BeaconId)]
    [InlineData(WarpAbility.ControlledId)]
    [InlineData(WarpAbility.GateId)]
    public void Precedence_OwnershipThenCoreThenDelayThenEnergy(string id)
    {
        // Ownership before core: owning the core but not the ability is NotOwned.
        Assert.Equal(HyperDriveRefusal.NotOwned, Use(Flying(), id, Own(WarpAbility.CoreId)).Refusal);
        // Core before destination: owning the ability without the HyperCore is MissingCore.
        Assert.Equal(HyperDriveRefusal.MissingCore, Use(Flying(), id, Own(id)).Refusal);
        // Delay before destination: a fresh world is still inside the entry delay.
        var fresh = new WorldSimulation(TestWorld.RogueCatalog(), map: TestWorld.RogueMap);
        Assert.True(fresh.RestorePlayer(DeepSpace, 0, 100));
        Assert.Equal(HyperDriveRefusal.Cooling, Use(fresh, id).Refusal);
        Assert.Equal(0, fresh.Warps);
        // Energy before destination: drain the reactor with a Jump, wait out its delay, then refuse unchanged.
        var drained = Flying();
        Assert.True(Use(drained, WarpAbility.JumpId, Own(WarpAbility.CoreId, WarpAbility.JumpId)).Succeeded);
        TestWorld.Tick(drained, 60); // past the 30-tick fire delay; energy far from full again
        var (at, energy, warps, ready) = (drained.Player.Position, drained.Player.Energy, drained.Warps, drained.NextWarpTick);
        Assert.Equal(HyperDriveRefusal.NotEnoughEnergy, Use(drained, id).Refusal);
        Assert.Equal((at, energy, warps, ready), (drained.Player.Position, drained.Player.Energy, drained.Warps, drained.NextWarpTick));
    }

    [Fact]
    public async Task UpgradeWithNoEffect_IsRefusedWithoutCharge()
    {
        // The shipped station has no no-effect upgrade left (RT-F054 made Beacon/Controlled/Gate key actions), so the
        // refusal is exercised on a synthetic station carrying one.
        var station = new StationDefinition { StationId = "synthetic", Name = "Synthetic", X = 0, Y = 0, DockRadius = 150, Upgrades = [new StationUpgrade("999", "No Effect", 10)] };
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("f054-pilot")).Succeeded);
        var before = session.Profile!;
        Assert.Equal(RejectionReason.UpgradeHasNoEffect, (await session.BuyUpgradeAsync("999", 0, 0)).Reason);
        Assert.Same(before, session.Profile);
    }
}
