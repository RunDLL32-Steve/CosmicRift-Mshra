using System.Collections.Immutable;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328By6c5f866c
{
    private static StationDefinition BuildOuter() =>
        OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);

    private static StationDefinition LoadCommitted() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static StationDefinition Synthetic(params StationUpgrade[] upgrades) => new()
    {
        StationId = "synthetic",
        Name = "Test",
        X = 0,
        Y = 0,
        DockRadius = 150,
        Upgrades = upgrades,
    };

    private static StationUpgrade Up(string id, long price, int held, string[] hulls, UpgradeEffect? effect = null) => new(id, id, price)
    {
        HeldCategory = held,
        Hulls = hulls,
        Effect = effect ?? UpgradeEffect.None,
    };

    private static PlayerProfile Seed(string? hull, params string[] owned) =>
        PlayerProfile.CreateNew("pilot", 20000, hull) with
        {
            Upgrades = ImmutableSortedSet.Create(StringComparer.Ordinal, owned),
        };

    private static async Task<StationProfileSession> OpenSeededAsync(StationDefinition station, PlayerProfile seed)
    {
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(seed)).Status);
        var session = new StationProfileSession(repo, station, seed.ShipHullId, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(seed.ProfileId)).Succeeded);
        return session;
    }

    private static void AssertUnchanged(StationProfileSession session, long wallet, params string[] owned)
    {
        var profile = session.Profile!;
        Assert.Equal(wallet, profile.Wallet);
        Assert.Equal(new HashSet<string>(owned, StringComparer.Ordinal), new HashSet<string>(profile.Upgrades, StringComparer.Ordinal));
        Assert.Equal(0L, profile.Revision);
    }

    private static void AssertHullSet(StationUpgrade upgrade, params string[] expected)
    {
        Assert.Equal(new HashSet<string>(expected, StringComparer.Ordinal), new HashSet<string>(upgrade.Hulls, StringComparer.Ordinal));
    }

    private static void AssertEffect(UpgradeEffect effect, float extraEnergy, float extraEnergyPerSecond, float rotationSpeed = 0f)
    {
        Assert.Equal(0f, effect.ForwardThrust, 4);
        Assert.Equal(0f, effect.MaximumSpeed, 4);
        Assert.Equal(0f, effect.HyperMaximumSpeed, 4);
        Assert.Equal(rotationSpeed, effect.RotationSpeed, 4);
        Assert.Equal(0f, effect.MaximumEnergy, 4);
        Assert.Equal(0f, effect.EnergyRegeneration, 4);
        Assert.Equal(extraEnergy, effect.ExtraEnergy, 4);
        Assert.Equal(extraEnergyPerSecond, effect.ExtraEnergyPerSecond, 4);
        Assert.Equal(0f, effect.MaximumHull, 4);
        Assert.Null(effect.Armor);
        Assert.Null(effect.WarpAbility);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_HasExactlyItsFourHullsAndPrices()
    {
        var upgrade = BuildOuter().Upgrades.Single(u => u.Id == "20");
        AssertHullSet(upgrade, "2005", "2006", "2008", "2009");
        Assert.Equal(20000L, upgrade.Price);
        Assert.Equal((long?)15000, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_HasExactlyItsTwoHullsAndPrices()
    {
        var upgrade = BuildOuter().Upgrades.Single(u => u.Id == "21");
        AssertHullSet(upgrade, "2004", "2010");
        Assert.Equal(15000L, upgrade.Price);
        Assert.Equal((long?)11000, upgrade.Sell);
        Assert.Equal(13, upgrade.HeldCategory);
        Assert.Equal("Thruster Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_HasExactlyItsThreeHullsAndPrices()
    {
        var upgrade = BuildOuter().Upgrades.Single(u => u.Id == "22");
        AssertHullSet(upgrade, "2003", "2008", "2012");
        Assert.Equal(20000L, upgrade.Price);
        Assert.Equal((long?)15000, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_ArmourUpgrades_HaveEmptyHulls()
    {
        var armour = BuildOuter().Upgrades.Where(u => u.Family == "Hull Armor").ToList();
        Assert.Equal(9, armour.Count);
        Assert.All(armour, u => Assert.Empty(u.Hulls));
    }

    [RequiresOriginalAssetsFact]
    public void InnerBuild_WithoutHullCatalog_LeavesHullsEmpty()
    {
        var station = OriginalStationBuilder.Build(OriginalItemCatalog.Load(OriginalAssets.Root!), recipes: [], stationName: "Test", hulls: null);
        var expectations = new[] { ("20", 20000L, (long?)15000), ("21", 15000L, (long?)11000), ("22", 20000L, (long?)15000) };
        foreach (var (id, price, sell) in expectations)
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
        var a20 = a.Upgrades.Single(u => u.Id == "20");
        var b20 = b.Upgrades.Single(u => u.Id == "20");
        AssertHullSet(a20, "2005", "2006", "2008", "2009");
        AssertHullSet(b20, "2005", "2006", "2008", "2009");
        Assert.False(ReferenceEquals(a20.Hulls, b20.Hulls));
        ((IList<string>)a20.Hulls).Clear();
        Assert.Empty(a20.Hulls);
        AssertHullSet(b20, "2005", "2006", "2008", "2009");
    }

    [Fact]
    public void CommittedJson_ThreeUpgrades_CarryHullListsAndPrices()
    {
        var station = LoadCommitted();
        var cases = new[]
        {
            ("20", new[] { "2005", "2006", "2008", "2009" }, 20000L, (long?)15000),
            ("21", new[] { "2004", "2010" }, 15000L, (long?)11000),
            ("22", new[] { "2003", "2008", "2012" }, 20000L, (long?)15000),
        };
        foreach (var (id, hulls, price, sell) in cases)
        {
            var upgrade = station.Upgrades.Single(u => u.Id == id);
            AssertHullSet(upgrade, hulls);
            Assert.Equal(price, upgrade.Price);
            Assert.Equal(sell, upgrade.Sell);
        }
    }

    [Fact]
    public void CommittedJson_CrlfAndBlankLines_ParseToSameHullLists()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json"))
            .ReplaceLineEndings("\r\n");
        var firstBreak = text.IndexOf("\r\n", StringComparison.Ordinal);
        Assert.True(firstBreak >= 0);
        text = text.Insert(firstBreak + 2, "\r\n");
        var upgrade = StationDefinition.FromJson(text).Upgrades.Single(u => u.Id == "20");
        AssertHullSet(upgrade, "2005", "2006", "2008", "2009");
        Assert.Equal(20000L, upgrade.Price);
        Assert.Equal((long?)15000, upgrade.Sell);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_AppliesEnergyAndRecharge()
    {
        var station = BuildOuter();
        AssertEffect(station.Upgrades.Single(u => u.Id == "20").Effect, extraEnergy: 100, extraEnergyPerSecond: 25);
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };
        var result = UpgradeEffects.Apply(ship, station, ["20"]);
        Assert.Equal(1800f, result.Reactor.MaximumEnergy, 3);
        Assert.Equal(130f, result.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_AddsEnergyOnly()
    {
        var station = BuildOuter();
        AssertEffect(station.Upgrades.Single(u => u.Id == "22").Effect, extraEnergy: 400, extraEnergyPerSecond: 0);
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };
        var result = UpgradeEffects.Apply(ship, station, ["22"]);
        Assert.Equal(2100f, result.Reactor.MaximumEnergy, 3);
        Assert.Equal(105f, result.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_RaisesRotationAndLowersRecharge()
    {
        var station = BuildOuter();
        AssertEffect(station.Upgrades.Single(u => u.Id == "21").Effect, extraEnergy: 0, extraEnergyPerSecond: -1.5f, rotationSpeed: 0.15f);
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { RotationSpeed = 3.6f, ForwardThrust = 12000, MaximumSpeed = 360 },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        var result = UpgradeEffects.Apply(ship, station, ["21"]);
        Assert.Equal(4.14f, result.Physics.RotationSpeed, 3);
        Assert.Equal(103.5f, result.Reactor.EnergyRegenerationPerSecond, 3);
        Assert.Equal(12000f, result.Physics.ForwardThrust, 3);
        Assert.Equal(360f, result.Physics.MaximumSpeed, 3);
    }

    [Fact]
    public void CommittedJson_BioRepellor_AppliesRotationAndRecharge()
    {
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { RotationSpeed = 3.6f },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        var result = UpgradeEffects.Apply(ship, LoadCommitted(), ["21"]);
        Assert.Equal(4.14f, result.Physics.RotationSpeed, 3);
        Assert.Equal(103.5f, result.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForEligibleRakKir_IsNone()
    {
        var station = Synthetic(Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }));
        var session = await OpenSeededAsync(station, Seed("2005"));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForIneligibleHornet_IsWeaponNotForHull()
    {
        var station = Synthetic(Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }));
        var session = await OpenSeededAsync(station, Seed("2000"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForEligibleTarthist_IsNone()
    {
        var station = Synthetic(Up("21", 15000, 13, ["2004", "2010"], new UpgradeEffect { RotationSpeed = 0.15f, ExtraEnergyPerSecond = -1.5f }));
        var session = await OpenSeededAsync(station, Seed("2010"));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var station = Synthetic(Up("21", 15000, 13, ["2004", "2010"], new UpgradeEffect { RotationSpeed = 0.15f, ExtraEnergyPerSecond = -1.5f }));
        var session = await OpenSeededAsync(station, Seed("2002"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20000);
    }
}
