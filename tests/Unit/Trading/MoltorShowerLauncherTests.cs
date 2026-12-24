using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// The Moltor Shower Launcher (ITM id 1072): one stone that bursts into five pieces (1071), each of which bursts into five more (1070).
/// The numbers are the item rows'; ships, targets, walls and positions are NEW fixtures.
/// </summary>
public sealed class MoltorShowerLauncherTests
{
    private const string Launcher = "1072", Middle = "1071", Small = "1070", Stones = "2017";
    /// <summary>Ticks after the firing tick at which the stone has burst (0.85 s) and its middle pieces have burst (0.8 s more).</summary>
    private const int StoneBurst = 50, MiddleBurst = StoneBurst + 48, SmallEnd = MiddleBurst + 330;
    private const float MuzzleX = 200 + 14 + 3 + 1, Step = 350f / 60;

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly WeaponDefinition Stone = GameCatalog.WeaponFromJson(Data("weapons", "original_moltor_shower_launcher.json"));
    private static readonly WeaponDefinition Plasma = GameCatalog.WeaponFromJson(Data("weapons", "original_plasma_cannon.json"));
    private static readonly ShipInput Fire = new(0, 0, false, Missile: true);

    /// <summary>A ship of radius 14 at (<paramref name="x"/>, <paramref name="y"/>) with the launcher in its missile slot, four stones and no recharge.</summary>
    private static WorldSimulation World(SectorMap? map = null, float y = 200, float heading = 0, float energy = 5000, AsteroidDefinition? rock = null,
        float x = 200, MeteorShowerCatalog? meteors = null, params TargetDefinition[] targets)
    {
        var ship = new ShipDefinition
        {
            Radius = 14,
            Reactor = new ShipReactor { MaximumEnergy = energy, EnergyRegenerationPerSecond = 0 },
            Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = true },
        };
        var sector = new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = x, Y = y, Heading = heading }, Targets = targets, Asteroids = rock is null ? [] : [rock] };
        var world = new WorldSimulation(TestWorld.Catalog(ship, Plasma, sector), Station.CreateCargoCatalog(100_000), new Dictionary<string, int> { [Stones] = 4 }, map: map, meteors: meteors);
        world.ApplyPlayerMissile(Stone);
        return world;
    }

    private static WorldSimulation Fired(WorldSimulation world, int ticksAfter = 0)
    {
        world.Tick(Fire);
        TestWorld.Tick(world, ticksAfter);
        return world;
    }

    private static TargetDefinition Target(Vector2 at, float hull = 500, float radius = 20, float shield = 0) =>
        new() { Id = "t", X = at.X, Y = at.Y, Radius = radius, Hull = hull, Shield = shield };

    /// <summary>An open square map with one wall column that is one tile thick.</summary>
    private static SectorMap WallMap(int column, int size = 200)
    {
        var tiles = new byte[size * size];
        for (var y = 0; y < size; y++) tiles[y * size + column] = SectorMap.BlockedBit;
        return new SectorMap(size, size, tiles, Enumerable.Repeat(720, 16).ToArray());
    }

    private static float Degrees(Vector2 v) => MathF.Atan2(v.Y, v.X) * 180 / MathF.PI;

    [RequiresOriginalAssetsFact]
    public void EveryNumberIsTheItemRows()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        Check(Stone, items.ById(1072));
        var middle = Assert.Single(Stone.Fragments!);
        var small = Assert.Single(middle.Projectile.Fragments!);
        Check(middle.Projectile, items.ById(1071));
        Check(small.Projectile, items.ById(1070));
        Assert.Equal((3015, 3014, 0), (Int(1072, 142), Int(1071, 142), Int(1070, 142)));
        foreach (var (group, piece, shot) in new[] { (3015, 1071, middle), (3014, 1070, small) })
        {
            // Five entries of six fields from f[97]; every offset, angle and link mode is empty.
            Assert.Equal(Enumerable.Repeat(piece, 5), Enumerable.Range(0, 5).Select(i => Int(group, 97 + 6 * i)));
            Assert.All(Enumerable.Range(97, 30).Where(f => (f - 97) % 6 != 0), f => Assert.Equal(0, Int(group, f)));
            Assert.Equal((5, 0f, 0f, 0f), (shot.Count, shot.Right, shot.Forward, shot.AngleDegrees));
        }

        int Int(int id, int field) => items.ById(id).Record.Int(field).Value;
        static void Check(WeaponDefinition w, OriginalItem item)
        {
            int F(int field) => item.Record.Int(field).Value;
            Assert.Equal((item.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), item.Name), (w.Id, w.Name));
            Assert.Equal((F(101) / 10f, Math.Abs(F(94)) / 1000f), (w.MuzzleVelocity, w.InheritedVelocityShare));
            Assert.Equal((F(156) / 1000f, (float?)(F(172) / 1000f), DamageType.Explosive), (w.Damage, w.ShieldDrain, w.DamageType));
            Assert.Equal(new WeaponBlast { HullRadius = F(155), HullOuter = F(157) / 1000f, DrainRadius = F(171), DrainOuter = F(173) / 1000f, HurtsOwner = F(116) == 0 }, w.Blast);
            Assert.Equal((-F(110) / 100f, true), (w.LifetimeSeconds, w.ExplodesAtEnd));
            Assert.Equal(F(115) / 100f, w.ArmSeconds ?? 0);
            Assert.Equal((F(54) / 100f, F(36) / 1000f), (w.CooldownSeconds, w.EnergyCost));
            Assert.Equal((F(97), F(98)), (w.Spread?.FromDegrees ?? 0, w.Spread?.ToDegrees ?? 0));
            Assert.Null(w.Clip);
            Assert.Null(w.Bounces);
            Assert.Null(w.Disables);
        }
    }

    [Fact]
    public void TheStoreSellsItToTwoHulls_WithFourWeightlessStones()
    {
        var sold = Station.Weapons.Single(w => w.Id == Launcher);
        Assert.Equal((17_000L, 6_000L, WeaponFitting.MissileSlot, Stones), (sold.Price, sold.Sell!.Value, sold.HeldCategory, sold.AmmoItemId));
        Assert.Equal(new[] { "2008", "2009" }, sold.Hulls); // f[5] = "10|9"
        Assert.Empty(sold.StartsOn);
        var stones = Station.Ammunition.Single(a => a.Id == Stones);
        Assert.Equal(("Moltor Stones", 95L, 85L, 0L, 4), (stones.Name, stones.Buy, stones.Sell, (long)stones.UnitWeight, stones.MaxCarried));
        // The Missile Manufactory (VEH 425) makes one from one Refined Tellerium in 1.5 s.
        var made = Station.Structures.SelectMany(s => s.Products).Single(p => p.OutputItemId == Stones);
        Assert.Equal(("2004", 1, 1, 0L, 1.5), (made.InputItemId, made.InputQuantity, made.OutputQuantity, made.Cost, made.Duration.TotalSeconds));
    }

    [RequiresOriginalAssetsFact]
    public void TheHullsAreTheOnesTheSkillLogicNames()
    {
        var root = OriginalAssets.Root!;
        var hulls = OriginalHullCatalog.Load(root).Hulls.Where(h => h.SkillId is 9 or 10).Select(h => h.VehicleId.ToString(System.Globalization.CultureInfo.InvariantCulture)).Order();
        Assert.Equal(hulls, Station.Weapons.Single(w => w.Id == Launcher).Hulls.Order());
    }

    [Fact]
    public void TheNumbersOfAllThreeStages()
    {
        Assert.Equal((150f, 4f, 0.5f, 0.85f, new WeaponAmmo(Stones, 1)), (Stone.EnergyCost, Stone.CooldownSeconds, Stone.ArmSeconds, Stone.LifetimeSeconds, Stone.Ammo));
        Assert.Equal((350f, 20f, 550f), (Stone.MuzzleVelocity, Stone.Damage, Stone.ShieldDrain));
        Assert.Equal(new WeaponBlast { HullRadius = 150, DrainRadius = 200, HurtsOwner = true }, Stone.Blast);
        var middle = Assert.Single(Stone.Fragments!).Projectile;
        var small = Assert.Single(middle.Fragments!).Projectile;
        Assert.Equal((Middle, 0.1f, 0.8f, new WeaponSpread(-65, 65)), (middle.Id, middle.ArmSeconds, middle.LifetimeSeconds, middle.Spread));
        Assert.Equal((Small, null, 5.5f, new WeaponSpread(0, 359)), (small.Id, small.ArmSeconds, small.LifetimeSeconds, small.Spread));
        Assert.All(new[] { middle, small }, p =>
        {
            Assert.Equal((220f, 6f, 250f, 0f), (p.MuzzleVelocity, p.Damage, p.ShieldDrain, p.EnergyCost));
            Assert.Equal(new WeaponBlast { HullRadius = 10, HullOuter = 2, DrainRadius = 10, HurtsOwner = false }, p.Blast);
            Assert.Null(p.Ammo);
        });
        Assert.Null(small.Fragments); // the chain ends here
    }

    [Fact]
    public void AShotCosts150EnergyAndOneStone_EveryFourSeconds()
    {
        var world = Fired(World());
        Assert.Equal((4850f, 3, 1L), (world.Player.Energy, world.Cargo.Quantity(Stones), world.ShotsFired));
        TestWorld.Tick(world, 239, Fire);
        Assert.Equal(1, world.ShotsFired);
        world.Tick(Fire);
        Assert.Equal((2L, 2), (world.ShotsFired, world.Cargo.Quantity(Stones)));
        TestWorld.Tick(world, 240 * 4, Fire);
        Assert.Equal((4L, 0, 5000f - 4 * 150), (world.ShotsFired, world.Cargo.Quantity(Stones), world.Player.Energy)); // bursts cost nothing more
        var weak = Fired(World(energy: 149));
        Assert.Equal((0L, 4), (weak.ShotsFired, weak.Cargo.Quantity(Stones)));
    }

    [Fact]
    public void OneShotGoesThroughOneFiveAndTwentyFivePieces_AndThenNothing()
    {
        var world = Fired(World());
        for (var tick = 0; tick <= SmallEnd + 60; tick++)
        {
            var (count, id) = tick < StoneBurst ? (1, Launcher) : tick < MiddleBurst ? (5, Middle) : tick < SmallEnd ? (25, Small) : (0, "");
            Assert.Equal(count, world.Projectiles.Count);
            Assert.All(world.Projectiles, p => Assert.Equal((id, WorldSimulation.PlayerShipId), (p.WeaponId, p.OwnerShipId)));
            world.Tick(default);
        }
        Assert.Equal((5000 - 150, 100f), ((int)world.Player.Energy, world.Player.Hull)); // 297 px away, out of the stone's reach
    }

    [Fact]
    public void EachStageKeeps55PercentOfWhatBurst()
    {
        var world = World();
        TestWorld.Tick(world, 40, new ShipInput(1, 0, false));
        var ship = world.Player.Velocity;
        world.Tick(new ShipInput(1, 0, false, Missile: true));
        ship = world.Player.Velocity; // the shot leaves after the ship has moved
        Assert.True(ship.Length() > 20);
        var stone = world.Projectiles[0].Velocity;
        TestWorld.Near(new Vector2(350, 0) + ship * 0.55f, stone, 0.01f);
        TestWorld.Tick(world, StoneBurst);
        var middles = world.Projectiles.Select(p => p.Velocity).ToArray();
        Assert.Equal(5, middles.Length);
        foreach (var v in middles)
        {
            var own = v - stone * 0.55f;
            Assert.Equal(220, own.Length(), 0.01f);
            Assert.InRange(Degrees(own), -65.01f, 65.01f);
        }
        TestWorld.Tick(world, MiddleBurst - StoneBurst);
        var smalls = world.Projectiles.Select(p => p.Velocity).ToArray();
        for (var i = 0; i < 25; i++) Assert.Equal(220, (smalls[i] - middles[i / 5] * 0.55f).Length(), 0.01f); // five after five, in the order of the middle pieces
    }

    [Fact]
    public void FromRestThePiecesFlyBetweenTheseSpeeds()
    {
        for (var shot = 0; shot < 4; shot++)
        {
            var world = World();
            for (var i = 0; i < shot; i++) TestWorld.Tick(world, 240, Fire);
            Fired(world);
            // The older shot's small pieces are still about, so look at the newest pieces only.
            Assert.Equal(350, world.Projectiles[^1].Velocity.Length(), 0.01f);
            TestWorld.Tick(world, StoneBurst);
            // |220 at up to 65 degrees + 192.5 ahead|
            Assert.All(world.Projectiles.TakeLast(5), p => Assert.InRange(p.Velocity.Length(), 348.2f, 412.6f));
            TestWorld.Tick(world, MiddleBurst - StoneBurst);
            Assert.All(world.Projectiles.TakeLast(25), p => Assert.InRange(p.Velocity.Length(), 0, 220 + 0.55f * 412.5f + 0.1f));
        }
    }

    [Fact]
    public void ThePiecesScatterAroundTheCourse_ByShotIdOnly()
    {
        var ahead = Relative(0, 0);
        TestAngles(ahead, Relative(2.1f, 0)); // another heading, the same ids
        var second = Relative(0, 1);
        Assert.All(ahead.Zip(second), a => Assert.NotEqual(a.First, a.Second)); // other ids, other angles
        Assert.True(ahead.Take(5).Max() - ahead.Take(5).Min() > 30);
        var small = ahead.Concat(second).ToArray();
        for (var quarter = 0; quarter < 4; quarter++) Assert.Contains(small.Skip(5).Take(25), a => (a + 360) % 360 >= quarter * 90 && (a + 360) % 360 < quarter * 90 + 90);

        static void TestAngles(float[] a, float[] b)
        {
            Assert.Equal(30, a.Length);
            for (var i = 0; i < 30; i++) Assert.Equal(0, MathF.IEEERemainder(a[i] - b[i], 360), 0.01f);
        }

        // The launch angle of the 5 middle and 25 small pieces of the last shot, each against the course of what burst.
        static float[] Relative(float heading, int shotsBefore)
        {
            var world = World(heading: heading);
            for (var i = 0; i < shotsBefore; i++) TestWorld.Tick(world, 240, Fire);
            Fired(world);
            var stone = world.Projectiles[^1].Velocity;
            TestWorld.Tick(world, StoneBurst);
            var middles = world.Projectiles.TakeLast(5).Select(p => p.Velocity).ToArray();
            TestWorld.Tick(world, MiddleBurst - StoneBurst);
            var smalls = world.Projectiles.TakeLast(25).Select(p => p.Velocity).ToArray();
            var angles = middles.Select(v => Degrees(v - stone * 0.55f) - heading * 180 / MathF.PI).ToList();
            angles.AddRange(smalls.Select((v, i) => Degrees(v - middles[i / 5] * 0.55f) - Degrees(middles[i / 5] - stone * 0.55f)));
            return angles.Select(a => MathF.IEEERemainder(a, 360)).ToArray();
        }
    }

    [Fact]
    public void ARecordingReplaysEveryPiece()
    {
        static WorldSimulation Create() => World(targets: [Target(new Vector2(560, 220), hull: 30, shield: 200)]);
        var recorder = new SimulationRecorder(Create(), 10);
        for (var i = 0; i < 600; i++) recorder.Tick(new ShipInput(i % 90 < 30 ? 1 : 0, i % 50 < 10 ? 1 : 0, false, Missile: true));
        Assert.True(recorder.World.ShotsFired >= 3);
        Assert.NotEmpty(recorder.World.Projectiles);
        var replay = SimulationReplayer.Replay(Create, SimulationRecording.FromBytes(recorder.Finish().ToBytes()));
        Assert.Null(replay.FirstMismatchTick);
        TestWorld.SameWorld(recorder.World, replay.World);
    }

    [Theory]
    [InlineData(75, 10f, 550 * (1 - 75 / 200f))]
    [InlineData(149, 20 * (1 - 149 / 150f), 550 * (1 - 149 / 200f))]
    [InlineData(180, 0f, 550 * (1 - 180 / 200f))]
    [InlineData(201, 0f, 0f)]
    public void TheStonesBlastFallsOffTo150And200Pixels(float edge, float hull, float drain)
    {
        var burst = new Vector2(MuzzleX + (StoneBurst + 1) * Step, 200);
        // Two ships beside the burst: one with a shield that takes the drain, one without.
        var world = Fired(World(targets: [Target(burst + new Vector2(0, edge + 20)) with { Id = "bare" }, Target(burst - new Vector2(0, edge + 20), shield: 1000) with { Id = "shielded" }]), StoneBurst);
        Assert.Equal(500 - hull, world.Targets[0].Hull, 0.01f);
        Assert.Equal((500f, 1000 - drain), (world.Targets[1].Hull, MathF.Round(world.Targets[1].Shield * 100) / 100), Close);
        Assert.Equal(drain > 0 ? Launcher : null, world.Targets[1].LastDamageWeaponId);
    }

    private static readonly IEqualityComparer<(float, float)> Close = EqualityComparer<(float, float)>.Create(
        (a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.02f && MathF.Abs(a.Item2 - b.Item2) < 0.02f, _ => 0);

    [Fact]
    public void AnArmedStoneBurstsOnAShip_AndThePiecesFlyOn()
    {
        // The stone arms after 0.5 s, 175 px out, and meets this ship's edge at x = 397.
        var world = Fired(World(targets: Target(new Vector2(420, 200))));
        var ticks = 0;
        for (; world.Projectiles[0].WeaponId == Launcher; ticks++) world.Tick(default);
        Assert.InRange(ticks, 30, 31);
        Assert.Equal(480, world.Targets[0].Hull, 0.001f);
        Assert.Equal((5, 0), (world.Projectiles.Count, world.Projectiles.Max(p => p.AgeTicks)));
        Assert.All(world.Projectiles, p => Assert.InRange(p.Position.X, 396.9f, 397f));
        // The pilot's edge is 397 - 200 - 14 = 183 px away: in reach of the drain, not of the hull damage.
        Assert.Equal(4850 - 550 * (1 - 183 / 200f), world.Player.Energy, 0.3f);
        Assert.Equal(100, world.Player.Hull);
    }

    [Fact]
    public void AShip100PixelsAheadIsPassedUnarmed_ButAWallOrRockThereGivesThePilotTheBlast()
    {
        // The arm time protects the pilot from a close ship: the stone flies through it and bursts far away.
        var ship = Fired(World(targets: Target(new Vector2(320, 200))), 25);
        Assert.Equal((500f, 4850f, 1), (ship.Targets[0].Hull, ship.Player.Energy, ship.Projectiles.Count));

        // It does not protect against a wall: tile 19 starts at x = 304, 90 px from the ship's edge.
        var wall = Fired(World(WallMap(19)), 20);
        Assert.Equal(4850 - 550 * (1 - 90 / 200f), wall.Player.Energy, 0.01f);
        Assert.Equal(100, wall.Player.Hull); // the energy took it
        Assert.Equal((WorldSimulation.PlayerShipId, Launcher), (wall.Player.LastDamagedByShipId, wall.Player.LastDamageWeaponId));

        // With too little energy left for the drain the hull takes 20 x (1 - 90 / 150) = 8.
        var weak = Fired(World(WallMap(19), energy: 400), 20);
        Assert.Equal((0f, 92f), (weak.Player.Energy, MathF.Round(weak.Player.Hull, 2)));

        // A rock whose edge the stone meets at the same place does the same.
        var rock = Fired(World(rock: new AsteroidDefinition { Id = "rock", X = 304 + 43, Y = 200, Radius = 40 }), 20);
        Assert.Equal(wall.Player.Energy, rock.Player.Energy, 0.01f);
        Assert.Equal(0, wall.DestroyedTargets);
    }

    [Fact]
    public void TheSmallerPiecesNeverHurtThePilot()
    {
        // Between two walls 160 px apart every piece comes back past the ship.
        var tiles = new byte[200 * 200];
        for (var i = 0; i < 200; i++) tiles[i * 200 + 30] = tiles[i * 200 + 5] = tiles[6 * 200 + i] = tiles[20 * 200 + i] = SectorMap.BlockedBit;
        var world = Fired(World(new SectorMap(200, 200, tiles, Enumerable.Repeat(720, 16).ToArray())));
        while (world.Projectiles.Any(p => p.WeaponId == Launcher)) world.Tick(default);
        var energy = world.Player.Energy;
        for (var i = 0; i < 400; i++)
        {
            world.Tick(default);
            Assert.InRange(world.Projectiles.Count, 0, 25);
        }
        Assert.Equal((energy, 100f), (world.Player.Energy, world.Player.Hull));
    }

    [Fact]
    public void AMiddlePieceHurtsAndBurstsOnTheShipItMeets_AndItsPilotGetsTheKill()
    {
        // Where the third middle piece is 40 ticks after the stone burst, out of reach of the stone's own blast.
        var free = Fired(World(), StoneBurst + 40);
        var at = free.Projectiles[2].Position;
        Assert.True(Vector2.Distance(at, new Vector2(MuzzleX + 51 * Step, 200)) > 225);
        var world = Fired(World(targets: Target(at, hull: 6, radius: 12)), StoneBurst);
        Assert.Equal(6, world.Targets[0].Hull);
        while (world.Targets[0].Hull > 0 && world.TickNumber < 200) world.Tick(default);
        Assert.Equal((Middle, WorldSimulation.PlayerShipId), (world.Targets[0].LastDamageWeaponId, world.Targets[0].DestroyedByShipId));
        Assert.Equal((WorldSimulation.PlayerShipId, "t"), (Assert.Single(world.Kills).KillerShipId, world.Kills[0].TargetId));
        Assert.True(world.TickNumber < StoneBurst + 1 + 40);
        Assert.Equal((4, 5), (world.Projectiles.Count(p => p.WeaponId == Middle), world.Projectiles.Count(p => p.WeaponId == Small)));
        // The other four go off at their own time.
        TestWorld.Tick(world, MiddleBurst + 1 - (int)world.TickNumber);
        Assert.Equal(25, world.Projectiles.Count(p => p.WeaponId == Small));
    }

    [Fact]
    public void AMiddlePieceIsHarmlessForATenthOfASecond()
    {
        // A ship around the burst point: the stone meets it, and the pieces start at its edge and may not hit it for six ticks.
        var world = Fired(World(targets: Target(new Vector2(460, 200), radius: 40)));
        while (world.Projectiles[0].WeaponId == Launcher) world.Tick(default);
        Assert.Equal(480, world.Targets[0].Hull);
        TestWorld.Tick(world, 6);
        Assert.Equal((480f, 5), (world.Targets[0].Hull, world.Projectiles.Count));
        world.Tick(default); // now they are armed, and those inside the ship go off there
        Assert.True(world.Targets[0].Hull < 480);
        Assert.Equal(Middle, world.Targets[0].LastDamageWeaponId);
    }

    [Fact]
    public void ASmallPieceHitsForSix_AndAtItsEndItsBlastReachesTenPixels()
    {
        var free = Fired(World(), MiddleBurst + 100);
        var fastest = Enumerable.Range(0, 25).MaxBy(i => free.Projectiles[i].Velocity.Length());
        var hit = Fired(World(targets: Target(free.Projectiles[fastest].Position, hull: 6, radius: 5)), MiddleBurst + 100);
        Assert.Equal((Small, WorldSimulation.PlayerShipId, 24), (hit.Targets[0].LastDamageWeaponId, hit.Targets[0].DestroyedByShipId, hit.Projectiles.Count));

        // The piece's last position; a ship whose edge is 5 px beyond it takes (6 - 2) x (1 - 5 / 10) + 2 = 4 and a drain of 125.
        TestWorld.Tick(free, SmallEnd - MiddleBurst - 100 - 1);
        var last = free.Projectiles[fastest];
        var end = last.Position + last.Velocity / 60 + Vector2.Normalize(last.Velocity) * (5 + 20);
        var bare = Fired(World(targets: Target(end)), SmallEnd - 1);
        Assert.Equal(500, bare.Targets[0].Hull);
        bare.Tick(default);
        Assert.Equal(496, bare.Targets[0].Hull, 0.02f);
        Assert.Empty(bare.Projectiles);
        var shielded = Fired(World(targets: Target(end, shield: 1000)), SmallEnd);
        Assert.Equal(875, shielded.Targets[0].Shield, 0.5f);
        Assert.Equal(500, shielded.Targets[0].Hull);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.6f)]
    [InlineData(-1.1f)]
    [InlineData(1.45f)]
    public void ABurstAtAWallPutsNoPieceBehindIt(float heading)
    {
        const int column = 19;
        const float face = column * SectorMap.TileSize;
        var world = Fired(World(WallMap(column, 2000), y: 16_000, heading: heading));
        int most = 0, smalls = 0;
        for (var i = 0; i < SmallEnd + 60; i++)
        {
            world.Tick(default);
            Assert.All(world.Projectiles, p => Assert.True(p.Position.X <= face, $"{p.WeaponId} at {p.Position}"));
            most = Math.Max(most, world.Projectiles.Count);
            smalls = Math.Max(smalls, world.Projectiles.Count(p => p.WeaponId == Small));
        }
        Assert.InRange(most, 5, 25);
        Assert.True(smalls > 5); // those that fly back into the open live on
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void AStoneThatOnlyGrazesAWallStillBurstsInTheOpen()
    {
        // Far from the map's origin a position is only exact to 0.002 px, so a step back along a nearly parallel course may not leave the wall.
        const int column = 1100;
        var map = WallMap(column, 2000);
        var bursts = 0;
        var buried = new List<string>();
        for (var i = 0; i < 400; i++)
        {
            var heading = MathF.PI / 2 - 0.0005f * (i + 1);
            var world = World(map, y: 15_000 + i * 1.37f, heading: heading, x: column * SectorMap.TileSize - 250 * MathF.Cos(heading));
            world.Tick(Fire);
            while (world.Projectiles[0].WeaponId == Launcher) world.Tick(default);
            Assert.Equal(5, world.Projectiles.Count);
            if (world.Projectiles[0].Position.X < column * SectorMap.TileSize - 1) continue; // its time ran out first
            bursts++;
            if (world.Projectiles.Any(p => map.IsBlocked(p.Position))) buried.Add($"{0.0005f * (i + 1):0.0000}");
        }
        Assert.True(bursts > 300, $"only {bursts} stones met the wall");
        Assert.True(buried.Count == 0, $"{buried.Count} of {bursts} bursts began inside the wall, at these angles to it: {string.Join(", ", buried)}");
    }

    [Fact]
    public void TheMeteorShowerHazardGoesOnUnchanged()
    {
        // The sector hazard (VEH 402, ITM 1007) shares only the word: it stands here where the stone bursts.
        var shipped = MeteorShowerCatalog.FromJson(Data("hazards", "meteor_showers.json")).Shower;
        Assert.Equal(("1007", null), (shipped.Meteor.Id, shipped.Meteor.Fragments));
        var hazard = new MeteorShowerCatalog(shipped with { FireIntervalTicks = 100 }, [new MeteorShowerSpawnDefinition("46", 500, 200, 0, 0, 100_000, 100_000)], 7);
        WorldSimulation fired = World(meteors: hazard), quiet = World(meteors: hazard);
        for (var tick = 0; tick < 400; tick++)
        {
            fired.Tick(Fire);
            quiet.Tick(default);
            Assert.Equal(quiet.MeteorShowers.Select(s => (s.Id, s.Position)), fired.MeteorShowers.Select(s => (s.Id, s.Position)));
            Assert.Equal(Meteors(quiet), Meteors(fired));
            Assert.Equal(quiet.MeteorHits, fired.MeteorHits);
        }
        Assert.Equal((2L, 0L), (fired.ShotsFired, quiet.ShotsFired));
        Assert.True(quiet.MeteorHits > 0);

        static (string, Vector2, Vector2)[] Meteors(WorldSimulation world) => world.Projectiles.Where(p => p.OwnerShipId != WorldSimulation.PlayerShipId)
            .Select(p => (p.WeaponId, p.Position, p.Velocity)).ToArray();
    }
}
