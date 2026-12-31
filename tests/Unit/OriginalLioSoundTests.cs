using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F329–RT-F334: the six dock Sound rows (LIO type 7) of the pinned Rogue.lio, decoded by
/// <see cref="OriginalLioSound"/> from emulator field names only (RECONSTRUCTED, bb97579). Pinned-asset facts
/// are skipped without the original assets; synthetic facts build rows with <see cref="RawRecordReader"/>.
/// </summary>
public sealed class OriginalLioSoundTests
{
    private static IReadOnlyList<OriginalLioSound> Rows() => OriginalLioSound.LoadRogue(OriginalAssets.Root!);

    private static OriginalLioSound Expected(int row, int id, string name, int x, int y, int width, int height, int trailingField = 0) =>
        new(row, id, name, x, y, width, height, 0, -3, -1, 1000, true, 0, 0, 0, 500, -1, "None", "None",
            0, 0, 0, 0, 0, 0, "SFAmbient", "docking_proceedure", 0, trailingField);

    private static string[] SoundFields()
    {
        var f = new string[OriginalLioSound.FieldCount];
        f[0] = "7"; f[1] = "v23"; f[2] = "74"; f[3] = "\"Northern Cross DockD\"";
        f[4] = "26174"; f[5] = "3678"; f[6] = "120"; f[7] = "20"; f[8] = "0"; f[9] = "-3";
        f[10] = "-1"; f[11] = "1000"; f[12] = "1"; f[13] = "0"; f[14] = "0"; f[15] = "0"; f[16] = "500"; f[17] = "-1";
        f[18] = "\"None\""; f[19] = "\"None\"";
        for (var i = 20; i <= 25; i++) f[i] = "0";
        f[26] = "\"SFAmbient\""; f[27] = "\"docking_proceedure\""; f[28] = "0"; f[29] = "0";
        return f;
    }

    private static OriginalLioObject ObjectFrom(string[] fields, string sourceFile = "LIO/Rogue.lio") =>
        OriginalLio.FromRecords(RawRecordReader.Parse(string.Join(",", fields), sourceFile))[0];

    private static OriginalLioSound SoundFrom(string[] fields) => OriginalLioSound.From(ObjectFrom(fields));

    [RequiresOriginalAssetsFact]
    public void GoldenRows_MatchTheLioText()
    {
        var rows = Rows().ToDictionary(r => r.Row);
        Assert.Equal(Expected(43, 74, "Northern Cross DockD", 26174, 3678, 120, 20), rows[43]);
        Assert.Equal(Expected(44, 75, "Cassandra Dock", 26254, 21390, 100, 200), rows[44]);
        Assert.Equal(Expected(45, 76, "YankeeDockA", 7246, 27342, 20, 140), rows[45]);
        Assert.Equal(Expected(46, 77, "YankeeDockB", 6558, 27342, 20, 140), rows[46]);
        Assert.Equal(Expected(47, 78, "YankeeDockC", 6894, 26990, 140, 20), rows[47]);
        Assert.Equal(Expected(48, 79, "YankeeDockD", 6894, 27662, 140, 20), rows[48]);
    }

    [RequiresOriginalAssetsFact]
    public void PinnedDockRows_ShareTheSoundSettings()
    {
        var dock = Rows().Where(r => r.Row is >= 43 and <= 48).ToArray();
        Assert.Equal(6, dock.Length);
        Assert.All(dock, r => Assert.Equal(Expected(r.Row, r.Id, r.Name, r.X, r.Y, r.Width, r.Height), r));
        Assert.All(dock, r =>
        {
            Assert.Equal((0, -3, -1, 1000, true, 0, 0, 0, 500, -1), (r.RelativeId, r.HuntFrequency, r.Frequency, r.PlayOdds,
                r.IsTriggeredOnEntry, r.TriggerDelay, r.SoundVolume, r.MinPlayerCount, r.MaxPlayerCount, r.InactiveFrame));
            Assert.Equal(("None", "None", 0, 0, 0, 0, 0, 0, "SFAmbient", "docking_proceedure", 0, 0),
                (r.SoundGfxBlobName, r.SoundGfxBlobId, r.LightPermutation, r.PaletteOffset, r.Hue, r.Saturation, r.Value,
                    r.AnimationTime, r.SoundBlobName, r.SoundBlobId, r.Simultaneous, r.TrailingField));
        });
    }

    [RequiresOriginalAssetsFact]
    public void FromLio_ReturnsAllFifteenSoundRows_InFileOrder()
    {
        var rows = Rows();
        Assert.Equal(15, rows.Count);
        Assert.Equal(new[] { 12, 40, 41, 42, 43, 44, 45, 46, 47, 48, 60, 61, 62, 63, 64 }, rows.Select(r => r.Row).ToArray());
    }

