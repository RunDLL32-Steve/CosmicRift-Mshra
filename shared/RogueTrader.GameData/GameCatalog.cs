using System.Text.Json;

namespace RogueTrader.GameData;

/// <summary>Validated external configuration shared by the client and authoritative simulation.</summary>
public sealed class GameCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };

    public ShipDefinition Ship { get; }
    public WeaponDefinition Weapon { get; }
    public SectorDefinition Sector { get; }

    public GameCatalog(ShipDefinition ship, WeaponDefinition weapon, SectorDefinition sector)
    {
        ArgumentNullException.ThrowIfNull(ship);
        ArgumentNullException.ThrowIfNull(weapon);
        ArgumentNullException.ThrowIfNull(sector);
        Ship = ship;
        Weapon = weapon;
        Sector = sector;
        Validate();
    }

    public static GameCatalog FromJson(string shipJson, string weaponJson, string sectorJson) => new(
        Deserialize<ShipDefinition>(shipJson),
        Deserialize<WeaponDefinition>(weaponJson),
        Deserialize<SectorDefinition>(sectorJson));

    /// <summary>Reads a ship definition alone (for example to find the weapon it starts with); validated when a catalog is built.</summary>
    public static ShipDefinition ShipFromJson(string json) => Deserialize<ShipDefinition>(json);

    /// <summary>Reads a weapon definition alone (for example a gun the ship can be refitted with); validated when a catalog is built.</summary>
    public static WeaponDefinition WeaponFromJson(string json) => Deserialize<WeaponDefinition>(json);

    /// <summary>The same ship and sector with another gun fitted.</summary>
    public GameCatalog WithWeapon(WeaponDefinition weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        return new GameCatalog(Ship with { WeaponId = weapon.Id }, weapon, Sector);
    }

    private static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, JsonOptions) ?? throw new JsonException($"Empty {typeof(T).Name} definition.");

    /// <summary>Checks one weapon, the shots it fires and what they burst into.</summary>
    public static void ValidateWeapon(WeaponDefinition weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        RequireId(weapon.Id, "weapon");
        // A pellet left behind (the Wake Caster) has no speed of its own, only a share of its ship's.
        if (weapon.MuzzleVelocity != 0 || weapon.InheritedVelocityShare is null) Positive(weapon.MuzzleVelocity, "muzzle velocity");
        Positive(weapon.ProjectileRadius, "projectile radius");
        // A carrier or a disabling shot may do no hull damage itself.
        if (weapon.Fragments is null && weapon.Disables is null) Positive(weapon.Damage, "damage");
        else Nonnegative(weapon.Damage, "damage");
        if (weapon.ShieldDrain is { } drain) Nonnegative(drain, "shield drain");
        Positive(weapon.CooldownSeconds, "cooldown");
        Nonnegative(weapon.EnergyCost, "energy cost");
        Positive(weapon.LifetimeSeconds, "projectile lifetime");
        if (weapon.InheritedVelocityShare is { } share && !(share is >= 0 and <= 2))
            throw new ArgumentException("The inherited velocity share must be from 0 to 2.");
        if (weapon.Ammo is { } ammo)
        {
            RequireId(ammo.ItemId, "ammunition item");
            if (ammo.PerShot < 1) throw new ArgumentException($"Weapon '{weapon.Id}' must use at least one unit of ammunition per shot.");
        }
        if (weapon.Blast is { } blast)
        {
            Nonnegative(blast.HullRadius, "blast hull radius");
            Nonnegative(blast.HullOuter, "blast outer hull damage");
            Nonnegative(blast.DrainRadius, "blast drain radius");
            Nonnegative(blast.DrainOuter, "blast outer drain");
            Positive(blast.Reach, "blast radius");
            if (blast.DrainRadius > 0 && weapon.ShieldDrain is null)
                throw new ArgumentException($"Weapon '{weapon.Id}' has a blast drain radius but no shield drain.");
        }
        if (weapon.Clip is { } clip)
        {
            if (clip.Shots < 1) throw new ArgumentException($"Weapon '{weapon.Id}' needs a clip of at least one shot.");
            Positive(clip.ReloadSeconds, "clip reload");
        }
        if (weapon.Spread is { } spread) Finite(spread.FromDegrees, spread.ToDegrees);
        if (weapon.Curve is { } curve)
        {
            Finite(curve.DegreesPerSecond, curve.DegreesPerSecondSquared);
            Nonnegative(curve.StartSeconds, "curve start");
            if (!(curve.EndSeconds >= curve.StartSeconds && float.IsFinite(curve.EndSeconds))) throw new ArgumentException($"Weapon '{weapon.Id}' has a curve that ends before it starts.");
        }
        if (weapon.ArmSeconds is { } arm) Nonnegative(arm, "arm time");
        if (weapon.Bounces is < 0) throw new ArgumentException($"Weapon '{weapon.Id}' cannot bounce a negative number of times.");
        if (weapon.BounceSpeedShare is { } kept && !(kept is >= 0 and <= 1)) throw new ArgumentException($"Weapon '{weapon.Id}' must keep between none and all of its speed at a bounce.");
        if (weapon.Disables is { } off)
        {
            Positive(off.Radius, "disable radius");
            Nonnegative(off.RechargeSeconds, "stopped recharge");
            Nonnegative(off.FireSeconds, "stopped fire");
            Nonnegative(off.ThrustSeconds, "stopped thrust");
            Nonnegative(off.TurnSeconds, "stopped turning");
        }
        foreach (var shot in (weapon.Shots ?? []).Concat(weapon.Fragments ?? []))
        {
            ArgumentNullException.ThrowIfNull(shot);
            if (shot.Count is < 1 or > 32) throw new ArgumentException($"Weapon '{weapon.Id}' has a shot count of {shot.Count}; it must be 1 to 32.");
            Finite(shot.Right, shot.Forward, shot.AngleDegrees);
            ValidateWeapon(shot.Projectile);
        }
    }

    private void Validate()
    {
        RequireId(Ship.Id, "ship");
        RequireId(Weapon.Id, "weapon");
        RequireId(Sector.Id, "sector");
        ArgumentNullException.ThrowIfNull(Ship.Physics);
        ArgumentNullException.ThrowIfNull(Ship.Defense);
        ArgumentNullException.ThrowIfNull(Ship.Reactor);
        ArgumentNullException.ThrowIfNull(Ship.Cargo);
        if (Ship.Cargo.Capacity <= 0) throw new ArgumentException("Ship cargo capacity must be positive.");
        ArgumentNullException.ThrowIfNull(Sector.PlayerSpawn);
        ArgumentNullException.ThrowIfNull(Sector.Targets);
        ArgumentNullException.ThrowIfNull(Sector.Asteroids);
        Positive(Ship.Radius, "ship radius");
        Positive(Ship.Physics.Mass, "mass");
        Nonnegative(Ship.Physics.ForwardThrust, "forward thrust");
        Nonnegative(Ship.Physics.ReverseThrust, "reverse thrust");
        Nonnegative(Ship.Physics.StrafeThrust, "strafe thrust");
        Nonnegative(Ship.Physics.RotationSpeed, "rotation speed");
        Positive(Ship.Physics.MaximumSpeed, "maximum speed");
        Nonnegative(Ship.Physics.AsteroidRestitution, "restitution");
        if (Ship.Physics.AsteroidRestitution > 1)
            throw new ArgumentException("Asteroid restitution must be between zero and one.");
        Positive(Ship.Defense.MaximumHull, "hull");
        Nonnegative(Ship.Defense.MaximumShield, "shield");
        ValidateArmor(Ship.Defense.Armor);
        Nonnegative(Ship.Reactor.MaximumEnergy, "energy");
        Nonnegative(Ship.Reactor.EnergyRegenerationPerSecond, "energy regeneration");
        if (Ship.Defense.EnergyShield && Ship.Defense.MaximumShield != 0)
            throw new ArgumentException("A ship whose energy is its shield has no separate shield pool (maximum shield must be 0).");
        if (Ship.WeaponId is { } weaponId && !string.Equals(weaponId, Weapon.Id, StringComparison.Ordinal))
            throw new ArgumentException($"Ship '{Ship.Id}' starts with weapon '{weaponId}', not '{Weapon.Id}'.");
        if (Ship.Wreck is { } wreck)
        {
            if (string.IsNullOrWhiteSpace(wreck.ItemId)) throw new ArgumentException($"Ship '{Ship.Id}' drops a wreck with no item id.");
            if (wreck.Quantity <= 0) throw new ArgumentException($"Ship '{Ship.Id}' drops a wreck quantity of {wreck.Quantity}; it must be positive.");
        }
        if (Ship.Hyper is { } hyper) ValidateHyper(hyper, Ship.Physics.Mass, "hyper");
        if (Ship.Terrains is { } terrains)
        {
            var seen = new HashSet<int>();
            foreach (var flight in terrains)
            {
                ArgumentNullException.ThrowIfNull(flight);
                ArgumentNullException.ThrowIfNull(flight.Physics);
                if (flight.Terrain is < 1 or > 15) throw new ArgumentException("A terrain flight entry needs a terrain number from 1 to 15.");
                if (!seen.Add(flight.Terrain)) throw new ArgumentException($"Terrain {flight.Terrain} has more than one flight entry.");
                var name = $"terrain {flight.Terrain}";
                if (flight.Physics.Mass != Ship.Physics.Mass) throw new ArgumentException($"The {name} flight must keep the hull's mass.");
                Nonnegative(flight.Physics.ForwardThrust, name + " forward thrust");
                Nonnegative(flight.Physics.ReverseThrust, name + " reverse thrust");
                Nonnegative(flight.Physics.StrafeThrust, name + " strafe thrust");
                Nonnegative(flight.Physics.RotationSpeed, name + " rotation speed");
                Positive(flight.Physics.MaximumSpeed, name + " maximum speed");
                if (flight.Physics.MaximumSpeed > Ship.Physics.MaximumSpeed)
                    throw new ArgumentException($"The {name} top speed must not exceed the hull's open-space top speed.");
                if (!(flight.Physics.AsteroidRestitution is >= 0 and <= 1))
                    throw new ArgumentException($"The {name} restitution must be between zero and one.");
                // Bounded well below a whole tick's worth of speed (0.1 per 10 ms is raw RollFriction 320; Rogue uses 30 and 45).
                if (!(flight.FrictionPerTenMilliseconds >= 0 && flight.FrictionPerTenMilliseconds * 10 < 1))
                    throw new ArgumentException($"The {name} friction must be at least 0 and below 0.1 per 10 ms.");
                FiniteDerived(flight.Physics.ForwardThrust / flight.Physics.Mass, name + " forward acceleration");
                FiniteDerived(flight.Physics.ReverseThrust / flight.Physics.Mass, name + " reverse acceleration");
                FiniteDerived(flight.Physics.StrafeThrust / flight.Physics.Mass, name + " strafe acceleration");
                if (flight.Hyper is { } terrainHyper)
                {
                    ValidateHyper(terrainHyper, Ship.Physics.Mass, name + " hyper");
                    if (terrainHyper.MaximumSpeed > MathF.Max(Ship.Physics.MaximumSpeed, Ship.Hyper?.MaximumSpeed ?? 0))
                        throw new ArgumentException($"The {name} hyper top speed must not exceed the hull's open-space speeds.");
                }
            }
        }
        ValidateWeapon(Weapon);
        // Finite individual JSON values can still overflow the arithmetic used by simulation.
        FiniteDerived(Ship.Physics.ForwardThrust / Ship.Physics.Mass, "forward acceleration");
        FiniteDerived(Ship.Physics.ReverseThrust / Ship.Physics.Mass, "reverse acceleration");
        FiniteDerived(Ship.Physics.StrafeThrust / Ship.Physics.Mass, "strafe acceleration");
        FiniteSquared(Ship.Physics.MaximumSpeed, "maximum speed");
        FiniteSquared(Ship.Radius, "ship radius");
        FiniteSquared(Weapon.ProjectileRadius, "projectile radius");
        FiniteSquared(Weapon.MuzzleVelocity + (Weapon.InheritsShipVelocity ? MathF.Max(Ship.Physics.MaximumSpeed, Ship.Hyper?.MaximumSpeed ?? 0) : 0),
            "maximum projectile speed");
        Finite(Sector.PlayerSpawn.X, Sector.PlayerSpawn.Y, Sector.PlayerSpawn.Heading,
            Sector.PlayerSpawn.VelocityX, Sector.PlayerSpawn.VelocityY);
        var identifiers = new HashSet<string>(StringComparer.Ordinal) { "player" };
        foreach (var target in Sector.Targets)
        {
            ArgumentNullException.ThrowIfNull(target);
            RequireId(target.Id, "target");
            if (!identifiers.Add(target.Id))
                throw new ArgumentException($"Duplicate entity ID: {target.Id}.");
            Positive(target.Radius, "target radius");
            ValidateArmor(target.Armor);
            FiniteSquared(target.Radius + Weapon.ProjectileRadius, "projectile/target collision radius");
            Positive(target.Hull, "target hull");
            Nonnegative(target.Shield, "target shield");
            Finite(target.X, target.Y, target.Heading);
        }
        Nonnegative(Sector.TargetRespawnSeconds, "target respawn seconds");
        if (Sector.TargetRespawnSeconds * 60 > int.MaxValue) throw new ArgumentException("target respawn seconds is too large.");
        foreach (var asteroid in Sector.Asteroids)
        {
            ArgumentNullException.ThrowIfNull(asteroid);
            RequireId(asteroid.Id, "asteroid");
            if (!identifiers.Add(asteroid.Id))
                throw new ArgumentException($"Duplicate entity ID: {asteroid.Id}.");
            Positive(asteroid.Radius, "asteroid radius");
            FiniteSquared(asteroid.Radius + MathF.Max(Ship.Radius, Weapon.ProjectileRadius),
                "asteroid collision radius");
            Finite(asteroid.X, asteroid.Y);
        }
    }

    private static void RequireId(string id, string kind)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException($"The {kind} definition requires an ID.");
    }

    private static void ValidateHyper(ShipHyper hyper, float mass, string name)
    {
        Nonnegative(hyper.ForwardThrust, name + " forward thrust");
        Nonnegative(hyper.ReverseThrust, name + " reverse thrust");
        Positive(hyper.MaximumSpeed, name + " maximum speed");
        Nonnegative(hyper.EnergyPerSecond, name + " energy per second");
        FiniteDerived(hyper.ForwardThrust / mass, name + " forward acceleration");
        FiniteDerived(hyper.ReverseThrust / mass, name + " reverse acceleration");
        FiniteSquared(hyper.MaximumSpeed, name + " maximum speed");
    }

    private static void Positive(float value, string name)
    {
        if (!float.IsFinite(value) || value <= 0)
            throw new ArgumentException($"{name} must be finite and positive.");
    }

    private static void ValidateArmor(ShipArmor? armor)
    {
        if (armor is null) return;
        foreach (var type in Enum.GetValues<DamageType>())
        {
            var protection = armor.For(type);
            Nonnegative(protection.Ignore, $"{type} armour ignore");
            Nonnegative(protection.Reduction, $"{type} armour reduction");
            if (protection.Reduction > 1) throw new ArgumentException($"{type} armour reduction must be between zero and one.");
        }
    }

    private static void Nonnegative(float value, string name)
    {
        if (!float.IsFinite(value) || value < 0)
            throw new ArgumentException($"{name} must be finite and nonnegative.");
    }

    private static void FiniteDerived(float value, string name)
    {
        if (!float.IsFinite(value))
            throw new ArgumentException($"Derived {name} must remain finite.");
    }

    private static void FiniteSquared(float value, string name) => FiniteDerived(value * value, $"{name} squared");
    private static void Finite(params float[] values)
    {
        if (values.Any(value => !float.IsFinite(value)))
            throw new ArgumentException("Coordinates, heading, and velocity must be finite.");
    }
}

