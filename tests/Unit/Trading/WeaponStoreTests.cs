using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>The home stores' guns and the one gun slot (RT-F033), over the shipped derived data. Wallets are NEW test fixtures.</summary>
public sealed class WeaponStoreTests
{
    private const string Plasma = "1004", Bio = "1036", DCannon = "1041", Meson = "1084", Torch = "1085";
    private const string Hel = "1040", Particle = "1043", Laser = "1073";
    private const string PlasmaBomb = "1026", MesonBomb = "1033", FusionBomb = "1081", BlackoutBomb = "1074";
    private const string Asp = "2002", Excelsior = "2011", Skithist = "2001", RakKir = "2005", Legacy = "starter_interceptor";

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static StationDefinition Station() => StationDefinition.FromJson(Data("stations", "trading_outpost.json"));

    [Fact]
    public void ShippedGunsKeepTheirOriginalPricesAndEveryOneHasADefinition()
    {
        var station = Station();
        Assert.Equal(new[] { (Plasma, "Plasma Cannon", 2000L), (Meson, "Meson Cannon", 9000L), (Bio, "Bio Cannon", 2000L), (DCannon, "D-Cannon", 5000L), ("3005", "Dual Bio Cannon", 4000L), (Hel, "HEL Cannon", 3000L), (Particle, "Particle Beam", 5000L), (Laser, "Laser Cannon", 2000L), ("3016", "Dual Laser Cannon", 4000L), (Torch, "Fusion Torch", 5500L) },
            station.Weapons.Where(w => w.HeldCategory == WeaponFitting.GunSlot && w.AmmoItemId is null).Select(w => (w.Id, w.Name, w.Price)));
        Assert.Equal(new[]
            {
                (PlasmaBomb, "Plasma Bomb", 5000L), (MesonBomb, "Meson Bomb", 6000L), ("1042", "Moltor Bomb", 5500L), ("1000", "Tachyon Bomb", 6000L),
                ("1052", "BioShrapnel Bomb", 8500L), ("1075", "Tetron Bomb", 7500L), ("1015", "Mega Moltor Bomb", 7500L), ("1051", "Disruptor Projector", 5000L),
                ("1053", "BioPulse Bomb", 6000L), ("1067", "Reflex Bomb", 7000L), ("1069", "X-Laser", 10000L), (BlackoutBomb, "Blackout Bomb", 8500L), ("1076", "Disabler", 9000L), (FusionBomb, "Fusion Bomb", 6500L),
            },
            station.Weapons.Where(w => w.HeldCategory == WeaponFitting.BombSlot).Select(w => (w.Id, w.Name, w.Price)));
        Assert.Equal(42, station.Weapons.Count); // with the six ammunition guns, the ten launchers and the two defensive weapons
        var roster = ShipRoster.FromJson(Data("ships", "roster.json"));
        foreach (var weapon in station.Weapons)
            Assert.Equal(weapon.Id, GameCatalog.WeaponFromJson(Data("weapons", roster.Weapons.Single(w => w.WeaponId == weapon.Id).Definition)).Id);
        // Every original hull starts with exactly one gun, the one its ship definition names.
        foreach (var entry in roster.Ships.Where(s => s.HullId != Legacy))
            Assert.Equal(GameCatalog.ShipFromJson(Data("ships", entry.Definition)).WeaponId, station.Weapons.Single(w => w.StartsOn.Contains(entry.HullId)).Id);
    }

