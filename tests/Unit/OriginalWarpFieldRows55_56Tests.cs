using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F341/RT-F342 (data/reference pin only): golden exact-value pins for LIO/Rogue.lio warp rows 55 and 56,
/// through the existing unmodified <see cref="OriginalWarpField.LoadRogue"/>. The catalog boxes stay open
/// pending acceptance of the parent warp feature (RT-F052).
/// </summary>
public sealed class OriginalWarpFieldRows55_56Tests
{
    // Raw lines from the hash-verified pinned LIO/Rogue.lio.
    private const string Row55 = "4,v23,3,\"Northern CrossD\",25856,3296,80,100,0,-3,  0,500,0,500,0, 2,1,\"\"";
    private const string Row56 = "4,v23,4,\"YankeeStationD\",7152,27328,100,100,0,-3,  0,500,0,500,0, 2,3,\"\"";

    [RequiresOriginalAssetsFact]
    public void Rows55And56_ArePinnedExactly()
    {
        var rows = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(1, rows.Count(r => r.Row == 55));
        Assert.Equal(1, rows.Count(r => r.Row == 56));
        // 4,v23,3,"Northern CrossD",25856,3296,80,100,0,-3,  0,500,0,500,0, 2,1,""
        Assert.Equal(new OriginalWarpField(55, 3, "Northern CrossD", 25856, 3296, 80, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, ""), rows.Single(r => r.Row == 55));
        // 4,v23,4,"YankeeStationD",7152,27328,100,100,0,-3,  0,500,0,500,0, 2,3,""
        Assert.Equal(new OriginalWarpField(56, 4, "YankeeStationD", 7152, 27328, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""), rows.Single(r => r.Row == 56));
    }

    [Fact]
    public void SyntheticMixedRows_OnlyWarpFieldsAreRead()
    {
        var hide = "5,v23,51,\"RepairDockE\",11712,8480,0,0,0,-3,     1,0,0,0, 0,500,0,99999, 1,-1,-407, 0,0,,0,-1, 0,0";
        var rows = OriginalWarpField.FromLio(OriginalLio.Parse(Encoding.Latin1.GetBytes(Row55 + "\r\n" + hide + "\r\n" + Row56), "t.lio"));
        // Row is the physical line number in the synthetic text; the ids identify the two pinned rows.
        Assert.Equal(new[] { 1, 3 }, rows.Select(r => r.Row));
        Assert.Equal(new[] { 3, 4 }, rows.Select(r => r.Id));
    }

    [Fact]
    public void SyntheticInvalidWarpMode_IsRejected()
    {
        var badMode = "4,v23,3,\"Northern CrossD\",25856,3296,80,100,0,-3,  0,500,0,500,0, 99,1,\"\"";
        Assert.Throws<OriginalDataFormatException>(() => OriginalWarpField.FromLio(OriginalLio.Parse(Encoding.Latin1.GetBytes(badMode), "t.lio")));
    }

    [Fact]
    public void SyntheticDuplicateWarpRows_AreBothKept()
    {
        var rows = OriginalWarpField.FromLio(OriginalLio.Parse(Encoding.Latin1.GetBytes(Row55 + "\r\n" + Row55), "t.lio"));
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { 1, 2 }, rows.Select(r => r.Row));
        Assert.Equal(rows[0] with { Row = rows[1].Row }, rows[1]);
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogueTwice_GivesSameRows55And56()
    {
        var first = OriginalWarpField.LoadRogue(OriginalAssets.Root!).Where(r => r.Row is 55 or 56).ToArray();
        var second = OriginalWarpField.LoadRogue(OriginalAssets.Root!).Where(r => r.Row is 55 or 56).ToArray();
        Assert.Equal(new[] { 55, 56 }, first.Select(r => r.Row));
        Assert.Equal(first, second);
    }
}
