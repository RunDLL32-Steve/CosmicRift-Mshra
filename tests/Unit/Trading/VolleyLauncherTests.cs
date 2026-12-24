using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// The two launchers that fire several missiles for one round: the Cluster Rocket Launcher and the Bio Missile Launcher, over the shipped
/// derived data and the original rows. Wallets, positions, targets and walls are NEW fixtures.
/// </summary>
public sealed class VolleyLauncherTests
{
    private const string Cluster = "3003", Bio = "3010", ClusterRockets = "2001", BioMissiles = "2012", RefinedTellerium = "2004", MissileKit = "83";
    private const string Asp = "2002", Skithist = "2001";
    /// <summary>The nose of the default ship: its radius 14, the shot's radius 3 and one pixel.</summary>
    private const float Nose = 18;
    private const float Tick = 1f / 60;

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));

    private static readonly ShipInput Launch = new(0, 0, false, Missile: true);

    /// <summary>A ship at the origin with the launcher in its missile slot and <paramref name="rounds"/> rounds, moving at <paramref name="velocity"/>.</summary>
    private static WorldSimulation World(string launcher, int rounds = 1, Vector2 velocity = default, float heading = 0, SectorMap? map = null,
        Vector2 at = default, params TargetDefinition[] targets)
    {
        var weapon = Weapon(launcher);
        var ship = new ShipDefinition { Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0 } };
        var spawn = new SpawnDefinition { X = at.X, Y = at.Y, Heading = heading, VelocityX = velocity.X, VelocityY = velocity.Y };
        var world = new WorldSimulation(TestWorld.Catalog(ship, sector: new SectorDefinition { PlayerSpawn = spawn, Targets = targets }),
            Station.CreateCargoCatalog(100_000), new Dictionary<string, int> { [weapon.Ammo!.ItemId] = rounds }, map: map);
        world.ApplyPlayerMissile(weapon);
        return world;
    }

    private static TargetDefinition Target(float x, float y, float radius = 20, float shield = 0) =>
        new() { Id = $"t{x}_{y}", X = x, Y = y, Radius = radius, Hull = 500, Shield = shield };

    private static float Degrees(Vector2 v) => MathF.Atan2(v.Y, v.X) * 180 / MathF.PI;

    [Fact]
    public void AShotFliesThroughAnEnemyStructureUntilItIsArmed()
    {
        float Hull(float armSeconds)
        {
            var kind = new DefenseSatelliteDefinition("410", "GunSat", 50, 36, 1, 1, 15, 5, 90, 0, 0, 5, true, null);
            var spawn = new DefenseSatelliteSpawnDefinition("93", "Sat", 1, 400, 200, 0, 0, 600_000, 600_000, MaxInArea: 1);
            var shot = new WeaponDefinition { Id = "shot", MuzzleVelocity = 300, LifetimeSeconds = 5, Damage = 10, ArmSeconds = armSeconds };
            var world = new WorldSimulation(TestWorld.Catalog(new ShipDefinition(), shot, new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = 200, Y = 200, Heading = 0 } }),
                satellites: new DefenseSatelliteCatalog(kind, [spawn], 7)) { PlayerTeam = 0 };
            world.Tick(new ShipInput(0, 0, true));
            TestWorld.Tick(world, 200, default);
            return Assert.Single(world.DefenseSatellites).Hull;
        }
        Assert.Equal((40f, 50f), (Hull(0), Hull(4)));
    }

    // ---- The original rows -------------------------------------------------------------------------------------------------------

    [RequiresOriginalAssetsTheory]
    [InlineData(Cluster, new[] { 1016, 20, 0, 0, 0, 0, 1021, 10, 0, 0, 0, 0, 1022, -20, 0, 0, 0, 0, 1023, -10, 0, 0, 0, 0 })]
    [InlineData(Bio, new[] { 1058, -20, 0, 0, 0, 0, 1059, 20, 0, 0, 0, 0 })]
    public void EveryLauncherAndChildValueIsTheItemRows(string id, int[] children)
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var row = items.ById(int.Parse(id)).Record;
        var w = Weapon(id);
        var sold = Station.Weapons.Single(s => s.Id == id);
        Assert.Equal(8, row.Int(0).Value);
        Assert.Equal((long)row.Int(8).Value, sold.Price);
        Assert.Equal((long)row.Int(15).Value, sold.Sell);
        Assert.Equal((9, 9), (row.Int(20).Value, sold.HeldCategory));
        Assert.Equal(row.Int(31).Value.ToString(), w.Ammo!.ItemId);
        Assert.Equal(row.Int(32).Value, w.Ammo.PerShot);
        Assert.Equal(0, row.Int(33).Value); // no clip
        Assert.Null(w.Clip);
        Assert.Equal(row.Int(36).Value / 1000f, w.EnergyCost);
        Assert.Equal(row.Int(54).Value / 100f, w.CooldownSeconds);
        Assert.Equal(children, Enumerable.Range(97, children.Length).Select(f => row.Int(f).Value));
        Assert.Equal(97 + children.Length, row.FieldCount);
        Assert.Equal(children.Chunk(6).Select(c => (c[0].ToString(), (float)c[1], (float)c[2], (float)c[4], 1)),
            w.Shots!.Select(s => (s.Projectile.Id, s.Right, s.Forward, s.AngleDegrees, s.Count)));
        foreach (var shot in w.Shots!.Select(s => s.Projectile))
        {
            var child = items.ById(int.Parse(shot.Id)).Record;
            int F(int field) => child.Int(field).Value;
            Assert.Equal((F(101) / 10f, F(110) / 100f, F(115) / 100f), (shot.MuzzleVelocity, shot.LifetimeSeconds, shot.ArmSeconds!.Value));
            Assert.Equal(MathF.Abs(F(94)) / 1000f, shot.InheritedVelocityShare!.Value, 0.00001f);
            Assert.Equal((F(97), F(98)), ((int)(shot.Spread?.FromDegrees ?? 0), (int)(shot.Spread?.ToDegrees ?? 0)));
            Assert.Equal((F(156) / 1000f, F(155), F(157) / 1000f), (shot.Damage, (int)shot.Blast!.HullRadius, shot.Blast.HullOuter));
            Assert.Equal((F(172) / 1000f, F(171), F(173) / 1000f), (shot.ShieldDrain!.Value, (int)shot.Blast.DrainRadius, shot.Blast.DrainOuter));
            Assert.Equal((0, 0), (F(152), F(160))); // explosive only
            Assert.Equal(DamageType.Explosive, shot.DamageType);
            Assert.Equal((0, true), (F(116), shot.Blast.HurtsOwner));
            Assert.Equal((0, 0, 0, 0, 0, 0), (F(104), F(134), F(135), F(136), F(137), F(138)));
            Assert.Equal(0, F(142)); // bursts into nothing
            Assert.True(shot.Bounces is null && shot.PassesThrough is null && shot.ExplodesAtEnd is null && shot.Disables is null && shot.Fragments is null);
            if (F(113) == 0 && F(114) == 0) { Assert.Null(shot.Curve); continue; }
            Assert.Equal((F(111) / 100f, F(112) / 100f), (shot.Curve!.StartSeconds, shot.Curve.EndSeconds));
            Assert.Equal(F(113) * 0.15f, shot.Curve.DegreesPerSecond, 0.001f);
            Assert.Equal(F(114) * 15f, shot.Curve.DegreesPerSecondSquared, 0.001f);
        }
    }

    [Theory]
    [InlineData(Cluster, 4000, 1500, ClusterRockets, 4)]
    [InlineData(Bio, 2500, 1500, BioMissiles, 2)]
    public void TheLaunchersKeepTheirOriginalNumbers(string id, long price, long resale, string ammo, int shots)
    {
        var sold = Station.Weapons.Single(w => w.Id == id);
        Assert.Equal((WeaponFitting.MissileSlot, price, (long?)resale, ammo), (sold.HeldCategory, sold.Price, sold.Sell, sold.AmmoItemId));
        var w = Weapon(id);
        Assert.Equal((0f, 1.5f, shots, new WeaponAmmo(ammo, 1)), (w.EnergyCost, w.CooldownSeconds, w.Shots!.Count, w.Ammo));
    }

    [Theory]
    [InlineData("1016", 20, 320, -3)]
    [InlineData("1021", 10, 335, -2)]
    [InlineData("1022", -20, 320, 3)]
    [InlineData("1023", -10, 335, 2)]
    public void AClusterRocketKeepsItsOriginalNumbers(string id, float right, float speed, float scatter)
    {
        var shot = Weapon(Cluster).Shots!.Single(s => s.Projectile.Id == id);
        var p = shot.Projectile;
        Assert.Equal((right, 0f, 0f), (shot.Right, shot.Forward, shot.AngleDegrees));
        Assert.Equal((speed, 20f, 0.2f, 4f, (float?)300, DamageType.Explosive), (p.MuzzleVelocity, p.LifetimeSeconds, p.ArmSeconds, p.Damage, p.ShieldDrain, p.DamageType));
        Assert.Equal(new WeaponSpread(0, scatter), p.Spread);
        Assert.Equal(new WeaponBlast { HullRadius = 56, HullOuter = 3, DrainRadius = 56, DrainOuter = 0, HurtsOwner = true }, p.Blast);
        Assert.Equal(0.55f, p.InheritedVelocityShare!.Value, 0.00001f);
    }

    [Theory]
    [InlineData("1058", -20, -52.5f, 1125)]
    [InlineData("1059", 20, 52.5f, -1125)]
    public void ABioMissileKeepsItsOriginalNumbers(string id, float right, float turn, float acceleration)
    {
        var shot = Weapon(Bio).Shots!.Single(s => s.Projectile.Id == id);
        var p = shot.Projectile;
        Assert.Equal((right, 0f, 0f), (shot.Right, shot.Forward, shot.AngleDegrees));
        Assert.Equal((250f, 20f, 0.1f, 10f, (float?)450, DamageType.Explosive), (p.MuzzleVelocity, p.LifetimeSeconds, p.ArmSeconds, p.Damage, p.ShieldDrain, p.DamageType));
        Assert.Null(p.Spread);
        Assert.Equal(new WeaponBlast { HullRadius = 56, HullOuter = 3, DrainRadius = 56, DrainOuter = 0, HurtsOwner = true }, p.Blast);
        Assert.Equal(1.2f, p.InheritedVelocityShare!.Value, 0.00001f);
        Assert.Equal((0.5f, 1.35f), (p.Curve!.StartSeconds, p.Curve.EndSeconds));
        Assert.Equal(turn, p.Curve.DegreesPerSecond, 0.001f);
        Assert.Equal(acceleration, p.Curve.DegreesPerSecondSquared, 0.001f);
    }

    [Fact]
    public void EveryHullTakesTheClusterLauncher_AndOnlyTheSkithzarTheBioLauncher()
    {
        var cluster = Station.Weapons.Single(w => w.Id == Cluster).Hulls;
        string[] all = ["2000", "2001", "2002", "2003", "2004", "2005", "2006", "2008", "2009", "2010", "2011", "2012", "starter_interceptor"];
        Assert.Equal(all.Order(StringComparer.Ordinal), cluster.Order(StringComparer.Ordinal)); // f[5] is empty
        // f[5]=1|3|4|11: the four Skithzar hulls.
        Assert.Equal(new[] { "2001", "2003", "2004", "2010" }, Station.Weapons.Single(w => w.Id == Bio).Hulls.Order(StringComparer.Ordinal));
    }

    [RequiresOriginalAssetsFact]
    public void TheHullListsFollowTheRowsSkillLogic()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!);
        Assert.Equal("", items.ById(3003).Record.Value(5));
        Assert.Equal("1|3|4|11", items.ById(3010).Record.Value(5));
        Assert.Equal(new[] { 1, 3, 4, 11 }.Select(s => hulls.BySkillId(s).VehicleId.ToString()).Order(StringComparer.Ordinal),
            Station.Weapons.Single(w => w.Id == Bio).Hulls.Order(StringComparer.Ordinal));
    }

    // ---- Ammunition and the manufactory ------------------------------------------------------------------------------------------

    [RequiresOriginalAssetsTheory]
    [InlineData(ClusterRockets)]
    [InlineData(BioMissiles)]
    public void TheAmmunitionValuesAreTheItemRows(string id)
    {
        var row = OriginalItemCatalog.Load(OriginalAssets.Root!).ById(int.Parse(id)).Record;
        var ammo = Station.Ammunition.Single(a => a.Id == id);
        Assert.Equal((row.Int(8).Value, row.Int(15).Value, row.Int(7).Value, -row.Int(13).Value), ((int)ammo.Buy, (int)ammo.Sell, (int)ammo.UnitWeight, ammo.MaxCarried));
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(BioMissiles, 253)]
    [InlineData(ClusterRockets, 281)]
    public void TheManufactoryProductIsTheVehicleRows(string output, int field)
    {
        var row = OriginalManufactories.Load(OriginalAssets.Root!, OriginalItemCatalog.Load(OriginalAssets.Root!)).Single(m => m.Vehicle.Value(2) == "425").Vehicle;
        var made = Station.Structures.Single(s => s.Id == MissileKit).Products.Single(p => p.OutputItemId == output);
        // Name, product, how many, credits, time in 10 ms, input item and how many of it.
        Assert.Equal((row.Value(field), row.Value(field + 1), row.Int(field + 2).Value, row.Int(field + 3).Value, row.Int(field + 4).Value, row.Value(field + 5), row.Int(field + 6).Value),
            (made.Name, made.OutputItemId, made.OutputQuantity, (int)made.Cost, made.Time, made.InputItemId, made.InputQuantity));
    }

    [Theory]
    [InlineData(ClusterRockets, "Cluster Rockets", 60, 40, 15, 1)]
    [InlineData(BioMissiles, "Bio Missiles", 85, 65, 10, 2)]
    public void TheAmmunitionAndItsProductKeepTheirOriginalNumbers(string id, string name, long buy, long sell, int carried, int made)
    {
        var ammo = Station.Ammunition.Single(a => a.Id == id);
        Assert.Equal((name, buy, sell, 0L, carried), (ammo.Name, ammo.Buy, ammo.Sell, ammo.UnitWeight, ammo.MaxCarried));
        var product = Station.Structures.Single(s => s.Id == MissileKit).Products.Single(p => p.OutputItemId == id);
        Assert.Equal((RefinedTellerium, 1, 0L, made, 1.5), (product.InputItemId, product.InputQuantity, product.Cost, product.OutputQuantity, product.Duration.TotalSeconds));
    }

    [Theory]
    [InlineData(Asp, Cluster, 4000, ClusterRockets, 60, 15)]
    [InlineData(Skithist, Bio, 2500, BioMissiles, 85, 10)]
    public async Task APilotBuysTheLauncherAndAFullLoad_ButNoRoundMore(string hull, string launcher, long price, string ammo, long each, int carried)
    {
        var session = await OpenAsync(hull);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(launcher, Station.X, Station.Y)).Status);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(ammo, carried, Station.X, Station.Y)).Status);
        Assert.Equal(launcher, session.FittedWeapon(WeaponFitting.MissileSlot)!.Id);
        var wallet = 20_000 - price - carried * each;
        Assert.Equal((wallet, carried), (session.Profile!.Wallet, session.Profile.Inventory[ammo]));
        Assert.Equal(RejectionReason.CargoCapacityExceeded, (await session.BuyMunitionAsync(ammo, 1, Station.X, Station.Y)).Reason);
        Assert.Equal((wallet, carried), (session.Profile.Wallet, session.Profile.Inventory[ammo]));
    }

    [Fact]
    public async Task ATerranHullIsRefusedTheBioLauncher()
    {
        var session = await OpenAsync(Asp);
        Assert.Equal(RejectionReason.WeaponNotForHull, (await session.BuyUpgradeAsync(Bio, Station.X, Station.Y)).Reason);
        Assert.Equal(20_000, session.Profile!.Wallet);
    }

    [Theory]
    [InlineData(BioMissiles, 2, 10)]
    [InlineData(ClusterRockets, 1, 15)]
    public async Task AManufactoryMakesRoundsUpToTheCarryLimit(string ammo, int perOrder, int carried)
    {
        var time = new ManualClock();
        var session = await OpenAsync(Asp, time);
        var kit = Station.Structures.Single(s => s.Id == MissileKit);
        session.BuiltSites = [new ServiceSite(kit.SiteId, kit.Structure.Kind.Name, kit.Service!, 9000, 9000, kit.DockRadius)];
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("grant", new CargoPickup(0, "p", RefinedTellerium, 1, 1))).Status);
        var product = kit.Products.Single(p => p.OutputItemId == ammo).Id;
        Assert.Equal(RejectionReason.None, session.OrderProduct(product, 9000, 9000));
        time.Advance(TimeSpan.FromSeconds(1.49));
        Assert.Null(await session.DeliverProducedAsync());
        time.Advance(TimeSpan.FromSeconds(0.01));
        Assert.Equal(TransactionStatus.Applied, (await session.DeliverProducedAsync())!.Value.Result.Status);
        Assert.Equal((perOrder, 0), (session.Profile!.Inventory[ammo], session.Profile.Inventory.GetValueOrDefault(RefinedTellerium)));
        // One round short of an order's room: nothing is made and nothing is taken.
        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(ammo, carried - perOrder - (perOrder - 1), Station.X, Station.Y)).Status);
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("grant", new CargoPickup(1, "q", RefinedTellerium, 1, 1))).Status);
        if (session.OrderProduct(product, 9000, 9000) == RejectionReason.None)
        {
            time.Advance(TimeSpan.FromSeconds(1.5));
            Assert.NotEqual(TransactionStatus.Applied, (await session.DeliverProducedAsync())!.Value.Result.Status);
        }
        Assert.Equal((carried - (perOrder - 1), 1), (session.Profile.Inventory[ammo], session.Profile.Inventory[RefinedTellerium]));
    }

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 24, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }

    private static async Task<StationProfileSession> OpenAsync(string hull, TimeProvider? time = null)
    {
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("volley", 20_000, hull))).Status);
        var session = new StationProfileSession(repo, Station, hull, 100_000, time: time);
        Assert.True((await session.OpenOrCreateAsync("volley")).Succeeded);
        return session;
    }

    // ---- In flight ---------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(Cluster, ClusterRockets, 4)]
    [InlineData(Bio, BioMissiles, 2)]
    public void AVolleyUsesOneRoundAndNoEnergy_EveryOneAndAHalfSeconds(string id, string ammo, int shots)
    {
        var world = World(id, rounds: 2);
        var energy = world.Player.Energy;
        world.Tick(Launch);
        Assert.Equal((1L, shots, 1), (world.ShotsFired, world.Projectiles.Count, world.Cargo.Quantity(ammo)));
        Assert.Equal(energy, world.Player.Energy);
        TestWorld.Tick(world, 89, Launch);
        Assert.Equal(1, world.ShotsFired);
        world.Tick(Launch);
        Assert.Equal((2L, 2 * shots, 0), (world.ShotsFired, world.Projectiles.Count, world.Cargo.Quantity(ammo)));
        TestWorld.Tick(world, 200, Launch);
        Assert.Equal(2, world.ShotsFired); // no round, no volley
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-MathF.PI / 2)]
    [InlineData(2.4f)]
    public void EachShotStartsAtItsOwnPlaceBesideTheNose(float heading)
    {
        foreach (var id in new[] { Cluster, Bio })
        {
            var world = World(id, heading: heading);
            world.Tick(Launch);
            var ahead = new Vector2(MathF.Cos(heading), MathF.Sin(heading));
            var right = new Vector2(-ahead.Y, ahead.X); // y points down the screen
            var shots = Weapon(id).Shots!;
            Assert.Equal(shots.Select(s => s.Projectile.Id), world.Projectiles.Select(p => p.WeaponId));
            for (var i = 0; i < shots.Count; i++)
            {
                var shot = world.Projectiles[i];
                TestWorld.Near(ahead * Nose + right * shots[i].Right, shot.Position - shot.Velocity * Tick, 0.001f); // it flew one tick already
                Assert.Equal(shots[i].Projectile.MuzzleVelocity, shot.Velocity.Length(), 0.001f);
            }
        }
    }

    [Fact]
    public void ClusterRocketsScatterEvenlyBetweenTheirTwoAngles_AlsoWhenTheLowOneIsTheGreater()
    {
        var turned = new Dictionary<string, List<float>> { ["1016"] = [], ["1021"] = [], ["1022"] = [], ["1023"] = [] };
        for (var load = 0; load < 2; load++)
        {
            var world = World(Cluster, rounds: 15);
            for (var i = 0; i < 15 * 90; i++)
            {
                world.Tick(Launch);
                foreach (var shot in world.Projectiles.Where(p => p.AgeTicks == 1)) turned[shot.WeaponId].Add(Degrees(shot.Velocity));
            }
        }
        void InRange(string id, float low, float high)
        {
            Assert.Equal(30, turned[id].Count);
            var angles = turned[id].Take(15).ToList();
            Assert.All(angles, a => Assert.InRange(a, low - 0.001f, high + 0.001f));
            Assert.True(angles.Max() - angles.Min() > (high - low) / 2, id);
            Assert.InRange(angles.Average(), low + (high - low) * 0.25f, high - (high - low) * 0.25f);
            Assert.Equal(15, angles.Distinct().Count());
            Assert.Equal(angles, turned[id].Skip(15).Take(15)); // a recording replays the same scatter
        }
        InRange("1016", -3, 0); // f[97]=0, f[98]=-3
        InRange("1021", -2, 0);
        InRange("1022", 0, 3);
        InRange("1023", 0, 2);
    }

    [Theory]
    [InlineData(Cluster, 0.55f)]
    [InlineData(Bio, 1.2f)]
    public void AShotFiredByTheLauncherTakesItsOwnShareOfTheShipsVelocity(string id, float share)
    {
        var velocity = new Vector2(40, 150); // across the heading
        var world = World(id, velocity: velocity);
        world.Tick(Launch);
        TestWorld.Near(velocity, world.Player.Velocity);
        var still = World(id);
        still.Tick(Launch);
        for (var i = 0; i < world.Projectiles.Count; i++)
            TestWorld.Near(velocity * share, world.Projectiles[i].Velocity - still.Projectiles[i].Velocity);
    }

    [Theory]
    [InlineData(Cluster)]
    [InlineData(Bio)]
    public void AShotVanishesAfterTwentySeconds_WithoutABlast(string id)
    {
        var world = World(id);
        world.Tick(Launch);
        TestWorld.Tick(world, 1198);
        Assert.Equal(Weapon(id).Shots!.Count, world.Projectiles.Count);
        var end = world.Projectiles[0].Position + world.Projectiles[0].Velocity * Tick;
        world.Tick(default);
        Assert.Empty(world.Projectiles);
        // A ship beside the place where it ends is not hurt.
        var beside = World(id, targets: Target(end.X, end.Y + 60));
        beside.Tick(Launch);
        TestWorld.Tick(beside, 1199);
        Assert.Equal((500f, 0), (beside.Targets[0].Hull, beside.Projectiles.Count));
    }

    [Theory]
    [InlineData(Cluster, 12)]
    [InlineData(Bio, 6)]
    public void AShotFliesThroughAShipUntilItIsArmed(string id, int armTicks)
    {
        var world = World(id);
        world.Tick(Launch);
        TestWorld.Tick(world, armTicks - 2);
        Assert.All(world.Projectiles, p => Assert.False(p.IsArmed));
        world.Tick(default);
        Assert.All(world.Projectiles, p => Assert.True(p.IsArmed));
        // A ship right in front of the nose is behind the shots by then; one where they arm is not.
        var step = Weapon(id).MuzzleVelocity * Tick * armTicks; // where the slowest one arms: 82 and 43 pixels ahead
        var close = World(id, targets: Target(Nose + 5, 0, radius: 12));
        close.Tick(Launch);
        TestWorld.Tick(close, armTicks + 1);
        Assert.Equal((500f, Weapon(id).Shots!.Count), (close.Targets[0].Hull, close.Projectiles.Count));
        var far = World(id, targets: Target(Nose + step + 30, 0, radius: 25));
        far.Tick(Launch);
        TestWorld.Tick(far, 30);
        Assert.Empty(far.Projectiles);
        Assert.True(far.Targets[0].Hull < 500);
    }

    [Theory]
    [InlineData(Cluster)]
    [InlineData(Bio)]
    public void AWallStopsAShotThatIsNotArmedYet(string id)
    {
        var tiles = new byte[100 * 100];
        var wall = (int)(1000 + Nose) / SectorMap.TileSize + 1;
        for (var y = 0; y < 100; y++) tiles[y * 100 + wall] = SectorMap.BlockedBit;
        var world = World(id, map: new SectorMap(100, 100, tiles, Enumerable.Repeat(720, 16).ToArray()), at: new Vector2(1000, 1000));
        world.Tick(Launch);
        TestWorld.Tick(world, 4);
        Assert.Empty(world.Projectiles);
        Assert.True(world.Player.Hull < 100); // no target filter: the blast reaches the ship that fired
    }

    [Theory]
    [InlineData(Cluster, 16)]
    [InlineData(Bio, 20)]
    public void EveryShotOfAVolleyDoesItsOwnFullDamage(string id, float hull)
    {
        var world = World(id, targets: [Target(130, 0, radius: 30), Target(130, 120, radius: 20)]);
        world.Tick(Launch);
        TestWorld.Tick(world, 40);
        Assert.Empty(world.Projectiles);
        Assert.Equal(500 - hull, world.Targets[0].Hull, 0.001f);
        // The second ship's edge is more than 56 pixels from every hit.
        Assert.Equal(500, world.Targets[1].Hull);
    }

    [Theory]
    [InlineData(Cluster, 300)]
    [InlineData(Bio, 450)]
    public void AShieldIsDrainedBeforeTheHullIsHurt(string id, float drain)
    {
        // One hit short of an empty shield: every shot drains, none hurts the hull.
        var shots = Weapon(id).Shots!.Count;
        var world = World(id, targets: Target(130, 0, radius: 30, shield: drain * shots + 1));
        world.Tick(Launch);
        TestWorld.Tick(world, 40);
        Assert.Equal((500f, 1f), (world.Targets[0].Hull, world.Targets[0].Shield));
    }

    [Fact]
    public void ABlastFallsOffInAStraightLineToFiftySixPixels_AndHurtsItsOwnShip()
    {
        // Every shot hits a wall across its course: the explosion is on the wall's face, beside the point straight ahead.
        const float x = 1000, face = 1056; // 42 pixels from the ship's edge, so every blast reaches it
        Assert.Equal(0, face % SectorMap.TileSize);
        var tiles = new byte[100 * 100];
        for (var y = 0; y < 100; y++) tiles[y * 100 + (int)face / SectorMap.TileSize] = SectorMap.BlockedBit;
        var map = new SectorMap(100, 100, tiles, Enumerable.Repeat(720, 16).ToArray());
        foreach (var (id, inner) in new[] { (Cluster, 4f), (Bio, 10f) })
        {
            var launcher = Weapon(id);
            var world = World(id, map: map, at: new Vector2(x, x));
            world.Tick(Launch);
            var paths = world.Projectiles.Select(p => (p.Position, p.Velocity)).ToList();
            TestWorld.Tick(world, 20);
            Assert.Empty(world.Projectiles);
            var expected = paths.Sum(p =>
            {
                var at = p.Position + p.Velocity * ((face - p.Position.X) / p.Velocity.X);
                var edge = Vector2.Distance(at, new Vector2(x, x)) - 14;
                return edge > 56 ? 0 : 3 + (inner - 3) * (1 - edge / 56);
            });
            Assert.True(expected > 3 * launcher.Shots!.Count - 0.001f, $"{id}: {expected}"); // all of them reach
            Assert.Equal(100 - expected, world.Player.Hull, 0.05f);
        }
    }

    // ---- The Bio Missile's circle -------------------------------------------------------------------------------------------------

    /// <summary>
    /// The turn of 1058, worked out again from the row alone: f[111]=50 to f[112]=135 at f[113]=-350, changed by f[114]=75 every 10 ms.
    /// The unit is a thousandth of a yaw unit per 10 ms, 1.5 degrees to the yaw unit, the one the emulator uses for a hull's turn rate
    /// (RollRotate / 10000 yaw units per ms).
    /// </summary>
    private static double TurnedDegrees(double ten) // time in 10 ms
    {
        var t = Math.Clamp(ten, 50, 135) - 50;
        return (-350 * t + 75 * t * t / 2) / 1000 * 1.5;
    }

    [Fact]
    public void TheCurveIsOneFullCircle_WhicheverWayItsStepsAreCounted()
    {
        Assert.Equal(361.78, TurnedDegrees(135), 0.01);
        Assert.Equal(TurnedDegrees(135), Weapon(Bio).Shots![0].Projectile.Curve!.TurnedAt(1.35f) * 180 / Math.PI, 0.01);
        // In whole 10 ms steps the speed changes after or before each of the 85 steps: 357 or 366.6 degrees.
        Assert.Equal(357.0, Enumerable.Range(0, 85).Sum(k => -350 + 75 * k) / 1000.0 * 1.5, 0.001);
        Assert.Equal(366.56, Enumerable.Range(1, 85).Sum(k => -350 + 75 * k) / 1000.0 * 1.5, 0.01);
        // It swings 1.2 degrees out first, and back past its course 93 ms after it began.
        Assert.Equal(-1.225, Enumerable.Range(0, 851).Min(i => TurnedDegrees(50 + i / 10.0)), 0.001);
    }

    [Fact]
    public void TheLeftMissileSwingsLeftAndThenCirclesRight_AndTheRightOneMirrorsIt()
    {
        var world = World(Bio);
        world.Tick(Launch);
        var (sumLeft, last, most, least) = (0f, 0f, 0f, 0f);
        for (var tick = 1; tick <= 120; tick++)
        {
            var (left, right) = (world.Projectiles[0], world.Projectiles[1]);
            Assert.Equal((left.Position.X, -left.Position.Y), (right.Position.X, right.Position.Y));
            Assert.Equal(250, left.Velocity.Length(), 0.01f);
            var now = Degrees(left.Velocity);
            sumLeft += MathF.IEEERemainder(now - last, 360);
            last = now;
            (most, least) = (MathF.Max(most, sumLeft), MathF.Min(least, sumLeft));
            // On every tick it flies exactly as far round as the row says.
            Assert.Equal(TurnedDegrees(tick / 0.6), sumLeft, 0.02);
            if (tick <= 30) Assert.Equal(0, sumLeft); // straight for half a second
            if (tick == 33) Assert.InRange(sumLeft, -1.3f, -1f); // negative is to the left
            if (tick < 120) world.Tick(default);
        }
        Assert.InRange(least, -1.225f, -1.1f);
        Assert.Equal(361.78f, most, 0.02f);
        Assert.Equal(1.78f, Degrees(world.Projectiles[0].Velocity), 0.02f);
    }

    [Fact]
    public void ThePathAtSixtyTicksASecondStaysCloseToTheSmoothOne()
    {
        var world = World(Bio);
        world.Tick(Launch);
        // The same flight in steps of a hundredth of a millisecond.
        double x = Nose, y = -20;
        var step = 0;
        for (var tick = 1; tick <= 120; tick++)
        {
            for (; step < tick * 5000 / 3; step++)
            {
                var angle = TurnedDegrees((step + 0.5) / 1000) * Math.PI / 180;
                (x, y) = (x + 250e-5 * Math.Cos(angle), y + 250e-5 * Math.Sin(angle));
            }
            TestWorld.Near(new Vector2((float)x, (float)y), world.Projectiles[0].Position, 5);
            if (tick < 120) world.Tick(default);
        }
    }

    [Fact]
    public void FromAMovingShipTheMissilesFlyTheSameCircle_CarriedAlongWithTheirShareOfItsSpeed()
    {
        var velocity = new Vector2(120, -90);
        var moving = World(Bio, velocity: velocity);
        var still = World(Bio);
        moving.Tick(Launch);
        still.Tick(Launch);
        var start = moving.Player.Position; // where the ship was when it fired
        for (var tick = 1; tick <= 120; tick++)
        {
            for (var i = 0; i < 2; i++)
            {
                TestWorld.Near(still.Projectiles[i].Position, moving.Projectiles[i].Position - start - velocity * 1.2f * tick * Tick, 0.02f);
                // Seen from the ship, which has moved one tick less since it fired, the circle drifts by the extra 20% only.
                TestWorld.Near(still.Projectiles[i].Position + velocity * (0.2f * tick + 1) * Tick, moving.Projectiles[i].Position - moving.Player.Position, 0.02f);
            }
            if (tick == 120) break;
            moving.Tick(default);
            still.Tick(default);
        }
        Assert.All(moving.Projectiles, p => Assert.Equal(250, (p.Velocity - velocity * 1.2f).Length(), 0.01f));
    }

    [Fact]
    public void TheCircleHitsAShipBesideTheCourse()
    {
        // The left missile's circle opens to the right of its course, so a ship there is hit from a shot that was aimed past it.
        var probe = World(Bio);
        probe.Tick(Launch);
        var side = probe.Projectiles[0].Position;
        for (var i = 0; i < 90; i++)
        {
            probe.Tick(default);
            if (probe.Projectiles[0].Position.Y > side.Y) side = probe.Projectiles[0].Position;
        }
        Assert.True(side.Y > 20, $"{side}");
        var world = World(Bio, targets: Target(side.X, side.Y + 5, radius: 6));
        world.Tick(Launch);
        TestWorld.Tick(world, 90);
        Assert.Equal("1058", world.Targets[0].LastDamageWeaponId);
    }
}
