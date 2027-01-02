using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind329Bydcf73867
{
    private static string Data(params string[] path) =>
        File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(Data("stations", "trading_outpost.json"));

    private static async Task<StationProfileSession> FreshProfileAsync(StationDefinition station, string hullId)
    {
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, hullId, TestCargo.Capacity);
        var outcome = await session.OpenOrCreateAsync(Guid.NewGuid().ToString("N"));
        Assert.True(outcome.Succeeded && outcome.Created, $"Profile creation failed: {outcome}.");
        Assert.NotNull(session.Profile);
        Assert.Equal(hullId, session.Profile!.ShipHullId);
        Assert.Equal(station.StartingWallet, session.Profile.Wallet);
        Assert.Empty(session.Profile.Upgrades);
        Assert.Empty(session.Profile.Inventory);
        return session;
    }

    private static void AssertUnchanged(StationProfileSession session, long wallet, string[] upgrades)
    {
        Assert.Equal(wallet, session.Profile!.Wallet);
        Assert.Equal(upgrades, session.Profile.Upgrades.ToArray());
    }

    [Fact]
    public void ShippedStation_HeavyMassDriver1035_MatchesRow94()
    {
        var station = LoadStation();
        var weapon = station.Weapons.Single(w => w.Id == "1035");
        Assert.Equal("1035", weapon.Id);
        Assert.Equal("Heavy Mass Driver", weapon.Name);
        Assert.Equal(8500L, weapon.Price);
        Assert.Equal((long?)6000L, weapon.Sell);
        Assert.Equal(5, weapon.HeldCategory);
        Assert.Equal("2015", weapon.AmmoItemId);

        var ammo = station.Ammunition.Single(a => a.Id == "2015");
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
        var station = LoadStation();
        var session = await FreshProfileAsync(station, "2005");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));
        AssertUnchanged(session, wallet, upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForExcelsior2011_IsNone_AndLeavesProfileUnchanged()
    {
        var station = LoadStation();
        var session = await FreshProfileAsync(station, "2011");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));
        AssertUnchanged(session, wallet, upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForRavager2012_IsNone_AndLeavesProfileUnchanged()
    {
        var station = LoadStation();
        var session = await FreshProfileAsync(station, "2012");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));
        AssertUnchanged(session, wallet, upgrades);
    }
}
