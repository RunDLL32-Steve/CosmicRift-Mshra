using RogueTrader.GameData;

namespace RogueTrader.Trading;

/// <summary>
/// Applies owned upgrades to a ship definition (RT-F048: original UtilityItem fields, NEW unit readings listed per upgrade). Upgrades sharing a held
/// category (raw ITM f[20]) occupy one slot (hyperdrive abilities, RT-F054, are keys and hold one each), so only the highest-priced owned one per category is active. Fractions add to 1
/// and multiply the base value; the result never drops below 10% of the base, hull bonuses add points, and armour protection adds type by type.
/// </summary>
public static class UpgradeEffects
{
    private const float Floor = 0.1f;

    public static IReadOnlyList<StationUpgrade> Active(StationDefinition station, IEnumerable<string> owned)
    {
        ArgumentNullException.ThrowIfNull(station);
        ArgumentNullException.ThrowIfNull(owned);
        var set = owned.ToHashSet(StringComparer.Ordinal);
        // Duplicate ids are first-match, like CreatePriceTable and UpgradeRefusal: keep the first
        // raw entry per id before the per-category best-price pick, or a later duplicate could win.
        return station.Upgrades.Where(u => set.Contains(u.Id))
            .GroupBy(u => u.Id, StringComparer.Ordinal).Select(g => g.First())
            .GroupBy(u => u.HeldCategory == 0 || u.Effect.WarpAbility is not null ? "id:" + u.Id : "cat:" + u.HeldCategory)
            .Select(g => g.OrderByDescending(u => u.Price).ThenBy(u => u.Id, StringComparer.Ordinal).First())
            .OrderBy(u => u.Id, StringComparer.Ordinal)
            .ToList();
    }

    public static ShipDefinition Apply(ShipDefinition ship, StationDefinition station, IEnumerable<string> owned)
    {
        ArgumentNullException.ThrowIfNull(ship);
        var active = Active(station, owned);
        if (active.Count == 0) return ship;
        float Sum(Func<UpgradeEffect, float> pick) => active.Sum(u => pick(u.Effect));
        static float Scale(float value, float fraction) => value * MathF.Max(Floor, 1 + fraction);
        ShipPhysics Physics(ShipPhysics physics) => physics with
        {
            ForwardThrust = Scale(physics.ForwardThrust, Sum(e => e.ForwardThrust)),
            // Engine upgrades raise reverse thrust too: the original reverse value is "same as forward" (BackwardThrust -1, owner
            // decision 2026-11-02), so it follows the upgraded forward thrust.
            ReverseThrust = Scale(physics.ReverseThrust, Sum(e => e.ForwardThrust)),
            // Strafe thrust stays the hull's own: it is a separate VEH field, and no source ties the engine item to it (NEW).
            MaximumSpeed = Scale(physics.MaximumSpeed, Sum(e => e.MaximumSpeed)),
            RotationSpeed = Scale(physics.RotationSpeed, Sum(e => e.RotationSpeed)),
        };
        // The Shift boost's top speed takes the original Vehicle Hyper Top Speed (f[43]), so the AfterBurners raise only the boost.
        // Its thrust follows Vehicle Thrust (f[44]) like forward flight: the utility item has no separate hyper thrust (NEW).
        ShipHyper? Hyper(ShipHyper? hyper) => hyper is null ? null : hyper with
        {
            ForwardThrust = Scale(hyper.ForwardThrust, Sum(e => e.ForwardThrust)),
            ReverseThrust = Scale(hyper.ReverseThrust, Sum(e => e.ForwardThrust)),
            MaximumSpeed = Scale(hyper.MaximumSpeed, Sum(e => e.HyperMaximumSpeed)),
        };
        return ship with
        {
            Physics = Physics(ship.Physics),
            Hyper = Hyper(ship.Hyper),
            // Dock and trade-zone flight scales with the same fractions (NEW, like every upgrade effect), so an upgrade helps
            // everywhere and a dock never lets an upgraded ship fly faster than it does in open space.
            Terrains = ship.Terrains?.Select(t => t with { Physics = Physics(t.Physics), Hyper = Hyper(t.Hyper) }).ToList(),
            Reactor = ship.Reactor with
            {
                // Original Extra Capacity and Recharge Rate add in the hull's own energy units (ITM f[33], f[34] / 10 per second).
                MaximumEnergy = MathF.Max(Floor * ship.Reactor.MaximumEnergy, Scale(ship.Reactor.MaximumEnergy, Sum(e => e.MaximumEnergy)) + Sum(e => e.ExtraEnergy)),
                EnergyRegenerationPerSecond = MathF.Max(Floor * ship.Reactor.EnergyRegenerationPerSecond,
                    Scale(ship.Reactor.EnergyRegenerationPerSecond, Sum(e => e.EnergyRegeneration)) + Sum(e => e.ExtraEnergyPerSecond)),
            },
            Defense = ship.Defense with
            {
                MaximumHull = ship.Defense.MaximumHull + Sum(e => e.MaximumHull),
                // Armour adds to the hull's own protection (NEW: every pinned hull's VEH armour, f[9..32], is 0, so the two never meet).
                Armor = active.Aggregate(ship.Defense.Armor, (armor, u) => ShipArmor.Combine(armor, u.Effect.Armor)),
            },
        };
    }
}
