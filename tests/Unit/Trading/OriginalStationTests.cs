using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// Oracle for data/stations/trading_outpost.json: the committed file must equal what <see cref="OriginalStationBuilder"/>
/// derives from the pinned originals (eb1514ea). Set RT_WRITE_DERIVED_STATION=1 to rewrite it. Skipped without the assets.
/// </summary>
public sealed class OriginalStationTests
{
    private static string CommittedPath => Path.Combine(OriginalAssetsRepoRoot(), "data", "stations", "trading_outpost.json");

    private static string OriginalAssetsRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "ROGUE_TRADER_2_PLAN.md"))) return dir.FullName;
        throw new InvalidOperationException("Repository root not found.");
    }

    [RequiresOriginalAssetsFact]
    public void CommittedStationMatchesPinnedOriginals()
    {
        var derived = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams).ToJson();
        if (Environment.GetEnvironmentVariable("RT_WRITE_DERIVED_STATION") == "1") File.WriteAllText(CommittedPath, derived);
        Assert.Equal(derived, File.ReadAllText(CommittedPath).ReplaceLineEndings("\n"));
    }

    [RequiresOriginalAssetsFact]
    public void OriginalValuesAreCarriedUnchanged()
    {
        var station = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);

        Assert.Equal(items.Resources.Select(i => (i.Id.ToString(), i.Name, (long)i.Mass.Value)), station.Goods.Select(g => (g.Id, g.Name, g.UnitWeight)));
        Assert.All(station.Goods, g => Assert.Null(g.Buy)); // no original resource has a positive buy price
        Assert.Equal(new[] { ("2004", 55L), ("2006", 80L), ("2008", 300L), ("2020", 20L) }, station.Trades.Select(t => (t.InputItemId, t.CreditsPerUnit)));
        // RT-F047: the three VEH id 407 products (Cost, Time 150) plus Steve's NEW Full Repair.
        Assert.Equal(new[] { ("39", 5f, 10L, 150), ("40", 10f, 20L, 150), ("41", 0f, 100L, 150), ("43", 50f, 500L, 0) },
            station.Repairs.Select(r => (r.Id, r.HullPoints, r.Price, r.Time)));
        Assert.Equal(new[] { "37", "38", "23", "5", "4", "24", "6", "13", "16" }, station.Repair("41")!.RemovesUpgrades);
        Assert.All(station.Repair("41")!.RemovesUpgrades!, id => Assert.Equal(OriginalArmor.ArmorCategory, station.Upgrades.Single(u => u.Id == id).Family));
        Assert.Equal(35, station.Upgrades.Count); // 26 RT-F048 family rows + 9 Hull Armor rows
        var boosters = station.Upgrades.Single(u => u.Name == "TurboBoosters");
        Assert.Equal((5000L, 14), (boosters.Price, boosters.HeldCategory));
        Assert.Equal(new[] { 50, 50, 0 }, boosters.RawModifiers);
        Assert.Equal(new[] { -75, -75, -20 }, station.Upgrades.Single(u => u.Name == "Duraplas Armor").RawModifiers);
        Assert.All(station.Upgrades.Where(u => u.Family == "HyperDrive Systems" && u.Effect.WarpAbility is null), u => Assert.Equal(UpgradeEffect.None, u.Effect));
        Assert.Equal(new[] { "2011", "25", "29", "30", "31", "33" }, station.Upgrades.Where(u => u.Effect.WarpAbility is not null).Select(u => u.Id).OrderBy(i => i, StringComparer.Ordinal));
        Assert.NotEmpty(station.NewValues);
    }
}

