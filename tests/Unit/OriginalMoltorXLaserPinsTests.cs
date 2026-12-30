using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins only for RT-F209..RT-F214: ITM/Rogue_mp.itm rows 139-144 (ids 1068, 2016, 1069, 3013, 1070, 1071)
/// through the existing <see cref="OriginalItemReferenceResolver"/> (not modified). Values come from independent reads of
/// the pinned ITM rows, CFG/rogue.cfg [HeldCategory] lines 2975-2978 and RPG/Rogue.rpg skill ids 5/6/9/10. No gameplay,
/// firing, damage, shop, slot-limit or BLO behaviour is asserted, no BLO archive is read, and no catalog/master box is
/// ticked. Field names from the InfantryOnline emulator parser are upstream-parser names, not original-executable
/// evidence. Asset tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalMoltorXLaserPinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static void AssertIdentity(OriginalItemReferences m, int row, int type, int id, string name, string category,
        string description, string logic, int mass, int buy, int sell, int fieldCount,
        (int Id, string? Hull)[] skills, int[] percents)
    {
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(row, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(type, m.RecordType);
        Assert.Equal(id, m.Id);
        Assert.Equal(name, m.Name);
        Assert.Equal(category, m.Category);
        Assert.Equal(description, m.Description);
        Assert.Equal(logic, m.LogicRaw);
        Assert.Equal(fieldCount, m.FieldCount);
        Assert.Equal(fieldCount, m.Fields.Count);
        Assert.Equal(fieldCount, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
        Assert.Equal((7, mass), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, buy), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, sell), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.False(m.Sell.IsNegativeSentinel);
        Assert.Equal(skills.Select(s => s.Id), m.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(skills.Select(s => s.Hull), m.SkillReferences.Select(s => s.Hull?.Name));
        Assert.Equal(percents, m.PercentReferences);
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
        Assert.Empty(m.VehicleReferences);
        Assert.Empty(m.OtherTextFields);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId" or "AmmoOrChild" or "MultiItemEntry" or "ExchangeTargetSkill");
    }

    private static void AssertHeld(OriginalItemReferences m, int f20, (int CategoryId, int LimitLine, int Limit, int ExtendedLimitLine, int ExtendedLimit)? limit)
    {
        Assert.NotNull(m.HeldCategory);
        Assert.Equal((20, f20), (m.HeldCategory!.CategoryConstant.FieldIndex, m.HeldCategory.CategoryConstant.Value));
        if (limit is null)
        {
            Assert.Null(m.HeldCategory.Limit);
        }
        else
        {
            Assert.Equal(limit.Value, (m.HeldCategory.Limit!.CategoryId, m.HeldCategory.Limit.LimitLine, m.HeldCategory.Limit.Limit,
                m.HeldCategory.Limit.ExtendedLimitLine, m.HeldCategory.Limit.ExtendedLimit));
        }
        var entry = Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Equal(20, entry.FieldIndex);
        Assert.Contains("not established", entry.Reason);
        if (limit is null)
            Assert.StartsWith("no CFG [HeldCategory] row has id 0", entry.Reason);
    }

    private static OriginalWeaponChain AssertType6(OriginalItemReferences m, int ammo, int explode)
    {
        Assert.Equal((31, ammo), (m.AmmoItemRaw!.Value.FieldIndex, m.AmmoItemRaw.Value.Value));
        Assert.Equal((142, explode), (m.ExplodeItemRaw!.Value.FieldIndex, m.ExplodeItemRaw.Value.Value));
        Assert.NotNull(m.EventString);
        Assert.True(m.EventString!.IsEmpty);
        Assert.Equal("", m.Fields[147].Value);
        Assert.NotNull(m.Chain);
        return m.Chain!;
    }

    private static void AssertPairs(OriginalItemReferences m, (int First, string Archive, string Member, string Trailing)[] expected, int nonNone, int last)
    {
        Assert.Equal(expected.Length, m.AssetPairs.Count);
        Assert.Equal(expected.Select(e => (e.First, e.Archive, e.Member, e.Trailing)),
            m.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value.ToString())))));
        Assert.Equal(nonNone, m.AssetPairs.Count(a => !a.IsNone));
        Assert.Equal(last, m.AssetPairs[^1].LastFieldIndex);
        Assert.Equal(expected.Where(e => e.Archive != "None" || e.Member != "None").Select(e => $"{e.Archive},{e.Member}"),
            m.Unresolved.Where(u => u.Kind == "BloMember").Select(u => u.Raw));
        Assert.Equal(1 + nonNone, m.Unresolved.Count);
        Assert.All(m.Unresolved, u => Assert.True(u.Kind is "HeldCategoryMapping" or "BloMember", u.Kind));
    }

    private static void AssertReverse(OriginalItemReferences m, (string Kind, int Row, int? FieldIndex, int RecordId, string RecordName)[] expected)
    {
        Assert.Equal(expected.Select(e => (e.Kind, "ITM/Rogue_mp.itm", e.Row, e.FieldIndex, (int?)e.RecordId, e.RecordName)),
            m.ReverseReferences.Select(r => (r.Kind, r.SourceFile, r.Row, r.FieldIndex, r.RecordId, r.RecordName)));
    }

    [RequiresOriginalAssetsFact]
    public void CommonCoverageAllSixRows()
    {
        (int Id, int Row, int Type, int FieldCount)[] table =
        [
            (1068, 139, 6, 227), (2016, 140, 4, 31), (1069, 141, 6, 227),
            (3013, 142, 8, 109), (1070, 143, 6, 227), (1071, 144, 6, 227),
        ];
        var seenRows = new HashSet<int>();
        foreach (var (id, row, type, fieldCount) in table)
        {
            var m = Resolve(id);
            Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
            Assert.Equal(row, m.RowNumber);
            Assert.True(seenRows.Add(row));
            Assert.Equal("v57", m.VersionToken);
            Assert.Equal(type, m.RecordType);
            Assert.Equal(id, m.Id);
            Assert.Equal(fieldCount, m.FieldCount);
            Assert.Equal(fieldCount, m.Fields.Count);
            Assert.Equal(fieldCount, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
            Assert.Empty(m.VehicleReferences);
            Assert.Empty(m.OtherTextFields);
            Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId" or "AmmoOrChild" or "MultiItemEntry" or "ExchangeTargetSkill");
            var held = Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping");
            Assert.Equal(20, held.FieldIndex);
            Assert.Contains("not established", held.Reason);
            if (type == 6)
            {
                Assert.NotNull(m.EventString);
                Assert.True(m.EventString!.IsEmpty);
                Assert.Equal("", m.Fields[147].Value);
            }
        }
        Assert.Equal(6, seenRows.Count);
    }

    [RequiresOriginalAssetsFact]
    public void MoltorCannon1068()
    {
        var m = Resolve(1068);
        AssertIdentity(m, 139, 6, 1068, "Moltor Cannon", "Cannon",
            "Cannon firing chunks of moltor charged mineral.", "(5|6|9|10)!%1", 0, 5000, 3500, 227,
            [(5, "Rak'Kir"), (6, "Rip'Pir"), (9, "Zap'Pir"), (10, "Zag'Gir")], [1]);
        AssertHeld(m, 5, (5, 2975, 1, 2976, -1));
        var chain = AssertType6(m, 2016, 0);
        Assert.False(chain.AmmoIsSelf);
        Assert.Equal((140, 4, 2016, "Moltor Rocks"), (chain.Ammo!.RowNumber, chain.Ammo.RecordType, chain.Ammo.Id, chain.Ammo.Name));
        Assert.Empty(chain.Children);
        Assert.Empty(chain.ChildEntries);
        Assert.Empty(m.MultiItemEntries);
        AssertPairs(m, [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"), (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"), (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "WeaponEffects", "MoltorRock", "0, 0, 5, 5, 0, 0"), (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "WeaponEffects", "MoltorRockTrail", "0, 0, 5, 5, -20, 25"), (207, "ExplosionEffects", "bombHit0b", "0, 0, 0, 5, 0, 0"),
            (215, "WeaponSounds", "gun5", "4, 0"), (219, "WeaponSounds", "explode0", "3, 0"), (223, "None", "None", "0, 0")], 5, 226);
        AssertReverse(m, [
            (OriginalItemReverseKinds.MultiItemEntryOf, 142, 97, 3013, "Dual Moltor Cannon"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 142, 103, 3013, "Dual Moltor Cannon")]);
    }

    [RequiresOriginalAssetsFact]
    public void MoltorRocks2016()
    {
        var m = Resolve(2016);
        AssertIdentity(m, 140, 4, 2016, "Moltor Rocks", "Ammo-Projectile",
            "Special rocks that can absorb moltor core energy turning them into deadly projectiles.", "", 0, 2, 2, 31, [], []);
        AssertHeld(m, 0, null);
        Assert.Null(m.AmmoItemRaw);
        Assert.Null(m.ExplodeItemRaw);
        Assert.Null(m.Chain);
        Assert.Null(m.EventString);
        Assert.Empty(m.MultiItemEntries);
        AssertPairs(m, [(23, "None", "None", "0, 0, 0, 0, 0, 0")], 0, 30);
        AssertReverse(m, [(OriginalItemReverseKinds.AmmoOf, 139, 31, 1068, "Moltor Cannon")]);
    }

    [RequiresOriginalAssetsFact]
    public void XLaser1069()
    {
        var m = Resolve(1069);
        AssertIdentity(m, 141, 6, 1069, "X-Laser", "Beam Weapons",
            "High output energy beam. Powerful and it can fire through intervening objects. Uses a lot of energy, however.",
            "", 0, 10000, 7500, 227, [], []);
        AssertHeld(m, 6, (6, 2977, 1, 2978, -1));
        var chain = AssertType6(m, 0, 0);
        Assert.False(chain.AmmoIsSelf);
        Assert.Null(chain.Ammo);
        Assert.Empty(chain.Children);
        Assert.Empty(chain.ChildEntries);
        Assert.Empty(m.MultiItemEntries);
        AssertPairs(m, [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"), (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"), (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "None", "None", "0, 0, 0, 0, 0, 0"), (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "WeaponEffects", "BeamTrail", "0, 0, 45, 20, 0, 15"), (207, "ExplosionEffects", "bombhit3a", "0, 0, 45, 20, 0, 45"),
            (215, "WeaponSounds2", "EnergyWeaponA", "4, 0"), (219, "WeaponSounds", "ebomb2", "3, 0"), (223, "None", "None", "0, 0")], 4, 226);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void DualMoltorCannon3013()
    {
        var m = Resolve(3013);
        AssertIdentity(m, 142, 8, 3013, "Dual Moltor Cannon", "Cannon", "Dual Moltor Cannon",
            "10|9", 0, 8500, 6000, 109, [(10, "Zag'Gir"), (9, "Zap'Pir")], []);
        AssertHeld(m, 5, (5, 2975, 1, 2976, -1));
        Assert.Null(m.AmmoItemRaw);
        Assert.Null(m.ExplodeItemRaw);
        Assert.Null(m.Chain);
        Assert.Null(m.EventString);
        int[][] expected = [[1068, 20, 0, 0, 0, 0], [1068, -20, 0, 0, 0, 0]];
        Assert.Equal(2, m.MultiItemEntries.Count);
        Assert.Equal(expected.Select(e => e.ToArray()), m.MultiItemEntries.Select(e => e.RawFields.ToArray()));
        Assert.Equal([1068, 1068], m.MultiItemEntries.Select(e => e.ItemId));
        Assert.Equal([20, -20], m.MultiItemEntries.Select(e => e.DeltaX));
        Assert.All(m.MultiItemEntries, e =>
        {
            Assert.NotNull(e.Item);
            Assert.Equal((139, 1068), (e.Item!.RowNumber, e.Item.Id));
            Assert.Equal(0, e.DeltaY);
            Assert.Equal(0, e.DeltaZ);
            Assert.Equal(0, e.DeltaAngle);
            Assert.Equal(0, e.MultiLinkMode);
        });
        AssertPairs(m, [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"), (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"), (93, "WeaponSounds", "gun5", "2, 0, 1068, 20, 0, 0")], 1, 100);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void MoltorShowerSmChild1070()
    {
        var m = Resolve(1070);
        AssertIdentity(m, 143, 6, 1070, "MoltorShowerSm-Child", "ChildProjectiles", "", "", 0, 0, 0, 227, [], []);
        AssertHeld(m, 5, (5, 2975, 1, 2976, -1));
        var chain = AssertType6(m, 0, 0);
        Assert.False(chain.AmmoIsSelf);
        Assert.Null(chain.Ammo);
        Assert.Empty(chain.Children);
        Assert.Empty(chain.ChildEntries);
        Assert.Empty(m.MultiItemEntries);
        AssertPairs(m, [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"), (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"), (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "WeaponEffects", "MoltorRock", "0, 0, 95, 5, 0, 0"), (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "WeaponEffects", "MoltorRockTrail", "0, 0, 95, 5, -20, 25"), (207, "ExplosionEffects", "bombHit0b", "0, 0, 95, 5, 0, 0"),
            (215, "WeaponSounds", "gun5", "4, 0"), (219, "WeaponSounds", "explode0", "3, 0"), (223, "None", "None", "0, 0")], 5, 226);
        AssertReverse(m, [
            (OriginalItemReverseKinds.MultiItemEntryOf, 145, 97, 3014, "MoltorClusterSm"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 145, 103, 3014, "MoltorClusterSm"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 145, 109, 3014, "MoltorClusterSm"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 145, 115, 3014, "MoltorClusterSm"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 145, 121, 3014, "MoltorClusterSm")]);
    }

    [RequiresOriginalAssetsFact]
    public void MoltorShowerMdChild1071()
    {
        var m = Resolve(1071);
        AssertIdentity(m, 144, 6, 1071, "MoltorShowerMd-Child", "ChildProjectiles", "", "", 0, 0, 0, 227, [], []);
        AssertHeld(m, 5, (5, 2975, 1, 2976, -1));
        var chain = AssertType6(m, 0, 3014);
        Assert.False(chain.AmmoIsSelf);
        Assert.Null(chain.Ammo);
        var child = Assert.Single(chain.Children);
        Assert.Equal((145, 8, 3014, "MoltorClusterSm"), (child.RowNumber, child.RecordType, child.Id, child.Name));
        Assert.Equal(5, chain.ChildEntries.Count);
        Assert.All(chain.ChildEntries, e =>
        {
            Assert.Equal(1070, e.ItemId);
            Assert.Equal(new[] { 1070, 0, 0, 0, 0, 0 }, e.RawFields);
            Assert.NotNull(e.Item);
            Assert.Equal(1070, e.Item!.Id);
            Assert.Equal(0, e.DeltaX);
            Assert.Equal(0, e.DeltaY);
            Assert.Equal(0, e.DeltaZ);
            Assert.Equal(0, e.DeltaAngle);
            Assert.Equal(0, e.MultiLinkMode);
        });
        foreach (var k in Enumerable.Range(0, 5))
            for (var t = 0; t < 6; t++)
                Assert.Equal(new[] { 1070, 0, 0, 0, 0, 0 }[t].ToString(), child.Record.Fields[97 + 6 * k + t].Value);
        Assert.Empty(m.MultiItemEntries);
        AssertPairs(m, [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"), (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"), (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "WeaponEffects", "MoltorRockBig", "0, 0, 95, 5, 0, 0"), (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "WeaponEffects", "MoltorRockBigTrail", "0, 0, 95, 5, -20, 25"), (207, "ExplosionEffects", "bombHit0b", "0, 0, 95, 5, 0, 0"),
            (215, "WeaponSounds", "gun5", "4, 0"), (219, "WeaponSounds", "explode0", "3, 0"), (223, "None", "None", "0, 0")], 5, 226);
        AssertReverse(m, [
            (OriginalItemReverseKinds.MultiItemEntryOf, 146, 97, 3015, "MoltorClusterMd"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 146, 103, 3015, "MoltorClusterMd"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 146, 109, 3015, "MoltorClusterMd"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 146, 115, 3015, "MoltorClusterMd"),
            (OriginalItemReverseKinds.MultiItemEntryOf, 146, 121, 3015, "MoltorClusterMd")]);
    }

    [RequiresOriginalAssetsFact]
    public void MixedLayoutsAndZeroSentinelsDoNotCrossResolve()
    {
        var cannon = Resolve(1068);
        var rocks = Resolve(2016);
        var dual = Resolve(3013);
        var showerMd = Resolve(1071);
        Assert.Equal(2016, cannon.Chain!.Ammo!.Id);
        Assert.Null(rocks.Chain);
        Assert.DoesNotContain(rocks.ReverseReferences, r => r.Row == 142);
        Assert.Null(dual.Chain);
        Assert.Equal(2, dual.MultiItemEntries.Count);
        Assert.Null(showerMd.Chain!.Ammo);
        Assert.Equal(3014, showerMd.ExplodeItemRaw!.Value.Value);
        Assert.Single(showerMd.Chain.Children);
        foreach (var id in new[] { 1069, 1070 })
        {
            var m = Resolve(id);
            Assert.Equal(0, m.AmmoItemRaw!.Value.Value);
            Assert.Null(m.Chain!.Ammo);
            Assert.Empty(m.Chain.Children);
        }
    }

    [RequiresOriginalAssetsFact]
    public void NoDuplicateEntriesWithinAnyRow()
    {
        foreach (var id in new[] { 1068, 2016, 1069, 3013, 1070, 1071 })
        {
            var m = Resolve(id);
            Assert.Equal(m.SkillReferences.Count, m.SkillReferences.Select(s => s.SkillId).Distinct().Count());
            Assert.Equal(m.PercentReferences.Count, m.PercentReferences.Distinct().Count());
            Assert.Equal(m.AssetPairs.Count, m.AssetPairs.Select(a => a.FirstFieldIndex).Distinct().Count());
            Assert.Equal(m.ReverseReferences.Count, m.ReverseReferences.Select(r => (r.Row, r.FieldIndex)).Distinct().Count());
        }
        Assert.Equal(2, Resolve(3013).MultiItemEntries.Select(e => e.DeltaX).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolveInDifferentOrderReturnsSamePins()
    {
        static (int First, string Archive, string Member, int Last, string Trailing)[] Pairs(OriginalItemReferences m) =>
            m.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, a.LastFieldIndex,
                string.Join(", ", a.TrailingInts.Select(i => i.Value.ToString())))).ToArray();
        static (string Kind, int? FieldIndex, string Raw, string Reason)[] Unresolved(OriginalItemReferences m) =>
            m.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw, u.Reason)).ToArray();

        var first = Resolve(1071);
        var firstPairs = Pairs(first);
        var firstUnresolved = Unresolved(first);
        var cannon = Resolve(1068);
        var second = Resolve(1071);
        Assert.Equal((144, 6, 1071, "MoltorShowerMd-Child", 227, 6, 3014),
            (first.RowNumber, first.RecordType, first.Id, first.Name, first.FieldCount, first.Unresolved.Count, first.ExplodeItemRaw!.Value.Value));
        Assert.Equal((144, 6, 1071, "MoltorShowerMd-Child", 227, 6, 3014),
            (second.RowNumber, second.RecordType, second.Id, second.Name, second.FieldCount, second.Unresolved.Count, second.ExplodeItemRaw!.Value.Value));
        Assert.Equal(1, first.Unresolved.Count(u => u.Kind == "HeldCategoryMapping"));
        Assert.Equal(5, first.Unresolved.Count(u => u.Kind == "BloMember"));
        // Full AssetPairs (incl. LastFieldIndex and trailing ints) and full Unresolved must match,
        // and the second resolve must not mutate the first result.
        Assert.Equal(firstPairs, Pairs(second));
        Assert.Equal(firstUnresolved, Unresolved(second));
        Assert.Equal(firstPairs, Pairs(first));
        Assert.Equal(firstUnresolved, Unresolved(first));
        Assert.Equal((139, 1068, "(5|6|9|10)!%1"), (cannon.RowNumber, cannon.Id, cannon.LogicRaw));
        Assert.Equal(Resolve(1068).LogicRaw, cannon.LogicRaw);
    }

    [RequiresOriginalAssetsFact]
    public void InvalidIdsThrowAndNoInventedUnresolvedKinds()
    {
        var prior = Resolve(1068);
        var priorPairs = prior.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, a.LastFieldIndex,
            string.Join(", ", a.TrailingInts.Select(i => i.Value.ToString())))).ToArray();
        var priorUnresolved = prior.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw, u.Reason)).ToArray();
        var priorHead = (prior.RowNumber, prior.RecordType, prior.Id, prior.Name, prior.FieldCount, prior.LogicRaw);
        Assert.Throws<KeyNotFoundException>(() => Resolve(0));
        Assert.Throws<KeyNotFoundException>(() => Resolve(-1));
        Assert.Throws<KeyNotFoundException>(() => Resolve(999999));
        Assert.Throws<KeyNotFoundException>(() => Resolve(int.MaxValue));
        // The prior result held before the throws must be unchanged.
        Assert.Equal(priorHead, (prior.RowNumber, prior.RecordType, prior.Id, prior.Name, prior.FieldCount, prior.LogicRaw));
        Assert.Equal(priorPairs, prior.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, a.LastFieldIndex,
            string.Join(", ", a.TrailingInts.Select(i => i.Value.ToString())))).ToArray());
        Assert.Equal(priorUnresolved, prior.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw, u.Reason)).ToArray());
        foreach (var id in new[] { 1068, 2016, 1069, 3013, 1070, 1071 })
        {
            var m = Resolve(id);
            Assert.All(m.Unresolved, u => Assert.True(u.Kind is "HeldCategoryMapping" or "BloMember", u.Kind));
            if (m.LogicRaw == "")
            {
                Assert.Empty(m.SkillReferences);
                Assert.Empty(m.PercentReferences);
            }
        }
        Assert.Null(Resolve(2016).HeldCategory!.Limit);
    }
}
