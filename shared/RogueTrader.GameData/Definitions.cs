namespace RogueTrader.GameData;

// Numeric defaults are provisional Rogue Trader 2.0 values, not historical statistics.
public sealed record ShipDefinition
{
    public string Id { get; init; } = "starter_interceptor";
    public string Name { get; init; } = "Interceptor";
    public string EvidenceClassification { get; init; } = "NEW";
    public float Radius { get; init; } = 14;
    public ShipPhysics Physics { get; init; } = new();
    public ShipDefense Defense { get; init; } = new();
    public ShipReactor Reactor { get; init; } = new();
    public ShipCargo Cargo { get; init; } = new();
    /// <summary>
    /// The Shift boost (original "hyper thrust"); null when the hull has none. While it is engaged the ship thrusts and tops out
    /// with these values instead of <see cref="Physics"/> and pays energy for it.
    /// </summary>
    public ShipHyper? Hyper { get; init; }
    /// <summary>
    /// Flight inside map terrains other than open space (docks, trade zones), one entry per terrain the hull flies differently in;
    /// null or a terrain left out means the ship flies with <see cref="Physics"/> and <see cref="Hyper"/> there.
    /// </summary>
    public IReadOnlyList<ShipTerrainFlight>? Terrains { get; init; }
    /// <summary>
    /// Id of the weapon the hull starts with (a file <c>data/weapons/&lt;file&gt;</c> is named by the roster loader); null means the
    /// NEW Plasma cannon fixture (<c>plasma_cannon</c>).
    /// </summary>
    public string? WeaponId { get; init; }
    /// <summary>
    /// What the hull itself leaves where it is destroyed, next to the cargo it spills (original VEH f[68] DropItemId and f[69]
    /// DropQuantity, RT-F043); null when the hull drops nothing.
    /// </summary>
    public ShipWreck? Wreck { get; init; }
    /// <summary>Where the values come from (derived original hulls name their source rows; null for hand-written fixtures).</summary>
    public string? Source { get; init; }
    /// <summary>Values that are placeholders rather than original data, one note each (null when there are none listed).</summary>
    public IReadOnlyList<string>? NewValues { get; init; }

    /// <summary>The flight entry for map terrain <paramref name="terrain"/>, or null when the ship flies its open-space values there.</summary>
    public ShipTerrainFlight? TerrainFlight(int terrain)
    {
        if (terrain == 0 || Terrains is null) return null;
        foreach (var flight in Terrains)
            if (flight.Terrain == terrain) return flight;
        return null;
    }
}

/// <summary>
/// How a hull flies inside one map terrain (original VEH terrain speed block, F12). While the ship's centre is on a tile of
/// <see cref="Terrain"/>, these values replace the hull's open-space <see cref="ShipDefinition.Physics"/> and
/// <see cref="ShipDefinition.Hyper"/>, and the ship loses <see cref="FrictionPerTenMilliseconds"/> of its speed every 10 ms.
/// </summary>
public sealed record ShipTerrainFlight
{
    /// <summary>Map terrain number, 1..15 (0 is open space and always flies the hull's own values).</summary>
    public int Terrain { get; init; }
    public ShipPhysics Physics { get; init; } = new();
    /// <summary>
    /// Share of the speed taken away every 10 ms; 0 is no drag. A step of <c>s</c> milliseconds keeps
    /// <c>1 − FrictionPerTenMilliseconds × s / 10</c> of the speed (the emulator's friction formula).
    /// </summary>
    public float FrictionPerTenMilliseconds { get; init; }
    /// <summary>The boost inside this terrain; null means the boost does not work here.</summary>
    public ShipHyper? Hyper { get; init; }
    public string? Source { get; init; }
}

/// <summary>
/// The item a destroyed hull leaves behind (RT-F043): every original player hull's VEH f[68..69] is 2008 x1, ITM row 87
/// Wreckage, as NWS/Rogue.nws row 41 says ("leave a small piece of wreckage where you were").
/// </summary>
public sealed record ShipWreck
{
    /// <summary>Cargo item id of the dropped item (the ITM id as text, as the station's cargo catalog keys it).</summary>
    public string ItemId { get; init; } = "";
    public int Quantity { get; init; }
    public string? Source { get; init; }
}

