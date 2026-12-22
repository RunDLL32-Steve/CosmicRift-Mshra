using System.Numerics;
using System.Text.Json.Serialization;

namespace RogueTrader.Simulation;

/// <summary>f[15] of an LIO warp row (see <c>OriginalWarpMode</c>); numbers are the file's.</summary>
public enum WarpFieldMode
{
    Anybody = 0,
    Unassigned = 1,
    SpecificTeam = 2,
    TeamMultiple = 3,
    SessionMultiple = 4,
}

/// <summary>
/// One LIO warp row as the sector map carries it (RT-F052). The raw LIO numbers stay (<see cref="LioX"/>/<see cref="LioY"/>);
/// <see cref="X"/>/<see cref="Y"/> is the box centre in world (map-pixel) coordinates, the LIO position minus the LVL offset (48 pixels
/// on Rogue). The box is <see cref="Width"/> by <see cref="Height"/> around that centre. Derived by <c>OriginalMapBuilder</c>.
/// </summary>
public sealed record WarpFieldDefinition(
    int LioRow, string Name, int LioX, int LioY, float X, float Y, int Width, int Height, int RelativeId, int HuntFrequency,
    int MinPlayerCount, int MaxPlayerCount, int MinPlayersInArea, int MaxPlayersInArea,
    int WarpGroup, WarpFieldMode Mode, int ModeParameter, string SkillLogic)
{
    /// <summary>The box centre in world coordinates.</summary>
    [JsonIgnore]
    public Vector2 Centre => new(X, Y);
}

/// <summary>Source of the resolver's random numbers. The server owns it; a client never supplies one.</summary>
public interface IWarpRandom
{
    /// <summary>A uniform integer in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>); the minimum when the range is empty.</summary>
    int Next(int minInclusive, int maxExclusive);
}

/// <summary>
/// Deterministic seedable random source (SplitMix64, NEW): the same seed always gives the same sequence on every platform and
/// .NET version, which <see cref="System.Random"/> does not promise across versions.
/// </summary>
public sealed class SeededWarpRandom(ulong seed) : IWarpRandom
{
    private ulong _state = seed;

    public int Next(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive) return minInclusive;
        _state += 0x9E3779B97F4A7C15UL;
        var z = _state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        z ^= z >> 31;
        return (int)(minInclusive + (long)(z % (ulong)((long)maxExclusive - minInclusive)));
    }
}

/// <summary>
/// What the resolver needs to know about the requesting player and the arena (the emulator reads these off <c>Player</c> and
/// <c>Arena</c>). The server fills it; every member is optional.
/// </summary>
public sealed class WarpContext
{
    /// <summary>The player's team number (compared with a SpecificTeam row's f[16]).</summary>
    public int Team { get; init; }

    /// <summary>Players in the arena; below 1 counts as 1 (emulator: "some zones check for 1").</summary>
    public int ArenaPlayerCount { get; init; } = 1;

    /// <summary>
    /// Whether the player satisfies a row's f[17] skill logic text. Omitted: only an empty logic passes (every Rogue row is empty).
    /// Called only for a non-empty logic.
    /// </summary>
    public Func<string, bool>? SkillLogicSatisfied { get; init; }

    /// <summary>Players standing in the box of the given world centre and size (the emulator's <c>getPlayersInBox</c>). Omitted: 0.</summary>
    public Func<Vector2, int, int, int>? PlayersInBox { get; init; }

    /// <summary>
    /// The points a row with a non-zero RelativeId warps relative to (the emulator's <c>findRelativeID</c>: computers, flags, an
    /// active vehicle or items with that relative id, filtered by the row's HuntFrequency), given as (huntFrequency, relativeId) ->
    /// world positions, or null when there are none. Omitted: such a row is skipped. NEW: positions are world coordinates and the
    /// LVL offset is not subtracted again (the emulator subtracts it from these points too).
    /// </summary>
    public Func<int, int, IReadOnlyList<Vector2>?>? RelativePoints { get; init; }
}

/// <summary>A warp field and the centre it warps around: the row's own point, or one relative-id point.</summary>
public sealed record WarpCandidate(WarpFieldDefinition Field, Vector2 Centre);

/// <summary>Where a warp put the player and why.</summary>
/// <param name="Field">The chosen row.</param>
/// <param name="Centre">The box centre it warped around.</param>
/// <param name="Position">The open spawn point inside the box, world coordinates.</param>
/// <param name="UsedUnassignedEscape">True when no other row was valid and an Unassigned (mode 1) row was used.</param>
/// <param name="Attempts">Positions tried (1 = the centre was open; 2..11 = centre then random points; more = nearest-open fallback).</param>
public sealed record WarpResult(WarpFieldDefinition Field, Vector2 Centre, Vector2 Position, bool UsedUnassignedEscape, int Attempts);

