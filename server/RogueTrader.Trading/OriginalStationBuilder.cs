using System.Globalization;
using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.Trading;

/// <summary>
/// Derives the testbed Trading Outpost from the pinned original files (queue M8 follow-up). Taken from the originals: the
/// station name (VEH id 404), the seven resources with their raw ITM mass, the four trade recipes and their credit values
/// (RT-F045), the three repair rows with their raw amounts (RT-F047), and the upgrade/armor rows with name, raw buy price,
/// family, held category f[20] and raw modifier block f[42..44] (RT-F041/F048). Everything else is NEW/provisional and is
/// listed in <see cref="StationDefinition.NewValues"/>: placement, dock radius, starting wallet, hold capacity, repair prices,
/// collectible piles, credits per unit, and every upgrade effect.
/// </summary>
public static class OriginalStationBuilder
{
    public const string StationId = "trading_outpost";

    // ---- NEW/provisional values (no original source) -----------------------------------------------------------------
    /// <summary>
    /// The station stands at the centre of LIO row 11 'ColdHarbor' (1984, 1744), the Cold Harbor SpaceDock whose [Terrain10]
    /// is the store zone, moved by the LVL offset like every LIO position. The dock radius is NEW.
    /// </summary>
    private const int ColdHarborLioX = 1984, ColdHarborLioY = 1744;
    private static readonly float StationX = OriginalMapBuilder.World(ColdHarborLioX), StationY = OriginalMapBuilder.World(ColdHarborLioY);
    private const float DockRadius = 150;
    /// <summary>CFG [Event] FirstTimeInvSetup runs setcash=0; RPG f[38]=3499 (upstream name CashAdjustment) is the unproven alternative.</summary>
    private const long StartingWallet = 0;
    /// <summary>Steve's Full Repair price (Nov 4 2026); the original Repair Dock (VEH id 407) does not sell a Full Repair.</summary>
    private const long FullRepairPrice = 500;
    /// <summary>The original repair that fills the hull (ITM id 43, raw amount 50 = every original hull's points).</summary>
    private const string FullRepairName = "Full Repair";
    /// <summary>NEW unit reading: a utility item's f[42..45] flight fields are per mille of the hull's own value.</summary>
    private const float PerMille = 1000f;

