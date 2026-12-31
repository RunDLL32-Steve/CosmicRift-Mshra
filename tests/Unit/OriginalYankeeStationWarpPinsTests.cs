using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F317/RT-F318: raw-only golden pins for warp-field rows 31 (YankeeStationB) and 32 (YankeeStationC)
/// of the pinned LIO/Rogue.lio, through <see cref="OriginalWarpField.LoadRogue"/>. Values are asserted
/// exactly as stored (raw LIO X/Y, before the 48-pixel LVL offset); no warp behaviour is interpreted.
/// The full-record pins also live in <see cref="OriginalWarpFieldTests.GoldenRows_MatchTheLioText"/>.
/// </summary>
public sealed class OriginalYankeeStationWarpPinsTests
{
    private static IReadOnlyList<OriginalWarpField> Rows() => OriginalWarpField.LoadRogue(OriginalAssets.Root!);

    private static Dictionary<int, OriginalWarpField> ByRow(IEnumerable<OriginalWarpField> rows) => rows.ToDictionary(r => r.Row);

    [RequiresOriginalAssetsFact]
    public void YankeeWarpRows31And32_MatchFullLioRecords()
    {
        var byRow = ByRow(Rows());
        Assert.Equal(new OriginalWarpField(31, 62, "YankeeStationB", 6640, 27328, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""), byRow[31]);
        Assert.Equal(new OriginalWarpField(32, 63, "YankeeStationC", 6896, 27584, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""), byRow[32]);
    }

    [RequiresOriginalAssetsFact]
    public void YankeeWarpRows31And32_AreDistinctAndOccurOnce()
    {
        var rows = Rows();
        Assert.Single(rows, r => r.Row == 31);
        Assert.Single(rows, r => r.Row == 32);
        Assert.Equal(62, ByRow(rows)[31].Id);
        Assert.Equal(63, ByRow(rows)[32].Id);
        Assert.NotEqual(ByRow(rows)[31], ByRow(rows)[32]);
        Assert.Equal(256, ByRow(rows)[32].X - ByRow(rows)[31].X);
        Assert.Equal(256, ByRow(rows)[32].Y - ByRow(rows)[31].Y);
        // No row number or id is reused anywhere in the loaded warp fields.
        Assert.Equal(rows.Count, rows.Select(r => r.Row).Distinct().Count());
        Assert.Equal(rows.Count, rows.Select(r => r.Id).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void YankeeWarpRows31And32_PreserveMixedFieldValues()
    {
        var byRow = ByRow(Rows());
        foreach (var row in new[] { byRow[31], byRow[32] })
        {
            // Negative hunt frequency mixed with zero minimums and 500 maximums in the same record.
            Assert.Equal(-3, row.HuntFrequency);
            Assert.Equal(0, row.MinPlayerCount);
            Assert.Equal(500, row.MaxPlayerCount);
            Assert.Equal(0, row.MinPlayersInArea);
            Assert.Equal(500, row.MaxPlayersInArea);
            Assert.Equal(0, row.RelativeId);
            Assert.Equal(0, row.WarpGroup);
            Assert.Equal(100, row.Width);
            Assert.Equal(100, row.Height);
            Assert.Equal(OriginalWarpMode.SpecificTeam, row.Mode);
            Assert.Equal(3, row.ModeParameter);
        }
    }

    [RequiresOriginalAssetsFact]
    public void YankeeWarpRows31And32_RejectShiftedOrAlteredRecords()
    {
        var byRow = ByRow(Rows());
        // The LVL-shifted (48-pixel smaller) positions from data/sectors/rogue_map.json are not the raw LIO values.
        Assert.NotEqual(new OriginalWarpField(31, 62, "YankeeStationB", 6592, 27280, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""), byRow[31]);
        Assert.NotEqual(new OriginalWarpField(32, 63, "YankeeStationC", 6848, 27536, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""), byRow[32]);
        // Single-field alterations are not equal either: mode, mode parameter, a limit, and skill logic.
        Assert.NotEqual(byRow[31] with { Mode = OriginalWarpMode.Anybody }, byRow[31]);
        Assert.NotEqual(byRow[31] with { ModeParameter = 2 }, byRow[31]);
        Assert.NotEqual(byRow[32] with { MaxPlayerCount = 499 }, byRow[32]);
        Assert.NotEqual(byRow[32] with { SkillLogic = "x" }, byRow[32]);
        Assert.NotEqual(byRow[31] with { X = byRow[31].Y, Y = byRow[31].X }, byRow[31]);
    }

    [RequiresOriginalAssetsFact]
    public void YankeeWarpRows31And32_LoadTwice_OutOfOrderLookupsMatch()
    {
        var first = ByRow(Rows());
        var second = ByRow(Rows().Reverse());
        Assert.Equal(first[32], second[32]);
        Assert.Equal(first[31], second[31]);
        Assert.Equal(first[31], ByRow(Rows())[31]);
        Assert.Equal(first[32], ByRow(Rows())[32]);
    }

    [RequiresOriginalAssetsFact]
    public void YankeeWarpRows31And32_ReturnFreshLists_OnEachLoad()
    {
        var first = Rows();
        var second = Rows();
        Assert.NotSame(first, second);
        Assert.NotSame(first[0], second[0]);
        Assert.Equal(first, second);
        // Mutating the array handed back by one load does not change a later load.
        var firstArray = Assert.IsType<OriginalWarpField[]>(first);
        firstArray[0] = firstArray[1];
        Assert.Equal(OriginalWarpField.LoadRogue(OriginalAssets.Root!)[0], second[0]);
    }

    [RequiresOriginalAssetsFact]
    public void YankeeWarpRows31And32_HavePerRowPlayerLimits()
    {
        var byRow = ByRow(Rows());
        foreach (var row in new[] { byRow[31], byRow[32] })
        {
            Assert.True(row.MinPlayerCount <= row.MaxPlayerCount);
            Assert.True(row.MinPlayersInArea <= row.MaxPlayersInArea);
            Assert.Equal((0, 500, 0, 500), (row.MinPlayerCount, row.MaxPlayerCount, row.MinPlayersInArea, row.MaxPlayersInArea));
        }
        // The shared limits are asserted per row, not merged: the two rows remain distinct records.
        Assert.NotEqual(byRow[31], byRow[32]);
    }

    [RequiresOriginalAssetsFact]
    public void YankeeWarpRows31And32_HaveExactNamesAndEmptySkillLogic()
    {
        var byRow = ByRow(Rows());
        Assert.Equal("YankeeStationB", byRow[31].Name);
        Assert.Equal("YankeeStationC", byRow[32].Name);
        Assert.Equal("", byRow[31].SkillLogic);
        Assert.Equal("", byRow[32].SkillLogic);
        Assert.DoesNotContain('"', byRow[31].Name);
        Assert.DoesNotContain('"', byRow[32].Name);
        Assert.NotEqual(byRow[31].Name, byRow[32].Name);
    }
}
