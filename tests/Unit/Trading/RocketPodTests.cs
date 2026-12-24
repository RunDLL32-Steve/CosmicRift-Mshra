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
/// The Rocket Pod, the Dual Rocket Pods and the clip they fire from, which the Heavy Mass Driver has too, over the shipped derived data.
/// Wallets, positions, targets and maps are NEW fixtures.
/// </summary>
public sealed class RocketPodTests
{
    private const string Pod = "1077", DualPods = "3017", Rockets = "2018", HeavyDriver = "1035", Tachyon = "1006", MissileKit = "83", RefinedTellerium = "2004";

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));
    private static readonly Lazy<OriginalItemCatalog> Items = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));
    private static int F(string id, int field) => Items.Value.ById(int.Parse(id, System.Globalization.CultureInfo.InvariantCulture)).Record.Int(field).Value;

    private static readonly ShipInput Launch = new(0, 0, false, Missile: true);

    /// <summary>A ship at rest at (200, 200) facing right, with <paramref name="launcher"/> in its missile slot.</summary>
    private static WorldSimulation World(WeaponDefinition launcher, int rounds = 25, SectorMap? map = null, float energy = 5000, params TargetDefinition[] targets)
    {
        var ship = new ShipDefinition
        {
            Reactor = new ShipReactor { MaximumEnergy = energy, EnergyRegenerationPerSecond = 60 },
            Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = true },
        };
        var sector = new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = 200, Y = 200, Heading = 0 }, Targets = targets };
        var world = new WorldSimulation(TestWorld.Catalog(ship, sector: sector), Station.CreateCargoCatalog(100_000), new Dictionary<string, int> { [Rockets] = rounds }, map: map);
        world.ApplyPlayerMissile(launcher);
        return world;
    }

    private static TargetDefinition Target(string id, float x, float y, float shield = 0) => new() { Id = id, X = x, Y = y, Radius = 20, Hull = 500, Shield = shield };

    /// <summary>The ticks, counted from 1, on which the ship fires while <paramref name="input"/> decides the keys.</summary>
    private static List<long> ShotTicks(WorldSimulation world, int ticks, Func<long, ShipInput> input, Action<long>? before = null)
    {
        var fired = new List<long>();
        for (var i = 0; i < ticks; i++)
        {
            var tick = world.TickNumber + 1;
            before?.Invoke(tick);
            var shots = world.ShotsFired;
            world.Tick(input(tick));
            if (world.ShotsFired != shots) fired.Add(tick);
        }
        return fired;
    }

    private static void Refill(WorldSimulation world)
    {
        if (world.Cargo.Quantity(Rockets) is < 25 and var left) world.Cargo.Add(Rockets, 25 - left);
    }

    private static Func<long, ShipInput> PressedOn(params long[] ticks) => tick => ticks.Contains(tick) ? Launch : default;

    private static float Angle(ProjectileState shot) => MathF.Atan2(shot.Velocity.Y, shot.Velocity.X) * 180 / MathF.PI;

    // ---- the item rows ----

    [RequiresOriginalAssetsTheory]
    [InlineData(Pod, 3000, 3000, 9, "5|4|11|8|15|16", Rockets, 1, 3, 2f, 0.35f, 0)]
    [InlineData(DualPods, 5000, 4500, 9, "8|15|16|4", Rockets, 2, 3, 2f, 0.35f, 0)]
    [InlineData(HeavyDriver, 8500, 6000, 5, "15|16", "2015", 1, 5, 1f, 0.3f, 10)]
    public void TheStoreAndTheClipFollowTheItemRow(string id, long buy, long sell, int slot, string skills, string ammo, int perShot, int clip, float reload, float delay, float energy)
    {
        var item = Items.Value.ById(int.Parse(id, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal((buy, sell, slot, skills), (F(id, 8), F(id, 15), F(id, 20), item.Record.Value(5)));
        Assert.Equal((int.Parse(ammo, System.Globalization.CultureInfo.InvariantCulture), perShot, clip), (F(id, 31), F(id, 32), F(id, 33)));
        // Both background reload times are the same, for an empty and for a part-used clip, and there is no other reload.
        Assert.Equal((reload * 100, reload * 100, 0f), (F(id, 60), F(id, 61), F(id, 58)));
        Assert.Equal((delay * 100, energy * 1000), (F(id, 54), F(id, 36)), new TupleTolerance());

        var sold = Station.Weapons.Single(w => w.Id == id);
        Assert.Equal((buy, sell, slot, ammo), (sold.Price, sold.Sell!.Value, sold.HeldCategory, sold.AmmoItemId));
        Assert.Equal(perShot, sold.AmmoPerShot ?? 1);
        var licences = skills.Split('|').Select(int.Parse).ToHashSet();
        Assert.Equal(OriginalHullCatalog.Load(OriginalAssets.Root!).Hulls.Where(h => licences.Contains(h.SkillId)).Select(h => h.VehicleId.ToString(System.Globalization.CultureInfo.InvariantCulture)).Order(StringComparer.Ordinal),
            sold.Hulls.Order(StringComparer.Ordinal));

        var weapon = Weapon(id);
        Assert.Equal(new WeaponClip(clip, reload), weapon.Clip);
        Assert.Equal(new WeaponAmmo(ammo, perShot), weapon.Ammo);
        Assert.Equal((delay, energy), (weapon.CooldownSeconds, weapon.EnergyCost));
    }

    private sealed class TupleTolerance : IEqualityComparer<(float, float)>
    {
        public bool Equals((float, float) x, (float, float) y) => MathF.Abs(x.Item1 - y.Item1) < 0.01f && MathF.Abs(x.Item2 - y.Item2) < 0.01f;
        public int GetHashCode((float, float) obj) => 0;
    }

    [RequiresOriginalAssetsFact]
    public void ARocketFliesAsItsRowSays_AlsoFromTheDualPods()
    {
        Assert.Equal((3300, -550, -2000, 50, 2), (F(Pod, 101), F(Pod, 94), F(Pod, 110), F(Pod, 115), F(Pod, 116)));
        Assert.Equal((-3, 3), (F(Pod, 97), F(Pod, 98)));
        Assert.Equal((56, 6000, 2000, 56, 300_000, 0), (F(Pod, 155), F(Pod, 156), F(Pod, 157), F(Pod, 171), F(Pod, 172), F(Pod, 173)));
        var dual = Weapon(DualPods).Shots!;
        Assert.Equal(new[] { (20f, 0f, 0f, 1), (-20f, 0f, 0f, 1) }, dual.Select(s => (s.Right, s.Forward, s.AngleDegrees, s.Count)));
        Assert.Equal((8, 1077, 20, 1077, -20), (F(DualPods, 0), F(DualPods, 97), F(DualPods, 98), F(DualPods, 103), F(DualPods, 104)));
        foreach (var rocket in dual.Select(s => s.Projectile).Append(Weapon(Pod)))
        {
            Assert.Equal((Pod, 330f, 6f, (float?)300f, DamageType.Explosive), (rocket.Id, rocket.MuzzleVelocity, rocket.Damage, rocket.ShieldDrain, rocket.DamageType));
            Assert.Equal((20f, true, (float?)0.5f, (float?)0.55f), (rocket.LifetimeSeconds, rocket.ExplodesAtEnd == true, rocket.ArmSeconds, rocket.InheritedVelocityShare));
            Assert.Equal(new WeaponSpread(-3, 3), rocket.Spread);
            Assert.Equal(new WeaponBlast { HullRadius = 56, HullOuter = 2, DrainRadius = 56, DrainOuter = 0, HurtsOwner = false }, rocket.Blast);
            Assert.Equal((null, null, null, null), (rocket.Curve, rocket.Bounces, rocket.PassesThrough, rocket.Fragments));
        }
        Assert.All(dual, s => Assert.Equal((0f, null, null), (s.Projectile.EnergyCost, s.Projectile.Ammo, s.Projectile.Clip))); // the pair is paid for once
    }

    [RequiresOriginalAssetsFact]
    public void TheRocketsKeepTheirPriceWeightAndLimit()
    {
        Assert.Equal((30, 15, -25), (F(Rockets, 8), F(Rockets, 15), F(Rockets, 13)));
        Assert.Equal(0, Items.Value.ById(2018).Mass.Value);
        var ammo = Station.Ammunition.Single(a => a.Id == Rockets);
        Assert.Equal(("Rocket Pod Ammo", 0L, 30L, 15L, 25), (ammo.Name, ammo.UnitWeight, ammo.Buy, ammo.Sell, ammo.MaxCarried));
    }

    [RequiresOriginalAssetsFact]
    public void TheMissileManufactoryMakesFiveRocketsFromOneRefinedTellerium()
    {
        var recipe = OriginalManufactories.Load(OriginalAssets.Root!, Items.Value).Single(m => m.Vehicle.Value(2) == "425").Recipes.Single(r => r.OutputItemId.Value == 2018);
        Assert.Equal((5, 2004, 1, 150), (recipe.OutputQuantity.Value, recipe.InputItemId.Value, recipe.InputQuantity.Value, recipe.RawField4.Value));
        var product = Station.Structures.Single(s => s.Id == MissileKit).Products.Single(p => p.OutputItemId == Rockets);
        Assert.Equal((5, RefinedTellerium, 1, 0L, 1.5), (product.OutputQuantity, product.InputItemId, product.InputQuantity, product.Cost, product.Duration.TotalSeconds));
    }

    // ---- the clip ----

    [Theory]
    [InlineData(Pod, 1)]
    [InlineData(DualPods, 2)]
    public void HoldingTheKeyForTenSecondsFiresFiveClipsOfThree(string id, int rockets)
    {
        var world = World(Weapon(id));
        var shots = ShotTicks(world, 600, _ => Launch, _ => Refill(world));
        Assert.Equal(Enumerable.Range(0, 5).SelectMany(clip => new[] { 0, 21, 42 }.Select(delay => 1L + clip * 120 + delay)), shots);
        Assert.Equal(15 * rockets, world.Projectiles.Count); // none is 20 s old yet
        Assert.Equal(15 * rockets, world.Projectiles.Select(p => p.Id).Distinct().Count());
    }

    [Theory]
    [InlineData(Pod, 25, 0)]
    [InlineData(DualPods, 12, 1)] // two rounds a shot leave the last of 25 behind
    public void AFullHoldOfRocketsLastsSoManyShots(string id, int shots, int left)
    {
        var world = World(Weapon(id));
        Assert.Equal(shots, ShotTicks(world, 1200, _ => Launch).Count);
        Assert.Equal(left, world.Cargo.Quantity(Rockets));
    }

    [Fact]
    public void AClipIsCountedInShots_SoTheDualPodsFireSixRocketsFromAClipOfThree()
    {
        var world = World(Weapon(DualPods));
        TestWorld.Tick(world, 120, Launch);
        Assert.Equal((3L, 6, 19), (world.ShotsFired, world.Projectiles.Count, world.Cargo.Quantity(Rockets)));
    }

    [Fact]
    public void APartUsedClipRefillsWholeTwoSecondsAfterItsFirstShot()
    {
        // Two shots, then a wait: from tick 121 the clip holds three again, not one.
        Assert.Equal(new long[] { 1, 22, 121, 142, 163 }, ShotTicks(World(Weapon(Pod)), 240, t => t is <= 22 or > 120 ? Launch : default));
        // Late shots do not put the refill off: the third, on tick 120, is followed by three more, since the clip filled on tick 121.
        Assert.Equal(new long[] { 1, 99, 120, 141, 162, 183 }, ShotTicks(World(Weapon(Pod)), 240, t => t is 1 or >= 99 ? Launch : default).Where(t => t < 240));
        // The next refill counts from the first shot out of the full clip, whenever that is.
        Assert.Equal(new long[] { 1, 200, 221, 242, 320 }, ShotTicks(World(Weapon(Pod)), 330, t => t is 1 or >= 200 ? Launch : default));
    }

    [Fact]
    public void AnEmptyClipHasNoShotUntilTheVeryTickItRefills()
    {
        Assert.Equal(new long[] { 1, 22, 43 }, ShotTicks(World(Weapon(Pod)), 120, _ => Launch));
        Assert.Equal(new long[] { 1, 22, 43, 121 }, ShotTicks(World(Weapon(Pod)), 130, PressedOn(1, 22, 43, 64, 120, 121)));
    }

    [Fact]
    public void ChangingTheLauncherNeverRefillsTheClipOrSkipsTheDelay()
    {
        // The other pod starts with the clip as far spent as it was, and it fills when it would have filled anyway.
        var world = World(Weapon(Pod));
        Assert.Equal(new long[] { 1, 22, 43, 121, 142, 163 }, ShotTicks(world, 200, _ => Launch, tick => { if (tick == 44) world.ApplyPlayerMissile(Weapon(DualPods)); }));
        // Taking the launcher off and putting it back does no better.
        world = World(Weapon(Pod));
        Assert.Equal(new long[] { 1, 22, 43, 121 }, ShotTicks(world, 130, _ => Launch, tick =>
        {
            if (tick == 50) world.ApplyPlayerMissile(null);
            if (tick == 60) world.ApplyPlayerMissile(Weapon(Pod));
        }));
        // Nor does a launcher without a clip in between.
        world = World(Weapon(Pod));
        Assert.Equal(new long[] { 1, 22, 43, 121 }, ShotTicks(world, 130, _ => Launch, tick =>
        {
            if (tick == 50) world.ApplyPlayerMissile(Weapon(Tachyon)); // no rounds for it aboard
            if (tick == 60) world.ApplyPlayerMissile(Weapon(Pod));
        }));
        // Nor changing on every tick.
        world = World(Weapon(Pod));
        Assert.Equal(new long[] { 1, 22, 43, 121, 142, 163 }, ShotTicks(world, 200, _ => Launch, tick => world.ApplyPlayerMissile(Weapon(tick % 2 == 0 ? DualPods : Pod))));
        // The slower Tachyon launcher's 1.5 s also hold back the pod that takes its place.
        world = World(Weapon(Tachyon));
        world.Cargo.Add("2007", 1);
        Assert.Equal(new long[] { 1, 91 }, ShotTicks(world, 100, _ => Launch, tick => { if (tick == 2) world.ApplyPlayerMissile(Weapon(Pod)); }));
        // The gun slot follows the same rule.
        world = World(Weapon(Pod));
        world.Cargo.Add("2015", 100);
        world.ApplyPlayerWeapon(Weapon(HeavyDriver) with { Clip = new WeaponClip(5, 1000) });
        TestWorld.Tick(world, 100, new ShipInput(0, 0, true));
        world.ApplyPlayerWeapon(Weapon("1024")); // the Mass Driver, without a clip
        world.ApplyPlayerWeapon(Weapon(HeavyDriver));
        TestWorld.Tick(world, 100, new ShipInput(0, 0, true));
        Assert.Equal((5L, 95), (world.ShotsFired, world.Cargo.Quantity("2015")));
    }

    [Theory]
    [InlineData(44, 121)] // the clip is empty: the new world waits for the same refill
    [InlineData(23, 43)] // one shot is left, and the delay after the second still runs
    [InlineData(121, 142)] // the clip has just refilled and lost one
    public void AResetOrRelaunchCarriesTheClipAndTheDelayOver(int ticks, long nextShot)
    {
        var world = World(Weapon(Pod));
        ShotTicks(world, ticks, _ => Launch);
        // Through the same JSON as the saved sector.
        var saved = System.Text.Json.JsonSerializer.Deserialize<SectorSnapshot>(System.Text.Json.JsonSerializer.Serialize(world.CaptureSector()))!;
        var next = World(Weapon(Pod));
        Assert.True(next.RestoreSector(saved));
        var after = ShotTicks(next, 200, _ => Launch).Select(t => t + ticks).ToList();
        Assert.Equal(nextShot, after[0]);
        Assert.Equal(ShotTicks(world, 200, _ => Launch), after);
    }

    [Fact]
    public void TimeSpentDockedDoesNotRefillTheClip()
    {
        var world = World(Weapon(Pod));
        TestWorld.Tick(world, 44, Launch);
        world.ElapseWithoutTicking(600); // docked, paused or away: weapon delays only run in flight
        Assert.Equal(new long[] { 121 }, ShotTicks(world, 80, _ => Launch));
    }

    [Fact]
    public void ASnapshotNamesOnlyWeaponsThatStillWait_AndAnOddOneCannotLockThem()
    {
        var world = World(Weapon(Pod));
        Assert.Null(world.CaptureSector().WeaponSlots);
        world.Tick(Launch);
        Assert.Equal(new[] { new WeaponSlotSnapshot("missile", 21, 1, 120) }, world.CaptureSector().WeaponSlots!);
        TestWorld.Tick(world, 120, default);
        Assert.Null(world.CaptureSector().WeaponSlots);

        var next = World(Weapon(Pod));
        Assert.True(next.RestoreSector(world.CaptureSector() with
        {
            WeaponSlots = [null!, new("engine", 5, 5, 5), new("gun", -5, -5, -5), new("missile", long.MaxValue, int.MaxValue - 1, long.MaxValue)],
        }));
        Assert.Equal(3600, ShotTicks(next, 3601, _ => Launch)[0]); // at most a minute
    }

    [Fact]
    public void ScatterIsTheSameForTheSameInputs()
    {
        float[] Fly()
        {
            var world = World(Weapon(DualPods));
            TestWorld.Tick(world, 200, Launch);
            return world.Projectiles.Select(Angle).ToArray();
        }
        var first = Fly();
        Assert.Equal(12, first.Length); // six shots of two
        Assert.Equal(first, Fly());
        Assert.Equal(12, first.Distinct().Count());
    }

    [Theory]
    [InlineData(Pod)]
    [InlineData(DualPods)]
    public void ReloadingTheProfileDoesNotRefillTheClip(string id)
    {
        var world = World(Weapon(id));
        Assert.Equal(new long[] { 1, 22, 43, 121 }, ShotTicks(world, 130, _ => Launch, _ => world.ApplyPlayerMissile(Weapon(id)))); // read afresh each time
    }

    [Fact]
    public void AShotWithoutEnoughEnergyUsesNoClipAndNoRound()
    {
        // The pods cost no energy, so the price is a NEW fixture; so is the reload, long enough that nothing refills.
        var world = World(Weapon(Pod) with { EnergyCost = 500, Clip = new WeaponClip(3, 1000) }, energy: 1000);
        var shots = ShotTicks(world, 3000, _ => Launch);
        Assert.Equal(3, shots.Count);
        Assert.True(shots[2] - shots[1] > 400, "The third shot waits for energy, and the refused ones before it did not empty the clip.");
        Assert.Equal(22, world.Cargo.Quantity(Rockets));
    }

    [Fact]
    public void AShotRefusedInASafeZoneUsesNoClipAndNoRound()
    {
        var rules = Enumerable.Repeat(TerrainRule.Open, SectorMap.TerrainCount).ToArray();
        rules[9] = new TerrainRule(Safety: true, DeleteLiveWeapons: false, EnergyRate: 0);
        var tiles = new byte[100 * 100];
        for (var y = 0; y < 100; y++) for (var x = 50; x < 100; x++) tiles[y * 100 + x] = 9;
        var world = World(Weapon(Pod) with { Clip = new WeaponClip(3, 1000) }, map: new SectorMap(100, 100, tiles, Enumerable.Repeat(720, 16).ToArray(), terrainRules: rules));
        world.Tick(Launch);
        Assert.True(world.RestorePlayer(new Vector2(1200, 200), 0, 100));
        TestWorld.Tick(world, 100, Launch);
        Assert.Equal((1L, 24), (world.ShotsFired, world.Cargo.Quantity(Rockets)));
        Assert.True(world.ShotsRefusedInSafeZone > 0);
        Assert.True(world.RestorePlayer(new Vector2(200, 200), 0, 100));
        TestWorld.Tick(world, 100, Launch);
        Assert.Equal((3L, 22), (world.ShotsFired, world.Cargo.Quantity(Rockets)));
    }

    [Theory]
    [InlineData(Pod, 1, 0)]
    [InlineData(DualPods, 3, 1)] // one round is not enough for a pair, and stays aboard
    public void AShotWithoutRoundsUsesNoClip(string id, int rounds, int left)
    {
        var world = World(Weapon(id) with { Clip = new WeaponClip(3, 1000) }, rounds);
        TestWorld.Tick(world, 100, Launch);
        Assert.Equal((1L, left), (world.ShotsFired, world.Cargo.Quantity(Rockets)));
        world.Cargo.Add(Rockets, 20);
        TestWorld.Tick(world, 100, Launch);
        Assert.Equal(3, world.ShotsFired);
    }

    [Fact]
    public void TheClipIsPartOfTheReplayHash()
    {
        // The same shot out of three clips: only how far each is spent, and when it refills, sets these worlds apart.
        var worlds = new[] { Weapon(Pod), Weapon(Pod) with { Clip = null }, Weapon(Pod) with { Clip = new WeaponClip(3, 3) } }.Select(w => World(w)).ToArray();
        Assert.Single(worlds.Select(WorldStateHasher.Hash).Distinct());
        foreach (var world in worlds) world.Tick(Launch);
        Assert.Equal(3, worlds.Select(WorldStateHasher.Hash).Distinct().Count());
    }

    [Fact]
    public void ARecordingWithPartUsedClipsReplays_AndAnotherClipIsNoticed()
    {
        var inputs = Enumerable.Range(1, 600).Select(t => t % 97 < 40 ? Launch : default).ToArray();
        var world = World(Weapon(DualPods));
        var checkpoints = new List<StateCheckpoint>();
        foreach (var input in inputs)
        {
            world.Tick(input);
            if (world.TickNumber % 60 == 0) checkpoints.Add(new StateCheckpoint(world.TickNumber, WorldStateHasher.Hash(world)));
        }
        var recording = SimulationRecording.FromBytes(new SimulationRecording(60, inputs, checkpoints, WorldStateHasher.Hash(world)).ToBytes());
        Assert.True(SimulationReplayer.Replay(() => World(Weapon(DualPods)), recording).Matched);
        Assert.Equal(60, SimulationReplayer.Replay(() => World(Weapon(DualPods) with { Clip = new WeaponClip(3, 3) }), recording).FirstMismatchTick);
    }

    // ---- the rockets ----

    [Fact]
    public void TheDualPodsLaunchFromBothSidesOfTheNose_AndEachRocketScattersByItself()
    {
        var world = World(Weapon(DualPods));
        world.Tick(Launch);
        var starts = world.Projectiles.Select(p => p.Position - p.Velocity * WorldSimulation.TickDuration).ToArray();
        TestWorld.Near(new Vector2(218, 220), starts[0], 0.01f); // 14 px of ship, 3 px of rocket and 1 px of gap ahead, 20 px to the right
        TestWorld.Near(new Vector2(218, 180), starts[1], 0.01f);
        Assert.NotEqual(Angle(world.Projectiles[0]), Angle(world.Projectiles[1]));
    }

    [Fact]
    public void RocketsScatterOverTheWholeSixDegrees()
    {
        var world = World(Weapon(DualPods));
        var angles = new Dictionary<long, float>();
        for (var i = 0; i < 3600; i++)
        {
            Refill(world);
            world.Tick(Launch);
            foreach (var rocket in world.Projectiles) angles[rocket.Id] = Angle(rocket);
        }
        Assert.Equal(180, angles.Count);
        Assert.All(angles.Values, a => Assert.InRange(a, -3.001f, 3.001f));
        Assert.True(angles.Values.Min() < -2.7f && angles.Values.Max() > 2.7f);
        Assert.InRange(angles.Values.Average(), -0.5f, 0.5f);
    }

    [Fact]
    public void ARocketIsHarmlessToShipsForHalfASecond_AndThenHits()
    {
        // Half a second is 165 px from (218, 200): the first ship is inside that, the second behind it.
        var world = World(Weapon(Pod), targets: [Target("near", 300, 200, shield: 400), Target("far", 450, 200, shield: 400)]);
        world.Tick(Launch);
        for (var i = 1; i < 30; i++) world.Tick(default);
        Assert.False(world.Projectiles[0].Position.X < 380);
        for (var i = 0; i < 60 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Equal((400f, 500f), (world.Targets[0].Shield, world.Targets[0].Hull));
        Assert.Equal((100f, 500f), (world.Targets[1].Shield, world.Targets[1].Hull)); // drain 300; a shield that takes it all spares the hull
        Assert.Equal(Pod, world.Targets[1].LastDamageWeaponId);
        // Bare hull takes the 6.
        world = World(Weapon(Pod), targets: [Target("bare", 450, 200)]);
        world.Tick(Launch);
        for (var i = 0; i < 90 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Equal(494, world.Targets[0].Hull);
    }

    [Theory]
    [InlineData(Pod)]
    [InlineData(DualPods)]
    public void ARocketThatBurstsBesideItsOwnShipSparesIt(string id)
    {
        Assert.Equal(5000, LowestEnergy(Weapon(id)));
        // The same rockets without the target filter (damage mode 0) would have reached the ship.
        var everyone = Weapon(id).Blast! with { HurtsOwner = true };
        var unfiltered = Weapon(id) with { Blast = everyone };
        if (unfiltered.Shots is { } shots) unfiltered = unfiltered with { Shots = shots.Select(s => s with { Projectile = s.Projectile with { Blast = everyone } }).ToList() };
        Assert.True(LowestEnergy(unfiltered) < 5000);

        static float LowestEnergy(WeaponDefinition launcher)
        {
            var tiles = new byte[100 * 100];
            for (var y = 0; y < 100; y++) tiles[y * 100 + 15] = SectorMap.BlockedBit; // a wall at x 240, 26 px from the ship's edge
            var world = World(launcher, map: new SectorMap(100, 100, tiles, Enumerable.Repeat(720, 16).ToArray()));
            world.Tick(Launch);
            var lowest = world.Player.Energy;
            for (var i = 0; i < 30; i++)
            {
                world.Tick(default);
                lowest = MathF.Min(lowest, world.Player.Energy);
            }
            Assert.Empty(world.Projectiles);
            return lowest;
        }
    }

    [Fact]
    public void ARocketExplodesWhenItsTwentySecondsAreOver()
    {
        // The scatter depends only on the shot's number, so a first run tells where the rocket ends.
        var scout = World(Weapon(Pod));
        scout.Tick(Launch);
        for (var i = 1; i < 1199; i++) scout.Tick(default);
        var rocket = Assert.Single(scout.Projectiles);
        var course = Vector2.Normalize(rocket.Velocity);
        var end = rocket.Position + rocket.Velocity * WorldSimulation.TickDuration;
        var waiting = end + course * 48; // its edge is 28 px from the end, half the blast radius: too far to be struck
        foreach (var (launcher, hull) in new[] { (Weapon(Pod), 496f), (Weapon(Pod) with { ExplodesAtEnd = null }, 500f) })
        {
            var world = World(launcher, targets: Target("t", waiting.X, waiting.Y));
            world.Tick(Launch);
            for (var i = 1; i < 1199; i++) world.Tick(default);
            Assert.Equal((500f, 1), (world.Targets[0].Hull, world.Projectiles.Count));
            world.Tick(default);
            Assert.Empty(world.Projectiles);
            Assert.Equal(hull, world.Targets[0].Hull, 0.05f); // half way from 6 to 2
        }
    }

    // ---- the Heavy Mass Driver ----

    [Fact]
    public void TheHeavyMassDriverFiresOnWithoutAPause()
    {
        // Its clip of 5 refills 1 s after the first shot, before the fifth shot is due at 1.2 s, so holding the key never empties it.
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 5000, EnergyRegenerationPerSecond = 60 } };
        var world = new WorldSimulation(TestWorld.Catalog(ship, Weapon(HeavyDriver)), Station.CreateCargoCatalog(100_000), new Dictionary<string, int> { ["2015"] = 100 });
        var shots = ShotTicks(world, 600, _ => new ShipInput(0, 0, true));
        Assert.Equal(Enumerable.Range(0, 34).Select(i => 1L + 18 * i), shots); // 0.3 s apart
        Assert.Equal(66, world.Cargo.Quantity("2015"));
        world = new WorldSimulation(TestWorld.Catalog(ship, Weapon(HeavyDriver)), Station.CreateCargoCatalog(100_000), new Dictionary<string, int> { ["2015"] = 100 });
        world.Tick(new ShipInput(0, 0, true));
        Assert.Equal(4990, world.Player.Energy);
        Assert.Equal(220, Assert.Single(world.Projectiles).Velocity.Length(), 0.001f);
    }

    [Fact]
    public void EachSlotHasItsOwnClip()
    {
        var world = World(Weapon(Pod));
        world.Cargo.Add("2015", 100);
        world.ApplyPlayerWeapon(Weapon(HeavyDriver) with { Clip = new WeaponClip(5, 1000) });
        TestWorld.Tick(world, 120, new ShipInput(0, 0, true, Missile: true));
        Assert.Equal((95, 22), (world.Cargo.Quantity("2015"), world.Cargo.Quantity(Rockets)));
    }

    // ---- fitting ----

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, Pod)] // the last round of 25: a pair needs two
    [InlineData(2, DualPods)]
    [InlineData(25, DualPods)]
    public void APilotWithBothPodsFliesTheOneThatCanFire(int rounds, string? fitted)
    {
        var hull = Station.Weapons.Single(w => w.Id == DualPods).Hulls[0];
        Assert.Equal(fitted, WeaponFitting.Fitted(Station, hull, [Pod, DualPods], WeaponFitting.MissileSlot, new Dictionary<string, int> { [Rockets] = rounds })?.Id);
    }

    [Fact]
    public async Task ThePodsAreBoughtForTheHullsThatCanCarryThem()
    {
        var pod = Station.Weapons.Single(w => w.Id == Pod);
        var both = pod.Hulls.First(Station.Weapons.Single(w => w.Id == DualPods).Hulls.Contains);
        var single = pod.Hulls.First(h => !Station.Weapons.Single(w => w.Id == DualPods).Hulls.Contains(h));
        var session = await OpenAsync(single);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal(DualPods));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal(Pod));

        session = await OpenAsync(both);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(Pod, Station.X, Station.Y)).Status);
        Assert.Null(session.FittedWeapon(WeaponFitting.MissileSlot));
        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(Rockets, 1, Station.X, Station.Y)).Status);
        Assert.Equal(Pod, session.FittedWeapon(WeaponFitting.MissileSlot)!.Id);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(DualPods, Station.X, Station.Y)).Status);
        Assert.Equal(Pod, session.FittedWeapon(WeaponFitting.MissileSlot)!.Id);
        Assert.Equal(RejectionReason.CargoCapacityExceeded, (await session.BuyMunitionAsync(Rockets, 25, Station.X, Station.Y)).Reason);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(Rockets, 24, Station.X, Station.Y)).Status);
        Assert.Equal(DualPods, session.FittedWeapon(WeaponFitting.MissileSlot)!.Id);
        Assert.Equal(20_000 - 3000 - 5000 - 25 * 30, session.Profile!.Wallet);
    }

    [Fact]
    public async Task TheSinglePodIsNotSoldToAPilotWhoFliesTheDualPods()
    {
        var session = await OpenAsync(Station.Weapons.Single(w => w.Id == DualPods).Hulls[0]);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(DualPods, Station.X, Station.Y)).Status);
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal(Pod)); // both use the same rounds, so loading the one loads the other
        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(Rockets, 25, Station.X, Station.Y)).Status);
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal(Pod));
    }

    private static async Task<StationProfileSession> OpenAsync(string hull)
    {
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("gunner", 20_000, hull))).Status);
        var session = new StationProfileSession(repo, Station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
        return session;
    }
}
