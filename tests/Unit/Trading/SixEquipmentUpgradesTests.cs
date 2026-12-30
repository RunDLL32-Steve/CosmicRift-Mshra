using System.Text.Json.Nodes;
using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// M2-11 acceptance: the six upgrades chosen by the owner (2026-12-29), prices and effects from the shipped
/// data/stations/trading_outpost.json. Not native acceptance of RT-F048.
/// </summary>
public sealed class SixEquipmentUpgradesTests
{
    private static readonly string[] Order = ["61", "2", "7", "9", "4", "25"];

    private static StationDefinition LoadStation(long? startingWallet = null)
    {
        var json = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")))!.AsObject();
        if (startingWallet is not null) json["startingWallet"] = startingWallet.Value; // NEW fixture wallet
        return StationDefinition.FromJson(json.ToJsonString());
    }

    private static ShipDefinition BaseShip() => new()
    {
        Physics = new ShipPhysics { ForwardThrust = 10000, ReverseThrust = 10000, MaximumSpeed = 1000, RotationSpeed = 4f },
        Hyper = new ShipHyper { ForwardThrust = 12000, ReverseThrust = 12000, MaximumSpeed = 1100, EnergyPerSecond = 100 },
        Reactor = new ShipReactor { MaximumEnergy = 1000, EnergyRegenerationPerSecond = 100 },
    };

    private static ShipDefinition Only(StationDefinition station, string id) => UpgradeEffects.Apply(BaseShip(), station, [id]);

    [Fact]
    public void Six_AreTheNamedRows_WithOriginalPricesCategoriesAndSingleEffects()
    {
        var station = LoadStation();
        var expected = new[]
        {
            ("61", "Turbo AfterBurners", 2500L, 1500L, 14), ("2", "TurboBoosters", 5000L, 3000L, 14),
            ("7", "Turbo Maneuver Thrusters", 5000L, 3000L, 13), ("9", "Turbo Capacitor", 7500L, 5000L, 12),
            ("4", "Duraplas Armor", 5000L, 0L, 11), ("25", "Hyper Jump", 2500L, 1000L, 18),
        };
        foreach (var (id, name, price, sell, category) in expected)
        {
            var upgrade = station.Upgrades.Single(u => u.Id == id);
            Assert.Equal((name, price, sell, category), (upgrade.Name, upgrade.Price, upgrade.Sell, upgrade.HeldCategory));
        }
        Assert.Equal(27500L, expected.Sum(e => e.Item3));

        Assert.Equal(1100 * 1.075f, Only(station, "61").Hyper!.MaximumSpeed, 3);
        var boosters = Only(station, "2");
        Assert.Equal(1000 * 1.05f, boosters.Physics.MaximumSpeed, 3);
        Assert.Equal(1100 * 1.05f, boosters.Hyper!.MaximumSpeed, 3);
        Assert.Equal(98.5f, boosters.Reactor.EnergyRegenerationPerSecond, 3);
        var maneuver = Only(station, "7");
        Assert.Equal(4f * 1.05f, maneuver.Physics.RotationSpeed, 3);
        Assert.Equal(99f, maneuver.Reactor.EnergyRegenerationPerSecond, 3);
        Assert.Equal(1150f, Only(station, "9").Reactor.MaximumEnergy, 3);
        var armor = Only(station, "4");
        Assert.Equal(10000 * 0.98f, armor.Physics.ForwardThrust, 3);
        Assert.Equal(1000 * 0.925f, armor.Physics.MaximumSpeed, 3);
        Assert.Equal(0.045f, armor.Defense.Armor!.Kinetic.Reduction, 4);
        Assert.Equal(0.025f, armor.Defense.Armor.Explosive.Reduction, 4);
        Assert.Equal(0.015f, armor.Defense.Armor.Energy.Reduction, 4);
        Assert.Equal(BaseShip(), Only(station, "25")); // grants the ability only
        Assert.Contains(station.WarpAbilities, a => a.UpgradeId == "25");
    }

