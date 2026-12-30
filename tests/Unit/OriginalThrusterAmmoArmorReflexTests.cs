using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins only (RT-F203-RT-F208, card 181) for ITM/Rogue_mp.itm rows 133-138, through the reusable RT-F076
/// <see cref="OriginalItemReferenceResolver"/> (not modified). Every value is raw and asserted exactly as stored; no field is
/// scaled or interpreted, no behaviour (thrust, ammo consumption, armour damage, firing, bounce, shop) is exercised, and no
/// BLO archive or member is read. Held-category f[20] links are candidates only. The boxes stay open pending
/// native/operational acceptance. Asset tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalThrusterAmmoArmorReflexTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static void AssertCommon(OriginalItemReferences r, int row, int recordType, int fieldCount, int named, int unnamed)
    {
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(row, r.RowNumber);
        Assert.Equal("v57", r.VersionToken);
        Assert.Equal(recordType, r.RecordType);
        Assert.Equal(fieldCount, r.FieldCount);
        Assert.Equal(fieldCount, r.Fields.Count);
        Assert.Equal(named, r.NamedFields.Count);
        Assert.Equal(unnamed, r.UnnamedFieldIndices.Count);
        Assert.Equal(fieldCount, r.NamedFields.Count + r.UnnamedFieldIndices.Count);
        Assert.Null(r.ExchangeLogicCopy);
        Assert.Null(r.ExchangeTargetSkill);
        Assert.Null(r.ExchangeTargetHull);
        Assert.DoesNotContain(r.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Single(r.Unresolved, u => u.Kind == "HeldCategoryMapping" && u.FieldIndex == 20);
        Assert.False(r.Sell.IsNegativeSentinel);
        Assert.Equal(7, r.Mass.FieldIndex);
        Assert.Equal(8, r.Buy.FieldIndex);
        Assert.Equal(15, r.Sell.FieldIndex);
    }

    private static void AssertHeldCategory(OriginalItemReferences r, int constant, (int CategoryId, int Limit, int ExtendedLimit, int LimitLine)? limit)
    {
        var h = r.HeldCategory!;
        Assert.Equal((20, constant), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        Assert.Equal(constant.ToString(), Assert.Single(r.Unresolved, u => u.Kind == "HeldCategoryMapping").Raw);
        if (limit is null)
        {
            Assert.Null(h.Limit);
        }
        else
        {
            Assert.Equal((limit.Value.CategoryId, limit.Value.Limit, limit.Value.ExtendedLimit, limit.Value.LimitLine),
                (h.Limit!.CategoryId, h.Limit.Limit, h.Limit.ExtendedLimit, h.Limit.LimitLine));
        }
    }

    private static void AssertEmptyLogic(OriginalItemReferences r)
    {
        Assert.Equal("", r.LogicRaw);
        Assert.IsType<SkillLogicEmpty>(r.Logic);
        Assert.Empty(r.SkillReferences);
        Assert.Empty(r.PercentReferences);
    }

    private static void AssertNoProjectileReferences(OriginalItemReferences r)
    {
        Assert.Null(r.AmmoItemRaw);
        Assert.Null(r.ExplodeItemRaw);
        Assert.Null(r.Chain);
        Assert.Null(r.EventString);
        Assert.Empty(r.MultiItemEntries);
    }

    private static void AssertFieldValues(OriginalItemReferences r, int first, params int[] expected)
    {
        for (var k = 0; k < expected.Length; k++)
        {
            Assert.Equal(first + k, r.Fields[first + k].Index);
            Assert.Equal(expected[k].ToString(), r.Fields[first + k].Value);
        }
    }

    private static void AssertAssetPairs(OriginalItemReferences r, params (int First, string Archive, string Member, string Ints)[] expected)
    {
        Assert.Equal(expected, r.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))));
    }

    // ---- Row 133: RT-F203 Bio Reactor Pods, id 36, type 13 ----

    [RequiresOriginalAssetsFact]
    public void BioReactorPodsRecordIdentityAndRawPricing()
    {
        var r = Of(36);
        AssertCommon(r, 133, 13, 137, 27, 110);
        Assert.Equal(36, r.Id);
        Assert.Equal("Bio Reactor Pods", r.Name);
        Assert.Equal("Thruster Mods", r.Category);
        Assert.Equal("Boosts thrust output.", r.Description);
        Assert.Equal("4|11", r.LogicRaw);
        Assert.Equal((0, 15000, 11000), (r.Mass.Value, r.Buy.Value, r.Sell.Value));
        Assert.Equal("-1", r.Fields[13].Value);
        Assert.Equal("13", r.Fields[20].Value);
    }

    [RequiresOriginalAssetsFact]
    public void BioReactorPodsSkillLogicAndHeldCategoryCandidate()
    {
        var r = Of(36);
        Assert.IsType<SkillLogicChain>(r.Logic);
        Assert.Equal([4, 11], r.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Mastakith", "Tarthist"], r.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(r.PercentReferences);
        AssertHeldCategory(r, 13, (13, 1, -1, 2991));
        Assert.Single(r.Unresolved); // HeldCategoryMapping only
    }

    [RequiresOriginalAssetsFact]
    public void BioReactorPodsType13RawFieldsAndNoProjectileReferences()
    {
        var r = Of(36);
        AssertFieldValues(r, 42, 0, 0, 150);
        AssertFieldValues(r, 52, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        Assert.Equal("1", r.Fields[31].Value);
        Assert.Equal("0", r.Fields[94].Value);
        Assert.Equal("0", r.Fields[101].Value);
        Assert.Equal("0", r.Fields[103].Value);
        Assert.Equal("0", r.Fields[104].Value);
        Assert.Equal("0", r.Fields[110].Value);
        AssertNoProjectileReferences(r);
    }

    [RequiresOriginalAssetsFact]
    public void BioReactorPodsAssetPairsAndNoReverseOrVehicleReferences()
    {
        var r = Of(36);
        AssertAssetPairs(r,
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (48, "None", "None", "0, 0, 0, 0, 0, 0"));
        Assert.All(r.AssetPairs, a => Assert.True(a.IsNone));
        Assert.Empty(r.OtherTextFields);
        Assert.Empty(r.ReverseReferences);
        Assert.Empty(r.VehicleReferences);
    }

    // ---- Row 134: RT-F204 Mass Driver Pellets, id 2014, type 4 ----

    [RequiresOriginalAssetsFact]
    public void MassDriverPelletsRecordIdentityAndRawPricing()
    {
        var r = Of(2014);
        AssertCommon(r, 134, 4, 31, 19, 12);
        Assert.Equal(2014, r.Id);
        Assert.Equal("Mass Driver Pellets", r.Name);
        Assert.Equal("Ammo-Projectile", r.Category);
        Assert.Equal("Zero G forged and face hardened pellets for use in a mass driver.", r.Description);
        Assert.Equal("", r.LogicRaw);
        Assert.Equal((0, 2, 2), (r.Mass.Value, r.Buy.Value, r.Sell.Value));
        Assert.Equal("-250", r.Fields[13].Value);
        Assert.Equal("0", r.Fields[20].Value);
    }

    [RequiresOriginalAssetsFact]
    public void MassDriverPelletsEmptyLogicHeldCategoryZeroAndNoProjectileReferences()
    {
        var r = Of(2014);
        AssertEmptyLogic(r);
        AssertHeldCategory(r, 0, null);
        Assert.Single(r.Unresolved); // HeldCategoryMapping only
        AssertNoProjectileReferences(r);
    }

    [RequiresOriginalAssetsFact]
    public void MassDriverPelletsSingleNoneAssetPairAndSingleMassDriverAmmoReference()
    {
        var r = Of(2014);
        AssertAssetPairs(r, (23, "None", "None", "0, 0, 0, 0, 0, 0"));
        Assert.Equal(30, Assert.Single(r.AssetPairs).LastFieldIndex);
        Assert.Empty(r.OtherTextFields);
        Assert.DoesNotContain(r.Unresolved, u => u.Kind == "BloMember");
        var rev = Assert.Single(r.ReverseReferences);
        Assert.Equal(OriginalItemReverseKinds.AmmoOf, rev.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", rev.SourceFile);
        Assert.Equal(10, rev.Row);
        Assert.Equal(31, rev.FieldIndex);
        Assert.Equal(1024, rev.RecordId);
        Assert.Equal("Mass Driver", rev.RecordName);
        Assert.Equal("f[31]=2014", rev.Detail);
        Assert.Empty(r.VehicleReferences);
    }

    // ---- Row 135: RT-F205 Heavy Mass Driver Pellets, id 2015, type 4 ----

    [RequiresOriginalAssetsFact]
    public void HeavyMassDriverPelletsRecordIdentityAndRawPricing()
    {
        var r = Of(2015);
        AssertCommon(r, 135, 4, 31, 19, 12);
        Assert.Equal(2015, r.Id);
        Assert.Equal("Heavy Mass Driver Pellets", r.Name);
        Assert.Equal("Ammo-Projectile", r.Category);
        Assert.Equal("Zero G forged and face hardened pellets for use in a mass driver.", r.Description);
        Assert.Equal("", r.LogicRaw);
        Assert.Equal((0, 3, 3), (r.Mass.Value, r.Buy.Value, r.Sell.Value));
        Assert.Equal("-150", r.Fields[13].Value);
        Assert.Equal("0", r.Fields[20].Value);
    }

    [RequiresOriginalAssetsFact]
    public void HeavyMassDriverPelletsEmptyLogicHeldCategoryZeroAndNoProjectileReferences()
    {
        var r = Of(2015);
        AssertEmptyLogic(r);
        AssertHeldCategory(r, 0, null);
        Assert.Single(r.Unresolved); // HeldCategoryMapping only
        AssertNoProjectileReferences(r);
    }

    [RequiresOriginalAssetsFact]
    public void HeavyMassDriverPelletsSingleNoneAssetPairAndSingleHeavyMassDriverAmmoReference()
    {
        var r = Of(2015);
        AssertAssetPairs(r, (23, "None", "None", "0, 0, 0, 0, 0, 0"));
        Assert.Equal(30, Assert.Single(r.AssetPairs).LastFieldIndex);
        Assert.Empty(r.OtherTextFields);
        Assert.DoesNotContain(r.Unresolved, u => u.Kind == "BloMember");
        var rev = Assert.Single(r.ReverseReferences);
        Assert.Equal(OriginalItemReverseKinds.AmmoOf, rev.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", rev.SourceFile);
        Assert.Equal(94, rev.Row);
        Assert.Equal(31, rev.FieldIndex);
        Assert.Equal(1035, rev.RecordId);
        Assert.Equal("Heavy Mass Driver", rev.RecordName);
        Assert.Equal("f[31]=2015", rev.Detail);
        Assert.Empty(r.VehicleReferences);
    }

    // ---- Row 136: RT-F206 Ablative Shell, id 37, type 13 ----

    [RequiresOriginalAssetsFact]
    public void AblativeShellRecordIdentityAndRawPricing()
    {
        var r = Of(37);
        AssertCommon(r, 136, 13, 137, 27, 110);
        Assert.Equal(37, r.Id);
        Assert.Equal("Ablative Shell", r.Name);
        Assert.Equal("Hull Armor", r.Category);
        Assert.Equal("A type of armour that provides good protection versus Energy damage, light protection versus Explosive damage and no protection versus Kinetic damage.", r.Description);
        Assert.Equal("", r.LogicRaw);
        Assert.Equal((0, 5000, 0), (r.Mass.Value, r.Buy.Value, r.Sell.Value));
        Assert.Equal("-1", r.Fields[13].Value);
        Assert.Equal("11", r.Fields[20].Value);
    }

    [RequiresOriginalAssetsFact]
    public void AblativeShellEmptyLogicAndHeldCategoryCandidate()
    {
        var r = Of(37);
        AssertEmptyLogic(r);
        AssertHeldCategory(r, 11, (11, 1, -1, 2987));
        Assert.Single(r.Unresolved); // HeldCategoryMapping only
    }

    [RequiresOriginalAssetsFact]
    public void AblativeShellType13RawFieldsAndNoProjectileReferences()
    {
        var r = Of(37);
        AssertFieldValues(r, 42, -75, -75, -20);
        AssertFieldValues(r, 52, 0, 0, 0, 45, 1000, 70, 0, 0, 0, 0, 0, 0);
        Assert.Equal("1", r.Fields[31].Value);
        Assert.Equal("0", r.Fields[94].Value);
        Assert.Equal("0", r.Fields[101].Value);
        Assert.Equal("0", r.Fields[103].Value);
        Assert.Equal("0", r.Fields[104].Value);
        Assert.Equal("0", r.Fields[110].Value);
        AssertNoProjectileReferences(r);
    }

    [RequiresOriginalAssetsFact]
    public void AblativeShellAssetPairsAndNoReverseOrVehicleReferences()
    {
        var r = Of(37);
        AssertAssetPairs(r,
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (48, "None", "None", "0, 0, 0, 0, 0, 45"));
        Assert.All(r.AssetPairs, a => Assert.True(a.IsNone));
        Assert.Empty(r.OtherTextFields);
        Assert.Empty(r.ReverseReferences);
        Assert.Empty(r.VehicleReferences);
    }

    // ---- Row 137: RT-F207 Absorption Shell, id 38, type 13 ----

    [RequiresOriginalAssetsFact]
    public void AbsorptionShellRecordIdentityAndRawPricing()
    {
        var r = Of(38);
        AssertCommon(r, 137, 13, 137, 27, 110);
        Assert.Equal(38, r.Id);
        Assert.Equal("Absorption Shell", r.Name);
        Assert.Equal("Hull Armor", r.Category);
        Assert.Equal("A type of armour that provides Excellent protection versus Energy damage, light protection versus Explosive damage and no protection versus Kinetic damage.", r.Description);
        Assert.Equal("", r.LogicRaw);
        Assert.Equal((0, 10000, 0), (r.Mass.Value, r.Buy.Value, r.Sell.Value));
        Assert.Equal("-1", r.Fields[13].Value);
        Assert.Equal("11", r.Fields[20].Value);
    }

    [RequiresOriginalAssetsFact]
    public void AbsorptionShellEmptyLogicAndHeldCategoryCandidate()
    {
        var r = Of(38);
        AssertEmptyLogic(r);
        AssertHeldCategory(r, 11, (11, 1, -1, 2987));
        Assert.Single(r.Unresolved); // HeldCategoryMapping only
    }

    [RequiresOriginalAssetsFact]
    public void AbsorptionShellType13RawFieldsAndNoProjectileReferences()
    {
        var r = Of(38);
        AssertFieldValues(r, 42, -100, -100, -35);
        AssertFieldValues(r, 52, 0, 0, 0, 60, 2000, 120, 0, 0, 0, 0, 0, 0);
        Assert.Equal("1", r.Fields[31].Value);
        Assert.Equal("0", r.Fields[94].Value);
        Assert.Equal("0", r.Fields[101].Value);
        Assert.Equal("0", r.Fields[103].Value);
        Assert.Equal("0", r.Fields[104].Value);
        Assert.Equal("0", r.Fields[110].Value);
        AssertNoProjectileReferences(r);
    }

    [RequiresOriginalAssetsFact]
    public void AbsorptionShellAssetPairsAndNoReverseOrVehicleReferences()
    {
        var r = Of(38);
        AssertAssetPairs(r,
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (48, "None", "None", "0, 0, 0, 0, 0, 60"));
        Assert.All(r.AssetPairs, a => Assert.True(a.IsNone));
        Assert.Empty(r.OtherTextFields);
        Assert.Empty(r.ReverseReferences);
        Assert.Empty(r.VehicleReferences);
    }

    // ---- Row 138: RT-F208 Reflex Bomb, id 1067, type 6 ----

    [RequiresOriginalAssetsFact]
    public void ReflexBombRecordIdentityAndRawPricing()
    {
        var r = Of(1067);
        AssertCommon(r, 138, 6, 227, 106, 121);
        Assert.Equal(1067, r.Id);
        Assert.Equal("Reflex Bomb", r.Name);
        Assert.Equal("Energy Bomb Projectors", r.Category);
        Assert.Equal("Energy Bomb that bounces of of solid objects.", r.Description);
        Assert.Equal("(10|11|2)!%1", r.LogicRaw);
        Assert.Equal((0, 7000, 5500), (r.Mass.Value, r.Buy.Value, r.Sell.Value));
        Assert.Equal("-1", r.Fields[13].Value);
        Assert.Equal("6", r.Fields[20].Value);
    }

    [RequiresOriginalAssetsFact]
    public void ReflexBombSkillLogicAndHeldCategoryCandidate()
    {
        var r = Of(1067);
        Assert.IsType<SkillLogicChain>(r.Logic);
        Assert.Equal([10, 11, 2], r.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Zag'Gir", "Tarthist", "Asp"], r.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Equal([1], r.PercentReferences);
        AssertHeldCategory(r, 6, (6, 1, -1, 2977));
    }

    [RequiresOriginalAssetsFact]
    public void ReflexBombRawProjectileFieldsAndChainAsObserved()
    {
        var r = Of(1067);
        Assert.Equal((31, 0), (r.AmmoItemRaw!.Value.FieldIndex, r.AmmoItemRaw.Value.Value));
        Assert.Equal((142, 0), (r.ExplodeItemRaw!.Value.FieldIndex, r.ExplodeItemRaw.Value.Value));
        Assert.Equal("", r.Fields[147].Value);
        Assert.NotNull(r.EventString);
        Assert.True(r.EventString!.IsEmpty);
        Assert.Equal("", r.EventString.Raw);
        Assert.Equal("0", r.Fields[31].Value);
        Assert.Equal("1000", r.Fields[94].Value);
        Assert.Equal("2100", r.Fields[101].Value);
        Assert.Equal("1000", r.Fields[103].Value);
        Assert.Equal("4", r.Fields[104].Value);
        Assert.Equal("2000", r.Fields[110].Value);
        Assert.Equal("0", r.Fields[142].Value);
        // Additional raw spot fields observed through the resolver; recorded only, no meaning read from them.
        AssertFieldValues(r, 42, 350000, 350000, 350000);
        AssertFieldValues(r, 52, 0, 0, 150, 150, -1, 0, 0, 0, 0, 0, 0, 0);
        Assert.Empty(r.MultiItemEntries);
        var chain = r.Chain;
        Assert.NotNull(chain);
        Assert.Equal(1067, chain.Launcher.Id);
        Assert.Null(chain.Ammo);
        Assert.False(chain.AmmoIsSelf);
        Assert.Empty(chain.Children);
        Assert.Empty(chain.ChildEntries);
        Assert.Empty(r.OtherTextFields);
    }

    [RequiresOriginalAssetsFact]
    public void ReflexBombAssetPairsAsObservedWithFiveBloMemberUnresolved()
    {
        var r = Of(1067);
        AssertAssetPairs(r,
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "Ebombs", "EBombTumbleXY", "0, 0, 85, 20, -5, 30"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "Ebombs", "EBombBoomB2", "0, 0, 85, -5, -5, 50"),
            (207, "ExplosionEffects", "bombhit2_", "0, 0, 85, 20, -5, 80"),
            (215, "WeaponSounds", "bomb2", "4, 0"),
            (219, "WeaponSounds", "Explode1", "3, 0"),
            (223, "None", "None", "0, 0"));
        Assert.Equal(11, r.AssetPairs.Count);
        Assert.Equal(5, r.AssetPairs.Count(a => !a.IsNone));
        Assert.Equal(226, r.AssetPairs[^1].LastFieldIndex);
        Assert.Equal(["BLO/Ebombs.blo", "BLO/ExplosionEffects.blo", "BLO/WeaponSounds.blo"],
            r.AssetPairs.Where(a => !a.IsNone).Select(a => a.BloRelativePath).Distinct());
        Assert.All(r.AssetPairs.Where(a => a.IsNone), a => Assert.Null(a.BloRelativePath));
        // Raw text only: the resolver records the tuples and leaves every non-None member unverified; no BLO content is read here.
        var blo = r.Unresolved.Where(u => u.Kind == "BloMember").ToList();
        Assert.Equal(5, blo.Count);
        Assert.Equal(["Ebombs,EBombTumbleXY", "Ebombs,EBombBoomB2", "ExplosionEffects,bombhit2_", "WeaponSounds,bomb2", "WeaponSounds,Explode1"], blo.Select(u => u.Raw));
        Assert.Equal([184, 200, 208, 216, 220], blo.Select(u => u.FieldIndex!.Value));
        Assert.All(blo, u => Assert.Contains("BLO content is not read", u.Reason));
        Assert.Equal(6, r.Unresolved.Count); // HeldCategoryMapping + the five BloMember entries above
    }

    [RequiresOriginalAssetsFact]
    public void ReflexBombNoReverseOrVehicleReferences()
    {
        var r = Of(1067);
        Assert.Empty(r.ReverseReferences);
        Assert.Empty(r.VehicleReferences);
    }

    // ---- Cross-row invariants and resolver robustness (no new behaviour) ----

    [RequiresOriginalAssetsFact]
    public void AllSixRowsShareTheCommonSourceExchangeAndFieldAccounting()
    {
        (int Id, int Row, int Type, int Fields, int Named, int Unnamed)[] expected =
        [
            (36, 133, 13, 137, 27, 110),
            (2014, 134, 4, 31, 19, 12),
            (2015, 135, 4, 31, 19, 12),
            (37, 136, 13, 137, 27, 110),
            (38, 137, 13, 137, 27, 110),
            (1067, 138, 6, 227, 106, 121),
        ];
        foreach (var e in expected)
            AssertCommon(Of(e.Id), e.Row, e.Type, e.Fields, e.Named, e.Unnamed);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedAndOutOfOrderResolutionReturnTheSameRawValues()
    {
        // Reverse file order, then each id again: a shared resolver must not mutate or cache a wrong row.
        var first = Of(1067);
        var second = Of(38);
        var third = Of(37);
        var fourth = Of(2015);
        var fifth = Of(2014);
        var sixth = Of(36);
        Assert.Equal((138, 1067, "(10|11|2)!%1"), (first.RowNumber, first.Id, first.LogicRaw));
        Assert.Equal("1000", first.Fields[103].Value);
        Assert.Equal("4", first.Fields[104].Value);
        Assert.Equal(11, first.AssetPairs.Count);
        Assert.Equal((137, 38, ""), (second.RowNumber, second.Id, second.LogicRaw));
        Assert.Equal((136, 37, ""), (third.RowNumber, third.Id, third.LogicRaw));
        Assert.Equal((135, 2015, "3"), (fourth.RowNumber, fourth.Id, fourth.Buy.Value.ToString()));
        Assert.Equal((134, 2014, "2"), (fifth.RowNumber, fifth.Id, fifth.Buy.Value.ToString()));
        Assert.Equal((133, 36, "4|11"), (sixth.RowNumber, sixth.Id, sixth.LogicRaw));
        foreach (var (id, row) in new[] { (1067, 138), (38, 137), (37, 136), (2015, 135), (2014, 134), (36, 133) })
        {
            var again = Of(id);
            Assert.Equal(row, again.RowNumber);
            Assert.Equal(id, again.Id);
            if (id == 1067)
            {
                Assert.Equal("1000", again.Fields[103].Value);
                Assert.Equal("4", again.Fields[104].Value);
                Assert.Equal(11, again.AssetPairs.Count);
            }
        }
    }

    [RequiresOriginalAssetsFact]
    public void MixedDuplicateAndInvalidIdsResolveValidRowsAndRejectUnknownIds()
    {
        // Duplicate ids in one pass still resolve to their own row; unknown ids are rejected and a valid
        // resolution afterwards is unaffected.
        Assert.Equal(133, Of(36).RowNumber);
        Assert.Equal(134, Of(2014).RowNumber);
        Assert.Equal(133, Of(36).RowNumber);
        Assert.Equal(138, Of(1067).RowNumber);
        Assert.Equal(134, Of(2014).RowNumber);
        Assert.Throws<KeyNotFoundException>(() => Of(999999));
        Assert.Throws<KeyNotFoundException>(() => Of(-1));
        Assert.Throws<KeyNotFoundException>(() => Of(int.MaxValue));
        var afterThrows = Of(36);
        Assert.Equal((133, 36, 137, 15000), (afterThrows.RowNumber, afterThrows.Id, afterThrows.FieldCount, afterThrows.Buy.Value));
        Assert.Equal(136, Of(37).RowNumber);
    }
}
