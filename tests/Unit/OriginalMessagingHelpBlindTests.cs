using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Independent blind tests for RT-F370 (PR 198), written from the H try specification only (AC01-AC17,
/// plus one extra gated Load-independence test). Class renamed from the blind copy's
/// <c>OriginalMessagingHelpTests</c> to avoid colliding with the author's test class of the same name;
/// method names and assertions are unchanged. Reuses the author's <see cref="RequiresRogueCommsTxtFactAttribute"/>.
/// </summary>
public sealed class OriginalMessagingHelpBlindTests
{
    private static string TempFile(string name, byte[] bytes)
    {
        var path = Path.Combine(Path.GetTempPath(), name + "-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllBytes(path, bytes);
        return path;
    }

    [Fact]
    public void ParsesSectionsInOrderWithBlankLinesPreserved()
    {
        // H AC01 input. The input has 7 lines (heading, blank, body, blank, heading, blank, body);
        // the H text said LineCount=6, which does not match its own input, so the actual count 7 is asserted.
        var doc = OriginalMessagingHelp.Parse(
            "COMMUNICATION\n\nCommunication between players\n\nSimple Message\n\nPlayers can send messages to everyone simply by typing his message\n",
            "t.txt");
        Assert.Equal(7, doc.LineCount);
        Assert.Equal(new[] { "COMMUNICATION", "Simple Message" }, doc.Sections.Select(s => s.Heading));
        Assert.Equal(new[] { "", "Communication between players", "" }, doc.Sections[0].Lines);
        Assert.Equal(new[] { "", "Players can send messages to everyone simply by typing his message" }, doc.Sections[1].Lines);
    }

    [Fact]
    public void ParseDoesNotCheckProvenance()
    {
        var doc = OriginalMessagingHelp.Parse("COMMUNICATION\n\nBody\n", "t.txt");
        Assert.Single(doc.Sections);
        Assert.Equal("COMMUNICATION", doc.Sections[0].Heading);
        Assert.Equal(new[] { "", "Body" }, doc.Sections[0].Lines);
    }

    [Fact]
    public void PreservesLatin1CharactersVerbatim()
    {
        var doc = OriginalMessagingHelp.Parse(
            "Teammate Message\n\nA Player can send a message with a \u00ff\u0080 prefix\n", "t.txt");
        var line = doc.Sections[0].Lines[1];
        Assert.Contains('\u00ff', line);
        Assert.Contains('\u0080', line);
        Assert.DoesNotContain('\ufffd', line);
        var formatted = MessagingHelp.Format(doc);
        Assert.Contains('\u00ff', formatted);
        Assert.Contains('\u0080', formatted);
        Assert.DoesNotContain('\ufffd', formatted);
    }

    [Fact]
    public void AcceptsCrlfAndNoFinalTerminator()
    {
        var doc = OriginalMessagingHelp.Parse("COMMUNICATION\r\nBody line", "t.txt");
        Assert.Equal(2, doc.LineCount);
        Assert.Equal(new[] { "Body line" }, doc.Sections[0].Lines);
        Assert.DoesNotContain('\r', doc.Sections[0].Lines[0]);
    }

    [Fact]
    public void RejectsBodyBeforeFirstHeading()
    {
        Assert.Throws<OriginalDataException>(() =>
            OriginalMessagingHelp.Parse("stray body line\nCOMMUNICATION\n\nBody\n", "t.txt"));
    }

    [Fact]
    public void RejectsEmptyOrBlankOnlyText()
    {
        Assert.Throws<OriginalDataException>(() => OriginalMessagingHelp.Parse("", "t.txt"));
        Assert.Throws<OriginalDataException>(() => OriginalMessagingHelp.Parse("\n\n", "t.txt"));
    }

    [Fact]
    public void OnlyExactKnownHeadingsStartSections()
    {
        var doc = OriginalMessagingHelp.Parse(
            "COMMUNICATION\n\nchat channels\nCOMMUNICATION \n\nBody\n", "t.txt");
        Assert.Single(doc.Sections);
        Assert.Equal("COMMUNICATION", doc.Sections[0].Heading);
        Assert.Equal(new[] { "", "chat channels", "COMMUNICATION ", "", "Body" }, doc.Sections[0].Lines);
    }

    [Fact]
    public void DuplicateHeadingStartsANewSection()
    {
        var doc = OriginalMessagingHelp.Parse(
            "COMMUNICATION\n\nFirst\nCOMMUNICATION\n\nSecond\n", "t.txt");
        Assert.Equal(2, doc.Sections.Count);
        Assert.Equal("COMMUNICATION", doc.Sections[0].Heading);
        Assert.Equal("COMMUNICATION", doc.Sections[1].Heading);
        Assert.Equal(new[] { "", "First" }, doc.Sections[0].Lines);
        Assert.Equal(new[] { "", "Second" }, doc.Sections[1].Lines);
    }

    [Fact]
    public void FormatPrintsHeadingsAndBodyInOrder()
    {
        var doc = OriginalMessagingHelp.Parse(
            "COMMUNICATION\n\nBody one\n\nSimple Message\n\nBody two\n", "t.txt");
        Assert.Equal(
            "COMMUNICATION\n\nBody one\n\nSimple Message\n\nBody two",
            MessagingHelp.Format(doc));
    }

    [Fact]
    public void LoadRejectsMissingFile()
    {
        var path = Path.Combine(Path.GetTempPath(), "rt-f370-missing-" + Guid.NewGuid().ToString("N") + ".txt");
        var ex = Assert.Throws<AssetIntegrityException>(() => OriginalMessagingHelp.Load(path));
        Assert.Equal(AssetIntegrityFailure.Missing, ex.Failure);
    }

    [Fact]
    public void LoadRejectsWrongLength()
    {
        var path = TempFile("rt-f370-short", Encoding.ASCII.GetBytes("0123456789"));
        try
        {
            var ex = Assert.Throws<AssetIntegrityException>(() => OriginalMessagingHelp.Load(path));
            Assert.Equal(AssetIntegrityFailure.LengthMismatch, ex.Failure);
            Assert.Equal("1692", ex.Expected);
            Assert.Equal("10", ex.Actual);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void LoadRejectsSameLengthWrongBytes()
    {
        var path = TempFile("rt-f370-zeros", new byte[1692]);
        try
        {
            var ex = Assert.Throws<AssetIntegrityException>(() => OriginalMessagingHelp.Load(path));
            Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch, ex.Failure);
            Assert.Equal("66b8d4fc47ec43c8112f2e2ce08e7c6da3a9f7e4", ex.Expected);
        }
        finally { File.Delete(path); }
    }

    [RequiresRogueCommsTxtFact]
    public void PinnedCommsTxtHasThePinnedProvenanceAndShape()
    {
        var path = RequiresRogueCommsTxtFactAttribute.Path!;
        var bytes = File.ReadAllBytes(path);
        Assert.Equal(1692, bytes.Length);
        Assert.Equal("66b8d4fc47ec43c8112f2e2ce08e7c6da3a9f7e4", OriginalMessagingHelp.GitBlobSha1Hex(bytes));
        Assert.Equal("a9cf2b48ff37d8dae0e17ecd356573a36283c8a2b9ccaefbcfe12a089c920747", AssetIntegrity.Sha256Hex(bytes));
        var doc = OriginalMessagingHelp.Load(path);
        Assert.Equal(58, doc.LineCount);
        Assert.Equal(6, doc.Sections.Count);
        Assert.Equal(
            new[] { "COMMUNICATION", "Simple Message", "Teammate Message", "Private Message", "QuickBack Message", "Chat channels" },
            doc.Sections.Select(s => s.Heading));
        Assert.Equal(new[] { 12, 7, 7, 7, 9, 10 }, doc.Sections.Select(s => s.Lines.Count));
    }

    [RequiresRogueCommsTxtFact]
    public void PinnedBodyLinesAreVerbatim()
    {
        var doc = OriginalMessagingHelp.Load(RequiresRogueCommsTxtFactAttribute.Path!);
        Assert.Contains("Communication between players", doc.Sections[0].Lines);
        Assert.Contains(":jeffp: This is a private message sent to Jeffp that only he will see.", doc.Sections[3].Lines);
        Assert.Contains(":: This is a message back to Rodvik who paged me.", doc.Sections[4].Lines);
        Assert.Contains("?chat Psionics rod", doc.Sections[5].Lines);
        Assert.Contains("sets up a chat channel called Psionics that has the password \"rod\"", doc.Sections[5].Lines);
    }

    [RequiresRogueCommsTxtFact]
    public void PinnedNonAsciiBytesArePreservedThroughFormat()
    {
        var doc = OriginalMessagingHelp.Load(RequiresRogueCommsTxtFactAttribute.Path!);
        // Original lines 24 and 27 are Sections[2].Lines[1] and Lines[4] (heading at line 22).
        Assert.NotEqual(0, doc.Sections[2].Lines[1].Count(c => c > 0x7f));
        Assert.NotEqual(0, doc.Sections[2].Lines[4].Count(c => c > 0x7f));
        var formatted = MessagingHelp.Format(doc);
        Assert.Contains(doc.Sections[2].Lines[1], formatted);
        Assert.Contains(doc.Sections[2].Lines[4], formatted);
        Assert.DoesNotContain('\ufffd', formatted);
    }

    [Fact]
    public void ParseAndLoadReturnIndependentSnapshots()
    {
        var first = OriginalMessagingHelp.Parse("COMMUNICATION\n\nFirst\n", "t.txt");
        var second = OriginalMessagingHelp.Parse("COMMUNICATION\n\nSecond\n", "t.txt");
        Assert.Equal(new[] { "", "First" }, first.Sections[0].Lines);
        Assert.Equal(new[] { "", "Second" }, second.Sections[0].Lines);
        Assert.NotSame(first, second);
        Assert.NotSame(first.Sections[0].Lines, second.Sections[0].Lines);
    }

    [RequiresRogueCommsTxtFact]
    public void LoadReturnsIndependentSnapshots()
    {
        var path = RequiresRogueCommsTxtFactAttribute.Path!;
        var first = OriginalMessagingHelp.Load(path);
        var second = OriginalMessagingHelp.Load(path);
        Assert.NotSame(first, second);
        Assert.Equal(first.LineCount, second.LineCount);
        Assert.Equal(first.Sections.Select(s => s.Heading), second.Sections.Select(s => s.Heading));
    }

    [Fact]
    public void RequiresRogueCommsTxtFactSkipsWhenUnset()
    {
        var attribute = new RequiresRogueCommsTxtFactAttribute();
        if (RequiresRogueCommsTxtFactAttribute.Path == null)
        {
            Assert.NotNull(attribute.Skip);
            Assert.Contains(RequiresRogueCommsTxtFactAttribute.EnvVar, attribute.Skip);
        }
        else
        {
            Assert.Null(attribute.Skip);
        }
    }
}
