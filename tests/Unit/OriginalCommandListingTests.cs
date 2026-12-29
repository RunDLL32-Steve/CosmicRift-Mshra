using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>[Fact] that reports as Skipped (with a reason) when RT_ROGUE_INFCMDLST_TXT is unset or the file does not exist.</summary>
public sealed class RequiresRogueInfcmdlstTxtFactAttribute : FactAttribute
{
    public const string EnvVar = "RT_ROGUE_INFCMDLST_TXT";

    public RequiresRogueInfcmdlstTxtFactAttribute()
    {
        if (Path == null)
            Skip = $"Archived infcmdlst.txt not provided: run scripts/original-assets/fetch_rogue_infcmdlst.py <folder outside the repo> and set {EnvVar}. " +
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
/// RT-F369 (help display only). Synthetic parser/formatter/provenance tests always run. Oracle tests read the archived
/// infcmdlst.txt (InfantryOnline/Zone-Assets 401633b9, git blob d644a34e, 11315 bytes; NOT committed) from
/// RT_ROGUE_INFCMDLST_TXT. No listed command is executed here.
/// Blind test 1/4 of PR 197 tests kept in this file (renamed where they duplicated a name).
/// Blind test 2/4 AC05/AC07: trailing Text is trimmed (pinned line 134's 31 leading spaces stay only in RawLine).
/// </summary>
public sealed class OriginalCommandListingTests
{
    private static readonly Lazy<OriginalCommandListing> Listing = new(() => OriginalCommandListing.Load(RequiresRogueInfcmdlstTxtFactAttribute.Path!));

    private const string Synthetic =
        "~B~1The commands explained~2~B\n" +
        "------------------------------\n" +
        "\n" +
        "~B~4?commands~2~B\n" +
        " ~5?accountinfo~2 - Shows all your aliases and their usage.\n" +
        " ~5?buy~2 - Buys something.\n" +
        "~B~4%commands~2~B (used in messages, ex: //i am at enemy -%coord-)\n" +
        " ~5%coord~2 - The current radar coordinate you are at.\n" +
        "~B~4*commands~2~B (used by sys-ops and owners of private arenas)\n" +
        " ~5*warp~2 - Warps.\n" +
        "Updated to match the commands in 1.05.\n" +
        "\n" +
        "                               - ~B~4gambit~B~2,the ~B~4One Spirit~2~B guy.\n";

    [Fact]
    public void ParsesTitleSectionsEntriesAndTrailing()
    {
        var l = OriginalCommandListing.Parse(Synthetic, "t.txt");
        Assert.Equal(13, l.LineCount);
        Assert.Equal("The commands explained", l.Title);
        Assert.Equal(new[] { "?commands", "%commands", "*commands" }, l.Sections.Select(s => s.Title));
        Assert.Equal(new[] { 4, 7, 9 }, l.Sections.Select(s => s.LineNumber));
        Assert.Equal(new[] { "", "(used in messages, ex: //i am at enemy -%coord-)", "(used by sys-ops and owners of private arenas)" },
            l.Sections.Select(s => s.Suffix));
        Assert.Equal("~B~4%commands~2~B (used in messages, ex: //i am at enemy -%coord-)", l.Sections[1].RawLine);
        Assert.Equal(new[] { "?accountinfo", "?buy", "%coord", "*warp" }, l.Entries.Select(e => e.Command));
        Assert.Equal(new[] { 5, 6, 8, 10 }, l.Entries.Select(e => e.LineNumber));
        Assert.Equal(new[] { 0, 0, 1, 2 }, l.Entries.Select(e => e.SectionIndex));
        Assert.Equal("Shows all your aliases and their usage.", l.Entries[0].Description);
        Assert.Equal("?accountinfo", l.Entries[0].RawCommand);
        Assert.Equal("Shows all your aliases and their usage.", l.Entries[0].RawDescription);
        Assert.Equal(" ~5?accountinfo~2 - Shows all your aliases and their usage.", l.Entries[0].RawLine);
        Assert.Equal(2, l.TrailingLines.Count);
        Assert.Equal(11, l.TrailingLines[0].LineNumber);
        Assert.Equal("Updated to match the commands in 1.05.", l.TrailingLines[0].Text);
        Assert.Equal(13, l.TrailingLines[1].LineNumber);
        Assert.Equal("- gambit,the One Spirit guy.", l.TrailingLines[1].Text);
    }

    // Blind-test AC01 (corrected): line 1 blank, 2 title, 3 separator, 4 blank, 5 first section.
    [Fact]
    public void ParsesTitleSeparatorSectionsEntriesAndTrailingWithLeadingBlank()
    {
        var l = OriginalCommandListing.Parse(
            "\n~B~1The commands explained~2~B\n-----\n\n~B~4?commands~2~B\n ~5?accountinfo~2 - Shows all your aliases and their usage.\n~B~4%commands~2~B (used in messages, ex: //i am at enemy -%coord-)\n ~5%coord~2 - The current radar coordinate you are at.\nUpdated to match the commands in 1.05.\n", "t.txt");
        Assert.Equal("The commands explained", l.Title);
        Assert.Equal(9, l.LineCount);
        Assert.Equal(2, l.Sections.Count);
        Assert.Equal(5, l.Sections[0].LineNumber);
        Assert.Equal("~B~4?commands~2~B", l.Sections[0].RawLine);
        Assert.Equal("?commands", l.Sections[0].Title);
        Assert.Equal("", l.Sections[0].Suffix);
        Assert.Equal(7, l.Sections[1].LineNumber);
        Assert.Equal("~B~4%commands~2~B (used in messages, ex: //i am at enemy -%coord-)", l.Sections[1].RawLine);
        Assert.Equal("%commands", l.Sections[1].Title);
        Assert.Equal("(used in messages, ex: //i am at enemy -%coord-)", l.Sections[1].Suffix);
        Assert.Equal(2, l.Entries.Count);
        Assert.Equal(6, l.Entries[0].LineNumber);
        Assert.Equal(0, l.Entries[0].SectionIndex);
        Assert.Equal("?accountinfo", l.Entries[0].Command);
        Assert.Equal("Shows all your aliases and their usage.", l.Entries[0].Description);
        Assert.Equal(8, l.Entries[1].LineNumber);
        Assert.Equal(1, l.Entries[1].SectionIndex);
        Assert.Equal("%coord", l.Entries[1].Command);
        Assert.Equal("The current radar coordinate you are at.", l.Entries[1].Description);
        Assert.Single(l.TrailingLines);
        Assert.Equal(9, l.TrailingLines[0].LineNumber);
        Assert.Equal("Updated to match the commands in 1.05.", l.TrailingLines[0].Text);
    }

    [Fact]
    public void ParseDoesNotCheckProvenance()
    {
        var l = OriginalCommandListing.Parse("~B~1The commands explained~2~B\n\n~B~4?commands~2~B\n ~5?buy~2 - Buy things.\n", "t.txt");
        Assert.Equal("The commands explained", l.Title);
        Assert.Single(l.Sections);
        Assert.Single(l.Entries);
    }

    [Fact]
    public void AcceptsCrlfAndNoFinalTerminator()
    {
        var l = OriginalCommandListing.Parse("~B~1T~2~B\r\n~B~4?commands~2~B\r\n ~5?x~2 - Does x.", "t.txt");
        Assert.Equal(3, l.LineCount);
        Assert.Equal("?x", l.Entries[0].Command);
        Assert.Empty(l.TrailingLines);
    }

    [Fact]
    public void AcceptsCrlfLeadingBlankSeparatorAndNoFinalTerminator()
    {
        var l = OriginalCommandListing.Parse("\r\n~B~1T~2~B\r\n---\r\n~B~4?commands~2~B\r\n ~5?buy~2 - Buy things.", "t.txt");
        Assert.Equal("T", l.Title);
        Assert.Equal(5, l.LineCount);
        Assert.Single(l.Sections);
        Assert.Single(l.Entries);
    }

    [Fact]
    public void FormatRendersTitleHeadersEntriesAndTrailing()
    {
        var formatted = CommandListingHelp.Format(OriginalCommandListing.Parse(Synthetic, "t.txt"));
        Assert.Equal(string.Join("\n",
            "The commands explained",
            "?commands",
            "?accountinfo - Shows all your aliases and their usage.",
            "?buy - Buys something.",
            "%commands (used in messages, ex: //i am at enemy -%coord-)",
            "%coord - The current radar coordinate you are at.",
            "*commands (used by sys-ops and owners of private arenas)",
            "*warp - Warps.",
            "Updated to match the commands in 1.05.",
            "- gambit,the One Spirit guy."), formatted);
        Assert.False(formatted.EndsWith("\n"));
    }

    [Fact]
    public void FormatsTitleSectionsEntriesAndTrailing()
    {
        var l = OriginalCommandListing.Parse("~B~1The commands explained~2~B\n~B~4?commands~2~B\n ~5?buy~2 - Buy things.\n~B~4%commands~2~B (used in messages)\n ~5%coord~2 - The current radar coordinate you are at.\nFooter text.\n", "t.txt");
        Assert.Equal("The commands explained\n?commands\n?buy - Buy things.\n%commands (used in messages)\n%coord - The current radar coordinate you are at.\nFooter text.", CommandListingHelp.Format(l));
    }

    [Fact]
    public void RejectsMissingAndDuplicateTitle()
    {
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~4?commands~2~B\n", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1A~2~B\n~B~1B~2~B\n", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1A\n~B~4?commands~2~B\n", "t.txt"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\n")]
    public void RejectsEmptyInput(string input) => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse(input, "t.txt"));

