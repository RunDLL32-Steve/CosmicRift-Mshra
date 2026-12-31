using RogueTrader.OriginalData;
using RogueTrader.Simulation;

namespace RogueTrader.UnitTests;

/// <summary>
/// Raw pins for RT-F347-RT-F352: LIO/Rogue.lio rows 61-66 (four type-7 Sound rows and two type-5 Hide rows),
/// read unscaled through the existing <see cref="OriginalLio.LoadRogue"/>, <see cref="OriginalDefenseSatellites.Load"/>
/// and <see cref="DefenseSatelliteCatalog.FromJson"/>. No playback, docking, spawn-timing or combat behaviour is
/// decoded or changed; all six boxes stay open ("V, operational interpretation pending"). Asset tests are
/// Skipped without the pinned assets.
/// </summary>
public sealed class OriginalLioSoundDefSatPinsTests
{
    private static readonly Lazy<IReadOnlyList<OriginalLioObject>> Lio =
        new(() => OriginalLio.LoadRogue(OriginalAssets.Root!));

    private static readonly Lazy<OriginalDefenseSatellites> Satellites =
        new(() => OriginalDefenseSatellites.Load(OriginalAssets.Root!));

    private static string Data(params string[] parts) => File.ReadAllText(Path.Combine([AppContext.BaseDirectory, "data", .. parts]));

    private static DefenseSatelliteCatalog LoadSatellites() => DefenseSatelliteCatalog.FromJson(Data("defenses", "defense_satellites.json"));

    private static OriginalLioObject Row(int row) => Lio.Value.Single(o => o.Row == row);

    private static void AssertInt(OriginalLioObject row, int index, int expected)
    {
        var field = row.Record.Int(index);
        Assert.Equal(index, field.FieldIndex);
        Assert.Equal(expected, field.Value);
    }

    private static void AssertInts(OriginalLioObject row, params (int Index, int Expected)[] fields)
    {
        foreach (var (index, expected) in fields) AssertInt(row, index, expected);
    }

    private static void AssertHeader(OriginalLioObject row, int rowNumber, int id, string name, int x, int y, int width, int height)
    {
        Assert.Equal(rowNumber, row.Row);
        Assert.Equal("v23", row.Version);
        Assert.Equal(id, row.Id);
        Assert.Equal(name, row.Name);
        Assert.Equal((x, y, width, height), (row.X, row.Y, row.Width, row.Height));
        Assert.Equal(0, row.RelativeId);
        Assert.Equal(-3, row.HuntFrequency);
        AssertInt(row, 8, 0);
        AssertInt(row, 9, -3);
    }

    private static void AssertSoundCommon(OriginalLioObject row)
    {
        Assert.Equal(OriginalLioKind.Sound, row.Kind);
        Assert.Equal(30, row.Record.FieldCount);
        AssertInts(row,
            (10, -1), (11, 1000), (12, 1), (13, 0), (14, 0), (15, 0), (16, 500), (17, -1),
            (20, 0), (21, 0), (22, 0), (23, 0), (24, 0), (25, 0), (28, 0), (29, 0));
        Assert.Equal("SFAmbient", row.Record.Value(26));
    }

    private static void AssertHideCommon(OriginalLioObject row)
    {
        Assert.Equal(OriginalLioKind.Hide, row.Kind);
        Assert.Equal(28, row.Record.FieldCount);
        AssertInts(row,
            (10, 1), (11, 6000), (12, 6000), (13, 1), (14, 0), (15, 500), (16, 0), (17, 99999),
            (18, 1), (19, -1), (20, -410), (21, 0), (22, 0), (24, 0), (25, 0), (26, 0), (27, 0));
        Assert.Equal("", row.Record.Value(23));
    }

    [RequiresOriginalAssetsFact]
    public void SoundRow61_MarianasDockB_IsThePinnedRawSoundRow()
    {
        var row = Row(61);
        AssertHeader(row, 61, 86, "MarianasDockB", 14238, 8494, 20, 180);
        AssertSoundCommon(row);
        Assert.Equal(("None", "None", "docking_proceedure"),
            (row.Record.Value(18), row.Record.Value(19), row.Record.Value(27)));
    }

    [RequiresOriginalAssetsFact]
    public void SoundRow62_MarianasDockC_IsThePinnedRawSoundRow()
    {
        var row = Row(62);
        AssertHeader(row, 62, 87, "MarianasDockC", 13422, 9854, 180, 20);
        AssertSoundCommon(row);
        Assert.Equal(("None", "None", "docking_proceedure"),
            (row.Record.Value(18), row.Record.Value(19), row.Record.Value(27)));
    }

