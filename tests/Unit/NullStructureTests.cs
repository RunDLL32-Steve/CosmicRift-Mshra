using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// The Null Death Orb and Null Kill Station (RT-F059): LIO rows 19 and 23 place VEH 401 and 405 through the same hide loop and turret
/// rules as the station GunSats, but with AssignFrequency 9999 (no team), so they fire at every pilot, and each spawner announces its
/// structure. Null Wreckage, drops and explosions stay open. The default test ship starts at (0, 0) heading up at rest.
/// </summary>
public sealed class NullStructureTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));
    private static DefenseSatelliteCatalog Shipped() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    // NEW fixture cannons: slow enough to count shots in flight, weak enough to count hits.
    private static readonly WeaponDefinition GunCannon = new()
    {
        Id = "1038", Name = "PirateStationCannon", MuzzleVelocity = 600, ProjectileRadius = 4, LifetimeSeconds = 3, Damage = 5, ShieldDrain = 250,
        EnergyCost = 0, InheritsShipVelocity = false,
    };

    private static readonly WeaponDefinition OrbCannon = GunCannon with { Id = "1014", Name = "DeathOrbCannon", Damage = 20, ShieldDrain = 750 };

    private static DefenseSatelliteDefinition GunSat() => new("410", "GunSat", 50, 36, 1000, 1000, 15, 5, 90, 30, 0.5f, 5, true, GunCannon);

    private static DefenseSatelliteDefinition Orb() => new("401", "Null Death Orb", 500, 50, 1000, 1000, 90, 0, 0, 20, 0.33f, 50, true, OrbCannon);

    private static DefenseSatelliteSpawnDefinition GunSpawn(string id = "93", int team = 0, float y = -300) =>
        new(id, "ColdHarbourDefSatA", team, 0, y, 0, 0, 600, 600, MaxInArea: 1);

    private static DefenseSatelliteSpawnDefinition OrbSpawn(string id = "47", float y = -300, string? announcement = "Attention! A Null Death Orb has been detected!",
        int maxInLevel = 1, int attempt = 600) =>
        new(id, "DeathOrbSpawn", 0, 0, y, 0, 0, attempt, attempt, MaxInArea: 2, MaxInLevel: maxInLevel, VehicleId: "401", HostileToAll: true,
            Announcement: announcement);

    private static DefenseSatelliteCatalog Catalog(params DefenseSatelliteSpawnDefinition[] spawns) => new(GunSat(), spawns, 7, [Orb()]);

    private static WorldSimulation World(DefenseSatelliteCatalog catalog, int? team = 0, GameCatalog? game = null) =>
        new(game ?? Gun(), satellites: catalog) { PlayerTeam = team };

    private static GameCatalog Gun(float? damage = null)
    {
        var c = TestWorld.ExternalCatalog();
        return new GameCatalog(c.Ship, damage is { } d ? c.Weapon with { Damage = d } : c.Weapon, new SectorDefinition { PlayerSpawn = c.Sector.PlayerSpawn });
    }

    private static void Run(WorldSimulation world, int ticks, ShipInput input = default)
    {
        for (var i = 0; i < ticks; i++) world.Tick(input);
    }

    private static int ShotsOf(WorldSimulation world, string spawnId) =>
        world.Projectiles.Count(p => p.OwnerShipId.StartsWith($"{WorldSimulation.DefenseSatellitePrefix}{spawnId}:", StringComparison.Ordinal));

    // ---- Original data -------------------------------------------------------------------------------------------------

    [RequiresOriginalAssetsFact]
    public void OriginalNullRows_AreTheDeathOrbAndKillStationHides()
    {
        var nulls = OriginalNullStructureSpawns.Load(OriginalAssets.Root!);

        Assert.Equal(new[] { (19, 47, "DeathOrbSpawn", 401), (23, 52, "KillStationSpawn", 405) },
            nulls.Spawns.Select(r => (r.Row, r.Id, r.Name, r.VehicleId)));
        Assert.Equal(new[]
        {
            "Attention! A Null Death Orb has been detected! All pilots on alert!",
            "Attention! A Null Kill Station has been detected! All pilots on alert!",
        }, nulls.Spawns.Select(r => r.Announcement));
        Assert.All(nulls.Spawns, r =>
        {
            Assert.Equal((0, 0, 2000, 2000), (r.F(4), r.F(5), r.F(6), r.F(7)));
            Assert.Equal((0, 48000, 48000, 1), (r.F(10), r.F(11), r.F(12), r.F(13)));
            Assert.Equal((0, 500, 1000, 99999, 1), (r.F(14), r.F(15), r.F(16), r.F(17), r.F(19)));
            Assert.Equal(OriginalNullStructureSpawns.NoTeamFrequency, r.F(25));
        });
        Assert.Equal(new[] { 2, 1 }, nulls.Spawns.Select(r => r.F(18)));
        Assert.Equal((1014, "DeathOrbCannon", 1037, "DeathRay"),
            (nulls.Weapons[401].Id, nulls.Weapons[401].Name, nulls.Weapons[405].Id, nulls.Weapons[405].Name));
        Assert.Equal((150, 3500, 2000), (nulls.Projectiles[401].FireDelay.Value, nulls.Projectiles[401].MuzzleVelocity.Value, nulls.Projectiles[401].AliveTime.Value));
        Assert.Equal((150, 4000, 2000), (nulls.Projectiles[405].FireDelay.Value, nulls.Projectiles[405].MuzzleVelocity.Value, nulls.Projectiles[405].AliveTime.Value));
    }

    [Fact]
    public void ShippedNullStructures_ReadTheRawFieldsAsTheEmulatorDoes()
    {
        var catalog = Shipped();

        var kinds = catalog.OtherKinds.Where(k => k.VehicleId is "401" or "405").ToArray();
        Assert.Equal(new[] { "Null Death Orb", "Null Kill Station" }, kinds.Select(k => k.Name));
        Assert.All(kinds, k =>
        {
            // Hitpoints 500, PhysicalRadius 50, TrackingRadius 2500, FireRadius 2000; fireDelay 150 x 10 ms = 90 ticks, no clip;
            // RepairRate 33: 0.33 hull every 330 ms (20 ticks) from 50 hull up; ObeyLos 1.
            Assert.Equal((500f, 50f, 2500f, 2000f), (k.MaximumHull, k.Radius, k.TrackingRadius, k.FireRadius));
            Assert.Equal((90, 0, 0, 20, 0.33f, 50f, true), (k.FireIntervalTicks, k.ClipSize, k.ReloadTicks, k.RepairIntervalTicks, k.RepairAmount, k.HullToOperate, k.ObeyLos));
            Assert.Equal((DamageType.Energy, 20f, 750f), (k.Cannon!.DamageType, k.Cannon.Damage, k.Cannon.ShieldDrain));
            Assert.Equal(20f, k.Cannon.LifetimeSeconds);
            Assert.False(k.Cannon.InheritsShipVelocity);
        });
        // Muzzle 3500 / 4000 thousandths of a pixel per 10 ms = 350 / 400 px/s.
        Assert.Equal(new[] { ("1014", 350f), ("1037", 400f) }, kinds.Select(k => (k.Cannon!.Id, k.Cannon.MuzzleVelocity)));

        var spawns = catalog.Spawns.Where(s => s.VehicleId is "401" or "405").ToArray();
        Assert.Equal(new[] { ("47", "401"), ("52", "405") }, spawns.Select(s => (s.Id, s.VehicleId!)));
        Assert.All(spawns, s =>
        {
            // 48,000 tenths of a second = 4,800 s = 288,000 ticks; nothing stands before the first attempt (InitialCount 0).
            Assert.Equal((288000, 288000, 0, 1, true), (s.AttemptTicks, s.SucceedTicks, s.InitialCount, s.MaxInLevel, s.HostileToAll));
            Assert.Equal((2000f, 2000f, 1000f, 0f), (s.Width, s.Height, s.MinPlayerDistance, s.MaxPlayerDistance));
            // No position of its own: it lies around objects with relative id 4.
            Assert.Equal(4, s.RelativeId);
            Assert.StartsWith("Attention! A Null ", s.Announcement);
        });
        Assert.Equal(new[] { 2, 1 }, spawns.Select(s => s.MaxInArea));
    }

    [Fact]
    public void ShippedNullSpawners_LookForTheTelleriumThatOnlyACrowdedSectorGrows()
    {
        // LIO row 54 SpawnG (id 85) is the one record with relative id 4, and its f[14] needs 80 players.
        var minerals = MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));
        var field = Assert.Single(minerals.Spawns, s => s.RelativeId == 4);
        Assert.Equal(("85", 80), (field.Id, field.MinPlayers));
        Assert.All(minerals.Spawns.Where(s => s.Id != "85"), s => Assert.Equal(0, s.RelativeId));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(80, true)]
    public void ANullStructure_AppearsAroundRelativeDrops_OnlyWhileThereAreSome(int players, bool appears)
    {
        var field = new MineralSpawnDefinition("85", "2003", 1, 5000, 3000, 400, 400, 600, 600, 80, ClumpRadius: 100, ClumpQuantity: 3, MinPlayers: 80, RelativeId: 4);
        var other = field with { Id = "15", X = -5000, MinPlayers = 0, RelativeId = 0 };
        var cargo = new CargoCatalog(1000, [new CargoItemDefinition("2003", 1)]);
        var orb = OrbSpawn() with { X = 0, Y = 0, Width = 200, Height = 200, RelativeId = 4 };
        var world = new WorldSimulation(Gun(), cargo, minerals: new MineralFieldCatalog([field, other], 3), satellites: Catalog(orb)) { PlayersInSector = players };
        Run(world, 1);

        Assert.Equal(appears ? 1 : 0, world.DefenseSatellites.Count);
        Assert.Equal(appears ? 1 : 0, world.DefenseSatelliteAnnouncements.Count);
        if (!appears) return;
        var at = world.DefenseSatellites[0].Position;
        Assert.Contains(world.Collectibles.Where(p => p.Id.StartsWith("mineral:85:", StringComparison.Ordinal)),
            p => MathF.Abs(p.Position.X - at.X) <= 100 && MathF.Abs(p.Position.Y - at.Y) <= 100);
    }

    // ---- Simulation ----------------------------------------------------------------------------------------------------

    [Fact]
    public void ANullStructure_HasNoTeam_SoItFiresAtAPilotOfAnyTeam()
    {
        // The spawner's Team field is 0 and the pilot is on team 0: a team-owned satellite would hold fire.
        var world = World(Catalog(OrbSpawn(), GunSpawn(y: -400)), team: 0);
        Run(world, 1);

        Assert.Equal(2, world.DefenseSatellites.Count);
        var orb = world.DefenseSatellites.Single(s => s.SpawnId == "47");
        Assert.True(orb.HostileToAll);
        Assert.Equal(("401", 500f), (orb.Kind.VehicleId, orb.Hull));
        Run(world, 200);
        Assert.True(world.SatelliteHits > 0);
        Assert.Equal(0, ShotsOf(world, "93")); // the team-0 GunSat held fire
        Assert.All(world.Projectiles.Where(p => p.OwnerShipId.StartsWith("defense-sat:", StringComparison.Ordinal)),
            p => Assert.StartsWith("defense-sat:47:", p.OwnerShipId));
        Assert.True(world.Player.Shield < world.Player.Definition.Defense.MaximumShield || world.Player.Hull < world.Player.Definition.Defense.MaximumHull);
    }

    [Fact]
    public void ThePlayersShots_AlwaysHitANullStructure_AndTheOrbShootsOneShotPerFireInterval()
    {
        var world = World(Catalog(OrbSpawn(y: -150)), team: 0, game: Gun(damage: 100));
        Run(world, 1);
        var orb = Assert.Single(world.DefenseSatellites);

        // 90-tick fire interval, no clip: five shots in 450 ticks (the first on tick 1).
        var shots = 0;
        long lastId = 0;
        for (var i = 0; i < 300; i++)
        {
            world.Tick(default);
            foreach (var p in world.Projectiles.Where(p => p.Id > lastId && p.OwnerShipId.StartsWith("defense-sat:47:", StringComparison.Ordinal)))
            {
                shots++;
                lastId = Math.Max(lastId, p.Id);
            }
        }
        Assert.InRange(shots, 3, 4);

        var before = orb.Hull;
        world.Tick(new ShipInput(0, 0, true));
        for (var i = 0; i < 120 && orb.Hull == before; i++) world.Tick(default);
        Assert.Equal(before - 100, orb.Hull, 2); // team 0 pilot, team 0 spawner field, still hit
    }

    [Fact]
    public void ASpawner_AnnouncesEachPlacementOnce()
    {
        var world = World(Catalog(OrbSpawn(attempt: 600), GunSpawn(y: -400)));
        Run(world, 1);
        var first = Assert.Single(world.DefenseSatelliteAnnouncements);
        Assert.Equal((0, "47", "Attention! A Null Death Orb has been detected!"), (first.Sequence, first.SpawnId, first.Text));

        Run(world, 3000); // MaxTypeInLevel 1: no second orb, so no second announcement; the GunSat spawner has none
        Assert.Single(world.DefenseSatelliteAnnouncements);
        Assert.Single(world.DefenseSatellites, s => s.SpawnId == "47");

        var silent = World(Catalog(OrbSpawn(announcement: "")));
        Run(silent, 1);
        Assert.Empty(silent.DefenseSatelliteAnnouncements);
        Assert.Single(silent.DefenseSatellites);
    }

    // The shipped Null rows have InitialCount 0 and a 288,000-tick delay; this fixture has their shape with a 600-tick delay.
    private static DefenseSatelliteCatalog DelayedOrb() => Catalog(OrbSpawn(attempt: 600) with { InitialCount = 0 });

    [Fact]
    public void ANullSpawnerWithInitialCountZero_PlacesNothingBeforeItsFirstDelayEnds()
    {
        var world = World(DelayedOrb());
        Run(world, 600);
        Assert.Empty(world.DefenseSatellites);
        Assert.Empty(world.DefenseSatelliteAnnouncements);
        Run(world, 1); // tick 601: the first attempt after the delay
        Assert.Equal("defense-sat:47:1", Assert.Single(world.DefenseSatellites).Id);
        Assert.Single(world.DefenseSatelliteAnnouncements);
    }

    [Fact]
    public void ShippedNullRows_StartTheirEightyMinuteDelayAtTheFirstTick()
    {
        var world = World(Shipped(), game: Gun());
        Run(world, 600);
        Assert.DoesNotContain(world.DefenseSatellites, s => s.Kind.VehicleId is "401" or "405");
        Assert.All(world.CaptureSector().SatelliteSpawns!.Where(s => s.Id is "47" or "52"), s => Assert.InRange(s.TicksUntilAttempt, 287000, 288000));
    }

    [Fact]
    public void TheFirstDelay_SurvivesARelaunch_AndRunsWhileTheWorldIsNotTicking()
    {
        var world = World(DelayedOrb());
        Run(world, 100);
        var snapshot = world.CaptureSector();
        Assert.Equal(501, Assert.Single(snapshot.SatelliteSpawns!).TicksUntilAttempt);

        var next = World(DelayedOrb());
        Assert.True(next.RestoreSector(snapshot));
        Assert.Empty(next.DefenseSatellites);
        Run(next, 500);
        Assert.Empty(next.DefenseSatellites);
        Run(next, 1);
        Assert.Single(next.DefenseSatellites);

        // Time away counts toward the delay too: docked for 200 ticks, then 300 more, and the placement comes on the next.
        var away = World(DelayedOrb());
        Run(away, 100);
        away.ElapseWithoutTicking(200);
        Run(away, 300);
        Assert.Empty(away.DefenseSatellites);
        Run(away, 1);
        Assert.Single(away.DefenseSatellites);
    }

    [Fact]
    public void MaxTypeInLevel_CountsOnlyStructuresOfTheSameKind()
    {
        // Two GunSat spawners with no level limit and two orb spawners with MaxTypeInLevel 1: the orb limit ignores the GunSats.
        var world = World(Catalog(GunSpawn("90", y: -300), GunSpawn("91", y: -350), OrbSpawn(y: -400), OrbSpawn("48", y: -450)));
        Run(world, 1);

        Assert.Equal(2, world.DefenseSatellites.Count(s => s.Kind.VehicleId == "410"));
        Assert.Equal(1, world.DefenseSatellites.Count(s => s.Kind.VehicleId == "401")); // the second orb spawner is held back by MaxTypeInLevel 1
    }

    [Fact]
    public void ARelaunch_KeepsEachStructuresKind_AndItsShotsInFlight()
    {
        var catalog = Catalog(OrbSpawn(y: -600), GunSpawn(team: 1, y: -400));
        var world = World(catalog, team: 0);
        Run(world, 100);
        Assert.True(ShotsOf(world, "47") > 0);
        var snapshot = world.CaptureSector();

        var next = World(catalog, team: 0);
        Assert.True(next.RestoreSector(snapshot));
        var orb = next.DefenseSatellites.Single(s => s.SpawnId == "47");
        Assert.Equal(("401", true), (orb.Kind.VehicleId, orb.HostileToAll));
        Assert.Equal("410", next.DefenseSatellites.Single(s => s.SpawnId == "93").Kind.VehicleId);
        Assert.Equal(ShotsOf(world, "47"), ShotsOf(next, "47"));
        Assert.All(next.Projectiles.Where(p => p.OwnerShipId.StartsWith("defense-sat:47:", StringComparison.Ordinal)), p => Assert.Equal("1014", p.WeaponId));
        Assert.All(next.Projectiles.Where(p => p.OwnerShipId.StartsWith("defense-sat:93:", StringComparison.Ordinal)), p => Assert.Equal("1038", p.WeaponId));
    }

    [Fact]
    public void ACatalog_RejectsUnknownOrDuplicateStructureKinds()
    {
        var unknown = new DefenseSatelliteSpawnDefinition("47", "x", 0, 0, 0, 0, 0, 600, 600, VehicleId: "999");
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat(), [unknown], 1, [Orb()]));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat(), [OrbSpawn()], 1, [Orb(), Orb()]));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat(), [OrbSpawn()], 1, [Orb() with { VehicleId = "410" }]));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat(), [OrbSpawn()], 1, [Orb() with { MaximumHull = 0 }]));
        // The catalog's own satellite may not be named as another kind.
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(GunSat(), [OrbSpawn() with { VehicleId = "410" }], 1, [Orb()]));
        Assert.NotNull(new DefenseSatelliteCatalog(GunSat(), [OrbSpawn()], 1, [Orb()]).KindOf(OrbSpawn()));
    }
}
