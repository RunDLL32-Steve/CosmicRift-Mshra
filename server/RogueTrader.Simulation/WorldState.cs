using System.Numerics;
using RogueTrader.GameData;

namespace RogueTrader.Simulation;

public sealed class ShipState
{
    public string Id { get; }
    public ShipDefinition Definition { get; internal set; }
    public WeaponDefinition Weapon { get; internal set; }
    /// <summary>The bomb projector in the ship's bomb slot; null when it carries none.</summary>
    public WeaponDefinition? Bomb { get; internal set; }
    /// <summary>The launcher in the ship's missile slot; null when it carries none.</summary>
    public WeaponDefinition? Missile { get; internal set; }
    /// <summary>The weapon in the ship's defensive slot; null when it carries none.</summary>
    public WeaponDefinition? Defense { get; internal set; }
    public Vector2 Position { get; internal set; }
    public Vector2 Velocity { get; internal set; }
    public float Heading { get; internal set; }
    public float Radius => Definition.Radius;
    public float Hull { get; internal set; }
    public float Shield { get; internal set; }
    public float Energy { get; internal set; }
    public bool IsDestroyed => Hull <= 0;
    /// <summary>True when the last motion step thrust with the hull's Shift boost (and paid its energy).</summary>
    public bool IsHyperEngaged { get; internal set; }
    /// <summary>
    /// What protects the hull: energy for a ship whose energy is its shield (<see cref="ShipDefense.EnergyShield"/>), otherwise the
    /// separate shield pool.
    /// </summary>
    public float ShieldLeft => Definition.Defense.EnergyShield ? Energy : Shield;
    public string? LastDamagedByShipId { get; internal set; }
    public string? DestroyedByShipId { get; internal set; }
    public string? LastDamageWeaponId { get; internal set; }
    public DamageType? LastDamageType { get; internal set; }
    internal long NextFireTick { get; set; }
    /// <summary>The bomb projector waits out its own delay, apart from the gun's.</summary>
    internal long NextBombTick { get; set; }
    /// <summary>The missile launcher waits out its own delay too.</summary>
    internal long NextMissileTick { get; set; }
    /// <summary>So does the defensive weapon.</summary>
    internal long NextDefenseTick { get; set; }
    internal ClipState GunClip { get; } = new();
    internal ClipState BombClip { get; } = new();
    internal ClipState MissileClip { get; } = new();
    internal ClipState DefenseClip { get; } = new();

    /// <summary>First tick at which the ship's energy recharges again after a disabling hit; the same for firing, thrust and turning.</summary>
    public long RechargeOffUntil { get; internal set; }
    public long FireOffUntil { get; internal set; }
    public long ThrustOffUntil { get; internal set; }
    public long TurnOffUntil { get; internal set; }

    /// <summary>Back to full hull, shield and energy with no damage history (target group respawn).</summary>
    internal void Revive(Vector2 position, float heading)
    {
        Position = position;
        Heading = heading;
        Velocity = Vector2.Zero;
        Hull = Definition.Defense.MaximumHull;
        Shield = Definition.Defense.MaximumShield;
        Energy = Definition.Reactor.MaximumEnergy;
        LastDamagedByShipId = DestroyedByShipId = LastDamageWeaponId = null;
        LastDamageType = null;
        RechargeOffUntil = FireOffUntil = ThrustOffUntil = TurnOffUntil = 0;
    }

    internal ShipState(string id, ShipDefinition definition, WeaponDefinition weapon, Vector2 position, float heading)
    {
        Id = id;
        Definition = definition;
        Weapon = weapon;
        Position = position;
        Heading = heading;
        Hull = definition.Defense.MaximumHull;
        Shield = definition.Defense.MaximumShield;
        Energy = definition.Reactor.MaximumEnergy;
    }
}

/// <summary>How far one weapon slot's clip (<see cref="WeaponClip"/>) is spent.</summary>
internal sealed class ClipState
{
    public int Used { get; private set; }
    public long FullAt { get; private set; }

    /// <summary>Whether the clip has a shot at <paramref name="tick"/>; a refill that is due happens first.</summary>
    public bool HasShot(WeaponClip? clip, long tick)
    {
        if (Used > 0 && tick >= FullAt) Used = 0;
        return clip is null || Used < clip.Shots;
    }

    public void Spend(WeaponClip? clip, long tick)
    {
        if (clip is null) return;
        if (Used++ == 0) FullAt = tick + Math.Max(1, (int)MathF.Ceiling(clip.ReloadSeconds * WorldSimulation.TickRate));
    }

    /// <summary>The shots spent and the ticks until the refill at <paramref name="tick"/>; both 0 for a full clip.</summary>
    public (int Used, long TicksLeft) SpentAt(long tick) => Used > 0 && FullAt > tick ? (Used, FullAt - tick) : (0, 0);

    /// <summary>Continues a clip that <see cref="SpentAt"/> described in another world.</summary>
    public void Restore(int used, long fullAt) => (Used, FullAt) = (used, fullAt);
}

/// <summary>One target destruction: which target, which ship fired the destroying projectile, and the tick it happened on.</summary>
/// <param name="Wave">Which respawn of the target group the target belonged to (0 for the first group).</param>
public sealed record TargetKill(string TargetId, string KillerShipId, long Tick, int Wave = 0);

public enum CombatEventKind { Hit, Kill, Respawn }

