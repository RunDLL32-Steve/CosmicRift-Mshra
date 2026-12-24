using System.Globalization;
using System.Text.Json;
using RogueTrader.GameData;
using RogueTrader.OriginalData;

namespace RogueTrader.Trading;

/// <summary>
/// The energy and damage scales of the original data, as the simulation reads them. Each one is tied to a pinned source line:
/// <list type="bullet">
/// <item>VEH f[94] EnergyMax and f[96] EnergyStart are whole energy units (1700, shown in game).</item>
/// <item>
/// ITM and CFG energy amounts are thousandths of a unit: CFG <c>TeamSwitchMinEnergy=500000</c> (rogue.cfg line 83) is the
/// "at least 500 units of energy" of NWS/Rogue.nws row 290, and the emulator divides that key by 1000 too
/// (<c>Commands.cs</c>, <c>teamSwitchMinEnergy / 1000</c>). So a Plasma Cannon shot (f[36] 60000) costs 60 energy, and its drain
/// (f[172] 266000) and hull damage (f[160] 5000) are 266 and 5.
/// </item>
/// <item>
/// VEH f[95] EnergyRate and f[373] HyperEnergyCost are tenths of a unit per second: the recharge items of the same engine's
/// item files say so in words, "Recharge I/II/III ... by 7/14/21 kj/s" for a recharge-rate field (f[34]) of 70/140/210
/// (ITM/chaosadvanced.itm rows 280, 271, 301). Reading the hull's EnergyRate and HyperEnergyCost in that unit is an assumption:
/// the Asp recharges 105 a second and its boost costs 110 a second.
/// </item>
/// </list>
/// </summary>
public static class OriginalEnergyScale
{
    public const float ItemUnitsPerEnergy = 1000;
    public const float RateUnitsPerEnergyPerSecond = 10;

    public static float ItemEnergy(int raw) => raw / ItemUnitsPerEnergy;
    public static float PerSecond(int raw) => raw / RateUnitsPerEnergyPerSecond;
}

/// <summary>
/// Field indexes of the damage part of a type-6 projectile row, named by the InfantryOnline emulator's
/// <c>Docs/Itm/Projectile.txt</c> (1-based elements 37, 161 and 173). Every weapon in Rogue_mp.itm carries one energy drain and
/// exactly one of the kinetic, explosive or electronic hull damages, which is NWS/Rogue.nws rows 131-133: "All weapons do Shield
/// Drain Damage" and "one of 3 types of Hull Point Damage: Kinetic, Explosive or Energy" (the emulator's "electronic").
/// </summary>
public static class ItmDamageFields
{
    /// <summary>f[36]: energy cost of one shot in terrain 0 (open space).</summary>
    public const int EnergyCostTerrain0 = 36;
    public const int KineticDamageInner = 152;
    public const int ExplosiveDamageInner = 156;
    public const int ElectronicDamageInner = 160;
    /// <summary>f[172]: the shield (energy) drain of one hit.</summary>
    public const int EnergyDamageInner = 172;
    /// <summary>Every damage type is four fields: radius, inner, outer, mode. The radius stands one before the inner value and the outer value one after.</summary>
    public const int RadiusBeforeInner = 1;
    public const int OuterAfterInner = 1;
}

/// <summary>
/// Derives the starting weapons of the twelve original hulls (VEH f[129] <c>addinv=…</c>: the Plasma Cannon for Terran hulls, the
/// Bio Cannon for Skithzar and the D-Cannon for Grazi) as weapon definitions. Taken from the originals: name, ITM id, energy cost
/// per shot, fire delay, shield drain and hull damage. Regenerate with RT_WRITE_DERIVED_SHIPS=1; never hand-edit the outputs.
/// </summary>
public static class OriginalWeaponBuilder
{
    /// <summary>NEW values kept from the Plasma cannon fixture: the projectile radius and the inherit switch (W4).</summary>
    private static readonly WeaponDefinition Fixture = new();

    /// <summary>The weapon id a hull starts with: the ITM id of its <c>addinv</c> item.</summary>
    public static string WeaponId(OriginalItem item) => item.Id.ToString(CultureInfo.InvariantCulture);

