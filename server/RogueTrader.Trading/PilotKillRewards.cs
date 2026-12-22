using System.Numerics;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;

namespace RogueTrader.Trading;

/// <summary>A pilot on the killer's team who could share a kill (RT-F051).</summary>
public sealed record KillWitness(string PilotId, Vector2 Position);

/// <summary>One pilot's reward from a kill: credits, points and experience (computed, no experience stat exists yet) and bounty gained.</summary>
public sealed record PilotKillPayout(string PilotId, int Cash, int Experience, int Points, int Bounty);

/// <summary>The full outcome of one pilot-versus-pilot kill: the killer's payout and every teammate's assist share.</summary>
public sealed record PilotKillAward(PilotKillPayout Killer, IReadOnlyList<PilotKillPayout> Assists)
{
    /// <summary>The emulator's kill text (Helpers.Player_RouteKill / triggerMessage): "victim killed by killer (Cash=.. Exp=.. Points=..)".</summary>
    public static string Message(string victimName, string killerName, PilotKillPayout payout) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{victimName} killed by {killerName} (Cash={payout.Cash} Exp={payout.Experience} Points={payout.Points})");
}

/// <summary>
/// The emulator's player-kill reward formula (RT-F051), as pure code over the rogue.cfg [Cash], [Experience], [Point] and
/// [Bounty] blocks. ORIGINAL: <c>ZoneServer/Logic/General/Rewards.cs</c> calculatePlayerKillRewards (lines 160-372, InfantryOnline
/// emulator commit bb97579). The float math and the truncation order are kept as written there:
/// <code>reward = (int)(KillReward + victimBounty * (PercentOfTarget / 1000f) + killerBounty * (PercentOfKiller / 1000f))</code>
/// A kill of a teammate pays nothing (the caller does not call this). Positions are compared as truncated integers with a strict
/// less-than on squared distance, like <c>ObjTracker.getObjsInRange</c>, so a share radius of 0 reaches nobody.
/// </summary>
public sealed class PilotKillRewards(OriginalRewardBlock cash, OriginalRewardBlock experience, OriginalRewardBlock points, OriginalBountyConfig bounty)
{
    public OriginalRewardBlock Cash { get; } = cash ?? throw new ArgumentNullException(nameof(cash));
    public OriginalRewardBlock Experience { get; } = experience ?? throw new ArgumentNullException(nameof(experience));
    public OriginalRewardBlock Points { get; } = points ?? throw new ArgumentNullException(nameof(points));
    public OriginalBountyConfig Bounty { get; } = bounty ?? throw new ArgumentNullException(nameof(bounty));

    /// <summary>Reads the four blocks from the pinned rogue.cfg.</summary>
    public static PilotKillRewards From(OriginalCfg cfg) => new(
        OriginalRewardBlock.From(cfg, "Cash"), OriginalRewardBlock.From(cfg, "Experience"), OriginalRewardBlock.From(cfg, "Point"),
        OriginalBountyConfig.From(cfg));

    /// <summary>Rewards.cs:177-185: <c>(int)(KillReward + victim * (PercentOfTarget / 1000f) + killer * (PercentOfKiller / 1000f))</c>.</summary>
    public static int KillerReward(OriginalRewardBlock block, int victimBounty, int killerBounty) =>
        (int)(block.KillReward + (victimBounty * (((float)block.PercentOfTarget) / 1000)) + (killerBounty * (((float)block.PercentOfKiller) / 1000)));

    /// <summary>Rewards.cs:213: <c>(int)(((float)killerReward / 1000) * SharePercent)</c>.</summary>
    public static int Share(OriginalRewardBlock block, int killerReward) => (int)((((float)killerReward) / 1000) * block.SharePercent);

    /// <summary>Rewards.cs:201-202: <c>(int)(FixedToKillerBounty / 1000 + killerPoints * (PercentToKillerBounty / 1000f))</c>; the fixed part is integer division.</summary>
    public int KillerBountyGain(int killerPoints) =>
        (int)((Bounty.FixedToKillerBounty / 1000) + (killerPoints * (((float)Bounty.PercentToKillerBounty) / 1000)));

    /// <summary>Rewards.cs:216: <c>(int)(killerPoints * (PercentToAssistBounty / 1000f))</c>.</summary>
    public int AssistBountyGain(int killerPoints) => (int)(killerPoints * (((float)Bounty.PercentToAssistBounty) / 1000));

