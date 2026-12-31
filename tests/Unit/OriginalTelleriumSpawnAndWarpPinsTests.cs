using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F311–RT-F316: raw-only pins for the type 5 v23 Tellerium mineral rows 25–26 of the pinned
/// LIO/Rogue.lio. Every value is asserted through <see cref="OriginalMineralSpawns.Load"/> exactly as
/// stored; no field is interpreted, decoded or applied. The warp rows 27–30 are pinned in
/// <see cref="OriginalWarpFieldTests.GoldenRows_MatchTheLioText"/> and are not duplicated here.
/// </summary>
public sealed class OriginalTelleriumSpawnAndWarpPinsTests
{
    // f[4..22] and f[24..27] for row 25; f[23] is empty in every row and is not exposed.
    private static readonly (int Index, int Value)[] Row25Fields =
    [
        (4, 20736), (5, 20000), (6, 2000), (7, 2000), (8, 0), (9, -3), (10, 1), (11, 6000),
        (12, 3000), (13, 1), (14, 0), (15, 500), (16, 0), (17, 99999), (18, 1), (19, 100),
        (20, 2003), (21, 1), (22, 0), (24, 0), (25, 0), (26, 350), (27, 15),
    ];

    // f[4..22] and f[24..27] for row 26.
    private static readonly (int Index, int Value)[] Row26Fields =
    [
        (4, 22096), (5, 28112), (6, 2000), (7, 2000), (8, 0), (9, -3), (10, 1), (11, 3500),
        (12, 8500), (13, 1), (14, 40), (15, 500), (16, 0), (17, 99999), (18, 1), (19, 100),
        (20, 2003), (21, 1), (22, 0), (24, 0), (25, 0), (26, 350), (27, 15),
    ];

    private static IReadOnlyList<OriginalMineralSpawn> Rows() =>
        OriginalMineralSpawns.Load(OriginalAssets.Root!, OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static void AssertRawFields(OriginalMineralSpawn row, (int Index, int Value)[] expected)
    {
        Assert.Equal(expected.Select(e => e.Index), OriginalMineralSpawns.RawFieldIndexes);
        Assert.Equal(expected.Length, row.Raw.Count);
        foreach (var (index, value) in expected)
            Assert.True(row.F(index) == value, $"f[{index}]");
    }

    [RequiresOriginalAssetsFact]
    public void TelleriumSpawnB_Row25_MatchesRawLioFields()
    {
        var row = Rows().Single(r => r.Row == 25);
        Assert.Equal(54, row.Id);
        Assert.Equal("Global Tellerium SpawnB", row.Name);
        Assert.Equal(2003, row.Item.Id);
        Assert.Equal("Tellerium", row.Item.Name);
        AssertRawFields(row, Row25Fields);
    }

    [RequiresOriginalAssetsFact]
    public void TelleriumSpawnD_Row26_MatchesRawLioFields()
    {
        var row = Rows().Single(r => r.Row == 26);
        Assert.Equal(55, row.Id);
        Assert.Equal("Global Tellerium SpawnD", row.Name);
        Assert.Equal(2003, row.Item.Id);
        Assert.Equal("Tellerium", row.Item.Name);
        AssertRawFields(row, Row26Fields);
    }

    [RequiresOriginalAssetsFact]
    public void TelleriumSpawns_PreserveMixedRawValuesVerbatim()
    {
        // Mixed sentinel-like, zero and large raw values are kept exactly as stored, not clamped or decoded.
        var rows = Rows();
        foreach (var row in new[] { rows.Single(r => r.Row == 25), rows.Single(r => r.Row == 26) })
        {
            Assert.Equal(-3, row.F(9));
            Assert.Equal(0, row.F(8));
            Assert.Equal(99999, row.F(17));
            Assert.Equal(2003, row.F(20));
        }
        Assert.Equal(new[] { 2003, 2003 }, rows.Where(r => r.Row is 25 or 26).Select(r => r.Item.Id));
    }

    [RequiresOriginalAssetsFact]
    public void MineralRows25And26_HaveDistinctIdsAndOccurOnce()
    {
        var rows = Rows();
        var row25 = rows.Single(r => r.Row == 25);
        var row26 = rows.Single(r => r.Row == 26);
        Assert.Equal(1, rows.Count(r => r.Row == 25));
        Assert.Equal(1, rows.Count(r => r.Row == 26));
        Assert.NotEqual(row25.Id, row26.Id);
        Assert.NotEqual(row25.Name, row26.Name);
        // Same item, but distinct raw positions and player bounds: the rows are not duplicates of each other.
        Assert.NotEqual(row25.F(4), row26.F(4));
        Assert.NotEqual(row25.F(5), row26.F(5));
        Assert.NotEqual(row25.F(11), row26.F(11));
        Assert.NotEqual(row25.F(12), row26.F(12));
        Assert.NotEqual(row25.F(14), row26.F(14));
    }

    [RequiresOriginalAssetsFact]
    public void MineralSpawn_F_RejectsUnexposedField23_AndField3()
    {
        var row = Rows().Single(r => r.Row == 25);
        Assert.Throws<InvalidOperationException>(() => row.F(23));
        Assert.Throws<InvalidOperationException>(() => row.F(3));
        Assert.Throws<InvalidOperationException>(() => row.F(0));
        Assert.Throws<InvalidOperationException>(() => row.F(28));
    }

    [Fact]
    public void RawFieldIndexes_AreF4To22AndF24To27_ExcludingEmptyF23()
    {
        Assert.Equal(Enumerable.Range(4, 19).Concat(new[] { 24, 25, 26, 27 }), OriginalMineralSpawns.RawFieldIndexes);
        Assert.DoesNotContain(23, OriginalMineralSpawns.RawFieldIndexes);
    }

    [RequiresOriginalAssetsFact]
    public void MineralSpawns_LoadTwice_ReturnsSameRawValues()
    {
        var first = Rows();
        var second = Rows();
        Assert.Equal(first.Count, second.Count);
        foreach (var row in first.Where(r => r.Row is 25 or 26))
        {
            var again = second.Single(r => r.Row == row.Row);
            Assert.Equal((row.Id, row.Name, row.Item.Id, row.Item.Name), (again.Id, again.Name, again.Item.Id, again.Item.Name));
            Assert.Equal(OriginalMineralSpawns.RawFieldIndexes, row.Raw.Select(r => r.FieldIndex));
            foreach (var index in OriginalMineralSpawns.RawFieldIndexes)
                Assert.True(row.F(index) == again.F(index), $"f[{index}] on row {row.Row}");
        }
    }
}