    /// <summary>File name in data/weapons, for example <c>original_d_cannon.json</c>.</summary>
    public static string FileName(OriginalItem item) =>
        "original_" + new string(item.Name.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_').ToArray()) + ".json";

    /// <summary>The distinct starting weapons of the twelve hulls, in first-use order.</summary>
    public static IReadOnlyList<OriginalItem> StartingWeapons(OriginalHullCatalog hulls, OriginalItemCatalog items) =>
        OriginalStartingLoadout.All(hulls, items).Select(l => StartingWeapon(l)).DistinctBy(i => i.Id).ToList();

    /// <summary>The weapon <paramref name="hull"/> starts with.</summary>
    public static OriginalItem StartingWeapon(OriginalHull hull, OriginalItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(hull);
        ArgumentNullException.ThrowIfNull(items);
        var raw = hull.VehRecord.Value(OriginalStartingLoadout.EventField);
        var eq = raw.IndexOf('=');
        var verb = eq < 0 ? raw : raw[..eq];
        var name = eq < 0 ? "" : raw[(eq + 1)..];
        var matches = items.Items.Where(i => i.Name == name).ToList();
        return StartingWeapon(new OriginalStartingLoadout(hull, raw, verb, name, matches.Count == 1 ? matches[0] : null));
    }

    private static OriginalItem StartingWeapon(OriginalStartingLoadout loadout) =>
        loadout.Verb == OriginalStartingLoadout.AddInventoryVerb && loadout.Item is { } item
            ? item
            : throw new OriginalDataException($"{loadout.Hull.Name}: VEH f[{OriginalStartingLoadout.EventField}] '{loadout.Raw}' does not name one item to add.");

    /// <summary>ITM f[20] and CFG [HeldCategory] Limit5=1: the one gun slot (NWS row 33, "one weapon type per slot").</summary>
    public const int GunHeldCategory = 5;
    /// <summary>ITM f[20] and CFG [HeldCategory] Limit6=1: the one bomb slot.</summary>
    public const int BombHeldCategory = 6;
    /// <summary>ITM f[20] and CFG [HeldCategory] Limit9=1: the one missile slot.</summary>
    public const int MissileHeldCategory = 9;
    private const int HeldCategoryField = 20;
    private const int SkillLogicField = 5;

    /// <summary>
    /// The guns a store sells, in ITM order: projectile rows of the gun slot with a buy price that carry the ship's
    /// own speed forward (see <see cref="InheritedShare"/>) and live a positive time. That is twelve: Plasma, Meson, Bio and D-Cannon and the Fusion Torch, the Light,
    /// Mass and Heavy Mass Driver and the Moltor Cannon, which use ammunition, and the HEL Cannon, Particle Beam and Laser Cannon.
    /// </summary>
    public static IReadOnlyList<OriginalItem> StoreGuns(OriginalItemCatalog items) => Sold(items, GunHeldCategory).ToList();

    private static IEnumerable<OriginalItem> Sold(OriginalItemCatalog items, int heldCategory)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.Items.Where(i => OriginalProjectile.TryOf(i, out var p) && i.Buy.Value > 0
            && (heldCategory == GunHeldCategory || i.Record.Int(WeaponChainFields.AmmoItem).Value == 0)
            && i.Record.Int(HeldCategoryField).Value == heldCategory
            && (p!.InheritedSpeed.Value >= 0 || (IsBeam(i) && heldCategory == GunHeldCategory)) && p.AliveTime.Value > 0);
    }

    /// <summary>
    /// The bomb projectors a store sells, in ITM order: projectile rows of the bomb slot with the same known rules as the guns, and
    /// no wall bounces, child projectile or stopped recharge, fire or thrust. That leaves out the Reflex, BioShrapnel and BioPulse
    /// Bombs, the Disruptor Projector, the Disabler and the X-Laser.
    /// </summary>
    public static IReadOnlyList<OriginalItem> StoreBombs(OriginalItemCatalog items) =>
        Sold(items, BombHeldCategory).Where(i =>
        {
            var p = OriginalProjectile.Of(i);
            return p.BounceCount.Value == 0 && p.ExplodeItem.Value == 0 && p.AntiRecharge.Value == 0 && p.AntiFire.Value == 0 && p.AntiThrust.Value == 0;
        }).ToList();

