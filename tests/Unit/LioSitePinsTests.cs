using System.Text;
using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// Raw pins for RT-F307/RT-F308/RT-F310: LIO/Rogue.lio rows 21 (TradingPostA), 22 (TradingPostB) and 24
/// (NorthernCross), plus the three shipped outposts in data/stations/trading_outpost.json that stand on them.
/// No production behaviour is changed or asserted beyond the existing <see cref="OriginalLio.LoadRogue"/>
/// and <see cref="StationDefinition.FromJson"/> APIs; no meaning is assigned to the raw type fields.
/// LIO tests are Skipped without the pinned original assets; the shipped-JSON tests always run.
/// </summary>
public sealed class LioSitePinsTests
{
    private const string NorthernCrossText =
        "Northern Cross SpaceDock.  This is the first SpaceDock to occupy this sector and thus it is VERY old.";

    private static StationDefinition LoadStation() =>
        StationDefinition.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json")));

    private static OriginalLioObject Row(IReadOnlyList<OriginalLioObject> rows, int row) =>
        Assert.Single(rows, r => r.Row == row);

    private static void AssertTypeFieldsMatchRecord(OriginalLioObject row)
    {
        // TypeFields is Record.Fields after the 10 common header fields: TypeFields[n - 10] is f[n].
        Assert.Equal(row.Record.FieldCount - OriginalLio.CommonFieldCount, row.TypeFields.Count);
        for (var n = OriginalLio.CommonFieldCount; n < row.Record.FieldCount; n++)
        {
            Assert.Equal(row.Record.Value(n), row.TypeFields[n - OriginalLio.CommonFieldCount].Value);
            Assert.Equal(n, row.TypeFields[n - OriginalLio.CommonFieldCount].Index);
        }
    }

    private static void AssertHeader(OriginalLioObject row, int type, int id, string name,
        int x, int y, int width, int height, int fieldCount)
    {
        Assert.Equal(type, row.Record.Int(0).Value);
        Assert.Equal("v23", row.Version);
        Assert.Equal(id, row.Id);
        Assert.Equal(name, row.Name);
        Assert.Equal(x, row.X);
        Assert.Equal(y, row.Y);
        Assert.Equal(width, row.Width);
        Assert.Equal(height, row.Height);
        Assert.Equal(0, row.RelativeId);
        Assert.Equal(-3, row.HuntFrequency);
        Assert.Equal(fieldCount, row.Record.FieldCount);
        AssertTypeFieldsMatchRecord(row);
    }

