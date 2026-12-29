using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

// Independent blind tests for PR 183 (RT-F066), written from the H-provided
// expected behaviour only. Row table: (row, id, name, x, y, width, height, f[10], f[13], f[14], f[19]).
public class BlindTest183BackgroundTests
{
    private static readonly (int Row, int Id, string Name, int X, int Y, int Width, int Height, int F10, string Group, string Member, int F19)[] Expected =
    [
        (1, 2, "Planets - Jupiter", 7824, 5504, 0, 0, 35, "Planets", "jupiter", 0),
        (2, 31, "Planets - Mars", 7408, 10848, 0, 0, 35, "Planets", "mars", -5),
        (3, 32, "LNebula2", 12077, 8726, 0, 0, 30, "BackgroundSprites", "Lnebula2", -20),
        (4, 33, "Planets - Moon1", 15376, 5056, 0, 0, 35, "Planets", "moon1", -2),
        (5, 34, "Planets - Moon0", 8688, 7168, 0, 0, 40, "Planets", "moon0", -7),
    ];

    private static void AssertRow(OriginalLioObject row, (int Row, int Id, string Name, int X, int Y, int Width, int Height, int F10, string Group, string Member, int F19) e)
    {
        Assert.Equal(OriginalLioKind.Parallax, row.Kind);
        Assert.Equal("v23", row.Version);
        Assert.Equal(21, row.Record.FieldCount);
        Assert.Equal(e.Row, row.Row);
        Assert.Equal(e.Id, row.Id);
        Assert.Equal(e.Name, row.Name);
        Assert.Equal(e.X, row.X);
        Assert.Equal(e.Y, row.Y);
        Assert.Equal(e.Width, row.Width);
        Assert.Equal(e.Height, row.Height);
        Assert.Equal(e.F10, row.Record.Int(10).Value);
        Assert.Equal(e.Group, row.Record.Value(13));
        Assert.Equal(e.Member, row.Record.Value(14));
        Assert.Equal(e.F19, row.Record.Int(19).Value);
    }

    [Fact]
    public void Parse_SyntheticFiveParallaxRows_ReturnsExactlyThemInOrderWithRawFields()
    {
        var lines = Expected.Select(e => string.Join(",",
            "9", "v23", e.Id.ToString(), $"\"{e.Name}\"", e.X, e.Y, e.Width, e.Height, "0", "-3",
            e.F10, "111", "12", e.Group, e.Member, "0", "0", "0", "0", e.F19, "0"));
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(string.Join("\n", lines) + "\n"), "blind.lio");

        Assert.Equal(5, rows.Count);
        for (var i = 0; i < Expected.Length; i++) AssertRow(rows[i], Expected[i]);
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogue_RealAssets_ParallaxRowsAreExactlyTheFivePinnedRows()
    {
        var parallax = OriginalLio.LoadRogue(OriginalAssets.Root!).Where(r => r.Kind == OriginalLioKind.Parallax).ToArray();

        Assert.Equal(5, parallax.Length);
        for (var i = 0; i < Expected.Length; i++) AssertRow(parallax[i], Expected[i]);
    }

