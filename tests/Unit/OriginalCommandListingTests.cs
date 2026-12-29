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
        Assert.Equal("                               - gambit,the One Spirit guy.", l.TrailingLines[1].Text);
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
            "                               - gambit,the One Spirit guy."), formatted);
        Assert.False(formatted.EndsWith("\n"));
    }

    [Fact]
    public void RejectsMissingAndDuplicateTitle()
    {
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~4?commands~2~B\n", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1A~2~B\n~B~1B~2~B\n", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalCommandListing.Parse("~B~1A\n~B~4?commands~2~B\n", "t.txt"));
    }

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
    public void GitBlobHashMatchesGitsDefinition()
    {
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
    public void LoadRefusesAFileWithTheWrongContent()
    {
        var path = Path.Combine(Path.GetTempPath(), "rt-f369-bad-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(path, Synthetic);
        try { Assert.Equal(AssetIntegrityFailure.LengthMismatch, Assert.Throws<AssetIntegrityException>(() => OriginalCommandListing.Load(path)).Failure); }
        finally { File.Delete(path); }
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
}
