using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F287..RT-F291: the five type 9 (Parallax) rows of the pinned LIO/Rogue.lio, read through
/// <see cref="OriginalParallax"/>. Type fields f[10]..f[20] are pinned raw; f[10], f[11] and f[19]
/// carry no claimed meaning. No rendering is tested or implied.
/// </summary>
public sealed class OriginalParallaxTests
{
    private static IReadOnlyList<OriginalParallax> Rows() => OriginalParallax.LoadRogue(OriginalAssets.Root!);

    private static OriginalLioObject ParseOne(string line) =>
        Assert.Single(OriginalLio.Parse(Encoding.Latin1.GetBytes(line + "\r\n"), "t.lio"));

    private static OriginalLioObject[] ParseAll(string text) =>
        OriginalLio.Parse(Encoding.Latin1.GetBytes(text), "t.lio").ToArray();

    private static string ValidParallaxLine(
        int rowId = 99, string name = "\"Test - Sprite\"", int x = 100, int y = 200, int width = 0, int height = 0,
        int relativeId = 0, int huntFrequency = -3, string typeFields = "35,35,1,Planets,test,0,0,0,0,-3,0") =>
        $"9,v23,{rowId},{name},{x},{y},{width},{height},{relativeId},{huntFrequency},{typeFields}";

    private static void AssertRow(
        OriginalParallax actual, int row, int id, string name, int x, int y, int width, int height,
        int relativeId, int huntFrequency, string[] typeFieldValues)
    {
        Assert.Equal(
            (row, id, name, x, y, width, height, relativeId, huntFrequency),
            (actual.Row, actual.Id, actual.Name, actual.X, actual.Y, actual.Width, actual.Height, actual.RelativeId, actual.HuntFrequency));
        Assert.Equal(11, actual.TypeFields.Count);
        Assert.Equal(typeFieldValues, actual.TypeFields.Select(f => f.Value).ToArray());
        Assert.Equal(Enumerable.Range(10, 11), actual.TypeFields.Select(f => f.Index).ToArray());
    }

    // E1: exactly five rows, in file order, from the hash-verified Rogue.lio.

