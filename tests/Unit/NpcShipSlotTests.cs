using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;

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
    public void FireFlagFiresNothing()
    {
        var catalog = Catalog();
        var controller = new ScriptedController(new ShipInput(0, 0, true));
        var npc = Ship(catalog, "npc1", 100);
        var world = new WorldSimulation(catalog, npcShips: [new NpcShipSlot("pirates", npc, controller)]);
        world.Tick(default);
        Assert.Equal(0, world.ShotsFired);
        Assert.Empty(world.Projectiles);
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
    public void ConstructorValidation(string kind)
    {
        var catalog = Catalog();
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
            _ => throw new InvalidOperationException(kind),
        };
        Assert.ThrowsAny<ArgumentException>(() => new WorldSimulation(catalog, npcShips: slots));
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
}
