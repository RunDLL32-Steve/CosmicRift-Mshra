using RogueTrader.GameData;
using RogueTrader.Simulation;

namespace RogueTrader.Trading;

/// <summary>
/// Where a pilot who joins a team, or whose ship was destroyed, is put in the sector (RT-F052): through the original warp group
/// (CFG [WarpGroup] InitialEntry and [Event] KilledByEnemy/KilledByTeam <c>warp=0</c>) instead of one fixed point per team.
/// The server draws the random numbers; the team itself is chosen by <see cref="TeamRoster"/> (Steve's rule, unchanged).
/// A ship saved on the map keeps its saved position on relaunch (<see cref="ShipPlacement"/>); only an entry or a respawn comes here.
/// </summary>
public static class TeamEntry
{
    /// <summary>
    /// The spawn for a pilot of <paramref name="team"/> entering the sector: a valid warp of the map's InitialEntry group.
    /// <paramref name="sector"/> supplies the heading and the fallback (the team's own spawn point) when the group has no valid
    /// warp, or the sector has no map.
    /// </summary>
    public static SpawnDefinition Enter(SectorDefinition sector, SectorMap? map, int team, int arenaPlayerCount, IWarpRandom random) =>
        Place(sector, map, map?.InitialEntryWarpGroup ?? 0, team, arenaPlayerCount, random);

    /// <summary>The spawn for a pilot of <paramref name="team"/> whose ship was destroyed: a valid warp of the map's respawn group.</summary>
    public static SpawnDefinition Respawn(SectorDefinition sector, SectorMap? map, int team, int arenaPlayerCount, IWarpRandom random) =>
        Place(sector, map, map?.RespawnWarpGroup ?? 0, team, arenaPlayerCount, random);

    private static SpawnDefinition Place(SectorDefinition sector, SectorMap? map, int group, int team, int arenaPlayerCount, IWarpRandom random)
    {
        ArgumentNullException.ThrowIfNull(sector);
        ArgumentNullException.ThrowIfNull(random);
        var fallback = sector.SpawnOf(team);
        if (map is null) return fallback;
        var result = new WarpResolver(map, random).Resolve(group, new WarpContext { Team = team, ArenaPlayerCount = arenaPlayerCount });
        return result is null ? fallback : fallback with { X = result.Position.X, Y = result.Position.Y };
    }
}
