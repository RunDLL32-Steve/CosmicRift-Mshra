using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>Blind pins for LIO/Rogue.lio warp rows 31 (YankeeStationB) and 32 (YankeeStationC).</summary>
public sealed class OriginalWarpFieldYankeePinsTests
{
    private static IReadOnlyList<OriginalWarpField> Rows() => OriginalWarpField.LoadRogue(OriginalAssets.Root!);

    [RequiresOriginalAssetsFact]
    public void YankeeStationB_Row31_MatchesFullRecord()
    {
        var rows = Rows();
        Assert.Equal(
            new OriginalWarpField(31, 62, "YankeeStationB", 6640, 27328, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""),
            rows.Single(r => r.Row == 31));
    }

    [RequiresOriginalAssetsFact]
    public void YankeeStationC_Row32_MatchesFullRecord()
    {
        var rows = Rows();
        Assert.Equal(
            new OriginalWarpField(32, 63, "YankeeStationC", 6896, 27584, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""),
            rows.Single(r => r.Row == 32));
    }

    [RequiresOriginalAssetsFact]
    public void Rows31And32_AppearExactlyOnce()
    {
        var rows = Rows();
        Assert.Equal(1, rows.Count(r => r.Row == 31));
        Assert.Equal(1, rows.Count(r => r.Row == 32));
        Assert.Equal(1, rows.Count(r => r.Id == 62));
        Assert.Equal(1, rows.Count(r => r.Id == 63));
        Assert.Equal(1, rows.Count(r => r.Name == "YankeeStationB"));
        Assert.Equal(1, rows.Count(r => r.Name == "YankeeStationC"));
    }

    [RequiresOriginalAssetsFact]
    public void GroupZero_TeamThree_HoldsRows30_31_32_56()
    {
        var groups = OriginalWarpGroup.Group(Rows());
        var group0 = groups.Single(g => g.Id == 0);
        Assert.Contains(group0.Fields, f => f.Row == 31);
        Assert.Contains(group0.Fields, f => f.Row == 32);
        var byTeam = group0.Fields
            .Where(f => f.Mode == OriginalWarpMode.SpecificTeam)
            .GroupBy(f => f.ModeParameter)
            .ToDictionary(g => g.Key, g => g.Select(f => f.Row).ToArray());
        Assert.Equal(new[] { 30, 31, 32, 56 }, byTeam[3]);
    }

    [RequiresOriginalAssetsFact]
    public void YankeeBAndC_ShareTeamAndCountsButDifferBy256InPosition()
    {
        var rows = Rows();
        var b = rows.Single(r => r.Row == 31);
        var c = rows.Single(r => r.Row == 32);

        Assert.Equal((31, 62, "YankeeStationB", 6640, 27328), (b.Row, b.Id, b.Name, b.X, b.Y));
        Assert.Equal((32, 63, "YankeeStationC", 6896, 27584), (c.Row, c.Id, c.Name, c.X, c.Y));
        Assert.Equal(256, c.X - b.X);
        Assert.Equal(256, c.Y - b.Y);
        Assert.Equal(1, c.Row - b.Row);
        Assert.Equal(1, c.Id - b.Id);

        Assert.Equal(b.Width, c.Width);
        Assert.Equal(b.Height, c.Height);
        Assert.Equal(b.RelativeId, c.RelativeId);
        Assert.Equal(b.HuntFrequency, c.HuntFrequency);
        Assert.Equal(b.MinPlayerCount, c.MinPlayerCount);
        Assert.Equal(b.MaxPlayerCount, c.MaxPlayerCount);
        Assert.Equal(b.MinPlayersInArea, c.MinPlayersInArea);
        Assert.Equal(b.MaxPlayersInArea, c.MaxPlayersInArea);
        Assert.Equal(b.WarpGroup, c.WarpGroup);
        Assert.Equal(b.Mode, c.Mode);
        Assert.Equal(b.ModeParameter, c.ModeParameter);
        Assert.Equal(b.SkillLogic, c.SkillLogic);

        // Identical apart from the differing identity/position fields.
        Assert.Equal(b with { Row = c.Row, Id = c.Id, Name = c.Name, X = c.X, Y = c.Y }, c);
    }

    [RequiresOriginalAssetsFact]
    public void Rows31And32_UseRawLioPositionNotShiftedBy48()
    {
        var rows = Rows();
        var b = rows.Single(r => r.Row == 31);
        var c = rows.Single(r => r.Row == 32);

        Assert.Equal((6640, 27328), (b.X, b.Y));
        Assert.Equal((6896, 27584), (c.X, c.Y));
        Assert.NotEqual((6592, 27280), (b.X, b.Y));
        Assert.NotEqual((6848, 27536), (c.X, c.Y));
        Assert.NotEqual((6592, 27280), (c.X, c.Y));
        Assert.NotEqual((6848, 27536), (b.X, b.Y));
    }

    [RequiresOriginalAssetsFact]
    public void MissingAssetsRoot_ThrowsAssetIntegrityException_AndValidReloadIsUnchanged()
    {
        var missing = Path.Combine(Path.GetTempPath(), "cosmicrift-missing-assets-" + Guid.NewGuid().ToString("N"));
        Assert.False(Directory.Exists(missing));
        Assert.False(File.Exists(missing));

        var ex = Assert.Throws<AssetIntegrityException>(() => OriginalWarpField.LoadRogue(missing));
        Assert.Equal(AssetIntegrityFailure.Missing, ex.Failure);
        Assert.Equal("LIO/Rogue.lio", ex.RelativePath);

        var rows = Rows();
        Assert.Equal(
            new OriginalWarpField(31, 62, "YankeeStationB", 6640, 27328, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""),
            rows.Single(r => r.Row == 31));
        Assert.Equal(
            new OriginalWarpField(32, 63, "YankeeStationC", 6896, 27584, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, ""),
            rows.Single(r => r.Row == 32));
    }

    [RequiresOriginalAssetsFact]
    public void NullAssetsRoot_ThrowsArgumentNullException_AndValidReloadIsUnchanged()
    {
        Assert.Throws<ArgumentNullException>(() => OriginalWarpField.LoadRogue(null!));

        var rows = Rows();
        var b = rows.Single(r => r.Row == 31);
        var c = rows.Single(r => r.Row == 32);
        Assert.Equal((31, 62, "YankeeStationB", 6640, 27328), (b.Row, b.Id, b.Name, b.X, b.Y));
        Assert.Equal((32, 63, "YankeeStationC", 6896, 27584), (c.Row, c.Id, c.Name, c.X, c.Y));
    }
}
