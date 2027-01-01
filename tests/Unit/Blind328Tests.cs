using System.Collections.Immutable;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328By7aaf86ed
{
    private static StationDefinition BuiltStation()
    {
        Assert.NotNull(OriginalAssets.Root);
        return OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
    }

    private static StationUpgrade Upgrade(StationDefinition station, string id) => station.Upgrades.Single(u => u.Id == id);

    private static void AssertHullSet(StationUpgrade upgrade, params string[] expected) =>
        Assert.Equal(expected.OrderBy(x => x, StringComparer.Ordinal).ToArray(), upgrade.Hulls.OrderBy(x => x, StringComparer.Ordinal).ToArray());

    private static void AssertZeroEffectExcept(UpgradeEffect effect, float extraEnergy, float extraEnergyPerSecond, float rotationSpeed = 0)
    {
        Assert.Equal(0f, effect.ForwardThrust);
        Assert.Equal(0f, effect.MaximumSpeed);
        Assert.Equal(0f, effect.HyperMaximumSpeed);
        Assert.Equal(rotationSpeed, effect.RotationSpeed);
        Assert.Equal(0f, effect.MaximumEnergy);
        Assert.Equal(0f, effect.EnergyRegeneration);
        Assert.Equal(extraEnergy, effect.ExtraEnergy);
        Assert.Equal(extraEnergyPerSecond, effect.ExtraEnergyPerSecond);
        Assert.Equal(0f, effect.MaximumHull);
        Assert.Null(effect.Armor);
        Assert.Null(effect.WarpAbility);
    }

    private static StationDefinition StationWith(params StationUpgrade[] upgrades) => new()
    {
        StationId = "synthetic",
        Name = "Test",
        X = 0,
        Y = 0,
        DockRadius = 150,
        Upgrades = upgrades,
    };

    private static StationUpgrade MoltorCore() => new("20", "Advanced Moltor Core", 20000)
    {
        Family = "Power Mods",
        HeldCategory = 12,
        Sell = 15000,
        Hulls = ["2005", "2006", "2008", "2009"],
        Effect = new UpgradeEffect { ExtraEnergy = 100, ExtraEnergyPerSecond = 25 },
    };

    private static StationUpgrade BioRepellor() => new("21", "Bio Repellor Pods", 15000)
    {
        Family = "Thruster Mods",
        HeldCategory = 13,
        Sell = 11000,
        Hulls = ["2004", "2010"],
        Effect = new UpgradeEffect { RotationSpeed = 0.15f, ExtraEnergyPerSecond = -1.5f },
    };

    private static StationUpgrade HyperCapacitor() => new("22", "Hyper Capacitor", 20000)
    {
        Family = "Power Mods",
        HeldCategory = 12,
        Sell = 15000,
        Hulls = ["2003", "2008", "2012"],
        Effect = new UpgradeEffect { ExtraEnergy = 400 },
    };

    private static async Task<StationProfileSession> OpenAsync(StationDefinition station, string? hull, long wallet = 20000, IEnumerable<string>? owned = null)
    {
        var repo = new InMemoryProfileRepository();
        var profile = PlayerProfile.CreateNew("pilot", wallet, hull);
        if (owned is not null)
            profile = profile with { Upgrades = ImmutableSortedSet.CreateRange<string>(StringComparer.Ordinal, owned) };
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(profile)).Status);
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("pilot")).Succeeded);
        return session;
    }

    private static void AssertUnchanged(StationProfileSession session, long wallet, params string[] owned)
    {
        var profile = session.Profile;
        Assert.NotNull(profile);
        Assert.Equal(wallet, profile!.Wallet);
        Assert.Equal(0L, profile.Revision);
        Assert.Equal(owned.OrderBy(x => x, StringComparer.Ordinal).ToArray(), profile.Upgrades.OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_HasExactlyItsFourHullsAndPrices()
    {
        var upgrade = Upgrade(BuiltStation(), "20");
        AssertHullSet(upgrade, "2005", "2006", "2008", "2009");
        Assert.Equal(20000L, upgrade.Price);
        Assert.Equal(15000L, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_HasExactlyItsTwoHullsAndPrices()
    {
        var upgrade = Upgrade(BuiltStation(), "21");
        AssertHullSet(upgrade, "2004", "2010");
        Assert.Equal(15000L, upgrade.Price);
        Assert.Equal(11000L, upgrade.Sell);
        Assert.Equal(13, upgrade.HeldCategory);
        Assert.Equal("Thruster Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_HasExactlyItsThreeHullsAndPrices()
    {
        var upgrade = Upgrade(BuiltStation(), "22");
        AssertHullSet(upgrade, "2003", "2008", "2012");
        Assert.Equal(20000L, upgrade.Price);
        Assert.Equal(15000L, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_ArmourUpgrades_HaveEmptyHulls()
    {
        var station = BuiltStation();
        Assert.Equal(35, station.Upgrades.Count);
        var armour = station.Upgrades.Where(u => u.Family == "Hull Armor").ToArray();
        Assert.Equal(9, armour.Length);
        Assert.All(armour, u => Assert.Empty(u.Hulls));
    }

    [RequiresOriginalAssetsFact]
    public void InnerBuild_WithoutHullCatalog_LeavesHullsEmpty()
    {
        Assert.NotNull(OriginalAssets.Root);
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var station = OriginalStationBuilder.Build(items, recipes: [], stationName: "Test", hulls: null);
        var moltor = Upgrade(station, "20");
        var bio = Upgrade(station, "21");
        var hyper = Upgrade(station, "22");
        Assert.Empty(moltor.Hulls);
        Assert.Empty(bio.Hulls);
        Assert.Empty(hyper.Hulls);
        Assert.Equal((20000L, 15000L), (moltor.Price, moltor.Sell));
        Assert.Equal((15000L, 11000L), (bio.Price, bio.Sell));
        Assert.Equal((20000L, 15000L), (hyper.Price, hyper.Sell));
    }

    [RequiresOriginalAssetsFact]
    public void TwoBuilds_HaveIndependentHullLists()
    {
        Assert.NotNull(OriginalAssets.Root);
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!);
        var a = OriginalStationBuilder.Build(items, recipes: [], stationName: "Test", hulls: hulls);
        var b = OriginalStationBuilder.Build(items, recipes: [], stationName: "Test", hulls: hulls);
        var aUpgrade = Upgrade(a, "20");
        var bUpgrade = Upgrade(b, "20");
        AssertHullSet(aUpgrade, "2005", "2006", "2008", "2009");
        AssertHullSet(bUpgrade, "2005", "2006", "2008", "2009");
        Assert.NotSame(aUpgrade.Hulls, bUpgrade.Hulls);
        ((IList<string>)aUpgrade.Hulls).Clear();
        Assert.Empty(aUpgrade.Hulls);
        AssertHullSet(bUpgrade, "2005", "2006", "2008", "2009");
    }

    [Fact]
    public void CommittedJson_ThreeUpgrades_CarryHullListsAndPrices()
    {
        var station = StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));
        var moltor = Upgrade(station, "20");
        var bio = Upgrade(station, "21");
        var hyper = Upgrade(station, "22");
        AssertHullSet(moltor, "2005", "2006", "2008", "2009");
        AssertHullSet(bio, "2004", "2010");
        AssertHullSet(hyper, "2003", "2008", "2012");
        Assert.Equal((20000L, 15000L), (moltor.Price, moltor.Sell));
        Assert.Equal((15000L, 11000L), (bio.Price, bio.Sell));
        Assert.Equal((20000L, 15000L), (hyper.Price, hyper.Sell));
    }

    [Fact]
    public void CommittedJson_CrlfAndBlankLines_ParseToSameHullLists()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json"));
        var crlf = text.ReplaceLineEndings("\r\n");
        var firstBreak = crlf.IndexOf("\r\n", StringComparison.Ordinal);
        Assert.True(firstBreak >= 0);
        var mutated = crlf.Insert(firstBreak, "\r\n");
        var station = StationDefinition.FromJson(mutated);
        var moltor = Upgrade(station, "20");
        AssertHullSet(moltor, "2005", "2006", "2008", "2009");
        Assert.Equal(20000L, moltor.Price);
        Assert.Equal(15000L, moltor.Sell);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_AppliesEnergyAndRecharge()
    {
        var station = BuiltStation();
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };
        AssertZeroEffectExcept(Upgrade(station, "20").Effect, extraEnergy: 100, extraEnergyPerSecond: 25);
        var result = UpgradeEffects.Apply(ship, station, ["20"]);
        Assert.Equal(1800f, result.Reactor.MaximumEnergy);
        Assert.Equal(130f, result.Reactor.EnergyRegenerationPerSecond);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_AddsEnergyOnly()
    {
        var station = BuiltStation();
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };
        AssertZeroEffectExcept(Upgrade(station, "22").Effect, extraEnergy: 400, extraEnergyPerSecond: 0);
        var result = UpgradeEffects.Apply(ship, station, ["22"]);
        Assert.Equal(2100f, result.Reactor.MaximumEnergy);
        Assert.Equal(105f, result.Reactor.EnergyRegenerationPerSecond);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_RaisesRotationAndLowersRecharge()
    {
        var station = BuiltStation();
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { RotationSpeed = 3.6f, ForwardThrust = 12000, MaximumSpeed = 360 },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        AssertZeroEffectExcept(Upgrade(station, "21").Effect, extraEnergy: 0, extraEnergyPerSecond: -1.5f, rotationSpeed: 0.15f);
        var result = UpgradeEffects.Apply(ship, station, ["21"]);
        Assert.Equal(4.14f, result.Physics.RotationSpeed, 3);
        Assert.Equal(103.5f, result.Reactor.EnergyRegenerationPerSecond);
        Assert.Equal(12000f, result.Physics.ForwardThrust);
        Assert.Equal(360f, result.Physics.MaximumSpeed);
    }

    [Fact]
    public void CommittedJson_BioRepellor_AppliesRotationAndRecharge()
    {
        var station = StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { RotationSpeed = 3.6f, ForwardThrust = 12000, MaximumSpeed = 360 },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        var result = UpgradeEffects.Apply(ship, station, ["21"]);
        Assert.Equal(4.14f, result.Physics.RotationSpeed, 3);
        Assert.Equal(103.5f, result.Reactor.EnergyRegenerationPerSecond);
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForEligibleRakKir_IsNone()
    {
        var session = await OpenAsync(StationWith(MoltorCore()), "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForIneligibleHornet_IsWeaponNotForHull()
    {
        var session = await OpenAsync(StationWith(MoltorCore()), "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForEligibleTarthist_IsNone()
    {
        var session = await OpenAsync(StationWith(BioRepellor()), "2010");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var session = await OpenAsync(StationWith(BioRepellor()), "2002");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20000);
    }
}
