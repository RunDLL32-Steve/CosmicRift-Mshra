using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Second blind file for the same ITM rows 80-82 pins (AC11-AC20), written from
/// the H try expected behavior only. Asset-gated; skipped without the pinned
/// original assets.
/// </summary>
public sealed class Blind321By9756909a2
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static int FieldInt(OriginalItemReferences r, int index) =>
        int.Parse(r.Fields[index].Value, CultureInfo.InvariantCulture);

    private static void AssertAssetPair(
        OriginalItemAssetPair pair, int firstFieldIndex, string archive, string member, int[] trailing)
    {
        Assert.Equal(firstFieldIndex, pair.FirstFieldIndex);
        Assert.Equal(archive, pair.Archive);
        Assert.Equal(member, pair.Member);
        Assert.Equal(trailing, pair.TrailingInts.Select(t => t.Value).ToArray());
        Assert.Equal(Enumerable.Range(firstFieldIndex + 2, trailing.Length).ToArray(),
            pair.TrailingInts.Select(t => t.FieldIndex).ToArray());
        Assert.Equal(firstFieldIndex + 1 + trailing.Length, pair.LastFieldIndex);
    }

    [RequiresOriginalAssetsFact]
    public void Rows81And82_HeldCategoryCandidateIsCategoryConstant0WithNullLimit()
    {
        foreach (var id in new[] { 2001, 2002 })
        {
            var r = Resolve(id);
            Assert.NotNull(r.HeldCategory);
            Assert.Equal(20, r.HeldCategory!.CategoryConstant.FieldIndex);
            Assert.Equal(0, r.HeldCategory.CategoryConstant.Value);
            Assert.Null(r.HeldCategory.Limit);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Row80_UnresolvedIsExactlyHeldCategoryMappingAndOneBloMember()
    {
        var r = Resolve(3003);
        Assert.Equal(2, r.Unresolved.Count);
        Assert.Equal("HeldCategoryMapping", r.Unresolved[0].Kind);
        Assert.Equal(20, r.Unresolved[0].FieldIndex);
        Assert.Equal("9", r.Unresolved[0].Raw);
        Assert.Equal("BloMember", r.Unresolved[1].Kind);
        Assert.Equal(94, r.Unresolved[1].FieldIndex);
        Assert.Equal("WeaponSounds,missile2", r.Unresolved[1].Raw);
        Assert.DoesNotContain(r.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void Rows81And82_UnresolvedIsExactlyOneHeldCategoryMappingEach()
    {
        foreach (var id in new[] { 2001, 2002 })
        {
            var r = Resolve(id);
            Assert.Single(r.Unresolved);
            var u = Assert.Single(r.Unresolved);
            Assert.Equal("HeldCategoryMapping", u.Kind);
            Assert.Equal(20, u.FieldIndex);
            Assert.Equal("0", u.Raw);
            Assert.DoesNotContain(r.Unresolved, x => x.Kind is "SkillLogic" or "SkillId" or "BloMember");
        }
    }

    [RequiresOriginalAssetsFact]
    public void Row80_AssetPairsAreExactlyTheFourStructuralPairs()
    {
        var r = Resolve(3003);
        Assert.Equal(4, r.AssetPairs.Count);
        AssertAssetPair(r.AssetPairs[0], 23, "None", "None", [0, 0, 0, 0, 0, 0]);
        AssertAssetPair(r.AssetPairs[1], 71, "None", "None", [0, 0, 0, 0, 0, 0]);
        AssertAssetPair(r.AssetPairs[2], 79, "None", "None", [0, 0, 0, 0, 0, 1]);
        AssertAssetPair(r.AssetPairs[3], 93, "WeaponSounds", "missile2", [0, 0, 1016, 20, 0, 0]);
        Assert.True(r.AssetPairs[0].IsNone);
        Assert.True(r.AssetPairs[1].IsNone);
        Assert.True(r.AssetPairs[2].IsNone);
        Assert.False(r.AssetPairs[3].IsNone);
    }

    [RequiresOriginalAssetsFact]
    public void Rows81And82_AssetPairsAreExactlyTheSingleNonePair()
    {
        foreach (var id in new[] { 2001, 2002 })
        {
            var r = Resolve(id);
            Assert.Single(r.AssetPairs);
            AssertAssetPair(Assert.Single(r.AssetPairs), 23, "None", "None", [0, 0, 0, 0, 0, 0]);
            Assert.True(Assert.Single(r.AssetPairs).IsNone);
        }
    }

    [RequiresOriginalAssetsFact]
    public void AllThreeRows_FieldCoverageSumsToFieldCount()
    {
        var row80 = Resolve(3003);
        Assert.Equal(63, row80.NamedFields.Count);
        Assert.Equal(58, row80.UnnamedFieldIndices.Count);
        Assert.Equal(121, row80.FieldCount);
        Assert.Equal(row80.FieldCount, row80.NamedFields.Count + row80.UnnamedFieldIndices.Count);

        foreach (var id in new[] { 2001, 2002 })
        {
            var r = Resolve(id);
            Assert.Equal(19, r.NamedFields.Count);
            Assert.Equal(12, r.UnnamedFieldIndices.Count);
            Assert.Equal(31, r.FieldCount);
            Assert.Equal(r.FieldCount, r.NamedFields.Count + r.UnnamedFieldIndices.Count);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Rows80And81_HaveNoReverseReferencesDespiteRow80RawF31()
    {
        Assert.Empty(Resolve(3003).ReverseReferences);
        var row81 = Resolve(2001);
        Assert.Equal(2001, FieldInt(Resolve(3003), 31));
        Assert.Empty(row81.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void Row82_IsReferencedOnlyByTheMIRVMissileLauncherAmmoOfEntry()
    {
        var rev = Resolve(2002).ReverseReferences;
        Assert.Single(rev);
        var entry = Assert.Single(rev);
        Assert.Equal(OriginalItemReverseKinds.AmmoOf, entry.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", entry.SourceFile);
        Assert.Equal(6, entry.Row);
        Assert.Equal(31, entry.FieldIndex);
        Assert.Equal(1047, entry.RecordId);
        Assert.Equal("MIRV Missile Launcher", entry.RecordName);
        Assert.Equal("f[31]=2002", entry.Detail);
    }

    [RequiresOriginalAssetsFact]
    public void UnknownId999999_ThrowsKeyNotFoundSynchronouslyAndLeavesPriorResolveUnchanged()
    {
        var first = Resolve(2002);
        Assert.Equal(82, first.RowNumber);
        Assert.Equal(2002, first.Id);
        Assert.Equal(31, first.FieldCount);

        Assert.Throws<KeyNotFoundException>(() => Resolve(999999));

        Assert.Equal(82, first.RowNumber);
        Assert.Equal(2002, first.Id);
        Assert.Equal("MIRV Missiles", first.Name);
        Assert.Equal(85, first.Sell.Value);

        var second = Resolve(2002);
        Assert.Equal(first.RowNumber, second.RowNumber);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.Name, second.Name);
        Assert.Equal(first.Category, second.Category);
        Assert.Equal(first.RecordType, second.RecordType);
        Assert.Equal(first.FieldCount, second.FieldCount);
        Assert.Equal(first.Mass.Value, second.Mass.Value);
        Assert.Equal(first.Buy.Value, second.Buy.Value);
        Assert.Equal(first.Sell.Value, second.Sell.Value);
        Assert.Equal(first.Description, second.Description);
        Assert.Equal(first.ReverseReferences.Count, second.ReverseReferences.Count);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolveOf3003_ReturnsEqualPinsAndLeavesFirstResultUnchanged()
    {
        var first = Resolve(3003);
        var multiCountBefore = first.MultiItemEntries.Count;
        var reverseCountBefore = first.ReverseReferences.Count;
        var firstFieldsBefore = first.Fields.Select(f => f.Value).ToArray();

        var second = Resolve(3003);

        Assert.Equal(80, first.RowNumber);
        Assert.Equal(3003, first.Id);
        Assert.Equal(121, first.FieldCount);
        Assert.Equal(121, first.Fields.Count);
        Assert.Equal(0, first.Mass.Value);
        Assert.Equal(4000, first.Buy.Value);
        Assert.Equal(1500, first.Sell.Value);
        Assert.Equal(4, first.MultiItemEntries.Count);
        Assert.Empty(first.ReverseReferences);

        Assert.Equal(first.RowNumber, second.RowNumber);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.FieldCount, second.FieldCount);
        Assert.Equal(first.Fields.Count, second.Fields.Count);
        Assert.Equal(first.Mass.Value, second.Mass.Value);
        Assert.Equal(first.Buy.Value, second.Buy.Value);
        Assert.Equal(first.Sell.Value, second.Sell.Value);
        Assert.Equal(first.MultiItemEntries.Count, second.MultiItemEntries.Count);
        Assert.Equal(first.ReverseReferences.Count, second.ReverseReferences.Count);

        Assert.Equal(multiCountBefore, first.MultiItemEntries.Count);
        Assert.Equal(reverseCountBefore, first.ReverseReferences.Count);
        Assert.Equal(firstFieldsBefore, first.Fields.Select(f => f.Value).ToArray());
    }
}
