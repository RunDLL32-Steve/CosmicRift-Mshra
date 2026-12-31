using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F061 meteor showers: the four Rogue.lio hide rows that place VEH 402, read with the emulator's hide loop, and the shower firing
/// lead-aimed ITM 1007 meteors at the player. The readings that are NEW are listed in the derived data; RT-F061 stays open.
/// </summary>
public sealed class MeteorShowerTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));
    private static MeteorShowerCatalog LoadShowers() => MeteorShowerCatalog.FromJson(Data("hazards", "meteor_showers.json"));

    private static string CommittedPath =>
        Path.Combine(OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found."), "data", "hazards", "meteor_showers.json");

    // NEW fixture meteor: fast, short-lived and harmless enough to count hits.
    private static readonly WeaponDefinition Meteor = new()
    {
        Id = "1007", Name = "Meteor", MuzzleVelocity = 600, ProjectileRadius = 10, LifetimeSeconds = 5, Damage = 15, ShieldDrain = 750, EnergyCost = 0,
        InheritsShipVelocity = false,
    };

    private static MeteorShowerCatalog Catalog(MeteorShowerSpawnDefinition spawn, long lifetimeTicks = 300, float fireRadius = 20000, int interval = 21) =>
        new(new MeteorShowerDefinition("402", fireRadius, interval, lifetimeTicks, Meteor), [spawn], 7);

    // A point area 400 units ahead of the practice sector's spawn, attempting every 60 ticks.
    private static MeteorShowerSpawnDefinition Spawn(string id = "46", float minDistance = 0, int maxInLevel = 3, int attempt = 60, int succeed = 60,
        float x = 0, float y = -400) => new(id, x, y, 0, 0, attempt, succeed, MinPlayerDistance: minDistance, MaxInLevel: maxInLevel,
        Announcement: "Meteor Shower Detected!");

    private static WorldSimulation World(MeteorShowerCatalog? meteors) => new(TestWorld.ExternalCatalog(), meteors: meteors);

    private static void Run(WorldSimulation world, int ticks)
    {
        for (var i = 0; i < ticks; i++) world.Tick(default);
    }

    // ---- Derived data ------------------------------------------------------------------------------------------------

    [RequiresOriginalAssetsFact]
    public void CommittedMeteorShowers_MatchPinnedOriginals()
    {
        var derived = OriginalMeteorShowerBuilder.Build(OriginalAssets.Root!).ToJson();
        if (Environment.GetEnvironmentVariable("RT_WRITE_DERIVED_METEORS") == "1") File.WriteAllText(CommittedPath, derived);
        Assert.Equal(derived, File.ReadAllText(CommittedPath).ReplaceLineEndings("\n"));
    }

    [RequiresOriginalAssetsFact]
    public void OriginalMeteorShowerRows_AreTheFourActor402Hides()
    {
        var rows = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);

        Assert.Equal(new[] { 18, 49, 52, 57 }, rows.Select(r => r.Row));
        Assert.Equal(new[] { 46, 80, 83, 13 }, rows.Select(r => r.Id));
        Assert.Equal(rows.Count, rows.Select(r => r.Row).Distinct().Count());
        Assert.Equal(rows.Count, rows.Select(r => r.Id).Distinct().Count());
        Assert.Equal(new[] { "MeteorShowerA", "MeteorShowerB", "MeteorShowerC", "MeteorShowerD" }, rows.Select(r => r.Name));
        // Type 5 v23, 28 fields: the loader throws on any other shape, and keeps f[4..22] and f[24..27] raw (f[23] is the announcement).
        Assert.All(rows, r =>
        {
            Assert.Equal(23, r.Raw.Count);
            Assert.Equal(Enumerable.Range(4, 19).Concat(new[] { 24, 25, 26, 27 }), r.Raw.Select(f => f.FieldIndex));
            Assert.Equal((16064, 13872, 15000, 15000), (r.F(4), r.F(5), r.F(6), r.F(7)));
            Assert.Equal((0, -3, 1, 1, 0, 500, 500, 99999, -1, 3), (r.F(8), r.F(9), r.F(10), r.F(13), r.F(14), r.F(15), r.F(16), r.F(17), r.F(18), r.F(19)));
            Assert.Equal(-402, r.F(20));
            Assert.Equal((0, 0, 0, 9999, 0, 0), (r.F(21), r.F(22), r.F(24), r.F(25), r.F(26), r.F(27)));
            Assert.Equal("Meteor Shower Detected!", r.Announcement);
        });
        Assert.Equal(new[] { (6000, 6000), (6000, 12000), (3000, 6000), (3000, 6000) }, rows.Select(r => (r.F(11), r.F(12))));
        // RT-F335 (row 49, id 80) and RT-F338 (row 52, id 83): same geometry, different delay pairs.
        var b = rows.Single(r => r.Row == 49);
        Assert.Equal((80, "MeteorShowerB"), (b.Id, b.Name));
        Assert.Equal((16064, 13872, 15000, 15000, 6000, 12000), (b.F(4), b.F(5), b.F(6), b.F(7), b.F(11), b.F(12)));
        var c = rows.Single(r => r.Row == 52);
        Assert.Equal((83, "MeteorShowerC"), (c.Id, c.Name));
        Assert.Equal((16064, 13872, 15000, 15000, 3000, 6000), (c.F(4), c.F(5), c.F(6), c.F(7), c.F(11), c.F(12)));
    }

    [Fact]
    public void ShippedMeteorShowers_ReadTheRawFieldsAsTheEmulatorDoes()
    {
        var catalog = LoadShowers();

        Assert.Equal(4, catalog.Spawns.Count);
        Assert.All(catalog.Spawns, s =>
        {
            Assert.Equal((16016f, 13824f, 15000f, 15000f), (s.X, s.Y, s.Width, s.Height));
            Assert.Equal((500f, 0f, 3), (s.MinPlayerDistance, s.MaxPlayerDistance, s.MaxInLevel));
            Assert.Equal("Meteor Shower Detected!", s.Announcement);
        });
        // f[11]/f[12] are tenths of a second: 6000 = 600 s = 36,000 ticks.
        Assert.Equal((36000, 36000), (catalog.Spawns.Single(s => s.Id == "46").AttemptTicks, catalog.Spawns.Single(s => s.Id == "46").SucceedTicks));
        // RT-F335 (id 80, row 49) and RT-F338 (id 83, row 52): centre moved by the -48 offset, delays x6.
        var b = catalog.Spawns.Single(s => s.Id == "80");
        Assert.Equal((16016f, 13824f, 15000f, 15000f, 36000, 72000), (b.X, b.Y, b.Width, b.Height, b.AttemptTicks, b.SucceedTicks));
        Assert.Equal((1, 1, 0, 500, 500f, 0f, -1, 3, "Meteor Shower Detected!"),
            (b.InitialCount, b.Probability, b.MinPlayers, b.MaxPlayers, b.MinPlayerDistance, b.MaxPlayerDistance, b.MaxInArea, b.MaxInLevel, b.Announcement));
        var c = catalog.Spawns.Single(s => s.Id == "83");
        Assert.Equal((16016f, 13824f, 15000f, 15000f, 18000, 36000), (c.X, c.Y, c.Width, c.Height, c.AttemptTicks, c.SucceedTicks));
        Assert.Equal((1, 1, 0, 500, 500f, 0f, -1, 3, "Meteor Shower Detected!"),
            (c.InitialCount, c.Probability, c.MinPlayers, c.MaxPlayers, c.MinPlayerDistance, c.MaxPlayerDistance, c.MaxInArea, c.MaxInLevel, c.Announcement));
        var shower = catalog.Shower;
        Assert.Equal(("402", 20000f, 21), (shower.VehicleId, shower.FireRadius, shower.FireIntervalTicks));
        Assert.Equal(300, shower.LifetimeTicks); // RemoveGlobalTimer 5 read as seconds (NEW, Steve's call pending)
        Assert.Equal(("1007", 15f, 750f, DamageType.Kinetic), (shower.Meteor.Id, shower.Meteor.Damage, shower.Meteor.ShieldDrain, shower.Meteor.DamageType));
        // The emulator's projectile units (G10 W2/W3): 4250 thousandths of a pixel per 10 ms = 425 px/s; 2000 x 10 ms = 20 s.
        Assert.Equal(425f, shower.Meteor.MuzzleVelocity);
        Assert.Equal(20f, shower.Meteor.LifetimeSeconds);
        // NEW hit radius: proximity 56 at the Plasma Cannon's provisional 3-for-4 scale.
        Assert.Equal(MathF.Round(56 * 3f / 4, 3), shower.Meteor.ProjectileRadius);
    }

    // A synthetic type 5 v23, 28-field row placing VEH 402, with the announcement padded inside its quotes.
    private static string SyntheticRow(string version = "v23", int fieldCount = 28)
    {
        var fields = Enumerable.Repeat("0", fieldCount).ToArray();
        fields[0] = "5";
        fields[1] = version;
        fields[2] = "80";
        fields[3] = "\"MeteorShowerB\"";
        if (fieldCount > 20) fields[20] = "-402";
        if (fieldCount > 23) fields[23] = "\"  Meteor Shower Detected!  \"";
        return string.Join(",", fields);
    }

    [Fact]
    public void SyntheticType5Row_TrimsAnnouncementAndRejectsWrongShape()
    {
        var rows = OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(SyntheticRow(), "LIO/Rogue.lio"));
        var row = Assert.Single(rows);
        Assert.Equal((1, 80), (row.Row, row.Id)); // row is the physical line, 1-based
        Assert.Equal("Meteor Shower Detected!", row.Announcement);
        Assert.Throws<OriginalDataException>(() =>
            OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(SyntheticRow(version: "v22"), "LIO/Rogue.lio")));
        Assert.Throws<OriginalDataException>(() =>
            OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(SyntheticRow(fieldCount: 27), "LIO/Rogue.lio")));
        // f[23] is the announcement, not a raw integer field; out-of-range indexes are rejected the same way.
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        Assert.Throws<InvalidOperationException>(() => row.F(999));
        // Loading the same text again gives the same row, not a duplicate or a different one.
        var again = OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(SyntheticRow(), "LIO/Rogue.lio"));
        Assert.Equal(rows.Select(r => (r.Row, r.Id, r.Name, r.Announcement)),
            again.Select(r => (r.Row, r.Id, r.Name, r.Announcement)));
        Assert.Equal(rows.Select(r => r.Raw.Select(f => (f.FieldIndex, f.Value))),
            again.Select(r => r.Raw.Select(f => (f.FieldIndex, f.Value))));
    }

    [Fact]
    public void ShippedMeteorShowerSpawns_AreReadOnly()
    {
        var catalog = LoadShowers();
        Assert.Throws<NotSupportedException>(() => ((System.Collections.IList)catalog.Spawns).Add(null!));
    }

    // ---- Spawning ----------------------------------------------------------------------------------------------------

    [Fact]
    public void FirstTick_PlacesAShowerAndAnnouncesIt()
    {
        var world = World(Catalog(Spawn()));
        Run(world, 1);

        var shower = Assert.Single(world.MeteorShowers);
        Assert.Equal(new Vector2(0, -400), shower.Position);
        Assert.Equal("meteor-shower:46:1", shower.Id);
        var appeared = Assert.Single(world.MeteorShowerEvents);
        Assert.Equal(("Meteor Shower Detected!", shower.Id, 1L), (appeared.Announcement, appeared.ShowerId, appeared.Tick));
    }

    [Fact]
    public void NoShower_WhileThePlayerIsNearTheAreaCentre()
    {
        var world = World(Catalog(Spawn(minDistance: 500)));
        Run(world, 200);

        Assert.Empty(world.MeteorShowers);
        Assert.Empty(world.MeteorShowerEvents);
    }

    [Fact]
    public void ShowersStopAtTheSectorLimit_CountingEveryShower()
    {
        var spawns = new[] { Spawn("a", maxInLevel: 3), Spawn("b", maxInLevel: 3, x: 300) };
        var world = World(new MeteorShowerCatalog(new MeteorShowerDefinition("402", 20000, 21, 0, Meteor), spawns, 1));
        Run(world, 60 * 10);

        Assert.Equal(3, world.MeteorShowers.Count);
        Assert.Equal(3, world.MeteorShowerEvents.Count);
    }

    [Fact]
    public void AShower_IsRemovedWhenItsTimeIsUp()
    {
        var world = World(Catalog(Spawn(attempt: 100000, succeed: 100000), lifetimeTicks: 300));
        Run(world, 300);
        Assert.Single(world.MeteorShowers);
        Run(world, 1);
        Assert.Empty(world.MeteorShowers);
    }

    [Fact]
    public void NoSpawnersOrNoCatalog_NoShowers()
    {
        var world = World(null);
        Run(world, 100);
        Assert.Empty(world.MeteorShowers);
        Assert.Null(world.MeteorShower);
    }

    // ---- Firing and hits ---------------------------------------------------------------------------------------------

    [Fact]
    public void AShower_FiresEveryIntervalAndItsMeteorsDamageThePlayer()
    {
        var world = World(Catalog(Spawn(attempt: 100000, succeed: 100000), lifetimeTicks: 0));
        var startEnergy = world.Player.Energy;
        Run(world, 1);
        var meteor = Assert.Single(world.Projectiles);
        Assert.Equal("meteor-shower:46:1", meteor.OwnerShipId);
        Assert.Equal("1007", meteor.WeaponId);
        Assert.Equal(new ShotEvent(ShotEventKind.Fired, "1007", new Vector2(0, -400)), Assert.Single(world.ShotEvents));
        // Fired from the shower and moved one tick (600 units/s) towards the player.
        Assert.Equal(new Vector2(0, -390), meteor.Position);

        // The next meteor leaves 21 ticks after the first (fireDelay 35 = 0.35 s), before the first one arrives.
        Run(world, 20);
        Assert.Single(world.Projectiles);
        Run(world, 1);
        Assert.Equal(2, world.Projectiles.Count);

        // 400 units at 600 units/s, less both radii: the first meteor lands within a second.
        Run(world, 40);
        Assert.True(world.MeteorHits >= 1);
        Assert.Equal("meteor-shower:46:1", world.Player.LastDamagedByShipId);
        Assert.Equal("1007", world.Player.LastDamageWeaponId);
        Assert.True(world.Player.ShieldLeft < startEnergy);
        Assert.Equal(0, world.DestroyedTargets);
        Assert.Empty(world.Kills);
    }

    [Fact]
    public void AShower_DoesNotFireBeyondItsFireRadius()
    {
        var world = World(Catalog(Spawn(attempt: 100000, succeed: 100000), fireRadius: 100));
        Run(world, 120);
        Assert.Single(world.MeteorShowers);
        Assert.Empty(world.Projectiles);
        Assert.Equal(0, world.MeteorHits);
    }

    [Fact]
    public void Meteors_CanDestroyThePlayersShip_AndStopFiringAtAWreck()
    {
        var world = World(Catalog(Spawn(attempt: 100000, succeed: 100000), lifetimeTicks: 0, interval: 1));
        for (var i = 0; i < 60 * 30 && !world.Player.IsDestroyed; i++) world.Tick(default);
        Assert.True(world.Player.IsDestroyed);
        Run(world, 600);
        Assert.Empty(world.Projectiles); // meteors already in flight expire; no new ones at a wreck
    }

    [Fact]
    public void LeadDirection_MeetsATargetHoldingItsCourse()
    {
        var offset = new Vector2(1000, 0);
        var velocity = new Vector2(0, 300);
        const float speed = 600;
        var direction = WorldSimulation.LeadDirection(offset, velocity, speed);

        // Solve for the meeting time and check the meteor and the target are at the same point.
        var t = 1000 / MathF.Sqrt(speed * speed - 300 * 300);
        var meteorAt = direction * speed * t;
        var targetAt = offset + velocity * t;
        Assert.True(Vector2.Distance(meteorAt, targetAt) < 0.5f);
        // No solution (target faster and moving away): straight at it.
        Assert.Equal(Vector2.UnitX, WorldSimulation.LeadDirection(offset, new Vector2(5000, 0), speed));
    }

    // ---- Real time and persistence -----------------------------------------------------------------------------------

    [Fact]
    public void ShowerTimers_KeepRunningWhileTheWorldIsNotTicking()
    {
        var world = World(Catalog(Spawn(attempt: 600, succeed: 600), lifetimeTicks: 300));
        Run(world, 1);
        Assert.Single(world.MeteorShowers);

        // Docked for the shower's life: it is gone when flying resumes, and no meteor was fired meanwhile.
        world.ElapseWithoutTicking(300);
        Assert.Empty(world.MeteorShowers);
        // The spawner's next attempt (tick 601 on the shared clock) happened in time that did not tick.
        world.ElapseWithoutTicking(300);
        Assert.Single(world.MeteorShowers);
        Assert.Equal(2, world.MeteorShowerEvents.Count);
    }

    [Theory]
    [InlineData(18_000)]
    [InlineData(1_000)]
    public void AnHourAway_GivesTheSameSector_HoweverItIsSplit(int part)
    {
        // Review R4-1: the shipped spawners on the shipped map, one hour (216,000 ticks) in one call and in many.
        const int hour = 60 * 60 * WorldSimulation.TickRate;
        WorldSimulation Shipped()
        {
            var world = new WorldSimulation(TestWorld.RogueCatalog(), map: TestWorld.RogueMap, meteors: LoadShowers());
            Run(world, 1);
            return world;
        }
        var whole = Shipped();
        var split = Shipped();
        whole.ElapseWithoutTicking(hour);
        for (var passed = 0; passed < hour; passed += part) split.ElapseWithoutTicking(part);

        var expected = whole.CaptureSector();
        var actual = split.CaptureSector();
        Assert.Equal(expected.MeteorSpawns, actual.MeteorSpawns);
        Assert.Equal(expected.MeteorShowers, actual.MeteorShowers);
        Assert.Equal(expected.MeteorRandomState, actual.MeteorRandomState);
        // Every attempt ran: the 5-minute spawners placed more than once each in the hour.
        Assert.All(expected.MeteorSpawns!, s => Assert.True(s.Placed >= 4, $"{s.Id} placed {s.Placed}"));
    }

    [Fact]
    public void ShowersThatCameAndWentWhileAway_AreNotAnnounced()
    {
        var world = World(Catalog(Spawn(attempt: 600, succeed: 600), lifetimeTicks: 300));
        var seen = 0;
        // Paused tick by tick: the first shower appears on tick 1 and is gone by tick 301.
        for (var i = 0; i < 400; i++) world.ElapseWithoutTicking(1);
        Assert.Empty(world.MeteorShowers);
        Run(world, 1);
        Assert.Empty(world.TakeMeteorShowerAnnouncements(ref seen));

        // The next shower to stand while flying is announced, once.
        Run(world, 200);
        Assert.Single(world.MeteorShowers);
        Assert.Equal("Meteor Shower Detected!", Assert.Single(world.TakeMeteorShowerAnnouncements(ref seen)));
        Assert.Empty(world.TakeMeteorShowerAnnouncements(ref seen));

        // A long absence keeps only the events of showers still standing at its end.
        var events = world.MeteorShowerEvents.Count;
        world.ElapseWithoutTicking(600 * 50);
        Assert.Equal(events + world.MeteorShowers.Count, world.MeteorShowerEvents.Count);
        Assert.Equal(Enumerable.Range(0, world.MeteorShowerEvents.Count), world.MeteorShowerEvents.Select(e => e.Sequence));
    }

    [Fact]
    public void ARestoredSector_KeepsItsShowersAndTimers()
    {
        var catalog = Catalog(Spawn(attempt: 600, succeed: 600), lifetimeTicks: 300);
        var world = World(catalog);
        Run(world, 100);
        var snapshot = world.CaptureSector();
        var saved = Assert.Single(snapshot.MeteorShowers!);
        Assert.Equal(201, saved.RemoveInTicks);
        Assert.Equal(501, Assert.Single(snapshot.MeteorSpawns!).TicksUntilAttempt);

        var next = World(catalog);
        Assert.True(next.RestoreSector(snapshot));
        Assert.Equal("meteor-shower:46:1", Assert.Single(next.MeteorShowers).Id);
        // A relaunch neither adds a shower early nor brings the first one back after it is gone.
        Run(next, 201);
        Assert.Empty(next.MeteorShowers);
        Run(next, 299);
        Assert.Empty(next.MeteorShowers);
        Run(next, 1);
        Assert.Single(next.MeteorShowers);
        Assert.Equal("meteor-shower:46:2", next.MeteorShowers[0].Id);
    }

    [Fact]
    public void MeteorsInFlight_SurviveARelaunch()
    {
        var catalog = Catalog(Spawn(attempt: 100000, succeed: 100000), lifetimeTicks: 0);
        var world = World(catalog);
        Run(world, 5);
        var flying = world.Projectiles.Select(p => (p.OwnerShipId, p.Position, p.Velocity, p.AgeTicks)).ToArray();
        Assert.NotEmpty(flying);
        var snapshot = world.CaptureSector();
        Assert.Equal(flying.Length, snapshot.MeteorsInFlight!.Count);

        var next = World(catalog);
        Assert.True(next.RestoreSector(snapshot));
        Assert.True(next.RestoreSector(snapshot)); // a second pre-tick restore replaces the previous snapshot
        Assert.Equal(flying, next.Projectiles.Select(p => (p.OwnerShipId, p.Position, p.Velocity, p.AgeTicks)).ToArray());
        Run(world, 16);
        Run(next, 16);
        Assert.Single(world.Projectiles);
        Assert.Single(next.Projectiles); // restoring a shower does not skip the remaining fire interval
        // Both worlds go on to the same hits: a relaunch is no way to dodge a meteor already on its way.
        Run(world, 120);
        Run(next, 120);
        Assert.Equal(world.MeteorHits, next.MeteorHits);
        Assert.True(next.MeteorHits > 0);
    }

    [Fact]
    public void MeteorsInFlight_AgeThroughTimeAway()
    {
        var catalog = Catalog(Spawn(attempt: 100000, succeed: 100000), lifetimeTicks: 0);
        var world = World(catalog);
        Run(world, 5);
        var snapshot = world.CaptureSector();
        Assert.NotEmpty(snapshot.MeteorsInFlight!);

        // A short pause: the meteors are still there, older by the pause, and have not moved.
        var paused = World(catalog);
        Assert.True(paused.RestoreSector(snapshot));
        var before = paused.Projectiles.Select(p => (p.Position, p.AgeTicks)).ToArray();
        paused.ElapseWithoutTicking(WorldSimulation.TickRate);
        Assert.Equal(before.Select(b => (b.Position, b.AgeTicks + WorldSimulation.TickRate)),
            paused.Projectiles.Select(p => (p.Position, p.AgeTicks)));

        // More than the fixture meteor's lifetime away: no saved shot can hit on return.
        var away = World(catalog);
        Assert.True(away.RestoreSector(snapshot));
        away.ElapseWithoutTicking((int)Math.Ceiling(catalog.Shower.Meteor.LifetimeSeconds * WorldSimulation.TickRate));
        Assert.Empty(away.Projectiles);
    }

    [Fact]
    public void RestoredMeteors_CannotBeFasterOrOlderThanAMeteor()
    {
        var catalog = Catalog(Spawn(attempt: 100000, succeed: 100000), lifetimeTicks: 0);
        var world = World(catalog);
        Run(world, 1);
        var snapshot = world.CaptureSector() with
        {
            MeteorsInFlight =
            [
                new HazardProjectileSnapshot("meteor-shower:46:1", 0, -300, 0, float.MaxValue, 0),
                new HazardProjectileSnapshot("meteor-shower:46:1", 0, -300, 0, 600, 10_000),
                new HazardProjectileSnapshot("player", 0, -300, 0, 600, 0),
            ],
        };
        var next = World(catalog);
        Assert.True(next.RestoreSector(snapshot));
        var meteor = Assert.Single(next.Projectiles);
        Assert.Equal(600f, meteor.Velocity.Length(), 2);
    }

    [Fact]
    public void Meteors_CannotHitAPilotInASafeZone()
    {
        // NEW fixture: a 40 x 40 tile map whose left 10 columns are a Repair Dock (terrain 9: Safety=1, DeleteLiveWeapons=0, so the
        // meteors fly on through it), with the pilot docked at x 80 and a shower in open space at x 240.
        var rules = Enumerable.Repeat(TerrainRule.Open, SectorMap.TerrainCount).ToArray();
        rules[9] = new TerrainRule(Safety: true, DeleteLiveWeapons: false, EnergyRate: 0);
        var tiles = new byte[40 * 40];
        for (var y = 0; y < 40; y++)
        for (var x = 0; x < 10; x++)
            tiles[y * 40 + x] = 9;
        var map = new SectorMap(40, 40, tiles, [720, .. Enumerable.Repeat(120, 15)], terrainRules: rules);
        WorldSimulation World(float x) => new(TestWorld.Catalog(sector: new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = x, Y = 320, Heading = 0 },
            Targets = [],
        }), map: map, meteors: Catalog(Spawn(attempt: 100000, succeed: 100000, x: 240, y: 320), lifetimeTicks: 0));

        var docked = World(80);
        Assert.True(docked.PlayerInSafeZone);
        Run(docked, 120);
        Assert.Single(docked.MeteorShowers);
        Assert.Empty(docked.Projectiles);
        Assert.Equal(0, docked.MeteorHits);
        Assert.Null(docked.Player.LastDamagedByShipId);

        // A meteor fired before the pilot entered the dock can still cross its position without damage.
        var alreadyFired = World(80);
        Assert.True(alreadyFired.RestoreSector(docked.CaptureSector() with
        {
            MeteorsInFlight = [new HazardProjectileSnapshot("meteor-shower:46:1", 240, 320, -600, 0, 0)],
        }));
        Run(alreadyFired, 20);
        Assert.Equal(40, Assert.Single(alreadyFired.Projectiles).Position.X, 2);
        Assert.Equal(0, alreadyFired.MeteorHits);

        // The same shower hits a pilot just outside the dock.
        var outside = World(200);
        Assert.False(outside.PlayerInSafeZone);
        Run(outside, 120);
        Assert.True(outside.MeteorHits > 0);
    }

    [Fact]
    public void ASectorSavedBeforeShowers_StartsItsSpawnersFresh()
    {
        var catalog = Catalog(Spawn());
        var old = World(null).CaptureSector() with { MeteorSpawns = null, MeteorShowers = null };
        var world = World(catalog);
        Assert.True(world.RestoreSector(old));
        Run(world, 1);
        Assert.Single(world.MeteorShowers);
    }
}
