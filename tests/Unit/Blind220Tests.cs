using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind220By83c79032
{
    private const string Synthetic = "[Soccer]\r\nBallGraphic=Soccer,Ball,0,0,0,0,35\r\n";
    private static readonly string[] ExpectedComponents = { "Soccer", "Ball", "0", "0", "0", "0", "35" };

    [Fact]
    public void SyntheticBallGraphicParsesVerbatim()
    {
        var cfg = OriginalCfg.Parse(Synthetic, "t.cfg");
        var entry = cfg.Section("Soccer").Find("BallGraphic");
        Assert.NotNull(entry);
        Assert.Equal("BallGraphic", entry.Key);
        Assert.Equal("Soccer,Ball,0,0,0,0,35", entry.Value);
        Assert.Equal("BallGraphic=Soccer,Ball,0,0,0,0,35", entry.RawLine);
        Assert.Equal(2, entry.LineNumber);
    }

    [Fact]
    public void SyntheticValueSplitsIntoSevenVerbatimStringComponents()
    {
        var cfg = OriginalCfg.Parse(Synthetic, "t.cfg");
        var entry = cfg.Section("Soccer").Find("BallGraphic");
        Assert.NotNull(entry);
        var parts = entry.Value.Split(',');
        Assert.Equal(7, parts.Length);
        Assert.Equal(ExpectedComponents, parts);
        Assert.Equal("Soccer", parts[0]);
        Assert.Equal("Ball", parts[1]);
        Assert.Equal("0", parts[2]);
        Assert.Equal("0", parts[3]);
        Assert.Equal("0", parts[4]);
        Assert.Equal("0", parts[5]);
        Assert.Equal("35", parts[6]);
    }

    [Fact]
    public void MissingBallGraphicReturnsNullWithoutThrow()
    {
        var cfg = OriginalCfg.Parse("[Soccer]\r\nShowRadar=1\r\n", "t.cfg");
        Assert.Null(cfg.Section("Soccer").Find("BallGraphic"));
    }

    [RequiresOriginalAssetsFact]
    public void PinnedRogueCfgPinsBallGraphicAtLine2107()
    {
        var cfg = OriginalCfg.LoadRogue(OriginalAssets.Root!);
        var section = cfg.Section("Soccer");
        Assert.Equal(2090, section.LineNumber);
        var entry = section.Find("BallGraphic");
        Assert.NotNull(entry);
        Assert.Equal("BallGraphic", entry.Key);
        Assert.Equal("Soccer,Ball,0,0,0,0,35", entry.Value);
        Assert.Equal("BallGraphic=Soccer,Ball,0,0,0,0,35", entry.RawLine);
        Assert.Equal(2107, entry.LineNumber);
        Assert.Equal(ExpectedComponents, entry.Value.Split(','));
    }

    [Fact]
    public void DuplicateBallGraphicFindReturnsFirstAndKeepsBoth()
    {
        var cfg = OriginalCfg.Parse(
            "[Soccer]\r\nBallGraphic=Soccer,Ball,0,0,0,0,35\r\nBallGraphic=Other,Other,1,2,3,4,5\r\n",
            "t.cfg");
        var section = cfg.Section("Soccer");
        var first = section.Find("BallGraphic");
        Assert.NotNull(first);
        Assert.Equal(2, first.LineNumber);
        Assert.Equal("Soccer,Ball,0,0,0,0,35", first.Value);

        var duplicates = section.Entries.Where(e => string.Equals(e.Key, "BallGraphic", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, duplicates.Count);
        Assert.Equal(2, duplicates[0].LineNumber);
        Assert.Equal("Soccer,Ball,0,0,0,0,35", duplicates[0].Value);
        Assert.Equal(3, duplicates[1].LineNumber);
        Assert.Equal("Other,Other,1,2,3,4,5", duplicates[1].Value);
    }
}
