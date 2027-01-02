using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;

namespace RogueTrader.Trading;

/// <summary>
/// One cargo item the station knows. <see cref="UnitWeight"/> is the raw ITM mass for original items. Buy/sell are whole
/// currency units; null means not offered (original resources have raw buy 0 and sell 0/-1: no shop trades them).
/// </summary>
public sealed record StationGood(string Id, string Name, long UnitWeight, long? Buy, long? Sell)
{
    /// <summary>ITM f[10]: whether a player may voluntarily drop the item (RT-F049). Recorded; the game has no voluntary drop yet.</summary>
    public bool Droppable { get; init; }
    /// <summary>ITM f[13] raw: a negative value caps the held quantity at its absolute value, 0 is unlimited (RT-F049).</summary>
    public int MaxAllowed { get; init; }
    /// <summary>Raw ITM f[8] exactly as parsed, before the effective <see cref="Buy"/> null mapping (RT-F013–RT-F019).</summary>
    public long RawBuy { get; init; }
    /// <summary>Raw ITM f[15] exactly as parsed, before the effective <see cref="Sell"/> null mapping; -1 is preserved, not interpreted (RT-F013–RT-F019).</summary>
    public long RawSell { get; init; }
    /// <summary>ITM f[20] held category (RECONSTRUCTED); 0 = none. Set only for categories 15, 16, 17, 20.</summary>
    public int HeldCategory { get; init; }
    /// <summary>CFG ExtendedLimit for <see cref="HeldCategory"/>; null = no category cap.</summary>
    public int? ExtendedLimit { get; init; }
}

/// <summary>
/// A Trading Outpost recipe (RT-F045), one ComputerProduct block of VEH id 404: every unit of <see cref="InputItemId"/> handed
/// in pays <see cref="CreditsPerUnit"/>. Every value is original. The emulator's ArenaComputer reads <see cref="InputQuantity"/>
/// -1 as "every unit of the input the pilot holds" and <see cref="OutputQuantity"/> -1 as "that many credit items", charges
/// <see cref="Cost"/>, and delivers a product whose <see cref="Time"/> is above 0 after Time x 10 ms. A credit item is a type 1
/// MultiItem, and its f[31] Cash (<see cref="CreditsPerUnit"/>) is paid per item (Player.applyMultiItem).
/// </summary>
public sealed record StationTrade(string Id, string Name, string InputItemId, string CreditItemId, string CreditName, long CreditsPerUnit, int Time)
{
    /// <summary>Raw f+2 Quantity; the only shape the Trading Posts implement is -1 (one credit item per unit handed in).</summary>
    public int OutputQuantity { get; init; } = -1;
    /// <summary>Raw f+6 PlayerItemNeededQuantity; the only shape the Trading Posts implement is -1 (all units held).</summary>
    public int InputQuantity { get; init; } = -1;
    /// <summary>Raw f+7 Cost in credits; the only shape the Trading Posts implement is 0.</summary>
    public long Cost { get; init; }
    /// <summary>How long the Trading Post works on the order: raw Time x 10 ms (the emulator's ArenaComputer).</summary>
    [JsonIgnore] public TimeSpan Duration => TimeSpan.FromMilliseconds(Math.Max(0, Time) * 10L);
}

/// <summary>
/// A public refinery recipe (RT-F044), one ComputerProduct block of VEH id 400: <see cref="InputItemId"/> becomes
/// <see cref="OutputItemId"/>. Every value is original. The emulator's ArenaComputer reads <see cref="InputQuantity"/> -1 as
/// "every unit of the input the pilot holds" and <see cref="OutputQuantity"/> -1 as "that many units x 1", charges
/// <see cref="Cost"/>, and delivers a product whose <see cref="Time"/> is above 0 after Time x 10 ms.
/// </summary>
public sealed record StationRefineRecipe(string Id, string Name, string InputItemId, string OutputItemId, int Time)
{
    /// <summary>Raw f+2 Quantity; the only shape the refinery implements is -1 (one output unit per input unit used).</summary>
    public int OutputQuantity { get; init; } = -1;
    /// <summary>Raw f+6 PlayerItemNeededQuantity; the only shape the refinery implements is -1 (all units held).</summary>
    public int InputQuantity { get; init; } = -1;
    /// <summary>Raw f+7 Cost in credits; the only shape the refinery implements is 0.</summary>
    public long Cost { get; init; }
    /// <summary>How long the refinery works on the order: raw Time x 10 ms (the emulator's ArenaComputer).</summary>
    [JsonIgnore] public TimeSpan Duration => TimeSpan.FromMilliseconds(Math.Max(0, Time) * 10L);
}

/// <summary>
/// The first refinery, which the ship docks at separately from the station (original refineries are their own sites), and
/// the recipes every refinery offers. Further refineries are <see cref="StationDefinition.Outposts"/> with the refine service.
/// </summary>
public sealed record RefineryDefinition(string StationId, string Name, float X, float Y, float DockRadius)
{
    public IReadOnlyList<StationRefineRecipe> Recipes { get; init; } = [];
    [JsonIgnore] public StationSite Site => new(StationId, X, Y, DockRadius);
}

