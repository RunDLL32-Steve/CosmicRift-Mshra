using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// The Reflex Bomb and the bounces of every weapon whose item row has them, over the shipped derived data. Maps, rocks, ships and speeds are
/// NEW fixtures.
/// </summary>
public sealed class BounceTests
{
    private const string Reflex = "1067";
    private const int Size = 64, Pixels = Size * SectorMap.TileSize;
    private const int BounceSpeedField = 103, BounceCountField = 104;

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));

    private static readonly ShipInput Fire = new(0, 0, true);

    /// <summary>A plain shot of the given speed with no blast.</summary>
    private static WeaponDefinition Shot(int? bounces, float speed = 210, float seconds = 20) =>
        new() { Id = "ball", MuzzleVelocity = speed, LifetimeSeconds = seconds, Bounces = bounces };

    private static SectorMap Map(Func<int, int, bool> wall, Func<int, int, bool>? deletes = null)
    {
        var tiles = new byte[Size * Size];
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
                tiles[y * Size + x] = (byte)((wall(x, y) ? SectorMap.BlockedBit : 0) | (deletes?.Invoke(x, y) == true ? 1 : 0));
        var rules = Enumerable.Range(0, SectorMap.TerrainCount).Select(i => new TerrainRule(DeleteLiveWeapons: i == 1)).ToArray();
        return new SectorMap(Size, Size, tiles, Enumerable.Repeat(720, SectorMap.TerrainCount).ToArray(), terrainRules: rules);
    }

    private static WorldSimulation World(WeaponDefinition weapon, SectorMap? map, float x, float y, float degrees,
        IReadOnlyList<AsteroidDefinition>? rocks = null, params TargetDefinition[] targets)
    {
        var ship = new ShipDefinition
        {
            Reactor = new ShipReactor { MaximumEnergy = 5000, EnergyRegenerationPerSecond = 60 },
            Physics = new ShipPhysics { ForwardThrust = 100_000, MaximumSpeed = 300 },
        };
        var sector = new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = x, Y = y, Heading = degrees * MathF.PI / 180 }, Asteroids = [.. rocks ?? []], Targets = targets,
        };
        return new WorldSimulation(TestWorld.Catalog(ship, weapon, sector), map: map);
    }

    private static ProjectileState Fired(WorldSimulation world)
    {
        world.Tick(Fire);
        return Assert.Single(world.Projectiles);
    }

    /// <summary>Ticks until the shot has bounced once more and returns the velocity it had before.</summary>
    private static Vector2 UntilBounce(WorldSimulation world, ProjectileState shot)
    {
        var left = shot.BouncesLeft;
        for (var i = 0; i < 1300 && world.Projectiles.Count > 0; i++)
        {
            var before = shot.Velocity;
            world.Tick(default);
            if (shot.BouncesLeft < left) return before;
        }
        throw new Xunit.Sdk.XunitException($"The shot never bounced; it was last at {shot.Position}.");
    }

    private static IEnumerable<WeaponDefinition> WithParts(WeaponDefinition weapon) =>
        (weapon.Shots ?? []).Concat(weapon.Fragments ?? []).SelectMany(s => WithParts(s.Projectile)).Prepend(weapon);

    [Fact]
    public void ABounceOffARockBesideAWallNeverPutsTheShotInTheWall()
    {
        // The shot flies right, 0.02 px above a wall (y 208), and meets a rock above its course that throws it down towards the wall.
        const float y = 207.98f, rockRadius = 20;
        var shot = Shot(bounces: 2);
        var reach = rockRadius + shot.ProjectileRadius;
        var rock = new AsteroidDefinition { Id = "rock", X = 400, Y = y - reach * 0.8f, Radius = rockRadius };
        var world = World(shot, Map((_, ty) => ty == 13), 200, y, 0, [rock]);
        var fired = Fired(world);
        UntilBounce(world, fired);
        Assert.True(fired.Velocity.Y > 0);
        Assert.False(world.Map!.IsBlocked(fired.Position));
        Assert.True(fired.Position.X < 400 - reach * 0.6f);
        world.Tick(default);
        Assert.Equal(0, fired.BouncesLeft); // it then bounces off the wall as well, from the near side
        Assert.True(fired.Position.Y < 208);
    }

    // The original data.

    [RequiresOriginalAssetsFact]
    public void TheReflexBombIsSoldAsItsItemRowSays()
    {
        var item = OriginalItemCatalog.Load(OriginalAssets.Root!).ById(1067);
        var row = item.Record;
        Assert.Equal(("Reflex Bomb", "(10|11|2)!%1"), (item.Name, row.Value(5)));
        Assert.Equal((7000, 5500, 6, 4, 1000), (row.Int(8).Value, row.Int(15).Value, row.Int(20).Value, row.Int(BounceCountField).Value, row.Int(BounceSpeedField).Value));
        var sold = Station.Weapons.Single(w => w.Id == Reflex);
        Assert.Equal((7000L, 5500L, WeaponFitting.BombSlot), (sold.Price, sold.Sell!.Value, sold.HeldCategory));
        Assert.Null(sold.AmmoItemId);
        // f[5] names the RPG licences 10, 11 and 2; the legacy starter counts as the Asp, which is one of them.
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!);
        var expected = new[] { 2, 10, 11 }.Select(skill => hulls.BySkillId(skill).VehicleId.ToString()).Append("starter_interceptor").Order();
        Assert.Equal(expected, sold.Hulls.Order());
        var bomb = Weapon(Reflex);
        Assert.Equal((210f, 20f, 1.5f, 350f, 15f, 750f), (bomb.MuzzleVelocity, bomb.LifetimeSeconds, bomb.CooldownSeconds, bomb.EnergyCost, bomb.Damage, bomb.ShieldDrain!.Value));
        Assert.Equal((100f, 5f, 100f, 0f, true), (bomb.Blast!.HullRadius, bomb.Blast.HullOuter, bomb.Blast.DrainRadius, bomb.Blast.DrainOuter, bomb.Blast.HurtsOwner));
        Assert.Equal((4, DamageType.Energy), (bomb.Bounces, bomb.DamageType));
        Assert.True(bomb.InheritsShipVelocity && (bomb.InheritedVelocityShare ?? 1) == 1); // f[94]=1000
    }

    [Theory]
    [InlineData("1067", 4)]
    [InlineData("1004", 1)]
    [InlineData("1036", 1)]
    [InlineData("1041", 1)]
    [InlineData("1084", 1)]
    [InlineData("1073", 2)]
    [InlineData("1040", 2)]
    [InlineData("1043", 2)]
    public void TheEightBouncingWeaponsKeepTheirCounts(string id, int bounces) => Assert.Equal(bounces, Weapon(id).Bounces);

    [RequiresOriginalAssetsFact]
    public void EveryStoreWeaponAndEveryShotItThrowsBouncesAsItsRowSays()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var bouncing = new List<string>();
        foreach (var weapon in Station.Weapons.SelectMany(w => WithParts(Weapon(w.Id))))
        {
            var item = items.ById(int.Parse(weapon.Id));
            if (weapon.Shots is not null) // a type 8 row lists shots there and does not fly itself
            {
                Assert.Equal((8, null, null), (item.RecordType, weapon.Bounces, weapon.PassesThrough));
                continue;
            }
            var count = item.Record.Int(BounceCountField).Value;
            Assert.Equal((weapon.Id, count > 0 ? count : (int?)null, count < 0), (weapon.Id, weapon.Bounces, weapon.PassesThrough == true));
            if (count <= 0) continue;
            Assert.Equal((weapon.Id, 1000), (weapon.Id, item.Record.Int(BounceSpeedField).Value));
            Assert.Null(weapon.BounceSpeedShare); // all of it
            Assert.Equal(weapon.Id is "1086" or "1087", weapon.Curve is not null); // the Bio Orbitor's pulses
            bouncing.Add(weapon.Id);
        }
        Assert.Superset(new HashSet<string> { "1067", "1004", "1036", "1041", "1084", "1073", "1040", "1043" }, bouncing.ToHashSet());
    }

    // Walls.

    [Theory]
    [InlineData(0, -1, 1)]
    [InlineData(180, -1, 1)]
    [InlineData(90, 1, -1)]
    [InlineData(-90, 1, -1)]
    [InlineData(20, -1, 1)]
    [InlineData(160, -1, 1)]
    [InlineData(-20, -1, 1)]
    [InlineData(-160, -1, 1)]
    [InlineData(70, 1, -1)]
    [InlineData(110, 1, -1)]
    [InlineData(-70, 1, -1)]
    [InlineData(-110, 1, -1)]
    public void AWallTurnsOnlyThePartOfTheVelocityThatRunsIntoIt(float degrees, int x, int y)
    {
        // The fifth tile round the edge is a wall, and the shot starts in the middle of the room.
        var world = World(Shot(4), Map((tx, ty) => tx is 4 or Size - 5 || ty is 4 or Size - 5), Pixels / 2f, Pixels / 2f, degrees);
        var shot = Fired(world);
        var before = UntilBounce(world, shot);
        TestWorld.Near(before * new Vector2(x, y), shot.Velocity, 0.001f);
        Assert.Equal(210, shot.Velocity.Length(), 0.01f);
        Assert.Equal(3, shot.BouncesLeft);
    }

    [Theory]
    [InlineData(0.9f)]
    [InlineData(0.95f)]
    [InlineData(null)]
    public void EachBounceKeepsTheWeaponsShareOfTheSpeed(float? share) // 0.9 and 0.95 are the debris rows' f[103]
    {
        var world = World(Shot(3) with { BounceSpeedShare = share }, Map((x, _) => x is 20 or 40), 512, 512, 25);
        var shot = Fired(world);
        for (var bounce = 1; bounce <= 3; bounce++)
        {
            var before = UntilBounce(world, shot);
            Assert.Equal(new ShotEvent(ShotEventKind.Bounced, "ball", shot.Position), Assert.Single(world.ShotEvents));
            TestWorld.Near(before * new Vector2(-1, 1) * (share ?? 1), shot.Velocity, 0.001f);
            Assert.Equal(210 * MathF.Pow(share ?? 1, bounce), shot.Velocity.Length(), 0.01f);
        }
        for (var i = 0; i < 300 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.True(shot.AgeTicks < shot.LifetimeTicks); // the fourth wall ends it
    }

    [Theory]
    [InlineData(-0.1f)]
    [InlineData(1.1f)]
    [InlineData(float.NaN)]
    public void AShareOutsideNoneToAllIsRefused(float share) =>
        Assert.Throws<ArgumentException>(() => World(Shot(1) with { BounceSpeedShare = share }, null, 0, 0, 0));

    [Fact]
    public void TheRunRepeatsExactly_AndTheHashCountsUsedBounces()
    {
        // Two weapons that differ only in their count give the same hash until a bounce is used.
        WorldSimulation Run(int bounces) => World(Weapon(Reflex) with { Bounces = bounces }, Map((x, _) => x is 20 or 40), 512, 512, 25);
        var (first, second, fewer) = (Run(4), Run(4), Run(3));
        var shot = Fired(first);
        Fired(second);
        Fired(fewer);
        for (var i = 0; i < 1300 && fewer.Projectiles.Count > 0; i++)
        {
            Assert.Equal(WorldStateHasher.Hash(first), WorldStateHasher.Hash(second));
            Assert.Equal(shot.BouncesLeft == 4, WorldStateHasher.Hash(first) == WorldStateHasher.Hash(fewer));
            foreach (var world in new[] { first, second, fewer }) world.Tick(default);
        }
        Assert.Equal((0, 1), (shot.BouncesLeft, first.Projectiles.Count)); // the other shot ended on the wall this one bounced off last
    }

    [Theory]
    [InlineData(45, 1, 1)]
    [InlineData(135, -1, 1)]
    [InlineData(-45, 1, -1)]
    [InlineData(-135, -1, -1)]
    public void AnInnerCornerSendsAShotStraightBack(float degrees, int x, int y)
    {
        var world = World(Shot(4), Map((tx, ty) => tx is 4 or Size - 5 || ty is 4 or Size - 5), Pixels / 2f, Pixels / 2f, degrees);
        var shot = Fired(world);
        var before = shot.Velocity;
        Assert.Equal((x, y), (MathF.Sign(before.X), MathF.Sign(before.Y)));
        UntilBounce(world, shot);
        TestWorld.Tick(world, 1); // rounding decides whether it meets the corner itself or one wall just before the other
        TestWorld.Near(-before, shot.Velocity, 0.01f);
        Assert.InRange(shot.BouncesLeft, 2, 3);
        Assert.False(world.Map!.IsBlocked(shot.Position));
    }

    [Theory]
    [InlineData(45, -3, -1, 1)] // three pixels to the left of the corner's line: it lands on the top face
    [InlineData(45, 3, 1, -1)]
    [InlineData(135, -3, 1, -1)]
    [InlineData(135, 3, -1, 1)]
    [InlineData(-45, -3, -1, 1)]
    [InlineData(-45, 3, 1, -1)]
    [InlineData(-135, -3, 1, -1)]
    [InlineData(-135, 3, -1, 1)]
    public void AnOuterCornerTurnsAShotByTheFaceItStrikes(float degrees, float aside, int x, int y)
    {
        // A lone 2 x 2 block round (512, 512). The shot flies at the corner that faces it, a little beside it.
        var angle = degrees * MathF.PI / 180;
        var course = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var corner = new Vector2(512) - new Vector2(MathF.Sign(course.X), MathF.Sign(course.Y)) * 16;
        var from = corner - course * 200 + new Vector2(aside, 0);
        var world = World(Shot(4), Map((tx, ty) => tx is 31 or 32 && ty is 31 or 32), from.X, from.Y, degrees);
        var shot = Fired(world);
        var before = UntilBounce(world, shot);
        TestWorld.Near(before * new Vector2(x, y), shot.Velocity, 0.001f);
        TestWorld.Tick(world, 60);
        Assert.Equal(3, shot.BouncesLeft);
    }

    [Fact]
    public void AShotFliesDownASlitOneTileWide_AndBouncesAtItsEnd()
    {
        var map = Map((x, y) => x is >= 30 and <= 50 && (y != 20 || x == 50));
        var straight = World(Shot(4), map, 100, 20 * 16 + 8, 0);
        var shot = Fired(straight);
        UntilBounce(straight, shot);
        Assert.InRange(shot.Position.X, 50 * 16 - 0.1f, 50 * 16);
        TestWorld.Tick(straight, 200);
        Assert.Equal(3, shot.BouncesLeft);
        Assert.InRange(shot.Position.X, 0, 30 * 16); // out again the way it came
        // Slightly off course it zigzags between the two sides.
        var zigzag = World(Shot(4), map, 460, 20 * 16 + 8, 12);
        shot = Fired(zigzag);
        for (var i = 0; i < 4; i++)
        {
            var before = UntilBounce(zigzag, shot);
            TestWorld.Near(before * new Vector2(1, -1), shot.Velocity, 0.001f);
            Assert.InRange(shot.Position.Y, 320, 336);
        }
    }

    [Theory]
    [InlineData(0.01f)]
    [InlineData(-0.01f)]
    [InlineData(0.2f)]
    [InlineData(-0.2f)]
    public void AShotThatOnlyGrazesAWallBouncesToo(float degrees)
    {
        // It starts a tenth of a pixel from the wall it slowly drifts into (the muzzle itself is already up to 0.07 px nearer).
        var y = degrees > 0 ? 40 * 16 - 0.1f : 20 * 16 + 0.1f;
        var world = World(Shot(1, 400), Map((_, ty) => ty is 40 or 19), 100, y, degrees);
        var shot = Fired(world);
        for (var i = 0; i < 100 && shot.BouncesLeft > 0; i++)
        {
            Assert.Single(world.Projectiles);
            world.Tick(default);
        }
        Assert.Equal((0, 1), (shot.BouncesLeft, world.Projectiles.Count));
        Assert.Equal(-MathF.Sign(degrees), MathF.Sign(shot.Velocity.Y));
        Assert.Equal(400, shot.Velocity.Length(), 0.01f);
    }

    [Theory]
    [InlineData(0, 1008, 512)]
    [InlineData(180, 0, 512)]
    [InlineData(90, 512, 1008)]
    [InlineData(-90, 512, 0)]
    public void TheEdgeOfTheMapIsAWall(float degrees, float x, float y)
    {
        var world = World(Shot(1), Map((_, _) => false), 512, 512, degrees);
        var shot = Fired(world);
        var before = UntilBounce(world, shot);
        TestWorld.Near(-before, shot.Velocity, 0.01f);
        Assert.InRange(shot.Position.X, 0, Pixels);
        Assert.InRange(shot.Position.Y, 0, Pixels);
        Assert.InRange(Vector2.Distance(shot.Position, new Vector2(x, y)), 0, 16.1f);
    }

    [Fact]
    public void TheReflexBombExplodesOnTheWallAfterItsFourthBounce_AndNotBefore()
    {
        // Between columns 40 and 50 the walls are 144 px apart; the target lies outside, 20 px from the right wall's near face.
        var target = new TargetDefinition { Id = "t", X = 850, Y = 512, Radius = 20, Hull = 500, Shield = 0 };
        var world = World(Weapon(Reflex), Map((x, _) => x is 40 or 50), 700, 512, 0, null, target);
        var shot = Fired(world);
        for (var i = 0; i < 4; i++)
        {
            UntilBounce(world, shot);
            Assert.Equal((210f, 500f), (shot.Velocity.Length(), world.Targets[0].Hull));
        }
        for (var i = 0; i < 100 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Empty(world.Projectiles);
        Assert.Equal(800, shot.Position.X, 0.01f); // right, left, right, left, and off on the right
        Assert.Equal(500 - (15 - 10 * 30f / 100), world.Targets[0].Hull, 0.01f); // 30 px from the target's edge
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void AShotFiredWithTheMuzzleInAWallBouncesFromItsNearSide(int bounces)
    {
        var world = World(Shot(bounces), Map((x, _) => x >= 34), 512 + 25, 512, 0); // the ship is clear and its muzzle is not
        world.Tick(Fire);
        var shot = Assert.Single(world.Projectiles);
        Assert.Equal((1, bounces - 1), (world.ShotsFired, shot.BouncesLeft));
        Assert.True(shot.Velocity.X < 0 && shot.Position.X < 34 * 16);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(33)]
    public void TerrainThatDeletesShotsIsNoWall(float degrees)
    {
        var world = World(Shot(4), Map((_, _) => false, (x, _) => x >= 40), 512, 512, degrees);
        var shot = Fired(world);
        for (var i = 0; i < 100 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Equal((0, 4), (world.Projectiles.Count, shot.BouncesLeft));
        Assert.Equal(640, shot.Position.X, 0.01f);
    }

    [Fact]
    public void DriftAndTheShotsOwnVelocityBothTurn()
    {
        // The ship flies at 45 degrees and fires after it has turned, so the shot's two parts point different ways.
        var world = World(Shot(2), Map((x, _) => x == 60), 100, 300, 45);
        TestWorld.Tick(world, 30, new ShipInput(1, 0, false));
        TestWorld.Tick(world, 20, new ShipInput(0, -1, false));
        var drift = world.Player.Velocity;
        var heading = world.Player.Heading;
        var shot = Fired(world);
        var own = new Vector2(MathF.Cos(heading), MathF.Sin(heading)) * 210;
        Assert.True(MathF.Abs(own.X * drift.Y - own.Y * drift.X) > 1000);
        TestWorld.Near(own + drift, shot.Velocity, 0.01f);
        UntilBounce(world, shot);
        TestWorld.Near((own + drift) * new Vector2(-1, 1), shot.Velocity, 0.01f);
    }

    [Fact]
    public void ABounceOnItsLastTickDoesNotLengthenAShotsLife()
    {
        // Every start position a pixel further back moves the bounce, so some shot bounces on its last tick.
        var map = Map((x, _) => x == 50);
        var onLastTick = 0;
        for (var back = 0; back < 120; back++) // the shot flies 105 px in all
        {
            var world = World(Shot(1, 210, 0.5f), map, 760 - back, 512, 0);
            var shot = Fired(world);
            var ticks = 1;
            for (; ticks < 100 && world.Projectiles.Count > 0; ticks++)
            {
                var left = shot.BouncesLeft;
                world.Tick(default);
                if (shot.BouncesLeft < left && shot.AgeTicks == shot.LifetimeTicks) onLastTick++;
            }
            Assert.Equal(30, ticks);
        }
        Assert.True(onLastTick > 0);
    }

    // Rocks.

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(-10)]
    [InlineData(35)]
    [InlineData(-42)]
    [InlineData(42.9f)] // a graze: the two radii are 40 and 3
    public void ARockThrowsAShotBackByTheLineFromItsCentre(float aside)
    {
        var world = World(Shot(2), null, 0, 0, 0, [new AsteroidDefinition { Id = "rock", X = 200, Y = aside, Radius = 40 }]);
        var shot = Fired(world);
        var before = UntilBounce(world, shot);
        var normal = new Vector2(-MathF.Sqrt(43 * 43 - aside * aside), -aside) / 43;
        TestWorld.Near(before - 2 * Vector2.Dot(before, normal) * normal, shot.Velocity, 0.5f);
        Assert.Equal(210, shot.Velocity.Length(), 0.01f);
        TestWorld.Tick(world, 100);
        Assert.Equal((1, 1), (shot.BouncesLeft, world.Projectiles.Count));
    }

    [Fact]
    public void AShotFiredInsideARockGoesOffAtOnce()
    {
        // The muzzle is 18 px ahead of the ship's centre, which touches the rock's edge at 14.
        var world = World(Shot(4), null, 0, 0, 0, [new AsteroidDefinition { Id = "rock", X = 54.1f, Y = 0, Radius = 40 }]);
        world.Tick(Fire);
        Assert.Equal((1, 0), (world.ShotsFired, world.Projectiles.Count));
    }

    // Ships.

    [Fact]
    public void ABouncedShotStillHitsATarget()
    {
        // The target stands beside the ship's line: only the bounced shot, coming back down, reaches it.
        var target = new TargetDefinition { Id = "t", X = 300, Y = 682, Radius = 20, Hull = 500, Shield = 0 };
        var world = World(Weapon("1004"), Map((x, _) => x == 40), 512, 512, 20, null, target);
        var shot = Fired(world);
        for (var i = 0; i < 300 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Equal(0, shot.BouncesLeft);
        Assert.Equal(500 - 5, world.Targets[0].Hull, 0.01f);
        Assert.Equal("1004", world.Targets[0].LastDamageWeaponId);
    }

    [Fact]
    public void ABouncedShotFliesThroughTheShipThatFiredIt_ButItsBlastDoesNot()
    {
        var world = World(Weapon(Reflex), Map((x, _) => x is 26 or 40), 512, 512, 0);
        var full = (world.Player.Hull, world.Player.Shield);
        var shot = Fired(world);
        UntilBounce(world, shot);
        var through = false;
        while (shot.BouncesLeft > 0)
        {
            UntilBounce(world, shot);
            through |= shot.Position.X < world.Player.Position.X;
        }
        Assert.True(through);
        Assert.Equal(full, (world.Player.Hull, world.Player.Shield));
        for (var i = 0; i < 200 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Empty(world.Projectiles);
        Assert.InRange(MathF.Abs(shot.Position.X - world.Player.Position.X), 0, 114 + 20);
        // f[116] damageMode 0 filters no one out: 128 px to the right wall is out of the 100 px blast, 80 px to the left one is not.
        Assert.Equal(shot.Position.X < 512, (world.Player.Hull, world.Player.Shield) != full);
        // One wall nearer, the fifth hit comes back to the pilot.
        var near = World(Weapon(Reflex), Map((x, _) => x is 24 or 35), 512, 512, 0);
        shot = Fired(near);
        for (var i = 0; i < 600 && near.Projectiles.Count > 0; i++) near.Tick(default);
        Assert.Equal(0, shot.BouncesLeft);
        Assert.NotEqual(full, (near.Player.Hull, near.Player.Shield));
    }

    // Any map.

    [Fact]
    public void OnAnyMapAShotStaysInTheOpen_KeepsItsSpeed_AndUsesEveryBounce()
    {
        var random = new Random(1067);
        long total = 0, exploded = 0;
        for (var run = 0; run < 1500; run++)
        {
            var density = random.NextDouble() * 0.35;
            var walls = new bool[Size * Size];
            for (var i = 0; i < walls.Length; i++) walls[i] = random.NextDouble() < density;
            for (var y = 30; y < 34; y++) for (var x = 30; x < 34; x++) walls[y * Size + x] = false; // room for the ship and its muzzle
            var map = Map((x, y) => walls[y * Size + x]);
            var rocks = run % 3 == 0
                ? Enumerable.Range(0, 12).Select(i => new AsteroidDefinition { Id = $"r{i}", X = random.Next(Pixels), Y = random.Next(Pixels), Radius = random.Next(5, 60) })
                    .Where(r => Vector2.Distance(new Vector2(r.X, r.Y), new Vector2(512)) > r.Radius + 45).ToList()
                : [];
            var speed = (run % 4) switch { 0 => 210f, 1 => 400f, 2 => 3000f, _ => 20_000f }; // the last flies 333 px a tick
            var bounces = random.Next(0, 21);
            // Every tenth heading is a multiple of 45 degrees, where shots meet edges and corners exactly.
            var degrees = run % 10 == 0 ? random.Next(8) * 45f : random.NextSingle() * 360;
            var weapon = Shot(bounces, speed, seconds: 5);
            var world = World(weapon, map, 512, 512, degrees, rocks);
            if (run % 2 == 0)
            {
                TestWorld.Tick(world, 1, new ShipInput(1, 0, false)); // gives the shot drift
                TestWorld.Tick(world, 3, new ShipInput(0, 1, false));
            }
            world.Tick(Fire);
            if (world.Projectiles.Count == 0) { Assert.True(speed > 1000 || bounces == 0); continue; }
            var shot = world.Projectiles[0];
            var full = shot.Velocity.Length();
            var why = $"run {run}: {bounces} bounces, speed {full}, heading {degrees}";
            for (var tick = 1; ; tick++)
            {
                var (from, course, left) = (shot.Position, shot.Velocity, shot.BouncesLeft);
                Assert.False(map.IsBlocked(from), $"{why}: inside a wall at {from}");
                Assert.InRange(shot.Velocity.Length(), full * 0.9999f, full * 1.0001f);
                world.Tick(default);
                var gone = world.Projectiles.Count == 0;
                if (gone && shot.AgeTicks < shot.LifetimeTicks)
                {
                    Assert.True(shot.BouncesLeft == 0, $"{why}: exploded at {shot.Position} with {shot.BouncesLeft} bounces left");
                    exploded++;
                }
                Assert.InRange(left - shot.BouncesLeft, 0, 1);
                var hit = gone || shot.BouncesLeft < left;
                total += left - shot.BouncesLeft;
                // Walk the way it flew: nothing on it is solid. The last 0.1 px before a hit may lie on the surface.
                var length = Vector2.Distance(from, shot.Position) - (hit ? 0.1f : 0);
                var unit = Vector2.Normalize(course);
                for (var d = 0f; d < length; d += 0.5f)
                {
                    var at = from + unit * d;
                    Assert.False(map.IsBlocked(at), $"{why}: flew through a wall at {at}");
                    Assert.DoesNotContain(rocks, r => Vector2.Distance(at, new Vector2(r.X, r.Y)) < r.Radius + shot.Radius - 0.05f);
                }
                if (gone) break;
                Assert.True(tick < 400, why);
            }
        }
        Assert.True(total > 5000 && exploded > 500, $"Only {total} bounces and {exploded} explosions were seen.");
    }
}
