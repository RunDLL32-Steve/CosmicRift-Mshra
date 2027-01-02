using System.Text.Json.Nodes;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F261 acceptance on the original-derived station path only: ITM/Rogue_mp.itm row 193 (id 61,
/// "Turbo AfterBurners") through <see cref="OriginalStationBuilder.Build"/>, <see cref="UpgradeEffects.Apply"/>
/// and <see cref="StationProfileSession.BuyUpgradeAsync"/>. The raw row is pinned by
/// <c>OriginalSkithzarHullAfterburnerTests</c> and the shipped trading_outpost.json cases by
/// <c>SixEquipmentUpgradesTests</c>; neither is duplicated here. No production change is expected.
/// Slot exclusivity against Super/Hyper AfterBurners, stacking and native acceptance remain open under RT-F048.
/// Tests skip, never pass, without the pinned original assets.
/// </summary>
public sealed class TurboAfterBurnersRtF261Tests
{
    private static OriginalHullCatalog Hulls => OriginalHullCatalog.Load(OriginalAssets.Root!);

    private static StationDefinition BuiltStation() =>
        OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);

    private static async Task<(StationProfileSession Session, StationDefinition Station)> OpenPilotAsync(
        string profileId, string hullName, long wallet)
    {
        var hull = Hulls.ByName(hullName);
        var node = JsonNode.Parse(BuiltStation().ToJson())!.AsObject();
        node["startingWallet"] = wallet; // NEW fixture wallet, not original data; Build() itself starts at 0.
        var station = StationDefinition.FromJson(node.ToJsonString());
        var session = new StationProfileSession(new InMemoryProfileRepository(), station,
            OriginalShipBuilder.HullId(hull), hull.StopWeight.Value);
        Assert.True((await session.OpenOrCreateAsync(profileId)).Succeeded);
        Assert.Equal(wallet, session.Profile!.Wallet);
        return (session, station);
    }

    [RequiresOriginalAssetsFact]
    public void StationEntry61HasOriginalNamePricesHeldCategoryFamilyAndEffect()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "61");
        Assert.Equal("Turbo AfterBurners", upgrade.Name);
        Assert.Equal(2500L, upgrade.Price);
        Assert.Equal(1500L, upgrade.Sell);
        Assert.Equal(14, upgrade.HeldCategory);
        Assert.Equal("Engine Mods", upgrade.Family);
        Assert.Equal(0.075f, upgrade.Effect.HyperMaximumSpeed, 6);
        Assert.Equal(0f, upgrade.Effect.MaximumSpeed);
        Assert.Equal(0f, upgrade.Effect.ForwardThrust);
        Assert.Equal(0f, upgrade.Effect.RotationSpeed);
        Assert.Equal(0f, upgrade.Effect.ExtraEnergy);
        Assert.Equal(0f, upgrade.Effect.ExtraEnergyPerSecond);
    }

    [RequiresOriginalAssetsFact]
    public void EffectScalesOnlyHyperMaximumSpeedBy1075OnSkithist()
    {
        var hull = Hulls.ByName("Skithist");
        Assert.Equal(2001, hull.VehicleId);
        Assert.Equal("2001", OriginalShipBuilder.HullId(hull));
        var baseShip = OriginalShipBuilder.Ship(hull, OriginalItemCatalog.Load(OriginalAssets.Root!));
        Assert.NotNull(baseShip.Hyper);
        var upgraded = UpgradeEffects.Apply(baseShip, BuiltStation(), ["61"]);
        Assert.NotNull(upgraded.Hyper);
        Assert.Equal(baseShip.Hyper!.MaximumSpeed * 1.075f, upgraded.Hyper!.MaximumSpeed, 3);
        Assert.Equal(baseShip.Physics.MaximumSpeed, upgraded.Physics.MaximumSpeed);
        Assert.Equal(baseShip.Physics.ForwardThrust, upgraded.Physics.ForwardThrust);
        Assert.Equal(baseShip.Hyper.ForwardThrust, upgraded.Hyper.ForwardThrust);
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistWithExactWalletBuys61ThenDuplicateIsAlreadyOwned()
    {
        var (session, station) = await OpenPilotAsync("f261-skithist-exact", "Skithist", 2500);
        Assert.Equal("2001", session.Profile!.ShipHullId);
        var bought = await session.BuyUpgradeAsync("61", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(0L, session.Profile.Wallet);
        Assert.Contains("61", session.Profile.Upgrades);

        var again = await session.BuyUpgradeAsync("61", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, again.Status);
        Assert.Equal(RejectionReason.UpgradeAlreadyOwned, again.Reason);
        Assert.Equal(0L, session.Profile.Wallet);
        Assert.Equal(["61"], session.Profile.Upgrades);
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistOneCreditShortIsInsufficientFundsAndOwnsNothing()
    {
        var (session, station) = await OpenPilotAsync("f261-skithist-poor", "Skithist", 2499);
        var result = await session.BuyUpgradeAsync("61", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.InsufficientFunds, result.Reason);
        Assert.Equal(2499L, session.Profile!.Wallet);
        Assert.DoesNotContain("61", session.Profile.Upgrades);
    }

    [RequiresOriginalAssetsFact]
    public async Task HornetTerranPilotBuys61WithNoHullGate()
    {
        var (session, station) = await OpenPilotAsync("f261-hornet", "Hornet", 2500);
        Assert.Equal("2000", session.Profile!.ShipHullId);
        var bought = await session.BuyUpgradeAsync("61", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(0L, session.Profile.Wallet);
        Assert.Contains("61", session.Profile.Upgrades);
    }
}
