using System.Collections.Immutable;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328By53034742
{
    private static StationDefinition BuiltStation() =>
        OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);

    private static StationDefinition LoadCommitted() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static void AssertHullsExactly(StationUpgrade upgrade, params string[] expected) =>
        Assert.Equal(expected.OrderBy(id => id, StringComparer.Ordinal), upgrade.Hulls.OrderBy(id => id, StringComparer.Ordinal));

    private static StationDefinition Synthetic(params StationUpgrade[] upgrades) => new()
    {
        StationId = "synthetic",
        Name = "Test",
        X = 0,
        Y = 0,
        DockRadius = 150,
        StartingWallet = 20_000,
        Upgrades = upgrades,
    };

    private static StationUpgrade MoltorCore() => new("20", "Advanced Moltor Core", 20_000)
    {
        HeldCategory = 12,
        Sell = 15_000,
        Hulls = ["2005", "2006", "2008", "2009"],
        Effect = new UpgradeEffect { ExtraEnergy = 100, ExtraEnergyPerSecond = 25 },
    };

    private static StationUpgrade BioRepellor() => new("21", "Bio Repellor Pods", 15_000)
    {
        HeldCategory = 13,
        Sell = 11_000,
        Hulls = ["2004", "2010"],
        Effect = new UpgradeEffect { RotationSpeed = 0.15f, ExtraEnergyPerSecond = -1.5f },
    };

    private static async Task<StationProfileSession> OpenAsync(StationDefinition station, string? hull, params string[] owned)
    {
        var repo = new InMemoryProfileRepository();
        var profile = PlayerProfile.CreateNew("pilot", 20_000, hull)
            with { Upgrades = ImmutableSortedSet.Create<string>(StringComparer.Ordinal, owned) };
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(profile)).Status);
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("pilot")).Succeeded);
        return session;
    }

    private static void AssertProfileUnchanged(StationProfileSession session, params string[] owned)
    {
        var profile = session.Profile;
        Assert.NotNull(profile);
        Assert.Equal(20_000L, profile!.Wallet);
        Assert.Equal(0L, profile.Revision);
        Assert.Equal(owned.OrderBy(id => id, StringComparer.Ordinal), profile.Upgrades.OrderBy(id => id, StringComparer.Ordinal));
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_HasExactlyItsFourHullsAndPrices()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "20");

        Assert.Equal("Advanced Moltor Core", upgrade.Name);
        AssertHullsExactly(upgrade, "2005", "2006", "2008", "2009");
        Assert.DoesNotContain("2000", upgrade.Hulls);
        Assert.DoesNotContain("2002", upgrade.Hulls);
        Assert.DoesNotContain("starter_interceptor", upgrade.Hulls);
        Assert.Equal(20_000L, upgrade.Price);
        Assert.Equal(15_000L, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_HasExactlyItsTwoHullsAndPrices()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "21");

        Assert.Equal("Bio Repellor Pods", upgrade.Name);
        AssertHullsExactly(upgrade, "2004", "2010");
        Assert.DoesNotContain("2000", upgrade.Hulls);
        Assert.DoesNotContain("2002", upgrade.Hulls);
        Assert.DoesNotContain("starter_interceptor", upgrade.Hulls);
        Assert.Equal(15_000L, upgrade.Price);
        Assert.Equal(11_000L, upgrade.Sell);
        Assert.Equal(13, upgrade.HeldCategory);
        Assert.Equal("Thruster Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_HasExactlyItsThreeHullsAndPrices()
    {
        var upgrade = BuiltStation().Upgrades.Single(u => u.Id == "22");

        Assert.Equal("Hyper Capacitor", upgrade.Name);
        AssertHullsExactly(upgrade, "2003", "2008", "2012");
        Assert.DoesNotContain("2000", upgrade.Hulls);
        Assert.DoesNotContain("2002", upgrade.Hulls);
        Assert.DoesNotContain("starter_interceptor", upgrade.Hulls);
        Assert.Equal(20_000L, upgrade.Price);
        Assert.Equal(15_000L, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_ArmourUpgrades_HaveEmptyHulls()
    {
        var station = BuiltStation();
        var armour = station.Upgrades.Where(u => u.Family == "Hull Armor").ToList();

        Assert.Equal(35, station.Upgrades.Count);
        Assert.Equal(9, armour.Count);
        Assert.All(armour, u => Assert.Empty(u.Hulls));
    }

    [RequiresOriginalAssetsFact]
    public void InnerBuild_WithoutHullCatalog_LeavesHullsEmpty()
    {
        var station = OriginalStationBuilder.Build(OriginalItemCatalog.Load(OriginalAssets.Root!), recipes: [], stationName: "Test", hulls: null);

        var moltor = station.Upgrades.Single(u => u.Id == "20");
        var bio = station.Upgrades.Single(u => u.Id == "21");
        var hyper = station.Upgrades.Single(u => u.Id == "22");
        Assert.Equal((20_000L, 15_000L), (moltor.Price, moltor.Sell));
        Assert.Equal((15_000L, 11_000L), (bio.Price, bio.Sell));
        Assert.Equal((20_000L, 15_000L), (hyper.Price, hyper.Sell));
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
        var aUpgrade = a.Upgrades.Single(u => u.Id == "20");
        var bUpgrade = b.Upgrades.Single(u => u.Id == "20");

        AssertHullsExactly(aUpgrade, "2005", "2006", "2008", "2009");
        AssertHullsExactly(bUpgrade, "2005", "2006", "2008", "2009");
        Assert.False(ReferenceEquals(aUpgrade.Hulls, bUpgrade.Hulls));

        ((IList<string>)aUpgrade.Hulls).Clear();

        Assert.Empty(aUpgrade.Hulls);
        AssertHullsExactly(bUpgrade, "2005", "2006", "2008", "2009");
    }

    [Fact]
    public void CommittedJson_ThreeUpgrades_CarryHullListsAndPrices()
    {
        var station = LoadCommitted();
        var moltor = station.Upgrades.Single(u => u.Id == "20");
        var bio = station.Upgrades.Single(u => u.Id == "21");
        var hyper = station.Upgrades.Single(u => u.Id == "22");

        AssertHullsExactly(moltor, "2005", "2006", "2008", "2009");
        AssertHullsExactly(bio, "2004", "2010");
        AssertHullsExactly(hyper, "2003", "2008", "2012");
        Assert.Equal((20_000L, 15_000L), (moltor.Price, moltor.Sell));
        Assert.Equal((15_000L, 11_000L), (bio.Price, bio.Sell));
        Assert.Equal((20_000L, 15_000L), (hyper.Price, hyper.Sell));
    }

    [Fact]
    public void CommittedJson_CrlfAndBlankLines_ParseToSameHullLists()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json"));
        var lines = text.ReplaceLineEndings("\r\n").Split("\r\n").ToList();
        lines.Insert(2, "");
        var station = StationDefinition.FromJson(string.Join("\r\n", lines));
        var upgrade = station.Upgrades.Single(u => u.Id == "20");

        AssertHullsExactly(upgrade, "2005", "2006", "2008", "2009");
        Assert.Equal(20_000L, upgrade.Price);
        Assert.Equal(15_000L, upgrade.Sell);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_AppliesEnergyAndRecharge()
    {
        var station = BuiltStation();
        var upgrade = station.Upgrades.Single(u => u.Id == "20");
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };

        Assert.Equal(100f, upgrade.Effect.ExtraEnergy);
        Assert.Equal(25f, upgrade.Effect.ExtraEnergyPerSecond);
        Assert.Equal(0f, upgrade.Effect.ForwardThrust);
        Assert.Equal(0f, upgrade.Effect.MaximumSpeed);
        Assert.Equal(0f, upgrade.Effect.HyperMaximumSpeed);
        Assert.Equal(0f, upgrade.Effect.RotationSpeed);
        Assert.Equal(0f, upgrade.Effect.MaximumEnergy);
        Assert.Equal(0f, upgrade.Effect.EnergyRegeneration);
        Assert.Equal(0f, upgrade.Effect.MaximumHull);
        Assert.Null(upgrade.Effect.Armor);
        Assert.Null(upgrade.Effect.WarpAbility);

        var upgraded = UpgradeEffects.Apply(ship, station, ["20"]);
        Assert.Equal(1800f, upgraded.Reactor.MaximumEnergy, 3);
        Assert.Equal(130f, upgraded.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_AddsEnergyOnly()
    {
        var station = BuiltStation();
        var upgrade = station.Upgrades.Single(u => u.Id == "22");
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };

        Assert.Equal(400f, upgrade.Effect.ExtraEnergy);
        Assert.Equal(0f, upgrade.Effect.ExtraEnergyPerSecond);
        Assert.Equal(0f, upgrade.Effect.ForwardThrust);
        Assert.Equal(0f, upgrade.Effect.MaximumSpeed);
        Assert.Equal(0f, upgrade.Effect.HyperMaximumSpeed);
        Assert.Equal(0f, upgrade.Effect.RotationSpeed);
        Assert.Equal(0f, upgrade.Effect.MaximumEnergy);
        Assert.Equal(0f, upgrade.Effect.EnergyRegeneration);
        Assert.Equal(0f, upgrade.Effect.MaximumHull);
        Assert.Null(upgrade.Effect.Armor);
        Assert.Null(upgrade.Effect.WarpAbility);

        var upgraded = UpgradeEffects.Apply(ship, station, ["22"]);
        Assert.Equal(2100f, upgraded.Reactor.MaximumEnergy, 3);
        Assert.Equal(105f, upgraded.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_RaisesRotationAndLowersRecharge()
    {
        var station = BuiltStation();
        var upgrade = station.Upgrades.Single(u => u.Id == "21");
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { ForwardThrust = 12000, MaximumSpeed = 360, RotationSpeed = 3.6f },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };

        Assert.Equal(0.15f, upgrade.Effect.RotationSpeed);
        Assert.Equal(-1.5f, upgrade.Effect.ExtraEnergyPerSecond);
        Assert.Equal(0f, upgrade.Effect.ForwardThrust);
        Assert.Equal(0f, upgrade.Effect.MaximumSpeed);
        Assert.Equal(0f, upgrade.Effect.HyperMaximumSpeed);
        Assert.Equal(0f, upgrade.Effect.EnergyRegeneration);
        Assert.Equal(0f, upgrade.Effect.ExtraEnergy);
        Assert.Equal(0f, upgrade.Effect.MaximumEnergy);
        Assert.Equal(0f, upgrade.Effect.MaximumHull);
        Assert.Null(upgrade.Effect.Armor);
        Assert.Null(upgrade.Effect.WarpAbility);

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
            Physics = new ShipPhysics { ForwardThrust = 12000, MaximumSpeed = 360, RotationSpeed = 3.6f },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };

        var upgraded = UpgradeEffects.Apply(ship, LoadCommitted(), ["21"]);

        Assert.Equal(4.14f, upgraded.Physics.RotationSpeed, 3);
        Assert.Equal(103.5f, upgraded.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForEligibleRakKir_IsNone()
    {
        var session = await OpenAsync(Synthetic(MoltorCore()), "2005");

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForIneligibleHornet_IsWeaponNotForHull()
    {
        var session = await OpenAsync(Synthetic(MoltorCore()), "2000");

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForEligibleTarthist_IsNone()
    {
        var session = await OpenAsync(Synthetic(BioRepellor()), "2010");

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var session = await OpenAsync(Synthetic(BioRepellor()), "2002");

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("21"));
        AssertProfileUnchanged(session);
    }
}
