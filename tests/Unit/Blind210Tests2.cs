using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind210Byca29bac62
{
    private const string MarianasTextLine =
        "8,v23,59,\"Marianas FreePort\",13696,8768,1500,1500,0,-3,    4,-1,\"Marianas Freeport.  This ecclectic collection of prefabricated structures is a known haven of Rogue Traders, Pirates and Bounty Hunters.\"";

    private const string MarianasDockLine =
        "7,v23,60,\"MarianasDockA\",13150,9038,20,180,0,-3,    -1,1000,1,0,0,  0,500,-1,  None,None,0,0,0,0,0,0,SFAmbient,docking_proceedure,0,0";

    private const string ColdHarborTextLine =
        "8,v23,9,\"ColdHarbor\",1984,1744,1500,1500,0,-3,4,-1,\"Cold Harbor SpaceDock.  One of many Deep Space SpaceDocks, it is of Terran origin, but has long since become the home to both Grazi and Skithzar in addition to Terrans.\"";

    private const string ColdHarborDockLine =
        "7,v23,10,\"ColdHarborDock\",1719,1799,100,200,0,-3,-1,1000,1,0,0,0,500,-1,\"None\",\"None\",0,0,0,0,0,0,\"SFAmbient\",\"docking_proceedure\",0,0";

    private static OriginalLioObject LioRow(string line, int row = 1) =>
        OriginalLio.FromRecords(RawRecordReader.Parse(new string('\n', row - 1) + line, "test.lio")).Single();

    private static OriginalLioText ExpectedMarianasText(int row = 59) =>
        new(row, 59, "Marianas FreePort", 13696, 8768, 1500, 1500, 0, -3, 4, -1,
            "Marianas Freeport.  This ecclectic collection of prefabricated structures is a known haven of Rogue Traders, Pirates and Bounty Hunters.");

    private static OriginalLioSound ExpectedMarianasDock(int row = 60) =>
        new(row, 60, "MarianasDockA", 13150, 9038, 20, 180, 0, -3,
            -1, 1000, true, 0, 0, 0, 500, -1, "None", "None", 0, 0, 0, 0, 0, 0, "SFAmbient", "docking_proceedure", 0);

    private static OriginalLioText ExpectedColdHarborText(int row = 11) =>
        new(row, 9, "ColdHarbor", 1984, 1744, 1500, 1500, 0, -3, 4, -1,
            "Cold Harbor SpaceDock.  One of many Deep Space SpaceDocks, it is of Terran origin, but has long since become the home to both Grazi and Skithzar in addition to Terrans.");

    private static OriginalLioSound ExpectedColdHarborDock(int row = 12) =>
        new(row, 10, "ColdHarborDock", 1719, 1799, 100, 200, 0, -3,
            -1, 1000, true, 0, 0, 0, 500, -1, "None", "None", 0, 0, 0, 0, 0, 0, "SFAmbient", "docking_proceedure", 0);

    [RequiresOriginalAssetsFact]
    public void TextSound_Rogue_CountsAndFieldCounts_Unchanged()
    {
        var lio = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var textRows = lio.Where(r => r.Kind == OriginalLioKind.Text).ToArray();
        var soundRows = lio.Where(r => r.Kind == OriginalLioKind.Sound).ToArray();
        Assert.Equal(6, textRows.Length);
        Assert.All(textRows, r => Assert.Equal(13, r.Record.FieldCount));
        Assert.Equal(15, soundRows.Length);
        Assert.All(soundRows, r => Assert.Equal(30, r.Record.FieldCount));
        Assert.Equal(6, OriginalLioText.LoadRogue(OriginalAssets.Root!).Count);
        Assert.Equal(15, OriginalLioSound.LoadRogue(OriginalAssets.Root!).Count);
        Assert.Equal(13, OriginalLio.RogueFieldCounts[OriginalLioKind.Text]);
        Assert.Equal(30, OriginalLio.RogueFieldCounts[OriginalLioKind.Sound]);
        Assert.Equal(ExpectedColdHarborText(), OriginalLioText.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 11));
        Assert.Equal(ExpectedColdHarborDock(), OriginalLioSound.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 12));
    }

    [Fact]
    public void Sound_TrailingField29_Change_DecodesEqual()
    {
        var original = OriginalLioSound.From(LioRow(MarianasDockLine, 60));
        var changed = OriginalLioSound.From(LioRow(MarianasDockLine[..^1] + "7", 60));
        Assert.Equal(original, changed);
        Assert.Equal(ExpectedMarianasDock(), original);
        Assert.Equal(0, changed.Simultaneous);
    }

    [Fact]
    public void FromLio_MixedMarianasKinds_SelectsOnlyMatchingKind_InInputOrder()
    {
        var rows = new[] { LioRow(MarianasDockLine, 60), LioRow(MarianasTextLine, 59), LioRow(ColdHarborDockLine, 12) };
        Assert.Equal(new[] { ExpectedMarianasText() }, OriginalLioText.FromLio(rows));
        Assert.Equal(new[] { ExpectedMarianasDock(), ExpectedColdHarborDock() }, OriginalLioSound.FromLio(rows));
    }

    [Fact]
    public void FromLio_CallerMutatesInputArray_AfterCall_FirstResultUnchanged()
    {
        var rows = new[] { LioRow(MarianasTextLine, 59) };
        var first = OriginalLioText.FromLio(rows);
        rows[0] = LioRow(ColdHarborTextLine, 11);
        var second = OriginalLioText.FromLio(rows);
        Assert.Equal(new[] { ExpectedMarianasText() }, first);
        Assert.Equal(new[] { ExpectedColdHarborText() }, second);
        Assert.NotSame(first, second);
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogue_RepeatedCall_MarianasRowsEqual()
    {
        var textFirst = OriginalLioText.LoadRogue(OriginalAssets.Root!);
        var textSecond = OriginalLioText.LoadRogue(OriginalAssets.Root!);
        var soundFirst = OriginalLioSound.LoadRogue(OriginalAssets.Root!);
        var soundSecond = OriginalLioSound.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(textFirst, textSecond);
        Assert.Equal(soundFirst, soundSecond);
        Assert.Equal(6, textFirst.Count);
        Assert.Equal(15, soundFirst.Count);
        Assert.Equal(ExpectedMarianasText(), textFirst.Single(r => r.Row == 59));
        Assert.Equal(ExpectedMarianasText(), textSecond.Single(r => r.Row == 59));
        Assert.Equal(ExpectedMarianasDock(), soundFirst.Single(r => r.Row == 60));
        Assert.Equal(ExpectedMarianasDock(), soundSecond.Single(r => r.Row == 60));
    }
}
