using RogueTrader.GameData;

namespace RogueTrader.Trading;

/// <summary>
/// Puts each pilot who joins the sector on a team (Steve, November 4, 2026): the first pilot joins the first team (Cold Harbor),
/// and after that each pilot joins the team with the fewest pilots in the sector, ties going to the team listed first, so the
/// teams take turns and stay even. A team at its CFG MaxPlayers takes no more pilots. A team that is not
/// <see cref="TeamDefinition.AutoBalanced"/> (Free Traders, RT-F053) is never picked by that rule; a pilot reaches it only through
/// <see cref="MoveTo"/>, which <see cref="TeamSwitch"/> calls after its checks. A pilot who is already in keeps the team,
/// and a pilot who leaves frees the place. The original did not balance teams (CFG [Arena] ForceEvenTeams=0), so the rule is NEW.
/// Not thread-safe: the server owns one roster per sector and calls it from its tick thread.
/// </summary>
public sealed class TeamRoster
{
    private readonly IReadOnlyList<TeamDefinition> _teams;
    private readonly Dictionary<string, TeamDefinition> _pilots = new(StringComparer.Ordinal);

    public TeamRoster(IReadOnlyList<TeamDefinition> teams)
    {
        ArgumentNullException.ThrowIfNull(teams);
        if (teams.Any(t => t is null)) throw new ArgumentException("Null team.", nameof(teams));
        if (teams.Select(t => t.Index).Distinct().Count() != teams.Count) throw new ArgumentException("Two teams share one index.", nameof(teams));
        _teams = teams.ToArray();
    }

    public IReadOnlyList<TeamDefinition> Teams => _teams;

    /// <summary>Pilots on a team now.</summary>
    public int CountOf(int team) => _pilots.Values.Count(t => t.Index == team);

    /// <summary>The pilots on a team now, in ordinal id order (a stable order for reward sharing).</summary>
    public IReadOnlyList<string> PilotsOn(int team) =>
        _pilots.Where(p => p.Value.Index == team).Select(p => p.Key).Order(StringComparer.Ordinal).ToArray();

    /// <summary>The team a pilot in the sector is on; null when the pilot is not in.</summary>
    public TeamDefinition? TeamOf(string pilotId) => _pilots.GetValueOrDefault(pilotId ?? "");

    /// <summary>
    /// Adds a pilot and returns their team: the same team when they are already in; otherwise the open team with the fewest
    /// pilots, the earlier one on a tie. Null when every team is full (or the sector has no teams).
    /// </summary>
    public TeamDefinition? Join(string pilotId)
    {
        ArgumentException.ThrowIfNullOrEmpty(pilotId);
        if (_pilots.TryGetValue(pilotId, out var current)) return current;
        var best = Balanced(excluding: null);
        if (best is not null) _pilots[pilotId] = best;
        return best;
    }

    /// <summary>The team the balance rule would pick now, as if <paramref name="excluding"/> were not in the sector; null when none is open.</summary>
    public TeamDefinition? PreviewBalanced(string? excluding = null) => Balanced(excluding);

    private TeamDefinition? Balanced(string? excluding)
    {
        TeamDefinition? best = null;
        var bestCount = int.MaxValue;
        foreach (var team in _teams)
        {
            if (!team.AutoBalanced) continue;
            var count = _pilots.Count(p => p.Value.Index == team.Index && !string.Equals(p.Key, excluding, StringComparison.Ordinal));
            if (team.MaxPlayers > 0 && count >= team.MaxPlayers) continue;
            if (count < bestCount)
            {
                best = team;
                bestCount = count;
            }
        }
        return best;
    }

    /// <summary>
    /// Puts a pilot on a named team (the emulator's <c>?team Name</c>): refused with null when the team does not exist or is full.
    /// A pilot already on it stays and is counted once. The caller has checked the switch rules (<see cref="TeamSwitch"/>).
    /// </summary>
    public TeamDefinition? MoveTo(string pilotId, int team)
    {
        ArgumentException.ThrowIfNullOrEmpty(pilotId);
        var target = _teams.FirstOrDefault(t => t.Index == team);
        if (target is null) return null;
        if (_pilots.TryGetValue(pilotId, out var current) && current.Index == team) return current;
        if (target.MaxPlayers > 0 && CountOf(team) >= target.MaxPlayers) return null;
        _pilots[pilotId] = target;
        return target;
    }

    /// <summary>Takes a pilot off their team and puts them on the one the balance rule picks (the pilot's own place counts as free); keeps the old team when none is open.</summary>
    public TeamDefinition? Rebalance(string pilotId)
    {
        ArgumentException.ThrowIfNullOrEmpty(pilotId);
        var target = Balanced(pilotId);
        if (target is not null) _pilots[pilotId] = target;
        return target;
    }

    /// <summary>Removes a pilot; false when they were not in.</summary>
    public bool Leave(string pilotId) => _pilots.Remove(pilotId ?? "");
}
