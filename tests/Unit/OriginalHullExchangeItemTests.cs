using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F251-RT-F256: ITM/Rogue_mp.itm rows 183-188 (ids 51-56,
/// Ravager, Excelsior, Rip'Pir, Rak'Kir, Zap'Pir, Zag'Gir), resolved with the existing
/// <see cref="OriginalItemReferenceResolver"/> (not modified). Every value is raw from the
/// pinned file; no hull-exchange flow, shop, loadout or inventory behaviour is asserted or
/// implemented here. Asset tests are Skipped, never passed, without the pinned assets.
/// </summary>
public sealed class OriginalHullExchangeItemTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static int F(OriginalItemReferences m, int index) =>
        int.Parse(m.Fields[index].Value, CultureInfo.InvariantCulture);

    private sealed record Expected(int Row, int Id, string Name, string Category, string Description,
        string Logic, int[] SkillIds, string[] SkillNames, string ExchangeLogicCopy, int TargetSkill);

    private static readonly Expected[] Pinned =
    [
        new(183, 51, "Ravager", "Ship Hulls-Terran", "Terran Heavy Bomber", "2|8|15",
            [2, 8, 15], ["Asp", "Hornet", "Excelsior"], "2|8|15", 16),
        new(184, 52, "Excelsior", "Ship Hulls-Terran", "Terran Heavy Fighter", "2|8|16",
            [2, 8, 16], ["Asp", "Hornet", "Ravager"], "2|8|16", 15),
        new(185, 53, "Rip'Pir", "Ship Hulls-Grazi", "Grazi Special Operations Fighter", "5|9|10",
            [5, 9, 10], ["Rak'Kir", "Zap'Pir", "Zag'Gir"], "5|9|10", 6),
        new(186, 54, "Rak'Kir", "Ship Hulls-Grazi", "Grazi Space Superiority Fighter", "6|9|10",
            [6, 9, 10], ["Rip'Pir", "Zap'Pir", "Zag'Gir"], "6|9|10", 5),
        new(187, 55, "Zap'Pir", "Ship Hulls-Grazi", "Grazi Heavy Bomber", "5|6|10",
            [5, 6, 10], ["Rak'Kir", "Rip'Pir", "Zag'Gir"], "5|6|10", 9),
        new(188, 56, "Zag'Gir", "Ship Hulls-Grazi", "Grazi Heavy Fighter", "9|6|5",
            [9, 6, 5], ["Zap'Pir", "Rip'Pir", "Rak'Kir"], "5|6|9", 10),
    ];

    private static void AssertFullRow(OriginalItemReferences m, Expected e)
    {
        // E1: versioned type-16 record identity, pinned at field-index level.
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(e.Row, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(16, m.RecordType);
        Assert.Equal(63, m.FieldCount);
        Assert.Equal(63, m.Fields.Count);
        Assert.Equal(16.ToString(CultureInfo.InvariantCulture), m.Fields[0].Value);
        Assert.Equal(0, m.Fields[0].Index);
        Assert.Equal(e.Id, m.Id);
        Assert.Equal(e.Id.ToString(CultureInfo.InvariantCulture), m.Fields[2].Value);
        Assert.Equal(2, m.Fields[2].Index);
        Assert.Equal(e.Name, m.Name);
        Assert.Equal(e.Name, m.Fields[3].Value);
        Assert.Equal(3, m.Fields[3].Index);
        Assert.Equal(e.Category, m.Category);
        Assert.Equal(e.Category, m.Fields[4].Value);
        Assert.Equal(4, m.Fields[4].Index);
        Assert.Equal(e.Description, m.Description);
        Assert.Equal(e.Description, m.Fields[6].Value);
        Assert.Equal(6, m.Fields[6].Index);
        Assert.Equal(e.Logic, m.LogicRaw);
        Assert.Equal(e.Logic, m.Fields[5].Value);
        Assert.Equal(5, m.Fields[5].Index);
        for (var i = 0; i < 63; i++)
            Assert.Equal(i, m.Fields[i].Index);

        // Common raw pricing / f[17] / f[18] (E2), kept unscaled and uninterpreated.
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal("0", m.Fields[7].Value);
        Assert.Equal((8, 15000), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal("15000", m.Fields[8].Value);
        Assert.Equal((15, 0), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.Equal("0", m.Fields[15].Value);
        Assert.False(m.Sell.IsNegativeSentinel);
        Assert.Equal(17, m.Fields[17].Index);
        Assert.Equal("44800", m.Fields[17].Value);
        Assert.Equal(44800, F(m, 17));
        Assert.Equal(18, m.Fields[18].Index);
        Assert.Equal("1", m.Fields[18].Value);
        Assert.Equal(1, F(m, 18));
        Assert.Equal(20, m.Fields[20].Index);
        Assert.Equal("0", m.Fields[20].Value);
        Assert.Equal(0, F(m, 20));

        // Skill logic in order (E9-E14 / E15), exchange block at f[31]/f[32].
        Assert.NotNull(m.Logic);
        Assert.Equal(e.SkillIds, m.SkillReferences.Select(r => r.SkillId));
        Assert.All(m.SkillReferences, r => Assert.NotNull(r.Hull));
        Assert.Equal(e.SkillNames, m.SkillReferences.Select(r => r.Hull!.Name));
        Assert.Equal(e.SkillIds, m.SkillReferences.Select(r => r.Hull!.SkillId));
        Assert.Equal(e.ExchangeLogicCopy, m.ExchangeLogicCopy);
        Assert.Equal(e.ExchangeLogicCopy, m.Fields[31].Value);
        Assert.Equal(31, m.Fields[31].Index);
        Assert.Equal((32, e.TargetSkill), (m.ExchangeTargetSkill!.Value.FieldIndex, m.ExchangeTargetSkill.Value.Value));
        Assert.Equal(e.TargetSkill.ToString(CultureInfo.InvariantCulture), m.Fields[32].Value);
        Assert.Equal(32, m.Fields[32].Index);
        Assert.Equal(e.Name, m.ExchangeTargetHull!.Name);
        Assert.Equal(e.TargetSkill, m.ExchangeTargetHull.SkillId);
        Assert.Empty(m.MultiItemEntries);
    }

    [RequiresOriginalAssetsFact]
    public void AllSixHaveVersionedType16RecordWith63Fields()
    {
        Assert.Equal(6, Pinned.Length);
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
            Assert.Equal(e.Row, m.RowNumber);
            Assert.Equal("v57", m.VersionToken);
            Assert.Equal(16, m.RecordType);
            Assert.Equal(63, m.FieldCount);
            Assert.Equal(63, m.Fields.Count);
            Assert.Equal(e.Id, m.Id);
        }
    }

    [RequiresOriginalAssetsFact]
    public void AllSixShareCommonPricingF17F18AndHeldCategoryZero()
    {
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
            Assert.Equal((8, 15000), (m.Buy.FieldIndex, m.Buy.Value));
            Assert.Equal((15, 0), (m.Sell.FieldIndex, m.Sell.Value));
            Assert.False(m.Sell.IsNegativeSentinel);
            Assert.Equal("44800", m.Fields[17].Value);
            Assert.Equal(44800, F(m, 17));
            Assert.Equal("1", m.Fields[18].Value);
            Assert.Equal(1, F(m, 18));
            var h = Assert.IsType<OriginalItemHeldCategoryCandidate>(m.HeldCategory);
            Assert.Equal((20, 0), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
            Assert.Null(h.Limit);
            var u = Assert.Single(m.Unresolved, x => x.Kind == "HeldCategoryMapping");
            Assert.Equal(20, u.FieldIndex);
            Assert.Equal("0", u.Raw);
            Assert.Contains("not established", u.Reason);
            Assert.Contains("no CFG [HeldCategory] row has id 0", u.Reason);
        }
    }

    [RequiresOriginalAssetsFact]
    public void AllSixHaveNoProjectileLayoutAndSingleNoneAssetPair()
    {
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            Assert.Null(m.Chain);
            Assert.Null(m.AmmoItemRaw);
            Assert.Null(m.ExplodeItemRaw);
            Assert.Null(m.EventString);
            var pair = Assert.Single(m.AssetPairs);
            Assert.Equal(23, pair.FirstFieldIndex);
            Assert.Equal("None", pair.Archive);
            Assert.Equal("None", pair.Member);
            Assert.True(pair.IsNone);
            Assert.Null(pair.BloRelativePath);
            Assert.Equal(30, pair.LastFieldIndex);
            Assert.Equal([0, 0, 0, 0, 0, 0], pair.TrailingInts.Select(i => i.Value));
            Assert.Equal([25, 26, 27, 28, 29, 30], pair.TrailingInts.Select(i => i.FieldIndex));
            Assert.DoesNotContain(m.Unresolved, u => u.Kind == "BloMember");
        }
    }

    [RequiresOriginalAssetsFact]
    public void AllSixOtherTextFieldsAreFifteenEmptyOddFields33To61()
    {
        int[] expected = [33, 35, 37, 39, 41, 43, 45, 47, 49, 51, 53, 55, 57, 59, 61];
        Assert.Equal(15, expected.Length);
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            Assert.Equal(15, m.OtherTextFields.Count);
            Assert.Equal(expected, m.OtherTextFields.Select(f => f.Index));
            Assert.All(m.OtherTextFields, f => Assert.Equal("", f.Value));
            foreach (var i in expected)
            {
                Assert.Equal(i, m.Fields[i].Index);
                Assert.Equal("", m.Fields[i].Value);
            }
        }
    }

    [RequiresOriginalAssetsFact]
    public void AllSixFieldCoverageSumsTo63()
    {
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            Assert.Equal(63, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
            Assert.Equal(63, m.NamedFields.Keys.Union(m.UnnamedFieldIndices).Count());
        }
    }

    [RequiresOriginalAssetsFact]
    public void AllSixHaveNoReverseReferences()
    {
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            Assert.Empty(m.ReverseReferences);
            Assert.Empty(m.VehicleReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void AllSixHaveNoPercentReferences()
    {
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            Assert.Empty(m.PercentReferences);
            Assert.DoesNotContain(m.Unresolved, u => u.Kind == "SkillLogic");
        }
    }

    [RequiresOriginalAssetsFact]
    public void AllSixUnresolvedContainsOnlyHeldCategoryMapping()
    {
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            var u = Assert.Single(m.Unresolved);
            Assert.Equal("HeldCategoryMapping", u.Kind);
            Assert.Equal(20, u.FieldIndex);
            Assert.Equal("0", u.Raw);
            Assert.DoesNotContain(m.Unresolved, x => x.Kind is "SkillLogic" or "SkillId" or "ExchangeTargetSkill" or "AmmoOrChild" or "MultiItemEntry" or "BloMember");
        }
    }

    [RequiresOriginalAssetsFact]
    public void RavagerRow183Id51PinsFullProfile() => AssertFullRow(Of(51), Pinned[0]);

    [RequiresOriginalAssetsFact]
    public void ExcelsiorRow184Id52PinsFullProfile() => AssertFullRow(Of(52), Pinned[1]);

    [RequiresOriginalAssetsFact]
    public void RipPirRow185Id53PinsFullProfile() => AssertFullRow(Of(53), Pinned[2]);

    [RequiresOriginalAssetsFact]
    public void RakKirRow186Id54PinsFullProfile() => AssertFullRow(Of(54), Pinned[3]);

    [RequiresOriginalAssetsFact]
    public void ZapPirRow187Id55PinsFullProfile() => AssertFullRow(Of(55), Pinned[4]);

    [RequiresOriginalAssetsFact]
    public void ZagGirRow188Id56PinsFullProfile() => AssertFullRow(Of(56), Pinned[5]);

    [RequiresOriginalAssetsFact]
    public void SkillIdsResolveThroughRpgHullCatalogToEightHulls()
    {
        (int SkillId, string Name)[] expected =
            [(2, "Asp"), (5, "Rak'Kir"), (6, "Rip'Pir"), (8, "Hornet"),
             (9, "Zap'Pir"), (10, "Zag'Gir"), (15, "Excelsior"), (16, "Ravager")];
        var seen = new Dictionary<int, string>();
        foreach (var e in Pinned)
        {
            foreach (var r in Of(e.Id).SkillReferences)
            {
                Assert.NotNull(r.Hull);
                if (seen.TryGetValue(r.SkillId, out var priorName))
                    Assert.Equal(priorName, r.Hull!.Name);
                else
                    seen.Add(r.SkillId, r.Hull!.Name);
            }
        }
        Assert.Equal(expected.Select(x => (x.SkillId, x.Name)), seen.Select(kv => (kv.Key, kv.Value)).OrderBy(x => x.Key));
        Assert.Equal(8, seen.Count);
    }

    [RequiresOriginalAssetsFact]
    public void LogicTermsNeverIncludeOwnTargetSkill()
    {
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            Assert.DoesNotContain(e.TargetSkill, m.SkillReferences.Select(r => r.SkillId));
            Assert.DoesNotContain(e.TargetSkill.ToString(CultureInfo.InvariantCulture),
                e.Logic.Split('|', StringSplitOptions.RemoveEmptyEntries));
        }
    }

    [RequiresOriginalAssetsFact]
    public void ZagGirIsOnlyRowWhoseExchangeCopyDiffersOnlyInTermOrder()
    {
        foreach (var e in Pinned)
        {
            var m = Of(e.Id);
            if (e.Id == 56)
            {
                Assert.Equal("9|6|5", m.LogicRaw);
                Assert.Equal("5|6|9", m.ExchangeLogicCopy);
                Assert.NotEqual(m.LogicRaw, m.ExchangeLogicCopy);
                Assert.Equal(m.LogicRaw.Split('|').OrderBy(x => x).ToArray(),
                    m.ExchangeLogicCopy!.Split('|').OrderBy(x => x).ToArray());
                Assert.Equal([9, 6, 5], m.SkillReferences.Select(r => r.SkillId));
            }
            else
            {
                Assert.Equal(m.LogicRaw, m.ExchangeLogicCopy);
            }
        }
    }

    [RequiresOriginalAssetsFact]
    public void ResolvingInMixedOrderReturnsEachRowsOwnValues()
    {
        // Reverse id order, deliberately not file order.
        foreach (var e in Pinned.Reverse())
        {
            var m = Of(e.Id);
            Assert.Equal((e.Row, e.Id, e.Name), (m.RowNumber, m.Id, m.Name));
            Assert.Equal(e.ExchangeLogicCopy, m.ExchangeLogicCopy);
            Assert.Equal(e.TargetSkill, m.ExchangeTargetSkill!.Value.Value);
            Assert.Equal(e.Name, m.ExchangeTargetHull!.Name);
        }
    }

    [RequiresOriginalAssetsFact]
    public void DuplicateResolutionsReturnEqualPinnedValues()
    {
        foreach (var e in new[] { Pinned[0], Pinned[5] })
        {
            var first = Of(e.Id);
            var second = Of(e.Id);
            Assert.NotSame(first, second);
            Assert.Equal((e.Row, e.Id, e.Name, e.Category, e.Description, e.Logic, 0, 15000, 0),
                (first.RowNumber, first.Id, first.Name, first.Category, first.Description, first.LogicRaw,
                    first.Mass.Value, first.Buy.Value, first.Sell.Value));
            Assert.Equal((e.Row, e.Id, e.Name, e.Category, e.Description, e.Logic, 0, 15000, 0),
                (second.RowNumber, second.Id, second.Name, second.Category, second.Description, second.LogicRaw,
                    second.Mass.Value, second.Buy.Value, second.Sell.Value));
            Assert.Equal(e.SkillIds, second.SkillReferences.Select(r => r.SkillId));
            Assert.Equal(e.SkillNames, second.SkillReferences.Select(r => r.Hull!.Name));
            Assert.Equal(e.ExchangeLogicCopy, second.ExchangeLogicCopy);
            Assert.Equal(e.TargetSkill, second.ExchangeTargetSkill!.Value.Value);
            Assert.Equal(e.Name, second.ExchangeTargetHull!.Name);
            Assert.Equal(first.OtherTextFields, second.OtherTextFields);
        }
    }

    [RequiresOriginalAssetsFact]
    public void InvalidIdsThrowAndLeavePriorValidResultUnchanged()
    {
        var prior = Of(51);
        var snapshot = (prior.RowNumber, prior.Id, prior.Name, prior.Category, prior.LogicRaw,
            prior.Mass.Value, prior.Buy.Value, prior.Sell.Value, prior.ExchangeLogicCopy,
            prior.ExchangeTargetSkill!.Value.Value, prior.ExchangeTargetHull!.Name,
            prior.ExchangeTargetHull.SkillId, prior.FieldCount, prior.Fields[31].Value, prior.Fields[32].Value);

        Assert.Throws<KeyNotFoundException>(() => Of(0));
        Assert.Throws<KeyNotFoundException>(() => Of(-1));
        Assert.Throws<KeyNotFoundException>(() => Of(999999));

        Assert.Equal(snapshot, (prior.RowNumber, prior.Id, prior.Name, prior.Category, prior.LogicRaw,
            prior.Mass.Value, prior.Buy.Value, prior.Sell.Value, prior.ExchangeLogicCopy,
            prior.ExchangeTargetSkill!.Value.Value, prior.ExchangeTargetHull!.Name,
            prior.ExchangeTargetHull.SkillId, prior.FieldCount, prior.Fields[31].Value, prior.Fields[32].Value));
        Assert.Equal(63, prior.Fields.Count);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolutionsAreStableWhenInterleavedWithOtherRows()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var ravager = Of(51);
            _ = Of(32);
            _ = Of(50);
            var zag = Of(56);
            _ = Of(53);
            Assert.Equal((183, 51, "Ravager", "2|8|15", 16, "Ravager"),
                (ravager.RowNumber, ravager.Id, ravager.Name, ravager.ExchangeLogicCopy,
                    ravager.ExchangeTargetSkill!.Value.Value, ravager.ExchangeTargetHull!.Name));
            Assert.Equal((188, 56, "Zag'Gir", "5|6|9", 10, "Zag'Gir"),
                (zag.RowNumber, zag.Id, zag.Name, zag.ExchangeLogicCopy,
                    zag.ExchangeTargetSkill!.Value.Value, zag.ExchangeTargetHull!.Name));
        }
    }
}