/// <summary>The services a site offers (Steve, November 4, 2026: goods sell at the Trading Posts, ships repair at the Repair Docks).</summary>
public static class SiteServices
{
    /// <summary>A home station's store zone: upgrades, hulls and the hangar where the pilot changes ships.</summary>
    public const string Store = "store";
    /// <summary>A Trading Post: the Trading Outpost recipes and goods.</summary>
    public const string Trade = "trade";
    /// <summary>A Repair Dock: the repair rows.</summary>
    public const string Repair = "repair";
    /// <summary>A refinery: the refinery recipes (the main <see cref="StationDefinition.Refinery"/> and any refine outposts).</summary>
    public const string Refine = "refine";
    /// <summary>A manufactory a pilot built: it only makes its products.</summary>
    public const string Build = "build";

    public static bool IsKnown(string? service) => service is Store or Trade or Repair or Refine or Build;
}

/// <summary>
/// One more place the ship can dock at besides the main station (an original Trading Post, Repair Dock or team home station),
/// with the one service it offers. <see cref="LioRow"/> names the original LIO row it stands on (0 when hand-authored).
/// </summary>
public sealed record ServiceSite(string StationId, string Name, string Service, float X, float Y, float DockRadius)
{
    public int LioRow { get; init; }
    [JsonIgnore] public StationSite Site => new(StationId, X, Y, DockRadius);
}

/// <summary>
/// A Repair Dock service (RT-F047). <see cref="HullPoints"/> is restored on delivery, or the whole hull when
/// <see cref="RestoresFullHull"/> is set; a hull repair is refused at full hull. A service with <see cref="RemovesUpgrades"/>
/// restores nothing and takes off the first of those upgrades the pilot owns instead (Remove Armor), and is refused when none
/// is owned. Original services are VEH id 407 product blocks: the price is the block's Cost and the work takes Time x 10 ms.
/// </summary>
public sealed record StationRepair(string Id, string Name, long Price, float HullPoints, string? Source = null)
{
    /// <summary>Restores the flown ship to its maximum hull whatever that is (Full Repair, Steve's 500-credit repair, Nov 4 2026).</summary>
    public bool RestoresFullHull { get; init; }
    /// <summary>Raw Time of the VEH id 407 product block, in units of 10 ms; 0 is done at once.</summary>
    public int Time { get; init; }
    /// <summary>Upgrade ids this service takes off, first owned first (the original Remove Armor's input items); null for a hull repair.</summary>
    public IReadOnlyList<string>? RemovesUpgrades { get; init; }
    /// <summary>How long the dock works on the order: raw Time x 10 ms.</summary>
    [JsonIgnore] public TimeSpan Duration => TimeSpan.FromMilliseconds(Math.Max(0, Time) * 10L);
    /// <summary>True for a service that takes an upgrade off rather than restoring hull.</summary>
    [JsonIgnore] public bool RemovesUpgrade => RemovesUpgrades is { Count: > 0 };
}

/// <summary>
/// A hull the station sells (schema 6 owned ships). A player owns at most one of each; <see cref="Source"/> says where the
/// price comes from. <see cref="HullId"/> must name a ship definition the client can fly.
/// </summary>
public sealed record StationShip(string HullId, string Name, long Price, string? Source = null)
{
    /// <summary>The buyer must already own one of these hulls (the original same-race exchange rule); null means no requirement.</summary>
    public IReadOnlyList<string>? RequiresOneOf { get; init; }
}

/// <summary>
/// Effect of one upgrade, as fractions of the base ship value (0.1 = +10%) except <see cref="MaximumHull"/> (hull points),
/// <see cref="ExtraEnergy"/> and <see cref="ExtraEnergyPerSecond"/> (energy units). See <see cref="StationUpgrade.EffectBasis"/> for where each number comes from.
/// </summary>
public sealed record UpgradeEffect
{
    public float ForwardThrust { get; init; }
    public float MaximumSpeed { get; init; }
    /// <summary>Fraction of the Shift boost's top speed (original Vehicle Hyper Top Speed, ITM f[43] per mille).</summary>
    public float HyperMaximumSpeed { get; init; }
    public float RotationSpeed { get; init; }
    public float MaximumEnergy { get; init; }
    public float EnergyRegeneration { get; init; }
    /// <summary>Energy capacity added, in the hull's own energy units (original Extra Capacity, ITM f[33]).</summary>
    public float ExtraEnergy { get; init; }
    /// <summary>Energy recharge added per second (original Recharge Rate, ITM f[34], in the hull's tenths per second).</summary>
    public float ExtraEnergyPerSecond { get; init; }
    public float MaximumHull { get; init; }
    /// <summary>Protection against each hull damage type (armour, RT-F041); null for an upgrade that gives none.</summary>
    public RogueTrader.GameData.ShipArmor? Armor { get; init; }

    /// <summary>
    /// The hyperdrive ability an owned upgrade of this kind grants (RT-F054): <see cref="WarpAbility.CoreKind"/> for the HyperCore,
    /// <see cref="WarpAbility.JumpKind"/>, <see cref="WarpAbility.RecallKind"/>, <see cref="WarpAbility.BeaconKind"/>,
    /// <see cref="WarpAbility.ControlledKind"/> or <see cref="WarpAbility.GateKind"/> for the system. Null for every other upgrade.
    /// Abilities are keys, not numbers: they do not touch the ship's statistics and each one holds its own slot.
    /// </summary>
    public string? WarpAbility { get; init; }

