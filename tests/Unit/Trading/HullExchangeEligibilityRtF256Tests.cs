using System.Text.Json.Nodes;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F256: Zag'Gir (ITM/Rogue_mp.itm row 188, id 56, f[5] "9|6|5", f[8]=15000) hull-exchange eligibility and
/// purchase through <see cref="OriginalShipBuilder.StationShips"/> and <see cref="StationProfileSession.BuyShipAsync"/>.
/// Raw values are pinned in <c>OriginalHullExchangeItemTests</c>; this tests the feature using them. Skipped, never
/// passed, without the pinned original assets. No hull switching, loadout, resale or UI behavior is asserted.
/// </summary>
public sealed class HullExchangeEligibilityRtF256Tests
{
    private const string ZagGir = "2009";
    private const string RakKir = "2005";
    private const string Hornet = "2000";
    private const long ZagGirPrice = 15000;

    private static StationDefinition FundedStation(long startingWallet)
    {
        var station = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        var json = JsonNode.Parse(station.ToJson())!.AsObject();
        json["startingWallet"] = startingWallet; // NEW test fixture wallet
        return StationDefinition.FromJson(json.ToJsonString());
    }

    private static async Task<(StationProfileSession Session, StationDefinition Station)> OpenPilotAsync(string startingHull, long wallet, string profileId)
    {
        var station = FundedStation(wallet);
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, startingHull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(profileId)).Succeeded);
        return (session, station);
    }

    [RequiresOriginalAssetsFact]
    public void StationShipsListsTwelveHullsWithZagGirAtRawPriceAndRequirements()
    {
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!);
        // RPG/Rogue.rpg rows 1-12: skill id in f[1], vehicle id in f[3].
        Assert.Equal((9, 2008), (hulls.ByName("Zap'Pir").SkillId, hulls.ByName("Zap'Pir").VehicleId));
        Assert.Equal((6, 2006), (hulls.ByName("Rip'Pir").SkillId, hulls.ByName("Rip'Pir").VehicleId));
        Assert.Equal((5, 2005), (hulls.ByName("Rak'Kir").SkillId, hulls.ByName("Rak'Kir").VehicleId));
        Assert.Equal((10, 2009), (hulls.ByName("Zag'Gir").SkillId, hulls.ByName("Zag'Gir").VehicleId));

        var ships = OriginalShipBuilder.StationShips(hulls, OriginalItemCatalog.Load(OriginalAssets.Root!));
        Assert.Equal(12, ships.Count);
        var zagGir = Assert.Single(ships, s => s.Name == "Zag'Gir");
        Assert.Equal(ZagGir, zagGir.HullId);
        Assert.Equal(ZagGirPrice, zagGir.Price);
        // ITM f[5] "9|6|5" in f[5] order, not the f[31] exchange copy "5|6|9".
        Assert.Equal(new[] { "2008", "2006", "2005" }, zagGir.RequiresOneOf);
        Assert.DoesNotContain(OriginalShipBuilder.LegacyStarterHullId, zagGir.RequiresOneOf!);
        Assert.DoesNotContain(ZagGir, zagGir.RequiresOneOf!);
        Assert.NotEqual(OriginalShipBuilder.LegacyStarterHullId, ZagGir);
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziRakKirPilotBuysZagGirOnceAtFullPriceAndActiveHullStaysRakKir()
    {
        var (session, station) = await OpenPilotAsync(RakKir, 40000, "rt-f256-grazi-funded");
        Assert.Equal(40000, session.Profile!.Wallet);
        Assert.Equal(RakKir, session.Profile.ShipHullId);

        var bought = await session.BuyShipAsync(ZagGir, station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(25000, session.Profile!.Wallet);
        Assert.Contains(ZagGir, session.Profile.OwnedShips.Keys);
        Assert.Equal(RakKir, session.Profile.ShipHullId);

        var again = await session.BuyShipAsync(ZagGir, station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, again.Status);
        Assert.Equal(RejectionReason.ShipAlreadyOwned, again.Reason);
        Assert.Equal(25000, session.Profile!.Wallet);
        Assert.Equal(RakKir, session.Profile.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranHornetPilotCannotBuyZagGir()
    {
        var (session, station) = await OpenPilotAsync(Hornet, 40000, "rt-f256-terran-funded");
        var bought = await session.BuyShipAsync(ZagGir, station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, bought.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, bought.Reason);
        Assert.Equal(40000, session.Profile!.Wallet);
        Assert.DoesNotContain(ZagGir, session.Profile.OwnedShips.Keys);
        Assert.Equal(Hornet, session.Profile.ShipHullId);

        // Repeated refusal changes nothing.
        Assert.Equal(RejectionReason.ShipRequirementNotMet, (await session.BuyShipAsync(ZagGir, station.X, station.Y)).Reason);
        Assert.Equal(40000, session.Profile!.Wallet);
        Assert.DoesNotContain(ZagGir, session.Profile.OwnedShips.Keys);
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziRakKirPilotOneCreditShortIsRefusedWithFundsUnchanged()
    {
        var (session, station) = await OpenPilotAsync(RakKir, 14999, "rt-f256-grazi-short");
        var bought = await session.BuyShipAsync(ZagGir, station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, bought.Status);
        Assert.Equal(RejectionReason.InsufficientFunds, bought.Reason);
        Assert.Equal(14999, session.Profile!.Wallet);
        Assert.DoesNotContain(ZagGir, session.Profile.OwnedShips.Keys);
        Assert.Equal(RakKir, session.Profile.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziRakKirPilotWithExactlyThePriceBuysZagGirAndIsLeftWithZero()
    {
        var (session, station) = await OpenPilotAsync(RakKir, ZagGirPrice, "rt-f256-grazi-exact");
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync(ZagGir, station.X, station.Y)).Status);
        Assert.Equal(0, session.Profile!.Wallet);
        Assert.Contains(ZagGir, session.Profile.OwnedShips.Keys);
        Assert.Equal(RakKir, session.Profile.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task BuyingZagGirFarFromStationIsDeniedForGraziAndTerranPilots()
    {
        var (grazi, graziStation) = await OpenPilotAsync(RakKir, 40000, "rt-f256-grazi-far");
        var farGrazi = await grazi.BuyShipAsync(ZagGir, graziStation.X + 10000, graziStation.Y);
        Assert.Equal(TransactionStatus.Rejected, farGrazi.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, farGrazi.Reason);
        Assert.Equal(40000, grazi.Profile!.Wallet);
        Assert.DoesNotContain(ZagGir, grazi.Profile.OwnedShips.Keys);

        // Proximity is checked before requirement: a far Terran pilot is denied on access, not requirement.
        var (terran, terranStation) = await OpenPilotAsync(Hornet, 40000, "rt-f256-terran-far");
        var farTerran = await terran.BuyShipAsync(ZagGir, terranStation.X + 10000, terranStation.Y);
        Assert.Equal(TransactionStatus.Rejected, farTerran.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, farTerran.Reason);
        Assert.Equal(40000, terran.Profile!.Wallet);
        Assert.DoesNotContain(ZagGir, terran.Profile.OwnedShips.Keys);

        // A far refusal does not consume the purchase: docked, the Grazi pilot still buys.
        Assert.Equal(TransactionStatus.Applied, (await grazi.BuyShipAsync(ZagGir, graziStation.X, graziStation.Y)).Status);
        Assert.Equal(25000, grazi.Profile!.Wallet);
    }
}
