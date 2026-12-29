using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F065 docking type-7 records (data only): <see cref="OriginalDockingRecords"/> selects the 13
/// LIO/Rogue.lio rows 12, 40-48 and 60-62 whose f[26]/f[27] are SFAmbient/docking_proceedure, decodes the
/// header and sound fields, and throws on any missing, extra, duplicate or malformed docking row. Synthetic
/// rows are built with <see cref="RawRecordReader"/>; the real-file test is skipped without the assets.
/// </summary>
public sealed class OriginalDockingRecordsTests
{
    private const string Filler = "1,v23,0,\"Filler\",0,0,0,0,0,0";

    private static string DockingLine(string type = "7", string version = "v23", int id = 10, string name = "ColdHarborDock",
        int x = 1719, int y = 1799, int width = 100, int height = 200,
        string archive = "SFAmbient", string member = "docking_proceedure", int fieldCount = 30)
    {
        var fields = new string[fieldCount];
        fields[0] = type;
        fields[1] = version;
        fields[2] = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        fields[3] = $"\"{name}\"";
        fields[4] = x.ToString(System.Globalization.CultureInfo.InvariantCulture);
        fields[5] = y.ToString(System.Globalization.CultureInfo.InvariantCulture);
        fields[6] = width.ToString(System.Globalization.CultureInfo.InvariantCulture);
        fields[7] = height.ToString(System.Globalization.CultureInfo.InvariantCulture);
        for (var i = 8; i < fieldCount && i < 26; i++) fields[i] = "0";
        if (fieldCount > 26) fields[26] = archive;
        if (fieldCount > 27) fields[27] = member;
        if (fieldCount > 28) fields[28] = "0";
        if (fieldCount > 29) fields[29] = "0";
        return string.Join(",", fields);
    }

    /// <summary>Physical lines 1..max row: filler everywhere except the given row overrides.</summary>
    private static IReadOnlyList<RawRecord> Records(params (int Row, string Line)[] overrides)
    {
        var max = overrides.Select(o => o.Row).DefaultIfEmpty(0).Max();
        var byRow = overrides.ToDictionary(o => o.Row, o => o.Line);
        var text = string.Join("\r\n", Enumerable.Range(1, max).Select(row => byRow.TryGetValue(row, out var line) ? line : Filler));
        return RawRecordReader.Parse(text, "LIO/Rogue.lio");
    }

    private static IReadOnlyList<RawRecord> DockingRecords(Func<int, string>? lineForRow = null)
    {
        var overrides = OriginalDockingRecords.ExpectedRows
            .Select(row => (Row: row, Line: lineForRow?.Invoke(row) ?? DockingLine(id: row, name: $"Dock{row}", x: row * 100, y: row * 10, width: 100, height: 20)))
            .ToArray();
        return Records(overrides);
    }

    [Fact]
    public void ExactRowSetIsSelectedAndHeaderAndSoundFieldsDecoded()
    {
        var records = DockingRecords(row => row switch
        {
            12 => DockingLine(),
            62 => DockingLine(id: 87, name: "MarianasDockC", x: 13422, y: 9854, width: 180, height: 20),
            _ => DockingLine(id: row, name: $"Dock{row}", x: row * 100, y: row * 10, width: 100, height: 20),
        });

        var docking = OriginalDockingRecords.FromRecords(records);

        Assert.Equal(OriginalDockingRecords.ExpectedRows, docking.Select(d => d.Row));
        Assert.Equal((12, 10, "ColdHarborDock", 1719, 1799, 100, 200), (docking[0].Row, docking[0].Id, docking[0].Name, docking[0].X, docking[0].Y, docking[0].Width, docking[0].Height));
        Assert.Equal((62, 87, "MarianasDockC", 13422, 9854, 180, 20), (docking[^1].Row, docking[^1].Id, docking[^1].Name, docking[^1].X, docking[^1].Y, docking[^1].Width, docking[^1].Height));
        Assert.All(docking, d => Assert.Equal(("SFAmbient", "docking_proceedure"), (d.SoundArchive, d.SoundName)));
        Assert.All(docking, d => Assert.Equal(30, d.Record.FieldCount));
        Assert.All(docking, d => Assert.Equal(d.Row, d.Record.RowNumber));
    }

