using System.Globalization;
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
/// The Disruptor Mine (ITM id 1001) and the Shard Mine (id 1056, ten of 1057 Shard Piece), over the shipped station data and the
/// original rows. Positions, ships and maps are NEW fixtures.
/// </summary>
public sealed class EffectMineTests
{
    private const string Disruptor = "1001", Shard = "1056", Piece = "1057", Plasma = "102", Rival = "rival";

    private static readonly StationDefinition Station = StationDefinition.FromJson(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static readonly ShipInput Lay = new(0, 0, false, LayMine: true);

    private static StationMunition Sold(string id) => Station.Munitions.Single(m => m.Id == id);
    private static MineDefinition Mine(string id) => Sold(id).Mine;
    private static TargetDefinition Target(string id, float x, float y, float hull = 500) => new() { Id = id, X = x, Y = y, Radius = 20, Hull = hull, Shield = 0 };

    private static WorldSimulation World(IReadOnlyDictionary<string, int>? hold = null, Vector2 spawn = default, SectorMap? map = null, params TargetDefinition[] targets)
    {
        var ship = new ShipDefinition
        {
            Radius = 20,
            Reactor = new ShipReactor { MaximumEnergy = 5000, EnergyRegenerationPerSecond = 60 },
            Defense = new ShipDefense { MaximumHull = 100, MaximumShield = 0, EnergyShield = true },
        };
        var sector = new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = spawn.X, Y = spawn.Y, Heading = 0 }, Targets = targets };
        return new WorldSimulation(TestWorld.Catalog(ship, sector: sector), Station.CreateCargoCatalog(100_000), hold, map: map, playerMines: [Mine(Shard), Mine(Disruptor)]);
    }

    private static Dictionary<string, int> Hold(string id, int count = 1) => new() { [id] = count };

    /// <summary>The same world with one mine of another pilot's lying in it, put there through a saved sector.</summary>
    private static WorldSimulation WithRivalMine(Func<WorldSimulation> create, string mineId, Vector2 at)
    {
        var world = create();
        Assert.True(world.RestoreSector(create().CaptureSector() with { Mines = [new MineSnapshot(7, Rival, mineId, at.X, at.Y, 0)] }));
        Assert.Single(world.Mines);
        return world;
    }

    /// <summary>The courses the ten pieces of a world's first burst take (they depend only on the pieces' ids, 1 to 10).</summary>
    private static Vector2[] FirstBurstCourses()
    {
        var world = World(Hold(Shard), targets: Target("trigger", 60, 0));
        world.Tick(Lay);
        Assert.Equal(Enumerable.Range(1, 10).Select(i => (long)i), world.Projectiles.Select(p => p.Id));
        return world.Projectiles.Select(p => Vector2.Normalize(p.Velocity)).ToArray();
    }

    /// <summary>An open square room of 20 x 20 tiles with walls round it, inside a 40 x 40 map.</summary>
    private static SectorMap Room()
    {
        var tiles = new byte[40 * 40];
        for (var y = 0; y < 40; y++)
            for (var x = 0; x < 40; x++)
                if (x < 10 || y < 10 || x >= 30 || y >= 30) tiles[y * 40 + x] = SectorMap.BlockedBit;
        return new SectorMap(40, 40, tiles, Enumerable.Repeat(720, 16).ToArray());
    }

    private static readonly Vector2 RoomCentre = new(20 * SectorMap.TileSize, 20 * SectorMap.TileSize);

    [RequiresOriginalAssetsTheory]
    [InlineData(Disruptor, 45, 56, 100, DamageType.Energy, 159, 4)]
    [InlineData(Shard, 50, 78, 150, DamageType.Explosive, 155, 1.25f)]
    public void TheMinesCarryTheNumbersOfTheirItemRows(string id, int price, int trigger, int blast, DamageType type, int damageField, float delay)
    {
        var r = OriginalItemCatalog.Load(OriginalAssets.Root!).ById(int.Parse(id, CultureInfo.InvariantCulture)).Record;
        int F(int field) => r.Int(field).Value;
        // The row itself, so that a wrong field index cannot agree with a wrong number.
        Assert.Equal((price, price, -10, 7), (F(8), F(15), F(13), F(20)));
        Assert.Equal((trigger, 6000, 0, 8, 3), (F(108), F(110), F(115), F(130), F(131)));
        Assert.Equal((blast, 20000, 5000), (F(damageField), F(damageField + 1), F(damageField + 2)));
        Assert.Equal((blast, 750000, 0), (F(171), F(172), F(173)));
        Assert.Equal((int)(delay * 100), F(54));

        var sold = Sold(id);
        var m = sold.Mine;
        Assert.Equal(((long)F(8), (long)F(15), 10, 0L), (sold.Buy, sold.Sell, sold.MaxCarried, sold.UnitWeight));
        Assert.Equal(((float)trigger, (float)blast, 750f, 0f, 20f, 5f), (m.ProximityRadius, m.BlastRadius, m.ShieldDrainInner, m.ShieldDrainOuter, m.DamageInner, m.DamageOuter));
        Assert.Equal((type, 0f, 60f, delay, 3, 8), (m.DamageType!.Value, m.ArmSeconds, m.LifetimeSeconds, m.DropIntervalSeconds, m.MaxLivePerPlayer, m.LiveCategory));
    }

    [RequiresOriginalAssetsFact]
    public void OnlyTheDisruptorSwitchesSystemsOff_AndOnlyTheShardMineBursts()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        Assert.Equal([100, 150, 150, 150, 150], Enumerable.Range(134, 5).Select(f => items.ById(1001).Record.Int(f).Value));
        Assert.Equal(3011, items.ById(1056).Record.Int(142).Value);
        Assert.Equal(new WeaponDisable(100, 1.5f, 1.5f, 1.5f, 1.5f), Mine(Disruptor).Disables);
        Assert.Equal([Disruptor], Station.Munitions.Where(m => m.Mine.Disables is not null).Select(m => m.Id));
        Assert.Equal([Shard], Station.Munitions.Where(m => m.Mine.Fragments is not null).Select(m => m.Id));

        var r = items.ById(1057).Record;
        int F(int field) => r.Int(field).Value;
        Assert.Equal((0, 359, 2000, 1000, 20), (F(97), F(98), F(101), F(103), F(104)));
        Assert.Equal((700, 20, 2, 10, 5000, 2000, 10, 320000, 320000), (F(110), F(115), F(116), F(155), F(156), F(157), F(171), F(172), F(173)));
        var shot = Assert.Single(Mine(Shard).Fragments!);
        var p = shot.Projectile;
        Assert.Equal((10, 0f, 0f, 0f, Piece), (shot.Count, shot.Right, shot.Forward, shot.AngleDegrees, p.Id));
        Assert.Equal((200f, 7f, 0.2f, 20, false), (p.MuzzleVelocity, p.LifetimeSeconds, p.ArmSeconds!.Value, p.Bounces!.Value, p.InheritsShipVelocity));
        Assert.Equal((5f, 320f, DamageType.Explosive, 0f), (p.Damage, p.ShieldDrain!.Value, p.DamageType!.Value, p.EnergyCost));
        Assert.Equal(new WeaponSpread(0, 359), p.Spread);
        Assert.Equal((10f, 2f, 10f, 320f, false), (p.Blast!.HullRadius, p.Blast.HullOuter, p.Blast.DrainRadius, p.Blast.DrainOuter, p.Blast.HurtsOwner));

        // The Concussion Mine pushes with an unknown strength, so no store sells it.
        Assert.Equal("Concussion Mine", items.ById(1005).Name);
        Assert.DoesNotContain(Station.Munitions, m => m.Id == "1005");
    }

    [Theory]
    [InlineData(Disruptor, 45, Shard)]
    [InlineData(Shard, 50, Disruptor)]
    public async Task APilotCarriesTenOfOneKind_AndSellsThemForWhatTheyCost(string id, long price, string other)
    {
        var session = new StationProfileSession(new InMemoryProfileRepository(), Station, "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("effect-mines")).Succeeded);
        var trade = Station.Trades.OrderByDescending(t => t.CreditsPerUnit).First();
        var post = Station.SitesOffering(SiteServices.Trade)[0];
        await session.GrantPickupAsync("w0", new CargoPickup(0, "p", trade.InputItemId, 10, 0));
        await session.SellAsync(trade.InputItemId, 10, post.X, post.Y);
        var wallet = session.Profile!.Wallet;
        Assert.True(wallet >= 11 * price);

        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(id, 10, Station.X, Station.Y)).Status);
        Assert.Equal(wallet - 10 * price, session.Profile!.Wallet);
        Assert.Equal(RejectionReason.CargoCapacityExceeded, (await session.BuyMunitionAsync(id, 1, Station.X, Station.Y)).Reason);
        Assert.Equal(RejectionReason.UpgradeSlotHeld, (await session.BuyMunitionAsync(other, 1, Station.X, Station.Y)).Reason);
        Assert.Equal(TransactionStatus.Applied, (await session.SellMunitionAsync(id, 10, Station.X, Station.Y)).Status);
        Assert.Equal(wallet, session.Profile!.Wallet);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(other, 1, Station.X, Station.Y)).Status);
    }

    [RequiresOriginalAssetsFact]
    public void TheOriginalSettingsAllowOneKindOfMine()
    {
        var held = File.ReadLines(Path.Combine(OriginalAssets.Root!, "CFG", "rogue.cfg")).Select(l => l.Trim())
            .SkipWhile(l => l != "[HeldCategory]").Skip(1).TakeWhile(l => !l.StartsWith('['));
        Assert.Contains("Limit7=1", held);
    }

    [Theory]
    [InlineData(Disruptor, 240)]
    [InlineData(Shard, 75)]
    public void TheNextMineWaitsForTheLayDelay(string id, int ticks)
    {
        var world = World(Hold(id, 10));
        TestWorld.Tick(world, ticks, Lay);
        Assert.Single(world.Mines);
        world.Tick(Lay);
        Assert.Equal(2, world.Mines.Count);
    }

    [Fact]
    public void BothKindsShareTheThreeMinesAPilotMayHaveInSpace()
    {
        var world = World(new Dictionary<string, int> { [Shard] = 2, [Disruptor] = 5 });
        TestWorld.Tick(world, 1500, Lay);
        Assert.Equal([Shard, Shard, Disruptor], world.Mines.Select(m => m.Definition.Id));
        Assert.Equal(4, world.Cargo.Quantity(Disruptor));
    }

    [Theory]
    [InlineData(Disruptor, 56, 100)]
    [InlineData(Shard, 78, 150)]
    public void AShipSetsTheMineOffAtItsTriggerRadius_AndTheBlastReachesItsBlastRadius(string id, float trigger, float blast)
    {
        var quiet = World(Hold(id), targets: Target("t", trigger + 21, 0));
        TestWorld.Tick(quiet, 60, Lay);
        Assert.Empty(quiet.Detonations);

        var at = trigger + 19;
        var world = World(Hold(id), targets: [Target("t", at, 0), Target("in", 0, blast - 1), Target("out", 0, -blast - 1)]);
        world.Tick(Lay);
        Assert.Equal(["t", "in"], Assert.Single(world.Detonations).ShipsHit);
        Assert.Equal(500 - (20 - 15 * at / blast), world.Targets[0].Hull, 0.001f);
        Assert.Equal(500, world.Targets[2].Hull);
        Assert.Equal((100f, 5000f), (world.Player.Hull, world.Player.Energy));
    }

    [Fact]
    public void ADisruptorReachesShipsWhoseEdgeIsWithinAHundredPixels()
    {
        // The hull damage needs the ship's centre inside the blast, the stopped systems only its edge.
        var world = World(Hold(Disruptor), targets: [Target("trigger", 60, 0), Target("edge", 0, 119), Target("beyond", 0, -121)]);
        world.Tick(Lay);
        Assert.Equal(["trigger"], Assert.Single(world.Detonations).ShipsHit);
        Assert.Equal([true, true, false], world.Targets.Select(t => t.FireOffUntil > 0));
        Assert.Equal(500, world.Targets[1].Hull);
        Assert.Equal((0L, 0L, 0L, 0L), (world.Player.RechargeOffUntil, world.Player.FireOffUntil, world.Player.ThrustOffUntil, world.Player.TurnOffUntil));
    }

    [Fact]
    public void ADisruptedShipCannotThrustTurnFireOrLayMinesForNinetyTicks()
    {
        var world = WithRivalMine(() => World(Hold(Shard, 5)), Disruptor, new Vector2(60, 0));
        world.Tick(default);
        Assert.Equal(WorldSimulation.PlayerShipId, Assert.Single(world.Detonations).TriggeredByShipId);
        var all = new ShipInput(1, 1, true, LayMine: true);
        TestWorld.Tick(world, 90, all); // 1.5 s
        Assert.Equal((Vector2.Zero, 0f, 0L, 0L), (world.Player.Velocity, world.Player.Heading, (long)world.ShotsFired, world.MinesLaid));
        world.Tick(all);
        Assert.NotEqual(Vector2.Zero, world.Player.Velocity);
        Assert.NotEqual(0, world.Player.Heading);
        Assert.Equal((1L, 1L), ((long)world.ShotsFired, world.MinesLaid));
    }

    [Fact]
    public void ADisruptedShipDoesNotRechargeForNinetyTicks()
    {
        var world = WithRivalMine(() => World(), Disruptor, new Vector2(60, 0));
        world.Tick(default);
        Assert.Equal(5000 - 300, world.Player.Energy, 0.01f); // 750 falling to 0 over 100 pixels
        var drained = world.Player.Energy;
        TestWorld.Tick(world, 90);
        Assert.Equal(drained, world.Player.Energy);
        world.Tick(default);
        Assert.True(world.Player.Energy > drained);
    }

    [Fact]
    public void ThePiecesFlyOutAllRoundTheSameWayEveryTime()
    {
        var courses = FirstBurstCourses();
        Assert.Equal(courses, FirstBurstCourses());
        var angles = courses.Select(c => (MathF.Atan2(c.Y, c.X) * 180 / MathF.PI + 360) % 360).Order().ToArray();
        Assert.Equal(10, angles.Distinct().Count());
        // No half of the circle is left empty.
        Assert.True(angles.Zip(angles.Skip(1).Append(angles[0] + 360), (a, b) => b - a).Max() < 180, string.Join(", ", angles));

        var world = World(Hold(Shard), targets: Target("trigger", 60, 0));
        world.Tick(Lay);
        Assert.All(world.Projectiles, p => Assert.Equal((Vector2.Zero, 0, WorldSimulation.PlayerShipId, Piece), (p.Position, p.AgeTicks, p.OwnerShipId, p.WeaponId)));
        Assert.All(world.Projectiles, p => Assert.Equal(200, p.Velocity.Length(), 0.01f));
        TestWorld.Tick(world, 30);
        Assert.Contains(world.Projectiles, p => MathF.Abs(p.Position.Length() - 100) < 0.1f);
    }

    [Fact]
    public void AReplayOfABurstAndADisruptionMatches()
    {
        static WorldSimulation Create() => WithRivalMine(() => World(new Dictionary<string, int> { [Shard] = 1, [Disruptor] = 2 },
            RoomCentre, Room(), Target("t", RoomCentre.X, RoomCentre.Y + 75)), Disruptor, RoomCentre + new Vector2(60, 0));
        var recorder = new SimulationRecorder(Create());
        for (var i = 0; i < 400; i++) recorder.Tick(new ShipInput(0, 0.2f, i % 40 == 0, LayMine: i % 30 == 0));
        Assert.Contains(recorder.World.Detonations, d => d.OwnerShipId == Rival);
        Assert.Contains(recorder.World.Projectiles, p => p.WeaponId == Piece);
        var replay = SimulationReplayer.Replay(Create, SimulationRecording.FromBytes(recorder.Finish().ToBytes()));
        Assert.True(replay.Matched);
        TestWorld.SameWorld(recorder.World, replay.World);
    }

    [Fact]
    public void APieceThatDestroysAShipIsAKillForThePilotWhoLaidTheMine()
    {
        // In the path of the first piece, outside the mine's own blast of 150 pixels, with just the hull one piece takes.
        var at = FirstBurstCourses()[0] * 250;
        var world = World(Hold(Shard), targets: [Target("trigger", 60, 0, hull: 5000), Target("weak", at.X, at.Y, hull: 5)]);
        world.Tick(Lay);
        Assert.Equal(["trigger"], Assert.Single(world.Detonations).ShipsHit);
        Assert.Empty(world.Kills);
        TestWorld.Tick(world, 90);
        var kill = Assert.Single(world.Kills);
        Assert.Equal(("weak", WorldSimulation.PlayerShipId), (kill.TargetId, kill.KillerShipId));
        Assert.Equal(Piece, world.Targets[1].LastDamageWeaponId);
    }

    [Fact]
    public void ThePiecesBounceOffWallsPastTheirOwner_AndVanishAfterSevenSeconds()
    {
        var world = World(Hold(Shard), RoomCentre, Room(), Target("trigger", RoomCentre.X + 60, RoomCentre.Y, hull: 5000));
        world.Tick(Lay);
        var struck = false;
        for (var i = 0; i < 419; i++)
        {
            world.Tick(default);
            struck |= world.Projectiles.Any(p => p.BouncesLeft < 20 && p.IsArmed && Vector2.Distance(p.Position, world.Player.Position) < 20);
        }
        Assert.True(struck); // pieces that had bounced went through the ship that laid the mine
        Assert.Contains(world.Projectiles, p => p.BouncesLeft < 20);
        Assert.Equal((100f, 5000f, null), (world.Player.Hull, world.Player.Energy, world.Player.LastDamageWeaponId));
        Assert.True(world.Targets[0].Hull < 5000 - 20);
        world.Tick(default); // 7 s = 420 ticks
        Assert.Empty(world.Projectiles);

        // The same burst of another pilot's mine does hurt the player.
        var rival = WithRivalMine(() => World(spawn: RoomCentre, map: Room()), Shard, RoomCentre + new Vector2(60, 0));
        TestWorld.Tick(rival, 421);
        Assert.Equal((Piece, Rival), (rival.Player.LastDamageWeaponId, rival.Player.LastDamagedByShipId));
    }

    [Theory]
    [InlineData(Disruptor)]
    [InlineData(Shard)]
    public void AMineThatRunsOutOfLifeVanishesWithoutItsEffect(string id)
    {
        var world = World(Hold(id), targets: Target("near", 110, 0)); // edge outside the trigger radius, inside the reach
        world.Tick(Lay);
        TestWorld.Tick(world, 3598); // 60 s = 3600 ticks, the first on the tick it was laid
        Assert.Single(world.Mines);
        world.Tick(default);
        Assert.Empty(world.Mines);
        Assert.Empty(world.Detonations);
        Assert.Empty(world.Projectiles);
        Assert.Equal((0L, 500f), (world.Targets[0].FireOffUntil, world.Targets[0].Hull));
    }

    [Theory]
    [InlineData(Disruptor)]
    [InlineData(Shard)]
    public void AMineThatWasSavedStillHasItsEffect(string id)
    {
        var before = World(Hold(id));
        before.Tick(Lay);
        TestWorld.Tick(before, 50);

        // The next world carries no mine, only knows the kinds, and now has a ship beside the mine.
        var after = World(targets: Target("t", 60, 0));
        var saved = before.CaptureSector();
        Assert.Equal((id, 51), (Assert.Single(saved.Mines!).MineId, saved.Mines![0].AgeTicks));
        Assert.True(after.RestoreSector(saved));
        after.Tick(default);
        Assert.Single(after.Detonations);
        Assert.Equal(id == Shard ? 10 : 0, after.Projectiles.Count);
        Assert.Equal(id == Disruptor, after.Targets[0].FireOffUntil == after.TickNumber + 91);
        Assert.Equal((0L, 100f), (after.Player.FireOffUntil, after.Player.Hull));
    }

    [Fact]
    public void AShipInASafeZoneIsSparedByTheBlastTheStopAndThePieces()
    {
        // A mine in the open whose first piece flies straight at a ship 70 pixels away, just inside a safe zone.
        var map = TestWorld.RogueMap;
        var course = FirstBurstCourses()[0];
        var (ship, mine) = Enumerable.Range(0, (int)(map.PixelWidth / 16)).SelectMany(x => Enumerable.Range(0, (int)(map.PixelHeight / 16))
                .Select(y => new Vector2(x * 16 + 8, y * 16 + 8))).Select(p => (Ship: p, Mine: p - course * 70))
            .First(p => map.IsSafeAt(p.Ship) && !map.IsSafeAt(p.Mine) && Enumerable.Range(0, 12).All(i => !map.IsBlocked(p.Mine + course * i * 10)));
        WorldSimulation Create(bool walls) => World(spawn: ship, map: walls ? map : null, targets: Target("t", mine.X, mine.Y));

        foreach (var id in new[] { Disruptor, Shard })
        {
            var world = WithRivalMine(() => Create(true), id, mine);
            Assert.True(world.PlayerInSafeZone);
            TestWorld.Tick(world, 60);
            Assert.Equal(["t"], Assert.Single(world.Detonations).ShipsHit);
            // The zone's own drain (200 energy a second, against the ship's recharge of 60) is all that it loses.
            var alone = Create(true);
            TestWorld.Tick(alone, 60);
            Assert.Equal(5000 - 140, alone.Player.Energy, 0.1f);
            Assert.Equal((100f, alone.Player.Energy, 0L, null), (world.Player.Hull, world.Player.Energy, world.Player.FireOffUntil, world.Player.LastDamageWeaponId));

            // The same places with no safe zone: the ship is hit.
            var open = WithRivalMine(() => Create(false), id, mine);
            TestWorld.Tick(open, 60);
            Assert.Equal(id == Shard ? Piece : Disruptor, open.Player.LastDamageWeaponId);
            Assert.Equal(id == Disruptor, open.Player.FireOffUntil > 0);
        }
    }

    [Theory]
    [InlineData(Disruptor)]
    [InlineData(Shard)]
    public void NeitherMineIsLaidInASafeZone(string id)
    {
        var map = TestWorld.RogueMap;
        var safe = Enumerable.Range(0, (int)(map.PixelWidth / 16)).SelectMany(x => Enumerable.Range(0, (int)(map.PixelHeight / 16)).Select(y => new Vector2(x * 16 + 8, y * 16 + 8)))
            .First(p => map.IsSafeAt(p) && !map.IsBlocked(p));
        var world = World(Hold(id), safe, map);
        TestWorld.Tick(world, 5, Lay);
        Assert.Empty(world.Mines);
        Assert.Equal(1, world.Cargo.Quantity(id));
    }

    [Fact]
    public void AMineWithABrokenEffectIsRefused()
    {
        var piece = Mine(Shard).Fragments![0];
        Assert.Throws<ArgumentException>(() => (Mine(Shard) with { Fragments = [piece with { Count = 0 }] }).Validate());
        Assert.ThrowsAny<ArgumentException>(() => (Mine(Disruptor) with { Disables = new WeaponDisable(0, 1, 1, 1, 1) }).Validate());
        Assert.ThrowsAny<ArgumentException>(() => (Mine(Disruptor) with { Disables = new WeaponDisable(100, 1, float.NaN, 1, 1) }).Validate());
    }
}
