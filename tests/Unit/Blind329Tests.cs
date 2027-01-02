using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind329By4ee44c6b
{
    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static DefenseSatelliteCatalog LoadDefenses() =>
        DefenseSatelliteCatalog.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "defenses", "defense_satellites.json")));

    private static async Task<StationProfileSession> OpenFreshAsync(string hullId)
    {
        var station = LoadStation();
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, hullId, TestCargo.Capacity);
        var opened = await session.OpenOrCreateAsync(Guid.NewGuid().ToString("N"));
        Assert.True(opened.Succeeded);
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
        var ammo = station.Ammunition.Single(a => a.Id == "2015");

        Assert.Equal("1035", weapon.Id);
        Assert.Equal("Heavy Mass Driver", weapon.Name);
        Assert.Equal(8500L, weapon.Price);
        Assert.Equal(6000L, weapon.Sell);
        Assert.Equal(5, weapon.HeldCategory);
        Assert.Equal("2015", weapon.AmmoItemId);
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
        var session = await OpenFreshAsync("2005");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));
        AssertUnchanged(session, wallet, upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForExcelsior2011_IsNone_AndLeavesProfileUnchanged()
    {
        var session = await OpenFreshAsync("2011");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));
        AssertUnchanged(session, wallet, upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForRavager2012_IsNone_AndLeavesProfileUnchanged()
    {
        var session = await OpenFreshAsync("2012");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));
        AssertUnchanged(session, wallet, upgrades);
    }

    [Fact]
    public void ShippedDefenseCatalog_NullKillStation405_DeathRayCannonMatchesRow95()
    {
        var catalog = LoadDefenses();
        var kind = catalog.OtherKinds.Single(k => k.VehicleId == "405");
        var cannon = kind.Cannon ?? throw new InvalidOperationException("Null Kill Station has no cannon.");

        Assert.Equal("Null Kill Station", kind.Name);
        Assert.Equal(90, kind.FireIntervalTicks);
        Assert.Equal("1037", cannon.Id);
        Assert.Equal("DeathRay", cannon.Name);
        Assert.Equal(400f, cannon.MuzzleVelocity);
        Assert.Equal(12f, cannon.ProjectileRadius);
        Assert.Equal(20f, cannon.Damage);
        Assert.Equal(750f, cannon.ShieldDrain);
        Assert.Equal(DamageType.Energy, cannon.DamageType);
        Assert.Equal(1.5f, cannon.CooldownSeconds);
        Assert.Equal(0f, cannon.EnergyCost);
        Assert.Equal(20f, cannon.LifetimeSeconds);
        Assert.False(cannon.InheritsShipVelocity);
    }

    [Fact]
    public void ShippedStation_DeathRay1037_IsInNoneOfWeaponsAmmunitionOrUpgrades()
    {
        var station = LoadStation();

        Assert.DoesNotContain(station.Weapons, w => w.Id == "1037");
        Assert.DoesNotContain(station.Ammunition, a => a.Id == "1037");
        Assert.DoesNotContain(station.Upgrades, u => u.Id == "1037");
    }

    [Fact]
    public async Task UpgradeRefusal_UnknownId999999_IsNone_AndLeavesProfileUnchanged()
    {
        var session = await OpenFreshAsync("2011");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("999999"));
        AssertUnchanged(session, wallet, upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForRakKir2005_TwiceStillRefused_AndLeavesProfileUnchanged()
    {
        var session = await OpenFreshAsync("2005");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));
        AssertUnchanged(session, wallet, upgrades);
    }
}
