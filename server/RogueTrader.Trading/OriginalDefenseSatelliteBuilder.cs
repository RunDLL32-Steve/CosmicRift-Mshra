using System.Globalization;
using System.Text.Json;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.Trading;

/// <summary>Raw evidence for one derived defense satellite spawner: the LIO row and every integer field it was read from.</summary>
public sealed record DefenseSatelliteSpawnSource(int LioRow, string Name, IReadOnlyDictionary<string, int> Raw);

/// <summary>A derived defense satellite spawner: the simulation values plus where they came from.</summary>
public sealed record DerivedDefenseSatelliteSpawn(string Id, string Name, int Team, string TeamName, float X, float Y, float Width, float Height,
    int AttemptTicks, int SucceedTicks, int InitialCount, int Probability, int MinPlayers, int MaxPlayers, float MinPlayerDistance,
    float MaxPlayerDistance, int MaxInArea, int MaxInLevel, DefenseSatelliteSpawnSource Source, string? VehicleId = null,
    bool HostileToAll = false, string? Announcement = null, int? RelativeId = null);

/// <summary>Raw VEH and ITM values behind a derived structure (VEH 410 and ITM 1038 for the GunSat); no ITM row for one without a weapon.</summary>
public sealed record DefenseSatelliteSource(int VehRow, int? ItmRow, IReadOnlyDictionary<string, int> Raw);

/// <summary>The satellite part of the document: <see cref="DefenseSatelliteDefinition"/> plus its raw evidence.</summary>
public sealed record DerivedDefenseSatellite(string VehicleId, string Name, float MaximumHull, float Radius, float TrackingRadius, float FireRadius,
    int FireIntervalTicks, int ClipSize, int ReloadTicks, int RepairIntervalTicks, float RepairAmount, float HullToOperate, bool ObeyLos,
    WeaponDefinition? Cannon, DefenseSatelliteSource Source, int? RelativeId = null, int DropItemId = 0, int DropItemQuantity = 0);

/// <summary>The document behind <c>data/defenses/defense_satellites.json</c>; <see cref="DefenseSatelliteCatalog.FromJson"/> reads it.</summary>
public sealed record DefenseSatelliteDocument(string Id, string EvidenceClassification, string Source, IReadOnlyList<string> NewRules,
    ulong Seed, DerivedDefenseSatellite Satellite, IReadOnlyList<DerivedDefenseSatellite> OtherSatellites,
    IReadOnlyList<DerivedDefenseSatelliteSpawn> Spawns)
{
    public string ToJson() => JsonSerializer.Serialize(this, StationDefinition.Json).ReplaceLineEndings("\n") + "\n";
}

/// <summary>
/// Derives the station defense satellites of the Rogue map (RT-F278 GunSat, RT-F351..RT-F362) from the pinned originals: the twelve
/// LIO/Rogue.lio hide rows that place VEH 410 GunSat for a team, the GunSat's VEH record and the ITM 1038 PirateStationCannon it fires.
/// Hide field meanings and the spawn loop follow the InfantryOnline emulator as the meteor showers do
/// (<see cref="OriginalMeteorShowerBuilder"/>); the turret follows its <c>Computer.poll</c> and <c>isValidTarget</c>. The NEW readings
/// are listed in <see cref="NewRules"/>.
/// </summary>
public static class OriginalDefenseSatelliteBuilder
{
    public const string DocumentId = "original_defense_satellites";
    /// <summary>NEW placement seed; the client derives a fresh one per sector instance.</summary>
    public const ulong Seed = 0x52545F4445465341UL; // "RT_DEFSA"
    /// <summary>The cannon whose provisional speed, size and life scale the satellite's shot (the player's Plasma Cannon, ITM 1004).</summary>
    public const int ReferenceCannonId = OriginalMeteorShowerBuilder.ReferenceCannonId;
    /// <summary>The emulator's turret timers count in 10 ms units (fireDelay and reloadDelayNormal x 10, RepairRate x 10).</summary>
    public const float TicksPerTenMilliseconds = WorldSimulation.TickRate / 100f;

