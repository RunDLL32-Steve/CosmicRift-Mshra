using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Raw pins for RT-F257–RT-F262: ITM/Rogue_mp.itm rows 189–194 (type-16 Skithzar hull-exchange rows
/// ids 57–60 and type-13 AfterBurners ids 61–62), resolved with the existing unmodified
/// <see cref="OriginalItemReferenceResolver"/> and, for the type-13 rows, the existing
/// <see cref="OriginalUtilityItem"/> view. Every value is raw and unscaled from the pinned file
/// (quote-aware parse, 200 lines); f[17]=44800, f[18]=1, the f[20] constants and the unnamed
/// type-13 raw fields are kept raw with no meaning invented. Data/reference pin only: no
/// hull-exchange flow, shop, inventory or upgrade behaviour is asserted. Asset tests are
/// Skipped without the pinned original assets.
/// </summary>
public sealed class OriginalSkithzarHullAfterburnerTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static readonly Lazy<OriginalItemCatalog> Catalog =
        new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static int F(OriginalItemReferences m, int index) =>
        int.Parse(m.Fields[index].Value, CultureInfo.InvariantCulture);

    private static void AssertRawField(OriginalItemReferences m, int index, string value)
    {
        Assert.Equal(index, m.Fields[index].Index);
        Assert.Equal(value, m.Fields[index].Value);
    }

    private static void AssertAssetPair(OriginalItemAssetPair pair, int first, int last)
    {
        Assert.Equal((first, "None", "None", "0, 0, 0, 0, 0, 0", last),
            (pair.FirstFieldIndex, pair.Archive, pair.Member,
                string.Join(", ", pair.TrailingInts.Select(i => i.Value)), pair.LastFieldIndex));
        Assert.Equal(6, pair.TrailingInts.Count);
        Assert.All(pair.TrailingInts, i => Assert.Equal(0, i.Value));
        Assert.True(pair.IsNone);
    }

    [RequiresOriginalAssetsFact]
    public void AllFourType16RowsAreV57WithRawHeadExchangeAndCommonShape()
    {
        // Row, Id, Name, Description (f[6]), Logic f[5], Skill ids in order, Skill hull names in order,
        // ExchangeTargetSkill f[32], ExchangeTargetHull name, ExchangeTargetHull VehicleId.
        (int Row, int Id, string Name, string Description, string Logic, int[] Skills, string[] Hulls,
            int TargetSkill, string TargetHull, int TargetVehicleId)[] pinned =
        [
            (189, 57, "Tarthist", "Skithzar Special Operations Fighter", "1|3|4",
                [1, 3, 4], ["Skithist", "Kragath", "Mastakith"], 11, "Tarthist", 2010),
            (190, 58, "Skithist", "Skithzar Heavy Fighter", "3|4|11",
                [3, 4, 11], ["Kragath", "Mastakith", "Tarthist"], 1, "Skithist", 2001),
            (191, 59, "Kragath", "Skithzar Heavy Bomber", "1|4|11",
                [1, 4, 11], ["Skithist", "Mastakith", "Tarthist"], 3, "Kragath", 2003),
            (192, 60, "Mastakith", "Skithzar Space Superiority Fighter", "1|3|11",
                [1, 3, 11], ["Skithist", "Kragath", "Tarthist"], 4, "Mastakith", 2004),
        ];
        Assert.Equal(4, pinned.Length);
        foreach (var r in pinned)
        {
            var m = Of(r.Id);
            Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
            Assert.Equal(r.Row, m.RowNumber);
            Assert.Equal("v57", m.VersionToken);
            Assert.Equal(16, m.RecordType);
            Assert.Equal(63, m.FieldCount);
            Assert.Equal(63, m.Fields.Count);
            Assert.Equal(r.Id, m.Id);
            Assert.Equal(r.Name, m.Name);
            Assert.Equal("Ship Hulls-Skithist", m.Category);
            Assert.Equal(r.Description, m.Description);
            Assert.Equal(r.Logic, m.LogicRaw);
            AssertRawField(m, 0, "16");
            AssertRawField(m, 2, r.Id.ToString(CultureInfo.InvariantCulture));
            AssertRawField(m, 3, r.Name);
            AssertRawField(m, 4, "Ship Hulls-Skithist");
            AssertRawField(m, 5, r.Logic);
            AssertRawField(m, 6, r.Description);
            Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
            AssertRawField(m, 7, "0");
            Assert.Equal((8, 15000), (m.Buy.FieldIndex, m.Buy.Value));
            AssertRawField(m, 8, "15000");
            Assert.Equal((15, 0), (m.Sell.FieldIndex, m.Sell.Value));
            AssertRawField(m, 15, "0");
            Assert.False(m.Sell.IsNegativeSentinel);
            AssertRawField(m, 17, "44800");
            AssertRawField(m, 18, "1");
            Assert.Equal(44800, F(m, 17));
            Assert.Equal(1, F(m, 18));
            AssertRawField(m, 20, "0");
            Assert.Equal(0, F(m, 20));

            Assert.Equal(r.Skills, m.SkillReferences.Select(s => s.SkillId));
            Assert.All(m.SkillReferences, s => Assert.NotNull(s.Hull));
            Assert.Equal(r.Hulls, m.SkillReferences.Select(s => s.Hull!.Name));
            Assert.DoesNotContain(r.TargetSkill, m.SkillReferences.Select(s => s.SkillId));
            Assert.Empty(m.PercentReferences);
            Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");

            Assert.Equal(r.Logic, m.ExchangeLogicCopy);
            Assert.Equal(r.Logic, m.Fields[31].Value);
            Assert.Equal((32, r.TargetSkill), (m.ExchangeTargetSkill!.Value.FieldIndex, m.ExchangeTargetSkill.Value.Value));
            Assert.Equal(r.TargetSkill, F(m, 32));
            Assert.Equal(r.TargetHull, m.ExchangeTargetHull!.Name);
            Assert.Equal(r.TargetSkill, m.ExchangeTargetHull.SkillId);
            Assert.Equal(r.TargetVehicleId, m.ExchangeTargetHull.VehicleId);
            Assert.Equal(m.Name, m.ExchangeTargetHull.Name);

            Assert.Null(m.Chain);
            Assert.Null(m.AmmoItemRaw);
            Assert.Null(m.ExplodeItemRaw);
            Assert.Null(m.EventString);
            Assert.Empty(m.MultiItemEntries);
            Assert.Empty(m.VehicleReferences);
            Assert.Empty(m.ReverseReferences);
            Assert.Equal(63, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Type16HeldCategoryZeroIsUnresolvedWithNoLimit()
    {
        foreach (var id in new[] { 57, 58, 59, 60 })
        {
            var m = Of(id);
            var h = m.HeldCategory!;
            Assert.Equal((20, 0), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
            Assert.Null(h.Limit);
            Assert.Single(m.Unresolved);
            var u = Assert.Single(m.Unresolved, x => x.Kind == "HeldCategoryMapping");
            Assert.Equal(20, u.FieldIndex);
            Assert.Contains("not established", u.Reason);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Type16AssetPairIsOneNonePairWithFifteenEmptyOtherTextFields()
    {
        foreach (var id in new[] { 57, 58, 59, 60 })
        {
            var m = Of(id);
            Assert.Single(m.AssetPairs);
            AssertAssetPair(m.AssetPairs.Single(), 23, 30);
            (int Index, string Value)[] expected =
                Enumerable.Range(0, 15).Select(k => (33 + 2 * k, "")).ToArray();
            Assert.Equal(expected, m.OtherTextFields);
            Assert.Equal(15, m.OtherTextFields.Count);
            Assert.All(m.OtherTextFields, t => Assert.Equal("", t.Value));
            Assert.DoesNotContain(m.Unresolved, x => x.Kind == "BloMember");
        }
    }

    [RequiresOriginalAssetsFact]
    public void BothType13RowsAreV57WithRawHeadCommonShapeAndHyperTopSpeed()
    {
        // Row, Id, Name, Description (f[6]), Buy f[8], Sell f[15], Logic f[5], Skill ids in order,
        // Skill hull names in order, VehicleHyperTopSpeed f[43].
        (int Row, int Id, string Name, string Description, int Buy, int Sell, string Logic,
            int[] Skills, string[] Hulls, int HyperTopSpeed)[] pinned =
        [
            (193, 61, "Turbo AfterBurners", "This engine mod will boost HyperThrust a small amount.",
                2500, 1500, "", [], [], 75),
            (194, 62, "Super AfterBurners", "This engine mod will boost HyperThrust a medium amount.",
                5000, 3500, "10|1|3|15|16", [10, 1, 3, 15, 16],
                ["Zag'Gir", "Skithist", "Kragath", "Excelsior", "Ravager"], 125),
        ];
        Assert.Equal(2, pinned.Length);
        foreach (var r in pinned)
        {
            var m = Of(r.Id);
            Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
            Assert.Equal(r.Row, m.RowNumber);
            Assert.Equal("v57", m.VersionToken);
            Assert.Equal(13, m.RecordType);
            Assert.Equal(137, m.FieldCount);
            Assert.Equal(137, m.Fields.Count);
            Assert.Equal(r.Id, m.Id);
            Assert.Equal(r.Name, m.Name);
            Assert.Equal("Engine Mods", m.Category);
            Assert.Equal(r.Description, m.Description);
            Assert.Equal(r.Logic, m.LogicRaw);
            AssertRawField(m, 0, "13");
            AssertRawField(m, 2, r.Id.ToString(CultureInfo.InvariantCulture));
            AssertRawField(m, 3, r.Name);
            AssertRawField(m, 4, "Engine Mods");
            AssertRawField(m, 5, r.Logic);
            AssertRawField(m, 6, r.Description);
            Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
            AssertRawField(m, 7, "0");
            Assert.Equal((8, r.Buy), (m.Buy.FieldIndex, m.Buy.Value));
            AssertRawField(m, 8, r.Buy.ToString(CultureInfo.InvariantCulture));
            Assert.Equal((15, r.Sell), (m.Sell.FieldIndex, m.Sell.Value));
            AssertRawField(m, 15, r.Sell.ToString(CultureInfo.InvariantCulture));
            Assert.False(m.Sell.IsNegativeSentinel);
            Assert.Equal(-1, F(m, 13));
            AssertRawField(m, 13, "-1");
            AssertRawField(m, 17, "44800");
            AssertRawField(m, 18, "1");
            Assert.Equal(44800, F(m, 17));
            Assert.Equal(1, F(m, 18));
            AssertRawField(m, 20, "14");
            Assert.Equal(14, F(m, 20));

            if (r.Logic.Length == 0)
            {
                Assert.IsType<SkillLogicEmpty>(m.Logic);
                Assert.Empty(m.SkillReferences);
            }
            else
            {
                Assert.NotNull(m.Logic);
                Assert.Equal(r.Skills, m.SkillReferences.Select(s => s.SkillId));
                Assert.All(m.SkillReferences, s => Assert.NotNull(s.Hull));
                Assert.Equal(r.Hulls, m.SkillReferences.Select(s => s.Hull!.Name));
            }
            Assert.Empty(m.PercentReferences);
            Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
            Assert.Null(m.ExchangeLogicCopy);
            Assert.Null(m.ExchangeTargetSkill);
            Assert.Null(m.ExchangeTargetHull);
            Assert.Null(m.Chain);
            Assert.Null(m.AmmoItemRaw);
            Assert.Null(m.ExplodeItemRaw);
            Assert.Null(m.EventString);

            Assert.Equal(1, F(m, 31));
            Assert.Equal(10, F(m, 32));
            Assert.Equal(0, F(m, 33));
            Assert.Equal(0, F(m, 34));
            Assert.Equal(-1, F(m, 35));
            Assert.Equal(-1, F(m, 36));
            Assert.Equal(0, F(m, 42));
            Assert.Equal(r.HyperTopSpeed, F(m, 43));
            AssertRawField(m, 43, r.HyperTopSpeed.ToString(CultureInfo.InvariantCulture));
            Assert.Equal(0, F(m, 44));
            Assert.Equal(0, F(m, 45));
            Assert.Equal(2, F(m, 47));
            Assert.Equal(-1, F(m, 124));
            Assert.Equal(-1, F(m, 125));
            Assert.Equal(-1, F(m, 126));
            for (var i = 131; i <= 135; i++)
            {
                Assert.Equal(i, m.Fields[i].Index);
                Assert.Equal("0", m.Fields[i].Value);
                Assert.Equal(0, F(m, i));
            }
            Assert.Equal(137, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Type13HeldCategoryFourteenHasCfgRow2993AndSingleUnresolved()
    {
        foreach (var id in new[] { 61, 62 })
        {
            var m = Of(id);
            var h = m.HeldCategory!;
            Assert.Equal((20, 14), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
            Assert.Equal((14, 1, -1), (h.Limit!.CategoryId, h.Limit.Limit, h.Limit.ExtendedLimit));
            Assert.Equal(2993, h.Limit.LimitLine);
            Assert.Single(m.Unresolved);
            var u = Assert.Single(m.Unresolved, x => x.Kind == "HeldCategoryMapping");
            Assert.Equal(20, u.FieldIndex);
            Assert.Contains("not established", u.Reason);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Type13AssetPairsAreTwoNonePairsWithNoOtherTextFields()
    {
        foreach (var id in new[] { 61, 62 })
        {
            var m = Of(id);
            Assert.Equal(2, m.AssetPairs.Count);
            AssertAssetPair(m.AssetPairs[0], 23, 30);
            AssertAssetPair(m.AssetPairs[1], 48, 55);
            Assert.All(m.AssetPairs, a => Assert.True(a.IsNone));
            Assert.Empty(m.OtherTextFields);
            Assert.DoesNotContain(m.Unresolved, x => x.Kind == "BloMember");
            Assert.Empty(m.ReverseReferences);
            Assert.Empty(m.VehicleReferences);
            Assert.Empty(m.MultiItemEntries);
        }
    }

    [RequiresOriginalAssetsFact]
    public void AfterburnersResolveThroughOriginalUtilityItem()
    {
        var all = OriginalUtilityItem.All(Catalog.Value).ToList();
        Assert.Single(all, u => u.Item.Id == 61);
        Assert.Single(all, u => u.Item.Id == 62);
        Assert.True(all.FindIndex(u => u.Item.Id == 61) < all.FindIndex(u => u.Item.Id == 62));

        (int Id, int HyperTopSpeed)[] pinned = [(61, 75), (62, 125)];
        foreach (var r in pinned)
        {
            Assert.True(OriginalUtilityItem.TryOf(Catalog.Value.ById(r.Id), out var view));
            Assert.NotNull(view);
            Assert.Equal((31, 1), (view!.MaxSlotted.FieldIndex, view.MaxSlotted.Value));
            Assert.Equal((32, 10), (view.MaxSlottedCategoryCode.FieldIndex, view.MaxSlottedCategoryCode.Value));
            Assert.Equal((33, 0), (view.ExtraCapacity.FieldIndex, view.ExtraCapacity.Value));
            Assert.Equal((34, 0), (view.RechargeRate.FieldIndex, view.RechargeRate.Value));
            Assert.Equal((42, 0), (view.VehicleTopSpeed.FieldIndex, view.VehicleTopSpeed.Value));
            Assert.Equal((43, r.HyperTopSpeed), (view.VehicleHyperTopSpeed.FieldIndex, view.VehicleHyperTopSpeed.Value));
            Assert.Equal((44, 0), (view.VehicleThrust.FieldIndex, view.VehicleThrust.Value));
            Assert.Equal((45, 0), (view.VehicleRotate.FieldIndex, view.VehicleRotate.Value));
            Assert.Equal(5, view.WeightAndThrust.Count);
            for (var k = 0; k < view.WeightAndThrust.Count; k++)
            {
                Assert.Equal(131 + k, view.WeightAndThrust[k].FieldIndex);
                Assert.Equal(0, view.WeightAndThrust[k].Value);
            }
        }

        // A type-16 hull-exchange row is not a utility item.
        Assert.False(OriginalUtilityItem.TryOf(Catalog.Value.ById(57), out var rejected));
        Assert.Null(rejected);
    }

    [RequiresOriginalAssetsFact]
    public void ResolvingInMixedOrderReturnsEachRowsOwnValues()
    {
        // Deliberately not file order and not id order.
        var super = Of(62);
        var tarthist = Of(57);
        var turbo = Of(61);
        var mastakith = Of(60);
        var skithist = Of(58);
        var kragath = Of(59);
        Assert.Equal((194, 62, "Super AfterBurners", "Engine Mods", "10|1|3|15|16", 125),
            (super.RowNumber, super.Id, super.Name, super.Category, super.LogicRaw, F(super, 43)));
        Assert.Equal((189, 57, "Tarthist", "Ship Hulls-Skithist", "1|3|4", 11, "Tarthist"),
            (tarthist.RowNumber, tarthist.Id, tarthist.Name, tarthist.Category, tarthist.LogicRaw,
                tarthist.ExchangeTargetSkill!.Value.Value, tarthist.ExchangeTargetHull!.Name));
        Assert.Equal((193, 61, "Turbo AfterBurners", "Engine Mods", "", 75),
            (turbo.RowNumber, turbo.Id, turbo.Name, turbo.Category, turbo.LogicRaw, F(turbo, 43)));
        Assert.Equal((192, 60, "Mastakith", "Ship Hulls-Skithist", "1|3|11", 4, "Mastakith"),
            (mastakith.RowNumber, mastakith.Id, mastakith.Name, mastakith.Category, mastakith.LogicRaw,
                mastakith.ExchangeTargetSkill!.Value.Value, mastakith.ExchangeTargetHull!.Name));
        Assert.Equal((190, 58, "Skithist", "Ship Hulls-Skithist", "3|4|11", 1, "Skithist"),
            (skithist.RowNumber, skithist.Id, skithist.Name, skithist.Category, skithist.LogicRaw,
                skithist.ExchangeTargetSkill!.Value.Value, skithist.ExchangeTargetHull!.Name));
        Assert.Equal((191, 59, "Kragath", "Ship Hulls-Skithist", "1|4|11", 3, "Kragath"),
            (kragath.RowNumber, kragath.Id, kragath.Name, kragath.Category, kragath.LogicRaw,
                kragath.ExchangeTargetSkill!.Value.Value, kragath.ExchangeTargetHull!.Name));
    }

    [RequiresOriginalAssetsFact]
    public void DuplicateResolutionsReturnEqualPinnedValues()
    {
        var first = Of(57);
        var second = Of(57);
        Assert.NotSame(first, second);
        Assert.Equal((189, 57, "Tarthist", "Ship Hulls-Skithist", "1|3|4", 15000, 0),
            (first.RowNumber, first.Id, first.Name, first.Category, first.LogicRaw, first.Buy.Value, first.Sell.Value));
        Assert.Equal((189, 57, "Tarthist", "Ship Hulls-Skithist", "1|3|4", 15000, 0),
            (second.RowNumber, second.Id, second.Name, second.Category, second.LogicRaw, second.Buy.Value, second.Sell.Value));
        Assert.Equal("1|3|4", second.ExchangeLogicCopy);
        Assert.Equal(11, second.ExchangeTargetSkill!.Value.Value);
        Assert.Equal("Tarthist", second.ExchangeTargetHull!.Name);
        Assert.Equal(2010, second.ExchangeTargetHull.VehicleId);
        Assert.Equal([1, 3, 4], second.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(first.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, a.LastFieldIndex)),
            second.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, a.LastFieldIndex)));

        var turboFirst = Of(61);
        var turboSecond = Of(61);
        Assert.NotSame(turboFirst, turboSecond);
        Assert.Equal((193, 61, "Turbo AfterBurners", 2500, 1500, 75),
            (turboSecond.RowNumber, turboSecond.Id, turboSecond.Name, turboSecond.Buy.Value, turboSecond.Sell.Value, F(turboSecond, 43)));
        Assert.Equal(turboFirst.OtherTextFields, turboSecond.OtherTextFields);
        Assert.Equal(turboFirst.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, a.LastFieldIndex)),
            turboSecond.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, a.LastFieldIndex)));
    }

    [RequiresOriginalAssetsFact]
    public void InvalidIdsThrowAndLeavePriorValidResultUnchanged()
    {
        var prior = Of(57);
        var snapshot = (prior.RowNumber, prior.Id, prior.Name, prior.Category, prior.LogicRaw,
            prior.Mass.Value, prior.Buy.Value, prior.Sell.Value, prior.ExchangeLogicCopy,
            prior.ExchangeTargetSkill!.Value.Value, prior.ExchangeTargetHull!.Name,
            prior.ExchangeTargetHull.SkillId, prior.ExchangeTargetHull.VehicleId);

        Assert.Throws<KeyNotFoundException>(() => Of(0));
        Assert.Throws<KeyNotFoundException>(() => Of(-1));
        Assert.Throws<KeyNotFoundException>(() => Of(999999));

        Assert.Equal(snapshot, (prior.RowNumber, prior.Id, prior.Name, prior.Category, prior.LogicRaw,
            prior.Mass.Value, prior.Buy.Value, prior.Sell.Value, prior.ExchangeLogicCopy,
            prior.ExchangeTargetSkill!.Value.Value, prior.ExchangeTargetHull!.Name,
            prior.ExchangeTargetHull.SkillId, prior.ExchangeTargetHull.VehicleId));
        Assert.Equal(63, prior.FieldCount);
        Assert.Equal("1|3|4", prior.Fields[31].Value);
        Assert.Equal(11, F(prior, 32));
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolutionsAreStableWhenInterleavedWithOtherRows()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var kragath = Of(59);
            _ = Of(62);
            var turbo = Of(61);
            var tarthist = Of(57);
            Assert.Equal((191, 59, "Kragath", "1|4|11", 3, "Kragath", 2003),
                (kragath.RowNumber, kragath.Id, kragath.Name, kragath.ExchangeLogicCopy,
                    kragath.ExchangeTargetSkill!.Value.Value, kragath.ExchangeTargetHull!.Name,
                    kragath.ExchangeTargetHull.VehicleId));
            Assert.Equal((193, 61, "Turbo AfterBurners", "", 75),
                (turbo.RowNumber, turbo.Id, turbo.Name, turbo.LogicRaw, F(turbo, 43)));
            Assert.Equal((189, 57, "Tarthist", "1|3|4", 11, "Tarthist", 2010),
                (tarthist.RowNumber, tarthist.Id, tarthist.Name, tarthist.ExchangeLogicCopy,
                    tarthist.ExchangeTargetSkill!.Value.Value, tarthist.ExchangeTargetHull!.Name,
                    tarthist.ExchangeTargetHull.VehicleId));
        }
    }
}