/// <summary>
/// The most cargo weight the hull can hold, in raw ITM weight units (the ITM item weights use the same scale). The default is the
/// original Asp's VEH f[48] StopWeight (2,500,000), the hull the original gives a new pilot (RPG row 1); reading StopWeight as a
/// hard cap is NEW (RT-F030 keeps the NormalWeight encumbrance formula open).
/// </summary>
public sealed record ShipCargo
{
    public long Capacity { get; init; } = 2_500_000;
    public string? Source { get; init; }
}

public sealed record ShipPhysics
{
    public float Mass { get; init; } = 100;
    public float ForwardThrust { get; init; } = 12000;
    public float ReverseThrust { get; init; } = 12000;
    /// <summary>NEW default zero for legacy fixtures; original hulls derive this force from VEH StrafeThrust.</summary>
    public float StrafeThrust { get; init; }
    public float RotationSpeed { get; init; } = 3.3f;
    public float MaximumSpeed { get; init; } = 360;
    public float AsteroidRestitution { get; init; } = 0.25f;
}

public sealed record ShipDefense
{
    public float MaximumHull { get; init; } = 100;
    public float MaximumShield { get; init; } = 50;
    /// <summary>
    /// True when the ship's energy is its shield, as in the original (CFG <c>EnergyShieldMode=2</c>; NWS/Rogue.nws rows 39-41 and
    /// 131): while any energy is left a hit drains energy and does no hull damage, and only a ship with no energy left takes hull
    /// damage. Such a ship has no separate shield pool, so <see cref="MaximumShield"/> must be 0.
    /// </summary>
    public bool EnergyShield { get; init; }
    /// <summary>Protection against each type of hull damage (RT-F041); null means none.</summary>
    public ShipArmor? Armor { get; init; }
}

/// <summary>
/// The three types of hull damage (NWS/Rogue.nws row 133: "All weapons will do one of 3 types of Hull Point Damage: Kinetic,
/// Explosive or Energy"). Energy is the field the InfantryOnline emulator calls "electronic".
/// </summary>
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<DamageType>))]
public enum DamageType
{
    Kinetic,
    Explosive,
    Energy,
}

/// <summary>
/// Protection against one damage type: <see cref="Ignore"/> hull points are taken off each hit first, then
/// <see cref="Reduction"/> (a fraction from 0 to 1) of what is left is stopped. This is the order of the InfantryOnline
/// emulator's vehicle armour (<c>(gross - SelfIgnore) * (1 - SelfReduction / 1000)</c>).
/// </summary>
public sealed record ArmorProtection
{
    public float Ignore { get; init; }
    public float Reduction { get; init; }

    public static ArmorProtection None { get; } = new();

    public ArmorProtection Plus(ArmorProtection other) =>
        new() { Ignore = Ignore + other.Ignore, Reduction = Reduction + other.Reduction };
}

/// <summary>A ship's protection against each type of hull damage (RT-F041).</summary>
public sealed record ShipArmor
{
    public ArmorProtection Kinetic { get; init; } = ArmorProtection.None;
    public ArmorProtection Explosive { get; init; } = ArmorProtection.None;
    public ArmorProtection Energy { get; init; } = ArmorProtection.None;

    public ArmorProtection For(DamageType type) => type switch
    {
        DamageType.Kinetic => Kinetic,
        DamageType.Explosive => Explosive,
        DamageType.Energy => Energy,
        _ => ArmorProtection.None,
    };

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsNone => Kinetic == ArmorProtection.None && Explosive == ArmorProtection.None && Energy == ArmorProtection.None;

    /// <summary>Both protections added type by type (a hull's own armour plus an armour upgrade); null when both are null.</summary>
    public static ShipArmor? Combine(ShipArmor? a, ShipArmor? b) =>
        a is null ? b : b is null ? a : new ShipArmor
        {
            Kinetic = a.Kinetic.Plus(b.Kinetic),
            Explosive = a.Explosive.Plus(b.Explosive),
            Energy = a.Energy.Plus(b.Energy),
        };

