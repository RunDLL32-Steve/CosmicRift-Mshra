using System.Security.Cryptography;
using System.Text;
using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;

namespace RogueTrader.Trading;

/// <summary>
/// A refinery order waiting for its refining time to end: <see cref="Quantity"/> units of the recipe's input (all the pilot held
/// when it was placed) at <see cref="RefineryId"/>, committed under <see cref="TransactionId"/> at <see cref="ReadyAt"/>.
/// </summary>
public sealed record RefineOrder(string TransactionId, StationRefineRecipe Recipe, string RefineryId, int Quantity, float ShipX, float ShipY,
    DateTimeOffset ReadyAt);

/// <summary>
/// A Trading Post order waiting for its trading time to end: <see cref="Quantity"/> units of the recipe's input (all the pilot
/// held when it was placed) at <see cref="PostId"/>, committed under <see cref="TransactionId"/> at <see cref="ReadyAt"/>.
/// </summary>
public sealed record TradeOrder(string TransactionId, StationTrade Trade, string PostId, int Quantity, float ShipX, float ShipY,
    DateTimeOffset ReadyAt);

/// <summary>
/// A Repair Dock order waiting for its repair time to end: <see cref="Repair"/> at <see cref="DockId"/>, committed under
/// <see cref="TransactionId"/> at <see cref="ReadyAt"/>.
/// </summary>
public sealed record RepairOrder(string TransactionId, StationRepair Repair, string DockId, float ShipX, float ShipY, DateTimeOffset ReadyAt);

/// <summary>A product being made at the built structures of <see cref="StationId"/>, committed under <see cref="TransactionId"/> at <see cref="ReadyAt"/>.</summary>
public sealed record ProductOrder(string TransactionId, StationProduct Product, string StationId, float ShipX, float ShipY, DateTimeOffset ReadyAt);

/// <summary>Outcome of opening or reloading the session profile, phrased for a client status line.</summary>
public sealed record ProfileOpenOutcome(bool Succeeded, bool Created, ProfileLoadStatus Status, long Revision, string Message);

/// <summary>
/// Queue M8 client boundary: one local player profile, one station, and the authoritative services behind them. Every
/// state change goes through <see cref="TransactionProcessor"/> (which saves before acknowledging) and docking is decided
/// by <see cref="TradingService"/> from the ship position. The client renders <see cref="Profile"/>; it never edits wallet,
/// inventory or upgrades itself. Godot-free so the same flow is unit-tested.
/// </summary>
public sealed class StationProfileSession
{
    /// <summary>Reward source id prefix for cargo the ship collected in space; the pile id follows (NEW; original pickup ownership is open).</summary>
    public const string PickupSourcePrefix = "pickup:";

    private readonly TransactionProcessor _processor;
    private readonly TradingService _trading;
    private readonly IProfileRepository _repository;
    private readonly string? _shipHullId;
    private readonly TimeProvider _time;

    /// <param name="cargoCapacity">The flown ship's hold weight cap (<c>ShipDefinition.Cargo.Capacity</c>).</param>
    public StationProfileSession(IProfileRepository repository, StationDefinition station, string? shipHullId, long cargoCapacity,
        PersistenceOptions? options = null, TimeProvider? time = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        Station = station ?? throw new ArgumentNullException(nameof(station));
        _shipHullId = shipHullId;
        _time = time ?? TimeProvider.System;
        Cargo = station.CreateCargoCatalog(cargoCapacity);
        _processor = new TransactionProcessor(repository, station.CreatePriceTable(), new FlownShipCargoPolicy(this), options ?? new PersistenceOptions(), time);
        Stations = new StationDirectory(station.Sites);
        _trading = new TradingService(_processor, Stations);
    }

    public StationDefinition Station { get; }

    /// <summary>Credits paid per destroyed sector target (queue M7 slice); <see cref="KillRewardDefinition.None"/> pays nothing.</summary>
    public KillRewardDefinition KillReward { get; init; } = KillRewardDefinition.None;
    public StationDirectory Stations { get; }
    /// <summary>Cargo rules of the ship being flown; <see cref="FlyShip"/> replaces it when the player switches ships.</summary>
    public CargoCatalog Cargo { get; private set; }

    /// <summary>Applies the hold weight cap of the ship the player now flies (each ship has its own capacity, Steve, Nov 2 2026).</summary>
    public void FlyShip(long cargoCapacity) => Cargo = Station.CreateCargoCatalog(cargoCapacity);

    /// <summary>The cargo rule always checks against the ship flown at the time of the transaction.</summary>
    private sealed class FlownShipCargoPolicy(StationProfileSession session) : ICargoPolicy
    {
        public bool Fits(PlayerProfile current, IReadOnlyDictionary<string, int> proposedInventory) =>
            new CatalogCargoPolicy(session.Cargo).Fits(current, proposedInventory);

        public bool KeptOnDestruction(string itemId) => session.Cargo.KeptOnDestruction(itemId);
    }
    public string? ProfileId { get; private set; }

    /// <summary>Last committed authoritative profile; null until a profile opens successfully.</summary>
    public PlayerProfile? Profile => ProfileId is null ? null : _processor.GetSnapshot(ProfileId);

    /// <summary>True when the ship is docked at the main station (the first team's home store).</summary>
    public bool IsDocked(float shipX, float shipY) => Stations.IsDocked(Station.StationId, shipX, shipY);

    /// <summary>The first site the ship is docked at (main station, refinery, Trading Post, Repair Dock or team store, then built ones), or null.</summary>
    public ServiceSite? DockedAt(float shipX, float shipY) => SitesAt(shipX, shipY).FirstOrDefault();

    /// <summary>
    /// Every site the ship is in range of: the fixed ones first, then the built ones, oldest first. The fixed sites never overlap, but pilots
    /// can build structures next to each other, and each of them must stay usable. Structures of one kind share a station id and count once.
    /// </summary>
    public IReadOnlyList<ServiceSite> SitesAt(float shipX, float shipY) =>
        Station.ServiceSites.Concat(_builtSites).Where(s => Docking.IsDocked(s.Site, shipX, shipY)).DistinctBy(s => s.StationId).ToArray();

    /// <summary>
    /// The site in range that takes an order: the one named <paramref name="siteId"/>, or without a name the first that offers it. When none does, the
    /// reason is <paramref name="refusal"/>: no site of the right service in range, or one that does not offer this order.
    /// </summary>
    private ServiceSite? SiteTaking(float shipX, float shipY, string? siteId, Func<ServiceSite, bool> ofService, Func<ServiceSite, bool> offers, out RejectionReason refusal)
    {
        var sites = SitesAt(shipX, shipY).Where(s => (siteId is null || s.StationId == siteId) && ofService(s)).ToArray();
        var site = sites.FirstOrDefault(offers);
        refusal = site is not null ? RejectionReason.None : sites.Length == 0 ? RejectionReason.StationAccessDenied : RejectionReason.NotForSale;
        return site;
    }

    private IReadOnlyList<ServiceSite> _builtSites = [];

