using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F269–RT-F274 (data/reference pin only, card 192): VEH/Rogue.veh type-5 rows 1–6, pinned through
/// <see cref="OriginalVehicleCatalog.Load(string)"/> / <see cref="OriginalVehicleCatalog.ById(int)"/>.
/// Raw f[6] and f[7] values are asserted exactly as read, via <c>Record.Int(6)</c> / <c>Record.Int(7)</c>
/// (field index included); nothing is scaled, defaulted or interpreted as hit points or weight.
/// Operational behaviour (refining, trading, spawning, AI, firing, drops, repair) is not asserted.
/// Asset tests are Skipped without the pinned assets. Synthetic rejection tests always run.
/// </summary>
public sealed class OriginalVehComputerRows1To6Tests
{
    private static readonly Lazy<OriginalVehicleCatalog> Vehicles =
        new(() => OriginalVehicleCatalog.Load(OriginalAssets.Root!));

    // (row, id, name, f[6], f[7]) read directly from hash-pinned VEH/Rogue.veh rows 1–6.
    private static readonly (int Row, int Id, string Name, int F6, int F7)[] Pinned =
    [
        (1, 400, "Refinery", 500, 0),
        (2, 401, "Null Death Orb", 500, 0),
        (3, 402, "MeteorShower", 50, 100000),
        (4, 403, "PirateStation", 300, 0),
        (5, 404, "Trading Outpost", 500, 0),
        (6, 405, "Null Kill Station", 500, 0),
    ];

    private static void AssertRow(OriginalVehicleCatalog catalog, (int Row, int Id, string Name, int F6, int F7) pinned)
    {
        var record = catalog.ById(pinned.Id);
        Assert.Equal(pinned.Row, record.RowNumber);
        Assert.Equal(pinned.Row, record.Record.RowNumber);
        Assert.Equal(pinned.Id, record.Id);
        Assert.Equal(pinned.Name, record.Name);
        Assert.Equal(5, record.RecordType);
        Assert.Equal("v53", record.VersionToken);
        Assert.Equal(477, record.FieldCount);
        Assert.Equal(477, record.Record.FieldCount);
        Assert.True(record.IsComputer);
        Assert.False(record.IsCar);
        Assert.False(record.IsSpectator);
        Assert.Equal((6, pinned.F6, false), (record.Record.Int(6).FieldIndex, record.Record.Int(6).Value, record.Record.Int(6).IsNegativeSentinel));
        Assert.Equal((7, pinned.F7, false), (record.Record.Int(7).FieldIndex, record.Record.Int(7).Value, record.Record.Int(7).IsNegativeSentinel));
        Assert.Equal((6, pinned.F6), (record.Int(6).FieldIndex, record.Int(6).Value));
        Assert.Equal((7, pinned.F7), (record.Int(7).FieldIndex, record.Int(7).Value));
        Assert.Equal(6, record.Field(6).Index);
        Assert.Equal(pinned.F6.ToString(CultureInfo.InvariantCulture), record.Field(6).Value);
        Assert.Equal(7, record.Field(7).Index);
        Assert.Equal(pinned.F7.ToString(CultureInfo.InvariantCulture), record.Field(7).Value);
    }

    [RequiresOriginalAssetsFact]
    public void AllSixRowsPinRowIdNameAndRawF6F7()
    {
        Assert.Equal(6, Pinned.Length);
        Assert.Equal(Pinned.Select(p => p.Id), Pinned.Select(p => Vehicles.Value.ById(p.Id).Id));
        foreach (var pinned in Pinned)
            AssertRow(Vehicles.Value, pinned);
        // Physical file order: rows 1–6 are exactly these six ids/names.
        Assert.Equal(Pinned.Select(p => (p.Row, p.Id, p.Name)),
            Vehicles.Value.All.Take(6).Select(r => (r.RowNumber, r.Id, r.Name)));
    }

    [RequiresOriginalAssetsFact]
    public void EachRowIsType5V53With477Fields()
    {
        foreach (var pinned in Pinned)
        {
            var record = Vehicles.Value.ById(pinned.Id);
            Assert.Equal(5, record.RecordType);
            Assert.Equal(5, record.Record.Int(0).Value);
            Assert.Equal(0, record.Record.Int(0).FieldIndex);
            Assert.Equal("5", record.Field(0).Value);
            Assert.Equal("v53", record.VersionToken);
            Assert.Equal("v53", record.Field(1).Value);
            Assert.Equal(1, record.Field(1).Index);
            Assert.Equal(pinned.Id, record.Id);
            Assert.Equal(pinned.Id.ToString(CultureInfo.InvariantCulture), record.Field(2).Value);
            Assert.Equal(2, record.Field(2).Index);
            Assert.Equal(pinned.Name, record.Name);
            Assert.Equal(pinned.Name, record.Field(3).Value);
            Assert.Equal(3, record.Field(3).Index);
            Assert.Equal(477, record.FieldCount);
            Assert.Equal(477, record.Record.Fields.Count);
        }
    }