    public static UpgradeEffect None { get; } = new();
}

/// <summary>
/// An upgrade module offered at the station. Name, price, family, held category and raw modifier block are original for
/// original rows; <see cref="Effect"/> is always NEW/provisional (RT-F048 effects are undecoded) and
/// <see cref="EffectBasis"/> says how it was derived.
/// </summary>
public sealed record StationUpgrade(string Id, string Name, long Price)
{
    public string Family { get; init; } = "";
    /// <summary>Raw ITM f[20]; upgrades sharing one are treated as one slot (only the best-priced owned one is active).</summary>
    public int HeldCategory { get; init; }
    public IReadOnlyList<int> RawModifiers { get; init; } = [];
    /// <summary>
    /// ITM f[15] resale price per module; null when the raw value is -1 (cannot be sold back). 0 is a legal 0-credit sale (every
    /// original armour row), as in the emulator (RT-F049).
    /// </summary>
    public long? Sell { get; init; }
    /// <summary>ITM f[10]: voluntary drop permission (RT-F049). Every original upgrade row is 0; recorded only.</summary>
    public bool Droppable { get; init; }
    /// <summary>ITM f[13] raw (-1 on every buyable original upgrade, so one of each; ownership is a set, which already enforces it).</summary>
    public int MaxAllowed { get; init; }
    public UpgradeEffect Effect { get; init; } = UpgradeEffect.None;
    public string EffectBasis { get; init; } = "";
    /// <summary>
    /// The hulls that can carry it (ITM f[5] skill logic, RECONSTRUCTED/NEW for upgrades: the emulator never applies utility
    /// fields; the reading follows the weapon precedent). Empty means unrestricted: armour and callers built without a hull
    /// catalog leave it empty.
    /// </summary>
    public IReadOnlyList<string> Hulls { get; init; } = [];
}

/// <summary>
/// A gun, bomb projector, missile launcher or defensive weapon a home store sells for the ship's one slot of its kind (RT-F033). Name, price, held category and hull rules are original. An owned
/// weapon is kept in the profile's upgrade set, like every other fitted item; <see cref="WeaponFitting"/> says which one a hull flies.
/// </summary>
public sealed record StationWeapon(string Id, string Name, long Price)
{
    /// <summary>Raw ITM f[20]; 5 is the gun slot, 6 the bomb slot, 9 the missile slot and 4 the defensive slot; each holds one weapon.</summary>
    public int HeldCategory { get; init; }
    /// <summary>The hulls that can carry it (ITM f[5] skill logic).</summary>
    public IReadOnlyList<string> Hulls { get; init; } = [];
    /// <summary>The hulls that come with it (VEH f[129] <c>addinv</c>); they carry it without buying it.</summary>
    public IReadOnlyList<string> StartsOn { get; init; } = [];
    /// <summary>The item in <see cref="StationDefinition.Ammunition"/> it uses up; null for a weapon that needs none.</summary>
    public string? AmmoItemId { get; init; }
    /// <summary>How many of them one shot uses (ITM f[32]); null for one. With fewer aboard the weapon cannot fire.</summary>
    public int? AmmoPerShot { get; init; }
    /// <summary>ITM f[15] resale price; null when the raw value is -1 (cannot be sold back).</summary>
    public long? Sell { get; init; }
    public string Source { get; init; } = "";
}

/// <summary>Ammunition the home stores sell for the guns that use it; each round is a cargo item that stays with the pilot on destruction.</summary>
/// <param name="MaxCarried">Most of these one hold carries.</param>
public sealed record StationAmmo(string Id, string Name, long UnitWeight, long Buy, long Sell, int MaxCarried)
{
    public string Source { get; init; } = "";
}

/// <summary>One "Build" product of a structure (a VEH ComputerProduct block with a fixed input): credits and items in, items out.</summary>
/// <param name="Time">Raw f+4 in units of 10 ms; 0 is made at once.</param>
public sealed record StationProduct(string Id, string Name, string InputItemId, int InputQuantity, long Cost, string OutputItemId, int OutputQuantity, int Time)
{
    [JsonIgnore] public TimeSpan Duration => TimeSpan.FromMilliseconds(Math.Max(0, Time) * 10L);
}

/// <summary>An item the home stores sell that only has to be in the hold (the Nanobot Control System); it stays with the pilot on destruction.</summary>
public sealed record StationTool(string Id, string Name, long UnitWeight, long Buy, long Sell, int MaxCarried)
{
    public string Source { get; init; } = "";
}

/// <summary>
/// A kit a pilot buys or has built and then uses in space to build a structure for the team (RT-F055, RT-F056), with what the structure
/// offers once it stands. A kit is a cargo item that stays with the pilot on destruction.
/// </summary>
/// <param name="Id">ITM id of the kit.</param>
/// <param name="Buy">Raw f[8]; 0 means no store sells it.</param>
/// <param name="MaxCarried">Most of these one hold carries (the magnitude of a negative f[13]).</param>
public sealed record StationStructure(string Id, string Name, long UnitWeight, long Buy, long Sell, int MaxCarried, PlayerStructureDefinition Structure)
{
    /// <summary>The service of a structure a ship can dock at (<see cref="SiteServices"/>); null for one that offers none.</summary>
    public string? Service { get; init; }
    /// <summary>How close a pilot must be to use it (CFG ComputerProduceRadius).</summary>
    public float DockRadius { get; init; }
    /// <summary>The recipes a trading structure buys goods for, with its own times.</summary>
    public IReadOnlyList<StationTrade> Trades { get; init; } = [];
    /// <summary>The services of a repairing structure at its own prices. A refining one offers the refineries' recipes unchanged.</summary>
    public IReadOnlyList<StationRepair> Repairs { get; init; } = [];
    public IReadOnlyList<StationProduct> Products { get; init; } = [];
    public string Source { get; init; } = "";

