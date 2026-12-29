using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Independent blind tests for RT-F066, written from the H-try specification only:
/// five type-9 (Parallax), v23, 21-field rows 1-5 in Rogue.lio with pinned raw values.
/// Kept from blind test 1/4 of PR 183; see the fix for the staged-document tests.
/// </summary>
public sealed class BlindRtF066BackgroundTests
{
    // (row, name, id, x, y, f[10], group f[13], member f[14], raw f[19])
    private static readonly (int Row, string Name, int Id, int X, int Y, int F10, string Group, string Member, int F19)[] Expected =
    [
        (1, "Planets - Jupiter", 2, 7824, 5504, 35, "Planets", "jupiter", 0),
        (2, "Planets - Mars", 31, 7408, 10848, 35, "Planets", "mars", -5),
        (3, "LNebula2", 32, 12077, 8726, 30, "BackgroundSprites", "Lnebula2", -20),
        (4, "Planets - Moon1", 33, 15376, 5056, 35, "Planets", "moon1", -2),
        (5, "Planets - Moon0", 34, 8688, 7168, 40, "Planets", "moon0", -7),
    ];

    private static string SyntheticRow(string name, int id, int x, int y, int f10, string group, string member, int f19)
    {
        // 21 fields: f[0]=9, f[1]=v23, f[2]=id, f[3]=name, f[4..7]=x/y/w/h (w=h=0),
        // f[8]=0, f[9]=0, f[10]=f10, f[11]=0, f[12]=0, f[13]=group, f[14]=member,
        // f[15..18]=0, f[19]=f19, f[20]=0.
        return string.Join(",",
            "9", "v23", id.ToString(), $"\"{name}\"", x.ToString(), y.ToString(), "0", "0", "0", "0",
            f10.ToString(), "0", "0", group, member, "0", "0", "0", "0", f19.ToString(), "0");
    }

    private static void AssertRow(OriginalLioObject row, (int Row, string Name, int Id, int X, int Y, int F10, string Group, string Member, int F19) e)
    {
        Assert.Equal(e.Row, row.Row);
        Assert.Equal(OriginalLioKind.Parallax, row.Kind);
        Assert.Equal("v23", row.Version);
        Assert.Equal(e.Id, row.Id);
        Assert.Equal(e.Name, row.Name);
        Assert.Equal((e.X, e.Y, 0, 0), (row.X, row.Y, row.Width, row.Height));
        Assert.Equal(21, row.Record.FieldCount);
        Assert.Equal(11, row.TypeFields.Count);
        Assert.Equal(e.F10, row.Record.Int(10).Value);
        Assert.Equal(e.Group, row.Record.Value(13));
        Assert.Equal(e.Member, row.Record.Value(14));
        // f[19] kept raw, uninterpreted: negative values stay negative, 0 stays 0.
        Assert.Equal(e.F19, row.Record.Int(19).Value);
        Assert.Equal(e.F19 < 0, row.Record.Int(19).IsNegativeSentinel);
        // TypeFields are f[10] onward, in order.
        Assert.Equal(e.F10.ToString(), row.TypeFields[0].Value);
        Assert.Equal(e.Group, row.TypeFields[3].Value);
        Assert.Equal(e.Member, row.TypeFields[4].Value);
        Assert.Equal(e.F19.ToString(), row.TypeFields[9].Value);
    }

    [Fact]
    public void SyntheticParallaxRowsParseToPinnedRawValuesInOrder()
    {
        var text = string.Join("\r\n", Expected.Select(e => SyntheticRow(e.Name, e.Id, e.X, e.Y, e.F10, e.Group, e.Member, e.F19))) + "\r\n";
        var rows = OriginalLio.Parse(System.Text.Encoding.Latin1.GetBytes(text), "blind.lio");
        Assert.Equal(5, rows.Count);
        for (var i = 0; i < Expected.Length; i++) AssertRow(rows[i], Expected[i]);
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogueReturnsExactlyFiveParallaxRows1To5WithPinnedValues()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var parallax = rows.Where(r => r.Kind == OriginalLioKind.Parallax).ToArray();
        Assert.Equal(5, parallax.Length);
        for (var i = 0; i < Expected.Length; i++) AssertRow(parallax[i], Expected[i]);
        // Rows 1-5 of the file are the parallax rows, in file order.
        Assert.Equal(Expected.Select(e => e.Row), rows.Take(5).Select(r => r.Row));
        Assert.All(parallax, r => Assert.Equal(9, r.Record.Int(0).Value));
    }

    [Theory]
    [InlineData("11,v23,1,\"x\",0,0,0,0,0,0\r\n")]              // unknown LIO type
    [InlineData("9,v25,1,\"x\",0,0,0,0,0,0\r\n")]               // unsupported version
    [InlineData("9,v23,1,\"x\",zero,0,0,0,0,0\r\n")]            // non-integer x
    public void InvalidParallaxRowsAreRejected(string text)
    {
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(Encoding.Latin1.GetBytes(text), "bad.lio"));
    }

    [Fact]
    public void RowWithFewerThanTenFieldsIsRejected()
    {
        Assert.Throws<OriginalDataFormatException>(() =>
            OriginalLio.Parse(Encoding.Latin1.GetBytes("9,v23,1,\"x\",0,0,0,0\r\n"), "bad.lio"));
    }

    [Fact]
    public void EmptyAndBlankOnlyInputParsesToNoRows()
    {
        Assert.Empty(OriginalLio.Parse(Array.Empty<byte>(), "empty.lio"));
        Assert.Empty(OriginalLio.Parse(Encoding.Latin1.GetBytes("\r\n\r\n"), "blank.lio"));
    }

    [Fact]
    public void BlankLinesStillCountTowardRowNumbers()
    {
        var text = SyntheticRow("A", 1, 0, 0, 35, "Planets", "jupiter", 0) + "\r\n\r\n" +
                   SyntheticRow("B", 2, 1, 2, 30, "BackgroundSprites", "Lnebula2", -1) + "\r\n";
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(text), "gaps.lio");
        Assert.Equal(2, rows.Count);
        Assert.Equal((1, 3), (rows[0].Row, rows[1].Row));
    }

    [Fact]
    public void NullRecordsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => OriginalLio.FromRecords(null!));
    }
}
