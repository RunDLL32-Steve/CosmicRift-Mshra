using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>[Fact] that reports as Skipped (with a reason) when RT_ROGUE_COMMS_TXT is unset or the file does not exist.</summary>
public sealed class RequiresRogueCommsTxtFactAttribute : FactAttribute
{
    public const string EnvVar = "RT_ROGUE_COMMS_TXT";

    public RequiresRogueCommsTxtFactAttribute()
    {
        if (Path == null)
            Skip = $"Archived comms.txt not provided: run scripts/original-assets/fetch_rogue_comms.py <folder outside the repo> and set {EnvVar}. " +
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
/// RT-F370 (help display only). Synthetic parser/formatter tests always run. Oracle tests read the archived comms.txt
/// (InfantryOnline/Zone-Assets 401633b9, git blob 66b8d4fc, 1692 bytes; NOT committed) from RT_ROGUE_COMMS_TXT.
/// No message routing, delivery or server behaviour is tested or implemented here.
/// </summary>
public sealed class OriginalMessagingHelpTests
{
    private static readonly Lazy<OriginalMessagingHelp> Comms =
        new(() => OriginalMessagingHelp.Load(RequiresRogueCommsTxtFactAttribute.Path!));

    private const string Synthetic =
        "COMMUNICATION\n\nCommunication between players\n\nSimple Message\n\n" +
        "Players can send messages to everyone simply by typing his message\n";

    [Fact]
    public void ParsesHeadingsBodiesAndBlankLinesVerbatim()
    {
        var help = OriginalMessagingHelp.Parse(Synthetic, "t.txt");
        Assert.Equal(7, help.LineCount);
        Assert.Equal(new[] { "COMMUNICATION", "Simple Message" }, help.Sections.Select(s => s.Heading));
        Assert.Equal(new[] { 1, 5 }, help.Sections.Select(s => s.LineNumber));
        Assert.Equal(new[] { "", "Communication between players", "" }, help.Sections[0].BodyLines);
        Assert.Equal(new[] { "", "Players can send messages to everyone simply by typing his message" }, help.Sections[1].BodyLines);
        Assert.Equal("t.txt", help.SourceFile);
    }

    [Fact]
    public void AcceptsCrlfAndNoFinalTerminator()
    {
        var help = OriginalMessagingHelp.Parse("COMMUNICATION\r\nbody\r\nSimple Message", "t.txt");
        Assert.Equal(3, help.LineCount);
        Assert.Equal(new[] { "body" }, help.Sections[0].BodyLines);
        Assert.Empty(help.Sections[1].BodyLines);
    }

    [Fact]
    public void OnlyExactHeadingsStartSections()
    {
        var help = OriginalMessagingHelp.Parse(
            "COMMUNICATION\ncommunication\n Simple Message\nSimple Message \nChat channels", "t.txt");
        Assert.Equal(2, help.Sections.Count);
        Assert.Equal(new[] { "communication", " Simple Message", "Simple Message " }, help.Sections[0].BodyLines);
        Assert.Equal("Chat channels", help.Sections[1].Heading);
    }

    [Fact]
    public void PreservesLatin1CharactersAndWhitespaceVerbatim()
    {
        // Bytes 0x91/0x92 as Latin-1 chars (the pinned file's curly quotes/apostrophes), a trailing space-only line.
        var help = OriginalMessagingHelp.Parse("Teammate Message\nA player\u0091s message\n \n", "t.txt");
        Assert.Equal(new[] { "A player\u0091s message", " " }, help.Sections[0].BodyLines);
        Assert.Contains('\u0091', MessagingHelp.Format(help));
    }

    [Fact]
    public void RejectsBodyBeforeFirstHeadingEmptyAndBlankOnly()
    {
        Assert.Throws<OriginalDataException>(() => OriginalMessagingHelp.Parse("stray body\nCOMMUNICATION\n", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalMessagingHelp.Parse("", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalMessagingHelp.Parse("\n\n", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalMessagingHelp.Parse("  \n\t\n", "t.txt"));
    }

    [Fact]
    public void DuplicateHeadingStartsANewSection()
    {
        var help = OriginalMessagingHelp.Parse("COMMUNICATION\n\nFirst\nCOMMUNICATION\n\nSecond\n", "t.txt");
        Assert.Equal(2, help.Sections.Count);
        Assert.Equal("COMMUNICATION", help.Sections[0].Heading);
        Assert.Equal("COMMUNICATION", help.Sections[1].Heading);
        Assert.Equal(new[] { "", "First" }, help.Sections[0].Lines);
        Assert.Equal(new[] { "", "Second" }, help.Sections[1].Lines);
    }

    [Fact]
    public void FormatJoinsHeadingsAndBodyLinesWithLfAndNoTrailingNewline()
    {
        var help = OriginalMessagingHelp.Parse(Synthetic, "t.txt");
        Assert.Equal(Synthetic.TrimEnd('\n'), MessagingHelp.Format(help));
        var crlf = OriginalMessagingHelp.Parse("COMMUNICATION\r\nbody\r\n", "t.txt");
        Assert.Equal("COMMUNICATION\nbody", MessagingHelp.Format(crlf));
        Assert.Throws<ArgumentNullException>(() => MessagingHelp.Format(null!));
        Assert.Throws<ArgumentNullException>(() => OriginalMessagingHelp.Parse(null!, "t.txt"));
    }

    [Fact]
    public void GitBlobHashMatchesGitsDefinition()
    {
        Assert.Equal("b6fc4c620b67d95f953a5c1c1230aaab5db5a1b0", OriginalMessagingHelp.GitBlobSha1Hex(Encoding.ASCII.GetBytes("hello")));
        Assert.Equal("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391", OriginalMessagingHelp.GitBlobSha1Hex([]));
    }

    [Fact]
    public void VerifyRejectsWrongBytesAndMissingFile()
    {
        var wrongLength = Assert.Throws<AssetIntegrityException>(() => OriginalMessagingHelp.Verify(new byte[10]));
        Assert.Equal(AssetIntegrityFailure.LengthMismatch, wrongLength.Failure);
        var sameLength = Assert.Throws<AssetIntegrityException>(() => OriginalMessagingHelp.Verify(new byte[(int)OriginalMessagingHelp.Length]));
        Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch, sameLength.Failure);
        var path = Path.Combine(Path.GetTempPath(), "rt-f370-missing-" + Guid.NewGuid().ToString("N") + ".txt");
        Assert.Equal(AssetIntegrityFailure.Missing, Assert.Throws<AssetIntegrityException>(() => OriginalMessagingHelp.Load(path)).Failure);
    }

    [Fact]
    public void LoadRefusesAFileWithTheWrongContent()
    {
        var path = Path.Combine(Path.GetTempPath(), "rt-f370-bad-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(path, Synthetic);
        try
        {
            Assert.Equal(AssetIntegrityFailure.LengthMismatch,
                Assert.Throws<AssetIntegrityException>(() => OriginalMessagingHelp.Load(path)).Failure);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void PinnedConstantsMatchTheManifest()
    {
        Assert.Equal(1692L, OriginalMessagingHelp.Length);
        Assert.Equal("66b8d4fc47ec43c8112f2e2ce08e7c6da3a9f7e4", OriginalMessagingHelp.GitBlobSha1);
        Assert.Equal("a9cf2b48ff37d8dae0e17ecd356573a36283c8a2b9ccaefbcfe12a089c920747", OriginalMessagingHelp.Sha256);
        Assert.Equal(new[]
        {
            "COMMUNICATION", "Simple Message", "Teammate Message", "Private Message", "QuickBack Message", "Chat channels",
        }, OriginalMessagingHelp.Headings);
    }

    [RequiresRogueCommsTxtFact]
    public void ArchivedCommsTxtHasThePinnedProvenanceAndShape()
    {
        var bytes = File.ReadAllBytes(RequiresRogueCommsTxtFactAttribute.Path!);
        Assert.Equal(1692, bytes.Length);
        Assert.Equal("66b8d4fc47ec43c8112f2e2ce08e7c6da3a9f7e4", OriginalMessagingHelp.GitBlobSha1Hex(bytes));
        Assert.Equal("a9cf2b48ff37d8dae0e17ecd356573a36283c8a2b9ccaefbcfe12a089c920747", AssetIntegrity.Sha256Hex(bytes));
        var help = Comms.Value;
        Assert.Equal(58, help.LineCount);
        Assert.Equal(6, help.Sections.Count);
        Assert.Equal(OriginalMessagingHelp.Headings, help.Sections.Select(s => s.Heading));
        Assert.Equal(new[] { 1, 14, 22, 30, 38, 48 }, help.Sections.Select(s => s.LineNumber));
        Assert.Equal(new[] { 12, 7, 7, 7, 9, 10 }, help.Sections.Select(s => s.BodyLines.Count));
    }

    [RequiresRogueCommsTxtFact]
    public void ArchivedCommsTxtBodyLinesArePinnedVerbatim()
    {
        var help = Comms.Value;
        Assert.Equal("Communication between players", help.Sections[0].BodyLines[4]);
        Assert.Equal("\"Hello everyone in my game arena\" <-- You dont type the \"\" marks.", help.Sections[1].BodyLines[4]);
        // Line 27 starts with byte 0x91 (the teammate prefix), kept as U+0091, not guessed as '?'.
        Assert.Equal("\u0091Hello teammates in my game arena", help.Sections[2].BodyLines[4]);
        // The teammate-prefix example uses byte 0x91, kept as the Latin-1 character U+0091, not guessed.
        Assert.Equal("A Player can send a message only to his teammates by prefixing his message with a \u0091",
            help.Sections[2].BodyLines[1]);
        Assert.Equal(":jeffp: This is a private message sent to Jeffp that only he will see.", help.Sections[3].BodyLines[4]);
        // Line 58 is a single space: preserved, not trimmed to empty.
        Assert.Equal(" ", help.Sections[5].BodyLines[^1]);
        Assert.Contains('\u0092', help.Sections[3].BodyLines[1]); // byte 0x92 in "player?s" / "player?s" examples
        // Format round-trips the parsed document exactly (no trailing newline).
        Assert.Equal(Encoding.Latin1.GetString(File.ReadAllBytes(RequiresRogueCommsTxtFactAttribute.Path!)).TrimEnd('\n'),
            MessagingHelp.Format(help));
    }
}