    private static readonly string[] NewValueNotes =
    [
        "Position: the main station is the Cold Harbor SpaceDock (LIO row 11, map 1936, 1696), whose terrain 10 is the original store zone; it sells upgrades and hulls and holds the hangar. Every other team's home store stands at the open store-zone (terrain 10) point nearest the centre of its LIO station-area row. Dock radius 150 map pixels at the stores; the refineries, Trading Posts and Repair Docks use the original CFG ComputerProduceRadius 250.",
        "Services (Steve, November 4, 2026): goods and the Trading Outpost recipes trade only at the Trading Posts (LIO type 5 rows placing actor -404, VEH 404 Trading Outpost, terrain 15), and repairs are sold only at the Repair Docks (actor -407, VEH 407 Repair Dock, terrain 9). Upgrades and hulls sell at every team's home store (NEW: whether the original restricted a store to its team is unknown).",
        "Starting wallet 0 (follows CFG FirstTimeInvSetup setcash=0; RPG f[38]=3499 unproven alternative).",
        "Trading Posts (RT-F045): every recipe value is original (VEH id 404 ComputerProduct blocks read with the emulator's ArenaComputer rules: every unit held is handed in, one credit item per unit, free; Trade Tellerium and Trade Krandazite take Time 150 x 10 ms = 1.5 s, Wreckage and Alloy are instant; each credit item pays its ITM f[31] Cash, applied by Player.applyMultiItem), and the posts are used within CFG [Vehicle] ComputerProduceRadius=250. NEW, as at the refineries: the order is committed in one transaction when its time ends, and 'one timed order at a time' (ComputerProduceInParallel=0) is kept per pilot across the refineries and Trading Posts.",
        "Repair Docks (RT-F047): the services are the original VEH id 407 product blocks read with the emulator's ArenaComputer rules: 'Repair 5 Hull Points' (MultiItem 39 Minor Repair, f[33] Health 5) for Cost 10, 'Repair 10 Hull Points' (MultiItem 40 Major Repair, Health 10) for Cost 20, and 'Remove Armor' (UpgradeItem 41, which swaps the first armour held for the empty ArmorRemoveHack 42, emulator Player.applyUpgradeItem) for Cost 100, each taking Time 150 x 10 ms = 1.5 s, within CFG [Vehicle] ComputerProduceRadius=250. NEW: Health is read as hull points; Full Repair (ITM 43, 500 credits, Steve's price, instant) restores the whole hull although the original dock does not sell it; a hull repair at full hull and Remove Armor with no armour are refused and never charged; as at the refineries, the order is committed when its time ends and one timed order runs at a time per pilot.",
        "Upgrade effects (RT-F048/RT-F032): every type 13 item is read with the emulator's UtilityItem layout, whose field names match each pinned description: f[42] Vehicle Top Speed, f[43] Vehicle Hyper Top Speed (the Shift boost), f[44] Vehicle Thrust (forward, reverse and boost thrust), f[45] Vehicle Rotate, f[33] Extra Capacity (energy) and f[34] Recharge Rate. NEW units, because the emulator never applies these fields: f[42..45] are per mille of the hull's value (SuperBoosters +8% top speed and +10% boost top speed, Turbo Maneuver Thrusters +5% rotation, Duraplas Armor -7.5%/-7.5%/-2%), and f[33]/f[34] add to the hull's own energy units (Turbo Capacitor +150 of 1700 energy, Turbocharger +10 of 105 per second, HyperBoosters -3.5 per second). Armour protects by damage type from ITM f[52..57] (Ignore in thousandths of a hull point, Percent read as per mille). HyperCore and the five HyperDrive abilities are key actions with no ship statistic (RT-F054: owned once each, outside the held-category slot; energy -2 per terrain = full energy and fire delay as cooldown are NEW readings, see HyperDrive); Hyper Beacon, Controlled Hyper Jump and Hyper Gate have no destination in the pinned record (warp group f[94] = 0) and are refused with NoDestination. Only the highest-priced owned item per held category f[20] is active (CFG LimitN=1).",
        "Weapons: guns, bomb projectors, missile launchers and defensive weapons are sold at every home store for their raw price f[8]. In each slot the highest-priced one the pilot bought and the flown hull can carry is fitted; the gun a hull comes with is used when no bought one can be. Weapons are kept when the ship is destroyed and sell back for their raw f[15]. A weapon that needs ammunition is passed over while the pilot carries none.",
        "Ammunition: sold at every home store for its raw f[8] and bought back for its raw f[15]; a hold carries at most the magnitude of the negative f[13] maxAllowed (the emulator's Player.inventoryModify); rounds are bought items, so they stay with the pilot when the ship is destroyed (Steve, Nov 3 2026), although NWS row 338 has a destroyed ship drop part of its ammunition.",
        "Collectible piles: placement (offsets from the station) and quantities.",
        "Refinery (RT-F044): both original refineries stand where LIO type 5 rows 13 'RefineryA' and 14 'RefineryB' place actor -400, and every recipe value is original (VEH id 400 ComputerProduct blocks, CFG [Vehicle] ComputerProduceRadius=250 and ComputerProduceInParallel=0, read with the emulator's ArenaComputer rules). NEW: the order is committed in one transaction when the refining time ends (the emulator takes the ore when the order is placed), so a lost order never loses or duplicates cargo; and 'one timed order at a time' is kept per pilot, because the emulator's single production line belongs to the whole arena.",
    ];

    public const string RefineryId = "refinery";
    /// <summary>Actor id that LIO type 5 rows 13 and 14 place (VEH id 400 is the Refinery).</summary>
    public const int RefineryActor = -OriginalRefinery.VehicleId;
    /// <summary>CFG [Vehicle] key: how close a pilot must be to use a computer vehicle such as the refinery (emulator handlePlayerProduce).</summary>
    public const string ComputerProduceRadiusKey = "ComputerProduceRadius";

    public const int TradingPostActor = -OriginalTradingPost.VehicleId;
    /// <summary>VEH id 407 is the Repair Dock; LIO type 5 rows place it as actor -407.</summary>
    public const int RepairDockVehicleId = 407;
    public const int RepairDockActor = -RepairDockVehicleId;
    private const int AreaType = 8;

