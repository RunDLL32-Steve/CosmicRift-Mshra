using System.Text.Json;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data-only pins for RT-F359..RT-F362: LIO/Rogue.lio rows 73-76 (ids 98-101), the ninth through twelfth of the
/// twelve VehicleId-null GunSat spawners. Shipped derived values are read through
/// <see cref="DefenseSatelliteCatalog.FromJson"/> and raw values through <see cref="OriginalDefenseSatellites.Load"/>;
/// no spawn, firing, repair or team behaviour is decoded or changed. f[23] is empty in the shipped raw
/// evidence and is never given an invented value. Asset tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalDefenseSatelliteRows73To76PinTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static DefenseSatelliteCatalog LoadSatellites() =>
        DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    private static DefenseSatelliteDefinition SatelliteFixture() =>
        new("410", "GunSat", 50, 36, 2500, 2500, 15, 5, 90, 30, 0.5f, 5, true, Cannon: null);

    private static DefenseSatelliteSpawnDefinition Spawn(string id = "98", string name = "CassandraDefSatC", int team = 2,
        float x = 22592, float y = 22848, int attemptTicks = 36000, int succeedTicks = 36000, int maxInArea = 1, int maxInLevel = -1) =>
        new(id, name, team, x, y, 100, 100, attemptTicks, succeedTicks,
            InitialCount: 1, Probability: 1, MinPlayers: 0, MaxPlayers: 500,
            MinPlayerDistance: 0, MaxPlayerDistance: 0, MaxInArea: maxInArea, MaxInLevel: maxInLevel);

    // Rows 73-76 in LIO file order: (row, id, name, team, derived X/Y, raw f[4]/f[5]).
    private static readonly (int Row, string Id, string Name, int Team, float X, float Y, int RawX, int RawY)[] Expected =
    [
        (73, "98", "CassandraDefSatC", 2, 22592, 22848, 22640, 22896),
        (74, "99", "YankeeDefStatA", 3, 8912, 27552, 8960, 27600),
        (75, "100", "YankeeDefStatB", 3, 4576, 27552, 4624, 27600),
        (76, "101", "YankeeDefStatC", 3, 6896, 24192, 6944, 24240),
    ];

    private static void AssertDerived(DefenseSatelliteSpawnDefinition spawn, (string Id, string Name, int Team, float X, float Y) expected)
    {
        Assert.Equal(expected.Id, spawn.Id);
        Assert.Equal(expected.Name, spawn.Name);
        Assert.Equal(expected.Team, spawn.Team);
        Assert.Equal((expected.X, expected.Y), (spawn.X, spawn.Y));
        Assert.Equal((100f, 100f), (spawn.Width, spawn.Height));
        // f[11]/f[12] = 6000 tenths of a second = 600 s = 36,000 ticks.
        Assert.Equal((36000, 36000), (spawn.AttemptTicks, spawn.SucceedTicks));
        Assert.Equal((1, 1, 0, 500), (spawn.InitialCount, spawn.Probability, spawn.MinPlayers, spawn.MaxPlayers));
        Assert.Equal((0f, 0f), (spawn.MinPlayerDistance, spawn.MaxPlayerDistance));
        Assert.Equal((1, -1), (spawn.MaxInArea, spawn.MaxInLevel));
        Assert.Null(spawn.VehicleId);
        Assert.False(spawn.HostileToAll);
        Assert.Equal(0, spawn.RelativeId);
        Assert.Null(spawn.Announcement);
    }

    [Fact]
    public void ShippedRows73To76_AreSpawnsEightThroughElevenOfTheTwelveGunSatSpawners()
    {
        var catalog = LoadSatellites();
        var gunSats = catalog.Spawns.Where(s => s.VehicleId is null).ToArray();

        Assert.Equal(12, gunSats.Length);
        Assert.Equal(["90", "91", "92", "93", "94", "95", "96", "97", "98", "99", "100", "101"], gunSats.Select(s => s.Id));
        Assert.Equal(["98", "99", "100", "101"], catalog.Spawns.Skip(8).Take(4).Select(s => s.Id));
        Assert.Equal(Expected.Select(e => e.Id), catalog.Spawns.Skip(8).Take(4).Select(s => s.Id));
        // Boundaries: the slice neither starts at row 72 nor reaches a structure spawner.
        Assert.Equal("97", catalog.Spawns[7].Id);
        Assert.NotNull(catalog.Spawns[12].VehicleId);
        Assert.Equal(4, gunSats.Skip(8).Take(4).Select(s => s.Id).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Row73_Id98_CassandraDefSatC_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[8], ("98", "CassandraDefSatC", 2, 22592, 22848));
    }

    [Fact]
    public void Row74_Id99_YankeeDefStatA_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[9], ("99", "YankeeDefStatA", 3, 8912, 27552));
    }

    [Fact]
    public void Row75_Id100_YankeeDefStatB_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[10], ("100", "YankeeDefStatB", 3, 4576, 27552));
    }

    [Fact]
    public void Row76_Id101_YankeeDefStatC_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[11], ("101", "YankeeDefStatC", 3, 6896, 24192));
    }

    [Fact]
    public void ShippedRows73To76_AllShareTheCommonTimingAndCountValues()
    {
        var slice = LoadSatellites().Spawns.Skip(8).Take(4).ToArray();
        Assert.Equal(4, slice.Length);
        Assert.All(slice, s => Assert.Equal((36000, 36000, 1, 1, 0, 500, 0f, 0f, 1, -1),
            (s.AttemptTicks, s.SucceedTicks, s.InitialCount, s.Probability, s.MinPlayers, s.MaxPlayers,
             s.MinPlayerDistance, s.MaxPlayerDistance, s.MaxInArea, s.MaxInLevel)));
        Assert.Equal([2, 3, 3, 3], slice.Select(s => s.Team));
        Assert.All(slice, s =>
        {
            Assert.Null(s.VehicleId);
            Assert.False(s.HostileToAll);
            Assert.Equal(0, s.RelativeId);
        });
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRows73To76_AreSpawnsEightThroughElevenWithEveryRawField()
    {
        var spawns = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns;

        Assert.Equal(12, spawns.Count);
        Assert.Equal(Expected.Select(e => e.Row), spawns.Skip(8).Take(4).Select(s => s.Row));
        Assert.Equal(Expected.Select(e => e.Id), spawns.Skip(8).Take(4).Select(s => s.Id.ToString()));
        Assert.Equal(Expected.Select(e => e.Name), spawns.Skip(8).Take(4).Select(s => s.Name));

        int[] indexes = [.. Enumerable.Range(4, 19), 24, 25, 26, 27];
        foreach (var (expected, spawn) in Expected.Zip(spawns.Skip(8).Take(4)))
        {
            // f[4..22] then f[24..27]; f[23] is omitted from the carried raw fields.
            int[] raw = [expected.RawX, expected.RawY, 100, 100, 0, -3, 1, 6000, 6000, 1, 0, 500, 0, 99999,
                1, -1, -410, 0, 0, 0, expected.Team, 0, 0];
            Assert.Equal(indexes.Length, raw.Length);
            Assert.Equal(indexes, spawn.Raw.Select(r => r.FieldIndex));
            for (var i = 0; i < indexes.Length; i++) Assert.Equal(raw[i], spawn.F(indexes[i]));
            Assert.Equal((expected.Row, expected.Team), (spawn.Row, spawn.F(25)));
            Assert.Throws<InvalidOperationException>(() => spawn.F(23));
        }
        Assert.Equal(4, spawns.Skip(8).Take(4).Select(s => s.Id).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRows73To76_DeriveToTheShippedPositionsAndTickDelays()
    {
        var raw = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Skip(8).Take(4).ToArray();
        var derived = LoadSatellites().Spawns.Skip(8).Take(4).ToArray();
        Assert.Equal(raw.Length, derived.Length);
        foreach (var (rawSpawn, spawn) in raw.Zip(derived))
        {
            Assert.Equal(rawSpawn.Id.ToString(), spawn.Id);
            Assert.Equal(rawSpawn.Name, spawn.Name);
            Assert.Equal((float)rawSpawn.F(4) - 48f, spawn.X);
            Assert.Equal((float)rawSpawn.F(5) - 48f, spawn.Y);
            Assert.Equal(rawSpawn.F(11) * 6, spawn.AttemptTicks);
            Assert.Equal(rawSpawn.F(12) * 6, spawn.SucceedTicks);
            Assert.Equal((float)rawSpawn.F(6), spawn.Width);
            Assert.Equal((float)rawSpawn.F(7), spawn.Height);
            Assert.Equal(rawSpawn.F(25), spawn.Team);
            Assert.Equal(rawSpawn.F(8), spawn.RelativeId);
        }
    }

    // ---- Mixed, duplicate, invalid, repeated, ids, shared, limits, text -------------------------------------

    [Fact]
    public void MixedGunSatAndNullStructureSpawnersKeepThePinnedSliceSeparate()
    {
        var catalog = LoadSatellites();
        var gunSats = catalog.Spawns.Where(s => s.VehicleId is null).ToArray();
        var structures = catalog.Spawns.Where(s => s.VehicleId is not null).ToArray();
        Assert.Equal(12, gunSats.Length);
        Assert.Equal(4, structures.Length);
        Assert.All(structures, s => Assert.NotEqual("98", s.Id));
        Assert.Equal(["98", "99", "100", "101"], gunSats.Skip(8).Take(4).Select(s => s.Id));
        Assert.Equal([0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3], gunSats.Select(s => s.Team));
    }

    [Fact]
    public void DuplicateSpawnIdsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(),
            [Spawn(), Spawn(name: "YankeeDefStatA", team: 3)], 7));
    }

    [Fact]
    public void InvalidAndBoundarySpawnValuesAreRejectedOrAcceptedAsPinned()
    {
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(), [Spawn(attemptTicks: 0)], 7));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(), [Spawn(succeedTicks: -1)], 7));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(), [Spawn(maxInArea: -2)], 7));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(), [Spawn(maxInLevel: -2)], 7));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(), [Spawn(id: " ")], 7));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(), [Spawn(id: "")], 7));
        // Boundary -1 (no limit) is accepted, as in every pinned row.
        var catalog = new DefenseSatelliteCatalog(SatelliteFixture(), [Spawn(maxInArea: -1, maxInLevel: -1)], 7);
        Assert.Equal((-1, -1), (catalog.Spawns[0].MaxInArea, catalog.Spawns[0].MaxInLevel));
    }

    [Fact]
    public void InvalidShippedJsonIsRejected()
    {
        Assert.Throws<JsonException>(() => DefenseSatelliteCatalog.FromJson(""));
        Assert.Throws<JsonException>(() => DefenseSatelliteCatalog.FromJson("{}"));
        Assert.Throws<JsonException>(() => DefenseSatelliteCatalog.FromJson("not json"));
    }

    [Fact]
    public void RepeatedLoadsGiveEqualDistinctCatalogs()
    {
        var first = LoadSatellites();
        var second = LoadSatellites();
        Assert.NotSame(first, second);
        Assert.Equal(first.Spawns, second.Spawns);
        Assert.Equal(first.Seed, second.Seed);
        var reseeded = first.ForWorld(5);
        Assert.NotSame(first, reseeded);
        Assert.Equal(first.Seed ^ 5, reseeded.Seed);
        Assert.Equal(first.Seed, first.ForWorld(5).Seed ^ 5);
    }

    [Fact]
    public void IdsWithSeparatorDoNotCollideWithPlainIds()
    {
        var catalog = new DefenseSatelliteCatalog(SatelliteFixture(), [Spawn("98"), Spawn("98:1", name: "CassandraDefSatC:1")], 7);
        Assert.Equal(["98", "98:1"], catalog.Spawns.Select(s => s.Id));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(),
            [Spawn("98:1", name: "A"), Spawn("98:1", name: "B")], 7));
    }

    [Fact]
    public void CallerListMutationDoesNotChangeTheCatalog()
    {
        var input = new List<DefenseSatelliteSpawnDefinition> { Spawn() };
        var catalog = new DefenseSatelliteCatalog(SatelliteFixture(), input, 7);
        input.Clear();
        input.Add(Spawn("99", name: "YankeeDefStatA", team: 3));
        Assert.Single(catalog.Spawns);
        Assert.Equal("98", catalog.Spawns[0].Id);
        Assert.IsType<System.Collections.ObjectModel.ReadOnlyCollection<DefenseSatelliteSpawnDefinition>>(catalog.Spawns);
    }

    [Fact]
    public void MixedLimitSpawnsRejectWhenAnyOneIsBelowMinusOne()
    {
        // One valid -1 limit beside one -2 limit: the whole catalog is rejected, not the bad spawn alone.
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(),
            [Spawn(maxInArea: -1, maxInLevel: -1), Spawn("99", name: "YankeeDefStatA", team: 3, maxInLevel: -2)], 7));
        var ok = new DefenseSatelliteCatalog(SatelliteFixture(),
            [Spawn(maxInArea: -1, maxInLevel: -1), Spawn("99", name: "YankeeDefStatA", team: 3, maxInArea: -1, maxInLevel: -1)], 7);
        Assert.Equal(2, ok.Spawns.Count);
    }

    [Fact]
    public void ShippedNamesArePreservedExactlyAsWritten()
    {
        var slice = LoadSatellites().Spawns.Skip(8).Take(4).ToArray();
        Assert.Equal(["CassandraDefSatC", "YankeeDefStatA", "YankeeDefStatB", "YankeeDefStatC"], slice.Select(s => s.Name));
        Assert.All(slice, s => Assert.False(s.Name.StartsWith(' ') || s.Name.EndsWith(' ')));
    }
}
