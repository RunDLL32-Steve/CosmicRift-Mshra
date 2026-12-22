namespace RogueTrader.Trading;

/// <summary>
/// Which gun a hull flies (RT-F033: one gun slot, CFG [HeldCategory] Limit5=1). A pilot owns guns the way they own upgrades, and the
/// NEW rule is the same one: the highest-priced gun the pilot owns and the hull can carry is fitted, and the gun the hull comes with
/// counts as owned. On a tie the hull's own gun stays.
/// </summary>
public static class WeaponFitting
{
    /// <summary>The fitted gun, or null when the hull flies a starting gun no store sells (the legacy Interceptor's).</summary>
    public static StationWeapon? Fitted(StationDefinition station, string hullId, IEnumerable<string> owned)
    {
        ArgumentNullException.ThrowIfNull(station);
        ArgumentNullException.ThrowIfNull(hullId);
        ArgumentNullException.ThrowIfNull(owned);
        var set = owned.ToHashSet(StringComparer.Ordinal);
        return station.Weapons
            .Where(w => w.Hulls.Contains(hullId) && (set.Contains(w.Id) || w.StartsOn.Contains(hullId)))
            .OrderByDescending(w => w.Price).ThenByDescending(w => w.StartsOn.Contains(hullId)).ThenBy(w => w.Id, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
