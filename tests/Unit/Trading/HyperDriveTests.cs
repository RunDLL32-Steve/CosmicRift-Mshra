using System.Numerics;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F054 slice: HyperCore, Hyper Jump and Hyper Recall over the shipped derived station (data/stations/trading_outpost.json) and the
/// shipped Rogue map. Wallets granted below are NEW test fixtures; the delays and the energy reading are NEW (see <see cref="HyperDrive"/>).
/// </summary>
public sealed class HyperDriveTests
{
    private static readonly Vector2 DeepSpace = new(16528, 14560);

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static HashSet<string> Own(params string[] ids) => ids.ToHashSet(StringComparer.Ordinal);
    private static readonly string[] All = [WarpAbility.CoreId, WarpAbility.JumpId, WarpAbility.RecallId];

    /// <summary>A Rogue world with the ship at rest in open space and past the entry delay; energy full.</summary>
    private static WorldSimulation Flying(Vector2? at = null)
    {
        var world = new WorldSimulation(TestWorld.RogueCatalog(), map: TestWorld.RogueMap);
        Assert.True(world.RestorePlayer(at ?? DeepSpace, 0, world.Player.Definition.Defense.MaximumHull));
        TestWorld.Tick(world, 700); // past the 10 s entry delay
        Assert.Equal(world.Player.Definition.Reactor.MaximumEnergy, world.Player.Energy, 1);
        return world;
    }

    private static HyperDriveResult Use(WorldSimulation world, string id, HashSet<string>? owned = null, int team = 0, ulong seed = 1, StationDefinition? station = null) =>
        HyperDrive.Use(world, station ?? LoadStation(), owned ?? Own(All), id, TestWorld.RogueCatalog().Sector, team, new SeededWarpRandom(seed));

