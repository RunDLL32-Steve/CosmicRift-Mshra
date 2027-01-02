using System.Text.Json.Nodes;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind372By51eaef4e
{
    private static StationDefinition BuildStation() =>
        OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);

    private static StationDefinition FundedStation(long wallet)
    {
        var node = JsonNode.Parse(BuildStation().ToJson())!.AsObject();
        node["startingWallet"] = wallet;
        return StationDefinition.FromJson(node.ToJsonString());
    }

    private static async Task<StationProfileSession> OpenAsync(
        InMemoryProfileRepository repo, StationDefinition station, string hullName, string profileId)
    {
        var hull = OriginalHullCatalog.Load(OriginalAssets.Root!).ByName(hullName);
        var session = new StationProfileSession(
            repo, station, OriginalShipBuilder.HullId(hull), hull.StopWeight.Value);
        Assert.True((await session.OpenOrCreateAsync(profileId)).Succeeded);
        return session;
    }

    [RequiresOriginalAssetsFact]
    public void StationEntry_MatchesRawRow193()
    {
        var upgrade = BuildStation().Upgrades.Single(u => u.Id == "61");
        Assert.Equal("61", upgrade.Id);
        Assert.Equal("Turbo AfterBurners", upgrade.Name);
        Assert.Equal(2500L, upgrade.Price);
        Assert.Equal(1500L, upgrade.Sell!.Value);
        Assert.Equal(14, upgrade.HeldCategory);
        Assert.Equal("Engine Mods", upgrade.Family);
        Assert.Equal(0.075f, upgrade.Effect.HyperMaximumSpeed);
        Assert.Equal(0f, upgrade.Effect.MaximumSpeed);
        Assert.Equal(0f, upgrade.Effect.ForwardThrust);
        Assert.Equal(0f, upgrade.Effect.RotationSpeed);
        Assert.Equal(0f, upgrade.Effect.ExtraEnergy);
        Assert.Equal(0f, upgrade.Effect.ExtraEnergyPerSecond);
    }

    [RequiresOriginalAssetsFact]
    public void Apply_Skithist_ScalesOnlyHyperMaximumSpeed()
    {
        var station = BuildStation();
        var hull = OriginalHullCatalog.Load(OriginalAssets.Root!).ByName("Skithist");
        Assert.Equal(2001, hull.VehicleId);
        Assert.Equal("2001", OriginalShipBuilder.HullId(hull));
        var baseShip = OriginalShipBuilder.Ship(hull, OriginalItemCatalog.Load(OriginalAssets.Root!));
        Assert.NotNull(baseShip.Hyper);
        var physicsSpeed = baseShip.Physics.MaximumSpeed;
        var physicsThrust = baseShip.Physics.ForwardThrust;
        var hyperThrust = baseShip.Hyper.ForwardThrust;
        var hyperSpeed = baseShip.Hyper.MaximumSpeed;

        var upgraded = UpgradeEffects.Apply(baseShip, station, ["61"]);

        Assert.NotNull(upgraded.Hyper);
        Assert.Equal(hyperSpeed * 1.075f, upgraded.Hyper.MaximumSpeed, 3);
        Assert.Equal(physicsSpeed, upgraded.Physics.MaximumSpeed);
        Assert.Equal(physicsThrust, upgraded.Physics.ForwardThrust);
        Assert.Equal(hyperThrust, upgraded.Hyper.ForwardThrust);
    }

    [RequiresOriginalAssetsFact]
    public async Task Buy_Skithist_ExactPrice_AppliesAndDrainsWallet()
    {
        var station = FundedStation(2500);
        var hull = OriginalHullCatalog.Load(OriginalAssets.Root!).ByName("Skithist");
        Assert.Equal(2001, hull.VehicleId);
        Assert.Equal("2001", OriginalShipBuilder.HullId(hull));
        var session = new StationProfileSession(
            new InMemoryProfileRepository(), station, OriginalShipBuilder.HullId(hull), hull.StopWeight.Value);
        Assert.True((await session.OpenOrCreateAsync("rt-f261-skithist-exact")).Succeeded);

        var result = await session.BuyUpgradeAsync("61", station.X, station.Y);

        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(0L, result.WalletAfter);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Contains("61", session.Profile.Upgrades);
    }

    [RequiresOriginalAssetsFact]
    public async Task Buy_Skithist_Again_IsRejectedAlreadyOwned()
    {
        var station = FundedStation(2500);
        var session = await OpenAsync(
            new InMemoryProfileRepository(), station, "Skithist", "rt-f261-skithist-duplicate");
        var hull = OriginalHullCatalog.Load(OriginalAssets.Root!).ByName("Skithist");
        Assert.Equal("2001", OriginalShipBuilder.HullId(hull));

        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync("61", station.X, station.Y)).Status);
        var second = await session.BuyUpgradeAsync("61", station.X, station.Y);

        Assert.Equal(TransactionStatus.Rejected, second.Status);
        Assert.Equal(RejectionReason.UpgradeAlreadyOwned, second.Reason);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Equal(["61"], session.Profile.Upgrades.ToArray());
    }

    [RequiresOriginalAssetsFact]
    public async Task Buy_Skithist_OneCreditShort_IsRejectedInsufficientFunds()
    {
        var station = FundedStation(2499);
        var session = await OpenAsync(
            new InMemoryProfileRepository(), station, "Skithist", "rt-f261-skithist-short");

        var result = await session.BuyUpgradeAsync("61", station.X, station.Y);

        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.InsufficientFunds, result.Reason);
        Assert.Equal(2499L, session.Profile!.Wallet);
        Assert.DoesNotContain("61", session.Profile.Upgrades);
    }

    [RequiresOriginalAssetsFact]
    public async Task Buy_Hornet_WithoutHullGate_Applies()
    {
        var station = FundedStation(2500);
        var hull = OriginalHullCatalog.Load(OriginalAssets.Root!).ByName("Hornet");
        Assert.Equal(2000, hull.VehicleId);
        Assert.Equal("2000", OriginalShipBuilder.HullId(hull));
        var session = await OpenAsync(new InMemoryProfileRepository(), station, "Hornet", "rt-f261-hornet");

        var result = await session.BuyUpgradeAsync("61", station.X, station.Y);

        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Contains("61", session.Profile.Upgrades);
    }

    [RequiresOriginalAssetsFact]
    public async Task ReopenedProfile_KeepsTurboAfterBurnersPurchase()
    {
        var repo = new InMemoryProfileRepository();
        var station = FundedStation(2500);
        var hull = OriginalHullCatalog.Load(OriginalAssets.Root!).ByName("Skithist");
        Assert.Equal("2001", OriginalShipBuilder.HullId(hull));
        var session = new StationProfileSession(
            repo, station, OriginalShipBuilder.HullId(hull), hull.StopWeight.Value);
        Assert.True((await session.OpenOrCreateAsync("rt-f261-skithist-reload")).Succeeded);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync("61", station.X, station.Y)).Status);

        var reopened = new StationProfileSession(
            repo, station, OriginalShipBuilder.HullId(hull), hull.StopWeight.Value);
        Assert.True((await reopened.OpenOrCreateAsync("rt-f261-skithist-reload")).Succeeded);

        Assert.Equal(0L, reopened.Profile!.Wallet);
        Assert.Contains("61", reopened.Profile.Upgrades);
    }

    [RequiresOriginalAssetsFact]
    public void Apply_DuplicateOwnedId_ScalesOnce()
    {
        var station = BuildStation();
        var hull = OriginalHullCatalog.Load(OriginalAssets.Root!).ByName("Skithist");
        Assert.Equal(2001, hull.VehicleId);
        var baseShip = OriginalShipBuilder.Ship(hull, OriginalItemCatalog.Load(OriginalAssets.Root!));
        Assert.NotNull(baseShip.Hyper);
        var physicsSpeed = baseShip.Physics.MaximumSpeed;
        var physicsThrust = baseShip.Physics.ForwardThrust;
        var hyperThrust = baseShip.Hyper.ForwardThrust;
        var hyperSpeed = baseShip.Hyper.MaximumSpeed;

        var upgraded = UpgradeEffects.Apply(baseShip, station, ["61", "61"]);

        Assert.NotNull(upgraded.Hyper);
        Assert.Equal(hyperSpeed * 1.075f, upgraded.Hyper.MaximumSpeed, 3);
        Assert.Equal(physicsSpeed, upgraded.Physics.MaximumSpeed);
        Assert.Equal(physicsThrust, upgraded.Physics.ForwardThrust);
        Assert.Equal(hyperThrust, upgraded.Hyper.ForwardThrust);
    }

    [RequiresOriginalAssetsFact]
    public void Apply_DoesNotMutateBaseShipOrCallerList()
    {
        var station = BuildStation();
        var hull = OriginalHullCatalog.Load(OriginalAssets.Root!).ByName("Skithist");
        Assert.Equal(2001, hull.VehicleId);
        var baseShip = OriginalShipBuilder.Ship(hull, OriginalItemCatalog.Load(OriginalAssets.Root!));
        Assert.NotNull(baseShip.Hyper);
        var physicsSpeed = baseShip.Physics.MaximumSpeed;
        var physicsThrust = baseShip.Physics.ForwardThrust;
        var hyperThrust = baseShip.Hyper.ForwardThrust;
        var hyperSpeed = baseShip.Hyper.MaximumSpeed;

        var owned = new List<string> { "61" };
        var upgraded = UpgradeEffects.Apply(baseShip, station, owned);
        owned.Clear();

        Assert.NotNull(upgraded.Hyper);
        Assert.Equal(hyperSpeed * 1.075f, upgraded.Hyper.MaximumSpeed, 3);
        Assert.Equal(hyperSpeed, baseShip.Hyper.MaximumSpeed);
        Assert.Equal(physicsSpeed, baseShip.Physics.MaximumSpeed);
        Assert.Equal(physicsThrust, baseShip.Physics.ForwardThrust);
        Assert.Equal(hyperThrust, baseShip.Hyper.ForwardThrust);
    }
}
