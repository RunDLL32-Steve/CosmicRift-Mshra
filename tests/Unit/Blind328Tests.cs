using System.Collections.Immutable;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328Byc9f5f1e3
{
    private static StationDefinition BuildOuter() =>
        OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);

    private static StationDefinition CommittedStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static void AssertHullSet(IReadOnlyList<string> actual, params string[] expected)
    {
        Assert.Equal(expected.Length, actual.Count);
        Assert.True(actual.ToHashSet(StringComparer.Ordinal).SetEquals(expected), $"Expected hulls {{{string.Join(",", expected)}}}, got {{{string.Join(",", actual)}}}.");
    }

    private static void AssertUnchanged(StationProfileSession session, long wallet, string? hull, params string[] owned)
    {
        var profile = session.Profile;
        Assert.NotNull(profile);
        Assert.Equal(wallet, profile.Wallet);
        Assert.Equal(hull, profile.ShipHullId);
        Assert.Equal(0, profile.Revision);
        Assert.Equal(owned.Length, profile.Upgrades.Count);
        Assert.True(profile.Upgrades.ToHashSet(StringComparer.Ordinal).SetEquals(owned), $"Expected upgrades {{{string.Join(",", owned)}}}, got {{{string.Join(",", profile.Upgrades)}}}.");
    }

    private static StationUpgrade Up(string id, long price, int heldCategory, string[] hulls, UpgradeEffect effect) =>
        new(id, id, price) { HeldCategory = heldCategory, Hulls = hulls, Effect = effect };

    private static StationDefinition Synthetic(params StationUpgrade[] upgrades) =>
        new() { StationId = "synthetic", Name = "Synthetic", X = 0, Y = 0, DockRadius = 150, Upgrades = upgrades };

    private static async Task<StationProfileSession> OpenAsync(StationDefinition station, string? hull, long wallet = 20_000, string[]? owned = null)
    {
        var repo = new InMemoryProfileRepository();
        var profile = PlayerProfile.CreateNew("pilot", wallet, hull);
        if (owned is not null)
            profile = profile with { Upgrades = ImmutableSortedSet.Create(StringComparer.Ordinal, owned) };
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(profile)).Status);
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("pilot")).Succeeded);
        return session;
    }

    private static StationDefinition MoltorStation() => Synthetic(
        Up("20", 20_000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100, ExtraEnergyPerSecond = 25 }));

    private static ShipDefinition EnergyShip() =>
        new() { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_HasExactlyItsFourHullsAndPrices()
    {
        var upgrade = BuildOuter().Upgrades.Single(u => u.Id == "20");
        AssertHullSet(upgrade.Hulls, "2005", "2006", "2008", "2009");
        Assert.Equal(20_000L, upgrade.Price);
        Assert.Equal(15_000L, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_HasExactlyItsTwoHullsAndPrices()
    {
        var upgrade = BuildOuter().Upgrades.Single(u => u.Id == "21");
        AssertHullSet(upgrade.Hulls, "2004", "2010");
        Assert.Equal(15_000L, upgrade.Price);
        Assert.Equal(11_000L, upgrade.Sell);
        Assert.Equal(13, upgrade.HeldCategory);
        Assert.Equal("Thruster Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_HasExactlyItsThreeHullsAndPrices()
    {
        var upgrade = BuildOuter().Upgrades.Single(u => u.Id == "22");
        AssertHullSet(upgrade.Hulls, "2003", "2008", "2012");
        Assert.Equal(20_000L, upgrade.Price);
        Assert.Equal(15_000L, upgrade.Sell);
        Assert.Equal(12, upgrade.HeldCategory);
        Assert.Equal("Power Mods", upgrade.Family);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_ArmourUpgrades_HaveEmptyHulls()
    {
        var station = BuildOuter();
        Assert.Equal(35, station.Upgrades.Count);
        var armour = station.Upgrades.Where(u => u.Family == "Hull Armor").ToArray();
        Assert.Equal(9, armour.Length);
        Assert.All(armour, u => Assert.Empty(u.Hulls));
    }

    [RequiresOriginalAssetsFact]
    public void InnerBuild_WithoutHullCatalog_LeavesHullsEmpty()
    {
        var station = OriginalStationBuilder.Build(OriginalItemCatalog.Load(OriginalAssets.Root!), [], "Test", hulls: null);
        var moltor = station.Upgrades.Single(u => u.Id == "20");
        var bio = station.Upgrades.Single(u => u.Id == "21");
        var hyper = station.Upgrades.Single(u => u.Id == "22");
        Assert.Empty(moltor.Hulls);
        Assert.Empty(bio.Hulls);
        Assert.Empty(hyper.Hulls);
        Assert.Equal((20_000L, 15_000L), (moltor.Price, moltor.Sell));
        Assert.Equal((15_000L, 11_000L), (bio.Price, bio.Sell));
        Assert.Equal((20_000L, 15_000L), (hyper.Price, hyper.Sell));
    }

    [RequiresOriginalAssetsFact]
    public void TwoBuilds_HaveIndependentHullLists()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var hulls = OriginalHullCatalog.Load(OriginalAssets.Root!);
        var a = OriginalStationBuilder.Build(items, [], "Test", hulls: hulls);
        var b = OriginalStationBuilder.Build(items, [], "Test", hulls: hulls);
        var a20 = a.Upgrades.Single(u => u.Id == "20");
        var b20 = b.Upgrades.Single(u => u.Id == "20");
        AssertHullSet(a20.Hulls, "2005", "2006", "2008", "2009");
        AssertHullSet(b20.Hulls, "2005", "2006", "2008", "2009");
        Assert.False(ReferenceEquals(a20.Hulls, b20.Hulls));
        ((IList<string>)a20.Hulls).Clear();
        Assert.Empty(a20.Hulls);
        AssertHullSet(b20.Hulls, "2005", "2006", "2008", "2009");
    }

    [Fact]
    public void CommittedJson_ThreeUpgrades_CarryHullListsAndPrices()
    {
        var station = CommittedStation();
        var moltor = station.Upgrades.Single(u => u.Id == "20");
        var bio = station.Upgrades.Single(u => u.Id == "21");
        var hyper = station.Upgrades.Single(u => u.Id == "22");
        AssertHullSet(moltor.Hulls, "2005", "2006", "2008", "2009");
        AssertHullSet(bio.Hulls, "2004", "2010");
        AssertHullSet(hyper.Hulls, "2003", "2008", "2012");
        Assert.Equal((20_000L, 15_000L), (moltor.Price, moltor.Sell));
        Assert.Equal((15_000L, 11_000L), (bio.Price, bio.Sell));
        Assert.Equal((20_000L, 15_000L), (hyper.Price, hyper.Sell));
    }

    [Fact]
    public void CommittedJson_CrlfAndBlankLines_ParseToSameHullLists()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json"));
        var lines = text.ReplaceLineEndings("\r\n").Split("\r\n");
        var mutated = string.Join("\r\n", lines.Take(1).Concat([""]).Concat(lines.Skip(1)));
        var station = StationDefinition.FromJson(mutated);
        var moltor = station.Upgrades.Single(u => u.Id == "20");
        AssertHullSet(moltor.Hulls, "2005", "2006", "2008", "2009");
        Assert.Equal((20_000L, 15_000L), (moltor.Price, moltor.Sell));
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_MoltorCore_AppliesEnergyAndRecharge()
    {
        var station = BuildOuter();
        var upgrade = station.Upgrades.Single(u => u.Id == "20");
        var effect = upgrade.Effect;
        Assert.Equal(100f, effect.ExtraEnergy);
        Assert.Equal(25f, effect.ExtraEnergyPerSecond);
        Assert.Equal(0f, effect.ForwardThrust);
        Assert.Equal(0f, effect.MaximumSpeed);
        Assert.Equal(0f, effect.HyperMaximumSpeed);
        Assert.Equal(0f, effect.RotationSpeed);
        Assert.Equal(0f, effect.MaximumEnergy);
        Assert.Equal(0f, effect.EnergyRegeneration);
        Assert.Equal(0f, effect.MaximumHull);
        Assert.Null(effect.Armor);
        Assert.Null(effect.WarpAbility);
        var result = UpgradeEffects.Apply(EnergyShip(), station, ["20"]);
        Assert.Equal(1800f, result.Reactor.MaximumEnergy, 3);
        Assert.Equal(130f, result.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_HyperCapacitor_AddsEnergyOnly()
    {
        var station = BuildOuter();
        var upgrade = station.Upgrades.Single(u => u.Id == "22");
        var effect = upgrade.Effect;
        Assert.Equal(400f, effect.ExtraEnergy);
        Assert.Equal(0f, effect.ExtraEnergyPerSecond);
        Assert.Equal(0f, effect.ForwardThrust);
        Assert.Equal(0f, effect.MaximumSpeed);
        Assert.Equal(0f, effect.HyperMaximumSpeed);
        Assert.Equal(0f, effect.RotationSpeed);
        Assert.Equal(0f, effect.MaximumEnergy);
        Assert.Equal(0f, effect.EnergyRegeneration);
        Assert.Equal(0f, effect.MaximumHull);
        Assert.Null(effect.Armor);
        Assert.Null(effect.WarpAbility);
        var result = UpgradeEffects.Apply(EnergyShip(), station, ["22"]);
        Assert.Equal(2100f, result.Reactor.MaximumEnergy, 3);
        Assert.Equal(105f, result.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_BioRepellor_RaisesRotationAndLowersRecharge()
    {
        var station = BuildOuter();
        var upgrade = station.Upgrades.Single(u => u.Id == "21");
        var effect = upgrade.Effect;
        Assert.Equal(0.15f, effect.RotationSpeed);
        Assert.Equal(-1.5f, effect.ExtraEnergyPerSecond);
        Assert.Equal(0f, effect.ForwardThrust);
        Assert.Equal(0f, effect.MaximumSpeed);
        Assert.Equal(0f, effect.HyperMaximumSpeed);
        Assert.Equal(0f, effect.ExtraEnergy);
        Assert.Equal(0f, effect.MaximumEnergy);
        Assert.Equal(0f, effect.EnergyRegeneration);
        Assert.Equal(0f, effect.MaximumHull);
        Assert.Null(effect.Armor);
        Assert.Null(effect.WarpAbility);
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { RotationSpeed = 3.6f, ForwardThrust = 12000, MaximumSpeed = 360 },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        var result = UpgradeEffects.Apply(ship, station, ["21"]);
        Assert.Equal(4.14f, result.Physics.RotationSpeed, 4);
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
        var result = UpgradeEffects.Apply(ship, CommittedStation(), ["21"]);
        Assert.Equal(4.14f, result.Physics.RotationSpeed, 4);
        Assert.Equal(103.5f, result.Reactor.EnergyRegenerationPerSecond, 3);
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForEligibleRakKir_IsNone()
    {
        var session = await OpenAsync(MoltorStation(), "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20_000, "2005");
    }

    [Fact]
    public async Task Refusal_MoltorCore_ForIneligibleHornet_IsWeaponNotForHull()
    {
        var session = await OpenAsync(MoltorStation(), "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20_000, "2000");
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForEligibleTarthist_IsNone()
    {
        var station = Synthetic(Up("21", 15_000, 13, ["2004", "2010"],
            new UpgradeEffect { RotationSpeed = 0.15f, ExtraEnergyPerSecond = -1.5f }));
        var session = await OpenAsync(station, "2010");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20_000, "2010");
    }

    [Fact]
    public async Task Refusal_BioRepellor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var station = Synthetic(Up("21", 15_000, 13, ["2004", "2010"],
            new UpgradeEffect { RotationSpeed = 0.15f, ExtraEnergyPerSecond = -1.5f }));
        var session = await OpenAsync(station, "2002");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20_000, "2002");
    }
}