    /// <summary>Station id of every standing structure of this kind: price tables and ledgers name the kind, not the one structure.</summary>
    [JsonIgnore] public string SiteId => $"built_{Id}";
}

/// <summary>
/// Data-driven station offer for the testbed client: site, starting wallet, cargo rules, goods, Trading Outpost recipes,
/// repairs and upgrades. <c>data/stations/trading_outpost.json</c> is derived from the pinned original files by
/// <see cref="OriginalStationBuilder"/>; every value it does not take from them is listed in <see cref="NewValues"/>.
/// </summary>
public sealed class StationDefinition
{
    public required string StationId { get; init; }
    public required string Name { get; init; }
    public string EvidenceClassification { get; init; } = "NEW";
    public string Source { get; init; } = "";
    public IReadOnlyList<string> NewValues { get; init; } = [];
    public float X { get; init; }
    public float Y { get; init; }
    public float DockRadius { get; init; }
    public long StartingWallet { get; init; }
    public IReadOnlyList<StationGood> Goods { get; init; } = [];
    public IReadOnlyList<StationTrade> Trades { get; init; } = [];
    public IReadOnlyList<StationRepair> Repairs { get; init; } = [];
    public IReadOnlyList<StationUpgrade> Upgrades { get; init; } = [];
    /// <summary>Guns, bomb projectors, missile launchers and defensive weapons sold here (the weapon definitions are in data/weapons, listed by the ship roster).</summary>
    public IReadOnlyList<StationWeapon> Weapons { get; init; } = [];
    /// <summary>Ammunition for <see cref="Weapons"/>.</summary>
    public IReadOnlyList<StationAmmo> Ammunition { get; init; } = [];
    /// <summary>Space mines the home stores sell (RT-F038); each is also a cargo item that stays with the pilot on destruction.</summary>
    public IReadOnlyList<StationMunition> Munitions { get; init; } = [];
    /// <summary>Kits for structures pilots build (RT-F055).</summary>
    public IReadOnlyList<StationStructure> Structures { get; init; } = [];
    /// <summary>Items kits need in the hold (RT-F055).</summary>
    public IReadOnlyList<StationTool> Tools { get; init; } = [];
    /// <summary>The hyperdrive abilities of the implemented HyperDrive Systems rows (RT-F054); each names an upgrade of <see cref="Upgrades"/>.</summary>
    public IReadOnlyList<WarpAbility> WarpAbilities { get; init; } = [];
    /// <summary>Hulls sold here; null (absent from the JSON) sells none.</summary>
    public IReadOnlyList<StationShip>? Ships { get; init; }
    public IReadOnlyList<CollectibleSpawn> Collectibles { get; init; } = [];
    /// <summary>Optional refinery (queue M7 mining slice); null when the data has none.</summary>
    public RefineryDefinition? Refinery { get; init; }
    /// <summary>
    /// The Trading Posts, Repair Docks and other team stores. When there is no Trading Post (or no Repair Dock) the main station
    /// trades (or repairs) itself, as the single testbed station did.
    /// </summary>
    public IReadOnlyList<ServiceSite> Outposts { get; init; } = [];

    [JsonIgnore] public StationSite Site => new(StationId, X, Y, DockRadius);

    /// <summary>The main station, the refinery when present, and every outpost.</summary>
    [JsonIgnore]
    public IReadOnlyList<StationSite> Sites =>
        [Site, .. Refinery is { } refinery ? [refinery.Site] : Array.Empty<StationSite>(), .. Outposts.Select(o => o.Site)];

    /// <summary>Every dockable place with its service: the main station is a store, plus the refinery and the outposts.</summary>
    [JsonIgnore]
    public IReadOnlyList<ServiceSite> ServiceSites =>
    [
        new ServiceSite(StationId, Name, SiteServices.Store, X, Y, DockRadius),
        .. Refinery is { } refinery ? [new ServiceSite(refinery.StationId, refinery.Name, SiteServices.Refine, refinery.X, refinery.Y, refinery.DockRadius)] : Array.Empty<ServiceSite>(),
        .. Outposts,
    ];

    /// <summary>Sites that offer <paramref name="service"/>; trade and repair fall back to the main station when no outpost offers them.</summary>
    public IReadOnlyList<ServiceSite> SitesOffering(string service)
    {
        var sites = ServiceSites.Where(s => s.Service == service).ToArray();
        return sites.Length > 0 || service is not (SiteServices.Trade or SiteServices.Repair)
            ? sites
            : [ServiceSites[0]];
    }

