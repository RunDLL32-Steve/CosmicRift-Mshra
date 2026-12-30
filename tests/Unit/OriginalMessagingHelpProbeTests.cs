using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Adversarial regression tests for RT-F370 (PR 198, REVIEW 3/3 probe), kept in the project.
/// </summary>
public sealed class OriginalMessagingHelpProbeTests
{
    [Fact]
    public void DoubleCarriageReturnDoesNotCreateHeading()
    {
        // Only a single trailing '\r' (CRLF) is stripped; "COMMUNICATION\r\r" is not the exact heading,
        // so as the first line it is body before the first heading and must throw.
        Assert.Throws<OriginalDataException>(() =>
            OriginalMessagingHelp.Parse("COMMUNICATION\r\r\nBody\n", "t.txt"));
        // After a real heading it stays a body line with one '\r' preserved verbatim.
        var doc = OriginalMessagingHelp.Parse("COMMUNICATION\nBody\r\r\n", "t.txt");
        Assert.Equal(new[] { "Body\r" }, doc.Sections[0].BodyLines);
    }

    [Fact]
    public void BodyLinesCannotBeMutatedThroughReturnedList()
    {
        var doc = OriginalMessagingHelp.Parse("COMMUNICATION\n\nFirst\n", "t.txt");
        Assert.IsNotType<List<string>>(doc.Sections[0].BodyLines);
        Assert.IsNotType<List<MessagingHelpSection>>(doc.Sections);
        Assert.IsNotType<string[]>(doc.Sections[0].BodyLines);
        Assert.IsNotType<MessagingHelpSection[]>(doc.Sections);
        var before = MessagingHelp.Format(doc);
        // No List<T> or array backing store is exposed, so the injection casts used by the probes must fail.
        Assert.Null(doc.Sections[0].BodyLines as List<string>);
        Assert.Null(doc.Sections as List<MessagingHelpSection>);
        Assert.Null(doc.Sections[0].BodyLines as string[]);
        Assert.Null(doc.Sections as MessagingHelpSection[]);
        Assert.Equal(before, MessagingHelp.Format(doc));
    }
}
