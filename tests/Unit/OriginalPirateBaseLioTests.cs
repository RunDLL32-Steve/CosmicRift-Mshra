using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F306 (data/reference pin only): the raw LIO/Rogue.lio row 20 (Pirate Base, Hide type 5, id 48,
/// f[20] == -403) through the existing unmodified <see cref="OriginalLio.LoadRogue"/> and
/// <see cref="OriginalLio.Parse"/>. No placement, controller, drop, team or presentation behaviour is added;
/// RT-F306 and RT-F060 stay unticked (native behaviour is card 120, needs-human).
/// </summary>
public sealed class OriginalPirateBaseLioTests
{
    // Raw line from the hash-verified pinned LIO/Rogue.lio (9782 bytes, sha256
    // 73d008c5168efa46f73eaccdd78c461a121d6ae281b6d2a5e95a73e43bec2f6a).
    private const string Row20 = "5,v23,48,\"Pirate Base\",0,0,2000,2000,6,-3,     0,48000,48000,1, 0,500,1000,99999, 1,1,-403, 0,0,Attention! A Pirate Base has been detected! All Pilots on Alert!,0,99999, 0,0";
    private const string Announcement = "Attention! A Pirate Base has been detected! All Pilots on Alert!";

    private static OriginalLioObject ParseOne(string text) =>
        Assert.Single(OriginalLio.Parse(Encoding.Latin1.GetBytes(text), "t.lio"));

    private static void AssertRow20(OriginalLioObject row, int expectedRow = 20)
    {
        Assert.Equal(expectedRow, row.Row);
        Assert.Equal((OriginalLioKind.Hide, "v23", 48, "Pirate Base", 0, 0, 2000, 2000, 6, -3),
            (row.Kind, row.Version, row.Id, row.Name, row.X, row.Y, row.Width, row.Height, row.RelativeId, row.HuntFrequency));
        Assert.Equal(28, row.Record.FieldCount);
        Assert.Equal("5", row.Record.Value(0));
        Assert.Equal("v23", row.Record.Value(1));
        Assert.Equal("48", row.Record.Value(2));
        Assert.Equal("Pirate Base", row.Record.Value(3));
        Assert.Equal(
            (0, 0, 2000, 2000, 6, -3, 0, 48000, 48000, 1, 0, 500, 1000,              99999, 1, 1, -403, 0, 0),
            (row.Record.Int(4).Value, row.Record.Int(5).Value, row.Record.Int(6).Value, row.Record.Int(7).Value,
             row.Record.Int(8).Value, row.Record.Int(9).Value, row.Record.Int(10).Value, row.Record.Int(11).Value,
             row.Record.Int(12).Value, row.Record.Int(13).Value, row.Record.Int(14).Value, row.Record.Int(15).Value,
             row.Record.Int(16).Value, row.Record.Int(17).Value, row.Record.Int(18).Value, row.Record.Int(19).Value,
             row.Record.Int(20).Value, row.Record.Int(21).Value, row.Record.Int(22).Value));
        Assert.Equal(Announcement, row.Record.Value(23));
        Assert.Equal((0, 99999, 0, 0),
            (row.Record.Int(24).Value, row.Record.Int(25).Value, row.Record.Int(26).Value, row.Record.Int(27).Value));
        Assert.Equal(18, row.TypeFields.Count);
        Assert.Equal(("0", "48000", "48000", "1"), (row.TypeFields[0].Value, row.TypeFields[1].Value, row.TypeFields[2].Value, row.TypeFields[3].Value));
        Assert.Equal(Announcement, row.TypeFields[13].Value);
        Assert.Throws<OriginalDataFormatException>(() => row.Record.Int(23));
    }

    [RequiresOriginalAssetsFact]
    public void Row20_IsPinnedExactly()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        Assert.Single(rows, r => r.Id == 48);
        AssertRow20(Assert.Single(rows, r => r.Row == 20));
    }

    [RequiresOriginalAssetsFact]
    public void Row20_F20Minus403_IsUniqueAmongHideRows()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var hides = rows.Where(r => r.Kind == OriginalLioKind.Hide).ToArray();
        Assert.Equal(42, hides.Length);
        // f[20] exists only on Hide (28-field) rows; shorter kinds have no index 20.
        var match = Assert.Single(hides, r => r.Record.Int(20).Value == -403);
        Assert.Equal(20, match.Row);
    }

    [Fact]
    public void LoadRogueUsesHashPinnedLioRogue()
    {
        Assert.Equal(new PinnedAsset("LIO/Rogue.lio", 9782, "73d008c5168efa46f73eaccdd78c461a121d6ae281b6d2a5e95a73e43bec2f6a"),
            OriginalLio.LioRogue);
        Assert.Equal(28, OriginalLio.RogueFieldCounts[OriginalLioKind.Hide]);
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogueTwice_GivesSameRow20Fields()
    {
        var first = OriginalLio.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 20);
        var second = OriginalLio.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 20);
        AssertRow20(first);
        AssertRow20(second);
        Assert.Equal(
            Enumerable.Range(0, 28).Select(i => first.Record.Value(i)).ToArray(),
            Enumerable.Range(0, 28).Select(i => second.Record.Value(i)).ToArray());
    }

    [Fact]
    public void SyntheticRow20_ParsesToPinnedValues()
    {
        AssertRow20(ParseOne(Row20), expectedRow: 1);
    }

    [Fact]
    public void SyntheticDifferentRelativeId_IsNotRow20()
    {
        var variant = Row20.Replace(",6,-3,", ",7,-3,");
        Assert.NotEqual(Row20, variant);
        var row = ParseOne(variant);
        Assert.Equal(7, row.Record.Int(8).Value);
        Assert.Equal(7, row.RelativeId);
        Assert.Equal(-403, row.Record.Int(20).Value);
        Assert.Equal(Announcement, row.Record.Value(23));
        Assert.NotEqual(6, row.Record.Int(8).Value);
    }

    [Fact]
    public void SyntheticDifferentAnnouncement_IsNotRow20()
    {
        var variant = Row20.Replace(Announcement, "A Pirate Base was detected.");
        Assert.NotEqual(Row20, variant);
        var row = ParseOne(variant);
        Assert.Equal("A Pirate Base was detected.", row.Record.Value(23));
        Assert.NotEqual(Announcement, row.Record.Value(23));
        Assert.Equal(6, row.Record.Int(8).Value);
        Assert.Equal(-403, row.Record.Int(20).Value);
    }

    [Fact]
    public void SyntheticSameValuesDifferentName_ParsesByValuesNotName()
    {
        var variant = Row20.Replace("\"Pirate Base\"", "\"Other Base\"");
        var row = ParseOne(variant);
        Assert.Equal("Other Base", row.Name);
        Assert.Equal(48, row.Id);
        Assert.Equal(6, row.Record.Int(8).Value);
        Assert.Equal(-403, row.Record.Int(20).Value);
        Assert.Equal(Announcement, row.Record.Value(23));
    }

    [Fact]
    public void SyntheticMixedRows_KeepKindsSeparate()
    {
        var warp = "4,v23,3,\"Northern CrossD\",25856,3296,80,100,0,-3,  0,500,0,500,0, 2,1,\"\"";
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(warp + "\r\n" + Row20), "t.lio");
        Assert.Equal(new[] { OriginalLioKind.WarpField, OriginalLioKind.Hide }, rows.Select(r => r.Kind));
        // f[20] exists only on the Hide row; the 18-field warp row has no index 20.
        var hide = Assert.Single(rows, r => r.Kind == OriginalLioKind.Hide);
        Assert.Equal(-403, hide.Record.Int(20).Value);
        Assert.Equal(18, Assert.Single(rows, r => r.Kind == OriginalLioKind.WarpField).Record.FieldCount);
        AssertRow20(hide, expectedRow: 2);
    }

    [Fact]
    public void SyntheticDuplicateRow20Rows_AreBothKept()
    {
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(Row20 + "\r\n" + Row20), "t.lio");
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { 1, 2 }, rows.Select(r => r.Row));
        Assert.All(rows, r => Assert.Equal(48, r.Id));
        Assert.All(rows, r => Assert.Equal(-403, r.Record.Int(20).Value));
    }

    [Fact]
    public void SyntheticSecondMinus403Hide_DoesNotReplaceRow20()
    {
        var other = Row20.Replace("\"Pirate Base\"", "\"Second Base\"").Replace(",48,", ",49,");
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(Row20 + "\r\n" + other), "t.lio");
        Assert.Equal(2, rows.Count(r => r.Record.Int(20).Value == -403));
        Assert.Equal(48, rows[0].Id);
        Assert.Equal(49, rows[1].Id);
        AssertRow20(rows[0], expectedRow: 1);
    }

    [Fact]
    public void SyntheticPaddedFields_ParseToSameValues()
    {
        var padded = " 5 , v23 , 48 , \"Pirate Base\" , 0 , 0 , 2000 , 2000 , 6 , -3 , 0 , 48000 , 48000 , 1 , 0 , 500 , 1000 , 99999 , 1 , 1 , -403 , 0 , 0 , " + Announcement + " , 0 , 99999 , 0 , 0 ";
        AssertRow20(ParseOne(padded), expectedRow: 1);
    }

    [Fact]
    public void SyntheticInvalidType_IsRejected()
    {
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(Encoding.Latin1.GetBytes("11,v23,48,\"Pirate Base\",0,0,2000,2000,6,-3"), "t.lio"));
    }

    [Fact]
    public void SyntheticUnsupportedVersion_IsRejected()
    {
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(Encoding.Latin1.GetBytes(Row20.Replace("v23", "v22")), "t.lio"));
    }

    [Fact]
    public void SyntheticNonIntegerHeader_IsRejected()
    {
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(Encoding.Latin1.GetBytes(Row20.Replace(",2000,2000,", ",two,2000,")), "t.lio"));
    }

    [Fact]
    public void SyntheticTooFewFields_IsRejected()
    {
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(Encoding.Latin1.GetBytes("5,v23,48,\"Pirate Base\""), "t.lio"));
    }

    [Fact]
    public void ParseTwice_GivesSameRow20Values()
    {
        var first = ParseOne(Row20);
        var second = ParseOne(Row20);
        AssertRow20(first, expectedRow: 1);
        AssertRow20(second, expectedRow: 1);
        Assert.Equal(first.Record.RawLine, second.Record.RawLine);
    }

    [Fact]
    public void TypeFields_ReturnsFreshArray()
    {
        var row = ParseOne(Row20);
        var fields = row.TypeFields;
        ((RawField[])fields)[0] = new RawField(10, "999", "999", false);
        Assert.Equal("999", fields[0].Value);
        Assert.Equal(0, row.Record.Int(10).Value);
        Assert.Equal("0", row.TypeFields[0].Value);
    }

    [Fact]
    public void PlanDRecordsRow20Pin()
    {
        var root = OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found.");
        var path = Path.Combine(root, "shared", "RogueTrader.OriginalData", "plan.d", "rt-f306.md");
        Assert.True(File.Exists(path), path);
        var text = File.ReadAllText(path);
        Assert.Contains("RT-F306", text);
        Assert.Contains("row 20", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Pirate Base", text);
        Assert.Contains("-403", text);
        Assert.Contains("73d008c5168efa46f73eaccdd78c461a121d6ae281b6d2a5e95a73e43bec2f6a", text);
        Assert.True(text.Contains("stay OPEN", StringComparison.OrdinalIgnoreCase) ||
                    text.Contains("unticked", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TrackerBoxesStayUnchecked()
    {
        var root = OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found.");
        foreach (var file in new[] { "docs/original-research/FEATURE_MASTER_CHECKLIST.md", "docs/original-research/FEATURE_CATALOG.md", "ROGUE_TRADER_2_PLAN.md" })
        {
            var lines = File.ReadAllLines(Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar)));
            foreach (var feature in new[] { "RT-F306", "RT-F060" })
            {
                var line = Assert.Single(lines, l => l.Contains(feature, StringComparison.Ordinal));
                Assert.Contains("[ ]", line);
                Assert.DoesNotContain("[x]", line, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void AssetGateSkipsInsteadOfPassingWithoutOriginalAssets()
    {
        var attribute = new RequiresOriginalAssetsFactAttribute();
        if (OriginalAssets.Root is null)
            Assert.NotNull(attribute.Skip);
        else
            Assert.Null(attribute.Skip);
    }
}