    private const int FX = 4, FY = 5, FWidth = 6, FHeight = 7, FInitialCount = 10, FRelativeId = 8, FHuntFrequency = 9, FAttemptDelay = 11, FSucceedDelay = 12,
        FProbability = 13, FMinPlayers = 14, FMaxPlayers = 15, FMinPlayerDistance = 16, FMaxPlayerDistance = 17, FMaxTypeInArea = 18,
        FMaxTypeInLevel = 19;

    /// <summary>f[9] HuntFrequency: with no pilot asking, the emulator's search takes only objects of frequency -1 or 9999.</summary>
    private const int UnownedHuntFrequency = -3;

    public static readonly IReadOnlyList<string> NewRules =
    [
        "Spawners: LIO type 5 v23 rows whose f[20] is -410 place VEH 410 GunSat, as the emulator reads a negative f[20] (ArenaLio.hideSpawn/hideVehicle at bb97579). f[10] InitialCount, f[11]/f[12] Attempt/SucceedDelay in tenths of a second (6000 = 600 s), f[13] Probability, f[14]/f[15] Min/MaxPlayers, f[16]/f[17] Min/MaxPlayerDistance (99999 = no check), f[18] MaxTypeInArea (1: a satellite comes back only when its own area is empty), f[19] MaxTypeInLevel, f[25] AssignFrequency = the team the satellite belongs to. The emulator is a reconstruction, not the native server (RECONSTRUCTED).",
        "Positions f[4]/f[5] are the area centre and f[6]/f[7] its full size in map pixels, moved by the LVL offset (48 px) like every LIO position; a point on a blocked tile is retried up to 10 times.",
        "Turret (emulator Computer.poll and isValidTarget): it fires only at a pilot of another team who is alive, within VEH TrackingRadius and FireRadius (both 2500), and not hidden behind a wall; one shot every ITM fireDelay (25 x 10 ms), and after ammoCapacity shots (5) it reloads for reloadDelayNormal (150 x 10 ms). Shots are aimed where the pilot will be if they hold course (computeLeadFireAngle, without its 256-step angle and 0.7 isometric Y scale). TrackingWeightLow/High (0 to 10,000,000) is not checked: every player hull weighs 10,000 (VEH f[7]), inside it. AngleStart/AngleLength are 0: no angle limit. RotateSpeed and TrackingTime are kept raw; the emulator turns the turret at once.",
        "NEW line of sight: VEH ObeyLos=1 hides a pilot behind walls. The emulator walks LVL vision tiles; the map here only has blocked tiles, so a wall between the satellite and the pilot stands in for them.",
        "Repair: while its hull is at least HitpointsRequiredToOperate (5) it repairs RepairRate / 100 hull every RepairRate x 10 ms (0.5 every 0.5 s for the GunSat), as Computer.poll reads the field; below 5 hull it neither repairs nor fires. NEW (pending the owner's ruling, November 10, 2026): a satellite below 5 hull does not count toward its spawner's MaxTypeInArea/MaxTypeInLevel, and the spawner's next successful placement in its area replaces it. In the emulator it stays disabled and keeps blocking its own respawn for as long as the server runs. NEW: the emulator ties the repair step to its update-packet timer; here it is a steady interval. Repairs keep running in real time while the world does not tick, like every sector timer (owner rule, November 2, 2026).",
        "Damage: the player's shots take their hull damage off the satellite (it has no shield and no energy: VEH EnergyMax 0, ComputerEnergyMax 0). The player's shots pass through satellites of the player's own team. NEW: the satellite's own VEH armour is not applied to the player's shots yet (RT-F041). Ships fly through satellites (no ship collision yet).",
        "Destruction: at 0 hull the satellite is removed and its spawner places a new one on a later attempt. NEW: no credits or bounty are paid for it, and its VEH ExplodeItemId (3004) is not applied yet (no explosion-effect system for structures). Its VEH DropItemId/DropItemQuantity (f[68]/f[69], e.g. 2008 Wreckage x1) are now applied as a hull-wreck pile through DropHullWreck with droppedBy null (NEW: the destruction path knows the shooting ship id, not a pilot profile id).",
        "Cannon speed, life and damage from ITM 1038 through OriginalWeaponBuilder, in the emulator's projectile units like the player's cannons (G10 W2/W3, RECONSTRUCTED): muzzleVelocity 4000 thousandths of a pixel per 10 ms = 400 px/s and aliveTime 550 x 10 ms = 5.5 s, so a shot reaches 2,200 px and a pilot between 2,200 and 2,500 px is fired at but not hit, as in the emulator. Its hull damage keeps its ITM damage type, and armour reduces it like any other hit of that type (RT-F041). NEW: its hit radius is its proximity radius scaled by the factor that gives the player's Plasma Cannon (ITM 1004) its provisional radius, as the meteor showers do.",
        "Safe zones (RT-F065): a satellite does not fire at a pilot inside a safe zone, and its shots do not hurt one, like every shot.",
    ];

