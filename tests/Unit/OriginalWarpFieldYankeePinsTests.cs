using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class OriginalWarpFieldYankeePinsTests
{
    private static IReadOnlyList<OriginalWarpField> Rows() => OriginalWarpField.LoadRogue(OriginalAssets.Root!);

    private static OriginalWarpField ExpectedB() => new(31, 62, "YankeeStationB", 6640, 27328, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, "");

    private static OriginalWarpField ExpectedC() => new(32, 63, "YankeeStationC", 6896, 27584, 100, 100, 0, -3, 0, 500, 0, 500, 0, OriginalWarpMode.SpecificTeam, 3, "");

    [RequiresOriginalAssetsFact]
    public void YankeeStationB_Row31_MatchesFullRecord()
    {
        Assert.Equal(ExpectedB(), Rows().Single(r => r.Row == 31));
    }

    [RequiresOriginalAssetsFact]
    public void YankeeStationC_Row32_MatchesFullRecord()
    {
        Assert.Equal(ExpectedC(), Rows().Single(r => r.Row == 32));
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
        var group0 = OriginalWarpGroup.Group(Rows()).Single(g => g.Id == 0);
        Assert.Contains(Rows().Single(r => r.Row == 31), group0.Fields);
        Assert.Contains(Rows().Single(r => r.Row == 32), group0.Fields);
        var byTeam = group0.Fields
            .Where(f => f.Mode == OriginalWarpMode.SpecificTeam)
            .GroupBy(f => f.ModeParameter)
            .ToDictionary(g => g.Key, g => g.Select(f => f.Row).ToArray());
        Assert.Equal(new[] { 30, 31, 32, 56 }, byTeam[3]);
    }

    [RequiresOriginalAssetsFact]
    public void YankeeBAndC_ShareTeamAndCountsButDifferBy256InPosition()
    {
        var rows = Rows().ToDictionary(r => r.Row);
        var b = rows[31];
        var c = rows[32];
        Assert.Equal(ExpectedB(), b);
        Assert.Equal(ExpectedC(), c);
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
    }

    [RequiresOriginalAssetsFact]
    public void Rows31And32_UseRawLioPositionNotShiftedBy48()
    {
        var rows = Rows().ToDictionary(r => r.Row);
        Assert.Equal((6640, 27328), (rows[31].X, rows[31].Y));
        Assert.Equal((6896, 27584), (rows[32].X, rows[32].Y));
        Assert.NotEqual((6592, 27280), (rows[31].X, rows[31].Y));
        Assert.NotEqual((6848, 27536), (rows[32].X, rows[32].Y));
        Assert.Equal(48, 6640 - 6592);
        Assert.Equal(48, 27328 - 27280);
        Assert.Equal(48, 6896 - 6848);
        Assert.Equal(48, 27584 - 27536);
    }

    [RequiresOriginalAssetsFact]
    public void MissingAssetsRoot_ThrowsAssetIntegrityException_AndValidReloadIsUnchanged()
    {
        var missing = Path.Combine(Path.GetTempPath(), "glimmer-blind-247-missing-" + Guid.NewGuid().ToString("N"));
        Assert.False(Directory.Exists(missing));
        var ex = Assert.Throws<AssetIntegrityException>(() => OriginalWarpField.LoadRogue(missing));
        Assert.Equal(AssetIntegrityFailure.Missing, ex.Failure);
        Assert.Equal("LIO/Rogue.lio", ex.RelativePath);
        Assert.False(Directory.Exists(missing));
        var rows = Rows().ToDictionary(r => r.Row);
        Assert.Equal(ExpectedB(), rows[31]);
        Assert.Equal(ExpectedC(), rows[32]);
    }

    [RequiresOriginalAssetsFact]
    public void NullAssetsRoot_ThrowsArgumentNullException_AndValidReloadIsUnchanged()
    {
        Assert.Throws<ArgumentNullException>(() => OriginalWarpField.LoadRogue(null!));
        var rows = Rows().ToDictionary(r => r.Row);
        Assert.Equal(62, rows[31].Id);
        Assert.Equal("YankeeStationB", rows[31].Name);
        Assert.Equal((6640, 27328), (rows[31].X, rows[31].Y));
        Assert.Equal(63, rows[32].Id);
        Assert.Equal("YankeeStationC", rows[32].Name);
        Assert.Equal((6896, 27584), (rows[32].X, rows[32].Y));
    }
}
