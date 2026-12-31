using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F160-RT-F165 (ITM/Rogue_mp.itm rows 90-95) through the unmodified
/// <see cref="OriginalItemReferenceResolver"/>. Raw values only; no behaviour, no BLO reading.
/// Field names from the InfantryOnline emulator parser are upstream-parser names, not original-executable evidence.
/// </summary>
public sealed class OriginalScrapPowerHeavyDeathRayPinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static void AssertCommon(OriginalItemReferences p, int row, int type, int fieldCount, int id,
        string name, string category, string description, int mass, int buy, int sell, bool sellSentinel)
    {
        Assert.Equal("ITM/Rogue_mp.itm", p.SourceFile);
        Assert.Equal(row, p.RowNumber);
        Assert.Equal("v57", p.VersionToken);
        Assert.Equal(type, p.RecordType);
        Assert.Equal(fieldCount, p.FieldCount);
        Assert.Equal(fieldCount, p.Fields.Count);
        Assert.Equal(id, p.Id);
        Assert.Equal(name, p.Name);
        Assert.Equal(category, p.Category);
        Assert.Equal(description, p.Description);
        Assert.Equal((7, mass), (p.Mass.FieldIndex, p.Mass.Value));
        Assert.Equal((8, buy), (p.Buy.FieldIndex, p.Buy.Value));
        Assert.Equal((15, sell), (p.Sell.FieldIndex, p.Sell.Value));
        Assert.Equal(sellSentinel, p.Sell.IsNegativeSentinel);
        Assert.Null(p.ExchangeLogicCopy);
        Assert.Null(p.ExchangeTargetSkill);
        Assert.Null(p.ExchangeTargetHull);
        Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Equal(fieldCount, p.NamedFields.Count + p.UnnamedFieldIndices.Count);
        Assert.Equal(0, int.Parse(p.Fields[10].Value));
        Assert.Equal(44800, int.Parse(p.Fields[17].Value));
        Assert.Equal(1, int.Parse(p.Fields[18].Value));
        Assert.Equal(0, int.Parse(p.Fields[19].Value));
        Assert.Equal(0, int.Parse(p.Fields[21].Value));
        Assert.Equal(0, int.Parse(p.Fields[22].Value));
        var held = Assert.Single(p.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Contains("not established", held.Reason);
    }

    private static void AssertHeldCategory(OriginalItemReferences p, int constant, (int Id, int Limit, int Extended, int Line)? expected)
    {
        var h = p.HeldCategory!;
        Assert.Equal(20, h.CategoryConstant.FieldIndex);
        Assert.Equal(constant, h.CategoryConstant.Value);
        if (expected is null)
        {
            Assert.Null(h.Limit);
            Assert.Contains("no CFG [HeldCategory] row", p.Unresolved.Single(u => u.Kind == "HeldCategoryMapping").Reason);
        }
        else
        {
            Assert.Equal((expected.Value.Id, expected.Value.Limit, expected.Value.Extended, expected.Value.Line),
                (h.Limit!.CategoryId, h.Limit.Limit, h.Limit.ExtendedLimit, h.Limit.LimitLine));
        }
    }

    private static void AssertLogic(OriginalItemReferences p, string raw, int[] skills, string[] hulls, int[] percents)
    {
        Assert.Equal(raw, p.LogicRaw);
        Assert.Equal(skills, p.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(hulls, p.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Equal(percents, p.PercentReferences);
    }

    private static void AssertRaw(OriginalItemReferences p, params (int Index, string Raw)[] fields)
    {
        foreach (var (index, raw) in fields)
            Assert.Equal(raw, p.Fields[index].Value);
    }

    private static void AssertRawInts(OriginalItemReferences p, params (int Index, int Value)[] fields)
    {
        foreach (var (index, value) in fields)
            Assert.Equal(value, int.Parse(p.Fields[index].Value));
    }

    private static void AssertAssetPairs(OriginalItemReferences p,
        params (int Index, string Archive, string Member, int[] Trailing)[] expected)
    {
        Assert.Equal(expected.Length, p.AssetPairs.Count);
        foreach (var (pair, e) in p.AssetPairs.Zip(expected))
        {
            Assert.Equal(e.Index, pair.FirstFieldIndex);
            Assert.Equal(e.Archive, pair.Archive);
            Assert.Equal(e.Member, pair.Member);
            Assert.Equal(e.Trailing, pair.TrailingInts.Select(t => t.Value));
            Assert.Equal(e.Index + 1 + e.Trailing.Length, pair.LastFieldIndex);
            Assert.Equal(e.Archive == "None" && e.Member == "None", pair.IsNone);
        }
        foreach (var pair in p.AssetPairs.Where(a => !a.IsNone))
            Assert.Contains(p.Unresolved, u => u.Kind == "BloMember" && u.FieldIndex == pair.FirstFieldIndex + 1
                && u.Raw == $"{pair.Archive},{pair.Member}");
        Assert.Equal(p.AssetPairs.Count(a => !a.IsNone),
            p.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    [RequiresOriginalAssetsFact]
    public void ScrapCreditsRow90()
    {
        var p = Resolve(19);
        AssertCommon(p, 90, 1, 53, 19, "Scrap Credits", "Resources", "", 0, 0, -1, true);
        AssertHeldCategory(p, 0, null);
        AssertLogic(p, "", [], [], []);
        Assert.Null(p.AmmoItemRaw);
        Assert.Null(p.ExplodeItemRaw);
        Assert.Null(p.Chain);
        Assert.Null(p.EventString);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        Assert.Empty(p.ReverseReferences);
        Assert.Empty(p.VehicleReferences);
        AssertRawInts(p, (9, 0), (11, 0), (12, 0), (14, 0), (16, 0), (20, 0), (31, 300), (32, 0));
        // full remaining raw field set, exactly as observed
        AssertRawInts(p,
            (0, 1), (2, 19), (7, 0), (8, 0), (13, 0), (15, -1), (17, 44800), (18, 1), (25, 0), (26, 0),
            (27, 0), (28, 0), (29, 0), (30, 0), (33, 0), (34, 0), (35, 0), (36, 0), (37, 0), (38, 0),
            (39, 0), (40, 0), (41, 0), (42, 0), (43, 0), (44, 0), (45, 0), (46, 0), (47, 0), (48, 0),
            (49, 0), (50, 0), (51, 0), (52, 0));
        AssertRaw(p, (1, "v57"), (3, "Scrap Credits"), (4, "Resources"), (5, ""), (6, ""), (23, "None"), (24, "None"));
        AssertAssetPairs(p, (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }));
        Assert.Equal(30, p.AssetPairs[^1].LastFieldIndex);
    }

    [RequiresOriginalAssetsFact]
    public void AdvancedMoltorCoreRow91()
    {
        var p = Resolve(20);
        AssertCommon(p, 91, 13, 137, 20, "Advanced Moltor Core", "Power Mods",
            "Advanced Power Core for Grazi Ships.", 0, 20000, 15000, false);
        AssertHeldCategory(p, 12, (12, 1, -1, 2989));
        AssertLogic(p, "5|6|9|10", [5, 6, 9, 10], ["Rak'Kir", "Rip'Pir", "Zap'Pir", "Zag'Gir"], []);
        AssertType13Shared(p);
        AssertRawInts(p, (32, 8), (33, 100), (34, 250), (45, 0), (52, 0), (53, 0), (54, 0), (55, 0), (56, 0), (57, 0));
        AssertType13Nulls(p);
        Assert.Empty(p.ReverseReferences);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (48, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }));
    }

    [RequiresOriginalAssetsFact]
    public void BioRepellorPodsRow92()
    {
        var p = Resolve(21);
        AssertCommon(p, 92, 13, 137, 21, "Bio Repellor Pods", "Thruster Mods",
            "Advanced Skithzar Maneuver Thruster upgrade.", 0, 15000, 11000, false);
        AssertHeldCategory(p, 13, (13, 1, -1, 2991));
        AssertLogic(p, "11|4", [11, 4], ["Tarthist", "Mastakith"], []);
        AssertType13Shared(p);
        AssertRawInts(p, (32, 9), (33, 0), (34, -15), (45, 150), (52, 0), (53, 0), (54, 0), (55, 0), (56, 0), (57, 0));
        AssertType13Nulls(p);
        Assert.Empty(p.ReverseReferences);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (48, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }));
    }

    [RequiresOriginalAssetsFact]
    public void HyperCapacitorRow93()
    {
        var p = Resolve(22);
        AssertCommon(p, 93, 13, 137, 22, "Hyper Capacitor", "Power Mods",
            "Increases overall ship energy capacity.", 0, 20000, 15000, false);
        AssertHeldCategory(p, 12, (12, 1, -1, 2989));
        AssertLogic(p, "9|3|16", [9, 3, 16], ["Zap'Pir", "Kragath", "Ravager"], []);
        AssertType13Shared(p);
        AssertRawInts(p, (32, 8), (33, 400), (34, 0), (45, 0), (52, 0), (53, 0), (54, 0), (55, 0), (56, 0), (57, 0));
        AssertType13Nulls(p);
        Assert.Empty(p.ReverseReferences);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (48, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }));
    }

    private static void AssertType13Shared(OriginalItemReferences p)
    {
        AssertRawInts(p,
            (9, 0), (13, -1), (31, 1), (35, -1), (36, -1), (42, 0), (43, 0), (44, 0), (47, 2),
            (124, -1), (125, -1), (126, -1), (131, 0), (132, 0), (133, 0), (134, 0), (135, 0), (136, 0));
    }

    private static void AssertType13Nulls(OriginalItemReferences p)
    {
        Assert.Null(p.AmmoItemRaw);
        Assert.Null(p.ExplodeItemRaw);
        Assert.Null(p.Chain);
        Assert.Null(p.EventString);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        Assert.Empty(p.VehicleReferences);
    }

    [RequiresOriginalAssetsFact]
    public void HeavyMassDriverRow94()
    {
        var p = Resolve(1035);
        AssertCommon(p, 94, 6, 227, 1035, "Heavy Mass Driver", "Cannon",
            "105mm DPU Mass Driver.", 0, 8500, 6000, false);
        AssertHeldCategory(p, 5, (5, 1, -1, 2975));
        AssertLogic(p, "15|16", [15, 16], ["Excelsior", "Ravager"], []);
        AssertType6Shared(p);
        AssertRawInts(p,
            (31, 2015), (32, 1), (33, 5), (36, 10000), (37, 10000), (38, 10000), (39, 10000), (40, 10000),
            (41, 10000), (42, 10000), (43, 10000), (44, 10000), (45, 10000), (46, 10000), (47, 10000),
            (48, 10000), (49, 10000), (50, 10000), (51, 10000), (54, 30), (55, 25), (56, -1), (58, 0),
            (59, 0), (60, 100), (61, 100), (66, 100), (94, 1000), (101, 2200), (108, 4), (110, 550),
            (116, 2), (119, 5), (125, 50), (148, 0), (151, 10), (152, 8000), (153, 3000), (171, 10),
            (172, 350000), (173, 350000));
        Assert.Equal(2015, p.AmmoItemRaw!.Value.Value);
        Assert.Equal(31, p.AmmoItemRaw.Value.FieldIndex);
        Assert.Equal(0, p.ExplodeItemRaw!.Value.Value);
        Assert.Equal(142, p.ExplodeItemRaw.Value.FieldIndex);
        var chain = Assert.IsType<OriginalWeaponChain>(p.Chain);
        Assert.Equal((94, 1035, "Heavy Mass Driver"), (chain.Launcher.RowNumber, chain.Launcher.Id, chain.Launcher.Name));
        Assert.Equal((135, 2015, "Heavy Mass Driver Pellets"), (chain.Ammo!.RowNumber, chain.Ammo.Id, chain.Ammo.Name));
        Assert.False(chain.AmmoIsSelf);
        Assert.Empty(chain.Children);
        Assert.Empty(chain.ChildEntries);
        Assert.True(p.EventString!.IsEmpty);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        Assert.Empty(p.ReverseReferences);
        Assert.Empty(p.VehicleReferences);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
            (183, "TerranWeapons", "MassDriver", new[] { 0, 0, 0, 0, 0, 0 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "ExplosionEffects", "bullettrail2", new[] { 0, 0, 0, 0, -20, 0 }),
            (207, "Ebombs", "EBulletHitA", new[] { 0, 0, 5, 0, 0, 0 }),
            (215, "WeaponSounds", "gun5", new[] { 8, 0 }),
            (219, "WeaponSounds", "PBombC", new[] { 3, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        Assert.Equal(226, p.AssetPairs[^1].LastFieldIndex);
    }

    [RequiresOriginalAssetsFact]
    public void DeathRayRow95()
    {
        var p = Resolve(1037);
        AssertCommon(p, 95, 6, 227, 1037, "DeathRay", "SpecialEffects", "", 1000, 0, -1, true);
        AssertHeldCategory(p, 6, (6, 1, -1, 2977));
        AssertLogic(p, "!%1", [], [], [1]);
        AssertType6Shared(p);
        AssertRawInts(p,
            (31, 0), (32, 0), (33, 0), (36, 0), (37, 0), (38, 0), (39, 0), (40, 0), (41, 0), (42, 0),
            (43, 0), (44, 0), (45, 0), (46, 0), (47, 0), (48, 0), (49, 0), (50, 0), (51, 0), (54, 150), (55, 150),
            (56, -1), (58, 0), (59, 0), (60, 0), (61, 0), (66, 400), (94, 0), (101, 4000), (108, 16),
            (110, 2000), (116, 0), (119, 4), (120, 72), (121, 400), (123, 30), (125, 50), (129, 250),
            (130, 10), (138, 50), (141, -1), (146, 150), (148, 1), (151, 0), (152, 0), (153, 0),
            (159, 150), (160, 20000),
            (171, 150), (172, 750000), (173, 0), (187, 50), (188, 5));
        Assert.Equal((31, 0), (p.AmmoItemRaw!.Value.FieldIndex, p.AmmoItemRaw.Value.Value));
        Assert.Equal((142, 0), (p.ExplodeItemRaw!.Value.FieldIndex, p.ExplodeItemRaw.Value.Value));
        var chain = Assert.IsType<OriginalWeaponChain>(p.Chain);
        Assert.Equal((95, 1037, "DeathRay"), (chain.Launcher.RowNumber, chain.Launcher.Id, chain.Launcher.Name));
        Assert.Null(chain.Ammo);
        Assert.False(chain.AmmoIsSelf);
        Assert.Empty(chain.Children);
        Assert.Empty(chain.ChildEntries);
        Assert.True(p.EventString!.IsEmpty);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        Assert.Empty(p.ReverseReferences);
        Assert.Empty(p.VehicleReferences);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
            (183, "None", "None", new[] { 0, 0, 50, 5, 0, 0 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "WeaponEffects", "BeamTrail", new[] { 0, 0, 50, 5, 0, 50 }),
            (207, "ExplosionEffects", "laserHit2_", new[] { 0, 0, 50, 5, 0, 0 }),
            (215, "WeaponSounds", "ebomb2", new[] { 4, 0 }),
            (219, "WeaponSounds", "ebomb4", new[] { 3, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        Assert.Equal(226, p.AssetPairs[^1].LastFieldIndex);
    }

    private static void AssertType6Shared(OriginalItemReferences p)
    {
        AssertRawInts(p,
            (9, 0), (13, -1), (86, 1), (87, 1), (93, 10000), (102, 0), (103, 1000), (104, 0),
            (105, 1000), (106, 1000), (107, 0), (142, 0), (174, 2));
        AssertRaw(p, (147, ""));
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsAndPriorResolutionsUnchanged()
    {
        var before = Resolve(19);
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(999999));
        var after = Resolve(19);
        Assert.Equal(before.Fields.Select(f => f.Value), after.Fields.Select(f => f.Value));
        Assert.Equal(before.AssetPairs.Select(a => a.FirstFieldIndex), after.AssetPairs.Select(a => a.FirstFieldIndex));
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedAndFreshLoadResolutionsAreIdentical()
    {
        var fresh = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        foreach (var id in new[] { 19, 20, 21, 22, 1035, 1037 })
        {
            var a = Resolve(id);
            foreach (var other in new[] { Resolve(id), fresh.Resolve(id) })
            {
                Assert.Equal((a.Id, a.FieldCount), (other.Id, other.FieldCount));
                Assert.Equal(a.Fields.Select(f => f.Value), other.Fields.Select(f => f.Value));
                Assert.Equal(
                    a.AssetPairs.Select(x => (x.FirstFieldIndex, x.Archive, x.Member, string.Join(",", x.TrailingInts.Select(i => i.Value)))),
                    other.AssetPairs.Select(x => (x.FirstFieldIndex, x.Archive, x.Member, string.Join(",", x.TrailingInts.Select(i => i.Value)))));
                Assert.Equal(a.SkillReferences.Select(s => s.SkillId), other.SkillReferences.Select(s => s.SkillId));
                Assert.Equal(a.ReverseReferences.Select(r => r.Detail), other.ReverseReferences.Select(r => r.Detail));
                Assert.Equal(a.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw, u.Reason)), other.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw, u.Reason)));
                Assert.Equal(
                    (a.HeldCategory!.CategoryConstant.Value, a.HeldCategory.Limit?.CategoryId, a.HeldCategory.Limit?.Limit, a.HeldCategory.Limit?.ExtendedLimit, a.HeldCategory.Limit?.LimitLine),
                    (other.HeldCategory!.CategoryConstant.Value, other.HeldCategory.Limit?.CategoryId, other.HeldCategory.Limit?.Limit, other.HeldCategory.Limit?.ExtendedLimit, other.HeldCategory.Limit?.LimitLine));
            }
        }
    }

    [RequiresOriginalAssetsFact]
    public void SellNegativeSentinelOnlyForIds19And1037()
    {
        Assert.True(Resolve(19).Sell.IsNegativeSentinel);
        Assert.Equal(-1, Resolve(19).Sell.Value);
        Assert.True(Resolve(1037).Sell.IsNegativeSentinel);
        Assert.Equal(-1, Resolve(1037).Sell.Value);
        Assert.False(Resolve(20).Sell.IsNegativeSentinel);
        Assert.Equal(15000, Resolve(20).Sell.Value);
        Assert.False(Resolve(21).Sell.IsNegativeSentinel);
        Assert.False(Resolve(22).Sell.IsNegativeSentinel);
        Assert.False(Resolve(1035).Sell.IsNegativeSentinel);
    }

    [RequiresOriginalAssetsFact]
    public void NoEstablishedHeldCategoryOrSkillUnresolvedForAllSix()
    {
        foreach (var id in new[] { 19, 20, 21, 22, 1035, 1037 })
        {
            var p = Resolve(id);
            Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
            Assert.All(p.Unresolved.Where(u => u.Kind == "HeldCategoryMapping"), u => Assert.Contains("not established", u.Reason));
            Assert.Equal(p.AssetPairs.Count(a => !a.IsNone), p.Unresolved.Count(u => u.Kind == "BloMember"));
        }
    }
}
