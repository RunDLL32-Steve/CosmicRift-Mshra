using System.Numerics;
using RogueTrader.GameData;

namespace RogueTrader.Simulation;

/// <summary>Shots that come in groups, curve, bounce, burst and switch ship systems off (RT-F036 to RT-F040).</summary>
public sealed partial class WorldSimulation
{
    /// <summary>How far in front of a surface a bouncing or bursting shot is put, so its next step starts in the open.</summary>
    private const float SurfaceGap = 0.05f;

    private readonly List<ProjectileState> _fragments = [];

    /// <summary>The player's input with the controls a disabling hit has switched off left out.</summary>
    private ShipInput Allowed(ShipInput input)
    {
        if (TickNumber < Player.ThrustOffUntil) input = input with { Thrust = 0, Strafe = 0 };
        if (TickNumber < Player.TurnOffUntil) input = input with { Turn = 0 };
        return input;
    }

    /// <param name="shipCentre">Where the firing ship is: a shot placed behind the nose is measured from there, so that it leaves behind the ship (NEW).</param>
    private void Launch(List<ProjectileState> into, IReadOnlyList<WeaponShot> shots, string ownerId, Vector2 origin, float heading, Vector2 carrierVelocity, Vector2? shipCentre = null)
    {
        var ahead = Direction(heading);
        var right = new Vector2(-ahead.Y, ahead.X); // y points down the screen, so a growing heading turns right
        foreach (var shot in shots)
        {
            // Along the course first, then sideways, so that a wall beside the ship does not hold back a shot that belongs behind it.
            var from = InFrontOfWall(shot.Forward < 0 ? shipCentre ?? origin : origin, ahead * shot.Forward);
            from = InFrontOfWall(from, right * shot.Right);
            for (var i = 0; i < shot.Count; i++)
                Launch(into, shot.Projectile, ownerId, from, heading + shot.AngleDegrees * MathF.PI / 180, carrierVelocity);
        }
    }

    /// <summary>
    /// The point <paramref name="offset"/> away from an open <paramref name="origin"/>, or just in front of the first wall between the two, so
    /// that nothing starts inside a wall or on its far side.
    /// </summary>
    private Vector2 InFrontOfWall(Vector2 origin, Vector2 offset)
    {
        if (offset == Vector2.Zero || Map is null || Map.IsBlocked(origin) || !MapCollision.Sweep(Map, origin, origin + offset, out var wall)) return origin + offset;
        var length = offset.Length();
        return origin + offset / length * MathF.Max(0, wall * length - SurfaceGap);
    }

    private void Launch(List<ProjectileState> into, WeaponDefinition weapon, string ownerId, Vector2 origin, float heading, Vector2 carrierVelocity)
    {
        var id = ++_nextProjectileId;
        if (weapon.Spread is { } spread)
            heading += (spread.FromDegrees + (spread.ToDegrees - spread.FromDegrees) * ShotUnit(id)) * MathF.PI / 180;
        var drift = weapon.InheritsShipVelocity ? carrierVelocity * (weapon.InheritedVelocityShare ?? 1) : Vector2.Zero;
        into.Add(new ProjectileState(id, ownerId, weapon, origin, Direction(heading) * weapon.MuzzleVelocity, drift));
    }

    /// <summary>A number in [0, 1) that depends only on the shot's id, so a replayed run scatters its shots the same way (SplitMix64).</summary>
    private static float ShotUnit(long id)
    {
        var z = unchecked((ulong)id * 0x9E3779B97F4A7C15UL);
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        z ^= z >> 31;
        return (z >> 40) * (1f / (1 << 24));
    }

