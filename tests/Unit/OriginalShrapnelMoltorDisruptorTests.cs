using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins only for RT-F172..RT-F177: ITM/Rogue_mp.itm rows 102-107 (ids 1050, 2009, 1051, 1053, 1054, 2010)
/// through the existing <see cref="OriginalItemReferenceResolver"/> (not modified). Raw values only; no firing, burst,
/// disable, missile, shop or persistence behaviour is asserted, and no catalog/master box is ticked. Field names from
/// the InfantryOnline emulator parser are upstream-parser names, not original-executable evidence. BLO archives/members
/// are not read. Asset tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalShrapnelMoltorDisruptorTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));
    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);
    private static int Raw(OriginalItemReferences m, int index) => m.Item.Record.Int(index).Value;

    private static void AssertCommon(OriginalItemReferences m, int row, int type, int id, string name, string category,
        string description, string logic, int buy, int sell, int fieldCount, int f13, (int Id, string? Hull)[] skills, int[] percents)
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
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, buy), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, sell), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.False(m.Sell.IsNegativeSentinel);
        Assert.Equal(f13, Raw(m, 13));
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Equal(skills.Select(s => s.Id), m.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(skills.Select(s => s.Hull), m.SkillReferences.Select(s => s.Hull?.Name));
        Assert.Equal(percents, m.PercentReferences);
    }

    private static void AssertHeld(OriginalItemReferences m, int f20, int? categoryId, int? limitLine, int? limit, int? extended)
    {
        Assert.NotNull(m.HeldCategory);
        Assert.Equal((20, f20), (m.HeldCategory!.CategoryConstant.FieldIndex, m.HeldCategory.CategoryConstant.Value));
        if (categoryId is null)
        {
            Assert.Null(m.HeldCategory.Limit);
        }
        else
        {
            Assert.Equal((categoryId.Value, limitLine!.Value, limit!.Value, extended!.Value),
                (m.HeldCategory.Limit!.CategoryId, m.HeldCategory.Limit.LimitLine, m.HeldCategory.Limit.Limit, m.HeldCategory.Limit.ExtendedLimit));
        }
        var entry = Assert.Single(m.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Equal(20, entry.FieldIndex);
        Assert.Contains("not established", entry.Reason);
    }

    private static void AssertPairs(OriginalItemReferences m, (int First, string Archive, string Member, string Trailing)[] expected, int last)
    {
        Assert.Equal(expected.Length, m.AssetPairs.Count);
        Assert.Equal(expected.Select(e => (e.First, e.Archive, e.Member, e.Trailing)),
            m.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value.ToString())))));
        Assert.Equal(last, m.AssetPairs[^1].LastFieldIndex);
        foreach (var pair in m.AssetPairs.Where(a => !a.IsNone))
            Assert.Contains(m.Unresolved, u => u.Kind == "BloMember" && u.Raw == $"{pair.Archive},{pair.Member}");
    }

    private static void AssertSharedType6(OriginalItemReferences m)
    {
        Assert.NotNull(m.AmmoItemRaw);
        Assert.NotNull(m.ExplodeItemRaw);
        Assert.Equal(31, m.AmmoItemRaw!.Value.FieldIndex);
        Assert.Equal(142, m.ExplodeItemRaw!.Value.FieldIndex);
        Assert.NotNull(m.EventString);
        Assert.True(m.EventString!.IsEmpty);
        Assert.Equal("", m.Fields[147].Value);
        foreach (var (i, v) in new[] { (17, 44800), (18, 1), (54, 150), (55, 150), (56, -1), (58, 0), (59, 0), (62, 0), (103, 1000), (120, 72), (121, 300), (123, 20), (125, 50), (129, 72), (130, 0), (131, 0), (132, 0), (133, 0), (141, -1), (148, 1), (174, 2), (193, 0), (217, 4), (221, 3), (225, 0) })
            Assert.Equal(v, Raw(m, i));
    }

    private static void AssertDistinguishing(OriginalItemReferences m, int ammo, int f94, int f101, int f110, int f119, int[] f134, int explode, int f146, int f171, int f172, int f187, int? f190 = null)
    {
        Assert.Equal(ammo, m.AmmoItemRaw!.Value.Value);
        Assert.Equal(explode, m.ExplodeItemRaw!.Value.Value);
        Assert.Equal((f94, f101, f110, f119), (Raw(m, 94), Raw(m, 101), Raw(m, 110), Raw(m, 119)));
        Assert.Equal(f134, new[] { Raw(m, 134), Raw(m, 135), Raw(m, 136), Raw(m, 137), Raw(m, 138) });
        Assert.Equal((f146, f171, f172, f187), (Raw(m, 146), Raw(m, 171), Raw(m, 172), Raw(m, 187)));
        Assert.Equal(f190 ?? 0, Raw(m, 190));
    }

    [RequiresOriginalAssetsFact]
    public void ShrapnelMissileLauncher()
    {
        var m = Resolve(1050);
        AssertCommon(m, 102, 6, 1050, "Shrapnel Missile Launcher", "Rocket/Missile Systems",
            "Launch System firing a heavy rocket loaded with a warhead that bursts into deadly fragments.", "", 7000, 2250, 227, -1, [], []);
        AssertHeld(m, 9, 9, 2983, 1, -1);
        AssertSharedType6(m);
        AssertDistinguishing(m, 2009, -550, 3500, -2000, 10, [0, 0, 0, 0, 0], 3011, 150, 100, 550000, 15);
        Assert.Equal(2009, m.Chain!.Ammo!.Id);
        Assert.Equal([3011], m.Chain.Children.Select(c => c.Id));
        Assert.Equal(10, m.Chain.ChildEntries.Count);
        Assert.All(m.Chain.ChildEntries, e => Assert.Equal(1057, e.ItemId));
        Assert.False(m.Chain.AmmoIsSelf);
        AssertPairs(m, [
            (23, "None", "None", "0, 0, 85, 0, 0, 300"), (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"), (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "TerranWeapons", "TerranMissileA", "0, 0, 15, 0, 0, 0"), (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "contrail2", "0, 0, 25, -5, -5, 75"), (207, "ExplosionEffects", "bombHit1_", "0, 0, 25, 0, 0, 80"),
            (215, "WeaponSounds", "missile2", "4, 0"), (219, "WeaponSounds", "Explode1", "3, 0"), (223, "None", "None", "0, 0")], 226);
    }

    [RequiresOriginalAssetsFact]
    public void ShrapnelMissilesAmmo()
    {
        var m = Resolve(2009);
        AssertCommon(m, 103, 4, 2009, "Shrapnel Missiles", "Ammo-Rocket/Missile", "Rockets for the Shrapnel Missile Launcher.", "", 65, 50, 31, -12, [], []);
        AssertHeld(m, 0, null, null, null, null);
        Assert.Null(m.AmmoItemRaw); Assert.Null(m.ExplodeItemRaw); Assert.Null(m.Chain); Assert.Null(m.EventString);
        Assert.Empty(m.MultiItemEntries); Assert.Empty(m.OtherTextFields);
        var rev = Assert.Single(m.ReverseReferences);
        Assert.Equal((OriginalItemReverseKinds.AmmoOf, 102, 31, 1050), (rev.Kind, rev.Row, rev.FieldIndex, rev.RecordId));
        AssertPairs(m, [(23, "None", "None", "0, 0, 0, 0, 0, 0")], 30);
    }

    [RequiresOriginalAssetsFact]
    public void DisruptorProjector()
    {
        var m = Resolve(1051);
        AssertCommon(m, 104, 6, 1051, "Disruptor Projector", "Special Weapons",
            "A special Particle Beam weapon that will disable a targets ability to recharge their energy systems.", "(6|11|2)&!%1", 5000, 3500, 227, -1, [(6, "Rip'Pir"), (11, "Tarthist"), (2, "Asp")], [1]);
        AssertHeld(m, 6, 6, 2977, 1, -1);
        AssertSharedType6(m);
        AssertDistinguishing(m, 0, 550, 3500, 2000, 1, [56, 400, 0, 0, 0], 0, 100, 75, 650000, 65);
        Assert.NotNull(m.Chain); Assert.Null(m.Chain!.Ammo); Assert.Empty(m.Chain.Children); Assert.Empty(m.Chain.ChildEntries);
        AssertPairs(m, [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"), (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"), (175, "WeaponEffects", "BeamTrail", "0, 0, 65, 0, 0, 15"),
            (183, "None", "None", "0, 0, 65, 20, -5, 0"), (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "WeaponEffects", "BeamTrail", "0, 0, 65, 15, -5, 50"), (207, "ExplosionEffects", "laserHit", "100, -1, 15, 15, 0, 0"),
            (215, "WeaponSounds", "bomb3", "4, 0"), (219, "WeaponSounds", "Explode1", "3, 0"), (223, "None", "None", "0, 0")], 226);
    }

    [RequiresOriginalAssetsFact]
    public void BioPulseBomb()
    {
        var m = Resolve(1053);
        AssertCommon(m, 105, 6, 1053, "BioPulse Bomb", "Energy Bomb Projectors",
            "High Powered but slow firing energy weapon used by the Skithzar to bomb installations and tear down shields.", "(3|1)&!%1", 6000, 4000, 227, -1, [(3, "Kragath"), (1, "Skithist")], [1]);
        AssertHeld(m, 6, 6, 2977, 1, -1);
        AssertSharedType6(m);
        AssertDistinguishing(m, 0, 1000, 2000, -2000, 6, [150, 50, 0, 50, 0], 0, 150, 150, 850000, 30);
        Assert.NotNull(m.Chain); Assert.Null(m.Chain!.Ammo); Assert.Empty(m.Chain.Children); Assert.Empty(m.Chain.ChildEntries);
        AssertPairs(m, [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"), (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"), (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "WeaponEffects", "EnergyBoltC", "0, 0, 30, 5, -5, 0"), (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "purpletrail", "0, 0, 30, -20, -10, 50"), (207, "ExplosionEffects", "bombHit0_", "100, -1, 20, 5, -5, 0"),
            (215, "WeaponSounds", "bomb3", "4, 0"), (219, "WeaponSounds", "Explode1", "3, 0"), (223, "None", "None", "0, 0")], 226);
    }

    [RequiresOriginalAssetsFact]
    public void MoltorCrystalLauncher()
    {
        var m = Resolve(1054);
        AssertCommon(m, 106, 6, 1054, "Moltor Crystal Launcher", "Rocket/Missile Systems",
            "Special type of Grazi Missile Launcher. It fires a large crystalline structure charged with moltor core energy.", "6", 12000, 3000, 227, -1, [(6, "Rip'Pir")], []);
        AssertHeld(m, 9, 9, 2983, 1, -1);
        AssertSharedType6(m);
        AssertDistinguishing(m, 2010, -550, 3000, -2000, 10, [0, 0, 0, 0, 0], 0, 150, 200, 900000, 5, f190: 33);
        Assert.Equal(2010, m.Chain!.Ammo!.Id);
        Assert.Empty(m.Chain.Children); Assert.Empty(m.Chain.ChildEntries);
        Assert.False(m.Chain.AmmoIsSelf);
        AssertPairs(m, [
            (23, "None", "None", "0, 0, 85, 0, 0, 300"), (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"), (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "WeaponEffects", "CrystalMissile", "0, 0, 5, 0, 0, 33"), (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "thrust2", "0, 0, 5, 20, -5, 75"), (207, "ExplosionEffects", "bombhit2_", "100, -1, 5, 0, 0, 80"),
            (215, "WeaponSounds", "bomb5", "4, 0"), (219, "WeaponSounds", "Explode1", "3, 0"), (223, "None", "None", "0, 0")], 226);
    }

    [RequiresOriginalAssetsFact]
    public void MoltorCrystalsAmmo()
    {
        var m = Resolve(2010);
        AssertCommon(m, 107, 4, 2010, "Moltor Crystals", "Ammo-Rocket/Missile", "Projectiles for the Moltor Crystal Launcher.", "", 65, 60, 31, -7, [], []);
        AssertHeld(m, 0, null, null, null, null);
        Assert.Null(m.AmmoItemRaw); Assert.Null(m.ExplodeItemRaw); Assert.Null(m.Chain); Assert.Null(m.EventString);
        Assert.Empty(m.MultiItemEntries); Assert.Empty(m.OtherTextFields);
        var rev = Assert.Single(m.ReverseReferences);
        Assert.Equal((OriginalItemReverseKinds.AmmoOf, 106, 31, 1054), (rev.Kind, rev.Row, rev.FieldIndex, rev.RecordId));
        AssertPairs(m, [(23, "None", "None", "0, 0, 0, 0, 0, 0")], 30);
    }
}
