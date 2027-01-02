using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F379 (raw pin only): the [Soccer] BallGraphic token in the pinned CFG/rogue.cfg, line 2107.
/// The value is recorded verbatim; no component is interpreted, and Soccer,Ball is not mapped to
/// ball.blo / GameBall. Asset tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalSoccerCfgTests
{
    private const string PinnedValue = "Soccer,Ball,0,0,0,0,35";

    private static readonly string[] PinnedComponents = { "Soccer", "Ball", "0", "0", "0", "0", "35" };

    [Fact]
    public void SyntheticBallGraphicIsPinnedVerbatim()
    {
        var cfg = OriginalCfg.Parse("[Soccer]\r\nBallGraphic=Soccer,Ball,0,0,0,0,35\r\n", "t.cfg");
        var entry = cfg.Section("Soccer").Find("BallGraphic");
        Assert.NotNull(entry);
        Assert.Equal("BallGraphic", entry.Key);
        Assert.Equal(PinnedValue, entry.Value);
        Assert.Equal(2, entry.LineNumber);
        Assert.Equal("BallGraphic=Soccer,Ball,0,0,0,0,35", entry.RawLine);
    }

    [Fact]
    public void SyntheticBallGraphicSplitsIntoSevenVerbatimComponents()
    {
        var cfg = OriginalCfg.Parse("[Soccer]\r\nBallGraphic=Soccer,Ball,0,0,0,0,35\r\n", "t.cfg");
        var components = cfg.Section("Soccer").Find("BallGraphic")!.Value.Split(',');
        Assert.Equal(7, components.Length);
        Assert.Equal(PinnedComponents, components);
        Assert.Equal("Soccer", components[0]);
        Assert.Equal("Ball", components[1]);
        Assert.Equal(new[] { "0", "0", "0", "0", "35" }, components[2..]);
    }

    [Fact]
    public void MissingBallGraphicReturnsNullWithoutDefault()
    {
        var cfg = OriginalCfg.Parse("[Soccer]\r\nShowRadar=1\r\n", "t.cfg");
        Assert.Null(cfg.Section("Soccer").Find("BallGraphic"));
        Assert.Null(cfg.Section("Soccer").Find("ballgraphic"));
        Assert.Equal("1", cfg.Section("Soccer").Find("ShowRadar")!.Value);
    }

    [Fact]
    public void BallGraphicTokenIsSoccerBallNotBallBloOrGameBall()
    {
        var cfg = OriginalCfg.Parse("[Soccer]\r\nBallGraphic=Soccer,Ball,0,0,0,0,35\r\n", "t.cfg");
        var entry = cfg.Section("Soccer").Find("BallGraphic")!;
        Assert.Equal("Soccer", entry.Value.Split(',')[0]);
        Assert.Equal("Ball", entry.Value.Split(',')[1]);
        Assert.DoesNotContain("ball.blo", entry.Value, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("GameBall", entry.Value, StringComparison.OrdinalIgnoreCase);
        // Trailing components stay strings: no ordinal, HSV, animation or sprite meaning is assigned.
        Assert.All(entry.Value.Split(',')[2..], c => Assert.IsType<string>(c));
    }

    [Fact]
    public void MixedAndInvalidBallGraphicValuesStayVerbatimWithoutInterpretation()
    {
        var values = new[]
        {
            "Soccer,Ball,,35",
            "Soccer,Ball,0,0,0,0,35,extra",
            "Soccer,Ball, x ,0,0,0,35",
            "Soccer,Ball,0,0,0,0,-1",
            "Soccer,Ball,0,0,0,0,abc",
            " ,Ball,0,0,0,0,35",
            "",
        };
        foreach (var value in values)
        {
            var cfg = OriginalCfg.Parse($"[Soccer]\r\nBallGraphic={value}\r\n", "t.cfg");
            var entry = cfg.Section("Soccer").Find("BallGraphic")!;
            Assert.Equal(value, entry.Value);
            Assert.Equal(value.Split(','), entry.Value.Split(','));
        }
    }

    [Fact]
    public void DuplicateBallGraphicKeysKeepAllEntriesAndFindReturnsFirst()
    {
        var cfg = OriginalCfg.Parse("[Soccer]\r\nBallGraphic=first\r\nBallGraphic=second\r\n", "t.cfg");
        var entries = cfg.Section("Soccer").Entries;
        Assert.Equal(new[] { "first", "second" }, entries.Select(e => e.Value));
        Assert.Equal(new[] { 2, 3 }, entries.Select(e => e.LineNumber));
        Assert.Equal("first", cfg.Section("Soccer").Find("BallGraphic")!.Value);
        Assert.Equal("first", cfg.Section("Soccer").Find("BallGraphic")!.Value);
    }

    [Fact]
    public void RepeatedParsingAndFindingAreIndependent()
    {
        const string text = "[Soccer]\r\nBallGraphic=Soccer,Ball,0,0,0,0,35\r\n";
        var first = OriginalCfg.Parse(text, "t.cfg");
        var firstEntry = first.Section("Soccer").Find("BallGraphic")!;
        var second = OriginalCfg.Parse(text, "t.cfg");
        var secondEntry = second.Section("Soccer").Find("BallGraphic")!;
        Assert.Equal((firstEntry.Key, firstEntry.Value, firstEntry.LineNumber),
            (secondEntry.Key, secondEntry.Value, secondEntry.LineNumber));
        Assert.Same(firstEntry, first.Section("Soccer").Find("BallGraphic"));
        Assert.Equal(PinnedValue, first.Section("Soccer").Find("BallGraphic")!.Value);
    }

    [Fact]
    public void FindIsCaseInsensitiveButKeyAndValueStayVerbatim()
    {
        var cfg = OriginalCfg.Parse("[soccer]\r\nballgraphic=Soccer,Ball,0,0,0,0,35\r\n", "t.cfg");
        var entry = cfg.Section("Soccer").Find("BallGraphic")!;
        Assert.Equal("ballgraphic", entry.Key);
        Assert.Equal(PinnedValue, entry.Value);
    }

    [RequiresOriginalAssetsFact]
    public void PinnedRogueCfgBallGraphicIsOnLine2107()
    {
        var cfg = OriginalCfg.LoadRogue(OriginalAssets.Root!);
        var entry = cfg.Section("Soccer").Find("BallGraphic");
        Assert.NotNull(entry);
        Assert.Equal("BallGraphic", entry.Key);
        Assert.Equal(PinnedValue, entry.Value);
        Assert.Equal(2107, entry.LineNumber);
        Assert.Equal(PinnedComponents, entry.Value.Split(','));
        Assert.Equal("BallGraphic=Soccer,Ball,0,0,0,0,35", entry.RawLine);
    }

    [Fact]
    public void AssetGateSkipsInsteadOfPassingWithoutOriginalAssets()
    {
        var attribute = new RequiresOriginalAssetsFactAttribute();
        if (OriginalAssets.Root is null)
            Assert.NotNull(attribute.Skip);
        else
            Assert.Null(attribute.Skip);
    }
}
