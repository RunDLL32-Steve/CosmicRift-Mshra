using System.Globalization;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.Trading;

/// <summary>
/// Derives the structures pilots build (RT-F055, RT-F056) from the pinned originals: the ITM type 7 kits, the VEH computers they make
/// through f[93], the computers' cannons and their ComputerProduct blocks. The use and limit rules are the emulator's
/// (<c>ScriptArena.handlePlayerMakeVehicle</c> and <c>ArenaComputer.produceRequest</c> at bb97579), so they are RECONSTRUCTED.
/// </summary>
public static class OriginalStructureBuilder
{
    /// <summary>
    /// The kits built so far, in ITM order: the Rogue Trader Outpost, the four structures it makes kits for, and the Missile
    /// and Defense Manufactories. The Munitions Manufactory (84) is left out because its f[5] skill logic excludes all twelve hulls: the original switched it off.
    /// </summary>
    public static readonly IReadOnlyList<int> KitIds = [OriginalRogueTraderOutpost.TradingPostItemId, 46, 47, 48, 49, 83, 85];

    private const int AmmoUsedField = 32, AmmoCapacityField = 33, UseDelayField = 54;
    /// <summary>The first child projectile of a type 8 (MultiUse) weapon.</summary>
    private const int FirstChildField = OriginalWeaponChain.MultiItemFirstEntryField;

    public static readonly IReadOnlyList<string> NewValueNotes =
    [
        "Structure kits (RT-F055, RT-F056): using a kit (NWS 108 names the Home key) places the structure where the ship is, complete, for the pilot's team, and uses the kit up. Limits are the VEH fields the emulator's handlePlayerMakeVehicle checks: f[222] per pilot, f[223]/f[224] per team, f[226]/f[227] within f[218] DensityRadius. The Rogue Trader Outpost buys at the store for its raw f[8] and back for its raw f[15]; the other kits are made at it. NEW: a hold carries one of each kit (the magnitude of f[13] maxAllowed -1, as for mines); kits stay with the pilot when the ship is destroyed; f[68] prefireDelay is not applied.",
        "NWS 224 says nothing can be built without a Nanobot Control System, but the pinned kits name it (f[34]/f[35] = 2023/1) only for the three manufactories, so the other structures need none. NEW: it is sold at every home store, one per hold, and stays with the pilot when the ship is destroyed.",
        "Micro Refinery (VEH 412): the refineries' recipes, unchanged. Micro Repair Dock (VEH 408): the Repair Docks' services at its own Costs, half of theirs; Steve's Full Repair is not sold there.",
        "Defense Manufactory (VEH 427): the products' own Time, 150 x 10 ms, and no credits. Missile Manufactory (VEH 425): only the products a launcher sold here fires (Moltor Crystals and Tachyon Rockets, one from one Refined Tellerium). Left out: the Munitions Manufactory, whose kit no hull can use (f[5] excludes all twelve hull skills). f[+13] Confirm 1 (ask before producing) is not shown.",
        "The Rogue Trader Outpost's cannon (ITM 3002 BaseStationCannon, a MultiUse of two PirateStationCannon shots side by side) fires one of its two shots: what the child offsets do is undecoded.",
    ];

