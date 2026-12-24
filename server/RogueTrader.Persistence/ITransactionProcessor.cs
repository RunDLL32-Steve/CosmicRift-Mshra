namespace RogueTrader.Persistence;

public interface ITransactionProcessor
{
    /// <summary>(Re)loads the profile from the repository; required before transactions and after a persistence failure.</summary>
    Task<ProfileLoadResult> OpenProfileAsync(string profileId, CancellationToken ct = default);

    /// <summary>Last committed state, or null if never opened.</summary>
    PlayerProfile? GetSnapshot(string profileId);

    Task<TransactionResult> BuyAsync(TransactionContext ctx, BuyRequest r, CancellationToken ct = default);
    Task<TransactionResult> SellAsync(TransactionContext ctx, SellRequest r, CancellationToken ct = default);
    Task<TransactionResult> BuyUpgradeAsync(TransactionContext ctx, BuyUpgradeRequest r, CancellationToken ct = default);

    /// <summary>Takes an installed upgrade back at its resale price (RT-F049); the upgrade leaves the profile, so it no longer applies.</summary>
    Task<TransactionResult> SellUpgradeAsync(TransactionContext ctx, SellUpgradeRequest r, CancellationToken ct = default);

    Task<TransactionResult> RepairAsync(TransactionContext ctx, RepairRequest r, CancellationToken ct = default);
    Task<TransactionResult> RefineAsync(TransactionContext ctx, RefineRequest r, CancellationToken ct = default);
    /// <summary>Makes one product at a station out of credits and items (RT-F055).</summary>
    Task<TransactionResult> ProduceAsync(TransactionContext ctx, ProduceRequest r, CancellationToken ct = default);
    Task<TransactionResult> GrantRewardAsync(TransactionContext ctx, GrantRewardRequest r, CancellationToken ct = default);

    /// <summary>Takes items the ship used in space (a laid space mine) out of the hold; no station needed.</summary>
    Task<TransactionResult> UseItemsAsync(TransactionContext ctx, UseItemsRequest r, CancellationToken ct = default);

    /// <summary>Applies one conduct event to bounty and reputation through the conduct rules (queue C9); no station needed.</summary>
    Task<TransactionResult> RecordConductAsync(TransactionContext ctx, RecordConductRequest r, CancellationToken ct = default);

    /// <summary>
    /// Saves the ship's hull and position (last write wins). Not a currency transaction: no ledger or idempotency entry, but the
    /// same per-profile lock, compare-and-swap save and acknowledge-after-save rule apply.
    /// </summary>
    Task<ShipConditionResult> SaveShipConditionAsync(TransactionContext ctx, string profileId, ShipCondition ship, CancellationToken ct = default);

    /// <summary>Buys a hull the player does not own yet (one of each); the player keeps flying the current ship.</summary>
    Task<TransactionResult> BuyShipAsync(TransactionContext ctx, BuyShipRequest r, CancellationToken ct = default);

    /// <summary>Charges the destruction penalty once per destruction id and puts the active ship back at the spawn with a full hull.</summary>
    Task<TransactionResult> RecordShipDestroyedAsync(TransactionContext ctx, ShipDestroyedRequest r, CancellationToken ct = default);

    /// <summary>
    /// Makes an owned hull the active ship. The ship left behind is parked with its last saved condition and the chosen ship
    /// comes back exactly as it was parked, so switching never repairs a hull. Like ship saves, no ledger or idempotency entry.
    /// </summary>
    Task<ShipConditionResult> SelectShipAsync(TransactionContext ctx, string profileId, string hullId, CancellationToken ct = default);

    /// <summary>
    /// Records a hand-chosen team (RT-F053; null is the balanced militia rule) and removes every unit of <paramref name="wipedItemIds"/>
    /// from the hold in the same save (the original join event's WipeInv). Choosing the team the profile already has changes nothing,
    /// so a retry or a double press never wipes twice. When <paramref name="destination"/> is given, the join
    /// warp's ship condition (hull as flown, entry position) is saved in the same revision, so the team, the wipe and the position are all or nothing. No ledger or idempotency entry; the state itself is the idempotency.
    /// </summary>
    Task<ShipConditionResult> SelectTeamAsync(TransactionContext ctx, string profileId, int? team, IReadOnlyCollection<string> wipedItemIds, ShipCondition? destination = null, CancellationToken ct = default);
}
