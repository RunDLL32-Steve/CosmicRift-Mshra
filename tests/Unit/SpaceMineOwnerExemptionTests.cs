using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F038 owner exemption for laid mines: a mine never triggers for, or hurts, the pilot who laid it.
/// Uses the same NEW fixture mine as SpaceMineTests (proximity 56, blast 100, drain 750 to 0, damage 20 to 5).
/// </summary>
public sealed class SpaceMineOwnerExemptionTests
{
    private const string MineItem = "102";

    private static MineDefinition Mine() => new()
    {
        Id = MineItem,
        Name = "Plasma Mine",
        ItemId = MineItem,
        ProximityRadius = 56,
        BlastRadius = 100,
        ShieldDrainInner = 750,
        ShieldDrainOuter = 0,
        DamageInner = 20,
        DamageOuter = 5,
        DamageType = DamageType.Energy,
        ArmSeconds = 0,
        LifetimeSeconds = 60,
        DropIntervalSeconds = 1.5f,
        MaxLivePerPlayer = 3,
        LiveCategory = 8,
    };

    private static CargoCatalog Cargo() =>
        new(1_000, [new CargoItemDefinition(MineItem, 0) { MaxQuantity = 10, KeptOnDestruction = true }, new CargoItemDefinition("ore", 10)]);

    private static WorldSimulation World(params TargetDefinition[] targets) =>
        new(TestWorld.Catalog(sector: new SectorDefinition { Targets = targets }), Cargo(),
            new Dictionary<string, int> { [MineItem] = 5 }, playerMines: [Mine()]);

    private static readonly ShipInput Lay = new(0, 0, false, LayMine: true);

    [Fact]
    public void TheOwnerMovingWithinProximityOfTheirOwnArmedMineDoesNotSetItOff()
    {
        var world = World();
        world.Tick(Lay); // Laid at (0, 0), armed at once, with the owner on top of it.
        var laid = Assert.Single(world.Mines);
        Assert.Equal(WorldSimulation.PlayerShipId, laid.OwnerShipId);
        Assert.True(laid.IsArmed);

        // Thrust for five ticks: the owner moves ~30 units, still inside the 56 proximity radius.
        TestWorld.Tick(world, 5, new ShipInput(1, 0, false));
        var distance = Vector2.Distance(world.Player.Position, laid.Position);
        Assert.True(distance > 0, $"Owner should have moved, still at {world.Player.Position}.");
        Assert.True(distance <= laid.Definition.ProximityRadius, $"Owner at {distance} should still be within proximity.");

        Assert.Single(world.Mines);
        Assert.Empty(world.Detonations);
        Assert.Equal(world.Player.Definition.Defense.MaximumHull, world.Player.Hull);
        Assert.Equal(world.Player.Definition.Defense.MaximumShield, world.Player.Shield);
    }

    [Fact]
    public void WhenAnotherShipSetsTheOwnersMineOffTheOwnerIsNotHit()
    {
        // Target edge 60 - 20 = 40 from the mine: inside the 56 proximity radius. The owner sits on the mine
        // (distance 0, inside the 100 blast radius), so without the exemption it would take drain 750 and damage 20.
        var world = World(new TargetDefinition { Id = "near", X = 0, Y = -60, Radius = 20, Hull = 100, Shield = 40 });
        var ownerHull = world.Player.Definition.Defense.MaximumHull;
        var ownerShield = world.Player.Definition.Defense.MaximumShield;
        world.Tick(Lay);

        Assert.Empty(world.Mines);
        var blast = Assert.Single(world.Detonations);
        Assert.Equal(WorldSimulation.PlayerShipId, blast.OwnerShipId);
        Assert.Equal("near", blast.TriggeredByShipId);
        Assert.Equal(["near"], blast.ShipsHit);
        Assert.DoesNotContain(WorldSimulation.PlayerShipId, blast.ShipsHit);
        Assert.Equal(ownerHull, world.Player.Hull);
        Assert.Equal(ownerShield, world.Player.Shield);
        // The triggering ship does take the blast.
        Assert.Equal(0, world.Targets[0].Shield);
        Assert.True(world.Targets[0].Hull < 100);
    }
}
