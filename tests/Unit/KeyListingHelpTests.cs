using System.Text.RegularExpressions;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F368 display only. Synthetic <see cref="OriginalKeyListing.Parse"/> cases always run; the pinned-file
/// oracle reads the archived keys.txt from RT_ROGUE_KEYS_TXT and is skipped (not passed) when it is absent.
/// The formatter never maps a <c>~~&lt;n&gt;key</c> token to a physical key.
/// </summary>
public sealed class KeyListingHelpTests
{
    private const string Synthetic =
        "~B~4Ship~2~B\n\t~5Rotate Left/Right =~2 ~~0key / ~~1key\n\t~5Extend View In/Out =~2 ~~5key / ~~4key\n\t~5Mine =~2 ~~13key\n\n" +
        "~B~4Empty~2~B\n~B~4UI~2~B\n\t~5Toggle Store =~2 ~~51key  ~1(not used in all zones)~2\n";

    [Fact]
    public void FormatsSectionsActionsTokensSeparatorsAndNotesInFileOrder()
    {
        var text = KeyListingHelp.Format(OriginalKeyListing.Parse(Synthetic, "t.txt"));
        Assert.Equal(
            "Ship\n" +
            "Rotate Left/Right: ~~0key / ~~1key\n" +
            "Extend View In/Out: ~~5key / ~~4key\n" +
            "Mine: ~~13key\n" +
            "Empty\n" +
            "UI\n" +
            "Toggle Store: ~~51key (not used in all zones)",
            text);
    }

    [Fact]
    public void PreservesRawSeparatorsAndTokenOrderVerbatim()
    {
        var listing = OriginalKeyListing.Parse(
            "~B~4A~2~B\n\t~5Pair =~2 ~~9key  or  ~~3key\n\t~5Solo =~2 ~~66key\n", "t.txt");
        Assert.Equal("A\nPair: ~~9key  or  ~~3key\nSolo: ~~66key", KeyListingHelp.Format(listing));
    }

    [Fact]
    public void EmptyAndHeaderOnlyListingsFormatWithoutInventedLines()
    {
        Assert.Equal("", KeyListingHelp.Format(OriginalKeyListing.Parse("", "t.txt")));
        Assert.Equal("Only", KeyListingHelp.Format(OriginalKeyListing.Parse("~B~4Only~2~B\n", "t.txt")));
    }

    [Fact]
    public void FormatRejectsANullListing()
        => Assert.Throws<ArgumentNullException>(() => KeyListingHelp.Format(null!));

    [RequiresRogueKeysTxtFact]
    public void PinnedKeysTxtFormatsTo62VerbatimLines()
    {
        var text = KeyListingHelp.Format(OriginalKeyListing.Load(RequiresRogueKeysTxtFactAttribute.Path!));
        var lines = text.Split('\n');
        Assert.Equal(62, lines.Length);
        Assert.Equal("Ship Controls", lines[0]);
        Assert.Equal("Rotate Left/Right: ~~0key / ~~1key", lines[1]);
        Assert.Contains("Thrust Forward/Backwards: ~~2key / ~~3key", lines);
        Assert.Contains("Strafe Left/Right: ~~6key / ~~7key", lines);
        Assert.Contains("Hyper Thrust Forward/Backwards: ~~8key / ~~9key", lines);
        Assert.Contains("Toggle Store: ~~51key (not used in all zones)", lines);
        // Section headers appear in file order, one per section, and no colour code survives: after removing
        // every ~~<n>key token, no '~' remains anywhere.
        var headers = lines.Where(line => line.Contains(':', StringComparison.Ordinal) is false).ToArray();
        Assert.Equal(
            new[]
            {
                "Ship Controls", "Weapon Controls", "User Interface Controls", "Message Macros",
                "Extended Message Macros (must have shift distinguishing turned on)",
            },
            headers);
        Assert.DoesNotContain('~', Regex.Replace(text, @"~~\d+key", string.Empty));
    }
}
