using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

public sealed class Blind220By83c790322
{
    private const string Synthetic = "[Soccer]\r\nBallGraphic=Soccer,Ball,0,0,0,0,35\r\n";

    [Fact]
    public void FindIsCaseInsensitiveForBallGraphic()
    {
        var cfg = OriginalCfg.Parse(Synthetic, "t.cfg");
        var section = cfg.Section("Soccer");
        var lower = section.Find("ballgraphic");
        var upper = section.Find("BALLGRAPHIC");
        Assert.NotNull(lower);
        Assert.NotNull(upper);
        Assert.Same(lower, upper);
        Assert.Equal("BallGraphic", lower.Key);
        Assert.Equal("Soccer,Ball,0,0,0,0,35", lower.Value);
        Assert.Equal(2, lower.LineNumber);
    }

    [Fact]
    public void MalformedLineAfterValidBallGraphicThrows()
    {
        Assert.Throws<OriginalDataException>(() =>
            OriginalCfg.Parse("[Soccer]\r\nBallGraphic=Soccer,Ball,0,0,0,0,35\r\njunk\r\n", "t.cfg"));
    }

    [Fact]
    public void ValueKeepsEverythingAfterFirstEqualsUntrimmed()
    {
        var cfg = OriginalCfg.Parse("[Soccer]\r\nBallGraphic=Soccer,Ball,0,0,0,0,35 \r\n", "t.cfg");
        var entry = cfg.Section("Soccer").Find("BallGraphic");
        Assert.NotNull(entry);
        Assert.Equal("Soccer,Ball,0,0,0,0,35 ", entry.Value);
        Assert.Equal("35 ", entry.Value.Split(',')[^1]);
        Assert.Equal(2, entry.LineNumber);
    }

    [Fact]
    public void LfOnlyAndRepeatedParseAreIndependent()
    {
        const string lf = "[Soccer]\nBallGraphic=Soccer,Ball,0,0,0,0,35\n";
        var first = OriginalCfg.Parse(lf, "t.cfg");
        var firstEntry = first.Section("Soccer").Find("BallGraphic");
        Assert.NotNull(firstEntry);
        Assert.Equal(2, firstEntry.LineNumber);
        Assert.Equal("BallGraphic", firstEntry.Key);
        Assert.Equal("Soccer,Ball,0,0,0,0,35", firstEntry.Value);

        var second = OriginalCfg.Parse(lf, "t.cfg");
        var secondEntry = second.Section("Soccer").Find("BallGraphic");
        Assert.NotNull(secondEntry);
        Assert.Equal(2, secondEntry.LineNumber);
        Assert.Equal("BallGraphic", secondEntry.Key);
        Assert.Equal("Soccer,Ball,0,0,0,0,35", secondEntry.Value);

        // First parse is unchanged after the second parse.
        Assert.Equal(2, firstEntry.LineNumber);
        Assert.Equal("BallGraphic", firstEntry.Key);
        Assert.Equal("Soccer,Ball,0,0,0,0,35", firstEntry.Value);
        Assert.Same(firstEntry, first.Section("Soccer").Find("BallGraphic"));
    }

    [Fact]
    public void MissingSoccerSectionThrows()
    {
        var cfg = OriginalCfg.Parse("[Arena]\r\nx=1\r\n", "t.cfg");
        Assert.Throws<OriginalDataException>(() => cfg.Section("Soccer"));
    }

    // Additional related cases (same parser behaviour, not new features):
    // section lookup is case-insensitive, and an empty value stays verbatim.
    [Fact]
    public void SectionLookupIsCaseInsensitiveForSoccer()
    {
        var cfg = OriginalCfg.Parse(Synthetic, "t.cfg");
        Assert.Equal("Soccer", cfg.Section("soccer").Name);
        Assert.Equal(2, cfg.Section("SOCCER").Find("BallGraphic")!.LineNumber);
    }

    [Fact]
    public void EmptyBallGraphicValueStaysVerbatim()
    {
        var cfg = OriginalCfg.Parse("[Soccer]\r\nBallGraphic=\r\n", "t.cfg");
        var entry = cfg.Section("Soccer").Find("BallGraphic");
        Assert.NotNull(entry);
        Assert.Equal("", entry.Value);
        Assert.Equal("BallGraphic=", entry.RawLine);
        Assert.Equal(2, entry.LineNumber);
    }
}