    /// <summary>The readings that apply to the Null Death Orb and Null Kill Station on top of <see cref="NewRules"/> (RT-F059).</summary>
    public static readonly IReadOnlyList<string> NullRules =
    [
        "Null structures (RT-F059): LIO rows 19 DeathOrbSpawn (f[20] -401) and 23 KillStationSpawn (f[20] -405) place VEH 401 Null Death Orb and VEH 405 Null Kill Station through the same hide loop and turret rules as the GunSat. Their f[25] AssignFrequency is 9999, which is no CFG team, so the emulator's team check never matches: they fire at every pilot and the player's shots always hit them (RECONSTRUCTED).",
        "The warning in f[23] ('Attention! A Null Death Orb has been detected! All pilots on alert!' and the Kill Station twin) is announced to every pilot when a structure is placed. NEW: the client shows it as a message; the original delivery (zone-wide chat line) is not pinned.",
        "Both rows have f[8] RelativeId 4 and no position of their own: the emulator (ArenaLio.hideSpawn/findRelativeID) places them in a 2000 x 2000 area around an unowned object with that relative id and does nothing while there is none. Only the drops of LIO row 54 Global Tellerium SpawnG (f[24] RelativeId 4) have it, and that row needs 80 players in the sector (f[14]), so the Null come only to a crowded sector. MinPlayerDistance 1000, MaxTypeInArea 2 (Orb) or 1 (Station), MaxTypeInLevel 1 and 4800 s (48000 tenths of a second) between attempts, with InitialCount 0, so nothing stands until the first attempt 80 minutes after the sector starts.",
        "Weapons: ITM 1014 DeathOrbCannon (Energy hull damage 20, drain 750, muzzle 350 px/s, 20 s, one shot every 1.5 s, no clip) and ITM 1037 DeathRay (same damage and drain, 400 px/s, 1.5 s between shots). Their long lives let a shot cross the whole 2,500 px FireRadius. NEW: hit radius scaled by the Plasma Cannon factor like every hazard shot, and no shot bounces or travels as a beam.",
        "Not done (RT-F059 stays open): Null Wreckage (NWS 268, no ITM row is named that; both rows drop ordinary Wreckage x1, now applied on destruction), explosion on destruction (f[64] 3004), 'large amount of wreckage' (NWS 340), the Pirate Base row (-403) and native verification. The Pirate Base row 20 looks for relative id 6, which no LIO, VEH or ITM record of the pinned zone has, so the emulator never places it and neither does this catalog.",
    ];

