using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;

namespace RogueTrader.UnitTests;

public sealed class NpcShipSlotTests
{
    private sealed class ScriptedController(ShipInput input) : IShipController
    {
        public int ThinkCalls { get; private set; }
        public List<AiWorldView> Views { get; } = [];
        public ShipInput Think(AiWorldView view)
        {
            ThinkCalls++;
            Views.Add(view);
            return input;
        }
    }

    private static GameCatalog Catalog() => TestWorld.Catalog();

    private static ShipState Ship(GameCatalog catalog, string id, float x) =>
        new(id, catalog.Ship, catalog.Weapon, new Vector2(x, 0), 0);

    [Fact]
    public void ThrustingControllerMovesNpcOnly()
    {
        var catalog = Catalog();
        var controller = new ScriptedController(new ShipInput(1, 0, false));
        var npc = Ship(catalog, "npc1", 100);
        var world = new WorldSimulation(catalog, npcShips: [new NpcShipSlot("pirates", npc, controller)]);
        var playerBefore = world.Player.Position;
        world.Tick(default);
        Assert.Equal(1, controller.ThinkCalls);
        Assert.NotEqual(new Vector2(100, 0), npc.Position);
        Assert.Equal(playerBefore, world.Player.Position);
        Assert.Equal(1, world.TickNumber);
    }

    [Fact]
    public void NonFireFlagsHaveNoProjectileMineOrShotSideEffects()
    {
        var catalog = Catalog();
        var controller = new ScriptedController(new ShipInput(0, 0, false, Mine: true, Hyper: true, LayMine: true, Bomb: true, Missile: true, Defense: true));
        var npc = Ship(catalog, "npc1", 100);
        var world = new WorldSimulation(catalog, npcShips: [new NpcShipSlot("pirates", npc, controller)]);
        world.Tick(default);
        Assert.Equal(0, world.ShotsFired);
        Assert.Empty(world.Projectiles);
        Assert.Equal(0, world.MinesLaid);
        Assert.Empty(world.Mines);
    }

    [Fact]
    public void NoSlotsWorldMatchesBaselineTickForTick()
    {
        var catalog = Catalog();
        var baseline = new WorldSimulation(catalog);
        var explicitEmpty = new WorldSimulation(catalog, npcShips: []);
        var explicitNull = new WorldSimulation(catalog, npcShips: null);
        Assert.Empty(baseline.NpcShips);
        Assert.Empty(explicitEmpty.NpcShips);
        Assert.Empty(explicitNull.NpcShips);
        for (var i = 0; i < 5; i++)
        {
            var input = new ShipInput(1, 0.1f, i % 2 == 0);
            baseline.Tick(input);
            explicitEmpty.Tick(input);
            explicitNull.Tick(input);
        }
        TestWorld.SameWorld(baseline, explicitEmpty);
        TestWorld.SameWorld(baseline, explicitNull);
    }

    [Theory]
    [InlineData("null-entry")]
    [InlineData("null-controller")]
    [InlineData("null-ship")]
    [InlineData("null-team")]
    [InlineData("duplicate-id")]
    [InlineData("player-id")]
    [InlineData("target-id")]
    public void ConstructorValidation(string kind)
    {
        var catalog = TestWorld.Catalog(sector: new SectorDefinition { Targets = [new TargetDefinition { Id = "target_a", X = 400, Y = 300 }] });
        var controller = new ScriptedController(default);
        var npc = Ship(catalog, "npc1", 100);
        IReadOnlyList<NpcShipSlot> slots = kind switch
        {
            "null-entry" => [null!],
            "null-controller" => [new NpcShipSlot("pirates", npc, null!)],
            "null-ship" => [new NpcShipSlot("pirates", null!, controller)],
            "null-team" => [new NpcShipSlot(null!, npc, controller)],
            "duplicate-id" => [new NpcShipSlot("pirates", npc, controller), new NpcShipSlot("pirates", Ship(catalog, "npc1", 200), controller)],
            "player-id" => [new NpcShipSlot("pirates", Ship(catalog, WorldSimulation.PlayerShipId, 100), controller)],
            "target-id" => [new NpcShipSlot("pirates", Ship(catalog, "target_a", 100), controller)],
            _ => throw new InvalidOperationException(kind),
        };
        Assert.ThrowsAny<ArgumentException>(() => new WorldSimulation(catalog, npcShips: slots));
    }

    [Fact]
    public void DestroyedShipIsLeftAlone()
    {
        var catalog = Catalog();
        var controller = new ScriptedController(new ShipInput(1, 1, false));
        var npc = Ship(catalog, "npc1", 100);
        npc.Hull = 0;
        npc.Energy = 5;
        var world = new WorldSimulation(catalog, npcShips: [new NpcShipSlot("pirates", npc, controller)]);
        for (var i = 0; i < 30; i++) world.Tick(default);
        Assert.Equal((new Vector2(100, 0), 0f, 5f), (npc.Position, npc.Heading, npc.Energy));
        Assert.Equal(0, controller.ThinkCalls);
    }

