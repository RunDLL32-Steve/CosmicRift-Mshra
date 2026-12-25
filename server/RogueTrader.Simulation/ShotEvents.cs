using System.Numerics;

namespace RogueTrader.Simulation;

public enum ShotEventKind { Fired, Exploded, Bounced }

/// <summary>
/// Something a weapon or mine did in the last tick, for sounds and effects. <paramref name="WeaponId"/> is the item that did it: a weapon that
/// fires several shots is fired once under its own id, and each of its shots explodes under the shot's.
/// </summary>
public readonly record struct ShotEvent(ShotEventKind Kind, string WeaponId, Vector2 Position);

public sealed partial class WorldSimulation
{
    private readonly List<ShotEvent> _shotEvents = [];

    /// <summary>What was fired, exploded or bounced in the last tick, in order. It has no effect on the world, so neither the state hash nor a sector save holds it.</summary>
    public IReadOnlyList<ShotEvent> ShotEvents => _shotEvents;

    private void Report(ShotEventKind kind, string weaponId, Vector2 position) => _shotEvents.Add(new ShotEvent(kind, weaponId, position));
}