    /// <summary>The readings that apply to the Solar Mold and its spores on top of <see cref="NewRules"/> (RT-F062).</summary>
    public static readonly IReadOnlyList<string> MoldRules =
    [
        "Solar Mold (RT-F062): LIO row 80 (f[20] -409) places one VEH 409 Solar Mold in its 8000 x 8000 area when the sector starts (InitialCount 1) and another 4800 s after an attempt once it is gone (MaxTypeInLevel 1), at least 1000 px from a pilot, with the announcement 'Solar Mold infestation reported!'. It has 500 hull, repairs 1 hull a second (RepairRate 100) and carries no weapon.",
        "Mold Spores: LIO row 81 (f[20] -414) has f[8] RelativeId 20, the Solar Mold's VEH f[137] RelativeId, so the emulator places each spore in a 500 x 500 area around a standing mold: one every 50 s (f[12]), at most 20 in the area and in the sector. Without a mold no spore appears; spores already out stay until destroyed. f[9] HuntFrequency -3 with no pilot asking means only unowned objects count (AssignFrequency 9999 or -1).",
        "A spore is a turret like the GunSat: 75 hull, FireRadius 2500, and ITM 1088 MoldSporeBeam (Energy hull damage 6, drain 300, 500 px/s, 5.5 s, one shot every 0.35 s, 2 s reload after 3 shots). Mold and spores belong to no team: every pilot is a target and the player's shots always hit them.",
        "Not done (RT-F062 stays open): 'Mold Spores drop prizes' (NWS 336; the spore's VEH f[68]/f[69] Wreckage x1 drop is now applied on destruction, as for every structure, but whether that is the prize is unproven; the Solar Mold 409 drops nothing, f[68]=0), 'more than 1 Solar Mold' (NWS 278; this LIO allows one), 35 hull (NWS 337; this VEH says 75), VEH density limits (player-built structures only), explosions and native verification.",
    ];

    public static DefenseSatelliteDocument Build(string assetsRoot)
    {
        var satellites = OriginalDefenseSatellites.Load(assetsRoot);
        var items = OriginalItemCatalog.Load(assetsRoot);
        var cfg = OriginalCfg.LoadRogue(assetsRoot);
        var hulls = OriginalHullCatalog.Load(assetsRoot);
        return Build(satellites, items.ById(ReferenceCannonId), cfg, hulls, OriginalNullStructureSpawns.Load(assetsRoot), OriginalSolarMoldSpawns.Load(assetsRoot));
    }

