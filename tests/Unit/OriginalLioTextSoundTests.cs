using System.Reflection;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>RT-F297/RT-F298: the type 8 (Text) and type 7 (Sound) rows of the pinned LIO/Rogue.lio.</summary>
public sealed class OriginalLioTextSoundTests
{
    private const string ColdHarborText =
        "8,v23,9,\"ColdHarbor\",1984,1744,1500,1500,0,-3,4,-1,\"Cold Harbor SpaceDock.  One of many Deep Space SpaceDocks, it is of Terran origin, but has long since become the home to both Grazi and Skithzar in addition to Terrans.\"";

    private const string ColdHarborDockSound =
        "7,v23,10,\"ColdHarborDock\",1719,1799,100,200,0,-3,-1,1000,1,0,0,0,500,-1,\"None\",\"None\",0,0,0,0,0,0,\"SFAmbient\",\"docking_proceedure\",0,0";

    private static OriginalLioObject LioRow(string line, int row = 1) =>
        OriginalLio.FromRecords(RawRecordReader.Parse(new string('\n', row - 1) + line, "test.lio")).Single();

    private static OriginalLioText ExpectedColdHarborText(int row = 11) =>
        new(row, 9, "ColdHarbor", 1984, 1744, 1500, 1500, 0, -3, 4, -1,
            "Cold Harbor SpaceDock.  One of many Deep Space SpaceDocks, it is of Terran origin, but has long since become the home to both Grazi and Skithzar in addition to Terrans.");

    private static OriginalLioSound ExpectedColdHarborDockSound(int row = 12) =>
        new(row, 10, "ColdHarborDock", 1719, 1799, 100, 200, 0, -3,
            -1, 1000, true, 0, 0, 0, 500, -1, "None", "None", 0, 0, 0, 0, 0, 0, "SFAmbient", "docking_proceedure", 0, 0);

    [RequiresOriginalAssetsFact]
    public void Text_Rogue_HasSixRows_OfThirteenFields()
    {
        var lio = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var textRows = lio.Where(r => r.Kind == OriginalLioKind.Text).ToArray();
        Assert.Equal(6, textRows.Length);
        Assert.All(textRows, r => Assert.Equal(13, r.Record.FieldCount));
        Assert.Equal(6, OriginalLioText.LoadRogue(OriginalAssets.Root!).Count);
    }

