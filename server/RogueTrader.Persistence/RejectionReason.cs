namespace RogueTrader.Persistence;

public enum RejectionReason
{
    None, InvalidRequest, IdentityMismatch, ProfileNotOpen, TransactionIdReused, StationAccessDenied,
    NotForSale, InvalidPrice, InsufficientInventory, InsufficientFunds, UpgradeAlreadyOwned, CargoCapacityExceeded,
    ArithmeticOverflow, PersistenceConflict, PersistenceFailed,
    /// <summary>Refused by the station session before the core: the ship is at full hull or destroyed (queue M8 review R1-1).</summary>
    NothingToRepair,
    /// <summary>Refused by the station session: the upgrade has no implemented effect yet (review R2-1).</summary>
    UpgradeHasNoEffect,
    /// <summary>Refused by the station session: an owned upgrade already holds the slot and would stay active (review R2-1).</summary>
    UpgradeSlotHeld,
    /// <summary>The conduct rules do not define the event, the count is out of range, or no rules are configured (queue C9).</summary>
    UnknownConductEvent,
    /// <summary>The conduct event would change nothing (every value already at its bound), so nothing is saved or recorded (queue C9).</summary>
    NoConductChange,
    /// <summary>The player already owns this hull; a player owns at most one of each (Steve, Nov 3 2026).</summary>
    ShipAlreadyOwned,
    /// <summary>The player does not own this hull, so it cannot be selected.</summary>
    ShipNotOwned,
    /// <summary>The destroyed hull is not the ship the player is flying, so no penalty is taken.</summary>
    ShipNotActive,
    /// <summary>The hull can only be bought by a player who already owns one of the hulls it requires (original same-race rule).</summary>
    ShipRequirementNotMet,
    /// <summary>The refinery is still working on an order (CFG ComputerProduceInParallel=0, emulator "object is busy").</summary>
    SiteBusy,
    /// <summary>The purchase would take the held quantity past the item's ITM f[13] maximum (emulator ScriptArena.handlePlayerShop; RT-F049).</summary>
    MaxAllowedExceeded,
    /// <summary>The player has not installed this upgrade, so there is nothing to sell back (RT-F049).</summary>
    UpgradeNotOwned,
    /// <summary>The upgrade has no resale price here: ITM f[15] is -1, or the store does not take it (RT-F049).</summary>
    UpgradeNotSellable,
    /// <summary>Refused by the station session: the ship being flown cannot carry that weapon (original skill logic).</summary>
    WeaponNotForHull,
}