    [Fact]
    public async Task BuyAllSix_InOrder_DrainsExactly27500_AndKeepsBothEngineUpgrades()
    {
        var station = LoadStation(27500);
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("m2-11-pilot")).Succeeded);
        foreach (var id in Order)
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(id, station.X, station.Y)).Status);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Equal(Order.Order(StringComparer.Ordinal), session.Profile.Upgrades.Order(StringComparer.Ordinal));
        // TurboBoosters (5000) outranks Turbo AfterBurners (2500) in held category 14.
        Assert.Equal(["2", "25", "4", "7", "9"], UpgradeEffects.Active(station, session.Profile.Upgrades).Select(u => u.Id).Order(StringComparer.Ordinal));
        var upgraded = UpgradeEffects.Apply(BaseShip(), station, session.Profile.Upgrades);
        // TurboBoosters +0.05 and Duraplas Armor -0.075 on the boost; fractions sum, then scale once.
        Assert.Equal(1100 * (1 + 0.05f - 0.075f), upgraded.Hyper!.MaximumSpeed, 3);
        Assert.Equal(1000 * (1 + 0.05f - 0.075f), upgraded.Physics.MaximumSpeed, 3);
        // Engine slot alone: only TurboBoosters is active, not AfterBurners and not their sum.
        var engines = UpgradeEffects.Apply(BaseShip(), station, ["61", "2"]);
        Assert.Equal(1100 * 1.05f, engines.Hyper!.MaximumSpeed, 3);
        Assert.Equal(1000 * 1.05f, engines.Physics.MaximumSpeed, 3);
    }

    [Fact]
    public async Task CheaperEngineUpgrade_IsRefusedWhilePricierOneIsOwned_AndCostsNothing()
    {
        var station = LoadStation(10000);
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("m2-11-refusal")).Succeeded);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync("2", station.X, station.Y)).Status);
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal("61"));
        Assert.Equal(RejectionReason.UpgradeSlotHeld, (await session.BuyUpgradeAsync("61", station.X, station.Y)).Reason);
        Assert.Equal(5000L, session.Profile!.Wallet);
        Assert.Equal(["2"], session.Profile.Upgrades);
    }

    [Fact]
    public async Task SellingBoosters_Pays3000_AndReactivatesAfterBurners_AndArmorSellsForZero()
    {
        var station = LoadStation(27500);
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("m2-11-sell")).Succeeded);
        foreach (var id in Order)
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(id, station.X, station.Y)).Status);
        var sold = await session.SellUpgradeAsync("2", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, sold.Status);
        Assert.Equal(3000L, sold.CurrencyDelta);
        Assert.Equal(3000L, session.Profile!.Wallet);
        Assert.DoesNotContain("2", session.Profile.Upgrades);
        Assert.Equal("61", UpgradeEffects.Active(station, session.Profile.Upgrades).Single(u => u.HeldCategory == 14).Id);
        var armor = await session.SellUpgradeAsync("4", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, armor.Status);
        Assert.Equal(0L, armor.CurrencyDelta);
        Assert.Equal(3000L, session.Profile.Wallet);
        Assert.DoesNotContain("4", session.Profile.Upgrades);
    }

    [Fact]
    public async Task ReloadedProfile_KeepsTheSameUpgradesActiveSetAndCredits()
    {
        var repo = new InMemoryProfileRepository();
        var station = LoadStation(27500);
        var session = new StationProfileSession(repo, station, "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("m2-11-reload")).Succeeded);
        foreach (var id in Order)
            Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync(id, station.X, station.Y)).Status);
        var before = (session.Profile!.Wallet, UpgradeEffects.Active(station, session.Profile.Upgrades).Select(u => u.Id).ToArray());
        var reopened = new StationProfileSession(repo, station, "starter_interceptor", TestCargo.Capacity);
        Assert.True((await reopened.OpenOrCreateAsync("m2-11-reload")).Succeeded);
        Assert.Equal(before.Item1, reopened.Profile!.Wallet);
        Assert.Equal(before.Item2, UpgradeEffects.Active(station, reopened.Profile.Upgrades).Select(u => u.Id));
        Assert.Equal(Order.Order(StringComparer.Ordinal), reopened.Profile.Upgrades.Order(StringComparer.Ordinal));
    }
}