/// <summary>Upgrade effects and the shipped derived station, independent of the raw assets.</summary>
public sealed class UpgradeEffectsTests
{
    private static StationDefinition Station() => StationDefinition.FromJson(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    [Fact]
    public void NoUpgrades_LeavesShipUnchanged()
    {
        var ship = new ShipDefinition();
        Assert.Same(ship, UpgradeEffects.Apply(ship, Station(), []));
    }

    [Fact]
    public void Boosters_RaiseTopSpeed_ReactionThrustersRaiseThrust_ArmorProtectsButSlows()
    {
        var station = Station();
        var ship = new ShipDefinition();
        // TurboBoosters: f[42] Vehicle Top Speed 50, f[43] Vehicle Hyper Top Speed 50, f[44] Vehicle Thrust 0 (per mille, NEW unit).
        var boosted = UpgradeEffects.Apply(ship, station, [station.Upgrades.Single(u => u.Name == "TurboBoosters").Id]);
        Assert.Equal(ship.Physics.ForwardThrust, boosted.Physics.ForwardThrust, 3);
        Assert.Equal(ship.Physics.MaximumSpeed * 1.05f, boosted.Physics.MaximumSpeed, 3);
        // Turbo Reaction Thrusters: f[44] Vehicle Thrust 50 ("enhances your basic thrust rate").
        var thrust = UpgradeEffects.Apply(ship, station, [station.Upgrades.Single(u => u.Name == "Turbo Reaction Thrusters").Id]);
        Assert.Equal(ship.Physics.ForwardThrust * 1.05f, thrust.Physics.ForwardThrust, 3);
        Assert.Equal(ship.Physics.ReverseThrust * 1.05f, thrust.Physics.ReverseThrust, 3); // reverse follows forward
        Assert.Equal(ship.Physics.MaximumSpeed, thrust.Physics.MaximumSpeed, 3);

        var armored = UpgradeEffects.Apply(ship, station, [station.Upgrades.Single(u => u.Name == "Duraplas Armor").Id]);
        Assert.Equal(ship.Defense.MaximumHull, armored.Defense.MaximumHull, 3); // no invented hull bonus any more (RT-F041)
        Assert.True(armored.Physics.MaximumSpeed < ship.Physics.MaximumSpeed);
        Assert.Equal(0.045f, armored.Defense.Armor!.Kinetic.Reduction, 4);
        Assert.Equal(0.025f, armored.Defense.Armor.Explosive.Reduction, 4);
        Assert.Equal(0.015f, armored.Defense.Armor.Energy.Reduction, 4);
    }

    [Fact]
    public void EngineUpgradesLeaveSideThrustUnchanged()
    {
        // Policy recorded for the review of #124 (R1-3, NEW): side thrust is its own VEH field and no source ties an upgrade to it.
        var station = Station();
        var ship = new ShipDefinition { Physics = new ShipPhysics { ForwardThrust = 16870, ReverseThrust = 16870, StrafeThrust = 8250 } };
        ship = ship with { Terrains = [new ShipTerrainFlight { Terrain = 9, Physics = ship.Physics with { StrafeThrust = 5620 } }] };
        var engines = station.Upgrades.Where(u => u.Effect.ForwardThrust > 0).ToList();
        Assert.NotEmpty(engines);
        foreach (var engine in engines)
        {
            var upgraded = UpgradeEffects.Apply(ship, station, [engine.Id]);
            Assert.True(upgraded.Physics.ForwardThrust > ship.Physics.ForwardThrust, engine.Name);
            Assert.Equal(8250, upgraded.Physics.StrafeThrust);
            Assert.Equal(5620, upgraded.TerrainFlight(9)!.Physics.StrafeThrust);
        }
    }

    [Fact]
    public void SpeedAndEngineUpgrades_ScaleTheShiftBoostToo()
    {
        // Review R1-2 on #120: an upgraded ship must never boost slower or weaker than it flies.
        var station = Station();
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { ForwardThrust = 16870, ReverseThrust = 16870, MaximumSpeed = 325 },
            Hyper = new ShipHyper { ForwardThrust = 18750, ReverseThrust = 18750, MaximumSpeed = 350, EnergyPerSecond = 110 },
        };
        foreach (var upgrade in station.Upgrades.Where(u => u.Effect.ForwardThrust > 0 || u.Effect.MaximumSpeed > 0))
        {
            var upgraded = UpgradeEffects.Apply(ship, station, [upgrade.Id]);
            Assert.True(upgraded.Hyper!.MaximumSpeed >= upgraded.Physics.MaximumSpeed, upgrade.Name);
            Assert.True(upgraded.Hyper.ForwardThrust >= upgraded.Physics.ForwardThrust, upgrade.Name);
            Assert.True(upgraded.Hyper.ReverseThrust >= upgraded.Physics.ReverseThrust, upgrade.Name);
            Assert.Equal(110, upgraded.Hyper.EnergyPerSecond);
        }
        var turbo = UpgradeEffects.Apply(ship, station, [station.Upgrades.Single(u => u.Name == "TurboBoosters").Id]);
        Assert.Equal(350 * 1.05f, turbo.Hyper!.MaximumSpeed, 3);
        Assert.Equal(18750, turbo.Hyper.ForwardThrust, 1);
        // Hyper AfterBurners: f[43] 180 raises only the boost's top speed ("boost HyperThrust a large amount").
        var afterburner = UpgradeEffects.Apply(ship, station, [station.Upgrades.Single(u => u.Name == "Hyper AfterBurners").Id]);
        Assert.Equal(325f, afterburner.Physics.MaximumSpeed, 3);
        Assert.Equal(350 * 1.18f, afterburner.Hyper!.MaximumSpeed, 2);
        Assert.Null(UpgradeEffects.Apply(new ShipDefinition(), station, [station.Upgrades.Single(u => u.Name == "TurboBoosters").Id]).Hyper);
    }