    [Fact]
    public void OtherSFAmbientSoundRowsAreExcludedNotErrors()
    {
        var overrides = OriginalDockingRecords.ExpectedRows
            .Select(row => (Row: row, Line: DockingLine(id: row, name: $"Dock{row}")))
            .Append((63, DockingLine(id: 90, name: "SpaceRadio", member: "space_radio_lp")))
            .Append((64, DockingLine(id: 91, name: "Ambience", member: "ambience_lp")))
            .ToArray();

        var docking = OriginalDockingRecords.FromRecords(Records(overrides));

        Assert.Equal(OriginalDockingRecords.ExpectedRows, docking.Select(d => d.Row));
    }

    [Fact]
    public void MissingRowThrows()
    {
        var overrides = OriginalDockingRecords.ExpectedRows.Where(r => r != 48)
            .Select(row => (Row: row, Line: DockingLine(id: row, name: $"Dock{row}"))).ToArray();
        Assert.Throws<OriginalDataException>(() => OriginalDockingRecords.FromRecords(Records(overrides)));
    }

    [Fact]
    public void ExtraRowThrows()
    {
        var overrides = OriginalDockingRecords.ExpectedRows
            .Select(row => (Row: row, Line: DockingLine(id: row, name: $"Dock{row}")))
            .Append((13, DockingLine(id: 99, name: "ExtraDock"))).ToArray();
        Assert.Throws<OriginalDataException>(() => OriginalDockingRecords.FromRecords(Records(overrides)));
    }

    [Fact]
    public void OutOfOrderRowsThrow()
    {
        var records = DockingRecords().Reverse().ToArray();
        Assert.Throws<OriginalDataException>(() => OriginalDockingRecords.FromRecords(records));
    }

    [Theory]
    [InlineData("5")]
    [InlineData("8")]
    public void WrongTypeThrows(string type)
    {
        Assert.Throws<OriginalDataException>(() =>
            OriginalDockingRecords.FromRecords(DockingRecords(row => row == 12 ? DockingLine(type: type) : DockingLine(id: row, name: $"Dock{row}"))));
    }

    [Fact]
    public void WrongVersionThrows()
    {
        Assert.Throws<OriginalDataException>(() =>
            OriginalDockingRecords.FromRecords(DockingRecords(row => row == 12 ? DockingLine(version: "v22") : DockingLine(id: row, name: $"Dock{row}"))));
    }

    [Fact]
    public void WrongFieldCountThrows()
    {
        Assert.Throws<OriginalDataException>(() =>
            OriginalDockingRecords.FromRecords(DockingRecords(row => row == 12 ? DockingLine(fieldCount: 29) : DockingLine(id: row, name: $"Dock{row}"))));
    }

    [Fact]
    public void DockingMemberUnderWrongArchiveThrows()
    {
        Assert.Throws<OriginalDataException>(() =>
            OriginalDockingRecords.FromRecords(DockingRecords(row => row == 12 ? DockingLine(archive: "OtherArchive") : DockingLine(id: row, name: $"Dock{row}"))));
    }

    [Fact]
    public void SFAmbientRowTooShortToHoldMemberThrowsFormatException()
    {
        Assert.Throws<OriginalDataFormatException>(() =>
            OriginalDockingRecords.FromRecords(DockingRecords(row => row == 12 ? DockingLine(fieldCount: 27) : DockingLine(id: row, name: $"Dock{row}"))));
    }

    [Fact]
    public void NullInputThrows()
    {
        Assert.Throws<ArgumentNullException>(() => OriginalDockingRecords.FromRecords(null!));
    }

    [RequiresOriginalAssetsFact]
    public void PinnedRogueLioHasExactlyTheThirteenDockingRecords()
    {
        var docking = OriginalDockingRecords.Load(OriginalAssets.Root!);

        Assert.Equal(13, docking.Count);
        Assert.Equal(new[] { 12, 40, 41, 42, 43, 44, 45, 46, 47, 48, 60, 61, 62 }, docking.Select(d => d.Row));
        Assert.Equal((12, 10, "ColdHarborDock", 1719, 1799, 100, 200), (docking[0].Row, docking[0].Id, docking[0].Name, docking[0].X, docking[0].Y, docking[0].Width, docking[0].Height));
        Assert.Equal((62, 87, "MarianasDockC", 13422, 9854, 180, 20), (docking[^1].Row, docking[^1].Id, docking[^1].Name, docking[^1].X, docking[^1].Y, docking[^1].Width, docking[^1].Height));
        Assert.All(docking, d => Assert.Equal(("SFAmbient", "docking_proceedure"), (d.SoundArchive, d.SoundName)));
        Assert.All(docking, d => Assert.Equal(30, d.Record.FieldCount));
        Assert.All(docking, d => Assert.Equal("7", d.Record.Value(0)));
        Assert.All(docking, d => Assert.Equal("v23", d.Record.Value(1)));
    }
}
