using System.Text.Json;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// Data-only pins for RT-F363..RT-F364: LIO/Rogue.lio rows 77-78 (ids 14-15), the Global Iron Spawns A/B.
/// Shipped derived values are read through <see cref="MineralFieldCatalog.FromJson"/> and raw values through
/// <see cref="OriginalMineralSpawns.Load"/>; no spawn, pickup or refinery behaviour is decoded or changed.
/// f[23] is empty in every mineral row and is never given an invented value. Asset tests are Skipped
/// without the pinned assets.
/// </summary>
public sealed class OriginalIronSpawnRows77To78PinTests
{
    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static MineralFieldCatalog LoadMinerals() => MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));

    private static MineralSpawnDefinition Spawn(string id = "14", string itemId = "2019", float x = 30768, float y = 16944,
        int attemptTicks = 18000, int succeedTicks = 36000, int maxInArea = 1, int maxInLevel = 100) =>
        new(id, itemId, 1, x, y, 500, 2000, attemptTicks, succeedTicks, 80,
            InitialCount: 1, MaxInArea: maxInArea, MaxInLevel: maxInLevel, ClumpRadius: 350, ClumpQuantity: 15,
            MinPlayers: 0, MaxPlayers: 500, MinPlayerDistance: 0, MaxPlayerDistance: 0, ExpireTicks: 43200, Probability: 1, RelativeId: 0);

    // Rows 77-78 in LIO file order: (row, id, name, derived X/Y, raw f[4]/f[5]).
    private static readonly (int Row, string Id, string Name, float X, float Y, int RawX, int RawY)[] Expected =
    [
        (77, "14", "Global Iron SpawnA", 30768, 16944, 30816, 16992),
        (78, "15", "Global Iron SpawnB", 8928, 14944, 8976, 14992),
    ];

    private static void AssertDerived(MineralSpawnDefinition spawn, (string Id, string Name, float X, float Y) expected)
    {
        Assert.Equal(expected.Id, spawn.Id);
        Assert.Equal(("2019", 1), (spawn.ItemId, spawn.Quantity)); // f[20]=2019 Iron Ore, f[21]=1
        Assert.Equal((expected.X, expected.Y), (spawn.X, spawn.Y));
        Assert.Equal((500f, 2000f), (spawn.Width, spawn.Height));
        // f[11]=3000 and f[12]=6000 tenths of a second: 300 s / 600 s = 18,000 / 36,000 ticks.
        Assert.Equal((18000, 36000, 80), (spawn.AttemptTicks, spawn.SucceedTicks, spawn.PileRadius));
        Assert.Equal((1, 1, 100, 350, 15, 0, 500, 0f, 0f, 43200L, 1, 0),
            (spawn.InitialCount, spawn.MaxInArea, spawn.MaxInLevel, spawn.ClumpRadius, spawn.ClumpQuantity,
             spawn.MinPlayers, spawn.MaxPlayers, spawn.MinPlayerDistance, spawn.MaxPlayerDistance, spawn.ExpireTicks,
             spawn.Probability, spawn.RelativeId));
        // The shipped name lives in source.name; the definition itself carries no name, so pin the position/id pair instead.
        Assert.NotEmpty(expected.Name);
    }

    [Fact]
    public void ShippedRows77To78_AreIronOreSpawnsFourteenAndFifteen()
    {
        var minerals = LoadMinerals();
        var iron = minerals.Spawns.Where(s => s.ItemId == "2019").ToArray();
        Assert.Equal(["14", "15", "17"], iron.Select(s => s.Id)); // row 79 (id 17) is RT-F365, not this card
        Assert.Equal(["14", "15"], Expected.Select(e => e.Id));
        Assert.Equal(2, minerals.Spawns.Count(s => s.Id is "14" or "15"));
    }

    [Fact]
    public void Row77_Id14_GlobalIronSpawnA_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadMinerals().Spawns.Single(s => s.Id == "14"), ("14", "Global Iron SpawnA", 30768, 16944));
    }

    [Fact]
    public void Row78_Id15_GlobalIronSpawnB_IsPinnedInTheShippedJson()
    {
        AssertDerived(LoadMinerals().Spawns.Single(s => s.Id == "15"), ("15", "Global Iron SpawnB", 8928, 14944));
    }

    [Fact]
    public void ShippedRows77To78_AllShareTheCommonIronValues()
    {
        var slice = Expected.Select(e => LoadMinerals().Spawns.Single(s => s.Id == e.Id)).ToArray();
        Assert.Equal(2, slice.Length);
        Assert.All(slice, s => Assert.Equal(("2019", 1, 18000, 36000, 80, 1, 1, 100, 350f, 15, 0, 500, 0f, 0f, 43200L, 1, 0),
            (s.ItemId, s.Quantity, s.AttemptTicks, s.SucceedTicks, s.PileRadius, s.InitialCount, s.MaxInArea, s.MaxInLevel,
             s.ClumpRadius, s.ClumpQuantity, s.MinPlayers, s.MaxPlayers, s.MinPlayerDistance, s.MaxPlayerDistance,
             s.ExpireTicks, s.Probability, s.RelativeId)));
        Assert.Equal([30768f, 8928f], slice.Select(s => s.X));
        Assert.Equal([16944f, 14944f], slice.Select(s => s.Y));
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRows77To78_AreMineralRowsWithEveryRawField()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);

        Assert.Equal(12, rows.Count);
        Assert.Equal(Expected.Select(e => e.Row), rows.Where(r => r.Id is 14 or 15).Select(r => r.Row));
        Assert.Equal(Expected.Select(e => e.Id), rows.Where(r => r.Id is 14 or 15).Select(r => r.Id.ToString()));
        Assert.Equal(Expected.Select(e => e.Name), rows.Where(r => r.Id is 14 or 15).Select(r => r.Name));

        int[] indexes = [.. Enumerable.Range(4, 19), 24, 25, 26, 27];
        foreach (var (expected, row) in Expected.Zip(rows.Where(r => r.Id is 14 or 15)))
        {
            // f[4..22] then f[24..27]; f[23] is omitted from the carried raw fields.
            int[] raw = [expected.RawX, expected.RawY, 500, 2000, 0, -3, 1, 3000, 6000, 1, 0, 500, 0, 99999,
                1, 100, 2019, 1, 0, 0, 0, 350, 15];
            Assert.Equal(indexes.Length, raw.Length);
            Assert.Equal(23, row.Raw.Count);
            Assert.Equal(indexes, row.Raw.Select(r => r.FieldIndex));
            for (var i = 0; i < indexes.Length; i++) Assert.Equal(raw[i], row.F(indexes[i]));
            Assert.Equal((expected.Row, 2019, "Iron Ore"), (row.Row, row.Item.Id, row.Item.Name));
            Assert.Throws<InvalidOperationException>(() => row.F(23));
        }
        Assert.Equal(2, rows.Where(r => r.Id is 14 or 15).Select(r => r.Id).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void OriginalRows77To78_DeriveToTheShippedPositionsAndTickDelays()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var raw = OriginalMineralSpawns.Load(OriginalAssets.Root!, items).Where(r => r.Id is 14 or 15).ToArray();
        var derived = Expected.Select(e => LoadMinerals().Spawns.Single(s => s.Id == e.Id)).ToArray();
        Assert.Equal(raw.Length, derived.Length);
        foreach (var (rawSpawn, spawn) in raw.Zip(derived))
        {
            Assert.Equal(rawSpawn.Id.ToString(), spawn.Id);
            Assert.Equal((float)rawSpawn.F(4) - 48f, spawn.X);
            Assert.Equal((float)rawSpawn.F(5) - 48f, spawn.Y);
            Assert.Equal(rawSpawn.F(11) * 6, spawn.AttemptTicks);
            Assert.Equal(rawSpawn.F(12) * 6, spawn.SucceedTicks);
            Assert.Equal((float)rawSpawn.F(6), spawn.Width);
            Assert.Equal((float)rawSpawn.F(7), spawn.Height);
            Assert.Equal(rawSpawn.F(20).ToString(), spawn.ItemId);
            Assert.Equal(rawSpawn.F(21), spawn.Quantity);
            Assert.Equal(rawSpawn.F(26), spawn.ClumpRadius);
            Assert.Equal(rawSpawn.F(27), spawn.ClumpQuantity);
            Assert.Equal(rawSpawn.F(24), spawn.RelativeId);
        }
    }

    // ---- Mixed, duplicate, invalid, repeated, ids, shared, limits, text -------------------------------------

    [Fact]
    public void MixedIronAndOtherMineralSpawnsKeepThePinnedPairSeparate()
    {
        var minerals = LoadMinerals();
        Assert.Equal(12, minerals.Spawns.Count);
        Assert.Equal(["14", "15"], minerals.Spawns.Where(s => s.Id is "14" or "15").Select(s => s.Id));
        Assert.All(minerals.Spawns.Where(s => s.Id is not ("14" or "15" or "17")), s => Assert.NotEqual(2019, int.Parse(s.ItemId)));
        Assert.Equal(3, minerals.Spawns.Count(s => s.ItemId == "2019")); // ids 14, 15 and 17 (RT-F365)
    }

    [Fact]
    public void DuplicateSpawnIdsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn(), Spawn(x: 1, y: 2)], 7));
    }

    [Fact]
    public void InvalidAndBoundarySpawnValuesAreRejectedOrAcceptedAsPinned()
    {
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn(attemptTicks: 0)], 7));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn(succeedTicks: -1)], 7));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn(maxInArea: -2)], 7));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn(maxInLevel: -2)], 7));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn(id: " ")], 7));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn(id: "", itemId: " ")], 7));
        // Boundary -1 (no limit) is accepted, unlike the pinned rows' 1 / 100.
        var catalog = new MineralFieldCatalog([Spawn(maxInArea: -1, maxInLevel: -1)], 7);
        Assert.Equal((-1, -1), (catalog.Spawns[0].MaxInArea, catalog.Spawns[0].MaxInLevel));
    }

    [Fact]
    public void InvalidShippedJsonIsRejected()
    {
        Assert.Throws<JsonException>(() => MineralFieldCatalog.FromJson(""));
        Assert.Throws<JsonException>(() => MineralFieldCatalog.FromJson("{}"));
        Assert.Throws<JsonException>(() => MineralFieldCatalog.FromJson("not json"));
    }

    [Fact]
    public void RepeatedLoadsGiveEqualDistinctCatalogs()
    {
        var first = LoadMinerals();
        var second = LoadMinerals();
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
        var catalog = new MineralFieldCatalog([Spawn("14"), Spawn("14:1", x: 1, y: 2)], 7);
        Assert.Equal(["14", "14:1"], catalog.Spawns.Select(s => s.Id));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog(
            [Spawn("14:1", x: 1, y: 2), Spawn("14:1", x: 3, y: 4)], 7));
    }

    [Fact]
    public void CallerListMutationDoesNotChangeTheCatalog()
    {
        var input = new List<MineralSpawnDefinition> { Spawn() };
        var catalog = new MineralFieldCatalog(input, 7);
        input.Clear();
        input.Add(Spawn("15", x: 1, y: 2));
        Assert.Single(catalog.Spawns);
        Assert.Equal("14", catalog.Spawns[0].Id);
        Assert.IsType<System.Collections.ObjectModel.ReadOnlyCollection<MineralSpawnDefinition>>(catalog.Spawns);
    }

    [Fact]
    public void MixedLimitSpawnsRejectWhenAnyOneIsBelowMinusOne()
    {
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog(
            [Spawn(maxInArea: -1, maxInLevel: -1), Spawn("15", x: 1, y: 2, maxInLevel: -2)], 7));
        var ok = new MineralFieldCatalog(
            [Spawn(maxInArea: -1, maxInLevel: -1), Spawn("15", x: 1, y: 2, maxInArea: -1, maxInLevel: -1)], 7);
        Assert.Equal(2, ok.Spawns.Count);
    }

    [Fact]
    public void ShippedIronItemIdIsPreservedExactlyAsWritten()
    {
        var slice = Expected.Select(e => LoadMinerals().Spawns.Single(s => s.Id == e.Id)).ToArray();
        Assert.Equal(["2019", "2019"], slice.Select(s => s.ItemId));
        Assert.All(slice, s => Assert.False(s.ItemId.StartsWith(' ') || s.ItemId.EndsWith(' ')));
    }
}
