using System.Text.Json.Nodes;
using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// Owned ships at the client boundary (Steve, Nov 3 2026): the shipped roster, hull prices at a station, ship selection and the
/// destruction penalty through <see cref="StationProfileSession"/>. Hull ids and prices below are NEW test fixtures.
/// </summary>
public sealed class OwnedShipSessionTests
{
    private const string Profile = "owned-ships-pilot";
    private const string Starter = "starter_interceptor";
    private const string SecondHull = "fixture-second-hull";

    private static string DataFile(params string[] parts) => Path.Combine([AppContext.BaseDirectory, "data", .. parts]);

    /// <summary>The shipped station, plus one NEW fixture hull for sale at a NEW fixture price and a NEW fixture starting wallet.</summary>
    private static StationDefinition StationSellingASecondHull()
    {
        var json = JsonNode.Parse(File.ReadAllText(DataFile("stations", "trading_outpost.json")))!.AsObject();
        json["startingWallet"] = 1000; // NEW test fixture wallet (the shipped outpost starts pilots at 0)
        // Replaces the shipped original hulls with one NEW fixture hull that has no requirement.
        json["ships"] = new JsonArray(new JsonObject { ["hullId"] = SecondHull, ["name"] = "Fixture Hull", ["price"] = 900, ["source"] = "NEW test fixture" });
        return StationDefinition.FromJson(json.ToJsonString());
    }

