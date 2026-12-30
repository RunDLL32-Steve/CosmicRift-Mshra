using System.Text.RegularExpressions;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Independent blind tests for RT-F368 (PR 196), added after Test 1/4 failed machine
/// evidence because the blind file was a <c>partial</c> extension of the tracked
/// <c>OriginalKeyListingTests</c> class. These are standalone classes in their own
/// file: no tracked file is edited to host them. Pinned-file cases use
/// <see cref="RequiresRogueKeysTxtFactAttribute"/> and are skipped (not passed)
/// when RT_ROGUE_KEYS_TXT is unset. AC11/AC12 check the Godot view by source
/// inspection only; tests/Unit cannot instantiate a Godot CanvasLayer, so live
/// display remains unverified.
/// </summary>
public sealed class KeyListingHelpBlindTests
{
    private const string BlindSynthetic =
        "~B~4Ship~2~B\n\t~5Rotate Left/Right =~2 ~~0key / ~~1key\n\t~5Mine =~2 ~~13key\n\n" +
        "~B~4UI~B (extra)~2\n\t~5Toggle Store =~2 ~~51key  ~1(not used in all zones)~2\n";

    private static void AssertNoStrayTilde(string formatted)
        => Assert.DoesNotContain('~', Regex.Replace(formatted, @"~~\d+key", string.Empty));

    [Fact]
    public void FormatSyntheticListingInFileOrderWithStrippedFields()
    {
        var formatted = KeyListingHelp.Format(OriginalKeyListing.Parse(BlindSynthetic, "t.txt"));
        Assert.Equal(
            "Ship\nRotate Left/Right: ~~0key / ~~1key\nMine: ~~13key\nUI (extra)\nToggle Store: ~~51key (not used in all zones)",
            formatted);
        Assert.Equal(5, formatted.Split('\n').Length);
        AssertNoStrayTilde(formatted);
    }

    [RequiresRogueKeysTxtFact]
    public void FormatPinnedKeysTxtHas62LinesInPinnedSectionOrder()
    {
        var lines = KeyListingHelp.Format(OriginalKeyListing.Load(RequiresRogueKeysTxtFactAttribute.Path!)).Split('\n');
        Assert.Equal(62, lines.Length);
        var headers = new[]
        {
            "Ship Controls", "Weapon Controls", "User Interface Controls", "Message Macros",
            "Extended Message Macros (must have shift distinguishing turned on)",
        };
        foreach (var (header, position) in headers.Zip(new[] { 0, 5, 22, 36, 49 }))
            Assert.Equal(header, lines[position]);
        AssertNoStrayTilde(string.Join('\n', lines));
    }

    [RequiresRogueKeysTxtFact]
    public void FormatPinnedKeysTxtContainsPinnedShipAndStoreLines()
    {
        var lines = KeyListingHelp.Format(OriginalKeyListing.Load(RequiresRogueKeysTxtFactAttribute.Path!)).Split('\n');
        foreach (var expected in new[]
                 {
                     "Rotate Left/Right: ~~0key / ~~1key",
                     "Thrust Forward/Backwards: ~~2key / ~~3key",
                     "Strafe Left/Right: ~~6key / ~~7key",
                     "Hyper Thrust Forward/Backwards: ~~8key / ~~9key",
                     "Toggle Store: ~~51key (not used in all zones)",
                 })
            Assert.Contains(expected, lines);
        AssertNoStrayTilde(string.Join('\n', lines));
    }

    [RequiresRogueKeysTxtFact]
    public void FormatPinnedKeysTxtPreservesTokenOrderAndWeaponOrder()
    {
        var listing = OriginalKeyListing.Load(RequiresRogueKeysTxtFactAttribute.Path!);
        var lines = KeyListingHelp.Format(listing).Split('\n');
        Assert.Contains("Extend View In/Out: ~~5key / ~~4key", lines);
        var weapons = listing.ActionsIn(1);
        Assert.Equal(16, weapons.Count);
        for (var i = 0; i < 16; i++)
        {
            Assert.Equal(new[] { 11 + i }, weapons[i].Tokens);
            Assert.Empty(weapons[i].Separators);
            Assert.Null(weapons[i].Note);
            Assert.Contains($"{weapons[i].Label}: ~~{11 + i}key", lines);
        }
    }

    [Fact]
    public void FormatPreservesVerbatimSeparatorAndDescendingTokenOrder()
        => Assert.Equal("S\nPair: ~~9key,~~2key",
            KeyListingHelp.Format(OriginalKeyListing.Parse("~B~4S~2~B\n\t~5Pair =~2 ~~9key,~~2key\n", "t.txt")));

    [Fact]
    public void FormatSectionWithNoActionsEmitsHeaderOnly()
        => Assert.Equal("Only", KeyListingHelp.Format(OriginalKeyListing.Parse("~B~4Only~2~B\n", "t.txt")));

    [Fact]
    public void FormatEmptyListingReturnsEmptyString()
        => Assert.Equal(string.Empty, KeyListingHelp.Format(OriginalKeyListing.Parse(string.Empty, "t.txt")));

    [Fact]
    public void FormatIsPureAndLeavesListingUnchanged()
    {
        var listing = OriginalKeyListing.Parse(BlindSynthetic, "t.txt");
        var first = KeyListingHelp.Format(listing);
        Assert.Equal(first, KeyListingHelp.Format(listing));
        Assert.Equal(2, listing.Sections.Count);
        Assert.Equal(3, listing.Actions.Count);
        Assert.Equal(new[] { 0, 1 }, listing.Actions[0].Tokens);
        Assert.Equal(new[] { " / " }, listing.Actions[0].Separators);
    }