    public static IReadOnlyList<StationStructure> Build(string assetsRoot, OriginalItemCatalog items, IReadOnlyList<StationTrade> postTrades,
        IReadOnlyList<StationRefineRecipe> recipes, IReadOnlyList<StationRepair> repairs, float dockRadius)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(postTrades);
        ArgumentNullException.ThrowIfNull(recipes);
        ArgumentNullException.ThrowIfNull(repairs);
        var hulls = OriginalHullCatalog.Load(assetsRoot);
        var reference = items.ById(OriginalDefenseSatelliteBuilder.ReferenceCannonId);
        var links = OriginalType7Links.Resolve(items, OriginalVehicleCatalog.Load(assetsRoot));
        var fired = OriginalWeaponBuilder.StoreAmmunition(items).Select(a => a.Id).ToHashSet(StringComparer.Ordinal);
        return KitIds.Select(id =>
        {
            var link = links.Single(l => l.Item.Id == id);
            return Structure(link.Item, new OriginalComputerRecord(link.Vehicle), items, reference, hulls, postTrades, recipes, repairs, dockRadius, fired);
        }).ToList();
    }

    private static StationStructure Structure(OriginalItem kit, OriginalComputerRecord record, OriginalItemCatalog items, OriginalItem reference,
        OriginalHullCatalog hulls, IReadOnlyList<StationTrade> postTrades, IReadOnlyList<StationRefineRecipe> recipes, IReadOnlyList<StationRepair> dockRepairs, float dockRadius,
        IReadOnlySet<string> firedAmmunition)
    {
        var r = kit.Record;
        if (r.Int(WeaponChainFields.AmmoItem).Value != kit.Id || r.Int(AmmoUsedField).Value != 1)
            throw new OriginalDataException($"{kit.Name} (ITM row {kit.RowNumber}) does not use up one of itself.");
        var needed = r.Int(ItmType7Fields.Raw34).Value;
        if (needed != 0 && (needed != OriginalRogueTraderOutpost.NanobotControlItemId || r.Int(ItmType7Fields.Raw35).Value != 1))
            throw new OriginalDataException($"{kit.Name} (ITM row {kit.RowNumber}) needs item {needed} x{r.Int(ItmType7Fields.Raw35).Value}; the builder reads one Nanobot Control System.");
        var able = OriginalWeaponBuilder.HullsFor(kit, hulls);
        if (able.Count == 0) throw new OriginalDataException($"{kit.Name} (ITM row {kit.RowNumber}) can be used by no hull.");
        var maxAllowed = r.Int(OriginalMineBuilder.MaxAllowedField).Value;
        if (maxAllowed >= 0) throw new OriginalDataException($"{kit.Name} (ITM row {kit.RowNumber}) has no carry limit in f[{OriginalMineBuilder.MaxAllowedField}].");
        if (record.RemoveGlobalTimer.Value != 0)
            throw new OriginalDataException($"VEH {record.Id} removes itself after {record.RemoveGlobalTimer.Value} s; the builder reads a permanent structure.");
        if (record.ChainedTurretRequiredForBuilding.Value != 0 || record.ChainedTurretRequiredForOperation.Value != 0)
            throw new OriginalDataException($"VEH {record.Id} needs a chained turret; the builder reads none.");

        var trades = new List<StationTrade>();
        var products = new List<StationProduct>();
        var repairs = new List<StationRepair>();
        var refines = 0;
        foreach (var block in record.Products.Where(p => !p.IsEmpty))
        {
            int F(int offset) => record.Int(block.FirstFieldIndex + offset).Value;
            if (F(VehComputerFields.ProductTeam) != 0 || F(VehComputerFields.ProductTeamItemNeededId) != 0 || block.SkillLogic.Value.Length > 0)
                throw new OriginalDataException($"VEH {record.Id} '{block.Title.Value}' uses team items or skills; the builder reads none.");
            var input = Key(F(VehComputerFields.ProductPlayerItemNeededId));
            var output = Key(F(VehComputerFields.ProductToCreate));
            var name = block.Title.Value.Trim('"');
            // Ammunition for a weapon the stores do not sell yet.
            if (items.Items.Any(i => Key(i.Id) == output && i.Category.StartsWith("Ammo", StringComparison.Ordinal)) && !firedAmmunition.Contains(output)) continue;
            if (dockRepairs.SingleOrDefault(r => r.Id == output) is { } service)
            {
                // A Repair Dock's service at this structure's own cost.
                if (F(VehComputerFields.ProductTime) != service.Time || name != service.Name)
                    throw new OriginalDataException($"VEH {record.Id} '{name}' differs from the Repair Docks' '{service.Name}'.");
                var cost = F(VehComputerFields.ProductCost);
                repairs.Add(service with { Price = cost, Source = $"VEH id {record.Id} f[{block.FirstFieldIndex}] product {output}, Cost {cost}, Time {service.Time}; the service of the Repair Docks" });
            }
            else if (recipes.SingleOrDefault(r => r.InputItemId == input && r.OutputItemId == output) is { } recipe)
            {
                if (F(VehComputerFields.ProductTime) != recipe.Time || F(VehComputerFields.ProductQuantity) != recipe.OutputQuantity
                    || F(VehComputerFields.ProductPlayerItemNeededQuantity) != recipe.InputQuantity || F(VehComputerFields.ProductCost) != 0)
                    throw new OriginalDataException($"VEH {record.Id} '{name}' differs from the refineries' '{recipe.Name}'.");
                refines++;
            }
            else if (F(VehComputerFields.ProductPlayerItemNeededQuantity) == -1 && !firedAmmunition.Contains(output))
            {
                // The same recipe as a Trading Post's, with this structure's own time.
                var post = postTrades.SingleOrDefault(t => t.InputItemId == input && t.CreditItemId == output)
                    ?? throw new OriginalDataException($"VEH {record.Id} '{name}' is not a Trading Post recipe.");
                if (F(VehComputerFields.ProductQuantity) != post.OutputQuantity || F(VehComputerFields.ProductCost) != post.Cost)
                    throw new OriginalDataException($"VEH {record.Id} '{name}' differs from the Trading Posts' '{post.Name}'.");
                trades.Add(post with { Time = F(VehComputerFields.ProductTime) });
            }
            else if (KitIds.Contains(int.Parse(output, CultureInfo.InvariantCulture)) || firedAmmunition.Contains(output))
                // NEW: the BioStorm Missile's -1 (all the ore held, at the same "1:1" as the rest) is made one at a time like the others.
                products.Add(new StationProduct(OriginalStationBuilder.Slug(name), name, input, Math.Max(1, F(VehComputerFields.ProductPlayerItemNeededQuantity)),
                    F(VehComputerFields.ProductCost), output, F(VehComputerFields.ProductQuantity), F(VehComputerFields.ProductTime)));
        }

        if (refines != 0 && refines != recipes.Count || repairs.Count != 0 && repairs.Count != dockRepairs.Count
            || new[] { trades.Count, refines, repairs.Count }.Count(n => n > 0) > 1)
            throw new OriginalDataException($"VEH {record.Id} mixes services or offers only a part of one.");
        var offers = trades.Count > 0 ? SiteServices.Trade : refines > 0 ? SiteServices.Refine : repairs.Count > 0 ? SiteServices.Repair
            : products.Count > 0 ? SiteServices.Build : null;
        return new StationStructure(Key(kit.Id), kit.Name, kit.Mass.Value, kit.Buy.Value, Math.Max(0, kit.Sell.Value), -maxAllowed,
            new PlayerStructureDefinition(Key(kit.Id), Definition(Kind(record, items, reference, hulls)))
            {
                RequiredItemId = needed == 0 ? null : Key(needed),
                Hulls = able.Count(h => h != OriginalShipBuilder.LegacyStarterHullId) == hulls.Hulls.Count ? [] : able,
                UseDelaySeconds = r.Int(UseDelayField).Value * 10 / 1000f,
                NearbyRadius = record.DensityRadius.Value,
                MaxOfKindPerPilot = record.MaxTypeByPlayerRegardlessOfTeam.Value,
                MaxOfKindPerTeam = record.FrequencyMaxType.Value,
                MaxPerTeam = record.FrequencyMaxActive.Value,
                MaxOfKindNearby = record.FrequencyDensityMaxType.Value,
                MaxNearby = record.FrequencyDensityMaxActive.Value,
            })
        {
            Service = offers,
            DockRadius = offers is null ? 0 : dockRadius,
            Trades = trades,
            Repairs = repairs,
            Products = products,
            Source = $"ITM/Rogue_mp.itm row {kit.RowNumber} (id {kit.Id}) f[93]={record.Id}; VEH/Rogue.veh row {record.RowNumber} (id {record.Id})",
        };
    }

    /// <summary>The Nanobot Control System, which the manufactories need in the hold.</summary>
    public static IReadOnlyList<StationTool> Tools(OriginalItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var item = items.ById(OriginalRogueTraderOutpost.NanobotControlItemId);
        var maxAllowed = item.Record.Int(OriginalMineBuilder.MaxAllowedField).Value;
        if (maxAllowed >= 0) throw new OriginalDataException($"{item.Name} (ITM row {item.RowNumber}) has no carry limit in f[{OriginalMineBuilder.MaxAllowedField}].");
        return [new StationTool(Key(item.Id), item.Name, item.Mass.Value, item.Buy.Value, Math.Max(0, item.Sell.Value), -maxAllowed) { Source = $"ITM/Rogue_mp.itm row {item.RowNumber} (id {item.Id})" }];
    }

    private static DerivedDefenseSatellite Kind(OriginalComputerRecord record, OriginalItemCatalog items, OriginalItem reference, OriginalHullCatalog hulls)
    {
        var weaponId = record.InventoryItems[0].Value;
        if (weaponId == 0) return OriginalDefenseSatelliteBuilder.DeriveUnarmed(record);
        var weapon = items.ById(weaponId);
        var shot = weapon;
        var reload = weapon.Record.Int(OriginalDefenseSatellites.ReloadDelayNormalField);
        if (weapon.RecordType == OriginalWeaponChain.MultiItemType)
        {
            shot = items.ById(weapon.Record.Int(FirstChildField).Value);
            var child = OriginalProjectile.Of(shot);
            // The turret's timing is the MultiUse item's own; the pinned one repeats its child's, so the child can be read alone.
            if (weapon.Record.Int(UseDelayField).Value != child.FireDelay.Value || weapon.Record.Int(AmmoCapacityField).Value != child.AmmoCapacity.Value)
                throw new OriginalDataException($"ITM {weapon.Id} '{weapon.Name}' has another fire delay or clip than its child {shot.Id}.");
        }
        return OriginalDefenseSatelliteBuilder.DeriveKind(record, shot, OriginalProjectile.Of(shot), reload, reference, hulls);
    }

    private static DefenseSatelliteDefinition Definition(DerivedDefenseSatellite d) => new(d.VehicleId, d.Name, d.MaximumHull, d.Radius, d.TrackingRadius,
        d.FireRadius, d.FireIntervalTicks, d.ClipSize, d.ReloadTicks, d.RepairIntervalTicks, d.RepairAmount, d.HullToOperate, d.ObeyLos, d.Cannon, d.RelativeId ?? 0,
        d.DropItemId, d.DropItemQuantity);

    private static string Key(int id) => id.ToString(CultureInfo.InvariantCulture);
}