    [Fact]
    public void RejectsMissingTitle() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~4?commands~2~B\n ~5?buy~2 - Buy things.\n", "t.txt"));

    [Fact]
    public void RejectsSecondTitle() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 - Buy things.\n~B~1Another title~2~B\n", "t.txt"));

    [Fact]
    public void RejectsSectionHeaderWithoutClosing() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands\n ~5?buy~2 - Buy things.\n", "t.txt"));

    [Fact]
    public void RejectsEntryBeforeAnySection() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n ~5?buy~2 - Buy things.\n", "t.txt"));

    [Fact]
    public void RejectsEntryWithoutDelimiter() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 Buy things.\n", "t.txt"));

    [Fact]
    public void RejectsEmptyCommand() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5~2 - Buy things.\n", "t.txt"));

    [Fact]
    public void RejectsEmptyDescription() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 -   \n", "t.txt"));

    [Fact]
    public void RejectsUnclassifiableLineBeforeFirstEntry() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\njunk line\n ~5?buy~2 - Buy things.\n", "t.txt"));

    [Fact]
    public void RejectsEntryAfterTrailingPart() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 - Buy things.\nFooter text.\n\n ~5?sell~2 - Sell things.\n", "t.txt"));

    [Fact]
    public void RejectsHeaderAfterTrailingPart() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 - Buy things.\nFooter text.\n~B~4*commands~2~B\n", "t.txt"));