    [Fact]
    public void FormatNeverSeesInvalidInputBecauseParseRejectsIt()
    {
        foreach (var invalid in new[]
                 {
                     "\t~5X =~2 ~~1key\n",
                     "~B~4A~2~B\njunk\n",
                     "~B~4A~2~B\n\t~5X ~2 ~~1key\n",
                     "~B~4A~2~B\n\t~5X =~2 none\n",
                     "~B~4A~2~B\n\t~5X =~2 ~~1key ~~2key ~~3key\n",
                     "~B~4A~2~B\n\t~5X =~2 ~~1key ~\n",
                 })
            Assert.Throws<OriginalDataException>(() => OriginalKeyListing.Parse(invalid, "t.txt"));
        Assert.Equal(
            "Ship\nRotate Left/Right: ~~0key / ~~1key\nMine: ~~13key\nUI (extra)\nToggle Store: ~~51key (not used in all zones)",
            KeyListingHelp.Format(OriginalKeyListing.Parse(BlindSynthetic, "t.txt")));
    }

    [Fact]
    public void LoadRejectsUnavailableOrWrongKeysTxtBeforeAnyDisplay()
    {
        var missing = Path.Combine(Path.GetTempPath(), "rt-f368-missing-" + Guid.NewGuid().ToString("N") + ".txt");
        Assert.Equal(AssetIntegrityFailure.Missing,
            Assert.Throws<AssetIntegrityException>(() => OriginalKeyListing.Load(missing)).Failure);

        var wrongLength = Path.Combine(Path.GetTempPath(), "rt-f368-bad-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(wrongLength, BlindSynthetic);
        try
        {
            Assert.Equal(AssetIntegrityFailure.LengthMismatch,
                Assert.Throws<AssetIntegrityException>(() => OriginalKeyListing.Load(wrongLength)).Failure);
            Assert.Equal(BlindSynthetic, File.ReadAllText(wrongLength));
        }
        finally { File.Delete(wrongLength); }

        var zeroBytes = Path.Combine(Path.GetTempPath(), "rt-f368-zero-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllBytes(zeroBytes, new byte[(int)OriginalKeyListing.Length]);
        try
        {
            Assert.Equal(AssetIntegrityFailure.GitBlobSha1Mismatch,
                Assert.Throws<AssetIntegrityException>(() => OriginalKeyListing.Load(zeroBytes)).Failure);
            Assert.Equal(new byte[(int)OriginalKeyListing.Length], File.ReadAllBytes(zeroBytes));
        }
        finally { File.Delete(zeroBytes); }
    }

    [Fact]
    public void FormatNullThrowsArgumentNull()
        => Assert.Throws<ArgumentNullException>(() => KeyListingHelp.Format(null!));
}

/// <summary>AC11/AC12 source-inspection tests for <c>KeyListingHelpView</c> (no Godot runtime in tests/Unit).</summary>
public sealed class KeystrokeHelpViewBlindTests
{
    private static string SingleNotSuppliedViewSource()
    {
        var root = OriginalAssets.RepoRoot();
        Assert.NotNull(root);
        var sources = Directory.GetFiles(Path.Combine(root!, "client", "Scripts"), "*.cs")
            .Where(p => File.ReadAllText(p).Contains("original keys.txt not supplied", StringComparison.Ordinal))
            .ToArray();
        Assert.Single(sources);
        return File.ReadAllText(sources[0]);
    }

    [Fact]
    public void UnavailableKeysTxtShowsNotSuppliedStateWithoutDefaults()
    {
        var source = SingleNotSuppliedViewSource();
        Assert.Contains("RT_ROGUE_KEYS_TXT", source);
        Assert.Contains("OriginalKeyListing.Load", source);
        Assert.Contains("KeyListingHelp.Format", source);
        Assert.Contains("string.IsNullOrEmpty(path)", source);
        Assert.True(source.IndexOf("OriginalKeyListing.Load", StringComparison.Ordinal) <
                    source.IndexOf("catch", StringComparison.Ordinal));
        Assert.DoesNotContain("FlightInput", source);
        Assert.DoesNotMatch(@"~~\d+key", source);
    }

    [RequiresRogueKeysTxtFact]
    public void SuppliedPinnedKeysTxtDisplaysFormattedListingVerbatim()
    {
        var formatted = KeyListingHelp.Format(OriginalKeyListing.Load(RequiresRogueKeysTxtFactAttribute.Path!));
        var lines = formatted.Split('\n');
        Assert.Equal(62, lines.Length);
        Assert.Contains("Rotate Left/Right: ~~0key / ~~1key", lines);
        Assert.Contains("Toggle Store: ~~51key (not used in all zones)", lines);
        Assert.Equal(65, Regex.Matches(formatted, @"~~\d+key").Count);
        Assert.DoesNotContain('~', Regex.Replace(formatted, @"~~\d+key", string.Empty));

        var source = SingleNotSuppliedViewSource();
        Assert.Contains("KeyListingHelp.Format", source);
        Assert.Contains("OriginalKeyListing.Load", source);
        Assert.DoesNotContain("FlightInput", source);
    }
}
