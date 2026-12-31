using System.Text;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F292: Cold Harbor SpawnA (LIO/Rogue.lio row 6) — pinned warp record, group 0 / team 0,
/// CFG InitialEntry and entry/kill events, and the committed sector's first spawn.
/// </summary>
public sealed class RtF292ColdHarborSpawnTests
{
    private const string ColdHarborLine =
        "4,v23,1,\"Cold Harbor SpawnA\",1936,1776,300,250,0,-3,  0,500,0,500,0, 2,0,\"\"";
    private const string NorthernCrossALine =
        "4,v23,5,\"Northern CrossA\",26176,2976,100,80,0,-3,  0,500,0,500,0, 2,1,\"\"";
    private const string HyperBuoyLine =
        "4,v23,8,\"HyperBuoyWarp\",0,0,250,250,10,-3,  0,500,0,500,10, 0,0,\"\"";
    private const string RandomHyperLine =
        "4,v23,56,\"RandomHyperJump\",16576,14608,15000,15000,0,-3,  0,500,0,500,9, 0,0,\"\"";
    private const string CassandraALine =
        "4,v23,58,\"CassandraA\",25888,21376,350,300,0,-3,  0,500,0,500,0, 2,2,\"\"";
    private const string HideLine = "5,v23,99,\"HideProbe\",10,20,30,40,0,-3";

    private static readonly OriginalWarpField ExpectedRowSix =
        new(6, 1, "Cold Harbor SpawnA", 1936, 1776, 300, 250, 0, -3, 0, 500, 0, 500, 0,
            OriginalWarpMode.SpecificTeam, 0, "");

    private static IReadOnlyList<OriginalLioObject> Parse(string text) =>
        OriginalLio.FromRecords(RawRecordReader.Parse(text, "synthetic.lio"));

    private static OriginalLioObject ParseSingle(string line) => Parse(line).Single();

