using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind329By8d3deea22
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
    public void ShippedDefenseCatalog_NullKillStation405_DeathRayCannonMatchesRow95()
    {
        var catalog = DefenseSatelliteCatalog.FromJson(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "defenses", "defense_satellites.json")));
        var kind = catalog.OtherKinds.Single(k => k.VehicleId == "405");
        var cannon = kind.Cannon;

        Assert.Equal("Null Kill Station", kind.Name);
        Assert.Equal(90, kind.FireIntervalTicks);
        Assert.NotNull(cannon);
        Assert.Equal("1037", cannon!.Id);
        Assert.Equal("DeathRay", cannon.Name);
        Assert.Equal(400f, cannon.MuzzleVelocity);
        Assert.Equal(12f, cannon.ProjectileRadius);
        Assert.Equal(20f, cannon.Damage);
        Assert.NotNull(cannon.ShieldDrain);
        Assert.Equal(750f, cannon.ShieldDrain!.Value);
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
        var session = await OpenFreshAsync("2011", "blind329-unknown-2011");
        var walletBefore = session.Profile!.Wallet;
        var upgradesBefore = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("999999"));

        Assert.Equal(walletBefore, session.Profile!.Wallet);
        Assert.Equal(upgradesBefore, session.Profile.Upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForRakKir2005_TwiceStillRefused_AndLeavesProfileUnchanged()
    {
        var session = await OpenFreshAsync("2005", "blind329-rakkir-twice");
        var walletBefore = session.Profile!.Wallet;
        var upgradesBefore = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));

        Assert.Equal(walletBefore, session.Profile!.Wallet);
        Assert.Equal(upgradesBefore, session.Profile.Upgrades);
    }
}
