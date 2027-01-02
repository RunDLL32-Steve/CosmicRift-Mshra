using System.Collections.Immutable;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F161–RT-F163: hull eligibility for Advanced Moltor Core (id 20), Bio Repellor Pods (id 21) and Hyper Capacitor
/// (id 22), from ITM/Rogue_mp.itm rows 91–93 f[5] skill logic. Hull gating is RECONSTRUCTED/NEW (the emulator parses
/// skillLogic for every item but never applies utility fields); the reading follows the weapon precedent.
/// </summary>
public sealed class UpgradeHullEligibility328Tests
{
    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static async Task<StationProfileSession> OpenInHullAsync(StationDefinition station, string hull, long wallet = 100_000, string profileId = "f161-pilot")
    {
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(PlayerProfile.CreateNew(profileId, wallet, hull))).Status);
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(profileId)).Succeeded);
        return session;
    }

    private static async Task<StationProfileSession> OpenWithUpgradesAsync(StationDefinition station, string hull, params string[] owned)
    {
        var repo = new InMemoryProfileRepository();
        var profile = PlayerProfile.CreateNew("f161-owned", 100_000, hull)
        with
        { Upgrades = ImmutableSortedSet.CreateRange(StringComparer.Ordinal, owned) };
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.CreateAsync(profile)).Status);
        var session = new StationProfileSession(repo, station, hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync("f161-owned")).Succeeded);
        return session;
    }

    private static StationUpgrade Synthetic(string id, long price, int heldCategory, IReadOnlyList<string> hulls, UpgradeEffect? effect = null) =>
        new(id, id, price)
        {
            HeldCategory = heldCategory,
            Hulls = hulls,
            Effect = effect ?? new UpgradeEffect { ExtraEnergy = 10 },
        };

    private static StationDefinition SyntheticStation(params StationUpgrade[] upgrades) =>
        new() { StationId = "synthetic", Name = "Synthetic", X = 0, Y = 0, DockRadius = 150, Upgrades = upgrades.ToList() };

    [RequiresOriginalAssetsFact]
    public void BuiltStation_CarriesExactHullListsPricesAndSellsForIds20To22()
    {
        var station = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);

        StationUpgrade ById(string id) => station.Upgrades.Single(u => u.Id == id);
        Assert.Equal(("20", "Advanced Moltor Core", "Power Mods", 12, 20000L, (long?)15000),
            (ById("20").Id, ById("20").Name, ById("20").Family, ById("20").HeldCategory, ById("20").Price, ById("20").Sell));
        Assert.Equal(("21", "Bio Repellor Pods", "Thruster Mods", 13, 15000L, (long?)11000),
            (ById("21").Id, ById("21").Name, ById("21").Family, ById("21").HeldCategory, ById("21").Price, ById("21").Sell));
        Assert.Equal(("22", "Hyper Capacitor", "Power Mods", 12, 20000L, (long?)15000),
            (ById("22").Id, ById("22").Name, ById("22").Family, ById("22").HeldCategory, ById("22").Price, ById("22").Sell));

        // Catalog (RPG) order, as OriginalWeaponBuilder.HullsFor returns it.
        Assert.Equal(new[] { "2005", "2006", "2008", "2009" }, ById("20").Hulls); // Rak'Kir, Rip'Pir, Zap'Pir, Zag'Gir
        Assert.Equal(new[] { "2004", "2010" }, ById("21").Hulls); // Mastakith, Tarthist
        Assert.Equal(new[] { "2012", "2003", "2008" }, ById("22").Hulls); // Ravager, Kragath, Zap'Pir
        foreach (var id in new[] { "20", "21", "22" })
            Assert.Equal(ById(id).Hulls.Distinct(StringComparer.Ordinal).Count(), ById(id).Hulls.Count);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltStation_ArmourHasEmptyHullsWhileUpgradesAreGated()
    {
        var station = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        Assert.Contains(station.Upgrades, u => u.Family == OriginalArmor.ArmorCategory);
        Assert.All(station.Upgrades.Where(u => u.Family == OriginalArmor.ArmorCategory), u => Assert.Empty(u.Hulls));
        Assert.Contains(station.Upgrades, u => u.Hulls.Count > 0);
    }

    [Fact]
    public void CommittedStation_CarriesSameHullListsForIds20To22()
    {
        var station = LoadStation();
        StationUpgrade ById(string id) => station.Upgrades.Single(u => u.Id == id);
        Assert.Equal(new[] { "2005", "2006", "2008", "2009" }, ById("20").Hulls);
        Assert.Equal(new[] { "2004", "2010" }, ById("21").Hulls);
        Assert.Equal(new[] { "2012", "2003", "2008" }, ById("22").Hulls);
        Assert.Equal((20000L, (long?)15000), (ById("20").Price, ById("20").Sell));
        Assert.Equal((15000L, (long?)11000), (ById("21").Price, ById("21").Sell));
        Assert.Equal((20000L, (long?)15000), (ById("22").Price, ById("22").Sell));
        Assert.All(station.Upgrades.Where(u => u.Family == OriginalArmor.ArmorCategory), u => Assert.Empty(u.Hulls));
    }

    [Fact]
    public void HullLists_SurviveJsonRoundTrip()
    {
        var station = LoadStation();
        var reloaded = StationDefinition.FromJson(station.ToJson());
        foreach (var id in new[] { "20", "21", "22" })
            Assert.Equal(station.Upgrades.Single(u => u.Id == id).Hulls, reloaded.Upgrades.Single(u => u.Id == id).Hulls);
    }

    [Fact]
    public void AdvancedMoltorCore_AddsEnergyAndRecharge()
    {
        var station = LoadStation();
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };
        var upgraded = UpgradeEffects.Apply(ship, station, ["20"]);
        Assert.Equal(1800f, upgraded.Reactor.MaximumEnergy);
        Assert.Equal(130f, upgraded.Reactor.EnergyRegenerationPerSecond);
    }

    [Fact]
    public void BioRepellorPods_ScaleRotationAndLowerRecharge()
    {
        var station = LoadStation();
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { ForwardThrust = 16870, MaximumSpeed = 325, RotationSpeed = 3.6f },
            Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 },
        };
        var upgraded = UpgradeEffects.Apply(ship, station, ["21"]);
        Assert.Equal(4.14f, upgraded.Physics.RotationSpeed, 4);
        Assert.Equal(103.5f, upgraded.Reactor.EnergyRegenerationPerSecond, 4);
        Assert.Equal(ship.Physics.ForwardThrust, upgraded.Physics.ForwardThrust);
        Assert.Equal(ship.Physics.MaximumSpeed, upgraded.Physics.MaximumSpeed);
    }

    [Fact]
    public void HyperCapacitor_AddsEnergyOnly()
    {
        var station = LoadStation();
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };
        var upgraded = UpgradeEffects.Apply(ship, station, ["22"]);
        Assert.Equal(2100f, upgraded.Reactor.MaximumEnergy);
        Assert.Equal(105f, upgraded.Reactor.EnergyRegenerationPerSecond);
    }

    [Theory]
    [InlineData("20", "2005")]
    [InlineData("20", "2006")]
    [InlineData("20", "2008")]
    [InlineData("20", "2009")]
    [InlineData("21", "2010")]
    [InlineData("21", "2004")]
    [InlineData("22", "2008")]
    [InlineData("22", "2003")]
    [InlineData("22", "2012")]
    public async Task Refusal_EligibleHullIsAllowedForEachUpgrade(string upgradeId, string hull)
    {
        var session = await OpenInHullAsync(LoadStation(), hull);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal(upgradeId));
    }

    [Theory]
    [InlineData("20", "2000")]
    [InlineData("20", "2002")]
    [InlineData("21", "2000")]
    [InlineData("21", "2002")]
    [InlineData("22", "2000")]
    [InlineData("22", "2002")]
    public async Task Refusal_IneligibleHullIsRefusedForEachUpgrade(string upgradeId, string hull)
    {
        var session = await OpenInHullAsync(LoadStation(), hull);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal(upgradeId));
    }

    [Fact]
    public async Task BuyUpgrade_IneligibleHullIsRefusedWithoutCharge()
    {
        var session = await OpenInHullAsync(LoadStation(), "2000", wallet: 100_000);
        var before = session.Profile!;
        var result = await session.BuyUpgradeAsync("20", LoadStation().X, LoadStation().Y);
        Assert.Equal((TransactionStatus.Rejected, RejectionReason.WeaponNotForHull), (result.Status, result.Reason));
        Assert.Same(before, session.Profile);
        Assert.Equal(100_000, session.Profile!.Wallet);
        Assert.DoesNotContain("20", session.Profile!.Upgrades);
    }

    [Fact]
    public async Task BuyUpgrade_RepeatedBuyChargesOnceAndReportsAlreadyOwned()
    {
        var station = LoadStation();
        var session = await OpenInHullAsync(station, "2005", wallet: 50_000);
        Assert.Equal(TransactionStatus.Applied, (await session.BuyUpgradeAsync("20", station.X, station.Y)).Status);
        Assert.Equal(30_000, session.Profile!.Wallet);
        var again = await session.BuyUpgradeAsync("20", station.X, station.Y);
        Assert.Equal((TransactionStatus.Rejected, RejectionReason.UpgradeAlreadyOwned), (again.Status, again.Reason));
        Assert.Equal(30_000, session.Profile!.Wallet);
    }

    [Fact]
    public async Task Refusal_RepeatedCallsAreStableAndChangeNothing()
    {
        var session = await OpenInHullAsync(LoadStation(), "2000");
        var before = session.Profile!;
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        Assert.Same(before, session.Profile);
    }

    [Fact]
    public async Task HullCheck_ComesBeforeEffectCheck()
    {
        var station = SyntheticStation(Synthetic("20", 20_000, 12, ["2005"], UpgradeEffect.None));
        Assert.Equal(RejectionReason.WeaponNotForHull, (await OpenInHullAsync(station, "2000")).UpgradeRefusal("20"));
        Assert.Equal(RejectionReason.UpgradeHasNoEffect, (await OpenInHullAsync(station, "2005")).UpgradeRefusal("20"));
    }

    [Fact]
    public async Task HullCheck_ComesAfterAlreadyOwnedGuard()
    {
        var station = SyntheticStation(Synthetic("20", 20_000, 12, ["2005"]));
        var session = await OpenWithUpgradesAsync(station, "2000", "20");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
    }

    [Fact]
    public async Task HullCheck_ComesBeforeSlotCheck()
    {
        var station = SyntheticStation(
            Synthetic("99", 99_999, 12, []),
            Synthetic("20", 20_000, 12, ["2005"]));
        Assert.Equal(RejectionReason.WeaponNotForHull, (await OpenWithUpgradesAsync(station, "2000", "99")).UpgradeRefusal("20"));
        Assert.Equal(RejectionReason.UpgradeSlotHeld, (await OpenWithUpgradesAsync(station, "2005", "99")).UpgradeRefusal("20"));
    }

    [Fact]
    public async Task EmptyHulls_MeansUnrestricted()
    {
        var station = SyntheticStation(Synthetic("20", 20_000, 12, []));
        Assert.Equal(RejectionReason.None, (await OpenInHullAsync(station, "2000")).UpgradeRefusal("20"));
        Assert.Equal(RejectionReason.None, (await OpenInHullAsync(station, "2002")).UpgradeRefusal("20"));
    }

    [Fact]
    public async Task UnknownUpgrade_AndNoProfile_ReturnNone()
    {
        var station = SyntheticStation(Synthetic("20", 20_000, 12, ["2005"]));
        var unopened = new StationProfileSession(new InMemoryProfileRepository(), station, "2000", TestCargo.Capacity);
        Assert.Equal(RejectionReason.None, unopened.UpgradeRefusal("20"));
        Assert.Equal(RejectionReason.None, (await OpenInHullAsync(station, "2000")).UpgradeRefusal("9999"));
    }

    [Fact]
    public void HeldCategory_MoltorAndHyperCapacitorShareOneSlot()
    {
        var station = LoadStation();
        var active = UpgradeEffects.Active(station, ["20", "22"]);
        Assert.Single(active);
        Assert.Equal("20", active[0].Id); // equal price: id tie-break keeps the lower id
        Assert.Equal(2, UpgradeEffects.Active(station, ["20", "21"]).Count); // categories 12 and 13 are separate slots
    }

    [Fact]
    public void HeldCategoryLimit_CountsUnlimitedAndLimitedTogether()
    {
        var station = SyntheticStation(
            Synthetic("a", 10, 0, []),
            Synthetic("b", 10, 12, []),
            Synthetic("c", 20, 12, []));
        Assert.Equal(new[] { "a", "c" }, UpgradeEffects.Active(station, ["a", "b", "c"]).Select(u => u.Id));
    }

    [Fact]
    public async Task DuplicateUpgradeId_FirstRawEntryWins_WhenFirstIsUnpriced()
    {
        var station = SyntheticStation(
            new StationUpgrade("20", "First", 0) { HeldCategory = 12, Hulls = [], Sell = 111, Effect = new UpgradeEffect { ExtraEnergy = 100 } },
            new StationUpgrade("20", "Second", 20_000) { HeldCategory = 12, Hulls = ["2006"], Sell = 5000, Effect = new UpgradeEffect { ExtraEnergy = 1 } });
        var prices = station.CreatePriceTable();
        Assert.False(prices.TryGetUpgradePrice(station.StationId, "20", out _));
        Assert.True(prices.TryGetUpgradeSellPrice(station.StationId, "20", out var resale));
        Assert.Equal(111L, resale);
        // The first raw entry is unrestricted, so the gated second entry does not refuse hull 2000.
        var session = await OpenInHullAsync(station, "2000");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        Assert.Equal(111L, session.UpgradeResale("20"));
    }

    [Fact]
    public async Task DuplicateUpgradeId_FirstRawEntryWins_WhenFirstHasNullSell()
    {
        var station = SyntheticStation(
            new StationUpgrade("20", "First", 20_000) { HeldCategory = 12, Hulls = ["2005"], Effect = new UpgradeEffect { ExtraEnergy = 100 } },
            new StationUpgrade("20", "Second", 9_999) { HeldCategory = 12, Hulls = [], Sell = 5000, Effect = new UpgradeEffect { ExtraEnergy = 1 } });
        var prices = station.CreatePriceTable();
        Assert.True(prices.TryGetUpgradePrice(station.StationId, "20", out var price));
        Assert.Equal(20_000L, price);
        Assert.False(prices.TryGetUpgradeSellPrice(station.StationId, "20", out _));
        var ineligible = await OpenInHullAsync(station, "2006");
        Assert.Equal(RejectionReason.WeaponNotForHull, ineligible.UpgradeRefusal("20"));
        Assert.Null(ineligible.UpgradeResale("20"));
        var eligible = await OpenInHullAsync(station, "2005", profileId: "f161-eligible");
        Assert.Equal(RejectionReason.None, eligible.UpgradeRefusal("20"));
    }

    [Fact]
    public async Task DuplicateUpgradeId_FirstRawEntryWins_WhenSecondIsUnpriced()
    {
        var station = SyntheticStation(
            new StationUpgrade("20", "First", 20_000) { HeldCategory = 12, Hulls = ["2005"], Sell = 15_000, Effect = new UpgradeEffect { ExtraEnergy = 100 } },
            new StationUpgrade("20", "Second", 0) { HeldCategory = 12, Hulls = [], Effect = new UpgradeEffect { ExtraEnergy = 1 } });
        var prices = station.CreatePriceTable();
        Assert.True(prices.TryGetUpgradePrice(station.StationId, "20", out var price));
        Assert.Equal(20_000L, price);
        Assert.True(prices.TryGetUpgradeSellPrice(station.StationId, "20", out var resale));
        Assert.Equal(15_000L, resale);
        Assert.Equal(RejectionReason.WeaponNotForHull, (await OpenInHullAsync(station, "2006")).UpgradeRefusal("20"));
        Assert.Equal(RejectionReason.None, (await OpenInHullAsync(station, "2005", profileId: "f161-second-unpriced")).UpgradeRefusal("20"));
    }

    [Fact]
    public async Task NullHulls_IsUnrestrictedAndDoesNotThrow()
    {
        var station = SyntheticStation(new StationUpgrade("20", "Null Hulls", 20_000)
        {
            HeldCategory = 12,
            Hulls = null!,
            Effect = new UpgradeEffect { ExtraEnergy = 100 },
        });
        var session = await OpenInHullAsync(station, "2000");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        // A no-effect upgrade with null Hulls reaches the effect check, not a crash.
        var noEffect = SyntheticStation(new StationUpgrade("21", "Null Hulls No Effect", 15_000)
        {
            HeldCategory = 13,
            Hulls = null!,
            Effect = UpgradeEffect.None,
        });
        Assert.Equal(RejectionReason.UpgradeHasNoEffect, (await OpenInHullAsync(noEffect, "2000", profileId: "f161-null-no-effect")).UpgradeRefusal("21"));
    }

    [Fact]
    public async Task DuplicateAcrossUpgradeAndWeapon_WeaponFirstWinsForPriceSellAndRefusal()
    {
        var station = new StationDefinition
        {
            StationId = "synthetic",
            Name = "Synthetic",
            X = 0,
            Y = 0,
            DockRadius = 150,
            Upgrades = [new StationUpgrade("20", "Upgrade Twenty", 100)
            {
                HeldCategory = 12,
                Hulls = [],
                Sell = 50,
                Effect = new UpgradeEffect { ExtraEnergy = 100 },
            }],
            Weapons = [new StationWeapon("20", "Weapon Twenty", 9999)
            {
                HeldCategory = 5,
                Hulls = ["2005"],
                Sell = 111,
            }],
        };
        var prices = station.CreatePriceTable();
        Assert.True(prices.TryGetUpgradePrice(station.StationId, "20", out var price));
        Assert.Equal(9999L, price);
        Assert.True(prices.TryGetUpgradeSellPrice(station.StationId, "20", out var resale));
        Assert.Equal(111L, resale);
        Assert.Equal("Weapon Twenty", station.NameOf("20"));
        // The weapon's hulls gate the id even though the upgrade entry is unrestricted.
        Assert.Equal(RejectionReason.WeaponNotForHull, (await OpenInHullAsync(station, "2000")).UpgradeRefusal("20"));
        var eligible = await OpenInHullAsync(station, "2005", profileId: "f161-cross-eligible");
        Assert.Equal(RejectionReason.None, eligible.UpgradeRefusal("20"));
        Assert.Equal(111L, eligible.UpgradeResale("20"));
    }

    [Fact]
    public async Task DuplicateAcrossUpgradeAndWeapon_NullWeaponSellBlocksUpgradeSell()
    {
        var station = new StationDefinition
        {
            StationId = "synthetic",
            Name = "Synthetic",
            X = 0,
            Y = 0,
            DockRadius = 150,
            Upgrades = [new StationUpgrade("20", "Upgrade Twenty", 100)
            {
                HeldCategory = 12,
                Hulls = [],
                Sell = 50,
                Effect = new UpgradeEffect { ExtraEnergy = 100 },
            }],
            Weapons = [new StationWeapon("20", "Weapon Twenty", 9999)
            {
                HeldCategory = 5,
                Hulls = ["2005"],
            }],
        };
        var prices = station.CreatePriceTable();
        Assert.True(prices.TryGetUpgradePrice(station.StationId, "20", out var price));
        Assert.Equal(9999L, price);
        Assert.False(prices.TryGetUpgradeSellPrice(station.StationId, "20", out _));
        var session = await OpenInHullAsync(station, "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        Assert.Null(session.UpgradeResale("20"));
    }

    [Fact]
    public void Active_DuplicateId_FirstEntryWinsOverHigherPricedDuplicate()
    {
        // Reviewer example: first "20" (100, +100 energy) vs second "20" (20000, +1 energy).
        var station = SyntheticStation(
            Synthetic("20", 100, 12, [], new UpgradeEffect { ExtraEnergy = 100 }),
            Synthetic("20", 20_000, 12, [], new UpgradeEffect { ExtraEnergy = 1 }));
        var active = UpgradeEffects.Active(station, ["20"]);
        Assert.Single(active);
        Assert.Equal(100L, active[0].Price);
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700 } };
        Assert.Equal(1800f, UpgradeEffects.Apply(ship, station, ["20"]).Reactor.MaximumEnergy);
    }

    [Fact]
    public void Active_DuplicateId_FirstEntryPriceDecidesAgainstOtherUpgradeInSlot()
    {
        // The later duplicate's 20000 must not steal the f[20]=12 slot from "22" (15000):
        // the first "20" entry (100) loses to it.
        var station = SyntheticStation(
            Synthetic("20", 100, 12, [], new UpgradeEffect { ExtraEnergy = 100 }),
            Synthetic("20", 20_000, 12, [], new UpgradeEffect { ExtraEnergy = 1 }),
            Synthetic("22", 15_000, 12, [], new UpgradeEffect { ExtraEnergy = 400 }));
        Assert.Equal(new[] { "22" }, UpgradeEffects.Active(station, ["20", "22"]).Select(u => u.Id));
    }

    [Fact]
    public void Active_DuplicateIdInDifferentCategories_IsActiveOnlyOnce()
    {
        var station = SyntheticStation(
            Synthetic("20", 100, 12, [], new UpgradeEffect { ExtraEnergy = 100 }),
            Synthetic("20", 20_000, 13, [], new UpgradeEffect { ExtraEnergy = 1 }));
        Assert.Single(UpgradeEffects.Active(station, ["20"]));
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700 } };
        Assert.Equal(1800f, UpgradeEffects.Apply(ship, station, ["20"]).Reactor.MaximumEnergy);
    }

    [RequiresOriginalAssetsFact]
    public void BuiltHulls_AreIndependentBetweenBuilds()
    {
        var first = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        var second = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        var firstHulls = Assert.IsType<List<string>>(first.Upgrades.Single(u => u.Id == "20").Hulls);
        firstHulls.Add("9999");
        Assert.Equal(new[] { "2005", "2006", "2008", "2009" }, second.Upgrades.Single(u => u.Id == "20").Hulls);
    }
}
