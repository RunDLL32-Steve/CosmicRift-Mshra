using System.Text.Json.Nodes;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind368By651c8c53
{
    private static IReadOnlyList<StationShip> StationShips() =>
        OriginalShipBuilder.StationShips(
            OriginalHullCatalog.Load(OriginalAssets.Root!),
            OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static StationShip Entry(string name) => StationShips().Single(s => s.Name == name);

    private static StationDefinition FundedStation(long startingWallet)
    {
        var station = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        var json = JsonNode.Parse(station.ToJson())!.AsObject();
        json["startingWallet"] = startingWallet;
        return StationDefinition.FromJson(json.ToJsonString());
    }

    private static async Task<(StationProfileSession Session, StationDefinition Funded)> OpenSessionAsync(string startingHull, long startingWallet)
    {
        var funded = FundedStation(startingWallet);
        var session = new StationProfileSession(new InMemoryProfileRepository(), funded, startingHull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(Guid.NewGuid().ToString("N"))).Succeeded);
        return (session, funded);
    }

    private static void AssertOwned(StationProfileSession session, string activeHull, long wallet, params string[] hullIds)
    {
        var profile = session.Profile!;
        Assert.Equal(activeHull, profile.ShipHullId);
        Assert.Equal(wallet, profile.Wallet);
        Assert.Equal(
            hullIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            profile.OwnedShips.Keys.OrderBy(id => id, StringComparer.Ordinal).ToArray());
    }

    [RequiresOriginalAssetsFact]
    public void RavagerStationShipUsesF5OrderPriceAndLegacyStarter()
    {
        var entry = Entry("Ravager");
        Assert.Equal("2012", entry.HullId);
        Assert.Equal(15000L, entry.Price);
        Assert.Equal(new[] { "2002", "2000", "2011", "starter_interceptor" }, entry.RequiresOneOf);
    }

    [RequiresOriginalAssetsFact]
    public void ExcelsiorStationShipUsesF5OrderPriceAndLegacyStarter()
    {
        var entry = Entry("Excelsior");
        Assert.Equal("2011", entry.HullId);
        Assert.Equal(15000L, entry.Price);
        Assert.Equal(new[] { "2002", "2000", "2012", "starter_interceptor" }, entry.RequiresOneOf);
    }

    [RequiresOriginalAssetsFact]
    public void RipPirStationShipUsesF5OrderPriceWithoutLegacyStarter()
    {
        var entry = Entry("Rip'Pir");
        Assert.Equal("2006", entry.HullId);
        Assert.Equal(15000L, entry.Price);
        Assert.Equal(new[] { "2005", "2008", "2009" }, entry.RequiresOneOf);
    }

    [RequiresOriginalAssetsFact]
    public void RakKirStationShipUsesF5OrderPriceWithoutLegacyStarter()
    {
        var entry = Entry("Rak'Kir");
        Assert.Equal("2005", entry.HullId);
        Assert.Equal(15000L, entry.Price);
        Assert.Equal(new[] { "2006", "2008", "2009" }, entry.RequiresOneOf);
    }

    [RequiresOriginalAssetsFact]
    public void ZapPirStationShipUsesF5OrderPriceWithoutLegacyStarter()
    {
        var entry = Entry("Zap'Pir");
        Assert.Equal("2008", entry.HullId);
        Assert.Equal(15000L, entry.Price);
        Assert.Equal(new[] { "2005", "2006", "2009" }, entry.RequiresOneOf);
    }

    [RequiresOriginalAssetsFact]
    public void ZagGirStationShipUsesF5OrderNotF31Copy()
    {
        var entry = Entry("Zag'Gir");
        Assert.Equal("2009", entry.HullId);
        Assert.Equal(15000L, entry.Price);
        Assert.Equal(new[] { "2008", "2006", "2005" }, entry.RequiresOneOf);
    }

    [RequiresOriginalAssetsFact]
    public void StationShipsReturnsTwelveWithSixInItemFileOrder()
    {
        var ships = StationShips();
        Assert.Equal(12, ships.Count);
        var names = new[] { "Ravager", "Excelsior", "Rip'Pir", "Rak'Kir", "Zap'Pir", "Zag'Gir" };
        Assert.Equal(names, ships.Where(s => names.Contains(s.Name)).Select(s => s.Name).ToArray());
    }

    [RequiresOriginalAssetsFact]
    public void NoStationShipRequiresItsOwnHullId()
    {
        var expected = new[]
        {
            ("Ravager", "2012"), ("Excelsior", "2011"), ("Rip'Pir", "2006"),
            ("Rak'Kir", "2005"), ("Zap'Pir", "2008"), ("Zag'Gir", "2009"),
        };
        foreach (var (name, hullId) in expected)
        {
            var entry = Entry(name);
            Assert.Equal(hullId, entry.HullId);
            Assert.NotNull(entry.RequiresOneOf);
            Assert.DoesNotContain(hullId, entry.RequiresOneOf!);
        }
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziPilotBuysZapPirFor15000AndKeepsActiveHull()
    {
        var (session, funded) = await OpenSessionAsync("2005", 40000);
        var result = await session.BuyShipAsync("2008", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(RejectionReason.None, result.Reason);
        AssertOwned(session, "2005", 25000, "2005", "2008");
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziPilotBuyingZapPirAgainIsAlreadyOwned()
    {
        var (session, funded) = await OpenSessionAsync("2005", 40000);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync("2008", funded.X, funded.Y)).Status);
        var second = await session.BuyShipAsync("2008", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, second.Status);
        Assert.Equal(RejectionReason.ShipAlreadyOwned, second.Reason);
        AssertOwned(session, "2005", 25000, "2005", "2008");
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranPilotBuysExcelsiorFor15000AndKeepsActiveHull()
    {
        var (session, funded) = await OpenSessionAsync("2000", 40000);
        var result = await session.BuyShipAsync("2011", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(RejectionReason.None, result.Reason);
        AssertOwned(session, "2000", 25000, "2000", "2011");
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranPilotCannotBuyZagGir()
    {
        var (session, funded) = await OpenSessionAsync("2000", 40000);
        var result = await session.BuyShipAsync("2009", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, result.Reason);
        AssertOwned(session, "2000", 40000, "2000");
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranPilotWith14999CannotBuyZagGirRequirementBeforeFunds()
    {
        var (session, funded) = await OpenSessionAsync("2000", 14999);
        var result = await session.BuyShipAsync("2009", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, result.Reason);
        AssertOwned(session, "2000", 14999, "2000");
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziPilotCannotBuyRavager()
    {
        var (session, funded) = await OpenSessionAsync("2005", 40000);
        var result = await session.BuyShipAsync("2012", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, result.Reason);
        AssertOwned(session, "2005", 40000, "2005");
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranAspWith14999CannotBuyRavagerInsufficientFunds()
    {
        var (session, funded) = await OpenSessionAsync("2002", 14999);
        var result = await session.BuyShipAsync("2012", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.InsufficientFunds, result.Reason);
        AssertOwned(session, "2002", 14999, "2002");
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranAspWithExactly15000BuysRavager()
    {
        var (session, funded) = await OpenSessionAsync("2002", 15000);
        var result = await session.BuyShipAsync("2012", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(RejectionReason.None, result.Reason);
        AssertOwned(session, "2002", 0, "2002", "2012");
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziZagGirPilotBuysZapPirThroughLastRequirementTerm()
    {
        var (session, funded) = await OpenSessionAsync("2009", 40000);
        var result = await session.BuyShipAsync("2008", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(RejectionReason.None, result.Reason);
        AssertOwned(session, "2009", 25000, "2008", "2009");
    }

    [RequiresOriginalAssetsFact]
    public async Task FarAwayGraziPilotIsDeniedZapPir()
    {
        var (session, funded) = await OpenSessionAsync("2005", 40000);
        var result = await session.BuyShipAsync("2008", funded.X + 10000, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, result.Reason);
        AssertOwned(session, "2005", 40000, "2005");
    }
}