    [Fact]
    public void RejectsMixedValidThenInvalidEntryWithNoPartialResult() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 - Buy things.\n ~5?sell~2 Sell things.\n", "t.txt"));

    [Fact]
    public void RejectsDanglingTildeInDescription() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 - Buy things ~\n", "t.txt"));

    // Blind-test AC27 (corrected): input actually contains "~ " inside the section title.
    [Fact]
    public void RejectsTildeSpaceInSectionTitle() => Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?~ commands~2~B\n", "t.txt"));

    [Fact]
    public void RejectsUnclassifiableAndMalformedLines()
    {
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n ~5?x~2 - Does x.\n", "t.txt")); // entry before section
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\njunk\n", "t.txt")); // junk before trailing
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?x - Does x.\n", "t.txt")); // no delimiter
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5~2 - Does x.\n", "t.txt")); // empty command
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?x~2 - \n", "t.txt")); // empty description
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?x~2 - Does ~ x.\n", "t.txt")); // dangling '~'
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands\n", "t.txt")); // header without closing
    }

    [Fact]
    public void RejectsHeaderOrEntryAfterTrailingStart()
    {
        const string head = "~B~1T~2~B\n~B~4?commands~2~B\n ~5?x~2 - Does x.\nfooter\n";
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse(head + "~B~4%commands~2~B\n", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse(head + " ~5?y~2 - Does y.\n", "t.txt"));
        // Further trailing lines after the first are fine.
        var l = OriginalCommandListing.Parse(head + "second footer line\n", "t.txt");
        Assert.Equal(new[] { "footer", "second footer line" }, l.TrailingLines.Select(t => t.Text));
    }

