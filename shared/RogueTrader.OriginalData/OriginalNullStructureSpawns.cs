namespace RogueTrader.OriginalData;

/// <summary>
/// One Null structure spawner row of LIO/Rogue.lio (RT-F059): a type 5 v23 "hide" record whose f[20] is -401 (Null Death Orb) or -405
/// (Null Kill Station). Every integer field is kept raw by index; <see cref="Announcement"/> is the quoted text of f[23], the warning
/// every pilot receives when a structure is placed (the emulator's hide events can carry a message).
/// </summary>
public sealed record OriginalNullStructureSpawn(int Row, int Id, string Name, int VehicleId, string Announcement, IReadOnlyList<OriginalInt> Raw)
{
    /// <summary>Raw integer field <paramref name="index"/> (f[4..22] and f[24..27]).</summary>
    public int F(int index) => Raw.Single(r => r.FieldIndex == index).Value;
}

/// <summary>
/// Data view of the Null structure spawners (RT-F059): the two LIO rows that place VEH 401 Null Death Orb and VEH 405 Null Kill Station,
/// beside <see cref="OriginalNullNpcs"/> (the VEH rows) and the ITM weapon each lists in InventoryItems0 (1014 DeathOrbCannon and
/// 1037 DeathRay). Nothing is scaled here. Field names are upstream-parser names (InfantryOnline bb97579e), not executable evidence.
/// </summary>
public sealed class OriginalNullStructureSpawns
{
    /// <summary>f[25] AssignFrequency of both Null rows: 9999 is no CFG team (the team rows are 0 to 3).</summary>
    public const int NoTeamFrequency = 9999;
    /// <summary>The quoted warning text of a hide row.</summary>
    public const int AnnouncementField = 23;

    private OriginalNullStructureSpawns(OriginalNullNpcs npcs, IReadOnlyDictionary<int, OriginalItem> weapons,
        IReadOnlyDictionary<int, OriginalProjectile> projectiles, IReadOnlyList<OriginalNullStructureSpawn> spawns)
    {
        Npcs = npcs;
        Weapons = weapons;
        Projectiles = projectiles;
        Spawns = spawns;
    }

    public OriginalNullNpcs Npcs { get; }
    /// <summary>The cannon each structure fires, by VEH id (InventoryItems0).</summary>
    public IReadOnlyDictionary<int, OriginalItem> Weapons { get; }
    /// <summary>Raw projectile view of each weapon, by VEH id.</summary>
    public IReadOnlyDictionary<int, OriginalProjectile> Projectiles { get; }
    /// <summary>The LIO hide rows that place a Null structure, in file order.</summary>
    public IReadOnlyList<OriginalNullStructureSpawn> Spawns { get; }

    public static OriginalNullStructureSpawns Load(string assetsRoot)
    {
        var lio = AssetIntegrity.ReadVerified(assetsRoot, OriginalSafeZones.LioRogue);
        return Resolve(OriginalNullNpcs.Load(assetsRoot), RawRecordReader.Parse(lio, OriginalSafeZones.LioRogue.RelativePath));
    }

    public static OriginalNullStructureSpawns Resolve(OriginalNullNpcs npcs, IReadOnlyList<RawRecord> lio)
    {
        ArgumentNullException.ThrowIfNull(npcs);
        ArgumentNullException.ThrowIfNull(lio);
        var weapons = new Dictionary<int, OriginalItem>();
        var projectiles = new Dictionary<int, OriginalProjectile>();
        foreach (var npc in npcs.Npcs)
        {
            var first = npc.Inventory[0];
            if (first.Item is null)
                throw new OriginalDataException($"VEH {npc.VehicleId} f[{first.FieldIndex}]={first.RawId} resolves to no ITM row.");
            if (npc.Inventory.Skip(1).Any(i => i.RawId != 0))
                throw new OriginalDataException($"VEH {npc.VehicleId} lists more than one weapon; the builder reads InventoryItems0 only.");
            if (!OriginalProjectile.TryOf(first.Item, out var projectile) || projectile is null)
                throw new OriginalDataException($"ITM {first.Item.Id} '{first.Item.Name}' is not a projectile record.");
            weapons[npc.VehicleId] = first.Item;
            projectiles[npc.VehicleId] = projectile;
        }

        var spawns = new List<OriginalNullStructureSpawn>();
        foreach (var r in lio)
        {
            if (r.FieldCount == 0 || r.Value(0) != "5") continue;
            if (r.FieldCount != OriginalMineralSpawns.FieldCount || r.VersionToken != "v23")
                throw new OriginalDataException($"LIO row {r.RowNumber}: type 5 record has {r.FieldCount} fields ({r.VersionToken}), expected {OriginalMineralSpawns.FieldCount} (v23).");
            var actor = r.Int(OriginalDefenseSatellites.ActorField).Value;
            if (actor >= 0 || !OriginalNullNpcs.VehicleIds.Contains(-actor)) continue;
            spawns.Add(new OriginalNullStructureSpawn(r.RowNumber, r.Int(2).Value, r.Value(3).Trim('"'), -actor,
                r.Value(AnnouncementField).Trim('"'), OriginalMineralSpawns.RawFieldIndexes.Select(r.Int).ToArray()));
        }
        return new OriginalNullStructureSpawns(npcs, weapons, projectiles, spawns);
    }
}