    [RequiresOriginalAssetsFact]
    public void LoadRogue_ReturnsExactlyFiveRows_InFileOrder()
    {
        var rows = Rows();
        Assert.Equal(5, rows.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, rows.Select(r => r.Row).ToArray());
        Assert.Equal(new[] { 2, 31, 32, 33, 34 }, rows.Select(r => r.Id).ToArray());
        Assert.All(rows, r => Assert.Equal(OriginalParallax.FieldCount, r.TypeFields.Count + OriginalLio.CommonFieldCount));
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogue_RepeatedCallsReturnEqualRows()
    {
        var first = Rows();
        var second = Rows();
        Assert.Equal(first.Select(r => (r.Row, r.Id, r.Name, r.X, r.Y, r.Width, r.Height, r.RelativeId, r.HuntFrequency)),
            second.Select(r => (r.Row, r.Id, r.Name, r.X, r.Y, r.Width, r.Height, r.RelativeId, r.HuntFrequency)));
        Assert.Equal(first.Select(r => r.TypeFields.Select(f => f.Value).ToArray()),
            second.Select(r => r.TypeFields.Select(f => f.Value).ToArray()));
    }

    // E2: header + TypeFields aligned to source fields f[10+i], raw and uninterpreted.

    [RequiresOriginalAssetsFact]
    public void LoadRogue_TypeFieldsAlignWithSourceFields()
    {
        foreach (var row in Rows())
        {
            Assert.Equal(11, row.TypeFields.Count);
            Assert.Equal(Enumerable.Range(10, 11), row.TypeFields.Select(f => f.Index).ToArray());
        }
    }

    [Fact]
    public void From_PreservesEveryRawTypeFieldVerbatim()
    {
        var row = OriginalParallax.From(ParseOne(ValidParallaxLine(
            rowId: 42, name: "\"Distinct - Sprite\"", x: 111, y: 222, width: 33, height: 44, relativeId: 5, huntFrequency: -6,
            typeFields: "111,-222,7,Planets,jupiter,15,-16,17,18,-999,20")));
        AssertRow(row, 1, 42, "Distinct - Sprite", 111, 222, 33, 44, 5, -6,
            new[] { "111", "-222", "7", "Planets", "jupiter", "15", "-16", "17", "18", "-999", "20" });
    }

    [Fact]
    public void From_PreservesNonIntegerTypeFieldsVerbatim()
    {
        var row = OriginalParallax.From(ParseOne(ValidParallaxLine(typeFields: "not-a-number,35,1,Planets,test,0,0,0,0,-3,0")));
        Assert.Equal("not-a-number", row.TypeFields[0].Value);
        Assert.Equal(11, row.TypeFields.Count);
    }

    // E4..E8: the five pinned rows exactly.

    [RequiresOriginalAssetsFact]
    public void Row1_MatchesPinnedValues()
    {
        AssertRow(Rows()[0], 1, 2, "Planets - Jupiter", 7824, 5504, 0, 0, 0, -3,
            new[] { "35", "35", "1", "Planets", "jupiter", "0", "0", "0", "0", "0", "0" });
    }

    [RequiresOriginalAssetsFact]
    public void Row2_MatchesPinnedValues()
    {
        AssertRow(Rows()[1], 2, 31, "Planets - Mars", 7408, 10848, 0, 0, 0, -3,
            new[] { "35", "35", "1", "Planets", "mars", "0", "0", "0", "0", "-5", "0" });
    }

    [RequiresOriginalAssetsFact]
    public void Row3_MatchesPinnedValues()
    {
        AssertRow(Rows()[2], 3, 32, "LNebula2", 12077, 8726, 0, 0, 0, -3,
            new[] { "30", "30", "1", "BackgroundSprites", "Lnebula2", "0", "0", "0", "0", "-20", "0" });
    }

    [RequiresOriginalAssetsFact]
    public void Row4_MatchesPinnedValues()
    {
        AssertRow(Rows()[3], 4, 33, "Planets - Moon1", 15376, 5056, 0, 0, 0, -3,
            new[] { "35", "35", "1", "Planets", "moon1", "0", "0", "0", "0", "-2", "0" });
    }

    [RequiresOriginalAssetsFact]
    public void Row5_MatchesPinnedValues()
    {
        AssertRow(Rows()[4], 5, 34, "Planets - Moon0", 8688, 7168, 0, 0, 0, -3,
            new[] { "40", "40", "1", "Planets", "moon0", "0", "0", "0", "0", "-7", "0" });
    }

    // E9: rejection of non-Parallax kinds and wrong field counts.

    [Fact]
    public void From_RejectsNonParallaxRow()
    {
        // Type 4 (WarpField), 18 fields.
        var warp = ParseOne("4,v23,1,\"Cold Harbor SpawnA\",1936,1776,300,250,0,-3,0,500,0,500,0,2,0,\"\"");
        var ex = Assert.Throws<OriginalDataException>(() => OriginalParallax.From(warp));
        Assert.Contains("not a Parallax", ex.Message);
    }

    [Fact]
    public void From_RejectsParallaxRowWithTooFewFields()
    {
        var shortRow = ParseOne(ValidParallaxLine(typeFields: "35,35,1,Planets,test,0,0,0,0,-3")); // 20 fields
        Assert.Throws<OriginalDataFormatException>(() => OriginalParallax.From(shortRow));
    }

    [Fact]
    public void From_RejectsParallaxRowWithTooManyFields()
    {
        var longRow = ParseOne(ValidParallaxLine(typeFields: "35,35,1,Planets,test,0,0,0,0,-3,0,99")); // 22 fields
        Assert.Throws<OriginalDataFormatException>(() => OriginalParallax.From(longRow));
    }

    [Fact]
    public void From_RejectsNullRow()
    {
        Assert.Throws<ArgumentNullException>(() => OriginalParallax.From(null!));
    }

    [Fact]
    public void FromLio_RejectsParallaxRowWithWrongFieldCount()
    {
        var rows = ParseAll(ValidParallaxLine() + "\r\n" +
            ValidParallaxLine(rowId: 100, typeFields: "35,35,1,Planets,test,0,0,0,0,-3") + "\r\n");
        Assert.Throws<OriginalDataFormatException>(() => OriginalParallax.FromLio(rows));
    }

    [Fact]
    public void FromLio_ReturnsOnlyParallaxRows_InFileOrder()
    {
        var rows = ParseAll(
            "4,v23,1,\"Cold Harbor SpawnA\",1936,1776,300,250,0,-3,0,500,0,500,0,2,0,\"\"\r\n" +
            ValidParallaxLine(rowId: 11, name: "\"First\"") + "\r\n" +
            "5,v23,12,\"Hide\",10,20,0,0,0,-3,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18\r\n" +
            ValidParallaxLine(rowId: 22, name: "\"Second\"") + "\r\n");
        var parallax = OriginalParallax.FromLio(rows);
        Assert.Equal(new[] { 11, 22 }, parallax.Select(r => r.Id).ToArray());
        Assert.Equal(new[] { "First", "Second" }, parallax.Select(r => r.Name).ToArray());
    }

    [Fact]
    public void FromLio_EmptyInputReturnsEmptyAndNullInputThrows()
    {
        Assert.Empty(OriginalParallax.FromLio(Array.Empty<OriginalLioObject>()));
        Assert.Throws<ArgumentNullException>(() => OriginalParallax.FromLio(null!));
    }

    // Mixed / duplicate / repeated / shared / ids / text hardening.

    [Fact]
    public void FromLio_DuplicateRowsAreReturnedTwice_NotDeduplicated()
    {
        var rows = ParseAll(ValidParallaxLine() + "\r\n" + ValidParallaxLine() + "\r\n");
        var parallax = OriginalParallax.FromLio(rows);
        Assert.Equal(2, parallax.Count);
        Assert.Equal(new[] { 1, 2 }, parallax.Select(r => r.Row).ToArray());
        Assert.Equal(new[] { 99, 99 }, parallax.Select(r => r.Id).ToArray());
    }

    [Fact]
    public void FromLio_TwoRowsWithSameIdAreBothKept()
    {
        var rows = ParseAll(ValidParallaxLine(rowId: 99, name: "\"One\"") + "\r\n" +
            ValidParallaxLine(rowId: 99, name: "\"Two\"") + "\r\n");
        var parallax = OriginalParallax.FromLio(rows);
        Assert.Equal(2, parallax.Count);
        Assert.Equal(new[] { "One", "Two" }, parallax.Select(r => r.Name).ToArray());
    }

    [Fact]
    public void From_RepeatedCallsGiveEqualResults()
    {
        var source = ParseOne(ValidParallaxLine());
        var first = OriginalParallax.From(source);
        var second = OriginalParallax.From(source);
        Assert.Equal(
            (first.Row, first.Id, first.Name, first.X, first.Y, first.Width, first.Height, first.RelativeId, first.HuntFrequency),
            (second.Row, second.Id, second.Name, second.X, second.Y, second.Width, second.Height, second.RelativeId, second.HuntFrequency));
        Assert.Equal(first.TypeFields.Select(f => f.Value), second.TypeFields.Select(f => f.Value));
    }

    [Fact]
    public void From_ReturnedTypeFieldsIsASnapshot()
    {
        var source = ParseOne(ValidParallaxLine());
        var first = OriginalParallax.From(source);
        Assert.NotSame(first.TypeFields, OriginalParallax.From(source).TypeFields);
        var asArray = Assert.IsType<RawField[]>(first.TypeFields);
        asArray[0] = asArray[0] with { Value = "mutated" };
        Assert.Equal("35", OriginalParallax.From(source).TypeFields[0].Value);
    }

    [Fact]
    public void FromLio_ReturnedListMutationDoesNotAffectNextCall()
    {
        var rows = ParseAll(ValidParallaxLine(rowId: 11) + "\r\n");
        var first = Assert.IsType<OriginalParallax[]>(OriginalParallax.FromLio(rows));
        first[0] = null!;
        Assert.Equal(11, OriginalParallax.FromLio(rows)[0].Id);
    }

    [Fact]
    public void From_NameAndTypeFieldTextAreCleanedTheSameWay()
    {
        var row = OriginalParallax.From(ParseOne(
            "9,v23,99,  \"Planets - Test\" ,100,200,0,0,0,-3,35,35,1,\"Planets\",\"test, with comma\",0,0,0,0,-3,0"));
        Assert.Equal("Planets - Test", row.Name);
        Assert.Equal("Planets", row.TypeFields[3].Value);
        Assert.True(row.TypeFields[3].WasQuoted);
        Assert.Equal("test, with comma", row.TypeFields[4].Value);
        Assert.True(row.TypeFields[4].WasQuoted);
    }

    [Fact]
    public void From_BlankLineBeforeRowStillReportsPhysicalRowNumber()
    {
        var row = Assert.Single(OriginalLio.Parse(Encoding.Latin1.GetBytes("\r\n" + ValidParallaxLine() + "\r\n"), "t.lio"));
        Assert.Equal(2, OriginalParallax.From(row).Row);
    }
}
