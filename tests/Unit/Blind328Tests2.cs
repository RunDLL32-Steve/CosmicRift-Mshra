using System.Collections.Immutable;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328Byd2f98dbc2
{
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

    private static StationUpgrade MoltorCore() => new("20", "Advanced Moltor Core", 20000)
    {
        HeldCategory = 12,
        Hulls = ["2005", "2006", "2008", "2009"],
        Effect = new UpgradeEffect { ExtraEnergy = 100 },
    };

    private static StationUpgrade HyperCapacitor() => new("22", "Hyper Capacitor", 20000)
    {
        HeldCategory = 12,
        Hulls = ["2003", "2008", "2012"],
        Effect = new UpgradeEffect { ExtraEnergy = 400 },
    };

    [Fact]
    public async Task Refusal_HyperCapacitor_ForEligibleRavager_IsNone()
    {
        var session = await OpenSeededAsync(Synthetic(HyperCapacitor()), "2012");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("22"));
        AssertUnchanged(session, hull: "2012");
    }

    [Fact]
    public async Task Refusal_HyperCapacitor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var session = await OpenSeededAsync(Synthetic(HyperCapacitor()), "2002");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, hull: "2002");
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeNoEffectCheck()
    {
        var station = Synthetic(new StationUpgrade("99", "No Effect", 100)
        {
            HeldCategory = 13,
            Hulls = ["2005"],
            Effect = UpgradeEffect.None,
        });
        var session = await OpenSeededAsync(station, "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("99"));
        AssertUnchanged(session, hull: "2000");
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeSlotCheck()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore(), HyperCapacitor()), "2000", owned: ["20"]);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, owned: ["20"], hull: "2000");
    }

    [Fact]
    public async Task Refusal_EligibleHyperCapacitor_IsSlotHeld_WhenMoltorCoreOwned()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore(), HyperCapacitor()), "2008", owned: ["20"]);
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal("22"));
        AssertUnchanged(session, owned: ["20"], hull: "2008");
    }

    [Fact]
    public async Task Refusal_BioRepellor_IsNone_WhenOtherCategoryOwned()
    {
        var bio = new StationUpgrade("21", "Bio Repellor Pods", 15000)
        {
            HeldCategory = 13,
            Hulls = ["2004", "2010"],
            Effect = new UpgradeEffect { RotationSpeed = 0.15f },
        };
        var session = await OpenSeededAsync(Synthetic(HyperCapacitor(), bio), "2010", owned: ["22"]);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, owned: ["22"], hull: "2010");
    }

    [Fact]
    public async Task Refusal_EmptyHulls_IsUnrestrictedForAnyHull()
    {
        var station = Synthetic(new StationUpgrade("30", "Unrestricted", 100)
        {
            HeldCategory = 13,
            Hulls = [],
            Effect = new UpgradeEffect { ExtraEnergy = 1 },
        });
        var session = await OpenSeededAsync(station, "2000");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("30"));
        AssertUnchanged(session, hull: "2000");
    }

    [Fact]
    public async Task Refusal_AlreadyOwned_IsNone_EvenForIneligibleHull()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore()), "2000", owned: ["20"]);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, owned: ["20"], hull: "2000");
    }

    [Fact]
    public async Task Refusal_UnknownUpgradeId_IsNone()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore()), "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("9999"));
        AssertUnchanged(session, hull: "2005");
    }

    [Fact]
    public void Refusal_BeforeProfileOpens_IsNone()
    {
        var session = new StationProfileSession(new InMemoryProfileRepository(), Synthetic(MoltorCore()), "2005",
            TestCargo.Capacity);
        Assert.Null(session.Profile);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        Assert.Null(session.Profile);
    }

    [Fact]
    public async Task Refusal_NullShipHull_IsWeaponNotForHull()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore()), null);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, hull: null);
    }

    [Fact]
    public async Task Refusal_SeparatorHullId_IsWeaponNotForHull()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore()), "2005|2006");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, hull: "2005|2006");
    }

    [Fact]
    public async Task Refusal_DuplicateUpgradeId_FirstEntryWins()
    {
        var first = new StationUpgrade("20", "First", 20000)
        {
            HeldCategory = 12,
            Hulls = ["2005"],
            Effect = new UpgradeEffect { ExtraEnergy = 100 },
        };
        // Both entries positively priced: CreatePriceTable keeps the first priced entry per id,
        // so the session constructs and the FirstOrDefault lookup uses the first entry; the
        // second entry's empty Hulls would be unrestricted.
        var second = new StationUpgrade("20", "Second", 9999)
        {
            HeldCategory = 12,
            Hulls = [],
            Effect = new UpgradeEffect { ExtraEnergy = 1 },
        };
        var session = await OpenSeededAsync(Synthetic(first, second), "2006");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, hull: "2006");
    }

    [Fact]
    public async Task Refusal_DuplicateUpgradeId_FirstEntryWins_ForEligibleHull()
    {
        var first = new StationUpgrade("20", "First", 20000)
        {
            HeldCategory = 12,
            Hulls = ["2005"],
            Effect = new UpgradeEffect { ExtraEnergy = 100 },
        };
        var second = new StationUpgrade("20", "Second", 9999)
        {
            HeldCategory = 12,
            Hulls = ["2006"],
            Effect = new UpgradeEffect { ExtraEnergy = 1 },
        };
        var session = await OpenSeededAsync(Synthetic(first, second), "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, hull: "2005");
    }

    [Fact]
    public async Task BuyUpgrade_IneligibleHull_IsRefusedWithoutCharge()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore()), "2000");
        var result = await session.BuyUpgradeAsync("20", 0, 0);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.WeaponNotForHull, result.Reason);
        AssertUnchanged(session, hull: "2000");
    }

    [Fact]
    public async Task Refusal_SurvivesReload_ForIneligibleHull()
    {
        var session = await OpenSeededAsync(Synthetic(MoltorCore()), "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, hull: "2000");
    }
}