    [RequiresOriginalAssetsFact]
    public void EveryPricedWeaponOfTheFourSlotsIsSold_ButTheRepulsorMine()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var sold = OriginalWeaponBuilder.StoreGuns(items).Concat(OriginalWeaponBuilder.StoreBombs(items)).Concat(OriginalWeaponBuilder.StoreMissiles(items))
            .Concat(OriginalWeaponBuilder.StoreDefenses(items)).Select(i => i.Id.ToString());
        Assert.Equal(Station().Weapons.Select(w => w.Id), sold);
        // ITM f[20] is the slot: of the rows with a price and a gun, bomb, missile or defensive slot, only the Repulsor Mine is left out.
        var priced = items.Items.Where(i => i.Buy.Value > 0 && (i.RecordType is 6 or 8) && (i.Record.Int(20).Value is 4 or 5 or 6 or 9)).ToList();
        Assert.Equal(43, priced.Count);
        Assert.Equal("Repulsor Mine", Assert.Single(priced, i => Station().Weapons.All(w => w.Id != i.Id.ToString())).Name);
    }

    [Theory]
    [InlineData(Asp, "", Plasma)]
    [InlineData(Skithist, "", Bio)]
    [InlineData(RakKir, "", DCannon)]
    [InlineData(Asp, Meson, Meson)]
    [InlineData(Asp, Torch, Plasma)]             // the Torch's skill logic leaves the Asp out
    [InlineData(Excelsior, Torch, Torch)]
    [InlineData(Excelsior, Torch + "," + Meson, Meson)]
    [InlineData(Skithist, Plasma, Plasma)]       // a bought gun replaces the hull's own, whatever its price
    [InlineData(RakKir, Plasma, Plasma)]
    [InlineData(Asp, Laser, Laser)]
    [InlineData(RakKir, Laser + "," + Hel, Hel)]
    [InlineData(RakKir, Particle, Particle)]
    [InlineData(Asp, DCannon + "," + Bio, Plasma)] // other races' cannons
    [InlineData(Legacy, "", null)]
    [InlineData(Legacy, Meson, Meson)]
    public void TheHighestPricedGunBoughtForTheHullIsFitted(string hull, string owned, string? expected) =>
        Assert.Equal(expected, WeaponFitting.Fitted(Station(), hull, owned.Split(',', StringSplitOptions.RemoveEmptyEntries), WeaponFitting.GunSlot)?.Id);

    [Theory]
    [InlineData(Asp, "", null)]                  // no hull starts with a bomb
    [InlineData(Asp, Meson, null)]               // a gun never fills the bomb slot
    [InlineData(Asp, PlasmaBomb + "," + Meson, PlasmaBomb)]
    [InlineData(Asp, PlasmaBomb + "," + BlackoutBomb, BlackoutBomb)]
    [InlineData(RakKir, FusionBomb + "," + BlackoutBomb, FusionBomb)] // the Blackout Bomb leaves the Rak'Kir out
    public void TheBombSlotIsSeparateFromTheGunSlot(string hull, string owned, string? expected) =>
        Assert.Equal(expected, WeaponFitting.Fitted(Station(), hull, owned.Split(',', StringSplitOptions.RemoveEmptyEntries), WeaponFitting.BombSlot)?.Id);

    [Fact]
    public async Task BuyingAGun_ChargesOnceFitsItAndSurvivesAReload()
    {
        using var dir = new TempDirectory();
        var station = Station();
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(repo, station, Excelsior, 20_000);
            Assert.Equal(Plasma, session.FittedWeapon(WeaponFitting.GunSlot)!.Id);
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(Torch, station.X, station.Y)).Status);
            Assert.Equal(Torch, session.FittedWeapon(WeaponFitting.GunSlot)!.Id);
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(Meson, station.X, station.Y)).Status);
            Assert.Equal(20_000 - 5500 - 9000, session.Profile!.Wallet);
            Assert.Equal(RejectionReason.UpgradeAlreadyOwned, (await session.BuyUpgradeAsync(Meson, station.X, station.Y)).Reason);
            Assert.Empty(UpgradeEffects.Active(station, session.Profile.Upgrades)); // a gun is no upgrade effect
        }
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = new StationProfileSession(repo, station, Excelsior, TestCargo.Capacity);
            Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
            Assert.Equal(Meson, session.FittedWeapon(WeaponFitting.GunSlot)!.Id);
        }
    }

    [Fact]
    public async Task AGunThatWouldNotBeFitted_IsRefusedWithoutCharge()
    {
        var station = Station();
        var session = await OpenAsync(new InMemoryProfileRepository(), station, Asp, 20_000);
        async Task Refused(RejectionReason reason, string gun) => Assert.Equal(reason, (await session.BuyUpgradeAsync(gun, station.X, station.Y)).Reason);
        await Refused(RejectionReason.UpgradeSlotHeld, Plasma);      // the Asp comes with it
        await Refused(RejectionReason.WeaponNotForHull, DCannon);
        await Refused(RejectionReason.WeaponNotForHull, Torch);
        var post = station.SitesOffering(SiteServices.Trade)[0];
        Assert.Equal(RejectionReason.StationAccessDenied, (await session.BuyUpgradeAsync(Meson, post.X, post.Y)).Reason);
        Assert.Equal(20_000, session.Profile!.Wallet);
        var poor = await OpenAsync(new InMemoryProfileRepository(), station, Asp, 8_999);
        Assert.Equal(RejectionReason.InsufficientFunds, (await poor.BuyUpgradeAsync(Meson, station.X, station.Y)).Reason);
    }

    [Theory]
    [InlineData(Laser, 65, 3, 250, 0.3f, 1500)]
    [InlineData(Hel, 75, 4, 266, 0.35f, 2000)]
    [InlineData(Particle, 95, 6, 300, 0.4f, 3500)]
    public void ABeamIsFastAndKeepsFiftyFivePercentOfTheShipsSpeed(string id, float energy, float hull, float drain, float interval, long resale)
    {
        var roster = ShipRoster.FromJson(Data("ships", "roster.json"));
        var beam = GameCatalog.WeaponFromJson(Data("weapons", roster.Weapons.Single(w => w.WeaponId == id).Definition));
        Assert.Equal((energy, hull, (float?)drain, DamageType.Energy), (beam.EnergyCost, beam.Damage, beam.ShieldDrain, beam.DamageType));
        Assert.Equal(interval, beam.CooldownSeconds, 0.0001f);
        Assert.Equal(400, beam.MuzzleVelocity); // the cannons fly at 220
        Assert.Equal(5.5f, beam.LifetimeSeconds);
        Assert.Equal(0.55f, beam.InheritedVelocityShare!.Value, 0.0001f);
        Assert.Null(beam.Ammo);
        var sold = Station().Weapons.Single(w => w.Id == id);
        Assert.Equal(resale, sold.Sell);
        Assert.Equal(13, sold.Hulls.Count); // no licence: every original hull, and the Interceptor
    }

    [Fact]
    public async Task ABeamThatCostsNoMoreThanTheShipsOwnGunCanBeBoughtAndSoldBack()
    {
        var station = Station();
        foreach (var (hull, own) in new[] { (Asp, Plasma), (Skithist, Bio), (RakKir, DCannon) })
        {
            var session = await OpenAsync(new InMemoryProfileRepository(), station, hull, 2_000);
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(Laser, station.X, station.Y)).Status);
            Assert.Equal((Laser, 0L), (session.FittedWeapon(WeaponFitting.GunSlot)!.Id, session.Profile!.Wallet));
            Assert.Equal(TransactionStatus.Applied, (await session.SellUpgradeAsync(Laser, station.X, station.Y)).Status);
            Assert.Equal((own, 1_500L), (session.FittedWeapon(WeaponFitting.GunSlot)!.Id, session.Profile!.Wallet));
        }
    }

    private static async Task<StationProfileSession> OpenAsync(IProfileRepository repo, StationDefinition station, string hull, long wallet)
    {
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("gunner", wallet, hull))).Status);
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
        return session;
    }
}
