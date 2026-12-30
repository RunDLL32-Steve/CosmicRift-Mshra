namespace RogueTrader.UnitTests;

// Source guards only: the unit test project has no Godot reference, so the CanvasLayer
// cannot be instantiated here. These assert the view's contract in its source text.
// Kept from blind test 1/4 of PR 197.
public sealed class Blind197CommandListingHelpViewTests
{
    private static string Source()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "client", "UI", "CommandListingHelpView.cs")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir!.FullName, "client", "UI", "CommandListingHelpView.cs"));
    }

    [Fact]
    public void NoPathShowsNotSuppliedText()
    {
        var src = Source();
        Assert.Contains("public const string NotSuppliedText = \"Command listing not supplied.\";", src);
        Assert.Contains("if (string.IsNullOrEmpty(_path))", src);
        Assert.Contains("public CommandListingHelpView(string? path = null)", src);
    }

    [Fact]
    public void IntegrityFailureShowsFailureTextOnly()
    {
        var src = Source();
        Assert.Contains("public const string IntegrityFailureText = \"Command listing failed its integrity check.\";", src);
        Assert.Contains("catch (AssetIntegrityException)", src);
        Assert.Contains("text = IntegrityFailureText;", src);
        // Load/Format only in the try branch, so no listing content is produced on failure.
        Assert.Contains("text = CommandListingHelp.Format(OriginalCommandListing.Load(_path));", src);
    }

    [Fact]
    public void ValidPathShowsFormattedListing()
    {
        var src = Source();
        Assert.Contains("text = CommandListingHelp.Format(OriginalCommandListing.Load(_path));", src);
        Assert.Contains("DisplayedText = text;", src);
        Assert.Contains("_text.Text = text;", src);
        // No unconditional fallback overrides a successful load.
        Assert.DoesNotContain("DisplayedText = NotSuppliedText", src);
    }
}