    [RequiresOriginalAssetsFact]
    public void LoadRogue_UsesOriginalLioLoadRogue()
    {
        Assert.Equal(OriginalLioSound.FromLio(OriginalLio.LoadRogue(OriginalAssets.Root!)), Rows());
    }

    [Fact]
    public void Constants_NameTheEmulatorFieldIndices()
    {
        Assert.Equal(7, OriginalLioSound.LioType);
        Assert.Equal(30, OriginalLioSound.FieldCount);
        Assert.Equal(10, OriginalLioSound.FFrequency);
        Assert.Equal(11, OriginalLioSound.FPlayOdds);
        Assert.Equal(12, OriginalLioSound.FIsTriggeredOnEntry);
        Assert.Equal(13, OriginalLioSound.FTriggerDelay);
        Assert.Equal(14, OriginalLioSound.FSoundVolume);
        Assert.Equal(15, OriginalLioSound.FMinPlayerCount);
        Assert.Equal(16, OriginalLioSound.FMaxPlayerCount);
        Assert.Equal(17, OriginalLioSound.FInactiveFrame);
        Assert.Equal(18, OriginalLioSound.FSoundGfxBlobName);
        Assert.Equal(19, OriginalLioSound.FSoundGfxBlobId);
        Assert.Equal(20, OriginalLioSound.FLightPermutation);
        Assert.Equal(21, OriginalLioSound.FPaletteOffset);
        Assert.Equal(22, OriginalLioSound.FHue);
        Assert.Equal(23, OriginalLioSound.FSaturation);
        Assert.Equal(24, OriginalLioSound.FValue);
        Assert.Equal(25, OriginalLioSound.FAnimationTime);
        Assert.Equal(26, OriginalLioSound.FSoundBlobName);
        Assert.Equal(27, OriginalLioSound.FSoundBlobId);
        Assert.Equal(28, OriginalLioSound.FSimultaneous);
        Assert.Equal(29, OriginalLioSound.FTrailingField);
    }

    [Fact]
    public void From_DecodesSyntheticSoundRowExactly()
    {
        Assert.Equal(Expected(1, 74, "Northern Cross DockD", 26174, 3678, 120, 20), SoundFrom(SoundFields()));
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("1", true)]
    [InlineData("2", true)]
    [InlineData("-1", true)]
    public void From_TreatsAnyNonZeroTriggerAsTrue(string raw, bool expected)
    {
        var f = SoundFields();
        f[OriginalLioSound.FIsTriggeredOnEntry] = raw;
        Assert.Equal(expected, SoundFrom(f).IsTriggeredOnEntry);
    }

    [Fact]
    public void From_TrailingFieldIsPreservedRawAndLimitsAsWritten()
    {
        // f[29] is preserved verbatim as a raw int (no meaning assigned), so rows differing only there
        // decode to different records; the 30-field count is still enforced (see From_RejectsWrongFieldCount).
        var withZero = SoundFrom(SoundFields());
        Assert.Equal(0, withZero.TrailingField);
        var f = SoundFields();
        f[OriginalLioSound.FTrailingField] = "7";
        f[OriginalLioSound.FMinPlayerCount] = "500";
        f[OriginalLioSound.FMaxPlayerCount] = "-1";
        var s = SoundFrom(f);
        Assert.Equal(withZero with { MinPlayerCount = 500, MaxPlayerCount = -1, TrailingField = 7 }, s);
        Assert.Equal(7, s.TrailingField);
        Assert.NotEqual(withZero, s);
        Assert.Equal((500, -1), (s.MinPlayerCount, s.MaxPlayerCount)); // no clamping, no limit interpretation
        var negative = SoundFields();
        negative[OriginalLioSound.FTrailingField] = "-5";
        Assert.Equal(-5, SoundFrom(negative).TrailingField);
    }

    [Fact]
    public void From_NonIntegerTrailingField_Throws()
    {
        var f = SoundFields();
        f[OriginalLioSound.FTrailingField] = "loud";
        Assert.Throws<OriginalDataFormatException>(() => SoundFrom(f));
    }

    [Fact]
    public void From_DecodesSyntheticRowWithTrailingField42()
    {
        var f = SoundFields();
        f[2] = "901"; f[3] = "\"SyntheticSound\"";
        f[4] = "11"; f[5] = "22"; f[6] = "33"; f[7] = "44"; f[8] = "5"; f[9] = "-7";
        f[10] = "7"; f[11] = "250"; f[12] = "0"; f[13] = "9"; f[14] = "33"; f[15] = "-1"; f[16] = "999"; f[17] = "-5";
        f[18] = "GfxName"; f[19] = "gfxId";
        for (var i = 20; i <= 25; i++) f[i] = (i - 18).ToString();
        f[26] = "BlobName"; f[27] = "blobId"; f[28] = "8"; f[29] = "42";
        Assert.Equal(new OriginalLioSound(1, 901, "SyntheticSound", 11, 22, 33, 44, 5, -7,
            7, 250, false, 9, 33, -1, 999, -5, "GfxName", "gfxId", 2, 3, 4, 5, 6, 7,
            "BlobName", "blobId", 8, 42), SoundFrom(f));
    }

