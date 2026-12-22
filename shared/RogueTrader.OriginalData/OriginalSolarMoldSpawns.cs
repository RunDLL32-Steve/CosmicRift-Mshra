namespace RogueTrader.OriginalData;

/// <summary>
/// One Solar Mold spawner row of LIO/Rogue.lio (RT-F062): a type 5 v23 "hide" record whose f[20] is -409 (Solar Mold) or -414 (Mold
/// Spore). Every integer field is kept raw by index; <see cref="Announcement"/> is the quoted text of f[23] (empty on the spore row).
/// </summary>
public sealed record OriginalSolarMoldSpawn(int Row, int Id, string Name, int VehicleId, string Announcement, IReadOnlyList<OriginalInt> Raw)
{
    /// <summary>Raw integer field <paramref name="index"/> (f[4..22] and f[24..27]).</summary>
    public int F(int index) => Raw.Single(r => r.FieldIndex == index).Value;
}

/// <summary>
/// Data view of the Solar Mold spawners (RT-F062, RT-F366, RT-F367): LIO rows 80 and 81, the two VEH records they place, and the ITM
/// weapon the spore lists in InventoryItems0 (1088 MoldSporeBeam; the mold itself lists none). The spore row has no position of its own:
/// f[8] RelativeId 20 names the Solar Mold's VEH f[137] RelativeId, so spores appear around a standing mold. Nothing is scaled here.
/// Field names are upstream-parser names (InfantryOnline bb97579e), not executable evidence.
/// </summary>
public sealed class OriginalSolarMoldSpawns
{
    public const int MoldId = OriginalSolarMold.SolarMoldId, SporeId = OriginalSolarMold.MoldSporeId;

    private OriginalSolarMoldSpawns(OriginalComputerRecord mold, OriginalComputerRecord spore, OriginalItem sporeWeapon, OriginalProjectile sporeProjectile,
        IReadOnlyList<OriginalSolarMoldSpawn> spawns)
    {
        Mold = mold;
        Spore = spore;
        SporeWeapon = sporeWeapon;
        SporeProjectile = sporeProjectile;
        Spawns = spawns;
    }

    public OriginalComputerRecord Mold { get; }
    public OriginalComputerRecord Spore { get; }
    public OriginalItem SporeWeapon { get; }
    public OriginalProjectile SporeProjectile { get; }
    /// <summary>The LIO hide rows that place a mold or a spore, in file order.</summary>
    public IReadOnlyList<OriginalSolarMoldSpawn> Spawns { get; }

    public static OriginalSolarMoldSpawns Load(string assetsRoot)
    {
        var lio = AssetIntegrity.ReadVerified(assetsRoot, OriginalSafeZones.LioRogue);
        return Resolve(OriginalVehicleCatalog.Load(assetsRoot), OriginalItemCatalog.Load(assetsRoot),
            RawRecordReader.Parse(lio, OriginalSafeZones.LioRogue.RelativePath));
    }

    public static OriginalSolarMoldSpawns Resolve(OriginalVehicleCatalog vehicles, OriginalItemCatalog items, IReadOnlyList<RawRecord> lio)
    {
        ArgumentNullException.ThrowIfNull(vehicles);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(lio);
        var mold = new OriginalComputerRecord(vehicles.ById(MoldId));
        var spore = new OriginalComputerRecord(vehicles.ById(SporeId));
        if (mold.InventoryItems.Any(i => i.Value != 0))
            throw new OriginalDataException($"VEH {MoldId} lists an item; the Solar Mold is read as unarmed.");
        if (spore.InventoryItems[0].Value == 0 || spore.InventoryItems.Skip(1).Any(i => i.Value != 0))
            throw new OriginalDataException($"VEH {SporeId} does not list exactly one weapon in InventoryItems0.");
        var weapon = items.ById(spore.InventoryItems[0].Value);
        if (!OriginalProjectile.TryOf(weapon, out var projectile) || projectile is null)
            throw new OriginalDataException($"ITM {weapon.Id} '{weapon.Name}' is not a projectile record.");

        var spawns = new List<OriginalSolarMoldSpawn>();
        foreach (var r in lio)
        {
            if (r.FieldCount == 0 || r.Value(0) != "5") continue;
            if (r.FieldCount != OriginalMineralSpawns.FieldCount || r.VersionToken != "v23")
                throw new OriginalDataException($"LIO row {r.RowNumber}: type 5 record has {r.FieldCount} fields ({r.VersionToken}), expected {OriginalMineralSpawns.FieldCount} (v23).");
            var vehicle = -r.Int(OriginalDefenseSatellites.ActorField).Value;
            if (vehicle is not (MoldId or SporeId)) continue;
            spawns.Add(new OriginalSolarMoldSpawn(r.RowNumber, r.Int(2).Value, r.Value(3).Trim('"'), vehicle,
                r.Value(OriginalNullStructureSpawns.AnnouncementField).Trim('"'), OriginalMineralSpawns.RawFieldIndexes.Select(r.Int).ToArray()));
        }
        return new OriginalSolarMoldSpawns(mold, spore, weapon, projectile, spawns);
    }
}