    [Fact]
    public void Upgrades_ScaleDockAndTradeZoneFlightLikeOpenSpace()
    {
        // F12: an upgrade helps inside docks too, and a dock never flies faster than open space (armour slows both alike).
        var station = Station();
        var dockHyper = new ShipHyper { ForwardThrust = 100, ReverseThrust = 100, MaximumSpeed = 200, EnergyPerSecond = 5 };
        var ship = new ShipDefinition
        {
            Physics = new ShipPhysics { ForwardThrust = 16870, ReverseThrust = 16870, MaximumSpeed = 325, RotationSpeed = 3.6f },
            Terrains =
            [
                new ShipTerrainFlight { Terrain = 9, FrictionPerTenMilliseconds = 0.0140625f, Physics = new ShipPhysics { ForwardThrust = 16870, ReverseThrust = 16870, MaximumSpeed = 300, RotationSpeed = 2.6f } },
                new ShipTerrainFlight { Terrain = 15, Hyper = dockHyper, Physics = new ShipPhysics { MaximumSpeed = 300 } },
            ],
        };
        foreach (var upgrade in station.Upgrades.Where(u => u.Effect.ForwardThrust != 0 || u.Effect.MaximumSpeed != 0 || u.Effect.RotationSpeed != 0))
        {
            var upgraded = UpgradeEffects.Apply(ship, station, [upgrade.Id]);
            var dock = upgraded.TerrainFlight(9)!;
            Assert.Equal(upgraded.Physics.ForwardThrust, dock.Physics.ForwardThrust, 1);
            Assert.Equal(upgraded.Physics.MaximumSpeed / 325 * 300, dock.Physics.MaximumSpeed, 2);
            Assert.Equal(upgraded.Physics.RotationSpeed / 3.6f * 2.6f, dock.Physics.RotationSpeed, 4);
            Assert.Equal(0.0140625f, dock.FrictionPerTenMilliseconds);
            Assert.True(dock.Physics.MaximumSpeed <= upgraded.Physics.MaximumSpeed, upgrade.Name);
            Assert.Equal(200 * MathF.Max(0.1f, 1 + upgrade.Effect.HyperMaximumSpeed), upgraded.TerrainFlight(15)!.Hyper!.MaximumSpeed, 2);
        }
    }

    [Fact]
    public void PowerMods_AddTheOriginalEnergyCapacityAndRecharge_AndBoostersCostRecharge()
    {
        var station = Station();
        var ship = new ShipDefinition { Reactor = new ShipReactor { MaximumEnergy = 1700, EnergyRegenerationPerSecond = 105 } };
        float Energy(string name) => UpgradeEffects.Apply(ship, station, [station.Upgrades.Single(u => u.Name == name).Id]).Reactor.MaximumEnergy;
        float Recharge(string name) => UpgradeEffects.Apply(ship, station, [station.Upgrades.Single(u => u.Name == name).Id]).Reactor.EnergyRegenerationPerSecond;
        // f[33] Extra Capacity adds energy; f[34] Recharge Rate adds tenths of energy per second.
        Assert.Equal((1850f, 1950f, 2100f), (Energy("Turbo Capacitor"), Energy("Super Capacitor"), Energy("Hyper Capacitor")));
        Assert.Equal((115f, 125f), (Recharge("Turbocharger"), Recharge("Supercharger")));
        Assert.Equal((1800f, 130f), (Energy("Advanced Moltor Core"), Recharge("Advanced Moltor Core")));
        Assert.Equal(105 - 3.5f, Recharge("HyperBoosters"), 3); // "at an overall energy cost": f[34] -35
        // Maneuver thrusters: f[45] Vehicle Rotate 50/100 per mille.
        var maneuver = UpgradeEffects.Apply(new ShipDefinition { Physics = new ShipPhysics { RotationSpeed = 3.6f } }, station,
            [station.Upgrades.Single(u => u.Name == "Super Maneuver Thrusters").Id]);
        Assert.Equal(3.6f * 1.1f, maneuver.Physics.RotationSpeed, 4);
    }

    [Fact]
    public void OnlyBestPricedUpgradePerHeldCategoryIsActive()
    {
        var station = Station();
        var turbo = station.Upgrades.Single(u => u.Name == "TurboBoosters");
        var hyper = station.Upgrades.Single(u => u.Name == "HyperBoosters");
        Assert.Equal(turbo.HeldCategory, hyper.HeldCategory);

        var active = UpgradeEffects.Active(station, [turbo.Id, hyper.Id]);

        Assert.Equal(new[] { hyper.Id }, active.Select(u => u.Id));
    }
}
