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
    private const string Asp = "2002", Excelsior = "2011", Skithist = "2001", RakKir = "2005", Legacy = "starter_interceptor";

    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));
    private static StationDefinition Station() => StationDefinition.FromJson(Data("stations", "trading_outpost.json"));

    [Fact]
    public void ShippedGunsKeepTheirOriginalPricesAndEveryOneHasADefinition()
    {
        var station = Station();
        Assert.Equal(new[] { (Plasma, "Plasma Cannon", 2000L), (Meson, "Meson Cannon", 9000L), (Bio, "Bio Cannon", 2000L), (DCannon, "D-Cannon", 5000L), (Torch, "Fusion Torch", 5500L) },
            station.Weapons.Select(w => (w.Id, w.Name, w.Price)));
        Assert.All(station.Weapons, w => Assert.Equal(5, w.HeldCategory));
        var roster = ShipRoster.FromJson(Data("ships", "roster.json"));
        foreach (var weapon in station.Weapons)
            Assert.Equal(weapon.Id, GameCatalog.WeaponFromJson(Data("weapons", roster.Weapons.Single(w => w.WeaponId == weapon.Id).Definition)).Id);
        // Every original hull starts with exactly one gun, the one its ship definition names.
        foreach (var entry in roster.Ships.Where(s => s.HullId != Legacy))
            Assert.Equal(GameCatalog.ShipFromJson(Data("ships", entry.Definition)).WeaponId, station.Weapons.Single(w => w.StartsOn.Contains(entry.HullId)).Id);
    }

    [RequiresOriginalAssetsFact]
    public void OnlyGunsWhoseRulesAreKnownAreSold()
    {
        // Mass drivers and the Moltor Cannon need ammunition; the beams' inheritedSpeed is -550.
        var names = OriginalWeaponBuilder.StoreGuns(OriginalItemCatalog.Load(OriginalAssets.Root!)).Select(i => i.Name);
        Assert.Equal(new[] { "Plasma Cannon", "Meson Cannon", "Bio Cannon", "D-Cannon", "Fusion Torch" }, names);
    }

    [Theory]
    [InlineData(Asp, "", Plasma)]
    [InlineData(Skithist, "", Bio)]
    [InlineData(RakKir, "", DCannon)]
    [InlineData(Asp, Meson, Meson)]
    [InlineData(Asp, Torch, Plasma)]             // the Torch's skill logic leaves the Asp out
    [InlineData(Excelsior, Torch, Torch)]
    [InlineData(Excelsior, Torch + "," + Meson, Meson)]
    [InlineData(Skithist, Plasma, Bio)]          // same price: the hull's own gun stays
    [InlineData(RakKir, Plasma, DCannon)]
    [InlineData(Asp, DCannon + "," + Bio, Plasma)] // other races' cannons
    [InlineData(Legacy, "", null)]
    [InlineData(Legacy, Meson, Meson)]
    public void TheHighestPricedGunTheHullCanCarryIsFitted(string hull, string owned, string? expected) =>
        Assert.Equal(expected, WeaponFitting.Fitted(Station(), hull, owned.Split(',', StringSplitOptions.RemoveEmptyEntries))?.Id);

    [Fact]
    public async Task BuyingAGun_ChargesOnceFitsItAndSurvivesAReload()
    {
        using var dir = new TempDirectory();
        var station = Station();
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = await OpenAsync(repo, station, Excelsior, 20_000);
            Assert.Equal(Plasma, session.FittedWeapon!.Id);
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(Torch, station.X, station.Y)).Status);
            Assert.Equal(Torch, session.FittedWeapon!.Id);
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(Meson, station.X, station.Y)).Status);
            Assert.Equal(20_000 - 5500 - 9000, session.Profile!.Wallet);
            Assert.Equal(RejectionReason.UpgradeAlreadyOwned, (await session.BuyUpgradeAsync(Meson, station.X, station.Y)).Reason);
            Assert.Empty(UpgradeEffects.Active(station, session.Profile.Upgrades)); // a gun is no upgrade effect
        }
        using (var repo = FileProfileRepository.Open(dir.Path, new PersistenceOptions(), ProfileSchemaMigrations.BuiltIn))
        {
            var session = new StationProfileSession(repo, station, Excelsior, TestCargo.Capacity);
            Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
            Assert.Equal(Meson, session.FittedWeapon!.Id);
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

    private static async Task<StationProfileSession> OpenAsync(IProfileRepository repo, StationDefinition station, string hull, long wallet)
    {
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew("gunner", wallet, hull))).Status);
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("gunner")).Succeeded);
        return session;
    }
}