    /// <summary>True when a point at <paramref name="position"/> is inside <paramref name="radius"/> of <paramref name="death"/> (strict, integer positions).</summary>
    public static bool InRange(Vector2 death, Vector2 position, int radius)
    {
        double dx = (int)position.X - (int)death.X, dy = (int)position.Y - (int)death.Y;
        return dx * dx + dy * dy < Math.Pow(radius, 2);
    }

    /// <summary>
    /// Calculates the kill of an enemy-team victim. <paramref name="teammates"/> are the killer's team members other than the
    /// killer. Each one inside the cash, experience or point radius is an assist recipient: cash, experience and points come only
    /// from the radius of their own block, and the assist bounty comes with the point radius, twice for a pilot outside the cash and experience radii (Rewards.cs:263, 304).
    /// </summary>
    public PilotKillAward Calculate(string killerId, int killerBounty, int victimBounty, Vector2 deathPoint, IEnumerable<KillWitness> teammates)
    {
        ArgumentException.ThrowIfNullOrEmpty(killerId);
        ArgumentNullException.ThrowIfNull(teammates);
        var killerCash = KillerReward(Cash, victimBounty, killerBounty);
        var killerExp = KillerReward(Experience, victimBounty, killerBounty);
        var killerPoints = KillerReward(Points, victimBounty, killerBounty);
        var killer = new PilotKillPayout(killerId, killerCash, killerExp, killerPoints, KillerBountyGain(killerPoints));

        int cashShare = Share(Cash, killerCash), expShare = Share(Experience, killerExp), pointsShare = Share(Points, killerPoints);
        var bountyShare = AssistBountyGain(killerPoints);
        var assists = new List<PilotKillPayout>();
        foreach (var mate in teammates)
        {
            if (mate.PilotId == killerId) continue;
            var inCash = InRange(deathPoint, mate.Position, Cash.ShareRadius);
            var inExp = InRange(deathPoint, mate.Position, Experience.ShareRadius);
            var inPoints = InRange(deathPoint, mate.Position, Points.ShareRadius);
            if (!inCash && !inExp && !inPoints) continue;
            assists.Add(new PilotKillPayout(mate.PilotId, inCash ? cashShare : 0, inExp ? expShare : 0, inPoints ? pointsShare : 0,
                // ORIGINAL quirk (Rewards.cs:263 and :304): the assist bounty is added in the point-radius loop and again in the last loop
                // for a point-radius pilot the cash/experience loops did not already pay, so a pilot inside only the point radius gets it twice.
                inPoints ? (inCash || inExp ? bountyShare : 2 * bountyShare) : 0));
        }
        return new PilotKillAward(killer, assists);
    }

    /// <summary>
    /// The award for <paramref name="killerId"/> destroying <paramref name="victimId"/>, or null when nothing is owed: either pilot is
    /// not on the roster, they are the same pilot, or they are on the same team (a team kill pays nothing, Rewards.cs:197-203).
    /// <paramref name="bounties"/> and <paramref name="positions"/> hold the pilots' bounties and ship positions at the moment of
    /// the kill; a pilot missing from <paramref name="bounties"/> counts at <c>[Bounty] Start</c>, and one missing from
    /// <paramref name="positions"/> cannot share. The death point is the victim's position.
    /// </summary>
    public PilotKillAward? Resolve(TeamRoster roster, string killerId, string victimId, IReadOnlyDictionary<string, int> bounties,
        IReadOnlyDictionary<string, Vector2> positions)
    {
        ArgumentNullException.ThrowIfNull(roster);
        ArgumentNullException.ThrowIfNull(bounties);
        ArgumentNullException.ThrowIfNull(positions);
        if (killerId == victimId || roster.TeamOf(killerId) is not { } killerTeam || roster.TeamOf(victimId) is not { } victimTeam
            || killerTeam.Index == victimTeam.Index || !positions.TryGetValue(victimId, out var death)) return null;
        var mates = roster.PilotsOn(killerTeam.Index).Where(id => id != killerId && positions.ContainsKey(id))
            .Select(id => new KillWitness(id, positions[id]));
        return Calculate(killerId, bounties.GetValueOrDefault(killerId, Bounty.Start), bounties.GetValueOrDefault(victimId, Bounty.Start), death, mates);
    }

    /// <summary>Persistence options that make a profile's death reset the bounty to <c>[Bounty] Start</c> (ScriptArena.cs:1000).</summary>
    public PersistenceOptions CreatePersistenceOptions(PersistenceOptions? baseOptions = null) =>
        (baseOptions ?? new PersistenceOptions()) with { PilotBountyStart = Bounty.Start };
}
