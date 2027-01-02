using System.Text.Json.Nodes;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// Independent blind tests for PR 272 (card 370): Zag'Gir (2009) hull exchange
/// eligibility and purchase. Written from the H try specification only.
/// </summary>
public sealed class Blind370By3c398495
{
    private static StationDefinition StationWithWallet(long wallet)
    {
        var built = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        var json = JsonNode.Parse(built.ToJson())!.AsObject();
        json["startingWallet"] = wallet;
        return StationDefinition.FromJson(json.ToJsonString());
    }

    private static async Task<(StationProfileSession Session, StationDefinition Station, InMemoryProfileRepository Repo)>
        OpenAsync(string startingHull, long wallet, string profileId, InMemoryProfileRepository? repo = null, StationDefinition? station = null)
    {
        var repository = repo ?? new InMemoryProfileRepository();
        var stationDefinition = station ?? StationWithWallet(wallet);
        var session = new StationProfileSession(repository, stationDefinition, startingHull, TestCargo.Capacity);
        var opened = await session.OpenOrCreateAsync(profileId);
        Assert.True(opened.Succeeded, opened.Message);
        return (session, stationDefinition, repository);
    }

    private static void AssertOwnedExactly(StationProfileSession session, params string[] hullIds)
    {
        Assert.NotNull(session.Profile);
        Assert.Equal(hullIds.OrderBy(h => h, StringComparer.Ordinal).ToArray(),
            session.Profile!.OwnedShips.Keys.ToArray());
    }

