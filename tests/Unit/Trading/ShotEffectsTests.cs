using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// Shots that come in groups, curve, bounce, pass through walls, burst and switch systems off, over the shipped derived weapons.
/// Positions, targets and maps are NEW fixtures.
/// </summary>
public sealed class ShotEffectsTests
{
    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));

    private const string DualLaser = "3016", DualLight = "3006", Cluster = "3003", BioMissile = "3010", RocketPod = "1077", DualPods = "3017",
        Mirv = "1047", Storm = "1063", Shrapnel = "1050", MoltorShower = "1072", BioShrapnel = "1052", Reflex = "1067", XLaser = "1069",
        BioPulse = "1053", Disruptor = "1051", Disabler = "1076", Tachyon = "1006";

    private static readonly ShipInput Fire = new(0, 0, true);

    /// <summary>A ship at (200, 200) facing right with <paramref name="weapon"/> in its gun slot and plenty of energy and ammunition.</summary>
    private static WorldSimulation World(WeaponDefinition weapon, SectorMap? map = null, params TargetDefinition[] targets)
    {
        var ship = new ShipDefinition
        {
            Reactor = new ShipReactor { MaximumEnergy = 5000, EnergyRegenerationPerSecond = 60 },
            Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = true },
        };
        var sector = new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = 200, Y = 200, Heading = 0 }, Targets = targets };
        var items = weapon.Ammo is { } ammo ? new Dictionary<string, int> { [ammo.ItemId] = Station.Ammunition.Single(a => a.Id == ammo.ItemId).MaxCarried } : null;
        return new WorldSimulation(TestWorld.Catalog(ship, weapon, sector), Station.CreateCargoCatalog(100_000), items, map: map);
    }

    private static TargetDefinition Target(string id, float x, float y) => new() { Id = id, X = x, Y = y, Radius = 20, Hull = 500, Shield = 0 };

    /// <summary>An open 200 x 200 tile map whose column <paramref name="wall"/> is a wall.</summary>
    private static SectorMap WallMap(int wall)
    {
        var tiles = new byte[200 * 200];
        for (var y = 0; y < 200; y++) tiles[y * 200 + wall] = SectorMap.BlockedBit;
        return new SectorMap(200, 200, tiles, Enumerable.Repeat(720, 16).ToArray());
    }

    [Fact]
    public void EveryStoreWeaponHasAValidDefinition()
    {
        foreach (var sold in Station.Weapons) GameCatalog.ValidateWeapon(Weapon(sold.Id));
        Assert.Equal((16, 14, 10, 2), (Slot(WeaponFitting.GunSlot), Slot(WeaponFitting.BombSlot), Slot(WeaponFitting.MissileSlot), Slot(WeaponFitting.DefenseSlot)));
        int Slot(int category) => Station.Weapons.Count(w => w.HeldCategory == category);
    }

    [Fact]
    public void AShotIsReportedWhenItIsFiredAndWhenItGoesOff_ForOneTickEach()
    {
        var world = World(Weapon(DualLaser), targets: Target("t", 300, 220));
        world.Tick(Fire);
        // One report for the pull, at the nose and under the gun's own id.
        Assert.Equal(new ShotEvent(ShotEventKind.Fired, DualLaser, new Vector2(218, 200)), Assert.Single(world.ShotEvents));
        world.Tick(default);
        Assert.Empty(world.ShotEvents);
        for (var i = 0; i < 60 && world.ShotEvents.Count == 0; i++) world.Tick(default);
        // The shot that meets the target goes off under the shot's id; the other one flies on.
        var hit = Assert.Single(world.ShotEvents);
        Assert.Equal((ShotEventKind.Exploded, "1073"), (hit.Kind, hit.WeaponId));
        Assert.InRange(hit.Position.X, 270, 300);
    }

    [Fact]
    public void ADualGunFiresTwoShotsSideBySideForOnePriceInEnergy()
    {
        var world = World(Weapon(DualLaser));
        world.Tick(Fire);
        Assert.Equal(1, world.ShotsFired);
        Assert.Equal(5000 - 120, world.Player.Energy, 1f);
        Assert.Equal(new[] { 220f, 180f }, world.Projectiles.Select(p => p.Position.Y)); // 20 px right (down the screen) and left of the nose
        Assert.All(world.Projectiles, p => Assert.Equal((400f, 0f, "1073"), (p.Velocity.X, p.Velocity.Y, p.WeaponId)));
    }

    [Fact]
    public void ADualMassDriverUsesTwoPelletsAShot_AndItsClipRefillsInTheBackground()
    {
        var world = World(Weapon(DualLight));
        for (var i = 0; i < 75; i++) world.Tick(Fire); // 1.25 s: five shots 0.2 s apart, then nothing
        Assert.Equal(5, world.ShotsFired);
        Assert.Equal(500 - 10, world.Cargo.Quantity("2000"));
        world.Tick(Fire); // the clip is full again 1.25 s after its first shot
        Assert.Equal(6, world.ShotsFired);
    }

    [Theory]
    [InlineData(RocketPod, 1, 1)]
    [InlineData(DualPods, 2, 2)]
    public void ARocketPodFiresAClipOfThreeEveryTwoSeconds(string id, int rockets, int rounds)
    {
        var world = World(Weapon(id));
        for (var i = 0; i < 120; i++) world.Tick(Fire);
        Assert.Equal((3L, 25 - 3 * rounds), (world.ShotsFired, world.Cargo.Quantity("2018")));
        Assert.Equal(3 * rockets, world.Projectiles.Count);
        Assert.All(world.Projectiles, p => Assert.InRange(MathF.Atan2(p.Velocity.Y, p.Velocity.X) * 180 / MathF.PI, -3.01f, 3.01f));
        world.Tick(Fire);
        Assert.Equal(4, world.ShotsFired);
    }

    [Fact]
    public void AClusterLauncherFiresFourRocketsThatHeadInwards()
    {
        var world = World(Weapon(Cluster));
        world.Tick(Fire);
        Assert.Equal(new[] { "1016", "1021", "1022", "1023" }, world.Projectiles.Select(p => p.WeaponId));
        Assert.All(world.Projectiles.Take(2), p => Assert.True(p.Position.Y > 200 && p.Velocity.Y <= 0)); // from the right, heading left
        Assert.All(world.Projectiles.Skip(2), p => Assert.True(p.Position.Y < 200 && p.Velocity.Y >= 0));
        Assert.Equal(14, world.Cargo.Quantity("2001"));
    }

    [Fact]
    public void BioMissilesFlyAFullCircleAndThenStraightOn()
    {
        var world = World(Weapon(BioMissile));
        world.Tick(Fire);
        var backwards = false;
        for (var i = 0; i < 84; i++)
        {
            world.Tick(default);
            backwards |= world.Projectiles[0].Velocity.X < -200;
        }
        Assert.True(backwards);
        Assert.Equal(2, world.Projectiles.Count);
        foreach (var missile in world.Projectiles)
        {
            Assert.Equal(250, missile.Velocity.Length(), 0.01f);
            Assert.InRange(MathF.Atan2(missile.Velocity.Y, missile.Velocity.X) * 180 / MathF.PI, -2f, 2f); // 361.8 degrees
        }
    }

    [Fact]
    public void AMissileFliesThroughAShipUntilItIsArmed()
    {
        var close = World(Weapon(Tachyon), null, Target("close", 280, 200));
        close.Tick(Fire);
        for (var i = 0; i < 60; i++) close.Tick(default);
        Assert.Equal((500f, 1), (close.Targets[0].Hull, close.Projectiles.Count));
        var far = World(Weapon(Tachyon), null, Target("far", 500, 200));
        far.Tick(Fire);
        for (var i = 0; i < 60; i++) far.Tick(default);
        Assert.Equal((485f, 0), (far.Targets[0].Hull, far.Projectiles.Count));
    }

    [Theory]
    [InlineData(Mirv, 0.65f, 6)]
    [InlineData(Storm, 0.65f, 6)]
    [InlineData(MoltorShower, 0.85f, 5)]
    public void ACarrierMissileBurstsWhenItsTimeRunsOut(string id, float seconds, int pieces)
    {
        var world = World(Weapon(id));
        world.Tick(Fire);
        var ticks = (int)MathF.Ceiling(seconds * 60);
        for (var i = 0; i < ticks - 2; i++) world.Tick(default);
        Assert.Equal(id, Assert.Single(world.Projectiles).WeaponId);
        world.Tick(default);
        Assert.Equal(pieces, world.Projectiles.Count);
        Assert.All(world.Projectiles, p => Assert.Equal((0, WorldSimulation.PlayerShipId), (p.AgeTicks, p.OwnerShipId)));
    }

    [Fact]
    public void TheMoltorShowerBurstsTwice()
    {
        var world = World(Weapon(MoltorShower));
        world.Tick(Fire);
        for (var i = 0; i < 51 + 48; i++) world.Tick(default);
        Assert.Equal(25, world.Projectiles.Count);
        Assert.All(world.Projectiles, p => Assert.Equal("1070", p.WeaponId));
    }

    [Theory]
    [InlineData(Shrapnel, "1057")]
    [InlineData(BioShrapnel, "1060")]
    public void AShrapnelHitThrowsTenPiecesAllRound(string id, string piece)
    {
        var world = World(Weapon(id), null, Target("t", 600, 200));
        world.Tick(Fire);
        for (var i = 0; i < 200 && world.Projectiles[0].WeaponId == id; i++) world.Tick(default);
        Assert.Equal(10, world.Projectiles.Count);
        Assert.All(world.Projectiles, p => Assert.Equal(piece, p.WeaponId));
        Assert.Contains(world.Projectiles, p => p.Velocity.X > 0);
        Assert.Contains(world.Projectiles, p => p.Velocity.X < 0);
        Assert.True(world.Targets[0].Hull < 500);
        // The same shot scatters the same way again, so a recording replays.
        var again = World(Weapon(id), null, Target("t", 600, 200));
        again.Tick(Fire);
        for (var i = 0; i < 200 && again.Projectiles[0].WeaponId == id; i++) again.Tick(default);
        Assert.Equal(world.Projectiles.Select(p => p.Velocity), again.Projectiles.Select(p => p.Velocity));
    }

    [Fact]
    public void AReflexBombBouncesFourTimesAtFullSpeed_AndThenExplodes()
    {
        const int wall = 40;
        var world = World(Weapon(Reflex), WallMap(wall));
        world.Tick(Fire);
        for (var i = 0; i < 1199 && world.Projectiles[0].Velocity.X > 0; i++) world.Tick(default);
        var bomb = Assert.Single(world.Projectiles);
        Assert.Equal(-210, bomb.Velocity.X, 0.01f);
        Assert.True(bomb.Position.X < wall * SectorMap.TileSize);
        Assert.Equal(3, bomb.BouncesLeft);
        // Between two walls it uses the rest up and goes off on the fifth.
        var tiles = new byte[200 * 200];
        for (var y = 0; y < 200; y++) tiles[y * 200 + 8] = tiles[y * 200 + 20] = SectorMap.BlockedBit;
        var lane = World(Weapon(Reflex), new SectorMap(200, 200, tiles, Enumerable.Repeat(720, 16).ToArray()));
        lane.Tick(Fire);
        var turns = 0;
        for (var i = 0; i < 1199 && lane.Projectiles.Count > 0; i++)
        {
            var before = lane.Projectiles[0].Velocity.X;
            lane.Tick(default);
            if (lane.Projectiles.Count > 0 && lane.Projectiles[0].Velocity.X * before < 0) turns++;
        }
        Assert.Equal(4, turns);
        Assert.Empty(lane.Projectiles);
    }

    [Fact]
    public void AShotBouncesOffARockAwayFromItsCentre()
    {
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1000 } };
        var world = new WorldSimulation(TestWorld.Catalog(ship, Weapon("1004"), new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { Heading = 0 }, Asteroids = [new AsteroidDefinition { Id = "rock", X = 200, Y = 10, Radius = 20 }],
        }));
        world.Tick(Fire);
        for (var i = 0; i < 120; i++) world.Tick(default);
        var shot = Assert.Single(world.Projectiles);
        Assert.True(shot.Velocity.Y < -10); // it struck above the centre, so it leaves upwards
        Assert.Equal(220, shot.Velocity.Length(), 0.01f);
    }

    [Fact]
    public void TheXLaserFliesThroughWallsAndHitsTheShipBehind()
    {
        var target = Target("behind", 900, 200);
        var world = World(Weapon(XLaser), WallMap(40), target);
        world.Tick(Fire);
        for (var i = 0; i < 200 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Equal(480, world.Targets[0].Hull, 0.001f);
        var plasma = World(Weapon("1004") with { Bounces = null }, WallMap(40), target);
        plasma.Tick(Fire);
        for (var i = 0; i < 300 && plasma.Projectiles.Count > 0; i++) plasma.Tick(default);
        Assert.Equal(500, plasma.Targets[0].Hull);
    }

    [Theory]
    [InlineData(Disruptor, 56, 4, 0, 0, 0)]
    [InlineData(BioPulse, 150, 0.5f, 0, 0.5f, 0)]
    [InlineData(Disabler, 64, 0, 0, 3, 0)]
    public void DisablingWeaponsKeepTheirOriginalTimes(string id, float radius, float recharge, float fire, float thrust, float turn) =>
        Assert.Equal(new WeaponDisable(radius, recharge, fire, thrust, turn), Weapon(id).Disables);

    [Fact]
    public void ADisablerStopsTheThrustOfAShipItReaches_ForThreeSeconds()
    {
        // Its blast has no target filter, so a pilot who fires it at a wall in front of the ship disables their own.
        var world = World(Weapon(Disabler), WallMap((200 + 60) / SectorMap.TileSize));
        world.Tick(Fire);
        for (var i = 0; i < 60 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Empty(world.Projectiles);
        var push = new ShipInput(1, 1, false);
        for (var i = 0; i < 180; i++) world.Tick(push);
        Assert.Equal(Vector2.Zero, world.Player.Velocity);
        Assert.NotEqual(0, world.Player.Heading); // it still turns
        world.Tick(push);
        Assert.NotEqual(Vector2.Zero, world.Player.Velocity);
    }

    [Fact]
    public void ADisruptorStopsTheRechargeOfAShipItReaches()
    {
        var world = World(Weapon(Disruptor), WallMap((200 + 60) / SectorMap.TileSize));
        world.Tick(Fire);
        for (var i = 0; i < 60 && world.Projectiles.Count > 0; i++) world.Tick(default);
        var energy = world.Player.Energy;
        for (var i = 0; i < 240; i++) world.Tick(default);
        Assert.Equal(energy, world.Player.Energy);
        world.Tick(default);
        Assert.True(world.Player.Energy > energy);
    }

    [Fact]
    public void ShardAndDisruptorMinesKeepTheirOriginalNumbers()
    {
        Assert.Equal(new[] { "Plasma Mine", "Moltor Mine", "Bio Mine", "Shard Mine", "Disruptor Mine" }, Station.Munitions.Select(m => m.Name));
        var shard = Station.Munitions.Single(m => m.Id == "1056");
        var disruptor = Station.Munitions.Single(m => m.Id == "1001");
        Assert.Equal((50L, 45L), (shard.Buy, disruptor.Buy));
        Assert.Equal(("1057", 10), (Assert.Single(shard.Mine.Fragments!).Projectile.Id, shard.Mine.Fragments![0].Count));
        Assert.Equal(new WeaponDisable(100, 1.5f, 1.5f, 1.5f, 1.5f), disruptor.Mine.Disables);
        Assert.True(shard.Hulls.Count < disruptor.Hulls.Count);
    }

    [Theory]
    [InlineData("1056", 10)]
    [InlineData("1001", 0)]
    public void AShardMineBurstsIntoTenPieces_AndADisruptorMineSwitchesTheShipOff(string id, int pieces)
    {
        var mine = Station.Munitions.Single(m => m.Id == id).Mine;
        var sector = new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = 0, Y = 0 }, Targets = [Target("t", 60, 0)] };
        var world = new WorldSimulation(TestWorld.Catalog(sector: sector), Station.CreateCargoCatalog(100_000), new Dictionary<string, int> { [id] = 1 }, playerMines: [mine]);
        world.Tick(new ShipInput(0, 0, false, LayMine: true));
        Assert.Single(world.Detonations);
        Assert.Equal(pieces, world.Projectiles.Count);
        Assert.Equal(pieces == 0, world.Targets[0].FireOffUntil == world.TickNumber + 91);
        Assert.Equal(0, world.Player.FireOffUntil);
    }
}