    [Fact]
    public void HyperFlagIsIgnoredOnAHullWithABoost()
    {
        var catalog = Catalog();
        var physics = catalog.Ship.Physics;
        var hull = catalog.Ship with
        {
            Hyper = new ShipHyper { ForwardThrust = physics.ForwardThrust * 3, ReverseThrust = physics.ReverseThrust * 3, MaximumSpeed = physics.MaximumSpeed * 2, EnergyPerSecond = 60 }
        };
        ShipState Fly(bool hyper)
        {
            var npc = new ShipState("npc1", hull, catalog.Weapon, new Vector2(100, 0), 0);
            var world = new WorldSimulation(catalog, npcShips: [new NpcShipSlot("pirates", npc, new ScriptedController(new ShipInput(1, 0, false, Hyper: hyper)))]);
            for (var i = 0; i < 30; i++) world.Tick(default);
            return npc;
        }
        var (plain, flagged) = (Fly(false), Fly(true));
        Assert.Equal((plain.Position, plain.Velocity, plain.Energy), (flagged.Position, flagged.Velocity, flagged.Energy));
        Assert.False(flagged.IsHyperEngaged);
    }

    [Fact]
    public void AllControllersSeeTheSameMoment()
    {
        var catalog = Catalog();
        var first = new ScriptedController(new ShipInput(1, 0, false));
        var second = new ScriptedController(new ShipInput(1, 0, false));
        var world = new WorldSimulation(catalog, npcShips:
        [
            new NpcShipSlot("pirates", Ship(catalog, "npc1", 100), first),
            new NpcShipSlot("traders", Ship(catalog, "npc2", 300), second),
        ]);
        for (var i = 0; i < 5; i++) world.Tick(default);
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(first.Views[i].Self, second.Views[i].Others.Single(o => o.Id == "npc1"));
            Assert.Equal(second.Views[i].Self, first.Views[i].Others.Single(o => o.Id == "npc2"));
        }
        Assert.NotEqual(first.Views[0].Self.Position, first.Views[4].Self.Position);
    }

    [Fact]
    public void StateDigestCoversNpcShips()
    {
        var catalog = Catalog();
        ulong Digest(float thrust, string team)
        {
            var world = new WorldSimulation(catalog, npcShips: [new NpcShipSlot(team, Ship(catalog, "npc1", 100), new ScriptedController(new ShipInput(thrust, 0, false)))]);
            for (var i = 0; i < 5; i++) world.Tick(default);
            return WorldStateHasher.Hash(world);
        }
        Assert.Equal(Digest(1, "pirates"), Digest(1, "pirates"));
        Assert.NotEqual(Digest(0, "pirates"), Digest(1, "pirates"));
        Assert.NotEqual(Digest(1, "traders"), Digest(1, "pirates"));
    }

    [Fact]
    public void ThinkCalledOncePerTickPerSlotWithTeamsAndAsteroids()
    {
        var catalog = Catalog();
        var first = new ScriptedController(default);
        var second = new ScriptedController(default);
        var npc1 = Ship(catalog, "npc1", 100);
        var npc2 = Ship(catalog, "npc2", 200);
        var world = new WorldSimulation(catalog, npcShips:
        [
            new NpcShipSlot("pirates", npc1, first),
            new NpcShipSlot("traders", npc2, second),
        ]);
        Assert.Equal(2, world.NpcShips.Count);
        Assert.Same(npc1, world.NpcShips[0].Ship);
        world.Tick(default);
        world.Tick(default);
        Assert.Equal(2, first.ThinkCalls);
        Assert.Equal(2, second.ThinkCalls);
        var view = first.Views[0];
        Assert.Equal("npc1", view.Self.Id);
        Assert.Equal("pirates", view.Self.Team);
        Assert.Equal(2, view.Others.Count);
        Assert.Contains(view.Others, o => o.Id == WorldSimulation.PlayerShipId && o.Team == "player");
        Assert.Contains(view.Others, o => o.Id == "npc2" && o.Team == "traders");
    }

    [Fact]
    public void NpcShipSlotsCannotBeReplacedAfterValidation()
    {
        var catalog = Catalog();
        var npc = Ship(catalog, "npc1", 100);
        var original = new NpcShipSlot("pirates", npc, new ScriptedController(default));
        var supplied = new[] { original };
        var world = new WorldSimulation(catalog, npcShips: supplied);
        supplied[0] = new NpcShipSlot("pirates", Ship(catalog, WorldSimulation.PlayerShipId, 200), new ScriptedController(default));
        var slots = Assert.IsAssignableFrom<IList<NpcShipSlot>>(world.NpcShips);
        Assert.Throws<NotSupportedException>(() => slots[0] = supplied[0]);
        Assert.Same(original, world.NpcShips[0]);
    }
}
