using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F185 data/reference pin for Skithzar ClusterBurst-Child (id 3009, ITM/Rogue_mp.itm row 115),
/// resolved through the existing <see cref="OriginalItemReferenceResolver"/> (not modified).
/// Raw values only; no field meaning is interpreted and no BLO archive is read.
/// </summary>
public sealed class OriginalClusterBurstChildPinTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Row() => Resolver.Value.Resolve(3009);

    private static int Raw(OriginalItemReferences c, int index) => int.Parse(c.Fields[index].Value);

    [RequiresOriginalAssetsFact]
    public void RecordIdentityAndEconomyFields()
    {
        var c = Row();
        Assert.Equal("ITM/Rogue_mp.itm", c.SourceFile);
        Assert.Equal(115, c.RowNumber);
        Assert.Equal("v57", c.VersionToken);
        Assert.Equal(8, c.RecordType);
        Assert.Equal(157, c.FieldCount);
        Assert.Equal(157, c.Fields.Count);
        Assert.Equal(3009, c.Id);
        Assert.Equal("Skithzar ClusterBurst-Child", c.Name);
        Assert.Equal("ChildProjectiles", c.Category);
        Assert.Equal("", c.Description);
        Assert.Equal("", c.LogicRaw);
        Assert.Equal((7, 0), (c.Mass.FieldIndex, c.Mass.Value));
        Assert.Equal((8, 0), (c.Buy.FieldIndex, c.Buy.Value));
        Assert.Equal((15, 0), (c.Sell.FieldIndex, c.Sell.Value));
        Assert.False(c.Sell.IsNegativeSentinel);
        Assert.Empty(c.SkillReferences);
        Assert.Empty(c.PercentReferences);
        Assert.Empty(c.VehicleReferences);
        Assert.Null(c.ExchangeLogicCopy);
        Assert.Null(c.ExchangeTargetSkill);
        Assert.Null(c.ExchangeTargetHull);
    }

    [RequiresOriginalAssetsFact]
    public void HeldCategoryZeroIsTheSoleUnresolvedEntry()
    {
        var c = Row();
        Assert.NotNull(c.HeldCategory);
        var h = c.HeldCategory!;
        Assert.Equal((20, 0), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        Assert.Null(h.Limit);
        var u = Assert.Single(c.Unresolved);
        Assert.Equal("HeldCategoryMapping", u.Kind);
        Assert.Equal(20, u.FieldIndex);
        Assert.Equal("0", u.Raw);
    }

    [RequiresOriginalAssetsFact]
    public void DistinguishedFieldsBurstListAndTailAreRaw()
    {
        var c = Row();
        Assert.Equal(3, Raw(c, 14));
        Assert.Equal(44800, Raw(c, 17));
        Assert.Equal(1, Raw(c, 18));
        Assert.Equal(50, Raw(c, 54));
        Assert.Equal(30, Raw(c, 55));
        Assert.Equal(-1, Raw(c, 56));
        Assert.Equal(1, Raw(c, 86));
        Assert.Equal(1, Raw(c, 87));
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(1060, Raw(c, 97 + 6 * i));
            for (var k = 1; k <= 5; k++)
                Assert.Equal(0, Raw(c, 97 + 6 * i + k));
        }
        Assert.Equal(0, Raw(c, 142));
        // 145 and 151 are burst heads (97 + 6*8, 97 + 6*9) holding 1060; the rest of 143..156 is 0.
        for (var i = 143; i <= 156; i++)
        {
            if ((i - 97) % 6 == 0)
                continue;
            Assert.Equal(0, Raw(c, i));
        }
        // Every other integer field (outside header text fields 0..6, asset-pair text fields,
        // and the distinguished/burst fields above) is raw 0.
        var distinguished = new HashSet<int> { 14, 17, 18, 54, 55, 56, 86, 87 };
        for (var i = 0; i < 10; i++)
            for (var k = 0; k < 6; k++)
                distinguished.Add(97 + 6 * i + k);
        foreach (var i in Enumerable.Range(7, 157 - 7))
        {
            if (distinguished.Contains(i) || i == 142)
                continue;
            if (c.Fields[i].Value is "None")
                continue;
            Assert.Equal(0, Raw(c, i));
        }
    }

    [RequiresOriginalAssetsFact]
    public void AssetPairsAreAllEmptyNoneSlots()
    {
        var c = Row();
        Assert.Equal(
            new[]
            {
                (23, "None", "None", "0, 0, 0, 0, 0, 0"),
                (71, "None", "None", "0, 0, 0, 0, 0, 0"),
                (79, "None", "None", "0, 0, 0, 0, 0, 1"),
                (93, "None", "None", "0, 0, 1060, 0, 0, 0"),
            },
            c.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(t => t.Value)))));
        Assert.All(c.AssetPairs, a => Assert.True(a.IsNone));
        Assert.DoesNotContain(c.Unresolved, u => u.Kind == "BloMember");
    }

    [RequiresOriginalAssetsFact]
    public void ReverseReferencesContainOnlyTheParentExplodeItem()
    {
        var r = Assert.Single(Row().ReverseReferences);
        Assert.Equal("ItmExplodeItem", r.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(52, r.Row);
        Assert.Equal(142, r.FieldIndex);
        Assert.Equal(1052, r.RecordId);
        Assert.Equal("BioShrapnel Bomb", r.RecordName);
        Assert.Equal("f[142]=3009", r.Detail);
    }
}
