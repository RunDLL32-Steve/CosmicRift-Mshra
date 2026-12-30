using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>Adversarial probe for PR 198 at b2d8cfb: mutation through the IReadOnlyList backing store.</summary>
public sealed class OriginalMessagingHelpAdversarialProbeTests
{
    [Fact]
    public void BodyLinesArrayCastCannotMutateFormat()
    {
        var doc = OriginalMessagingHelp.Parse("COMMUNICATION\n\nFirst\n", "t.txt");
        var before = MessagingHelp.Format(doc);
        Assert.IsNotType<string[]>(doc.Sections[0].BodyLines);
        Assert.Null(doc.Sections[0].BodyLines as string[]);
        Assert.Equal(before, MessagingHelp.Format(doc));
    }

    [Fact]
    public void SectionsArrayCastCannotReplaceSection()
    {
        var doc = OriginalMessagingHelp.Parse("COMMUNICATION\n\nFirst\n", "t.txt");
        Assert.IsNotType<MessagingHelpSection[]>(doc.Sections);
        Assert.Null(doc.Sections as MessagingHelpSection[]);
        Assert.Equal("COMMUNICATION", doc.Sections[0].Heading);
    }

    [Fact]
    public void HeadingsArrayCastCannotMutateHeadings()
    {
        Assert.IsNotType<string[]>(OriginalMessagingHelp.Headings);
        Assert.Null(OriginalMessagingHelp.Headings as string[]);
        Assert.Equal("COMMUNICATION", OriginalMessagingHelp.Headings[0]);
    }

    [Fact]
    public void TrailingBlankLinesArePreservedNotCountedAsExtraTerminator()
    {
        var doc = OriginalMessagingHelp.Parse("COMMUNICATION\n\n\n", "t.txt");
        Assert.Equal(3, doc.LineCount);
        Assert.Equal(new[] { "", "" }, doc.Sections[0].BodyLines);
    }

    [Fact]
    public void CrOnlyBodyLineIsPreservedAsBlankLine()
    {
        var doc = OriginalMessagingHelp.Parse("COMMUNICATION\n\r\nBody\n", "t.txt");
        Assert.Equal(new[] { "", "Body" }, doc.Sections[0].BodyLines);
    }
}
