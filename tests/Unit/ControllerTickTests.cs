using RogueTrader.AI;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

public sealed class ControllerTickTests
{
    private sealed class ScriptedController(ShipInput input) : IShipController
    {
        public int Calls { get; private set; }
        public AiWorldView? LastView { get; private set; }
        public ShipInput Think(AiWorldView view)
        {
            Calls++;
            LastView = view;
            return input;
        }
    }

    private static WorldSimulation World() => new(TestWorld.Catalog(sector: new SectorDefinition
    {
        PlayerSpawn = new SpawnDefinition { X = 0, Y = 0, Heading = 0 },
        Targets = [new TargetDefinition { Id = "target_a", X = 400, Y = 300 }]
    }));

    [Fact]
    public void ControllerTickMatchesDirectTickAndUsesPreTickView()
    {
        var expectedInput = new ShipInput(1, 0, false);
        var viaController = World();
        var direct = World();
        var controller = new ScriptedController(expectedInput);
        var before = viaController.TickNumber;

        viaController.Tick(controller, "pirates", _ => "traders");
        direct.Tick(expectedInput);

        Assert.Equal(1, controller.Calls);
        Assert.NotNull(controller.LastView);
        Assert.Equal(before, controller.LastView!.Tick);
        Assert.Equal(viaController.Player.Id, controller.LastView.Self.Id);
        Assert.Equal("pirates", controller.LastView.Self.Team);
        Assert.Single(controller.LastView.Others);
        Assert.Equal("traders", controller.LastView.Others[0].Team);
        TestWorld.SameWorld(direct, viaController);
    }

    [Fact]
    public void NullArgumentsThrowWithoutAdvancing()
    {
        var world = World();
        var controller = new ScriptedController(new ShipInput(1, 0, false));
        Func<ShipState, string> teamOf = _ => "traders";
        Assert.Throws<ArgumentNullException>(() => ((WorldSimulation?)null)!.Tick(controller, "pirates", teamOf));
        Assert.Throws<ArgumentNullException>(() => world.Tick((IShipController?)null!, "pirates", teamOf));
        Assert.Throws<ArgumentNullException>(() => world.Tick(controller, null!, teamOf));
        Assert.Throws<ArgumentNullException>(() => world.Tick(controller, "pirates", (Func<ShipState, string>?)null!));
        Assert.Equal(0, world.TickNumber);
        Assert.Equal(0, controller.Calls);
    }
}
