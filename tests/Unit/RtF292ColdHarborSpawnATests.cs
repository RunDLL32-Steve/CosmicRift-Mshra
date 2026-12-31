using System.Text;
using RogueTrader.GameData;
using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F292: the pinned LIO/Rogue.lio row 6, Cold Harbor SpawnA, verified against the existing
/// <see cref="OriginalWarpField"/> / <see cref="OriginalMapBuilder"/> decoding. No new decoding.
/// </summary>
public sealed class RtF292ColdHarborSpawnATests
{
    private static IReadOnlyList<OriginalWarpField> Rows() => OriginalWarpField.LoadRogue(OriginalAssets.Root!);

    private static IReadOnlyList<OriginalLioObject> Parse(string text) =>
        OriginalLio.Parse(Encoding.Latin1.GetBytes(text), "rt-f292.lio");

    private const string Row6Line =
        "4,v23,1,\"Cold Harbor SpawnA\",1936,1776,300,250,0,-3,  0,500,0,500,0, 2,0,\"\"";

    // E1: the row-6 tuple and its raw line.

    [RequiresOriginalAssetsFact]
    public void RtF292_Row6_MatchesPinnedTupleExactly()
    {
        Assert.Equal(
            new OriginalWarpField(6, 1, "Cold Harbor SpawnA", 1936, 1776, 300, 250, 0, -3, 0, 500, 0, 500, 0,
                OriginalWarpMode.SpecificTeam, 0, ""),
            Rows().Single(r => r.Row == 6));
    }

    [RequiresOriginalAssetsFact]
    public void RtF292_Row6_RawLineMatchesPinnedText()
    {
        var lines = File.ReadAllLines(Path.Combine(OriginalAssets.Root!, "LIO", "Rogue.lio"));
        Assert.Equal(Row6Line, lines[5]);
    }

    [RequiresOriginalAssetsFact]
    public void RtF292_Row6_IdIsNotItsRow()
    {
        var row6 = Rows().Single(r => r.Row == 6);
        Assert.Equal(1, row6.Id);
        Assert.Equal(6, row6.Row);
    }

    // E2: group 0 / team 0 and the CFG entry.

    [RequiresOriginalAssetsFact]
    public void RtF292_GroupZero_Team0IsRow6Only()
    {
        var group0 = OriginalWarpGroup.Group(Rows()).Single(g => g.Id == 0).Fields;
        var team0 = group0.Where(f => f.Mode == OriginalWarpMode.SpecificTeam && f.ModeParameter == 0)
            .Select(f => f.Row).ToArray();
        Assert.Equal(new[] { 6 }, team0);
    }

