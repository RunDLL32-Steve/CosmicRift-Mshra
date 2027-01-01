using System.Collections.Immutable;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328By6c5f866c2
{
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

    [Fact]
    public async Task Refusal_HyperCapacitor_ForEligibleRavager_IsNone()
    {
        var station = Synthetic(Up("22", 20000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 }));
        var session = await OpenSeededAsync(station, Seed("2012"));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_HyperCapacitor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var station = Synthetic(Up("22", 20000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 }));
        var session = await OpenSeededAsync(station, Seed("2002"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeNoEffectCheck()
    {
        var station = Synthetic(Up("99", 100, 13, ["2005"]));
        var session = await OpenSeededAsync(station, Seed("2000"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("99"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeSlotCheck()
    {
        var station = Synthetic(
            Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }),
            Up("22", 20000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 }));
        var session = await OpenSeededAsync(station, Seed("2000", "20"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000, "20");
    }

    [Fact]
    public async Task Refusal_EligibleHyperCapacitor_IsSlotHeld_WhenMoltorCoreOwned()
    {
        var station = Synthetic(
            Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }),
            Up("22", 20000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 }));
        var session = await OpenSeededAsync(station, Seed("2008", "20"));
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000, "20");
    }

    [Fact]
    public async Task Refusal_BioRepellor_IsNone_WhenOtherCategoryOwned()
    {
        var station = Synthetic(
            Up("22", 20000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 }),
            Up("21", 15000, 13, ["2004", "2010"], new UpgradeEffect { RotationSpeed = 0.15f }));
        var session = await OpenSeededAsync(station, Seed("2010", "22"));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20000, "22");
    }

    [Fact]
    public async Task Refusal_EmptyHulls_IsUnrestrictedForAnyHull()
    {
        var station = Synthetic(Up("30", 100, 13, [], new UpgradeEffect { ExtraEnergy = 1 }));
        var session = await OpenSeededAsync(station, Seed("2000"));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("30"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_AlreadyOwned_IsNone_EvenForIneligibleHull()
    {
        var station = Synthetic(Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }));
        var session = await OpenSeededAsync(station, Seed("2000", "20"));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000, "20");
    }

    [Fact]
    public async Task Refusal_UnknownUpgradeId_IsNone()
    {
        var station = Synthetic(Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }));
        var session = await OpenSeededAsync(station, Seed("2005"));
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("9999"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public void Refusal_BeforeProfileOpens_IsNone()
    {
        var station = Synthetic(Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }));
        var session = new StationProfileSession(new InMemoryProfileRepository(), station, "2005", TestCargo.Capacity);
        Assert.Null(session.Profile);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        Assert.Null(session.Profile);
    }

    [Fact]
    public async Task Refusal_NullShipHull_IsWeaponNotForHull()
    {
        var station = Synthetic(Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }));
        var session = await OpenSeededAsync(station, Seed(null));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000);
        Assert.Null(session.Profile!.ShipHullId);
    }

    [Fact]
    public async Task Refusal_SeparatorHullId_IsWeaponNotForHull()
    {
        var station = Synthetic(Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }));
        var session = await OpenSeededAsync(station, Seed("2005|2006"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000);
        Assert.Equal("2005|2006", session.Profile!.ShipHullId);
    }

    [Fact]
    public async Task Refusal_DuplicateUpgradeId_FirstEntryWins()
    {
        var station = Synthetic(
            Up("20", 20000, 12, ["2005"], new UpgradeEffect { ExtraEnergy = 100 }),
            Up("20", 9999, 12, [], new UpgradeEffect { ExtraEnergy = 1 }));
        var session = await OpenSeededAsync(station, Seed("2006"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task BuyUpgrade_IneligibleHull_IsRefusedWithoutCharge()
    {
        var station = Synthetic(Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }));
        var session = await OpenSeededAsync(station, Seed("2000"));
        var result = await session.BuyUpgradeAsync("20", 0, 0);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.WeaponNotForHull, result.Reason);
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_SurvivesReload_ForIneligibleHull()
    {
        var station = Synthetic(Up("20", 20000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }));
        var session = await OpenSeededAsync(station, Seed("2000"));
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        Assert.Equal("2000", session.Profile!.ShipHullId);
        AssertUnchanged(session, 20000);
    }
}