    /// <summary>The site whose dock radius holds the ship, or null. Sites never overlap in the shipped data; the first listed wins.</summary>
    public ServiceSite? DockedAt(float shipX, float shipY) => ServiceSites.FirstOrDefault(s => Docking.IsDocked(s.Site, shipX, shipY));

    /// <summary>
    /// Cargo rules for the world and for the transaction core; both must use the same catalog. The weight cap belongs to the ship
    /// (<c>ShipDefinition.Cargo</c>), the item weights to the station's goods.
    /// </summary>
    public CargoCatalog CreateCargoCatalog(long cargoCapacity) =>
        new(cargoCapacity, Goods.Select(g => new CargoItemDefinition(g.Id, g.UnitWeight) { HeldCategory = g.HeldCategory, ExtendedLimit = g.ExtendedLimit })
            .Concat(Munitions.Select(m => new CargoItemDefinition(m.Id, m.UnitWeight) { MaxQuantity = m.MaxCarried, KeptOnDestruction = true }))
            .Concat(Ammunition.Select(a => new CargoItemDefinition(a.Id, a.UnitWeight) { MaxQuantity = a.MaxCarried, KeptOnDestruction = true }))
            .Concat(Structures.Select(s => new CargoItemDefinition(s.Id, s.UnitWeight) { MaxQuantity = s.MaxCarried, KeptOnDestruction = true }))
            .Concat(Tools.Select(t => new CargoItemDefinition(t.Id, t.UnitWeight) { MaxQuantity = t.MaxCarried, KeptOnDestruction = true })),
            Collectibles);

    /// <summary>Every mine the stores sell.</summary>
    [JsonIgnore] public IReadOnlyList<MineDefinition> Mines => Munitions.Select(m => m.Mine).ToArray();

    /// <summary>Every structure pilots can build, for the world.</summary>
    [JsonIgnore] public IReadOnlyList<PlayerStructureDefinition> PlayerStructures => Structures.Select(s => s.Structure).ToArray();

    /// <summary>The dockable sites among <paramref name="standing"/>: the built structures that offer a service.</summary>
    public IReadOnlyList<ServiceSite> BuiltSites(IEnumerable<DefenseSatelliteState> standing) => standing
        .Select(s => (State: s, Kit: s.IsBuilt ? Structures.FirstOrDefault(k => k.Structure.Kind.VehicleId == s.Kind.VehicleId) : null))
        .Where(s => s.Kit?.Service is not null)
        .Select(s => new ServiceSite(s.Kit!.SiteId, s.Kit.Structure.Kind.Name, s.Kit.Service!, s.State.Position.X, s.State.Position.Y, s.Kit.DockRadius)).ToArray();

    /// <summary>The kit behind a built site's station id, or null for any other site.</summary>
    public StationStructure? StructureAt(string? stationId) => Structures.FirstOrDefault(s => s.SiteId == stationId);

    /// <summary>The trade recipes a site offers: a built structure's own, otherwise the Trading Posts'.</summary>
    public IReadOnlyList<StationTrade> TradesAt(string? stationId) => StructureAt(stationId)?.Trades ?? Trades;

    /// <summary>The repair services a site offers: a built structure's own, otherwise the Repair Docks'.</summary>
    public IReadOnlyList<StationRepair> RepairsAt(string? stationId) => StructureAt(stationId)?.Repairs ?? Repairs;

    /// <summary>The mines a hull can lay, in ITM order.</summary>
    public IReadOnlyList<MineDefinition> MinesFor(string hullId) => Munitions.Where(m => m.Hulls.Contains(hullId)).Select(m => m.Mine).ToArray();

