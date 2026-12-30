using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

public sealed class RtF292ColdHarborSpawnTests
{
    private const string Row1 = "9,v23,2,\"Planets - Jupiter\",7824,5504,0,0,0,-3,    35,35,1,Planets,jupiter,0,0,0,0,0,0";
    private const string Row2 = "9,v23,31,\"Planets - Mars\",7408,10848,0,0,0,-3,    35,35,1,Planets,mars,0,0,0,0,-5,0";
    private const string Row3 = "9,v23,32,\"LNebula2\",12077,8726,0,0,0,-3,    30,30,1,BackgroundSprites,Lnebula2,0,0,0,0,-20,0";
    private const string Row4 = "9,v23,33,\"Planets - Moon1\",15376,5056,0,0,0,-3,    35,35,1,Planets,moon1,0,0,0,0,-2,0";
    private const string Row5 = "9,v23,34,\"Planets - Moon0\",8688,7168,0,0,0,-3,    40,40,1,Planets,moon0,0,0,0,0,-7,0";
    private const string Row6 = "4,v23,1,\"Cold Harbor SpawnA\",1936,1776,300,250,0,-3,  0,500,0,500,0, 2,0,\"\"";
    private const string Row7 = "4,v23,5,\"Northern CrossA\",26176,2976,100,80,0,-3,  0,500,0,500,0, 2,1,\"\"";
    private const string Row10 = "4,v23,6,\"HyperBuoyWarp\",0,0,250,250,10,-3,  0,500,0,500,10, 0,0,\"\"";
    private const string Row13Hide = "5,v23,11,\"RefineryA\",10752,624,0,0,0,-3,     1,0,0,0, 0,500,0,99999, 1,-1,-400, 0,0,,0,-1, 0,0";
    private const string Row27 = "4,v23,56,\"RandomHyperJump\",16576,14608,15000,15000,0,-3,  0,500,0,500,9, 0,0,\"\"";
    private const string Row29 = "4,v23,58,\"CassandraA\",25888,21376,350,300,0,-3,  0,500,0,500,0, 2,2,\"\"";

    private static readonly OriginalWarpField ExpectedRow6 =
        new(6, 1, "Cold Harbor SpawnA", 1936, 1776, 300, 250, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 0, "");

