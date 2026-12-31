using System.Numerics;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Persistence;
using RogueTrader.Simulation;
using RogueTrader.Simulation.Replay;
using RogueTrader.Trading;
using RogueTrader.UnitTests.Persistence;

namespace RogueTrader.UnitTests.Trading;

/// <summary>
/// Queue M7 mining slice: original mineral spawns (LIO type 5 rows) placed in the practice sector, every pickup granted once
/// through GrantReward with a stable id, and the original refinery recipes. The readings of the raw fields are NEW and listed in
/// the derived data; RT-F042 and RT-F044 stay open.
/// </summary>
public sealed class MiningRewardTests
{
    private const string Profile = "m7-miner";

    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));
    private static StationDefinition LoadStation() => StationDefinition.FromJson(Data("stations", "trading_outpost.json"));
    private static MineralFieldCatalog LoadMinerals() => MineralFieldCatalog.FromJson(Data("minerals", "mineral_spawns.json"));

    private static string CommittedMineralsPath =>
        Path.Combine(OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found."), "data", "minerals", "mineral_spawns.json");

    private static async Task<StationProfileSession> OpenAsync(IProfileRepository? repo = null)
    {
        var session = new StationProfileSession(repo ?? new InMemoryProfileRepository(), LoadStation(), "starter_interceptor", TestCargo.Capacity);
        Assert.True((await session.OpenOrCreateAsync(Profile)).Succeeded);
        return session;
    }

    private static WorldSimulation World(MineralFieldCatalog? minerals = null, bool stationPiles = true)
    {
        var cargo = LoadStation().CreateCargoCatalog(TestCargo.Capacity);
        if (!stationPiles) cargo = new CargoCatalog(cargo.Capacity, cargo.Items);
        return new(TestWorld.ExternalCatalog(), cargo, minerals: minerals ?? LoadMinerals());
    }

    // NEW fixture: a point area (width 0) that drops one pile per event and refills only when empty, like the original rows.
    private static MineralSpawnDefinition Spawn(string id = "s", float x = 0, float y = -150, int quantity = 4, float minDistance = 0) =>
        new(id, "2003", quantity, x, y, 0, 0, 30, 120, 3.5f, MaxInArea: 1, MinPlayerDistance: minDistance);

    // ---- Derived data ------------------------------------------------------------------------------------------------

    [RequiresOriginalAssetsFact]
    public void CommittedMineralField_MatchesPinnedOriginals()
    {
        var derived = OriginalMineralFieldBuilder.Build(OriginalAssets.Root!).ToJson();
        if (Environment.GetEnvironmentVariable("RT_WRITE_DERIVED_MINERALS") == "1") File.WriteAllText(CommittedMineralsPath, derived);
        Assert.Equal(derived, File.ReadAllText(CommittedMineralsPath).ReplaceLineEndings("\n"));
    }

    [RequiresOriginalAssetsFact]
    public void OriginalMineralRows_AreCarriedRaw()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);

        Assert.Equal(new[] { 15, 16, 17, 25, 26, 50, 51, 53, 54, 77, 78, 79 }, rows.Select(r => r.Row));
        Assert.Equal(new[] { 16, 26, 27, 54, 55, 81, 82, 84, 85, 14, 15, 17 }, rows.Select(r => r.Id));
        Assert.Equal(rows.Count, rows.Select(r => r.Row).Distinct().Count());
        Assert.Equal(rows.Count, rows.Select(r => r.Id).Distinct().Count());
        Assert.Equal(7, rows.Count(r => r.Item.Name == "Tellerium"));
        Assert.Equal(2, rows.Count(r => r.Item.Name == "Krandazite"));
        Assert.Equal(3, rows.Count(r => r.Item.Name == "Iron Ore"));
        var row15 = rows[0];
        Assert.Equal(("Global Tellerium SpawnA", 19280, 10160, 2000, 2000), (row15.Name, row15.F(4), row15.F(5), row15.F(6), row15.F(7)));
        Assert.Equal((3000, 6000, 0, 1, 100, 2003), (row15.F(11), row15.F(12), row15.F(14), row15.F(18), row15.F(19), row15.F(20)));
        Assert.Equal((350, 15), (row15.F(26), row15.F(27)));
        Assert.Equal((-1, -1), (rows.Single(r => r.Row == 54).F(18), rows.Single(r => r.Row == 54).F(19)));
        // Type 5 v23, 28 fields: the loader throws on any other shape, and keeps f[4..22] and f[24..27] raw (f[23] is empty, not exposed).
        Assert.All(rows, r =>
        {
            Assert.Equal(23, r.Raw.Count);
            Assert.Equal(Enumerable.Range(4, 19).Concat(new[] { 24, 25, 26, 27 }), r.Raw.Select(f => f.FieldIndex));
        });
        // RT-F336 (row 50, id 81) and RT-F337 (row 51, id 82): Tellerium 2003, shared limits/clump, different geometry and delays.
        var e = rows.Single(r => r.Row == 50);
        Assert.Equal((81, "Global Tellerium SpawnE", "Tellerium", 2003), (e.Id, e.Name, e.Item.Name, e.Item.Id));
        Assert.Equal((9248, 9648, 8000, 8000, 3000, 6000, 60, 1, 100, 2003, 0, 0, 15),
            (e.F(4), e.F(5), e.F(6), e.F(7), e.F(11), e.F(12), e.F(14), e.F(18), e.F(19), e.F(20), e.F(24), e.F(25), e.F(27)));
        Assert.Equal((0, -3, 1, 1, 500, 0, 99999, 1, 0, 350), (e.F(8), e.F(9), e.F(10), e.F(13), e.F(15), e.F(16), e.F(17), e.F(21), e.F(22), e.F(26)));
        var f = rows.Single(r => r.Row == 51);
        Assert.Equal((82, "Global Tellerium SpawnF", "Tellerium", 2003), (f.Id, f.Name, f.Item.Name, f.Item.Id));
        Assert.Equal((19328, 11312, 8000, 8000, 1000, 7500, 60, 1, 100, 2003, 0, 0, 15),
            (f.F(4), f.F(5), f.F(6), f.F(7), f.F(11), f.F(12), f.F(14), f.F(18), f.F(19), f.F(20), f.F(24), f.F(25), f.F(27)));
        Assert.Equal((0, -3, 1, 1, 500, 0, 99999, 1, 0, 350), (f.F(8), f.F(9), f.F(10), f.F(13), f.F(15), f.F(16), f.F(17), f.F(21), f.F(22), f.F(26)));
        // RT-F339 (row 53, id 84): Krandazite 2005, sector cap 50, clump 10.
        var b = rows.Single(r => r.Row == 53);
        Assert.Equal((84, "Global Krandazite SpawnB", "Krandazite", 2005), (b.Id, b.Name, b.Item.Name, b.Item.Id));
        Assert.Equal((14752, 23056, 8000, 8000, 3000, 6000, 60, 1, 50, 2005, 0, 0, 10),
            (b.F(4), b.F(5), b.F(6), b.F(7), b.F(11), b.F(12), b.F(14), b.F(18), b.F(19), b.F(20), b.F(24), b.F(25), b.F(27)));
        Assert.Equal((0, -3, 1, 1, 500, 0, 99999, 1, 0, 350), (b.F(8), b.F(9), b.F(10), b.F(13), b.F(15), b.F(16), b.F(17), b.F(21), b.F(22), b.F(26)));
        // RT-F340 (row 54, id 85): Tellerium 2003, no limits, RelativeId 4.
        var g = rows.Single(r => r.Row == 54);
        Assert.Equal((85, "Global Tellerium SpawnG", "Tellerium", 2003), (g.Id, g.Name, g.Item.Name, g.Item.Id));
        Assert.Equal((13936, 14880, 8000, 8000, 1500, 7500, 80, -1, -1, 2003, 4, -1, 15),
            (g.F(4), g.F(5), g.F(6), g.F(7), g.F(11), g.F(12), g.F(14), g.F(18), g.F(19), g.F(20), g.F(24), g.F(25), g.F(27)));
        Assert.Equal((0, -3, 1, 1, 500, 0, 99999, 1, 0, 350), (g.F(8), g.F(9), g.F(10), g.F(13), g.F(15), g.F(16), g.F(17), g.F(21), g.F(22), g.F(26)));
        // f[23] is empty in every mineral row and is not exposed by the loader.
        Assert.Throws<InvalidOperationException>(() => e.F(23));
    }

    [RequiresOriginalAssetsFact]
    public void MineralF22AndF25_AreRawPreservedAndNotApplied()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var row = OriginalMineralSpawns.Load(OriginalAssets.Root!, items)[0];
        // f[22] and f[25] (AssignFrequency, the owning team) are kept raw and not applied to a mineral spawn: pin that they
        // survive in Source.Raw and that changing only them changes no derived spawn field. The one use of f[25] is a guard:
        // the builder refuses a row that has both a RelativeId and an owning team. This row has no RelativeId.
        var changed = row with
        {
            Raw = row.Raw.Select(r => r.FieldIndex is 22 or 25 ? new OriginalInt(r.FieldIndex, r.Value + 7, r.IsNegativeSentinel) : r).ToArray()
        };
        var before = OriginalMineralFieldBuilder.Build([row], 80, 1, 720, 2).Spawns.Single();
        var after = OriginalMineralFieldBuilder.Build([changed], 80, 1, 720, 2).Spawns.Single();
        Assert.Equal(before.Source.Raw["f22"] + 7, after.Source.Raw["f22"]);
        Assert.Equal(before.Source.Raw["f25"] + 7, after.Source.Raw["f25"]);
        Assert.Equal(before with { Source = before.Source with { Raw = after.Source.Raw } }, after);
    }

    [Fact]
    public void ShippedMineralField_IsLabelledAndReadsTheRawFieldsAsTheEmulatorDoes()
    {
        var document = Data("minerals", "mineral_spawns.json");
        Assert.Contains("\"evidenceClassification\": \"ORIGINAL+RECONSTRUCTED+NEW\"", document);
        var minerals = LoadMinerals();
        Assert.Equal(12, minerals.Spawns.Count); // Tellerium SpawnG (f[18]/f[19] = -1, no limits) is spawned too now
        var a = minerals.Spawns.Single(s => s.Id == "16"); // row 15 "Global Tellerium SpawnA"
        // f[21]=1 unit per drop, f[11]=3000 and f[12]=6000 tenths of a second, f[10]=1 initial event, f[18]=1 per area,
        // f[19]=100 in the sector, f[27]=15 drops per event, f[14..15] 0..500 players, [Terrain0] PrizeExpire=720 s.
        Assert.Equal(("2003", 1, 300 * 60, 600 * 60, 1, 1, 100, 15, 0, 500, 720L * 60, 1),
            (a.ItemId, a.Quantity, a.AttemptTicks, a.SucceedTicks, a.InitialCount, a.MaxInArea, a.MaxInLevel, a.ClumpQuantity,
                a.MinPlayers, a.MaxPlayers, a.ExpireTicks, a.Probability));
        Assert.Equal(350, a.ClumpRadius); // map pixels, 1:1
        Assert.Equal((0f, 0f), (a.MinPlayerDistance, a.MaxPlayerDistance)); // f[16]=0 and f[17]=99999: no distance checks
        Assert.Equal(new Vector2(19280 - 48, 10160 - 48), new Vector2(a.X, a.Y)); // LIO position minus the LVL offset
        Assert.Equal(80, a.PileRadius); // CFG [Arena] ItemPickupDistance
        Assert.Equal((10, 50), (minerals.Spawns.Single(s => s.Id == "27").ClumpQuantity, minerals.Spawns.Single(s => s.Id == "27").MaxInLevel));
        // RT-F336 (id 81, row 50) and RT-F337 (id 82, row 51): centre moved by the -48 offset, delays x6, same limits/clump.
        var e = minerals.Spawns.Single(s => s.Id == "81");
        Assert.Equal(("2003", 1, 9200f, 9600f, 8000f, 8000f, 18000, 36000, 1, 100, 350, 15, 60, 500, 1, 0),
            (e.ItemId, e.Quantity, e.X, e.Y, e.Width, e.Height, e.AttemptTicks, e.SucceedTicks, e.MaxInArea, e.MaxInLevel, e.ClumpRadius,
                e.ClumpQuantity, e.MinPlayers, e.MaxPlayers, e.Probability, e.RelativeId));
        var f = minerals.Spawns.Single(s => s.Id == "82");
        Assert.Equal(("2003", 1, 19280f, 11264f, 8000f, 8000f, 6000, 45000, 1, 100, 350, 15, 60, 500, 1, 0),
            (f.ItemId, f.Quantity, f.X, f.Y, f.Width, f.Height, f.AttemptTicks, f.SucceedTicks, f.MaxInArea, f.MaxInLevel, f.ClumpRadius,
                f.ClumpQuantity, f.MinPlayers, f.MaxPlayers, f.Probability, f.RelativeId));
        // RT-F339 (id 84, row 53): Krandazite, sector cap 50, clump 10.
        var b = minerals.Spawns.Single(s => s.Id == "84");
        Assert.Equal(("2005", 1, 14704f, 23008f, 8000f, 8000f, 18000, 36000, 1, 50, 350, 10, 60, 500, 1, 0),
            (b.ItemId, b.Quantity, b.X, b.Y, b.Width, b.Height, b.AttemptTicks, b.SucceedTicks, b.MaxInArea, b.MaxInLevel, b.ClumpRadius,
                b.ClumpQuantity, b.MinPlayers, b.MaxPlayers, b.Probability, b.RelativeId));
        // RT-F340 (id 85, row 54): no limits (-1/-1), RelativeId 4.
        var g = minerals.Spawns.Single(s => s.Id == "85");
        Assert.Equal(("2003", 1, 13888f, 14832f, 8000f, 8000f, 9000, 45000, -1, -1, 350, 15, 80, 500, 1, 4),
            (g.ItemId, g.Quantity, g.X, g.Y, g.Width, g.Height, g.AttemptTicks, g.SucceedTicks, g.MaxInArea, g.MaxInLevel, g.ClumpRadius,
                g.ClumpQuantity, g.MinPlayers, g.MaxPlayers, g.Probability, g.RelativeId));
        Assert.All(minerals.Spawns, s => Assert.Equal(80, s.PileRadius));
        var cargo = LoadStation().CreateCargoCatalog(TestCargo.Capacity);
        Assert.All(minerals.Spawns, s => Assert.True(cargo.IsKnown(s.ItemId)));
        // Single player, the spawns that need 40-80 players stay quiet: Tellerium A-C, Krandazite A and Iron A-C run.
        Assert.Equal(new[] { "14", "15", "16", "17", "26", "27", "54" }, minerals.Spawns.Where(s => s.MinPlayers <= 1).Select(s => s.Id).Order(StringComparer.Ordinal));
    }

    // Synthetic type 5 v23, 28-field rows for a Resources item (2003), plus a 31-field v57 item row for the catalog.
    private static string SyntheticItemRow(int id) =>
        string.Join(",", Enumerable.Repeat("0", 31).Select((field, i) => i switch
        {
            0 => "4",
            1 => "v57",
            2 => id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            3 => "\"n\"",
            4 => "\"Resources\"",
            _ => field,
        }));

    private static string SyntheticMineralRow(string version = "v23", int fieldCount = 28, int item = 2003, int id = 81)
    {
        var fields = Enumerable.Repeat("0", fieldCount).ToArray();
        fields[0] = "5";
        fields[1] = version;
        fields[2] = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        fields[3] = "\"Global Tellerium SpawnE\"";
        if (fieldCount > 20) fields[20] = item.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return string.Join(",", fields);
    }

    [Fact]
    public void SyntheticType5Row_RejectsWrongShapeAndUnknownItem()
    {
        var items = OriginalItemCatalog.FromRecords(RawRecordReader.Parse(SyntheticItemRow(2003), "t.itm"));
        var rows = OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(), "LIO/Rogue.lio"), items);
        var row = Assert.Single(rows);
        Assert.Equal((1, 81, "Global Tellerium SpawnE", 2003), (row.Row, row.Id, row.Name, row.Item.Id));
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(version: "v22"), "LIO/Rogue.lio"), items));
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(fieldCount: 27), "LIO/Rogue.lio"), items));
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(item: 9999), "LIO/Rogue.lio"), items));
        // Negative f[20] rows place actors, not minerals, so they are skipped rather than rejected.
        Assert.Empty(OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(item: -402), "LIO/Rogue.lio"), items));
        // f[23] is empty and not exposed; out-of-range indexes are rejected the same way.
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        Assert.Throws<InvalidOperationException>(() => row.F(999));
        // Loading the same text again gives the same row, not a duplicate or a different one.
        var again = OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(SyntheticMineralRow(), "LIO/Rogue.lio"), items);
        Assert.Equal(rows.Select(r => (r.Row, r.Id, r.Name, r.Item.Id)), again.Select(r => (r.Row, r.Id, r.Name, r.Item.Id)));
        Assert.Equal(rows.Select(r => r.Raw.Select(f => (f.FieldIndex, f.Value))), again.Select(r => r.Raw.Select(f => (f.FieldIndex, f.Value))));
    }

    [Fact]
    public void ShippedMineralSpawns_AreReadOnly()
    {
        var minerals = LoadMinerals();
        Assert.Throws<NotSupportedException>(() => ((System.Collections.IList)minerals.Spawns).Add(null!));
    }

    [Fact]
    public void ShippedStation_HasTheOriginalRefineryRecipes()
    {
        var refinery = LoadStation().Refinery ?? throw new InvalidOperationException("The shipped station must carry the refinery.");
        Assert.Equal(new[] { ("2003", "2004"), ("2005", "2006"), ("2019", "2020") }, refinery.Recipes.Select(r => (r.InputItemId, r.OutputItemId)));
        Assert.Equal(new Vector2(10752 - 48, 624 - 48), new Vector2(refinery.X, refinery.Y)); // LIO row 13 minus the LVL offset
        Assert.Equal("Refinery A", refinery.Name);
        // ComputerProduct blocks of VEH id 400: Time 150/150/0 (x 10 ms), Quantity -1, PlayerItemNeededQuantity -1, Cost 0.
        Assert.Equal(new[] { 150, 150, 0 }, refinery.Recipes.Select(r => r.Time));
        Assert.All(refinery.Recipes, r => Assert.Equal((-1, -1, 0L), (r.OutputQuantity, r.InputQuantity, r.Cost)));
        Assert.Equal(TimeSpan.FromSeconds(1.5), refinery.Recipes[0].Duration);
        Assert.Equal(250, refinery.DockRadius); // CFG [Vehicle] ComputerProduceRadius
        // LIO row 14 'RefineryB' places the second refinery.
        var b = Assert.Single(LoadStation().Outposts, o => o.Service == SiteServices.Refine);
        Assert.Equal(("refinery_b", "Refinery B", 14, 250f), (b.StationId, b.Name, b.LioRow, b.DockRadius));
        Assert.Equal(new Vector2(29504 - 48, 29776 - 48), new Vector2(b.X, b.Y));
    }

    // ---- Simulation --------------------------------------------------------------------------------------------------

    [Fact]
    public void ShippedSpawns_TakeEachRuleFromItsOwnRawColumn()
    {
        using var document = System.Text.Json.JsonDocument.Parse(Data("minerals", "mineral_spawns.json"));
        foreach (var spawn in document.RootElement.GetProperty("spawns").EnumerateArray())
        {
            var raw = spawn.GetProperty("source").GetProperty("raw");
            int F(int index) => raw.GetProperty($"f{index}").GetInt32();
            Assert.Equal(F(21), spawn.GetProperty("quantity").GetInt32()); // HideQuantity, not f[18]
            Assert.Equal(F(18), spawn.GetProperty("maxInArea").GetInt32());
            Assert.Equal(F(19), spawn.GetProperty("maxInLevel").GetInt32());
            Assert.Equal(F(27), spawn.GetProperty("clumpQuantity").GetInt32());
            Assert.Equal(F(14), spawn.GetProperty("minPlayers").GetInt32());
            Assert.Equal(F(15), spawn.GetProperty("maxPlayers").GetInt32());
            Assert.Equal(F(10), spawn.GetProperty("initialCount").GetInt32());
            Assert.Equal(F(13), spawn.GetProperty("probability").GetInt32());
            Assert.Equal(F(11) * 6, spawn.GetProperty("attemptTicks").GetInt32()); // x100 ms at 60 Hz
            Assert.Equal(F(12) * 6, spawn.GetProperty("succeedTicks").GetInt32());
            Assert.Equal(F(20).ToString(System.Globalization.CultureInfo.InvariantCulture), spawn.GetProperty("itemId").GetString());
        }
    }

    [Fact]
    public void FreshSector_DropsOneClumpPerActiveSpawn_AndPlacementIsReproducible()
    {
        var a = World();
        var b = World();
        a.Tick(default);
        b.Tick(default);

        var piles = a.Collectibles.Where(p => p.Id.StartsWith(WorldSimulation.MineralPilePrefix, StringComparison.Ordinal)).ToArray();
        Assert.All(piles, p => Assert.Equal(1, p.Quantity));
        Assert.All(piles, p => Assert.Equal(a.TickNumber + 720 * 60, p.ExpiresAt));
        // The emulator's arena start: 3 x 15 Tellerium, 10 Krandazite, 3 x 15 Iron Ore. A drop that would land in an asteroid
        // uses up a try, so a clump whose box is mostly rock comes up short: Iron SpawnA's area sits on asteroid_12 in this
        // sector's (NEW) layout and usually drops nothing.
        Assert.InRange(piles.Count(p => p.ItemId == "2003"), 40, 45);
        Assert.InRange(piles.Count(p => p.ItemId == "2005"), 8, 10);
        Assert.InRange(piles.Count(p => p.ItemId == "2019"), 25, 45);
        foreach (var spawn in LoadMinerals().Spawns)
        {
            var mine = piles.Where(p => p.Id.StartsWith($"mineral:{spawn.Id}:", StringComparison.Ordinal)).ToArray();
            if (spawn.MinPlayers > 1) Assert.Empty(mine);
            else Assert.InRange(mine.Length, spawn.Id == "14" ? 0 : 1, spawn.ClumpQuantity);
            // A clump lands in its box around an anchor inside the area.
            Assert.All(mine, p => Assert.True(MathF.Abs(p.Position.X - spawn.X) <= spawn.Width / 2 + spawn.ClumpRadius / 2 + 0.01f
                && MathF.Abs(p.Position.Y - spawn.Y) <= spawn.Height / 2 + spawn.ClumpRadius / 2 + 0.01f));
            if (mine.Length > 1)
                Assert.True(mine.Max(p => p.Position.X) - mine.Min(p => p.Position.X) <= spawn.ClumpRadius + 0.01f);
        }
        Assert.Equal(piles.Select(p => p.Position), b.Collectibles.Where(p => p.Id.StartsWith("mineral:", StringComparison.Ordinal)).Select(p => p.Position));
        Assert.Equal(WorldStateHasher.Hash(a), WorldStateHasher.Hash(b));
        foreach (var pile in piles)
            Assert.All(a.Asteroids, rock => Assert.True(Vector2.Distance(rock.Position, pile.Position) >= rock.Radius + pile.Radius));
        var other = World(new MineralFieldCatalog(LoadMinerals().Spawns, 7));
        other.Tick(default);
        Assert.NotEqual(piles.Select(p => p.Position), other.Collectibles.Where(p => p.Id.StartsWith("mineral:", StringComparison.Ordinal)).Select(p => p.Position));
    }

    [Fact]
    public void ShippedField_NeverHoldsMoreThanTheSectorCaps_AndRefillsOnlyEmptyAreas()
    {
        var world = World(stationPiles: false);
        world.Tick(default);
        var field = LoadMinerals();
        // Nobody collects for a long time: drops expire after 12 minutes and each area refills once empty, never past the caps.
        for (var hour = 0; hour < 6; hour++)
        {
            world.ElapseWithoutTicking(3600 * WorldSimulation.TickRate);
            var piles = world.Collectibles.ToArray();
            Assert.True(piles.Count(p => p.ItemId == "2003") <= 100);
            Assert.True(piles.Count(p => p.ItemId == "2019") <= 100);
            Assert.True(piles.Count(p => p.ItemId == "2005") <= 50);
            foreach (var spawn in field.Spawns)
                Assert.True(piles.Count(p => p.Id.StartsWith($"mineral:{spawn.Id}:", StringComparison.Ordinal)) <= spawn.ClumpQuantity,
                    $"Spawn {spawn.Id} dropped a second clump while its area still held one.");
        }

        // With enough players the gated spawns run too, and the sector caps hold across all of them.
        var crowded = World(stationPiles: false);
        crowded.PlayersInSector = 100;
        crowded.RestorePlayer(new Vector2(1e6f, 1e6f), 0, crowded.Player.Hull);
        var krandaziteB = false;
        for (var tick = 0; tick < 4 * 3600 * WorldSimulation.TickRate; tick += 600)
        {
            crowded.ElapseWithoutTicking(600);
            krandaziteB |= crowded.Collectibles.Any(p => p.Id.StartsWith("mineral:84:", StringComparison.Ordinal)); // Krandazite B needs 60
            Assert.True(crowded.Collectibles.Count(p => p.ItemId == "2005") <= 50);
            // Tellerium G has no caps (-1) and is held back only by expiry. The capped spawns stop once the sector holds 100
            // units of Tellerium (G's included); a clump that starts just under the cap can overshoot it by at most 14.
            Assert.True(crowded.Collectibles.Count(p => p.ItemId == "2003" && !p.Id.StartsWith("mineral:85:", StringComparison.Ordinal)) <= 100 + 14);
        }
        Assert.True(krandaziteB, "Krandazite B (60 players) must drop in a crowded sector.");
    }

    [Fact]
    public void AMinedOutArea_RefillsOnItsNextAttempt_AndAFullOneWaits()
    {
        var world = World(new MineralFieldCatalog([Spawn()], 1), stationPiles: false);
        world.Tick(default); // tick 1: the initial event drops the pile at (0, -150)
        Assert.Equal("mineral:s:1", Assert.Single(world.Collectibles).Id);
        TestWorld.Tick(world, 100); // attempts on ticks 31, 61 and 91 fail: the area still holds the pile
        Assert.Equal("mineral:s:1", Assert.Single(world.Collectibles).Id);
        world.RestorePlayer(new Vector2(0, -150), 0, world.Player.Hull);
        world.Tick(default); // tick 102: picked up
        Assert.Equal((0, "mineral:s:1", "2003", 4), (world.Pickups[0].Sequence, world.Pickups[0].PileId, world.Pickups[0].ItemId, world.Pickups[0].Quantity));
        Assert.True(world.Pickups[0].IsMineral);
        world.RestorePlayer(new Vector2(500, 500), 0, world.Player.Hull);
        while (world.TickNumber < 120) world.Tick(default);
        Assert.Empty(world.Collectibles);
        world.Tick(default); // tick 121: the next attempt finds the area empty
        Assert.Equal("mineral:s:2", Assert.Single(world.Collectibles).Id);
    }

    [Fact]
    public void Drops_ExpireAfterTheirLife_AndThenTheAreaRefills()
    {
        var world = World(new MineralFieldCatalog([Spawn() with { ExpireTicks = 50 }], 1), stationPiles: false);
        world.RestorePlayer(new Vector2(500, 500), 0, world.Player.Hull);
        world.Tick(default);
        Assert.Equal(51, Assert.Single(world.Collectibles).ExpiresAt);
        TestWorld.Tick(world, 49);
        Assert.Single(world.Collectibles);
        world.Tick(default); // tick 51: gone
        Assert.Empty(world.Collectibles);
        TestWorld.Tick(world, 10); // tick 61: the next attempt drops a new one
        Assert.Equal("mineral:s:2", Assert.Single(world.Collectibles).Id);
    }

    [Fact]
    public void Attempt_FailsWithTooFewPlayers_OrAPlayerTooClose_OrTheSectorFull()
    {
        var gated = World(new MineralFieldCatalog([Spawn() with { MinPlayers = 40 }], 1), stationPiles: false);
        TestWorld.Tick(gated, 100);
        Assert.Empty(gated.Collectibles);
        gated.PlayersInSector = 40;
        TestWorld.Tick(gated, 30);
        Assert.Single(gated.Collectibles);

        var near = World(new MineralFieldCatalog([Spawn("near", 0, 0, minDistance: 10)], 1), stationPiles: false);
        TestWorld.Tick(near, 100);
        Assert.Empty(near.Collectibles); // the ship sits on it

        var capped = World(new MineralFieldCatalog([Spawn("a") with { MaxInLevel = 4 }, Spawn("b", 40, -150) with { MaxInLevel = 4 }], 1), stationPiles: false);
        capped.RestorePlayer(new Vector2(500, 500), 0, capped.Player.Hull);
        TestWorld.Tick(capped, 200);
        Assert.Equal("mineral:a:1", Assert.Single(capped.Collectibles).Id); // a's 4 units fill the sector cap, so b never drops
    }

    [Fact]
    public void ForWorld_SameSaltReplaysPlacement_AndADifferentSaltMovesIt()
    {
        static Vector2[] Placement(MineralFieldCatalog field)
        {
            var world = World(field, stationPiles: false);
            world.Tick(default);
            return world.Collectibles.Select(p => p.Position).ToArray();
        }
        var field = LoadMinerals();
        var salt = BitConverter.ToUInt64(new Guid(1, 0x534D, 0x4B45, 0, 0, 0, 0, 0, 0, 0, 0).ToByteArray(), 0);
        Assert.Equal(field.Seed ^ salt, field.ForWorld(salt).Seed);
        Assert.Equal(field.Spawns, field.ForWorld(salt).Spawns);
        Assert.Equal(Placement(field.ForWorld(salt)), Placement(field.ForWorld(salt)));
        Assert.NotEqual(Placement(field.ForWorld(salt)), Placement(field.ForWorld(salt + 1)));
    }

    [Fact]
    public void WorldWithoutMinerals_HashesAsBefore()
    {
        var plain = new WorldSimulation(TestWorld.ExternalCatalog());
        var empty = new WorldSimulation(TestWorld.ExternalCatalog(), minerals: null);
        plain.Tick(default);
        empty.Tick(default);
        Assert.Empty(plain.MineralSpawns);
        Assert.Equal(WorldStateHasher.Hash(plain), WorldStateHasher.Hash(empty));
    }

    [Fact]
    public void Catalog_RejectsBadSpawns_AndUnknownItems()
    {
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn() with { Quantity = 0 }], 1));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn(), Spawn()], 1));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn() with { PileRadius = 0 }], 1));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn() with { MaxInLevel = -2 }], 1));
        Assert.Throws<ArgumentException>(() => new MineralFieldCatalog([Spawn() with { ExpireTicks = -1 }], 1));
        Assert.Throws<ArgumentException>(() => World(new MineralFieldCatalog([Spawn() with { ItemId = "nope" }], 1)));
    }

    // ---- Rewards -----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task MinedPickup_IsSavedOnce_AcrossRetryAndReload()
    {
        var repo = new FaultyRepository(new InMemoryProfileRepository());
        var session = await OpenAsync(repo);
        var queue = new PickupCommitQueue();
        var pickup = new CargoPickup(0, "mineral:16:1", "2003", 40, 40);
        queue.Observe("sector-1", [pickup]);
        Assert.Equal(new Dictionary<string, int> { ["2003"] = 40 }, queue.HoldContents(session.Profile!.Inventory));

        // The save fails: the pickup stays queued, so the hold still holds it.
        repo.FailNextSave = true;
        var failed = await queue.CommitAsync(session);
        Assert.Equal(RejectionReason.PersistenceFailed, failed.Blocked);
        Assert.Equal(1, queue.Count);
        Assert.Empty(session.Profile!.Inventory);

        // The save succeeds but the acknowledgement is lost: after a reload the retry is a replay and leaves the queue.
        Assert.True((await session.ReloadAsync()).Succeeded);
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("sector-1", pickup)).Status);
        // Review R1-2: the reloaded profile already holds it, so the hold must not count the still-queued pickup twice.
        var savedIds = session.Profile!.AppliedTransactions.Select(t => t.TransactionId);
        Assert.Equal(new Dictionary<string, int> { ["2003"] = 40 }, queue.HoldContents(session.Profile.Inventory, savedIds));
        Assert.Equal(1, queue.Count);
        var replay = await queue.CommitAsync(session);
        Assert.Equal(pickup, Assert.Single(replay.Replayed));
        Assert.Null(replay.Blocked);
        Assert.Equal(0, queue.Count);
        Assert.Equal(40, session.Profile!.Inventory["2003"]);
        Assert.Equal(new Dictionary<string, int> { ["2003"] = 40 }, queue.HoldContents(session.Profile.Inventory));
        Assert.Single(session.Profile.Ledger, e => e.TransactionId == StationProfileSession.PickupTransactionId("sector-1", 0));
    }

    [Fact]
    public async Task Queue_SeesEachPickupOnce_AndHandsBackUnsavedOnesOnANewWorld()
    {
        var session = await OpenAsync();
        var queue = new PickupCommitQueue();
        var pickups = new List<CargoPickup> { new(0, "mineral:16:1", "2003", 5, 1) };
        queue.Observe("a", pickups);
        queue.Observe("a", pickups);
        Assert.Equal(1, queue.Count);
        pickups.Add(new CargoPickup(1, "pile_alloy_west", "2020", 12, 2));
        queue.Observe("a", pickups);
        var outcome = await queue.CommitAsync(session);
        Assert.Equal(2, outcome.Applied.Count);
        Assert.Equal((5, 12), (session.Profile!.Inventory["2003"], session.Profile.Inventory["2020"]));

        queue.Observe("a", [.. pickups, new CargoPickup(2, "mineral:16:2", "2003", 3, 9)]);
        var lost = queue.StartNewWorld();
        Assert.Equal(3, Assert.Single(lost).Quantity);
        queue.Observe("b", [new CargoPickup(0, "mineral:16:1", "2003", 2, 1)]); // a new world starts its sequence at 0 again
        Assert.False(Assert.Single((await queue.CommitAsync(session)).Applied).Sequence != 0);
        Assert.Equal(7, session.Profile!.Inventory["2003"]);
    }

    [Fact]
    public async Task ResetThatKeepsTheSector_StillSavesTheSamePileAgain()
    {
        // Review R1-1: a reset that keeps the sector instance builds a new world whose pickup sequence restarts at 0. The client
        // keys pickups on a per-world id, so collecting the same starting pile again is a new grant, not a replay.
        var session = await OpenAsync();
        var queue = new PickupCommitQueue();
        var first = new CargoPickup(0, "pile_wreckage_launch", "2008", 5, 30);
        queue.Observe("world-1", [first]);
        Assert.Single((await queue.CommitAsync(session)).Applied);
        queue.StartNewWorld();
        queue.Observe("world-2", [first]);
        var again = await queue.CommitAsync(session);
        Assert.Single(again.Applied);
        Assert.Empty(again.Replayed);
        Assert.Equal(10, session.Profile!.Inventory["2008"]);
        // The hazard the per-world id avoids: reusing an id makes the core report the pickup as already saved.
        Assert.True((await session.GrantPickupAsync("world-1", first)).IsReplay);
    }

    [Fact]
    public async Task Queue_DropsAPickupTheHoldCanNeverTake()
    {
        var session = await OpenAsync();
        var queue = new PickupCommitQueue();
        queue.Observe("a", [new CargoPickup(0, "mineral:27:1", "2005", 26, 1)]); // 26 x 100,000 > 2,500,000 (the Asp StopWeight)
        var outcome = await queue.CommitAsync(session);
        Assert.Equal(RejectionReason.CargoCapacityExceeded, Assert.Single(outcome.Refused).Reason);
        Assert.Equal(0, queue.Count);
        Assert.Empty(session.Profile!.Inventory);
    }

    // ---- Refinery (RT-F044) -----------------------------------------------------------------------------------------

    /// <summary>A clock the test moves by hand, so refining times are checked without waiting.</summary>
    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 11, 16, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }

    private static async Task<StationProfileSession> OpenTimedAsync(ManualClock clock, IProfileRepository? repo = null)
    {
        var session = new StationProfileSession(repo ?? new InMemoryProfileRepository(), LoadStation(), "starter_interceptor", TestCargo.Capacity, time: clock);
        Assert.True((await session.OpenOrCreateAsync(Profile)).Succeeded);
        return session;
    }

    [Fact]
    public async Task Refine_TurnsEveryUnitHeldIntoTheRefinedGood_AfterTheOriginalTime_OnlyAtARefinery()
    {
        var clock = new ManualClock();
        var session = await OpenTimedAsync(clock);
        var refinery = session.Station.Refinery!;
        var recipe = refinery.Recipes.Single(r => r.InputItemId == "2003");
        Assert.Equal(TransactionStatus.Applied, (await session.GrantPickupAsync("a", new CargoPickup(0, "mineral:16:1", "2003", 40, 1))).Status);

        Assert.Equal(RejectionReason.StationAccessDenied, session.OrderRefine(recipe.Id, session.Station.X, session.Station.Y));
        Assert.True(session.IsDockedAtRefinery(refinery.X, refinery.Y));
        Assert.False(session.IsDocked(refinery.X, refinery.Y));
        Assert.Equal(RejectionReason.NotForSale, session.OrderRefine("no_such_recipe", refinery.X, refinery.Y));
        Assert.Equal(RejectionReason.InsufficientInventory, session.OrderRefine(refinery.Recipes.Single(r => r.InputItemId == "2005").Id, refinery.X, refinery.Y));
        // CFG ComputerProduceRadius=250: an order is taken 249 pixels away, not 251.
        Assert.False(session.IsDockedAtRefinery(refinery.X + 251, refinery.Y));
        var wallet = session.Profile!.Wallet;

        Assert.Equal(RejectionReason.None, session.OrderRefine(recipe.Id, refinery.X + 249, refinery.Y));
        var order = Assert.Single(session.RefineOrders);
        Assert.Equal(40, order.Quantity); // PlayerItemNeededQuantity -1: every unit held
        Assert.False(session.RefineOrderDue);
        Assert.Null(await session.DeliverRefinedAsync());
        Assert.Equal(40, session.Profile!.Inventory["2003"]); // nothing changes until the order is delivered

        clock.Advance(TimeSpan.FromMilliseconds(1499)); // Time 150 x 10 ms
        Assert.False(session.RefineOrderDue);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(session.RefineOrderDue);
        var (delivered, refined) = (await session.DeliverRefinedAsync())!.Value;
        Assert.Same(order, delivered);
        Assert.Equal(TransactionStatus.Applied, refined.Status);
        Assert.Equal(new Dictionary<string, int> { ["2003"] = -40, ["2004"] = 40 }, refined.ItemDeltas);
        Assert.False(session.Profile!.Inventory.ContainsKey("2003"));
        Assert.Equal(40, session.Profile.Inventory["2004"]);
        Assert.Equal(wallet, session.Profile.Wallet); // Cost 0
        Assert.Empty(session.RefineOrders);

        // Refined Tellerium then trades at a Trading Post at the original recipe value.
        var trade = session.Station.Trades.Single(t => t.InputItemId == "2004");
        var post = session.Station.SitesOffering(SiteServices.Trade)[0];
        Assert.Equal(TransactionStatus.Applied, (await session.SellAsync("2004", 40, post.X, post.Y)).Status);
        Assert.Equal(wallet + 40 * trade.CreditsPerUnit, session.Profile!.Wallet);
    }

    [Fact]
    public async Task Refinery_TakesOneTimedOrderAtATime_ButIronOreIsRefinedAtOnce()
    {
        var clock = new ManualClock();
        var session = await OpenTimedAsync(clock);
        var refinery = session.Station.Refinery!;
        string Id(string input) => refinery.Recipes.Single(r => r.InputItemId == input).Id;
        await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2003", 3, 1));
        await session.GrantPickupAsync("b", new CargoPickup(1, "p:2", "2005", 2, 1));
        await session.GrantPickupAsync("c", new CargoPickup(2, "p:3", "2019", 4, 1));

        Assert.Equal(RejectionReason.None, session.OrderRefine(Id("2003"), refinery.X, refinery.Y));
        // CFG ComputerProduceInParallel=0: "Unable to produce - object is busy."
        Assert.Equal(RejectionReason.SiteBusy, session.OrderRefine(Id("2005"), refinery.X, refinery.Y));
        Assert.Equal(RejectionReason.SiteBusy, session.OrderRefine(Id("2003"), refinery.X, refinery.Y));
        // Refine Iron Ore has Time 0, so the emulator produces it at once even while the line is busy.
        var alloy = await session.RefineNowAsync(Id("2019"), refinery.X, refinery.Y);
        Assert.Equal(TransactionStatus.Applied, alloy.Status);
        Assert.Equal(4, session.Profile!.Inventory["2020"]);
        Assert.Equal(3, session.Profile.Inventory["2003"]);

        clock.Advance(TimeSpan.FromSeconds(1.5));
        Assert.Equal(TransactionStatus.Applied, (await session.DeliverRefinedAsync())!.Value.Result.Status);
        Assert.Equal(RejectionReason.None, session.OrderRefine(Id("2005"), refinery.X, refinery.Y));
        Assert.Equal(RejectionReason.SiteBusy, (await session.RefineNowAsync(Id("2005"), refinery.X, refinery.Y)).Reason);
        clock.Advance(TimeSpan.FromSeconds(1.5));
        await session.DeliverRefinedAsync();
        Assert.Equal(new Dictionary<string, int> { ["2004"] = 3, ["2006"] = 2, ["2020"] = 4 }, session.Profile!.Inventory.ToDictionary());
    }

    [Fact]
    public async Task BothOriginalRefineries_RefineTheSameRecipes()
    {
        var clock = new ManualClock();
        var session = await OpenTimedAsync(clock);
        var b = Assert.Single(session.Station.SitesOffering(SiteServices.Refine), s => s.StationId != session.Station.Refinery!.StationId);
        Assert.True(session.IsDockedAtRefinery(b.X, b.Y));
        await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2019", 5, 1));
        Assert.Equal(TransactionStatus.Applied, (await session.RefineNowAsync(session.Station.Refinery!.Recipes[2].Id, b.X, b.Y)).Status);
        Assert.Equal(5, session.Profile!.Inventory["2020"]);
    }

    [Fact]
    public async Task Refine_StillWorks_ForASaveOverTheHoldCap()
    {
        // A save made under the old 4,000,000 cap: 60 Tellerium (60 x 50,000 = 3,000,000) is over the Asp's 2,500,000 StopWeight.
        var repo = new InMemoryProfileRepository();
        var old = new StationProfileSession(repo, LoadStation(), "starter_interceptor", 4_000_000);
        Assert.True((await old.OpenOrCreateAsync(Profile)).Succeeded);
        // Seed an over-cap save directly: the category cap (50) now refuses a 60-unit grant, as before the weight cap did.
        var seeded = (await repo.LoadAsync(Profile)).Profile! with { Revision = 1, Inventory = System.Collections.Immutable.ImmutableSortedDictionary.Create<string, int>(StringComparer.Ordinal).Add("2003", 60) };
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.SaveAsync(seeded, 0)).Status);

        var clock = new ManualClock();
        var session = await OpenTimedAsync(clock, repo);
        var refinery = session.Station.Refinery!;
        var recipe = refinery.Recipes.Single(r => r.InputItemId == "2003");
        Assert.True(session.Cargo.WeightOf(session.Profile!.Inventory) > session.Cargo.Capacity);

        // Refining makes the hold lighter, so it is allowed although the hold starts over the cap.
        Assert.Equal(RejectionReason.None, session.OrderRefine(recipe.Id, refinery.X, refinery.Y));
        clock.Advance(recipe.Duration);
        Assert.Equal(TransactionStatus.Applied, (await session.DeliverRefinedAsync())!.Value.Result.Status);
        Assert.Equal(60, session.Profile!.Inventory["2004"]);
        Assert.False(session.Profile.Inventory.ContainsKey("2003"));
    }

    [Fact]
    public async Task OverCapSave_CannotGetHeavier()
    {
        var repo = new InMemoryProfileRepository();
        var old = new StationProfileSession(repo, LoadStation(), "starter_interceptor", 4_000_000);
        Assert.True((await old.OpenOrCreateAsync(Profile)).Succeeded);
        var seeded = (await repo.LoadAsync(Profile)).Profile! with { Revision = 1, Inventory = System.Collections.Immutable.ImmutableSortedDictionary.Create<string, int>(StringComparer.Ordinal).Add("2003", 60) };
        Assert.Equal(ProfileSaveStatus.Saved, (await repo.SaveAsync(seeded, 0)).Status);

        var session = await OpenAsync(repo);
        var before = session.Profile!;
        var pickup = await session.GrantPickupAsync("new", new CargoPickup(0, "mineral:16:2", "2003", 1, 1));
        Assert.Equal(RejectionReason.CargoCapacityExceeded, pickup.Reason);
        Assert.Equal(before.Inventory.ToArray(), session.Profile!.Inventory.ToArray());
    }

    [Fact]
    public async Task RefineTransaction_SurvivesSaveAndReload_AtSchema4()
    {
        var repo = new InMemoryProfileRepository();
        var session = await OpenAsync(repo);
        var refinery = session.Station.Refinery!;
        await session.GrantPickupAsync("a", new CargoPickup(0, "mineral:14:1", "2019", 10, 1));
        Assert.Equal(TransactionStatus.Applied, (await session.RefineNowAsync(refinery.Recipes[2].Id, refinery.X, refinery.Y)).Status);

        var reopened = await OpenAsync(repo);
        Assert.True(PlayerProfile.CurrentSchemaVersion >= 4);
        Assert.Equal(10, reopened.Profile!.Inventory["2020"]);
        Assert.Contains(reopened.Profile.AppliedTransactions, t => t.Kind == TransactionKind.Refine);
        var bytes = ProfileSerializer.Serialize(reopened.Profile);
        Assert.Equal(TransactionKind.Refine, ProfileSerializer.Decode(bytes, ProfileSchemaMigrations.BuiltIn).Profile!.AppliedTransactions.Last().Kind);
    }

    [Fact]
    public async Task AnOrderLostBeforeDelivery_ChangesNothing()
    {
        // A relaunch drops orders that were not delivered: the ore stays in the hold and nothing is refined.
        var repo = new InMemoryProfileRepository();
        var clock = new ManualClock();
        var session = await OpenTimedAsync(clock, repo);
        var refinery = session.Station.Refinery!;
        await session.GrantPickupAsync("a", new CargoPickup(0, "p:1", "2003", 7, 1));
        Assert.Equal(RejectionReason.None, session.OrderRefine(refinery.Recipes[0].Id, refinery.X, refinery.Y));

        var relaunched = await OpenTimedAsync(clock, repo);
        clock.Advance(TimeSpan.FromSeconds(5));
        Assert.Empty(relaunched.RefineOrders);
        Assert.Null(await relaunched.DeliverRefinedAsync());
        Assert.Equal(new Dictionary<string, int> { ["2003"] = 7 }, relaunched.Profile!.Inventory.ToDictionary());
    }

    [Fact]
    public void Station_RejectsARefineryRecipeForAnUnknownGood()
    {
        const string json = """
            { "stationId": "s", "name": "S", "dockRadius": 5, "goods": [ { "id": "a", "name": "A", "unitWeight": 1 } ],
              "refinery": { "stationId": "r", "name": "R", "x": 0, "y": 0, "dockRadius": 5,
                "recipes": [ { "id": "x", "name": "X", "inputItemId": "a", "outputItemId": "b", "time": 0 } ] } }
            """;
        Assert.Throws<InvalidDataException>(() => StationDefinition.FromJson(json));
    }

    [Theory]
    [InlineData("\"inputQuantity\": 2")]
    [InlineData("\"outputQuantity\": 3")]
    [InlineData("\"cost\": 10")]
    [InlineData("\"time\": -1")]
    public void Station_RejectsARefineryRecipeTheCoreCannotRefine(string field)
    {
        var json = """
            { "stationId": "s", "name": "S", "dockRadius": 5,
              "goods": [ { "id": "a", "name": "A", "unitWeight": 2 }, { "id": "b", "name": "B", "unitWeight": 1 } ],
              "refinery": { "stationId": "r", "name": "R", "x": 100, "y": 0, "dockRadius": 5,
                "recipes": [ { "id": "x", "name": "X", "inputItemId": "a", "outputItemId": "b", FIELD } ] } }
            """.Replace("FIELD", field);
        Assert.Throws<InvalidDataException>(() => StationDefinition.FromJson(json));
    }
    /// <summary>Fails the next save once, as if the disk refused it.</summary>
    private sealed class FaultyRepository(IProfileRepository inner) : IProfileRepository
    {
        public bool FailNextSave { get; set; }
        public Task<ProfileLoadResult> LoadAsync(string profileId, CancellationToken ct = default) => inner.LoadAsync(profileId, ct);
        public Task<ProfileSaveResult> CreateAsync(PlayerProfile profile, CancellationToken ct = default) => inner.CreateAsync(profile, ct);
        public Task<ProfileSaveResult> SaveAsync(PlayerProfile profile, long expectedRevision, CancellationToken ct = default)
        {
            if (!FailNextSave) return inner.SaveAsync(profile, expectedRevision, ct);
            FailNextSave = false;
            throw new IOException("Simulated save failure.");
        }
    }
}
