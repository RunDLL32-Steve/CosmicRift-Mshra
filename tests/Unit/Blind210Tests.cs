using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind210Byca29bac6
{
    private const string MarianasTextLine =
        "8,v23,59,\"Marianas FreePort\",13696,8768,1500,1500,0,-3,    4,-1,\"Marianas Freeport.  This ecclectic collection of prefabricated structures is a known haven of Rogue Traders, Pirates and Bounty Hunters.\"";

    private const string MarianasDockLine =
        "7,v23,60,\"MarianasDockA\",13150,9038,20,180,0,-3,    -1,1000,1,0,0,  0,500,-1,  None,None,0,0,0,0,0,0,SFAmbient,docking_proceedure,0,0";

    private static OriginalLioObject LioRow(string line, int row = 1) =>
        OriginalLio.FromRecords(RawRecordReader.Parse(new string('\n', row - 1) + line, "test.lio")).Single();

    private static OriginalLioText ExpectedMarianasText(int row = 59) =>
        new(row, 59, "Marianas FreePort", 13696, 8768, 1500, 1500, 0, -3, 4, -1,
            "Marianas Freeport.  This ecclectic collection of prefabricated structures is a known haven of Rogue Traders, Pirates and Bounty Hunters.");

    private static OriginalLioSound ExpectedMarianasDock(int row = 60) =>
        new(row, 60, "MarianasDockA", 13150, 9038, 20, 180, 0, -3,
            -1, 1000, true, 0, 0, 0, 500, -1, "None", "None", 0, 0, 0, 0, 0, 0, "SFAmbient", "docking_proceedure", 0);

    [RequiresOriginalAssetsFact]
    public void Text_GoldenRow59_DecodesExactly()
    {
        var row = OriginalLioText.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 59);
        Assert.Equal(ExpectedMarianasText(), row);
        Assert.Contains("Freeport.  This", row.Text);
        Assert.Contains("ecclectic", row.Text);
    }

    [Fact]
    public void Text_From_SyntheticRow59_DecodesExactly()
    {
        Assert.Equal(ExpectedMarianasText(), OriginalLioText.From(LioRow(MarianasTextLine, 59)));
    }

    [Fact]
    public void Text_From_BareLine_RowIsOne_Not59()
    {
        var row = OriginalLioText.From(LioRow(MarianasTextLine));
        Assert.Equal(ExpectedMarianasText(row: 1), row);
        Assert.Equal(1, row.Row);
    }

    [RequiresOriginalAssetsFact]
    public void Sound_GoldenRow60_DecodesExactly()
    {
        var row = OriginalLioSound.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 60);
        Assert.Equal(ExpectedMarianasDock(), row);
    }

    [Fact]
    public void Sound_From_SyntheticRow60_DecodesExactly()
    {
        Assert.Equal(ExpectedMarianasDock(), OriginalLioSound.From(LioRow(MarianasDockLine, 60)));
    }
}