    [RequiresOriginalAssetsFact]
    public void PinnedRows_AreExactlyOneEach_InFileOrder()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);

        // File order: the 1-based row number is the position in the returned list.
        Assert.Same(Row(rows, 21), rows[20]);
        Assert.Same(Row(rows, 22), rows[21]);
        Assert.Same(Row(rows, 24), rows[23]);

        // Exactly one row per pinned name and id; names and ids are unique across the whole file.
        Assert.Single(rows, r => r.Name == "TradingPostA");
        Assert.Single(rows, r => r.Name == "TradingPostB");
        Assert.Single(rows, r => r.Name == "NorthernCross");
        Assert.Single(rows, r => r.Id == 49);
        Assert.Single(rows, r => r.Id == 50);
        Assert.Single(rows, r => r.Id == 53);
        Assert.Equal(rows.Count, rows.Select(r => r.Name).Distinct().Count());
        Assert.Equal(rows.Count, rows.Select(r => r.Id).Distinct().Count());

        // Intervening row 23 is KillStationSpawn (id 52) and is not one of the pinned rows.
        var intervening = Row(rows, 23);
        Assert.Equal("KillStationSpawn", intervening.Name);
        Assert.Equal(52, intervening.Id);
        Assert.NotEqual(49, intervening.Id);
        Assert.NotEqual(50, intervening.Id);
        Assert.NotEqual(53, intervening.Id);
    }

    [RequiresOriginalAssetsFact]
    public void TradingPostA_Row21_RawFields()
    {
        var row = Row(OriginalLio.LoadRogue(OriginalAssets.Root!), 21);

        Assert.Equal(OriginalLioKind.Hide, row.Kind);
        AssertHeader(row, 5, 49, "TradingPostA", 4448, 20848, 0, 0, 28);
        Assert.Equal(1, row.Record.Int(10).Value);
        Assert.Equal(0, row.Record.Int(11).Value);
        Assert.Equal(0, row.Record.Int(12).Value);
        Assert.Equal(0, row.Record.Int(13).Value);
        Assert.Equal(-404, row.Record.Int(20).Value);
        Assert.Equal(-1, row.Record.Int(25).Value);
        // The same raw values through the TypeFields view.
        Assert.Equal(1, int.Parse(row.TypeFields[0].Value));
        Assert.Equal(-404, int.Parse(row.TypeFields[10].Value));
        Assert.Equal(-1, int.Parse(row.TypeFields[15].Value));
    }

    [RequiresOriginalAssetsFact]
    public void TradingPostB_Row22_RawFields()
    {
        var row = Row(OriginalLio.LoadRogue(OriginalAssets.Root!), 22);

        Assert.Equal(OriginalLioKind.Hide, row.Kind);
        AssertHeader(row, 5, 50, "TradingPostB", 28112, 7616, 0, 0, 28);
        Assert.Equal(1, row.Record.Int(10).Value);
        Assert.Equal(0, row.Record.Int(11).Value);
        Assert.Equal(0, row.Record.Int(12).Value);
        Assert.Equal(0, row.Record.Int(13).Value);
        Assert.Equal(-404, row.Record.Int(20).Value);
        Assert.Equal(-1, row.Record.Int(25).Value);
        Assert.Equal(1, int.Parse(row.TypeFields[0].Value));
        Assert.Equal(-404, int.Parse(row.TypeFields[10].Value));
        Assert.Equal(-1, int.Parse(row.TypeFields[15].Value));
    }

    [RequiresOriginalAssetsFact]
    public void NorthernCross_Row24_RawFields()
    {
        var row = Row(OriginalLio.LoadRogue(OriginalAssets.Root!), 24);

        Assert.Equal(OriginalLioKind.Text, row.Kind);
        AssertHeader(row, 8, 53, "NorthernCross", 26160, 3312, 1500, 1500, 13);
        Assert.Equal(4, row.Record.Int(10).Value);
        Assert.Equal(-1, row.Record.Int(11).Value);
        Assert.Equal(NorthernCrossText, row.Record.Value(12));
        Assert.Equal(NorthernCrossText, row.TypeFields[2].Value);
        Assert.Equal(12, row.TypeFields[2].Index);
    }

    [Fact]
    public void ShippedOutposts_ContainTheThreePinnedSites()
    {
        var station = LoadStation();

        var a = Assert.Single(station.Outposts, o => o.StationId == "trading_post_a");
        Assert.Equal("Trading Outpost A", a.Name);
        Assert.Equal(SiteServices.Trade, a.Service);
        Assert.Equal((4400f, 20800f), (a.X, a.Y));
        Assert.Equal(250f, a.DockRadius);
        Assert.Equal(21, a.LioRow);

        var b = Assert.Single(station.Outposts, o => o.StationId == "trading_post_b");
        Assert.Equal("Trading Outpost B", b.Name);
        Assert.Equal(SiteServices.Trade, b.Service);
        Assert.Equal((28064f, 7568f), (b.X, b.Y));
        Assert.Equal(250f, b.DockRadius);
        Assert.Equal(22, b.LioRow);

        var northernCross = Assert.Single(station.Outposts, o => o.StationId == "store_northern_cross");
        Assert.Equal("Northern Cross", northernCross.Name);
        Assert.Equal(SiteServices.Store, northernCross.Service);
        Assert.Equal((25880f, 3256f), (northernCross.X, northernCross.Y));
        Assert.Equal(150f, northernCross.DockRadius);
        Assert.Equal(24, northernCross.LioRow);
    }

    [RequiresOriginalAssetsFact]
    public void ShippedOutposts_CorrespondToPinnedLioRows()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var station = LoadStation();

        Assert.Equal("TradingPostA", Row(rows, 21).Name);
        Assert.Equal("TradingPostB", Row(rows, 22).Name);
        Assert.Equal("NorthernCross", Row(rows, 24).Name);

        // Trading posts stand 48 pixels in X and Y from their LIO point (OriginalMapBuilder's LIO offset);
        // Northern Cross stands inside LIO row 24's 1500x1500 area, not at the LIO-minus-48 point.
        var a = Assert.Single(station.Outposts, o => o.LioRow == 21);
        Assert.Equal((Row(rows, 21).X - 48, Row(rows, 21).Y - 48), (a.X, a.Y));
        var b = Assert.Single(station.Outposts, o => o.LioRow == 22);
        Assert.Equal((Row(rows, 22).X - 48, Row(rows, 22).Y - 48), (b.X, b.Y));
        var northernCross = Assert.Single(station.Outposts, o => o.LioRow == 24);
        Assert.Equal(24, northernCross.LioRow);
        Assert.InRange(northernCross.X, Row(rows, 24).X - 750f, Row(rows, 24).X + 750f);
        Assert.InRange(northernCross.Y, Row(rows, 24).Y - 750f, Row(rows, 24).Y + 750f);
        Assert.NotEqual((Row(rows, 24).X - 48f, Row(rows, 24).Y - 48f), (northernCross.X, northernCross.Y));
    }

    [RequiresOriginalAssetsFact]
    public void MixedKindRows_LoadTogether_WithDistinctFieldCounts()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);

        // Hide rows 21, 22 and 23 (28 fields each) and Text row 24 (13 fields) coexist in one load.
        Assert.Equal((OriginalLioKind.Hide, 28), (Row(rows, 21).Kind, Row(rows, 21).Record.FieldCount));
        Assert.Equal((OriginalLioKind.Hide, 28), (Row(rows, 22).Kind, Row(rows, 22).Record.FieldCount));
        Assert.Equal((OriginalLioKind.Hide, 28), (Row(rows, 23).Kind, Row(rows, 23).Record.FieldCount));
        Assert.Equal((OriginalLioKind.Text, 13), (Row(rows, 24).Kind, Row(rows, 24).Record.FieldCount));
        // Same kind and field count do not imply the same pin: row 23 differs in id and name.
        Assert.NotEqual(Row(rows, 22).Id, Row(rows, 23).Id);
        Assert.NotEqual(Row(rows, 22).Name, Row(rows, 23).Name);
    }

    [Fact]
    public void Parse_RejectsWrongVersionUnknownTypeAndShortHeader()
    {
        static IReadOnlyList<OriginalLioObject> Parse(string text) =>
            OriginalLio.Parse(Encoding.Latin1.GetBytes(text), "Rogue.lio");

        // Valid boundary: exactly the 10 common header fields parses, with no type fields.
        var valid = Assert.Single(Parse("5,v23,49,TradingPostA,4448,20848,0,0,0,-3"));
        Assert.Equal(OriginalLioKind.Hide, valid.Kind);
        Assert.Empty(valid.TypeFields);

        Assert.Throws<OriginalDataFormatException>(() => Parse("5,v22,49,TradingPostA,4448,20848,0,0,0,-3"));
        Assert.Throws<OriginalDataFormatException>(() => Parse("99,v23,49,TradingPostA,4448,20848,0,0,0,-3"));
        Assert.Throws<OriginalDataFormatException>(() => Parse("5,v23,49"));
    }

    [Fact]
    public void Parse_RejectsMixedValidAndInvalidType_WithoutMutatingInput()
    {
        // A valid first line does not rescue an invalid second line; the input bytes are unchanged.
        var input = Encoding.Latin1.GetBytes(
            "5,v23,49,TradingPostA,4448,20848,0,0,0,-3\n99,v23,50,TradingPostB,28112,7616,0,0,0,-3");
        var before = input.ToArray();
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(input, "Rogue.lio"));
        Assert.Equal(before, input);
    }

    [RequiresOriginalAssetsFact]
    public void PinnedRow_FieldBeyondCount_Throws()
    {
        var row = Row(OriginalLio.LoadRogue(OriginalAssets.Root!), 21);
        Assert.Throws<OriginalDataFormatException>(() => row.Record.Value(28));
        Assert.Throws<OriginalDataFormatException>(() => row.Record.Value(-1));
        var text = Row(OriginalLio.LoadRogue(OriginalAssets.Root!), 24);
        Assert.Throws<OriginalDataFormatException>(() => text.Record.Value(13));
    }

    [Fact]
    public void ShippedOutposts_HaveNoDuplicateStationIdOrLioRow()
    {
        var station = LoadStation();

        Assert.Equal(station.Outposts.Count, station.Outposts.Select(o => o.StationId).Distinct().Count());
        var pinnedRows = station.Outposts.Where(o => o.LioRow is 21 or 22 or 24).Select(o => o.LioRow).ToArray();
        Assert.Equal([21, 22, 24], pinnedRows.OrderBy(r => r).ToArray());
        var nonZeroRows = station.Outposts.Where(o => o.LioRow != 0).Select(o => o.LioRow).ToArray();
        Assert.Equal(nonZeroRows.Length, nonZeroRows.Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedLoads_ReturnEqualPins_WithoutMutation()
    {
        var first = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var second = OriginalLio.LoadRogue(OriginalAssets.Root!);

        Assert.NotSame(first, second);
        Assert.Equal(first.Count, second.Count);
        foreach (var rowNumber in new[] { 21, 22, 24 })
        {
            var a = Row(first, rowNumber);
            var b = Row(second, rowNumber);
            Assert.Equal((a.Kind, a.Version, a.Id, a.Name, a.X, a.Y, a.Width, a.Height, a.RelativeId, a.HuntFrequency),
                (b.Kind, b.Version, b.Id, b.Name, b.X, b.Y, b.Width, b.Height, b.RelativeId, b.HuntFrequency));
            Assert.Equal(a.Record.FieldCount, b.Record.FieldCount);
            Assert.Equal(a.TypeFields.Select(f => f.Value), b.TypeFields.Select(f => f.Value));
        }

        // Re-reading the shipped JSON likewise yields the same three entries, in order.
        var firstStation = LoadStation();
        var secondStation = LoadStation();
        Assert.NotSame(firstStation, secondStation);
        Assert.Equal(
            firstStation.Outposts.Where(o => o.LioRow is 21 or 22 or 24).Select(o => (o.StationId, o.Name, o.Service, o.X, o.Y, o.DockRadius, o.LioRow)),
            secondStation.Outposts.Where(o => o.LioRow is 21 or 22 or 24).Select(o => (o.StationId, o.Name, o.Service, o.X, o.Y, o.DockRadius, o.LioRow)));
    }
}
