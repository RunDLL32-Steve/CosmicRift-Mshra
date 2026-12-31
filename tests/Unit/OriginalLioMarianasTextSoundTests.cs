using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>RT-F345/RT-F346: the type 8 (Text) row 59 and type 7 (Sound) row 60 of the pinned LIO/Rogue.lio.</summary>
public sealed class OriginalLioMarianasTextSoundTests
{
    private const string MarianasFreePortText =
        "8,v23,59,\"Marianas FreePort\",13696,8768,1500,1500,0,-3,    4,-1,\"Marianas Freeport.  This ecclectic collection of prefabricated structures is a known haven of Rogue Traders, Pirates and Bounty Hunters.\"";

    private const string MarianasDockASound =
        "7,v23,60,\"MarianasDockA\",13150,9038,20,180,0,-3,    -1,1000,1,0,0,  0,500,-1,  None,None,0,0,0,0,0,0,SFAmbient,docking_proceedure,0,0";

    private static OriginalLioObject LioRow(string line, int row = 1) =>
        OriginalLio.FromRecords(RawRecordReader.Parse(new string('\n', row - 1) + line, "test.lio")).Single();

    private static OriginalLioText ExpectedMarianasFreePortText(int row = 59) =>
        new(row, 59, "Marianas FreePort", 13696, 8768, 1500, 1500, 0, -3, 4, -1,
            "Marianas Freeport.  This ecclectic collection of prefabricated structures is a known haven of Rogue Traders, Pirates and Bounty Hunters.");

    private static OriginalLioSound ExpectedMarianasDockASound(int row = 60) =>
        new(row, 60, "MarianasDockA", 13150, 9038, 20, 180, 0, -3,
            -1, 1000, true, 0, 0, 0, 500, -1, "None", "None", 0, 0, 0, 0, 0, 0, "SFAmbient", "docking_proceedure", 0);