    [Fact]
    public void StripsColourCodesButPreservesRawEntryFields()
    {
        var l = OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 - ~1Buy~2 things.\n", "t.txt");
        var e = Assert.Single(l.Entries);
        Assert.Equal("?buy", e.Command);
        Assert.Equal("?buy", e.RawCommand);
        Assert.Equal("Buy things.", e.Description);
        Assert.Equal("~1Buy~2 things.", e.RawDescription);
        Assert.Equal(" ~5?buy~2 - ~1Buy~2 things.", e.RawLine);
    }

    [Fact]
    public void SplitsEntryOnFirstDelimiterOnly()
    {
        var l = OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?go <arena>~2 - Moves - now.\n", "t.txt");
        var e = Assert.Single(l.Entries);
        Assert.Equal("?go <arena>", e.Command);
        Assert.Equal("Moves - now.", e.Description);
    }

    [Fact]
    public void ExtractsSectionSuffixAfterFirstClosingCode()
    {
        var l = OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B   \n~B~4%commands~2~B (see ~1note~2)\n ~5%coord~2 - The current radar coordinate you are at.\n", "t.txt");
        Assert.Equal("?commands", l.Sections[0].Title);
        Assert.Equal("", l.Sections[0].Suffix);
        Assert.Equal("%commands", l.Sections[1].Title);
        Assert.Equal("(see note)", l.Sections[1].Suffix);
        Assert.Empty(l.TrailingLines);
    }

    [Fact]
    public void PreservesDuplicateCommandsInFileOrder()
    {
        var l = OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 - Buy things.\n ~5?buy~2 - Buy more things.\n", "t.txt");
        Assert.Equal(new[] { "?buy", "?buy" }, l.Entries.Select(e => e.Command));
        Assert.Equal(new[] { "Buy things.", "Buy more things." }, l.Entries.Select(e => e.Description));
    }

    [Fact]
    public void AllowsSectionWithNoEntries()
    {
        var l = OriginalCommandListing.Parse("~B~1T~2~B\n~B~4?commands~2~B\n", "t.txt");
        Assert.Single(l.Sections);
        Assert.Empty(l.Entries);
        Assert.Equal("T\n?commands", CommandListingHelp.Format(l));
    }

    [Fact]
    public void ParseAndFormatArePureAndRepeatable()
    {
        const string text = "~B~1T~2~B\n~B~4?commands~2~B\n ~5?buy~2 - Buy things.\n";
        var first = OriginalCommandListing.Parse(text, "t.txt");
        var second = OriginalCommandListing.Parse(text, "t.txt");
        Assert.Equal(first.Title, second.Title);
        Assert.Equal(first.Sections.Count, second.Sections.Count);
        Assert.Equal(first.Entries.Count, second.Entries.Count);
        Assert.Equal(CommandListingHelp.Format(first), CommandListingHelp.Format(second));
    }

    [Fact]
    public void GitBlobHashMatchesGitsDefinition()
    {
        Assert.Equal("b6fc4c620b67d95f953a5c1c1230aaab5db5a1b0", OriginalCommandListing.GitBlobSha1Hex(Encoding.ASCII.GetBytes("hello")));
        Assert.Equal("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391", OriginalCommandListing.GitBlobSha1Hex([]));
    }

