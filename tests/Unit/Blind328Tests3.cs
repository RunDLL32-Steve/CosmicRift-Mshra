using System.Collections.Immutable;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328By530347422
{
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

    private static StationUpgrade HyperCapacitor() => new("22", "Hyper Capacitor", 20_000)
    {
        HeldCategory = 12,
        Sell = 15_000,
        Hulls = ["2003", "2008", "2012"],
        Effect = new UpgradeEffect { ExtraEnergy = 400 },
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

    [Fact]
    public async Task Refusal_HyperCapacitor_ForEligibleRavager_IsNone()
    {
        var session = await OpenAsync(Synthetic(HyperCapacitor()), "2012");

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("22"));
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task Refusal_HyperCapacitor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var session = await OpenAsync(Synthetic(HyperCapacitor()), "2002");

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeNoEffectCheck()
    {
        var noEffect = new StationUpgrade("99", "No Effect", 100)
        {
            HeldCategory = 13,
            Hulls = ["2005"],
            Effect = UpgradeEffect.None,
        };
        var session = await OpenAsync(Synthetic(noEffect), "2000");

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("99"));
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeSlotCheck()
    {
        var session = await OpenAsync(Synthetic(MoltorCore(), HyperCapacitor()), "2000", "20");

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertProfileUnchanged(session, "20");
    }

    [Fact]
    public async Task Refusal_EligibleHyperCapacitor_IsSlotHeld_WhenMoltorCoreOwned()
    {
        var session = await OpenAsync(Synthetic(MoltorCore(), HyperCapacitor()), "2008", "20");

        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal("22"));
        AssertProfileUnchanged(session, "20");
    }

    [Fact]
    public async Task Refusal_BioRepellor_IsNone_WhenOtherCategoryOwned()
    {
        var session = await OpenAsync(Synthetic(HyperCapacitor(), BioRepellor()), "2010", "22");

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertProfileUnchanged(session, "22");
    }

    [Fact]
    public async Task Refusal_EmptyHulls_IsUnrestrictedForAnyHull()
    {
        var unrestricted = new StationUpgrade("30", "Unrestricted", 100)
        {
            HeldCategory = 13,
            Hulls = [],
            Effect = new UpgradeEffect { ExtraEnergy = 1 },
        };
        var session = await OpenAsync(Synthetic(unrestricted), "2000");

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("30"));
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task Refusal_AlreadyOwned_IsNone_EvenForIneligibleHull()
    {
        var session = await OpenAsync(Synthetic(MoltorCore()), "2000", "20");

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertProfileUnchanged(session, "20");
    }

    [Fact]
    public async Task Refusal_UnknownUpgradeId_IsNone()
    {
        var session = await OpenAsync(Synthetic(MoltorCore()), "2005");

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("9999"));
        AssertProfileUnchanged(session);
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
        var session = await OpenAsync(Synthetic(MoltorCore()), null);

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertProfileUnchanged(session);
        Assert.Null(session.Profile!.ShipHullId);
    }

    [Fact]
    public async Task Refusal_SeparatorHullId_IsWeaponNotForHull()
    {
        var session = await OpenAsync(Synthetic(MoltorCore()), "2005|2006");

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task Refusal_DuplicateUpgradeId_FirstEntryWins()
    {
        var first = new StationUpgrade("20", "First", 20_000)
        {
            HeldCategory = 12,
            Hulls = ["2005"],
            Effect = new UpgradeEffect { ExtraEnergy = 100 },
        };
        var second = new StationUpgrade("20", "Second", 9_999)
        {
            HeldCategory = 12,
            Hulls = [],
            Effect = new UpgradeEffect { ExtraEnergy = 1 },
        };
        var session = await OpenAsync(Synthetic(first, second), "2006");

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task BuyUpgrade_IneligibleHull_IsRefusedWithoutCharge()
    {
        var session = await OpenAsync(Synthetic(MoltorCore()), "2000");

        var result = await session.BuyUpgradeAsync("20", 0, 0);

        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.WeaponNotForHull, result.Reason);
        AssertProfileUnchanged(session);
    }

    [Fact]
    public async Task Refusal_SurvivesReload_ForIneligibleHull()
    {
        var session = await OpenAsync(Synthetic(MoltorCore()), "2000");

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertProfileUnchanged(session);
        Assert.Equal("2000", session.Profile!.ShipHullId);
    }
}