    /// <summary>
    /// The structures pilots have built that offer a service (RT-F055), from the authoritative world; the host sets it whenever one is
    /// built or destroyed. A fixed site in the same place comes first.
    /// </summary>
    public IReadOnlyList<ServiceSite> BuiltSites
    {
        get => _builtSites;
        set
        {
            Stations.Built = value.Select(s => s.Site).ToArray();
            _builtSites = value;
        }
    }

    /// <summary>
    /// The site a request for <paramref name="service"/> is sent to: the one the ship is docked at when it offers the service,
    /// otherwise the first site that does (the core then refuses it as out of range, so a retry still finds its first result).
    /// </summary>
    private string SiteFor(string service, float shipX, float shipY)
    {
        if (SitesAt(shipX, shipY).FirstOrDefault(s => s.Service == service) is { } docked) return docked.StationId;
        var sites = Station.SitesOffering(service);
        return (sites.FirstOrDefault(s => Docking.IsDocked(s.Site, shipX, shipY)) ?? sites.FirstOrDefault())?.StationId ?? Station.StationId;
    }

    /// <summary>Loads the profile, creating it with the station's starting wallet only when it cleanly does not exist.</summary>
    public async Task<ProfileOpenOutcome> OpenOrCreateAsync(string profileId, CancellationToken ct = default)
    {
        var opened = await OpenAsync(profileId, ct).ConfigureAwait(false);
        return opened.Status == ProfileLoadStatus.NotFound ? await CreateAsync(profileId, _shipHullId, ct).ConfigureAwait(false) : opened;
    }

    /// <summary>Loads the profile and creates nothing: <see cref="ProfileLoadStatus.NotFound"/> means a new pilot, who must choose a ship first.</summary>
    public async Task<ProfileOpenOutcome> OpenAsync(string profileId, CancellationToken ct = default)
    {
        ProfileId = profileId;
        return Describe(await _processor.OpenProfileAsync(profileId, ct).ConfigureAwait(false), created: false);
    }

