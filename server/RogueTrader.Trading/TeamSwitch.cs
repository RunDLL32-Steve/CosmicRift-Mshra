using RogueTrader.GameData;
using RogueTrader.Persistence;

namespace RogueTrader.Trading;

/// <summary>Why a manual team switch was refused (the emulator's <c>?team</c> command messages).</summary>
public enum TeamSwitchRefusal
{
    None,
    /// <summary>CFG [Arena] AllowManualTeamSwitch is off ("Manual team switching is disabled"). On for Rogue (AllowManualTeamSwitch=2 reads as true).</summary>
    Disabled,
    /// <summary>The ship is on a terrain whose CFG TeamChangeEnabled is 0 ("Can't change team from this terrain").</summary>
    WrongTerrain,
    /// <summary>The ship has less than CFG [Arena] TeamSwitchMinEnergy / 1000 energy ("Cannot switch teams unless you have at least N energy").</summary>
    NotEnoughEnergy,
    /// <summary>The team is at its MaxPlayers ("Team is full").</summary>
    TeamFull,
    /// <summary>No such team, or one a pilot may not pick by hand (a militia team is only reached through the balance rule).</summary>
    NotChoosable,
    /// <summary>The pilot is not in the sector, or the sector has no team to switch to.</summary>
    NotInSector,
    /// <summary>The save could not be written, so nothing changed.</summary>
    NotSaved,
    /// <summary>The pilot asked for is not the profile the session has open (nothing was changed).</summary>
    IdentityMismatch,
}

/// <summary>The checked outcome of a requested switch. <see cref="Changes"/> is false when the pilot already is on the target team.</summary>
public sealed record TeamSwitchDecision(TeamSwitchRefusal Refusal, TeamDefinition? Target, bool Changes)
{
    public bool Allowed => Refusal == TeamSwitchRefusal.None;
}

/// <summary>What a switch did. <paramref name="Wiped"/> is every unit the join event removed from the hold (item id to units).</summary>
public sealed record TeamSwitchOutcome(TeamSwitchRefusal Refusal, RejectionReason SaveReason, TeamDefinition? Team, bool Changed, IReadOnlyDictionary<string, int> Wiped)
{
    public bool Succeeded => Refusal == TeamSwitchRefusal.None;
}

/// <summary>
/// RT-F053: a pilot changes team by hand, validated by the server the way the emulator's <c>?team</c> command is
/// (<c>Game/Commands/Chat/Commands.cs</c> <c>team()</c>, <c>Game/Objects/Team.cs</c> <c>addPlayer</c>, bb97579): switching must be
/// allowed (AllowManualTeamSwitch), the ship must be on a terrain with TeamChangeEnabled, it must hold at least TeamSwitchMinEnergy / 1000
/// energy, and the team must have room. Joining runs CFG [Event] ManualJoinTeam = <c>eventHold1,eventJoinTeam</c> and
/// JoinTeam = <c>eventHold1,eventHold2,setenergy=10000,warp=0</c>: the hold wipe (<see cref="JoinHoldItemIds"/>), the energy set (the
/// caller fills the ship's reactor) and a warp through group 0 (the caller places the ship with <see cref="TeamEntry"/>), which sends a
/// Free Trader to deep space. Joining the team a pilot is already on does nothing (<c>addPlayer</c> returns early), so a double press
/// never wipes twice. Free Traders is chosen by hand; the militia teams stay under Steve's balance rule (TeamRoster).
/// </summary>
public static class TeamSwitch
{
    /// <summary>CFG [Arena] AllowManualTeamSwitch=2: the emulator reads the key as a bool, so any non-zero value allows it.</summary>
    public static bool ManualSwitchAllowed { get; } = true;

    /// <summary>CFG [Arena] TeamSwitchMinEnergy=500000; the emulator compares the ship's energy with this divided by 1000.</summary>
    public const int MinimumEnergy = 500;

    /// <summary>CFG [Arena] MaxPerFrequency=5: the size of a private frequency (not implemented; see the RT-F053 plan entry).</summary>
    public const int MaxPerPrivateFrequency = 5;

    /// <summary>
    /// Items the join event wipes (CFG [Event] Hold1 and Hold2; ITM/Rogue_mp.itm ids): Tellerium 2003, Iron Ore 2019, Krandazite 2005,
    /// Wreckage 2008 (Hold1; "null wreckage" names no item, which the emulator skips), and the deployables Trading Post 45, BeamSat 48,
    /// GunSat 47, Defense Manufactory 85, Missile Manufactory 83, Munitions Manufactory 84, Micro Repair Dock 49, Micro Refinery 46
    /// (Hold2). A pilot who changes team loses any structure kit aboard, the 5,000-credit Trading Post included. Refined ore and Alloy are not listed
    /// and stay. The wipe costs the pilot cargo, by the original's rule.
    /// </summary>
    public static readonly IReadOnlyList<string> JoinHoldItemIds = ["2003", "2019", "2005", "2008", "45", "48", "47", "85", "83", "84", "49", "46"];