    /// <summary>
    /// Bounces the shot off the wall or rock it stands at when it has bounces left. A wall turns round the part of the velocity that crossed a tile edge, as it does for a ship. A terrain that deletes shots
    /// is no surface: the shot ends there.
    /// </summary>
    private bool TryBounce(ProjectileState shot, Vector2 start, Vector2 end, AsteroidState? asteroid)
    {
        if (shot.BouncesLeft <= 0 || shot.Velocity == Vector2.Zero) return false;
        var off = shot.Position;
        if (asteroid is not null)
        {
            var normal = shot.Position - asteroid.Position;
            if (Touches(asteroid, start, shot.Radius) || Vector2.Dot(normal, shot.Velocity) >= 0) return false; // fired from inside the rock
            normal = Vector2.Normalize(normal);
            off += normal * SurfaceGap;
            shot.Bounce(v => Vector2.Reflect(v, normal));
        }
        else
        {
            if (Map is null) return false;
            MapCollision.WallFaces(Map, start, end, out var column, out var row);
            if (!column && !row) return false;
            // The edge it struck is the tile line nearest to it; it goes just to the side it came from.
            if (column) off.X = MathF.Round(off.X / SectorMap.TileSize) * SectorMap.TileSize - MathF.Sign(shot.Velocity.X) * SurfaceGap;
            if (row) off.Y = MathF.Round(off.Y / SectorMap.TileSize) * SectorMap.TileSize - MathF.Sign(shot.Velocity.Y) * SurfaceGap;
            shot.Bounce(v => new Vector2(column ? -v.X : v.X, row ? -v.Y : v.Y));
        }
        // Beside a second wall or rock the gap can reach into it; where the step began is always open.
        shot.Position = Map?.IsBlocked(off) == true || Asteroids.Any(a => Touches(a, off, shot.Radius)) ? start : off;
        return true;
    }

    private static bool Touches(AsteroidState asteroid, Vector2 at, float radius) =>
        CircleCollision.Sweep(at, at, asteroid.Position, radius + asteroid.Radius, out _);

    /// <summary>The shot goes off where it is: its blast, the systems it switches off and what it bursts into.</summary>
    private void Explode(ProjectileState shot, ShipState? struck, DefenseSatelliteState? struckSatellite)
    {
        Report(ShotEventKind.Exploded, shot.WeaponId, shot.Position);
        if (shot.Weapon.Blast is { } blast) ApplyBlast(shot, blast, struck, struckSatellite);
        if (shot.Weapon.Disables is { } off) Disable(shot.Position, off, shot.OwnerShipId, shot.Weapon.Blast?.HurtsOwner == true);
        if (shot.Weapon.Fragments is not { } fragments) return;
        // The pieces start on the near side of the surface. At a grazing angle a short step back does not leave the wall, so it grows.
        // A shot can also stand still: one that keeps its ship's speed, fired backwards.
        var course = shot.Velocity == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(shot.Velocity);
        var origin = shot.Position - course * SurfaceGap;
        for (var gap = 2 * SurfaceGap; Map?.IsBlocked(origin) == true && gap < SectorMap.TileSize; gap *= 2) origin = shot.Position - course * gap;
        Launch(_fragments, fragments, shot.OwnerShipId, origin, MathF.Atan2(shot.Own.Y, shot.Own.X), shot.Velocity);
    }

    /// <summary>
    /// Switches systems off on every ship whose edge is inside the radius (the emulator's <c>Vehicle.applyExplosionDamage</c>, which sets each
    /// end time anew). A ship in a safe zone is spared, and so is the ship that fired unless the weapon has no target filter.
    /// </summary>
    private void Disable(Vector2 at, WeaponDisable off, string ownerId, bool affectsOwner)
    {
        foreach (var ship in Ships())
        {
            if (ship.IsDestroyed || IsSafe(ship)) continue;
            if (ship.Id == ownerId && !affectsOwner) continue;
            if (MathF.Max(0, Vector2.Distance(at, ship.Position) - ship.Radius) > off.Radius) continue;
            if (off.RechargeSeconds > 0) ship.RechargeOffUntil = Until(off.RechargeSeconds);
            if (off.FireSeconds > 0) ship.FireOffUntil = Until(off.FireSeconds);
            if (off.ThrustSeconds > 0) ship.ThrustOffUntil = Until(off.ThrustSeconds);
            if (off.TurnSeconds > 0) ship.TurnOffUntil = Until(off.TurnSeconds);
        }
    }

    private long Until(float seconds) => TickNumber + 1 + (long)MathF.Ceiling(seconds * TickRate);
}