    /// <summary>
    /// Creates a new pilot's profile in the ship they chose (RT-F035). The choice is the creation itself: the repository never
    /// creates over an existing save, so it can be made only once, and leaving before choosing saves nothing.
    /// </summary>
    public Task<ProfileOpenOutcome> CreateInShipAsync(string profileId, string hullId, ShipRoster roster, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roster);
        return roster.StartingShips.Any(s => s.HullId == hullId)
            ? CreateAsync(profileId, hullId, ct)
            : Task.FromResult(new ProfileOpenOutcome(false, false, ProfileLoadStatus.NotFound, -1, $"A new pilot cannot start in hull '{hullId}'."));
    }

    /// <summary>
    /// Starts over with another first ship (RT-F035, NWS/Rogue.nws 26-29 <c>?wipecharacter</c>; CFG [Event] SelfWipe wipes score,
    /// inventory, cash and skills): the open profile becomes a new pilot's in one save, so leaving before the choice, or a failed save,
    /// keeps the old pilot whole. Orders the old pilot placed are dropped, since a timed one would charge the new pilot. The caller saves
    /// what the old pilot is still owed first, and the sector without it. A save can be stored and still report a failure, so a failure is
    /// checked by reading the profile back; when that fails too, <see cref="StartOverUnconfirmed"/> stays true and
    /// <see cref="ConfirmStartOverAsync"/> must settle it before anyone flies on.
    /// </summary>
    public async Task<ShipConditionResult> StartOverAsync(string hullId, ShipRoster roster, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roster);
        var profileId = RequireProfile();
        if (roster.StartingShips.All(s => s.HullId != hullId)) return new ShipConditionResult(false, RejectionReason.InvalidRequest, Profile?.Revision ?? -1);
        if (_unconfirmedStartOver is not null) return await ConfirmStartOverAsync(ct).ConfigureAwait(false);
        var resetId = NewId();
        var result = await _processor.StartOverAsync(new TransactionContext(profileId, StationAccessVerified: false), profileId, resetId, hullId, Station.StartingWallet, ct)
            .ConfigureAwait(false);
        if (result.Saved)
        {
            ClearOrders();
            return result;
        }
        if (result.Reason is not (RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict)) return result;
        _unconfirmedStartOver = resetId;
        return await ConfirmStartOverAsync(ct).ConfigureAwait(false);
    }

    /// <summary>The id of a start over whose save failed and whose profile could not be read back yet.</summary>
    private string? _unconfirmedStartOver;

    /// <summary>True while nobody knows whether the last start over was saved. Until it is settled nothing else is saved or reloaded.</summary>
    public bool StartOverUnconfirmed => _unconfirmedStartOver is not null;

    /// <summary>
    /// Reads the profile back to learn whether an unconfirmed start over was saved. Saved: the new pilot is open and the old pilot's
    /// orders are gone. Not saved with <see cref="StartOverUnconfirmed"/> false: the old pilot is open, unchanged. Still true: try again.
    /// </summary>
    public async Task<ShipConditionResult> ConfirmStartOverAsync(CancellationToken ct = default)
    {
        if (_unconfirmedStartOver is not { } resetId) return new ShipConditionResult(false, RejectionReason.InvalidRequest, Profile?.Revision ?? -1);
        var read = Describe(await _processor.OpenProfileAsync(ProfileId!, ct).ConfigureAwait(false), created: false);
        if (!read.Succeeded) return new ShipConditionResult(false, RejectionReason.PersistenceFailed, -1);
        _unconfirmedStartOver = null;
        if (!Profile!.HasStartedOver(resetId)) return new ShipConditionResult(false, RejectionReason.PersistenceFailed, Profile.Revision);
        ClearOrders();
        return new ShipConditionResult(true, RejectionReason.None, Profile.Revision);
    }

    private void ClearOrders()
    {
        _refineOrders.Clear();
        _tradeOrders.Clear();
        _repairOrders.Clear();
        _productOrders.Clear();
    }

    private async Task<ProfileOpenOutcome> CreateAsync(string profileId, string? hullId, CancellationToken ct)
    {
        ProfileId = profileId;
        var created = await _repository.CreateAsync(PlayerProfile.CreateNew(profileId, Station.StartingWallet, hullId), ct).ConfigureAwait(false);
        if (created.Status != ProfileSaveStatus.Saved)
            return new ProfileOpenOutcome(false, false, ProfileLoadStatus.NotFound, -1, $"Could not create profile: {created.Status}.");
        return Describe(await _processor.OpenProfileAsync(profileId, ct).ConfigureAwait(false), created: true);
    }

    /// <summary>Discards in-memory state and reads the saved profile back from the repository.</summary>
    public async Task<ProfileOpenOutcome> ReloadAsync(CancellationToken ct = default)
    {
        if (ProfileId is null) throw new InvalidOperationException("No profile has been opened.");
        // While a start over is unconfirmed the profile stays closed to everyone but ConfirmStartOverAsync: a save that reloads and tries
        // again, as closing the window does, would write the old pilot's ship, cargo or rewards into the new pilot's profile.
        if (StartOverUnconfirmed) return new ProfileOpenOutcome(false, false, ProfileLoadStatus.IoError, -1, "It is not known yet whether the pilot was replaced.");
        return Describe(await _processor.OpenProfileAsync(ProfileId, ct).ConfigureAwait(false), created: false);
    }

    public Task<TransactionResult> BuyAsync(string itemId, int quantity, float shipX, float shipY, CancellationToken ct = default) =>
        _trading.BuyAsync(RequireProfile(), shipX, shipY, new BuyRequest(NewId(), RequireProfile(), SiteFor(SiteServices.Trade, shipX, shipY), itemId, quantity), ct);

    public Task<TransactionResult> SellAsync(string itemId, int quantity, float shipX, float shipY, CancellationToken ct = default) =>
        _trading.SellAsync(RequireProfile(), shipX, shipY, new SellRequest(NewId(), RequireProfile(), SiteFor(SiteServices.Trade, shipX, shipY), itemId, quantity), ct);

    /// <summary>Buys space mines (RT-F038) or ammunition at the home store the ship is docked at; the carry limit is the cargo rule's.</summary>
    public Task<TransactionResult> BuyMunitionAsync(string itemId, int quantity, float shipX, float shipY, CancellationToken ct = default) =>
        MunitionRefusal(itemId) is var refusal && refusal != RejectionReason.None ? Task.FromResult(Refused(NewId(), refusal)) : _trading.BuyAsync(RequireProfile(), shipX, shipY, new BuyRequest(NewId(), RequireProfile(), SiteFor(SiteServices.Store, shipX, shipY), itemId, quantity), ct);

    /// <summary>
    /// Why this mine or structure kit cannot be bought now (<see cref="RejectionReason.None"/> when it can): the flown hull cannot use it, or the pilot
    /// holds another kind (CFG [HeldCategory] Limit7=1, the emulator's <c>Player.heldCategoryCheck</c>: one kind of item at a time).
    /// </summary>
    public RejectionReason MunitionRefusal(string itemId)
    {
        if (Profile is { } pilot && Station.Structures.FirstOrDefault(s => s.Id == itemId) is { } kit)
            return kit.Structure.Hulls.Count == 0 || kit.Structure.Hulls.Contains(pilot.ShipHullId ?? "") ? RejectionReason.None : RejectionReason.WeaponNotForHull;
        if (Profile is not { } profile || Station.Munitions.FirstOrDefault(m => m.Id == itemId) is not { } munition) return RejectionReason.None;
        if (!munition.Hulls.Contains(profile.ShipHullId ?? "")) return RejectionReason.WeaponNotForHull;
        return OtherMineHeld(itemId) is null ? RejectionReason.None : RejectionReason.UpgradeSlotHeld;
    }

    /// <summary>The other kind of mine the pilot holds, if any.</summary>
    public StationMunition? OtherMineHeld(string itemId) =>
        Profile is { } profile && !profile.Inventory.ContainsKey(itemId)
            ? Station.Munitions.FirstOrDefault(m => m.Id != itemId && profile.Inventory.GetValueOrDefault(m.Id) > 0) : null;

    /// <summary>Sells space mines or ammunition back at the home store the ship is docked at.</summary>
    public Task<TransactionResult> SellMunitionAsync(string itemId, int quantity, float shipX, float shipY, CancellationToken ct = default) =>
        _trading.SellAsync(RequireProfile(), shipX, shipY, new SellRequest(NewId(), RequireProfile(), SiteFor(SiteServices.Store, shipX, shipY), itemId, quantity), ct);

    /// <summary>
    /// Buys a repair only when it can restore something: a ship at full hull or destroyed is refused locally with
    /// <see cref="RejectionReason.NothingToRepair"/> and the wallet is never charged (review R1-1).
    /// </summary>
    public Task<TransactionResult> RepairAsync(string repairId, float shipX, float shipY, float hull, float maximumHull, CancellationToken ct = default)
    {
        var profileId = RequireProfile();
        var transactionId = NewId();
        if (!float.IsFinite(hull) || hull <= 0 || hull >= maximumHull)
            return Task.FromResult(new TransactionResult(transactionId, TransactionStatus.Rejected, RejectionReason.NothingToRepair, false, 0,
                new Dictionary<string, int>(), null, Profile?.Wallet ?? 0, Profile?.Revision ?? -1, repairId));
        return _trading.RepairAsync(profileId, shipX, shipY, new RepairRequest(transactionId, profileId, SiteFor(SiteServices.Repair, shipX, shipY), repairId), ct);
    }

    /// <summary>
    /// Buys an upgrade or a weapon only when it would become active: one with no implemented effect, or one an owned upgrade in the same
    /// held category outranks, is refused locally and never charged (review R2-1). Already-owned ids still reach the core so
    /// it reports <see cref="RejectionReason.UpgradeAlreadyOwned"/>.
    /// </summary>
    public Task<TransactionResult> BuyUpgradeAsync(string upgradeId, float shipX, float shipY, CancellationToken ct = default)
    {
        var profileId = RequireProfile();
        var transactionId = NewId();
        var refusal = UpgradeRefusal(upgradeId);
        if (refusal != RejectionReason.None)
            return Task.FromResult(Refused(transactionId, refusal));
        return _trading.BuyUpgradeAsync(profileId, shipX, shipY, new BuyUpgradeRequest(transactionId, profileId, SiteFor(SiteServices.Store, shipX, shipY), upgradeId), ct);
    }

    /// <summary>
    /// Sells an installed upgrade, armour or bought weapon back at the home store for its original resale price (RT-F049). The upgrade leaves the
    /// profile in the same saved step, so a fitted armour is unfitted with the sale and the next best item of its slot (if any)
    /// becomes active.
    /// </summary>
    public Task<TransactionResult> SellUpgradeAsync(string upgradeId, float shipX, float shipY, CancellationToken ct = default)
    {
        var profileId = RequireProfile();
        return _trading.SellUpgradeAsync(profileId, shipX, shipY, new SellUpgradeRequest(NewId(), profileId, SiteFor(SiteServices.Store, shipX, shipY), upgradeId), ct);
    }

    /// <summary>The credits an installed upgrade pays when sold back, or null when it cannot be sold (raw -1 or unknown).</summary>
    public long? UpgradeResale(string upgradeId) => Station.Upgrades.FirstOrDefault(u => u.Id == upgradeId)?.Sell ?? Station.Weapons.FirstOrDefault(w => w.Id == upgradeId)?.Sell;

    /// <summary>Why buying this upgrade now would have no effect (<see cref="RejectionReason.None"/> when it would).</summary>
    public RejectionReason UpgradeRefusal(string upgradeId)
    {
        var profile = Profile;
        if (Station.Weapons.FirstOrDefault(w => w.Id == upgradeId) is { } weapon) return WeaponRefusal(profile, weapon);
        var upgrade = Station.Upgrades.FirstOrDefault(u => u.Id == upgradeId);
        if (profile is null || upgrade is null || profile.Upgrades.Contains(upgradeId)) return RejectionReason.None;
        if (upgrade.Effect == UpgradeEffect.None) return RejectionReason.UpgradeHasNoEffect;
        var active = UpgradeEffects.Active(Station, profile.Upgrades.Append(upgradeId));
        return active.Any(u => u.Id == upgradeId) ? RejectionReason.None : RejectionReason.UpgradeSlotHeld;
    }

    /// <summary>A weapon is sold only when the flown hull can carry it and would fly with it.</summary>
    private RejectionReason WeaponRefusal(PlayerProfile? profile, StationWeapon weapon)
    {
        if (profile is null || profile.Upgrades.Contains(weapon.Id)) return RejectionReason.None;
        var hull = profile.ShipHullId ?? "";
        if (!weapon.Hulls.Contains(hull)) return RejectionReason.WeaponNotForHull;
        // The new weapon counts as loaded, since its ammunition is bought after it; the owned ones count only if they can fire.
        var carried = profile.Inventory.ToDictionary(StringComparer.Ordinal);
        if (weapon.AmmoItemId is { } ammo) carried[ammo] = int.MaxValue;
        return !weapon.StartsOn.Contains(hull)
            && WeaponFitting.Fitted(Station, hull, profile.Upgrades.Append(weapon.Id), weapon.HeldCategory, carried)?.Id == weapon.Id
            ? RejectionReason.None : RejectionReason.UpgradeSlotHeld;
    }

    /// <summary>The weapon the active ship flies with in <paramref name="slot"/>; null when that is a starting gun no store sells, or nothing.</summary>
    public StationWeapon? FittedWeapon(int slot) =>
        Profile?.ShipHullId is { } hull ? WeaponFitting.Fitted(Station, hull, Profile.Upgrades, slot, Profile.Inventory) : null;

    /// <summary>The owned upgrade that holds the same slot, if any.</summary>
    public StationUpgrade? SlotHolder(string upgradeId)
    {
        var upgrade = Station.Upgrades.FirstOrDefault(u => u.Id == upgradeId);
        if (upgrade is null || upgrade.HeldCategory == 0 || Profile is null) return null;
        return UpgradeEffects.Active(Station, Profile.Upgrades).FirstOrDefault(u => u.HeldCategory == upgrade.HeldCategory && u.Id != upgradeId);
    }

    private TransactionResult Refused(string transactionId, RejectionReason reason) =>
        new(transactionId, TransactionStatus.Rejected, reason, false, 0, new Dictionary<string, int>(), null, Profile?.Wallet ?? 0, Profile?.Revision ?? -1);

    /// <summary>
    /// Stable transaction id for one pickup (queue M7 mining slice): the same world instance and pickup sequence always give the
    /// same id, so a retried grant after a lost acknowledgement, reload or relaunch is recognised as a duplicate and applied once.
    /// Sequences restart at 0 in every <see cref="WorldSimulation"/>, so the id must be unique per world, not per sector (R1-1).
    /// </summary>
    public static string PickupTransactionId(string worldInstanceId, int sequence)
    {
        ArgumentException.ThrowIfNullOrEmpty(worldInstanceId);
        ArgumentOutOfRangeException.ThrowIfNegative(sequence);
        return StableId("pickup", $"{worldInstanceId}-{sequence.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
    }

    /// <summary>
    /// Commits one pickup (a mined mineral pile or any other pile in space) to the profile through the idempotent GrantReward
    /// core. The source id names the pile, so the ledger shows where cargo came from. Retry with the same arguments after a
    /// refusal; the stable id makes the grant safe to repeat across retries, reloads and relaunches.
    /// </summary>
    /// <remarks>
    /// A pickup of a negative quantity is a use: units the ship took out of its hold in space (a laid space mine, RT-F038). It is
    /// taken from the profile through the UseItems core under the same stable id, so it is saved exactly once too.
    /// </remarks>
    public Task<TransactionResult> GrantPickupAsync(string worldInstanceId, CargoPickup pickup, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(pickup);
        var profileId = RequireProfile();
        var transactionId = PickupTransactionId(worldInstanceId, pickup.Sequence);
        if (pickup.Quantity < 0)
            return _processor.UseItemsAsync(new TransactionContext(profileId, StationAccessVerified: false),
                new UseItemsRequest(transactionId, profileId, pickup.PileId, pickup.ItemId, -pickup.Quantity), ct);
        return _processor.GrantRewardAsync(new TransactionContext(profileId, StationAccessVerified: false),
            new GrantRewardRequest(transactionId, profileId, $"{PickupSourcePrefix}{pickup.PileId}", 0,
                new Dictionary<string, int> { [pickup.ItemId] = pickup.Quantity }), ct);
    }

    private readonly List<RefineOrder> _refineOrders = [];

    /// <summary>Refinery orders placed and not yet delivered, oldest first.</summary>
    public IReadOnlyList<RefineOrder> RefineOrders => _refineOrders;

    /// <summary>True when an order's refining time has ended, so <see cref="DeliverRefinedAsync"/> has work to do.</summary>
    public bool RefineOrderDue => _refineOrders.Count > 0 && _refineOrders[0].ReadyAt <= _time.GetUtcNow();

    /// <summary>
    /// Places an order at the refinery the ship is within range of (RT-F044, emulator ArenaComputer.produceRequest with the
    /// pinned VEH id 400 blocks): every unit of the recipe's input the pilot holds now becomes as many units of its output, for
    /// free, once the recipe's time (raw Time x 10 ms: 1.5 s for Tellerium and Krandazite, at once for Iron Ore) has passed.
    /// With CFG ComputerProduceInParallel=0 a timed order is refused while another timed order is still being refined
    /// (<see cref="RejectionReason.SiteBusy"/>); an untimed one is not. Nothing changes until <see cref="DeliverRefinedAsync"/>
    /// commits the order in one transaction, so an order lost to a relaunch costs nothing and can never duplicate cargo.
    /// </summary>
    public RejectionReason OrderRefine(string recipeId, float shipX, float shipY, string? siteId = null)
    {
        RequireProfile();
        var profile = Profile;
        if (profile is null) return RejectionReason.ProfileNotOpen;
        var recipe = Station.RefineRecipe(recipeId);
        if (recipe is null) return RejectionReason.NotForSale;
        if (SiteTaking(shipX, shipY, siteId, s => s.Service == SiteServices.Refine, _ => true, out var refusal) is not { } site) return refusal;
        var held = profile.Inventory.GetValueOrDefault(recipe.InputItemId);
        if (held <= 0) return RejectionReason.InsufficientInventory;
        // The ore already promised to an order is not ordered twice; a second timed order waits for the first.
        if (InputPromised(recipe.InputItemId) || (recipe.Duration > TimeSpan.Zero && TimedOrderPending)) return RejectionReason.SiteBusy;
        _refineOrders.Add(new RefineOrder(NewId(), recipe, site.StationId, held, shipX, shipY, _time.GetUtcNow() + recipe.Duration));
        _refineOrders.Sort((a, b) => a.ReadyAt.CompareTo(b.ReadyAt));
        return RejectionReason.None;
    }

    /// <summary>
    /// Commits the oldest order whose time has ended, checked where the ship was when it was placed (the emulator checks range
    /// only then). Returns null when no order is due. The core refuses it, changing nothing, when the pilot no longer holds the
    /// ordered ore (for example the ship was destroyed and dropped its hold meanwhile).
    /// </summary>
    public async Task<(RefineOrder Order, TransactionResult Result)?> DeliverRefinedAsync(CancellationToken ct = default)
    {
        if (!RefineOrderDue) return null;
        var order = _refineOrders[0];
        _refineOrders.RemoveAt(0);
        var profileId = RequireProfile();
        var result = await _trading.RefineAsync(profileId, order.ShipX, order.ShipY,
            new RefineRequest(order.TransactionId, profileId, order.RefineryId, order.Recipe.Id, order.Quantity), ct).ConfigureAwait(false);
        return (order, result);
    }

    /// <summary>Places an order and, when it is untimed, delivers it at once; a timed order is refused here as not yet due.</summary>
    public async Task<TransactionResult> RefineNowAsync(string recipeId, float shipX, float shipY, CancellationToken ct = default)
    {
        var refusal = OrderRefine(recipeId, shipX, shipY);
        if (refusal != RejectionReason.None) return Refused(NewId(), refusal);
        if (!RefineOrderDue) return Refused(_refineOrders[^1].TransactionId, RejectionReason.SiteBusy);
        return (await DeliverRefinedAsync(ct).ConfigureAwait(false))!.Value.Result;
    }

    /// <summary>True when an order already holds this input item, so it is not ordered twice.</summary>
    private bool InputPromised(string itemId) =>
        _refineOrders.Any(o => o.Recipe.InputItemId == itemId) || _tradeOrders.Any(o => o.Trade.InputItemId == itemId);

    /// <summary>
    /// True while any timed order is still running. CFG ComputerProduceInParallel=0 gives the emulator one production line for
    /// every computer, so a refinery order and a Trading Post order wait for each other (kept per pilot here, NEW).
    /// </summary>
    private bool TimedOrderPending =>
        _refineOrders.Any(o => o.Recipe.Duration > TimeSpan.Zero) || _tradeOrders.Any(o => o.Trade.Duration > TimeSpan.Zero)
        || _repairOrders.Any(o => o.Repair.Duration > TimeSpan.Zero) || _productOrders.Any(o => o.Product.Duration > TimeSpan.Zero);

    private readonly List<RepairOrder> _repairOrders = [];

    /// <summary>Repair Dock orders placed and not yet delivered, oldest first.</summary>
    public IReadOnlyList<RepairOrder> RepairOrders => _repairOrders;

    /// <summary>True when a repair's time has ended, so <see cref="DeliverRepairedAsync"/> has work to do.</summary>
    public bool RepairOrderDue => _repairOrders.Count > 0 && _repairOrders[0].ReadyAt <= _time.GetUtcNow();

    /// <summary>
    /// Places an order at the Repair Dock the ship is within range of (RT-F047, emulator ArenaComputer.produceRequest with the
    /// pinned VEH id 407 blocks): the service's Cost is charged and its product applied once its time (Time 150 x 10 ms = 1.5 s
    /// for every original service) has passed. A hull repair is refused at full hull (or on a destroyed ship) and Remove Armor
    /// with no armour fitted, both with <see cref="RejectionReason.NothingToRepair"/> and never charged. Only one repair runs at a
    /// time, and a timed one waits for any other timed order (<see cref="RejectionReason.SiteBusy"/>). Nothing is charged until
    /// <see cref="DeliverRepairedAsync"/> commits the order, so an order lost to a relaunch costs nothing.
    /// </summary>
    public RejectionReason OrderRepair(string repairId, float shipX, float shipY, float hull, float maximumHull, string? siteId = null)
    {
        RequireProfile();
        var profile = Profile;
        if (profile is null) return RejectionReason.ProfileNotOpen;
        if (Station.Repair(repairId) is null) return RejectionReason.NotForSale;
        if (SiteTaking(shipX, shipY, siteId, s => s.Service == SiteServices.Repair, s => Station.RepairsAt(s.StationId).Any(r => r.Id == repairId), out var refusal) is not { } site) return refusal;
        var repair = Station.RepairsAt(site.StationId).First(r => r.Id == repairId);
        if (repair.RemovesUpgrade ? !repair.RemovesUpgrades!.Any(profile.Upgrades.Contains) : !float.IsFinite(hull) || hull <= 0 || hull >= maximumHull)
            return RejectionReason.NothingToRepair;
        if (profile.Wallet < repair.Price) return RejectionReason.InsufficientFunds;
        if (_repairOrders.Count > 0 || (repair.Duration > TimeSpan.Zero && TimedOrderPending)) return RejectionReason.SiteBusy;
        _repairOrders.Add(new RepairOrder(NewId(), repair, site.StationId, shipX, shipY, _time.GetUtcNow() + repair.Duration));
        return RejectionReason.None;
    }

    /// <summary>
    /// Commits the repair whose time has ended, checked where the ship was when it was placed. Returns null when none is due. The
    /// caller restores <see cref="RepairHullPoints"/> on an applied hull repair; an applied Remove Armor names the removed
    /// upgrade in <see cref="TransactionResult.UpgradeId"/>.
    /// </summary>
    public async Task<(RepairOrder Order, TransactionResult Result)?> DeliverRepairedAsync(CancellationToken ct = default)
    {
        if (!RepairOrderDue) return null;
        var order = _repairOrders[0];
        _repairOrders.RemoveAt(0);
        var profileId = RequireProfile();
        var result = await _trading.RepairAsync(profileId, order.ShipX, order.ShipY,
            new RepairRequest(order.TransactionId, profileId, order.DockId, order.Repair.Id), ct).ConfigureAwait(false);
        return (order, result);
    }

    /// <summary>Places a repair and, when it is untimed, delivers it at once; a timed repair is refused here as not yet due.</summary>
    public async Task<TransactionResult> RepairNowAsync(string repairId, float shipX, float shipY, float hull, float maximumHull, CancellationToken ct = default)
    {
        var refusal = OrderRepair(repairId, shipX, shipY, hull, maximumHull);
        if (refusal != RejectionReason.None) return Refused(NewId(), refusal);
        if (!RepairOrderDue) return Refused(_repairOrders[^1].TransactionId, RejectionReason.SiteBusy);
        return (await DeliverRepairedAsync(ct).ConfigureAwait(false))!.Value.Result;
    }

    private readonly List<TradeOrder> _tradeOrders = [];

    /// <summary>Trading Post orders placed and not yet delivered, oldest first.</summary>
    public IReadOnlyList<TradeOrder> TradeOrders => _tradeOrders;

    /// <summary>True when a trade's time has ended, so <see cref="DeliverTradedAsync"/> has work to do.</summary>
    public bool TradeOrderDue => _tradeOrders.Count > 0 && _tradeOrders[0].ReadyAt <= _time.GetUtcNow();

    /// <summary>
    /// Places an order at the Trading Post the ship is within range of (RT-F045, emulator ArenaComputer.produceRequest with the
    /// pinned VEH id 404 blocks): every unit of the recipe's input the pilot holds now is handed in for as many credit items,
    /// each paying its ITM f[31] Cash, once the recipe's time (raw Time x 10 ms: 1.5 s for Refined Tellerium and Refined
    /// Krandazite, at once for Wreckage and Alloy) has passed. A timed order is refused while any other timed order runs
    /// (<see cref="RejectionReason.SiteBusy"/>). Nothing changes until <see cref="DeliverTradedAsync"/> commits the order in one
    /// transaction, so an order lost to a relaunch costs nothing and can never pay twice.
    /// </summary>
    public RejectionReason OrderTrade(string tradeId, float shipX, float shipY, string? siteId = null)
    {
        RequireProfile();
        var profile = Profile;
        if (profile is null) return RejectionReason.ProfileNotOpen;
        if (Station.Trade(tradeId) is null) return RejectionReason.NotForSale;
        if (SiteTaking(shipX, shipY, siteId, s => s.Service == SiteServices.Trade, s => Station.TradesAt(s.StationId).Any(t => t.Id == tradeId), out var refusal) is not { } site) return refusal;
        var trade = Station.TradesAt(site.StationId).First(t => t.Id == tradeId);
        var held = profile.Inventory.GetValueOrDefault(trade.InputItemId);
        if (held <= 0) return RejectionReason.InsufficientInventory;
        if (InputPromised(trade.InputItemId) || (trade.Duration > TimeSpan.Zero && TimedOrderPending)) return RejectionReason.SiteBusy;
        _tradeOrders.Add(new TradeOrder(NewId(), trade, site.StationId, held, shipX, shipY, _time.GetUtcNow() + trade.Duration));
        _tradeOrders.Sort((a, b) => a.ReadyAt.CompareTo(b.ReadyAt));
        return RejectionReason.None;
    }

    /// <summary>
    /// Commits the oldest trade whose time has ended, checked where the ship was when it was placed (the emulator checks range
    /// only then). Returns null when no trade is due. The core refuses it, changing nothing, when the pilot no longer holds the
    /// ordered units.
    /// </summary>
    public async Task<(TradeOrder Order, TransactionResult Result)?> DeliverTradedAsync(CancellationToken ct = default)
    {
        if (!TradeOrderDue) return null;
        var order = _tradeOrders[0];
        _tradeOrders.RemoveAt(0);
        var profileId = RequireProfile();
        var result = await _trading.SellAsync(profileId, order.ShipX, order.ShipY,
            new SellRequest(order.TransactionId, profileId, order.PostId, order.Trade.InputItemId, order.Quantity), ct).ConfigureAwait(false);
        return (order, result);
    }

    /// <summary>Places a trade and, when it is untimed, delivers it at once; a timed trade is refused here as not yet due.</summary>
    public async Task<TransactionResult> TradeNowAsync(string tradeId, float shipX, float shipY, CancellationToken ct = default)
    {
        var refusal = OrderTrade(tradeId, shipX, shipY);
        if (refusal != RejectionReason.None) return Refused(NewId(), refusal);
        if (!TradeOrderDue) return Refused(_tradeOrders[^1].TransactionId, RejectionReason.SiteBusy);
        return (await DeliverTradedAsync(ct).ConfigureAwait(false))!.Value.Result;
    }

    private readonly List<ProductOrder> _productOrders = [];

    /// <summary>Products ordered and not yet delivered, oldest first.</summary>
    public IReadOnlyList<ProductOrder> ProductOrders => _productOrders;

    /// <summary>True when a product's time has ended, so <see cref="DeliverProducedAsync"/> has work to do.</summary>
    public bool ProductOrderDue => _productOrders.Count > 0 && _productOrders[0].ReadyAt <= _time.GetUtcNow();

    /// <summary>
    /// Has the structure the ship is docked at make one product (RT-F055, emulator ArenaComputer.produceRequest). It waits like every
    /// timed order: nothing is taken until <see cref="DeliverProducedAsync"/> commits it, so an order lost to a relaunch costs nothing.
    /// </summary>
    public RejectionReason OrderProduct(string productId, float shipX, float shipY, string? siteId = null)
    {
        RequireProfile();
        if (Profile is not { } profile) return RejectionReason.ProfileNotOpen;
        if (Station.Structures.All(s => s.Products.All(p => p.Id != productId))) return RejectionReason.NotForSale;
        if (SiteTaking(shipX, shipY, siteId, _ => true, s => Station.StructureAt(s.StationId)?.Products.Any(p => p.Id == productId) == true, out var refusal) is not { } site) return refusal;
        var product = Station.StructureAt(site.StationId)!.Products.First(p => p.Id == productId);
        if (profile.Wallet < product.Cost) return RejectionReason.InsufficientFunds;
        if (profile.Inventory.GetValueOrDefault(product.InputItemId) < product.InputQuantity) return RejectionReason.InsufficientInventory;
        if (Station.MaxCarried(product.OutputItemId) is { } most && profile.Inventory.GetValueOrDefault(product.OutputItemId) + (long)product.OutputQuantity > most) return RejectionReason.MaxAllowedExceeded;
        if (InputPromised(product.InputItemId) || (product.Duration > TimeSpan.Zero && TimedOrderPending)) return RejectionReason.SiteBusy;
        _productOrders.Add(new ProductOrder(NewId(), product, site.StationId, shipX, shipY, _time.GetUtcNow() + product.Duration));
        _productOrders.Sort((a, b) => a.ReadyAt.CompareTo(b.ReadyAt));
        return RejectionReason.None;
    }

    /// <summary>
    /// Commits the oldest product whose time has ended: its credits and items are taken and the product put in the hold in one saved
    /// step. Refused, changing nothing, when the structure was destroyed meanwhile. Returns null when none is due.
    /// </summary>
    public async Task<(ProductOrder Order, TransactionResult Result)?> DeliverProducedAsync(CancellationToken ct = default)
    {
        if (!ProductOrderDue) return null;
        var order = _productOrders[0];
        _productOrders.RemoveAt(0);
        var profileId = RequireProfile();
        var result = await _trading.ProduceAsync(profileId, order.ShipX, order.ShipY,
            new ProduceRequest(order.TransactionId, profileId, order.StationId, order.Product.Id), ct).ConfigureAwait(false);
        return (order, result);
    }

    /// <summary>Orders a product and, when it is untimed, delivers it at once; a timed one is refused here as not yet due.</summary>
    public async Task<TransactionResult> ProduceNowAsync(string productId, float shipX, float shipY, CancellationToken ct = default)
    {
        var refusal = OrderProduct(productId, shipX, shipY);
        if (refusal != RejectionReason.None) return Refused(NewId(), refusal);
        if (!ProductOrderDue) return Refused(_productOrders[^1].TransactionId, RejectionReason.SiteBusy);
        return (await DeliverProducedAsync(ct).ConfigureAwait(false))!.Value.Result;
    }

    public bool IsDockedAtRefinery(float shipX, float shipY) => SitesAt(shipX, shipY).Any(s => s.Service == SiteServices.Refine);

    /// <summary>
    /// Stable transaction id for one kill: the same sector instance, target wave and target always give the same id, so a
    /// retried or replayed grant is recognised as a duplicate by the transaction core (persisted with the profile) and paid
    /// once, while the same target in a later respawn wave is a new kill.
    /// </summary>
    public static string KillTransactionId(string sectorInstanceId, int wave, string targetId)
    {
        ArgumentException.ThrowIfNullOrEmpty(sectorInstanceId);
        ArgumentException.ThrowIfNullOrEmpty(targetId);
        ArgumentOutOfRangeException.ThrowIfNegative(wave);
        return StableId("kill", $"{sectorInstanceId}-{wave}-{targetId}");
    }

    private static string StableId(string kind, string identity)
    {
        var id = $"{kind}-{identity}";
        return id.Length <= ProfileInvariants.MaxTransactionIdLength
            ? id
            : $"{kind}-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id))).ToLowerInvariant();
    }

    /// <summary>
    /// Pays <see cref="KillReward"/> for a target the player destroyed (queue M7 slice, NEW reading of the raw [Cash]
    /// KillReward). Returns null when nothing is owed: no credits configured or another ship made the kill. Retry with the
    /// same arguments after a refusal; the stable id makes the grant idempotent across retries, reloads and relaunches.
    /// </summary>
    public Task<TransactionResult?> GrantKillRewardAsync(string sectorInstanceId, TargetKill kill, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(kill);
        var profileId = RequireProfile();
        if (KillReward.Credits <= 0 || kill.KillerShipId != WorldSimulation.PlayerShipId) return Task.FromResult<TransactionResult?>(null);
        return GrantAsync();

        async Task<TransactionResult?> GrantAsync() => await _processor.GrantRewardAsync(new TransactionContext(profileId, StationAccessVerified: false),
            new GrantRewardRequest(KillTransactionId(sectorInstanceId, kill.Wave, kill.TargetId), profileId, $"kill:{kill.TargetId}", KillReward.Credits,
                new Dictionary<string, int>()), ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Stable transaction id for one NPC ship kill: the same sector instance, sequence and NPC ship always give the same id, so a
    /// retried or replayed grant is recognised as a duplicate and paid once, while the same NPC ship in a later sector instance
    /// is a new kill. The distinct <c>npckill</c> kind keeps NPC ids from colliding with sector-target <c>kill</c> ids.
    /// </summary>
    public static string NpcKillTransactionId(string sectorInstanceId, long sequence, string npcShipId)
    {
        ArgumentException.ThrowIfNullOrEmpty(sectorInstanceId);
        ArgumentException.ThrowIfNullOrEmpty(npcShipId);
        ArgumentOutOfRangeException.ThrowIfNegative(sequence);
        // Length-prefix the string components: raw hyphen joining would let e.g. ("a-1", 2, "b") and
        // ("a", 1, "2-b") produce the same identity and suppress a legitimate second grant.
        return StableId("npckill", $"{sectorInstanceId.Length}:{sectorInstanceId}|{sequence.ToString(System.Globalization.CultureInfo.InvariantCulture)}|{npcShipId.Length}:{npcShipId}");
    }

    /// <summary>
    /// Pays <see cref="KillReward"/> for an NPC ship the player destroyed (M2-14, same NEW reading of the raw [Cash] KillReward
    /// as sector targets). Returns null when nothing is owed: no credits configured or another ship made the kill. Retry with
    /// the same arguments after a refusal; the stable id makes the grant idempotent across retries, reloads and relaunches.
    /// </summary>
    public Task<TransactionResult?> GrantKillRewardAsync(string sectorInstanceId, NpcKill kill, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(sectorInstanceId);
        ArgumentNullException.ThrowIfNull(kill);
        var profileId = RequireProfile();
        if (KillReward.Credits <= 0 || kill.KillerShipId != WorldSimulation.PlayerShipId) return Task.FromResult<TransactionResult?>(null);
        return GrantAsync();

        async Task<TransactionResult?> GrantAsync() => await _processor.GrantRewardAsync(new TransactionContext(profileId, StationAccessVerified: false),
            new GrantRewardRequest(NpcKillTransactionId(sectorInstanceId, kill.Sequence, kill.NpcShipId), profileId, $"npckill:{kill.NpcShipId}", KillReward.Credits,
                new Dictionary<string, int>()), ct).ConfigureAwait(false);
    }

    /// <summary>Stable transaction id for one pilot's payout from one pilot-versus-pilot kill: world instance, kill tick, victim and payee.</summary>
    public static string PilotKillTransactionId(string worldInstanceId, long tick, string victimId, string payeeId)
    {
        ArgumentException.ThrowIfNullOrEmpty(worldInstanceId);
        ArgumentException.ThrowIfNullOrEmpty(victimId);
        ArgumentException.ThrowIfNullOrEmpty(payeeId);
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        return StableId("pilotkill", $"{worldInstanceId}-{tick.ToString(System.Globalization.CultureInfo.InvariantCulture)}-{victimId}-{payeeId}");
    }

    /// <summary>
    /// The pilot's bounty now: the saved bounty, never below <c>[Bounty] Start</c> (a profile that never had one starts at it).
    /// Set <see cref="PilotKillRewards"/> and pass <see cref="PilotKillRewards.CreatePersistenceOptions"/> to the constructor.
    /// </summary>
    public int PilotBounty => (int)Math.Min(int.MaxValue, Math.Max(Profile?.Bounty ?? 0, PilotRewards?.Bounty.Start ?? 0));

    /// <summary>The emulator's player-kill reward rules (RT-F051); null when pilot kills are not rewarded in this session.</summary>
    public PilotKillRewards? PilotRewards { get; init; }

    /// <summary>
    /// Pays this pilot's share of a kill (killer or assist) once: the cash, bounty gain, points and experience in one idempotent
    /// transaction whose id is fixed by the world instance, kill tick, victim and payee. Returns null when the payout is empty
    /// (all four parts at or below zero), and an <see cref="RejectionReason.IdentityMismatch"/> refusal (nothing changed) when the
    /// payout names another pilot than the open profile. The payout is computed once when the kill is decided
    /// (<see cref="PilotKillRewards.Resolve"/>) and a retry passes the same payout, so the request fingerprint matches.
    /// </summary>
    public Task<TransactionResult?> GrantPilotKillPayoutAsync(string worldInstanceId, long tick, string victimId, PilotKillPayout payout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(payout);
        var profileId = RequireProfile();
        // The payout names its recipient (PilotKillRewards.Resolve): refuse one calculated for another pilot before anything is built
        // or credited, so B's share can never be applied to A's open profile (review R1-1, master 9.3 identity rule).
        if (string.IsNullOrEmpty(payout.PilotId) || !string.Equals(payout.PilotId, profileId, StringComparison.Ordinal))
            return Task.FromResult<TransactionResult?>(new TransactionResult(NewId(), TransactionStatus.Rejected, RejectionReason.IdentityMismatch, false, 0,
                new Dictionary<string, int>(), null, Profile?.Wallet ?? 0, Profile?.Revision ?? -1));
        if (payout.Cash <= 0 && payout.Bounty <= 0 && payout.Points <= 0 && payout.Experience <= 0) return Task.FromResult<TransactionResult?>(null);
        return GrantAsync();

        async Task<TransactionResult?> GrantAsync() => await _processor.GrantRewardAsync(new TransactionContext(profileId, StationAccessVerified: false),
            new GrantRewardRequest(PilotKillTransactionId(worldInstanceId, tick, victimId, payout.PilotId), profileId, $"pilotkill:{victimId}",
                Math.Max(0, payout.Cash), new Dictionary<string, int>(), Math.Max(0, payout.Bounty), payout.Points, payout.Experience), ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Saves the ship's hull and position to the profile (last write wins; no wallet or cargo change), marked with the coordinate
    /// version it was flown in (<see cref="ShipCondition.MapPixels"/> on the full-size map, the default) and, for the 60-second
    /// dock rule, when it last moved (<paramref name="stillSinceUtc"/>).
    /// </summary>
    /// <remarks>
    /// A failed profile write leaves the transaction core refusing every later change until the profile is read back from disk.
    /// Nothing on the ship-save path used to do that, so one failed save made every later ship save fail with
    /// <see cref="RejectionReason.ProfileNotOpen"/>: the hangar and the ship picker refused every switch until a relaunch, and the
    /// ship's damage was never saved, so the relaunch restored the older, healthier hull. A ship condition is the current truth
    /// (last write wins, and a save never touches credits or cargo), so after such a refusal the session reloads the profile once
    /// and saves the same condition again.
    /// </remarks>
    public async Task<ShipConditionResult> SaveShipAsync(float hull, float x, float y, float heading, int coordinateVersion = ShipCondition.MapPixels,
        DateTimeOffset? stillSinceUtc = null, CancellationToken ct = default)
    {
        var profileId = RequireProfile();
        var ship = new ShipCondition(hull, x, y, heading, coordinateVersion, stillSinceUtc);
        var context = new TransactionContext(profileId, StationAccessVerified: false);
        var result = await _processor.SaveShipConditionAsync(context, profileId, ship, ct).ConfigureAwait(false);
        if (!NeedsReload(result.Reason)) return result;
        var reload = await ReloadAsync(ct).ConfigureAwait(false);
        return reload.Succeeded ? await _processor.SaveShipConditionAsync(context, profileId, ship, ct).ConfigureAwait(false) : result;
    }

    /// <summary>Refusals after which the core's committed state is unknown until the profile is read back from disk.</summary>
    private static bool NeedsReload(RejectionReason reason) =>
        reason is RejectionReason.PersistenceFailed or RejectionReason.PersistenceConflict or RejectionReason.ProfileNotOpen;

    /// <summary>Buys a hull sold at the station (one of each); the player keeps flying the current ship until they select it.</summary>
    public Task<TransactionResult> BuyShipAsync(string hullId, float shipX, float shipY, CancellationToken ct = default) =>
        _trading.BuyShipAsync(RequireProfile(), shipX, shipY, new BuyShipRequest(NewId(), RequireProfile(), SiteFor(SiteServices.Store, shipX, shipY), hullId), ct);

    /// <summary>Makes an owned hull the active ship (the ship picker at load). The ship left behind keeps its saved condition.</summary>
    public Task<ShipConditionResult> SelectShipAsync(string hullId, CancellationToken ct = default) =>
        _processor.SelectShipAsync(new TransactionContext(RequireProfile(), StationAccessVerified: false), RequireProfile(), hullId, ct);

    /// <summary>
    /// Records the hand-chosen team (null: the balanced militia rule) and removes the join event's hold items in the same save
    /// (see <see cref="TeamSwitch.JoinHoldItemIds"/>); <paramref name="destination"/> (the warp's resolved ship condition) joins that save, so a failed save changes none of the three. The caller has already passed <see cref="TeamSwitch.Evaluate"/>.
    /// </summary>
    public Task<ShipConditionResult> SelectTeamAsync(int? team, ShipCondition? destination = null, CancellationToken ct = default) =>
        _processor.SelectTeamAsync(new TransactionContext(RequireProfile(), StationAccessVerified: false), RequireProfile(), team, TeamSwitch.JoinHoldItemIds, destination, ct);

    /// <summary>
    /// Changes ships in the hangar (Steve, November 4, 2026): only while docked at a team's home store, so a pilot cannot swap
    /// a ship out of a fight in open space. The ship left behind is parked with its saved condition, and the chosen one becomes
    /// active with the condition it was parked with; the caller then launches it from the dock and saves its position.
    /// </summary>
    public Task<ShipConditionResult> SwitchShipAsync(string hullId, float shipX, float shipY, CancellationToken ct = default)
    {
        RequireProfile();
        if (SitesAt(shipX, shipY).All(s => s.Service != SiteServices.Store))
            return Task.FromResult(new ShipConditionResult(false, RejectionReason.StationAccessDenied, Profile?.Revision ?? -1));
        return SelectShipAsync(hullId, ct);
    }

    /// <summary>
    /// Stable transaction id for one destruction of the active ship: the same world instance and destruction tick always give the
    /// same id, so a retry after a refusal, lost acknowledgement or reload is recognised as a duplicate and charged once.
    /// </summary>
    public static string DestructionTransactionId(string worldInstanceId, long tick)
    {
        ArgumentException.ThrowIfNullOrEmpty(worldInstanceId);
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        return StableId("destroyed", $"{worldInstanceId}-{tick.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
    }

    /// <summary>
    /// Records that the active ship was destroyed (Steve, Nov 3 2026): the core takes 20% of the credits held, once per
    /// destruction id, and puts the ship back at the spawn with a full hull; weapons and upgrades stay and the hold is emptied. Retry with the
    /// same arguments after a refusal.
    /// </summary>
    public Task<TransactionResult> RecordShipDestroyedAsync(string worldInstanceId, long tick, CancellationToken ct = default)
    {
        var profileId = RequireProfile();
        var hull = Profile?.ShipHullId ?? "";
        return _processor.RecordShipDestroyedAsync(new TransactionContext(profileId, StationAccessVerified: false),
            new ShipDestroyedRequest(DestructionTransactionId(worldInstanceId, tick), profileId, hull), ct);
    }

    /// <summary>
    /// Hull points the client restores for an applied repair (raw original amount read as hull points, NEW); a full repair
    /// restores <paramref name="maximumHull"/>, so a hull with more than the raw 50 points is still filled.
    /// </summary>
    public float RepairHullPoints(string repairId, float maximumHull) => Station.Repairs.FirstOrDefault(r => r.Id == repairId) switch
    {
        null => 0f,
        { RemovesUpgrade: true } => 0f,
        { RestoresFullHull: true } => maximumHull,
        var repair => repair.HullPoints,
    };

    private string RequireProfile() => ProfileId ?? throw new InvalidOperationException("No profile has been opened.");

    private static string NewId() => Guid.NewGuid().ToString("N");

    private static ProfileOpenOutcome Describe(ProfileLoadResult load, bool created)
    {
        var revision = load.Profile?.Revision ?? -1;
        var message = load.Status switch
        {
            ProfileLoadStatus.Loaded when created => "New profile created and saved.",
            ProfileLoadStatus.Loaded => $"Profile loaded (revision {revision}).",
            ProfileLoadStatus.RecoveredFromBackup => $"Primary save was unreadable; recovered revision {revision} from backup.",
            ProfileLoadStatus.NotFound => "No saved profile exists.",
            ProfileLoadStatus.Corrupt => "Saved profile is unreadable and was quarantined; station services are disabled.",
            ProfileLoadStatus.UnsupportedNewerVersion => "Saved profile was written by a newer build; station services are disabled.",
            ProfileLoadStatus.MigrationMissing => "Saved profile needs a migration this build lacks; station services are disabled.",
            _ => "Saved profile could not be read; station services are disabled.",
        };
        var detail = load.Succeeded || load.Diagnostics.Count == 0 ? "" : " " + load.Diagnostics[^1].Message;
        return new ProfileOpenOutcome(load.Succeeded, created, load.Status, revision, message + detail);
    }
}