    /// <summary>Goods at their own prices; a Trading Outpost recipe is a sell price for its input item.</summary>
    /// <remarks>Goods and recipes are priced at the Trading Posts, repairs at the Repair Docks, upgrades and hulls at the stores.</remarks>
    public StationPriceTable CreatePriceTable()
    {
        string[] Ids(string service) => SitesOffering(service).Select(s => s.StationId).ToArray();
        var stores = Ids(SiteServices.Store);
        // Built structures price their services under the id of their kind; a ship is only docked there while one stands.
        string[] WithBuilt(string service) => [.. Ids(service), .. Structures.Where(s => s.Service == service).Select(s => s.SiteId)];
        // Duplicate upgrade/weapon ids are first-match in one order everywhere: weapons before upgrades, then
        // first within each list, as UpgradeRefusal and UpgradeResale use FirstOrDefault in that order.
        // Deduplicate on the raw entries before any price or sell filter and keep the first raw entry for the
        // id, so a station with a repeated id still builds its price table instead of refusing the whole
        // station. A first entry priced 0 (not buyable) or with a null sell (not sellable) therefore blocks
        // the later entries for that id, matching the first-match lookups. The price table itself still
        // refuses a repeated id when a caller adds prices directly.
        static IEnumerable<(string Id, long Price)> FirstRawBuyPrice(IEnumerable<(string Id, long Price, bool Offered)> entries)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (id, price, offered) in entries)
                if (seen.Add(id) && offered) yield return (id, price);
        }
        static IEnumerable<(string Id, long Price)> FirstRawSellPrice(IEnumerable<(string Id, long? Sell)> entries)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (id, sell) in entries)
                if (seen.Add(id) && sell is { } value) yield return (id, value);
        }
        var table = new StationPriceTable(WithBuilt(SiteServices.Trade), Goods.Select(g =>
                (g.Id, g.Buy, Trades.FirstOrDefault(t => t.InputItemId == g.Id) is { } trade ? trade.CreditsPerUnit : g.Sell)))
            .WithRepairPrices(Repairs.Select(r => (r.Id, r.Price)), Ids(SiteServices.Repair))
            .WithRepairRemovals(Repairs.Where(r => r.RemovesUpgrade).Select(r => (r.Id, RemovalOrder(r))), Ids(SiteServices.Repair))
            // A raw buy of 0 means "cannot be bought" (emulator: buyPrice == 0 returns), so a free upgrade is never offered.
            .WithUpgradePrices(FirstRawBuyPrice(Weapons.Select(w => (w.Id, w.Price, true))
                .Concat(Upgrades.Select(u => (u.Id, u.Price, u.Price > 0)))), stores)
            .WithUpgradeSellPrices(FirstRawSellPrice(Weapons.Select(w => (w.Id, w.Sell)).Concat(Upgrades.Select(u => (u.Id, u.Sell)))), stores)
            .WithMaxQuantities(Goods.Where(g => g.MaxAllowed != 0).Select(g => (g.Id, Math.Abs(g.MaxAllowed))))
            .WithItemPrices(Munitions.Select(m => (m.Id, (long?)m.Buy, (long?)m.Sell)).Concat(Ammunition.Select(a => (a.Id, (long?)a.Buy, (long?)a.Sell)))
                .Concat(Structures.Where(s => s.Buy > 0).Select(s => (s.Id, (long?)s.Buy, (long?)s.Sell)))
                .Concat(Tools.Select(t => (t.Id, (long?)t.Buy, (long?)t.Sell))), stores)
            .WithShipPrices((Ships ?? []).Select(h => (h.HullId, h.Price)), stores)
            .WithShipRequirements((Ships ?? []).Where(h => h.RequiresOneOf is { Count: > 0 }).Select(h => (h.HullId, (IReadOnlyCollection<string>)h.RequiresOneOf!)), stores)
            .WithRefineRecipes(Refinery is null ? [] : WithBuilt(SiteServices.Refine), Refinery?.Recipes.Select(r => (r.Id, r.InputItemId, r.OutputItemId)) ?? []);
        foreach (var dock in Structures.Where(s => s.Repairs.Count > 0))
            table.WithRepairPrices(dock.Repairs.Select(r => (r.Id, r.Price)), [dock.SiteId])
                .WithRepairRemovals(dock.Repairs.Where(r => r.RemovesUpgrade).Select(r => (r.Id, RemovalOrder(r))), [dock.SiteId]);
        foreach (var structure in Structures)
            table.WithProducts(structure.SiteId, structure.Products.Select(p => (p.Id, new ProductOffer(p.InputItemId, p.InputQuantity, p.Cost, p.OutputItemId, p.OutputQuantity, MaxCarried(p.OutputItemId)))));
        return table;
    }

    /// <summary>The most units of a kit, mine, tool or round one hold carries; null when there is no such limit.</summary>
    public int? MaxCarried(string itemId) =>
        Structures.FirstOrDefault(s => s.Id == itemId)?.MaxCarried ?? Ammunition.FirstOrDefault(a => a.Id == itemId)?.MaxCarried
        ?? Munitions.FirstOrDefault(m => m.Id == itemId)?.MaxCarried ?? Tools.FirstOrDefault(t => t.Id == itemId)?.MaxCarried;

    /// <summary>The repair service with this id, or null.</summary>
    public StationRepair? Repair(string repairId) => Repairs.FirstOrDefault(r => r.Id == repairId);

    /// <summary>The Trading Post recipe with this id, or null.</summary>
    public StationTrade? Trade(string tradeId) => Trades.FirstOrDefault(t => t.Id == tradeId);

    /// <summary>The refinery recipe with this id, or null.</summary>
    public StationRefineRecipe? RefineRecipe(string recipeId) => Refinery?.Recipes.FirstOrDefault(r => r.Id == recipeId);

    public long? SellPrice(string itemId) =>
        Trades.FirstOrDefault(t => t.InputItemId == itemId)?.CreditsPerUnit ?? Goods.FirstOrDefault(g => g.Id == itemId)?.Sell;

    public string NameOf(string itemId) =>
        Goods.FirstOrDefault(g => g.Id == itemId)?.Name
        ?? Munitions.FirstOrDefault(m => m.Id == itemId)?.Name
        ?? Ammunition.FirstOrDefault(a => a.Id == itemId)?.Name
        ?? Structures.FirstOrDefault(s => s.Id == itemId)?.Name
        ?? Tools.FirstOrDefault(t => t.Id == itemId)?.Name
        ?? Weapons.FirstOrDefault(w => w.Id == itemId)?.Name
        ?? Upgrades.FirstOrDefault(u => u.Id == itemId)?.Name
        ?? Repairs.FirstOrDefault(r => r.Id == itemId)?.Name
        ?? Refinery?.Recipes.FirstOrDefault(r => r.Id == itemId)?.Name
        ?? Ships?.FirstOrDefault(h => h.HullId == itemId)?.Name
        ?? itemId;

    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static StationDefinition FromJson(string json)
    {
        var definition = JsonSerializer.Deserialize<StationDefinition>(json, Json)
            ?? throw new InvalidDataException("Station definition is empty.");
        definition.Validate();
        return definition;
    }

    /// <summary>LF line endings on every OS, so the derived file and its oracle test match on Windows too (review R3-2).</summary>
    /// <summary>
    /// The upgrades a removal service can take off, active one first: the highest-priced (ties by id), the same rule as
    /// <see cref="UpgradeEffects.Active"/> for upgrades that share one held slot, which all the original armours do. Removing the first
    /// owned one therefore takes off the armour the pilot is flying with, not a cheaper one they also own.
    /// </summary>
    public IReadOnlyList<string> RemovalOrder(StationRepair repair)
    {
        ArgumentNullException.ThrowIfNull(repair);
        var price = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var upgrade in Upgrades)
            if (!price.ContainsKey(upgrade.Id)) price[upgrade.Id] = upgrade.Price; // duplicate ids: first entry wins
        return (repair.RemovesUpgrades ?? []).OrderByDescending(id => price.GetValueOrDefault(id)).ThenBy(id => id, StringComparer.Ordinal).ToList();
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json).ReplaceLineEndings("\n") + "\n";

    private void Validate()
    {
        if (string.IsNullOrEmpty(StationId)) throw new InvalidDataException("Station definition needs a stationId.");
        if (StartingWallet < 0) throw new InvalidDataException("startingWallet must not be negative.");
        if (Goods.Concat<object>(Repairs).Concat(Upgrades).Concat(Weapons).Concat(Trades).Concat(Ships ?? []).Any(x => x is null)) throw new InvalidDataException("Null station entry.");
        foreach (var repair in Repairs)
        {
            if (repair.Time < 0 || repair.Price < 0) throw new InvalidDataException($"Repair '{repair.Id}' needs a non-negative time and price.");
            if (repair.RemovesUpgrade)
            {
                if (repair.HullPoints != 0 || repair.RestoresFullHull || repair.RemovesUpgrades!.Any(string.IsNullOrEmpty))
                    throw new InvalidDataException($"Repair '{repair.Id}' removes upgrades, so it must restore no hull.");
                if (repair.RemovesUpgrades!.Any(id => Upgrades.All(u => u.Id != id)))
                    throw new InvalidDataException($"Repair '{repair.Id}' removes an upgrade the station does not know.");
            }
            else if (!float.IsFinite(repair.HullPoints) || repair.HullPoints <= 0)
                throw new InvalidDataException($"Repair '{repair.Id}' hullPoints must be positive.");
        }
        if (Repairs.GroupBy(r => r.Id).Any(g => g.Count() > 1)) throw new InvalidDataException("Two repairs share one id.");
        foreach (var trade in Trades)
        {
            if (Goods.All(g => g.Id != trade.InputItemId)) throw new InvalidDataException($"Trade '{trade.Id}' input '{trade.InputItemId}' is not a station good.");
            if (trade.CreditsPerUnit <= 0) throw new InvalidDataException($"Trade '{trade.Id}' must pay a positive amount.");
            // The sell core pays one credit item per unit handed in, for free: the pinned blocks' shape.
            if (trade.OutputQuantity != -1 || trade.InputQuantity != -1 || trade.Cost != 0 || trade.Time < 0)
                throw new InvalidDataException($"Trade '{trade.Id}' must use all units held, pay one credit item per unit, be free and take a non-negative time.");
        }
        if (Trades.GroupBy(t => t.InputItemId).Any(g => g.Count() > 1)) throw new InvalidDataException("Two trades share one input item.");
        if (Trades.GroupBy(t => t.Id).Any(g => g.Count() > 1)) throw new InvalidDataException("Two trades share one id.");
        if (Refinery is { } refinery)
        {
            if (refinery.StationId == StationId) throw new InvalidDataException("The refinery needs its own station id.");
            foreach (var recipe in refinery.Recipes)
            {
                if (recipe is null) throw new InvalidDataException("Null refinery recipe.");
                if (Goods.All(g => g.Id != recipe.InputItemId) || Goods.All(g => g.Id != recipe.OutputItemId) || recipe.InputItemId == recipe.OutputItemId)
                    throw new InvalidDataException($"Refinery recipe '{recipe.Id}' must turn one station good into another.");
                // The transaction core turns each input unit used into one output unit for free: the pinned blocks' shape.
                if (recipe.OutputQuantity != -1 || recipe.InputQuantity != -1 || recipe.Cost != 0 || recipe.Time < 0)
                    throw new InvalidDataException($"Refinery recipe '{recipe.Id}' must use all units held, make one per unit, be free and take a non-negative time.");
            }
            if (refinery.Recipes.GroupBy(r => r.Id).Any(g => g.Count() > 1)) throw new InvalidDataException("Two refinery recipes share one id.");
            _ = refinery.Site;
        }
        foreach (var outpost in Outposts)
        {
            if (outpost is null || string.IsNullOrEmpty(outpost.StationId)) throw new InvalidDataException("An outpost needs a station id.");
            if (!SiteServices.IsKnown(outpost.Service))
                throw new InvalidDataException($"Outpost '{outpost.StationId}' offers an unknown service '{outpost.Service}'.");
            if (outpost.Service == SiteServices.Refine && Refinery is null)
                throw new InvalidDataException($"Refine outpost '{outpost.StationId}' needs the refinery's recipes.");
        }
        var cargo = CreateCargoCatalog(long.MaxValue);
        _ = new StationDirectory(Sites); // duplicate ids, positions and radii
        foreach (var munition in Munitions)
        {
            if (munition is null || munition.Mine is null) throw new InvalidDataException("A munition needs its mine.");
            if (Goods.Any(g => g.Id == munition.Id)) throw new InvalidDataException($"Munition '{munition.Id}' is also a station good.");
            if (munition.Mine.ItemId != munition.Id) throw new InvalidDataException($"Munition '{munition.Id}' lays a mine that uses '{munition.Mine.ItemId}'.");
            if (munition.MaxCarried < 1 || munition.Buy < 0 || munition.Sell < 0) throw new InvalidDataException($"Munition '{munition.Id}' needs a carry limit and prices.");
            if (munition.Hulls is not { Count: > 0 }) throw new InvalidDataException($"No hull can lay munition '{munition.Id}'.");
            try { munition.Mine.Validate(); }
            catch (ArgumentException e) { throw new InvalidDataException(e.Message, e); }
        }
        foreach (var kit in Structures)
        {
            if (kit?.Structure is null || kit.Structure.ItemId != kit.Id) throw new InvalidDataException($"Structure kit '{kit?.Id}' needs the structure it builds.");
            try { kit.Structure.Validate(); }
            catch (ArgumentException e) { throw new InvalidDataException(e.Message, e); }
            if (kit.MaxCarried < 1 || kit.Buy < 0 || kit.Sell < 0) throw new InvalidDataException($"Structure kit '{kit.Id}' needs a carry limit and prices.");
            if (kit.Service is { } service && !SiteServices.IsKnown(service)) throw new InvalidDataException($"Structure kit '{kit.Id}' offers an unknown service '{service}'.");
            // The trades differ from the Trading Posts' only in their time, so both sell through one price.
            if (kit.Trades.Any(t => Trade(t.Id) is not { } post || t with { Time = post.Time } != post))
                throw new InvalidDataException($"Structure kit '{kit.Id}' has a trade the Trading Posts do not offer.");
            if (kit.Repairs.Any(r => Repair(r.Id) is not { } same || r.Price < 0 || r.Time != same.Time || r.HullPoints != same.HullPoints || r.RemovesUpgrade != same.RemovesUpgrade))
                throw new InvalidDataException($"Structure kit '{kit.Id}' has a repair the Repair Docks do not offer.");
            if ((kit.Trades.Count > 0) != (kit.Service == SiteServices.Trade) || (kit.Repairs.Count > 0) != (kit.Service == SiteServices.Repair)
                || kit.Service == SiteServices.Refine && Refinery is null || kit.Service == SiteServices.Build && kit.Products.Count == 0 || kit.Service == SiteServices.Store)
                throw new InvalidDataException($"Structure kit '{kit.Id}' must offer what its service '{kit.Service}' needs.");
            if (kit.Service is null ? kit.Products.Count > 0 : Sites.Any(s => s.StationId == kit.SiteId))
                throw new InvalidDataException($"Structure kit '{kit.Id}' needs a service and its own site id.");
            if (kit.Structure.RequiredItemId is { } tool && Tools.All(t => t.Id != tool)) throw new InvalidDataException($"Structure kit '{kit.Id}' needs '{tool}', which no store sells.");
            if (kit.Service is not null) _ = new StationSite(kit.SiteId, 0, 0, kit.DockRadius);
        }
        foreach (var product in Structures.SelectMany(s => s.Products))
            if (!cargo.IsKnown(product.InputItemId) || !cargo.IsKnown(product.OutputItemId))
                throw new InvalidDataException($"Product '{product.Id}' uses or makes an item the station does not know.");
        foreach (var upgrade in Upgrades)
            if (upgrade.Effect is null) throw new InvalidDataException($"Upgrade '{upgrade.Id}' has no effect entry.");
        foreach (var ammo in Ammunition)
            if (ammo is null || ammo.MaxCarried < 1 || ammo.Buy < 0 || ammo.Sell < 0)
                throw new InvalidDataException($"Ammunition '{ammo?.Id}' needs a carry limit and prices.");
        foreach (var weapon in Weapons)
            if (weapon.AmmoItemId is { } needed && Ammunition.All(a => a.Id != needed))
                throw new InvalidDataException($"Weapon '{weapon.Id}' uses ammunition '{needed}', which the stores do not sell.");
        foreach (var weapon in Weapons)
            if (weapon.AmmoPerShot is { } rounds && (rounds < 1 || weapon.AmmoItemId is null))
                throw new InvalidDataException($"Weapon '{weapon.Id}' has a round count without ammunition, or one below 1.");
        foreach (var weapon in Weapons)
            if (weapon.Hulls is not { Count: > 0 } || weapon.StartsOn is null || !weapon.StartsOn.All(weapon.Hulls.Contains))
                throw new InvalidDataException($"Weapon '{weapon.Id}' must name the hulls that can carry it, including the ones that start with it.");
        // Constructing the site, catalog and table runs their own checks (radius, weights, duplicates, negative prices).
        _ = Site;
        _ = CreatePriceTable();
    }
}
