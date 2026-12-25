namespace RogueTrader.Trading;

/// <summary>
/// Which weapon a hull flies in its gun, bomb, missile and defensive slot (RT-F033: CFG [HeldCategory] Limit5=1, Limit6=1, Limit9=1 and Limit4=1). A pilot owns weapons the way they own upgrades, and the
/// NEW rule is the same one: in each slot the highest-priced weapon the pilot has bought and the hull can carry is fitted. The gun the hull comes
/// with is flown only when no bought one can be: in the original a ship holds one gun, so buying another is choosing it, also when it costs
/// no more (the Laser Cannon, and the Moltor Cannon on the Grazi hulls that start with the D-Cannon). A weapon that needs ammunition is passed over while the pilot carries too little for one shot
/// (NEW), so a pilot who runs out falls back to a gun that fires.
/// </summary>
public static class WeaponFitting
{
    public const int GunSlot = 5, BombSlot = 6, MissileSlot = 9, DefenseSlot = 4;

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
                && (w.AmmoItemId is not { } ammo || carried is null || carried.GetValueOrDefault(ammo) >= (w.AmmoPerShot ?? 1)))
            .OrderBy(w => w.StartsOn.Contains(hullId)).ThenByDescending(w => w.Price).ThenBy(w => w.Id, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