    /// <summary>
    /// The hull damage that gets through: <paramref name="damage"/> less the ignored points, less the reduced fraction of the rest,
    /// never below 0 and never above <paramref name="damage"/>. An untyped weapon (null) or a ship with no armour takes it all.
    /// </summary>
    public static float HullDamage(float damage, DamageType? type, ShipArmor? armor)
    {
        if (type is not { } t || armor is null || damage <= 0) return damage;
        var p = armor.For(t);
        var reduction = Math.Clamp(p.Reduction, 0f, 1f);
        return MathF.Min(damage, MathF.Max(0, damage - MathF.Max(0, p.Ignore)) * (1 - reduction));
    }
}

/// <summary>
/// The Shift boost of a hull. Thrusts are forces like <see cref="ShipPhysics.ForwardThrust"/> (divided by the hull's mass); the
/// boost applies only while the pilot thrusts and has at least one tick's worth of <see cref="EnergyPerSecond"/> left.
/// </summary>
public sealed record ShipHyper
{
    public float ForwardThrust { get; init; }
    public float ReverseThrust { get; init; }
    public float MaximumSpeed { get; init; }
    public float EnergyPerSecond { get; init; }
    /// <summary>
    /// False when energy stops recharging while the boost is engaged (the owner's rule for how the original hyper cost applies);
    /// true when the cost is taken from a still-running recharge.
    /// </summary>
    public bool RechargeWhileEngaged { get; init; }
    public string? Source { get; init; }
}

public sealed record ShipReactor
{
    public float MaximumEnergy { get; init; } = 100;
    public float EnergyRegenerationPerSecond { get; init; } = 20;
}

/// <summary>
/// How a shot's damage falls off around the point where it explodes, for a weapon whose blast reaches ships it did not strike.
/// Each radius is in pixels from the ship's edge. Damage falls in a straight line from the weapon's own value at the edge to the
/// outer value at the radius, and a ship farther away takes none (the InfantryOnline emulator's
/// <c>Vehicle.applyExplosionDamage</c>, bb97579).
/// </summary>
public sealed record WeaponBlast
{
    public float HullRadius { get; init; }
    /// <summary>Hull damage at <see cref="HullRadius"/>.</summary>
    public float HullOuter { get; init; }
    public float DrainRadius { get; init; }
    /// <summary>Shield drain at <see cref="DrainRadius"/>.</summary>
    public float DrainOuter { get; init; }
    /// <summary>Whether the blast also hurts the ship that fired (ITM damageMode 0, no target filter); mode 2 is enemies only.</summary>
    public bool HurtsOwner { get; init; }

    /// <summary>The farthest distance from a ship's edge at which the blast does anything.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public float Reach => MathF.Max(HullRadius, DrainRadius);

    /// <summary>The value at <paramref name="distance"/> pixels: <paramref name="inner"/> at 0, <paramref name="outer"/> at the radius, 0 beyond it.</summary>
    public static float At(float distance, float radius, float inner, float outer) =>
        radius <= 0 || distance > radius ? 0 : (inner - outer) * (1 - distance / radius) + outer;
}

/// <summary>The carried item a weapon uses up (ITM f[31] and f[32]): <see cref="PerShot"/> units of it leave the hold with every shot.</summary>
public sealed record WeaponAmmo(string ItemId, int PerShot);

/// <summary>
/// A clip that refills itself while the weapon goes on firing (ITM f[33] ammoCapacity and f[60] reloadDelayAsynchronous): the refill starts with
/// the first shot out of a full clip and fills the whole clip after <see cref="ReloadSeconds"/>. An empty clip does not fire.
/// </summary>
public sealed record WeaponClip(int Shots, float ReloadSeconds);

/// <summary>A random turn away from the aimed direction, drawn once per shot between the two angles (ITM f[97] and f[98]); positive is to the right.</summary>
public sealed record WeaponSpread(float FromDegrees, float ToDegrees);