    [RequiresOriginalAssetsFact]
    public void Text_GoldenRow11_DecodesExactly()
    {
        var row = OriginalLioText.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 11);
        Assert.Equal(ExpectedColdHarborText(), row);
        Assert.Contains("Dock.  One", row.Text); // double space after "Dock." preserved verbatim
    }

    [RequiresOriginalAssetsFact]
    public void Sound_Rogue_HasFifteenRows_OfThirtyFields()
    {
        var lio = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var soundRows = lio.Where(r => r.Kind == OriginalLioKind.Sound).ToArray();
        Assert.Equal(15, soundRows.Length);
        Assert.All(soundRows, r => Assert.Equal(30, r.Record.FieldCount));
        Assert.Equal(15, OriginalLioSound.LoadRogue(OriginalAssets.Root!).Count);
    }

    [RequiresOriginalAssetsFact]
    public void Sound_GoldenRow12_DecodesExactly()
    {
        var row = OriginalLioSound.LoadRogue(OriginalAssets.Root!).Single(r => r.Row == 12);
        Assert.Equal(ExpectedColdHarborDockSound(), row);
    }

    [Fact]
    public void Text_From_SyntheticRow11_DecodesExactly()
    {
        Assert.Equal(ExpectedColdHarborText(), OriginalLioText.From(LioRow(ColdHarborText, 11)));
    }

    [Fact]
    public void Sound_From_SyntheticRow12_DecodesExactly()
    {
        Assert.Equal(ExpectedColdHarborDockSound(), OriginalLioSound.From(LioRow(ColdHarborDockSound, 12)));
    }

    [Fact]
    public void From_WrongKind_Throws()
    {
        Assert.Throws<OriginalDataException>(() => OriginalLioText.From(LioRow(ColdHarborDockSound)));
        Assert.Throws<OriginalDataException>(() => OriginalLioSound.From(LioRow(ColdHarborText)));
    }

    [Fact]
    public void From_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => OriginalLioText.From(null!));
        Assert.Throws<ArgumentNullException>(() => OriginalLioSound.From(null!));
        Assert.Throws<ArgumentNullException>(() => OriginalLioText.FromLio(null!));
        Assert.Throws<ArgumentNullException>(() => OriginalLioSound.FromLio(null!));
    }

    [Theory]
    [InlineData("8,v23,9,\"ColdHarbor\",1984,1744,1500,1500,0,-3,4,-1")] // 12 fields: no text
    [InlineData("8,v23,9,\"ColdHarbor\",1984,1744,1500,1500,0,-3,4,-1,\"x\",99")] // 14 fields
    public void Text_WrongFieldCount_Throws(string line) =>
        Assert.Throws<OriginalDataFormatException>(() => OriginalLioText.From(LioRow(line)));

    [Theory]
    [InlineData("7,v23,10,\"ColdHarborDock\",1719,1799,100,200,0,-3,-1,1000,1,0,0,0,500,-1,\"None\",\"None\",0,0,0,0,0,0,\"SFAmbient\",\"docking_proceedure\",0")] // 29 fields
    [InlineData("7,v23,10,\"ColdHarborDock\",1719,1799,100,200,0,-3,-1,1000,1,0,0,0,500,-1,\"None\",\"None\",0,0,0,0,0,0,\"SFAmbient\",\"docking_proceedure\",0,0,99")] // 31 fields
    public void Sound_WrongFieldCount_Throws(string line) =>
        Assert.Throws<OriginalDataFormatException>(() => OriginalLioSound.From(LioRow(line)));

    [Fact]
    public void Sound_TrailingField29_IsPreservedRaw()
    {
        // f[29] is preserved verbatim as a raw int with no assigned meaning: rows differing only in
        // f[29] decode to records differing only in TrailingField; the 30-field count is still enforced.
        var withZero = OriginalLioSound.From(LioRow(ColdHarborDockSound, 12));
        var withSeven = OriginalLioSound.From(LioRow(ColdHarborDockSound.Replace("\"docking_proceedure\",0,0", "\"docking_proceedure\",0,7"), 12));
        Assert.Equal(0, withZero.TrailingField);
        Assert.Equal(7, withSeven.TrailingField);
        Assert.Equal(withZero with { TrailingField = 7 }, withSeven);
        Assert.NotEqual(withZero, withSeven);
        var expected = new[] { "Row", "Id", "Name", "X", "Y", "Width", "Height", "RelativeId", "HuntFrequency", "Frequency", "PlayOdds",
            "IsTriggeredOnEntry", "TriggerDelay", "SoundVolume", "MinPlayerCount", "MaxPlayerCount", "InactiveFrame",
            "SoundGfxBlobName", "SoundGfxBlobId", "LightPermutation", "PaletteOffset", "Hue", "Saturation", "Value",
            "AnimationTime", "SoundBlobName", "SoundBlobId", "Simultaneous", "TrailingField" };
        var actual = typeof(OriginalLioSound).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name);
        Assert.Equal(expected.OrderBy(n => n, StringComparer.Ordinal), actual.OrderBy(n => n, StringComparer.Ordinal));
    }

    [Fact]
    public void Sound_IsTriggeredOnEntry_NonZeroIsTrue()
    {
        // The emulator's GetBool parses an integer and converts it: any non-zero value is true.
        // "1000,1," is PlayOdds=1000 followed by IsTriggeredOnEntry=f[12].
        Assert.True(OriginalLioSound.From(LioRow(ColdHarborDockSound)).IsTriggeredOnEntry);
        Assert.False(OriginalLioSound.From(LioRow(ColdHarborDockSound.Replace("1000,1,", "1000,0,"))).IsTriggeredOnEntry);
        Assert.True(OriginalLioSound.From(LioRow(ColdHarborDockSound.Replace("1000,1,", "1000,2,"))).IsTriggeredOnEntry);
    }

    [Fact]
    public void Text_NonIntegerField_Throws()
    {
        Assert.Throws<OriginalDataFormatException>(() => OriginalLioText.From(LioRow(ColdHarborText.Replace(",0,-3,4,", ",0,-3,four,"))));
    }

    [Fact]
    public void Sound_NonIntegerField_Throws()
    {
        Assert.Throws<OriginalDataFormatException>(() => OriginalLioSound.From(LioRow(ColdHarborDockSound.Replace(",0,-3,-1,", ",0,-3,-1.5,"))));
    }

    [Fact]
    public void FromLio_MixedKinds_SelectsOnlyMatchingKind_InOrder()
    {
        var rows = new[] { LioRow(ColdHarborDockSound), LioRow(ColdHarborText), LioRow(ColdHarborDockSound, 40) };
        Assert.Equal(new[] { ExpectedColdHarborText(1) }, OriginalLioText.FromLio(rows));
        Assert.Equal(new[] { ExpectedColdHarborDockSound(1), ExpectedColdHarborDockSound(40) }, OriginalLioSound.FromLio(rows));
    }

    [Fact]
    public void FromLio_RepeatedRow_YieldsDuplicate_AndEmpty_YieldsEmpty()
    {
        var row = LioRow(ColdHarborText);
        var decoded = OriginalLioText.FromLio(new[] { row, row });
        Assert.Equal(2, decoded.Count);
        Assert.Equal(decoded[0], decoded[1]);
        Assert.Empty(OriginalLioText.FromLio(Array.Empty<OriginalLioObject>()));
        Assert.Empty(OriginalLioSound.FromLio(Array.Empty<OriginalLioObject>()));
    }

    [Fact]
    public void FromLio_ReturnsNewListEachCall()
    {
        var rows = new[] { LioRow(ColdHarborText), LioRow(ColdHarborDockSound) };
        Assert.NotSame(OriginalLioText.FromLio(rows), OriginalLioText.FromLio(rows));
        Assert.NotSame(OriginalLioSound.FromLio(rows), OriginalLioSound.FromLio(rows));
    }

    [Fact]
    public void DistinctRows_KeepTheirOwnRowAndId()
    {
        var first = OriginalLioText.From(LioRow(ColdHarborText, 11));
        var second = OriginalLioText.From(LioRow(ColdHarborText, 24));
        Assert.Equal(11, first.Row);
        Assert.Equal(24, second.Row);
        Assert.Equal(first.Id, second.Id); // same source Id, distinct rows: Row distinguishes them
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void TextFields_AreUnquotedUniformly_AndInteriorSpacingPreserved()
    {
        // Name unquoted, Text quoted with interior double space: both decode without quotes.
        var row = OriginalLioText.From(LioRow("8,v23,9,ColdHarbor,1984,1744,1500,1500,0,-3,4,-1,\"A  B\""));
        Assert.Equal("ColdHarbor", row.Name);
        Assert.Equal("A  B", row.Text);
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogue_RepeatedCall_ReturnsEqualRows()
    {
        Assert.Equal(OriginalLioText.LoadRogue(OriginalAssets.Root!), OriginalLioText.LoadRogue(OriginalAssets.Root!));
        Assert.Equal(OriginalLioSound.LoadRogue(OriginalAssets.Root!), OriginalLioSound.LoadRogue(OriginalAssets.Root!));
    }
}
