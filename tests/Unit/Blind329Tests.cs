using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind329By8d3deea2
{
    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static async Task<StationProfileSession> OpenFreshAsync(string hullId, string profileId)
    {
        var station = LoadStation();
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, hullId, TestCargo.Capacity);
        var opened = await session.OpenOrCreateAsync(profileId);
        Assert.True(opened.Succeeded);
        Assert.NotNull(session.Profile);
        Assert.Equal(hullId, session.Profile!.ShipHullId);
        Assert.Equal(station.StartingWallet, session.Profile.Wallet);
        Assert.Empty(session.Profile.Upgrades);
        Assert.Empty(session.Profile.Inventory);
        return session;
    }

    [Fact]
    public void ShippedStation_HeavyMassDriver1035_MatchesRow94()
    {
        var station = LoadStation();
        var weapon = station.Weapons.Single(w => w.Id == "1035");
        var ammo = station.Ammunition.Single(a => a.Id == "2015");

        Assert.Equal("1035", weapon.Id);
        Assert.Equal("Heavy Mass Driver", weapon.Name);
        Assert.Equal(8500L, weapon.Price);
        Assert.Equal(6000L, weapon.Sell);
        Assert.Equal(5, weapon.HeldCategory);
        Assert.Equal("2015", weapon.AmmoItemId);
        Assert.Equal("2015", ammo.Id);
        Assert.Equal("Heavy Mass Driver Pellets", ammo.Name);
    }

    [Fact]
    public void ShippedStation_HeavyMassDriver1035_HullsExactly2011And2012_AmmoPerShotNullMeansOne()
    {
        var station = LoadStation();
        var weapon = station.Weapons.Single(w => w.Id == "1035");

        Assert.Null(weapon.AmmoPerShot);
        Assert.Equal(1, weapon.AmmoPerShot ?? 1);
        Assert.Equal(new[] { "2011", "2012" }, weapon.Hulls);
        Assert.Empty(weapon.StartsOn);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForRakKir2005_IsWeaponNotForHull_AndLeavesProfileUnchanged()
    {
        var session = await OpenFreshAsync("2005", "blind329-rakkir-2005");
        var walletBefore = session.Profile!.Wallet;
        var upgradesBefore = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));

        Assert.Equal(walletBefore, session.Profile!.Wallet);
        Assert.Equal(upgradesBefore, session.Profile.Upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForExcelsior2011_IsNone_AndLeavesProfileUnchanged()
    {
        var session = await OpenFreshAsync("2011", "blind329-excelsior-2011");
        var walletBefore = session.Profile!.Wallet;
        var upgradesBefore = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));

        Assert.Equal(walletBefore, session.Profile!.Wallet);
        Assert.Equal(upgradesBefore, session.Profile.Upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForRavager2012_IsNone_AndLeavesProfileUnchanged()
    {
        var session = await OpenFreshAsync("2012", "blind329-ravager-2012");
        var walletBefore = session.Profile!.Wallet;
        var upgradesBefore = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));

        Assert.Equal(walletBefore, session.Profile!.Wallet);
        Assert.Equal(upgradesBefore, session.Profile.Upgrades);
    }
}