/// <summary>A shot that turns in flight between two ages (ITM f[111] to f[114]). Positive turns to the right.</summary>
public sealed record WeaponCurve(float StartSeconds, float EndSeconds, float DegreesPerSecond, float DegreesPerSecondSquared)
{
    /// <summary>How far the shot has turned, in radians, at <paramref name="age"/> seconds.</summary>
    public float TurnedAt(float age)
    {
        var t = Math.Clamp(age, StartSeconds, EndSeconds) - StartSeconds;
        return (DegreesPerSecond * t + DegreesPerSecondSquared * t * t / 2) * MathF.PI / 180;
    }
}

/// <summary>
/// What a hit switches off, and for how long, on every ship whose edge is inside <see cref="Radius"/> (ITM f[134] to f[138], the anti-effects).
/// </summary>
public sealed record WeaponDisable(float Radius, float RechargeSeconds, float FireSeconds, float ThrustSeconds, float TurnSeconds);

/// <summary>
/// One of the shots a weapon fires at once, or that a shot bursts into: where it starts from (pixels to the right of and ahead of the
/// firing point), how far it is turned from the aimed direction, and <see cref="Count"/> equal ones.
/// </summary>
public sealed record WeaponShot(WeaponDefinition Projectile, float Right = 0, float Forward = 0, float AngleDegrees = 0, int Count = 1);

public sealed record WeaponDefinition
{
    public string Id { get; init; } = "plasma_cannon";
    public string Name { get; init; } = "Plasma cannon";
    public string EvidenceClassification { get; init; } = "NEW";
    public float MuzzleVelocity { get; init; } = 700;
    public float ProjectileRadius { get; init; } = 3;
    /// <summary>Hull damage of one hit. A weapon with no <see cref="ShieldDrain"/> lets a shield absorb it point for point (NEW).</summary>
    public float Damage { get; init; } = 28;
    /// <summary>
    /// Shield (or, for an <see cref="ShipDefense.EnergyShield"/> ship, energy) drained by one hit, under the original rule: a hit on
    /// a ship with any shield left drains it and does no hull damage; a hit on a ship with none does <see cref="Damage"/> to the
    /// hull. Null keeps the NEW rule, where the shield absorbs <see cref="Damage"/> point for point and the rest reaches the hull.
    /// </summary>
    public float? ShieldDrain { get; init; }
    /// <summary>The type of <see cref="Damage"/>, which armour protects against (RT-F041); null for an untyped NEW fixture.</summary>
    public DamageType? DamageType { get; init; }
    public float CooldownSeconds { get; init; } = 0.2f;
    public float EnergyCost { get; init; } = 6;
    public float LifetimeSeconds { get; init; } = 2.5f;
    public bool InheritsShipVelocity { get; init; } = true;
    /// <summary>The share of the ship's velocity a shot keeps when <see cref="InheritsShipVelocity"/> is on; null is all of it.</summary>
    public float? InheritedVelocityShare { get; init; }
    /// <summary>What each shot uses up; null for a weapon that only needs energy.</summary>
    public WeaponAmmo? Ammo { get; init; }
    /// <summary>The blast that reaches other ships where a shot hits something; null for a weapon that only hurts the ship it strikes.</summary>
    public WeaponBlast? Blast { get; init; }
    /// <summary>The clip the weapon fires from; null for one that only waits out its <see cref="CooldownSeconds"/>.</summary>
    public WeaponClip? Clip { get; init; }
    /// <summary>
    /// The shots fired together with one pull; null for a weapon that fires a single one with its own values. The weapon's own
    /// flight and damage values then only describe one of them.
    /// </summary>
    public IReadOnlyList<WeaponShot>? Shots { get; init; }
    public WeaponSpread? Spread { get; init; }
    public WeaponCurve? Curve { get; init; }
    /// <summary>Seconds after firing before the shot can strike a ship or structure (it flies through them until then); null is at once.</summary>
    public float? ArmSeconds { get; init; }
    /// <summary>How many times the shot bounces off walls and rocks before it explodes on one; null is never.</summary>
    public int? Bounces { get; init; }
    /// <summary>The share of its speed a shot keeps at each bounce; null is all of it.</summary>
    public float? BounceSpeedShare { get; init; }
    /// <summary>True for a shot that flies through walls and rocks; it still ends on a ship or structure.</summary>
    public bool? PassesThrough { get; init; }
    public WeaponDisable? Disables { get; init; }
    /// <summary>What the shot bursts into wherever it explodes; null for nothing.</summary>
    public IReadOnlyList<WeaponShot>? Fragments { get; init; }
    /// <summary>True for a shot that explodes when its life runs out; otherwise it vanishes.</summary>
    public bool? ExplodesAtEnd { get; init; }
    /// <summary>Where the values come from (derived original weapons name their ITM row; null for hand-written fixtures).</summary>
    public string? Source { get; init; }
    /// <summary>Values that are placeholders rather than original data, one note each.</summary>
    public IReadOnlyList<string>? NewValues { get; init; }
}

