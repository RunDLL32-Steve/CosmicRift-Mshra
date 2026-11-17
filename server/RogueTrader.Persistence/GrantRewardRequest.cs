namespace RogueTrader.Persistence;

/// <summary>
/// Mined cargo collection and NPC rewards both use this request. <paramref name="BountyDelta"/> (RT-F051, 0 or more) is added to the
/// pilot bounty in the same transaction as the credits (clamped to the maximum), so a kill's cash and bounty are paid together once.
/// </summary>
public sealed record GrantRewardRequest(string TransactionId, string ProfileId, string SourceId, long Currency,
    IReadOnlyDictionary<string, int> Items, long BountyDelta = 0);
