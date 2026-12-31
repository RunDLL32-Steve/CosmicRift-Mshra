using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F323-RT-F328: raw-only golden pins for LIO/Rogue.lio rows 37-42 through the unmodified
/// <see cref="OriginalLio.LoadRogue"/> (hash-verified pinned file), selected by row number and name/id.
/// Rows 37-39 are Hide (type 5) repair docks; rows 40-42 are Sound (type 7) Northern Cross docks.
/// Every header value and every <c>TypeFields</c> value (<c>f[10]</c> onward) is asserted raw and verbatim:
/// no tail-field meaning is decoded, no playback, display or repair-dock behaviour is implemented here.
/// Asset-gated tests are Skipped without the pinned assets; the synthetic tests exercise the parser's own rules.
/// </summary>
public sealed class OriginalRepairDockNorthernCrossDockLioTests
{
    private sealed record Pin(
        string Feature, int Row, OriginalLioKind Kind, string TypeToken,
        int Id, string Name, int X, int Y, int Width, int Height,
        int RelativeId, int HuntFrequency, int FieldCount, string[] TypeFields);

    private static readonly string[] HideTail = ["1", "0", "0", "0", "0", "500", "0", "99999", "1", "-1", "-407", "0", "0", "", "0"];

    private static string[] HideFields(string f25) => [.. HideTail, f25, "0", "0"];

    private static readonly string[] SoundFields =
        ["-1", "1000", "1", "0", "0", "0", "500", "-1", "None", "None", "0", "0", "0", "0", "0", "0", "SFAmbient", "docking_proceedure", "0", "0"];

    private static readonly Pin[] Pins =
    [
        new("RT-F323", 37, OriginalLioKind.Hide, "5", 68, "RepairDockB", 27616, 1904, 0, 0, 0, -3, 28, HideFields("1")),
        new("RT-F324", 38, OriginalLioKind.Hide, "5", 69, "RepairDockC", 24432, 23008, 0, 0, 0, -3, 28, HideFields("2")),
        new("RT-F325", 39, OriginalLioKind.Hide, "5", 70, "RepairDockD", 5040, 26480, 0, 0, 0, -3, 28, HideFields("3")),
        new("RT-F326", 40, OriginalLioKind.Sound, "7", 71, "Northern Cross DockA", 25806, 3294, 20, 140, 0, -3, 30, SoundFields),
        new("RT-F327", 41, OriginalLioKind.Sound, "7", 72, "Northern Cross DockB", 26558, 3294, 20, 140, 0, -3, 30, SoundFields),
        new("RT-F328", 42, OriginalLioKind.Sound, "7", 73, "Northern Cross DockC", 26174, 2926, 120, 20, 0, -3, 30, SoundFields),
    ];

    private static IReadOnlyList<OriginalLioObject> Rows() => OriginalLio.LoadRogue(OriginalAssets.Root!);

    private static OriginalLioObject PinByRowAndId(IReadOnlyList<OriginalLioObject> rows, Pin pin) =>
        Assert.Single(rows, r => r.Row == pin.Row && r.Id == pin.Id);