    [Fact]
    public void ShippedAbilities_AreTheOriginalFields()
    {
        var station = LoadStation();
        var jump = station.WarpAbilities.Single(a => a.Kind == WarpAbility.JumpKind);
        var recall = station.WarpAbilities.Single(a => a.Kind == WarpAbility.RecallKind);
        Assert.Equal(5, station.WarpAbilities.Count);
        Assert.Equal(("25", 0, 9, "2011", 1, 50, 1000), (jump.UpgradeId, jump.WarpMode, jump.WarpGroup, jump.RequiredItemId, jump.RequiredItemAmount, jump.FireDelay, jump.EntryFireDelay));
        Assert.Equal(("31", 6, 10), (recall.UpgradeId, recall.WarpMode, recall.WarpGroup));
        Assert.All(station.WarpAbilities, a => Assert.Equal(Enumerable.Repeat(-2, 16), a.EnergyCostTerrain));
        Assert.Equal(new[] { (5000L, "2011"), (5000L, "30"), (3500L, "29"), (3500L, "33"), (2500L, "25"), (2500L, "31") },
            new[] { WarpAbility.CoreId, WarpAbility.JumpId, WarpAbility.RecallId, WarpAbility.BeaconId, WarpAbility.ControlledId, WarpAbility.GateId }
                .Select(id => station.Upgrades.Single(u => u.Id == id)).Select(u => (u.Price, u.Id)).OrderByDescending(p => p.Item1).ThenBy(p => p.Item2, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task Store_SellsEachOnceAndKeepsThemAfterDestruction()
    {
        var station = LoadStation();
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("f054-pilot")).Succeeded);
        var trade = station.Trades.OrderByDescending(t => t.CreditsPerUnit).First();
        for (var round = 0; round < 5; round++)
        {
            var pile = new CargoPickup(0, "fixture", trade.InputItemId, 10, 0);
            Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync(Guid.NewGuid().ToString("N"), pile)).Status);
            var site = station.SitesOffering(SiteServices.Trade)[0];
            await session.SellAsync(trade.InputItemId, 10, site.X, site.Y);
        }
        var wallet = session.Profile!.Wallet;
        Assert.True(wallet >= 10000, $"fixture wallet {wallet}");
        foreach (var id in All) // Jump and Recall share held category 18 but are keys, so both can be owned
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(id, station.X, station.Y)).Status);
        Assert.Equal(wallet - 10000, session.Profile.Wallet);
        Assert.All(All, id => Assert.Contains(id, session.Profile.Upgrades));
        Assert.Equal(RejectionReason.UpgradeAlreadyOwned, (await session.BuyUpgradeAsync(WarpAbility.JumpId, station.X, station.Y)).Reason);
        Assert.Equal(wallet - 10000, session.Profile.Wallet);

        var destroyed = await session.RecordShipDestroyedAsync("world-1", 100);
        Assert.Equal(TransactionStatus.Applied, destroyed.Status);
        Assert.All(All, id => Assert.Contains(id, session.Profile.Upgrades));
    }

    [Fact]
    public void Abilities_HoldNoHeldCategorySlot_AndChangeNoShipStatistic()
    {
        var station = LoadStation();
        Assert.Equal(All.Order(StringComparer.Ordinal), UpgradeEffects.Active(station, All).Select(u => u.Id));
        var ship = new RogueTrader.GameData.ShipDefinition();
        Assert.Equal(ship, UpgradeEffects.Apply(ship, station, All));
    }

    [Fact]
    public void Jump_LandsInsideTheRandomHyperJumpBox_ForManySeeds()
    {
        var box = TestWorld.RogueMap.WarpFields.Single(f => f.WarpGroup == 9);
        Assert.Equal("RandomHyperJump", box.Name);
        var landings = new HashSet<Vector2>();
        for (ulong seed = 0; seed < 40; seed++)
        {
            var world = Flying();
            var result = Use(world, WarpAbility.JumpId, seed: seed);
            Assert.True(result.Succeeded, result.Message);
            Assert.InRange(result.To.X, box.X - box.Width / 2f, box.X + box.Width / 2f);
            Assert.InRange(result.To.Y, box.Y - box.Height / 2f, box.Y + box.Height / 2f);
            Assert.False(TestWorld.RogueMap.IsBlocked(result.To));
            Assert.Equal(result.To, world.Player.Position);
            landings.Add(result.To);
        }
        Assert.True(landings.Count > 1);
    }

    [Fact]
    public void Jump_IsDeterministicForTheSameSeed_AndKeepsVelocity()
    {
        var a = Flying();
        var b = Flying();
        Assert.Equal(Use(a, WarpAbility.JumpId, seed: 7).To, Use(b, WarpAbility.JumpId, seed: 7).To);
        Assert.NotEqual(Use(Flying(), WarpAbility.JumpId, seed: 8).To, Use(Flying(), WarpAbility.JumpId, seed: 9).To);
        var moving = Flying();
        TestWorld.Tick(moving, 30, new ShipInput(1, 0, false));
        var speed = moving.Player.Velocity;
        Assert.NotEqual(Vector2.Zero, speed);
        Assert.True(Use(moving, WarpAbility.JumpId).Succeeded);
        Assert.Equal(speed, moving.Player.Velocity); // ResetNone: the emulator's item warp keeps velocity
    }

    [Fact]
    public void Jump_ChargesTheFullEnergyOfTheTerrain_AndLeavesTheHullAlone()
    {
        var world = Flying();
        var hull = world.Player.Hull;
        var result = Use(world, WarpAbility.JumpId);
        Assert.Equal(world.Player.Definition.Reactor.MaximumEnergy, result.EnergyCharged, 1);
        Assert.Equal(0, world.Player.Energy, 1);
        Assert.Equal(hull, world.Player.Hull);
    }

    [Fact]
    public void EnergyCost_FollowsTheTerrainBlock()
    {
        var ability = new WarpAbility("25", WarpAbility.JumpKind, "Hyper Jump", 0, 9, "2011", 1, [0, 5000, -1, -2, 20000, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 50, 1000);
        Assert.Equal(0f, HyperDrive.EnergyCost(ability, 0, 1700));
        Assert.Equal(5f, HyperDrive.EnergyCost(ability, 1, 1700));
        Assert.Null(HyperDrive.EnergyCost(ability, 2, 1700));
        Assert.Equal(1700f, HyperDrive.EnergyCost(ability, 3, 1700));
        Assert.Equal(20f, HyperDrive.EnergyCost(ability, 4, 1700));
    }

    [Fact]
    public void ChargedPerTerrain_AndForbiddenTerrainIsRefused()
    {
        var map = TestWorld.RogueMap;
        var terrain = map.TerrainAt(DeepSpace);
        var costs = new int[16];
        costs[terrain] = 40000; // 40 energy where the ship is
        var cheap = new WarpAbility("25", WarpAbility.JumpKind, "Hyper Jump", 0, 9, "2011", 1, costs, 50, 1000);
        var station = new StationDefinition { StationId = "s", Name = "S", WarpAbilities = [cheap] };
        var world = Flying();
        var result = Use(world, "25", station: station);
        Assert.True(result.Succeeded, result.Message);
        Assert.Equal(40f, result.EnergyCharged, 3);

        costs[terrain] = -1;
        var barred = new StationDefinition { StationId = "s", Name = "S", WarpAbilities = [cheap with { EnergyCostTerrain = costs.ToArray() }] };
        var refused = Use(Flying(), "25", station: barred);
        Assert.Equal(HyperDriveRefusal.ForbiddenTerrain, refused.Refusal);

        var maximum = Flying().Player.Definition.Reactor.MaximumEnergy;
        StationDefinition Costing(int raw) { costs[terrain] = raw; return new StationDefinition { StationId = "s", Name = "S", WarpAbilities = [cheap with { EnergyCostTerrain = costs.ToArray() }] }; }
        // Above capacity (positive raw cost beyond the reactor), and just above it: refused with nothing changed.
        foreach (var raw in new[] { (int)(maximum * 1000) + 1000, 2_000_000 })
        {
            var tooPoor = Flying();
            var (at, energy, tick) = (tooPoor.Player.Position, tooPoor.Player.Energy, tooPoor.NextWarpTick);
            Assert.Equal(HyperDriveRefusal.NotEnoughEnergy, Use(tooPoor, "25", station: Costing(raw)).Refusal);
            Assert.Equal((at, energy, 0, tick), (tooPoor.Player.Position, tooPoor.Player.Energy, tooPoor.Warps, tooPoor.NextWarpTick));
        }
        // Exactly the capacity is payable by a full ship, and spends it all.
        var exact = Use(Flying(), "25", station: Costing((int)(maximum * 1000)));
        Assert.True(exact.Succeeded, exact.Message);
        Assert.Equal(maximum, exact.EnergyCharged, 2);
        // The -2 field still needs and spends the full reactor, and a ship short of full is refused unchanged.
        var full = Use(Flying(), "25", station: Costing(-2));
        Assert.True(full.Succeeded, full.Message);
        Assert.Equal(maximum, full.EnergyCharged, 1);
        var drained = Flying();
        Assert.True(Use(drained, "25", station: Costing(-2)).Succeeded);
        TestWorld.Tick(drained, 60);
        var (pos, left, warps, ready) = (drained.Player.Position, drained.Player.Energy, drained.Warps, drained.NextWarpTick);
        Assert.Equal(HyperDriveRefusal.NotEnoughEnergy, Use(drained, "25", station: Costing(-2)).Refusal);
        Assert.Equal((pos, left, warps, ready), (drained.Player.Position, drained.Player.Energy, drained.Warps, drained.NextWarpTick));
    }

    [Fact]
    public void MissingHyperCore_NotOwnedAndUnknown_AreRefusedWithoutAnyChange()
    {
        var world = Flying();
        var energy = world.Player.Energy;
        var at = world.Player.Position;
        Assert.Equal(HyperDriveRefusal.MissingCore, Use(world, WarpAbility.JumpId, Own("25", "31")).Refusal);
        Assert.Equal(HyperDriveRefusal.NotOwned, Use(world, WarpAbility.JumpId, Own("2011", "31")).Refusal);
        Assert.Equal(HyperDriveRefusal.UnknownAbility, Use(world, "9999").Refusal); // Hyper Beacon ("29") is now pinned; its refusal is covered in HyperBeaconControlledGateTests
        Assert.Equal((at, energy, 0), (world.Player.Position, world.Player.Energy, world.Warps));
    }

    [Fact]
    public void NotFullEnergy_IsRefused()
    {
        var world = Flying();
        Assert.True(Use(world, WarpAbility.JumpId).Succeeded);
        TestWorld.Tick(world, 60); // past the delay, energy far from full again
        var at = world.Player.Position;
        var result = Use(world, WarpAbility.RecallId);
        Assert.Equal(HyperDriveRefusal.NotEnoughEnergy, result.Refusal);
        Assert.Equal(at, world.Player.Position);
    }

    [Fact]
    public void EntryDelay_BlocksAFreshWorld()
    {
        var world = new WorldSimulation(TestWorld.RogueCatalog(), map: TestWorld.RogueMap);
        Assert.True(world.RestorePlayer(DeepSpace, 0, 100));
        var result = Use(world, WarpAbility.JumpId);
        Assert.Equal(HyperDriveRefusal.Cooling, result.Refusal);
        Assert.Equal(600, result.ReadyInTicks);
        Assert.Equal(0, world.Warps);
    }

    [Fact]
    public void FireDelay_IsACooldown_AndASecondUseIsNeverChargedTwice()
    {
        var world = Flying();
        var first = Use(world, WarpAbility.JumpId);
        Assert.True(first.Succeeded);
        var energy = world.Player.Energy;
        var at = world.Player.Position;
        var second = Use(world, WarpAbility.JumpId, seed: 99); // same tick: the retry of a double key press
        Assert.Equal(HyperDriveRefusal.Cooling, second.Refusal);
        Assert.Equal(HyperDrive.TicksOf(50), second.ReadyInTicks);
        Assert.Equal(30, HyperDrive.TicksOf(50));
        Assert.Equal((energy, at, 1), (world.Player.Energy, world.Player.Position, world.Warps));
        TestWorld.Tick(world, 30);
        Assert.NotEqual(HyperDriveRefusal.Cooling, Use(world, WarpAbility.JumpId).Refusal); // past the delay the energy rule decides
    }

    [Fact]
    public void Recall_LandsInTheTeamsOwnSpawnBox_AndNeverUsesAnAbsentBuoy()
    {
        var map = TestWorld.RogueMap;
        for (var team = 0; team < 4; team++)
        {
            var boxes = map.WarpFields.Where(f => f.WarpGroup == 0 && f.Mode == WarpFieldMode.SpecificTeam && f.ModeParameter == team).ToList();
            Assert.NotEmpty(boxes);
            for (ulong seed = 0; seed < 10; seed++)
            {
                var result = Use(Flying(), WarpAbility.RecallId, team: team, seed: seed);
                Assert.True(result.Succeeded, result.Message);
                Assert.False(result.UsedBuoy);
                Assert.Contains(boxes, b => MathF.Abs(result.To.X - b.X) <= b.Width / 2f && MathF.Abs(result.To.Y - b.Y) <= b.Height / 2f);
            }
        }
    }

    [Fact]
    public void Recall_PrefersABuoyWhenOneExists()
    {
        var sector = TestWorld.RogueCatalog().Sector;
        var buoy = new Vector2(8000, 8000);
        var map = TestWorld.RogueMap;
        var recall = TeamEntry.Recall(sector, map, 10, 0, 1, new SeededWarpRandom(3), (hunt, id) => id == 10 ? [buoy] : null);
        Assert.True(recall.UsedBuoy);
        var box = map.WarpFields.Single(f => f.WarpGroup == 10);
        Assert.InRange(recall.Position.X, buoy.X - box.Width / 2f, buoy.X + box.Width / 2f);
        Assert.InRange(recall.Position.Y, buoy.Y - box.Height / 2f, buoy.Y + box.Height / 2f);
        Assert.False(TeamEntry.Recall(sector, map, 10, 0, 1, new SeededWarpRandom(3)).UsedBuoy);
    }

    [Fact]
    public void NoLioObjectCarriesRelativeId10_ExceptTheBuoyWarpRow()
    {
        var rows = TestWorld.RogueMap.WarpFields.Where(f => f.RelativeId == 10).ToList();
        Assert.Equal(["HyperBuoyWarp"], rows.Select(r => r.Name));
    }

    [Fact]
    public void DestroyedShip_CannotWarp()
    {
        var world = Flying();
        world.DamagePlayer(1e6f);
        Assert.Equal(HyperDriveRefusal.ShipDestroyed, Use(world, WarpAbility.JumpId).Refusal);
    }
}
