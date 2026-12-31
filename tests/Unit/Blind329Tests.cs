using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind329By1eaa5309
{
    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));

    private static StationDefinition LoadStation() => StationDefinition.FromJson(Data("stations", "trading_outpost.json"));

    private static DefenseSatelliteCatalog LoadDefenses() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    private static async Task<(StationProfileSession Session, StationDefinition Station)> OpenFreshAsync(string hull)
    {
        var station = LoadStation();
        var repo = new InMemoryProfileRepository();
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        var outcome = await session.OpenOrCreateAsync("blind329-" + Guid.NewGuid().ToString("N"));
        Assert.True(outcome.Succeeded);
        Assert.NotNull(session.Profile);
        Assert.Equal(hull, session.Profile!.ShipHullId);
        Assert.Equal(station.StartingWallet, session.Profile.Wallet);
        Assert.Empty(session.Profile.Upgrades);
        Assert.Empty(session.Profile.Inventory);
        return (session, station);
    }

    private static void AssertProfileUnchanged(PlayerProfile before, PlayerProfile after)
    {
        Assert.Equal(before.Wallet, after.Wallet);
        Assert.Equal(before.Upgrades, after.Upgrades);
    }

    [Fact]
    public void ShippedStation_HeavyMassDriver1035_MatchesRow94()
    {
        var station = LoadStation();

        var weapon = station.Weapons.Single(w => w.Id == "1035");
        Assert.Equal("1035", weapon.Id);
        Assert.Equal("Heavy Mass Driver", weapon.Name);
        Assert.Equal(8500L, weapon.Price);
        Assert.Equal(6000L, weapon.Sell);
        Assert.Equal(5, weapon.HeldCategory);
        Assert.Equal("2015", weapon.AmmoItemId);

        var ammo = station.Ammunition.Single(a => a.Id == "2015");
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
        var (session, _) = await OpenFreshAsync("2005");
        var before = session.Profile!;

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));

        AssertProfileUnchanged(before, session.Profile!);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForExcelsior2011_IsNone_AndLeavesProfileUnchanged()
    {
        var (session, _) = await OpenFreshAsync("2011");
        var before = session.Profile!;

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));

        AssertProfileUnchanged(before, session.Profile!);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForRavager2012_IsNone_AndLeavesProfileUnchanged()
    {
        var (session, _) = await OpenFreshAsync("2012");
        var before = session.Profile!;

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));

        AssertProfileUnchanged(before, session.Profile!);
    }

    [Fact]
    public void ShippedDefenseCatalog_NullKillStation405_DeathRayCannonMatchesRow95()
    {
        var catalog = LoadDefenses();

        var kind = catalog.OtherKinds.Single(k => k.VehicleId == "405");
        Assert.Equal("405", kind.VehicleId);
        Assert.Equal("Null Kill Station", kind.Name);
        Assert.Equal(90, kind.FireIntervalTicks);

        Assert.NotNull(kind.Cannon);
        var cannon = kind.Cannon!;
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

        Assert.DoesNotContain("1037", station.Weapons.Select(w => w.Id));
        Assert.DoesNotContain("1037", station.Ammunition.Select(a => a.Id));
        Assert.DoesNotContain("1037", station.Upgrades.Select(u => u.Id));
    }

    [Fact]
    public async Task UpgradeRefusal_UnknownId999999_IsNone_AndLeavesProfileUnchanged()
    {
        var (session, _) = await OpenFreshAsync("2011");
        var before = session.Profile!;

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("999999"));

        AssertProfileUnchanged(before, session.Profile!);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForRakKir2005_TwiceStillRefused_AndLeavesProfileUnchanged()
    {
        var (session, _) = await OpenFreshAsync("2005");
        var before = session.Profile!;

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));

        AssertProfileUnchanged(before, session.Profile!);
    }
}
