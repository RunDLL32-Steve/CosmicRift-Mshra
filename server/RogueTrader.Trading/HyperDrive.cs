using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.Trading;

/// <summary>
/// One implemented HyperDrive Systems ability (RT-F054), derived by <see cref="OriginalStationBuilder"/> from its ITM row: the
/// emulator's <c>WarpItem</c> fields (<c>Assets/Itm/ItmInfo.WarpItem.cs</c>, bb97579) as raw numbers. <see cref="UpgradeId"/> is the
/// store entry that grants it; <see cref="RequiredItemId"/> / <see cref="RequiredItemAmount"/> are f[34] / f[35] (the HyperCore).
/// <see cref="EnergyCostTerrain"/> is f[36..51] raw: -1 forbids use in that terrain, -2 needs and spends the ship's full energy (NEW
/// reading, see <see cref="HyperDrive"/>), 0 and above is thousandths of an energy point. Delays are f[54] and f[57] in 10 ms units.
/// </summary>
public sealed record WarpAbility(string UpgradeId, string Kind, string Name, int WarpMode, int WarpGroup, string RequiredItemId,
    int RequiredItemAmount, IReadOnlyList<int> EnergyCostTerrain, int FireDelay, int EntryFireDelay)
{
    public const string CoreKind = "HyperCore";
    public const string JumpKind = "HyperJump";
    public const string RecallKind = "HyperRecall";
    public const string BeaconKind = "HyperBeacon";
    public const string ControlledKind = "HyperControlled";
    public const string GateKind = "HyperGate";
    public const string CoreId = "2011";
    public const string JumpId = "25";
    public const string RecallId = "31";
    public const string BeaconId = "29";
    public const string ControlledId = "30";
    public const string GateId = "33";
}

public enum HyperDriveRefusal
{
    None,
    UnknownAbility,
    NotOwned,
    /// <summary>The required item (the HyperCore) is not owned.</summary>
    MissingCore,
    ShipDestroyed,
    /// <summary>The terrain's energy cost is -1: the item cannot be used there.</summary>
    ForbiddenTerrain,
    /// <summary>The cost is -2 (full energy) or an amount the ship's energy does not cover.</summary>
    NotEnoughEnergy,
    /// <summary>The fire delay since the last warp, or the entry delay since the ship entered, has not run out.</summary>
    Cooling,
    /// <summary>The warp group has no valid open position.</summary>
    NoDestination,
}

/// <summary>What a hyperdrive use did. A refusal changes nothing.</summary>
public sealed record HyperDriveResult(HyperDriveRefusal Refusal, WarpAbility? Ability, Vector2 From, Vector2 To, float EnergyCharged, bool UsedBuoy, long ReadyInTicks)
{
    public bool Succeeded => Refusal == HyperDriveRefusal.None;

    /// <summary>A short HUD line.</summary>
    public string Message => Refusal switch
    {
        HyperDriveRefusal.None => Ability?.Kind == WarpAbility.RecallKind
            ? $"Hyper Recall: jumped home ({To.X:N0}, {To.Y:N0}){(UsedBuoy ? " to a buoy" : "")}."
            : $"Hyper Jump: landed at ({To.X:N0}, {To.Y:N0}).",
        HyperDriveRefusal.UnknownAbility => "That hyperdrive system is not available.",
        HyperDriveRefusal.NotOwned => $"You do not own {Ability?.Name ?? "that system"}.",
        HyperDriveRefusal.MissingCore => "A HyperCore must be installed to use any HyperDrive system.",
        HyperDriveRefusal.ShipDestroyed => "The ship is destroyed.",
        HyperDriveRefusal.ForbiddenTerrain => $"{Ability?.Name} cannot be used here.",
        HyperDriveRefusal.NotEnoughEnergy => $"{Ability?.Name} needs full energy.",
        HyperDriveRefusal.Cooling => $"{Ability?.Name} is not ready for {(ReadyInTicks + WorldSimulation.TickRate - 1) / WorldSimulation.TickRate} s.",
        HyperDriveRefusal.NoDestination => $"{Ability?.Name} found no place to land.",
        _ => "Hyperdrive refused.",
    };
}

/// <summary>
/// Server-side use of the Hyper Jump and Hyper Recall warp items (RT-F054). Hyper Beacon, Controlled Hyper Jump and Hyper Gate are
/// pinned abilities too, but their records carry warp group f[94] = 0, which determines no destination, so <see cref="Use"/> refuses
/// them with <see cref="HyperDriveRefusal.NoDestination"/> after the ownership, core, delay and energy checks instead of inventing
/// one. The client only asks; the destination, the energy charge and every rule here are the server's. The record fields are the
/// emulator's; what the emulator leaves to the client is marked.
/// <list type="bullet">
/// <item>Ownership: the system and its f[34] required item (HyperCore, amount f[35]) are owned upgrades of the profile (ORIGINAL rows; the
/// emulator does no server check, the client does).</item>
/// <item>Energy by terrain (f[36..51]): -1 forbids the terrain as it does for weapons (the pinned weapon rows use -1 in one terrain). -2
/// is NEW/provisional: the Warp-Start and Warp-Team descriptions say "Requires full energy", and all seven warp rows carry -2 in
/// all 16 terrains, so -2 needs full energy and spends all of it. A positive cost is thousandths of an energy point (the weapon unit).</item>
/// <item>Delay: f[54] fireDelay (10 ms) after any warp item, NEW reading; f[57] entryFireDelay (10 s) after the ship enters the world, NEW reading.</item>
/// <item>Destination: Hyper Jump warps into LIO group f[94] = 9 (RandomHyperJump, 15000 x 15000). Its mode f[93] = 0 is the emulator's
/// RandomWarp, which ignores the group and warps around the LVL offset using the player's own coordinates as the box size (an
/// emulator quirk); the record's group and the NWS text "Hyper Jump Randomly" are used instead (RECONSTRUCTED). The landing point is a random open point of the whole box, picked by the server (the emulator leaves it to the client, NEW). Hyper Recall is
/// mode 6 (Lio), group 10: see <see cref="TeamEntry.Recall"/>.</item>
/// <item>Movement: the emulator's item warp passes <c>ResetNone</c>, so velocity is kept; WarpDamageIgnoreTime (CFG, 100) is not modelled.</item>
/// </list>
/// </summary>
public static class HyperDrive
{
    /// <summary>Full-energy tolerance when comparing the float energy with the maximum.</summary>
    private const float FullEnergySlack = 0.01f;