    [RequiresOriginalAssetsFact]
    public void StationShipsListsZagGirAtRawPriceRequiringF5HullsInOrder()
    {
        var ships = OriginalShipBuilder.StationShips(
            OriginalHullCatalog.Load(OriginalAssets.Root!), OriginalItemCatalog.Load(OriginalAssets.Root!));
        Assert.Equal(12, ships.Count);
        var zagGir = Assert.Single(ships, s => s.HullId == "2009");
        Assert.Equal("Zag'Gir", zagGir.Name);
        Assert.Equal(15000L, zagGir.Price);
        Assert.Equal(new[] { "2008", "2006", "2005" }, zagGir.RequiresOneOf);
        Assert.DoesNotContain(OriginalShipBuilder.LegacyStarterHullId, zagGir.RequiresOneOf!);
        Assert.DoesNotContain("2009", zagGir.RequiresOneOf!);
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziRakKirPilotBuysZagGirFor15000AndKeepsActiveHull()
    {
        var (session, station, _) = await OpenAsync("2005", 40000, "blind370-ac02");
        var result = await session.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(RejectionReason.None, result.Reason);
        Assert.Equal(25000L, session.Profile!.Wallet);
        AssertOwnedExactly(session, "2005", "2009");
        Assert.Equal("2005", session.Profile!.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task RepeatedZagGirPurchaseIsRejectedAsAlreadyOwned()
    {
        var (session, station, _) = await OpenAsync("2005", 40000, "blind370-ac03");
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync("2009", station.X, station.Y)).Status);
        var second = await session.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, second.Status);
        Assert.Equal(RejectionReason.ShipAlreadyOwned, second.Reason);
        Assert.Equal(25000L, session.Profile!.Wallet);
        AssertOwnedExactly(session, "2005", "2009");
        Assert.Equal("2005", session.Profile!.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranHornetPilotCannotBuyZagGir()
    {
        var (session, station, _) = await OpenAsync("2000", 40000, "blind370-ac04");
        var result = await session.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, result.Reason);
        Assert.Equal(40000L, session.Profile!.Wallet);
        AssertOwnedExactly(session, "2000");
        Assert.Equal("2000", session.Profile!.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task QualifyingGraziPilotOneCreditBelowPriceIsRejectedForFunds()
    {
        var (session, station, _) = await OpenAsync("2005", 14999, "blind370-ac05");
        var result = await session.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.InsufficientFunds, result.Reason);
        Assert.Equal(14999L, session.Profile!.Wallet);
        AssertOwnedExactly(session, "2005");
        Assert.Equal("2005", session.Profile!.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task BuyingZagGirFarFromTheStationIsDenied()
    {
        var (session, station, _) = await OpenAsync("2005", 40000, "blind370-ac06");
        var result = await session.BuyShipAsync("2009", station.X + 10000, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, result.Reason);
        Assert.Equal(40000L, session.Profile!.Wallet);
        AssertOwnedExactly(session, "2005");
        Assert.Equal("2005", session.Profile!.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task QualifyingGraziPilotWithExactlyThePriceBuysZagGir()
    {
        var (session, station, _) = await OpenAsync("2005", 15000, "blind370-ac07");
        var result = await session.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(RejectionReason.None, result.Reason);
        Assert.Equal(0L, session.Profile!.Wallet);
        AssertOwnedExactly(session, "2005", "2009");
        Assert.Equal("2005", session.Profile!.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task RequirementFailureTakesPrecedenceOverInsufficientFunds()
    {
        var (session, station, _) = await OpenAsync("2000", 0, "blind370-ac08");
        var result = await session.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, result.Reason);
        Assert.Equal(0L, session.Profile!.Wallet);
        AssertOwnedExactly(session, "2000");
        Assert.Equal("2000", session.Profile!.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task AlreadyOwnedTakesPrecedenceOverInsufficientFunds()
    {
        var (session, station, _) = await OpenAsync("2005", 15000, "blind370-ac09");
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync("2009", station.X, station.Y)).Status);
        var second = await session.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, second.Status);
        Assert.Equal(RejectionReason.ShipAlreadyOwned, second.Reason);
        Assert.Equal(0L, session.Profile!.Wallet);
        AssertOwnedExactly(session, "2005", "2009");
        Assert.Equal("2005", session.Profile!.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task ProximityTakesPrecedenceOverAlreadyOwned()
    {
        var (session, station, _) = await OpenAsync("2005", 40000, "blind370-ac10");
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync("2009", station.X, station.Y)).Status);
        var second = await session.BuyShipAsync("2009", station.X + 10000, station.Y);
        Assert.Equal(TransactionStatus.Rejected, second.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, second.Reason);
        Assert.Equal(25000L, session.Profile!.Wallet);
        AssertOwnedExactly(session, "2005", "2009");
        Assert.Equal("2005", session.Profile!.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task RestartedSessionOverSameRepositoryStillSeesZagGirAsOwned()
    {
        var (first, station, repo) = await OpenAsync("2005", 40000, "blind370-ac11");
        Assert.Equal(TransactionStatus.Applied, (await first.BuyShipAsync("2009", station.X, station.Y)).Status);

        var secondSession = new StationProfileSession(repo, station, "2005", TestCargo.Capacity);
        var reopened = await secondSession.OpenOrCreateAsync("blind370-ac11");
        Assert.True(reopened.Succeeded, reopened.Message);
        Assert.Equal(25000L, secondSession.Profile!.Wallet);
        Assert.Equal("2005", secondSession.Profile!.ShipHullId);

        var repeat = await secondSession.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, repeat.Status);
        Assert.Equal(RejectionReason.ShipAlreadyOwned, repeat.Reason);
        Assert.Equal(25000L, secondSession.Profile!.Wallet);
        AssertOwnedExactly(secondSession, "2005", "2009");
    }

    [RequiresOriginalAssetsFact]
    public void MutatingReturnedRequiresOneOfDoesNotChangeNextStationShipsCall()
    {
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!);
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var first = Assert.Single(OriginalShipBuilder.StationShips(hulls, items), s => s.HullId == "2009");
        if (first.RequiresOneOf is List<string> mutable)
        {
            mutable.Add("9999");
            Assert.Equal(new[] { "2008", "2006", "2005", "9999" }, mutable);
        }
        var second = Assert.Single(OriginalShipBuilder.StationShips(hulls, items), s => s.HullId == "2009");
        Assert.Equal(new[] { "2008", "2006", "2005" }, second.RequiresOneOf);
        Assert.Equal(15000L, second.Price);
    }
}