    [RequiresOriginalAssetsFact]
    public void Text_GoldenRow59_DecodesExactly()
    {
        var row = OriginalLioText.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 59);
        Assert.Equal(ExpectedMarianasFreePortText(), row);
    }

    [RequiresOriginalAssetsFact]
    public void Sound_GoldenRow60_DecodesExactly()
    {
        var row = OriginalLioSound.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 60);
        Assert.Equal(ExpectedMarianasDockASound(), row);
    }

    [Fact]
    public void Text_From_SyntheticRow59_DecodesExactly()
    {
        Assert.Equal(ExpectedMarianasFreePortText(), OriginalLioText.From(LioRow(MarianasFreePortText, 59)));
    }

    [Fact]
    public void Sound_From_SyntheticRow60_DecodesExactly()
    {
        Assert.Equal(ExpectedMarianasDockASound(), OriginalLioSound.From(LioRow(MarianasDockASound, 60)));
    }

    [Fact]
    public void BareLine_ParsesAsRow1_Not59Or60()
    {
        // Row is the 1-based physical line number: the newline padding, not the line, sets it.
        var text = OriginalLioText.From(LioRow(MarianasFreePortText));
        Assert.Equal(1, text.Row);
        Assert.Equal(59, text.Id);
        var sound = OriginalLioSound.From(LioRow(MarianasDockASound));
        Assert.Equal(1, sound.Row);
        Assert.Equal(60, sound.Id);
    }

    [Fact]
    public void Text_SyntheticRow59_PreservesDoubleSpaceAndEcclecticSpelling()
    {
        var row = OriginalLioText.From(LioRow(MarianasFreePortText, 59));
        Assert.Contains("Freeport.  This ecclectic", row.Text);
        Assert.Equal(
            "Marianas Freeport.  This ecclectic collection of prefabricated structures is a known haven of Rogue Traders, Pirates and Bounty Hunters.",
            row.Text);
    }

    [Fact]
    public void Sound_SyntheticRow60_TrailingField29_IsEnforcedButNotDecoded()
    {
        var withZero = OriginalLioSound.From(LioRow(MarianasDockASound, 60));
        var withSeven = OriginalLioSound.From(LioRow(MarianasDockASound.Replace("docking_proceedure,0,0", "docking_proceedure,0,7"), 60));
        Assert.Equal(withZero, withSeven);
        Assert.Equal(ExpectedMarianasDockASound(), withZero);
    }

    [RequiresOriginalAssetsFact]
    public void Rogue_CountsAndFieldCounts_Unchanged()
    {
        var lio = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var textRows = lio.Where(r => r.Kind == OriginalLioKind.Text).ToArray();
        Assert.Equal(6, textRows.Length);
        Assert.All(textRows, r => Assert.Equal(13, r.Record.FieldCount));
        Assert.Equal(6, OriginalLioText.LoadRogue(OriginalAssets.Root!).Count);
        var soundRows = lio.Where(r => r.Kind == OriginalLioKind.Sound).ToArray();
        Assert.Equal(15, soundRows.Length);
        Assert.All(soundRows, r => Assert.Equal(30, r.Record.FieldCount));
        Assert.Equal(15, OriginalLioSound.LoadRogue(OriginalAssets.Root!).Count);
    }

    [Fact]
    public void FromLio_MixedKinds_SelectsOnlyMatchingKind_InOrder()
    {
        var rows = new[] { LioRow(MarianasDockASound, 60), LioRow(MarianasFreePortText, 59), LioRow(MarianasDockASound, 61) };
        Assert.Equal(new[] { ExpectedMarianasFreePortText() }, OriginalLioText.FromLio(rows));
        Assert.Equal(new[] { ExpectedMarianasDockASound(), ExpectedMarianasDockASound(61) }, OriginalLioSound.FromLio(rows));
    }

    [Fact]
    public void FromLio_RepeatedRow_YieldsDuplicate_AndEmpty_YieldsEmpty()
    {
        var row = LioRow(MarianasFreePortText, 59);
        var decoded = OriginalLioText.FromLio(new[] { row, row });
        Assert.Equal(2, decoded.Count);
        Assert.Equal(decoded[0], decoded[1]);
        Assert.Empty(OriginalLioText.FromLio(Array.Empty<OriginalLioObject>()));
        Assert.Empty(OriginalLioSound.FromLio(Array.Empty<OriginalLioObject>()));
    }

    [Theory]
    [InlineData("8,v23,59,\"Marianas FreePort\",13696,8768,1500,1500,0,-3,4,-1")] // 12 fields: no text
    [InlineData("7,v23,60,\"MarianasDockA\",13150,9038,20,180,0,-3,-1,1000,1,0,0,0,500,-1,None,None,0,0,0,0,0,0,SFAmbient,docking_proceedure,0")] // 29 fields
    public void From_WrongFieldCount_Throws(string line)
    {
        if (line.StartsWith("8,", StringComparison.Ordinal))
            Assert.Throws<OriginalDataFormatException>(() => OriginalLioText.From(LioRow(line)));
        else
            Assert.Throws<OriginalDataFormatException>(() => OriginalLioSound.From(LioRow(line)));
    }

    [Fact]
    public void FromLio_ReturnsNewListEachCall()
    {
        var rows = new[] { LioRow(MarianasFreePortText, 59), LioRow(MarianasDockASound, 60) };
        Assert.NotSame(OriginalLioText.FromLio(rows), OriginalLioText.FromLio(rows));
        Assert.NotSame(OriginalLioSound.FromLio(rows), OriginalLioSound.FromLio(rows));
    }

    [Fact]
    public void From_RepeatedCall_ReturnsEqualRows()
    {
        Assert.Equal(OriginalLioText.From(LioRow(MarianasFreePortText, 59)), OriginalLioText.From(LioRow(MarianasFreePortText, 59)));
        Assert.Equal(OriginalLioSound.From(LioRow(MarianasDockASound, 60)), OriginalLioSound.From(LioRow(MarianasDockASound, 60)));
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogue_RepeatedCall_ReturnsEqualRows()
    {
        Assert.Equal(OriginalLioText.LoadRogue(OriginalAssets.Root!), OriginalLioText.LoadRogue(OriginalAssets.Root!));
        Assert.Equal(OriginalLioSound.LoadRogue(OriginalAssets.Root!), OriginalLioSound.LoadRogue(OriginalAssets.Root!));
    }

    [Fact]
    public void DistinctRows_KeepTheirOwnRowAndId()
    {
        var first = OriginalLioText.From(LioRow(MarianasFreePortText, 59));
        var second = OriginalLioText.From(LioRow(MarianasFreePortText, 24));
        Assert.Equal(59, first.Row);
        Assert.Equal(24, second.Row);
        Assert.Equal(first.Id, second.Id); // same source Id, distinct rows: Row distinguishes them
        Assert.NotEqual(first, second);
    }
}