    /// <summary>
    /// The missile launchers a store sells, in ITM order: single projectiles of the missile slot that fly straight, do their own
    /// damage and are ready again when their fire delay ends (no f[33] clip). Those are the Tachyon Rocket Launcher and the Moltor
    /// Crystal Launcher. Left out are the launchers whose missile splits (f[142] explodeItem: MIRV, Shrapnel, BioMissile Storm and
    /// Moltor Shower), the child chains (Cluster, Bio Missile and Dual Rocket Pods) and the Rocket Pod, whose clip reload
    /// (f[60]) and scatter (f[97] and f[98]) have no known rule.
    /// </summary>
    public static IReadOnlyList<OriginalItem> StoreMissiles(OriginalItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.Items.Where(i => OriginalProjectile.TryOf(i, out var p) && i.Buy.Value > 0
            && i.Record.Int(HeldCategoryField).Value == MissileHeldCategory && i.Record.Int(WeaponChainFields.AmmoItem).Value != 0
            && i.Record.Int(WeaponChainFields.AmmoCapacity).Value == 0 && p!.ExplodeItem.Value == 0 && p.BounceCount.Value == 0).ToList();
    }

    /// <summary>Every weapon with a derived definition file: the starting weapons, then the other store weapons.</summary>
    public static IReadOnlyList<OriginalItem> AllWeapons(OriginalHullCatalog hulls, OriginalItemCatalog items) =>
        StartingWeapons(hulls, items).Concat(StoreGuns(items)).Concat(StoreBombs(items)).Concat(StoreMissiles(items)).DistinctBy(i => i.Id).ToList();

    /// <summary>
    /// The store rows of <see cref="StoreGuns"/>, of <see cref="StoreBombs"/> and of <see cref="StoreMissiles"/>. A plain number in the row's skill logic is an RPG hull licence, so it names the
    /// hull with that skill id; <c>%1</c> is "the flown vehicle's class is 1" (the emulator's <c>Assets.Skills.cs</c>), and every
    /// hull is class 0 (VEH f[8]).
    /// </summary>
    public static IReadOnlyList<StationWeapon> StationWeapons(OriginalHullCatalog hulls, OriginalItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(hulls);
        return StoreGuns(items).Concat(StoreBombs(items)).Concat(StoreMissiles(items)).Select(item =>
        {
            var raw = item.Record.Value(SkillLogicField);
            var starts = hulls.Hulls.Where(h => StartingWeapon(h, items).Id == item.Id).Select(HullId).ToList();
            // The legacy Interceptor keeps its own cannon where the Asp starts with this gun.
            var ids = HullsFor(item, hulls).Where(id => id != OriginalShipBuilder.LegacyStarterHullId || !starts.Contains(StarterHullId)).ToList();
            return new StationWeapon(WeaponId(item), item.Name, item.Buy.Value)
            {
                HeldCategory = item.Record.Int(HeldCategoryField).Value,
                Hulls = ids,
                StartsOn = starts,
                AmmoItemId = AmmoOf(item)?.ItemId,
                Sell = item.Sell.Value >= 0 ? item.Sell.Value : null,
                Source = $"ITM/Rogue_mp.itm row {item.RowNumber} (id {item.Id}) f[8]={item.Buy.Value}, f[15]={item.Sell.Value}, f[20]={item.Record.Int(HeldCategoryField).Value}, f[5]=\"{raw}\"" + (AmmoOf(item) is { } ammo ? $", f[{WeaponChainFields.AmmoItem}]={ammo.ItemId}" : ""),
            };
        }).ToList();
    }

    private static string HullId(OriginalHull hull) => hull.VehicleId.ToString(CultureInfo.InvariantCulture);
    private static readonly string StarterHullId = OriginalShipBuilder.StarterVehicleId.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// The hulls whose licence meets the item's f[5] skill logic (see <see cref="StationWeapons"/>). The legacy Interceptor counts as
    /// the Asp it stood in for.
    /// </summary>
    internal static IReadOnlyList<string> HullsFor(OriginalItem item, OriginalHullCatalog hulls)
    {
        var logic = OriginalSkillLogic.Parse(item.Record.Value(SkillLogicField));
        var ids = hulls.Hulls.Where(h => logic.Evaluate(skill => skill == h.SkillId, percent => percent == h.VehRecord.Int(VehClassIdField).Value))
            .Select(HullId).ToList();
        if (ids.Contains(StarterHullId)) ids.Add(OriginalShipBuilder.LegacyStarterHullId);
        return ids;
    }

