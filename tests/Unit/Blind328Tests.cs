using System.Collections.Immutable;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328Byf6d8c9c0
{
    private static StationDefinition BuiltStation() =>
        OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);

    private static StationDefinition CommittedStation() => StationDefinition.FromJson(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static void AssertHullSet(string[] expected, IReadOnlyList<string> actual) =>
        Assert.Equal(expected.OrderBy(x => x, StringComparer.Ordinal).ToArray(), actual.OrderBy(x => x, StringComparer.Ordinal).ToArray());

    private static void AssertZeroEffectExcept(UpgradeEffect effect, float extraEnergy, float extraEnergyPerSecond,
        float forwardThrust = 0, float maximumSpeed = 0, float hyperMaximumSpeed = 0, float rotationSpeed = 0,
        float maximumEnergy = 0, float energyRegeneration = 0, float maximumHull = 0)
    {
        Assert.Equal(extraEnergy, effect.ExtraEnergy, 4);
        Assert.Equal(extraEnergyPerSecond, effect.ExtraEnergyPerSecond, 4);
        Assert.Equal(forwardThrust, effect.ForwardThrust, 4);
        Assert.Equal(maximumSpeed, effect.MaximumSpeed, 4);
        Assert.Equal(hyperMaximumSpeed, effect.HyperMaximumSpeed, 4);
        Assert.Equal(rotationSpeed, effect.RotationSpeed, 4);
        Assert.Equal(maximumEnergy, effect.MaximumEnergy, 4);
        Assert.Equal(energyRegeneration, effect.EnergyRegeneration, 4);
        Assert.Equal(maximumHull, effect.MaximumHull, 4);
        Assert.Null(effect.Armor);
        Assert.Null(effect.WarpAbility);
    }

    private static StationUpgrade Upgrade(string id, long price, int heldCategory, string[] hulls, UpgradeEffect effect) =>
        new(id, id, price) { HeldCategory = heldCategory, Hulls = hulls, Effect = effect };

    private static StationDefinition Synthetic(params StationUpgrade[] upgrades) => new()
    {
        StationId = "synthetic",
        Name = "Test",
        X = 0,
        Y = 0,
        DockRadius = 150,
        StartingWallet = 20000,
        Upgrades = upgrades,
    };

    private static StationUpgrade MoltorCore() =>
        Upgrade("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100, ExtraEnergyPerSecond = 25 });

    private static StationUpgrade BioRepellor() =>
        Upgrade("21", 15000, 13, ["2004", "2010"], new UpgradeEffect { RotationSpeed = 0.15f, ExtraEnergyPerSecond = -1.5f });

    private static StationUpgrade HyperCapacitor() =>
        Upgrade("22", 20000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 });

    private static async Task<StationProfileSession> OpenFreshAsync(StationDefinition station, string? hull)
    {
        var repo = new InMemoryProfileRepository();
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("pilot")).Succeeded);
        return session;
    }

    private static async Task<StationProfileSession> OpenSeededAsync(StationDefinition station, string? hull, params string[] owned)
    {
        var repo = new InMemoryProfileRepository();
        var profile = PlayerProfile.CreateNew("pilot", 20000, hull) with
        {
            Upgrades = ImmutableSortedSet.CreateRange(StringComparer.Ordinal, owned),
        };
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(profile)).Status);
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("pilot")).Succeeded);
        return session;
    }

    private static void AssertUnchanged(StationProfileSession session, long wallet, string? hull, params string[] owned)
    {
        var profile = session.Profile!;
        Assert.Equal(wallet, profile.Wallet);
        Assert.Equal(hull, profile.ShipHullId);
        Assert.Equal(owned.OrderBy(x => x, StringComparer.Ordinal).ToArray(), profile.Upgrades.OrderBy(x => x, StringComparer.Ordinal).ToArray());
        Assert.Equal(0, profile.Revision);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_HasExactlyItsFourHullsAndPrices()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "20");
        AssertHullSet(["2005", "2006", "2008", "2009"], upgrade.Hulls);
        Assert.Equal(20000L, upgrade.Price);
        Assert.Equal((long?)15000, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_HasExactlyItsTwoHullsAndPrices()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "21");
        AssertHullSet(["2004", "2010"], upgrade.Hulls);
        Assert.Equal(15000L, upgrade.Price);
        Assert.Equal((long?)11000, upgrade.Sell);
        Assert.Equal(13, upgrade.HeldCategory);
        Assert.Equal("Thruster Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_HasExactlyItsThreeHullsAndPrices()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "22");
        AssertHullSet(["2003", "2008", "2012"], upgrade.Hulls);
        Assert.Equal(20000L, upgrade.Price);
        Assert.Equal((long?)15000, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_ArmourUpgrades_HaveEmptyHulls()
    {
        var station = BuiltStation();
        Assert.Equal(35, station.Upgrades.Count);
        var armour = station.Upgrades.Where(u => u.Family == "Hull Armor").ToList();
        Assert.Equal(9, armour.Count);
        Assert.All(armour, u => Assert.Empty(u.Hulls));
    }

    [RequiresOriginalAssetsFact]
    public void InnerBuild_WithoutHullCatalog_LeavesHullsEmpty()
    {
        var station = OriginalStationBuilder.Build(OriginalItemCatalog.Load(OriginalAssets.Root!), recipes: [], stationName: "Test", hulls: null);
        var expected = new Dictionary<string, (long Price, long? Sell)>
        {
            ["20"] = (20000L, (long?)15000),
            ["21"] = (15000L, (long?)11000),
            ["22"] = (20000L, (long?)15000),
        };
        foreach (var (id, (price, sell)) in expected)
        {
            var upgrade = station.Upgrades.Single(u => u.Id == id);
            Assert.Equal(price, upgrade.Price);
            Assert.Equal(sell, upgrade.Sell);
            Assert.Empty(upgrade.Hulls);
        }
    }

    [RequiresOriginalAssetsFact]
    public void TwoBuilds_HaveIndependentHullLists()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!);
        var a = OriginalStationBuilder.Build(items, recipes: [], stationName: "Test", hulls: hulls);
        var b = OriginalStationBuilder.Build(items, recipes: [], stationName: "Test", hulls: hulls);
        var aUpgrade = a.Upgrades.Single(u => u.Id == "20");
        var bUpgrade = b.Upgrades.Single(u => u.Id == "20");
        AssertHullSet(["2005", "2006", "2008", "2009"], aUpgrade.Hulls);
        AssertHullSet(["2005", "2006", "2008", "2009"], bUpgrade.Hulls);
        Assert.NotSame(aUpgrade.Hulls, bUpgrade.Hulls);
        ((IList<string>)aUpgrade.Hulls).Clear();
        Assert.Empty(aUpgrade.Hulls);
        AssertHullSet(["2005", "2006", "2008", "2009"], bUpgrade.Hulls);
    }

    [Fact]
    public void CommittedJson_ThreeUpgrades_CarryHullListsAndPrices()
    {
        var station = CommittedStation();
        var expectations = new[]
        {
            ("20", new[] { "2005", "2006", "2008", "2009" }, 20000L, (long?)15000),
            ("21", new[] { "2004", "2010" }, 15000L, (long?)11000),
            ("22", new[] { "2003", "2008", "2012" }, 20000L, (long?)15000),
        };
        foreach (var (id, hulls, price, sell) in expectations)
        {
            var upgrade = station.Upgrades.Single(u => u.Id == id);
            AssertHullSet(hulls, upgrade.Hulls);
            Assert.Equal(price, upgrade.Price);
            Assert.Equal(sell, upgrade.Sell);
        }
    }

    [Fact]
    public void CommittedJson_CrlfAndBlankLines_ParseToSameHullLists()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json"));
        var lines = text.ReplaceLineEndings("\n").Split('\n').ToList();
        lines.Insert(1, "");
        var station = StationDefinition.FromJson(string.Join("\r\n", lines));
        var upgrade = station.Upgrades.Single(u => u.Id == "20");
        AssertHullSet(["2005", "2006", "2008", "2009"], upgrade.Hulls);
        Assert.Equal(20000L, upgrade.Price);
        Assert.Equal((long?)15000, upgrade.Sell);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_AppliesEnergyAndRecharge()
    {
        var station = BuiltStation();
        var upgrade = station.Upgrades.Single(u => u.Id == "20");
        AssertZeroEffectExcept(upgrade.Effect, extraEnergy: 100, extraEnergyPerSecond: 25);
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };
        var result = UpgradeEffects.Apply(ship, station, ["20"]);
        Assert.Equal(1800f, result.Reactor.MaximumEnergy, 3);
        Assert.Equal(130f, result.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_AddsEnergyOnly()
    {
        var station = BuiltStation();
        var upgrade = station.Upgrades.Single(u => u.Id == "22");
        AssertZeroEffectExcept(upgrade.Effect, extraEnergy: 400, extraEnergyPerSecond: 0);
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };
        var result = UpgradeEffects.Apply(ship, station, ["22"]);
        Assert.Equal(2100f, result.Reactor.MaximumEnergy, 3);
        Assert.Equal(105f, result.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_RaisesRotationAndLowersRecharge()
    {
        var station = BuiltStation();
        var upgrade = station.Upgrades.Single(u => u.Id == "21");
        AssertZeroEffectExcept(upgrade.Effect, extraEnergy: 0, extraEnergyPerSecond: -1.5f, rotationSpeed: 0.15f);
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { RotationSpeed = 3.6f },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        var result = UpgradeEffects.Apply(ship, station, ["21"]);
        Assert.Equal(3.6f * 1.15f, result.Physics.RotationSpeed, 4);
        Assert.Equal(103.5f, result.Reactor.EnergyRegenerationPerSecond, 3);
        Assert.Equal(12000f, result.Physics.ForwardThrust, 3);
        Assert.Equal(360f, result.Physics.MaximumSpeed, 3);
    }

    [Fact]
    public void CommittedJson_BioRepellor_AppliesRotationAndRecharge()
    {
        var station = CommittedStation();
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { RotationSpeed = 3.6f },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        var result = UpgradeEffects.Apply(ship, station, ["21"]);
        Assert.Equal(3.6f * 1.15f, result.Physics.RotationSpeed, 4);
        Assert.Equal(103.5f, result.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForEligibleRakKir_IsNone()
    {
        var session = await OpenFreshAsync(Synthetic(MoltorCore()), "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000, "2005");
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForIneligibleHornet_IsWeaponNotForHull()
    {
        var session = await OpenFreshAsync(Synthetic(MoltorCore()), "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000, "2000");
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForEligibleTarthist_IsNone()
    {
        var session = await OpenFreshAsync(Synthetic(BioRepellor()), "2010");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20000, "2010");
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var session = await OpenFreshAsync(Synthetic(BioRepellor()), "2002");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20000, "2002");
    }

    [Fact]
    public async Task Refusal_HyperCapacitor_ForEligibleRavager_IsNone()
    {
        var session = await OpenFreshAsync(Synthetic(HyperCapacitor()), "2012");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000, "2012");
    }

    [Fact]
    public async Task Refusal_HyperCapacitor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var session = await OpenFreshAsync(Synthetic(HyperCapacitor()), "2002");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000, "2002");
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeNoEffectCheck()
    {
        var station = Synthetic(Upgrade("99", 100, 13, ["2005"], UpgradeEffect.None));
        var session = await OpenFreshAsync(station, "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("99"));
        AssertUnchanged(session, 20000, "2000");
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeSlotCheck()
    {
        var station = Synthetic(MoltorCore(), HyperCapacitor());
        var session = await OpenSeededAsync(station, "2000", "20");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000, "2000", "20");
    }

    [Fact]
    public async Task Refusal_EligibleHyperCapacitor_IsSlotHeld_WhenMoltorCoreOwned()
    {
        var station = Synthetic(MoltorCore(), HyperCapacitor());
        var session = await OpenSeededAsync(station, "2008", "20");
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000, "2008", "20");
    }

    [Fact]
    public async Task Refusal_BioRepellor_IsNone_WhenOtherCategoryOwned()
    {
        var station = Synthetic(HyperCapacitor(), BioRepellor());
        var session = await OpenSeededAsync(station, "2010", "22");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20000, "2010", "22");
    }

    [Fact]
    public async Task Refusal_EmptyHulls_IsUnrestrictedForAnyHull()
    {
        var station = Synthetic(Upgrade("30", 100, 13, [], new UpgradeEffect { ExtraEnergy = 1 }));
        var session = await OpenFreshAsync(station, "2000");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("30"));
        AssertUnchanged(session, 20000, "2000");
    }

    [Fact]
    public async Task Refusal_AlreadyOwned_IsNone_EvenForIneligibleHull()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore()), "2000", "20");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000, "2000", "20");
    }

    [Fact]
    public async Task Refusal_UnknownUpgradeId_IsNone()
    {
        var session = await OpenFreshAsync(Synthetic(MoltorCore()), "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("9999"));
        AssertUnchanged(session, 20000, "2005");
    }

    [Fact]
    public void Refusal_BeforeProfileOpens_IsNone()
    {
        var session = new StationProfileSession(new InMemoryProfileRepository(), Synthetic(MoltorCore()), "2005", TestCargo.Capacity);
        Assert.Null(session.Profile);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        Assert.Null(session.Profile);
    }

    [Fact]
    public async Task Refusal_NullShipHull_IsWeaponNotForHull()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore()), null);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000, null);
    }

    [Fact]
    public async Task Refusal_SeparatorHullId_IsWeaponNotForHull()
    {
        var session = await OpenFreshAsync(Synthetic(MoltorCore()), "2005|2006");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000, "2005|2006");
    }

    [Fact]
    public async Task Refusal_DuplicateUpgradeId_FirstEntryWins()
    {
        var station = Synthetic(
            Upgrade("20", 20000, 12, ["2005"], new UpgradeEffect { ExtraEnergy = 100 }),
            Upgrade("20", 9999, 12, [], new UpgradeEffect { ExtraEnergy = 1 }));
        var session = await OpenFreshAsync(station, "2006");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000, "2006");
    }

    [Fact]
    public async Task BuyUpgrade_IneligibleHull_IsRefusedWithoutCharge()
    {
        var session = await OpenFreshAsync(Synthetic(MoltorCore()), "2000");
        var result = await session.BuyUpgradeAsync("20", 0, 0);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.WeaponNotForHull, result.Reason);
        AssertUnchanged(session, 20000, "2000");
    }

    [Fact]
    public async Task Refusal_SurvivesReload_ForIneligibleHull()
    {
        var session = await OpenFreshAsync(Synthetic(MoltorCore()), "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000, "2000");
    }
}
