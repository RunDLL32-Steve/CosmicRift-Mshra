using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F299–RT-F304: LIO/Rogue.lio type 5 (Hide) rows 13–18 (RefineryA/B,
/// Global Tellerium SpawnA/C, Global Krandazite SpawnA, MeteorShowerA), read through the existing
/// unmodified <see cref="OriginalLio"/>, <see cref="OriginalMineralSpawns"/> and
/// <see cref="OriginalMeteorShowerSpawns"/> readers. Values are raw, by field index; no field meaning is
/// interpreted. The RT-F299–RT-F304 boxes stay OPEN. Asset-gated tests are skipped without the pinned
/// original assets; the synthetic reader guards run unconditionally.
/// </summary>
public sealed class OriginalLioRefineryMineralMeteorPinsTests
{
    // Integer fields exposed by the typed readers: f[4]–f[22] and f[24]–f[27] (f[23] is empty text).
    private static readonly int[] Indexes = [.. Enumerable.Range(4, 19), 24, 25, 26, 27];

    private sealed record HidePin(int Row, int Id, string Name, int[] Values, string F23)
    {
        public int ValueAt(int index) => Values[Array.IndexOf(Indexes, index)];
    }

    private static readonly HidePin[] Pins =
    [
        new(13, 11, "RefineryA",
            [10752, 624, 0, 0, 0, -3, 1, 0, 0, 0, 0, 500, 0, 99999, 1, -1, -400, 0, 0, 0, -1, 0, 0], ""),
        new(14, 12, "RefineryB",
            [29504, 29776, 0, 0, 0, -3, 1, 0, 0, 0, 0, 500, 0, 99999, 1, -1, -400, 0, 0, 0, -1, 0, 0], ""),
        new(15, 16, "Global Tellerium SpawnA",
            [19280, 10160, 2000, 2000, 0, -3, 1, 3000, 6000, 1, 0, 500, 0, 99999, 1, 100, 2003, 1, 0, 0, 0, 350, 15], ""),
        new(16, 26, "Global Tellerium SpawnC",
            [4688, 8160, 2000, 2000, 0, -3, 1, 4500, 4500, 1, 0, 500, 0, 99999, 1, 100, 2003, 1, 0, 0, -1, 350, 15], ""),
        new(17, 27, "Global Krandazite SpawnA",
            [13520, 8768, 8000, 8000, 0, -3, 1, 4500, 4500, 1, 0, 500, 0, 99999, 1, 50, 2005, 1, 0, 0, 0, 350, 10], ""),
        new(18, 46, "MeteorShowerA",
            [16064, 13872, 15000, 15000, 0, -3, 1, 6000, 6000, 1, 0, 500, 500, 99999, -1, 3, -402, 0, 0, 0, 9999, 0, 0],
            "Meteor Shower Detected!"),
    ];

    private static void AssertHeader(OriginalLioObject row, HidePin pin)
    {
        Assert.Equal(pin.Row, row.Row);
        Assert.Equal(OriginalLioKind.Hide, row.Kind);
        Assert.Equal("v23", row.Version);
        Assert.Equal(28, row.Record.FieldCount);
        Assert.Equal("5", row.Record.Value(0));
        Assert.Equal("v23", row.Record.Value(1));
        Assert.Equal(pin.Id, row.Record.Int(2).Value);
        Assert.Equal(pin.Name, row.Record.Value(3));
        Assert.Equal(pin.F23, row.Record.Value(23));
    }

    private static void AssertHide(OriginalLioObject row, HidePin pin)
    {
        AssertHeader(row, pin);
        foreach (var index in Indexes)
            Assert.Equal(pin.ValueAt(index), row.Record.Int(index).Value);
    }

    private static void AssertMineral(OriginalMineralSpawn row, HidePin pin)
    {
        Assert.Equal(pin.Row, row.Row);
        Assert.Equal(pin.Id, row.Id);
        Assert.Equal(pin.Name, row.Name);
        foreach (var index in Indexes)
            Assert.Equal(pin.ValueAt(index), row.F(index));
    }

    private static void AssertMeteor(OriginalMeteorShowerSpawn row, HidePin pin)
    {
        Assert.Equal(pin.Row, row.Row);
        Assert.Equal(pin.Id, row.Id);
        Assert.Equal(pin.Name, row.Name);
        Assert.Equal(pin.F23, row.Announcement);
        foreach (var index in Indexes)
            Assert.Equal(pin.ValueAt(index), row.F(index));
    }

    [Fact]
    public void Pin_IsHashPinnedRogueLio()
    {
        Assert.Equal(OriginalSafeZones.LioRogue, OriginalLio.LioRogue);
        Assert.Equal("LIO/Rogue.lio", OriginalLio.LioRogue.RelativePath);
        Assert.Equal(9782L, OriginalLio.LioRogue.Length);
        Assert.Equal("73d008c5168efa46f73eaccdd78c461a121d6ae281b6d2a5e95a73e43bec2f6a", OriginalLio.LioRogue.Sha256);
        Assert.Equal(28, OriginalLio.RogueFieldCounts[OriginalLioKind.Hide]);
        Assert.Equal(23, Indexes.Length);
        Assert.All(Pins, p => Assert.Equal(Indexes.Length, p.Values.Length));
    }

    [RequiresOriginalAssetsFact]
    public void HideRows13And14_MatchRawTable()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        foreach (var pin in Pins.Take(2))
            AssertHide(rows.Single(r => r.Row == pin.Row), pin);
    }

    [RequiresOriginalAssetsFact]
    public void MineralRows15To17_MatchRawTable()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        foreach (var pin in Pins.Skip(2).Take(3))
            AssertMineral(rows.Single(r => r.Row == pin.Row), pin);
    }

    [RequiresOriginalAssetsFact]
    public void MeteorShowerRow18_MatchesRawTable()
    {
        var rows = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        AssertMeteor(rows.Single(r => r.Row == 18), Pins[5]);
    }

    [RequiresOriginalAssetsFact]
    public void AllSixRows_AreType5V23HideWith28Fields()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        foreach (var pin in Pins)
            AssertHeader(rows.Single(r => r.Row == pin.Row), pin);
        // Repeated load and out-of-order lookup give the same parsed values (whitespace is not significant).
        var again = OriginalLio.LoadRogue(OriginalAssets.Root!);
        foreach (var pin in Pins.AsEnumerable().Reverse())
            AssertHide(again.Single(r => r.Row == pin.Row), pin);
    }

    [RequiresOriginalAssetsFact]
    public void MineralRows15To17_ResolveToExpectedResourcesInFileOrder()
    {
        var items = OriginalItemCatalog.Load(OriginalAssets.Root!);
        var rows = OriginalMineralSpawns.Load(OriginalAssets.Root!, items);
        Assert.Equal(12, rows.Count);
        Assert.Equal(new[] { 15, 16, 17 }, rows.Take(3).Select(r => r.Row));
        Assert.Equal(new[] { (2003, "Tellerium"), (2003, "Tellerium"), (2005, "Krandazite") },
            rows.Take(3).Select(r => (r.Item.Id, r.Item.Name)));
    }

    [RequiresOriginalAssetsFact]
    public void ExactlyTwoType5RowsHaveF20Minus400()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!)
            .Where(r => r.Kind == OriginalLioKind.Hide && r.Record.Int(20).Value == -400)
            .ToArray();
        Assert.Equal(2, rows.Length);
        Assert.Equal(new[] { 13, 14 }, rows.Select(r => r.Row));
        Assert.Equal(new[] { 11, 12 }, rows.Select(r => r.Id));
        Assert.Equal(new[] { "RefineryA", "RefineryB" }, rows.Select(r => r.Name));
        Assert.Equal(2, OriginalRefinery.PlacementCount);
    }

    [RequiresOriginalAssetsFact]
    public void MeteorShowerRow18_ResolvesWithAnnouncement()
    {
        var row = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!).Single(r => r.Row == 18);
        Assert.Equal((46, "MeteorShowerA"), (row.Id, row.Name));
        Assert.Equal("Meteor Shower Detected!", row.Announcement);
        Assert.Equal(-402, row.F(20));
    }

    // ---- Synthetic reader guards (no assets) ----------------------------------------------------------

    private static string HideRow(int id, string name, int f20, string f23 = "", int fieldCount = 28)
    {
        var fields = new string[fieldCount];
        for (var i = 0; i < fields.Length; i++) fields[i] = "0";
        fields[0] = "5";
        fields[1] = "v23";
        fields[2] = id.ToString();
        fields[3] = $"\"{name}\"";
        if (fieldCount > 20) fields[20] = f20.ToString();
        if (fieldCount > 23) fields[23] = f23;
        return string.Join(",", fields);
    }

    private static OriginalItemCatalog SyntheticItems()
    {
        var fields = Enumerable.Repeat("0", 31).ToArray();
        fields[0] = "4"; fields[1] = "v57"; fields[2] = "2003"; fields[3] = "\"Tellerium\""; fields[4] = "\"Resources\"";
        return OriginalItemCatalog.FromRecords(RawRecordReader.Parse(string.Join(",", fields), "t.itm"));
    }

    [Fact]
    public void MeteorShowerFromRecords_OnlyActorMinus402Rows()
    {
        var text = string.Join("\r\n", HideRow(46, "MeteorShowerA", -402, "Meteor Shower Detected!"),
            HideRow(11, "RefineryA", -400), HideRow(16, "Spawn", 2003), HideRow(47, "MeteorShowerB", -402, "Meteor Shower Detected!"));
        var rows = OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(text, "t.lio"));
        Assert.Equal(new[] { 46, 47 }, rows.Select(r => r.Id));
        Assert.Equal("Meteor Shower Detected!", rows[0].Announcement);
        // f[23] is not an exposed integer field of the typed reader.
        Assert.Throws<InvalidOperationException>(() => rows[0].F(23));
        var repeated = OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(text, "t.lio"));
        Assert.Equal(rows.Select(r => (r.Row, r.Id, r.F(20))), repeated.Select(r => (r.Row, r.Id, r.F(20))));
    }

    [Fact]
    public void MineralFromRecords_ExcludesNonPositiveItemField()
    {
        var text = string.Join("\r\n", HideRow(16, "SpawnA", 2003), HideRow(11, "RefineryA", -400), HideRow(99, "Zero", 0));
        var rows = OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(text, "t.lio"), SyntheticItems());
        Assert.Single(rows);
        Assert.Equal((16, "SpawnA", 2003), (rows[0].Id, rows[0].Name, rows[0].Item.Id));
        Assert.Throws<InvalidOperationException>(() => rows[0].F(23));
    }

    [Fact]
    public void MineralFromRecords_UnknownResourceItemThrows()
    {
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(HideRow(16, "Spawn", 9999), "t.lio"), SyntheticItems()));
    }

    [Fact]
    public void Readers_RejectWrongFieldCount()
    {
        Assert.Throws<OriginalDataException>(() =>
            OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(HideRow(46, "MeteorShowerA", -402, fieldCount: 27), "t.lio")));
        Assert.Throws<OriginalDataException>(() =>
            OriginalMineralSpawns.FromRecords(RawRecordReader.Parse(HideRow(16, "Spawn", 2003, fieldCount: 27), "t.lio"), SyntheticItems()));
    }

    [Fact]
    public void DuplicateItemId_IsRejectedByItemCatalog()
    {
        var fields = Enumerable.Repeat("0", 31).ToArray();
        fields[0] = "4"; fields[1] = "v57"; fields[2] = "2003"; fields[3] = "\"Tellerium\""; fields[4] = "\"Resources\"";
        var row = string.Join(",", fields);
        Assert.Throws<OriginalItemException>(() =>
            OriginalItemCatalog.FromRecords(RawRecordReader.Parse(row + "\r\n" + row, "t.itm")));
    }
}
