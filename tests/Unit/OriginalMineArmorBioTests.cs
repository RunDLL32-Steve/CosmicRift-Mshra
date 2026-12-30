using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracle for RT-F136..RT-F141: Disruptor Mine (row 61, id 1001), Concussion Mine (row 62, id 1005),
/// Sillicate Armor (row 63, id 13), BioResonance Chamber (row 64, id 14), BioBooster Pod (row 65, id 15) and
/// Tiathamate Armor (row 66, id 16), resolved with the reusable RT-F076 <see cref="OriginalItemReferenceResolver"/>
/// (not modified). Values come from an independent read of the pinned ITM/Rogue_mp.itm (200 lines, v57) and
/// CFG/rogue.cfg [HeldCategory] rows. Data/reference clause only: nothing here lays, triggers, damages or boosts.
/// Field names from the InfantryOnline emulator parser are upstream-parser names, not original-executable evidence.
/// The BLO archives are not read. Asset tests are Skipped without assets.
/// </summary>
public sealed class OriginalMineArmorBioTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static void AssertCommon(OriginalItemReferences m, int row, int type, int fieldCount, int id, string name, string category, string description, int buy, int sell, int f13)
    {
        Assert.Equal("ITM/Rogue_mp.itm", m.SourceFile);
        Assert.Equal(row, m.RowNumber);
        Assert.Equal("v57", m.VersionToken);
        Assert.Equal(type, m.RecordType);
        Assert.Equal(fieldCount, m.FieldCount);
        Assert.Equal(fieldCount, m.Fields.Count);
        Assert.Equal(id, m.Id);
        Assert.Equal(name, m.Name);
        Assert.Equal(category, m.Category);
        Assert.Equal(description, m.Description);
        Assert.Equal((7, 0), (m.Mass.FieldIndex, m.Mass.Value));
        Assert.Equal((8, buy), (m.Buy.FieldIndex, m.Buy.Value));
        Assert.Equal((15, sell), (m.Sell.FieldIndex, m.Sell.Value));
        Assert.False(m.Sell.IsNegativeSentinel);
        Assert.Equal(f13.ToString(System.Globalization.CultureInfo.InvariantCulture), m.Fields[13].Value);
        Assert.Null(m.ExchangeLogicCopy);
        Assert.Null(m.ExchangeTargetSkill);
        Assert.Null(m.ExchangeTargetHull);
        Assert.DoesNotContain(m.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Empty(m.VehicleReferences);
        Assert.Equal(fieldCount, m.NamedFields.Count + m.UnnamedFieldIndices.Count);
    }

    private static void AssertHeld(OriginalItemReferences m, int constant, int limitLine)
    {
        var h = m.HeldCategory!;
        Assert.Equal((20, constant), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        Assert.Equal((constant, 1, -1), (h.Limit!.CategoryId, h.Limit.Limit, h.Limit.ExtendedLimit));
        Assert.Equal(limitLine, h.Limit.LimitLine);
        var u = Assert.Single(m.Unresolved, x => x.Kind == "HeldCategoryMapping");
        Assert.Equal(20, u.FieldIndex);
        Assert.Contains("not established", u.Reason);
    }

    private static void AssertRaw(OriginalItemReferences m, params (int Index, int Value)[] fields)
    {
        foreach (var (index, value) in fields)
        {
            Assert.Equal(index, m.Fields[index].Index);
            Assert.Equal(value.ToString(System.Globalization.CultureInfo.InvariantCulture), m.Fields[index].Value);
        }
    }

    private static void AssertAssetPairs(OriginalItemReferences m, (int First, string Archive, string Member, string Ints)[] expected, int nonNoneCount)
    {
        Assert.Equal(expected, m.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))));
        Assert.Equal(nonNoneCount, m.AssetPairs.Count(a => !a.IsNone));
        var blo = m.Unresolved.Where(x => x.Kind == "BloMember").Select(x => x.Raw).ToList();
        Assert.Equal(expected.Where(e => e.Archive != "None").Select(e => $"{e.Archive},{e.Member}"), blo);
        if (nonNoneCount == 0)
            Assert.All(m.AssetPairs, a => Assert.True(a.IsNone));
    }

    // ----- Row 61: Disruptor Mine (RT-F136) -----

    [RequiresOriginalAssetsFact]
    public void DisruptorMineFullRecordAndRawPricing()
    {
        AssertCommon(Resolve(1001), 61, 6, 227, 1001, "Disruptor Mine", "Space Mines",
            "A rather unpleasant mine useful for getting away from an enemy.  When triggered it overloads enemy ship systems for a brief instance.",
            45, 45, -10);
    }

    [RequiresOriginalAssetsFact]
    public void DisruptorMinePercentLogicAndHeldCategory()
    {
        var m = Resolve(1001);
        Assert.Equal("!%1", m.LogicRaw);
        Assert.Empty(m.SkillReferences);
        Assert.Equal([1], m.PercentReferences);
        AssertHeld(m, 7, 2979);
    }

    [RequiresOriginalAssetsFact]
    public void DisruptorMineRawFields()
    {
        AssertRaw(Resolve(1001),
            (54, 400), (55, 125), (56, -1), (58, 400), (59, 400), (62, 30000), (94, 0), (101, 0), (103, 1000),
            (110, 6000), (119, 10), (120, 72), (121, 1000), (123, 100), (125, 50), (129, 72), (130, 8), (131, 3),
            (132, 15), (133, 0), (134, 100), (135, 150), (136, 150), (137, 150), (138, 150), (141, -1), (146, 100),
            (148, 1), (171, 100), (174, 2), (190, 200), (193, 24), (217, 2), (221, 3), (225, 2),
            (159, 100), (160, 20000), (161, 5000), (172, 750000), (187, 5), (211, 90));
    }

    [RequiresOriginalAssetsFact]
    public void DisruptorMineSelfChainAndReverseReference()
    {
        var m = Resolve(1001);
        Assert.Equal((31, 1001), (m.AmmoItemRaw!.Value.FieldIndex, m.AmmoItemRaw.Value.Value));
        Assert.Equal((142, 0), (m.ExplodeItemRaw!.Value.FieldIndex, m.ExplodeItemRaw.Value.Value));
        Assert.True(m.EventString!.IsEmpty);
        Assert.Equal("", m.Fields[147].Value);
        Assert.NotNull(m.Chain);
        Assert.True(m.Chain!.AmmoIsSelf);
        Assert.Equal((61, 6, 1001, "Disruptor Mine"), (m.Chain.Ammo!.RowNumber, m.Chain.Ammo.RecordType, m.Chain.Ammo.Id, m.Chain.Ammo.Name));
        Assert.Empty(m.Chain.Children);
        Assert.Empty(m.Chain.ChildEntries);
        var r = Assert.Single(m.ReverseReferences);
        Assert.Equal(OriginalItemReverseKinds.AmmoOf, r.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(61, r.Row);
        Assert.Equal(31, r.FieldIndex);
        Assert.Equal(1001, r.RecordId);
        Assert.Equal("Disruptor Mine", r.RecordName);
        Assert.Equal("self", r.Detail);
    }

    [RequiresOriginalAssetsFact]
    public void DisruptorMineAssetPairs()
    {
        var m = Resolve(1001);
        AssertAssetPairs(m, MinePairs((183, "terranweapons", "ShardMine", "0, 0, 5, 20, 0, 200"), (207, "ExplosionEffects", "bombHit0_", "0, 0, 90, 0, 0, 0")), 4);
        Assert.Equal(226, m.AssetPairs[^1].LastFieldIndex);
        Assert.Empty(m.OtherTextFields);
    }

    // ----- Row 62: Concussion Mine (RT-F137) -----

    [RequiresOriginalAssetsFact]
    public void ConcussionMineFullRecordAndRawPricing()
    {
        AssertCommon(Resolve(1005), 62, 6, 227, 1005, "Concussion Mine", "Space Mines",
            "This mine produces an enourmous blast wave that sends whomever triggers it flying uncontrollably.",
            35, 35, -10);
    }

    [RequiresOriginalAssetsFact]
    public void ConcussionMinePercentLogicAndHeldCategory()
    {
        var m = Resolve(1005);
        Assert.Equal("!%1", m.LogicRaw);
        Assert.Empty(m.SkillReferences);
        Assert.Equal([1], m.PercentReferences);
        AssertHeld(m, 7, 2979);
    }

    [RequiresOriginalAssetsFact]
    public void ConcussionMineRawFields()
    {
        AssertRaw(Resolve(1005),
            (54, 400), (55, 125), (56, -1), (58, 400), (59, 400), (62, 30000), (94, 0), (101, 0), (103, 1000),
            (110, 6000), (119, 10), (120, 72), (121, 1000), (123, 100), (125, 50), (129, 72), (130, 8), (131, 3),
            (132, 15), (133, 0), (134, 100), (135, 150), (136, 150), (137, 150), (138, 150), (141, -1), (146, 100),
            (148, 1), (171, 100), (174, 2), (190, 200), (193, 24), (217, 2), (221, 3), (225, 2),
            (155, 100), (156, 20000), (157, 5000), (172, 850000), (187, 80), (209, 100), (210, -1), (211, 80));
    }

    [RequiresOriginalAssetsFact]
    public void ConcussionMineSelfChainAndReverseReference()
    {
        var m = Resolve(1005);
        Assert.Equal((31, 1005), (m.AmmoItemRaw!.Value.FieldIndex, m.AmmoItemRaw.Value.Value));
        Assert.Equal((142, 0), (m.ExplodeItemRaw!.Value.FieldIndex, m.ExplodeItemRaw.Value.Value));
        Assert.True(m.EventString!.IsEmpty);
        Assert.Equal("", m.Fields[147].Value);
        Assert.NotNull(m.Chain);
        Assert.True(m.Chain!.AmmoIsSelf);
        Assert.Equal((62, 6, 1005, "Concussion Mine"), (m.Chain.Ammo!.RowNumber, m.Chain.Ammo.RecordType, m.Chain.Ammo.Id, m.Chain.Ammo.Name));
        Assert.Empty(m.Chain.Children);
        Assert.Empty(m.Chain.ChildEntries);
        var r = Assert.Single(m.ReverseReferences);
        Assert.Equal(OriginalItemReverseKinds.AmmoOf, r.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(62, r.Row);
        Assert.Equal(31, r.FieldIndex);
        Assert.Equal(1005, r.RecordId);
        Assert.Equal("Concussion Mine", r.RecordName);
        Assert.Equal("self", r.Detail);
    }

    [RequiresOriginalAssetsFact]
    public void ConcussionMineAssetPairs()
    {
        var m = Resolve(1005);
        AssertAssetPairs(m, MinePairs((183, "GraziWeapons", "GraziMine", "0, 0, 80, 0, 0, 200"), (207, "ExplosionEffects", "bombHit0_", "100, -1, 80, 0, 0, 0")), 4);
        Assert.Equal(226, m.AssetPairs[^1].LastFieldIndex);
        Assert.Empty(m.OtherTextFields);
    }

    private static (int First, string Archive, string Member, string Ints)[] MinePairs(
        (int First, string Archive, string Member, string Ints) pair183,
        (int First, string Archive, string Member, string Ints) pair207) =>
    [
        (23, "None", "None", "0, 0, 0, 0, 0, 0"),
        (71, "None", "None", "0, 0, 0, 0, 0, 0"),
        (79, "None", "None", "0, 0, 0, 0, 0, 1"),
        (175, "None", "None", "0, 0, 0, 0, 0, 0"),
        pair183,
        (191, "None", "None", "24, 0, 0, 0, 0, 0"),
        (199, "None", "None", "0, 0, 0, 0, 0, 0"),
        pair207,
        (215, "WeaponSounds", "mine1", "2, 0"),
        (219, "WeaponSounds", "explode2", "3, 0"),
        (223, "None", "None", "2, 0"),
    ];

    // ----- Row 63: Sillicate Armor (RT-F138) -----

    [RequiresOriginalAssetsFact]
    public void SillicateArmorFullRecordAndRawPricing()
    {
        AssertCommon(Resolve(13), 63, 13, 137, 13, "Sillicate Armor", "Hull Armor",
            "Commercial class heavy duty rock like armor. Strong protection versus Kinetic damage, Medium protection versus Explosive damage, no protection versus Energy damage.",
            12000, 0, -1);
    }

    [RequiresOriginalAssetsFact]
    public void SillicateArmorSkillLogicAndHeldCategory()
    {
        var m = Resolve(13);
        Assert.Equal("5|6|9|10|16|3", m.LogicRaw);
        Assert.Equal([5, 6, 9, 10, 16, 3], m.SkillReferences.Select(r => r.SkillId));
        Assert.Equal(["Rak'Kir", "Rip'Pir", "Zap'Pir", "Zag'Gir", "Ravager", "Kragath"], m.SkillReferences.Select(r => r.Hull!.Name));
        Assert.Empty(m.PercentReferences);
        AssertHeld(m, 11, 2987);
    }

    [RequiresOriginalAssetsFact]
    public void SillicateArmorRawFields()
    {
        AssertRaw(Resolve(13),
            (31, 1), (35, -1), (36, -1), (47, 2), (124, -1), (125, -1), (126, -1), (17, 44800), (18, 1),
            (32, 5), (33, 0), (34, 0), (42, -60), (43, -50), (44, -25), (45, 0),
            (52, 1000), (53, 50), (54, 1000), (55, 50), (56, 0), (57, 0));
    }

    [RequiresOriginalAssetsFact]
    public void SillicateArmorNonProjectileLayoutAndNoReverseReferences()
    {
        var m = Resolve(13);
        Assert.Null(m.AmmoItemRaw);
        Assert.Null(m.ExplodeItemRaw);
        Assert.Null(m.EventString);
        Assert.Null(m.Chain);
        Assert.Empty(m.OtherTextFields);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void SillicateArmorAssetPairs()
    {
        AssertAssetPairs(Resolve(13), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (48, "None", "None", "0, 0, 1000, 50, 1000, 50"),
        ], 0);
    }

    // ----- Row 64: BioResonance Chamber (RT-F139) -----

    [RequiresOriginalAssetsFact]
    public void BioResonanceFullRecordAndRawPricing()
    {
        AssertCommon(Resolve(14), 64, 13, 137, 14, "BioResonance Chamber", "Engine Mods",
            "Special modication for Skithzar vehicles.  This device creates an oscillation resonance feedback effect with Skithzar Bio Core powered vessels, resulting in a dramatic increase of both Top Speed and HyperThrust.",
            15000, 11000, -1);
    }

    [RequiresOriginalAssetsFact]
    public void BioResonanceSkillLogicAndHeldCategory()
    {
        var m = Resolve(14);
        Assert.Equal("1|3|4|11", m.LogicRaw);
        Assert.Equal([1, 3, 4, 11], m.SkillReferences.Select(r => r.SkillId));
        Assert.Equal(["Skithist", "Kragath", "Mastakith", "Tarthist"], m.SkillReferences.Select(r => r.Hull!.Name));
        Assert.Empty(m.PercentReferences);
        AssertHeld(m, 14, 2993);
    }

    [RequiresOriginalAssetsFact]
    public void BioResonanceRawFields()
    {
        AssertRaw(Resolve(14),
            (31, 1), (35, -1), (36, -1), (47, 2), (124, -1), (125, -1), (126, -1), (17, 44800), (18, 1),
            (32, 10), (33, 0), (34, -50), (42, 100), (43, 185), (44, 0), (45, 0),
            (52, 0), (53, 0), (54, 0), (55, 0), (56, 0), (57, 0));
    }

    [RequiresOriginalAssetsFact]
    public void BioResonanceNonProjectileLayoutAndNoReverseReferences()
    {
        var m = Resolve(14);
        Assert.Null(m.AmmoItemRaw);
        Assert.Null(m.ExplodeItemRaw);
        Assert.Null(m.EventString);
        Assert.Null(m.Chain);
        Assert.Empty(m.OtherTextFields);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void BioResonanceAssetPairs()
    {
        AssertAssetPairs(Resolve(14), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (48, "None", "None", "0, 0, 0, 0, 0, 0"),
        ], 0);
    }

    // ----- Row 65: BioBooster Pod (RT-F140) -----

    [RequiresOriginalAssetsFact]
    public void BioBoosterFullRecordAndRawPricing()
    {
        AssertCommon(Resolve(15), 65, 13, 137, 15, "BioBooster Pod", "Engine Mods",
            "Engine modification for Skithzar BioCore powered craft. This booster is similar to an Afterburner, but it only boosts HyperThrust",
            10000, 7000, -1);
    }

    [RequiresOriginalAssetsFact]
    public void BioBoosterSkillLogicAndHeldCategory()
    {
        var m = Resolve(15);
        Assert.Equal("1|3|4|11", m.LogicRaw);
        Assert.Equal([1, 3, 4, 11], m.SkillReferences.Select(r => r.SkillId));
        Assert.Equal(["Skithist", "Kragath", "Mastakith", "Tarthist"], m.SkillReferences.Select(r => r.Hull!.Name));
        Assert.Empty(m.PercentReferences);
        AssertHeld(m, 14, 2993);
    }

    [RequiresOriginalAssetsFact]
    public void BioBoosterRawFields()
    {
        AssertRaw(Resolve(15),
            (31, 1), (35, -1), (36, -1), (47, 2), (124, -1), (125, -1), (126, -1), (17, 44800), (18, 1),
            (32, 10), (33, 0), (34, -25), (42, 50), (43, 135), (44, 0), (45, 0),
            (52, 0), (53, 0), (54, 0), (55, 0), (56, 0), (57, 0));
    }

    [RequiresOriginalAssetsFact]
    public void BioBoosterNonProjectileLayoutAndNoReverseReferences()
    {
        var m = Resolve(15);
        Assert.Null(m.AmmoItemRaw);
        Assert.Null(m.ExplodeItemRaw);
        Assert.Null(m.EventString);
        Assert.Null(m.Chain);
        Assert.Empty(m.OtherTextFields);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void BioBoosterAssetPairs()
    {
        AssertAssetPairs(Resolve(15), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (48, "None", "None", "0, 0, 0, 0, 0, 0"),
        ], 0);
    }

    // ----- Row 66: Tiathamate Armor (RT-F141) -----

    [RequiresOriginalAssetsFact]
    public void TiathamateArmorFullRecordAndRawPricing()
    {
        AssertCommon(Resolve(16), 66, 13, 137, 16, "Tiathamate Armor", "Hull Armor",
            "An advanced, superdense rocklike armor used by Grazi Vessels. Strong protection versus Kinetic damage, strong protection versus Explosive damage, light protection versus Energy damage.",
            15000, 0, -1);
    }

    [RequiresOriginalAssetsFact]
    public void TiathamateArmorSkillLogicAndHeldCategory()
    {
        var m = Resolve(16);
        Assert.Equal("9|6|5|10", m.LogicRaw);
        Assert.Equal([9, 6, 5, 10], m.SkillReferences.Select(r => r.SkillId));
        Assert.Equal(["Zap'Pir", "Rip'Pir", "Rak'Kir", "Zag'Gir"], m.SkillReferences.Select(r => r.Hull!.Name));
        Assert.Empty(m.PercentReferences);
        AssertHeld(m, 11, 2987);
    }

    [RequiresOriginalAssetsFact]
    public void TiathamateArmorRawFields()
    {
        AssertRaw(Resolve(16),
            (31, 1), (35, -1), (36, -1), (47, 2), (124, -1), (125, -1), (126, -1), (17, 44800), (18, 1),
            (32, 5), (33, 0), (34, 0), (42, -100), (43, -100), (44, -35), (45, 0),
            (52, 2000), (53, 100), (54, 1000), (55, 100), (56, 0), (57, 40));
    }

    [RequiresOriginalAssetsFact]
    public void TiathamateArmorNonProjectileLayoutAndNoReverseReferences()
    {
        var m = Resolve(16);
        Assert.Null(m.AmmoItemRaw);
        Assert.Null(m.ExplodeItemRaw);
        Assert.Null(m.EventString);
        Assert.Null(m.Chain);
        Assert.Empty(m.OtherTextFields);
        Assert.Empty(m.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void TiathamateArmorAssetPairs()
    {
        AssertAssetPairs(Resolve(16), [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (48, "None", "None", "0, 0, 2000, 100, 1000, 100"),
        ], 0);
    }
}
