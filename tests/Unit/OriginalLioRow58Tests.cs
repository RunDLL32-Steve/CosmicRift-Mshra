using System.Text;
using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F344 (data/reference pin only): the raw LIO/Rogue.lio row 58 (RepairDockE) and its shipped
/// <c>data/stations/trading_outpost.json</c> repair site, through the existing unmodified
/// <see cref="OriginalLio.LoadRogue"/> and <see cref="StationDefinition.FromJson"/>. The catalog box stays
/// open pending acceptance of the parent repair-dock feature (RT-F047).
/// </summary>
public sealed class OriginalLioRow58Tests
{
    // Raw line from the hash-verified pinned LIO/Rogue.lio.
    private const string Row58 = "5,v23,51,\"RepairDockE\",11712,8480,0,0,0,-3,     1,0,0,0, 0,500,0,99999, 1,-1,-407, 0,0,,0,-1, 0,0";

    [RequiresOriginalAssetsFact]
    public void Row58RawRecord_IsPinnedExactly()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(1, rows.Count(r => r.Row == 58));
        var row = rows.Single(r => r.Row == 58);
        Assert.Equal((OriginalLioKind.Hide, "v23", 51, "RepairDockE", 11712, 8480, 0, 0, 0, -3),
            (row.Kind, row.Version, row.Id, row.Name, row.X, row.Y, row.Width, row.Height, row.RelativeId, row.HuntFrequency));
        Assert.Equal(28, row.Record.FieldCount);
        Assert.Equal(1, row.Record.Int(18).Value);
        Assert.Equal(-1, row.Record.Int(19).Value);
        Assert.Equal(-407, row.Record.Int(20).Value);
    }

    [Fact]
    public void ShippedSite58_IsPinnedExactly()
    {
        var station = StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));
        var repair = station.SitesOffering(SiteServices.Repair);
        Assert.Equal(1, repair.Count(s => s.LioRow == 58));
        Assert.Equal(1, station.ServiceSites.Count(s => s.LioRow == 58));
        var site = repair.Single(s => s.LioRow == 58);
        Assert.Equal(("repair_dock_e", "Repair Dock E", SiteServices.Repair, 11664f, 8432f, 250f),
            (site.StationId, site.Name, site.Service, site.X, site.Y, site.DockRadius));
    }

    [Fact]
    public void SyntheticMixedRows_KeepKindsSeparate()
    {
        var warp = "4,v23,3,\"Northern CrossD\",25856,3296,80,100,0,-3,  0,500,0,500,0, 2,1,\"\"";
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(warp + "\r\n" + Row58), "t.lio");
        Assert.Equal(new[] { OriginalLioKind.WarpField, OriginalLioKind.Hide }, rows.Select(r => r.Kind));
        // Row is the physical line number in the synthetic text; id 51 identifies the pinned row 58.
        Assert.Equal(2, rows[1].Row);
        Assert.Equal(51, rows[1].Id);
        Assert.Equal(-407, rows[1].Record.Int(20).Value);
    }

    [Fact]
    public void SyntheticInvalidLioType_IsRejected()
    {
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(Encoding.Latin1.GetBytes("11,v23,1,\"x\",0,0,0,0,0,0"), "t.lio"));
    }

    [Fact]
    public void SyntheticDuplicateLioRows_AreBothKept()
    {
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(Row58 + "\r\n" + Row58), "t.lio");
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal(51, r.Id));
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogueTwice_GivesSameRow58Fields()
    {
        static (int, int, int, int, int, int, int, int, int, int) Fields(OriginalLioObject r) =>
            (r.Id, r.X, r.Y, r.Width, r.Height, r.RelativeId, r.HuntFrequency, r.Record.Int(18).Value, r.Record.Int(19).Value, r.Record.Int(20).Value);
        var first = OriginalLio.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 58);
        var second = OriginalLio.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 58);
        Assert.Equal((OriginalLioKind.Hide, "RepairDockE"), (first.Kind, first.Name));
        Assert.Equal(Fields(first), Fields(second));
    }
}
