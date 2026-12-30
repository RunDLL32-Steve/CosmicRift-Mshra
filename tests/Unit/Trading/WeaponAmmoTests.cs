using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>Guns that use ammunition (Light, Mass and Heavy Mass Driver, Moltor Cannon), over the shipped derived data. Wallets are NEW fixtures.</summary>
public sealed class WeaponAmmoTests
{
    private const string Plasma = "1004", Light = "1028", Mass = "1024", Heavy = "1035", Moltor = "1068", DCannon = "1041", Meson = "1084";
    private const string LightPellets = "2000", MassPellets = "2014", HeavyPellets = "2015", MoltorRocks = "2016";
    private const string Asp = "2002", RakKir = "2005";

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static StationDefinition Station() => StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static WeaponDefinition Gun(string id) =>
        GameCatalog.WeaponFromJson(Data("weapons", ShipRoster.FromJson(Data("ships", "roster.json")).Weapons.Single(w => w.WeaponId == id).Definition));

    /// <summary>The practice ship at the origin facing +X in empty space with <paramref name="rounds"/> pellets aboard.</summary>
    private static WorldSimulation World(WeaponDefinition gun, int rounds, float energy = 1000, Vector2 velocity = default)
    {
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = energy } };
        var sector = new SectorDefinition { PlayerSpawn = new SpawnDefinition { Heading = 0, VelocityX = velocity.X, VelocityY = velocity.Y } };
        var hold = rounds == 0 ? [] : new Dictionary<string, int> { [gun.Ammo!.ItemId] = rounds };
        return new WorldSimulation(TestWorld.Catalog(ship, gun, sector), Station().CreateCargoCatalog(1_000), hold);
    }

    [Fact]
    public void AmmunitionKeepsItsOriginalPricesAndLimits()
    {
        var station = Station();
        Assert.Equal(new[]
            {
                (LightPellets, "Light Mass Driver Pellets", 1L, 1L, 500), (MassPellets, "Mass Driver Pellets", 2L, 2L, 250),
                (HeavyPellets, "Heavy Mass Driver Pellets", 3L, 3L, 150), (MoltorRocks, "Moltor Rocks", 2L, 2L, 250),
            },
            station.Ammunition.Where(a => station.Weapons.Any(w => w.AmmoItemId == a.Id && w.HeldCategory == WeaponFitting.GunSlot)).Select(a => (a.Id, a.Name, a.Buy, a.Sell, a.MaxCarried)));
        Assert.Equal(new[] { (Mass, MassPellets, 5000L, 3500L), (Light, LightPellets, 2500L, 1500L), (Heavy, HeavyPellets, 8500L, 6000L), (Moltor, MoltorRocks, 5000L, 3500L) },
            station.Weapons.Where(w => w.AmmoItemId is not null && w.HeldCategory == WeaponFitting.GunSlot && !w.Name.StartsWith("Dual", StringComparison.Ordinal)).Select(w => (w.Id, w.AmmoItemId!, w.Price, w.Sell!.Value)));
        Assert.All(station.Weapons.Where(w => w.AmmoItemId is not null), w => Assert.Equal(new WeaponAmmo(w.AmmoItemId!, w.Name.StartsWith("Dual", StringComparison.Ordinal) ? 2 : 1), Gun(w.Id).Ammo));
    }

    [Fact]
    public void EachShotUsesOneRound_AndAnEmptyGunStaysSilentWithoutSpendingEnergy()
    {
        var gun = Gun(Light); // one shot every 0.2 s
        var world = World(gun, rounds: 3);
        for (var i = 0; i < 120; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.Equal(3, world.ShotsFired);
        Assert.Equal(0, world.Cargo.Quantity(LightPellets));
        Assert.Equal(world.Player.Definition.Reactor.MaximumEnergy, world.Player.Energy); // only three shots were paid for, long recharged
    }

    [Fact]
    public void AShotRefusedForEnergyKeepsItsRound()
    {
        var world = World(Gun(Light), rounds: 3, energy: 5); // a shot costs 10
        world.Tick(new ShipInput(0, 0, true));
        Assert.Equal((0L, 3), (world.ShotsFired, world.Cargo.Quantity(LightPellets)));
        Assert.Empty(world.UnrecordedAmmo);
    }

    [Fact]
    public void RoundsAreRecordedOnceASecondInOneEntry()
    {
        var world = World(Gun(Light), rounds: 100);
        for (var i = 0; i < 60; i++) world.Tick(new ShipInput(0, 0, true));
        Assert.Empty(world.Pickups);
        Assert.Equal(5, world.UnrecordedAmmo[LightPellets]);
        for (var i = 0; i < 120; i++) world.Tick(i == 0 ? new ShipInput(0, 0, true) : default);
        Assert.Empty(world.UnrecordedAmmo);
        Assert.Equal(world.ShotsFired, -world.Pickups.Sum(p => p.Quantity));
        Assert.All(world.Pickups, p => Assert.Equal((WorldSimulation.AmmoUsePileId, LightPellets), (p.PileId, p.ItemId)));
        Assert.Equal(100, world.Cargo.Quantity(LightPellets) + world.ShotsFired);
        var before = world.Pickups.Count;
        world.RecordAmmoUse(); // nothing new to owe
        Assert.Equal(before, world.Pickups.Count);
    }

    [Fact]
    public void TheMoltorCannonKeepsThreeQuartersOfTheShipsVelocity()
    {
        foreach (var (id, share) in new[] { (Moltor, 0.75f), (Mass, 1f) })
        {
            var gun = Gun(id);
            var world = World(gun, 1, velocity: new Vector2(0, 200));
            world.Tick(new ShipInput(0, 0, true));
            var shot = Assert.Single(world.Projectiles);
            Assert.Equal(gun.MuzzleVelocity, shot.Velocity.X, 0.01f);
            Assert.Equal(world.Player.Velocity.Y * share, shot.Velocity.Y, 0.01f);
        }
    }

    [Theory]
    [InlineData(Asp, Mass, "", Plasma)]                       // nothing to fire: the hull's own gun
    [InlineData(Asp, Mass, LightPellets, Plasma)]             // the wrong rounds
    [InlineData(Asp, Mass, MassPellets, Mass)]
    [InlineData(Asp, Light + "," + Mass, LightPellets, Light)] // the better gun is empty
    [InlineData(Asp, Mass + "," + Meson, MassPellets, Meson)]
    [InlineData(RakKir, Moltor, MoltorRocks, Moltor)]         // same price as the hull's own gun: the bought one is fitted
    [InlineData(RakKir, Moltor, "", DCannon)]
    public void AGunWithNoAmmunitionIsPassedOver(string hull, string owned, string carried, string expected) =>
        Assert.Equal(expected, WeaponFitting.Fitted(Station(), hull, owned.Split(','), WeaponFitting.GunSlot,
            carried.Split(',', StringSplitOptions.RemoveEmptyEntries).ToDictionary(i => i, _ => 1))?.Id);

    [Fact]
    public async Task RoundsFiredAreChargedToTheProfileOnce_AndTheGunIsSoldBack()
    {
        var station = Station();
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("gunner", 10_000, Asp))).Status);
        var session = new StationProfileSession(repo, station, Asp, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(Mass, station.X, station.Y)).Status);
        Assert.Equal(Plasma, session.FittedWeapon(WeaponFitting.GunSlot)!.Id);
        // A cheaper gun that can fire is still sold while the better one is empty; one the same rules pass over is not.
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal(Light));
        Assert.Equal(RejectionReason.CargoCapacityExceeded, (await session.BuyMunitionAsync(MassPellets, 251, station.X, station.Y)).Reason);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(MassPellets, 250, station.X, station.Y)).Status);
        Assert.Equal(Mass, session.FittedWeapon(WeaponFitting.GunSlot)!.Id);
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal(Light));

        var world = World(Gun(Mass), 250);
        for (var i = 0; i < 70; i++) world.Tick(new ShipInput(0, 0, true));
        world.RecordAmmoUse();
        var queue = new PickupCommitQueue();
        queue.Observe("w", world.Pickups);
        var pending = queue.Pending;
        Assert.Null((await queue.CommitAsync(session)).Blocked);
        var left = 250 - (int)world.ShotsFired;
        Assert.True(left < 250);
        Assert.Equal(left, session.Profile!.Inventory[MassPellets]);
        queue.Restore(pending); // a relaunch that lost the acknowledgement
        Assert.Equal(pending.Count, (await queue.CommitAsync(session)).Replayed.Count);
        Assert.Equal(left, session.Profile!.Inventory[MassPellets]);

        Assert.True(session.Cargo.KeptOnDestruction(MassPellets));
        var wallet = session.Profile.Wallet;
        Assert.Equal(TransactionStatus.Applied, (await session.SellUpgradeAsync(Mass, station.X, station.Y)).Status);
        Assert.Equal(TransactionStatus.Applied, (await session.SellMunitionAsync(MassPellets, left, station.X, station.Y)).Status);
        Assert.Equal(wallet + 3500 + 2 * left, session.Profile.Wallet);
        Assert.Equal(RejectionReason.UpgradeNotOwned, (await session.SellUpgradeAsync(Plasma, station.X, station.Y)).Reason); // the hull's own gun
    }

    [Fact]
    public void TheDigestSeesRoundsThatAreNotRecordedYet()
    {
        var fired = World(Gun(Light), 10);
        fired.Tick(new ShipInput(0, 0, true));
        var hash = WorldStateHasher.Hash(fired);
        fired.RecordAmmoUse();
        Assert.NotEqual(hash, WorldStateHasher.Hash(fired));
    }
}