    [RequiresOriginalAssetsFact]
    public void RawF6F7AreReadViaRecordIntUnscaledWithFieldIndexes()
    {
        foreach (var pinned in Pinned)
        {
            var record = Vehicles.Value.ById(pinned.Id);
            // Record.Int and the delegating OriginalVehicleRecord.Int agree; raw text is the plain decimal.
            Assert.Equal(record.Record.Int(6), record.Int(6));
            Assert.Equal(record.Record.Int(7), record.Int(7));
            Assert.Equal(new OriginalInt(6, pinned.F6, false), record.Record.Int(6));
            Assert.Equal(new OriginalInt(7, pinned.F7, false), record.Record.Int(7));
            Assert.False(record.Record.Int(6).IsNegativeSentinel);
            Assert.False(record.Record.Int(7).IsNegativeSentinel);
        }
        // Distinguishing values are not defaulted: only MeteorShower has f[7] != 0, and only it/PirateStation differ on f[6].
        Assert.Equal(100000, Vehicles.Value.ById(402).Record.Int(7).Value);
        Assert.All(Pinned.Where(p => p.Id != 402), p => Assert.Equal(0, Vehicles.Value.ById(p.Id).Record.Int(7).Value));
        Assert.Equal(300, Vehicles.Value.ById(403).Record.Int(6).Value);
    }

    [RequiresOriginalAssetsFact]
    public void MixedPinnedRowsStayDistinctFromNeighbourRow7()
    {
        // Valid rows 1–6 mixed with the next type-5 row: row 7 (id 407 Repair Dock) must not be confused with them.
        var neighbour = Vehicles.Value.ById(407);
        Assert.Equal((7, 407, "Repair Dock"), (neighbour.RowNumber, neighbour.Id, neighbour.Name));
        Assert.Equal(5, neighbour.RecordType);
        Assert.Equal(477, neighbour.FieldCount);
        Assert.Equal(new OriginalInt(6, 500, false), neighbour.Record.Int(6));
        Assert.Equal(new OriginalInt(7, 0, false), neighbour.Record.Int(7));
        Assert.Equal(6, Pinned.Select(p => p.Id).Distinct().Count());
        Assert.DoesNotContain(407, Pinned.Select(p => p.Id));
        foreach (var pinned in Pinned)
            Assert.NotEqual(pinned.Id, neighbour.Id);
        // ByName resolves the same raw row as ById.
        var byName = Vehicles.Value.ByName("MeteorShower");
        Assert.Equal((3, 402), (byName.RowNumber, byName.Id));
        Assert.Equal(new OriginalInt(7, 100000, false), byName.Record.Int(7));
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedAndOutOfOrderLookupsReturnSameRawValues()
    {
        // Reverse order, twice, against the shared load and a fresh parse.
        foreach (var catalog in new[] { Vehicles.Value, OriginalVehicleCatalog.Load(OriginalAssets.Root!) })
        {
            foreach (var pinned in Pinned.Reverse())
                AssertRow(catalog, pinned);
            foreach (var pinned in Pinned)
                AssertRow(catalog, pinned);
        }
    }

    private static string SyntheticLine(int type, string version, int id, string name, int fieldCount = 477, string? f6 = null, string? f7 = null)
    {
        var fields = new List<string> { type.ToString(CultureInfo.InvariantCulture), version, id.ToString(CultureInfo.InvariantCulture), $"\"{name}\"" };
        while (fields.Count < fieldCount)
        {
            var index = fields.Count;
            fields.Add(index == 6 && f6 is not null ? f6 : index == 7 && f7 is not null ? f7 : "0");
        }
        return string.Join(",", fields);
    }

    private static OriginalVehicleCatalog Synthetic(string text) =>
        OriginalVehicleCatalog.FromRecords(RawRecordReader.Parse(text, "VEH/t.veh"));

    [Fact]
    public void DuplicateIdIsRejectedAndPriorCatalogIsUnchanged()
    {
        var prior = Synthetic(SyntheticLine(5, "v53", 400, "Refinery", f6: "500", f7: "0"));
        Assert.Equal(new OriginalInt(6, 500, false), prior.ById(400).Record.Int(6));

        var duplicate = SyntheticLine(5, "v53", 400, "Refinery") + "\n" + SyntheticLine(5, "v53", 400, "Refinery-Again");
        Assert.Throws<OriginalVehicleException>(() => Synthetic(duplicate));

        // The prior valid catalog is completely unchanged after the rejection.
        Assert.Single(prior.All);
        Assert.Equal(new OriginalInt(6, 500, false), prior.ById(400).Record.Int(6));
        Assert.Equal(new OriginalInt(7, 0, false), prior.ById(400).Record.Int(7));
        Assert.Equal("Refinery", prior.ById(400).Name);
    }

    [Fact]
    public void InvalidLookupsVersionsAndFieldsAreRejected()
    {
        var prior = Synthetic(SyntheticLine(5, "v53", 400, "Refinery", f6: "500", f7: "0"));
        Assert.Throws<KeyNotFoundException>(() => prior.ById(999999));
        Assert.Throws<KeyNotFoundException>(() => prior.ByName("No Such Row"));
        Assert.Throws<OriginalVehicleException>(() => Synthetic(SyntheticLine(5, "v54", 401, "Wrong Version")));
        Assert.Throws<OriginalVehicleException>(() => Synthetic("5,v53,402"));
        Assert.Throws<OriginalDataFormatException>(() => Synthetic(SyntheticLine(5, "v53", 403, "Text F6", f6: "\"abc\"")).ById(403).Record.Int(6));
        Assert.Throws<OriginalDataFormatException>(() => prior.ById(400).Record.Int(477));
        Assert.Throws<OriginalDataFormatException>(() => prior.ById(400).Record.Int(-1));
        Assert.Throws<OriginalDataFormatException>(() => prior.ById(400).Field(477));

        // Prior valid result unchanged after every rejection above.
        Assert.Equal(new OriginalInt(6, 500, false), prior.ById(400).Record.Int(6));
        Assert.Equal(new OriginalInt(7, 0, false), prior.ById(400).Record.Int(7));
        Assert.Equal(477, prior.ById(400).FieldCount);
    }
}
