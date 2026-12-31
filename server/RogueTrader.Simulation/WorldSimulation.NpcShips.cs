using RogueTrader.GameData;

namespace RogueTrader.Simulation;

/// <summary>
/// One controlled NPC ship in a world (NEW/provisional). The ship's id comes from
/// <see cref="ShipState.Id"/>; <see cref="Team"/> is the team reported to controllers. Only the controller's thrust, turn and
/// Fire count in this slice: every other flag (Mine, Hyper, LayMine, Bomb, Missile, Defense) is ignored. A destroyed ship stays
/// where it is and its controller is no longer asked.
/// </summary>
public sealed record NpcShipSlot(string Team, ShipState Ship, IShipController Controller);

/// <summary>One NPC ship destruction: which NPC ship, which ship fired the destroying projectile, the tick, and a
/// monotonically increasing sequence within the world.</summary>
public sealed record NpcKill(string NpcShipId, string KillerShipId, long Tick, long Sequence);

public sealed partial class WorldSimulation
{
    private IReadOnlyList<NpcShipSlot> _npcShips = [];
    private readonly List<NpcKill> _npcKills = [];
    private long _nextNpcKillSequence;

    /// <summary>The NPC ships supplied to the constructor, in supplied order; empty when none were supplied.</summary>
    public IReadOnlyList<NpcShipSlot> NpcShips => _npcShips;

    /// <summary>Every NPC ship destruction in the order it happened; an NPC ship appears at most once.</summary>
    public IReadOnlyList<NpcKill> NpcKills => _npcKills;

    private bool IsNpcShip(ShipState ship) => _npcShips.Any(slot => ReferenceEquals(slot.Ship, ship));

    private void SetNpcShips(IReadOnlyList<NpcShipSlot>? npcShips, SectorDefinition sector)
    {
        if (npcShips is null || npcShips.Count == 0)
            return;
        var seen = new HashSet<string>(StringComparer.Ordinal) { PlayerShipId };
        seen.UnionWith(sector.Targets.Select(target => target.Id));
        foreach (var slot in npcShips)
        {
            ArgumentNullException.ThrowIfNull(slot);
            ArgumentNullException.ThrowIfNull(slot.Team);
            ArgumentNullException.ThrowIfNull(slot.Ship);
            ArgumentNullException.ThrowIfNull(slot.Controller);
            if (!seen.Add(slot.Ship.Id))
                throw new ArgumentException($"Duplicate NPC ship id '{slot.Ship.Id}'.", nameof(npcShips));
        }
        _npcShips = Array.AsReadOnly(npcShips.ToArray());
    }

    /// <summary>
    /// Moves every NPC ship that is not destroyed. All controllers see the same moment, after the player has moved and before
    /// any NPC ship has, so the order of the slots does not matter.
    /// </summary>
    private void StepNpcShips()
    {
        var ships = _npcShips.Select(slot => slot.Ship).Prepend(Player).ToArray();
        var moves = new List<(ShipState Ship, ShipInput Input)>();
        foreach (var slot in _npcShips)
        {
            if (slot.Ship.IsDestroyed) continue;
            var input = slot.Controller.Think(SimulationAiViews.Build(this, slot.Ship, slot.Team, ships, TeamOf));
            moves.Add((slot.Ship, input with { Mine = false, Hyper = false, LayMine = false, Bomb = false, Missile = false, Defense = false }));
        }
        foreach (var (ship, input) in moves)
        {
            var (_, _, engagedHyper) = ShipMotion.Step(ship, Asteroids, Map, input);
            ShipMotion.Recharge(ship, Map, engagedHyper);
            if (input.Fire && TryFire(ship, ship.Weapon, ship.NextFireTick, ship.GunClip, consumePlayerAmmo: false) is { } nextShot)
                ship.NextFireTick = nextShot;
        }
    }

    private string TeamOf(ShipState ship) => ReferenceEquals(ship, Player)
        ? "player"
        : _npcShips.FirstOrDefault(slot => ReferenceEquals(slot.Ship, ship))?.Team ?? "unknown";
}
