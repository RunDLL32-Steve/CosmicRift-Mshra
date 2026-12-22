namespace RogueTrader.Trading;

/// <summary>
/// Which weapon a hull flies in its gun slot and its bomb slot (RT-F033: CFG [HeldCategory] Limit5=1 and Limit6=1). A pilot owns weapons the way they own upgrades, and the
/// NEW rule is the same one: in each slot the highest-priced weapon the pilot owns and the hull can carry is fitted, and the gun the hull comes with
/// counts as owned. On a tie the hull's own gun stays. A weapon that needs ammunition is passed over while the pilot carries none
/// (NEW), so a pilot who runs out falls back to a gun that fires.
/// </summary>
public static class WeaponFitting
{
    public const int GunSlot = 5, BombSlot = 6;

    /// <summary>
    /// The weapon in <paramref name="slot"/>; null when the slot is empty or holds a starting gun no store sells (the legacy
    /// Interceptor's).
    /// </summary>
    /// <param name="carried">The pilot's items; null fits a weapon as if its ammunition were aboard.</param>
    public static StationWeapon? Fitted(StationDefinition station, string hullId, IEnumerable<string> owned, int slot,
        IReadOnlyDictionary<string, int>? carried = null)
    {
        ArgumentNullException.ThrowIfNull(station);
        ArgumentNullException.ThrowIfNull(hullId);
        ArgumentNullException.ThrowIfNull(owned);
        var set = owned.ToHashSet(StringComparer.Ordinal);
        return station.Weapons
            .Where(w => w.HeldCategory == slot && w.Hulls.Contains(hullId) && (set.Contains(w.Id) || w.StartsOn.Contains(hullId))
                && (w.AmmoItemId is not { } ammo || carried is null || carried.GetValueOrDefault(ammo) > 0))
            .OrderByDescending(w => w.Price).ThenByDescending(w => w.StartsOn.Contains(hullId)).ThenBy(w => w.Id, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
