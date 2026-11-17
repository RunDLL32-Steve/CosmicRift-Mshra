namespace RogueTrader.Persistence;

/// <summary>Authoritative prices; false means not traded here. Called once per transaction, inside the profile lock.</summary>
public interface IPriceSource
{
    bool TryGetBuyUnitPrice(string stationId, string itemId, out long unitPrice);
    bool TryGetSellUnitPrice(string stationId, string itemId, out long unitPrice);
    bool TryGetUpgradePrice(string stationId, string upgradeId, out long price);

    /// <summary>Price of one repair service; false means the service is not offered here. Not offered unless a source overrides it.</summary>
    bool TryGetRepairPrice(string stationId, string repairId, out long price)
    {
        price = 0;
        return false;
    }

    /// <summary>
    /// Upgrades a repair service takes off (RT-F047 Remove Armor, the original UpgradeItem 41): the core removes the first of
    /// <paramref name="upgradeIds"/> the pilot owns and refuses the repair when none is owned. False means the repair removes
    /// nothing, which is the default.
    /// </summary>
    bool TryGetRepairRemovals(string stationId, string repairId, out IReadOnlyList<string> upgradeIds)
    {
        upgradeIds = [];
        return false;
    }

    /// <summary>Input and output item of one refinery recipe; false means the recipe is not offered here. Not offered unless a source overrides it.</summary>
    bool TryGetRefineRecipe(string stationId, string recipeId, out string inputItemId, out string outputItemId)
    {
        inputItemId = outputItemId = "";
        return false;
    }

    /// <summary>Price of one hull at this station (schema 6); false means the hull is not sold here. Not sold unless a source overrides it.</summary>
    bool TryGetShipPrice(string stationId, string hullId, out long price)
    {
        price = 0;
        return false;
    }

    /// <summary>Hulls of which the buyer must already own one to buy this hull here; false means no requirement.</summary>
    bool TryGetShipRequirement(string stationId, string hullId, out IReadOnlyCollection<string> requiresOneOf)
    {
        requiresOneOf = [];
        return false;
    }
}