    /// <summary>What one shot of <paramref name="item"/> uses up (f[31] useAmmoID, f[32] ammoUsedPerShot); null when it needs none.</summary>
    private static WeaponAmmo? AmmoOf(OriginalItem item)
    {
        var id = item.Record.Int(WeaponChainFields.AmmoItem).Value;
        return id == 0 ? null : new WeaponAmmo(id.ToString(CultureInfo.InvariantCulture), item.Record.Int(WeaponChainFields.AmmoUsedPerShot).Value);
    }

    /// <summary>The ammunition rows the store guns and launchers use, in ITM order.</summary>
    public static IReadOnlyList<StationAmmo> StoreAmmunition(OriginalItemCatalog items)
    {
        var used = StoreGuns(items).Concat(StoreMissiles(items)).Select(g => AmmoOf(g)?.ItemId).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var rows = items.Items.Where(i => used.Contains(WeaponId(i))).ToList();
        if (rows.Count != used.Count) throw new OriginalDataException($"The store weapons use {used.Count} ammunition items, but {rows.Count} ITM rows have those ids.");
        return rows.Select(i =>
        {
            var maxAllowed = i.Record.Int(OriginalMineBuilder.MaxAllowedField).Value;
            if (maxAllowed >= 0) throw new OriginalDataException($"{i.Name} (ITM row {i.RowNumber}) has no carry limit in f[{OriginalMineBuilder.MaxAllowedField}].");
            return new StationAmmo(WeaponId(i), i.Name, i.Mass.Value, i.Buy.Value, i.Sell.Value, -maxAllowed)
            {
                Source = $"ITM/Rogue_mp.itm row {i.RowNumber} (id {i.Id}) f[8]={i.Buy.Value}, f[15]={i.Sell.Value}, f[{OriginalMineBuilder.MaxAllowedField}]={maxAllowed} "
                    + "(the emulator's Player.inventoryModify caps the units held at the magnitude of a negative maxAllowed)",
            };
        }).ToList();
    }

    /// <summary>VEH f[8] ClassId: 0 on all twelve hulls.</summary>
    private const int VehClassIdField = 8;

    /// <summary>
    /// The shipped definition of <paramref name="item"/>: a gun no hull starts with carries its blast; the three starting cannons keep
    /// their radius of 10 pixels unapplied, as before.
    /// </summary>
    public static WeaponDefinition Definition(OriginalItem item, OriginalHullCatalog hulls, OriginalItemCatalog items) =>
        Weapon(item, blast: StartingWeapons(hulls, items).All(s => s.Id != item.Id));

    /// <summary>ITM f[116] damageMode 0: the emulator's <c>applyExplosionDamage</c> filters no one out; 2 spares the shooter's team.</summary>
    private const int EveryoneDamageMode = 0;

    private static WeaponBlast BlastOf(RawRecord r, int hullField, int damageMode) => new()
    {
        HurtsOwner = damageMode == EveryoneDamageMode,
        HullRadius = r.Int(hullField - ItmDamageFields.RadiusBeforeInner).Value,
        HullOuter = OriginalEnergyScale.ItemEnergy(r.Int(hullField + ItmDamageFields.OuterAfterInner).Value),
        DrainRadius = r.Int(ItmDamageFields.EnergyDamageInner - ItmDamageFields.RadiusBeforeInner).Value,
        DrainOuter = OriginalEnergyScale.ItemEnergy(r.Int(ItmDamageFields.EnergyDamageInner + ItmDamageFields.OuterAfterInner).Value),
    };

