using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F386 (static eligibility pin only): the pinned VEH/Rogue.veh type-5 rows 425/426/427 reference
/// DropItemId 66 (f[68], quantity 1 at f[69]), but the pinned ITM/Rogue_mp.itm catalog has no item 66.
/// This joins the pre-existing 200-item pin (OriginalItemCatalogTests) and the per-row f[68]/f[69] pin
/// (OriginalComputerFieldsTests.BasicFieldsOfAll17RowsArePinned) into one absence-plus-uniqueness
/// assertion. No item 66 is invented and nothing is aliased to 2008. Whether the native/emulator
/// lifecycle dynamically evaluates the dangling reference remains unresolved (see
/// shared/RogueTrader.OriginalData/plan.d/rt-f386.md); asset tests are Skipped without the assets.
/// </summary>
public sealed class OriginalDropItem66Tests
{
    private static readonly Lazy<OriginalVehicleCatalog> Vehicles = new(() => OriginalVehicleCatalog.Load(OriginalAssets.Root!));

    [RequiresOriginalAssetsFact]
    public void DropItem66IsAbsentFromThe200ItemCatalog()
    {
        var catalog = OriginalItemCatalog.Load(OriginalAssets.Root!);
        Assert.Equal(200, catalog.Items.Count);
        Assert.DoesNotContain(catalog.Items, i => i.Id == 66);
        // ById throws rather than returning null (OriginalItemCatalog.ById).
        Assert.Throws<KeyNotFoundException>(() => catalog.ById(66));
        Assert.Throws<KeyNotFoundException>(() => catalog.ById(66));
        // Neighbouring / other-drop ids do resolve, so the absence is specific to 66.
        Assert.Equal(2008, catalog.ById(2008).Id);
        Assert.Equal("Wreckage", catalog.ById(2008).Name);
    }

    [RequiresOriginalAssetsFact]
    public void DropItem66IsReferencedOnlyByTheThreeManufactories()
    {
        var rows = OriginalComputerRecord.All(Vehicles.Value);
        Assert.Equal(17, rows.Count);

        var expected = new (int Id, string Name)[]
        {
            (425, "Manufactory - Missile"),
            (426, "Manufactory - Munitions"),
            (427, "Manufactory - Defense"),
        };
        var drop66 = rows.Where(r => r.DropItemId.Value == 66).ToList();
        Assert.Equal(expected, drop66.Select(r => (r.Id, r.Name)));
        Assert.All(drop66, r =>
        {
            Assert.Equal("v53", r.Record.VersionToken);
            Assert.Equal(477, r.Record.FieldCount);
            Assert.Equal(66, r.Int(VehComputerFields.DropItemId).Value);
            Assert.Equal(1, r.Int(VehComputerFields.DropItemQuantity).Value);
            Assert.Equal(1, r.DropItemQuantity.Value);
        });

        // Uniqueness over all 17 rows: the only positive DropItemIds are 66 (x3) and 2008 (x7,
        // quantity 1 each); the remaining 7 rows drop 0 and none drops a negative id.
        Assert.Equal(3, rows.Count(r => r.DropItemId.Value == 66));
        Assert.Equal(7, rows.Count(r => r.DropItemId.Value == 2008));
        Assert.Equal(7, rows.Count(r => r.DropItemId.Value == 0));
        Assert.All(rows, r => Assert.True(r.DropItemId.Value >= 0));
        Assert.All(rows.Where(r => r.DropItemId.Value > 0), r => Assert.Equal(1, r.DropItemQuantity.Value));
        Assert.Equal(new[] { 66, 2008 }, rows.Where(r => r.DropItemId.Value > 0)
            .Select(r => r.DropItemId.Value).Distinct().OrderBy(x => x));
    }

    private static string ItemRow(int id) => ItemRow(4, id);

