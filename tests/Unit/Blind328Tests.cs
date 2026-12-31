using System.Collections.Immutable;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328Byd2f98dbc
{
    private static StationDefinition BuiltStation() =>
        OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);

    private static StationDefinition CommittedStation() => StationDefinition.FromJson(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static void AssertHullSet(string[] expected, IReadOnlyList<string> actual) =>
        Assert.Equal(expected.OrderBy(id => id, StringComparer.Ordinal), actual.OrderBy(id => id, StringComparer.Ordinal));

    private static void AssertEffect(UpgradeEffect effect, float extraEnergy = 0, float extraEnergyPerSecond = 0,
        float rotationSpeed = 0, float forwardThrust = 0, float maximumSpeed = 0, float hyperMaximumSpeed = 0,
        float maximumEnergy = 0, float energyRegeneration = 0, float maximumHull = 0)
    {
        Assert.Equal(forwardThrust, effect.ForwardThrust, 4);
        Assert.Equal(maximumSpeed, effect.MaximumSpeed, 4);
        Assert.Equal(hyperMaximumSpeed, effect.HyperMaximumSpeed, 4);
        Assert.Equal(rotationSpeed, effect.RotationSpeed, 4);
        Assert.Equal(maximumEnergy, effect.MaximumEnergy, 4);
        Assert.Equal(energyRegeneration, effect.EnergyRegeneration, 4);
        Assert.Equal(extraEnergy, effect.ExtraEnergy, 4);
        Assert.Equal(extraEnergyPerSecond, effect.ExtraEnergyPerSecond, 4);
        Assert.Equal(maximumHull, effect.MaximumHull, 4);
        Assert.Null(effect.Armor);
        Assert.Null(effect.WarpAbility);
    }

    private static StationDefinition Synthetic(params StationUpgrade[] upgrades) => new()
    {
        StationId = "synthetic",
        Name = "Synthetic",
        X = 0,
        Y = 0,
        DockRadius = 150,
        StartingWallet = 20000,
        Upgrades = upgrades,
    };

    private static async Task<StationProfileSession> OpenSeededAsync(StationDefinition station, string? hull,
        long wallet = 20000, IReadOnlyCollection<string>? owned = null)
    {
        var repo = new InMemoryProfileRepository();
        var profile = PlayerProfile.CreateNew("pilot", wallet, hull);
        if (owned is { Count: > 0 })
            profile = profile with { Upgrades = ImmutableSortedSet.CreateRange(StringComparer.Ordinal, owned) };
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(profile)).Status);
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("pilot")).Succeeded);
        return session;
    }

    private static void AssertUnchanged(StationProfileSession session, long wallet = 20000,
        IReadOnlyCollection<string>? owned = null, string? hull = null)
    {
        var profile = session.Profile!;
        Assert.Equal(wallet, profile.Wallet);
        Assert.Equal(0L, profile.Revision);
        Assert.Equal(hull, profile.ShipHullId);
        Assert.Equal(owned ?? Array.Empty<string>(), profile.Upgrades.OrderBy(id => id, StringComparer.Ordinal));
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_HasExactlyItsFourHullsAndPrices()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "20");
        Assert.Equal("Advanced Moltor Core", upgrade.Name);
        AssertHullSet(["2005", "2006", "2008", "2009"], upgrade.Hulls);
        Assert.Equal((20000L, (long?)15000), (upgrade.Price, upgrade.Sell));
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_HasExactlyItsTwoHullsAndPrices()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "21");
        Assert.Equal("Bio Repellor Pods", upgrade.Name);
        AssertHullSet(["2004", "2010"], upgrade.Hulls);
        Assert.Equal((15000L, (long?)11000), (upgrade.Price, upgrade.Sell));
        Assert.Equal(13, upgrade.HeldCategory);
        Assert.Equal("Thruster Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_HasExactlyItsThreeHullsAndPrices()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "22");
        Assert.Equal("Hyper Capacitor", upgrade.Name);
        AssertHullSet(["2003", "2008", "2012"], upgrade.Hulls);
        Assert.Equal((20000L, (long?)15000), (upgrade.Price, upgrade.Sell));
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
        var station = OriginalStationBuilder.Build(OriginalItemCatalog.Load(OriginalAssets.Root!),
            recipes: [], stationName: "Test", hulls: null);
        var moltor = station.Upgrades.Single(u => u.Id == "20");
        var bio = station.Upgrades.Single(u => u.Id == "21");
        var hyper = station.Upgrades.Single(u => u.Id == "22");
        Assert.Equal((20000L, (long?)15000), (moltor.Price, moltor.Sell));
        Assert.Equal((15000L, (long?)11000), (bio.Price, bio.Sell));
        Assert.Equal((20000L, (long?)15000), (hyper.Price, hyper.Sell));
        Assert.Empty(moltor.Hulls);
        Assert.Empty(bio.Hulls);
        Assert.Empty(hyper.Hulls);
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
        AssertHullSet(["2005", "2006", "2008", "2009"], a20.Hulls);
        AssertHullSet(["2005", "2006", "2008", "2009"], b20.Hulls);
        Assert.False(ReferenceEquals(a20.Hulls, b20.Hulls));
        ((IList<string>)a20.Hulls).Clear();
        Assert.Empty(a20.Hulls);
        AssertHullSet(["2005", "2006", "2008", "2009"], b20.Hulls);
    }

    [Fact]
    public void CommittedJson_ThreeUpgrades_CarryHullListsAndPrices()
    {
        var station = CommittedStation();
        var moltor = station.Upgrades.Single(u => u.Id == "20");
        var bio = station.Upgrades.Single(u => u.Id == "21");
        var hyper = station.Upgrades.Single(u => u.Id == "22");
        AssertHullSet(["2005", "2006", "2008", "2009"], moltor.Hulls);
        AssertHullSet(["2004", "2010"], bio.Hulls);
        AssertHullSet(["2003", "2008", "2012"], hyper.Hulls);
        Assert.Equal((20000L, (long?)15000), (moltor.Price, moltor.Sell));
        Assert.Equal((15000L, (long?)11000), (bio.Price, bio.Sell));
        Assert.Equal((20000L, (long?)15000), (hyper.Price, hyper.Sell));
    }

    [Fact]
    public void CommittedJson_CrlfAndBlankLines_ParseToSameHullLists()
    {
        var crlf = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json"))
            .ReplaceLineEndings("\r\n");
        var firstBreak = crlf.IndexOf("\r\n", StringComparison.Ordinal);
        Assert.True(firstBreak > 0);
        var mangled = crlf[..(firstBreak + 2)] + "\r\n" + crlf[(firstBreak + 2)..];
        var upgrade = StationDefinition.FromJson(mangled).Upgrades.Single(u => u.Id == "20");
        AssertHullSet(["2005", "2006", "2008", "2009"], upgrade.Hulls);
        Assert.Equal((20000L, (long?)15000), (upgrade.Price, upgrade.Sell));
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_AppliesEnergyAndRecharge()
    {
        var station = BuiltStation();
        var ship = new ShipDefinition
        {
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        AssertEffect(station.Upgrades.Single(u => u.Id == "20").Effect, extraEnergy: 100, extraEnergyPerSecond: 25);
        var upgraded = UpgradeEffects.Apply(ship, station, ["20"]);
        Assert.Equal(1800f, upgraded.Reactor.MaximumEnergy, 3);
        Assert.Equal(130f, upgraded.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_AddsEnergyOnly()
    {
        var station = BuiltStation();
        var ship = new ShipDefinition
        {
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        AssertEffect(station.Upgrades.Single(u => u.Id == "22").Effect, extraEnergy: 400);
        var upgraded = UpgradeEffects.Apply(ship, station, ["22"]);
        Assert.Equal(2100f, upgraded.Reactor.MaximumEnergy, 3);
        Assert.Equal(105f, upgraded.Reactor.EnergyRegenerationPerSecond, 3);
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
        AssertEffect(station.Upgrades.Single(u => u.Id == "21").Effect, rotationSpeed: 0.15f, extraEnergyPerSecond: -1.5f);
        var upgraded = UpgradeEffects.Apply(ship, station, ["21"]);
        Assert.Equal(4.14f, upgraded.Physics.RotationSpeed, 3);
        Assert.Equal(103.5f, upgraded.Reactor.EnergyRegenerationPerSecond, 3);
        Assert.Equal(12000f, upgraded.Physics.ForwardThrust, 3);
        Assert.Equal(360f, upgraded.Physics.MaximumSpeed, 3);
    }

    [Fact]
    public void CommittedJson_BioRepellor_AppliesRotationAndRecharge()
    {
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { RotationSpeed = 3.6f, ForwardThrust = 12000, MaximumSpeed = 360 },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        var upgraded = UpgradeEffects.Apply(ship, CommittedStation(), ["21"]);
        Assert.Equal(4.14f, upgraded.Physics.RotationSpeed, 3);
        Assert.Equal(103.5f, upgraded.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForEligibleRakKir_IsNone()
    {
        var station = Synthetic(new StationUpgrade("20", "Advanced Moltor Core", 20000)
        {
            HeldCategory = 12,
            Hulls = ["2005", "2006", "2008", "2009"],
            Effect = new UpgradeEffect { ExtraEnergy = 100 },
        });
        var session = await OpenSeededAsync(station, "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, hull: "2005");
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForIneligibleHornet_IsWeaponNotForHull()
    {
        var station = Synthetic(new StationUpgrade("20", "Advanced Moltor Core", 20000)
        {
            HeldCategory = 12,
            Hulls = ["2005", "2006", "2008", "2009"],
            Effect = new UpgradeEffect { ExtraEnergy = 100 },
        });
        var session = await OpenSeededAsync(station, "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, hull: "2000");
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForEligibleTarthist_IsNone()
    {
        var station = Synthetic(new StationUpgrade("21", "Bio Repellor Pods", 15000)
        {
            HeldCategory = 13,
            Hulls = ["2004", "2010"],
            Effect = new UpgradeEffect { RotationSpeed = 0.15f },
        });
        var session = await OpenSeededAsync(station, "2010");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, hull: "2010");
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var station = Synthetic(new StationUpgrade("21", "Bio Repellor Pods", 15000)
        {
            HeldCategory = 13,
            Hulls = ["2004", "2010"],
            Effect = new UpgradeEffect { RotationSpeed = 0.15f },
        });
        var session = await OpenSeededAsync(station, "2002");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("21"));
        AssertUnchanged(session, hull: "2002");
    }
}
