using System.Text;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>Independent blind tests for RT-F292: Cold Harbor SpawnA (LIO/Rogue.lio row 6) and its group-0 entry warp.</summary>
public sealed class RtF292ColdHarborSpawnTests
{
    private const string ColdHarborLine =
        "4,v23,1,\"Cold Harbor SpawnA\",1936,1776,300,250,0,-3,  0,500,0,500,0, 2,0,\"\"";
    private const string NorthernCrossALine =
        "4,v23,5,\"Northern CrossA\",26176,2976,100,80,0,-3,  0,500,0,500,0, 2,1,\"\"";
    private const string CassandraALine =
        "4,v23,58,\"CassandraA\",25888,21376,350,300,0,-3,  0,500,0,500,0, 2,2,\"\"";
    private const string RandomHyperJumpLine =
        "4,v23,56,\"RandomHyperJump\",16576,14608,15000,15000,0,-3,  0,500,0,500,9, 0,0,\"\"";
    private const string HyperBuoyWarpLine =
        "4,v23,8,\"HyperBuoyWarp\",0,0,250,250,10,-3,  0,500,0,500,10, 0,0,\"\"";

    private static readonly OriginalWarpField ColdHarborRow6 =
        new(6, 1, "Cold Harbor SpawnA", 1936, 1776, 300, 250, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 0, "");

    private static IReadOnlyList<OriginalLioObject> Parse(string text) =>
        OriginalLio.Parse(Encoding.Latin1.GetBytes(text), "LIO/Rogue.lio");

    private static OriginalLioObject ParseOne(string line) => Parse(line).Single();

    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static SectorDefinition Practice() =>
        GameCatalog.FromJson(Data("ships", "starter_interceptor.json"), Data("weapons", "plasma_cannon.json"), Data("sectors", "first_contact.json")).Sector;

    private static readonly Lazy<SectorMap> Map = new(() => SectorMap.FromJson(Data("sectors", "rogue_map.json")));

    [RequiresOriginalAssetsFact]
    public void PinnedLoad_RowSix_MatchesRawLineExactly()
    {
        var rows = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(ColdHarborRow6, rows.Single(r => r.Row == 6));
    }