    /// <summary>The team a switch aims at: <paramref name="choice"/> is a team number chosen by hand, or null for the balanced militia rule.</summary>
    public static TeamSwitchDecision Evaluate(TeamRoster roster, string pilotId, int? choice, float energy, bool terrainAllowsTeamChange)
    {
        ArgumentNullException.ThrowIfNull(roster);
        if (!ManualSwitchAllowed) return new(TeamSwitchRefusal.Disabled, null, false);
        if (!terrainAllowsTeamChange) return new(TeamSwitchRefusal.WrongTerrain, null, false);
        if (energy < MinimumEnergy) return new(TeamSwitchRefusal.NotEnoughEnergy, null, false);
        if (roster.TeamOf(pilotId) is not { } current) return new(TeamSwitchRefusal.NotInSector, null, false);
        if (choice is { } index)
        {
            // Only a team that is not auto-balanced is chosen by hand (Free Traders); a militia team is reached through the balance rule.
            if (roster.Teams.FirstOrDefault(t => t.Index == index) is not { AutoBalanced: false } target) return new(TeamSwitchRefusal.NotChoosable, null, false);
            if (target.Index == current.Index) return new(TeamSwitchRefusal.None, target, false);
            if (target.MaxPlayers > 0 && roster.CountOf(target.Index) >= target.MaxPlayers) return new(TeamSwitchRefusal.TeamFull, target, false);
            return new(TeamSwitchRefusal.None, target, true);
        }
        if (current.AutoBalanced) return new(TeamSwitchRefusal.None, current, false); // already on a militia team
        var balanced = roster.PreviewBalanced(pilotId);
        return balanced is null ? new(TeamSwitchRefusal.TeamFull, null, false) : new(TeamSwitchRefusal.None, balanced, true);
    }

    /// <summary>
    /// The whole switch, server side: checks the rules, saves the chosen team and the hold wipe together (nothing changes when the
    /// save fails; <paramref name="destination"/>, the warp-resolved ship condition, is part of that save), then moves the pilot on the roster. The caller then places the ship through <see cref="TeamEntry.Enter"/> and
    /// fills its energy.
    /// </summary>
    public static async Task<TeamSwitchOutcome> SwitchAsync(TeamRoster roster, StationProfileSession session, string pilotId, int? choice,
        float energy, bool terrainAllowsTeamChange, ShipCondition? destination = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        var none = new Dictionary<string, int>();
        // The session changes its own profile: the roster pilot must be that profile, or a request for B could wipe and save A.
        if (!string.Equals(pilotId, session.ProfileId, StringComparison.Ordinal))
            return new(TeamSwitchRefusal.IdentityMismatch, RejectionReason.IdentityMismatch, null, false, none);
        var decision = Evaluate(roster, pilotId, choice, energy, terrainAllowsTeamChange);
        if (!decision.Allowed) return new(decision.Refusal, RejectionReason.None, decision.Target, false, none);
        if (!decision.Changes) return new(TeamSwitchRefusal.None, RejectionReason.None, decision.Target, false, none);
        var before = session.Profile?.Inventory;
        if (before is null) return new(TeamSwitchRefusal.NotSaved, RejectionReason.ProfileNotOpen, decision.Target, false, none);
        var saved = await session.SelectTeamAsync(decision.Target!.AutoBalanced ? null : decision.Target.Index, destination, ct).ConfigureAwait(false);
        if (!saved.Saved) return new(TeamSwitchRefusal.NotSaved, saved.Reason, decision.Target, false, none);
        if (decision.Target.AutoBalanced) roster.Rebalance(pilotId);
        else roster.MoveTo(pilotId, decision.Target.Index);
        var after = session.Profile!.Inventory;
        var wiped = before.Where(i => !after.TryGetValue(i.Key, out var left) || left < i.Value)
            .ToDictionary(i => i.Key, i => i.Value - (after.TryGetValue(i.Key, out var rest) ? rest : 0));
        return new(TeamSwitchRefusal.None, RejectionReason.None, roster.TeamOf(pilotId), true, wiped);
    }

    /// <summary>
    /// The team a pilot who logs in again is put on: the hand-chosen team when the profile has one and it still has room, else the
    /// balance rule. No join event runs: nothing is wiped and the saved ship position is kept (players log back in with the same state).
    /// </summary>
    public static TeamDefinition? Restore(TeamRoster roster, string pilotId, int? chosenTeam)
    {
        ArgumentNullException.ThrowIfNull(roster);
        if (chosenTeam is { } index && roster.Teams.Any(t => t.Index == index && !t.AutoBalanced) && roster.MoveTo(pilotId, index) is { } team) return team;
        return roster.Join(pilotId);
    }
}
