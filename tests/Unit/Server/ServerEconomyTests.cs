using System.Collections.Immutable;
using System.Numerics;
using System.Reflection;
using RogueTrader.Persistence;
using RogueTrader.Protocol;
using RogueTrader.Server;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;
using TransactionStatus = RogueTrader.Persistence.TransactionStatus;

namespace RogueTrader.UnitTests.Server;

/// <summary>
/// M3-10 server-side economy: the <see cref="ServerEconomy"/> facade binds <see cref="TradingService"/> to the authoritative
/// session, so the docking check reads the simulated ship's position at call time. Every number below is a NEW/provisional
/// test fixture, not game balance, unless a test says it reads original data.
/// </summary>
public sealed class ServerEconomyTests
{
    private const float DockRadius = 30f;    // NEW fixture dock radius, world units
    private const long Wallet = 1000;        // NEW fixture starting wallet
    private const float StationX = 0f, StationY = 0f; // NEW fixture station position; the ship spawns here

    private sealed class Rig
    {
        public required TransactionProcessor Proc { get; init; }
        public required ServerEconomy Economy { get; init; }
        public required AuthoritativeSession Session { get; init; }

        public PlayerProfile Snapshot => Proc.GetSnapshot(Fx.ProfileId)!;

        public static async Task<Rig> CreateAsync(bool openProfile = true, IEnumerable<(string Item, int Qty)>? held = null)
        {
            var options = new PersistenceOptions();
            var repo = new InMemoryProfileRepository(options);
            var initial = PlayerProfile.CreateNew(Fx.ProfileId, Wallet, Fx.Hull);
            if (held is not null)
                initial = initial with { Inventory = Items(held) };
            Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(initial)).Status);
            var proc = new TransactionProcessor(repo, new FixturePriceSource(), new FixtureCargoPolicy(), options,
                new FixedTimeProvider(new DateTimeOffset(2030, 1, 2, 3, 4, 5, TimeSpan.Zero)));
            if (openProfile) Assert.True((await proc.OpenProfileAsync(Fx.ProfileId)).Succeeded);
            var session = new AuthoritativeSession(new WorldSimulation(TestWorld.ExternalCatalog()));
            var stations = new StationDirectory([new StationSite(Fx.Station, StationX, StationY, DockRadius)]);
            return new Rig { Proc = proc, Economy = new ServerEconomy(proc, stations, session), Session = session };
        }

        private static ImmutableSortedDictionary<string, int> Items(IEnumerable<(string Item, int Qty)> items) =>
            ImmutableSortedDictionary.CreateRange(StringComparer.Ordinal,
                items.Select(i => new KeyValuePair<string, int>(i.Item, i.Qty)));
    }

    // The ship spawns at (0, 0) heading -π/2, so one unit of thrust moves it along -Y: toward the station from (0, 100),
    // away from it from (0, 0). One thrust tick adds 16870/100/60 ≈ 2.812 to the speed; the travelled distance after n
    // ticks is ≈ 0.04686·n·(n+1)/2 world units (NEW fixture arithmetic from data/ships/starter_interceptor.json).
    private static void ThrustTicks(AuthoritativeSession session, int ticks)
    {
        for (var tick = 1; tick <= ticks; tick++)
        {
            Assert.Equal(InputVerdict.Accepted, session.Submit(new PlayerInput((uint)tick, (uint)tick, 0, 1f, 0f, InputFlags.None)));
            session.Step();
        }
    }

    // ---- Docked trading -----------------------------------------------------------------------------------------

    [Fact]
    public async Task Buy_WhileDocked_ChargesOnceAndCreditsInventory()
    {
        var rig = await Rig.CreateAsync();

        var result = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 3));

        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(-30, result.CurrencyDelta);   // 3 × 10, NEW fixture price
        Assert.Equal(Wallet - 30, rig.Snapshot.Wallet);
        Assert.Equal(3, rig.Snapshot.Inventory[Fx.OreA]);
        Assert.Equal(1, rig.Snapshot.Revision);
    }

    [Fact]
    public async Task Buy_OutOfRange_IsRejectedAndNothingChanges()
    {
        var rig = await Rig.CreateAsync();
        Assert.True(rig.Session.RestorePlayer(new Vector2(0f, 900f), rig.Session.World.Player.Heading, rig.Session.World.Player.Hull));
        var before = rig.Snapshot;

        var result = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 1));

        Assert.Equal(RejectionReason.StationAccessDenied, result.Reason);
        Assert.Same(before, rig.Snapshot);
        Assert.Equal(Wallet, rig.Snapshot.Wallet);
    }

    [Fact]
    public async Task ReplayedRequest_ReturnsOriginalResultAndChargesOnce()
    {
        var rig = await Rig.CreateAsync();
        var id = Fx.NewId();

        var first = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(id, Fx.ProfileId, Fx.Station, Fx.OreA, 2));
        var replay = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(id, Fx.ProfileId, Fx.Station, Fx.OreA, 2));

        Assert.False(first.IsReplay);
        Assert.True(replay.IsReplay);
        Assert.Equal(first.CurrencyDelta, replay.CurrencyDelta);
        Assert.Equal(first.WalletAfter, replay.WalletAfter);
        Assert.Equal(Wallet - 20, rig.Snapshot.Wallet);
        Assert.Equal(2, rig.Snapshot.Inventory[Fx.OreA]);
        Assert.Equal(1, rig.Snapshot.Revision);
    }

    // ---- Position is read at call time --------------------------------------------------------------------------

    [Fact]
    public async Task PositionFollowsShip_ThrustIntoDockRange_MakesBuyDocked()
    {
        var rig = await Rig.CreateAsync();
        Assert.True(rig.Session.RestorePlayer(new Vector2(0f, 100f), rig.Session.World.Player.Heading, rig.Session.World.Player.Hull));

        var outOfRange = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 1));
        Assert.Equal(RejectionReason.StationAccessDenied, outOfRange.Reason);

        ThrustTicks(rig.Session, 60);   // ≈ 85.8 world units toward the station: 100 − 85.8 ≈ 14.2 ≤ 30
        Assert.True(Vector2.Distance(rig.Session.World.Player.Position, new Vector2(StationX, StationY)) <= DockRadius);

        var docked = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 1));

        Assert.Equal(TransactionStatus.Applied, docked.Status);
        Assert.Equal(Wallet - 10, rig.Snapshot.Wallet);
    }

    [Fact]
    public async Task PositionFollowsShip_ThrustAwayFromStation_BreaksDock()
    {
        var rig = await Rig.CreateAsync();
        var docked = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 1));
        Assert.Equal(TransactionStatus.Applied, docked.Status);

        ThrustTicks(rig.Session, 40);   // ≈ 38.4 world units away from the station: > 30
        Assert.True(rig.Session.World.Player.Position.Y < -DockRadius);

        var away = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 1));

        Assert.Equal(RejectionReason.StationAccessDenied, away.Reason);
        Assert.Equal(Wallet - 10, rig.Snapshot.Wallet);   // charged once, never again
    }

    // ---- Identity and profile state ------------------------------------------------------------------------------

    [Fact]
    public async Task RequestProfileId_DifferingFromAuthenticated_IsRejectedIdentityMismatch()
    {
        var rig = await Rig.CreateAsync();
        var before = rig.Snapshot;

        var result = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(Fx.NewId(), "fixture-profile-2", Fx.Station, Fx.OreA, 1));

        Assert.Equal(RejectionReason.IdentityMismatch, result.Reason);
        Assert.Same(before, rig.Snapshot);
    }

    [Fact]
    public async Task BeforeProfileIsOpened_IsRejectedProfileNotOpen()
    {
        var rig = await Rig.CreateAsync(openProfile: false);

        var result = await rig.Economy.BuyAsync(Fx.ProfileId, new BuyRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 1));

        Assert.Equal(RejectionReason.ProfileNotOpen, result.Reason);
        Assert.Null(rig.Proc.GetSnapshot(Fx.ProfileId));
    }

    // ---- API shape and constructor ------------------------------------------------------------------------------

    [Fact]
    public void ApiShape_ExposesEightOperationsWithoutClientSuppliedPositionOrPrice()
    {
        var methods = typeof(ServerEconomy).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.Equal(8, methods.Length);
        var expected = new (string Name, Type Request)[]
        {
            ("BuyAsync", typeof(BuyRequest)),
            ("SellAsync", typeof(SellRequest)),
            ("RepairAsync", typeof(RepairRequest)),
            ("RefineAsync", typeof(RefineRequest)),
            ("ProduceAsync", typeof(ProduceRequest)),
            ("BuyUpgradeAsync", typeof(BuyUpgradeRequest)),
            ("SellUpgradeAsync", typeof(SellUpgradeRequest)),
            ("BuyShipAsync", typeof(BuyShipRequest)),
        };
        foreach (var (name, requestType) in expected)
        {
            var method = methods.Single(m => m.Name == name);
            var parameters = method.GetParameters();
            Assert.Equal(3, parameters.Length);                                   // no position, price, balance or quantity parameter
            Assert.Equal(typeof(string), parameters[0].ParameterType);            // authenticatedProfileId
            Assert.Equal(requestType, parameters[1].ParameterType);               // the request record, passed through unchanged
            Assert.Equal(typeof(CancellationToken), parameters[2].ParameterType);
            Assert.True(parameters[2].IsOptional);
            Assert.Equal(typeof(Task<TransactionResult>), method.ReturnType);
        }
    }

    [Fact]
    public void Constructor_RejectsNullArguments()
    {
        var proc = new TransactionProcessor(new InMemoryProfileRepository(new PersistenceOptions()),
            new FixturePriceSource(), new FixtureCargoPolicy(), new PersistenceOptions());
        var session = new AuthoritativeSession(new WorldSimulation(TestWorld.ExternalCatalog()));
        var stations = new StationDirectory([new StationSite(Fx.Station, StationX, StationY, DockRadius)]);

        Assert.Throws<ArgumentNullException>(() => new ServerEconomy(null!, stations, session));
        Assert.Throws<ArgumentNullException>(() => new ServerEconomy(proc, null!, session));
        Assert.Throws<ArgumentNullException>(() => new ServerEconomy(proc, stations, null!));
    }

    [Fact]
    public async Task Operations_RejectNullAuthenticatedProfileId()
    {
        var rig = await Rig.CreateAsync();

        var ex = Assert.Throws<ArgumentNullException>(() => { _ = rig.Economy.BuyAsync(null!, new BuyRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 1)); });
        Assert.Equal("authenticatedProfileId", ex.ParamName);
        var ex2 = Assert.Throws<ArgumentNullException>(() => { _ = rig.Economy.SellAsync(null!, new SellRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 1)); });
        Assert.Equal("authenticatedProfileId", ex2.ParamName);
    }

    // ---- The facade never mutates the simulation -----------------------------------------------------------------

    [Fact]
    public async Task Repair_ChargesWalletButLeavesSimulationHullUntouched()
    {
        var rig = await Rig.CreateAsync();
        rig.Session.World.DamagePlayer(30f);   // hull 100 → 70, NEW fixture damage
        var hullBefore = rig.Session.World.Player.Hull;

        var result = await rig.Economy.RepairAsync(Fx.ProfileId, new RepairRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.RepairMinor));

        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(-40, result.CurrencyDelta);   // NEW fixture repair price
        Assert.Equal(Wallet - 40, rig.Snapshot.Wallet);
        Assert.Equal(hullBefore, rig.Session.World.Player.Hull);   // hull restoration stays a separate explicit server call
    }

    // ---- Delegation of the remaining operations ------------------------------------------------------------------

    [Fact]
    public async Task RemainingOperations_DelegateToTheProcessorUnchanged()
    {
        var rig = await Rig.CreateAsync(held: [(Fx.OreA, 4)]);

        var sell = await rig.Economy.SellAsync(Fx.ProfileId, new SellRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.OreA, 4));
        Assert.Equal(TransactionStatus.Applied, sell.Status);
        Assert.Equal(28, sell.CurrencyDelta);   // 4 × 7, NEW fixture price

        var upgrade = await rig.Economy.BuyUpgradeAsync(Fx.ProfileId, new BuyUpgradeRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.UpgradeX));
        Assert.Equal(TransactionStatus.Applied, upgrade.Status);
        Assert.Equal(-500, upgrade.CurrencyDelta);

        var resale = await rig.Economy.SellUpgradeAsync(Fx.ProfileId, new SellUpgradeRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.UpgradeX));
        Assert.Equal(TransactionStatus.Applied, resale.Status);
        Assert.Equal(350, resale.CurrencyDelta);

        var ship = await rig.Economy.BuyShipAsync(Fx.ProfileId, new BuyShipRequest(Fx.NewId(), Fx.ProfileId, Fx.Station, Fx.Hull2));
        Assert.Equal(TransactionStatus.Applied, ship.Status);
        Assert.Equal(-600, ship.CurrencyDelta);
        Assert.Contains(Fx.Hull2, rig.Snapshot.OwnedShips.Keys);

        Assert.Equal(Wallet + 28 - 500 + 350 - 600, rig.Snapshot.Wallet);
    }
}