using Godot;
using RogueTrader.Simulation;

namespace RogueTrader.Client;

/// <summary>
/// The trails and explosions of the original art: puffs left behind shots and engines, and one explosion for every shot, mine and
/// ship that goes off. Each plays its frames once where it was left. It follows the world tick by tick and only reads it.
/// </summary>
public sealed class ShotEffects(OriginalShotArt art)
{
    private const double TickMilliseconds = 1000d / WorldSimulation.TickRate;
    /// <summary>Most pictures kept at once; the oldest go first (NEW).</summary>
    private const int MaximumEffects = 3000;

    private readonly record struct Effect(OriginalShotArt.Picture Picture, Vector2 Position, float Heading, double Start);

    private readonly List<Effect> _trails = [];
    private readonly List<Effect> _explosions = [];
    private Dictionary<long, (Vector2 Position, double Owed)> _shots = [];
    private readonly HashSet<string> _destroyed = new(StringComparer.Ordinal);
    private WorldSimulation? _world;
    private double _now;
    private double _engineOwed;

    public OriginalShotArt Art => art;
    public int Trails => _trails.Count;
    public int Explosions => _explosions.Count;

    /// <summary>Call once after every tick of the world on screen.</summary>
    public void AfterTick(WorldSimulation world, ShipInput input)
    {
        var newWorld = world != _world;
        if (newWorld)
        {
            _world = world;
            _trails.Clear();
            _explosions.Clear();
            _shots.Clear();
            _destroyed.Clear();
        }
        _now += TickMilliseconds;
        Prune(_trails);
        Prune(_explosions);
        FollowShots(world);
        FollowEngine(world, input);
        foreach (var shot in world.ShotEvents)
            if (shot.Kind == ShotEventKind.Exploded && art.ForItem(shot.WeaponId)?.Explosion is { } explosion)
                _explosions.Add(new Effect(explosion, WorldView.ToGodot(shot.Position), 0, _now));
        // A ship that already lies destroyed when the pilot enters a world does not explode again.
        if (!world.PlayerIsSpectator) FollowDeath(world.Player, silent: newWorld);
        foreach (var target in world.Targets) FollowDeath(target, silent: newWorld);
    }

    /// <summary>Lets the pictures run on while the world stands still.</summary>
    public void WhileStill() => _now += TickMilliseconds;

    public void DrawTrails(CanvasItem canvas) => Draw(canvas, _trails);
    public void DrawExplosions(CanvasItem canvas) => Draw(canvas, _explosions);

    /// <summary>Draws an item's own sprite; false when it has none.</summary>
    public bool DrawItem(CanvasItem canvas, string itemId, Vector2 position, float heading, long id)
    {
        if (art.ForItem(itemId) is not { } item) return false;
        // Beams have a trail and no picture of their own.
        item.Shot?.Draw(canvas, position, heading, _now + id * 37);
        return item.Shot is not null || item.Trail is not null;
    }

    private void Draw(CanvasItem canvas, List<Effect> effects)
    {
        foreach (var effect in effects)
            if (_now - effect.Start < effect.Picture.DurationMilliseconds) effect.Picture.Draw(canvas, effect.Position, effect.Heading, _now - effect.Start);
    }

    private void Prune(List<Effect> effects)
    {
        effects.RemoveAll(e => _now - e.Start >= e.Picture.DurationMilliseconds);
        if (effects.Count > MaximumEffects) effects.RemoveRange(0, effects.Count - MaximumEffects);
    }

    private void FollowShots(WorldSimulation world)
    {
        var following = new Dictionary<long, (Vector2, double)>(world.Projectiles.Count);
        foreach (var shot in world.Projectiles)
        {
            var at = WorldView.ToGodot(shot.Position);
            if (!_shots.TryGetValue(shot.Id, out var before)) before = (at, 0);
            var owed = before.Owed;
            if (art.ForItem(shot.WeaponId) is { Trail: { } trail, TrailMilliseconds: > 0 } item)
                owed = Leave(trail, before.Position, at, shot.Velocity.LengthSquared() > 0 ? MathF.Atan2(shot.Velocity.Y, shot.Velocity.X) : 0, owed, item.TrailMilliseconds);
            following[shot.Id] = (at, owed);
        }
        _shots = following;
    }

    /// <summary>Leaves the puffs that fell due during the last tick, spread along the way the shot went; returns the time already run towards the next.</summary>
    private double Leave(OriginalShotArt.Picture picture, Vector2 from, Vector2 to, float heading, double owed, double every)
    {
        var due = every - owed;
        for (; due <= TickMilliseconds; due += every)
            _trails.Add(new Effect(picture, from.Lerp(to, (float)(due / TickMilliseconds)), heading, _now - TickMilliseconds + due));
        return TickMilliseconds - (due - every);
    }

    private void FollowEngine(WorldSimulation world, ShipInput input)
    {
        var player = world.Player;
        if (input.Thrust == 0 || player.IsDestroyed || world.PlayerIsSpectator || art.ForShip(player.Definition.Id) is not { Thrust: { } thrust, ThrustMilliseconds: > 0 } ship)
        {
            _engineOwed = 0;
            return;
        }
        var ahead = Vector2.FromAngle(player.Heading) * MathF.Sign(input.Thrust);
        var back = WorldView.ToGodot(player.Position) - ahead * ship.ThrustBack;
        var side = ahead.Orthogonal() * ship.ThrustSide;
        var owed = Leave(thrust, back + side, back + side, 0, _engineOwed, ship.ThrustMilliseconds);
        if (ship.ThrustSide != 0) Leave(thrust, back - side, back - side, 0, _engineOwed, ship.ThrustMilliseconds);
        _engineOwed = owed;
    }

    private void FollowDeath(ShipState ship, bool silent)
    {
        if (!ship.IsDestroyed) _destroyed.Remove(ship.Id);
        else if (_destroyed.Add(ship.Id) && !silent && art.ForShip(ship.Definition.Id)?.Death is { } death)
            _explosions.Add(new Effect(death, WorldView.ToGodot(ship.Position), ship.Heading, _now));
    }
}
