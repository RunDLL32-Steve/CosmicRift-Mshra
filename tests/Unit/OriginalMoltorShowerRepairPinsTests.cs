using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F215–RT-F220: ITM/Rogue_mp.itm rows 145–150 (ids 3014, 3015, 1072, 2017, 39, 40),
/// resolved with the reusable <see cref="OriginalItemReferenceResolver"/> (not modified). Values are raw: the
/// f[20]→[HeldCategory] link, negative sentinels and all other numeric fields are pinned as values only, with no
/// meaning read from them. Asset pairs are structural raw text; BLO archives are never read. The RT-F215–RT-F220
/// catalog checkboxes stay OPEN. Tests are skipped without the pinned original assets.
/// </summary>
public sealed class OriginalMoltorShowerRepairPinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static void AssertCommon(OriginalItemReferences m, string heldReasonSubstring)
    {
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(m.FieldCount, m.Fields.Count);
        Assert.Equal(m.FieldCount, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
        Assert.Empty(m.VehicleReferences);
        Assert.Empty(m.OtherTextFields);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId" or "AmmoOrChild" or "MultiItemEntry" or "ExchangeTargetSkill");
        var held = Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Equal(20, held.FieldIndex);
        Assert.Contains(heldReasonSubstring, held.Reason);
        Assert.NotNull(m.HeldCategory);
    }

    private static void AssertIdentity(OriginalItemReferences m, int row, int type, int id, string name, string category, int fieldCount, string description, int mass, int buy, int sell)
    {
        Assert.Equal(row, m.RowNumber);
        Assert.Equal(type, m.RecordType);
        Assert.Equal(id, m.Id);
        Assert.Equal(name, m.Name);
        Assert.Equal(category, m.Category);
        Assert.Equal(fieldCount, m.FieldCount);
        Assert.Equal(description, m.Description);
        Assert.Equal((7, mass), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, buy), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, sell), (m.Sell.FieldIndex, m.Sell.Value));
    }

    private static void AssertEmptyLogic(OriginalItemReferences m)
    {
        Assert.Equal("", m.LogicRaw);
        Assert.IsType<SkillLogicEmpty>(m.Logic);
        Assert.Empty(m.SkillReferences);
        Assert.Empty(m.PercentReferences);
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
    }

    private static void AssertHeldCategoryZero(OriginalItemReferences m)
    {
        var h = m.HeldCategory!;
        Assert.Equal((20, 0), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        Assert.Null(h.Limit);
    }

    private static void AssertNoProjectileLayout(OriginalItemReferences m)
    {
        Assert.Null(m.AmmoItemRaw);
        Assert.Null(m.ExplodeItemRaw);
        Assert.Null(m.Chain);
        Assert.Null(m.EventString);
    }

    private static void AssertAssetPairs(OriginalItemReferences m, (int First, string Archive, string Member, int[] Ints, int Last)[] expected, int nonNoneCount)
    {
        Assert.Equal(expected.Length, m.AssetPairs.Count);
        Assert.Equal(nonNoneCount, m.AssetPairs.Count(a => !a.IsNone));
        for (var i = 0; i < expected.Length; i++)
        {
            var pair = m.AssetPairs[i];
            Assert.Equal(expected[i].First, pair.FirstFieldIndex);
            Assert.Equal(expected[i].Archive, pair.Archive);
            Assert.Equal(expected[i].Member, pair.Member);
            Assert.Equal(expected[i].Ints, pair.TrailingInts.Select(t => t.Value).ToArray());
            Assert.Equal(expected[i].Last, pair.LastFieldIndex);
        }
    }

    private static void AssertUnresolvedIsHeldCategoryPlusBlo(OriginalItemReferences m, string[] bloRaws)
    {
        Assert.Equal(1 + bloRaws.Length, m.Unresolved.Count);
        Assert.Equal("HeldCategoryMapping", m.Unresolved[0].Kind);
        Assert.Equal(bloRaws, m.Unresolved.Where(u => u.Kind == "BloMember").Select(u => u.Raw).ToArray());
        Assert.Equal(Enumerable.Repeat("BloMember", bloRaws.Length), m.Unresolved.Skip(1).Select(u => u.Kind));
    }

    private static void AssertMultiItemEntries(IReadOnlyList<OriginalMultiItemEntry> entries, int expectedItemId, int expectedChildRow, int expectedChildId)
    {
        Assert.Equal(5, entries.Count);
        for (var k = 0; k < entries.Count; k++)
        {
            var entry = entries[k];
            Assert.Equal(expectedItemId, entry.ItemId);
            Assert.Equal([expectedItemId, 0, 0, 0, 0, 0], entry.RawFields.ToArray());
            Assert.NotNull(entry.Item);
            Assert.Equal(expectedChildRow, entry.Item!.RowNumber);
            Assert.Equal(expectedChildId, entry.Item.Id);
        }
    }

    private static void AssertEntryFieldsOnOwner(OriginalItemReferences owner, IReadOnlyList<OriginalMultiItemEntry> entries)
    {
        for (var k = 0; k < entries.Count; k++)
            for (var t = 0; t < 6; t++)
                Assert.Equal(entries[k].RawFields[t].ToString(), owner.Fields[97 + 6 * k + t].Value);
    }

    private static void AssertSingleReverse(OriginalItemReferences m, string kind, int row, int fieldIndex, int recordId, string recordName)
    {
        var r = Assert.Single(m.ReverseReferences);
        Assert.Equal(kind, r.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(row, r.Row);
        Assert.Equal(fieldIndex, r.FieldIndex);
        Assert.Equal(recordId, r.RecordId);
        Assert.Equal(recordName, r.RecordName);
    }

    [RequiresOriginalAssetsFact]
    public void CommonCoverageForAllSixRows()
    {
        foreach (var (id, reason) in new[]
                 {
                     (3014, "no CFG [HeldCategory] row has id 0"),
                     (3015, "no CFG [HeldCategory] row has id 0"),
                     (1072, "not established"),
                     (2017, "no CFG [HeldCategory] row has id 0"),
                     (39, "no CFG [HeldCategory] row has id 0"),
                     (40, "no CFG [HeldCategory] row has id 0"),
                 })
            AssertCommon(Of(id), reason);
    }

    [RequiresOriginalAssetsFact]
    public void MoltorClusterSm3014()
    {
        var m = Of(3014);
        AssertCommon(m, "no CFG [HeldCategory] row has id 0");
        AssertIdentity(m, 145, 8, 3014, "MoltorClusterSm", "ChildProjectiles", 127, "", 0, 0, 0);
        AssertEmptyLogic(m);
        AssertHeldCategoryZero(m);
        AssertNoProjectileLayout(m);
        AssertMultiItemEntries(m.MultiItemEntries, 1070, 143, 1070);
        AssertEntryFieldsOnOwner(m, m.MultiItemEntries);
        AssertAssetPairs(m, [
            (23, "None", "None", [0, 0, 0, 0, 0, 0], 30),
            (71, "None", "None", [0, 0, 0, 0, 0, 0], 78),
            (79, "None", "None", [0, 0, 0, 0, 0, 1], 86),
            (93, "WeaponSounds", "explode0", [0, 0, 1070, 0, 0, 0], 100),
        ], 1);
        AssertUnresolvedIsHeldCategoryPlusBlo(m, ["WeaponSounds,explode0"]);
        AssertSingleReverse(m, OriginalItemReverseKinds.ExplodeChildOf, 144, 142, 1071, "MoltorShowerMd-Child");
    }

    [RequiresOriginalAssetsFact]
    public void MoltorClusterMd3015()
    {
        var m = Of(3015);
        AssertCommon(m, "no CFG [HeldCategory] row has id 0");
        AssertIdentity(m, 146, 8, 3015, "MoltorClusterMd", "ChildProjectiles", 127, "", 0, 0, 0);
        AssertEmptyLogic(m);
        AssertHeldCategoryZero(m);
        AssertNoProjectileLayout(m);
        AssertMultiItemEntries(m.MultiItemEntries, 1071, 144, 1071);
        AssertEntryFieldsOnOwner(m, m.MultiItemEntries);
        AssertAssetPairs(m, [
            (23, "None", "None", [0, 0, 0, 0, 0, 0], 30),
            (71, "None", "None", [0, 0, 0, 0, 0, 0], 78),
            (79, "None", "None", [0, 0, 0, 0, 0, 1], 86),
            (93, "WeaponSounds", "explode0", [0, 0, 1071, 0, 0, 0], 100),
        ], 1);
        AssertUnresolvedIsHeldCategoryPlusBlo(m, ["WeaponSounds,explode0"]);
        AssertSingleReverse(m, OriginalItemReverseKinds.ExplodeChildOf, 147, 142, 1072, "Moltor Shower Launcher");
    }

    [RequiresOriginalAssetsFact]
    public void MoltorShowerLauncher1072()
    {
        var m = Of(1072);
        AssertCommon(m, "not established");
        AssertIdentity(m, 147, 6, 1072, "Moltor Shower Launcher", "Rocket/Missile Systems", 227,
            "Special type of Grazi Missile Launcher. It fires a large Moltor Stone that bursts into smaller and smaller deadly fragments.",
            0, 17000, 6000);
        Assert.Equal("10|9", m.LogicRaw);
        Assert.Equal([10, 9], m.SkillReferences.Select(r => r.SkillId));
        Assert.Equal(["Zag'Gir", "Zap'Pir"], m.SkillReferences.Select(r => r.Hull!.Name));
        Assert.Empty(m.PercentReferences);
        var h = m.HeldCategory!;
        Assert.Equal((20, 9), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        Assert.NotNull(h.Limit);
        Assert.Equal((9, 2983, 1, 2984, -1), (h.Limit!.CategoryId, h.Limit.LimitLine, h.Limit.Limit, h.Limit.ExtendedLimitLine, h.Limit.ExtendedLimit));
        foreach (var (index, value) in new (int, string)[]
        {
            (13, "-1"), (32, "1"), (33, "0"), (36, "150000"), (54, "400"), (94, "-550"),
            (101, "3500"), (110, "-85"), (115, "50"), (116, "0"), (155, "150"),
            (156, "20000"), (157, "0"), (171, "200"), (172, "550000"), (173, "0"),
        })
            Assert.Equal(value, m.Fields[index].Value);
        Assert.Equal((31, 2017), (m.AmmoItemRaw!.Value.FieldIndex, m.AmmoItemRaw.Value.Value));
        Assert.Equal((142, 3015), (m.ExplodeItemRaw!.Value.FieldIndex, m.ExplodeItemRaw.Value.Value));
        Assert.NotNull(m.EventString);
        Assert.True(m.EventString!.IsEmpty);
        Assert.Equal("", m.Fields[147].Value);
        Assert.NotNull(m.Chain);
        Assert.Equal((148, 4, 2017, "Moltor Stones"), (m.Chain!.Ammo!.RowNumber, m.Chain.Ammo.RecordType, m.Chain.Ammo.Id, m.Chain.Ammo.Name));
        Assert.Single(m.Chain.Children);
        Assert.Equal((146, 8, 3015, "MoltorClusterMd"), (m.Chain.Children[0].RowNumber, m.Chain.Children[0].RecordType, m.Chain.Children[0].Id, m.Chain.Children[0].Name));
        AssertMultiItemEntries(m.Chain.ChildEntries, 1071, 144, 1071);
        AssertAssetPairs(m, [
            (23, "None", "None", [0, 0, 85, 0, 0, 300], 30),
            (71, "None", "None", [0, 0, 0, 0, 0, 0], 78),
            (79, "None", "None", [0, 0, 0, 0, 0, 1], 86),
            (175, "None", "None", [24, 1, 0, 0, 0, 0], 182),
            (183, "WeaponEffects", "MoltorRockHuge", [0, 0, 90, 0, 0, 50], 190),
            (191, "None", "None", [0, 0, 0, 0, 0, 0], 198),
            (199, "WeaponEffects", "MoltorRockHugeTrail", [0, 0, 90, 20, -5, 50], 206),
            (207, "ExplosionEffects", "bombhit2_", [100, -1, 5, 0, 0, 80], 214),
            (215, "WeaponSounds", "bomb5", [4, 0], 218),
            (219, "WeaponSounds", "Explode1", [3, 0], 222),
            (223, "None", "None", [0, 0], 226),
        ], 5);
        AssertUnresolvedIsHeldCategoryPlusBlo(m, [
            "WeaponEffects,MoltorRockHuge", "WeaponEffects,MoltorRockHugeTrail", "ExplosionEffects,bombhit2_",
            "WeaponSounds,bomb5", "WeaponSounds,Explode1",
        ]);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void MoltorStones2017()
    {
        var m = Of(2017);
        AssertCommon(m, "no CFG [HeldCategory] row has id 0");
        AssertIdentity(m, 148, 4, 2017, "Moltor Stones", "Ammo-Rocket/Missile", 31, "Projectiles for the Moltor Shower Launcher.", 0, 95, 85);
        AssertEmptyLogic(m);
        Assert.Equal("-4", m.Fields[13].Value);
        AssertHeldCategoryZero(m);
        AssertNoProjectileLayout(m);
        Assert.Empty(m.MultiItemEntries);
        AssertAssetPairs(m, [(23, "None", "None", [0, 0, 0, 0, 0, 0], 30)], 0);
        AssertUnresolvedIsHeldCategoryPlusBlo(m, []);
        AssertSingleReverse(m, OriginalItemReverseKinds.AmmoOf, 147, 31, 1072, "Moltor Shower Launcher");
    }

    [RequiresOriginalAssetsFact]
    public void MinorRepair39()
    {
        var m = Of(39);
        AssertCommon(m, "no CFG [HeldCategory] row has id 0");
        AssertIdentity(m, 149, 1, 39, "Minor Repair", "Resources", 53, "", 0, 0, 0);
        AssertEmptyLogic(m);
        Assert.Equal("5", m.Fields[33].Value);
        AssertHeldCategoryZero(m);
        AssertNoProjectileLayout(m);
        Assert.Empty(m.MultiItemEntries);
        AssertAssetPairs(m, [(23, "None", "None", [0, 0, 0, 0, 0, 0], 30)], 0);
        AssertUnresolvedIsHeldCategoryPlusBlo(m, []);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void MajorRepair40()
    {
        var m = Of(40);
        AssertCommon(m, "no CFG [HeldCategory] row has id 0");
        AssertIdentity(m, 150, 1, 40, "Major Repair", "Resources", 53, "", 0, 0, 0);
        AssertEmptyLogic(m);
        Assert.Equal("10", m.Fields[33].Value);
        AssertHeldCategoryZero(m);
        AssertNoProjectileLayout(m);
        Assert.Empty(m.MultiItemEntries);
        AssertAssetPairs(m, [(23, "None", "None", [0, 0, 0, 0, 0, 0], 30)], 0);
        AssertUnresolvedIsHeldCategoryPlusBlo(m, []);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void UnknownAndZeroIdsThrow()
    {
        Assert.Throws<KeyNotFoundException>(() => Of(999999));
        Assert.Throws<KeyNotFoundException>(() => Of(0));
        Assert.Throws<KeyNotFoundException>(() => Of(-1));
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolveReturnsStableValues()
    {
        var first = Of(3014);
        var second = Of(3014);
        Assert.NotSame(first, second);
        Assert.Equal(first.RowNumber, second.RowNumber);
        Assert.Equal(first.AssetPairs.Count, second.AssetPairs.Count);
        Assert.Equal(first.MultiItemEntries.Count, second.MultiItemEntries.Count);
        Assert.Equal(first.ReverseReferences.Count, second.ReverseReferences.Count);
        Assert.Equal(Of(40).Fields[33].Value, Of(40).Fields[33].Value);
    }

    [RequiresOriginalAssetsFact]
    public void DuplicateChildEntriesAreAllPinned()
    {
        Assert.Equal(Enumerable.Repeat(1070, 5), Of(3014).MultiItemEntries.Select(e => e.ItemId));
        Assert.Equal(Enumerable.Repeat(1071, 5), Of(3015).MultiItemEntries.Select(e => e.ItemId));
        Assert.Equal(Enumerable.Repeat(1071, 5), Of(1072).Chain!.ChildEntries.Select(e => e.ItemId));
    }

    [RequiresOriginalAssetsFact]
    public void MixedValidAndInvalidResolvesInOrder()
    {
        Assert.Equal(3014, Of(3014).Id);
        Assert.Throws<KeyNotFoundException>(() => Of(999999));
        Assert.Equal(1072, Of(1072).Id);
        Assert.Throws<KeyNotFoundException>(() => Of(0));
        Assert.Equal(39, Of(39).Id);
        Assert.Equal(3014, Of(3014).Id);
    }
}
