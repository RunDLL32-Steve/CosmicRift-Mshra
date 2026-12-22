namespace RogueTrader.Persistence;

public sealed record PersistenceOptions
{
    /// <summary>NEW engineering limit, not game balance.</summary>
    public int IdempotencyWindow { get; init; } = 1024;

    /// <summary>NEW engineering limit, not game balance.</summary>
    public int LedgerRetention { get; init; } = 1024;

    /// <summary>
    /// The pilot's bounty at spawn and after a death (rogue.cfg [Bounty] Start, ORIGINAL; ScriptArena.cs:1000 resets to it on
    /// death, Player.cs:1379 sets it on entry). Null leaves the pilot bounty rules off: a death keeps the stored bounty and the
    /// floor for a bounty grant is 0. The stored <see cref="PlayerProfile.Bounty"/> is the one bounty; a stored value below the
    /// start (a profile that never had one) reads as the start.
    /// </summary>
    public int? PilotBountyStart { get; init; }

    /// <summary>The bounty cap (Player.cs:140-143 clamps to 30000, ORIGINAL).</summary>
    public long MaximumPilotBounty { get; init; } = 30000;
}
