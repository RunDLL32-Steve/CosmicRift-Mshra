using System.Text;
using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

// Independent blind tests for PR 249 (RT-F322), written from the H-provided
// expected behaviour only: LIO/Rogue.lio row 36 (RepairDockA hide row) and the
// shipped data/stations/trading_outpost.json site repair_dock_a.
public class RepairDockAGoldenPinTests
{
    private static readonly string[] ExpectedTail =
    [
        "1", "0", "0", "0", "0", "500", "0", "99999", "1", "-1", "-407", "0", "0", "", "0", "0", "0", "0",
    ];

    private static OriginalLioObject Row36()
    {
        var lio = OriginalLio.LoadRogue(OriginalAssets.Root!);
        return Assert.Single(lio, r => r.Row == 36);
    }

    private static ServiceSite ShippedRepairDockA()
    {
        var station = StationDefinition.FromJson(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));
        return Assert.Single(station.ServiceSites, s => s.StationId == "repair_dock_a");
    }

    private static void AssertRow36(OriginalLioObject row)
    {
        Assert.Equal(OriginalLioKind.Hide, row.Kind);
        Assert.Equal("5", row.Record.Value(0));
        Assert.Equal("v23", row.Version);
        Assert.Equal(67, row.Id);
        Assert.Equal("RepairDockA", row.Name);
        Assert.Equal(1808, row.X);
        Assert.Equal(3024, row.Y);
        Assert.Equal(0, row.Width);
        Assert.Equal(0, row.Height);
        Assert.Equal(0, row.RelativeId);
        Assert.Equal(-3, row.HuntFrequency);
        Assert.Equal(28, row.Record.FieldCount);
    }

    [RequiresOriginalAssetsFact]
    public void Row36HeaderAndFieldCountMatchesPinnedRecord()
    {
        AssertRow36(Row36());
    }

    [RequiresOriginalAssetsFact]
    public void Row36TailFields10To27MatchPinnedRecord()
    {
        var row = Row36();
        Assert.Equal(ExpectedTail, row.Record.Fields.Skip(10).Take(18).Select(f => f.Value).ToArray());
        Assert.Equal(-407, row.Record.Int(20).Value);
    }

    [RequiresOriginalAssetsFact]
    public void Row36IsTheOnlyRowWithThatIdAndName()
    {
        var lio = OriginalLio.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(1, lio.Count(o => o.Row == 36));
        Assert.Equal(1, lio.Count(o => o.Id == 67));
        Assert.Equal(1, lio.Count(o => o.Name == "RepairDockA"));
    }

    [Fact]
    public void ShippedSiteRepairDockAMatchesPinnedValues()
    {
        var site = ShippedRepairDockA();
        Assert.Equal("Repair Dock A", site.Name);
        Assert.Equal("repair", site.Service);
        Assert.Equal(1760f, site.X);
        Assert.Equal(2976f, site.Y);
        Assert.Equal(250f, site.DockRadius);
        Assert.Equal(36, site.LioRow);
    }

    [RequiresOriginalAssetsFact]
    public void ShippedSitePositionIsLioPositionMinus48()
    {
        var row = Row36();
        var site = ShippedRepairDockA();
        Assert.Equal(48, OriginalMapBuilder.LioOffsetPixels);
        Assert.Equal(row.X - OriginalMapBuilder.LioOffsetPixels, (int)site.X);
        Assert.Equal(row.Y - OriginalMapBuilder.LioOffsetPixels, (int)site.Y);
        Assert.Equal(1760, (int)site.X);
        Assert.Equal(2976, (int)site.Y);
    }

    [RequiresOriginalAssetsFact]
    public void Row36PointLandsOnTerrain9()
    {
        var row = Row36();
        var grid = OriginalLevel.LoadRogue(OriginalAssets.Root!).CollisionGrid;
        var (tileX, tileY) = grid.TileAtPixel(row.X, row.Y);
        Assert.Equal(9, grid.TerrainAt(tileX, tileY));
    }

    [RequiresOriginalAssetsFact]
    public void TailField20SelectsRepairDockActor()
    {
        var row = Row36();
        Assert.Equal(20, OriginalMineralSpawns.ItemField);
        Assert.Equal(-407, row.Record.Int(OriginalMineralSpawns.ItemField).Value);
        Assert.Equal(407, OriginalStationBuilder.RepairDockVehicleId);
        Assert.Equal(-407, OriginalStationBuilder.RepairDockActor);
        Assert.Equal(OriginalStationBuilder.RepairDockActor, row.Record.Int(OriginalMineralSpawns.ItemField).Value);
    }

    [RequiresOriginalAssetsFact]
    public void ReloadingRogueDoesNotChangeFirstResult()
    {
        var first = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var firstRow = Assert.Single(first, r => r.Row == 36);
        // Snapshot before the second load; the returned lists are only read.
        var snapshot = (
            firstRow.Kind, firstRow.Version, firstRow.Id, firstRow.Name,
            firstRow.X, firstRow.Y, firstRow.Width, firstRow.Height,
            firstRow.RelativeId, firstRow.HuntFrequency, firstRow.Record.FieldCount);
        var snapshotTail = Tail(firstRow);

        var second = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var secondRow = Assert.Single(second, r => r.Row == 36);

        Assert.Equal(81, first.Count);
        Assert.Equal(81, second.Count);
        AssertRow36(secondRow);
        Assert.Equal(ExpectedTail, Tail(secondRow));

        var after = Assert.Single(first, r => r.Row == 36);
        Assert.Equal(snapshot, (after.Kind, after.Version, after.Id, after.Name,
            after.X, after.Y, after.Width, after.Height,
            after.RelativeId, after.HuntFrequency, after.Record.FieldCount));
        Assert.Equal(snapshotTail, Tail(after));

        static string[] Tail(OriginalLioObject r) =>
            r.Record.Fields.Skip(10).Take(18).Select(f => f.Value).ToArray();
    }

    [Fact]
    public void ParseRejectsMixedValidAndUnsupportedVersionRows()
    {
        const string valid =
            "5,v23,67,\"RepairDockA\",1808,3024,0,0,0,-3,1,0,0,0,0,500,0,99999,1,-1,-407,0,0,,0,0,0,0";
        const string unsupported =
            "5,v22,67,\"RepairDockA\",1808,3024,0,0,0,-3,1,0,0,0,0,500,0,99999,1,-1,-407,0,0,,0,0,0,0";
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(
            Encoding.Latin1.GetBytes(valid + "\n" + unsupported + "\n"), "LIO/Rogue.lio"));

        const string shortRow = "5,v23,67,\"RepairDockA\",1808,3024,0,0,0";
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(
            Encoding.Latin1.GetBytes(shortRow + "\n"), "LIO/Rogue.lio"));
    }
}