    private static IReadOnlyList<OriginalLioObject> Parse(params string[] lines) =>
        OriginalLio.FromRecords(RawRecordReader.Parse(string.Join("\r\n", lines), "Synthetic.lio"));

    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    [RequiresOriginalAssetsFact]
    public void PinnedLoad_RowSix_MatchesRawLineExactly()
    {
        var row = OriginalWarpField.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 6);
        Assert.Equal(ExpectedRow6, row);
    }

    [RequiresOriginalAssetsFact]
    public void GroupZero_TeamZero_IsRowSixOnly()
    {
        var groups = OriginalWarpGroup.Group(OriginalWarpField.LoadRogue(OriginalAssets.Root!));
        var group0 = groups.Single(g => g.Id == 0);
        Assert.Contains(group0.Fields, f => f.Row == 6);
        var teamZero = group0.Fields
            .Where(f => f.Mode == OriginalWarpMode.SpecificTeam && f.ModeParameter == 0)
            .Select(f => f.Row).ToArray();
        Assert.Equal(new[] { 6 }, teamZero);
    }

    [RequiresOriginalAssetsFact]
    public void RogueCfg_InitialEntry_IsGroupZero()
    {
        Assert.Equal(0, OriginalCfg.LoadRogue(OriginalAssets.Root!).Section("WarpGroup").Int("InitialEntry"));
    }

    [RequiresOriginalAssetsFact]
    public void RogueCfg_EntryAndKillEvents_UseGroupZero()
    {
        var events = OriginalCfg.LoadRogue(OriginalAssets.Root!).Section("Event");
        foreach (var key in new[] { "JoinTeam", "KilledByEnemy", "KilledByTeam" })
        {
            var value = events.Find(key)?.Value ?? throw new InvalidOperationException($"CFG [Event] has no {key}.");
            Assert.Contains("warp=0", value);
            Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(value));
        }
    }

    [RequiresOriginalAssetsFact]
    public void CommittedSector_FirstSpawnIsRowSix_AndTeamSpawnsMatch()
    {
        var practice = GameCatalog.FromJson(
            Data("ships", "starter_interceptor.json"), Data("weapons", "plasma_cannon.json"), Data("sectors", "first_contact.json")).Sector;
        var map = SectorMap.FromJson(Data("sectors", "rogue_map.json"));
        var (_, spawns) = OriginalMapBuilder.BuildSector(OriginalAssets.Root!, practice, map);
        var first = spawns[0];
        Assert.Equal((6, "Cold Harbor SpawnA", 1936, 1776, 300, 250, 0, 2, 0),
            (first.LioRow, first.Name, first.X, first.Y, first.Width, first.Height, first.WarpGroup, first.WarpMode, first.WarpModeParameter));
        Assert.Equal(new[] { (0, 6), (1, 7), (2, 29), (3, 30) }, spawns.Select(s => (s.WarpModeParameter, s.LioRow)));
    }

    [Fact]
    public void SyntheticParse_FirstSixLines_YieldsRowSix()
    {
        var rows = OriginalLio.FromRecords(RawRecordReader.Parse(
            string.Join("\r\n", Row1, Row2, Row3, Row4, Row5, Row6), "Synthetic.lio"));
        var warps = OriginalWarpField.FromLio(rows);
        Assert.Single(warps);
        Assert.Equal(ExpectedRow6, warps[0]);
    }

    [Fact]
    public void FromLio_MixedWarpAndHideRows_KeepsWarpRowsInFileOrder()
    {
        var rows = Parse(Row6, Row13Hide, Row7);
        var before = rows.Select(r => (r.Row, r.Kind, r.Id, r.Name)).ToArray();
        var warps = OriginalWarpField.FromLio(rows);
        Assert.Equal(new[] { 1, 5 }, warps.Select(w => w.Id));
        Assert.Equal(new[] { "Cold Harbor SpawnA", "Northern CrossA" }, warps.Select(w => w.Name));
        Assert.Equal(new[] { 1, 3 }, warps.Select(w => w.Row));
        Assert.Equal(before, rows.Select(r => (r.Row, r.Kind, r.Id, r.Name)));
    }

    [Fact]
    public void From_NonWarpRow_Throws()
    {
        var hide = Parse(Row13Hide).Single();
        Assert.Throws<OriginalDataException>(() => OriginalWarpField.From(hide));
        Assert.Equal((1, OriginalLioKind.Hide, 11, "RefineryA"), (hide.Row, hide.Kind, hide.Id, hide.Name));
    }

    [Fact]
    public void From_UnknownMode_Throws()
    {
        foreach (var mode in new[] { "5", "-1" })
        {
            var row = Parse(Row6.Replace(" 2,0,\"\"", $" {mode},0,\"\"")).Single();
            Assert.Equal(1, row.Row);
            Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.From(row));
            Assert.Equal((1, 1, "Cold Harbor SpawnA"), (row.Row, row.Id, row.Name));
        }
    }

    [Fact]
    public void From_WrongFieldCount_Throws()
    {
        var truncated = Row6[..^3]; // drops ,""
        var row = Parse(truncated).Single();
        Assert.Equal(17, row.Record.FieldCount);
        var ex = Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.From(row));
        Assert.Contains("expected 18", ex.Message);
        Assert.Equal((1, 1, "Cold Harbor SpawnA"), (row.Row, row.Id, row.Name));
    }

    [Fact]
    public void FromLio_ReturnedList_IsSnapshotOfCallerList()
    {
        var rows = new List<OriginalLioObject>(Parse(Row6, Row7));
        var result = OriginalWarpField.FromLio(rows);
        rows.Clear();
        rows.Add(Parse(Row29).Single());
        Assert.Equal(new[] { 1, 5 }, result.Select(w => w.Id));
        Assert.Equal(new[] { 1, 2 }, result.Select(w => w.Row));
    }

    [Fact]
    public void LoadRogue_MissingAssetsRoot_Throws()
    {
        var ex = Assert.Throws<AssetIntegrityException>(() =>
            OriginalWarpField.LoadRogue(Path.Combine(Path.GetTempPath(), "rt-f292-missing-assets")));
        Assert.Equal(AssetIntegrityFailure.Missing, ex.Failure);
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogue_Twice_ReturnsEqualSequences()
    {
        var first = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        var second = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(first, second);
        Assert.Equal(1, first.Count(r => r.Row == 6));
        Assert.Equal(1, second.Count(r => r.Row == 6));
        Assert.Equal(ExpectedRow6, first.Single(r => r.Row == 6));
        Assert.Equal(ExpectedRow6, second.Single(r => r.Row == 6));
    }

    [Fact]
    public void Group_OrdersByGroupId_PreservingRowOrder()
    {
        var fields = Parse(Row10, Row6, Row29, Row27).Select(OriginalWarpField.From).ToArray();
        Assert.Equal(new[] { 1, 2, 3, 4 }, fields.Select(f => f.Row));
        var groups = OriginalWarpGroup.Group(fields);
        Assert.Equal(new[] { 0, 9, 10 }, groups.Select(g => g.Id));
        var group0 = groups.Single(g => g.Id == 0);
        Assert.Equal(new[] { 1, 58 }, group0.Fields.Select(f => f.Id));
        Assert.Equal(new[] { 2, 3 }, group0.Fields.Select(f => f.Row));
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
        var duplicate = "4,v23,1,\"Duplicate Spawn\",2000,1800,300,250,0,-3,  0,500,0,500,0, 2,0,\"\"";
        var warps = OriginalWarpField.FromLio(Parse(Row6, duplicate));
        Assert.Equal(new[] { 1, 1 }, warps.Select(w => w.Id));
        Assert.Equal(new[] { 1, 2 }, warps.Select(w => w.Row));
        Assert.Equal(new[] { "Cold Harbor SpawnA", "Duplicate Spawn" }, warps.Select(w => w.Name));
    }
}
