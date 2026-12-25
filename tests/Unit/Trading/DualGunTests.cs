using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// The four dual guns (ITM 3005, 3006, 3013 and 3016) and the shots they fire, over the shipped derived data. Ships, walls, targets and
/// wallets are NEW fixtures.
/// </summary>
public sealed class DualGunTests
{
    private const string DualBio = "3005", DualLight = "3006", DualMoltor = "3013", DualLaser = "3016";
    private const string Bio = "1036", Light = "1028", Moltor = "1068", Laser = "1073", Plasma = "1004", DCannon = "1041";
    private const string Pellets = "2000", Rocks = "2016";
    private const string Skithist = "2001", ZapPir = "2008", ZagGir = "2009", Excelsior = "2011", Ravager = "2012";
    private const float MaximumEnergy = 5000;

    private static readonly ShipInput Fire = new(0, 0, true);
    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Gun(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));

    /// <summary>A ship at (200, 200) that does not recharge, so its energy shows exactly what was charged.</summary>
    private static WorldSimulation World(WeaponDefinition gun, int? rounds = null, float heading = 0, Vector2 velocity = default, float energy = MaximumEnergy,
        SectorMap? map = null, params TargetDefinition[] targets)
    {
        var ship = new ShipDefinition
        {
            Radius = 21, // every original hull's
            Reactor = new ShipReactor { MaximumEnergy = energy, EnergyRegenerationPerSecond = 0 },
            Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = true },
        };
        var spawn = new SpawnDefinition { X = 200, Y = 200, Heading = heading, VelocityX = velocity.X, VelocityY = velocity.Y };
        var hold = gun.Ammo is { } ammo ? new Dictionary<string, int> { [ammo.ItemId] = rounds ?? 250 } : null;
        return new WorldSimulation(TestWorld.Catalog(ship, gun, new SectorDefinition { PlayerSpawn = spawn, Targets = targets }),
            Station.CreateCargoCatalog(100_000), hold, map: map);
    }

    private static TargetDefinition Target(float x, float y, float radius = 20, float shield = 0) =>
        new() { Id = "t", X = x, Y = y, Radius = radius, Hull = 500, Shield = shield };

    /// <summary>An open 100 x 100 tile map with walls on the given tiles.</summary>
    private static SectorMap Map(params (int X, int Y)[] walls)
    {
        var tiles = new byte[100 * 100];
        foreach (var (x, y) in walls) tiles[y * 100 + x] = SectorMap.BlockedBit;
        return new SectorMap(100, 100, tiles, Enumerable.Repeat(720, 16).ToArray());
    }

    private static (int X, int Y)[] Row(int y) => Enumerable.Range(0, 100).Select(x => (x, y)).ToArray();
    private static (int X, int Y)[] Column(int x) => Enumerable.Range(0, 100).Select(y => (x, y)).ToArray();

    // ----- the item rows -----

    [Theory]
    [InlineData(DualBio, "Dual Bio Cannon", 4000, 3000, null, new[] { Skithist })]
    [InlineData(DualLight, "Dual Light Mass Drivers", 5000, 3500, Pellets, new[] { Excelsior, Ravager })]
    [InlineData(DualMoltor, "Dual Moltor Cannon", 8500, 6000, Rocks, new[] { ZapPir, ZagGir })]
    [InlineData(DualLaser, "Dual Laser Cannon", 4000, 3000, null, new[] { Excelsior, Skithist, ZagGir })]
    public void TheStoreSellsItAtItsOriginalPriceToItsOriginalHulls(string id, string name, long price, long resale, string? ammo, string[] hulls)
    {
        var sold = Station.Weapons.Single(w => w.Id == id);
        Assert.Equal((name, price, (long?)resale, WeaponFitting.GunSlot, ammo), (sold.Name, sold.Price, sold.Sell, sold.HeldCategory, sold.AmmoItemId));
        Assert.Equal(ammo is null ? null : 2, sold.AmmoPerShot);
        Assert.Equal(hulls.Order(), sold.Hulls.Order());
        Assert.Empty(sold.StartsOn);
    }

    [Theory]
    [InlineData(DualBio, Bio, 120, 0.3f)]
    [InlineData(DualLight, Light, 20, 0.2f)]
    [InlineData(DualMoltor, Moltor, 50, 0.25f)]
    [InlineData(DualLaser, Laser, 120, 0.3f)]
    public void TheGroupHasItsOwnCostAndDelay_AndTwoFreeShotsTwentyPixelsApartFromTheNose(string id, string child, float energy, float delay)
    {
        var gun = Gun(id);
        Assert.Equal((energy, delay), (gun.EnergyCost, gun.CooldownSeconds));
        Assert.Equal(id == DualLight ? new WeaponClip(5, 1.25f) : null, gun.Clip);
        Assert.Equal(new[] { (child, 20f, 0f, 0f, 1), (child, -20f, 0f, 0f, 1) },
            gun.Shots!.Select(s => (s.Projectile.Id, s.Right, s.Forward, s.AngleDegrees, s.Count)));
        Assert.All(gun.Shots!, s => Assert.Equal((0f, null, null), (s.Projectile.EnergyCost, s.Projectile.Ammo, s.Projectile.Clip)));
    }

    [Theory]
    [InlineData(DualBio, 220, 5, 2, 266, 1f, 1, DamageType.Energy)]
    [InlineData(DualLight, 240, 3, 1, 250, 1f, null, DamageType.Kinetic)]
    [InlineData(DualMoltor, 250, 6, 3, 310, 0.75f, null, DamageType.Explosive)]
    [InlineData(DualLaser, 400, 3, 2, 250, 0.55f, 2, DamageType.Energy)]
    public void EachShotKeepsItsOwnRow(string id, float speed, float hull, float hullOuter, float drain, float inherited, int? bounces, DamageType type)
    {
        foreach (var p in Gun(id).Shots!.Select(s => s.Projectile))
        {
            Assert.Equal((speed, hull, (float?)drain, (DamageType?)type, 5.5f), (p.MuzzleVelocity, p.Damage, p.ShieldDrain, p.DamageType, p.LifetimeSeconds));
            Assert.Equal((inherited, bounces, true), (p.InheritedVelocityShare ?? 1, p.Bounces, p.InheritsShipVelocity));
            Assert.Equal(new WeaponBlast { HullRadius = 10, HullOuter = hullOuter, DrainRadius = 10, DrainOuter = drain, HurtsOwner = false }, p.Blast);
            Assert.Null(p.Spread);
            Assert.Null(p.Curve);
            Assert.Null(p.ArmSeconds);
        }
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(DualBio, Bio)]
    [InlineData(DualLight, Light)]
    [InlineData(DualMoltor, Moltor)]
    [InlineData(DualLaser, Laser)]
    public void EveryShippedNumberIsTheOneInTheItemRow(string id, string childId)
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var group = items.ById(int.Parse(id)).Record;
        var child = items.ById(int.Parse(childId)).Record;
        var gun = Gun(id);
        var sold = Station.Weapons.Single(w => w.Id == id);
        int G(int field) => group.Int(field).Value;
        int C(int field) => child.Int(field).Value;
        Assert.Equal((8, (long)G(8), (long?)G(15), G(20)), (items.ById(int.Parse(id)).RecordType, sold.Price, sold.Sell, sold.HeldCategory));
        Assert.Equal((G(36) / 1000f, G(54) / 100f), (gun.EnergyCost, gun.CooldownSeconds));
        Assert.Equal(G(31) == 0 ? null : new WeaponAmmo(G(31).ToString(), G(32)), gun.Ammo);
        Assert.Equal(G(33) == 0 ? null : new WeaponClip(G(33), G(60) / 100f), gun.Clip);
        Assert.Equal(0, G(58)); // no foreground reload
        Assert.Equal(109, group.FieldCount); // two entries of six and no more
        for (var i = 0; i < 2; i++)
        {
            var entry = Enumerable.Range(97 + 6 * i, 6).Select(G).ToArray();
            var shot = gun.Shots![i];
            Assert.Equal(new[] { int.Parse(childId), (int)shot.Right, (int)shot.Forward, 0, (int)shot.AngleDegrees, 0 }, entry);
            var p = shot.Projectile;
            var hull = new[] { 152, 156, 160 }.Single(f => C(f) != 0);
            Assert.Equal((C(101) / 10f, C(110) / 100f, Math.Abs(C(94)) / 1000f, C(104)), (p.MuzzleVelocity, p.LifetimeSeconds, p.InheritedVelocityShare ?? 1, p.Bounces ?? 0));
            Assert.Equal((C(hull) / 1000f, (float?)(C(172) / 1000f)), (p.Damage, p.ShieldDrain));
            Assert.Equal(new WeaponBlast { HullRadius = C(hull - 1), HullOuter = C(hull + 1) / 1000f, DrainRadius = C(171), DrainOuter = C(173) / 1000f, HurtsOwner = C(116) == 0 }, p.Blast);
        }
    }

    // ----- one pull -----

    [Theory]
    [InlineData(DualBio, Bio, 0)]
    [InlineData(DualLight, Light, 0)]
    [InlineData(DualMoltor, Moltor, 0)]
    [InlineData(DualLaser, Laser, 0)]
    [InlineData(DualBio, Bio, 37)]
    [InlineData(DualLight, Light, 90)]
    [InlineData(DualMoltor, Moltor, 180)]
    [InlineData(DualLaser, Laser, -135)]
    public void OnePullFiresTwoParallelShotsRightAndLeftOfTheNose(string id, string child, float degrees)
    {
        var gun = Gun(id);
        var world = World(gun, heading: degrees * MathF.PI / 180);
        world.Tick(Fire);
        Assert.Equal((1L, 2), (world.ShotsFired, world.Projectiles.Count));
        // Seen from the ship, y pointing down the screen: ahead is (cos, sin) and right is a quarter turn on.
        var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180);
        Vector2 ahead = new(cos, sin), right = new(-sin, cos);
        // The muzzle is one pixel clear of the ship; the shots have flown one tick by now.
        var nose = world.Player.Position + ahead * (21 + 3 + 1 + gun.MuzzleVelocity / WorldSimulation.TickRate);
        TestWorld.Near(nose + right * 20, world.Projectiles[0].Position, 0.01f);
        TestWorld.Near(nose - right * 20, world.Projectiles[1].Position, 0.01f);
        Assert.All(world.Projectiles, p =>
        {
            Assert.Equal((child, WorldSimulation.PlayerShipId), (p.WeaponId, p.OwnerShipId));
            TestWorld.Near(ahead * gun.MuzzleVelocity, p.Velocity, 0.01f);
        });
        TestWorld.Tick(world, 60);
        Assert.Equal(40, Vector2.Distance(world.Projectiles[0].Position, world.Projectiles[1].Position), 0.01f);
    }

    [Theory]
    [InlineData(DualBio, 1f)]
    [InlineData(DualLight, 1f)]
    [InlineData(DualMoltor, 0.75f)]
    [InlineData(DualLaser, 0.55f)]
    public void BothShotsKeepTheChildsShareOfTheShipsVelocity(string id, float share)
    {
        var gun = Gun(id);
        var world = World(gun, velocity: new Vector2(0, 100));
        world.Tick(Fire);
        Assert.Equal(2, world.Projectiles.Count);
        Assert.All(world.Projectiles, p => TestWorld.Near(new Vector2(gun.MuzzleVelocity, world.Player.Velocity.Y * share), p.Velocity, 0.01f));
    }

    [Theory]
    [InlineData(DualBio, 120, 18, 0)]
    [InlineData(DualLight, 20, 12, 2)]
    [InlineData(DualMoltor, 50, 15, 2)]
    [InlineData(DualLaser, 120, 18, 0)]
    public void APullIsChargedOnceAtTheGroupsPrice_AndTheNextWaitsForTheGroupsDelay(string id, float energy, int delayTicks, int rounds)
    {
        var world = World(Gun(id));
        for (var i = 0; i < delayTicks; i++)
        {
            world.Tick(Fire);
            Assert.Equal((1L, MaximumEnergy - energy), (world.ShotsFired, world.Player.Energy));
        }
        world.Tick(Fire);
        Assert.Equal((2L, 4, MaximumEnergy - 2 * energy), (world.ShotsFired, world.Projectiles.Count, world.Player.Energy));
        if (Gun(id).Ammo is { } ammo) Assert.Equal(250 - 2 * rounds, world.Cargo.Quantity(ammo.ItemId));
        else Assert.Equal(0, rounds);
    }

    [Theory]
    [InlineData(DualBio, 120)]
    [InlineData(DualLight, 20)]
    [InlineData(DualMoltor, 50)]
    [InlineData(DualLaser, 120)]
    public void ItNeedsTheEnergyOfTheWholeGroup(string id, float energy)
    {
        var gun = Gun(id);
        var short_ = World(gun, energy: energy - 1);
        short_.Tick(Fire);
        Assert.Equal((0L, 0, energy - 1), (short_.ShotsFired, short_.Projectiles.Count, short_.Player.Energy));
        if (gun.Ammo is { } ammo) Assert.Equal(250, short_.Cargo.Quantity(ammo.ItemId));
        var enough = World(gun, energy: energy);
        enough.Tick(Fire);
        Assert.Equal((1L, 2, 0f), (enough.ShotsFired, enough.Projectiles.Count, enough.Player.Energy));
    }

    [Theory]
    [InlineData(DualLight, 20)]
    [InlineData(DualMoltor, 50)]
    public void WithOneRoundLeftItDoesNotFireAndChargesNothing(string id, float energy)
    {
        var gun = Gun(id);
        var world = World(gun, rounds: 3);
        TestWorld.Tick(world, 120, Fire);
        Assert.Equal((1L, 1, MaximumEnergy - energy), (world.ShotsFired, world.Cargo.Quantity(gun.Ammo!.ItemId), world.Player.Energy));
        Assert.Equal(2, world.Projectiles.Count);
        Assert.Equal(2, -world.Pickups.Sum(p => p.Quantity) + world.UnrecordedAmmo.GetValueOrDefault(gun.Ammo.ItemId)); // what the profile is charged
    }

    // ----- the clip of the Dual Light Mass Drivers -----

    [Fact]
    public void TheClipCountsPullsNotRounds_AndRefillsAfterItsBackgroundTime()
    {
        var world = World(Gun(DualLight));
        var pulls = new List<long>();
        for (var tick = 1; tick <= 160; tick++)
        {
            var before = world.ShotsFired;
            world.Tick(Fire);
            if (world.ShotsFired > before) pulls.Add(world.TickNumber);
        }
        // Five pulls 12 ticks (0.2 s) apart, then nothing until 75 ticks (1.25 s) after the first.
        Assert.Equal(new long[] { 1, 13, 25, 37, 49, 76, 88, 100, 112, 124, 151 }, pulls);
        Assert.Equal(250 - 2 * pulls.Count, world.Cargo.Quantity(Pellets));
    }

    [Fact]
    public void APartUsedClipIsFullAgainAfterTheSameTime_AndAnEmptyOneChargesNothing()
    {
        var world = World(Gun(DualLight));
        world.Tick(Fire);
        TestWorld.Tick(world, 75);
        TestWorld.Tick(world, 49, Fire);
        Assert.Equal(6, world.ShotsFired); // all five were back
        var (energy, rounds) = (world.Player.Energy, world.Cargo.Quantity(Pellets));
        TestWorld.Tick(world, 26, Fire);
        Assert.Equal((6L, energy, rounds), (world.ShotsFired, world.Player.Energy, world.Cargo.Quantity(Pellets)));
    }

    // ----- hits -----

    [Theory]
    [InlineData(DualBio, 5, 266)]
    [InlineData(DualLight, 3, 250)]
    [InlineData(DualMoltor, 6, 310)]
    [InlineData(DualLaser, 3, 250)]
    public void BothShotsHittingOneShipAreTwoHits(string id, float hull, float drain)
    {
        // Wide enough for both to strike it.
        var bare = World(Gun(id), targets: Target(320, 200, 40));
        bare.Tick(Fire);
        TestWorld.Tick(bare, 60);
        Assert.Empty(bare.Projectiles);
        Assert.Equal(500 - 2 * hull, bare.Targets[0].Hull);
        var shielded = World(Gun(id), targets: Target(320, 200, 40, shield: 1000));
        shielded.Tick(Fire);
        TestWorld.Tick(shielded, 60);
        Assert.Equal((500f, 1000 - 2 * drain), (shielded.Targets[0].Hull, shielded.Targets[0].Shield));
    }

    [Fact]
    public void AShieldTakenDownByTheFirstShotLetsTheSecondThrough()
    {
        // Exactly one drain: the first shot empties it without reaching the hull (ShieldRule), the second finds none.
        var world = World(Gun(DualBio), targets: Target(320, 200, 40, shield: 266));
        world.Tick(Fire);
        TestWorld.Tick(world, 60);
        Assert.Equal((0f, 495f), (world.Targets[0].Shield, world.Targets[0].Hull));
    }

    [Fact]
    public void AShipOnOneSideTakesOneHitAndTheOtherShotFliesOn()
    {
        var world = World(Gun(DualBio), targets: Target(320, 230, 15));
        world.Tick(Fire);
        TestWorld.Tick(world, 60);
        Assert.Equal(495, world.Targets[0].Hull);
        Assert.Equal(180, Assert.Single(world.Projectiles).Position.Y, 0.01f);
    }

    [Theory]
    [InlineData(DualBio, 1)]
    [InlineData(DualLight, 0)]
    [InlineData(DualMoltor, 0)]
    [InlineData(DualLaser, 2)]
    public void EachShotBouncesAsOftenAsItsOwnRowSays(string id, int bounces)
    {
        var world = World(Gun(id), map: Map([.. Column(8), .. Column(20)]));
        world.Tick(Fire);
        Assert.All(world.Projectiles, p => Assert.Equal(bounces, p.BouncesLeft));
        var turns = 0;
        for (var i = 0; i < 329 && world.Projectiles.Count > 0; i++)
        {
            var before = world.Projectiles[0].Velocity.X;
            world.Tick(default);
            if (world.Projectiles.Count == 0) break;
            Assert.Equal(2, world.Projectiles.Count);
            if (world.Projectiles[0].Velocity.X * before < 0) turns++;
        }
        Assert.Empty(world.Projectiles);
        Assert.Equal(bounces, turns);
    }

    // ----- a wall beside the ship -----

    [Fact]
    public void NoShotStartsInOrBehindAWallBesideTheShip_ForEveryWeaponWithSideShots()
    {
        var grouped = Roster.Weapons.Select(w => Gun(w.WeaponId)).Where(w => w.Shots?.Any(s => s.Right != 0) == true).ToArray();
        Assert.Equal(new[] { "3003", "3005", "3006", "3010", "3013", "3016", "3017", "3018", "3019" }, grouped.Select(w => w.Id).Order());
        foreach (var weapon in grouped)
        {
            // The ship flies along a wall one tile thick (y 208 to 224); a target stands right behind it. No blast: it would reach past the wall.
            var side = weapon with { Shots = weapon.Shots!.Select(s => s with { Projectile = s.Projectile with { Blast = null, Curve = null, Spread = null } }).ToArray() };
            var world = World(side, map: Map(Row(13)), targets: Target(300, 246));
            world.RestorePlayer(new Vector2(200, 206), 0, 100);
            world.Tick(Fire);
            Assert.Equal(weapon.Shots!.Sum(s => s.Count), world.Projectiles.Count);
            Assert.All(world.Projectiles, shot => Assert.InRange(shot.Position.Y, 206 - 21, 208));
            TestWorld.Tick(world, 120, default);
            Assert.Equal(500, world.Targets[0].Hull);
        }
    }

    // ----- fitting -----

    [Theory]
    [InlineData(Skithist, DualBio, Bio, null)]
    [InlineData(Skithist, DualLaser, Bio, null)]
    [InlineData(Excelsior, DualLaser, Plasma, null)]
    [InlineData(ZagGir, DualLaser, DCannon, null)] // cheaper than the D-Cannon the hull comes with
    [InlineData(Excelsior, DualLight, Plasma, Pellets)]
    [InlineData(Ravager, DualLight, Plasma, Pellets)]
    [InlineData(ZapPir, DualMoltor, DCannon, Rocks)]
    [InlineData(ZagGir, DualMoltor, DCannon, Rocks)]
    public async Task ABoughtDualGunIsFlownAheadOfTheHullsOwn_UntilItCannotFire(string hull, string dual, string own, string? ammo)
    {
        var sold = Station.Weapons.Single(w => w.Id == dual);
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("gunner", sold.Price + 100, hull))).Status);
        var session = new StationProfileSession(repo, Station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
        string Fitted() => session.FittedWeapon(WeaponFitting.GunSlot)!.Id;
        Assert.Equal(own, Fitted());
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(dual, Station.X, Station.Y)).Status);
        if (ammo is not null)
        {
            Assert.Equal(own, Fitted());
            Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(ammo, 1, Station.X, Station.Y)).Status);
            Assert.Equal(own, Fitted()); // one round is no shot
            Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(ammo, 1, Station.X, Station.Y)).Status);
            Assert.Equal(dual, Fitted());
            Assert.Equal(TransactionStatus.Applied, (await session.SellMunitionAsync(ammo, 1, Station.X, Station.Y)).Status);
            Assert.Equal(own, Fitted());
        }
        else
        {
            Assert.Equal(dual, Fitted());
        }
        var wallet = session.Profile!.Wallet;
        Assert.Equal(TransactionStatus.Applied, (await session.SellUpgradeAsync(dual, Station.X, Station.Y)).Status);
        Assert.Equal((own, wallet + sold.Sell!.Value), (Fitted(), session.Profile!.Wallet));
    }

    [Theory]
    [InlineData(0, Plasma)]
    [InlineData(1, Light)] // a single driver still has a shot in the last pellet
    [InlineData(2, DualLight)]
    public void TheLastPelletIsLeftToTheSingleDriver(int pellets, string expected) =>
        Assert.Equal(expected, WeaponFitting.Fitted(Station, Excelsior, [Light, DualLight], WeaponFitting.GunSlot, new Dictionary<string, int> { [Pellets] = pellets })?.Id);

    [Theory]
    [InlineData(0)]
    [InlineData(500)]
    public async Task AnOwnedDualGunKeepsTheCheaperSingleOneFromBeingSold(int pellets)
    {
        // Both use the same pellets, so with rounds aboard the ship would never fly the new one.
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("gunner", 20_000, Excelsior))).Status);
        var session = new StationProfileSession(repo, Station, Excelsior, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(DualLight, Station.X, Station.Y)).Status);
        if (pellets > 0) Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(Pellets, pellets, Station.X, Station.Y)).Status);
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal(Light));
    }
}
