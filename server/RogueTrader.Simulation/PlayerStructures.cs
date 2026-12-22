using System.Globalization;
using System.Numerics;

namespace RogueTrader.Simulation;

/// <summary>
/// A structure a pilot builds from a kit in the hold (RT-F055, RT-F056): an ITM type 7 VehicleMaker item and the VEH computer it
/// makes. The limits are the VEH fields the emulator's <c>handlePlayerMakeVehicle</c> checks; -1 means no limit.
/// </summary>
/// <param name="ItemId">The kit: one is used up per structure.</param>
/// <param name="Kind">What stands in space: hull, size, repair and cannon, as for the station satellites.</param>
public sealed record PlayerStructureDefinition(string ItemId, DefenseSatelliteDefinition Kind)
{
    /// <summary>ITM f[34] and f[35]: an item the hold must have to use the kit, which is not used up (the Nanobot Control System); null for none.</summary>
    public string? RequiredItemId { get; init; }
    /// <summary>The hulls that can use the kit (ITM f[5] skill logic); empty means every hull.</summary>
    public IReadOnlyList<string> Hulls { get; init; } = [];
    /// <summary>ITM f[54] fireDelay: the least time between two uses of a kit.</summary>
    public float UseDelaySeconds { get; init; }
    /// <summary>VEH f[218] DensityRadius: how far the "nearby" limits look.</summary>
    public float NearbyRadius { get; init; }
    /// <summary>VEH f[222]: structures of this kind one pilot may own, whatever the team.</summary>
    public int MaxOfKindPerPilot { get; init; } = -1;
    /// <summary>VEH f[223]: structures of this kind a team may have.</summary>
    public int MaxOfKindPerTeam { get; init; } = -1;
    /// <summary>VEH f[224]: structures of any kind a team may have.</summary>
    public int MaxPerTeam { get; init; } = -1;
    /// <summary>VEH f[226]: structures of this kind a team may have within <see cref="NearbyRadius"/>.</summary>
    public int MaxOfKindNearby { get; init; } = -1;
    /// <summary>VEH f[227]: structures of any kind a team may have within <see cref="NearbyRadius"/>.</summary>
    public int MaxNearby { get; init; } = -1;

    public void Validate()
    {
        DefenseSatelliteCatalog.ValidateKind(Kind);
        if (string.IsNullOrWhiteSpace(ItemId) || ItemId.Contains(':'))
            throw new ArgumentException("A player structure needs the item id of its kit.", nameof(ItemId));
        if (!float.IsFinite(UseDelaySeconds) || UseDelaySeconds < 0 || !float.IsFinite(NearbyRadius) || NearbyRadius < 0
            || new[] { MaxOfKindPerPilot, MaxOfKindPerTeam, MaxPerTeam, MaxOfKindNearby, MaxNearby }.Any(limit => limit < -1))
            throw new ArgumentException($"Player structure '{ItemId}' needs a delay, a radius and limits of -1 or more.", nameof(ItemId));
    }
}

/// <summary>Why a kit was not used; nothing changes on a refusal.</summary>
public enum StructureRefusal
{
    None,
    /// <summary>The hold has no such kit, or the item is not a kit.</summary>
    NoKit,
    /// <summary>The ship is destroyed or the pilot is a spectator.</summary>
    OutOfGame,
    /// <summary>A structure belongs to its builder's team, and the pilot has none.</summary>
    NoTeam,
    /// <summary>The ship cannot use this kit.</summary>
    WrongHull,
    /// <summary>The hold lacks the item the kit needs.</summary>
    NeedsItem,
    /// <summary>The last kit was used less than its delay ago.</summary>
    TooSoon,
    PilotKindLimit,
    TeamLimit,
    TeamKindLimit,
    NearbyLimit,
    NearbyKindLimit,
}

/// <summary>The outcome of using a kit: the structure that now stands, or why there is none.</summary>
public sealed record StructurePlacement(StructureRefusal Refusal, DefenseSatelliteState? Placed)
{
    public bool Succeeded => Refusal == StructureRefusal.None;
}

public sealed partial class WorldSimulation
{
    /// <summary>Pile id of the record a used kit leaves in <see cref="Pickups"/>: <c>build:&lt;structure id&gt;</c>.</summary>
    public const string StructureUsePilePrefix = "build:";

    /// <summary>Spawner id of a built structure: this prefix and its kit, so its id is <c>defense-sat:built-&lt;kit&gt;:&lt;n&gt;</c>.</summary>
    public const string BuiltSpawnPrefix = "built-";

    private readonly IReadOnlyList<PlayerStructureDefinition> _structures;
    private long _structuresBuilt;
    private long _nextStructureTick;

    /// <summary>The structures pilots have built that still stand, oldest first.</summary>
    public IEnumerable<DefenseSatelliteState> BuiltStructures => _satellites.Where(s => s.IsBuilt);