/// <summary>
/// A space mine (RT-F038): dropped where the ship is and left lying still, it goes off when another ship comes within
/// <see cref="ProximityRadius"/> of it and drains shields and damages hulls inside <see cref="BlastRadius"/>, falling linearly from
/// the inner value at its centre to the outer value at the blast's edge. <see cref="ItemId"/> names the cargo item each drop uses up.
/// </summary>
public sealed record MineDefinition
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>The cargo item one drop uses up (the mine is its own ammunition in the original data).</summary>
    public string ItemId { get; init; } = "";
    public float ProximityRadius { get; init; }
    public float BlastRadius { get; init; }
    public float ShieldDrainInner { get; init; }
    public float ShieldDrainOuter { get; init; }
    public float DamageInner { get; init; }
    public float DamageOuter { get; init; }
    /// <summary>Hull damage type (Kinetic, Explosive or Energy), which armour protects against by type (RT-F041).</summary>
    public DamageType? DamageType { get; init; }
    /// <summary>Seconds after the drop before the mine can go off (0: at once).</summary>
    public float ArmSeconds { get; init; }
    public float LifetimeSeconds { get; init; }
    public float DropIntervalSeconds { get; init; }
    /// <summary>Most mines of this mine's <see cref="LiveCategory"/> one pilot can have lying in space when they lay this one.</summary>
    public int MaxLivePerPlayer { get; init; }
    /// <summary>Mines with the same code count together towards <see cref="MaxLivePerPlayer"/> (ITM f[130]); 0 counts only its own kind.</summary>
    public int LiveCategory { get; init; }
    /// <summary>The ship systems its blast switches off; null for none.</summary>
    public WeaponDisable? Disables { get; init; }
    /// <summary>What it bursts into when it goes off; null for nothing.</summary>
    public IReadOnlyList<WeaponShot>? Fragments { get; init; }
    public string? Source { get; init; }
    public IReadOnlyList<string>? NewValues { get; init; }

    /// <summary>Throws when a value would break the simulation (no id, a negative or non-finite value, no life or no limit).</summary>
    public void Validate()
    {
        if (string.IsNullOrEmpty(Id) || string.IsNullOrEmpty(ItemId)) throw new ArgumentException("A mine needs an id and an item id.");
        foreach (var (value, what) in new[]
                 {
                     (ProximityRadius, "proximity radius"), (BlastRadius, "blast radius"), (ShieldDrainInner, "inner drain"),
                     (ShieldDrainOuter, "outer drain"), (DamageInner, "inner damage"), (DamageOuter, "outer damage"), (ArmSeconds, "arm time"),
                     (LifetimeSeconds, "lifetime"), (DropIntervalSeconds, "drop interval"),
                 })
            if (!float.IsFinite(value) || value < 0) throw new ArgumentException($"Mine '{Id}' {what} must be finite and not negative.");
        if (ProximityRadius <= 0 || BlastRadius <= 0 || LifetimeSeconds <= 0)
            throw new ArgumentException($"Mine '{Id}' needs a positive proximity radius, blast radius and lifetime.");
        if (MaxLivePerPlayer < 1) throw new ArgumentException($"Mine '{Id}' needs a live limit of at least 1.");
        // What it switches off and bursts into keeps the same limits as a weapon's.
        GameCatalog.ValidateWeapon(new WeaponDefinition { Id = Id, Disables = Disables, Fragments = Fragments });
    }
}

