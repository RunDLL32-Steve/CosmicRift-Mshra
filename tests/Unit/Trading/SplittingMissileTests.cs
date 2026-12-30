using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// The MIRV Missile Launcher (ITM id 1047) and the BioMissile Storm Launcher (id 1063): an unarmed carrier that splits into six pieces.
/// The raw rows are compared with the shipped derived data. Ships, targets, walls and zones are NEW fixtures.
/// </summary>
public sealed class SplittingMissileTests
{
    private const string Mirv = "1047", Storm = "1063", MirvMissiles = "2002", StormMissiles = "2013", MissileKit = "83", RefinedTellerium = "2004";
    /// <summary>0.65 s at 60 ticks a second.</summary>
    private const int CarrierTicks = 39;
    private const float ShipX = 200, ShipY = 1000;

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));
    private static WeaponDefinition Piece(string launcher, string id) => Weapon(launcher).Fragments!.First(f => f.Projectile.Id == id).Projectile;

    private static WorldSimulation World(WeaponDefinition weapon, SectorMap? map = null, float speed = 0, params TargetDefinition[] targets)
    {
        var ship = new ShipDefinition
        {
            Reactor = new ShipReactor { MaximumEnergy = 5000, EnergyRegenerationPerSecond = 0 },
            Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = true },
        };
        var sector = new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = ShipX, Y = ShipY, Heading = 0, VelocityX = speed }, Targets = targets };
        var hold = weapon.Ammo is { } ammo ? new Dictionary<string, int> { [ammo.ItemId] = Station.Ammunition.Single(a => a.Id == ammo.ItemId).MaxCarried } : null;
        return new WorldSimulation(TestWorld.Catalog(ship, weapon, sector), Station.CreateCargoCatalog(100_000), hold, map: map);
    }

    private static TargetDefinition Target(float x, float y, float radius = 20) => new() { Id = "t", X = x, Y = y, Radius = radius, Hull = 500, Shield = 5000 };

    private static void Fire(WorldSimulation world) => world.Tick(new ShipInput(0, 0, true));

    /// <summary>Fires and stops on the tick of the split.</summary>
    private static void FireAndSplit(WorldSimulation world)
    {
        Fire(world);
        TestWorld.Tick(world, CarrierTicks - 1);
    }

    /// <summary>A 200 x 200 tile map with <paramref name="tile"/> in every column from <paramref name="from"/> on.</summary>
    private static SectorMap Map(int from, byte tile)
    {
        var tiles = new byte[200 * 200];
        for (var i = 0; i < tiles.Length; i++)
            if (i % 200 >= from) tiles[i] = tile;
        var rules = Enumerable.Repeat(TerrainRule.Open, SectorMap.TerrainCount).ToArray();
        rules[9] = new TerrainRule(Safety: true);
        rules[10] = new TerrainRule(Safety: true, DeleteLiveWeapons: true);
        return new SectorMap(200, 200, tiles, Enumerable.Repeat(720, 16).ToArray(), terrainRules: rules);
    }

    private static float Degrees(Vector2 v) => MathF.Atan2(v.Y, v.X) * 180 / MathF.PI;

    [Theory]
    [InlineData(Mirv, 14000, 5000, new[] { "2011", "2012" }, MirvMissiles, 85, 85)] // f[5] 16|15: Ravager and Excelsior
    [InlineData(Storm, 15000, 5500, new[] { "2001", "2003" }, StormMissiles, 90, 65)] // f[5] 1|3: Skithist and Kragath
    public void TheLaunchersKeepTheirOriginalNumbers(string id, long price, long resale, string[] hulls, string ammo, long round, long roundResale)
    {
        var sold = Station.Weapons.Single(w => w.Id == id);
        Assert.Equal((WeaponFitting.MissileSlot, price, resale, ammo), (sold.HeldCategory, sold.Price, sold.Sell!.Value, sold.AmmoItemId));
        Assert.Equal(hulls, sold.Hulls);
        var rounds = Station.Ammunition.Single(a => a.Id == ammo);
        Assert.Equal((round, roundResale, 0L, 4), (rounds.Buy, rounds.Sell, rounds.UnitWeight, rounds.MaxCarried));
        var w = Weapon(id);
        Assert.Equal((275f, 150f, 4f, 0.65f, 0.65f), (w.MuzzleVelocity, w.EnergyCost, w.CooldownSeconds, w.LifetimeSeconds, w.ArmSeconds!.Value));
        Assert.Equal((0f, (float?)0f, true, new WeaponAmmo(ammo, 1)), (w.Damage, w.ShieldDrain, w.ExplodesAtEnd!.Value, w.Ammo!));
        Assert.Equal(0.55f, w.InheritedVelocityShare!.Value, 0.0001f);
        Assert.Null(w.Blast);
        Assert.Null(w.Clip);
        Assert.Null(w.DamageType);
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(1047, 3008, new[] { 1045, 1048, 1045, 1046, 1049, 1046 })]
    [InlineData(1063, 3012, new[] { 1059, 1062, 1066, 1058, 1061, 1064 })]
    public void EveryValueMatchesTheItemRows(int id, int burst, int[] pieces)
    {
        var root = OriginalAssets.Root!;
        var items = OriginalItemCatalog.Load(root);
        var hulls = OriginalHullCatalog.Load(root);
        RawRecord Row(int item) => items.ById(item).Record;
        int F(int item, int field) => Row(item).Int(field).Value;
        var key = id.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var sold = Station.Weapons.Single(w => w.Id == key);
        Assert.Equal((F(id, 8), F(id, 15), F(id, 20)), ((int)sold.Price, (int)sold.Sell!.Value, sold.HeldCategory));
        var skills = Row(id).Value(5).Split('|').Select(int.Parse).ToHashSet();
        Assert.Equal(hulls.Hulls.Where(h => skills.Contains(h.SkillId)).Select(h => h.VehicleId.ToString(System.Globalization.CultureInfo.InvariantCulture)).Order(), sold.Hulls.Order());
        var ammo = F(id, 31);
        var rounds = Station.Ammunition.Single(a => a.Id == ammo.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal((F(ammo, 8), F(ammo, 15), F(ammo, 7), -F(ammo, 13)), ((int)rounds.Buy, (int)rounds.Sell, (int)rounds.UnitWeight, rounds.MaxCarried));

        var carrier = Weapon(key);
        Assert.Equal((-65, 65, burst), (F(id, 110), F(id, 115), F(id, 142)));
        Assert.All(new[] { 152, 156, 160, 171, 172 }, field => Assert.Equal(0, F(id, field)));
        AssertFlight(carrier, id);
        Assert.Equal((F(id, 36) / 1000f, F(id, 54) / 100f, F(id, 32)), (carrier.EnergyCost, carrier.CooldownSeconds, carrier.Ammo!.PerShot));

        Assert.Equal(pieces, Enumerable.Range(0, 6).Select(i => F(burst, 97 + 6 * i)));
        Assert.Equal(6, carrier.Fragments!.Sum(f => f.Count));
        for (var i = 0; i < 6; i++)
        {
            var (shot, child, first) = (carrier.Fragments![i], pieces[i], 97 + 6 * i);
            Assert.Equal((F(burst, first + 1), F(burst, first + 2), 0, F(burst, first + 4), 0),
                ((int)shot.Right, (int)shot.Forward, F(burst, first + 3), (int)shot.AngleDegrees, F(burst, first + 5)));
            var p = shot.Projectile;
            Assert.Equal(child.ToString(System.Globalization.CultureInfo.InvariantCulture), p.Id);
            AssertFlight(p, child);
            // A single projectile that bursts into nothing: no nested group and no way back to the carrier.
            Assert.Equal((6, 0, null, null), (F(child, 0), F(child, 142), p.Fragments, p.Shots));
            // Free of charge: the launcher's own energy and round paid for them.
            Assert.Equal((0f, null), (p.EnergyCost, p.Ammo));
            Assert.Equal((F(child, 156) / 1000f, F(child, 172) / 1000f, DamageType.Explosive), (p.Damage, p.ShieldDrain!.Value, p.DamageType!.Value));
            Assert.Equal((F(child, 155), F(child, 157) / 1000f, F(child, 171), F(child, 173) / 1000f, F(child, 116) == 0),
                ((int)p.Blast!.HullRadius, p.Blast.HullOuter, (int)p.Blast.DrainRadius, p.Blast.DrainOuter, p.Blast.HurtsOwner));
            var curve = p.Curve!;
            Assert.Equal((F(child, 111) / 100f, F(child, 112) / 100f), (curve.StartSeconds, curve.EndSeconds));
            Assert.Equal(F(child, 113) * 0.15f, curve.DegreesPerSecond, 0.001f);
            Assert.Equal(F(child, 114) * 15f, curve.DegreesPerSecondSquared, 0.001f);
        }

        void AssertFlight(WeaponDefinition w, int item)
        {
            Assert.Equal((F(item, 101) / 10f, Math.Abs(F(item, 110)) / 100f, F(item, 115) / 100f), (w.MuzzleVelocity, w.LifetimeSeconds, w.ArmSeconds!.Value));
            Assert.Equal(F(item, 110) < 0, w.ExplodesAtEnd == true);
            Assert.Equal(Math.Abs(F(item, 94)) / 1000f, w.InheritedVelocityShare!.Value, 0.0001f);
            Assert.Equal((null, null, null, null), (w.Bounces, w.Spread, w.Disables, w.PassesThrough));
        }
    }

    [Theory]
    [InlineData(Mirv, MirvMissiles)]
    [InlineData(Storm, StormMissiles)]
    public void AShotTakes150EnergyAndOneRound_EveryFourSeconds_UntilTheFourRoundsAreGone(string id, string ammo)
    {
        var world = World(Weapon(id));
        var fired = new List<int>();
        for (var tick = 0; tick < 6 * 240; tick++)
        {
            var before = world.ShotsFired;
            var energy = world.Player.Energy;
            Fire(world);
            if (world.ShotsFired == before) continue;
            fired.Add(tick);
            Assert.Equal((150f, 4 - fired.Count), (energy - world.Player.Energy, world.Cargo.Quantity(ammo)));
        }
        Assert.Equal(new[] { 0, 240, 480, 720 }, fired);
    }

    [Theory]
    [InlineData(Mirv)]
    [InlineData(Storm)]
    public void TheCarrierFliesThroughShips_AndSplitsWhenItsLifeRunsOut(string id)
    {
        // Two ships in its way: one it crosses, one it is inside of when it splits.
        var end = CarrierEnd(id);
        var world = World(Weapon(id), null, 0, Target(ShipX + 100, ShipY), Target(end.X, end.Y) with { Id = "u" });
        Fire(world);
        for (var i = 1; i < CarrierTicks; i++)
        {
            Assert.Equal(id, Assert.Single(world.Projectiles).WeaponId);
            Assert.False(world.Projectiles[0].IsArmed);
            world.Tick(default);
        }
        Assert.Equal(6, world.Projectiles.Count);
        Assert.Equal(1, world.ShotsFired);
        // 275 px/s for 0.65 s.
        Assert.Equal(275 * 0.65f, end.X - ShipX - world.Player.Radius - 4, 0.1f);
        Assert.All(world.Projectiles, p => TestWorld.Near(end, p.Position, 0.1f));
        Assert.All(world.Targets, t => Assert.Equal((500f, 5000f, null), (t.Hull, t.Shield, t.LastDamagedByShipId)));
    }

    private static Vector2 CarrierEnd(string id)
    {
        var world = World(Weapon(id));
        FireAndSplit(world);
        return world.Projectiles[0].Position;
    }

    [Theory]
    [InlineData(Mirv, 0, 330, new[] { 150f, 125, 150, 150, 125, 150 })]
    [InlineData(Mirv, 325, 544.5f, new[] { 150f, 125, 150, 150, 125, 150 })] // the Ravager's top speed
    [InlineData(Storm, 0, 330, new[] { 250f, 250, 200, 250, 250, 200 })]
    [InlineData(Storm, 335, 551.1f, new[] { 250f, 250, 200, 250, 250, 200 })] // the Skithist's
    public void SixPiecesLeaveAtTheirAngles_With120PercentOfTheCarriersVelocity(string id, float shipSpeed, float carried, float[] speeds)
    {
        var world = World(Weapon(id), null, shipSpeed);
        FireAndSplit(world);
        Assert.Equal(Weapon(id).Fragments!.Select(f => f.Projectile.Id), world.Projectiles.Select(p => p.WeaponId));
        // Carried: 1.2 x (275 + 0.55 x the ship's speed).
        Assert.Equal(1.2f * (275 + 0.55f * shipSpeed), carried, 0.01f);
        var own = world.Projectiles.Select(p => p.Velocity - new Vector2(carried, 0)).ToList();
        float[] angles = [-5, -10, -15, 5, 10, 15];
        for (var i = 0; i < 6; i++)
        {
            Assert.Equal(speeds[i], own[i].Length(), 0.02f);
            Assert.Equal(angles[i], Degrees(own[i]), 0.02f);
            Assert.True(world.Projectiles[i].Velocity.X > MathF.Max(400, shipSpeed + 250), "A piece leaves its carrier and its ship behind.");
            Assert.Equal((0, WorldSimulation.PlayerShipId), (world.Projectiles[i].AgeTicks, world.Projectiles[i].OwnerShipId));
        }
    }

    /// <summary>
    /// The total turn worked out from the row: f[113] x t + f[114] x t x t / 2 over t = f[112] - f[111], in thousandths of a yaw unit
    /// (240 to the circle).
    /// </summary>
    [Theory]
    [InlineData(Mirv, "1045", 0, 22, -350, 75, 15.675f)]
    [InlineData(Mirv, "1048", 0, 22, -350, 50, 6.6f)]
    [InlineData(Mirv, "1046", 0, 22, 350, -75, -15.675f)]
    [InlineData(Mirv, "1049", 0, 22, 350, -50, -6.6f)]
    [InlineData(Storm, "1059", 50, 135, 350, -75, -361.78125f)]
    [InlineData(Storm, "1062", 50, 250, 150, -25, -705f)]
    [InlineData(Storm, "1066", 50, 240, 100, -15, -377.625f)]
    [InlineData(Storm, "1058", 50, 135, -350, 75, 361.78125f)]
    [InlineData(Storm, "1061", 50, 250, -150, 25, 705f)]
    [InlineData(Storm, "1064", 50, 240, -100, 15, 377.625f)]
    public void EachPieceTurnsAsFarAsItsRowSays_AndThenFliesStraight(string launcher, string piece, int from, int to, int speed, int acceleration, float total)
    {
        float t = to - from;
        Assert.Equal(total, (speed * t + acceleration * t * t / 2) / 1000 * 360 / 240, 0.001f);

        var world = World(Weapon(launcher));
        FireAndSplit(world);
        var shot = world.Projectiles.First(p => p.WeaponId == piece);
        Vector2 Own() => shot.Velocity - new Vector2(330, 0);
        var (heading, turned, length) = (Degrees(Own()), 0f, Own().Length());
        var end = (int)MathF.Ceiling(to * 0.6f);
        for (var tick = 1; tick <= end + 30; tick++)
        {
            world.Tick(default);
            var now = Degrees(Own());
            var step = MathF.IEEERemainder(now - heading, 360);
            if (tick <= from * 0.6f || tick > end) Assert.Equal(0, step, 0.01f);
            turned += step;
            heading = now;
        }
        Assert.Equal(total, turned, 0.05f);
        Assert.Equal(length, Own().Length(), 0.05f);
    }

    [Theory]
    [InlineData(Mirv)]
    [InlineData(Storm)]
    public void LeftAndRightPiecesMirrorEachOther(string id)
    {
        var world = World(Weapon(id));
        FireAndSplit(world);
        for (var tick = 0; tick < 320; tick++)
        {
            Assert.Equal(6, world.Projectiles.Count);
            for (var i = 0; i < 3; i++)
            {
                var (one, other) = (world.Projectiles[i].Position, world.Projectiles[i + 3].Position);
                TestWorld.Near(new Vector2(one.X, 2 * ShipY - one.Y), other, 0.1f);
            }
            world.Tick(default);
        }
    }

    [Theory]
    [InlineData(Mirv, "1045", 12)]
    [InlineData(Mirv, "1048", 12)]
    [InlineData(Mirv, "1046", 12)]
    [InlineData(Mirv, "1049", 12)]
    [InlineData(Storm, "1058", 6)]
    [InlineData(Storm, "1059", 6)]
    [InlineData(Storm, "1061", 9)]
    [InlineData(Storm, "1062", 9)]
    [InlineData(Storm, "1064", 9)]
    [InlineData(Storm, "1066", 9)]
    public void APieceIsHarmlessUntilItsArmTime_AndThenHitsWithItsOwnDrainAndDamage(string launcher, string piece, int armTicks)
    {
        // A ship the size of the whole path, so that the first armed tick strikes it.
        var weapon = Piece(launcher, piece);
        var world = World(weapon, null, 0, Target(ShipX + 100, ShipY, 90) with { Shield = 460 });
        Fire(world);
        while (world.Projectiles.Count > 0 && world.Projectiles[0].AgeTicks < armTicks) world.Tick(default);
        Assert.Equal((460f, 500f), (world.Targets[0].Shield, world.Targets[0].Hull));
        world.Tick(default);
        Assert.Empty(world.Projectiles);
        Assert.Equal((460 - weapon.ShieldDrain!.Value, 500f), (world.Targets[0].Shield, world.Targets[0].Hull));
        // The next one finds less shield than it drains, so it empties it and does its 10 hull damage.
        TestWorld.Tick(world, 90 - armTicks - 1);
        Fire(world);
        TestWorld.Tick(world, armTicks);
        Assert.Equal((0f, 490f), (world.Targets[0].Shield, world.Targets[0].Hull));
    }

    [Theory]
    [InlineData(Mirv, "1045", 1200, false)]
    [InlineData(Mirv, "1048", 1200, false)]
    [InlineData(Mirv, "1046", 1200, false)]
    [InlineData(Mirv, "1049", 1200, false)]
    [InlineData(Storm, "1059", 1200, false)]
    [InlineData(Storm, "1058", 1200, false)]
    [InlineData(Storm, "1061", 330, true)]
    [InlineData(Storm, "1062", 330, true)]
    [InlineData(Storm, "1064", 330, true)]
    [InlineData(Storm, "1066", 330, true)]
    public void AMissileVanishesAfter20Seconds_AndACloudExplodesAfterFiveAndAHalf(string launcher, string piece, int ticks, bool explodes)
    {
        var weapon = Piece(launcher, piece);
        var dry = World(weapon);
        Fire(dry);
        TestWorld.Tick(dry, ticks - 2);
        var shot = Assert.Single(dry.Projectiles);
        var end = shot.Position + shot.Velocity / 60;
        // A ship just ahead of where it ends: its edge is 28 px away, half the blast radius of 56, so half-way from 10 to 3 and from the drain to 0.
        var ahead = end + Vector2.Normalize(shot.Velocity) * 48;
        var world = World(weapon, null, 0, Target(ahead.X, ahead.Y) with { Shield = 0 });
        var shielded = World(weapon, null, 0, Target(ahead.X, ahead.Y));
        foreach (var w in new[] { world, shielded })
        {
            Fire(w);
            TestWorld.Tick(w, ticks - 2);
            Assert.Single(w.Projectiles);
            Assert.Equal(500, w.Targets[0].Hull);
            w.Tick(default);
            Assert.Empty(w.Projectiles);
        }
        Assert.Equal(explodes ? 493.5f : 500, world.Targets[0].Hull, 0.02f);
        Assert.Equal(explodes ? 5000 - weapon.ShieldDrain!.Value / 2 : 5000, shielded.Targets[0].Shield, 0.5f);
    }

    [Theory]
    [InlineData(Mirv)]
    [InlineData(Storm)]
    public void AWallMakesTheCarrierBurstEarly_AndThePiecesGoOffThere(string id)
    {
        const int wall = 20; // x 320, inside the carrier's 178.75 px
        var world = World(Weapon(id), Map(wall, SectorMap.BlockedBit), 0, Target(320 - 20 - 30, ShipY + 40));
        Fire(world);
        var ticks = 1;
        for (; world.Projectiles[0].WeaponId == id; ticks++) world.Tick(default);
        Assert.True(ticks < CarrierTicks);
        Assert.Equal(6, world.Projectiles.Count);
        Assert.All(world.Projectiles, p => Assert.InRange(p.Position.X, 319.9f, 319.99f));
        Assert.Equal(5000, world.Targets[0].Shield); // the carrier has no blast of its own
        world.Tick(default);
        Assert.Empty(world.Projectiles);
        Assert.True(world.Targets[0].Shield < 5000);
        Assert.Equal(WorldSimulation.PlayerShipId, world.Targets[0].LastDamagedByShipId);
    }

    [Fact]
    public void FiredAtAWallInFrontOfTheShip_ThePiecesHurtTheirOwnPilot()
    {
        var world = World(Weapon(Mirv), Map(16, SectorMap.BlockedBit)); // x 256
        FireAndSplit(world);
        Assert.Empty(world.Projectiles);
        Assert.True(world.Player.Energy < 5000 - 150 - 6 * 50, $"energy {world.Player.Energy}"); // damageMode 0: six blasts of up to 350
    }

    [Theory]
    [InlineData(Mirv)]
    [InlineData(Storm)]
    public void ASplitInsideASafeZoneHurtsNoOneThere(string id)
    {
        // Terrain 9 keeps shots alive. The carrier splits at x 400, 48 px short of a ship.
        const int zone = 20;
        TargetDefinition[] ships = [Target(448, ShipY), Target(700, ShipY, 100) with { Id = "u" }, Target(400, ShipY) with { Id = "v" }];
        var world = World(Weapon(id), Map(zone, 9), 0, ships);
        FireAndSplit(world);
        Assert.Equal(6, world.Projectiles.Count);
        Assert.All(world.Projectiles, p => Assert.True(p.Position.X > zone * SectorMap.TileSize));
        for (var i = 0; i < 1300; i++) world.Tick(default);
        Assert.Empty(world.Projectiles);
        Assert.All(world.Targets, t => Assert.Equal((5000f, 500f, null), (t.Shield, t.Hull, t.LastDamagedByShipId)));
        // The same ships in open space are hit.
        var open = World(Weapon(id), null, 0, ships);
        FireAndSplit(open);
        for (var i = 0; i < 60; i++) open.Tick(default);
        Assert.Contains(open.Targets, t => t.Shield < 5000);
    }

    [Theory]
    [InlineData(Mirv)]
    [InlineData(Storm)]
    public void AZoneThatDeletesShotsDeletesTheCarrierWithItsPieces(string id)
    {
        var world = World(Weapon(id), Map(20, 10), 0, Target(270, ShipY + 40), Target(400, ShipY) with { Id = "inside" });
        Fire(world);
        for (var i = 1; i < 200; i++)
        {
            world.Tick(default);
            Assert.All(world.Projectiles, p => Assert.Equal(id, p.WeaponId));
        }
        Assert.Empty(world.Projectiles);
        Assert.All(world.Targets, t => Assert.Equal((5000f, 500f), (t.Shield, t.Hull)));
    }

    [Theory]
    [InlineData(Mirv)]
    [InlineData(Storm)]
    public void APieceNeverSplitsAgain(string id)
    {
        var world = World(Weapon(id));
        FireAndSplit(world);
        var pieces = world.Projectiles.Select(p => p.Id).ToHashSet();
        Assert.Equal(6, pieces.Count);
        for (var tick = 0; tick < 1201; tick++)
        {
            Assert.All(world.Projectiles, p => Assert.Contains(p.Id, pieces));
            world.Tick(default);
        }
        Assert.Empty(world.Projectiles);
        Assert.Equal(1, world.ShotsFired);
    }

    [Theory]
    [InlineData(Mirv)]
    [InlineData(Storm)]
    public void ARockMakesTheCarrierBurstOnItsNearSide(string id)
    {
        var sector = new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = ShipX, Y = ShipY, Heading = 0 },
            Asteroids = [new AsteroidDefinition { Id = "rock", X = 340, Y = ShipY, Radius = 20 }],
        };
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 5000 } };
        var weapon = Weapon(id);
        var world = new WorldSimulation(TestWorld.Catalog(ship, weapon, sector), Station.CreateCargoCatalog(100_000), new Dictionary<string, int> { [weapon.Ammo!.ItemId] = 1 });
        Fire(world);
        var ticks = 1;
        for (; world.Projectiles[0].WeaponId == id; ticks++) world.Tick(default);
        Assert.True(ticks < CarrierTicks);
        Assert.Equal(weapon.Fragments!.Select(f => f.Projectile.Id), world.Projectiles.Select(p => p.WeaponId));
        Assert.All(world.Projectiles, p => Assert.InRange(p.Position.X, 340 - 20 - weapon.ProjectileRadius - 0.1f, 340 - 20 - weapon.ProjectileRadius));
    }

    [Theory]
    [InlineData(Mirv)]
    [InlineData(Storm)]
    public void ACarrierThatStrikesAShipReleasesItsPiecesThere(string id)
    {
        // NEW fixture: the shipped carriers arm only as they split, so this one is armed from the start.
        var weapon = Weapon(id) with { ArmSeconds = null };
        var world = World(weapon, null, 0, Target(ShipX + 100, ShipY));
        Fire(world);
        while (world.Projectiles[0].WeaponId == id) world.Tick(default);
        Assert.Equal(weapon.Fragments!.Select(f => f.Projectile.Id), world.Projectiles.Select(p => p.WeaponId));
        Assert.All(world.Projectiles, p => Assert.Equal((WorldSimulation.PlayerShipId, 0), (p.OwnerShipId, p.AgeTicks)));
        Assert.InRange(world.Projectiles[0].Position.X, ShipX + 100 - 20 - weapon.ProjectileRadius - 0.1f, ShipX + 100 - 20 - weapon.ProjectileRadius + 0.01f);
        Assert.Equal((5000f, 500f), (world.Targets[0].Shield, world.Targets[0].Hull)); // the carrier itself does no damage
    }

    [Theory]
    [InlineData(Mirv)]
    [InlineData(Storm)]
    public void TwoRunsHashTheSameOnEveryTick_AndTheSplitShowsInTheHash(string id)
    {
        var weapon = Weapon(id) with { Damage = 1 }; // the carrier does no damage itself, and a weapon that does nothing is refused
        TargetDefinition ship = Target(900, ShipY + 60, 60);
        var (one, two) = (World(weapon, null, 100, ship), World(weapon, null, 100, ship));
        var whole = World(weapon with { Fragments = null }, null, 100, ship);
        for (var tick = 0; tick < 400; tick++)
        {
            foreach (var w in new[] { one, two, whole }) w.Tick(new ShipInput(0, 0, tick % 240 == 0));
            Assert.Equal(WorldStateHasher.Hash(one), WorldStateHasher.Hash(two));
            Assert.Equal(tick >= CarrierTicks - 1, WorldStateHasher.Hash(one) != WorldStateHasher.Hash(whole));
        }
    }

    [RequiresOriginalAssetsFact]
    public void TheManufactoryRowAsksForAllTheOreForAStormMissile()
    {
        var record = ManufactoryRow();
        Assert.Equal(new[] { "2013", "1", "0", "150", "2004", "-1" }, Product("Produce Biostorm Missiles 1:1 RT"));
        Assert.Equal(new[] { "2002", "1", "0", "150", "2004", "1" }, Product("Produce MIRV Missile 1:1 RT"));

        string[] Product(string title)
        {
            var at = Array.IndexOf(record, title);
            return record[(at + 1)..(at + 7)].Select(f => f.Trim()).ToArray();
        }
    }

    private static string[] ManufactoryRow() =>
        File.ReadLines(Path.Combine(OriginalAssets.Root!, "VEH", "Rogue.veh"), System.Text.Encoding.Latin1)
            .Select(line => line.Split(',').Select(f => f.Trim().Trim('"')).ToArray()).Single(f => f.Length > 2 && f[2] == "425");

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 22, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }

    [Theory]
    [InlineData(MirvMissiles)]
    [InlineData(StormMissiles)]
    public async Task AManufactoryMakesOneMissileFromOneOre_UpToFour(string ammo)
    {
        var time = new ManualClock();
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("maker", 10_000, "2002"))).Status);
        var session = new StationProfileSession(repo, Station, "2002", 4_000_000, time: time);
        Assert.True((await session.OpenOrCreateAsync("maker")).Succeeded);
        var world = new WorldSimulation(TestWorld.Catalog(sector: new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = 9000, Y = 9000, Heading = 0 } }),
            Station.CreateCargoCatalog(4_000_000), new Dictionary<string, int> { [MissileKit] = 1, ["2023"] = 1 }, structures: Station.PlayerStructures) { PlayerTeam = 0, PilotId = "maker" };
        TestWorld.Tick(world, 30);
        Assert.True(world.BuildStructure(MissileKit).Succeeded);
        session.BuiltSites = Station.BuiltSites(world.BuiltStructures);
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("grant", new CargoPickup(0, "p:ore", RefinedTellerium, 10, 1))).Status);
        var product = Station.Structures.Single(s => s.Id == MissileKit).Products.Single(p => p.OutputItemId == ammo);
        for (var made = 1; made <= 4; made++)
        {
            Assert.Equal(RejectionReason.None, session.OrderProduct(product.Id, 9000, 9000));
            time.Advance(TimeSpan.FromSeconds(1.5));
            Assert.Equal(TransactionStatus.Applied, (await session.DeliverProducedAsync())!.Value.Result.Status);
            Assert.Equal((made, 10 - made), (session.Profile!.Inventory[ammo], session.Profile.Inventory[RefinedTellerium]));
        }
        if (session.OrderProduct(product.Id, 9000, 9000) == RejectionReason.None)
        {
            time.Advance(TimeSpan.FromSeconds(1.5));
            Assert.NotEqual(TransactionStatus.Applied, (await session.DeliverProducedAsync())!.Value.Result.Status);
        }
        Assert.Equal((4, 6), (session.Profile!.Inventory[ammo], session.Profile.Inventory[RefinedTellerium]));
    }

    [Fact]
    public void ThePiecesShareOneHullDamage_SoTheStoreCanShowIt()
    {
        // The store page shows a carrier as "6 x" its pieces' hull damage and the range of their drains.
        foreach (var (id, least, most) in new[] { (Mirv, 350f, 350f), (Storm, 350f, 450f) })
        {
            var pieces = Weapon(id).Fragments!;
            Assert.All(pieces, p => Assert.Equal((10f, DamageType.Explosive, 56f), (p.Projectile.Damage, p.Projectile.DamageType!.Value, p.Projectile.Blast!.Reach)));
            Assert.Equal((least, most), (pieces.Min(p => p.Projectile.ShieldDrain!.Value), pieces.Max(p => p.Projectile.ShieldDrain!.Value)));
        }
    }
}
