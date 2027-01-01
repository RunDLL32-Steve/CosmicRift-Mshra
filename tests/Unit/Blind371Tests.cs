using System.Text.Json.Nodes;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// Independent blind tests for PR 273 (card 371): Skithist hull exchange eligibility and purchase.
/// Written from the H try specification only.
/// </summary>
public sealed class Blind371By56d49e65
{
    private static IReadOnlyList<StationShip> StationShips() =>
        OriginalShipBuilder.StationShips(
            OriginalHullCatalog.Load(OriginalAssets.Root!),
            OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static StationDefinition FundedStation(long wallet)
    {
        var station = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        var node = JsonNode.Parse(station.ToJson())!.AsObject();
        node["startingWallet"] = wallet;
        return StationDefinition.FromJson(node.ToJsonString());
    }

    private static async Task<StationProfileSession> OpenAsync(
        InMemoryProfileRepository repo, StationDefinition station, string hull, string profileId)
    {
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(profileId)).Succeeded);
        return session;
    }

    private static void AssertInitial(StationProfileSession session, long wallet, string hull, params string[] owned)
    {
        var profile = session.Profile!;
        Assert.Equal(wallet, profile.Wallet);
        Assert.Equal(hull, profile.ShipHullId);
        Assert.Equal(owned.OrderBy(k => k, StringComparer.Ordinal).ToArray(), profile.OwnedShips.Keys.ToArray());
    }

    private static void AssertState(StationProfileSession session, long wallet, string hull, params string[] owned)
    {
        var profile = session.Profile!;
        Assert.Equal(wallet, profile.Wallet);
        Assert.Equal(hull, profile.ShipHullId);
        Assert.Equal(owned.OrderBy(k => k, StringComparer.Ordinal).ToArray(), profile.OwnedShips.Keys.ToArray());
    }

    private static void AssertStationShip(StationShip ship, string hullId, string name, string[] requiresOneOf)
    {
        Assert.Equal(hullId, ship.HullId);
        Assert.Equal(name, ship.Name);
        Assert.Equal(15000L, ship.Price);
        Assert.NotNull(ship.RequiresOneOf);
        Assert.Equal(requiresOneOf, ship.RequiresOneOf);
        Assert.DoesNotContain(OriginalShipBuilder.LegacyStarterHullId, ship.RequiresOneOf);
        Assert.DoesNotContain(hullId, ship.RequiresOneOf);
    }

    [RequiresOriginalAssetsFact]
    public void TarthistStationShipRequiresSkithistKragathMastakithInF5Order() =>
        AssertStationShip(StationShips().Single(s => s.Name == "Tarthist"), "2010", "Tarthist", ["2001", "2003", "2004"]);

    [RequiresOriginalAssetsFact]
    public void SkithistStationShipRequiresKragathMastakithTarthistInF5Order() =>
        AssertStationShip(StationShips().Single(s => s.Name == "Skithist"), "2001", "Skithist", ["2003", "2004", "2010"]);

    [RequiresOriginalAssetsFact]
    public void KragathStationShipRequiresSkithistMastakithTarthistInF5Order() =>
        AssertStationShip(StationShips().Single(s => s.Name == "Kragath"), "2003", "Kragath", ["2001", "2004", "2010"]);

    [RequiresOriginalAssetsFact]
    public void MastakithStationShipRequiresSkithistKragathTarthistInF5Order() =>
        AssertStationShip(StationShips().Single(s => s.Name == "Mastakith"), "2004", "Mastakith", ["2001", "2003", "2010"]);

    [RequiresOriginalAssetsFact]
    public void StationShipsReturnsTwelveEntriesWithSkithistRowsInITMFileOrder()
    {
        var ships = StationShips();
        Assert.Equal(12, ships.Count);
        var filtered = ships.Where(s => s.Name is "Tarthist" or "Skithist" or "Kragath" or "Mastakith").ToArray();
        Assert.Equal(["Tarthist", "Skithist", "Kragath", "Mastakith"], filtered.Select(s => s.Name).ToArray());
        Assert.Equal(["2010", "2001", "2003", "2004"], filtered.Select(s => s.HullId).ToArray());
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotCanBuyKragathFor15000AndKeepsFlyingSkithist()
    {
        var funded = FundedStation(40000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2001", "skithist-2001-kragath-40000");
        AssertInitial(session, 40000, "2001", "2001");
        var result = await session.BuyShipAsync("2003", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(RejectionReason.None, result.Reason);
        AssertState(session, 25000, "2001", "2001", "2003");
    }

    [RequiresOriginalAssetsFact]
    public async Task BuyingKragathTwiceIsRejectedShipAlreadyOwnedWithStateUnchanged()
    {
        var funded = FundedStation(40000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2001", "skithist-2001-kragath-duplicate");
        AssertInitial(session, 40000, "2001", "2001");
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync("2003", funded.X, funded.Y)).Status);
        AssertState(session, 25000, "2001", "2001", "2003");
        var second = await session.BuyShipAsync("2003", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, second.Status);
        Assert.Equal(RejectionReason.ShipAlreadyOwned, second.Reason);
        AssertState(session, 25000, "2001", "2001", "2003");
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotCanBuyMastakithFor15000AndKeepsFlyingSkithist()
    {
        var funded = FundedStation(40000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2001", "skithist-2001-mastakith-40000");
        AssertInitial(session, 40000, "2001", "2001");
        var result = await session.BuyShipAsync("2004", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        AssertState(session, 25000, "2001", "2001", "2004");
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranPilotCannotBuyKragathBecauseNoRequiredHullIsOwned()
    {
        var funded = FundedStation(40000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2000", "terran-2000-kragath-40000");
        AssertInitial(session, 40000, "2000", "2000");
        var result = await session.BuyShipAsync("2003", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, result.Reason);
        AssertState(session, 40000, "2000", "2000");
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotWith14999CannotBuyKragathFor15000()
    {
        var funded = FundedStation(14999);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2001", "skithist-2001-kragath-14999");
        AssertInitial(session, 14999, "2001", "2001");
        var result = await session.BuyShipAsync("2003", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.InsufficientFunds, result.Reason);
        AssertState(session, 14999, "2001", "2001");
    }

    [RequiresOriginalAssetsFact]
    public async Task BuyingKragath10000UnitsFromTheStationIsStationAccessDenied()
    {
        var funded = FundedStation(40000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2001", "skithist-2001-kragath-far");
        AssertInitial(session, 40000, "2001", "2001");
        var result = await session.BuyShipAsync("2003", funded.X + 10000, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, result.Reason);
        AssertState(session, 40000, "2001", "2001");
    }

    [RequiresOriginalAssetsFact]
    public async Task WalletExactly15000BuysKragathAndLeavesZero()
    {
        var funded = FundedStation(15000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2001", "skithist-2001-kragath-exact-price");
        AssertInitial(session, 15000, "2001", "2001");
        var result = await session.BuyShipAsync("2003", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        AssertState(session, 0, "2001", "2001", "2003");
    }

    [RequiresOriginalAssetsFact]
    public async Task UnmetRequirementBeatsInsufficientFundsForKragath()
    {
        var funded = FundedStation(14999);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2000", "terran-2000-kragath-14999");
        AssertInitial(session, 14999, "2000", "2000");
        var result = await session.BuyShipAsync("2003", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, result.Reason);
        AssertState(session, 14999, "2000", "2000");
    }

    [RequiresOriginalAssetsFact]
    public async Task BuyingTheHullAlreadyFlownIsShipAlreadyOwnedNotRequirementNotMet()
    {
        var funded = FundedStation(40000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2001", "skithist-2001-buy-own-hull");
        AssertInitial(session, 40000, "2001", "2001");
        var result = await session.BuyShipAsync("2001", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipAlreadyOwned, result.Reason);
        AssertState(session, 40000, "2001", "2001");
    }

    [RequiresOriginalAssetsFact]
    public async Task FarBuyOfOwnedHullIsStationAccessDeniedBeforeAlreadyOwned()
    {
        var funded = FundedStation(40000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2001", "skithist-2001-buy-own-hull-far");
        AssertInitial(session, 40000, "2001", "2001");
        var result = await session.BuyShipAsync("2001", funded.X + 10000, funded.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, result.Reason);
        AssertState(session, 40000, "2001", "2001");
    }

    [RequiresOriginalAssetsFact]
    public async Task ReopenedSessionKeepsKragathPurchaseWalletAndActiveHull()
    {
        var repo = new InMemoryProfileRepository();
        var funded = FundedStation(40000);
        var first = await OpenAsync(repo, funded, "2001", "skithist-2001-kragath-restart");
        AssertInitial(first, 40000, "2001", "2001");
        Assert.Equal(TransactionStatus.Applied, (await first.BuyShipAsync("2003", funded.X, funded.Y)).Status);
        AssertState(first, 25000, "2001", "2001", "2003");

        var second = new StationProfileSession(repo, funded, "2001", TestCargo.Capacity);
        Assert.True((await second.OpenOrCreateAsync("skithist-2001-kragath-restart")).Succeeded);
        AssertState(second, 25000, "2001", "2001", "2003");
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotCanBuyKragathThenMastakithKeepingTheStartingHullActive()
    {
        var funded = FundedStation(40000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2001", "skithist-2001-kragath-then-mastakith");
        AssertInitial(session, 40000, "2001", "2001");
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync("2003", funded.X, funded.Y)).Status);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync("2004", funded.X, funded.Y)).Status);
        AssertState(session, 10000, "2001", "2001", "2003", "2004");
    }

    [RequiresOriginalAssetsFact]
    public async Task KragathPilotCanBuyTarthistFor15000AndKeepsFlyingKragath()
    {
        var funded = FundedStation(40000);
        var session = await OpenAsync(new InMemoryProfileRepository(), funded, "2003", "kragath-2003-tarthist-40000");
        AssertInitial(session, 40000, "2003", "2003");
        var result = await session.BuyShipAsync("2010", funded.X, funded.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        AssertState(session, 25000, "2003", "2003", "2010");
    }
}