    [RequiresOriginalAssetsFact]
    public void SoundRow63_AmbientA_IsThePinnedRawSoundRow()
    {
        var row = Row(63);
        AssertHeader(row, 63, 88, "AmbientA", 27006, 20942, 300, 400);
        AssertSoundCommon(row);
        Assert.Equal(("GraziWeapons", "GraziBigMine", "space_radio_lp"),
            (row.Record.Value(18), row.Record.Value(19), row.Record.Value(27)));
    }

    [RequiresOriginalAssetsFact]
    public void SoundRow64_AmbientB_IsThePinnedRawSoundRow()
    {
        var row = Row(64);
        AssertHeader(row, 64, 89, "AmbientB", 26558, 19438, 300, 400);
        AssertSoundCommon(row);
        Assert.Equal(("GraziWeapons", "GraziBigMine", "ambience_lp"),
            (row.Record.Value(18), row.Record.Value(19), row.Record.Value(27)));
    }

    [RequiresOriginalAssetsFact]
    public void HideRow65_ColdHarbourDefSatA_IsThePinnedRawHideRow()
    {
        var row = Row(65);
        AssertHeader(row, 65, 90, "ColdHarbourDefSatA", 1504, 3920, 100, 100);
        AssertHideCommon(row);
    }

    [RequiresOriginalAssetsFact]
    public void HideRow66_ColdHarbourDefSatB_IsThePinnedRawHideRow()
    {
        var row = Row(66);
        AssertHeader(row, 66, 91, "ColdHarbourDefSatB", 3920, 640, 100, 100);
        AssertHideCommon(row);
    }

    [RequiresOriginalAssetsFact]
    public void HideRows65And66_AlsoPinThroughDefenseSatelliteSpawns()
    {
        var spawns = Satellites.Value.Spawns;
        Assert.True(spawns.Count >= 2);
        Assert.Equal((65, 90, "ColdHarbourDefSatA"), (spawns[0].Row, spawns[0].Id, spawns[0].Name));
        Assert.Equal((66, 91, "ColdHarbourDefSatB"), (spawns[1].Row, spawns[1].Id, spawns[1].Name));

        // Every F(i) carried by OriginalDefenseSatelliteSpawn (RawFieldIndexes: f[4]-f[22], f[24]-f[27]).
        int[] expectedA = [1504, 3920, 100, 100, 0, -3, 1, 6000, 6000, 1, 0, 500, 0, 99999, 1, -1, -410, 0, 0, 0, 0, 0, 0];
        int[] expectedB = [3920, 640, 100, 100, 0, -3, 1, 6000, 6000, 1, 0, 500, 0, 99999, 1, -1, -410, 0, 0, 0, 0, 0, 0];
        int[] indexes = [.. Enumerable.Range(4, 19), 24, 25, 26, 27];
        Assert.Equal(indexes.Length, expectedA.Length);
        Assert.Equal(indexes.Length, expectedB.Length);
        for (var i = 0; i < indexes.Length; i++)
        {
            Assert.Equal(expectedA[i], spawns[0].F(indexes[i]));
            Assert.Equal(expectedB[i], spawns[1].F(indexes[i]));
        }
        Assert.Equal((1504, 3920), (spawns[0].F(4), spawns[0].F(5)));
        Assert.Equal((3920, 640), (spawns[1].F(4), spawns[1].F(5)));
    }

    [Fact]
    public void DerivedCatalog_PinsIds90And91AtTheOffsetPositions()
    {
        var catalog = LoadSatellites();
        Assert.True(catalog.Spawns.Count >= 2);
        Assert.Equal(("90", "ColdHarbourDefSatA", 1456f, 3872f),
            (catalog.Spawns[0].Id, catalog.Spawns[0].Name, catalog.Spawns[0].X, catalog.Spawns[0].Y));
        Assert.Equal(("91", "ColdHarbourDefSatB", 3872f, 592f),
            (catalog.Spawns[1].Id, catalog.Spawns[1].Name, catalog.Spawns[1].X, catalog.Spawns[1].Y));
    }

    [RequiresOriginalAssetsFact]
    public void DerivedPositionsAreTheRawPositionsLessThe48PixelOffset()
    {
        var catalog = LoadSatellites();
        foreach (var (rawRow, derived) in new[] { (Row(65), catalog.Spawns[0]), (Row(66), catalog.Spawns[1]) })
        {
            Assert.Equal(rawRow.Id.ToString(), derived.Id);
            Assert.Equal(rawRow.Name, derived.Name);
            Assert.Equal((float)rawRow.X - 48f, derived.X);
            Assert.Equal((float)rawRow.Y - 48f, derived.Y);
        }
    }