    public static WarpAbility? AbilityOf(StationDefinition station, string upgradeId) =>
        station.WarpAbilities.FirstOrDefault(a => a.UpgradeId == upgradeId);

    /// <summary>Ticks of a delay given in 10 ms units (rounded up).</summary>
    public static int TicksOf(int tenMsUnits) => tenMsUnits <= 0 ? 0 : (int)Math.Ceiling(tenMsUnits * 0.01 * WorldSimulation.TickRate);

    /// <summary>The energy a use would charge in <paramref name="terrain"/>, or null when the terrain forbids it.</summary>
    public static float? EnergyCost(WarpAbility ability, int terrain, float maximumEnergy)
    {
        ArgumentNullException.ThrowIfNull(ability);
        var raw = terrain >= 0 && terrain < ability.EnergyCostTerrain.Count ? ability.EnergyCostTerrain[terrain] : 0;
        return raw switch { -1 => null, -2 => maximumEnergy, < 0 => null, _ => raw / 1000f };
    }

    /// <param name="owned">The profile's owned upgrade ids (a use never reads more than this).</param>
    /// <param name="team">The pilot's team index (selects the warp rows that name a team).</param>
    public static HyperDriveResult Use(WorldSimulation world, StationDefinition station, IReadOnlySet<string> owned, string upgradeId,
        SectorDefinition sector, int team, IWarpRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(station);
        ArgumentNullException.ThrowIfNull(owned);
        ArgumentNullException.ThrowIfNull(sector);
        ArgumentNullException.ThrowIfNull(random);
        var from = world.Player.Position;
        HyperDriveResult Refuse(HyperDriveRefusal reason, WarpAbility? ability, long ready = 0) => new(reason, ability, from, from, 0, false, ready);
        var ability = AbilityOf(station, upgradeId);
        if (ability is null) return Refuse(HyperDriveRefusal.UnknownAbility, null);
        if (!owned.Contains(ability.UpgradeId)) return Refuse(HyperDriveRefusal.NotOwned, ability);
        if (ability.RequiredItemAmount > 0 && (ability.RequiredItemAmount > 1 || !owned.Contains(ability.RequiredItemId)))
            return Refuse(HyperDriveRefusal.MissingCore, ability);
        if (world.Player.IsDestroyed) return Refuse(HyperDriveRefusal.ShipDestroyed, ability);
        var readyTick = Math.Max(world.NextWarpTick, TicksOf(ability.EntryFireDelay));
        if (world.TickNumber < readyTick) return Refuse(HyperDriveRefusal.Cooling, ability, readyTick - world.TickNumber);
        var maximum = world.Player.Definition.Reactor.MaximumEnergy;
        var cost = EnergyCost(ability, world.Map?.TerrainAt(from) ?? 0, maximum);
        if (cost is null) return Refuse(HyperDriveRefusal.ForbiddenTerrain, ability);
        // Only the original -2 field means "needs and spends the full reactor" (with the NEW full-energy tolerance). A nonnegative field
        // is the actual cost: a cost above the reactor capacity can never be paid, so it is refused like any other shortfall.
        var terrain = world.Map?.TerrainAt(from) ?? 0;
        var needsFull = terrain >= 0 && terrain < ability.EnergyCostTerrain.Count && ability.EnergyCostTerrain[terrain] == -2;
        if (needsFull ? world.Player.Energy < maximum - FullEnergySlack : world.Player.Energy < cost.Value)
            return Refuse(HyperDriveRefusal.NotEnoughEnergy, ability);

        // Beacon (mode 5), Controlled (mode 1) and Gate (mode 3) all carry f[94] = 0: no buoy, team or gate destination is
        // determined by the pinned record (group 10 is Hyper Recall's own), so refuse without a state change rather than
        // routing them through the Jump resolver.
        if (ability.Kind is WarpAbility.BeaconKind or WarpAbility.ControlledKind or WarpAbility.GateKind)
            return Refuse(HyperDriveRefusal.NoDestination, ability);

        Vector2 destination;
        var usedBuoy = false;
        if (ability.Kind == WarpAbility.RecallKind)
        {
            var recall = TeamEntry.Recall(sector, world.Map, ability.WarpGroup, team, 1, random);
            destination = recall.Position;
            usedBuoy = recall.UsedBuoy;
        }
        else
        {
            if (world.Map is null) return Refuse(HyperDriveRefusal.NoDestination, ability);
            var resolver = new WarpResolver(world.Map, random);
            if (resolver.Resolve(ability.WarpGroup, new WarpContext { Team = team }) is not { } jump) return Refuse(HyperDriveRefusal.NoDestination, ability);
            destination = resolver.ScatterInBox(jump);
        }
        var before = world.Player.Energy;
        if (!world.WarpPlayer(destination, cost.Value, TicksOf(ability.FireDelay))) return Refuse(HyperDriveRefusal.NoDestination, ability);
        return new HyperDriveResult(HyperDriveRefusal.None, ability, from, destination, before - world.Player.Energy, usedBuoy, 0);
    }
}
