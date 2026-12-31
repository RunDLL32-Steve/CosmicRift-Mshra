using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Independent blind tests for PR 232: hull-exchange item pins for ITM/Rogue_mp.itm rows 183-188
/// (ids 51-56). Written from the H try specification only, through the existing
/// <see cref="OriginalItemReferenceResolver"/>. Asset-gated except the gate itself.
/// </summary>
public sealed class BlindHullExchange232Tests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static void AssertHullExchange(
        OriginalItemReferences r, int row, int id, string name, string category, string description,
        string logic, int[] skillIds, string[] skillHulls, string exchangeCopy, int targetSkill, string targetHull)
    {
        Assert.Equal(row, r.RowNumber);
        Assert.Equal(id, r.Id);
        Assert.Equal(name, r.Name);
        Assert.Equal(category, r.Category);
        Assert.Equal(description, r.Description);
        Assert.Equal(logic, r.LogicRaw);
        Assert.Equal(logic, r.Fields[5].Value);
        Assert.Equal(skillIds, r.SkillReferences.Select(s => s.SkillId).ToArray());
        Assert.Equal(skillHulls, r.SkillReferences.Select(s => s.Hull!.Name).ToArray());
        Assert.Equal(skillIds, r.SkillReferences.Select(s => s.Hull!.SkillId).ToArray());
        Assert.Empty(r.PercentReferences);
        Assert.Equal(exchangeCopy, r.ExchangeLogicCopy);
        Assert.Equal(exchangeCopy, r.Fields[31].Value);
        Assert.NotNull(r.ExchangeTargetSkill);
        Assert.Equal((32, targetSkill), (r.ExchangeTargetSkill!.Value.FieldIndex, r.ExchangeTargetSkill.Value.Value));
        Assert.Equal(targetSkill.ToString(System.Globalization.CultureInfo.InvariantCulture), r.Fields[32].Value);
        Assert.NotNull(r.ExchangeTargetHull);
        Assert.Equal(targetHull, r.ExchangeTargetHull!.Name);
        Assert.Equal(targetSkill, r.ExchangeTargetHull.SkillId);
        Assert.DoesNotContain(targetSkill, r.SkillReferences.Select(s => s.SkillId));
    }

    [RequiresOriginalAssetsFact]
    public void Ravager51PinsIdentityLogicAndExchangeTarget() =>
        AssertHullExchange(Resolve(51), 183, 51, "Ravager", "Ship Hulls-Terran", "Terran Heavy Bomber",
            "2|8|15", [2, 8, 15], ["Asp", "Hornet", "Excelsior"], "2|8|15", 16, "Ravager");

    [RequiresOriginalAssetsFact]
    public void Excelsior52PinsIdentityLogicAndExchangeTarget() =>
        AssertHullExchange(Resolve(52), 184, 52, "Excelsior", "Ship Hulls-Terran", "Terran Heavy Fighter",
            "2|8|16", [2, 8, 16], ["Asp", "Hornet", "Ravager"], "2|8|16", 15, "Excelsior");

    [RequiresOriginalAssetsFact]
    public void RipPir53PinsIdentityLogicAndExchangeTarget() =>
        AssertHullExchange(Resolve(53), 185, 53, "Rip'Pir", "Ship Hulls-Grazi", "Grazi Special Operations Fighter",
            "5|9|10", [5, 9, 10], ["Rak'Kir", "Zap'Pir", "Zag'Gir"], "5|9|10", 6, "Rip'Pir");

    [RequiresOriginalAssetsFact]
    public void RakKir54PinsIdentityLogicAndExchangeTarget() =>
        AssertHullExchange(Resolve(54), 186, 54, "Rak'Kir", "Ship Hulls-Grazi", "Grazi Space Superiority Fighter",
            "6|9|10", [6, 9, 10], ["Rip'Pir", "Zap'Pir", "Zag'Gir"], "6|9|10", 5, "Rak'Kir");

    [RequiresOriginalAssetsFact]
    public void ZapPir55PinsIdentityLogicAndExchangeTarget() =>
        AssertHullExchange(Resolve(55), 187, 55, "Zap'Pir", "Ship Hulls-Grazi", "Grazi Heavy Bomber",
            "5|6|10", [5, 6, 10], ["Rak'Kir", "Rip'Pir", "Zag'Gir"], "5|6|10", 9, "Zap'Pir");

    [RequiresOriginalAssetsFact]
    public void ZagGir56PinsIdentityLogicAndExchangeTarget() =>
        AssertHullExchange(Resolve(56), 188, 56, "Zag'Gir", "Ship Hulls-Grazi", "Grazi Heavy Fighter",
            "9|6|5", [9, 6, 5], ["Zap'Pir", "Rip'Pir", "Rak'Kir"], "5|6|9", 10, "Zag'Gir");

    [RequiresOriginalAssetsFact]
    public void CommonVersionedRecordAndRawPricingAllSix()
    {
        foreach (var id in new[] { 51, 52, 53, 54, 55, 56 })
        {
            var r = Resolve(id);
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Assert.Equal("v57", r.VersionToken);
            Assert.Equal(16, r.RecordType);
            Assert.Equal(63, r.FieldCount);
            Assert.Equal(63, r.Fields.Count);
            Assert.Equal((7, 0), (r.Mass.FieldIndex, r.Mass.Value));
            Assert.Equal((8, 15000), (r.Buy.FieldIndex, r.Buy.Value));
            Assert.Equal((15, 0), (r.Sell.FieldIndex, r.Sell.Value));
            Assert.False(r.Sell.IsNegativeSentinel);
            Assert.Equal("44800", r.Fields[17].Value);
            Assert.Equal("1", r.Fields[18].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void CommonHeldCategoryZeroIsSingleUnresolvedCandidateAllSix()
    {
        foreach (var id in new[] { 51, 52, 53, 54, 55, 56 })
        {
            var r = Resolve(id);
            Assert.NotNull(r.HeldCategory);
            Assert.Equal((20, 0), (r.HeldCategory!.CategoryConstant.FieldIndex, r.HeldCategory.CategoryConstant.Value));
            Assert.Null(r.HeldCategory.Limit);
            Assert.Single(r.Unresolved);
            var u = Assert.Single(r.Unresolved);
            Assert.Equal("HeldCategoryMapping", u.Kind);
            Assert.Equal(20, u.FieldIndex);
            Assert.DoesNotContain(r.Unresolved, x => x.Kind is "SkillLogic" or "SkillId" or "ExchangeTargetSkill" or "AmmoOrChild" or "MultiItemEntry");
        }
    }

    [RequiresOriginalAssetsFact]
    public void CommonNoProjectileOrMultiItemLayoutAllSix()
    {
        foreach (var id in new[] { 51, 52, 53, 54, 55, 56 })
        {
            var r = Resolve(id);
            Assert.Null(r.Chain);
            Assert.Null(r.AmmoItemRaw);
            Assert.Null(r.ExplodeItemRaw);
            Assert.Null(r.EventString);
            Assert.Empty(r.MultiItemEntries);
        }
    }

    [RequiresOriginalAssetsFact]
    public void CommonSingleNoneAssetPairAllSix()
    {
        foreach (var id in new[] { 51, 52, 53, 54, 55, 56 })
        {
            var r = Resolve(id);
            var pair = Assert.Single(r.AssetPairs);
            Assert.Equal(23, pair.FirstFieldIndex);
            Assert.Equal("None", pair.Archive);
            Assert.Equal("None", pair.Member);
            Assert.True(pair.IsNone);
            Assert.Equal(6, pair.TrailingInts.Count);
            Assert.Equal(Enumerable.Range(25, 6).ToArray(), pair.TrailingInts.Select(t => t.FieldIndex).ToArray());
            Assert.All(pair.TrailingInts, t => Assert.Equal(0, t.Value));
            Assert.Equal(30, pair.LastFieldIndex);
            Assert.DoesNotContain(r.Unresolved, u => u.Kind == "BloMember");
        }
    }

    [RequiresOriginalAssetsFact]
    public void CommonFifteenEmptyOtherTextFieldsAndFieldCoverageAllSix()
    {
        var expectedIndices = Enumerable.Range(0, 15).Select(i => 33 + 2 * i).ToArray();
        foreach (var id in new[] { 51, 52, 53, 54, 55, 56 })
        {
            var r = Resolve(id);
            Assert.Equal(15, r.OtherTextFields.Count);
            Assert.Equal(expectedIndices, r.OtherTextFields.Select(f => f.Index).ToArray());
            Assert.All(r.OtherTextFields, f => Assert.Equal("", f.Value));
            Assert.Equal(63, r.NamedFields.Count + r.UnnamedFieldIndices.Count);
        }
    }

    [RequiresOriginalAssetsFact]
    public void CommonNoReverseReferencesAllSix()
    {
        foreach (var id in new[] { 51, 52, 53, 54, 55, 56 })
            Assert.Empty(Resolve(id).ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void ZagGirExchangeCopyDiffersOnlyInTermOrder()
    {
        var r = Resolve(56);
        Assert.Equal("9|6|5", r.LogicRaw);
        Assert.Equal("5|6|9", r.ExchangeLogicCopy);
        Assert.NotEqual(r.LogicRaw, r.ExchangeLogicCopy);
        Assert.Equal(new[] { 5, 6, 9 }, r.LogicRaw.Split('|').Select(int.Parse).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { 5, 6, 9 }, r.ExchangeLogicCopy!.Split('|').Select(int.Parse).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { "Rak'Kir", "Rip'Pir", "Zap'Pir" },
            r.SkillReferences.Select(s => s.Hull!.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.Equal("Zag'Gir", r.ExchangeTargetHull!.Name);
        Assert.Equal(10, r.ExchangeTargetHull.SkillId);
        Assert.DoesNotContain(10, r.SkillReferences.Select(s => s.SkillId));
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsAndResolverStateIsUnchanged()
    {
        var first = Resolve(51);
        Assert.Equal("Ravager", first.Name);
        Assert.Throws<KeyNotFoundException>(() => Resolve(999999));
        var second = Resolve(51);
        Assert.Equal("Ravager", second.Name);
        Assert.Equal("2|8|15", second.LogicRaw);
        Assert.Single(second.Unresolved);
        Assert.Equal("HeldCategoryMapping", second.Unresolved[0].Kind);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolve51IsStableAndDoesNotMutate()
    {
        var first = Resolve(51);
        var pairsBefore = first.AssetPairs.Select(p => (p.FirstFieldIndex, p.Archive, p.Member, p.LastFieldIndex)).ToArray();
        var textBefore = first.OtherTextFields.ToArray();
        var second = Resolve(51);
        Assert.Equal("Ravager", second.Name);
        Assert.Equal("2|8|15", second.LogicRaw);
        Assert.Equal(16, second.ExchangeTargetSkill!.Value.Value);
        Assert.Single(second.AssetPairs);
        Assert.Single(second.Unresolved);
        Assert.Equal(pairsBefore, first.AssetPairs.Select(p => (p.FirstFieldIndex, p.Archive, p.Member, p.LastFieldIndex)).ToArray());
        Assert.Equal(textBefore, first.OtherTextFields);
    }

    [Fact]
    public void AssetGateSkipsInsteadOfPassingWithoutOriginalAssets()
    {
        var attribute = new RequiresOriginalAssetsFactAttribute();
        if (OriginalAssets.Root is null)
            Assert.NotNull(attribute.Skip);
        else
            Assert.Null(attribute.Skip);
    }

    [RequiresOriginalAssetsFact]
    public void AllSixIdsResolveToDistinctRowsWithRawExchangeFields()
    {
        var rows = new[] { 51, 52, 53, 54, 55, 56 }.Select(Resolve).ToArray();
        Assert.Equal(6, rows.Select(r => r.RowNumber).Distinct().Count());
        Assert.Equal(6, rows.Select(r => r.Id).Distinct().Count());
        Assert.Equal(6, rows.Select(r => r.Name).Distinct().Count());
        Assert.All(rows, r =>
        {
            Assert.Equal(r.LogicRaw, r.Fields[5].Value);
            Assert.Equal(r.ExchangeLogicCopy, r.Fields[31].Value);
            Assert.Equal(r.ExchangeTargetSkill!.Value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), r.Fields[32].Value);
        });
    }
}
