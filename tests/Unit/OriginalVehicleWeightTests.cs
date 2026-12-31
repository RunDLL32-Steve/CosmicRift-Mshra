using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F281–RT-F285 (data pin only): VEH/Rogue.veh rows 13–17 are type-5, v53, 477-field computer records whose
/// f[7] (Weight) is raw 0. Identity, field count and f[6] are already pinned by
/// <see cref="OriginalVehicleCatalogTests"/> and <see cref="OriginalComputerFieldsTests"/>; this class pins the
/// missing f[7] assertion through <see cref="OriginalVehicleCatalog.ById"/> + <see cref="OriginalComputerRecord"/>.
/// No unit, scaling, sentinel or operational meaning is applied to f[7]=0. Asset tests are Skipped, never passed,
/// without the original assets; the synthetic tests always run.
/// </summary>
public sealed class OriginalVehicleWeightTests
{
    private static readonly Lazy<OriginalVehicleCatalog> Catalog = new(() => OriginalVehicleCatalog.Load(OriginalAssets.Root!));

    private static string Line(int type, string version, int id, string name, string hitpoints, string weight, int fieldCount)
    {
        var fields = new List<string> { type.ToString(), version, id.ToString(), $"\"{name}\"", "\"\"", "\"\"", hitpoints, weight };
        while (fields.Count < fieldCount)
            fields.Add(VehComputerFields.IsStringSlot(fields.Count) ? "\"\"" : "0");
        return string.Join(",", fields);
    }

    private static OriginalVehicleRecord Synthetic(int id = 413, string name = "Synthetic", string hitpoints = "500", string weight = "0", int type = 5, int fieldCount = VehComputerFields.FieldCount) =>
        Assert.Single(OriginalVehicleCatalog.FromRecords(RawRecordReader.Parse(Line(type, "v53", id, name, hitpoints, weight, fieldCount), "VEH/t.veh")).All);

    [RequiresOriginalAssetsFact]
    public void Rows13To17PinHitpointsAndWeightZeroViaById()
    {
        // (row, type, id, name, version, field count, Hitpoints f[6], Weight f[7])
        var expected = new (int, int, int, string, string, int, int, int)[]
        {
            (13, 5, 413, "Rogue Trader Outpost", "v53", 477, 500, 0),
            (14, 5, 414, "Mold Spore", "v53", 477, 75, 0),
            (15, 5, 425, "Manufactory - Missile", "v53", 477, 250, 0),
            (16, 5, 426, "Manufactory - Munitions", "v53", 477, 250, 0),
            (17, 5, 427, "Manufactory - Defense", "v53", 477, 250, 0),
        };
        Assert.Equal(6, VehComputerFields.Hitpoints);
        Assert.Equal(7, VehComputerFields.Weight);
        foreach (var e in expected)
        {
            var vehicle = Catalog.Value.ById(e.Item3);
            var record = new OriginalComputerRecord(vehicle);
            Assert.Equal(e, (record.RowNumber, vehicle.RecordType, record.Id, record.Name, vehicle.VersionToken,
                record.Record.FieldCount, record.Hitpoints.Value, record.Weight.Value));
            Assert.Equal(6, record.Hitpoints.FieldIndex);
            Assert.Equal(7, record.Weight.FieldIndex);
            // All 477 raw fields are retained; f[7] is the raw text "0" and is not scaled or reinterpreted.
            Assert.Equal(477, record.Record.Fields.Count);
            Assert.Equal("0", record.Field(VehComputerFields.Weight).Value);
        }
        // The raw f[6] text for row 13 carries its leading padding; it parses as 500.
        Assert.Equal("  500", new OriginalComputerRecord(Catalog.Value.ById(413)).Field(VehComputerFields.Hitpoints).RawText);
    }

    [Fact]
    public void SyntheticWeightsAreReadRawWithoutScaling()
    {
        // Mixed valid values, including a negative sentinel candidate and padded text: read unchanged, never scaled.
        var cases = new (string Hitpoints, string Weight, int HitpointsValue, int WeightValue)[]
        {
            ("500", "0", 500, 0),
            ("  75", "250", 75, 250),
            ("250", "-1", 250, -1),
            ("  42", "  42", 42, 42),
        };
        foreach (var c in cases)
        {
            var record = new OriginalComputerRecord(Synthetic(hitpoints: c.Hitpoints, weight: c.Weight));
            Assert.Equal(c.HitpointsValue, record.Hitpoints.Value);
            Assert.Equal(c.WeightValue, record.Weight.Value);
            Assert.Equal(c.WeightValue < 0, record.Weight.IsNegativeSentinel);
        }
    }

    [Fact]
    public void DuplicateIdIsRejectedByCatalog()
    {
        var text = Line(5, "v53", 413, "First", "500", "0", 477) + "\n" + Line(5, "v53", 413, "Second", "75", "0", 477);
        Assert.Throws<OriginalVehicleException>(() => OriginalVehicleCatalog.FromRecords(RawRecordReader.Parse(text, "VEH/t.veh")));
    }

    [Fact]
    public void InvalidRecordsAreRejected()
    {
        Assert.Throws<OriginalDataException>(() => new OriginalComputerRecord(Synthetic(type: 2)));
        Assert.Throws<OriginalDataException>(() => new OriginalComputerRecord(Synthetic(fieldCount: 476)));
        Assert.Throws<OriginalDataException>(() => new OriginalComputerRecord(Synthetic(fieldCount: 478)));
        Assert.Throws<OriginalDataFormatException>(() => { _ = new OriginalComputerRecord(Synthetic(weight: "not-a-number")).Weight.Value; });
        Assert.Throws<ArgumentNullException>(() => new OriginalComputerRecord(null!));
        var catalog = OriginalVehicleCatalog.FromRecords(RawRecordReader.Parse(Line(5, "v53", 413, "Only", "500", "0", 477), "VEH/t.veh"));
        Assert.Throws<KeyNotFoundException>(() => catalog.ById(9999));
    }

    [Fact]
    public void RepeatedLookupAndConstructionGiveTheSamePin()
    {
        var catalog = OriginalVehicleCatalog.FromRecords(RawRecordReader.Parse(Line(5, "v53", 425, "Manufactory - Missile", "250", "0", 477), "VEH/t.veh"));
        for (var i = 0; i < 3; i++)
        {
            var first = new OriginalComputerRecord(catalog.ById(425));
            var second = new OriginalComputerRecord(catalog.ById(425));
            Assert.Equal((425, "Manufactory - Missile", 250, 0), (first.Id, first.Name, first.Hitpoints.Value, first.Weight.Value));
            Assert.Equal((first.Hitpoints.Value, first.Weight.Value), (second.Hitpoints.Value, second.Weight.Value));
        }
        Assert.Single(catalog.All);
    }
}