    [Theory]
    [InlineData("9,v24,2,\"Planets - Jupiter\",7824,5504,0,0,0,-3,35,35,1,Planets,jupiter,0,0,0,0,0,0")]
    [InlineData("99,v23,2,\"Planets - Jupiter\",7824,5504,0,0,0,-3,35,35,1,Planets,jupiter,0,0,0,0,0,0")]
    [InlineData("9,v23,2,\"Planets - Jupiter\",7824,5504")]
    [InlineData("9,v23,2,\"Planets - Jupiter\",notanint,5504,0,0,0,-3,35,35,1,Planets,jupiter,0,0,0,0,0,0")]
    public void Parse_InvalidRows_Throw(string line)
    {
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(Encoding.Latin1.GetBytes(line + "\n"), "bad.lio"));
    }

    private static string DocumentJson(int schemaVersion = OriginalBackgroundDocument.SchemaVersion,
        string commit = OriginalBackgroundDocument.CanonicalCommit,
        string objectsJson = "")
    {
        var objects = string.IsNullOrEmpty(objectsJson) ? string.Join(",", Expected.Select((e, i) => ObjectJson(e, i))) : objectsJson;
        return $"{{\"schemaVersion\":{schemaVersion},\"canonicalCommit\":\"{commit}\",\"objects\":[{objects}]}}";
    }

    private static string ObjectJson(
        (int Row, int Id, string Name, int X, int Y, int Width, int Height, int F10, string Group, string Member, int F19) e,
        int index, int width = 10, int height = 20, int rowCount = 1, int columnCount = 2, int frameCount = 2, string? png = null)
        => $"{{\"row\":{e.Row},\"id\":{e.Id},\"name\":\"{e.Name}\",\"x\":{e.X},\"y\":{e.Y},\"width\":{width},\"height\":{height}," +
           $"\"f10\":{e.F10},\"group\":\"{e.Group}\",\"member\":\"{e.Member}\",\"f19\":{e.F19},\"archive\":\"blo/{e.Group.ToLowerInvariant()}.blo\"," +
           $"\"png\":\"{png ?? $"{e.Group}/{e.Member}.png"}\",\"pngSha256\":\"abc\",\"rowCount\":{rowCount},\"columnCount\":{columnCount}," +
           $"\"frameCount\":{frameCount},\"animationTime\":100}}";

    [Fact]
    public void BackgroundDocument_ValidFiveObjectDocument_PreservesOrderAndRawF10F19()
    {
        var doc = OriginalBackgroundDocument.Parse(DocumentJson());

        Assert.Equal(5, doc.Count);
        Assert.Equal(OriginalBackgroundDocument.SchemaVersion, doc.SchemaVersionValue);
        Assert.Equal(OriginalBackgroundDocument.CanonicalCommit, doc.CanonicalCommitValue);
        for (var i = 0; i < Expected.Length; i++)
        {
            var o = doc.Objects[i];
            var e = Expected[i];
            Assert.Equal((e.Row, e.Id, e.Name, e.X, e.Y, e.F10, e.Group, e.Member, e.F19),
                (o.Row, o.Id, o.Name, o.X, o.Y, o.F10, o.Group, o.Member, o.F19));
        }
        // Atlas size implied by cell (10x20) and grid 1 row x 2 columns.
        Assert.Equal((20L, 20L), doc.Objects[0].AtlasSize);
        Assert.True(OriginalBackgroundDocument.HasAtlasSize(doc.Objects[0], 20, 20));
        Assert.False(OriginalBackgroundDocument.HasAtlasSize(doc.Objects[0], 10, 20));
        Assert.False(OriginalBackgroundDocument.HasAtlasSize(doc.Objects[0], 20, 10));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(0)]
    public void BackgroundDocument_WrongSchemaVersion_IsRejected(int schemaVersion) =>
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson(schemaVersion: schemaVersion)));

    [Fact]
    public void BackgroundDocument_WrongCommit_IsRejected() =>
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson(commit: new string('0', 40))));

    [Fact]
    public void BackgroundDocument_EmptyObjects_IsRejected() =>
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(
            $"{{\"schemaVersion\":{OriginalBackgroundDocument.SchemaVersion},\"canonicalCommit\":\"{OriginalBackgroundDocument.CanonicalCommit}\",\"objects\":[]}}"));

    [Fact]
    public void BackgroundDocument_NonIncreasingRow_IsRejected()
    {
        var objects = string.Join(",", Expected.Select((e, i) => ObjectJson(e with { Row = 3 }, i)));
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(DocumentJson(objectsJson: objects)));
    }

    [Fact]
    public void BackgroundDocument_ZeroDimensionOrExcessiveFrameCount_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(
            DocumentJson(objectsJson: ObjectJson(Expected[0], 0, width: 0))));
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(
            DocumentJson(objectsJson: ObjectJson(Expected[0], 0, rowCount: 1, columnCount: 1, frameCount: 2))));
    }

    [Fact]
    public void BackgroundDocument_UnsafePngPath_IsRejected() =>
        Assert.Throws<InvalidOperationException>(() => OriginalBackgroundDocument.Parse(
            DocumentJson(objectsJson: ObjectJson(Expected[0], 0, png: "../jupiter.png"))));

    [Fact]
    public void BackgroundDocument_MalformedJson_ThrowsJsonException() =>
        Assert.Throws<System.Text.Json.JsonException>(() => OriginalBackgroundDocument.Parse("{not json"));

    [Theory]
    [InlineData("Planets/jupiter.png", true)]
    [InlineData("a.png", true)]
    [InlineData("../jupiter.png", false)]
    [InlineData("/jupiter.png", false)]
    [InlineData(@"Planets\jupiter.png", false)]
    [InlineData("C:/jupiter.png", false)]
    [InlineData("", false)]
    [InlineData("Planets//jupiter.png", false)]
    [InlineData("./jupiter.png", false)]
    public void IsSafeRelativePath_EnforcesPlainRelativePaths(string relative, bool expected) =>
        Assert.Equal(expected, OriginalBackgroundDocument.IsSafeRelativePath(relative));
}
