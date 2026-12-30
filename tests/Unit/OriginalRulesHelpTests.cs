using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>[Fact] that reports as Skipped (with a reason) when RT_ROGUE_RULES_TXT is unset or the file does not exist.</summary>
public sealed class RequiresRogueRulesTxtFactAttribute : FactAttribute
{
    public const string EnvVar = "RT_ROGUE_RULES_TXT";

    public RequiresRogueRulesTxtFactAttribute()
    {
        if (Path == null)
            Skip = $"Archived rules.txt not provided: set {EnvVar} to the pinned rules.txt outside the repo. " +
                   "These tests were SKIPPED, not passed.";
    }

    public static string? Path
    {
        get
        {
            var env = Environment.GetEnvironmentVariable(EnvVar);
            return !string.IsNullOrEmpty(env) && File.Exists(env) ? env : null;
        }
    }
}

/// <summary>
/// RT-F371. Synthetic Parse/Format and provenance tests always run. Oracle tests read the archived
/// rules.txt (InfantryOnline/Zone-Assets 401633b9, git blob 0c4c237b, 13509 bytes; NOT committed)
/// from RT_ROGUE_RULES_TXT. Display is verbatim only: no section parsing or colour stripping.
/// </summary>
public sealed class OriginalRulesHelpTests
{
    [Fact]
    public void ParsePreservesBlankLinesAndColourCodesExactly()
    {
        var doc = OriginalRulesHelp.Parse("\n~B~1Infantry/Cosmic Rift Rules (last updated: November 3, 2009)\n\n~1Body ~2text\n", "t.txt");
        Assert.Equal(new[] { "", "~B~1Infantry/Cosmic Rift Rules (last updated: November 3, 2009)", "", "~1Body ~2text" }, doc.Lines);
    }

    [Fact]
    public void ParseStripsOneTrailingCarriageReturnPerLine()
    {
        var doc = OriginalRulesHelp.Parse("first\r\nsecond\r", "t.txt");
        Assert.Equal(new[] { "first", "second" }, doc.Lines);
        // Only one '\r' is stripped.
        Assert.Equal(new[] { "a\r" }, OriginalRulesHelp.Parse("a\r\r\n", "t.txt").Lines);
    }

    [Fact]
    public void ParseFinalTerminatorDoesNotStartANewLine()
    {
        Assert.Equal(new[] { "a", "b" }, OriginalRulesHelp.Parse("a\nb\n", "t.txt").Lines);
        Assert.Equal(new[] { "a", "b" }, OriginalRulesHelp.Parse("a\nb", "t.txt").Lines);
        // A trailing blank line is a real line; the terminator after it starts no further line.
        Assert.Equal(new[] { "a", "" }, OriginalRulesHelp.Parse("a\n\n", "t.txt").Lines);
        Assert.Equal(new[] { "" }, OriginalRulesHelp.Parse("\n", "t.txt").Lines);
        Assert.Empty(OriginalRulesHelp.Parse("", "t.txt").Lines);
    }

    [Fact]
    public void FormatJoinsLinesWithLfAndNoTrailingNewline()
    {
        Assert.Equal("a\n\n~B~1x", RulesHelp.Format(OriginalRulesHelp.Parse("a\n\n~B~1x\n", "t.txt")));
        Assert.Equal("", RulesHelp.Format(OriginalRulesHelp.Parse("", "t.txt")));
        Assert.Equal("only", RulesHelp.Format(OriginalRulesHelp.Parse("only", "t.txt")));
        Assert.Throws<ArgumentNullException>(() => RulesHelp.Format(null!));
        Assert.Throws<ArgumentNullException>(() => OriginalRulesHelp.Parse(null!, "t.txt"));
    }

    [Fact]
    public void GitBlobHashMatchesGitsDefinition()
    {
        Assert.Equal("b6fc4c620b67d95f953a5c1c1230aaab5db5a1b0", OriginalRulesHelp.GitBlobSha1Hex(Encoding.ASCII.GetBytes("hello")));
        Assert.Equal("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391", OriginalRulesHelp.GitBlobSha1Hex([]));
    }

    [Fact]
    public void VerifyRejectsWrongLengthAndSameLengthWrongContent()
    {
        var wrongLength = Assert.Throws<AssetIntegrityException>(() => OriginalRulesHelp.Verify(new byte[10]));
        Assert.Equal(AssetIntegrityFailure.LengthMismatch, wrongLength.Failure);
        Assert.Equal(OriginalRulesHelp.SourcePath, wrongLength.RelativePath);
        var sameLength = Assert.Throws<AssetIntegrityException>(() => OriginalRulesHelp.Verify(new byte[(int)OriginalRulesHelp.Length]));
        Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch, sameLength.Failure);
    }

    [Fact]
    public void LoadRejectsMissingAndWrongFiles()
    {
        var missing = Path.Combine(Path.GetTempPath(), "rt-f371-missing-" + Guid.NewGuid().ToString("N") + ".txt");
        Assert.Equal(AssetIntegrityFailure.Missing, Assert.Throws<AssetIntegrityException>(() => OriginalRulesHelp.Load(missing)).Failure);

        var shortPath = Path.Combine(Path.GetTempPath(), "rt-f371-short-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(shortPath, "not the pinned rules");
        try
        {
            Assert.Equal(AssetIntegrityFailure.LengthMismatch, Assert.Throws<AssetIntegrityException>(() => OriginalRulesHelp.Load(shortPath)).Failure);
        }
        finally { File.Delete(shortPath); }

        var sameLengthPath = Path.Combine(Path.GetTempPath(), "rt-f371-same-length-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllBytes(sameLengthPath, new byte[(int)OriginalRulesHelp.Length]);
        try
        {
            Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch, Assert.Throws<AssetIntegrityException>(() => OriginalRulesHelp.Load(sameLengthPath)).Failure);
        }
        finally { File.Delete(sameLengthPath); }
    }

    [RequiresRogueRulesTxtFact]
    public void ArchivedRulesTxtHasThePinnedProvenanceAndShape()
    {
        var path = RequiresRogueRulesTxtFactAttribute.Path!;
        var bytes = File.ReadAllBytes(path);
        Assert.Equal(13509, bytes.Length);
        Assert.Equal("0c4c237be4b8ebc4cd4747194d5567792c11ff13", OriginalRulesHelp.GitBlobSha1Hex(bytes));
        Assert.Equal("44fb5d385727ddf5ebc97d3780afab32ef45dbd0f6ad4d762c8cc1493a931ea4", AssetIntegrity.Sha256Hex(bytes));

        var doc = OriginalRulesHelp.Load(path);
        Assert.Equal(441, doc.Lines.Count);
        Assert.Equal("", doc.Lines[0]);
        Assert.Equal("~B~1Infantry/Cosmic Rift Rules (last updated: November 3, 2009)", doc.Lines[1]);
        Assert.Equal("", doc.Lines[440]);

        var formatted = RulesHelp.Format(doc);
        // Line 441 is empty, so the join ends with the separator before that final empty line; Format adds no extra terminator.
        Assert.Equal(string.Join("\n", doc.Lines), formatted);
        // Format joins with separators only, so the final empty line needs its terminator restored to re-parse to 441 lines.
        Assert.Equal(doc.Lines, OriginalRulesHelp.Parse(formatted + "\n", "roundtrip.txt").Lines);
    }
}
