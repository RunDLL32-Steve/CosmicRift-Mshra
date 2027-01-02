using RogueTrader.GameData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// RT-F164/RT-F165 acceptance over the shipped derived data: the Heavy Mass Driver station weapon (ITM/Rogue_mp.itm row 94,
/// id 1035) and the DeathRay Null Kill Station cannon (row 95, id 1037). No production code is exercised beyond the shipped
/// loaders and <see cref="StationProfileSession.UpgradeRefusal"/>. Fixture wallets are NEW and deliberately 0: the refusal
/// decision does not depend on the wallet.
/// </summary>
public sealed class HeavyMassDriverDeathRayAcceptanceTests
{
    private const string HeavyMassDriver = "1035";
    private const string DeathRay = "1037";
    private const string RakKir = "2005";
    private const string Excelsior = "2011";
    private const string Ravager = "2012";

    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static StationDefinition LoadStation() => StationDefinition.FromJson(Data("stations", "trading_outpost.json"));

    private static DefenseSatelliteCatalog ShippedSatellites() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    private static async Task<StationProfileSession> FreshProfileAsync(string? hull)
    {
        var repo = new InMemoryProfileRepository();
        Assert.Equal(ProfileSaveStatus.Saved,
            (await repo.CreateAsync(PlayerProfile.CreateNew($"pilot-{hull ?? "no-hull"}", 0, hull))).Status);
        var session = new StationProfileSession(repo, LoadStation(), hull, TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync($"pilot-{hull ?? "no-hull"}")).Succeeded);
        Assert.Equal(hull, session.Profile!.ShipHullId);
        Assert.Empty(session.Profile.Upgrades);
        Assert.Empty(session.Profile.Inventory);
        return session;
    }

    [Fact]
    public void ShippedStation_HeavyMassDriver_MatchesRow94()
    {
        var station = LoadStation();

        var weapon = Assert.Single(station.Weapons, w => w.Id == HeavyMassDriver);
        Assert.Equal(("1035", "Heavy Mass Driver", 8500L, (long?)6000), (weapon.Id, weapon.Name, weapon.Price, weapon.Sell));
        Assert.Equal(WeaponFitting.GunSlot, weapon.HeldCategory);
        Assert.Equal(5, weapon.HeldCategory);
        Assert.Equal("2015", weapon.AmmoItemId);
        Assert.Null(weapon.AmmoPerShot); // shipped JSON omits ammoPerShot; null means one round per shot
        Assert.Equal(1, weapon.AmmoPerShot ?? 1);
        Assert.Equal(new[] { Excelsior, Ravager }, weapon.Hulls);
        Assert.DoesNotContain(RakKir, weapon.Hulls);
    }

    [Theory]
    [InlineData(RakKir, RejectionReason.WeaponNotForHull)]
    [InlineData(Excelsior, RejectionReason.None)]
    [InlineData(Ravager, RejectionReason.None)]
    [InlineData("9999", RejectionReason.WeaponNotForHull)] // unknown hull is not one of the weapon's hulls
    public async Task UpgradeRefusal_HeavyMassDriver_ByHull_LeavesProfileUnchanged(string hull, RejectionReason expected)
    {
        var session = await FreshProfileAsync(hull);
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(expected, session.UpgradeRefusal(HeavyMassDriver));
        // Repeated: the same call again gives the same answer and changes nothing.
        Assert.Equal(expected, session.UpgradeRefusal(HeavyMassDriver));
        Assert.Equal(wallet, session.Profile.Wallet);
        Assert.Equal(upgrades, session.Profile.Upgrades.ToArray());
    }

    [Fact]
    public async Task UpgradeRefusal_HeavyMassDriver_WithoutAHull_IsRefusedForHull()
    {
        var session = await FreshProfileAsync(null);

        Assert.Equal(RejectionReason.WeaponNotForHull, session.UpgradeRefusal(HeavyMassDriver));
        Assert.Equal(0L, session.Profile!.Wallet);
        Assert.Empty(session.Profile.Upgrades);
    }

    [Fact]
    public async Task UpgradeRefusal_UnknownId_IsNone_AndLeavesProfileUnchanged()
    {
        var session = await FreshProfileAsync(Excelsior);
        var wallet = session.Profile!.Wallet;
        var upgrades = session.Profile.Upgrades.ToArray();

        Assert.Equal(RejectionReason.None, session.UpgradeRefusal("999999"));
        Assert.Equal(wallet, session.Profile.Wallet);
        Assert.Equal(upgrades, session.Profile.Upgrades.ToArray());
    }

    [Fact]
    public void ShippedNullKillStation_DeathRayCannon_MatchesRow95()
    {
        var catalog = ShippedSatellites();

        var kind = Assert.Single(catalog.OtherKinds, k => k.VehicleId == "405"); // selected by VEH id, not by position
        Assert.Equal("Null Kill Station", kind.Name);
        Assert.Equal(90, kind.FireIntervalTicks); // fireDelay f[54]=150 x 10 ms = 1.5 s = 90 ticks

        var cannon = Assert.IsType<WeaponDefinition>(kind.Cannon);
        Assert.Equal((DeathRay, "DeathRay"), (cannon.Id, cannon.Name));
        Assert.Equal(400f, cannon.MuzzleVelocity); // f[101]=4000 thousandths of a pixel per 10 ms
        Assert.Equal(12f, cannon.ProjectileRadius); // f[108]=16 scaled by the Plasma Cannon factor 3/4
        Assert.Equal(20f, cannon.Damage); // f[160]=20000
        Assert.Equal((float?)750f, cannon.ShieldDrain); // f[172]=750000
        Assert.Equal(DamageType.Energy, cannon.DamageType);
        Assert.Equal(20f, cannon.LifetimeSeconds); // f[110]=2000 x 10 ms
        Assert.Equal(0f, cannon.EnergyCost); // f[36]=0
        Assert.Equal(1.5f, cannon.CooldownSeconds); // f[54]=150 x 10 ms
        Assert.False(cannon.InheritsShipVelocity);

        // The other Null structure keeps its own cannon, so the 405 selection above is not a positional coincidence.
        var orb = Assert.Single(catalog.OtherKinds, k => k.VehicleId == "401");
        Assert.Equal("1014", orb.Cannon!.Id);
    }

    [Fact]
    public void DeathRay_IsNotASoldStationItem()
    {
        var station = LoadStation();

        Assert.DoesNotContain(station.Weapons, w => w.Id == DeathRay);
        Assert.DoesNotContain(station.Ammunition, a => a.Id == DeathRay);
        Assert.DoesNotContain(station.Upgrades, u => u.Id == DeathRay);
        // The Heavy Mass Driver, by contrast, is listed exactly once.
        Assert.Single(station.Weapons, w => w.Id == HeavyMassDriver);
    }
}
