using System.Text.Json.Nodes;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F251-RT-F256 feature tests: the six hull exchanges derived by
/// <see cref="OriginalShipBuilder.StationShips"/> from ITM/Rogue_mp.itm rows 183-188 (f[5] requirement
/// lists in f[5] order, f[8] price 15000, legacy starter appended for the two Terran rows only) and the
/// purchase outcomes through <see cref="StationProfileSession.BuyShipAsync"/>. The raw rows themselves
/// are pinned by <c>OriginalHullExchangeItemTests</c>; nothing here re-asserts f[7]/f[15]/f[31]/f[32].
/// Tests skip, never pass, without the pinned original assets.
/// </summary>
public sealed class HullExchangeEligibilityRtF251F256Tests
{
    private static OriginalHullCatalog Hulls => OriginalHullCatalog.Load(OriginalAssets.Root!);
    private static OriginalItemCatalog Items => OriginalItemCatalog.Load(OriginalAssets.Root!);

    // ITM file order, rows 183-188: HullId, name, RequiresOneOf (f[5] order, starter appended for Terran rows).
    private static readonly (string HullId, string Name, string[] RequiresOneOf)[] Six =
    [
        ("2012", "Ravager", ["2002", "2000", "2011", OriginalShipBuilder.LegacyStarterHullId]),
        ("2011", "Excelsior", ["2002", "2000", "2012", OriginalShipBuilder.LegacyStarterHullId]),
        ("2006", "Rip'Pir", ["2005", "2008", "2009"]),
        ("2005", "Rak'Kir", ["2006", "2008", "2009"]),
        ("2008", "Zap'Pir", ["2005", "2006", "2009"]),
        ("2009", "Zag'Gir", ["2008", "2006", "2005"]),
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

    [RequiresOriginalAssetsFact]
    public void StationShipsReturnsTwelveEntriesWithTheSixInItmFileOrderAt15000()
    {
        var ships = OriginalShipBuilder.StationShips(Hulls, Items);
        Assert.Equal(12, ships.Count);
        var six = ships.Where(s => Six.Any(e => e.HullId == s.HullId)).ToArray();
        Assert.Equal(Six.Select(e => e.HullId), six.Select(s => s.HullId));
        foreach (var (hullId, name, requires) in Six)
        {
            var ship = six.Single(s => s.HullId == hullId);
            Assert.Equal(name, ship.Name);
            Assert.Equal(15000, ship.Price);
            Assert.Equal(requires, ship.RequiresOneOf);
        }
    }

    [RequiresOriginalAssetsFact]
    public void StationShipsSkillToHullMappingMatchesRpgRows()
    {
        // RPG/Rogue.rpg: skill id in f[1], vehicle id in f[3].
        (string Name, int SkillId, int VehicleId)[] expected =
        [
            ("Asp", 2, 2002), ("Hornet", 8, 2000), ("Excelsior", 15, 2011), ("Ravager", 16, 2012),
            ("Rak'Kir", 5, 2005), ("Rip'Pir", 6, 2006), ("Zap'Pir", 9, 2008), ("Zag'Gir", 10, 2009),
        ];
        foreach (var (name, skillId, vehicleId) in expected)
        {
            var hull = Hulls.ByName(name);
            Assert.Equal(skillId, hull.SkillId);
            Assert.Equal(vehicleId, hull.VehicleId);
        }
    }

    [RequiresOriginalAssetsFact]
    public void StationShipsNoRequirementContainsItsOwnHullAndStarterOnlyForTheTwoTerranRows()
    {
        var ships = OriginalShipBuilder.StationShips(Hulls, Items);
        foreach (var (hullId, _, _) in Six)
        {
            var requires = ships.Single(s => s.HullId == hullId).RequiresOneOf!;
            Assert.DoesNotContain(hullId, requires);
            Assert.Equal(requires.Distinct(StringComparer.Ordinal).Count(), requires.Count);
        }
        // Among the six, only the two Terran rows carry the starter; all four Terran hulls do.
        Assert.Equal(new[] { "2012", "2011" },
            ships.Where(s => Six.Any(e => e.HullId == s.HullId) && s.RequiresOneOf!.Contains(OriginalShipBuilder.LegacyStarterHullId)).Select(s => s.HullId));
        Assert.Equal(4, ships.Count(s => s.RequiresOneOf!.Contains(OriginalShipBuilder.LegacyStarterHullId)));
        Assert.Equal("starter_interceptor", OriginalShipBuilder.LegacyStarterHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziPilotBuysZapPirThenSecondPurchaseIsAlreadyOwned()
    {
        var (session, station) = await OpenPilotAsync("f251-grazi", "2005", 40_000);
        var bought = await session.BuyShipAsync("2008", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(RejectionReason.None, bought.Reason);
        Assert.Equal(25_000, session.Profile!.Wallet);
        Assert.Contains("2008", session.Profile.OwnedShips.Keys);
        Assert.Equal("2005", session.Profile.ShipHullId); // buying does not switch the active hull.

        var again = await session.BuyShipAsync("2008", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, again.Status);
        Assert.Equal(RejectionReason.ShipAlreadyOwned, again.Reason);
        Assert.Equal(25_000, session.Profile.Wallet);
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranHornetBuysExcelsiorThenGraziZagGirIsRequirementNotMet()
    {
        var (session, station) = await OpenPilotAsync("f252-terran", "2000", 40_000);
        var bought = await session.BuyShipAsync("2011", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, bought.Status);
        Assert.Equal(25_000, session.Profile!.Wallet);
        Assert.Contains("2011", session.Profile.OwnedShips.Keys);

        var denied = await session.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, denied.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, denied.Reason);
        Assert.Equal(25_000, session.Profile.Wallet);
        Assert.DoesNotContain("2009", session.Profile.OwnedShips.Keys);
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziRakKirCannotBuyTerranRavager()
    {
        var (session, station) = await OpenPilotAsync("f253-grazi", "2005", 40_000);
        var result = await session.BuyShipAsync("2012", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, result.Reason);
        Assert.Equal(40_000, session.Profile!.Wallet);
        Assert.DoesNotContain("2012", session.Profile.OwnedShips.Keys);
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranAspWith14999CannotBuyRavagerForInsufficientFunds()
    {
        var (session, station) = await OpenPilotAsync("f254-poor", "2002", 14_999);
        var result = await session.BuyShipAsync("2012", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.InsufficientFunds, result.Reason);
        Assert.Equal(14_999, session.Profile!.Wallet);
        Assert.DoesNotContain("2012", session.Profile.OwnedShips.Keys);
    }

    [RequiresOriginalAssetsFact]
    public async Task TerranAspWithExactly15000BuysRavager()
    {
        var (session, station) = await OpenPilotAsync("f255-exact", "2002", 15_000);
        var result = await session.BuyShipAsync("2012", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, result.Status);
        Assert.Equal(0, session.Profile!.Wallet);
        Assert.Contains("2012", session.Profile.OwnedShips.Keys);
        Assert.Equal("2002", session.Profile.ShipHullId);
    }

    [RequiresOriginalAssetsFact]
    public async Task RequirementIsCheckedBeforeFunds()
    {
        // Wallet below the price and no qualifying hull owned: the requirement, not the funds, must refuse.
        var (session, station) = await OpenPilotAsync("f256-order", "2002", 14_999);
        var result = await session.BuyShipAsync("2009", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.ShipRequirementNotMet, result.Reason);
        Assert.Equal(14_999, session.Profile!.Wallet);
    }

    [RequiresOriginalAssetsTheory]
    [InlineData("2012")]
    [InlineData("2011")]
    [InlineData("2006")]
    [InlineData("2005")]
    [InlineData("2008")]
    [InlineData("2009")]
    public async Task FarPurchaseIsStationAccessDeniedForEachOfTheSixHulls(string hullId)
    {
        var (session, station) = await OpenPilotAsync($"f257-far-{hullId}", "2000", 40_000);
        var result = await session.BuyShipAsync(hullId, station.X + 10000, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.StationAccessDenied, result.Reason);
        Assert.Equal(40_000, session.Profile!.Wallet);
        Assert.DoesNotContain(hullId, session.Profile.OwnedShips.Keys);
    }

    [RequiresOriginalAssetsFact]
    public async Task UnknownHullAtStationIsNotForSale()
    {
        var (session, station) = await OpenPilotAsync("f258-unknown", "2000", 40_000);
        var result = await session.BuyShipAsync("9999", station.X, station.Y);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.NotForSale, result.Reason);
        Assert.Equal(40_000, session.Profile!.Wallet);
    }

    [RequiresOriginalAssetsFact]
    public async Task GraziPilotCanChainZapPirThenRipPirUsingNewlyOwnedHull()
    {
        var (session, station) = await OpenPilotAsync("f259-chain", "2005", 40_000);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyShipAsync("2008", station.X, station.Y)).Status);
        var chained = await session.BuyShipAsync("2006", station.X, station.Y);
        Assert.Equal(TransactionStatus.Applied, chained.Status);
        Assert.Equal(10_000, session.Profile!.Wallet);
        Assert.Equal(new[] { "2005", "2006", "2008" }, session.Profile.OwnedShips.Keys.OrderBy(k => k, StringComparer.Ordinal));
        Assert.Equal("2005", session.Profile.ShipHullId);
    }
}
