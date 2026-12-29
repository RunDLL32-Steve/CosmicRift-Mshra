using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F066 drawing-slice data pin: the five type-9 (Parallax) rows of the canonical Rogue.lio, read through
/// <see cref="OriginalLio"/>. f[10] and raw f[19] are pinned verbatim; their meaning is not claimed.
/// </summary>
public sealed class OriginalBackgroundTests
{
    // (row, id, name, x, y, width, height, f[10], f[13] group, f[14] member, f[19] raw)
    private static readonly (int Row, int Id, string Name, int X, int Y, int Width, int Height, int F10, string Group, string Member, int F19)[] Expected =
    [
        (1, 2, "Planets - Jupiter", 7824, 5504, 0, 0, 35, "Planets", "jupiter", 0),
        (2, 31, "Planets - Mars", 7408, 10848, 0, 0, 35, "Planets", "mars", -5),
        (3, 32, "LNebula2", 12077, 8726, 0, 0, 30, "BackgroundSprites", "Lnebula2", -20),
        (4, 33, "Planets - Moon1", 15376, 5056, 0, 0, 35, "Planets", "moon1", -2),
        (5, 34, "Planets - Moon0", 8688, 7168, 0, 0, 40, "Planets", "moon0", -7),
    ];

    [RequiresOriginalAssetsFact]
    public void RogueLioFirstFiveRowsAreThePinnedType9BackgroundSprites()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(5, rows.Take(5).Count(o => o.Kind == OriginalLioKind.Parallax));
        foreach (var (expected, actual) in Expected.Zip(rows.Take(5)))
        {
            Assert.Equal(OriginalLioKind.Parallax, actual.Kind);
            Assert.Equal("v23", actual.Version);
            Assert.Equal(21, actual.Record.FieldCount);
            Assert.Equal(
                (expected.Row, expected.Id, expected.Name, expected.X, expected.Y, expected.Width, expected.Height,
                    actual.Record.Int(10).Value, actual.Record.Value(13), actual.Record.Value(14), actual.Record.Int(19).Value),
                (expected.Row, expected.Id, expected.Name, expected.X, expected.Y, expected.Width, expected.Height,
                    expected.F10, expected.Group, expected.Member, expected.F19));
        }
    }

    [Fact]
    public void SyntheticType9RowKeepsItsRawTypeFields()
    {
        const string text = "9,v23,31,\"Planets - Mars\",7408,10848,0,0,0,-3,35,35,1,Planets,mars,0,0,0,0,-5,0\r\n";
        var row = Assert.Single(OriginalLio.Parse(Encoding.Latin1.GetBytes(text), "t.lio"));
        Assert.Equal((OriginalLioKind.Parallax, "v23", 31, "Planets - Mars", 7408, 10848, 0, 0), (row.Kind, row.Version, row.Id, row.Name, row.X, row.Y, row.Width, row.Height));
        Assert.Equal(21, row.Record.FieldCount);
        Assert.Equal(35, row.Record.Int(10).Value);
        Assert.Equal(("Planets", "mars"), (row.Record.Value(13), row.Record.Value(14)));
        Assert.Equal(-5, row.Record.Int(19).Value);
    }
}
