using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind329Bydcf738672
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
    public void ShippedDefenseCatalog_NullKillStation405_DeathRayCannonMatchesRow95()
    {
        var catalog = DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));
        var kind = catalog.OtherKinds.Single(k => k.VehicleId == "405");

        Assert.Equal("Null Kill Station", kind.Name);
        Assert.Equal(90, kind.FireIntervalTicks);

        var cannon = kind.Cannon;
        Assert.NotNull(cannon);
        Assert.Equal("1037", cannon!.Id);
        Assert.Equal("DeathRay", cannon.Name);
        Assert.Equal(400f, cannon.MuzzleVelocity);
        Assert.Equal(12f, cannon.ProjectileRadius);
        Assert.Equal(20f, cannon.Damage);
        Assert.Equal((float?)750f, cannon.ShieldDrain);
        Assert.Equal((DamageType?)DamageType.Energy, cannon.DamageType);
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
        var station = LoadStation();
        var session = await FreshProfileAsync(station, "2011");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("999999"));
        AssertUnchanged(session, wallet, upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForRakKir2005_TwiceStillRefused_AndLeavesProfileUnchanged()
    {
        var station = LoadStation();
        var session = await FreshProfileAsync(station, "2005");
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("1035"));
        AssertUnchanged(session, wallet, upgrades);
    }
}
