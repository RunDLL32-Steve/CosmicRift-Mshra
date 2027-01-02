using System.Text.Json.Nodes;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F257-RT-F260 feature tests: the four Skithzar hull exchanges derived by
/// <see cref="OriginalShipBuilder.StationShips"/> from ITM/Rogue_mp.itm rows 189-192 (f[5] requirement
/// lists in f[5] order, f[8] price 15000, no legacy starter) and the purchase outcomes through
/// <see cref="StationProfileSession.BuyShipAsync"/>. The raw rows themselves are pinned by
/// <c>OriginalSkithzarHullAfterburnerTests</c>; nothing here re-asserts f[7]/f[15]. Tests skip,
/// never pass, without the pinned original assets.
/// </summary>
public sealed class HullExchangeEligibilityRtF257F260Tests
{
    private static OriginalHullCatalog Hulls => OriginalHullCatalog.Load(OriginalAssets.Root!);
    private static OriginalItemCatalog Items => OriginalItemCatalog.Load(OriginalAssets.Root!);

    // ITM file order, rows 189-192: HullId, name, f[5] raw, RequiresOneOf (f[5] order).
    private static readonly (string HullId, string Name, string RawF5, string[] RequiresOneOf)[] Four =
    [
        ("2010", "Tarthist", "1|3|4", ["2001", "2003", "2004"]),
        ("2001", "Skithist", "3|4|11", ["2003", "2004", "2010"]),
        ("2003", "Kragath", "1|4|11", ["2001", "2004", "2010"]),
        ("2004", "Mastakith", "1|3|11", ["2001", "2003", "2010"]),
    ];

