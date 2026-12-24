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
        if (TickNumber < Player.ThrustOffUntil) input = input with { Thrust = 0 };
        if (TickNumber < Player.TurnOffUntil) input = input with { Turn = 0 };
        return input;
    }

    private void Launch(List<ProjectileState> into, IReadOnlyList<WeaponShot> shots, string ownerId, Vector2 origin, float heading, Vector2 carrierVelocity)
    {
        var ahead = Direction(heading);
        var right = new Vector2(-ahead.Y, ahead.X); // y points down the screen, so a growing heading turns right
        foreach (var shot in shots)
            for (var i = 0; i < shot.Count; i++)
                Launch(into, shot.Projectile, ownerId, origin + ahead * shot.Forward + right * shot.Right,
                    heading + shot.AngleDegrees * MathF.PI / 180, carrierVelocity);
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
    /// Bounces the shot off the wall or rock it stands at when it has bounces left, keeping its speed (f[103] is 1000, all of it, on every
    /// weapon). A wall turns round the part of the velocity that crossed a tile edge, as it does for a ship. A terrain that deletes shots
    /// is no surface: the shot ends there.
    /// </summary>
    private bool TryBounce(ProjectileState shot, Vector2 start, AsteroidState? asteroid)
    {
        if (shot.BouncesLeft <= 0 || shot.Velocity == Vector2.Zero) return false;
        var course = Vector2.Normalize(shot.Velocity);
        if (asteroid is not null)
        {
            var normal = shot.Position - asteroid.Position;
            if (normal == Vector2.Zero || Vector2.Dot(normal, course) >= 0) return false; // fired from inside the rock
            normal = Vector2.Normalize(normal);
            shot.Position += normal * SurfaceGap;
            shot.Bounce(v => Vector2.Reflect(v, normal));
            return true;
        }
        if (Map is null || Map.IsBlocked(start)) return false;
        // At a grazing angle a short step along the course does not cross the wall's edge, so the step grows until it does.
        for (var gap = SurfaceGap; gap < 2; gap *= 2)
            if (TryBounceOffTile(shot, Map, shot.Position - course * gap, shot.Position + course * gap)) return true;
        return false;
    }

    private static bool TryBounceOffTile(ProjectileState shot, SectorMap map, Vector2 before, Vector2 after)
    {
        var (fromX, fromY) = SectorMap.TileOf(before);
        var (toX, toY) = SectorMap.TileOf(after);
        bool flipX, flipY;
        if (fromX != toX && fromY != toY)
        {
            // Through a corner: a wall beside the shot turns only the part that runs into it.
            bool sideX = map.IsBlockedTile(toX, fromY), sideY = map.IsBlockedTile(fromX, toY);
            if (!sideX && !sideY && !map.IsBlockedTile(toX, toY)) return false;
            flipX = sideX || !sideY;
            flipY = sideY || !sideX;
        }
        else
        {
            if (!map.IsBlockedTile(toX, toY)) return false;
            flipX = fromX != toX;
            flipY = fromY != toY;
        }
        if (!flipX && !flipY || map.IsBlocked(before)) return false;
        shot.Position = before;
        shot.Bounce(v => new Vector2(flipX ? -v.X : v.X, flipY ? -v.Y : v.Y));
        return true;
    }

    /// <summary>The shot goes off where it is: its blast, the systems it switches off and what it bursts into.</summary>
    private void Explode(ProjectileState shot, ShipState? struck, DefenseSatelliteState? struckSatellite)
    {
        if (shot.Weapon.Blast is { } blast) ApplyBlast(shot, blast, struck, struckSatellite);
        if (shot.Weapon.Disables is { } off) Disable(shot.Position, off, shot.OwnerShipId, shot.Weapon.Blast?.HurtsOwner == true);
        if (shot.Weapon.Fragments is not { } fragments) return;
        // The pieces start on the near side of the surface. At a grazing angle a short step back does not leave the wall, so it grows.
        // A shot can also stand still: one that keeps its ship's speed, fired backwards.
        var back = shot.Velocity == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(shot.Velocity) * SurfaceGap;
        var origin = shot.Position - back;
        for (var i = 0; i < 6 && Map?.IsBlocked(origin) == true; i++) origin = shot.Position - (back *= 2);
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
            if (ship.IsDestroyed || IsSafe(ship) || ReferenceEquals(ship, Player) && PlayerOutOfGame) continue;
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