    public static DefenseSatelliteDocument Build(OriginalDefenseSatellites satellites, OriginalItem referenceCannon, OriginalCfg cfg,
        OriginalHullCatalog hulls, OriginalNullStructureSpawns? nulls = null, OriginalSolarMoldSpawns? mold = null)
    {
        ArgumentNullException.ThrowIfNull(satellites);
        ArgumentNullException.ThrowIfNull(referenceCannon);
        ArgumentNullException.ThrowIfNull(cfg);
        ArgumentNullException.ThrowIfNull(hulls);
        var derived = DeriveKind(satellites.Record, satellites.Weapon, satellites.Projectile, satellites.ReloadDelayNormal, referenceCannon, hulls);
        var record = satellites.Record;
        var others = new List<DerivedDefenseSatellite>();
        var unowned = new List<DerivedDefenseSatelliteSpawn>();
        void AddUnowned(int id, string name, int row, IReadOnlyList<OriginalInt> raw, Func<int, int> f, int vehicleId, string announcement)
        {
            var frequency = f(OriginalDefenseSatellites.AssignFrequencyField);
            if (frequency != OriginalNullStructureSpawns.NoTeamFrequency)
                throw new OriginalDataException($"LIO row {row} '{name}' f[{OriginalDefenseSatellites.AssignFrequencyField}]={frequency}, expected {OriginalNullStructureSpawns.NoTeamFrequency} (no team).");
            unowned.Add(DeriveSpawn(id, name, 0, "none (AssignFrequency 9999)", row, raw, f, vehicleId, true, announcement));
        }
        if (nulls is not null)
        {
            foreach (var npc in nulls.Npcs.Npcs)
            {
                var kind = DeriveKind(npc.Record, nulls.Weapons[npc.VehicleId], nulls.Projectiles[npc.VehicleId],
                    nulls.Weapons[npc.VehicleId].Record.Int(OriginalDefenseSatellites.ReloadDelayNormalField), referenceCannon, hulls);
                others.Add(kind);
            }
            foreach (var row in nulls.Spawns) AddUnowned(row.Id, row.Name, row.Row, row.Raw, row.F, row.VehicleId, row.Announcement);
        }
        if (mold is not null)
        {
            others.Add(DeriveUnarmed(mold.Mold));
            others.Add(DeriveKind(mold.Spore, mold.SporeWeapon, mold.SporeProjectile,
                mold.SporeWeapon.Record.Int(OriginalDefenseSatellites.ReloadDelayNormalField), referenceCannon, hulls));
            foreach (var row in mold.Spawns) AddUnowned(row.Id, row.Name, row.Row, row.Raw, row.F, row.VehicleId, row.Announcement);
        }
        var spawns = satellites.Spawns.Select(row =>
        {
            var team = row.F(OriginalDefenseSatellites.AssignFrequencyField);
            if (team < 0 || team >= OriginalTeamInfo.TeamCount)
                throw new OriginalDataException($"LIO row {row.Row} '{row.Name}' f[{OriginalDefenseSatellites.AssignFrequencyField}]={team} is not a CFG team.");
            return DeriveSpawn(row.Id, row.Name, team, OriginalTeamInfo.Read(cfg, team).Name, row.Row, row.Raw, row.F, null, false, null);
        }).Concat(unowned).ToArray();

        return new DefenseSatelliteDocument(DocumentId, "ORIGINAL+RECONSTRUCTED+NEW",
            $"Derived by OriginalDefenseSatelliteBuilder from pinned {OriginalSafeZones.LioRogue.RelativePath} (type 5 v23 rows with f[20] = {OriginalDefenseSatellites.ActorValue}), {PinnedAssets.Veh.RelativePath} row {record.RowNumber} (id {OriginalDefenseSatellites.VehicleId}) and {PinnedAssets.Itm.RelativePath} row {satellites.Weapon.RowNumber} (id {satellites.Weapon.Id}) scaled against row {referenceCannon.RowNumber} (id {referenceCannon.Id}); team names from CFG [TeamInfoN]; field meanings from the InfantryOnline emulator at bb97579; regenerate, never hand-edit.",
            [.. NewRules, .. nulls is null ? [] : NullRules, .. mold is null ? [] : MoldRules], Seed, derived, others, spawns);
    }