public sealed record SectorDefinition
{
    public string Id { get; init; } = "first_contact";
    public string Name { get; init; } = "First Contact";
    public string EvidenceClassification { get; init; } = "NEW";
    public SpawnDefinition PlayerSpawn { get; init; } = new();
    public IReadOnlyList<TargetDefinition> Targets { get; init; } = [];
    public IReadOnlyList<AsteroidDefinition> Asteroids { get; init; } = [];
    /// <summary>
    /// Seconds after the last target of the group is destroyed before the whole group respawns at its starting positions;
    /// 0 (the default) means targets never respawn. NEW/provisional practice-range rule.
    /// </summary>
    public float TargetRespawnSeconds { get; init; }
    /// <summary>
    /// File name (next to the sector file) of the tile map the sector is flown on, for example <c>rogue_map.json</c>; null for an
    /// open practice sector with no walls.
    /// </summary>
    public string? MapFile { get; init; }
    /// <summary>
    /// The teams a joining pilot can be put on, in the order they are filled (Steve, Nov 4 2026: the first pilot joins Cold
    /// Harbor, then pilots alternate so the teams stay even). Empty for a practice sector: every pilot uses <see cref="PlayerSpawn"/>.
    /// </summary>
    public IReadOnlyList<TeamDefinition> Teams { get; init; } = [];
    /// <summary>Where each part of a derived sector came from, and which parts are NEW. Not read by the simulation.</summary>
    public IReadOnlyList<string> Evidence { get; init; } = [];

    /// <summary>The spawn of a team, or <see cref="PlayerSpawn"/> when the sector has no such team.</summary>
    public SpawnDefinition SpawnOf(int team) => Teams.FirstOrDefault(t => t.Index == team)?.Spawn ?? PlayerSpawn;
}

/// <summary>
/// A team of the sector (CFG [TeamInfoN]): its name, how many pilots it takes, where it spawns and the station it calls home.
/// </summary>
public sealed record TeamDefinition
{
    /// <summary>The CFG team number (N of [TeamInfoN]).</summary>
    public int Index { get; init; }
    public string Name { get; init; } = "";
    /// <summary>CFG [TeamInfoN] MaxPlayers; a full team takes no more pilots.</summary>
    public int MaxPlayers { get; init; }
    public SpawnDefinition Spawn { get; init; } = new();
    /// <summary>Station id of the team's home store (see the station data); null when it has none.</summary>
    public string? HomeStationId { get; init; }
    /// <summary>
    /// False for a team that pilots only join by choice (RT-F053: Free Traders). Steve's balance rule (first pilot Cold Harbor, then
    /// the emptiest team) fills only teams where this is true. Defaults to true, so a team missing the key in older data is balanced.
    /// </summary>
    public bool AutoBalanced { get; init; } = true;
    /// <summary>True when the team has a home station/store (CFG has a station for it); Free Traders have none (RT-F053).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasHomeStation => HomeStationId is not null;
}

public sealed record SpawnDefinition
{
    public float X { get; init; }
    public float Y { get; init; }
    public float Heading { get; init; } = -MathF.PI / 2;
    public float VelocityX { get; init; }
    public float VelocityY { get; init; }
}

public sealed record TargetDefinition
{
    public string Id { get; init; } = "training_target";
    public float X { get; init; }
    public float Y { get; init; } = -280;
    public float Heading { get; init; } = MathF.PI / 2;
    public float Radius { get; init; } = 20;
    public float Hull { get; init; } = 100;
    public float Shield { get; init; } = 40;
    /// <summary>The target's protection against each hull damage type (RT-F041); null means none.</summary>
    public ShipArmor? Armor { get; init; }
}

public sealed record AsteroidDefinition
{
    public string Id { get; init; } = "asteroid";
    public float X { get; init; }
    public float Y { get; init; }
    public float Radius { get; init; } = 40;
}
