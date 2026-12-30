using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F233-RT-F238 (ITM/Rogue_mp.itm rows 163, 164, 165, 168, 169, 170), resolved through the
/// reusable RT-F076 <see cref="OriginalItemReferenceResolver"/> and asserted only as raw, already-named fields:
/// identity, category, logic text, description, mass, buy/sell and the f[20] held-category constant, plus raw
/// <c>Fields[index].Value</c> for fields with no named property and <c>MultiItemEntries</c> for the type-8 row.
/// No operational behaviour is asserted: no explosion, pellet firing, trading, placement or production, and no
/// meaning is assigned to <c>!%1</c>, f[13]/f[14], f[20], f[93], f[94], f[110] or a sell of -1 or 500 with buy 0.
/// All six catalog boxes stay unchecked (operational interpretation pending). Asset-gated: Skipped without assets.
/// </summary>
public sealed class OriginalFusionWakeAlloyTradingPinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static string Raw(OriginalItemReferences r, int index) => r.Fields[index].Value;

    private static void AssertIdentity(OriginalItemReferences r, int row, int type, int id, string name, string category,
        string logic, string description, int fieldCount, int mass, int buy, int sell, int heldCategoryConstant)
    {
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(row, r.RowNumber);
        Assert.Equal(type, r.RecordType);
        Assert.Equal("v57", r.VersionToken);
        Assert.Equal(id, r.Id);
        Assert.Equal(name, r.Name);
        Assert.Equal(category, r.Category);
        Assert.Equal(logic, r.LogicRaw);
        Assert.Equal(description, r.Description);
        Assert.Equal(description, Raw(r, 6));
        Assert.Equal(fieldCount, r.FieldCount);
        Assert.Equal(fieldCount, r.Fields.Count);
        Assert.Equal((7, mass), (r.Mass.FieldIndex, r.Mass.Value));
        Assert.Equal((8, buy), (r.Buy.FieldIndex, r.Buy.Value));
        Assert.Equal((15, sell), (r.Sell.FieldIndex, r.Sell.Value));
        var held = Assert.IsType<OriginalItemHeldCategoryCandidate>(r.HeldCategory);
        Assert.Equal((20, heldCategoryConstant), (held.CategoryConstant.FieldIndex, held.CategoryConstant.Value));
    }

    private static void AssertRawInt(OriginalItemReferences r, int index, int expected)
    {
        Assert.Equal(index, r.Fields[index].Index);
        Assert.Equal(expected.ToString(CultureInfo.InvariantCulture), Raw(r, index));
    }

    [RequiresOriginalAssetsFact]
    public void FusionBombPinsRawIdentityLogicAndPricing()
    {
        var r = Resolve(1081);
        AssertIdentity(r, 163, 6, 1081, "Fusion Bomb", "Energy Bomb Projectors", "!%1",
            "Energy Bomb Launcher.", 227, 0, 6500, 4000, 6);
        AssertRawInt(r, 13, -1);
        // The %1 reference is recorded as a percent reference only; no hull restriction is asserted from it.
        Assert.Equal([1], r.PercentReferences);
        Assert.Empty(r.SkillReferences);
        Assert.Empty(r.MultiItemEntries);
    }

    [RequiresOriginalAssetsFact]
    public void WakeCasterPinsRawIdentityPricingAndTwoMultiItemEntries()
    {
        var r = Resolve(3018);
        AssertIdentity(r, 164, 8, 3018, "Wake Caster", "Defensive Weapons", "", "", 109, 0, 2000, 1500, 4);
        AssertRawInt(r, 13, -1);
        Assert.Equal(2, r.MultiItemEntries.Count);
        Assert.Equal([1082, 5, -25, 0, 135, 0], r.MultiItemEntries[0].RawFields);
        Assert.Equal([1082, -5, -25, 0, 225, 0], r.MultiItemEntries[1].RawFields);
        Assert.Equal([1082, 1082], r.MultiItemEntries.Select(e => e.ItemId));
        // The same six-field entries, read back as raw field text from f[97]..f[108].
        Assert.Equal(["1082", "5", "-25", "0", "135", "0", "1082", "-5", "-25", "0", "225", "0"],
            Enumerable.Range(97, 12).Select(i => Raw(r, i)));
    }

    [RequiresOriginalAssetsFact]
    public void WakeCasterChildPinsRawIdentityPricingAndUnnamedFields()
    {
        var r = Resolve(1082);
        AssertIdentity(r, 165, 6, 1082, "Wake Caster-Child", "ChildProjectiles", "",
            "Defensive system that trails energized pellets behind the triggering vessel", 227, 0, 0, 500, 4);
        AssertRawInt(r, 13, -1);
        // Kept raw: buy 0 with sell 500 is not interpreted as a shop rule.
        Assert.Equal((0, 500), (r.Buy.Value, r.Sell.Value));
        Assert.False(r.Sell.IsNegativeSentinel);
        AssertRawInt(r, 94, -250);
        AssertRawInt(r, 110, 550);
        Assert.Empty(r.MultiItemEntries);
    }

    [RequiresOriginalAssetsFact]
    public void AlloyCreditsPinsRawIdentityAndUnpricedSellSentinel()
    {
        var r = Resolve(44);
        AssertIdentity(r, 168, 1, 44, "Alloy Credits", "Resources", "", "", 53, 0, 0, -1, 0);
        // The -1 sell is kept raw as a sentinel candidate; no unpriced/credit meaning is asserted.
        Assert.True(r.Sell.IsNegativeSentinel);
        Assert.Empty(r.MultiItemEntries);
    }

    [RequiresOriginalAssetsFact]
    public void TradingPostPinsRawIdentityPricingAndUnnamedFields()
    {
        var r = Resolve(45);
        AssertIdentity(r, 169, 7, 45, "Trading Post", "Trading Post", "",
            "Pre Fabricated Trade Outpost", 94, 0, 5000, 5000, 0);
        AssertRawInt(r, 13, -1);
        AssertRawInt(r, 14, 21);
        AssertRawInt(r, 93, 413);
        Assert.Empty(r.MultiItemEntries);
    }

    [RequiresOriginalAssetsFact]
    public void MicroRefineryPinsRawIdentityPricingAndUnnamedFields()
    {
        var r = Resolve(46);
        // Two spaces after "Fabricated", as in the source.
        AssertIdentity(r, 170, 7, 46, "Micro Refinery", "Equipment", "",
            "Pre Fabricated  Refinery.", 94, 2000000, 0, 0, 0);
        AssertRawInt(r, 13, -1);
        AssertRawInt(r, 14, 21);
        AssertRawInt(r, 93, 412);
        Assert.Empty(r.MultiItemEntries);
    }

    [RequiresOriginalAssetsFact]
    public void MixedSixRowsKeepDistinctRawPricingAndHeldConstants()
    {
        var rows = new[] { 1081, 3018, 1082, 44, 45, 46 }.Select(Resolve).ToList();
        Assert.Equal(6, rows.Select(r => r.Id).Distinct().Count());
        Assert.Equal(6, rows.Select(r => r.RowNumber).Distinct().Count());
        Assert.Equal(
            [(6500, 4000, 6), (2000, 1500, 4), (0, 500, 4), (0, -1, 0), (5000, 5000, 0), (0, 0, 0)],
            rows.Select(r => (r.Buy.Value, r.Sell.Value, r.HeldCategory!.CategoryConstant.Value)));
        Assert.Equal([0, 0, 0, 0, 0, 2000000], rows.Select(r => r.Mass.Value));
        // Only the type-8 Wake Caster carries multi-item entries; the other five resolve with none.
        Assert.Equal([0, 2, 0, 0, 0, 0], rows.Select(r => r.MultiItemEntries.Count));
        // The child entry target and the caster are distinct rows, not the same resolution.
        Assert.NotEqual(rows[1].RowNumber, rows[2].RowNumber);
        Assert.Equal("Wake Caster", rows[1].Name);
        Assert.Equal("Wake Caster-Child", rows[2].Name);
    }

    [RequiresOriginalAssetsFact]
    public void DuplicateWakeCasterEntriesAreTwoDistinctEntriesNotOneDuplicated()
    {
        var r = Resolve(3018);
        Assert.Equal(2, r.MultiItemEntries.Count);
        Assert.NotEqual(r.MultiItemEntries[0].RawFields, r.MultiItemEntries[1].RawFields);
        Assert.Equal([5, -5], r.MultiItemEntries.Select(e => e.DeltaX));
        Assert.Equal([135, 225], r.MultiItemEntries.Select(e => e.DeltaAngle));
        // Resolving again does not append or duplicate the entries.
        Assert.Equal(2, Resolve(3018).MultiItemEntries.Count);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolutionOutOfOrderReturnsIdenticalRawValues()
    {
        var firstChild = Resolve(1082);
        var caster = Resolve(3018);
        var secondChild = Resolve(1082);
        var secondCaster = Resolve(3018);
        Assert.Equal(firstChild.Fields.Select(f => f.Value), secondChild.Fields.Select(f => f.Value));
        Assert.Equal(caster.Fields.Select(f => f.Value), secondCaster.Fields.Select(f => f.Value));
        Assert.Equal(caster.MultiItemEntries.Select(e => e.RawFields), secondCaster.MultiItemEntries.Select(e => e.RawFields));
        Assert.Equal((165, 1082, 0, 500), (secondChild.RowNumber, secondChild.Id, secondChild.Buy.Value, secondChild.Sell.Value));
        Assert.Equal((164, 3018, 2000, 1500), (secondCaster.RowNumber, secondCaster.Id, secondCaster.Buy.Value, secondCaster.Sell.Value));
    }

    [RequiresOriginalAssetsFact]
    public void UnknownAndBoundaryIdsAreRejected()
    {
        Assert.Throws<KeyNotFoundException>(() => Resolve(999999));
        Assert.Throws<KeyNotFoundException>(() => Resolve(0));
        Assert.Throws<KeyNotFoundException>(() => Resolve(-1));
        var fusion = Resolve(1081);
        Assert.Equal((163, 1081, 6500), (fusion.RowNumber, fusion.Id, fusion.Buy.Value));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = fusion.Fields[227]);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = fusion.Fields[-1]);
    }

    [Fact]
    public void AssetsAbsentGateSkipsRatherThanPasses()
    {
        var attribute = new RequiresOriginalAssetsFactAttribute();
        Assert.Equal(OriginalAssets.Root == null, attribute.Skip != null);
        if (OriginalAssets.Root == null)
            Assert.NotNull(attribute.Skip);
        else
            Assert.Null(attribute.Skip);
    }

    [RequiresOriginalAssetsFact]
    public void FreshLoadReplayIsStable()
    {
        var first = Resolve(3018);
        var firstFields = first.Fields.Select(f => (f.Index, f.Value)).ToArray();
        var firstEntries = first.MultiItemEntries.Select(e => e.RawFields.ToArray()).ToArray();

        var fresh = OriginalItemReferenceResolver.Load(OriginalAssets.Root!).Resolve(3018);
        Assert.Equal((164, 3018, 2000, 109), (fresh.RowNumber, fresh.Id, fresh.Buy.Value, fresh.FieldCount));
        Assert.Equal([1082, 5, -25, 0, 135, 0], fresh.MultiItemEntries[0].RawFields);
        Assert.Equal([1082, -5, -25, 0, 225, 0], fresh.MultiItemEntries[1].RawFields);
        Assert.Equal(firstFields, fresh.Fields.Select(f => (f.Index, f.Value)));
        Assert.Equal(firstEntries.Select(e => string.Join(",", e)), fresh.MultiItemEntries.Select(e => string.Join(",", e.RawFields)));

        // The first resolver is unchanged by the fresh load.
        Assert.Equal(109, first.FieldCount);
        Assert.Equal(2, first.MultiItemEntries.Count);
        Assert.Equal(firstFields, first.Fields.Select(f => (f.Index, f.Value)));
        Assert.Equal(firstEntries.Select(e => string.Join(",", e)), first.MultiItemEntries.Select(e => string.Join(",", e.RawFields)));
    }
}