/// <param name="TargetShipId">Ship hit, killed or respawned.</param>
/// <param name="ShooterShipId">Ship whose weapon caused it (killer on Respawn; empty if unknown).</param>
/// <param name="WeaponId">Weapon id.</param>
/// <param name="DamageType">Weapon damage type; null for untyped.</param>
/// <param name="Damage">Weapon damage on Hit/Kill; 0 on Respawn.</param>
public sealed record CombatEvent(CombatEventKind Kind, string TargetShipId, string ShooterShipId, string WeaponId, DamageType? DamageType, long Tick, float Damage);

public sealed class AsteroidState
{
    public string Id { get; }
    public Vector2 Position { get; }
    public float Radius { get; }

    public string? ResourceItemId { get; internal set; }
    public int ResourceQuantity { get; internal set; }

    internal AsteroidState(AsteroidDefinition definition)
    {
        Id = definition.Id;
        Position = new Vector2(definition.X, definition.Y);
        Radius = definition.Radius;
    }
}

public sealed class ProjectileState
{
    public long Id { get; }
    public string OwnerShipId { get; }
    public string WeaponId { get; }
    public WeaponDefinition Weapon { get; }
    public Vector2 Position { get; internal set; }
    public Vector2 Velocity => Drift + Own;
    /// <summary>The part of the velocity the shot took over from what fired it. A curving shot turns only its own part, so it circles the moving ship.</summary>
    internal Vector2 Drift { get; private set; }
    /// <summary>The part of the velocity its own launch gave it.</summary>
    internal Vector2 Own { get; private set; }
    public int BouncesLeft { get; private set; }
    /// <summary>False while the shot still flies through ships (<see cref="WeaponDefinition.ArmSeconds"/>).</summary>
    public bool IsArmed => AgeTicks >= _armTicks;
    private readonly int _armTicks;
    public float Radius { get; }
    public float Damage { get; }
    /// <summary>The weapon's shield drain per hit; null for a weapon under the NEW point-for-point absorption rule.</summary>
    public float? ShieldDrain { get; }
    /// <summary>The weapon's hull damage type, which the target's armour protects against; null for an untyped weapon.</summary>
    public DamageType? DamageType { get; }
    /// <summary>The blast that reaches other ships where the shot hits; null for a shot that only hurts the ship it strikes.</summary>
    public WeaponBlast? Blast { get; }
    public int AgeTicks { get; internal set; }
    public int LifetimeTicks { get; }

    internal ProjectileState(long id, string ownerId, WeaponDefinition weapon, Vector2 position, Vector2 velocity, Vector2 drift = default)
    {
        Id = id;
        OwnerShipId = ownerId;
        WeaponId = weapon.Id;
        Weapon = weapon;
        Position = position;
        Own = velocity;
        Drift = drift;
        BouncesLeft = weapon.Bounces ?? 0;
        _armTicks = (int)MathF.Ceiling((weapon.ArmSeconds ?? 0) * WorldSimulation.TickRate);
        Radius = weapon.ProjectileRadius;
        Damage = weapon.Damage;
        ShieldDrain = weapon.ShieldDrain;
        DamageType = weapon.DamageType;
        Blast = weapon.Blast;
        LifetimeTicks = Math.Max(1, (int)MathF.Ceiling(weapon.LifetimeSeconds * WorldSimulation.TickRate));
    }

    /// <summary>Turns the shot by this tick's part of its curve.</summary>
    internal void Steer()
    {
        if (Weapon.Curve is not { } curve) return;
        var turn = curve.TurnedAt((AgeTicks + 1) * WorldSimulation.TickDuration) - curve.TurnedAt(AgeTicks * WorldSimulation.TickDuration);
        if (turn != 0) Own = Vector2.Transform(Own, Matrix3x2.CreateRotation(turn));
    }

    /// <summary>
    /// Throws the shot back off a surface: <paramref name="reflect"/> turns each part of its velocity, and both keep the weapon's
    /// <see cref="WeaponDefinition.BounceSpeedShare"/>.
    /// </summary>
    internal void Bounce(Func<Vector2, Vector2> reflect)
    {
        BouncesLeft--;
        var kept = Weapon.BounceSpeedShare ?? 1;
        Own = reflect(Own) * kept;
        Drift = reflect(Drift) * kept;
    }
}

/// <summary>A pile of one item in space. Quantity falls as the player collects it; the pile is removed at zero.</summary>
public sealed class CollectibleState
{
    public string Id { get; }
    public string ItemId { get; }
    public int Quantity { get; internal set; }
    public Vector2 Position { get; }
    public float Radius { get; }
    /// <summary>Mineral clock tick at which an unpicked drop vanishes; null for a pile that never expires.</summary>
    public long? ExpiresAt { get; internal set; }
    /// <summary>
    /// The pilot whose destroyed hull left this pile (RT-F043); that pilot's ship never collects it, anyone else's can. Null for
    /// every other pile.
    /// </summary>
    public string? DroppedBy { get; internal init; }
    /// <summary>The origin (computer) the dying pilot played from; no pilot from it collects this wreck. Null for every other pile.</summary>
    public string? DroppedFrom { get; internal init; }

    internal CollectibleState(CollectibleSpawn spawn)
    {
        Id = spawn.Id;
        ItemId = spawn.ItemId;
        Quantity = spawn.Quantity;
        Position = new Vector2(spawn.X, spawn.Y);
        Radius = spawn.Radius;
    }
}

