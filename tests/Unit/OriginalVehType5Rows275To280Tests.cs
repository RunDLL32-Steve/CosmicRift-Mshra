using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F275–RT-F280 (data pin only): VEH/Rogue.veh rows 7–12 (ids 407–412). Raw-data pin in the style of
/// <see cref="OriginalComputerFieldsTests.BasicFieldsOfAll17RowsArePinned"/> and
/// <see cref="OriginalVehicleCatalogTests.AllThirtyRowsArePinnedByRowTypeIdNameAndFieldCount"/>: the added value is the
/// explicit per-row f[7]=0 pin plus one named test covering all six RT IDs together. No meaning is assigned to any
/// field beyond recording raw values; f[7]=0 is a raw value only. Asset tests are Skipped, never passed, without the
/// pinned assets. RT-F275–RT-F280 stay unchecked: operational interpretation is pending.
/// </summary>
public sealed class OriginalVehType5Rows275To280Tests
{
    // (row, type, id, name, f[6] Hitpoints, f[7] Weight) — raw values from the pinned VEH/Rogue.veh.
    private static readonly (int Row, int Type, int Id, string Name, int Hitpoints, int Weight)[] Expected =
    [
        (7, 5, 407, "Repair Dock", 500, 0),
        (8, 5, 408, "Micro Repair Dock", 250, 0),
        (9, 5, 409, "Solar Mold", 500, 0),
        (10, 5, 410, "GunSat", 50, 0),
        (11, 5, 411, "BeamSat", 75, 0),
        (12, 5, 412, "Micro Refinery", 250, 0),
    ];

    private static OriginalVehicleCatalog Load() => OriginalVehicleCatalog.Load(OriginalAssets.Root!);

    [RequiresOriginalAssetsFact]
    public void AllSixRowsArePinnedByRowTypeVersionIdNameAndFieldCount()
    {
        var rows = Load().All.Where(v => v.RowNumber is >= 7 and <= 12).ToList();
        Assert.Equal(Expected.Length, rows.Count);
        for (var i = 0; i < Expected.Length; i++)
        {
            var e = Expected[i];
            var v = rows[i];
            Assert.Equal((e.Row, e.Type, e.Id, e.Name, 477), (v.RowNumber, v.RecordType, v.Id, v.Name, v.FieldCount));
            Assert.Equal("v53", v.VersionToken);
            // The same identity through the underlying raw record: f[0] type, f[1] version, f[2] id, f[3] name.
            Assert.Equal(e.Type.ToString(), v.Record.Value(0));
            Assert.Equal("v53", v.Record.Value(1));
            Assert.Equal(e.Id.ToString(), v.Record.Value(2));
            Assert.Equal(e.Name, v.Record.Value(3));
            Assert.Equal((e.Type, e.Id, e.Name), (v.Int(0).Value, v.Int(2).Value, v.Field(3).Value));
        }
    }

    [RequiresOriginalAssetsFact]
    public void HitpointsAndWeightArePinnedThroughBothPublicApis()
    {
        var catalog = Load();
        var computers = OriginalComputerRecord.All(catalog).Where(c => c.RowNumber is >= 7 and <= 12).ToList();
        Assert.Equal(Expected.Length, computers.Count);
        for (var i = 0; i < Expected.Length; i++)
        {
            var e = Expected[i];
            var c = computers[i];
            Assert.Equal((e.Row, e.Id, e.Name), (c.RowNumber, c.Id, c.Name));
            Assert.Equal(477, c.Record.FieldCount);
            Assert.Equal("v53", c.Record.VersionToken);
            // Named raw accessors: Hitpoints is f[6], Weight is f[7].
            Assert.Equal((6, e.Hitpoints), (c.Hitpoints.FieldIndex, c.Hitpoints.Value));
            Assert.Equal((7, e.Weight), (c.Weight.FieldIndex, c.Weight.Value));
            // The same raw values through the vehicle record and its underlying raw record.
            var v = catalog.ById(e.Id);
            Assert.Equal(e.Row, v.RowNumber);
            Assert.Equal((e.Hitpoints, e.Weight), (v.Int(6).Value, v.Int(7).Value));
            Assert.Equal(e.Hitpoints.ToString(), v.Record.Value(6));
            Assert.Equal(e.Weight.ToString(), v.Record.Value(7));
        }
    }

    [RequiresOriginalAssetsFact]
    public void SelectionFromTheMixedThirtyRowCatalogYieldsExactlyTheseSixInRowOrder()
    {
        var catalog = Load();
        Assert.Equal(30, catalog.All.Count);
        // Rows 7-12 sit between type-5 rows 1-6 and type-5 rows 13-17, before the type-2 hull rows and type-4 row.
        Assert.Contains(2, catalog.All.Select(v => v.RecordType));
        Assert.Contains(4, catalog.All.Select(v => v.RecordType));
        var selected = catalog.All.Where(v => v.RowNumber is >= 7 and <= 12).ToList();
        Assert.Equal(Enumerable.Range(7, 6), selected.Select(v => v.RowNumber));
        Assert.Equal(Expected.Select(e => e.Id), selected.Select(v => v.Id));
        Assert.All(selected, v => Assert.Equal(5, v.RecordType));
    }

    [RequiresOriginalAssetsFact]
    public void LoadedRowsAreDistinctAndNeighbourRowsAreNotConfused()
    {
        var catalog = Load();
        var selected = catalog.All.Where(v => v.RowNumber is >= 7 and <= 12).ToList();
        Assert.Equal(6, selected.Select(v => v.RowNumber).Distinct().Count());
        Assert.Equal(6, selected.Select(v => v.Id).Distinct().Count());
        Assert.Equal(6, selected.Select(v => v.Name).Distinct().Count());
        Assert.All(Expected, e => Assert.Single(catalog.All, v => v.Id == e.Id));
        Assert.All(Expected, e => Assert.Single(catalog.All, v => v.Name == e.Name));
        // Boundary neighbours: row 6 is id 405, row 13 is id 413 — neither belongs to this pin.
        Assert.Equal((6, 405, "Null Kill Station"), (catalog.All[5].RowNumber, catalog.All[5].Id, catalog.All[5].Name));
        Assert.Equal((13, 413, "Rogue Trader Outpost"), (catalog.All[12].RowNumber, catalog.All[12].Id, catalog.All[12].Name));
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedLoadsAndOutOfOrderLookupsReturnTheSamePins()
    {
        var first = Load();
        var second = Load();
        // Look up in reverse row order against both loads; every lookup must return the pinned row.
        for (var i = Expected.Length - 1; i >= 0; i--)
        {
            var e = Expected[i];
            foreach (var catalog in new[] { first, second })
            {
                var byId = catalog.ById(e.Id);
                Assert.Equal((e.Row, e.Type, e.Id, e.Name, 477, e.Hitpoints, e.Weight),
                    (byId.RowNumber, byId.RecordType, byId.Id, byId.Name, byId.FieldCount, byId.Int(6).Value, byId.Int(7).Value));
                Assert.Equal(byId, catalog.ByName(e.Name));
            }
        }
    }
}
