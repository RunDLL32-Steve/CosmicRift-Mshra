using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// The Disruptor Projector, the BioPulse Bomb and the Disabler (RT-F039): their item rows against the shipped files, and what a
/// switched-off system does in a running world. Positions, maps and any changed weapon value ("with") are NEW fixtures.
/// </summary>
public sealed class DisablingWeaponTests
{
    private const string Disruptor = "1051", BioPulse = "1053", Disabler = "1076", TachyonBomb = "1000", MesonBomb = "1033", RocketPod = "1077", TachyonRocket = "1006";
    private const float ShipRadius = 14, TargetRadius = 20;

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));

    private static readonly ShipInput Bomb = new(0, 0, false, Bomb: true);

    private static ShipDefinition Ship(float recharge = 60, ShipHyper? hyper = null) => new()
    {
        Radius = ShipRadius,
        Reactor = new ShipReactor { MaximumEnergy = 5000, EnergyRegenerationPerSecond = recharge },
        Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = true },
        Hyper = hyper,
    };

    private static TargetDefinition Target(string id, float x, float y, float hull = 500) => new() { Id = id, X = x, Y = y, Radius = TargetRadius, Hull = hull, Shield = 0 };
    private static AsteroidDefinition Rock(float x) => new() { Id = "rock", X = x, Y = 200, Radius = 20 };

    /// <summary>A ship at (200, 200) facing right with <paramref name="bomb"/> in its bomb slot.</summary>
    private static WorldSimulation World(WeaponDefinition bomb, float? rock = null, SectorMap? map = null, ShipDefinition? ship = null, WeaponDefinition? gun = null,
        IReadOnlyDictionary<string, int>? cargo = null, float respawnSeconds = 0, params TargetDefinition[] targets)
    {
        var sector = new SectorDefinition
        {
            PlayerSpawn = new SpawnDefinition { X = 200, Y = 200, Heading = 0 }, Targets = targets, TargetRespawnSeconds = respawnSeconds,
            Asteroids = rock is { } x ? [Rock(x)] : [],
        };
        var world = new WorldSimulation(TestWorld.Catalog(ship ?? Ship(), gun, sector), Station.CreateCargoCatalog(100_000), cargo, map: map);
        world.ApplyPlayerBomb(bomb);
        return world;
    }

    /// <summary>Fires the bomb slot once and runs until the shot is gone; returns where it went off.</summary>
    private static Vector2 FireAndExplode(WorldSimulation world, ShipInput meanwhile = default)
    {
        world.Tick(meanwhile with { Bomb = true });
        var shot = world.Projectiles[^1];
        for (var i = 0; i < 1300 && world.Projectiles.Contains(shot); i++) world.Tick(meanwhile);
        Assert.DoesNotContain(shot, world.Projectiles);
        return shot.Position;
    }

    /// <summary>A world whose player has just been caught by <paramref name="bomb"/>, set off by a rock 26 px from the ship's edge.</summary>
    private static WorldSimulation Caught(WeaponDefinition bomb, SectorMap? map = null, ShipDefinition? ship = null, WeaponDefinition? gun = null, IReadOnlyDictionary<string, int>? cargo = null)
    {
        var world = World(bomb, 260, map, ship, gun, cargo);
        FireAndExplode(world);
        return world;
    }

    /// <summary>An open 100 x 100 tile map with <paramref name="rule"/> on terrain 1, which covers the tiles <paramref name="where"/> picks.</summary>
    private static SectorMap Terrain(TerrainRule rule, Func<int, int, bool> where)
    {
        var tiles = new byte[100 * 100];
        for (var y = 0; y < 100; y++)
            for (var x = 0; x < 100; x++)
                if (where(x, y)) tiles[y * 100 + x] = 1;
        var rules = Enumerable.Repeat(TerrainRule.Open, SectorMap.TerrainCount).ToArray();
        rules[1] = rule;
        return new SectorMap(100, 100, tiles, Enumerable.Repeat(720, SectorMap.TerrainCount).ToArray(), terrainRules: rules);
    }

    private static (long Recharge, long Fire, long Thrust, long Turn) OffUntil(ShipState ship) => (ship.RechargeOffUntil, ship.FireOffUntil, ship.ThrustOffUntil, ship.TurnOffUntil);
    private static readonly (long, long, long, long) AllOn = (0, 0, 0, 0);

    // ---- The item rows and the shipped files ----

    [RequiresOriginalAssetsTheory]
    [InlineData(Disruptor)]
    [InlineData(BioPulse)]
    [InlineData(Disabler)]
    public void TheShippedFilesCarryTheValuesOfTheItemRow(string id)
    {
        var row = OriginalItemCatalog.Load(OriginalAssets.Root!).ById(int.Parse(id));
        int F(int field) => row.Record.Int(field).Value;
        var weapon = Weapon(id);
        var sold = Station.Weapons.Single(w => w.Id == id);
        Assert.Equal((row.Name, row.Name), (weapon.Name, sold.Name));
        Assert.Equal((F(8), (long?)F(15), F(20)), (sold.Price, sold.Sell, sold.HeldCategory));
        Assert.Equal((F(36) / 1000f, F(54) / 100f, F(101) / 10f, Math.Abs(F(110)) / 100f), (weapon.EnergyCost, weapon.CooldownSeconds, weapon.MuzzleVelocity, weapon.LifetimeSeconds));
        Assert.Equal(F(94) / 1000f, weapon.InheritedVelocityShare ?? 1);
        Assert.Equal(F(110) < 0, weapon.ExplodesAtEnd == true);
        // Each row has one hull damage at most: kinetic f[152], explosive f[156] or electronic f[160].
        var hull = new[] { 152, 156, 160 }.SingleOrDefault(f => F(f) != 0, 160);
        Assert.Equal((F(hull) / 1000f, F(172) / 1000f), (weapon.Damage, weapon.ShieldDrain));
        Assert.Equal(new WeaponBlast { HullRadius = F(hull - 1), HullOuter = F(hull + 1) / 1000f, DrainRadius = F(171), DrainOuter = F(173) / 1000f, HurtsOwner = F(116) == 0 }, weapon.Blast);
        Assert.Equal(new WeaponDisable(F(134), F(135) / 100f, F(136) / 100f, F(137) / 100f, F(138) / 100f), weapon.Disables);
        Assert.Equal(0, F(31)); // no ammunition
        Assert.Null(weapon.Ammo);
    }

    [Theory]
    [InlineData(Disruptor, 5000, 3500, "2002,2006,2010,starter_interceptor")] // f[5] (6|11|2)&!%1
    [InlineData(BioPulse, 6000, 4000, "2001,2003")] // f[5] (3|1)&!%1
    [InlineData(Disabler, 9000, 7000, "2002,2006,2010,starter_interceptor")] // f[5] (6|11|2)&!%1
    public void TheStoreSellsThemForTheBombSlotOfTheirHulls(string id, long buy, long sell, string hulls)
    {
        var sold = Station.Weapons.Single(w => w.Id == id);
        Assert.Equal((buy, (long?)sell, WeaponFitting.BombSlot), (sold.Price, sold.Sell, sold.HeldCategory));
        Assert.Equal(hulls.Split(','), sold.Hulls.Order(StringComparer.Ordinal));
        Assert.Empty(sold.StartsOn);
    }

    [RequiresOriginalAssetsFact]
    public void TheHullListsAreTheHullsWithTheSkillsTheRowsName()
    {
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!).Hulls;
        string[] With(params int[] skills) => hulls.Where(h => skills.Contains(h.SkillId)).Select(h => h.VehicleId.ToString()).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal<string[]>(["2002", "2006", "2010"], With(6, 11, 2));
        Assert.Equal<string[]>(["2001", "2003"], With(3, 1));
    }

    [Theory]
    [InlineData(Disruptor, 3, 650, 350, 1.5f)]
    [InlineData(BioPulse, 20, 850, 500, 1.5f)]
    [InlineData(Disabler, 0, 300, 500, 4.5f)]
    public void AHitDrainsAndHurtsByTheRow(string id, float damage, float drain, float cost, float delay)
    {
        var world = World(Weapon(id), targets: [Target("bare", 500, 200), Target("shielded", 500, 9000) with { Shield = 1000 }]);
        world.Tick(Bomb);
        Assert.Equal(5000 - cost, world.Player.Energy);
        while (world.Projectiles.Count > 0) world.Tick(default);
        Assert.Equal(500 - damage, world.Targets[0].Hull, 0.001f);
        var shielded = World(Weapon(id), targets: Target("t", 500, 200) with { Shield = 1000 });
        FireAndExplode(shielded);
        Assert.Equal((1000 - drain, 500f), (shielded.Targets[0].Shield, shielded.Targets[0].Hull));
        // The delay: exactly one more shot the tick it runs out.
        var held = World(Weapon(id));
        TestWorld.Tick(held, (int)MathF.Round(delay * 60), Bomb);
        Assert.Equal(1, held.ShotsFired);
        held.Tick(Bomb);
        Assert.Equal(2, held.ShotsFired);
    }

    // ---- Who is reached ----

    [Theory]
    [InlineData(Disruptor, 56, 240, 0)]
    [InlineData(BioPulse, 150, 30, 30)]
    [InlineData(Disabler, 64, 0, 180)]
    public void ItReachesAShipWhoseEdgeIsOnTheRadius_AndNoneBeyond(string id, float radius, int rechargeTicks, int thrustTicks)
    {
        var at = FireAndExplode(World(Weapon(id), 700));
        Assert.Equal(200, at.Y);
        var edge = at.Y + TargetRadius + radius;
        var world = World(Weapon(id), 700, targets:
            [Target("inside", at.X, MathF.BitDecrement(edge)), Target("on", at.X, 400 - edge), Target("outside", at.X, MathF.BitIncrement(edge))]);
        Assert.Equal(at, FireAndExplode(world));
        long Until(int ticks) => ticks == 0 ? 0 : world.TickNumber + 1 + ticks;
        var off = (Until(rechargeTicks), 0L, Until(thrustTicks), 0L);
        Assert.Equal(new[] { off, off, AllOn }, world.Targets.Select(OffUntil));
        Assert.Equal(AllOn, OffUntil(world.Player)); // far away
    }

    [Fact]
    public void TheDisruptorsBlastHurtsFurtherOutThanItDisables()
    {
        var at = FireAndExplode(World(Weapon(Disruptor), 700));
        var world = World(Weapon(Disruptor), 700, targets: Target("t", at.X, at.Y + TargetRadius + 65)); // disable 56 px, damage 75 px
        FireAndExplode(world);
        Assert.True(world.Targets[0].Hull < 500);
        Assert.Equal(AllOn, OffUntil(world.Targets[0]));
    }

    [Theory]
    [InlineData(Disruptor)]
    [InlineData(BioPulse)]
    [InlineData(Disabler)]
    public void DamageModeZeroReachesTheShipThatFired_AndEnemiesOnlyDoesNot(string id)
    {
        var weapon = Weapon(id);
        var own = Caught(weapon);
        Assert.NotEqual(AllOn, OffUntil(own.Player));
        // Mode 2 is what the builder reads into HurtsOwner = false (Fusion Torch, f[116] = 2).
        Assert.False(Weapon("1085").Blast!.HurtsOwner);
        var spared = World(weapon with { Blast = weapon.Blast! with { HurtsOwner = false } }, 260, targets: Target("t", 240, 260)); // the rock that catches the pilot in mode 0
        FireAndExplode(spared);
        Assert.Equal(AllOn, OffUntil(spared.Player));
        Assert.NotEqual(AllOn, OffUntil(spared.Targets[0]));
    }

    [Fact]
    public void AShipInASafeZoneIsSpared()
    {
        var at = FireAndExplode(World(Weapon(Disabler), 700));
        var target = Target("t", at.X, 250);
        WorldSimulation Fire(bool safe)
        {
            var world = World(Weapon(Disabler), 700, Terrain(new TerrainRule(Safety: safe), (_, y) => y >= 15), targets: target);
            FireAndExplode(world);
            return world;
        }
        Assert.Equal(AllOn, OffUntil(Fire(safe: true).Targets[0]));
        Assert.NotEqual(AllOn, OffUntil(Fire(safe: false).Targets[0]));
    }

    [Fact]
    public void AShipTheShotDestroysIsNotSwitchedOff_AndARespawnClearsOneThatWas()
    {
        var once = World(Weapon(BioPulse), targets: Target("t", 500, 200, hull: 20));
        FireAndExplode(once);
        Assert.True(once.Targets[0].IsDestroyed);
        Assert.Equal(AllOn, OffUntil(once.Targets[0]));

        // The first hit disables, the second destroys; the ship comes back with everything working.
        var twice = World(Weapon(Disruptor), respawnSeconds: 0.1f, targets: Target("t", 300, 200, hull: 6));
        FireAndExplode(twice);
        var off = OffUntil(twice.Targets[0]);
        Assert.NotEqual(AllOn, off);
        while (!twice.Targets[0].IsDestroyed) twice.Tick(Bomb);
        Assert.Equal(off, OffUntil(twice.Targets[0]));
        while (twice.Targets[0].IsDestroyed) twice.Tick(default);
        Assert.True(twice.TickNumber < off.Recharge); // the time had not run out by itself
        Assert.Equal(AllOn, OffUntil(twice.Targets[0]));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void ASpectatorIsSpared(int timeLimit, bool spectator)
    {
        // A slow shot that goes off beside the ship after its pilot has stood still past the terrain's limit.
        var slow = Weapon(BioPulse) with { MuzzleVelocity = 10, LifetimeSeconds = 2 };
        var world = World(slow, map: Terrain(new TerrainRule(MaxTimeAllowed: timeLimit), (_, _) => true));
        FireAndExplode(world);
        Assert.Equal((spectator, spectator), (world.PlayerIsSpectator, OffUntil(world.Player) == AllOn));
    }

    [Theory]
    [InlineData(TachyonBomb)]
    [InlineData(MesonBomb)]
    public void ATurnStopWithNoRadiusReachesNoOne(string id)
    {
        Assert.Null(Weapon(id).Disables);
        var world = World(Weapon(id), targets: Target("t", 250, 200));
        FireAndExplode(world);
        Assert.True(world.Targets[0].Hull < 500);
        Assert.Equal(AllOn, OffUntil(world.Targets[0]));
        Assert.Equal(AllOn, OffUntil(world.Player));
        var before = world.Player.Heading;
        world.Tick(new ShipInput(0, 1, false));
        Assert.NotEqual(before, world.Player.Heading);
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(TachyonBomb)]
    [InlineData(MesonBomb)]
    public void TheirRowsNameATurnStopOfFiftyAndARadiusOfZero(string id)
    {
        var row = OriginalItemCatalog.Load(OriginalAssets.Root!).ById(int.Parse(id)).Record;
        Assert.Equal(new[] { 0, 0, 0, 0, 50 }, Enumerable.Range(134, 5).Select(f => row.Int(f).Value));
    }

    // ---- What a switched-off system does, and when it comes back ----

    [Theory]
    [InlineData(Disruptor, 240)]
    [InlineData(BioPulse, 30)]
    public void RechargeStopsForExactlyItsTime(string id, int ticks)
    {
        var world = Caught(Weapon(id));
        var energy = world.Player.Energy;
        TestWorld.Tick(world, ticks);
        Assert.Equal(energy, world.Player.Energy);
        world.Tick(default);
        Assert.Equal(energy + 1, world.Player.Energy, 0.001f); // 60 a second
    }

    [Theory]
    [InlineData(BioPulse, 30)]
    [InlineData(Disabler, 180)]
    public void ThrustStopsForExactlyItsTime_WhileTheShipDriftsOnAndTurns(string id, int ticks)
    {
        var world = World(Weapon(id), 290);
        TestWorld.Tick(world, 5, new ShipInput(-1, 0, false));
        FireAndExplode(world);
        var (velocity, position, heading) = (world.Player.Velocity, world.Player.Position, world.Player.Heading);
        Assert.Equal(-10, velocity.X, 0.001f);
        Assert.Equal(world.TickNumber + 1 + ticks, world.Player.ThrustOffUntil);
        var push = new ShipInput(-1, 0.1f, false);
        TestWorld.Tick(world, ticks, push);
        Assert.Equal(velocity, world.Player.Velocity);
        TestWorld.Near(position + velocity * ticks / 60f, world.Player.Position, 0.01f);
        Assert.NotEqual(heading, world.Player.Heading);
        world.Tick(push);
        Assert.NotEqual(velocity, world.Player.Velocity);
    }

    [Theory]
    [InlineData(BioPulse, 30)]
    [InlineData(Disabler, 180)]
    public void SideThrustStopsWithTheThrust(string id, int ticks)
    {
        var world = World(Weapon(id), 290);
        world.ApplyPlayerDefinition(world.Player.Definition with { Physics = world.Player.Definition.Physics with { StrafeThrust = 8250 } });
        FireAndExplode(world);
        Assert.Equal(world.TickNumber + 1 + ticks, world.Player.ThrustOffUntil);
        var velocity = world.Player.Velocity;
        var aside = new ShipInput(0, 0, false, Strafe: 1);
        TestWorld.Tick(world, ticks, aside);
        Assert.Equal(velocity, world.Player.Velocity);
        world.Tick(aside);
        Assert.NotEqual(velocity, world.Player.Velocity);
    }

    [Fact]
    public void ASecondHitStartsTheTimeAnew()
    {
        var world = Caught(Weapon(Disruptor));
        var first = world.Player.RechargeOffUntil;
        while (world.ShotsFired < 2) world.Tick(Bomb);
        while (world.Projectiles.Count > 0) world.Tick(default);
        Assert.True(world.TickNumber < first);
        Assert.Equal(world.TickNumber + 1 + 240, world.Player.RechargeOffUntil); // not first + 240
        var energy = world.Player.Energy;
        TestWorld.Tick(world, 240);
        Assert.Equal(energy, world.Player.Energy);
        world.Tick(default);
        Assert.True(world.Player.Energy > energy);
    }

    [Fact]
    public void AnotherWeaponsHitLeavesTheSystemsItDoesNotNameAlone()
    {
        var world = Caught(Weapon(Disabler));
        var thrust = world.Player.ThrustOffUntil;
        world.ApplyPlayerBomb(Weapon(Disruptor) with { CooldownSeconds = 0.1f });
        while (world.ShotsFired < 2) world.Tick(Bomb);
        while (world.Projectiles.Count > 0) world.Tick(default);
        Assert.Equal((world.TickNumber + 241, 0L, thrust, 0L), OffUntil(world.Player));
    }

    [Theory]
    [InlineData(-600, -1)]
    [InlineData(1200, 2)]
    public void ATerrainsEnergyRateStillAppliesWhileRechargeIsOff(int rate, float perTick)
    {
        var world = Caught(Weapon(Disruptor), Terrain(new TerrainRule(EnergyRate: rate), (_, _) => true));
        var energy = world.Player.Energy;
        TestWorld.Tick(world, 240);
        Assert.Equal(energy + 240 * perTick, world.Player.Energy, 0.05f);
        world.Tick(default);
        Assert.Equal(energy + 241 * perTick + 1, world.Player.Energy, 0.05f);
    }

    [Fact]
    public void TheBoostStillCostsEnergyWhileRechargeIsOff_AndCannotEngageWhileThrustIs()
    {
        var hyper = new ShipHyper { ForwardThrust = 24000, ReverseThrust = 24000, MaximumSpeed = 500, EnergyPerSecond = 120, RechargeWhileEngaged = true };
        var boost = new ShipInput(-1, 0, false, Hyper: true);
        var world = Caught(Weapon(Disruptor), ship: Ship(hyper: hyper));
        var energy = world.Player.Energy;
        TestWorld.Tick(world, 60, boost);
        Assert.True(world.Player.IsHyperEngaged);
        Assert.Equal(energy - 120, world.Player.Energy, 0.05f);

        var still = Caught(Weapon(Disabler), ship: Ship(recharge: 0, hyper: hyper));
        energy = still.Player.Energy;
        TestWorld.Tick(still, 180, boost);
        Assert.Equal((false, energy, Vector2.Zero), (still.Player.IsHyperEngaged, still.Player.Energy, still.Player.Velocity));
        still.Tick(boost);
        Assert.True(still.Player.IsHyperEngaged);
    }

    [Fact]
    public void NoSlotFiresWhileFireIsOff_AndNoAmmunitionOrClipIsUsed()
    {
        // No store weapon stops fire (only the two stun mines do), so the fixture gives the BioPulse Bomb a fire time of 1 s.
        var bomb = Weapon(BioPulse);
        bomb = bomb with { CooldownSeconds = 0.1f, Disables = bomb.Disables! with { FireSeconds = 1 } };
        var pod = Weapon(RocketPod);
        var rocket = Weapon(TachyonRocket);
        var cargo = new Dictionary<string, int> { [pod.Ammo!.ItemId] = 20, [rocket.Ammo!.ItemId] = 10 };
        var world = Caught(bomb, gun: pod, cargo: cargo);
        world.ApplyPlayerMissile(rocket);
        var energy = world.Player.Energy;
        var all = new ShipInput(0, 0, true, Bomb: true, Missile: true);
        TestWorld.Tick(world, 30, all);
        Assert.Equal(energy, world.Player.Energy); // recharge is off for these 30 ticks, so a shot would show
        TestWorld.Tick(world, 30, all);
        Assert.Equal(1, world.ShotsFired);
        Assert.Empty(world.Projectiles);
        Assert.Equal((20, 10), (world.Cargo.Quantity(pod.Ammo.ItemId), world.Cargo.Quantity(rocket.Ammo.ItemId)));
        world.Tick(all);
        Assert.Equal(4, world.ShotsFired); // gun, bomb and missile on the exact tick
        // The clip was still full: three rockets leave before the first wait.
        world.ApplyPlayerBomb(null);
        world.ApplyPlayerMissile(null);
        TestWorld.Tick(world, 119, new ShipInput(0, 0, true));
        Assert.Equal(20 - pod.Clip!.Shots * pod.Ammo.PerShot, world.Cargo.Quantity(pod.Ammo.ItemId));
    }

    [Fact]
    public void ATurnStopHoldsTheHeadingForExactlyItsTime()
    {
        var bomb = Weapon(Disabler);
        var world = Caught(bomb with { Disables = new WeaponDisable(64, 0, 0, 0, 1) });
        TestWorld.Tick(world, 60, new ShipInput(0, 1, false));
        Assert.Equal(0, world.Player.Heading);
        world.Tick(new ShipInput(0, 1, false));
        Assert.NotEqual(0, world.Player.Heading);
    }

    [Fact]
    public void AnUpgradeOrARebuiltWorldKeepsThePlayersSystemsOff_AndATargetStartsWithAllOn()
    {
        var target = Target("t", 280, 200);
        var world = World(Weapon(BioPulse), targets: target);
        FireAndExplode(world);
        var off = OffUntil(world.Player);
        Assert.NotEqual(AllOn, off);
        Assert.NotEqual(AllOn, OffUntil(world.Targets[0]));
        world.ApplyPlayerDefinition(Ship(recharge: 90));
        Assert.Equal(off, OffUntil(world.Player));
        var rebuilt = World(Weapon(BioPulse), targets: target);
        rebuilt.CarryTargetsFrom(world);
        Assert.Equal(world.Targets[0].Hull, rebuilt.Targets[0].Hull);
        Assert.Equal((AllOn, AllOn), (OffUntil(rebuilt.Player), OffUntil(rebuilt.Targets[0])));
        Assert.True(rebuilt.RestoreSector(world.CaptureSector()));
        Assert.Equal((off.Recharge - world.TickNumber, 0L, off.Thrust - world.TickNumber, 0L), OffUntil(rebuilt.Player));
    }

    [Fact]
    public void AResetOrRelaunchKeepsTheTicksLeftOfEverySystem_ButNotForADestroyedShip()
    {
        var world = Caught(Weapon(Disabler) with { Disables = new WeaponDisable(64, 1, 2, 3, 4) });
        TestWorld.Tick(world, 10, default);
        var off = OffUntil(world.Player);
        // Through the same JSON as the saved sector.
        SectorSnapshot Saved() => System.Text.Json.JsonSerializer.Deserialize<SectorSnapshot>(System.Text.Json.JsonSerializer.Serialize(world.CaptureSector()))!;
        var next = World(Weapon(Disabler));
        Assert.True(next.RestoreSector(Saved()));
        var gone = world.TickNumber - next.TickNumber;
        Assert.Equal((off.Recharge - gone, off.Fire - gone, off.Thrust - gone, off.Turn - gone), OffUntil(next.Player));
        Assert.All(new[] { off.Recharge, off.Fire, off.Thrust, off.Turn }, until => Assert.True(until > world.TickNumber));

        // Two hits of 60 on 100 hull: the first switches the systems off, the second destroys the ship while they still are.
        world = World(Weapon(Disabler) with { Damage = 60, ShieldDrain = null, CooldownSeconds = 0.1f, Blast = new WeaponBlast { HullRadius = 64, HullOuter = 60, HurtsOwner = true }, Disables = new WeaponDisable(64, 9, 0, 9, 9) },
            260, ship: Ship() with { Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0 } });
        FireAndExplode(world);
        Assert.NotNull(Saved().SystemsOff);
        FireAndExplode(world);
        Assert.True(world.Player.IsDestroyed && world.Player.RechargeOffUntil > world.TickNumber);
        Assert.Null(Saved().SystemsOff);
        var respawned = World(Weapon(Disabler));
        Assert.True(respawned.RestoreSector(Saved()));
        Assert.Equal(AllOn, OffUntil(respawned.Player));
    }

    [Fact]
    public void ASnapshotNamesNoSystemsWhenAllWork_AndAnOddOneCannotLockThem()
    {
        var world = World(Weapon(Disabler));
        Assert.Null(world.CaptureSector().SystemsOff);
        Assert.True(world.RestoreSector(world.CaptureSector() with { SystemsOff = new(long.MaxValue, long.MinValue, -1, 5) }));
        Assert.Equal((3600L, 0L, 0L, 5L), OffUntil(world.Player)); // at most a minute
    }

    [Fact]
    public void TheReplayHashSeesEverySwitchedOffSystem()
    {
        ulong Hash(WeaponDisable? off, bool afterHit)
        {
            var world = World(Weapon(Disabler) with { Disables = off }, 260);
            if (afterHit) FireAndExplode(world);
            else world.Tick(Bomb);
            return WorldStateHasher.Hash(world);
        }
        WeaponDisable?[] kinds = [null, new(64, 1, 0, 0, 0), new(64, 0, 1, 0, 0), new(64, 0, 0, 1, 0), new(64, 0, 0, 0, 1), new(64, 2, 0, 0, 0)];
        Assert.Single(kinds.Select(k => Hash(k, afterHit: false)).Distinct());
        Assert.Equal(kinds.Length, kinds.Select(k => Hash(k, afterHit: true)).Distinct().Count());
        Assert.Equal(Hash(kinds[1], true), Hash(kinds[1], true));
    }
}
