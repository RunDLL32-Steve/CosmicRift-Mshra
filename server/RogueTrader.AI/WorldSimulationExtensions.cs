using RogueTrader.Simulation;

namespace RogueTrader.AI;

/// <summary>NEW/provisional convenience stepping a world from a controller; delegates to <see cref="WorldSimulation.Tick(ShipInput)"/>.</summary>
public static class WorldSimulationExtensions
{
    public static void Tick(this WorldSimulation world, IShipController controller, string selfTeam, Func<ShipState, string> teamOf)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(selfTeam);
        ArgumentNullException.ThrowIfNull(teamOf);
        var view = SimulationAiViews.Build(world, world.Player, selfTeam, world.Targets, teamOf);
        world.Tick(controller.Think(view));
    }
}