    [Fact]
    public void PinnedConstantsAndGitBlobHashDefinition()
    {
        Assert.Equal(11315L, OriginalCommandListing.Length);
        Assert.Equal("d644a34e08d6a3238e03eceedd8a36d3409d4f7e", OriginalCommandListing.GitBlobSha1);
        Assert.Equal("d9202b00d892c097ee4019bbbae9cb24cb999d622cba8156b3cbe11b688208a1", OriginalCommandListing.Sha256);
        Assert.Equal("401633b9b6829d9e5ae56b76a2563b1b95bbe4b9", OriginalCommandListing.SourceCommit);
        Assert.Equal("Incompatible Zone Archives/SilentClientCrash/rogue/infcmdlst.txt", OriginalCommandListing.SourcePath);
        Assert.Equal("b6fc4c620b67d95f953a5c1c1230aaab5db5a1b0", OriginalCommandListing.GitBlobSha1Hex(Encoding.ASCII.GetBytes("hello")));
        Assert.Equal("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391", OriginalCommandListing.GitBlobSha1Hex([]));
    }

    [Fact]
    public void VerifyRejectsWrongBytesAndMissingFile()
    {
        var wrongLength = Assert.Throws<AssetIntegrityException>(() => OriginalCommandListing.Verify(new byte[10]));
        Assert.Equal(AssetIntegrityFailure.LengthMismatch, wrongLength.Failure);
        var sameLength = Assert.Throws<AssetIntegrityException>(() => OriginalCommandListing.Verify(new byte[(int)OriginalCommandListing.Length]));
        Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch, sameLength.Failure);
        var path = Path.Combine(Path.GetTempPath(), "rt-f369-missing-" + Guid.NewGuid().ToString("N") + ".txt");
        Assert.Equal(AssetIntegrityFailure.Missing, Assert.Throws<AssetIntegrityException>(() => OriginalCommandListing.Load(path)).Failure);
    }

    [Fact]
    public void VerifyRejectsWrongLength()
    {
        var input = new byte[10];
        var ex = Assert.Throws<AssetIntegrityException>(() => OriginalCommandListing.Verify(input));
        Assert.Equal(AssetIntegrityFailure.LengthMismatch, ex.Failure);
        Assert.Equal("11315", ex.Expected);
        Assert.Equal("10", ex.Actual);
        Assert.All(input, b => Assert.Equal((byte)0, b));
    }

    [Fact]
    public void VerifyRejectsSameLengthWrongBytesByBlob()
    {
        var ex = Assert.Throws<AssetIntegrityException>(() => OriginalCommandListing.Verify(new byte[11315]));
        Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch, ex.Failure);
    }

    [Fact]
    public void LoadRejectsMissingFile()
    {
        var path = Path.Combine(Path.GetTempPath(), "rt-f369-missing-" + Guid.NewGuid().ToString("N") + ".txt");
        Assert.Equal(AssetIntegrityFailure.Missing, Assert.Throws<AssetIntegrityException>(() => OriginalCommandListing.Load(path)).Failure);
    }

    [Fact]
    public void LoadRefusesAFileWithTheWrongContent()
    {
        var path = Path.Combine(Path.GetTempPath(), "rt-f369-bad-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(path, Synthetic);
        try { Assert.Equal(AssetIntegrityFailure.LengthMismatch, Assert.Throws<AssetIntegrityException>(() => OriginalCommandListing.Load(path)).Failure); }
        finally { File.Delete(path); }
    }

    [Fact]
    public void LoadRefusesWrongContentFile()
    {
        var path = Path.Combine(Path.GetTempPath(), "rt-f369-bad-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(path, "~B~1The commands explained~2~B\n\n~B~4?commands~2~B\n ~5?buy~2 - Buy things.\n");
        try
        {
            Assert.Equal(AssetIntegrityFailure.LengthMismatch, Assert.Throws<AssetIntegrityException>(() => OriginalCommandListing.Load(path)).Failure);
            Assert.True(File.Exists(path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void PinnedOracleTestsSkipWhenEnvVarUnset()
    {
        // The gate attribute sets Skip (naming the env var and fetch script) exactly when
        // Path is null, and leaves Skip null when a pinned file is supplied.
        if (RequiresRogueInfcmdlstTxtFactAttribute.Path == null)
        {
            var attr = new RequiresRogueInfcmdlstTxtFactAttribute();
            Assert.NotNull(attr.Skip);
            Assert.Contains("RT_ROGUE_INFCMDLST_TXT", attr.Skip);
            Assert.Contains("fetch_rogue_infcmdlst.py", attr.Skip);
        }
        else
        {
            Assert.Null(new RequiresRogueInfcmdlstTxtFactAttribute().Skip);
        }
    }

    [RequiresRogueInfcmdlstTxtFact]
    public void ArchivedInfcmdlstHasThePinnedProvenanceAndShape()
    {
        var bytes = File.ReadAllBytes(RequiresRogueInfcmdlstTxtFactAttribute.Path!);
        Assert.Equal(11315, bytes.Length);
        Assert.Equal("d644a34e08d6a3238e03eceedd8a36d3409d4f7e", OriginalCommandListing.GitBlobSha1Hex(bytes));
        Assert.Equal("d9202b00d892c097ee4019bbbae9cb24cb999d622cba8156b3cbe11b688208a1", AssetIntegrity.Sha256Hex(bytes));
        var l = Listing.Value;
        Assert.Equal(134, l.LineCount);
        Assert.Equal("The commands explained", l.Title);
        Assert.Equal(new[] { 4, 79, 92 }, l.Sections.Select(s => s.LineNumber));
        Assert.Equal(new[] { "?commands", "%commands", "*commands" }, l.Sections.Select(s => s.Title));
        Assert.Equal("", l.Sections[0].Suffix);
        Assert.Equal("(used in messages, ex: //i am at enemy -%coord-)", l.Sections[1].Suffix);
        Assert.Equal("(used by sys-ops and owners of private arenas)", l.Sections[2].Suffix);
        Assert.Equal(120, l.Entries.Count);
        Assert.Equal(new[] { 72, 10, 38 }, Enumerable.Range(0, 3).Select(i => l.EntriesIn(i).Count));
        Assert.Equal("?accountinfo", l.Entries[0].Command);
        Assert.Equal("?arena", l.Entries[1].Command);
        Assert.Equal("?buy", l.Entries[6].Command);
        Assert.Equal("*kill <time>,<reason>", l.Entries[82].Command);
        Assert.Equal("*warp", l.Entries[88].Command);
        Assert.Equal("*permitlist", l.Entries[^1].Command);
        Assert.Equal(2, l.TrailingLines.Count);
        Assert.Equal(132, l.TrailingLines[0].LineNumber);
        Assert.Equal("Updated to match the commands in 1.05.", l.TrailingLines[0].Text);
        Assert.Equal(134, l.TrailingLines[1].LineNumber);
    }

    [RequiresRogueInfcmdlstTxtFact]
    public void ArchivedFormatStartsWithTitleAndSections()
    {
        var formatted = CommandListingHelp.Format(Listing.Value);
        var lines = formatted.Split('\n');
        Assert.Equal(1 + 3 + 120 + 2, lines.Length);
        Assert.Equal("The commands explained", lines[0]);
        Assert.Equal("?commands", lines[1]);
        Assert.Equal("?accountinfo - Shows all your aliases and their usage.", lines[2]);
        Assert.Equal("%commands (used in messages, ex: //i am at enemy -%coord-)", lines[74]);
        Assert.Equal("*commands (used by sys-ops and owners of private arenas)", lines[85]);
        Assert.Equal("Updated to match the commands in 1.05.", lines[^2]);
        Assert.False(formatted.EndsWith("\n"));
    }

    [RequiresRogueInfcmdlstTxtFact]
    public void PinnedInfCmdLstHasPinnedShape()
    {
        var l = Listing.Value;
        Assert.Equal(134, l.LineCount);
        Assert.Equal("The commands explained", l.Title);
        Assert.Equal(new[] { 4, 79, 92 }, l.Sections.Select(s => s.LineNumber));
        Assert.Equal(new[] { "?commands", "%commands", "*commands" }, l.Sections.Select(s => s.Title));
        Assert.Equal(new[] { "", "(used in messages, ex: //i am at enemy -%coord-)", "(used by sys-ops and owners of private arenas)" }, l.Sections.Select(s => s.Suffix));
        Assert.Equal(120, l.Entries.Count);
        Assert.Equal(new[] { 72, 10, 38 }, Enumerable.Range(0, 3).Select(i => l.EntriesIn(i).Count));
        Assert.Equal(new[] { 132, 134 }, l.TrailingLines.Select(t => t.LineNumber));
    }

    [RequiresRogueInfcmdlstTxtFact]
    public void PinnedFirstLastAndArgumentEntriesArePinned()
    {
        var l = Listing.Value;
        var first = Assert.Single(l.Entries, e => e.LineNumber == 6);
        Assert.Equal("?accountinfo", first.Command);
        Assert.Equal("Shows all your aliases and their usage.", first.Description);
        Assert.Equal(" ~5?accountinfo~2 - Shows all your aliases and their usage.", first.RawLine);
        var go = Assert.Single(l.Entries, e => e.LineNumber == 22);
        Assert.Equal("?go <arena>", go.Command);
        Assert.Equal("Moves you to <or creates> an arena named <arena>, use #<arena> to make an private (invisible) arena.", go.Description);
        var kill = Assert.Single(l.Entries, e => e.LineNumber == 94);
        Assert.Equal("*kill <time>,<reason>", kill.Command);
        var last = l.Entries[^1];
        Assert.Equal(131, last.LineNumber);
        Assert.Equal("*permitlist", last.Command);
        Assert.Equal("Displays a list of all the players in the permission list.", last.Description);
    }

    // Blind test 2/4 AC05: pinned line 134's leading whitespace is trimmed from Text; RawLine keeps it.
    [RequiresRogueInfcmdlstTxtFact]
    public void PinnedTrailingSignatureIsStrippedButRawPreserved()
    {
        var l = Listing.Value;
        Assert.Equal(132, l.TrailingLines[0].LineNumber);
        Assert.Equal("Updated to match the commands in 1.05.", l.TrailingLines[0].Text);
        Assert.Equal(134, l.TrailingLines[1].LineNumber);
        Assert.Equal("- gambit,the One Spirit guy.", l.TrailingLines[1].Text);
        Assert.Contains("~B~4gambit~B~2", l.TrailingLines[1].RawLine);
        Assert.Contains("~B~4One Spirit~2~B", l.TrailingLines[1].RawLine);
        Assert.NotEqual(l.TrailingLines[1].Text, l.TrailingLines[1].RawLine);
    }

    // Blind test 2/4 AC07: formatted last line is the trimmed trailing text.
    [RequiresRogueInfcmdlstTxtFact]
    public void FormatsPinnedFileWith126Lines()
    {
        var text = CommandListingHelp.Format(Listing.Value);
        var lines = text.Split('\n');
        Assert.Equal(126, lines.Length);
        Assert.Equal("The commands explained", lines[0]);
        Assert.Equal("?commands", lines[1]);
        Assert.Equal("?accountinfo - Shows all your aliases and their usage.", lines[2]);
        Assert.Equal("Updated to match the commands in 1.05.", lines[^2]);
        Assert.Equal("- gambit,the One Spirit guy.", lines[^1]);
        Assert.False(text.EndsWith('\n'));
    }

    // Blind test 2/4 supplementary: the local reference copy, when present, loads through
    // Load (hash-verified) and its trailing text is trimmed, without relying on the env var.
    [Fact]
    public void LocalReferenceCopyLoadsAndTrailingTextIsStripped()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        string? found = null;
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, ".tools", "compatibility", "references", "rogue-original-help", "infcmdlst.txt");
            if (File.Exists(candidate)) { found = candidate; break; }
            dir = dir.Parent;
        }
        if (found == null) return; // Ignored .tools reference copy is not always present.
        var l = OriginalCommandListing.Load(found);
        Assert.Equal(134, l.LineCount);
        Assert.Equal(120, l.Entries.Count);
        Assert.Equal("- gambit,the One Spirit guy.", l.TrailingLines[1].Text);
        var lines = CommandListingHelp.Format(l).Split('\n');
        Assert.Equal(126, lines.Length);
        Assert.Equal("- gambit,the One Spirit guy.", lines[^1]);
    }
}
