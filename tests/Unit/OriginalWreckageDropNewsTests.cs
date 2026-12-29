using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F043 data-pinning only: NWS lines 41, 301, 338, 339, 340 and 359 verbatim with headings/dates, beside
/// every hull's VEH f[68]/f[69] drop. Texts and headings were read from the hash-verified NWS/Rogue.nws
/// (eb1514ea) before the assertions were written. Note the corrections to the older shorthand: line 301
/// (2/24/03, the latest dated row) says 100% of wrecks carried, not 25%; the 25% row is line 359 (5/7/02),
/// and line 339 is about ammo weight, not a drop fraction. No drop quantity or fraction is chosen here.
/// Asset tests are Skipped without the assets.
/// </summary>
public sealed class OriginalWreckageDropNewsTests
{
    private static readonly Lazy<OriginalWreckageDropNews> Data = new(() => OriginalWreckageDropNews.Load(OriginalAssets.Root!));

    [RequiresOriginalAssetsFact]
    public void AllSixLinesArePinnedVerbatimWithHeadingsAndDates()
    {
        var d = Data.Value;
        Assert.Equal(new[] { 41, 301, 338, 339, 340, 359 }, d.Lines.Select(l => l.Line.LineNumber));
        Assert.Equal(new[]
        {
            "your Hull Points are at 0, you will blow up and leave a small piece of wreckage where you were.",
            "Players will drop 100% of wrecks they are carrying when they die.",
            "When a player ship is destroyed, they will drop more than 1 wreckage, AND will drop part of any ammo they are carrying.",
            "Missile and Massdriver/Moltor cannon ammo have weight now. I am sure this will need to be tuned.",
            "Null/Pirates drop a large amount of wreckage when they die.",
            "When you die you will drop 25% of your unrefined minerals and wreckage.",
        }, d.Lines.Select(l => l.Line.Text));
        // (heading line, heading text, heading date): line 41 is under the undated Game Overview heading;
        // 301 is the latest dated row (2/24/03), 338-340 are 2/19/03 and 359 is the oldest (5/7/02).
        Assert.Equal(new[]
        {
            (25, "********~BGame Overview~B*********", (string?)null),
            (293, "********2/24/03", (string?)"2/24/03"),
            (334, "********2/19/03", (string?)"2/19/03"),
            (334, "********2/19/03", (string?)"2/19/03"),
            (334, "********2/19/03", (string?)"2/19/03"),
            (355, "********5/7/02", (string?)"5/7/02"),
        }, d.Lines.Select(l => (l.Heading.LineNumber, l.Heading.Text, l.HeadingDate)));
        Assert.Equal(41, d.Line(41).Line.LineNumber);
        Assert.Throws<OriginalDataException>(() => d.Line(42));
    }

    [RequiresOriginalAssetsFact]
    public void EveryHullDropsOneWreckageItem()
    {
        var d = Data.Value;
        Assert.Equal(12, d.HullDrops.Count);
        Assert.All(d.HullDrops, drop =>
        {
            Assert.Equal((2008, 1), (drop.DropItemId.Value, drop.DropQuantity.Value));
            Assert.Equal((68, 69), (drop.DropItemId.FieldIndex, drop.DropQuantity.FieldIndex));
            Assert.Equal(("Wreckage", 87), (drop.DropItem.Name, drop.DropItem.RowNumber));
            Assert.Same(drop.DropItem, d.WreckageItem);
        });
        Assert.Equal(("Wreckage", 87, 2008), (d.WreckageItem.Name, d.WreckageItem.RowNumber, d.WreckageItem.Id));
    }

    [RequiresOriginalAssetsFact]
    public void VisibleMismatchesStateTheConflictWithoutChoosingARule()
    {
        Assert.Equal(new[]
        {
            "All 12 hulls carry VEH f[68]=2008 / f[69]=1 (ITM row 87 'Wreckage'), while NWS 338 (under '********2/19/03') says a destroyed player drops 'more than 1 wreckage' and NWS 340 says Null/Pirates drop 'a large amount of wreckage'.",
            "No field in the pinned VEH/ITM hull drop backs a larger quantity, a 25% amount, or an ammo fraction: the only drop fields pinned are VEH f[68] and f[69], both 2008 x1 on every hull, and NWS 338 also promises 'part of any ammo' with no fraction stated anywhere in these rows.",
            "Revision order: NWS 359 (under '********5/7/02', date 5/7/02) says 25% of unrefined minerals and wreckage, NWS 338/340 (under '********2/19/03') say more than 1 / a large amount, and NWS 301 (under '********2/24/03', date 2/24/03) says 100% of wrecks carried; the scopes differ too (minerals and wreckage vs wrecks carried), so no one row is taken as the winning rule and the undated NWS 41 'small piece of wreckage' is not dated against them.",
            "NWS 339 (under '********2/19/03') is about ammo weight, not a drop fraction; it does not state how much ammo or wreckage is dropped.",
        }, Data.Value.VisibleMismatches);
    }

    [RequiresOriginalAssetsFact]
    public void ResolveRejectsWrongTextAndHeadinglessLines()
    {
        var root = OriginalAssets.Root!;
        var hulls = OriginalHullCatalog.Load(root);
        var items = OriginalItemCatalog.Load(root);
        // Wrong text at line 338: the pinned phrase is required, not just a line present.
        var shifted = Encoding.Latin1.GetBytes(string.Join("\r\n", Enumerable.Range(1, 400).Select(i => i == 338 ? "nothing here" : "x")));
        Assert.Throws<OriginalDataException>(() => OriginalWreckageDropNews.Resolve(hulls, items, OriginalNws.Parse(shifted)));
        // Line 41 with no *-heading above it: loud failure, not a silent heading-less entry.
        var headingless = Encoding.Latin1.GetBytes("your Hull Points are at 0, you will blow up and leave a small piece of wreckage where you were.");
        Assert.Throws<OriginalDataException>(() => OriginalWreckageDropNews.Resolve(hulls, items, OriginalNws.Parse(headingless)));
    }
}
