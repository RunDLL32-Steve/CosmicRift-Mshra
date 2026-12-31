using RogueTrader.OriginalData;
using RogueTrader.Trading;

namespace RogueTrader.UnitTests;

public sealed class RtF341F344LioPinsTests
{
    private static readonly OriginalWarpField ExpectedWarp55 =
        new(55, 3, "Northern CrossD", 25856, 3296, 80, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 1, "");

    private static readonly OriginalWarpField ExpectedWarp56 =
        new(56, 4, "YankeeStationD", 7152, 27328, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, "");

    [RequiresOriginalAssetsFact]
    public void WarpRow55_GoldenEquality()
    {
        var rows = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(ExpectedWarp55, rows.Single(r => r.Row == 55));
    }

    [RequiresOriginalAssetsFact]
    public void WarpRow56_GoldenEquality()
    {
        var rows = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(ExpectedWarp56, rows.Single(r => r.Row == 56));
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow57_HeaderAndRawPosition()
    {
        var spawns = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        var spawn = spawns.Single(s => s.Row == 57);
        Assert.Equal(13, spawn.Id);
        Assert.Equal("MeteorShowerD", spawn.Name);
        Assert.Equal((16064, 13872, 15000, 15000, 0, -3), (spawn.F(4), spawn.F(5), spawn.F(6), spawn.F(7), spawn.F(8), spawn.F(9)));
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow57_TypeFieldsF10ToF22()
    {
        var spawns = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        var spawn = spawns.Single(s => s.Row == 57);
        Assert.Equal(
            (1, 3000, 6000, 1, 0, 500, 500, 99999, -1, 3, -402, 0, 0),
            (spawn.F(10), spawn.F(11), spawn.F(12), spawn.F(13), spawn.F(14), spawn.F(15), spawn.F(16),
             spawn.F(17), spawn.F(18), spawn.F(19), spawn.F(20), spawn.F(21), spawn.F(22)));
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow57_TailFieldsAndAnnouncement()
    {
        var spawns = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        var spawn = spawns.Single(s => s.Row == 57);
        Assert.Equal((0, 9999, 0, 0), (spawn.F(24), spawn.F(25), spawn.F(26), spawn.F(27)));
        Assert.Equal("Meteor Shower Detected!", spawn.Announcement);
    }

    [RequiresOriginalAssetsFact]
    public void MeteorRow57_AnnouncementFieldIsNotAnIntegerField()
    {
        var spawns = OriginalMeteorShowerSpawns.Load(OriginalAssets.Root!);
        var spawn = spawns.Single(s => s.Row == 57);
        Assert.Throws<InvalidOperationException>(() => spawn.F(23));
        Assert.Equal("Meteor Shower Detected!", spawn.Announcement);
        Assert.Equal(-402, spawn.F(20));
    }

    [RequiresOriginalAssetsFact]
    public void LioRow58_RawRecordPin()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var row = rows.Single(r => r.Row == 58);
        Assert.Equal(OriginalLioKind.Hide, row.Kind);
        Assert.Equal("v23", row.Version);
        Assert.Equal(51, row.Id);
        Assert.Equal("RepairDockE", row.Name);
        Assert.Equal((11712, 8480, 0, 0), (row.X, row.Y, row.Width, row.Height));
        Assert.Equal(0, row.RelativeId);
        Assert.Equal(-3, row.HuntFrequency);
        Assert.Equal(28, row.Record.FieldCount);
        Assert.Equal(1, row.Record.Int(18).Value);
        Assert.Equal(-1, row.Record.Int(19).Value);
        Assert.Equal(-407, row.Record.Int(20).Value);
    }

    [RequiresOriginalAssetsFact]
    public void LioRow58_EmptyAnnouncementFieldIsNotAnInteger()
    {
        var rows = OriginalLio.LoadRogue(OriginalAssets.Root!);
        var row = rows.Single(r => r.Row == 58);
        Assert.Throws<OriginalDataFormatException>(() => row.Record.Int(23));
        Assert.Equal("", row.Record.Value(23));
        Assert.Equal(-407, row.Record.Int(20).Value);
    }

    [Fact]
    public void ShippedSite_Row58_ExactPin()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "stations", "trading_outpost.json"));
        var station = StationDefinition.FromJson(json);
        var site = station.ServiceSites.Single(s => s.LioRow == 58);
        Assert.Equal(("repair_dock_e", "Repair Dock E", "repair", 11664f, 8432f, 250f),
            (site.StationId, site.Name, site.Service, site.X, site.Y, site.DockRadius));
    }

    [RequiresOriginalAssetsFact]
    public void WarpRows55_56_RepeatedLoadReturnsSamePins()
    {
        var first = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        var second = OriginalWarpField.LoadRogue(OriginalAssets.Root!);
        Assert.Equal(ExpectedWarp55, first.Single(r => r.Row == 55));
        Assert.Equal(ExpectedWarp56, first.Single(r => r.Row == 56));
        Assert.Equal(ExpectedWarp55, second.Single(r => r.Row == 55));
        Assert.Equal(ExpectedWarp56, second.Single(r => r.Row == 56));
        Assert.Equal(first.Single(r => r.Row == 55), second.Single(r => r.Row == 55));
        Assert.Equal(first.Single(r => r.Row == 56), second.Single(r => r.Row == 56));
        Assert.Equal(13, first.Count);
    }
}
