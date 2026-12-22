using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// The Solar Mold and its spores (RT-F062): LIO row 80 places one unarmed VEH 409, and row 81 places VEH 414 turrets around it through the
/// relative id the two share (20). Prizes, explosions and native verification stay open. The default test ship starts at (0, 0) at rest.
/// </summary>
public sealed class SolarMoldTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));
    private static DefenseSatelliteCatalog Shipped() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    private static readonly WeaponDefinition Beam = new()
    {
        Id = "1088", Name = "MoldSporeBeam", MuzzleVelocity = 500, ProjectileRadius = 6, LifetimeSeconds = 3, Damage = 6, ShieldDrain = 300,
        EnergyCost = 0, InheritsShipVelocity = false,
    };

    private static readonly DefenseSatelliteDefinition Mold = new("409", "Solar Mold", 500, 60, 0, 0, 0, 0, 0, 60, 1, 0, false, null, 20);
    private static readonly DefenseSatelliteDefinition Spore = new("414", "Mold Spore", 75, 36, 2500, 2500, 21, 3, 120, 30, 0.5f, 5, true, Beam);

    private static DefenseSatelliteSpawnDefinition MoldSpawn(float y = -1000, int attempt = 100_000, int initial = 1) =>
        new("18", "Solar Mold Spawn", 0, 0, y, 0, 0, attempt, attempt, InitialCount: initial, MaxInArea: 1, MaxInLevel: 1, VehicleId: "409", HostileToAll: true,
            Announcement: "Solar Mold infestation reported!");

    private static DefenseSatelliteSpawnDefinition SporeSpawn(int max = 20) =>
        new("19", "MoldSporeSpawn", 0, 0, 0, 500, 500, 200, 100, InitialCount: 0, MaxInArea: max, MaxInLevel: max, VehicleId: "414", HostileToAll: true, RelativeId: 20);

    private static DefenseSatelliteCatalog Catalog(params DefenseSatelliteSpawnDefinition[] spawns) => new(Spore with { VehicleId = "410" }, spawns, 7, [Mold, Spore]);

    private static WorldSimulation World(DefenseSatelliteCatalog catalog, float damage = 100)
    {
        var c = TestWorld.ExternalCatalog();
        return new WorldSimulation(new GameCatalog(c.Ship, c.Weapon with { Damage = damage }, new SectorDefinition { PlayerSpawn = c.Sector.PlayerSpawn }), satellites: catalog) { PlayerTeam = 0 };
    }

    private static void Run(WorldSimulation world, int ticks, ShipInput input = default)
    {
        for (var i = 0; i < ticks; i++) world.Tick(input);
    }

    private static int Count(WorldSimulation world, string vehicleId) => world.DefenseSatellites.Count(s => s.Kind.VehicleId == vehicleId);

    [RequiresOriginalAssetsFact]
    public void OriginalMoldRows_NameTheMoldTheSporesGrowAround()
    {
        var mold = OriginalSolarMoldSpawns.Load(OriginalAssets.Root!);

        Assert.Equal(new[] { (80, 18, "Solar Mold Spawn", 409), (81, 19, "MoldSporeSpawn", 414) }, mold.Spawns.Select(r => (r.Row, r.Id, r.Name, r.VehicleId)));
        Assert.Equal(new[] { "Solar Mold infestation reported!", "" }, mold.Spawns.Select(r => r.Announcement));
        Assert.Equal((20, 20, -3), (mold.Mold.RelativeId.Value, mold.Spawns[1].F(8), mold.Spawns[1].F(9)));
        Assert.Equal((1088, "MoldSporeBeam"), (mold.SporeWeapon.Id, mold.SporeWeapon.Name));
    }

    /// <summary>The Pirate Base row looks for relative id 6, which nothing in the pinned zone has, so the emulator never places it.</summary>
    [RequiresOriginalAssetsFact]
    public void NothingInThePinnedZone_HasThePirateBasesRelativeId()
    {
        var root = OriginalAssets.Root!;
        var hides = RawRecordReader.Parse(AssetIntegrity.ReadVerified(root, OriginalSafeZones.LioRogue), OriginalSafeZones.LioRogue.RelativePath)
            .Where(r => r.FieldCount > 0 && r.Value(0) == "5").ToArray();
        Assert.Equal((20, 6), hides.Where(r => r.Int(20).Value == -403).Select(r => (r.RowNumber, r.Int(8).Value)).Single());
        Assert.DoesNotContain(hides, r => r.Int(24).Value == 6);
        const int itemRelativeId = 19; // the emulator's ItmInfo.Item.relativeID
        Assert.DoesNotContain(OriginalItemCatalog.Load(root).Items, i => i.Record.Int(itemRelativeId).Value != 0);
        Assert.DoesNotContain(OriginalVehicleCatalog.Load(root).All.Where(v => v.Record.Value(0) == "5"), v => v.Record.Int(VehComputerFields.RelativeId).Value == 6);
    }

    [Fact]
    public void ShippedMold_StandsFromTheStart_AndGrowsASporeEveryFiftySecondsUpToTwenty()
    {
        var c = TestWorld.ExternalCatalog();
        var world = new WorldSimulation(new GameCatalog(c.Ship, c.Weapon, new SectorDefinition { PlayerSpawn = new SpawnDefinition { X = 1888, Y = 1728 } }),
            map: TestWorld.RogueMap, satellites: Shipped()) { PlayerTeam = 0 };
        Run(world, 1);
        var mold = Assert.Single(world.DefenseSatellites, s => s.Kind.VehicleId == "409");
        Assert.Equal((500f, true, "Solar Mold infestation reported!"), (mold.Hull, mold.HostileToAll, Assert.Single(world.DefenseSatelliteAnnouncements).Text));
        Assert.InRange(mold.Position.X, 16464 - 4000, 16464 + 4000);
        Assert.InRange(mold.Position.Y, 17088 - 4000, 17088 + 4000);
        Assert.Equal(0, Count(world, "414"));

        // The first attempt ran on tick 1 with InitialCount 0, so the first spore comes one AttemptDelay (100 s) later, then one each 50 s.
        world.ElapseWithoutTicking(6000);
        Assert.Equal(1, Count(world, "414"));
        world.ElapseWithoutTicking(3000);
        Assert.Equal(2, Count(world, "414"));
        world.ElapseWithoutTicking(100 * 3000);
        Assert.Equal(20, Count(world, "414"));
        Assert.All(world.DefenseSatellites.Where(s => s.Kind.VehicleId == "414"), s =>
        {
            Assert.InRange(MathF.Abs(s.Position.X - mold.Position.X), 0, 250);
            Assert.InRange(MathF.Abs(s.Position.Y - mold.Position.Y), 0, 250);
            Assert.False(TestWorld.RogueMap.IsBlocked(s.Position));
        });
        Assert.Equal((21, 3, 120, 75f, 6f, 300f), world.DefenseSatellites.Where(s => s.Kind.VehicleId == "414")
            .Select(s => (s.Kind.FireIntervalTicks, s.Kind.ClipSize, s.Kind.ReloadTicks, s.Hull, s.Kind.Cannon!.Damage, s.Kind.Cannon.ShieldDrain!.Value)).First());
    }

    [Fact]
    public void SporesNeedAStandingMold_AndOutliveIt()
    {
        var none = World(Catalog(SporeSpawn()));
        Run(none, 1000);
        Assert.Empty(none.DefenseSatellites);

        var world = World(Catalog(MoldSpawn(y: -200), SporeSpawn(max: 1)), damage: 500);
        world.PlayerTeam = null;
        Run(world, 1);
        world.ElapseWithoutTicking(200);
        Assert.Equal((1, 1), (Count(world, "409"), Count(world, "414")));
        Run(world, 600, new ShipInput(0, 0, true)); // straight ahead: whichever stands in the line of fire goes first
        Assert.Equal(0, Count(world, "409"));
        Run(world, 1000);
        Assert.InRange(Count(world, "414"), 0, 1);
        Assert.DoesNotContain(world.DefenseSatellites, s => s.Kind.VehicleId == "409");
    }

    [Fact]
    public void TheMoldNeverFires_ButItsSporesDo_AndTheMoldRepairsOneHullASecond()
    {
        var alone = World(Catalog(MoldSpawn(y: -300)));
        Run(alone, 1);
        var mold = Assert.Single(alone.DefenseSatellites);
        Run(alone, 1, new ShipInput(0, 0, true));
        for (var i = 0; i < 200 && mold.Hull == 500; i++) alone.Tick(default);
        Assert.InRange(mold.Hull, 400, 401);
        var hurt = mold.Hull;
        Run(alone, 600);
        Assert.Equal(hurt + 10, mold.Hull, 1);
        Assert.Equal(0, alone.SatelliteHits);

        var infested = World(Catalog(MoldSpawn(y: -1000), SporeSpawn()));
        Run(infested, 1200);
        Assert.True(infested.SatelliteHits > 0);
    }

    /// <summary>Time away runs all spawners together, so a spore cannot grow before the mold it grows around.</summary>
    [Fact]
    public void TimeAway_GrowsSporesOnlyAfterTheirMold()
    {
        // The mold comes at its first real attempt, 1,000 ticks in; a spore every 100 ticks after that.
        var catalog = Catalog(MoldSpawn(attempt: 1000, initial: 0), SporeSpawn());
        var away = World(catalog);
        away.ElapseWithoutTicking(1500);
        var flown = World(catalog);
        Run(flown, 1500);
        Assert.Equal(1, Count(away, "409"));
        Assert.InRange(Count(away, "414"), 4, 6);
        Assert.Equal(Count(flown, "414"), Count(away, "414"));
        Assert.Equal(flown.DefenseSatellites.Select(s => s.Position), away.DefenseSatellites.Select(s => s.Position));
    }

    [Fact]
    public void ARelaunch_KeepsTheMoldItsHullAndItsSpores()
    {
        var catalog = Catalog(MoldSpawn(y: -300), SporeSpawn());
        var world = World(catalog);
        Run(world, 1);
        world.ElapseWithoutTicking(500);
        Run(world, 60, new ShipInput(0, 0, true));
        var next = World(catalog);
        Assert.True(next.RestoreSector(world.CaptureSector()));
        Assert.Equal(world.DefenseSatellites.Select(s => (s.Id, s.Position, s.Hull)), next.DefenseSatellites.Select(s => (s.Id, s.Position, s.Hull)));
        Assert.Empty(next.DefenseSatelliteAnnouncements);
        Run(next, 1);
        Assert.Equal(1, Count(next, "409"));
    }

    [Fact]
    public void AnArmedStructure_StillNeedsItsRangesAndFireInterval()
    {
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(Spore with { FireIntervalTicks = 0 }, [], 1));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(Spore with { FireRadius = 0 }, [], 1));
        Assert.Null(new DefenseSatelliteCatalog(Mold, [], 1).Satellite.Cannon);
    }
}
