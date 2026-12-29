using System.Numerics;

namespace RogueTrader.Simulation;

/// <summary>
/// One controlled NPC ship in a world (NEW/provisional, movement only). The ship's id comes from
/// <see cref="ShipState.Id"/>; <see cref="Team"/> is the team reported to controllers. The controller's
/// Fire/Mine/Bomb/Missile/Defense/LayMine/Hyper flags have no effect in this slice.
/// </summary>
public sealed record NpcShipSlot(string Team, ShipState Ship, IShipController Controller);

public sealed partial class WorldSimulation
{
    private IReadOnlyList<NpcShipSlot> _npcShips = [];

    /// <summary>The NPC ships supplied to the constructor, in supplied order; empty when none were supplied.</summary>
    public IReadOnlyList<NpcShipSlot> NpcShips => _npcShips;

    private void SetNpcShips(IReadOnlyList<NpcShipSlot>? npcShips)
    {
        if (npcShips is null || npcShips.Count == 0)
            return;
        var seen = new HashSet<string>(StringComparer.Ordinal) { PlayerShipId };
        foreach (var slot in npcShips)
        {
            ArgumentNullException.ThrowIfNull(slot);
            ArgumentNullException.ThrowIfNull(slot.Team);
            ArgumentNullException.ThrowIfNull(slot.Ship);
            ArgumentNullException.ThrowIfNull(slot.Controller);
            if (!seen.Add(slot.Ship.Id))
                throw new ArgumentException($"Duplicate NPC ship id '{slot.Ship.Id}'.", nameof(npcShips));
        }
        _npcShips = npcShips.ToArray();
    }

    private void StepNpcShips()
    {
        foreach (var slot in _npcShips)
        {
            var others = new List<ShipState> { Player };
            others.AddRange(_npcShips.Where(other => !ReferenceEquals(other, slot)).Select(other => other.Ship));
            var view = NpcAiViews.Build(this, slot.Ship, slot.Team, others, TeamOf);
            var input = slot.Controller.Think(view);
            var (_, _, engagedHyper) = ShipMotion.Step(slot.Ship, Asteroids, Map, input);
            ShipMotion.Recharge(slot.Ship, Map, engagedHyper);
        }
    }

    private string TeamOf(ShipState ship) => ReferenceEquals(ship, Player)
        ? "player"
        : _npcShips.FirstOrDefault(slot => ReferenceEquals(slot.Ship, ship))?.Team ?? "unknown";

    /// <summary>Builds immutable controller views inside Simulation; mirrors <c>RogueTrader.AI.SimulationAiViews</c>.</summary>
    internal static class NpcAiViews
    {
        private static AiShipView Describe(ShipState ship, string team) => new(
            ship.Id, team, ship.Position, ship.Velocity, ship.Heading, ship.Radius,
            ship.Hull, ship.Definition.Defense.MaximumHull, ship.Shield, ship.Definition.Defense.MaximumShield,
            ship.Energy, ship.IsDestroyed, ship.LastDamagedByShipId);

        private static AiShipCapabilities Capabilities(ShipState ship) => new(
            ship.Definition.Physics.MaximumSpeed,
            ship.Definition.Physics.RotationSpeed,
            ship.Definition.Physics.ForwardThrust / ship.Definition.Physics.Mass,
            ship.Definition.Physics.ReverseThrust / ship.Definition.Physics.Mass,
            ship.Weapon.MuzzleVelocity,
            ship.Weapon.LifetimeSeconds,
            ship.Weapon.EnergyCost,
            ship.Weapon.InheritsShipVelocity);

        internal static AiWorldView Build(WorldSimulation world, ShipState self, string selfTeam,
            IEnumerable<ShipState> others, Func<ShipState, string> teamOf) => new(
            world.TickNumber,
            Describe(self, selfTeam),
            Capabilities(self),
            others.Where(ship => !ReferenceEquals(ship, self)).Select(ship => Describe(ship, teamOf(ship))).ToArray(),
            world.Asteroids.Select(asteroid => new AiObstacleView(asteroid.Id, asteroid.Position, asteroid.Radius)).ToArray());
    }
}