    [RequiresOriginalAssetsFact]
    public void PinnedAmbientRows63And64_DecodeTheirOwnValues()
    {
        var rows = Rows();
        Assert.Equal(new OriginalLioSound(63, 88, "AmbientA", 27006, 20942, 300, 400, 0, -3, -1, 1000, true, 0, 0, 0, 500, -1,
            "GraziWeapons", "GraziBigMine", 0, 0, 0, 0, 0, 0, "SFAmbient", "space_radio_lp", 0, 0),
            Assert.Single(rows, r => r.Row == 63));
        Assert.Equal(new OriginalLioSound(64, 89, "AmbientB", 26558, 19438, 300, 400, 0, -3, -1, 1000, true, 0, 0, 0, 500, -1,
            "GraziWeapons", "GraziBigMine", 0, 0, 0, 0, 0, 0, "SFAmbient", "ambience_lp", 0, 0),
            Assert.Single(rows, r => r.Row == 64));
    }

    [Fact]
    public void From_QuotedStringsKeepTheirInteriorVerbatim()
    {
        // Merged RT-F297/F298 shape: quoted interiors are kept as written (unlike the emulator's
        // GetQuotedString trim); the pinned file's values carry no padding.
        var f = SoundFields();
        f[OriginalLioSound.FSoundBlobName] = "\"  SFAmbient  \"";
        f[OriginalLioSound.FSoundGfxBlobName] = "None"; // unquoted also accepted, as in the file
        var s = SoundFrom(f);
        Assert.Equal("  SFAmbient  ", s.SoundBlobName);
        Assert.Equal("None", s.SoundGfxBlobName);
    }

    [Fact]
    public void From_RejectsNonSoundRow()
    {
        var f = SoundFields();
        f[0] = "4";
        Assert.Throws<OriginalDataException>(() => SoundFrom(f));
    }

    [Theory]
    [InlineData(29)]
    [InlineData(31)]
    public void From_RejectsWrongFieldCount(int fieldCount)
    {
        var f = SoundFields().Take(fieldCount).Append("0").ToArray();
        if (fieldCount == 29) f = SoundFields().Take(29).ToArray();
        Assert.Throws<OriginalDataFormatException>(() => SoundFrom(f));
    }

    [Fact]
    public void From_RejectsNonIntegerTypeField()
    {
        var f = SoundFields();
        f[OriginalLioSound.FFrequency] = "loud";
        Assert.Throws<OriginalDataFormatException>(() => SoundFrom(f));
    }

    [Fact]
    public void From_RejectsNullRow()
    {
        Assert.Throws<ArgumentNullException>(() => OriginalLioSound.From(null!));
        Assert.Throws<ArgumentNullException>(() => OriginalLioSound.FromLio(null!));
    }

    [Fact]
    public void FromLio_SkipsOtherKindsAndKeepsFileOrder()
    {
        var warp = SoundFields(); warp[0] = "4"; warp[2] = "1";
        var text = SoundFields(); text[0] = "8"; text[2] = "9";
        var first = SoundFields(); first[2] = "74";
        var second = SoundFields(); second[2] = "75"; second[3] = "\"Cassandra Dock\"";
        var rows = OriginalLioSound.FromLio(new[] { ObjectFrom(warp), ObjectFrom(first), ObjectFrom(text), ObjectFrom(second) });
        Assert.Equal(new[] { 74, 75 }, rows.Select(r => r.Id).ToArray());
    }

    [Fact]
    public void FromLio_KeepsDuplicateSoundRows()
    {
        var rows = OriginalLioSound.FromLio(new[] { ObjectFrom(SoundFields()), ObjectFrom(SoundFields()) });
        Assert.Equal(2, rows.Count);
        Assert.Equal(rows[0], rows[1]); // duplicate entries are kept, not de-duplicated
        var other = SoundFields(); other[4] = "1";
        Assert.NotEqual(rows[0], SoundFrom(other)); // same Id, different X: different record
    }

    [Fact]
    public void From_IsRepeatableAndDoesNotMutateInput()
    {
        var obj = ObjectFrom(SoundFields());
        var first = OriginalLioSound.From(obj);
        var second = OriginalLioSound.From(obj);
        Assert.Equal(first, second);
        Assert.Equal(30, obj.Record.FieldCount);
    }

    [Fact]
    public void FromLio_ReturnsIndependentLists()
    {
        var input = new List<OriginalLioObject> { ObjectFrom(SoundFields()) };
        var first = OriginalLioSound.FromLio(input);
        input.Clear();
        var second = OriginalLioSound.FromLio(new[] { ObjectFrom(SoundFields()) });
        Assert.Single(first);
        Assert.Equal(first, second);
        Assert.NotSame(first, second);
    }
}
