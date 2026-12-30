using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

// Independent blind-test case kept from PR 210 test 1/4, with its overbroad
// "all remaining fields are 0" loop corrected: fields 23/24 are the asset-pair
// text "None"/"None", not "0" (fields 5/6 are empty text and 15 is -1, already
// excluded). The other 21 blind cases passed and are covered by
// OriginalScrapPowerHeavyDeathRayPinsTests.
public sealed class Blind210ScrapPowerHeavyDeathRayTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    [RequiresOriginalAssetsFact]
    public void ScrapCreditsRawFields()
    {
        var p = Resolver.Value.Resolve(19);
        Assert.Equal(0, int.Parse(p.Fields[9].Value));
        Assert.Equal(0, int.Parse(p.Fields[11].Value));
        Assert.Equal(0, int.Parse(p.Fields[12].Value));
        Assert.Equal(0, int.Parse(p.Fields[14].Value));
        Assert.Equal(0, int.Parse(p.Fields[16].Value));
        Assert.Equal(300, int.Parse(p.Fields[31].Value));
        Assert.Equal(0, int.Parse(p.Fields[32].Value));
        Assert.Equal("1", p.Fields[0].Value);
        Assert.Equal("v57", p.Fields[1].Value);
        Assert.Equal("19", p.Fields[2].Value);
        Assert.Equal("Scrap Credits", p.Fields[3].Value);
        Assert.Equal("Resources", p.Fields[4].Value);
        Assert.Equal("", p.Fields[5].Value);
        Assert.Equal("", p.Fields[6].Value);
        Assert.Equal(-1, int.Parse(p.Fields[15].Value));
        Assert.Equal(44800, int.Parse(p.Fields[17].Value));
        Assert.Equal(1, int.Parse(p.Fields[18].Value));
        Assert.Equal("None", p.Fields[23].Value);
        Assert.Equal("None", p.Fields[24].Value);
        foreach (var i in Enumerable.Range(0, 53).Except(new[] { 0, 1, 2, 3, 4, 5, 6, 15, 17, 18, 23, 24, 31 }))
            Assert.True(p.Fields[i].Value == "0", $"field {i}");
    }
}