    private static string Data(params string[] parts) =>
        File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    [RequiresOriginalAssetsFact]
    public void PinnedLoad_RowSix_MatchesRawLineExactly()
    {
        var row = OriginalWarpField.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 6);
        Assert.Equal(ExpectedRowSix, row);
    }

    [RequiresOriginalAssetsFact]
    public void GroupZero_TeamZero_IsRowSixOnly()
    {
        var groups = OriginalWarpGroup.Group(OriginalWarpField.LoadRogue(OriginalAssets.Root!));
        var group0 = groups.Single(g => g.Id == 0).Fields;
        Assert.Contains(group0, f => f.Row == 6);
        var byTeam = group0
            .Where(f => f.Mode == OriginalWarpMode.SpecificTeam)
            .GroupBy(f => f.ModeParameter)
            .ToDictionary(g => g.Key, g => g.Select(f => f.Row).ToArray());
        Assert.Equal(new[] { 6 }, byTeam[0]);
    }

    [RequiresOriginalAssetsFact]
    public void RogueCfg_InitialEntry_IsGroupZero()
    {
        var cfg = OriginalCfg.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(0, cfg.Section("WarpGroup").Int("InitialEntry"));
    }

    [RequiresOriginalAssetsFact]
    public void RogueCfg_EntryAndKillEvents_UseGroupZero()
    {
        var events = OriginalCfg.LoadRogue(OriginalAssets.Root!).Section("Event");
        foreach (var key in new[] { "JoinTeam", "KilledByEnemy", "KilledByTeam" })
        {
            var value = events.Find(key);
            Assert.NotNull(value);
            Assert.Contains("warp=0", value!.Value, StringComparison.Ordinal);
            Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(value.Value));
        }
    }

    [RequiresOriginalAssetsFact]
    public void CommittedSector_FirstSpawnIsRowSix_AndTeamSpawnsMatch()
    {
        var practice = GameCatalog.FromJson(
            Data("ships", "starter_interceptor.json"),
            Data("weapons", "plasma_cannon.json"),
            Data("sectors", "first_contact.json")).Sector;
        var map = SectorMap.FromJson(Data("sectors", "rogue_map.json"));

        var (_, spawns) = OriginalMapBuilder.BuildSector(OriginalAssets.Root!, practice, map);

        Assert.Equal(
            (6, "Cold Harbor SpawnA", 1936, 1776, 300, 250, 0, 2, 0),
            (spawns[0].LioRow, spawns[0].Name, spawns[0].X, spawns[0].Y, spawns[0].Width, spawns[0].Height,
                spawns[0].WarpGroup, spawns[0].WarpMode, spawns[0].WarpModeParameter));
        Assert.Equal(new[] { (0, 6), (1, 7), (2, 29), (3, 30) },
            spawns.Select(s => (s.WarpModeParameter, s.LioRow)));
    }

    [RequiresOriginalAssetsFact]
    public void SyntheticParse_FirstSixLines_YieldsRowSix()
    {
        var path = Path.Combine(OriginalAssets.Root!, "LIO", "Rogue.lio");
        var firstSix = File.ReadAllLines(path).Take(6).ToArray();
        Assert.Equal(6, firstSix.Length);
        var objects = OriginalLio.Parse(Encoding.Latin1.GetBytes(string.Join("\r\n", firstSix)), "LIO/Rogue.lio");

        Assert.Equal(6, objects.Count);
        var warps = OriginalWarpField.FromLio(objects);
        Assert.Single(warps);
        Assert.Equal(ExpectedRowSix, warps[0]);
    }

    [Fact]
    public void FromLio_MixedWarpAndHideRows_KeepsWarpRowsInFileOrder()
    {
        var objects = Parse(string.Join("\r\n", ColdHarborLine, HideLine, NorthernCrossALine));
        Assert.Equal(3, objects.Count);
        var rawLinesBefore = objects.Select(o => o.Record.RawLine).ToArray();

        var warps = OriginalWarpField.FromLio(objects);

        Assert.Equal(new[] { 1, 5 }, warps.Select(w => w.Id));
        Assert.Equal(new[] { "Cold Harbor SpawnA", "Northern CrossA" }, warps.Select(w => w.Name));
        Assert.Equal(new[] { 1, 3 }, warps.Select(w => w.Row));
        Assert.Equal(rawLinesBefore, objects.Select(o => o.Record.RawLine));
    }

    [Fact]
    public void From_NonWarpRow_Throws()
    {
        var hide = ParseSingle(HideLine);
        var rawLineBefore = hide.Record.RawLine;
        var fieldCountBefore = hide.Record.FieldCount;

        var ex = Assert.Throws<OriginalDataException>(() => OriginalWarpField.From(hide));

        Assert.Equal(typeof(OriginalDataException), ex.GetType());
        Assert.Equal(rawLineBefore, hide.Record.RawLine);
        Assert.Equal(fieldCountBefore, hide.Record.FieldCount);
        Assert.Equal(OriginalLioKind.Hide, hide.Kind);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(-1)]
    public void From_UnknownMode_Throws(int mode)
    {
        var line = $"4,v23,42,\"UnknownModeProbe\",10,20,30,40,0,-3,  0,500,0,500,0, {mode},0,\"\"";
        var probe = ParseSingle(line);
        var rawLineBefore = probe.Record.RawLine;

        var ex = Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.From(probe));

        Assert.Contains("unknown warp mode", ex.Message, StringComparison.Ordinal);
        Assert.Equal(rawLineBefore, probe.Record.RawLine);
    }

    [Fact]
    public void From_WrongFieldCount_Throws()
    {
        var truncated = ColdHarborLine[..^4]; // drop the trailing ,""
        Assert.Equal(17, ParseSingle(truncated).Record.FieldCount);
        var probe = ParseSingle(truncated);
        var rawLineBefore = probe.Record.RawLine;

        var ex = Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.From(probe));

        Assert.Contains("17 fields", ex.Message, StringComparison.Ordinal);
        Assert.Contains("expected 18", ex.Message, StringComparison.Ordinal);
        Assert.Equal(rawLineBefore, probe.Record.RawLine);
    }

    [Fact]
    public void FromLio_ReturnedList_IsSnapshotOfCallerList()
    {
        var source = Parse(string.Join("\r\n", ColdHarborLine, NorthernCrossALine)).ToList();
        var returned = OriginalWarpField.FromLio(source);
        Assert.Equal(new[] { 1, 5 }, returned.Select(w => w.Id));

        source.Clear();
        source.Add(ParseSingle(HyperBuoyLine));

        Assert.Equal(2, returned.Count);
        Assert.Equal(new[] { 1, 5 }, returned.Select(w => w.Id));
        Assert.Equal(new[] { "Cold Harbor SpawnA", "Northern CrossA" }, returned.Select(w => w.Name));
    }

    [Fact]
    public void LoadRogue_MissingAssetsRoot_Throws()
    {
        var ex = Assert.Throws<AssetIntegrityException>(
            () => OriginalWarpField.LoadRogue(Path.Combine(Path.GetTempPath(), "rt-f292-missing-assets")));

        Assert.Equal(AssetIntegrityFailure.Missing, ex.Failure);
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogue_Twice_ReturnsEqualSequences()
    {
        var first = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        var firstCount = first.Count;
        var second = OriginalWarpField.LoadRogue(OriginalAssets.Root!);

        Assert.Equal(first, second);
        Assert.Equal(firstCount, first.Count);
        Assert.Single(first, r => r.Row == 6);
        Assert.Single(second, r => r.Row == 6);
        Assert.Equal(ExpectedRowSix, first.Single(r => r.Row == 6));
    }

    [Fact]
    public void Group_OrdersByGroupId_PreservingRowOrder()
    {
        var fields = OriginalWarpField.FromLio(Parse(string.Join("\r\n",
            HyperBuoyLine, ColdHarborLine, CassandraALine, RandomHyperLine)));
        Assert.Equal(new[] { 1, 2, 3, 4 }, fields.Select(f => f.Row));

        var groups = OriginalWarpGroup.Group(fields);

        Assert.Equal(new[] { 0, 9, 10 }, groups.Select(g => g.Id));
        var group0 = groups.Single(g => g.Id == 0).Fields;
        Assert.Equal(new[] { 1, 58 }, group0.Select(f => f.Id));
        Assert.Equal(new[] { 2, 3 }, group0.Select(f => f.Row));
        Assert.Equal(new[] { "Cold Harbor SpawnA", "CassandraA" }, group0.Select(f => f.Name));
        Assert.Equal(new[] { 56 }, groups.Single(g => g.Id == 9).Fields.Select(f => f.Id));
        Assert.Equal(new[] { 8 }, groups.Single(g => g.Id == 10).Fields.Select(f => f.Id));
    }

    [Fact]
    public void GroupOfEvent_FirstParseableWarpWins_NoWarpIsNull()
    {
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent("warp=abc,warp=0"));
        Assert.Equal(9, OriginalWarpGroup.GroupOfEvent("warp=9,warp=0"));
        Assert.Null(OriginalWarpGroup.GroupOfEvent("setenergy=10000"));
    }

    [Fact]
    public void FromLio_DuplicateIds_ArePreservedInFileOrder()
    {
        var duplicate = ColdHarborLine.Replace("Cold Harbor SpawnA", "Cold Harbor Duplicate")
            .Replace("1936,1776", "2000,1800");
        var warps = OriginalWarpField.FromLio(Parse(string.Join("\r\n", ColdHarborLine, duplicate)));

        Assert.Equal(2, warps.Count);
        Assert.Equal(new[] { 1, 1 }, warps.Select(w => w.Id));
        Assert.Equal(new[] { 1, 2 }, warps.Select(w => w.Row));
        Assert.Equal(new[] { "Cold Harbor SpawnA", "Cold Harbor Duplicate" }, warps.Select(w => w.Name));
    }
}