    private static PlayerStructureDefinition[] ValidateStructures(IReadOnlyList<PlayerStructureDefinition>? structures, CargoCatalog cargo)
    {
        var kinds = (structures ?? []).ToArray();
        foreach (var structure in kinds)
        {
            structure.Validate();
            if (structure.RequiredItemId is { } required && !cargo.IsKnown(required))
                throw new ArgumentException($"Player structure '{structure.Kind.Name}' needs unknown cargo item '{required}'.", nameof(structures));
            if (!cargo.IsKnown(structure.ItemId))
                throw new ArgumentException($"Player structure '{structure.Kind.Name}' is built from unknown cargo item '{structure.ItemId}'.", nameof(structures));
        }
        if (kinds.DistinctBy(s => s.ItemId).Count() != kinds.Length)
            throw new ArgumentException("Two player structures are built from the same kit.", nameof(structures));
        return kinds;
    }

    /// <summary>
    /// Uses a kit from the hold: the structure stands where the ship is, belongs to the pilot's team and is complete at once with a
    /// full hull (the emulator's <c>handlePlayerMakeVehicle</c>, whose checks run in this order). The kit leaves the hold and is
    /// recorded as a pickup of -1, so the profile is charged through the same saved queue as a laid mine.
    /// </summary>
    public StructurePlacement BuildStructure(string itemId)
    {
        static StructurePlacement Refused(StructureRefusal why) => new(why, null);
        if (_structures.FirstOrDefault(s => s.ItemId == itemId) is not { } structure || Cargo.Quantity(itemId) < 1) return Refused(StructureRefusal.NoKit);
        if (PlayerOutOfGame) return Refused(StructureRefusal.OutOfGame);
        if (PlayerTeam is not { } team) return Refused(StructureRefusal.NoTeam);
        if (structure.Hulls.Count > 0 && !structure.Hulls.Contains(Player.Definition.Id)) return Refused(StructureRefusal.WrongHull);
        if (structure.RequiredItemId is { } required && Cargo.Quantity(required) < 1) return Refused(StructureRefusal.NeedsItem);
        if (SatelliteClock < _nextStructureTick) return Refused(StructureRefusal.TooSoon);

        static bool Reached(int count, int limit) => limit != -1 && count >= limit;
        bool SameKind(DefenseSatelliteState s) => s.Kind.VehicleId == structure.Kind.VehicleId;
        // Every structure of the team counts, the station satellites included, damaged or not.
        var ours = _satellites.Where(s => !s.HostileToAll && s.Team == team).ToArray();
        var near = ours.Where(s => Vector2.DistanceSquared(s.Position, Player.Position) < structure.NearbyRadius * structure.NearbyRadius).ToArray();
        if (Reached(_satellites.Count(s => SameKind(s) && s.BuiltBy is { } builder && builder == PilotId), structure.MaxOfKindPerPilot)) return Refused(StructureRefusal.PilotKindLimit);
        if (Reached(ours.Length, structure.MaxPerTeam)) return Refused(StructureRefusal.TeamLimit);
        if (Reached(ours.Count(SameKind), structure.MaxOfKindPerTeam)) return Refused(StructureRefusal.TeamKindLimit);
        if (Reached(near.Length, structure.MaxNearby)) return Refused(StructureRefusal.NearbyLimit);
        if (Reached(near.Count(SameKind), structure.MaxOfKindNearby)) return Refused(StructureRefusal.NearbyKindLimit);

        if (!Cargo.TryRemove(itemId, 1)) return Refused(StructureRefusal.NoKit);
        var spawnId = BuiltSpawnPrefix + itemId;
        var number = (++_structuresBuilt).ToString(CultureInfo.InvariantCulture);
        var placed = new DefenseSatelliteState($"{DefenseSatellitePrefix}{spawnId}:{number}", spawnId, team, Player.Position, structure.Kind.MaximumHull, structure.Kind)
        {
            BuiltBy = PilotId ?? "",
            NextFireAt = SatelliteClock,
            ShotsLeft = structure.Kind.ClipSize,
        };
        _satellites.Add(placed);
        _pickups.Add(new CargoPickup(_pickups.Count, StructureUsePilePrefix + placed.Id, itemId, -1, TickNumber));
        _nextStructureTick = SatelliteClock + (long)MathF.Ceiling(structure.UseDelaySeconds * TickRate);
        RegisterPlayerActivity(); // using an item is activity, as laying a mine is
        return new StructurePlacement(StructureRefusal.None, placed);
    }

    /// <summary>The definition behind a saved structure's spawner id, or null when it is not a built one this world knows.</summary>
    private PlayerStructureDefinition? StructureOf(string? spawnId) =>
        spawnId?.StartsWith(BuiltSpawnPrefix, StringComparison.Ordinal) == true
            ? _structures.FirstOrDefault(s => s.ItemId == spawnId[BuiltSpawnPrefix.Length..]) : null;
}
