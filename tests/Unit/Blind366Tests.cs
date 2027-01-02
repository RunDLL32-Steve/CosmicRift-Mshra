using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind366By23f58ca1
{
    private const string AlertText = "Attention! A Pirate Base has been detected! All Pilots on Alert!";

    // Row-20-identical synthetic line (28 fields).
    private const string BaseLine =
        "5,v23,48,\"Pirate Base\",0,0,2000,2000,6,-3,0,48000,48000,1,0,500,1000,99999,1,1,-403,0,0," +
        AlertText + ",0,99999,0,0";

    private static OriginalLioObject Row20(IReadOnlyList<OriginalLioObject> rows) =>
        Assert.Single(rows, r => r.Row == 20);

    private static IReadOnlyList<OriginalLioObject> ParseLine(string line) =>
        OriginalLio.Parse(Encoding.Latin1.GetBytes(line + "\r\n"), "t.lio");

    [RequiresOriginalAssetsFact]
    public void Row20_HasPirateBaseIdentityAndHeader()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var row = Row20(rows);
        Assert.Equal(OriginalLioKind.Hide, row.Kind);
        Assert.Equal("v23", row.Version);
        Assert.Equal(48, row.Id);
        Assert.Equal("Pirate Base", row.Name);
        Assert.Equal(28, row.Record.FieldCount);
        Assert.Equal(0, row.X);
        Assert.Equal(0, row.Y);
        Assert.Equal(2000, row.Width);
        Assert.Equal(2000, row.Height);
        Assert.Equal(6, row.RelativeId);
        Assert.Equal(-3, row.HuntFrequency);
        Assert.Equal(5, (int)row.Kind);
    }

    [RequiresOriginalAssetsFact]
    public void Row20_RawHeaderFieldsMatchLine20()
    {
        var row = Row20(OriginalLio.LoadRogue(OriginalAssets.Root!));
        Assert.Equal("5", row.Record.Value(0));
        Assert.Equal("v23", row.Record.Value(1));
        Assert.Equal(48, row.Record.Int(2).Value);
        Assert.Equal("Pirate Base", row.Record.Value(3));
        Assert.True(row.Record.Field(3).WasQuoted);
        Assert.Equal(0, row.Record.Int(4).Value);
        Assert.Equal(0, row.Record.Int(5).Value);
        Assert.Equal(2000, row.Record.Int(6).Value);
        Assert.Equal(2000, row.Record.Int(7).Value);
        Assert.Equal(6, row.Record.Int(8).Value);
        Assert.Equal(-3, row.Record.Int(9).Value);
    }

    [RequiresOriginalAssetsFact]
    public void Row20_RawTailFieldsMatchLine20()
    {
        var row = Row20(OriginalLio.LoadRogue(OriginalAssets.Root!));
        Assert.Equal(0, row.Record.Int(10).Value);
        Assert.Equal(48000, row.Record.Int(11).Value);
        Assert.Equal(48000, row.Record.Int(12).Value);
        Assert.Equal(1, row.Record.Int(13).Value);
        Assert.Equal(0, row.Record.Int(14).Value);
        Assert.Equal(500, row.Record.Int(15).Value);
        Assert.Equal(1000, row.Record.Int(16).Value);
        Assert.Equal(99999, row.Record.Int(17).Value);
        Assert.Equal(1, row.Record.Int(18).Value);
        Assert.Equal(1, row.Record.Int(19).Value);
        Assert.Equal(-403, row.Record.Int(20).Value);
        Assert.Equal(0, row.Record.Int(21).Value);
        Assert.Equal(0, row.Record.Int(22).Value);
        Assert.Equal(AlertText, row.Record.Value(23));
        Assert.False(row.Record.Field(23).WasQuoted);
        Assert.Equal(0, row.Record.Int(24).Value);
        Assert.Equal(99999, row.Record.Int(25).Value);
        Assert.Equal(0, row.Record.Int(26).Value);
        Assert.Equal(0, row.Record.Int(27).Value);

        Assert.Equal(18, row.TypeFields.Count);
        for (var j = 0; j < 18; j++)
        {
            Assert.Equal(10 + j, row.TypeFields[j].Index);
            Assert.Equal(row.Record.Value(10 + j), row.TypeFields[j].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void OnlyRow20_HideRowHasF20Minus403()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var match = Assert.Single(rows, r => r.Kind == OriginalLioKind.Hide && r.Record.Int(20).Value == -403);
        Assert.Equal(20, match.Row);
        Assert.Equal(48, match.Id);
        Assert.Equal("Pirate Base", match.Name);
    }

    [Fact]
    public void SyntheticF20Minus403WithDifferentF8_IsNotRow20()
    {
        var line = BaseLine.Replace(",2000,2000,6,-3,", ",2000,2000,7,-3,");
        Assert.NotEqual(BaseLine, line);
        var row = Assert.Single(ParseLine(line));
        Assert.Equal(1, row.Row);
        Assert.Equal(OriginalLioKind.Hide, row.Kind);
        Assert.Equal(48, row.Id);
        Assert.Equal("Pirate Base", row.Name);
        Assert.Equal(7, row.Record.Int(8).Value);
        Assert.NotEqual(6, row.Record.Int(8).Value);
        Assert.Equal(-403, row.Record.Int(20).Value);
        Assert.Equal(AlertText, row.Record.Value(23));
    }

    [Fact]
    public void SyntheticF20Minus403WithDifferentF23_IsNotRow20()
    {
        var line = BaseLine.Replace(AlertText, "Different announcement.");
        Assert.NotEqual(BaseLine, line);
        var row = Assert.Single(ParseLine(line));
        Assert.Equal(1, row.Row);
        Assert.Equal(48, row.Id);
        Assert.Equal("Pirate Base", row.Name);
        Assert.Equal(6, row.Record.Int(8).Value);
        Assert.Equal(-403, row.Record.Int(20).Value);
        Assert.Equal("Different announcement.", row.Record.Value(23));
        Assert.NotEqual(AlertText, row.Record.Value(23));
    }

    [Fact]
    public void MixedValidAndInvalidRows_AreRejectedWithNoPartialResult()
    {
        var invalid = new[]
        {
            "11,v23,48,\"Pirate Base\",0,0,2000,2000,6,-3",
            "5,v25,48,\"Pirate Base\",0,0,2000,2000,6,-3",
            "5,v23,48",
            "5,v23,48,\"Pirate Base\",zero,0,2000,2000,6,-3",
        };
        foreach (var line in invalid)
            Assert.Throws<OriginalDataFormatException>(() => ParseLine(line));

        var row = Assert.Single(ParseLine(BaseLine));
        Assert.Equal(48, row.Id);
        Assert.Equal(-403, row.Record.Int(20).Value);
    }

    [Fact]
    public void DuplicateAndPaddedSyntheticRows_ParseVerbatim()
    {
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(BaseLine + "\r\n" + BaseLine + "\r\n"), "t.lio");
        Assert.Equal(2, rows.Count);
        Assert.Equal(1, rows[0].Row);
        Assert.Equal(2, rows[1].Row);
        Assert.All(rows, r =>
        {
            Assert.Equal(48, r.Id);
            Assert.Equal("Pirate Base", r.Name);
            Assert.Equal(-403, r.Record.Int(20).Value);
        });

        var padded = BaseLine.Replace(",-3,0,48000,", ",-3,     0,48000,");
        Assert.NotEqual(BaseLine, padded);
        var paddedRow = Assert.Single(ParseLine(padded));
        Assert.Equal("Pirate Base", paddedRow.Name);
        Assert.True(paddedRow.Record.Field(3).WasQuoted);
        Assert.Equal(0, paddedRow.Record.Int(10).Value);
        Assert.Equal("0", paddedRow.Record.Value(10));
    }

    [Fact]
    public void TypeFieldsMutation_DoesNotChangeTheRow()
    {
        var row = Assert.Single(ParseLine(BaseLine));
        var copy = row.TypeFields.ToArray();
        copy[0] = new RawField(10, "999", "999", false);
        Assert.Equal("999", copy[0].Value);

        var fresh = row.TypeFields;
        Assert.Equal(18, fresh.Count);
        for (var j = 0; j < 18; j++)
            Assert.Equal(10 + j, fresh[j].Index);
        Assert.Equal("0", fresh[0].Value);
        Assert.Equal(0, row.Record.Int(10).Value);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedLoads_GiveIdenticalRow20()
    {
        var firstRows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var secondRows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        Assert.False(ReferenceEquals(firstRows, secondRows));
        var first = Row20(firstRows);
        var second = Row20(secondRows);
        Assert.Equal((first.Kind, first.Version, first.Id, first.Name, first.X, first.Y, first.Width, first.Height,
                first.RelativeId, first.HuntFrequency, first.Record.FieldCount),
            (second.Kind, second.Version, second.Id, second.Name, second.X, second.Y, second.Width, second.Height,
                second.RelativeId, second.HuntFrequency, second.Record.FieldCount));
        Assert.Equal(28, second.Record.FieldCount);
        for (var i = 0; i < 28; i++)
            Assert.Equal(first.Record.Value(i), second.Record.Value(i));
        Assert.Equal(20, secondRows[19].Row);
    }

    [Fact]
    public void PlanDRecordsTheRawPinOnly()
    {
        var root = OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found.");
        var path = Path.Combine(root, "shared", "RogueTrader.OriginalData", "plan.d", "rt-f306.md");
        Assert.True(File.Exists(path), path);
        var text = File.ReadAllText(path);
        Assert.Contains("RT-F306", text);
        Assert.Contains("Pirate Base", text);
        Assert.Contains("f[20]", text);
        Assert.Contains("-403", text);
        Assert.True(text.Contains("unticked", StringComparison.OrdinalIgnoreCase) ||
                    text.Contains("OPEN", StringComparison.OrdinalIgnoreCase),
            "plan.d must state the feature/box stays unticked or OPEN");
        Assert.Contains("raw", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RtF306BoxesStayUnchecked()
    {
        var root = OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found.");
        foreach (var relative in new[]
                 {
                     Path.Combine("docs", "original-research", "FEATURE_CATALOG.md"),
                     Path.Combine("docs", "original-research", "FEATURE_MASTER_CHECKLIST.md"),
                     "ROGUE_TRADER_2_PLAN.md",
                 })
        {
            var lines = File.ReadAllLines(Path.Combine(root, relative));
            var line = Assert.Single(lines, l => l.Contains("RT-F306", StringComparison.Ordinal));
            Assert.Contains("[ ]", line);
            Assert.DoesNotContain("[x]", line, StringComparison.OrdinalIgnoreCase);
        }
    }
}