    [RequiresOriginalAssetsFact]
    public void MixedSoundAndHideRowsKeepTheirKindsAndFieldCountsSeparate()
    {
        var rows = Lio.Value.Where(o => o.Row is >= 61 and <= 66).ToArray();
        Assert.Equal(6, rows.Length);
        Assert.Equal(new[]
            {
                OriginalLioKind.Sound, OriginalLioKind.Sound, OriginalLioKind.Sound, OriginalLioKind.Sound,
                OriginalLioKind.Hide, OriginalLioKind.Hide,
            }, rows.Select(r => r.Kind));
        Assert.Equal(new[] { 30, 30, 30, 30, 28, 28 }, rows.Select(r => r.Record.FieldCount));
        Assert.All(rows.Take(4), AssertSoundCommon);
        Assert.All(rows.Skip(4), AssertHideCommon);
    }

    [RequiresOriginalAssetsFact]
    public void IdsAndRows86To91AreDistinctAndInRowOrder()
    {
        var rows = Lio.Value.Where(o => o.Row is >= 61 and <= 66).ToArray();
        Assert.Equal([61, 62, 63, 64, 65, 66], rows.Select(r => r.Row));
        Assert.Equal([86, 87, 88, 89, 90, 91], rows.Select(r => r.Id));
        Assert.Equal(6, rows.Select(r => r.Row).Distinct().Count());
        Assert.Equal(6, rows.Select(r => r.Id).Distinct().Count());
        Assert.Equal(2, Satellites.Value.Spawns.Take(2).Select(s => s.Id).Distinct().Count());
        Assert.Equal(2, LoadSatellites().Spawns.Take(2).Select(s => s.Id).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void RawAccessReadsIntegersByIntAndTextByValueOnly()
    {
        // Text fields are returned unquoted and unscaled by Value; integer fields keep their index.
        Assert.Equal("MarianasDockB", Row(61).Record.Value(3));
        Assert.Equal("None", Row(61).Record.Value(18));
        Assert.Equal("docking_proceedure", Row(61).Record.Value(27));
        Assert.Equal("", Row(65).Record.Value(23));
        Assert.Equal((20, 0), (Row(63).Record.Int(20).FieldIndex, Row(63).Record.Int(20).Value));
        Assert.Equal((27, 0), (Row(65).Record.Int(27).FieldIndex, Row(65).Record.Int(27).Value));
        Assert.Throws<OriginalDataFormatException>(() => Row(61).Record.Int(26));
        Assert.Throws<OriginalDataFormatException>(() => Row(61).Record.Int(27));
        Assert.Throws<OriginalDataFormatException>(() => Row(65).Record.Int(23));
    }

    [RequiresOriginalAssetsFact]
    public void OutOfRangeAndUncarriedFieldsThrowInsteadOfGuessing()
    {
        Assert.Throws<OriginalDataFormatException>(() => Row(61).Record.Value(30));
        Assert.Throws<OriginalDataFormatException>(() => Row(61).Record.Int(30));
        Assert.Throws<OriginalDataFormatException>(() => Row(65).Record.Value(28));
        Assert.Throws<OriginalDataFormatException>(() => Row(65).Record.Int(28));
        // f[23] is not carried by OriginalDefenseSatelliteSpawn, and f[3]/f[28] are outside RawFieldIndexes.
        Assert.Throws<InvalidOperationException>(() => Satellites.Value.Spawns[0].F(23));
        Assert.Throws<InvalidOperationException>(() => Satellites.Value.Spawns[1].F(23));
        Assert.Throws<InvalidOperationException>(() => Satellites.Value.Spawns[0].F(3));
        Assert.Throws<InvalidOperationException>(() => Satellites.Value.Spawns[0].F(28));
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedLoadsReturnFreshListsWithIdenticalPins()
    {
        var first = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var second = OriginalLio.LoadRogue(OriginalAssets.Root!);
        Assert.NotSame(first, second);
        var firstPins = first.Where(o => o.Row is >= 61 and <= 66)
            .Select(o => (o.Row, o.Kind, o.Id, o.Name, o.X, o.Y, o.Width, o.Height, o.Record.FieldCount)).ToArray();
        var secondPins = second.Where(o => o.Row is >= 61 and <= 66)
            .Select(o => (o.Row, o.Kind, o.Id, o.Name, o.X, o.Y, o.Width, o.Height, o.Record.FieldCount)).ToArray();
        Assert.Equal(firstPins, secondPins);

        var again = OriginalDefenseSatellites.Load(OriginalAssets.Root!);
        Assert.NotSame(Satellites.Value.Spawns, again.Spawns);
        for (var i = 0; i < 2; i++)
            foreach (var index in new[] { 4, 5, 6, 7, 10, 17, 20, 25, 27 })
                Assert.Equal(Satellites.Value.Spawns[i].F(index), again.Spawns[i].F(index));
    }
}