    private static string ItemRow(int type, int id)
    {
        var fields = Enumerable.Repeat("0", ItmFields.MinFieldCount).ToArray();
        fields[ItmFields.RecordType] = type.ToString();
        fields[1] = OriginalItemCatalog.SupportedVersion;
        fields[ItmFields.Id] = id.ToString();
        fields[ItmFields.Name] = "\"n\"";
        fields[ItmFields.Category] = "\"Resources\"";
        return string.Join(",", fields);
    }

    private static string VehicleLine(int id, string name, int dropItemId, int dropItemQuantity)
    {
        var fields = new List<string> { "5", VehComputerFields.Version, id.ToString(), $"\"{name}\"" };
        while (fields.Count < VehComputerFields.FieldCount)
            fields.Add(VehComputerFields.IsStringSlot(fields.Count) ? "\"\"" : "0");
        fields[VehComputerFields.DropItemId] = dropItemId.ToString();
        fields[VehComputerFields.DropItemQuantity] = dropItemQuantity.ToString();
        return string.Join(",", fields);
    }

    [Fact]
    public void DropItem66SyntheticCatalogWithout66ThrowsButNeighboursResolveRepeatedly()
    {
        // Mixed valid/invalid: 65 and 67 exist, 66 does not; absence must not be a parser rejection.
        var catalog = OriginalItemCatalog.FromRecords(
            RawRecordReader.Parse(ItemRow(65) + "\r\n" + ItemRow(67), "t.itm"));
        Assert.Equal(2, catalog.Items.Count);
        Assert.Equal(65, catalog.ById(65).Id);
        Assert.Equal(67, catalog.ById(67).Id);
        Assert.Throws<KeyNotFoundException>(() => catalog.ById(66));
        Assert.Throws<KeyNotFoundException>(() => catalog.ById(66));
        Assert.DoesNotContain(catalog.Items, i => i.Id == 66);
    }

    [Fact]
    public void DropItem66SyntheticCatalogContaining66ResolvesIt()
    {
        // Proves the asset absence is data, not a rule that id 66 is unparseable.
        var catalog = OriginalItemCatalog.FromRecords(
            RawRecordReader.Parse(ItemRow(66) + "\r\n" + ItemRow(2008), "t.itm"));
        Assert.Equal(66, catalog.ById(66).Id);
        Assert.Equal(2008, catalog.ById(2008).Id);
    }

    [Fact]
    public void DropItem66DuplicateItemIdIsRejected()
    {
        Assert.Throws<OriginalItemException>(() =>
            OriginalItemCatalog.FromRecords(RawRecordReader.Parse(ItemRow(66) + "\r\n" + ItemRow(4, 66), "t.itm")));
        Assert.Throws<OriginalItemException>(() =>
            OriginalItemCatalog.FromRecords(RawRecordReader.Parse(ItemRow(65) + "\r\n" + ItemRow(65), "t.itm")));
    }

    [Fact]
    public void DropItem66SyntheticVehicleRowsKeepMixedDropIdsAndDuplicateIdsAreRejected()
    {
        var vehicles = OriginalVehicleCatalog.FromRecords(RawRecordReader.Parse(string.Join("\r\n",
            VehicleLine(425, "Manufactory - Missile", 66, 1),
            VehicleLine(401, "Null Death Orb", 2008, 1),
            VehicleLine(400, "Refinery", 0, 0)), "VEH/t.veh"));
        var rows = OriginalComputerRecord.All(vehicles);
        Assert.Equal(new[] { (425, 66, 1), (401, 2008, 1), (400, 0, 0) },
            rows.Select(r => (r.Id, r.DropItemId.Value, r.DropItemQuantity.Value)));
        Assert.Throws<OriginalVehicleException>(() =>
            OriginalVehicleCatalog.FromRecords(RawRecordReader.Parse(string.Join("\r\n",
                VehicleLine(425, "Manufactory - Missile", 66, 1),
                VehicleLine(425, "Manufactory - Missile", 66, 1)), "VEH/t.veh")));
    }
}
