using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind329By1eaa53092
{
    private static string Data(params string[] path) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. path]));

    private static StationDefinition LoadStation() => StationDefinition.FromJson(Data("stations", "trading_outpost.json"));

    private static DefenseSatelliteCatalog LoadDefenses() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    [Fact]
    public void ShippedStation_HeavyMassDriver1035_AndAmmo2015_AreEachListedOnce()
    {
        var station = LoadStation();

        Assert.Single(station.Weapons, w => w.Id == "1035");
        Assert.Single(station.Ammunition, a => a.Id == "2015");
    }

    [Fact]
    public void ShippedStation_WeaponAndAmmunitionIds_AreUnique()
    {
        var station = LoadStation();

        Assert.Equal(station.Weapons.Select(w => w.Id).Distinct(StringComparer.Ordinal).Count(), station.Weapons.Count);
        Assert.Equal(station.Ammunition.Select(a => a.Id).Distinct(StringComparer.Ordinal).Count(), station.Ammunition.Count);
    }

    [Fact]
    public void ShippedDefenseCatalog_OtherKindVehicleIds_AreUnique()
    {
        var catalog = LoadDefenses();

        Assert.Equal(catalog.OtherKinds.Select(k => k.VehicleId).Distinct(StringComparer.Ordinal).Count(), catalog.OtherKinds.Count);
        Assert.Single(catalog.OtherKinds, k => k.VehicleId == "405");
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_ForExcelsior2011_TwiceStillNone_AndLeavesProfileUnchanged()
    {
        var station = LoadStation();
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, "2011", TestCargo.Capacity);
        var outcome = await session.OpenOrCreateAsync("blind329-extra-" + Guid.NewGuid().ToString("N"));
        Assert.True(outcome.Succeeded);
        var before = session.Profile!;

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("1035"));

        Assert.Equal(before.Wallet, session.Profile!.Wallet);
        Assert.Equal(before.Upgrades, session.Profile.Upgrades);
    }
}
