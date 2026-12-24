using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>The two single-missile launchers and the missile slot, over the shipped derived data. Wallets and positions are NEW fixtures.</summary>
public sealed class MissileTests
{
    private const string Tachyon = "1006", Crystal = "1054", TachyonRockets = "2007", Crystals = "2010", Plasma = "1004", PlasmaBomb = "1026";

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static readonly StationDefinition Station = StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static WeaponDefinition Weapon(string id) =>
        GameCatalog.WeaponFromJson(Data("weapons", ShipRoster.FromJson(Data("ships", "roster.json")).Weapons.Single(w => w.WeaponId == id).Definition));

    private static WorldSimulation World(WeaponDefinition launcher, int rounds, SectorDefinition? sector = null)
    {
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700 } };
        var world = new WorldSimulation(TestWorld.Catalog(ship, Weapon(Plasma), (sector ?? new SectorDefinition()) with { PlayerSpawn = new SpawnDefinition { Heading = 0 } }),
            Station.CreateCargoCatalog(1_000), new Dictionary<string, int> { [launcher.Ammo!.ItemId] = rounds });
        world.ApplyPlayerMissile(launcher);
        return world;
    }

    [RequiresOriginalAssetsFact]
    public void EveryLauncherIsSold() =>
        Assert.Equal(new[] { "MIRV Missile Launcher", "Tachyon Rocket Launcher", "Cluster Rocket Launcher", "Shrapnel Missile Launcher", "Moltor Crystal Launcher", "Bio Missile Launcher", "BioMissile Storm Launcher", "Moltor Shower Launcher", "Dual Rocket Pods", "Rocket Pod" },
            OriginalWeaponBuilder.StoreMissiles(OriginalItemCatalog.Load(OriginalAssets.Root!)).Select(i => i.Name));

    [Theory]
    [InlineData(Tachyon, 7000, 3000, TachyonRockets, 12, 350, 15, 750, DamageType.Explosive, false, 4)]
    [InlineData(Crystal, 12000, 3000, Crystals, 7, 300, 25, 900, DamageType.Energy, true, 1)]
    public void LaunchersKeepTheirOriginalNumbers(string id, long price, long resale, string ammo, int carried, float speed, float hull, float drain,
        DamageType type, bool hurtsOwner, int hulls)
    {
        var sold = Station.Weapons.Single(w => w.Id == id);
        Assert.Equal((WeaponFitting.MissileSlot, price, resale, ammo), (sold.HeldCategory, sold.Price, sold.Sell!.Value, sold.AmmoItemId));
        Assert.Equal(hulls, sold.Hulls.Count);
        Assert.Equal(carried, Station.Ammunition.Single(a => a.Id == ammo).MaxCarried);
        var w = Weapon(id);
        Assert.Equal((speed, hull, (float?)drain, type), (w.MuzzleVelocity, w.Damage, w.ShieldDrain, w.DamageType));
        Assert.Equal((0f, 1.5f, 20f), (w.EnergyCost, w.CooldownSeconds, w.LifetimeSeconds));
        Assert.Equal(0.55f, w.InheritedVelocityShare!.Value, 0.0001f);
        Assert.Equal((new WeaponAmmo(ammo, 1), hurtsOwner), (w.Ammo, w.Blast!.HurtsOwner));
    }

    [Fact]
    public void AMissileUsesOneRoundAndItsOwnDelay_BesideTheGun()
    {
        var world = World(Weapon(Tachyon), rounds: 2);
        world.Tick(new ShipInput(0, 0, true, Missile: true));
        Assert.Equal(new[] { Plasma, Tachyon }, world.Projectiles.Select(p => p.WeaponId));
        Assert.Equal(1, world.Cargo.Quantity(TachyonRockets));
        for (var i = 0; i < 89; i++) world.Tick(new ShipInput(0, 0, false, Missile: true));
        Assert.Equal(2, world.ShotsFired);
        world.Tick(new ShipInput(0, 0, false, Missile: true)); // 1.5 s after the first
        Assert.Equal((3, 0), ((int)world.ShotsFired, world.Cargo.Quantity(TachyonRockets)));
        for (var i = 0; i < 200; i++) world.Tick(new ShipInput(0, 0, false, Missile: true));
        Assert.Equal(3, world.ShotsFired);
    }

    [Fact]
    public void AMissileExplodesOnContact()
    {
        var world = World(Weapon(Tachyon), 1, new SectorDefinition { Targets = [new TargetDefinition { Id = "t", X = 400, Y = 0, Radius = 20, Hull = 50, Shield = 0 }] });
        world.Tick(new ShipInput(0, 0, false, Missile: true));
        for (var i = 0; i < 200 && world.Projectiles.Count > 0; i++) world.Tick(default);
        Assert.Equal(35, world.Targets[0].Hull, 0.001f);
        Assert.Equal(Tachyon, world.Targets[0].LastDamageWeaponId);
    }

    [Fact]
    public void TheStateHashCoversTheMissileDelay_AndTellsItFromABombDelay()
    {
        var launcher = Weapon(Tachyon);
        // The same shot each time: only the delay it leaves behind, or the slot that waits, differs.
        var hash = Fired(launcher, asBomb: false);
        Assert.Equal(hash, Fired(launcher, asBomb: false));
        Assert.NotEqual(hash, Fired(launcher with { CooldownSeconds = 2 }, asBomb: false));
        Assert.NotEqual(hash, Fired(launcher, asBomb: true));

        static ulong Fired(WeaponDefinition weapon, bool asBomb)
        {
            var world = World(weapon, 2);
            world.ApplyPlayerMissile(asBomb ? null : weapon);
            world.ApplyPlayerBomb(asBomb ? weapon : null);
            world.Tick(new ShipInput(0, 0, false, Bomb: asBomb, Missile: !asBomb));
            Assert.Equal(1, world.ShotsFired);
            return WorldStateHasher.Hash(world);
        }
    }

    [Fact]
    public void WithoutALauncherTheKeyDoesNothing()
    {
        var world = World(Weapon(Tachyon), 1);
        world.ApplyPlayerMissile(null);
        world.Tick(new ShipInput(0, 0, false, Missile: true));
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void ARecordingKeepsTheMissileKey_AndAVersionFiveFileRefusesIt()
    {
        var bytes = new SimulationRecording(60, [new ShipInput(0, 0, false, Missile: true)], [], 1).ToBytes();
        Assert.Equal(new ShipInput(0, 0, false, Missile: true), Assert.Single(SimulationRecording.FromBytes(bytes).Inputs));
        bytes[4] = 5;
        Assert.Throws<InvalidDataException>(() => SimulationRecording.FromBytes(bytes));
    }

    [Fact]
    public async Task TheLauncherFillsItsOwnSlot_OnceItsRocketsAreAboard()
    {
        var hull = Station.Weapons.Single(w => w.Id == Tachyon).Hulls.First(h => Station.Weapons.Single(w => w.Id == Plasma).StartsOn.Contains(h));
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("gunner", 20_000, hull))).Status);
        var session = new StationProfileSession(repo, Station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
        foreach (var id in new[] { PlasmaBomb, Tachyon })
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(id, Station.X, Station.Y)).Status);
        Assert.Null(session.FittedWeapon(WeaponFitting.MissileSlot));
        Assert.Equal(TransactionStatus.Applied, (await session.BuyMunitionAsync(TachyonRockets, 12, Station.X, Station.Y)).Status);
        Assert.Equal((Plasma, PlasmaBomb, Tachyon), (session.FittedWeapon(WeaponFitting.GunSlot)!.Id, session.FittedWeapon(WeaponFitting.BombSlot)!.Id,
            session.FittedWeapon(WeaponFitting.MissileSlot)!.Id));
        Assert.Equal(20_000 - 5000 - 7000 - 12 * 65, session.Profile!.Wallet);
    }
}
