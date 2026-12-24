using System.Globalization;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;

namespace RogueTrader.Trading;

/// <summary>The unscaled ITM buy (f[8]) and sell (f[15]) fields of one original item; sentinels stay raw.</summary>
public sealed record RawItemPrice(string ItemId, int RawBuy, int RawSell);

/// <summary>
/// Price source for stations. Unit prices are whole currency units; the unit and scaling of the original credit fields are
/// unvalidated (RT-F045/RT-F049), so original values are used raw.
/// </summary>
public sealed class StationPriceTable : IPriceSource
{
    private readonly string[] _stationIds;
    private readonly Dictionary<(string Station, string Item), long> _buy = new();
    private readonly Dictionary<(string Station, string Item), long> _sell = new();
    private readonly Dictionary<(string Station, string Upgrade), long> _upgrade = new();
    private readonly Dictionary<(string Station, string Upgrade), long> _upgradeSell = new();
    private readonly Dictionary<string, int> _maxQuantity = new();
    private readonly Dictionary<(string Station, string Repair), long> _repair = new();
    private readonly Dictionary<(string Station, string Repair), string[]> _repairRemovals = new();
    private readonly Dictionary<(string Station, string Hull), long> _ship = new();
    private readonly Dictionary<(string Station, string Hull), IReadOnlyCollection<string>> _shipRequirement = new();
    private readonly Dictionary<(string Station, string Recipe), (string Input, string Output)> _refine = new();
    private readonly Dictionary<(string Station, string Product), ProductOffer> _products = new();

    /// <summary>
    /// The original ITM categories that hold installable upgrade modules (RT-F048). The catalog names five groups here, not six:
    /// the "six equipment upgrades" of master M2 is a NEW count that the original data does not confirm.
    /// </summary>
    public static readonly IReadOnlyList<string> OriginalUpgradeCategories =
        [.. OriginalUpgrade.Families, "Hull Armor"];

    /// <summary>Explicit prices (NEW fixtures or hand-authored data). Absent entries are not traded.</summary>
    public StationPriceTable(string stationId, IEnumerable<(string ItemId, long? Buy, long? Sell)> prices)
        : this(new[] { stationId }, prices) { }

