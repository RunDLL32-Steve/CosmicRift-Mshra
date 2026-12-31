using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>[Fact] that reports as Skipped (with a reason) when RT_ROGUE_MODS_TXT is unset or the file does not exist.</summary>
public sealed class RequiresRogueModsTxtFactAttribute : FactAttribute
{
    public const string EnvVar = "RT_ROGUE_MODS_TXT";

    public RequiresRogueModsTxtFactAttribute()
    {
        if (Path == null)
            Skip = $"Archived mods.txt not provided: set {EnvVar} to a caller-supplied copy outside the repo. " +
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
/// RT-F372. Synthetic parser/provenance tests always run. Oracle tests read the archived mods.txt
/// (InfantryOnline/Zone-Assets 401633b9, git blob 95680c2f, 2942 bytes; NOT committed) from
/// RT_ROGUE_MODS_TXT. The roster is historical (June 21, 2010); nothing here treats it as current.
/// </summary>
public sealed class OriginalModeratorsHelpTests
{
    private const string Synthetic =
        "\n~B~0~PList of Head Moderators, Super Moderators, Moderators, and Trainee Moderators \r\n" +
        "as of June 21, 2010~B~2\n\nTrailing space kept: \n";

    [Fact]
    public void ParsePreservesRawLinesColourCodesBlankLinesAndTrailingSpaces()
    {
        var doc = OriginalModeratorsHelp.Parse(Synthetic, "t.txt");
        Assert.Equal(5, doc.Lines.Count);
        Assert.Equal("", doc.Lines[0]);
        Assert.Equal("~B~0~PList of Head Moderators, Super Moderators, Moderators, and Trainee Moderators ", doc.Lines[1]);
        Assert.Equal("as of June 21, 2010~B~2", doc.Lines[2]);
        Assert.Equal("", doc.Lines[3]);
        Assert.Equal("Trailing space kept: ", doc.Lines[4]);
        Assert.Equal("t.txt", doc.SourceFile);
    }

    [Fact]
    public void ParseStripsOneTrailingCarriageReturnOnly()
    {
        var doc = OriginalModeratorsHelp.Parse("a\r\nb\r\r\nc", "t.txt");
        Assert.Equal(new[] { "a", "b\r", "c" }, doc.Lines);
    }

    [Fact]
    public void ParseDropsOnlyTheSingleFinalTerminatorSegment()
    {
        Assert.Equal(new[] { "a" }, OriginalModeratorsHelp.Parse("a\n", "t.txt").Lines);
        Assert.Equal(new[] { "a", "" }, OriginalModeratorsHelp.Parse("a\n\n", "t.txt").Lines);
        Assert.Equal(new[] { "a", "b" }, OriginalModeratorsHelp.Parse("a\nb", "t.txt").Lines);
        Assert.Equal(new[] { "" }, OriginalModeratorsHelp.Parse("\n", "t.txt").Lines);
        Assert.Equal(new[] { "" }, OriginalModeratorsHelp.Parse("", "t.txt").Lines);
    }

    [Fact]
    public void FormatJoinsLinesWithLfInOrder()
    {
        var doc = OriginalModeratorsHelp.Parse(Synthetic, "t.txt");
        Assert.Equal(string.Join("\n", doc.Lines), ModeratorsHelp.Format(doc));
        Assert.Equal("a\nb", ModeratorsHelp.Format(OriginalModeratorsHelp.Parse("a\nb\n", "t.txt")));
        Assert.Equal("", ModeratorsHelp.Format(OriginalModeratorsHelp.Parse("", "t.txt")));
    }

    [Fact]
    public void ParseReturnsIndependentSnapshots()
    {
        var first = OriginalModeratorsHelp.Parse("a\nb\n", "t.txt");
        var second = OriginalModeratorsHelp.Parse("a\nb\n", "t.txt");
        Assert.NotSame(first, second);
        Assert.NotSame(first.Lines, second.Lines);
        Assert.Equal(first.Lines, second.Lines);
    }

    [Fact]
    public void GitBlobHashMatchesGitsDefinition()
    {
        Assert.Equal("b6fc4c620b67d95f953a5c1c1230aaab5db5a1b0", OriginalModeratorsHelp.GitBlobSha1Hex(Encoding.ASCII.GetBytes("hello")));
        Assert.Equal("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391", OriginalModeratorsHelp.GitBlobSha1Hex([]));
    }

    [Fact]
    public void VerifyRejectsWrongLengthAndSameLengthWrongBytes()
    {
        var wrongLength = Assert.Throws<AssetIntegrityException>(() => OriginalModeratorsHelp.Verify(new byte[10]));
        Assert.Equal(AssetIntegrityFailure.LengthMismatch, wrongLength.Failure);
        var sameLength = Assert.Throws<AssetIntegrityException>(() => OriginalModeratorsHelp.Verify(new byte[(int)OriginalModeratorsHelp.Length]));
        Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch, sameLength.Failure);
    }

    [Fact]
    public void LoadRejectsMissingAndWrongContentFiles()
    {
        var missing = Path.Combine(Path.GetTempPath(), "rt-f372-missing-" + Guid.NewGuid().ToString("N") + ".txt");
        Assert.Equal(AssetIntegrityFailure.Missing, Assert.Throws<AssetIntegrityException>(() => OriginalModeratorsHelp.Load(missing)).Failure);

        var wrongLength = Path.Combine(Path.GetTempPath(), "rt-f372-bad-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(wrongLength, Synthetic);
        try
        {
            Assert.Equal(AssetIntegrityFailure.LengthMismatch, Assert.Throws<AssetIntegrityException>(() => OriginalModeratorsHelp.Load(wrongLength)).Failure);
        }
        finally { File.Delete(wrongLength); }

        var sameLength = Path.Combine(Path.GetTempPath(), "rt-f372-same-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllBytes(sameLength, new byte[(int)OriginalModeratorsHelp.Length]);
        try
        {
            Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch, Assert.Throws<AssetIntegrityException>(() => OriginalModeratorsHelp.Load(sameLength)).Failure);
        }
        finally { File.Delete(sameLength); }
    }

    [RequiresRogueModsTxtFact]
    public void ArchivedModsTxtHasThePinnedProvenanceAndShape()
    {
        var bytes = File.ReadAllBytes(RequiresRogueModsTxtFactAttribute.Path!);
        Assert.Equal(2942, bytes.Length);
        Assert.Equal("95680c2f4eabc01dac6189b69fdda97ebf46fa7c", OriginalModeratorsHelp.GitBlobSha1Hex(bytes));
        Assert.Equal("669f7b3d53ec6fe6979c2e6f16fff5025b02f64e3cea355926855c4141f2d1fd", AssetIntegrity.Sha256Hex(bytes));

        var doc = OriginalModeratorsHelp.Load(RequiresRogueModsTxtFactAttribute.Path!);
        Assert.Equal(90, doc.Lines.Count);
        Assert.Equal("", doc.Lines[0]);
        Assert.StartsWith("~B~0~PList of Head Moderators", doc.Lines[1]);
        Assert.Equal("as of June 21, 2010~B~2", doc.Lines[2]);
        Assert.Equal(doc.Lines[1], ModeratorsHelp.Format(doc).Split('\n')[1]);
    }

    [RequiresRogueModsTxtFact]
    public void LoadRejectsAMutatedCopyOfThePinnedFile()
    {
        var bytes = File.ReadAllBytes(RequiresRogueModsTxtFactAttribute.Path!);
        bytes[0] ^= 0xFF; // same length, different bytes: the git blob check must fire first
        var path = Path.Combine(Path.GetTempPath(), "rt-f372-mutated-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllBytes(path, bytes);
        try
        {
            Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch,
                Assert.Throws<AssetIntegrityException>(() => OriginalModeratorsHelp.Load(path)).Failure);
        }
        finally { File.Delete(path); }
    }
}
