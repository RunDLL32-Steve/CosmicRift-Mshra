using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// The X-Laser (RT-F211, ITM 1069), a bomb-slot beam that flies through walls and rocks, over the shipped derived data. Positions,
/// targets, maps and wallets are NEW fixtures.
/// </summary>
public sealed class XLaserTests
{
    private const string XLaser = "1069", Plasma = "1004", PlasmaBomb = "1026", RefineryKit = "46";
    private const int LifeTicks = 210; // 3.5 s
    private const byte RepairDock = 9, StoreZone = 10;

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static readonly ShipRoster Roster = ShipRoster.FromJson(Data("ships", "roster.json"));
    private static WeaponDefinition Weapon(string id) => GameCatalog.WeaponFromJson(Data("weapons", Roster.Weapons.Single(w => w.WeaponId == id).Definition));

    private static readonly WeaponDefinition Laser = Weapon(XLaser);
    /// <summary>The same shot without the X-Laser's one special rule.</summary>
    private static readonly WeaponDefinition Blocked = Laser with { PassesThrough = null };
    private static readonly ShipInput FireBomb = new(0, 0, false, Bomb: true);
    private static readonly float Muzzle = new ShipDefinition().Radius + Laser.ProjectileRadius + 1;

    /// <summary>A ship at (200, 200), facing right unless told otherwise, with a Plasma Cannon and <paramref name="bomb"/>.</summary>
    private static WorldSimulation World(WeaponDefinition bomb, SectorMap? map = null, float energy = 5000, float heading = 0,
        AsteroidDefinition[]? rocks = null, bool structures = false, params TargetDefinition[] targets)
    {
        var ship = new ShipDefinition
        {
            Reactor = new ShipReactor { MaximumEnergy = energy, EnergyRegenerationPerSecond = 0 },
            Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = true },
        };
        var sector = new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = 200, Y = 200, Heading = heading }, Targets = targets, Asteroids = rocks ?? [] };
        var world = new WorldSimulation(TestWorld.Catalog(ship, Weapon(Plasma), sector), Station.CreateCargoCatalog(4_000_000),
            structures ? new Dictionary<string, int> { [RefineryKit] = 1 } : null, map: map, structures: structures ? Station.PlayerStructures : null) { PilotId = "x-laser-pilot" };
        world.ApplyPlayerBomb(bomb);
        return world;
    }

    private static TargetDefinition Target(string id, float x, float y, float shield = 0) => new() { Id = id, X = x, Y = y, Radius = 20, Hull = 500, Shield = shield };

    /// <summary>A 100 x 100 tile map with the tile byte that <paramref name="tile"/> gives; terrain 9 is a Repair Dock and 10 a store zone, with Rogue's rules.</summary>
    private static SectorMap Map(Func<int, int, byte> tile)
    {
        var tiles = new byte[100 * 100];
        for (var i = 0; i < tiles.Length; i++) tiles[i] = tile(i % 100, i / 100);
        var rules = Enumerable.Repeat(TerrainRule.Open, SectorMap.TerrainCount).ToArray();
        rules[RepairDock] = new TerrainRule(Safety: true, DeleteLiveWeapons: false, EnergyRate: -2000);
        rules[StoreZone] = new TerrainRule(Safety: true, DeleteLiveWeapons: true, EnergyRate: -2000);
        return new SectorMap(100, 100, tiles, Enumerable.Repeat(720, 16).ToArray(), terrainRules: rules);
    }

    private static SectorMap Columns(int from, int to, byte tile) => Map((x, _) => x >= from && x <= to ? tile : (byte)0);

    /// <summary>Fires once and runs until the shot is gone; returns the ticks it flew.</summary>
    private static int Shoot(WorldSimulation world)
    {
        world.Tick(FireBomb);
        Assert.Equal(1, world.ShotsFired);
        var ticks = 1;
        for (; world.Projectiles.Count > 0; ticks++)
        {
            Assert.True(ticks < LifeTicks, "The shot outlived its 3.5 seconds.");
            world.Tick(default);
        }
        return ticks;
    }

    // ---- The item row, the store and the slot --------------------------------------------------------------------------

    [RequiresOriginalAssetsFact]
    public void TheDefinitionIsTheItemRow()
    {
        var item = OriginalItemCatalog.Load(OriginalAssets.Root!).ById(1069);
        int F(int field) => item.Record.Int(field).Value;
        Assert.Equal((141, "X-Laser", "Beam Weapons", ""), (item.RowNumber, item.Name, item.Category, item.Record.Value(5)));
        Assert.Contains("it can fire through intervening objects", item.Record.Value(6), StringComparison.Ordinal);
        Assert.Equal((10_000, 7_500, 6, 0), (F(8), F(15), F(20), F(31)));
        Assert.Equal((-550, 4000, -1, 350, 0, 2), (F(94), F(101), F(104), F(110), F(115), F(116)));
        Assert.All(Enumerable.Range(36, 16), f => Assert.Equal(550_000, F(f))); // the same energy on every terrain
        Assert.Equal((200, 50, 20_000, 0, 50, 750_000, 0), (F(54), F(159), F(160), F(161), F(171), F(172), F(173)));

        Assert.Equal((F(36) / 1000f, F(54) / 100f, F(101) / 10f, F(110) / 100f), (Laser.EnergyCost, Laser.CooldownSeconds, Laser.MuzzleVelocity, Laser.LifetimeSeconds));
        Assert.Equal((F(160) / 1000f, (float?)(F(172) / 1000f), (DamageType?)DamageType.Energy), (Laser.Damage, Laser.ShieldDrain, Laser.DamageType));
        Assert.Equal(new WeaponBlast { HullRadius = F(159), HullOuter = F(161), DrainRadius = F(171), DrainOuter = F(173), HurtsOwner = false }, Laser.Blast);
        var sold = Station.Weapons.Single(w => w.Id == XLaser);
        Assert.Equal((F(8), F(15), F(20)), (sold.Price, sold.Sell, sold.HeldCategory));
    }

    [Fact]
    public void TheShippedNumbersAndTheOneSpecialRule()
    {
        Assert.Equal((550f, 2f, 400f, 3.5f, 20f, 750f), (Laser.EnergyCost, Laser.CooldownSeconds, Laser.MuzzleVelocity, Laser.LifetimeSeconds, Laser.Damage, Laser.ShieldDrain!.Value));
        Assert.Equal(0.55f, Laser.InheritedVelocityShare!.Value, 0.0001f);
        Assert.True(Laser.InheritsShipVelocity);
        Assert.True(Laser.PassesThrough);
        Assert.Null(Laser.Bounces);
        Assert.Null(Laser.Ammo);
        Assert.Null(Laser.ArmSeconds);
        Assert.Null(Laser.ExplodesAtEnd);
        Assert.Null(Laser.Fragments);
        // No other weapon has it.
        Assert.Equal(XLaser, Assert.Single(Roster.Weapons, w => Weapon(w.WeaponId).PassesThrough == true).WeaponId);
    }

    [RequiresOriginalAssetsTheory]
    [InlineData(1073, 4, 2_000)] // Laser Cannon
    [InlineData(1040, 4, 4_000)] // HEL Cannon
    [InlineData(1043, 8, 6_000)] // Particle Beam
    public void ItDiffersFromTheGunSlotBeamsOnlyWhereTheRowsDo(int beamId, int beamProximity, int beamOuterDamage)
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        int F(int id, int field) => items.ById(id).Record.Int(field).Value;
        // Slot, second delay (its meaning is open), bounce count, proximity radius, lifetime, blast radii and outer values.
        int[] fields = [20, 55, 104, 108, 110, 159, 161, 171, 173];
        Assert.Equal([6, 150, -1, 24, 350, 50, 0, 50, 0], fields.Select(f => F(1069, f)));
        Assert.Equal([5, 25, 2, beamProximity, 550, 10, beamOuterDamage, 10, F(beamId, 172)], fields.Select(f => F(beamId, f)));
        // Inherited speed, muzzle velocity, bounce speed, arm time, damage mode and explode item are the same.
        Assert.All(new[] { 94, 101, 103, 115, 116, 142 }, f => Assert.Equal(F(beamId, f), F(1069, f)));

        var beam = Weapon(beamId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal((beam.InheritedVelocityShare, beam.MuzzleVelocity, beam.DamageType), (Laser.InheritedVelocityShare, Laser.MuzzleVelocity, Laser.DamageType));
        Assert.Equal((2, 5.5f), (beam.Bounces!.Value, beam.LifetimeSeconds));
        Assert.Null(beam.PassesThrough);
    }

    [Fact]
    public async Task EveryHullBuysItForTheBombSlotBesideItsGun_AndSellsItBack()
    {
        var sold = Station.Weapons.Single(w => w.Id == XLaser);
        Assert.Equal((10_000L, 7_500L, WeaponFitting.BombSlot), (sold.Price, sold.Sell!.Value, sold.HeldCategory));
        Assert.Empty(sold.StartsOn);
        Assert.Equal(Roster.Ships.Select(s => s.HullId).Order(StringComparer.Ordinal), sold.Hulls.Order(StringComparer.Ordinal));
        foreach (var hull in sold.Hulls)
        {
            var repo = new InMemoryProfileRepository();
            Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("gunner", 15_000, hull))).Status);
            var session = new StationProfileSession(repo, Station, hull, TestCargo.Capacity);
            Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
            var gun = session.FittedWeapon(WeaponFitting.GunSlot)?.Id;
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(PlasmaBomb, Station.X, Station.Y)).Status);
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(XLaser, Station.X, Station.Y)).Status);
            Assert.Equal(0, session.Profile!.Wallet);
            Assert.Equal((gun, XLaser), (session.FittedWeapon(WeaponFitting.GunSlot)?.Id, session.FittedWeapon(WeaponFitting.BombSlot)!.Id));
            Assert.Equal(TransactionStatus.Applied, (await session.SellUpgradeAsync(XLaser, Station.X, Station.Y)).Status);
            Assert.Equal((7_500L, PlasmaBomb), (session.Profile!.Wallet, session.FittedWeapon(WeaponFitting.BombSlot)!.Id));
        }
    }

    [Fact]
    public void AShotCosts550EnergyAndTwoSeconds_BesideTheGun()
    {
        var world = World(Laser);
        world.Tick(FireBomb with { Fire = true });
        Assert.Equal(new[] { Plasma, XLaser }, world.Projectiles.Select(p => p.WeaponId));
        Assert.Equal(5000 - 550 - Weapon(Plasma).EnergyCost, world.Player.Energy);
        TestWorld.Tick(world, 119, FireBomb);
        Assert.Equal(2, world.ShotsFired);
        world.Tick(FireBomb);
        Assert.Equal(3, world.ShotsFired);

        var weak = World(Laser, energy: 549);
        weak.Tick(FireBomb);
        Assert.Equal((0L, 549f), (weak.ShotsFired, weak.Player.Energy));
        var just = World(Laser, energy: 550);
        just.Tick(FireBomb);
        Assert.Equal((1L, 0f), (just.ShotsFired, just.Player.Energy));
    }

    // ---- Flight ----------------------------------------------------------------------------------------------------------

    [Fact]
    public void ItLeavesAt400_AndKeeps55PercentOfTheShipsVelocity()
    {
        var still = World(Laser);
        still.Tick(FireBomb);
        TestWorld.Near(new Vector2(400, 0), Assert.Single(still.Projectiles).Velocity);

        var world = World(Laser);
        TestWorld.Tick(world, 60, new ShipInput(1, 0, false));
        TestWorld.Tick(world, 20, new ShipInput(0, 1, false)); // turn away from the course
        world.Tick(FireBomb);
        var ship = world.Player;
        Assert.True(ship.Velocity.Length() > 10);
        var nose = new Vector2(MathF.Cos(ship.Heading), MathF.Sin(ship.Heading));
        TestWorld.Near(nose * 400 + ship.Velocity * 0.55f, Assert.Single(world.Projectiles).Velocity, 0.01f);
    }

    [Fact]
    public void ItVanishesAfterThreeAndAHalfSeconds_WithoutABlast()
    {
        // 1,400 px from the muzzle, with a ship's edge 20 px beside that point.
        var world = World(Laser, targets: Target("near", 200 + Muzzle + 1400, 240));
        Assert.Equal(LifeTicks, Shoot(world));
        Assert.Equal(500, world.Targets[0].Hull);
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(20, 45)] // solid rock 26 tiles deep
    public void ItPassesWallsUnweakened_AndAnOrdinaryShotDoesNot(int from, int to)
    {
        var map = Columns(from, to, SectorMap.BlockedBit);
        var target = Target("behind", 900, 200);
        var world = World(Laser, map, targets: target);
        var open = World(Laser, targets: target);
        Assert.Equal(Shoot(open), Shoot(world)); // no delay either
        Assert.Equal((480f, 480f), (open.Targets[0].Hull, world.Targets[0].Hull));

        var stopped = World(Blocked, map, targets: target);
        Assert.True(Shoot(stopped) < 30);
        Assert.Equal(500, stopped.Targets[0].Hull);
    }

    [Fact]
    public void ItPassesRocksUnweakened_AndAnOrdinaryShotDoesNot()
    {
        AsteroidDefinition[] rocks = [new() { Id = "a", X = 400, Y = 200, Radius = 40 }, new() { Id = "b", X = 600, Y = 210, Radius = 60 }];
        var target = Target("behind", 900, 200);
        var world = World(Laser, rocks: rocks, targets: target);
        Shoot(world);
        Assert.Equal(480, world.Targets[0].Hull);
        var stopped = World(Blocked, rocks: rocks, targets: target);
        Shoot(stopped);
        Assert.Equal(500, stopped.Targets[0].Hull);
    }

    [Fact]
    public void AWallDoesNotSetOffItsBlast()
    {
        // The ship stands beside the place where the shot enters the wall; an ordinary shot goes off there.
        var map = Columns(25, 25, SectorMap.BlockedBit);
        var beside = Target("beside", 400, 240);
        var world = World(Laser, map, targets: beside);
        Shoot(world);
        Assert.Equal(500, world.Targets[0].Hull);
        var ordinary = World(Blocked, map, targets: beside);
        Shoot(ordinary);
        Assert.InRange(ordinary.Targets[0].Hull, 480, 499);
    }

    [Fact]
    public void AWallAtTheShipsOwnPositionDoesNotStopIt()
    {
        // Tiles 11 to 16 reach past the muzzle on both sides of the ship.
        var map = Columns(11, 16, SectorMap.BlockedBit);
        var target = Target("t", 600, 200);
        var world = World(Laser, map, targets: target);
        Assert.True(map.IsBlocked(world.Player.Position));
        Assert.True(map.IsBlocked(world.Player.Position + new Vector2(Muzzle, 0)));
        Shoot(world);
        Assert.Equal(480, world.Targets[0].Hull);
        var stopped = World(Blocked, map, targets: target);
        Assert.Equal(1, Shoot(stopped));
        Assert.Equal(500, stopped.Targets[0].Hull);
    }

    [Theory]
    [InlineData(20, 19)] // the two tiles beside the corner at (320, 320)
    [InlineData(20, 20)] // the tile across it
    public void ItCrossesTheCornersOfWallsOnADiagonalPath(int x, int y)
    {
        var map = Map((tx, ty) => (tx, ty) == (x, y) || (tx, ty) == (y, x) ? SectorMap.BlockedBit : (byte)0);
        var target = Target("behind", 500, 500);
        var world = World(Laser, map, heading: MathF.PI / 4, targets: target);
        Shoot(world);
        Assert.Equal(480, world.Targets[0].Hull);
        var stopped = World(Blocked, map, heading: MathF.PI / 4, targets: target);
        Shoot(stopped);
        Assert.Equal(500, stopped.Targets[0].Hull);
    }

    [Fact]
    public void ItCrossesAMazeOfWallsInEveryDirection()
    {
        var map = Map((x, y) => (x + y) % 2 == 0 ? SectorMap.BlockedBit : (byte)0);
        for (var degrees = 0; degrees < 360; degrees += 15)
            Assert.Equal(LifeTicks, Shoot(World(Laser, map, heading: degrees * MathF.PI / 180)));
    }

    [Fact]
    public void ItLeavesTheMapSafely_AndStillEndsOnTime()
    {
        foreach (var heading in new[] { MathF.PI, -MathF.PI / 2, -3 * MathF.PI / 4 }) // left, up and through the corner of the map
        {
            var map = Map((_, _) => 0);
            var world = World(Laser, map, heading: heading);
            world.Tick(FireBomb);
            TestWorld.Tick(world, 120);
            var shot = Assert.Single(world.Projectiles).Position;
            Assert.True(shot.X < 0 || shot.Y < 0);
            Assert.True(map.IsBlocked(shot));
            TestWorld.Tick(world, LifeTicks - 122);
            Assert.Single(world.Projectiles);
            world.Tick(default);
            Assert.Empty(world.Projectiles);
            // An ordinary shot ends at the edge.
            Assert.True(Shoot(World(Blocked, map, heading: heading)) < 60);
        }
    }

    // ---- Safe zones ------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(StoreZone)]
    [InlineData((byte)(StoreZone | SectorMap.BlockedBit))] // a wall that belongs to the zone
    public void ATerrainThatDeletesShotsEndsIt(byte tile)
    {
        // The zone begins behind a wall and is one tile wide, thinner than one could hope to skip.
        var map = Map((x, _) => x == 25 ? SectorMap.BlockedBit : x == 30 ? tile : (byte)0);
        var world = World(Laser, map, targets: Target("beyond", 900, 200));
        var ticks = Shoot(world);
        Assert.InRange(ticks * 400f / 60, 480 - 200 - Muzzle, 480 - 200 - Muzzle + 7);
        Assert.Equal(500, world.Targets[0].Hull);
    }

    [Fact]
    public void ADeletingTerrainAcrossACornerEndsItToo()
    {
        var map = Map((x, y) => (x, y) == (20, 20) ? StoreZone : (byte)0);
        var world = World(Laser, map, heading: MathF.PI / 4, targets: Target("beyond", 500, 500));
        Shoot(world);
        Assert.Equal(500, world.Targets[0].Hull);
    }

    [Fact]
    public void AShipInASafeZoneIsNotHit_AndTheShotFliesOn()
    {
        // A Repair Dock is safe but lets shots cross.
        var map = Columns(30, 40, RepairDock);
        var world = World(Laser, map, targets: [Target("docked", 560, 200), Target("beyond", 900, 200)]);
        Shoot(world);
        Assert.Equal((500f, 480f), (world.Targets[0].Hull, world.Targets[1].Hull));
    }

    [Fact]
    public void ItsBlastDoesNotReachIntoASafeZone()
    {
        // The shot strikes the first ship at x = 577; the second is 25 px from there, inside a dock.
        TargetDefinition[] targets = [Target("struck", 600, 200), Target("docked", 577, 245)];
        var world = World(Laser, Map((_, y) => y >= 15 ? RepairDock : (byte)0), targets: targets);
        Shoot(world);
        Assert.Equal((480f, 500f), (world.Targets[0].Hull, world.Targets[1].Hull));
    }

    [Fact]
    public void ItCannotBeFiredFromASafeZone()
    {
        var world = World(Laser, Columns(0, 20, RepairDock));
        world.Tick(FireBomb);
        Assert.Equal((0L, 1L), (world.ShotsFired, (long)world.ShotsRefusedInSafeZone));
        Assert.Empty(world.Projectiles);
    }

    // ---- What it hits ----------------------------------------------------------------------------------------------------

    [Fact]
    public void ItEndsOnTheFirstShip_AndItsBlastFallsOffOver50Pixels()
    {
        // The shot stops at x = 600 - 20 - 3 = 577.
        var world = World(Laser, targets:
        [
            Target("struck", 600, 200), Target("half", 577, 245), Target("outside", 577, 129), Target("second", 800, 200), Target("shielded", 577, 155, shield: 600),
        ]);
        Shoot(world);
        Assert.Equal(480, world.Targets[0].Hull);
        Assert.Equal(490, world.Targets[1].Hull, 0.01f);  // 25 of 50 px from its edge
        Assert.Equal(500, world.Targets[2].Hull);         // 51 px from its edge
        Assert.Equal(500, world.Targets[3].Hull);         // behind the first
        Assert.Equal((225f, 500f), (MathF.Round(world.Targets[4].Shield), world.Targets[4].Hull)); // half of 750
        Assert.All(new[] { world.Targets[0], world.Targets[1], world.Targets[4] }, t => Assert.Equal(XLaser, t.LastDamageWeaponId));
    }

    [Fact]
    public void AStruckShieldLoses750_AndTheHullIsWhole()
    {
        var world = World(Laser, targets: Target("t", 600, 200, shield: 1000));
        Shoot(world);
        Assert.Equal((250f, 500f), (world.Targets[0].Shield, world.Targets[0].Hull));
    }

    [Fact]
    public void ItsBlastSparesTheShipThatFired()
    {
        var target = Target("close", 200 + Muzzle + 25, 200);
        var world = World(Laser, targets: target);
        Assert.Equal(1, Shoot(world));
        Assert.Equal((480f, 100f, 5000f - 550), (world.Targets[0].Hull, world.Player.Hull, world.Player.Energy));
        // The ship is well inside the blast: without the target filter it would have been drained.
        var unfiltered = World(Laser with { Blast = Laser.Blast! with { HurtsOwner = true } }, targets: target);
        Shoot(unfiltered);
        Assert.True(unfiltered.Player.Energy < 5000 - 550);
    }

    [Theory]
    [InlineData(1, 20, 0)]   // an enemy's: the shot ends on it, behind the wall
    [InlineData(0, 0, 20)]   // the pilot's own team's: the shot flies on to the ship beyond
    public void ItEndsOnAnEnemyStructureBehindAWall_AndFliesThroughAFriendlyOne(int pilotsTeam, float structureLoss, float targetLoss)
    {
        var world = World(Laser, Columns(25, 25, SectorMap.BlockedBit), structures: true, targets: Target("beyond", 1100, 200));
        var structure = BuildRefinery(world, 700, pilotsTeam);
        var full = structure.Hull;
        world.Tick(FireBomb);
        for (var i = 0; i < LifeTicks && world.Projectiles.Count > 0 && structure.Hull == full; i++) world.Tick(default);
        Assert.Empty(world.Projectiles);
        Assert.Equal((full - structureLoss, 500 - targetLoss), (structure.Hull, world.Targets[0].Hull));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void ItsBlastHurtsAnEnemyStructure_AndSparesAFriendlyOne(int pilotsTeam)
    {
        var world = World(Laser, structures: true, targets: Target("struck", 700, 200));
        // The shot strikes at (677, 200); the structure's edge is 25 px below that.
        var structure = BuildRefinery(world, 677, pilotsTeam, 225 + Station.PlayerStructures.Single(s => s.Kind.VehicleId == "412").Kind.Radius);
        var full = structure.Hull;
        world.Tick(FireBomb);
        for (var i = 0; i < LifeTicks && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Equal(480, world.Targets[0].Hull);
        Assert.Equal(pilotsTeam == 0 ? full : full - 10, structure.Hull, 0.01f);
    }

    /// <summary>Team 0 builds an unarmed Micro Refinery at a position; the pilot then goes back to (200, 200) and joins a team.</summary>
    private static DefenseSatelliteState BuildRefinery(WorldSimulation world, float x, int pilotsTeam, float y = 200)
    {
        world.PlayerTeam = 0;
        Assert.True(world.RestorePlayer(new Vector2(x, y), 0, 100));
        TestWorld.Tick(world, 30);
        Assert.True(world.BuildStructure(RefineryKit).Succeeded);
        Assert.True(world.RestorePlayer(new Vector2(200, 200), 0, 100));
        world.PlayerTeam = pilotsTeam;
        return Assert.Single(world.BuiltStructures);
    }
}