    public StationPriceTable(IEnumerable<string> stationIds, IEnumerable<(string ItemId, long? Buy, long? Sell)> prices)
    {
        ArgumentNullException.ThrowIfNull(stationIds);
        ArgumentNullException.ThrowIfNull(prices);
        var stations = stationIds.ToArray();
        _stationIds = stations;
        if (stations.Any(string.IsNullOrEmpty))
            throw new ArgumentException("A station needs an id.", nameof(stationIds));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (item, buy, sell) in prices.ToArray())
        {
            if (string.IsNullOrEmpty(item))
                throw new ArgumentException("A price needs an item id.", nameof(prices));
            // A repeated item would silently overwrite (or half-merge) an earlier price: refuse it instead.
            if (!seen.Add(item))
                throw new ArgumentException($"Duplicate price entry for '{item}'.", nameof(prices));
            if (buy < 0 || sell < 0)
                throw new ArgumentException($"Negative price for '{item}'.", nameof(prices));
            foreach (var station in stations)
            {
                if (buy is { } b) _buy[(station, item)] = b;
                if (sell is { } s) _sell[(station, item)] = s;
            }
        }
    }

    /// <summary>
    /// Provisional binding of the original ITM catalog (Rogue_mp.itm): item id = decimal ITM id. An item is buyable when the raw
    /// buy field is greater than zero and sellable when the raw sell field is greater than zero. The raw sell value -1 (34 rows,
    /// all with buy 0; RT-F049) and a raw 0 are treated as "not traded" in this provisional rule only; the native meaning of -1
    /// is unvalidated and the raw values stay available through <see cref="RawPrices"/>. Making every listed item available at
    /// every station is NEW/provisional: the original station inventories are unresolved (the RT-F045 trading posts are
    /// credit-recipe stations, not shops).
    /// </summary>
    public static StationPriceTable FromOriginalItems(IEnumerable<string> stationIds, OriginalItemCatalog items)
    {
        ArgumentNullException.ThrowIfNull(items);
        static string Key(OriginalItem i) => i.Id.ToString(CultureInfo.InvariantCulture);
        var table = new StationPriceTable(stationIds, items.Items.Select(i =>
            (Key(i), i.Buy.Value > 0 ? (long?)i.Buy.Value : null, i.Sell.Value > 0 ? (long?)i.Sell.Value : null)));
        // Upgrade modules are priced at their raw buy field (f[8] > 0), id = decimal ITM id. Exclusivity, slots and effects are undecoded.
        foreach (var i in items.Items)
            if (OriginalUpgradeCategories.Contains(i.Category) && i.Buy.Value > 0)
                foreach (var station in table._stationIds)
                    table._upgrade[(station, Key(i))] = i.Buy.Value;
        // Resale (RT-F049, emulator ScriptArena.handlePlayerShop): raw f[15] -1 cannot be sold, anything else pays f[15] per unit,
        // so 0 is a legal 0-credit sale. Offered for installed upgrades and armour only; cargo keeps the stricter "> 0" rule above.
        foreach (var i in items.Items)
        {
            if (OriginalUpgradeCategories.Contains(i.Category) && i.Sell.Value >= 0)
                foreach (var station in table._stationIds)
                    table._upgradeSell[(station, Key(i))] = i.Sell.Value;
            if (i.MaxAllowed.Value != 0) table._maxQuantity[Key(i)] = Math.Abs(i.MaxAllowed.Value);
        }
        table.RawPrices = items.Items.Select(i => new RawItemPrice(Key(i), i.Buy.Value, i.Sell.Value)).ToArray();
        return table;
    }

    /// <summary>Unmodified source buy/sell fields (empty for explicitly authored tables).</summary>
    public IReadOnlyList<RawItemPrice> RawPrices { get; private set; } = Array.Empty<RawItemPrice>();

    public bool TryGetBuyUnitPrice(string stationId, string itemId, out long unitPrice) =>
        _buy.TryGetValue((stationId, itemId), out unitPrice);

    public bool TryGetSellUnitPrice(string stationId, string itemId, out long unitPrice) =>
        _sell.TryGetValue((stationId, itemId), out unitPrice);

    public bool TryGetUpgradePrice(string stationId, string upgradeId, out long price) =>
        _upgrade.TryGetValue((stationId, upgradeId), out price);

    public bool TryGetUpgradeSellPrice(string stationId, string upgradeId, out long price) =>
        _upgradeSell.TryGetValue((stationId, upgradeId), out price);

    public bool TryGetMaxQuantity(string itemId, out int maxQuantity) =>
        _maxQuantity.TryGetValue(itemId, out maxQuantity);

    /// <summary>
    /// Adds explicit resale prices for installed upgrades (NEW fixtures or hand-authored data; 0 is a legal 0-credit sale, an
    /// absent id cannot be sold back). A repeated id is refused. Returns this table.
    /// </summary>
    public StationPriceTable WithUpgradeSellPrices(IEnumerable<(string UpgradeId, long Price)> prices, IEnumerable<string>? at = null) =>
        AddPrices(prices, _upgradeSell, "upgrade resale", at);

    /// <summary>Adds per-item holding caps (|ITM f[13]|); an entry must be positive and a repeated item is refused. Returns this table.</summary>
    public StationPriceTable WithMaxQuantities(IEnumerable<(string ItemId, int Max)> limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        var batch = limits.ToArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (item, max) in batch)
            if (string.IsNullOrEmpty(item) || max <= 0 || !seen.Add(item) || _maxQuantity.ContainsKey(item))
                throw new ArgumentException($"Invalid or duplicate holding cap for '{item}'.", nameof(limits));
        foreach (var (item, max) in batch) _maxQuantity[item] = max;
        return this;
    }

    public bool TryGetShipPrice(string stationId, string hullId, out long price) =>
        _ship.TryGetValue((stationId, hullId), out price);

    public bool TryGetShipRequirement(string stationId, string hullId, out IReadOnlyCollection<string> requiresOneOf)
    {
        var found = _shipRequirement.TryGetValue((stationId, hullId), out var hulls);
        requiresOneOf = hulls ?? [];
        return found;
    }

    /// <summary>Adds "must own one of" hull requirements at every station of this table; a repeated or empty entry is refused.</summary>
    public StationPriceTable WithShipRequirements(IEnumerable<(string HullId, IReadOnlyCollection<string> RequiresOneOf)> requirements,
        IEnumerable<string>? at = null)
    {
        ArgumentNullException.ThrowIfNull(requirements);
        var batch = requirements.ToArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (hull, anyOf) in batch)
            if (string.IsNullOrEmpty(hull) || anyOf is null || anyOf.Count == 0 || anyOf.Any(string.IsNullOrEmpty) || !seen.Add(hull))
                throw new ArgumentException($"Invalid or duplicate ship requirement for '{hull}'.", nameof(requirements));
        var stations = Stations(at);
        foreach (var (hull, anyOf) in batch)
            foreach (var station in stations)
                _shipRequirement[(station, hull)] = anyOf.ToArray();
        return this;
    }

    public bool TryGetRepairPrice(string stationId, string repairId, out long price) =>
        _repair.TryGetValue((stationId, repairId), out price);

    public bool TryGetRepairRemovals(string stationId, string repairId, out IReadOnlyList<string> upgradeIds)
    {
        var found = _repairRemovals.TryGetValue((stationId, repairId), out var ids);
        upgradeIds = found ? ids! : [];
        return found;
    }

    /// <summary>Repairs that take an owned upgrade off instead of restoring hull (RT-F047 Remove Armor). Returns this table.</summary>
    public StationPriceTable WithRepairRemovals(IEnumerable<(string RepairId, IReadOnlyList<string> UpgradeIds)> removals, IEnumerable<string>? at = null)
    {
        ArgumentNullException.ThrowIfNull(removals);
        var batch = removals.ToArray();
        foreach (var (repair, ids) in batch)
            if (string.IsNullOrEmpty(repair) || ids is null || ids.Count == 0 || ids.Any(string.IsNullOrEmpty))
                throw new ArgumentException($"Invalid repair removal for '{repair}'.", nameof(removals));
        var stations = Stations(at);
        foreach (var (repair, ids) in batch)
            foreach (var station in stations)
                _repairRemovals[(station, repair)] = ids.ToArray();
        return this;
    }

    public bool TryGetRefineRecipe(string stationId, string recipeId, out string inputItemId, out string outputItemId)
    {
        var found = _refine.TryGetValue((stationId, recipeId), out var recipe);
        (inputItemId, outputItemId) = found ? recipe : ("", "");
        return found;
    }

    /// <summary>Adds the same refinery recipes at each of <paramref name="refineryIds"/> (every original refinery offers all three). Returns this table.</summary>
    public StationPriceTable WithRefineRecipes(IEnumerable<string> refineryIds, IEnumerable<(string RecipeId, string InputItemId, string OutputItemId)> recipes)
    {
        ArgumentNullException.ThrowIfNull(refineryIds);
        ArgumentNullException.ThrowIfNull(recipes);
        var batch = recipes.ToArray();
        var ids = refineryIds.ToArray();
        if (batch.Length > 0 && ids.Length == 0) throw new ArgumentException("Refinery recipes need a refinery id.", nameof(refineryIds));
        foreach (var id in ids) WithRefineRecipes(id, batch);
        return this;
    }

    /// <summary>Adds refinery recipes offered only at <paramref name="refineryId"/>; a repeated recipe id is refused. Returns this table.</summary>
    public StationPriceTable WithRefineRecipes(string refineryId, IEnumerable<(string RecipeId, string InputItemId, string OutputItemId)> recipes)
    {
        ArgumentNullException.ThrowIfNull(recipes);
        var batch = recipes.ToArray();
        if (batch.Length == 0) return this;
        if (string.IsNullOrEmpty(refineryId)) throw new ArgumentException("Refinery recipes need a refinery id.", nameof(refineryId));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (id, input, output) in batch)
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(input) || string.IsNullOrEmpty(output) || !seen.Add(id) || _refine.ContainsKey((refineryId, id)))
                throw new ArgumentException($"Invalid or duplicate refinery recipe '{id}'.", nameof(recipes));
        foreach (var (id, input, output) in batch) _refine[(refineryId, id)] = (input, output);
        return this;
    }

    public bool TryGetProduct(string stationId, string productId, out ProductOffer offer) =>
        _products.TryGetValue((stationId, productId), out offer);

    /// <summary>Adds products made at <paramref name="stationId"/> (RT-F055); a repeated id or an empty input or output is refused. Returns this table.</summary>
    public StationPriceTable WithProducts(string stationId, IEnumerable<(string ProductId, ProductOffer Offer)> products)
    {
        ArgumentException.ThrowIfNullOrEmpty(stationId);
        ArgumentNullException.ThrowIfNull(products);
        var batch = products.ToArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (id, offer) in batch)
            if (string.IsNullOrEmpty(id) || !seen.Add(id) || _products.ContainsKey((stationId, id)) || string.IsNullOrEmpty(offer.InputItemId)
                || string.IsNullOrEmpty(offer.OutputItemId) || offer.InputItemId == offer.OutputItemId || offer.InputQuantity <= 0 || offer.OutputQuantity <= 0 || offer.Cost < 0)
                throw new ArgumentException($"Invalid or duplicate product '{id}'.", nameof(products));
        foreach (var (id, offer) in batch) _products[(stationId, id)] = offer;
        return this;
    }

    /// <summary>
    /// Adds explicit upgrade prices (NEW fixtures or hand-authored data) at every station of this table, replacing none: a repeated
    /// upgrade id is refused. Returns this table.
    /// </summary>
    public StationPriceTable WithUpgradePrices(IEnumerable<(string UpgradeId, long Price)> prices, IEnumerable<string>? at = null) =>
        AddPrices(prices, _upgrade, "upgrade", at);

    /// <summary>
    /// Adds item buy/sell prices at <paramref name="at"/> (for example space mines at the home stores). An item already priced at
    /// one of those stations is refused, so a batch can never overwrite a good. Returns this table.
    /// </summary>
    public StationPriceTable WithItemPrices(IEnumerable<(string ItemId, long? Buy, long? Sell)> prices, IEnumerable<string>? at = null)
    {
        ArgumentNullException.ThrowIfNull(prices);
        var stations = Stations(at);
        var batch = prices.ToArray();
        if (batch.Length == 0) return this;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (id, buy, sell) in batch)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("An item price needs an id.", nameof(prices));
            if (!seen.Add(id) || stations.Any(s => _buy.ContainsKey((s, id)) || _sell.ContainsKey((s, id))))
                throw new ArgumentException($"Duplicate item price for '{id}'.", nameof(prices));
            if (buy < 0 || sell < 0) throw new ArgumentException($"Negative item price for '{id}'.", nameof(prices));
        }
        foreach (var (id, buy, sell) in batch)
            foreach (var station in stations)
            {
                if (buy is { } b) _buy[(station, id)] = b;
                if (sell is { } s) _sell[(station, id)] = s;
            }
        return this;
    }

    /// <summary>Adds hull prices (schema 6 owned ships) at every station of this table; a repeated hull id is refused. Returns this table.</summary>
    public StationPriceTable WithShipPrices(IEnumerable<(string HullId, long Price)> prices, IEnumerable<string>? at = null) =>
        AddPrices(prices, _ship, "ship", at);

    /// <summary>
    /// Adds explicit repair prices. The Repair Dock prices come from the VEH id 407 product Cost (RT-F047); the station data says
    /// which ones are original and which are NEW.
    /// </summary>
    public StationPriceTable WithRepairPrices(IEnumerable<(string RepairId, long Price)> prices, IEnumerable<string>? at = null) =>
        AddPrices(prices, _repair, "repair", at);

    /// <summary>The stations a With* call prices at: <paramref name="at"/> when given, otherwise every station of this table.</summary>
    private string[] Stations(IEnumerable<string>? at)
    {
        if (at is null) return _stationIds;
        var stations = at.ToArray();
        if (stations.Length == 0 || stations.Any(string.IsNullOrEmpty)) throw new ArgumentException("Prices need at least one station id.", nameof(at));
        return stations;
    }

    /// <summary>All-or-nothing: the whole batch is checked against itself and the table before anything is written.</summary>
    private StationPriceTable AddPrices(IEnumerable<(string Id, long Price)> prices, Dictionary<(string, string), long> target, string what,
        IEnumerable<string>? at = null)
    {
        ArgumentNullException.ThrowIfNull(prices);
        var stations = Stations(at);
        var batch = prices.ToArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (id, price) in batch)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException($"A {what} price needs an id.", nameof(prices));
            if (!seen.Add(id) || stations.Any(s => target.ContainsKey((s, id))))
                throw new ArgumentException($"Duplicate {what} price for '{id}'.", nameof(prices));
            if (price < 0) throw new ArgumentException($"Negative {what} price for '{id}'.", nameof(prices));
        }
        foreach (var (id, price) in batch)
            foreach (var station in stations) target[(station, id)] = price;
        return this;
    }
}