    private static async Task<StationProfileSession> OpenAsync(StationDefinition station, IProfileRepository? repo = null)
    {
        var session = new StationProfileSession(repo ?? new InMemoryProfileRepository(), station, Starter, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(Profile)).Succeeded);
        return session;
    }

    [Fact]
    public void TheShippedRosterFliesTheStarterAndEveryDefinitionMatchesItsHull()
    {
        var roster = ShipRoster.FromJson(File.ReadAllText(DataFile("ships", "roster.json")));
        Assert.Equal("2002", roster.StarterHullId); // the original Asp
        Assert.NotNull(roster.Find(Starter));       // older saves keep flying the Interceptor
        foreach (var entry in roster.Ships)
        {
            var shipJson = File.ReadAllText(DataFile("ships", entry.Definition));
            var catalog = GameCatalog.FromJson(shipJson, File.ReadAllText(DataFile("weapons", roster.WeaponDefinitionFor(GameCatalog.ShipFromJson(shipJson)))),
                File.ReadAllText(DataFile("sectors", "first_contact.json")));
            Assert.Equal(entry.HullId, catalog.Ship.Id);
        }
    }

    [Fact]
    public async Task ANewPilotChoosesTheirFirstShipOnceAndOnlyFromTheStartingShips()
    {
        var roster = ShipRoster.FromJson(File.ReadAllText(DataFile("ships", "roster.json")));
        var station = StationDefinition.FromJson(File.ReadAllText(DataFile("stations", "trading_outpost.json")));
        var repo = new InMemoryProfileRepository();
        var session = new StationProfileSession(repo, station, "2002", TestCargo.Capacity);

        // Opening creates nothing, and the legacy Interceptor or an unknown hull cannot be chosen.
        Assert.Equal(ProfileLoadStatus.NotFound, (await session.OpenAsync(Profile)).Status);
        Assert.Null(session.Profile);
        foreach (var refused in new[] { Starter, "9999" })
            Assert.False((await session.CreateInShipAsync(Profile, refused, roster)).Succeeded);
        Assert.Equal(ProfileLoadStatus.NotFound, (await session.OpenAsync(Profile)).Status);

        var chosen = await session.CreateInShipAsync(Profile, "2005", roster); // the Grazi Rak'Kir
        Assert.True(chosen.Succeeded && chosen.Created);
        Assert.Equal("2005", session.Profile!.ShipHullId);
        Assert.Equal(new[] { "2005" }, session.Profile.OwnedShips.Keys);
        Assert.Equal(station.StartingWallet, session.Profile.Wallet);

        // The race decides what the stores sell: Grazi mines, not Skithzar ones.
        Assert.Equal(RejectionReason.None, session.MunitionRefusal("1044"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.MunitionRefusal("1039"));

        // A second choice, from this or another session, is refused and changes nothing.
        var again = new StationProfileSession(repo, station, "2002", TestCargo.Capacity);
        Assert.False((await session.CreateInShipAsync(Profile, "2001", roster)).Succeeded);
        Assert.False((await again.CreateInShipAsync(Profile, "2001", roster)).Succeeded);
        Assert.True((await again.OpenAsync(Profile)).Succeeded);
        Assert.Equal("2005", again.Profile!.ShipHullId);
        Assert.Equal("2005", session.Profile!.ShipHullId);
    }

    /// <summary>A Terran pilot with everything a pilot can have: bought items, a second ship, a team, bounty, reputation, a parked ship.</summary>
    private static async Task<(StationProfileSession Session, StationDefinition Station, ShipRoster Roster)> VeteranAsync(IProfileRepository repo, TimeProvider? time = null)
    {
        var station = StationDefinition.FromJson(File.ReadAllText(DataFile("stations", "trading_outpost.json")));
        var veteran = PlayerProfile.CreateNew(Profile, 50_000, "2002") with { ChosenTeam = 4, Bounty = 700, Ship = new ShipCondition(20, 100, 200, 0) };
        veteran = veteran with
        {
            Inventory = veteran.Inventory.Add("2003", 5),
            Upgrades = veteran.Upgrades.Add(station.Upgrades[0].Id),
            Reputation = veteran.Reputation.Add("pirates", -3),
            OwnedShips = veteran.OwnedShips.Add("2001", new ShipCondition(10, 0, 0, 0)),
        };
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(veteran)).Status);
        var session = new StationProfileSession(repo, station, "2002", TestCargo.Capacity, time: time);
        Assert.True((await session.OpenAsync(Profile)).Succeeded);
        return (session, station, ShipRoster.FromJson(File.ReadAllText(DataFile("ships", "roster.json"))));
    }

    private static void AssertNewPilot(PlayerProfile profile, StationDefinition station, string hull)
    {
        Assert.Equal((hull, station.StartingWallet, 0L), (profile.ShipHullId, profile.Wallet, profile.Bounty));
        Assert.Equal(new[] { hull }, profile.OwnedShips.Keys);
        Assert.Null(profile.OwnedShips[hull]);
        Assert.Null(profile.Ship);
        Assert.Null(profile.ChosenTeam);
        Assert.Empty(profile.Inventory);
        Assert.Empty(profile.Upgrades);
        Assert.Empty(profile.Reputation);
    }

    [Fact]
    public async Task StartingOverMakesTheProfileANewPilotsInTheChosenShip_AndSurvivesARelaunch()
    {
        using var folder = new RogueTrader.UnitTests.Persistence.TempDirectory();
        StationDefinition station;
        long revision;
        using (var repo = FileProfileRepository.Open(folder.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var (session, definition, roster) = await VeteranAsync(repo);
            station = definition;
            var before = session.Profile!;
            // Only an original starting ship can be chosen, and a refusal changes nothing.
            foreach (var refused in new[] { Starter, "9999", "" }) Assert.Equal(RejectionReason.InvalidRequest, (await session.StartOverAsync(refused, roster)).Reason);
            Assert.Same(before, session.Profile);

            Assert.True((await session.StartOverAsync("2005", roster)).Saved);
            AssertNewPilot(session.Profile!, station, "2005");
            revision = session.Profile!.Revision;
            Assert.Equal(before.Revision + 1, revision);
            var entry = session.Profile.Ledger[^1];
            Assert.Equal((TransactionKind.StartOver, station.StartingWallet - 50_000, station.StartingWallet), (entry.Kind, entry.Delta, entry.BalanceAfter));
            Assert.Equal(RejectionReason.None, session.MunitionRefusal("1044")); // the new race decides what the stores sell
        }
        using var reopened = FileProfileRepository.Open(folder.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn);
        var next = new StationProfileSession(reopened, station, "2002", TestCargo.Capacity);
        Assert.True((await next.OpenAsync(Profile)).Succeeded);
        AssertNewPilot(next.Profile!, station, "2005");
        Assert.Equal(revision, next.Profile!.Revision);
    }

    [Fact]
    public async Task AFailedStartOverKeepsTheOldPilotWhole()
    {
        var repo = new RogueTrader.UnitTests.Persistence.FaultInjectingProfileRepository(new InMemoryProfileRepository());
        var (session, _, roster) = await VeteranAsync(repo);
        var before = session.Profile!;
        repo.Mode = RogueTrader.UnitTests.Persistence.FaultMode.FailBeforeWrite;
        Assert.Equal(RejectionReason.PersistenceFailed, (await session.StartOverAsync("2005", roster)).Reason);
        repo.Mode = RogueTrader.UnitTests.Persistence.FaultMode.None;
        Assert.True((await session.ReloadAsync()).Succeeded);
        RogueTrader.UnitTests.Persistence.ProfileAssert.Equivalent(before, session.Profile!);
    }

    /// <summary>The save is stored and still throws (#160 R2-1): the reset is found by its id, once, whether the profile can be read back at once or not.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AStartOverThatWasStoredButReportedAFailureIsFoundAndFinished(bool unreadableAtFirst)
    {
        var clock = new RogueTrader.UnitTests.Persistence.FixedTimeProvider(new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero));
        var inner = new InMemoryProfileRepository();
        var faults = new RogueTrader.UnitTests.Persistence.FaultInjectingProfileRepository(inner);
        var repo = new UnreadableRepository(faults);
        var (session, station, roster) = await VeteranAsync(repo, clock);
        var before = session.Profile!;
        var refinery = station.SitesOffering(SiteServices.Refine)[0];
        Assert.Equal(RejectionReason.None, session.OrderRefine(station.Refinery!.Recipes.First(r => r.InputItemId == "2003").Id, refinery.X, refinery.Y));

        faults.Mode = RogueTrader.UnitTests.Persistence.FaultMode.ThrowAfterWrite;
        repo.Unreadable = unreadableAtFirst;
        var result = await session.StartOverAsync("2005", roster);
        faults.Mode = RogueTrader.UnitTests.Persistence.FaultMode.None;
        if (unreadableAtFirst)
        {
            Assert.False(result.Saved);
            Assert.True(session.StartOverUnconfirmed);
            Assert.False((await session.ConfirmStartOverAsync()).Saved);
            Assert.True(session.StartOverUnconfirmed);
            Assert.False((await session.SaveShipAsync(20, 100, 200, 0)).Saved); // nothing of the old ship reaches the new pilot
            // The file is readable again when the window is closed (#160 R3-1): the old ship, its cargo and a reload are still refused.
            repo.Unreadable = false;
            Assert.False((await session.SaveShipAsync(20, 100, 200, 0)).Saved);
            Assert.NotEqual(TransactionStatus.Applied, (await session.GrantPickupAsync("world", new CargoPickup(1, "pile", "2008", 2, 9))).Status);
            Assert.False((await session.ReloadAsync()).Succeeded);
            Assert.False((await session.SaveShipAsync(20, 100, 200, 0)).Saved);
            Assert.True(session.StartOverUnconfirmed);
            var closed = new StationProfileSession(inner, station, "2002", TestCargo.Capacity);
            Assert.True((await closed.OpenAsync(Profile)).Succeeded);
            AssertNewPilot(closed.Profile!, station, "2005"); // no ship condition, no cargo
            result = await session.StartOverAsync("2001", roster); // settles the first reset and does not start another
        }
        Assert.True(result.Saved);
        Assert.False(session.StartOverUnconfirmed);
        AssertNewPilot(session.Profile!, station, "2005");
        Assert.Equal(before.Revision + 1, session.Profile!.Revision);
        Assert.Single(session.Profile.Ledger, e => e.Kind == TransactionKind.StartOver);
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Empty(session.RefineOrders);
        Assert.False(session.RefineOrderDue);

        var relaunched = new StationProfileSession(inner, station, "2002", TestCargo.Capacity);
        Assert.True((await relaunched.OpenAsync(Profile)).Succeeded);
        AssertNewPilot(relaunched.Profile!, station, "2005");
        Assert.Empty(relaunched.RefineOrders);
    }

    [Fact]
    public async Task AnUnconfirmedStartOverThatWasNotStoredLeavesTheOldPilotAndTheirOrders()
    {
        var faults = new RogueTrader.UnitTests.Persistence.FaultInjectingProfileRepository(new InMemoryProfileRepository());
        var repo = new UnreadableRepository(faults);
        var (session, station, roster) = await VeteranAsync(repo);
        var before = session.Profile!;
        var refinery = station.SitesOffering(SiteServices.Refine)[0];
        Assert.Equal(RejectionReason.None, session.OrderRefine(station.Refinery!.Recipes.First(r => r.InputItemId == "2003").Id, refinery.X, refinery.Y));
        faults.Mode = RogueTrader.UnitTests.Persistence.FaultMode.FailBeforeWrite;
        repo.Unreadable = true;
        Assert.False((await session.StartOverAsync("2005", roster)).Saved);
        Assert.True(session.StartOverUnconfirmed);
        repo.Unreadable = false;
        Assert.False((await session.ConfirmStartOverAsync()).Saved);
        Assert.False(session.StartOverUnconfirmed);
        RogueTrader.UnitTests.Persistence.ProfileAssert.Equivalent(before, session.Profile!);
        Assert.Single(session.RefineOrders);
    }

    /// <summary>A repository whose reads fail while <see cref="Unreadable"/> is set, as a locked save file does.</summary>
    private sealed class UnreadableRepository(IProfileRepository inner) : IProfileRepository
    {
        public bool Unreadable { get; set; }
        public Task<ProfileLoadResult> LoadAsync(string profileId, CancellationToken ct = default) =>
            Unreadable ? Task.FromResult(new ProfileLoadResult(ProfileLoadStatus.IoError, null, [])) : inner.LoadAsync(profileId, ct);
        public Task<ProfileSaveResult> CreateAsync(PlayerProfile initial, CancellationToken ct = default) => inner.CreateAsync(initial, ct);
        public Task<ProfileSaveResult> SaveAsync(PlayerProfile next, long expectedRevision, CancellationToken ct = default) => inner.SaveAsync(next, expectedRevision, ct);
    }

    /// <summary>
    /// The profile remembers only its latest transaction ids, so a reward older than that is no duplicate any more (#160 R2-2). What keeps it
    /// from the new pilot is that the client saves the sector twice without it first: then neither the file nor its backup lists it.
    /// </summary>
    [Fact]
    public async Task ARewardTooOldToBeADuplicateIsInNeitherSectorFileOnceTheOldPilotIsSettled()
    {
        using var folder = new RogueTrader.UnitTests.Persistence.TempDirectory();
        var station = StationDefinition.FromJson(File.ReadAllText(DataFile("stations", "trading_outpost.json")));
        var roster = ShipRoster.FromJson(File.ReadAllText(DataFile("ships", "roster.json")));
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, "2002", TestCargo.Capacity, new PersistenceOptions { IdempotencyWindow = 1 });
        Assert.True((await session.CreateInShipAsync(Profile, "2002", roster)).Succeeded);
        var (first, second) = (new CargoPickup(1, "pile", "2008", 2, 9), new CargoPickup(2, "pile", "2008", 1, 10));
        var store = new SectorStateStore(folder.Path);
        var world = new RogueTrader.Simulation.WorldSimulation(TestWorld.ExternalCatalog());
        void SaveSector(params CargoPickup[] owed) => store.Save(new SectorStateDocument("sector", store.UtcNow, world.CaptureSector(),
            owed.Select(p => new PendingPickupGrant(Profile, "world", p)).ToArray(), []));

        SaveSector(first, second);
        foreach (var pickup in new[] { first, second }) Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("world", pickup)).Status);
        SaveSector();
        SaveSector();
        Assert.True((await session.StartOverAsync("2005", roster)).Saved);

        var sector = world.CaptureSector().SectorId;
        Assert.Empty(store.Load(sector).Document!.PendingPickups);
        var primary = Directory.GetFiles(folder.Path, "*.sector.json", SearchOption.AllDirectories).Single();
        File.WriteAllText(primary, "broken");
        var recovered = store.Load(sector);
        Assert.Equal(SectorStateLoadStatus.RecoveredFromBackup, recovered.Status);
        Assert.Empty(recovered.Document!.PendingPickups);

        // Why that matters: the newest id is still a duplicate, the evicted one would be paid.
        Assert.True((await session.GrantPickupAsync("world", second)).IsReplay);
        Assert.False((await session.GrantPickupAsync("world", first)).IsReplay);
    }

    [Fact]
    public async Task NothingTheOldPilotEarnedOrOrderedReachesTheNewOne()
    {
        var clock = new RogueTrader.UnitTests.Persistence.FixedTimeProvider(new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero));
        var (session, station, roster) = await VeteranAsync(new InMemoryProfileRepository(), clock);
        // A pickup already saved to the old pilot, and a refinery order still running.
        var pickup = new CargoPickup(1, "pile", "2008", 2, 9);
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("world", pickup)).Status);
        var refinery = station.SitesOffering(SiteServices.Refine)[0];
        var timed = station.Refinery!.Recipes.First(r => r.InputItemId == "2003");
        Assert.Equal(RejectionReason.None, session.OrderRefine(timed.Id, refinery.X, refinery.Y));

        Assert.True((await session.StartOverAsync("2005", roster)).Saved);

        // A saved pickup whose id the profile still remembers stays a duplicate.
        Assert.True((await session.GrantPickupAsync("world", pickup)).IsReplay);
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.False(session.RefineOrderDue);
        Assert.Empty(session.RefineOrders);
        AssertNewPilot(session.Profile!, station, "2005");
    }

    [Theory]
    [InlineData("""{ "starterHullId": "a", "ships": [ { "hullId": "a", "definition": "a.json" } ], "startingShips": [ { "hullId": "b", "race": "R", "description": "D" } ] }""")]
    [InlineData("""{ "starterHullId": "a", "ships": [ { "hullId": "a", "definition": "a.json" } ], "startingShips": [ { "hullId": "a", "race": "", "description": "D" } ] }""")]
    [InlineData("""{ "starterHullId": "a", "ships": [ { "hullId": "a", "definition": "a.json" } ], "startingShips": [ { "hullId": "a", "race": "R", "description": "D" }, { "hullId": "a", "race": "R", "description": "D" } ] }""")]
    [InlineData("""{ "starterHullId": "a", "ships": [] }""")]
    [InlineData("""{ "starterHullId": "b", "ships": [ { "hullId": "a", "definition": "a.json" } ] }""")]
    [InlineData("""{ "starterHullId": "a", "ships": [ { "hullId": "a", "definition": "a.json" }, { "hullId": "a", "definition": "b.json" } ] }""")]
    [InlineData("""{ "starterHullId": "a", "ships": [ { "hullId": "a", "definition": "../a.json" } ] }""")]
    [InlineData("""{ "starterHullId": "a", "ships": [ { "hullId": "a", "definition": "a.txt" } ] }""")]
    public void ARosterWithoutItsStarterDuplicatesOrUnsafePathsIsRefused(string json) =>
        Assert.ThrowsAny<Exception>(() => ShipRoster.FromJson(json));

    [Fact]
    public void TheShippedStationRoundTripsItsHullsAndPrices()
    {
        var text = File.ReadAllText(DataFile("stations", "trading_outpost.json"));
        var station = StationDefinition.FromJson(text);
        Assert.Equal(text.ReplaceLineEndings("\n"), station.ToJson());
        Assert.Equal(12, station.Ships!.Count);
        var table = station.CreatePriceTable();
        Assert.All(station.Ships, s => Assert.True(table.TryGetShipPrice(station.StationId, s.HullId, out var p) && p == s.Price));
        Assert.False(table.TryGetShipPrice(station.StationId, Starter, out _)); // the Interceptor is not sold
    }

    [Fact]
    public async Task ANewPilotOwnsTheStarterAndCanBuyAndFlyASecondHullThatKeepsEachShipsCondition()
    {
        var station = StationSellingASecondHull();
        var session = await OpenAsync(station);
        Assert.Equal(new[] { Starter }, session.Profile!.OwnedShips.Keys);
        Assert.True(station.CreatePriceTable().TryGetShipPrice(station.StationId, SecondHull, out var price) && price == 900);
        Assert.Equal("Fixture Hull", station.NameOf(SecondHull));

        // Away from the station the purchase is refused; docked at the spawn it goes through.
        var far = await session.BuyShipAsync(SecondHull, station.X + 10_000, station.Y);
        Assert.Equal(RejectionReason.StationAccessDenied, far.Reason);
        var bought = await session.BuyShipAsync(SecondHull, station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(station.StartingWallet - 900, session.Profile!.Wallet);
        Assert.Equal(RejectionReason.ShipAlreadyOwned, (await session.BuyShipAsync(SecondHull, station.X, station.Y)).Reason);

        Assert.True((await session.SaveShipAsync(60, 5, 6, 0.5f)).Saved);
        Assert.True((await session.SelectShipAsync(SecondHull)).Saved);
        Assert.Equal(SecondHull, session.Profile!.ShipHullId);
        Assert.Null(session.Profile.Ship);
        Assert.Equal(new ShipCondition(60, 5, 6, 0.5f), session.Profile.OwnedShips[Starter]);
        Assert.Equal(RejectionReason.ShipNotOwned, (await session.SelectShipAsync("fixture-unowned")).Reason);
    }

    [Fact]
    public async Task TheHangar_SwitchesShipsOnlyWhileDockedAtAHomeStore()
    {
        // Steve, Nov 4 2026: a pilot can change to another owned ship, from the hangar of a team's home store.
        var station = StationSellingASecondHull();
        var session = await OpenAsync(station);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync(SecondHull, station.X, station.Y)).Status);
        Assert.True((await session.SaveShipAsync(42, station.X, station.Y, 1f)).Saved);
        var before = session.Profile!;

        // Open space, a Trading Post and a Repair Dock have no hangar: refused, nothing saved.
        var post = station.SitesOffering(SiteServices.Trade)[0];
        var dock = station.SitesOffering(SiteServices.Repair)[0];
        foreach (var (x, y) in new[] { (station.X + 10_000, station.Y), (post.X, post.Y), (dock.X, dock.Y) })
            Assert.Equal(RejectionReason.StationAccessDenied, (await session.SwitchShipAsync(SecondHull, x, y)).Reason);
        Assert.Same(before, session.Profile);

        // At the home store the switch goes through and parks the ship flown in with its condition.
        var switched = await session.SwitchShipAsync(SecondHull, station.X, station.Y);
        Assert.True(switched.Saved);
        Assert.Equal(SecondHull, session.Profile!.ShipHullId);
        Assert.Equal(new ShipCondition(42, station.X, station.Y, 1f), session.Profile.OwnedShips[Starter]);
        Assert.Equal(RejectionReason.ShipNotOwned, (await session.SwitchShipAsync("fixture-unowned", station.X, station.Y)).Reason);

        // Every team's store has a hangar, so a pilot can switch back at another team's station too.
        var otherStore = station.SitesOffering(SiteServices.Store)[^1];
        Assert.True((await session.SwitchShipAsync(Starter, otherStore.X, otherStore.Y)).Saved);
        Assert.Equal(Starter, session.Profile!.ShipHullId);
        Assert.Equal(new ShipCondition(42, station.X, station.Y, 1f), session.Profile.Ship);
        Assert.Equal(Starter, session.Profile.ShipHullId);
    }

    [Theory]
    [InlineData(false)] // the write failed before anything was stored
    [InlineData(true)]  // the write was stored, then the acknowledgement was lost
    public async Task TheHangar_StillSwitchesAfterAFailedShipSave_AndParksTheLatestHull(bool writeLanded)
    {
        var fault = writeLanded ? RogueTrader.UnitTests.Persistence.FaultMode.ThrowAfterWrite : RogueTrader.UnitTests.Persistence.FaultMode.FailBeforeWrite;
        // Hangar save bug: one failed profile write in flight left the core waiting for a reload that the ship-save path never
        // made, so every later ship save failed (ProfileNotOpen), the hangar refused every switch until a relaunch, and the
        // damage taken since was never saved (the relaunch restored a healthier hull).
        var station = StationSellingASecondHull();
        var repo = new RogueTrader.UnitTests.Persistence.FaultInjectingProfileRepository(new InMemoryProfileRepository());
        var session = await OpenAsync(station, repo);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync(SecondHull, station.X, station.Y)).Status);
        Assert.True((await session.SaveShipAsync(50, station.X + 3_000, station.Y, 0f)).Saved);

        // A periodic save in flight hits a failed write.
        repo.Mode = fault;
        var failed = await session.SaveShipAsync(40, station.X + 2_000, station.Y, 0.5f);
        repo.Mode = RogueTrader.UnitTests.Persistence.FaultMode.None;
        if (writeLanded) Assert.True(failed.Saved); // the write landed; the session read it back and acknowledged it
        else Assert.False(failed.Saved); // nothing was stored

        // The disk is fine again: the next save goes through, without a relaunch, and the hull taken since is kept.
        var docked = await session.SaveShipAsync(25, station.X, station.Y, 1f);
        Assert.True(docked.Saved, $"The ship save after a failed write must recover, got {docked.Reason}.");
        Assert.Equal(new ShipCondition(25, station.X, station.Y, 1f), session.Profile!.Ship);

        // So the hangar switch goes through and parks the ship exactly as it docked, never the older, healthier save.
        var switched = await session.SwitchShipAsync(SecondHull, station.X, station.Y);
        Assert.True(switched.Saved, $"The hangar switch must not stay refused after a recovered save, got {switched.Reason}.");
        Assert.Equal(SecondHull, session.Profile!.ShipHullId);
        Assert.Equal(new ShipCondition(25, station.X, station.Y, 1f), session.Profile.OwnedShips[Starter]);

        // And that is what is on disk: a relaunch sees the same parked hull.
        var relaunched = await OpenAsync(station, repo);
        Assert.Equal(SecondHull, relaunched.Profile!.ShipHullId);
        Assert.Equal(new ShipCondition(25, station.X, station.Y, 1f), relaunched.Profile.OwnedShips[Starter]);
    }

    [Fact]
    public async Task EveryOwnedShipMovesOntoTheMapOnItsOwn_EvenAfterAFailedProfileWrite()
    {
        // Review R1-2 on #118: the coordinate version belongs to each saved ship, not to the sector load.
        var station = StationSellingASecondHull();
        var repo = new RogueTrader.UnitTests.Persistence.FaultInjectingProfileRepository(new InMemoryProfileRepository());
        var session = await OpenAsync(station, repo);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync(SecondHull, station.X, station.Y)).Status);
        var map = TestWorld.RogueMap;
        var spawn = new System.Numerics.Vector2(1888, 1728);

        // Both ships were last saved in the old practice sector (as every schema 6 save was).
        Assert.True((await session.SaveShipAsync(30, 120, -80, 0.5f, ShipCondition.LegacyPracticeSector)).Saved);
        Assert.True((await session.SelectShipAsync(SecondHull)).Saved);
        Assert.True((await session.SaveShipAsync(20, -50, 60, 1f, ShipCondition.LegacyPracticeSector)).Saved);

        // The sector is saved on the map, then the profile write fails: the ship is still a practice-sector ship and starts at
        // the spawn with its hull and heading, instead of standing at (-50, 60) on the map.
        repo.Mode = RogueTrader.UnitTests.Persistence.FaultMode.FailBeforeWrite;
        Assert.False((await session.SaveShipAsync(20, 1900, 1700, 1f)).Saved);
        Assert.True((await session.ReloadAsync()).Succeeded);
        repo.Mode = RogueTrader.UnitTests.Persistence.FaultMode.None;
        var active = session.Profile!.Ship!;
        Assert.Equal((20f, 1f, ShipCondition.LegacyPracticeSector), (active.Hull, active.Heading, active.CoordinateVersion));
        Assert.Equal(spawn, ShipPlacement.Position(active, map, spawn));

        // The parked starter moves on its own when it is next flown, whichever ship moved first.
        Assert.True((await session.SaveShipAsync(20, 1900, 1700, 1f)).Saved); // flown on the map now
        Assert.Equal(new System.Numerics.Vector2(1900, 1700), ShipPlacement.Position(session.Profile!.Ship!, map, spawn));
        Assert.True((await session.SelectShipAsync(Starter)).Saved);
        var starter = session.Profile!.Ship!;
        Assert.Equal((30f, 0.5f, ShipCondition.LegacyPracticeSector), (starter.Hull, starter.Heading, starter.CoordinateVersion));
        Assert.Equal(spawn, ShipPlacement.Position(starter, map, spawn));
        Assert.Equal(ShipCondition.MapPixels, session.Profile.OwnedShips[SecondHull]!.CoordinateVersion);
        // Without a map (the practice sector) a practice-sector position is used as saved, and a map position is not.
        Assert.Equal(new System.Numerics.Vector2(120, -80), ShipPlacement.Position(starter, null, spawn));
        Assert.Equal(spawn, ShipPlacement.Position(session.Profile.OwnedShips[SecondHull]!, null, spawn));
    }

    [Fact]
    public async Task EachShipCarriesItsOwnHoldCap()
    {
        var session = await OpenAsync(StationSellingASecondHull());
        var heavy = session.Station.Goods.Where(g => g.UnitWeight > 0).MaxBy(g => g.UnitWeight)!;
        session.FlyShip(heavy.UnitWeight - 1); // a hold that cannot take even one unit
        var refused = await session.GrantPickupAsync(Guid.NewGuid().ToString("N"), new CargoPickup(0, "fixture-pile", heavy.Id, 1, 0));
        Assert.Equal(RejectionReason.CargoCapacityExceeded, refused.Reason);
        session.FlyShip(TestCargo.Capacity);
        var accepted = await session.GrantPickupAsync(Guid.NewGuid().ToString("N"), new CargoPickup(0, "fixture-pile", heavy.Id, 1, 0));
        Assert.Equal(TransactionStatus.Applied, accepted.Status);
    }

    [Fact]
    public async Task ADestructionCostsTwentyPercentOnceAcrossARelaunch()
    {
        using var dir = new RogueTrader.UnitTests.Persistence.TempDirectory();
        var station = StationSellingASecondHull();
        long expected;
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(station, repo);
            var wallet = session.Profile!.Wallet;
            Assert.True((await session.SaveShipAsync(30, 7, 8, 0)).Saved);
            var result = await session.RecordShipDestroyedAsync("world-a", 1234);
            Assert.Equal(TransactionStatus.Applied, result.Status);
            expected = wallet - wallet / 5;
            Assert.Equal(expected, session.Profile!.Wallet);
            Assert.Null(session.Profile.Ship);
        }
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(station, repo);
            var replay = await session.RecordShipDestroyedAsync("world-a", 1234);
            Assert.True(replay.IsReplay);
            Assert.Equal(expected, session.Profile!.Wallet);
        }
        Assert.NotEqual(StationProfileSession.DestructionTransactionId("world-a", 1234), StationProfileSession.DestructionTransactionId("world-a", 1235));
        Assert.NotEqual(StationProfileSession.DestructionTransactionId("world-a", 1234), StationProfileSession.DestructionTransactionId("world-b", 1234));
    }

    [Fact]
    public void DamageDestroysThePlayerAtZeroAndNeverBelow()
    {
        var world = new WorldSimulation(TestWorld.ExternalCatalog());
        var maximum = world.Player.Definition.Defense.MaximumHull;
        Assert.Equal(10, world.DamagePlayer(10));
        Assert.Equal(maximum - 10, world.Player.Hull);
        Assert.Equal(maximum - 10, world.DamagePlayer(float.MaxValue));
        Assert.True(world.Player.IsDestroyed);
        Assert.Equal(0, world.Player.Hull);
        Assert.Throws<ArgumentOutOfRangeException>(() => world.DamagePlayer(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.DamagePlayer(float.NaN));
    }
}