/// <summary>
/// The original warp-group algorithm (RT-F052), server side: <c>Logic_Lio.Warp</c> of the InfantryOnline emulator at bb97579
/// (RECONSTRUCTED). For one warp group, a row is valid when the player has its skills, the arena player count is within
/// [MinPlayerCount, MaxPlayerCount] (a count below 1 counts as 1), a SpecificTeam row's team matches, a row with a RelativeId
/// resolves to points, and the players in its box are within [MinPlayersInArea, MaxPlayersInArea]. One valid candidate is chosen
/// uniformly at random (no random number is drawn for a single candidate); an Unassigned row (the last one that passes) is used
/// only when nothing else is valid. The position is the box centre; if that tile is blocked, up to 10 random points in the box are
/// tried. The emulator discards those retries (it warps the client into the box and lets it choose); this resolver uses the first
/// open one (NEW). When none of the 10 is open it takes the open tile nearest the centre inside the box (NEW, deterministic), and
/// when the box has no open tile at all it drops that candidate and chooses again among the rest (NEW). The resolver never touches
/// the player: the caller applies <see cref="WarpResult.Position"/>. It is deterministic for a fixed <see cref="IWarpRandom"/>.
/// </summary>
public sealed class WarpResolver
{
    /// <summary>Random positions tried after a blocked centre (the emulator's loop count).</summary>
    public const int RandomAttempts = 10;

    private readonly SectorMap _map;
    private readonly IWarpRandom _random;

    public WarpResolver(SectorMap map, IWarpRandom random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(random);
        _map = map;
        _random = random;
    }

    /// <summary>
    /// The valid candidates of a group, and the Unassigned escape (null when there is none). Draws no random numbers; the order is
    /// the file order of the rows (and of a row's relative points).
    /// </summary>
    public (IReadOnlyList<WarpCandidate> Valid, WarpCandidate? Escape) Candidates(int group, WarpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var valid = new List<WarpCandidate>();
        WarpCandidate? escape = null;
        var arenaCount = Math.Max(1, context.ArenaPlayerCount);
        foreach (var warp in _map.WarpFields)
        {
            if (warp.WarpGroup != group) continue;
            if (warp.SkillLogic.Length > 0 && context.SkillLogicSatisfied?.Invoke(warp.SkillLogic) != true) continue;
            if (warp.MinPlayerCount > arenaCount || warp.MaxPlayerCount < arenaCount) continue;
            if (warp.Mode == WarpFieldMode.SpecificTeam && context.Team != warp.ModeParameter) continue;
            IReadOnlyList<Vector2> points;
            if (warp.RelativeId != 0)
            {
                var found = context.RelativePoints?.Invoke(warp.HuntFrequency, warp.RelativeId);
                if (found is null) continue;
                points = found;
            }
            else points = [warp.Centre];
            foreach (var point in points)
            {
                var inBox = context.PlayersInBox?.Invoke(point, warp.Width, warp.Height) ?? 0;
                if (warp.MinPlayersInArea > inBox || warp.MaxPlayersInArea < inBox) continue;
                var candidate = new WarpCandidate(warp, point);
                if (warp.Mode == WarpFieldMode.Unassigned)
                {
                    escape = candidate;
                    break;
                }
                valid.Add(candidate);
            }
        }
        return (valid, escape);
    }

    /// <summary>
    /// Chooses a row of <paramref name="group"/> for the player and a spawn point in its box; null when the group has no valid row
    /// with an open tile (the emulator logs "Unable to satisfy warpgroup" and leaves the player where they are).
    /// </summary>
    public WarpResult? Resolve(int group, WarpContext context)
    {
        var (valid, escape) = Candidates(group, context);
        var pool = valid.ToList();
        while (pool.Count > 0)
        {
            var index = pool.Count == 1 ? 0 : _random.Next(0, pool.Count);
            var spot = Place(pool[index]);
            if (spot is { } placed) return new WarpResult(pool[index].Field, pool[index].Centre, placed.Position, false, placed.Attempts);
            pool.RemoveAt(index);
        }
        if (escape is { } e && Place(e) is { } escaped) return new WarpResult(e.Field, e.Centre, escaped.Position, true, escaped.Attempts);
        return null;
    }

    /// <summary>
    /// A uniformly random open point in the box of a resolved warp, for warps that spread over their whole box (Hyper Jump, RT-F054).
    /// The emulator sends the client the box and lets it pick the point; the server picks it here (NEW) so the client never chooses.
    /// Up to <see cref="RandomAttempts"/> random points are tried; when none is open the resolved position is kept.
    /// </summary>
    public Vector2 ScatterInBox(WarpResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        int halfW = result.Field.Width / 2, halfH = result.Field.Height / 2;
        for (var i = 0; i < RandomAttempts; i++)
        {
            var point = new Vector2(
                _random.Next((int)MathF.Floor(result.Centre.X) - halfW, (int)MathF.Floor(result.Centre.X) + halfW),
                _random.Next((int)MathF.Floor(result.Centre.Y) - halfH, (int)MathF.Floor(result.Centre.Y) + halfH));
            if (!_map.IsBlocked(point)) return point;
        }
        return result.Position;
    }

    private (Vector2 Position, int Attempts)? Place(WarpCandidate candidate)
    {
        var centre = candidate.Centre;
        var attempts = 1;
        if (!_map.IsBlocked(centre)) return (centre, attempts);
        int halfW = candidate.Field.Width / 2, halfH = candidate.Field.Height / 2;
        for (var i = 0; i < RandomAttempts; i++)
        {
            attempts++;
            var point = new Vector2(
                _random.Next((int)MathF.Floor(centre.X) - halfW, (int)MathF.Floor(centre.X) + halfW),
                _random.Next((int)MathF.Floor(centre.Y) - halfH, (int)MathF.Floor(centre.Y) + halfH));
            if (!_map.IsBlocked(point)) return (point, attempts);
        }
        return _map.NearestOpen(centre, halfW, halfH) is { } nearest ? (nearest, attempts + 1) : null;
    }
}