    internal static DerivedDefenseSatellite DeriveKind(OriginalComputerRecord record, OriginalItem weapon, OriginalProjectile projectile,
        OriginalInt reloadDelay, OriginalItem referenceCannon, OriginalHullCatalog hulls)
    {
        if (record.Destroyable.Value != 1)
            throw new OriginalDataException($"VEH {record.Id} Destroyable={record.Destroyable.Value}; the builder reads a destroyable satellite.");
        if (record.AngleStart.Value != 0 || record.AngleLength.Value != 0)
            throw new OriginalDataException($"VEH {record.Id} has an angle limit ({record.AngleStart.Value}, {record.AngleLength.Value}); the builder reads none.");
        if (record.ComputerEnergyMax.Value != 0)
            throw new OriginalDataException($"VEH {record.Id} ComputerEnergyMax={record.ComputerEnergyMax.Value}; the builder reads no energy gate.");
        var low = record.TrackingWeightLow.Value;
        var high = record.TrackingWeightHigh.Value;
        if (hulls.Hulls.Any(h => h.Weight.Value < low || h.Weight.Value > high))
            throw new OriginalDataException($"A player hull weighs outside VEH {record.Id} TrackingWeight {low}..{high}; the builder does not check weight.");

        var reference = OriginalProjectile.Of(referenceCannon);
        var provisional = OriginalWeaponBuilder.Weapon(referenceCannon);
        // Speed, life and damage type come out of OriginalWeaponBuilder in the emulator's units (G10 W2/W3, #133; RT-F041, #129);
        // only the radius is scaled, as for the meteors.
        var cannon = OriginalWeaponBuilder.Weapon(weapon) with
        {
            ProjectileRadius = Scale(projectile.ProximityRadius.Value, reference.ProximityRadius.Value, provisional.ProjectileRadius),
            InheritsShipVelocity = false,
            EnergyCost = 0,
        };
        cannon = cannon with
        {
            NewValues =
            [
                $"Muzzle velocity {cannon.MuzzleVelocity} px/s = raw {projectile.MuzzleVelocity.Value} thousandths of a pixel per 10 ms, and lifetime {cannon.LifetimeSeconds} s = raw {projectile.AliveTime.Value} x 10 ms, in the emulator's units (RECONSTRUCTED, G10 W2/W3). A shot reaches {cannon.MuzzleVelocity * cannon.LifetimeSeconds} px, {(cannon.MuzzleVelocity * cannon.LifetimeSeconds < record.FireRadius.Value ? "short of" : "beyond")} the {record.FireRadius.Value} px FireRadius, as in the emulator.",
                $"Radius {cannon.ProjectileRadius} = raw proximity {projectile.ProximityRadius.Value} x {provisional.ProjectileRadius}/{reference.ProximityRadius.Value} (Plasma Cannon scale; meaning open).",
                "A shot does not inherit the satellite's velocity (it does not move) and costs it no energy (the emulator's turret never pays). It stops on walls and asteroids; its BounceCount is not applied.",
                $"{cannon.DamageType} hull damage: armour reduces it by its {cannon.DamageType} protection like any other {cannon.DamageType} hit (RT-F041).",
            ],
        };

        var repair = record.RepairRate.Value;
        var derived = new DerivedDefenseSatellite(
            record.Id.ToString(CultureInfo.InvariantCulture), record.Name, record.Hitpoints.Value, record.PhysicalRadius.Value,
            record.TrackingRadius.Value, record.FireRadius.Value,
            TenMs(projectile.FireDelay.Value), Math.Max(0, projectile.AmmoCapacity.Value), Math.Max(0, (int)MathF.Round(reloadDelay.Value * TicksPerTenMilliseconds)),
            repair > 0 ? TenMs(repair) : 0, repair > 0 ? repair / 100f : 0, record.HitpointsRequiredToOperate.Value, record.ObeyLos.Value != 0,
            cannon,
            new DefenseSatelliteSource(record.RowNumber, weapon.RowNumber, new Dictionary<string, int>
            {
                ["vehHitpoints"] = record.Hitpoints.Value,
                ["vehPhysicalRadius"] = record.PhysicalRadius.Value,
                ["vehRotateSpeed"] = record.RotateSpeed.Value,
                ["vehAngleStart"] = record.AngleStart.Value,
                ["vehAngleLength"] = record.AngleLength.Value,
                ["vehTrackingTime"] = record.TrackingTime.Value,
                ["vehTrackingRadius"] = record.TrackingRadius.Value,
                ["vehTrackingWeightLow"] = low,
                ["vehTrackingWeightHigh"] = high,
                ["vehFireRadius"] = record.FireRadius.Value,
                ["vehRepairRate"] = repair,
                ["vehHitpointsRequiredToOperate"] = record.HitpointsRequiredToOperate.Value,
                ["vehObeyLos"] = record.ObeyLos.Value,
                ["vehComputerEnergyMax"] = record.ComputerEnergyMax.Value,
                ["vehDestroyable"] = record.Destroyable.Value,
                ["vehExplodeItemId"] = record.ExplodeItemId.Value,
                ["vehDropItemId"] = record.DropItemId.Value,
                ["vehDropItemQuantity"] = record.DropItemQuantity.Value,
                ["itmFireDelay"] = projectile.FireDelay.Value,
                ["itmAmmoUsedPerShot"] = projectile.AmmoUsedPerShot.Value,
                ["itmAmmoCapacity"] = projectile.AmmoCapacity.Value,
                ["itmReloadDelayNormal"] = reloadDelay.Value,
                ["itmMuzzleVelocity"] = projectile.MuzzleVelocity.Value,
                ["itmAliveTime"] = projectile.AliveTime.Value,
                ["itmProximityRadius"] = projectile.ProximityRadius.Value,
                ["itmBounceCount"] = projectile.BounceCount.Value,
            }), null, record.DropItemId.Value, record.DropItemQuantity.Value);
        return derived;
    }