    /// <param name="blast">Apply the row's damage radii (<see cref="WeaponBlast"/>).</param>
    public static WeaponDefinition Weapon(OriginalItem item, bool blast = false)
    {
        ArgumentNullException.ThrowIfNull(item);
        var projectile = OriginalProjectile.Of(item);
        var r = item.Record;
        var hullDamages = new[] { ItmDamageFields.KineticDamageInner, ItmDamageFields.ExplosiveDamageInner, ItmDamageFields.ElectronicDamageInner }
            .Select(f => (Field: f, Raw: r.Int(f).Value)).Where(d => d.Raw != 0).ToList();
        if (hullDamages.Count != 1)
            throw new OriginalDataException($"{item.Name} (ITM row {item.RowNumber}) carries {hullDamages.Count} hull damage types, not one.");
        var (hullField, hullRaw) = hullDamages[0];
        var energyCost = r.Int(ItmDamageFields.EnergyCostTerrain0).Value;
        var drain = r.Int(ItmDamageFields.EnergyDamageInner).Value;
        return new WeaponDefinition
        {
            Id = WeaponId(item),
            Name = item.Name,
            EvidenceClassification = "ORIGINAL+NEW",
            MuzzleVelocity = OriginalShipPhysics.MuzzleVelocityPixelsPerSecond(projectile),
            ProjectileRadius = Fixture.ProjectileRadius,
            Damage = OriginalEnergyScale.ItemEnergy(hullRaw),
            ShieldDrain = OriginalEnergyScale.ItemEnergy(drain),
            DamageType = DamageTypeOf(hullField),
            CooldownSeconds = OriginalShipPhysics.FireIntervalSeconds(projectile),
            EnergyCost = OriginalEnergyScale.ItemEnergy(energyCost),
            LifetimeSeconds = IsMissile(item) ? MissileLifetimeSeconds(projectile) : OriginalShipPhysics.LifetimeSeconds(projectile),
            InheritsShipVelocity = Fixture.InheritsShipVelocity,
            InheritedVelocityShare = InheritedShare(projectile),
            Ammo = AmmoOf(item),
            Blast = blast ? BlastOf(r, hullField, projectile.DamageMode.Value) : null,
            Source = $"Derived by OriginalWeaponBuilder from ITM/Rogue_mp.itm row {item.RowNumber} (id {item.Id}, '{item.Category}'): "
                + $"f[{ItmDamageFields.EnergyCostTerrain0}] energy cost {energyCost}, f[{ItmProjectileFields.FireDelay}] fireDelay {projectile.FireDelay.Value} (10 ms units), "
                + $"f[{ItmDamageFields.EnergyDamageInner}] drain {drain}, f[{hullField}] {DamageTypeOf(hullField)} hull damage {hullRaw}; energy amounts in thousandths (OriginalEnergyScale); "
                + $"f[{ItmProjectileFields.MuzzleVelocity}] muzzleVelocity {projectile.MuzzleVelocity.Value} (thousandths of a pixel per 10 ms, G10 W2), "
                + $"f[{ItmProjectileFields.AliveTime}] aliveTime {projectile.AliveTime.Value} (10 ms units, G10 W3)"
                + (blast ? $"; damage radii f[{hullField - ItmDamageFields.RadiusBeforeInner}] and f[{ItmDamageFields.EnergyDamageInner - ItmDamageFields.RadiusBeforeInner}] in pixels, outer values one field after the inner ones." : "."),
            NewValues = Notes(item, projectile, blast),
        };
    }

    /// <summary>f[94] inheritedSpeed of a shot that keeps all of the ship's velocity, read as per mille.</summary>
    private const int WholeInheritedSpeed = 1000;
    private const string BeamCategory = "Beam Weapons";
    private static bool IsBeam(OriginalItem item) => item.Category == BeamCategory;
    private static bool IsMissile(OriginalItem item) => item.Record.Int(HeldCategoryField).Value == MissileHeldCategory;

    /// <summary>
    /// f[110] of the two launchers is -2000. The sign is open; the size is the 2000 (20 s) of the bombs and the Cluster Rockets, so it is
    /// read as that life (NEW). A missile then vanishes like every other shot.
    /// </summary>
    private static float MissileLifetimeSeconds(OriginalProjectile projectile) => Math.Abs(projectile.AliveTime.Value) / OriginalShipPhysics.ProjectileTimeTicksPerSecond;

    /// <summary>
    /// The share of the ship's velocity a shot keeps, or null for all of it. f[94] is -550 on every beam and missile launcher, and
    /// no source explains the sign. It is read as 55%: NWS/Rogue.nws 142 says beams "do not use your forward momentum as much as other projectiles" (the
    /// reading Steve chose for the beams on December 24, 2026; the launchers carry the same value and follow it).
    /// </summary>
    private static float? InheritedShare(OriginalProjectile projectile)
    {
        var raw = Math.Abs(projectile.InheritedSpeed.Value);
        return raw is > 0 and < WholeInheritedSpeed ? raw / (float)WholeInheritedSpeed : null;
    }