    private static async Task<(StationProfileSession Session, StationDefinition Station)> OpenPilotAsync(
        string profileId, string startingHullId, long wallet)
    {
        var built = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        var node = JsonNode.Parse(built.ToJson())!.AsObject();
        node["startingWallet"] = wallet; // NEW fixture wallet, not original data.
        var station = StationDefinition.FromJson(node.ToJsonString());
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, startingHullId, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(profileId)).Succeeded);
        Assert.Equal(wallet, session.Profile!.Wallet);
        Assert.Equal(startingHullId, session.Profile.ShipHullId);
        return (session, station);
    }

    private static async Task AssertRejectedAsync(
        StationProfileSession session, StationDefinition station, string hullId, float x, float y,
        RejectionReason reason, long walletBefore, bool ownedBefore)
    {
        var result = await session.BuyShipAsync(hullId, x, y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(reason, result.Reason);
        Assert.Equal(walletBefore, session.Profile!.Wallet);
        Assert.Equal(ownedBefore, session.Profile.OwnedShips.ContainsKey(hullId));
    }

    [RequiresOriginalAssetsFact]
    public void StationShipsReturnsTwelveEntriesWithTheFourSkithistInItmFileOrderAt15000()
    {
        var ships = OriginalShipBuilder.StationShips(Hulls, Items);
        Assert.Equal(12, ships.Count);
        var four = ships.Where(s => Four.Any(e => e.HullId == s.HullId)).ToArray();
        Assert.Equal(Four.Select(e => e.HullId), four.Select(s => s.HullId));
        foreach (var (hullId, name, _, requires) in Four)
        {
            var ship = four.Single(s => s.HullId == hullId);
            Assert.Equal(name, ship.Name);
            Assert.Equal(15000, ship.Price);
            Assert.Equal(requires, ship.RequiresOneOf);
        }
    }

    [RequiresOriginalAssetsFact]
    public void StationShipsSkithistRowsCiteTheirRawItmRowsAndHaveDistinctHullIds()
    {
        var ships = OriginalShipBuilder.StationShips(Hulls, Items);
        Assert.Equal(12, ships.Select(s => s.HullId).Distinct(StringComparer.Ordinal).Count());
        int[] rows = [189, 190, 191, 192];
        int[] ids = [57, 58, 59, 60];
        for (var i = 0; i < Four.Length; i++)
        {
            var ship = ships.Single(s => s.HullId == Four[i].HullId);
            Assert.Contains($"row {rows[i]} (type 16, id {ids[i]})", ship.Source);
            Assert.Contains("f[8]=15000", ship.Source);
            Assert.Contains($"f[5]=\"{Four[i].RawF5}\"", ship.Source);
        }
    }

    [RequiresOriginalAssetsFact]
    public void StationShipsSkillToHullMappingMatchesRpgRows()
    {
        // RPG/Rogue.rpg: skill id in f[1], vehicle id in f[3].
        (string Name, int SkillId, int VehicleId)[] expected =
        [
            ("Skithist", 1, 2001), ("Kragath", 3, 2003), ("Mastakith", 4, 2004),
            ("Tarthist", 11, 2010), ("Hornet", 8, 2000),
        ];
        foreach (var (name, skillId, vehicleId) in expected)
        {
            var hull = Hulls.ByName(name);
            Assert.Equal(skillId, hull.SkillId);
            Assert.Equal(vehicleId, hull.VehicleId);
            Assert.Equal(vehicleId.ToString(System.Globalization.CultureInfo.InvariantCulture), OriginalShipBuilder.HullId(hull));
        }
    }

    [RequiresOriginalAssetsFact]
    public void StationShipsSkithistRequirementsHaveNoSelfLegacyStarterOrDuplicates()
    {
        var ships = OriginalShipBuilder.StationShips(Hulls, Items);
        foreach (var (hullId, _, _, _) in Four)
        {
            var requires = ships.Single(s => s.HullId == hullId).RequiresOneOf!;
            Assert.Equal(3, requires.Count);
            Assert.DoesNotContain(hullId, requires);
            Assert.DoesNotContain(OriginalShipBuilder.LegacyStarterHullId, requires);
            Assert.Equal(requires.Distinct(StringComparer.Ordinal).Count(), requires.Count);
            Assert.All(requires, r => Assert.NotEqual("starter_interceptor", r));
        }
        Assert.Equal("starter_interceptor", OriginalShipBuilder.LegacyStarterHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotBuysKragathThenSecondPurchaseIsAlreadyOwned()
    {
        var (session, station) = await OpenPilotAsync("f257-skithist-kragath", "2001", 40_000);
        var bought = await session.BuyShipAsync("2003", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(RejectionReason.None, bought.Reason);
        Assert.Equal(25_000, session.Profile!.Wallet);
        Assert.Contains("2003", session.Profile.OwnedShips.Keys);
        Assert.Equal("2001", session.Profile.ShipHullId); // buying does not switch the active hull.

        await AssertRejectedAsync(session, station, "2003", station.X, station.Y,
            RejectionReason.ShipAlreadyOwned, 25_000, ownedBefore: true);
        Assert.Equal(2, session.Profile.OwnedShips.Count);
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotBuysMastakithFromStartingSkithist()
    {
        var (session, station) = await OpenPilotAsync("f258-skithist-mastakith", "2001", 40_000);
        var bought = await session.BuyShipAsync("2004", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(RejectionReason.None, bought.Reason);
        Assert.Equal(25_000, session.Profile!.Wallet);
        Assert.Contains("2004", session.Profile.OwnedShips.Keys);
        Assert.Equal("2001", session.Profile.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranHornetCannotBuyKragath()
    {
        var (session, station) = await OpenPilotAsync("f259-terran-hornet", "2000", 40_000);
        await AssertRejectedAsync(session, station, "2003", station.X, station.Y,
            RejectionReason.ShipRequirementNotMet, 40_000, ownedBefore: false);
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotWith14999CannotBuyKragathForInsufficientFunds()
    {
        var (session, station) = await OpenPilotAsync("f260-skithist-poor", "2001", 14_999);
        await AssertRejectedAsync(session, station, "2003", station.X, station.Y,
            RejectionReason.InsufficientFunds, 14_999, ownedBefore: false);
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotWithExactly15000BuysKragath()
    {
        var (session, station) = await OpenPilotAsync("f257-exact-price", "2001", 15_000);
        var bought = await session.BuyShipAsync("2003", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(0, session.Profile!.Wallet);
        Assert.Contains("2003", session.Profile.OwnedShips.Keys);
        Assert.Equal("2001", session.Profile.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotWithZeroWalletCannotBuyKragath()
    {
        var (session, station) = await OpenPilotAsync("f258-zero-wallet", "2001", 0);
        await AssertRejectedAsync(session, station, "2003", station.X, station.Y,
            RejectionReason.InsufficientFunds, 0, ownedBefore: false);
    }

    [RequiresOriginalAssetsFact]
    public async Task RequirementIsCheckedBeforeFunds()
    {
        // Wallet below the price and no qualifying hull owned: the requirement, not the funds, must refuse.
        var (session, station) = await OpenPilotAsync("f259-requirement-before-funds", "2000", 14_999);
        await AssertRejectedAsync(session, station, "2003", station.X, station.Y,
            RejectionReason.ShipRequirementNotMet, 14_999, ownedBefore: false);
    }

    [RequiresOriginalAssetsFact]
    public async Task BuyingOwnStartingHullIsAlreadyOwnedEvenWhenPoor()
    {
        // Already-owned is checked before price/funds, so a poor pilot repeating their own hull still gets ShipAlreadyOwned.
        var (session, station) = await OpenPilotAsync("f260-own-hull-poor", "2001", 14_999);
        await AssertRejectedAsync(session, station, "2001", station.X, station.Y,
            RejectionReason.ShipAlreadyOwned, 14_999, ownedBefore: true);
    }

    [RequiresOriginalAssetsTheory]
    [InlineData("2010")]
    [InlineData("2001")]
    [InlineData("2003")]
    [InlineData("2004")]
    public async Task FarPurchaseIsStationAccessDeniedForEachSkithistHull(string hullId)
    {
        // Proximity is checked first: even the already-owned starting hull 2001 is refused as out of range.
        var (session, station) = await OpenPilotAsync($"f257-far-{hullId}", "2001", 40_000);
        await AssertRejectedAsync(session, station, hullId, station.X + 10000, station.Y,
            RejectionReason.StationAccessDenied, 40_000, ownedBefore: hullId == "2001");
    }

    [RequiresOriginalAssetsFact]
    public async Task FarAttemptChangesNothingThenDockedPurchaseApplies()
    {
        var (session, station) = await OpenPilotAsync("f260-far-then-docked", "2001", 40_000);
        await AssertRejectedAsync(session, station, "2003", station.X + 10000, station.Y,
            RejectionReason.StationAccessDenied, 40_000, ownedBefore: false);
        var bought = await session.BuyShipAsync("2003", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(25_000, session.Profile!.Wallet);
        Assert.Contains("2003", session.Profile.OwnedShips.Keys);
    }

    [RequiresOriginalAssetsFact]
    public async Task UnknownHullAtStationIsNotForSale()
    {
        var (session, station) = await OpenPilotAsync("f257-unknown-hull", "2001", 40_000);
        await AssertRejectedAsync(session, station, "9999", station.X, station.Y,
            RejectionReason.NotForSale, 40_000, ownedBefore: false);
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziPilotCannotBuyKragath()
    {
        var (session, station) = await OpenPilotAsync("f258-grazi-kragath", "2005", 40_000);
        await AssertRejectedAsync(session, station, "2003", station.X, station.Y,
            RejectionReason.ShipRequirementNotMet, 40_000, ownedBefore: false);
    }

    [RequiresOriginalAssetsFact]
    public async Task SkithistPilotBuysAllOtherSkithistHullsOutOfFileOrder()
    {
        // Out of ITM file order: Mastakith, then Tarthist, then Kragath; every buy leaves the active hull alone.
        var (session, station) = await OpenPilotAsync("f259-buy-all-three", "2001", 60_000); // three hulls at 15000
        foreach (var hullId in new[] { "2004", "2010", "2003" })
        {
            var bought = await session.BuyShipAsync(hullId, station.X, station.Y);
            Assert.Equal(TransactionStatus.Applied, bought.Status);
            Assert.Equal("2001", session.Profile!.ShipHullId);
        }
        Assert.Equal(15_000, session.Profile!.Wallet);
        Assert.Equal(new[] { "2001", "2003", "2004", "2010" },
            session.Profile!.OwnedShips.Keys.OrderBy(k => k, StringComparer.Ordinal));
    }
}
