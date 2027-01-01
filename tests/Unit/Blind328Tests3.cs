using System.Collections.Immutable;
using RogueTrader.Persistence;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

public sealed class Blind328Byc9f5f1e32
{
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

    private static StationDefinition HyperStation() => Synthetic(
        Up("22", 20_000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 }));

    [Fact]
    public async Task Refusal_HyperCapacitor_ForEligibleRavager_IsNone()
    {
        var session = await OpenAsync(HyperStation(), "2012");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20_000, "2012");
    }

    [Fact]
    public async Task Refusal_HyperCapacitor_ForIneligibleAsp_IsWeaponNotForHull()
    {
        var session = await OpenAsync(HyperStation(), "2002");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20_000, "2002");
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeNoEffectCheck()
    {
        var station = Synthetic(Up("99", 100, 13, ["2005"], UpgradeEffect.None));
        var session = await OpenAsync(station, "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("99"));
        AssertUnchanged(session, 20_000, "2000");
    }

    [Fact]
    public async Task Refusal_HullCheck_RunsBeforeSlotCheck()
    {
        var station = Synthetic(
            Up("20", 20_000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }),
            Up("22", 20_000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 }));
        var session = await OpenAsync(station, "2000", owned: ["20"]);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20_000, "2000", "20");
    }

    [Fact]
    public async Task Refusal_EligibleHyperCapacitor_IsSlotHeld_WhenMoltorCoreOwned()
    {
        var station = Synthetic(
            Up("20", 20_000, 12, ["2005", "2006", "2008", "2009"], new UpgradeEffect { ExtraEnergy = 100 }),
            Up("22", 20_000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 }));
        var session = await OpenAsync(station, "2008", owned: ["20"]);
        Assert.Equal(RejectionReason.UpgradeSlotHeld, session.UpgradeRefusal("22"));
        AssertUnchanged(session, 20_000, "2008", "20");
    }

    [Fact]
    public async Task Refusal_BioRepellor_IsNone_WhenOtherCategoryOwned()
    {
        var station = Synthetic(
            Up("22", 20_000, 12, ["2003", "2008", "2012"], new UpgradeEffect { ExtraEnergy = 400 }),
            Up("21", 15_000, 13, ["2004", "2010"], new UpgradeEffect { RotationSpeed = 0.15f }));
        var session = await OpenAsync(station, "2010", owned: ["22"]);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("21"));
        AssertUnchanged(session, 20_000, "2010", "22");
    }

    [Fact]
    public async Task Refusal_EmptyHulls_IsUnrestrictedForAnyHull()
    {
        var station = Synthetic(Up("30", 100, 13, [], new UpgradeEffect { ExtraEnergy = 1 }));
        var session = await OpenAsync(station, "2000");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("30"));
        AssertUnchanged(session, 20_000, "2000");
    }

    [Fact]
    public async Task Refusal_AlreadyOwned_IsNone_EvenForIneligibleHull()
    {
        var session = await OpenAsync(MoltorStation(), "2000", owned: ["20"]);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20_000, "2000", "20");
    }

    [Fact]
    public async Task Refusal_UnknownUpgradeId_IsNone()
    {
        var session = await OpenAsync(MoltorStation(), "2005");
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("9999"));
        AssertUnchanged(session, 20_000, "2005");
    }

    [Fact]
    public void Refusal_BeforeProfileOpens_IsNone()
    {
        var session = new StationProfileSession(new InMemoryProfileRepository(), MoltorStation(), "2005", TestCargo.Capacity);
        Assert.Null(session.Profile);
        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("20"));
        Assert.Null(session.Profile);
    }

    [Fact]
    public async Task Refusal_NullShipHull_IsWeaponNotForHull()
    {
        var session = await OpenAsync(MoltorStation(), null);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20_000, null);
    }

    [Fact]
    public async Task Refusal_SeparatorHullId_IsWeaponNotForHull()
    {
        var session = await OpenAsync(MoltorStation(), "2005|2006");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20_000, "2005|2006");
    }

    [Fact]
    public async Task Refusal_DuplicateUpgradeId_FirstEntryWins()
    {
        var station = Synthetic(
            Up("20", 20_000, 12, ["2005"], new UpgradeEffect { ExtraEnergy = 100 }),
            Up("20", 9_999, 12, [], new UpgradeEffect { ExtraEnergy = 1 }));
        var session = await OpenAsync(station, "2006");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20_000, "2006");
    }

    [Fact]
    public async Task BuyUpgrade_IneligibleHull_IsRefusedWithoutCharge()
    {
        var session = await OpenAsync(MoltorStation(), "2000");
        var result = await session.BuyUpgradeAsync("20", 0, 0);
        Assert.Equal(TransactionStatus.Rejected, result.Status);
        Assert.Equal(RejectionReason.WeaponNotForHull, result.Reason);
        AssertUnchanged(session, 20_000, "2000");
    }

    [Fact]
    public async Task Refusal_SurvivesReload_ForIneligibleHull()
    {
        var session = await OpenAsync(MoltorStation(), "2000");
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal("20"));
        AssertUnchanged(session, 20_000, "2000");
    }
}