    /// <summary>
    /// The station id of a team's home store: the main station for team 0 (kept as <see cref="StationId"/> so saved ledgers stay
    /// valid), <c>store_&lt;name&gt;</c> for the others.
    /// </summary>
    public static string StoreIdOf(int team, string teamName) => team == OriginalMapBuilder.PilotTeam ? StationId : $"store_{Slug(teamName)}";

    /// <param name="map">The derived map (<c>data/sectors/rogue_map.json</c>); stores move to its nearest open point.</param>
    /// <param name="teams">The sector's teams (<c>data/sectors/rogue.json</c>); each one gets its home store.</param>
    public static StationDefinition Build(string assetsRoot, SectorMap map, IReadOnlyList<TeamDefinition> teams)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(teams);
        var items = OriginalItemCatalog.Load(assetsRoot);
        var veh = RawRecordReader.Parse(AssetIntegrity.ReadVerified(assetsRoot, PinnedAssets.Veh), PinnedAssets.Veh.RelativePath);
        var lio = RawRecordReader.Parse(AssetIntegrity.ReadVerified(assetsRoot, OriginalSafeZones.LioRogue), OriginalSafeZones.LioRogue.RelativePath);
        var hulls = OriginalHullCatalog.Load(assetsRoot);
        var home = teams.FirstOrDefault(t => t.Index == OriginalMapBuilder.PilotTeam)?.Name;
        var cfg = OriginalCfg.LoadRogue(assetsRoot);
        var produceRadius = cfg.Section("Vehicle").Int(ComputerProduceRadiusKey);
        var heldLimits = OriginalHeldCategoryLimit.All(cfg).Where(l => (l.CategoryId is 15 or 16 or 17 or 20) && !l.ExtendedIsUnlimited)
            .ToDictionary(l => l.CategoryId, l => l.ExtendedLimit);
        var (refinery, moreRefineries) = Refineries(veh, lio, items, map, produceRadius);
        var recipes = OriginalTradingPost.FromRecords(veh, items);
        var repairDock = OriginalRepairDock.FromRecords(veh, items);
        return Build(items, recipes, home ?? StationName(veh), refinery, repairDock,
            OriginalShipBuilder.StationShips(hulls, items), [.. moreRefineries, .. Outposts(veh, lio, map, teams, produceRadius)],
            OriginalWeaponBuilder.StationWeapons(hulls, items), OriginalMineBuilder.StoreMines(hulls, items),
            OriginalStructureBuilder.Build(assetsRoot, items, Trades(recipes), refinery.Recipes, Repairs(repairDock), produceRadius),
            heldCategoryLimits: heldLimits, hulls: hulls);
    }

    /// <summary>
    /// The Trading Posts and Repair Docks in LIO order (named after their VEH row and the letter ending the LIO name), then the
    /// home store of every team after the first, at the open point nearest the centre of the LIO station-area row (type 8) whose
    /// name, without spaces, starts with the team's name.
    /// </summary>
    /// <param name="produceRadius">CFG [Vehicle] ComputerProduceRadius: how close a pilot must be to use a Trading Post (a computer vehicle).</param>
    private static IReadOnlyList<ServiceSite> Outposts(IReadOnlyList<RawRecord> veh, IReadOnlyList<RawRecord> lio, SectorMap map, IReadOnlyList<TeamDefinition> teams,
        float produceRadius)
    {
        var sites = new List<ServiceSite>();
        foreach (var (actor, service, vehicle, prefix, radius) in new[]
                 {
                     (TradingPostActor, SiteServices.Trade, OriginalTradingPost.VehicleId, "trading_post", produceRadius),
                     (RepairDockActor, SiteServices.Repair, RepairDockVehicleId, "repair_dock", produceRadius),
                 })
        {
            var name = VehName(veh, vehicle);
            foreach (var row in lio.Where(r => r.FieldCount == OriginalMineralSpawns.FieldCount && r.Value(0) == "5" && r.Int(OriginalMineralSpawns.ItemField).Value == actor))
            {
                var letter = row.Value(3).Trim('"')[^1..].ToUpperInvariant();
                var at = new Vector2(OriginalMapBuilder.World(row.Int(4).Value), OriginalMapBuilder.World(row.Int(5).Value));
                if (map.IsBlocked(at)) throw new OriginalDataException($"LIO row {row.RowNumber} {name} stands on a blocked tile.");
                sites.Add(new ServiceSite($"{prefix}_{letter.ToLowerInvariant()}", $"{name} {letter}", service, at.X, at.Y, radius) { LioRow = row.RowNumber });
            }
        }
        static string Squash(string text) => string.Concat(text.Where(char.IsLetterOrDigit)).ToLowerInvariant();
        foreach (var team in teams.Where(t => t.HasHomeStation && t.Index != OriginalMapBuilder.PilotTeam))
        {
            var area = lio.FirstOrDefault(r => r.FieldCount > 7 && r.Value(0) == AreaType.ToString(CultureInfo.InvariantCulture)
                && Squash(r.Value(3).Trim('"')).StartsWith(Squash(team.Name), StringComparison.Ordinal))
                ?? throw new OriginalDataException($"No LIO station area is named after team {team.Index} '{team.Name}'.");
            var centre = new Vector2(OriginalMapBuilder.World(area.Int(4).Value), OriginalMapBuilder.World(area.Int(5).Value));
            var at = map.NearestOpen(centre, area.Int(6).Value / 2f, area.Int(7).Value / 2f, OriginalMapBuilder.StoreZoneTerrain)
                ?? throw new OriginalDataException($"LIO row {area.RowNumber} '{team.Name}' has no open tile.");
            sites.Add(new ServiceSite(StoreIdOf(team.Index, team.Name), team.Name, SiteServices.Store, at.X, at.Y, DockRadius) { LioRow = area.RowNumber });
        }
        return sites;
    }

    private static string VehName(IReadOnlyList<RawRecord> veh, int vehicleId)
    {
        var row = veh.Single(v => v.FieldCount > 3 && v.Value(2) == vehicleId.ToString(CultureInfo.InvariantCulture));
        return row.Value(3).Trim('"');
    }

    /// <summary>
    /// The refineries: name and recipes from VEH id 400, one per LIO type 5 row that places actor -400, in LIO order and named
    /// after the letter ending the LIO name. The first keeps the station id <see cref="RefineryId"/> (saved ledgers name it); the
    /// others are refine outposts. Each is usable within the CFG ComputerProduceRadius.
    /// </summary>
    private static (RefineryDefinition First, IReadOnlyList<ServiceSite> More) Refineries(IReadOnlyList<RawRecord> veh, IReadOnlyList<RawRecord> lio,
        OriginalItemCatalog items, SectorMap map, float radius)
    {
        var rows = lio.Where(r => r.FieldCount == OriginalMineralSpawns.FieldCount && r.Value(0) == "5" && r.Int(OriginalMineralSpawns.ItemField).Value == RefineryActor).ToList();
        if (rows.Count != OriginalRefinery.PlacementCount)
            throw new OriginalDataException($"LIO places the refinery {rows.Count} times, expected {OriginalRefinery.PlacementCount}.");
        var name = VehName(veh, OriginalRefinery.VehicleId);
        if (string.IsNullOrWhiteSpace(name)) name = "Refinery";
        var sites = rows.Select(row =>
        {
            var letter = row.Value(3).Trim('"')[^1..].ToUpperInvariant();
            var at = new Vector2(OriginalMapBuilder.World(row.Int(4).Value), OriginalMapBuilder.World(row.Int(5).Value));
            if (map.IsBlocked(at)) throw new OriginalDataException($"LIO row {row.RowNumber} {name} stands on a blocked tile.");
            return (Letter: letter, At: at, Row: row.RowNumber);
        }).ToList();
        var first = sites[0];
        var refinery = new RefineryDefinition(RefineryId, $"{name} {first.Letter}", first.At.X, first.At.Y, radius)
        {
            Recipes = OriginalRefinery.FromRecords(veh, items).Select(r => new StationRefineRecipe(Slug(r.Name), r.Name, Key(r.InputItemId.Value), Key(r.OutputItemId.Value), r.Time.Value)
            {
                OutputQuantity = r.OutputQuantity.Value,
                InputQuantity = r.InputQuantity.Value,
                Cost = r.Cost.Value,
            }).ToList(),
        };
        var more = sites.Skip(1).Select(s => new ServiceSite($"{RefineryId}_{s.Letter.ToLowerInvariant()}", $"{name} {s.Letter}", SiteServices.Refine, s.At.X, s.At.Y, radius)
            { LioRow = s.Row }).ToList();
        return (refinery, more);
    }

    public static StationDefinition Build(OriginalItemCatalog items, IReadOnlyList<OriginalTradeRecipe> recipes, string stationName,
        RefineryDefinition? refinery = null, IReadOnlyList<OriginalRepairService>? repairDock = null, IReadOnlyList<StationShip>? ships = null,
        IReadOnlyList<ServiceSite>? outposts = null, IReadOnlyList<StationWeapon>? weapons = null,
        IReadOnlyList<StationMunition>? mines = null, IReadOnlyList<StationStructure>? structures = null,
        IReadOnlyDictionary<int, int>? heldCategoryLimits = null, OriginalHullCatalog? hulls = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(recipes);
        var goods = items.Resources.Select(i =>
        {
            var cat = i.Record.Int(20).Value;
            var cap = heldCategoryLimits is not null && (cat is 15 or 16 or 17 or 20) && heldCategoryLimits.TryGetValue(cat, out var v) ? v : (int?)null;
            return new StationGood(Key(i.Id), i.Name, i.Mass.Value,
                i.Buy.Value > 0 ? i.Buy.Value : null, i.Sell.Value > 0 ? i.Sell.Value : null)
            {
                Droppable = i.Droppable,
                MaxAllowed = i.MaxAllowed.Value,
                RawBuy = i.Buy.Value,
                RawSell = i.Sell.Value,
                HeldCategory = cap is null ? 0 : cat,
                ExtendedLimit = cap,
            };
        }).ToList();
        var repairs = Repairs(repairDock ?? [])
            // Steve (Nov 4 2026): the Full Repair costs 500 credits and fills the hull. NEW: the original dock does not sell it.
            .Concat(OriginalEffectAmountRow.All(items).Where(r => r.Item.Name == FullRepairName).Select(r => new StationRepair(Key(r.Item.Id), r.Item.Name,
                FullRepairPrice, r.Amount.Value, $"ITM id {r.Item.Id} f[33]={r.Amount.Value}; NEW: not a VEH id 407 product, price {FullRepairPrice} set by Steve")
            {
                RestoresFullHull = true,
            }))
            .ToList();
        var upgrades = OriginalUpgrade.All(items).Select(u => Upgrade(u.Item, u.Family, hulls))
            .Concat(OriginalArmor.All(items).Select(a => Upgrade(a.Item, OriginalArmor.ArmorCategory)))
            .ToList();
        mines ??= [];
        return new StationDefinition
        {
            StationId = StationId,
            Name = stationName,
            EvidenceClassification = "ORIGINAL+NEW",
            Source = $"Derived by OriginalStationBuilder from pinned {PinnedAssets.Itm.RelativePath} and {PinnedAssets.Veh.RelativePath} (VEH id {OriginalTradingPost.VehicleId}; refinery VEH id {OriginalRefinery.VehicleId} at {OriginalSafeZones.LioRogue.RelativePath} actor {RefineryActor}); regenerate, never hand-edit.",
            NewValues = [.. NewValueNotes, .. mines.Select(OriginalMineBuilder.StationNote), .. structures is null ? [] : OriginalStructureBuilder.NewValueNotes],
            X = StationX,
            Y = StationY,
            DockRadius = DockRadius,
            StartingWallet = StartingWallet,
            Goods = goods,
            Trades = Trades(recipes),
            Repairs = repairs,
            Upgrades = upgrades,
            Weapons = weapons ?? [],
            Ammunition = weapons is null ? [] : OriginalWeaponBuilder.StoreAmmunition(items),
            Munitions = mines,
            Structures = structures ?? [],
            Tools = structures is null ? [] : OriginalStructureBuilder.Tools(items),
            WarpAbilities = WarpAbilities(items),
            Collectibles =
            [
                // 100 pixels straight ahead of the Cold Harbor spawn (1888, 1728), inside the bay and the dock radius.
                new CollectibleSpawn("pile_wreckage_launch", Key(2008), 9, StationX - 48, StationY - 68, 14),
                new CollectibleSpawn("pile_alloy_west", Key(2020), 12, StationX - 170, StationY + 140, 14),
                new CollectibleSpawn("pile_tellerium_south", Key(2004), 6, StationX + 90, StationY + 200, 14),
            ],
            Refinery = refinery,
            Ships = ships,
            Outposts = outposts ?? [],
        };
    }

    private static List<StationTrade> Trades(IReadOnlyList<OriginalTradeRecipe> recipes) => recipes.Select(r => new StationTrade(
        Slug(r.Name), r.Name, Key(r.InputItemId.Value), Key(r.CreditItemId.Value), r.CreditItem.Name, r.Cash.Value, r.Time.Value)
    {
        OutputQuantity = r.OutputQuantity.Value,
        InputQuantity = r.InputQuantity.Value,
        Cost = r.Cost.Value,
    }).ToList();

    private static List<StationRepair> Repairs(IReadOnlyList<OriginalRepairService> services) => services.Select(r => new StationRepair(
        Key(r.ProductId.Value), r.Name, r.Cost.Value, r.HullPoints,
        r.RemovesItemIds.Count > 0
            ? $"VEH id {OriginalRepairDock.VehicleId} f[{r.FirstFieldIndex}] product {r.ProductId.Value} (ITM type 15 UpgradeItem '{r.Product.Name}', removes {string.Join("/", r.RemovesItemIds)} for {r.ReplacementItemId}), Cost {r.Cost.Value}, Time {r.Time.Value}"
            : $"VEH id {OriginalRepairDock.VehicleId} f[{r.FirstFieldIndex}] product {r.ProductId.Value} (ITM type 1 MultiItem '{r.Product.Name}' f[33] Health {r.HullPoints}), Cost {r.Cost.Value}, Time {r.Time.Value}")
    {
        Time = r.Time.Value,
        RemovesUpgrades = r.RemovesItemIds.Count > 0 ? r.RemovesItemIds.Select(Key).ToList() : null,
    }).ToList();

    private static string? AbilityKindOf(int id) => id switch
    {
        OriginalWarpItem.HyperCoreId => WarpAbility.CoreKind,
        25 => WarpAbility.JumpKind,
        31 => WarpAbility.RecallKind,
        29 => WarpAbility.BeaconKind,
        30 => WarpAbility.ControlledKind,
        33 => WarpAbility.GateKind,
        _ => null,
    };

    /// <summary>All five HyperDrive Systems abilities from their ITM rows (RT-F054); the HyperCore is their requirement, not an ability.
    /// Beacon, Controlled and Gate carry warp group f[94] = 0, so <see cref="HyperDrive"/> refuses them for lack of a destination.</summary>
    private static List<WarpAbility> WarpAbilities(OriginalItemCatalog items) => OriginalWarpItems.Resolve(items)
        .Where(w => w.IsAbility && AbilityKindOf(w.Item.Id) is WarpAbility.JumpKind or WarpAbility.RecallKind or WarpAbility.BeaconKind
            or WarpAbility.ControlledKind or WarpAbility.GateKind)
        .Select(w => new WarpAbility(Key(w.Item.Id), AbilityKindOf(w.Item.Id)!, w.Item.Name, (int)w.WarpMode, w.WarpGroup,
            Key(w.RequiredItem), w.RequiredItemAmount, w.EnergyCostTerrain, w.FireDelay, w.EntryFireDelay)).ToList();

    private static StationUpgrade Upgrade(OriginalItem item, string family, OriginalHullCatalog? hulls = null)
    {
        var modifiers = item.RecordType == OriginalArmor.RecordType
            ? item.Record.Ints(OriginalArmor.ModifierA, 3).Select(m => m.Value).ToArray()
            : [];
        var (effect, basis) = EffectOf(item, family, modifiers);
        return new StationUpgrade(Key(item.Id), item.Name, item.Buy.Value)
        {
            Family = family,
            HeldCategory = item.Record.Int(20).Value,
            RawModifiers = modifiers,
            Sell = item.Sell.Value >= 0 ? item.Sell.Value : null,
            Droppable = item.Droppable,
            MaxAllowed = item.MaxAllowed.Value,
            Effect = effect,
            EffectBasis = basis,
            // RECONSTRUCTED/NEW hull gating for OriginalUpgrade.All rows only (RT-F161–RT-F163): f[5] evaluated against the
            // hull catalog exactly as OriginalWeaponBuilder.HullsFor does for weapons. The armour path passes no catalog,
            // and a null catalog (synthetic callers) leaves Hulls empty = unrestricted.
            Hulls = hulls is null ? [] : OriginalWeaponBuilder.HullsFor(item, hulls),
        };
    }

    private static (UpgradeEffect, string) EffectOf(OriginalItem item, string family, int[] raw)
    {
        if (family == "HyperDrive Systems" && AbilityKindOf(item.Id) is { } kind)
            return (UpgradeEffect.None with { WarpAbility = kind },
                "NEW: grants a key action, no ship statistic (RT-F054); owned once, outside the held-category slot");
        if (family == "HyperDrive Systems") return (UpgradeEffect.None, "None yet: hyperdrive abilities are not implemented");
        if (!OriginalUtilityItem.TryOf(item, out var u)) return (UpgradeEffect.None, "None: not a type 13 utility item");
        var effect = new UpgradeEffect
        {
            MaximumSpeed = u!.VehicleTopSpeed.Value / PerMille,
            HyperMaximumSpeed = u.VehicleHyperTopSpeed.Value / PerMille,
            ForwardThrust = u.VehicleThrust.Value / PerMille,
            RotationSpeed = u.VehicleRotate.Value / PerMille,
            ExtraEnergy = u.ExtraCapacity.Value,
            ExtraEnergyPerSecond = OriginalEnergyScale.PerSecond(u.RechargeRate.Value),
        };
        var basis = $"ORIGINAL fields (emulator UtilityItem): f[42] Vehicle Top Speed {u.VehicleTopSpeed.Value}, f[43] Vehicle Hyper Top Speed {u.VehicleHyperTopSpeed.Value}, "
            + $"f[44] Vehicle Thrust {u.VehicleThrust.Value}, f[45] Vehicle Rotate {u.VehicleRotate.Value}, f[33] Extra Capacity {u.ExtraCapacity.Value}, f[34] Recharge Rate {u.RechargeRate.Value}; "
            + "NEW units: f[42..45] per mille of the hull's value, f[33] added energy, f[34] tenths of energy per second";
        if (family == OriginalArmor.ArmorCategory && OriginalArmor.TryOf(item, out var armor))
            return (effect with { Armor = ArmorOf(armor!) }, basis + "; ORIGINAL: protection from ITM f[52..57] (Kinetic, Explosive, Electronic = Energy Ignore/Percent pairs), "
                + "Ignore / 1000 hull points, NEW: Percent read as per mille");
        return (effect, basis);
    }

    /// <summary>The protection an original armour gives (RT-F041).</summary>
    public static ShipArmor ArmorOf(OriginalArmor armor)
    {
        ArgumentNullException.ThrowIfNull(armor);
        static ArmorProtection P(OriginalArmorPair p) => new() { Ignore = p.IgnoreHullPoints, Reduction = p.ReductionFraction };
        return new ShipArmor { Kinetic = P(armor.Kinetic), Explosive = P(armor.Explosive), Energy = P(armor.Electronic) };
    }

    private static string StationName(IReadOnlyList<RawRecord> veh)
    {
        var row = veh.Single(v => v.FieldCount > 3 && v.Value(2) == OriginalTradingPost.VehicleId.ToString(CultureInfo.InvariantCulture));
        var name = row.Value(3);
        return string.IsNullOrWhiteSpace(name) ? "Trading Outpost" : name;
    }

    private static string Key(int id) => id.ToString(CultureInfo.InvariantCulture);

    internal static string Slug(string name) => string.Concat(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_'));
}