    /// <summary>f[58] reloadDelayNormal, f[60] reloadDelayAsync and f[66] recoil (the emulator's Docs/Itm/Projectile.txt elements 59, 61 and 67).</summary>
    private const int ReloadDelayField = 58, AsyncReloadDelayField = 60, RecoilField = 66;

    private static IReadOnlyList<string> Notes(OriginalItem item, OriginalProjectile projectile, bool blast)
    {
        var record = item.Record;
        var share = InheritedShare(projectile);
        List<string> notes =
        [
            "Muzzle velocity and lifetime use the emulator's units (RECONSTRUCTED, G10 W2/W3); no native measurement has confirmed them.",
            $"Projectile radius {Fixture.ProjectileRadius} (f[{ItmProjectileFields.ProximityRadius}] proximityRadius={projectile.ProximityRadius.Value}; meaning open).",
            $"Inherits {(share is null ? "the ship's whole velocity" : $"{share * 100:0.#}% of the ship's velocity")} (f[{ItmProjectileFields.InheritedSpeed}]={projectile.InheritedSpeed.Value}; read as per mille{(projectile.InheritedSpeed.Value < 0 ? ", the sign unexplained; " + (IsMissile(item) ? "read like the beams" : "owner's choice, December 24, 2026") : "")}, unvalidated).",
            blast
                ? "The struck ship takes the inner drain and hull damage; other ships take the emulator's straight-line falloff from their edge (Vehicle.applyExplosionDamage). "
                    + (projectile.DamageMode.Value == EveryoneDamageMode
                        ? $"f[{ItmProjectileFields.DamageMode}] damageMode 0 has no target filter, so the blast hurts the firing ship too."
                        : $"f[{ItmProjectileFields.DamageMode}] damageMode {projectile.DamageMode.Value} spares the firing ship.")
                : "Drain and hull damage use the inner value at the point of impact (the radius and outer value are not applied).",
        ];
        if (blast && projectile.BounceCount.Value != 0)
            notes.Add($"The shot explodes on the first wall (f[{ItmProjectileFields.BounceCount}] bounceCount={projectile.BounceCount.Value} is not applied).");
        if (projectile.AntiRotate.Value != 0)
            notes.Add($"The {projectile.AntiRotate.Value * 10} ms stop to the struck ship's turning (f[{ItmProjectileFields.AntiRotate}]) is not applied: no ship it can hit steers yet.");
        if (record.Int(WeaponChainFields.AmmoItem).Value != 0)
        {
            if (projectile.AmmoCapacity.Value != 0)
                notes.Add($"The clip of {projectile.AmmoCapacity.Value} (f[{ItmProjectileFields.AmmoCapacity}] ammoCapacity) adds no pause: its normal reload delay f[{ReloadDelayField}] is {record.Int(ReloadDelayField).Value}, "
                    + $"which the emulator applies when a clip runs out; the asynchronous reload f[{AsyncReloadDelayField}]={record.Int(AsyncReloadDelayField).Value} is undecoded.");
            if (record.Int(RecoilField).Value is var recoil and not 0)
                notes.Add($"Recoil f[{RecoilField}]={recoil} is not applied (unit and direction undecoded).");
        }
        return notes;
    }

    /// <summary>The hull damage type a damage field carries (NWS row 133: Kinetic, Explosive or Energy; the emulator's Electronic is Energy).</summary>
    public static DamageType DamageTypeOf(int hullDamageField) => hullDamageField switch
    {
        ItmDamageFields.KineticDamageInner => DamageType.Kinetic,
        ItmDamageFields.ExplosiveDamageInner => DamageType.Explosive,
        ItmDamageFields.ElectronicDamageInner => DamageType.Energy,
        _ => throw new ArgumentOutOfRangeException(nameof(hullDamageField), hullDamageField, "Not a hull damage field."),
    };

    public static string ToJson(WeaponDefinition weapon) => JsonSerializer.Serialize(weapon, OriginalShipBuilder.Json).ReplaceLineEndings("\n") + "\n";
}
