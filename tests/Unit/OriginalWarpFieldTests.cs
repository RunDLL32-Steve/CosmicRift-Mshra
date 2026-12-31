using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>RT-F052: the type 4 (WarpField) rows of the pinned LIO/Rogue.lio and the warp groups they form.</summary>
public sealed class OriginalWarpFieldTests
{
    private static IReadOnlyList<OriginalWarpField> Rows() => OriginalWarpField.LoadRogue(OriginalAssets.Root!);

    [RequiresOriginalAssetsFact]
    public void Rogue_HasThirteenWarpRows_InThreeGroups()
    {
        var groups = OriginalWarpGroup.Group(Rows());
        Assert.Equal(13, Rows().Count);
        Assert.Equal(new[] { (0, 11), (9, 1), (10, 1) }, groups.Select(g => (g.Id, g.Fields.Count)));
    }

    [RequiresOriginalAssetsFact]
    public void GoldenRows_MatchTheLioText()
    {
        var rows = Rows().ToDictionary(r => r.Row);
        // 4,v23,1,"Cold Harbor SpawnA",1936,1776,300,250,0,-3,  0,500,0,500,0, 2,0,""
        Assert.Equal(new OriginalWarpField(6, 1, "Cold Harbor SpawnA", 1936, 1776, 300, 250, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 0, ""), rows[6]);
        Assert.Equal(new OriginalWarpField(7, 5, "Northern CrossA", 26176, 2976, 100, 80, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""), rows[7]);
        // HyperBuoyWarp: group 10 and RelativeId 10 (the buoy it warps to)
        Assert.Equal(new OriginalWarpField(10, 8, "HyperBuoyWarp", 0, 0, 250, 250, 10, -3, 0, 500, 0, 500, 10, OriginalWarpMode.Anybody, 0, ""), rows[10]);
        Assert.Equal(new OriginalWarpField(27, 56, "RandomHyperJump", 16576, 14608, 15000, 15000, 0, -3, 0, 500, 0, 500, 9, OriginalWarpMode.Anybody, 0, ""), rows[27]);
        Assert.Equal(new OriginalWarpField(28, 57, "DeepSpaceWarpA", 16832, 15888, 10000, 10000, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.Unassigned, 0, ""), rows[28]);
        Assert.Equal(new OriginalWarpField(29, 58, "CassandraA", 25888, 21376, 350, 300, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 2, ""), rows[29]);
        Assert.Equal(new OriginalWarpField(30, 61, "YankeeStationA", 6896, 27072, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""), rows[30]);
        Assert.Equal(new OriginalWarpField(31, 62, "YankeeStationB", 6640, 27328, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""), rows[31]);
        Assert.Equal(new OriginalWarpField(32, 63, "YankeeStationC", 6896, 27584, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""), rows[32]);
    }

    [RequiresOriginalAssetsFact]
    public void GroupZero_HoldsEachTeamsRows_AndTheUnassignedEscape()
    {
        var group0 = OriginalWarpGroup.Group(Rows()).Single(g => g.Id == 0).Fields;
        var byTeam = group0.Where(f => f.Mode == OriginalWarpMode.SpecificTeam).GroupBy(f => f.ModeParameter).ToDictionary(g => g.Key, g => g.Select(f => f.Row).ToArray());
        Assert.Equal(new[] { 6 }, byTeam[0]);
        Assert.Equal(new[] { 7, 8, 9, 55 }, byTeam[1]); // Northern Cross A-D
        Assert.Equal(new[] { 29 }, byTeam[2]);
        Assert.Equal(new[] { 30, 31, 32, 56 }, byTeam[3]); // Yankee Station A-D
        Assert.Equal(28, group0.Single(f => f.Mode == OriginalWarpMode.Unassigned).Row);
        Assert.All(Rows(), f => Assert.Equal("", f.SkillLogic));
    }

    [Theory]
    [InlineData("reset,warp=0", 0)]
    [InlineData("eventHold1,eventHold2,setenergy=10000,warp=0", 0)]
    [InlineData("warp=9", 9)]
    [InlineData("setenergy=10000", null)]
    public void GroupOfEvent_ReadsTheWarpOption(string text, int? expected) => Assert.Equal(expected, OriginalWarpGroup.GroupOfEvent(text));

    [RequiresOriginalAssetsFact]
    public void RogueCfg_EntryAndKillEvents_UseGroupZero()
    {
        var cfg = OriginalCfg.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(0, cfg.Section("WarpGroup").Int("InitialEntry"));
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(cfg.Section("Event").Find("JoinTeam")!.Value));
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(cfg.Section("Event").Find("KilledByEnemy")!.Value));
        Assert.Equal(0, OriginalWarpGroup.GroupOfEvent(cfg.Section("Event").Find("KilledByTeam")!.Value));
    }
}
