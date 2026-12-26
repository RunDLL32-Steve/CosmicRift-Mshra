using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>The Wake Caster, the Bio Orbitor and the defensive slot, over the shipped derived data. Wallets, maps and positions are NEW fixtures.</summary>
public sealed class DefensiveWeaponTests
{
    private const string WakeCaster = "3018", BioOrbitor = "3019", Pellet = "1082", LeftPulse = "1086", RightPulse = "1087", Plasma = "1004";
    private const string Asp = "2002", Skithist = "2001";
    private static readonly ShipInput Fire = new(0, 0, false, Defense: true);

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static WeaponDefinition Weapon(string id) =>
        GameCatalog.WeaponFromJson(Data("weapons", ShipRoster.FromJson(Data("ships", "roster.json")).Weapons.Single(w => w.WeaponId == id).Definition));

    private static WorldSimulation World(string weapon, SectorDefinition? sector = null, SectorMap? map = null, float heading = 0)
    {
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700 } };
        var world = new WorldSimulation(TestWorld.Catalog(ship, Weapon(Plasma),
            (sector ?? new SectorDefinition()) with { PlayerSpawn = new SpawnDefinition { X = 1000, Y = 1000, Heading = heading } }), map: map);
        world.ApplyPlayerDefense(Weapon(weapon));
        return world;
    }

    private static TargetDefinition Target(float x, float y) => new() { Id = "t", X = x, Y = y, Radius = 20, Hull = 50, Shield = 0 };

    [RequiresOriginalAssetsFact]
    public void TheirNumbersAreThoseOfTheirRows()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        Assert.Equal(new[] { "Wake Caster", "Bio Orbitor" }, OriginalWeaponBuilder.StoreDefenses(items).Select(i => i.Name));
        foreach (var id in new[] { WakeCaster, BioOrbitor })
        {
            var row = items.ById(int.Parse(id));
            var weapon = Weapon(id);
            Assert.Equal((row.Record.Int(36).Value / 1000f, row.Record.Int(54).Value / 100f), (weapon.EnergyCost, weapon.CooldownSeconds));
            Assert.Equal(OriginalWeaponChain.MultiItemEntries(items, row).Select(e => (e.Item!.Id.ToString(), (float)e.DeltaX, (float)e.DeltaY, (float)e.DeltaAngle)),
                weapon.Shots!.Select(s => (s.Projectile.Id, (float)s.Right, (float)s.Forward, (float)s.AngleDegrees)));
            foreach (var shot in weapon.Shots!)
            {
                var r = items.ById(int.Parse(shot.Projectile.Id)).Record;
                Assert.Equal((r.Int(101).Value / 10f, r.Int(110).Value / 100f, r.Int(160).Value / 1000f, (float?)(r.Int(172).Value / 1000f), (int?)r.Int(104).Value),
                    (shot.Projectile.MuzzleVelocity, shot.Projectile.LifetimeSeconds, shot.Projectile.Damage, shot.Projectile.ShieldDrain, shot.Projectile.Bounces));
                Assert.Equal(Math.Abs(r.Int(94).Value) / 1000f, shot.Projectile.InheritedVelocityShare ?? 1);
            }
        }
    }

    [Theory]
    [InlineData(WakeCaster, 2000, 1500, 13)]
    [InlineData(BioOrbitor, 5000, 3500, 4)]
    public void TheStoreSellsThemForTheDefensiveSlot(string id, long price, long resale, int hulls)
    {
        var sold = Station.Weapons.Single(w => w.Id == id);
        Assert.Equal((WeaponFitting.DefenseSlot, price, resale, null, hulls), (sold.HeldCategory, sold.Price, sold.Sell!.Value, sold.AmmoItemId, sold.Hulls.Count));
    }

    [Fact]
    public void TheWakeCasterLeavesTwoPelletsBehindTheShip()
    {
        var world = World(WakeCaster);
        world.Tick(Fire);
        Assert.Equal((1L, 1700f - 60), (world.ShotsFired, MathF.Round(world.Player.Energy)));
        // 25 px behind the ship's centre and 5 px to each side of its course.
        Assert.Equal(new[] { (975f, 1005f), (975f, 995f) }, world.Projectiles.Select(p => (p.Position.X, p.Position.Y)));
        Assert.All(world.Projectiles, p => Assert.Equal((Pellet, Vector2.Zero), (p.WeaponId, p.Velocity)));
        for (var i = 0; i < 328; i++) world.Tick(default);
        Assert.Equal(2, world.Projectiles.Count);
        world.Tick(default); // 5.5 s
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void AMovingShipFliesAwayFromItsPellets_WhichKeepAQuarterOfItsSpeed()
    {
        var world = World(WakeCaster);
        for (var i = 0; i < 60; i++) world.Tick(new ShipInput(1, 0, false));
        world.Tick(new ShipInput(1, 0, false, Defense: true));
        var speed = world.Player.Velocity.X;
        Assert.True(speed > 10);
        Assert.All(world.Projectiles, p => Assert.Equal(speed * 0.25f, p.Velocity.X, 0.01f));
        var gap = world.Player.Position.X - world.Projectiles[0].Position.X;
        for (var i = 0; i < 30; i++) world.Tick(default);
        Assert.True(world.Player.Position.X - world.Projectiles[0].Position.X > gap);
    }

    [Fact]
    public void APelletHurtsAShipThatRunsIntoIt_NotTheOneThatDroppedIt()
    {
        var world = World(WakeCaster, new SectorDefinition { Targets = [Target(955, 1000)] }); // touches the pellets behind the ship
        world.Tick(Fire);
        world.Tick(default);
        Assert.Empty(world.Projectiles);
        Assert.True(world.Targets[0].Hull <= 45, $"hull {world.Targets[0].Hull}");
        Assert.Equal(Pellet, world.Targets[0].LastDamageWeaponId);
        Assert.Equal(world.Player.Definition.Defense.MaximumHull, world.Player.Hull);
    }

    [Fact]
    public void WithAWallCloseBehind_ThePelletsLieInFrontOfIt()
    {
        var tiles = new byte[200 * 200];
        var wall = (int)(1000 / SectorMap.TileSize) - 1; // its near edge is less than a tile behind the ship
        for (var y = 0; y < 200; y++) tiles[y * 200 + wall] = SectorMap.BlockedBit;
        var world = World(WakeCaster, map: new SectorMap(200, 200, tiles, Enumerable.Repeat(720, 16).ToArray()));
        var edge = (wall + 1) * SectorMap.TileSize;
        Assert.True(1000 - 25 < edge && edge < 1000, "The fixture must put the wall between the ship's centre and the pellets.");
        world.Tick(Fire);
        Assert.Equal(2, world.Projectiles.Count);
        Assert.All(world.Projectiles, p => Assert.InRange(p.Position.X, edge, 1000));
    }

    [Fact]
    public void AWallRightBesideTheShip_DoesNotHoldThePelletsBackAtItsCentre()
    {
        var tiles = new byte[200 * 200];
        var row = (int)(1000 / SectorMap.TileSize);
        for (var x = 0; x < 200; x++) tiles[(row - 1) * 200 + x] = SectorMap.BlockedBit;
        var world = World(WakeCaster, map: new SectorMap(200, 200, tiles, Enumerable.Repeat(720, 16).ToArray()));
        world.RestorePlayer(new Vector2(1000, row * SectorMap.TileSize + 1), 0, 100);
        world.Tick(Fire);
        Assert.Equal(new[] { 975f, 975f }, world.Projectiles.Select(p => p.Position.X));
        Assert.All(world.Projectiles, p => Assert.True(p.Position.Y >= row * SectorMap.TileSize));
    }

    [Fact]
    public void TheBioOrbitorsPulsesCircleTheShipOnceAndFlyAhead()
    {
        var world = World(BioOrbitor);
        world.Tick(Fire);
        Assert.Equal(1700f - 80, MathF.Round(world.Player.Energy));
        Assert.Equal(new[] { LeftPulse, RightPulse }, world.Projectiles.Select(p => p.WeaponId));
        Assert.True(world.Projectiles[0].Position.Y < 1000 && world.Projectiles[1].Position.Y > 1000, "One pulse leaves on each side.");
        var started = world.Projectiles.Select(p => p.Velocity).ToArray();
        var behind = new bool[2];
        for (var i = 1; i < 89; i++)
        {
            world.Tick(default);
            for (var shot = 0; shot < 2; shot++) behind[shot] |= world.Projectiles[shot].Velocity.X < 0;
        }
        Assert.Equal(new[] { true, true }, behind);
        for (var shot = 0; shot < 2; shot++)
        {
            Assert.Equal(220, world.Projectiles[shot].Velocity.Length(), 0.1f);
            // Back on the course it left on, after one full circle.
            Assert.True(Vector2.Dot(Vector2.Normalize(started[shot]), Vector2.Normalize(world.Projectiles[shot].Velocity)) > 0.99f);
        }
        world.Tick(default);
        world.Tick(default); // 1.5 s
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void ItWaitsOutItsOwnDelay_BesideTheOtherSlots()
    {
        var world = World(WakeCaster);
        world.Tick(new ShipInput(0, 0, true, Defense: true));
        Assert.Equal(new[] { Plasma, Pellet, Pellet }, world.Projectiles.Select(p => p.WeaponId));
        for (var i = 0; i < 17; i++) world.Tick(Fire);
        Assert.Equal(2, world.ShotsFired);
        world.Tick(Fire); // 0.3 s after the first
        Assert.Equal(3, world.ShotsFired);
    }

    [Fact]
    public void WithoutADefensiveWeaponTheKeyDoesNothing()
    {
        var world = World(WakeCaster);
        world.ApplyPlayerDefense(null);
        world.Tick(Fire);
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void ASavedSectorKeepsTheDelay()
    {
        var world = World(WakeCaster);
        world.Tick(Fire);
        var relaunched = World(WakeCaster);
        Assert.True(relaunched.RestoreSector(world.CaptureSector()));
        for (var i = 0; i < 17; i++) relaunched.Tick(Fire);
        Assert.Equal(0, relaunched.ShotsFired);
        relaunched.Tick(Fire);
        Assert.Equal(1, relaunched.ShotsFired);
    }

    [Fact]
    public void TheStateHashCoversTheDelay_AndTellsItFromAMissileDelay()
    {
        var hash = Fired(Weapon(WakeCaster), asMissile: false);
        Assert.Equal(hash, Fired(Weapon(WakeCaster), asMissile: false));
        Assert.NotEqual(hash, Fired(Weapon(WakeCaster) with { CooldownSeconds = 1 }, asMissile: false));
        Assert.NotEqual(hash, Fired(Weapon(WakeCaster), asMissile: true));

        static ulong Fired(WeaponDefinition weapon, bool asMissile)
        {
            var world = World(WakeCaster);
            world.ApplyPlayerDefense(asMissile ? null : weapon);
            world.ApplyPlayerMissile(asMissile ? weapon : null);
            world.Tick(new ShipInput(0, 0, false, Missile: asMissile, Defense: !asMissile));
            Assert.Equal(1, world.ShotsFired);
            return WorldStateHasher.Hash(world);
        }
    }

    [Fact]
    public void ARecordingKeepsTheKey_AndAVersionSixFileRefusesIt()
    {
        var bytes = new SimulationRecording(60, [Fire], [], 1).ToBytes();
        Assert.Equal(Fire, Assert.Single(SimulationRecording.FromBytes(bytes).Inputs));
        bytes[4] = 6;
        Assert.Throws<InvalidDataException>(() => SimulationRecording.FromBytes(bytes));
        var older = new SimulationRecording(60, [new ShipInput(0, 0, false, Missile: true)], [], 1).ToBytes();
        older[4] = 6;
        Assert.True(Assert.Single(SimulationRecording.FromBytes(older).Inputs).Missile);
    }

    [Fact]
    public void AShotWithoutSpeedNeedsAShareOfItsShips()
    {
        var pellet = Weapon(WakeCaster).Shots![0].Projectile;
        GameCatalog.ValidateWeapon(pellet);
        Assert.ThrowsAny<Exception>(() => GameCatalog.ValidateWeapon(pellet with { InheritedVelocityShare = null }));
        Assert.ThrowsAny<Exception>(() => GameCatalog.ValidateWeapon(pellet with { MuzzleVelocity = -1 }));
    }

    [Theory]
    [InlineData(Asp, false)]
    [InlineData(Skithist, true)]
    public async Task APilotBuysThem_AndTheDearerOneIsFitted(string hull, bool carriesTheOrbitor)
    {
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("pilot", 10_000, hull))).Status);
        var session = new StationProfileSession(repo, Station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("pilot")).Succeeded);
        Assert.Null(session.FittedWeapon(WeaponFitting.DefenseSlot));
        var gun = session.FittedWeapon(WeaponFitting.GunSlot)!.Id;
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(WakeCaster, Station.X, Station.Y)).Status);
        Assert.Equal((WakeCaster, gun, 8000L), (session.FittedWeapon(WeaponFitting.DefenseSlot)!.Id, session.FittedWeapon(WeaponFitting.GunSlot)!.Id, session.Profile!.Wallet));
        Assert.Equal(carriesTheOrbitor ? RejectionReason.None : RejectionReason.WeaponNotForHull, session.UpgradeRefusal(BioOrbitor));
        if (!carriesTheOrbitor) return;
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(BioOrbitor, Station.X, Station.Y)).Status);
        Assert.Equal(BioOrbitor, session.FittedWeapon(WeaponFitting.DefenseSlot)!.Id);
    }
}