    /// <summary>A structure with no weapon: hull, size and repair only.</summary>
    internal static DerivedDefenseSatellite DeriveUnarmed(OriginalComputerRecord record)
    {
        if (record.Destroyable.Value != 1)
            throw new OriginalDataException($"VEH {record.Id} Destroyable={record.Destroyable.Value}; the builder reads a destroyable structure.");
        var repair = record.RepairRate.Value;
        return new DerivedDefenseSatellite(record.Id.ToString(CultureInfo.InvariantCulture), record.Name, record.Hitpoints.Value, record.PhysicalRadius.Value,
            0, 0, 0, 0, 0, repair > 0 ? TenMs(repair) : 0, repair > 0 ? repair / 100f : 0, record.HitpointsRequiredToOperate.Value, record.ObeyLos.Value != 0, null,
            new DefenseSatelliteSource(record.RowNumber, null, new Dictionary<string, int>
            {
                ["vehHitpoints"] = record.Hitpoints.Value,
                ["vehPhysicalRadius"] = record.PhysicalRadius.Value,
                ["vehRepairRate"] = repair,
                ["vehHitpointsRequiredToOperate"] = record.HitpointsRequiredToOperate.Value,
                ["vehDestroyable"] = record.Destroyable.Value,
                ["vehRelativeId"] = record.RelativeId.Value,
                ["vehDropItemId"] = record.DropItemId.Value,
                ["vehDropItemQuantity"] = record.DropItemQuantity.Value,
            }), record.RelativeId.Value == 0 ? null : record.RelativeId.Value, record.DropItemId.Value, record.DropItemQuantity.Value);
    }

    private static DerivedDefenseSatelliteSpawn DeriveSpawn(int id, string name, int team, string teamName, int lioRow, IReadOnlyList<OriginalInt> raw,
        Func<int, int> f, int? vehicleId, bool hostileToAll, string? announcement)
    {
        var maxDistance = f(FMaxPlayerDistance);
        var relativeId = f(FRelativeId);
        if (relativeId != 0 && f(FHuntFrequency) != UnownedHuntFrequency)
            throw new OriginalDataException($"LIO row {lioRow} '{name}' f[{FHuntFrequency}]={f(FHuntFrequency)}; the builder reads a relative row that looks for unowned objects ({UnownedHuntFrequency}).");
        return new DerivedDefenseSatelliteSpawn(id.ToString(CultureInfo.InvariantCulture), name, team, teamName,
            OriginalMapBuilder.World(f(FX)), OriginalMapBuilder.World(f(FY)), f(FWidth), f(FHeight),
            Ticks(f(FAttemptDelay)), Ticks(f(FSucceedDelay)), f(FInitialCount), f(FProbability),
            f(FMinPlayers), f(FMaxPlayers), f(FMinPlayerDistance),
            maxDistance >= OriginalMineralFieldBuilder.NoMaxPlayerDistance ? 0 : maxDistance,
            f(FMaxTypeInArea), f(FMaxTypeInLevel),
            new DefenseSatelliteSpawnSource(lioRow, name, raw.ToDictionary(r => $"f{r.FieldIndex}", r => r.Value)),
            vehicleId?.ToString(CultureInfo.InvariantCulture), hostileToAll, string.IsNullOrWhiteSpace(announcement) ? null : announcement,
            relativeId == 0 ? null : relativeId);
    }

    private static float Scale(int raw, int referenceRaw, float referenceValue) =>
        referenceRaw > 0 ? MathF.Round(raw * referenceValue / referenceRaw, 3) : throw new OriginalDataException("The reference cannon has no raw value to scale by.");

    private static int Ticks(int raw) => Math.Max(1, (int)MathF.Round(raw * OriginalMineralFieldBuilder.TicksPerRawDelayUnit));

    private static int TenMs(int raw) => Math.Max(1, (int)MathF.Round(raw * TicksPerTenMilliseconds));
}