    [RequiresOriginalAssetsFact]
    public void RtF292_CfgInitialEntryAndEventsUseGroupZero()
    {
        var cfg = OriginalCfg.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(0, cfg.Section("WarpGroup").Int("InitialEntry"));
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(cfg.Section("Event").Find("JoinTeam")!.Value));
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(cfg.Section("Event").Find("KilledByEnemy")!.Value));
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(cfg.Section("Event").Find("KilledByTeam")!.Value));
    }

    // E3: sector spawn.

    [RequiresOriginalAssetsFact]
    public void RtF292_SectorSpawnIsRow6AndTeamSpawnsAre672930()
    {
        var map = SectorMap.FromJson(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "data", "sectors", "rogue_map.json")));
        var practice = GameCatalog.FromJson(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "ships", "starter_interceptor.json")),
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "weapons", "plasma_cannon.json")),
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "sectors", "first_contact.json"))).Sector;
        var (_, spawns) = OriginalMapBuilder.BuildSector(OriginalAssets.Root!, practice, map);
        Assert.Equal((6, "Cold Harbor SpawnA", 1936, 1776, 300, 250, 0, 2, 0),
            (spawns[0].LioRow, spawns[0].Name, spawns[0].X, spawns[0].Y, spawns[0].Width, spawns[0].Height,
                spawns[0].WarpGroup, spawns[0].WarpMode, spawns[0].WarpModeParameter));
        Assert.Equal(new[] { (0, 6), (1, 7), (2, 29), (3, 30) },
            spawns.Select(s => (s.WarpModeParameter, s.LioRow)));
    }

    // Mixed: warp rows filtered out of every kind, file order and group totals kept.

    [RequiresOriginalAssetsFact]
    public void RtF292_LoadRogue_ReturnsThirteenWarpRowsInFileOrder()
    {
        var rows = Rows();
        Assert.Equal(13, rows.Count);
        Assert.Equal(rows.Select(r => r.Row).OrderBy(r => r).ToArray(), rows.Select(r => r.Row).ToArray());
        Assert.Equal(new[] { (0, 11), (9, 1), (10, 1) },
            OriginalWarpGroup.Group(rows).Select(g => (g.Id, g.Fields.Count)).ToArray());
    }

    [Fact]
    public void RtF292_FromLio_FiltersNonWarpRowsAndKeepsOrder()
    {
        var parsed = Parse(Row6Line + "\r\n5,v23,11,\"RefineryA\",10752,624,0,0,0,-3,1\r\n" +
                           "4,v23,5,\"Northern CrossA\",26176,2976,100,80,0,-3,  0,500,0,500,0, 2,1,\"\"\r\n");
        var warps = OriginalWarpField.FromLio(parsed);
        Assert.Equal(2, warps.Count);
        Assert.Equal(new[] { "Cold Harbor SpawnA", "Northern CrossA" }, warps.Select(w => w.Name));
    }

    // Duplicate: same Id and name twice are both kept.

    [Fact]
    public void RtF292_DuplicateIdAndNameRowsAreBothKept()
    {
        var parsed = Parse(Row6Line + "\r\n" +
                           "4,v23,1,\"Cold Harbor SpawnA\",2000,1800,300,250,0,-3,  0,500,0,500,0, 2,0,\"\"\r\n");
        var warps = OriginalWarpField.FromLio(parsed);
        Assert.Equal(2, warps.Count);
        Assert.Equal(new[] { 1, 1 }, warps.Select(w => w.Id));
        Assert.Equal(new[] { 1936, 2000 }, warps.Select(w => w.X));
        Assert.Equal(new[] { 1, 2 }, warps.Select(w => w.Row)); // Row is the physical line of this parse.
    }

    // Invalid: non-warp, unknown mode, short row, null, and bad event strings.

    [Fact]
    public void RtF292_From_RejectsNonWarpUnknownModeAndShortRows()
    {
        Assert.Throws<OriginalDataException>(() => OriginalWarpField.From(Parse(
            "5,v23,11,\"RefineryA\",10752,624,0,0,0,-3,1\r\n")[0]));
        Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.From(Parse(
            "4,v23,1,\"X\",0,0,0,0,0,-3,  0,500,0,500,0, 9,0,\"\"\r\n")[0]));
        Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.From(Parse(
            "4,v23,1,\"X\",0,0,0,0,0,-3,0,500\r\n")[0]));
        Assert.Throws<ArgumentNullException>(() => OriginalWarpField.From(null!));
    }

    [Fact]
    public void RtF292_GroupOfEvent_InvalidOrMissingWarpReturnsNull()
    {
        Assert.Null(OriginalWarpGroup.GroupOfEvent("warp=abc"));
        Assert.Null(OriginalWarpGroup.GroupOfEvent("setenergy=10000"));
        Assert.Null(OriginalWarpGroup.GroupOfEvent(""));
        Assert.Null(OriginalWarpGroup.GroupOfEvent("warp="));
        Assert.Throws<ArgumentNullException>(() => OriginalWarpGroup.GroupOfEvent(null!));
    }

    // Repeated: fresh calls return equal, independent results.

    [RequiresOriginalAssetsFact]
    public void RtF292_LoadRogue_RepeatedCallsReturnEqualRows()
    {
        var first = Rows();
        var second = Rows();
        Assert.NotSame(first, second);
        Assert.Equal(first, second);
        var firstGroups = OriginalWarpGroup.Group(first);
        var secondGroups = OriginalWarpGroup.Group(second);
        Assert.Equal(firstGroups.Select(g => g.Id), secondGroups.Select(g => g.Id));
        Assert.Equal(firstGroups.SelectMany(g => g.Fields), secondGroups.SelectMany(g => g.Fields));
    }

    // Shared: clearing a returned list does not affect the next call.

    [RequiresOriginalAssetsFact]
    public void RtF292_ReturnedListsAreSnapshots()
    {
        ((System.Collections.IList)Rows()).Clear();
        Assert.Equal(13, Rows().Count);
        var group0 = OriginalWarpGroup.Group(Rows()).Single(g => g.Id == 0);
        ((System.Collections.IList)group0.Fields).Clear();
        Assert.Equal(11, OriginalWarpGroup.Group(Rows()).Single(g => g.Id == 0).Fields.Count);
    }

    // Limits: group counts cover every row, including the unassigned escape.

    [RequiresOriginalAssetsFact]
    public void RtF292_GroupCountsCoverEveryRowIncludingUnassigned()
    {
        var groups = OriginalWarpGroup.Group(Rows());
        Assert.Equal(13, groups.Sum(g => g.Fields.Count));
        var group0 = groups.Single(g => g.Id == 0).Fields;
        Assert.Equal(11, group0.Count);
        Assert.Equal(10, group0.Count(f => f.Mode == OriginalWarpMode.SpecificTeam));
        Assert.Equal(28, Assert.Single(group0, f => f.Mode == OriginalWarpMode.Unassigned).Row);
    }

    // Text: quoted names are unquoted, empty SkillLogic stays empty, event parts are trimmed.

    [Fact]
    public void RtF292_TextFieldsAreUnquotedAndEventPartsTrimmed()
    {
        var warp = OriginalWarpField.From(Parse(Row6Line + "\r\n")[0]);
        Assert.Equal("Cold Harbor SpawnA", warp.Name);
        Assert.Equal("", warp.SkillLogic);
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(" reset, WARP=0 "));
    }
}
