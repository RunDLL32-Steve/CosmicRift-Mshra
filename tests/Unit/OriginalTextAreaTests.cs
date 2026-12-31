using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F319-RT-F321: raw-only golden pins for type-8 (Text) LIO/Rogue.lio rows 33-35
/// (Yankee Station, Cassandra Station, Scorpius Nebula) through the unmodified
/// <see cref="OriginalLio.LoadRogue"/>, plus the shipped home-store LioRow associations in
/// <c>data/stations/trading_outpost.json</c> through <see cref="StationDefinition.FromJson"/>.
/// f[10], f[11] and f[12] are asserted raw and verbatim only: no meaning is decoded and no
/// behaviour is implemented. Asset-gated tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalTextAreaTests
{
    private sealed record Pin(
        string Feature, int Row, int Id, string Name,
        int X, int Y, int Width, int Height, int F10, int F11, string F12);

    private static readonly Pin[] Pins =
    [
        new("RT-F319", 33, 64, "Yankee Station", 6896, 27328, 1500, 1500, 4, -1,
            "Yankee Station SpaceDock. The newest SpaceDock to be built in this Sector, it has seen rapid growth in it's militia and has had quite an effect on pirate activity in the area."),
        new("RT-F320", 34, 65, "Cassandra Station", 25872, 21392, 1500, 1500, 4, -1,
            "Cassandra Station. This is the largest of the SpaceDocks in the sector."),
        new("RT-F321", 35, 66, "Scorpius Nebula", 16432, 1888, 2000, 1000, 5, -1,
            "Named for it's Scorpion like shape, this large group of gas clouds provides many a trader or pirate with a place to hide when the heat is on."),
    ];

    private static IReadOnlyList<OriginalLioObject> Rows() => OriginalLio.LoadRogue(OriginalAssets.Root!);

    private static OriginalLioObject PinByRowAndId(Pin pin) =>
        Assert.Single(Rows(), r => r.Row == pin.Row && r.Id == pin.Id);

    private static string StationJson() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json"));

    [RequiresOriginalAssetsFact]
    public void YankeeStationRow33_MatchesFullLioRecord()
    {
        var row = PinByRowAndId(Pins[0]);
        Assert.Equal(OriginalLioKind.Text, row.Kind);
        Assert.Equal(8, row.Record.Int(0).Value);
        Assert.Equal("v23", row.Version);
        Assert.Equal(13, row.Record.FieldCount);
        Assert.Equal(33, row.Row);
        Assert.Equal(64, row.Id);
        Assert.Equal("Yankee Station", row.Name);
        Assert.Equal(6896, row.X);
        Assert.Equal(27328, row.Y);
        Assert.Equal(1500, row.Width);
        Assert.Equal(1500, row.Height);
        Assert.Equal(0, row.RelativeId);
        Assert.Equal(-3, row.HuntFrequency);
        Assert.Equal(4, row.Record.Int(10).Value);
        Assert.Equal(-1, row.Record.Int(11).Value);
        Assert.Equal("Yankee Station SpaceDock. The newest SpaceDock to be built in this Sector, it has seen rapid growth in it's militia and has had quite an effect on pirate activity in the area.",
            row.Record.Value(12));
    }

    [RequiresOriginalAssetsFact]
    public void CassandraStationRow34_MatchesFullLioRecord()
    {
        var row = PinByRowAndId(Pins[1]);
        Assert.Equal(OriginalLioKind.Text, row.Kind);
        Assert.Equal(8, row.Record.Int(0).Value);
        Assert.Equal("v23", row.Version);
        Assert.Equal(13, row.Record.FieldCount);
        Assert.Equal(34, row.Row);
        Assert.Equal(65, row.Id);
        Assert.Equal("Cassandra Station", row.Name);
        Assert.Equal(25872, row.X);
        Assert.Equal(21392, row.Y);
        Assert.Equal(1500, row.Width);
        Assert.Equal(1500, row.Height);
        Assert.Equal(0, row.RelativeId);
        Assert.Equal(-3, row.HuntFrequency);
        Assert.Equal(4, row.Record.Int(10).Value);
        Assert.Equal(-1, row.Record.Int(11).Value);
        Assert.Equal("Cassandra Station. This is the largest of the SpaceDocks in the sector.", row.Record.Value(12));
    }

    [RequiresOriginalAssetsFact]
    public void ScorpiusNebulaRow35_MatchesFullLioRecord()
    {
        var row = PinByRowAndId(Pins[2]);
        Assert.Equal(OriginalLioKind.Text, row.Kind);
        Assert.Equal(8, row.Record.Int(0).Value);
        Assert.Equal("v23", row.Version);
        Assert.Equal(13, row.Record.FieldCount);
        Assert.Equal(35, row.Row);
        Assert.Equal(66, row.Id);
        Assert.Equal("Scorpius Nebula", row.Name);
        Assert.Equal(16432, row.X);
        Assert.Equal(1888, row.Y);
        Assert.Equal(2000, row.Width);
        Assert.Equal(1000, row.Height);
        Assert.Equal(0, row.RelativeId);
        Assert.Equal(-3, row.HuntFrequency);
        Assert.Equal(5, row.Record.Int(10).Value);
        Assert.Equal(-1, row.Record.Int(11).Value);
        Assert.Equal("Named for it's Scorpion like shape, this large group of gas clouds provides many a trader or pirate with a place to hide when the heat is on.",
            row.Record.Value(12));
    }

    [RequiresOriginalAssetsFact]
    public void AllThreePins_AreExactlyOneTextRowPerRowAndId()
    {
        var rows = Rows();
        foreach (var pin in Pins)
        {
            Assert.Single(rows, r => r.Row == pin.Row);
            Assert.Single(rows, r => r.Id == pin.Id);
            Assert.Single(rows, r => r.Row == pin.Row && r.Id == pin.Id);
            var row = Assert.Single(rows, r => r.Row == pin.Row && r.Id == pin.Id);
            Assert.Equal(OriginalLioKind.Text, row.Kind);
            Assert.Equal(13, row.Record.FieldCount);
            Assert.Equal(0, row.RelativeId);
            Assert.Equal(-3, row.HuntFrequency);
            Assert.Equal(pin.X, row.X);
            Assert.Equal(pin.Y, row.Y);
            Assert.Equal(pin.Width, row.Width);
            Assert.Equal(pin.Height, row.Height);
            Assert.Equal(pin.F10, row.Record.Int(10).Value);
            Assert.Equal(pin.F11, row.Record.Int(11).Value);
            Assert.Equal(pin.F12, row.Record.Value(12));
        }
        // The three pinned rows are distinct records, not one row reported three ways.
        Assert.NotEqual(PinByRowAndId(Pins[0]), PinByRowAndId(Pins[1]));
        Assert.NotEqual(PinByRowAndId(Pins[1]), PinByRowAndId(Pins[2]));
        Assert.NotEqual(PinByRowAndId(Pins[0]), PinByRowAndId(Pins[2]));
    }

    [RequiresOriginalAssetsFact]
    public void RawTail_f10ToF12_IsPreservedVerbatimInTypeFields()
    {
        foreach (var pin in Pins)
        {
            var row = PinByRowAndId(pin);
            Assert.Equal(3, row.TypeFields.Count);
            Assert.Equal(new[] { 10, 11, 12 }, row.TypeFields.Select(f => f.Index));
            Assert.Equal(pin.F10.ToString(), row.TypeFields[0].Value);
            Assert.Equal(pin.F11.ToString(), row.TypeFields[1].Value);
            Assert.Equal(pin.F12, row.TypeFields[2].Value);
            Assert.True(row.TypeFields[2].WasQuoted, $"{pin.Feature} f[12] is quoted in the file");
            Assert.Equal(row.TypeFields[0].Value, row.Record.Value(10));
            Assert.Equal(row.TypeFields[1].Value, row.Record.Value(11));
            Assert.Equal(row.TypeFields[2].Value, row.Record.Value(12));
        }
    }

    [RequiresOriginalAssetsFact]
    public void F10Distinction_IsRawOnly_FourForStationsFiveForScorpius()
    {
        var f10 = Pins.Select(pin => PinByRowAndId(pin).Record.Int(10).Value).ToArray();
        Assert.Equal(new[] { 4, 4, 5 }, f10);
        // Mixed with the shared raw tail: every pinned row keeps f[11] -1 and HuntFrequency -3
        // regardless of its f[10], and f[10] is not copied from any header field.
        foreach (var pin in Pins)
        {
            var row = PinByRowAndId(pin);
            Assert.Equal(-1, row.Record.Int(11).Value);
            Assert.Equal(-3, row.HuntFrequency);
            Assert.NotEqual(row.Record.Int(10).Value, row.X);
            Assert.NotEqual(row.Record.Int(10).Value, row.Y);
            Assert.NotEqual(row.Record.Int(10).Value, row.Width);
            Assert.NotEqual(row.Record.Int(10).Value, row.Height);
            Assert.NotEqual(row.Record.Int(10).Value, row.RelativeId);
            Assert.NotEqual(row.Record.Int(10).Value, row.HuntFrequency);
        }
        // Rows 33 and 34 share f[10] but are not conflated: different id, name, position and text.
        var yankee = PinByRowAndId(Pins[0]);
        var cassandra = PinByRowAndId(Pins[1]);
        Assert.Equal(yankee.Record.Int(10).Value, cassandra.Record.Int(10).Value);
        Assert.NotEqual(yankee.Id, cassandra.Id);
        Assert.NotEqual(yankee.Name, cassandra.Name);
        Assert.NotEqual(yankee.X, cassandra.X);
        Assert.NotEqual(yankee.Y, cassandra.Y);
        Assert.NotEqual(yankee.Record.Value(12), cassandra.Record.Value(12));
    }

    [RequiresOriginalAssetsFact]
    public void MixedValues_AcrossTheThreeRows_AreNotConflated()
    {
        var rows = Pins.Select(PinByRowAndId).ToArray();
        Assert.Equal(new[] { 33, 34, 35 }, rows.Select(r => r.Row));
        Assert.Equal(new[] { 64, 65, 66 }, rows.Select(r => r.Id));
        Assert.Equal(new[] { 6896, 25872, 16432 }, rows.Select(r => r.X));
        Assert.Equal(new[] { 27328, 21392, 1888 }, rows.Select(r => r.Y));
        Assert.Equal(new[] { 1500, 1500, 2000 }, rows.Select(r => r.Width));
        Assert.Equal(new[] { 1500, 1500, 1000 }, rows.Select(r => r.Height));
        // Scorpius is the only wider-than-tall row; the two stations are square 1500x1500.
        Assert.Single(rows, r => r.Width > r.Height);
        Assert.Equal(35, Assert.Single(rows, r => r.Width > r.Height).Row);
        Assert.Equal(2, rows.Count(r => r.Width == r.Height));
        // f[12] texts are distinct and keep their exact case, apostrophes and punctuation.
        Assert.Equal(3, rows.Select(r => r.Record.Value(12)).Distinct(StringComparer.Ordinal).Count());
        foreach (var pin in Pins)
            Assert.Equal(pin.F12, PinByRowAndId(pin).Record.Value(12), StringComparer.Ordinal);
    }

    [RequiresOriginalAssetsFact]
    public void DuplicateRowsOrIds_DoNotExistInTheLoadedFile()
    {
        var rows = Rows();
        Assert.Equal(rows.Count, rows.Select(r => r.Row).Distinct().Count());
        Assert.Equal(rows.Count, rows.Select(r => r.Id).Distinct().Count());
        // A Row from one pin with the Id of another matches nothing: selection is by both.
        foreach (var pin in Pins)
            foreach (var other in Pins.Where(o => o.Row != pin.Row))
                Assert.DoesNotContain(rows, r => r.Row == pin.Row && r.Id == other.Id);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedLoads_AndOutOfOrderLookups_GiveIdenticalPins()
    {
        var first = Rows();
        var second = Rows().Reverse().ToArray();
        Assert.False(ReferenceEquals(first, second));
        foreach (var pin in Pins)
        {
            // OriginalLioObject equality compares Record by reference (RawRecord is a class
            // without value Equals), so compare every field by value instead.
            var a = Assert.Single(first, r => r.Row == pin.Row && r.Id == pin.Id);
            var b = Assert.Single(second, r => r.Row == pin.Row && r.Id == pin.Id);
            Assert.Equal((a.Kind, a.Version, a.Id, a.Name, a.X, a.Y, a.Width, a.Height, a.RelativeId, a.HuntFrequency),
                (b.Kind, b.Version, b.Id, b.Name, b.X, b.Y, b.Width, b.Height, b.RelativeId, b.HuntFrequency));
            Assert.Equal(a.Record.RowNumber, b.Record.RowNumber);
            Assert.Equal(a.Record.FieldCount, b.Record.FieldCount);
            Assert.Equal(a.Record.Int(10).Value, b.Record.Int(10).Value);
            Assert.Equal(a.Record.Int(11).Value, b.Record.Int(11).Value);
            Assert.Equal(a.Record.Value(12), b.Record.Value(12));
            Assert.Equal(pin.F12, b.Record.Value(12));
        }
        // Loading again after the reversed pass still yields the pinned values in file order.
        var third = Rows();
        Assert.Equal(new[] { 33, 34, 35 }, third.Where(r => Pins.Any(p => p.Row == r.Row)).Select(r => r.Row));
    }

    [Fact]
    public void ShippedStationJson_HomeStoresPointAtRows33And34()
    {
        var station = StationDefinition.FromJson(StationJson());
        var yankee = Assert.Single(station.ServiceSites, s => s.StationId == "store_yankee_station");
        Assert.Equal(33, yankee.LioRow);
        Assert.Equal("Yankee Station", yankee.Name);
        Assert.Equal(SiteServices.Store, yankee.Service);
        var cassandra = Assert.Single(station.ServiceSites, s => s.StationId == "store_cassandra");
        Assert.Equal(34, cassandra.LioRow);
        Assert.Equal("Cassandra", cassandra.Name);
        Assert.Equal(SiteServices.Store, cassandra.Service);
        // No other site claims rows 33 or 34, and neither store is duplicated.
        Assert.Single(station.ServiceSites, s => s.LioRow == 33);
        Assert.Single(station.ServiceSites, s => s.LioRow == 34);
        Assert.Single(station.Outposts, s => s.StationId == "store_yankee_station");
        Assert.Single(station.Outposts, s => s.StationId == "store_cassandra");
        Assert.Equal(33, Assert.Single(station.Outposts, s => s.StationId == "store_yankee_station").LioRow);
        Assert.Equal(34, Assert.Single(station.Outposts, s => s.StationId == "store_cassandra").LioRow);
    }

    [Fact]
    public void ShippedStationJson_RepeatedParse_GivesSameStoreLioRows()
    {
        var first = StationDefinition.FromJson(StationJson());
        var second = StationDefinition.FromJson(StationJson());
        Assert.Equal(33, Assert.Single(second.ServiceSites, s => s.StationId == "store_yankee_station").LioRow);
        Assert.Equal(34, Assert.Single(second.ServiceSites, s => s.StationId == "store_cassandra").LioRow);
        Assert.Equal(first.ServiceSites.Select(s => (s.StationId, s.LioRow)).ToArray(),
            second.ServiceSites.Select(s => (s.StationId, s.LioRow)).ToArray());
    }

    [Theory]
    [InlineData("99,v23,64,\"Yankee Station\",6896,27328,1500,1500,0,-3,4,-1,\"x\"")] // unknown type
    [InlineData("8,v22,64,\"Yankee Station\",6896,27328,1500,1500,0,-3,4,-1,\"x\"")] // unsupported version
    [InlineData("8,v23,64")] // fewer than the 10 common header fields
    [InlineData("8,v23,64,\"Yankee Station\",6896,27328,1500,1500,0")] // 9 fields
    public void InvalidLioRows_AreRejected_NotGuessed(string line)
    {
        Assert.Throws<OriginalDataFormatException>(() =>
            OriginalLio.FromRecords(RawRecordReader.Parse(line, "LIO/Rogue.lio")));
    }

    [Fact]
    public void InvalidLioRow_WithNonIntegerField_IsRejected()
    {
        Assert.Throws<OriginalDataFormatException>(() =>
            OriginalLio.FromRecords(RawRecordReader.Parse(
                "8,v23,sixty-four,\"Yankee Station\",6896,27328,1500,1500,0,-3,4,-1,\"x\"", "LIO/Rogue.lio")));
    }
}
