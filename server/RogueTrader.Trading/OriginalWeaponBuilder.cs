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
    /// <summary>ITM f[20] and CFG [HeldCategory] Limit4=1: the one slot for a defensive weapon.</summary>
    public const int DefenseHeldCategory = 4;
    private const int HeldCategoryField = 20;
    private const int SkillLogicField = 5;

    /// <summary>
    /// The weapons a store sells in one slot, in ITM order: every row of the slot with a buy price, single projectiles (type 6) and
    /// groups of them (type 8, the dual guns and the volley launchers) alike.
    /// </summary>
    private static IReadOnlyList<OriginalItem> Sold(OriginalItemCatalog items, int heldCategory)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.Items.Where(i => (OriginalProjectile.TryOf(i, out _) || i.RecordType == OriginalWeaponChain.MultiItemType) && i.Buy.Value > 0
            && i.Record.Int(HeldCategoryField).Value == heldCategory).ToList();
    }

    /// <summary>The sixteen guns: every energy cannon, mass driver and beam, and the four dual guns.</summary>
    public static IReadOnlyList<OriginalItem> StoreGuns(OriginalItemCatalog items) => Sold(items, GunHeldCategory);

    /// <summary>What the bomb slot takes: the energy bombs, the X-Laser, the Disruptor Projector and the Disabler.</summary>
    public static IReadOnlyList<OriginalItem> StoreBombs(OriginalItemCatalog items) => Sold(items, BombHeldCategory);

    /// <summary>The missile and rocket launchers.</summary>
    public static IReadOnlyList<OriginalItem> StoreMissiles(OriginalItemCatalog items) => Sold(items, MissileHeldCategory);

    /// <summary>
    /// The defensive weapons (NWS/Rogue.nws 164): the Wake Caster and the Bio Orbitor. The slot's third priced row, the Repulsor Mine, only
    /// pushes ships away, and no source gives the strength of that push, so it is not sold yet.
    /// </summary>
    public static IReadOnlyList<OriginalItem> StoreDefenses(OriginalItemCatalog items) =>
        Sold(items, DefenseHeldCategory).Where(i => i.Id != RepulsorMineId).ToList();

    /// <summary>ITM row 160.</summary>
    public const int RepulsorMineId = 1079;

    /// <summary>Every weapon with a derived definition file: the starting weapons, then the other store weapons.</summary>
    public static IReadOnlyList<OriginalItem> AllWeapons(OriginalHullCatalog hulls, OriginalItemCatalog items) =>
        StartingWeapons(hulls, items).Concat(StoreGuns(items)).Concat(StoreBombs(items)).Concat(StoreMissiles(items)).Concat(StoreDefenses(items)).DistinctBy(i => i.Id).ToList();

    /// <summary>
    /// The store rows of <see cref="StoreGuns"/>, of <see cref="StoreBombs"/>, of <see cref="StoreMissiles"/> and of <see cref="StoreDefenses"/>. A plain number in the row's skill logic is an RPG hull licence, so it names the
    /// hull with that skill id; <c>%1</c> is "the flown vehicle's class is 1" (the emulator's <c>Assets.Skills.cs</c>), and every
    /// hull is class 0 (VEH f[8]).
    /// </summary>
    public static IReadOnlyList<StationWeapon> StationWeapons(OriginalHullCatalog hulls, OriginalItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(hulls);
        return StoreGuns(items).Concat(StoreBombs(items)).Concat(StoreMissiles(items)).Concat(StoreDefenses(items)).Select(item =>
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
                AmmoPerShot = AmmoOf(item) is { PerShot: not 1 } several ? several.PerShot : null,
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
        Complete(item, items, blast: StartingWeapons(hulls, items).All(s => s.Id != item.Id));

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
        // A missile that only carries others (MIRV, BioMissile Storm) and the Disabler do no hull damage.
        var harmless = hullDamages.Count == 0 && (projectile.ExplodeItem.Value != 0 || projectile.AntiThrust.Value != 0);
        if (hullDamages.Count != 1 && !harmless)
            throw new OriginalDataException($"{item.Name} (ITM row {item.RowNumber}) carries {hullDamages.Count} hull damage types, not one.");
        var (hullField, hullRaw) = harmless ? (ItmDamageFields.ElectronicDamageInner, 0) : hullDamages[0];
        var share = InheritedShare(projectile);
        var energyCost = r.Int(ItmDamageFields.EnergyCostTerrain0).Value;
        var drain = r.Int(ItmDamageFields.EnergyDamageInner).Value;
        var blastOf = blast ? BlastOf(r, hullField, projectile.DamageMode.Value) : null;
        return new WeaponDefinition
        {
            Id = WeaponId(item),
            Name = item.Name,
            EvidenceClassification = "ORIGINAL+NEW",
            MuzzleVelocity = projectile.MuzzleVelocity.Value == 0 && share is not null ? 0 : OriginalShipPhysics.MuzzleVelocityPixelsPerSecond(projectile),
            ProjectileRadius = Fixture.ProjectileRadius,
            Damage = OriginalEnergyScale.ItemEnergy(hullRaw),
            ShieldDrain = OriginalEnergyScale.ItemEnergy(drain),
            DamageType = harmless ? null : DamageTypeOf(hullField),
            CooldownSeconds = OriginalShipPhysics.FireIntervalSeconds(projectile),
            EnergyCost = OriginalEnergyScale.ItemEnergy(energyCost),
            LifetimeSeconds = Math.Abs(projectile.AliveTime.Value) / OriginalShipPhysics.ProjectileTimeTicksPerSecond,
            InheritsShipVelocity = Fixture.InheritsShipVelocity && projectile.InheritedSpeed.Value != 0,
            InheritedVelocityShare = share,
            Ammo = AmmoOf(item),
            Blast = blastOf is { Reach: > 0 } ? blastOf : null,
            Source = $"Derived by OriginalWeaponBuilder from ITM/Rogue_mp.itm row {item.RowNumber} (id {item.Id}, '{item.Category}'): "
                + $"f[{ItmDamageFields.EnergyCostTerrain0}] energy cost {energyCost}, f[{ItmProjectileFields.FireDelay}] fireDelay {projectile.FireDelay.Value} (10 ms units), "
                + $"f[{ItmDamageFields.EnergyDamageInner}] drain {drain}, " + (harmless ? "no hull damage" : $"f[{hullField}] {DamageTypeOf(hullField)} hull damage {hullRaw}") + "; energy amounts in thousandths (OriginalEnergyScale); "
                + $"f[{ItmProjectileFields.MuzzleVelocity}] muzzleVelocity {projectile.MuzzleVelocity.Value} (thousandths of a pixel per 10 ms, G10 W2), "
                + $"f[{ItmProjectileFields.AliveTime}] aliveTime {projectile.AliveTime.Value} (10 ms units, G10 W3)"
                + (blast ? $"; damage radii f[{hullField - ItmDamageFields.RadiusBeforeInner}] and f[{ItmDamageFields.EnergyDamageInner - ItmDamageFields.RadiusBeforeInner}] in pixels, outer values one field after the inner ones." : "."),
            NewValues = Notes(item, projectile, blast),
        };
    }

    /// <summary>
    /// <paramref name="item"/> with everything its row says about flight: clip, curve, scatter, arm time, bounces, switched-off systems and
    /// what it bursts into; for a type-8 row, the shots it fires together.
    /// </summary>
    private static WeaponDefinition Complete(OriginalItem item, OriginalItemCatalog items, bool blast)
    {
        if (item.RecordType == OriginalWeaponChain.MultiItemType) return Group(item, items);
        var p = OriginalProjectile.Of(item);
        var r = item.Record;
        int F(int field) => r.Int(field).Value;
        static float Time(int raw) => raw / OriginalShipPhysics.ProjectileTimeTicksPerSecond;
        var notes = new List<string>();
        WeaponCurve? curve = null;
        if (F(TurnSpeedField) != 0 || F(TurnAccelerationField) != 0)
        {
            curve = new WeaponCurve(Time(F(TurnStartField)), Time(F(TurnEndField)), F(TurnSpeedField) * DegreesPerSecondPerTurnUnit,
                F(TurnAccelerationField) * DegreesPerSecondPerTurnUnit * OriginalShipPhysics.ProjectileTimeTicksPerSecond);
            notes.Add($"The shot turns from f[{TurnStartField}] to f[{TurnEndField}] at f[{TurnSpeedField}] plus f[{TurnAccelerationField}] every 10 ms, in thousandths of the emulator's 240 yaw units per 10 ms. "
                + "No code states that unit; it is the one that gives the Bio Orbitor the single full circle its item text describes (RECONSTRUCTED).");
        }
        if (p.InactiveTime.Value > 0)
            notes.Add($"f[{ItmProjectileFields.InactiveTime}] inactiveTime {p.InactiveTime.Value}: until then the shot flies through ships and structures, as a mine is unarmed (RECONSTRUCTED from the name); walls and rocks still stop it (NEW).");
        if (p.BounceCount.Value > 0)
            notes.Add($"Bounces f[{ItmProjectileFields.BounceCount}]={p.BounceCount.Value} times off walls and rocks with {(F(BounceSpeedField) == 1000 ? "all" : F(BounceSpeedField) + " thousandths of")} its speed (f[{BounceSpeedField}]={F(BounceSpeedField)}), and explodes on the next one (NEW: the unit of the speed and the count are read from the field names; the wall turns a shot as the emulator's wall turns a ship, RECONSTRUCTED).");
        if (p.BounceCount.Value < 0)
            notes.Add($"f[{ItmProjectileFields.BounceCount}]={p.BounceCount.Value} is read from the item text, \"it can fire through intervening objects\": walls and rocks do not stop the shot, and it ends on the first ship or structure (NEW).");
        if (p.AliveTime.Value < 0)
            notes.Add($"A negative aliveTime explodes when it runs out and a positive one vanishes: NWS/Rogue.nws 421 says the Fusion Torch, whose value is positive, \"no longer explodes at the end of it's lifetime\", and every carrier's value is negative (RECONSTRUCTED).");
        var off = DisablesOf(item);
        if (F(AntiEffectsRadiusField) == 0 && p.AntiRotate.Value != 0)
            notes.Add($"The {p.AntiRotate.Value * 10} ms stop to turning (f[{ItmProjectileFields.AntiRotate}]) reaches no one: its radius f[{AntiEffectsRadiusField}] is 0.");
        if (off is not null)
        {
            notes.Add($"Stops recharge, fire, thrust and turning for f[{ItmProjectileFields.AntiRecharge}..{ItmProjectileFields.AntiRotate}] = {p.AntiRecharge.Value}, {p.AntiFire.Value}, {p.AntiThrust.Value} and {p.AntiRotate.Value} (10 ms units) inside f[{AntiEffectsRadiusField}] pixels, "
                + "as the emulator's Vehicle.applyExplosionDamage does (it leaves thrust to the client). Structures are not affected (NEW).");
        }
        IReadOnlyList<WeaponShot>? fragments = null;
        if (p.ExplodeItem.Value != 0)
        {
            var burst = items.ById(p.ExplodeItem.Value);
            fragments = Shots(burst, items);
            notes.Add($"Where it explodes it bursts into {burst.Name} (f[{ItmProjectileFields.ExplodeItem}]={burst.Id}). The pieces start along the shot's own course and take their inherited speed from the shot, not the ship (NEW).");
        }
        WeaponSpread? spread = null;
        if (F(LowAngleField) != 0 || F(HighAngleField) != 0)
        {
            spread = new WeaponSpread(F(LowAngleField), F(HighAngleField));
            notes.Add($"Scatter f[{LowAngleField}..{HighAngleField}] {spread.FromDegrees} to {spread.ToDegrees} is read as degrees, evenly drawn (RECONSTRUCTED).");
        }
        var weapon = Weapon(item, blast);
        return weapon with
        {
            Clip = ClipOf(item),
            Curve = curve,
            ArmSeconds = p.InactiveTime.Value > 0 ? Time(p.InactiveTime.Value) : null,
            Bounces = p.BounceCount.Value > 0 ? p.BounceCount.Value : null,
            BounceSpeedShare = p.BounceCount.Value > 0 && F(BounceSpeedField) != 1000 ? F(BounceSpeedField) / 1000f : null,
            PassesThrough = p.BounceCount.Value < 0 ? true : null,
            ExplodesAtEnd = p.AliveTime.Value < 0 ? true : null,
            Spread = spread,
            Disables = off,
            Fragments = fragments,
            NewValues = [.. weapon.NewValues!, .. notes],
        };
    }

    /// <summary>The systems a hit switches off (f[134] to f[138]); null when it does nothing or reaches no one.</summary>
    internal static WeaponDisable? DisablesOf(OriginalItem item)
    {
        var p = OriginalProjectile.Of(item);
        var radius = item.Record.Int(AntiEffectsRadiusField).Value;
        if (radius <= 0 || p.AntiRecharge.Value == 0 && p.AntiFire.Value == 0 && p.AntiThrust.Value == 0 && p.AntiRotate.Value == 0) return null;
        static float Time(int raw) => raw / OriginalShipPhysics.ProjectileTimeTicksPerSecond;
        return new WeaponDisable(radius, Time(p.AntiRecharge.Value), Time(p.AntiFire.Value), Time(p.AntiThrust.Value), Time(p.AntiRotate.Value));
    }

    /// <summary>
    /// A type-8 weapon: its own price, energy, delay, ammunition and clip, and its shots. Its flight and damage values repeat the first
    /// shot's, for the store page.
    /// </summary>
    private static WeaponDefinition Group(OriginalItem item, OriginalItemCatalog items)
    {
        var r = item.Record;
        var shots = Shots(item, items);
        var first = shots[0].Projectile;
        var delay = r.Int(ItmProjectileFields.FireDelay).Value;
        var cost = r.Int(ItmDamageFields.EnergyCostTerrain0).Value;
        return new WeaponDefinition
        {
            Id = WeaponId(item),
            Name = item.Name,
            EvidenceClassification = "ORIGINAL+NEW",
            MuzzleVelocity = first.MuzzleVelocity,
            ProjectileRadius = first.ProjectileRadius,
            Damage = first.Damage,
            ShieldDrain = first.ShieldDrain,
            DamageType = first.DamageType,
            CooldownSeconds = delay / OriginalShipPhysics.ProjectileTimeTicksPerSecond,
            EnergyCost = OriginalEnergyScale.ItemEnergy(cost),
            LifetimeSeconds = first.LifetimeSeconds,
            InheritedVelocityShare = first.InheritedVelocityShare,
            Ammo = AmmoOf(item),
            Clip = ClipOf(item),
            Blast = first.Blast,
            Shots = shots,
            Source = $"Derived by OriginalWeaponBuilder from ITM/Rogue_mp.itm row {item.RowNumber} (id {item.Id}, '{item.Category}', type 8): f[{ItmDamageFields.EnergyCostTerrain0}] energy cost {cost}, "
                + $"f[{ItmProjectileFields.FireDelay}] fireDelay {delay} (10 ms units); shots from f[{OriginalWeaponChain.MultiItemFirstEntryField}] in sixes: id, deltaX, deltaY, deltaZ, deltaAngle, link mode.",
            NewValues = (string[])
            [
                "The shots leave together; damage and drain are those of one shot, energy and ammunition those of the whole group.",
                "deltaX is pixels to the right of the nose and deltaAngle degrees to the right (RECONSTRUCTED: it makes the Wake Caster's 135 and 225 point behind the ship on both sides).",
                .. shots.Any(s => s.Forward < 0) ? new[] { "A negative deltaY is pixels behind the ship's centre, not behind the nose, so the shots leave behind the ship (NEW)." } : [],
                .. first.MuzzleVelocity == 0 ? new[] { "The shots have no speed of their own, so their angle and scatter change nothing; they drift on with their share of the ship's velocity and the ship flies away from them." } : [],
            ],
        };
    }

    /// <summary>The shots a type-8 row fires together or bursts into.</summary>
    internal static IReadOnlyList<WeaponShot> Shots(OriginalItem group, OriginalItemCatalog items)
    {
        var entries = OriginalWeaponChain.MultiItemEntries(items, group);
        if (entries.Count == 0) throw new OriginalDataException($"{group.Name} (ITM row {group.RowNumber}) lists no shots.");
        var shots = new List<WeaponShot>();
        for (var i = 0; i < entries.Count;)
        {
            var e = entries[i];
            var count = entries.Skip(i).TakeWhile(x => x.RawFields.SequenceEqual(e.RawFields)).Count();
            if (e.DeltaZ != 0 || e.MultiLinkMode != 0) throw new OriginalDataException($"{group.Name} (ITM row {group.RowNumber}) uses a height or a link mode.");
            // A piece costs nothing: the weapon that fired it paid.
            shots.Add(new WeaponShot(Complete(e.Item!, items, blast: true) with { EnergyCost = 0, Ammo = null, Clip = null }, e.DeltaX, e.DeltaY, e.DeltaAngle, count));
            i += count;
        }
        return shots;
    }

    /// <summary>f[33] shots, refilled in the background: f[60] reloadDelayAsynchronous (the same as f[61], for a part-used clip, on every row).</summary>
    private static WeaponClip? ClipOf(OriginalItem item)
    {
        var shots = item.Record.Int(WeaponChainFields.AmmoCapacity).Value;
        var reload = item.Record.Int(AsyncReloadDelayField).Value;
        return shots > 0 && reload > 0 && item.Record.Int(WeaponChainFields.AmmoItem).Value != 0
            ? new WeaponClip(shots, reload / OriginalShipPhysics.ProjectileTimeTicksPerSecond) : null;
    }

    /// <summary>Projectile fields named by the emulator's <c>ItmInfo.Projectile.cs</c>, as 0-based indexes.</summary>
    private const int LowAngleField = 97, HighAngleField = 98, BounceSpeedField = 103, TurnStartField = 111, TurnEndField = 112,
        TurnSpeedField = 113, TurnAccelerationField = 114, AntiEffectsRadiusField = 134;

    /// <summary>
    /// Thousandths of a yaw unit (240 to the circle) per 10 ms, as degrees per second. The Bio Orbitor's shots turn from 25 to 110 at
    /// -350 plus 75 every 10 ms: -350 x 85 + 75 x 85 x 85 / 2 = 241,188 thousandths, one circle of 240 units.
    /// </summary>
    private const float DegreesPerSecondPerTurnUnit = 0.15f;

    /// <summary>f[94] inheritedSpeed of a shot that keeps all of the ship's velocity, read as per mille.</summary>
    private const int WholeInheritedSpeed = 1000;
    private const int BeamInheritedSpeed = -550;
    private static bool IsMissile(OriginalItem item) => item.Record.Int(HeldCategoryField).Value == MissileHeldCategory;

    /// <summary>
    /// The share of the ship's velocity a shot keeps, or null for all of it. f[94] is -550 on every beam and missile launcher, and
    /// no source explains the sign. It is read as 55%: NWS/Rogue.nws 142 says beams "do not use your forward momentum as much as other projectiles" (the
    /// reading Steve chose for the beams on December 24, 2026; the launchers carry the same value and follow it). The Wake Caster's pellets carry -250 and are read the same way, as 25%.
    /// </summary>
    private static float? InheritedShare(OriginalProjectile projectile)
    {
        var raw = Math.Abs(projectile.InheritedSpeed.Value);
        return raw is 0 or WholeInheritedSpeed ? null : raw / (float)WholeInheritedSpeed;
    }

    /// <summary>f[60] reloadDelayAsync and f[66] recoil (the emulator's Docs/Itm/Projectile.txt elements 61 and 67).</summary>
    private const int AsyncReloadDelayField = 60, RecoilField = 66;

    private static IReadOnlyList<string> Notes(OriginalItem item, OriginalProjectile projectile, bool blast)
    {
        var record = item.Record;
        var share = InheritedShare(projectile);
        List<string> notes =
        [
            "Muzzle velocity and lifetime use the emulator's units (RECONSTRUCTED, G10 W2/W3); no native measurement has confirmed them.",
            $"Projectile radius {Fixture.ProjectileRadius} (f[{ItmProjectileFields.ProximityRadius}] proximityRadius={projectile.ProximityRadius.Value}; meaning open).",
            $"Inherits {(projectile.InheritedSpeed.Value == 0 ? "none of the ship's velocity" : share is null ? "the ship's whole velocity" : $"{share * 100:0.#}% of the ship's velocity")} (f[{ItmProjectileFields.InheritedSpeed}]={projectile.InheritedSpeed.Value}; read as per mille{(projectile.InheritedSpeed.Value < 0 ? ", the sign unexplained; " + (IsMissile(item) || projectile.InheritedSpeed.Value != BeamInheritedSpeed ? "read like the beams" : "owner's choice, December 24, 2026") : "")}, unvalidated).",
            blast
                ? "The struck ship takes the inner drain and hull damage; other ships take the emulator's straight-line falloff from their edge (Vehicle.applyExplosionDamage). "
                    + (projectile.DamageMode.Value == EveryoneDamageMode
                        ? $"f[{ItmProjectileFields.DamageMode}] damageMode 0 has no target filter, so the blast hurts the firing ship too."
                        : $"f[{ItmProjectileFields.DamageMode}] damageMode {projectile.DamageMode.Value} spares the firing ship.")
                : "Drain and hull damage use the inner value at the point of impact (the radius and outer value are not applied).",
        ];
        if (ClipOf(item) is { } clip)
            notes.Add($"A clip of {clip.Shots} shots (f[{ItmProjectileFields.AmmoCapacity}], counted per shot as in the emulator) refills in the background {clip.ReloadSeconds:0.##} s after its first shot (f[{AsyncReloadDelayField}] reloadDelayAsynchronous, RECONSTRUCTED from the name).");
        if (record.Int(WeaponChainFields.AmmoItem).Value != 0 && record.Int(RecoilField).Value is var recoil and not 0)
            notes.Add($"Recoil f[{RecoilField}]={recoil} is not applied (unit and direction undecoded).");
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