    [RequiresOriginalAssetsFact]
    public void GroupZero_TeamZero_IsRowSixOnly()
    {
        var group0 = OriginalWarpGroup.Group(OriginalWarpField.LoadRogue(OriginalAssets.Root!)).Single(g => g.Id == 0);
        Assert.Contains(group0.Fields, f => f.Row == 6);
        var byTeam = group0.Fields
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
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(events.Find("JoinTeam")!.Value));
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(events.Find("KilledByEnemy")!.Value));
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(events.Find("KilledByTeam")!.Value));
    }

    [RequiresOriginalAssetsFact]
    public void CommittedSector_FirstSpawnIsRowSix_AndTeamSpawnsMatch()
    {
        var (_, spawns) = OriginalMapBuilder.BuildSector(OriginalAssets.Root!, Practice(), Map.Value);
        var first = spawns[0];
        Assert.Equal((6, "Cold Harbor SpawnA", 1936, 1776, 300, 250, 0, 2, 0),
            (first.LioRow, first.Name, first.X, first.Y, first.Width, first.Height, first.WarpGroup, first.WarpMode, first.WarpModeParameter));
        Assert.Equal(new[] { (0, 6), (1, 7), (2, 29), (3, 30) }, spawns.Select(s => (s.WarpModeParameter, s.LioRow)));
    }

    [Fact]
    public void SyntheticParse_FirstSixLines_YieldsRowSix()
    {
        const string text =
            "9,v23,2,\"Planets - Jupiter\",7824,5504,0,0,0,-3,    35,35,1,Planets,jupiter,0,0,0,0,0,0\r\n" +
            "9,v23,31,\"Planets - Mars\",7408,10848,0,0,0,-3,    35,35,1,Planets,mars,0,0,0,0,-5,0\r\n" +
            "9,v23,32,\"LNebula2\",12077,8726,0,0,0,-3,    30,30,1,BackgroundSprites,Lnebula2,0,0,0,0,-20,0\r\n" +
            "9,v23,33,\"Planets - Moon1\",15376,5056,0,0,0,-3,    35,35,1,Planets,moon1,0,0,0,0,-2,0\r\n" +
            "9,v23,34,\"Planets - Moon0\",8688,7168,0,0,0,-3,    40,40,1,Planets,moon0,0,0,0,0,-7,0\r\n" +
            ColdHarborLine;
        var warps = OriginalWarpField.FromLio(Parse(text));
        Assert.Single(warps);
        Assert.Equal(ColdHarborRow6, warps[0]);
    }

    [Fact]
    public void FromLio_MixedWarpAndHideRows_KeepsWarpRowsInFileOrder()
    {
        const string hideLine = "5,v23,99,\"HideTest\",0,0,10,10,0,-3";
        var parsed = Parse(string.Join("\r\n", ColdHarborLine, hideLine, NorthernCrossALine));
        var warps = OriginalWarpField.FromLio(parsed);
        Assert.Equal(2, warps.Count);
        Assert.Equal(new[] { 1, 5 }, warps.Select(w => w.Id));
        Assert.Equal(new[] { "Cold Harbor SpawnA", "Northern CrossA" }, warps.Select(w => w.Name));
        Assert.Equal(new[] { 1, 3 }, warps.Select(w => w.Row));
        // Input records unchanged: still three rows in order, with parser-assigned rows.
        Assert.Equal(3, parsed.Count);
        Assert.Equal(new[] { OriginalLioKind.WarpField, OriginalLioKind.Hide, OriginalLioKind.WarpField }, parsed.Select(p => p.Kind));
        Assert.Equal(new[] { 1, 2, 3 }, parsed.Select(p => p.Row));
    }

    [Fact]
    public void From_NonWarpRow_Throws()
    {
        var hide = ParseOne("5,v23,99,\"HideTest\",0,0,10,10,0,-3");
        Assert.Throws<OriginalDataException>(() => OriginalWarpField.From(hide));
        Assert.Equal(OriginalLioKind.Hide, hide.Kind);
        Assert.Equal(1, hide.Row);
    }

    [Fact]
    public void From_UnknownMode_Throws()
    {
        var mode5 = ParseOne("4,v23,1,\"Cold Harbor SpawnA\",1936,1776,300,250,0,-3,  0,500,0,500,0, 5,0,\"\"");
        Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.From(mode5));
        Assert.Equal("5", mode5.Record.Value(15));

        var modeMinus1 = ParseOne("4,v23,1,\"Cold Harbor SpawnA\",1936,1776,300,250,0,-3,  0,500,0,500,0, -1,0,\"\"");
        Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.From(modeMinus1));
        Assert.Equal("-1", modeMinus1.Record.Value(15));
    }

    [Fact]
    public void From_WrongFieldCount_Throws()
    {
        var truncated = ParseOne("4,v23,1,\"Cold Harbor SpawnA\",1936,1776,300,250,0,-3,  0,500,0,500,0, 2,0");
        Assert.Equal(17, truncated.Record.FieldCount);
        var ex = Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.From(truncated));
        Assert.Contains("expected 18", ex.Message);
        Assert.Equal(17, truncated.Record.FieldCount);
    }

    [Fact]
    public void FromLio_ReturnedList_IsSnapshotOfCallerList()
    {
        var source = Parse(string.Join("\r\n", ColdHarborLine, NorthernCrossALine)).ToList();
        var returned = OriginalWarpField.FromLio(source);
        source.Clear();
        source.Add(ParseOne(CassandraALine));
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
        Assert.Single(first, r => r.Row == 6);
        Assert.Single(second, r => r.Row == 6);
        Assert.Equal(ColdHarborRow6, first.Single(r => r.Row == 6));
        Assert.Equal(firstCount, first.Count);
    }

    [Fact]
    public void Group_OrdersByGroupId_PreservingRowOrder()
    {
        var fields = OriginalWarpField.FromLio(
            Parse(string.Join("\r\n", HyperBuoyWarpLine, ColdHarborLine, CassandraALine, RandomHyperJumpLine)));
        Assert.Equal(new[] { 1, 2, 3, 4 }, fields.Select(f => f.Row));
        var groups = OriginalWarpGroup.Group(fields);
        Assert.Equal(new[] { 0, 9, 10 }, groups.Select(g => g.Id));
        Assert.Equal(new[] { 1, 58 }, groups.Single(g => g.Id == 0).Fields.Select(f => f.Id));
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
        var duplicate = "4,v23,1,\"Northern CrossA\",26176,2976,100,80,0,-3,  0,500,0,500,0, 2,1,\"\"";
        var warps = OriginalWarpField.FromLio(Parse(string.Join("\r\n", ColdHarborLine, duplicate)));
        Assert.Equal(2, warps.Count);
        Assert.Equal(new[] { 1, 1 }, warps.Select(w => w.Id));
        Assert.Equal(new[] { 1, 2 }, warps.Select(w => w.Row));
        Assert.Equal(new[] { "Cold Harbor SpawnA", "Northern CrossA" }, warps.Select(w => w.Name));
    }
}
