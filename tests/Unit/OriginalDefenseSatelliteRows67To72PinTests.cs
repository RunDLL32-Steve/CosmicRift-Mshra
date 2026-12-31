using System.Text.Json;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data-only pins for RT-F353..RT-F358: LIO/Rogue.lio rows 67-72 (ids 92-97), the third through eighth of the
/// twelve VehicleId-null GunSat spawners. Shipped derived values are read through
/// <see cref="DefenseSatelliteCatalog.FromJson"/> and raw values through <see cref="OriginalDefenseSatellites.Load"/>;
/// no spawn, firing, repair or team behaviour is decoded or changed. f[23] is empty in the shipped raw
/// evidence and is never given an invented value. Asset tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalDefenseSatelliteRows67To72PinTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static DefenseSatelliteCatalog LoadSatellites() =>
        DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    private static DefenseSatelliteDefinition SatelliteFixture() =>
        new("410", "GunSat", 50, 36, 2500, 2500, 15, 5, 90, 30, 0.5f, 5, true, Cannon: null);

    private static DefenseSatelliteSpawnDefinition Spawn(string id = "92", string name = "ColdHarbourDefSatC", int team = 0,
        float x = 3872, float y = 2896, int attemptTicks = 36000, int succeedTicks = 36000, int maxInArea = 1, int maxInLevel = -1) =>
        new(id, name, team, x, y, 100, 100, attemptTicks, succeedTicks,
            InitialCount: 1, Probability: 1, MinPlayers: 0, MaxPlayers: 500,
            MinPlayerDistance: 0, MaxPlayerDistance: 0, MaxInArea: maxInArea, MaxInLevel: maxInLevel);

    // Rows 67-72 in LIO file order: (row, id, name, team, derived X/Y, raw f[4]/f[5]).
    private static readonly (int Row, string Id, string Name, int Team, float X, float Y, int RawX, int RawY)[] Expected =
    [
        (67, "92", "ColdHarbourDefSatC", 0, 3872, 2896, 3920, 2944),
        (68, "93", "NorthernDefSatA", 1, 24496, 3360, 24544, 3408),
        (69, "94", "NorthernDefSatB", 1, 25920, 5040, 25968, 5088),
        (70, "95", "NorthernDefSatC", 1, 28032, 2496, 28080, 2544),
        (71, "96", "CassandraDefSatA", 2, 26384, 18448, 26432, 18496),
        (72, "97", "CassandraDefSatB", 2, 27936, 22848, 27984, 22896),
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
    public void ShippedRows67To72_AreSpawnsTwoThroughSevenOfTheTwelveGunSatSpawners()
    {
        var catalog = LoadSatellites();
        var gunSats = catalog.Spawns.Where(s => s.VehicleId is null).ToArray();

        Assert.Equal(12, gunSats.Length);
        Assert.Equal(16, catalog.Spawns.Count); // plus the four structure spawners
        Assert.Equal(["47", "52", "18", "19"], catalog.Spawns.Skip(12).Select(s => s.Id));
        Assert.Equal(["90", "91", "92", "93", "94", "95", "96", "97", "98", "99", "100", "101"], gunSats.Select(s => s.Id));
        Assert.Equal(["90", "91", "92", "93", "94", "95", "96", "97", "98", "99", "100", "101"], catalog.Spawns.Take(12).Select(s => s.Id));
        Assert.Equal(["92", "93", "94", "95", "96", "97"], catalog.Spawns.Skip(2).Take(6).Select(s => s.Id));
        Assert.Equal(Expected.Select(e => e.Id), catalog.Spawns.Skip(2).Take(6).Select(s => s.Id));
        // Boundaries: the slice neither starts at row 65/66 nor reaches row 73.
        Assert.Equal("91", catalog.Spawns[1].Id);
        Assert.Equal("98", catalog.Spawns[8].Id);
        Assert.Equal(6, gunSats.Skip(2).Take(6).Select(s => s.Id).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Row67_Id92_ColdHarbourDefSatC_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[2], ("92", "ColdHarbourDefSatC", 0, 3872, 2896));
    }

    [Fact]
    public void Row68_Id93_NorthernDefSatA_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[3], ("93", "NorthernDefSatA", 1, 24496, 3360));
    }

    [Fact]
    public void Row69_Id94_NorthernDefSatB_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[4], ("94", "NorthernDefSatB", 1, 25920, 5040));
    }

    [Fact]
    public void Row70_Id95_NorthernDefSatC_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[5], ("95", "NorthernDefSatC", 1, 28032, 2496));
    }

    [Fact]
    public void Row71_Id96_CassandraDefSatA_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[6], ("96", "CassandraDefSatA", 2, 26384, 18448));
    }

    [Fact]
    public void Row72_Id97_CassandraDefSatB_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadSatellites().Spawns[7], ("97", "CassandraDefSatB", 2, 27936, 22848));
    }

    [Fact]
    public void ShippedRows67To72_AllShareTheCommonTimingAndCountValues()
    {
        var slice = LoadSatellites().Spawns.Skip(2).Take(6).ToArray();
        Assert.Equal(6, slice.Length);
        Assert.All(slice, s => Assert.Equal((36000, 36000, 1, 1, 0, 500, 0f, 0f, 1, -1),
            (s.AttemptTicks, s.SucceedTicks, s.InitialCount, s.Probability, s.MinPlayers, s.MaxPlayers,
             s.MinPlayerDistance, s.MaxPlayerDistance, s.MaxInArea, s.MaxInLevel)));
        Assert.Equal([0, 1, 1, 1, 2, 2], slice.Select(s => s.Team));
        Assert.All(slice, s =>
        {
            Assert.Null(s.VehicleId);
            Assert.False(s.HostileToAll);
            Assert.Equal(0, s.RelativeId);
        });
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRows67To72_AreSpawnsTwoThroughSevenWithEveryRawField()
    {
        var spawns = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns;

        Assert.Equal(12, spawns.Count);
        Assert.Equal(Expected.Select(e => e.Row), spawns.Skip(2).Take(6).Select(s => s.Row));
        Assert.Equal(Expected.Select(e => e.Id), spawns.Skip(2).Take(6).Select(s => s.Id.ToString()));
        Assert.Equal(Expected.Select(e => e.Name), spawns.Skip(2).Take(6).Select(s => s.Name));

        int[] indexes = [.. Enumerable.Range(4, 19), 24, 25, 26, 27];
        foreach (var (expected, spawn) in Expected.Zip(spawns.Skip(2).Take(6)))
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
        Assert.Equal(6, spawns.Skip(2).Take(6).Select(s => s.Id).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRows67To72_DeriveToTheShippedPositionsAndTickDelays()
    {
        var raw = OriginalDefenseSatellites.Load(OriginalAssets.Root!).Spawns.Skip(2).Take(6).ToArray();
        var derived = LoadSatellites().Spawns.Skip(2).Take(6).ToArray();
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
        Assert.Equal(["47", "52", "18", "19"], structures.Select(s => s.Id));
        Assert.All(structures, s => Assert.NotEqual("92", s.Id));
        Assert.Equal(["92", "93", "94", "95", "96", "97"], gunSats.Skip(2).Take(6).Select(s => s.Id));
        Assert.Equal([0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3], gunSats.Select(s => s.Team));
    }

    [Fact]
    public void DuplicateSpawnIdsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(),
            [Spawn(), Spawn(name: "NorthernDefSatA", team: 1)], 7));
    }

    [Fact]
    public void DuplicateSpawnIdsInShippedOrderWouldBreakThePinnedSlice()
    {
        // A second "92" anywhere must be rejected, not silently overwrite the row-67 pin.
        var ids = LoadSatellites().Spawns.Select(s => s.Id).ToArray();
        Assert.Equal(ids.Length, ids.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(1, ids.Count(id => id == "92"));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(),
            [Spawn("92"), Spawn("92", name: "Duplicate")], 7));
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
    public void RepeatedLoadsReturnEqualIndependentCatalogs()
    {
        var first = LoadSatellites();
        var second = LoadSatellites();
        Assert.NotSame(first, second);
        Assert.NotSame(first.Spawns, second.Spawns);
        Assert.Equal(first.Spawns.Skip(2).Take(6).Select(s => (s.Id, s.Name, s.Team, s.X, s.Y, s.AttemptTicks, s.SucceedTicks)),
            second.Spawns.Skip(2).Take(6).Select(s => (s.Id, s.Name, s.Team, s.X, s.Y, s.AttemptTicks, s.SucceedTicks)));
        // Loading again in the opposite order of access does not mutate the first result.
        Assert.Equal("97", first.Spawns[7].Id);
        Assert.Equal("92", second.Spawns[2].Id);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedOriginalLoadsReturnEqualIndependentSpawns()
    {
        var first = OriginalDefenseSatellites.Load(OriginalAssets.Root!);
        var second = OriginalDefenseSatellites.Load(OriginalAssets.Root!);
        Assert.NotSame(first, second);
        Assert.Equal(first.Spawns.Skip(2).Take(6).Select(s => (s.Row, s.Id, s.Name, s.F(4), s.F(5), s.F(25))),
            second.Spawns.Skip(2).Take(6).Select(s => (s.Row, s.Id, s.Name, s.F(4), s.F(5), s.F(25))));
    }

    [Fact]
    public void Ids92Through97AreDistinctOrdinalStrings()
    {
        var ids = LoadSatellites().Spawns.Skip(2).Take(6).Select(s => s.Id).ToArray();
        Assert.Equal(6, ids.Distinct(StringComparer.Ordinal).Count());
        Assert.All(ids, id => Assert.False(id.Contains(',')));
        // "92" and "092" are different ordinal ids and may coexist; only an exact repeat is rejected.
        var catalog = new DefenseSatelliteCatalog(SatelliteFixture(), [Spawn("92"), Spawn("092", name: "LeadingZero")], 7);
        Assert.Equal(2, catalog.Spawns.Count);
    }

    [Fact]
    public void CallerCannotMutateTheCatalogThroughItsInputListOrReturnedSpawns()
    {
        var input = new List<DefenseSatelliteSpawnDefinition> { Spawn() };
        var catalog = new DefenseSatelliteCatalog(SatelliteFixture(), input, 7);
        input[0] = Spawn(name: "Changed");
        input.Add(Spawn("93", name: "NorthernDefSatA", team: 1));
        Assert.Single(catalog.Spawns);
        Assert.Equal("ColdHarbourDefSatC", catalog.Spawns[0].Name);

        var returned = Assert.IsAssignableFrom<IList<DefenseSatelliteSpawnDefinition>>(catalog.Spawns);
        Assert.Throws<NotSupportedException>(() => returned.Add(Spawn("93", name: "NorthernDefSatA", team: 1)));
        Assert.Throws<NotSupportedException>(() => returned[0] = Spawn(name: "Changed"));
        Assert.Single(catalog.Spawns);
    }

    [Fact]
    public void LimitsMixPinnedAreaLimitWithUnlimitedLevel()
    {
        // Every pinned row combines MaxInArea 1 with MaxInLevel -1; neither limit may be widened or narrowed.
        var slice = LoadSatellites().Spawns.Skip(2).Take(6).ToArray();
        Assert.All(slice, s => Assert.Equal((1, -1, 0, 500), (s.MaxInArea, s.MaxInLevel, s.MinPlayers, s.MaxPlayers)));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(),
            [Spawn(maxInArea: 1, maxInLevel: -2)], 7));
        Assert.Throws<ArgumentException>(() => new DefenseSatelliteCatalog(SatelliteFixture(),
            [Spawn(maxInArea: -2, maxInLevel: -1)], 7));
    }

    [Fact]
    public void JsonWithStrayWhitespaceAndLineEndingsParsesToTheSamePinnedSlice()
    {
        var json = "\r\n  " + Data("defenses", "defense_satellites.json").ReplaceLineEndings("\r\n") + "\n\n";
        var catalog = DefenseSatelliteCatalog.FromJson(json);
        Assert.Equal(["92", "93", "94", "95", "96", "97"], catalog.Spawns.Skip(2).Take(6).Select(s => s.Id));
        Assert.Equal("ColdHarbourDefSatC", catalog.Spawns[2].Name);
        Assert.Equal("CassandraDefSatB", catalog.Spawns[7].Name);
        Assert.Equal((3872f, 2896f), (catalog.Spawns[2].X, catalog.Spawns[2].Y));
    }
}