    private static void AssertPin(IReadOnlyList<OriginalLioObject> rows, Pin pin)
    {
        Assert.Single(rows, r => r.Row == pin.Row);
        Assert.Single(rows, r => r.Id == pin.Id);
        Assert.Single(rows, r => r.Name == pin.Name);
        var row = PinByRowAndId(rows, pin);
        Assert.Equal(pin.Row, row.Row);
        Assert.Equal(pin.Kind, row.Kind);
        Assert.Equal(pin.TypeToken, row.Record.Value(0));
        Assert.Equal(pin.TypeToken, row.Record.Int(0).Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("v23", row.Version);
        Assert.Equal("v23", row.Record.Value(1));
        Assert.Equal(pin.Id, row.Id);
        Assert.Equal(pin.Name, row.Name);
        Assert.Equal((pin.X, pin.Y, pin.Width, pin.Height, pin.RelativeId, pin.HuntFrequency),
            (row.X, row.Y, row.Width, row.Height, row.RelativeId, row.HuntFrequency));
        Assert.Equal(pin.FieldCount, row.Record.FieldCount);
        Assert.Equal(pin.FieldCount - 10, row.TypeFields.Count);
        Assert.Equal(pin.TypeFields, row.TypeFields.Select(f => f.Value).ToArray());
        Assert.Equal(Enumerable.Range(10, pin.TypeFields.Length), row.TypeFields.Select(f => f.Index));
        for (var i = 0; i < pin.TypeFields.Length; i++)
            Assert.Equal(pin.TypeFields[i], row.Record.Value(10 + i));
    }

    [RequiresOriginalAssetsFact]
    public void RepairDockB_Row37_MatchesFullLioRecord()
    {
        var row = PinByRowAndId(Rows(), Pins[0]);
        AssertPin(Rows(), Pins[0]);
        Assert.Equal(-407, row.Record.Int(20).Value);
        Assert.Equal("", row.Record.Value(23));
        Assert.Equal("", row.TypeFields[13].Value);
    }

    [RequiresOriginalAssetsFact]
    public void RepairDockC_Row38_MatchesFullLioRecord()
    {
        var row = PinByRowAndId(Rows(), Pins[1]);
        AssertPin(Rows(), Pins[1]);
        Assert.Equal(-407, row.Record.Int(20).Value);
        Assert.Equal("", row.Record.Value(23));
        Assert.Equal("2", row.TypeFields[15].Value);
    }

    [RequiresOriginalAssetsFact]
    public void RepairDockD_Row39_MatchesFullLioRecord()
    {
        var row = PinByRowAndId(Rows(), Pins[2]);
        AssertPin(Rows(), Pins[2]);
        Assert.Equal(-407, row.Record.Int(20).Value);
        Assert.Equal("", row.Record.Value(23));
        Assert.Equal("3", row.TypeFields[15].Value);
    }

    [RequiresOriginalAssetsFact]
    public void NorthernCrossDockA_Row40_MatchesFullLioRecord()
    {
        var row = PinByRowAndId(Rows(), Pins[3]);
        AssertPin(Rows(), Pins[3]);
        Assert.Equal("SFAmbient", row.Record.Value(26));
        Assert.Equal("docking_proceedure", row.Record.Value(27));
    }

    [RequiresOriginalAssetsFact]
    public void NorthernCrossDockB_Row41_MatchesFullLioRecord()
    {
        var row = PinByRowAndId(Rows(), Pins[4]);
        AssertPin(Rows(), Pins[4]);
        Assert.Equal("SFAmbient", row.Record.Value(26));
        Assert.Equal("docking_proceedure", row.Record.Value(27));
    }

    [RequiresOriginalAssetsFact]
    public void NorthernCrossDockC_Row42_MatchesFullLioRecord()
    {
        var row = PinByRowAndId(Rows(), Pins[5]);
        AssertPin(Rows(), Pins[5]);
        Assert.Equal("SFAmbient", row.Record.Value(26));
        Assert.Equal("docking_proceedure", row.Record.Value(27));
    }

    [RequiresOriginalAssetsFact]
    public void AllSixPins_AreInFileOrder_WithUniqueRowsIdsAndNames()
    {
        var rows = Rows();
        var pinned = rows.Where(r => r.Row is >= 37 and <= 42).ToArray();
        Assert.Equal(Pins.Select(p => p.Row), pinned.Select(r => r.Row));
        Assert.Equal(Pins.Select(p => p.Id), pinned.Select(r => r.Id));
        Assert.Equal(Pins.Select(p => p.Name), pinned.Select(r => r.Name));
        foreach (var pin in Pins) AssertPin(rows, pin);
        // The pinned rows are distinct records, not one row reported six ways.
        for (var i = 0; i < Pins.Length; i++)
            for (var j = i + 1; j < Pins.Length; j++)
                Assert.NotEqual(PinByRowAndId(rows, Pins[i]).Record.RowNumber, PinByRowAndId(rows, Pins[j]).Record.RowNumber);
    }

    [RequiresOriginalAssetsFact]
    public void TypeFields_AreF10Onward_WithEmptyFieldAsEmptyString()
    {
        var rows = Rows();
        foreach (var pin in Pins)
        {
            var row = PinByRowAndId(rows, pin);
            Assert.Equal(OriginalLio.CommonFieldCount, 10);
            Assert.Equal(pin.FieldCount - 10, row.TypeFields.Count);
            Assert.Equal(Enumerable.Range(10, pin.TypeFields.Length), row.TypeFields.Select(f => f.Index));
            for (var i = 0; i < pin.TypeFields.Length; i++)
                Assert.Equal(row.Record.Fields[10 + i], row.TypeFields[i]);
        }
        // Hide rows 37-39: f[23] is empty in the file, and stays "" after parsing (not "0", not null).
        foreach (var pin in Pins.Take(3))
        {
            var row = PinByRowAndId(rows, pin);
            Assert.Equal("", row.Record.Value(23));
            Assert.Equal("", row.TypeFields[13].Value);
            Assert.Equal(23, row.TypeFields[13].Index);
        }
    }

    [RequiresOriginalAssetsFact]
    public void HideRows_37To39_TypeFields_MatchRawSequence()
    {
        var rows = Rows();
        var hides = Pins.Take(3).Select(p => PinByRowAndId(rows, p)).ToArray();
        Assert.Equal(HideFields("1"), hides[0].TypeFields.Select(f => f.Value).ToArray());
        Assert.Equal(HideFields("2"), hides[1].TypeFields.Select(f => f.Value).ToArray());
        Assert.Equal(HideFields("3"), hides[2].TypeFields.Select(f => f.Value).ToArray());
        // f[20] is the actor (-407) on every hide row; f[25] is the only tail value that varies.
        Assert.All(hides, r => Assert.Equal(-407, r.Record.Int(20).Value));
        Assert.Equal(new[] { "1", "2", "3" }, hides.Select(r => r.TypeFields[15].Value));
        Assert.Equal(new[] { 25, 25, 25 }, hides.Select(r => r.TypeFields[15].Index));
        for (var i = 0; i < 18; i++)
        {
            if (i == 15) continue;
            Assert.Equal(hides[0].TypeFields[i].Value, hides[1].TypeFields[i].Value);
            Assert.Equal(hides[0].TypeFields[i].Value, hides[2].TypeFields[i].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void SoundRows_40To42_TypeFields_MatchRawSequence()
    {
        var rows = Rows();
        var sounds = Pins.Skip(3).Select(p => PinByRowAndId(rows, p)).ToArray();
        foreach (var row in sounds)
            Assert.Equal(SoundFields, row.TypeFields.Select(f => f.Value).ToArray());
        Assert.All(sounds, r => Assert.Equal("SFAmbient", r.Record.Value(26)));
        Assert.All(sounds, r => Assert.Equal("docking_proceedure", r.Record.Value(27)));
        Assert.Equal(new[] { 26, 26, 26 }, sounds.Select(r => r.TypeFields[16].Index));
        Assert.Equal(new[] { 27, 27, 27 }, sounds.Select(r => r.TypeFields[17].Index));
    }

    [RequiresOriginalAssetsFact]
    public void NorthernCrossSoundRows_AreAlsoDockingRecords_WithRawTailStillOnRawRecord()
    {
        var docking = OriginalDockingRecords.Load(OriginalAssets.Root!);
        var rows = Rows();
        foreach (var pin in Pins.Skip(3))
        {
            var dock = Assert.Single(docking, d => d.Row == pin.Row);
            Assert.Equal((pin.Id, pin.Name, pin.X, pin.Y, pin.Width, pin.Height),
                (dock.Id, dock.Name, dock.X, dock.Y, dock.Width, dock.Height));
            Assert.Equal(("SFAmbient", "docking_proceedure"), (dock.SoundArchive, dock.SoundName));
            // The narrow typed reader exposes only the header and f[26]/f[27]; f[10]..f[25] and
            // f[28]/f[29] stay on the underlying RawRecord, still raw.
            Assert.Equal(30, dock.Record.FieldCount);
            Assert.Equal(SoundFields, dock.Record.Fields.Skip(10).Select(f => f.Value).ToArray());
            Assert.Equal(PinByRowAndId(rows, pin).Record.RowNumber, dock.Record.RowNumber);
        }
    }

    [RequiresOriginalAssetsFact]
    public void MixedValues_AcrossTheSixRows_AreNotConflated()
    {
        var rows = Rows();
        var pinned = Pins.Select(p => PinByRowAndId(rows, p)).ToArray();
        Assert.Equal(new[] { 37, 38, 39, 40, 41, 42 }, pinned.Select(r => r.Row));
        Assert.Equal(new[] { 68, 69, 70, 71, 72, 73 }, pinned.Select(r => r.Id));
        Assert.Equal(new[] { 27616, 24432, 5040, 25806, 26558, 26174 }, pinned.Select(r => r.X));
        Assert.Equal(new[] { 1904, 23008, 26480, 3294, 3294, 2926 }, pinned.Select(r => r.Y));
        Assert.Equal(new[] { 0, 0, 0, 20, 20, 120 }, pinned.Select(r => r.Width));
        Assert.Equal(new[] { 0, 0, 0, 140, 140, 20 }, pinned.Select(r => r.Height));
        Assert.Equal(new[] { 28, 28, 28, 30, 30, 30 }, pinned.Select(r => r.Record.FieldCount));
        // Hides are 0x0 and sounds are not; DockA/DockB share Y, width and height but differ in X;
        // the first type field is "1" for hides and "-1" for sounds.
        Assert.All(pinned.Take(3), r => Assert.Equal((0, 0), (r.Width, r.Height)));
        Assert.All(pinned.Skip(3), r => Assert.True(r.Width > 0 && r.Height > 0));
        Assert.Equal((3294, 20, 140), (pinned[3].Y, pinned[3].Width, pinned[3].Height));
        Assert.Equal((pinned[3].Y, pinned[3].Width, pinned[3].Height), (pinned[4].Y, pinned[4].Width, pinned[4].Height));
        Assert.NotEqual(pinned[3].X, pinned[4].X);
        Assert.Equal(new[] { "1", "1", "1", "-1", "-1", "-1" }, pinned.Select(r => r.TypeFields[0].Value));
    }

    [RequiresOriginalAssetsFact]
    public void DuplicateRowsOrIds_DoNotExistInTheLoadedFile()
    {
        var rows = Rows();
        Assert.Equal(rows.Count, rows.Select(r => r.Row).Distinct().Count());
        Assert.Equal(rows.Count, rows.Select(r => r.Id).Distinct().Count());
        // A Row from one pin with the Id (or name) of another matches nothing: selection is by both.
        foreach (var pin in Pins)
            foreach (var other in Pins.Where(o => o.Row != pin.Row))
            {
                Assert.DoesNotContain(rows, r => r.Row == pin.Row && r.Id == other.Id);
                Assert.DoesNotContain(rows, r => r.Row == pin.Row && r.Name == other.Name);
            }
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedLoads_AndOutOfOrderLookups_GiveIdenticalPins()
    {
        var first = Rows();
        var second = Rows().Reverse().ToArray();
        Assert.False(ReferenceEquals(first, second));
        foreach (var pin in Pins)
        {
            var a = PinByRowAndId(first, pin);
            var b = PinByRowAndId(second, pin);
            Assert.Equal((a.Kind, a.Version, a.Id, a.Name, a.X, a.Y, a.Width, a.Height, a.RelativeId, a.HuntFrequency),
                (b.Kind, b.Version, b.Id, b.Name, b.X, b.Y, b.Width, b.Height, b.RelativeId, b.HuntFrequency));
            Assert.Equal(a.Record.FieldCount, b.Record.FieldCount);
            Assert.Equal(a.TypeFields.Select(f => f.Value).ToArray(), b.TypeFields.Select(f => f.Value).ToArray());
        }
        // Loading again still yields the pinned rows in file order.
        Assert.Equal(new[] { 37, 38, 39, 40, 41, 42 }, Rows().Where(r => r.Row is >= 37 and <= 42).Select(r => r.Row));
    }

    [RequiresOriginalLevelFact]
    public void RepairDockBCAndD_StillLandOnTerrain9()
    {
        // The terrain cross-check in OriginalLevelTests.RogueLioStationHidesLandOnTheirLevelTerrain
        // already asserts this; this pin does not replace it, it only re-states it for rows 37-39.
        var grid = OriginalLevel.LoadRogue(OriginalAssets.Root!).CollisionGrid;
        foreach (var pin in Pins.Take(3))
        {
            var row = PinByRowAndId(Rows(), pin);
            var (tx, ty) = grid.TileAtPixel(row.X, row.Y);
            Assert.Equal(9, grid.TerrainAt(tx, ty));
            Assert.False(grid.IsBlocked(tx, ty));
        }
    }

    private const string Hide37 =
        "5,v23,68,\"RepairDockB\",27616,1904,0,0,0,-3,     1,0,0,0, 0,500,0,99999, 1,-1,-407, 0,0,,0,1, 0,0";

    [Fact]
    public void SyntheticTypeFields_AreF10Onward_WithEmptyFieldAsEmptyString()
    {
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(Hide37 + "\r\n"), "t.lio");
        var row = Assert.Single(rows);
        Assert.Equal(28, row.Record.FieldCount);
        Assert.Equal(18, row.TypeFields.Count);
        Assert.Equal(Enumerable.Range(10, 18), row.TypeFields.Select(f => f.Index));
        // Padding around values does not leak into Value; the empty f[23] stays "".
        Assert.Equal("1", row.TypeFields[0].Value);
        Assert.Equal("", row.TypeFields[13].Value);
        Assert.Equal("", row.Record.Value(23));
        Assert.Equal(HideFields("1"), row.TypeFields.Select(f => f.Value).ToArray());
        // TypeFields is rebuilt on every access: mutating one returned array does not affect the next.
        var first = row.TypeFields.ToArray();
        first[0] = new RawField(10, "999", "999", false);
        Assert.Equal("1", row.TypeFields[0].Value);
        Assert.NotSame(first, row.TypeFields.ToArray());
    }

    [Fact]
    public void SyntheticQuotedNameWithComma_DoesNotShiftFields()
    {
        const string line =
            "5,v23,68,\"Repair,Dock B\",27616,1904,0,0,0,-3,1,0,0,0,0,500,0,99999,1,-1,-407,0,0,,0,1,0,0";
        var row = Assert.Single(OriginalLio.Parse(Encoding.Latin1.GetBytes(line + "\r\n"), "t.lio"));
        Assert.Equal("Repair,Dock B", row.Name);
        Assert.Equal(68, row.Id);
        Assert.Equal(27616, row.X);
        Assert.Equal(28, row.Record.FieldCount);
        Assert.Equal(HideFields("1"), row.TypeFields.Select(f => f.Value).ToArray());
    }

    [Fact]
    public void SyntheticMixedDuplicateAndInvalidRows_AreHandledExplicitly()
    {
        const string other = "5,v23,11,\"RefineryA\",10752,624,0,0,0,-3,1,0,0,0,0,500,0,99999,1,-1,-400,0,0,,0,0,0,0";
        const string duplicateName = "5,v23,99,\"RepairDockB\",27616,1904,0,0,0,-3,1,0,0,0,0,500,0,99999,1,-1,-407,0,0,,0,1,0,0";
        // A second row with the same name but a different id: Parse keeps both, it does not merge or reject duplicates.
        var rows = OriginalLio.Parse(Encoding.Latin1.GetBytes(Hide37 + "\r\n" + other + "\r\n" + duplicateName + "\r\n"), "t.lio");
        Assert.Equal(3, rows.Count);
        Assert.Equal(2, rows.Count(r => r.Name == "RepairDockB"));
        Assert.Equal(new[] { 68, 11, 99 }, rows.Select(r => r.Id));
        Assert.Equal(new[] { 1, 2, 3 }, rows.Select(r => r.Row));
        Assert.Equal(1, rows.Count(r => r.Record.Int(20).Value == -400));

        // Mixed valid + invalid rows fail the whole parse; the bad row is not skipped.
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(
            Encoding.Latin1.GetBytes(Hide37 + "\r\n11,v23,1,\"x\",0,0,0,0,0,0\r\n"), "t.lio"));
        Assert.Throws<OriginalDataFormatException>(() => OriginalLio.Parse(
            Encoding.Latin1.GetBytes(Hide37 + "\r\n5,v23,69,\"RepairDockC\",zero,23008,0,0,0,-3\r\n"), "t.lio"));
    }

    [Theory]
    [InlineData("11,v23,68,\"RepairDockB\",27616,1904,0,0,0,-3")] // unknown type
    [InlineData("5,v25,68,\"RepairDockB\",27616,1904,0,0,0,-3")] // unsupported version
    [InlineData("5,v23,68")] // fewer than the 10 common header fields
    [InlineData("5,v23,68,\"RepairDockB\",27616,1904,0,0,0")] // 9 fields
    [InlineData("5,v23,sixty-eight,\"RepairDockB\",27616,1904,0,0,0,-3")] // non-integer id
    public void InvalidLioRows_AreRejected_NotGuessed(string line)
    {
        Assert.Throws<OriginalDataFormatException>(() =>
            OriginalLio.FromRecords(RawRecordReader.Parse(line, "LIO/Rogue.lio")));
    }
}
