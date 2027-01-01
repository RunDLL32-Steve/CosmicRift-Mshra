using System.Collections.Immutable;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328By7aaf86ed2
{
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

    [Fact]
    public async Task Refusal_HyperCapacitor_ForEligibleRavager_IsNone()
    {
        var session = await OpenAsync(StationWith(HyperCapacitor()), "2012");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_HyperCapacitor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var session = await OpenAsync(StationWith(HyperCapacitor()), "2002");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeNoEffectCheck()
    {
        var upgrade = new StationUpgrade("99", "No Effect", 100)
        {
            HeldCategory = 13,
            Hulls = ["2005"],
            Effect = UpgradeEffect.None,
        };
        var session = await OpenAsync(StationWith(upgrade), "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("99"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeSlotCheck()
    {
        var session = await OpenAsync(StationWith(MoltorCore(), HyperCapacitor()), "2000", owned: ["20"]);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000, "20");
    }

    [Fact]
    public async Task Refusal_EligibleHyperCapacitor_IsSlotHeld_WhenMoltorCoreOwned()
    {
        var session = await OpenAsync(StationWith(MoltorCore(), HyperCapacitor()), "2008", owned: ["20"]);
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20000, "20");
    }

    [Fact]
    public async Task Refusal_BioRepellor_IsNone_WhenOtherCategoryOwned()
    {
        var session = await OpenAsync(StationWith(HyperCapacitor(), BioRepellor()), "2010", owned: ["22"]);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20000, "22");
    }

    [Fact]
    public async Task Refusal_EmptyHulls_IsUnrestrictedForAnyHull()
    {
        var upgrade = new StationUpgrade("30", "Unrestricted", 100)
        {
            HeldCategory = 13,
            Hulls = [],
            Effect = new UpgradeEffect { ExtraEnergy = 1 },
        };
        var session = await OpenAsync(StationWith(upgrade), "2000");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("30"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_AlreadyOwned_IsNone_EvenForIneligibleHull()
    {
        var session = await OpenAsync(StationWith(MoltorCore()), "2000", owned: ["20"]);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000, "20");
    }

    [Fact]
    public async Task Refusal_UnknownUpgradeId_IsNone()
    {
        var session = await OpenAsync(StationWith(MoltorCore()), "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("9999"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public void Refusal_BeforeProfileOpens_IsNone()
    {
        var session = new StationProfileSession(new InMemoryProfileRepository(), StationWith(MoltorCore()), "2005", TestCargo.Capacity);
        Assert.Null(session.Profile);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        Assert.Null(session.Profile);
    }

    [Fact]
    public async Task Refusal_NullShipHull_IsWeaponNotForHull()
    {
        var session = await OpenAsync(StationWith(MoltorCore()), null);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        var profile = session.Profile;
        Assert.NotNull(profile);
        Assert.Null(profile!.ShipHullId);
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_SeparatorHullId_IsWeaponNotForHull()
    {
        var session = await OpenAsync(StationWith(MoltorCore()), "2005|2006");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000);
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
        var second = new StationUpgrade("20", "Second", 9999)
        {
            HeldCategory = 12,
            Hulls = [],
            Effect = new UpgradeEffect { ExtraEnergy = 1 },
        };
        var session = await OpenAsync(StationWith(first, second), "2006");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task BuyUpgrade_IneligibleHull_IsRefusedWithoutCharge()
    {
        var session = await OpenAsync(StationWith(MoltorCore()), "2000");
        var result = await session.BuyUpgradeAsync("20", 0, 0);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.WeaponNotForHull, result.Reason);
        AssertUnchanged(session, 20000);
    }

    [Fact]
    public async Task Refusal_SurvivesReload_ForIneligibleHull()
    {
        var session = await OpenAsync(StationWith(MoltorCore()), "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        var profile = session.Profile;
        Assert.NotNull(profile);
        Assert.Equal("2000", profile!.ShipHullId);
        AssertUnchanged(session, 20000);
    }
}
