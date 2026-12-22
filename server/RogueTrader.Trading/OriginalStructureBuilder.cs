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
    /// <summary>The kits built so far, in ITM order: the Rogue Trader Outpost, the GunSat and the BeamSat.</summary>
    public static readonly IReadOnlyList<int> KitIds = [OriginalRogueTraderOutpost.TradingPostItemId, 47, 48];

    private const int AmmoUsedField = 32, AmmoCapacityField = 33, UseDelayField = 54;
    /// <summary>The first child projectile of a type 8 (MultiUse) weapon.</summary>
    private const int FirstChildField = OriginalWeaponChain.MultiItemFirstEntryField;

    public static readonly IReadOnlyList<string> NewValueNotes =
    [
        "Structure kits (RT-F055, RT-F056): using a kit (NWS 108 names the Home key) places the structure where the ship is, complete, for the pilot's team, and uses the kit up. Limits are the VEH fields the emulator's handlePlayerMakeVehicle checks: f[222] per pilot, f[223]/f[224] per team, f[226]/f[227] within f[218] DensityRadius. The Rogue Trader Outpost buys at the store for its raw f[8] and back for its raw f[15]; the other kits are made at it. NEW: a hold carries one of each kit (the magnitude of f[13] maxAllowed -1, as for mines); kits stay with the pilot when the ship is destroyed; f[68] prefireDelay is not applied.",
        "NWS 224 says nothing can be built without a Nanobot Control System, but the pinned kits name it (f[34]/f[35] = 2023/1) only for the three manufactories, so the outpost and the satellites need none.",
        "The Rogue Trader Outpost's cannon (ITM 3002 BaseStationCannon, a MultiUse of two PirateStationCannon shots side by side) fires one of its two shots: what the child offsets do is undecoded.",
    ];

    public static IReadOnlyList<StationStructure> Build(string assetsRoot, OriginalItemCatalog items, IReadOnlyList<StationTrade> postTrades, float dockRadius)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(postTrades);
        var hulls = OriginalHullCatalog.Load(assetsRoot);
        var reference = items.ById(OriginalDefenseSatelliteBuilder.ReferenceCannonId);
        var links = OriginalType7Links.Resolve(items, OriginalVehicleCatalog.Load(assetsRoot));
        return KitIds.Select(id =>
        {
            var link = links.Single(l => l.Item.Id == id);
            return Structure(link.Item, new OriginalComputerRecord(link.Vehicle), items, reference, hulls, postTrades, dockRadius);
        }).ToList();
    }

    private static StationStructure Structure(OriginalItem kit, OriginalComputerRecord record, OriginalItemCatalog items, OriginalItem reference,
        OriginalHullCatalog hulls, IReadOnlyList<StationTrade> postTrades, float dockRadius)
    {
        var r = kit.Record;
        if (r.Int(WeaponChainFields.AmmoItem).Value != kit.Id || r.Int(AmmoUsedField).Value != 1)
            throw new OriginalDataException($"{kit.Name} (ITM row {kit.RowNumber}) does not use up one of itself.");
        if (r.Int(ItmType7Fields.Raw34).Value != 0)
            throw new OriginalDataException($"{kit.Name} (ITM row {kit.RowNumber}) needs item {r.Int(ItmType7Fields.Raw34).Value}, which this builder does not support yet.");
        var maxAllowed = r.Int(OriginalMineBuilder.MaxAllowedField).Value;
        if (maxAllowed >= 0) throw new OriginalDataException($"{kit.Name} (ITM row {kit.RowNumber}) has no carry limit in f[{OriginalMineBuilder.MaxAllowedField}].");
        if (record.RemoveGlobalTimer.Value != 0)
            throw new OriginalDataException($"VEH {record.Id} removes itself after {record.RemoveGlobalTimer.Value} s; the builder reads a permanent structure.");
        if (record.ChainedTurretRequiredForBuilding.Value != 0 || record.ChainedTurretRequiredForOperation.Value != 0)
            throw new OriginalDataException($"VEH {record.Id} needs a chained turret; the builder reads none.");

        var trades = new List<StationTrade>();
        var products = new List<StationProduct>();
        foreach (var block in record.Products.Where(p => !p.IsEmpty))
        {
            int F(int offset) => record.Int(block.FirstFieldIndex + offset).Value;
            if (F(VehComputerFields.ProductTeam) != 0 || F(VehComputerFields.ProductTeamItemNeededId) != 0 || block.SkillLogic.Value.Length > 0)
                throw new OriginalDataException($"VEH {record.Id} '{block.Title.Value}' uses team items or skills; the builder reads none.");
            var input = Key(F(VehComputerFields.ProductPlayerItemNeededId));
            var output = Key(F(VehComputerFields.ProductToCreate));
            var name = block.Title.Value.Trim('"');
            if (F(VehComputerFields.ProductPlayerItemNeededQuantity) == -1)
            {
                // The same recipe as a Trading Post's, with this structure's own time.
                var post = postTrades.SingleOrDefault(t => t.InputItemId == input && t.CreditItemId == output)
                    ?? throw new OriginalDataException($"VEH {record.Id} '{name}' is not a Trading Post recipe.");
                if (F(VehComputerFields.ProductQuantity) != post.OutputQuantity || F(VehComputerFields.ProductCost) != post.Cost)
                    throw new OriginalDataException($"VEH {record.Id} '{name}' differs from the Trading Posts' '{post.Name}'.");
                trades.Add(post with { Time = F(VehComputerFields.ProductTime) });
            }
            else if (KitIds.Contains(int.Parse(output, CultureInfo.InvariantCulture)))
                products.Add(new StationProduct(OriginalStationBuilder.Slug(name), name, input, F(VehComputerFields.ProductPlayerItemNeededQuantity),
                    F(VehComputerFields.ProductCost), output, F(VehComputerFields.ProductQuantity), F(VehComputerFields.ProductTime)));
        }

        return new StationStructure(Key(kit.Id), kit.Name, kit.Mass.Value, kit.Buy.Value, Math.Max(0, kit.Sell.Value), -maxAllowed,
            new PlayerStructureDefinition(Key(kit.Id), Definition(Kind(record, items, reference, hulls)))
            {
                UseDelaySeconds = r.Int(UseDelayField).Value * 10 / 1000f,
                NearbyRadius = record.DensityRadius.Value,
                MaxOfKindPerPilot = record.MaxTypeByPlayerRegardlessOfTeam.Value,
                MaxOfKindPerTeam = record.FrequencyMaxType.Value,
                MaxPerTeam = record.FrequencyMaxActive.Value,
                MaxOfKindNearby = record.FrequencyDensityMaxType.Value,
                MaxNearby = record.FrequencyDensityMaxActive.Value,
            })
        {
            Service = trades.Count > 0 ? SiteServices.Trade : null,
            DockRadius = trades.Count > 0 ? dockRadius : 0,
            Trades = trades,
            Products = products,
            Source = $"ITM/Rogue_mp.itm row {kit.RowNumber} (id {kit.Id}) f[93]={record.Id}; VEH/Rogue.veh row {record.RowNumber} (id {record.Id})",
        };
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
        d.FireRadius, d.FireIntervalTicks, d.ClipSize, d.ReloadTicks, d.RepairIntervalTicks, d.RepairAmount, d.HullToOperate, d.ObeyLos, d.Cannon, d.RelativeId ?? 0);

    private static string Key(int id) => id.ToString(CultureInfo.InvariantCulture);
}
