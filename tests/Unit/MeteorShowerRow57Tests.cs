using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F343 (data/reference pin only): the full exact-value field tuple of LIO/Rogue.lio row 57
/// (MeteorShowerD), through the existing unmodified <see cref="OriginalMeteorShowerSpawns.Load"/>.
/// The catalog box stays open pending acceptance of the parent meteor feature (RT-F061).
/// </summary>
public sealed class MeteorShowerRow57Tests
{
    // Raw line from the hash-verified pinned LIO/Rogue.lio.
    private const string Row57 = "5,v23,13,\"MeteorShowerD\",16064,13872,15000,15000,0,-3,     1,3000,6000,1, 0,500,500,99999, -1,3,-402, 0,0,Meteor Shower Detected!,0,9999, 0,0";

    [RequiresOriginalAssetsFact]
    public void Row57_IsPinnedExactly()
    {
        var rows = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        Assert.Equal(1, rows.Count(r => r.Row == 57));
        var row = rows.Single(r => r.Row == 57);
        Assert.Equal((13, "MeteorShowerD"), (row.Id, row.Name));
        Assert.Equal((16064, 13872, 15000, 15000), (row.F(4), row.F(5), row.F(6), row.F(7)));
        Assert.Equal((1, 3000, 6000, 1, 0, 500, 500, 99999, -1, 3, -402, 0, 0),
            (row.F(10), row.F(11), row.F(12), row.F(13), row.F(14), row.F(15), row.F(16), row.F(17), row.F(18), row.F(19), row.F(20), row.F(21), row.F(22)));
        Assert.Equal((0, 9999), (row.F(24), row.F(25)));
        Assert.Equal("Meteor Shower Detected!", row.Announcement);
    }

    [Fact]
    public void SyntheticMixedRows_OnlyActor402HidesAreRead()
    {
        // A positive f[20] hide (a mineral row) and a warp row are valid LIO rows but not meteor showers.
        var mineral = "5,v23,1,\"Mineral\",0,0,0,0,0,-3, 0,0,0,0, 0,0,0,0, 0,0,2003, 0,0,,0,0, 0,0";
        var warp = "4,v23,3,\"Northern CrossD\",25856,3296,80,100,0,-3,  0,500,0,500,0, 2,1,\"\"";
        var rows = OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(Row57 + "\r\n" + mineral + "\r\n" + warp, "t.lio"));
        // Row is the physical line number in the synthetic text; id 13 identifies the pinned row 57.
        Assert.Equal(new[] { 1 }, rows.Select(r => r.Row));
        Assert.Equal(new[] { 13 }, rows.Select(r => r.Id));
    }

    [Fact]
    public void SyntheticWrongFieldCount_IsRejected()
    {
        var shortRow = "5,v23,13,\"MeteorShowerD\",16064,13872";
        Assert.Throws<OriginalDataException>(() => OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(shortRow, "t.lio")));
    }

    [Fact]
    public void SyntheticDuplicateMeteorRows_AreBothKept()
    {
        var rows = OriginalMeteorShowerSpawns.FromRecords(RawRecordReader.Parse(Row57 + "\r\n" + Row57, "t.lio"));
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { 1, 2 }, rows.Select(r => r.Row));
        Assert.All(rows, r => Assert.Equal(13, r.Id));
        Assert.Equal(0, rows[1].F(21));
    }

    [RequiresOriginalAssetsFact]
    public void LoadTwice_GivesSameRow57Fields()
    {
        static int[] Fields(OriginalMeteorShowerSpawn r) => [.. Enumerable.Range(4, 19).Select(r.F), r.F(24), r.F(25)];
        var first = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!).Single(r => r.Row == 57);
        var second = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!).Single(r => r.Row == 57);
        Assert.Equal((13, "MeteorShowerD", "Meteor Shower Detected!"), (first.Id, first.Name, first.Announcement));
        Assert.Equal(Fields(first), Fields(second));
    }
}
